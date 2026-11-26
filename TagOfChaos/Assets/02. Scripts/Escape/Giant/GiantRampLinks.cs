using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// §92-2 마녀가 부른 거대 괴물도 하늘 섬으로 오르는 경사로(다리)를 걸어서 건넌다.
// 경사로 폭(약 5 m)이 거대 괴물 몸(반지름 3 m)보다 좁아 거대 괴물 NavMesh에는 경사로가 굽히지 않는다(§89.24에서 못 걷는 곳으로 표시).
// 그래서 경사로마다 윗면 가운데 선(꺾이는 점들)을 재고, 아래 끝(본섬)과 위 끝(고원)의 거대 괴물 길을 NavMesh 연결(link)로 잇는다.
// 길 찾기가 그 연결을 쓰면(Expand) 두 끝 사이에 가운데 선 점들을 끼워 넣어 경사로를 따라 걷게 한다. 경사로 위에서 다시 길을 찾을 때는
// LeaveRamp가 가까운 끝(위·아래 중 목표까지 더 짧은 쪽)까지의 가운데 선을 앞에 붙인다.
public static class GiantRampLinks
{
    public const string GroupName = "Ramps";
    public const float Cell = 0.5f;        // 윗면을 재는 격자(m)
    public const int Erode = 4;            // 가장자리(난간·끝)에서 이 칸 수만큼 안쪽 칸만 가운데 선 후보
    public const float StepRise = 0.35f;   // 이웃 칸 높이 차이가 이보다 크면 끊긴 곳(난간 위·바깥)
    public const float SimplifyError = 0.9f; // 가운데 선을 줄일 때 허용 오차(m) — 0.5 m 격자 계단 모양을 지운다
    public const float EndReach = 8f;      // 경사로 끝에서 거대 괴물 길까지 찾는 거리
    public const float EndOut = 3f;        // 끝에서 이만큼 바깥(본섬·고원 쪽)을 찾는다
    public const float MatchRadius = 2f;   // 길의 꺾임이 연결 끝과 이만큼 가까우면 같은 점
    public const float OnRampRadius = 3f;  // 가운데 선에서 이만큼 안이면 경사로 위
    // §93.A-2 경사로 위치(사람·거대 괴물 공통, 끝 구간 포함): 가운데 선에서 수평 LocateRadius(경사로 폭 절반 2.5 m + 여유 1.5 m),
    // 가운데 선 높이에서 ±LocateHeight 안. 층참·U턴에서 몸이 줄인 선과 3 m 넘게 벌어져도 경사로로 본다(OnRamp 3 m는 거기서 끊겼다).
    public const float LocateRadius = 4f;
    public const float LocateHeight = 3f;

    public class Ramp
    {
        public string Name;
        public Vector3[] Line;    // Bottom(본섬 길 위) → 가운데 선 → Top(고원 길 위)
        public Vector3 Bottom => Line[0];
        public Vector3 Top => Line[Line.Length - 1];
        public float Length;
        public NavMeshLinkInstance Link;
        public float[] Cum;       // §93 Line[i]까지 가운데 선 길이(Cumulative 가 채운다)
    }

    private static readonly List<Ramp> ramps = new List<Ramp>();
    public static IReadOnlyList<Ramp> Ramps => ramps;

    // 거대 괴물 NavMesh를 올린 뒤(GiantNavMesh) 부른다. 경사로가 없는 맵은 아무것도 하지 않는다.
    public static void Rebuild(Scene scene)
    {
        Clear();
        if (!GiantNavMesh.Ready || !GiantNavMesh.HasAgentType || !scene.IsValid()) return;
        // §110 T 경사로를 찾는 곳(다형성): 하늘 빵집 "Ramps" 묶음(격자 가운데 선) · 진저브레드 시계탑 나선(나선 따라가기)
        foreach (IRampSource src in Sources)
            foreach (RampShape shape in src.Find(scene))
                AddRamp(shape.Name, shape.Mid, shape.RequireBothEnds);
        if (ramps.Count > 0) Debug.Log($"[GiantRamp] {ramps.Count} ramp link(s) for the giant in {scene.name}.");
    }

    public static void Clear()
    {
        foreach (Ramp r in ramps) if (NavMesh.IsLinkValid(r.Link)) NavMesh.RemoveLink(r.Link);
        ramps.Clear();
    }

    public static readonly IRampSource[] Sources = { new GroupRampSource(), new HelixRampSource() };

    // 가운데 선 mid(아래 → 위)를 거대 괴물 길에 잇는다. requireBothEnds = false면(나선 — 위 끝이 시계탑 안이라 거대 괴물 길이 없다)
    // 닿는 끝만 잇고 NavMesh 연결은 만들지 않는다(대상이 그 위에 있을 때 끝에서 가운데 선을 따라 올라간다 — GiantBrain.RouteToRamp).
    private static void AddRamp(string name, List<Vector3> mid, bool requireBothEnds)
    {
        if (mid == null || mid.Count < 2) { Debug.LogWarning($"[GiantRamp] {name}: no centre line."); return; }
        Vector3 outBottom = mid[0] + Flat(mid[0] - mid[1]) * EndOut;
        Vector3 outTop = mid[mid.Count - 1] + Flat(mid[mid.Count - 1] - mid[mid.Count - 2]) * EndOut;
        bool hasBottom = GiantNavMesh.Sample(outBottom, EndReach, out Vector3 bottom) && Mathf.Abs(bottom.y - mid[0].y) <= 2f;
        bool hasTop = GiantNavMesh.Sample(outTop, EndReach, out Vector3 top) && Mathf.Abs(top.y - mid[mid.Count - 1].y) <= 2f;
        if (!hasBottom) bottom = mid[0];
        if (!hasTop) top = mid[mid.Count - 1];
        if ((requireBothEnds && !(hasBottom && hasTop)) || (!hasBottom && !hasTop))
        {
            Debug.LogWarning($"[GiantRamp] {name}: an end has no giant path nearby (bottom {mid[0]}, top {mid[mid.Count - 1]}).");
            return;
        }
        var line = new List<Vector3> { bottom };
        line.AddRange(mid);
        line.Add(top);
        var r = new Ramp { Name = name, Line = line.ToArray(), Length = PathLength(line) };
        if (!(hasBottom && hasTop)) { ramps.Add(r); return; }   // 한쪽만 닿는 경사로: 연결 없이 가운데 선만
        float straight = Vector3.Distance(bottom, top);
        r.Link = NavMesh.AddLink(new NavMeshLinkData
        {
            startPosition = bottom,
            endPosition = top,
            width = 0f,
            costModifier = straight > 0.1f ? Mathf.Max(1f, r.Length / straight) : 1f, // 실제 걷는 길이만큼 비싸게
            bidirectional = true,
            area = 0,
            agentTypeID = GiantNavMesh.AgentTypeId,
        });
        if (!NavMesh.IsLinkValid(r.Link)) { Debug.LogWarning($"[GiantRamp] {name}: link was not added."); return; }
        ramps.Add(r);
    }

    // 윗면 가운데 선: 위에서 격자로 쏘아 윗면 높이를 재고, 가장자리에서 Erode 칸 안쪽만 남긴 뒤
    // 가장 낮은 칸에서 이어진 칸을 따라(너비 우선) 가장 높은 칸까지의 길을 줄여서 돌려준다.
    public static List<Vector3> CenterLine(List<Collider> colliders)
    {
        Bounds b = colliders[0].bounds;
        foreach (Collider c in colliders) b.Encapsulate(c.bounds);
        int nx = Mathf.CeilToInt(b.size.x / Cell) + 1, nz = Mathf.CeilToInt(b.size.z / Cell) + 1;
        var height = new float[nx, nz];
        var has = new bool[nx, nz];
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                var ray = new Ray(new Vector3(b.min.x + i * Cell, b.max.y + 5f, b.min.z + k * Cell), Vector3.down);
                float best = float.MinValue;
                foreach (Collider c in colliders)
                    if (c.Raycast(ray, out RaycastHit hit, b.size.y + 10f) && hit.normal.y > 0.7f && hit.point.y > best) best = hit.point.y;
                if (best > float.MinValue) { height[i, k] = best; has[i, k] = true; }
            }
        var keep = new bool[nx, nz];
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                if (!has[i, k]) continue;
                bool ok = true;
                for (int di = -Erode; di <= Erode && ok; di++)
                    for (int dk = -Erode; dk <= Erode && ok; dk++)
                    {
                        int a = i + di, c = k + dk;
                        if (a < 0 || c < 0 || a >= nx || c >= nz || !has[a, c]) { ok = false; break; }
                        if (Mathf.Abs(height[a, c] - height[i, k]) > StepRise * Mathf.Max(Mathf.Abs(di), Mathf.Abs(dk)) + 0.05f) ok = false;
                    }
                keep[i, k] = ok;
            }
        int si = -1, sk = -1;
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
                if (keep[i, k] && (si < 0 || height[i, k] < height[si, sk])) { si = i; sk = k; }
        if (si < 0) return new List<Vector3>();
        var parent = new int[nx, nz];
        var seen = new bool[nx, nz];
        var queue = new Queue<int>();
        queue.Enqueue(si * nz + sk);
        seen[si, sk] = true;
        parent[si, sk] = -1;
        int far = si * nz + sk;
        while (queue.Count > 0)
        {
            int cur = queue.Dequeue(), ci = cur / nz, ck = cur % nz;
            for (int di = -1; di <= 1; di++)
                for (int dk = -1; dk <= 1; dk++)
                {
                    int a = ci + di, c = ck + dk;
                    if ((di == 0 && dk == 0) || a < 0 || c < 0 || a >= nx || c >= nz || !keep[a, c] || seen[a, c]) continue;
                    if (Mathf.Abs(height[a, c] - height[ci, ck]) > StepRise) continue;
                    seen[a, c] = true;
                    parent[a, c] = cur;
                    queue.Enqueue(a * nz + c);
                    if (height[a, c] > height[far / nz, far % nz]) far = a * nz + c;
                }
        }
        var cells = new List<Vector3>();
        for (int cur = far; cur >= 0; cur = parent[cur / nz, cur % nz])
            cells.Add(new Vector3(b.min.x + (cur / nz) * Cell, height[cur / nz, cur % nz], b.min.z + (cur % nz) * Cell));
        cells.Reverse();
        return Simplify(cells, SimplifyError);
    }

    // 꺾이는 점만 남긴다(더글러스-포이커, 3차원 거리).
    public static List<Vector3> Simplify(List<Vector3> points, float error)
    {
        if (points.Count < 3) return new List<Vector3>(points);
        var keep = new bool[points.Count];
        keep[0] = keep[points.Count - 1] = true;
        var stack = new Stack<Vector2Int>();
        stack.Push(new Vector2Int(0, points.Count - 1));
        while (stack.Count > 0)
        {
            Vector2Int s = stack.Pop();
            float worst = 0f;
            int at = -1;
            for (int i = s.x + 1; i < s.y; i++)
            {
                float d = DistanceToSegment(points[i], points[s.x], points[s.y]);
                if (d > worst) { worst = d; at = i; }
            }
            if (at < 0 || worst <= error) continue;
            keep[at] = true;
            stack.Push(new Vector2Int(s.x, at));
            stack.Push(new Vector2Int(at, s.y));
        }
        var result = new List<Vector3>();
        for (int i = 0; i < points.Count; i++) if (keep[i]) result.Add(points[i]);
        return result;
    }

    // 길(NavMesh 꺾임)에 경사로 연결이 들어 있으면 두 끝 사이에 가운데 선 점을 끼워 넣는다(내려갈 때는 거꾸로).
    public static Vector3[] Expand(Vector3[] corners) => Expand(corners, ramps);

    public static Vector3[] Expand(Vector3[] corners, IReadOnlyList<Ramp> list)
    {
        if (corners == null || corners.Length < 2 || list == null || list.Count == 0) return corners;
        var result = new List<Vector3>(corners.Length + 16);
        for (int i = 0; i < corners.Length; i++)
        {
            result.Add(corners[i]);
            if (i + 1 >= corners.Length) break;
            foreach (Ramp r in list)
            {
                bool up = Near(corners[i], r.Bottom) && Near(corners[i + 1], r.Top);
                bool down = !up && Near(corners[i], r.Top) && Near(corners[i + 1], r.Bottom);
                if (!up && !down) continue;
                int n = r.Line.Length;
                for (int j = 1; j < n - 1; j++) result.Add(up ? r.Line[j] : r.Line[n - 1 - j]);
                break;
            }
        }
        return result.ToArray();
    }

    // 경사로 위(가운데 선 OnRampRadius 안)면 true와 함께 그 경사로·가장 가까운 구간 번호(Line[seg]~Line[seg+1])를 준다.
    public static bool OnRamp(Vector3 p, out Ramp ramp, out int seg) => OnRamp(p, ramps, out ramp, out seg);

    public static bool OnRamp(Vector3 p, IReadOnlyList<Ramp> list, out Ramp ramp, out int seg)
    {
        ramp = null;
        seg = -1;
        float best = OnRampRadius;
        if (list == null) return false;
        foreach (Ramp r in list)
            for (int i = 1; i < r.Line.Length - 2; i++) // 두 끝 구간(본섬·고원 길 위)은 경사로가 아니다
            {
                float d = DistanceToSegment(p, r.Line[i], r.Line[i + 1]);
                if (d >= best) continue;
                best = d;
                ramp = r;
                seg = i;
            }
        return ramp != null;
    }

    // §93-1 경사로 양 끝 구간(Line[0]~Line[1], Line[n-2]~Line[n-1]) 안이면 true. OnRamp가 빼는 구간이다.
    public static bool OnRampEnd(Vector3 p, out Ramp ramp, out int seg) => OnRampEnd(p, ramps, out ramp, out seg);

    public static bool OnRampEnd(Vector3 p, IReadOnlyList<Ramp> list, out Ramp ramp, out int seg)
    {
        ramp = null;
        seg = -1;
        float best = OnRampRadius;
        if (list == null) return false;
        foreach (Ramp r in list)
        {
            int n = r.Line.Length;
            if (n < 2) continue;
            int last = n - 2;
            for (int k = 0; k < 2; k++)
            {
                int i = k == 0 ? 0 : last;
                if (k == 1 && last == 0) break;
                float d = DistanceToSegment(p, r.Line[i], r.Line[i + 1]);
                if (d >= best) continue;
                best = d;
                ramp = r;
                seg = i;
            }
        }
        return ramp != null;
    }

    // ---------------- §93.A 경사로 위 자리(가운데 선 위 거리) ----------------

    // Line[i]까지 가운데 선 길이. 처음 부를 때 채운다.
    public static float[] Cumulative(Ramp r)
    {
        if (r.Cum != null && r.Cum.Length == r.Line.Length) return r.Cum;
        var c = new float[r.Line.Length];
        for (int i = 1; i < c.Length; i++) c[i] = c[i - 1] + Vector3.Distance(r.Line[i - 1], r.Line[i]);
        r.Cum = c;
        return c;
    }

    // p가 경사로 위(끝 구간 포함)면 그 경사로·구간·가운데 선 위 거리(along, Bottom = 0 ~ Top = 길이). 겹친 층은 높이로 가른다.
    public static bool Locate(Vector3 p, out Ramp ramp, out int seg, out float along) => Locate(p, ramps, out ramp, out seg, out along);

    public static bool Locate(Vector3 p, IReadOnlyList<Ramp> list, out Ramp ramp, out int seg, out float along)
    {
        ramp = null;
        seg = -1;
        along = 0f;
        if (list == null) return false;
        float best = LocateRadius;
        foreach (Ramp r in list)
        {
            float[] cum = Cumulative(r);
            for (int i = 0; i < r.Line.Length - 1; i++)
            {
                Vector3 a = r.Line[i], b = r.Line[i + 1];
                Vector2 fa = new Vector2(a.x, a.z), ab = new Vector2(b.x - a.x, b.z - a.z), fp = new Vector2(p.x, p.z);
                float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(fp - fa, ab) / ab.sqrMagnitude) : 0f;
                Vector3 q = Vector3.Lerp(a, b, t);
                if (Mathf.Abs(p.y - q.y) > LocateHeight) continue;
                float d = new Vector2(p.x - q.x, p.z - q.z).magnitude;
                if (d >= best) continue;
                best = d;
                ramp = r;
                seg = i;
                along = cum[i] + t * (cum[i + 1] - cum[i]);
            }
        }
        return ramp != null;
    }

    // 가운데 선 위 거리 along의 점.
    public static Vector3 PointAt(Ramp r, float along)
    {
        float[] cum = Cumulative(r);
        int n = r.Line.Length;
        if (along <= 0f) return r.Line[0];
        if (along >= cum[n - 1]) return r.Line[n - 1];
        for (int i = 0; i < n - 1; i++)
            if (along <= cum[i + 1])
            {
                float len = cum[i + 1] - cum[i];
                return len > 1e-5f ? Vector3.Lerp(r.Line[i], r.Line[i + 1], (along - cum[i]) / len) : r.Line[i + 1];
            }
        return r.Line[n - 1];
    }

    // 가운데 선을 따라 from → to(거리)로 가는 점들: 지나는 꺾임 + 마지막에 to 자리(from 자리는 넣지 않는다).
    public static List<Vector3> LeadBetween(Ramp r, float from, float to)
    {
        float[] cum = Cumulative(r);
        float total = cum[cum.Length - 1];
        from = Mathf.Clamp(from, 0f, total);
        to = Mathf.Clamp(to, 0f, total);
        var lead = new List<Vector3>();
        if (to > from) { for (int i = 0; i < cum.Length; i++) if (cum[i] > from + 0.05f && cum[i] < to - 0.05f) lead.Add(r.Line[i]); }
        else { for (int i = cum.Length - 1; i >= 0; i--) if (cum[i] < from - 0.05f && cum[i] > to + 0.05f) lead.Add(r.Line[i]); }
        lead.Add(PointAt(r, to));
        return lead;
    }

    // 경사로 위 p에서 한쪽 끝까지 가운데 선을 따라가는 점들(p 다음 점부터 끝 점까지).
    public static List<Vector3> LeadTo(Ramp r, int seg, bool toTop)
    {
        var lead = new List<Vector3>();
        if (toTop) for (int j = seg + 1; j < r.Line.Length; j++) lead.Add(r.Line[j]);
        else for (int j = seg; j >= 0; j--) lead.Add(r.Line[j]);
        return lead;
    }

    public static float PathLength(IList<Vector3> p)
    {
        float l = 0f;
        for (int i = 1; i < p.Count; i++) l += Vector3.Distance(p[i - 1], p[i]);
        return l;
    }

    private static bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude <= MatchRadius * MatchRadius;

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.zero;
    }

    public static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return Vector3.Distance(p, a + ab * t);
    }

#if UNITY_EDITOR
    // EditMode 시험용: 연결 없이 경사로 하나를 만든다.
    public static Ramp EditorMakeRamp(string name, Vector3[] line) => new Ramp { Name = name, Line = line, Length = PathLength(line) };
#endif
}
