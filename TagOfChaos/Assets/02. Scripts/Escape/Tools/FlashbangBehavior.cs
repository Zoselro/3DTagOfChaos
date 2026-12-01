using TagOfChaos.Networking;

// 섬광탄(§68 GP2): 던져 터진 둘레 모두(술래 포함) 기절, 맞은 사람 본인 화면은 하얗게.
public sealed class FlashbangBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.Flashbang;
    public override bool IsThrown => true;
    public override bool HitsArea => true;
    public override bool CanHitMonster => true;
    public override bool CanHitDecoy => true;
    public override bool UsesAimView => true;

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.ThrowHeld(slot, item);

    protected override void PlayImpact(in ToolHit hit)
    {
        FlashbangFx.Burst(hit.Point, hit.Item.Tool.HitRadius);
        GameAudio.PlayAt(SoundId.FlashBang, hit.Point); // '펑' — 모두(3D). '삐~'는 맞은 사람 본인만(FlashbangFx.Blind)
    }

    // 맞은 사람 본인 화면이 5초 하얗게(기절은 seconds 그대로, §69 B6)
    protected override void OnCharacterHit(NetEntity view)
    {
        if (view.IsMine) FlashbangFx.Blind(FlashbangFx.BlindSeconds);
    }
}
