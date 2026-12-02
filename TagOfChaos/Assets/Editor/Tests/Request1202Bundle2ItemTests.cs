using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Request1202Plan.md 2.6 묶음 ② escape-items 단계 — #15 분신술 폭탄(새 ToolKind·전략·에셋·상자, 분신 첫 경로), #14 사라진 AI 숨김, #16 대포 자동 조준 연결.
public class Request1202Bundle2ItemTests
{
    private const string ToolAsset = "Assets/03. SO/Escape/Tools/Tool_CloneBomb.asset";
    private const string ItemAsset = "Assets/03. SO/Escape/Items/Item_CloneBomb.asset";

    private static string Src(string p) => System.IO.File.ReadAllText("Assets/02. Scripts/" + p);

    // ---------------- #15 분신술 폭탄 ----------------

    [Test]
    public void CloneBomb_NewKindNumber_KeepsOldNumbers()
    {
        Assert.AreEqual(17, (int)ToolKind.CloneBomb, "next number after Paraglider (assets store the number)");
        Assert.AreEqual(16, (int)ToolKind.Paraglider);
        Assert.AreEqual(13, (int)ToolKind.ColaCannon);
    }

    [Test]
    public void CloneBomb_BehaviorRegistered_UsedInPlace()
    {
        Assert.IsTrue(ToolBehaviors.Default.Has(ToolKind.CloneBomb));
        IToolBehavior b = ToolBehaviors.Default.For(ToolKind.CloneBomb);
        Assert.IsInstanceOf<CloneBombBehavior>(b);
        Assert.IsTrue(b.UsedByClick, "left click");
        Assert.IsFalse(b.IsThrown, "not thrown");
        Assert.IsFalse(b.UsesAimView);
        Assert.IsFalse(b.CanHitMonster);
        Assert.IsFalse(b.CanHitDecoy);
        string src = Src("Escape/Tools/CloneBombBehavior.cs");
        StringAssert.Contains("host.SpawnClones(request.Sender, request.Pos)", src);
        StringAssert.Contains("user.UseOnSelf(slot)", src);
        StringAssert.Contains("SoundId.FlashBang", src, "everyone hears the pop");
        StringAssert.Contains("SearchBombFx.Burst", src, "smoke reused");
    }

    [Test]
    public void CloneBomb_AssetValues()
    {
        var tool = AssetDatabase.LoadAssetAtPath<ToolSO>(ToolAsset);
        Assert.IsNotNull(tool, ToolAsset);
        Assert.AreEqual(ToolKind.CloneBomb, tool.Kind);
        Assert.AreEqual(1, tool.Charges, "single use");
        Assert.IsNull(tool.Projectile, "not a thrown tool (ToolUse path)");
        var item = AssetDatabase.LoadAssetAtPath<ItemSO>(ItemAsset);
        Assert.IsNotNull(item, ItemAsset);
        Assert.AreEqual("CloneBomb", item.ItemId);
        Assert.AreSame(tool, item.Tool);
        Assert.IsTrue(item.IsTool);
        Assert.IsNotNull(item.Icon);
        Assert.IsNotNull(item.ModelPrefab);
        Assert.IsTrue(item.DisplayName.Any(ch => ch >= '가' && ch <= '힣'), "name from the asset");
    }

    [Test]
    public void CloneBomb_InSurvivorChest_AtRareWeight()
    {
        EscapeCatalogSO c = EscapeCatalogSO.Current;
        Assert.IsNotNull(c);
        ItemSO item = c.Find("CloneBomb");
        Assert.IsNotNull(item, "catalog items");
        var items = new List<ItemSO>(c.CookieItems);
        int i = items.IndexOf(item);
        Assert.GreaterOrEqual(i, 0, "survivor chest");
        int[] weights = c.CookieItemWeights.ToArray();
        Assert.AreEqual(weights.Min(), weights[i], "rare like pumpkin, flashbang, cola cannon");
        Assert.AreEqual(3, weights[i]);
    }

    // ---------------- #15 분신이 흩어짐 ----------------

    [Test]
    public void Clone_FirstRouteHeadsToScatterPoint()
    {
        var clone = new EscapeState.Decoy { Id = 9, Owner = 2, Pos = new Vector3(10, 1, -4), Yaw = 90f, Clone = true };
        Assert.IsTrue(DecoyRules.ScattersFirst(clone));
        Vector3 target = DecoyRules.ScatterTarget(clone);
        Assert.AreEqual(CloneBombRules.ScatterPoint(clone.Pos, clone.Yaw), target);
        Assert.AreEqual(CloneBombRules.ScatterDistance, Vector3.Distance(clone.Pos, target), 1e-3f);
        Assert.Greater(target.x, clone.Pos.x + 10f, "yaw 90 = +x");

        var normal = clone;
        normal.Clone = false;
        Assert.IsFalse(DecoyRules.ScattersFirst(normal), "normal AI thinks as before");
        var caught = clone;
        caught.CaughtBy = 3;
        caught.CaughtAt = 5;
        Assert.IsFalse(DecoyRules.ScattersFirst(caught));

        var dirs = new List<Vector3>();
        for (int k = 0; k < CloneBombRules.Count; k++)
        {
            var d = clone;
            d.Yaw = CloneBombRules.ScatterYaw(30f, k);
            dirs.Add((DecoyRules.ScatterTarget(d) - d.Pos).normalized);
        }
        for (int a = 0; a < dirs.Count; a++)
            for (int b = a + 1; b < dirs.Count; b++)
                Assert.AreEqual(120f, Vector3.Angle(dirs[a], dirs[b]), 0.1f, "three different directions");

        string brain = Src("Escape/DecoyAI/DecoyBrain.cs");
        StringAssert.Contains("DecoyRules.ScattersFirst(d)", brain);
        StringAssert.Contains("TryRoute(a, pos, hit.position, DecoyGait.Run", brain, "runs to the scatter point");
    }

    // ---------------- #14 사라진 AI 숨김 ----------------

    [Test]
    public void GoneDecoy_IsNotShown()
    {
        var free = new EscapeState.Decoy { Id = 1, Owner = 2 };
        Assert.IsTrue(DecoyPresenter.Shows(free, 1000));

        var grabbed = new EscapeState.Decoy { Id = 1, Owner = 2, CaughtBy = 4, CaughtAt = 100 };
        double gone = DecoyRespawnRules.GoneAt(grabbed);
        Assert.IsTrue(DecoyPresenter.Shows(grabbed, 100.5), "catch animation still shows");
        Assert.IsTrue(DecoyPresenter.Shows(grabbed, gone - 0.01));
        Assert.IsFalse(DecoyPresenter.Shows(grabbed, gone), "gone: hidden until it respawns with a new id");
        Assert.IsFalse(DecoyPresenter.Shows(grabbed, gone + 9), "late joiner does not see it");

        const double now = 50;
        var blast = new EscapeState.Decoy { Id = 1, Owner = 2, CaughtBy = -4, CaughtAt = now - EscapeAuthority.DecoyCatchSeconds };
        Assert.IsFalse(DecoyPresenter.Shows(blast, now), "bazooka: gone at once");

        string presenter = Src("Escape/DecoyPresenter.cs");
        StringAssert.Contains("if (!Shows(d, now)) { Hide(d.Id); continue; }", presenter, "not created when gone");
    }

    // ---------------- #16 대포 ----------------

    [Test]
    public void Cannon_SummonGoesThroughAutoAim_BoardSharesLanding()
    {
        string summon = Src("Escape/Tools/ColaCannonBehavior.cs");
        StringAssert.Contains("EscapeState.Cannon aimed = host.AimCannon(plain);", summon);
        StringAssert.Contains("writer.AddCannon(PickPlacement(plain, aimed, !turned || FitsAt(host.World, aimed.Pos, aimed.Yaw)));", summon);
        string board = Src("Escape/Requests/Items/CannonBoardHandler.cs");
        StringAssert.Contains("CannonAimRules.EdgeDistance(", board);
        StringAssert.Contains("CannonAimRules.TryLanding(", board);
        StringAssert.DoesNotContain("world.IsOutsideMap", board, "landing search lives in CannonAimRules only");
        StringAssert.Contains("Host.CannonBoardYaw(id, request.B)", board);
    }

    // 리뷰 Medium: 돌린 방향에 몸체·뒤 계단이 놓이지 않으면 미리 조준하지 않은 원래 대포(탑승 때 카메라 방향, 예전 그대로)
    [Test]
    public void Cannon_AimedYawThatDoesNotFit_FallsBackToRequestedYaw()
    {
        var plain = new EscapeState.Cannon { Id = 1, Owner = 2, Pos = Vector3.zero, Yaw = 30f };
        var aimed = plain;
        aimed.Yaw = 210f;
        aimed.AimYaw = 210f;
        aimed.Dest = new Vector3(0, 0, -40);
        EscapeState.Cannon fits = ColaCannonBehavior.PickPlacement(plain, aimed, true);
        Assert.AreEqual(210f, fits.Yaw);
        Assert.IsTrue(CannonAimRules.IsPreAimed(fits));
        EscapeState.Cannon blocked = ColaCannonBehavior.PickPlacement(plain, aimed, false);
        Assert.AreEqual(30f, blocked.Yaw, "summoned the way the user placed it");
        Assert.IsFalse(CannonAimRules.IsPreAimed(blocked), "no destination yet");
        Assert.AreEqual(77, CannonAimRules.BoardYaw(blocked, 77), "boarding uses the camera direction again");
        Assert.IsTrue(ColaCannonBehavior.StepsHeightFits(2f, 3.5f));
        Assert.IsFalse(ColaCannonBehavior.StepsHeightFits(2f, 3.6f), "steps on a ledge");
        Assert.IsFalse(ColaCannonBehavior.StepsHeightFits(2f, 0.4f), "steps over a drop");
    }

    [Test]
    public void Cannon_PreAimed_TurretDoesNotTurnOnBoard()
    {
        // 소환 때 Yaw = AimYaw, 탑승 때 방장이 같은 방향(BoardYaw)을 다시 쓴다 → 회전대 차이 0
        var c = new EscapeState.Cannon { Id = 1, Owner = 2, Pos = Vector3.zero, Yaw = 250f, AimYaw = 250f, Dest = new Vector3(0, 0, 40) };
        int board = CannonAimRules.BoardYaw(c, 17);
        Assert.AreEqual(250, board, "camera direction ignored");
        Assert.AreEqual(0f, ColaCannonRules.TurretYawAt(c.Yaw, board, 10, 13), 1e-4f);
    }
}
