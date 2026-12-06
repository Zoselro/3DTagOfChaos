using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 천국의 베이커리 통행 검사(메뉴 Heaven Of Bakery/Check Passability)가 남긴 보고 — 맵 전체·건물 안, 몸 크기 5가지씩 모두 CLEAN.
// 건물 안(괴물 r 0.9) 쿠키 전용 칸은 숨는 곳으로 인정한다(사용자 결정 2026-12-06) — 건물별 칸 수가 아래 기준값보다 늘면 실패.
public class HeavenOfBakeryMapTests
{
    // 기준값: 건물별 숨는 칸 수(몸 5가지 중 가장 큰 값 — Thin 몸이 가장 크다). 근거 = 사용자 결정 2026-12-06(건물 안은 숨는 곳으로 인정).
    // Q3 밀 방앗간은 같은 날 결정(방 출발점을 홀 안으로, 홀 뒷벽 너머 껍데기 틈을 막음)대로 고친 뒤 다시 재서 660 → 146.
    // "(none)" = 건물 밖에서 뺀 쿠키 전용 칸 — 지금 0.
    private static readonly Dictionary<string, int> HidingBaseline = new Dictionary<string, int>
    {
        { "Building_Q1", 185 },   // 아몬드 공장
        { "Building_Q2", 345 },
        { "Building_Q3", 146 },   // 밀 방앗간
        { "Building_Q4", 123 },
        { "Building_Q5", 56 },    // 버터 공장 — Request1206(2026-12-06): 계단 2.3 m 뒤로·실내 동쪽 +0.46 m 뒤 다시 잼 277 → 56(계단 묶음 222 사라짐, 받침·오븐 묶음 55 → 56 = 넓힌 만큼)
        { HeavenOfBakeryMapBuilder.HidingOutside, 0 },
    };

    private static string Report()
    {
        Assume.That(System.IO.File.Exists(HeavenOfBakeryMapBuilder.PassabilityReport), "run the passability check first");
        return System.IO.File.ReadAllText(HeavenOfBakeryMapBuilder.PassabilityReport);
    }

    [Test]
    public void Passability_ReportIsCleanForAllBodies()
    {
        string report = Report();
        Assert.AreEqual(10, report.Split('\n').Count(l => l.StartsWith("CLEAN ")), report);
        StringAssert.DoesNotContain("ISSUES ", report);
    }

    // 방 출발점을 못 찾음(HallSeed)·방앗간 껍데기 상자가 홀·입구·출발점을 막음 — 보고의 WARN 줄
    [Test]
    public void Passability_ReportHasNoWarnings()
    {
        string[] warnings = Report().Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.StartsWith(HeavenOfBakeryMapBuilder.WarnTag)).ToArray();
        Assert.IsEmpty(warnings, string.Join("\n", warnings));
    }

    [Test]
    public void Passability_InteriorHidingCellsDoNotGrow()
    {
        string report = Report();
        string[] all = report.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        // 건물 안 검사를 한 보고인지는 표시 줄로 본다(숨는 칸이 하나도 없으면 hiding 줄이 0개일 수 있다)
        Assert.Contains(HeavenOfBakeryMapBuilder.InteriorCheckDone, all, "report has no '" + HeavenOfBakeryMapBuilder.InteriorCheckDone + "' line — old report, rerun the passability check with the current builder");
        string[] lines = all.Where(l => l.StartsWith(HeavenOfBakeryMapBuilder.HidingTag)).ToArray();
        foreach (string line in lines)
        {
            string[] parts = line.Substring(HeavenOfBakeryMapBuilder.HidingTag.Length).Trim().Split(' ');
            Assert.IsTrue(parts.Length == 2 && int.TryParse(parts[1], out _), "malformed hiding line: '" + line + "'");
            int cells = int.Parse(parts[1]);
            Assert.IsTrue(HidingBaseline.TryGetValue(parts[0], out int baseline), parts[0] + " has " + cells + " hiding cells but no baseline (new hiding area)");
            Assert.LessOrEqual(cells, baseline, parts[0] + " hiding cells grew: " + cells + " > baseline " + baseline);
        }
    }
}
