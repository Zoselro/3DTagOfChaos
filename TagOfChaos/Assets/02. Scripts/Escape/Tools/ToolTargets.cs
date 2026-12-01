using System.Collections.Generic;
using UnityEngine;
using TagOfChaos.Networking;

// 방장: 쓴 사람이 고른 명중 대상 중 실제로 닿을 수 있는 것만 남긴다(research.md R4.10-8). 예전 ToolUseHandler.ValidTargets·DecoyReachable.
// 거리는 방장 화면의 위치로 재고, 동기화 지연·몸 크기(괴물 몸 앞면 약 1.9 m)를 여유로 둔다. 물풍선·감옥 풍선은 떨어진 지점이 사거리 안이고 대상이 그 둘레에 있어야 한다.
public static class ToolTargets
{
    public static int[] Valid(IEscapeHost host, int sender, ToolSO tool, Vector3 point, int[] targets)
    {
        if (targets == null || targets.Length == 0) return new int[0];
        if (!tool.CanHitMonster) targets = ItemRequestRules.WithoutMonsters(targets); // 스턴건만 괴물을 맞힌다(§59 AT3 — 조작된 요청도 여기서 막힌다)
        if (!host.TryLastPosition(sender, out Vector3 from)) return targets; // 위치를 아직 모르면 막지 않는다(입장 직후)

        bool area = tool.IsThrown; // 물풍선·섬광탄: 떨어진 자리 둘레
        if (area && ItemRequestRules.Flat(point - from) > tool.Range + ItemRequestRules.ToolReachSlack) return new int[0];

        int max = tool.Behavior.HitsOneTarget ? 1 : targets.Length; // 물풍선·뿅망치는 한 명, 섬광탄은 둘레 모두
        var kept = new List<int>(targets.Length);
        foreach (int viewId in targets)
        {
            if (kept.Count >= max) break;
            if (kept.Contains(viewId)) continue;
            if (DecoyHit.IsDecoy(viewId))
            {
                // AI(§76 A3): 도구가 AI를 맞히는 종류이고, 아직 있고 잡히는 중이 아니며, 경로 위치가 사거리 안
                IGameCharacter shooter = CharacterRegistry.FindByOwner(sender); // 쓴 사람의 지금 몸 위치(기록이 늦을 수 있다)
                Vector3 origin = area ? point : shooter != null ? shooter.gameObject.transform.position : from;
                if (!DecoyHit.CanHit(tool.Kind) || !DecoyReachable(host, DecoyHit.DecoyId(viewId), origin, (area ? tool.HitRadius : tool.Range) + ItemRequestRules.ToolReachSlack)) continue;
                kept.Add(viewId);
                continue;
            }
            NetEntity view = NetEntity.Find(viewId);
            if (view == null) continue;
            if (view.TryGetComponent(out HideOrSeekPlayer dodger) && dodger.IsDodgeInvulnerable) continue; // 구르는 중(§69 C3)
            Vector3 at = view.transform.position;
            float distance = area ? Vector3.Distance(at, point) : Vector3.Distance(at, from);
            float limit = (area ? tool.HitRadius : tool.Range) + ItemRequestRules.ToolReachSlack;
            if (distance <= limit) kept.Add(viewId);
            else Debug.LogWarning($"[EscapeAuthority] Tool {tool.Kind} from actor {sender}: target view {viewId} is out of reach ({distance:F1} m > {limit:F1} m).");
        }
        return kept.ToArray();
    }

    private static bool DecoyReachable(IEscapeHost host, int decoyId, Vector3 center, float limit)
    {
        IEscapeStateView state = host.View;
        int i = state.DecoyIndex(decoyId);
        if (i < 0 || state.Decoys[i].Caught) return false;
        Vector3 at = host.World.Routes.PositionOf(state.Decoys[i], Net.Clock.Time);
        return Vector3.Distance(at + Vector3.up * 0.95f, center) <= limit + 1f || ItemRequestRules.Flat(at - center) <= limit;
    }
}
