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
            int boxes = Build(q, cols);
            Physics.SyncTransforms();
            report.Add($"{q.name}: {cols.Count} cells → {boxes} boxes, left {Sunk(q).Count}");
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
