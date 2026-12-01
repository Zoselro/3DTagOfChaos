// 헬리콥터 모자(§25.5 H, §82 H1): 들고 아이템 사용 키 — 떠올라 맵 밖으로. 판정은 방장(HatFly 요청).
public sealed class HeliHatBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.HeliHat;
    public override bool UsedByClick => false;

    public override void PressUseKey(PlayerInventory inventory) => inventory.RequestHatFly();
}
