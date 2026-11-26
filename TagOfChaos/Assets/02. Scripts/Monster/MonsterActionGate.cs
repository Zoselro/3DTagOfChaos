// §109 B 술래 큰 행동(처형·바주카 발사)은 한 번에 하나(사용자 재현: 바주카로 죽였는데 처형이 나가거나, 처형 뒤 바주카가 나감).
// - 처형: 시작 ~ 동작이 끝나거나 취소될 때까지. 바주카: 발사 ~ 폭발 결과가 올 때까지(안 오면 maxSeconds 뒤 풀림).
// - 끝난 뒤 Grace(0.3초)는 다음 행동을 받지 않는다 — 같은 클릭이 다른 행동으로 새지 않게.
// - 돌진 중 몸이 닿아 잡는 것(돌진 → 처형)은 원래대로 허용(돌진은 이 문을 거치지 않는다).
// 본인 화면(술래 주인)만 의미가 있다. 시각은 부르는 쪽이 넣는다(순수 — 시험).
public enum MonsterActionKind { Grab, BazookaFire, Slam }   // §110 W Slam = 무지개 상자 내려찍기

public sealed class MonsterActionGate
{
    public const float Grace = 0.3f;

    private MonsterActionKind? busy;
    private float busyUntil = -1f;   // busy면 최대 시각, 아니면 Grace 끝 시각

    public MonsterActionKind? Busy => busy;

    public bool IsIdle(float now)
    {
        if (busy != null && now >= busyUntil) { busy = null; busyUntil += Grace; } // 결과가 끝내 안 왔다 — 시한 + Grace 뒤 풀림
        return busy == null && now >= busyUntil;
    }

    public bool TryEnter(MonsterActionKind kind, float now, float maxSeconds)
    {
        if (!IsIdle(now)) return false;
        busy = kind;
        busyUntil = now + maxSeconds;
        return true;
    }

    public void Leave(MonsterActionKind kind, float now)
    {
        if (busy != kind) return;
        busy = null;
        busyUntil = now + Grace;
    }
}
