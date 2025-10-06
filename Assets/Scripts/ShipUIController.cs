using UnityEngine;
using UnityEngine.UI;

public class ShipUIController : MonoBehaviour {
    [Header("Refs")]
    public ShipControlHub hub;       
    public InputField latInput;
    public InputField lonInput;
    public Button startButton;
    public Button stopButton;

    [Header("Geo")]
    public float EarthRadius = 6371000f;

    private void Awake() {
        startButton.onClick.AddListener(OnStart);
        stopButton.onClick.AddListener(OnStop);
    }

    private void OnStart() {
        if (!hub) return;
        if (!float.TryParse(latInput.text, out float lat)) return;
        if (!float.TryParse(lonInput.text, out float lon)) return;

        Vector3 boatPos = hub.align ? hub.align.transform.position : Vector3.zero;
        float x = (lon * EarthRadius * Mathf.PI) / 180f;
        float z = (lat * EarthRadius * Mathf.PI) / 180f;
        Vector3 dest = new Vector3(x, boatPos.y, z);

        hub.StartAutopilot(dest);
    }

    private void OnStop() => hub?.StopAutopilot();
}
