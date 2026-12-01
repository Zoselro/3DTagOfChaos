using UnityEngine;

// 스턴건(§45.6): 우클릭 조준 중에만 쏜다. 괴물·AI도 맞히고, 쿠키·스파이는 감전돼 쓰러진다(§99.8).
public sealed class StunGunBehavior : ToolBehavior
{
    private static readonly Color BeamColor = new Color(0.55f, 1f, 0.95f, 1f);

    public override ToolKind Kind => ToolKind.StunGun;
    public override bool CanHitMonster => true;
    public override bool CanHitDecoy => true;
    public override bool UsesAimView => true;
    public override bool FiresFromAim => true;
    public override SoundId UseSound => SoundId.StunFire;

    public override void BeginUse(IToolUseContext user, int slot, ItemSO item) => user.FireStunGun(slot, item.Tool);

    public override void PlayUsePose(PlayerActionPose pose) => pose.Kick(); // 쏜 사람의 반동(§77 TP2)

    public override void PlayShot(Vector3 from, Vector3 point) => ToolShotFx.Beam(from, point, BeamColor);

    protected override void PlayImpact(in ToolHit hit)
    {
        if (hit.Targets.Length > 0) GameAudio.PlayAt(SoundId.StunHit, hit.Point); // 누군가 맞았을 때만(S5)
    }

    protected override void StunDecoy(StunReceiver stun, ToolSO tool, double hitAt) => stun.Shock(tool.StunSecondsCookie, knockdown: true);   // §99.8 AI도 감전돼 쓰러진다

    protected override void StunCharacter(StunReceiver stun, float seconds, bool isMonster, double hitAt) => stun.Shock(seconds, knockdown: !isMonster);   // 쿠키·스파이는 쓰러짐, 술래는 전기만(Q6)
}
