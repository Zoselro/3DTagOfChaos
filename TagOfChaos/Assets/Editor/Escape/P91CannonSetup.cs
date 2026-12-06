using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Request1009Plan.md §91 하늘 대포 6종(사용자 Meshy) — 텍스처·재질·프리팹(받침+포가+포신+해치)·씬 대포 6대에 SkyCannonSkin 연결.
// FBX는 Blender에서 받침(SkyCannon_CarriageMesh)·포신(SkyCannon_BarrelMesh, 원점 = 핀)·해치(SkyCannon_HatchMesh, 원점 = 경첩)로 나눠 왔다.
public static class P91CannonSetup
{
    public const string Folder = "Assets/09. Environment/HeavenOfBakery/SkyCannons";
    public const string PrefabFolder = "Assets/04. Prefabs/Environment/HeavenOfBakery/SkyCannons";
    public const string BasePrefab = "Assets/04. Prefabs/Environment/HeavenOfBakery/HOB_SkyCannon.prefab";
    // §100.16 버터 섬이 더해져 12종 — 순서는 SkyCannonSkin.VariantIndex와 같다(밀→아몬드·초콜릿·버터, 아몬드→…, 초콜릿→…, 버터→…)
    public static readonly string[] Names = Enumerable.Range(0, SkyCannonSkin.VariantCount).Select(SkyCannonSkin.VariantName).ToArray();
    public const float StepsBack = 1.0f, StepsTall = 2.0f;
    public static readonly Vector3 BoxCenter = new Vector3(0f, 2.8f, 0.2f), BoxSize = new Vector3(3.8f, 5.6f, 5.6f);
    // Request1207: the old HOB_SkyCannon root box still covered the removed steps (z down to -4.53, y up to 3.53),
    // so seekers dashing behind the cannon hit an invisible wall. Fit it to the visible base (SkyCannon_Base x/z +-2.3, BaseTop y 0.9).
    public static readonly Vector3 BaseBoxCenter = new Vector3(0f, SkyCannonRules.BaseTop * 0.5f, 0f), BaseBoxSize = new Vector3(4.6f, SkyCannonRules.BaseTop, 4.6f);

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/P91 Sky Cannons (Meshy 6)")]
    public static void Menu() => Debug.Log(Run());

    public static string Run()
    {
        var log = new List<string>();
        AssetDatabase.Refresh();
        EnsureFolder(PrefabFolder);
        var prefabs = new GameObject[Names.Length];
        for (int i = 0; i < Names.Length; i++)
        {
            Material m = SetupMaterial(Names[i]);
            GameObject fbx = SetupModel(Names[i]);
            if (fbx == null || m == null) { log.Add(Names[i] + " missing"); continue; }
            prefabs[i] = BuildPrefab(Names[i], fbx, m, out string note);
            log.Add(Names[i] + " " + note);
        }
        log.Add(AttachSkins(prefabs));
        return "[P91Cannon] " + string.Join(" | ", log);
    }

    private static Material SetupMaterial(string n) =>
        TexturedStandard($"{Folder}/M_SkyCannon_{n}.mat", $"{Folder}/SkyCannon_{n}_color.jpg", $"{Folder}/SkyCannon_{n}_normal.jpg", $"{Folder}/SkyCannon_{n}_ms.png");

    // Standard 재질 하나: 색(sRGB)·노멀(노멀맵)·금속+매끈함(선형, A = 매끈함). normal·ms는 없어도 된다. §100 5번째 건물도 같이 쓴다.
    internal static Material TexturedStandard(string path, string color, string normal, string ms)
    {
        Texture(color, false, true);
        if (normal != null) Texture(normal, true, false);
        if (ms != null) Texture(ms, false, false);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, path); }
        mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(color));
        if (normal != null)
        {
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (ms != null)
        {
            mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ms));
            mat.EnableKeyword("_METALLICGLOSSMAP");
            mat.SetFloat("_GlossMapScale", 1f);
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
        }
        else { mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Glossiness", 0.3f); }
        mat.color = Color.white;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // §93-7 뒷문·입구 재질(6종 공통): 문 = 따뜻한 금빛 캐러멜 금속, 입구 = 거의 검정(안이 깊어 보이게).
    public const string DoorMatPath = Folder + "/M_SkyCannon_Door.mat", HoleMatPath = Folder + "/M_SkyCannon_Hole.mat";

    public static Material DoorMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(DoorMatPath);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, DoorMatPath); }
        m.color = new Color(0.82f, 0.56f, 0.28f); m.SetFloat("_Metallic", 0.55f); m.SetFloat("_Glossiness", 0.6f);
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material HoleMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(HoleMatPath);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, HoleMatPath); }
        m.color = new Color(0.035f, 0.028f, 0.03f); m.SetFloat("_Metallic", 0f); m.SetFloat("_Glossiness", 0.15f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // §93-7 입구 검은 원은 한 겹 면이라, 면이 포신 안쪽을 보면 Unity가 그리지 않는다(뒤에서 보면 사라짐).
    // 뒤쪽(포구 반대)을 보도록 — 안쪽을 보면 삼각형 순서를 뒤집은 복사본을 만들어 끼운다(이미 바깥을 보면 그대로).
    private static void FaceHoleOutward(string n, Renderer r)
    {
        var mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null || mf.sharedMesh.subMeshCount < 1) return;
        Mesh src = mf.sharedMesh;
        int[] t = src.GetTriangles(0);
        Vector3[] v = src.vertices;
        Vector3 sum = Vector3.zero, centroid = Vector3.zero;
        for (int i = 0; i < t.Length; i += 3) { sum += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]); centroid += v[t[i]]; }
        centroid /= Mathf.Max(1, t.Length / 3);
        Transform barrelMesh = r.transform.parent;
        Vector3 outward = barrelMesh != null ? r.transform.TransformPoint(centroid) - barrelMesh.position : -r.transform.forward;   // 핀에서 입구로 = 뒤쪽
        if (Vector3.Dot(r.transform.TransformDirection(sum), outward) >= 0f) return;
        var mesh = Object.Instantiate(src); mesh.name = src.name + "_Out";
        for (int i = 0; i < t.Length; i += 3) { int a = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = a; }
        mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals();
        string path = $"{Folder}/SkyCannon_{n}_HoleOut.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        mf.sharedMesh = mesh;
    }

    internal static void Texture(string path, bool normal, bool srgb)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.sRGBTexture = srgb;
        imp.maxTextureSize = 2048;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
    }

    private static GameObject SetupModel(string n)
    {
        string path = $"{Folder}/SkyCannon_{n}.fbx";
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) return null;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importCameras = false; imp.importLights = false; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
        imp.isReadable = false; imp.globalScale = 1f; imp.useFileScale = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static Transform FindDeep(Transform t, string name)
    {
        foreach (Transform c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
        return null;
    }

    private static GameObject BuildPrefab(string n, GameObject fbx, Material mat, out string note)
    {
        var root = new GameObject("Model");
        // 받침(옛 대포의 둥근 받침·띠·윗판·계단) — 포탑·포신은 버린다
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefab);
        var b = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, root.transform);
        PrefabUtility.UnpackPrefabInstance(b, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        b.name = "Base";
        b.transform.localPosition = Vector3.zero; // 옛 프리팹 뿌리 = 받침 가운데 바닥
        Transform oldTurret = FindDeep(b.transform, SkyCannonView.TurretName);
        if (oldTurret != null) Object.DestroyImmediate(oldTurret.gameObject);
        // foreach (Transform s in b.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("SkyCannon_Step")).ToArray())
        // {
        // // 계단: 포가가 길어진 만큼 1 m 뒤로, 높아진 해치까지 2배 높이(바닥은 그대로)
        // Vector3 w = s.position; s.position = w + root.transform.TransformDirection(Vector3.back) * StepsBack;
        // Vector3 upLocal = s.InverseTransformDirection(Vector3.up);
        // int k = Mathf.Abs(upLocal.x) > Mathf.Abs(upLocal.y) ? (Mathf.Abs(upLocal.x) > Mathf.Abs(upLocal.z) ? 0 : 2) : (Mathf.Abs(upLocal.y) > Mathf.Abs(upLocal.z) ? 1 : 2);
        // Vector3 ls = s.localScale; ls[k] *= StepsTall; s.localScale = ls;
        // }
        // §91 사용자 요청: 대포 계단은 없앤다(탑승은 뒤쪽 바닥에서 E, 오르는 모습은 SkyCannonView가 그린다)
        foreach (Transform s in b.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("SkyCannon_Step")).ToArray())
            Object.DestroyImmediate(s.gameObject);
        int extraColliders = FitBaseCollider(b);
        // 새 대포(받침 윗면 위)
        var holder = new GameObject("Cannon").transform;
        holder.SetParent(root.transform, false);
        holder.localPosition = Vector3.up * SkyCannonRules.BaseTop;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, holder);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        // foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
        {
            // §93-7 새 둥근 뒷문(SkyCannon_HatchMesh)은 금빛 문 재질, 문 아래 입구(SkyCannon_HatchHoleMesh)는 검은 입구 + 금빛 테두리
            if (r.name == "SkyCannon_HatchMesh") r.sharedMaterial = DoorMaterial();
            else if (r.name == "SkyCannon_HatchHoleMesh") { r.sharedMaterials = new[] { HoleMaterial(), DoorMaterial() }; FaceHoleOutward(n, r); SkyCannonView.FitHoleMaterials(r); }
            else r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        Transform carriage = FindDeep(model.transform, "SkyCannon_CarriageMesh"), barrelMesh = FindDeep(model.transform, "SkyCannon_BarrelMesh"), hatchMesh = FindDeep(model.transform, "SkyCannon_HatchMesh");
        // 포구 방향 확인: 앞(포구)이 뒤보다 길다 → +Z가 아니면 뒤집는다
        Bounds bb = barrelMesh.GetComponent<Renderer>().bounds;
        float front = bb.max.z - barrelMesh.position.z, back = barrelMesh.position.z - bb.min.z;
        bool flipped = front < back;
        if (flipped) holder.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var turret = new GameObject(SkyCannonView.TurretName).transform; turret.SetParent(root.transform, false); turret.localPosition = holder.localPosition;
        var barrel = new GameObject(SkyCannonView.BarrelName).transform; barrel.SetParent(turret, false); barrel.position = barrelMesh.position; barrel.rotation = root.transform.rotation;
        var hatch = new GameObject(SkyCannonView.HatchName).transform; hatch.SetParent(barrel, false); hatch.position = hatchMesh.position; hatch.rotation = root.transform.rotation;
        carriage.SetParent(turret, true); barrelMesh.SetParent(barrel, true); hatchMesh.SetParent(hatch, true);
        Object.DestroyImmediate(model);
        Object.DestroyImmediate(holder.gameObject);
        note = $"pin {barrel.position.y - root.transform.position.y:F2} hinge {hatch.localPosition:F2} flipped={flipped}" + (extraColliders > 0 ? $" baseExtraColliders={extraColliders}" : "");
        string path = $"{PrefabFolder}/HOB_SkyCannon_{n}.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // Request1207: the box on Base itself is fitted to the visible base. Other colliders under Base are left alone and only counted (reported in the log).
    private static int FitBaseCollider(GameObject b)
    {
        var box = b.GetComponent<BoxCollider>();
        if (box == null) box = b.AddComponent<BoxCollider>();
        box.center = BaseBoxCenter;
        box.size = BaseBoxSize;
        int extra = 0;
        foreach (Collider c in b.GetComponentsInChildren<Collider>(true))
            if (c != box) extra++;
        return extra;
    }

    public static GameObject[] LoadPrefabs() => Names.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/HOB_SkyCannon_{n}.prefab")).ToArray();

    // 씬의 하늘 대포 6대: SkyCannonSkin + 지금 배치에 맞는 모습 + 몸통 상자.
    public static string AttachSkins(GameObject[] prefabs)
    {
        int n = 0;
        foreach (SkyCannonView v in Object.FindObjectsByType<SkyCannonView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var skin = v.GetComponent<SkyCannonSkin>();
            if (skin == null) skin = v.gameObject.AddComponent<SkyCannonSkin>();
            skin.EditorSetVariants(prefabs);
            int idx = 0;
            if (SkyCannonSkin.TryThemeAt(v.transform.position, out SkyCannonSkin.Theme a) && SkyCannonSkin.TryThemeAt(v.Landing, out SkyCannonSkin.Theme b))
                idx = Mathf.Max(0, SkyCannonSkin.VariantIndex(a, b));
            if (prefabs[idx] != null) skin.EditorShow(idx);
            var box = v.GetComponent<BoxCollider>();
            if (box != null) { box.center = BoxCenter; box.size = BoxSize; }
            EditorUtility.SetDirty(v.gameObject);
            n++;
        }
        if (n > 0) EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return $"skins {n}";
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
