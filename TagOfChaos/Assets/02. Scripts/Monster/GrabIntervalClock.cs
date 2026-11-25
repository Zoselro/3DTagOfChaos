using System.Collections.Generic;

// Request1009Plan.md §105.4 G1·G2 — 같은 술래의 연속 잡기 간격을 "술래 화면이 잡은 순간"의 서버 시각(GrabClaim.SeenStamp,
// PhotonNetwork.ServerTimestamp ms)으로 잰다. 예전에는 방장이 요청을 처리한 Time.time으로 재서, 첫 요청이 늦게 처리되거나
// 방장이 3 fps 아래로 느려 Time.time이 실제보다 덜 가면(maximumDeltaTime) 정상 간격(2.6 s)도 0.4 s로 보여 TooSoon으로 거절됐다.
// 술래가 보낸 시각은 방장이 받은 시각보다 미래일 수 없게 자른다 — 시각을 꾸며 간격을 늘리지 못한다(너무 오래된 요청은 ClaimTooOld가 거절).
public sealed class GrabIntervalClock
{
    // §108 C4: 던지기(바주카·수색 폭탄·도구) 쿨타임도 같은 시계를 쓴다(CooldownRules.TooSoon).
    private readonly Dictionary<int, int> lastStamp = new Dictionary<int, int>();

    // 간격 계산에 쓸 시각: 술래가 본 시각, 단 지금(방장이 받은 시각)보다 늦으면 지금.
    public static int EffectiveStamp(int claimStamp, int nowStamp) => unchecked(nowStamp - claimStamp) < 0 ? nowStamp : claimStamp;

    // 직전 확정 뒤 지난 초(서버 시각 차이 — 넘침 안전). 기록이 없으면 무한.
    public float SecondsSinceLast(int monsterActor, int stamp) =>
        lastStamp.TryGetValue(monsterActor, out int previous) ? unchecked(stamp - previous) / 1000f : float.MaxValue;

    public void Record(int monsterActor, int stamp) => lastStamp[monsterActor] = stamp;

    public void Clear() => lastStamp.Clear();
}

// 쿨타임 판정(순수 계산 — 시험): 직전 승인 뒤 지난 초가 쿨타임 − 여유보다 짧으면 너무 이르다.
public static class CooldownRules
{
    public static bool TooSoon(float sinceLast, float cooldown, float slack) => sinceLast < cooldown - slack;
}
