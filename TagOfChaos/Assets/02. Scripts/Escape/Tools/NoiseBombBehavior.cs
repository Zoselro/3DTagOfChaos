// 괴물 사이렌 함정(옛 소음폭탄 — §68 GP5): 괴물 스킬, 아이템으로 줍지 않는다.
public sealed class NoiseBombBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.NoiseBomb;
    public override bool UsedByClick => false;
    public override SoundId UseSound => SoundId.UiToastAlert;

    protected override void PlayImpact(in ToolHit hit) => GameAudio.PlayAt(SoundId.StunHit, hit.Point);
}
