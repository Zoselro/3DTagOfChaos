using System;
using System.Linq;
using NUnit.Framework;

// Request1202Plan.md 3장 P2 묶음 ① escape-items 단계 — #22 뿅망치 완전 제거(번호 자리 보존), #23 판에서 녹음(대기실에서 녹음하지 못한 사람만).
public class Request1202P2ItemTests
{
    // ---------------- #22 뿅망치 완전 제거 ----------------

    // 저장된 에셋(ToolSO.kind, SoundCatalog 항목)의 번호가 밀리지 않게 자리만 남기고 이름을 바꿨다.
    [Test]
    public void Hammer_NumbersStayReserved()
    {
        Assert.AreEqual(0, (int)ToolKind.RemovedHammer);
        Assert.AreEqual(1, (int)ToolKind.StunGun);
        Assert.AreEqual(2, (int)ToolKind.WaterBalloon);
        Assert.AreEqual(605, (int)SoundId.RemovedHammerSwing);
        Assert.AreEqual(606, (int)SoundId.RemovedHammerBonk);
        Assert.IsFalse(Enum.GetNames(typeof(ToolKind)).Contains("Hammer"), "no live hammer kind");
        Assert.IsFalse(Enum.GetNames(typeof(SoundId)).Contains("HammerSwing") || Enum.GetNames(typeof(SoundId)).Contains("HammerBonk"));
    }

    // 도구별 동작 표에 망치가 없다 — 0번은 표에 없는 번호의 기본 동작으로 떨어진다.
    [Test]
    public void Hammer_NotInBehaviorTable()
    {
        ToolBehaviors table = ToolBehaviors.Default;
        Assert.IsFalse(table.Has(ToolKind.RemovedHammer));
        Assert.IsFalse(table.All.Any(b => b.Kind == ToolKind.RemovedHammer));
        Assert.IsFalse(table.All.Any(b => b.GetType().Name.Contains("Hammer")), "no hammer behavior class");
        Assert.IsFalse(table.For(ToolKind.RemovedHammer).HitsOneTarget, "fallback behavior hits no single target");
        Assert.IsNull(typeof(ToolUser).Assembly.GetType("HammerBehavior"), "HammerBehavior deleted");
        Assert.IsNull(typeof(ToolUser).Assembly.GetType("HammerClearance"), "HammerClearance deleted");
    }

    // 스파이 무작위 도구 = 기절총·물풍선 2종.
    [Test]
    public void SpyRandomTools_AreStunGunAndWaterBalloon()
    {
        EscapeCatalogSO c = EscapeCatalogSO.Current;
        Assert.NotNull(c);
        CollectionAssert.AreEquivalent(new[] { "StunGun", "WaterBalloon" }, c.SpyRandomTools.Select(t => t.ItemId).ToArray());
        foreach (ItemSO t in c.SpyRandomTools) Assert.AreNotEqual(ToolKind.RemovedHammer, t.Tool.Kind, t.ItemId);
        Assert.IsNull(c.Find("Hammer"));
    }

    // ---------------- #23 판에서 녹음 ----------------

    // 내 녹음이 없으면(대기실에서 녹음하지 못함) 녹음기 좌클릭 = 녹음, 있으면 = 내 AI에 붙이기(대기실에서 녹음한 사람은 그대로).
    [Test]
    public void RecorderClick_RecordsOnlyWithoutVoice()
    {
        Assert.AreEqual(VoiceFieldRecorder.RecorderClick.Record, VoiceFieldRecorder.Decide(hasVoice: false, holdingRecorder: true));
        Assert.AreEqual(VoiceFieldRecorder.RecorderClick.Attach, VoiceFieldRecorder.Decide(hasVoice: true, holdingRecorder: true));
        Assert.AreEqual(VoiceFieldRecorder.RecorderClick.None, VoiceFieldRecorder.Decide(hasVoice: false, holdingRecorder: false));
        Assert.AreEqual(VoiceFieldRecorder.RecorderClick.None, VoiceFieldRecorder.Decide(hasVoice: true, holdingRecorder: false));
    }

    // 판에서 녹음해도 같은 5초·같은 저장소(VoiceStore)를 쓴다.
    [Test]
    public void FieldRecording_UsesTheLobbyLength()
    {
        Assert.AreEqual(5, VoiceStore.Seconds);
        Assert.IsTrue(ToolBehaviors.Default.For(ToolKind.Recorder).AimsOwnDecoy, "recorder is the only own-decoy tool");
    }
}
