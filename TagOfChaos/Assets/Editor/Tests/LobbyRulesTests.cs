using System.Collections.Generic;
using NUnit.Framework;
using TagOfChaos.Networking;

// Request1127: 서버 없는 로비(Steam) 판단 규칙 시험 — Steam 없이 가짜 로비로 돌린다.
public class LobbyRulesTests
{
    private const ulong Lobby = 109775240000000001UL;
    private const ulong Host = 76561198000000011UL;
    private const ulong Me = 76561198000000022UL;
    private const ulong Other = 76561198000000033UL;

    // 가짜 로비 — Steam이 이 PC에 둔 사본처럼 값을 직접 바꿔 가며 시험한다
    private sealed class FakeLobbyApi : ILobbyApi
    {
        public ulong LocalId;
        public ulong Owner;
        public readonly List<ulong> MemberList = new List<ulong>();
        public readonly Dictionary<string, string> Data = new Dictionary<string, string>();
        public readonly List<ulong> Left = new List<ulong>();
        public int Writes;
        public int DataRequests;

        public ulong Local => LocalId;
        public ulong OwnerOf(ulong lobby) => Owner;
        public void ReadMembers(ulong lobby, List<ulong> into) { into.Clear(); into.AddRange(MemberList); }
        public string GetData(ulong lobby, string key) => Data.TryGetValue(key, out string v) ? v : string.Empty;
        public bool SetData(ulong lobby, string key, string value) { Data[key] = value; Writes++; return true; }
        public void RequestData(ulong lobby) => DataRequests++;
        public void Leave(ulong lobby) => Left.Add(lobby);
    }

    private static LobbyView View(ulong owner, string slots, params ulong[] members) => new LobbyView(Lobby, Me, owner, members, slots);

    [SetUp]
    public void QuietTrace() => LobbyTrace.Enabled = false;

    [TearDown]
    public void RestoreTrace() => LobbyTrace.Enabled = true;

    // ---------------- SlotTable ----------------

    [Test]
    public void SlotTable_AssignsInOrder_AndNeverReusesNumbers()
    {
        var table = new SlotTable();
        Assert.IsTrue(table.Assign(View(Host, null, Host, Me)));
        Assert.AreEqual(1, table.SlotOf(Host));
        Assert.AreEqual(2, table.SlotOf(Me));
        Assert.IsTrue(table.Forget(Me));
        Assert.AreEqual(0, table.SlotOf(Me));
        Assert.IsTrue(table.Assign(View(Host, null, Host, Other)));
        Assert.AreEqual(3, table.SlotOf(Other), "a freed number is not given again");
        Assert.IsFalse(table.Assign(View(Host, null, Host, Other)), "nothing new — no write");
    }

    [Test]
    public void SlotTable_LoadReplacesWholeTable_IncludingRemovedRows()
    {
        var host = new SlotTable();
        host.Assign(View(Host, null, Host, Me, Other));
        var guest = new SlotTable();
        Assert.IsTrue(guest.Load(host.Text));
        Assert.AreEqual(3, guest.SlotOf(Other));
        host.Forget(Other);
        Assert.IsTrue(guest.Load(host.Text));
        Assert.AreEqual(0, guest.SlotOf(Other), "a row the host removed disappears for guests too (old ReadSlots only added)");
        Assert.AreEqual(Me, guest.IdOf(2));
        Assert.AreEqual(4, guest.Next, "next number travels with the text");
        Assert.IsFalse(guest.Load(host.Text), "same text — no change");
    }

    [Test]
    public void SlotTable_SkipsBrokenPairs()
    {
        var table = new SlotTable();
        table.Load("#=5;abc=2;" + Host + "=1;" + Me + "=0;=3;" + Other + "=1;");
        Assert.AreEqual(1, table.SlotOf(Host));
        Assert.AreEqual(0, table.SlotOf(Me));
        Assert.AreEqual(0, table.SlotOf(Other), "duplicate number keeps the first row");
        Assert.AreEqual(5, table.Next);
    }

    [Test]
    public void SlotTable_PruneKeepsAnnouncedLeavers()
    {
        var table = new SlotTable();
        table.Assign(View(Host, null, Host, Me, Other));
        var keep = new HashSet<ulong> { Other };
        Assert.IsTrue(table.Prune(View(Me, null, Me), keep));
        Assert.AreEqual(0, table.SlotOf(Host));
        Assert.AreEqual(3, table.SlotOf(Other));
        Assert.AreEqual(2, table.SlotOf(Me));
    }

    // ---------------- HostTracker ----------------

    [Test]
    public void HostTracker_TrustsOnlyAnOwnerWhoIsAMember()
    {
        var tracker = new HostTracker();
        Assert.IsFalse(tracker.Update(View(0, null, Host, Me), out _), "unknown owner");
        Assert.IsFalse(tracker.Update(View(Other, null, Host, Me), out _), "owner outside the member list");
        Assert.IsTrue(tracker.Update(View(Host, null, Host, Me), out ulong previous));
        Assert.AreEqual(0UL, previous);
        Assert.IsFalse(tracker.Update(View(Host, null, Host, Me), out _), "same owner reported once");
        Assert.IsTrue(tracker.Update(View(Me, null, Host, Me), out previous), "a real handover to me is accepted");
        Assert.AreEqual(Host, previous);
        Assert.AreEqual(Me, tracker.Confirmed);
    }

    // ---------------- JoinGate ----------------

    [Test]
    public void JoinGate_WaitsForAFullCopyAndMySlot()
    {
        var gate = new JoinGate();
        gate.Begin(0);
        Assert.AreEqual(JoinVerdict.Waiting, gate.Evaluate(View(Me, null, Me), 0, 0.1), "the PC1 case: owner = me, members = me");
        StringAssert.Contains("stale", gate.LastMissing);
        Assert.AreEqual(JoinVerdict.Waiting, gate.Evaluate(View(Host, null, Me), 0, 0.2));
        StringAssert.Contains("owner not in members", gate.LastMissing);
        Assert.AreEqual(JoinVerdict.Waiting, gate.Evaluate(View(Host, null, Host, Me), 0, 0.3));
        StringAssert.Contains("slot", gate.LastMissing);
        Assert.AreEqual(JoinVerdict.Ready, gate.Evaluate(View(Host, null, Host, Me), 2, 0.4));
        Assert.IsFalse(gate.Active);
    }

    [Test]
    public void JoinGate_FailsAfterTheTimeout()
    {
        var gate = new JoinGate();
        gate.Begin(5);
        Assert.AreEqual(JoinVerdict.Waiting, gate.Evaluate(View(0, null, Me), 0, 5 + JoinGate.TimeoutSeconds - 0.01));
        Assert.AreEqual(JoinVerdict.Failed, gate.Evaluate(View(0, null, Me), 0, 5 + JoinGate.TimeoutSeconds));
        Assert.AreEqual("owner unknown", gate.LastMissing);
    }

    // ---------------- LobbyHeartbeat ----------------

    [Test]
    public void Heartbeat_WritesEveryIntervalAndGoesStale()
    {
        var hb = new LobbyHeartbeat();
        Assert.IsTrue(hb.Due(1000));
        Assert.IsFalse(hb.Due(1000 + LobbyHeartbeat.IntervalSeconds - 1));
        Assert.IsTrue(hb.Due(1000 + LobbyHeartbeat.IntervalSeconds));
        Assert.IsFalse(LobbyHeartbeat.IsStale(1000, 1000 + LobbyHeartbeat.StaleSeconds));
        Assert.IsTrue(LobbyHeartbeat.IsStale(1000, 1000 + LobbyHeartbeat.StaleSeconds + 1));
        Assert.AreEqual(1234L, LobbyHeartbeat.Parse(LobbyHeartbeat.Format(1234)));
        Assert.AreEqual(0L, LobbyHeartbeat.Parse("x"));
    }

    // ---------------- LobbyMembership ----------------

    private static (LobbyMembership m, FakeLobbyApi api, List<string> log) Membership(ulong local)
    {
        var api = new FakeLobbyApi { LocalId = local };
        var m = new LobbyMembership(api);
        var log = new List<string>();
        m.Ready += () => log.Add("ready");
        m.Failed += r => log.Add("failed");
        m.MemberJoined += id => log.Add("joined " + id);
        m.MemberLeft += id => log.Add("left " + id + " slot " + m.Slots.SlotOf(id));
        m.HostChanged += (a, b) => log.Add("host " + b);
        return (m, api, log);
    }

    [Test]
    public void Membership_UnrequestedEntryIsLeftAtOnce()
    {
        var (m, api, log) = Membership(Host);
        m.OnEntered(Lobby, 0);              // 나간 뒤 늦게 온 입장 알림(R5 — 방장 로그 9번 줄)
        CollectionAssert.AreEqual(new[] { Lobby }, api.Left);
        Assert.AreEqual(LobbyPhase.None, m.Phase);
        Assert.IsEmpty(log);

        m.ExpectJoin(Lobby + 1);
        m.OnEntered(Lobby, 0);              // 다른 로비
        Assert.AreEqual(2, api.Left.Count);
        Assert.AreEqual(LobbyPhase.Joining, m.Phase);
    }

    [Test]
    public void Membership_CreatorIsHostAtOnce_AndWritesSlotsOwnerAndHeartbeat()
    {
        var (m, api, log) = Membership(Host);
        api.MemberList.Add(Host);
        api.Owner = 0;                      // 사본이 아직 주인을 모른다 — 만든 사람은 기다리지 않는다
        m.ExpectCreate();
        m.OnEntered(Lobby, 0);
        CollectionAssert.AreEqual(new[] { "ready" }, log);
        Assert.IsTrue(m.IsHost);
        Assert.AreEqual(1, m.Slots.SlotOf(Host));
        Assert.AreEqual(Host.ToString(), api.Data[LobbyKeys.Owner]);
        Assert.IsTrue(api.Data.ContainsKey(LobbyKeys.Heartbeat));
        Assert.IsTrue(api.Data[LobbyKeys.Slots].Contains(Host + "=1"));
    }

    [Test]
    public void Membership_CreatedResultAfterCancelIsLeft()
    {
        var (m, api, _) = Membership(Host);
        m.ExpectCreate();
        m.CancelRequest();
        Assert.IsFalse(m.AcceptCreated(Lobby));
        CollectionAssert.AreEqual(new[] { Lobby }, api.Left);
    }

    [Test]
    public void Membership_JoinerWaitsForTheHostsSlot_ThenReadyOnce()
    {
        var (m, api, log) = Membership(Me);
        m.ExpectJoin(Lobby);
        api.MemberList.Add(Me);             // PC1 로그: 들어간 순간 사본 = 나 혼자, 주인 = 나
        api.Owner = Me;
        m.OnEntered(Lobby, 0);
        Assert.AreEqual(LobbyPhase.Confirming, m.Phase);
        Assert.AreEqual(1, api.DataRequests, "asks Steam for a fresh copy");
        Assert.IsFalse(m.InRoom);
        Assert.IsFalse(m.IsHost, "never a host from a stale copy");

        api.MemberList.Insert(0, Host);
        api.Owner = Host;
        m.Refresh(0.2);
        Assert.IsEmpty(log, "still no slot from the host");
        Assert.IsTrue(m.AcceptsFrom(Host), "messages from the host are kept while confirming");
        Assert.IsFalse(m.AcceptsFrom(Other));

        api.Data[LobbyKeys.Slots] = "#=3;" + Host + "=1;" + Me + "=2;";
        m.Refresh(0.4);
        CollectionAssert.AreEqual(new[] { "ready" }, log, "existing members are not announced as joined");
        Assert.IsTrue(m.InRoom);
        Assert.AreEqual(Host, m.Host);
        Assert.AreEqual(2, m.Slots.SlotOf(Me));
        m.Refresh(0.6);
        Assert.AreEqual(1, log.Count);
    }

    [Test]
    public void Membership_JoinFailsWhenTheHostNeverConfirms()
    {
        var (m, api, log) = Membership(Me);
        m.ExpectJoin(Lobby);
        api.MemberList.Add(Me);
        api.Owner = Me;
        m.OnEntered(Lobby, 0);
        m.Refresh(JoinGate.TimeoutSeconds + 0.1);
        CollectionAssert.AreEqual(new[] { "failed" }, log);
        CollectionAssert.AreEqual(new[] { Lobby }, api.Left);
        Assert.AreEqual(LobbyPhase.None, m.Phase);
    }

    [Test]
    public void Membership_HostAnnouncesJoinAfterSlot_AndLeaveBeforeForgetting()
    {
        var (m, api, log) = Membership(Host);
        api.MemberList.Add(Host);
        m.ExpectCreate();
        m.OnEntered(Lobby, 0);
        log.Clear();

        api.MemberList.Add(Other);
        m.Refresh(1);
        CollectionAssert.AreEqual(new[] { "joined " + Other }, log);
        Assert.AreEqual(2, m.Slots.SlotOf(Other), "the slot exists before the joined event");

        api.MemberList.Remove(Other);
        m.Refresh(2);
        Assert.AreEqual("left " + Other + " slot 2", log[1], "left is raised while the slot still exists");
        Assert.AreEqual(0, m.Slots.SlotOf(Other));
        Assert.IsFalse(api.Data[LobbyKeys.Slots].Contains(Other.ToString()));
    }

    [Test]
    public void Membership_GuestWaitsForSlotBeforeAnnouncing_ThenAnnouncesLateAnyway()
    {
        var (m, api, log) = Membership(Me);
        m.ExpectJoin(Lobby);
        api.MemberList.AddRange(new[] { Host, Me });
        api.Owner = Host;
        api.Data[LobbyKeys.Slots] = "#=3;" + Host + "=1;" + Me + "=2;";
        m.OnEntered(Lobby, 0);
        log.Clear();

        api.MemberList.Add(Other);
        m.Refresh(1);
        Assert.IsEmpty(log, "no slot from the host yet");
        api.Data[LobbyKeys.Slots] = "#=4;" + Host + "=1;" + Me + "=2;" + Other + "=3;";
        m.Refresh(1.5);
        CollectionAssert.AreEqual(new[] { "joined " + Other }, log);

        const ulong Fourth = 76561198000000044UL;
        api.MemberList.Add(Fourth);
        m.Refresh(2);
        m.Refresh(2 + LobbyMembership.LateSlotSeconds);
        Assert.AreEqual("joined " + Fourth, log[1], "announced without a slot after the grace time");
    }

    [Test]
    public void Membership_HostLeaves_GuestTakesOverAndKeepsNumbering()
    {
        var (m, api, log) = Membership(Me);
        m.ExpectJoin(Lobby);
        api.MemberList.AddRange(new[] { Host, Me, Other });
        api.Owner = Host;
        api.Data[LobbyKeys.Slots] = "#=4;" + Host + "=1;" + Me + "=2;" + Other + "=3;";
        m.OnEntered(Lobby, 0);
        log.Clear();

        api.MemberList.Remove(Host);
        api.Owner = Me;
        m.Refresh(1);
        Assert.AreEqual("left " + Host + " slot 1", log[0]);
        Assert.AreEqual("host " + Me, log[1]);
        Assert.IsTrue(m.IsHost);
        Assert.AreEqual(0, m.Slots.SlotOf(Host), "the new host removes the leaver");
        Assert.AreEqual(4, m.Slots.Next, "numbering continues");
        Assert.AreEqual(Me.ToString(), api.Data[LobbyKeys.Owner]);
    }

    // ---------------- LobbyDirectory ----------------

    private static LobbyCandidate Candidate(string name, ulong owner = Host, int members = 1, string proto = "v029", long hb = 1000) =>
        new LobbyCandidate(name, name, proto, owner, members, 4, hb, true);

    [Test]
    public void Directory_HidesEmptySelfOwnedOtherVersionAndStaleLobbies()
    {
        var directory = new LobbyDirectory(NetModes.Steam);
        var raw = new List<LobbyCandidate>
        {
            Candidate("ok"),
            Candidate("empty", members: 0),
            Candidate("mine", owner: Me),
            Candidate("old build", proto: "v028"),
            Candidate("stale", hb: 1000 - LobbyHeartbeat.StaleSeconds - 30),
            Candidate("no heartbeat", hb: 0),
        };
        var output = new List<RoomListing>();
        directory.Build(raw, new LobbyFilterContext(Me, "v029", 1030), output);
        Assert.AreEqual(1, output.Count);
        Assert.AreEqual("ok", output[0].Name);
        Assert.AreEqual(5, directory.LastHidden);
        Assert.AreEqual(NetModes.Steam, output[0].NetMode);
    }

    [Test]
    public void Directory_UsesOnlyTheFiltersItIsGiven()
    {
        var directory = new LobbyDirectory(NetModes.Steam, new EmptyLobbyFilter());
        var output = new List<RoomListing>();
        directory.Build(new List<LobbyCandidate> { Candidate("mine", owner: Me, hb: 0) }, new LobbyFilterContext(Me, "v029", 5000), output);
        Assert.AreEqual(1, output.Count);
    }

    [Test]
    public void Directory_CountsHiddenLobbiesPerFilter()
    {
        var directory = new LobbyDirectory(NetModes.Steam);
        var raw = new List<LobbyCandidate> { Candidate("ok"), Candidate("empty", members: 0), Candidate("mine", owner: Me), Candidate("mine2", owner: Me) };
        directory.Build(raw, new LobbyFilterContext(Me, "v029", 1030), new List<RoomListing>());
        Assert.AreEqual(4, directory.FilterCount);
        Assert.AreEqual(1, directory.LastHiddenBy(0));
        Assert.AreEqual(2, directory.LastHiddenBy(1));
        Assert.AreEqual(0, directory.LastHiddenBy(2));
        directory.Build(new List<LobbyCandidate>(), new LobbyFilterContext(Me, "v029", 1030), new List<RoomListing>());
        Assert.AreEqual(0, directory.LastHiddenBy(1));
    }

    // ---------------- Request1202 #4 방을 나온 직후 0건이면 다시 묻기 ----------------

    [Test]
    public void ListRetry_ZeroRightAfterLeaving_Retries()
    {
        Assert.IsTrue(LobbyListRetryRules.ShouldRetry(0, 1.0, 0, LobbyListReason.Browse));
        Assert.IsTrue(LobbyListRetryRules.ShouldRetry(0, 5.0, 2, LobbyListReason.Retry));
    }

    [Test]
    public void ListRetry_NotWhenRoomsAreShownOrLongAfterLeavingOrNeverLeftOrQuickJoin()
    {
        Assert.IsFalse(LobbyListRetryRules.ShouldRetry(1, 1.0, 0, LobbyListReason.Browse));
        Assert.IsFalse(LobbyListRetryRules.ShouldRetry(0, LobbyListRetryRules.Window + 0.1, 0, LobbyListReason.Browse));
        Assert.IsFalse(LobbyListRetryRules.ShouldRetry(0, -1.0, 0, LobbyListReason.Browse));
        Assert.IsFalse(LobbyListRetryRules.ShouldRetry(0, 1.0, 0, LobbyListReason.QuickJoin));
    }

    [Test]
    public void ListRetry_StopsAfterThreeRetries()
    {
        var retry = new LobbyListRetry();
        retry.MarkLeft(0.0);
        double now = 0.5;
        int requests = 0;
        retry.MarkRequested(now);
        for (int step = 0; step < 10; step++)
        {
            now += 0.5;
            if (!retry.OnResult(0, requests == 0 ? LobbyListReason.Browse : LobbyListReason.Retry, now)) break;
            Assert.IsFalse(retry.TakeDue(now + LobbyListRetryRules.Interval - 0.1), "waits the interval");
            now += LobbyListRetryRules.Interval;
            Assert.IsTrue(retry.TakeDue(now));
            Assert.IsFalse(retry.TakeDue(now), "fires once");
            retry.MarkRequested(now);
            requests++;
        }
        Assert.AreEqual(LobbyListRetryRules.MaxRetries, requests);
        Assert.AreEqual(LobbyListRetryRules.MaxRetries, retry.RetriesDone);
    }

    [Test]
    public void ListRetry_WaitsForTheRequestInFlight()
    {
        var retry = new LobbyListRetry();
        retry.MarkLeft(0.0);
        Assert.IsTrue(retry.OnResult(0, LobbyListReason.Browse, 1.0));
        retry.MarkRequested(2.0);                 // a browse request is in flight
        Assert.IsFalse(retry.TakeDue(3.5));       // do not overwrite its result
        Assert.IsTrue(retry.OnResult(0, LobbyListReason.Browse, 4.0));
        Assert.IsTrue(retry.TakeDue(6.0));
    }

    [Test]
    public void ListRetry_NewLeaveResetsTheCount()
    {
        var retry = new LobbyListRetry();
        retry.MarkLeft(0.0);
        Assert.IsTrue(retry.OnResult(0, LobbyListReason.Browse, 1.0));
        Assert.IsTrue(retry.TakeDue(3.0));
        Assert.AreEqual(1, retry.RetriesDone);
        retry.MarkLeft(100.0);
        Assert.AreEqual(0, retry.RetriesDone);
        Assert.IsFalse(retry.Scheduled);
        Assert.IsFalse(retry.OnResult(0, LobbyListReason.Browse, 120.0));
    }
}

// Request1127 R2: 방에 들어오면 방의 씬으로(EnterRoom) — 서버 없는 방식(Steam·Local)
public class SceneEnterRoomTests
{
    private sealed class FakeLoader : ISceneLoader
    {
        public string Active = "LobbyScene";
        public string Loading;
        public int Begins;
        public string ActiveScene => Active;
        public bool IsDone => Loading == null;
        public float Progress => Loading == null ? 1f : 0.5f;
        public bool Begin(string sceneName) { Loading = sceneName; Begins++; return true; }
        public void Finish() { Active = Loading; Loading = null; }
    }

    private readonly List<LocalBackend> peers = new List<LocalBackend>();

    [TearDown]
    public void Close()
    {
        foreach (LocalBackend p in peers) p.Dispose();
        peers.Clear();
    }

    private (LocalBackend net, ReplicatedSceneSync sync, FakeLoader loader) Peer(LocalHub hub, bool create)
    {
        var p = new LocalBackend(hub);
        var loader = new FakeLoader();
        var sync = new ReplicatedSceneSync(p, loader);
        if (create) p.CreateRoom(new RoomSpec { Name = "enter" });
        else p.JoinRoom("enter");
        peers.Add(p);
        return (p, sync, loader);
    }

    [Test]
    public void Host_RecordsTheRoomSceneInStateAndLobbyData()
    {
        var hub = new LocalHub();
        var host = Peer(hub, true);
        host.sync.EnterRoom("GameLobbyScene");
        Assert.AreEqual("GameLobbyScene", host.loader.Loading);
        Assert.AreEqual("GameLobbyScene", host.net.GetLobbyValue(ReplicatedSceneSync.RoomSceneKey));
        Assert.IsTrue(host.net.State.TryGetRoom(ReplicatedSceneSync.RoomSceneKey, out object v) && (string)v == "GameLobbyScene");
    }

    [Test]
    public void Guest_FollowsFromLobbyData_HoldingMessagesUntilTheSceneOpens()
    {
        var hub = new LocalHub();
        var host = Peer(hub, true);
        host.sync.EnterRoom("GameLobbyScene");
        host.loader.Finish();
        var guest = Peer(hub, false);
        var got = new List<int>();
        guest.net.Register(42, new DelegateHandler((in MessageContext c, NetReader r) => got.Add(r.ReadInt())));

        guest.sync.EnterRoom("GameLobbyScene");
        Assert.AreEqual("GameLobbyScene", guest.loader.Loading, "the guest loads the host's scene, not by player count");
        Assert.IsTrue(guest.net.Holding);

        var w = new NetWriter(8); w.WriteInt(9);
        host.net.Send(NetTarget.Others, 42, w, NetChannel.Reliable);
        for (int i = 0; i < 4; i++) { host.net.Tick(); guest.net.Tick(); guest.sync.Tick(); }
        Assert.IsEmpty(got, "the old 'No target for object' drop: held until the scene opens");

        guest.loader.Finish();
        for (int i = 0; i < 4; i++) { host.net.Tick(); guest.net.Tick(); guest.sync.Tick(); }
        Assert.IsFalse(guest.net.Holding);
        CollectionAssert.AreEqual(new[] { 9 }, got);
    }

    [Test]
    public void Guest_WithoutARoomScene_ReleasesTheHoldAfterTheTimeout()
    {
        var hub = new LocalHub();
        Peer(hub, true);                    // 방장이 씬을 아직 정하지 않았다
        var guest = Peer(hub, false);
        guest.sync.EnterRoom("GameLobbyScene");
        Assert.IsTrue(guest.sync.AwaitingRoomScene);
        Assert.IsTrue(guest.net.Holding);
        Assert.IsNull(guest.loader.Loading);
        guest.net.LeaveRoom();              // 방을 나가면 기다림도 끝난다
        guest.sync.Tick();
        Assert.IsFalse(guest.sync.AwaitingRoomScene);
        Assert.IsFalse(guest.net.Holding);
    }

    [Test]
    public void Guest_AlreadyInTheRoomScene_DoesNotReload()
    {
        var hub = new LocalHub();
        var host = Peer(hub, true);
        host.sync.EnterRoom("GameLobbyScene");
        host.loader.Finish();
        var guest = Peer(hub, false);
        guest.loader.Active = "GameLobbyScene";
        guest.sync.EnterRoom("GameLobbyScene");
        Assert.AreEqual(0, guest.loader.Begins);
        Assert.IsFalse(guest.net.Holding);
    }
}
