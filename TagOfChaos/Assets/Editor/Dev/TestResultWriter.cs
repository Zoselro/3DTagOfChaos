using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

// 개발 도구: EditMode 시험 전체를 돌리고 결과(실패 목록)를 프로젝트 밖 파일(_CleanupBackup/testresult.txt)에 쓴다.
// MCP 시험 실행이 준비 시간 제한(15 s)에 걸릴 때 쓴다.
public class TestResultWriter : ICallbacks
{
    public static string ResultPath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "_CleanupBackup", "testresult.txt");
    private readonly StringBuilder fails = new StringBuilder();
    private int passed, failed;

    public static string Run() => Run(null);

    // groups: 시험 이름 정규식(예: "Request101Tests") — null이면 전체
    public static string Run(string groups)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
        File.WriteAllText(ResultPath, "running");
        var api = ScriptableObject.CreateInstance<TestRunnerApi>();
        api.RegisterCallbacks(new TestResultWriter());
        var filter = new Filter { testMode = TestMode.EditMode };
        if (!string.IsNullOrEmpty(groups)) filter.groupNames = new[] { groups };
        api.Execute(new ExecutionSettings(filter));
        return "started";
    }

    public void RunStarted(ITestAdaptor testsToRun) { }
    public void TestStarted(ITestAdaptor test) { }
    public void TestFinished(ITestResultAdaptor result)
    {
        if (result.HasChildren) return;
        if (result.TestStatus == TestStatus.Failed) { failed++; fails.AppendLine("FAIL " + result.FullName + " :: " + (result.Message ?? "").Replace("\r", " ").Replace("\n", " ")); }
        else if (result.TestStatus == TestStatus.Passed) passed++;
    }
    public void RunFinished(ITestResultAdaptor result) => File.WriteAllText(ResultPath, $"done passed={passed} failed={failed}\n{fails}");
}
