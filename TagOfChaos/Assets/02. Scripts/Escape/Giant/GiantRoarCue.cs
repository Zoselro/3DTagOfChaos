// Request1127 14부 Q6·Q7: 거대 괴물 포효를 등장마다 한 번만 울린다(캡슐화 — 언제 울릴지는 이 클래스만 안다).
// 시각은 공통 시계(Net.Clock)와 방 속성으로 모든 화면이 같게 계산한다 — 네트워크 메시지가 없다.
// 포효가 시작된 뒤 LateWindow보다 늦게 화면이 켜진 사람(늦게 들어온 사람)은 소리를 중간부터 틀지 않는다.
public sealed class GiantRoarCue
{
    public const double LateWindow = 0.5;

    private double playedFor = double.NaN;

    // 순수 판단(시험용): 지금 울릴 때인가
    public static bool ShouldPlay(double now, double roarStart, double playedFor) =>
        now >= roarStart && now < roarStart + LateWindow && !playedFor.Equals(roarStart);

    // 울릴 때면 true(같은 등장에서는 다시 true가 되지 않는다)
    public bool Tick(double now, double roarStart)
    {
        if (!ShouldPlay(now, roarStart, playedFor)) return false;
        playedFor = roarStart;
        return true;
    }
}
