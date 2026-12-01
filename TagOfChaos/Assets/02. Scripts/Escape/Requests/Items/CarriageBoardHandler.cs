using UnityEngine;
using TagOfChaos.Networking;

// 호박 마차 타기(EscapeOp.CarriageBoard, §68.7). 예전 EscapeAuthority.CarriageBoard와 같다. 주인: escape-items
// 주인이 문 앞에서 E: 문이 열리고 들어가 닫힌 뒤 도착 지점(방장이 정함 — 맵 안 무작위·걸어 갈 수 있는 곳)으로 간다.
public sealed class CarriageBoardHandler : EscapeRequestHandler
{
    public CarriageBoardHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.CarriageBoard;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        int id = request.A;
        IEscapeStateView state = Host.View;
        int i = state.CarriageIndex(id);
        if (i < 0) return false;
        EscapeState.Carriage c = state.Carriages[i];
        double now = Net.Clock.Time;
        if (c.Owner != actor || c.Boarded) return false;
        if (PumpkinCarriageRules.StageAt(c.SummonedAt, 0, now) != PumpkinCarriageRules.Stage.Waiting) return false;
        if (!Host.IsNear(actor, PumpkinCarriageRules.DoorPoint(c.Pos, c.Yaw), PumpkinCarriageRules.BoardReach + 1f)) return false;
        // 같은 층으로(§78 P3): 진저브레드 지하에서 부르면 지하의 무작위 자리, 그 밖은 본섬 + 하늘 섬 중 하나(§93-5)
        IEscapeWorld world = Host.World;
        bool lower = world.IsLowerLevel(c.Pos);
        var pick = new System.Random(Host.NextRandom());
        bool found = lower ? world.TryRandomPointOnLevel(pick, c.Pos, out Vector3 dest) : world.TryRandomPointAnyFloor(pick, out dest);
        if (!found)
        {
            Debug.LogWarning($"[EscapeAuthority] Pumpkin carriage {id}: no destination on the {(lower ? "lower" : "main")} level.");
            return false;
        }
        c.BoardAt = now;
        c.Dest = dest;
        Writer.SetCarriage(i, c);
        Host.ExemptMoveUntil(actor, Time.realtimeSinceStartup + PumpkinCarriageRules.TeleportAt + 3f); // 들어감·순간이동은 이동 검사에서 뺀다
        Debug.Log($"[EscapeAuthority] Actor {actor} boarded pumpkin carriage {id} -> {dest}.");
        return true;
    }
}
