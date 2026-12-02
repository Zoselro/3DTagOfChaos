using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// 천상의 빵집 재료 건물 받침대·턱에 몸이 묻힘(Request1009Plan.md §103.8 — 사용자 보고: 아몬드 공장 옆문 앞 붉은 턱 속에 허리까지 묻힘).
// 원인: 건물 충돌체(COL_*_Shell)는 속이 빈 껍데기 메시라 보이는 받침대·턱(높이 1~2.5 m) 윗면에 띄엄띄엄만 있고 옆면이 없다 —
// 빈 칸으로 들어가면 땅(0 m)을 밟은 채 받침대 속을 걷는다. 다섯 건물에 18~69 m²씩.
// 고침: 건물 둘레를 0.5 m 격자로 위에서 쏴 "보이는 면(땅 + MinHeight ~ MaxHeight)이 충돌 바닥보다 Gap 넘게 높은" 칸을 찾고,
// 그 칸을 땅부터 보이는 높이까지 꽉 찬 상자(COL_PlinthFill)로 채운다 — 겉모습대로 벽·턱이 된다. 같은 높이 이웃 칸은 한 상자로 묶는다.
// 또 껍데기 윗면만 있고 밑이 빈 칸(옆 빈 칸에서 걸어 들어가 그 밑을 걷던 곳 — 사용자 사진 자리)도 껍데기 바로 아래까지 채운다.
// 상자는 건물 아래(COL_ 이름)라 건물이 부서지면 함께 꺼진다. 입구 경사판(HobEntryRamps)을 먼저 둔 뒤 돌린다(경사판이 있는 칸은 이미 맞다).
public static class HobPlinthFill
{
    public const string GroupName = "COL_PlinthFill";
    public const float Headroom = 1.6f;
    public const float SlopeNormalY = 0.985f;   // 약 10° 넘는 걷는 면 = 비탈
    public const float Cell = 0.5f, Gap = 0.3f, MinHeight = 0.3f, MaxHeight = 2.5f, MergeTolerance = 0.15f;

    public struct Column { public int I, J; public float Top; }

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/§103 Plinth Fill (sunk ledges)")]
    public static void Menu() => Debug.Log(Apply());

    public static string Apply()
    {
        var report = new List<string>();
        foreach (QuadrantBuilding q in Object.FindObjectsByType<QuadrantBuilding>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(x => x.name))
        {
            if (q.gameObject.scene.name != "HeavenOfBakery") continue;
            Transform old = q.transform.Find(GroupName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Physics.SyncTransforms();
            List<Column> cols = Sunk(q);
            List<Column> flanks = RampFlanks(q);
            cols = Combine(cols, flanks);
            int boxes = Build(q, cols);
            Physics.SyncTransforms();
            report.Add($"{q.name}: {cols.Count} cells ({flanks.Count} beside ramps) → {boxes} boxes, left {Sunk(q).Count}, ramp pits left {RampFlanks(q).Count}");
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return "[HobPlinthFill] " + string.Join(" | ", report);
    }

    // 묻히는 칸(건물 로컬 격자 i, j와 보이는 윗면 높이 — 땅 기준)
    public static List<Column> Sunk(QuadrantBuilding q)
    {
        var result = new List<Column>();
        var empty = new HashSet<(int, int)>();
        var temp = new List<Collider>();
        Bounds area = new Bounds(q.transform.position, Vector3.zero);
        foreach (MeshRenderer mr in q.GetComponentsInChildren<MeshRenderer>(false))
        {
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || mr.name.StartsWith("ESC_Glow")) continue;
            var go = new GameObject("TMP_VIS") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(mr.transform, false);
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            temp.Add(mc);
            area.Encapsulate(mr.bounds);
        }
        Physics.SyncTransforms();
        try
        {
            var set = new HashSet<Collider>(temp);
            float g = q.transform.position.y;
            Vector3 local = q.transform.InverseTransformVector(area.extents);
            int ni = Mathf.CeilToInt((Mathf.Abs(local.x) + 6f) / Cell), nj = Mathf.CeilToInt((Mathf.Abs(local.z) + 6f) / Cell);
            float ext = Mathf.Max(area.extents.x, area.extents.z) + 2f;
            ni = nj = Mathf.CeilToInt(ext / Cell);
            for (int i = -ni; i <= ni; i++)
                for (int j = -nj; j <= nj; j++)
                {
                    Vector3 p = q.transform.TransformPoint(new Vector3(i * Cell, 0f, j * Cell));
                    float vis = float.MinValue, phys = float.MinValue;
                    Collider physCol = null; float physNormalY = 1f;
                    foreach (RaycastHit h in Physics.RaycastAll(new Vector3(p.x, g + MaxHeight + 0.1f, p.z), Vector3.down, MaxHeight + 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        if (set.Contains(h.collider)) vis = Mathf.Max(vis, h.point.y);
                        else if (h.point.y > phys) { phys = h.point.y; physCol = h.collider; physNormalY = h.normal.y; }
                    }
                    if (vis == float.MinValue && phys != float.MinValue && phys - g < 0.1f) { empty.Add((i, j)); continue; }   // 보이는 것 없는 땅(틈 후보)
                    if (vis == float.MinValue || phys == float.MinValue) continue;
                    float top = vis - g;
                    if (top < MinHeight || top >= MaxHeight) continue;
                    if (OpenBelow(p, g, vis, set)) continue;
                    if (physCol != null && physCol.name.StartsWith(HobEntryRamps.RampName)) continue;
                    if (physNormalY < SlopeNormalY) continue;   // 걷는 면이 비탈(입구 경사 — 밀 공장 x −10 m)이면 그 위 보이는 계단을 상자로 쌓지 않는다(턱이 생겨 입구가 막혔다) — 경사판 몫   // 입구 경사판이 걷는 면(턱 뒤쪽이 조금 높은 것은 일부러)   // 차양·처마·문틀 위: 밑에서 보면 아래를 향한 면이 있다(속이 찬 덩어리는 안쪽 면이 뒷면이라 안 맞는다)
                    if (vis - phys > Gap) { result.Add(new Column { I = i, J = j, Top = top }); continue; }   // 보이는 턱에 충돌 바닥이 없다
                    // 껍데기(COL_*_Shell)는 윗면뿐이라 그 밑이 비어 있으면 옆 칸에서 걸어 들어온다 — 밑을 껍데기 바로 아래까지 채운다
                    if (physCol != null && physCol.name.EndsWith("_Shell") && phys - g > MinHeight && HollowBelow(p, g, phys, set))
                        result.Add(new Column { I = i, J = j, Top = Mathf.Min(vis, phys) - g - 0.03f });
                }
        }
        finally { foreach (Collider c in temp) if (c != null) Object.DestroyImmediate(c.gameObject); }
        result.AddRange(CloseGaps(result, empty));
        return result;
    }

    // 같은 칸은 높은 쪽(순수 계산)
    public static List<Column> Combine(List<Column> a, List<Column> b)
    {
        var top = new Dictionary<(int, int), Column>();
        foreach (Column c in a.Concat(b))
            if (!top.TryGetValue((c.I, c.J), out Column old) || c.Top > old.Top) top[(c.I, c.J)] = c;
        return top.Values.ToList();
    }

    // 입구 경사판 옆 구덩이(Request1202Plan.md #2 — 버터 공장 문 앞): 경사판 양옆이 받침대·벽에 둘러싸인 땅(경사판보다 1.5~2.7 m 낮음)이라
    // 경사판에서 옆으로 떨어진 쿠키가 갇혔다(턱 오르기 없음). 경사판 옆 FlankReach 안에서, 경사판 가장자리에 붙은 "경사판 면보다 Gap 넘게 낮은" 칸들을
    // 이어 묶고, 그 묶음이 바깥(FlankReach 끝)까지 열려 있지 않으면(= 둘레가 모두 벽·받침대) 칸마다 옆 경사판 높이까지 채운다.
    // 옆이 열린 경사판(땅으로 내려설 수 있음)은 그대로 둔다.
    public const float FlankReach = 5f;

    public struct FlankCell { public float Ramp, Floor, Lateral; }   // 옆 경사판 면 높이, 걷는 면 높이(땅 기준), 경사판 가장자리에서 떨어진 거리

    public static bool IsRamp(Collider c) => c is BoxCollider && (c.name == HobEntryRamps.RampName || (c.name.StartsWith("COL_BOX_") && c.name.EndsWith("_Ramp")));

    public static List<Column> RampFlanks(QuadrantBuilding q)
    {
        var result = new List<Column>();
        float g = q.transform.position.y;
        foreach (BoxCollider ramp in q.GetComponentsInChildren<BoxCollider>(false).Where(c => c.enabled && IsRamp(c)))
        {
            if (!RampAxes(ramp, out Vector3 center, out Vector3 along, out Vector3 side, out float halfLength, out float halfWidth)) continue;
            Bounds area = ramp.bounds;
            area.Expand(new Vector3(FlankReach * 2f + Cell, 0f, FlankReach * 2f + Cell));
            Vector3 a = q.transform.InverseTransformPoint(area.min), b = q.transform.InverseTransformPoint(area.max);
            int i0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) / Cell), i1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x) / Cell);
            int j0 = Mathf.FloorToInt(Mathf.Min(a.z, b.z) / Cell), j1 = Mathf.CeilToInt(Mathf.Max(a.z, b.z) / Cell);
            var cells = new Dictionary<(int, int), FlankCell>();
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    Vector3 p = q.transform.TransformPoint(new Vector3(i * Cell, 0f, j * Cell));
                    Vector3 flat = new Vector3(p.x - center.x, 0f, p.z - center.z);
                    float u = Vector3.Dot(flat, along), lateral = Mathf.Abs(Vector3.Dot(flat, side)) - halfWidth;
                    if (Mathf.Abs(u) > halfLength || lateral <= 0f || lateral > FlankReach) continue;
                    Vector3 mid = new Vector3(center.x, 0f, center.z) + along * u;
                    if (!ramp.Raycast(new Ray(new Vector3(mid.x, g + 30f, mid.z), Vector3.down), out RaycastHit rh, 60f)) continue;
                    float rampTop = rh.point.y;
                    cells[(i, j)] = new FlankCell { Ramp = rampTop - g, Floor = FloorBelow(new Vector3(p.x, rampTop + 1f, p.z), ramp) - g, Lateral = lateral };
                }
            result.AddRange(FlankPits(cells));
        }
        return result;
    }

    // 경사판 상자의 축: 두께 = 위를 가장 많이 향한 축, 폭 = 남은 둘 중 수평인 축, 길이 = 나머지(기울어진 축). 길이·폭은 수평 반길이.
    private static bool RampAxes(BoxCollider box, out Vector3 center, out Vector3 along, out Vector3 side, out float halfLength, out float halfWidth)
    {
        Transform t = box.transform;
        center = t.TransformPoint(box.center);
        var axes = new[] { t.TransformVector(new Vector3(box.size.x, 0f, 0f)), t.TransformVector(new Vector3(0f, box.size.y, 0f)), t.TransformVector(new Vector3(0f, 0f, box.size.z)) };
        int up = Enumerable.Range(0, 3).OrderByDescending(k => Mathf.Abs(axes[k].normalized.y)).First();
        int[] rest = Enumerable.Range(0, 3).Where(k => k != up).OrderBy(k => Mathf.Abs(axes[k].normalized.y)).ToArray();
        Vector3 w = new Vector3(axes[rest[0]].x, 0f, axes[rest[0]].z), l = new Vector3(axes[rest[1]].x, 0f, axes[rest[1]].z);
        halfWidth = w.magnitude / 2f; halfLength = l.magnitude / 2f;
        side = w.normalized; along = l.normalized;
        return halfWidth > 0.1f && halfLength > 0.1f;
    }

    // from에서 아래로 첫 걷는 면(경사판·트리거 말고). from이 충돌체 속이면 벽(아주 높음).
    private static float FloorBelow(Vector3 from, Collider ramp)
    {
        foreach (Collider c in Physics.OverlapSphere(from, 0.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (c != ramp) return float.MaxValue / 4f;
        float best = float.MinValue / 4f;
        foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (h.collider != ramp && h.point.y > best) best = h.point.y;
        return best;
    }

    // 경사판 옆 칸들 → 채울 칸(순수 계산 — 시험). 경사판 가장자리(Lateral ≤ 1.5칸)의 낮은 칸에서 낮은 칸끼리 이어 묶고,
    // 묶음이 FlankReach 끝(바깥)에 닿지 않으면 둘러싸인 구덩이 — 칸마다 옆 경사판 높이로.
    public static List<Column> FlankPits(Dictionary<(int, int), FlankCell> cells)
    {
        var result = new List<Column>();
        var seen = new HashSet<(int, int)>();
        bool Low(FlankCell c) => c.Floor < c.Ramp - Gap;
        foreach ((int, int) start in cells.Keys.OrderBy(k => k.Item1).ThenBy(k => k.Item2))
        {
            if (seen.Contains(start) || !Low(cells[start]) || cells[start].Lateral > Cell * 1.5f) continue;
            var region = new List<(int, int)>();
            var stack = new Stack<(int, int)>();
            stack.Push(start); seen.Add(start);
            bool open = false;
            while (stack.Count > 0)
            {
                (int i, int j) k = stack.Pop();
                region.Add(k);
                if (cells[k].Lateral > FlankReach - Cell) open = true;
                foreach ((int, int) n in new[] { (k.i + 1, k.j), (k.i - 1, k.j), (k.i, k.j + 1), (k.i, k.j - 1) })
                    if (cells.TryGetValue(n, out FlankCell c) && Low(c) && seen.Add(n)) stack.Push(n);
            }
            if (open) continue;
            foreach ((int i, int j) k in region) result.Add(new Column { I = k.i, J = k.j, Top = cells[k].Ramp });
        }
        return result;
    }

    public const int MaxGapCells = 3;   // 1.5 m 이하 틈만(그보다 넓으면 통로일 수 있다)

    // 양옆(같은 줄, MaxGapCells 칸 안)이 비슷한 높이(±0.4 m)로 채워진 빈 땅 칸 = 턱 사이 좁은 도랑(메시 이음새 틈) — 낮은 쪽 높이로 메운다(순수 계산 — 시험)
    public static List<Column> CloseGaps(List<Column> filled, HashSet<(int, int)> empty)
    {
        var top = new Dictionary<(int, int), float>();
        foreach (Column c in filled) top[(c.I, c.J)] = c.Top;
        var add = new List<Column>();
        foreach ((int i, int j) in empty)
        {
            foreach ((int di, int dj) in new[] { (1, 0), (0, 1) })
            {
                float a = float.NaN, b = float.NaN;
                for (int k = 1; k <= MaxGapCells && float.IsNaN(a); k++) if (top.TryGetValue((i - di * k, j - dj * k), out float t)) a = t; else if (!empty.Contains((i - di * k, j - dj * k))) break;
                for (int k = 1; k <= MaxGapCells && float.IsNaN(b); k++) if (top.TryGetValue((i + di * k, j + dj * k), out float t)) b = t; else if (!empty.Contains((i + di * k, j + dj * k))) break;
                if (float.IsNaN(a) || float.IsNaN(b) || Mathf.Abs(a - b) > 0.4f) continue;
                // 틈 전체 폭이 MaxGapCells 이하인지(양 끝 사이 빈 칸 수)
                int width = 1;
                for (int k = 1; empty.Contains((i - di * k, j - dj * k)); k++) width++;
                for (int k = 1; empty.Contains((i + di * k, j + dj * k)); k++) width++;
                if (width > MaxGapCells) continue;
                add.Add(new Column { I = i, J = j, Top = Mathf.Min(a, b) });
                break;
            }
        }
        return add;
    }

    // 땅 위에서 위로 쏴 보이는 면(아래를 향한 면)에 맞으면 그 위는 지붕·차양이고 밑은 열린 공간
    private static bool OpenBelow(Vector3 p, float g, float vis, HashSet<Collider> visual)
    {
        foreach (RaycastHit h in Physics.RaycastAll(new Vector3(p.x, g + 0.05f, p.z), Vector3.up, vis - g - 0.02f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (visual.Contains(h.collider) && h.point.y - g >= Headroom) return true;   // 그 밑으로 사람이 지나갈 수 있는 높이
        return false;
    }

    // 땅 위 0.15 m ~ 윗면 아래 0.15 m에 (보이는 메시 말고) 충돌체가 하나도 없으면 비어 있다
    private static bool HollowBelow(Vector3 p, float g, float surface, HashSet<Collider> visual)
    {
        float lo = g + 0.15f, hi = surface - 0.15f;
        if (hi <= lo) return false;
        var center = new Vector3(p.x, (lo + hi) / 2f, p.z);
        foreach (Collider c in Physics.OverlapBox(center, new Vector3(Cell * 0.3f, (hi - lo) / 2f, Cell * 0.3f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!visual.Contains(c)) return false;
        return true;
    }

    // 같은 j 줄에서 i가 이어지고 높이가 MergeTolerance 안이면 한 상자(윗면 = 그 중 가장 낮은 높이 — 보이는 면 위로 솟지 않게)
    public static List<(int i0, int i1, int j, float top)> Merge(List<Column> cols)
    {
        var runs = new List<(int, int, int, float)>();
        foreach (var row in cols.GroupBy(c => c.J))
        {
            var sorted = row.OrderBy(c => c.I).ToList();
            int k = 0;
            while (k < sorted.Count)
            {
                int s = k; float lo = sorted[k].Top, hi = sorted[k].Top;
                while (k + 1 < sorted.Count && sorted[k + 1].I == sorted[k].I + 1
                       && Mathf.Max(hi, sorted[k + 1].Top) - Mathf.Min(lo, sorted[k + 1].Top) <= MergeTolerance)
                { k++; lo = Mathf.Min(lo, sorted[k].Top); hi = Mathf.Max(hi, sorted[k].Top); }
                runs.Add((sorted[s].I, sorted[k].I, row.Key, lo));
                k++;
            }
        }
        return runs;
    }

    private static int Build(QuadrantBuilding q, List<Column> cols)
    {
        if (cols.Count == 0) return 0;
        var group = new GameObject(GroupName).transform;
        group.SetParent(q.transform, false);
        Vector3 s = q.transform.lossyScale;
        int n = 0;
        foreach (var (i0, i1, j, top) in Merge(cols))
        {
            var box = group.gameObject.AddComponent<BoxCollider>();
            float x0 = (i0 - 0.5f) * Cell, x1 = (i1 + 0.5f) * Cell, bottom = -0.2f, t = top - 0.02f;   // 보이는 윗면 2 cm 아래(겹쳐 떠 보이지 않게)
            box.center = new Vector3((x0 + x1) / 2f / s.x, (bottom + t) / 2f / s.y, j * Cell / s.z);
            box.size = new Vector3((x1 - x0) / s.x, (t - bottom) / s.y, Cell / s.z);
            n++;
        }
        return n;
    }
}
