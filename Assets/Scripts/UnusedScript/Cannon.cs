using UnityEngine;

public class Cannon : MonoBehaviour {
    [Header("Setup")]
    public Transform barrelPivot;           // trục pitch
    public Transform muzzle;                // đầu nòng – Z+ ra ngoài
    public GameObject cannonBallPrefab;

    [Header("Elevation UI 180..60")]
    public float uiMinAngle = 180f;         // ngang
    public float uiMaxAngle = 60f;          // ngóc
    public float maxElevationDeg = 60f;
    public float elevationSpeed = 25f;

    [Header("Fire")]
    public float baseMuzzleVelocity = 90f;  // m/s
    public float reloadTime = 6f;
    public float recoilDistance = 0.35f;
    public float recoilReturnSpeed = 1.5f;

    [Header("SFX/VFX")]
    public AudioSource fireSfx;
    public ParticleSystem muzzleFx;         // gắn sẵn ở muzzle (optional)
    public ParticleSystem muzzleFxPrefab;   // spawn (optional)

    private float _reloadTimer;
    private Vector3 _muzzleLocalDefault;
    private float _currentElev;   // 0..max
    private float _targetElev;

    private void Awake() {
        if (muzzle) _muzzleLocalDefault = muzzle.localPosition;
        _currentElev = 0f; _targetElev = 0f;
        ApplyElevationInstant(_currentElev);
    }

    private void Update() {
        if (_reloadTimer > 0f) _reloadTimer -= Time.deltaTime;

        if (barrelPivot && !Mathf.Approximately(_currentElev, _targetElev)) {
            float step = elevationSpeed * Time.deltaTime;
            _currentElev = Mathf.MoveTowards(_currentElev, _targetElev, step);
            ApplyElevationInstant(_currentElev);
        }

        if (muzzle && muzzle.localPosition != _muzzleLocalDefault)
            muzzle.localPosition = Vector3.MoveTowards(
                muzzle.localPosition, _muzzleLocalDefault, recoilReturnSpeed * Time.deltaTime);
    }

    public bool ReadyToFire => _reloadTimer <= 0.0001f;

    public void SetElevationFromUiAngle(float uiAngleDeg) {
        float u = Mathf.Clamp(uiAngleDeg,
            Mathf.Min(uiMinAngle, uiMaxAngle),
            Mathf.Max(uiMinAngle, uiMaxAngle));
        float elev = Mathf.Clamp(180f - u, 0f, maxElevationDeg); // 180=0°, 60=120→clamp
        _targetElev = elev;
    }

    public void SetElevationAboveHorizon(float elevDeg) {
        _targetElev = Mathf.Clamp(elevDeg, 0f, maxElevationDeg);
    }

    private void ApplyElevationInstant(float elevDeg) {
        if (!barrelPivot) return;
        barrelPivot.localRotation = Quaternion.Euler(-elevDeg, 0f, 0f); // Z+ là hướng bắn
    }

    /// <summary>
    /// power: nếu >1.5 coi là vận tốc tuyệt đối (m/s). Nếu ≤1.5 coi là tỷ lệ 0..1 * baseMuzzleVelocity.
    /// spreadYaw/Pitch theo độ.
    /// </summary>
    public void Fire(float power, float spreadYawDeg, float spreadPitchDeg) {
        if (cannonBallPrefab == null || muzzle == null) {
            Debug.LogWarning($"[{name}] Missing cannonBallPrefab or muzzle.");
            return;
        }
        if (!ReadyToFire) return;

        float yaw = Random.Range(-spreadYawDeg, spreadYawDeg);
        float pitch = Random.Range(-spreadPitchDeg, spreadPitchDeg);
        var spreadRot = Quaternion.Euler(pitch, yaw, 0);

        var go = Instantiate(cannonBallPrefab, muzzle.position, muzzle.rotation * spreadRot);
        var rb = go.GetComponent<Rigidbody>() ?? go.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true;

        // ✅ chuẩn hoá theo mô tả
        float v0 = (power > 1.5f) ? power : baseMuzzleVelocity * Mathf.Clamp01(power);
        rb.velocity = (muzzle.rotation * spreadRot) * Vector3.forward * v0;

        var ball = go.GetComponent<Warhead>();
        if (ball) ball.SetupOwner(transform.root.gameObject, 0.35f);

        if (muzzle) muzzle.localPosition = _muzzleLocalDefault - Vector3.forward * recoilDistance;

        if (muzzleFx) muzzleFx.Play(true);
        else if (muzzleFxPrefab) {
            var fx = Instantiate(muzzleFxPrefab, muzzle.position, muzzle.rotation, muzzle);
            fx.Play(true);
            Destroy(fx.gameObject, fx.main.duration + fx.main.startLifetime.constantMax + 0.25f);
        }
        if (fireSfx) fireSfx.Play();

        _reloadTimer = reloadTime;
    }

}
