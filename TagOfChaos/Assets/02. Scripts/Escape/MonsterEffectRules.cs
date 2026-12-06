// Request1202 P1 #9·#18 술래 효과(방장 상태 Slows — 종류 Kind)의 규칙을 한 곳에(캡슐화, 순수 계산 — 시험).
// - 껌 적중(GumHit): 느려짐 3.5초 + 모든 스킬 봉인 5초(잡기·돌진·순간이동·바주카·내려찍기). 다시 맞으면 새로 센다.
// - 껌 웅덩이(GumPuddle): 느려짐 3.5초만.
// - AI 잡기(DecoyCatch): 느려짐 5초(진짜 쿠키 잡기는 해당 없음). 다시 잡으면 새로 센다.
// 같은 술래·같은 종류는 기록 하나(방장 AddMonsterEffect가 덮어씀), 다른 종류는 함께 둔다 — 느려짐은 겹쳐도 곱하지 않고 SlowScale 하나(= 더 긴 쪽).
// 시각은 Net.Clock.Time — 방장과 모든 화면이 같은 상태로 같은 값을 계산한다.
public enum MonsterEffectKind : byte
{
    GumHit = 0,      // 기본값 — v15 이전 기록과 같은 뜻
    GumPuddle = 1,
    DecoyCatch = 2,
}

public static class MonsterEffectRules
{
    public const float SlowScale = GumTrapRules.SlowFactor;        // 이동속도 배율(50%)
    public const float GumSlowSeconds = GumTrapRules.SlowSeconds;  // 껌 적중·웅덩이 느려짐
    public const float GumSealSeconds = 5f;                        // 껌 적중 스킬 봉인
    public const float DecoyCatchSlowSeconds = 5f;                 // AI 잡기 느려짐
    public const double RemoveGrace = 0.5;                         // 효과가 끝나고 기록을 지우기까지 여유(늦게 받은 화면도 끝을 그리게)

    public static float SlowSecondsOf(MonsterEffectKind kind) => kind == MonsterEffectKind.DecoyCatch ? DecoyCatchSlowSeconds : GumSlowSeconds;

    public static float SealSecondsOf(MonsterEffectKind kind) => kind == MonsterEffectKind.GumHit ? GumSealSeconds : 0f;

    // 기록 수명(느려짐·봉인 중 긴 쪽). 방장 TickGum이 At + LifeOf + RemoveGrace에 지운다.
    public static float LifeOf(MonsterEffectKind kind)
    {
        float slow = SlowSecondsOf(kind);
        float seal = SealSecondsOf(kind);
        return slow > seal ? slow : seal;
    }

    public static bool ShouldRemove(EscapeState.Slow x, double now) => now >= x.At + LifeOf(x.Kind) + RemoveGrace;

    // Request1206 Q11 순간이동 중 맞은 효과의 기록 시각(방장 AddMonsterEffect가 duration = LifeOf(kind)로 묻는다). null = 무시(사라진 동안 — MonsterWarpRules.Untouchable).
    // 끝나는 시각은 MonsterWarpRules.DeferredEffectEnd 하나로 정한다(기절 StunTiming과 같은 기준): 출발 중(At ≤ hit < GoneAt)에 맞았고
    // 사라지기 전에 끝나지 않으면(남은 시간 > 0) 기록 시각 = 끝 − duration(= hit + (EndAt − GoneAt))으로 밀어 연출이 끝난 뒤(EndAt) 남은 만큼 흐르게 한다.
    // 남은 시간 ≤ 0이면(사라지기 전에 끝남) 미루지 않고 hit 그대로. 출발 중이 아니면(연출 창 밖에 남은 쿨타임 중 항목 포함) hit 그대로.
    // 한 기록에 느려짐·봉인이 함께 있으면 duration은 긴 쪽(LifeOf) 기준이다 — 짧은 쪽도 같은 At에서 센다.
    // 기록 시각만 바꾸므로 상태 형식은 그대로이고, 방장 교체·늦게 들어온 사람도 같은 Slows로 같은 값을 본다(Remaining·ShouldRemove는 At 기준).
    public static double? EffectAt(IEscapeStateView s, int monsterActor, double hitAt, float duration)
    {
        if (s == null) return hitAt;
        var warps = s.Warps;
        double at = hitAt;
        for (int i = 0; i < warps.Count; i++)
        {
            EscapeState.Warp w = warps[i];
            if (w.Actor != monsterActor) continue;
            if (MonsterWarpRules.Untouchable(w, hitAt)) return null;
            double end = MonsterWarpRules.DeferredEffectEnd(w, hitAt, duration);
            if (end > hitAt + duration) at = end - duration;
        }
        return at;
    }

    // 사라진 동안인 술래는 맞지 않는다(웅덩이 밟기도 일어나지 않음).
    public static bool Untouchable(IEscapeStateView s, int monsterActor, double now) => MonsterWarpRules.Untouchable(s, monsterActor, now);

    public static bool IsSlowed(IEscapeStateView s, int monsterActor, double now) => Remaining(s, monsterActor, now, false) > 0f;

    // 이동속도 배율: 느려짐 효과가 하나라도 있으면 SlowScale(겹쳐도 곱하지 않음), 없으면 1.
    public static float SlowFactor(IEscapeStateView s, int monsterActor, double now) => IsSlowed(s, monsterActor, now) ? SlowScale : 1f;

    // 모든 스킬(잡기·돌진·순간이동·바주카·내려찍기) 봉인 중인지.
    public static bool IsSealed(IEscapeStateView s, int monsterActor, double now) => Remaining(s, monsterActor, now, true) > 0f;

    // 봉인이 남은 시간(초, 없으면 0) — 화면 표시용.
    public static float SealRemaining(IEscapeStateView s, int monsterActor, double now) => Remaining(s, monsterActor, now, true);

    // 느려짐이 남은 시간(초, 없으면 0) — 화면 표시용.
    public static float SlowRemaining(IEscapeStateView s, int monsterActor, double now) => Remaining(s, monsterActor, now, false);

    private static float Remaining(IEscapeStateView s, int monsterActor, double now, bool seal)
    {
        if (s == null) return 0f;
        var list = s.Slows;
        double best = 0;
        for (int i = 0; i < list.Count; i++)
        {
            EscapeState.Slow x = list[i];
            if (x.Actor != monsterActor || now < x.At) continue;
            double left = x.At + (seal ? SealSecondsOf(x.Kind) : SlowSecondsOf(x.Kind)) - now;
            if (left > best) best = left;
        }
        return (float)best;
    }
}
