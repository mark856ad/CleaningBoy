using UnityEngine;

/// <summary>
/// 월드 스페이스 UI를 플레이어 시야 앞에 둔다.
/// 항상 붙어 다니면 멀미가 나므로, 패널이 기준 위치에서 recenterDistance 이상 벗어났을 때만
/// 천천히 다시 따라오고, 거의 맞으면 멈춘다.
/// </summary>
public class HudFollow : MonoBehaviour
{
    [Tooltip("비워두면 Camera.main(XR Origin의 카메라)을 사용한다.")]
    [SerializeField] private Transform target;
    [SerializeField] private float distance = 1.3f;
    [Tooltip("눈높이 기준 상하 오프셋 (음수면 약간 아래)")]
    [SerializeField] private float heightOffset = -0.15f;
    [Tooltip("이 거리 이상 벗어나면 재정렬을 시작한다. (1.3m 거리에서 0.6m ≈ 시선 약 27°)")]
    [SerializeField] private float recenterDistance = 0.6f;
    [SerializeField] private float stopDistance = 0.05f;
    [SerializeField] private float followSpeed = 3f;

    private bool recentering = true; // 시작할 때 한 번 맞춘다
    private bool initialized;

    private void LateUpdate()
    {
        if (target == null)
        {
            if (Camera.main == null) return;
            target = Camera.main.transform;
        }

        Vector3 flatForward = target.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 0.01f) flatForward = transform.forward; // 바닥/천장을 볼 때
        flatForward.Normalize();

        Vector3 desired = target.position + flatForward * distance + Vector3.up * heightOffset;

        if (!initialized)
        {
            initialized = true;
            transform.position = desired;
            FaceTarget();
            return;
        }

        float error = Vector3.Distance(transform.position, desired);
        if (error > recenterDistance) recentering = true;
        else if (error < stopDistance) recentering = false;

        if (recentering)
        {
            float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);
        }

        FaceTarget();
    }

    // 패널이 플레이어를 향하게 한다 (UI는 앞면이 +Z 방향이므로 바라보는 방향의 반대로 회전).
    private void FaceTarget()
    {
        Vector3 away = transform.position - target.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.0001f) return;

        Quaternion look = Quaternion.LookRotation(away.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-8f * Time.deltaTime));
    }
}
