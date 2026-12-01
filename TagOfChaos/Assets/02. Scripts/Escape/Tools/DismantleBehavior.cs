// 해체 도구: 가동된 건물에서 재료를 뺀다(누르기 — DismantleBegin·Dismantle 요청, 왼쪽 클릭으로 쓰지 않음).
public sealed class DismantleBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.Dismantle;
    public override bool UsedByClick => false;
}
