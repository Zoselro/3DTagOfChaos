using System.Collections.Generic;
using Photon.Pun;

// Request1009Plan.md §105 M1 — 방에 "실제로 있는" 술래를 매번 센다(결과를 저장하지 않는다 — 저장 값은 최대 1초 늦어 그 사이 술래 없는 판이 시작될 수 있다).
// 방장이 로딩 중이라 술래가 나가는 순간(OnPlayerLeftRoom)을 놓쳐도, 맵 도착·방장 교체·1초 점검에서 같은 판단으로 잡는다.
// 방 읽기(IMonsterRoomView)와 규칙(MonsterPresence)을 나눠 규칙은 가짜 방으로 EditMode 시험한다.
public interface IMonsterRoomView
{
    int[] MonsterList { get; }              // 방장 기준 술래 목록(나간 번호가 남아 있을 수 있다)
    ICollection<int> PresentActors { get; } // 지금 방에 있는 사람
    bool WitchTimeStarted { get; }          // 첫 탈출로 마녀 타이머가 켜졌는가(§21 — 켜진 뒤엔 술래 없이 계속)
    bool ResultDecided { get; }             // 결과가 났는가(결과 화면이 처리)
}

public enum MonsterPresenceOutcome : byte
{
    Present,          // 방에 술래가 있다 — 아무것도 하지 않는다
    ReturnToLobby,    // 술래 0명, 마녀 타임 전 — 모두 GameLobbyScene으로(경고 후)
    ContinueWithout,  // 술래 0명, 마녀 타임 뒤 또는 결과 뒤 — 판 계속(목록만 비운다)
}

public static class MonsterPresence
{
    // 목록 중 지금 방에 있는 사람 수(중복 번호는 한 번).
    public static int PresentCount(IMonsterRoomView room) => SceneSyncRules.PresentCount(room.MonsterList, room.PresentActors);

    public static MonsterPresenceOutcome Evaluate(IMonsterRoomView room)
    {
        if (PresentCount(room) > 0) return MonsterPresenceOutcome.Present;
        return MonsterRoster.ReturnWhenMonstersGone(room.WitchTimeStarted, room.ResultDecided)
            ? MonsterPresenceOutcome.ReturnToLobby
            : MonsterPresenceOutcome.ContinueWithout;
    }
}

// 실제 방(Photon) — 방장이 마지막으로 보낸 목록(MonsterRoster.Current)과 방 인원.
public sealed class PhotonMonsterRoomView : IMonsterRoomView
{
    public static readonly PhotonMonsterRoomView Instance = new PhotonMonsterRoomView();
    private static readonly int[] None = new int[0];
    private PhotonMonsterRoomView() { }

    public int[] MonsterList => MonsterRoster.Current();
    public ICollection<int> PresentActors => PhotonNetwork.CurrentRoom != null ? (ICollection<int>)PhotonNetwork.CurrentRoom.Players.Keys : None;
    public bool WitchTimeStarted => RoomState.TryGetDouble(NetKeys.TimeAttackEndTime, out _);
    public bool ResultDecided => RoomState.TryGetInt(NetKeys.GameResult, out _);
}
