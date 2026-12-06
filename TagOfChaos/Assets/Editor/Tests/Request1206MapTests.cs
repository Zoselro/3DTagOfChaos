using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Request1202Plan.md §5 Request1206 — B5 문 통로 끝 판·문지방, 버터 공장 계단·실내·선반, 진저브레드 빛 판, 술래 해치 자리 타일, 사탕숲 문짝 무늬.
// 순수 계산 시험은 바로, 프리팹·씬 시험은 에디터 단계(메뉴 실행) 뒤에 통과한다.
public class Request1206MapTests
{
    private static readonly string[] B5Maps = MeshyBuildingSetup.Maps;
    private const string Butter = "HeavenOfBakery";

    // ---------------------------------------------------------------- 순수 계산

    private static FifthBuildingReshape.DoorFrame Frame() => new FifthBuildingReshape.DoorFrame(2, 5.61f, -2.42f, 2.42f, 2.7f, 7.7f, 5.2f, 1f, 2.7f);

    private static Mesh DoorwayMesh()
    {
        var v = new List<Vector3>
        {
            new Vector3(2.6f, 2.7f, 4.95f), new Vector3(2.6f, 7.7f, 4.95f), new Vector3(-2.6f, 7.7f, 4.95f), new Vector3(-2.6f, 2.7f, 4.95f),   // 통로 끝 판(+Z)
            new Vector3(2.6f, 2.7f, 5.9f), new Vector3(-2.6f, 2.7f, 5.9f),                                                                     // 통로 바닥 앞끝
            new Vector3(2.6f, 2.7f, 4.95f), new Vector3(2.6f, 7.7f, 4.95f), new Vector3(2.6f, 2.7f, 5.9f),                                     // 통로 옆벽(−X)
            new Vector3(1f, 2.7f, 0f), new Vector3(1f, 2.7f, 1f), new Vector3(2f, 2.7f, 0f),                                                   // 실내 깊은 곳 바닥 조각
        };
        var m = new Mesh();
        m.SetVertices(v);
        m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3, 4, 6, 3, 3, 5, 4, 8, 7, 6, 9, 10, 11 }, 0);
        m.RecalculateNormals();
        return m;
    }

    [Test]
    public void DoorwayCut_RemovesEndPanel_AndTrimsThresholdToFrontWall()
    {
        Mesh src = DoorwayMesh();
        Mesh cut = FifthBuildingReshape.CutDoorwayMesh(src, Matrix4x4.identity, Frame(), "cut", out int caps, out int floor);
        Assert.NotNull(cut);
        Assert.AreEqual(2, caps, "end panel = two big triangles");
        Assert.AreEqual(2, floor, "threshold triangles trimmed");
        Vector3[] v = cut.vertices; int[] t = cut.triangles;
        Assert.AreEqual(4 * 3, t.Length, "two threshold + side wall + deep floor left");
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
            Vector3 n = MeshEditKit.Normal(a, b, c);
            Assert.IsFalse(Mathf.Abs(n.z) > 0.99f && MeshEditKit.Area(a, b, c) > 4f, "no end panel");
            if (n.y > 0.99f && (a.z + b.z + c.z) / 3f > 3f) Assert.GreaterOrEqual(Mathf.Min(a.z, b.z, c.z), 5.2f - 1e-4f, "threshold stops at the front wall line");
        }
        Assert.IsNull(FifthBuildingReshape.CutDoorwayMesh(cut, Matrix4x4.identity, Frame(), "again", out _, out _), "second run changes nothing");
        Object.DestroyImmediate(src); Object.DestroyImmediate(cut);
    }

    [Test]
    public void StairPush_KeepsSlopeWithinGiantLimit()
    {
        float push = FifthBuildingReshape.StairPush(6.43f, 13.5f, 2.3f, 30f);
        Assert.AreEqual(2.3f, push, 1e-4f);
        Assert.LessOrEqual(Mathf.Atan2(6.43f, 13.5f - push) * Mathf.Rad2Deg, 30f);
        float capped = FifthBuildingReshape.StairPush(6.43f, 13.5f, 5f, 30f);
        Assert.AreEqual(30f, Mathf.Atan2(6.43f, 13.5f - capped) * Mathf.Rad2Deg, 0.01f, "longer target is capped by the slope limit");
    }

    [Test]
    public void PushAlongStairs_TopFixed_FootMovesBack()
    {
        Vector3 top = new Vector3(0f, 10f, 0f), dir = Vector3.forward;
        Assert.AreEqual(top, FifthBuildingReshape.PushAlongStairs(top, top, dir, 10f, 2f));
        Assert.AreEqual(8f, FifthBuildingReshape.PushAlongStairs(new Vector3(0f, 0f, 10f), top, dir, 10f, 2f).z, 1e-4f);
        Assert.AreEqual(4f, FifthBuildingReshape.PushAlongStairs(new Vector3(1f, 5f, 5f), top, dir, 10f, 2f).z, 1e-4f);
        Assert.AreEqual(9f, FifthBuildingReshape.PushAlongStairs(new Vector3(0f, 0f, 11f), top, dir, 10f, 2f).z, 1e-4f, "past the foot = same push");
        Assert.AreEqual(-1f, FifthBuildingReshape.PushAlongStairs(new Vector3(0f, 0f, -1f), top, dir, 10f, 2f).z, 1e-4f, "behind the top untouched");
    }

    [Test]
    public void EastGrow_NeverPushesWallThroughShell()
    {
        Assert.AreEqual(2.5f, FifthBuildingReshape.EastGrow(5f, 2.5f), 1e-4f);
        Assert.AreEqual(0.95f - FifthBuildingReshape.WallThickness - FifthBuildingReshape.ShellMargin, FifthBuildingReshape.EastGrow(0.95f, 2.5f), 1e-4f);
        Assert.AreEqual(0f, FifthBuildingReshape.EastGrow(0.2f, 2.5f));
    }

    [Test]
    public void HatchTileClear_CutsOnlyTrianglesInsideTheRoundFrame()
    {
        Vector2 o = Vector2.zero; const float r = 2.2f;
        Assert.IsTrue(HatchTileClear.ShouldCut(new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0f, 0.3f), o, r));
        Assert.IsTrue(HatchTileClear.ShouldCut(new Vector2(1.9f, 0f), new Vector2(2.21f, 0f), new Vector2(1.9f, 0.3f), o, r), "touching the rim");
        Assert.IsFalse(HatchTileClear.ShouldCut(new Vector2(1.6f, 1.6f), new Vector2(1.9f, 1.6f), new Vector2(1.6f, 1.9f), o, r), "square corner outside the round frame = would leave a hole");
        Assert.IsFalse(HatchTileClear.ShouldCut(new Vector2(2.1f, 0f), new Vector2(2.5f, 0f), new Vector2(2.1f, 0.3f), o, r), "sticks out of the frame");
        Assert.IsFalse(HatchTileClear.ShouldCut(new Vector2(-4f, -4f), new Vector2(4f, -4f), new Vector2(0f, 6f), o, r), "big ground triangle");
    }

    [Test]
    public void DecalLift_MovesOnlyDecalAlongNormal()
    {
        var m = new Mesh();
        m.SetVertices(new List<Vector3> { Vector3.zero, Vector3.right, Vector3.up, new Vector3(1f, 1f, 0f) });
        m.SetNormals(new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
        m.subMeshCount = 2;
        m.SetTriangles(new[] { 0, 2, 1 }, 0);
        m.SetTriangles(new[] { 1, 2, 3 }, 1);   // 1·2를 같이 쓴다
        Mesh lifted = MonsterDoorDecalLift.LiftSubMesh(m, 1, 0.001f, "lifted");
        Vector3[] v = lifted.vertices;
        foreach (int i in lifted.GetTriangles(0)) Assert.AreEqual(0f, v[i].z, 1e-6f, "door face stays");
        foreach (int i in lifted.GetTriangles(1)) Assert.AreEqual(-0.001f, v[i].z, 1e-6f, "decal 1 mm off along its normal");
        Object.DestroyImmediate(m); Object.DestroyImmediate(lifted);
    }

    [Test]
    public void GingerbreadGlowQuads_ClearOfFloorAndPad()
    {
        Assert.That(GingerbreadVillageMapBuilder.DoorGlowLift, Is.InRange(0.18f, 0.20f));
        Assert.That(GingerbreadVillageMapBuilder.ElevatorGlowLift, Is.InRange(0.13f, 0.14f));
        var room = new GameObject("MonsterRoom");
        var glow = new GameObject("DoorGlow_0"); glow.transform.SetParent(room.transform);
        var other = new GameObject("DoorGlow_1");
        try
        {
            Assert.AreEqual(GingerbreadVillageMapBuilder.DoorGlowLift, GingerbreadVillageMapBuilder.GlowLiftFor(glow.transform));
            Assert.AreEqual(-1f, GingerbreadVillageMapBuilder.GlowLiftFor(other.transform), "not under the monster room");
        }
        finally { Object.DestroyImmediate(room); Object.DestroyImmediate(other); }
    }

    [Test]
    public void OutwardOnlyClip_StairsLeafTakesOutwardCurve_OtherLeafKeepsInward()
    {
        var open = AssetDatabase.LoadAssetAtPath<AnimationClip>(DoorLeafOutwardOnly.OpenClip);
        var openOut = AssetDatabase.LoadAssetAtPath<AnimationClip>(DoorLeafOutwardOnly.OpenOutClip);
        AnimationClip mixed = DoorLeafOutwardOnly.MixClip(open, openOut, "Leaf_R", "mixed");
        try
        {
            Assert.AreEqual(EndYaw(openOut, "Leaf_R"), EndYaw(mixed, "Leaf_R"), 1e-3f, "Leaf_R opens outward");
            Assert.AreEqual(EndYaw(open, "Leaf_L"), EndYaw(mixed, "Leaf_L"), 1e-3f, "Leaf_L still opens inward");
            Assert.AreNotEqual(Mathf.Sign(EndYaw(open, "Leaf_R")), Mathf.Sign(EndYaw(mixed, "Leaf_R")));
        }
        finally { Object.DestroyImmediate(mixed); }
    }

    private static float EndYaw(AnimationClip clip, string path)
    {
        EditorCurveBinding b = AnimationUtility.GetCurveBindings(clip).First(x => x.path == path && x.propertyName.EndsWith(".y"));
        AnimationCurve c = AnimationUtility.GetEditorCurve(clip, b);
        return c.Evaluate(c.keys[c.length - 1].time);
    }

    // ---------------------------------------------------------------- 프리팹·씬(에디터 단계 뒤)

    private static void AssertDoorwayClean(Transform root, string map, string where)
    {
        Assert.IsTrue(FifthBuildingReshape.TryFrame(root, out FifthBuildingReshape.DoorFrame f), where + " door frame");
        MeshFilter shell = root.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "B5_" + map && m.GetComponent<MeshRenderer>() != null);
        Matrix4x4 toRoot = root.worldToLocalMatrix * shell.transform.localToWorldMatrix;
        Mesh again = FifthBuildingReshape.CutDoorwayMesh(shell.sharedMesh, toRoot, f, "check", out int caps, out int floor);
        if (again != null) Object.DestroyImmediate(again);
        Assert.AreEqual(0, caps, where + ": doorway end panel left (white plate)");
        Assert.AreEqual(0, floor, where + ": threshold still overlaps the interior floor");
    }

    [TestCaseSource(nameof(B5Maps))]
    public void B5Prefab_DoorwayHasNoEndPanel(string map)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(MeshyBuildingSetup.PrefabPath(map));
        Assert.NotNull(root, map);
        AssertDoorwayClean(root.transform, map, map + " prefab");
    }

    [TestCaseSource(nameof(B5Maps))]
    public void B5Scene_DoorwayHasNoEndPanel(string map)
    {
        Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
        List<Transform> roots = FifthBuildingReshape.BuildingRoots(scene, map).ToList();
        Assert.IsNotEmpty(roots, map);
        foreach (Transform r in roots) AssertDoorwayClean(r, map, map + " scene");
    }

    private static void AssertButterShape(Transform root, string where)
    {
        Assert.GreaterOrEqual(FifthBuildingReshape.FootClearance(root), 2.6f, where + ": free floor in front of the stairs");
        BoxCollider stairs = FifthBuildingReshape.StairBox(root, "_Stairs");
        Assert.NotNull(stairs, where + " stairs box");
        FifthBuildingReshape.StairLine(stairs, root, out Vector3 top, out Vector3 foot);
        float run = new Vector2(top.x - foot.x, top.z - foot.z).magnitude;
        Assert.LessOrEqual(Mathf.Atan2(top.y - foot.y, run) * Mathf.Rad2Deg, FifthBuildingReshape.MaxStairSlope + 0.05f, where + ": stair slope");
        BoxCollider rail = FifthBuildingReshape.StairBox(root, "_StairsRail");
        Assert.NotNull(rail, where + " rail box");
        FifthBuildingReshape.StairLine(rail, root, out _, out Vector3 railFoot);
        Assert.LessOrEqual(railFoot.z, foot.z + 0.6f, where + ": rail starts at the moved foot");
        Assert.IsTrue(FifthBuildingReshape.RoomBounds(root, out Bounds room));
        MeshFilter interior = root.GetComponentsInChildren<MeshFilter>(true).First(m => m.name.EndsWith("_Interior"));
        StringAssert.EndsWith(FifthBuildingReshape.ReshapeSuffix, interior.sharedMesh.name, where + " interior reshaped");
        Assert.Greater(room.max.x, 6.2f, where + ": interior grew east");
        bool eastWall = root.GetComponentsInChildren<BoxCollider>(true).Where(b => b.name.StartsWith("COL_BOX_"))
            .Select(b => FifthBuildingReshape.BoundsInRoot(root, b.transform, new Bounds(b.center, b.size)))
            .Any(b => Mathf.Abs(b.min.x - room.max.x) < 0.05f && b.size.z >= room.size.z - 0.1f && b.size.y >= room.size.y - 0.1f);
        Assert.IsTrue(eastWall, where + ": east wall collider follows the interior");
    }

    [Test]
    public void ButterFactory_Prefab_StairsPushedAndRoomWider()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(MeshyBuildingSetup.PrefabPath(Butter));
        AssertButterShape(root.transform, "prefab");
    }

    [Test]
    public void ButterFactory_Scene_StairsPushedAndRoomWider()
    {
        Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{Butter}.unity", OpenSceneMode.Single);
        foreach (Transform r in FifthBuildingReshape.BuildingRoots(scene, Butter)) AssertButterShape(r, "scene");
    }

    private static void AssertStairsLeafOutwardOnly(Transform root, string where, bool checkSwing)
    {
        InteractableDoor door = root.GetComponentInChildren<InteractableDoor>(true);
        Assert.NotNull(door, where + " door");
        string leaf = DoorLeafOutwardOnly.StairsLeaf(root, door);
        Assert.AreEqual("Leaf_R", leaf, where + ": right leaf is the one by the stairs");
        Assert.AreEqual(leaf, DoorLeafOutwardOnly.OutwardOnlyLeaf(door), where + ": stairs leaf opens outward only");
        Assert.IsInstanceOf<AnimatorOverrideController>(door.GetComponent<Animator>().runtimeAnimatorController);
        Assert.GreaterOrEqual(FifthBuildingReshape.DoorOpenGap(root), 1.8f, where + ": monster (r 0.9) passes the stairs foot with the door open");
        if (checkSwing) CollectionAssert.IsEmpty(DoorLeafOutwardOnly.OutwardSwingBlockers(door, leaf), where + ": outward swing hits something");
    }

    [Test]
    public void ButterFactory_Prefab_StairsLeafOpensOutwardOnly()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(MeshyBuildingSetup.PrefabPath(Butter));
        AssertStairsLeafOutwardOnly(root.transform, "prefab", false);
    }

    [Test]
    public void ButterFactory_Scene_StairsLeafOpensOutwardOnly_SwingClear()
    {
        Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{Butter}.unity", OpenSceneMode.Single);
        foreach (Transform r in FifthBuildingReshape.BuildingRoots(scene, Butter)) AssertStairsLeafOutwardOnly(r, "scene", true);
    }

    [TestCase("CursedCandyCarnival")]
    [TestCase("ChocolateFactory")]
    public void B5WithoutStairs_DoorKeepsBothWays(string map)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(MeshyBuildingSetup.PrefabPath(map));
        InteractableDoor door = root.GetComponentInChildren<InteractableDoor>(true);
        Assert.IsNull(DoorLeafOutwardOnly.OutwardOnlyLeaf(door), map);
    }

    // 다시 만들기(Build Meshy Building Prefabs)가 손본 겉 충돌 사본(문 구멍 등)을 원본으로 되돌리면 초콜릿 B5에 쿠키가 못 들어갔다(에디터 단계)
    [TestCase("CursedCandyCarnival")]
    [TestCase("ChocolateFactory")]
    public void B5Prefab_ShellColliderKeepsGeneratedDoorCut(string map)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(MeshyBuildingSetup.PrefabPath(map));
        MeshCollider shell = root.GetComponentsInChildren<MeshCollider>(true).First(c => c.name == $"COL_B5_{map}_Shell");
        StringAssert.StartsWith(MeshyBuildingSetup.ShellCutFolder + "/", AssetDatabase.GetAssetPath(shell.sharedMesh), map);
        StringAssert.Contains("_DoorCut", shell.sharedMesh.name, map);
    }

    private static void AssertShelvesClear(Transform root, string where)
    {
        Transform props = root.Find(FifthInteriorLayout.PropsName);
        Assert.NotNull(props, where + " props");
        Transform jam = props.Find("HOB_JamShelf"), almond = props.Find("HOB_AlmondShelf");
        Assert.NotNull(jam, where + " jam shelf");
        Assert.NotNull(almond, where + " almond shelf");
        Bounds a = RendererBounds(jam), b = RendererBounds(almond);
        float ox = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
        float oz = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
        Assert.IsFalse(ox > 0.01f && oz > 0.01f, $"{where}: shelves overlap {ox:F2} x {oz:F2} m");
    }

    private static Bounds RendererBounds(Transform t)
    {
        Renderer[] rs = t.GetComponentsInChildren<Renderer>(true);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    [Test]
    public void ButterFactory_ShelvesDoNotOverlap()
    {
        Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{Butter}.unity", OpenSceneMode.Single);
        foreach (Transform r in FifthBuildingReshape.BuildingRoots(scene, Butter)) AssertShelvesClear(r, "scene");
    }

    [Test]
    public void Gingerbread_GlowQuadsLifted()
    {
        Scene scene = EditorSceneManager.OpenScene(GingerbreadVillageMapBuilder.ScenePath, OpenSceneMode.Single);
        int doors = 0, lifts = 0;
        foreach (Transform t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)))
        {
            float lift = GingerbreadVillageMapBuilder.GlowLiftFor(t);
            if (lift < 0f) continue;
            if (lift == GingerbreadVillageMapBuilder.DoorGlowLift) doors++; else lifts++;
            Assert.AreEqual(lift, t.localPosition.y, 1e-4f, t.parent.name + "/" + t.name);
        }
        Assert.Greater(doors, 0, "monster room door glows");
        Assert.Greater(lifts, 0, "monster elevator glows");
    }

    [TestCaseSource(typeof(HatchTileClear), nameof(HatchTileClear.Maps))]
    public void MonsterHatch_NoFloorTileUnderIt(string map)
    {
        Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
        Assert.IsNotEmpty(HatchTileClear.Spots(scene), map + " hatches");
        Assert.AreEqual(0, HatchTileClear.Remaining(scene), map + ": floor tile triangles left under a monster hatch");
        foreach (MeshFilter f in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)))
            if (f.sharedMesh != null && f.sharedMesh.name.Contains("_HatchCut"))
                Assert.IsFalse(HatchTileClear.IsEmpty(f.sharedMesh), map + ": empty hatch cut mesh on " + f.name + " (not a valid collision mesh — the renderer should be turned off instead)");
    }

    [Test]
    public void CandyForest_MonsterDoorDecalLifted()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MonsterDoorDecalLift.DoorPrefab);
        StringAssert.EndsWith(MonsterDoorDecalLift.Suffix, prefab.GetComponentInChildren<MeshFilter>(true).sharedMesh.name, "prefab");
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Maps/CandyForest.unity", OpenSceneMode.Single);
        var doors = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonsterRoomDoor>(true)).ToList();
        Assert.IsNotEmpty(doors);
        foreach (MonsterRoomDoor d in doors) StringAssert.EndsWith(MonsterDoorDecalLift.Suffix, d.GetComponent<MeshFilter>().sharedMesh.name, d.name);
    }
}
