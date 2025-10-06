using UnityEngine;                                                

[DisallowMultipleComponent]                                       
public class Scanner : MonoBehaviour {
    [Header("Scanner")]                                           
    public Transform radarOrigin;          // nếu để trống: dùng transform của Boat/Scanner 
    public float rangeMeters = 400f;       // Tầm quét tối đa (m).
    public float sphereRadius = 3.0f;      
    public float heightLift = 2f;          
    public LayerMask hitMask = ~0;         // CHỌN layer là đất/đảo
    public bool debugDraw = true;          

    private Transform Origin => radarOrigin != null ? radarOrigin : transform; // Thuộc tính: lấy điểm gốc phát tia 

    /// Kiểm tra đường thẳng from->to có bị chắn hay không (spherecast).
    public bool LineBlocked(Vector3 from, Vector3 to, out RaycastHit hit) {
        Vector3 start = from + Vector3.up * heightLift;           // Điểm xuất phát = from nhưng nhấc lên 'heightLift'.
        Vector3 dir = (to - from);                                // Hướng/Vector từ from đến to (chưa chuẩn hóa).
        float len = dir.magnitude;                                // Độ dài đoạn from->to.
        if (len < 0.01f) { hit = default; return false; }         // Khoảng cách quá nhỏ → coi như không bị chặn.
        dir /= len;                                               // Chuẩn hóa hướng để dùng cho cast.

        bool blocked = Physics.SphereCast(                        // Thực hiện SphereCast (ống có bán kính 'sphereRadius').
            start, sphereRadius, dir, out hit, len, hitMask);     // Cast tới độ dài 'len' và chỉ va chạm lớp 'hitMask'.
        if (debugDraw) Debug.DrawRay(                             // Vẽ đường tia trong SceneView để debug.
            start, dir * len, blocked ? Color.red : Color.green); // Đỏ nếu chạm, xanh nếu thông thoáng.
        return blocked;                                           // Trả về true nếu bị chặn.
    }

    /// Kiểm tra một hướng từ origin với tầm range có sạch không.
    public bool DirectionClear(Vector3 origin, Vector3 dir, float range, out RaycastHit hit) {
        Vector3 start = origin + Vector3.up * heightLift;         // Nhấc điểm phát lên 'heightLift'.
        return !Physics.SphereCast(                               // Cast sphere theo hướng 'dir' trong khoảng 'range'...
            start, sphereRadius, dir.normalized, out hit, range,  // ...nếu Không chạm (phủ định) → là sạch.
            hitMask);
    }

    /// Quét vòng quạt để thu các điểm va chạm theo collider (dùng cho ước lượng tâm/bán kính).
    public System.Collections.Generic.Dictionary<Collider, System.Collections.Generic.List<Vector3>>
        ScanArcHits(Vector3 origin, Vector3 forward, float halfAngleDeg, float stepDeg, float maxRange) {
        var dict = new System.Collections.Generic.Dictionary<Collider, System.Collections.Generic.List<Vector3>>(); // Kết quả: map Collider→danh sách điểm chạm.
        Vector3 start = origin + Vector3.up * heightLift;         // Nhấc điểm phát lên 'heightLift'.

        for (float a = -halfAngleDeg; a <= halfAngleDeg; a += stepDeg) { // Lặp qua các góc trong quạt [-half, +half] với bước 'stepDeg'.
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * forward;  // Xoay hướng 'forward' quanh trục Y một góc a (độ).
            if (Physics.Raycast(start, dir, out RaycastHit h, maxRange, hitMask)) { // Nếu tia đụng vật cản trong tầm 'maxRange'...
                if (!dict.TryGetValue(h.collider, out var list)) { // Lấy danh sách điểm đang ghi cho collider đó...
                    list = new System.Collections.Generic.List<Vector3>(); // ...nếu chưa có thì tạo mới.
                    dict[h.collider] = list;                      // Lưu vào dictionary.
                }
                list.Add(h.point);                                // Ghi lại vị trí điểm chạm (trên bề mặt collider).
                if (debugDraw) Debug.DrawRay(start, dir * h.distance, Color.yellow); // Vẽ tia tới điểm chạm (vàng).
            } else {
                if (debugDraw) Debug.DrawRay(start, dir * maxRange, new Color(0f, 1f, 0f, 0.3f)); // Không chạm → vẽ tia mờ đến maxRange.
            }
        }
        return dict;                                              // Trả về map collider→các điểm chạm (để ước lượng hình học).
    }
}
