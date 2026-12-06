// §90 T2 술래 순간이동 규칙(순수 계산 — 시험). T → 작은 지도에서 재료 건물(이번 판 활성 4채 중, 수리 끝난 건물 포함)을 고르면
// 방장이 State.Warps에 {술래, 건물, At = 지금 + Lead}를 쓴다. 모든 시각·모습은 At과 상수에서 파생(네트워크 형식 불변).
// Request1206(Request1202Plan §5.4) 시간표(At 기준): 0~0.4 출발 문이 술래 앞에서 솟음 → 0.4~0.7 문 열림(DoorOpen 소리)
// → 0.7~1.3 술래가 걸어 들어감 → 1.3 몸 숨김(본인 화면 잠깐 어둡게) → 1.3~1.9 출발 문 닫히고 연기와 함께 내려감.
// 도착: 벽장 안 노크 2번(2초) → 0.5초에 열림(문이 열리는 동안 술래가 걸어 나옴, 뚜껑은 솟아오름) → 3.8초에 잠금 해제·쿨타임 시작.
public static class MonsterWarpRules
{
    public const float Lead = 0.3f;          // 요청 → 출발(모든 화면이 받을 여유)
    // 출발 문(Request1206 Q4·Q5)
    public const float DoorRiseSeconds = 0.4f;     // 땅에서 솟음
    public const float DoorOpenSeconds = 0.3f;     // 열림(DoorOpen 소리)
    public const float WalkInSeconds = 0.6f;       // 걸어 들어감
    public const float DepartSeconds = DoorRiseSeconds + DoorOpenSeconds + WalkInSeconds; // 1.3 — 몸이 사라지는 때
    public const float DoorCloseSeconds = 0.3f;    // 사라진 뒤 출발 문 닫힘
    public const float DoorSinkSeconds = 0.3f;     // 닫힌 뒤 땅으로 내려감
    public const float DoorAhead = 1.5f;           // 술래 앞 거리(문 뿌리 = 술래가 들어가 서는 자리)
    public const float DoorClearance = 0.6f;       // 앞이 막혔는지 볼 때 더 보는 거리
    public const float DoorFollowSeconds = 0.2f;   // 처음 이만큼은 각 화면이 보는 술래 위치를 따라간다(보간 차이 줄이기)
    public const float DoorShrink = 0.7f;          // 문이 크면 줄이는 배율
    public const float DoorMaxHeight = 3f;         // 이보다 높으면 DoorShrink
    public const float FadeSeconds = 0.2f;         // 본인 화면: 사라지기 전 어두워짐, 사라진 뒤 밝아짐(각각)
    public const float RattleSeconds = 2f;   // 벽장 안에서 기다림(노크, 사용자: 2초)
    // 노크 소리(MonsterWarpKnock 0.56초)를 벽장 안 시간 동안 두 번: GoneAt 기준 시작 시각
    private static readonly float[] KnockOffsets = { 0.2f, 1.1f };
    public static int KnockCount => KnockOffsets.Length;
    public static float KnockOffset(int i) => KnockOffsets[i];
    public const float KnockSeconds = 0.56f;
    public const float OpenSeconds = 0.5f;
    public const float TotalSeconds = DepartSeconds + RattleSeconds + OpenSeconds;   // 3.8 — 잠금 해제·쿨타임 시작
    // 도착 벽장: 문이 조금 열린 뒤(WalkOutDelay) 다 열릴 때까지 앞으로 걸어 나온다
    public const float WalkOutDelay = 0.15f;
    public const float WalkOutDistance = 1.2f;
    public const float CloseAfter = 3f;      // 연 뒤 문이 닫히기까지
    public const float Cooldown = 10f;       // §90.13 Q2 — Request1206 Q12: 연출이 끝난 뒤(EndAt)부터 센다
    // §92-5 바닥 뚜껑: 술래는 뚜껑 아래(HatchDepth)에서 기다리다가, 뚜껑이 RiseDelay만큼 열린 뒤 RiseSeconds 동안 솟아오른다.
    // Request1206: 3.8초 안에 끝나도록 RiseDelay + RiseSeconds = OpenSeconds(예전 0.2 + 0.7).
    public const float HatchDepth = 1.8f;
    public const float RiseDelay = 0.2f;
    public const float RiseSeconds = OpenSeconds - RiseDelay;

    public enum Phase { Before, Depart, Gone, Rattle, Opening, Out, Done }   // Gone은 예전 이름(쓰지 않음), Rattle = 벽장 안(노크)

    public static double DoorOpenAt(EscapeState.Warp w) => w.At + DoorRiseSeconds;
    public static double WalkInAt(EscapeState.Warp w) => DoorOpenAt(w) + DoorOpenSeconds;
    public static double GoneAt(EscapeState.Warp w) => w.At + DepartSeconds;
    public static double DoorGoneAt(EscapeState.Warp w) => GoneAt(w) + DoorCloseSeconds + DoorSinkSeconds;
    public static double OpenAt(EscapeState.Warp w) => GoneAt(w) + RattleSeconds;
    public static double DoneAt(EscapeState.Warp w) => OpenAt(w) + OpenSeconds;
    public static double EndAt(EscapeState.Warp w) => DoneAt(w);   // = At + TotalSeconds
    // public static double RemoveAt(EscapeState.Warp w) => DoneAt(w) + CloseAfter;
    // 연출(도착 벽장 열림 유지)이 끝나는 때. 이 뒤의 항목은 화면이 그리지 않는다(Phase.Done).
    public static double ShowOverAt(EscapeState.Warp w) => DoneAt(w) + CloseAfter;
    // PR #5 리뷰 4: 항목을 쿨타임이 끝날 때까지 남긴다 — 방장이 바뀌어도 WarpIndex로 쿨타임 중 요청을 거절한다(상태 형식 불변).
    // 쿨타임 배율(MonsterModifiers)은 방장 상태(RageActive)만 보므로 방장·본인·새 방장이 같은 값을 계산한다.
    public static double RemoveAt(EscapeState.Warp w, float cooldown) => System.Math.Max(ShowOverAt(w), ReadyClock(w, cooldown));
    // Intentional: uses the rage factor at the moment of the check (state-only, so host, owner and a new host agree).
    // Rage only shortens the cooldown and never turns off, so a late switch can only remove the entry earlier, never extend it.
    public static double RemoveAt(EscapeState.Warp w) => RemoveAt(w, MonsterModifiers.Cooldown(Cooldown));
    public static double RiseEndAt(EscapeState.Warp w) => DoneAt(w);   // RiseDelay + RiseSeconds = OpenSeconds

    // ---------------- Request1206 행동 막기·쿨타임(단일 출처) ----------------

    // 이 순간이동이 연출 중인가(At ≤ now < At + 3.8). 술래 행동(잡기·돌진·바주카·스킬) 막기는 이것만 묻는다.
    public static bool Locked(EscapeState.Warp w, double now) => now >= w.At && now < EndAt(w);

    public static bool Locked(IEscapeStateView s, int actor, double now)
    {
        if (s == null) return false;
        var warps = s.Warps;
        for (int i = 0; i < warps.Count; i++) if (warps[i].Actor == actor && Locked(warps[i], now)) return true;
        return false;
    }

    // 쿨타임이 끝나는 공용 시각: 연출 끝(At + 3.8) + 쿨타임(강화 포함 값을 넘긴다).
    public static double ReadyClock(EscapeState.Warp w, float cooldown) => EndAt(w) + cooldown;

    // 요청한 때부터 다시 쓸 수 있을 때까지(방장은 요청을 받은 때, 본인은 고른 때부터 센다): Lead + 3.8 + 쿨타임.
    public static float ReadyDelayFromRequest(float cooldown) => Lead + TotalSeconds + cooldown;

    // 요청한 때부터 연출이 끝날 때까지(본인 화면 "사용 중" 표시).
    public const float BusyFromRequest = Lead + TotalSeconds;

    // PR #5 리뷰 1: 본인 화면은 고른 때 쿨타임·"사용 중"을 먼저 세우고, 이 시간 안에 방장이 쓴 내 Warps 항목이 안 보이면(거절) 요청 전 값으로 되돌린다.
    public const float ConfirmSlack = 1.0f;                     // 넉넉한 왕복 지연
    public const float ConfirmSeconds = Lead + ConfirmSlack;    // 요청 → 확인 기한(Time.time 기준)

    // 내 요청이 받아들여졌는가: 내 항목(Actor)이 있고 At이 요청 시각(requestClock = 보낸 때의 Net.Clock.Time) 이후.
    public static bool Accepted(IEscapeStateView s, int actor, double requestClock)
    {
        if (s == null) return false;
        var warps = s.Warps;
        for (int i = 0; i < warps.Count; i++) if (warps[i].Actor == actor && warps[i].At >= requestClock) return true;
        return false;
    }

    // 기다리는 요청을 되돌릴 때인가: 받아들여지지 않은 채 확인 기한(requestTime + ConfirmSeconds, Time.time 기준)이 지났다.
    public static bool ShouldRollBack(bool pending, bool accepted, float now, float requestTime) =>
        pending && !accepted && now >= (float)(requestTime + ConfirmSeconds);   // explicit cast: the runtime may keep the sum in higher precision than a float deadline

    // PR #5 리뷰 4: 방장 검사 — 이 술래가 연출 중(Locked)이거나 Warps 항목이 아직 남아 있으면 거절한다.
    // 상태만 보므로 방장이 바뀌어도(처리기의 warpReadyAt이 비어도) 같은 답이다.
    public static bool HostRejectsInProgress(IEscapeStateView s, int actor, double clock) =>
        s != null && (Locked(s, actor, clock) || s.WarpIndex(actor) >= 0);

    // ---------------- Request1206 Q11 맞는 효과(효과 담당이 묻는다) ----------------

    // 사라진 동안(GoneAt ~ OpenAt)은 맞지 않는다.
    public static bool Untouchable(EscapeState.Warp w, double now) => now >= GoneAt(w) && now < OpenAt(w);

    public static bool Untouchable(IEscapeStateView s, int actor, double now)
    {
        if (s == null) return false;
        var warps = s.Warps;
        for (int i = 0; i < warps.Count; i++) if (warps[i].Actor == actor && Untouchable(warps[i], now)) return true;
        return false;
    }

    // 출발 중(보이는 동안) 맞은 효과가 끝나는 시각: 사라지기 전까지 흐른 만큼 빼고, 남은 시간은 연출이 끝난 뒤(EndAt)부터 흐른다.
    // 출발 중이 아니면 hitAt + duration 그대로.
    public static double DeferredEffectEnd(EscapeState.Warp w, double hitAt, float duration)
    {
        if (hitAt < w.At || hitAt >= GoneAt(w)) return hitAt + duration;
        double left = duration - (GoneAt(w) - hitAt);
        return left <= 0 ? hitAt + duration : EndAt(w) + left;
    }

    // 기절(도구에 맞음)을 언제 줄지: Ignore = 사라진 동안이라 맞지 않음, Deferred = 출발 중에 맞아 연출이 끝난 뒤(startAt = EndAt)부터
    // remaining초(끝 시각 = DeferredEffectEnd), Now = 바로 seconds초(출발 중 맞았어도 사라지기 전에 끝나면 바로).
    public enum HitTiming { Now, Ignore, Deferred }

    public static HitTiming StunTiming(IEscapeStateView s, int actor, double hitAt, float seconds, out double startAt, out float remaining)
    {
        startAt = hitAt;
        remaining = seconds;
        if (s == null) return HitTiming.Now;
        var warps = s.Warps;
        for (int i = 0; i < warps.Count; i++)
        {
            EscapeState.Warp w = warps[i];
            if (w.Actor != actor) continue;
            if (Untouchable(w, hitAt)) return HitTiming.Ignore;
            if (hitAt < w.At || hitAt >= GoneAt(w)) continue;
            double end = DeferredEffectEnd(w, hitAt, seconds);
            if (end <= hitAt + seconds) continue;
            startAt = EndAt(w);
            remaining = (float)(end - startAt);
            return HitTiming.Deferred;
        }
        return HitTiming.Now;
    }

    // ---------------- Request1206 출발 문 모습 ----------------

    // 출발 문이 솟은 정도(0 = 땅 아래, 1 = 다 솟음): 솟음 → 유지 → 닫힌 뒤 내려감.
    public static float DepartDoorRise01(EscapeState.Warp w, double now)
    {
        double t = now - w.At;
        if (t <= 0) return 0f;
        if (t < DoorRiseSeconds) return UnityEngine.Mathf.SmoothStep(0f, 1f, (float)(t / DoorRiseSeconds));
        double sink = now - (GoneAt(w) + DoorCloseSeconds);
        if (sink <= 0) return 1f;
        if (sink >= DoorSinkSeconds) return 0f;
        return UnityEngine.Mathf.SmoothStep(1f, 0f, (float)(sink / DoorSinkSeconds));
    }

    // 출발 문이 열린 정도(0 = 닫힘, 1 = 다 열림): 솟은 뒤 열림 → 걸어 들어가는 동안 열림 → 사라지면 닫힘.
    public static float DepartDoorOpen01(EscapeState.Warp w, double now)
    {
        double open = now - DoorOpenAt(w);
        if (open <= 0) return 0f;
        if (open < DoorOpenSeconds) return (float)(open / DoorOpenSeconds);
        double close = now - GoneAt(w);
        if (close <= 0) return 1f;
        if (close >= DoorCloseSeconds) return 0f;
        return (float)(1 - close / DoorCloseSeconds);
    }

    // 출발 문을 그리는 동안.
    public static bool DepartDoorVisible(EscapeState.Warp w, double now) => now >= w.At && now < DoorGoneAt(w);

    // 걸어 들어간 정도(0 = 제자리, 1 = 문 안 자리).
    public static float WalkIn01(EscapeState.Warp w, double now)
    {
        double t = now - WalkInAt(w);
        if (t <= 0) return 0f;
        if (t >= WalkInSeconds) return 1f;
        return UnityEngine.Mathf.SmoothStep(0f, 1f, (float)(t / WalkInSeconds));
    }

    // 도착 벽장에서 걸어 나온 정도(0 = 벽장 안, 1 = WalkOutDistance 앞). 뚜껑은 걸어 나오지 않는다(Rise01).
    public static float WalkOut01(EscapeState.Warp w, double now)
    {
        double t = now - OpenAt(w) - WalkOutDelay;
        double span = OpenSeconds - WalkOutDelay;
        if (t <= 0) return 0f;
        if (t >= span) return 1f;
        return UnityEngine.Mathf.SmoothStep(0f, 1f, (float)(t / span));
    }

    // 술래가 연출로 걷는 중인가(출발 문으로 들어감, 벽장에서 나옴) — 걷는 애니메이션을 허용할 때 묻는다.
    public static bool WalkingAt(EscapeState.Warp w, double now, bool hatch)
    {
        if (now >= WalkInAt(w) && now < GoneAt(w)) return true;
        return !hatch && now >= OpenAt(w) + WalkOutDelay && now < DoneAt(w);
    }

    // 본인 화면 어둡게(0 ~ 1): 사라지기 FadeSeconds 전부터 어두워지고, 사라진 뒤 FadeSeconds 동안 밝아진다.
    public static float Fade01(EscapeState.Warp w, double now)
    {
        double t = now - GoneAt(w);
        if (t <= -FadeSeconds || t >= FadeSeconds) return 0f;
        return t < 0 ? (float)(1 + t / FadeSeconds) : (float)(1 - t / FadeSeconds);
    }

    // 출발 문 뿌리(술래가 들어가 서는 자리): 술래 앞 DoorAhead. 앞이 막혔으면 술래 자리.
    public static UnityEngine.Vector3 DepartDoorRoot(UnityEngine.Vector3 monster, UnityEngine.Vector3 forward, bool blocked) =>
        blocked ? monster : monster + Flat(forward) * DoorAhead;

    // 출발 문 방향: 문(벽장 앞면)이 술래를 마주 본다.
    public static UnityEngine.Quaternion DepartDoorFacing(UnityEngine.Vector3 forward) =>
        UnityEngine.Quaternion.LookRotation(-Flat(forward), UnityEngine.Vector3.up);

    // 앞이 막혔는지 볼 거리.
    public const float DoorProbeDistance = DoorAhead + DoorClearance;

    // 모델 높이(m)에 따른 출발 문 배율.
    public static float DepartDoorScale(float height) => height > DoorMaxHeight ? DoorShrink : 1f;

    public static UnityEngine.Vector3 Flat(UnityEngine.Vector3 v)
    {
        v.y = 0f;
        float m = v.magnitude;
        return m > 1e-4f ? v / m : UnityEngine.Vector3.forward;
    }

    // Request1127 14부 C1: 이 술래가 지금 순간이동 중인가(신청 시각부터 다 나올 때까지 + 여유) — 순간이동 기록 도구가 정상 이동으로 본다.
    // 여유가 붙어 있어 행동 막기에는 쓰지 않는다(행동 막기 = Locked).
    public const double WarpProbeSlack = 1.0;
    public static bool Warping(IEscapeStateView s, int actor, double now)
    {
        if (s == null) return false;
        var warps = s.Warps;
        for (int i = 0; i < warps.Count; i++)
        {
            EscapeState.Warp w = warps[i];
            if (w.Actor == actor && now >= w.At - WarpProbeSlack && now <= System.Math.Max(DoneAt(w), RiseEndAt(w)) + WarpProbeSlack) return true;
        }
        return false;
    }

    // 뚜껑 아래에서 올라온 정도(0 = 아래에서 기다림, 1 = 바닥 위).
    public static float Rise01(EscapeState.Warp w, double now)
    {
        double t = now - OpenAt(w) - RiseDelay;
        if (t <= 0) return 0f;
        if (t >= RiseSeconds) return 1f;
        return UnityEngine.Mathf.SmoothStep(0f, 1f, (float)(t / RiseSeconds));
    }

    // 지금까지 소리가 나야 했던 노크 수(0 ~ KnockCount). 화면은 이미 낸 수와 비교해 하나씩 낸다.
    public static int KnocksDue(EscapeState.Warp w, double now)
    {
        double t = now - GoneAt(w);
        int n = 0;
        for (int i = 0; i < KnockOffsets.Length; i++) if (t >= KnockOffsets[i]) n++;
        return n;
    }

    // 노크 소리가 나는 동안 벽장 문을 흔든다(0 또는 1).
    public static float KnockShake(EscapeState.Warp w, double now)
    {
        if (now >= OpenAt(w)) return 0f;
        double t = now - GoneAt(w);
        for (int i = 0; i < KnockOffsets.Length; i++)
            if (t >= KnockOffsets[i] && t < KnockOffsets[i] + KnockSeconds) return 1f;
        return 0f;
    }

    // 술래 몸을 숨기는 동안: 사라진 뒤 벽장은 문이 열릴 때까지, 뚜껑은 올라오기 시작할 때까지(출발 문으로 걸어 들어가는 동안은 보인다).
    public static bool BodyHidden(EscapeState.Warp w, double now, bool hatch)
    {
        if (now < GoneAt(w)) return false;
        if (now < OpenAt(w)) return true;
        return hatch && now < OpenAt(w) + RiseDelay;
    }

    // 본인 술래가 못 움직이는 때까지(At부터): Request1206 벽장·뚜껑 모두 연출 끝(EndAt = DoneAt = RiseEndAt).
    public static double LockUntil(EscapeState.Warp w, bool hatch) => hatch ? System.Math.Max(EndAt(w), RiseEndAt(w)) : EndAt(w);

    public static Phase PhaseAt(EscapeState.Warp w, double now)
    {
        if (now < w.At) return Phase.Before;
        if (now < GoneAt(w)) return Phase.Depart;
        if (now < OpenAt(w)) return Phase.Rattle;
        if (now < DoneAt(w)) return Phase.Opening;
        if (now < ShowOverAt(w)) return Phase.Out;
        return Phase.Done;
    }

    // 문이 열린 정도(0 = 닫힘, 1 = 다 열림): 열림 → CloseAfter 동안 유지 → 0.5초 동안 닫힘.
    public static float DoorOpen(EscapeState.Warp w, double now)
    {
        double t = now - OpenAt(w);
        if (t <= 0) return 0f;
        if (t < OpenSeconds) return (float)(t / OpenSeconds);
        double close = t - OpenSeconds - CloseAfter;
        if (close <= 0) return 1f;
        return (float)System.Math.Max(0, 1 - close / OpenSeconds);
    }

    // 도착 문이 다 닫히는 때(DoorOpen이 0이 되는 때).
    public static double ClosedAt(EscapeState.Warp w) => ShowOverAt(w) + OpenSeconds;

    // 이 항목의 도착 벽장이 아직 움직이는가(문이 다 닫힌 뒤 쿨타임 동안만 남은 항목은 아니다).
    public static bool ArrivingAt(EscapeState.Warp w, double now) => now < ClosedAt(w);

    // 고를 수 있는 건물: 이번 판 활성(수리 끝난 것 포함).
    public static bool CanPick(IEscapeStateView s, int building) =>
        s != null && building >= 0 && building < s.Buildings.Count && s.Buildings[building].Active;

    // 방장 검사(순수): 술래·사냥 시간·쿨타임·진행 중 아님·고를 수 있는 건물.
    public static bool Allows(IEscapeStateView s, int actor, int building, bool isMonster, bool phaseOk, float now, float readyAt)
    {
        if (!isMonster || !phaseOk || !CanPick(s, building)) return false;
        if (now < readyAt) return false;
        return s.WarpIndex(actor) < 0;
    }

    // Request1202 P1 #9 껌 적중 봉인(5초) 중이면 순간이동하지 않는다(clock = Net.Clock.Time). 방장 MonsterWarpHandler가 쓴다.
    public static bool AllowsUnsealed(IEscapeStateView s, int actor, int building, bool isMonster, bool phaseOk, float now, float readyAt, double clock) =>
        !MonsterEffectRules.IsSealed(s, actor, clock) && Allows(s, actor, building, isMonster, phaseOk, now, readyAt);
}
