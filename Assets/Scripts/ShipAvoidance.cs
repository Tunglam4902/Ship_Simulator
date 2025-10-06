using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ShipAlignNormal))]
public class ShipAvoidance : MonoBehaviour {
    public LayerMask obstacleMask = ~0;   // Island, Rocks, Ships layer
    public float lookAhead = 120f;        // tầm né trước mũi
    public float shipSeparationRadius = 40f;
    public float separationGain = 1.2f;

    public float hardBlock = 45f;         // nếu rất gần trước mũi: bẻ gắt
    public float throttleCapWhenAvoid = 0.5f;

    private ShipAlignNormal _align;
    private Rigidbody _rb;

    private void Awake() {
        _align = GetComponent<ShipAlignNormal>();
        _rb = GetComponent<Rigidbody>();
    }

    private void LateUpdate() {
        if (_align == null) return;

        Vector3 o = transform.position + Vector3.up * 2f;
        bool frontHit = Physics.SphereCast(o, 2.5f, transform.forward, out RaycastHit h, lookAhead, obstacleMask);

        float steerDelta = 0f;
        float throttleCap = 1f;

        if (frontHit) {
            // né sang phía ít kẹt hơn
            bool leftClear = !Physics.SphereCast(o, 2.5f, Quaternion.Euler(0, -20, 0) * transform.forward, out _, hardBlock, obstacleMask);
            bool rightClear = !Physics.SphereCast(o, 2.5f, Quaternion.Euler(0, 20, 0) * transform.forward, out _, hardBlock, obstacleMask);
            steerDelta = leftClear && !rightClear ? -1f :
                         !leftClear && rightClear ? 1f :
                         (Random.value < 0.5f ? -1f : 1f);
            throttleCap = throttleCapWhenAvoid;
        }

        // separation từ tàu khác (dựa collider layer)
        Collider[] near = Physics.OverlapSphere(transform.position, shipSeparationRadius, obstacleMask, QueryTriggerInteraction.Ignore);
        Vector3 push = Vector3.zero;
        foreach (var c in near) {
            if (c.attachedRigidbody == _rb) continue;
            Vector3 toMe = transform.position - c.transform.position; toMe.y = 0f;
            float d = toMe.magnitude; if (d < 0.001f) continue;
            push += toMe.normalized * (1f - Mathf.Clamp01(d / shipSeparationRadius));
        }
        if (push.sqrMagnitude > 0.0001f) {
            float side = Mathf.Sign(Vector3.Cross(transform.forward, push).y);
            steerDelta += Mathf.Clamp(side * separationGain, -1f, 1f);
            throttleCap = Mathf.Min(throttleCap, throttleCapWhenAvoid);
        }

        // đè nhẹ lên bias hiện tại
        if (Mathf.Abs(steerDelta) > 0.001f)
            _align._steerBias = Mathf.Clamp(_align._steerBias + steerDelta, -1f, 1f);

        if (throttleCap < 1f)
            _align._throttleBias = Mathf.Min(_align._throttleBias, throttleCap);
    }
}
