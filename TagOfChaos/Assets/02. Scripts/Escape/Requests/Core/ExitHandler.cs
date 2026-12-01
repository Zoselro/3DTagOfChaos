using UnityEngine;

// 쿠키가 열린 탈출구로 걸어 나갔다(EscapeOp.Exit, §25.5 F). 스파이는 탈출구로 나갈 수 없다(§25.3.1 R10). 주인: escape-core.
// 예전 EscapeAuthority.Exit를 그대로 옮겼다(스파이·괴물 검사가 맨 앞이라 RequiresActiveEscaper는 쓰지 않는다).
public sealed class ExitHandler : EscapeRequestHandler
{
    private const float ExitReach = 7f;           // 탈출구 트리거까지

    private readonly EscapeAuthority authority;

    public ExitHandler(EscapeAuthority authority, IEscapeHost host) : base(host) { this.authority = authority; }

    public override EscapeOp Op => EscapeOp.Exit;

    protected override bool Validate(in EscapeRequest request)
    {
        int actor = request.Sender, exit = request.A;
        if (RoomState.IsSpy(actor) || RoomState.IsMonster(actor) || !Host.IsActiveEscaper(actor)) return false;
        if (!Host.State.ExitOpen(exit) || exit >= authority.Manager.ExitCount) return false;
        return Host.IsNear(actor, authority.Manager.ExitPosition(exit), ExitReach);
    }

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender, exit = request.A;
        Vector3 at = authority.Manager.ExitPosition(exit);
        authority.ReturnHeldToChests(actor);   // §110 R 탈출하면 든 것은 바로 상자로
        Host.State.Escaped.Add(actor);
        Debug.Log($"[EscapeAuthority] Actor {actor} escaped through exit {exit}.");
        Host.StartWitchTimerIfOthersLeft(at);
        return true;
    }
}
