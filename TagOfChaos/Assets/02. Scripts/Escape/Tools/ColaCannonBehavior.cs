using System.Collections.Generic;
using UnityEngine;
using TagOfChaos.Networking;

// 콜라 대포(§68.9): 쓴 사람 앞에 설치 → 뒤 계단에서 E로 들어가 보는 방향으로 날아간다. 설치·탑승·발사는 상태(Cannons)로 그린다.
public sealed class ColaCannonBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.ColaCannon;
    public override SoundId UseSound => SoundId.PortalOpen;

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.SummonCannon(slot);

    // 쓴 사람 앞 자리(Pos)에, 방장이 고른 가장 먼 착지 방향으로(없으면 Yaw(B)). 발사는 E로 탄 뒤(CannonBoard)
    public override bool TryUse(IEscapeHost host, in EscapeRequest request, ToolSO tool, out int[] targets)
    {
        targets = null;
        int actor = request.Sender;
        if (!CanSummon(host, actor, request.Pos)) return false;
        EscapeStateWriter writer = host.Writer;
        // Request1202 P1 #16: 방장이 소환 자리에서 가장 먼 착지 방향을 골라 Yaw·AimYaw·Dest를 채운다(못 찾으면 요청 방향 그대로).
        // 돌린 방향으로 몸체·뒤 계단이 놓이지 않으면(벽 안·계단에 못 감) 미리 조준하지 않은 원래 대포(탑승 때 카메라 방향, 예전 그대로).
        var plain = new EscapeState.Cannon { Id = writer.TakeId(), Owner = actor, Pos = request.Pos, Yaw = request.B, SummonedAt = Net.Clock.Time };
        EscapeState.Cannon aimed = host.AimCannon(plain);
        bool turned = !Mathf.Approximately(Mathf.DeltaAngle(plain.Yaw, aimed.Yaw), 0f);
        writer.AddCannon(PickPlacement(plain, aimed, !turned || FitsAt(host.World, aimed.Pos, aimed.Yaw)));
        targets = new int[0];
        return true;
    }

    public override void PlayHit(in ToolHit hit) { } // ColaCannonPresenter가 상태로 그린다

    // 순수 선택(시험): 돌린 방향에 놓일 수 있으면 조준한 대포, 아니면 요청 방향의 원래 대포(Dest 비움 → CannonAimRules.IsPreAimed false).
    public static EscapeState.Cannon PickPlacement(in EscapeState.Cannon plain, in EscapeState.Cannon aimed, bool aimedFits) => aimedFits ? aimed : plain;

    // 뒤 계단 바닥이 대포 바닥과 이만큼 안의 높이여야 걸어서 닿는다(VehicleSpot.TryFind의 소환 자리 높이 기준과 같다).
    public const float MaxStepsDrop = 1.5f;
    public static bool StepsHeightFits(float baseY, float stepsY) => Mathf.Abs(stepsY - baseY) <= MaxStepsDrop;

    private const float StepsClearRadius = 0.35f, StepsClearHeight = 1.9f;
    private static readonly Collider[] overlap = new Collider[16];

    // 방장: 그 방향으로 대포 몸체가 빈 곳이고(쓴 사람 화면의 VehicleSpot 검사와 같은 상자), 뒤 계단 앞이 서 있을 수 있는 바닥인지.
    private static bool FitsAt(IEscapeWorld world, Vector3 pos, float yaw)
    {
        if (world == null) return false;
        Vector3 half = ColaCannonRules.HalfExtents;
        half.y -= 0.15f; // 바닥 면은 빼고
        if (Blocked(pos + Vector3.up * (ColaCannonRules.HalfExtents.y + 0.15f), half, ColaCannonRules.Rotation(yaw))) return false;
        Vector3 steps = world.SnapToGround(ColaCannonRules.StepsPoint(pos, yaw) + Vector3.up);
        if (!StepsHeightFits(pos.y, steps.y) || !world.IsValidTeleport(steps)) return false;
        Vector3 standHalf = new Vector3(StepsClearRadius, StepsClearHeight * 0.5f - 0.1f, StepsClearRadius);
        return !Blocked(steps + Vector3.up * (StepsClearHeight * 0.5f + 0.05f), standHalf, Quaternion.identity);
    }

    // 사람·AI가 아닌 콜라이더와 겹치는지(쓴 사람 화면의 VehicleSpot.BoxClear와 같은 규칙)
    private static bool Blocked(Vector3 center, Vector3 half, Quaternion rotation)
    {
        int n = Physics.OverlapBoxNonAlloc(center, half, overlap, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (overlap[i].GetComponentInParent<IGameCharacter>() == null && overlap[i].GetComponentInParent<DecoyView>() == null) return true;
        return false;
    }

    private static bool CanSummon(IEscapeHost host, int actor, Vector3 pos)
    {
        if (!host.IsActiveEscaper(actor) || RoomState.IsMonster(actor)) return false;
        EscapeRecipeSO recipe = host.Recipe;
        if (recipe != null && recipe.Excludes(ToolKind.ColaCannon)) return false;   // §89.25 Heaven Of Bakery: 섬 사이 하늘 대포가 대신한다
        IReadOnlyList<EscapeState.Cannon> cannons = host.View.Cannons;
        for (int i = 0; i < cannons.Count; i++) if (cannons[i].Owner == actor && !cannons[i].IsSky) return false;   // §89.24 하늘 대포 탑승은 세지 않는다
        return host.IsNear(actor, pos, ColaCannonRules.SummonReach) && host.World.IsValidTeleport(pos);
    }
}
