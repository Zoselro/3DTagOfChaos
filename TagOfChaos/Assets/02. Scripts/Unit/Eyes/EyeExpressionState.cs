// 눈 표정 계산(순수 C#, Request1202Plan.md 8.1 E4·E6·E11, 8.2 "표정 상태와 판정").
// 시각은 모두 공용 시계 Stamp(밀리초 정수, Net.Clock.Stamp — 넘치면 돌아감)라 늦게 들어온 사람도 같은 값을 얻는다.
// - 고르기(본인): 쿨다운 0.5초. 다시 고르면 5초를 새로 센다.
// - 공유 값(남): 받은 (표정, 고른 시각)을 그대로 넣고 같은 계산을 한다.
// - 화남·슬픔·웃음은 고른 뒤 5초 동안만, 그 밖(만료·음수 나이·기본)은 기본 표정이다.
public sealed class EyeExpressionState
{
    public const float HoldSeconds = 5f;
    public const float CooldownSeconds = 0.5f;

    private int expression = NetEyeExpression.Default;
    private int at;
    private bool picked;
    private int pickedAt;

    public int Expression => expression;
    public int At => at;

    public static float Age(int now, int at) => NetEyeExpression.AgeSeconds(now, at);

    // 5초 판정: 기본이 아니고 0 <= 나이 < 5이면 그 표정, 아니면 기본(음수 나이 = 시계 차이로 앞선 값도 기본).
    public static int Resolve(int expression, float age) =>
        expression != NetEyeExpression.Default && NetEyeExpression.IsValid(expression) && age >= 0f && age < HoldSeconds
            ? expression
            : NetEyeExpression.Default;

    public int ExpressionAt(int now) => Resolve(expression, Age(now, at));

    // 지금 표정이 남은 시간(초). 기본이면 0.
    public float RemainingAt(int now)
    {
        if (ExpressionAt(now) == NetEyeExpression.Default) return 0f;
        return HoldSeconds - Age(now, at);
    }

    // 쿨다운이 지났는지. 시계가 거꾸로 간 값(음수 나이)은 막지 않는다.
    public bool CanPick(int now)
    {
        if (!picked) return true;
        float age = Age(now, pickedAt);
        return age < 0f || age >= CooldownSeconds;
    }

    // 본인이 고른다. 쿨다운 중이거나 범위 밖이면 false(아무것도 바뀌지 않음).
    public bool TryPick(int newExpression, int now)
    {
        if (!NetEyeExpression.IsValid(newExpression) || !CanPick(now)) return false;
        expression = newExpression;
        at = now;
        picked = true;
        pickedAt = now;
        return true;
    }

    // 공유 값(남의 표정, 또는 다시 들어온 본인 값)을 넣는다. 쿨다운 기록은 건드리지 않는다.
    public void SetShared(int sharedExpression, int sharedAt)
    {
        expression = NetEyeExpression.IsValid(sharedExpression) ? sharedExpression : NetEyeExpression.Default;
        at = sharedAt;
    }

    // Applies a shared-value read. A missing key clears other players' expressions, but not my own character's:
    // my pick is shown before my write echoes back, so another notification arriving first must not wipe it.
    public void ApplyShared(bool found, int sharedExpression, int sharedAt, bool localOwner)
    {
        if (found) SetShared(sharedExpression, sharedAt);
        else if (!localOwner) Clear();
    }

    public void Clear()
    {
        expression = NetEyeExpression.Default;
        at = 0;
    }
}
