using UnityEngine;

/// <summary>
/// 가장 가까운 적을 찾아 총(gunPivot)을 부드럽게(Lerp) 회전시킨다.
/// 총 스프라이트는 기본 상태에서 위쪽(+Y)을 향하도록 만들 것.
/// </summary>
public class PlayerAim : MonoBehaviour
{
    [Tooltip("회전시킬 총 오브젝트 (Player 의 자식)")]
    [SerializeField] private Transform gunPivot;

    [Tooltip("클수록 빨리 따라감. 프레임레이트와 무관하게 동작")]
    [SerializeField] private float aimSharpness = 12f;

    [Tooltip("타겟을 다시 찾는 간격(초). 매 프레임 찾을 필요 없음")]
    [SerializeField] private float retargetInterval = 0.1f;

    [Tooltip("적이 없을 때 총이 향할 각도 (0 = 위쪽)")]
    [SerializeField] private float idleAngle = 0f;

    public Enemy CurrentTarget { get; private set; }

    /// <summary>총구가 향하는 방향 (월드)</summary>
    public Vector2 AimDirection => gunPivot != null ? (Vector2)gunPivot.up : Vector2.up;

    /// <summary>총구 위치 기준이 되는 Transform</summary>
    public Transform GunPivot => gunPivot;

    private float retargetTimer;

    private void Update()
    {
        if (gunPivot == null)
            return;

        retargetTimer -= Time.deltaTime;
        if (retargetTimer <= 0f || CurrentTarget == null || !CurrentTarget.IsAlive || !CurrentTarget.isActiveAndEnabled)
        {
            retargetTimer = retargetInterval;
            CurrentTarget = Enemy.FindNearest(gunPivot.position);
        }

        float targetAngle = idleAngle;
        if (CurrentTarget != null)
        {
            Vector2 dir = CurrentTarget.transform.position - gunPivot.position;
            // +Y 가 정면인 스프라이트 기준 각도
            targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        }

        float current = gunPivot.eulerAngles.z;
        float t = 1f - Mathf.Exp(-aimSharpness * Time.deltaTime);
        float next = Mathf.LerpAngle(current, targetAngle, t);
        gunPivot.rotation = Quaternion.Euler(0f, 0f, next);
    }

    /// <summary>현재 총 방향이 타겟과 tolerance(도) 이내로 맞춰졌는지</summary>
    public bool IsAimedAtTarget(float tolerance)
    {
        if (CurrentTarget == null || gunPivot == null)
            return false;

        Vector2 dir = CurrentTarget.transform.position - gunPivot.position;
        return Vector2.Angle(gunPivot.up, dir) <= tolerance;
    }
}
