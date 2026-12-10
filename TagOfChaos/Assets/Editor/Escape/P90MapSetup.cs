using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Request1009Plan.md §90 맵 배치:
// T2 술래 벽장(재료 건물마다): Request1202 #26부터 앞문 바깥 땅(ClosetSpotRules). 이미 있는 벽장은 옮기지 않는다(맵마다 에디터에서 맞춘 자리).
public static class P90MapSetup
{
    public const string PrefabDir = "Assets/04. Prefabs/Escape/P90";
    public const string ClosetPrefab = PrefabDir + "/MonsterCloset.prefab";
    public const string HatchPrefab = PrefabDir + "/MonsterHatch.prefab";
    public static readonly string[] Maps = { "CandyForest", "CursedCandyCarnival", "ChocolateFactory", "GingerbreadVillage", "HeavenOfBakery" };

    private static readonly Vector3 ClosetHalf = new Vector3(4.3f, 4.1f, 1.5f);   // 8.6 × 8.2 × 3.0 m
    private const float ClosetBackZ = -1.45f;                                    // 뿌리에서 등판까지
    private static readonly Vector3 ExitHalf = new Vector3(2.4f, 3.3f, 2.2f);     // 앞 나오는 자리(술래 몸)

    [MenuItem("Tools/TagOfChaos/Escape/§90 Build Closet Prefabs")]
    public static string Prefabs()
    {
        if (!AssetDatabase.IsValidFolder("Assets/04. Prefabs/Escape")) AssetDatabase.CreateFolder("Assets/04. Prefabs", "Escape");
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/04. Prefabs/Escape", "P90");
        string a = Build(ClosetPrefab, P90AssetSetup.ItemDir + "/SK_MonsterCloset.fbx", MonsterCloset.Kind.Closet, "Door_L", "Door_R", new Vector3(0f, 0.1f, 0f), new Vector3(0f, 0f, 3.6f));
        string b = Build(HatchPrefab, P90AssetSetup.ItemDir + "/SK_MonsterHatch.fbx", MonsterCloset.Kind.Hatch, "Leaf_L", "Leaf_R", new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0f, 3.4f));
        return a + " " + b;
    }

    private static string Build(string path, string fbx, MonsterCloset.Kind kind, string left, string right, Vector3 stand, Vector3 exit)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (model == null) return "missing " + fbx;
        var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
        try
        {
            GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform l = m.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == left);
            Transform r = m.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == right);
            if (kind == MonsterCloset.Kind.Closet)
            {
                // 몸통만 막는다(문은 열려야 하니 충돌 없음). 몸통 = 모델 뿌리 메시
                MeshFilter body = m.GetComponent<MeshFilter>();
                if (body != null) m.AddComponent<MeshCollider>().sharedMesh = body.sharedMesh;
            }
            var st = new GameObject("Stand").transform; st.SetParent(root.transform, false); st.localPosition = stand;
            var ex = new GameObject("Exit").transform; ex.SetParent(root.transform, false); ex.localPosition = exit;
            root.AddComponent<MonsterCloset>().EditorSetup(kind, st, ex, l, r);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return System.IO.Path.GetFileName(path) + (l != null && r != null ? " ok" : " (doors missing)");
        }
        finally { Object.DestroyImmediate(root); }
    }

    [MenuItem("Tools/TagOfChaos/Escape/§90 Place Monster Closets (all maps)")]
    public static string PlaceAll()
    {
        var log = new List<string>();
        Prefabs();
        foreach (string map in Maps)
        {
            var scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
            log.Add(map + ": " + PlaceInScene());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        string s = "[P90MapSetup] " + string.Join(" | ", log);
        Debug.Log(s);
        return s;
    }

    // Request1202 #26: 이미 벽장이 있는 건물은 그대로 둔다(맵마다 에디터에서 맞춘 자리를 지키려고 다시 실행해도 옮기지 않는다).
    // 벽장이 없는 건물만 앞문 바깥 땅(ClosetSpotRules)에 새로 놓고, 자리가 없으면 경고만 남기고 놓지 않는다.
    public static string PlaceInScene()
    {
        Physics.SyncTransforms();
        List<Vector3> markers = Markers();
        var parts = new List<string>();
        foreach (QuadrantBuilding q in Object.FindObjectsByType<QuadrantBuilding>(FindObjectsSortMode.None).OrderBy(b => b.name))
        {
            if (MonsterCloset.For(q.transform) != null) { parts.Add(q.name + " kept"); continue; }
            if (!TryOutsideFront(q, markers, out Vector3 pos, out Quaternion rot))
            {
                Debug.LogWarning($"[P90MapSetup] {q.name}: no closet spot outside the front door - not placed.");
                parts.Add(q.name + " none");
                continue;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ClosetPrefab);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, q.transform);
            go.name = "MonsterCloset_" + q.name.Replace("Building_", "");
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = new Vector3(1f / q.transform.lossyScale.x, 1f / q.transform.lossyScale.y, 1f / q.transform.lossyScale.z);
            Physics.SyncTransforms();
            parts.Add($"{q.name} closet {Vector3.Distance(pos, q.RepairPoint):F1}m");
        }
        return string.Join(", ", parts);
    }

    private static float FloorAt(Vector3 p, float from = 3f) =>
        Physics.Raycast(p + Vector3.up * from, Vector3.down, out RaycastHit h, from + 6f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;

    private static bool Free(Vector3 center, Vector3 half, Quaternion rot) =>
        !Physics.CheckBox(center, half, rot, ~0, QueryTriggerInteraction.Ignore);

    // 상자·무지개 상자·로켓·스폰 표시(벽장이 이들에서 ClosetSpotRules.MarkerGap 넘게 떨어져야 한다).
    private static List<Vector3> Markers()
    {
        var list = new List<Vector3>();
        foreach (MaterialChest c in Object.FindObjectsByType<MaterialChest>(FindObjectsInactive.Include, FindObjectsSortMode.None)) list.Add(c.transform.position);
        foreach (RainbowChest c in Object.FindObjectsByType<RainbowChest>(FindObjectsInactive.Include, FindObjectsSortMode.None)) list.Add(c.transform.position);
        foreach (SpyRocket r in Object.FindObjectsByType<SpyRocket>(FindObjectsInactive.Include, FindObjectsSortMode.None)) list.Add(r.transform.position);
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.StartsWith(SceneSpawnPoints.Cookie) || t.name.StartsWith(SceneSpawnPoints.Monster)) list.Add(t.position);
        return list;
    }

    // 건물 평면 틀(원점 = 뿌리, +Z = 건물 앞 = 앞문 쪽 — 재료 건물은 앞문이 뿌리 앞을 본다)의 모양 꼭짓점. 벽장·입자는 뺀다.
    private static List<Vector2> FlatCorners(QuadrantBuilding q, Vector3 origin, Vector3 right, Vector3 fwd)
    {
        var list = new List<Vector2>();
        foreach (Renderer r in q.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r.GetComponentInParent<MonsterCloset>() != null) continue;
            Bounds b = r.localBounds;
            Matrix4x4 m = r.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                Vector3 w = m.MultiplyPoint3x4(c) - origin;
                list.Add(new Vector2(Vector3.Dot(w, right), Vector3.Dot(w, fwd)));
            }
        }
        return list;
    }

    // 앞문 바깥 벽장 자리: ClosetSpotRules 후보를 좋은 순서로 보며 — 바닥이 평평, 벽장 몸(8.2 m, 위로 7 m 넘게)이 빔,
    // 나오는 자리에 술래가 설 수 있음, 표시에서 5 m 넘게 떨어짐. 처음 맞는 후보를 쓴다.
    private static bool TryOutsideFront(QuadrantBuilding q, List<Vector3> markers, out Vector3 best, out Quaternion bestRot)
    {
        best = default; bestRot = Quaternion.identity;
        Vector3 origin = q.transform.position;
        Vector3 fwd = Vector3.ProjectOnPlane(q.transform.forward, Vector3.up);
        if (fwd.sqrMagnitude < 1e-6f) return false;
        fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        Quaternion frame = Quaternion.LookRotation(fwd, Vector3.up);
        float front = ClosetSpotRules.FrontReach(FlatCorners(q, origin, right, fwd));
        var half = new Vector2(ClosetHalf.x, ClosetHalf.z);
        var four = new Vector2[4];
        foreach (ClosetSpotRules.Spot s in ClosetSpotRules.Candidates(front, 0f, half))
        {
            Vector3 p = origin + right * s.Local.x + fwd * s.Local.y;
            float fy = FloorAt(new Vector3(p.x, origin.y + 0.5f, p.z));
            if (float.IsNaN(fy) || Mathf.Abs(fy - origin.y) > 3f) continue;
            var f = new Vector3(p.x, fy, p.z);
            if (!ClosetSpotRules.FarFromMarkers(f, markers, ClosetSpotRules.MarkerGap)) continue;
            ClosetSpotRules.Footprint(s.Local, s.Yaw, half, four);
            bool flat = true;
            foreach (Vector2 c in four)
            {
                Vector3 cw = origin + right * c.x + fwd * c.y;
                float y = FloorAt(new Vector3(cw.x, fy + 0.5f, cw.z), 1f);
                if (float.IsNaN(y) || Mathf.Abs(y - fy) > 0.35f) { flat = false; break; }
            }
            if (!flat) continue;
            Quaternion rot = frame * Quaternion.Euler(0f, s.Yaw, 0f);
            Vector3 cf = rot * Vector3.forward;
            if (!Free(f + Vector3.up * (ClosetHalf.y + 0.15f), ClosetHalf - new Vector3(0.05f, 0.1f, 0.05f), rot)) continue;
            Vector3 exitC = f + cf * (ClosetHalf.z + ExitHalf.z + 0.3f) + Vector3.up * (ExitHalf.y + 0.2f);
            if (!Free(exitC, ExitHalf, rot)) continue;
            float ey = FloorAt(new Vector3(exitC.x, fy + 0.5f, exitC.z), 1f);
            if (float.IsNaN(ey) || Mathf.Abs(ey - fy) > 0.6f) continue;   // 나오는 자리에 바닥
            best = f + Vector3.up * 0.01f;
            bestRot = rot;
            return true;
        }
        return false;
    }

    // ================= Heaven Of Bakery(U1 섬 밑면·V7 바나나 나무·비닐하우스·과일·W1 낙하 표지판) =================

    public const string FarmPrefabDir = "Assets/04. Prefabs/Escape/P90/Farm";
    // private static readonly string[] FarmModels = { "SK_BananaTree_A", "SK_BananaTree_B", "SK_Watermelon", "SK_Grape", "SK_Apple", "SK_Strawberry" };
    private static readonly string[] FarmModels = { "SK_BananaTree_A", "SK_BananaTree_B", "SK_Watermelon", "SK_Grape", "SK_Apple", "SK_Strawberry", "SK_StrawberryRow", "SK_MelonVineRow", "SK_GrapeTrellis" };
    // §92-7 하우스 안 장식: 낮은 딸기 포기·수박 덩굴은 밟고 지나간다(충돌 없음). 포도 시렁은 기둥·잎 지붕에 충돌.
    private static readonly string[] WalkThroughFarm = { "SK_StrawberryRow", "SK_MelonVineRow" };
    public static string FarmPrefabName(string model) => "HOB_" + model.Substring(3);   // SK_Watermelon → HOB_Watermelon(조각 모델 종류 이름)

    [MenuItem("Tools/TagOfChaos/Escape/§90 Setup Heaven Of Bakery")]
    public static string HeavenOfBakery()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Maps/HeavenOfBakery.unity", OpenSceneMode.Single);
        var log = new List<string> { Islands(), FarmPrefabs(), Bananas(), Greenhouses(), Fruits(), RefillBananas(), Signs() };
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        string r = "[P90MapSetup HOB] " + string.Join(" | ", log);
        Debug.Log(r);
        return r;
    }

    private static Transform Find(string name)
    {
        foreach (GameObject g in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (g.name == name) return g.transform;
        return null;
    }

    private static Material HQ(string n) => AssetDatabase.FindAssets("M_HQ_" + n + " t:Material").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault(m => m != null && m.name == "M_HQ_" + n);

    // U1: 섬 몸체 부분 메시(HOBHQ_*)별 테마 재질. 초콜릿 = 흘러내리는 초코 바위(퐁듀 색), 아몬드 = 크림·구운 아몬드 바위, 밀 = 흙·밀짚 바위.
    private static readonly Dictionary<string, string> Choco = new Dictionary<string, string> {
        { "RockDark", "ChocoDark" }, { "Grass", "ChocoFondue" }, { "Rock", "Choco" }, { "Moss", "ChocoFlow" }, { "Foliage", "ChocoFondue" },
        { "Frosting", "Cream" }, { "Seed", "ChocoDark" }, { "Glaze", "ChocoFlow" }, { "Sprinkle1", "Sprinkle1" } };
    private static readonly Dictionary<string, string> Almond = new Dictionary<string, string> {
        { "RockDark", "BarkDark" }, { "Grass", "Cream" }, { "Rock", "Almond" }, { "Moss", "Wafer" }, { "Foliage", "Cream" },
        { "Frosting", "Icing" }, { "Seed", "Almond" }, { "Glaze", "Glaze" }, { "Sprinkle1", "Sprinkle2" } };
    private static readonly Dictionary<string, string> Flour = new Dictionary<string, string> {
        { "RockDark", "Soil" }, { "Grass", "Burlap" }, { "Rock", "Soil" }, { "Moss", "BurlapLight" }, { "Foliage", "Wafer" },
        { "Frosting", "White" }, { "Seed", "Seed" }, { "Glaze", "Sand" }, { "Sprinkle1", "Sprinkle3" } };

    private static string Islands()
    {
        Transform plateau = Find("Plateau_N");
        Renderer pr = plateau != null ? plateau.GetComponentInChildren<Renderer>() : null;
        if (pr == null) return "islands: no plateau";
        string[] slots = pr.sharedMaterials.Select(m => m != null ? m.name.Replace("HOBHQ_", "") : "").ToArray();
        int themed = 0;
        foreach (var (sub, map) in new[] { ("SubMap_Chocolate", Choco), ("SubMap_Almond", Almond), ("SubMap_Flour", Flour) })
        {
            Transform t = Find(sub);
            if (t == null) continue;
            SubMapTheme theme = t.GetComponent<SubMapTheme>() ?? t.gameObject.AddComponent<SubMapTheme>();
            theme.EditorSetMaterials(slots.Select(n => map.TryGetValue(n, out string m) ? HQ(m) : HQ(n)).ToArray());
            EditorUtility.SetDirty(theme);
            themed++;
        }
        // 자리마다 고원 몸체를 묶고, 지금 배치대로 바로 칠한다(판 시작 때 MapLayoutRandomizer가 다시 칠한다)
        var mlr = Object.FindFirstObjectByType<MapLayoutRandomizer>();
        if (mlr != null)
        {
            Transform[] models = mlr.EditorSubSlots.Select(sl => sl == null ? null : Find(sl.name.Replace("SubSlot_", "Plateau_"))).Select(p => p != null ? p.Find("Model") ?? p : null).ToArray();
            mlr.EditorBindPlateaus(models);
            EditorUtility.SetDirty(mlr);
            foreach (SubMapTheme th in Object.FindObjectsByType<SubMapTheme>(FindObjectsSortMode.None))
            {
                Transform near = models.Where(m => m != null).OrderBy(m => (new Vector2(m.position.x, m.position.z) - new Vector2(th.transform.position.x, th.transform.position.z)).sqrMagnitude).FirstOrDefault();
                th.ApplyTo(near);
            }
        }
        // 1층 큰 섬 밑면: 기본 HOBHQ_* → 같은 이름의 M_HQ_* (흰 단색 대신 바위·잔디 텍스처). 경사로·기둥(대리석)은 그대로.
        Transform main = Find("HOB_Island_Main85");
        int mainSet = 0;
        if (main != null)
            foreach (Renderer r in main.GetComponentsInChildren<Renderer>())
            {
                Material[] ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) { if (ms[i] == null || !ms[i].name.StartsWith("HOBHQ_")) continue; Material m = HQ(ms[i].name.Substring(6)); if (m != null) { ms[i] = m; mainSet++; } }
                r.sharedMaterials = ms;
            }
        return $"islands themes {themed}, main {mainSet}";
    }

    // 장식 프리팹: 모델 + 충돌(메시). 이름 = 조각 모델 종류 이름.
    private static string FarmPrefabs()
    {
        if (!AssetDatabase.IsValidFolder(FarmPrefabDir)) AssetDatabase.CreateFolder(PrefabDir, "Farm");
        int n = 0;
        foreach (string m in FarmModels.Concat(new[] { "SK_Greenhouse" }))
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(P90AssetSetup.FarmDir + "/" + m + ".fbx");
            if (model == null) continue;
            var root = new GameObject(FarmPrefabName(m));
            try
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (m == "SK_Greenhouse")
                {
                    GameObject film = AssetDatabase.LoadAssetAtPath<GameObject>(P90AssetSetup.FarmDir + "/SK_GreenhouseFilm.fbx");
                    if (film != null) { var f = (GameObject)PrefabUtility.InstantiatePrefab(film, root.transform); PrefabUtility.UnpackPrefabInstance(f, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                        foreach (Renderer r in f.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                }
                // foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                if (!WalkThroughFarm.Contains(m))
                    foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                root.isStatic = true;
                PrefabUtility.SaveAsPrefabAsset(root, $"{FarmPrefabDir}/{FarmPrefabName(m)}.prefab");
                n++;
            }
            finally { Object.DestroyImmediate(root); }
        }
        return "farm prefabs " + n;
    }

    private static GameObject Farm(string model) => AssetDatabase.LoadAssetAtPath<GameObject>($"{FarmPrefabDir}/{FarmPrefabName(model)}.prefab");

    // V7: 1층 나무(과일·둥근·소나무 30그루)를 같은 자리·같은 수의 바나나 나무로. 하늘 섬 나무는 그대로.
    private static string Bananas()
    {
        Transform deco = Find("FieldDeco");
        if (deco == null) return "bananas: no FieldDeco";
        var trees = deco.Cast<Transform>().Where(t => t.name.StartsWith("HOB_Tree_")).ToList();
        int i = 0;
        foreach (Transform t in trees)
        {
            GameObject prefab = Farm(i % 2 == 0 ? "SK_BananaTree_A" : "SK_BananaTree_B");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, deco);
            go.name = prefab.name + " (" + i + ")";
            go.transform.SetPositionAndRotation(t.position, Quaternion.Euler(0f, (i * 137) % 360, 0f));
            float s = 0.9f + (i * 37 % 20) / 100f;
            go.transform.localScale = Vector3.one * s;
            Object.DestroyImmediate(t.gameObject);
            i++;
        }
        int existing = deco.Cast<Transform>().Count(t => t.name.StartsWith("HOB_BananaTree"));
        return $"bananas replaced {i} (total {existing})";
    }

    // 비닐하우스 자리에서 비킨 바나나 나무를 1층 빈 땅에 다시 심어 30그루를 맞춘다.
    private static string RefillBananas()
    {
        Transform deco = Find("FieldDeco");
        var rng = new System.Random(3030);
        int have = deco.Cast<Transform>().Count(t => t.name.StartsWith("HOB_BananaTree")), added = 0;
        for (int k = 0; have < 30 && k < 3000; k++)
        {
            double a = rng.NextDouble() * System.Math.PI * 2, r = 20 + rng.NextDouble() * 60;
            Vector3 at = new Vector3((float)(System.Math.Cos(a) * r), 0f, (float)(System.Math.Sin(a) * r));
            if (!GroundSpot(at, 3.5f, 6f, out Vector3 g)) continue;
            Transform t = Spawn(have % 2 == 0 ? "SK_BananaTree_A" : "SK_BananaTree_B", deco, g, rng.Next(360), " (R" + added + ")");
            have++; added++;
        }
        return $"bananas refilled +{added} = {have}";
    }

    private static readonly List<Vector3> placed = new List<Vector3>();

    private static bool Clear(Vector3 at, float radius) => Clear(at, radius, Vector2.zero);

    // rect(반 폭 x, 반 길이 z) > 0이면 상자·로켓·탈출구는 그 사각형(+3 m) 밖이기만 하면 된다(비닐하우스).
    private static bool Clear(Vector3 at, float radius, Vector2 rect)
    {
        foreach (Vector3 p in placed) if (Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(at.x, 0, at.z)) < radius + 3f) return false;
        foreach (GameObject g in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            string n = g.name;
            bool keep = n.StartsWith("CHEST_Slot") || n.StartsWith("ExitTrigger") || n.StartsWith("Exit_") || n.StartsWith("Building_Q") || n.StartsWith("RocketSpawn") || n.StartsWith("Ramp_") || n.StartsWith("CookieSpawn") || n.StartsWith("SkyCannon");
            bool small = n.StartsWith("CHEST_Slot") || n.StartsWith("ExitTrigger") || n.StartsWith("Exit_") || n.StartsWith("RocketSpawn") || n.StartsWith("CookieSpawn");
            if (keep && small && rect != Vector2.zero)
            {
                Vector3 d = g.transform.position - at;
                if (Mathf.Abs(d.x) < rect.x + 3f && Mathf.Abs(d.z) < rect.y + 3f) return false;
                continue;
            }
            if (keep && Vector3.Distance(new Vector3(g.transform.position.x, 0, g.transform.position.z), new Vector3(at.x, 0, at.z)) < radius + (n.StartsWith("Building_Q") ? 22f : n.StartsWith("Ramp_") ? 26f : 7f)) return false;
        }
        return true;
    }

    // 1층 바닥(높이 0 근처, 큰 섬 위)에서 반지름 radius·높이 h가 빈 자리.
    private static bool GroundSpot(Vector3 at, float radius, float h, out Vector3 ground)
    {
        ground = at;
        if (!Physics.Raycast(new Vector3(at.x, 30f, at.z), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (Mathf.Abs(hit.point.y) > 1.2f) return false;
        ground = hit.point;
        if (Physics.CheckBox(ground + Vector3.up * (h * 0.5f + 0.5f), new Vector3(radius, h * 0.5f, radius), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return false;
        return Clear(ground, radius);
    }

    private static bool SmallDeco(Transform top, Transform deco) =>
        top.parent == deco && (top.name.StartsWith("HOB_Bush") || top.name.StartsWith("HOB_Flower") || top.name.StartsWith("HOB_RockBush") || top.name.StartsWith("HOB_Bench")
        || top.name.StartsWith("HOB_Fruit_") || top.name.StartsWith("HOB_Cupcake") || top.name.StartsWith("HOB_StrawberryCupcake") || top.name.StartsWith("HOB_RockMushroom"));

    // 큰 과일(수박 12 m): 겹치는 것이 작은 장식(최대 4개)뿐이면 치우고 그 자리.
    private static bool ClearingSpot(Vector3 at, float radius, float h, Transform deco, out Vector3 ground)
    {
        ground = at;
        if (!Physics.Raycast(new Vector3(at.x, 30f, at.z), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y) > 1.2f) return false;
        ground = hit.point;
        if (!Clear(ground, radius)) return false;
        var props = new HashSet<GameObject>();
        foreach (Collider col in Physics.OverlapBox(ground + Vector3.up * (h * 0.5f + 0.5f), new Vector3(radius, h * 0.5f, radius), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
        {
            Transform top = col.transform; while (top.parent != null && top.parent != deco) top = top.parent;
            if (!SmallDeco(top, deco)) return false;
            props.Add(top.gameObject);
        }
        if (props.Count > 4) return false;
        foreach (GameObject g in props) Object.DestroyImmediate(g);
        Physics.SyncTransforms();
        return true;
    }

    private static Transform Spawn(string model, Transform parent, Vector3 at, float yaw, string suffix)
    {
        GameObject prefab = Farm(model);
        if (prefab == null) { Debug.LogWarning($"[P90MapSetup] {FarmPrefabName(model)} prefab is missing — import {model}.fbx first."); return null; }   // §92-7
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        // go.name = prefab.name + suffix; // 조각 모델 종류 이름(KindName)은 " (숫자)"만 떼므로 숫자 꼬리로 붙인다.
        go.name = GameObjectUtility.GetUniqueNameForSibling(parent, prefab.name);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        Physics.SyncTransforms();
        placed.Add(at);
        return go.transform;
    }

    // §92-7 예전(하우스 2동, 안에 사과·딸기 섞어 화분 틀 위) — 주석으로 남김
    // // 비닐하우스 2동: 1층 동·서 가장자리(길이 방향 남북), 탈출구·상자·건물과 겹치지 않는 자리.
    // private static string Greenhouses()
    // {
    //     placed.Clear();
    //     Transform deco = Find("FieldDeco");
    //     foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("HOB_Greenhouse") || t.name.StartsWith("HOB_Watermelon") || t.name.StartsWith("HOB_Grape") || t.name.StartsWith("HOB_Apple") || t.name.StartsWith("HOB_Strawberry") || t.name.StartsWith("FallSign")).ToList())
    //         if (t != null) Object.DestroyImmediate(t.gameObject);
    //     Physics.SyncTransforms();
    //     var log = new List<string>();
    //     foreach (float side in new[] { 1f, -1f })
    //     {
    //         bool done = false;
    //         int removed = 0;
    //         for (float x = 70f; x >= 34f && !done; x -= 2f)
    //             for (float z = 0f; z <= 36f && !done; z += 2f)
    //                 foreach (float zz in new[] { z, -z })
    //                 {
    //                     Vector3 at = new Vector3(side * x, 0f, zz);
    //                     if (!Physics.Raycast(new Vector3(at.x, 30f, at.z), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y) > 1f) continue;
    //                     if (!Clear(hit.point, 8f, new Vector2(7.5f, 15.5f))) continue;
    //                     bool ok = true;
    //                     foreach (Vector2 o in new[] { new Vector2(7, 15), new Vector2(-7, 15), new Vector2(7, -15), new Vector2(-7, -15) })
    //                         if (!Physics.Raycast(hit.point + new Vector3(o.x, 10f, o.y), Vector3.down, out RaycastHit c, 20f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(c.point.y - hit.point.y) > 0.8f) ok = false;
    //                     if (!ok) continue;
    //                     // 겹치는 것이 1층 작은 장식(덤불·꽃·바위 덤불·벤치·바나나 나무)뿐이면 치우고 놓는다
    //                     Collider[] over = Physics.OverlapBox(hit.point + Vector3.up * 4.6f, new Vector3(7.8f, 4f, 15.8f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
    //                     var props = new HashSet<GameObject>();
    //                     foreach (Collider col in over)
    //                     {
    //                         Transform top = col.transform; while (top.parent != null && top.parent != deco && !top.name.StartsWith("HOB_LampPost")) top = top.parent;
    //                         string kn = top.name;
    //                         bool lamp = kn.StartsWith("HOB_LampPost");   // 길가 가로등은 옮겨도 된다(길은 하우스 터널로 지나간다)
    //                         bool small = lamp || (top.parent == deco && (kn.StartsWith("HOB_Bush") || kn.StartsWith("HOB_Flower") || kn.StartsWith("HOB_RockBush") || kn.StartsWith("HOB_Bench") || kn.StartsWith("HOB_Fruit_") || kn.StartsWith("HOB_Cupcake") || kn.StartsWith("HOB_StrawberryCupcake") || kn.StartsWith("HOB_RockMushroom")));
    //                         if (!small) { ok = false; break; }
    //                         props.Add(top.gameObject);
    //                     }
    //                     if (!ok || props.Count > 8) continue;
    //                     foreach (GameObject g in props) Object.DestroyImmediate(g);
    //                     removed += props.Count;
    //                     Physics.SyncTransforms();
    //                     Transform gh = Spawn("SK_Greenhouse", deco, hit.point, 0f, side > 0 ? " (E)" : " (W)");
    //                     log.Add((side > 0 ? "E" : "W") + gh.position.ToString("F0") + " cleared " + removed);
    //                     Inside(gh, deco, side);
    //                     done = true;
    //                     break;
    //                 }
    //         if (!done) log.Add((side > 0 ? "E" : "W") + " none");
    //     }
    //     return "greenhouses " + string.Join(" ", log);
    // }

    // // 하우스마다: 안에 사과 3·딸기 4(높이가 들어가는 것), 바로 옆 바깥에 수박 1·포도 2 → 하우스 둘레 10개.
    // private static void Inside(Transform gh, Transform deco, float side)
    // {
    //     Vector3 c = gh.position;
    //     var inner = new (string m, Vector3 o)[] {
    //         ("SK_Apple", new Vector3(-3.4f, 0, -9.5f)), ("SK_Apple", new Vector3(3.4f, 0, -1.5f)), ("SK_Apple", new Vector3(-3.4f, 0, 6.5f)),
    //         ("SK_Strawberry", new Vector3(3.6f, 0, -10f)), ("SK_Strawberry", new Vector3(-3.6f, 0, -2.5f)), ("SK_Strawberry", new Vector3(3.6f, 0, 5f)), ("SK_Strawberry", new Vector3(-3.6f, 0, 11.5f)) };
    //     int i = 0;
    //     foreach (var (m, o) in inner) Spawn(m, deco, c + o, (i++ * 71) % 360, $" (GH{(side > 0 ? "E" : "W")}{i})");
    //     // 바깥: 하우스의 맵 가운데 쪽(안쪽) 옆
    //     float inward = -side;
    //     var outer = new (string m, Vector3 o)[] { ("SK_Watermelon", new Vector3(inward * 15f, 0, 4f)), ("SK_Grape", new Vector3(inward * 12f, 0, -10f)), ("SK_Grape", new Vector3(inward * 12f, 0, 14f)) };
    //     foreach (var (m, o) in outer)
    //     {
    //         float rad = m == "SK_Watermelon" ? 6.2f : 2.8f;
    //         Vector3 want = c + o;
    //         for (int k = 0; k < 30; k++)
    //         {
    //             Vector3 tryAt = want + new Vector3(inward * k * 1.5f, 0f, (k % 2 == 0 ? 1 : -1) * k);
    //             bool ok = m == "SK_Watermelon" ? ClearingSpot(tryAt, rad, 10f, deco, out Vector3 g) : GroundSpot(tryAt, rad, 7f, out g);
    //             if (ok) { Spawn(m, deco, g, (i++ * 53) % 360, $" (GH{(side > 0 ? "E" : "W")}{i})"); break; }
    //         }
    //     }
    // }

    // §92-7 비닐하우스 3동 — 하우스 하나에 과일 한 가지: 동 = 딸기, 서 = 수박, 남(없으면 북) = 포도. 바닥은 흙 두둑 2줄(모델).
    public enum GreenhouseTheme { Strawberry, Watermelon, Grape }
    public const float RidgeX = 4f, RidgeTop = 0.5f, TrellisTop = 4.6f;

    private static string Greenhouses()
    {
        placed.Clear();
        Transform deco = Find("FieldDeco");
        Transform hobMap = Find("Map");
        CollectPathTiles(hobMap != null ? hobMap.Find("Paths") : null);   // 길 타일 위·옆(1.5 m 안)에는 하우스를 두지 않는다
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("HOB_Greenhouse") || t.name.StartsWith("HOB_Watermelon") || t.name.StartsWith("HOB_Grape") || t.name.StartsWith("HOB_Apple") || t.name.StartsWith("HOB_Strawberry") || t.name.StartsWith("HOB_MelonVineRow") || t.name.StartsWith("FallSign")).ToList())
            if (t != null) Object.DestroyImmediate(t.gameObject);
        Physics.SyncTransforms();
        var log = new List<string>();
        var plan = new (GreenhouseTheme theme, Vector3 outward, string tag)[]
        {
            (GreenhouseTheme.Strawberry, Vector3.right, "E"), (GreenhouseTheme.Watermelon, Vector3.left, "W"), (GreenhouseTheme.Grape, Vector3.back, "S"),
        };
        foreach (var (theme, outward, tag) in plan)
        {
            Transform gh = PlaceGreenhouse(deco, outward, out int removed);
            if (gh == null && theme == GreenhouseTheme.Grape) gh = PlaceGreenhouse(deco, Vector3.forward, out removed);
            if (gh == null) gh = PlaceGreenhouseAnywhere(deco, out removed);   // §92-7 가장자리에 자리가 없으면 섬 어디든(다른 하우스에서 먼 곳)
            if (gh == null) { log.Add(tag + " none"); continue; }
            log.Add($"{theme}{gh.position:F0} yaw {gh.eulerAngles.y:F0} cleared {removed}");
            Furnish(gh, deco, theme);
        }
        return "greenhouses " + string.Join(" ", log);
    }

    // §92-7 섬 전체 격자(반지름 70 m 안)에서 두 방향 모두 시험 — 이미 놓은 하우스에서 가장 먼 자리
    private static Transform PlaceGreenhouseAnywhere(Transform deco, out int removed)
    {
        removed = 0;
        var houses = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.parent == deco && t.name.StartsWith("HOB_Greenhouse")).Select(t => t.position).ToList();
        var cands = new List<(Vector3 p, bool alongZ, float score)>();
        for (float x = -70f; x <= 70f; x += 2f)
            for (float z = -70f; z <= 70f; z += 2f)
            {
                if (x * x + z * z > 70f * 70f) continue;
                float far = houses.Count == 0 ? 0f : houses.Min(h => Vector2.Distance(new Vector2(h.x, h.z), new Vector2(x, z)));
                if (far < 26f) continue;
                cands.Add((new Vector3(x, 0f, z), true, far)); cands.Add((new Vector3(x, 0f, z), false, far));
            }
        foreach (var c in cands.OrderByDescending(c => c.score))
        {
            Transform gh = TryGreenhouseAt(deco, c.p, c.alongZ, out removed);
            if (gh != null) return gh;
        }
        return null;
    }

    private static Transform TryGreenhouseAt(Transform deco, Vector3 at, bool alongZ, out int removed)
    {
        removed = 0;
        Vector2 rect = alongZ ? new Vector2(7.5f, 15.5f) : new Vector2(15.5f, 7.5f);
        Quaternion rot = Quaternion.Euler(0f, alongZ ? 0f : 90f, 0f);
        if (!Physics.Raycast(new Vector3(at.x, 30f, at.z), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y) > 1f) return null;
        if (!Clear(hit.point, 8f, rect)) return null;
        if (!OffPaths(Footprint(hit.point, alongZ))) return null;
        foreach (Vector2 c in new[] { new Vector2(7, 15), new Vector2(-7, 15), new Vector2(7, -15), new Vector2(-7, -15) })
        {
            Vector3 corner = hit.point + rot * new Vector3(c.x, 0f, c.y) + Vector3.up * 10f;
            if (!Physics.Raycast(corner, Vector3.down, out RaycastHit ch, 20f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(ch.point.y - hit.point.y) > 0.8f) return null;
        }
        var props = new HashSet<GameObject>();
        foreach (Collider col in Physics.OverlapBox(hit.point + Vector3.up * 4.6f, new Vector3(7.8f, 4f, 15.8f), rot, ~0, QueryTriggerInteraction.Ignore))
        {
            Transform top = col.transform; while (top.parent != null && top.parent != deco && !top.name.StartsWith("HOB_LampPost")) top = top.parent;
            bool movable = top.name.StartsWith("HOB_LampPost") || (top.parent == deco && top.name.StartsWith("HOB_BananaTree")) || SmallDeco(top, deco);
            if (!movable) return null;
            props.Add(top.gameObject);
        }
        if (props.Count > 10) return null;
        foreach (GameObject g in props) Object.DestroyImmediate(g);
        removed = props.Count;
        Physics.SyncTransforms();
        return Spawn("SK_Greenhouse", deco, hit.point, rot.eulerAngles.y, "");
    }

    // 섬 가장자리 쪽(outward)에서 안쪽으로 훑어 하우스(14 × 30 m, 길이 방향 = 가장자리와 나란히)가 들어갈 빈 자리.
    private static Transform PlaceGreenhouse(Transform deco, Vector3 outward, out int removed)
    {
        removed = 0;
        bool alongZ = Mathf.Abs(outward.x) > 0.5f;           // 동·서: 길이 남북 / 남·북: 길이 동서
        Vector3 lateral = alongZ ? Vector3.forward : Vector3.right;
        Vector2 rect = alongZ ? new Vector2(7.5f, 15.5f) : new Vector2(15.5f, 7.5f);
        Quaternion rot = Quaternion.Euler(0f, alongZ ? 0f : 90f, 0f);
        for (float o = 70f; o >= 34f; o -= 2f)
            for (float l = 0f; l <= 36f; l += 2f)
                foreach (float ll in new[] { l, -l })
                {
                    Vector3 at = outward * o + lateral * ll;
                    if (!Physics.Raycast(new Vector3(at.x, 30f, at.z), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y) > 1f) continue;
                    if (!Clear(hit.point, 8f, rect)) continue;
                    if (!OffPaths(Footprint(hit.point, alongZ))) continue;
                    bool ok = true;
                    foreach (Vector2 c in new[] { new Vector2(7, 15), new Vector2(-7, 15), new Vector2(7, -15), new Vector2(-7, -15) })
                    {
                        Vector3 corner = hit.point + rot * new Vector3(c.x, 0f, c.y) + Vector3.up * 10f;
                        if (!Physics.Raycast(corner, Vector3.down, out RaycastHit ch, 20f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(ch.point.y - hit.point.y) > 0.8f) ok = false;
                    }
                    if (!ok) continue;
                    Collider[] over = Physics.OverlapBox(hit.point + Vector3.up * 4.6f, new Vector3(7.8f, 4f, 15.8f), rot, ~0, QueryTriggerInteraction.Ignore);
                    var props = new HashSet<GameObject>();
                    foreach (Collider col in over)
                    {
                        Transform top = col.transform; while (top.parent != null && top.parent != deco && !top.name.StartsWith("HOB_LampPost")) top = top.parent;
                        bool lamp = top.name.StartsWith("HOB_LampPost") || (top.parent == deco && top.name.StartsWith("HOB_BananaTree"));   // 바나나 나무는 치우고 RefillBananas가 다시 심는다
                        if (!lamp && !SmallDeco(top, deco)) { ok = false; break; }
                        props.Add(top.gameObject);
                    }
                    if (!ok || props.Count > 8) continue;
                    foreach (GameObject g in props) Object.DestroyImmediate(g);
                    removed = props.Count;
                    Physics.SyncTransforms();
                    Transform gh = Spawn("SK_Greenhouse", deco, hit.point, rot.eulerAngles.y, "");
                    return gh;
                }
        return null;
    }

    // ---------------- 길 위 비닐하우스 옮기기(식물이 길 타일 위에서 자라지 않게) ----------------
    // 하우스 바닥 사각형(모델 bounds)은 길 타일(Map/Paths, 광장 고리 r 22~26 포함)에서 PathClear m 넘게 떨어진 잔디 위여야 한다.
    public const string HobScenePath = "Assets/Scenes/Maps/HeavenOfBakery.unity";
    public const float PathClear = 1.5f;
    public const float PlazaRingIn = 22f, PlazaRingOut = 26f;
    private static readonly Vector2 GreenhouseHalf = new Vector2(7.25f, 15.25f);   // SK_Greenhouse 모델 bounds 반 크기(폭 x, 길이 z) — 7.22 × 15.2
    private const float MoveReach = 16f, MoveStep = 0.5f, HouseGap = 4f, RemovePenalty = 3f, TightPenalty = 2f, TightBelow = 2.5f;
    private const int MaxRemoved = 8;
    private static readonly List<Rect> pathTiles = new List<Rect>();

    private static void CollectPathTiles(Transform paths)
    {
        pathTiles.Clear();
        if (paths == null) return;
        Transform lamps = paths.Find("Lamps");
        foreach (Renderer r in paths.GetComponentsInChildren<Renderer>())
        {
            if (lamps != null && r.transform.IsChildOf(lamps)) continue;
            if (r.bounds.size.y >= 1f) continue;   // 납작한 바닥 타일만(Request1122Tests와 같은 기준)
            pathTiles.Add(Rect.MinMaxRect(r.bounds.min.x, r.bounds.min.z, r.bounds.max.x, r.bounds.max.z));
        }
    }

    private static Rect Footprint(Vector3 at, bool alongZ)
    {
        Vector2 h = alongZ ? GreenhouseHalf : new Vector2(GreenhouseHalf.y, GreenhouseHalf.x);
        return Rect.MinMaxRect(at.x - h.x, at.z - h.y, at.x + h.x, at.z + h.y);
    }

    private static float RectGap(Rect a, Rect b)
    {
        float dx = Mathf.Max(0f, Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax));
        float dz = Mathf.Max(0f, Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // 가장 가까운 길 타일까지(타일이 없으면 큰 값).
    private static float PathGap(Rect r)
    {
        float best = float.MaxValue;
        foreach (Rect t in pathTiles) { float g = RectGap(r, t); if (g < best) best = g; }
        return best;
    }

    // 광장 고리(r 22~26)와의 틈: 사각형의 가장 가까운·먼 점이 고리 띠에서 떨어진 거리.
    private static bool OffPlazaRing(Rect r)
    {
        float nx = Mathf.Clamp(0f, r.xMin, r.xMax), nz = Mathf.Clamp(0f, r.yMin, r.yMax);
        float near = Mathf.Sqrt(nx * nx + nz * nz);
        float fx = Mathf.Max(Mathf.Abs(r.xMin), Mathf.Abs(r.xMax)), fz = Mathf.Max(Mathf.Abs(r.yMin), Mathf.Abs(r.yMax));
        float far = Mathf.Sqrt(fx * fx + fz * fz);
        return near > PlazaRingOut + PathClear || far < PlazaRingIn - PathClear;
    }

    private static bool OffPaths(Rect r) => PathGap(r) > PathClear && OffPlazaRing(r);

    private static Rect FlatBounds(Transform t)
    {
        Renderer[] rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Rect(t.position.x, t.position.z, 0f, 0f);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);
    }

    private static bool Inside(Rect r, Vector3 p) => p.x > r.xMin && p.x < r.xMax && p.z > r.yMin && p.z < r.yMax;

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/Move Greenhouses Off Paths")]
    private static void MoveGreenhousesMenu() => Debug.Log(MoveGreenhousesOffPaths());

    // 열린 HeavenOfBakery 씬에서 길에 걸친 하우스만 가까운 잔디로 옮긴다(각도 그대로 — 입구가 길 쪽을 계속 본다). 안의 이랑·덩굴·과일도 같이.
    // 새 자리를 막는 FieldDeco 장식(§92 배치도가 다시 놓는 것)은 지운다 — 하우스 안에 남으면 §92가 하우스 안 물건으로 여겨 그대로 둔다.
    // 씬은 dirty 표시만(저장·NavMesh 굽기 없음). 이어서 저장 → §92 Prop Layout → Fill Passability Gaps.
    public static string MoveGreenhousesOffPaths()
    {
        const string tag = "[P90MapSetup Move Greenhouses] ";
        if (EditorApplication.isPlayingOrWillChangePlaymode) return tag + "stop Play Mode first.";
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != HobScenePath) return tag + "open " + HobScenePath + " first (active: " + scene.path + ").";
        GameObject mapGo = GameObject.Find("Map");
        Transform map = mapGo != null ? mapGo.transform : null;
        Transform deco = map != null ? map.Find("FieldDeco") : null;
        Transform paths = map != null ? map.Find("Paths") : null;
        if (deco == null || paths == null) return tag + "Map/FieldDeco or Map/Paths is missing.";

        Physics.SyncTransforms();
        placed.Clear();
        CollectPathTiles(paths);
        var blocks = new List<Rect>();
        foreach (string group in new[] { "Lots", "FieldBuildings" })
        {
            Transform g = map.Find(group);
            if (g == null) continue;
            foreach (Transform b in g) { Rect r = FlatBounds(b); blocks.Add(Rect.MinMaxRect(r.xMin - 2f, r.yMin - 2f, r.xMax + 2f, r.yMax + 2f)); }
        }

        List<Transform> houses = deco.Cast<Transform>().Where(t => t.name.StartsWith("HOB_Greenhouse")).OrderBy(t => t.name).ToList();
        var rects = houses.ToDictionary(h => h, FlatBounds);
        // 하우스 안 물건(§92와 같은 기준: 위치가 하우스 bounds 안인 FieldDeco 자식)과 옮기지 않는 것(하우스·딸기 집)
        var owner = new Dictionary<Transform, Transform>();
        var fixedProps = new HashSet<Transform>();
        foreach (Transform t in deco)
        {
            if (t.name.StartsWith("HOB_Greenhouse") || t.name.StartsWith("HOB_House_")) { fixedProps.Add(t); continue; }
            Transform h = houses.FirstOrDefault(x => Inside(rects[x], t.position));
            if (h != null) { owner[t] = h; fixedProps.Add(t); }
        }

        var log = new List<string>();
        int moved = 0;
        foreach (Transform h in houses)
        {
            Rect r = rects[h];
            if (OffPaths(r)) { log.Add($"{h.name} kept (path gap {PathGap(r):F1}m)"); continue; }
            var group = new List<Transform> { h };
            group.AddRange(owner.Where(kv => kv.Value == h).Select(kv => kv.Key));
            var own = new HashSet<Collider>(group.SelectMany(t => t.GetComponentsInChildren<Collider>()));
            if (!FindGreenhouseSpot(h, r, houses.Where(o => o != h).Select(o => rects[o]).ToList(), blocks, new HashSet<Transform>(group), own, deco, fixedProps, out Vector3 delta, out List<Transform> remove))
            {
                Debug.LogWarning(tag + h.name + ": no grass spot within " + MoveReach + " m - not moved.");
                log.Add(h.name + " none");
                continue;
            }
            var removedNames = remove.Select(t => t.name).ToList();
            foreach (Transform t in remove) Undo.DestroyObjectImmediate(t.gameObject);
            foreach (Transform t in group)
            {
                Undo.RecordObject(t, "Move Greenhouses Off Paths");
                t.position += delta;
            }
            Physics.SyncTransforms();
            rects[h] = new Rect(r.x + delta.x, r.y + delta.z, r.width, r.height);
            moved++;
            log.Add($"{h.name} {h.position - delta:F0}->{h.position:F1} yaw {h.eulerAngles.y:F0} path gap {PathGap(rects[h]):F1}m, contents {group.Count - 1}, removed {removedNames.Count}{(removedNames.Count > 0 ? " (" + string.Join(", ", removedNames) + ")" : "")}");
        }
        if (moved > 0) EditorSceneManager.MarkSceneDirty(scene);
        return tag + string.Join(" | ", log) + (moved > 0 ? " | scene dirty (not saved): save, then run §92 Prop Layout and Fill Passability Gaps" : "");
    }

    // 지금 자리에서 MoveReach m 안(MoveStep 격자)을 훑어 가장 좋은 자리: 옮긴 거리 + 지울 장식 수 × RemovePenalty + 길에 바짝 붙음 벌점.
    private static bool FindGreenhouseSpot(Transform h, Rect r, List<Rect> others, List<Rect> blocks, HashSet<Transform> group, HashSet<Collider> own, Transform deco, HashSet<Transform> fixedProps,
                                           out Vector3 bestDelta, out List<Transform> bestRemove)
    {
        bestDelta = Vector3.zero; bestRemove = null;
        float bestScore = float.MaxValue;
        Quaternion rot = h.rotation;
        Vector3 boxHalf = new Vector3(GreenhouseHalf.x + 0.55f, 4f, GreenhouseHalf.y + 0.55f);   // 7.8 × 4 × 15.8(자리 찾기와 같은 상자)
        int steps = Mathf.RoundToInt(MoveReach / MoveStep);
        for (int ix = -steps; ix <= steps; ix++)
            for (int iz = -steps; iz <= steps; iz++)
            {
                Vector2 d = new Vector2(ix * MoveStep, iz * MoveStep);
                if (d.sqrMagnitude > MoveReach * MoveReach || d.magnitude >= bestScore) continue;
                Rect q = new Rect(r.x + d.x, r.y + d.y, r.width, r.height);
                float gap = PathGap(q);
                if (gap <= PathClear || !OffPlazaRing(q)) continue;
                if (others.Any(o => RectGap(q, o) < HouseGap) || blocks.Any(b => b.Overlaps(q))) continue;
                Vector3 at = h.position + new Vector3(d.x, 0f, d.y);
                if (!Clear(at, 8f, new Vector2(q.width / 2f, q.height / 2f))) continue;
                var remove = new HashSet<Transform>();
                bool ok = true;
                foreach (Collider col in Physics.OverlapBox(at + Vector3.up * 4.6f, boxHalf, rot, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (own.Contains(col) || col.name == PassabilityGapFill.GroupName) continue;   // 틈 메움 상자는 옮긴 뒤 Fill Passability Gaps가 다시 만든다
                    Transform top = col.transform;
                    while (top.parent != null && top.parent != deco) top = top.parent;
                    if (top.parent != deco || (fixedProps.Contains(top) && !group.Contains(top))) { ok = false; break; }
                    remove.Add(top);
                }
                if (!ok) continue;
                foreach (Transform t in deco)
                {
                    if (!Inside(q, t.position)) continue;
                    if (group.Contains(t)) continue;
                    if (fixedProps.Contains(t)) { ok = false; break; }   // 다른 하우스·그 안 물건·딸기 집
                    remove.Add(t);
                }
                if (!ok || remove.Count > MaxRemoved) continue;
                float score = d.magnitude + RemovePenalty * remove.Count + TightPenalty * Mathf.Max(0f, TightBelow - gap);
                if (score >= bestScore) continue;
                if (!FlatGround(at, rot, h.position.y, own, remove)) continue;
                bestScore = score;
                bestDelta = new Vector3(d.x, 0f, d.y);
                bestRemove = remove.ToList();
            }
        return bestRemove != null;
    }

    // 가운데와 네 귀퉁이 아래가 지금 하우스 바닥 높이(±0.8 m)의 땅(자기 묶음·지울 장식·틈 메움 상자는 건너뜀).
    private static bool FlatGround(Vector3 at, Quaternion rot, float floorY, HashSet<Collider> own, HashSet<Transform> remove)
    {
        foreach (Vector2 c in new[] { Vector2.zero, new Vector2(7, 15), new Vector2(-7, 15), new Vector2(7, -15), new Vector2(-7, -15) })
        {
            Vector3 from = at + rot * new Vector3(c.x, 0f, c.y) + Vector3.up * 30f;
            RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            bool ground = false;
            foreach (RaycastHit hit in hits)
            {
                if (own.Contains(hit.collider) || hit.collider.name == PassabilityGapFill.GroupName || remove.Any(t => hit.collider.transform.IsChildOf(t))) continue;
                ground = Mathf.Abs(hit.point.y - floorY) <= 0.8f;
                break;
            }
            if (!ground) return false;
        }
        return true;
    }

    private static void Scale(Transform t, float k) { if (t != null) t.localScale = Vector3.one * k; }

    // 하우스 안: 두둑 2줄(지역 x = ±RidgeX, 길이 = 지역 z) 위에 한 가지 과일. 장식 줄(딸기 포기·수박 덩굴)·포도 시렁은 모델.
    private static void Furnish(Transform gh, Transform deco, GreenhouseTheme theme)
    {
        Vector3 c = gh.position;
        Quaternion r = gh.rotation;
        float yaw = gh.eulerAngles.y;
        System.Func<float, float, float, Vector3> P = (x, y, z) => c + r * new Vector3(x, y, z);
        switch (theme)
        {
            case GreenhouseTheme.Strawberry:
                foreach (float x in new[] { -RidgeX, RidgeX }) Spawn("SK_StrawberryRow", deco, P(x, 0f, 0f), yaw, "");
                int k = 0;
                foreach (float x in new[] { -RidgeX, RidgeX })
                    foreach (float z in x < 0 ? new[] { -9f, -1f, 7f } : new[] { -5f, 3f, 10f })
                        Scale(Spawn("SK_Strawberry", deco, P(x, RidgeTop - 0.08f, z), yaw + (k++ * 67) % 360, ""), 0.55f);
                break;
            case GreenhouseTheme.Watermelon:
                foreach (float x in new[] { -RidgeX, RidgeX }) Spawn("SK_MelonVineRow", deco, P(x, 0f, 0f), yaw, "");
                int m = 0;
                foreach (float x in new[] { -RidgeX, RidgeX })
                    foreach (float z in x < 0 ? new[] { -8f, 3f } : new[] { -3f, 8f })
                        Scale(Spawn("SK_Watermelon", deco, P(x, RidgeTop - 0.12f, z), yaw + 90f + (m++ % 2 == 0 ? 0f : 180f) + (m * 11 % 20 - 10), ""), 0.3f);
                break;
            case GreenhouseTheme.Grape:
                Spawn("SK_GrapeTrellis", deco, c, yaw, "");
                float hang = TrellisTop + 0.1f - 0.42f * 6.5f;   // 송이 맨 위(꼭지)가 시렁에 닿게
                int g = 0;
                foreach (float z in new[] { -9.6f, -4.8f, 4.8f, 9.6f })
                    foreach (float x in new[] { -RidgeX, RidgeX })
                        Scale(Spawn("SK_Grape", deco, P(x + (g % 2 == 0 ? 0.9f : -0.9f) * Mathf.Sign(x), hang, z), yaw + (g++ * 53) % 360, ""), 0.42f);
                foreach (float x in new[] { -2.4f, 2.4f })
                    Scale(Spawn("SK_Grape", deco, P(x, hang, 0f), yaw + (g++ * 53) % 360, ""), 0.42f);
                break;
        }
    }

    // 1층 빈 땅에 고루 20개: 수박 2·포도 4·사과 6·딸기 8(탈출구·길·상자·건물 자리와 겹치지 않게).
    private static string Fruits()
    {
        Transform deco = Find("FieldDeco");
        var want = new List<string>();
        want.AddRange(Enumerable.Repeat("SK_Watermelon", 2)); want.AddRange(Enumerable.Repeat("SK_Grape", 4));
        want.AddRange(Enumerable.Repeat("SK_Apple", 6)); want.AddRange(Enumerable.Repeat("SK_Strawberry", 8));
        var rng = new System.Random(9019);
        int n = 0, tries = 0;
        foreach (string m in want)
        {
            float rad = m == "SK_Watermelon" ? 6.2f : m == "SK_Grape" ? 2.8f : m == "SK_Apple" ? 2.5f : 2.1f;
            float h = m == "SK_Watermelon" ? 10f : m == "SK_Grape" ? 7f : 4.8f;
            for (int k = 0; k < 400; k++, tries++)
            {
                double a = rng.NextDouble() * System.Math.PI * 2, r = 18 + rng.NextDouble() * 62;
                Vector3 at = new Vector3((float)(System.Math.Cos(a) * r), 0f, (float)(System.Math.Sin(a) * r));
                bool big = m == "SK_Watermelon";
                if (!(big ? ClearingSpot(at, rad + 1f, h, deco, out Vector3 g) : GroundSpot(at, rad + 1.5f, h, out g))) continue;
                Spawn(m, deco, g, rng.Next(360), " (F" + n + ")");
                n++;
                break;
            }
        }
        int total = deco.Cast<Transform>().Count(t => t.name.StartsWith("HOB_Watermelon") || t.name.StartsWith("HOB_Grape") || t.name.StartsWith("HOB_Apple") || t.name.StartsWith("HOB_Strawberry"));
        return $"fruits field {n}/20, total {total}";
    }

    // W1: 경사로마다 높이 12 m 지점·두 반환점(약 16·32 m)·위 입구(약 47 m)에 표지판(쿠키·스파이 화면만).
    private static string Signs()
    {
        int n = 0;
        foreach (string rn in new[] { "Ramp_N", "Ramp_SE", "Ramp_SW" })
        {
            Transform ramp = Find(rn);
            if (ramp == null) continue;
            Collider[] cols = ramp.GetComponentsInChildren<Collider>();
            var b = new Bounds(ramp.position, Vector3.zero); foreach (Renderer r in ramp.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            var pts = new List<Vector3>();
            for (float x = b.min.x; x < b.max.x; x += 1.5f)
                for (float z = b.min.z; z < b.max.z; z += 1.5f)
                    foreach (RaycastHit h in Physics.RaycastAll(new Vector3(x, b.max.y + 5f, z), Vector3.down, b.size.y + 10f, ~0, QueryTriggerInteraction.Ignore))
                        if (System.Array.IndexOf(cols, h.collider) >= 0 && h.normal.y > 0.7f) pts.Add(h.point);
            if (pts.Count == 0) continue;
            float top = pts.Max(p => p.y);
            foreach (float y in new[] { SkyFallRules.LethalDrop, 16f, 32f, top - 1f })
            {
                Vector3 p = pts.OrderBy(q => Mathf.Abs(q.y - y)).First();
                Vector3 c = new Vector3(b.center.x, p.y, b.center.z);
                Vector3 outward = Vector3.ProjectOnPlane(p - c, Vector3.up);
                if (outward.sqrMagnitude < 0.01f) outward = Vector3.forward;
                MakeSign(ramp, p + outward.normalized * 0.8f, Quaternion.LookRotation(-outward.normalized), rn + "_" + Mathf.RoundToInt(y));
                n++;
            }
        }
        return "signs " + n;
    }

    private static void MakeSign(Transform parent, Vector3 at, Quaternion rot, string tag)
    {
        var root = new GameObject("FallSign_" + tag);
        root.transform.SetParent(parent, true);
        root.transform.SetPositionAndRotation(at, rot);
        Material wood = HQ("Wafer"), dark = HQ("ChocoDark");
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(post.GetComponent<Collider>());
        post.name = "Post"; post.transform.SetParent(root.transform, false); post.transform.localPosition = new Vector3(0f, 1.1f, 0.05f); post.transform.localScale = new Vector3(0.18f, 2.2f, 0.18f);
        if (dark != null) post.GetComponent<Renderer>().sharedMaterial = dark;
        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(board.GetComponent<Collider>());
        board.name = "Board"; board.transform.SetParent(root.transform, false); board.transform.localPosition = new Vector3(0f, 2.3f, 0f); board.transform.localScale = new Vector3(2.6f, 1.15f, 0.12f);
        if (wood != null) board.GetComponent<Renderer>().sharedMaterial = wood;
        TMP_Text big = Text(root.transform, "Big", new Vector3(0f, 2.48f, -0.07f), 3.2f, new Color(0.75f, 0.12f, 0.08f));
        TMP_Text small = Text(root.transform, "Small", new Vector3(0f, 2.02f, -0.07f), 2.2f, new Color(0.25f, 0.15f, 0.1f));
        root.AddComponent<FallSign>().EditorSetup(big, small);
    }

    private static TMP_Text Text(Transform parent, string name, Vector3 pos, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshPro));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.identity;
        var t = go.GetComponent<TextMeshPro>();
        t.rectTransform.sizeDelta = new Vector2(24f, 3f);
        go.transform.localScale = Vector3.one * 0.1f;
        t.fontSize = size * 10f / 3f; t.alignment = TextAlignmentOptions.Center; t.color = color; t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true; t.fontSizeMin = 4f; t.fontSizeMax = size * 10f / 3f;
        t.text = name == "Big" ? EscapeTextsSO.Current.fallSign : EscapeTextsSO.Current.fallSignSmall;
        return t;
    }
}
