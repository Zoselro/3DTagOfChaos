using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

// Request1009Plan.md §107 — 하늘 빵집 섬 둘레 울타리 빈자리 채우기·떨어지는 틈 막기(HobRimFenceFill)
public class Request107Tests
{
    [Test]
    public void Doorway_KeepsOnlyTheWalkwayOpen()
    {
        const float r = 81.4f;
        Assert.IsTrue(HobRimFenceFill.InDoorway(30f, r, 30f, 3f), "right in front of the door");
        Assert.IsTrue(HobRimFenceFill.InDoorway(30f + 2.5f, r, 30f, 3f), "fence would poke into the walkway");
        Assert.IsFalse(HobRimFenceFill.InDoorway(26.5f, r, 30f, 3f), "beside the gate (was empty — cookies fell there)");
    }

    [Test]
    public void HeavenOfBakery_RimFilled_NoFallHoles_DoorsClear()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Maps/HeavenOfBakery.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        var all = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
        var fills = all.Where(t => HobRimFenceFill.IsFill(t.name)).ToList();
        Assert.GreaterOrEqual(fills.Count, 19, "filled fences beside exits and ramps (사용자가 직접 정리 — 2026-11-26 19개)");
        Assert.AreEqual(fills.Count, all.Count(t => t.name == HobRimFenceFill.WallName), "one wall per filled fence (beside it — survives the fence breaking)");
        foreach (Transform f in fills)
        {
            Assert.AreEqual(HobRimFenceFill.FenceKind, DestructibleCatalog.KindName(f.name), "same broken model as the original fences");
            Assert.IsEmpty(f.GetComponentsInChildren<Collider>(true), "the fence itself has no collider");
        }

        Assert.IsEmpty(HobRimFenceFill.ScanHoles(Vector3.zero, 76f, 90f), "big island: no gap a cookie can walk off");
        foreach (Transform slot in all.Where(t => t.name.StartsWith("SubSlot_") && t.parent != null && t.parent.name == "Slots"))
            Assert.IsEmpty(HobRimFenceFill.ScanHoles(slot.position, 62f, 74f), slot.name);

        // 탈출구 문길(문 → 가장자리)에는 채운 울타리가 없다
        foreach (Transform exit in all.Where(t => t.parent != null && t.parent.name == "Exits" && t.name.StartsWith("Exit_")))
        {
            float doorDeg = Mathf.Atan2(exit.position.z, exit.position.x) * Mathf.Rad2Deg;
            foreach (Transform f in fills.Where(f => f.position.y < 10f))
                Assert.IsFalse(HobRimFenceFill.InDoorway(Mathf.Atan2(f.position.z, f.position.x) * Mathf.Rad2Deg, 81.4f, doorDeg, 2.7f + HobRimFenceFill.DoorwayMargin),
                    $"{f.name} blocks {exit.name}");
        }
    }
}
