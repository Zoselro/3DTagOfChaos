using UnityEngine;
using TagOfChaos.Networking;

// 대부분의 도구가 같이 쓰는 기본 동작(템플릿 부모 1단). 각 도구는 다른 것만 재정의한다.
// 기본값은 예전 switch들의 default 갈래와 같다 — 목록에 없는 번호(ToolBehaviors의 UnlistedToolBehavior)도 예전과 같이 동작한다.
public abstract class ToolBehavior : IToolBehavior
{
    public abstract ToolKind Kind { get; }

    public virtual bool IsThrown => false;
    public virtual bool HitsArea => false;
    public virtual bool HitsOneTarget => IsThrown && !HitsArea;   // 둘레가 아닌 던지는 도구는 한 명, 둘레는 모두(뿅망치는 재정의)
    public virtual bool CanHitMonster => false;
    public virtual bool CanHitDecoy => false;
    public virtual bool UsedByClick => true;
    public virtual bool TrapsInBubble => false;
    public virtual bool HitsThrower => false;
    public virtual bool SearchesPeople => false;
    public virtual bool HandlesOwnDecoyHits => false;
    public virtual bool SavesFromFall => false;

    public virtual bool UsesAimView => false;
    public virtual bool FiresFromAim => false;
    public virtual bool AimsOwnDecoy => false;
    public virtual bool RefundsToolCooldown => true;
    public virtual SoundId UseSound => SoundId.BalloonThrow;
    public virtual bool FacesVelocity => false;

    // 맞은 사람이 손에 든 것 하나를 떨어뜨린다(D20). 바주카 폭발 둘레 기절은 떨어뜨리지 않는다.
    protected virtual bool DropsHeldOnHit => true;

    public virtual void PressUseKey(IToolKeyContext inventory) => inventory.UseHeldTool();

    // 기본: 앞쪽 사거리 안 땅에 떨어진 자리 둘레(예전 ToolUser.Use의 default 갈래)
    public virtual void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.UseAtPoint(slot, item.Tool);

    public virtual bool TryUse(IEscapeHost host, in EscapeRequest request, ToolSO tool, out int[] targets)
    {
        targets = ToolTargets.Valid(host, request.Sender, tool, request.Pos, request.Targets);
        return true;
    }

    public virtual int[] JudgeLanding(IProjectileLanding landing) => landing.ImpactOrAreaTargets();

    public virtual void PlayUsePose(PlayerActionPose pose)
    {
        if (IsThrown) pose.Play(PlayerActionPose.OneShot.Throw);
    }

    public virtual void PlayShot(Vector3 from, Vector3 point) { }

    public virtual void DressFlyingModel(Transform root, Transform model, bool itemModel, float modelScale) { }

    public virtual void PlayRemoteThrow(Transform thrower, Vector3 origin) { }

    // 맞은 자리 효과·소리 → 맞은 대상 반응 순서(예전 ToolHitReceiver.Apply).
    public virtual void PlayHit(in ToolHit hit)
    {
        PlayImpact(hit);
        StunTargets(hit);
    }

    // 맞은 자리 효과·소리(모든 화면, 대상 반응보다 먼저).
    protected virtual void PlayImpact(in ToolHit hit) { }

    // AI(§76 A7): 진짜 쿠키와 같은 별·물방울(위치 멈춤·도망은 방장 두뇌가 경로로)
    protected virtual void StunDecoy(StunReceiver stun, ToolSO tool, double hitAt) => stun.Stun(tool.StunSecondsCookie);

    // 모든 화면에 별 이펙트, 본인은 움직임도 막힌다.
    protected virtual void StunCharacter(StunReceiver stun, float seconds, bool isMonster, double hitAt) => stun.Stun(seconds, stars: true);

    // Request1206 Q11 연출 끝(공용 시각 startAt)에 남은 seconds만큼 같은 기절을 준다(술래만 — 이벤트 한 번이라 대리자 하나 할당).
    private void DeferStun(StunReceiver stun, float seconds, double startAt)
    {
        float atTime = Time.time + (float)(startAt - Net.Clock.Time);
        stun.Defer(atTime, () => { if (stun != null) StunCharacter(stun, seconds, true, startAt); });
    }

    // 기절 뒤 맞은 사람 쪽 추가 반응(섬광탄 흰 화면).
    protected virtual void OnCharacterHit(NetEntity view) { }

    protected void StunTargets(in ToolHit hit)
    {
        ToolSO tool = hit.Item.Tool;
        foreach (int viewId in hit.Targets)
        {
            if (DecoyHit.IsDecoy(viewId))
            {
                if (!CanHitDecoy || !DecoyView.TryFind(DecoyHit.DecoyId(viewId), out DecoyView decoy) || decoy.Stun == null) continue;
                StunDecoy(decoy.Stun, tool, hit.HitAt);
                continue;
            }
            NetEntity view = NetEntity.Find(viewId);
            if (view == null) continue;
            IGameCharacter character = view.GetComponent<IGameCharacter>();
            if (character == null) continue;

            bool isMonster = character.Role == CharacterRole.Monster;
            if (isMonster && !CanHitMonster) continue; // 스턴건만 괴물을 맞힌다(§59 AT4 — 옛 클라이언트·경합 대비)
            float seconds = isMonster ? tool.StunSecondsMonster : tool.StunSecondsCookie;
            StunReceiver stun = view.GetComponent<StunReceiver>();
            // if (stun != null) StunCharacter(stun, seconds, isMonster, hit.HitAt);
            if (isMonster)
            {
                // Request1206 Q11 순간이동: 사라진 동안은 맞지 않고, 출발 중에 맞으면 문을 나온 뒤(연출 끝) 남은 시간만큼
                MonsterWarpRules.HitTiming timing = MonsterWarpRules.StunTiming(EscapeSessions.Current.State, view.OwnerActorNr, hit.HitAt, seconds, out double startAt, out float remaining);
                if (timing == MonsterWarpRules.HitTiming.Ignore) continue;
                if (timing == MonsterWarpRules.HitTiming.Deferred)
                {
                    if (stun != null) DeferStun(stun, remaining, startAt);
                    OnCharacterHit(view);
                    continue;
                }
            }
            if (stun != null) StunCharacter(stun, seconds, isMonster, hit.HitAt);
            OnCharacterHit(view);

            if (!view.IsMine || isMonster) continue;
            if (!DropsHeldOnHit) continue;
            PlayerInventory inv = view.GetComponent<PlayerInventory>();
            if (inv != null) inv.RequestDropHeld(); // 손에 든 아이템 하나만(D20)
        }
    }
}

// 동작 표에 없는 ToolKind 번호(옛 에셋에 남은 3·11 등 — 없앤 도구). 예전 switch의 default 갈래처럼 기본 동작만 한다.
public sealed class UnlistedToolBehavior : ToolBehavior
{
    public const ToolKind NoKind = (ToolKind)(-1);

    public override ToolKind Kind => NoKind;
}
