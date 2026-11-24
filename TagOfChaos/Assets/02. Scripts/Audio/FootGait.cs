// 걷기·달리기 동작에서 발이 땅에 닿는 박자(Plan.md/FootstepPlan.md). 값은 동작 클립을 샘플해서 잰 것이다 —
// 클립을 바꾸면 FootstepTests가 실패한다 → 메뉴 Tools/TagOfChaos/Audio/Measure Foot Contacts로 다시 재서 FootGaits를 고친다.
// 동작 한 바퀴(진행도 0~1)에 발마다 StepsPerLoop번 닿는다. 발 i가 닿는 진행도 = (k + Phases[i]) / StepsPerLoop (k = 0, 1, …).
public sealed class FootGait
{
    public readonly string StateName;  // Animator 상태 이름(거대 괴물은 PlayableGraph라 없음)
    public readonly int StepsPerLoop;
    public readonly string[] Feet;     // 발 뼈 이름(측정·발 위치)
    public readonly float[] Phases;    // 발마다 한 걸음 안의 박자(0~1)

    public FootGait(string stateName, int stepsPerLoop, string[] feet, float[] phases)
    {
        StateName = stateName;
        StepsPerLoop = stepsPerLoop;
        Feet = feet;
        Phases = phases;
    }
}

public static class FootGaits
{
    // 쿠키 달리기: PlayerAnimator "Run" → Cookie_Run(0.533초). 왼발·오른발 약 0.27초 간격.
    public static readonly FootGait CookieRun = new FootGait("Run", 1,
        new[] { "mixamorig:LeftFoot", "mixamorig:RightFoot" }, new[] { 0.146f, 0.658f });

    // 술래 걷기: MonsterAnimator "Walk" → Monster_Walk(1.6초). 오른발·왼발 0.8초 간격.
    public static readonly FootGait MonsterWalk = new FootGait("Walk", 1,
        new[] { "Foot_L", "Foot_R" }, new[] { 0.963f, 0.463f });

    // 거대 괴물 걷기: MixedMonster의 Monster_Walk(5.97초) 한 바퀴에 발마다 12걸음, FR → BR → FL → BL 고르게(0.25 간격).
    // 앞 두 발(0·1번)만 화면을 흔든다(GiantPresenter).
    // 마녀 걷기: WitchAnimator "Walk" → WITCH_Scarecrow Walk(2.4초). 왼발·오른발(§99.12).
    public static readonly FootGait WitchWalk = new FootGait("Walk", 1,
        new[] { "Foot.L", "Foot.R" }, new[] { 0.385f, 0.885f });

    public static readonly FootGait GiantWalk = new FootGait(null, 12,
        new[] { "Foot_FL", "Foot_FR", "Foot_BL", "Foot_BR" }, new[] { 0.761f, 0.269f, 0.007f, 0.521f });
}
