using System.IO;
using UnityEditor;
using UnityEngine;

// 룬 건물 색 변형 하나 만들기(Request1009Plan.md §100 S1). 초록 룬(RuneGreenSetup)과 같은 방법 — 분홍 원본 텍스처의 분홍~자주 픽셀만
// 목표 색상으로 돌린 텍스처·재질을 만들고, GIN_RuneBuilding 프리팹에 Var_Rune_<Id>(꺼진 채)를 더한다.
// QuadrantBuilding.ShowVariant가 이름(Var_<재료 ID>)으로 찾으므로 코드는 바꾸지 않는다. 씬의 룬 건물(Q1~Q5)은 프리팹을 따라 받는다.
public sealed class RuneColorVariant
{
    private const string RuneRoot = "Assets/09. Environment/GingerbreadBuildings/Rune/";
    private const string MaterialDir = "Assets/09. Environment/GingerbreadBuildings/Materials/";
    private const string SourceName = "GIN_RUNE_Pink";
    private const string SourceExterior = MaterialDir + "M_GIN_RUNE_Pink_Exterior.mat";
    private const string TemplateVariant = "Var_Rune_Green";   // 구조(몸·문틀·내부)를 본뜰 변형
    private const string TemplateExterior = MaterialDir + "M_GIN_RUNE_Green_Exterior.mat";
    private const string BuildingPrefab = "Assets/04. Prefabs/Environment/GingerbreadBuildings/GIN_RuneBuilding.prefab";
    private const float SourceHue = 320f;                        // 분홍 원본의 가운데 색상

    public static readonly RuneColorVariant Purple = new RuneColorVariant("Purple", 288f, 0.25f, 1.25f); // 밤 조명에서도 파랑(221°)과 확실히 다르게 자주 쪽 보라(288°)·채도 1.25배

    public readonly string Id;
    private readonly float targetHue, spread, saturation;

    public RuneColorVariant(string id, float targetHueDegrees, float hueSpread, float saturationScale)
    {
        Id = id; targetHue = targetHueDegrees; spread = hueSpread; saturation = saturationScale;
    }

    public string VariantName => "Var_Rune_" + Id;
    private string Dir => RuneRoot + "GIN_RUNE_" + Id + "/";
    private string ExteriorPath => MaterialDir + "M_GIN_RUNE_" + Id + "_Exterior.mat";

    [MenuItem("TagOfChaos/Escape/Make Purple Rune Building (from Pink)")]
    public static void MenuPurple() => Debug.Log(Purple.Apply());

    // 분홍~자주(285°~355°)만 목표 색상 둘레로 모은다(원래 색상 차이는 spread배로 줄여 남김). 나머지 픽셀은 그대로.
    public Color Shift(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        float deg = h * 360f;
        if (s < 0.12f || deg < 285f || deg > 355f) return c;
        float to = Mathf.Repeat(targetHue + (deg - SourceHue) * spread, 360f);
        Color o = Color.HSVToRGB(to / 360f, Mathf.Clamp01(s * saturation), v, true);
        o.a = c.a;
        return o;
    }

    public string Apply()
    {
        string folder = Dir.TrimEnd('/');
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(RuneRoot.TrimEnd('/'), "GIN_RUNE_" + Id);
        string src = RuneRoot + SourceName + "/" + SourceName;
        string albedo = Recolor(src + "_albedo.jpg", Dir + "GIN_RUNE_" + Id + "_albedo.png");
        string emission = Recolor(src + "_emission.jpg", Dir + "GIN_RUNE_" + Id + "_emission.png");
        AssetDatabase.Refresh();
        RuneGreenSetup.CopyImportSettings(src + "_albedo.jpg", albedo);
        RuneGreenSetup.CopyImportSettings(src + "_emission.jpg", emission);

        var pinkMat = AssetDatabase.LoadAssetAtPath<Material>(SourceExterior);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ExteriorPath);
        if (mat == null) { mat = new Material(pinkMat); AssetDatabase.CreateAsset(mat, ExteriorPath); }
        else mat.CopyPropertiesFromMaterial(pinkMat);
        mat.name = "M_GIN_RUNE_" + Id + "_Exterior";
        foreach (string p in new[] { "_MainTex", "_BaseMap" }) if (mat.HasProperty(p) && mat.GetTexture(p) != null) mat.SetTexture(p, AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
        if (mat.HasProperty("_EmissionMap") && mat.GetTexture("_EmissionMap") != null) mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(emission));
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Shift(mat.GetColor("_EmissionColor")));
        foreach (string p in new[] { "_Color", "_BaseColor" }) if (mat.HasProperty(p)) mat.SetColor(p, Shift(mat.GetColor(p)));
        EditorUtility.SetDirty(mat);

        string variant = AddVariant(mat);
        AssetDatabase.SaveAssets();
        return $"[RuneColor] {Id}: {albedo}, {ExteriorPath}, prefab {variant}";
    }

    // 프리팹: Var_Rune_Green을 복제해 Var_Rune_<Id>(초록 겉 재질 → 새 재질), 꺼 둔다. 이미 있으면 재질만 다시 넣는다.
    private string AddVariant(Material mat)
    {
        var greenMat = AssetDatabase.LoadAssetAtPath<Material>(TemplateExterior);
        GameObject root = PrefabUtility.LoadPrefabContents(BuildingPrefab);
        try
        {
            Transform template = null, existing = null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == TemplateVariant) template = t;
                if (t.name == VariantName) existing = t;
            }
            if (template == null) return "no " + TemplateVariant;
            Transform v = existing;
            if (v == null)
            {
                v = Object.Instantiate(template.gameObject, template.parent).transform;
                v.name = VariantName;
                v.SetSiblingIndex(template.GetSiblingIndex() + 1);
            }
            int swapped = 0;
            foreach (Renderer r in v.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) if (ms[i] == greenMat || (ms[i] != null && ms[i].name == mat.name)) { ms[i] = mat; swapped++; }
                r.sharedMaterials = ms;
            }
            v.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, BuildingPrefab);
            return (existing == null ? "added " : "updated ") + VariantName + " (" + swapped + " slots)";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private string Recolor(string src, string dst)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(src));
        Color[] px = tex.GetPixels();
        for (int i = 0; i < px.Length; i++) px[i] = Shift(px[i]);
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(dst, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return dst;
    }
}
