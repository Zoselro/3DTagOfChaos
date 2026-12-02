using System.Collections.Generic;
using UnityEngine;
using TagOfChaos.Networking;

// 콜라 대포(§68.9): 쓴 사람 앞에 설치 → 뒤 계단에서 E로 들어가 보는 방향으로 날아간다. 설치·탑승·발사는 상태(Cannons)로 그린다.
public sealed class ColaCannonBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.ColaCannon;
    public override SoundId UseSound => SoundId.PortalOpen;

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.SummonCannon(slot);

    // 쓴 사람 앞 자리(Pos)에, 방장이 고른 가장 먼 착지 방향으로(없으면 Yaw(B)). 발사는 E로 탄 뒤(CannonBoard)
    public override bool TryUse(IEscapeHost host, in EscapeRequest request, ToolSO tool, out int[] targets)
    {
        targets = null;
        int actor = request.Sender;
        if (!CanSummon(host, actor, request.Pos)) return false;
        EscapeStateWriter writer = host.Writer;
        // Request1202 P1 #16: 방장이 소환 자리에서 가장 먼 착지 방향을 골라 Yaw·AimYaw·Dest를 채운다(못 찾으면 요청 방향 그대로)
        writer.AddCannon(host.AimCannon(new EscapeState.Cannon { Id = writer.TakeId(), Owner = actor, Pos = request.Pos, Yaw = request.B, SummonedAt = Net.Clock.Time }));
        targets = new int[0];
        return true;
    }

    public override void PlayHit(in ToolHit hit) { } // ColaCannonPresenter가 상태로 그린다

    private static bool CanSummon(IEscapeHost host, int actor, Vector3 pos)
    {
        if (!host.IsActiveEscaper(actor) || RoomState.IsMonster(actor)) return false;
        EscapeRecipeSO recipe = host.Recipe;
        if (recipe != null && recipe.Excludes(ToolKind.ColaCannon)) return false;   // §89.25 Heaven Of Bakery: 섬 사이 하늘 대포가 대신한다
        IReadOnlyList<EscapeState.Cannon> cannons = host.View.Cannons;
        for (int i = 0; i < cannons.Count; i++) if (cannons[i].Owner == actor && !cannons[i].IsSky) return false;   // §89.24 하늘 대포 탑승은 세지 않는다
        return host.IsNear(actor, pos, ColaCannonRules.SummonReach) && host.World.IsValidTeleport(pos);
    }
}
