using UnityEngine;
using TagOfChaos.Networking;

// 술래가 AI 잡기(EscapeOp.DecoyCatch). 예전 EscapeAuthority.DecoyCatch·DecoyWithinReach·MonsterCouldReach와 같다. 주인: escape-items
// A = AI 번호, Pos·B = 괴물 화면이 잡은 순간의 AI 위치와 서버 시각(§46.2 GK4, 0이면 옛 클라이언트).
// 움직이는 AI는 경로 위치로 잰다(모든 화면이 같은 경로로 그린다, Request1009Plan.md §44.6).
public sealed class DecoyCatchHandler : EscapeRequestHandler
{
    public DecoyCatchHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.DecoyCatch;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        int id = request.A;
        Vector3 seen = request.Pos;
        int seenStamp = request.B;
        IEscapeStateView state = Host.View;
        int i = state.DecoyIndex(id);
        bool testSameActor = GrabKillAuthority.DebugJudgeSameActor && !RoomState.IsMonster(actor); // 재현 도구(§70.2.6): 위치 판정만 로그로
        if (i < 0 || (!RoomState.IsMonster(actor) && !testSameActor)) return false;
        EscapeState.Decoy d = state.Decoys[i];
        double now = Net.Clock.Time;
        if (testSameActor) { DecoyWithinReach(actor, d, Host.World.Routes.PoseOf(d, now), seen, seenStamp, now, out _); return false; }
        DecoyRoute.Pose pose = Host.World.Routes.PoseOf(d, now);
        if (d.Caught) return false; // 이미 잡히는 중(같은 요청이 겹침) — 진행 중인 잡기를 끊지 않게 거절 알림도 보내지 않는다
        if (MonsterEffectRules.IsSealed(state, actor, now))   // Request1202 P1 #9 껌 봉인 중에는 AI도 잡지 못한다(괴물 화면이 먼저 막지만 방장도 확인)
        {
            Host.NoticeTo(actor, EscapeNoticeKind.DecoyCatchRejected, ItemRequestRules.DecoyRejectText(id, "Sealed"));
            return false;
        }
        if (MonsterWarpRules.Locked(state, actor, now))   // Request1206 Q8 순간이동 연출 중에는 AI도 잡지 못한다(사람 잡기 GrabKillAuthority와 같은 규칙)
        {
            Host.NoticeTo(actor, EscapeNoticeKind.DecoyCatchRejected, ItemRequestRules.DecoyRejectText(id, "Warping"));
            return false;
        }
        if (Host.World.Routes.TryActive(id, now, out DecoyRoute flying) && flying.Gait == DecoyGait.Fly && now < flying.EndsAt)
        {
            Host.NoticeTo(actor, EscapeNoticeKind.DecoyCatchRejected, ItemRequestRules.DecoyRejectText(id, "Protected")); // §89.24 대포 안·비행 중인 AI는 잡지 못한다
            return false;
        }
        if (Host.TryDecoyJailedUntil(id, out double jailed) && now < jailed)
        {
            Host.NoticeTo(actor, EscapeNoticeKind.DecoyCatchRejected, ItemRequestRules.DecoyRejectText(id, "Trapped")); // 물풍선에 갇힌 AI는 잡지 못한다(§76 A8)
            return false;
        }
        if (!DecoyWithinReach(actor, d, pose, seen, seenStamp, now, out string why))
        {
            Host.NoticeTo(actor, EscapeNoticeKind.DecoyCatchRejected, ItemRequestRules.DecoyRejectText(id, why)); // 술래 화면이 빈손 잡기 동작을 바로 끊는다(§70.2.5 D5) — §108 C3 이유도
            return false;
        }
        // 바로 지우지 않고 잡는 동작(GrabKill) 동안 괴물 손에 들려 있게 한다 — 끝나면 Tick이 지운다(§26 R10)
        d.Pos = pose.Position; // 마지막으로 확정한 자리(방장이 바뀌어도 여기서 시작)
        d.Yaw = pose.Yaw;
        d.CaughtBy = actor;
        d.CaughtAt = now;
        Writer.SetDecoy(i, d);
        Host.AddMonsterEffect(actor, MonsterEffectKind.DecoyCatch, now);   // Request1202 P1 #18 AI를 잡은 술래는 5초 느려짐(진짜 쿠키 잡기는 해당 없음)
        return true;
    }

    // 괴물 화면이 본 순간으로 되돌려 잰다(§46.2 GK4): 그 화면이 본 AI 위치가 [본 시각 − 0.5초, 지금] 동안의 경로에서 2 m 안이고,
    // 괴물이 그 위치에 손이 닿으면 잡힌다. 경로가 바뀐 직후에는 직전 경로로도 재고, 서 있는 AI(경로 없음)는 그 자리로 잰다(§70.2.5 D5).
    private bool DecoyWithinReach(int actor, EscapeState.Decoy d, DecoyRoute.Pose pose, Vector3 seen, int seenStamp, double now, out string why)
    {
        why = null;
        if (seenStamp == 0) { bool near = Host.IsNear(actor, pose.Position, EscapeAuthority.InteractReach); if (!near) why = "OutOfReach"; return near; } // 옛 클라이언트
        float age = NetAuthority.AgeOf(seenStamp);
        float claimAge = GrabKillAuthority.Clock.ClaimAge(actor, seenStamp);   // §108 C2 받는 범위는 보낸 쪽 시계 차이를 지운 값으로
        double seenAt = now - Mathf.Max(0f, age);
        double from = seenAt - NetSecurityRules.GrabRewindWindow;
        DecoyRouteBook routes = Host.World.Routes;
        float error = routes.TryGet(d.Id, out _) ? PathError(routes, d.Id, seen, seenAt, now) : Vector3.Distance(seen, pose.Position);
        bool reach = MonsterCouldReach(actor, seen, from, now, seenAt, out float monsterGap, out string dashNote);
        bool fresh = ClaimFresh(claimAge);
        bool ok = fresh && error <= NetSecurityRules.GrabClaimPathTolerance && reach;
        why = ok ? null : !fresh ? nameof(NetSecurityRules.GrabVerdict.ClaimTooOld) : error > NetSecurityRules.GrabClaimPathTolerance ? nameof(NetSecurityRules.GrabVerdict.CookieMismatch) : nameof(NetSecurityRules.GrabVerdict.OutOfReach);
        Debug.Log($"[GrabKill] Decoy {d.Id} {(ok ? "caught" : "rejected")}: path error {error:F1} m, now {Vector3.Distance(seen, pose.Position):F1} m apart, " +
                  $"monster gap {monsterGap:F1} m{dashNote}, age {age * 1000f:F0} ms (clock-corrected {claimAge * 1000f:F0} ms).");
        return ok;
    }

    // 받는 시각 범위(Request1207 #1): 좌클릭 잡기는 선딜레이가 시작된 순간의 시각을 보내므로 선딜레이만큼은 오래돼도 받는다
    // (사람 잡기 GrabKillAuthority.WindupAdjustedAge와 같은 규칙 — 요청에 좌클릭·돌진 구분 칸이 없어 돌진 접촉 잡기도 같게 적용).
    // 위치는 그 시각부터 잰다(본 시각 − GrabRewindWindow ~ 지금의 경로·괴물 길) — 선딜레이 동안 달아나도 그 시작 위치로 맞는다.
    public static bool ClaimFresh(float claimAge)
    {
        float age = GrabKillAuthority.WindupAdjustedAge(claimAge);
        return age <= NetSecurityRules.GrabClaimMaxAge && age >= -0.1f;
    }

    // 본 위치와 [본 시각 − GrabRewindWindow, 지금] 동안의 경로 사이 가장 가까운 거리(직전 경로 포함 — DecoyRouteBook.MinDistance).
    public static float PathError(DecoyRouteBook routes, int id, Vector3 seen, double seenAt, double now)
        => routes.MinDistance(id, seen, seenAt - NetSecurityRules.GrabRewindWindow, now);

    // 괴물이 본 AI 자리에 손이 닿았는지: 방장 기록의 괴물 길(마지막 패킷에서 앞으로 늘림)이 그 자리에서 InteractReach 안을 지났는지(§46 후속),
    // 또는 예고된 돌진 길이 그 안을 지났는지(§70.2.5 D2 — 돌진은 위치 패킷으로 따라갈 수 없다).
    private bool MonsterCouldReach(int actor, Vector3 seen, double from, double now, double seenAt, out float gap, out string dashNote)
    {
        gap = -1f;
        dashNote = string.Empty;
        IGameCharacter monster = ItemRequestRules.MonsterOf(actor);
        if (monster == null || monster.View == null) return Host.IsNear(actor, seen, EscapeAuthority.InteractReach);
        bool known = false;
        if (PositionHistory.TryGet(monster.View.ViewID, out PositionTrack track))
        {
            bool remote = PositionHistory.IsRemote(monster.View);
            Vector3 current = remote ? track.NewestPoint : monster.gameObject.transform.position;
            float lead = remote ? NetSecurityRules.PacketLead(seenAt, track.NewestTime) : 0f;
            known = track.TryMinDistanceLeading(seen, from, now, current, lead, out gap);
        }
        if (MonsterDashLedger.TryGet(monster.View.ViewID, seenAt, out DashWindow dash))
        {
            float dashGap = dash.PathError(seen, seenAt, MonsterDashLedger.ClaimTimeSlack);
            dashNote = $" (dash path {dashGap:F1} m)";
            gap = known ? Mathf.Min(gap, dashGap) : dashGap;
            known = true;
        }
        else dashNote = $" ({MonsterDashLedger.Describe(monster.View.ViewID, seenAt)})";
        if (!known) return Host.IsNear(actor, seen, EscapeAuthority.InteractReach);
        return gap <= EscapeAuthority.InteractReach;
    }
}
