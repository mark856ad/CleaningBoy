using System;
using UnityEngine;

/// <summary>
/// 바닥을 격자로 나눠 오염도(0~1)를 관리한다.
/// - 시작 시 노이즈로 얼룩을 만들고, 가구/벽과 겹치는 칸은 "청소 불가"로 표시한다.
/// - 오염도는 바닥 위의 반투명 오버레이 텍스처로 보여준다.
/// - Mop이 Clean()을 호출해 오염도를 줄인다.
/// - 진행률이 completeRatio에 도달하면 GameManager를 다음 상태(Result)로 진행시킨다.
///
/// 이 오브젝트의 위치 = 바닥 면의 중심 (Y는 바닥 표면 높이). 영역은 이 오브젝트의 X,Z 축 기준.
/// </summary>
public class FloorDirtMap : MonoBehaviour
{
    [Header("Area")]
    [SerializeField] private Vector2 areaSize = new Vector2(5f, 5f);
    [Tooltip("격자 밀도. 20이면 한 칸이 5cm.")]
    [SerializeField, Min(5)] private int cellsPerMeter = 20;

    [Header("Dirt Look")]
    [Tooltip("URP/Unlit, Surface Type = Transparent 로 만든 머티리얼")]
    [SerializeField] private Material dirtMaterial;
    [SerializeField] private Color dirtColor = new Color(0.25f, 0.18f, 0.1f, 1f);
    [SerializeField, Range(0.2f, 1f)] private float maxAlpha = 0.85f;
    [Tooltip("바닥 면에서 띄울 높이 (Z파이팅 방지)")]
    [SerializeField] private float surfaceOffset = 0.004f;

    [Header("Dirt Pattern")]
    [SerializeField] private float noiseScale = 4f;
    [Tooltip("낮을수록 얼룩이 넓어진다.")]
    [SerializeField, Range(0.3f, 0.8f)] private float dirtThreshold = 0.5f;

    [Header("Blocked (가구 등 청소 불가)")]
    [SerializeField] private LayerMask blockedMask;
    [SerializeField] private float blockCheckHeight = 1.2f;

    [Header("Complete")]
    [SerializeField, Range(0.5f, 1f)] private float completeRatio = 0.95f;

    public float Progress { get; private set; }
    public float FloorY => transform.position.y;

    /// <summary>진행률 0~1</summary>
    public event Action<float> OnProgressChanged;
    public event Action OnCompleted;

    private int width, height;
    private float[] dirt;
    private bool[] blocked;
    private Color32[] pixels;
    private Texture2D texture;
    private Color32 dirtColor32;

    private float initialTotal;
    private float remaining;
    private bool textureDirty;
    private bool completed;
    private int lastLoggedStep = -1;

    private void Start()
    {
        dirtColor32 = dirtColor;
        BuildGrid();
        CreateOverlay();
        UpdateProgress();
    }

    private void BuildGrid()
    {
        width = Mathf.Max(1, Mathf.CeilToInt(areaSize.x * cellsPerMeter));
        height = Mathf.Max(1, Mathf.CeilToInt(areaSize.y * cellsPerMeter));

        dirt = new float[width * height];
        blocked = new bool[width * height];
        pixels = new Color32[width * height];

        float cellW = areaSize.x / width;
        float cellH = areaSize.y / height;
        Vector3 half = new Vector3(cellW * 0.5f, blockCheckHeight * 0.5f, cellH * 0.5f);
        float seed = UnityEngine.Random.value * 100f;
        int blockedCount = 0;

        Physics.SyncTransforms();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;

                Vector3 local = new Vector3(
                    ((x + 0.5f) / width - 0.5f) * areaSize.x,
                    blockCheckHeight * 0.5f + 0.02f,
                    ((y + 0.5f) / height - 0.5f) * areaSize.y);

                if (Physics.CheckBox(transform.TransformPoint(local), half, transform.rotation,
                        blockedMask, QueryTriggerInteraction.Ignore))
                {
                    blocked[i] = true;
                    blockedCount++;
                }
                else
                {
                    float n = Mathf.PerlinNoise(
                        seed + (x / (float)width) * noiseScale,
                        seed + (y / (float)height) * noiseScale);
                    float d = Mathf.InverseLerp(dirtThreshold, dirtThreshold + 0.15f, n);
                    dirt[i] = d;
                    initialTotal += d;
                }

                SetPixel(i);
            }
        }

        remaining = initialTotal;
        Debug.Log($"[FloorDirtMap] 격자 {width}x{height}, 청소 불가 칸 {blockedCount}, 초기 오염량 {initialTotal:F1}");

        if (initialTotal <= 0f)
        {
            Debug.LogWarning("[FloorDirtMap] 오염이 하나도 생성되지 않았습니다. Dirt Threshold를 낮춰 보세요.");
        }
    }

    private void CreateOverlay()
    {
        if (dirtMaterial == null)
        {
            Debug.LogError("[FloorDirtMap] dirtMaterial이 비어 있습니다.");
            return;
        }

        texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        texture.SetPixels32(pixels);
        texture.Apply(false);

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "DirtOverlay";
        Destroy(quad.GetComponent<Collider>());

        Transform t = quad.transform;
        t.SetParent(transform, false);
        t.localPosition = new Vector3(0f, surfaceOffset, 0f);
        t.localRotation = Quaternion.Euler(90f, 0f, 0f); // 위를 향하게 눕힘
        t.localScale = new Vector3(areaSize.x, areaSize.y, 1f);

        Material mat = new Material(dirtMaterial) { mainTexture = texture };
        Renderer r = quad.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private void SetPixel(int i)
    {
        byte a = blocked[i] ? (byte)0 : (byte)(Mathf.Clamp01(dirt[i]) * maxAlpha * 255f);
        pixels[i] = new Color32(dirtColor32.r, dirtColor32.g, dirtColor32.b, a);
    }

    /// <summary>
    /// worldPos 주변 radius 안의 오염도를 amount만큼(중심 기준) 줄인다.
    /// 실제로 제거된 오염량을 반환한다.
    /// </summary>
    public float Clean(Vector3 worldPos, float radius, float amount)
    {
        if (dirt == null) return 0f;

        Vector3 local = transform.InverseTransformPoint(worldPos);
        float cellW = areaSize.x / width;
        float cellH = areaSize.y / height;

        // 연속 격자 좌표 (셀 x는 [x, x+1) 구간)
        float px = (local.x / areaSize.x + 0.5f) * width;
        float py = (local.z / areaSize.y + 0.5f) * height;

        int minX = Mathf.Max(0, Mathf.FloorToInt(px - radius / cellW));
        int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(px + radius / cellW));
        int minY = Mathf.Max(0, Mathf.FloorToInt(py - radius / cellH));
        int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(py + radius / cellH));

        float r2 = radius * radius;
        float cleaned = 0f;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int i = y * width + x;
                if (blocked[i] || dirt[i] <= 0f) continue;

                float dx = (x + 0.5f - px) * cellW;
                float dy = (y + 0.5f - py) * cellH;
                float d2 = dx * dx + dy * dy;
                if (d2 > r2) continue;

                float falloff = 1f - d2 / r2;
                float reduce = Mathf.Min(dirt[i], amount * falloff);
                if (reduce <= 0f) continue;

                dirt[i] -= reduce;
                cleaned += reduce;
                SetPixel(i);
            }
        }

        if (cleaned > 0f)
        {
            remaining = Mathf.Max(0f, remaining - cleaned);
            textureDirty = true;
            UpdateProgress();
        }
        return cleaned;
    }

    private void UpdateProgress()
    {
        Progress = initialTotal <= 0f ? 1f : Mathf.Clamp01(1f - remaining / initialTotal);
        OnProgressChanged?.Invoke(Progress);

        int step = Mathf.FloorToInt(Progress * 10f);
        if (step != lastLoggedStep)
        {
            lastLoggedStep = step;
            Debug.Log($"[FloorDirtMap] 청소 진행률 {Progress * 100f:F0}%");
        }

        if (completed || initialTotal <= 0f) return;
        if (Progress >= completeRatio)
        {
            completed = true;
            OnCompleted?.Invoke();

            if (GameManager.Instance != null && GameManager.Instance.Current == GameState.Mop)
            {
                GameManager.Instance.NextState();
            }
        }
    }

    private void LateUpdate()
    {
        if (!textureDirty || texture == null) return;
        texture.SetPixels32(pixels);
        texture.Apply(false);
        textureDirty = false;
    }

    [ContextMenu("Debug: Clean All")]
    private void DebugCleanAll()
    {
        if (!Application.isPlaying || dirt == null) return;
        for (int i = 0; i < dirt.Length; i++)
        {
            dirt[i] = 0f;
            SetPixel(i);
        }
        remaining = 0f;
        textureDirty = true;
        UpdateProgress();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.8f);
        Matrix4x4 prev = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(0f, blockCheckHeight * 0.5f, 0f),
            new Vector3(areaSize.x, blockCheckHeight, areaSize.y));
        Gizmos.matrix = prev;
    }
}
