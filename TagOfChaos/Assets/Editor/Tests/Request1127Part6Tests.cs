using System.Collections.Generic;
using NUnit.Framework;
using TagOfChaos.Networking;
using UnityEngine;

// Request1127 6부: 플레이 피드백 10건의 순수 규칙·부품 시험.
public class Request1127Part6Tests
{
    // ---------------- G10 술래 이탈 카운트다운 ----------------

    [Test]
    public void G10_Countdown_FiveToOne()
    {
        var c = new DepartureCountdown(100.0, 5f);
        Assert.AreEqual(5, c.SecondsLeft(100.0));
        Assert.AreEqual(5, c.SecondsLeft(100.4));
        Assert.AreEqual(4, c.SecondsLeft(101.2));
        Assert.AreEqual(3, c.SecondsLeft(102.5));
        Assert.AreEqual(2, c.SecondsLeft(103.9));
        Assert.AreEqual(1, c.SecondsLeft(104.5));
        Assert.AreEqual(1, c.SecondsLeft(106.0), "never below 1 — the scene changes first");
    }

    // ---------------- G9 로비로 이동 ----------------

    [Test]
    public void G9_Press_OwnerMovesEveryone_OthersMoveSelf()
    {
        Assert.AreEqual(LobbyButtonAction.MoveEveryone, ReturnToLobbyRules.OnPress(true));
        Assert.AreEqual(LobbyButtonAction.MoveSelf, ReturnToLobbyRules.OnPress(false));
    }

    [Test]
    public void G9_HostAccepts_OwnerOrCountdownOnly()
    {
        Assert.IsTrue(ReturnToLobbyRules.Accept(1, 1, true, false, false), "room owner");
        Assert.IsTrue(ReturnToLobbyRules.Accept(3, 1, true, true, false), "countdown finished");
        Assert.IsFalse(ReturnToLobbyRules.Accept(3, 1, true, false, false), "someone else pressed — they go alone");
        Assert.IsFalse(ReturnToLobbyRules.Accept(1, 1, false, false, false), "no result yet");
        Assert.IsFalse(ReturnToLobbyRules.Accept(1, 1, true, false, true), "the room is already going to the lobby");
        Assert.IsFalse(ReturnToLobbyRules.Accept(0, 1, true, true, false), "unknown sender");
    }

    [Test]
    public void G9_LobbyGate_OnlyWhenTheRoomArrived()
    {
        Assert.IsTrue(LobbyGate.RoomArrived(SceneNames.GameLobby));
        Assert.IsTrue(LobbyGate.RoomArrived(null), "no room scene yet = normal lobby");
        Assert.IsFalse(LobbyGate.RoomArrived("HeavenOfBakery"), "came back early while the room is still in the map");
    }

    // ---------------- G1 술래방 문 ----------------

    [Test]
    public void G1_Door_OpenForEveryone_PassableOnlyForTheSeeker()
    {
        Assert.IsFalse(MonsterRoomDoorRules.IsOpen(GamePhase.Lobby));
        Assert.IsFalse(MonsterRoomDoorRules.IsOpen(GamePhase.Prepare));
        Assert.IsTrue(MonsterRoomDoorRules.IsOpen(GamePhase.Hunt));
        Assert.IsTrue(MonsterRoomDoorRules.PassableForMe(true, true));
        Assert.IsFalse(MonsterRoomDoorRules.PassableForMe(true, false), "cookies stay blocked (user decision Q1)");
        Assert.IsFalse(MonsterRoomDoorRules.PassableForMe(false, true));
    }

    [Test]
    public void G1_DoorMotions_MoveOnlyTheLook()
    {
        var go = new GameObject("hinge");
        try
        {
            Vector3 closed = new Vector3(1f, 2f, 3f);
            var size = new Vector3(4f, 4.5f, 0.5f);
            DoorOpenMotion sink = DoorOpenMotion.For(DoorOpenStyle.Sink);
            sink.Apply(go.transform, closed, Quaternion.identity, size, 0f);
            Assert.AreEqual(closed.y, go.transform.position.y, 1e-4f);
            sink.Apply(go.transform, closed, Quaternion.identity, size, 1f);
            Assert.Less(go.transform.position.y, closed.y - 4.4f, "fully sunk below the floor");
            Assert.IsTrue(sink.HideWhenOpen);
            DoorOpenMotion lift = DoorOpenMotion.For(DoorOpenStyle.Lift);
            lift.Apply(go.transform, closed, Quaternion.identity, size, 1f);
            Assert.Greater(go.transform.position.y, closed.y + 4.4f);
            DoorOpenMotion swing = DoorOpenMotion.For(DoorOpenStyle.Swing);
            swing.Apply(go.transform, closed, Quaternion.identity, size, 1f);
            Assert.AreEqual(100f, Quaternion.Angle(Quaternion.identity, go.transform.rotation), 0.5f);
            Assert.IsFalse(swing.HideWhenOpen, "a swung door stays visible");
        }
        finally { Object.DestroyImmediate(go); }
    }

    // ---------------- G3 껌 ----------------

    [Test]
    public void G3_GumStyle_ScalesWithHeight()
    {
        GumStuckStyle seeker = GumStuckStyle.ForHeight(6.47f);
        Assert.AreEqual(1.62f, seeker.GooDiameter, 0.02f);
        Assert.Greater(seeker.StrandMin, 0.1f, "old fixed strand was 2 cm — thread-thin on a 6.5 m seeker");
        Assert.Greater(seeker.StrandMax, 0.45f);
        GumStuckStyle small = GumStuckStyle.ForHeight(0.2f);
        Assert.AreEqual(GumStuckStyle.ForHeight(1.5f).GooDiameter, small.GooDiameter, 1e-5f, "minimum height clamp");
        Assert.AreEqual(seeker.GooDiameter / GumStuckStyle.ModelDiameter, seeker.ModelScale.x, 1e-5f);
    }

    // ---------------- G4 부서짐 반응 ----------------

    private sealed class FakeReactor : IBreakReactor
    {
        public readonly List<bool> Calls = new List<bool>();
        public void SetBroken(bool broken) => Calls.Add(broken);
    }

    [Test]
    public void G4_SetBroken_ReachesReactors_AndParticlesStop()
    {
        var go = new GameObject("fountain_test");
        try
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Play();
            var fake = new FakeReactor();
            var unit = new DestructibleUnit { Renderers = new Renderer[0], Colliders = new Collider[0], Lights = new Light[0], Reactors = new IBreakReactor[] { fake, new ParticleBreakReactor(ps) } };
            DestructionNet.SetBroken(unit, true);
            CollectionAssert.AreEqual(new[] { true }, fake.Calls);
            Assert.IsFalse(ps.isEmitting, "fountain water stops when the fountain breaks");
            DestructionNet.SetBroken(unit, false);
            CollectionAssert.AreEqual(new[] { true, false }, fake.Calls);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void G4_AmbientEmitter_And_FountainWater_AreReactors()
    {
        var go = new GameObject("ambient_test");
        try
        {
            Assert.IsInstanceOf<IBreakReactor>(go.AddComponent<AmbientEmitter>());
            Assert.IsInstanceOf<IBreakReactor>(go.AddComponent<FountainWater>());
        }
        finally { Object.DestroyImmediate(go); }
    }

    // ---------------- G5 계단 면 ----------------

    [Test]
    public void G5_StairPlane_NeverBelowAnyTread()
    {
        var pts = new List<Vector3>();
        for (int i = 0; i < 8; i++)                       // 0.2 m 디딤판 8칸이 +x로 오른다(z 폭 2 m)
            for (int k = 0; k < 3; k++)
                pts.Add(new Vector3(i * 0.3f + 0.1f, 49.1f + i * 0.2f, k));
        Assert.IsTrue(StairPlane.TryFit(pts, out StairPlane plane));
        foreach (Vector3 p in pts) Assert.GreaterOrEqual(plane.HeightAt(p.x, p.z), p.y - 1e-3f, "feet never sink into a tread");
        Assert.AreEqual(1f, plane.Uphill.x, 0.01f);
        Assert.AreEqual(33.7f, plane.SlopeDegrees, 1f);
        Assert.IsFalse(StairPlane.TryFit(new List<Vector3> { Vector3.zero, Vector3.one }, out _), "needs three points");
    }

    // ---------------- G6 경사로 입구 ----------------

    [Test]
    public void G6_RampMouth_FenceAcrossTheMouthOpens_SideWallsStay()
    {
        Vector3 bottom = new Vector3(-11.8f, 1f, -85.8f), dir = Vector3.forward; // Ramp_S 아래 끝, 본섬 쪽
        Assert.IsTrue(HobRampMouth.OverlapsMouth(bottom, dir, new Bounds(new Vector3(-12.5f, 1.5f, -80.7f), new Vector3(2.3f, 3f, 0.8f))), "COL_Fence_174 across the mouth");
        Assert.IsTrue(HobRampMouth.OverlapsMouth(bottom, dir, new Bounds(new Vector3(-14.0f, 1.5f, -80.7f), new Vector3(2.3f, 3f, 0.8f))), "COL_Fence_173 — centre outside, edge inside");
        Assert.IsFalse(HobRampMouth.OverlapsMouth(bottom, dir, new Bounds(new Vector3(-16.0f, 1.5f, -82f), new Vector3(1f, 3f, 1f))), "side wall beyond the ramp width");
        Assert.IsFalse(HobRampMouth.OverlapsMouth(bottom, dir, new Bounds(new Vector3(-11.8f, 1.5f, -60f), new Vector3(2f, 3f, 1f))), "far inside the island");
        Assert.IsTrue(HobRampMouth.IsRimBlocker("COL_Fence_173"));
        Assert.IsFalse(HobRampMouth.IsRimBlocker("COL_FenceFill"), "fill walls (ramp sides) stay");
        Assert.IsFalse(HobRampMouth.IsRimBlocker("COL_Fence_173" + HobRampMouth.Mark));
    }

    // ---------------- G7 거대 괴물 ----------------

    [Test]
    public void G7_WarpGuard_WalkToZoneEdgeInsteadOfWarping()
    {
        Assert.IsFalse(GiantWarpGuard.ShouldWarp(true, true, false, false), "reachable — walk");
        Assert.IsFalse(GiantWarpGuard.ShouldWarp(false, true, true, true), "inside a broken greenhouse, edge reachable — walk to the edge");
        Assert.IsTrue(GiantWarpGuard.ShouldWarp(false, false, true, true), "other floor — warp as before");
        Assert.IsTrue(GiantWarpGuard.ShouldWarp(false, true, false, false), "unreachable and not in a zone — warp as before");
    }

    [Test]
    public void G7_ZoneOf_PicksTheSmallestContainingZone()
    {
        var house = new DestructibleUnit { Grade = DestructibleGrade.Prop, Zone = new Bounds(new Vector3(58f, 4f, 0f), new Vector3(14.5f, 8.1f, 30.4f)) };
        var big = new DestructibleUnit { Grade = DestructibleGrade.Building, Zone = new Bounds(new Vector3(58f, 4f, 0f), new Vector3(60f, 20f, 60f)) };
        var stairs = new DestructibleUnit { Grade = DestructibleGrade.Stairs, Zone = new Bounds(new Vector3(58f, 4f, 0f), new Vector3(5f, 8f, 5f)) };
        var units = new List<DestructibleUnit> { big, house, stairs };
        Assert.AreSame(house, GiantWarpGuard.ZoneOf(new Vector3(58f, 0.3f, 2f), units));
        Assert.IsNull(GiantWarpGuard.ZoneOf(new Vector3(200f, 0f, 0f), units));
        List<Vector3> edges = GiantWarpGuard.EdgeCandidates(house.Zone, new Vector3(64f, 0f, 0f));
        Assert.AreEqual(8, edges.Count);
        Assert.Greater(edges[0].x, house.Zone.max.x, "nearest edge point first (east side for a target on the east)");
    }

    // ---------------- G2 로비 ----------------

    [Test]
    public void G2_Nickname_BackendNameOrGenerated()
    {
        Assert.IsInstanceOf<BackendNickname>(LobbyNickname.For("SteamPersona"));
        Assert.IsInstanceOf<GeneratedNickname>(LobbyNickname.For(""));
        Assert.IsInstanceOf<GeneratedNickname>(LobbyNickname.For(null));
        string saved = PlayerPrefs.GetString(GeneratedNickname.PrefKey, null);
        try
        {
            PlayerPrefs.DeleteKey(GeneratedNickname.PrefKey);
            string a = new GeneratedNickname().Resolve();
            StringAssert.StartsWith("Player", a);
            Assert.AreEqual(a, new GeneratedNickname().Resolve(), "kept per PC");
        }
        finally
        {
            if (saved != null) PlayerPrefs.SetString(GeneratedNickname.PrefKey, saved); else PlayerPrefs.DeleteKey(GeneratedNickname.PrefKey);
        }
    }

    [Test]
    public void G2_PanelStack_SkipsHiddenRows_AndGrowsTheList()
    {
        var root = new GameObject("panel", typeof(RectTransform));
        try
        {
            var panel = (RectTransform)root.transform;
            panel.sizeDelta = new Vector2(780f, 880f);
            RectTransform Row(string n, float h)
            {
                var r = (RectTransform)new GameObject(n, typeof(RectTransform)).transform;
                r.SetParent(panel, false);
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                r.pivot = new Vector2(0f, 1f);
                r.sizeDelta = new Vector2(400f, h);
                return r;
            }
            RectTransform a = Row("a", 60f), b = Row("b", 48f), c = Row("c", 48f);
            var list = (RectTransform)new GameObject("list", typeof(RectTransform)).transform;
            list.SetParent(panel, false);
            list.anchorMin = Vector2.zero; list.anchorMax = Vector2.one;
            var stack = root.AddComponent<LobbyPanelStack>();
            stack.EditorSetup(new[] { new LobbyPanelStack.StackRow { Row = a }, new LobbyPanelStack.StackRow { Row = b, GapBefore = 4f }, new LobbyPanelStack.StackRow { Row = c, GapBefore = 4f } }, -78f, false, list, 10f);
            Assert.AreEqual(-78f - 60f - 4f - 48f - 4f - 48f, stack.Apply(), 1e-3f);
            Assert.AreEqual(-252f, list.offsetMax.y, 1e-3f);
            b.gameObject.SetActive(false);                 // Steam: 지역 줄이 숨는다
            Assert.AreEqual(-190f, stack.Apply(), 1e-3f);
            Assert.AreEqual(-200f, list.offsetMax.y, 1e-3f, "the hidden row's space goes to the room list");
            Assert.AreEqual(-142f, c.anchoredPosition.y, 1e-3f);
        }
        finally { Object.DestroyImmediate(root); }
    }

    // ---------------- G8 죽은 술래 ----------------

    [Test]
    public void G8_DeadSeeker_IsNotRespawned()
    {
        var go = new GameObject("monster_test");
        try
        {
            var monster = go.AddComponent<MonsterController>();
            Assert.IsTrue(monster.CanRespawn);
            monster.enabled = false;                       // MonsterEscapeState.ApplyIfDead
            Assert.IsFalse(monster.CanRespawn, "no spawn teleport (and no respawn sound) while spectating");
        }
        finally { Object.DestroyImmediate(go); }
    }
}

// Request1127 6부 G9: 혼자 먼저 대기실로(나만 다른 씬) — 서버 없는 방식(Steam·Local)의 씬 따라가기
public class SceneAwayTests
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
        if (create) p.CreateRoom(new RoomSpec { Name = "away" });
        else p.JoinRoom("away");
        peers.Add(p);
        return (p, sync, loader);
    }

    private static void Pump((LocalBackend net, ReplicatedSceneSync sync, FakeLoader loader) a, (LocalBackend net, ReplicatedSceneSync sync, FakeLoader loader) b)
    {
        for (int i = 0; i < 4; i++) { a.net.Tick(); b.net.Tick(); a.sync.Tick(); b.sync.Tick(); }
    }

    [Test]
    public void Guest_GoesAhead_NotPulledBack_UntilTheRoomMoves()
    {
        var hub = new LocalHub();
        var host = Peer(hub, true);
        host.sync.EnterRoom("Map");
        host.loader.Finish();
        var guest = Peer(hub, false);
        guest.sync.EnterRoom("GameLobbyScene");
        guest.loader.Finish();
        Pump(host, guest);
        Assert.AreEqual("Map", guest.loader.Active);

        guest.sync.LoadAway("GameLobbyScene");
        Assert.AreEqual("GameLobbyScene", guest.loader.Loading);
        guest.loader.Finish();
        int begins = guest.loader.Begins;
        Pump(host, guest);
        Assert.IsTrue(guest.sync.IsAway);
        Assert.AreEqual("GameLobbyScene", guest.loader.Active, "not pulled back to the map");
        Assert.AreEqual(begins, guest.loader.Begins);

        host.sync.LoadForRoom("GameLobbyScene");       // 방 전체가 대기실로
        host.loader.Finish();
        Pump(host, guest);
        Assert.IsFalse(guest.sync.IsAway, "the room caught up — following again");
        Assert.AreEqual(begins, guest.loader.Begins, "already there — no reload");
    }

    [Test]
    public void Host_AlreadyInTheScene_LoadForRoomOnlyRecordsIt()
    {
        var hub = new LocalHub();
        var host = Peer(hub, true);
        host.sync.EnterRoom("Map");
        host.loader.Finish();
        host.sync.LoadAway("GameLobbyScene");          // 진행 방장이 혼자 먼저
        host.loader.Finish();
        Assert.IsTrue(host.sync.IsAway);
        int begins = host.loader.Begins;

        host.sync.LoadForRoom("GameLobbyScene");       // 카운트다운이 끝난 사람의 요청을 받아 방 전체를 옮김
        Assert.AreEqual(begins, host.loader.Begins, "no reload of the lobby the host is already in");
        Assert.IsTrue(host.net.State.TryGetRoom(ReplicatedSceneSync.RoomSceneKey, out object v) && (string)v == "GameLobbyScene");
        Assert.IsFalse(host.sync.IsAway);
    }
}
