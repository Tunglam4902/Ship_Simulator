using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI điều chỉnh tốc độ cho người lái (BoatAlignNormal) và autopilot (BoatAStarNavigator).
/// - Player speed: 5..30 m/s
/// - Autopilot cruise/slow-turn: 10..30 m/s
/// Gắn script này vào 1 GameObject trong Canvas (ví dụ "SpeedPanel").
/// Kéo thả các Slider/Text và tham chiếu thuyền vào inspector.
/// </summary>
public class ShipSpeedUI : MonoBehaviour {
    [Header("Refs")]
    public ShipAlignNormal align;             // Kéo Boat (có BoatAlignNormal) vào đây
    public ShipAStarNavigator navigator;      // Kéo Boat (có BoatAStarNavigator) vào đây (nếu có autopilot)

    [Header("Player (manual)")]
    public Slider playerSpeedSlider;          // min=5, max=30
    public Text playerSpeedLabel;           // "Player 15.0 m/s"

    [Header("Autopilot")]
    public Slider autoCruiseSlider;           // min=10, max=30
    public Text autoCruiseLabel;            // "Cruise 16.0 m/s"

    public Slider autoSlowTurnSlider;         // min=10, max=30 (có thể để null nếu không dùng)
    public Text autoSlowTurnLabel;          // "Slow turn 8.0 m/s" (có thể để null)

    [Header("Options")]
    public bool usePlayerPrefs = true;

    private const string PP_PLAYER = "Boat_PlayerTargetSpeed";
    private const string PP_CRUISE = "Boat_Auto_Cruise";
    private const string PP_SLOW = "Boat_Auto_SlowTurn";

    private void Awake() {
        // Đảm bảo min/max đúng yêu cầu
        if (playerSpeedSlider) {
            playerSpeedSlider.minValue = 5f;
            playerSpeedSlider.maxValue = 30f;
        }
        if (autoCruiseSlider) {
            autoCruiseSlider.minValue = 10f;
            autoCruiseSlider.maxValue = 30f;
        }
        if (autoSlowTurnSlider) {
            autoSlowTurnSlider.minValue = 10f;
            autoSlowTurnSlider.maxValue = 30f;
        }

        // Gán event
        if (playerSpeedSlider) playerSpeedSlider.onValueChanged.AddListener(OnPlayerSpeedChanged);
        if (autoCruiseSlider) autoCruiseSlider.onValueChanged.AddListener(OnAutoCruiseChanged);
        if (autoSlowTurnSlider) autoSlowTurnSlider.onValueChanged.AddListener(OnAutoSlowTurnChanged);
    }

    private void Start() {
        // Load mặc định từ component nếu có, sau đó override bằng PlayerPrefs (nếu bật)
        if (align && playerSpeedSlider) playerSpeedSlider.value = Mathf.Clamp(align._playerTargetSpeed, 5f, 30f);
        if (navigator && autoCruiseSlider) autoCruiseSlider.value = Mathf.Clamp(navigator.cruiseSpeed, 10f, 30f);
        if (navigator && autoSlowTurnSlider) autoSlowTurnSlider.value = Mathf.Clamp(navigator.slowTurnSpeed, 10f, 30f);

        if (usePlayerPrefs) {
            if (playerSpeedSlider && PlayerPrefs.HasKey(PP_PLAYER))
                playerSpeedSlider.value = Mathf.Clamp(PlayerPrefs.GetFloat(PP_PLAYER), 5f, 30f);

            if (autoCruiseSlider && PlayerPrefs.HasKey(PP_CRUISE))
                autoCruiseSlider.value = Mathf.Clamp(PlayerPrefs.GetFloat(PP_CRUISE), 10f, 30f);

            if (autoSlowTurnSlider && PlayerPrefs.HasKey(PP_SLOW))
                autoSlowTurnSlider.value = Mathf.Clamp(PlayerPrefs.GetFloat(PP_SLOW), 10f, 30f);
        }

        // Áp giá trị ban đầu xuống component + update label
        if (playerSpeedSlider) OnPlayerSpeedChanged(playerSpeedSlider.value);
        if (autoCruiseSlider) OnAutoCruiseChanged(autoCruiseSlider.value);
        if (autoSlowTurnSlider) OnAutoSlowTurnChanged(autoSlowTurnSlider.value);
    }

    private void OnDestroy() {
        if (!usePlayerPrefs) return;
        if (playerSpeedSlider) PlayerPrefs.SetFloat(PP_PLAYER, playerSpeedSlider.value);
        if (autoCruiseSlider) PlayerPrefs.SetFloat(PP_CRUISE, autoCruiseSlider.value);
        if (autoSlowTurnSlider) PlayerPrefs.SetFloat(PP_SLOW, autoSlowTurnSlider.value);
        PlayerPrefs.Save();
    }

    // ===== Callbacks =====
    private void OnPlayerSpeedChanged(float val) {
        // Clamp và set sang BoatAlignNormal (manual)
        float v = Mathf.Clamp(val, 5f, 30f);
        if (align) align.SetPlayerTargetSpeed(v);
        if (playerSpeedLabel) playerSpeedLabel.text = $"Player {v:0.0} m/s";
    }

    private void OnAutoCruiseChanged(float val) {
        float v = Mathf.Clamp(val, 10f, 30f);
        if (navigator) navigator.SetCruiseSpeed(v);
        if (autoCruiseLabel) autoCruiseLabel.text = $"Cruise {v:0.0} m/s";
    }

    private void OnAutoSlowTurnChanged(float val) {
        float v = Mathf.Clamp(val, 10f, 30f);
        if (navigator) navigator.SetSlowTurnSpeed(v);
        if (autoSlowTurnLabel) autoSlowTurnLabel.text = $"Slow turn {v:0.0} m/s";
    }
}
