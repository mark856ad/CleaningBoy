using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// 청소기 본체에 부착. 조립이 끝나 Vacuum 상태가 되면 잡을 수 있게 되고,
/// 잡은 손의 트리거(Activate)를 누르는 동안 노즐 앞의 먼지를 빨아들인다.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
public class VacuumCleaner : MonoBehaviour
{
    [Header("References")]
    [Tooltip("흡입 방향의 기준. 노즐 부품 끝에 두고, 파란 축(Z)이 바닥 쪽을 향하게 한다.")]
    [SerializeField] private Transform nozzleTip;
    [SerializeField] private DustSpawner dustSpawner;

    [Header("Suction")]
    [SerializeField] private LayerMask dustMask;
    [SerializeField, Min(0.1f)] private float range = 0.6f;
    [SerializeField, Range(5f, 89f)] private float coneAngle = 45f;
    [Tooltip("노즐 쪽으로 가해지는 가속도. 중력(9.8)보다 충분히 커야 먼지가 뜬다.")]
    [SerializeField] private float suctionAcceleration = 30f;
    [Tooltip("노즐 끝에서 이 거리 안에 들어오면 흡입 완료로 처리한다.")]
    [SerializeField] private float absorbDistance = 0.07f;

    public bool IsSuctionOn { get; private set; }

    private XRGrabInteractable grab;
    private Rigidbody body;
    private readonly Collider[] buffer = new Collider[128];
    private float cosCone;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
        cosCone = Mathf.Cos(coneAngle * Mathf.Deg2Rad);
    }

    private void OnValidate()
    {
        cosCone = Mathf.Cos(coneAngle * Mathf.Deg2Rad);
    }

    private void OnEnable()
    {
        grab.activated.AddListener(OnActivated);
        grab.deactivated.AddListener(OnDeactivated);
        grab.selectExited.AddListener(OnReleased);
    }

    private void OnDisable()
    {
        grab.activated.RemoveListener(OnActivated);
        grab.deactivated.RemoveListener(OnDeactivated);
        grab.selectExited.RemoveListener(OnReleased);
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
            ApplyState(GameState.Vacuum); // GameManager 없이 단독 테스트할 때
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
        bool usable = state == GameState.Vacuum;

        grab.enabled = usable;
        if (usable)
        {
            body.isKinematic = false; // 조립 중에는 고정, 이후부터 물리 적용
        }
        else
        {
            SetSuction(false);
        }
    }

    private void OnActivated(ActivateEventArgs args) => SetSuction(true);
    private void OnDeactivated(DeactivateEventArgs args) => SetSuction(false);
    private void OnReleased(SelectExitEventArgs args) => SetSuction(false);

    private void SetSuction(bool on)
    {
        IsSuctionOn = on;
    }

    private void FixedUpdate()
    {
        if (!IsSuctionOn || nozzleTip == null) return;

        Vector3 tip = nozzleTip.position;
        int hits = Physics.OverlapSphereNonAlloc(tip, range, buffer, dustMask, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits; i++)
        {
            Rigidbody rb = buffer[i].attachedRigidbody;
            if (rb == null || !rb.TryGetComponent(out DustParticle dust) || dust.IsCollected) continue;

            Vector3 toTip = tip - rb.position;
            float dist = toTip.magnitude;

            // 노즐에 충분히 가까우면 각도와 무관하게 흡입 완료
            if (dist <= absorbDistance)
            {
                if (dust.Collect() && dustSpawner != null)
                {
                    dustSpawner.ReportCollected();
                }
                continue;
            }

            // 노즐 앞 원뿔 범위 밖이면 무시
            Vector3 dirToTip = toTip / dist;
            if (Vector3.Dot(nozzleTip.forward, -dirToTip) < cosCone) continue;

            float strength = 1f - dist / range;
            rb.AddForce(dirToTip * (suctionAcceleration * strength), ForceMode.Acceleration);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (nozzleTip == null) return;

        Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.8f);
        Vector3 p = nozzleTip.position;
        Vector3 f = nozzleTip.forward;
        float r = Mathf.Tan(coneAngle * Mathf.Deg2Rad) * range;

        Gizmos.DrawRay(p, f * range);
        Gizmos.DrawWireSphere(p + f * range, r);
        Gizmos.DrawLine(p, p + f * range + nozzleTip.up * r);
        Gizmos.DrawLine(p, p + f * range - nozzleTip.up * r);
        Gizmos.DrawLine(p, p + f * range + nozzleTip.right * r);
        Gizmos.DrawLine(p, p + f * range - nozzleTip.right * r);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(p, absorbDistance);
    }
}
