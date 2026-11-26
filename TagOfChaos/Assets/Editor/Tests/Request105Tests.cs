using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// Request1009Plan.md §105 — 로딩 중 튕긴 술래를 놓쳐 술래 없는 판이 시작됨(M1~M5) · 정상 연속 잡기가 TooSoon으로 거절됨(G1~G4)
public class Request105Tests
{
    // 가짜 방(IMonsterRoomView) — 규칙을 Photon 없이 시험한다.
    private sealed class FakeRoom : IMonsterRoomView
    {
        public int[] MonsterList { get; set; } = new int[0];
        public ICollection<int> PresentActors { get; set; } = new List<int>();
        public bool WitchTimeStarted { get; set; }
        public bool ResultDecided { get; set; }
    }

    [Test]
    public void Presence_CountsOnlyMonstersStillInTheRoom()
    {
        var room = new FakeRoom { MonsterList = new[] { 4 }, PresentActors = new List<int> { 2, 3, 5 } };
        Assert.AreEqual(0, MonsterPresence.PresentCount(room), "the left monster's number stays in the list but is not counted");
        Assert.AreEqual(MonsterPresenceOutcome.ReturnToLobby, MonsterPresence.Evaluate(room), "before witch time: everyone back to GameLobbyScene");

        room.WitchTimeStarted = true;
        Assert.AreEqual(MonsterPresenceOutcome.ContinueWithout, MonsterPresence.Evaluate(room), "after witch time the round continues (§21)");
        room.WitchTimeStarted = false; room.ResultDecided = true;
        Assert.AreEqual(MonsterPresenceOutcome.ContinueWithout, MonsterPresence.Evaluate(room), "result screen handles it");
    }

    [Test]
    public void Presence_TwoMonstersOneLeft_RoundContinues()
    {
        var room = new FakeRoom { MonsterList = new[] { 4, 7, 7 }, PresentActors = new List<int> { 2, 3, 7 } };
        Assert.AreEqual(1, MonsterPresence.PresentCount(room));
        Assert.AreEqual(MonsterPresenceOutcome.Present, MonsterPresence.Evaluate(room), "§105.5: the remaining monster keeps the round going");
        room.MonsterList = new int[0];
        Assert.AreEqual(MonsterPresenceOutcome.ReturnToLobby, MonsterPresence.Evaluate(room), "an emptied list before witch time also returns");
    }

    [Test]
    public void RoundStart_NeedsAMonsterPresentInTheRoom()
    {
        Assert.IsFalse(EscapeManager.CanInitialize(false, true, 0), "left monster's number only → no round");
        Assert.IsTrue(EscapeManager.CanInitialize(false, true, 1));
        Assert.IsFalse(EscapeManager.CanInitialize(false, false, 1), "no start signal yet");
        Assert.IsTrue(EscapeManager.CanInitialize(true, false, 0), "offline dev room starts at once");
    }

    [Test]
    public void GrabInterval_UsesTheMonsterScreenServerTime()
    {
        var clock = new GrabIntervalClock();
        Assert.AreEqual(float.MaxValue, clock.SecondsSinceLast(7, 1000));
        clock.Record(7, 1000);                                  // first grab seen at 1.0 s (master processed it late — irrelevant now)
        float min = 2.63f * 0.8f;                               // GrabKill clip × 0.8 (§105.5 kept 2.1 s)
        Assert.AreEqual(2.6f, clock.SecondsSinceLast(7, 3600), 1e-4f);
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed, NetSecurityRules.GrabPreconditions(true, true, true, true, clock.SecondsSinceLast(7, 3600), min),
            "real 2.6 s apart → confirmed even if the master saw the two requests 0.4 s apart");
        Assert.AreEqual(NetSecurityRules.GrabVerdict.TooSoon, NetSecurityRules.GrabPreconditions(true, true, true, true, clock.SecondsSinceLast(7, 2000), min),
            "real 1 s apart → still TooSoon");
        Assert.AreEqual(float.MaxValue, clock.SecondsSinceLast(5, 2000), "per monster");
        clock.Clear();
        Assert.AreEqual(float.MaxValue, clock.SecondsSinceLast(7, 3600));
    }

    [Test]
    public void GrabInterval_FutureStampIsCut_AndWrapAroundIsSafe()
    {
        Assert.AreEqual(4000, GrabIntervalClock.EffectiveStamp(5000, 4000), "a stamp from the future cannot stretch the interval");
        Assert.AreEqual(3500, GrabIntervalClock.EffectiveStamp(3500, 4000));
        var clock = new GrabIntervalClock();
        clock.Record(7, int.MaxValue - 500);
        Assert.AreEqual(2.0f, clock.SecondsSinceLast(7, int.MinValue + 1499), 1e-3f, "ServerTimestamp wraps around");
    }

    [Test]
    public void Sources_PresenceCheckedAtEveryMoment_AndRejectionCarriesReason()
    {
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        string watcher = File.ReadAllText(Path.Combine(root, "Monster/RoomLifecycleWatcher.cs"));
        StringAssert.Contains("CheckMonsterPresence($\"monster actor {otherPlayer.ActorNumber} left\")", watcher);
        StringAssert.Contains("private void Start() => CheckMonsterPresence(\"map arrival\");", watcher);
        StringAssert.Contains("else CheckMonsterPresence(\"took over as master\");", watcher);
        StringAssert.Contains("CheckMonsterPresence(\"periodic check\");", watcher);
        Assert.AreEqual(1f, RoomLifecycleWatcher.PresenceCheckSeconds, "once a second, not every frame");

        string authority = File.ReadAllText(Path.Combine(root, "Monster/GrabKillAuthority.cs"));
        StringAssert.DoesNotContain("Time.time - at", authority, "interval is no longer master processing time");
        StringAssert.Contains("interval.SecondsSinceLast(monsterActor, stamp)", authority);

        string player = File.ReadAllText(Path.Combine(root, "Unit/HideOrSeekPlayer.cs"));
        // StringAssert.Contains("pv.RPC(RpcGrabKillRejected, RpcTarget.All, monsterViewId, (byte)verdict)", player);
        // StringAssert.Contains("private void GrabKillRejected(int monsterViewId, byte reason, PhotonMessageInfo info)", player);
        // §115 S4a: RPC → 감싸는 층 개체 메시지(NetRpc). 거절 이유를 함께 보내는 것은 그대로다.
        StringAssert.Contains("NetRpc.ToAll(pv.ViewID, OpGrabKillRejected, monsterViewId, (byte)verdict)", player);
        StringAssert.Contains("private void GrabKillRejected(int monsterViewId, byte reason, NetRpcInfo info)", player);

        string start = File.ReadAllText(Path.Combine(root, "Escape/EscapeManager.cs"));
        StringAssert.Contains("RoomState.PresentMonsterCount()", start);
        Assert.AreNotEqual("v025", UnityEditor.PlayerSettings.bundleVersion, "reject RPC signature changed → new version (§105.5)");
    }
}
