using TagOfChaos.Networking;

// 인라인스케이트(§25.5 I): 나에게 쓰는 아이템 — 잠시 이동속도 증가. 빠르기는 방장 이동 검사도 알아야 하므로 모든 화면이 적용한다.
public sealed class SkatesBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.Skates;
    public override SoundId UseSound => SoundId.CookieDodge;   // 임시음(Request1009Plan.md §25.6 소리)

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.UseOnSelf(slot);

    public override bool TryUse(IEscapeHost host, in EscapeRequest request, ToolSO tool, out int[] targets)
    {
        targets = ItemRequestRules.SelfView(request.Sender);
        return true;
    }

    public override void PlayHit(in ToolHit hit)
    {
        ToolSO tool = hit.Item.Tool;
        foreach (int viewId in hit.Targets)
        {
            NetEntity view = NetEntity.Find(viewId);
            if (view != null && view.TryGetComponent(out HideOrSeekPlayer cookie)) cookie.ApplySpeedBoost(tool.SpeedMultiplier, tool.EffectSeconds);
        }
    }
}
