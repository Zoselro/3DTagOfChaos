using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Request1009Plan.md §108 — 15. 술래 잡기 취소(PC마다 서버 시계 0.2초 차이) · 16. 하늘 빵집 방장 화면만 배치가 다름(판 시작 값 읽기)
public class Request108Tests
{
    // ---------------- C1~C3 보낸 쪽 시계 ----------------

    [Test]
    public void SkewCorrectedClock_RemovesTheSendersClockOffset()
    {
        var clock = new SkewCorrectedClock();
        const int actor = 6;
        // 술래 PC 시계가 방장보다 0.2초 앞섬, 전송 50~90 ms: 받은 시각 − 보낸 시각 = 전송 − 0.2
        double t = 100.0;
        foreach (float transit in new[] { 0.07f, 0.05f, 0.09f, 0.06f })
        {
            double sentAt = t + 0.2 - transit;   // 보낸 쪽 시계
            clock.Sample(actor, t, sentAt);
            t += 0.1;
        }
        Assert.IsTrue(clock.TryMinOffset(actor, out float min));
        Assert.AreEqual(0.05f - 0.2f, min, 1e-4f, "fastest transit + clock offset");
        // 방장 시계로 잰 나이 −0.18초(미래) → 고치면 0.02초
        float corrected = SkewCorrectedClock.Corrected(-0.18f, min);
        Assert.AreEqual(-0.03f, corrected, 1e-4f);
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed,
            NetSecurityRules.JudgeGrabClaim(Vector3.zero, new Vector3(0f, 0f, 1.5f), 3f, 2f, corrected, 0f, 0f),
            "was ClaimTooOld 23 times in the multiplayer test (age -167~-212 ms)");
        Assert.AreEqual(NetSecurityRules.GrabVerdict.ClaimTooOld,
            NetSecurityRules.JudgeGrabClaim(Vector3.zero, new Vector3(0f, 0f, 1.5f), 3f, 2f, SkewCorrectedClock.Corrected(0.55f, min), 0f, 0f),
            "a claim really 0.7 s old is still refused");
    }

    [Test]
    public void SkewCorrectedClock_SenderBehind_AndWindow()
    {
        var clock = new SkewCorrectedClock();
        clock.Sample(1, 50.0, 50.0 - 0.06 - 0.2);   // 보낸 쪽이 0.2초 늦음
        Assert.IsTrue(clock.TryMinOffset(1, out float min));
        Assert.AreEqual(0.26f, min, 1e-4f);
        Assert.AreEqual(0.02f, SkewCorrectedClock.Corrected(0.28f, min), 1e-4f, "+0.28 s raw (the other direction in the test) → ~0");
        clock.Sample(1, 50.0 + SkewCorrectedClock.WindowSeconds + 1.0, 60.0 + 1.0 - 0.3);
        Assert.IsTrue(clock.TryMinOffset(1, out float later));
        Assert.AreEqual(0.3f, later, 1e-3f, "old samples drop out after the window");
        Assert.IsFalse(clock.TryMinOffset(99, out _), "no samples → no correction");
        clock.Clear();
        Assert.IsFalse(clock.TryMinOffset(1, out _));
    }

    [Test]
    public void DecoyReject_CarriesReason_OldFormatStillParses()
    {
        Assert.AreEqual("12|ClaimTooOld", EscapeAuthority.DecoyRejectText(12, "ClaimTooOld"));
        Assert.AreEqual("12", EscapeAuthority.DecoyRejectText(12, null));
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        string manager = File.ReadAllText(Path.Combine(root, "Escape/EscapeManager.cs"));
        StringAssert.Contains("me.CancelGrabKillForDecoy(int.TryParse(rejected[0], out int aiId) ? aiId : int.MinValue, \"AI \" + (rejected.Length > 1 ? rejected[1] : \"rejected\"))", manager);
        string grab = File.ReadAllText(Path.Combine(root, "Monster/GrabKillAuthority.cs"));
        StringAssert.Contains("NetSecurityRules.JudgeGrabClaim(claim.Monster, claim.Cookie, reach, maxHeight, claimAge,", grab);
        StringAssert.Contains("Clock.SenderNowStamp(monsterActor) + FutureSlackMs", grab);
        string history = File.ReadAllText(Path.Combine(root, "Core/PositionHistory.cs"));
        // StringAssert.Contains("SkewCorrectedClock.Shared.Sample(view.OwnerActorNr, PhotonNetwork.Time, sentAt)", history);
        StringAssert.Contains("SkewCorrectedClock.Shared.Sample(view.OwnerActorNr, Net.Clock.Time, sentAt)", history); // §115 S1: 공용 시계는 감싸는 층(Net)
    }

    // ---------------- L1~L3 판 시작 값 ----------------

    private sealed class FakeRequirement : IRoundStartRequirement
    {
        public string Key { get; set; }
        public bool Present;
        public bool IsPresent() => Present;
        public bool TryFillAsMaster() => false;
    }

    [Test]
    public void RoundStartRequirements_ListAndMissing()
    {
        Assert.IsTrue(RoundStartValues.For(true).Any(r => r.Key == NetKeys.MapLayout), "layout maps also wait for the layout");
        Assert.IsFalse(RoundStartValues.For(false).Any(r => r.Key == NetKeys.MapLayout));
        CollectionAssert.IsSubsetOf(new[] { NetKeys.PrepareEndTime, NetKeys.SpyActorNumbers, NetKeys.CharacterAssignments }, RoundStartValues.For(false).Select(r => r.Key).ToList(),
            "every map waits for the start values (§108.4)");
        Assert.IsFalse(new RoomKeyRequirement("x").TryFillAsMaster(), "spies / characters cannot be invented");
        Assert.IsInstanceOf<RoomKeyRequirement>(RoundStartValues.Layout);
        var reqs = new List<IRoundStartRequirement> { new FakeRequirement { Key = "A", Present = true }, new FakeRequirement { Key = "B" }, new FakeRequirement { Key = "C" } };
        Assert.IsFalse(RoundStartValues.AllPresent(reqs, out string missing));
        Assert.AreEqual("B,C", missing);
        Assert.IsTrue(RoomState.IsRoundStartKey(NetKeys.MapLayout) && RoomState.IsRoundStartKey(NetKeys.SpyActorNumbers) && !RoomState.IsRoundStartKey(NetKeys.EscapeState));
    }

    [Test]
    public void Sources_LayoutWaitsInsteadOfRolling_ArrivalWaits()
    {
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        string randomizer = File.ReadAllText(Path.Combine(root, "Environment/MapLayoutRandomizer.cs"));
        StringAssert.Contains("if (RoundStartValues.Exempt) { Current = MapLayout.FromRoom(); Apply(Current); return; }", randomizer, "only offline/editor rolls locally");
        StringAssert.Contains("while (!MapLayout.TryFromRoom(out layout))", randomizer);
        StringAssert.Contains("RoundStartValues.Layout.TryFillAsMaster()", randomizer, "a new master fills a missing layout");
        string follower = File.ReadAllText(Path.Combine(root, "Core/RoomSceneFollower.cs"));
        StringAssert.Contains("if (RoundStartGate.Waiting()) return;", follower, "arrival is not reported before the start values");
        string overlay = File.ReadAllText(Path.Combine(root, "UI/LoadingOverlay.cs"));
        StringAssert.Contains("fullText.text = texts.waitingHostInfo;", overlay);
        string state = File.ReadAllText(Path.Combine(root, "Core/RoomState.cs"));
        StringAssert.Contains("if (!TryGetRaw(key, out object raw) || !(raw is int[] v)) return false;", state);
        Assert.AreNotEqual("v026", UnityEditor.PlayerSettings.bundleVersion, "§108.4 version bump");
    }

    // ---------------- C4 던지기 쿨타임 ----------------

    [Test]
    public void ThrowCooldown_UsesTheThrowersStamps()
    {
        const float cooldown = 10f, slack = EscapeAuthority.CooldownSlack;
        // 앞 바주카(던진 화면 시각 1.000 s)를 방장이 0.6초 늦게 처리, 다음 바주카(11.050 s)는 바로 처리 → 방장 Time.time으로는 9.45초 간격
        Assert.IsTrue(CooldownRules.TooSoon(9.45f, cooldown, slack), "old receipt-time check rejected it (Cooldown ×14 in the log)");
        var clock = new GrabIntervalClock();
        clock.Record(1, 1000);
        Assert.IsFalse(CooldownRules.TooSoon(clock.SecondsSinceLast(1, 11050), cooldown, slack), "thrower's own stamps: 10.05 s → allowed");
        Assert.IsTrue(CooldownRules.TooSoon(clock.SecondsSinceLast(1, 6000), cooldown, slack), "really 5 s later → still Cooldown");
        // AgentPlan.md 10.2 ③: 던지기 판정은 EscapeAuthority에서 던지기 처리기(ThrowHandler)로 옮겨 갔다.
        string thrower = File.ReadAllText(Path.Combine(Application.dataPath, "02. Scripts/Escape/Requests/Items/ThrowHandler.cs"));
        StringAssert.Contains("if (ItemRequestRules.ThrowTooSoon(bazooka ? bazookaInterval : searchInterval, readyMap, request, cooldown)) return RejectThrow(request, ThrowReject.Cooldown);", thrower);
        StringAssert.Contains("if (request.Stamp != 0) (bazooka ? bazookaInterval : searchInterval).Record(actor, ItemRequestRules.ThrowStamp(request));", thrower);
        StringAssert.Contains("Host.RecordToolThrow(request);", thrower);
    }
}
