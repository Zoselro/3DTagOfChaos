using UnityEngine;

// 표정 바퀴 칸 이름(Request1202Plan.md 8.1 E12). 한글 문구는 에셋(Resources/UI/EmoteWheelTexts)에만 둔다 — 코드에는 한글을 쓰지 않는다.
// 에셋이 없거나 칸이 비면 표정 이름(영어)을 대신 보여 준다.
[CreateAssetMenu(menuName = "TagOfChaos/UI/Emote Wheel Texts", fileName = "EmoteWheelTexts")]
public class EmoteWheelTextsSO : ScriptableObject
{
    public const string ResourcePath = "UI/EmoteWheelTexts";

    [SerializeField] private string defaultName = "";
    [SerializeField] private string angryName = "";
    [SerializeField] private string sadName = "";
    [SerializeField] private string happyName = "";

    private static EmoteWheelTextsSO current;
    public static EmoteWheelTextsSO Current => current != null ? current : current = Resources.Load<EmoteWheelTextsSO>(ResourcePath);

    // 번호는 NetEyeExpression과 같다(0 기본 · 1 화남 · 2 슬픔 · 3 웃음).
    public string NameOf(int expression)
    {
        string s;
        switch (expression)
        {
            case (int)EyeExpression.Angry: s = angryName; break;
            case (int)EyeExpression.Sad: s = sadName; break;
            case (int)EyeExpression.Happy: s = happyName; break;
            default: s = defaultName; break;
        }
        return string.IsNullOrEmpty(s) ? Fallback(expression) : s;
    }

    public static string Fallback(int expression) =>
        NetEyeExpression.IsValid(expression) ? ((EyeExpression)expression).ToString() : EyeExpression.Default.ToString();

    // 에셋이 없어도 부를 수 있게.
    public static string Name(int expression) => Current != null ? Current.NameOf(expression) : Fallback(expression);
}
