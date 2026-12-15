using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// 지정된 PartData를 가진 부품만 꽂을 수 있는 소켓.
/// 결합 위치(오프셋)와 스냅 범위를 인스펙터에서 조절할 수 있다.
/// </summary>
public class PartSocket : XRSocketInteractor
{
    [Header("Part")]
    [SerializeField] private PartData acceptedPart;
    [Tooltip("조립된 상태로 시작할 부품 (선택)")]
    [SerializeField] private CleanerPart startingPart;

    [Header("Attach (결합 위치 조절)")]
    [Tooltip("소켓 기준 로컬 위치 오프셋. 부품의 연결 지점이 이 위치에 맞물린다.")]
    [SerializeField] private Vector3 attachPositionOffset = Vector3.zero;
    [Tooltip("소켓 기준 로컬 회전 오프셋 (오일러 각도)")]
    [SerializeField] private Vector3 attachEulerOffset = Vector3.zero;

    [Header("Snap (결합 범위 조절)")]
    [Tooltip("부품이 이 거리 안에 들어오면 소켓이 잡아당긴다. (소켓 스케일 1 기준, 미터)")]
    [SerializeField, Min(0.01f)] private float snapRadius = 0.12f;

    public PartData AcceptedPart => acceptedPart;
    public bool IsFilled => hasSelection;

    /// <summary>(소켓, 꽂힘 여부)</summary>
    public event Action<PartSocket, bool> FilledChanged;

    protected override void Awake()
    {
        // base.Awake()가 attachTransform을 확정하므로 그 전에 준비한다.
        PrepareAttachTransform();
        ApplySnapRadius();

        base.Awake();

        if (startingPart != null)
        {
            startingSelectedInteractable = startingPart;
        }
    }

    private void PrepareAttachTransform()
    {
        if (attachTransform == null)
        {
            GameObject go = new GameObject("SocketAttach");
            go.transform.SetParent(transform, false);
            attachTransform = go.transform;
        }
        attachTransform.SetLocalPositionAndRotation(attachPositionOffset, Quaternion.Euler(attachEulerOffset));
    }

    private void ApplySnapRadius()
    {
        SphereCollider sphere = GetComponent<SphereCollider>();
        if (sphere != null)
        {
            sphere.isTrigger = true;
            sphere.radius = snapRadius;
        }
    }

    /// <summary>런타임에 결합 위치를 바꾸고 싶을 때 호출.</summary>
    public void SetAttachOffset(Vector3 localPosition, Vector3 localEuler)
    {
        attachPositionOffset = localPosition;
        attachEulerOffset = localEuler;
        if (attachTransform != null)
        {
            attachTransform.SetLocalPositionAndRotation(localPosition, Quaternion.Euler(localEuler));
        }
    }

    /// <summary>현재 꽂혀 있는 부품을 손으로 뺄 수 없게 잠근다.</summary>
    public void LockPart()
    {
        if (firstInteractableSelected is CleanerPart part)
        {
            part.Lock();
        }
    }

    /// <summary>잠금을 해제한다. (재분해가 필요할 때)</summary>
    public void UnlockPart()
    {
        if (firstInteractableSelected is CleanerPart part)
        {
            part.Unlock();
        }
    }

    private bool IsAccepted(Transform target)
    {
        CleanerPart part = target.GetComponent<CleanerPart>();
        return part != null && part.Data == acceptedPart;
    }

    public override bool CanHover(IXRHoverInteractable interactable)
    {
        return base.CanHover(interactable) && IsAccepted(interactable.transform);
    }

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        return base.CanSelect(interactable) && IsAccepted(interactable.transform);
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        FilledChanged?.Invoke(this, true);
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);
        FilledChanged?.Invoke(this, false);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 pos = transform.TransformPoint(attachPositionOffset);
        Quaternion rot = transform.rotation * Quaternion.Euler(attachEulerOffset);

        // 스냅 범위
        Gizmos.color = new Color(1f, 0.9f, 0.1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, snapRadius * transform.lossyScale.x);

        // 결합 위치와 방향
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(pos, 0.015f);
        Gizmos.color = Color.red;
        Gizmos.DrawLine(pos, pos + rot * Vector3.right * 0.06f);
        Gizmos.color = Color.green;
        Gizmos.DrawLine(pos, pos + rot * Vector3.up * 0.06f);
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(pos, pos + rot * Vector3.forward * 0.06f);
    }
}