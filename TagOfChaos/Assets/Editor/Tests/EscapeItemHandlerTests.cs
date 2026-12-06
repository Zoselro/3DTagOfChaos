using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 1c 아이템 요청 처리기 시험(AgentPlan.md 4.1·10.2 ②). 주인: escape-items.
// 19종이 진짜 처리기로 등록됐는지, 자격 검사·의심 이동 검사 표, 사람별 표 비우기를 본다.
public class EscapeItemHandlerTests
{
    // Op → (처리기 형, RequiresActiveEscaper, NeedsTrustedPosition). 예전 EscapeAuthority 메서드의 첫 검사 줄과 NeedsTrustedPosition 표 그대로.
    private static readonly Dictionary<EscapeOp, (System.Type type, bool active, bool trusted)> Expected =
        new Dictionary<EscapeOp, (System.Type, bool, bool)>
        {
            { EscapeOp.PickUp, (typeof(PickUpHandler), true, true) },
            { EscapeOp.Drop, (typeof(DropHandler), false, false) },
            { EscapeOp.DropAll, (typeof(DropAllHandler), false, false) },
            { EscapeOp.ToolUse, (typeof(ToolUseHandler), true, true) },
            { EscapeOp.Throw, (typeof(ThrowHandler), false, true) },
            { EscapeOp.HatFly, (typeof(HatFlyHandler), true, false) },
            { EscapeOp.HatEscape, (typeof(HatEscapeHandler), true, true) },
            { EscapeOp.PlaceBomb, (typeof(PlaceBombHandler), false, true) },
            { EscapeOp.RemoveBomb, (typeof(RemoveBombHandler), false, false) },
            { EscapeOp.CageMash, (typeof(CageMashHandler), true, true) },
            { EscapeOp.DecoyCatch, (typeof(DecoyCatchHandler), false, true) },
            { EscapeOp.CarriageBoard, (typeof(CarriageBoardHandler), true, true) },
            { EscapeOp.CannonBoard, (typeof(CannonBoardHandler), true, true) },
            { EscapeOp.SkyCannonBoard, (typeof(SkyCannonBoardHandler), true, true) },
            { EscapeOp.MonsterWarp, (typeof(MonsterWarpHandler), false, true) },
            { EscapeOp.GlideOpen, (typeof(GlideOpenHandler), true, true) },
            { EscapeOp.GlideClose, (typeof(GlideCloseHandler), false, true) },
            { EscapeOp.FellFromSky, (typeof(FellFromSkyHandler), true, true) },
            { EscapeOp.SearchBomb, (typeof(SearchBombHandler), false, true) },
        };

    private static EscapeAuthority NewAuthority(out EscapeCatalogSO catalog)
    {
        catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        return new EscapeAuthority(null, catalog, null);
    }

    // EscapeAuthority의 처리기 표(비공개)를 읽는다 — 이름이 바뀌면 여기서 바로 알 수 있게 Assert로 막는다.
    private static Dictionary<EscapeOp, IEscapeRequestHandler> HandlersOf(EscapeAuthority authority)
    {
        FieldInfo field = typeof(EscapeAuthority).GetField("handlers", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "EscapeAuthority.handlers field not found");
        var table = field.GetValue(authority) as Dictionary<EscapeOp, IEscapeRequestHandler>;
        Assert.IsNotNull(table, "EscapeAuthority.handlers has an unexpected type");
        return table;
    }

    private static bool RequiresActive(IEscapeRequestHandler handler)
    {
        PropertyInfo prop = typeof(EscapeRequestHandler).GetProperty("RequiresActiveEscaper", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(prop, "EscapeRequestHandler.RequiresActiveEscaper not found");
        return (bool)prop.GetValue(handler);
    }

    private static Dictionary<int, float> Table(object owner, string name)
    {
        FieldInfo field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, owner.GetType().Name + "." + name + " not found");
        return (Dictionary<int, float>)field.GetValue(owner);
    }

    [Test]
    public void ItemOps_AreRegisteredAsRealHandlers()
    {
        EscapeAuthority authority = NewAuthority(out EscapeCatalogSO catalog);
        try
        {
            Dictionary<EscapeOp, IEscapeRequestHandler> table = HandlersOf(authority);
            Assert.AreEqual(19, Expected.Count);
            foreach (KeyValuePair<EscapeOp, (System.Type type, bool active, bool trusted)> e in Expected)
            {
                Assert.IsTrue(table.TryGetValue(e.Key, out IEscapeRequestHandler handler), "No handler for " + e.Key);
                Assert.AreEqual(e.Value.type, handler.GetType(), "Wrong handler type for " + e.Key);
                Assert.AreEqual(e.Key, handler.Op, "Handler Op mismatch for " + e.Key);
                Assert.IsTrue(handler.GetType().IsSealed, e.Key + " handler should be sealed");
            }
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void ItemHandlers_ActiveEscaperAndTrustedTables_MatchOldAuthority()
    {
        EscapeAuthority authority = NewAuthority(out EscapeCatalogSO catalog);
        try
        {
            Dictionary<EscapeOp, IEscapeRequestHandler> table = HandlersOf(authority);
            foreach (KeyValuePair<EscapeOp, (System.Type type, bool active, bool trusted)> e in Expected)
            {
                IEscapeRequestHandler handler = table[e.Key];
                Assert.AreEqual(e.Value.active, RequiresActive(handler), "RequiresActiveEscaper mismatch for " + e.Key);
                Assert.AreEqual(e.Value.trusted, handler.NeedsTrustedPosition, "NeedsTrustedPosition mismatch for " + e.Key);
                Assert.AreEqual(e.Value.trusted, authority.NeedsTrusted(e.Key), "NeedsTrusted mismatch for " + e.Key);
            }
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void PlayerScopedItemHandlers_AreTheOnesWithPerPlayerTables()
    {
        EscapeAuthority authority = NewAuthority(out EscapeCatalogSO catalog);
        try
        {
            Dictionary<EscapeOp, IEscapeRequestHandler> table = HandlersOf(authority);
            var scoped = new HashSet<EscapeOp> { EscapeOp.CageMash, EscapeOp.MonsterWarp, EscapeOp.Throw };
            foreach (EscapeOp op in Expected.Keys)
                Assert.AreEqual(scoped.Contains(op), table[op] is IPlayerScoped, "IPlayerScoped mismatch for " + op);
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void CageMash_Forget_RemovesOnlyThatPlayer()
    {
        var handler = new CageMashHandler(null);
        Dictionary<int, float> mashAt = Table(handler, "mashAt");
        mashAt[1] = 1f;
        mashAt[2] = 2f;
        handler.Forget(1);
        Assert.IsFalse(mashAt.ContainsKey(1));
        Assert.IsTrue(mashAt.ContainsKey(2));
        handler.ForgetAll();
        Assert.AreEqual(0, mashAt.Count);
    }

    [Test]
    public void MonsterWarp_Forget_RemovesOnlyThatPlayer()
    {
        var handler = new MonsterWarpHandler(null);
        Dictionary<int, float> ready = Table(handler, "warpReadyAt");
        ready[1] = 1f;
        ready[2] = 2f;
        handler.Forget(1);
        Assert.IsFalse(ready.ContainsKey(1));
        Assert.IsTrue(ready.ContainsKey(2));
        handler.ForgetAll();
        Assert.AreEqual(0, ready.Count);
    }

    private static EscapeState WarpState(int actor, double at)
    {
        var s = new EscapeState();
        s.Warps.Add(new EscapeState.Warp { Actor = actor, Building = 1, At = at });
        return s;
    }

    [Test]
    public void MonsterWarp_Accepted_OnlyMyEntryAfterTheRequest()
    {
        Assert.IsFalse(MonsterWarpRules.Accepted(null, 3, 100), "no state");
        Assert.IsFalse(MonsterWarpRules.Accepted(new EscapeState(), 3, 100), "no entry");
        Assert.IsTrue(MonsterWarpRules.Accepted(WarpState(3, 100 + MonsterWarpRules.Lead), 3, 100), "my entry after the request");
        Assert.IsFalse(MonsterWarpRules.Accepted(WarpState(2, 100 + MonsterWarpRules.Lead), 3, 100), "other monster");
        Assert.IsFalse(MonsterWarpRules.Accepted(WarpState(3, 90), 3, 100), "older entry");
    }

    [Test]
    public void MonsterWarp_ShouldRollBack_OnlyAfterConfirmWindowWithoutEntry()
    {
        float t0 = 50f;
        Assert.AreEqual(MonsterWarpRules.Lead + MonsterWarpRules.ConfirmSlack, MonsterWarpRules.ConfirmSeconds, 1e-6f);
        Assert.IsFalse(MonsterWarpRules.ShouldRollBack(false, false, t0 + 10f, t0), "nothing pending");
        Assert.IsFalse(MonsterWarpRules.ShouldRollBack(true, false, t0 + MonsterWarpRules.ConfirmSeconds - 0.01f, t0), "still waiting");
        Assert.IsTrue(MonsterWarpRules.ShouldRollBack(true, false, t0 + MonsterWarpRules.ConfirmSeconds, t0), "rejected: roll back");
        Assert.IsFalse(MonsterWarpRules.ShouldRollBack(true, true, t0 + 10f, t0), "accepted: keep");
    }

    [Test]
    public void MonsterWarp_HostRejectsInProgress_FromStateOnly()
    {
        Assert.IsFalse(MonsterWarpRules.HostRejectsInProgress(null, 3, 100), "no state");
        Assert.IsFalse(MonsterWarpRules.HostRejectsInProgress(new EscapeState(), 3, 100), "no entry");
        EscapeState s = WarpState(3, 100);
        Assert.IsTrue(MonsterWarpRules.HostRejectsInProgress(s, 3, 99.9), "entry before the show");
        Assert.IsTrue(MonsterWarpRules.HostRejectsInProgress(s, 3, 101), "locked during the show");
        Assert.IsTrue(MonsterWarpRules.HostRejectsInProgress(s, 3, 100 + MonsterWarpRules.TotalSeconds + 1), "entry still kept after the show");
        Assert.IsFalse(MonsterWarpRules.HostRejectsInProgress(s, 2, 101), "other monster");
    }

    [Test]
    public void MonsterWarp_EntryKeptUntilCooldownEnds()
    {
        var w = new EscapeState.Warp { Actor = 3, Building = 1, At = 100 };
        float cd = MonsterWarpRules.Cooldown;
        Assert.AreEqual(MonsterWarpRules.ReadyClock(w, cd), MonsterWarpRules.RemoveAt(w, cd), 1e-9, "kept until the cooldown ends");
        float rage = MonsterWarpRules.Cooldown * LastIngredientRage.Cooldown;
        Assert.AreEqual(MonsterWarpRules.ReadyClock(w, rage), MonsterWarpRules.RemoveAt(w, rage), 1e-9, "rage cooldown");
        Assert.AreEqual(MonsterWarpRules.ShowOverAt(w), MonsterWarpRules.RemoveAt(w, 0f), 1e-9, "never before the show ends");
        Assert.Greater(MonsterWarpRules.RemoveAt(w, cd), MonsterWarpRules.ShowOverAt(w));
    }

    [Test]
    public void MonsterWarp_HostRejectsDuringCooldown_AfterMigration()
    {
        EscapeState s = WarpState(3, 100);
        s.Buildings.Add(new EscapeState.Building { MaterialId = "Oil", Active = true, ItemIndex = 0 });
        s.Buildings.Add(new EscapeState.Building { MaterialId = "Egg", Active = true, ItemIndex = 1 });
        float cd = MonsterWarpRules.Cooldown;
        double ready = MonsterWarpRules.ReadyClock(s.Warps[0], cd);
        System.Func<double, bool> rejectsAt = now =>
        {
            s.Warps.RemoveAll(x => now >= MonsterWarpRules.RemoveAt(x, cd));
            return MonsterWarpRules.HostRejectsInProgress(s, 3, now);
        };
        Assert.IsTrue(rejectsAt(MonsterWarpRules.ShowOverAt(s.Warps[0]) + 1), "old gap: show over, cooldown left");
        Assert.IsTrue(rejectsAt(ready - 0.01), "just before the cooldown ends");
        Assert.IsFalse(rejectsAt(ready), "cooldown over: entry removed");
        Assert.AreEqual(0, s.Warps.Count);
    }

    [Test]
    public void MonsterWarp_LeftoverEntry_NotDrawnAndDoesNotHoldTheBuilding()
    {
        var w = new EscapeState.Warp { Actor = 3, Building = 1, At = 100 };
        double over = MonsterWarpRules.ShowOverAt(w);
        Assert.AreEqual(MonsterWarpRules.Phase.Out, MonsterWarpRules.PhaseAt(w, over - 0.01));
        Assert.AreEqual(MonsterWarpRules.Phase.Done, MonsterWarpRules.PhaseAt(w, over));
        Assert.AreEqual(MonsterWarpRules.Phase.Done, MonsterWarpRules.PhaseAt(w, MonsterWarpRules.RemoveAt(w, MonsterWarpRules.Cooldown) - 0.01), "leftover is Done");
        Assert.IsFalse(MonsterWarpRules.BodyHidden(w, over + 1, true), "body not hidden again");
        Assert.IsFalse(MonsterWarpRules.WalkingAt(w, over + 1, false), "no walking again");
        Assert.AreEqual(0f, MonsterWarpRules.Fade01(w, over + 1), "no fade again");
        Assert.AreEqual(0f, MonsterWarpRules.KnockShake(w, over + 1), "no rattle again");
        Assert.IsFalse(MonsterWarpRules.Locked(w, over + 1));
        Assert.IsTrue(MonsterWarpRules.ArrivingAt(w, over + 0.1), "door still closing");
        Assert.IsFalse(MonsterWarpRules.ArrivingAt(w, MonsterWarpRules.ClosedAt(w)), "door closed: building free for the door template");
        Assert.AreEqual(0f, MonsterWarpRules.DoorOpen(w, MonsterWarpRules.ClosedAt(w)), "closed for good");
        Assert.AreEqual(0f, MonsterWarpRules.DoorOpen(w, MonsterWarpRules.RemoveAt(w, MonsterWarpRules.Cooldown) - 0.01), "never reopens");
        var s = new EscapeState();
        s.Buildings.Add(new EscapeState.Building { MaterialId = "Oil", Active = true, ItemIndex = 0 });
        s.Buildings.Add(new EscapeState.Building { MaterialId = "Egg", Active = true, ItemIndex = 1 });
        s.Warps.Add(w);
        Assert.IsTrue(MonsterWarpRules.CanPick(s, 1), "another monster can pick the same building");
        Assert.IsTrue(MonsterWarpRules.Allows(s, 4, 1, true, true, 20f, 10f), "another monster allowed during the leftover");
        Assert.IsFalse(MonsterWarpRules.Allows(s, 3, 1, true, true, 20f, 10f), "the same monster still waits");
    }

    [Test]
    public void MonsterWarp_Handler_AsksStateBeforeItsOwnTable()
    {
        string src = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "02. Scripts/Escape/Requests/Items/MonsterWarpHandler.cs"));
        int busy = src.IndexOf("MonsterWarpRules.HostRejectsInProgress(state, actor, Net.Clock.Time)", System.StringComparison.Ordinal);
        int allows = src.IndexOf("MonsterWarpRules.AllowsUnsealed(", System.StringComparison.Ordinal);
        Assert.GreaterOrEqual(busy, 0, "state check present");
        Assert.Less(busy, allows, "state check before the cooldown table check");
    }

    [Test]
    public void Throw_Forget_RemovesOnlyThatPlayersMonsterCooldowns()
    {
        var handler = new ThrowHandler(null);
        Assert.IsInstanceOf<IApprovedUseListener>(handler, "ThrowHandler must listen for approved uses");
        Dictionary<int, float> search = Table(handler, "searchReadyAt");
        Dictionary<int, float> bazooka = Table(handler, "bazookaReadyAt");
        search[1] = 1f;
        search[2] = 2f;
        bazooka[1] = 1f;
        bazooka[2] = 2f;
        handler.Forget(1);
        Assert.IsFalse(search.ContainsKey(1));
        Assert.IsFalse(bazooka.ContainsKey(1));
        Assert.IsTrue(search.ContainsKey(2));
        Assert.IsTrue(bazooka.ContainsKey(2));
        handler.ForgetAll();
        Assert.AreEqual(0, search.Count);
        Assert.AreEqual(0, bazooka.Count);
    }

    [Test]
    public void ItemRequestRules_DecoyRejectText_MatchesOldFormat()
    {
        Assert.AreEqual("7|Trapped", ItemRequestRules.DecoyRejectText(7, "Trapped"));
        Assert.AreEqual("7", ItemRequestRules.DecoyRejectText(7, null));
        Assert.AreEqual("7", ItemRequestRules.DecoyRejectText(7, ""));
    }
}
