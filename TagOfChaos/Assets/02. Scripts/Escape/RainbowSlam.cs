using UnityEngine;

// §110.7 W 술래 내려찍기(무지개 상자 — 나중에 다른 사물도). 사용자 결정(2026-11-26):
// - 좌클릭(잡기와 같은 키)으로 상자를 보고 내려찍는다. 잡을 사람·AI를 조준하고 있으면 잡기가 먼저.
// - 3번 맞으면 부서진다(시간 제한 없음, 금은 술래가 바뀌어도 남음). 금 간 상자도 쿠키는 열 수 있다.
// - 동작은 Blender의 바닥용(Monster_Slam_Low, 손바닥 높이 0.75 m)·허리 높이용(Monster_Slam_High, 2.58 m) 두 개를
//   대상 윗면 높이로 섞는다(1D 블렌드) — 허리를 숙여 낮은 사물, 덜 숙여 높은 사물. 손이 닿는 곳은 몸 앞 StrikeForward.
// - 소리: 사용자가 고른 "포효 + 부서짐"을 둘로 나눠 마지막(3번째) 내려찍기 시작에 포효, 부서지는 순간 부서짐.

// 내려찍을 수 있는 것(추상화) — 무지개 상자가 구현한다. 다른 사물도 이것만 구현하면 같은 동작으로 칠 수 있다.
public interface ISlamTarget
{
    Vector3 SlamPoint { get; }          // 손바닥이 닿을 윗면 가운데(세계)
    bool CanSlam(MonsterController monster);
    bool IsFinalBlow { get; }           // 이번 한 번이면 부서진다(포효 소리)
    void RequestHit();                  // 손바닥이 닿는 순간(술래 본인 화면) — 방장에게 요청
}

// 순수 규칙(시험)
public static class SlamRules
{
    public const float Seconds = 2f;               // 동작 길이(60프레임 / 30fps)
    public const float HitAt = 28f / 30f;          // 손바닥이 닿는 프레임
    public const float ApproachSeconds = 0.6f;     // 들어 올리는 동안 알맞은 자리로 다가서며 돈다
    public const float LowHand = 0.75f;            // Monster_Slam_Low 손바닥 높이(발 기준, m)
    public const float HighHand = 2.58f;           // Monster_Slam_High
    public const float StrikeForward = 1.95f;      // 손바닥이 닿는 곳 — 몸 중심 앞(m)
    public const float MaxStartDistance = 5.5f;    // 이 수평 거리 안의 대상만(방장 InteractReach 6 m 안쪽)
    public const float MaxLookAngle = 35f;         // 보고 있다고 볼 각도(카메라 앞 방향과 대상 사이)

    // 대상 윗면 높이(발 기준) → 블렌드 0(바닥용)~1(허리 높이용)
    public static float Blend(float topAboveFeet) => Mathf.Clamp01(Mathf.InverseLerp(LowHand, HighHand, topAboveFeet));

    // 대상 앞에 설 자리: 대상에서 지금 몸 쪽으로 StrikeForward만큼(수평), 높이는 지금 그대로
    public static Vector3 StandPoint(Vector3 body, Vector3 target)
    {
        Vector3 away = body - target; away.y = 0f;
        if (away.sqrMagnitude < 1e-4f) away = Vector3.back;
        Vector3 p = target + away.normalized * StrikeForward;
        p.y = body.y;
        return p;
    }

    public static bool InStartRange(Vector3 body, Vector3 target)
    {
        Vector3 d = target - body; d.y = 0f;
        return d.magnitude <= MaxStartDistance;
    }

    public static bool IsLookingAt(Vector3 eye, Vector3 forward, Vector3 target)
    {
        Vector3 d = target - eye;
        return d.sqrMagnitude > 1e-4f && Vector3.Angle(forward, d) <= MaxLookAngle;
    }
}

// 술래 본인: 좌클릭 → 대상 고르기 → 문(MonsterActionGate) → 모두에게 동작(MonsterController.BeginSlam RPC) → 닿는 순간 요청.
// 캡슐화: 대상 찾기·시각 계산은 여기, 몸 움직임·동작 동기화는 MonsterController.
public sealed class MonsterSlamAction
{
    private readonly MonsterController monster;
    private ISlamTarget target;
    private float startedAt = -1f;
    private bool hitSent;

    public MonsterSlamAction(MonsterController monster) { this.monster = monster; }

    public bool Busy => startedAt >= 0f;

    // 지금 보고 있는 내려찍을 대상(없으면 null) — 장면의 무지개 상자(지금은 하나)
    public static ISlamTarget FindTarget(MonsterController m)
    {
        Camera cam = Camera.main;
        if (cam == null || m == null) return null;
        foreach (RainbowChest c in RainbowChest.Active)
            if (c != null && Aimed(c, m, cam)) return c;
        foreach (SirenCageSlamTarget c in SirenCageSlamTarget.Active)   // Request1202 #10: siren cage breaks in one slam
            if (c != null && Aimed(c, m, cam)) return c;
        return null;
    }

    // CanSlam first: a cage places its SlamPoint on the ring side facing the asking monster.
    private static bool Aimed(ISlamTarget t, MonsterController m, Camera cam) =>
        t.CanSlam(m)
        && SlamRules.InStartRange(m.transform.position, t.SlamPoint)
        && SlamRules.IsLookingAt(cam.transform.position, cam.transform.forward, t.SlamPoint);

    public bool TryBegin(float now)
    {
        if (Busy) return false;
        ISlamTarget t = FindTarget(monster);
        if (t == null) return false;
        if (!monster.Actions.TryEnter(MonsterActionKind.Slam, now, SlamRules.Seconds + 0.5f)) return false;
        target = t;
        startedAt = now;
        hitSent = false;
        Vector3 body = monster.transform.position;
        float blend = SlamRules.Blend(t.SlamPoint.y - body.y);
        monster.BeginSlam(SlamRules.StandPoint(body, t.SlamPoint), t.SlamPoint, blend, t.IsFinalBlow);
        Debug.Log($"[MonsterSlam] Begin blend {blend:F2} final {t.IsFinalBlow} (frame {Time.frameCount}).");
        return true;
    }

    // 본인 화면 Update에서
    public void Tick(float now)
    {
        if (!Busy) return;
        float t = now - startedAt;
        if (!hitSent && t >= SlamRules.HitAt)
        {
            hitSent = true;
            Debug.Log($"[MonsterSlam] Hit at {t:F2}s (frame {Time.frameCount}).");
            target?.RequestHit();
        }
        if (t >= SlamRules.Seconds) End(now);
    }

    public void Cancel(float now) { if (Busy) End(now); }

    private void End(float now)
    {
        startedAt = -1f;
        target = null;
        monster.Actions.Leave(MonsterActionKind.Slam, now);
        monster.EndSlam();
    }
}

// 무지개 상자가 맞을 때 보여 주는 것(추상화·다형성) — 금 단계와 부서짐
public interface IRainbowHitStage { void Present(RainbowChest chest); }

public abstract class RainbowStageBase : IRainbowHitStage
{
    public void Present(RainbowChest chest)
    {
        chest.Wobble();
        Show(chest);
    }
    protected abstract void Show(RainbowChest chest);
}

public sealed class CrackStage : RainbowStageBase
{
    private readonly int level;
    public CrackStage(int level) { this.level = level; }
    protected override void Show(RainbowChest chest) => chest.SetCracks(level);
}

public sealed class ShatterStage : RainbowStageBase
{
    protected override void Show(RainbowChest chest) => chest.Shatter();
}
