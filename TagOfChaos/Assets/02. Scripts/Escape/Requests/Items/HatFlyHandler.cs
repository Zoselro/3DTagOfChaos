using UnityEngine;
using TagOfChaos.Networking;

// 헬리콥터 모자 쓰기(EscapeOp.HatFly). 예전 EscapeAuthority.HatFly와 같다. 주인: escape-items
// 이동이 의심스러워도 받는다(NeedsTrustedPosition = false — 예전 표 그대로).
public sealed class HatFlyHandler : EscapeRequestHandler
{
    public HatFlyHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.HatFly;
    public override bool NeedsTrustedPosition => false;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        IEscapeStateView state = Host.View;
        if (state.FlightIndex(actor) >= 0) return false;
        int item = state.HeldItemAt(actor, request.A);
        ItemSO def = item >= 0 ? Host.Catalog.Find(state.Items[item].Id) : null;
        if (def == null || !def.IsTool || def.Tool.Kind != ToolKind.HeliHat) return false;
        if (!HatFlyRules.Allow(actor, out string why)) { Debug.Log($"[EscapeAuthority] HatFly rejected for actor {actor}: {why}."); return false; } // §110 H
        Host.UseUpTool(item);
        if (Host.TryLastPosition(actor, out Vector3 takeoff)) Host.RememberTakeoff(actor, takeoff);
        Writer.AddFlight(new EscapeState.Flight { Actor = actor, StartAt = Net.Clock.Time });
        Host.Dropper.DropAll(actor, DropSites.Takeoff);   // §101.1 모자를 쓰면 들고 있던 것(재료·도구)을 모두 이륙 자리에
        return true;
    }
}
