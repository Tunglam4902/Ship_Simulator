// AIShipRegistry.cs
using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class AutomatedShipRegistry : MonoBehaviour {
    public static AutomatedShipRegistry Instance { get; private set; }
    public static bool HasInstance => Instance != null;

    public int AliveCount => _alive.Count;
    public int TotalSpawned { get; private set; }

    public event Action<int, int> OnCountChanged; // (alive, totalSpawned)

    readonly HashSet<AutomatedShip> _alive = new HashSet<AutomatedShip>();

    private void Awake() {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void Register(AutomatedShip ship) {
        if (ship == null) return;
        if (_alive.Add(ship)) {
            TotalSpawned++;
            OnCountChanged?.Invoke(_alive.Count, TotalSpawned);
        }
    }

    public void Unregister(AutomatedShip ship) {
        if (ship == null) return;
        if (_alive.Remove(ship)) {
            OnCountChanged?.Invoke(_alive.Count, TotalSpawned);
        }
    }
}
