using UnityEngine;

// 표정 바퀴 칸 배치와 고르기(Request1202Plan.md 8.1 E12·E13). 화면과 떨어진 순수 계산이라 시험으로 경계를 확인한다.
// - 각도는 화면 오른쪽 = 0도, 반시계 방향으로 커진다(화면 위 = 90도).
// - 칸은 120도씩: 웃음 [30, 150) 위 · 화남 [150, 270) 왼쪽 아래 · 슬픔 [270, 390) 오른쪽 아래. 경계 각도는 반시계 방향 다음 칸에 속한다.
// - 가운데 원 안(반지름과 같아도 안)이면 기본. 원 밖이면 거리와 상관없이 방향만 본다(바퀴 바깥도 된다).
public static class EmoteWheelLayout
{
    public const float SectorDegrees = 120f;
    public const float HappyStart = 30f;
    public const float AngryStart = 150f;
    public const float SadStart = 270f;

    // 30도 같은 경계 방향이 부동소수 오차로 앞 칸에 들어가지 않게 하는 여유(도).
    private const float AngleEpsilon = 0.001f;

    public static readonly int[] Sectors = { (int)EyeExpression.Happy, (int)EyeExpression.Angry, (int)EyeExpression.Sad };

    // offsetFromCenter와 centerRadius는 같은 단위(화면 픽셀이면 둘 다 픽셀)여야 한다.
    public static int Pick(Vector2 offsetFromCenter, float centerRadius)
    {
        float r = Mathf.Max(0f, centerRadius);
        if (offsetFromCenter.sqrMagnitude <= r * r) return (int)EyeExpression.Default;
        float a = Mathf.Repeat(AngleOf(offsetFromCenter) + AngleEpsilon, 360f);
        if (a >= HappyStart && a < AngryStart) return (int)EyeExpression.Happy;
        if (a >= AngryStart && a < SadStart) return (int)EyeExpression.Angry;
        return (int)EyeExpression.Sad;
    }

    // 캔버스 단위의 가운데 원 반지름을 캔버스 배율로 픽셀로 바꿔 고른다 — 해상도·배율이 바뀌어도 같은 칸이 된다.
    public static int PickOnScreen(Vector2 pointerPixels, Vector2 centerPixels, float centerRadiusCanvasUnits, float canvasScale) =>
        Pick(pointerPixels - centerPixels, centerRadiusCanvasUnits * Mathf.Max(0f, canvasScale));

    // 0 ~ 360도
    public static float AngleOf(Vector2 v)
    {
        float a = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        return a < 0f ? a + 360f : a;
    }

    public static float StartAngle(int expression)
    {
        switch (expression)
        {
            case (int)EyeExpression.Happy: return HappyStart;
            case (int)EyeExpression.Angry: return AngryStart;
            case (int)EyeExpression.Sad: return SadStart;
            default: return 0f;
        }
    }

    public static float CentreAngle(int expression) => StartAngle(expression) + SectorDegrees * 0.5f;

    // 칸 가운데 방향으로 distance만큼 떨어진 자리(캔버스 단위).
    public static Vector2 CentreOffset(int expression, float distance)
    {
        float rad = CentreAngle(expression) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * distance;
    }
}
