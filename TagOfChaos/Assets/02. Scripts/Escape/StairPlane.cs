using System.Collections.Generic;
using UnityEngine;

// 계단 위 걷는 면(Request1127 6부 G5). 보이는 디딤판 높이 점들에 평면을 맞추고, 모든 점보다 아래로 내려가지 않게(발이 묻히지 않게)
// 위로 올린 경사면. 순수 계산이라 EditMode로 시험한다 — 에디터 도구(StairCollisionFitter)가 이 면으로 보이지 않는 경사판을 만든다.
public readonly struct StairPlane
{
    public readonly float A, B, C;   // y = A·x + B·z + C

    public StairPlane(float a, float b, float c)
    {
        A = a;
        B = b;
        C = c;
    }

    public float HeightAt(float x, float z) => A * x + B * z + C;

    // 오르는 방향(수평, 단위) — 기울기가 없으면 +Z
    public Vector3 Uphill
    {
        get
        {
            var d = new Vector3(A, 0f, B);
            return d.sqrMagnitude < 1e-8f ? Vector3.forward : d.normalized;
        }
    }

    public Vector3 Normal => new Vector3(-A, 1f, -B).normalized;
    public float SlopeDegrees => Mathf.Atan(new Vector2(A, B).magnitude) * Mathf.Rad2Deg;

    // 최소제곱 평면 + 모든 점 위로 올림(가장 높은 디딤판 모서리에 닿게)
    public static bool TryFit(IReadOnlyList<Vector3> points, out StairPlane plane)
    {
        plane = default;
        if (points == null || points.Count < 3) return false;
        double sx = 0, sz = 0, sy = 0, sxx = 0, szz = 0, sxz = 0, sxy = 0, szy = 0;
        int n = points.Count;
        foreach (Vector3 p in points)
        {
            sx += p.x; sz += p.z; sy += p.y;
            sxx += p.x * p.x; szz += p.z * p.z; sxz += p.x * p.z;
            sxy += p.x * p.y; szy += p.z * p.y;
        }
        // 정규 방정식 [sxx sxz sx; sxz szz sz; sx sz n] [a b c] = [sxy szy sy]
        double[,] m = { { sxx, sxz, sx, sxy }, { sxz, szz, sz, szy }, { sx, sz, n, sy } };
        if (!Solve3(m, out double a, out double b, out double c)) return false;
        float lift = 0f;
        foreach (Vector3 p in points) lift = Mathf.Max(lift, p.y - (float)(a * p.x + b * p.z + c));
        plane = new StairPlane((float)a, (float)b, (float)c + lift);
        return true;
    }

    private static bool Solve3(double[,] m, out double a, out double b, out double c)
    {
        a = b = c = 0;
        for (int col = 0; col < 3; col++)
        {
            int pivot = col;
            for (int r = col + 1; r < 3; r++) if (System.Math.Abs(m[r, col]) > System.Math.Abs(m[pivot, col])) pivot = r;
            if (System.Math.Abs(m[pivot, col]) < 1e-9) return false;
            for (int k = 0; k < 4; k++) { double t = m[col, k]; m[col, k] = m[pivot, k]; m[pivot, k] = t; }
            for (int r = 0; r < 3; r++)
            {
                if (r == col) continue;
                double f = m[r, col] / m[col, col];
                for (int k = col; k < 4; k++) m[r, k] -= f * m[col, k];
            }
        }
        a = m[0, 3] / m[0, 0];
        b = m[1, 3] / m[1, 1];
        c = m[2, 3] / m[2, 2];
        return true;
    }
}
