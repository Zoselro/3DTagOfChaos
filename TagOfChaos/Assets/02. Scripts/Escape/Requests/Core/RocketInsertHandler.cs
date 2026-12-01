// 스파이가 로켓에 재료·수리키트를 넣는다(EscapeOp.RocketInsert, §25.3.1 R4·§26.3.3). 주인: escape-core.
// 예전 EscapeAuthority.RocketInsert·SpyHoldsAny를 그대로 옮겼다(스파이 검사가 맨 앞이라 RequiresActiveEscaper는 쓰지 않는다).
public sealed class RocketInsertHandler : EscapeRequestHandler
{
    private readonly EscapeAuthority authority;

    public RocketInsertHandler(EscapeAuthority authority, IEscapeHost host) : base(host) { this.authority = authority; }

    public override EscapeOp Op => EscapeOp.RocketInsert;

    protected override bool Validate(in EscapeRequest request)
    {
        int actor = request.Sender;
        return RoomState.IsSpy(actor) && Host.IsActiveEscaper(actor)
            && Host.IsNear(actor, authority.Manager.RocketPosition, EscapeAuthority.InteractReach);
    }

    protected override bool Apply(in EscapeRequest request)
    {
        EscapeState state = Host.State;
        int actor = request.Sender;
        int item = state.HeldItemAt(actor, request.A);
        if (item < 0) return false;
        EscapeState.Item it = state.Items[item];
        EscapeCatalogSO catalog = Host.Catalog;
        if (catalog.RepairKit != null && it.Id == catalog.RepairKit.ItemId)
        {
            // 수리키트: 칸을 50%씩 채우고 없어진다(다시 생기지 않음, §26.3.3)
            if (!EscapeState.ApplyRepairKit(state.RocketSlots, slot => SpyHoldsAny(actor, slot.Accepts))) return false;
            it.Loc = ItemLocation.Gone;
            state.Items[item] = it;
            return true;
        }
        int rocketSlot = authority.FindRocketSlotFor(it.Id);
        if (rocketSlot < 0) return false;

        EscapeState.Slot filled = state.RocketSlots[rocketSlot];
        filled.RocketFilled = true;
        state.RocketSlots[rocketSlot] = filled;

        // 로켓에 넣은 재료는 다른 상자에 다시 생긴다(§25.3.1 R4 — 쿠키 재료가 모자라지 않게). 같은 지연 뒤 알린다.
        bool onGround = authority.RespawnInEmptyChest(item);
        authority.AnnounceRespawn(item, onGround);
        return true;
    }

    private bool SpyHoldsAny(int actor, string[] ids)
    {
        if (ids == null) return false;
        EscapeState state = Host.State;
        for (int s = 0; s < EscapeAuthority.InventorySlots; s++)
        {
            int item = state.HeldItemAt(actor, s);
            if (item >= 0 && System.Array.IndexOf(ids, state.Items[item].Id) >= 0) return true;
        }
        return false;
    }
}
