using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ShipControlHub : MonoBehaviour {
    public ShipAlignNormal align;
    public ShipAStarNavigator navigator;
    public bool manualOverride = true;   // bật: bấm phím -> tự tắt autopilot
    public float inputDeadzone = 0.05f;

    private void Awake() {
        if (!align) align = GetComponent<ShipAlignNormal>();
        if (!navigator) navigator = GetComponent<ShipAStarNavigator>();
        SetManual(true); // khởi động ở chế độ manual
    }

    private void Update() {
        if (manualOverride && navigator.IsRunning && PlayerGivesInput())
            StopAutopilot(); // chuyển tay lái về người chơi
    }

    public void StartAutopilot(Vector3 dest) {
        if (!align || !navigator) return;
        SetManual(false);
        navigator.StartAuto(dest);
    }

    public void StopAutopilot() {
        if (!align || !navigator) return;
        navigator.StopAuto();
        SetManual(true);
    }

    private void SetManual(bool on) {
        align._playerControlled = on; // BoatAlignNormal sẽ tự đọc WASD khi true
        if (on) { align._steerBias = 0f; align._throttleBias = 0f; }
    }

    private bool PlayerGivesInput() {
#if ENABLE_INPUT_SYSTEM
        float fwd = (Keyboard.current.wKey.isPressed ? 1 : 0) + (Keyboard.current.sKey.isPressed ? -1 : 0);
        float str = (Keyboard.current.aKey.isPressed ? -1 : 0) + (Keyboard.current.dKey.isPressed ? 1 : 0);
#endif
        return Mathf.Abs(fwd) > inputDeadzone || Mathf.Abs(str) > inputDeadzone;
    }
}
