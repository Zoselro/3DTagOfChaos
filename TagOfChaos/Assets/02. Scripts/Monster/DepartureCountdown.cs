using UnityEngine;

// 술래 이탈 뒤 대기실 복귀까지 남은 초(Request1127 6부 G10). 방장이 쓴 이탈 시각(MonsterDepartedAt)과 감싸는 층 시계(Net.Clock)로
// 모든 화면이 같은 숫자를 본다 — Photon(서버 시각)·Steam(방장 시계) 어느 쪽이든 같다. 순수 값이라 EditMode로 시험한다.
public readonly struct DepartureCountdown
{
    private readonly double endsAt;

    public DepartureCountdown(double departedAt, float delay)
    {
        endsAt = departedAt + delay;
    }

    // 화면 숫자: 5 → 4 → 3 → 2 → 1 (1 아래로는 내려가지 않는다 — 그 전에 씬이 바뀐다)
    public int SecondsLeft(double now) => Mathf.Clamp(Mathf.CeilToInt((float)(endsAt - now)), 1, 99);
}
