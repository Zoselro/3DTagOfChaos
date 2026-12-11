using System.Collections.Generic;
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using UnityEngine;
using TagOfChaos.Networking;

// Room/Player CustomProperties를 안전하게 읽는 조회 헬퍼. 전 도메인이 쓰므로 Core/에 둔다(research.md §7).
// 값의 타입이 예상과 다르거나(키 삭제 통지 null 포함) 없으면 예외 대신 false를 돌려준다 — 예전에는
// (int)raw 같은 직접 캐스트라 타입이 어긋나면 InvalidCastException이 났다(research.md §8.22).
public static class RoomState
{
    // public static bool IsInRoom() => Net.Session.InRoom && PhotonNetwork.CurrentRoom != null;
    public static bool IsInRoom() => Net.Session.InRoom; // §115 S7

    // §115 S2: Photon Player ↔ 감싸는 층 번호. 플레이어 목록(Players)이 아직 Photon Player라 그 사이를 잇는다(S4·S5에서 정리).
    public static PlayerId IdOf(NetPlayer player) => player != null ? player.Id : PlayerId.None; // §115 S7: NetPlayer가 번호를 들고 있다

    public static NetPlayer PlayerOf(PlayerId id) => Net.Session.InRoom ? NetPlayer.Of(id) : null; // §115 S7

    public static bool TryGetInt(string key, out int value)
    {
        value = default;
        if (!IsInRoom()) return false;
        // if (!PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(key, out object raw) || !(raw is int v)) return false;
        if (!Net.State.TryGetRoom(key, out object raw) || !(raw is int v)) return false; // §115 S2
        value = v;
        return true;
    }

    // §108 L3: 판 시작 값(시작 버튼 때 방장이 한 번에 쓰는 값)은 방장이면 자기가 방금 쓴 값을 먼저 본다 — 서버가 돌려주기 전(맵이 0.3초 만에 열린다)에
    // 방장 화면만 값이 비어 배치·스파이·캐릭터 배정을 다르게 읽었다. 나머지 키·방장이 아닌 화면은 예전처럼 방 캐시.
    private static readonly System.Collections.Generic.HashSet<string> RoundStartKeys = new System.Collections.Generic.HashSet<string>
    {
        NetKeys.PrepareEndTime, NetKeys.SpyActorNumbers, NetKeys.CharacterAssignments, NetKeys.MapLayout, NetKeys.GameMapScene,
    };

    public static bool IsRoundStartKey(string key) => RoundStartKeys.Contains(key);

    public static bool TryGetRaw(string key, out object raw)
    {
        raw = null;
        if (!IsInRoom()) return false;
        if (RoundStartKeys.Contains(key) && Net.Session.IsHost && AuthorityProps.TryGetExpectedRoom(key, out object mine)) { raw = mine; return raw != null; }
        // return PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(key, out raw) && raw != null;
        return Net.State.TryGetRoom(key, out raw) && raw != null; // §115 S2
    }

    public static bool TryGetDouble(string key, out double value)
    {
        value = default;
        if (!IsInRoom()) return false;
        if (!TryGetRaw(key, out object raw) || !(raw is double v)) return false;
        value = v;
        return true;
    }

    public static bool TryGetBytes(string key, out byte[] value)
    {
        value = null;
        if (!IsInRoom()) return false;
        // if (!PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(key, out object raw) || !(raw is byte[] v)) return false;
        if (!Net.State.TryGetRoom(key, out object raw) || !(raw is byte[] v)) return false; // §115 S2
        value = v;
        return true;
    }

    public static bool TryGetIntArray(string key, out int[] value)
    {
        value = null;
        if (!IsInRoom()) return false;
        if (!TryGetRaw(key, out object raw) || !(raw is int[] v)) return false;
        value = v;
        return true;
    }

    // 대기실에서 목소리를 녹음했는지(§26 H11).
    public static bool HasVoice(NetPlayer player) => TryGetPlayerBool(player, NetKeys.HasVoice, out bool v) && v;

    // Request1127 16부: 대기실 준비. 방장(호스트) 외 모두 준비 완료인지(방장은 준비하지 않는다).
    public static bool IsReady(NetPlayer player) => TryGetPlayerBool(player, NetKeys.Ready, out bool v) && v;
    public static bool IsReadySlot(int slot) => IsReady(NetPlayer.Find(slot));
    public static bool AllNonHostReady() => IsInRoom() && ReadyRules.AllReady(NetPlayer.Slots, HostActor(), IsReadySlot);
    public static void ReadyCount(out int ready, out int needed) => ReadyRules.Count(NetPlayer.Slots, HostActor(), IsReadySlot, out ready, out needed);

    public static bool TryGetPlayerBool(NetPlayer player, string key, out bool value)
    {
        value = default;
        // if (player == null || !player.CustomProperties.TryGetValue(key, out object raw) || !(raw is bool v)) return false;
        if (player == null || !Net.State.TryGetPlayer(IdOf(player), key, out object raw) || !(raw is bool v)) return false; // §115 S2
        value = v;
        return true;
    }

    public static bool TryGetPlayerInt(NetPlayer player, string key, out int value)
    {
        value = default;
        // if (player == null || !player.CustomProperties.TryGetValue(key, out object raw) || !(raw is int v)) return false;
        if (player == null || !Net.State.TryGetPlayer(IdOf(player), key, out object raw) || !(raw is int v)) return false; // §115 S2
        value = v;
        return true;
    }

    // 괴물이 한 명 이상 확정됐는지. 이탈로 빈 배열만 남은 경우도 "미확정"으로 본다(research.md §8.7).
    public static bool HasMonster() => TryGetIntArray(NetKeys.MonsterActorNumbers, out int[] monsters) && monsters.Length > 0;

    public static bool IsMonster(int actorNumber) =>
        TryGetIntArray(NetKeys.MonsterActorNumbers, out int[] monsters) && System.Array.IndexOf(monsters, actorNumber) >= 0;

    public static bool IsLocalMonster() => NetPlayer.Local != null && IsMonster(Net.Session.LocalSlot());

    public static bool IsBroken(NetPlayer player) => TryGetPlayerInt(player, NetKeys.HitCount, out int hitCount) && hitCount >= 2;

    public static bool IsSpy(int actorNumber) =>
        TryGetIntArray(NetKeys.SpyActorNumbers, out int[] spies) && System.Array.IndexOf(spies, actorNumber) >= 0;

    public static bool IsLocalSpy() => NetPlayer.Local != null && IsSpy(Net.Session.LocalSlot());


    // 방장이 정한 스파이 수(0~1)·마녀 타이머(초). 방 설정이 없으면(오프라인 개발 방 등) 기본값.
    public static int SpyCount() =>
        TryGetInt(NetKeys.RoomSpyCount, out int spies) ? Mathf.Max(0, spies) : GameSettings.Current.DefaultSpies;

    // 마녀 타이머는 10분으로 고정(§74 P8 — 방 만들기·방 설정에서 고르던 칸을 없앴다). 오프라인 개발 방만 OfflineModeBootstrap 값으로 덮어쓴다.
    public const int WitchTimerMinutes = 10;

    public static int TimeAttackSeconds() =>
        Net.Session.IsOffline && TryGetInt(NetKeys.TimeAttackDuration, out int seconds) && seconds > 0 ? seconds : WitchTimerMinutes * 60;

    // 대기실에서 무작위로 뽑힌 괴물 번호(Request1202Plan.md 11.8). 없으면 빈 배열.
    public static int[] RandomMonsters() =>
        TryGetIntArray(NetKeys.RandomMonsterActors, out int[] picked) ? picked : System.Array.Empty<int>();

    // 화면에 드러내도 되는 괴물 번호: monsters에서 randomPicked에 든 번호를 뺀 것(순서 유지). null은 빈 배열로 본다.
    public static int[] VisibleMonsters(int[] monsters, int[] randomPicked)
    {
        if (monsters == null || monsters.Length == 0) return System.Array.Empty<int>();
        if (randomPicked == null || randomPicked.Length == 0) return (int[])monsters.Clone();
        var visible = new System.Collections.Generic.List<int>(monsters.Length);
        foreach (int actor in monsters)
            if (System.Array.IndexOf(randomPicked, actor) < 0) visible.Add(actor);
        return visible.ToArray();
    }

    public static int MonsterCount() => TryGetIntArray(NetKeys.MonsterActorNumbers, out int[] monsters) ? monsters.Length : 0;

    // 방에 실제로 남아 있는 괴물 수 — 이미 나간 번호가 목록에 남아 있어도 세지 않는다(Request1009Plan.md §43).
    public static int PresentMonsterCount() =>
        TryGetIntArray(NetKeys.MonsterActorNumbers, out int[] monsters) ? SceneSyncRules.PresentCount(monsters, NetPlayer.Slots) : 0;

    // 이번 판에 필요한 괴물 수(GameSettings.MonsterCount, 인원에 맞게 제한)를 모두 뽑았는지.
    // 괴물 1명 규칙에서는 HasMonster()와 같고, 인원이 늘어 괴물 수를 늘리면 그 수만큼 채워져야 true가 된다.
    public static bool IsMonsterSelectionComplete()
    {
        if (!IsInRoom()) return false;
        int required = GameSettings.Current.MonsterCountFor(NetPlayer.Count);
        return PresentMonsterCount() >= required;
    }

    // 이 사람이 지금 들어와 있는 씬(RoomSceneFollower가 쓴다). 기록이 없으면 null.
    public static string LoadedScene(NetPlayer player) =>
        // player != null && player.CustomProperties.TryGetValue(NetKeys.LoadedScene, out object raw) ? raw as string : null;
        player != null && Net.State.TryGetPlayer(IdOf(player), NetKeys.LoadedScene, out object raw) ? raw as string : null; // §115 S2

    // 방 안 모든 사람이 그 씬에 들어와 있는지(시작 조건 — 막 재입장한 사람이 아직 대기실을 불러오는 중이면 false).
    public static bool AllPlayersInScene(string scene)
    {
        if (!IsInRoom()) return false;
        foreach (NetPlayer p in NetPlayer.All)
            if (LoadedScene(p) != scene) return false;
        return true;
    }

    // 정원이 모두 찼는지(시작 조건·괴물 선정 조건 공용, Bug-fix-plan.md §30.2). 오프라인 개발 방(MaxPlayers=0)은
    // 혼자 테스트할 수 있도록 찬 것으로 본다. 규칙이 바뀌면(예: 정원의 일부만 차도 시작) 이 함수만 고친다.
    public static bool IsRoomFull()
    {
        if (!IsInRoom()) return false;
        // Room room = PhotonNetwork.CurrentRoom; — §115 S7: 감싸는 층 방 정보
        int max = Net.Lobby.RoomMaxPlayers;
        if (Net.Session.IsOffline && max == 0) return true;
        return max > 0 && NetPlayer.Count >= max;
    }

    // 호스트 = 시작 버튼을 가진 사람(Bug-fix-plan.md §33 A안): 방에 남아 있는 사람 중 가장 먼저 들어온 사람.
    // 괴물 여부와 무관하다 — 방을 만든 사람이 괴물이 돼도 시작 버튼은 그대로 두고, 나가면 다음 입장자에게 간다.
    // 게임 진행 권한(Photon 방장)은 괴물이 아니어야 하므로 아래 DesiredMasterActor로 따로 정한다.
    public static int HostActor()
    {
        if (!IsInRoom()) return -1;
        int best = -1;
        foreach (int actor in NetPlayer.Slots) // PlayerList는 부를 때마다 정렬·배열을 새로 만든다(F-11)
            if (best < 0 || actor < best) best = actor;
        return best;
    }

    // 방 안 사람들(순서 없음). 매 프레임 도는 곳에서 PhotonNetwork.PlayerList 대신 쓴다 — 할당 없이 순회된다(F-11).
    // §115 S7: 감싸는 층 플레이어 목록(번호 순, 한 프레임에 한 번만 다시 만든다)
    public static IReadOnlyList<NetPlayer> Players => NetPlayer.All;

    // 네트워크 상태와 분리한 순수 계산(테스트용): 최소 ActorNumber, 없으면 -1.
    public static int HostActor(int[] actorNumbers) => DesiredMasterActor(actorNumbers, null);

    public static bool IsLocalHost() => NetPlayer.Local != null && HostActor() == Net.Session.LocalSlot();

    // 방장 정책(Bug-fix-plan.md §26.8): "괴물이 아닌 사람 중 입장 순서가 가장 빠른 사람". Photon ActorNumber는
    // 방 안에서 입장 순으로 1,2,3…이 부여되고 재사용되지 않으므로 최소 ActorNumber = 가장 먼저 들어온 사람이다
    // (방을 만든 사람 → 두 번째 입장자 → 세 번째 입장자 …). 후보가 없으면(괴물만 남음) -1.
    public static int DesiredMasterActor()
    {
        if (!IsInRoom()) return -1;
        TryGetIntArray(NetKeys.MonsterActorNumbers, out int[] monsters);
        int best = -1;
        foreach (int actor in NetPlayer.Slots)
        {
            if (monsters != null && System.Array.IndexOf(monsters, actor) >= 0) continue;
            if (best < 0 || actor < best) best = actor;
        }
        return best;
    }

    // 네트워크 상태와 분리한 순수 계산(테스트·정책 확장용): 괴물이 아닌 액터 중 최소 번호, 없으면 -1.
    public static int DesiredMasterActor(int[] actorNumbers, int[] monsterActorNumbers)
    {
        int best = -1;
        foreach (int actor in actorNumbers)
        {
            if (monsterActorNumbers != null && System.Array.IndexOf(monsterActorNumbers, actor) >= 0) continue;
            if (best < 0 || actor < best) best = actor;
        }
        return best;
    }
}
