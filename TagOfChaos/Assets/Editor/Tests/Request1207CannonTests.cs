using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Request1207: sky cannon base box fitted to the visible base (no invisible wall behind the cannon where the removed steps were).
// The constant test passes now; the prefab test passes only after the prefabs are rebuilt with P91CannonSetup (editor step).
public class Request1207CannonTests
{
    private const float VisibleHalf = 2.3f, VisibleTop = 0.9f, Tol = 0.02f;

    [Test]
    public void BaseBoxConstant_MatchesVisibleBase()
    {
        Vector3 c = P91CannonSetup.BaseBoxCenter, s = P91CannonSetup.BaseBoxSize;
        Vector3 min = c - s * 0.5f, max = c + s * 0.5f;
        Assert.AreEqual(-VisibleHalf, min.x, Tol); Assert.AreEqual(VisibleHalf, max.x, Tol);
        Assert.AreEqual(-VisibleHalf, min.z, Tol); Assert.AreEqual(VisibleHalf, max.z, Tol);
        Assert.AreEqual(0f, min.y, Tol);
        Assert.LessOrEqual(max.y, VisibleTop + Tol);
        Assert.Greater(max.y, VisibleTop - 0.2f);
        Assert.AreEqual(SkyCannonRules.BaseTop, max.y, Tol);
        // The boarding spot behind the cannon stays outside the box.
        Assert.Less(SkyCannonRules.StepsLocal.z, min.z);
    }

    private static string[] Variants() => P91CannonSetup.Names;

    [TestCaseSource(nameof(Variants))]
    public void CannonPrefab_BaseBoxMatchesConstant(string n)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{P91CannonSetup.PrefabFolder}/HOB_SkyCannon_{n}.prefab");
        Assert.NotNull(prefab, n);
        Transform b = prefab.transform.Find("Base");
        Assert.NotNull(b, n + " Base");
        var box = b.GetComponent<BoxCollider>();
        Assert.NotNull(box, n + " Base box");
        Assert.Less(Vector3.Distance(P91CannonSetup.BaseBoxCenter, box.center), 0.001f, $"{n} center {box.center}");
        Assert.Less(Vector3.Distance(P91CannonSetup.BaseBoxSize, box.size), 0.001f, $"{n} size {box.size}");
        Assert.AreEqual(1, b.GetComponentsInChildren<Collider>(true).Length, n + " colliders under Base");
        Assert.IsFalse(b.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("SkyCannon_Step")), n + " steps");
    }
}
