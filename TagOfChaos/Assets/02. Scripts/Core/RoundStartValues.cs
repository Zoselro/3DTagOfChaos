using System.Collections.Generic;
// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
using UnityEngine;
using UnityEngine.SceneManagement;
using TagOfChaos.Networking;

// Request1009Plan.md §108 L1~L3 — 판 시작 값(시작 버튼 때 방장이 한 번에 쓰는 방 속성)을 맵에서 읽는 규칙.
// 방장은 값을 쓴 직후 맵을 열어, 서버가 돌려주기 전(메시지 큐도 로딩 중 멈춤)에 맵이 값을 찾으면 비어 있었다 → 하늘 빵집 배치를 방장만 따로 뽑았다
// (멀티 시험: 방장 layout 8/0, 참가자 3창 21/0). 이제 방장은 자기가 방금 쓴 값(AuthorityProps)을 먼저 보고, 값이 없으면 모든 맵이 로딩 화면에서 기다린다
// (사용자 결정 §108.4 — 시간 제한 없음, 오프라인·에디터 시험 방만 예외). 방장이 튕기면 이어받은 방장이 빈 값(배치)을 채우고 모두 그 값을 따른다.
// - 추상화: IRoundStartRequirement(이 값이 있는가 / 방장이면 채울 수 있는가)
// - 상속·다형성: RoomKeyRequirement(채울 수 없음) ← MapLayoutRequirement(새로 뽑아 채움)
// - 캡슐화: 읽는 순서(방장 본인 값 → 방 캐시)는 RoundStartValues 안에만
public interface IRoundStartRequirement
{
    string Key { get; }
    bool IsPresent();
    bool TryFillAsMaster();
}

public class RoomKeyRequirement : IRoundStartRequirement
{
    public RoomKeyRequirement(string key) { Key = key; }
    public string Key { get; }
    public bool IsPresent() => RoundStartValues.TryGet(Key, out _);
    public virtual bool TryFillAsMaster() => false;   // 스파이·캐릭터 배정·준비 끝 시각은 새로 지어낼 수 없다 — 올 때까지 기다린다
}

public sealed class MapLayoutRequirement : RoomKeyRequirement
{
    public MapLayoutRequirement() : base(NetKeys.MapLayout) { }

    // 이전 방장이 배치를 쓰기 전에 튕겼다: 새 방장이 뽑아 쓰고, 기다리던 모두가 이 값을 따른다.
    public override bool TryFillAsMaster()
    {
        if (!Net.Session.IsHost || IsPresent()) return false;
        AuthorityProps.SetRoom(new NetProps { { NetKeys.MapLayout, MapLayout.Roll(new System.Random()) } });
        Debug.LogWarning("[RoundStart] Map layout was missing — the master rolled a new one for everyone.");
        return true;
    }
}

public static class RoundStartValues
{
    public static readonly IRoundStartRequirement[] Common =
    {
        new RoomKeyRequirement(NetKeys.PrepareEndTime),
        new RoomKeyRequirement(NetKeys.SpyActorNumbers),
        new RoomKeyRequirement(NetKeys.CharacterAssignments),
    };
    public static readonly MapLayoutRequirement Layout = new MapLayoutRequirement();

    // 오프라인 개발 방·방 밖(에디터 시험)은 기다리지 않는다.
    public static bool Exempt => !DebugForceWait && (Net.Session.IsOffline || !RoomState.IsInRoom());

    // 재현 도구(§108 L4, 에디터 전용): 오프라인 방에서도 온라인처럼 기다리게 한다(SessionState "RoundStart.ForceWait").
#if UNITY_EDITOR
    public static bool DebugForceWait => UnityEditor.SessionState.GetBool("RoundStart.ForceWait", false);
#else
    public const bool DebugForceWait = false;
#endif

    // 방장은 자기가 방금 쓴 값을 먼저(서버 응답 전에도), 그 밖에는 방 캐시. null은 없는 것(대기실 복귀 때 지운 값).
    public static bool TryGet(string key, out object value) => RoomState.TryGetRaw(key, out value);   // 판 시작 키는 RoomState가 같은 순서로 읽는다

    public static bool TryGetIntArray(string key, out int[] array)
    {
        array = TryGet(key, out object v) ? v as int[] : null;
        return array != null;
    }

    public static IEnumerable<IRoundStartRequirement> For(bool mapHasLayout)
    {
        foreach (IRoundStartRequirement r in Common) yield return r;
        if (mapHasLayout) yield return Layout;
    }

    // 모두 있는가(없는 것 이름은 missing — 로그·시험).
    public static bool AllPresent(IEnumerable<IRoundStartRequirement> requirements, out string missing)
    {
        var lacking = new List<string>();
        foreach (IRoundStartRequirement r in requirements) if (!r.IsPresent()) lacking.Add(r.Key);
        missing = string.Join(",", lacking);
        return lacking.Count == 0;
    }
}

// 맵에서 판 시작 값을 기다리는 중인가(로딩 화면·맵 도착 알림이 본다).
public static class RoundStartGate
{
    public static bool InRoomMap()
    {
        if (!RoomState.IsInRoom()) return false;
        string active = SceneManager.GetActiveScene().name;
        return active != SceneNames.Lobby && active != SceneNames.GameLobby && active == RoomSceneFollower.RoomScene();
    }

    public static bool Waiting(out string missing)
    {
        missing = null;
        if (RoundStartValues.Exempt || !InRoomMap()) return false;
        return !RoundStartValues.AllPresent(RoundStartValues.For(MapLayoutRandomizer.InScene), out missing);
    }

    public static bool Waiting() => Waiting(out _);
}
