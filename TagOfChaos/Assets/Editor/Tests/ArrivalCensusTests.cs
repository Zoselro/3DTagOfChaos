using System.Collections.Generic;
using NUnit.Framework;
using TagOfChaos.Networking;

// Request1127 5부: 맵 도착 인원 세기 — 나 = 내 화면의 사실, 남 = 직접 알림 → 공유 상태.
public class ArrivalCensusTests
{
    private const string Map = "Map";
    private const string Lobby = "GameLobbyScene";

    private sealed class FakeArrivalView : IArrivalView
    {
        public readonly List<int> SlotList = new List<int>();
        public readonly Dictionary<int, string> Shared = new Dictionary<int, string>();
        public readonly Dictionary<int, string> Hints = new Dictionary<int, string>();
        public int Local = 2;
        public string Settled;

        public IEnumerable<int> Slots => SlotList;
        public int LocalSlot => Local;
        public string LocalSettledScene => Settled;
        public string HintOf(int slot) => Hints.TryGetValue(slot, out string s) ? s : null;
        public string LoadedSceneOf(int slot) => Shared.TryGetValue(slot, out string s) ? s : null;
    }

    private static FakeArrivalView Room(int count, string sharedAll)
    {
        var view = new FakeArrivalView();
        for (int i = 1; i <= count; i++)
        {
            view.SlotList.Add(i);
            if (sharedAll != null) view.Shared[i] = sharedAll;
        }
        return view;
    }

    [Test]
    public void ClientArrivedBeforeHost_CountsSelf()   // 2026-11-27: 술래 방 주인(클라이언트) 화면 0/2
    {
        FakeArrivalView view = Room(2, Lobby);           // 방장이 로드 중이라 내 요청이 보류됨
        view.Settled = Map;
        ArrivalCount c = ArrivalCensus.Count(view, Map);
        Assert.AreEqual(1, c.Arrived);
        Assert.AreEqual(2, c.Total);
        Assert.IsFalse(c.Everyone);
    }

    [Test]
    public void FourPlayers_HostLoading_ThreeArrived()  // 사용자 질문: 방장 로딩 중, 술래 포함 3명 도착
    {
        FakeArrivalView view = Room(4, Lobby);
        view.Settled = Map;
        view.Hints[3] = Map;
        view.Hints[4] = Map;                             // 직접 알림은 도착했다
        ArrivalCount c = ArrivalCensus.Count(view, Map);
        Assert.AreEqual(3, c.Arrived);
        Assert.AreEqual(4, c.Total);
    }

    [Test]
    public void LocalStillLoading_UsesSharedValue()
    {
        FakeArrivalView view = Room(2, Lobby);
        view.Settled = null;
        Assert.AreEqual(0, ArrivalCensus.Count(view, Map).Arrived);
        view.Shared[2] = Map;
        Assert.AreEqual(1, ArrivalCensus.Count(view, Map).Arrived);
    }

    [Test]
    public void HintWinsOverStaleShared()
    {
        FakeArrivalView view = Room(2, null);
        view.Settled = Map;
        view.Shared[1] = Map;                            // 지난 판의 옛 값
        view.Hints[1] = Lobby;                           // 그 사람은 대기실로 돌아왔다고 직접 알림
        Assert.AreEqual(1, ArrivalCensus.Count(view, Map).Arrived, "only me");
    }

    [Test]
    public void NoHint_FallsBackToShared()             // Photon·늦게 들어와 알림을 못 받은 사람
    {
        FakeArrivalView view = Room(3, Map);
        view.Settled = Map;
        ArrivalCount c = ArrivalCensus.Count(view, Map);
        Assert.AreEqual(3, c.Arrived);
        Assert.IsTrue(c.Everyone);
    }

    [Test]
    public void LocalTruthWinsOverStaleShared()
    {
        FakeArrivalView view = Room(2, Map);
        view.Settled = Lobby;                            // 나는 대기실인데 공유 상태에는 옛 맵 값
        Assert.AreEqual(1, ArrivalCensus.Count(view, Map).Arrived, "the other one only");
    }

    [Test]
    public void ConfirmedSelf_NotCountedTwice()
    {
        FakeArrivalView view = Room(2, Map);
        view.Settled = Map;
        view.Hints[2] = Map;                             // 내 칸에 알림이 있어도(있을 수 없지만) 한 번만
        Assert.AreEqual(2, ArrivalCensus.Count(view, Map).Arrived);
        Assert.AreEqual(2, ArrivalCensus.Count(view, Map).Total);
    }

    [Test]
    public void EmptyMapOrView_IsZero()
    {
        Assert.AreEqual(0, ArrivalCensus.Count(null, Map).Total);
        Assert.AreEqual(0, ArrivalCensus.Count(Room(2, Map), null).Total);
    }
}

// Request1127 5부 D안: 참가자끼리 직접 보내는 도착 알림.
public class ArrivalHintTests
{
    private static readonly PlayerId Me = new PlayerId(2);
    private static readonly PlayerId Three = new PlayerId(3);

    // 보낸 것을 기록하는 가짜 메신저
    private sealed class FakeMessenger : INetMessenger
    {
        public readonly List<string> Sent = new List<string>();
        public readonly List<NetTarget> Targets = new List<NetTarget>();
        public int Registered;

        public void Send(NetTarget to, byte code, NetWriter payload, NetChannel channel)
        {
            Assert.AreEqual(NetEventCodes.ArrivalHint, code);
            Assert.AreEqual(NetChannel.Reliable, channel);
            var reader = new NetReader(payload.Buffer, 0, payload.Length);
            Sent.Add(reader.ReadString());
            Targets.Add(to);
        }

        public void Register(byte code, IMessageHandler handler) => Registered++;
        public void Unregister(byte code, IMessageHandler handler) => Registered--;
    }

    private static void Deliver(IMessageHandler handler, PlayerId from, string scene, bool isLocal = false)
    {
        var w = new NetWriter(128);
        new ArrivalHintMessage { Scene = scene }.Write(w);
        handler.Handle(new MessageContext(from, false, isLocal, NetEventCodes.ArrivalHint), new NetReader(w.Buffer, 0, w.Length));
    }

    [Test]
    public void Announce_SameSceneOnce()
    {
        var m = new FakeMessenger();
        var hints = new PeerArrivalHints(m);
        hints.Announce("Map");
        hints.Announce("Map");
        Assert.AreEqual(1, m.Sent.Count);
        Assert.AreEqual(NetTarget.Others, m.Targets[0], "straight to the other players, not through the host");
        hints.Announce("GameLobbyScene");
        Assert.AreEqual(2, m.Sent.Count);
        hints.Reset();
        hints.Announce("GameLobbyScene");
        Assert.AreEqual(3, m.Sent.Count, "after a reset the same scene goes out again");
        CollectionAssert.AreEqual(new[] { "Map", "GameLobbyScene", "GameLobbyScene" }, m.Sent);
    }

    [Test]
    public void Accept_OnlySenderOwnEntry()
    {
        var hints = new PeerArrivalHints(new FakeMessenger());
        Deliver(hints, Three, "Map");
        Assert.IsTrue(hints.TryGet(Three, out string s));
        Assert.AreEqual("Map", s);
        Assert.IsFalse(hints.TryGet(Me, out _), "nobody can write someone else's arrival");
        Assert.AreEqual(1, hints.Known);
    }

    [Test]
    public void Reject_LocalEmptyTooLongUnknown()
    {
        var hints = new PeerArrivalHints(new FakeMessenger());
        Deliver(hints, Me, "Map", isLocal: true);
        Deliver(hints, Three, string.Empty);
        Deliver(hints, Three, new string('x', ArrivalHintMessage.MaxSceneLength + 1));
        Deliver(hints, PlayerId.None, "Map");
        Assert.AreEqual(0, hints.Known);
        Assert.AreEqual(4, hints.Rejected);
    }

    [Test]
    public void Forget_And_Reset()
    {
        var hints = new PeerArrivalHints(new FakeMessenger());
        Deliver(hints, Three, "Map");
        Deliver(hints, new PlayerId(4), "Map");
        hints.Forget(Three);
        Assert.IsFalse(hints.TryGet(Three, out _));
        Assert.AreEqual(1, hints.Known);
        hints.Reset();
        Assert.AreEqual(0, hints.Known);
    }

    [Test]
    public void Factory_ByCapability()
    {
        var m = new FakeMessenger();
        Assert.AreSame(NoArrivalHints.Instance, ArrivalHintService.Create(NetCapabilities.ServerHeldState | NetCapabilities.RegionSelect, m));
        Assert.IsInstanceOf<PeerArrivalHints>(ArrivalHintService.Create(NetCapabilities.FriendInvite, m));
        Assert.IsInstanceOf<PeerArrivalHints>(ArrivalHintService.Create(NetCapabilities.MultiWindowSameAccount, m));
    }

    [Test]
    public void NullObject_DoesNothing()
    {
        IArrivalHints none = NoArrivalHints.Instance;
        none.Announce("Map");
        none.Reset();
        none.Forget(Three);
        Assert.IsFalse(none.TryGet(Three, out string s));
        Assert.IsNull(s);
    }

    [Test]
    public void Capabilities_ServerHeldStateNotOnLocal()
    {
        using (var local = new LocalBackend())
            Assert.AreEqual(0, (int)(local.Capabilities & NetCapabilities.ServerHeldState));
    }
}
