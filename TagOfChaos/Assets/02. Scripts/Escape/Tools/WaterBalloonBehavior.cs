using UnityEngine;

// 물풍선(§45.7, §104): 던져 터진 자리 둘레(HitRadius)를 공중 물방울에 가둔다. 아무도 안 맞으면 고무가 찢어지며 물이 터진다(§93-6).
public sealed class WaterBalloonBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.WaterBalloon;
    public override bool IsThrown => true;
    public override bool HitsArea => true;
    public override bool CanHitDecoy => true;
    public override bool TrapsInBubble => true;
    public override bool UsesAimView => true;

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.ThrowHeld(slot, item);

    public override int[] JudgeLanding(IProjectileLanding landing) => landing.BalloonTargets();   // §104 직접 맞은 사람 + 터진 자리 5 m 안 모두

    // §92-4 아이템 모델(물이 든 새 물풍선)로 날 때는 충돌 공만 하게 키운다.
    public override void DressFlyingModel(Transform root, Transform model, bool itemModel, float modelScale)
    {
        if (itemModel) model.localScale *= ProjectileSystem.BalloonFlightScale;
    }

    protected override void PlayImpact(in ToolHit hit)
    {
        if (hit.Targets.Length == 0) ImpactFx.BalloonPop(hit.Point); // 사람에게 맞으면 갇히는 물방울이 대신
        GameAudio.PlayAt(SoundId.BalloonSplash, hit.Point);          // 늘 터진다(모두, 3D)
    }

    protected override void StunDecoy(StunReceiver stun, ToolSO tool, double hitAt) => stun.Trap(hitAt, tool.StunSecondsCookie);

    protected override void StunCharacter(StunReceiver stun, float seconds, bool isMonster, double hitAt) => stun.Trap(hitAt, seconds); // 5 m 공중의 물방울에 갇힘(§45.7)
}
