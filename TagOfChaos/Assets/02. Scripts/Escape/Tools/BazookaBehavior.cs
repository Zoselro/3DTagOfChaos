using UnityEngine;

// 술래 바주카포(§90 B3): 곧게 나는 로켓, 닿으면 폭발(사람·AI 잡힘). 술래 기술 — 왼쪽 클릭 도구가 아니다.
public sealed class BazookaBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.Bazooka;
    public override bool UsedByClick => false;
    public override bool CanHitDecoy => true;
    public override bool HandlesOwnDecoyHits => true;   // BazookaExplode가 AI를 직접 처리한다
    public override bool FacesVelocity => true;         // 로켓은 나는 방향을 본다
    public override SoundId UseSound => SoundId.BazookaFire;
    protected override bool DropsHeldOnHit => false;    // 폭발 둘레 기절은 손에 든 것을 떨어뜨리지 않는다

    public override int[] JudgeLanding(IProjectileLanding landing) => landing.RocketTargets();

    public override void DressFlyingModel(Transform root, Transform model, bool itemModel, float modelScale) =>
        BazookaFx.AttachTrail(root, 1.34f * modelScale);   // 꼬리 불꽃·연기

    public override void PlayRemoteThrow(Transform thrower, Vector3 origin)
    {
        if (thrower != null && thrower.TryGetComponent(out BazookaSkill bz)) bz.PlayFireRemote(origin, Vector3.zero);   // 발사 동작·포구 불꽃
    }

    protected override void PlayImpact(in ToolHit hit) => BazookaFx.Explode(hit.Point);   // 불꽃·연기·파편·소리·흔들림(모든 화면) — 기절은 대상 반복이 그대로
}
