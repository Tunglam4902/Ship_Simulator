using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ShipAStarNavigator))]
public class AutomatedShipAutopath : MonoBehaviour {
    [Header("Patrol Area (XZ)")]
    public Vector3 areaCenter = Vector3.zero;
    public Vector2 areaSize = new Vector2(3000, 3000);
    public float seaY = 0f;

    [Header("Intervals")]
    public float minLegLength = 800f;  // chặng tối thiểu
    public float maxLegLength = 2000f; // (không dùng trong hiện tại)
    public float repathCooldown = 4f;

    [Header("Arrival")]
    public float arriveDistance = 140f;

    private ShipAStarNavigator _nav;
    private float _cooldown;

    private void Awake() => _nav = GetComponent<ShipAStarNavigator>();

    private void Start() => PickAndGoNewTarget();

    private void Update() {
        if (_nav == null) return;
        _cooldown -= Time.deltaTime;

        // Ước lượng khoảng cách tới goal hiện tại của navigator (nếu có marker)
        float dist = 99999f;
        if (_nav.enabled) {
            var pos = transform.position;
            var goal = _nav.destinationMarker ? _nav.destinationMarker.position : pos;
            goal.y = pos.y;
            dist = Vector3.Distance(pos, goal);
        }

        // Hết cooldown & (đang không chạy hoặc gần đích) => xin đích mới
        if (_cooldown <= 0f && (!_nav.IsRunning || dist < arriveDistance))
            PickAndGoNewTarget();
    }

    private void PickAndGoNewTarget() {
        if (_nav == null) return;

        // Chọn ngẫu nhiên 1 điểm đủ xa vị trí hiện tại
        Vector3 p; int guard = 0;
        do {
            p = RandomPointInArea();
            guard++;
        } while (guard < 50 && Vector3.Distance(p, transform.position) < minLegLength);

        _nav.StartAuto(p);
        _cooldown = repathCooldown;
    }

    private Vector3 RandomPointInArea() {
        float halfX = areaSize.x * 0.5f;
        float halfZ = areaSize.y * 0.5f;
        float x = areaCenter.x + Random.Range(-halfX, halfX);
        float z = areaCenter.z + Random.Range(-halfZ, halfZ);
        return new Vector3(x, seaY, z);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected() {
        // Vẽ hộp vùng tuần tra để dễ chỉnh
        Gizmos.color = new Color(1, 0.8f, 0, 0.2f);
        Gizmos.DrawCube(new Vector3(areaCenter.x, seaY, areaCenter.z),
                        new Vector3(areaSize.x, 1f, areaSize.y));
        Gizmos.color = new Color(1, 0.6f, 0, 0.8f);
        Gizmos.DrawWireCube(new Vector3(areaCenter.x, seaY, areaCenter.z),
                            new Vector3(areaSize.x, 1f, areaSize.y));
    }
#endif
}
