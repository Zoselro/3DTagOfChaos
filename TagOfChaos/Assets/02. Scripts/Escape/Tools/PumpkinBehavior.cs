using System.Collections.Generic;
using UnityEngine;
using TagOfChaos.Networking;

// 호박 마차(§68.7): 쓴 사람 앞에 소환 → E로 타면 맵 안 무작위 지점으로. 소환·탑승·순간이동은 상태(Carriages)로 모든 화면이 그린다.
public sealed class PumpkinBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.Pumpkin;
    public override SoundId UseSound => SoundId.PortalOpen;

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.SummonCarriage(slot);

    // 쓴 사람 앞 자리(Pos)에 Yaw(B) 방향으로. 순간이동은 E로 탄 뒤(CarriageBoard)
    public override bool TryUse(IEscapeHost host, in EscapeRequest request, ToolSO tool, out int[] targets)
    {
        targets = null;
        int actor = request.Sender;
        if (!CanSummon(host, actor, request.Pos)) return false;
        EscapeStateWriter writer = host.Writer;
        writer.AddCarriage(new EscapeState.Carriage { Id = writer.TakeId(), Owner = actor, Pos = request.Pos, Yaw = request.B, SummonedAt = Net.Clock.Time });
        targets = new int[0];
        return true;
    }

    public override void PlayHit(in ToolHit hit) { } // PumpkinCarriagePresenter가 상태로 그린다

    // 소환할 수 있는지: 뛰는 중인 쿠키·스파이, 이미 소환한 마차가 없고, 쓴 사람 가까이, 맵 안·술래방 밖·빈 바닥.
    private static bool CanSummon(IEscapeHost host, int actor, Vector3 pos)
    {
        if (!host.IsActiveEscaper(actor) || RoomState.IsMonster(actor)) return false;
        IReadOnlyList<EscapeState.Carriage> carriages = host.View.Carriages;
        for (int i = 0; i < carriages.Count; i++) if (carriages[i].Owner == actor) return false;
        return host.IsNear(actor, pos, PumpkinCarriageRules.SummonReach) && host.World.IsValidTeleport(pos);
    }
}
