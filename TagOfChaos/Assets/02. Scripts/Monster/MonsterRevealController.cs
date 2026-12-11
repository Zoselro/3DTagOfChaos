using System.Linq;
// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using UnityEngine;
using System.Collections.Generic;
using TagOfChaos.Networking;

// GameLobbyScene 배치 — 괴물이 확정되면 대기실 알림판(HudNoticeBoard)의 쌓이는 줄에 한 번 알린다(GameRule.md §2.2, Request1202Plan.md 11.8).
// 무작위로 뽑힌 술래(NetKeys.RandomMonsterActors)는 이름에서 빼고, 본인에게도 알리지 않는다.
// 실제 3D 프리팹 교체(보글보글→짜잔 파티클 연출 포함)는 파티클/모델 에셋이 아직 없어 텍스트 알림으로
// 단순화했다 — §10.6의 가마솥 파티클 확보 후 별도로 보강 필요.
//
// 예전에는 OnRoomPropertiesUpdate(= 값이 바뀔 때)에만 표시해, 괴물이 정해진 뒤 입장한 사람은 누가 괴물인지
// 알 수 없었다. 그래서 가마솥에 들어간 사람을 괴물로 착각했다
// (Bug-fix-plan.md §24.3 ⑰-B). 입장 시점에도 표시하고, 괴물 본인에게는 별도 문구를 보여준다.
public class MonsterRevealController : NetBehaviour /* §115 S7: 예전 MonoBehaviourPunCallbacks */
{
    // 11.8: 알림 줄에 머무는 시간(초). 줄은 스스로 사라진다.
    public const float NoticeHoldSeconds = 5f;

    // 표시 문구는 인스펙터에서 입력한다(코드에 한글을 넣지 않는 프로젝트 규칙). {0} = 괴물 닉네임.
    [SerializeField] private string revealFormat = "{0} is the monster!";
    [SerializeField] private string localMonsterText = "You are the monster!";
    [SerializeField] private string unknownMonsterText = "The monster has been chosen!";

    // 마지막으로 띄운(또는 띄우려는) 술래 목록·문구 — 같은 것을 반복해서 띄우지 않는다.
    private string lastKey;
    // 알림판이 아직 없을 때(LobbyRecorderBootstrap이 Start에서 만든다) 띄울 문구 — Update에서 다시 시도한다.
    private string pendingText;

    private void Start()
    {
        Refresh(false); // 이미 괴물이 정해진 방에 늦게 들어온 경우
    }

    public override void OnJoinedRoom()
    {
        Refresh(false);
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
        if (changedProps.ContainsKey(NetKeys.MonsterActorNumbers) || changedProps.ContainsKey(NetKeys.RandomMonsterActors)) Refresh(false);
    }

    // 가마솥에 들어갔는데 이미 괴물이 정해져 있을 때 Cauldron이 호출한다 — 누가 괴물인지 다시 보여준다.
    public void ShowAgain()
    {
        Refresh(true);
    }

    private void Update()
    {
        if (pendingText != null) TryPost();
    }

    private void Refresh(bool force)
    {
        // 판 초기화(RoundStateResetter)나 괴물 이탈로 목록이 비면 띄우지 않는다(알림 줄은 스스로 사라진다).
        if (!RoomState.TryGetIntArray(NetKeys.MonsterActorNumbers, out int[] monsters) || monsters.Length == 0)
        {
            lastKey = null;
            pendingText = null;
            return;
        }

        int[] visible = RoomState.VisibleMonsters(monsters, RoomState.RandomMonsters());
        bool localIsVisibleMonster = NetPlayer.Local != null && System.Array.IndexOf(visible, Net.Session.LocalSlot()) >= 0;
        string text = Choose(localIsVisibleMonster, BuildNames(visible), revealFormat, localMonsterText, unknownMonsterText);
        string key = string.Join(",", monsters) + "|" + text;
        if (!force && key == lastKey) return;
        lastKey = key;
        pendingText = text;
        TryPost();
    }

    private void TryPost()
    {
        HudNoticeBoard board = HudNoticeBoard.Current;
        if (board == null) return; // 다음 프레임에 다시
        board.Post(NoticeLaneKind.Toast, new HudNotice(pendingText, alert: true, hold: NoticeHoldSeconds));
        pendingText = null;
    }

    // 11.8 문구 고르기(순수 — EditMode로 시험): 내가 드러난(가마솥) 술래면 본인 문구, 드러난 술래 이름이 있으면 이름 문구, 없으면 이름 없는 문구.
    // 무작위 술래 본인은 localIsVisibleMonster가 false라 다른 사람과 같은 문구를 본다.
    public static string Choose(bool localIsVisibleMonster, string visibleNames, string revealFormat, string localMonsterText, string unknownMonsterText)
    {
        if (localIsVisibleMonster) return localMonsterText;
        return !string.IsNullOrEmpty(visibleNames) ? string.Format(revealFormat, visibleNames) : unknownMonsterText;
    }

    // 괴물이 여럿이면(GameSettings.MonsterCount) 닉네임을 모두 나열한다.
    private static string BuildNames(int[] monsters)
    {
        return string.Join(", ", monsters
            .Select(a => NetPlayer.Find(a))
            .Where(p => p != null)
            .Select(p => string.IsNullOrEmpty(p.NickName) ? "#" + p.ActorNumber : p.NickName));
    }
}
