using System.Collections.Generic;
// using Photon.Pun; // §115 S7

// Request1009Plan.md §108 C1 — PC마다 서버 시계 추정(PhotonNetwork.ServerTimestamp)이 0.2초쯤 다를 수 있다(접속 때 왕복 시간을 반반으로 나눠 추정 —
// 가는 길·오는 길이 다르면 틀린다). 방장이 "술래가 본 시각"을 자기 시계와 그대로 비교하면, 시계가 앞선 술래의 잡기는 미래에서 온 것으로 보여
// 모두 ClaimTooOld로 거절됐다(멀티 시험: age −167~−212 ms, 23번 모두).
// - 추상화: ISenderClock — "그 사람이 본 시각이 방장 기준으로 몇 초 전인가"
// - 캡슐화: SkewCorrectedClock — 사람마다 위치 패킷의 (방장이 받은 시각 − 보낸 쪽이 보낸 시각) 최근 10초 최솟값(= 가장 빠른 전송 + 시계 차이)을 기억해
//   그만큼 빼 시계 차이를 지운다. 표본이 없으면(방장 본인·막 들어옴) 빼지 않는다.
// - 다형성: 사람 잡기(GrabKillAuthority)·AI 잡기(EscapeAuthority)가 같은 인터페이스를 쓰고, 시험은 가짜 시계를 넣는다.
public interface ISenderClock
{
    // 보낸 쪽 시계 차이를 지운 "본 뒤 흐른 초"(받는 범위 검사용).
    float ClaimAge(int actor, int seenStamp);
    // 지금 이 순간을 보낸 쪽 시계로 읽은 값(ms 스탬프) — 보낸 쪽이 미래 시각을 적었는지 자를 때.
    int SenderNowStamp(int actor);
}

public sealed class SkewCorrectedClock : ISenderClock
{
    public const float WindowSeconds = 10f;
    private const int MaxSamples = 256;

    public static readonly SkewCorrectedClock Shared = new SkewCorrectedClock();

    private readonly Dictionary<int, Queue<(double receivedAt, double offset)>> samples = new Dictionary<int, Queue<(double, double)>>();

    // 위치 패킷 하나: 받은 시각(이 PC 시계)·보낸 시각(보낸 쪽 시계).
    public void Sample(int actor, double receivedAt, double sentAt)
    {
        if (actor <= 0) return;
        if (!samples.TryGetValue(actor, out var q)) samples[actor] = q = new Queue<(double, double)>();
        q.Enqueue((receivedAt, receivedAt - sentAt));
        while (q.Count > MaxSamples || (q.Count > 0 && receivedAt - q.Peek().receivedAt > WindowSeconds)) q.Dequeue();
    }

    // 최근 10초 (받은 시각 − 보낸 시각)의 최솟값(초).
    public bool TryMinOffset(int actor, out float min)
    {
        min = 0f;
        if (!samples.TryGetValue(actor, out var q) || q.Count == 0) return false;
        double m = double.MaxValue;
        foreach ((double _, double offset) in q) if (offset < m) m = offset;
        min = (float)m;
        return true;
    }

    public void Forget(int actor) => samples.Remove(actor);
    public void Clear() => samples.Clear();

    public float ClaimAge(int actor, int seenStamp) => Corrected(NetAuthority.AgeOf(seenStamp), TryMinOffset(actor, out float m) ? m : 0f);

    public int SenderNowStamp(int actor) =>
        unchecked(NetAuthority.Stamp - (TryMinOffset(actor, out float m) ? (int)System.Math.Round(m * 1000.0) : 0));

    // 순수 계산(시험): 방장 시계로 잰 나이 − 그 사람의 최소 지연(전송 + 시계 차이).
    public static float Corrected(float rawAge, float minOffset) => rawAge - minOffset;
}
