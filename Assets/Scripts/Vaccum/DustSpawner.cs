using System;
using UnityEngine;

/// <summary>
/// 시작 시 지정한 영역의 바닥에 먼지를 뿌리고, 수거 진행률을 관리한다.
/// 가구/벽 레이어와 겹치는 위치에는 생성하지 않는다.
/// 수거율이 completeRatio에 도달하면 GameManager를 다음 상태(Mop)로 진행시킨다.
/// </summary>
public class DustSpawner : MonoBehaviour
{
    [Header("Spawn")]
    [SerializeField] private DustParticle dustPrefab;
    [SerializeField, Min(1)] private int count = 80;
    [Tooltip("이 오브젝트 위치를 중심으로 한 X,Z 영역 크기 (미터)")]
    [SerializeField] private Vector2 areaSize = new Vector2(5f, 5f);
    [SerializeField] private float spawnHeight = 0.05f;

    [Header("Blocked (가구, 벽 등)")]
    [SerializeField] private LayerMask blockedMask;
    [SerializeField] private float clearRadius = 0.2f;

    [Header("Complete")]
    [Tooltip("이 비율 이상 수거하면 흡입 단계를 완료한다. 구석에 낀 먼지를 감안해 1보다 약간 낮게 둔다.")]
    [SerializeField, Range(0.5f, 1f)] private float completeRatio = 0.95f;

    public int Total { get; private set; }
    public int Collected { get; private set; }
    public float Progress => Total == 0 ? 0f : (float)Collected / Total;

    public event Action<int, int> OnProgressChanged; // (수거 수, 전체 수)
    public event Action OnCompleted;

    private bool completed;

    private void Start()
    {
        Spawn();
        OnProgressChanged?.Invoke(Collected, Total);
    }

    private void Spawn()
    {
        if (dustPrefab == null)
        {
            Debug.LogWarning("[DustSpawner] dustPrefab이 비어 있습니다.");
            return;
        }

        int spawned = 0;
        int attempts = 0;
        int maxAttempts = count * 20;

        while (spawned < count && attempts < maxAttempts)
        {
            attempts++;

            Vector3 local = new Vector3(
                UnityEngine.Random.Range(-areaSize.x * 0.5f, areaSize.x * 0.5f),
                0f,
                UnityEngine.Random.Range(-areaSize.y * 0.5f, areaSize.y * 0.5f));

            Vector3 pos = transform.TransformPoint(local);
            pos.y = transform.position.y + spawnHeight;

            // 가구나 벽과 겹치면 건너뛴다 (바닥 높이보다 조금 위에서 검사)
            if (Physics.CheckSphere(pos + Vector3.up * 0.1f, clearRadius, blockedMask, QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            Instantiate(dustPrefab, pos, Quaternion.identity, transform);
            spawned++;
        }

        Total = spawned;
        if (spawned < count)
        {
            Debug.LogWarning($"[DustSpawner] {count}개 중 {spawned}개만 생성했습니다. 영역이 가구로 가득 찼는지 확인하세요.");
        }
    }

    /// <summary>먼지 하나가 수거될 때마다 VacuumCleaner가 호출한다.</summary>
    public void ReportCollected()
    {
        Collected++;
        OnProgressChanged?.Invoke(Collected, Total);

        if (completed) return;
        if (Collected >= Mathf.CeilToInt(Total * completeRatio))
        {
            completed = true;
            OnCompleted?.Invoke();

            if (GameManager.Instance != null && GameManager.Instance.Current == GameState.Vacuum)
            {
                GameManager.Instance.NextState();
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
        Matrix4x4 prev = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(0f, spawnHeight, 0f), new Vector3(areaSize.x, 0.02f, areaSize.y));
        Gizmos.matrix = prev;
    }
}
