// §90 T2 술래 순간이동 규칙(순수 계산 — 시험). T → 작은 지도에서 재료 건물(이번 판 활성 4채 중, 수리 끝난 건물 포함)을 고르면
// 방장이 State.Warps에 {술래, 건물, At = 지금 + Lead}를 쓴다. Request1202 #25: At에 출발 자리에서 문 여는 소리가 나고(DepartSeconds, 그 자리에 멈춤)
// GoneAt에 연기와 함께 사라져 그 건물 벽장(낮은 건물은 바닥 뚜껑) 안으로 옮겨, RattleSeconds 동안 문을 두드린 뒤(노크, 방 안에서 들림)
// OpenSeconds에 걸쳐 열리고 나온다. 모든 시각은 At에서 파생(네트워크 형식 불변). 쿨타임 10초, 사냥·타임어택 시간만.
public static class MonsterWarpRules
{
    public const float Lead = 0.3f;          // 요청 → 출발 문 열기(모든 화면이 받을 여유)
    public const float DepartSeconds = 0.5f; // Request1202 #25 출발 자리 문 여는 소리 → 사라짐
    public const float RattleSeconds = 2f;   // 벽장 안에서 기다림(노크, 사용자: 2초)
    // 노크 소리(MonsterWarpKnock 0.56초)를 벽장 안 시간 동안 두 번: GoneAt 기준 시작 시각
    private static readonly float[] KnockOffsets = { 0.2f, 1.1f };
    public static int KnockCount => KnockOffsets.Length;
    public static float KnockOffset(int i) => KnockOffsets[i];
    public const float KnockSeconds = 0.56f;
    public const float OpenSeconds = 0.5f;
    public const float CloseAfter = 3f;      // 연 뒤 문이 닫히기까지
    public const float Cooldown = 10f;       // §90.13 Q2
    // §92-5 바닥 뚜껑: 술래는 뚜껑 아래(HatchDepth)에서 기다리다가, 뚜껑이 RiseDelay만큼 열린 뒤 RiseSeconds 동안 솟아오른다
    // (예전에는 바닥 위에 서 있다가 열리기 시작하자마자 보여, 뚜껑이 열리기도 전에 나온 것처럼 보였다).
    public const float HatchDepth = 1.8f;
    public const float RiseDelay = 0.2f;
    public const float RiseSeconds = 0.7f;

    public enum Phase { Before, Depart, Gone, Rattle, Opening, Out, Done }   // Gone은 예전 이름(쓰지 않음), Rattle = 벽장 안(노크)

    public static double GoneAt(EscapeState.Warp w) => w.At + DepartSeconds;
    public static double OpenAt(EscapeState.Warp w) => GoneAt(w) + RattleSeconds;
    public static double DoneAt(EscapeState.Warp w) => OpenAt(w) + OpenSeconds;
    public static double RemoveAt(EscapeState.Warp w) => DoneAt(w) + CloseAfter;
    public static double RiseEndAt(EscapeState.Warp w) => OpenAt(w) + RiseDelay + RiseSeconds;

    // Request1127 14부 C1: 이 술래가 지금 순간이동 중인가(신청 시각부터 다 나올 때까지 + 여유) — 순간이동 기록 도구가 정상 이동으로 본다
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

    // 술래 몸을 숨기는 동안: 사라진 뒤 벽장은 문이 열릴 때까지, 뚜껑은 올라오기 시작할 때까지(출발 문 열기 동안은 보인다).
    public static bool BodyHidden(EscapeState.Warp w, double now, bool hatch)
    {
        if (now < GoneAt(w)) return false;
        if (now < OpenAt(w)) return true;
        return hatch && now < OpenAt(w) + RiseDelay;
    }

    // 본인 술래가 못 움직이는 때까지(At부터 — 출발 문 열기 동안도 멈춤): 벽장 = 문이 다 열릴 때, 뚜껑 = 다 올라왔을 때.
    public static double LockUntil(EscapeState.Warp w, bool hatch) => hatch ? System.Math.Max(DoneAt(w), RiseEndAt(w)) : DoneAt(w);

    public static Phase PhaseAt(EscapeState.Warp w, double now)
    {
        if (now < w.At) return Phase.Before;
        if (now < GoneAt(w)) return Phase.Depart;
        if (now < OpenAt(w)) return Phase.Rattle;
        if (now < DoneAt(w)) return Phase.Opening;
        if (now < RemoveAt(w)) return Phase.Out;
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
