using System.Collections.Generic; 
using Pathfinding;                 
using UnityEngine;               


[RequireComponent(typeof(Seeker))]          
[RequireComponent(typeof(ShipAlignNormal))] 
public class ShipAStarNavigator : MonoBehaviour { 

    [Header("Visual (optional)")]                      
    public LineRenderer pathLine;                      // Vẽ đường đi (polyline) để debug/hình ảnh
    public Transform destinationMarker;                // Marker để hiển thị đích

    [Header("Pure Pursuit")]                           
    [Tooltip("Lookahead cơ bản (m) - khoảng nhìn trước tối thiểu trên đường.")]
    public float lookAheadBase = 25f;                  // L (tối thiểu) – khoảng nhìn trước cơ bản
    [Tooltip("Mỗi 1 m/s tốc độ sẽ cộng thêm bao nhiêu mét lookahead.")]
    public float lookAheadPerSpeed = 3.5f;             // Mỗi m/s tốc độ tăng thêm bao nhiêu mét nhìn trước
    [Tooltip("Giới hạn lookahead tối đa (m).")]
    public float lookAheadMax = 120f;                  // Trần lookahead
    [Tooltip("Cho phép lệch ngang khỏi đường một chút mà không cố kéo về ")]
    public float lateralTolerance = 6f;                

    [Header("Kết thúc hành trình")]                    // Nhóm điều kiện kết thúc
    [Tooltip("Khoảng cách tới đích để dừng.")]
    public float arriveDistance = 120f;                // Khi còn cách đích <= ngưỡng thì dừng

    [Header("Steering")]                                // Nhóm tham số lái
    [Tooltip("Độ nhạy làm mượt lái (cao hơn = phản ứng nhanh).")]
    public float steerResponse = 4f;                   // Hệ số mượt lái (lerp)
    [Tooltip("Giới hạn góc lái mục tiêu. Tránh bẻ ngoặt khi chạy nhanh.")]
    public float maxSteerAngleDeg = 70f;               // Trần góc lái mục tiêu để tránh gắt

    [Header("Speed Control (m/s)")]                     
    [Tooltip("Tốc độ mục tiêu khi đường thẳng.")]
    public float cruiseSpeed = 16f;                    // Vận tốc mục tiêu khi đi thẳng
    [Tooltip("Tốc độ mục tiêu tối thiểu khi cua gắt.")]
    public float slowTurnSpeed = 7f;                   // Vận tốc mục tiêu khi cua gắt (thấp hơn)
    [Tooltip("Góc bắt đầu hạ tốc (độ).")]
    public float turnSlowStart = 12f;                  // Góc bắt đầu giảm tốc
    [Tooltip("Góc đạt hạ tốc tối đa (độ).")]
    public float turnSlowEnd = 75f;                    // Góc mà tại đó giảm tốc tối đa

    [Header("Throttle shaping")]                        
    [Tooltip("Mỗi 1 m/s thiếu hụt → cộng bao nhiêu throttle.")]
    public float accelGain = 0.14f;                    // Gain chuyển thiếu hụt tốc → throttle
    public float throttleResponse = 4f;                // Mượt throttle
    public float minThrottle = 0.10f;                  // Throttle tối thiểu
    public float maxThrottle = 1.00f;                  // Throttle tối đa

    [Header("Goal Snap (điểm đích trên nước)")]        
    public float maxGoalSnapRadius = 800f;             // Bán kính tìm vị trí walkable quanh đích mong muốn
    public int goalSnapSamples = 24;                   // Số mẫu trên vòng tròn tìm snap

    public bool IsRunning { get; private set; }        // trạng thái đang chạy autopilot

    
    private Seeker _seeker;                            // Tham chiếu Seeker (A*)
    private ShipAlignNormal _align;                    // Module điều khiển vật lý/throttle/steer
    private Path _path;                                // Kết quả đường đi (A*)
    private readonly List<Vector3> _points = new List<Vector3>(); // Polyline (tọa độ y gán mực nước)
    private int _progressSeg = 0;                      // Index segment hiện tại (0..n-2)
    private float _progressT = 0f;                     // Vị trí nội suy dọc segment (0..1), tăng đơn điệu
    private float _steerSmoothed, _throttleSmoothed;           // Biến mượt cho steer & throttle

    private void Awake() {                            
        _seeker = GetComponent<Seeker>();              // Lấy Seeker đính kèm
        _align = GetComponent<ShipAlignNormal>();      // Lấy BoatAlignNormal đính kèm
        StopAuto();                                    // Về trạng thái dừng mặc định
    }

    private void Update() {                     
        if (!IsRunning || _path == null || _points.Count < 2) return; // Không có đường hợp lệ thì bỏ

        Vector3 pos = transform.position;              // Vị trí thuyền
        float speed = _align != null ? _align.Velocity.magnitude : 0f; // Tốc độ hiện tại

        // 1) Nếu đã gần đích → dừng
        float distToGoal = Vector3.Distance(pos, _points[_points.Count - 1]); // Khoảng cách tới điểm cuối polyline
        if (distToGoal <= arriveDistance) { StopAuto(); return; }             // Gần đích thì dừng

        // 2) Tìm điểm mục tiêu trên đường bằng Pure Pursuit (nhìn phía trước)
        float L = Mathf.Clamp(lookAheadBase + lookAheadPerSpeed * speed,      // Lookahead thích nghi theo tốc độ
                              lookAheadBase, lookAheadMax);
        AdvanceProgressMonotonic(pos);               // Cập nhật tiến độ trên đường theo hướng tiến (không lùi)
        Vector3 target = GetLookaheadPoint(pos, L);  // Lấy điểm mục tiêu cách ~L m dọc polyline

        // 3) Lái hướng tới target (giới hạn góc lái)
        float signedAng = Vector3.SignedAngle(transform.forward, (target - pos), Vector3.up); // Góc lệch trái/phải
        float clamped = Mathf.Clamp(signedAng, -maxSteerAngleDeg, maxSteerAngleDeg);          // Giới hạn góc lái
        float rawSteer = Mathf.Clamp(clamped / 90f, -1f, 1f);                                 // Chuẩn hóa về [-1..1]
        _steerSmoothed = Mathf.Lerp(_steerSmoothed, rawSteer,                                  // Làm mượt steer
                                    Time.deltaTime * Mathf.Max(0.01f, steerResponse));
        _align._steerBias = _steerSmoothed;                                                    // Gửi steer sang BoatAlignNormal

        // 4) Ga theo tốc độ mục tiêu (hạ khi cua gắt)
        float angAbs = Mathf.Abs(signedAng);                                                   // Biên độ góc cua
        float t = Mathf.InverseLerp(turnSlowStart, turnSlowEnd, angAbs);                       // Mức độ “cua gắt”
        float targetSpd = Mathf.Lerp(cruiseSpeed, slowTurnSpeed, Mathf.Clamp01(t));            // Vận tốc mục tiêu
        float curSpd = speed;                                                                  // Vận tốc hiện tại
        float spdErr = targetSpd - curSpd;                                                     // Sai số tốc
        float cmd = Mathf.Clamp01(minThrottle + accelGain * Mathf.Max(0f, spdErr));            // Throttle theo thiếu hụt

        float targetThrottle = Mathf.Clamp(cmd, minThrottle, maxThrottle);                     // Kẹp throttle
        _throttleSmoothed = Mathf.Lerp(_throttleSmoothed, targetThrottle,                      // Mượt throttle
                                       Time.deltaTime * Mathf.Max(0.01f, throttleResponse));
        _align._throttleBias = _throttleSmoothed;                                              // Gửi throttle sang BoatAlignNormal

        // 5) Vẽ debug line tới target (tuỳ chọn)
        Debug.DrawLine(pos, target, Color.cyan);                                               // Đường debug để xem điểm bám
    }

    
    public void StartAuto(Vector3 worldPos) {                
        if (AstarPath.active == null) { Debug.LogError("[BoatAStar] AstarPath missing in scene."); return; } // Cần có A*
        if (!_seeker.IsDone()) return;                       // Seeker đang bận → bỏ qua

        // Snap start + goal về walkable
        if (!SnapWalkable(transform.position, out var startPos)) { Debug.LogWarning("[BoatAStar] Start not walkable."); return; } // Kiểm tra xuất phát
        if (!TryFindWalkableAround(worldPos, out var goalPos)) { Debug.LogWarning("[BoatAStar] Destination not on/near walkable."); return; } // Tìm đích hợp lệ

        _seeker.StartPath(startPos, goalPos, OnPathComplete); // Yêu cầu A* tính đường, callback OnPathComplete

        if (destinationMarker) {                              // Hiển thị marker đích (nếu có)
            destinationMarker.gameObject.SetActive(true);
            destinationMarker.position = new Vector3(goalPos.x, transform.position.y, goalPos.z);
        }

        if (_align) _align._playerControlled = false; // autopilot nắm quyền (khóa điều khiển tay)
    }

    public void StopAuto() {                                  
        IsRunning = false;                                     
        _points.Clear();                                      // Xóa polyline
        _path = null;                                         // Hủy path
        _progressSeg = 0;                                     // Reset progress
        _progressT = 0f;                                      // Reset t

        if (pathLine) pathLine.positionCount = 0;             // Xóa vẽ đường
        if (destinationMarker) destinationMarker.gameObject.SetActive(false); // Ẩn marker

        if (_align) {                                         // Trả bias lái/ga về 0
            _align._steerBias = 0f;
            _align._throttleBias = 0f;
            // Trả manual do BoatControlHub quản lý khi StopAutopilot()
        }

        _steerSmoothed = 0f;                                  // Reset bộ lọc mượt
        _throttleSmoothed = 0f;                               // Reset bộ lọc mượt
    }


    private void OnPathComplete(Path p) {                     // Callback khi A* tính xong path
        if (p == null || p.error) {                           // Lỗi thì dừng và báo
            Debug.LogWarning("[BoatAStar] Path failed.");
            StopAuto();
            return;
        }

        _path = p;                                            // Lưu lại path
        _points.Clear();                                      // Dọn polyline cũ

        float y = transform.position.y;                       // Lấy cao độ mặt nước hiện tại để “phẳng” polyline
        for (int i = 0; i < p.vectorPath.Count; i++) {        // Duyệt từng điểm trong vectorPath của A*
            var v = p.vectorPath[i];
            _points.Add(new Vector3(v.x, y, v.z));            // Thêm điểm (x,z) giữ y = mực nước
        }

        // Khởi động progress ở segment đầu, gần vị trí hiện tại nhất theo hướng TIẾN
        _progressSeg = 0;                                     // Bắt đầu ở segment 0
        _progressT = 0f;                                      // T = 0 trên segment
        SnapProgressToClosestForward(transform.position);     // Kéo progress tới vị trí gần thuyền nhưng ưu tiên phía trước

        IsRunning = _points.Count >= 2;                       // Cần tối thiểu 2 điểm để có segment
        DrawPath();                                           // Vẽ đường (nếu có LineRenderer)
    }

    private void DrawPath() {                                 // Vẽ polyline lên LineRenderer
        if (!pathLine) return;                                // Không có renderer thì bỏ
        pathLine.positionCount = _points.Count;               // Số điểm
        for (int i = 0; i < _points.Count; i++)               // Gán từng điểm
            pathLine.SetPosition(i, _points[i]);
    }

   
    // Đưa progress (seg,t) tới điểm gần nhất TRƯỚC mặt (không backtrack)
    private void AdvanceProgressMonotonic(Vector3 pos) {      // Cập nhật tiến độ bám đường theo hướng tiến
        // Tăng seg nếu đã vượt
        while (_progressSeg < _points.Count - 2) {            // Chỉ xét khi vẫn còn ít nhất 2 điểm phía sau
            Vector3 a = _points[_progressSeg];                // Đầu segment
            Vector3 b = _points[_progressSeg + 1];            // Cuối segment
            Vector3 ab = b - a;                               // Vector đoạn
            Vector3 ap = pos - a;                             // Vector từ a tới vị trí thuyền
            float t = Mathf.Clamp01(                           // T nội suy gần nhất trên đoạn [a,b]
                Vector3.Dot(ap, ab.normalized) / Mathf.Max(0.001f, ab.magnitude));
            Vector3 closest = a + ab * t;                     // Điểm gần nhất trên đoạn a-b (không dùng sau, nhưng giữ để hiểu)

            // nếu điểm gần nhất nằm gần đầu segment và pos đã vượt xa hơn đầu → cho phép nhảy sang segment sau
            if (Vector3.Dot((pos - b), ab) > 0f) {            // Nếu đã vượt quá b theo hướng ab
                _progressSeg++;                               // Nhảy sang segment kế tiếp
                _progressT = 0f;                              // Reset t về đầu segment mới
            } else {
                // cập nhật t nhưng không giảm seg
                _progressT = Mathf.Max(_progressT, t);        // Tăng t lên nhưng không lùi (đơn điệu)
                break;                                        // Dừng khi đã cập nhật cho segment hiện tại
            }
        }
    }

    // Tìm điểm mục tiêu cách pos ~ L m dọc theo polyline (tính từ progress hiện tại)
    private Vector3 GetLookaheadPoint(Vector3 pos, float L) { // Lấy điểm nhìn trước ~L mét
        int seg = _progressSeg;                               // Bắt đầu từ segment hiện tại
        float t = _progressT;                                 // Và tham số t hiện tại

        // bắt đầu từ điểm tại (seg,t)
        Vector3 cur = VectorOnSegment(seg, t);                // Điểm hiện tại trên polyline (không dùng tiếp, để minh họa)
        float remain = L;                                     // Quãng còn lại cần tiến dọc đường

        // đi dọc các segment phía trước
        while (remain > 0f && seg < _points.Count - 1) {      // Còn quãng cần đi & còn segment phía trước
            Vector3 a = VectorOnSegment(seg, t);              // Điểm bắt đầu của phần còn lại trên segment hiện tại
            Vector3 b = _points[seg + 1];                     // Điểm kết của segment
            float d = Vector3.Distance(a, b);                 // Chiều dài phần còn lại trên segment
            if (d >= remain) {                                // Nếu đủ dài để lấy mục tiêu trong segment này
                // nằm trong segment hiện tại
                float dt = (d < 0.001f) ? 0f : (remain / d);  // Tỉ lệ dt cần tiến thêm
                float newT = Mathf.Clamp01(t + dt);           // Tham số t mới
                Vector3 target = Vector3.Lerp(_points[seg], _points[seg + 1], newT); // Mục tiêu nội suy

                // nắn nhẹ về phía đường nếu lệch ngang lớn
                Vector3 closest = ClosestPointOnSegment(_points[seg], _points[seg + 1], pos); // Điểm gần nhất từ thuyền lên đoạn
                float lateral = Vector3.Distance(closest, pos); // Độ lệch ngang
                if (lateral > lateralTolerance) {
                    target = Vector3.Lerp(target, closest, 0.35f); // Kéo mục tiêu về gần “hành lang” 35%
                }
                return target;                               // Trả về mục tiêu
            }
            // hết segment hiện tại → nhảy sang segment sau
            remain -= d;                                      // Trừ quãng đã đi hết segment
            seg++;                                            // Sang segment tiếp theo
            t = 0f;                                           // T bắt đầu lại từ 0
        }

        // quá L → trả về đích
        return _points[_points.Count - 1];                    // Nếu vượt cuối đường thì trả điểm đích
    }

    private Vector3 VectorOnSegment(int seg, float t) {       // Lấy điểm nội suy trên segment
        seg = Mathf.Clamp(seg, 0, _points.Count - 2);         // Bảo vệ index
        t = Mathf.Clamp01(t);                                 // Bảo vệ t
        return Vector3.Lerp(_points[seg], _points[seg + 1], t); // Trả điểm nội suy
    }

    private void SnapProgressToClosestForward(Vector3 pos) {  // Kéo progress đến vị trí gần pos nhưng ưu tiên phía trước
        // tìm segment/param t cho điểm gần pos nhưng ưu tiên hướng TIẾN (đừng chọn lùi)
        float bestDist = float.MaxValue;                      // Khoảng cách tốt nhất
        int bestSeg = 0; float bestT = 0f;                    // Vị trí tốt nhất

        for (int i = 0; i < _points.Count - 1; i++) {         // Duyệt mọi segment
            Vector3 a = _points[i];                           // Đầu segment
            Vector3 b = _points[i + 1];                       // Cuối segment
            Vector3 ab = b - a;                               // Vector đoạn
            float len = ab.magnitude;                         // Độ dài
            if (len < 0.001f) continue;                       // Bỏ nếu quá ngắn

            float t = Mathf.Clamp01(                           // Tham số t gần nhất theo công thức chiếu
                Vector3.Dot(pos - a, ab) / (len * len) * len);
            Vector3 c = a + ab.normalized * t;                // Điểm gần nhất trên đoạn
            float d = Vector3.Distance(pos, c);               // Khoảng cách từ thuyền tới điểm gần nhất

            // Ưu tiên các segment phía trước (i >= progressSeg)
            if (i < _progressSeg) continue;                   // Không xét các segment phía sau

            if (d < bestDist) { bestDist = d; bestSeg = i; bestT = t / len; } // Cập nhật ứng viên tốt nhất
        }

        _progressSeg = bestSeg;                               // Áp vị trí tốt nhất
        _progressT = Mathf.Clamp01(bestT);                    // Áp t tốt nhất
    }

    private static Vector3 ClosestPointOnSegment(Vector3 a, Vector3 b, Vector3 p) { // Điểm gần nhất từ p lên đoạn [a,b]
        Vector3 ab = b - a;                                   // Vector đoạn
        float t = Vector3.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude); // T tham số theo chiếu
        return a + Mathf.Clamp01(t) * ab;                     // Gò về [0..1] rồi nội suy
    }

  
    private bool SnapWalkable(Vector3 desired, out Vector3 snapped) { // Snap 1 điểm về node walkable gần nhất
        var c = NNConstraint.Default;                         // Tạo constraint mặc định
        c.constrainWalkability = true;                        // Yêu cầu walkable
        c.walkable = true;                                    // Chỉ nhận node walkable
        var nn = AstarPath.active.GetNearest(desired, c);     // Tìm node gần nhất thỏa constraint
        if (nn.node != null && nn.node.Walkable) { snapped = (Vector3)nn.position; return true; } // Thành công
        snapped = desired; return false;                      // Thất bại → trả lại điểm cũ
    }

    private bool TryFindWalkableAround(Vector3 desired, out Vector3 snapped) { // Tìm quanh 1 vòng nếu điểm đích không walkable
        if (SnapWalkable(desired, out snapped)) return true;  // Nếu đích đã walkable → xong

        float y = desired.y;                                  // Lưu y để giữ cao độ mặt nước
        for (int ring = 1; ring <= 4; ring++) {               // Quét 4 vòng bán kính tăng dần
            float r = (maxGoalSnapRadius * ring) / 4f;        // Bán kính vòng hiện tại
            int samples = Mathf.Max(8, goalSnapSamples);      // Số mẫu mỗi vòng
            for (int i = 0; i < samples; i++) {
                float ang = (i / (float)samples) * Mathf.PI * 2f;          // Góc phân bố đều
                Vector3 probe = desired + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r; // Điểm thử
                probe.y = y;                                               // Giữ cao độ
                if (SnapWalkable(probe, out snapped)) return true;         // Nếu tìm được node walkable → dùng
            }
        }
        snapped = desired;                                     // Không tìm thấy → trả lại đích cũ
        return false;                                          // Báo thất bại để caller log warn
    }
    public void SetCruiseSpeed(float v) {                      // API chỉnh cruise speed (giới hạn an toàn)
        cruiseSpeed = Mathf.Clamp(v, 10f, 30f);
    }

    public void SetSlowTurnSpeed(float v) {                    // API chỉnh slow turn speed (không vượt cruise)
        slowTurnSpeed = Mathf.Clamp(v, 10f, cruiseSpeed);
    }
}
