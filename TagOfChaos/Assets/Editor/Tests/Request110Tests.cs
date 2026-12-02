using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Request1009Plan.md §110 — 스턴 떨림 완화·재료 다시 생김 규칙·1분 뒤 상자로·스파이 재료 표시·스파이 상자 띄움·
// 업은 채 헬리 모자 금지·진저브레드 나선 지형·로비 안내 4줄·길이 끊기지 않는 맵
public class Request110Tests
{
    // ---------------- Z 스턴 떨림 ----------------

    [Test]
    public void Shiver_IsCalm_SmallAngleAndDecays()
    {
        Assert.LessOrEqual(CalmShiver.Degrees, 2f);
        Assert.LessOrEqual(CalmShiver.Hz, 12f);
        float max = 0f;
        for (float t = 0f; t < 2f; t += 0.01f) max = Mathf.Max(max, ShockFx.ShiverAngles(t, 3).magnitude);
        Assert.LessOrEqual(max, CalmShiver.Degrees * Mathf.Sqrt(3f) + 0.001f, "부드러운 사인 — 무작위 튐 없음");
        Assert.AreEqual(1f, ShockFx.ShiverStrength(0f, 3f), 0.001f);
        Assert.Less(ShockFx.ShiverStrength(3f, 3f), ShockFx.ShiverStrength(0.5f, 3f), "시간이 지나면 잦아든다");
    }

    [Test]
    public void Shiver_IsSmooth_NoJumpsBetweenFrames()
    {
        // 사인 합이라 한 프레임 변화가 미분 한계(2π·가장 빠른 주파수·진폭·√3·dt)를 넘지 않는다 — 무작위 튐(예전)은 넘는다
        const float dt = 1f / 60f;
        float limit = 2f * Mathf.PI * CalmShiver.Hz * 1.37f * CalmShiver.Degrees * Mathf.Sqrt(3f) * dt;
        Vector3 prev = ShockFx.ShiverAngles(0f, 1);
        for (float t = dt; t < 1f; t += dt)
        {
            Vector3 now = ShockFx.ShiverAngles(t, 1);
            Assert.LessOrEqual((now - prev).magnitude, limit + 0.001f, "60fps 한 프레임 사이 변화");
            prev = now;
        }
    }

    // ---------------- H 업은 채 헬리 모자 ----------------

    [Test]
    public void HatFly_AllowedWhenNotCarrying()
    {
        Assert.IsTrue(HatFlyRules.Allow((IGameCharacter)null, out string why));
        Assert.IsNull(why);
        Assert.IsTrue(new NotCarryingRule().Allows(null, out _));
    }

    // ---------------- S 스파이 재료 표시 ----------------

    [Test]
    public void SpyKnowledge_SeesItemsButNotWhereNeeded()
    {
        var item = ScriptableObject.CreateInstance<ItemSO>();
        try { Assert.IsTrue(SpyKnowledge.KnowsItem(item), "스파이도 재료 아이콘·이름은 본다"); }
        finally { Object.DestroyImmediate(item); }
        Assert.IsFalse(SpyKnowledge.KnowsItem(null));
        Assert.IsFalse(SpyKnowledge.KnowsWhereNeeded(true, false), "스파이는 어느 건물에 필요한지 모른다");
        Assert.IsFalse(SpyKnowledge.KnowsWhereNeeded(false, true));
        Assert.IsTrue(SpyKnowledge.KnowsWhereNeeded(false, false));
    }

    // ---------------- M 누가 든 재료 ----------------

    [Test]
    public void HeldMaterial_CountsForAnyActivePlayer_RegardlessOfTeam()
    {
        var active = new HashSet<int> { 1, 2 };
        var rule = new AnyActivePlayer(a => active.Contains(a));
        Assert.IsTrue(rule.Counts(1, false), "쿠키가 든 쿠키 재료");
        Assert.IsTrue(rule.Counts(2, false), "스파이가 든 쿠키 재료도 판에 남은 것");
        Assert.IsTrue(rule.Counts(1, true), "쿠키가 든 스파이 재료도");
        Assert.IsFalse(rule.Counts(9, false), "판을 떠난 사람(탈출·부서짐)은 세지 않는다");
    }

    // ---------------- R 1분 규칙(사용자 결정 2026-11-26: 열린 상자 → 없으면 닫힌 상자 위, 쌓기) ----------------

    // 상자 i는 x = i*10 자리, 위에 뜨는 자리 y = 1.1 + 층*0.9(EscapeAuthority와 같은 규칙의 가짜)
    private sealed class FakeRoom : IChestRoom
    {
        public EscapeState State;
        public readonly List<bool> spy = new List<bool>(), opened = new List<bool>();
        public readonly List<(int item, int chest)> put = new List<(int, int)>(), parked = new List<(int, int)>();
        public int AddChest(bool isSpy, bool isOpen) { spy.Add(isSpy); opened.Add(isOpen); return spy.Count - 1; }
        public Vector3 Top(int c, int level = 0) => new Vector3(c * 10, 1.1f + level * 0.9f, 0);
        public int ChestUnder(Vector3 p) { int c = Mathf.RoundToInt(p.x / 10f); return c >= 0 && c < spy.Count && Mathf.Abs(p.x - c * 10) < 0.6f && p.y > 0.7f ? c : -1; }
        public bool IsOpened(int c) => opened[c];
        private int OnTop(int c, int except) { int n = 0; for (int i = 0; i < State.Items.Count; i++) if (i != except && State.Items[i].Loc == ItemLocation.Ground && ChestUnder(State.Items[i].Pos) == c) n++; return n; }
        private bool Inside(int c) { foreach (var it in State.Items) if (it.Loc == ItemLocation.Chest && it.A == c) return true; return false; }
        public bool CanTakeIn(int c, int except) => opened[c] && !Inside(c) && OnTop(c, except) == 0;
        public int NearestOpenChest(bool isSpy, Vector3 from, int except)
        {
            int best = -1; float bd = float.MaxValue;
            for (int c = 0; c < spy.Count; c++) if (spy[c] == isSpy && CanTakeIn(c, except)) { float d = Mathf.Abs(from.x - c * 10); if (d < bd) { bd = d; best = c; } }
            return best;
        }
        public int PickClosedChest(bool isSpy)
        {
            int least = -1, n = int.MaxValue;
            for (int c = 0; c < spy.Count; c++) if (spy[c] == isSpy && !opened[c]) { int k = OnTop(c, -1); if (k < n) { n = k; least = c; } }
            return least;
        }
        public void PutInChest(int item, int chest)
        {
            put.Add((item, chest)); opened[chest] = false;
            var it = State.Items[item]; it.Loc = ItemLocation.Chest; it.A = chest; it.GroundAt = 0; State.Items[item] = it;
        }
        public void ParkOnChest(int item, int chest)
        {
            parked.Add((item, chest)); int level = OnTop(chest, item);
            var it = State.Items[item]; it.Loc = ItemLocation.Ground; it.Pos = Top(chest, level); it.GroundAt = 0; State.Items[item] = it;
        }
    }

    private const string HatId = "HeliHat";

    // 쓰기 창구(EscapeStateWriter)는 게임 어셈블리 안에서만 만든다 — 시험은 internal 생성자를 리플렉션으로 부른다(EscapeStateViewTests와 같다).
    private static EscapeStateWriter W(EscapeState s) =>
        (EscapeStateWriter)System.Activator.CreateInstance(typeof(EscapeStateWriter),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new object[] { s }, null);

    private static IdleItemReturner Returner() =>
        new IdleItemReturner(id => id.StartsWith("Spy"), id => id == HatId);

    private static int AddItem(EscapeState s, string id, ItemLocation loc, Vector3 pos, double groundAt = 0)
    {
        s.Items.Add(new EscapeState.Item { Id = id, Loc = loc, A = -1, B = -1, Pos = pos, GroundAt = groundAt });
        return s.Items.Count - 1;
    }

    [Test]
    public void IdleReturn_BoundaryIs60Seconds()
    {
        var it = new EscapeState.Item { Loc = ItemLocation.Ground, GroundAt = 100 };
        Assert.IsFalse(IdleItemReturner.IsIdle(it, 159.9));
        Assert.IsTrue(IdleItemReturner.IsIdle(it, 160.0));
        it.Loc = ItemLocation.Held;
        Assert.IsFalse(IdleItemReturner.IsIdle(it, 1000), "든 것은 돌아가지 않는다");
    }

    [Test]
    public void IdleReturn_SpyChestOpened_KitGoesBackIntoThatChest()
    {
        // 사용자 재현: 스파이 상자 하나만 열어 수리키트가 나옴 → 안 주움 → 1분 뒤 "그 상자"로(다른 안 연 스파이 상자 아님)
        var s = new EscapeState(); var room = new FakeRoom { State = s };
        for (int k = 0; k < 6; k++) room.AddChest(true, false);
        int opened = room.AddChest(true, true);
        int kit = AddItem(s, "SpyKit", ItemLocation.Ground, room.Top(opened));
        var r = Returner();
        r.Tick(W(s), room, 10.0);
        Assert.IsFalse(r.Tick(W(s), room, 69.0), "59초 — 아직");
        Assert.IsTrue(r.Tick(W(s), room, 70.0));
        CollectionAssert.AreEqual(new[] { (kit, opened) }, room.put);
        Assert.IsFalse(room.opened[opened], "들어가면 상자가 닫힌다");
        Assert.AreEqual(0.0, s.Items[kit].GroundAt);
    }

    [Test]
    public void IdleReturn_DroppedItem_GoesToNearestOpenChestOfSameKind()
    {
        var s = new EscapeState(); var room = new FakeRoom { State = s };
        int far = room.AddChest(false, true), spyOpen = room.AddChest(true, true), near = room.AddChest(false, true);
        int sugar = AddItem(s, "Sugar", ItemLocation.Ground, new Vector3(19, 0, 3));   // 바닥에 버림(상자 2 근처)
        var r = Returner(); r.Tick(W(s), room, 1.0); r.Tick(W(s), room, 61.0);
        CollectionAssert.AreEqual(new[] { (sugar, near) }, room.put, "같은 종류(일반) 중 가장 가까운 열린 상자 — 스파이 상자는 안 됨");
        Assert.IsTrue(room.opened[far] && room.opened[spyOpen]);
    }

    [Test]
    public void IdleReturn_OpenChestWithItsOwnItemFloating_IsFull()
    {
        var s = new EscapeState(); var room = new FakeRoom { State = s };
        int a = room.AddChest(false, true), closed = room.AddChest(false, false);
        int own = AddItem(s, "Gear", ItemLocation.Ground, room.Top(a), groundAt: 30);   // 상자 a의 물품이 위에 떠 있음(아직 30초)
        int junk = AddItem(s, "Bomb", ItemLocation.Ground, new Vector3(2, 0, 0), groundAt: 1);
        Returner().Tick(W(s), room, 61.0);
        CollectionAssert.IsEmpty(room.put, "자기 물품이 떠 있는 열린 상자는 차 있음");
        CollectionAssert.AreEqual(new[] { (junk, closed) }, room.parked, "열린 상자가 없으니 닫힌 상자 위");
        Assert.AreEqual(ItemLocation.Ground, s.Items[own].Loc);
    }

    [Test]
    public void IdleReturn_TooFewOpenChests_RestParkOnDifferentClosedChests_AndStayForever()
    {
        var s = new EscapeState(); var room = new FakeRoom { State = s };
        int open = room.AddChest(false, true), c1 = room.AddChest(false, false), c2 = room.AddChest(false, false);
        int x = AddItem(s, "Sugar", ItemLocation.Ground, new Vector3(1, 0, 5), 1);
        int y = AddItem(s, "Flour", ItemLocation.Ground, new Vector3(30, 0, 5), 1);
        int z = AddItem(s, "Milk", ItemLocation.Ground, new Vector3(40, 0, 5), 1);
        var r = Returner(); r.Tick(W(s), room, 61.0);
        Assert.AreEqual(1, room.put.Count, "열린 상자 하나에 하나");
        Assert.AreEqual(2, room.parked.Count);
        Assert.AreNotEqual(room.parked[0].chest, room.parked[1].chest, "물품마다 다른 닫힌 상자 위");
        Assert.IsFalse(r.Tick(W(s), room, 9999.0), "닫힌 상자 위 물품은 주울 때까지 그대로(시간 안 잼)");
        foreach (var (item, _) in room.parked) Assert.AreEqual(0.0, s.Items[item].GroundAt);
    }

    [Test]
    public void IdleReturn_StacksWhenMoreItemsThanClosedChests()
    {
        var s = new EscapeState(); var room = new FakeRoom { State = s };
        int only = room.AddChest(true, false);
        int a = AddItem(s, "SpyA", ItemLocation.Ground, new Vector3(50, 0, 0), 1), b = AddItem(s, "SpyB", ItemLocation.Ground, new Vector3(60, 0, 0), 1);
        Returner().Tick(W(s), room, 61.0);
        Assert.AreEqual(room.Top(only, 0).y, s.Items[a].Pos.y, 1e-4f);
        Assert.AreEqual(room.Top(only, 1).y, s.Items[b].Pos.y, 1e-4f, "두 번째는 한 칸 위");
    }

    [Test]
    public void IdleReturn_HeliHatStaysWhereItIs()
    {
        var s = new EscapeState(); var room = new FakeRoom { State = s };
        room.AddChest(false, true);
        AddItem(s, HatId, ItemLocation.Ground, new Vector3(3, 0, 0));
        var r = Returner(); r.Tick(W(s), room, 1.0);
        Assert.IsFalse(r.Tick(W(s), room, 500.0));
        CollectionAssert.IsEmpty(room.put); CollectionAssert.IsEmpty(room.parked);
    }

    [Test]
    public void IdleReturn_PickedUpResetsTimer()
    {
        var s = new EscapeState(); var room = new FakeRoom { State = s };
        room.AddChest(false, true);
        int i = AddItem(s, "Sugar", ItemLocation.Ground, new Vector3(3, 0, 0));
        var r = Returner();
        r.Tick(W(s), room, 0.5);
        var it = s.Items[i]; it.Loc = ItemLocation.Held; s.Items[i] = it;
        r.Tick(W(s), room, 50.0);
        Assert.AreEqual(0.0, s.Items[i].GroundAt);
        it = s.Items[i]; it.Loc = ItemLocation.Ground; s.Items[i] = it;
        r.Tick(W(s), room, 55.0);
        Assert.IsFalse(r.Tick(W(s), room, 100.0), "버린 때부터 다시 1분");
        Assert.IsTrue(r.Tick(W(s), room, 115.0));
    }

    [Test]
    public void IdleReturn_EscapeeItems_SameRuleImmediately()
    {
        var s = new EscapeState(); var room = new FakeRoom { State = s };
        int open = room.AddChest(false, true), closed = room.AddChest(false, false);
        int a = AddItem(s, "Sugar", ItemLocation.Held, new Vector3(2, 0, 0)), b = AddItem(s, "Flour", ItemLocation.Held, new Vector3(2, 0, 0));
        var r = Returner();
        Assert.IsTrue(r.ReturnNow(room, a, s.Items[a]));
        Assert.IsTrue(r.ReturnNow(room, b, s.Items[b]));
        CollectionAssert.AreEqual(new[] { (a, open) }, room.put);
        Assert.AreEqual(1, room.parked.Count, "남는 것은 닫힌 상자 위(방금 닫힌 상자도 닫힌 상자)");
        Assert.AreEqual(b, room.parked[0].item);
        Assert.IsFalse(room.opened[room.parked[0].chest]);
        _ = closed;
    }

    [Test]
    public void ReturnFx_PuffOnlyWhenItemReallyMoved()
    {
        Vector3 before = new Vector3(5, 0, 5);
        Assert.IsTrue(ItemReturnFx.Returned(before, new EscapeState.Item { Loc = ItemLocation.Chest }));
        Assert.IsTrue(ItemReturnFx.Returned(before, new EscapeState.Item { Loc = ItemLocation.Ground, Pos = before + Vector3.right * 10 }));
        Assert.IsFalse(ItemReturnFx.Returned(before, new EscapeState.Item { Loc = ItemLocation.Ground, Pos = before + Vector3.right * 0.2f }));
        Assert.IsFalse(ItemReturnFx.Returned(before, new EscapeState.Item { Loc = ItemLocation.Held }), "주운 것은 연기 없음");
    }

    // ---------------- 상태 형식 ----------------

    [Test]
    public void State_v15_RoundTripsGroundAtAndRainbowHits()
    {
        Assert.GreaterOrEqual(EscapeState.FormatVersion, 15, "v15 added Item.GroundAt and RainbowHits (v16 Slow.Kind)");
        var s = new EscapeState(); AddItem(s, "Sugar", ItemLocation.Ground, Vector3.zero);
        var it = s.Items[0]; it.GroundAt = 1234.5; s.Items[0] = it;
        s.Rainbows[0].Hits = 2;   // Request1202 P2 #19 칸 0
        EscapeState d = EscapeState.Decode(s.Encode());
        Assert.AreEqual(1234.5, d.Items[0].GroundAt, 1e-6);
        Assert.AreEqual(2, d.RainbowHits);
    }

    // ---------------- T 진저브레드 나선 지형 ----------------

    [Test]
    public void Gingerbread_HelixAndClockTowerAreKept()
    {
        DestructionRulesSO rules = DestructionRulesSO.Current;
        Assert.IsNotNull(rules);
        Assert.IsTrue(rules.KeepUnits.Contains("Helix_"), "나선 지형은 지하로 가는 유일한 길 — 부서지지 않는다");
        Assert.IsTrue(rules.KeepUnits.Contains("GIN_ClockTower"), "시계탑도 부서지지 않는다");
    }

    // ---------------- N 로비 안내 ----------------

    [Test]
    public void LobbyNotices_FourLinesInOrder()
    {
        EscapeTextsSO t = EscapeTextsSO.Current;
        Assert.AreEqual("게임에서 '접착 녹음기' 아이템을 사용하면", t.lobbyRecorderHint1a);
        // Assert.AreEqual("미리 녹음한 목소리를 분신에게 부착 시킬 수 있습니다.", t.lobbyRecorderHint1b);
        Assert.AreEqual("미리 녹음한 목소리를 분신에게 붙일 수 있어요.", t.lobbyRecorderHint1b); // Request1127 11부 문구 정리
        Assert.AreEqual("실제 게임에서 사용할 목소리를 지금 녹음해 주세요!", t.lobbyRecorderHint2);
        // StringAssert.Contains("마우스가 보입니다", t.cursorKeyHint);
        StringAssert.Contains("마우스가 보여요", t.cursorKeyHint);
        Assert.AreEqual(5f, LobbyNoticeSequencer.StartDelay);
        Assert.AreEqual(5f, LobbyNoticeSequencer.EachSeconds);
    }

    [Test]
    public void Version_BumpedForStateFormat15()
    {
        Assert.AreNotEqual("v028", UnityEditor.PlayerSettings.bundleVersion, "§110 형식 15(GroundAt·RainbowHits) → 새 버전");
    }

    // ---------------- W 무지개 상자 내려찍기 ----------------

    [Test]
    public void Slam_BlendFollowsTargetTopHeight()
    {
        Assert.AreEqual(0f, SlamRules.Blend(0.2f), 1e-4f, "아주 낮은 사물은 바닥용(허리 가장 많이 숙임)");
        Assert.AreEqual(0f, SlamRules.Blend(SlamRules.LowHand), 1e-4f);
        Assert.AreEqual(1f, SlamRules.Blend(SlamRules.HighHand), 1e-4f);
        Assert.AreEqual(1f, SlamRules.Blend(4f), 1e-4f);
        float chest = SlamRules.Blend(1.35f);
        Assert.That(chest, Is.InRange(0.2f, 0.5f), "무지개 상자 윗면(1.35 m)은 두 동작 사이");
    }

    [Test]
    public void Slam_StandPointIsStrikeDistanceFromTarget()
    {
        Vector3 target = new Vector3(10, 1.3f, 0), body = new Vector3(4, 0, 0);
        Vector3 stand = SlamRules.StandPoint(body, target);
        Assert.AreEqual(SlamRules.StrikeForward, Vector3.Distance(new Vector3(stand.x, 0, stand.z), new Vector3(target.x, 0, target.z)), 1e-3f);
        Assert.AreEqual(body.y, stand.y, 1e-4f, "높이는 그대로(발)");
        Assert.Less(stand.x, target.x, "몸이 있던 쪽에 선다");
        Assert.IsTrue(SlamRules.InStartRange(new Vector3(6, 0, 0), target), "4 m 앞");
        Assert.IsFalse(SlamRules.InStartRange(new Vector3(-5, 0, 0), target));
        Assert.IsTrue(SlamRules.IsLookingAt(Vector3.zero, Vector3.right, new Vector3(5, 1, 0)));
        Assert.IsFalse(SlamRules.IsLookingAt(Vector3.zero, Vector3.forward, new Vector3(5, 0, 0)), "옆을 보면 안 됨");
        Assert.Less(SlamRules.HitAt, SlamRules.Seconds);
    }

    [Test]
    public void RainbowHit_IntervalAndBreakOnThird()
    {
        Assert.AreEqual(3, EscapeAuthority.RainbowHitsToBreak);
        Assert.IsTrue(EscapeAuthority.RainbowHitAccepted(RainbowState.Closed, true, true, 10, 0));
        Assert.IsFalse(EscapeAuthority.RainbowHitAccepted(RainbowState.Closed, false, true, 10, 0), "술래만");
        Assert.IsFalse(EscapeAuthority.RainbowHitAccepted(RainbowState.Closed, true, false, 10, 0), "멀면 안 됨");
        Assert.IsFalse(EscapeAuthority.RainbowHitAccepted(RainbowState.Opened, true, true, 10, 0), "열린 상자는 못 부숨");
        Assert.IsFalse(EscapeAuthority.RainbowHitAccepted(RainbowState.Closed, true, true, 10, 10 + 0.5), "간격 안");
        Assert.Less(EscapeAuthority.RainbowHitInterval, SlamRules.Seconds, "다음 내려찍기는 받는다");
    }

    [Test]
    public void SlamGate_BlocksGrabDuringSlam()
    {
        var g = new MonsterActionGate();
        Assert.IsTrue(g.TryEnter(MonsterActionKind.Slam, 0f, SlamRules.Seconds + 0.5f));
        Assert.IsFalse(g.TryEnter(MonsterActionKind.Grab, 1f, 3f), "내려찍는 동안 잡기 안 됨");
        g.Leave(MonsterActionKind.Slam, 2f);
        Assert.IsTrue(g.TryEnter(MonsterActionKind.Grab, 2.31f, 3f));
    }


    [Test]
    public void RainbowAssets_ModelCracksFractureAnimatorSounds()
    {
        GameObject model = Resources.Load<GameObject>(RainbowChest.ModelResource);
        Assert.IsNotNull(model, "상자 모델 프리팹");
        foreach (string n in RainbowChest.CrackNames)
            Assert.IsTrue(model.GetComponentsInChildren<Transform>(true).Any(t => t.name == n), n);
        Assert.IsTrue(model.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Lid"), "뚜껑 경첩");
        FracturedModelSO set = Resources.Load<FracturedModelSO>(RainbowChest.FractureResource);
        Assert.IsNotNull(set); Assert.IsNotNull(set.Model); Assert.AreEqual(1, set.ClipCount);
        Assert.AreEqual(2f, set.Clip(0).length, 0.05f);
        var ctl = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Animation/MonsterAnimator.controller");
        Assert.IsTrue(ctl.parameters.Any(p => p.name == "SlamHeight" && p.type == AnimatorControllerParameterType.Float));
        Assert.IsTrue(ctl.parameters.Any(p => p.name == nameof(MonsterMoveState.Slam) && p.type == AnimatorControllerParameterType.Trigger));
        var slam = ctl.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Slam");
        Assert.IsNotNull(slam);
        var bt = slam.motion as UnityEditor.Animations.BlendTree;
        Assert.IsNotNull(bt); Assert.AreEqual(2, bt.children.Length);
        var cat = Resources.Load<SoundCatalogSO>(SoundCatalogSO.ResourcePath);
        var so = new UnityEditor.SerializedObject(cat); var e = so.FindProperty("entries");
        var ids = Enumerable.Range(0, e.arraySize).Select(i => e.GetArrayElementAtIndex(i)).Where(x => x.FindPropertyRelative("clips").arraySize > 0 && x.FindPropertyRelative("clips").GetArrayElementAtIndex(0).objectReferenceValue != null).Select(x => x.FindPropertyRelative("id").intValue).ToList();
        CollectionAssert.Contains(ids, (int)SoundId.RainbowSlamRoar);
        CollectionAssert.Contains(ids, (int)SoundId.RainbowChestBreak);
    }

    // ---------------- P 길이 끊기지 않는 맵 ----------------

    private static readonly string[] Maps = { "CandyForest", "ChocolateFactory", "CursedCandyCarnival", "GingerbreadVillage", "HeavenOfBakery" };

    [Test]   // 맵 5개를 열고 쿠키 길·거대 괴물 길을 굽는다(맵당 1~2초)
    public void AllMaps_AllTargetsReachable_EvenFullyDestroyed()
    {
        var fails = new List<string>();
        foreach (string map in Maps)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Maps/" + map + ".unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            MapReachabilityCheck.Result r = MapReachabilityCheck.Check(scene);
            Assert.Greater(r.Targets, 30, map + ": 목적지가 너무 적다(수집 실패?)");
            if (r.Unreachable.Count > 0) fails.Add(map + " now: " + string.Join(", ", r.Unreachable));
            if (r.UnreachableBroken.Count > 0) fails.Add(map + " all broken: " + string.Join(", ", r.UnreachableBroken));
        }
        Assert.IsEmpty(fails, string.Join("\n", fails));
    }
}
