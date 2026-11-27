using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 플레이어 좌우 이동 (A/D, ←/→).
/// GameInput.inputactions 의 Player/Move 액션(1D Axis)을 읽어 X축으로만 움직인다.
/// </summary>
public class PlayerMove : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("GameInput > Player > Move 를 연결")]
    [SerializeField] private InputActionReference moveAction;

    [Header("Move")]
    [SerializeField] private float moveSpeed = 6f;

    [Header("Bounds")]
    [Tooltip("켜면 카메라 화면 폭에 맞춰 이동 범위를 자동 계산")]
    [SerializeField] private bool useCameraBounds = true;
    [Tooltip("화면 가장자리에서 띄울 여백 (월드 단위)")]
    [SerializeField] private float edgePadding = 0.5f;
    [SerializeField] private float minX = -2.5f;
    [SerializeField] private float maxX = 2.5f;

    /// <summary>현재 입력값 (-1 ~ 1). 애니메이션 등에서 참조용.</summary>
    public float MoveInput { get; private set; }

    private void OnEnable()
    {
        moveAction?.action.Enable();
    }

    private void OnDisable()
    {
        moveAction?.action.Disable();
    }

    private void Start()
    {
        if (useCameraBounds)
            CalculateCameraBounds();
    }

    private void Update()
    {
        MoveInput = moveAction != null ? moveAction.action.ReadValue<float>() : 0f;

        Vector3 pos = transform.position;
        pos.x += MoveInput * moveSpeed * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        transform.position = pos;
    }

    private void CalculateCameraBounds()
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic)
            return;

        float halfWidth = cam.orthographicSize * cam.aspect;
        float camX = cam.transform.position.x;
        minX = camX - halfWidth + edgePadding;
        maxX = camX + halfWidth - edgePadding;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        float y = transform.position.y;
        Gizmos.DrawLine(new Vector3(minX, y - 1f), new Vector3(minX, y + 1f));
        Gizmos.DrawLine(new Vector3(maxX, y - 1f), new Vector3(maxX, y + 1f));
    }
#endif
}
