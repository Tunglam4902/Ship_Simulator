using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class ShipOrbitCamera : MonoBehaviour {
    [Header("Target")]
    public Transform target;                 // Kéo Boat (transform) vào đây
    public Vector3 focusOffset = new Vector3(0f, 2.5f, 0f);

    [Header("Orbit")]
    public float yaw = 0f;
    public float pitch = 15f;
    public float minPitch = -10f;
    public float maxPitch = 60f;

    [Header("Distance / Zoom")]
    public float distance = 12f;
    public float minDistance = 4f;
    public float maxDistance = 30f;
    public float zoomSensitivity = 7f;

    [Header("Rotate Sensitivity")]
    public float rotateSensitivityX = 120f;
    public float rotateSensitivityY = 90f;
    public bool alwaysRotate = false;        // NEW: xoay không cần giữ RMB

    [Header("Smoothing")]
    public float followSmooth = 12f;
    public float rotateSmooth = 12f;

    [Header("Collision")]
    public LayerMask obstacleMask = ~0;      // Chọn Terrain/Islands, bỏ Water/UI/IgnoreRaycast
    public float collisionRadius = 0.4f;
    public float collisionPadding = 0.2f;

    [Header("QoL")]
    public bool autoAlignToBoat = true;
    public float autoAlignSpeed = 45f;

    private Transform _t;
    private Vector3 _vel;
    private float _lastUserInputTime;

    private void Awake() {
        _t = transform;

        // Tự tìm boat nếu chưa gán
        if (target == null) {
            var boat = FindObjectOfType<ShipAlignNormal>();
            if (boat != null) target = boat.transform;
        }

        if (target != null) yaw = target.eulerAngles.y;
        else Debug.LogWarning("[BoatOrbitCamera] Chưa gán Target. Kéo Boat vào field Target của camera.");
    }

    private void LateUpdate() {
        if (target == null) return;

        HandleInput();

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        Vector3 focus = target.position + focusOffset;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = focus - rot * Vector3.forward * distance;

        // tránh va chạm
        Vector3 dir = desired - focus;
        float len = Mathf.Max(0.01f, dir.magnitude);
        dir /= len;
        if (Physics.SphereCast(focus, collisionRadius, dir, out var hit, len, obstacleMask, QueryTriggerInteraction.Ignore)) {
            float d = Mathf.Max(minDistance, hit.distance - collisionPadding);
            desired = focus + dir * d;
        }

        // theo mượt + nhìn về focus
        _t.position = Vector3.SmoothDamp(_t.position, desired, ref _vel, 1f / Mathf.Max(0.01f, followSmooth));
        Quaternion look = Quaternion.LookRotation(focus - _t.position, Vector3.up);
        _t.rotation = Quaternion.Slerp(_t.rotation, look, 1f - Mathf.Exp(-rotateSmooth * Time.deltaTime));
    }

    private void HandleInput() {
        bool rotating = false;
        float mx = 0f, my = 0f, scroll = 0f;

#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null) {
            scroll = mouse.scroll.ReadValue().y * 0.01f;
            rotating = alwaysRotate || (mouse.rightButton.isPressed);
            if (rotating) {
                Vector2 d = mouse.delta.ReadValue();
                mx = d.x; my = d.y;
            }
        }
#endif

        if (Mathf.Abs(scroll) > 0.0001f)
            distance -= scroll * zoomSensitivity;

        if (rotating) {
            _lastUserInputTime = Time.time;
            yaw += mx * rotateSensitivityX * Time.deltaTime * 0.01f;
            pitch -= my * rotateSensitivityY * Time.deltaTime * 0.01f;
        } else if (autoAlignToBoat && Time.time - _lastUserInputTime > 5f && target != null) {
            float targetYaw = target.eulerAngles.y;
            float delta = Mathf.DeltaAngle(yaw, targetYaw);
            float step = Mathf.Sign(delta) * Mathf.Min(Mathf.Abs(delta), autoAlignSpeed * Time.deltaTime);
            yaw += step;
        }
    }

    // Hooks cho UI 
    public void SetRotateSensitivityX(float v) { rotateSensitivityX = Mathf.Max(1f, v); }
    public void SetRotateSensitivityY(float v) { rotateSensitivityY = Mathf.Max(1f, v); }
    public void SetZoomSensitivity(float v) { zoomSensitivity = Mathf.Max(0.1f, v); }
    public void SetMinMaxDistance(float min, float max) {
        minDistance = Mathf.Max(0.5f, min);
        maxDistance = Mathf.Max(minDistance + 0.1f, max);
        distance = Mathf.Clamp(distance, minDistance, maxDistance);
    }
}
