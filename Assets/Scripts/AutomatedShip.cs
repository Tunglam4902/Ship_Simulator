using UnityEngine;

[DisallowMultipleComponent]
public class AutomatedShip   : MonoBehaviour {
    private bool _registered; // chặn đăng ký lặp

    private void OnEnable() {
        if (!_registered) {
            AutomatedShipRegistry.Instance.Register(this); // báo vào registry
            _registered = true;
        }
    }

    private void OnDisable() {
        if (_registered && AutomatedShipRegistry.HasInstance) {
            AutomatedShipRegistry.Instance.Unregister(this); // báo ra khỏi registry
            _registered = false;
        }
    }
}
