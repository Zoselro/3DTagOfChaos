// Request1202 P1 #8 술래 좌클릭 잡기의 시간(선딜레이 → GrabKill 동작 → 후딜레이)을 한 곳에(캡슐화).
// 방장 판정(잡기 간격 검사·AI 사라짐)과 모든 화면(진행도)이 같은 상수를 쓴다 — 화면마다 클립 길이로 덮어쓰지 않는다.
public static class GrabTiming
{
    public const float WindupSeconds = 0.3f;   // 선딜레이(클립 앞 정지) — 끝나는 순간에 잡힘을 판정한다
    public const float ClipSeconds = 2.63f;    // GrabKill 클립 길이(1~80프레임)
    public const float RecoverSeconds = 0.5f;  // 후딜레이(클립 뒤 정지)

    public const float TotalSeconds = WindupSeconds + ClipSeconds + RecoverSeconds;
    public const float StrikeAt = WindupSeconds;                // 잡기를 시작하고 잡힘 판정까지
    public const float AfterStrikeSeconds = TotalSeconds - StrikeAt; // 잡힘 판정부터 동작 끝까지
}
