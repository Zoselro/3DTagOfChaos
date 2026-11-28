// 결과 화면 제목·숫자 설명(Request1127 12부 L4, 순수 — EditMode 시험). 승리 조건이 없어져 승패 제목은 없다(사용자 결정):
// 탈출 판만 "쿠키 {0}명 탈출!"을 보이고, 그 밖의 결과는 제목을 숨긴다(null). 문구 모양은 프리팹 값으로 받는다.
public static class ResultHeadline
{
    public static string TextFor(GameResult result, int escapedCookies, string escapedFormat)
    {
        if (result != GameResult.EscapeEnded || string.IsNullOrEmpty(escapedFormat)) return null;
        return Format(escapedFormat, escapedCookies, 0);
    }

    // "탈출한 쿠키 {0} / {1}" · "남은 쿠키 {0} / {1}" — 모양이 비었거나 틀리면 예전처럼 "a / b"
    public static string Count(string format, int value, int total) =>
        string.IsNullOrEmpty(format) ? value + " / " + total : Format(format, value, total);

    private static string Format(string format, int a, int b)
    {
        try { return string.Format(format, a, b); }
        catch (System.FormatException) { return a + " / " + b; }
    }
}
