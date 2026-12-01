// 패러글라이더(§90 P5): 공중에서 아이템 사용 키로 펴고 활공(Heaven Of Bakery 전용, 1회용). 들고 있으면 추락 경고를 하지 않는다.
public sealed class ParagliderBehavior : ToolBehavior
{
    public override ToolKind Kind => ToolKind.Paraglider;
    public override bool UsedByClick => false;
    public override bool SavesFromFall => true;

    public override void PressUseKey(PlayerInventory inventory) => inventory.OpenGlider();
}
