using UnityEngine;

// 거대 괴물 몸을 발밑 땅 높이에 붙인다(Request1009Plan.md §99.1). 걷는 길(거대 괴물 NavMesh, 복셀 약 1 m)은 땅보다 0.4~1 m 높게 만들어진다 —
// 판정(밟기 높이 등)은 길 높이 그대로 두고, 그리는 높이만 고친다. 거대 괴물은 작은 소품을 지나가므로 소품 윗면이 아니라
// 길 높이 근처(조금 위 ~ MaxDrop 아래)의 면 중 가장 높은 것을 땅으로 본다.
public sealed class GiantGroundSnap
{
    private const float ProbeUp = 3f, ProbeDown = 4f;     // 길 높이 위 3 m에서 아래 4 m까지
    private const float MaxDrop = 1.5f, MaxRise = 0.1f;   // 길에서 이만큼만 움직인다(구멍·소품 윗면에 붙지 않게)
    private const float Follow = 6f;                       // 초당 따라가기(m)
    private readonly int mask;
    private readonly RaycastHit[] hits = new RaycastHit[16];
    private float offset;                                  // 길 높이 → 땅 높이(보통 음수)
    private bool placed;

    public GiantGroundSnap(int groundMask) { mask = groundMask; }

    public float Offset => offset;

    // pathPoint = 길 위의 점(GiantState.Pose.Position). 그릴 자리를 돌려준다.
    public Vector3 Apply(Vector3 pathPoint, float dt)
    {
        float target = placed ? offset : 0f;
        bool found = false;
        int n = Physics.RaycastNonAlloc(pathPoint + Vector3.up * ProbeUp, Vector3.down, hits, ProbeUp + ProbeDown, mask, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            float d = hits[i].point.y - pathPoint.y;
            if (d > MaxRise || d < -MaxDrop) continue;
            if (d > best) { best = d; found = true; }
        }
        if (found) target = best;
        offset = placed ? Mathf.MoveTowards(offset, target, Follow * dt) : target;
        placed = true;
        return pathPoint + Vector3.up * offset;
    }

    public void Reset() => placed = false;   // 층 이동(워프)·다시 나타남
}
