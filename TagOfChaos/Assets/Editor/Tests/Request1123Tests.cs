using System.Collections.Generic;
using NUnit.Framework;

// Request1009Plan.md §89 — Heaven Of Bakery: 판마다 바뀌는 배치(MapLayout)·이름 바꾸기·주제 재료.
public class Request1123Tests
{
    [Test]
    public void Layout_SixDistinctSubMapOrders()   // §100.14 이제 24가지(이름은 그대로)
    {
        var seen = new HashSet<string>();
        foreach (int[] p in MapLayout.Permutations)
        {
            Assert.AreEqual(MapLayout.SubMapCount, p.Length);   // §100.14 네 섬(버터)
            var slots = new HashSet<int>(p);
            Assert.AreEqual(MapLayout.SubMapCount, slots.Count, "each sub-map exactly once");
            foreach (int i in p) Assert.That(i, Is.InRange(0, MapLayout.SubMapCount - 1));
            seen.Add(string.Join(",", p));
        }
        Assert.AreEqual(24, seen.Count, "4! orders");
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, MapLayout.Permutations[0], "order 0 = default layout");
    }

    [Test]
    public void Layout_RollAndDecodeStayInRange()
    {
        var rng = new System.Random(5);
        var orders = new HashSet<int>(); var lots = new HashSet<int>();
        for (int k = 0; k < 400; k++)
        {
            MapLayout.Layout l = MapLayout.Decode(MapLayout.Roll(rng));
            Assert.That(l.SubMapOrder, Is.InRange(0, MapLayout.Permutations.Length - 1));
            Assert.That(l.MaterialLot, Is.InRange(0, MapLayout.LotCount - 1));
            orders.Add(l.SubMapOrder); lots.Add(l.MaterialLot);
        }
        Assert.AreEqual(24, orders.Count, "all 24 orders appear");
        Assert.AreEqual(MapLayout.LotCount, lots.Count, "all lots appear");
        MapLayout.Layout bad = MapLayout.Decode(new[] { 99, -3 });
        Assert.AreEqual(MapLayout.Permutations.Length - 1, bad.SubMapOrder); Assert.AreEqual(0, bad.MaterialLot);
        Assert.AreEqual(0, MapLayout.Decode(null).SubMapOrder);
    }

    [Test]
    public void MapLayoutKey_IsRoundScopedRoomKey()
    {
        CollectionAssert.Contains(NetKeys.RoundRoomKeys, NetKeys.MapLayout, "cleared when the round ends");
        Assert.IsTrue(NetKeys.IsMasterKey(NetKeys.MapLayout, NetKeys.Target.Room), "only the master writes it");
    }
}
