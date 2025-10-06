using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class TurretSideUI : MonoBehaviour {
    public ShipTurretSystem system;
    public TurretBattleship.Side side = TurretBattleship.Side.Front;

    [Header("Yaw")]
    public Text yawText;
    public Button yawStepLeft, yawStepRight;
    public float yawStep = 3f;

    [Header("Pitch")]
    public Text pitchText;
    public Button pitchStepDown, pitchStepUp;
    public float pitchStep = 1.5f;

    [Header("Power (m/s)")]
    public Slider powerSlider;          // Khuyến nghị để 0..1
    public Text powerText;

    [Tooltip("Nếu true: slider 0..1 và sẽ được map sang [min..max]. Nếu false: slider đã là m/s thật.")]
    public bool sliderIsNormalized01 = true;
    public float minPowerMS = 100f;
    public float maxPowerMS = 350f;

    public Button fireButton;

    private void Start() {
        if (!system) system = FindObjectOfType<ShipTurretSystem>();

        // Step control
        if (yawStepLeft) yawStepLeft.onClick.AddListener(() => system?.AddYaw(side, -yawStep));
        if (yawStepRight) yawStepRight.onClick.AddListener(() => system?.AddYaw(side, +yawStep));
        if (pitchStepDown) pitchStepDown.onClick.AddListener(() => system?.AddPitch(side, -pitchStep));
        if (pitchStepUp) pitchStepUp.onClick.AddListener(() => system?.AddPitch(side, +pitchStep));

        // Power control (FIX)
        if (powerSlider) {
            // Đảm bảo slider mượt (không bị whole numbers = 0/1)
            powerSlider.wholeNumbers = false;

            powerSlider.onValueChanged.AddListener(v => {
                float mps = sliderIsNormalized01
                    ? Mathf.Lerp(minPowerMS, maxPowerMS, Mathf.Clamp01(v)) // 0..1 -> m/s
                    : Mathf.Max(0f, v);                                   // m/s trực tiếp
                system?.SetPower(side, mps);
                if (powerText) powerText.text = $"{mps:0} m/s";
            });

            // Đồng bộ lần đầu
            float initMps = sliderIsNormalized01
                ? Mathf.Lerp(minPowerMS, maxPowerMS, Mathf.Clamp01(powerSlider.value))
                : Mathf.Max(0f, powerSlider.value);
            system?.SetPower(side, initMps);
            if (powerText) powerText.text = $"{initMps:0} m/s";
        }

        // Fire control
        if (fireButton) fireButton.onClick.AddListener(() => system?.Fire(side));

        // init text khác
        if (yawText) yawText.text = "Yaw 0°";
        if (pitchText) pitchText.text = "Pitch 0°";

        // luôn active
        system?.SetSideActive(side, true);
    }
}
