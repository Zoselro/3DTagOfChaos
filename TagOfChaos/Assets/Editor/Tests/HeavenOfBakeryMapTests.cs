using System.Linq;
using NUnit.Framework;

// 천국의 베이커리 통행 검사(메뉴 Heaven Of Bakery/Check Passability)가 남긴 보고 — 맵 전체·건물 안, 몸 크기 5가지씩 모두 CLEAN
public class HeavenOfBakeryMapTests
{
    [Test]
    public void Passability_ReportIsCleanForAllBodies()
    {
        Assume.That(System.IO.File.Exists(HeavenOfBakeryMapBuilder.PassabilityReport), "run the passability check first");
        string report = System.IO.File.ReadAllText(HeavenOfBakeryMapBuilder.PassabilityReport);
        Assert.AreEqual(10, report.Split('\n').Count(l => l.StartsWith("CLEAN ")), report);
        StringAssert.DoesNotContain("ISSUES ", report);
    }
}
