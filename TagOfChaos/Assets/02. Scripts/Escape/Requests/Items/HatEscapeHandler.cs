using UnityEngine;
using TagOfChaos.Networking;

// 모자로 맵 밖에 나갔다(EscapeOp.HatEscape). 예전 EscapeAuthority.HatEscape와 같다. 주인: escape-items
// 떠오르는 시간이 지났고, 방장 화면에서도 그 사람이 맵 경계 밖에 있어야 한다.
public sealed class HatEscapeHandler : EscapeRequestHandler
{
    public HatEscapeHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.HatEscape;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        IEscapeStateView state = Host.View;
        int f = state.FlightIndex(actor);
        if (f < 0) return false;
        if (Net.Clock.Time - state.Flights[f].StartAt < EscapeAuthority.HatRiseSeconds - 1f) return false;
        if (Host.TryLastPosition(actor, out Vector3 at) && !Host.World.IsOutsideMap(at, HatFlight.EscapeMargin * 0.5f)) return false;
        Writer.RemoveFlightAt(f);
        Writer.AddEscaped(actor);
        // 들고 있던 것은 맵 밖(40 m 위)이 아니라 이륙한 자리에 둔다(§26 A). 예전 DropAll(trusted: true) = DropSites.Fixed
        Vector3 dropAt = Host.TryTakeoff(actor, out Vector3 takeoff) ? takeoff : Host.World.FallbackDropPoint(Host.NextRandom());
        Host.Dropper.DropAll(actor, DropSites.Fixed(dropAt));
        Host.ForgetTakeoff(actor);
        Host.StartWitchTimerIfOthersLeft(at);
        return true;
    }
}
