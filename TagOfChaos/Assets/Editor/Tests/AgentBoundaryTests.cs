using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 담당자 경계 지킴 시험(AgentPlan.md 4.7). 요청별 처리기 표가 빠지거나 겹치지 않는지 본다.
public class AgentBoundaryTests
{
    // 씬·네트워크 없이 만든다: 생성자는 처리기 표를 설치하고 상자 보상 표만 만든다(manager는 람다 안에서만 쓴다).
    private static EscapeAuthority NewAuthority(out EscapeCatalogSO catalog)
    {
        catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        return new EscapeAuthority(null, catalog, null);
    }

    // 지킴 시험 ①: EscapeOp 값마다 처리기가 정확히 하나(Register가 같은 Op 두 번을 막으므로 "있다"만 보면 된다).
    [Test]
    public void EveryEscapeOp_HasExactlyOneHandler()
    {
        EscapeAuthority authority = NewAuthority(out EscapeCatalogSO catalog);
        try
        {
            foreach (EscapeOp op in (EscapeOp[])Enum.GetValues(typeof(EscapeOp)))
                Assert.IsTrue(authority.HasHandler(op), "No handler registered for " + op);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void Register_SameOpTwice_Throws()
    {
        EscapeAuthority authority = NewAuthority(out EscapeCatalogSO catalog);
        try
        {
            Assert.Throws<InvalidOperationException>(() =>
                authority.Register(new LegacyRequestHandler(EscapeOp.OpenChest, true, r => false)));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(catalog);
        }
    }

    // 1b 준비(AgentPlan.md 10.2 ①): 의심 이동 검사를 건너뛰는 요청은 끝내는 요청 6종뿐이다(예전 NeedsTrustedPosition 표).
    // 처리기를 옮길 때 NeedsTrustedPosition 값을 잘못 옮기면 여기서 잡힌다.
    [Test]
    public void NeedsTrusted_OnlyFinishingRequestsSkipSuspectCheck()
    {
        var finishing = new HashSet<EscapeOp>
        {
            EscapeOp.Drop, EscapeOp.DropAll, EscapeOp.RepairStop, EscapeOp.RepairFinish, EscapeOp.RemoveBomb, EscapeOp.HatFly,
        };
        EscapeAuthority authority = NewAuthority(out EscapeCatalogSO catalog);
        try
        {
            foreach (EscapeOp op in (EscapeOp[])Enum.GetValues(typeof(EscapeOp)))
                Assert.AreEqual(!finishing.Contains(op), authority.NeedsTrusted(op), "NeedsTrusted mismatch for " + op);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(catalog);
        }
    }
}
