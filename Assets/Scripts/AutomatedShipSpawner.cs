using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class AutomatedShipSpawner : MonoBehaviour {
    public GameObject aiShipPrefab;
    public int shipCount = 20;
    public float spawnRadius = 3000f;
    public LayerMask avoidMask;
    public Vector3 seaLevel = new Vector3(0, 0, 0);

    private readonly List<GameObject> _spawnedShips = new List<GameObject>();

    private void Start() {
        if (aiShipPrefab == null) {
            Debug.LogError("[AIShipSpawner] Prefab chưa được gán!");
            return;
        }

        StartCoroutine(SpawnRoutine());
    }

    private System.Collections.IEnumerator SpawnRoutine() {
        int spawned = 0;
        int safety = 0;

        while (spawned < shipCount && safety < shipCount * 20) {
            safety++;
            Vector3 pos = transform.position + Random.insideUnitSphere * spawnRadius;
            pos.y = seaLevel.y;

            if (Physics.CheckSphere(pos, 10f, avoidMask)) continue;

            GameObject go = Instantiate(aiShipPrefab, pos, Quaternion.Euler(0, Random.Range(0, 360), 0));
            yield return null; // chờ 1 frame để đảm bảo Awake và OnEnable gọi đúng

            // đảm bảo script AutomatedShip có mặt
            var auto = go.GetComponent<AutomatedShip>();
            if (!auto) {
                auto = go.AddComponent<AutomatedShip>();
                Debug.LogWarning($"[AIShipSpawner] Auto-added AutomatedShip to {go.name}");
            }

            _spawnedShips.Add(go);
            spawned++;
        }

        Debug.Log($"[AIShipSpawner] Spawned {spawned}/{shipCount} ships.");
    }
}
