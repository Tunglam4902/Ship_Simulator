using UnityEngine;

public class ShipImpactFx : MonoBehaviour {
    public static void SpawnSmallExplosion(Vector3 pos, Quaternion rot) {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.position = pos;
        go.transform.rotation = rot;
        go.transform.localScale = Vector3.one * 2f;
        var r = go.GetComponent<Renderer>();
        if (r) r.material.color = new Color(1f, 0.5f, 0f, 1f);
        Destroy(go.GetComponent<Collider>());
        Object.Destroy(go, 0.3f);
    }
}
