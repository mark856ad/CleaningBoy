using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// 잡을 수 있는 청소기 부품.
/// XRGrabInteractable을 상속하므로 이 컴포넌트가 곧 Grab Interactable이다.
/// (기존 XRGrabInteractable 컴포넌트는 제거하고 이것으로 교체한다.)
///
/// socketAttachPoint: 소켓에 꽂힐 때 소켓의 Attach 위치와 맞물릴 부품 쪽 연결 지점.
/// 손으로 잡을 때는 일반 Attach Transform을, 소켓에 들어갈 때는 이 지점을 사용한다.
/// </summary>
public class CleanerPart : XRGrabInteractable
{
    [Header("Cleaner Part")]
    [SerializeField] private PartData data;
    [Tooltip("소켓에 꽂힐 때 기준이 되는 연결 지점. 비워두면 부품의 Pivot을 사용한다.")]
    [SerializeField] private Transform socketAttachPoint;

    public PartData Data => data;
    public Transform SocketAttachPoint => socketAttachPoint;

    public override Transform GetAttachTransform(IXRInteractor interactor)
    {
        if (socketAttachPoint != null && interactor is XRSocketInteractor)
        {
            return socketAttachPoint;
        }
        return base.GetAttachTransform(interactor);
    }

    private void OnDrawGizmosSelected()
    {
        Transform point = socketAttachPoint != null ? socketAttachPoint : transform;
        DrawAxes(point.position, point.rotation, 0.06f);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(point.position, 0.015f);
    }

    private static void DrawAxes(Vector3 pos, Quaternion rot, float length)
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(pos, pos + rot * Vector3.right * length);
        Gizmos.color = Color.green;
        Gizmos.DrawLine(pos, pos + rot * Vector3.up * length);
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(pos, pos + rot * Vector3.forward * length);
    }
}