using UnityEngine;

// Request1127 10부: 역할 카드 연출 시간표(캡슐화 — 바깥은 Sample(t)로 자세만 받는다). 할당 없는 struct.
// Enter(뒷면 나타남) → Hold(뒷면 그대로 2초) → Flip(가로 배율 1→0→1, 0에서 앞면) → Reveal(앞면 + 반짝임) → Exit → Docked(15부: 왼쪽 위에 작은 카드로 머묾)
// public enum RoleCardStage : byte { Enter, Hold, Flip, Reveal, Exit, Done }
public enum RoleCardStage : byte { Enter, Hold, Flip, Reveal, Exit, Done, Docked } // Done = 카드 없이 끝남(그림 없음·술래)

public readonly struct RoleCardPose
{
    public readonly RoleCardStage Stage;
    public readonly float Scale;     // 고른 배율
    public readonly float Width;     // 뒤집기용 가로 배율(0~1)
    public readonly float Alpha;
    public readonly bool ShowFront;
    public readonly float ExitT;     // Exit 동안 0~1(배지로 날아감 / 사라짐)

    public RoleCardPose(RoleCardStage stage, float scale, float width, float alpha, bool showFront, float exitT)
    {
        Stage = stage;
        Scale = scale;
        Width = width;
        Alpha = alpha;
        ShowFront = showFront;
        ExitT = exitT;
    }
}

public readonly struct RoleCardTimeline
{
    private const float EnterFrom = 0.6f;
    private const float RevealBump = 0.06f;

    private readonly float enter, hold, flip, reveal, exit;

    public RoleCardTimeline(float enter, float hold, float flip, float reveal, float exit)
    {
        this.enter = Mathf.Max(0.01f, enter);
        this.hold = Mathf.Max(0f, hold);
        this.flip = Mathf.Max(0.02f, flip);
        this.reveal = Mathf.Max(0.01f, reveal);
        this.exit = Mathf.Max(0.01f, exit);
    }

    public float FlipStart => enter + hold;
    public float SwapTime => FlipStart + flip * 0.5f;   // 여기서 앞면으로 바뀐다
    public float RevealStart => FlipStart + flip;
    public float ExitStart => RevealStart + reveal;
    public float Total => ExitStart + exit;

    public RoleCardPose Sample(float t)
    {
        if (t < enter)
        {
            float k = Ease(t / enter);
            return new RoleCardPose(RoleCardStage.Enter, Mathf.Lerp(EnterFrom, 1f, k), 1f, k, false, 0f);
        }
        if (t < FlipStart) return new RoleCardPose(RoleCardStage.Hold, 1f, 1f, 1f, false, 0f);
        if (t < RevealStart)
        {
            float k = (t - FlipStart) / flip;
            return new RoleCardPose(RoleCardStage.Flip, 1f, Mathf.Abs(Mathf.Cos(k * Mathf.PI)), 1f, t >= SwapTime, 0f);
        }
        if (t < ExitStart)
        {
            float k = (t - RevealStart) / reveal;
            float bump = 1f + RevealBump * Mathf.Sin(Mathf.Clamp01(k * 3f) * Mathf.PI); // 펼쳐진 직후 살짝 커졌다 돌아옴
            return new RoleCardPose(RoleCardStage.Reveal, bump, 1f, 1f, true, 0f);
        }
        if (t < Total)
        {
            float k = Ease((t - ExitStart) / exit);
            return new RoleCardPose(RoleCardStage.Exit, 1f, 1f, 1f - k, true, k);
        }
        // return new RoleCardPose(RoleCardStage.Done, 0f, 1f, 0f, true, 1f);
        return new RoleCardPose(RoleCardStage.Docked, 1f, 1f, 1f, true, 1f); // Request1127 15부: 날아간 자리에 그대로 남는다
    }

    private static float Ease(float x)
    {
        x = Mathf.Clamp01(x);
        return 1f - (1f - x) * (1f - x);
    }
}
