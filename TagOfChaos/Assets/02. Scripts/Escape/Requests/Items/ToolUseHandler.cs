using System.Collections.Generic;
using UnityEngine;
using TagOfChaos.Networking;

// 클릭 도구 쓰기(EscapeOp.ToolUse). 예전 EscapeAuthority.ToolUse와 도우미(CanSummonCarriage·CanSummonCannon·AttachRecorder·
// ValidTargets·DecoyReachable)와 같다. 주인: escape-items
// 도구 쿨타임 표는 던지기·개발 도구와 함께 쓰므로 방장 쪽(Host.ToolCoolingDown·StartToolCooldown)에 있다.
// 도구 종류별 갈래(switch)는 2단계(AgentPlan.md 4.2)에서 도구별 전략으로 바꾼다 — 1c는 동작을 그대로 옮기기만 한다.
public sealed class ToolUseHandler : EscapeRequestHandler
{
    public ToolUseHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.ToolUse;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        EscapeState state = Host.State;
        int item = state.HeldItemAt(actor, request.A);
        if (item < 0) return false;
        EscapeState.Item it = state.Items[item];
        ItemSO def = Host.Catalog.Find(it.Id);
        if (def == null || !def.IsTool || it.Charges <= 0 || !def.Tool.UsedByClick) return false;
        if (def.Tool.Projectile != null) return false; // 던지는 도구는 EscapeOp.Throw로만(자동 조준 요청은 받지 않는다, §70.3)
        if (Host.ToolCoolingDown(actor)) return false;

        int[] targets;
        switch (def.Tool.Kind)
        {
            case ToolKind.Skates:
                targets = ItemRequestRules.SelfView(actor);
                break;
            case ToolKind.Pumpkin:
                // 호박 마차 소환(§68.7): 쓴 사람 앞 자리(Pos)에 Yaw(B) 방향으로. 순간이동은 E로 탄 뒤(CarriageBoard)
                if (!CanSummonCarriage(actor, request.Pos)) return false;
                state.Carriages.Add(new EscapeState.Carriage { Id = state.NextId++, Owner = actor, Pos = request.Pos, Yaw = request.B, SummonedAt = Net.Clock.Time });
                targets = new int[0];
                break;
            case ToolKind.ColaCannon:
                // 콜라 대포 설치(§68.9): 쓴 사람 앞 자리(Pos)에 Yaw(B) 방향으로. 발사는 E로 탄 뒤(CannonBoard)
                if (!CanSummonCannon(actor, request.Pos)) return false;
                state.Cannons.Add(new EscapeState.Cannon { Id = state.NextId++, Owner = actor, Pos = request.Pos, Yaw = request.B, SummonedAt = Net.Clock.Time });
                targets = new int[0];
                break;
            case ToolKind.Recorder:
                // 좌클릭으로 고른 내 AI(Targets[0] = AI 번호, §69 B3 — 사용자: 내 AI만)
                if (!AttachRecorder(actor, request.Targets != null && request.Targets.Length > 0 ? request.Targets[0] : -1)) return false;
                targets = new int[0];
                break;
            default:
                targets = ValidTargets(actor, def.Tool, request.Pos, request.Targets);
                break;
        }

        Host.StartToolCooldown(actor, def.Tool.CooldownSeconds);
        it.Charges--;
        if (it.Charges <= 0) it.Loc = ItemLocation.Gone;
        state.Items[item] = it;

        double hitAt = Net.Clock.Time; // 던지는 도구(물풍선·섬광탄)는 위에서 막았다 — 투사체가 닿을 때 따로 알린다(§70.3)
        Host.ApplyDecoyHits(actor, def.Tool, targets); // AI도 맞는다(§76 A3) — 스턴건
        bool knock = false; // §91 권투 글러브 완전 삭제
        var payload = new object[] { it.Id, actor, targets, request.Pos, request.B, hitAt, knock };
        NetEvents.ToAll(NetEventCodes.ToolHit, payload); // §115 S1
        return true;
    }

    // 소환할 수 있는지: 뛰는 중인 쿠키·스파이, 이미 소환한 마차가 없고, 쓴 사람 가까이, 맵 안·술래방 밖·빈 바닥.
    private bool CanSummonCarriage(int actor, Vector3 pos)
    {
        if (!Host.IsActiveEscaper(actor) || RoomState.IsMonster(actor)) return false;
        foreach (EscapeState.Carriage c in Host.State.Carriages) if (c.Owner == actor) return false;
        return Host.IsNear(actor, pos, PumpkinCarriageRules.SummonReach) && Host.World.IsValidTeleport(pos);
    }

    private bool CanSummonCannon(int actor, Vector3 pos)
    {
        if (!Host.IsActiveEscaper(actor) || RoomState.IsMonster(actor)) return false;
        EscapeRecipeSO recipe = Host.Recipe;
        if (recipe != null && recipe.Excludes(ToolKind.ColaCannon)) return false;   // §89.25 Heaven Of Bakery: 섬 사이 하늘 대포가 대신한다
        foreach (EscapeState.Cannon c in Host.State.Cannons) if (c.Owner == actor && !c.IsSky) return false;   // §89.24 하늘 대포 탑승은 세지 않는다
        return Host.IsNear(actor, pos, ColaCannonRules.SummonReach) && Host.World.IsValidTeleport(pos);
    }

    // 녹음기: 고른 내 AI가 목소리를 내며 걷기 시작한다.
    private bool AttachRecorder(int actor, int decoyId)
    {
        EscapeState state = Host.State;
        NetPlayer owner = Host.FindPlayer(actor);
        if (owner == null || !RoomState.TryGetPlayerBool(owner, NetKeys.HasVoice, out bool hasVoice) || !hasVoice) return false; // 녹음하지 않은 사람은 쓸 수 없다(§26 Q11)
        int pick = state.DecoyIndex(decoyId);
        if (pick < 0) return false;
        EscapeState.Decoy target = state.Decoys[pick];
        if (target.Owner != actor || target.VoiceAt > 0 || target.Caught) return false; // 내 AI이고, 아직 녹음기가 없고, 안 잡힘
        if (Host.TryLastPosition(actor, out Vector3 at) && ItemRequestRules.Flat(Host.World.Routes.PoseOf(target, Net.Clock.Time).Position - at) > EscapeAuthority.RecorderReach) return false;
        EscapeState.Decoy d = state.Decoys[pick];
        d.VoiceAt = Net.Clock.Time;
        d.Seed = Host.NextRandom();
        state.Decoys[pick] = d;
        return true;
    }

    // 쓴 사람이 고른 명중 대상 중 실제로 닿을 수 있는 것만 남긴다(research.md R4.10-8). 거리는 방장 화면의 위치로 재고,
    // 동기화 지연·몸 크기(괴물 몸 앞면 약 1.9 m)를 여유로 둔다. 물풍선·감옥 풍선은 떨어진 지점이 사거리 안이고 대상이 그 둘레에 있어야 한다.
    private int[] ValidTargets(int sender, ToolSO tool, Vector3 point, int[] targets)
    {
        if (targets == null || targets.Length == 0) return new int[0];
        if (!tool.CanHitMonster) targets = ItemRequestRules.WithoutMonsters(targets); // 스턴건만 괴물을 맞힌다(§59 AT3 — 조작된 요청도 여기서 막힌다)
        if (!Host.TryLastPosition(sender, out Vector3 from)) return targets; // 위치를 아직 모르면 막지 않는다(입장 직후)

        bool area = tool.IsThrown; // 물풍선·섬광탄: 떨어진 자리 둘레
        if (area && ItemRequestRules.Flat(point - from) > tool.Range + ItemRequestRules.ToolReachSlack) return new int[0];

        int max = tool.HitsArea ? targets.Length : area || tool.Kind == ToolKind.Hammer ? 1 : targets.Length; // 물풍선·뿅망치는 한 명, 섬광탄은 둘레 모두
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
                if (!DecoyHit.CanHit(tool.Kind) || !DecoyReachable(DecoyHit.DecoyId(viewId), origin, (area ? tool.HitRadius : tool.Range) + ItemRequestRules.ToolReachSlack)) continue;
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

    private bool DecoyReachable(int decoyId, Vector3 center, float limit)
    {
        EscapeState state = Host.State;
        int i = state.DecoyIndex(decoyId);
        if (i < 0 || state.Decoys[i].Caught) return false;
        Vector3 at = Host.World.Routes.PositionOf(state.Decoys[i], Net.Clock.Time);
        return Vector3.Distance(at + Vector3.up * 0.95f, center) <= limit + 1f || ItemRequestRules.Flat(at - center) <= limit;
    }
}
