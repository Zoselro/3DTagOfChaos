using System.Collections.Generic;
using UnityEngine;

// 눈 그림용 옆으로 휜 면(Request1202Plan.md 8장, 미리보기 결과 — 평평한 Quad는 둥근 머리에 묻히거나 떴다).
// 세로축을 기준으로 원통 일부로 휜다. 단위 면(가로·세로 -0.5~0.5, 앞 = -z, 기본 Quad와 같은 방향·UV)이고,
// 휜 깊이(z)도 가로 너비 단위다 — 그래서 모양은 "반지름 ÷ 너비" 하나로 정해지고, 같은 비율이면 메시를 함께 쓴다.
// UV는 휜 길이를 따라 고르게 편다(가장자리에서 늘어나지 않음).
public static class EyeCurveMesh
{
    public const int Segments = 12;
    public const float FlatRatio = 50f; // 반지름 ÷ 너비가 이보다 크면(또는 0 이하) 평평하게 만든다
    private static readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>();

    public static int VertexCount => (Segments + 1) * 2;

    public static bool IsFlat(float radiusOverWidth) => radiusOverWidth <= 0f || radiusOverWidth > FlatRatio;

    private static int KeyOf(float radiusOverWidth) => IsFlat(radiusOverWidth) ? 0 : Mathf.Max(1, Mathf.RoundToInt(radiusOverWidth * 1000f));

    // 반지름(m) ÷ 가로 크기(m). 같은 값(0.001 단위)이면 같은 메시를 돌려준다.
    public static Mesh Get(float radiusOverWidth)
    {
        int key = KeyOf(radiusOverWidth);
        if (cache.TryGetValue(key, out Mesh mesh) && mesh != null) return mesh;
        mesh = Build(key == 0 ? 0f : key / 1000f);
        cache[key] = mesh;
        return mesh;
    }

    // ratio <= 0이면 평평하다.
    public static Mesh Build(float ratio)
    {
        bool flat = IsFlat(ratio);
        int n = VertexCount;
        var vertices = new Vector3[n];
        var normals = new Vector3[n];
        var tangents = new Vector4[n];
        var uv = new Vector2[n];
        for (int i = 0; i <= Segments; i++)
        {
            float u = i / (float)Segments;
            float s = u - 0.5f; // 가운데에서 휜 길이(너비 단위)
            float x = s, z = 0f, sin = 0f, cos = 1f;
            if (!flat)
            {
                float angle = s / ratio;
                sin = Mathf.Sin(angle);
                cos = Mathf.Cos(angle);
                x = ratio * sin;
                z = ratio * (1f - cos); // 가장자리는 머리 쪽(+z)으로 물러난다
            }
            var normal = new Vector3(sin, 0f, -cos);
            var tangent = new Vector4(cos, 0f, sin, -1f);
            for (int k = 0; k < 2; k++)
            {
                int v = i * 2 + k;
                vertices[v] = new Vector3(x, k == 0 ? -0.5f : 0.5f, z);
                normals[v] = normal;
                tangents[v] = tangent;
                uv[v] = new Vector2(u, k);
            }
        }
        var triangles = new int[Segments * 6];
        for (int i = 0; i < Segments; i++)
        {
            int bl = i * 2, tl = bl + 1, br = bl + 2, tr = bl + 3;
            int t = i * 6;
            triangles[t] = bl; triangles[t + 1] = tl; triangles[t + 2] = tr;
            triangles[t + 3] = bl; triangles[t + 4] = tr; triangles[t + 5] = br;
        }
        var mesh = new Mesh { name = flat ? "EyeCurve_Flat" : "EyeCurve_" + ratio.ToString("F3"), hideFlags = HideFlags.DontSave };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.tangents = tangents;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }
}
