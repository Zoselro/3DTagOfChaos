using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 화면마다 "어느 오브젝트 = 어느 역할" 표(Request1127 13부, 편집기). 추상화: 설치 도구는 이 클래스만 안다.
// 규칙 이름: "A" = 아래 어딘가의 A · "A/B" = A 바로 아래 B · 끝에 "*" 붙이면 앞부분 일치("Tab_*"), 앞에 "*"면 뒷부분 일치("*Dropdown"),
// "*" 하나 = 모든 자식 · "type:TMP_InputField" = 그 부품이 붙은 오브젝트. 규칙은 적힌 차례대로 칠한다(뒤 규칙이 앞을 덮는다).
public abstract class ScreenSkin
{
    public abstract string Name { get; }
    protected abstract IEnumerable<(string path, SkinRole role)> Rules();
    protected virtual IEnumerable<string> Excluded() { yield break; } // 이 이름 아래는 다른 ScreenSkin이 맡는다

    // 템플릿 메서드: 구조 손보기 → 규칙대로 칠하기 → 자리 맞추기
    public int Apply(Transform root, WoodSkinSO skin)
    {
        BeforePaint(root, skin);
        var excluded = new HashSet<string>(Excluded());
        int n = 0;
        foreach (var (path, role) in Rules())
            foreach (Transform t in Find(root, path, excluded)) { role.Paint(t, skin); n++; }
        AfterPaint(root, skin);
        return n;
    }

    protected virtual void BeforePaint(Transform root, WoodSkinSO skin) { }
    protected virtual void AfterPaint(Transform root, WoodSkinSO skin) { }

    public static List<Transform> Find(Transform root, string path, HashSet<string> excluded)
    {
        var result = new List<Transform>();
        string[] parts = path.Split('/');
        var firsts = new List<Transform>();
        Collect(root, parts[0], excluded, firsts, true);
        foreach (Transform f in firsts) Walk(f, parts, 1, result);
        return result;
    }

    private static void Walk(Transform t, string[] parts, int i, List<Transform> result)
    {
        if (i >= parts.Length) { if (!result.Contains(t)) result.Add(t); return; }
        foreach (Transform c in t) if (Match(c, parts[i])) Walk(c, parts, i + 1, result);
    }

    private static void Collect(Transform t, string pattern, HashSet<string> excluded, List<Transform> into, bool isRoot)
    {
        if (Match(t, pattern)) into.Add(t);
        if (!isRoot && excluded.Contains(t.name)) return;
        foreach (Transform c in t) Collect(c, pattern, excluded, into, false);
    }

    private static bool Match(Transform t, string p)
    {
        if (p == "*") return true;
        if (p.StartsWith("type:")) return t.GetComponent(p.Substring(5)) != null;
        if (p.EndsWith("*")) return t.name.StartsWith(p.Substring(0, p.Length - 1));
        if (p.StartsWith("*")) return t.name.EndsWith(p.Substring(1));
        return t.name == p;
    }

    protected static void Inset(Transform root, string name, Vector2 pos, Vector2 size)
    {
        foreach (Transform t in Find(root, name, new HashSet<string>()))
        {
            var rt = (RectTransform)t;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}

// ---------------- 화면별 표 (다형성: 같은 Apply, 다른 표) ----------------

public sealed class SettingsMenuSkin : ScreenSkin
{
    public override string Name => "SettingsMenu";
    protected override IEnumerable<(string, SkinRole)> Rules() => new (string, SkinRole)[]
    {
        ("SettingsMenu", new BackdropRole()),
        ("Box", new PanelRole()),
        ("ResetConfirm", new BackdropRole()),
        ("ResetConfirm/Box", new PanelRole(sub: true, small: true)),
        ("Title", new TitleRole()),
        ("Label", new LabelRole()),
        ("Value", new LabelRole()),
        ("Message", new LabelRole()),
        ("InputPage/*Label", new LabelRole()),
        ("KeyHint", new LabelRole()),
        ("LevelBar", new MeterRole()),
        ("Tab_*", new ButtonRole()),
        ("BackButton", new ButtonRole()),
        ("ResetButton", new ButtonRole()),
        ("*RefreshButton", new ButtonRole(small: true)),
        ("YesButton", new ButtonRole(primary: true)),
        ("KeyButton", new FieldRole()),
        ("AimModeButton", new FieldRole()),
        ("*Dropdown", new FieldRole()),
        ("ScrollbarVertical", new ScrollbarRole()),
        ("type:Slider", new SliderRole()),
    };

    // 출력 장치 새로 고침 버튼(100)은 나무 버튼 양 끝 장식을 빼면 글자 자리가 없다 → 마이크 쪽과 같은 160
    public const float RefreshWidth = 160f;

    protected override void AfterPaint(Transform root, WoodSkinSO skin)
    {
        foreach (Transform t in Find(root, "OutputRefreshButton", new HashSet<string>()))
        {
            var rt = (RectTransform)t;
            if (rt.rect.width < RefreshWidth) rt.offsetMax = new Vector2(rt.offsetMin.x + RefreshWidth, rt.offsetMax.y); // 왼쪽 끝은 그대로(드롭다운과 안 겹치게)
        }
    }
}

// 대기실·맵의 ESC 메뉴(+ 대기실 방 설정 창). 안쪽 설정 창은 SettingsMenuSkin이 맡는다.
public sealed class EscMenuSkin : ScreenSkin
{
    public override string Name => "EscMenu";
    protected override IEnumerable<string> Excluded() { yield return "SettingsMenu"; }
    protected override IEnumerable<(string, SkinRole)> Rules() => new (string, SkinRole)[]
    {
        ("Panel", new BackdropRole()),
        ("Panel/Box", new PanelRole(small: true)),
        ("RoomSettingsPanel", new BackdropRole()),
        ("RoomSettingsPanel/Box", new PanelRole(small: true)),
        ("Title", new TitleRole()),
        ("Label", new LabelRole()),
        ("Feedback", new LabelRole()),
        ("Buttons/*", new ButtonRole()),
        ("ResumeButton", new ButtonRole(primary: true)),
        ("ApplyButton", new ButtonRole(primary: true)),
        ("Decrease", new ArrowRole(false)),
        ("Increase", new ArrowRole(true)),
        ("type:TMP_InputField", new FieldRole()),
    };
}

// 첫 로비 ESC 메뉴 + 종료 확인
public sealed class LobbyEscMenuSkin : ScreenSkin
{
    public override string Name => "LobbyEscMenu";
    protected override IEnumerable<(string, SkinRole)> Rules() => new (string, SkinRole)[]
    {
        ("Panel", new BackdropRole()),
        ("QuitConfirm", new BackdropRole()),
        ("Panel/Box", new PanelRole(small: true)),
        ("QuitConfirm/Box", new PanelRole(sub: true, small: true)),
        ("Title", new TitleRole()),
        ("Message", new LabelRole()),
        ("OptionsButton", new ButtonRole()),
        ("QuitButton", new ButtonRole()),
        ("BackButton", new ButtonRole()),
        ("ResumeButton", new ButtonRole(primary: true)),
        ("YesButton", new ButtonRole(primary: true)),
    };
}

// 확인 창: 뿌리를 화면 전체 어둡게로 바꾸고, 예전 상자는 안쪽 "Box"로 옮긴다(뒤 어둡게를 넣을 자리가 없었다).
public sealed class ConfirmDialogSkin : ScreenSkin
{
    public override string Name => "ConfirmDialog";
    protected override IEnumerable<(string, SkinRole)> Rules() => new (string, SkinRole)[]
    {
        ("ConfirmDialog", new BackdropRole()),
        ("ConfirmDialog/Box", new PanelRole(sub: true, small: true)),
        ("MessageText", new LabelRole()),
        ("NoButton", new ButtonRole()),
        ("YesButton", new ButtonRole(primary: true)),
    };

    protected override void BeforePaint(Transform root, WoodSkinSO skin)
    {
        var rt = (RectTransform)root;
        if (root.Find("Box") == null)
        {
            var box = new GameObject("Box", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var b = (RectTransform)box.transform;
            b.SetParent(root, false);
            b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.5f);
            b.pivot = new Vector2(0.5f, 0.5f);
            b.anchoredPosition = Vector2.zero;
            b.sizeDelta = rt.rect.size.x > 1f ? rt.rect.size : new Vector2(500f, 250f);
            b.SetAsFirstSibling();
            var kids = new List<Transform>();
            foreach (Transform c in root) if (c != box.transform) kids.Add(c);
            foreach (Transform c in kids) c.SetParent(b, false);
        }
        StretchFull(rt);
    }

    public static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}

// 대기실 오른쪽 창: 작은 나무 틀 + 안쪽 목록 칸, 테두리만큼 안쪽으로 당긴다.
public sealed class GameLobbyPanelSkin : ScreenSkin
{
    public override string Name => "GameLobbyPanel";
    protected override IEnumerable<(string, SkinRole)> Rules() => new (string, SkinRole)[]
    {
        ("GameLobbyPanel", new PanelRole(small: true)),
        ("PlayerListScrollView", new PanelRole(sub: true, small: true)),
        ("StatusText", new TitleRole()),
        ("Scrollbar Vertical", new ScrollbarRole()),
        ("StartGameButton", new ButtonRole(primary: true)),
    };

    protected override void AfterPaint(Transform root, WoodSkinSO skin)
    {
        Inset(root, "StatusText", new Vector2(0f, -58f), new Vector2(-100f, 50f));
        Inset(root, "PlayerListScrollView", new Vector2(0f, 8f), new Vector2(-90f, -196f));
        Inset(root, "StartGameButton", new Vector2(0f, 32f), new Vector2(-100f, 60f));
        foreach (Transform v in Find(root, "PlayerListScrollView/Viewport", new HashSet<string>()))
        {
            var rt = (RectTransform)v;
            // 스크롤이 크기를 잡던 때는 기준점이 (0,0)으로 저장돼 있다 → 칸 전체로 늘린다
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0f, 1f);
            // rt.offsetMin = new Vector2(14f, 14f);
            // rt.offsetMax = new Vector2(-30f, -14f);
            rt.offsetMin = new Vector2(22f, 24f);   // 안쪽 칸 테두리(약 25px) 안으로
            rt.offsetMax = new Vector2(-34f, -24f);
            // "자동 숨김 + 보기 칸 늘리기"면 스크롤이 실행 중 보기 칸 크기를 덮어써 위 여백이 사라진다 → 자동 숨김만
            var scroll = v.GetComponentInParent<UnityEngine.UI.ScrollRect>(true);
            if (scroll != null)
            {
                scroll.horizontalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;
                scroll.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;
                // 가로 스크롤은 쓰지 않는다(이름 줄은 칸 너비에 맞춘다)
                if (scroll.horizontalScrollbar != null) scroll.horizontalScrollbar.gameObject.SetActive(false);
                // 세로 막대: 안쪽 칸 오른쪽 테두리 안에 세운다
                if (scroll.verticalScrollbar != null)
                {
                    var bar = (RectTransform)scroll.verticalScrollbar.transform;
                    bar.anchorMin = new Vector2(1f, 0f);
                    bar.anchorMax = Vector2.one;
                    bar.pivot = Vector2.one;
                    bar.offsetMin = new Vector2(-32f, 24f);
                    bar.offsetMax = new Vector2(-14f, -24f);
                }
            }
        }
    }
}

public sealed class PlayerListItemSkin : ScreenSkin
{
    public override string Name => "PlayerListItem";
    protected override IEnumerable<(string, SkinRole)> Rules() => new (string, SkinRole)[]
    {
        ("PlayerListItem", new RowRole()),
        ("KickButton", new ButtonRole(small: true)),
    };
}

// 대기실 캐릭터 버튼: 나무 띠 + 나무 버튼(내 캐릭터는 실행 중 TabStyle이 보라로)
public sealed class SkinSelectSkin : ScreenSkin
{
    public override string Name => "SkinSelectPanel";
    protected override IEnumerable<(string, SkinRole)> Rules() => new (string, SkinRole)[]
    {
        ("SkinSelectPanel", new BarRole()),
        // ("SkinSelectPanel/*", new ButtonRole(small: true)),
        ("SkinSelectPanel/*", new ButtonRole(small: true, wrap: true)),
    };
}
