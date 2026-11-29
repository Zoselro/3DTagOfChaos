// 한글 줄바꿈(Request1127 13부): TMP는 한글을 글자 사이 어디서나 끊어 "마카롱 할아/버지"처럼 단어가 갈린다.
// 띄어쓰기로 나뉜 단어를 하나씩 <nobr>로 감싸 띄어쓰기에서만 줄이 바뀌게 한다(글자칸의 서식 문자 사용이 켜져 있어야 한다).
// 캡슐화: 꾸밈 규칙은 이 클래스만 알고, 부르는 쪽은 Apply만 쓴다.
public static class WordKeep
{
    private const string Open = "<nobr>", Close = "</nobr>";

    public static string Apply(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf(' ') < 0 || text.Contains(Open)) return text;
        return Open + string.Join(Close + " " + Open, text.Split(' ')) + Close;
    }
}
