// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TagOfChaos.Networking;
using System.Collections.Generic;

// GameLobbyScene 상시 노출 UI에 부착. 대기실에서 언제든 다시 눌러 바꿀 수 있다(GameRule.md §1.5).
// 버튼은 캐릭터 목록(SkinCatalogSO — 마카롱 할아버지·쿠키신사·에이드공주·마들렌잉어, Request1009Plan.md §25.5 B) 수만큼 템플릿에서 만든다.
// Request1202Plan.md #7: 대기실에서는 남이 고른 캐릭터도 고를 수 있다 — 다른 사람이 고른 버튼은 모서리에 겹침 표시(TakenMarker)만 켠다.
// 고를 때 고른 시각(SkinPickedAt, Net.Clock)도 본인 값으로 함께 쓰고, 판이 시작될 때 방장이 먼저 고른 사람에게 그 캐릭터를 주며
// 밀리거나 고르지 않은 사람은 남은 캐릭터 중 무작위로 받는다(CharacterAssignment — 결과는 방 값 CharacterAssignments).
public class PlayerSkinSelector : NetBehaviour /* §115 S7: 예전 MonoBehaviourPunCallbacks */
{
    [SerializeField] private SkinCatalogSO catalog;
    [SerializeField] private Button buttonTemplate; // 복제 원본(보통 첫 버튼), 버튼들은 이 오브젝트의 직계 자식

    private System.Collections.Generic.List<Button> buttons;
    private System.Collections.Generic.List<GameObject> takenMarkers;

    private const string TakenMarkerName = "TakenMarker";
    private const float TakenMarkerSize = 14f;
    private static readonly Color TakenMarkerColor = new Color(1f, 0.55f, 0.1f, 1f);

    private void Awake()
    {
        if (catalog == null || buttonTemplate == null)
        {
            Debug.LogWarning($"[PlayerSkinSelector] Catalog or button template is not assigned on {name}.");
            return;
        }

        buttons = UiListBuilder.Sync(transform, buttonTemplate, catalog.Count);
        takenMarkers = new System.Collections.Generic.List<GameObject>(buttons.Count);
        for (int i = 0; i < buttons.Count; i++)
        {
            int index = i; // 람다 캡처용 복사
            Button button = buttons[i];
            button.name = $"SkinButton{i}";
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectSkin(index));
            button.navigation = new Navigation { mode = Navigation.Mode.None }; // 방향키(WASD)로 선택이 옮겨 가지 않게(§69 A5)

            var label = button.GetComponentInChildren<TMP_Text>(true);
            // if (label != null) label.text = catalog.GetLabel(i);
            if (label != null) label.text = WordKeep.Apply(catalog.GetLabel(i)); // 긴 이름은 띄어쓰기에서만 두 줄로(13부)
            takenMarkers.Add(EnsureTakenMarker(button.transform));
        }
    }

    public override void OnEnable()
    {
        base.OnEnable();
        Net.State.PlayerChanged += OnPlayerStateChanged; // §115 S2
        RefreshTaken();
    }

    // §115 S2: 예전 Photon 속성 콜백 자리 — 감싸는 층 공유 상태(Net.State)의 바뀜 알림을 받는다
    public override void OnDisable()
    {
        base.OnDisable();
        Net.State.PlayerChanged -= OnPlayerStateChanged; // §115 S2
    }

    // public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    private void OnPlayerStateChanged(PlayerId targetPlayerId, IReadOnlyDictionary<string, object> changedProps)
    {
        NetPlayer targetPlayer = RoomState.PlayerOf(targetPlayerId); // §115 S2: 감싸는 층 번호 → Photon Player(PhotonView 비교용, S4에서 정리)
        if (changedProps.ContainsKey(NetKeys.SkinIndex) || changedProps.ContainsKey(NetKeys.SkinPickedAt)) RefreshTaken();
    }

    public override void OnPlayerEnteredRoom(NetPlayer newPlayer) => RefreshTaken();
    public override void OnPlayerLeftRoom(NetPlayer otherPlayer) => RefreshTaken();
    public override void OnJoinedRoom() => RefreshTaken();

    // 다른 사람이 고른 캐릭터는 겹침 표시만 켠다(누를 수는 있다 — Request1202Plan.md #7).
    // Request1127 13부: 내가 고른 캐릭터는 보라 버튼으로 보인다(나무 스킨 TabStyle). 이미 동기화되는 SkinIndex만 읽는다 — Photon·Steam 같음.
    private void RefreshTaken()
    {
        if (buttons == null) return;
        // for (int i = 0; i < buttons.Count; i++) buttons[i].interactable = !IsTakenByOther(i);
        int mine = MySelection();
        TabStyle style = TabStyle.For(WoodSkinSO.Current, Color.white, Color.white);
        for (int i = 0; i < buttons.Count; i++)
        {
            buttons[i].interactable = true;
            if (takenMarkers != null && i < takenMarkers.Count && takenMarkers[i] != null) takenMarkers[i].SetActive(IsTakenByOther(i));
            style.Apply(buttons[i].targetGraphic, i == mine);
        }
    }

    // 내가 고른 캐릭터 번호(방 밖이거나 아직 안 골랐으면 -1)
    public static int MySelection() =>
        RoomState.IsInRoom() && NetPlayer.Local != null && RoomState.TryGetPlayerInt(NetPlayer.Local, NetKeys.SkinIndex, out int s) ? s : -1;

    public int SelectedForTest { get { for (int i = 0; buttons != null && i < buttons.Count; i++) if (buttons[i].targetGraphic is Image img && img.sprite != null && WoodSkinSO.Current != null && img.sprite == WoodSkinSO.Current.primaryButton) return i; return -1; } }

    // 버튼 오른쪽 위 모서리의 작은 주황 점(글자 없음). 프리팹에 이미 있으면 그것을 쓴다. 클릭을 가로막지 않는다.
    private static GameObject EnsureTakenMarker(Transform button)
    {
        Transform found = button.Find(TakenMarkerName);
        if (found != null) return found.gameObject;
        var marker = new GameObject(TakenMarkerName, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)marker.transform;
        rect.SetParent(button, false);
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-4f, -4f);
        rect.sizeDelta = new Vector2(TakenMarkerSize, TakenMarkerSize);
        var image = marker.GetComponent<Image>();
        image.color = TakenMarkerColor;
        image.raycastTarget = false;
        marker.SetActive(false);
        return marker;
    }

    // 다른 사람이 이 캐릭터를 골라 두었는지(겹침 표시용 — 고르는 것을 막지 않는다).
    public static bool IsTakenByOther(int index)
    {
        if (!RoomState.IsInRoom() || NetPlayer.Local == null) return false;
        foreach (NetPlayer p in RoomState.Players)
        {
            if (p.ActorNumber == Net.Session.LocalSlot()) continue;
            if (RoomState.TryGetPlayerInt(p, NetKeys.SkinIndex, out int s) && s == index) return true;
        }
        return false;
    }

    private void SelectSkin(int index)
    {
        // 누른 버튼이 UI 선택으로 남으면 스페이스(= UI 확인)가 다시 누른다 — 고르자마자 선택을 푼다(§69 A5)
        if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        // 같은 것을 다시 눌러도 고른 시각(먼저 고른 순서)은 그대로 둔다
        if (index == MySelection() && Net.State.TryGetPlayer(Net.Session.Local, NetKeys.SkinPickedAt, out object at) && at is double) return;
        Net.State.SetPlayer(Net.Session.Local, new NetProps { { NetKeys.SkinIndex, index }, { NetKeys.SkinPickedAt, Net.Clock.Time } });
    }
}
