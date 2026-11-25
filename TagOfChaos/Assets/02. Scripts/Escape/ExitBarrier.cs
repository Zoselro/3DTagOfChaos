using UnityEngine;

// §109 X 스파이는 열린 탈출구에 들어갈 수 없다(사용자: 스파이가 출구 통로에 서 있으면 마녀가 부른 거대 괴물이 들어오지 못했다).
// 문 자리(문 평면)에 보이지 않는 벽을 세우고, 통과할 수 없는 사람의 화면에서만 켠다 — 몸을 움직이는 건 주인 화면이므로 거기서만 막으면 된다.
// 쿠키·괴물 화면에는 벽이 없다(그대로 탈출·추격). 레이어는 Ignore Raycast(조준·투사체 판정에 걸리지 않게).
public interface IExitPassRule
{
    bool CanPass();
}

public sealed class SpyBlockedRule : IExitPassRule
{
    public bool CanPass() => !RoomState.IsLocalSpy();
}

public class ExitBarrier : MonoBehaviour
{
    public const float Height = 8f, Thickness = 0.6f;
    private BoxCollider wall;
    private IExitPassRule rule;

    public bool WallOn => wall != null && wall.enabled;

    public static ExitBarrier Create(Transform gate, Vector3 doorCenter, Vector3 outward, float halfWidth, IExitPassRule rule)
    {
        var go = new GameObject("ExitBarrier");
        go.layer = 2; // Ignore Raycast
        go.transform.SetParent(gate, true);
        go.transform.SetPositionAndRotation(doorCenter, Quaternion.LookRotation(outward, Vector3.up));
        var b = go.AddComponent<ExitBarrier>();
        b.rule = rule;
        b.wall = go.AddComponent<BoxCollider>();
        b.wall.size = new Vector3(halfWidth * 2f + EscapeGate.DoorwaySideMargin * 2f, Height, Thickness);
        b.wall.enabled = false;
        return b;
    }

    // 문이 열렸고 이 화면의 사람이 지나갈 수 없을 때만 벽.
    public void SetOpen(bool open)
    {
        bool on = open && rule != null && !rule.CanPass();
        if (wall != null && wall.enabled != on) wall.enabled = on;
    }
}
