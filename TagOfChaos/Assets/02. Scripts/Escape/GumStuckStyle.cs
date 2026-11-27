using UnityEngine;

// 껌 수류탄에 맞은 캐릭터의 껌 크기(Request1127 6부 G3). 예전에는 덩어리를 루트 크기로만, 껌 줄 굵기를 고정 2~12 cm로 정해
// 키 6.5 m 술래에게는 실처럼 희미했다. 캐릭터 키에 비례하게 한 곳에서 정한다(순수 값 — EditMode 시험).
public readonly struct GumStuckStyle
{
    public const float ModelDiameter = 0.95f; // SK_GumStuck 고리 지름(모델)
    public const float ModelHeight = 0.5f;    // SK_GumStuck 높이(모델)

    public readonly float GooDiameter;
    public readonly float GooHeight;
    public readonly float StrandMin;
    public readonly float StrandMax;

    private GumStuckStyle(float diameter, float height, float strandMin, float strandMax)
    {
        GooDiameter = diameter;
        GooHeight = height;
        StrandMin = strandMin;
        StrandMax = strandMax;
    }

    // 술래 6.5 m → 덩어리 지름 1.6 m·높이 1.1 m(정강이까지), 껌 줄 0.12~0.49 m. 쿠키(1.5 m 안팎)도 같은 비율.
    public static GumStuckStyle ForHeight(float height)
    {
        float h = Mathf.Max(1.5f, height);
        return new GumStuckStyle(h * 0.25f, h * 0.17f, h * 0.018f, h * 0.075f);
    }

    // 모델(지름 0.95·높이 0.5)을 이 크기로 늘리는 비율
    public Vector3 ModelScale => new Vector3(GooDiameter / ModelDiameter, GooHeight / ModelHeight, GooDiameter / ModelDiameter);
}
