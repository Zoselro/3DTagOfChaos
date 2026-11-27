using NUnit.Framework;

// Plan.md/V11FixPlan.md — research.md 11차 V-xx 수정 시험.
public class Audit11Tests
{
    // V-01: 방장이 바뀌어도 이전 방장이 판정한 밟기를 다시 판정하지 않는다.
    [Test]
    public void GiantStomp_NotJudgedAgainAfterMasterSwitch()
    {
        double stomp = 100.0;
        double afterImpact = stomp + GiantRules.StompImpactSeconds + 0.1;
        double judged = GiantRules.AdoptJudgedStomp(stomp, -1, afterImpact + 30.0);
        Assert.AreEqual(stomp, judged, "a stomp whose foot already landed is taken as judged");
        Assert.IsFalse(GiantRules.ShouldJudgeStomp(stomp, judged, afterImpact + 30.0));

        double early = GiantRules.AdoptJudgedStomp(stomp, -1, stomp + 0.1);
        Assert.AreEqual(-1, early, "a stomp still in the air is left for the new master");
        Assert.IsTrue(GiantRules.ShouldJudgeStomp(stomp, early, afterImpact));

        Assert.IsFalse(GiantRules.ShouldJudgeStomp(stomp, -1, stomp + GiantRules.StompImpactSeconds + GiantRules.StompJudgeWindow + 0.01),
            "an old stomp outside the judge window is not judged");
        Assert.IsFalse(GiantRules.ShouldJudgeStomp(0, -1, 10.0), "no stomp yet");
        Assert.IsFalse(GiantRules.ShouldJudgeStomp(stomp, -1, stomp + 0.1), "before the foot lands");
    }

    // V-05: 메시지 큐를 켜는 코드는 PUN 씬 로드 관리(RoomSceneFollower·PunSceneLoad)와 방을 떠나는 경로에만 있다.
    [Test]
    public void MessageQueue_OnlyResumedByAllowedFiles()
    {
        var allowed = new System.Collections.Generic.HashSet<string>
        {
            "RoomSceneFollower.cs", "PunSceneLoad.cs", "RoomExitController.cs", "RegionMove.cs",
            "PhotonSceneSync.cs", // §115 S5: PunSceneLoad의 큐 잡기/풀기를 감싸는 층 Photon 구현으로 옮겼다
        };
        foreach (string path in System.IO.Directory.GetFiles("Assets/02. Scripts", "*.cs", System.IO.SearchOption.AllDirectories))
        {
            foreach (string line in System.IO.File.ReadAllLines(path))
            {
                string code = line.Split(new[] { "//" }, System.StringSplitOptions.None)[0];
                if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"IsMessageQueueRunning\s*=\s*true")) continue;
                Assert.IsTrue(allowed.Contains(System.IO.Path.GetFileName(path)), path + " resumes the message queue");
            }
        }
    }

    private const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;

    // V-12: 씬이 바뀌면 문 대기 쓰기를 버린다.
    [Test]
    public void DoorPendingWrites_ClearedOnSceneLoad()
    {
        var table = (System.Collections.IDictionary)typeof(InteractableDoor).GetField("masterPendingWrites", Hidden).GetValue(null);
        table["Door_Test"] = (byte)1;
        typeof(InteractableDoor).GetMethod("OnAnySceneLoaded", Hidden).Invoke(null, new object[] { default(UnityEngine.SceneManagement.Scene), UnityEngine.SceneManagement.LoadSceneMode.Single });
        Assert.AreEqual(0, table.Count);
    }

    // V-19: 방을 나가면 시작 기록(중복 방지 시각·대기 요청)을 버리고, 같은 맵 피하기는 남긴다.
    [Test]
    public void GameStart_RoomLeaveClearsStartRecord()
    {
        System.Type t = typeof(GameStartAuthority);
        t.GetField("lastStartTime", Hidden).SetValue(null, 123f);
        t.GetField("pendingRequester", Hidden).SetValue(null, 7);
        t.GetField("lastMap", Hidden).SetValue(null, "CandyForest");
        try
        {
            // System.Type watcher = t.GetNestedType("RoomLeaveWatcher", Hidden);
            // var w = (Photon.Realtime.IMatchmakingCallbacks)System.Activator.CreateInstance(watcher, true);
            // w.OnLeftRoom();
            // §115 S7: PUN 콜백 클래스(RoomLeaveWatcher) 대신 감싸는 층 Left 알림을 받는 OnLeftRoom(Request1127 시험 정리)
            t.GetMethod("OnLeftRoom", Hidden).Invoke(null, null);
            Assert.AreEqual(float.NegativeInfinity, (float)t.GetField("lastStartTime", Hidden).GetValue(null));
            Assert.AreEqual(-1, (int)t.GetField("pendingRequester", Hidden).GetValue(null));
            Assert.AreEqual("CandyForest", (string)t.GetField("lastMap", Hidden).GetValue(null), "map avoidance is kept (Q3)");
        }
        finally
        {
            t.GetField("lastMap", Hidden).SetValue(null, null);
            t.GetField("lastStartTime", Hidden).SetValue(null, float.NegativeInfinity);
        }
    }

    // V-11: 잡기 확정은 캐시(HitCount)뿐 아니라 이번 씬에 확정한 피해자 목록도 본다.
    [Test]
    public void GrabKill_ChecksConfirmedVictims()
    {
        string src = System.IO.File.ReadAllText("Assets/02. Scripts/Monster/GrabKillAuthority.cs");
        StringAssert.Contains("!confirmedVictims.Contains(victim.ActorNumber)", src);
        StringAssert.Contains("confirmedVictims.Add(victim.ActorNumber)", src);
        StringAssert.Contains("confirmedVictims.Clear()", src);
    }

    // V-13: 런타임 코드의 이름 검색(GameObject.Find)은 씬마다 캐시하는 SceneSpawnPoints 한 곳에만 있다.
    [Test]
    public void GameObjectFind_OnlyInSceneSpawnPoints()
    {
        foreach (string path in System.IO.Directory.GetFiles("Assets/02. Scripts", "*.cs", System.IO.SearchOption.AllDirectories))
        {
            if (System.IO.Path.GetFileName(path) == "SceneSpawnPoints.cs") continue;
            foreach (string line in System.IO.File.ReadAllLines(path))
            {
                string code = line.Split(new[] { "//" }, System.StringSplitOptions.None)[0];
                Assert.IsFalse(code.Contains("GameObject.Find("), path + " calls GameObject.Find");
            }
        }
    }

    // V-04: 바주카·거대 괴물 밟기는 잡기와 같은 보호 규칙(KillRules)을 거친다.
    [Test]
    public void BazookaAndStomp_UseKillRules()
    {
        Assert.IsTrue(KillRules.IsShielded(null), "no character -> cannot be hurt");
        string authority = System.IO.File.ReadAllText("Assets/02. Scripts/Escape/EscapeAuthority.cs");
        StringAssert.Contains("c.Role == CharacterRole.Monster || KillRules.IsShielded(c)", authority);
        StringAssert.Contains("KillRules.IsDecoyShielded(manager, d.Id, now)", authority);
        string brain = System.IO.File.ReadAllText("Assets/02. Scripts/Escape/Giant/GiantBrain.cs");
        Assert.GreaterOrEqual(System.Text.RegularExpressions.Regex.Matches(brain, @"KillRules\.IsShielded\(c\)").Count, 2, "stomp judge + body stomp target");
    }
}
