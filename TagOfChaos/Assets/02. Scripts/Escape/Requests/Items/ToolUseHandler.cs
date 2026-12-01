using UnityEngine;
using TagOfChaos.Networking;

// 클릭 도구 쓰기(EscapeOp.ToolUse). 예전 EscapeAuthority.ToolUse와 같다. 주인: escape-items
// 도우미(마차·대포 소환 검사, 녹음기 붙이기, ValidTargets·DecoyReachable)는 2단계에서 도구별 동작(Escape/Tools/)과 ToolTargets로 옮겼다.
// 도구 쿨타임 표는 던지기·개발 도구와 함께 쓰므로 방장 쪽(Host.ToolCoolingDown·StartToolCooldown)에 있다.
// 도구 종류별 갈래(switch)는 2단계(AgentPlan.md 4.2)에서 IToolBehavior.TryUse로 바꿨다.
public sealed class ToolUseHandler : EscapeRequestHandler
{
    public ToolUseHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.ToolUse;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        IEscapeStateView state = Host.View;
        int item = state.HeldItemAt(actor, request.A);
        if (item < 0) return false;
        EscapeState.Item it = state.Items[item];
        ItemSO def = Host.Catalog.Find(it.Id);
        if (def == null || !def.IsTool || it.Charges <= 0 || !def.Tool.UsedByClick) return false;
        if (def.Tool.Projectile != null) return false; // 던지는 도구는 EscapeOp.Throw로만(자동 조준 요청은 받지 않는다, §70.3)
        if (Host.ToolCoolingDown(actor)) return false;

        // 종류별 판정(스케이트 = 나, 마차·대포 소환, 녹음기, 그 밖 = 닿는 대상)은 도구별 TryUse(Escape/Tools/)
        if (!def.Tool.Behavior.TryUse(Host, request, def.Tool, out int[] targets)) return false;

        Host.StartToolCooldown(actor, def.Tool.CooldownSeconds);
        it.Charges--;
        if (it.Charges <= 0) it.Loc = ItemLocation.Gone;
        Writer.SetItem(item, it);

        double hitAt = Net.Clock.Time; // 던지는 도구(물풍선·섬광탄)는 위에서 막았다 — 투사체가 닿을 때 따로 알린다(§70.3)
        Host.ApplyDecoyHits(actor, def.Tool, targets); // AI도 맞는다(§76 A3) — 스턴건
        bool knock = false; // §91 권투 글러브 완전 삭제
        var payload = new object[] { it.Id, actor, targets, request.Pos, request.B, hitAt, knock };
        NetEvents.ToAll(NetEventCodes.ToolHit, payload); // §115 S1
        return true;
    }
}
