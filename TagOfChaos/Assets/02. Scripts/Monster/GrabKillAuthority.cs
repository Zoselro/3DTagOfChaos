using System.Collections.Generic;
// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using UnityEngine;
using UnityEngine.SceneManagement;
using TagOfChaos.Networking;

// 처형 확정(방장 전용, AuditFixPlan.md §8.1 — S-04·S-06·S-14). 예전에는 쿠키 본인이 자기 파괴(HitCount)를 쓰고 괴물 본인이 잡은 수를 썼다 —
// 조작된 쿠키는 잡혀도 죽지 않고, 조작된 괴물은 거리와 관계없이 처형할 수 있었다. 이제 방장이 자기 화면의 위치로 검증한 뒤
// 피해자의 HitCount·DeathCause와 괴물의 CatchCount를 쓴다(쓰기는 AuthorityProps — 남이 바꾸면 RoomPropertyGuard가 되돌린다).
public static class GrabKillAuthority
{
    private static readonly GrabIntervalClock interval = new GrabIntervalClock();
    // §108 C1: 보낸 쪽 시계 차이를 지우는 시계(시험에서 가짜로 바꿔 끼운다).
    public static ISenderClock Clock = SkewCorrectedClock.Shared;
    public const int FutureSlackMs = 100;   // 받는 범위(−0.1초)와 같은 여유 — 시계 추정이 가장 빠른 전송만큼 늦게 읽혀 진짜 시각이 잘리지 않게 // §105.4 G1: 연속 잡기 간격 = 술래 화면 서버 시각 기준
    private static readonly Dictionary<int, int> catches = new Dictionary<int, int>();
    // Request1202 P1 #8: 연속 잡기 최소 간격 = 잡기 동작 전체(GrabTiming) × 0.8 — 예전에는 방장 화면의 클립 길이 × 0.8이었다(모든 화면이 같은 상수).
    public const float MinGrabInterval = GrabTiming.TotalSeconds * 0.8f;
    private static readonly HashSet<int> confirmedVictims = new HashSet<int>(); // 이번 씬에서 확정한 피해자 — 캐시 반영 전 이중 확정 방지(research.md V-11)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        interval.Clear();
        catches.Clear();
        confirmedVictims.Clear();
    }

    // 괴물 화면이 잡기를 시작한 순간(§46.2 GK1, Request1207 #1 — 좌클릭은 선딜레이를 시작한 순간, 돌진 접촉은 닿은 순간): 괴물·쿠키 위치와 그때의 서버 시각.
    // Valid가 false면 옛 규칙(방장 화면 지금 위치).
    public struct GrabClaim
    {
        public bool Valid;
        public Vector3 Monster;
        public Vector3 Cookie;
        public int SeenStamp;
    }

    // 재현 도구(§70.2.6): 오프라인 한 대에서는 술래와 쿠키가 같은 사람이라 "술래 아님"으로 먼저 거절된다. 켜면 그래도 위치 판정을 해 로그로 남긴다(확정은 하지 않는다).
    public static bool DebugJudgeSameActor;
    public static string LastJudgeDetail { get; private set; }

    public static float LastClaimAge { get; private set; }               // 시험·로그용(시계 차이만 지운 값 — 선딜레이를 빼기 전)

    // Request1207 #1: 좌클릭 잡기는 선딜레이(GrabTiming.WindupSeconds)를 시작한 순간의 시각을 싣고 선딜레이가 끝날 때 보낸다 — 받는 범위(GrabClaimMaxAge)에서
    // 선딜레이만큼을 빼고 잰다. 요청에 좌클릭·돌진 접촉 구분 칸이 없어(형식 불변) 모든 요청에 같게 적용한다: 0 ~ 선딜레이는 0으로, 그 뒤는 선딜레이를 뺀 값.
    // 결과: 받는 범위 −0.1 ~ (0.6 + 0.3) 초 — 예전과 같은 0.6초의 지연 여유가 선딜레이 뒤에 남는다. 미래 시각(음수)은 그대로 둬 위조를 거절한다.
    public static float WindupAdjustedAge(float claimAge) => claimAge <= 0f ? claimAge : Mathf.Max(0f, claimAge - GrabTiming.WindupSeconds);

    // 잡기를 시작한 순간(방장 공용 시계). 기록 없음·옛 요청은 지금. 너무 오래된 시각은 받는 범위 끝까지만 되돌린다(어차피 ClaimTooOld).
    public static double SeenAt(GrabClaim claim)
    {
        double now = NetAuthority.Time;
        if (!claim.Valid) return now;
        float age = Mathf.Clamp(NetAuthority.AgeOf(claim.SeenStamp), 0f, NetSecurityRules.GrabClaimMaxAge + GrabTiming.WindupSeconds);
        return now - age;
    }
    public static NetSecurityRules.GrabVerdict LastVerdict { get; private set; }

    // 방장: RequestGrabKill RPC를 받은 즉시(처형 연출이 몸을 소켓으로 옮기기 전) 부른다. 확정했으면 true.
    // verdict: 거절 이유(§105.4 G4 — 거절 알림과 함께 술래·쿠키에게 보낸다).
    public static bool TryConfirm(HideOrSeekPlayer cookie, MonsterController monster, NetPlayer sender, GrabClaim claim) => TryConfirm(cookie, monster, sender, claim, out _);

    public static bool TryConfirm(HideOrSeekPlayer cookie, MonsterController monster, NetPlayer sender, GrabClaim claim, out NetSecurityRules.GrabVerdict verdict)
    {
        verdict = NetSecurityRules.GrabVerdict.NotAlive;
        if (!Net.Session.IsHost || cookie == null || monster == null || sender == null) return false;
        NetPlayer victim = cookie.View != null ? cookie.View.Owner : null;
        if (victim == null) return false;

        int monsterActor = sender.ActorNumber;
        GamePhase phase = GamePhaseState.Current;
        bool hunt = phase == GamePhase.Hunt || phase == GamePhase.TimeAttack;
        bool alive = !RoomState.IsBroken(victim) && !confirmedVictims.Contains(victim.ActorNumber) && !RoomState.IsMonster(victim.ActorNumber);
        bool onMap = !EscapeSessions.Current.HasLeftMap(victim.ActorNumber) && !EscapeSessions.Current.IsVehicleProtected(victim.ActorNumber); // 문 닫힌 호박 마차 안·해치 닫힌 콜라 대포 안·비행 중은 잡히지 않는다(§68.7·§68.9)
        if (onMap && GrabDodgeLedger.WasDodgingAt(cookie, SeenAt(claim))) // 구르는 중에는 잡히지 않는다(§69 C3) — 방장 화면에서 본 회피 상태, 잡기를 시작한 순간 기준(Request1207 #1)
        {
            LastVerdict = verdict = NetSecurityRules.GrabVerdict.Dodging;
            Debug.LogWarning($"[GrabKill] Rejected (dodging): monster actor {sender.ActorNumber} -> actor {victim.ActorNumber}.");
            return false;
        }
        int stamp = claim.Valid ? GrabIntervalClock.EffectiveStamp(claim.SeenStamp, unchecked(Clock.SenderNowStamp(monsterActor) + FutureSlackMs)) : NetAuthority.Stamp;   // §108 C2: 술래 시계로 본 '지금'보다 미래만 자른다
        float since = interval.SecondsSinceLast(monsterActor, stamp);
        var trigger = monster.GetComponent<MonsterGrabKillTrigger>();
        GameSettingsSO settings = GameSettings.Current;
        float reach = (trigger != null ? trigger.BodyFrontOffset : 0f) + settings.GrabReachFromFront;

        verdict = NetSecurityRules.GrabPreconditions(RoomState.IsMonster(monsterActor), hunt, alive, onMap, since, MinGrabInterval);
        // Request1202 P1 #9: 껌에 맞아 봉인된 술래의 잡기는 거절한다(방장 상태 Slows, 공용 시계). 거절 이유 칸은 형식을 바꾸지 않으려고 WrongPhase로 보낸다.
        bool sealedNow = MonsterEffectRules.IsSealed(EscapeSessions.Current.State, monsterActor, Net.Clock.Time);
        verdict = SealedVerdict(verdict, sealedNow);
        // Request1206 Q8: 순간이동 연출 중(At ~ At + 3.8)인 술래의 잡기도 거절한다(방장 상태 Warps, 공용 시계). 거절 이유는 봉인과 같이 WrongPhase(형식 불변).
        bool warpLocked = MonsterWarpRules.Locked(EscapeSessions.Current.State, monsterActor, Net.Clock.Time);
        verdict = WarpLockedVerdict(verdict, warpLocked);
        string detail;
        if (verdict == NetSecurityRules.GrabVerdict.Confirmed) verdict = Judge(cookie, monster, claim, reach, settings.MaxGrabHeight, out detail);
        else detail = $"phase {phase}, alive {alive}, onMap {onMap}, sealed {sealedNow}, warp {warpLocked}, since {since:F1}s";
        if (verdict != NetSecurityRules.GrabVerdict.Confirmed && DebugJudgeSameActor)
        {
            NetSecurityRules.GrabVerdict would = Judge(cookie, monster, claim, reach, settings.MaxGrabHeight, out string judged);
            LastJudgeDetail = $"{would}: {judged}";
            Debug.Log($"[GrabKill] (test) position verdict {would}: {judged}");
        }
        LastVerdict = verdict;

        if (verdict != NetSecurityRules.GrabVerdict.Confirmed)
        {
            Debug.LogWarning($"[GrabKill] Rejected ({verdict}): monster actor {monsterActor} -> actor {victim.ActorNumber} ({detail}).");
            return false;
        }
        Debug.Log($"[GrabKill] Confirmed: monster actor {monsterActor} -> actor {victim.ActorNumber} ({detail}).");

        interval.Record(monsterActor, stamp);
        confirmedVictims.Add(victim.ActorNumber);
        AuthorityProps.SetPlayer(victim.ActorNumber, new NetProps { { NetKeys.HitCount, 2 }, { NetKeys.DeathCause, (int)DeathCause.Monster } });

        // 잡은 횟수(결과 화면): 방장이 센다. 방장이 바뀌었으면 지금까지 기록된 값에서 이어 센다.
        int known = RoomState.TryGetPlayerInt(sender, NetKeys.CatchCount, out int c) ? c : 0;
        int next = Mathf.Max(known, catches.TryGetValue(monsterActor, out int counted) ? counted : 0) + 1;
        catches[monsterActor] = next;
        AuthorityProps.SetPlayer(sender.ActorNumber, new NetProps { { NetKeys.CatchCount, next } });
        return true;
    }

    // 공통 조건을 통과했어도 봉인 중이면 거절(Request1202 P1 #9).
    public static NetSecurityRules.GrabVerdict SealedVerdict(NetSecurityRules.GrabVerdict preconditions, bool sealedNow) =>
        preconditions == NetSecurityRules.GrabVerdict.Confirmed && sealedNow ? NetSecurityRules.GrabVerdict.WrongPhase : preconditions;

    // 공통 조건을 통과했어도 순간이동 연출 중이면 거절(Request1206 Q8).
    public static NetSecurityRules.GrabVerdict WarpLockedVerdict(NetSecurityRules.GrabVerdict preconditions, bool warpLocked) =>
        preconditions == NetSecurityRules.GrabVerdict.Confirmed && warpLocked ? NetSecurityRules.GrabVerdict.WrongPhase : preconditions;

    // 위치 판정. 기록이 있으면 되돌림 판정, 없으면(입장 직후·옛 클라이언트) 방장 화면의 지금 위치 + 3 m.
    private static NetSecurityRules.GrabVerdict Judge(HideOrSeekPlayer cookie, MonsterController monster, GrabClaim claim,
        float reach, float maxHeight, out string detail)
    {
        Vector3 monsterNow = monster.transform.position;
        Vector3 cookieNow = cookie.transform.position;
        float nowDistance = Flat(cookieNow - monsterNow);

        if (claim.Valid && PositionHistory.TryGet(cookie.View.ViewID, out PositionTrack cookieTrack)
                        && PositionHistory.TryGet(monster.View.ViewID, out PositionTrack monsterTrack))
        {
            float age = NetAuthority.AgeOf(claim.SeenStamp);                       // 기록 되돌림(본 시각)은 예전 그대로
            float rawClaimAge = Clock.ClaimAge(monster.View.OwnerActorNr, claim.SeenStamp);   // §108 C2 받는 범위는 시계 차이를 지운 값으로
            LastClaimAge = rawClaimAge;
            float claimAge = WindupAdjustedAge(rawClaimAge);   // Request1207 #1 선딜레이만큼은 오래돼도 된다
            double now = NetAuthority.Time;
            double seenAt = now - Mathf.Max(0f, age);
            double from = seenAt - NetSecurityRules.GrabRewindWindow;
            // 남의 캐릭터의 기록은 받은 패킷(보낸 시각·위치)이다(§70.2.5 D4) — 길의 끝도 화면에 그려진 위치가 아니라 마지막 패킷 위치로 잇는다.
            bool cookieRemote = PositionHistory.IsRemote(cookie.View), monsterRemote = PositionHistory.IsRemote(monster.View);
            bool cookieKnown = cookieTrack.TryMinDistance(claim.Cookie, from, now, cookieRemote ? cookieTrack.NewestPoint : cookieNow, out float cookieError);
            // 괴물이 보낸 것은 자기 "지금" 위치 — 방장이 가진 마지막 패킷은 그보다 앞선 시각이라 기록 끝을 마지막 속도로 앞으로 늘려 비교한다.
            // 괴물 본인이 방장이면 기록이 곧 실제 위치라 늘리지 않는다.
            float lead = monsterRemote ? NetSecurityRules.PacketLead(seenAt, monsterTrack.NewestTime) : 0f;
            bool monsterKnown = monsterTrack.TryMinDistanceLeading(claim.Monster, from, now, monsterRemote ? monsterTrack.NewestPoint : monsterNow, lead, out float monsterError);
            if (cookieKnown && monsterKnown)
            {
                // 돌진 중이었으면 예고된 돌진 길로도 잰다(§70.2.5 D2) — 초속 68 m는 초당 10번 패킷으로 따라갈 수 없다.
                string dashNote = string.Empty;
                if (MonsterDashLedger.TryGet(monster.View.ViewID, seenAt, out DashWindow dash))
                {
                    float dashError = dash.PathError(claim.Monster, seenAt, MonsterDashLedger.ClaimTimeSlack);
                    dashNote = $", dash path {dashError:F1} m";
                    monsterError = Mathf.Min(monsterError, dashError);
                }
                detail = $"seen {Flat(claim.Cookie - claim.Monster):F1} m, now {nowDistance:F1} m, path error cookie {cookieError:F1} / monster {monsterError:F1} m{dashNote}, age {age * 1000f:F0} ms (clock-corrected {rawClaimAge * 1000f:F0} ms, judged {claimAge * 1000f:F0} ms)";
                return NetSecurityRules.JudgeGrabClaim(claim.Monster, claim.Cookie, reach, maxHeight, claimAge, cookieError, monsterError);
            }
        }

        LastClaimAge = -1f;
        detail = $"no history, now {nowDistance:F1} m";
        return NetSecurityRules.CanConfirmGrabKill(true, true, true, true, monsterNow, cookieNow, reach, maxHeight, float.MaxValue, 0f)
            ? NetSecurityRules.GrabVerdict.Confirmed : NetSecurityRules.GrabVerdict.OutOfReach;
    }

    private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
}
