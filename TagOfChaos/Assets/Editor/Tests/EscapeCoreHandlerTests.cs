using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 1b(AgentPlan.md 10.2 ②): 판 흐름 요청 12종이 임시 처리기(LegacyRequestHandler)가 아닌 진짜 처리기로 등록됐는지,
// 그리고 옮기며 자격 검사(RequiresActiveEscaper)·의심 이동 검사(NeedsTrustedPosition) 값이 예전 동작 그대로인지 본다.
public class EscapeCoreHandlerTests
{
    // Op → (처리기 형식, RequiresActiveEscaper, NeedsTrustedPosition)
    private static readonly Dictionary<EscapeOp, (Type type, bool requiresActive, bool needsTrusted)> Expected =
        new Dictionary<EscapeOp, (Type, bool, bool)>
        {
            { EscapeOp.OpenChest, (typeof(OpenChestHandler), true, true) },
            { EscapeOp.RocketInsert, (typeof(RocketInsertHandler), false, true) },
            { EscapeOp.RocketBoard, (typeof(RocketBoardHandler), false, true) },
            { EscapeOp.Exit, (typeof(ExitHandler), false, true) },
            { EscapeOp.RepairBegin, (typeof(RepairBeginHandler), false, true) },
            { EscapeOp.RepairStop, (typeof(RepairStopHandler), false, false) },
            { EscapeOp.RepairFinish, (typeof(RepairStopHandler), false, false) },
            { EscapeOp.DismantleBegin, (typeof(DismantleBeginHandler), false, true) },
            { EscapeOp.Dismantle, (typeof(DismantleHandler), false, true) },
            { EscapeOp.RainbowOpen, (typeof(RainbowOpenHandler), false, true) },
            { EscapeOp.RainbowBreak, (typeof(RainbowBreakHandler), false, true) },
            { EscapeOp.RainbowHit, (typeof(RainbowHitHandler), false, true) },
        };

    // 씬·네트워크 없이 만든다(AgentBoundaryTests와 같은 방식 — 생성자는 처리기 표를 설치하고 상자 보상 표만 만든다).
    private static EscapeAuthority NewAuthority(out EscapeCatalogSO catalog)
    {
        catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        return new EscapeAuthority(null, catalog, null);
    }

    private static IReadOnlyDictionary<EscapeOp, IEscapeRequestHandler> HandlersOf(EscapeAuthority authority)
    {
        FieldInfo field = typeof(EscapeAuthority).GetField("handlers", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(field, "EscapeAuthority.handlers field not found");
        return (Dictionary<EscapeOp, IEscapeRequestHandler>)field.GetValue(authority);
    }

    private static bool RequiresActiveEscaper(IEscapeRequestHandler handler)
    {
        PropertyInfo property = typeof(EscapeRequestHandler).GetProperty("RequiresActiveEscaper", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(property, "EscapeRequestHandler.RequiresActiveEscaper not found");
        return (bool)property.GetValue(handler);
    }

    [Test]
    public void CoreOps_UseRealHandlers()
    {
        EscapeAuthority authority = NewAuthority(out EscapeCatalogSO catalog);
        try
        {
            IReadOnlyDictionary<EscapeOp, IEscapeRequestHandler> handlers = HandlersOf(authority);
            foreach (KeyValuePair<EscapeOp, (Type type, bool requiresActive, bool needsTrusted)> e in Expected)
            {
                Assert.IsTrue(handlers.TryGetValue(e.Key, out IEscapeRequestHandler handler), "No handler for " + e.Key);
                Assert.IsNotInstanceOf<LegacyRequestHandler>(handler, e.Key + " is still a legacy handler");
                Assert.IsInstanceOf<EscapeRequestHandler>(handler, e.Key + " does not use the template parent");
                Assert.AreEqual(e.Value.type, handler.GetType(), "Handler type mismatch for " + e.Key);
                Assert.AreEqual(e.Key, handler.Op, "Op mismatch for " + e.Key);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void CoreOps_KeepEligibilityAndTrustFlags()
    {
        EscapeAuthority authority = NewAuthority(out EscapeCatalogSO catalog);
        try
        {
            IReadOnlyDictionary<EscapeOp, IEscapeRequestHandler> handlers = HandlersOf(authority);
            foreach (KeyValuePair<EscapeOp, (Type type, bool requiresActive, bool needsTrusted)> e in Expected)
            {
                IEscapeRequestHandler handler = handlers[e.Key];
                Assert.AreEqual(e.Value.requiresActive, RequiresActiveEscaper(handler), "RequiresActiveEscaper mismatch for " + e.Key);
                Assert.AreEqual(e.Value.needsTrusted, handler.NeedsTrustedPosition, "NeedsTrustedPosition mismatch for " + e.Key);
                Assert.AreEqual(e.Value.needsTrusted, authority.NeedsTrusted(e.Key), "NeedsTrusted mismatch for " + e.Key);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(catalog);
        }
    }

    // 해체 기록: 같은 건물을 충분히 눌렀을 때만 통과하고, Forget 뒤에는 처음부터다.
    [Test]
    public void DismantleTracker_RequiresSameBuildingAndDuration()
    {
        var tracker = new DismantleTracker();
        float seconds = EscapeState.DismantleSeconds;
        Assert.IsFalse(tracker.HeldLongEnough(1, 0, 100f, seconds), "no record");
        tracker.Begin(1, 0, 10f);
        Assert.IsFalse(tracker.HeldLongEnough(1, 0, 10f + 5f, seconds), "too short");
        Assert.IsFalse(tracker.HeldLongEnough(1, 2, 10f + seconds, seconds), "other building");
        Assert.IsFalse(tracker.HeldLongEnough(2, 0, 10f + seconds, seconds), "other actor");
        Assert.IsTrue(tracker.HeldLongEnough(1, 0, 10f + seconds, seconds));
        tracker.Forget(1);
        Assert.IsFalse(tracker.HeldLongEnough(1, 0, 10f + seconds, seconds), "forgotten");
    }
}
