using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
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
                authority.Register(new DuplicateProbe(EscapeOp.OpenChest)));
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

    // 지킴 시험 ③(AgentPlan.md 10.2 ③): 판 흐름 요청 12종의 처리기는 Requests/Core, 아이템 요청 20종은 Requests/Items에 있는 형식이다.
    // 새 요청을 더하면 두 표 중 하나에 넣어야 한다(빠지면 AllOps_AreClassified가 잡는다).
    private static readonly HashSet<EscapeOp> CoreOps = new HashSet<EscapeOp>
    {
        EscapeOp.OpenChest, EscapeOp.RocketInsert, EscapeOp.RocketBoard, EscapeOp.Exit, EscapeOp.RepairBegin, EscapeOp.RepairStop,
        EscapeOp.RepairFinish, EscapeOp.DismantleBegin, EscapeOp.Dismantle, EscapeOp.RainbowOpen, EscapeOp.RainbowBreak, EscapeOp.RainbowHit,
    };

    private static readonly HashSet<EscapeOp> ItemOps = new HashSet<EscapeOp>
    {
        EscapeOp.PickUp, EscapeOp.Drop, EscapeOp.DropAll, EscapeOp.ToolUse, EscapeOp.Throw, EscapeOp.SearchBomb, EscapeOp.HatFly,
        EscapeOp.HatEscape, EscapeOp.PlaceBomb, EscapeOp.RemoveBomb, EscapeOp.CageMash, EscapeOp.DecoyCatch, EscapeOp.MonsterWarp,
        EscapeOp.CarriageBoard, EscapeOp.CannonBoard, EscapeOp.SkyCannonBoard, EscapeOp.GlideOpen, EscapeOp.GlideClose, EscapeOp.FellFromSky,
        EscapeOp.CageBreak,   // Request1202 P1 #10 처리기는 escape-items(Requests/Items)
    };

    private const string CoreFolder = "/Escape/Requests/Core/";
    private const string ItemsFolder = "/Escape/Requests/Items/";

    private static Dictionary<EscapeOp, IEscapeRequestHandler> HandlersOf(EscapeAuthority authority)
    {
        FieldInfo field = typeof(EscapeAuthority).GetField("handlers", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "EscapeAuthority.handlers field not found");
        var table = field.GetValue(authority) as Dictionary<EscapeOp, IEscapeRequestHandler>;
        Assert.IsNotNull(table, "EscapeAuthority.handlers has an unexpected type");
        return table;
    }

    // 그 형식을 담은 스크립트 경로(파일 이름 = 형식 이름). 없으면 null.
    private static string ScriptPathOf(Type type)
    {
        foreach (string guid in AssetDatabase.FindAssets(type.Name + " t:MonoScript"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            if (script != null && script.GetClass() == type) return path;
        }
        return null;
    }

    [Test]
    public void AllOps_AreClassified()
    {
        Assert.AreEqual(12, CoreOps.Count);
        Assert.AreEqual(20, ItemOps.Count);
        foreach (EscapeOp op in (EscapeOp[])Enum.GetValues(typeof(EscapeOp)))
            Assert.IsTrue(CoreOps.Contains(op) ^ ItemOps.Contains(op), op + " must be in exactly one of CoreOps or ItemOps");
    }

    [Test]
    public void HandlerScripts_LiveInTheirOwnersFolder()
    {
        EscapeAuthority authority = NewAuthority(out EscapeCatalogSO catalog);
        try
        {
            foreach (KeyValuePair<EscapeOp, IEscapeRequestHandler> e in HandlersOf(authority))
            {
                string folder = CoreOps.Contains(e.Key) ? CoreFolder : ItemOps.Contains(e.Key) ? ItemsFolder : null;
                Assert.IsNotNull(folder, e.Key + " is not classified");
                string path = ScriptPathOf(e.Value.GetType());
                Assert.IsNotNull(path, "No script file named " + e.Value.GetType().Name + ".cs for " + e.Key);
                StringAssert.Contains(folder, path.Replace('\\', '/'), e.Key + " handler is in the wrong folder");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(catalog);
        }
    }

    // 모든 처리기가 템플릿 부모(EscapeRequestHandler)를 쓴다. 옛 임시 처리기 클래스는 3c에서 지웠고, 이름 비교는 되살아나지 않게 남겨 둔다.
    [Test]
    public void NoLegacyHandlerIsRegistered()
    {
        EscapeAuthority authority = NewAuthority(out EscapeCatalogSO catalog);
        try
        {
            foreach (KeyValuePair<EscapeOp, IEscapeRequestHandler> e in HandlersOf(authority))
            {
                Assert.AreNotEqual("LegacyRequestHandler", e.Value.GetType().Name, e.Key + " is still a legacy handler");
                Assert.IsInstanceOf<EscapeRequestHandler>(e.Value, e.Key + " does not use the template parent");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(catalog);
        }
    }

    // 지킴 시험(AgentPlan.md 10.6 #2, 3c): 게임 코드는 EscapeState 목록을 직접 바꾸지 않는다 — 쓰기는 EscapeStateWriter(EscapeStateView.cs)만,
    // 직렬화(Encode/Decode)는 EscapeState.cs만 한다. 목록은 internal이라 다른 어셈블리는 컴파일에서 막히고, 같은 어셈블리는 이 시험이 막는다.
    // 한계(3c 리뷰): 줄 단위 글자 검사라 목록을 지역 변수에 꺼내 쓰거나(var l = s.Items; l.Add) 줄을 나눠 쓰면 못 잡는다 — 리뷰가 함께 본다.
    private static readonly Regex StateListWrite = new Regex(
        @"\.(Items|Chests|Buildings|RocketSlots|Escaped|Boarded|Flights|Bombs|Decoys|Carriages|Cannons|Warps|Puddles|Slows|Glides|SpyGifts|Rainbows)\s*" +
        @"(\.(Add|AddRange|Insert|InsertRange|Remove|RemoveAt|RemoveAll|RemoveRange|Clear|Sort|Reverse)\(|\[[^\]]*\]\s*(=[^=>]|\+\+|--|[-+*/|&]=))");

    private static readonly HashSet<string> StateWriteOwners = new HashSet<string> { "EscapeState.cs", "EscapeStateView.cs" };

    // 아직 고치지 않은 파일(이름만). 비어 있으면 모든 게임 코드가 Writer를 쓴다.
    private static readonly HashSet<string> StateWritePending = new HashSet<string>();

    [Test]
    public void GameCode_WritesEscapeStateListsOnlyThroughWriter()
    {
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        var offenders = new List<string>();
        foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            string name = Path.GetFileName(file);
            if (StateWriteOwners.Contains(name) || StateWritePending.Contains(name)) continue;
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimStart();
                if (line.StartsWith("//")) continue;
                if (StateListWrite.IsMatch(line)) offenders.Add(file.Replace('\\', '/').Substring(root.Length) + ":" + (i + 1));
            }
        }
        Assert.IsEmpty(offenders, "EscapeState lists written outside EscapeStateWriter: " + string.Join(", ", offenders));
    }

    // 4단계(AgentPlan.md 4.4): 탈출 모드 밖은 EscapeSessions.Current(IEscapeSession)로만 판에 묻는다.
    // EscapeManager.Instance는 조립 자리(탈출 컴포넌트 붙이기·NavMesh 굽기)와 개발 도구만 쓴다.
    private static readonly HashSet<string> EscapeInstanceAssemblers = new HashSet<string>
    {
        "/Unit/HideOrSeekPlayer.cs",
        "/Environment/RuntimeNavMeshBaker.cs",
        "/Dev/OfflineModeBootstrap.cs",
        "/Dev/NetJumpProbe.cs",
    };

    // 인스턴스와 IEscapeSession에 올린 정적 질의 모두(같은 것을 정적 창구로 우회하지 않게).
    private static readonly Regex EscapeManagerDirect = new Regex(
        @"\bEscapeManager\.(Instance|IsActive|ActionsAllowed|HasLeftMap|HasEscaped|IsRidingVehicle|IsVehicleProtected)\b");

    [Test]
    public void OutsideEscape_UsesEscapeSessionNotManagerInstance()
    {
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        var offenders = new List<string>();
        foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            string rel = file.Replace('\\', '/').Substring(root.Length);
            if (rel.StartsWith("/Escape/") || EscapeInstanceAssemblers.Contains(rel)) continue;
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimStart();
                if (line.StartsWith("//")) continue;
                if (EscapeManagerDirect.IsMatch(line)) offenders.Add(rel + ":" + (i + 1));
            }
        }
        Assert.IsEmpty(offenders, "EscapeManager.Instance used outside Escape (use EscapeSessions.Current): " + string.Join(", ", offenders));
    }

    [Test]
    public void EscapeSessions_WithoutMatch_IsInertNullSession()
    {
        IEscapeSession none = EscapeSessions.Current;
        if (EscapeManager.Instance != null) Assert.Ignore("an EscapeManager is alive in this editor scene");
        Assert.IsFalse(none.IsActive);
        Assert.IsNull(none.State);
        Assert.IsFalse(none.HasLeftMap(1));
        Assert.IsFalse(none.HasEscaped(1));
        Assert.IsFalse(none.IsRidingVehicle(1));
        Assert.IsFalse(none.IsVehicleProtected(1));
        Assert.IsFalse(none.IsDeparting(0));
        Assert.IsNull(none.FirstEscapeFocus);
        Assert.IsNull(none.RocketTransform);
        Assert.AreEqual(EscapeManager.ActionsAllowed, none.ActionsAllowed);
        none.Request(EscapeOp.FellFromSky);   // no throw
    }

    // 같은 Op 두 번 등록 시험용 빈 처리기.
    private sealed class DuplicateProbe : IEscapeRequestHandler
    {
        public DuplicateProbe(EscapeOp op) => Op = op;
        public EscapeOp Op { get; }
        public bool NeedsTrustedPosition => true;
        public bool Handle(in EscapeRequest request) => false;
    }
}
