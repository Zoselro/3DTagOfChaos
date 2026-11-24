using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 천상의 빵집 경사로 꼭대기 z-fighting(Request1009Plan.md §103.3 R2).
// 경사로 모델(HOB_SwitchRamp_Wide_48m_P93, 네 경사로가 같은 메시)의 꼭대기 평판이 섬 윗면(48.0 m) 위로 약 5 m 같은 높이로 겹쳐 깜빡였다.
// 메시를 복사해 "섬 둘레 안쪽(SkyR − Inset)에 있고 섬 윗면 + DeckBand 아래인" 삼각형(바닥 판)을 지운 새 메시를 네 경사로의 MeshFilter·MeshCollider에 넣는다.
// 난간(더 높은 삼각형)은 그대로 — 섬 위에서도 난간 끝이 이어져 보인다. 걷는 면은 섬 윗면이 맡는다. 원본 메시는 건드리지 않는다.
public static class HobRampDeckTrim
{
    public const string TrimPath = "Assets/09. Environment/HeavenOfBakery/HQ/Models/HOB_SwitchRamp_Wide_48m_P93_Trim.asset";
    public const float IslandR = 67.7f, Inset = 0.4f, DeckBand = 0.6f;
    private static readonly (string ramp, string slot)[] Pairs = { ("Ramp_N", "SubSlot_N"), ("Ramp_S", "SubSlot_S"), ("Ramp_SW", "SubSlot_SW"), ("Ramp_SE", "SubSlot_SE") };

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/§103 Trim Ramp Decks (z-fighting)")]
    public static void Menu() => Debug.Log(Apply());

    // 삼각형이 섬 위 겹침인지(순수 계산 — 시험): 무게중심이 섬 원 안쪽이고 섬 윗면 ± DeckBand
    public static bool OnIsland(Vector3 centroid, Vector3 islandCenter, float islandTop) =>
        new Vector2(centroid.x - islandCenter.x, centroid.z - islandCenter.z).magnitude < IslandR - Inset && Mathf.Abs(centroid.y - islandTop) < DeckBand;   // 섬 윗면 높이 띠만(아래 줄의 경사로는 섬 아래를 지나가도 남긴다)

    public static string Apply()
    {
        var ramps = new List<(MeshFilter mf, Transform slot)>();
        foreach (var (r, s) in Pairs)
        {
            GameObject ramp = GameObject.Find(r), slot = GameObject.Find(s);
            if (ramp == null || slot == null) continue;
            ramps.Add((ramp.GetComponentInChildren<MeshFilter>(), slot.transform));
        }
        if (ramps.Count == 0) return "[HobRampDeckTrim] no ramps";
        Mesh src = ramps[0].mf.sharedMesh;
        if (src.name.EndsWith("_Trim")) src = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GetAssetPath(src).Replace("_Trim", ""));
        if (src == null) src = ramps[0].mf.sharedMesh;
        Vector3[] v = src.vertices;

        // 네 경사로 중 하나라도 섬 위 겹침이면 지운다(같은 메시를 섬마다 같은 자리에 놓았으므로 거의 같다)
        var remove = new HashSet<int>();   // 삼각형 번호(전체에서)
        var subTris = new List<int[]>();
        for (int s = 0; s < src.subMeshCount; s++) subTris.Add(src.GetTriangles(s));
        foreach (var (mf, slot) in ramps)
        {
            Matrix4x4 m = mf.transform.localToWorldMatrix;
            float top = slot.position.y;
            int baseIndex = 0;
            foreach (int[] t in subTris)
            {
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 c = (m.MultiplyPoint3x4(v[t[i]]) + m.MultiplyPoint3x4(v[t[i + 1]]) + m.MultiplyPoint3x4(v[t[i + 2]])) / 3f;
                    if (OnIsland(c, slot.position, top)) remove.Add(baseIndex + i / 3);
                }
                baseIndex += t.Length / 3;
            }
        }

        Mesh trimmed = Object.Instantiate(src);
        trimmed.name = src.name.Replace("_Trim", "") + "_Trim";
        int idx = 0;
        for (int s = 0; s < subTris.Count; s++)
        {
            int[] t = subTris[s];
            var keep = new List<int>(t.Length);
            for (int i = 0; i < t.Length; i += 3, idx++)
                if (!remove.Contains(idx)) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
            trimmed.SetTriangles(keep, s);
        }
        trimmed.RecalculateBounds();
        AssetDatabase.DeleteAsset(TrimPath);
        AssetDatabase.CreateAsset(trimmed, TrimPath);
        foreach (var (mf, _) in ramps)
        {
            mf.sharedMesh = trimmed;
            MeshCollider mc = mf.GetComponent<MeshCollider>();
            if (mc != null) mc.sharedMesh = trimmed;
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return $"[HobRampDeckTrim] removed {remove.Count} of {src.triangles.Length / 3} triangles (deck on islands), {ramps.Count} ramps use {trimmed.name}";
    }
}
