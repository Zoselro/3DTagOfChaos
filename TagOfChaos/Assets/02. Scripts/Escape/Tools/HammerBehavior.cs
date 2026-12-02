using UnityEngine;

// 뿅망치(§45.5, §75 A4): 내려찍는 동안 망치 머리가 지나간 길에 처음 닿은 한 명.
public sealed class HammerBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.Hammer;
    public override bool HitsOneTarget => true;
    public override SoundId UseSound => SoundId.HammerSwing;

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.SwingHammer(slot, item.Tool);

    public override void PlayUsePose(PlayerActionPose pose) => pose.Play(PlayerActionPose.OneShot.Swing);

    protected override void PlayImpact(in ToolHit hit)
    {
        if (hit.Targets.Length > 0) GameAudio.PlayAt(SoundId.HammerBonk, hit.Point); // 누군가 맞았을 때만(S5)
    }
}
