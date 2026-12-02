using System.Collections.Generic;
using UnityEngine;
using TagOfChaos.Networking;

// 던지기(EscapeOp.Throw, §70.3). 예전 EscapeAuthority.Throw·RejectThrow·ThrowOriginOk와 같다. 주인: escape-items
// 물풍선·섬광탄(쿠키·스파이 인벤토리 칸) 또는 수색 폭탄(술래, A = -1)·바주카포(술래, A = -2). 횟수·쿨타임·시작점·속도를 확인하고 투사체를 출발시킨다.
// 누가 맞는지는 날아가 닿거나 터질 때 방장이 정한다(ProjectileSystem) — 던질 때 고른 대상은 받지 않는다.
// 술래 무기(수색 폭탄·바주카) 쿨타임 표는 이 처리기 안에 둔다. 인벤토리 도구 쿨타임은 클릭 도구와 함께 쓰므로 방장 쪽(Host)에 있다.
public sealed class ThrowHandler : EscapeRequestHandler, IPlayerScoped, IApprovedUseListener
{
    private readonly Dictionary<int, float> searchReadyAt = new Dictionary<int, float>();  // 수색 폭탄 쿨타임(§68 GP5)
    private readonly Dictionary<int, float> bazookaReadyAt = new Dictionary<int, float>(); // §90 B3 바주카포 쿨타임
    // §108 C4: 던지기 쿨타임은 던진 사람 화면 시각(r.Stamp)끼리의 간격으로 잰다. 기록이 없을 때(방장이 막 바뀜)만 readyAt(Time.time)으로 본다.
    private readonly GrabIntervalClock searchInterval = new GrabIntervalClock();
    private readonly GrabIntervalClock bazookaInterval = new GrabIntervalClock();

    public ThrowHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.Throw;

    protected override bool Apply(in EscapeRequest request)
    {
        ProjectileSystem projectiles = ProjectileSystem.Instance;
        if (projectiles == null) return false;
        IEscapeStateView state = Host.View;
        int actor = request.Sender;
        ItemSO def;
        int item = -1;
        bool bazooka = request.A == BazookaRules.ThrowSlot;   // §90 B3 A = -2 바주카포(A = -1 수색 폭탄)
        if (request.A < 0)
        {
            EscapeCatalogSO catalog = Host.Catalog;
            def = bazooka ? catalog.Bazooka : catalog.SearchBomb;
            if (def == null || !def.IsTool || !RoomState.IsMonster(actor)) return RejectThrow(request, ThrowReject.NotAllowed);
            Dictionary<int, float> readyMap = bazooka ? bazookaReadyAt : searchReadyAt;
            float cooldown = bazooka ? MonsterModifiers.Cooldown(BazookaRules.Cooldown, Host.View) : EscapeAuthority.SearchCooldown;
            if (ItemRequestRules.ThrowTooSoon(bazooka ? bazookaInterval : searchInterval, readyMap, request, cooldown)) return RejectThrow(request, ThrowReject.Cooldown);
            if (bazooka && !MonsterElevator.PhaseAllows(GamePhaseState.Current)) return RejectThrow(request, ThrowReject.NotAllowed);
            if (bazooka && BazookaRules.SealBlocksFire(state, actor, Net.Clock.Time)) return RejectThrow(request, ThrowReject.NotAllowed);   // Request1202 P1 #9 껌 적중 봉인
        }
        else
        {
            item = state.HeldItemAt(actor, request.A);
            if (item < 0) return RejectThrow(request, ThrowReject.NotHolding);
            if (!Host.IsActiveEscaper(actor)) return RejectThrow(request, ThrowReject.NotAllowed);
            def = Host.Catalog.Find(state.Items[item].Id);
            if (def == null || !def.IsTool) return RejectThrow(request, ThrowReject.NotHolding);
            if (state.Items[item].Charges <= 0) return RejectThrow(request, ThrowReject.NoCharges);
            if (Host.ToolThrowTooSoon(request, def.Tool.CooldownSeconds)) return RejectThrow(request, ThrowReject.Cooldown);
        }
        ProjectileConfigSO cfg = def.Tool.Projectile;
        if (cfg == null) return RejectThrow(request, ThrowReject.NotAllowed);
        if (!ThrowOriginOk(actor, request.Pos, request.Stamp, bazooka ? BazookaRules.MuzzleReach : EscapeAuthority.ThrowOriginReach))   // 손이 그 사람 근처
        {
            IGameCharacter who = request.A < 0 ? ItemRequestRules.MonsterOf(actor) : CharacterRegistry.FindByOwner(actor);
            Debug.LogWarning($"[Projectile] FarFromHand: actor {actor} origin {request.Pos:F1} body {(who != null ? who.gameObject.transform.position.ToString("F1") : "?")} age {NetAuthority.AgeOf(request.Stamp):F2}s");
            return RejectThrow(request, ThrowReject.FarFromHand);
        }
        Vector3 velocity = Vector3.ClampMagnitude(request.Dir, bazooka ? BazookaRules.Speed * 1.05f : ThrowSolver.MaxSpeed(cfg));   // §90 B3 로켓은 곧게 45 m/s
        if (velocity.sqrMagnitude < 0.01f) return RejectThrow(request, ThrowReject.BadVelocity);
        float age = NetAuthority.AgeOf(request.Stamp);
        if (request.Stamp == 0 || age < -0.1f || age > EscapeAuthority.ThrowMaxAge) age = 0f;

        if (item >= 0)
        {
            Host.RecordToolThrow(request);   // 던진 사람 화면 시각(Stamp가 0이면 적지 않음)
            Host.StartToolCooldown(actor, def.Tool.CooldownSeconds);
            EscapeState.Item it = state.Items[item];
            it.Charges--;
            if (it.Charges <= 0) it.Loc = ItemLocation.Gone;
            Writer.SetItem(item, it);
        }
        else
        {
            if (request.Stamp != 0) (bazooka ? bazookaInterval : searchInterval).Record(actor, ItemRequestRules.ThrowStamp(request));
            if (bazooka) bazookaReadyAt[actor] = Time.time + MonsterModifiers.Cooldown(BazookaRules.Cooldown, Host.View);   // §99.5
            else searchReadyAt[actor] = Time.time + EscapeAuthority.SearchCooldown;
        }

        int localKey = request.Targets != null && request.Targets.Length > 0 ? request.Targets[0] : 0;
        projectiles.AuthorizeSpawn(def, actor, request.Pos, velocity, NetAuthority.Time - Mathf.Max(0f, age), Mathf.Clamp(request.B, 0, 9), localKey);
        return item >= 0; // 횟수가 바뀌었을 때만 상태를 다시 쓴다
    }

    // §72 E5: 방장이 아닌 화면도 방장이 승인한 던지기·도구 사용(모두에게 오는 ProjectileSpawn·ToolHit)을 보고 쿨타임을 적어 둔다 —
    // 방장이 바뀌면 이 표를 그대로 쓴다. 방장 자신은 승인할 때 이미 적었다. 예전 EscapeAuthority.NoteApprovedUse와 같은 시그니처·동작
    // (1 정리 단계에서 EscapeAuthority.NoteApprovedUse가 이 메서드로 넘기게 한다 — escape-core).
    public void NoteApprovedUse(int actor, ItemSO def)
    {
        if (Net.Session.IsHost || def == null || !def.IsTool || actor <= 0) return;
        EscapeCatalogSO catalog = Host.Catalog;
        if (def == catalog.SearchBomb) searchReadyAt[actor] = Time.time + EscapeAuthority.SearchCooldown;
        else if (def == catalog.Bazooka) bazookaReadyAt[actor] = Time.time + MonsterModifiers.Cooldown(BazookaRules.Cooldown, Host.View);   // §90 B3
        else Host.StartToolCooldown(actor, def.Tool.CooldownSeconds);
    }

    // 던지기를 받지 않았다(§71 T1): 던진 사람에게만 이유를 알린다 — 그 화면은 예측 투사체를 바로 지우고 쿨타임을 돌려준다.
    private bool RejectThrow(in EscapeRequest request, ThrowReject why)
    {
        int key = request.Targets != null && request.Targets.Length > 0 ? request.Targets[0] : 0;
        Host.NoticeTo(request.Sender, EscapeNoticeKind.ThrowRejected, key + "|" + (byte)why);
        Debug.Log($"[Projectile] Throw from actor {request.Sender} rejected: {why}.");
        return false;
    }

    // 손(시작점)이 그 사람 근처인지(§71 T2): 받은 위치 기록(최근 0.5초 + 던진 시각) 또는 예고된 돌진 길에서 수평으로 reach 안.
    // 순간이동 예외(탈것·엘리베이터)는 막지 않는다. 바주카 포구는 몸에서 더 멀다(§90 B3).
    private bool ThrowOriginOk(int actor, Vector3 origin, int stamp, float reach)
    {
        IGameCharacter c = ItemRequestRules.MonsterOf(actor);
        if (c == null || c.View == null) return Host.IsNear(actor, origin, reach);
        if (Host.IsMoveExempt(actor)) return true;
        double now = NetAuthority.Time;
        double at = now - Mathf.Clamp(NetAuthority.AgeOf(stamp), 0f, EscapeAuthority.ThrowMaxAge);
        Vector3 flat = new Vector3(origin.x, c.gameObject.transform.position.y, origin.z);
        if (PositionHistory.TryGet(c.View.ViewID, out PositionTrack track))
        {
            Vector3 newest = track.NewestPoint;
            Vector3 probe = new Vector3(origin.x, newest.y, origin.z);
            if (track.TryMinDistance(probe, at - 0.5, now, newest, out float off) && off <= reach) return true;
        }
        if (MonsterDashLedger.TryGet(c.View.ViewID, at, out DashWindow dash) && dash.PathError(origin, at, MonsterDashLedger.ClaimTimeSlack) <= reach) return true;
        Vector3 d = c.gameObject.transform.position - flat;
        d.y = 0f;
        return d.magnitude <= reach || Host.IsNear(actor, origin, reach);
    }

    // 나간 사람의 술래 무기 쿨타임을 지운다(AgentPlan.md 10.1 0b — OnPlayerLeft에서만).
    // 던진 사람 시각 기록(GrabIntervalClock)은 한 사람만 지우는 창구가 없어 그대로 둔다(예전에도 비우지 않았다 — 동작 같음).
    public void Forget(int actor)
    {
        searchReadyAt.Remove(actor);
        bazookaReadyAt.Remove(actor);
    }

    public void ForgetAll()
    {
        searchReadyAt.Clear();
        bazookaReadyAt.Clear();
        searchInterval.Clear();
        bazookaInterval.Clear();
    }
}
