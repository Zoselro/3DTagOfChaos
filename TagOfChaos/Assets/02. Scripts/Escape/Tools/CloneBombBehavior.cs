// 분신술 폭탄(Request1202 P1 #15): 던지지 않고 그 자리에서 쓴다(스케이트처럼 나에게). 방장이 쓴 사람 자리에 분신 AI 3마리(Decoy.Clone)를 깔고
// (IEscapeHost.SpawnClones), 흩어지는 경로는 AI 두뇌(DecoyBrain)가 정한다. 모든 화면은 쓴 자리에 "펑" 소리와 연기(수색 폭탄 연기 재사용).
public sealed class CloneBombBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.CloneBomb;

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.UseOnSelf(slot);

    // 쓴 사람 자리(Pos)에 분신 3마리. 맞히는 대상은 없다(빈 목록 — 모두에게 ToolHit로 "펑"만 알린다).
    public override bool TryUse(IEscapeHost host, in EscapeRequest request, ToolSO tool, out int[] targets)
    {
        targets = null;
        if (!host.SpawnClones(request.Sender, request.Pos)) return false;
        targets = new int[0];
        return true;
    }

    protected override void PlayImpact(in ToolHit hit)
    {
        SearchBombFx.Burst(hit.Point, hit.Item.Tool.HitRadius);   // 연기(+ 순간이동 소리)
        GameAudio.PlayAt(SoundId.FlashBang, hit.Point);           // "펑" — 모두(3D)
    }
}
