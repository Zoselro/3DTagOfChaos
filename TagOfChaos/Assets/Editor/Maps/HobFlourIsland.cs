using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 천상의 빵집 밀가루 하늘 섬(SubMap_Flour) 바닥과 밀밭(사용자 결정 2026-12-10: "타일 전체를 초록색 땅 1층처럼 하고 난 후 전체를 밀로").
// - 바닥: 섬 타일(IslandTileFloor GroundTiles, 해치 자리 잘린 사본 포함)과 바닥 원판(Floor/SubGround)의 재질만 큰 섬 들판 잔디(M_HQ_Grass)로 바꾼다.
//   메시·충돌·높이·해치 구멍은 그대로(타일·원판은 원래 충돌체가 없다 — 걷는 면은 밑의 고원 메시).
// - 밀밭: 섬 전체(울타리 안 r 66)를 HOB_WheatPatch(충돌체 없음, LOD, GPU 인스턴싱 재질)로 육각 격자로 덮는다.
//   비우는 곳: 재료 건물(QuadrantBuilding 충돌체 + 지붕 밑), 건물 입구 경사판 앞 → 경사로 꼭대기 길, 상자·로켓·무지개 표시·해치 둘레,
//   네 자리(SubSlot_*) 모두의 하늘 대포·착지 자리 둘레(섬 내용은 판마다 다른 자리로 옮겨진다 — MapLayoutRandomizer).
// - 섬 내용은 판마다 옮겨지므로 정적(Batching Static)으로 두지 않는다(HeavenOfBakeryMapBuilder.MarkStatic이 SubMaps를 0으로 둔다). 드로우콜은 재질 인스턴싱이 줄인다.
public static class HobFlourIsland
{
    public const string ContentName = "SubMap_Flour";
    public const string Theme = "Flour";
    public const string GroundMaterial = "Grass";                    // 큰 섬 들판(HOB_Island_Main85)의 잔디 재질 M_HQ_Grass
    public const string WheatPrefab = "HOB_WheatPatch";
    public const string WheatGroup = "WheatFields";
    public const int WheatSeed = 1719;

    public const float WheatSpacing = 2.7f;                          // 육각 격자 간격(포기 폭 3.1 m — 빈틈 없이 겹친다)
    public const float WheatHalf = 1.5f;                             // 포기 반 폭(비움 판정에 더한다)
    public const float WheatRimR = IslandTileFloor.TopRadius;        // 포기 바깥 끝 ≤ 66 m(둘레 울타리 r 67.3 안쪽)
    public const float MarkerKeepR = 2.1f;                           // 상자·로켓·무지개·장식 둘레(예전 FillWheat 규칙 그대로)
    public const float CannonKeepR = 5.5f, LandingKeepR = 4f;        // 하늘 대포(몸통 3.6 × 5.8 m + 계단) · 착지 자리
    public const float PathHalf = 1.6f, DoorApronR = 2.5f;           // 건물 입구 앞 → 경사로 꼭대기 길

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/Rebuild Flour Island Ground And Wheat")]
    public static void Menu() => Debug.Log(RebuildGroundAndWheat());

    // 열린 HeavenOfBakery 씬에서 밀가루 섬 바닥 재질과 밀밭만 다시 만든다(맵 전체 Build 없이). 저장하지 않고 dirty만 표시한다.
    public static string RebuildGroundAndWheat()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "[HobFlourIsland] stop Play Mode first";
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != HeavenOfBakeryMapBuilder.ScenePath) return "[HobFlourIsland] open " + HeavenOfBakeryMapBuilder.ScenePath + " first";
        Transform content = FindInScene(scene, ContentName);
        if (content == null) return "[HobFlourIsland] " + ContentName + " missing";
        int painted = PaintGround(content);
        Physics.SyncTransforms();
        int before = CountWheat(content);
        int wheat = FillWheat(content, new System.Random(WheatSeed));
        EditorSceneManager.MarkSceneDirty(scene);
        return $"[HobFlourIsland] ground renderers -> M_HQ_{GroundMaterial}: {painted}, wheat patches {before} -> {wheat}";
    }

    // ---------------------------------------------------------------- ground

    private static Material Grass() => HobHQBuilder.MaterialFor(GroundMaterial);

    // 섬 타일 재질(IslandTileFloor.Build가 부른다): 밀가루 섬은 모든 재질 칸을 잔디로, 다른 섬은 그대로
    public static Material[] GroundSkin(string theme, Material[] mats)
    {
        if (theme != Theme || mats == null) return mats;
        Material grass = Grass();
        return grass == null ? mats : Enumerable.Repeat(grass, mats.Length).ToArray();
    }

    // 지금 씬의 타일 묶음(GroundTiles)과 바닥 원판(Floor/SubGround) 재질만 바꾼다 — 메시(해치 자리 잘린 사본)는 그대로
    public static int PaintGround(Transform content)
    {
        Material grass = Grass();
        if (grass == null) { Debug.LogWarning($"[HobFlourIsland] M_HQ_{GroundMaterial} missing"); return 0; }
        int n = 0;
        Transform tiles = content.Find("Environment/" + IslandTileFloor.GroupName);
        if (tiles != null)
            foreach (MeshRenderer r in tiles.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.sharedMaterials = GroundSkin(Theme, r.sharedMaterials);
                EditorUtility.SetDirty(r);
                n++;
            }
        Transform floor = content.Find("Floor");
        if (floor != null)
            foreach (MeshRenderer r in floor.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name != "SubGround") continue;
                r.sharedMaterial = grass;
                EditorUtility.SetDirty(r);
                n++;
            }
        return n;
    }

    // ---------------------------------------------------------------- wheat

    private static Transform WheatRoot(Transform content) =>
        HeavenOfBakeryMapBuilder.Group(HeavenOfBakeryMapBuilder.Env(content, "FlourFactory_Decor"), WheatGroup);

    private static int CountWheat(Transform content)
    {
        Transform t = content.Find("Environment/FlourFactory_Decor/" + WheatGroup);
        return t != null ? t.childCount : 0;
    }

    // 육각 격자 칸(섬 로컬 x, z — 순수 계산): 포기 바깥 끝이 rimR 안인 칸만
    public static IEnumerable<Vector2> HexCells(float spacing, float rimR, float half)
    {
        float row = spacing * 0.8660254f;
        int nz = Mathf.CeilToInt(rimR / row), nx = Mathf.CeilToInt(rimR / spacing) + 1;
        for (int j = -nz; j <= nz; j++)
            for (int i = -nx; i <= nx; i++)
            {
                var p = new Vector2(i * spacing + ((j & 1) != 0 ? spacing * 0.5f : 0f), j * row);
                if (p.magnitude + half <= rimR) yield return p;
            }
    }

    // 밀가루 섬 전체 밀밭. 기존 WheatFields 묶음을 비우고 새로 깐다. 깐 포기 수를 돌려준다.
    internal static int FillWheat(Transform content, System.Random rng)
    {
        if (content == null) return 0;
        Transform field = WheatRoot(content);
        foreach (Transform c in field.Cast<Transform>().ToList()) Object.DestroyImmediate(c.gameObject);
        Physics.SyncTransforms();
        WheatKeepOut keep = WheatKeepOut.For(content);
        int n = 0;
        foreach (Vector2 cell in HexCells(WheatSpacing, WheatRimR, WheatHalf))
        {
            if (keep.Blocks(cell) || UnderBuilding(content, cell)) continue;
            float yaw = rng.Next(4) * 90f;
            var at = new Vector3(cell.x + (float)(rng.NextDouble() - 0.5) * 0.3f, 0f, cell.y + (float)(rng.NextDouble() - 0.5) * 0.3f);
            if (HeavenOfBakeryMapBuilder.PutLocal(WheatPrefab, field, at, yaw, false, 0.95f + (float)rng.NextDouble() * 0.12f) != null) n++;
        }
        return n;
    }

    // 재료 건물(QuadrantBuilding) 충돌체가 포기 자리(섬 윗면 + 0.1~1 m)에 걸리거나, 위에서 내려 본 첫 충돌체가 건물(지붕·처마 밑)이면 비운다
    private static bool UnderBuilding(Transform content, Vector2 cell)
    {
        Vector3 c = content.TransformPoint(new Vector3(cell.x, 0.55f, cell.y));
        foreach (Collider col in Physics.OverlapBox(c, new Vector3(WheatHalf, 0.45f, WheatHalf), content.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (col.GetComponentInParent<QuadrantBuilding>() != null) return true;
        return Physics.Raycast(content.TransformPoint(new Vector3(cell.x, 60f, cell.y)), -content.up, out RaycastHit hit, 61f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
               && hit.collider.GetComponentInParent<QuadrantBuilding>() != null;
    }

    internal static Transform FindInScene(Scene scene, string name) =>
        scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == name);

    // 밀을 비우는 곳(섬 로컬 x, z): 원(가운데·반지름)과 길(선분·반 폭). 반지름·반 폭은 포기 가운데까지의 거리.
    private sealed class WheatKeepOut
    {
        private readonly List<(Vector2 c, float r)> circles = new List<(Vector2, float)>();
        private readonly List<(Vector2 a, Vector2 b, float half)> lanes = new List<(Vector2, Vector2, float)>();

        public bool Blocks(Vector2 p) =>
            circles.Any(k => (k.c - p).sqrMagnitude < k.r * k.r) || lanes.Any(l => SegDistance(p, l.a, l.b) < l.half);

        private static Vector2 Flat(Vector3 local) => new Vector2(local.x, local.z);

        private static float SegDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-4f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        public static WheatKeepOut For(Transform content)
        {
            var k = new WheatKeepOut();
            Vector2 Local(Vector3 world) => Flat(content.InverseTransformPoint(world));

            // 상자·로켓·무지개 표시·장식(예전 FillWheat 규칙): 묶음 바로 아래 자식 둘레
            foreach (string g in new[] { "Markers", "Chests", "Deco" })
            {
                Transform t = content.Find(g);
                if (t != null) foreach (Transform c in t) k.circles.Add((Local(c.position), MarkerKeepR));
            }
            Transform env = content.Find("Environment");
            if (env != null)
                foreach (Transform g in env)
                    if (g.name != IslandTileFloor.GroupName)
                        foreach (Transform c in g) if (c.name != WheatGroup) k.circles.Add((Local(c.position), MarkerKeepR));

            // 술래 해치·벽장: 틀 넓이 반 + 포기 반 폭
            foreach (MonsterCloset closet in content.GetComponentsInChildren<MonsterCloset>(true))
            {
                float r = 1f;
                foreach (Renderer rd in closet.GetComponentsInChildren<Renderer>(true)) r = Mathf.Max(r, Mathf.Max(rd.bounds.extents.x, rd.bounds.extents.z));
                k.circles.Add((Local(closet.transform.position), r + WheatHalf));
            }

            // 네 자리 모두의 하늘 대포·착지 자리(자리 로컬 = 그 자리에 온 섬 내용 로컬)
            Scene scene = content.gameObject.scene;
            var slots = HeavenOfBakeryMapBuilder.Slots.Select(s => FindInScene(scene, s.name)).ToArray();
            foreach (Transform t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)))
            {
                bool cannon = t.GetComponent<SkyCannonView>() != null, landing = t.name.StartsWith("SkyLanding_");
                if (!cannon && !landing) continue;
                Transform slot = slots.Where(s => s != null).OrderBy(s => (Flat(s.position) - Flat(t.position)).sqrMagnitude).FirstOrDefault();
                if (slot == null) continue;
                Vector2 l = Flat(slot.InverseTransformPoint(t.position));
                if (l.magnitude > HeavenOfBakeryMapBuilder.SkyR + 2f) continue;
                k.circles.Add((l, cannon ? CannonKeepR : LandingKeepR));
            }

            // 건물 입구 경사판(HobEntryRamps) 앞 → 경사로 꼭대기(자리마다 섬 앞 가장자리) 길. 경사판이 없으면(맵 Build 중) 건물 앞 가운데.
            var doors = new List<Vector2>();
            foreach (BoxCollider box in content.GetComponentsInChildren<BoxCollider>(true))
            {
                if (!box.name.StartsWith(HobEntryRamps.RampName)) continue;
                Vector3 foot = box.transform.TransformPoint(box.center - Vector3.forward * box.size.z * 0.5f);
                doors.Add(Local(foot));
            }
            if (doors.Count == 0) doors.Add(new Vector2(0f, HeavenOfBakeryMapBuilder.BuildingRect.yMin));
            var tops = new List<Vector2>();
            for (int s = 0; s < slots.Length; s++)
            {
                if (slots[s] == null) continue;
                Vector2 top = Flat(slots[s].InverseTransformPoint(HeavenOfBakeryMapBuilder.RampTopEnd(s)));
                if (tops.All(o => (o - top).magnitude > 1f)) tops.Add(top);
            }
            foreach (Vector2 d in doors)
            {
                k.circles.Add((d, DoorApronR + WheatHalf));
                foreach (Vector2 top in tops) k.lanes.Add((d, top, PathHalf + WheatHalf));
            }
            return k;
        }
    }
}
