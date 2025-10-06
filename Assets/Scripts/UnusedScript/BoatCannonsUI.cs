using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class BoatCannonsUI : MonoBehaviour {
    [Header("Refs")]
    public BroadsideGuns guns;

    [Header("Toggles")]
    public Toggle togglePort;
    public Toggle toggleStarboard;

    [Header("Port (Trái)")]
    [Tooltip("Slider lực bắn (ví dụ min=50..max=200 – tuỳ bạn).")]
    public Slider portPower;
    [Tooltip("Slider góc UI 60..180 (180 = ngang, 60 = ngóc cao).")]
    public Slider portElevation;     // 60..180
    public Text portPowerText;
    public Text portElevText;

    [Header("Starboard (Phải)")]
    public Slider starPower;
    public Slider starElevation;     // 60..180
    public Text starPowerText;
    public Text starElevText;

    [Header("Buttons")]
    public Button fireButton;        // bắn tất cả mạn đang bật

    private bool _bound;

    private void Awake() {
        BindUI();   // luôn bind – không phụ thuộc guns
    }

    private void OnEnable() {
        TryFindGunsIfNull();
        SyncFromGuns(); // đẩy giá trị hiện tại lên UI (nếu có guns)
    }

    private void Start() {
        TryFindGunsIfNull();
        SyncFromGuns();
    }

    private void TryFindGunsIfNull() {
        if (guns == null) {
            guns = FindObjectOfType<BroadsideGuns>();
            if (guns == null)
                Debug.LogWarning("[BoatCannonsUI] Chưa gán 'guns'. Hãy kéo BroadsideGuns vào hoặc để script tự tìm không thấy.");
        }
    }

    private void BindUI() {
        if (_bound) return;

        // Bật/tắt mạn
        if (togglePort) togglePort.onValueChanged.AddListener(v => guns?.SetSideActive(GunSide.Port, v));
        if (toggleStarboard) toggleStarboard.onValueChanged.AddListener(v => guns?.SetSideActive(GunSide.Starboard, v));

        // Power
        if (portPower)
            portPower.onValueChanged.AddListener(v => {
                if (guns != null) guns.SetPower(GunSide.Port, v);
                if (portPowerText) portPowerText.text = $"P {v:0}";
            });

        if (starPower)
            starPower.onValueChanged.AddListener(v => {
                if (guns != null) guns.SetPower(GunSide.Starboard, v);
                if (starPowerText) starPowerText.text = $"P {v:0}";
            });

        // Elevation 60..180
        if (portElevation)
            portElevation.onValueChanged.AddListener(v => {
                if (guns != null) guns.SetElevation(GunSide.Port, v);
                if (portElevText) portElevText.text = $"{v:0}°";
            });

        if (starElevation)
            starElevation.onValueChanged.AddListener(v => {
                if (guns != null) guns.SetElevation(GunSide.Starboard, v);
                if (starElevText) starElevText.text = $"{v:0}°";
            });

        // Fire
        if (fireButton)
            fireButton.onClick.AddListener(() => {
                if (guns == null) { Debug.LogWarning("[BoatCannonsUI] Không có BroadsideGuns để bắn."); return; }
                guns.FireSelectedSides();
            });

        _bound = true;
    }

    private void SyncFromGuns() {
        if (guns == null) return;

        if (togglePort) togglePort.isOn = guns.portActive;
        if (toggleStarboard) toggleStarboard.isOn = guns.starboardActive;

        if (portPower) {
            portPower.value = guns.defaultPowerPort;
            if (portPowerText) portPowerText.text = $"P {portPower.value:0}";
        }

        if (starPower) {
            starPower.value = guns.defaultPowerStarboard;
            if (starPowerText) starPowerText.text = $"P {starPower.value:0}";
        }

        if (portElevation) {
            portElevation.value = Mathf.Clamp(guns.portElevationUi, 60f, 180f);
            if (portElevText) portElevText.text = $"{portElevation.value:0}°";
        }

        if (starElevation) {
            starElevation.value = Mathf.Clamp(guns.starboardElevationUi, 60f, 180f);
            if (starElevText) starElevText.text = $"{starElevation.value:0}°";
        }
    }
}
