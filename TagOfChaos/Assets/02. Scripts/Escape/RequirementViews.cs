using System.Collections.Generic;
using UnityEngine;

// 오른쪽 위 "필요한 재료" 줄을 역할마다 만드는 규칙(Request1009Plan.md §103.1). EscapeHud는 줄 UI만 그리고, 무엇을 보일지는 여기서 정한다.
// - 추상화: IRequirementView.Fill
// - 상속: RequirementViewBase(재료 아이콘·색, 흰 사각형)
// - 다형성: 쿠키(이름 + % / OK) · 술래(이름 + 넣었으면 ✓, %는 숨김) · 스파이(로켓 칸)
// - 캡슐화: 숨길 것·보일 것은 각 뷰 안에만
public readonly struct RequirementEntry
{
    public readonly Sprite Icon;
    public readonly Color Color;
    public readonly string Label;
    public readonly bool Done;
    public RequirementEntry(Sprite icon, Color color, string label, bool done) { Icon = icon; Color = color; Label = label; Done = done; }
}

public interface IRequirementView
{
    void Fill(IEscapeStateView s, double now, List<RequirementEntry> into);
}

public abstract class RequirementViewBase : IRequirementView
{
    public const string Check = "✓";
    protected readonly EscapeCatalogSO Catalog;
    protected readonly EscapeTextsSO Texts;
    private readonly Sprite white;

    protected RequirementViewBase(EscapeCatalogSO catalog, EscapeTextsSO texts, Sprite white) { Catalog = catalog; Texts = texts; this.white = white; }

    public abstract void Fill(IEscapeStateView s, double now, List<RequirementEntry> into);

    protected Sprite White => white;

    protected RequirementEntry MaterialRow(ItemSO item, string label, bool done) =>
        new RequirementEntry(item.Icon != null ? item.Icon : white, item.Icon != null ? Color.white : item.Tint, label, done);

    // §99.5 "재료 n/m" 머리 줄(쿠키·술래 공통)
    protected void AddProgressHeader(IEscapeStateView s, List<RequirementEntry> into)
    {
        if (s.RequiredBuildings > 0)
            into.Add(new RequirementEntry(white, new Color(0.95f, 0.8f, 0.35f), string.Format(Texts.materialsProgress, s.RepairedCount, s.RequiredBuildings), BuildingRules.ExitsShouldOpen(s)));
    }
}

// 쿠키: 재료 그림·이름 + 수리 % (다 되면 OK, 초록)
public sealed class CookieRequirementView : RequirementViewBase
{
    public CookieRequirementView(EscapeCatalogSO c, EscapeTextsSO t, Sprite white) : base(c, t, white) { }

    public override void Fill(IEscapeStateView s, double now, List<RequirementEntry> into)
    {
        AddProgressHeader(s, into);
        for (int i = 0; i < s.Buildings.Count; i++)
        {
            EscapeState.Building b = s.Buildings[i];
            if (!b.Active) continue;
            ItemSO item = Catalog.Find(b.MaterialId);
            if (item == null) { into.Add(new RequirementEntry(White, new Color(0.5f, 0.5f, 0.55f), $"{Texts.unknownMaterial}  {(b.Repaired ? "OK" : "...")}", b.Repaired)); continue; }
            string state = b.Repaired ? "OK" : $"{Mathf.RoundToInt(b.ProgressAtTime(now) * 100f)}%";
            into.Add(MaterialRow(item, $"{item.DisplayName}  {state}", b.Repaired));
        }
    }
}

// 술래: 어떤 재료가 필요한지 + 넣은(가동된) 재료에 ✓(진행 %는 숨긴다 — §74 P4, §103.1)
public sealed class MonsterRequirementView : RequirementViewBase
{
    public MonsterRequirementView(EscapeCatalogSO c, EscapeTextsSO t, Sprite white) : base(c, t, white) { }

    public static string Label(string name, bool repaired) => repaired ? $"{name}  {Check}" : name;

    public override void Fill(IEscapeStateView s, double now, List<RequirementEntry> into)
    {
        AddProgressHeader(s, into);
        for (int i = 0; i < s.Buildings.Count; i++)
        {
            EscapeState.Building b = s.Buildings[i];
            if (!b.Active) continue;
            ItemSO item = Catalog.Find(b.MaterialId);
            if (item == null) continue;
            into.Add(MaterialRow(item, Label(item.DisplayName, b.Repaired), b.Repaired));
        }
    }
}

// 스파이: 로켓 칸(예전 EscapeHud.AddRocketEntries 그대로)
public sealed class SpyRequirementView : RequirementViewBase
{
    private readonly int maxRows;
    public SpyRequirementView(EscapeCatalogSO c, EscapeTextsSO t, Sprite white, int maxRows) : base(c, t, white) { this.maxRows = maxRows; }

    public override void Fill(IEscapeStateView s, double now, List<RequirementEntry> into)
    {
        if (s.RocketSlots.Count == 0) return;
        Color rocketColor = new Color(1f, 0.55f, 0.2f);
        into.Add(new RequirementEntry(White, rocketColor, Texts.rocketTitle, s.RocketComplete));
        for (int i = 0; i < s.RocketSlots.Count; i++)
        {
            EscapeState.Slot slot = s.RocketSlots[i];
            if (into.Count >= maxRows - 1) break;
            ItemSO item = slot.Accepts != null && slot.Accepts.Length > 0 ? Catalog.Find(slot.Accepts[0]) : null;
            bool single = slot.Accepts != null && slot.Accepts.Length == 1;
            string name = item != null ? item.DisplayName : slot.Label;
            string state = slot.Filled ? Check : slot.KitHalf ? Texts.rocketKitHalf : "0%";
            Sprite icon = single && item != null && item.Icon != null ? item.Icon : White;
            Color color = icon != White ? Color.white : single && item != null ? item.Tint : new Color(0.85f, 0.85f, 0.9f);
            into.Add(new RequirementEntry(icon, color, $"{name}  {state}", slot.Filled));
        }
        int kitsUsed = 0;
        if (Catalog.RepairKit != null)
            for (int i = 0; i < s.Items.Count; i++)
            {
                EscapeState.Item it = s.Items[i];
                if (it.Id == Catalog.RepairKit.ItemId && it.Loc == ItemLocation.Gone) kitsUsed++;
            }
        ItemSO kit = Catalog.RepairKit;
        into.Add(new RequirementEntry(kit != null && kit.Icon != null ? kit.Icon : White, kit != null && kit.Icon != null ? Color.white : rocketColor,
            string.Format(Texts.rocketKits, kitsUsed), false));
    }
}
