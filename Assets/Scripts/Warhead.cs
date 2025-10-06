using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
[DisallowMultipleComponent]
public class Warhead : MonoBehaviour {
    [Header("Damage & Lifetime")]
    public float damage = 35f;
    public float lifeTime = 12f;

    [Header("Hit FX")]
    public GameObject hitExplosionPrefab;    // optional
    public LayerMask hitMask = ~0;

    [Header("Owner (để tránh tự dính)")]
    public GameObject owner;
    private float _ignoreOwnerUntil;
    private Collider[] _ownerCols;
    private Collider _myCol;
    private Rigidbody _rb;

    private void Awake() {
        _rb = GetComponent<Rigidbody>();
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        _myCol = GetComponent<Collider>();
        if (!_myCol) _myCol = gameObject.AddComponent<SphereCollider>();
        _myCol.isTrigger = false;
    }

    private void Start() {
        Destroy(gameObject, lifeTime);
    }

    /// Gọi ngay sau khi Instantiate từ Cannon.Fire(...)
    public void SetupOwner(GameObject shooter, float ignoreSeconds = 0.35f) {
        owner = shooter;
        _ignoreOwnerUntil = Time.time + Mathf.Max(0.05f, ignoreSeconds);

        if (!owner) return;
        _ownerCols = owner.GetComponentsInChildren<Collider>(true);
        foreach (var c in _ownerCols)
            if (c) Physics.IgnoreCollision(_myCol, c, true);
    }

    private void LateUpdate() {
        // bật lại va chạm với tàu bắn sau grace-period
        if (owner && Time.time > _ignoreOwnerUntil && _ownerCols != null) {
            foreach (var c in _ownerCols)
                if (c) Physics.IgnoreCollision(_myCol, c, false);
            _ownerCols = null;
        }
    }

    private void OnCollisionEnter(Collision c) {
        // tránh dính vào owner trong khoảng ignore
        if (owner && Time.time <= _ignoreOwnerUntil && c.transform.root == owner.transform.root)
            return;

        if (((1 << c.gameObject.layer) & hitMask) == 0) return;

        var contact = c.GetContact(0);
        Vector3 p = contact.point;
        Vector3 n = contact.normal;

        // Gọi đúng ShipHealth của tàu bị trúng (nằm trên root hoặc cha)
        var hp = c.collider.GetComponentInParent<ShipHealth>();
        if (hp != null) {
            hp.ApplyDamage(damage, p, n);
        }

        // FX nổ
        if (hitExplosionPrefab)
            Destroy(Instantiate(hitExplosionPrefab, p, Quaternion.LookRotation(n)), 4f);
        else
            ShipImpactFx.SpawnSmallExplosion(p, Quaternion.LookRotation(n));

        Destroy(gameObject);
    }
}
