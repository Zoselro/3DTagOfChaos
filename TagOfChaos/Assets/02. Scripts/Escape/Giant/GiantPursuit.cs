using System.Collections.Generic;
using UnityEngine;

// 거대 괴물이 대상에게 "어디로" 갈지(Request1009Plan.md §101.2). 속도 곡선(마녀 시간 / 10마다 +1)은 그대로 — 쫓는 방식만 바꾼다.
// - 추상화: IGiantPursuit(목표점·다시 길 만드는 기준). GiantBrain은 어느 구현인지 모른다.
// - 상속: GiantPursuit(거대 괴물 길 위로 올리기 공통) → FollowPursuit(예전: 지금 자리) / InterceptPursuit(앞질러 가로막기).
// - 다형성: GiantChase.Decide가 상황에 맞는 구현을 돌려준다.
// - 캡슐화: 추격 들어가기/나오기(히스테리시스)와 대상 속도 추정은 GiantChase만 안다.
public interface IGiantPursuit
{
    bool Intercepts { get; }
    float RetargetDistance { get; }
    Vector3 Goal(Vector3 giant, Vector3 target, Vector3 targetVelocity);
}

public abstract class GiantPursuit : IGiantPursuit
{
    public abstract bool Intercepts { get; }
    public abstract float RetargetDistance { get; }
    public abstract Vector3 Goal(Vector3 giant, Vector3 target, Vector3 targetVelocity);

    // 앞질러 간 점이 거대 괴물 길 밖(벽·낭떠러지)이면 길 위 가까운 점으로. 길이 없거나 다른 층이면 대상 자리 그대로.
    protected static Vector3 OnGiantMesh(Vector3 p, Vector3 fallback)
    {
        if (!GiantNavMesh.Ready) return p;
        return GiantNavMesh.Sample(p, 4f, out Vector3 on) && !GiantRules.OtherFloor(on.y, fallback.y) ? on : fallback;
    }
}

// 예전 그대로: 대상의 지금 자리, 끝점이 2.5 m 넘게 바뀌면 새 길.
public sealed class FollowPursuit : GiantPursuit
{
    public const float Retarget = 2.5f;
    public override bool Intercepts => false;
    public override float RetargetDistance => Retarget;
    public override Vector3 Goal(Vector3 giant, Vector3 target, Vector3 targetVelocity) => target;
}

// 추격: 대상이 가는 쪽으로 LeadSeconds만큼 앞(최대 MaxLead)을 목표로 — 뒤를 따라가지 않고 앞을 막는다.
// 몸 중심이 그 점으로 오므로 대상이 몸 가운데(StompBodyTrigger 5.5 m) 안에 들어오고 TryBodyStomp가 바로 찍는다.
public sealed class InterceptPursuit : GiantPursuit
{
    public const float LeadSeconds = 0.6f, MaxLead = 5f;
    public const float Retarget = 1.5f;
    public override bool Intercepts => true;
    public override float RetargetDistance => Retarget;
    public override Vector3 Goal(Vector3 giant, Vector3 target, Vector3 targetVelocity) => OnGiantMesh(LeadPoint(target, targetVelocity), target);

    public static Vector3 LeadPoint(Vector3 target, Vector3 velocity)
    {
        Vector3 flat = new Vector3(velocity.x, 0f, velocity.z) * LeadSeconds;
        return target + Vector3.ClampMagnitude(flat, MaxLead);
    }
}

public sealed class GiantChase
{
    public const float EnterRange = 30f, ExitRange = 40f;
    private const float VelocitySmoothing = 0.5f;     // 새 측정과 예전 값을 반씩
    private const float MaxObserveGap = 1f;           // 이보다 오래 못 봤으면 속도를 새로 잰다(순간이동·대상 바뀜)
    private const float MaxSpeed = 20f;               // 순간이동(탈것·엘리베이터)은 속도로 보지 않는다

    private static readonly IGiantPursuit Follow = new FollowPursuit(), Intercept = new InterceptPursuit();
    private readonly Dictionary<int, (Vector3 pos, float at, Vector3 vel)> seen = new Dictionary<int, (Vector3, float, Vector3)>();
    private bool on;

    public bool IsOn => on;

    // sameFloor: 대상이 거대 괴물과 같은 층, outdoors: 대상이 거대 괴물 길 둘레(건물 안·경사로 위가 아님).
    public IGiantPursuit Decide(Vector3 giant, Vector3 target, bool sameFloor, bool outdoors)
    {
        float d = GiantRules.FlatDistance(giant, target);
        on = sameFloor && outdoors && d <= (on ? ExitRange : EnterRange);
        return on ? Intercept : Follow;
    }

    public void Reset() => on = false;

    // 생각할 때마다 대상 위치를 넣으면 부드럽게 한 수평 속도를 돌려준다(원격 캐릭터도 같은 방법 — 리지드바디 속도는 방장 화면에서 믿을 수 없다).
    public Vector3 Observe(int actor, Vector3 pos, float time)
    {
        Vector3 vel = Vector3.zero;
        if (seen.TryGetValue(actor, out var last))
        {
            float dt = time - last.at;
            if (dt > 1e-3f && dt <= MaxObserveGap)
            {
                Vector3 v = (pos - last.pos) / dt;
                v.y = 0f;
                vel = v.magnitude > MaxSpeed ? Vector3.zero : Vector3.Lerp(last.vel, v, VelocitySmoothing);
            }
        }
        seen[actor] = (pos, time, vel);
        return vel;
    }
}
