using UnityEngine;

[DisallowMultipleComponent]
public class ShipHealth : MonoBehaviour {
    [Header("Health")]
    public float maxHealth = 100f;

    [Header("Death FX")]
    public GameObject explosionPrefab;  // nổ lớn khi chết 
    public float sinkTorque = 30f;
    public float sinkAfterSeconds = 0.5f; // trễ 1 chút rồi mới cho chìm
    public float destroyAfterSeconds = 8f;

    private float _hp;
    private Rigidbody _rb;
    private bool _dead;

    private void Awake() {
        _hp = maxHealth;
        _rb = GetComponent<Rigidbody>();
    }

    public void ApplyDamage(float dmg, Vector3 hitPoint, Vector3 hitNormal) {
        if (_dead) return;

        _hp -= Mathf.Max(0f, dmg);
        ShipImpactFx.SpawnSmallExplosion(hitPoint, Quaternion.LookRotation(hitNormal));

        if (_hp <= 0f) {
            Die();
        }
    }

    private void Die() {
        if (_dead) return;
        _dead = true;

        if (explosionPrefab)
            Destroy(Instantiate(explosionPrefab, transform.position, Quaternion.identity), 6f);

        // Tắt mọi điều khiển/AI/đạn pháo để khỏi “lì”
        ToggleShipSystems(false);

        // Cho chìm: thả rigidbody tự do + xoay nhẹ
        if (_rb) {
            _rb.isKinematic = false;
            _rb.useGravity = true;
            _rb.AddTorque(Random.onUnitSphere * sinkTorque, ForceMode.Impulse);
            _rb.drag = 0.5f; // chìm dần
            _rb.angularDrag = 0.5f;
        }

        // Sau một chút, làm mềm va chạm để không kẹt
        Invoke(nameof(SoftenCollisions), sinkAfterSeconds);

        // Huỷ hẳn object
        Destroy(gameObject, destroyAfterSeconds);
        Debug.Log($"[ShipHealth] {name} đã chết.");
    }

    private void ToggleShipSystems(bool on) {
        var align = GetComponent<ShipAlignNormal>(); if (align) align.enabled = on;
        var nav = GetComponent<ShipAStarNavigator>(); if (nav) { if (!on) nav.StopAuto(); nav.enabled = on; }
        var hub = GetComponent<ShipControlHub>(); if (hub) hub.enabled = on;
        var guns = GetComponentInChildren<BroadsideGuns>(true); if (guns) guns.enabled = on;
    }

    private void SoftenCollisions() {
        int debrisLayer = LayerMask.NameToLayer("Debris");
        if (debrisLayer >= 0) gameObject.layer = debrisLayer;

        var cols = GetComponentsInChildren<Collider>(true);
        foreach (var c in cols) c.material = null;
    }

    // ---- Public query getters (để AI/logic khác đọc trạng thái) ----
    public bool IsDead => _dead;
    public bool IsAlive => !_dead;
    public float CurrentHealth => _hp;
    public float Health01 => (maxHealth > 0f) ? Mathf.Clamp01(_hp / maxHealth) : 0f;
}
