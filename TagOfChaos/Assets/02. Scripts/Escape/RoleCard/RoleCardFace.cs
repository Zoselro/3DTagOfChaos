using UnityEngine;

// Request1127 10부: 카드 앞면 종류(상속·다형성). 표시 담당(RoleCardPresenter)은 종류를 모르고 이것만 부른다.
// 역할이 늘면 클래스 하나와 For에 한 줄만 더한다.
public abstract class RoleCardFace
{
    public abstract RoleCardKind Kind { get; }
    public abstract SoundId RevealSound { get; }
    protected abstract Sprite PickSprite(RoleCardStyleSO style);
    protected abstract Color PickSparkle(RoleCardStyleSO style);

    // 앞면이 보인 뒤: 왼쪽 위로 작아지며 날아가 작은 카드로 남음(true) / 그 자리에서 작아지며 사라짐(false)
    // public virtual bool FlyToBadge => false;
    public virtual bool FlyToBadge => true; // Request1127 15부: 스파이·도망자 모두 왼쪽 위에 작은 카드로 남는다

    public Sprite Sprite(RoleCardStyleSO style) => style != null ? PickSprite(style) : null;
    public Color SparkleColor(RoleCardStyleSO style) => style != null ? PickSparkle(style) : Color.white;

    private static readonly RoleCardFace SpyFace = new SpyCardFace();
    private static readonly RoleCardFace RunnerFace = new RunnerCardFace();

    public static RoleCardFace For(RoleCardKind kind)
    {
        switch (kind)
        {
            case RoleCardKind.Spy: return SpyFace;
            case RoleCardKind.Runner: return RunnerFace;
            default: return null;
        }
    }
}

public sealed class SpyCardFace : RoleCardFace
{
    public override RoleCardKind Kind => RoleCardKind.Spy;
    public override SoundId RevealSound => SoundId.UiRoleCardSpy;
    protected override Sprite PickSprite(RoleCardStyleSO style) => style.SpySprite;
    protected override Color PickSparkle(RoleCardStyleSO style) => style.spySparkle;
}

public sealed class RunnerCardFace : RoleCardFace
{
    public override RoleCardKind Kind => RoleCardKind.Runner;
    public override SoundId RevealSound => SoundId.UiRoleCardRunner;
    protected override Sprite PickSprite(RoleCardStyleSO style) => style.RunnerSprite;
    protected override Color PickSparkle(RoleCardStyleSO style) => style.runnerSparkle;
}
