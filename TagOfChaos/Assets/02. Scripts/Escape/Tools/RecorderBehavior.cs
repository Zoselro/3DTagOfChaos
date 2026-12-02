using UnityEngine;
using TagOfChaos.Networking;

// 접착 목소리 녹음기(§69 B3): 조준한 내 AI 하나가 내 목소리를 내며 걷는다. 걷기·목소리는 상태(Decoys)로 모든 화면이 그린다.
public sealed class RecorderBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.Recorder;
    public override bool AimsOwnDecoy => true;
    public override SoundId UseSound => SoundId.UiConfirm;

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.UseRecorder(slot);

    // 좌클릭으로 고른 내 AI(Targets[0] = AI 번호, §69 B3 — 사용자: 내 AI만)
    public override bool TryUse(IEscapeHost host, in EscapeRequest request, ToolSO tool, out int[] targets)
    {
        targets = null;
        if (!Attach(host, request.Sender, request.Targets != null && request.Targets.Length > 0 ? request.Targets[0] : -1)) return false;
        targets = new int[0];
        return true;
    }

    public override void PlayHit(in ToolHit hit) { } // DecoyPresenter가 상태로 그린다

    private static bool Attach(IEscapeHost host, int actor, int decoyId)
    {
        IEscapeStateView state = host.View;
        NetPlayer owner = host.FindPlayer(actor);
        if (owner == null || !RoomState.TryGetPlayerBool(owner, NetKeys.HasVoice, out bool hasVoice) || !hasVoice) return false; // 녹음하지 않은 사람은 쓸 수 없다(§26 Q11)
        int pick = state.DecoyIndex(decoyId);
        if (pick < 0) return false;
        EscapeState.Decoy target = state.Decoys[pick];
        if (target.Owner != actor || target.VoiceAt > 0 || target.Caught) return false; // 내 AI이고, 아직 녹음기가 없고, 안 잡힘
        if (host.TryLastPosition(actor, out Vector3 at) && ItemRequestRules.Flat(host.World.Routes.PoseOf(target, Net.Clock.Time).Position - at) > EscapeAuthority.RecorderReach) return false;
        EscapeState.Decoy d = state.Decoys[pick];
        d.VoiceAt = Net.Clock.Time;
        d.Seed = host.NextRandom();
        host.Writer.SetDecoy(pick, d);
        return true;
    }
}
