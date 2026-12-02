using UnityEngine;

// Request1202 P1 #8: 술래 잡기 한 번의 시간(선딜레이 → GrabKill 클립 → 후딜레이)을 재는 시계(본인 화면).
// 좌클릭 잡기는 선딜레이가 끝나는 순간(Struck)에 그때도 대상이 범위 안이면 잡기를 요청하고, 아니면 헛손질로 동작만 끝까지 이어 간다.
// 돌진 접촉 잡기·AI 잡힘 따라가기처럼 이미 맞은 잡기는 선딜레이 없이 클립부터 시작한다(BeginAtStrike).
public sealed class GrabActionClock
{
    [System.Flags]
    public enum Step : byte { None = 0, Struck = 1, Ended = 2 }

    private float remaining;

    public bool IsActive => remaining > 0f;
    public bool IsWindingUp => remaining > GrabTiming.AfterStrikeSeconds;
    public float Remaining => remaining;

    public void BeginWithWindup() => remaining = GrabTiming.TotalSeconds;
    public void BeginAtStrike() => remaining = GrabTiming.AfterStrikeSeconds;
    public void Stop() => remaining = 0f;

    // 한 프레임 진행. 선딜레이가 이번에 끝났으면 Struck, 동작 전체가 끝났으면 Ended(긴 프레임이면 둘 다).
    public Step Tick(float deltaTime)
    {
        if (remaining <= 0f) return Step.None;
        bool wasWindingUp = IsWindingUp;
        remaining -= Mathf.Max(0f, deltaTime);
        Step step = wasWindingUp && !IsWindingUp ? Step.Struck : Step.None;
        if (remaining <= 0f)
        {
            remaining = 0f;
            step |= Step.Ended;
        }
        return step;
    }

    // 선딜레이가 끝난 순간 잡기를 요청할지: 대상이 아직 잡을 수 있고, 봉인되지 않았고, 몸 앞면에서 잡기 거리·높이 안.
    public static bool ShouldStrike(bool targetCatchable, bool sealedNow, Vector3 monsterFeet, Vector3 targetFeet, float reachFromCenter, float maxHeight) =>
        targetCatchable && !sealedNow && MonsterGrabKillTrigger.InReach(monsterFeet, targetFeet, reachFromCenter, maxHeight);
}
