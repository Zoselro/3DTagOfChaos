using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 메시 사본 고치기(Request1202Plan.md §5 Request1206): 삼각형 지우기·꼭짓점 옮기기·꼭짓점 떼어 내기(모든 채널 복사)와
// GUID를 지키는 저장(이미 있는 에셋이면 내용만 덮어써 씬·프리팹 참조가 그대로 남는다). B5 문 통로 판·계단·실내, 해치 밑 타일, 문짝 무늬가 쓴다.
public sealed class MeshEdit
{
    private readonly List<Vector3> positions = new List<Vector3>();
    private readonly List<Vector3> normals = new List<Vector3>();
    private readonly List<Vector4> tangents = new List<Vector4>();
    private readonly List<Color> colors = new List<Color>();
    private readonly List<Vector4>[] uvs = new List<Vector4>[8];
    private readonly int[] uvDims = new int[8];
    private readonly List<int>[] triangles;

    public MeshEdit(Mesh source)
    {
        source.GetVertices(positions);
        source.GetNormals(normals);
        source.GetTangents(tangents);
        source.GetColors(colors);
        for (int c = 0; c < uvs.Length; c++)
        {
            var attr = (VertexAttribute)((int)VertexAttribute.TexCoord0 + c);
            if (!source.HasVertexAttribute(attr)) continue;
            uvs[c] = new List<Vector4>();
            source.GetUVs(c, uvs[c]);
            uvDims[c] = source.GetVertexAttributeDimension(attr);
        }
        triangles = new List<int>[source.subMeshCount];
        for (int s = 0; s < triangles.Length; s++) triangles[s] = new List<int>(source.GetTriangles(s));
    }

    public int SubMeshCount => triangles.Length;
    public int VertexCount => positions.Count;
    public List<int> Triangles(int sub) => triangles[sub];
    public Vector3 Position(int i) => positions[i];
    public void SetPosition(int i, Vector3 p) => positions[i] = p;
    public bool HasNormals => normals.Count == positions.Count;
    public Vector3 Normal(int i) => HasNormals ? normals[i] : Vector3.zero;

    // 꼭짓점 하나를 모든 채널째 복사해 끝에 붙이고 새 번호를 돌려준다(이웃 삼각형을 건드리지 않고 옮기려고)
    public int Duplicate(int i)
    {
        positions.Add(positions[i]);
        if (normals.Count > i) normals.Add(normals[i]);
        if (tangents.Count > i) tangents.Add(tangents[i]);
        if (colors.Count > i) colors.Add(colors[i]);
        foreach (List<Vector4> uv in uvs) if (uv != null && uv.Count > i) uv.Add(uv[i]);
        return positions.Count - 1;
    }

    public Mesh ToMesh(string name)
    {
        var m = new Mesh { name = name, indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(positions);
        if (normals.Count == positions.Count) m.SetNormals(normals);
        if (tangents.Count == positions.Count) m.SetTangents(tangents);
        if (colors.Count == positions.Count) m.SetColors(colors);
        for (int c = 0; c < uvs.Length; c++)
        {
            if (uvs[c] == null || uvs[c].Count != positions.Count) continue;
            if (uvDims[c] == 2) m.SetUVs(c, uvs[c].Select(u => new Vector2(u.x, u.y)).ToList());
            else if (uvDims[c] == 3) m.SetUVs(c, uvs[c].Select(u => new Vector3(u.x, u.y, u.z)).ToList());
            else m.SetUVs(c, uvs[c]);
        }
        m.subMeshCount = triangles.Length;
        for (int s = 0; s < triangles.Length; s++) m.SetTriangles(triangles[s], s, false);
        m.RecalculateBounds();
        return m;
    }
}

public static class MeshEditKit
{
    // 이미 있으면 내용만 덮어쓴다(GUID 유지 — 지우고 다시 만들면 씬·프리팹의 참조가 끊긴다). 돌려준 값 = 저장된 에셋.
    public static Mesh Save(Mesh mesh, string path)
    {
        HobPrefabBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }

    // FBX 안의 같은 이름 메시(원본) — 사본을 다시 만들 때 늘 원본에서 시작해 몇 번 돌려도 같은 결과가 되게
    public static Mesh SubMeshAsset(string assetPath, string meshName) =>
        AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Mesh>().FirstOrDefault(m => m.name == meshName);

    // 삼각형 넓이·법선(순수 계산)
    public static float Area(Vector3 a, Vector3 b, Vector3 c) => Vector3.Cross(b - a, c - a).magnitude * 0.5f;
    public static Vector3 Normal(Vector3 a, Vector3 b, Vector3 c) => Vector3.Cross(b - a, c - a).normalized;

    // 위계 경로(형제 순서 포함)의 FNV-1a 해시를 붙인 저장 이름 — 같은 이름이 여럿이어도 겹치지 않고, 경로가 길어도 파일 이름은 짧다
    public static string StableName(Transform t)
    {
        var parts = new List<string>();
        for (Transform p = t; p != null; p = p.parent) parts.Add(p.name + "/" + p.GetSiblingIndex());
        parts.Reverse();
        uint h = 2166136261;
        foreach (char ch in string.Join("|", parts)) { h ^= ch; h *= 16777619; }
        string n = t.parent != null && t.name == "Model" ? t.parent.name : t.name;
        foreach (char ch in System.IO.Path.GetInvalidFileNameChars()) n = n.Replace(ch, '_');
        return n.Replace(' ', '_') + "_" + h.ToString("x8");
    }
}
