using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TagOfChaos.Networking;
using UnityEngine;
using UnityEngine.TestTools;

// §115 S0 감싸는 층 시험: 값 타입·바이트 읽기/쓰기·분배기·스위치·백엔드 계약.
public class NetLayerTests
{
    // ---------------- 값 타입 ----------------

    [Test]
    public void PlayerId_EqualityAndRoundTrip()
    {
        var a = new PlayerId(76561198000000001UL);
        var b = new PlayerId(76561198000000001UL);
        Assert.IsTrue(a == b && a.Equals(b) && a.GetHashCode() == b.GetHashCode());
        Assert.IsFalse(PlayerId.None.IsValid);
        Assert.IsTrue(a.IsValid);

        var w = new NetWriter();
        a.Write(w);
        Assert.AreEqual(a, PlayerId.Read(new NetReader(w.ToArray())));
    }

    [Test]
    public void NetTarget_FactoriesAreDistinct()
    {
        var p = new PlayerId(3);
        Assert.AreEqual(NetTarget.Kind.Host, NetTarget.Host.To);
        Assert.AreEqual(NetTarget.Kind.All, NetTarget.All.To);
        Assert.AreEqual(NetTarget.Kind.Others, NetTarget.Others.To);
        Assert.AreEqual(p, NetTarget.Only(p).Player);
        Assert.AreNotEqual(NetTarget.Host, NetTarget.All);
    }

    // ---------------- 바이트 읽기/쓰기 ----------------

    [Test]
    public void Writer_Reader_RoundTripAllTypes()
    {
        var w = new NetWriter(16); // 작게 시작해 늘어나는지도 본다
        w.WriteByte(250);
        w.WriteBool(true);
        w.WriteShort(-12345);
        w.WriteUShort(54321);
        w.WriteInt(int.MinValue);
        w.WriteUInt(uint.MaxValue);
        w.WriteLong(long.MinValue + 7);
        w.WriteULong(ulong.MaxValue - 3);
        w.WriteFloat(-3.25f);
        w.WriteDouble(12345.678901);
        w.WriteVector3(new Vector3(1.5f, -2f, 3.25f));
        w.WriteQuaternion(new Quaternion(0.1f, 0.2f, 0.3f, 0.9f));
        w.WriteString("cookie|42");
        w.WriteString(null);
        w.WriteBlob(new byte[] { 9, 8, 7 });
        w.WriteIntArray(new[] { 4, -5, 6 });

        var r = new NetReader(w.ToArray());
        Assert.AreEqual(250, r.ReadByte());
        Assert.IsTrue(r.ReadBool());
        Assert.AreEqual(-12345, r.ReadShort());
        Assert.AreEqual(54321, r.ReadUShort());
        Assert.AreEqual(int.MinValue, r.ReadInt());
        Assert.AreEqual(uint.MaxValue, r.ReadUInt());
        Assert.AreEqual(long.MinValue + 7, r.ReadLong());
        Assert.AreEqual(ulong.MaxValue - 3, r.ReadULong());
        Assert.AreEqual(-3.25f, r.ReadFloat());
        Assert.AreEqual(12345.678901, r.ReadDouble());
        Assert.AreEqual(new Vector3(1.5f, -2f, 3.25f), r.ReadVector3());
        Assert.AreEqual(new Quaternion(0.1f, 0.2f, 0.3f, 0.9f), r.ReadQuaternion());
        Assert.AreEqual("cookie|42", r.ReadString());
        Assert.AreEqual(string.Empty, r.ReadString());
        CollectionAssert.AreEqual(new byte[] { 9, 8, 7 }, r.ReadBlob());
        CollectionAssert.AreEqual(new[] { 4, -5, 6 }, r.ReadIntArray());
        Assert.AreEqual(0, r.Remaining);
    }

    [Test]
    public void Reader_ThrowsOnTruncatedData()
    {
        var r = new NetReader(new byte[] { 1, 2, 3 });
        Assert.Throws<NetReadException>(() => r.ReadInt());
        var bad = new NetWriter();
        bad.WriteInt(1000000); // 배열 길이만 크고 내용 없음
        Assert.Throws<NetReadException>(() => new NetReader(bad.ToArray()).ReadIntArray());
    }

    [Test]
    public void ObjectCodec_KeepsPhotonStyleTypes()
    {
        var payload = new object[] { (byte)3, 7, -2L, 1.5f, 2.25, true, "door|1", new Vector3(1, 2, 3), new Quaternion(0, 0, 0, 1),
                                     new[] { 4, 5 }, new byte[] { 9 }, new[] { "a", "b" }, new float[] { 0.5f }, null, new object[] { (short)6, "x" } };
        var w = new NetWriter();
        NetObjectCodec.Write(w, payload);
        var back = (object[])NetObjectCodec.Read(new NetReader(w.ToArray()));
        Assert.AreEqual(payload.Length, back.Length);
        Assert.IsInstanceOf<byte>(back[0]);
        Assert.IsInstanceOf<int>(back[1]);
        Assert.IsInstanceOf<long>(back[2]);
        Assert.AreEqual(1.5f, back[3]);
        Assert.AreEqual(2.25, back[4]);
        Assert.AreEqual(true, back[5]);
        Assert.AreEqual("door|1", back[6]);
        Assert.AreEqual(new Vector3(1, 2, 3), back[7]);
        CollectionAssert.AreEqual(new[] { 4, 5 }, (int[])back[9]);
        CollectionAssert.AreEqual(new byte[] { 9 }, (byte[])back[10]);
        CollectionAssert.AreEqual(new[] { "a", "b" }, (string[])back[11]);
        Assert.IsNull(back[13]);
        Assert.IsInstanceOf<short>(((object[])back[14])[0]);
        Assert.Throws<System.ArgumentException>(() => NetObjectCodec.Write(new NetWriter(), new System.Collections.Generic.List<int>()));
    }

    [Test]
    public void ObjectCodec_RejectsForgedLength()
    {
        var w = new NetWriter();
        w.WriteByte(24);        // ObjectArray
        w.WriteInt(1 << 20);    // 남은 바이트보다 훨씬 긴 길이
        Assert.Throws<NetReadException>(() => NetObjectCodec.Read(new NetReader(w.ToArray())));
    }

    // ---------------- 분배기 ----------------

    [Test]
    public void Router_EachHandlerReadsFromStart_AndBadHandlerDoesNotStopOthers()
    {
        var router = new MessageRouter();
        var seen = new List<int>();
        router.Add(7, new DelegateHandler((in MessageContext c, NetReader b) => seen.Add(b.ReadInt())));
        router.Add(7, new DelegateHandler((in MessageContext c, NetReader b) => { b.ReadInt(); b.ReadInt(); })); // 깨진 읽기
        router.Add(7, new DelegateHandler((in MessageContext c, NetReader b) => seen.Add(b.ReadInt() * 10)));

        var w = new NetWriter();
        w.WriteInt(5);
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Dropped malformed message 7"));
        int handled = router.Dispatch(7, new MessageContext(new PlayerId(1), true, false), new NetReader(w.ToArray()));
        Assert.AreEqual(3, handled);
        CollectionAssert.AreEqual(new[] { 5, 50 }, seen);
    }

    [Test]
    public void Router_HandlerCanRemoveItselfDuringDispatch()
    {
        var router = new MessageRouter();
        int calls = 0;
        IMessageHandler self = null;
        self = new DelegateHandler((in MessageContext c, NetReader b) => { calls++; router.Remove(9, self); });
        router.Add(9, self);
        router.Add(9, self); // 중복 등록은 무시
        Assert.AreEqual(1, router.CountFor(9));
        router.Dispatch(9, default, new NetReader(new byte[0]));
        router.Dispatch(9, default, new NetReader(new byte[0]));
        Assert.AreEqual(1, calls);
        Assert.AreEqual(0, router.CountFor(9));
    }

    // ---------------- 스위치 ----------------

    [Test]
    public void Factory_ArgumentBeatsEditorBeatsBuild()
    {
        Assert.AreEqual("steam", NetBackendFactory.ResolveMode(new[] { "game.exe", "-net", "Steam" }, "photon", "photon", out string s1));
        Assert.AreEqual(NetBackendFactory.SourceArgument, s1);
        Assert.AreEqual("local", NetBackendFactory.ResolveMode(new[] { "game.exe", "-net=local" }, "photon", "photon", out _));
        Assert.AreEqual("photon", NetBackendFactory.ResolveMode(new[] { "game.exe" }, "photon", "steam", out string s2));
        Assert.AreEqual(NetBackendFactory.SourceEditor, s2);
        Assert.AreEqual("steam", NetBackendFactory.ResolveMode(new[] { "game.exe" }, "", "steam", out string s3));
        Assert.AreEqual(NetBackendFactory.SourceBuild, s3);
        Assert.IsNull(NetBackendFactory.ReadArg(new[] { "game.exe", "-net" }));
    }

    [Test]
    public void Registry_HasLocalAlways_AndPhotonInPhotonBuilds()
    {
        Assert.IsTrue(NetBackendRegistry.IsAvailable(NetModes.Local));
#if NET_PHOTON
        Assert.IsTrue(NetBackendRegistry.IsAvailable(NetModes.Photon));
        Assert.AreEqual(NetModes.Photon, NetBackendFactory.BuildDefault);
#endif
        Assert.IsFalse(NetBackendRegistry.IsAvailable("nope"));
        Assert.IsFalse(NetBackendRegistry.TryCreate("nope", out _));
    }

    // ---------------- 어셈블리 경계(캡슐화) ----------------

    [Test]
    public void CoreAssembly_HasNoPhotonReference()
    {
        foreach (AssemblyName a in typeof(Net).Assembly.GetReferencedAssemblies())
            StringAssert.DoesNotContain("Photon", a.Name, "TagOfChaos.Net must not reference Photon");
        string asmdef = File.ReadAllText("Assets/02. Scripts/Net/Core/TagOfChaos.Net.asmdef");
        StringAssert.DoesNotContain("Photon", asmdef);
        StringAssert.DoesNotContain("Steam", asmdef);
    }

    // AgentPlan.md 4.5(12차 X-01): 게임 어셈블리는 PUN·Photon Voice를 참조하지 않는다 — Photon 전용 코드는 TagOfChaos.Photon(NET_PHOTON일 때만)에.
    [Test]
    public void GameAssembly_HasNoPhotonReference()
    {
        foreach (AssemblyName a in typeof(LobbyController).Assembly.GetReferencedAssemblies())
            StringAssert.DoesNotContain("Photon", a.Name, "TagOfChaos.Scripts must not reference Photon");
        StringAssert.DoesNotContain("Photon", File.ReadAllText("Assets/02. Scripts/TagOfChaos.Scripts.asmdef"));
        string photonOnly = File.ReadAllText("Assets/02. Scripts/PhotonOnly/TagOfChaos.Photon.asmdef");
        StringAssert.Contains("\"NET_PHOTON\"", photonOnly, "the Photon-only assembly is left out of release (Steam only) builds");
    }

#if NET_PHOTON
    [Test]
    public void PhotonEnvelope_DoesNotCollideWithGameEventCodes()
    {
        foreach (FieldInfo f in typeof(NetEventCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            if (f.FieldType == typeof(byte)) Assert.AreNotEqual(PhotonBackend.EnvelopeCode, (byte)f.GetValue(null), f.Name);
        Assert.Less(PhotonBackend.EnvelopeCode, 200, "PUN reserves event codes 200+");
    }

    // 에디터 정지 상태에서는 PUN 클라이언트가 없어 PhotonNetwork 값 자체를 읽을 수 없다(기존 코드와 같음).
    // 방장 여부·시계가 PhotonNetwork와 같은지는 Play Mode 검증에서 확인한다(§115.10 S0).
    [Test]
    public void PhotonBackend_DescribesItself()
    {
        using (var b = new PhotonBackend())
        {
            Assert.AreEqual(NetModes.Photon, b.Name);
            Assert.IsTrue((b.Capabilities & NetCapabilities.RegionSelect) != 0);
            Assert.IsTrue((b.Capabilities & NetCapabilities.ServerTimestamp) != 0);
            Assert.AreEqual(42, b.ToSlot(b.FromSlot(42)));
            Assert.IsFalse(b.FromSlot(0).IsValid);
        }
    }
#endif

    [Test]
    public void NetAuthority_DelegatesToNet()
    {
        var host = new LocalBackend(new LocalHub());
        host.CreateRoom(new RoomSpec { Name = "authority" });
        Net.Replace(host);
        try
        {
            Assert.AreEqual(NetModes.Local, Net.Mode);
            Assert.IsTrue(NetAuthority.IsAuthority);
            Assert.AreEqual(host.Time, NetAuthority.Time, 0.05);
            Assert.AreEqual(0f, NetAuthority.AgeOf(NetAuthority.Stamp), 0.05f);
            host.LeaveRoom();
            Assert.IsFalse(NetAuthority.IsAuthority);
        }
        finally
        {
            Net.Replace(null); // 다음에 쓸 때 스위치가 다시 고른다
        }
    }
}

// 모든 백엔드가 똑같이 지켜야 하는 약속(§115.6 계약 시험). Photon·Steam은 실제 방이 필요해 Play Mode·멀티 PC에서 같은 항목을 확인한다.
public abstract class NetBackendContractTests
{
    // peers[0]이 방을 만들고 나머지가 들어온다(먼저 들어온 사람이 방장)
    protected abstract INetBackend[] CreateRoomWith(int count);
    protected abstract void Pump(INetBackend[] peers);

    private INetBackend[] peers;

    [TearDown]
    public void Close()
    {
        if (peers == null) return;
        foreach (INetBackend p in peers) p.Dispose();
        peers = null;
    }

    private INetBackend[] Room(int count) => peers = CreateRoomWith(count);

    private static List<string> Listen(INetBackend peer, byte code, string name)
    {
        var log = new List<string>();
        peer.Register(code, new DelegateHandler((in MessageContext c, NetReader b) =>
            log.Add(name + ":" + b.ReadInt() + (c.FromHost ? ":host" : "") + (c.IsLocal ? ":self" : ""))));
        return log;
    }

    private static NetWriter Payload(int v)
    {
        var w = new NetWriter();
        w.WriteInt(v);
        return w;
    }

    [Test]
    public void FirstPeerIsHost_AndEveryoneAgrees()
    {
        INetBackend[] p = Room(3);
        Assert.IsTrue(p[0].IsHost);
        Assert.IsFalse(p[1].IsHost || p[2].IsHost);
        foreach (INetBackend x in p)
        {
            Assert.AreEqual(p[0].Local, x.Host);
            Assert.AreEqual(3, x.Players.Count);
        }
    }

    [Test]
    public void ReliableMessagesArriveInOrder()
    {
        INetBackend[] p = Room(2);
        List<string> got = Listen(p[1], 30, "b");
        for (int i = 0; i < 20; i++) p[0].Send(NetTarget.Others, 30, Payload(i), NetChannel.Reliable);
        Pump(p);
        Assert.AreEqual(20, got.Count);
        for (int i = 0; i < 20; i++) StringAssert.StartsWith("b:" + i + ":", got[i] + ":");
    }

    [Test]
    public void AllIncludesSelf_OthersExcludesSelf()
    {
        INetBackend[] p = Room(3);
        List<string> a = Listen(p[0], 31, "a");
        List<string> b = Listen(p[1], 31, "b");
        List<string> c = Listen(p[2], 31, "c");
        p[1].Send(NetTarget.All, 31, Payload(1), NetChannel.Reliable);
        p[1].Send(NetTarget.Others, 31, Payload(2), NetChannel.Reliable);
        Pump(p);
        CollectionAssert.AreEqual(new[] { "a:1", "a:2" }, a);
        CollectionAssert.AreEqual(new[] { "b:1:self" }, b);
        CollectionAssert.AreEqual(new[] { "c:1", "c:2" }, c);
    }

    [Test]
    public void HostTargetReachesOnlyHost_AndHostSendsToItselfLocally()
    {
        INetBackend[] p = Room(3);
        List<string> a = Listen(p[0], 32, "a");
        List<string> b = Listen(p[1], 32, "b");
        List<string> c = Listen(p[2], 32, "c");
        p[2].Send(NetTarget.Host, 32, Payload(7), NetChannel.Reliable);
        p[0].Send(NetTarget.Host, 32, Payload(8), NetChannel.Reliable);
        Pump(p);
        CollectionAssert.AreEquivalent(new[] { "a:7", "a:8:host:self" }, a);
        Assert.IsEmpty(b);
        Assert.IsEmpty(c);
    }

    [Test]
    public void PlayerTargetAndAuthenticSender()
    {
        INetBackend[] p = Room(3);
        PlayerId from = PlayerId.None;
        p[2].Register(33, new DelegateHandler((in MessageContext ctx, NetReader body) => from = ctx.From));
        List<string> b = Listen(p[1], 33, "b");
        p[0].Send(NetTarget.Only(p[2].Local), 33, Payload(1), NetChannel.Reliable);
        Pump(p);
        Assert.AreEqual(p[0].Local, from);
        Assert.IsEmpty(b);
    }

    [Test]
    public void HostLeaving_PromotesEarliestRemaining_OnceForEveryone()
    {
        INetBackend[] p = Room(3);
        var changes = new List<string>();
        p[1].HostChanged += (o, n) => changes.Add("b:" + n);
        p[2].HostChanged += (o, n) => changes.Add("c:" + n);
        PlayerId expected = p[1].Local;
        p[0].LeaveRoom();
        Pump(p);
        Assert.IsTrue(p[1].IsHost);
        Assert.AreEqual(expected, p[2].Host);
        CollectionAssert.AreEquivalent(new[] { "b:" + expected, "c:" + expected }, changes);
        Assert.AreEqual(2, p[2].Players.Count);
    }

    [Test]
    public void ContextCarriesMessageCode()
    {
        INetBackend[] p = Room(2);
        var codes = new List<byte>();
        var h = new DelegateHandler((in MessageContext c, NetReader b) => codes.Add(c.Code));
        p[1].Register(37, h);
        p[1].Register(38, h);
        p[0].Send(NetTarget.Others, 38, Payload(0), NetChannel.Reliable);
        p[0].Send(NetTarget.Others, 37, Payload(0), NetChannel.Reliable);
        Pump(p);
        CollectionAssert.AreEqual(new byte[] { 38, 37 }, codes);
    }

    [Test]
    public void OnlyHostCanTransferHost()
    {
        INetBackend[] p = Room(3);
        Assert.IsFalse(p[1].RequestHostTransfer(p[2].Local));
        Assert.IsTrue(p[0].RequestHostTransfer(p[2].Local));
        Pump(p);
        Assert.IsTrue(p[2].IsHost);
        Assert.AreEqual(p[2].Local, p[0].Host);
    }

    [Test]
    public void NothingIsSentOutsideRoom()
    {
        INetBackend[] p = Room(2);
        List<string> b = Listen(p[1], 34, "b");
        p[0].LeaveRoom();
        p[0].Send(NetTarget.All, 34, Payload(1), NetChannel.Reliable);
        Pump(p);
        Assert.IsEmpty(b);
    }

    [Test]
    public void HoldingKeepsOrderUntilReleased()
    {
        INetBackend[] p = Room(2);
        List<string> b = Listen(p[1], 35, "b");
        p[1].Holding = true;
        for (int i = 0; i < 3; i++) p[0].Send(NetTarget.Others, 35, Payload(i), NetChannel.Reliable);
        Pump(p);
        Assert.IsEmpty(b);
        p[1].Holding = false;
        CollectionAssert.AreEqual(new[] { "b:0:host", "b:1:host", "b:2:host" }, b);
    }

    [Test]
    public void TypedMessageHandler_ReadsStructAndCanReject()
    {
        INetBackend[] p = Room(2);
        var probe = new ProbeHandler();
        p[1].Register(ProbeMessage.CodeValue, probe);
        p[0].Send(NetTarget.Others, new ProbeMessage { Value = 11, Text = "hi" });
        p[1].Send(NetTarget.Host, new ProbeMessage { Value = 12, Text = "from client" }); // 방장 아님 → p[1]은 안 받는다
        Pump(p);
        Assert.AreEqual(1, probe.Count);
        Assert.AreEqual(11, probe.Last.Value);
        Assert.AreEqual("hi", probe.Last.Text);
    }

    private struct ProbeMessage : INetMessage
    {
        public const byte CodeValue = 36;
        public int Value;
        public string Text;
        public byte Code => CodeValue;

        public void Write(NetWriter w)
        {
            w.WriteInt(Value);
            w.WriteString(Text);
        }

        public void Read(NetReader r)
        {
            Value = r.ReadInt();
            Text = r.ReadString();
        }
    }

    private sealed class ProbeHandler : MessageHandler<ProbeMessage>
    {
        public int Count;
        public ProbeMessage Last;
        protected override bool Accept(in MessageContext context, in ProbeMessage message) => context.FromHost;

        protected override void OnMessage(in MessageContext context, in ProbeMessage message)
        {
            Count++;
            Last = message;
        }
    }
}

public class LocalBackendContractTests : NetBackendContractTests
{
    protected override INetBackend[] CreateRoomWith(int count)
    {
        var hub = new LocalHub();
        var peers = new INetBackend[count];
        for (int i = 0; i < count; i++)
        {
            peers[i] = new LocalBackend(hub);
            if (i == 0) peers[i].CreateRoom(new RoomSpec { Name = "contract" });
            else peers[i].JoinRoom("contract");
        }
        return peers;
    }

    protected override void Pump(INetBackend[] peers)
    {
        for (int round = 0; round < 3; round++)
            foreach (INetBackend p in peers) p.Tick();
    }

    [Test]
    public void FullRoomRejectsJoin()
    {
        var hub = new LocalHub { MaxPlayers = 1 };
        using (var a = new LocalBackend(hub))
        using (var b = new LocalBackend(hub))
        {
            string reason = null;
            b.JoinFailed += (kind, r) => reason = kind + " " + r;
            a.CreateRoom(new RoomSpec { Name = "x", MaxPlayers = 1 });
            b.JoinRoom("x");
            Assert.IsFalse(b.InRoom);
            Assert.IsNotNull(reason);
            Assert.AreEqual(NetModes.Local, a.GetLobbyValue(RoomSpec.NetKey));
        }
    }
}

// §115 S2 방장 복제 상태(ReplicatedState) 시험 — Steam·Local이 쓰는 저장소. Photon은 서버 방 속성(PhotonState)을 쓴다.
public class ReplicatedStateTests
{
    private const string Shared = "EscapeState";
    private const string Self = "SkinIndex";

    private sealed class Rules : IStateWritePolicy
    {
        public bool CanWriteRoom(PlayerId writer, PlayerId host, string key) => writer == host;
        public bool CanWritePlayer(PlayerId writer, PlayerId host, PlayerId target, string key) =>
            key == Self ? writer == target : writer == host;
    }

    private LocalHub hub;
    private readonly List<LocalBackend> peers = new List<LocalBackend>();

    [TearDown]
    public void Close()
    {
        foreach (LocalBackend p in peers) p.Dispose();
        peers.Clear();
    }

    private LocalBackend Join()
    {
        if (hub == null || peers.Count == 0) hub = new LocalHub();
        var p = new LocalBackend(hub);
        p.State.Policy = new Rules();
        if (peers.Count == 0) p.CreateRoom(new RoomSpec { Name = "state" });
        else p.JoinRoom("state");
        peers.Add(p);
        return p;
    }

    private void Pump()
    {
        for (int round = 0; round < 6; round++)
            foreach (LocalBackend p in peers) p.Tick();
    }

    private static object Room(INetBackend p, string key) => p.State.TryGetRoom(key, out object v) ? v : null;

    [Test]
    public void HostWrite_ReachesEveryone_AndFiresChangedOnce()
    {
        LocalBackend host = Join();
        LocalBackend a = Join();
        Pump();
        int changes = 0;
        a.State.RoomChanged += c => { if (c.ContainsKey(Shared)) changes++; };
        host.State.SetRoom(new NetProps { { Shared, new byte[] { 1, 2, 3 } }, { "N", 5 } });
        Assert.IsNotNull(Room(host, Shared), "host reads its own write at once");
        Pump();
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, (byte[])Room(a, Shared));
        Assert.AreEqual(5, Room(a, "N"));
        Assert.AreEqual(1, changes);
    }

    [Test]
    public void NullDeletesKey()
    {
        LocalBackend host = Join();
        LocalBackend a = Join();
        host.State.SetRoom(new NetProps { { "K", 1 } });
        Pump();
        host.State.SetRoom(new NetProps { { "K", null } });
        Pump();
        Assert.IsFalse(a.State.TryGetRoom("K", out _));
        Assert.IsFalse(host.State.TryGetRoom("K", out _));
    }

    [Test]
    public void LateJoiner_GetsSnapshot_IncludingNestedProps()
    {
        LocalBackend host = Join();
        host.State.SetRoom(new NetProps { { "Doors", new NetProps { { "D1", (byte)2 } } }, { "Map", "CandyForest" } });
        host.State.SetPlayer(host.Local, new NetProps { { Self, 3 } });
        Pump();
        LocalBackend late = Join();
        Pump();
        Assert.AreEqual("CandyForest", Room(late, "Map"));
        var doors = Room(late, "Doors") as NetProps;
        Assert.IsNotNull(doors);
        Assert.AreEqual((byte)2, doors["D1"]);
        Assert.IsTrue(late.State.TryGetPlayer(host.Local, Self, out object skin));
        Assert.AreEqual(3, skin);
    }

    [Test]
    public void ClientSelfWrite_IsAccepted_MasterKeyIsRejected()
    {
        LocalBackend host = Join();
        LocalBackend a = Join();
        LocalBackend b = Join();
        Pump();
        a.State.SetPlayer(a.Local, new NetProps { { Self, 4 } });                 // 본인 키 — 받아들인다
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[NetState\] Rejected"));
        a.State.SetPlayer(b.Local, new NetProps { { "HitCount", 2 } });          // 남의 방장 키 — 거절
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[NetState\] Rejected"));
        a.State.SetRoom(new NetProps { { Shared, new byte[] { 9 } } });          // 방 키 — 거절
        Pump();
        Assert.IsTrue(b.State.TryGetPlayer(a.Local, Self, out object v) && (int)v == 4);
        Assert.IsFalse(b.State.TryGetPlayer(b.Local, "HitCount", out _));
        Assert.IsFalse(host.State.TryGetRoom(Shared, out _));
        Assert.AreEqual(2, ((ReplicatedState)host.State).RejectedWrites);
    }

    [Test]
    public void LargeBlob_SendsOnlyChangedBytes_AndReceiverRebuildsExactly()
    {
        LocalBackend host = Join();
        LocalBackend a = Join();
        var rng = new System.Random(7);
        var v1 = new byte[4000];
        rng.NextBytes(v1);
        host.State.SetRoom(new NetProps { { Shared, v1 } });
        Pump();
        var v2 = (byte[])v1.Clone();
        v2[100] ^= 0xFF; v2[2500] ^= 0x0F;                  // 제자리 두 칸 → Runs
        host.State.SetRoom(new NetProps { { Shared, v2 } });
        Pump();
        CollectionAssert.AreEqual(v2, (byte[])Room(a, Shared));
        var v3 = new byte[v2.Length + 30];                   // 가운데에 30바이트 끼움 → Trim
        System.Buffer.BlockCopy(v2, 0, v3, 0, 1000);
        System.Buffer.BlockCopy(v2, 1000, v3, 1030, v2.Length - 1000);
        host.State.SetRoom(new NetProps { { Shared, v3 } });
        Pump();
        CollectionAssert.AreEqual(v3, (byte[])Room(a, Shared));
        var hs = (ReplicatedState)host.State;
        Assert.AreEqual(2, hs.PatchedValues);
        Assert.Greater(hs.BytesSaved, 7000, "two 4 KB values sent as small patches");
        Assert.AreEqual(0, ((ReplicatedState)a.State).PatchMismatches);
    }

    [Test]
    public void PatchOnDivergedCopy_FallsBackToSnapshot()
    {
        LocalBackend host = Join();
        LocalBackend a = Join();
        var v1 = new byte[1000];
        host.State.SetRoom(new NetProps { { Shared, v1 } });
        Pump();
        ((byte[])Room(a, Shared))[5] = 99;                   // 받는 쪽 사본을 일부러 어긋나게
        var v2 = (byte[])v1.Clone();
        v2[500] = 1;
        host.State.SetRoom(new NetProps { { Shared, v2 } });
        Pump();
        Assert.AreEqual(1, ((ReplicatedState)a.State).PatchMismatches);
        CollectionAssert.AreEqual(v2, (byte[])Room(a, Shared), "snapshot repaired the copy");
    }

    [Test]
    public void LeavingPlayer_ValuesAreDropped_AndNewHostKeepsReplica()
    {
        LocalBackend host = Join();
        LocalBackend a = Join();
        LocalBackend b = Join();
        host.State.SetRoom(new NetProps { { Shared, new byte[] { 7 } } });
        host.State.SetPlayer(host.Local, new NetProps { { Self, 1 } });
        Pump();
        PlayerId oldHost = host.Local;
        host.LeaveRoom();
        Pump();
        Assert.IsTrue(a.IsHost);
        Assert.IsFalse(b.State.TryGetPlayer(oldHost, Self, out _));
        CollectionAssert.AreEqual(new byte[] { 7 }, (byte[])Room(a, Shared), "new host continues from its replica");
        a.State.SetRoom(new NetProps { { "After", true } });
        Pump();
        Assert.AreEqual(true, Room(b, "After"));
    }
}

// §115 S2b 바뀐 부분만(BlobPatch) — 무작위 변경 1000번이 언제나 정확히 되살아나는지
public class BlobPatchTests
{
    [Test]
    public void RandomEdits_RoundTrip()
    {
        var rng = new System.Random(11);
        for (int round = 0; round < 1000; round++)
        {
            var a = new byte[rng.Next(128, 3000)];
            rng.NextBytes(a);
            byte[] b;
            switch (round % 3)
            {
                case 0:
                    b = (byte[])a.Clone();
                    for (int k = rng.Next(1, 6); k > 0; k--) b[rng.Next(b.Length)] ^= (byte)rng.Next(1, 256);
                    break;
                case 1:
                {
                    int at = rng.Next(a.Length), n = rng.Next(1, 64);
                    b = new byte[a.Length + n];
                    System.Buffer.BlockCopy(a, 0, b, 0, at);
                    rng.NextBytes(new System.ArraySegment<byte>(b, at, n).ToArray());
                    System.Buffer.BlockCopy(a, at, b, at + n, a.Length - at);
                    break;
                }
                default:
                {
                    int at = rng.Next(a.Length - 1), n = rng.Next(1, System.Math.Min(64, a.Length - at));
                    b = new byte[a.Length - n];
                    System.Buffer.BlockCopy(a, 0, b, 0, at);
                    System.Buffer.BlockCopy(a, at + n, b, at, a.Length - at - n);
                    break;
                }
            }
            var w = new NetWriter();
            if (!BlobPatch.TryWrite(w, a, b)) continue;
            byte[] back = BlobPatch.Read(new NetReader(w.ToArray()), a);
            CollectionAssert.AreEqual(b, back, "round " + round);
        }
    }

    [Test]
    public void SmallOrMostlyChanged_IsSentWhole()
    {
        var w = new NetWriter();
        Assert.IsFalse(BlobPatch.TryWrite(w, new byte[50], new byte[50]), "below the size floor");
        var rng = new System.Random(3);
        var a = new byte[1000]; rng.NextBytes(a);
        var b = new byte[1000]; rng.NextBytes(b);
        Assert.IsFalse(BlobPatch.TryWrite(w, a, b), "everything changed");
        Assert.AreEqual(0, w.Length);
    }

    [Test]
    public void WrongBase_ReturnsNull()
    {
        var a = new byte[500]; var b = (byte[])a.Clone(); b[10] = 1;
        var w = new NetWriter();
        Assert.IsTrue(BlobPatch.TryWrite(w, a, b));
        var other = (byte[])a.Clone(); other[0] = 9;
        Assert.IsNull(BlobPatch.Read(new NetReader(w.ToArray()), other));
    }
}

// §115 S3 방장 기준 시계(HostClock) — Steam처럼 서버 시계가 없는 방식. 각 PC의 바탕 시계가 달라도 방장 시각에 맞는지.
public class HostClockTests
{
    private double now;

    [Test]
    public void ClientConverges_ToHostTime_AndNewHostContinuesWithoutJump()
    {
        var hub = new LocalHub();
        var host = new LocalBackend(hub);
        var a = new LocalBackend(hub);
        var b = new LocalBackend(hub);
        var hostClock = new HostClock(host, () => now + 1000.0);   // 방장 PC는 1000초 앞서 켜졌다
        var aClock = new HostClock(a, () => now + 3.5);
        var bClock = new HostClock(b, () => now - 77.0);
        host.CreateRoom(new RoomSpec { Name = "clock" });
        a.JoinRoom("clock");
        b.JoinRoom("clock");
        try
        {
            for (int i = 0; i < 40; i++)
            {
                now += 0.25;
                foreach (var c in new[] { hostClock, aClock, bClock }) c.Tick();
                host.Tick(); a.Tick(); b.Tick(); host.Tick(); a.Tick(); b.Tick();
            }
            Assert.IsTrue(aClock.Synced && bClock.Synced);
            Assert.AreEqual(hostClock.Time, aClock.Time, 0.01);
            Assert.AreEqual(hostClock.Time, bClock.Time, 0.01);

            double before = aClock.Time;
            host.LeaveRoom();                                        // 방장이 나간다 → a가 새 방장
            Assert.IsTrue(a.IsHost);
            Assert.AreEqual(before, aClock.Time, 0.001, "new host keeps its offset — no jump");
            for (int i = 0; i < 20; i++)
            {
                now += 0.25;
                aClock.Tick(); bClock.Tick();
                a.Tick(); b.Tick(); a.Tick(); b.Tick();
            }
            Assert.AreEqual(aClock.Time, bClock.Time, 0.01, "b follows the new host");
        }
        finally
        {
            host.Dispose(); a.Dispose(); b.Dispose();
        }
    }

    [Test]
    public void AfterSync_ClockMovesAtMostMaxSlewPerSample()
    {
        var hub = new LocalHub();
        var host = new LocalBackend(hub);
        var a = new LocalBackend(hub);
        double hostShift = 0;
        var hostClock = new HostClock(host, () => now + hostShift);
        var aClock = new HostClock(a, () => now);
        host.CreateRoom(new RoomSpec { Name = "slew" });
        a.JoinRoom("slew");
        try
        {
            for (int i = 0; i < 12; i++) { now += 0.25; aClock.Tick(); host.Tick(); a.Tick(); host.Tick(); a.Tick(); }
            double offsetBefore = aClock.Offset;
            hostShift = 1.0;                                         // 방장 시계가 갑자기 1초 튐
            now += 1.1; aClock.Tick(); host.Tick(); a.Tick(); host.Tick(); a.Tick();
            Assert.LessOrEqual(System.Math.Abs(aClock.Offset - offsetBefore), HostClock.MaxSlew + 1e-9);
        }
        finally
        {
            host.Dispose(); a.Dispose();
        }
    }
}

// §115 S4: Photon 전용 개체 기능이 게임 코드로 다시 들어오지 않게 지킨다(스위치 Photon <-> Steam).
public class NetMigrationGuardTests
{
    private static IEnumerable<string> LiveLines(string root)
    {
        foreach (string file in Directory.GetFiles(Path.Combine(Application.dataPath, root), "*.cs", SearchOption.AllDirectories))
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("//")) continue;
                yield return Path.GetFileName(file) + ":" + (i + 1) + ": " + line;
            }
        }
    }

    // 이 파일 자신이 걸리지 않게 조각으로 만든다
    private static readonly string PunAttr = "[Pun" + "RPC]";
    private static readonly string RpcCall = "." + "RPC(";
    private static readonly string RpcEnum = "Rpc" + "Target.";

    [Test]
    public void GameScripts_UseNetRpc_NotPunRpc()
    {
        var hits = new List<string>();
        foreach (string root in new[] { "02. Scripts", "Editor" })
            foreach (string line in LiveLines(root))
                if (line.Contains(PunAttr) || line.Contains(RpcCall) || line.Contains(RpcEnum) && !line.Contains("I" + "Net" + RpcEnum))
                    hits.Add(line);
        Assert.IsEmpty(hits, "Use NetRpc (entity messages) instead of PhotonView.RPC:\n" + string.Join("\n", hits));
    }

    private static readonly string SerializeHook = "OnPhoton" + "SerializeView";
    private static readonly string Observable = "IPun" + "Observable";

    [Test]
    public void GameScripts_UseNetSync_NotPhotonSerializeView()
    {
        var hits = new List<string>();
        foreach (string line in LiveLines("02. Scripts"))
            if (line.Contains(SerializeHook) || line.Contains(Observable) && !line.Contains("/* " + Observable)) hits.Add(line);
        Assert.IsEmpty(hits, "Use INetSyncTarget (NetSyncLoop) instead of PhotonView observation:\n" + string.Join("\n", hits));
    }

    // §115 S4c: PhotonView를 뗐다 — 아래 예전 검사(관찰 꺼짐)는 주석으로 남긴다.
    // [Test]
    // public void CharacterPrefabs_DoNotUsePhotonViewObservation()
    // {
    //     foreach (string path in new[] { "Assets/04. Prefabs/Resources/HideOrSeekPlayer.prefab", "Assets/04. Prefabs/Resources/MonsterPlayer.prefab" })
    //     {
    //         var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
    //         Assert.IsNotNull(prefab, path);
    //         var view = prefab.GetComponent<Photon.Pun.PhotonView>();
    //         if (view == null) continue; // S4c: PhotonView를 떼면 이 검사는 저절로 지나간다
    //         Assert.AreEqual(Photon.Pun.ViewSynchronization.Off, view.Synchronization, path);
    //         Assert.IsTrue(view.ObservedComponents == null || view.ObservedComponents.Count == 0, path);
    //     }
    // }

    private static readonly string ViewType = "Photon" + "View";
    private static readonly string PunInstantiate = "PhotonNetwork." + "Instantiate(";
    private static readonly string PunDestroy = "PhotonNetwork." + "Destroy(";

    [Test]
    public void GameScripts_UseNetEntity_NotPhotonView()
    {
        var hits = new List<string>();
        foreach (string root in new[] { "02. Scripts", "Editor" })
            foreach (string line in LiveLines(root))
            {
                int comment = line.IndexOf("//", line.IndexOf(": ", line.IndexOf(':') + 1) + 2, System.StringComparison.Ordinal);
                string code = comment >= 0 ? line.Substring(0, comment) : line;
                if (code.Contains(PunInstantiate) || code.Contains(PunDestroy) || System.Text.RegularExpressions.Regex.IsMatch(code, @"\b" + ViewType + @"\b"))
                    hits.Add(line);
            }
        hits.RemoveAll(h => h.StartsWith("NetEntityMigration.cs") || h.StartsWith("NetLayerTests.cs")); // 바꾸는 도구·이 시험 자신
        Assert.IsEmpty(hits, "Use NetEntity / NetEntities.Spawn instead of PhotonView / PhotonNetwork.Instantiate:\n" + string.Join("\n", hits));
    }

    [Test]
    public void NetworkPrefabs_CarryNetEntity_NotPhotonView()
    {
        foreach (string path in NetEntityMigration.Prefabs)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            Assert.IsNotNull(prefab.GetComponentInChildren<NetEntity>(true), path + " needs a NetEntity");
            Assert.IsNull(prefab.GetComponentInChildren<Photon.Pun.PhotonView>(true), path + " still has a PhotonView");
            foreach (MonoBehaviour mb in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                foreach (FieldInfo f in mb.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    if (f.FieldType == typeof(NetEntity) && (f.IsPublic || f.GetCustomAttribute<SerializeField>() != null))
                        Assert.IsNotNull(f.GetValue(mb) as NetEntity, $"{path}: {mb.GetType().Name}.{f.Name} is not wired");
        }
    }

    // §115 S7(§115.6 규칙 시험 5): 게임 코드의 Photon 참조는 Photon 전용 개발 기능 파일에만, 그것도 지금보다 늘지 않게.
    // 출시(Steam) 경로의 게임 코드에는 Photon이 없다 — 목록은 단계마다 줄인다.
    // AgentPlan.md 4.5(5단계): 남은 Photon 줄은 모두 Photon 전용 어셈블리(PhotonOnly/, TagOfChaos.Photon)로 옮겼다 — 게임 코드는 계약
    // (RegionServices·OfflineRooms·NetDiagnostics·RoomPropertyGuard·NetVoiceRegistry)만 본다. 목록은 비어 있고 늘리지 않는다.
    // 예전 목록: LobbyController 27, OfflineModeBootstrap 13, RegionSelector 9, RegionMove 8, RoomPropertyGuard 8, PhotonVoiceService 6,
    // StallWatch 6, NetJumpProbe 4, RoomSettingsAuthority 4, RoomExitController 2, RoomSettingsMenu 1.
    private static readonly Dictionary<string, int> PhotonAllowed = new Dictionary<string, int>
    {
    };

    [Test]
    public void GameScripts_PhotonOnlyInAllowedFiles()
    {
        var problems = new List<string>();
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            string unixPath = file.Replace('\\', '/');
            if (unixPath.Contains("/Net/")) continue; // 감싸는 층 구현(Photon 어셈블리는 NET_PHOTON일 때만)
            if (unixPath.Contains("/PhotonOnly/")) continue; // AgentPlan.md 4.5: Photon 전용 게임 기능(TagOfChaos.Photon, NET_PHOTON일 때만)
            int count = 0;
            foreach (string raw in File.ReadAllLines(file))
            {
                string line = raw.Trim();
                if (line.StartsWith("//")) continue;
                int c = line.IndexOf("//", System.StringComparison.Ordinal);
                string code = c >= 0 ? line.Substring(0, c) : line;
                code = System.Text.RegularExpressions.Regex.Replace(code, @"/\*.*?\*/", "");
                if (code.Contains("Photon") || code.Contains("ExitGames") || code.Contains("MonoBehaviour" + "Pun")) count++;
            }
            if (count == 0) continue;
            string name = Path.GetFileName(file);
            if (!PhotonAllowed.TryGetValue(name, out int allowed)) problems.Add(name + ": " + count + " Photon line(s) — use Net (NetPlayer, NetBehaviour, Net.Lobby, Net.Scenes)");
            else if (count > allowed) problems.Add(name + ": " + count + " Photon lines (allowed " + allowed + ")");
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // AgentPlan.md 4.5(5단계): Photon 전용 어셈블리가 등록하지 않은 빌드(출시 = Steam만)에서는 계약마다 빈 구현이 남아 조용해야 한다.
    [Test]
    public void PhotonOnlyContracts_WithoutRegistration_AreSilent()
    {
        IRegionService regions = RegionServices.Current;
        IOfflineRoom offline = OfflineRooms.Current;
        INetDiagnostics diagnostics = NetDiagnostics.Current;
        try
        {
            RegionServices.Register(null);
            OfflineRooms.Register(null);
            NetDiagnostics.Register(null);

            IRegionService r = RegionServices.Current;
            Assert.IsNotNull(r);
            Assert.IsFalse(r.Available, "no region select without the Photon assembly");
            Assert.IsNull(r.ConnectedRegion);
            Assert.IsFalse(r.Connected || r.Ready || r.InLobby);
            r.Prepare("test");
            r.Connect("asia");
            r.JoinLobby();
            r.LeaveLobby();
            r.JoinOrCreate("room", 4, null);
            r.Disconnect();
            r.AddListener(null);
            r.RemoveListener(null);
            Assert.IsFalse(r.Connected);

            IOfflineRoom o = OfflineRooms.Current;
            Assert.IsNotNull(o);
            o.Active = true;
            Assert.IsFalse(o.Active, "offline mode cannot be turned on without the Photon assembly");
            o.CreateRoom("room");

            INetDiagnostics d = NetDiagnostics.Current;
            Assert.IsNotNull(d);
            d.SetSimulation(true, 200, 50, 10);
            Assert.IsFalse(d.SimulationEnabled);
            Assert.AreEqual(-1, d.PingMs);

            LogAssert.NoUnexpectedReceived();
        }
        finally
        {
            RegionServices.Register(regions);
            OfflineRooms.Register(offline);
            NetDiagnostics.Register(diagnostics);
        }
    }

    [Test]
    public void NetRpcTargets_DispatchEveryOp()
    {
        // 동작 번호는 클래스 안에서 겹치지 않는다
        foreach (System.Type type in new[] { typeof(HideOrSeekPlayer), typeof(MonsterController), typeof(GameManager) })
        {
            Assert.IsTrue(typeof(INetRpcTarget).IsAssignableFrom(type), type.Name);
            var seen = new HashSet<byte>();
            foreach (FieldInfo f in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                if (f.IsLiteral && f.FieldType == typeof(byte) && f.Name.StartsWith("Op"))
                    Assert.IsTrue(seen.Add((byte)f.GetRawConstantValue()), type.Name + "." + f.Name + " duplicates an op number");
            Assert.Greater(seen.Count, 0, type.Name);
        }
    }
}

// §115 S4b: 위치 동기화 묶음(NetSyncBatch) — 바뀐 것만, 주인만, 모르는 개체·깨진 패킷은 건너뜀
public class NetSyncBatchTests
{
    private sealed class FakeTarget : INetSyncTarget
    {
        public int Id, Owner;
        public bool Owned;
        public Vector3 Position;
        public int State;
        public double LastSentAt = -1;
        public int Reads;

        public int SyncId => Id;
        public bool SyncOwned => Owned;
        public int SyncOwnerSlot => Owner;

        public void WriteSync(NetWriter writer)
        {
            writer.WriteVector3(Position);
            writer.WriteInt(State);
        }

        public void ReadSync(NetReader reader, double sentAt)
        {
            Position = reader.ReadVector3();
            State = reader.ReadInt();
            LastSentAt = sentAt;
            Reads++;
        }
    }

    private static NetReader Copy(NetWriter w) => new NetReader(w.ToArray());

    [Test]
    public void OwnedTargets_ReachRemoteCopies()
    {
        var a = new NetSyncBatch(); var b = new NetSyncBatch();
        var mine = new FakeTarget { Id = 1001, Owner = 1, Owned = true, Position = new Vector3(1, 2, 3), State = 4 };
        var theirs = new FakeTarget { Id = 2001, Owner = 2, Owned = true, Position = Vector3.one };
        a.Add(mine);
        var remoteMine = new FakeTarget { Id = 1001, Owner = 1 };
        var remoteTheirs = new FakeTarget { Id = 2001, Owner = 2 };
        b.Add(remoteMine); b.Add(remoteTheirs);

        var packet = new NetWriter(256);
        Assert.AreEqual(1, a.Write(packet, 12.5));
        b.Read(Copy(packet), 1);
        Assert.AreEqual(new Vector3(1, 2, 3), remoteMine.Position);
        Assert.AreEqual(4, remoteMine.State);
        Assert.AreEqual(12.5, remoteMine.LastSentAt);
        Assert.AreEqual(0, remoteTheirs.Reads);
        Assert.AreEqual(1, b.Applied);
    }

    [Test]
    public void Unchanged_IsSentOnlyAsKeepAlive()
    {
        var a = new NetSyncBatch();
        var mine = new FakeTarget { Id = 7, Owner = 1, Owned = true, Position = Vector3.up };
        a.Add(mine);
        var packet = new NetWriter(256);
        Assert.AreEqual(1, a.Write(packet, 0.0));
        Assert.AreEqual(0, a.Write(packet, 0.1), "same content, too soon");
        Assert.AreEqual(0, packet.Length);
        mine.State = 9;
        Assert.AreEqual(1, a.Write(packet, 0.2), "changed");
        Assert.AreEqual(0, a.Write(packet, 0.3));
        Assert.AreEqual(1, a.Write(packet, 0.2 + NetSyncBatch.KeepAliveSeconds), "keep-alive after a second");
    }

    [Test]
    public void OnlyTheOwnerCanMoveATarget()
    {
        var a = new NetSyncBatch(); var b = new NetSyncBatch();
        a.Add(new FakeTarget { Id = 5, Owner = 3, Owned = true, Position = new Vector3(9, 9, 9) });
        var remote = new FakeTarget { Id = 5, Owner = 1, Position = Vector3.zero };
        b.Add(remote);
        var packet = new NetWriter(256);
        a.Write(packet, 1.0);
        b.Read(Copy(packet), 3); // 주인(1)이 아닌 3번이 보냈다
        Assert.AreEqual(Vector3.zero, remote.Position);
        Assert.AreEqual(1, b.Rejected);
    }

    [Test]
    public void UnknownTargets_AreSkipped_AndLaterEntriesStillApply()
    {
        var a = new NetSyncBatch(); var b = new NetSyncBatch();
        a.Add(new FakeTarget { Id = 1, Owner = 1, Owned = true, State = 11 });
        a.Add(new FakeTarget { Id = 2, Owner = 1, Owned = true, State = 22 });
        var known = new FakeTarget { Id = 1, Owner = 1 };
        b.Add(known); // 2번은 아직 생성되지 않았다
        var packet = new NetWriter(256);
        Assert.AreEqual(2, a.Write(packet, 0));
        b.Read(Copy(packet), 1);
        Assert.AreEqual(11, known.State);
        Assert.AreEqual(1, b.Skipped);
        Assert.AreEqual(1, b.Applied);
    }

    [Test]
    public void TruncatedPacket_IsDroppedWithoutThrowing()
    {
        var a = new NetSyncBatch(); var b = new NetSyncBatch();
        a.Add(new FakeTarget { Id = 1, Owner = 1, Owned = true, State = 5 });
        b.Add(new FakeTarget { Id = 1, Owner = 1 });
        var packet = new NetWriter(256);
        a.Write(packet, 0);
        byte[] bytes = packet.ToArray();
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("NetSync. Malformed"));
        Assert.DoesNotThrow(() => b.Read(new NetReader(bytes, 0, bytes.Length - 3), 1));
        Assert.AreEqual(1, b.Malformed);
    }

    [Test]
    public void RemovedTargets_StopSending()
    {
        var a = new NetSyncBatch();
        var mine = new FakeTarget { Id = 3, Owner = 1, Owned = true };
        a.Add(mine); a.Add(mine);
        Assert.AreEqual(1, a.Count);
        a.Remove(mine);
        var packet = new NetWriter(64);
        Assert.AreEqual(0, a.Write(packet, 0));
    }
}

// §115 S5: 방장 이전 — 새 방장이 가장 최신 사본을 이어받는다(서버 없는 방식)
public class HostMigrationTests
{
    private LocalHub hub;
    private readonly List<LocalBackend> peers = new List<LocalBackend>();

    [TearDown]
    public void Close()
    {
        foreach (LocalBackend p in peers) p.Dispose();
        peers.Clear();
        hub = null;
    }

    private LocalBackend Join()
    {
        if (hub == null) hub = new LocalHub();
        var p = new LocalBackend(hub);
        if (peers.Count == 0) p.CreateRoom(new RoomSpec { Name = "migrate" });
        else p.JoinRoom("migrate");
        peers.Add(p);
        return p;
    }

    private void Pump()
    {
        for (int round = 0; round < 8; round++)
            foreach (LocalBackend p in peers) if (p.InRoom) p.Tick();
    }

    private static ReplicatedState StateOf(LocalBackend p) => (ReplicatedState)p.State;
    private static object Room(LocalBackend p, string key) => p.State.TryGetRoom(key, out object v) ? v : null;

    private static NetProps Props(string key, object value) => new NetProps { [key] = value };

    [Test]
    public void StaleNewHost_PullsTheNewestCopy()
    {
        LocalBackend a = Join(), b = Join(), c = Join();
        Pump();
        a.State.SetRoom(Props("Round", 1));
        Pump();
        StateOf(b).IgnoreDeltas = true;            // b는 마지막 변경을 놓친다
        a.State.SetRoom(Props("Round", 2));
        Pump();
        Assert.AreEqual(1, Room(b, "Round"));
        Assert.AreEqual(2, Room(c, "Round"));

        StateOf(b).IgnoreDeltas = false;
        a.LeaveRoom();                              // 방장이 나간다 → b가 새 방장(입장 순)
        Pump();
        Assert.IsTrue(b.IsHost);
        Assert.AreEqual(2, Room(b, "Round"), "new host adopts c's newer copy");
        Assert.AreEqual(1, StateOf(b).Migration.Pulls);
        Assert.AreEqual(c.Local, StateOf(b).Migration.LastSource);
        Assert.AreEqual(StateOf(b).Revision, StateOf(c).Revision);

        b.State.SetRoom(Props("Round", 3));        // 이어서 쓰기 — 판 번호가 끊기지 않는다
        Pump();
        Assert.AreEqual(3, Room(c, "Round"));
        Assert.AreEqual(StateOf(b).Revision, StateOf(c).Revision);
    }

    [Test]
    public void UpToDateNewHost_AnnouncesItsOwnCopy()
    {
        LocalBackend a = Join(), b = Join(), c = Join();
        Pump();
        a.State.SetRoom(Props("Phase", "Hunt"));
        Pump();
        a.LeaveRoom();
        Pump();
        HostMigration m = StateOf(b).Migration;
        Assert.AreEqual(0, m.Pulls);
        Assert.AreEqual(1, m.Completed);
        Assert.AreEqual(b.Local, m.LastSource);
        Assert.IsFalse(m.Busy);
        Assert.AreEqual("Hunt", Room(c, "Phase"));
        Assert.AreEqual(StateOf(b).Revision, StateOf(c).Revision);
    }

    [Test]
    public void PlannedTransfer_KeepsStateEverywhere()
    {
        LocalBackend a = Join(), b = Join(), c = Join();
        Pump();
        a.State.SetRoom(Props("Map", "CandyForest"));
        Pump();
        Assert.IsTrue(a.RequestHostTransfer(c.Local));
        Pump();
        Assert.IsTrue(c.IsHost);
        foreach (LocalBackend p in new[] { a, b, c }) Assert.AreEqual("CandyForest", Room(p, "Map"));
        c.State.SetRoom(Props("Map", "HeavenOfBakery"));
        Pump();
        foreach (LocalBackend p in new[] { a, b, c }) Assert.AreEqual("HeavenOfBakery", Room(p, "Map"));
    }
}

// §115 S5: 서버 없는 방식의 씬 맞추기 — 방장이 씬을 기록하면 모두 불러오고, 로드 동안 메시지를 보류했다가 순서대로 푼다
public class ReplicatedSceneSyncTests
{
    private sealed class FakeLoader : ISceneLoader
    {
        public string Active = "GameLobbyScene";
        public string Loading;
        public int Begins;
        public string ActiveScene => Active;
        public bool IsDone => Loading == null;
        public float Progress => Loading == null ? 1f : 0.5f;
        public bool Begin(string sceneName) { Loading = sceneName; Begins++; return true; }
        public void Finish() { Active = Loading; Loading = null; }
    }

    private LocalHub hub;
    private readonly List<LocalBackend> peers = new List<LocalBackend>();

    [TearDown]
    public void Close()
    {
        foreach (LocalBackend p in peers) p.Dispose();
        peers.Clear();
        hub = null;
    }

    private (LocalBackend net, ReplicatedSceneSync sync, FakeLoader loader) Join()
    {
        if (hub == null) hub = new LocalHub();
        var p = new LocalBackend(hub);
        if (peers.Count == 0) p.CreateRoom(new RoomSpec { Name = "scenes" });
        else p.JoinRoom("scenes");
        peers.Add(p);
        var loader = new FakeLoader();
        return (p, new ReplicatedSceneSync(p, loader), loader);
    }

    private void Pump(params ReplicatedSceneSync[] syncs)
    {
        for (int round = 0; round < 6; round++)
        {
            foreach (LocalBackend p in peers) p.Tick();
            foreach (ReplicatedSceneSync s in syncs) s.Tick();
        }
    }

    [Test]
    public void HostLoad_MakesEveryoneLoad_AndHoldsMessagesUntilDone()
    {
        var host = Join();
        var client = Join();
        Pump(host.sync, client.sync);
        var got = new List<int>();
        client.net.Register(42, new DelegateHandler((in MessageContext c, NetReader r) => got.Add(r.ReadInt())));

        host.sync.LoadForRoom("CandyForest");
        Pump(host.sync, client.sync);
        Assert.AreEqual("CandyForest", host.loader.Loading);
        Assert.AreEqual("CandyForest", client.loader.Loading, "client follows the room scene");
        Assert.AreEqual("CandyForest", client.sync.RoomScene);
        Assert.IsTrue(client.net.Holding);
        Assert.IsTrue(client.sync.IsLoading);

        var w = new NetWriter(8); w.WriteInt(7);
        host.net.Send(NetTarget.Others, 42, w, NetChannel.Reliable);   // 새 씬 개체 메시지 — 로드가 끝날 때까지 보류
        Pump(host.sync, client.sync);
        Assert.IsEmpty(got);

        client.loader.Finish();
        host.loader.Finish();
        Pump(host.sync, client.sync);
        Assert.IsFalse(client.net.Holding);
        CollectionAssert.AreEqual(new[] { 7 }, got);
        Assert.AreEqual(1, client.loader.Begins);
    }

    [Test]
    public void LateJoiner_LoadsTheRoomScene()
    {
        var host = Join();
        host.sync.LoadForRoom("HeavenOfBakery");
        host.loader.Finish();
        Pump(host.sync);
        var late = Join();
        Pump(host.sync, late.sync);
        Assert.AreEqual("HeavenOfBakery", late.loader.Loading);
    }

    [Test]
    public void SceneChangedWhileLoading_FollowsAfterwards()
    {
        var host = Join();
        var client = Join();
        Pump(host.sync, client.sync);
        host.sync.LoadForRoom("CandyForest");
        Pump(host.sync, client.sync);
        host.loader.Finish();
        host.sync.LoadForRoom("GameLobbyScene");      // 클라이언트가 아직 CandyForest를 불러오는 중
        Pump(host.sync, client.sync);
        Assert.AreEqual("CandyForest", client.loader.Loading);
        client.loader.Finish();
        Pump(host.sync, client.sync);
        Assert.AreEqual("GameLobbyScene", client.loader.Loading, "follows the newer room scene after the first load");
    }
}

// §115 S6: 음성 서비스 스위치 — 방식마다 스스로 등록하고, 없는 방식은 음성 없이(null)
public class NetVoiceRegistryTests
{
    private sealed class FakeVoice : IVoiceService
    {
        public bool IsCapturing => true;
        public float InputLevel => 0.5f;
        public bool MicrophoneOn { get; set; } = true;
        public bool Transmit { get; set; }
        public void SetDevice(string device) { }
        public IReadOnlyList<VoiceSpeaker> Speakers { get; } = new List<VoiceSpeaker>();
        public void Tick() { }
        public void Dispose() { }
    }

    [Test]
    public void BuiltInModes_RegisterTheirVoice()
    {
        Assert.IsTrue(NetVoiceRegistry.Has(NetModes.Photon), "dev builds: Photon Voice");
        Assert.IsTrue(NetVoiceRegistry.Has(NetModes.Steam), "release builds: Steam voice");
        Assert.IsNull(NetVoiceRegistry.Create("no-such-mode", new VoiceSetup()));
    }

    [Test]
    public void Create_UsesTheRegisteredFactory_AndSurvivesAFailingOne()
    {
        NetVoiceRegistry.Register("test-voice", s => new FakeVoice());
        Assert.IsInstanceOf<FakeVoice>(NetVoiceRegistry.Create("test-voice", new VoiceSetup()));
        NetVoiceRegistry.Register("test-broken", s => throw new System.InvalidOperationException("no microphone"));
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("could not start"));
        Assert.IsNull(NetVoiceRegistry.Create("test-broken", new VoiceSetup()));
    }

    [Test]
    public void OnlyThePhotonVoiceServiceTouchesPhotonVoice()
    {
        string root = System.IO.Path.Combine(Application.dataPath, "02. Scripts");
        foreach (string file in System.IO.Directory.GetFiles(root, "*.cs", System.IO.SearchOption.AllDirectories))
        {
            if (file.EndsWith("PhotonVoiceService.cs")) continue;
            foreach (string line in System.IO.File.ReadAllLines(file))
                if (!line.TrimStart().StartsWith("//") && line.Contains("Photon." + "Voice"))
                    Assert.Fail(System.IO.Path.GetFileName(file) + " uses Photon Voice directly: " + line.Trim());
        }
    }

    // ---------------- Request1202 #6 듣는 범위(IVoiceAudience) ----------------

    private sealed class GhostSet : VoiceAudienceBase
    {
        public readonly HashSet<int> Ghosts = new HashSet<int>();
        public override bool IsGhost(int slot) => Ghosts.Contains(slot);
    }

    [Test]
    public void Audience_CanHearTable()
    {
        Assert.IsTrue(VoiceAudienceRules.CanHear(false, false), "alive -> alive");
        Assert.IsTrue(VoiceAudienceRules.CanHear(false, true), "alive -> ghost (spectating)");
        Assert.IsFalse(VoiceAudienceRules.CanHear(true, false), "ghost -> alive");
        Assert.IsTrue(VoiceAudienceRules.CanHear(true, true), "ghost -> ghost");
    }

    [Test]
    public void Audience_GhostsOnlyReachGhosts()
    {
        var audience = new GhostSet();
        audience.Ghosts.Add(2);
        audience.Ghosts.Add(3);
        Assert.IsTrue(audience.CanHear(1, 4));
        Assert.IsTrue(audience.CanHear(1, 2));
        Assert.IsFalse(audience.CanHear(2, 1));
        Assert.IsTrue(audience.CanHear(2, 3));
        Assert.IsTrue(audience.CanHear(2, 2));
    }

    [Test]
    public void Audience_DefaultLetsEveryoneHearEveryone()
    {
        var everyone = new EveryoneHearsAudience();
        for (int speaker = 1; speaker <= 5; speaker++)
            for (int listener = 1; listener <= 5; listener++)
                Assert.IsTrue(everyone.CanHear(speaker, listener));
        Assert.IsFalse(everyone.IsGhost(1));
    }

    [Test]
    public void Audience_RegistryUsesTheRegisteredRules_AndFallsBackToEveryone()
    {
        IVoiceAudience previous = VoiceAudience.IsDefault ? null : VoiceAudience.Current;
        var audience = new GhostSet();
        audience.Ghosts.Add(2);
        try
        {
            VoiceAudience.Register(audience);
            Assert.IsFalse(VoiceAudience.CanHear(2, 1));
            Assert.IsTrue(VoiceAudience.IsGhost(2));
            Assert.IsFalse(VoiceAudience.IsGhost(0), "no slot is never a ghost");
            VoiceAudience.Unregister(audience);
            Assert.IsTrue(VoiceAudience.IsDefault);
            Assert.IsTrue(VoiceAudience.CanHear(2, 1));
        }
        finally
        {
            VoiceAudience.Unregister(audience);
            if (previous != null) VoiceAudience.Register(previous);
        }
    }

    [Test]
    public void VoiceIsOnInTheLobbyAndEveryMap()
    {
        VoiceChatSettingsSO settings = VoiceChatSettingsSO.Current;
        Assert.IsTrue(settings.IsEnabledIn("GameLobbyScene"));
        foreach (string map in SceneNames.RealMapScenes) Assert.IsTrue(settings.IsEnabledIn(map), map);
    }
}
