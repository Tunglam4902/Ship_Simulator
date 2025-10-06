using UnityEngine;
using UnityEngine.UI;
using Crest;

public class OceanConfigUI : MonoBehaviour {
    [Header("Target")]
    [SerializeField] OceanRenderer ocean;   // component OceanRenderer

    [Header("UI (tuỳ chọn)")]
    [SerializeField] Slider windSlider;     

    private const float Min = 0f;
    private const float Max = 150f;

    private void Awake() {
        
        if (ocean == null) ocean = OceanRenderer.Instance;

        // Đồng bộ UI ban đầu theo giá trị hiện tại trong script Ocean
        var start = ocean != null ? ocean._globalWindSpeed : 120f;
        SetWind(start, syncUI: true);

        if (windSlider) {
            windSlider.minValue = Min;
            windSlider.maxValue = Max;
            windSlider.onValueChanged.AddListener(v => SetWind(v, syncUI: false));
            windSlider.value = start;
        }
    }

    public void SetWind(float kmh) => SetWind(kmh, syncUI: true);

    private void SetWind(float kmh, bool syncUI) {
        if (ocean == null) return;

        kmh = Mathf.Clamp(kmh, Min, Max);
        ocean._globalWindSpeed = kmh;

        if (syncUI) SyncUI();
    }

    private void SyncUI() {
        if (ocean == null) return;
        if (windSlider && windSlider.value != ocean._globalWindSpeed)
            windSlider.value = ocean._globalWindSpeed;
    }
}
