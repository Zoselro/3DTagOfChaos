using TagOfChaos.Networking;

// 술래 수색 폭탄(§68 GP5): 둘레의 진짜 사람만 기침(AI는 기침하지 않음). 괴물 스킬 — 쿨타임은 NoiseBombPresenter가 맡는다.
public sealed class SearchBombBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.SearchBomb;
    public override bool UsedByClick => false;
    public override bool HitsThrower => true;
    public override bool SearchesPeople => true;
    public override bool RefundsToolCooldown => false;

    public override void PlayHit(in ToolHit hit)
    {
        SearchBombFx.Burst(hit.Point, hit.Item.Tool.HitRadius);
        for (int i = 0; i < hit.Targets.Length; i++)
        {
            NetEntity v = NetEntity.Find(hit.Targets[i]);
            if (v != null) SearchBombFx.Cough(v.transform, 0.3f + i * 0.15f); // 기침(진짜 사람만 — 방장이 골랐다)
        }
    }
}
