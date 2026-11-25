using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Request1009Plan.md §106 W1 — 맵마다 위에서 내려다본 지도 그림(1024²)을 굽는다(직교 카메라, 북 = 위). 범위 = 놀이 구역(울타리·탈출구·섬 가장자리·
// 지하·재료 건물)을 담는 정사각형 + 여백. 진저브레드는 지상·지하 두 층(지하는 땅 위를 잘라 내고 찍는다).
public static class MinimapBaker
{
    public const int Resolution = 1024;
    public const string Folder = "Assets/09. Environment/Minimaps";
    public const string CatalogPath = "Assets/Resources/" + MinimapCatalogSO.ResourcePath + ".asset";
    public const string SurfaceLabel = "surface", UndergroundLabel = "underground";
    private const float Margin = 12f;
    private const float CameraY = 400f;
    private static readonly string[] AreaGroups = { "Fence", "Exits", "Rim", "Underground" };

    // 층 하나를 찍는 방법: 찍을 높이(위·아래 자르기)와 이 층에 속하는 재료 건물 높이 범위.
    private readonly struct LayerSpec
    {
        public readonly string Label; public readonly float ClipTop, ClipBottom, MinY, MaxY; public readonly bool Lift;
        public LayerSpec(string label, float clipTop, float clipBottom, float minY, float maxY, bool lift) { Label = label; ClipTop = clipTop; ClipBottom = clipBottom; MinY = minY; MaxY = maxY; Lift = lift; }
    }

    private static LayerSpec[] LayersFor(string map) => map == "GingerbreadVillage"
        ? new[] { new LayerSpec(SurfaceLabel, 300f, -3f, -10f, float.PositiveInfinity, false), new LayerSpec(UndergroundLabel, -1.5f, -80f, float.NegativeInfinity, -10f, true) }
        : new[] { new LayerSpec(string.Empty, 300f, -150f, float.NegativeInfinity, float.PositiveInfinity, false) };

    [MenuItem("Tools/Maps/§106 Bake Minimaps (all maps)")]
    public static void MenuAll() => Debug.Log(BakeAll());

    public static string BakeAll()
    {
        var sb = new StringBuilder();
        foreach (string map in DashPassableMarker.Maps) sb.AppendLine(Bake(map));
        return sb.ToString();
    }

    public static string Bake(string map)
    {
        Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
        Rect area = PlayArea(scene);
        Directory.CreateDirectory(Folder);
        var layers = new List<MinimapCatalogSO.Layer>();
        // 맵 밖에 세워 둔 마녀·거대 괴물 모델은 찍지 않는다(지도 구석에 크게 찍혔다)
        List<GameObject> hidden = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
            .Where(t => t.gameObject.activeSelf && IsHiddenForMap(t.name)).Select(t => t.gameObject).ToList();
        foreach (GameObject h in hidden) h.SetActive(false);
        try
        {
        foreach (LayerSpec spec in LayersFor(map))
        {
            string file = $"{Folder}/{map}_Minimap{(spec.Label.Length > 0 ? "_" + spec.Label : string.Empty)}.png";
            File.WriteAllBytes(file, Render(area, spec));
            AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(file);
            imp.textureType = TextureImporterType.Default; imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = Resolution; imp.alphaIsTransparency = false; imp.sRGBTexture = true;
            imp.SaveAndReimport();
            layers.Add(new MinimapCatalogSO.Layer(spec.Label, AssetDatabase.LoadAssetAtPath<Texture2D>(file), spec.MinY, spec.MaxY));
        }
        }
        finally { foreach (GameObject h in hidden) if (h != null) h.SetActive(true); }
        MinimapCatalogSO catalog = Catalog();
        catalog.EditorSet(new MinimapCatalogSO.Entry(map, area.min, area.width, layers));
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        return $"[Minimap] {map}: area {area.min} size {area.width:F0} m, {layers.Count} layer(s)";
    }

    public static bool IsHiddenForMap(string name) =>
        name.IndexOf("Witch", System.StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Giant", System.StringComparison.OrdinalIgnoreCase) >= 0;

    // 놀이 구역: 울타리·탈출구·섬 가장자리·지하 콜라이더 + 재료 건물 수리 자리를 담는 정사각형(+ 여백).
    public static Rect PlayArea(Scene scene)
    {
        var pts = new List<Vector2>();
        foreach (Transform t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)))
        {
            if (t.parent == null || t.parent.name != "Map" || !AreaGroups.Contains(t.name)) continue;
            foreach (Collider c in t.GetComponentsInChildren<Collider>(true)) { pts.Add(new Vector2(c.bounds.min.x, c.bounds.min.z)); pts.Add(new Vector2(c.bounds.max.x, c.bounds.max.z)); }
        }
        foreach (QuadrantBuilding q in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<QuadrantBuilding>(true)))
            pts.Add(new Vector2(q.RepairPoint.x, q.RepairPoint.z));
        return SquareAround(pts, Margin);
    }

    // 점들을 담는 정사각형 + 여백(순수 계산 — 시험).
    public static Rect SquareAround(IList<Vector2> pts, float margin)
    {
        if (pts.Count == 0) return new Rect(-100f, -100f, 200f, 200f);
        float minX = pts.Min(p => p.x), maxX = pts.Max(p => p.x), minZ = pts.Min(p => p.y), maxZ = pts.Max(p => p.y);
        float size = Mathf.Max(maxX - minX, maxZ - minZ) + margin * 2f;
        var c = new Vector2((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f);
        return new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size);
    }

    private static byte[] Render(Rect area, LayerSpec spec)
    {
        var go = new GameObject("MinimapBakeCamera");
        var cam = go.AddComponent<Camera>();
        bool fog = RenderSettings.fog;
        var ambientMode = RenderSettings.ambientMode; Color ambient = RenderSettings.ambientLight;
        var rt = new RenderTexture(Resolution, Resolution, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        try
        {
            go.transform.SetPositionAndRotation(new Vector3(area.center.x, CameraY, area.center.y), Quaternion.Euler(90f, 0f, 0f));   // 아래를 봄, 위 = 북(+z)
            cam.orthographic = true;
            cam.orthographicSize = area.width * 0.5f;
            cam.nearClipPlane = Mathf.Max(0.1f, CameraY - spec.ClipTop);
            cam.farClipPlane = CameraY - spec.ClipBottom;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.07f, 0.14f, 1f);
            cam.cullingMask = ~((1 << 5) | GameLayers.ItemSurfaceMask | GameLayers.ItemOnlyMask);   // UI·아이템 받침 층 제외
            cam.targetTexture = rt;
            RenderSettings.fog = false;
            if (spec.Lift) { RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.75f, 0.72f, 0.8f); }   // 지하는 어두워 밝힌다
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Resolution, Resolution, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Resolution, Resolution), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return png;
        }
        finally
        {
            RenderSettings.fog = fog; RenderSettings.ambientMode = ambientMode; RenderSettings.ambientLight = ambient;
            cam.targetTexture = null;
            Object.DestroyImmediate(go);
            rt.Release(); Object.DestroyImmediate(rt);
        }
    }

    private static MinimapCatalogSO Catalog()
    {
        var c = AssetDatabase.LoadAssetAtPath<MinimapCatalogSO>(CatalogPath);
        if (c != null) return c;
        Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
        c = ScriptableObject.CreateInstance<MinimapCatalogSO>();
        AssetDatabase.CreateAsset(c, CatalogPath);
        return c;
    }
}
