using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 3a(AgentPlan.md 4.3): 읽기 보기(IEscapeStateView)는 같은 상태 객체를 복사 없이 보여 주고,
// 쓰기 창구(EscapeStateWriter)는 예전 직접 쓰기와 같은 결과를 남기며, 방장(IEscapeHost)이 같은 상태의 보기·창구를 내준다.
public class EscapeStateViewTests
{
    private static EscapeStateWriter NewWriter(EscapeState state) =>
        (EscapeStateWriter)Activator.CreateInstance(typeof(EscapeStateWriter), BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { state }, null);

    [Test]
    public void View_ListsAreReadOnlyAndSeventeen()
    {
        int lists = 0;
        foreach (PropertyInfo p in typeof(IEscapeStateView).GetProperties())
        {
            Type t = p.PropertyType;
            if (!t.IsGenericType) continue;
            Assert.AreEqual(typeof(IReadOnlyList<>), t.GetGenericTypeDefinition(), p.Name + " must be IReadOnlyList");
            lists++;
        }
        Assert.AreEqual(17, lists);   // Request1202 P2 #19 Rainbows
    }

    [Test]
    public void View_ShowsSameListsWithoutCopy()
    {
        var s = new EscapeState();
        IEscapeStateView v = s;
        Assert.AreSame(s.Items, v.Items);
        Assert.AreSame(s.Chests, v.Chests);
        Assert.AreSame(s.Buildings, v.Buildings);
        Assert.AreSame(s.RocketSlots, v.RocketSlots);
        Assert.AreSame(s.Escaped, v.Escaped);
        Assert.AreSame(s.Boarded, v.Boarded);
        Assert.AreSame(s.Flights, v.Flights);
        Assert.AreSame(s.Bombs, v.Bombs);
        Assert.AreSame(s.Decoys, v.Decoys);
        Assert.AreSame(s.Carriages, v.Carriages);
        Assert.AreSame(s.Cannons, v.Cannons);
        Assert.AreSame(s.Warps, v.Warps);
        Assert.AreSame(s.Puddles, v.Puddles);
        Assert.AreSame(s.Slows, v.Slows);
        Assert.AreSame(s.Glides, v.Glides);
        Assert.AreSame(s.SpyGifts, v.SpyGifts);
        Assert.AreSame(s.Rainbows, v.Rainbows);
    }

    [Test]
    public void View_ReadsValueFields()
    {
        var s = new EscapeState
        {
            Revision = 7, RocketAnchor = 2, OpenExits = 5, ExitsOpenedAt = 12.5, RequiredBuildings = 3, MaxRepairedCount = 2,
            RageSince = 40.0, NextId = 9, ChestResets = 1, ChestReset8Done = true,
        };
        s.Rainbows[1] = new EscapeState.RainbowBox { Anchor = 1, State = RainbowState.Opened, Hits = 2 };
        IEscapeStateView v = s;
        Assert.AreEqual(7, v.Revision);
        Assert.AreEqual(2, v.RocketAnchor);
        Assert.AreEqual(5, v.OpenExits);
        Assert.AreEqual(12.5, v.ExitsOpenedAt);
        Assert.AreEqual(3, v.RequiredBuildings);
        Assert.AreEqual(2, v.MaxRepairedCount);
        Assert.AreEqual(40.0, v.RageSince);
        Assert.AreEqual(1, v.Rainbows[1].Anchor);
        Assert.AreEqual(RainbowState.Opened, v.Rainbows[1].State);
        Assert.AreEqual(2, v.Rainbows[1].Hits);
        Assert.IsFalse(v.Rainbows[0].Placed);
        Assert.AreEqual(9, v.NextId);
        Assert.AreEqual(1, v.ChestResets);
        Assert.IsTrue(v.ChestReset8Done);
        Assert.IsTrue(v.ExitOpen(0));
        Assert.IsFalse(v.ExitOpen(1));
        Assert.IsTrue(v.AnyExitOpen);
    }

    [Test]
    public void Writer_HasNoPublicConstructor()
    {
        Assert.AreEqual(0, typeof(EscapeStateWriter).GetConstructors(BindingFlags.Instance | BindingFlags.Public).Length);
    }

    [Test]
    public void Writer_WritesLikeDirectAccess()
    {
        var s = new EscapeState { NextId = 4 };
        EscapeStateWriter w = NewWriter(s);
        Assert.AreSame(s, w.View);

        Assert.AreEqual(0, w.AddItem(new EscapeState.Item { Id = "a", Loc = ItemLocation.Held, A = 3, B = 1 }));
        Assert.AreEqual(1, w.AddItem(new EscapeState.Item { Id = "b", Loc = ItemLocation.Ground }));
        Assert.AreEqual(0, s.HeldItemAt(3, 1));
        w.SetItem(1, new EscapeState.Item { Id = "b", Loc = ItemLocation.Gone });
        Assert.AreEqual(ItemLocation.Gone, s.Items[1].Loc);

        Assert.AreEqual(4, w.TakeId());
        Assert.AreEqual(5, s.NextId);

        w.AddBuilding(new EscapeState.Building { MaterialId = "m", Active = true, ItemIndex = -1 });
        EscapeState.Building b = s.Buildings[0];
        b.Repairer = 3;
        w.SetBuilding(0, b);
        Assert.AreEqual(3, s.Buildings[0].Repairer);

        w.PlaceRainbow(1, 2);
        Assert.AreEqual(2, s.Rainbows[1].Anchor);
        Assert.AreEqual(RainbowState.Closed, s.Rainbows[1].State);
        Assert.AreEqual(0, s.Rainbows[1].Hits);
        Assert.AreEqual(1, w.AddRainbowHit(1));
        Assert.AreEqual(1, s.Rainbows[1].Hits);
        w.SetRainbow(1, RainbowState.Broken);
        Assert.AreEqual(RainbowState.Broken, s.Rainbows[1].State);
        Assert.IsFalse(s.Rainbows[0].Placed, "other box untouched");

        w.SetOpenExits(0b0101, 30.0);
        Assert.AreEqual(0b0101, s.OpenExits);
        Assert.AreEqual(30.0, s.ExitsOpenedAt);

        w.AddDecoy(new EscapeState.Decoy { Id = 1, Owner = 3 });
        w.AddDecoy(new EscapeState.Decoy { Id = 2, Owner = 3, CaughtBy = 9 });
        w.AddDecoy(new EscapeState.Decoy { Id = 3, Owner = 4 });
        Assert.AreEqual(1, w.RemoveAllDecoys(d => d.Owner == 3 && !d.Caught));
        Assert.AreEqual(2, s.Decoys.Count);
        w.ClearDecoys();
        Assert.AreEqual(0, s.Decoys.Count);

        w.AddEscaped(3);
        w.AddBoarded(4);
        Assert.IsTrue(s.HasEscaped(3));
        Assert.IsTrue(s.HasEscaped(4));

        w.AddGlide(new EscapeState.Glide { Actor = 3, At = 1.0 });
        Assert.AreEqual(0, s.GlideIndex(3));
        w.RemoveGlideAt(0);
        Assert.AreEqual(-1, s.GlideIndex(3));

        w.CountChestReset();
        w.MarkChestReset8Done();
        w.BumpRevision();
        Assert.AreEqual(1, s.ChestResets);
        Assert.IsTrue(s.ChestReset8Done);
        Assert.AreEqual(1, s.Revision);
    }

    [Test]
    public void Writer_RepairKitFollowsStateRule()
    {
        var s = new EscapeState();
        EscapeStateWriter w = NewWriter(s);
        w.AddRocketSlot(new EscapeState.Slot { Accepts = new[] { "x" }, ItemIndex = -1 });
        w.AddRocketSlot(new EscapeState.Slot { Accepts = new[] { "y" }, ItemIndex = -1 });
        Assert.IsTrue(w.ApplyRepairKit(null));
        Assert.IsTrue(s.RocketSlots[0].KitHalf && s.RocketSlots[1].KitHalf);
        Assert.IsTrue(w.ApplyRepairKit(slot => slot.Allows("x")));
        Assert.IsFalse(s.RocketSlots[0].Filled);
        Assert.IsTrue(s.RocketSlots[1].Filled);
    }

    [Test]
    public void Writer_KeepsSerializedFormat()
    {
        Assert.AreEqual(18, EscapeState.FormatVersion);
        var s = new EscapeState();
        EscapeStateWriter w = NewWriter(s);
        w.AddChest(new EscapeState.Chest { Anchor = 2, Spy = true });
        w.AddItem(new EscapeState.Item { Id = "a", Loc = ItemLocation.Chest, A = 0 });
        w.AddBomb(new EscapeState.Bomb { Id = w.TakeId(), Owner = 5, Building = -1, Site = -1 });
        w.SetRequiredBuildings(3);
        w.SetRocketAnchor(1);
        EscapeState copy = EscapeState.Decode(s.Encode());
        Assert.AreEqual(1, copy.Chests.Count);
        Assert.IsTrue(copy.Chests[0].Spy);
        Assert.AreEqual(0, copy.ItemInChest(0));
        Assert.AreEqual(0, copy.BombIndex(1));
        Assert.AreEqual(3, copy.RequiredBuildings);
        Assert.AreEqual(1, copy.RocketAnchor);
    }

    [Test]
    public void Host_ViewAndWriterFollowState()
    {
        EscapeCatalogSO catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        try
        {
            var authority = new EscapeAuthority(null, catalog, null);
            IEscapeHost host = authority;
            Assert.IsNull(host.View);
            Assert.IsNull(host.Writer);

            var adopted = new EscapeState();
            adopted.Items.Add(new EscapeState.Item { Id = "a", Loc = ItemLocation.Ground });
            authority.Adopt(adopted);
            Assert.AreSame(authority.State, host.View);
            Assert.AreSame(authority.State, host.Writer.View);
            Assert.AreSame(host.Writer, host.Writer, "Writer must be cached per state");

            host.Writer.AddEscaped(7);
            Assert.IsTrue(authority.State.HasEscaped(7));
            Assert.IsFalse(adopted.HasEscaped(7), "Adopt clones the state");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(catalog);
        }
    }

    // 3b: 오래 사는 Loot 객체(ChestDealer·IdleItemReturner)는 창구를 부를 때마다 받는다 — 같은 객체가 방장 교체(Adopt) 뒤 새 상태에 쓴다.
    [Test]
    public void Loot_WritesThroughTheWriterPassedEachCall()
    {
        var dealer = new ChestDealer(new ILootDemandSource[] { new CookieMaterialDemand() }, id => new EscapeState.Item { Id = id }, null);
        var reach = new NoReach();
        var before = new EscapeState();
        before.Buildings.Add(new EscapeState.Building { MaterialId = "M0", Active = true, ItemIndex = -1 });
        before.Chests.Add(new EscapeState.Chest { Anchor = 0 });
        EscapeState after = before.Clone();

        dealer.Deal(NewWriter(before), reach, new System.Random(1), essentialOnly: true);
        Assert.AreEqual(0, before.ItemInChest(0));
        Assert.IsTrue(before.Chests[0].Filled && !before.Chests[0].Opened);
        Assert.AreEqual(0, after.Items.Count, "the other state is untouched");

        dealer.Deal(NewWriter(after), reach, new System.Random(1), essentialOnly: true);
        Assert.AreEqual(0, after.ItemInChest(0), "same dealer writes into the new state");
        Assert.AreEqual(1, before.Items.Count);

        var returner = new IdleItemReturner(_ => false, _ => false);
        after.Items.Add(new EscapeState.Item { Id = "G", Loc = ItemLocation.Ground, A = -1, B = -1, Pos = new Vector3(100f, 0f, 0f) });
        Assert.IsTrue(returner.Tick(NewWriter(after), new NoRoom(), 5.0));
        Assert.AreEqual(5.0, after.Items[1].GroundAt, "first time on the ground stamps the time through the writer");
    }

    private sealed class NoReach : ILootReach
    {
        public int Reachable(string itemId, bool forSpy) => 0;
        public bool SpyPlaying => false;
        public int ActiveSpies => 0;
    }

    private sealed class NoRoom : IChestRoom
    {
        public int ChestUnder(Vector3 pos) => -1;
        public bool IsOpened(int chest) => false;
        public bool CanTakeIn(int chest, int exceptItem) => false;
        public int NearestOpenChest(bool spy, Vector3 from, int exceptItem) => -1;
        public int PickClosedChest(bool spy) => -1;
        public void PutInChest(int item, int chest) { }
        public void ParkOnChest(int item, int chest) { }
    }
}
