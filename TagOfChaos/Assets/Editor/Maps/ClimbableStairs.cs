using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// 건물 바깥 계단을 쿠키가 오를 수 있게 한다(Request1009Plan.md §100.20).
// 받은(Meshy) 건물은 BuildingFill이 건물 자리를 9 m 상자로 채워 계단·지붕에 못 오르게 막는다. 여기서는 정한 계단 하나만 연다:
//   1) 계단 띠 아래 채움 상자를 "경사판 바로 아래 높이"로 낮춘다 — 계단 밑에 빈 굴(숨을 곳)이 생기지 않는다
//   2) 계단 턱 모서리를 잇는 보이지 않는 경사판(COL_StairRamp) + 꼭대기 평판(COL_StairTop)
//   3) 계단이 닿는 덱 바닥(COL_StairDeck, 덱 높이) — 채움 상자 윗면(9 m)은 덱(9.6 m)보다 낮다
//   4) 계단 양옆·덱 둘레의 보이지 않는 난간(COL_StairGuard_*) — 덱에서 채움 상자 위(건물 속)로 걸어 나가지 못하게
// 좌표는 모두 건물 root 로컬. 여러 번 실행해도 같은 결과(COL_Climb를 지우고 다시 만든다, 채움 상자는 낮추기만 한다).
public static class ClimbableStairs
{
    public const string GroupName = "COL_Climb";
    public const string RampName = "COL_StairRamp", TopName = "COL_StairTop", DeckName = "COL_StairDeck", GuardPrefix = "COL_StairGuard_";
    private const float PlateThickness = 0.2f;
    private const float RampThickness = 2f;      // 경사판은 두꺼운 판 — 52° 경사에 멈춰 서 있다가 다시 걸으면 얇은 판(0.2 m)은 몸이 파고들어 뚫고 빠졌다(Play Mode 실측)
    private const float GuardHeight = 4f;        // 쿠키 점프(1.8 m)·술래 점프로 못 넘는다
    private const float GuardThickness = 0.3f;
    private const float UnderRampGap = 0.05f;    // 낮춘 채움 상자 윗면은 경사판 아래로 이만큼
    private const float MinColumn = 0.15f;       // 이보다 낮은 채움 기둥은 지운다(바닥)
    private const float TopRun = 1.2f;           // 꼭대기 평판 길이(덱 안쪽으로)

    public enum DeckEdge { North, South, West, East }   // +Z, −Z, −X, +X

    // 계단 하나: 발(Foot)·꼭대기(Top)는 계단 가운데 줄의 걷는 면(턱 모서리) 점, Width는 디딤판 폭.
    public sealed class Spec
    {
        public Vector3 Foot, Top;
        public float Width;
        public Vector2 DeckMin, DeckMax;   // 덱 바닥 (x, z)
        public float DeckTop;
        public DeckEdge OpeningEdge = DeckEdge.North;   // 계단이 덱에 들어오는 가장자리
        public float OpeningMin, OpeningMax;            // 그 가장자리를 따라 난간을 비우는 구간(North·South = x, West·East = z)
        public float Approach = 4f;        // 계단 발 앞 채움 상자를 비우는 길이(채움 상자 둘레가 계단 발보다 바깥까지 나와 있다)

        public Vector3 Uphill { get { Vector3 d = Top - Foot; d.y = 0f; return d.normalized; } }
        public Vector3 Side => Vector3.Cross(Vector3.up, Uphill);          // 오르는 방향의 오른쪽
        public float Run { get { Vector3 d = Top - Foot; d.y = 0f; return d.magnitude; } }
        public float SlopeDegrees => Mathf.Atan2(Top.y - Foot.y, Run) * Mathf.Rad2Deg;

        // 계단 띠 안(폭 + 난간)이면 그 자리의 경사판 높이, 밖이면 +∞
        public float RampHeightAt(float x, float z, float extraHalfWidth)
        {
            Vector3 p = new Vector3(x - Foot.x, 0f, z - Foot.z);
            float along = Vector3.Dot(p, Uphill), lateral = Vector3.Dot(p, Side);
            if (Mathf.Abs(lateral) > Width / 2f + extraHalfWidth || along < -Approach || along > Run) return float.PositiveInfinity;
            return Foot.y + Mathf.Max(0f, along) * (Top.y - Foot.y) / Run;
        }
    }

    // 초콜릿 공장 '가마솥(Cauldron)' 건물 오른쪽 철 계단(땅 → 9.6 m 덱, 52°). Unity 실측(디딤판 0.2 m 격자 스캔, §100.20).
    public static readonly Dictionary<string, Spec> ChocolateFactory = new Dictionary<string, Spec>
    {
        ["Cauldron"] = new Spec
        {
            Foot = new Vector3(9.17f, -0.2f, 11.33f),
            Top = new Vector3(13.45f, 9.6f, 4.95f),
            Width = 2.0f,
            DeckMin = new Vector2(10.25f, -2.75f), DeckMax = new Vector2(17.75f, 4.6f), DeckTop = 9.6f,
            OpeningEdge = DeckEdge.North, OpeningMin = 12.4f, OpeningMax = 14.6f,
        },
        // §101 사용자 추가: 재료 건물 '톱니(Gear)' 앞 나무 계단(큰 톱니바퀴와 시계 탱크 사이, 땅 → 9.0 m 층계참, 50.5°, 단 높이 약 1.25 m).
        // 디딤판 0.25 m 격자 스캔: 가운데 줄 x(y) = −9.91 + 0.71y, z(y) = 12.30 − 0.42y(디딤판 높이) + 턱 모서리 0.6 m, 폭 약 2.6 m.
        // 층계참 x −4.5..0.8, z 6.3..9.5 — 계단 꼭대기 띠가 북쪽으로 조금 넘으므로 z 10.3까지, 계단은 서쪽 가장자리로 들어온다.
        ["Gear"] = new Spec
        {
            Foot = new Vector3(-10.48f, -0.2f, 12.64f),
            Top = new Vector3(-3.95f, 9.0f, 8.79f),
            Width = 2.4f,
            // 덱 상자 서쪽 끝 = 계단 꼭대기 줄의 가장 동쪽 점(−3.3) — 더 서쪽이면 상자 옆면이 경사판 위로 0.6~0.8 m 턱이 되어 막혔다(Play Mode).
            // 그 사이 세모는 꼭대기 평판(COL_StairTop)이, 계단 밖은 채움 상자 윗면(9.0 m = 층계참 높이)이 받친다.
            DeckMin = new Vector2(-3.3f, 6.3f), DeckMax = new Vector2(0.8f, 10.3f), DeckTop = 9.0f,
            OpeningEdge = DeckEdge.West, OpeningMin = 7.5f, OpeningMax = 10.3f,
        },
    };

    public static bool TryGet(string key, out Spec spec) => ChocolateFactory.TryGetValue(key, out spec);

    [MenuItem("Tools/TagOfChaos/Maps/Apply Climbable Stairs (Chocolate Factory)")]
    public static void ApplyMenu() => Debug.Log(ApplyToPrefabs());

    public static string ApplyToPrefabs()
    {
        var report = new List<string>();
        foreach (var kv in ChocolateFactory)
        {
            string path = ChocolateFactoryAssets.PrefabPath(kv.Key);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                report.Add(kv.Key + ": " + Apply(root.transform, kv.Value));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        return "[ClimbableStairs] " + string.Join(" | ", report);
    }

    public static string Apply(Transform root, Spec s)
    {
        Transform old = root.Find(GroupName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        int lowered = LowerFill(root, s);

        var group = new GameObject(GroupName).transform;
        group.SetParent(root, false);
        Vector3 up = s.Uphill;
        Vector3 topEnd = s.Top + up * TopRun;
        Plate(group, RampName, s.Foot, s.Top, s.Width, RampThickness).gameObject.AddComponent<StairRampExit>(); // 꼭대기에서 튀어 오르지 않게. 마찰을 높이면(1.5) 오르지도 내려가지도 못했다 — 기본 마찰 그대로(서 있으면 아주 천천히 밀린다)
        Plate(group, TopName, s.Top, topEnd, s.Width, PlateThickness);

        var deck = new GameObject(DeckName).AddComponent<BoxCollider>();
        deck.transform.SetParent(group, false);
        Vector2 dc = (s.DeckMin + s.DeckMax) / 2f, ds = s.DeckMax - s.DeckMin;
        deck.transform.localPosition = new Vector3(dc.x, s.DeckTop - PlateThickness * 1.5f, dc.y);
        deck.size = new Vector3(ds.x, PlateThickness * 3f, ds.y);

        // 계단 양옆 난간: 경사판과 나란히(발 → 꼭대기 평판 끝)
        int guards = 0;
        float off = s.Width / 2f + GuardThickness / 2f;
        foreach (float sign in new[] { -1f, 1f })
        {
            Vector3 o = s.Side * (sign * off);
            Rail(group, GuardPrefix + guards++, s.Foot + o, s.Top + o);
            Rail(group, GuardPrefix + guards++, s.Top + o, topEnd + o);
        }
        // 덱 둘레 난간(계단이 들어오는 가장자리의 입구만 비운다)
        float y = s.DeckTop;
        Vector3 P(float x, float z) => new Vector3(x, y, z);
        foreach (DeckEdge e in new[] { DeckEdge.North, DeckEdge.South, DeckEdge.West, DeckEdge.East })
        {
            bool alongX = e == DeckEdge.North || e == DeckEdge.South;
            float fixedC = e == DeckEdge.North ? s.DeckMax.y : e == DeckEdge.South ? s.DeckMin.y : e == DeckEdge.West ? s.DeckMin.x : s.DeckMax.x;
            float lo = alongX ? s.DeckMin.x : s.DeckMin.y, hi = alongX ? s.DeckMax.x : s.DeckMax.y;
            Vector3 At(float c) => alongX ? P(c, fixedC) : P(fixedC, c);
            if (e != s.OpeningEdge) { Rail(group, GuardPrefix + guards++, At(lo), At(hi)); continue; }
            if (s.OpeningMin - lo > 0.3f) Rail(group, GuardPrefix + guards++, At(lo), At(s.OpeningMin));
            if (hi - s.OpeningMax > 0.3f) Rail(group, GuardPrefix + guards++, At(s.OpeningMax), At(hi));
        }
        return $"slope {s.SlopeDegrees:F0}°, fill boxes re-cut {lowered}, guards {guards}";
    }

    // 보이지 않는 걷는 판: a → b를 윗면 가운데 줄로 하는 상자(두께 thickness, 아래로)
    private static BoxCollider Plate(Transform group, string name, Vector3 a, Vector3 b, float width, float thickness)
    {
        var t = new GameObject(name).transform;
        t.SetParent(group, false);
        Vector3 along = (b - a).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, new Vector3(along.x, 0f, along.z)).normalized;
        Quaternion tilt = Quaternion.LookRotation(along, Vector3.Cross(along, right)); // 윗면 법선은 위쪽(HOB SlopeBox와 같은 꼴)
        t.localPosition = (a + b) / 2f - tilt * Vector3.up * (thickness / 2f);
        t.localRotation = tilt;
        var box = t.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(width, thickness, (b - a).magnitude);
        return box;
    }

    // 보이지 않는 난간: a → b 걷는 면 위로 GuardHeight만큼 선 얇은 벽(기울기는 a → b를 따른다, 벽은 늘 수직으로 선다)
    private static void Rail(Transform group, string name, Vector3 a, Vector3 b)
    {
        var t = new GameObject(name).transform;
        t.SetParent(group, false);
        Vector3 d = b - a;
        Vector3 flat = new Vector3(d.x, 0f, d.z);
        // 벽면은 수직: 길이 방향은 a→b(기울어짐), 두께 방향은 수평 옆
        Vector3 side = Vector3.Cross(Vector3.up, flat.normalized);
        Vector3 vertical = Vector3.Cross(d.normalized, side).normalized;
        if (vertical.y < 0f) vertical = -vertical;
        t.localRotation = Quaternion.LookRotation(d.normalized, vertical);
        // 기울어진 상자는 연직 높이가 cos만큼 줄어든다 — 연직으로 GuardHeight를 넘게 키운다
        float h = GuardHeight / Mathf.Max(0.3f, vertical.y) + 0.6f;
        t.localPosition = (a + b) / 2f + vertical * (h / 2f - 0.6f);
        t.gameObject.AddComponent<BoxCollider>().size = new Vector3(GuardThickness, h, d.magnitude + GuardThickness);
    }

    // 계단 띠 아래 채움 상자를 경사판 아래로 낮춘다(0.5 m 칸마다, 칸 네 모서리 중 가장 낮은 경사판 높이 − 0.05 m).
    private static int LowerFill(Transform root, Spec s)
    {
        Transform fill = root.Find("COL_Fill");
        if (fill == null) return 0;
        float cell = BuildingFill.Cell, half = cell / 2f;
        int changed = 0, serial = 0;
        foreach (BoxCollider box in fill.GetComponentsInChildren<BoxCollider>(true).ToArray())
        {
            Transform t = box.transform;
            Vector3 c = t.localPosition + box.center, size = box.size;
            float bottom = c.y - size.y / 2f, top = c.y + size.y / 2f;
            float x0 = c.x - size.x / 2f, z = c.z;
            int n = Mathf.Max(1, Mathf.RoundToInt(size.x / cell));
            var tops = new float[n];
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                float cx = x0 + (i + 0.5f) * cell, ramp = float.PositiveInfinity;
                for (int k = 0; k < 4; k++)
                    ramp = Mathf.Min(ramp, s.RampHeightAt(cx + (k % 2 == 0 ? -half : half), z + (k < 2 ? -half : half), GuardThickness));
                ramp = Mathf.Min(ramp, s.RampHeightAt(cx, z, GuardThickness));
                tops[i] = Mathf.Min(top, ramp - UnderRampGap);
                if (tops[i] < top - 0.001f) any = true;
            }
            if (!any) continue;
            changed++;
            Object.DestroyImmediate(t.gameObject);
            for (int i = 0; i < n;)
            {
                int j = i;
                while (j + 1 < n && Mathf.Abs(tops[j + 1] - tops[i]) < 0.001f) j++;
                float h = tops[i] - bottom;
                if (h >= MinColumn)
                {
                    var part = new GameObject($"COL_Fill_S{serial++:000}").transform;
                    part.SetParent(fill, false);
                    float px0 = x0 + i * cell, px1 = x0 + (j + 1) * cell;
                    part.localPosition = new Vector3((px0 + px1) / 2f, bottom + h / 2f, z);
                    part.gameObject.AddComponent<BoxCollider>().size = new Vector3(px1 - px0, h, size.z);
                }
                i = j + 1;
            }
        }
        // 이름이 겹치지 않게(다시 실행하면 S 번호를 새로 매긴다)
        int k2 = 0;
        foreach (Transform t in fill) if (t.name.StartsWith("COL_Fill_S")) t.name = $"COL_Fill_S{k2++:000}";
        return changed;
    }
}
