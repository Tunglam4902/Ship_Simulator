using System.Collections.Generic;
using Pathfinding;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class Battlefield : MonoBehaviour {
    [Header("UI")]
    public RectTransform radarRect;
    public RawImage radarImage;

    [Header("Appearance")]
    public Color islandOutlineColor = new Color(1f, 1f, 1f, 0.9f);
    [Range(1, 3)] public int outlineThickness = 1;
    public bool fillIslands = false;
    public Color islandFillColor = new Color(1f, 1f, 1f, 0.25f);
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.25f);

    [Header("Blips (AI Ships)")]
    public string aiShipTag = "AIShip";
    public Image blipPrefab;              
    public Text labelPrefab;
    public Vector2 labelOffset = new Vector2(10f, 6f);

    [Header("Player Blip")]
    public Transform player;             
    public Image playerBlipPrefab;       
    public Color playerBlipColor = new Color(0.2f, 1f, 0.3f, 1f);
    public Vector2 playerBlipSize = new Vector2(8, 8);

    [Header("Timing / Geo")]
    public float refreshInterval = 0.2f;
    public float EarthRadius = 6371000f;

    [Header("Debug")]
    public bool logWhenRebuilt = false;

    private GridGraph _gg;
    private Texture2D _tex;
    private Rect _worldRectXZ;
    private float _timer;

    private readonly List<Image> _blips = new List<Image>();
    private readonly List<Text> _labels = new List<Text>();

    private Image _playerBlip;

    private void Awake() => HookAstarCallbacks();

    private void OnEnable() {
        Rebuild();
        EnsurePlayerBlip();
    }

    private void OnDisable() {
        UnhookAstarCallbacks();
        ClearBlips();
        if (_playerBlip) _playerBlip.enabled = false;
    }

    // ==== A* callbacks ( OnScanDelegate & OnGraphDelegate) ====
    private void HookAstarCallbacks() {
        if (AstarPath.active == null) return;
        AstarPath.OnPostScan += OnAstarPostScan;      // (AstarPath) =>
        AstarPath.OnGraphPostScan += OnGraphPostScan; // (NavGraph) =>
    }
    private void UnhookAstarCallbacks() {
        if (AstarPath.active == null) return;
        AstarPath.OnPostScan -= OnAstarPostScan;
        AstarPath.OnGraphPostScan -= OnGraphPostScan;
    }
    private void OnAstarPostScan(AstarPath _) => Rebuild();
    private void OnGraphPostScan(NavGraph g) { if (g is GridGraph) Rebuild(); }

    public void ForceRebuildRadar() => Rebuild();

    private void Rebuild() {
        _gg = (AstarPath.active && AstarPath.active.data != null) ? AstarPath.active.data.gridGraph : null;
        if (_gg == null || radarImage == null || radarRect == null) return;

        float sizeX = _gg.width * _gg.nodeSize;
        float sizeZ = _gg.depth * _gg.nodeSize;
        float minX = _gg.center.x - sizeX * 0.5f;
        float minZ = _gg.center.z - sizeZ * 0.5f;
        _worldRectXZ = new Rect(minX, minZ, sizeX, sizeZ);

        int texW = Mathf.Max(2, _gg.width);
        int texH = Mathf.Max(2, _gg.depth);
        if (_tex == null || _tex.width != texW || _tex.height != texH) {
            _tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false, true);
            _tex.wrapMode = TextureWrapMode.Clamp;
            _tex.filterMode = FilterMode.Point;
        }

        var px = new Color[texW * texH];
        for (int i = 0; i < px.Length; i++) px[i] = backgroundColor;

        for (int z = 0; z < _gg.depth; z++) {
            for (int x = 0; x < _gg.width; x++) {
                var node = _gg.GetNode(x, z);
                bool unwalk = node == null || !node.Walkable;

                if (unwalk && fillIslands)
                    SetPixelSafe(px, texW, texH, x, z, islandFillColor);

                if (!unwalk) continue;

                bool leftWater = x > 0 ? _gg.GetNode(x - 1, z)?.Walkable ?? true : true;
                bool rightWater = x < _gg.width - 1 ? _gg.GetNode(x + 1, z)?.Walkable ?? true : true;
                bool downWater = z > 0 ? _gg.GetNode(x, z - 1)?.Walkable ?? true : true;
                bool upWater = z < _gg.depth - 1 ? _gg.GetNode(x, z + 1)?.Walkable ?? true : true;

                if (leftWater || rightWater || downWater || upWater) {
                    for (int dy = -outlineThickness + 1; dy <= outlineThickness - 1; dy++)
                        for (int dx = -outlineThickness + 1; dx <= outlineThickness - 1; dx++)
                            SetPixelSafe(px, texW, texH, x + dx, z + dy, islandOutlineColor);
                }
            }
        }

        _tex.SetPixels(px);
        _tex.Apply(false, false);
        radarImage.texture = _tex;
    }

    private void SetPixelSafe(Color[] px, int w, int h, int x, int y, Color c) {
        if ((uint)x >= (uint)w || ((uint)y >= (uint)h)) return;
        px[y * w + x] = c;
    }

    private void Update() {
        if (_gg == null || radarRect == null) return;
        _timer += Time.deltaTime;
        if (_timer < refreshInterval) return;
        _timer = 0f;

        RefreshBlips();
        RefreshPlayerBlip();
    }

    private void RefreshBlips() {
        var aiObjs = GameObject.FindGameObjectsWithTag(aiShipTag);
        EnsurePool(aiObjs.Length);

        int used = 0;
        foreach (var go in aiObjs) {
            Vector3 p = go.transform.position;
            if (!WorldInRadar(p)) continue;

            Vector2 anchored = WorldToRadarAnchored(p);
            _blips[used].rectTransform.anchoredPosition = anchored;
            _blips[used].enabled = true;

            WorldToLatLong(p, out float lat, out float lon);
            _labels[used].rectTransform.anchoredPosition = anchored + labelOffset;
            _labels[used].text = $"{lat:0.0000}°, {lon:0.0000}°";
            _labels[used].enabled = true;

            used++;
        }

        for (int i = used; i < _blips.Count; i++) {
            _blips[i].enabled = false;
            _labels[i].enabled = false;
        }
    }

    private void EnsurePool(int count) {
        if (blipPrefab == null || labelPrefab == null) return;
        while (_blips.Count < count) {
            var b = Instantiate(blipPrefab, radarRect);
            b.name = "Blip";
            b.enabled = false;
            _blips.Add(b);

            var t = Instantiate(labelPrefab, radarRect);
            t.name = "BlipLabel";
            t.enabled = false;
            _labels.Add(t);
        }
    }

    private void ClearBlips() {
        foreach (var b in _blips) if (b) Destroy(b.gameObject);
        foreach (var t in _labels) if (t) Destroy(t.gameObject);
        _blips.Clear(); _labels.Clear();
    }

    // ===== Player blip =====
    private void EnsurePlayerBlip() {
        if (_playerBlip != null) return;
        if (playerBlipPrefab != null) {
            _playerBlip = Instantiate(playerBlipPrefab, radarRect);
        } else {
            var go = new GameObject("PlayerBlip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(radarRect, false);
            _playerBlip = go.GetComponent<Image>();
            _playerBlip.raycastTarget = false;
        }

        _playerBlip.name = "PlayerBlip";
        _playerBlip.color = playerBlipColor;
        _playerBlip.rectTransform.sizeDelta = playerBlipSize;
        _playerBlip.enabled = false;
    }

    private void RefreshPlayerBlip() {
        if (_playerBlip == null) EnsurePlayerBlip();
        if (_playerBlip == null) return;

        if (player == null) { _playerBlip.enabled = false; return; }

        var p = player.position;
        if (!WorldInRadar(p)) { _playerBlip.enabled = false; return; }

        _playerBlip.enabled = true;
        _playerBlip.rectTransform.anchoredPosition = WorldToRadarAnchored(p);
    }

    // ===== Conversions =====
    private bool WorldInRadar(Vector3 wpos) {
        return wpos.x >= _worldRectXZ.xMin && wpos.x <= _worldRectXZ.xMax &&
               wpos.z >= _worldRectXZ.yMin && wpos.z <= _worldRectXZ.yMax;
    }

    private Vector2 WorldToRadarAnchored(Vector3 wpos) {
        float u = Mathf.InverseLerp(_worldRectXZ.xMin, _worldRectXZ.xMax, wpos.x);
        float v = Mathf.InverseLerp(_worldRectXZ.yMin, _worldRectXZ.yMax, wpos.z);
        var r = radarRect.rect;
        return new Vector2((u - .5f) * r.width, (v - .5f) * r.height);
    }

    private void WorldToLatLong(Vector3 wpos, out float latDeg, out float lonDeg) {
        lonDeg = (wpos.x / EarthRadius) * Mathf.Rad2Deg;
        latDeg = (wpos.z / EarthRadius) * Mathf.Rad2Deg;
    }
}
