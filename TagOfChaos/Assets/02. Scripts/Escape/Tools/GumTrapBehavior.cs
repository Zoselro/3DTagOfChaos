// 껌 수류탄(§90 G6): 물풍선처럼 던져 맞히면 술래가 느려지고, 빗나가면 바닥 웅덩이. 느려짐·웅덩이는 상태(Slows·Puddles)로 GumTrapPresenter가 그린다.
public sealed class GumTrapBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.GumTrap;
    public override bool IsThrown => true;
    public override bool UsesAimView => true;

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.ThrowHeld(slot, item);

    public override int[] JudgeLanding(IProjectileLanding landing)
    {
        int[] targets = landing.GumTargets();
        landing.GumLanded(targets);   // 맞은 술래 느려짐 또는 웅덩이
        return targets;
    }

    // 터지는 모습·소리만
    public override void PlayHit(in ToolHit hit)
    {
        GumTrapPresenter.Splat(hit.Point, hit.Targets.Length > 0);
        GameAudio.PlayAt(SoundId.GumBurst, hit.Point);
    }
}
