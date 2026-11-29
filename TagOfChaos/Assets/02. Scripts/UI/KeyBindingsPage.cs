using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 설정 창 "조작키" 탭(§27 K2): 조작마다 한 줄(이름 + 키 칸). 키 칸을 누르면 다음에 누른 키·마우스 버튼으로 바뀌고 바로 적용된다(Esc = 취소).
// 같은 묶음(쿠키·괴물·관전)에서 겹치는 키는 빨간색으로 보인다(막지는 않는다). "기본값으로"는 확인창(예/아니오)을 거쳐 모든 키를 되돌린다.
// 줄은 프리팹의 줄 틀(rowTemplate)을 복제해 열 때 만든다. 조작 이름은 actionLabels(KeyAction 순서)에 프리팹에서 입력한다.
public class KeyBindingsPage : MonoBehaviour
{
    [SerializeField] private RectTransform content;
    [SerializeField] private GameObject rowTemplate;   // Label(TMP) + KeyButton(Button + TMP)
    [SerializeField] private Button resetButton;
    [Tooltip("기본값으로 되돌릴지 묻는 창(예/아니오). 없으면 바로 되돌린다.")]
    [SerializeField] private GameObject resetConfirm;
    [SerializeField] private Button resetYesButton;
    [SerializeField] private Button resetNoButton;
    [SerializeField] private string[] actionLabels = new string[0];
    [SerializeField] private string listeningText = "Press a key";
    [SerializeField] private Color normalKeyColor = Color.black;
    [SerializeField] private Color conflictKeyColor = new Color(0.9f, 0.1f, 0.1f);

    private struct Row { public KeyAction Action; public TMP_Text Key; public Image Background; public GameObject Go; }

    private readonly List<Row> rows = new List<Row>();
    private static KeyBindingsPage listening;
    private static int escapeFrame = -1;
    private KeyAction listeningAction;
    private int listenStartFrame;
    private static KeyCode[] allKeys;

    private static KeyBindingsPage confirming;

    // 키 입력을 기다리는 중이거나 초기화 확인창이 떠 있으면 ESC는 그것을 취소하는 데 쓰인다 — ESC 메뉴·설정 창이 닫히지 않게 확인한다.
    public static bool ConsumesEscape => listening != null || confirming != null || escapeFrame == Time.frameCount;

    // §109 KB3 [공통] [생존자] [술래] 탭 — 줄은 처음에 모두 만들고 고른 탭의 줄만 보인다(키 입력·겹침 표시는 그대로).
    private const string TabPref = "TOC_KeyTab";
    private static readonly Color TabOn = new Color(1f, 0.85f, 0.4f), TabOff = new Color(0.75f, 0.75f, 0.75f);
    private readonly List<(KeyCategory Category, Button Button, TMP_Text Label)> tabs = new List<(KeyCategory, Button, TMP_Text)>();
    private KeyCategory currentTab;
    public KeyCategory CurrentTab => currentTab;

    private void BuildTabs()
    {
        if (resetButton == null || tabs.Count > 0) return;
        var bar = new GameObject("Tabs", typeof(RectTransform)).GetComponent<RectTransform>();
        bar.SetParent(transform, false);
        bar.anchorMin = new Vector2(0f, 1f); bar.anchorMax = new Vector2(1f, 1f); bar.pivot = new Vector2(0.5f, 1f);
        bar.anchoredPosition = Vector2.zero; bar.sizeDelta = new Vector2(0f, 56f);
        var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12f; layout.childForceExpandWidth = true; layout.childForceExpandHeight = true; layout.childControlWidth = true; layout.childControlHeight = true;
        // 목록은 탭 아래부터
        RectTransform scroll = content != null ? content.GetComponentInParent<ScrollRect>(true)?.GetComponent<RectTransform>() : null;
        if (scroll != null) scroll.offsetMax = new Vector2(scroll.offsetMax.x, scroll.offsetMax.y - 64f);
        foreach (KeyCategory c in new[] { KeyCategory.Common, KeyCategory.Survivor, KeyCategory.Monster })
        {
            GameObject go = Instantiate(resetButton.gameObject, bar, false);
            go.name = "Tab_" + c;
            var button = go.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            KeyCategory captured = c;
            button.onClick.AddListener(() => ShowTab(captured));
            TMP_Text label = go.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = KeyLayout.TabName(c);
            tabs.Add((c, button, label));
        }
    }

    public void ShowTab(KeyCategory tab)
    {
        currentTab = tab;
        var shown = new HashSet<KeyAction>(KeyLayout.Of(tab));
        foreach (Row row in rows) if (row.Go != null) row.Go.SetActive(shown.Contains(row.Action));
        RefreshTabs();
        try { PlayerPrefs.SetInt(TabPref, (int)tab); } catch (System.Exception) { }
    }

    // 고른 탭은 밝게, 겹친 키가 있는 탭은 이름 뒤 빨간 점.
    private void RefreshTabs()
    {
        foreach (var t in tabs)
        {
            // if (t.Button.targetGraphic != null) t.Button.targetGraphic.color = t.Category == currentTab ? TabOn : TabOff;
            TabStyle.For(WoodSkinSO.Current, TabOn, TabOff).Apply(t.Button.targetGraphic, t.Category == currentTab); // Request1127 13부
            if (t.Label == null) continue;
            bool conflict = false;
            foreach (KeyAction a in KeyLayout.Of(t.Category)) if (KeyBindings.HasConflict(a)) { conflict = true; break; }
            t.Label.text = KeyLayout.TabName(t.Category) + (conflict ? " <color=#e01a1a>●</color>" : "");
        }
    }

    private void Awake()
    {
        if (rowTemplate != null) rowTemplate.SetActive(false);
        BuildTabs(); // §109 KB3 (초기화 버튼을 복제하므로 버튼에 기능을 붙이기 전에)
        if (resetButton != null) resetButton.onClick.AddListener(AskReset);
        if (resetYesButton != null) resetYesButton.onClick.AddListener(ConfirmReset);
        if (resetNoButton != null) resetNoButton.onClick.AddListener(CancelReset);
        if (resetConfirm != null) resetConfirm.SetActive(false);
        BuildRows();
        int saved = 0;
        try { saved = PlayerPrefs.GetInt(TabPref, 0); } catch (System.Exception) { }
        ShowTab(System.Enum.IsDefined(typeof(KeyCategory), saved) ? (KeyCategory)saved : KeyCategory.Common);
    }

    private void OnEnable()
    {
        KeyBindings.Changed += RefreshKeys;
        RefreshKeys();
    }

    private void OnDisable()
    {
        KeyBindings.Changed -= RefreshKeys;
        StopListening();
        CancelReset();
    }

    public void AskReset()
    {
        StopListening();
        if (resetConfirm == null) { KeyBindings.ResetAll(); return; }
        resetConfirm.SetActive(true);
        confirming = this;
    }

    public void ConfirmReset()
    {
        KeyBindings.ResetAll();
        CancelReset();
    }

    public void CancelReset()
    {
        if (resetConfirm != null && resetConfirm.activeSelf) resetConfirm.SetActive(false);
        if (confirming == this) confirming = null;
    }

    private void BuildRows()
    {
        if (rowTemplate == null || content == null || rows.Count > 0) return;
        foreach (KeyAction action in KeyBindings.All)
        {
            GameObject go = Instantiate(rowTemplate, content);
            go.name = "Row_" + action;
            go.SetActive(true);
            TMP_Text label = go.transform.Find("Label").GetComponent<TMP_Text>();
            int i = (int)action;
            label.text = KeyLayout.LabelOverride(action) ?? (i < actionLabels.Length && !string.IsNullOrEmpty(actionLabels[i]) ? actionLabels[i] : action.ToString()); // §109 KB
            Button keyButton = go.transform.Find("KeyButton").GetComponent<Button>();
            KeyAction captured = action;
            keyButton.onClick.AddListener(() => StartListening(captured));
            rows.Add(new Row { Action = action, Key = keyButton.GetComponentInChildren<TMP_Text>(true), Background = keyButton.targetGraphic as Image, Go = go });
        }
    }

    private void RefreshKeys()
    {
        foreach (Row row in rows)
        {
            bool waiting = listening == this && listeningAction == row.Action;
            row.Key.text = waiting ? listeningText : KeyBindings.DisplayName(KeyBindings.Get(row.Action));
            row.Key.color = !waiting && KeyBindings.HasConflict(row.Action) ? conflictKeyColor : normalKeyColor;
        }
        RefreshTabs();
    }

    private void StartListening(KeyAction action)
    {
        listening = this;
        listeningAction = action;
        listenStartFrame = Time.frameCount; // 칸을 누른 그 클릭은 새 키로 받지 않는다
        RefreshKeys();
    }

    private void StopListening()
    {
        if (listening != this) return;
        listening = null;
        RefreshKeys();
    }

    private void Update()
    {
        if (confirming == this && Input.GetKeyDown(KeyCode.Escape))
        {
            escapeFrame = Time.frameCount;
            CancelReset();
            return;
        }
        if (listening != this || Time.frameCount == listenStartFrame) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            escapeFrame = Time.frameCount;
            StopListening();
            return;
        }
        KeyCode pressed = PressedKey();
        if (pressed == KeyCode.None) return;
        listening = null;
        KeyBindings.Set(listeningAction, pressed); // Changed → RefreshKeys
        RefreshKeys();
        UiSoundCues.Toast(false);
    }

    // 이번 프레임에 눌린 키(키보드·마우스 0~6). 조이스틱 버튼은 받지 않는다.
    private static KeyCode PressedKey()
    {
        if (!Input.anyKeyDown) return KeyCode.None;
        if (allKeys == null)
        {
            var list = new List<KeyCode>();
            foreach (KeyCode k in System.Enum.GetValues(typeof(KeyCode)))
                if (k < KeyCode.JoystickButton0 && KeyBindings.CanBind(k)) list.Add(k);
            allKeys = list.ToArray();
        }
        foreach (KeyCode k in allKeys) if (Input.GetKeyDown(k)) return k;
        return KeyCode.None;
    }

    // 자동 검증용: 칸을 누르고 그 키를 누른 것처럼.
    public void EditorBind(KeyAction action, KeyCode key)
    {
        StartListening(action);
        listening = null;
        KeyBindings.Set(action, key);
        RefreshKeys();
    }

    public string EditorKeyText(KeyAction action)
    {
        foreach (Row row in rows) if (row.Action == action) return row.Key.text + "|" + (row.Key.color == conflictKeyColor ? "red" : "normal");
        return null;
    }
}

