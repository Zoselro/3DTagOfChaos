using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Request1009Plan.md §104 — 사용자 플레이 보고 묶음(탈출구 판정·낙하 아이템·물풍선·스턴건 등)
public class Request104Tests
{
    // 탈출구: 문 평면을 넘어 들어서는 순간 탈출(예전: 바깥 트리거 반경 3.5 m — 문을 0.5 m 넘어 바깥 땅을 밟아야 했다)
    [Test]
    public void Exit_TriggersWhenEnteringDoorway()
    {
        Vector3 door = new Vector3(0f, 4f, -155f), trigger = new Vector3(0f, 1f, -159f), outward = Vector3.back;
        float half = 4.5f;
        Assert.IsFalse(EscapeGate.InExit(new Vector3(0f, 1f, -150f), door, outward, half, trigger), "5 m inside the map");
        Assert.IsTrue(EscapeGate.InExit(new Vector3(0f, 1f, -154.8f), door, outward, half, trigger), "stepping into the doorway");
        Assert.IsTrue(EscapeGate.InExit(new Vector3(3.8f, 1f, -155.5f), door, outward, half, trigger), "near the door post");
        Assert.IsFalse(EscapeGate.InExit(new Vector3(8f, 1f, -155.5f), door, outward, half, trigger), "beside the gate, outside the door width");
        Assert.IsTrue(EscapeGate.InExit(new Vector3(0f, 1f, -159f), door, outward, -1f, trigger), "door shape unknown: old trigger radius still works");
    }

    // 물풍선: 사거리 = 섬광탄, 터진 자리 5 m 안 모두 갇힘(술래 제외 — 지금 규칙)
    [Test]
    public void WaterBalloon_RangeOfFlashbang_TrapsWithin5m()
    {
        var balloon = UnityEditor.AssetDatabase.LoadAssetAtPath<ToolSO>("Assets/03. SO/Escape/Tools/Tool_WaterBalloon.asset");
        var flash = UnityEditor.AssetDatabase.LoadAssetAtPath<ToolSO>("Assets/03. SO/Escape/Tools/Tool_Flashbang.asset");
        Assert.AreEqual(flash.Range, balloon.Range, "master accepts the same throw distance");
        Assert.AreEqual(flash.Projectile.maxRange, balloon.Projectile.maxRange);
        Assert.AreEqual(5f, balloon.HitRadius);
        Assert.IsTrue(balloon.HitsArea && balloon.IsThrown && !balloon.CanHitMonster);
    }

    // 스턴건: 쓰러져 누워 있는 동안에도 부르르
    [Test]
    public void ShockFx_ShiverKeepsMoving()
    {
        Vector3 a = ShockFx.ShiverAngles(1.00f, 3), b = ShockFx.ShiverAngles(1.05f, 3);
        Assert.Greater((a - b).magnitude, 1f, "keeps shaking (§110 Z1: 12 Hz, 2°)");
        Assert.LessOrEqual(Mathf.Abs(a.x), ShockFx.ShiverDegrees + 0.001f);
    }

    // 사탕 숲 풀밭 수풀·버섯 충돌체: 아이템이 그 위에 놓이고, 건물 밑 메움 사본에는 없고, AI·거대 괴물 길에는 넣지 않는다
    [Test]
    public void CandyMoss_DecorColliders()
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CandyForestAssets.PrefabPath("CF_Tile_Moss"));
        var col = prefab.GetComponentsInChildren<MeshCollider>(true);
        var bushes = col.Where(c => c.name.StartsWith(CandyMossDecorCollider.BushPrefix)).ToArray();
        var low = col.Where(c => c.name == CandyMossDecorCollider.LowChildName).ToArray();
        Assert.AreEqual(col.Length, bushes.Length + low.Length);
        Assert.AreEqual(1, low.Length);
        Assert.AreEqual(GameLayers.ItemOnly, low[0].gameObject.layer, "낮은 풀은 아이템만 받친다");
        Assert.GreaterOrEqual(bushes.Length, 1, "수풀·버섯 덩어리마다 따로(1202 #1 뒤로 큰 덤불 하나)");
        foreach (var b in bushes) Assert.AreEqual(GameLayers.ItemSurface, b.gameObject.layer, b.name + " 수풀은 플레이어도 막는다");
        Assert.Greater(bushes.Sum(b => b.sharedMesh.triangles.Length / 3), 80);
        Assert.AreEqual(MapNavMeshRules.DecorBushPrefix, CandyMossDecorCollider.BushPrefix);
        // 1202 #1: 맵 높이(× 1.4) 0.70 m 덤불은 지나가고 1.18 m 덤불은 막는다
        Assert.Greater(CandyMossDecorCollider.SolidHeight * 1.4f, 0.70f);
        Assert.Less(CandyMossDecorCollider.SolidHeight * 1.4f, 1.18f);
        // 층 13은 캐릭터와 부딪치고 14는 아무것과도 부딪치지 않는다
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(GameLayers.ItemSurface, 0));
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(GameLayers.ItemOnly, 0));
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Maps/CandyForest.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        foreach (BrokenGroundFill f in Object.FindObjectsByType<BrokenGroundFill>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Assert.IsEmpty(f.GetComponentsInChildren<Collider>(true), f.name + " patch copies have no colliders");
    }

    // 하늘 대포 뒷문: 원판 하나짜리 입구에 재질이 남아 금빛이 덧그려지지 않는다
    [Test]
    public void SkyCannon_HoleMaterialsFitSubmeshes()
    {
        var go = new GameObject("SkyCannon_HatchHoleMesh");
        try
        {
            var mesh = new Mesh(); mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up }; mesh.triangles = new[] { 0, 1, 2 };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { new Material(Shader.Find("Standard")), new Material(Shader.Find("Standard")) };
            SkyCannonView.FitHoleMaterials(r);
            Assert.AreEqual(1, r.sharedMaterials.Length);
        }
        finally { Object.DestroyImmediate(go); }
        Assert.Greater(SkyCannonView.HatchSwingDegrees, 90f);
    }
}
