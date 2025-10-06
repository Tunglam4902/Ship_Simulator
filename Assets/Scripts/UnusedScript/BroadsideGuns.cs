using UnityEngine;
using System.Collections;

public enum GunSide { Port = 0, Starboard = 1, Both = 2 }

[DisallowMultipleComponent]
public class BroadsideGuns : MonoBehaviour {
    [Header("Cannons")]
    [Tooltip("Các khẩu pháo mạn trái (Port/Left).")]
    public Cannon[] portCannons;
    [Tooltip("Các khẩu pháo mạn phải (Starboard/Right).")]
    public Cannon[] starboardCannons;

    [Header("Fire Settings")]
    [Tooltip("Độ lệch phương ngang (± độ) – random cho từng khẩu khi bắn loạt.")]
    public float spreadYawDeg = 2f;
    [Tooltip("Độ lệch phương dọc (± độ).")]
    public float spreadPitchDeg = 1f;

    [Header("Default Power (m/s hoặc tỉ lệ)")]
    [Tooltip("Nếu >1.5 coi là m/s; nếu ≤1.5 coi là tỉ lệ 0..1 so với baseMuzzleVelocity.")]
    public float defaultPowerPort = 120f;
    public float defaultPowerStarboard = 120f;

    [Header("Elevation UI (60..180)")]
    [Range(60f, 180f)] public float portElevationUi = 180f;     // 180=ngang
    [Range(60f, 180f)] public float starboardElevationUi = 180f;

    [Header("Side Active")]
    public bool portActive = true;
    public bool starboardActive = true;

    [Header("Sequential Firing")]
    [Tooltip("Khoảng cách giữa 2 khẩu liên tiếp khi bắn tuần tự (s).")]
    public float sequentialInterval = 0.2f;
    [Tooltip("Nếu true, sẽ chờ khẩu chưa sẵn sàng tới khi ReadyToFire; nếu false, bỏ qua khẩu đó.")]
    public bool waitForReady = false;
    [Tooltip("Giới hạn chờ tối đa cho mỗi khẩu (nếu waitForReady=true). 0 = không giới hạn.")]
    public float perGunWaitTimeout = 3f;

    // Coroutines theo mạn để tránh chồng lặp
    private Coroutine _portRoutine;
    private Coroutine _starboardRoutine;

    // ======= API cho UI / code khác =======

    public void SetSideActive(GunSide side, bool on) {
        switch (side) {
            case GunSide.Port: portActive = on; break;
            case GunSide.Starboard: starboardActive = on; break;
            case GunSide.Both: portActive = starboardActive = on; break;
        }
    }
    public void SetSideActive(int sideIndex, bool on) => SetSideActive((GunSide)Mathf.Clamp(sideIndex, 0, 2), on);
    public void SetPortActive(bool on) => SetSideActive(GunSide.Port, on);
    public void SetStarboardActive(bool on) => SetSideActive(GunSide.Starboard, on);

    public void SetPower(GunSide side, float power) {
        if (side == GunSide.Port || side == GunSide.Both) defaultPowerPort = power;
        if (side == GunSide.Starboard || side == GunSide.Both) defaultPowerStarboard = power;
    }
    public void SetPower(int sideIndex, float power) => SetPower((GunSide)Mathf.Clamp(sideIndex, 0, 2), power);
    public void SetPortPower(float power) => SetPower(GunSide.Port, power);
    public void SetStarboardPower(float power) => SetPower(GunSide.Starboard, power);

    public void SetElevation(GunSide side, float uiAngleDeg) {
        uiAngleDeg = Mathf.Clamp(uiAngleDeg, 60f, 180f);
        if (side == GunSide.Port || side == GunSide.Both) portElevationUi = uiAngleDeg;
        if (side == GunSide.Starboard || side == GunSide.Both) starboardElevationUi = uiAngleDeg;
        ApplyElevationToSide(side, uiAngleDeg);
    }
    public void SetElevation(int sideIndex, float uiAngleDeg) => SetElevation((GunSide)Mathf.Clamp(sideIndex, 0, 2), uiAngleDeg);
    public void SetPortElevation(float uiAngleDeg) => SetElevation(GunSide.Port, uiAngleDeg);
    public void SetStarboardElevation(float uiAngleDeg) => SetElevation(GunSide.Starboard, uiAngleDeg);

    // ======= Trigger bắn từ input =======

    public void FireSelectedSides() {
        bool any = false;
        if (portActive) { StartSide(GunSide.Port, defaultPowerPort); any = true; }
        if (starboardActive) { StartSide(GunSide.Starboard, defaultPowerStarboard); any = true; }
        if (!any) Debug.LogWarning("[BroadsideGuns] Chưa bật mạn nào (Port/Starboard).");
    }

    public void FirePort() => StartSide(GunSide.Port, defaultPowerPort);
    public void FireStarboard() => StartSide(GunSide.Starboard, defaultPowerStarboard);
    public void FireBoth() { StartSide(GunSide.Port, defaultPowerPort); StartSide(GunSide.Starboard, defaultPowerStarboard); }

    // ======= Nội bộ =======

    private void Update() {
        ApplyElevationToSide(GunSide.Port, portElevationUi);
        ApplyElevationToSide(GunSide.Starboard, starboardElevationUi);
    }

    private void ApplyElevationToSide(GunSide side, float uiAngleDeg) {
        if (side == GunSide.Port || side == GunSide.Both) ApplyElevationArray(portCannons, uiAngleDeg);
        if (side == GunSide.Starboard || side == GunSide.Both) ApplyElevationArray(starboardCannons, uiAngleDeg);
    }

    private void ApplyElevationArray(Cannon[] arr, float uiAngleDeg) {
        if (arr == null) return;
        foreach (var g in arr) if (g) g.SetElevationFromUiAngle(uiAngleDeg);
    }

    private void StartSide(GunSide side, float power) {
        if (side == GunSide.Port || side == GunSide.Both) {
            if (_portRoutine != null) StopCoroutine(_portRoutine);
            _portRoutine = StartCoroutine(FireArraySequential(portCannons, power, "Port"));
        }
        if (side == GunSide.Starboard || side == GunSide.Both) {
            if (_starboardRoutine != null) StopCoroutine(_starboardRoutine);
            _starboardRoutine = StartCoroutine(FireArraySequential(starboardCannons, power, "Starboard"));
        }
    }

    private IEnumerator FireArraySequential(Cannon[] arr, float power, string label) {
        if (arr == null || arr.Length == 0) yield break;

        int fired = 0;
        for (int i = 0; i < arr.Length; i++) {
            var g = arr[i];
            if (!g) continue;

            // Kiểm tra setup
            if (!g.cannonBallPrefab || !g.muzzle) {
                Debug.LogWarning($"[BroadsideGuns] {label} '{g?.name}' thiếu cannonBallPrefab hoặc muzzle.");
                continue;
            }

            // Tuỳ chọn: chờ sẵn sàng hoặc bỏ qua
            if (waitForReady) {
                float t = 0f;
                while (!g.ReadyToFire) {
                    if (perGunWaitTimeout > 0f && t >= perGunWaitTimeout) break;
                    t += Time.deltaTime;
                    yield return null;
                }
            }

            if (g.ReadyToFire) {
                g.Fire(power, spreadYawDeg, spreadPitchDeg);
                fired++;
            }

            // Giãn cách giữa các khẩu (trừ khi đây là khẩu cuối)
            if (i < arr.Length - 1 && sequentialInterval > 0f)
                yield return new WaitForSeconds(sequentialInterval);
        }

        if (fired == 0)
            Debug.LogWarning($"[BroadsideGuns] {label} không có khẩu nào bắn (đang reload hoặc thiếu setup).");
        else
            Debug.Log($"[BroadsideGuns] {label} fired {fired}/{arr.Length} cannon(s) sequentially. Power={power}");
    }
}
