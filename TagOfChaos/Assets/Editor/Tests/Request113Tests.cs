using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// §113 거대 괴물 세운 마법진(Request1009Plan.md §113)
public class Request113Tests
{
    private static readonly PortalStageBase[] Order =
        { new PortalEyeStage(), new PortalSpikeStage(), new PortalCrackStage(), new PortalOrbStage(), new PortalSyrupStage() };

    [Test]
    public void Stages_EyeSpikeCrackOrbSyrup_InOrder_CoverWholeDraw()
    {
        Assert.AreEqual(0f, Order[0].From);
        for (int i = 1; i < Order.Length; i++) Assert.AreEqual(Order[i - 1].To, Order[i].From, 1e-6f, "빈틈·겹침 없이 이어진다");
        Assert.AreEqual(1f, Order[Order.Length - 1].To);
        Assert.AreEqual(0f, Order[1].Local(0.1f), "눈 그리는 동안 가시는 아직");
        Assert.AreEqual(1f, Order[0].Local(0.2f));
        Assert.AreEqual(0.5f, Order[4].Local(0.925f), 1e-4f);
    }

    [Test]
    public void DrawTakesThreeSeconds_AfterFace()
    {
        double appear = 100;
        double start = GiantRules.CircleStart(appear);
        Assert.AreEqual(0f, GiantRules.PortalDrawProgress(start, appear));
        Assert.AreEqual(0.5f, GiantRules.PortalDrawProgress(start + 1.5, appear), 1e-4f);
        Assert.AreEqual(1f, GiantRules.PortalDrawProgress(start + 3, appear));
        Assert.AreEqual(3f, GiantRules.CircleSeconds);
        Assert.AreEqual(2.5f, GiantRules.WarpSinkSeconds, "층 이동 시간은 그대로");
        Assert.AreEqual(1f, GiantRules.WarpPortalDrawSeconds);
    }

    [Test]
    public void ExitPassage_HiddenBehindAtStart_FullyOutAtEnd()
    {
        Vector3 end = new Vector3(10, 0, 5); float yaw = 30f;
        Vector3 ground = PortalPassage.ExitPortal(end, yaw);
        Vector4 plane = PortalPassage.Plane(ground, yaw);
        Vector3 fwd = GiantRules.Forward(yaw);
        Vector3 b0 = PortalPassage.Exiting(end, yaw, 0f);
        Assert.IsFalse(PortalPassage.Visible(plane, b0 + fwd * PortalPassage.BodyFront), "처음엔 코끝까지 마법진 뒤");
        Vector3 b1 = PortalPassage.Exiting(end, yaw, 1f);
        Assert.AreEqual(end, b1);
        Assert.IsTrue(PortalPassage.Visible(plane, b1 - fwd * PortalPassage.BodyBack), "끝엔 꼬리까지 앞");
        Assert.IsTrue(PortalPassage.Visible(plane, ground + fwd * 0.01f));
    }

    [Test]
    public void EnterPassage_FacesTheGiant_AndSwallowsWholeBody()
    {
        Vector3 start = new Vector3(-3, 2, 7); float yaw = 200f;
        Vector3 ground = PortalPassage.EnterPortal(start, yaw);
        float portalYaw = PortalPassage.EnterPortalYaw(yaw);
        Vector4 plane = PortalPassage.Plane(ground, portalYaw);
        Vector3 fwd = GiantRules.Forward(yaw);
        Assert.IsTrue(PortalPassage.Visible(plane, start + fwd * PortalPassage.BodyFront), "처음엔 몸 전체가 보이는 쪽");
        Vector3 b1 = PortalPassage.Entering(start, yaw, 1f);
        Assert.IsFalse(PortalPassage.Visible(plane, b1 - fwd * PortalPassage.BodyBack), "끝엔 꼬리까지 들어감");
    }

    [Test]
    public void Disc_CoversGiantHeightAndFeet()
    {
        float r = PortalPassage.DiscRadius, c = PortalPassage.CenterHeight;
        Assert.AreEqual(6.63f, r, 0.01f);
        Assert.Greater(c + r, 7.9f + 0.5f, "키 7.9 m(실측)가 원 안");
        float halfAtGround = Mathf.Sqrt(r * r - c * c);
        Assert.Greater(halfAtGround, 3.4f, "땅에서 폭이 몸 폭(±3.4 m)보다 넓다 — 발이 원 밖으로 보이지 않게");
    }

    [Test]
    public void SyrupHangsThenFalls_FromBelowTheMiddle()
    {
        Assert.AreEqual(0f, SyrupDripEmitter.ForceAt(0.1f));
        Assert.Less(SyrupDripEmitter.ForceAt(0.5f), 0f);
        Assert.GreaterOrEqual(MixedSummonPortal.DripPoints.Length, 8);
        foreach (Vector3 p in MixedSummonPortal.DripPoints) Assert.Less(p.y, 0f, "흘러내림은 가로 가시 줄 아래에서");
        Vector3 local = MixedSummonPortal.LocalPoint(new Vector2(1f, 0f));
        Assert.Less(local.x, 0f, "앞에서 보면 그림 오른쪽 = 마법진 -X");
        Assert.AreEqual(PortalPassage.CenterHeight, local.y, 1e-4f);
    }

    [Test]
    public void Camera_FacesStandingPortal_FromFront()
    {
        Vector3 spawn = new Vector3(0, 0, 0); float yaw = 90f;
        WitchRevealCamera.GiantCirclePose(spawn, yaw, out Vector3 pos, out Quaternion rot);
        Vector3 center = WitchRevealCamera.GiantPortalCenter(spawn, yaw);
        Assert.Greater(Vector3.Dot(pos - center, GiantRules.Forward(yaw)), 15f, "마법진 앞쪽");
        Assert.Less(Vector3.Angle(rot * Vector3.forward, center - pos), 0.5f);
        Assert.Less(Mathf.Abs((rot * Vector3.forward).y), 0.25f, "위에서 내려다보지 않고 거의 정면");
    }

    [Test]
    public void Assets_PortalMaterialAndClipShaderAreWired()
    {
        GiantSettingsSO s = AssetDatabase.LoadAssetAtPath<GiantSettingsSO>("Assets/Resources/Escape/GiantSettings.asset");
        Assert.IsNotNull(s.PortalMaterial);
        Assert.AreEqual("TagOfChaos/MixedPortal", s.PortalMaterial.shader.name);
        Assert.IsNotNull(s.PortalMaterial.GetTexture("_MainTex"));
        Assert.IsNotNull(s.PortalMaterial.GetTexture("_OrderTex"));
        Assert.IsNotNull(s.PortalClipMaterial);
        Assert.AreEqual("TagOfChaos/GiantPortalClip", s.PortalClipMaterial.shader.name);
        Assert.IsFalse(ShaderUtil.ShaderHasError(s.PortalMaterial.shader));
        Assert.IsFalse(ShaderUtil.ShaderHasError(s.PortalClipMaterial.shader));
    }
}
