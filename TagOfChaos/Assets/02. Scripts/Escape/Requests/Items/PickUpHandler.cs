using System.Collections.Generic;
using UnityEngine;

// 바닥 아이템 줍기(EscapeOp.PickUp). 예전 EscapeAuthority.PickUp과 같다. 주인: escape-items
public sealed class PickUpHandler : EscapeRequestHandler
{
    public PickUpHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.PickUp;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        int item = request.A;
        IEscapeStateView state = Host.View;
        if (item < 0 || item >= state.Items.Count) return false;
        EscapeState.Item it = state.Items[item];
        if (it.Loc != ItemLocation.Ground || !Host.IsNear(actor, it.Pos, EscapeAuthority.PickUpReach) || state.FlightIndex(actor) >= 0) return false;
        int stackChest = Host.ChestUnder(it.Pos);
        if (stackChest >= 0)
        {
            List<int> stack = Host.ItemsOnChest(stackChest);
            if (stack.Count > 0 && stack[0] != item) { item = stack[0]; it = state.Items[item]; }   // 쌓임은 맨 아래부터 줍는다
        }
        Host.Give(actor, item, it.Pos);
        if (stackChest >= 0) Host.LayoutChest(stackChest);   // §110 R 아래 것을 주우면 위가 한 칸씩 내려온다
        return true;
    }
}
