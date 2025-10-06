using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gom tất cả TurretBattleship theo mạn (Front/Rear), điều khiển hàng loạt.
/// </summary>
[DisallowMultipleComponent]
public class ShipTurretSystem : MonoBehaviour {
    public List<TurretBattleship> frontTurrets = new List<TurretBattleship>();
    public List<TurretBattleship> rearTurrets = new List<TurretBattleship>();

    public bool frontActive = true;
    public bool rearActive = true;

    private void Reset() { AutoCollect(); }

    [ContextMenu("Auto Collect Turrets")]
    public void AutoCollect() {
        frontTurrets.Clear(); rearTurrets.Clear();
        foreach (var t in GetComponentsInChildren<TurretBattleship>(true)) {
            if (t.side == TurretBattleship.Side.Front) frontTurrets.Add(t);
            else rearTurrets.Add(t);
        }
    }

    // ---------- API ----------
    public void SetSideActive(TurretBattleship.Side side, bool on) {
        if (side == TurretBattleship.Side.Front) frontActive = on; else rearActive = on;
    }
    public void SetYaw(TurretBattleship.Side side, float yaw) {
        foreach (var t in ListOf(side)) if (t) t.SetYawDeg(yaw);
    }
    public void AddYaw(TurretBattleship.Side side, float delta) {
        foreach (var t in ListOf(side)) if (t) t.AddYawDeg(delta);
    }
    public void SetPitch(TurretBattleship.Side side, float pitch) {
        foreach (var t in ListOf(side)) if (t) t.SetPitchDeg(pitch);
    }
    public void AddPitch(TurretBattleship.Side side, float delta) {
        foreach (var t in ListOf(side)) if (t) t.AddPitchDeg(delta);
    }
    public void SetPower(TurretBattleship.Side side, float mps) {
        foreach (var t in ListOf(side)) if (t) t.SetPowerMS(mps);
    }
    public void Fire(TurretBattleship.Side side) {
        if (side == TurretBattleship.Side.Front && !frontActive) return;
        if (side == TurretBattleship.Side.Rear && !rearActive) return;

        foreach (var t in ListOf(side)) if (t) t.Fire();
    }
    public void FireBoth() {
        if (frontActive) Fire(TurretBattleship.Side.Front);
        if (rearActive) Fire(TurretBattleship.Side.Rear);
    }

    private List<TurretBattleship> ListOf(TurretBattleship.Side s)
        => (s == TurretBattleship.Side.Front) ? frontTurrets : rearTurrets;
}
