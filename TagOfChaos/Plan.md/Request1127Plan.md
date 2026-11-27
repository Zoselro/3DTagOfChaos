# Request1127Plan — Steam 두 PC 참가 실패 · 유령 방(1/4) 수정 계획

- 작성: 2026-11-27 (§115 S7 여러 PC 시험에서 나온 문제)
- 상태: **승인됨(2026-11-27) — K0~K6·K8 진행, K7 제외(다시 들어오는 것은 막지 않는다 — §19.7 Q6 유지)**. 기준값 10초 / 30초 / 90초 그대로.
- 범위: 감싸는 층 Steam 쪽(`Net/Steam`), 감싸는 층 공통(`Net/Core`), 로비 화면(`LobbyController`) 한 줄. Photon 동작은 바꾸지 않는다.
- 출시 설정(App ID 480, 기본 방식, 빌드 정의)은 건드리지 않는다 — 출시 준비 과정일 뿐이다.

---

## 0. 한 줄 요약

참가자(PC1)는 **Steam이 로비 정보를 다 주기 전에** "방에 들어왔다"고 판단했다. 그래서 자기 혼자 있는 방(인원 1, 방장 = 나)으로 보고 혼자 대기실 씬을 열었다.
그 사이 방장(PC2)이 보낸 메시지는 **세션 수락 단계에서 거절되거나 씬이 없어서 버려졌다**.
유령 방(1/4)은 두 가지 때문이다. **Play를 끝내거나 프로그램을 끌 때 로비를 나가지 않는다.** 그리고 **나간 뒤 요청하지 않은 로비에 다시 들어가도 막지 않는다.**
방 목록은 여기에 걸러 내는 조건(버전·살아 있음·내 계정 방)이 없어서 그런 방을 그대로 보여 준다.

---

## 1. 증상 (사용자 보고 + 로그 2개)

| 순서 | PC2 = 방장 (RTX 3070 Ti, `Player.log`) | PC1 = 참가자 (GTX 1050, `PC1_Log.log`) |
|---|---|---|
| 1 | `[Net] Backend 'steam' selected (argument).` | `[Net] Backend 'steam' selected (argument).` |
| 2 | 방 만들기 → `scene opened GameLobbyScene` | 목록에서 참가 클릭 |
| 3 | `Spawned cookie: ViewID=1001 … LocalActorNr=1, IsMasterClient=True, RoomPlayerCount=1` | `[NetRpc] No target for object 1 (op 1) — dropped.` ← **아직 LobbyScene** |
| 4 | (참가자 보임 — 목록 2명) | `[RoomSync] Master switched to 2 \| me 2 master 2 host 1 …active LobbyScene` ← **자기가 방장이라 봄** |
| 5 |  | `scene opened GameLobbyScene` → `Spawned cookie: ViewID=2001 … LocalActorNr=2, IsMasterClient=True, RoomPlayerCount=1` ← **혼자** |
| 6 |  | `[MasterClientPolicy] Master 2 -> 1` → `Handing master to 1` → `Master switched to 1` |
| 7 | `[LobbyKick] Host (actor 1) kicked actor 2.` (사용자가 강퇴 버튼) | (강퇴 알림을 받았다는 줄 없음) `[RoomExit] Leaving room.` |
| 8 | `[RoomExit] Leaving room.` → `Left room. Loading lobby scene.` |  |
| 9 | **LobbyScene에서** `[RoomSync] Master switched to 1 \| me 1 master 1 … active LobbyScene` ← **나갔는데 다시 로비 안** |  |
| 10 | `[NetRpc] No target for object 1 (op 1) — dropped.` |  |

화면: 방 목록에 `asdasd 1 / 4` — 아무도 없는데 1명.

---

## 2. 로그 ↔ 실제 코드 대조 (근본 원인)

### R1. 참가자가 "덜 받은 로비 사본"으로 입장을 확정한다 (핵심)

`Net/Steam/SteamBackend.cs` `OnLobbyEnter`:

```csharp
// 현재 코드
private void OnLobbyEnter(LobbyEnter_t result)
{
    if (result.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess) { … return; }
    ClearRoom();
    lobby = new CSteamID(result.m_ulSteamIDLobby);
    lastHost = Host;          // GetLobbyOwner(lobby) — 이 순간의 로컬 사본
    ReadSlots();
    AssignSlots();            // if (!IsHost) return;  ← IsHost도 같은 사본으로 판단
    …
    RaiseJoined();            // 곧바로 "방에 들어왔다" — 게임은 여기서 인원·방장을 읽는다
}
```

- `Host`는 `SteamMatchmaking.GetLobbyOwner(lobby)`, `Players`는 `GetNumLobbyMembers / GetLobbyMemberByIndex`이다. 둘 다 **이 PC에 있는 로비 사본**을 읽는다.
- 로그 4~5: 참가자 쪽에서 인원 = 1, 방장 = 나(slot 2)였다. 그런데 **방장 PC2 로그에는 방장이 바뀌었다는 줄이 한 번도 없다.** Steam 서버 기준 주인은 내내 PC2였다는 뜻이다.
  → 참가자의 사본이 아직 다 오지 않은 상태(멤버 = 나만, 주인 = 나로 보임)에서 입장을 확정한 것으로 본다(**추정**). K0 진단 로그로 확인한다.
- 그 사본으로 내린 결정이 줄줄이 틀렸다.
  - `AssignSlots`: 참가자가 방장인 줄 알고 자기에게 2번을 매겼다(`me 2`). 로비 데이터 쓰기는 주인이 아니라 실패하지만, 로컬 표에는 남았다.
  - `LobbyController.OnLobbyJoined`: `Players.Count == 1`이라 **참가자가 혼자 대기실 씬을 열었다.**
  - `PlayerSpawner`: `IsMasterClient=True, RoomPlayerCount=1`로 쿠키를 만들었다. 보내는 대상 `Players`가 나뿐이라 **방장에게는 아무것도 가지 않았다.**
  - 6에서 사본이 따라온 뒤에야 방장 = 1로 돌아왔다(`Master switched to 1`). 그 전에 `MasterClientPolicy`가 넘기기(`SetLobbyOwner`)까지 시도했다.

### R2. Steam에는 "방의 씬을 따라가기"가 없다

`LobbyController.cs:413-415`:

```csharp
// if (PhotonNetwork.CurrentRoom.PlayerCount == 1)
if (Net.Session.Players.Count == 1)
    PunSceneLoad.Load(SceneNames.GameLobby); // 방을 새로 만든 최초 1인만 로드, 나머지는 자동 동기화
```

- "나머지는 자동 동기화"는 PUN `AutomaticallySyncScene`에만 맞는 말이다.
- `PunSceneLoad.Load` → `Net.Scenes.LoadLocal`이라서, Steam 방장은 **방의 씬(`curScn`)을 기록하지 않는다.** 기록은 `LoadForRoom`만 한다. 그래서 참가자가 따라갈 값이 없다.
  - `RoomSceneFollower.FollowRoomScene`은 `RoomScene()`이 비어 있으면 아무것도 하지 않는다.
- 결국 Steam 참가자는 인원이 1로 잘못 보일 때만 씬을 연다(R1). 인원이 제대로 2로 보였다면 **LobbyScene에 그대로 남았을 것이다.** 두 경우 모두 틀린 동작이다.

### R3. 들어오는 동안 방장의 메시지를 버린다

1. `OnSessionRequest`: 처음 오는 연결 요청을 `InRoom && IsMember(remote)`일 때만 받는다. `IsMember`는 R1의 덜 받은 멤버 목록(나만)을 본다. 그래서 **방장의 첫 연결 요청이 거절될 수 있다.**
   방장은 참가자가 들어온 순간(`OnLobbyChatUpdate`) 상태 스냅숏·생성 다시 보내기·시계를 보낸다. 이것들이 이 거절에 걸린다.
2. `PollRaw`: 이것도 `InRoom && IsMember(sender)`가 아니면 버린다.
3. 대기실 씬이 열리기 전에 메시지 보류(`Holding`)를 걸지 않는다. 그래서 로그 3처럼 GameManager(개체 1) 메시지를 **LobbyScene에서 받아 버렸다**(`No target for object 1`).
   개체 생성(`NetSpawner`)은 씬이 맞을 때까지 미뤄 두지만, RPC는 미뤄 두지 않는다.

### R4. 유령 방 ① — 로비를 나가지 않고 끝난다

`Net/Core/Net.cs`에는 Play를 **시작할 때**만 이전 백엔드를 닫는 코드(`ResetOnPlay => Replace(null)`)가 있다.
`NetRunner.OnDestroy`는 자기 참조만 지운다.

- 에디터에서 **Play를 끝내도** `SteamBackend.OnDispose`(`LeaveLobby` + `SteamAPI.Shutdown`)가 불리지 않는다.
  에디터 프로세스는 살아 있으므로 Steam은 그 계정을 **로비 멤버로 계속 둔다** → 목록에 `1 / 4`.
  같은 PC의 빌드가 같은 계정이면 Steam 메시지가 어느 프로세스로 갈지도 정해져 있지 않다.
- 빌드에서도 `Application.quitting` 때 로비를 나가지 않는다. 프로그램이 끝나면 Steam이 곧 정리하지만, 그 사이 목록에 남는다.

### R5. 유령 방 ② — 나간 뒤 요청하지 않은 로비 입장을 막지 않는다

로그 8~10(PC2): `LeaveRoom`은 `LeaveLobby`, `lobby = Nil`, `ClearRoom`, `RaiseLeft`를 한다. 그런데 LobbyScene에서 `Master switched to 1 | me 1 master 1`이 찍혔다.

- 이 줄은 `CheckHost`(`InRoom`일 때만)가 냈다. 그리고 자리표가 다시 채워져 있었다(`me 1`).
  → **나간 뒤 `OnLobbyEnter`가 다시 성공으로 불려 로비 안에 있었다.**
- 그 순간 주인 사본이 비어 있다가 채워지면서 방장 바뀜이 한 번 더 났다. R1과 같은 현상이다.
- `OnLobbyEnter`는 **내가 요청한 입장인지 확인하지 않는다.** 늦게 온 콜백이든 다른 이유든 받아들이고, 씬은 LobbyScene인 채로 로비 멤버가 된다. 화면에는 아무도 없는데 목록에 1명이 남는다.

### R6. 방 목록이 거르지 않는다

`RequestList` / `OnLobbyList`:

- 거르는 조건은 `net == steam` 하나뿐이다. App 480(Spacewar)은 전 세계 개발자가 같이 쓰는 앱이다.
- 로그 `Game version v029 — only players with the same build version can see…`는 **Photon(`PhotonNetwork.GameVersion`)에만 맞다.**
  `RoomSpec.ProtocolKey = "proto"`는 만들어 두었지만 Steam 방 만들기에서 아무도 쓰지 않는다.
- 살아 있는지(방장이 주기적으로 갱신하는 값) 확인하지 않는다. 내 계정이 주인인 방(R4의 에디터 유령)도 그대로 보인다.
- `RoomListing.IsOpen`은 늘 `true`다(로비 데이터 `"open"`을 무시한다).

### R7. 자리표(`net.slots`)는 늘기만 한다

- `ReadSlots`는 받은 글에서 **더하기만 한다.** 방장이 지운 줄이 손님에게서는 지워지지 않는다.
- `AssignSlots`의 다음 번호는 `idOf.Keys` 최댓값 + 1이다. 방장이 바뀐 직후 새 방장의 표가 비어 있으면, 이미 쓴 번호를 다시 줄 수 있다.
- 지금은 R1이 먼저 터져서 드러나지 않았을 뿐, 같은 종류의 "사본 믿기" 문제다.

### R8. 강퇴는 사용자 조작이었다 — 받는 쪽이 무시했다

- `GameLobbyController.ConfirmKick → Kick → KickAsMaster → LobbyKick.Handle` 경로다. 확인창을 거치는 **버튼 조작**이고, 자동 강퇴 경로는 없다.
- 참가자 쪽 `LobbyKick.IsForMe`는 `sender == Net.Session.HostSlot()`을 검사한다. 참가자는 방장을 자기(2)로 알고 있었기 때문에 **강퇴 알림을 무시했다**(로그 7에 "Kicked by the host"가 없음).
  R1을 고치면 함께 풀린다.
- `CloseIfStillHere → Net.Session.ForceDisconnect`는 Steam에서 하는 일이 없다. 강퇴된 사람이 응답하지 않을 때 막을 방법이 없다 → K7(선택).

---

## 3. 설계 — 객체지향 4특성

Steam 타입(`CSteamID`·콜백)은 지금처럼 **`Net.Steam` 어셈블리 밖으로 나가지 않는다.**
판단 규칙은 Steam을 모르는 **순수 클래스**로 `Net/Core/Lobby/`에 둔다. 그래서 Steam 없이 EditMode 시험으로 검증한다.
`SteamBackend`는 "Steam 호출 + 콜백 전달"만 하는 얇은 껍데기가 된다.

```
                    ┌──────────────────────── Net/Core/Lobby (Steam 모름, 시험 가능) ───────────────────────┐
 SteamBackend ──▶   │ LobbyMembership (상태 기계: None→Creating/Joining→Confirming→InRoom)                  │
 (콜백 전달)        │   ├─ ILobbyApi           ◀── SteamworksLobbyApi (Net.Steam, 실제) / FakeLobbyApi (시험) │
                    │   ├─ SlotTable           (자리표: 읽기=통째로 바꾸기, 쓰기=나간 사람 지우기, 번호 재사용 없음) │
                    │   ├─ HostTracker         (멤버인 주인만 믿기)                                         │
                    │   ├─ JoinGate            (입장 확정 조건 + 제한 시간)                                  │
                    │   └─ LobbyHeartbeat      (방장: 30초마다 "hb")                                        │
                    │ LobbyDirectory ─ LobbyListFilter(추상) ◀─ Empty / SelfOwned / Protocol / StaleHeartbeat │
                    │ LobbyTrace (진단 한 줄, ID 끝 4자리만)                                                 │
                    └──────────────────────────────────────────────────────────────────────────────────────┘
 ISceneSync.EnterRoom(defaultScene)  ◀─ PhotonSceneSync(방장만 로드 — 예전과 같음) / ReplicatedSceneSync(방장=기록+로드, 손님=방의 씬을 보류 걸고 따라감)
 Net.Shutdown()  ◀─ Application.quitting / 에디터 Play 끝(ExitingPlayMode)
```

| 특성 | 이 설계에서 |
|---|---|
| **캡슐화** | `LobbyMembership`만 로비 번호·단계·기대하던 입장을 가진다. 바깥에서는 `Phase`·`AcceptsFrom`·이벤트만 보인다. `SlotTable`은 사전 2개와 다음 번호를 숨기고 `Reconcile/Load/SlotOf/IdOf`만 내놓는다. `slotOf/idOf/lastSlotsText/lastHost` 같은 흩어진 필드는 `SteamBackend`에서 없어진다. |
| **추상화** | `ILobbyApi`: "서버 없는 로비"에 필요한 동작만(주인·멤버·데이터 읽기/쓰기·들어가기·나가기·데이터 다시 요청)을 `ulong`으로 표현한다. `LobbyView`: 한 순간의 로비 사본(값 형식). `ISceneSync.EnterRoom`: "방에 들어왔으니 방의 씬으로" — 방식마다 어떻게 하는지는 감춘다. |
| **상속** | `LobbyListFilter`(추상, `Accept`) → `EmptyLobbyFilter`·`SelfOwnedLobbyFilter`·`ProtocolLobbyFilter`·`StaleHeartbeatFilter`. 거르는 이유(`Reason`)는 기본 구현을 물려받고, 필요한 것만 덮어쓴다. |
| **다형성** | `LobbyDirectory`는 필터를 `LobbyListFilter` 목록으로만 돌린다. 새 조건은 클래스 하나를 더하면 된다(열림-닫힘). `LobbyMembership`은 `ILobbyApi`가 Steam인지 가짜인지 모른다. `LobbyController`는 `Net.Scenes.EnterRoom` 하나만 부르고, Photon/Steam/Local이 각자 동작한다. |

---

## 4. 단계와 코드 스니펫

> 규칙: 바꾸는 예전 메서드·필드는 **지우지 않고 주석으로 남긴다.** 코드에 한글은 주석만 쓴다. `.cs`는 CRLF, BOM 없음.
> 업로드·컴파일·씬 변경 전에 `isPlaying`을 확인하고, Play 중이면 끝날 때까지 기다린다.

### K0. 진단 로그 (먼저 넣어서 R1·R5 추정을 다음 2PC 시험에서 확인)

`Net/Core/Lobby/LobbyTrace.cs` (새 파일):

```csharp
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // 로비 진단 한 줄(§Request1127 K0). Steam ID는 개인 식별값이므로 끝 4자리만 남긴다 — 로그를 그대로 공유해도 되게.
    public static class LobbyTrace
    {
        public static bool Enabled = Debug.isDebugBuild || Application.isEditor;

        public static string Short(ulong id) => id == 0 ? "-" : "…" + (id % 10000).ToString("D4");

        public static void Note(string what, in LobbyView view)
        {
            if (!Enabled) return;
            var sb = new StringBuilder(160);
            sb.Append("[SteamLobby] ").Append(what)
              .Append(" | lobby ").Append(Short(view.Lobby))
              .Append(" owner ").Append(Short(view.Owner))
              .Append(" me ").Append(Short(view.Local))
              .Append(" members [");
            for (int i = 0; i < view.Members.Count; i++) sb.Append(i > 0 ? "," : "").Append(Short(view.Members[i]));
            sb.Append("] slots '").Append(view.SlotsText ?? "").Append('\'');
            Debug.Log(sb.ToString());
        }

        public static void Note(string message)
        {
            if (Enabled) Debug.Log("[SteamLobby] " + message);
        }
    }
}
```

로그를 남기는 곳: 입장 시도(기대한 로비 번호), `OnLobbyEnter`(요청한 것인지), 멤버 바뀜, 데이터 바뀜, 입장 확정/실패, 방장 바뀜, 나가기, 종료.

### K1. 순수 규칙 클래스 (Net/Core/Lobby)

**`LobbyView`** — 한 순간의 사본(값 형식, 매 프레임 새 배열을 만들지 않도록 목록은 재사용 버퍼를 빌려 쓴다):

```csharp
namespace TagOfChaos.Networking
{
    public readonly struct LobbyView
    {
        public readonly ulong Lobby;
        public readonly ulong Local;
        public readonly ulong Owner;                 // 0 = 아직 모름
        public readonly IReadOnlyList<ulong> Members;
        public readonly string SlotsText;

        public LobbyView(ulong lobby, ulong local, ulong owner, IReadOnlyList<ulong> members, string slotsText)
        {
            Lobby = lobby; Local = local; Owner = owner; Members = members; SlotsText = slotsText;
        }

        public bool Has(ulong id)
        {
            for (int i = 0; i < Members.Count; i++) if (Members[i] == id) return true;
            return false;
        }
    }
}
```

**`SlotTable`** — R7. 손님은 받은 글을 **통째로 다시 읽는다**(지운 줄도 반영). 방장은 지금 멤버에 맞추고 나간 사람을 지운다. 다음 번호는 글 안에 `#=n`으로 같이 적어서, 방장이 바뀌어도 이미 쓴 번호를 다시 주지 않는다.

```csharp
namespace TagOfChaos.Networking
{
    // 정수 자리 번호표(§115 S3 net.slots, Request1127 R7). 글 형식: "#=4;76561…=1;76561…=3;"
    public sealed class SlotTable
    {
        private const string NextKey = "#";
        private readonly Dictionary<ulong, int> slotOf = new Dictionary<ulong, int>();
        private readonly Dictionary<int, ulong> idOf = new Dictionary<int, ulong>();
        private readonly List<ulong> departed = new List<ulong>();
        private int next = 1;

        public string Text { get; private set; }
        public int Count => slotOf.Count;
        public int SlotOf(ulong id) => slotOf.TryGetValue(id, out int s) ? s : 0;
        public ulong IdOf(int slot) => idOf.TryGetValue(slot, out ulong id) ? id : 0UL;

        // 손님: 방장이 쓴 글로 통째로 바꾼다. 같은 글이면 아무것도 하지 않는다.
        public bool Load(string text)
        {
            if (string.IsNullOrEmpty(text) || text == Text) return false;
            slotOf.Clear(); idOf.Clear(); next = 1;
            foreach (string pair in text.Split(';'))
            {
                int eq = pair.IndexOf('=');
                if (eq <= 0 || !int.TryParse(pair.Substring(eq + 1), out int value) || value <= 0) continue;
                string key = pair.Substring(0, eq);
                if (key == NextKey) { next = Math.Max(next, value); continue; }
                if (!ulong.TryParse(key, out ulong id)) continue;
                slotOf[id] = value; idOf[value] = id;
                next = Math.Max(next, value + 1);
            }
            Text = text;
            return true;
        }

        // 방장: 지금 멤버에 맞춘다(새 사람 = 다음 번호, 나간 사람 = 지움). 바뀌었으면 true(→ 로비 데이터에 쓴다).
        public bool Reconcile(in LobbyView view)
        {
            bool changed = false;
            departed.Clear();
            foreach (ulong id in slotOf.Keys) if (!view.Has(id)) departed.Add(id);
            for (int i = 0; i < departed.Count; i++) { idOf.Remove(slotOf[departed[i]]); slotOf.Remove(departed[i]); changed = true; }
            for (int i = 0; i < view.Members.Count; i++)
            {
                ulong id = view.Members[i];
                if (slotOf.ContainsKey(id)) continue;
                slotOf[id] = next; idOf[next] = id; next++;
                changed = true;
            }
            if (changed) Text = Format();
            return changed;
        }

        public void Clear() { slotOf.Clear(); idOf.Clear(); next = 1; Text = null; }

        private string Format()
        {
            var sb = new StringBuilder(24 * (slotOf.Count + 1));
            sb.Append(NextKey).Append('=').Append(next).Append(';');
            foreach (KeyValuePair<ulong, int> kv in slotOf) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
            return sb.ToString();
        }
    }
}
```

> 나간 사람의 번호를 지우는 시점: `RaisePlayerLeft(who)`를 먼저 부른다(받는 쪽이 아직 `ToSlot(who)`를 쓸 수 있게). 그다음 `Reconcile`을 부른다. Photon에서도 나간 사람은 `NetPlayer.Find`에서 사라지므로 동작이 같다.

**`HostTracker`** — R1. 주인이 **멤버 목록에 있을 때만** 믿는다. 모르는 값(0)이나 목록 밖의 주인은 무시하고 이전 값을 유지한다.

```csharp
namespace TagOfChaos.Networking
{
    public sealed class HostTracker
    {
        public ulong Confirmed { get; private set; }

        // 확정된 방장이 바뀌었으면 true와 이전 값을 준다.
        public bool Update(in LobbyView view, out ulong previous)
        {
            previous = Confirmed;
            ulong owner = view.Owner;
            if (owner == 0 || !view.Has(owner) || owner == Confirmed) return false;
            Confirmed = owner;
            return true;
        }

        public void Reset() => Confirmed = 0;
    }
}
```

**`JoinGate`** — R1·R3. 참가자의 입장 확정 조건은 아래와 같다.
**① 주인을 알고, ② 주인이 내가 아니고, ③ 주인과 내가 모두 멤버이고, ④ 방장이 쓴 자리표에 내 번호가 있다.**
④가 가장 확실한 증거다. 방장이 나를 보고 자리표를 써서, 그 글이 내 사본까지 왔다는 뜻이기 때문이다. 제한 시간 안에 조건이 맞지 않으면 실패로 끝내고 로비를 나간다.

```csharp
namespace TagOfChaos.Networking
{
    public enum JoinVerdict { Waiting, Ready, Failed }

    public sealed class JoinGate
    {
        public const double TimeoutSeconds = 10.0;
        private double deadline;

        public bool Active { get; private set; }
        public string LastMissing { get; private set; } // 진단: 무엇을 기다리는지

        public void Begin(double now) { Active = true; deadline = now + TimeoutSeconds; LastMissing = null; }
        public void Cancel() => Active = false;

        public JoinVerdict Evaluate(in LobbyView view, int localSlot, double now)
        {
            if (!Active) return JoinVerdict.Ready;
            LastMissing =
                view.Owner == 0 ? "owner unknown" :
                view.Owner == view.Local ? "owner is me (stale copy)" :
                !view.Has(view.Owner) ? "owner not in members" :
                !view.Has(view.Local) ? "me not in members" :
                localSlot <= 0 ? "no slot from host yet" : null;
            if (LastMissing == null) { Active = false; return JoinVerdict.Ready; }
            if (now >= deadline) { Active = false; return JoinVerdict.Failed; }
            return JoinVerdict.Waiting;
        }
    }
}
```

**`LobbyHeartbeat`** — R6. 방장만 30초마다 `"hb"`(유닉스 초)를 쓴다. 목록은 90초가 넘은 방을 거른다. 프로그램이 강제로 꺼진 방도 1분 반 안에 사라진다.

```csharp
namespace TagOfChaos.Networking
{
    public sealed class LobbyHeartbeat
    {
        public const string Key = "hb";
        public const int IntervalSeconds = 30;
        public const int StaleSeconds = 90;
        private long nextAt;

        public static long UnixNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public void Tick(bool isHost, ILobbyApi api, ulong lobby)
        {
            if (!isHost) return;
            long now = UnixNow;
            if (now < nextAt) return;
            nextAt = now + IntervalSeconds;
            api.SetData(lobby, Key, now.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public void Reset() => nextAt = 0;
    }
}
```

### K2. 로비 멤버십 상태 기계 + Steam 껍데기

**`ILobbyApi`** (Net/Core/Lobby, `ulong`만 씀 — Steam을 모름):

```csharp
namespace TagOfChaos.Networking
{
    // 서버 없는 로비의 최소 동작(의존성 역전). 실제 = SteamworksLobbyApi(Net.Steam), 시험 = FakeLobbyApi.
    public interface ILobbyApi
    {
        ulong Local { get; }
        ulong OwnerOf(ulong lobby);                       // 0 = 모름
        void ReadMembers(ulong lobby, List<ulong> into);  // 재사용 버퍼에 채운다(할당 없음)
        string GetData(ulong lobby, string key);
        bool SetData(ulong lobby, string key, string value);
        void RequestData(ulong lobby);                    // 사본을 서버에서 다시 받아 달라
        void Leave(ulong lobby);
    }
}
```

**`LobbyMembership`** (Net/Core/Lobby) — 로비 번호·단계·기대하던 입장을 혼자 가진다(캡슐화). R1·R3·R5·R7을 한곳에서 처리한다.

```csharp
namespace TagOfChaos.Networking
{
    public enum LobbyPhase { None, Creating, Joining, Confirming, InRoom }

    public sealed class LobbyMembership
    {
        private readonly ILobbyApi api;
        private readonly List<ulong> members = new List<ulong>();
        private readonly SlotTable slots = new SlotTable();
        private readonly HostTracker host = new HostTracker();
        private readonly JoinGate gate = new JoinGate();
        private readonly LobbyHeartbeat heartbeat = new LobbyHeartbeat();
        private ulong lobby;
        private ulong expected;            // Joining: 들어가려는 로비 번호

        public event Action Ready;                    // 입장 확정(→ RaiseJoined)
        public event Action<string> Failed;           // 확정 실패(→ RaiseJoinFailed)
        public event Action<ulong, ulong> HostChanged;
        public event Action SlotsChanged;

        public LobbyMembership(ILobbyApi api) => this.api = api ?? throw new ArgumentNullException(nameof(api));

        public LobbyPhase Phase { get; private set; }
        public ulong Lobby => lobby;
        public ulong Host => host.Confirmed;
        public bool IsHost => Phase == LobbyPhase.InRoom && host.Confirmed == api.Local;
        public IReadOnlyList<ulong> Members => members;
        public SlotTable Slots => slots;

        // 들어가는 중(Confirming)에도 그 로비 멤버가 보낸 것은 받는다 — 보류(Holding)에 쌓였다가 씬이 열리면 풀린다.
        public bool AcceptsFrom(ulong sender) =>
            (Phase == LobbyPhase.InRoom || Phase == LobbyPhase.Confirming) && Contains(sender);

        public void ExpectCreate() { expected = 0; Phase = LobbyPhase.Creating; }
        public void ExpectJoin(ulong id) { expected = id; Phase = LobbyPhase.Joining; LobbyTrace.Note("Join requested " + LobbyTrace.Short(id)); }

        // 로비 만들기 결과가 왔을 때: 그 사이 취소했으면 바로 나간다(R5).
        public bool AcceptCreated(ulong id)
        {
            if (Phase == LobbyPhase.Creating) return true;
            LobbyTrace.Note("Created lobby arrived after cancel — leaving " + LobbyTrace.Short(id));
            api.Leave(id);
            return false;
        }

        // LobbyEnter_t 성공. 요청하지 않은 입장이면 곧바로 나간다(R5 — 나간 뒤 다시 멤버가 되던 유령).
        public void OnEntered(ulong id, double now)
        {
            bool created = Phase == LobbyPhase.Creating;
            bool joined = Phase == LobbyPhase.Joining && id == expected;
            if (!created && !joined)
            {
                LobbyTrace.Note($"Unexpected lobby entry {LobbyTrace.Short(id)} in phase {Phase} — leaving");
                api.Leave(id);
                return;
            }
            lobby = id;
            expected = 0;
            Reset();
            if (created)
            {
                Phase = LobbyPhase.InRoom;   // 만든 사람 = 주인. 사본을 기다릴 필요 없음
                Refresh(now);
                Ready?.Invoke();
                return;
            }
            Phase = LobbyPhase.Confirming;
            api.RequestData(lobby);          // 사본을 서버에서 다시 받는다(R1)
            gate.Begin(now);
            Refresh(now);
        }

        // 콜백(멤버·데이터 바뀜)과 Tick(0.25초마다)에서 부른다.
        public void Refresh(double now)
        {
            if (Phase != LobbyPhase.InRoom && Phase != LobbyPhase.Confirming) return;
            api.ReadMembers(lobby, members);
            var view = new LobbyView(lobby, api.Local, api.OwnerOf(lobby), members, api.GetData(lobby, SteamKeys.Slots));

            if (Phase == LobbyPhase.Confirming)
            {
                slots.Load(view.SlotsText);
                switch (gate.Evaluate(view, slots.SlotOf(api.Local), now))
                {
                    case JoinVerdict.Waiting: return;
                    case JoinVerdict.Failed:
                        LobbyTrace.Note("Join not confirmed: " + gate.LastMissing, view);
                        string reason = gate.LastMissing;
                        Leave();
                        Failed?.Invoke(reason);
                        return;
                }
                host.Update(view, out _);
                Phase = LobbyPhase.InRoom;
                LobbyTrace.Note("Join confirmed", view);
                Ready?.Invoke();
                return;
            }

            if (host.Update(view, out ulong previous))
            {
                LobbyTrace.Note("Host changed", view);
                HostChanged?.Invoke(previous, host.Confirmed);
            }
            if (IsHost) { if (slots.Reconcile(view)) { api.SetData(lobby, SteamKeys.Slots, slots.Text); SlotsChanged?.Invoke(); } }
            else if (slots.Load(view.SlotsText)) SlotsChanged?.Invoke();
            heartbeat.Tick(IsHost, api, lobby);
        }

        public void Leave()
        {
            if (lobby != 0) api.Leave(lobby);
            LobbyTrace.Note("Left " + LobbyTrace.Short(lobby));
            lobby = 0; expected = 0;
            Phase = LobbyPhase.None;
            gate.Cancel();
            Reset();
        }

        private void Reset() { members.Clear(); slots.Clear(); host.Reset(); heartbeat.Reset(); }

        private bool Contains(ulong id)
        {
            for (int i = 0; i < members.Count; i++) if (members[i] == id) return true;
            return false;
        }
    }
}
```

**`SteamBackend` 껍데기로** — 예전 메서드는 주석으로 남긴다.

```csharp
// SteamBackend.cs (발췌)
private readonly LobbyMembership membership;          // new LobbyMembership(new SteamworksLobbyApi())
private readonly Stopwatch watch = Stopwatch.StartNew();
private double Now => watch.Elapsed.TotalSeconds;

// public override bool InRoom => lobby.IsValid();
public override bool InRoom => membership.Phase == LobbyPhase.InRoom;      // 확정 전에는 방 밖(게임이 덜 받은 사본을 보지 않게)
// public override PlayerId Host => InRoom ? new PlayerId(SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID) : PlayerId.None;
public override PlayerId Host => InRoom ? new PlayerId(membership.Host) : PlayerId.None;   // 멤버인 주인만(HostTracker)
public override int ToSlot(PlayerId p) => p.IsValid ? membership.Slots.SlotOf(p.Raw) : 0;
public override PlayerId FromSlot(int slot) { ulong id = membership.Slots.IdOf(slot); return id != 0 ? new PlayerId(id) : PlayerId.None; }

public override void JoinRoom(string roomKey)
{
    if (!ulong.TryParse(roomKey, out ulong id)) { RaiseJoinFailed(LobbyFailure.JoinFailed, "Bad lobby id: " + roomKey); return; }
    membership.ExpectJoin(id);
    SteamMatchmaking.JoinLobby(new CSteamID(id));
}

private void OnLobbyEnter(LobbyEnter_t result)
{
    if (result.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
    {
        membership.Leave();
        RaiseJoinFailed(LobbyFailure.JoinFailed, "JoinLobby failed: " + result.m_EChatRoomEnterResponse);
        return;
    }
    Holding = true;                         // 확정·씬 열림 전에 온 메시지를 보류(R3)
    membership.OnEntered(result.m_ulSteamIDLobby, Now);
}

private void OnMembershipReady()
{
    playersDirty = true;
    if (pendingInitialState != null && IsHost) State.SetRoom(pendingInitialState);
    pendingInitialState = null;
    RaiseJoined();                          // 보류는 그대로 — 씬 동기화(EnterRoom)가 씬이 열리면 푼다
}

private void OnMembershipFailed(string reason)
{
    Holding = false;
    ClearHeld();                            // 새로 추가(NetBackendBase): 들어가다 만 방의 메시지는 버린다
    RaiseJoinFailed(LobbyFailure.JoinFailed, "Host did not confirm the join: " + reason);
}

private void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t request)
{
    SteamNetworkingIdentity identity = request.m_identityRemote;
    // if (InRoom && IsMember(remote.m_SteamID)) …
    if (membership.AcceptsFrom(identity.GetSteamID().m_SteamID)) SteamNetworkingMessages.AcceptSessionWithUser(ref identity); // R3
}

// PollRaw:  if (InRoom && IsMember(sender)) Receive(...)  →  if (membership.AcceptsFrom(sender)) Receive(...)
// OnLobbyChatUpdate / OnLobbyDataUpdate:  lobby 번호가 membership.Lobby일 때만 → Raise* 후 membership.Refresh(Now)
// Tick: RunCallbacks → 0.25초마다 membership.Refresh(Now) (예전 매 프레임 CheckHost 대신)
// LeaveRoom: membership.Leave(); ClearRoom(); RaiseLeft();   OnDispose: membership.Leave(); SteamAPI.Shutdown();
```

`NetBackendBase` 추가 (보류 비우기):

```csharp
// 들어가다 실패했거나 방을 나가면, 보류해 둔 메시지가 다음 방으로 새지 않게 버린다(Request1127 R3)
protected void ClearHeld() => held.Clear();
protected void RaiseLeft() { holding = false; held.Clear(); Left?.Invoke(); }   // 예전: => Left?.Invoke();
```

**`SteamworksLobbyApi`** (Net.Steam, 새 파일) — Steam 호출만 한다:

```csharp
internal sealed class SteamworksLobbyApi : ILobbyApi
{
    public ulong Local => SteamUser.GetSteamID().m_SteamID;
    public ulong OwnerOf(ulong lobby) => SteamMatchmaking.GetLobbyOwner(new CSteamID(lobby)).m_SteamID;
    public void ReadMembers(ulong lobby, List<ulong> into)
    {
        into.Clear();
        var id = new CSteamID(lobby);
        int n = SteamMatchmaking.GetNumLobbyMembers(id);
        for (int i = 0; i < n; i++) into.Add(SteamMatchmaking.GetLobbyMemberByIndex(id, i).m_SteamID);
    }
    public string GetData(ulong lobby, string key) => SteamMatchmaking.GetLobbyData(new CSteamID(lobby), key);
    public bool SetData(ulong lobby, string key, string value) => SteamMatchmaking.SetLobbyData(new CSteamID(lobby), key, value ?? string.Empty);
    public void RequestData(ulong lobby) => SteamMatchmaking.RequestLobbyData(new CSteamID(lobby));
    public void Leave(ulong lobby) => SteamMatchmaking.LeaveLobby(new CSteamID(lobby));
}
```

`SteamKeys` (Net/Core/Lobby): `Slots = "net.slots"`, `Name = "name"`, `Game = "game"`, `Protocol = RoomSpec.ProtocolKey`, `Open = "open"`, `Heartbeat = LobbyHeartbeat.Key`, `Scene = ReplicatedSceneSync.RoomSceneKey`.

### K3. 끝날 때 로비 나가기 (R4)

`Net.cs`:

```csharp
// 지금 백엔드를 닫는다(로비 나가기 + Steam 종료). 프로그램 종료·에디터 Play 끝에서 부른다(Request1127 R4).
public static void Shutdown()
{
    if (backend == null) return;
    LobbyTrace.Note("Shutting down backend '" + backend.Name + "'");
    Replace(null);
}

[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
private static void SelectOnPlay()
{
    if (backend == null) Init(NetBackendFactory.Create());
    Application.quitting -= Shutdown;   // 도메인 재로드를 끈 에디터에서 두 번 붙지 않게
    Application.quitting += Shutdown;
}
```

`Net/Core/Editor/NetEditorLifecycle.cs` (에디터 전용):

```csharp
#if UNITY_EDITOR
using UnityEditor;

namespace TagOfChaos.Networking
{
    // 에디터 Play 끝 = 로비 나가기. 에디터 프로세스는 살아 있어서, 안 나가면 Steam이 그 계정을 로비 멤버로 계속 둔다(목록의 1/4 유령).
    [InitializeOnLoad]
    internal static class NetEditorLifecycle
    {
        static NetEditorLifecycle()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode) Net.Shutdown();
        }
    }
}
#endif
```

> `SteamAPI.Shutdown` 후 다음 Play에서 `SteamAPI.Init`을 다시 하는 것은 Steamworks.NET이 지원한다(SteamManager의 OnDestroy/OnEnable과 같은 순서).

### K4. 방 목록 거르기 (R6)

방 만들기(`OnLobbyCreated`)에서 함께 쓰는 값:

```csharp
SteamMatchmaking.SetLobbyData(id, SteamKeys.Game, Application.productName);   // Spacewar(480) 공용 목록에서 우리 것만
SteamMatchmaking.SetLobbyData(id, SteamKeys.Protocol, Application.version);   // 같은 빌드 버전끼리만(Photon GameVersion과 같은 값)
SteamMatchmaking.SetLobbyData(id, SteamKeys.Open, spec.IsOpen ? "1" : "0");
SteamMatchmaking.SetLobbyData(id, SteamKeys.Heartbeat, LobbyHeartbeat.UnixNow.ToString(CultureInfo.InvariantCulture));
```

요청(`RequestList`) — 서버에서 먼저 거른다:

```csharp
SteamMatchmaking.AddRequestLobbyListStringFilter(RoomSpec.NetKey, NetModes.Steam, ELobbyComparison.k_ELobbyComparisonEqual);
SteamMatchmaking.AddRequestLobbyListStringFilter(SteamKeys.Game, Application.productName, ELobbyComparison.k_ELobbyComparisonEqual);
SteamMatchmaking.AddRequestLobbyListStringFilter(SteamKeys.Protocol, Application.version, ELobbyComparison.k_ELobbyComparisonEqual);
SteamMatchmaking.AddRequestLobbyListNumericalFilter(SteamKeys.Heartbeat,
    (int)(LobbyHeartbeat.UnixNow - LobbyHeartbeat.StaleSeconds), ELobbyComparison.k_ELobbyComparisonEqualToOrGreaterThan);
```

받은 뒤 한 번 더(서버가 못 거르는 "내 계정이 주인", 0명): 상속 + 다형성.

```csharp
namespace TagOfChaos.Networking
{
    public readonly struct LobbyCandidate
    {
        public readonly string Key, Name, Protocol;
        public readonly ulong Owner;
        public readonly int Members, MaxMembers;
        public readonly long Heartbeat;
        public readonly bool Open;
        public LobbyCandidate(string key, string name, string protocol, ulong owner, int members, int maxMembers, long heartbeat, bool open)
        { Key = key; Name = name; Protocol = protocol; Owner = owner; Members = members; MaxMembers = maxMembers; Heartbeat = heartbeat; Open = open; }
    }

    public readonly struct LobbyFilterContext
    {
        public readonly ulong Local; public readonly string Protocol; public readonly long Now;
        public LobbyFilterContext(ulong local, string protocol, long now) { Local = local; Protocol = protocol; Now = now; }
    }

    public abstract class LobbyListFilter
    {
        public abstract bool Accept(in LobbyCandidate c, in LobbyFilterContext ctx);
        public virtual string Reason => GetType().Name;
    }

    public sealed class EmptyLobbyFilter : LobbyListFilter
    {
        public override bool Accept(in LobbyCandidate c, in LobbyFilterContext ctx) => c.Members > 0;
    }

    // 내 계정이 주인인 방 = 같은 계정의 다른 프로세스(에디터)가 남긴 것 — 들어가면 R1과 같은 꼬임이 난다
    public sealed class SelfOwnedLobbyFilter : LobbyListFilter
    {
        public override bool Accept(in LobbyCandidate c, in LobbyFilterContext ctx) => c.Owner == 0 || c.Owner != ctx.Local;
        public override string Reason => "owned by this Steam account (another process?)";
    }

    public sealed class ProtocolLobbyFilter : LobbyListFilter
    {
        public override bool Accept(in LobbyCandidate c, in LobbyFilterContext ctx) => c.Protocol == ctx.Protocol;
    }

    public sealed class StaleHeartbeatFilter : LobbyListFilter
    {
        public override bool Accept(in LobbyCandidate c, in LobbyFilterContext ctx) => ctx.Now - c.Heartbeat <= LobbyHeartbeat.StaleSeconds;
    }

    public sealed class LobbyDirectory
    {
        private readonly LobbyListFilter[] filters =
            { new EmptyLobbyFilter(), new SelfOwnedLobbyFilter(), new ProtocolLobbyFilter(), new StaleHeartbeatFilter() };

        public void Build(IReadOnlyList<LobbyCandidate> raw, in LobbyFilterContext ctx, List<RoomListing> output)
        {
            output.Clear();
            for (int i = 0; i < raw.Count; i++)
            {
                LobbyListFilter rejected = null;
                for (int f = 0; f < filters.Length && rejected == null; f++)
                    if (!filters[f].Accept(raw[i], ctx)) rejected = filters[f];
                if (rejected != null) { LobbyTrace.Note($"Hid lobby '{raw[i].Name}': {rejected.Reason}"); continue; }
                output.Add(new RoomListing(raw[i].Key, raw[i].Name, raw[i].Members, raw[i].MaxMembers, raw[i].Open, NetModes.Steam));
            }
        }
    }
}
```

- `OnLobbyList`는 후보(`LobbyCandidate`)를 만들어 `LobbyDirectory.Build`에 넘긴다. 빠른 참가는 걸러진 목록에서 열린 방만 고른다.
- `RoomListing.IsOpen`은 `"open"` 데이터를 따른다. 지금 `RoomListItem`은 닫힌 방의 참가 버튼을 이미 끈다.
- `LobbyController.Awake` 로그 문구를 바꾼다(영문, 방식 무관): `Game version {v} — rooms are matched by build version on every network mode.`

### K5. 방에 들어오면 방의 씬으로 — `ISceneSync.EnterRoom` (R2·R3)

`ISceneSync`에 한 줄 추가:

```csharp
// 방에 막 들어왔다: 방장은 방의 씬을 정해 기록하고, 손님은 방의 씬을 따라간다(그때까지 메시지 보류).
void EnterRoom(string defaultScene);
```

`PhotonSceneSync` — **예전 동작 그대로**(방을 만든 1인 = 마스터만 `LoadLevel`, 나머지는 PUN이 따라감):

```csharp
public void EnterRoom(string defaultScene)
{
    if (net.IsHost) LoadLocal(defaultScene); // PhotonNetwork.LoadLevel — AutomaticallySyncScene이 curScn을 쓴다
}
```

`ReplicatedSceneSync` — 방장은 공유 상태와 **로비 데이터**에 씬을 적는다. 로비 데이터는 작고 드물게 바뀌는 값이라 Steam 로비 규칙에 맞는다.
손님은 입장 확정 시점에 로비 데이터로 방의 씬을 이미 안다. 그래서 공유 상태 스냅숏을 기다리지 않는다. 지금처럼 보류 중에는 스냅숏도 묶이므로, 기다리면 서로 막혀 버린다.

```csharp
private const float AwaitRoomSceneSeconds = 10f;
private float awaitingSince = -1f;

// public string RoomScene => net.InRoom && net.State.TryGetRoom(RoomSceneKey, out object v) ? v as string : null;
public string RoomScene
{
    get
    {
        if (!net.InRoom) return null;
        if (net.State.TryGetRoom(RoomSceneKey, out object v) && v is string s && s.Length > 0) return s;
        string lobbyValue = net.GetLobbyValue(RoomSceneKey);          // 입장 직후(스냅숏 전)에도 아는 값
        return string.IsNullOrEmpty(lobbyValue) ? null : lobbyValue;
    }
}

public void LoadForRoom(string sceneName)
{
    if (string.IsNullOrEmpty(sceneName)) return;
    if (net.IsHost)
    {
        net.State.SetRoom(new NetProps { [RoomSceneKey] = sceneName });
        net.SetLobbyValue(RoomSceneKey, sceneName);                    // 새로 들어오는 사람이 바로 읽는다
    }
    LoadLocal(sceneName);
}

public void EnterRoom(string defaultScene)
{
    if (net.IsHost) { LoadForRoom(RoomScene ?? defaultScene); return; }
    string scene = RoomScene;
    if (!string.IsNullOrEmpty(scene))
    {
        if (scene != loader.ActiveScene) LoadLocal(scene);            // LoadLocal이 보류를 걸고, 열리면 푼다
        else net.Holding = false;
        return;
    }
    net.Holding = true;                                                // 방의 씬을 아직 모른다 — 알 때까지 보류
    awaitingSince = Time.realtimeSinceStartup;
    SceneSyncLog.Note("Joined without a room scene yet — holding messages until the host publishes it.");
}

public void Tick()
{
    if (awaitingSince >= 0f)
    {
        string room = RoomScene;
        if (!string.IsNullOrEmpty(room)) { awaitingSince = -1f; if (room != loader.ActiveScene) LoadLocal(room); else net.Holding = false; }
        else if (Time.realtimeSinceStartup - awaitingSince > AwaitRoomSceneSeconds)
        {
            awaitingSince = -1f;
            net.Holding = false;
            SceneSyncLog.Note("No room scene from the host in time — messages released.");
        }
        return;
    }
    // … 예전 Tick 그대로(로드 끝 → 보류 풀기 → 그사이 바뀐 방의 씬 따라가기)
}
```

`LobbyController.OnLobbyJoined`:

```csharp
// if (PhotonNetwork.CurrentRoom.PlayerCount == 1)
// if (Net.Session.Players.Count == 1)
//     PunSceneLoad.Load(SceneNames.GameLobby); // 방을 새로 만든 최초 1인만 로드, 나머지는 자동 동기화
Net.Scenes.EnterRoom(SceneNames.GameLobby); // Request1127 R2: 인원 수가 아니라 방장/손님으로 — 방식마다 알맞게(Photon은 예전과 같음)
```

`LocalBackend`(시험용)도 `GetLobbyValue/SetLobbyValue`를 이미 구현해 두었으므로 그대로 동작한다.

### K6. 시험·검증

**EditMode (새 `LobbyRulesTests` — Steam 없이):**

| 대상 | 시험 |
|---|---|
| `SlotTable` | 멤버 2명 → 1·2 번호 / 나간 사람 지움 / 다음 번호 재사용 없음(`#=` 유지) / `Load`가 지운 줄을 반영 / 잘못된 쌍 건너뜀 / `Format`↔`Load` 왕복 |
| `HostTracker` | 주인 0 무시 / 멤버 밖 주인 무시 / 바뀔 때 한 번만 알림 |
| `JoinGate` | "주인 = 나" 기다림 / 주인이 멤버 밖이면 기다림 / 내 번호 없음이면 기다림 / 다 맞으면 확정 / 10초 지나면 실패 + 이유 |
| `LobbyMembership` + `FakeLobbyApi` | 요청 안 한 입장 → `Leave` 호출, `Ready` 없음(R5) / 취소 뒤 만들기 결과 → 나감 / 만든 로비 → 바로 `Ready` / 참가 → 자리표가 오기 전에는 `Ready` 없음, 온 뒤 한 번 / `Confirming` 중 `AcceptsFrom(주인)` true, 남 false / 방장 `Reconcile` → `SetData` 한 번 / `hb` 30초 간격 |
| `LobbyDirectory` | 필터 4종 각각 + 합성(첫 거절 이유 기록) |
| `ReplicatedSceneSync` + 가짜 로더 + `LocalBackend` 2명 | 방장 `EnterRoom` → 상태·로비 데이터 둘 다 기록 / 손님 `EnterRoom` → 로비 데이터로 바로 로드·보류 / 씬 모름 → 10초 뒤 보류 풀림 / 같은 씬이면 보류 바로 풂 |
| `PhotonSceneSync` | 방장만 로드(예전 `Count == 1`과 같은 결과) |

기존 `NetLayerTests`와 Request1031·Audit11 허용 목록 시험이 그대로 통과하는지도 본다(`Photon` 허용 파일 수는 변화 없음).

**컴파일:** 개발(NET_PHOTON+NET_STEAM) / 출시처럼(NET_STEAM만, NET_PHOTON 없이) 둘 다. 정의는 바꾼 뒤 반드시 되돌린다.

**Play Mode (한 PC, 에디터):**
- Photon: CandyForest 오프라인 방 → 대기실 들어가기·사냥 단계 진입이 예전과 같은지.
- Local 2명(LocalHub): 손님이 방장의 대기실 씬으로 따라가는지, `No target for object` 경고가 없는지.
- Steam(에디터 1개만): Play 시작 → 방 만들기 → Play 끝 → `[SteamLobby] Shutting down` / `Left` 로그 확인. 다른 PC나 같은 계정 목록에 그 방이 남지 않는지.

**두 PC 시험 체크리스트 (사용자 환경):**
1. **실행 중인 프로세스마다 Steam 계정이 달라야 한다.** 같은 PC에서 에디터와 빌드를 둘 다 Steam 방식으로 켜지 않는다(같은 계정 = 같은 Steam ID).
2. PC2 빌드에서 방을 만든다 → PC1 목록에 방 1개, `1 / 4`가 보인다.
3. PC1에서 참가 → PC1 로그에 `[SteamLobby] Join confirmed`가 나오고, 두 PC 모두 GameLobbyScene에 있다. `RoomPlayerCount=2`, 쿠키가 서로 보인다.
4. PC1에 `Master switched to 2`가 없다. 방장은 PC2(slot 1) 그대로다.
5. 강퇴 → PC1에 `Kicked by the host` → 로비로 돌아가고 안내 문구가 나온다.
6. 둘 다 나간다 → 새로고침하면 목록이 빈다(유령 1/4 없음).
7. 방장 프로그램을 강제로 끈다(Alt+F4 / 작업 관리자) → 90초 안에 목록에서 사라진다.
8. 버전이 다른 빌드끼리는 서로의 방이 보이지 않는다.
9. 문제가 생기면 두 PC의 `[SteamLobby]` 줄을 보내 주면 된다(ID는 끝 4자리만 찍힌다).

### K7. (선택 — 따로 승인) Steam 강퇴 강제

`ForceDisconnect`가 Steam에서 하는 일이 없는 문제다. 방장이 **이번 방 동안 거절 목록**에 넣는다.
그 사람의 메시지와 세션을 받지 않고, 다른 사람의 자리표에서도 빼서 게임에서는 없는 사람으로 만든다.
Steam 로비에서 강제로 내보내는 API는 없다. 그래서 다시 들어오면 `JoinGate`가 자리표를 받지 못해 10초 뒤 실패하게 된다.
Request1009 §19.7 Q6("다시 들어오는 것은 막지 않는다")와 부딪히므로 **기본 범위에서 뺐다.**

### K8. 문서

- 이 문서 단계마다 완료 표시를 한다. Request1009Plan.md §115.5 S7 줄에 "Steam 참가·유령 방 → Request1127Plan.md" 링크를 단다.
- §115.10에 결과 기록을 남긴다.

---

## 5. 바뀌는 파일

| 파일 | 내용 |
|---|---|
| `Net/Core/Lobby/LobbyView.cs` (새) | 사본 값 형식 |
| `Net/Core/Lobby/SlotTable.cs` (새) | 자리표 |
| `Net/Core/Lobby/HostTracker.cs` (새) | 확정 방장 |
| `Net/Core/Lobby/JoinGate.cs` (새) | 입장 확정 조건 |
| `Net/Core/Lobby/LobbyHeartbeat.cs` (새) | 살아 있음 |
| `Net/Core/Lobby/ILobbyApi.cs`, `LobbyMembership.cs`, `SteamKeys.cs` (새) | 상태 기계·추상화 |
| `Net/Core/Lobby/LobbyDirectory.cs` (새) | 목록 필터(상속) |
| `Net/Core/Lobby/LobbyTrace.cs` (새) | 진단 |
| `Net/Core/Editor/NetEditorLifecycle.cs` (새) | Play 끝 → 종료 |
| `Net/Core/Net.cs` | `Shutdown()`, `quitting` |
| `Net/Core/NetBackendBase.cs` | `ClearHeld()`, `RaiseLeft`에서 보류 비우기 |
| `Net/Core/ISceneSync.cs` | `EnterRoom`, `RoomScene` 로비 데이터 대체값, `LoadForRoom` 로비 데이터 쓰기, 기다림 Tick |
| `Net/Photon/PhotonSceneSync.cs` | `EnterRoom`(예전과 같은 동작) |
| `Net/Steam/SteamBackend.cs` | `LobbyMembership`에 맡김, 예전 슬롯·방장 코드 주석 처리, 목록 필터·키 |
| `Net/Steam/SteamworksLobbyApi.cs` (새) | Steam 호출 |
| `Lobby/LobbyController.cs` | `OnLobbyJoined` 한 줄 + 버전 로그 문구 |
| `Net/Tests/LobbyRulesTests.cs` (새) | EditMode 시험 |

게임 코드(로비 화면 1곳 제외)·씬·프리팹은 바꾸지 않는다. Git은 건드리지 않는다(사용자가 직접 커밋).

---

## 6. 위험과 대처

| 위험 | 대처 |
|---|---|
| 참가 확정이 늦어진다(자리표 왕복) | 같은 지역 Valve 중계에서 보통 0.1~0.5초 정도로 예상한다. 10초가 넘으면 실패를 안내한다. 확정 전에 온 메시지는 보류해서 잃지 않는다. |
| 보류가 풀리지 않는다 | `EnterRoom` 기다림 10초 제한과 기존 `RoomSceneFollower.RestoreQueueIfStuck`(3초, 로드가 없을 때) 두 겹으로 막는다. |
| 에디터에서 `SteamAPI.Shutdown` → 다음 Play `Init` | Steamworks.NET 표준 순서다. Init이 실패하면 기존 `TryCreateSafe`가 Photon으로 대체한다. |
| `hb` 쓰기 때문에 30초마다 멤버 전원에게 데이터 바뀜 알림이 간다 | 1회 수십 바이트로, 받는 쪽은 `Refresh` 한 번이다. 무시해도 될 정도다. |
| Photon 동작 변화 | `PhotonSceneSync.EnterRoom` = 예전 `Count == 1` 조건과 같은 결과(만든 사람 = 마스터)다. EditMode 시험과 Play Mode로 확인한다. |
| 손님이 방장으로 넘겨받은 직후 자리표가 비어 있다 | `Load`한 표가 이미 `#=`를 갖고 있으므로 번호가 이어진다(R7). |

---

## 7. 진행 순서와 완료 표시

| 단계 | 내용 | 상태 |
|---|---|---|
| K0 | 진단 로그 `LobbyTrace` | ✅ |
| K1 | 순수 규칙 클래스(LobbyView·SlotTable·HostTracker·JoinGate·LobbyHeartbeat) | ✅ |
| K2 | `ILobbyApi`·`LobbyMembership`·`SteamworksLobbyApi`, `SteamBackend` 껍데기화, 세션 수락·보류 | ✅ |
| K3 | 종료 시 로비 나가기(`Net.Shutdown`·quitting·에디터 Play 끝) | ✅ |
| K4 | 방 목록 필터(game·proto·hb·open·내 계정) | ✅ |
| K5 | `ISceneSync.EnterRoom` + `LobbyController` | ✅ |
| K6 | EditMode 시험 · 두 가지 컴파일 · Play Mode · 두 PC 체크리스트 전달 | ✅ (두 PC 재시험은 사용자 환경 ⏳) |
| K7 | (선택) Steam 강퇴 강제 | ➖ 하지 않음(사용자 결정) |
| K8 | 문서(§115 링크·기록) | ✅ |

---

## 8. 확인 받을 것

1. 위 계획(K0~K6, K8)대로 진행해도 되는가?
2. K7(Steam 강퇴 강제 — 다시 들어오기 막힘)을 넣을지, 뺄지.
3. 기준값: 참가 확정 제한 10초, 살아 있음 30초 갱신 / 90초 지나면 숨김 — 이대로 괜찮은가.

---

## 9. 진행 기록 (2026-11-27)

### 구현 — ✅ K0~K6·K8 완료 (K7 하지 않음 — 사용자 결정)
- **새 파일(Net/Core/Lobby, Steam 모름)**: `LobbyView`(+`LobbyKeys`)·`SlotTable`·`HostTracker`·`JoinGate`·`LobbyHeartbeat`·`ILobbyApi`·`LobbyMembership`·`LobbyDirectory`(+`LobbyCandidate`·`LobbyListFilter` 추상 + 4종)·`LobbyTrace`. `Net/Core/NetEditorLifecycle.cs`(에디터 Play 끝 → `Net.Shutdown`).
- **바꾼 파일**: `SteamBackend`(판단을 `LobbyMembership`에 맡기는 껍데기, `SteamworksLobbyApi` 같은 파일, 예전 코드는 파일 끝에 주석으로 남김)·`NetBackendBase`(`ClearHeld`, `RaiseLeft`에서 보류 비우기, `NotifyQuitting/OnQuitting`)·`Net`(`Shutdown`, `Application.quitting`)·`ISceneSync`(`EnterRoom`·`AwaitingRoomScene`, `ReplicatedSceneSync`가 로비 데이터에도 방의 씬 기록·대체값)·`PhotonSceneSync`(`EnterRoom` = 예전 조건 그대로)·`LobbyController`(`EnterRoom` 한 줄, 버전 로그, **Steam·Local에서 Photon 지역 접속 안 함·새로고침 버튼은 감싸는 층 접속으로** — 구현 중 찾은 스위치 문제).
- **설계 결정(구현하며 정함)**
  - 들어옴·나감 알림은 Steam 채팅 콜백이 아니라 **멤버 목록 비교**로 낸다. 들어옴은 자리 번호가 생긴 뒤에 알리고(손님은 5초가 넘으면 번호 없이도 알림), 나감은 번호를 지우기 전에 알린다.
  - 확정 중(Confirming)에 받은 메시지는 백엔드가 따로 모아 둔다. 확정되면 그때 멤버가 보낸 것만 보류 큐에 넣는다. 확정이 늦어져도 RoomSceneFollower의 "3초 보류 해제"가 끼어들지 않게 하기 위해서다.
  - 연결 요청(세션)은 로비 안이면 일단 받는다. 멤버인지는 받은 메시지 단계에서 다시 거른다(R3).
  - 프로그램 종료(`Application.quitting`)에는 로비만 조용히 나가고 SteamAPI는 그대로 둔다. 게임 개체가 아직 정리 중이기 때문이다. 에디터는 Play가 완전히 끝난 뒤(`EnteredEditMode`) 백엔드를 닫는다.
  - 목록의 "내 계정 방" 판별은 로비 데이터 `owner`로 한다. 목록에서는 Steam 주인을 직접 읽을 수 없다.
  - 서버 쪽 거르기: `net`·`game`·`proto`·`hb ≥ 지금-90초` + 거리 전 세계. 받은 뒤 한 번 더: 빈 방·내 계정·버전·살아 있음.

### 검증
- **컴파일**: 개발 정의 오류 0. **출시 정의(`NET_PHOTON` 뺌)**도 오류 0이었다(`TagOfChaos.Net.Photon` 제외, `SteamworksLobbyApi` 포함 확인). 정의는 원래대로 되돌렸고 다시 컴파일해 확인했다.
- **EditMode**: 새 `LobbyRulesTests` 18개 + `SceneEnterRoomTests` 4개 모두 통과. 감싸는 층 시험 10묶음과 `Request1031Tests`·`Audit11Tests`를 합친 110개 + 마지막 확인 80개도 통과.
  - `Audit11Tests.GameStart_RoomLeaveClearsStartRecord`는 S7 때부터 낡아 있었다(PUN 콜백 클래스 `RoomLeaveWatcher` → 감싸는 층 `Left`). 새 `OnLeftRoom`을 부르도록 고쳤고, 예전 줄은 주석으로 남겼다.
- **Play Mode (에디터, LobbyScene에서 방 만들기)**
  - Photon: 방 만들기 → GameLobbyScene, 쿠키 생성, `curScn` 기록. 예전과 같다.
  - Local: 방장이 방의 씬을 공유 상태와 로비 데이터 양쪽에 기록했다. Play를 끝내면 `[Net] Shutting down backend`.
  - Steam(실제 Steam 클라이언트):
    - `[SteamLobby] Entered own lobby` → GameLobbyScene.
    - 로비 데이터 `game=TagOfChaos`, `proto=v029`, `owner`(17자리), `hb`, `net.slots`, `curScn` 모두 쓰였다.
    - **목록 요청 → 서버 필터를 통과한 내 방이 `Hid lobby 'r1127_list' (owned by this account …)`로 숨겨졌다.**
    - Steam 모드에서 Photon에는 접속하지 않았고(`photonConnected=False`), 새로고침 버튼이 켜졌다.
    - **Play를 끝내자 `Quitting — leaving the lobby` → `Left` → `Shutting down`.** 앞선 시험에서 만든 방도 목록에 남지 않았다(유령 없음).
  - 모든 경우 Console 오류·경고 0. 단, 처음 Photon 시험에서 에디터가 뒤에 있을 때 나는 저속 안내(`MasterFrame`·`Stall`)는 예전부터 있던 성능 안내다.
- **두 계정 참가(손님 쪽)**는 PC 한 대에서 재현할 수 없다. 그래서 `LobbyMembership`(가짜 로비: PC1 로그와 같은 '주인 = 나, 멤버 = 나' 사본 → 자리표가 와야 확정)과 `SceneEnterRoomTests`(로비 데이터로 방의 씬을 따라감·씬이 열릴 때까지 메시지 보류)로 검증했다.

### 남은 일 (사용자 환경)
- 위 §4 K6의 "두 PC 시험 체크리스트" 1~9. 실행하는 프로세스마다 Steam 계정이 달라야 한다. 문제가 생기면 두 PC의 `[SteamLobby]` 줄을 보내 주면 된다.

---
---

# 2부 — 방장 규칙 변경 → **폐기** (2026-11-27, 사용자 결정)

- 처음 요청: 방을 만든 사람이 게임 씬에서도 진행 방장(판정하는 PC)이 되게.
- 검토 결과: 진행 방장 PC는 공유 상태와 모든 판정(잡기 확정·탈출·결과)을 쥔다. 그래서 방장이 술래가 되면 조작된 술래 클라이언트를 막을 수 없다(AuditFixPlan §8.1의 '중립 심판' 전제가 깨짐).
- 사용자 결정: "조작된 클라이언트를 쓰는 술래는 어떻게 해서든 막아야 한다" → **진행 방장 규칙은 그대로 둔다**(괴물이 아닌 사람 중 가장 먼저 들어온 사람, `EarliestNonMonsterHostPolicy`). 정책·시작 검사·`RoomState` 변경 계획(H1~H7)은 모두 폐기.

## 10. 대신 한 일 — Tab 목록의 방장 표시 = 방을 만든 사람 ✅

- `Escape/PlayerListHud.cs` `Refresh()`: 방장 표시를 `p.IsMasterClient`(진행 방장 — 술래가 되면 넘어감)에서 `p.ActorNumber == RoomState.HostActor()`(방 주인 = 남은 사람 중 가장 먼저 들어온 사람 = 시작 버튼 주인)로 바꿨다. 방 주인은 한 번만 계산한다. 예전 줄은 주석으로 남겼다.
- 판정·권한 이동은 그대로다: 방 주인이 술래인 판에는 뒤에서 다른 사람 PC가 판정한다. 화면의 방장 표시는 방 주인에게 남는다.
- 방 주인이 나가면 다음으로 먼저 들어온 사람에게 표시가 옮겨 간다(술래여도 — 사용자: "이제 그런 건 상관 안 해").
- 검증: 컴파일 오류 0, `Request1105Tests`(Tab 목록 시험) 6개 통과. Play Mode(CandyForest 오프라인 방, 방을 만든 나 = 술래): Tab 첫 줄 `방장  괴물`, `roomOwner=1`, Console 오류·경고 0. 오프라인은 한 명이라 진행 방장도 1번이므로 '진행 방장 ≠ 방 주인'인 경우는 두 PC에서 확인한다(방 주인이 술래인 판에 Tab을 눌러 방 주인에게 방장 표시가 있는지). 에디터 네트워크 방식 설정(Steam)은 확인 뒤 그대로 되돌렸다.
