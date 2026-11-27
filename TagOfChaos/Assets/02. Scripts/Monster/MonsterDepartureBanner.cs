// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
using TMPro;
using UnityEngine;
using System.Collections.Generic;
using TagOfChaos.Networking;

// GameScene에 1개, 전원 대상 — 괴물 전원 이탈 시 5초 경고 배너(GameRule.md §7.1).
//
// bannerRoot가 이 컴포넌트 자신의 GameObject이므로 SetActive(false)로 숨기면 Photon 콜백 등록이
// 풀려 MonsterDepartedAt을 받지 못했다(Bug-fix-plan.md §23.7) — CanvasGroup으로만 숨긴다.
public class MonsterDepartureBanner : NetBehaviour /* §115 S7: 예전 MonoBehaviourPunCallbacks */
{
    [SerializeField] private GameObject bannerRoot;
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private string departureMessage = "The seeker left. Returning to the lobby in {0} seconds."; // {0}=GameSettings 복귀 지연(초). 인스펙터에서 입력(코드에 한글 금지)

    private CanvasGroup bannerGroup;
    private DepartureCountdown? countdown; // Request1127 6부 G10: 남은 초를 매초 바꾼다
    private int shown = -1;

    private void Awake()
    {
        bannerGroup = CanvasGroupVisibility.Ensure(bannerRoot);
        CanvasGroupVisibility.Set(bannerGroup, false);
    }

    // §115 S2: 예전 Photon 속성 콜백 자리 — 감싸는 층 공유 상태(Net.State)의 바뀜 알림을 받는다
    public override void OnEnable()
    {
        base.OnEnable();
        Net.State.RoomChanged += OnRoomStateChanged; // §115 S2
    }

    // §115 S2: 예전 Photon 속성 콜백 자리 — 감싸는 층 공유 상태(Net.State)의 바뀜 알림을 받는다
    public override void OnDisable()
    {
        base.OnDisable();
        Net.State.RoomChanged -= OnRoomStateChanged; // §115 S2
    }

    // public override void OnRoomPropertiesUpdate(Hashtable changedProps)
    private void OnRoomStateChanged(IReadOnlyDictionary<string, object> changedProps)
    {
        if (!changedProps.ContainsKey(NetKeys.MonsterDepartedAt)) return;
        if (changedProps[NetKeys.MonsterDepartedAt] == null) return; // 복귀 직전 키 삭제(null) 통지는 무시

        // if (bannerText != null) bannerText.text = string.Format(departureMessage, Mathf.CeilToInt(GameSettings.Current.MonsterDepartureReturnDelay));
        double at = RoomState.TryGetDouble(NetKeys.MonsterDepartedAt, out double written) ? written : Net.Clock.Time;
        countdown = new DepartureCountdown(at, GameSettings.Current.MonsterDepartureReturnDelay);
        shown = -1;
        Refresh();
        CanvasGroupVisibility.Set(bannerGroup, true);
    }

    private void Update()
    {
        if (countdown.HasValue) Refresh();
    }

    // 숫자가 바뀔 때만 글을 쓴다(초당 한 번)
    private void Refresh()
    {
        if (bannerText == null || !countdown.HasValue) return;
        int s = countdown.Value.SecondsLeft(Net.Clock.Time);
        if (s == shown) return;
        shown = s;
        bannerText.text = string.Format(departureMessage, s);
    }
}
