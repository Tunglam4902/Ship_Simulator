using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class TurretBattleship : MonoBehaviour {
    public enum Side { Front, Rear }

    [Header("Identity")]
    public Side side = Side.Front;
    public string displayName = "Turret";

    [Header("Parts (gán đúng theo model)")]
    [Tooltip("Mesh thân ụ – quay quanh trục Y (TurretBody_x).")]
    public Transform bodyYaw;
    [Tooltip("Mesh nòng – quay quanh trục X (hoặc Z tùy model). Pivot ở gốc nòng.")]
    public Transform barrelPitch;

    [Tooltip("Các điểm muzzle (Empty) đặt ở đầu nòng.")]
    public List<Transform> muzzles = new List<Transform>();

    [Header("Yaw limits (deg)")]
    public float yawMinDeg = -90f;
    public float yawMaxDeg = 90f;
    public float yawSpeed = 60f;

    [Header("Pitch limits (deg)")]
    public float pitchMinDeg = 0f;
    public float pitchMaxDeg = 30f;
    public float pitchSpeed = 30f;

    [Header("Fire Settings")]
    public GameObject cannonBallPrefab;
    public ParticleSystem muzzleFxPrefab;
    public float muzzleFxDestroyDelay = 2f;
    public AudioSource fireSfx;
    public float reloadTime = 8f;
    [Tooltip("Vận tốc đầu nòng (m/s).")]
    public float muzzleVelocity = 200f;

    [Header("Pitch direction fix")]
    [Tooltip("Bật nếu góc dương đang làm HẠ nòng (thường xảy ra ở ụ phía sau).")]
    public bool invertPitchDirection = false;

    // runtime
    private float _targetYaw, _currentYaw;
    private float _targetPitch, _currentPitch;
    private float _reloadTimer;
    private bool _isReloading;

    private void Start() {
        if (bodyYaw == null) bodyYaw = transform;
        if (barrelPitch == null) barrelPitch = transform;

        // Nếu muốn tự động đảo cho ụ Rear, bật dòng dưới:
        // if (side == Side.Rear) invertPitchDirection = !invertPitchDirection;

        _currentYaw = _targetYaw = 0f;
        _currentPitch = _targetPitch = 0f;
    }

    private void Update() {
        if (_isReloading) {
            _reloadTimer -= Time.deltaTime;
            if (_reloadTimer <= 0f) _isReloading = false;
        }

        // Smooth body yaw
        _currentYaw = Mathf.MoveTowardsAngle(_currentYaw, _targetYaw, yawSpeed * Time.deltaTime);
        if (bodyYaw) bodyYaw.localRotation = Quaternion.Euler(0f, _currentYaw, 0f);

        // Smooth barrel pitch (đang dùng trục Z local của model)
        _currentPitch = Mathf.MoveTowards(_currentPitch, _targetPitch, pitchSpeed * Time.deltaTime);
        if (barrelPitch) {
            float applied = invertPitchDirection ? +_currentPitch : -_currentPitch;
            barrelPitch.localRotation = Quaternion.Euler(0f, 0f, applied);
        }
    }

    // ================== API (độ) ==================
    public void SetYaw(float yawDeg) {
        _targetYaw = Mathf.Clamp(yawDeg, yawMinDeg, yawMaxDeg);
    }
    public void AddYaw(float deltaDeg) { SetYaw(_targetYaw + deltaDeg); }

    public void SetPitch(float pitchDeg) {
        _targetPitch = Mathf.Clamp(pitchDeg, pitchMinDeg, pitchMaxDeg);
    }
    public void AddPitch(float deltaDeg) { SetPitch(_targetPitch + deltaDeg); }

    public void Fire() {
        if (_isReloading || cannonBallPrefab == null || muzzles == null || muzzles.Count == 0) return;
        StartCoroutine(FireRoutine());
    }

    private IEnumerator FireRoutine() {
        _isReloading = true;
        _reloadTimer = reloadTime;

        int fired = 0;
        foreach (Transform mz in muzzles) {
            if (!mz) continue;
            var go = Instantiate(cannonBallPrefab, mz.position, mz.rotation);
            var rb = go.GetComponent<Rigidbody>() ?? go.AddComponent<Rigidbody>();
            rb.velocity = mz.forward * muzzleVelocity;
            fired++;

            if (muzzleFxPrefab) {
                var fx = Instantiate(muzzleFxPrefab, mz.position, mz.rotation);
                Destroy(fx.gameObject, muzzleFxDestroyDelay);
            }
        }
        if (fired > 0 && fireSfx) fireSfx.Play();
        yield return null;
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = Color.yellow;
        if (bodyYaw) Gizmos.DrawRay(bodyYaw.position, bodyYaw.forward * 3f);
        if (barrelPitch) Gizmos.DrawRay(barrelPitch.position, barrelPitch.forward * 3f);
    }

    public void SetYawDeg(float deg) => SetYaw(deg);
    public void AddYawDeg(float deltaDeg) => AddYaw(deltaDeg);
    public void SetPitchDeg(float deg) => SetPitch(deg);
    public void AddPitchDeg(float deltaDeg) => AddPitch(deltaDeg);
    public void SetPowerMS(float metersPerSecond) {
        muzzleVelocity = Mathf.Max(0f, metersPerSecond);
    }
}
