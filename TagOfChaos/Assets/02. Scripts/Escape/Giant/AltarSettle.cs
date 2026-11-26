using System.Collections.Generic;
using UnityEngine;

// §110.13 길이 끊기지 않는 맵: 건물이 부서져 바닥(받침)이 사라지면 재료 제단·수리 자리·빛기둥이 그 아래 땅으로 내려앉는다.
// 예: 하늘 빵집 잼 공장은 4.9 m 받침 위에 있어, 부서지면 제단이 6 m 허공에 떠 E(높이 차 2.5 m)가 닿지 않았다.
// - IBrokenGroundFill 구현(다형성): DestructionNet.SetBroken이 종류를 모르고 Show만 부른다 — 모든 화면에서 같은 순간·같은 규칙.
// - 콜라이더를 끈 뒤에 불리므로(SetBroken 순서) 아래로 쏜 광선은 남은 땅(FloorPatch·섬 바닥)에 닿는다.
// - 되돌리면(Show(false)) 처음 자리로.
public sealed class AltarSettle : IBrokenGroundFill
{
    public const string AltarName = "MaterialAltar";
    public static readonly string[] MoverPrefixes = { AltarName, "Repair_Point", "ESC_Glow" };
    public const float MinDrop = 0.3f;        // 이보다 얕으면 그대로(바닥 높이 차이 정도)
    public const float MaxProbe = 40f;        // 이만큼 아래까지 땅을 찾는다
    public const float GatherRadius = 3.5f;   // 제단에서 이 수평 거리 안의 수리 자리·빛기둥을 같이 옮긴다

    private readonly Transform altar;
    private readonly Transform[] movers;
    private readonly Vector3[] home;
    private bool dropped;

    public float LastDrop { get; private set; }

    private AltarSettle(Transform altar, Transform[] movers)
    {
        this.altar = altar;
        this.movers = movers;
        home = new Vector3[movers.Length];
    }

    // 건물 뿌리 아래에 제단이 있으면 하나 만든다(없으면 빈 목록)
    public static IEnumerable<IBrokenGroundFill> For(Transform root)
    {
        if (root == null) yield break;
        Transform altar = null;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == AltarName) { altar = t; break; }
        if (altar == null) yield break;
        var movers = new List<Transform> { altar };
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t == altar || t.IsChildOf(altar) || !StartsWithAny(t.name)) continue;
            Vector3 d = t.position - altar.position; d.y = 0f;
            if (d.magnitude <= GatherRadius && !movers.Exists(m => t.IsChildOf(m))) movers.Add(t);
        }
        yield return new AltarSettle(altar, movers.ToArray());
    }

    public void Show(bool broken)
    {
        if (altar == null) return;
        if (broken && !dropped)
        {
            LastDrop = DropBelow();
            if (LastDrop < MinDrop) return;
            for (int i = 0; i < movers.Length; i++)
            {
                if (movers[i] == null) continue;
                home[i] = movers[i].position;
                movers[i].position = home[i] + Vector3.down * LastDrop;
            }
            dropped = true;
            Physics.SyncTransforms();
        }
        else if (!broken && dropped)
        {
            for (int i = 0; i < movers.Length; i++) if (movers[i] != null) movers[i].position = home[i];
            dropped = false;
            Physics.SyncTransforms();
        }
    }

    // 제단 밑면에서 아래 땅까지 거리(옮기는 것 자신은 뺀다). 땅이 없으면 0(옮기지 않음).
    public float DropBelow()
    {
        Bounds b = AltarBounds();
        Vector3 from = new Vector3(b.center.x, b.min.y + 0.05f, b.center.z);
        RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, MaxProbe, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        foreach (RaycastHit h in hits)
        {
            if (IsMover(h.collider.transform)) continue;
            if (h.distance < best) best = h.distance;
        }
        return best == float.MaxValue ? 0f : Mathf.Max(0f, best - 0.05f);
    }

    private Bounds AltarBounds()
    {
        Collider c = altar.GetComponentInChildren<Collider>();
        if (c != null) return c.bounds;
        Renderer r = altar.GetComponentInChildren<Renderer>();
        return r != null ? r.bounds : new Bounds(altar.position, Vector3.zero);
    }

    private bool IsMover(Transform t)
    {
        foreach (Transform m in movers) if (m != null && (t == m || t.IsChildOf(m))) return true;
        return false;
    }

    private static bool StartsWithAny(string name)
    {
        foreach (string p in MoverPrefixes) if (name.StartsWith(p)) return true;
        return false;
    }
}
