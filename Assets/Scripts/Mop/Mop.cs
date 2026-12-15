using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// 걸레. Mop 상태에서만 잡을 수 있다.
/// 잡은 상태로 헤드가 바닥에 닿아 움직이면, 이동 경로를 따라 오염도를 줄인다.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
public class Mop : MonoBehaviour
{
    [Header("References")]
    [Tooltip("걸레 헤드 바닥면 중앙에 둔 빈 오브젝트")]
    [SerializeField] private Transform head;
    [SerializeField] private FloorDirtMap dirtMap;

    [Header("Mopping")]
    [Tooltip("닦이는 반경 (미터)")]
    [SerializeField, Min(0.02f)] private float headRadius = 0.12f;
    [Tooltip("바닥 면에서 이 높이 이하면 닿은 것으로 본다.")]
    [SerializeField, Min(0.005f)] private float contactHeight = 0.05f;
    [Tooltip("1m 움직일 때 제거되는 오염량. 높을수록 한 번에 잘 닦인다.")]
    [SerializeField, Min(0.1f)] private float cleanPerMeter = 3f;
    [Tooltip("이 속도(m/s) 미만이면 문지르는 것으로 보지 않는다.")]
    [SerializeField, Min(0f)] private float minSpeed = 0.05f;

    [Header("Haptics")]
    [SerializeField, Range(0f, 1f)] private float hapticAmplitude = 0.15f;
    [SerializeField] private float hapticDuration = 0.05f;
    [SerializeField] private float hapticInterval = 0.08f;

    private XRGrabInteractable grab;
    private Rigidbody body;

    private Vector3 lastHeadPos;
    private bool hasLast;
    private float nextHapticTime;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged += HandleStateChanged;
            ApplyState(GameManager.Instance.Current);
        }
        else
        {
            ApplyState(GameState.Mop); // GameManager 없이 단독 테스트할 때
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
        }
    }

    private void HandleStateChanged(GameState prev, GameState next) => ApplyState(next);

    private void ApplyState(GameState state)
    {
        bool usable = state == GameState.Mop;
        grab.enabled = usable;
        if (!usable) hasLast = false;
    }

    private void Update()
    {
        if (head == null || dirtMap == null) return;

        bool touching = head.position.y - dirtMap.FloorY <= contactHeight;
        if (!grab.isSelected || !touching)
        {
            hasLast = false; // 들어올리면 경로를 끊는다
            return;
        }

        Vector3 p = head.position;
        if (!hasLast)
        {
            lastHeadPos = p;
            hasLast = true;
            return;
        }

        Vector3 delta = p - lastHeadPos;
        delta.y = 0f;
        float dist = delta.magnitude;
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);

        if (dist / dt >= minSpeed && dist > 0.0001f)
        {
            // 빠르게 움직여도 빈틈이 생기지 않도록 이동 경로를 따라 여러 번 닦는다.
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist / (headRadius * 0.5f)));
            float stepDist = dist / steps;
            float cleaned = 0f;

            for (int i = 1; i <= steps; i++)
            {
                Vector3 pos = Vector3.Lerp(lastHeadPos, p, i / (float)steps);
                cleaned += dirtMap.Clean(pos, headRadius, cleanPerMeter * stepDist);
            }

            if (cleaned > 0f) PlayHaptic();
        }

        lastHeadPos = p;
    }

    private void PlayHaptic()
    {
        if (Time.time < nextHapticTime) return;
        nextHapticTime = Time.time + hapticInterval;

        if (grab.firstInteractorSelecting is XRBaseInputInteractor input)
        {
            input.SendHapticImpulse(hapticAmplitude, hapticDuration);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (head == null) return;
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.9f);
        Gizmos.DrawWireSphere(head.position, headRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(head.position + Vector3.up * contactHeight, 0.01f);
    }
}
