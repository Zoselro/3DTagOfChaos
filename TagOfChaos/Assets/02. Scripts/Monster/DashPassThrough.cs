using System.Collections.Generic;
using UnityEngine;

// Request1009Plan.md §106 D3·Q3 — 돌진하는 동안 작은 소품을 뚫고 지나가게 한다(순수 C# 협력 클래스 — MonsterTentacleDash처럼 MonsterController가 소유).
// 돌진 시작 때 돌진 길을 한 번 훑어 필터가 통과라 한 콜라이더만 몸과의 충돌을 끈다. 돌진이 끝나면 되돌리되, 몸이 아직 그 소품 안에 있으면
// 걸어서 빠져나올 때까지 그 소품만 계속 통과(되돌리면 물리가 몸을 밀어내 튕기거나 낀다). MaxHoldSeconds가 지나면 강제로 되돌린다.
// 본인 화면에서만 쓴다(몸을 움직이는 것은 술래 본인뿐 — 다른 화면은 위치 동기화로 본다).
public sealed class DashPassThrough
{
    public const float PathMargin = 0.3f;     // 몸 둘레 여유(m)
    public const float MaxHoldSeconds = 10f;  // 끝난 뒤 소품 안에 남아 있어도 이만큼 지나면 되돌린다(§106 Q3: 걸어서 나올 때까지 — 안전 상한만)
    private const int MaxHits = 256;

    private readonly Collider body;
    private readonly IDashObstacleFilter filter;
    private readonly int mask;
    private readonly Collider[] hits = new Collider[MaxHits];
    private readonly List<Collider> ignored = new List<Collider>();
    private readonly HashSet<Collider> ignoredSet = new HashSet<Collider>();
    private bool active;
    private float endedAt = -1f;

    public DashPassThrough(Collider body, IDashObstacleFilter filter, int mask)
    {
        this.body = body;
        this.filter = filter;
        this.mask = mask;
    }

    public int IgnoredCount => ignored.Count;
    public bool IsIgnored(Collider c) => c != null && ignoredSet.Contains(c);

    // 돌진 시작: 발 위치·수평 방향·거리. 몸 높이 전체를 덮는 누운 캡슐로 길을 한 번 훑는다.
    public void Begin(Vector3 feet, Vector3 direction, float distance, float bodyRadius, float bodyHeight)
    {
        if (body == null || filter == null) return;
        active = true;
        endedAt = -1f;
        Vector3 dir = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        float half = Mathf.Max(bodyRadius, bodyHeight * 0.5f) + PathMargin;
        Vector3 a = feet + Vector3.up * (bodyHeight * 0.5f);
        Vector3 b = a + dir * distance;
        int n = Physics.OverlapCapsuleNonAlloc(a, b, half, hits, mask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Collider c = hits[i];
            if (c == body || ignoredSet.Contains(c) || !filter.PassThrough(c)) continue;
            Physics.IgnoreCollision(body, c, true);
            ignored.Add(c);
            ignoredSet.Add(c);
        }
    }

    // 매 물리 스텝. dashing = 지금 돌진 이동 중인가.
    public void Tick(bool dashing, float now)
    {
        if (ignored.Count == 0) { active = false; return; }
        if (dashing) return;
        if (active) { active = false; endedAt = now; }
        for (int i = ignored.Count - 1; i >= 0; i--)
        {
            Collider c = ignored[i];
            bool inside = c != null && body != null && Overlaps(body, c);
            if (!ShouldRestore(c != null, inside, now - endedAt)) continue;
            if (c != null && body != null) Physics.IgnoreCollision(body, c, false);
            ignoredSet.Remove(c);
            ignored.RemoveAt(i);
        }
    }

    // 모두 즉시 되돌린다(리스폰·순간이동·파괴).
    public void RestoreAll()
    {
        foreach (Collider c in ignored) if (c != null && body != null) Physics.IgnoreCollision(body, c, false);
        ignored.Clear();
        ignoredSet.Clear();
        active = false;
    }

    // 되돌릴지(순수 계산 — 시험): 사라진 소품·빠져나온 소품은 바로, 안에 있으면 MaxHoldSeconds까지 기다린다.
    public static bool ShouldRestore(bool exists, bool insideNow, float sinceEnd) =>
        !exists || !insideNow || sinceEnd >= MaxHoldSeconds;

    private static bool Overlaps(Collider a, Collider b)
    {
        if (!a.bounds.Intersects(b.bounds)) return false;
        return Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out _);
    }
}
