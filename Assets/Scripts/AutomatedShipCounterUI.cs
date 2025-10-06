using UnityEngine;
using UnityEngine.UI;

public class AutomatedShipCounterUI : MonoBehaviour {
    public Text aliveText;
    public Text totalText;

    private void OnEnable() {
        TrySubscribe();
        Refresh();
        InvokeRepeating(nameof(TrySubscribe), 0.5f, 0.5f); // phòng Registry chưa lên kịp
    }

    private void OnDisable() {
        if (AutomatedShipRegistry.HasInstance)
            AutomatedShipRegistry.Instance.OnCountChanged -= HandleChanged;
        CancelInvoke();
    }

    private void TrySubscribe() {
        if (!AutomatedShipRegistry.HasInstance) return;
        AutomatedShipRegistry.Instance.OnCountChanged -= HandleChanged; // tránh trùng
        AutomatedShipRegistry.Instance.OnCountChanged += HandleChanged;
        Refresh();
        CancelInvoke(nameof(TrySubscribe));
    }

    private void Refresh() {
        if (!AutomatedShipRegistry.HasInstance) return;
        HandleChanged(AutomatedShipRegistry.Instance.AliveCount, AutomatedShipRegistry.Instance.TotalSpawned);
    }

    private void HandleChanged(int alive, int total) {
        if (aliveText) aliveText.text = alive.ToString();
        if (totalText) totalText.text = total.ToString();
    }
}
