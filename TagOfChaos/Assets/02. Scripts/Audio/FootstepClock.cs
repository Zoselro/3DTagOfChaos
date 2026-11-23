using UnityEngine;

// 동작 진행도가 발이 닿는 박자(FootGait)를 지나면 알린다(Plan.md/FootstepPlan.md). 뼈를 읽지 않는다 —
// 화면 밖 쿠키(Animator CullUpdateTransforms)도 상태 기계는 돌아서 발소리가 끊기지 않는다.
// - Animator 캐릭터(쿠키·AI 미끼·술래): Tick(animator) — 그 상태(또는 넘어가는 중인 다음 상태)의 normalizedTime.
// - 거대 괴물(PlayableGraph): Advance(걷기 동작 시간 / 클립 길이).
public sealed class FootstepClock
{
    private readonly FootGait gait;
    private readonly int stateHash;
    private float last = -1f; // 지난 진행도(-1 = 아직 없음 — 다음 값부터 센다)

    public FootstepClock(FootGait gait)
    {
        this.gait = gait;
        stateHash = string.IsNullOrEmpty(gait.StateName) ? 0 : Animator.StringToHash(gait.StateName);
    }

    public void Reset() => last = -1f;

    // 이번 프레임에 땅에 닿은 발 수. 그 상태가 아니면 0이고, 다시 들어오면 그때부터 센다(들어온 순간 한꺼번에 울리지 않게).
    public int Tick(Animator animator, System.Action<int> onStep = null)
    {
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) { Reset(); return 0; }
        AnimatorStateInfo s = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
        if (s.shortNameHash != stateHash) { Reset(); return 0; }
        return Advance(s.normalizedTime, onStep);
    }

    // progress = 동작 바퀴 수(반복하면 1, 2, … 로 커진다). 지난 발 하나마다 onStep(발 번호)을 부른다(null이면 세기만).
    public int Advance(float progress, System.Action<int> onStep = null)
    {
        if (last < 0f || progress < last) { last = progress; return 0; }
        float from = last * gait.StepsPerLoop, to = progress * gait.StepsPerLoop;
        last = progress;
        int total = 0;
        for (int i = 0; i < gait.Phases.Length; i++)
        {
            int n = Crossings(from, to, gait.Phases[i]);
            total += n;
            if (onStep != null && n > 0) onStep(i); // 한 프레임에 같은 발이 여러 번 지나면(멈칫한 프레임) 한 번만 낸다
        }
        return total;
    }

    // (from, to] 사이에서 k + phase(정수 k)를 지난 횟수.
    public static int Crossings(float from, float to, float phase) =>
        to <= from ? 0 : Mathf.FloorToInt(to - phase) - Mathf.FloorToInt(from - phase);
}
