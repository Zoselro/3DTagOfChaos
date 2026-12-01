using UnityEngine;

// 패러글라이더 접기·내려섬(EscapeOp.GlideClose, §90 P5). 예전 EscapeAuthority.GlideClose와 같다. 주인: escape-items
public sealed class GlideCloseHandler : EscapeRequestHandler
{
    public GlideCloseHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.GlideClose;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        IEscapeStateView state = Host.View;
        int g = state.GlideIndex(actor);
        if (g < 0) return false;
        Writer.RemoveGlideAt(g);
        if (Host.TryLastPosition(actor, out Vector3 at)) Host.ResetFallSample(actor, at.y);   // 내려선 높이부터 다시 잰다
        return true;
    }
}
