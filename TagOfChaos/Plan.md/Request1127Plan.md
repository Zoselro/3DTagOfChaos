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

---
---

# 3부 — 빌드에서 TMP 한글 글꼴 오류 수정 (A안, 2026-11-27)

- 상태: **A안 완료 ✅ (2026-11-27)** — 빌드에서의 최종 확인은 사용자 환경 ⏳
- 증상(빌드): `IndexOutOfRangeException` — `TMP_MaterialManager.GetFallbackMaterial` (`TMP_MaterialManager.cs:346`, `fontAsset.atlasTextures[atlasIndex]`), `ScrollRect.LateUpdate`·`Canvas.SendWillRenderCanvases`에서 반복. 빌드는 정상, 그 순간 일부 글자가 그려지지 않을 수 있다.

## 20. 원인 (실제 값)
- UI 기본 글꼴은 `LiberationSans SDF`(영문, 정적). 한글은 TMP 설정의 전역 대체 글꼴 `Assets/Fonts/NotoSansKR SDF.asset`(동적, `Clear Dynamic Data On Build` 켜짐 — 빌드는 빈 아틀라스로 시작해 실행 중에 글자를 그려 넣는다).
- 그 글꼴의 설정: 아틀라스 1024×1024, 샘플링 크기 90, 여백 9, **여러 아틀라스 켜짐** → 글자 한 칸 ≈ 108px, 한 장에 한글 약 80자.
- 채팅·방 목록·닉네임 등에서 한글이 80자를 넘으면 두 번째 아틀라스가 생기는데, 이때 TMP(ugui 2.0.0)가 대체 글꼴 재질을 찾으며 아직 배열에 없는 아틀라스 번호를 읽어 오류가 난다.
- 에디터의 에셋은 멀쩡해 보인다(실행 중에만 생기는 일). 에디터 Console의 `Importer(NativeFormatImporter) generated inconsistent result … NotoSansKR SDF.asset`도 같은 동적 글꼴이 Play 중 글자를 채우며 생기는 것.

## 21. A안 — 동적 유지 + 큰 아틀라스 한 장 (코드 변경 없음, 글꼴 에셋 설정만)
| 항목 | 지금 | 바꿈 |
|---|---|---|
| 아틀라스 | 1024×1024 | **2048×2048** |
| 샘플링 크기 | 90 | **48** |
| 여백 | 9 | **5** |
| 여러 아틀라스 | 켜짐 | **꺼짐**(문제의 두 번째 아틀라스 경로를 타지 않음) |
| 채우기 방식 | 동적 | 동적(그대로) |
| 빌드 때 비우기 | 켜짐 | 켜짐(그대로) |

- 한 칸 ≈ 58px → 한 장에 약 1,200자. 메모리 약 4MB(알파 8비트 2048²).
- 대체 글꼴은 크기를 비율로 맞추므로 화면의 글자 크기는 바뀌지 않는다(샘플링 크기는 선명도만 좌우).
- GUID는 그대로 두고 같은 에셋을 고친다 — TMP 설정의 대체 글꼴 목록·재질 참조가 끊기지 않는다.

## 22. 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| F0 | 에셋 백업(`Temp/r1127_backup/`) · Play 끝난 뒤에만 작업 | ✅ |
| F1 | (재현) 바꾸기 전 Play Mode에서 한글 300자를 그려 오류가 나는지 확인 | ✅ 에디터에서는 재현 안 됨(아래) |
| F2 | 적용: `FontEngine.LoadFontFace(원본, 48)` → `faceInfo` · 아틀라스 2048·여백 5 · 여러 아틀라스 끔 · 생성 설정 갱신 · 재질 `_TextureWidth/_TextureHeight=2048`·`_GradientScale=6` · `ClearFontAssetData(true)` · 저장 | ✅ |
| F3 | 검증: Play Mode에서 한글 1,000자 이상 → 오류 0 · 아틀라스 1장 · 글자 수 확인, 로비·대기실 한글 표시 확인, Console 0 | ✅ |
| F4 | 시험 뒤 동적 데이터 비우기(에셋을 빈 상태로 — 빌드와 같게), 문서 | ✅ |

## 23. 참고 — 저작권
- `NotoSansKR-Regular.otf` = Google Noto Sans CJK, **SIL OFL 1.1**(글꼴 파일 메타데이터·`Assets/Fonts/NOTICE.md`에서 확인). 게임에 넣어 배포·상업 이용 가능, 글꼴만 따로 판매 금지, 배포 시 라이선스 문서 동봉.
- A안은 설정만 바꾸므로 라이선스와 무관. **출시 전 할 일**: Noto CJK 공식 `OFL.txt`를 `Assets/Fonts`에 추가(지금 없음), 크레딧/제3자 라이선스에 Noto Sans CJK·Liberation Sans 표기.

## 24. 진행 기록 (2026-11-27)
- **F1 재현**: 바꾸기 전 에셋에는 이미 사용자 Play 세션에서 채운 글자 183자·아틀라스 2장이 남아 있었다(에디터에서는 동적 글꼴이 에셋에 그대로 쌓인다). 한글 300자를 더 그리자 아틀라스 5장·글자 480자가 됐지만 **에디터에서는 예외가 나지 않았다**. 오류는 빌드(플레이어)에서만 나는 경로다. 그래도 A안은 문제의 '여러 아틀라스' 경로 자체를 끄므로 원인과 무관하게 막힌다.
- **F2 적용 결과**: 아틀라스 2048×2048 · 샘플링 48 · 여백 5 · 여러 아틀라스 꺼짐 · 동적 · 빌드 때 비우기 켜짐 · 재질 `_GradientScale` 6. GUID(`a04b00bb…`) 그대로, TMP 전역 대체 글꼴 목록 그대로(`NotoSansKR SDF`). 에셋 파일 1.47MB → 6.5KB(빈 동적 상태).
- **F3 검증(Play Mode, LobbyScene, 기본 글꼴 → 대체 글꼴 경로)**: 한글 1,000자 → 아틀라스 1장에 1,053자, **오류·경고 0**. 용량 측정: 1,900자를 그리면 1,383자에서 아틀라스가 가득 찬다. 그 뒤 글자는 **예외 없이 □로 표시**되고 TMP 경고만 남는다(실행마다 빈 상태에서 시작하므로 한 판·한 세션에 서로 다른 글자 1,383자를 넘을 때만 해당).
- **F4**: 시험으로 채운 글자를 비워 에셋을 빈 상태로 되돌렸다(글자 0, 텍스처 하위 에셋 1개). Console 0.
- 남은 일: 새 빌드에서 채팅·방 목록·닉네임에 한글을 많이 써 보고 `IndexOutOfRangeException`이 사라졌는지 확인(사용자). 더 많은 글자가 필요하면 아틀라스를 4096×4096(약 5,500자, 메모리 16MB)으로 올릴 수 있다.

---
---

# 4부 — 인원이 찼고 술래도 가마솥에 들어갔는데 시작 버튼이 켜지지 않음 (2026-11-27)

- 상태: **완료 ✅ (2026-11-27)** — 두 PC 재시험은 사용자 환경 ⏳
- 자료: 사용자 로그 2개. `D:/TagOfChaosGame`(GTX 1050, 번호 2) 로그에 전 과정이 있다. `F:/3DTagOfChaosGame`(RTX 3070 Ti) 로그는 실행 직후 종료뿐이라 정보가 없다.

## 30. 로그 ↔ 코드 대조

| 줄 | 로그(D: PC = 번호 2) | 뜻 |
|---|---|---|
| 73 | `Master switched to 2 … monsters [1]` | 1판: 술래 1번 → 진행 방장 2번(이 PC) |
| 74~77 | `Start request from actor 1: Started` | 이 PC가 방장으로 1판을 시작 — `PrepareEndTime` 등을 **이 PC의 AuthorityProps 기댓값**에 기록 |
| 156~166 | `All monsters left` → 대기실 → `RoundStateResetter: Cleared 19 round room keys` | 1번이 나감. 이 PC(방장)가 판 키를 지움(기댓값도 null로 갱신) |
| 172~176 | `Monsters confirmed: [2]` → `Master 2 -> 3` | 이 PC가 술래 확정(**기댓값 `MonsterActorNumbers=[2]` 기록**) → 진행 방장이 3번으로 |
| 179~195 | 2판(CursedCandyCarnival) → 대기실 | 3번이 방장으로 진행·정리(3번 PC의 기댓값만 바뀜) |
| 207 | `Master switched to 2 \| … monsters - sent [2]` | 술래 지정이 지워져 방장이 다시 2번(이 PC). **실제 괴물 목록은 비었는데(`monsters -`) 이 PC의 기댓값은 옛 `[2]`(`sent [2]`)** |
| 210~215 | `Monster claim result: AlreadyMonster` ×6 | 이 PC가 가마솥에 들어감 → 방장(이 PC)이 옛 `[2]`로 판정 → "이미 괴물" |
| 216~217 | `Claim rejected: no seat left for actor 4` | 4번이 들어감 → 옛 `[2]`가 자리 1개를 차지 → "자리 없음" |
| — | (시작 버튼 꺼짐) | 실제 괴물 목록은 끝내 비어 있음 → `IsMonsterSelectionComplete()` 거짓 → `GameStartAuthority.IsReady()` 거짓 |

## 31. 근본 원인 (실제 코드)

**① 기댓값 저장소의 수명 관리가 Photon 콜백에만 붙어 있다.**

`Core/AuthorityProps.cs` — 방장이 쓴 값을 "기댓값"으로 기억한다(`room`·`players` 사전). 방장이 될 때 `Adopt`(지금 상태로 새로 받기), 방을 나갈 때 `Clear`가 불려야 한다. 그런데 부르는 곳은 `Core/RoomPropertyGuard.cs` 하나뿐이다:

```csharp
public class RoomPropertyGuard : MonoBehaviourPunCallbacks, IOnEventCallback   // ← PUN 콜백
{
    public override void OnJoinedRoom()  { … if (Net.Session.IsHost) AuthorityProps.Adopt(-1); }
    public override void OnLeftRoom()    { … AuthorityProps.Clear(); … }
    public override void OnMasterClientSwitched(Player newMasterClient)
    { … if (Net.Session.IsHost) AuthorityProps.Adopt(previousMaster); }
}
```

PUN 콜백은 **Photon 방식에서만** 온다. Steam·Local에서는 세 콜백이 한 번도 불리지 않는다. 그래서 다시 방장이 된 PC는 예전에 방장이었을 때의 기댓값을 그대로 들고 있다.

- §115 S2에서 감시 기능(`Guarding`)은 의도적으로 Photon 전용으로 했다. Steam은 방장 복제 저장소가 쓰기 요청을 걸러 주기 때문이다.
- 하지만 같은 클래스에 들어 있던 **기댓값 수명 관리(Adopt·Clear)도 함께 Photon 전용이 되어 버렸다.** S7 정리 때 이 클래스는 Photon 허용 목록 파일로 남겨 두어 `NetBehaviour`로 옮기지 않았다.

**② 옛 기댓값을 "최신 값"으로 먼저 읽는 곳들**

| 읽는 곳 | 코드 | 옛 값이 남으면 |
|---|---|---|
| `MonsterRoster.Current()` | `if (AuthorityProps.TryGetExpectedRoom(MonsterActorNumbers, out sent)) return sent;` — 방장인지도 보지 않는다 | 가마솥 판정(`MonsterAssignmentAuthority.DecideClaims`)이 옛 괴물로 "이미 괴물/자리 없음" → **이번 증상** |
| `RoomState.TryGetRaw` (판 시작 키 5개) | `if (RoundStartKeys.Contains(key) && Net.Session.IsHost && AuthorityProps.TryGetExpectedRoom(key, out mine))` | 옛 `PrepareEndTime`이 남으면 `GameStartAuthority.TryStart`가 `AlreadyStarted`로 시작을 거절한다(이번에는 1판 뒤 이 PC가 직접 지워서 피했다) |
| `GameStartAuthority.IsIntendedMaster`·`RoomLifecycleWatcher`·`MonsterPresence` | `MonsterRoster.Current()` | 방장 자격·괴물 이탈 판단이 옛 목록 기준 |

**③ 방을 나가도 안 비운다(Steam·Local).** 방을 나갔다가 새 방을 만들면, 새 방의 방장이 **이전 방의** 괴물 목록·판 시작 값을 들고 시작한다. 같은 증상(가마솥 거절·시작 거절)이 새 방에서 처음부터 날 수 있다.

**결론**: Photon에서는 생기지 않고 **Steam·Local에서만 생기는 스위치 버그**다. 감싸는 층의 세션 알림(방 들어감·나감·방장 바뀜)은 세 방식 모두 오지만, 기댓값 수명이 그 알림이 아닌 PUN 콜백에 묶여 있다.

## 32. 설계 — 객체지향 4특성 · 스위치 고려

```
 Net.Session 알림(Photon·Steam·Local 공통)
        │ Joined / Left / HostChanged
        ▼
 AuthorityLifecycle : NetBehaviour   (상속: 감싸는 층 알림 → 가상 메서드 재정의, 씬 무관 상주)
        │ ledger.Rebase(...)
        ▼
 AuthorityLedger  (캡슐화: 기댓값 사전·최근 기록·유예·이전 방장·'임기 표지' 혼자 보관)
        │ 읽기·쓰기 전 EnsureTerm()  ← 알림 순서와 무관하게 옛 값을 쓰지 않는다(안전망)
        ▼
 IAuthorityView (추상화: IsHost·HostSlot·Term·RoomSnapshot·PlayerSnapshot)
    ├─ NetAuthorityView   — Net.Session·Net.State (실제, 세 방식 공통)
    └─ FakeAuthorityView  — 시험
 AuthorityProps (정적 창구 — 지금 이름·서명 그대로, 내부만 AuthorityLedger에 위임 → 부르는 곳 37개 파일 수정 없음)
 RoomPropertyGuard (Photon 전용 감시만 남김 — Adopt/Clear 호출은 주석 처리)
```

| 특성 | 적용 |
|---|---|
| 캡슐화 | 지금 정적 사전 3개와 유예 값이 흩어져 있다. 이것을 `AuthorityLedger` 인스턴스로 모은다. 바깥에서는 `Write/TryGetExpected/Adopt/Clear`만 보인다. 기댓값이 "어느 방장 임기의 것인지"(`Term`)도 함께 저장해서, 임기가 다르면 읽지 않는다. |
| 추상화 | `IAuthorityView` — 장부가 알아야 하는 것(내가 방장인가·방장 번호·지금 임기·상태 사본)만 노출한다. Photon·Steam의 차이는 여기 아래로 숨는다. |
| 상속 | `AuthorityLifecycle : NetBehaviour` — 이미 있는 감싸는 층 기반 클래스(`OnJoinedRoom`·`OnLeftRoom`·`OnMasterClientSwitched` 가상 메서드)를 재정의한다. `RoomPropertyGuard`가 PUN 기반 클래스에 묶여 있던 것과 달리 세 방식 모두에서 불린다. |
| 다형성 | `AuthorityLedger`는 `IAuthorityView`만 안다 — 실제(`NetAuthorityView`)와 가짜(시험)를 바꿔 끼운다. 방식 스위치(Photon↔Steam↔Local)는 `Net.Session`의 구현이 바뀌는 것뿐이라 장부 코드는 그대로다. |

**임기 표지(`AuthorityTerm`)** = (방 세대 번호, 방장 ID). 방 세대 번호는 방에 들어가거나 나갈 때마다 1씩 오른다(`AuthorityLifecycle`). 방장 ID가 바뀌거나 다른 방이 되면 임기가 달라진다. 같은 사람이 나갔다가 새 방의 방장이 되어도 세대 번호가 달라서 구분된다.

## 33. 코드 스니펫

### P1. `Core/AuthorityLedger.cs` (새 파일 — 순수 C#, 시험 가능)

```csharp
using System.Collections.Generic;
using TagOfChaos.Networking;

// 방장 임기 표지(Request1127 4부): 방 세대(들어가기·나가기마다 증가) + 방장 ID. 다르면 다른 임기 — 그 임기에 쓴 기댓값은 쓰지 않는다.
public readonly struct AuthorityTerm : System.IEquatable<AuthorityTerm>
{
    public readonly int RoomEpoch;
    public readonly ulong Host;
    public AuthorityTerm(int roomEpoch, ulong host) { RoomEpoch = roomEpoch; Host = host; }
    public bool Equals(AuthorityTerm o) => RoomEpoch == o.RoomEpoch && Host == o.Host;
    public override bool Equals(object o) => o is AuthorityTerm t && Equals(t);
    public override int GetHashCode() => (RoomEpoch * 397) ^ Host.GetHashCode();
    public override string ToString() => RoomEpoch + "/" + Host % 10000;
}

// 장부가 보는 세상(추상화) — 실제는 Net.Session·Net.State, 시험은 가짜
public interface IAuthorityView
{
    bool InRoom { get; }
    bool IsHost { get; }
    int HostSlot { get; }
    AuthorityTerm Term { get; }
    IEnumerable<KeyValuePair<string, object>> RoomSnapshot();
    IEnumerable<(int slot, IEnumerable<KeyValuePair<string, object>> props)> PlayerSnapshots();
}

// 방장이 쓴 값의 장부(캡슐화). 기댓값은 그것을 쓴 임기에서만 유효하다 — 임기가 바뀌면(방장 교체·방 나감·새 방) 방장이면 지금 상태로
// 새로 받고(Adopt), 아니면 비운다. 알림이 늦거나 순서가 바뀌어도 읽기·쓰기 전에 EnsureTerm이 먼저 맞춘다.
public sealed class AuthorityLedger
{
    public const float GraceSeconds = 1.5f;

    private readonly IAuthorityView view;
    private readonly System.Func<float> clock;
    private readonly Dictionary<string, object> room = new Dictionary<string, object>();
    private readonly Dictionary<string, object> players = new Dictionary<string, object>();
    private AuthorityTerm term;
    private bool hasTerm;
    private float graceUntil = -1f;

    public AuthorityLedger(IAuthorityView view, System.Func<float> clock) { this.view = view; this.clock = clock; }

    public int PreviousMaster { get; private set; } = -1;
    public int Rebases { get; private set; }            // 시험·로그용
    public bool InGrace => clock() < graceUntil;

    // 임기가 바뀌었으면 맞춘다. 방장이면 지금 상태를 기댓값으로 받고, 아니면 비운다.
    public void EnsureTerm()
    {
        AuthorityTerm now = view.Term;
        if (hasTerm && now.Equals(term)) return;
        Rebase(now, -1); // 알림보다 먼저 읽힌 경우의 안전망 — 이전 방장 번호는 AuthorityLifecycle이 넘기는 값이 정확하다(유예 판정은 Photon 감시만 쓴다)
    }

    // AuthorityLifecycle이 알림을 받은 즉시 부른다(유예 시작 시각을 교체 순간에 맞추려고)
    public void Rebase(AuthorityTerm now, int previousMaster)
    {
        room.Clear(); players.Clear();
        term = now; hasTerm = true; Rebases++;
        PreviousMaster = previousMaster;
        if (!view.InRoom || !view.IsHost) { graceUntil = -1f; return; }
        graceUntil = clock() + GraceSeconds;
        foreach (KeyValuePair<string, object> e in view.RoomSnapshot())
            if (NetKeys.IsMasterKey(e.Key, NetKeys.Target.Room)) room[e.Key] = e.Value;
        foreach (var (slot, props) in view.PlayerSnapshots())
            foreach (KeyValuePair<string, object> e in props)
                if (NetKeys.IsMasterKey(e.Key, NetKeys.Target.Player)) players[Key(slot, e.Key)] = e.Value;
    }

    public void RecordRoom(string key, object value) { EnsureTerm(); room[key] = value; }
    public void RecordPlayer(int slot, string key, object value) { EnsureTerm(); players[Key(slot, key)] = value; }

    // 방장이 아니면 기댓값은 없다(옛 임기 값을 '최신'으로 읽지 않는다)
    public bool TryGetRoom(string key, out object value)
    {
        EnsureTerm();
        value = null;
        return view.IsHost && room.TryGetValue(key, out value);
    }

    public bool TryGetPlayer(int slot, string key, out object value)
    {
        EnsureTerm();
        value = null;
        return view.IsHost && players.TryGetValue(Key(slot, key), out value);
    }

    public void Clear() { room.Clear(); players.Clear(); hasTerm = false; graceUntil = -1f; PreviousMaster = -1; }

    private static string Key(int slot, string key) => slot + "|" + key;
}
```

### P2. `Core/NetAuthorityView.cs` (새 파일 — 실제 구현, 세 방식 공통)

```csharp
using System.Collections.Generic;
using TagOfChaos.Networking;

// 장부가 보는 실제 세상 — 감싸는 층(Net.Session·Net.State)만 쓴다. Photon·Steam·Local 어느 방식이든 같다.
public sealed class NetAuthorityView : IAuthorityView
{
    public static int RoomEpoch { get; internal set; }   // AuthorityLifecycle이 들어가기·나가기마다 올린다

    public bool InRoom => RoomState.IsInRoom();
    public bool IsHost => InRoom && Net.Session.IsHost;
    public int HostSlot => Net.Session.HostSlot();
    public AuthorityTerm Term => new AuthorityTerm(RoomEpoch, InRoom ? Net.Session.Host.Raw : 0UL);

    public IEnumerable<KeyValuePair<string, object>> RoomSnapshot() => Net.State.RoomSnapshot();

    public IEnumerable<(int slot, IEnumerable<KeyValuePair<string, object>> props)> PlayerSnapshots()
    {
        foreach (PlayerId p in Net.Session.Players)
            yield return (Net.Session.ToSlot(p), Net.State.PlayerSnapshot(p));
    }
}
```

### P3. `Core/AuthorityLifecycle.cs` (새 파일 — 상속: `NetBehaviour`)

```csharp
using UnityEngine;
using TagOfChaos.Networking;

// 기댓값 장부의 수명(Request1127 4부). 예전에는 RoomPropertyGuard(PUN 콜백)가 해서 Steam·Local에서는 한 번도 불리지 않았다 —
// 다시 방장이 된 PC가 옛 괴물 목록으로 가마솥 지원을 거절했다(2026-11-27 로그 `sent [2]`). 감싸는 층 알림은 세 방식 모두 온다.
[DefaultExecutionOrder(-900)]
public sealed class AuthorityLifecycle : NetBehaviour
{
    private static AuthorityLifecycle instance;
    private int lastHostSlot = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(AuthorityLifecycle));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AuthorityLifecycle>();
    }

    public override void OnJoinedRoom()
    {
        NetAuthorityView.RoomEpoch++;                 // 새 방 = 새 세대(같은 사람이 다시 방장이어도 옛 값과 구분)
        lastHostSlot = Net.Session.HostSlot();
        AuthorityProps.Rebase(-1);
    }

    public override void OnLeftRoom()
    {
        NetAuthorityView.RoomEpoch++;
        lastHostSlot = -1;
        AuthorityProps.Clear();
    }

    public override void OnMasterClientSwitched(NetPlayer newMasterClient)
    {
        int previous = lastHostSlot;
        lastHostSlot = newMasterClient != null ? newMasterClient.ActorNumber : -1;
        AuthorityProps.Rebase(previous);              // 방장이 되었으면 지금 상태로 새로 받고, 아니면 비운다
    }
}
```

### P4. `Core/AuthorityProps.cs` — 창구는 그대로, 내부만 장부에 맡김

```csharp
public static class AuthorityProps
{
    // private static readonly Dictionary<string, object> room = …;   (예전 필드들은 주석으로 남김)
    // Request1127 4부: 기댓값은 임기를 아는 장부가 갖는다 — 방식(Photon·Steam·Local)과 무관
    private static readonly AuthorityLedger ledger = new AuthorityLedger(new NetAuthorityView(), () => Time.realtimeSinceStartup);

    public static int PreviousMaster => ledger.PreviousMaster;
    public static bool InGrace => ledger.InGrace;

    public static void SetRoom(NetProps props)
    {
        if (props == null || props.Count == 0 || !RoomState.IsInRoom()) return;
        if (!Net.Session.IsHost) { Debug.LogWarning("[AuthorityProps] SetRoom ignored: not the master client."); return; }
        foreach (KeyValuePair<string, object> e in props)
            if (NetKeys.IsMasterKey(e.Key, NetKeys.Target.Room)) { ledger.RecordRoom(e.Key, e.Value); Remember(e.Key, e.Value); }
        Net.State.SetRoom(props);
    }

    // public static void Adopt(int previousMaster) { room.Clear(); … }   → 아래 Rebase로
    public static void Adopt(int previousMaster) => Rebase(previousMaster);          // 예전 이름(RoomPropertyGuard·시험 호환)
    public static void Rebase(int previousMaster) { recent.Clear(); ledger.Rebase(new NetAuthorityView().Term, previousMaster); }
    public static void Clear() { recent.Clear(); ledger.Clear(); }

    public static bool TryGetExpectedRoom(string key, out object value) => ledger.TryGetRoom(key, out value);
    public static object ExpectedRoom(string key) => ledger.TryGetRoom(key, out object v) ? v : null;
    public static object ExpectedPlayer(int actor, string key) => ledger.TryGetPlayer(actor, key, out object v) ? v : null;
    public static void AcceptRoom(string key, object value) => ledger.RecordRoom(key, value);
    public static void AcceptPlayer(int actor, string key, object value) => ledger.RecordPlayer(actor, key, value);
    // … SetPlayer·WasRecent·Remember는 그대로(장부 기록만 ledger.RecordPlayer로)
}
```

### P5. `Core/RoomPropertyGuard.cs` — Photon 감시만 남김

```csharp
public override void OnJoinedRoom()
{
    lastRoomWriter.Clear();
    lastSelfValue.Clear();
    currentMaster = Net.Session.HostSlot();
    // if (Net.Session.IsHost) AuthorityProps.Adopt(-1);   // Request1127 4부: 장부 수명은 AuthorityLifecycle(세 방식 공통)이 맡는다
}

public override void OnLeftRoom()
{
    lastRoomWriter.Clear();
    lastSelfValue.Clear();
    // AuthorityProps.Clear();
    currentMaster = previousMaster = -1;
}

public override void OnMasterClientSwitched(Player newMasterClient)
{
    previousMaster = currentMaster;
    currentMaster = newMasterClient != null ? newMasterClient.ActorNumber : -1;
    switchedAt = Time.realtimeSinceStartup;
    // if (Net.Session.IsHost) AuthorityProps.Adopt(previousMaster);
}
```

### P6. `Monster/MonsterRoster.cs` — 바꾸지 않아도 되지만 의도를 주석으로

`Current()`는 `AuthorityProps.TryGetExpectedRoom`을 쓴다. 이제 장부가 "방장이고 같은 임기일 때만" 값을 주므로 그대로 둔다. 주석만 고친다: "방장 기준 현재 괴물 목록: (이번 임기에) 마지막으로 보낸 값 → 없으면 방 캐시".

## 34. 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| T0 | 백업(`Temp/r1127_backup/`), Play 중이 아닐 때만 올림 | ✅ |
| T1 | `AuthorityLedger`·`AuthorityTerm`·`IAuthorityView` (P1) | ✅ |
| T2 | `NetAuthorityView` (P2) · `AuthorityLifecycle` (P3) | ✅ |
| T3 | `AuthorityProps` 위임 (P4) · `RoomPropertyGuard` Adopt/Clear 주석 처리 (P5) · `MonsterRoster` 주석 (P6) | ✅ |
| T4 | EditMode 시험 · 컴파일(개발·출시 정의) · Console | ✅ |
| T5 | Play Mode: Local(방장 교체 재현) · Photon(예전과 같은지) · Steam(방 만들기·나가기 뒤 새 방) | ✅ |
| T6 | 문서·두 PC 체크리스트 | ✅ |

## 35. 시험

**EditMode (`AuthorityLedgerTests` — 가짜 `IAuthorityView`)**
1. 이번 로그 재현: 방장(임기 A)으로 `MonsterActorNumbers=[2]` 기록 → 방장이 남에게(임기 B) → 방 상태에서 괴물 목록 지움 → 다시 나에게(임기 C) → `TryGetRoom` 결과는 **방 상태의 빈 목록**(옛 `[2]` 아님).
2. 방장이 아니면 `TryGetRoom`은 항상 false(→ `MonsterRoster.Current()`는 방 캐시).
3. 방 나감 → 새 방의 방장(같은 ID, 세대만 다름) → 이전 방 값 없음.
4. 알림 순서 무관: `Rebase`를 부르지 않고 임기만 바꿔도 `TryGetRoom`이 먼저 맞춘다(안전망).
5. 같은 임기 안에서 쓴 값은 그대로 읽힌다(서버 응답 전 이어서 계산 — 예전 동작 유지, F-03·F-04).
6. 유예: 방장이 된 직후 `GraceSeconds` 동안 `InGrace` 참, 방장이 아니면 거짓.
- 기존 시험(`Audit11Tests`·`Request1031Tests`·감싸는 층 시험·`MonsterRoster` 시험)이 그대로 통과해야 한다.

**Play Mode (에디터 1대)**
- **Local**: 대기실에서 같은 허브에 가짜 두 번째 참가자를 붙인다(`new LocalBackend(hub).JoinRoom`). 그다음 다음 순서로 진행하고, 마지막 단계에서 방장 화면의 `MonsterRoster.Current()`가 빈 목록인지, 가마솥 지원이 받아들여지는지 확인한다(`sent` 로그가 사라짐).
  1. 내가 술래 확정 → 방장을 넘김
  2. 상대가 괴물 목록을 지움
  3. 방장을 다시 받음
- **Photon(오프라인)**: 판 시작 → 대기실 복귀 → 다음 판 시작이 예전과 같은지. Console 0.
- **Steam**: 방 만들기 → 나가기 → 새 방 만들기 → 가마솥 → 시작 버튼 켜짐.

**두 PC 체크리스트(사용자)**: 방 주인이 술래인 판을 끝내고 대기실로 돌아온다 → 같은 사람 또는 다른 사람이 가마솥에 들어간다 → 술래 확정·시작 버튼 켜짐. 방을 나갔다가 새 방을 만들어도 같다.

## 36. 위험과 대처
- **판 시작 직후 방장 화면이 빈 값을 읽는 문제(§108 L3)**가 다시 생길 수 있는가 → 같은 임기 안의 기록은 그대로 쓰므로 생기지 않는다. 시험 5로 확인한다.
- **Photon 감시**는 `PreviousMaster`·`InGrace`를 계속 쓴다 → 장부가 같은 값을 제공한다. 장부 수명은 `AuthorityLifecycle`이 맡으니 Photon에서도 Adopt가 한 번씩 일어난다(전에는 RoomPropertyGuard가 하던 것). Photon Play Mode로 확인한다.
- **알림 순서**(다른 컴포넌트가 방장 교체 알림에서 먼저 `MonsterRoster.Current()`를 읽는 경우) → `EnsureTerm` 안전망으로 막는다.

## 37. 진행 기록 (2026-11-27)

### 구현
- 새 파일:
  - `Core/AuthorityLedger.cs`: `AuthorityTerm`·`IAuthorityView`·`AuthorityLedger`
  - `Core/NetAuthorityView.cs`
  - `Core/AuthorityLifecycle.cs`: `NetBehaviour` 상속, 씬과 무관하게 상주
  - `Assets/Editor/Tests/AuthorityLedgerTests.cs`: 시험 8개
- 바꾼 파일:
  - `Core/AuthorityProps.cs`: 공개 이름·서명은 그대로 두고 안쪽 사전을 장부에 맡겼다. 예전 `Adopt/Clear` 본문은 주석으로 남겼다.
  - `Core/RoomPropertyGuard.cs`: Adopt·Clear 호출 3줄만 주석 처리했다. Photon 감시 기능은 그대로다.
  - `Monster/MonsterRoster.cs`: 주석만 바꿨다.
- 구현하며 정한 것:
  1. **방장 복제 저장소(Steam·Local)에서는 기댓값을 읽지 않는다.** `IAuthorityView.HostCopyIsAuthoritative` = `Net.State is ReplicatedState`.
     - 이 방식은 방장이 쓴 값이 방장 사본에 즉시 들어간다(`ReplicatedState.SetRoom` → `Apply`). 그래서 "서버 응답 전 값"이 존재하지 않는다.
     - 덕분에 장부의 임기 관리와 별개로 **옛 기댓값이 끼어들 길 자체가 없다**(이중 안전).
     - Photon은 서버를 돌아오는 방식이라 예전처럼 기댓값을 쓴다(F-03·F-04, §108 L3 유지).
  2. 임기의 방장 값은 64비트 ID 대신 **방장 자리 번호**를 쓴다. `PlayerId.Raw`는 감싸는 층 내부 전용이라 게임 코드에서 읽을 수 없고, 자리 번호는 한 방 안에서 겹치지 않는다. 방 세대 번호로 방끼리 구분한다.

### 검증
- **컴파일**: 개발 정의 오류 0. 출시 정의(`NET_PHOTON` 뺌)도 오류 0이었다(`TagOfChaos.Net.Photon` 제외 확인). 정의는 되돌린 뒤 다시 컴파일했다.
- **EditMode**:
  - 새 `AuthorityLedgerTests` 8개를 포함해 관련 묶음 117개 통과.
  - **전체 764개 중 762개 통과.** 실패 2개는 이번 변경과 무관한 에셋 시험이다.
    - `Request1107Tests.Settings_HaveModelClipsAndSlimeCharacter`: 설정값이 30%가 아니라 1.0
    - `Request1122Tests.BakeryPaint_IsTheChosen55sTwinRestCascadeHarp`: 음악 길이가 55초가 아니라 56.16초
- **Play Mode, Local과 Steam(같은 시나리오)**: 방을 만들고 정원을 인원 수로 맞춘 뒤 진행했다(정원이 덜 차면 `MonsterAssignmentAuthority`가 괴물 지정을 바로 초기화한다 — 정상 동작).
  1. 방장이 장부를 거쳐 괴물 `[나]`를 썼다 → `roster=[1]`.
  2. 방 사본만 빈 목록으로 바꿨다(다른 PC의 정리가 도착한 상황) → **`roster=[]`, 가마솥 지원 가능.** 예전 코드라면 장부의 옛 `[1]`을 계속 돌려줬을 상황이다.
  3. 다시 `[나]`를 쓰고 방을 나간 뒤 새 방을 만들었다 → 임기 `1/1 → 3/1`, **`roster=[]`** — 이전 방 값이 남지 않았다.
  - Console 오류·경고 0. Local에서는 에디터 저속 안내 `MasterFrame`이 있었는데, 원래부터 있던 것이다.
- **Play Mode, Photon(오프라인 CandyForest, 술래로 판 진행)**:
  - 결과 단계까지 진행됐다.
  - 장부가 기댓값을 그대로 제공했다(`expectedPrepare=True`, 서버 응답 전 이어서 계산 유지).
  - 장부 수명 갱신이 `AuthorityLifecycle`로 1번 일어났다.
  - 감시가 되돌린 값 0개, Console 0.
- **처음 시도한 Local 재현이 실패한 이유**: 같은 허브에 가짜 두 번째 참가자를 붙여 방장을 넘겼다 받는 방식이었는데, 그 가짜 참가자는 게임 컴포넌트 없이 상태만 가진 백엔드라 공유 상태를 제대로 받지 못했다. 그래서 위의 직접 검증으로 바꿨다. 실제 두 사람 사이의 넘김은 두 PC 시험에서 확인한다.

### 두 PC 체크리스트 (사용자)
1. 방 주인이 가마솥으로 술래가 된다 → 판을 끝내고 대기실로 돌아온다 → 같은 사람 또는 다른 사람이 가마솥에 들어간다 → **술래가 확정되고 시작 버튼이 켜지는지**.
2. 로그에 `[RoomSync] … sent [..]`가 보이지 않아야 한다. Steam에서는 더 이상 기댓값을 쓰지 않는다.
3. 방을 나갔다가 새 방을 만들어도 가마솥과 시작이 정상인지.


---

# 5부 — 맵 도착 인원이 실제보다 적게 보임: 술래가 된 방 주인 화면 "다른 참가자를 기다리는 중 (0/2)" (2026-11-27)

> 상태: **✅ 구현 완료 (2026-11-27, D안 포함)** — 진행 기록 §48. 두 PC 확인만 남음.

## 40. 현상

- **2명, Steam**:
  - 판이 끝나고 대기실로 돌아왔다. 방 주인(에디터)이 술래가 되어 맵(GingerbreadVillage)으로 옮겨 갔다.
  - 에디터에는 `다른 참가자를 기다리는 중 (0/2)`가 떴다. 자기는 이미 맵에 있으니 `1/2`가 맞다.
  - 다른 PC(느린 PC)는 `1/2`로 정상이었다.
- 올려 준 Player.log에는 시작·종료 줄만 있어 단서가 없었다. 그래서 코드만으로 추적했다.
- **사용자 질문 — 4명이면?**:
  - 진행 방장이 아직 로딩 중이고 나머지 3명(술래 포함)이 맵에 들어온 상황이다.
  - 지금 코드로는 3명 모두 **0/4**를 본다(§42).
  - 사용자 결정: 실제 값 **3/4**까지 보이게 한다(**D안**).

## 41. 코드 추적 (실제 코드)

**① 문구를 띄우는 곳** — `UI/LoadingOverlay.cs`의 `TryCountArrivals`. 방 안 모든 사람의 `LoadedScene`을 **공유 상태(Net.State)에서만** 읽는다. 나 자신도 마찬가지다.

```csharp
// UI/LoadingOverlay.cs (지금)
foreach (NetPlayer p in NetPlayer.All)
{
    total++;
    if (RoomState.LoadedScene(p) == map) arrived++;   // = Net.State.TryGetPlayer(id, NetKeys.LoadedScene)
}
```

**② `LoadedScene`을 쓰는 곳** — `Core/RoomSceneFollower.cs`의 `PublishLoadedScene`. 0.25초마다 `Net.State.SetPlayer(me, LoadedScene=지금 씬)`을 부른다.

**③ 공유 상태가 쓰기를 처리하는 방식** — `Net/Core/ReplicatedState.cs` (Steam·Local):

```csharp
public void SetPlayer(PlayerId player, NetProps values)
{
    if (net.IsHost) { Broadcast(...); Apply(false, player, values); }   // 방장: 내 사본에 바로 들어간다
    else SendWriteRequest(KindPlayer, player, values);                    // 클라이언트: 방장에게 요청만 보낸다
}
```

클라이언트의 값은 방장이 처리해 모두에게 돌려보낸 뒤에야 누구의 사본에든 들어간다. 자기 사본도 마찬가지다.

**④ 방장은 씬을 불러오는 동안 받은 메시지를 모두 보류한다** — `Net/Core/ISceneSync.cs` (ReplicatedSceneSync):

```csharp
net.Holding = true;    // 145줄: 새 씬의 개체가 생기기 전에 온 메시지를 보류
...
net.Holding = false;   // 156줄: 새 씬이 열렸다 — 보류한 메시지를 순서대로 푼다
```

`NetBackendBase.Receive`는 `holding`인 동안 받은 패킷을 `held`에 쌓았다가 로드가 끝나면 순서대로 처리한다. 버리지는 않는다.

**⑤ 술래가 된 방 주인은 방장(진행 담당)이 아니다** — `Monster/MasterClientPolicy.cs`의 `EarliestNonMonsterHostPolicy`는 방장을 "괴물이 아닌 사람 중 가장 먼저 들어온 사람"으로 맞춘다. 2명이면 술래가 된 에디터 대신 다른 PC가 방장이 된다. Tab 목록의 방장 표시(방을 만든 사람, 2부 §10)와는 다른 개념이다.

**⑥ Steam은 참가자끼리 직접 보낼 수 있다** — `SteamBackend.SendRaw`의 `Others`는 로비 멤버 한 명 한 명에게 `SendTo`로 보낸다. 받는 쪽은 `membership.AcceptsFrom(sender)`로 로비 밖 사람을 거른다. 음성(`SteamVoiceService`)이 이미 클라이언트 → 모두로 이렇게 보낸다. 방장을 거치지 않는 길이 있다는 뜻이다.

## 42. 근본 원인

1. 에디터는 술래라 **클라이언트**가 되었다. 진행 방장은 느린 PC다.
2. 에디터가 먼저 맵에 들어와 `LoadedScene=맵` **쓰기 요청**을 방장에게 보낸다.
3. 방장은 아직 맵을 불러오는 중이라 메시지를 **보류**한다(④). 그래서 에디터의 값이 아무 사본에도 들어가지 않는다.
4. 에디터 화면은 공유 상태만 세므로 나 0, 상대 0 → **0/2**.
5. 방장은 자기 쓰기가 바로 들어가서(③) **1/2**를 본다. 보류가 풀리면 에디터 요청도 처리되어 2/2가 되고 문구가 사라진다.

**4명일 때**: 먼저 들어온 3명의 요청이 모두 방장에게 보류된다. 방장도 아직 로드 중이라 자기 도착을 쓰지 않는다. 그래서 3명 모두 **0/4**다. 방장 로드가 끝나면 4/4가 되며 문구가 바로 사라지므로, 중간 숫자는 거의 보이지 않는다.

**결론**:
- 원인은 PC 성능이 아니라 **"진행 방장인가, 클라이언트인가"**와 **"도착 소식이 방장을 거쳐야만 퍼진다"**는 구조다.
- 지금까지는 방 주인 = 방장이었고 느린 PC가 늘 마지막에 도착해서 드러나지 않았다.
- **화면 표시만 틀린다.** 준비 시간 시작(`RoomLifecycleWatcher.StartPrepareWhenEveryoneArrives`)은 방장이 방장 사본으로 판단하므로 진행 시점은 영향을 받지 않는다.

**Photon과 비교**:
- Photon은 방 속성 서버가 따로 있어 방장의 로드와 상관없이 왕복 지연 안에 모두에게 돌아온다. 그래서 같은 상황에서 3/4가 나온다.
- 출시 빌드는 Steam이라 플레이어는 늘 틀린 숫자를 보게 된다.

| 상황 | 지금 | 원안(나만 고침) | **D안 포함** |
|---|---|---|---|
| 2명, 방장 로딩 중, 나(클라이언트) 도착 — Steam·Local | 0/2 | 1/2 | **1/2** |
| 4명, 방장 로딩 중, 3명 도착 — Steam·Local | 0/4 | 1/4 | **3/4** |
| 같은 상황 — Photon | 3/4 | 3/4 | **3/4** (바뀌지 않음) |

## 43. 설계 — 객체지향 4특성 · 스위치 고려

**원칙**:
1. **나**는 내 화면의 사실로 센다.
2. **다른 사람**은 그 사람이 나에게 직접 보낸 **도착 알림(D안)**이 있으면 그것으로, 없으면 공유 상태로 센다.
3. 방장이 내리는 판단(준비 시간 시작·괴물 도착 확인·시작 조건)은 지금처럼 **확인된 값(방장 사본)**만 쓴다.
4. 도착 알림은 **화면 표시 전용**이다. 권한 판단에는 절대 쓰지 않는다.

**구성**:

| 부품 | 역할 |
|---|---|
| `ArrivalCensus` (순수 C#) | 세는 규칙 하나: `내 사실 → 직접 알림 → 공유 상태` 순서 |
| `IArrivalView` / `NetArrivalView` | 세는 데 필요한 값의 창구(자리·내 자리·내 사실·알림·공유 상태) |
| `RoomSceneFollower.LocalSettledScene()` | "내가 이 씬에 다 들어왔다"의 유일한 규칙. 알리기·세기가 같이 쓴다 |
| `IArrivalHints` | 직접 알림 창구: `Announce` / `TryGet` / `Forget` / `Reset` |
| `PeerArrivalHints : MessageHandler<ArrivalHintMessage>, IArrivalHints` | Steam·Local: 참가자끼리 직접 보내고 받는다 |
| `NoArrivalHints : IArrivalHints` | Photon: 아무것도 안 한다(널 객체). 서버 상태가 이미 정확하다 |
| `ArrivalHintTable` (순수 C#) | 받은 알림 표(자리 → 씬). 보낸 사람 자기 자리만 적는다 |
| `ArrivalHintService : NetBehaviour` | 방식에 맞는 구현을 고르고, 메시지 처리기를 붙이고, 입장·퇴장 때 표를 비운다 |
| `NetCapabilities.ServerHeldState` | "공유 상태를 서버가 들고 있다(Photon)". 구체 타입 검사 대신 이 능력으로 고른다 |

| 특성 | 적용 |
|---|---|
| **캡슐화** | "내가 들어왔나"는 `LocalSettledScene()` 한 곳에 둔다. "누구를 어떻게 세나"는 `ArrivalCensus` 한 곳에 둔다. "알림을 믿을 조건(자기 자리·길이·로컬 아님)"은 `PeerArrivalHints.Accept` 한 곳에 둔다. 표(`ArrivalHintTable`)는 밖에서 직접 고칠 수 없다. |
| **추상화** | 세는 쪽은 `IArrivalView`만 안다. 알리는 쪽은 `IArrivalHints.Announce`만 안다. Photon 서버인지 Steam P2P인지 모른다. |
| **상속** | `PeerArrivalHints`는 기존 `MessageHandler<T>`를 상속한다(템플릿 메서드: 읽기는 부모, `Accept`·`OnMessage`는 하위). `ArrivalHintService`는 `NetBehaviour`를 상속한다(입장·퇴장 알림). |
| **다형성** | `PeerArrivalHints` / `NoArrivalHints`가 같은 `IArrivalHints` 자리에 들어간다. 시험에서는 `FakeArrivalView`·가짜 메신저가 실제와 같은 호출로 동작한다. |

**스위치 (Photon ↔ Steam ↔ Local)**:
- `ArrivalHintService`가 `Net.Session.Capabilities`를 보고 고른다.
  - `ServerHeldState`가 있으면(Photon) → `NoArrivalHints`.
  - 없으면(Steam·Local) → `PeerArrivalHints`.
- 방식이 바뀌면(`Net.Backend` 교체) 다시 고르고 처리기를 새 메신저에 붙인다(`NetSync.Attach`와 같은 방식).
- 세는 쪽·알리는 쪽 코드는 방식과 무관하게 같다.

**보안 (조작된 클라이언트)**:
- 알림에는 **씬 이름만** 담는다. 누구의 도착인지는 전송 계층이 확인한 보낸 사람(`MessageContext.From`: Steam 인증 ID)으로 정한다. 그래서 남의 도착을 대신 알릴 수 없다.
- 길이 제한(64자)을 둔다. 자기 메시지(`IsLocal`)와 자리를 모르는 사람은 버린다.
- 거짓 알림이 할 수 있는 일은 **기다림 문구의 숫자**를 바꾸는 것뿐이다. 준비 시간·시작·괴물 판정은 방장 사본만 본다.

**최적화**:
- 알림은 **사람마다 씬이 바뀔 때 한 번**만 보낸다(몇 바이트, 신뢰 채널). 같은 씬은 다시 보내지 않는다.
- 새 사람이 들어오면 한 번 더 보낸다.
- 표는 `Dictionary<int, string>`(인원 수만큼)이다.
- 세기는 지금 주기 그대로(0.25초, 준비 단계·맵에서만)이고, 할당 없는 `readonly struct ArrivalCount`를 쓴다.
- 매 프레임 추가 일은 메신저 참조 비교 하나뿐이다.

**고르지 않은 안**:
- **B. `ReplicatedState` 낙관적 쓰기** — 모든 본인 키 읽기의 의미가 바뀌고, "사본에 들어올 때까지 다시 보냄"이 멈춘다.
- **C. 방장이 로드 중에도 쓰기 요청만 먼저 처리** — 보류의 목적(메시지 순서 보장)을 깬다.
- **E. "방장을 기다리는 중" 문구** — 싸지만 숫자를 보여 주지 못한다. 사용자가 D를 골랐다.

## 44. 코드 스니펫

### Q1. `Core/ArrivalCensus.cs` (새 파일 — 순수 C#)

```csharp
using System.Collections.Generic;

// 맵 도착 인원 세기(Request1127 5부). 나 = 내 화면의 사실, 다른 사람 = 그 사람이 직접 보낸 도착 알림 → 없으면 공유 상태(LoadedScene).
// Steam·Local에서 LoadedScene은 방장이 처리해야 퍼지는데, 방장이 로드 중이면 보류된다(0/2·0/4로 보였다).
public interface IArrivalView
{
    IEnumerable<int> Slots { get; }    // 방 안 자리 번호
    int LocalSlot { get; }             // 내 자리 번호
    string LocalSettledScene { get; }  // 내가 다 들어와 알릴 수 있는 씬(아직 로드·보류 중이면 null)
    string HintOf(int slot);           // 그 사람이 직접 알린 씬(없으면 null) — 화면 표시 전용
    string LoadedSceneOf(int slot);    // 공유 상태에 적힌 씬(없으면 null)
}

public readonly struct ArrivalCount
{
    public readonly int Arrived;
    public readonly int Total;

    public ArrivalCount(int arrived, int total)
    {
        Arrived = arrived;
        Total = total;
    }

    public bool Everyone => Arrived >= Total;
}

public static class ArrivalCensus
{
    public static ArrivalCount Count(IArrivalView view, string map)
    {
        int arrived = 0, total = 0;
        int local = view.LocalSlot;
        string mine = view.LocalSettledScene; // 한 번만 읽는다
        foreach (int slot in view.Slots)
        {
            total++;
            if (SceneOf(view, slot, local, mine) == map) arrived++;
        }
        return new ArrivalCount(arrived, total);
    }

    // 가장 최신일 가능성이 높은 것부터: 내 사실 → 직접 알림 → 공유 상태
    private static string SceneOf(IArrivalView view, int slot, int local, string mine)
    {
        if (slot == local && mine != null) return mine;
        return view.HintOf(slot) ?? view.LoadedSceneOf(slot);
    }
}
```

### Q2. `Core/NetArrivalView.cs` (새 파일 — 실제 구현, 세 방식 공통)

```csharp
using System.Collections.Generic;
using TagOfChaos.Networking;

public sealed class NetArrivalView : IArrivalView
{
    public static readonly NetArrivalView Instance = new NetArrivalView();

    private NetArrivalView() { }

    public IEnumerable<int> Slots => NetPlayer.Slots;
    public int LocalSlot => Net.Session.LocalSlot();
    public string LocalSettledScene => RoomSceneFollower.LocalSettledScene();
    public string HintOf(int slot) => ArrivalHintService.Hints.TryGet(slot, out string scene) ? scene : null;

    public string LoadedSceneOf(int slot) =>
        Net.State.TryGetPlayer(Net.Session.FromSlot(slot), NetKeys.LoadedScene, out object v) ? v as string : null;
}
```

### Q3. `Core/RoomSceneFollower.cs` — 규칙을 한 곳으로 + 도착 알림 보내기

```csharp
// 내가 "이 씬에 다 들어왔다"고 알릴 수 있으면 그 씬 이름, 아니면 null.
// 알리기(PublishLoadedScene·도착 알림)와 세기(ArrivalCensus)가 같은 규칙을 쓴다(Request1127 5부).
public static string LocalSettledScene()
{
    if (!RoomState.IsInRoom() || IsPunLoading || Net.Scenes.MessagesPaused) return null;
    if (RoundStartGate.Waiting()) return null; // §108 L2 판 시작 값이 아직이면 들어왔다고 보지 않는다
    return SceneManager.GetActiveScene().name;
}

private void PublishLoadedScene(float now, bool loading)
{
    // if (loading) return;
    // if (RoundStartGate.Waiting()) return;   // §108 L2 — LocalSettledScene으로 옮겼다(Request1127 5부)
    string active = LocalSettledScene();
    if (active == null) return;
    ArrivalHintService.Hints.Announce(active); // D안: 다른 참가자에게 직접(씬이 바뀔 때 한 번 — 안에서 거른다)
    PlayerId me = Net.Session.Local; // §115 S5: 예전 PhotonNetwork.LocalPlayer
    // string active = SceneManager.GetActiveScene().name;
    if (Net.State.TryGetPlayer(me, NetKeys.LoadedScene, out object v) && v as string == active) return;
    if (publishedScene == active && now - publishedAt < RepublishSeconds) return;

    publishedScene = active;
    publishedAt = now;
    Net.State.SetPlayer(me, new NetProps { { NetKeys.LoadedScene, active } });
}
```

`Update`는 이미 `MessagesPaused`이면 여기까지 오지 않고, `loading` = `IsPunLoading`이다. 그래서 **공유 상태 쓰기 동작은 바뀌지 않는다.**

### Q4. `UI/LoadingOverlay.cs` — 세기만 교체

```csharp
    if (Time.timeSinceLevelLoad >= RoomLifecycleWatcher.MaxArrivalWait) return false;
    // foreach (NetPlayer p in NetPlayer.All)
    // {
    //     total++;
    //     if (RoomState.LoadedScene(p) == map) arrived++;
    // }
    ArrivalCount count = ArrivalCensus.Count(NetArrivalView.Instance, map); // Request1127 5부
    arrived = count.Arrived;
    total = count.Total;
    return true;
```

### Q5. `Net/Core/NetTypes.cs` · `Net/Photon/PhotonBackend.cs` — 능력 하나 추가

```csharp
// NetTypes.cs — NetCapabilities
ServerHeldState = 1 << 5,        // 공유 상태를 서버가 들고 있다(Photon) — 방장이 로드 중이어도 다른 사람의 값이 바로 퍼진다(Request1127 5부)

// PhotonBackend.cs
public override NetCapabilities Capabilities =>
    NetCapabilities.RegionSelect | NetCapabilities.MultiWindowSameAccount | NetCapabilities.ServerTimestamp | NetCapabilities.HostReclaim
    | NetCapabilities.ServerHeldState; // Request1127 5부
```

Steam(`FriendInvite`)·Local(`MultiWindowSameAccount`)에는 넣지 않는다.

### Q6. `Core/NetEventCodes.cs` — 코드 추가

```csharp
public const byte ArrivalHint = 21; // Request1127 5부 — 참가자끼리 직접 보내는 "나 이 씬에 들어왔다"(씬 이름, 화면 표시 전용 — 권한 판단에 쓰지 않는다)
```

비어 있는 다음 번호는 21이다(1·3·4·13은 옛 빌드와 섞이지 않게 비워 둔 번호, 199·200 이상은 감싸는 층 몫). 옛 빌드는 버전 필터로 같은 방에 들어오지 못한다.

### Q7. `Core/ArrivalHints.cs` (새 파일 — 메시지·표·두 구현)

> 구현 메모(§48): 실제 코드는 표를 **자리 번호가 아니라 보낸 사람 ID(`PlayerId`)**로 적는다. 그래서 `toSlot` 인자가 없고, `TryGet`·`Forget`도 `PlayerId`를 받는다. 나간 사람의 자리 번호는 나간 뒤 다시 찾을 수 없을 수 있기 때문이다. `NetArrivalView.HintOf(slot)`가 `Net.Session.FromSlot(slot)`으로 바꿔 묻는다.

```csharp
using System;
using System.Collections.Generic;
using TagOfChaos.Networking;

// 도착 알림 메시지 — 씬 이름만. 누구의 도착인지는 받는 쪽이 전송 계층의 보낸 사람(From)으로 정한다.
public struct ArrivalHintMessage : INetMessage
{
    public const int MaxSceneLength = 64;
    public string Scene;

    public byte Code => NetEventCodes.ArrivalHint;
    public void Write(NetWriter writer) => writer.WriteString(Scene ?? string.Empty);
    public void Read(NetReader reader) => Scene = reader.ReadString();
}

// 받은 알림 표(자리 → 씬)
public sealed class ArrivalHintTable
{
    private readonly Dictionary<int, string> scenes = new Dictionary<int, string>();

    public int Count => scenes.Count;
    public void Record(int slot, string scene) => scenes[slot] = scene;
    public bool TryGet(int slot, out string scene) => scenes.TryGetValue(slot, out scene);
    public void Forget(int slot) => scenes.Remove(slot);
    public void Clear() => scenes.Clear();
}

public interface IArrivalHints
{
    void Announce(string scene);                // 내 도착을 다른 참가자에게(같은 씬은 한 번만)
    bool TryGet(int slot, out string scene);    // 그 사람이 직접 알린 씬
    void Forget(int slot);                      // 그 사람이 방을 나갔다
    void Reset();                               // 방에 들어오거나 나갔다 / 새 사람이 들어와 다시 알려야 한다
}

// Photon: 서버 상태가 이미 정확하다 — 아무것도 하지 않는다(널 객체)
public sealed class NoArrivalHints : IArrivalHints
{
    public static readonly NoArrivalHints Instance = new NoArrivalHints();

    private NoArrivalHints() { }

    public void Announce(string scene) { }
    public bool TryGet(int slot, out string scene) { scene = null; return false; }
    public void Forget(int slot) { }
    public void Reset() { }
}

// Steam·Local: 방장을 거치지 않고 참가자끼리 직접(방장이 로드 중이라 보류해도 이미 들어온 사람끼리는 보인다)
public sealed class PeerArrivalHints : MessageHandler<ArrivalHintMessage>, IArrivalHints
{
    private readonly INetMessenger messenger;
    private readonly Func<PlayerId, int> toSlot;
    private readonly ArrivalHintTable table = new ArrivalHintTable();
    private string announced;

    public PeerArrivalHints(INetMessenger messenger, Func<PlayerId, int> toSlot)
    {
        this.messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
        this.toSlot = toSlot ?? throw new ArgumentNullException(nameof(toSlot));
    }

    public INetMessenger Messenger => messenger;
    public int Known => table.Count; // 시험·로그용

    public void Announce(string scene)
    {
        if (string.IsNullOrEmpty(scene) || scene == announced) return;
        announced = scene;
        messenger.Send(NetTarget.Others, new ArrivalHintMessage { Scene = scene });
    }

    public bool TryGet(int slot, out string scene) => table.TryGet(slot, out scene);
    public void Forget(int slot) => table.Forget(slot);

    public void Reset()
    {
        table.Clear();
        announced = null; // 다음 알리기 때 다시 보낸다(새로 들어온 사람도 받는다)
    }

    // 믿을 조건 한 곳: 남이 보냈고, 자리를 알고, 씬 이름이 정상 길이
    protected override bool Accept(in MessageContext context, in ArrivalHintMessage message) =>
        !context.IsLocal && context.From.IsValid && toSlot(context.From) > 0
        && !string.IsNullOrEmpty(message.Scene) && message.Scene.Length <= ArrivalHintMessage.MaxSceneLength;

    protected override void OnMessage(in MessageContext context, in ArrivalHintMessage message) =>
        table.Record(toSlot(context.From), message.Scene); // 보낸 사람 자기 자리만 — 남의 도착은 적을 수 없다
}
```

새 사람이 들어왔을 때 `Reset`은 표까지 비운다. 그러면 남은 사람들의 알림도 다시 와야 하는데, 각자의 `announced`도 같은 이벤트에서 비워지므로 다음 0.25초 주기에 모두 다시 보낸다. 표가 비는 그 짧은 동안은 공유 상태로 센다(그때는 방장이 로드 중이 아니라 정확하다).

### Q8. `Core/ArrivalHintService.cs` (새 파일 — 방식 고르기·처리기 붙이기·수명)

```csharp
using TagOfChaos.Networking;
using UnityEngine;

// 도착 알림의 수명(Request1127 5부). 방식에 맞는 구현을 고르고(능력 ServerHeldState), 메시지 처리기를 지금 메신저에 붙이고,
// 방에 들어오거나 나가거나 누가 들어오면 다시 알리게 한다. 씬과 무관하게 남는다(AuthorityLifecycle과 같은 방식).
public sealed class ArrivalHintService : NetBehaviour
{
    private static ArrivalHintService instance;
    private static IArrivalHints hints = NoArrivalHints.Instance;
    private INetBackend boundBackend;

    public static IArrivalHints Hints => hints;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(ArrivalHintService));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ArrivalHintService>();
    }

    public static IArrivalHints Create(NetCapabilities capabilities, INetMessenger messenger, System.Func<PlayerId, int> toSlot) =>
        (capabilities & NetCapabilities.ServerHeldState) != 0 ? (IArrivalHints)NoArrivalHints.Instance : new PeerArrivalHints(messenger, toSlot);

    public override void OnEnable()
    {
        base.OnEnable();
        Bind();
    }

    public override void OnDisable()
    {
        Unbind();
        base.OnDisable();
    }

    // 방식이 바뀌면(Net.Replace) 다시 붙는다 — 매 프레임 참조 비교 하나
    private void Update()
    {
        if (boundBackend == Net.Backend) return;
        OnDisable();
        OnEnable();
    }

    private void Bind()
    {
        boundBackend = Net.Backend;
        hints = Create(Net.Session.Capabilities, Net.Messages, id => Net.Session.ToSlot(id));
        if (hints is PeerArrivalHints peer) peer.Messenger.Register(NetEventCodes.ArrivalHint, peer);
    }

    private void Unbind()
    {
        if (hints is PeerArrivalHints peer) peer.Messenger.Unregister(NetEventCodes.ArrivalHint, peer);
        hints = NoArrivalHints.Instance;
        boundBackend = null;
    }

    public override void OnJoinedRoom() => hints.Reset();
    public override void OnLeftRoom() => hints.Reset();
    public override void OnPlayerEnteredRoom(NetPlayer newPlayer) => hints.Reset(); // 새 사람에게도 모두 다시 알린다
    public override void OnPlayerLeftRoom(NetPlayer otherPlayer)
    {
        if (otherPlayer != null) hints.Forget(otherPlayer.ActorNumber);
    }
}
```

### 바꾸지 않는 것 (의도)

- `RoomLifecycleWatcher`(준비 시간 시작·괴물 도착 확인)와 `GameLobbyController`(시작 조건)는 **방장 사본만** 본다. 도착 알림을 쓰지 않는다.
- `ReplicatedState`, `ISceneSync`의 보류, `HostMigration`은 그대로 둔다.

## 45. 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| U0 | 바꿀 파일 백업(`Temp/r1127_backup/part5/`) | ✅ |
| U1 | `ArrivalCensus.cs`·`NetArrivalView.cs` 추가(Q1·Q2) | ✅ |
| U2 | `RoomSceneFollower.LocalSettledScene()` + `PublishLoadedScene` 정리(Q3) | ✅ |
| U3 | `LoadingOverlay.TryCountArrivals` → `ArrivalCensus`(Q4) | ✅ |
| U4 | D안: `NetCapabilities.ServerHeldState` + Photon 선언(Q5), `NetEventCodes.ArrivalHint = 21`(Q6) | ✅ |
| U5 | D안: `ArrivalHints.cs`(Q7)·`ArrivalHintService.cs`(Q8) + `PublishLoadedScene`에서 `Announce` | ✅ |
| U6 | EditMode 시험 `ArrivalCensusTests`·`ArrivalHintTests` + 관련 기존 시험(Request1113Net·RoomSync·SceneEnterRoom·Net 백엔드) | ✅ |
| U7 | Play Mode 검증(§46 아래). 에디터 NetMode 설정은 끝나면 원래 값(steam)으로 되돌림 | ✅ |
| U8 | 릴리스 정의(NET_STEAM만) 컴파일 확인 + 이 문서 진행 기록 | ✅ |

## 46. 시험

### EditMode — `ArrivalCensusTests`

| 시험 | 상황 | 기대 |
|---|---|---|
| `ClientArrivedBeforeHost_CountsSelf` | 2명, 나=2 맵에 들어옴, 공유 상태 둘 다 대기실, 알림 없음 | **1/2** |
| `FourPlayers_HostLoading_ThreeArrived` | 나=2 맵, 3·4번 알림 = 맵, 공유 상태 전부 대기실, 1번(방장) 아무것도 없음 | **3/4** |
| `LocalStillLoading_UsesSharedValue` | 나는 아직 로드 중 | 공유 상태대로 |
| `HintWinsOverStaleShared` | 알림 = 대기실(돌아옴), 공유 상태 = 옛 맵 | 세지 않음 |
| `NoHint_FallsBackToShared` | 알림 없음, 공유 상태 = 맵 | 셈 (Photon·늦게 들어온 사람) |
| `ConfirmedSelf_NotCountedTwice` | 내 사실 = 맵, 공유 상태도 맵 | 한 번만 셈 |

### EditMode — `ArrivalHintTests` (가짜 메신저 — 보낸 수·받는 처리기를 기록)

| 시험 | 기대 |
|---|---|
| `Announce_SameSceneOnce` | 같은 씬 두 번 → 1번만 보냄. 다른 씬 → 다시 보냄. `Reset` 뒤 같은 씬 → 다시 보냄 |
| `Accept_OnlySenderOwnSlot` | `From`=3이 보낸 알림은 3번 자리에만 적힌다 |
| `Reject_LocalEmptyTooLongUnknown` | 자기 메시지·빈 이름·65자·자리 0 → 표에 안 들어감 |
| `Forget_And_Reset` | 나간 사람 지움, 방 이동 때 표 비움 |
| `Factory_ByCapability` | `ServerHeldState` → `NoArrivalHints`, 없으면 → `PeerArrivalHints` |
| `Capabilities_PhotonOnly` | `LocalBackend`에는 `ServerHeldState`가 없다 |

```csharp
[Test]
public void FourPlayers_HostLoading_ThreeArrived()   // 사용자 질문: 방장 로딩 중, 술래 포함 3명 도착
{
    var view = new FakeArrivalView { Local = 2, Settled = "Map" };
    view.SlotList.AddRange(new[] { 1, 2, 3, 4 });
    foreach (int s in view.SlotList) view.Shared[s] = "GameLobbyScene"; // 방장 보류로 아무도 확정되지 않음
    view.Hints[3] = "Map";
    view.Hints[4] = "Map";                                                // 직접 알림은 도착
    ArrivalCount c = ArrivalCensus.Count(view, "Map");
    Assert.AreEqual(3, c.Arrived);
    Assert.AreEqual(4, c.Total);
}
```

### Play Mode

1. **Local** (가짜 두 번째 참가자 = 같은 허브의 `LocalBackend`):
   - 맵 준비 단계에서 가짜 참가자가 `ArrivalHint("맵")`을 보낸다.
   - 내 표에 그 자리가 적히고 `ArrivalCensus`가 2/2로 세는지 본다.
   - 가짜 참가자가 나가면 표에서 지워지는지 본다.
   - 공유 상태 쓰기와 `LoadedScene` 알림은 그대로인지 본다.
   - (4부 §37에서 가짜 참가자는 공유 상태를 제대로 못 받았지만, 메시지 보내기는 된다.)
2. **Photon 오프라인**: `NoArrivalHints`가 골라지고, 기다림 문구·준비 시간·판 진행이 지금과 같은지 본다.
3. **Steam**: 혼자서는 판 시작 조건이 안 되므로 컴파일·구현 선택(`PeerArrivalHints`)만 확인한다. 실제 동작은 두 PC로 확인한다.
4. 모든 경우 Console 오류·경고 0.

## 47. 위험과 대처

- **판 시작 값 대기(`RoundStartGate.Waiting`) 중에는 들어왔다고 알리면 안 된다** → `LocalSettledScene` 규칙에 포함했다(Q3). 그때는 알림도 나가지 않는다.
- **옛 판의 알림이 남아 다음 판에 미리 셀 위험** → 대기실로 돌아오면 각자 `GameLobbyScene`을 알려 덮어쓴다. 방 입장·퇴장 때 표를 비운다. 알림이 없으면 공유 상태로 돌아간다.
- **알림이 공유 상태보다 늦게 오는 경우** → 같은 사람이 같은 때 보내므로 거의 없다. 생기더라도 다음 씬 변경이나 입장 때 바로잡히고, 화면 숫자만 잠깐 틀린다.
- **조작된 클라이언트** → 자기 자리만, 화면 표시만(§43 보안). 진행·권한에는 영향이 없다.
- **두 PC 체크리스트 (사용자)**:
  1. 2명: 방 주인이 술래가 되어 시작한다. 방 주인 화면이 **1/2**로 시작하고, 상대가 들어오면 문구가 사라지는지 본다.
  2. 3~4명(가능하면): 진행 방장 PC가 가장 늦게 들어올 때, 먼저 들어온 사람들이 **실제 도착 수**(예: 3/4)를 보는지 본다.
  3. 준비 시간이 모두 도착한 뒤에 시작되는지 본다(진행 시점 변화 없음).
  4. 판을 두 번 연속 같은 맵으로 해도 두 번째 판 시작 때 숫자가 미리 올라가 있지 않은지 본다.

## 48. 진행 기록 (2026-11-27)

### 구현 — ✅ U0~U8 완료

| 파일 | 내용 |
|---|---|
| `Core/ArrivalCensus.cs` (새) | `IArrivalView`·`ArrivalCount`(readonly struct)·`ArrivalCensus.Count` — 내 사실 → 직접 알림 → 공유 상태 |
| `Core/NetArrivalView.cs` (새) | 실제 창구(감싸는 층 + `ArrivalHintService.Hints`) |
| `Core/ArrivalHints.cs` (새) | `ArrivalHintMessage`(씬 이름, 64자 제한)·`ArrivalHintTable`·`IArrivalHints`·`NoArrivalHints`(Photon, 널 객체)·`PeerArrivalHints : MessageHandler<ArrivalHintMessage>`(Steam·Local) |
| `Core/ArrivalHintService.cs` (새) | `NetBehaviour` 상속, AfterSceneLoad·DontDestroyOnLoad. 능력으로 구현 선택(`Create`), 처리기 등록/해제, 방식 교체 시 다시 붙음, 입장·퇴장·새 사람 → `Reset`, 나간 사람 → `Forget` |
| `Core/RoomSceneFollower.cs` | `LocalSettledScene()` 추가, `PublishLoadedScene`이 그것을 쓰고 `Announce` 호출(옛 두 줄은 주석) |
| `UI/LoadingOverlay.cs` | `TryCountArrivals`가 `ArrivalCensus`로 셈(옛 반복문은 주석) |
| `Net/Core/NetTypes.cs` · `Net/Photon/PhotonBackend.cs` | `NetCapabilities.ServerHeldState = 1 << 5`, Photon만 선언 |
| `Core/NetEventCodes.cs` | `ArrivalHint = 21` |
| `Assets/Editor/Tests/ArrivalCensusTests.cs` (새) | `ArrivalCensusTests` 8개 + `ArrivalHintTests` 7개 |

- **계획과 다른 점**: 받은 알림 표를 자리 번호 대신 **보낸 사람 ID**로 적는다(Q7 메모). 나간 사람의 자리 번호는 나간 뒤 못 찾을 수 있어서다. 받는 쪽 거름(`Accept`)은 자기 메시지·빈 이름·64자 초과·ID 없음.
- 백업: `Temp/r1127_backup/part5/` (바꾼 기존 파일 5개).

### 검증

- **컴파일**:
  - 개발 정의: 오류·경고 0.
  - 출시 정의(NET_PHOTON 뺀 NET_STEAM): 오류 0.
  - 정의는 원래 값으로 되돌렸고, 되돌린 뒤 다시 컴파일해 Console 0을 확인했다.
- **EditMode**:
  - 새 시험 15개 + 관련 시험(Request1113Net·RoomSync·SceneEnterRoom·NetLayer·LobbyRules·AuthorityLedger) 85/85 통과.
  - 전체 779개 중 776개 통과. 실패 3개는 이번 변경과 무관하다:
    - Request1107(거대 괴물 확률 1.0)과 Request1122(음악 길이)는 원래부터 실패하던 것이다.
    - EscapeTests의 최소 인원 4는 2인 시험용으로 2로 바꿔 둔 값 때문이다(출시 전 되돌릴 일 목록에 있음).
- **Play Mode, Local (같은 허브의 가짜 두 번째 참가자 + 그쪽의 `PeerArrivalHints`)**:
  - 구현 선택: `PeerArrivalHints`.
  - 혼자: `census(lobby)=1/1`, 내 `LoadedScene`도 그대로 알림.
  - 가짜 참가자 입장: 알림 전 `1/2`. 내 쪽이 `Reset` 뒤 다시 알려(`sent=2`) 가짜 참가자가 내 도착(`GameLobbyScene`)을 받았다.
  - 가짜 참가자가 대기실 알림 → **`2/2`**. 맵 알림 → 대기실 `1/2`, 맵 `1/2`. 알림이 공유 상태보다 앞선다.
  - 80자 이름 → 거절(`rejected=1`), 표는 그대로.
  - 가짜 참가자 퇴장 → 표에서 지워짐(`known=0`), `1/1`.
  - Console: 에디터 저속 안내(`MasterFrame`) 1개뿐. 원래부터 있던 것이다.
- **Play Mode, Photon 오프라인(CandyForest, 쿠키)**:
  - 능력에 `ServerHeldState`가 있어 `NoArrivalHints`가 골라졌다.
  - 준비 단계에서 `LoadingOverlay.TryCountArrivals` = **1/1**, 문구 꺼짐. 사냥 단계로 넘어가자 세기를 멈췄다.
  - Console 0. (오프라인 방은 `curScn`이 없어 원래 세기를 건너뛰므로, 시험에서만 `curScn`을 넣었다.)
- **Play Mode, Steam**:
  - 능력 `FriendInvite` → `PeerArrivalHints`, 처리기 1개 등록(중복 없음).
  - Console 0. 에디터 NetMode 설정은 `steam`으로 그대로다.

### 두 PC 체크리스트 (사용자) — §47과 같음
1. 2명: 방 주인이 술래 → 방 주인 화면이 **1/2**로 시작하고, 상대가 들어오면 문구가 사라지는지.
2. 3~4명(가능하면): 진행 방장 PC가 가장 늦게 들어올 때 먼저 들어온 사람들이 **실제 도착 수**(예: 3/4)를 보는지.
3. 준비 시간이 모두 도착한 뒤 시작되는지(진행 시점 변화 없음).
4. 같은 맵으로 두 판 연속 해도 두 번째 판 시작 때 숫자가 미리 올라가 있지 않은지.

---

# 6부 — 플레이 피드백 10건 (2026-11-27)

> 상태: **✅ 구현·검증 완료**(2026-11-27, 진행 기록 §63). 확인 질문은 §59, 답은 §61·§62.
> 사용자 목록에 7번이 두 개라 이 문서에서는 1~10으로 다시 번호를 매겼다.
> 사용자 7번 = **G7**(비닐하우스와 거대 괴물), 두 번째 7번 = **G8**(관전 중 순간이동 소리), 8번 = **G9**(로비로 이동 버튼), 9번 = **G10**(술래 이탈 문구).

| # | 요청 | 원인(실제 코드) | 고칠 곳 |
|---|---|---|---|
| G1 | 술래방 문이 술래에게만 열려 보임 | `MonsterRoomDoor`가 "지나갈 수 있는 사람(본인 술래)" 화면에서만 문 렌더러를 끈다 | 모습(열림)과 막힘(통과)을 나눈다 |
| G2 | 로비 닉네임·스파이 칸 없애고 목록 넓히기 | 칸은 씬에 그대로 있고, 스파이 칸은 실행 중에만 숨겨 빈자리가 남는다 | 씬에서 지우고, 보이는 줄만 쌓는 배치 + 목록 늘리기 |
| G3 | 껌 수류탄 맞은 술래가 희미함 | 발 덩어리는 회색 표준 재질(색 없음). 껌 줄 굵기는 술래 키(6.5 m)와 상관없이 2~12 cm | 키에 맞춘 크기·굵기 + 진한 껌 재질 + 몸 보라 빛 |
| G4 | 놀이공원 분수를 부숴도 물 파티클이 계속 나옴 | 부서짐이 메시 렌더러·충돌체·조명만 끈다(파티클·환경음·물 흐름은 모름) | 부서짐에 반응하는 부품을 모아 함께 끈다 |
| G5 | HOB 밀농장 재료 건물 계단에서 발이 묻힘 | 입구 계단 충돌이 얇은 상자(`P93_SolidFill`) 층층 쌓기 + 줄인 충돌 메시 — 보이는 디딤판보다 낮은 곳이 있다 | 계단 모양에 맞춘 경사 충돌체로 교체 |
| G6 | HOB 2층→1층 나선 계단에서 아무것도 없는데 막힘 | (후보) 버터 섬 본관 `B5_HeavenOfBakery`의 계단 충돌이 상자 두 개 — 안쪽 벽 상자 `COL_BOX_HeavenOfBakery_StairsRail`이 계단 높이 전체(50.7~58.1 m)·전 길이를 막는다 | 실제 난간 있는 곳만 막고 계단은 맞춘 경사로 |
| G7 | 부순 비닐하우스 안으로 가면 거대 괴물이 길을 잘못 보고 순간이동 | 거대 괴물이 "걸어서 못 감"으로 판단하면 바로 마법진 이동(`StartWarp`) — 원인 후보 §56.3 | 재현 시험으로 원인 확정 → 이동 판단 보강 |
| G8 | 괴물에게 죽은 술래의 관전 중 순간이동 소리 반복 | 죽은 술래는 충돌체를 끄지만 **몸(Rigidbody)은 중력으로 계속 떨어진다** → `FallGuard`가 스폰으로 되돌리며 `SoundId.Respawn`을 낸다 → 다시 떨어짐 반복 | 죽으면 몸을 멈추고 되돌리기 대상에서 뺀다 |
| G9 | 결과 화면에서 방장이 "로비로 이동"을 누르면 바로 이동 | 버튼이 진행 방장(`Net.Session.IsHost`)에게만 듣는다. 방을 만든 사람이 술래라 진행 방장이 아니면 12초를 기다린다 | 방 주인 → 진행 방장에게 요청(기존 시작 요청과 같은 방식) |
| G10 | "술래가 나갔습니다. 5초뒤에 대기실로 돌아갑니다." + 5·4·3·2·1 | 배너가 받는 순간 한 번만 글을 쓴다(고정 숫자), 문구는 "괴물이 나갔습니다" | 남은 시간으로 매초 숫자 갱신 + 문구 교체 |

## 50. 공통 설계 원칙

- **객체지향 4특성**:
  - 캡슐화: 판단은 순수 규칙 클래스(시험 가능)에 두고, MonoBehaviour는 화면·물리만 맡는다.
  - 추상화: 새 기능은 인터페이스 뒤에 둔다(`IBreakReactor`, `INicknameSource`, `ICountdownSource` 등).
  - 상속: 기존 `NetBehaviour`·`MessageHandler<T>`를 상속해 쓴다.
  - 다형성: 같은 자리에 구현을 바꿔 끼운다(Photon/Steam, 파티클/소리/물 흐름).
- **스위치(Photon ↔ Steam)**:
  - 네트워크가 닿는 곳(G9 요청, G10 시각, G1 단계, G8 사망 값)은 감싸는 층(`Net.Session`·`Net.State`·`Net.Clock`·`NetEvents`)만 쓴다. 그래서 두 방식에서 같은 코드다.
  - 나머지(G3~G7)는 각 화면의 겉모습·물리라 방식과 무관하다.
- **최적화**:
  - 매 프레임 할당 없음. 화면 글은 값이 바뀔 때만 쓴다.
  - 부서짐 반응은 부서지는 순간 한 번만 한다.
- **규칙**: 지우지 않고 주석. 씬 수정 전 백업(`Temp/r1127_backup/part6/`). Play Mode 중에는 수정하지 않는다.

## 51. G1 — 술래방 문: 열리면 모두에게 열린 모습

**지금** (`Escape/MonsterRoomDoor.cs`):

```csharp
bool open = GamePhaseState.Current != GamePhase.Prepare && GamePhaseState.Current != GamePhase.Lobby;
bool passable = open && LocalMonster() != null;
if (door.enabled == passable) door.enabled = !passable;
if (look != null) look.enabled = !passable;   // ← 모습도 "지나갈 수 있는 사람"만 열린다
```

**설계**: 모습(누구에게나 같은 단계 정보)과 막힘(내 캐릭터가 지나갈 수 있나)을 나눈다. 판단은 순수 규칙으로 뺀다.

```csharp
// Escape/MonsterRoomDoorRules.cs (새 파일 — 순수, 시험 가능)
public static class MonsterRoomDoorRules
{
    // 준비 시간이 끝나면 문이 열린다(모두에게 같은 모습)
    public static bool IsOpen(GamePhase phase) => phase != GamePhase.Prepare && phase != GamePhase.Lobby;

    // 내 화면에서 문 충돌체를 끌지: 열렸고 내 캐릭터가 술래일 때만(쿠키는 열린 문에도 막힌다 — §59 Q1)
    public static bool PassableForMe(bool open, bool localIsMonster) => open && localIsMonster;
}

// Escape/MonsterRoomDoor.cs — Update 안
bool open = MonsterRoomDoorRules.IsOpen(GamePhaseState.Current);
bool passable = MonsterRoomDoorRules.PassableForMe(open, LocalMonster() != null);
if (door.enabled == passable) door.enabled = !passable;
// if (look != null) look.enabled = !passable;
if (look != null && look.enabled == open) look.enabled = !open; // Request1127 6부: 열린 모습은 모두에게
```

- 쿠키가 들어가면 기존 `MonsterRoomGuard`가 0.5초 뒤 밖으로 내보내는 동작은 그대로다.
- **스위치**: `GamePhaseState`는 공유 상태에서 읽는다. 두 방식 같음.
- **시험**: `MonsterRoomDoorRules` 단계별 표 시험. Play Mode에서 쿠키 화면 문 렌더러가 사냥 단계에 꺼지는지 확인.

## 52. G2 — 로비: 닉네임·스파이 칸 제거 + 목록 넓히기 (Steam 기준)

**실제 배치** (`LobbyScene` / `LobbyUICanvas/LobbyPanel`, 780×880):

| 칸 | 위치(위 기준) | 크기 |
|---|---|---|
| `UserIdInput` (닉네임) | y −78 | 410×62 — 오른쪽에 `RandomJoinButton` |
| `RoomNameInput` | y −150 | 640×60 |
| `FeedbackText` / `Divider` | −214 / −236 | |
| `RoomSettings`: `Row_Players`·`Row_SpyCount`·`Row_Region` | −276, 줄 간격 52 | 3줄(154) |
| `RoomListScrollView` | 위 끝 −440, 아래 끝 +118 | |

- `Row_SpyCount`: `LobbyController.Awake`가 실행 중에 숨긴다(§99.4). 그래서 빈 줄이 남는다.
- `Row_Region`: Steam에서 `Start`가 숨긴다. 이것도 빈 줄이 남는다.

**바뀐 배치(Steam 화면)**:
- `RoomNameInput`이 닉네임 자리(1줄, 410 폭, `RandomJoinButton` 왼쪽)로 올라간다.
- 아래 칸들이 72(한 줄) + 52(스파이 줄) = 124 올라간다.
- Steam은 지역 줄도 없으므로 52 더 올라간다.
- 방 목록 위 끝: −440 → **−264** (176 넓어짐). Photon 개발 화면은 지역 줄이 남아 −316이다.

**설계**:
1. **씬**: `UserIdInput`과 `Row_SpyCount` 오브젝트를 지운다. 사용자 요청이고, 씬은 백업한다.
2. **닉네임 출처를 추상화**: 입력칸 없이 방식마다 이름을 정한다.

```csharp
// Lobby/LobbyNickname.cs (새 파일)
public interface INicknameSource { string Resolve(); }

// Steam: 프로필 이름(백엔드가 이미 안다 — SteamBackend.Nickname = SteamFriends.GetPersonaName())
public sealed class BackendNickname : INicknameSource
{
    public string Resolve() => Net.Lobby.Nickname;
}

// Photon·Local(개발): 저장된 이름, 없으면 Player####(지금 기본값과 같은 규칙)를 만들어 저장
public sealed class GeneratedNickname : INicknameSource
{
    private const string Key = "TagOfChaos.Nickname";
    public string Resolve()
    {
        string saved = PlayerPrefs.GetString(Key, string.Empty);
        if (string.IsNullOrEmpty(saved)) { saved = "Player" + UnityEngine.Random.Range(1000, 10000); PlayerPrefs.SetString(Key, saved); }
        return saved;
    }
}

public static class LobbyNickname
{
    // 백엔드가 이름을 주면(Steam) 그것, 아니면 만든 이름 — 구체 타입 검사 없이 값으로 고른다
    public static INicknameSource For(string backendName) =>
        string.IsNullOrEmpty(backendName) ? (INicknameSource)new GeneratedNickname() : new BackendNickname();

    public static void Apply()
    {
        string name = For(Net.Lobby.Nickname).Resolve();
        Net.Lobby.Nickname = name; // Steam은 setter가 무시(프로필 이름 유지), Photon은 PhotonNetwork.NickName
    }
}

// Lobby/LobbyController.cs
// [SerializeField] private TMP_InputField userIdInput;   // Request1127 6부: 닉네임 칸 없앰(Steam 프로필 이름)
// [SerializeField] private RoomSettingField spyCountField; // Request1127 6부: 스파이 칸 없앰(늘 1명)
private bool TryApplyNickname()
{
    // string nickname = userIdInput.text.Trim(); ... (예전 몸통 주석)
    LobbyNickname.Apply();
    return true;
}
```

3. **보이는 줄만 쌓는 배치**: `LobbyPanelStack`이 위에서부터 켜진 줄만 차례로 놓고, 남은 높이를 방 목록에 준다. 방식마다 숨는 줄이 달라도(Photon 지역 줄) 저절로 맞는다.

```csharp
// Lobby/LobbyPanelStack.cs (새 파일, LobbyPanel에 붙임)
public sealed class LobbyPanelStack : MonoBehaviour
{
    [SerializeField] private RectTransform[] rows = new RectTransform[0]; // 위→아래 순서(RoomNameInput, FeedbackText, Divider, Row_Players, Row_Region …)
    [SerializeField] private float top = 48f, gap = 10f, listGap = 16f;
    [SerializeField] private RectTransform roomList;                       // RoomListScrollView(위·아래 늘어남)

    private void Start() => Apply();                 // Steam이 지역 줄을 숨긴 뒤(LobbyController.Start) 한 번
    public void Apply()
    {
        float y = -top;
        foreach (RectTransform row in rows)
        {
            if (row == null || !row.gameObject.activeInHierarchy) continue;
            row.anchoredPosition = new Vector2(row.anchoredPosition.x, y);
            y -= row.rect.height + gap;
        }
        if (roomList != null) roomList.offsetMax = new Vector2(roomList.offsetMax.x, y - listGap);
    }
}
```

- `RoomSettings` 안의 줄도 같은 부품으로 쌓는다(중첩 한 번).
- 에디터 화면도 맞추기 위해 같은 `Apply`를 에디터 메뉴에서 한 번 돌려 씬에 저장한다.
- `LobbyController.Start`가 지역 줄을 숨긴 다음 `Apply`가 돌도록 `[DefaultExecutionOrder(100)]`을 붙인다.

## 53. G3 — 껌 수류탄 맞은 술래를 진하게

**실제 값**:
- 술래 `MonsterPlayer.prefab`: 루트 크기 3.14, 키 **6.47 m**.
- 발 덩어리 `SK_GumStuck`: 표준 셰이더, 색 **흰색(1,1,1)**. 코드의 `GumColor`(보라)는 모델에 칠해지지 않는다. 지름은 0.35 × 3.14 ≈ 1.1 m.
- 껌 줄: `Mathf.Lerp(0.02f, 0.12f, k)` — 키와 무관하게 2~12 cm라, 6.5 m 술래에게는 실처럼 보인다.

**설계** — 크기 규칙을 값 객체로 빼고(시험 가능), 재질은 한 번만 만든다.

```csharp
// Escape/GumStuckStyle.cs (새 파일 — 순수)
public readonly struct GumStuckStyle
{
    public readonly float GooDiameter, GooHeight, StrandMin, StrandMax;
    private GumStuckStyle(float d, float h, float min, float max) { GooDiameter = d; GooHeight = h; StrandMin = min; StrandMax = max; }

    // 캐릭터 키(m)에 비례: 술래 6.5 m → 덩어리 지름 1.6 m·높이 1.1 m(정강이까지), 줄 0.12~0.5 m
    public static GumStuckStyle ForHeight(float height)
    {
        float h = Mathf.Max(1.5f, height);
        return new GumStuckStyle(h * 0.25f, h * 0.17f, h * 0.018f, h * 0.075f);
    }
}

// Escape/GumTrapPresenter.cs
private static Material gumMaterial; // 진한 껌(보라 + 약한 발광) — 한 번만 만든다
private static Material GumMaterial()
{
    if (gumMaterial != null) return gumMaterial;
    gumMaterial = new Material(Shader.Find("Standard")) { color = GumColor };
    gumMaterial.EnableKeyword("_EMISSION");
    gumMaterial.SetColor("_EmissionColor", GumColor * 0.45f);
    gumMaterial.SetFloat("_Glossiness", 0.85f); // 젖은 껌처럼 반짝임
    return gumMaterial;
}
// CreateGoo: 모델 렌더러에 GumMaterial()을 씌우고, 크기는 GumStuckStyle.ForHeight(CharacterHeight(c))로
// Strand: 굵기 Lerp(style.StrandMin, style.StrandMax, k)
```

**몸 보라 빛**: 맞은 동안 술래 몸 렌더러에 보라 테두리 빛을 3.5초 동안 줄여 가며 준다. `MaterialPropertyBlock`을 써서 공유 재질은 건드리지 않는다.

```csharp
// Escape/GumBodyTint.cs (새 파일) — 캐릭터마다 1개, 끝나면 블록을 비운다
public sealed class GumBodyTint
{
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    private readonly Renderer[] renderers;
    private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    public GumBodyTint(IGameCharacter c) => renderers = c.gameObject.GetComponentsInChildren<Renderer>();
    public void Set(float k)   // k = GumTrapRules.StickAmount (1 → 0)
    {
        Color glow = GumTrapPresenter.GumColor * (0.6f * k);
        foreach (Renderer r in renderers) { r.GetPropertyBlock(block); block.SetColor(EmissionId, glow); r.SetPropertyBlock(block); }
    }
    public void Clear() { foreach (Renderer r in renderers) r.SetPropertyBlock(null); }
}
```

- 모든 화면에서 보인다. 맞은 상태(`State.Slows`)는 방장이 복제하므로 두 방식 같다.
- 술래 셰이더가 `_EmissionColor`를 모르면 `_Color` 곱하기로 대신한다. 구현 때 실제 셰이더를 확인한다.
- **시험**: `GumStuckStyle` 비례 시험. Play Mode에서 술래를 맞혀 크기·색을 화면으로 확인하고 사진을 보낸다.

## 54. G4 — 부서지면 파티클·환경음·물 흐름도 멈춤

**실제 코드**:
- `DestructibleCatalog.Collect`는 `MeshRenderer`·`SkinnedMeshRenderer`·충돌체·조명만 모은다.
- `DestructionNet.SetBroken`도 그것만 끈다.
- 분수 `MO_Fountain.prefab`에는 파티클 5개, `AmbientEmitter`(물소리), `FountainWater`(물 표면 흐름)가 있다. 부숴도 그대로 돈다.

**설계** — "부서짐에 반응하는 것"을 인터페이스로 묶는다. 파티클처럼 남의 컴포넌트는 어댑터로 감싼다.

```csharp
// Escape/Giant/BreakReactors.cs (새 파일)
public interface IBreakReactor { void SetBroken(bool broken); }

// 파티클(유니티 컴포넌트라 직접 구현할 수 없다 — 어댑터)
public sealed class ParticleBreakReactor : IBreakReactor
{
    private readonly ParticleSystem ps;
    public ParticleBreakReactor(ParticleSystem ps) => this.ps = ps;
    public void SetBroken(bool broken)
    {
        if (ps == null) return;
        if (broken) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // 남은 물방울도 바로 지운다
        else ps.Play(true);
    }
}

// Audio/AmbientEmitter.cs : IBreakReactor — 부서지면 멈추고 다시 켜지지 않게
public void SetBroken(bool broken) { silenced = broken; if (broken) Stop(); }
// Update 첫 줄: if (silenced) return;

// Environment/FountainWater.cs : IBreakReactor — 물 표면 흐름만 멈춤(렌더러는 이미 숨겨짐)
public void SetBroken(bool broken) => enabled = !broken;

// Escape/Giant/DestructibleCatalog.cs — Collect에서 함께 모은다(남기는 부분 아래는 지금처럼 건너뜀)
foreach (ParticleSystem p in t.GetComponents<ParticleSystem>()) reactors.Add(new ParticleBreakReactor(p));
foreach (MonoBehaviour m in t.GetComponents<MonoBehaviour>()) if (m is IBreakReactor r) reactors.Add(r);
// DestructibleUnit: public IBreakReactor[] Reactors = new IBreakReactor[0];

// Escape/Giant/DestructionNet.cs — SetBroken 끝에
foreach (IBreakReactor r in u.Reactors) r?.SetBroken(broken);
```

- 분수만이 아니라 앞으로 파티클·환경음이 붙은 모든 부서지는 물체에 같이 적용된다.
- 판이 바뀌어 되살릴 때(`ResetAll`)는 반대로 켠다.
- **스위치**: 부서짐 상태(`DestructionState`)는 방장이 복제하고, 각 화면이 적용한다. 두 방식 같음.
- **시험**: 가짜 반응기로 `SetBroken` 전달 시험. Play Mode 놀이공원에서 분수를 부순 뒤 파티클 수 0, 물소리 정지를 확인한다.

## 55. G5·G6 — HOB 계단 충돌 맞추기

**측정 (HOB 씬)**:

- **G5 밀농장(`SubMap_Flour/Buildings/Building_Q3/HOB_BLD_WheatMill`)**:
  - 입구 계단 충돌은 얇은 상자 `P93_SolidFill` 18개를 0.3~0.4 m씩 층층이 쌓은 것이다(§93-3에서 술래가 계단을 뚫고 지나가던 것을 막으려고 넣음).
  - 그 위에 줄인 충돌 메시 `COL_…_Room`(7,873 정점)·`COL_…_Shell`이 겹친다.
  - 보이는 메시와 충돌의 높이를 0.5 m 격자로 비교했더니 0.2 m 넘게 차이 나는 곳이 717곳이었다. 벽·지붕 포함이라 계단만 따로 다시 잰다.
  - 그래서 디딤판 사이 또는 상자 모서리에서 발이 보이는 계단 속으로 묻힌다.
- **G6 버터 섬 본관(`SubMap_Butter/Buildings/Building_Q5/B5_HeavenOfBakery`)**:
  - 1층 50.7 m, 2층 57.1 m.
  - 계단 충돌은 상자 `COL_BOX_HeavenOfBakery_Stairs` 1개(경계 x −6.1~−1.4, y 50.5~57.2)다.
  - 안쪽 벽 상자 `COL_BOX_HeavenOfBakery_StairsRail`은 x −1.4~−1.1, **y 50.7~58.1, z 전 길이**다.
  - 2층 바닥 끝 난간 `COL_BOX_HeavenOfBakery_11`(y 57.1~58.2)도 있다.
  - 보이는 계단 메시(`B5_HeavenOfBakery_Stairs`)가 돌아 내려오는 구간에서 이 "전 높이·전 길이 벽"이 보이지 않는 벽이 된다.
  - 어느 건물인지는 §59 Q3로 확인한다.

**설계** — 계단 충돌을 **보이는 디딤판 모서리를 잇는 경사면**으로 만든다. 계단에서 흔히 쓰는 방식으로, 묻히지 않고 덜컥거리지도 않는다. 에디터 도구로 만들고, 맵 빌더에 넣어 다시 만들어도 유지되게 한다.

```csharp
// Editor/Maps/StairCollisionFitter.cs (새 파일 — 에디터 전용)
public static class StairCollisionFitter
{
    // 보이는 계단 메시를 위에서 격자로 쏘아 디딤판 높이를 모은 뒤, 계단 진행 방향으로 디딤판 앞 모서리를 잇는 띠(곧은 계단 = 상자 1개,
    // 휘는 계단 = 짧은 상자 여러 개)를 만든다. 결과 충돌체는 "COL_FIT_<계단 이름>" 아래에 둔다.
    public static GameObject Fit(MeshFilter stairs, Vector3 bottom, Vector3 top, int segments, float width) { … }

    // 예전 근사 충돌체는 지우지 않고 끈다(이름 뒤 "_Old", enabled=false) — 되돌릴 수 있게
    public static void Retire(params Collider[] old) { … }
}

// 난간: 보이는 난간 메시가 있는 구간만 얇은 상자로(전 높이·전 길이 상자 대신)
public static GameObject FitRail(MeshFilter railPart, float thickness) { … }
```

**검사 도구** — 고친 뒤 실제로 걸어 보는 대신, 쿠키·술래 몸 크기의 캡슐을 계단 길 위로 쓸어서 확인한다.

```csharp
// Editor/Tests/StairWalkTests.cs
// 위→아래·아래→위로 0.25 m 간격 CapsuleCast. ① 막힌 곳이 없어야 하고 ② 발 높이와 보이는 디딤판 높이 차가 0.15 m 이하
[TestCase("WheatMill_Entry")] [TestCase("B5_Stairs")]
public void Stairs_AreWalkableBothWays(string stair) { … }
```

- 술래가 계단을 뚫고 지나가지 않게 하려던 목적(§93-3)은 경사면이 단단한 충돌체라 그대로 지켜진다.
- 거대 괴물 길(`GiantSources`)은 계단 구역을 따로 다룬다(`DestructibleGrade.Stairs`). 그래서 이름 규칙을 지킨다.
- **스위치**: 맵 충돌만 바뀐다. 무관.

## 56. G7 — 부순 비닐하우스 안 대상에게 거대 괴물이 순간이동

**실제 코드**:
- `GiantBrain.Think`가 목표점을 구한 뒤 `ReachableOnFoot`이 false면 바로 `StartWarp`(마법진 이동)한다.
- 비닐하우스 `HOB_Greenhouse (1)~(3)`(Map/FieldDeco)은 부서지는 소품(`DestructibleGrade.Prop`)이다.
- 판 시작 때 다시 굽는 거대 괴물 길(`RuntimeNavMeshBaker` → `MapNavMeshRules.GiantSources`)은 부서지는 물체의 충돌체를 빼고 굽는다. 그래서 하우스 자리는 원래 걸을 수 있는 길이다.

**원인 후보**:
1. 하우스 안 대상의 높이: 하우스 필름 충돌체가 y 0.3부터라, 부서지기 전 안에 서 있던 높이와 부서진 뒤 높이가 달라진다. 그러면 `OtherFloor`/`IndoorGap` 판정이 "건물 안·다른 층"으로 기울고, 목표점이 대상에서 4 m 넘게 떨어져 "걸어서 못 감"이 된다.
2. 부서진 뒤 켜지는 바닥 채움(`IBrokenGroundFill`)·잔해 충돌이 대상을 띄워 1과 같은 판정이 된다.
3. 길 찾기 결과가 부분 경로(`PathPartial`)인데 `ReachableOnFoot`이 이를 실패로 보고 바로 이동한다.

**설계**:
1. **재현 시험 먼저**(EditMode·Play Mode, HOB 오프라인 방장):
   - 하우스를 부순 상태에서 대상을 하우스 가운데·가장자리·필름 자리에 두고 `Think`를 한 번 돌린다.
   - 각 단계 값(`outdoors`, `TryGoal` 결과, `ReachableOnFoot`, `path.status`)을 기록해 후보 중 원인을 확정한다.
2. **이동 판단 보강** — 원인과 상관없이 "걸어서 닿을 수 있는데 이동하는" 경우를 막는 안전망을 하나 둔다.

```csharp
// Escape/Giant/GiantWarpGuard.cs (새 파일 — 순수 판단, 시험 가능)
public static class GiantWarpGuard
{
    // 이동해도 되는가: 같은 층이고, 대상이 부서진(또는 부서지는) 물체 구역 안이면 그 구역 가장자리까지는 걸어서 간다
    public static bool ShouldWarp(bool reachable, bool sameFloor, bool targetInBrokenOrBreakableZone, bool zoneEdgeReachable) =>
        !reachable && !(sameFloor && targetInBrokenOrBreakableZone && zoneEdgeReachable);
}

// GiantBrain.Think — StartWarp 직전
DestructibleUnit zone = GiantDestruction.ShelterOf(t, Units); // 부서졌든 아니든 그 물체 구역
bool edgeOk = zone != null && TryZoneEdge(pose.Position, zone, out Vector3 edge) && ReachableOnFoot(pose.Position, edge);
if (!GiantWarpGuard.ShouldWarp(false, !GiantRules.OtherFloor(pose.Position.y, t.y), zone != null, edgeOk))
{
    Walk(now, pose, edge, GiantRules.YawTo(edge, t, state.Yaw)); // 구역 가장자리까지 걸어간 뒤 몸통 밟기(TryBodyStomp)가 맡는다
    return;
}
```

- 재현에서 원인이 1·2로 확정되면 그 판정 자체도 고친다(부서진 물체 구역 안이면 `OtherFloor`를 바닥 기준으로 다시 계산).
- **스위치**: 거대 괴물 생각은 방장 화면에서만 돌고 결과를 공유 상태로 복제한다. 두 방식 같음.

## 57. G8 — 죽은 술래 관전 중 순간이동 소리 반복

**실제 코드**:
- `MonsterEscapeState.ApplyIfDead`가 렌더러·충돌체·`MonsterController`를 끈다. 하지만 `Rigidbody`는 그대로(중력·비키네마틱)고 `FallGuard`도 켜져 있다.
- 충돌체가 꺼졌으니 몸이 땅을 뚫고 떨어진다.
- `FallGuard`가 `FallRespawnHeight` 아래에서 `RespawnToSpawnPoint` + `GameAudio.PlayCharacter(SoundId.Respawn)`을 한다(0.2초 쿨다운). 이것이 계속 반복된다.

**설계** — 되돌릴 수 있는지를 캐릭터가 스스로 말하게 한다. 인터페이스로 묻고, 타입 검사는 하지 않는다.

```csharp
// Core/IRespawnable.cs — 하나 추가
bool CanRespawn { get; }   // 죽어서 관전 중이면 false(되돌리지도, 소리 내지도 않는다)

// Monster/MonsterController.cs
public bool CanRespawn => enabled;   // 죽으면 MonsterEscapeState가 enabled=false
// Unit/HideOrSeekPlayer.cs
public bool CanRespawn => true;      // 쿠키는 지금 규칙 그대로(부서짐·낙하 처리는 FallGuard 안의 기존 분기)

// GameManager/FallGuard.cs — TryRespawn 첫 줄
if (target == null || !target.IsLocallyControlled || !target.CanRespawn) return;

// Escape/MonsterEscapeState.cs — ApplyIfDead에서 몸도 멈춘다(모든 화면)
Rigidbody body = GetComponent<Rigidbody>();
if (body != null) { if (!body.isKinematic) body.linearVelocity = Vector3.zero; body.isKinematic = true; }
```

- **스위치**: 사망 값(`DeathCause`)은 공유 상태로 온다. 두 방식 같음.
- **시험**: `CanRespawn=false`면 `TryRespawn`이 아무것도 하지 않는 시험. Play Mode(HOB, 술래가 거대 괴물에게 밟힘)에서 20초 동안 `Respawn` 소리 0회를 확인한다.

## 58. G9 — 결과 화면: 방장이 누르면 바로 대기실로 / G10 — 술래 이탈 카운트다운

### 58.1 G9 — ※ §61.1로 바뀜(사용자 답변 Q2)

**실제 코드** (`Monster/ResultScreenController.cs`):

```csharp
private void TryReturnToLobby()
{
    if (!returnDue || returnRequested || !Net.Session.IsHost) return;   // ← 진행 방장만
    ...
}
```

- 방을 만든 사람(Tab의 방장, `RoomState.HostActor()`)이 술래였으면 진행 방장은 다른 사람이다(괴물이 아닌 첫 입장자). 그래서 방장이 눌러도 그 화면에서는 아무 일이 없고, 진행 방장의 12초 카운트다운을 기다린다.

**설계** — 대기실의 시작 요청과 같은 방식이다: 방 주인 → 진행 방장에게 요청, 진행 방장이 확인 후 옮긴다.

```csharp
// Core/NetEventCodes.cs
public const byte ReturnToLobbyRequest = 22; // Request1127 6부 — 결과 화면에서 방 주인이 진행 방장에게 대기실 이동을 요청

// Monster/ReturnToLobbyRules.cs (새 파일 — 순수)
public static class ReturnToLobbyRules
{
    // 진행 방장이 받아들일 조건: 보낸 사람이 지금 방 주인이고, 결과가 나온 판이다(조작된 클라이언트의 요청은 무시)
    public static bool Accept(int sender, int roomOwner, bool resultShown) => resultShown && sender > 0 && sender == roomOwner;
}

// Monster/ResultScreenController.cs
public void OnLobbyButtonClicked()
{
    StopAllCoroutines();
    returnDue = true;
    // Request1127 6부: 방 주인이면 진행 방장이 아니어도 바로 요청(진행 방장이면 아래 TryReturnToLobby가 바로 옮김)
    if (RoomState.IsLocalHost() && !Net.Session.IsHost)
        MasterRequestResend.Send(NetEventCodes.ReturnToLobbyRequest, null); // 방장이 바뀌면 새 방장에게 다시(§72 E3)
    TryReturnToLobby();
}

private NetEventListener lobbyRequests; // OnEnable/OnDisable에서 Enable/Disable
private void OnNetEvent(NetEvent e)
{
    if (e.Code != NetEventCodes.ReturnToLobbyRequest || !Net.Session.IsHost) return;
    if (!ReturnToLobbyRules.Accept(e.Sender, RoomState.HostActor(), isShown)) return;
    returnDue = true;
    TryReturnToLobby();
}
```

- 방 주인이 아닌 사람의 버튼은 §59 Q2에 따른다(추천: 카운트다운만 보이고 누를 수 없음).
- **스위치**: `NetEvents`·`MasterRequestResend`는 감싸는 층이다. 보낸 사람 번호는 전송 계층이 확인한 값이다(Photon 서버 / Steam 인증 ID). 두 방식 같음.
- **시험**: `ReturnToLobbyRules` 표 시험. Play Mode(Local, 방 주인 ≠ 진행 방장 상황을 가짜 참가자로)에서 요청이 대기실 이동으로 이어지는지 확인한다.

### 58.2 G10

**실제**:
- `GameSceneCore.prefab`의 `departureMessage` = "괴물이 나갔습니다. {0}초 …"
- `MonsterDepartureBanner`가 받는 순간 `Mathf.CeilToInt(MonsterDepartureReturnDelay)`로 **한 번만** 쓴다.

**설계** — 남은 시간 계산을 추상화한다. 방장이 쓴 시각(`MonsterDepartedAt`)과 감싸는 층 시계(`Net.Clock`)로 모든 화면이 같은 숫자를 본다.

```csharp
// Monster/DepartureCountdown.cs (새 파일 — 순수)
public readonly struct DepartureCountdown
{
    private readonly double endsAt;
    public DepartureCountdown(double departedAt, float delay) => endsAt = departedAt + delay;
    // 화면 숫자: 5 → 4 → 3 → 2 → 1 (0 이하로 내려가지 않음 — 그 전에 씬이 바뀐다)
    public int SecondsLeft(double now) => Mathf.Clamp(Mathf.CeilToInt((float)(endsAt - now)), 1, 99);
}

// Monster/MonsterDepartureBanner.cs
private DepartureCountdown? countdown;
private int shown = -1;

private void OnRoomStateChanged(IReadOnlyDictionary<string, object> changed)
{
    if (!changed.ContainsKey(NetKeys.MonsterDepartedAt) || changed[NetKeys.MonsterDepartedAt] == null) return;
    if (!RoomState.TryGetDouble(NetKeys.MonsterDepartedAt, out double at)) return;
    countdown = new DepartureCountdown(at, GameSettings.Current.MonsterDepartureReturnDelay);
    shown = -1;
    CanvasGroupVisibility.Set(bannerGroup, true);
}

private void Update()
{
    if (!countdown.HasValue || bannerText == null) return;
    int s = countdown.Value.SecondsLeft(Net.Clock.Time);
    if (s == shown) return;                // 숫자가 바뀔 때만 글을 쓴다(초당 1번)
    shown = s;
    bannerText.text = string.Format(departureMessage, s);
}
```

- **문구**: 프리팹 `departureMessage`를 "술래가 나갔습니다. {0}초뒤에 대기실로 돌아갑니다."로 바꾼다. 인스펙터 문자열이라 코드에 한글은 없다.
- **스위치**: `Net.Clock`은 Photon 서버 시각 / Steam 방장 시계다. 시작 시각은 방장이 쓴다. 두 방식 같음.
- **시험**: `DepartureCountdown` 5→1 시험. Play Mode에서 술래 이탈을 흉내 내 숫자가 바뀌는지 확인한다.

## 59. 확인 질문

| # | 질문 | 추천 |
|---|---|---|
| Q1 | G1: 문이 모두에게 열려 보이면 쿠키는 **보이지 않는 막**에 막힌다. 쿠키도 술래방에 들어갈 수 있게 할까? | **A. 열린 모습만 모두에게, 쿠키는 지금처럼 못 들어감** (들어가도 0.5초 뒤 밖으로 내보내는 규칙이 이미 있음) |
| Q2 | G9: "방장" = 방을 만든 사람(Tab에 표시되는 방장)이 맞는지? 방장이 아닌 사람의 버튼은? | **방을 만든 사람 / 다른 사람은 카운트다운만 보이고 누를 수 없음** |
| Q3 | G6: 나선 계단이 버터 섬 본관(가운데 큰 베이커리 `B5_HeavenOfBakery`) 안 계단이 맞는지? 다른 건물이면 이름이나 위치를 알려 주면 그 계단도 같은 도구로 맞춘다 | 본관으로 보고 진행 + 밀농장 2층 계단도 함께 검사 |
| Q4 | G2: 개발용 Photon 모드에서는 닉네임 칸이 없으니 "Player1234"처럼 자동 이름(PC마다 저장)으로 해도 되는지? | **자동 이름** |

## 60. 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| V0 | 백업(바꿀 스크립트·`LobbyScene`·`HeavenOfBakery` 씬·`GameSceneCore.prefab`) | ✅ |
| V1 | G8 되돌리기 대상(`IRespawnable.CanRespawn`)·죽은 몸 멈춤 + 시험 | ✅ |
| V2 | G10 카운트다운 + 문구 / G9 요청·규칙 + 시험 | ✅ |
| V3 | G1 문 규칙 + 시험 | ✅ |
| V4 | G4 부서짐 반응기(파티클·환경음·물 흐름) + 시험 | ✅ |
| V5 | G3 껌 크기·재질·몸 빛 + 시험 + 사진 | ✅ |
| V6 | G2 로비: 닉네임 출처·쌓는 배치·씬 칸 제거 | ✅ |
| V7 | G5·G6 계단 맞춤 도구 + HOB 적용 + 계단 걷기 시험 | ✅ |
| V8 | G7 재현 시험 → 원인 확정 → 이동 판단 보강 | ✅ |
| V9 | 전체 EditMode + Play Mode(Photon 오프라인·Local·Steam) + 출시 정의 컴파일 + 진행 기록 | ✅ |

## 61. 사용자 답변 반영 (2026-11-27)

| 질문 | 답 | 반영 |
|---|---|---|
| Q1 | 추천안대로 | G1: 열린 모습은 모두에게, 쿠키는 지금처럼 못 들어감(§51 그대로) |
| Q2 | 방장이 아닌 사람도 누를 수 있다. **누른 사람만 이동**하거나 카운트다운이 끝나면 이동한다. 이동해도 방장은 방장이 나가기 전까지 바뀌면 안 된다 | G9를 §61.1로 바꾼다(§58.1 대신) |
| Q3 | 자세히 기억나지 않음 | G6: 본관 계단을 고치고, **HOB의 모든 계단·경사(재료 건물 2층 계단 포함)**를 걷기 검사로 훑어 막히는 곳을 모두 찾아 같은 도구로 고친다 |
| Q4 | 응 | G2: Photon·Local은 PC마다 저장되는 자동 이름 `Player####` |

### 61.1 G9 (바뀐 설계) — 방장 = 모두 이동, 다른 사람 = 혼자 먼저 이동, 카운트다운 끝 = 모두 이동

**규칙**:
1. **방장(방을 만든 사람, `RoomState.HostActor()`)이 누름** → 모두 대기실로(진행 방장에게 요청 → 진행 방장이 방 전체를 옮김).
2. **방장이 아닌 사람이 누름** → **그 사람만** 먼저 대기실 씬을 연다. 나머지는 결과 화면에 남는다.
3. **카운트다운(12초) 끝** → 모두 대기실로. 진행 방장이 먼저 혼자 이동했어도 끝난 화면이 진행 방장에게 요청하므로 방 전체가 옮겨진다.
4. **방장은 바뀌지 않는다**:
   - 방 주인 = 방에 남은 사람 중 가장 먼저 들어온 사람(`HostActor`)이라 씬과 무관하다.
   - 진행 방장 = 괴물이 아닌 첫 입장자(`EarliestNonMonsterHostPolicy`)도 씬과 무관하다.
   - 혼자 먼저 이동해도 바뀌지 않는다. 시험으로 확인한다.

**지금 막히는 곳(실제 코드)**:
- 혼자 대기실을 열면 `RoomSceneFollower.FollowRoomScene`이 2초 뒤 방의 씬(맵)으로 다시 끌고 간다("Stranded in …").
- 그래서 "먼저 돌아감" 상태를 따로 알려 줘야 한다.

```csharp
// Core/EarlyReturn.cs (새 파일) — 판이 끝난 뒤 혼자 먼저 대기실로 간 상태(이 화면만, 네트워크 값 아님)
public static class EarlyReturn
{
    public static bool Active { get; private set; }
    private static string fromScene;                      // 떠난 맵 — 방의 씬이 이 맵인 동안만 따라가지 않는다

    public static void Begin(string mapScene) { Active = true; fromScene = mapScene; }
    public static void End() { Active = false; fromScene = null; }

    // 따라가기를 쉬는가: 먼저 돌아왔고, 방의 씬이 아직 떠난 맵이다(방 전체가 대기실로 오면 저절로 끝)
    public static bool HoldsFollow(string roomScene) => Active && roomScene == fromScene;
}

// Core/RoomSceneFollower.cs — FollowRoomScene 조건에 한 줄
if (EarlyReturn.HoldsFollow(room)) { mismatchSince = -1f; return; } // Request1127 6부 G9
// 방의 씬이 바뀌면(대기실·다음 판) End() — OnRoomStateChanged에서 curScn 바뀜을 볼 때

// Monster/ReturnToLobbyRules.cs (§58.1을 바꿈 — 순수)
public enum LobbyButtonAction { MoveEveryone, MoveSelf }
public static class ReturnToLobbyRules
{
    public static LobbyButtonAction OnPress(bool isRoomOwner) => isRoomOwner ? LobbyButtonAction.MoveEveryone : LobbyButtonAction.MoveSelf;
    // 진행 방장이 받아들이는 "모두 이동" 요청: 결과가 나온 판에서 방 주인이 보냈거나, 카운트다운이 끝난 사람이 보냈다
    public static bool Accept(int sender, int roomOwner, bool resultShown, bool countdownDone) =>
        resultShown && sender > 0 && (sender == roomOwner || countdownDone);
}

// Monster/ResultScreenController.cs
public void OnLobbyButtonClicked()
{
    if (ReturnToLobbyRules.OnPress(RoomState.IsLocalHost()) == LobbyButtonAction.MoveEveryone) { RequestEveryone(); return; }
    // 방장이 아니면 나만 먼저(카운트다운은 이미 이 화면에서 멈춘다 — 씬이 바뀐다)
    EarlyReturn.Begin(SceneManager.GetActiveScene().name);
    PunSceneLoad.Load(SceneNames.GameLobby); // 로컬만 — 방의 씬(curScn)은 쓰지 않는다
}

private void RequestEveryone()   // 카운트다운이 끝났을 때도 이것을 부른다(예전 OnLobbyButtonClicked 몸통 자리)
{
    StopAllCoroutines();
    returnDue = true;
    if (!Net.Session.IsHost) MasterRequestResend.Send(NetEventCodes.ReturnToLobbyRequest, null);
    TryReturnToLobby();
}
```

- **진행 방장이 이미 혼자 먼저 대기실에 있을 때**:
  - 결과 화면 컴포넌트(맵 씬)는 그 화면에 없다. 그래서 요청을 받는 쪽을 씬과 무관하게 남는 작은 부품 `ReturnToLobbyAuthority`(`NetBehaviour`, DontDestroyOnLoad)로 뺀다.
  - 진행 방장은 어느 씬에 있든 `RoomSceneTransition.LoadLevelForRoom(SceneNames.GameLobby)`로 방의 씬을 대기실로 바꾼다. 이미 대기실이면 다시 불러오지 않고 방의 씬 값만 쓴다.
  - 결과가 나왔는지는 공유 상태의 `NetKeys.GameResult`(방장이 씀)로 확인한다.
- **먼저 온 사람의 대기실**:
  - 걸어 다니기는 된다.
  - 가마솥·시작은 방의 씬이 대기실이 된 뒤에만 된다. 지금 `RoundStateResetter`가 방의 씬이 대기실일 때만 판 흔적을 지우는 것과 같은 조건이다.
  - 본인 판 값 지우기(`ResetLocalPlayerRoundState`)도 같은 조건까지 미룬다. 다른 사람의 결과 화면이 바뀌지 않게 하기 위해서다.
- **스위치**:
  - 요청은 `NetEvents`/`MasterRequestResend`, 씬 값은 `Net.Scenes`(Photon `curScn` / Steam 공유 상태)를 쓴다.
  - Photon에서는 "씬에 없는 사람은 방장을 되찾지 않는다"(`RoomSceneFollower.InRoomScene`) 규칙이 있다. 먼저 간 사람이 방장이 되려 하지 않는지도 시험한다.
- **시험**:
  - `ReturnToLobbyRules` 표.
  - `EarlyReturn.HoldsFollow`(같은 맵 = 쉼, 대기실·다른 맵 = 따라감).
  - Play Mode(Local + 가짜 참가자): ① 방장 아님 → 혼자 이동, 방장 그대로 ② 카운트다운 끝 → 모두 이동 ③ 방장 누름 → 모두 이동.

### 61.2 단계 변경

- V2의 G9 부분 → §61.1 설계로 구현한다.
- V7에 "HOB 전체 계단·경사 걷기 검사 목록"을 더한다.

## 62. 추가 답변 반영 (2026-11-27)

| 항목 | 답 | 반영 |
|---|---|---|
| G1 문 모습 | **문이 열리는 연출** | §62.1 |
| G2 방 이름 칸 | **좁게 첫 줄**(410 폭, 빠른 참가 버튼 왼쪽) | §52 그대로 — 목록 위 끝 Steam −264 / Photon −316 |
| G3 몸 빛 | **넣기** | §53 `GumBodyTint` 그대로 |
| G9 먼저 온 사람 | **걷기·대화만** — 가마솥·시작·설정은 방의 씬이 대기실이 된 뒤 | §61.1 그대로 + 아래 문지기 |

### 62.1 G1 — 문 열림 연출

**실제 구조**: 문 오브젝트(`MonsterDoor_0~3`) 하나에 충돌체와 렌더러가 함께 붙어 있다(`MonsterRoomDoor.Awake`). 그래서 문 오브젝트를 움직이면 충돌체도 움직인다. 쿠키를 막는 충돌체는 제자리에 있어야 한다.

**설계** — 모습만 따로 떼어 움직인다.
- 시작할 때 같은 메시·재질로 "모습 전용" 자식(`DoorLook`)을 만든다. 원래 렌더러는 끈다.
- 열림 단계가 되면 그 자식만 0.8초에 걸쳐 열린다. 맵마다 문 모양이 달라서 방향을 데이터로 둔다.

```csharp
// Escape/DoorOpenMotion.cs (새 파일) — 문 모습이 열리는 방법(다형성: 맵마다 고름)
public abstract class DoorOpenMotion : ScriptableObject
{
    public float Seconds = 0.8f;
    public abstract void Apply(Transform look, Vector3 size, float t); // t: 0 닫힘 → 1 열림
}

[CreateAssetMenu(menuName = "TagOfChaos/Door Motion/Lift")]  // 위로 올라감(창살문처럼) — 기본
public sealed class LiftDoorMotion : DoorOpenMotion
{
    public override void Apply(Transform look, Vector3 size, float t) =>
        look.localPosition = Vector3.up * (size.y * 1.05f * Mathf.SmoothStep(0f, 1f, t));
}

[CreateAssetMenu(menuName = "TagOfChaos/Door Motion/Swing")] // 경첩으로 옆으로 열림
public sealed class SwingDoorMotion : DoorOpenMotion
{
    public float Angle = 100f;
    public override void Apply(Transform look, Vector3 size, float t) =>
        look.localRotation = Quaternion.Euler(0f, Angle * Mathf.SmoothStep(0f, 1f, t), 0f); // 경첩 = DoorLook 피벗(만들 때 문 한쪽 끝으로 옮김)
}

// Escape/MonsterRoomDoor.cs
[SerializeField] private DoorOpenMotion motion;   // 비어 있으면 Lift 기본
private Transform doorLook; private Vector3 lookSize; private float openT;

// Update: open이면 openT를 0→1로, 아니면 1→0으로(판이 바뀌어 다시 닫힘). 값이 바뀔 때만 Apply
openT = Mathf.MoveTowards(openT, open ? 1f : 0f, Time.deltaTime / motion.Seconds);
motion.Apply(doorLook, lookSize, openT);
doorLook.gameObject.SetActive(openT < 0.999f || !(motion is LiftDoorMotion)); // 다 올라가면 숨김(그리기 비용 0)
```

- 술래방이 무너지면(`MonsterRoomBreak.Broken`) 지금처럼 모습·충돌을 모두 끈다.
- 각 화면이 같은 단계 값으로 같은 연출을 한다. 네트워크 메시지는 추가하지 않는다.
- 맵 4개의 문 모양을 확인해 맵마다 Lift/Swing을 고른다. 고른 결과를 사진으로 보여 주고 확인받는다.
- 문 열리는 소리가 있으면 단계가 바뀌는 순간 한 번 낸다(기존 사운드 목록에서 고름. 없으면 넣지 않음).
- **시험**: `LiftDoorMotion`·`SwingDoorMotion` 0/0.5/1 값 시험. Play Mode에서 쿠키·술래 두 화면 모두 문이 열리는지, 쿠키는 여전히 막히는지 확인한다.

### 62.2 G9 — 먼저 온 사람의 대기실 문지기

```csharp
// Lobby/LobbyGate.cs (새 파일 — 순수)
public static class LobbyGate
{
    // 방 전체가 대기실에 왔는가(먼저 온 사람만 있는 동안은 false) — 가마솥·시작·방 설정 버튼이 같이 쓴다
    public static bool RoomArrived(string roomScene) => string.IsNullOrEmpty(roomScene) || roomScene == SceneNames.GameLobby;
}
// 쓰는 곳: 가마솥 신청(ClaimMonster 보내기 전), 시작 버튼 활성, 방 설정 요청 — 모두 LobbyGate.RoomArrived(RoomSceneFollower.RoomScene())
```

### 62.3 단계 변경
- V3(G1)에 문 연출(§62.1)과 맵별 방향 확인 사진을 넣는다.
- V2(G9)에 `LobbyGate`를 넣는다.

## 63. 진행 기록 (2026-11-27)

### 구현 — ✅ V0~V9 완료

| 항목 | 파일 | 내용 |
|---|---|---|
| V0 | `Temp/r1127_backup/part6/` | 바꾼 기존 스크립트·`LobbyScene`·`HeavenOfBakery`·`GameSceneCore.prefab` 백업 |
| G8 | `Core/IRespawnable.cs` · `MonsterController` · `HideOrSeekPlayer` · `GameManager/FallGuard.cs` · `Escape/MonsterEscapeState.cs` | `IRespawnable.CanRespawn` 추가(술래 = `enabled`, 쿠키 = 항상). `FallGuard`는 `CanRespawn`이 거짓이면 되돌리지 않는다. 죽은 술래의 몸(Rigidbody)을 `isKinematic`으로 멈춘다 |
| G10 | `Monster/DepartureCountdown.cs`(새) · `Monster/MonsterDepartureBanner.cs` · `GameSceneCore.prefab` | 남은 초 = `Ceil(끝 시각 − 지금)`(1~99). 숫자가 바뀔 때만 글을 다시 쓴다. 문구 "술래가 나갔습니다. {0}초뒤에 대기실로 돌아갑니다." |
| G9 | `Net/Core/ISceneSync.cs` · `Net/Photon/PhotonSceneSync.cs` · `ReplicatedSceneSync` · `Core/NetEventCodes.cs` · `Monster/ReturnToLobbyRules.cs`(새) · `Monster/ReturnToLobbyAuthority.cs`(새) · `Lobby/LobbyGate.cs`(새) · `Monster/ResultScreenController.cs` · `Core/RoomSceneFollower.cs` · 문지기 4곳 | 방 주인이 누르면 모두 이동, 다른 사람은 **혼자 먼저**(`Net.Scenes.LoadAway`). 카운트다운이 끝나면 모두 이동. 진행 방장이 아니면 `ReturnToLobbyRequest = 22`로 요청(재전송 포함). 이미 그 씬이면 다시 읽지 않는다. 먼저 온 사람은 방이 올 때까지 걷기·대화만(가마솥·술래 신청·방 설정·판 초기화가 `LobbyGate`로 막힘) |
| G1 | `Escape/MonsterRoomDoorRules.cs`(새) · `Escape/DoorOpenMotion.cs`(새) · `Escape/MonsterRoomDoor.cs` | 모습 전용 `DoorLook`(경첩 `DoorHinge`)만 0.8초에 열리고, 쿠키를 막는 충돌체는 제자리. 모든 화면이 같은 단계 값으로 같은 연출(네트워크 메시지 없음) |
| G4 | `Escape/Giant/BreakReactors.cs`(새) · `DestructibleCatalog` · `DestructionNet.SetBroken` · `Audio/AmbientEmitter.cs` · `Environment/FountainWater.cs` | `IBreakReactor` 부품을 모아 부서질 때 함께 끈다(파티클 = 멈추고 지움, 환경음 = 침묵, 물 흐름 = 끔). 되살아나면 다시 켠다 |
| G3 | `Escape/GumStuckStyle.cs`(새) · `Escape/GumBodyTint.cs`(새) · `Escape/GumTrapPresenter.cs` | 키에 비례한 덩어리(지름 0.25h·높이 0.17h)·껌 줄(0.018h~0.075h). 진한 보라 재질(발광·광택). 몸 전체를 `MaterialPropertyBlock`으로 보라(최대 75%)에 물들이고 3.5초 동안 옅어진다 |
| G2 | `Lobby/LobbyNickname.cs`(새) · `Lobby/LobbyPanelStack.cs`(새) · `Lobby/LobbyController.cs` · `LobbyScene` | 닉네임·스파이 칸을 씬에서 지움. Steam = 프로필 이름, Photon·Local = PC마다 저장되는 `Player####`. 방 이름 칸(410)을 빠른 참가 옆 첫 줄로. 보이는 줄만 쌓고 남은 높이를 방 목록에 준다 |
| G5·G6 | `Escape/StairPlane.cs`(새) · `Editor/Maps/StairCollisionFitter.cs`(새) · `Editor/Maps/HobRampMouth.cs`(새) · `HobButterIsland` · `HeavenOfBakery` 씬 | 밀농장 입구 계단: 땅(48.05 m)에서 위 바닥(50.74 m)까지 곧은 경사판(`COL_FIT_WheatMill_Entry`, 약 33°, 계단 발 선 실측 값) + 위 바닥 줄 단위 조각(`_Floor`, 윗면 50.74 m). 보이는 디딤판과 어긋남 최대 0.6 m(예전 충돌은 1.2 m 묻힘). 경사로 입구를 막던 섬 가장자리 울타리 충돌체(Ramp_S 2개·Ramp_SW 1개)를 열었다 |
| G7 | `Escape/Giant/GiantWarpGuard.cs`(새) · `Escape/Giant/GiantBrain.cs` | 순간이동 전에 대상이 있는 구역 가장자리 8곳 중 걸어서 갈 수 있는 곳으로 먼저 걷는다. 그래도 못 가면 진단 로그 `[Giant] Unreachable goal ...`를 남기고 순간이동 |
| 시험 | `Assets/Editor/Tests/Request1127Part6Tests.cs`(새) | `Request1127Part6Tests` + `SceneAwayTests` |

**계획과 다른 점**
- G9: "먼저 대기실로" 기능을 별도 클래스(EarlyReturn) 대신 **장면 동기화 인터페이스**(`ISceneSync.LoadAway` / `IsAway`)에 넣었다. Photon(`PhotonSceneSync`)과 Steam·Local(`ReplicatedSceneSync`)이 각자 구현하므로 스위치를 바꿔도 같은 동작이다. 방 주인·진행 방장은 씬과 무관하게 정해지므로 먼저 이동해도 바뀌지 않는다.
- G1: `DoorOpenMotion`을 ScriptableObject 대신 **보통 클래스**(`VerticalDoorMotion` Sink/Lift, `SwingDoorMotion`)로 만들고 문마다 `openStyle` 값으로 고른다(에셋 파일 없음). 5개 맵 모두 기본 **Sink**(땅으로 내려감). 맵마다 닫힘/반쯤 열림 사진으로 확인했다(사탕 숲·진저브레드·초콜릿 공장·놀이공원 = 창살·철문이 땅으로 내려감, 하늘 빵집 = 문 모델이 내려감). 모두 자연스러워 Lift/Swing은 쓰지 않았다(코드는 있음).
- G6: 원인은 본관 계단 상자가 아니라 **Ramp_S 경사로 입구의 섬 가장자리 울타리 충돌체**(`COL_Fence_173/174`)였다. 본관 계단 걷기 검사에서는 막힘·묻힘이 없었다.
- G5: 처음에는 "묻히는 칸"에 평면을 맞추고 아래 땅·위 바닥에 줄 단위 조각을 깔았다. 그런데 전체 EditMode의 통행 시험(`TestMap_BuildingsAndExitsReachable("HeavenOfBakery")`)이 Building_Q3(밀농장) 수리 자리에 길이 없다고 잡았다. 원인은 두 가지였다. ① 49.1 m를 땅으로 보았지만 실제로는 첫 디딤판이다(첫 턱이 1 m, 실제 땅은 48.05 m). 그래서 그 높이에 깐 조각이 땅에서 1 m 턱이 됐다. ② 묻히는 칸만으로 맞춘 평면이 11°로 너무 완만해 계단 아래 끝이 땅보다 2 m 떴다.
  → 아래 조각을 없앴다. 경사판은 실측한 계단 발 선(166.3,−83.4)~(163.0,−89.6)보다 1 m 앞의 땅에서 시작해 3.15 m 뒤 위 바닥까지 곧게 오른다. 위 조각 윗면은 정한 바닥 높이로 맞췄다(가장 높은 칸에 맞추면 0.12 m 떠서 턱이 생겼다). 예전 코드(`BuildPlate`·예전 `WheatMill` 값)는 주석으로 남겼다.
- G7: 재현되지 않았다. 비닐하우스는 소품 단위라 충돌체가 이미 거대 괴물 길 찾기에서 빠져 있다. 그래서 안전장치(가장자리로 걷기)와 진단 로그만 넣었다.
- G3: 실행 중 스킨 경계가 작게 잡히는 경우가 있어, 키 = max(스킨 경계 높이, 2.06 × 루트 크기)로 정했다(술래 6.5 m, 쿠키 2.1 m).

### 검증

- **컴파일**:
  - 개발 정의: 오류·경고 0.
  - 출시 정의(NET_PHOTON 뺀 NET_STEAM): 오류 0.
  - 정의는 원래 값으로 되돌렸고, 되돌린 뒤 다시 컴파일해 Console 0을 확인했다. 에디터 NetMode는 `steam` 그대로다.
- **EditMode**:
  - 전체 797개 중 793개 통과. 실패 4개 중 3개는 이번 변경과 무관하다:
    - Request1107(거대 괴물 확률 1.0)과 Request1122(음악 길이)는 원래부터 실패하던 것이다.
    - EscapeTests의 최소 인원 4는 2인 시험용으로 2로 바꿔 둔 값 때문이다(출시 전 되돌릴 일 목록).
  - 나머지 1개(`TestMap_BuildingsAndExitsReachable("HeavenOfBakery")`, 밀농장)는 G5 때문에 생긴 것이다. 위 "계획과 다른 점"처럼 고쳤다. 다시 돌린 관련 시험(통행 2·맵 구성 5·`Request1127Part6Tests`·`SceneAwayTests`) **25/25** 통과.
  - 고친 뒤 밀농장 둘레 40 m 구역을 같은 규칙(쿠키 몸·0.45 m 오르기·턱/경사 판정)으로 따로 훑었다. 땅(48.0)에서 수리 자리(51.97)까지 이어지고, 경사판을 끄면 예전 묻힌 충돌로도 이어진다(퇴행 없음).
- **Play Mode (Photon 오프라인)**:
  - G1(사탕 숲, 쿠키): 준비 단계 = 닫힘·보임·충돌 켜짐. 사냥 단계 = 열림 1.0·모습 숨김. 쿠키를 막는 충돌체는 그대로 켜져 있다. 5개 맵 문 사진(닫힘/반쯤 열림) 확인.
  - G3(사탕 숲, 술래): 키 6.55 m → 덩어리 기본 크기 1.72배(지름 1.64 m), 껌 줄 굵기 키에 비례, 진한 재질 `GumStuck_Vivid`. 쿠키 키는 2.11 m.
    - 처음 잰 덩어리 크기가 작았던(1.03) 것은 껌이 시간에 따라 줄어드는(0.5 + 0.5k) 중에 늦게 읽었기 때문이다. 기본 크기(`GooBase`)는 계산대로였다.
  - G4(놀이공원): 분수 4개 모두 부수기 전 = 물 흐름 켜짐, 파티클 5종 재생. 부순 뒤 = 물 흐름 꺼짐, 파티클 5종 정지·0개, 환경음 침묵.
  - G8(사탕 숲, 술래): 죽은 뒤 `enabled=False`, `CanRespawn=False`, 몸 `isKinematic=True`. 맵 아래로 떨어뜨려도 되돌리기(순간이동 소리) **0회**.
  - G9(사탕 숲, 결과 화면):
    - 방 주인이 누름 → 방 전체가 대기실로 이동, 방 주인 번호 그대로, Console 0.
    - 혼자 먼저 이동(방의 씬 = 맵) → 대기실을 열고 `IsAway=True`. 문지기 닫힘(`RoomArrivedNow=False`), 판 초기화 안 함(단계 Result 유지). 방의 씬이 나를 맵으로 끌고 가지 않는다.
    - 그 뒤 방이 대기실로 오면 다시 읽지 않고 `IsAway=False`, 문지기 열림, 단계 Lobby.
  - G10(사탕 숲, 쿠키): 실제 이탈 감지 경로(오프라인 시험 스위치 `DebugCheckOffline` + 방에 없는 술래 번호)로 "술래가 나갔습니다. 4초뒤에… → 1초뒤에…" 뒤 GameLobbyScene으로 이동.
- **Play Mode (로비)**:
  - Photon: 닉네임·스파이 칸 없음. 방 이름 칸 410 폭 첫 줄. 이름 = 자동 `Player####`. 방 목록 높이 440.
  - Steam: 이름 = Steam 프로필 이름(자동 이름 아님). 지역 줄이 없어 설정 상자가 48로 줄고 방 목록 높이 492. Console 0.
- **Console**: 시험 동안 나온 것은 에디터 첫 로드의 멈춤 감시(`[Stall]`, 원래부터 있음)와 하늘 빵집을 열 때 Unity 내부 메모리 경고(`JobTempAlloc`, 엔진 내부) 뿐이다. 이번 코드에서 나온 오류·경고는 없다.

### 두 PC 체크리스트 (사용자)
1. G1: 쿠키 화면에서도 사냥 시작 때 술래방 문이 내려가며 열리는지, 쿠키는 여전히 못 들어가는지.
2. G9: 술래가 된 방 주인이 결과 화면에서 "로비로 이동"을 누르면 모두 바로 이동하는지. 방 주인이 아닌 사람이 누르면 그 사람만 먼저 가고, 가마솥·시작이 막혀 있다가 방이 오면 열리는지. 그동안 방 주인 표시가 바뀌지 않는지.
3. G10: 술래가 나가면 5·4·3·2·1 뒤 대기실로 가는지.
4. G2: Steam 로비에서 방 목록이 넓어졌는지, 이름이 Steam 프로필 이름인지.
5. G3: 껌 수류탄에 맞은 술래 발에 큰 보라 껌이 붙고 몸이 보랏빛이 되는지.
6. G4: 놀이공원 분수를 부수면 물·소리가 멈추는지.
7. G5·G6: 밀농장 계단, Ramp_S 경사로에서 묻힘·막힘이 없는지.
8. G8: 거대 괴물에게 죽은 술래가 관전할 때 순간이동 소리가 더 나지 않는지.

---

# 7부 — 방 인원 경고 문구를 설정값으로 (2026-11-27) — ✅

- **요청**: 방을 만들 때 인원이 범위를 벗어나면 "최소 `MinPlayers`명, 최대 `MaxPlayers`명 까지 가능합니다."로 보여 준다.
- **원인**: 경고 문구가 인스펙터에 고정 글자("4명 미만, 6명 이상은 할 수 없습니다")로 들어 있어 설정값(시험용 2~5)과 달랐다.
- **변경**:
  - `Lobby/RoomSettingField.cs`: `FormatRange(message, Stepper.Min, Stepper.Max)`로 `{0}`=최소, `{1}`=최대를 끼운다. 인원 칸 Stepper는 `GameSettings.Current.MinPlayers/MaxPlayers`로 만든다. 중괄호가 잘못되면 원래 문구를 보여 준다. 예전 줄은 주석으로 남겼다.
  - 인원 칸 문구를 `"최소 {0}명, 최대 {1}명 까지 가능합니다."`로 바꿨다. 바꾼 곳은 `LobbyPanel.prefab`(로비 방 만들기)과 `GameLobbyScene`(대기실 방 설정)이다. 스파이 칸 문구는 그대로다.
  - 백업: `Temp/r1127_backup/part7/`.
- **검증**:
  - 컴파일 오류 0.
  - Play Mode(LobbyScene, Photon): 99를 넣으면 5로, 1을 넣으면 2로 되돌아가고 경고 "최소 2명, 최대 5명 까지 가능합니다."가 뜬다.
  - Console에는 원래 있던 에디터 첫 로드 멈춤 감시(`[Stall]`)만 나왔다. 출시 전 MinPlayers를 4로 되돌리면 "최소 4명"이 된다.


---

# 8부 — 하늘 빵집 Ramp_S 입구의 보이지 않는 울타리 충돌체 제거 (2026-11-27) — ✅

- **현상**: 경사로(Ramp_S) 입구 오른쪽 땅에 NavMesh가 없고 플레이어도 지나가지 못했다.
- **원인**: 섬 가장자리 울타리 충돌체 `Map/Rim/Colliders/COL_Fence_176`(보이지 않는 6 m 상자)이 보이는 울타리가 없는 입구 한가운데(x −8.4~−6.4)에 남아 있었다.
  - 6부 G6 도구(`HobRampMouth`)가 입구를 경사로 중심선 ±2 m로만 보아 173·174만 열고 176을 놓쳤다. 실제 입구 폭은 약 9 m다.
- **조치**(사용자 지시 "막혀 있는 충돌체는 없애줘"): `COL_Fence_176`을 씬에서 지우고 저장했다. 백업은 `Temp/r1127_backup/part8/HeavenOfBakery.unity`.
- **검증**:
  - 그 자리에서 몸 크기 캡슐이 앞쪽·앞 왼쪽으로 6 m 막힘 없이 지나간다. 오른쪽은 사용자 울타리 자리 `COL_Fence_177`과 채움 벽 `COL_FenceFill`이 그대로 막는다.
  - 하늘 빵집 통행·맵 구성 시험과 6부 시험 23/23 통과.
- **남은 점**: 섬 가장자리 충돌체를 다시 만드는 편집 도구를 다시 실행하면 176이 되살아날 수 있다.

---

# 9부 — 대기실 녹음기가 엄청 커지거나 안 보임 (2026-11-27)

> 상태: **✅ 구현·검증 완료**(사용자 승인 2026-11-27 — A안: 캐릭터 뿌리 아래 소켓). 진행 기록 §73.

## 64. 현상 (Steam 멀티, 사용자 보고)

- 판을 마치고 대기실로 돌아오면 술래였던 사람의 녹음기가 **엄청 크게** 보인다.
- 사람마다 다르다. 새로 들어온 사람에게는 커 보이고, 어떤 사람에게는 **안 보인다**.
- 그 사람이 **캐릭터를 바꾸면 녹음기가 사라진다**.
- `Player.log`(그 판의 술래 PC): 오류·예외 없음. 대기실마다 `Spawned cookie` → `[LobbyRecorder] Gave the glue recorder to the local cookie.` 순서는 정상이다. 다른 사람 화면의 녹음기 표시(`LobbyToolPresenter`)는 로그를 남기지 않는다.

## 65. 코드 추적 (실제 코드)

### 65.1 녹음기를 그리는 곳 — `Lobby/LobbyRecorder.cs` `LobbyToolPresenter`

```csharp
// 179~186행: 처음 한 번 찾은 Animator·손을 계속 쓴다
private bool FindParts()
{
    if (animator == null) animator = GetComponentInChildren<Animator>();
    ...
    if (hand == null && animator.isHuman) { hand = animator.GetBoneTransform(HumanBodyBones.RightHand); forearm = ...; }
    return true;
}

// 214~231행: 그 순간의 손 뼈 "아래"에 모델을 만든다. 같은 도구면 다시 만들지 않는다
private void Show(byte tool)
{
    if (tool == shownTool && (tool == 0 || model != null)) return;
    ...
    model = EscapeVisuals.CreateItemModel(item, hand);          // = Instantiate(prefab, hand, false) — 배율 보정 없음
    if (item.HeldScale != 1f) model.transform.localScale *= item.HeldScale;
}
```

- `Show`는 `LTool`(녹음기를 들었다는 정보)이 바뀔 때만 부른다(`Start`, `OnPlayerStateChanged`).
- **캐릭터 모델이 바뀌어도 다시 부르지 않고**, 손 뼈도 다시 찾지 않는다.

### 65.2 캐릭터 모델 바꾸기 — `Unit/CharacterModelSwap.cs` · `Unit/PlayerSkinApplier.cs`

- **언제 바꾸나**: `PlayerSkinApplier`는 `Awake`에서, 그리고 `SkinIndex`(플레이어)·`CharacterAssignments`(방) 정보가 바뀔 때 `CharacterModelSwap.Apply`를 부른다.
- **쿠키가 아닌 캐릭터로 바꿀 때**: 쿠키 뼈대(`Armature`)를 **끄고**(`SetActive(false)`) `CharacterModel` 아래에 새 모델을 붙인다. 그다음 아바타를 바꾸고 `Rebind`한다.
- **쿠키로 돌아갈 때**: 붙어 있던 `CharacterModel`을 **지운다**(`Destroy`).

### 65.3 손 뼈 배율 실측 (에디터, 임시 인스턴스)

| 캐릭터 | 오른손 뼈 세계 배율 |
|---|---|
| 쿠키 | **1** |
| 마카롱 할아버지·몽블랑백작·에이드공주·붕어빵 소년 (`CHR_*`) | **100** |

- 녹음기 프리팹의 배율은 100(FBX cm 단위)이고 `HeldScale`은 2다.
- 쿠키 손 아래에서는 맞는 크기다. 다른 캐릭터 손 아래에서는 **100배**가 된다.

### 65.4 게임 안 손 아이템은 이미 해결돼 있다 — `Escape/HeldItemPresenter.cs`

- 모델을 **캐릭터 뿌리 아래 소켓**(`CarriedItemSocket`)에 만든다. 그래서 크기가 손 뼈 배율을 따르지 않는다.
- 위치만 `LateUpdate`에서 손을 따라간다.
- `RefreshBones()`가 `animator.avatar`가 바뀌면 손 뼈를 다시 찾는다(32~51행).

## 66. 근본 원인

1. 대기실 녹음기는 **손 뼈의 자식**이다. 그래서 크기가 어느 캐릭터 뼈대에 붙었느냐(배율 1 또는 100)에 따라 달라진다.
2. 녹음기를 만든 뒤 **캐릭터 모델이 바뀌면 처리하지 않는다**. 그래서 화면마다 "녹음기 정보"와 "캐릭터 정보"가 도착한 순서에 따라 결과가 갈린다.

| 그 화면에서의 순서 | 결과 |
|---|---|
| 캐릭터가 이미 `CHR_*`인 뒤 녹음기 표시 | `CHR_*` 손(×100) 아래 → **엄청 큼** |
| 녹음기 표시 → 그 뒤 `CHR_*`로 바뀜 | 꺼진 쿠키 뼈대 아래에 남음 → **안 보임** |
| `CHR_*` 손 아래 → 쿠키로 바뀜 | `CharacterModel`과 함께 지워짐 → **사라짐**(`shownTool`이 같아 다시 안 만듦) |

- **술래였던 사람에게 잘 생기는 이유**: 대기실로 돌아오면 판의 배정(`CharacterAssignments`)이 지워져 그 사람이 고른 캐릭터로 **다시 바뀐다**.
- **새로 들어온 사람에게 잘 생기는 이유**: 녹음기 정보와 캐릭터 정보를 한꺼번에 받는다. 둘 중 무엇이 먼저 처리되느냐에 따라 결과가 갈린다.

## 67. 설계 — 객체지향 4특성 · 스위치 고려

**방향**: 게임 안 손 아이템(`HeldItemPresenter`)과 같은 방식으로 맞춘다.
- 모델은 **캐릭터 뿌리 아래 소켓**에 둔다. 크기가 캐릭터 뼈대와 무관해진다.
- 손 뼈는 **아바타가 바뀔 때마다 다시 찾는다**.
- 모델이 사라지면 **다시 만든다**.

| 특성 | 적용 |
|---|---|
| **캡슐화** | `CharacterBones`가 뼈 찾기와 "아바타가 바뀌었는지"를 숨긴다. `LobbyHeldModel`이 모델·크기 측정·따라가기 계산을 숨긴다. 표시 담당(`LobbyToolPresenter`)은 순서만 정한다 |
| **추상화** | `ILobbyToolLook`: 도구가 어떤 모습으로 손에 들리는지(만들기). 표시 담당은 도구 종류를 모른다 |
| **상속** | `LobbyToolLookBase`(아이템 정의로 만들고 `HeldScale`·세운 회전·크기를 재는 공통 절차) → `RecorderLook`(녹음기 아이템 ID만 정함) |
| **다형성** | `LobbyToolLook.For(toolId)`가 도구 번호(`LTool`)에 맞는 모습을 돌려준다(1 = 녹음기, 0 = 없음). 대기실 도구가 늘면 클래스 하나만 더한다 |

**스위치(Photon ↔ Steam)**:
- 네트워크 메시지·키를 하나도 더하지 않는다.
- 이미 두 방식이 똑같이 복제하는 공유 상태(`LTool`·`LRec`·`SkinIndex`·`CharacterAssignments`, `Net.State`)만 읽는 **화면별 표시** 수정이다.
- 정보가 어떤 순서로 도착하든 결과가 같아지도록, 순서 대신 **지금 상태**(아바타·모델이 살아 있는지)를 매 프레임 확인한다. Steam(방장이 전달) / Photon(서버 전달) 중 무엇이든 같다.

## 68. 코드 스니펫

### R1. `Unit/CharacterBones.cs` (새 파일 — 순수 C#)

```csharp
using UnityEngine;

// 캐릭터 손 뼈(Request1127 9부). 캐릭터 모델 교체(CharacterModelSwap)는 아바타를 바꾸고 Rebind한다 — 아바타가 바뀌면 뼈를 다시 찾는다.
// 매 프레임 불러도 아바타 참조 비교 한 번(HeldItemPresenter.RefreshBones와 같은 규칙).
public sealed class CharacterBones
{
    private readonly Animator animator;
    private Avatar seen;

    public CharacterBones(Animator animator) { this.animator = animator; }

    public Transform RightHand { get; private set; }
    public Transform RightForearm { get; private set; }
    public int Version { get; private set; } // 뼈를 다시 찾을 때마다 +1(시험·로그용)

    // 아바타가 바뀌었으면 뼈를 다시 찾고 true
    public bool Refresh()
    {
        if (animator == null || animator.avatar == seen) return false;
        seen = animator.avatar;
        RightHand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
        RightForearm = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightLowerArm) : null;
        Version++;
        return true;
    }

    // 따라갈 수 있는 손인가(꺼진 쿠키 뼈대·지워진 모델의 손은 아니다)
    public bool Usable => RightHand != null && RightForearm != null && RightHand.gameObject.activeInHierarchy;
}
```

### R2. `Lobby/LobbyToolLook.cs` (새 파일 — 모습·손 모델)

```csharp
using UnityEngine;

// 대기실 손 도구의 모습(Request1127 9부). 추상화: 표시 담당은 도구 종류를 모르고 이것만 부른다.
public interface ILobbyToolLook
{
    LobbyHeldModel Build(Transform socket); // 소켓(캐릭터 뿌리 아래) 아래에 만든다 — 만들 수 없으면 null
}

// 공통 절차(상속): 아이템 정의로 모델을 만들고 HeldScale을 곱하고 세운 모습에서 크기를 잰다
public abstract class LobbyToolLookBase : ILobbyToolLook
{
    protected abstract string ItemId { get; }

    public LobbyHeldModel Build(Transform socket)
    {
        ItemSO item = EscapeCatalogSO.Current != null ? EscapeCatalogSO.Current.Find(ItemId) : null;
        if (item == null || item.ModelPrefab == null || socket == null) return null;
        GameObject go = EscapeVisuals.CreateItemModel(item, socket);       // 소켓 = 뿌리 아래 → 크기가 손 뼈 배율과 무관
        if (item.HeldScale != 1f) go.transform.localScale *= item.HeldScale;
        go.name = "Lobby" + ItemId;
        return new LobbyHeldModel(go, item.ModelPrefab.transform.localRotation);
    }
}

public sealed class RecorderLook : LobbyToolLookBase { protected override string ItemId => "Recorder"; }

// 다형성: 도구 번호(LTool) → 모습
public static class LobbyToolLook
{
    private static readonly ILobbyToolLook Recorder = new RecorderLook();
    public static ILobbyToolLook For(byte toolId) => toolId == LobbyRecorderTool.RecorderId ? Recorder : null;
}

// 손에 든 모델 하나(캡슐화): 세운 모습 기준 크기·가운데를 기억하고, 손을 따라가는 계산을 가진다(예전 LateUpdate 계산을 옮김)
public sealed class LobbyHeldModel
{
    private readonly GameObject go;
    private readonly Quaternion baseRotation;
    private readonly float halfHeight;
    private readonly Vector3 localCenter;

    public LobbyHeldModel(GameObject model, Quaternion prefabRotation)
    {
        go = model;
        baseRotation = prefabRotation;
        go.transform.rotation = baseRotation;                            // 세운 모습 기준으로 잰다
        halfHeight = MeasureHalfHeight(go, out Vector3 worldCenter);
        localCenter = go.transform.InverseTransformPoint(worldCenter);
    }

    public bool Alive => go != null;
    public float HalfHeight => halfHeight;

    // 애니메이션이 끝난 뒤(LateUpdate): 주먹 끝 위에 세워 들고, 입에 댈 때는 주먹에 조금 꽂는다(§109 규칙 그대로)
    public void Follow(Vector3 elbow, Vector3 wrist, Vector3 bodyForward)
    {
        Vector3 tip = LobbyToolPresenter.FistTip(elbow, wrist);
        Vector3 dir = (tip - wrist).normalized;
        float upward = Mathf.Max(0f, (dir.y - 0.5f) * 2f);
        Vector3 at = tip + Vector3.up * halfHeight * 0.9f - dir * halfHeight * 1.6f * upward;
        Vector3 fwd = Vector3.ProjectOnPlane(bodyForward, Vector3.up);
        go.transform.rotation = Quaternion.LookRotation(fwd.sqrMagnitude > 1e-4f ? fwd : Vector3.forward, Vector3.up) * baseRotation;
        go.transform.position += at - go.transform.TransformPoint(localCenter);
    }

    public void Dispose() { if (go != null) Object.Destroy(go); }

    // 예전 LobbyToolPresenter.HalfHeight를 옮김(메시 경계 8 꼭짓점 → 세계 높이)
    private static float MeasureHalfHeight(GameObject g, out Vector3 center) { /* 기존 코드 그대로 */ }
}
```

### R3. `Lobby/LobbyRecorder.cs` `LobbyToolPresenter` — 바꾸는 부분 (예전 줄은 주석)

```csharp
// private Transform hand, forearm;
// private GameObject model;
// private float modelHalfHeight; private Quaternion modelBaseRotation; private Vector3 modelLocalCenter;
private CharacterBones bones;
private Transform socket;        // 캐릭터 뿌리 아래(Request1127 9부) — 손 뼈 배율(쿠키 1, 다른 캐릭터 100)을 따르지 않게
private LobbyHeldModel held;     // 지금 손에 든 모습(없으면 null)

private bool EnsureRig()
{
    if (animator == null) animator = GetComponentInChildren<Animator>();
    if (animator == null || animator.runtimeAnimatorController == null) return false;
    if (bones == null) bones = new CharacterBones(animator);
    if (bones.Refresh()) { layer = animator.GetLayerIndex(LayerName); playing = null; } // 새 몸: 층 번호·재생 상태를 다시
    if (socket == null) { socket = new GameObject("LobbyToolSocket").transform; socket.SetParent(transform, false); }
    return true;
}

private void Show(byte tool)
{
    // if (tool == shownTool && (tool == 0 || model != null)) return;
    if (tool == shownTool && (tool == 0 || held != null && held.Alive)) return;
    shownTool = tool;
    held?.Dispose();
    held = null;
    ILobbyToolLook look = LobbyToolLook.For(tool);
    if (look == null || !EnsureRig()) return;
    held = look.Build(socket);
}

private void LateUpdate()
{
    if (shownTool == 0 || !EnsureRig()) return;          // EnsureRig 안에서 아바타가 바뀌었으면 손을 새 뼈로
    if (held == null || !held.Alive) Show(shownTool);    // 혹시 지워졌으면 다시(같은 도구여도)
    if (held == null || !bones.Usable) return;
    held.Follow(bones.RightForearm.position, bones.RightHand.position, transform.forward);
    if (layer >= 0 && animator.GetLayerWeight(layer) < 1f) animator.SetLayerWeight(layer, 1f);
}

private void OnDestroy() { held?.Dispose(); }
```

- `ApplyLayer`·`FistTip`·`Read`·`Refresh`(속성 읽기)는 그대로 둔다. `FindParts`는 `EnsureRig`로 바꾸고 예전 몸통은 주석으로 남긴다.
- 매 프레임 하는 일은 아바타 참조 비교 한 번, 모델이 살아 있는지 확인 한 번, 위치 계산뿐이다. 새로 생기는 할당은 없다.

## 69. 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| L0 | 백업(`LobbyRecorder.cs`) | ✅ |
| L1 | `CharacterBones` + 시험 | ✅ |
| L2 | `ILobbyToolLook`·`LobbyToolLookBase`·`RecorderLook`·`LobbyHeldModel` + 시험 | ✅ |
| L3 | `LobbyToolPresenter`를 소켓·뼈 다시 찾기·다시 만들기로 바꿈(예전 줄 주석) | ✅ |
| L4 | 컴파일·Console + EditMode 시험 | ✅ |
| L5 | Play Mode(Photon 오프라인·Steam): 캐릭터 0~4 바꾸기·순서 바꿔 보기 + 진행 기록 | ✅ |

## 70. 시험

### EditMode — `Request1127Part9Tests`

1. `CharacterBones`
   - 쿠키 → `CHR_Macaron`으로 바꾼 뒤 `Refresh()`가 true다. 손이 새 모델의 손이다(쿠키 뼈대 아래가 아님).
   - 같은 아바타에서 다시 부르면 false다.
2. **크기가 캐릭터와 무관**: 캐릭터 0~4 각각에서 녹음기 렌더러 세계 높이가 쿠키 때와 ±5% 안이다(지금은 ×100).
3. **순서 바꿔 보기**
   - 녹음기 표시 → 캐릭터 바꿈: 녹음기가 보이고(`activeInHierarchy`) 새 손을 따라간다.
   - 캐릭터 바꿈 → 녹음기 표시: 같은 결과다.
4. **바꿈 반복**(쿠키 → 마카롱 → 쿠키 → 붕어빵): 매번 녹음기가 살아 있고 크기가 같다.
5. `LobbyToolLook.For(0) == null`, `For(1) is RecorderLook`.

### Play Mode

- **Photon 오프라인 대기실**(GameLobbyScene)
  - 내 `SkinIndex`를 0 → 1 → 0 → 4로 바꿔 가며 녹음기 높이와 보임 여부를 잰다.
  - 녹음 중(`LRec`)에 캐릭터를 바꿔도 입에 대는 자세가 이어지는지 본다.
- **Steam**: 대기실에서 같은 확인을 하고 Console 0을 본다.
- **두 PC 체크리스트(사용자)**
  1. 판을 마치고 대기실로 돌아왔을 때 모두의 녹음기가 같은 크기인지
  2. 새로 들어온 사람 화면에서도 같은지
  3. 캐릭터를 바꿔도 녹음기가 남아 있는지

## 71. 위험과 대처

| 위험 | 대처 |
|---|---|
| 소켓을 뿌리 아래로 옮기면 쿠키 녹음기 크기도 바뀔까 | 쿠키 손 배율 = 1 = 뿌리 배율이라 쿠키는 지금과 같은 크기다(시험 2에서 쿠키 기준값으로 확인) |
| `Rebind` 직후 같은 프레임에 뼈를 찾으면 옛 뼈를 볼까 | `CharacterModelSwap`이 옛 모델을 떼고(`SetParent(null)`) 쿠키 뼈 이름을 바꾼 뒤 Rebind한다. `HeldItemPresenter.RefreshBones`가 같은 방식으로 이미 동작 중 |
| 다시 만들기가 매 프레임 반복될까 | 만들 수 없는 경우(아이템 정의 없음)는 `look.Build`가 null이다. 그 경우 `shownTool`을 그대로 두고 다음 `LTool` 변경 때만 다시 시도하도록, 만들기 실패를 기억하는 값 하나를 둔다 |

## 72. 확인 질문

- Q1. 게임 안 손 아이템(`HeldItemPresenter`)의 뼈 다시 찾기도 `CharacterBones`로 합칠까요? 같은 규칙을 한 곳에 두는 장점이 있지만, 이번 문제와 무관한 파일을 건드리게 돼요. **추천: 이번에는 대기실만 고치고, 합치기는 나중에.**

## 73. 진행 기록 (2026-11-27)

### 구현 — ✅ L0~L5 완료

| 파일 | 내용 |
|---|---|
| `Unit/CharacterBones.cs` (새) | 순수 C#. 처음, 그리고 `animator.avatar`가 바뀔 때마다 오른손·오른 아래팔 뼈를 다시 찾는다(`Refresh`, `Version`). `Usable` = 손이 켜진 뼈대에 있음 |
| `Lobby/LobbyToolLook.cs` (새) | `ILobbyToolLook`(추상화) · `LobbyToolLookBase`(아이템 정의 → 소켓 아래 모델 + `HeldScale`) · `RecorderLook`(상속) · `LobbyToolLook.For(toolId)`(다형성) · `LobbyHeldModel`(캡슐화: 모델·세운 높이·가운데·`Follow`·`Dispose`, 예전 `HalfHeight`를 `MeasureHalfHeight`로 옮김) |
| `Lobby/LobbyRecorder.cs` `LobbyToolPresenter` | 녹음기를 손 뼈 대신 캐릭터 뿌리 아래 `LobbyToolSocket`에 둔다. `EnsureRig`가 아바타가 바뀌면 손을 새 뼈로 바꾸고 층을 다시 켠다. `LateUpdate`가 모델이 사라졌으면 다시 만든다(만들 수 없던 도구는 `failedTool`로 기억해 매 프레임 시도하지 않음). 예전 `FindParts`·`HalfHeight`·`Show`·`LateUpdate`·필드·`OnDestroy`는 주석으로 남겼다 |
| `Assets/Editor/Tests/Request1127Part9Tests.cs` (새) | 7개 — 뼈 다시 찾기, 캐릭터 5종 크기 같음, 표시→바꿈, 바꿈→표시, 바꿈 반복, 도구 0이면 치움, `For` 다형성 |

- **스위치(Photon ↔ Steam)**: 네트워크 메시지·키를 하나도 더하지 않았다. 공유 상태(`LTool`·`LRec`·`SkinIndex`·`CharacterAssignments`)만 읽고, 도착 순서와 관계없이 매 프레임 지금 상태(아바타·모델이 살아 있는지)로 맞춘다.
- **백업**: `Temp/r1127_backup/part9/LobbyRecorder.cs`.
- **계획과 다른 점**: `CharacterBones.Refresh`가 처음 한 번은 아바타 비교 없이 뼈를 찾게 했다(`looked`). 아바타가 처음부터 null인 경우에도 첫 호출에 손을 찾기 위해서다. 시험·Play Mode용 읽기 속성(`Held`·`Bones`)과 `ShowForTest`를 더했다.

### 검증

- **컴파일**: 오류·경고 0.
- **EditMode**:
  - `Request1127Part9Tests` 7/7 통과.
  - 관련 시험(Request1029 캐릭터 교체 · Request109 대기실 녹음기 · Request1118)을 포함해 38/38 통과.
- **Play Mode — 대기실(GameLobbyScene)에서 내 캐릭터를 0 → 1 → 0 → 4 → 2로 바꾸고, 녹음 중(`LRec`)에 3으로 바꿈**:

| 방식 | 녹음기 높이 | 보임 | 부모 | 손과 거리 | 들기 층 |
|---|---|---|---|---|---|
| Photon 오프라인 | 모든 캐릭터 **0.368 m** | 늘 보임 | `LobbyToolSocket` | 0.22~0.34 m | Hold, 녹음 중 바꿔도 ToMouth 유지 |
| Local | 0.368 m | 늘 보임 | `LobbyToolSocket` | 0.22~0.34 m | 같음 |
| Steam(실제 로비 생성 → 대기실) | 0.368 m | 늘 보임 | `LobbyToolSocket` | 0.22~0.34 m | 같음 |

  - 캐릭터를 바꿀 때마다 `CharacterBones.Version`이 1씩 올랐다. 손을 새 뼈로 다시 찾았다는 뜻이다.
  - 예전 코드였다면 쿠키가 아닌 캐릭터 손 아래에서 100배로 커졌을 것이다.
- **Console**: 에디터 첫 로드 멈춤 감시(`[Stall]`)와 에디터 창이 뒤에 있을 때의 저속 안내(`[MasterFrame]`)만 나왔다. 원래부터 있던 것이고 이번 코드에서 나온 오류·경고는 없다. 에디터 NetMode는 `steam`으로 되돌렸다.

### 두 PC 체크리스트 (사용자) — §70과 같음
1. 판을 마치고 대기실로 돌아왔을 때 모두의 녹음기가 같은 크기인지
2. 새로 들어온 사람 화면에서도 같은지
3. 캐릭터를 바꿔도 녹음기가 남아 있는지


---

# 10부 — 시작할 때 역할 카드 공개 연출 (2026-11-28)

## 74. 요청

- 지금은 스파이만 왼쪽 위에 "SPY" 표시와 "당신은 스파이" 알림이 뜬다.
- 바꾸고 싶은 것: **술래를 뺀 모두**의 화면 가운데에 **카드 뒷면**이 나오고, **2초 뒤 앞면으로 뒤집히면서** 각자 **스파이 / 도망자(러너)** 카드가 보인다.
- 앞면이 나오면 **은은하게 반짝이는 파티클**을 넣는다.
- 그림: `Assets/01. Sprites/`에 사용자가 넣은 3장.

| 파일 | 크기 | 투명 배경 | 비고 |
|---|---|---|---|
| `보라빛 가면 카드 뒷면.png` | 1024×1536 | 있음 | 카드 몸통 왼쪽 끝 x=11 (가운데 줄 기준) |
| `보라빛 스파이 쿠키 카드.png` | 1024×1536 | 있음 | 카드 몸통 왼쪽 끝 x=27 → 뒷면보다 약 3% 좁다 |
| `달리는 러너 게임 카드.png` | 1024×1536 | **없음** | 바깥 네 귀퉁이가 파란색으로 칠해져 있다 → §82 Q1 |

- 세 장 모두 가져오기 설정이 아직 `Default`(텍스처)다. `Sprite (2D and UI)`로 바꿔야 UI에 쓸 수 있다(.meta만 바뀐다).
- 앞면 그림에 "Spy"·"Runner" 글자가 이미 들어 있어서 TMP 글자는 따로 올리지 않는다.

## 75. 코드 추적 (실제 코드)

### 75.1 지금 스파이 표시 — `Escape/EscapeHud.cs`
- HUD는 프리팹 없이 코드로 만든다. 맵마다 `EscapeManager.Start`가 `EscapeHud.Create(this)`를 부른다(EscapeManager.cs:251). Canvas는 ScreenSpaceOverlay, `sortingOrder = 40`, 기준 해상도 1920×1080, match 0.5다.
- 왼쪽 위 배지(198~206줄): `SpyBadge`(140×44, 위치 (210, −60)), 글자는 `texts.spyBadge`.
- `Update`(246~253줄):
```csharp
bool spy = RoomState.IsLocalSpy();
if (spyBadge.activeSelf != spy) spyBadge.SetActive(spy);
if (spy && !spyNoticeShown)
{
    spyNoticeShown = true;
    ShowToast(texts.youAreSpy, 4f, false);
    UiSoundCues.Toast(alert: false);
}
```

### 75.2 역할 값은 언제 생기나
- `Lobby/GameStartAuthority.cs`: 시작 버튼 때 방장이 `SpyActorNumbers`(스파이 0명이면 **빈 배열**), `PrepareEndTime`, `CharacterAssignments`, `MapLayout` 등을 **한 번에** 쓴다(143줄).
- `MonsterActorNumbers`는 대기실에서 이미 정해진다(술래 가마솥).
- `Core/RoomState.cs`: `IsLocalSpy()`, `IsLocalMonster()`, `TryGetIntArray(NetKeys.SpyActorNumbers, …)`. 판 시작 키는 방장이면 자기가 방금 쓴 값을 먼저 본다(§108 L3). 모두 `Net.State`를 읽으므로 Photon·Steam·Local이 같다.
- `Core/RoundStartValues.cs`의 `RoundStartGate.Waiting()`: 판 시작 값이 다 올 때까지 `UI/LoadingOverlay`가 화면 전체를 가린다(`LoadingOverlay.Showing`, sortingOrder 580).
- 따라서 **"로딩 화면이 걷혔고 `SpyActorNumbers` 배열이 있고 술래가 정해졌다"** = 내 역할을 확실히 아는 순간이다. 도착 순서·방식(Photon/Steam)과 상관없이 같은 조건으로 판단할 수 있다.

### 75.3 반짝임 — 이미 있는 것
- `UI/LobbySkin/UiGemSparkle.cs`: UI Image로 네 갈래 별을 깜박인다(파티클 아님). 별 그림은 `UiSoftSprites.Star`(그림 파일 없이 코드로 만든 스프라이트).
- `Escape/GroundItemSparkle.cs`: 3D `ParticleSystem` 별(바닥 아이템용, 월드 공간).
- 렌더 파이프라인은 **Built-in**. ScreenSpaceOverlay Canvas는 모든 카메라가 그린 **뒤에** 그려지므로, 보통 `ParticleSystemRenderer`는 Overlay UI 위에 나오지 않는다. 카드 위에 파티클을 보이려면 아래 둘 중 하나가 필요하다.
  - **(가, 추천)** `ParticleSystem`은 시뮬레이션(방출·수명·크기·색 변화)만 하고, 그리는 일은 UI `Graphic`이 입자를 읽어 사각형 메시로 그린다. Overlay Canvas 안에서 카드와 같은 순서로 그려지고 카메라·레이어를 더할 필요가 없다.
  - (나) 카드 전용 카메라 + ScreenSpace-Camera Canvas. 카메라 하나가 늘고 HUD(Overlay)가 그 위를 덮는다.

### 75.4 소리
- `Audio/UiSoundCues.cs`: `Toast(bool alert)` → `UiToastInfo(112)` / `UiToastAlert(113)`. 카드 전용 소리는 아직 없다 → §82 Q4.

## 76. 설계 — 객체지향 4특성 · 스위치 고려

```
RoleCardRules (static, 순수)   ─ 내 카드 종류 / 시작해도 되나
RoleCardTimeline (struct, 순수) ─ 시간 t → 자세(크기·뒤집힘·투명도·앞면 여부)
RoleCardFace (abstract) ◁─ SpyCardFace / RunnerCardFace   ─ 앞면 그림·반짝임 색·끝난 뒤 배지
RoleCardStyleSO (ScriptableObject) ─ 그림 3장·시간·크기 보정 (Resources/Escape/RoleCardStyle.asset)
ICardSparkle ◁─ ParticleCardSparkle ─ 앞면이 나올 때 반짝임
UiParticleGraphic (MaskableGraphic) ─ ParticleSystem 입자를 UI 메시로 그림
RoleCardPresenter (MonoBehaviour) ─ 위를 조립해 화면에 보여 줌, 끝나면 Finished
EscapeHud ─ 카드를 만들고, 스파이 배지는 카드가 끝난 뒤에 켬
```

| 특성 | 적용 |
|---|---|
| **캡슐화** | 연출 시간 계산은 `RoleCardTimeline` 안에만 있다. 바깥은 `Sample(t)`로 자세만 받는다. "언제 시작하나"·"어떤 카드냐"는 `RoleCardRules` 한 곳. 입자 버퍼·메시 갱신은 `UiParticleGraphic` 안에 숨긴다. |
| **추상화** | 표시 담당(`RoleCardPresenter`)은 앞면 종류를 모르고 `RoleCardFace`만, 반짝임 방식을 모르고 `ICardSparkle`만 안다. |
| **상속** | `RoleCardFace`가 공통 절차(그림 고르기·크기 보정·끝난 뒤 처리)를 갖고, 종류별 클래스는 다른 값만 정한다. `UiParticleGraphic`은 Unity `MaskableGraphic`을 상속한다. |
| **다형성** | `RoleCardFace.For(kind)` → `SpyCardFace` / `RunnerCardFace`. 역할이 늘면(예: 다른 특수 역할) 클래스 하나와 `For`에 한 줄만 더한다. 반짝임도 `ICardSparkle` 구현만 바꿔 끼울 수 있다(예: 나중에 (나) 방식). |

- **스위치(Photon ↔ Steam)**: 네트워크 메시지·키를 **하나도 더하지 않는다**. 각자 화면에서 `RoomState`(= `Net.State` 공유 상태)만 읽는다. 값이 늦게 와도 "값이 다 있을 때 한 번 시작"이므로 도착 순서와 상관없고, 방식별 코드가 없다.
- **최적화**
  - 카드는 맵마다 한 번만 만든다. 끝나면 GameObject를 꺼서 `Update` 비용이 0이 된다.
  - `RoleCardTimeline`은 할당이 없는 struct다.
  - `UiParticleGraphic`은 입자 버퍼를 한 번만 만들고, 살아 있는 입자가 있을 때만 메시를 다시 만든다(최대 24개 = 96 꼭짓점).
  - 시작 조건 검사는 시작 전까지만 프레임마다 돌고(배열 조회 몇 번), 시작 뒤에는 하지 않는다.
  - 그림은 압축(BC7)·밉맵 끔·최대 2048. 한 장 약 1.5 MB.
- **입력**: 카드·입자는 `raycastTarget = false`. 연출 중에도 움직일 수 있다(준비 단계라 이동 제한 없음).

## 77. 연출 시간표 (기본값, `RoleCardStyleSO`에서 바꿀 수 있음)

| 구간 | 길이 | 모습 |
|---|---|---|
| Enter | 0.35초 | 뒷면이 가운데에서 0.6 → 1.0 배로 커지며 나타남(투명도 0 → 1) |
| Hold | 2.0초 | **뒷면 그대로**(요청한 "2초 후") |
| Flip | 0.5초 | 가로 배율이 1 → 0 → 1. **0 지점(한가운데)에서 앞면으로 바꿈** + 소리 |
| Reveal | 2.5초 | 앞면 + **반짝임 파티클**, 살짝 커졌다(1.06) 돌아옴 |
| Exit | 0.45초 | 스파이: 왼쪽 위 배지 자리로 작아지며 날아감 → 배지 켜짐 / 러너: 작아지며 사라짐 |

- 합계 약 5.8초. 시간은 `Time.unscaledTime` 기준이다(일시정지 메뉴와 무관).
- 뒤집기는 3D 회전 대신 **가로 배율(cos)**로 한다. Overlay Canvas에서도 원근 없이 깔끔하고, 앞면 그림이 좌우로 뒤집혀 보이는 문제가 없다.
- 카드 크기: 화면 세로의 약 55%(기준 1080에서 높이 600, 폭 400).

## 78. 코드 스니펫

### 78.1 `Escape/RoleCard/RoleCardRules.cs` (새, 순수)
```csharp
// Request1127 part 10: which card this screen shows, and when it may start.
public enum RoleCardKind : byte { None, Runner, Spy }

public static class RoleCardRules
{
    // Monster sees no card. Spy array present (empty when 0 spies) = roles are settled.
    public static RoleCardKind KindFor(bool rolesSettled, bool localMonster, bool localSpy)
    {
        if (!rolesSettled || localMonster) return RoleCardKind.None;
        return localSpy ? RoleCardKind.Spy : RoleCardKind.Runner;
    }

    public static bool CanStart(bool loadingShowing, bool gateWaiting, bool resultShown, RoleCardKind kind) =>
        !loadingShowing && !gateWaiting && !resultShown && kind != RoleCardKind.None;

    // Live read (shared state only — same on Photon / Steam / Local).
    public static bool RolesSettled() =>
        RoomState.TryGetIntArray(NetKeys.SpyActorNumbers, out _) && RoomState.HasMonster();

    public static RoleCardKind LocalKind() => KindFor(RolesSettled(), RoomState.IsLocalMonster(), RoomState.IsLocalSpy());
}
```

### 78.2 `Escape/RoleCard/RoleCardTimeline.cs` (새, 순수)
```csharp
public enum RoleCardStage : byte { Enter, Hold, Flip, Reveal, Exit, Done }

public readonly struct RoleCardPose
{
    public readonly RoleCardStage Stage;
    public readonly float Scale;      // uniform
    public readonly float Width;      // horizontal squash for the flip (0..1)
    public readonly float Alpha;
    public readonly bool ShowFront;
    public readonly float ExitT;      // 0..1 during Exit (fly to badge / fade)
    public RoleCardPose(RoleCardStage s, float scale, float width, float alpha, bool front, float exitT)
    { Stage = s; Scale = scale; Width = width; Alpha = alpha; ShowFront = front; ExitT = exitT; }
}

public readonly struct RoleCardTimeline
{
    private readonly float enter, hold, flip, reveal, exit;

    public RoleCardTimeline(float enter, float hold, float flip, float reveal, float exit)
    { this.enter = enter; this.hold = hold; this.flip = flip; this.reveal = reveal; this.exit = exit; }

    public float FlipStart => enter + hold;
    public float SwapTime => FlipStart + flip * 0.5f;          // front appears here
    public float RevealStart => FlipStart + flip;
    public float Total => RevealStart + reveal + exit;

    public RoleCardPose Sample(float t)
    {
        if (t < enter) { float k = Ease(t / enter); return new RoleCardPose(RoleCardStage.Enter, Mathf.Lerp(0.6f, 1f, k), 1f, k, false, 0f); }
        if (t < FlipStart) return new RoleCardPose(RoleCardStage.Hold, 1f, 1f, 1f, false, 0f);
        if (t < RevealStart)
        {
            float k = (t - FlipStart) / flip;                       // 0..1
            return new RoleCardPose(RoleCardStage.Flip, 1f, Mathf.Abs(Mathf.Cos(k * Mathf.PI)), 1f, t >= SwapTime, 0f);
        }
        float revealEnd = RevealStart + reveal;
        if (t < revealEnd)
        {
            float k = (t - RevealStart) / reveal;
            float pop = 1f + 0.06f * Mathf.Sin(Mathf.Clamp01(k * 3f) * Mathf.PI);   // small bump right after the flip
            return new RoleCardPose(RoleCardStage.Reveal, pop, 1f, 1f, true, 0f);
        }
        if (t < Total) { float k = Ease((t - revealEnd) / exit); return new RoleCardPose(RoleCardStage.Exit, 1f, 1f, 1f - k, true, k); }
        return new RoleCardPose(RoleCardStage.Done, 0f, 1f, 0f, true, 1f);
    }

    private static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }
}
```

### 78.3 `Escape/RoleCard/RoleCardStyleSO.cs` (새)
```csharp
[CreateAssetMenu(menuName = "TagOfChaos/Role Card Style")]
public class RoleCardStyleSO : ScriptableObject
{
    public Sprite back;
    public Sprite spy;
    public Sprite runner;
    [Tooltip("Width correction so every face has the same card outline as the back (measured from the art).")]
    public float spyScale = 1.033f, runnerScale = 1f;
    public Color spySparkle = new Color(0.85f, 0.6f, 1f), runnerSparkle = new Color(0.65f, 0.85f, 1f);
    public float height = 600f;                        // reference 1080
    public float enter = 0.35f, hold = 2f, flip = 0.5f, reveal = 2.5f, exit = 0.45f;

    public RoleCardTimeline Timeline => new RoleCardTimeline(enter, hold, flip, reveal, exit);

    private static RoleCardStyleSO current;
    public static RoleCardStyleSO Current => current != null ? current : current = Resources.Load<RoleCardStyleSO>("Escape/RoleCardStyle");
}
```
- 에셋: `Assets/Resources/Escape/RoleCardStyle.asset`(`EscapeTexts.asset` 옆). 그림 3장을 연결한다.
- `spyScale = 1.033`은 실측값이다(뒷면 몸통 폭 1002 px ÷ 스파이 970 px). 뒤집을 때 카드 테두리 크기가 튀지 않게 한다.

### 78.4 `Escape/RoleCard/RoleCardFace.cs` (새 — 상속·다형성)
```csharp
public abstract class RoleCardFace
{
    public abstract RoleCardKind Kind { get; }
    protected abstract Sprite PickSprite(RoleCardStyleSO style);
    protected abstract float PickScale(RoleCardStyleSO style);
    public abstract Color SparkleColor(RoleCardStyleSO style);
    public virtual bool FlyToBadge => false;           // after the reveal: shrink into the corner badge, or just fade

    public Sprite Sprite(RoleCardStyleSO style) => style != null ? PickSprite(style) : null;
    public float Scale(RoleCardStyleSO style) => style != null ? Mathf.Max(0.5f, PickScale(style)) : 1f;

    private static readonly RoleCardFace SpyFace = new SpyCardFace();
    private static readonly RoleCardFace RunnerFace = new RunnerCardFace();

    public static RoleCardFace For(RoleCardKind kind) =>
        kind == RoleCardKind.Spy ? SpyFace : kind == RoleCardKind.Runner ? RunnerFace : null;
}

public sealed class SpyCardFace : RoleCardFace
{
    public override RoleCardKind Kind => RoleCardKind.Spy;
    protected override Sprite PickSprite(RoleCardStyleSO s) => s.spy;
    protected override float PickScale(RoleCardStyleSO s) => s.spyScale;
    public override Color SparkleColor(RoleCardStyleSO s) => s.spySparkle;
    public override bool FlyToBadge => true;           // the SPY badge (top-left) takes over
}

public sealed class RunnerCardFace : RoleCardFace
{
    public override RoleCardKind Kind => RoleCardKind.Runner;
    protected override Sprite PickSprite(RoleCardStyleSO s) => s.runner;
    protected override float PickScale(RoleCardStyleSO s) => s.runnerScale;
    public override Color SparkleColor(RoleCardStyleSO s) => s.runnerSparkle;
}
```

### 78.5 `UI/UiParticleGraphic.cs` (새 — ParticleSystem 입자를 Overlay UI에 그림)
```csharp
// Draws a ParticleSystem's live particles as UI quads so they show inside a ScreenSpaceOverlay canvas
// (the normal ParticleSystemRenderer draws before overlay UI). Simulation space Local: positions are UI units.
[RequireComponent(typeof(ParticleSystem))]
public sealed class UiParticleGraphic : MaskableGraphic
{
    private ParticleSystem system;
    private ParticleSystem.Particle[] buffer;
    private Texture texture;
    private int drawn;

    public override Texture mainTexture => texture != null ? texture : s_WhiteTexture;

    public void Init(Texture tex)
    {
        system = GetComponent<ParticleSystem>();
        GetComponent<ParticleSystemRenderer>().enabled = false;   // we draw instead
        buffer = new ParticleSystem.Particle[system.main.maxParticles];
        texture = tex;
        raycastTarget = false;
    }

    private void LateUpdate()
    {
        if (system != null && (system.particleCount > 0 || drawn > 0)) SetVerticesDirty();   // only while something is alive
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        drawn = 0;
        if (system == null || buffer == null) return;
        int n = system.GetParticles(buffer);
        for (int i = 0; i < n; i++)
        {
            ParticleSystem.Particle p = buffer[i];
            Vector2 c = p.position;
            float h = p.GetCurrentSize(system) * 0.5f;
            Color32 col = p.GetCurrentColor(system);
            float r = -p.rotation * Mathf.Deg2Rad;
            Vector2 ax = new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * h, ay = new Vector2(-ax.y, ax.x);
            int v = vh.currentVertCount;
            vh.AddVert(c - ax - ay, col, new Vector2(0f, 0f));
            vh.AddVert(c - ax + ay, col, new Vector2(0f, 1f));
            vh.AddVert(c + ax + ay, col, new Vector2(1f, 1f));
            vh.AddVert(c + ax - ay, col, new Vector2(1f, 0f));
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }
        drawn = n;
    }
}
```

### 78.6 `Escape/RoleCard/CardSparkle.cs` (새 — 추상화)
```csharp
public interface ICardSparkle
{
    void Play(Color tint);
    void Stop();
}

// Soft four-point stars twinkling around the card edge: one burst at the flip, then a gentle trickle while the front is up.
public sealed class ParticleCardSparkle : ICardSparkle
{
    private const int MaxStars = 24;
    private readonly ParticleSystem system;

    public ParticleCardSparkle(RectTransform card)
    {
        var go = new GameObject("Sparkle", typeof(RectTransform), typeof(ParticleSystem));
        var rt = (RectTransform)go.transform;
        rt.SetParent(card, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = card.rect.size;
        system = go.GetComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = system.main;
        m.playOnAwake = false; m.loop = true; m.duration = 1f;
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        m.scalingMode = ParticleSystemScalingMode.Local;
        m.useUnscaledTime = true;
        m.maxParticles = MaxStars;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 18f);       // UI units / s — drifts a little
        m.startSize = new ParticleSystem.MinMaxCurve(18f, 42f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI / 4f);
        var sh = system.shape;                                        // edge of the card
        sh.shapeType = ParticleSystemShapeType.Rectangle;
        sh.scale = new Vector3(card.rect.width * 1.02f, card.rect.height * 1.02f, 1f);
        var em = system.emission; em.rateOverTime = 6f;
        var size = system.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f)));
        var col = system.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        go.AddComponent<UiParticleGraphic>().Init(UiSoftSprites.Star.texture);
    }

    public void Play(Color tint)
    {
        var m = system.main;
        m.startColor = new ParticleSystem.MinMaxGradient(Color.white, tint);
        system.Clear();
        system.Play();
        system.Emit(12);   // burst at the moment the front appears
    }

    public void Stop() => system.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // let live stars fade out
}
```

### 78.7 `Escape/RoleCard/RoleCardPresenter.cs` (새)
```csharp
// Request1127 part 10: face-down card in the middle of the screen -> 2 s -> flips to Spy / Runner with sparkles.
// Local display only: reads shared room state, sends nothing (same on Photon / Steam / Local).
public sealed class RoleCardPresenter : MonoBehaviour
{
    private RoleCardStyleSO style;
    private RoleCardTimeline timeline;
    private RoleCardFace face;
    private RectTransform card;
    private Image back, front;
    private CanvasGroup group;
    private ICardSparkle sparkle;
    private Vector2 badgeAt;
    private float startedAt = -1f;
    private bool swapped, sparkleStopped;

    public bool Finished { get; private set; }
    public RoleCardKind Kind => face != null ? face.Kind : RoleCardKind.None;
    public RoleCardStage Stage => startedAt < 0f ? RoleCardStage.Enter : timeline.Sample(Time.unscaledTime - startedAt).Stage;

    public static RoleCardPresenter Create(Transform hudRoot, Vector2 badgeAnchoredPos)
    {
        RoleCardStyleSO s = RoleCardStyleSO.Current;
        var go = new GameObject(nameof(RoleCardPresenter), typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var rt = (RectTransform)go.transform;
        rt.SetParent(hudRoot, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var canvas = go.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 450;                         // above HUD (40), below loading (580) / toasts (600)
        var p = go.AddComponent<RoleCardPresenter>();
        p.style = s;
        p.badgeAt = badgeAnchoredPos;
        p.group = go.GetComponent<CanvasGroup>();
        p.group.blocksRaycasts = false; p.group.interactable = false; p.group.alpha = 0f;
        if (s == null || s.back == null || s.spy == null || s.runner == null) p.Finished = true;   // no art -> EscapeHud keeps the old toast
        return p;
    }

    private void Update()
    {
        if (Finished) { gameObject.SetActive(false); return; }
        if (startedAt < 0f) { TryStart(); return; }
        float t = Time.unscaledTime - startedAt;
        RoleCardPose pose = timeline.Sample(t);
        Apply(pose);
        if (!swapped && pose.ShowFront) { swapped = true; back.enabled = false; front.enabled = true; sparkle.Play(face.SparkleColor(style)); UiSoundCues.Toast(alert: false); }
        if (!sparkleStopped && pose.Stage == RoleCardStage.Exit) { sparkleStopped = true; sparkle.Stop(); }
        if (pose.Stage == RoleCardStage.Done) Finished = true;
    }

    private void TryStart()
    {
        RoleCardKind kind = RoleCardRules.LocalKind();
        if (!RoleCardRules.CanStart(LoadingOverlay.Showing, RoundStartGate.Waiting(), GamePhaseState.Current == GamePhase.Result, kind))
        {
            if (RoleCardRules.RolesSettled() && RoomState.IsLocalMonster()) Finished = true;   // monster: no card, ever
            return;
        }
        face = RoleCardFace.For(kind);
        timeline = style.Timeline;
        Build();
        startedAt = Time.unscaledTime;
        UiSoundCues.Toast(alert: false);
    }

    private void Build()
    {
        float h = style.height, w = h * 2f / 3f;
        card = EscapeHud.NewRect("Card", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
        back = NewFace("Back", style.back, 1f);
        front = NewFace("Front", face.Sprite(style), face.Scale(style));
        front.enabled = false;
        sparkle = new ParticleCardSparkle(card);
    }

    private Image NewFace(string name, Sprite sprite, float scale)
    {
        Image img = EscapeHud.NewImage(name, card, new Vector2(0.5f, 0.5f), Vector2.zero, card.sizeDelta);
        img.sprite = sprite; img.preserveAspect = true; img.color = Color.white;
        img.rectTransform.localScale = Vector3.one * scale;
        return img;
    }

    private void Apply(RoleCardPose pose)
    {
        group.alpha = pose.Alpha;
        float s = pose.Scale;
        Vector2 at = Vector2.zero;
        if (pose.Stage == RoleCardStage.Exit && face.FlyToBadge)
        {
            Vector2 corner = BadgeInCardSpace();
            at = Vector2.Lerp(Vector2.zero, corner, pose.ExitT);
            s = Mathf.Lerp(1f, 0.12f, pose.ExitT);
            group.alpha = Mathf.Lerp(1f, 0.6f, pose.ExitT);
        }
        else if (pose.Stage == RoleCardStage.Exit) s = Mathf.Lerp(1f, 0.8f, pose.ExitT);
        card.anchoredPosition = at;
        card.localScale = new Vector3(s * pose.Width, s, 1f);
    }

    // Badge sits at (badgeAt) from the top-left corner; the card is anchored at screen centre.
    private Vector2 BadgeInCardSpace()
    {
        Vector2 size = ((RectTransform)transform).rect.size;
        return new Vector2(-size.x * 0.5f + badgeAt.x, size.y * 0.5f + badgeAt.y);
    }
}
```

### 78.8 `Escape/EscapeHud.cs` 변경 (예전 코드는 주석으로 남김)
```csharp
private RoleCardPresenter roleCard;   // part 10

// Create(): after Build() / board
instance.roleCard = RoleCardPresenter.Create(go.transform, new Vector2(210f, -60f));   // same spot as the SPY badge

// Update():
bool spy = RoomState.IsLocalSpy();
bool cardDone = roleCard == null || roleCard.Finished;
// if (spyBadge.activeSelf != spy) spyBadge.SetActive(spy);
bool badge = spy && cardDone;                                  // the card flies into the badge, then it lights up
if (spyBadge.activeSelf != badge) spyBadge.SetActive(badge);
// if (spy && !spyNoticeShown)
if (spy && !spyNoticeShown && (roleCard == null || roleCard.Kind == RoleCardKind.None) && cardDone)   // fallback only: no card art
{
    spyNoticeShown = true;
    ShowToast(texts.youAreSpy, 4f, false);
    UiSoundCues.Toast(alert: false);
}
```
- 카드 그림이 있으면 "당신은 스파이" 알림은 뜨지 않는다(카드가 대신함). 그림이 없을 때만 예전처럼 알림이 뜬다(안전장치).

### 78.9 그림 가져오기 설정 (에디터에서 한 번, .meta만 바뀜)
```csharp
var ti = (TextureImporter)AssetImporter.GetAtPath(path);
ti.textureType = TextureImporterType.Sprite;
ti.spriteImportMode = SpriteImportMode.Single;
ti.mipmapEnabled = false;
ti.alphaIsTransparency = true;
ti.maxTextureSize = 2048;
ti.textureCompression = TextureImporterCompression.CompressedHQ;   // BC7 on PC
ti.SaveAndReimport();
```

## 79. 단계

| 단계 | 내용 |
|---|---|
| C0 | 백업(`Temp/r1127_backup/part10/EscapeHud.cs`). 그림 3장 가져오기 설정 변경(§78.9) |
| C1 | `RoleCardRules`·`RoleCardTimeline`·`RoleCardFace`·`RoleCardStyleSO` + `RoleCardStyle.asset` 만들고 그림 연결 |
| C2 | `UiParticleGraphic`·`ParticleCardSparkle` |
| C3 | `RoleCardPresenter` + `EscapeHud` 연결(예전 코드 주석) |
| C4 | 컴파일·Console 확인, EditMode 시험(§80) |
| C5 | Play Mode 검증(Photon 오프라인·Local·Steam), 사진으로 단계별 확인, NetMode `steam` 되돌림 |
| C6 | 계획 문서 진행 기록 |

## 80. 시험

### EditMode — `Assets/Editor/Tests/Request1127Part10Tests.cs` (새)
1. `KindFor`: 술래 → None, 역할 미확정 → None, 스파이 → Spy, 그 밖 → Runner(스파이 0명 방 포함).
2. `CanStart`: 로딩 화면·판 시작 대기·결과 화면 중에는 false.
3. `Timeline`: 0~2.35초 뒷면, `SwapTime`(2.6초) 전에는 앞면 false·뒤에는 true, `Width`가 SwapTime에서 0에 가깝다, `Total` 뒤에는 Done.
4. `RoleCardFace.For`: 다형성(Spy → `SpyCardFace`, Runner → `RunnerCardFace`, None → null), `FlyToBadge`는 스파이만.
5. `RoleCardStyle.asset`이 Resources에서 읽히고 그림 3장이 연결되어 있다. 세 그림 모두 Sprite 형식.
6. `UiParticleGraphic`: 입자 N개를 내보내면 꼭짓점 4N개를 만든다. 입자가 없으면 0.
7. `RoleCardPresenter`: 그림이 없으면 바로 `Finished`(예전 알림으로 돌아감).

### Play Mode
- Photon 오프라인 · Local · Steam 각각, 맵에 들어가서
  - 로딩 화면이 걷힌 뒤 카드 뒷면이 나오는지, 2초 뒤 뒤집히는지, 앞면이 내 역할과 맞는지, 반짝임이 보이는지(단계마다 사진).
  - 스파이로 시작: 카드가 왼쪽 위로 날아간 뒤 SPY 배지가 켜지는지.
  - 러너로 시작: 카드가 사라지고 배지가 없는지.
  - 술래로 시작: 카드가 전혀 안 나오는지.
  - 카드가 끝나면 GameObject가 꺼지는지(Update 비용 0).
- Console에 Exception·Warning이 없어야 한다.

## 81. 위험과 대처

| 위험 | 대처 |
|---|---|
| 러너 그림 귀퉁이가 불투명해서 사각형 파란 모서리가 보임 | §82 Q1 |
| 세 그림의 카드 테두리 크기가 조금 달라 뒤집을 때 튐 | 실측 보정값 `spyScale`·`runnerScale`(스타일 에셋에서 조정 가능) |
| 역할 값이 늦게 오는 화면(Steam 참가자) | 값이 다 있고 로딩 화면이 걷혔을 때 시작 → 늦게 와도 같은 연출. 술래로 확정되면 카드를 영영 안 만든다 |
| 다른 가운데 표시(대기 배너, 준비 카운트다운)와 겹침 | 대기 배너·로딩은 sortingOrder 580이라 카드보다 위. 카운트다운 위치는 Play Mode 사진으로 확인하고 겹치면 카드 높이를 조정 |
| Overlay UI 안 파티클 | `UiParticleGraphic`으로 UI 메시로 그림(카메라 추가 없음) |

## 82. 확인 질문

- **Q1. 러너 카드 귀퉁이**: 러너 그림만 투명 배경이 없어서 둥근 모서리 바깥이 파랗게 칠해져 있다.
  - (가, 추천) 러너 그림을 **투명 배경 PNG로 다시 저장**해서 같은 이름으로 덮어쓰기. 코드는 그대로.
  - (나) 코드에서 뒷면 카드 모양으로 잘라내기(Mask). 모서리 둥글기가 그림마다 조금 달라 테두리가 살짝 잘릴 수 있다.
- **Q2. 끝맺음**: 스파이는 카드가 왼쪽 위 SPY 배지로 날아가 들어가고, 러너는 작아지며 사라짐(추천). 아니면 둘 다 그냥 사라짐.
- **Q3. 예전 "당신은 스파이" 알림**: 카드로 대신하고 끔(추천, 그림이 없을 때만 안전장치로 뜸). 아니면 카드 뒤에도 띄움.
- **Q4. 소리**: 지금 있는 알림 소리를 카드 등장·뒤집기에 재사용(추천). 전용 소리(카드 넘기는 소리·반짝 소리)는 나중에 파일을 주시면 바꿔 끼움.
- **Q5. 반짝임 방식**: ParticleSystem + UI로 그리기(§75.3 가, 추천). 아니면 전용 카메라(나).

## 83. 상태

- 계획 작성 완료 → §84 답변 반영 → **✅ 구현·검증 완료(Steam Play Mode 제외 — Steam 꺼져 있음)**, §85 진행 기록.

## 84. 사용자 답변 반영 (2026-11-28) — 승인

- **Q1 그림**: 사용자가 배경을 지운 그림을 다시 넣었다. 다시 잰 결과(알파 0.5 기준, 텍스처 아래가 y=0):

| 그림 | 카드 몸통 | 비율(폭/높이) | 바깥 |
|---|---|---|---|
| `보라빛 스파이 쿠키 카드.png` | x76–948, y108–1402 (872×1294) | 0.674 | 투명 ✅ |
| `달리는 러너 게임 카드.png` | x80–944, y102–1418 (864×1316) | 0.657 | 투명 ✅ |
| `보라빛 가면 카드 뒷면.png` | — | — | **회색·흰색 체크무늬가 그림 안에 칠해져 있다(알파 전부 255)** |

  - 뒷면은 원본을 건드리지 않고 **`Assets/01. Sprites/RoleCardBack.png`** 사본을 만들었다. 가장자리에서 채우기로 "채도 낮고 밝은 회색"만 지우고 보라 테두리에서 멈춘다. 테두리 바로 바깥 한 줄은 반투명. 결과 몸통 x45–978, y18–1522 (933×1504, 비율 0.620).
  - 사용자가 나중에 제대로 투명한 뒷면을 주면 스타일 에셋의 `back`만 바꾸면 된다.
- **설계 변경 — 크기 보정**: 세 그림의 여백이 서로 많이 달라(몸통 높이 1294~1504) `spyScale` 한 값으로는 맞지 않는다. → **몸통 사각형 잘라 쓰기**로 바꾼다.
  - `RoleCardStyleSO`에 그림마다 몸통 사각형(`backBody`·`spyBody`·`runnerBody`, 픽셀)을 저장한다. 에디터 도구 `RoleCardArtTool`이 PNG 파일을 직접 읽어 알파 경계로 잰다(텍스처를 Read/Write로 바꿀 필요 없음).
  - 실행 중에는 `Sprite.Create(texture, body, …)`로 몸통만 잘라 쓴 스프라이트를 한 번 만든다(그림 메모리는 그대로 공유).
  - 세 장을 **같은 높이**로 그리고 비율은 각자 유지한다. 폭 차이(최대 8%)는 뒤집기 중(폭이 0을 지남)에 바뀌므로 눈에 띄지 않는다.
  - `spyScale`·`runnerScale`은 쓰지 않는다(필드 대신 몸통 사각형).
- **Q2 끝맺음**: 추천대로 — 스파이는 왼쪽 위 SPY 배지로 날아가 들어가고, 러너는 작아지며 사라진다.
- **Q3 예전 "당신은 스파이" 알림**: 추천대로 카드가 대신하고 끈다(그림이 없을 때만 안전장치).
- **Q4 소리**: 사용자가 효과음 3개를 줬다(각 3.0초, 소리 1.3~1.9초 + 무음). 새 소리 ID(UI 묶음 끝에 덧붙임, 114는 은퇴 번호라 건너뜀):

| ID | 값 | 파일 | 언제 |
|---|---|---|---|
| `UiRoleCardAppear` | 115 | 카드 등장 효과음 | 뒷면 카드가 나타날 때 |
| `UiRoleCardSpy` | 116 | `Spy` 효과음 | 앞면이 스파이로 바뀌는 순간 |
| `UiRoleCardRunner` | 117 | `Runner` 효과음 (앞 0.19초 무음) | 앞면이 러너로 바뀌는 순간 |

  - 파일은 `Assets/10. Audio/SFX/UI/<ID>.wav`(mp3 → wav 변환만, 내용 그대로), `Tools/TagOfChaos/Audio/Build Catalogs`로 카탈로그에 넣는다(UI 묶음 기본값: 2D, Ui 버스, 높은 중요도).
  - 소리 고르기는 다형성으로: `RoleCardFace.RevealSound`(Spy → `UiRoleCardSpy`, Runner → `UiRoleCardRunner`). 등장음은 `UiSoundCues.RoleCardAppeared()`.
- **Q5 반짝임**: "앞면이 펼쳐졌을 때 약간의 반짝임만" → ParticleSystem + UI로 그리기(가). 양을 줄인다: 뒤집히는 순간 8개 터짐 + 앞면 동안 초당 3개, 최대 16개.
  - **러너 = 파란색** `(0.35, 0.7, 1)`, **스파이 = 보라색** `(0.75, 0.4, 1)`. 같은 계열의 밝은 색과 섞어 고른다(흰색으로 바래지 않게).
- 바뀐 스니펫(요지):
```csharp
// RoleCardStyleSO
public Sprite back, spy, runner;
public RectInt backBody, spyBody, runnerBody;        // card outline inside each texture (pixels, measured by RoleCardArtTool)
public Color spySparkle = new Color(0.75f, 0.4f, 1f), runnerSparkle = new Color(0.35f, 0.7f, 1f);

// RoleCardArt — crop once, reuse
public static Sprite Crop(Sprite source, RectInt body)
{
    if (source == null) return null;
    Rect r = body.width > 0 && body.height > 0 ? new Rect(body.x, body.y, body.width, body.height) : source.rect;
    return Sprite.Create(source.texture, r, new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
}

// RoleCardFace
public abstract SoundId RevealSound { get; }   // Spy: UiRoleCardSpy, Runner: UiRoleCardRunner
```

## 85. 진행 기록 (2026-11-28)

| 단계 | 상태 | 내용 |
|---|---|---|
| C0 | ✅ | 백업 `Temp/r1127_backup/part10/`(EscapeHud.cs·SoundId.cs·UiSoundCues.cs·SoundCatalog.asset). 그림 3장 Sprite 설정(밉맵 끔·알파 투명·최대 2048·고품질 압축). 뒷면 정리 사본 `RoleCardBack.png` |
| C1 | ✅ | `RoleCardRules`·`RoleCardTimeline`·`RoleCardFace`(Spy/Runner)·`RoleCardStyleSO`(+`RoleCardArt` 몸통 자르기)·`Resources/Escape/RoleCardStyle.asset`, 에디터 도구 `RoleCardArtTool`(메뉴 Tools/TagOfChaos/UI/Measure Role Card Art) |
| C2 | ✅ | `UI/UiParticleGraphic.cs`·`Escape/RoleCard/CardSparkle.cs`(`ICardSparkle`·`ParticleCardSparkle`) |
| C3 | ✅ | `RoleCardPresenter` + `EscapeHud` 연결(예전 배지·알림 코드는 주석으로 남김), 소리 3개(`SoundId` 115~117, `UiSoundCues.RoleCardAppeared/RoleCardRevealed`, 카탈로그 빌드) |
| C4 | ✅ | 컴파일 오류·경고 0, EditMode `Request1127Part10Tests` 14/14 · `AudioTests` · `Request1127Part9Tests` 합 78/78 |
| C5 | ✅ (Steam 제외) | Play Mode — 아래 |
| C6 | ✅ | 이 기록 |

### 만든·바꾼 파일

| 파일 | 내용 |
|---|---|
| `Escape/RoleCard/RoleCardRules.cs` (새) | `RoleCardKind`, `KindFor`·`CanStart`(순수), `RolesSettled`(= `SpyActorNumbers`가 있음), `NeverForLocal`(술래) |
| `Escape/RoleCard/RoleCardTimeline.cs` (새) | `RoleCardStage`·`RoleCardPose`·`RoleCardTimeline.Sample(t)` |
| `Escape/RoleCard/RoleCardStyleSO.cs` (새) | 그림 3장·몸통 사각형·반짝임 색·시간, `RoleCardArt.Crop/Cached/Aspect` |
| `Escape/RoleCard/RoleCardFace.cs` (새) | `RoleCardFace`(추상) ← `SpyCardFace`(배지로 날아감, `UiRoleCardSpy`, 보라) / `RunnerCardFace`(제자리에서 사라짐, `UiRoleCardRunner`, 파랑), `For(kind)` |
| `Escape/RoleCard/CardSparkle.cs` (새) | `ICardSparkle` ← `ParticleCardSparkle`(최대 16개, 뒤집힐 때 8개 + 초당 3개, 카드 테두리 BoxEdge) |
| `Escape/RoleCard/RoleCardPresenter.cs` (새) | 자기 Canvas(정렬 450), 시작 조건 → `Begin` → `Tick`(앞면 바꿈·소리·반짝임·배지로 날아감), 끝나면 GameObject 끔 |
| `UI/UiParticleGraphic.cs` (새) | ParticleSystem 입자를 UI 사각형으로 그림(입자 수 × 꼭짓점 4) |
| `Editor/Escape/RoleCardArtTool.cs` (새) | PNG 알파 경계로 몸통 사각형을 재서 스타일 에셋에 적음 |
| `Editor/Tests/Request1127Part10Tests.cs` (새) | 14개 — 규칙 10(TestCase), 시간표, 다형성·색·소리, 그림·몸통, 소리 카탈로그, 반짝임 그리기, 그림 없음 → 바로 끝, 전체 진행(스파이·러너) |
| `Escape/EscapeHud.cs` | `roleCard` 생성, 배지는 `spy && 카드 끝남`일 때, "당신은 스파이" 알림은 카드가 없을 때만. 예전 두 줄은 주석. 이 파일은 원래 LF 줄끝이라 그대로 유지 |
| `Audio/SoundId.cs` · `Audio/UiSoundCues.cs` | `UiRoleCardAppear=115`·`UiRoleCardSpy=116`·`UiRoleCardRunner=117`, `RoleCardAppeared()`·`RoleCardRevealed(id)` |
| `Assets/10. Audio/SFX/UI/UiRoleCard*.mp3` (새) | 사용자 효과음 3개(mp3 그대로 — wav 변환은 하지 않았다. 다른 SFX와 같은 가져오기 규칙: DecompressOnLoad·Vorbis) |
| `Resources/Audio/SoundCatalog.asset` | Build Catalogs — 115~117 항목 추가(2D·Ui 버스·중요도 High), 525 항목은 enum 순서대로 자리만 옮겨짐. 다른 항목 값 변화 없음 |
| `Resources/Escape/RoleCardStyle.asset` (새) | 몸통: back (45,18,934×1505) · spy (76,108,874×1296) · runner (79,102,867×1317) |
| `Assets/01. Sprites/RoleCardBack.png` (새) | 뒷면 사본 — 그림 안에 칠해진 체크무늬 제거 |

- **계획과 다른 점**
  - 반짝임: ParticleSystem(렌더러)과 CanvasRenderer는 한 GameObject에 둘 수 없어서 `Sparkle`(UI 그리기) 아래 `Emitter`(ParticleSystem)로 나눴다. 렌더러를 꺼 두므로 `cullingMode = AlwaysSimulate`(안 보임으로 멈추지 않게). — 처음 Play Mode에서 별이 안 보여 찾은 원인.
  - 반짝임은 카드의 자식이 아니라 형제로 두었다(뒤집기 가로 배율에 별이 찌그러지지 않게).
  - 소리 파일은 mp3 그대로(§84의 wav 변환은 하지 않음 — 내용·길이 동일).
  - 오프라인 개발 방(OfflineModeBootstrap)에서는 스파이로 시작하지 않으면 `SpyActorNumbers`가 없어서 카드가 나오지 않는다(실제 판은 시작 버튼이 늘 씀).

### Play Mode 검증

- **Photon 오프라인, 스파이(CandyForest)** — 역할 값을 맵 도착 뒤 늦게 보냄:
  - 값이 오기 전: `kind=None started=False`(기다림).
  - 값이 온 즉시 시작 → 0~1.9초 `Hold`(뒷면) → 3.5초 `Reveal`(앞면, 별 2개 그려짐) → 5.1초 `Exit`(배지 쪽 (−386, 247), 0.55배) → 6.8초 `Done`: 카드 (−750, 480)·0.12배 = SPY 배지 자리, **배지 켜짐**, 카드 GameObject 꺼짐, 예전 알림 안 뜸(`oldToast=False`).
  - 사진(1920×1080, 단계별 스파이·러너 각 4장): 뒷면 → 뒤집기 중 → 앞면 + 반짝임(스파이 보라, 러너 파랑) → 스파이는 왼쪽 위 배지로 작아지며 날아감 / 러너는 제자리에서 작아지며 흐려짐.
- **Photon 오프라인, 술래**: 카드가 시작되지 않고 바로 `finished=True`, GameObject 꺼짐.
- **Local, 러너(대기실 → 시작 버튼과 같은 값 쓰기 → CandyForest)**: 로딩 화면 동안 `loading=True started=False`(기다림) → 로딩이 걷히자 `Hold`로 시작, `cardKind=Runner`.
  - 혼자라 술래가 없어서 기존 규칙(`[RoomLifecycle] All monsters left … Returning to lobby in 5s`)으로 5초 뒤 대기실로 돌아가 뒤집기 전까지만 봤다. 뒤집기 이후는 Photon과 같은 코드(방식별 코드 없음).
- **Steam**: PC에서 Steam이 실행 중이 아니어서(`Steam is not running`) 검증하지 못했다. 에디터 NetMode는 `steam`으로 되돌렸다.
- **Console**: 이번 코드에서 나온 오류·경고 없음. 나온 것은 에디터 창이 뒤에 있을 때의 `[MasterFrame] … 2 fps`(원래 있던 안내), 다시 컴파일할 때 Photon이 남기는 `Disconnecting PUN due to recompile`(Play 종료 뒤, 원래 있던 메시지)뿐.
- **EditMode 전체**: 실패 4개 — 원래 있던 3개(EscapeTests MinPlayers 4 vs 2, Request1107 거대 괴물 30%, Request1122 음악 길이) + Steam이 꺼져 있어 첫 네트워크 초기화가 남기는 오류 로그를 그때 돌던 시험 하나가 잡은 것(실행마다 다른 시험: Voice_MuLawRoundTrip / WitchTimeline_RocketShownBeforeWitch). 이번 변경과 무관.

### 두 PC 체크리스트 (사용자)
1. 판을 시작하면 술래가 아닌 모두에게 뒷면 카드 → 2초 뒤 각자 역할 앞면(스파이/러너)이 나오는지
2. 등장음, 스파이·러너 효과음이 각각 맞게 나는지
3. 스파이는 카드가 왼쪽 위로 날아간 뒤 SPY 배지가 켜지는지, 러너는 카드가 사라지는지
4. 술래 화면에는 카드가 안 나오는지
5. 늦게 도착한 사람(로딩이 긴 PC)도 로딩이 걷힌 뒤 카드가 나오는지

## 86. 추가 — 오프라인 개발 방(OfflineModeBootstrap)에도 역할 카드 (2026-11-28) — ✅

- **요청**: 오프라인 부트스트랩에서도 카드가 나오게(Photon 방식으로 시험).
- **원인**: `OfflineModeBootstrap.OnJoinedRoom`이 스파이로 시작할 때만 `SpyActorNumbers`를 썼다 → 러너 시작은 역할 미확정으로 카드가 나오지 않았다.
- **수정**
  - `Dev/OfflineModeBootstrap.cs`: 역할 값 쓰기를 `AddRoleProps(props, asSpy, asMonster, localSlot)`(정적, 시험 가능)로 옮겼다. 예전 블록은 주석으로 남겼다.
    - 술래: 술래 목록에 나 + 탈출 배치 다시 짜기(예전과 같음, 스파이 목록 없음).
    - 스파이: 스파이 목록에 나 + 탈출 배치 다시 짜기(예전과 같음).
    - **러너: 빈 스파이 목록 `new int[0]`**(실제 판의 "스파이 0명"과 같다). 스파이 목록을 읽는 11곳 모두 빈 목록과 없음을 똑같이 0명으로 본다.
  - `RoleCardRules.NeverForLocal`: `RolesSettled() && IsLocalMonster()` → `IsLocalMonster()`(예전 줄 주석). 술래는 대기실에서 정해지므로 스파이 목록을 기다릴 필요가 없다. 오프라인 술래 시작은 스파이 목록을 쓰지 않아서 카드가 "끝남"이 되지 않고 매 프레임 검사만 계속하던 것을 Play Mode에서 찾아 고쳤다.
  - 시험 `OfflineBootstrap_WritesRolesLikeARealStart` 4가지(러너·스파이·술래·둘 다 켬 → 술래).
- **검증**
  - 컴파일 오류·경고 0(재컴파일 때 Photon의 `Disconnecting PUN due to recompile` 안내만). `Request1127Part10Tests` 22/22.
  - Play Mode(Photon 오프라인, CandyForest에 부트스트랩을 붙여 자동 방 생성):

| 시작 | 방의 스파이 목록 | 결과 |
|---|---|---|
| 러너(기본) | `[]` | 1.3초 등장 → Hold → 4.6초 앞면(러너, 별 그려짐) → 7.5초 끝(제자리에서 0.8배로 작아지며 사라짐), 배지 없음 |
| 스파이 체크 | `[1]` | Hold → 앞면(스파이, 별) → 끝: (−750, 480)·0.12배로 배지 자리, **SPY 배지 켜짐** |
| 술래 체크 | 없음 | 카드 시작 안 함, 1.4초에 바로 끝남·GameObject 꺼짐 |

  - Console 오류·경고 0. 씬은 바꾸지 않았다(부트스트랩은 Play 중에만 붙였다가 Play 종료로 사라짐).
  - 에디터 NetMode: 사용자가 메뉴에서 `photon`으로 바꿔 둔 상태(Editor.log `[Net] Editor network mode set to 'photon'`) 그대로 두었다.

## 87. 러너 카드 효과음 교체 (2026-11-28) — ✅

- 사용자가 준 새 러너 효과음(3.0초, 소리 0.13~1.71초 + 무음)으로 `Assets/10. Audio/SFX/UI/UiRoleCardRunner.mp3`를 덮어썼다. GUID(01b5e013…)가 그대로라 소리 카탈로그(`UiRoleCardRunner`=117) 연결·코드는 바뀌지 않았다.
- 예전 파일 백업: `Temp/r1127_backup/part10/UiRoleCardRunner_v1.mp3`.
- 검증: 다시 가져오기 후 카탈로그 클립 = 새 파일(md5 일치). Play Mode에서 `GameAudio.Play(UiRoleCardRunner)` → 같은 GUID 클립 재생 확인, 부트스트랩 러너 시작으로 카드 전체 진행 정상. Console 오류·경고 0. NetMode `photon`(사용자 설정) 유지.


---

# 11부 — UI 점검 결과 1단계: 글자 고치기 (2026-11-28)

## 88. 배경

- 전체 UI 점검(1920×1080, Photon 오프라인 사진 + 겹침 자동 검사)에서 찾은 것 중 **1단계(글자만 바꾸면 되는 것)**를 먼저 고친다.
- 사용자 결정: 시킨 쪽 이름은 **'술래'**, 쿠키 모양 AI(디코이)는 **'분신'**으로 통일.
- 2단계(겹침 고치기)·3단계(배치)·4단계(디자인 통일)는 이 부가 끝난 뒤 따로 계획한다.

## 89. 코드·에셋 추적 (실제 위치)

### 89.1 '괴물' → '술래' (플레이어에게 보이는 글자만)

| 파일 | 위치 | 지금 | 바꿀 글자 |
|---|---|---|---|
| `Assets/Scenes/GameLobbyScene.unity` | 술래 발표 배너 컴포넌트(fileID 478262771) `revealFormat` | {0}이(가) 괴물이 되었습니다! | {0}이(가) 술래가 되었습니다! |
| 〃 | `localMonsterText` | 당신이 괴물입니다! 쿠키들이 변장하는 동안 대기실에서 기다립니다. | 당신이 술래입니다! 쿠키들이 변장하는 동안 대기실에서 기다립니다. |
| 〃 | `unknownMonsterText` | 괴물이 정해졌습니다! | 술래가 정해졌습니다! |
| `Assets/Resources/Escape/EscapeTexts.asset` | `claimRoomNotFull` | 정원이 다 차야 괴물을 신청할 수 있어요 | 정원이 다 차야 술래를 신청할 수 있어요 |
| 〃 | `claimNoSeat` | 괴물 자리가 이미 찼어요 | 술래 자리가 이미 찼어요 |
| 〃 | `playerListMonster` (Tab 참가자 목록) | 괴물 | 술래 |
| `Assets/Resources/UI/Scene/PlayerResultRow/PlayerResultRow.prefab` | `monsterLabel`·`monsterRoleLabel` (결과 화면) | (괴물) | (술래) |
| `Assets/04. Prefabs/UI/SettingsMenu.prefab` | `actionLabels` (키 설정 이름) | 괴물: 돌진 / 괴물: 사이렌 함정 / 괴물: 잡기 / 수색 폭탄 (술래) | 술래: 돌진 / 술래: 사이렌 함정 / 술래: 잡기 / 술래: 수색 폭탄 |
| `Assets/04. Prefabs/Scene/GameSceneCore.prefab` | SettingsMenu 덮어쓰기 `actionLabels[24]`·`[25]` | 수색 폭탄 (술래) / 괴물: 잡기 | 술래: 수색 폭탄 / 술래: 잡기 |
| `Assets/02. Scripts/Core/KeyLayout.cs` | `LabelOverride` | 괴물: 바주카 조준 / 괴물: 순간이동 지도 | 술래: 바주카 조준 / 술래: 순간이동 지도 |

- **그대로 두는 것**
  - `PlayerResultRow.giantKilledLabel` "거대 괴물에게 밟힘": 마녀가 부르는 **거대 괴물**은 술래와 다른 존재라 이름을 유지한다(§93 Q1).
  - 인스펙터 설명(Tooltip)·주석·로그의 '괴물'은 플레이어에게 안 보여서 바꾸지 않는다.
- 키 설정 이름은 모양도 "술래: ○○"로 맞춘다(지금은 "괴물: 돌진"과 "수색 폭탄 (술래)" 두 모양이 섞여 있다).

### 89.2 'AI' → '분신'

| 파일 | 필드 | 지금 | 바꿀 글자 |
|---|---|---|---|
| `EscapeTexts.asset` | `allDecoysGone` | 모든 AI가 사라졌다! | 모든 분신이 사라졌다! |
| 〃 | `recorderAim` | 내 AI를 조준하고 쓰세요 | 내 분신을 조준하고 쓰세요 |

### 89.3 입장·퇴장 문구 — `GameManager`(채팅 기록)
- `GameManager.cs` 27줄 `connectedFormat` 기본값과, 실제로 쓰이는 직렬화 값 두 곳(`GameLobbyScene.unity`, `GameSceneCore.prefab`): `\n<color=#33ff33>[{0}] Connected</color>` — 영어, 이름을 [ ]로 감쌈.
- 퇴장은 `RoomExitController.leaveLogFormat`(같은 두 곳): `\n<color=#ff0000>[{0}] 방 나감</color>`.
- 채팅 기록 글자(`txtLogMsg`) 크기 **36**: 다른 화면 글자(14~20)보다 훨씬 크다. 채팅 본문도 같은 글자 상자를 쓴다.

| 항목 | 지금 | 바꿀 값 |
|---|---|---|
| 입장 | `[{0}] Connected` (초록) | `{0}님이 들어왔습니다` (초록 그대로) |
| 퇴장 | `[{0}] 방 나감` (빨강) | `{0}님이 나갔습니다` (빨강을 조금 밝게 `#ff6666` — 어두운 바탕에서 읽기 쉽게) |
| 채팅 글자 크기 | 36 | **24** (§93 Q2) |

### 89.4 '미정' 스킬 칸 — `Escape/SkillHud.cs`
- 쿠키·스파이일 때 83줄에서 둘째 칸을 "미정" + 꺼짐으로 그리고 85줄에서 칸 2개 폭으로 맞춘다.
- → 쿠키·스파이는 **회피 칸 하나만** 보인다(생존자 스킬이 생기면 그때 다시 켠다).

### 89.5 띄어쓰기 — 대기실 녹음기 안내
- `EscapeTextsSO.lobbyRecorderHint1`·`lobbyRecorderHint1b`: "…분신에게 **부착 시킬** 수 있습니다." → "…분신에게 **부착시킬** 수 있습니다."
- 지금 `EscapeTexts.asset`에는 이 두 값이 저장되어 있지 않아서 코드 기본값이 쓰인다. 에셋에 고친 값을 저장한다(코드 기본값은 그대로 — 코드 안 한글을 늘리지 않는다).
- 이 문장을 그대로 비교하는 기존 시험 `Request109Tests`(179줄)·`Request110Tests`(290줄)의 기대 문장도 함께 고친다.

## 90. 설계

- 거의 모두 **데이터(에셋·장면·프리팹의 글자 값)** 수정이라 새 클래스는 만들지 않는다. 문구는 지금처럼 에셋·인스펙터 값에 두고 코드에는 넣지 않는다(코드 한글 금지 규칙).
  - 예외 `KeyLayout.LabelOverride` 두 줄은 원래 코드에 있던 한글 글자라 그 자리에서 고친다(새로 늘리지 않음, §93 Q3).
- **SkillHud(캡슐화 유지)**: 쿠키 칸 수를 상수로 둔다.
```csharp
private const int SurvivorSlots = 1;   // 회피만 — 생존자 스킬이 생기면 2로
...
else if (me is HideOrSeekPlayer cookie)
{
    Set(slots[0], texts.skillDodge, KeyAction.Dodge, cookie.DodgeCooldownLeft, HideOrSeekPlayer.DodgeCooldown, null);
    if (cookie.DodgeCooldownLeft <= 0.05f && cookie.Stamina != null && !cookie.Stamina.CanDodge) slots[0].Cover.fillAmount = 1f;
    // Set(slots[1], texts.skillUnknown, null, 0f, 1f, null, disabled: true);
    // if (slots[2].Root.activeSelf) { for (int i = 2; i < slots.Length; i++) slots[i].Root.SetActive(false); Width(2); } // 쿠키는 칸 2개
    if (slots[SurvivorSlots].Root.activeSelf) { for (int i = SurvivorSlots; i < slots.Length; i++) slots[i].Root.SetActive(false); Width(SurvivorSlots); }
}
```
- **글자 바꾸기 방법**: YAML을 직접 고치지 않고 에디터에서 `SerializedObject`로 값을 바꾼다.
  - 장면은 열어서 값만 바꾸고 저장한다(시험 오브젝트 없음, Play 중에는 하지 않는다).
  - 프리팹은 `PrefabUtility.LoadPrefabContents` → 수정 → `SaveAsPrefabAsset`.
  - 바꾸기 전에 파일을 `Temp/r1127_backup/part11/`에 백업한다.
- **스위치(Photon ↔ Steam)**: 화면 글자만 바뀌고 네트워크로 오가는 값은 그대로다. 입장 문구는 받은 사람 화면에서 이름을 끼워 만든다(지금과 같음).
- **최적화**: 실행 비용 변화 없음. SkillHud는 칸이 하나 줄어 오히려 덜 그린다.

## 91. 단계

| 단계 | 내용 |
|---|---|
| T0 ✅ | 백업(GameLobbyScene.unity, EscapeTexts.asset, PlayerResultRow.prefab, SettingsMenu.prefab, GameSceneCore.prefab, KeyLayout.cs, SkillHud.cs, Request109/110Tests.cs) |
| T1 ✅ | '술래' 통일(§89.1) |
| T2 ✅ | '분신' 통일(§89.2) |
| T3 ✅ | 입장·퇴장 문구와 채팅 글자 크기(§89.3) |
| T4 ✅ | '미정' 칸 숨기기(§89.4) |
| T5 ✅ | 띄어쓰기 + 기존 시험 기대 문장(§89.5) |
| T6 ✅ | 컴파일·Console, EditMode, Play Mode 확인 |
| T7 ✅ | 진행 기록 |

## 92. 시험

### EditMode — `Assets/Editor/Tests/Request1127Part11Tests.cs` (새)
1. **보이는 글자에 '괴물' 없음**: EscapeTexts의 모든 문자열, SettingsMenu·GameSceneCore 키 이름, PlayerResultRow 이름표, 대기실 발표 배너 문구, `KeyLayout.LabelOverride`에 "괴물"이 없다. "거대 괴물"만 예외.
2. **'AI' 없음**: 같은 범위에 한글 앞뒤로 붙은 "AI"(예: "AI가", "내 AI")가 없다.
3. **입장·퇴장 문구**: `{0}`이 들어 있고, 영어 "Connected"가 없고, 채팅 글자 크기가 24다(대기실·맵 프리팹 둘 다).
4. **띄어쓰기**: "부착 시킬"이 없다.
5. 기존 `Request109Tests`·`Request110Tests`가 새 문장으로 통과한다.

### Play Mode (Photon 오프라인)
- 대기실: 입장 문구 "#1님이 들어왔습니다"가 24 크기로 보이고 녹음 안내와 겹침이 줄었는지 사진으로 확인.
- 맵(쿠키): 오른쪽 아래 스킬 칸이 회피 하나뿐인지. Tab 참가자 목록의 역할 이름.
- 맵(술래): 스킬 칸 5개 그대로인지, 참가자 목록에 "술래"로 나오는지.
- 설정 창 > 조작키 > 술래 탭 이름 확인.
- Console 오류·경고 없음.

## 93. 확인 질문

- **Q1.** 결과 화면 "거대 괴물에게 밟힘"의 **거대 괴물**(마녀가 부르는 큰 괴물)은 술래와 다른 존재라 그대로 두려고 해요. 맞나요?
- **Q2.** 채팅 글자 크기를 36 → **24**로 줄여요(채팅 칸에 약 9줄). 다른 크기를 원하시면 알려 주세요.
- **Q3.** `KeyLayout.cs`의 키 이름 두 줄은 원래 코드 안에 있던 한글이라 그 자리에서 "술래: ○○"로만 바꿔요(코드 한글을 새로 늘리지 않음). 괜찮을까요?

## 94. 상태
- 승인됨(질문 1~5 모두 "응", 말투 규칙 추천대로) — **✅ 구현·검증 완료** (§96).

## 95. 추가 — 한국어 문구 점검 (2026-11-28)

- 사용자 요청: 한국어로 바꾼 뒤에도 어색한 문구가 있는지 함께 본다.
- 방법: 장면·프리팹·설정 파일·아이템 정의에 저장된 플레이어용 한글 문구 약 250개 + 코드 기본값(에셋에 저장되지 않은 13개)을 모두 뽑아 읽었다(`Temp/ui_strings.txt`).

### 95.1 맞춤법·띄어쓰기 (확실히 틀린 것)

| 위치 | 지금 | 고친 글자 |
|---|---|---|
| 결과 화면 `PlayerResultRow.brokenLabel` | X 부숴짐 | X 부서짐 |
| 대기실 방 설정 `outOfRangeMessage` | 최소 {0}명, 최대 {1}명 까지 가능합니다. | 최소 {0}명, 최대 {1}명까지 가능합니다. |
| 맵 `departureMessage` | 술래가 나갔습니다. {0}초뒤에 대기실로 돌아갑니다. | 술래가 나갔습니다. {0}초 뒤에 대기실로 돌아갑니다. |
| 맵 나가기 확인 `leaveConfirmMessage` | 게임이 진행중입니다. 나가시겠습니까? | 게임이 진행 중입니다. 나가시겠습니까? |
| 첫 로비 종료 확인 버튼 | 아니오 | 아니요 |
| 대기실 녹음기 안내 `lobbyRecorderHint1·1b` | …분신에게 부착 시킬 수 있습니다. | …분신에게 붙일 수 있습니다. (§89.5보다 더 자연스럽게) |
| 녹음 버튼 `recordVoice` / `reRecordVoice` | 목소리 녹음(5초) / 다시 녹음 (5초) | 목소리 녹음 (5초) / 다시 녹음 (5초) (괄호 앞 띄어쓰기 통일) |
| 캐릭터 이름 `SkinCatalog` | 몽블랑백작 / 에이드공주 | 몽블랑 백작 / 에이드 공주 (다른 이름 "마카롱 할아버지"·"붕어빵 소년"과 같게 — 버튼에서 단어 중간 줄바꿈도 줄어든다) |
| 아이템 `Item_RepairKit` · `rocketKits` | 수리키트 / 수리키트 사용 {0} | 수리 키트 / 수리 키트 {0}개 사용 |

### 95.2 번역투·딱딱한 말

| 위치 | 지금 | 제안 |
|---|---|---|
| 첫 로비 `kickedMessage` | 방장에 의해 강퇴되었습니다. | 방장이 방에서 내보냈습니다. |
| 결과 화면 `witchKilledLabel` | 마녀에 의해 사망 | 마녀에게 부서짐 (쿠키는 "부서짐"을 쓰고, "거대 괴물에게 밟힘"과 모양도 맞춤) |
| 대기실 `readyForOthersFormat` | 술래: {0} — 방장 {1}의 시작을 기다리는 중 | 술래: {0} — 방장 {1}님이 시작하기를 기다리는 중 |
| 대기실 방 설정 이름 | 스파이(명) | 스파이 수 |
| 설정 창 소리 | 입력 크기 | 마이크 음량 |

### 95.3 같은 것을 다르게 부르는 곳

| 내용 | 지금 섞여 있는 말 | 제안 |
|---|---|---|
| 접속 지역(한국·일본·아시아·미국·유럽) | "국가" — 아시아·유럽은 나라가 아니다 | **지역** |
| 탈출 장치가 켜짐 | "건물 하나가 가동됐다!" / 순간이동 지도 "수리됨" | **가동**으로 통일("가동됨") |
| 탈출구 열림 알림 | `deviceComplete` "탈출구가 열렸습니다!" / `exitsOpened` "탈출구 두 곳이 열렸다!" | 말투만 통일(§95.4) |
| 참가자 기다림 | 대기실 "{0} / {1} 참가자를 기다리는 중" / 맵 "다른 참가자를 기다리는 중 ({0}/{1})" | 둘 다 "참가자를 기다리는 중 ({0}/{1})" |
| 말줄임표 | "..."(점 셋)과 "…"(한 글자)가 섞임 | "…"로 통일 |
| 아이템 이름 | "레드 버튼"만 영어 음역(나머지는 빨간 룬·빨간 막대사탕) | 빨간 버튼 |

### 95.4 말투가 섞여 있음 (사용자 결정 필요)

지금 같은 종류의 문구가 세 가지 말투로 섞여 있다.

| 종류 | 합니다체 | 해요체 | 반말(~다) |
|---|---|---|---|
| 모두에게 뜨는 사건 알림 | 스파이가 잡혔습니다 · 탈출구가 열렸습니다! · 마녀가 다가오고 있습니다… · 상자가 다시 채워졌습니다 | — | 건물 하나가 가동됐다! · 탈출구 두 곳이 열렸다! · 무지개 상자가 나타났다! · 모든 AI가 사라졌다! · 사이렌! 건물이 철창에 갇혔다 |
| 나에게 하는 안내·거절 | 맞지 않는 재료입니다 · 마이크가 없습니다 · 녹음된 목소리가 없습니다 · 참가 가능한 방이 없습니다. | 이 건물에는 이미 함정이 있어요 · 던지기가 취소됐어요 · 가마솥 안에 들어가야 신청돼요 | 마차를 세울 빈 곳이 없다 · 대포를 세울 빈 곳이 없다 · 껌에 붙었다! 느려집니다(한 줄 안에서도 섞임) |
| 확인 창 질문 | 로비로 나가시겠습니까? · 게임을 종료하시겠습니까? · 모든 키를 기본값으로 되돌리시겠습니까? | {0}님을 강퇴할까요? | — |

- **제안(추천)**:
  - 모두에게 뜨는 사건 알림 → **반말 "~했다!"** (짧고 게임다운 느낌, 지금 가장 많이 쓰는 말투)
  - 나에게 하는 안내·거절 → **해요체 "~해요"** (부드럽고, 최근에 넣은 문구들이 이미 이 말투)
  - 확인 창 질문 → **"~할까요?"**
- 정해지면 해당 문구를 모두 그 말투로 바꾼 표를 만들어 보여 드린 뒤 적용한다.

### 95.5 바꾸지 않는 것
- 아이템 이름("기어", "스턴건", "초콜릿 원유" 등)은 뜻이 통하고 취향 문제라 그대로 둔다.
- "당신은 스파이입니다!", "관전 중: {0} (Space: 다음 · 우클릭 드래그: 시점 회전)" 같은 안내는 자연스러워서 그대로 둔다.

### 95.6 시험 추가 (§92에 더함)
- 맞춤법 표(§95.1)의 틀린 글자("부숴짐", "아니오", "초뒤에", "진행중", "명 까지", "부착 시킬")가 플레이어용 문구 어디에도 없다.
- 말줄임표 "..."가 플레이어용 문구에 없다.

## 96. 진행 기록 (2026-11-28)

- 사용자 답: 말투 규칙 추천대로 · "국가" → "지역" · "거대 괴물" 그대로 · 채팅 24 · 키 이름 두 줄 그 자리에서 고침 — 모두 "응".

| 단계 | 상태 | 내용 |
|---|---|---|
| T0 | ✅ | 백업 `Temp/r1127_backup/part11/`(장면 2, 프리팹 6, 에셋 4, 코드 2) |
| T1 | ✅ | '술래' 통일 — 대기실 발표 3, 가마솥 2, 참가자 목록 1, 결과 화면 2, 키 이름 6(프리팹 4 + 맵 공용 프리팹 덮어쓰기 2 + 코드 2) |
| T2 | ✅ | '분신' 통일 2 |
| T3 | ✅ | 입장 "{0}님이 들어왔습니다"(초록) · 퇴장 "{0}님이 나갔습니다"(`#ff6666`) · 채팅 글자 36 → 24 (대기실 장면 + 맵 공용 프리팹, 맵 5곳 모두 이어받음 확인) |
| T4 | ✅ | `SkillHud` — 쿠키·스파이는 회피 칸 하나(`SurvivorSlots = 1`). 술래가 되면 다시 5칸. 예전 줄 주석 |
| T5 | ✅ | §95 맞춤법·번역투·용어·말투 전체 적용, 에셋에 없던 코드 기본값 3개(녹음기 안내 2, 커서 안내 1)는 에셋에 저장. 기존 시험 `Request109Tests`·`Request110Tests` 기대 문장 갱신(예전 줄 주석) |
| T6 | ✅ | 아래 |
| T7 | ✅ | 이 기록 |

### 바꾼 방법
- 에디터 안에서 `SerializedObject`로 **글자 값이 정확히 같은 것만** 바꿨다(77개 규칙, 92곳). 장면은 열어서 바꾸고 저장, 프리팹은 `LoadPrefabContents` → `SaveAsPrefabAsset`. 시험 오브젝트는 넣지 않았다.
- 바뀐 목록 전체: `Temp/p11_changes.txt`.
- 말투 규칙(§95.4): 모두에게 뜨는 알림 "~했다!", 나에게 하는 안내·거절 "~해요", 확인 창 "~할까요?".
  - 예: "스파이가 잡혔다!" · "탈출구가 열렸다!" · "마녀가 다가오고 있다…" / "맞지 않는 재료예요" · "마이크가 없어요" · "마차를 세울 빈 곳이 없어요" · "껌에 붙었어요! 느려져요" / "로비로 나갈까요?" · "게임을 종료할까요?" · "모든 키를 기본값으로 되돌릴까요?"
  - 6부 G10 문구도 규칙대로: "술래가 나갔습니다. {0}초뒤에 대기실로 돌아갑니다." → "술래가 나갔다! {0}초 뒤에 대기실로 돌아간다."
- 코드 기본값(`EscapeTextsSO.cs`·`GameManager.cs`)의 예전 문구는 바꾸지 않았다(코드 안 한글을 늘리지 않음 — 에셋 값이 쓰인다).

### 검증
- **컴파일** 오류·경고 0(시험 파일의 TMP 참조 오류 1회 → 직렬화 값으로 읽게 고침).
- **EditMode**: 새 `Request1127Part11Tests` 5개 + `Request109Tests`·`Request110Tests` = 46/46 통과. `EscapeTests`·`Request1127Part10Tests` 함께 돌림 — 실패는 원래 있던 `EscapeTests.Settings_AssetMatchesReform`(최소 인원 4 vs 2) 하나.
  - 새 시험: ① 플레이어용 문구 어디에도 '괴물' 없음("거대 괴물" 제외) ② 한글에 붙은 'AI' 없음 ③ 틀린 글자·"..." 없음 ④ 입장·퇴장 문구 한국어 + 채팅 24 ⑤ 캐릭터 이름 띄어쓰기. 시험 코드 안 한글은 모두 `\u` 표기.
- **Play Mode (Photon 오프라인)**
  - 대기실: 채팅 "#1님이 들어왔습니다"(24 크기), 알림 "미리 녹음한 목소리를 분신에게 붙일 수 있어요.", 캐릭터 버튼 "몽블랑 백작"·"에이드 공주".
  - 맵 쿠키: 스킬 칸 1개 [회피], 참가자 목록 [방장 쿠키].
  - 맵 술래: 스킬 칸 5개 [돌진·사이렌 함정·수색 폭탄·순간이동·바주카포], 참가자 목록 [방장 술래].
  - 첫 로비: [지역] 두 곳, 입력 칸 "방 이름을 입력하세요…". 설정 > 조작키 > 술래 탭: 술래: 돌진 / 사이렌 함정 / 수색 폭탄 / 잡기 / 순간이동 지도 / 바주카 조준.
  - Console 오류·경고 0. 에디터 NetMode는 사용자가 정한 `photon` 그대로.
- **남은 것(2·3단계 범위)**: 채팅 입장 문구가 작아졌지만 녹음 안내 글자와 여전히 겹친다(위치 문제). 캐릭터 버튼이 좁아 "몽블랑 백 / 작"처럼 여전히 줄이 바뀐다(버튼 폭 문제). 첫 로비의 "지역" 두 곳(방 만들기용·목록 보기용)은 이름이 같다.


---

# 12부 — UI 점검 2·3단계: 겹침과 배치 고치기 (2026-11-28)

## 97. 범위

- 2단계(겹침): O1 대기실 알림 줄 · O2 녹음 안내 · O3 채팅 칸 · O4 술래 폭탄 글자 중복 · O5 마녀 장면 중 HUD.
- 3단계(배치): L1 캐릭터 버튼 · L2 첫 로비 "지역" 두 곳 · L3 빈 방 안내 · L4 결과 화면 · L5 설정 조작키 목록 · L6 녹음기 글꼴.
- 4단계(디자인 통일 — 나무 틀 모양)는 이번 범위가 아니다.

## 98. 코드 추적 (실제 코드·실측)

| 번호 | 지금 | 원인 |
|---|---|---|
| O1 | 대기실 알림 "미리 녹음한 목소리를…"(폭 1100)가 캐릭터 버튼(위 −10~−120)과 오른쪽 대기실 창(화면 x 1300~1900)을 가림 | `LobbyRecorder.cs:417`이 `HudNoticeBoard.Create(canvas)`를 그대로 불러 **맵과 같은 자리**(위 −100, 가운데, 폭 1100)에 줄을 만든다(`HudNoticeBoard.cs:10~22` 상수) |
| O2 | 녹음 안내 "왼쪽 클릭을 누르고 있으면 녹음"(왼쪽 아래 24, 88)이 채팅 칸(화면 y 90부터) 안쪽 아래와 겹침 | `VoiceRecorderPanel.cs:54` 자리 고정 |
| O3 | 채팅 칸(`PanelLogMsg`, 530×190)이 화면에서는 795×285 — 아이템 칸 왼쪽 끝(화면 x 773)을 넘음. 메시지가 없어도 회색 상자가 늘 보임 | 채팅 캔버스 배율이 HUD와 달라 1.5배로 그려진다. 크기는 `GameLobbyScene`·`GameSceneCore.prefab`에 저장 |
| O4 | 술래 화면 아래 "폭탄 3/3"이 스킬 칸 "사이렌 함정 3/3"과 같은 정보 | `EscapeHud.cs` `bombText`·`RefreshBombs` (스킬 칸이 생기기 전에 넣은 표시) |
| O5 | 마녀 등장 장면 동안 아이템 칸·재료 목록·스킬 칸이 장면 위에 남음 | `EscapeHud.Update`는 결과 화면일 때만 숨긴다. 장면 중 신호 `PlayerInput.CutsceneActive`가 이미 있다 |
| L1 | 캐릭터 버튼 100×100, 글자 24 → "마카롱 할 / 아버지", "몽블랑 백 / 작" | 버튼이 이름보다 좁다(`GameLobbyScene` `SkinSelectPanel` 560 폭, 가로 배치) |
| L2 | 첫 로비 "지역" 두 곳(방 만들기 줄 · 목록 보기 줄) 이름이 같음 | `LobbyPanel.prefab` `Row_Region`·`Row_ViewRegion` 이름표 |
| L3 | 방 목록이 비어도 아무 글자 없음 | `LobbyController.RefreshRoomListView`(269줄)에 빈 상태 처리 없음 |
| L4 | 결과 화면: 승패 제목 없음, "0 / 1"이 무엇인지 설명 없음, 줄 글자 18(300×30 줄) | `ResultScreenController`(`Present`·`PresentEscape`)·`PlayerResultRow.prefab` |
| L5 | 설정 > 조작키 목록 마지막 줄이 반쯤 잘리고 스크롤 막대가 없음 | `SettingsMenu.prefab` `ControlsPage/Scroll`의 `verticalScrollbar` 없음 |
| L6 | 대기실 녹음기 글자("들어보기", 녹음 안내)만 Unity 기본 글꼴(Arial 계열) | `VoiceRecorderPanel.NewText`가 `UnityEngine.UI.Text` + `LegacyRuntime.ttf` |

- **바꾸지 않는 것**: 술래도 아이템을 주울 수 있어서(`EscapeAuthority.CanPickUp`에 술래 제한 없음) 술래의 아이템 칸은 그대로 둔다.

## 99. 설계 — 객체지향 4특성 · 스위치 고려

| 특성 | 적용 |
|---|---|
| 캡슐화 | 알림판 줄 자리는 `NoticeBoardLayout`(값 묶음) 안에만. 채팅 칸 사라짐 시간 계산은 `ChatActivity`(순수 클래스) 안에만. 결과 제목 고르기는 `ResultHeadline` 안에만 |
| 추상화 | 알림판은 "어느 화면인지"를 모르고 `NoticeBoardLayout`만 받는다. 장면 중 숨김은 `HudCutsceneHider`가 "숨길 것 / 남길 것"만 안다 |
| 상속 | `ChatIdleFade`·`HudCutsceneHider`는 `MonoBehaviour`, `NoticeBoardLayout`은 불변 값(readonly struct) |
| 다형성 | `NoticeBoardLayout.Map` / `NoticeBoardLayout.Lobby` 두 배치를 같은 `Create`에 넘긴다. 결과 제목은 `ResultHeadline.For(...)`가 판 결과마다 종류를 고른다 |

- **스위치(Photon ↔ Steam)**: 모두 내 화면 표시만 바꾼다. 네트워크 키·메시지는 그대로이고, 결과 제목도 이미 동기화된 `GameResult`·탈출 상태만 읽는다.
- **최적화**
  - 채팅 칸 사라짐은 `CanvasGroup.alpha` 하나만 바꾸고, 변화가 끝나면 매 프레임 작업이 없다.
  - 장면 중 숨김은 신호가 바뀔 때만 값을 쓴다.
  - 결과 제목은 결과가 나올 때 한 번만 정한다.
- **문구**는 코드가 아니라 프리팹·장면 값에 둔다(코드 한글 금지). 코드 기본값은 영어로 둔다.

## 100. 코드 스니펫

### 100.1 O1 — `UI/Notices/NoticeBoardLayout.cs` (새) + `HudNoticeBoard`
```csharp
// Where the top-centre notice lanes sit (1920x1080 reference, top-anchored). Map = the old constants.
public readonly struct NoticeBoardLayout
{
    public readonly float TimerTop, ToastTop, WarningTop, Width, OffsetX;
    public NoticeBoardLayout(float timerTop, float toastTop, float warningTop, float width, float offsetX)
    { TimerTop = timerTop; ToastTop = toastTop; WarningTop = warningTop; Width = width; OffsetX = offsetX; }

    public static readonly NoticeBoardLayout Map = new NoticeBoardLayout(-30f, -100f, -310f, 1100f, 0f);
    // Waiting room: character buttons occupy the top (-10..-120) and the room panel the right side (x >= 1300):
    // notices go below the buttons and a little to the left so they stay clear of both.
    public static readonly NoticeBoardLayout Lobby = new NoticeBoardLayout(-140f, -140f, -360f, 860f, -170f);
}

// HudNoticeBoard
// public static HudNoticeBoard Create(Transform hudCanvas)
public static HudNoticeBoard Create(Transform hudCanvas) => Create(hudCanvas, NoticeBoardLayout.Map);
public static HudNoticeBoard Create(Transform hudCanvas, NoticeBoardLayout layout)
{
    var board = hudCanvas.gameObject.AddComponent<HudNoticeBoard>();
    board.lanes[NoticeLaneKind.Timer] = new ValueLane(Lane(hudCanvas, "TimerLane", layout, layout.TimerTop, 60f), 400f, 44f, new Color(1f, 0.25f, 0.25f));
    board.lanes[NoticeLaneKind.Toast] = new StackLane(Lane(hudCanvas, "ToastLane", layout, layout.ToastTop, StackLane.RowStep * StackLane.Rows), layout.Width);
    board.lanes[NoticeLaneKind.Warning] = new StickyLane(Lane(hudCanvas, "WarningLane", layout, layout.WarningTop, 60f), Mathf.Min(900f, layout.Width), new Color(1f, 0.86f, 0.2f));
    Current = board;
    return board;
}

// LobbyRecorder.cs:417
// HudNoticeBoard board = ... HudNoticeBoard.Create(canvas.transform) : null;
HudNoticeBoard board = HudNoticeBoard.Current != null ? HudNoticeBoard.Current : canvas != null ? HudNoticeBoard.Create(canvas.transform, NoticeBoardLayout.Lobby) : null;
```

### 100.2 O2 — 녹음 안내를 "들어보기" 버튼 오른쪽으로 (`VoiceRecorderPanel.cs:54`)
```csharp
// hintLabel = NewText("RecordHint", new Vector2(0f, 0f), new Vector2(24f, 88f), new Vector2(560f, 36f), 22, TextAnchor.MiddleLeft);
hintLabel = NewText("RecordHint", Vector2.zero, new Vector2(210f, 34f), new Vector2(560f, 36f), 22, TextAlignmentOptions.MidlineLeft); // beside the Listen button, below the chat box
```

### 100.3 O3 — 채팅 칸 폭 530 → 420(화면 630) + 쉬면 사라짐
```csharp
// Chat/ChatActivity.cs (pure): fully shown for HoldSeconds after the last activity, then fades over FadeSeconds.
public sealed class ChatActivity
{
    public const float HoldSeconds = 10f, FadeSeconds = 1.5f;
    private float lastActive = float.NegativeInfinity;
    public void Touch(float now) => lastActive = now;
    public float AlphaAt(float now, bool typing) =>
        typing ? 1f : 1f - Mathf.Clamp01((now - lastActive - HoldSeconds) / FadeSeconds);
}

// Chat/ChatIdleFade.cs — on PanelLogMsg (CanvasGroup on the panel). GameManager calls Touch when a line is added.
public sealed class ChatIdleFade : MonoBehaviour
{
    [SerializeField] private TMP_InputField input;
    private readonly ChatActivity activity = new ChatActivity();
    private CanvasGroup group;
    public static ChatIdleFade Current { get; private set; }
    private void Awake() { group = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; Current = this; activity.Touch(Time.unscaledTime); }
    public void Touch() => activity.Touch(Time.unscaledTime);
    private void Update()
    {
        float a = activity.AlphaAt(Time.unscaledTime, input != null && input.isFocused);
        if (!Mathf.Approximately(group.alpha, a)) group.alpha = a;
    }
}
// GameManager.LogMsg → after txtLogMsg.text = ...;  ChatIdleFade.Current?.Touch();
```
- 채팅을 치려고 키를 눌러 입력 칸이 켜지면 바로 다시 보인다(`isFocused`).
- 폭: `GameLobbyScene`·`GameSceneCore.prefab`의 `PanelLogMsg` 530 → 420. 녹음 상태 글자(화면 x 660부터)와도 떨어진다.

### 100.4 O4 — 술래 폭탄 글자 끄기 (`EscapeHud.cs`)
```csharp
// RefreshBombs();   // Request1127 12부 O4: 스킬 칸 "사이렌 함정 3/3"과 같은 정보 — 아래 표시는 쓰지 않는다
if (bombText.gameObject.activeSelf) bombText.gameObject.SetActive(false);
```

### 100.5 O5 — 마녀 장면 중 HUD 숨김 (`Escape/HudCutsceneHider.cs`, 새)
```csharp
// While a cutscene plays (PlayerInput.CutsceneActive) the HUD fades out except the notice lanes (they carry the story).
public sealed class HudCutsceneHider : MonoBehaviour
{
    private const float FadeSpeed = 4f;
    private CanvasGroup group;
    private bool lastCutscene;
    public void Init(params RectTransform[] keep)
    {
        group = gameObject.GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        foreach (RectTransform k in keep) if (k != null) (k.GetComponent<CanvasGroup>() ?? k.gameObject.AddComponent<CanvasGroup>()).ignoreParentGroups = true;
    }
    private void Update()
    {
        float target = PlayerInput.CutsceneActive ? 0f : 1f;
        if (Mathf.Approximately(group.alpha, target)) return;
        group.alpha = Mathf.MoveTowards(group.alpha, target, FadeSpeed * Time.unscaledDeltaTime);
    }
}
// EscapeHud.Create: go.AddComponent<HudCutsceneHider>().Init(board.LaneRoots());   // TimerLane · ToastLane · WarningLane
```

### 100.6 L1 — 캐릭터 버튼 (`GameLobbyScene` 값)
- 버튼 100×100 → **150×80**, 이름 글자 24 → **22**, 줄바꿈은 띄어쓰기에서만(이름이 두 단어면 두 줄로 깔끔하게).
- `SkinSelectPanel` 폭 560 → **810**(5칸 × 150 + 사이 4 × 10 + 여백). 위 자리(−65)는 그대로.

### 100.7 L2 — 첫 로비 이름표 (`LobbyPanel.prefab`)
- 방 만들기 줄 `Row_Region`: "지역" 그대로. 목록 보기 줄 `Row_ViewRegion`: "지역" → **"목록 지역"** (§104 Q1).

### 100.8 L3 — 빈 방 안내 (`LobbyController`)
```csharp
[SerializeField] private TMP_Text emptyListText; // "열린 방이 없어요. 방을 만들어 보세요!" (프리팹 값)

private void RefreshRoomListView()
{
    ... // 예전 그대로
    if (emptyListText != null && emptyListText.gameObject.activeSelf != (roomListItems.Count == 0))
        emptyListText.gameObject.SetActive(roomListItems.Count == 0);
}
```
- `LobbyPanel.prefab`의 방 목록 `Viewport` 가운데에 글자(26, 흐린 색)를 하나 만들어 연결한다. `ClearRoomListView` 뒤에도 같은 처리.

### 100.9 L4 — 결과 화면 (`Monster/ResultHeadline.cs` 새 + `ResultScreenController` + 프리팹)
```csharp
public enum ResultHeadlineKind : byte { CookiesWin, MonsterWins, CookiesEscaped }

// Which headline a finished round gets (pure — EditMode tests).
public static class ResultHeadline
{
    public static ResultHeadlineKind For(GameResult result, bool monsterWinsEscape, int escapedCookies)
    {
        if (result == GameResult.EscapeEnded) return monsterWinsEscape || escapedCookies == 0 ? ResultHeadlineKind.MonsterWins : ResultHeadlineKind.CookiesEscaped;
        return result == GameResult.MonsterWins ? ResultHeadlineKind.MonsterWins : ResultHeadlineKind.CookiesWin;
    }
}

// ResultScreenController (new serialized fields; text values live in the prefab)
[SerializeField] private TMP_Text headlineText;
[SerializeField] private string cookiesWinText = "Cookies win!";
[SerializeField] private string monsterWinsText = "The seeker wins!";
[SerializeField] private string cookiesEscapedFormat = "{0} cookie(s) escaped!";
[SerializeField] private string remainingFormat = "Cookies left {0} / {1}";
[SerializeField] private string escapedCountFormat = "Escaped {0} / {1}";

private void SetHeadline(ResultHeadlineKind kind, int escaped)
{
    if (headlineText == null) return;
    headlineText.text = kind == ResultHeadlineKind.CookiesWin ? cookiesWinText
        : kind == ResultHeadlineKind.MonsterWins ? monsterWinsText : string.Format(cookiesEscapedFormat, escaped);
}
// Present():        remainingCountText.text = string.Format(remainingFormat, aliveCount, cookieCount); SetHeadline(ResultHeadline.For(result, false, 0), 0);
// PresentEscape():  remainingCountText.text = string.Format(escapedCountFormat, escapedCookies, cookieCount); SetHeadline(ResultHeadline.For(GameResult.EscapeEnded, monsterWins, escapedCookies), escapedCookies);
```
- 프리팹 값(한국어): 제목 "쿠키 승리!" / "술래 승리!" / "쿠키 {0}명 탈출!", 숫자 "남은 쿠키 {0} / {1}" / "탈출한 쿠키 {0} / {1}".
- `GameSceneCore.prefab` `ResultScreen`에 제목 글자(위 0.8~0.92, 64 굵게, 흰색 + 그림자)를 만든다.
- `PlayerResultRow.prefab`: 줄 300×30 → **640×44**, 이름 360 / 상태 280, 글자 18 → **26**.

### 100.10 L5 — 설정 조작키 목록 스크롤 막대 (`SettingsMenu.prefab`)
- `ControlsPage/Scroll`에 세로 스크롤 막대를 만들어 연결한다(`verticalScrollbarVisibility = AutoHideAndExpandViewport`). 막대 색은 지금 설정 창 색(흰 버튼·노란 탭)에 맞춘다.
- 줄 높이 54 + 사이 6 = 60. 보이는 높이를 60의 배수로 맞춰 마지막 줄이 반쯤 잘리지 않게 한다.

### 100.11 L6 — 녹음기 글자 글꼴 (`VoiceRecorderPanel.cs`)
- `UnityEngine.UI.Text` + `LegacyRuntime.ttf` → `TextMeshProUGUI` + 게임 기본 글꼴(`TMP_Settings.defaultFontAsset`, 다른 화면과 같은 한글 글꼴).
- 외곽선은 TMP 외곽선(0.2)으로 같은 느낌을 낸다. 예전 줄은 주석으로 남긴다.

## 101. 단계

| 단계 | 내용 |
|---|---|
| U0 ✅ | 백업 `Temp/r1127_backup/part12/` |
| U1 ✅ | O1 알림판 배치 |
| U2 ✅ | O2 녹음 안내 자리 + L6 녹음기 글꼴 |
| U3 ✅ | O3 채팅 칸 폭 + 쉬면 사라짐 |
| U4 ✅ | O4 술래 폭탄 글자 + O5 장면 중 HUD 숨김 |
| U5 ✅ | L1 캐릭터 버튼 + L2 이름표 + L3 빈 방 안내 |
| U6 ✅ | L4 결과 화면 |
| U7 ✅ | L5 설정 스크롤 막대 |
| U8 ✅ | 컴파일·Console, EditMode, Play Mode(사진 + 겹침 자동 검사) |
| U9 ✅ | 진행 기록 |

## 102. 시험

### EditMode — `Request1127Part12Tests.cs` (새)
1. `NoticeBoardLayout.Lobby` 알림 줄이 캐릭터 버튼 영역(위 −120까지)과 대기실 창(x ≥ 1300)에 닿지 않는다. `Map`은 예전 값 그대로(맵 화면 변화 없음).
2. `ChatActivity`: 10초 동안 1, 11.5초 뒤 0, 입력 중이면 늘 1, 새 메시지가 오면 다시 1.
3. `ResultHeadline.For`: 쿠키 승 / 술래 승 / 탈출 판 0명(술래 승) / 탈출 판 n명(쿠키 탈출).
4. 프리팹 값: 결과 제목 문구 3개·숫자 문구 2개가 한국어이고 `{0}`가 있다. 결과 줄 글자 26. 캐릭터 버튼 150×80. 설정 목록에 스크롤 막대가 연결됨. 빈 방 안내 글자가 연결됨.

### Play Mode (Photon 오프라인, 1920×1080)
- 대기실: 사진 + 겹침 자동 검사에서 알림 줄 × 캐릭터 버튼 / 대기실 창, 채팅 × 녹음 안내 겹침이 **없어짐**. 캐릭터 이름 한 단어도 중간에서 안 끊김. 채팅 칸이 10초 뒤 사라지고 새 메시지에 다시 보임.
- 맵: 채팅 × 아이템 칸 겹침 없음. 술래 화면 "폭탄 3/3" 없음. 마녀 장면 동안 아이템 칸·스킬 칸이 숨고 알림은 보임, 끝나면 돌아옴.
- 첫 로비: "목록 지역", 방이 없을 때 안내 글자. 설정 > 조작키 스크롤 막대.
- 결과 화면: 제목·숫자 설명·큰 줄 글자 사진.
- Console 오류·경고 없음.

## 103. 위험과 대처

| 위험 | 대처 |
|---|---|
| 알림판을 쓰는 다른 곳(맵)의 자리가 바뀜 | 맵은 `NoticeBoardLayout.Map`(예전 상수 그대로) — 시험으로 확인 |
| 채팅이 사라져 메시지를 놓침 | 새 메시지가 오면 10초 동안 다시 보이고, 입력 중에는 늘 보인다 |
| 장면 중 숨김이 끝나지 않음 | `CutsceneActive`가 꺼지면 바로 돌아온다. 결과 화면 숨김은 예전 규칙 그대로 |
| 장면·프리팹 값 수정 | 에디터 기능으로 값만 바꾸고 백업한다. Play 중에는 하지 않는다 |

## 104. 확인 질문

- **Q1.** 첫 로비 아래쪽(방 목록 보기) 이름표를 **"목록 지역"**으로 할까요?
- **Q2.** 채팅 칸은 **10초 동안 아무 일 없으면 서서히 사라지고**, 새 메시지가 오거나 채팅 키를 누르면 다시 보이게 할까요? (아니면 회색 상자만 숨기고 글자는 늘 보이게)
- **Q3.** 결과 화면 제목 **"쿠키 승리!" / "술래 승리!" / "쿠키 {0}명 탈출!"**, 숫자 설명 **"남은 쿠키 {0} / {1}" / "탈출한 쿠키 {0} / {1}"** 괜찮을까요?
- **Q4.** 마녀 등장 장면 동안 **알림 줄만 남기고 나머지 HUD를 숨기는 것** 괜찮을까요?

## 105. 상태
- 계획 작성 완료 → §106 답변 반영, **✅ 구현·검증 완료** (§107).

## 106. 사용자 답변 반영 (2026-11-28) — 승인

- **Q1** 권장안대로: 아래쪽 이름표 "목록 지역".
- **Q2** **회색 상자만 숨기고 글자는 늘 보인다.** → `ChatIdleFade`는 채팅 칸의 바탕(`Image`)과 스크롤 막대만 흐리게 하고, 글자(`txtLogMsg`)는 그대로 둔다. 바탕 그룹에만 `CanvasGroup`을 두고, 글자 쪽은 `ignoreParentGroups`로 빠진다.
- **Q3** **승리 조건이 이제 없으므로 승패 제목("쿠키 승리!"·"술래 승리!")은 넣지 않는다.** 그 밖은 권장안대로:
  - 탈출 판 결과 제목 **"쿠키 {0}명 탈출!"**(0명이어도 같은 모양).
  - 숫자 설명 "탈출한 쿠키 {0} / {1}"(탈출 판) · "남은 쿠키 {0} / {1}"(예전 판 결과 경로).
  - 줄 글자 26.
  - `ResultHeadlineKind`의 승패 항목을 없애고 `ResultHeadline.TextFor(result, escaped, format)` — 탈출 판만 제목, 그 밖은 제목을 숨긴다.
- **Q4** 응: 마녀 장면 동안 알림 줄만 남기고 HUD를 숨긴다.
- 대기실 알림판 배치: 대기실은 알림(Toast) 줄만 쓰므로(`HudBoardAlertOutput`) `Lobby = (timer −380, toast −140, warning −440, 폭 860, 가로 −170)`.

## 107. 진행 기록 (2026-11-28)

| 단계 | 상태 | 내용 |
|---|---|---|
| U0 | ✅ | 백업 `Temp/r1127_backup/part12/`(코드 7, 장면 1, 프리팹 4) |
| U1 | ✅ | O1 `NoticeBoardLayout`(새, Map = 예전 상수 · Lobby) + `HudNoticeBoard.Create(parent, layout)`, `LobbyRecorder`가 Lobby 배치 사용 |
| U2 | ✅ | O2 녹음 안내를 "들어보기" 오른쪽(210, 34)으로 · L6 녹음기 글자 3개를 TMP(게임 글꼴 + 외곽선)로 |
| U3 | ✅ | O3 채팅 칸 530 → 420(화면 795 → 630, 대기실·맵 공용 프리팹) · `ChatActivity`(새, 순수) + `ChatIdleFade`(새) — 10초 쉬면 1.5초 동안 회색 바탕·스크롤 막대만 흐려지고 글자는 그대로, 새 줄·입력 중이면 다시 보임 |
| U4 | ✅ | O4 술래 "폭탄 n/n" 글자 끔(스킬 칸에 같은 정보) · O5 `HudCutsceneHider`(새) — 장면 중 HUD 흐림, 알림 줄 3개는 `ignoreParentGroups`로 남김 |
| U5 | ✅ | L1 캐릭터 버튼 144×80, 묶음 760 폭 · 가운데에서 왼쪽 60(오른쪽 대기실 창과 겹치지 않게), 이름 한 줄 + 자동 크기 16~22 · L2 "목록 지역"(자동 크기 12~19) · L3 빈 방 안내 `emptyListText` |
| U6 | ✅ | L4 `ResultHeadline`(새, 순수) — 탈출 판만 제목 "쿠키 {0}명 탈출!", 승패 제목 없음 · 숫자 "탈출한 쿠키 {0} / {1}" / "남은 쿠키 {0} / {1}" · 결과 줄 600×44, 가운데 모음(이름 오른쪽 정렬 300 + 상태 왼쪽 정렬 260), 글자 26(상태 글자의 자동 축소 끔) |
| U7 | ✅ | L5 설정 > 조작키 목록 오른쪽 스크롤 막대(노란 손잡이), 목록 폭은 막대만큼 줄임 |
| U8 | ✅ | 아래 |
| U9 | ✅ | 이 기록 |

### 계획과 다른 점
- **캐릭터 버튼**: 계획의 150×80·810 폭은 오른쪽 대기실 창(x 1300부터)과 65만큼 새로 겹쳐서 144×80·760 폭 + 왼쪽 60으로 바꿨다(x 520~1280).
- **이름 줄바꿈**: 게임 글꼴은 한글을 글자마다 끊어서("마카롱 할아버 / 지") 줄바꿈 대신 한 줄 + 자동 크기(16~22)로 했다.
- **녹음기 글자 오류**: TMP 글자는 처음 값이 null이라 `statusLabel.text.Length`에서 NullReferenceException이 났다(Play Mode에서 찾음) → 빈 글자로 시작 + `IsNullOrEmpty` 검사.
- **채팅 흐림 방식**: 그룹(CanvasGroup) 대신 바탕 그림 색만 바꾼다(안쪽 가림 Mask가 같이 사라지지 않게). 사용자 결정대로 글자는 늘 보인다.
- **결과 줄**: 가로 배치가 칸을 양 끝으로 벌려(`childForceExpandWidth`) 가운데로 모았다.
- 목록 높이를 줄 높이 배수로 맞추는 것은 하지 않았다 — 스크롤 막대로 더 있다는 것이 보인다.

### 검증
- **컴파일** 오류·경고 0.
- **EditMode**: `Request1127Part12Tests` 5개(알림 자리 · 채팅 흐림 시간 · 장면 숨김 · 결과 제목 · 프리팹 값) + 11부·10부·녹음기 문구 시험 = 73/73 통과. 전체 시험: 아래 §107.1.
- **Play Mode (Photon 오프라인, 1920×1080)** — 겹침 자동 검사:
  - 대기실: **겹침 0**(예전 4 — 알림 × 캐릭터 버튼, 알림 × 대기실 창, 채팅 × 녹음 안내, 채팅 × 녹음 상태). 캐릭터 이름 5개 모두 한 줄. 6초 바탕 0.43 → 17초 0(글자 그대로 1). 녹음 안내 TMP.
  - 맵(쿠키): **겹침 0**(예전 채팅 × 아이템 칸). 마녀 장면 중 HUD 0, 알림 줄 남음, 끝나면 1로 돌아옴.
  - 맵(술래): 아래 "폭탄 3/3" 없음, 스킬 칸 "사이렌 함정 3/3" 그대로.
  - 결과 화면: 제목 "쿠키 0명 탈출!", "탈출한 쿠키 0 / 1", 줄 "(쿠키) 탈출 실패" 가운데, 겹침 0.
  - 첫 로비: 빈 방 안내 보임, "목록 지역"(15.9 크기, 넘침 없음). 설정 > 조작키 스크롤 막대 보임.
  - Console 오류·경고 0(위 null 오류 고친 뒤). 에디터 NetMode는 사용자가 정한 `photon` 그대로.
- **남은 것(4단계 범위)**: 설정 창·메뉴 창·대기실 화면의 디자인 통일(나무 틀), 첫 로비 아래 줄이 좁아 "목록 지역" 글자가 작다(15.9).

### 107.1 전체 시험 (EditMode, 80개 시험 클래스를 묶음으로 나눠 실행)
- 한 번에 다 돌리면 시작 단계에서 시간 초과가 나서 묶음으로 나눴다. `Request103Tests`는 따로 19/19 통과.
- 실패는 원래부터 있던 3개뿐: `EscapeTests.Settings_AssetMatchesReform`(최소 인원 4 vs 2), `Request1107Tests`(거대 괴물 30%), `Request1122Tests`(음악 길이).
- 실행 중 한 번 "Play Mode 중에는 시험을 시작할 수 없음"이 나왔다 — 사용자가 그동안 Play를 한 것으로 보여 기다렸다가 다시 돌렸다.

## 108. 추가 — 채팅 칸 마우스 휠 빠르기 (2026-11-28) — ✅

- **요청**: 채팅 칸을 휠로 올리는 속도가 너무 느리다 → 첫 로비 방 목록과 같은 빠르기로.
- **원인**: 첫 로비 방 목록은 `UiScrollTuning.RoomList = 30`을 `ScrollSensitivityApplier`로 넣는데(§109 S1), 채팅 칸(`PanelLogMsg`의 ScrollRect)은 기본값 **1**이었다.
- **수정(같은 방식 재사용)**
  - `Lobby/UiScrollTuning.cs`: `public const float Chat = RoomList;` (값 한 곳에서 관리, 로비 목록을 바꾸면 채팅도 같이)
  - `GameManager.Awake`: 채팅 칸을 찾은 자리에서 `ScrollSensitivityApplier.Apply(scroll, new FixedScrollSpeed(UiScrollTuning.Chat))` — 대기실·맵 모두(같은 코드).
- **검증**: 컴파일 0. 시험 `ChatScroll_SameSpeedAsLobbyRoomList` 추가, `Request1127Part12Tests`·`Part11Tests` 11/11. Play Mode(대기실, 채팅 40줄): 휠 한 칸에 **30px**(예전 1px) — 첫 로비 방 목록과 같다. Console 오류·경고 0.


---

# 13부 — UI 점검 4단계: 나무 틀 디자인 통일 (2026-11-29)

## 109. 범위

- 첫 로비(LobbyScene)의 나무 틀·보라 보석 모양을 아래 화면에도 입힌다.
  - **A** 설정 창(`SettingsMenu.prefab` — 첫 로비·대기실·맵이 함께 쓴다)
  - **B** 메뉴 창(ESC — 대기실·맵 `EscMenu`, 첫 로비 `LobbyEscMenu`)
  - **C** 확인 창(`ConfirmDialog` — "로비로 나갈까요?", 첫 로비 "게임을 종료할까요?", 설정 "기본값으로 되돌릴까요?")
  - **D** 대기실 화면(`GameLobbyPanel.prefab`·`PlayerListItem.prefab`·캐릭터 버튼·방 설정 창·녹음기 "들어보기" 버튼)
- 창이 열리면 뒤를 어둡게(같은 세기).
- **범위 밖**: 게임 안 HUD(아이템 칸·스킬 칸·재료 목록·알림) — 3D 화면 위 작은 표시라 지금처럼 단순하게 둔다. 채팅 칸은 읽기 쉽게 어두운 반투명 그대로.

## 110. 코드·에셋 추적 (실제)

| 항목 | 지금 | 근거 |
|---|---|---|
| 그림 세트 | `Assets/08. Resources/LobbyUI` — `Frame_Main`(9분할 130) · `Frame_List`(100) · `Btn_Wood`(152/64/180/64) · `Btn_Primary`(보라, 150/70/180/70) · `Field`(80/50) · `Btn_ArrowL/R` · `ScrollTrack`·`ScrollHandle` · `Bar` · `Row_Room` · `Divider` | 첫 로비가 쓰는 그림 |
| 기존 도구 | `Editor/UI/LobbySkinInstaller.cs` — 첫 로비에만 그림·글꼴(`NotoSansKR SDF`)·색(크림 `Cream`, 진한 갈색 `Ink`, 보라 `Purple`)·효과(`UiHoverGlow` 등)를 입힌다. 버튼 눌림 색(`Tint`)도 여기 | 메뉴 Tools/TagOfChaos/UI/Apply Lobby Skin |
| 설정 창 | `Box` 회색 `#1A1A1A`, 탭·버튼 흰 단색, 키 칸 흰 상자, 뒤 어둡게 `#00000099` | `SettingsMenu.prefab` |
| 설정 탭 색 | **코드가 색을 바꾼다** — `SettingsMenu.cs:68`(`tabSelected`/`tabNormal` 색), `KeyBindingsPage.cs:84`(`TabOn`/`TabOff` 상수) | 그림을 입히면 색만으로는 "고른 탭"이 잘 안 보인다 |
| 메뉴 창(ESC) | `EscMenu/Panel`(뒤 `#0000008C`) → `Box` 440×340 회색 + 흰 버튼 3개 | `GameSceneCore.prefab`·`GameLobbyScene` |
| 확인 창 | `ConfirmDialog` 500×250 회색 + 흰 버튼 2개(예/아니요) | 같은 곳 + `LobbyScene` |
| 대기실 창 | `GameLobbyPanel` 검은 반투명 `#0D0D0DD9`, 목록 칸 흰 반투명, 시작 버튼 회색 | `GameLobbyPanel.prefab` |
| 참가자 한 줄 | `PlayerListItem` 회색 `#262626B2`, 강퇴 버튼 빨강 | `PlayerListItem.prefab` |
| 캐릭터 버튼 | 단색 파스텔 네모, **내가 고른 캐릭터 표시가 없다**(남이 고른 것만 흐림, `PlayerSkinSelector.RefreshTaken`) | `GameLobbyScene` `SkinSelectPanel`, 버튼은 첫 버튼을 복제(`UiListBuilder.Sync`) |
| 녹음기 버튼 | 코드로 만든 보라 단색 상자(`VoiceRecorderPanel.NewButton`) | 코드 — 그림 파일을 코드에서 쓰려면 Resources 경로가 필요 |

## 111. 설계 — 객체지향 4특성 · 스위치 고려

```
WoodSkinSO (Resources/UI/WoodSkin)       — 그림·색·글꼴·배율 한 곳 (실행 중·편집기 둘 다 읽음)
SkinRole (abstract, 편집기)               — "이 오브젝트를 무엇으로 칠할까"
 ├ PanelRole / SubPanelRole              — Frame_Main / Frame_List
 ├ ButtonRole(primary)                   — Btn_Wood / Btn_Primary + 크림 굵은 글자 + 눌림 색 + 빛
 ├ FieldRole                             — Field(키 칸·드롭다운) + 진한 갈색 글자
 ├ TitleRole / LabelRole                 — 크림 글자(제목은 굵게 + 외곽선)
 ├ BackdropRole                          — 뒤 어둡게(같은 세기)
 └ ScrollbarRole / SliderRole            — ScrollTrack·ScrollHandle / 보라 채움·크림 손잡이
ScreenSkin (abstract, 편집기)            — 화면마다 "어느 오브젝트 = 어느 역할" 표
 ├ SettingsMenuSkin · EscMenuSkin · LobbyEscMenuSkin · ConfirmDialogSkin
 └ GameLobbyPanelSkin · PlayerListItemSkin · SkinSelectSkin · RoomSettingsSkin
WoodSkinInstaller (편집기 메뉴)           — 모든 ScreenSkin을 프리팹·장면에 적용(백업·여러 번 실행해도 같은 결과)
TabStyle (실행 중, 직렬화 값)             — 고른 탭/안 고른 탭의 그림+색. SettingsMenu·KeyBindingsPage·캐릭터 버튼이 같이 쓴다
```

| 특성 | 적용 |
|---|---|
| 캡슐화 | 그림·색·글꼴은 `WoodSkinSO` 한 곳. 탭 모양 바꾸기는 `TabStyle.Apply` 안에만(바깥은 "고름/안 고름"만 알림) |
| 추상화 | 설치 도구는 `ScreenSkin`·`SkinRole`만 안다. 설정 창 코드는 색 대신 `TabStyle`만 안다 |
| 상속 | `SkinRole` → 역할별 클래스(공통: 그림 넣기·9분할·배율), `ScreenSkin` → 화면별 표 |
| 다형성 | 같은 `Paint(target, skin)`가 역할마다 다르게 칠한다. 화면이 늘면 `ScreenSkin` 하나만 더한다 |

- **편집기에서 미리 칠한다(데이터)**: 실행 중 비용이 없다. 실행 중에 바뀌는 것은 탭 그림 바꾸기(누를 때 한 번)뿐.
- **기존 첫 로비(`LobbySkinInstaller`)는 건드리지 않는다**: 같은 그림·색 값을 `WoodSkinSO` 기본값으로 둬서 모양이 같다.
- **스위치(Photon ↔ Steam)**: 화면 모양만 바뀐다. 네트워크 키·메시지는 그대로다. 캐릭터 버튼의 "내가 고름" 표시는 이미 동기화되는 `SkinIndex`만 읽는다(도착 순서와 상관없이 매번 지금 값으로).
- **문구는 바꾸지 않는다**(11부 그대로). 코드 기본값은 영어.

## 112. 코드 스니펫

### 112.1 `UI/Skin/WoodSkinSO.cs` (새)
```csharp
[CreateAssetMenu(menuName = "TagOfChaos/UI/Wood Skin")]
public class WoodSkinSO : ScriptableObject
{
    public const string ResourcePath = "UI/WoodSkin";
    public Sprite panel, subPanel, button, primaryButton, field, arrowLeft, arrowRight, scrollTrack, scrollHandle, row;
    public TMP_FontAsset font;                                   // NotoSansKR SDF
    public Color cream = new Color(1f, 0.92f, 0.76f), ink = new Color(0.26f, 0.15f, 0.07f), inkFaint = new Color(0.26f, 0.15f, 0.07f, 0.55f);
    public Color purple = new Color(0.72f, 0.32f, 1f, 0.9f), backdrop = new Color(0f, 0f, 0f, 0.55f);
    public float panelPpu = 2f, buttonPpu = 2.6f, smallPpu = 3f;   // 그림은 화면 크기의 2배로 오려졌다(LobbySkinInstaller와 같은 값)

    private static WoodSkinSO current;
    public static WoodSkinSO Current => current != null ? current : current = Resources.Load<WoodSkinSO>(ResourcePath);
}
```

### 112.2 `UI/Skin/TabStyle.cs` (새, 실행 중)
```csharp
// Selected / normal look of a tab-like button (sprite + tint). Replaces the raw colour swaps in SettingsMenu / KeyBindingsPage.
[System.Serializable]
public struct TabStyle
{
    public Sprite selectedSprite, normalSprite;
    public Color selectedColor, normalColor;

    public void Apply(Graphic target, bool selected)
    {
        if (target == null) return;
        if (target is Image img)
        {
            Sprite s = selected ? selectedSprite : normalSprite;
            if (s != null && img.sprite != s) img.sprite = s;
        }
        target.color = selected ? selectedColor : normalColor;
    }

    public static TabStyle FromSkin(WoodSkinSO skin) => skin == null ? Plain : new TabStyle
    { selectedSprite = skin.primaryButton, normalSprite = skin.button, selectedColor = Color.white, normalColor = new Color(0.85f, 0.8f, 0.75f) };

    public static readonly TabStyle Plain = new TabStyle { selectedColor = new Color(1f, 0.85f, 0.45f), normalColor = new Color(0.75f, 0.75f, 0.75f) };
}

// SettingsMenu.cs:68
// tabs[i].button.targetGraphic.color = i == current ? tabSelected : tabNormal;
tabStyle.Apply(tabs[i].button.targetGraphic, i == current);   // [SerializeField] TabStyle tabStyle (값은 설치 도구가 채움)
// KeyBindingsPage.cs:84 도 같은 방식(TabOn/TabOff 상수 → TabStyle)
```

### 112.3 `Editor/UI/WoodSkin/SkinRole.cs` (새 — 상속·다형성)
```csharp
public abstract class SkinRole
{
    public abstract void Paint(Transform target, WoodSkinSO skin);

    protected static Image Sprite(Transform t, Sprite s, float ppu)
    {
        Image img = t.GetComponent<Image>();
        if (img == null || s == null) return img;
        img.sprite = s; img.color = Color.white; img.fillCenter = true;
        img.type = s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.pixelsPerUnitMultiplier = ppu;
        return img;
    }

    protected static void Text(TMP_Text t, WoodSkinSO skin, Color color, bool bold, float outline)
    {
        if (t == null) return;
        if (skin.font != null) t.font = skin.font;
        t.color = color; t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.outlineWidth = outline; t.outlineColor = new Color32(40, 18, 10, 255);
    }
}

public sealed class PanelRole : SkinRole
{
    private readonly bool sub;
    public PanelRole(bool sub = false) { this.sub = sub; }
    public override void Paint(Transform t, WoodSkinSO s) => Sprite(t, sub ? s.subPanel : s.panel, s.panelPpu);
}

public sealed class ButtonRole : SkinRole
{
    private readonly bool primary;
    public ButtonRole(bool primary = false) { this.primary = primary; }
    public override void Paint(Transform t, WoodSkinSO s)
    {
        Sprite(t, primary ? s.primaryButton : s.button, s.buttonPpu);
        Button b = t.GetComponent<Button>();
        if (b != null) Tint(b);                                     // LobbySkinInstaller.Tint와 같은 눌림·비활성 색
        foreach (TMP_Text x in t.GetComponentsInChildren<TMP_Text>(true)) Text(x, s, s.cream, true, 0.18f);
        Ensure<UiHoverGlow>(t.gameObject).Configure(s.purple, primary ? 22f : 16f, false, 0f);
    }
}
// FieldRole · TitleRole · LabelRole · BackdropRole · ScrollbarRole · SliderRole 도 같은 모양
```

### 112.4 `Editor/UI/WoodSkin/ScreenSkin.cs` (새) + 화면별 표
```csharp
public abstract class ScreenSkin
{
    public abstract string Name { get; }
    // (찾을 이름, 역할). 이름은 실제 프리팹·장면 오브젝트 이름(§110).
    protected abstract IEnumerable<(string path, SkinRole role)> Rules();

    public int Apply(Transform root, WoodSkinSO skin)
    {
        int n = 0;
        foreach (var (path, role) in Rules())
            foreach (Transform t in Find(root, path)) { role.Paint(t, skin); n++; }
        return n;
    }
}

public sealed class SettingsMenuSkin : ScreenSkin
{
    public override string Name => "SettingsMenu";
    protected override IEnumerable<(string, SkinRole)> Rules() => new (string, SkinRole)[]
    {
        ("SettingsMenu", new BackdropRole()), ("Box", new PanelRole()), ("Title", new TitleRole()),
        ("Tab_*", new ButtonRole()), ("BackButton", new ButtonRole()), ("ResetButton", new ButtonRole()),
        ("KeyButton", new FieldRole()), ("*Dropdown", new FieldRole()), ("AimModeButton", new FieldRole()),
        ("Label", new LabelRole()), ("ScrollbarVertical", new ScrollbarRole()), ("Slider", new SliderRole()),
        ("ResetConfirm/Box", new PanelRole(sub: true)), ("YesButton", new ButtonRole(primary: true)),
    };
}
// EscMenuSkin: Panel = Backdrop, Box = Panel, Title, ResumeButton = Primary, Options/Exit = Button
// ConfirmDialogSkin: 뿌리 = SubPanel, MessageText = Label(크게), YesButton = Primary, NoButton = Button (+ 뒤 어둡게 오브젝트 추가)
// GameLobbyPanelSkin: 뿌리 = Panel, PlayerListScrollView = SubPanel, StatusText = Title, StartGameButton = Primary, 스크롤 = Scrollbar
// PlayerListItemSkin: 뿌리 = Row(Row_Room), 이름 = 크림, KickButton = Button(작게)
// SkinSelectSkin: 캐릭터 버튼 = Button + TabStyle(내가 고른 것 = 보라)
// RoomSettingsSkin: 창 = Panel, 값 칸 = Field, 화살표 = Btn_ArrowL/R
```

### 112.5 캐릭터 버튼 "내가 고름" 표시 (`PlayerSkinSelector`)
```csharp
[SerializeField] private TabStyle buttonStyle;   // 설치 도구가 WoodSkin에서 채움(보라 = 내 캐릭터, 나무 = 나머지)

private void RefreshTaken()
{
    if (buttons == null) return;
    int mine = PlayerSkinApplier.CharacterIndexOf(NetPlayer.Local);
    for (int i = 0; i < buttons.Count; i++)
    {
        buttons[i].interactable = !IsTakenByOther(i);
        buttonStyle.Apply(buttons[i].targetGraphic, i == mine);   // 다른 사람이 고른 것은 interactable=false라 흐리게(눌림 색 규칙)
    }
}
// 내 SkinIndex가 바뀔 때도 RefreshTaken이 불린다(OnPlayerStateChanged — 지금 코드 그대로)
```

### 112.6 녹음기 "들어보기" 버튼 (`VoiceRecorderPanel.NewButton`)
```csharp
// buttonGo.GetComponent<Image>().color = new Color(0.15f, 0.1f, 0.2f, 0.85f);
Image bg = buttonGo.GetComponent<Image>();
WoodSkinSO skin = WoodSkinSO.Current;
if (skin != null && skin.button != null) { bg.sprite = skin.button; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = skin.buttonPpu; bg.color = Color.white; }
else bg.color = new Color(0.15f, 0.1f, 0.2f, 0.85f);   // 스킨이 없으면 예전 모양
```

## 113. 단계

| 단계 | 내용 |
|---|---|
| W0 | 백업 `Temp/r1127_backup/part13/`(프리팹 5, 장면 3, 코드 4) |
| W1 | `WoodSkinSO` + `Resources/UI/WoodSkin.asset`(그림·글꼴 연결), `TabStyle` |
| W2 | `SkinRole`·역할 클래스, `ScreenSkin`·화면별 표, `WoodSkinInstaller`(메뉴 Tools/TagOfChaos/UI/Apply Wood Skin) |
| W3 | 코드: `SettingsMenu`·`KeyBindingsPage` 탭 → `TabStyle`, `PlayerSkinSelector` 내 캐릭터 표시, `VoiceRecorderPanel` 버튼(예전 줄 주석) |
| W4 | 설치 도구 실행: A 설정 창 · B 메뉴 창 · C 확인 창 · D 대기실 |
| W5 | 컴파일·Console, EditMode, Play Mode(화면별 사진 + 겹침·넘침 자동 검사) |
| W6 | 진행 기록 |

## 114. 시험

### EditMode — `Request1127Part13Tests.cs` (새)
1. `WoodSkinSO`가 Resources에서 읽히고 그림 10개·글꼴이 모두 연결됨.
2. `TabStyle.Apply`: 고름 → 보라 그림 + 흰색, 안 고름 → 나무 그림 + 흐린 색. 그림이 없으면(Plain) 색만 바꿈(예전과 같음).
3. 설치 결과: 설정 창 `Box`·메뉴 창 `Box`·확인 창·대기실 창이 나무 틀 그림, 버튼이 나무/보라 그림, 뒤 어둡게 색이 모두 같음.
4. 설치 도구를 두 번 실행해도 결과가 같음(바뀐 수 0).
5. 글자 넘침: 칠한 화면의 버튼·제목 글자가 칸을 넘지 않음(`isTextOverflowing`).

### Play Mode (Photon 오프라인)
- 첫 로비: 설정 창(조작키·출력·입력 탭 바꾸며), 종료 확인 창.
- 대기실: 화면 전체, 캐릭터를 바꿔 보며 내 캐릭터 보라 표시, ESC 메뉴, 나가기 확인 창, 방 설정 창.
- 맵: ESC 메뉴 → 설정 창.
- 사진 + 겹침·넘침 자동 검사, Console 오류·경고 없음.

## 115. 위험과 대처

| 위험 | 대처 |
|---|---|
| 그림 테두리 때문에 안쪽 글자 자리가 좁아짐 | 버튼 배율(2.6)·글자 자동 크기(14~원래 크기). 넘침 자동 검사로 확인 |
| 탭 색을 코드가 덮어씀 | `TabStyle`로 바꿈(그림+색). 스킨이 없으면 예전 색 그대로 |
| 첫 로비 모양이 바뀜 | `LobbySkinInstaller`·LobbyPanel은 건드리지 않음(설정 창·종료 확인만 새로 칠함) |
| 프리팹 덮어쓰기(맵 장면의 GameSceneCore) | 맵 장면이 이 프리팹 값을 덮어쓰지 않는지(11·12부에서 확인됨) 다시 확인 |
| 되돌리기 | 설치 전 백업, 프리팹·장면은 사용자가 git으로 관리 |

## 116. 확인 질문

- **Q1. 캐릭터 버튼**: 나무 버튼 + 크림 글자로 바꾸고, **내가 고른 캐릭터는 보라 버튼**으로 표시(지금은 표시가 없음). 다른 사람이 고른 것은 지금처럼 흐리게. 괜찮을까요? (지금 파스텔 색을 남기고 싶으면 말씀해 주세요)
- **Q2. 뒤 어둡게**: 설정 창·메뉴 창·확인 창 모두 같은 세기(55%)로 할까요?
- **Q3. 범위**: 게임 안 HUD(아이템 칸·스킬 칸·재료 목록)와 채팅 칸은 이번에 바꾸지 않아요. 괜찮을까요?

## 117. 상태
- ~~계획 작성 완료, **사용자 승인 대기**.~~
- 승인됨(§118) → 완료(§119).

## 118. 사용자 답변 반영 (2026-11-29) — 승인

- **Q1 보여줘**: 캐릭터 버튼은 나무 버튼 + 크림 글자, **내가 고른 캐릭터는 보라 버튼**. 다른 사람이 고른 것은 지금처럼 흐리게.
- **Q2 응**: 설정 창·메뉴 창·확인 창 모두 뒤 어둡게 55%.
- **Q3 응**: 게임 안 HUD(아이템 칸·스킬 칸·재료 목록)와 채팅 칸은 그대로.

## 119. 진행 기록 (2026-11-29)

| 단계 | 상태 | 내용 |
|---|---|---|
| W0 | ✅ | 백업 `Temp/r1127_backup/part13/` |
| W1 | ✅ | `WoodSkinSO`(새) + `Resources/UI/WoodSkin.asset`(그림 11·NotoSansKR 글꼴), `TabStyle`(새) |
| W2 | ✅ | `SkinRole` + 역할 13개(뒤 어둡게·틀·버튼·값 칸·제목·글자·스크롤·슬라이더·줄·띠·화살표·음량 막대), `ScreenSkin` + 화면별 표 7개, `WoodSkinInstaller`(메뉴 Tools/TagOfChaos/UI/Apply Wood Skin) |
| W3 | ✅ | `SettingsMenu`·`KeyBindingsPage` 탭 → `TabStyle` · `PlayerSkinSelector` 내 캐릭터 보라 + 긴 이름 `WordKeep` · `VoiceRecorderPanel` "들어보기" 나무 버튼(예전 줄 주석) |
| W4 | ✅ | 설치 실행: 설정 창 60 · 확인 창 5 · 대기실 창 5 · 참가자 줄 2 · GameSceneCore 75 · LobbyScene 66 · GameLobbyScene 100곳. 두 번 실행해도 파일이 그대로(같은 해시) |
| W5 | ✅ | 아래 |
| W6 | ✅ | 이 기록 |

### Play Mode에서 찾아 고친 것
- **창 제목이 나무 틀 위 장식에 닿음**: `TitleRole`이 위 테두리 두께의 55%(최소 30)만큼 내리고, 글자 크기를 34 이하 자동으로 맞춘다(큰 설정 창 −36, 작은 메뉴 창 −30).
- **버튼 글자가 양 끝 장식(보석)에 겹침**: `ButtonRole`이 버튼을 꽉 채운 글자칸에 끝 장식의 60%만큼 안쪽 여백을 준다.
- **캐릭터 이름이 장식에 닿거나 너무 작음**("마카롱 할아버지" 165px > 버튼 144): `WordKeep`(새, 실행 중)이 단어를 `<nobr>`로 감싸 **띄어쓰기에서만 두 줄**로 바뀐다(12부에서 한 줄로 했던 이유인 "글자 사이 끊김"이 없어짐). 캐릭터 버튼만 두 줄 허용.
- **대기실 참가자 목록이 안쪽 칸 테두리에 붙음**: 스크롤의 "자동 숨김 + 보기 칸 늘리기"가 실행 중 보기 칸 크기를 덮어쓰고 있었다 → 자동 숨김으로 바꾸고 보기 칸을 칸 전체 기준으로 24 안쪽에, 세로 막대는 오른쪽 테두리 안에, 가로 막대는 끔.
- **참가자 이름이 오른쪽 장식에 겹침**: 이름을 왼쪽 정렬(첫 로비 방 목록과 같음) + 왼쪽 장식만큼 여백 + 말줄임.
- **설정 > 출력/입력 장치**: 새로 고침 버튼 2개가 흰 상자 → 나무 버튼(출력 쪽 100 → 160, 왼쪽 끝 고정), 드롭다운 첫 글자가 왼쪽 장식에 묻힘 → 여백 17, 흰 글자 4개 → 크림, 마이크 음량 막대 회색·초록 → 크림 바탕·보라 채움.

### 검증
- 컴파일 오류 0, Console 오류·경고 0(Play Mode 동안).
- EditMode `Request1127Part13Tests` 5/5 · 관련(10·11·12부·109·110·9부·1029·Rule) 모두 통과 · **전체 842개 중 실패 3개는 예전부터 있던 것**(MinPlayers 4 대 2, 1107 30%, 1122 음악 길이).
- Play Mode(Photon 오프라인 1920×1080): 첫 로비 설정 창(탭 3개 그림 바뀜)·메뉴·종료 확인, 대기실 화면·내 캐릭터 보라·ESC 메뉴·설정 창·나가기 확인, 맵 ESC 메뉴·설정 창·나가기 확인 — 사진 확인, 글자 넘침 자동 검사 0. 뒤 어둡게 밝기 0.179 → 0.116(실제로 어두워짐).
- 겹침 검사에 남은 것은 창이 로비 위에 뜬 경우(의도된 겹침)뿐.

### 남은 것
- 방 설정 창(`RoomSettingsPanel`)은 대기실에서 방장 메뉴로만 열려 이번 Play Mode에서는 열지 못함 — 프리팹 값(틀·버튼·화살표·입력칸)은 설치 결과와 테스트로 확인.
- 드롭다운을 펼쳤을 때 목록(흰 바탕)은 그대로(이번 범위 밖, 원하면 다음에).

# 14부 — 출시 준비 · 포효 연출 · 남은 정리 · UI 마무리 · 색칠 흔적 제거 (2026-11-29)

grill-me 인터뷰(Q1~Q21)로 정한 내용. **사용자 승인 전에는 작업하지 않는다.**

## 120. 결정 사항 (인터뷰 답)

| 번호 | 결정 |
|---|---|
| Q1 | 실제 Steam 앱 ID는 아직 없음 → 프로젝트 폴더의 `steam_appid.txt`(480)는 유지, 출시 빌드에는 넣지 않음 |
| Q2·Q14 | Noto 글꼴(실제 파일 = Noto Sans CJK KR, Copyright © 2014, 2015 Adobe, SIL OFL 1.1, 예약 이름 없음)은 상업 게임에 써도 됨. 의무 = 게임과 함께 저작권 줄 + 라이선스 원문(텍스트 파일). → `Assets/Fonts/OFL.txt` + 빌드 후 실행 파일 옆 `ThirdPartyNotices.txt` 자동 복사 + 설정 창 아래 "글꼴: Noto Sans KR (SIL OFL 1.1)" |
| Q3·Q13 | 최소 2명은 **시험용**(출시 직전 4명으로 되돌림) — `EscapeTests` 최소 4명 시험은 알림으로 남김. 괴물 등장 100%는 **실제 값** → `Request1107` 시험을 100%로 |
| Q4 | 예전 빌드(`F:\3DTagOfChaosGame\MonoBleedingEdge\` 안 복사본)는 **사용자가 직접 삭제** |
| Q5 | 포효 동작을 Blender로 다시 만듦(지난번 파일은 Unity `Temp`에 있어 사라짐) — 소리에 맞춰 **5.4초**, 원본 `.blend`는 `F:\3DTagOfChaos\괴물FBX\`, Unity용 FBX는 `Assets/Animation/Monster/NewAnimation/`, **미리보기 영상 먼저** |
| Q6 | 괴물이 마법진에서 다 걸어 나온 뒤 **새 포효 장면 5.4초**(카메라는 괴물). 시작 연출과 추격 시작이 5.4초 늦어짐(마녀 시간은 그대로) |
| Q7 | 포효 소리는 모두에게 같은 크기(2D) |
| Q8 | NetJump(술래 100~375 m 순간 이동 기록): 원인 조사 → **보고 → 승인 → 수정** |
| Q9 | `HeldItemPresenter`의 손 뼈대 다시 찾기 → `CharacterBones`로 |
| Q10 | 드롭다운 펼친 목록: 안쪽 나무 칸 바탕 + 크림 글자 + 보라 줄(마우스 올림·고름) |
| Q11 | 게임 안 HUD: 아이템 칸·스킬 칸·재료 목록·채팅 칸만 나무 틀 + 크림 글자, **반투명 유지**. 타이머·알림 줄은 그대로 |
| Q12 | 방장으로 대기실 방 설정 창을 실제로 열어 사진 + 넘침·겹침 검사 |
| Q15 | 빌드 후 처리: 개발 빌드에는 `steam_appid.txt`(480) 자동 복사, 출시 빌드에는 넣지 않고(남아 있으면 지움) 앱 ID가 480이면 경고 |
| Q16·Q19 | 쓰이지 않는 색칠 코드는 **주석으로도 남기지 않고 완전 삭제**(이번만 "주석으로 남기기" 규칙의 예외. 되돌릴 때는 git 기록) |
| Q17 | 쓰이는데 이름만 Paint인 것: 준비 시간 음악 5곡 `*Paint` → `*Prepare`, 버튼 소리 `PaintReset` → `UiReset`(번호·GUID 유지) |
| Q18·Q20 | 주석에서 색칠 이야기 제거(역사만 말하는 줄은 삭제, 섞인 줄은 색칠 부분만 빼고 다시 씀). 다시 쓰면 안 되는 번호 안내는 "사용 중지된 번호 — 다시 쓰지 않음"으로 남김. `Plan.md`·`research.md` 등 기록 문서는 건드리지 않음 |
| Q21 | `SFX/Paint/` → `SFX/UI/`(있으면 합침), `PaintReset.wav` → `UiReset.wav`(Unity 안에서 옮김) |
| 범위 밖 | 새 게임 모드 기획(4번, 아직 안 함) |

## 121. 범위와 묶음

| 묶음 | 내용 |
|---|---|
| **A 출시 준비** | A1 `Request1107` 시험 100% · A2 OFL.txt + ThirdPartyNotices 빌드 복사 + 설정 창 글꼴 표기 · A3 빌드 후 처리(steam_appid.txt 개발 빌드만, 출시 빌드 경고) |
| **B 포효 연출** | B1 Blender 포효 5.4초 + 미리보기(사용자 확인) · B2 FBX 가져오기 · B3 포효 장면(시각표·카메라·동작·소리) |
| **C 남은 정리** | C1 NetJump 조사·보고(수정은 승인 뒤) · C2 손 뼈대 → `CharacterBones` |
| **D UI 마무리** | D1 드롭다운 목록 · D2 HUD 4곳 · D3 방 설정 창 실제 확인 |
| **E 색칠 흔적 제거** | E1 죽은 코드 삭제 · E2 Paint 이름 바꾸기 · E3 소리 폴더 · E4 주석 정리 |

## 122. 코드·에셋 추적 (조사한 사실)

- 설정 값: `GameSettings.asset` minPlayers 2·maxPlayers 5, `GiantSettings.asset` spawnChance 1.
- 거대 괴물 시각표: `GiantRules` CircleSeconds 3 · RevealSeconds 2 · `IntroSeconds = Circle + Reveal`. `WitchTimeline.IntroSecondsFor(giant)`가 이 값을 더해 **걷기 시작·마녀 시간 끝이 자동으로 밀린다**. 장면은 `WitchTimeline.ShotAt` → `WitchShot.GiantCircle/GiantReveal`, 카메라는 `WitchRevealCamera`(GiantCirclePose·GiantRevealPose).
- 괴물 동작: `GiantPresenter`가 Playables 섞개(idle·walk·stomp 3칸)로 공통 시계(`Net.Clock`) 기준 재생 — 네트워크로 동작을 보내지 않는다.
- 소리: `SoundId` 거대 괴물 220(GiantStep)·221(GiantAttack) → **222 GiantRoar** 비어 있음. 포효 소리 원본 `F:\3DTagOfChaos\효과음\괴물 등장 씬 포효 소리.mp3`(5.42초, 192 kbps, 48 kHz).
- 글꼴: `Assets/Fonts/NotoSansKR-Regular.otf`(이름 표: Noto Sans CJK KR Regular, OFL 1.1) + `NotoSansKR SDF.asset`(Dynamic → otf가 빌드에 들어감).
- Steam: `SteamBackend.AppId = 480`, 빌드 때 `steam_appid.txt`를 다루는 코드는 없음(지금 빌드 폴더 것은 손으로 넣음).
- 색칠 흔적: `ToolSO.paintsTarget/PaintsTarget/EditorSetup(paints)` + `EscapeAssetsBuilder` + `Request1029Tests` 한 줄, `NetTamperMenu` "5 Paint other cookie"(이름만), `SoundId.PaintReset`(304, `UiSoundInstaller` ResetButton), `MusicId.*Paint` 5곡 + `MusicRules.MapPaint` + 시험 3곳, `AudioCatalogBuilder` "색칠(본인)" 분류, 색칠 주석 약 25개 파일. `Mesh_0` 콜라이더는 괴물 조준·시야·바닥 검사에 쓰여 **남김**(설명만 고침). `M_MO_RedPaint`는 맵 재질이라 무관.

## 123. 설계 — 객체지향 4특성 · Photon↔Steam

- **포효 = 시각표 한 칸 추가(캡슐화)**: `GiantRules.RoarSeconds = 5.4f`, `IntroSeconds = Circle + Reveal + Roar`, `RoarStart/RoarEnd`. 장면·카메라·동작·소리는 모두 이 시각을 공통 시계로 계산 → **새 네트워크 메시지·키 없음**(Photon·Steam 어느 쪽이든 그대로).
- `WitchShot.GiantRoar`(새 장면) — `ShotAt`이 GiantReveal 다음에 반환. `WitchRevealCamera`는 다 나온 자리 정면(GiantRevealPose k=1)에서 살짝 올려다보며 천천히 다가감.
- `GiantPresenter`: 섞개 4칸(roar 추가), 포효 동안 roar 가중치 1, 시간 = now − RoarStart. `GiantSettingsSO.roarClip`(없으면 포효 칸 생략 — 예전 동작).
- 소리: `GiantRoarCue`(작은 클래스, 단일 책임) — 판마다 RoarStart를 지날 때 한 번 `GameAudio.Play2D(SoundId.GiantRoar)`. 늦게 들어온 사람은 지난 시각이면 재생 안 함.
- **빌드 후 처리(다형성)**: `IBuildFileRule`(Apply(report)) — `SteamAppIdRule`·`ThirdPartyNoticesRule` 두 구현, `BuildFilePostprocessor : IPostprocessBuildWithReport`가 목록을 돈다. 규칙 판단(개발/출시, 480 경고)은 순수 함수 `SteamAppIdRules.Decide(isDevelopment, appId)`로 시험.
- **HUD 스킨**: 13부 `ScreenSkin`을 상속한 `HudSkin`(아이템 칸·스킬 칸·재료 목록·채팅 표) + `TranslucentPanelRole`(나무 틀 그림 + 알파 유지). 실행 중 만들어지는 HUD(`EscapeHud`가 코드로 만듦)는 `WoodSkinSO.Current`에서 그림을 읽는 작은 도우미(`HudWood`)로 같은 모양.
- 드롭다운 목록: `DropdownListRole`(Template 바탕·Item 줄·글자·선택 색).
- 손 뼈대: `CharacterBones`가 모델 교체 이벤트를 내고 손 뼈대를 캐시 → `HeldItemPresenter`는 구독만(중복 탐색 제거, 캡슐화).
- 색칠 제거는 동작 변화 없음(늘 꺼진 값·이름만 남은 메뉴). 이름 바꾸기는 enum **번호 그대로**, 에셋은 `AssetDatabase.MoveAsset`(GUID 유지).

## 124. 단계

| 단계 | 상태 | 내용 |
|---|---|---|
| X0 | ✅ | 백업 `Temp/r1127_backup/part14/` 대신 **`F:\3DTagOfChaos\Backup\part14\`**(Temp는 에디터를 다시 켜면 지워짐) |
| X1 | ✅ | E1~E4 색칠 흔적 제거 + 이름 바꾸기(컴파일·시험) |
| X2 | ✅ | A1~A3 출시 준비 |
| X3 | ✅ | C2 손 뼈대 정리 |
| X4 | ✅ | B1 포효 동작 → 미리보기 영상 → **사용자 확인 대기**(그동안 X5~X7 진행) |
| X5 | ✅ | D1 드롭다운 · D2 HUD |
| X6 | ✅ | C1 NetJump 조사 → **보고 → 승인 대기** |
| X7 | ✅ | B2·B3 포효 연출(사용자가 동작을 확인한 뒤) |
| X8 | ✅ | 검증(아래) + D3 방 설정 창 |
| X9 | ✅ | 진행 기록 |

## 125. 시험

### EditMode — `Request1127Part14Tests.cs` (새)
1. 시각표: `GiantRules.IntroSeconds = 10.4`, `ShotAt` 순서 GiantCircle → GiantReveal → **GiantRoar(5.4초)** → Return, 걷기 시작이 5.4초 늦음, 괴물 없는 판은 그대로.
2. `GiantSettings.roarClip` 연결, 길이 5.4±0.1초. `SoundId.GiantRoar = 222` 소리 연결, 2D.
3. `SteamAppIdRules.Decide`: 개발 → 복사, 출시 → 넣지 않음, 출시 + 480 → 경고.
4. `Assets/Fonts/OFL.txt`에 저작권 줄과 "SIL OPEN FONT LICENSE Version 1.1" 포함, 설정 창 글꼴 표기 글자.
5. 색칠 흔적: 스크립트(`Assets/02. Scripts`, `Assets/Editor`)에 `Paint`(대소문자 무시, 13부 스킨의 `Paint` 메서드·`M_MO_RedPaint` 제외)·"색칠"·"칠하" 0건, `ToolSO`에 paintsTarget 없음, `SFX/Paint` 폴더 없음, `UiReset.wav` 존재(같은 GUID).
6. 드롭다운 목록·HUD 4곳 스킨 결과, HUD 바탕 알파 < 1.
7. `CharacterBones` 손 뼈대: 모델 교체 뒤 새 손을 돌려줌.
- 고친 시험: `Request1107`(100%), `Request1029`(paint 줄 삭제), 음악 이름 시험 3곳.

### Play Mode (Photon 오프라인)
- 맵: 마녀 등장 → 마법진 → 걸어 나옴 → **포효(동작·소리·카메라)** → 각자 시점 → 추격(늦춰진 시각) — 사진·소리 재생 기록.
- 맵 HUD 4곳 사진 + 넘침·겹침 검사, 드롭다운 펼침 사진, 대기실 방장으로 방 설정 창 사진.
- Console 오류·경고 0, 전체 EditMode에서 예전부터 있던 실패 외 0(EscapeTests 최소 4명은 알림으로 남음).

## 126. 위험과 대처

| 위험 | 대처 |
|---|---|
| 포효로 연출이 길어져 마녀 시간 계산이 어긋남 | 모든 시각이 `IntroSecondsFor(giant)` 하나에서 나옴 — 시험 1로 확인 |
| 이름 바꾸기로 연결이 끊김 | enum 번호 유지, `MoveAsset`으로 GUID 유지, 컴파일 + 음악·소리 시험 |
| 색칠 완전 삭제 후 되돌리기 어려움 | 백업 폴더 + 사용자의 git |
| 빌드 후 처리가 빌드를 깨뜨림 | 파일 복사만, 실패해도 경고만(빌드는 성공) |
| HUD 스킨이 게임 화면을 가림 | 반투명 유지, 크기·위치 그대로, 사진으로 확인 |
| Blender 작업물 유실(지난번) | `F:\3DTagOfChaos\괴물FBX\`에 저장, 만들기 스크립트도 같은 곳에 |

## 127. 상태
- ~~인터뷰 완료, 계획 작성 완료, **사용자 승인 대기**.~~
- 승인(“전부 구현해라”) → **✅ 구현·검증 완료**(§128).
## 128. 진행 기록 (2026-11-29)

| 묶음 | 상태 | 내용 |
|---|---|---|
| E1 | ✅ | 쓰이지 않는 색칠 코드 완전 삭제(주석도 남기지 않음, Q19): `ToolSO.paintsTarget/PaintsTarget/EditorSetup(paints)` + `EscapeAssetsBuilder`·`P90AssetSetup` 호출 9곳 + `Request1029` 시험 한 줄, `NetTamperMenu` "5 Paint other cookie". 도구 에셋 15개 다시 저장(남은 `paintsTarget` 0) |
| E2 | ✅ | 이름 바꾸기(번호·GUID 유지): 음악 `*Paint` → `*Prepare` 5곡(enum·파일·`MusicRules.MapPrepare`·시험 3곳), 소리 `PaintReset` → `UiReset`(304) |
| E3 | ✅ | `SFX/Paint/PaintReset.wav` → `SFX/UI/UiReset.wav`(이미 있던 UI 폴더로 합침), `Assets/02. Scripts/ColorTag/` → `CookieLifeStatePresenter.cs`를 `Unit/`으로 옮기고 빈 폴더 삭제 |
| E4 | ✅ | 주석 약 30개 파일에서 색칠 이야기 제거·사실대로 고침(예: Mesh_0 = 괴물 조준·시야·바닥 검사용). 다시 쓰면 안 되는 번호 안내(네트워크 이벤트 1·3·4, 소리 300~305)는 이름 없이 "사용 중지된 번호"로 남김. 옛 색상 미니게임 언급도 정리 |
| A1 | ✅ | `Request1107` 시험: 괴물 등장 100%(실제 값). 최소 2명은 시험 값 → `EscapeTests` 최소 4명 시험은 알림으로 그대로 |
| A2 | ✅ | `Assets/Fonts/OFL.txt`(Noto Sans CJK KR 저작권 줄 + OFL 1.1 원문, noto-cjk 저장소), 설정 창 왼쪽 아래 "글꼴: Noto Sans KR (SIL OFL 1.1)" |
| A3 | ✅ | 빌드 후 처리 `BuildFilePostprocessor`(새) + 규칙 `IBuildFileRule`: `SteamAppIdRule`(개발 빌드만 `steam_appid.txt` 복사, 출시 빌드는 빼고 480이면 경고 — 순수 판단 `SteamAppIdRules`), `ThirdPartyNoticesRule`(실행 파일 옆 `ThirdPartyNotices.txt` = Noto + TMP 기본 글꼴 LiberationSans 라이선스) |
| C2 | ✅ | `CharacterBones`가 양손·팔뚝·위팔·머리를 찾고 `Changed`를 알림, `HeldItemPresenter`는 구독만(예전 `RefreshBones` 주석) |
| B1 | ✅ | Blender 포효 다시 만듦: 5.4초(163프레임) — 소리(0.1~3.0초 크게, 4.2초까지 잦아듦)에 맞춰 시간을 다시 배치. 원본 `F:\3DTagOfChaos\괴물FBX\MixedMonster_Roar.blend` + `make_roar_v2.py`, 미리보기 확인(사용자: "괜찮은거같아") |
| B2 | ✅ | `Assets/Animation/Monster/NewAnimation/MixedMonster_Roar.fbx`(Generic, 클립 `Monster_Roar` 5.4초). 다시 내보낸 Idle을 원본과 비교해 뼈 경로·자세 일치 확인(최대 0.48°) — 뼈대만 내보내면 경로가 달라져 메시도 함께 내보냄 |
| B3 | ✅ | `GiantRules.RoarSeconds = 5.4`, `IntroSeconds = 마법진 3 + 걸어 나옴 2 + 포효 5.4`(→ 걷기 시작·마녀 시간 끝이 자동으로 밀림), `WitchShot.GiantRoar`(새 장면 — 다 나온 자리에서 괴물 쪽으로 살짝 다가갔다 돌아옴), `GiantPresenter` 섞개 4칸(포효), `GiantRoarCue`(새 — 등장마다 한 번, 늦게 들어온 사람은 틀지 않음) + 화면 흔들림, `GiantSettings.roarClip`, 소리 `SoundId.GiantRoar = 227`(2D) + `SFX/Escape/GiantRoar.wav` |
| C1 | ✅ | NetJump 조사 결과 아래(§128.1) — 도구만 고침 |
| D1 | ✅ | 드롭다운 펼친 목록 `DropdownListRole`: 안쪽 나무 칸 + 크림 글자 + 보라 줄(마우스 올림·고름) |
| D2 | ✅ | HUD `HudWood`(새, 실행 중): 아이템 칸(고른 칸 보라 빛)·재료 목록·스킬 칸(덮개·이름을 테두리 안으로) 반투명 나무 칸 + 크림 글자, 채팅 칸 `HudChatSkin`(나무 칸 + 글 목록 안쪽 여백, 양피지 입력칸, 안내 "채팅 입력…") |
| D3 | ✅ | 대기실 방 설정 창: 지역 값 흰 상자 → 양피지 칸, 줄(인원·스파이 수·지역)을 테두리 안으로 44 |

### 계획과 다른 점
- **소리 번호**: 계획의 222는 이미 `CoughCookie`(기본 쿠키 기침)가 쓰고 있어 **227**로. 잠깐 겹쳤을 때 소리 목록이 기침 소리를 덮어써 백업으로 되돌린 뒤 다시 만듦(시험으로 기침 클립 확인).
- **`ColorTag` 폴더 정리**: 계획에 없던 항목 — "색칠 관련 모두 제거"에 맞춰 폴더 이름까지 정리(스크립트 GUID 유지).
- **채팅 칸 안쪽 여백**: 처음에 보기 칸을 직접 옮겼더니 채팅 글 칸 너비가 0이 됨 → 되돌리고 글 목록(Content)의 여백으로 띄움(첫 시도는 주석으로 남김).
- **Blender 파일 유실**: 지난번 포효는 Unity `Temp`에 있어 에디터를 다시 켤 때 지워짐 → 이번에는 `괴물FBX` 폴더에 저장. 백업도 `F:\3DTagOfChaos\Backup\part14\`.

### 128.1 NetJump 조사 결과(C1)
- 로그 5개(`플레이어들 로그 기록`, 11-27), NetJump 1,059줄.
- **술래 100~375 m(311줄)**: 술래 "순간이동 지도"(건물 벽장으로 이동). 방장 로그는 같은 순간마다 `Monster N warps to building` 기록이 있고, 다른 사람 로그에도 같은 거리(예: 126.0 · 121.6 · 63.3 m)가 그대로 찍힘 → 정상 이동을 도구가 셈.
- **쿠키 40~230 m**: 대부분 장면을 불러온 직후 다른 사람이 늦게 들어와 제자리로 옮겨짐(모두 들어오기까지 최대 약 5초), 나머지는 탈출·파괴 때 옮겨짐.
- **작은 것**: AI 경로 바뀜(중앙값 2.9 m), 들려 가는 쿠키(약 2 m) — 기준(1.5 m)을 살짝 넘는 정도.
- 실제 위치 어긋남은 찾지 못함 → **도구만 고침**: 술래 순간이동 중에는 세지 않음(`MonsterWarpRules.Warping`), 장면을 불러온 뒤 8초는 세지 않음(`LoadGrace`).

### 검증
- 컴파일 오류 0, Play Mode 동안 Console 오류·경고 0.
- EditMode `Request1127Part14Tests` 9/9, 관련(13부·9부·Audio·1107·1029·SfxReplace1123·AuditFix 등) 통과.
- **전체 851개 중 실패 2개는 예전부터 있던 것**: `EscapeTests` 최소 4명(시험 값 2명을 쓰는 동안 남겨 둔 알림), `Request1122` 음악 길이. 예전 실패였던 `Request1107` 30%는 100%로 바뀌어 통과.
- Play Mode(Photon 오프라인):
  - 맵: 마녀 타이머 → 마법진 → 걸어 나옴 → **포효**(장면 `GiantRoar`, 동작 가중치 1, 카메라 21 m → 18 m → 21 m) → 6초에 복귀, 소리 한 번. 사진 6장.
  - 맵 HUD: 쿠키(아이템 4칸·재료 목록·회피 칸), 술래(스킬 5칸), 채팅 칸 열기 — 사진 + 넘침·겹침 0.
  - 첫 로비 설정 창: 드롭다운 펼침, 글꼴 표기. 대기실: 방 설정 창.
- 설치 도구는 세 번 실행해도 파일이 같음(같은 해시).

### 남은 것
- 출시 직전: 최소 인원 4명으로 되돌리기, 실제 Steam 앱 ID를 받으면 `steam_appid.txt`·`SteamBackend.AppId` 바꾸기.
- 예전 빌드(`MonoBleedingEdge` 안 복사본)는 사용자가 삭제.
- 참고: Steamworks.NET(MIT)·Photon 라이선스 표기는 이번 범위 밖 — 원하면 `ThirdPartyNoticesRule.Sources`에 한 줄씩 추가.

# 15부 — 역할 카드를 왼쪽 위에 작은 카드로 남기기 (2026-11-29)

## 129. 요청과 현재 동작

- 요청: 스파이로 정해졌을 때처럼 도망자도 왼쪽 위로 날아가게 하고, **둘 다 작은 카드로 왼쪽 위에 남게** 한다.
- 지금(코드 추적):
  - `RoleCardPresenter.Apply` — Exit 동안 `face.FlyToBadge`면 왼쪽 위 배지 자리(`EscapeHud.SpyBadgePos` = 왼쪽 위에서 (210, −60))로 작아지며(배율 1 → 0.12) 흐려지고(1 → 0.6), Done이면 GameObject를 끈다.
  - `SpyCardFace.FlyToBadge = true`, `RunnerCardFace`는 false(그 자리에서 0.8배로 작아지며 사라짐).
  - 스파이는 카드가 끝나면 `EscapeHud`의 빨간 "스파이" 글자 상자(140×44)가 켜진다.
  - 카드 그림 아래에 영어로 "Spy"/"Runner"가 그려져 있다.
  - 카드 캔버스(정렬 450)는 HUD 아래 자식이라 HUD의 장면 숨김(`HudCutsceneHider`의 CanvasGroup)을 그대로 따른다.

## 130. 설계 — 객체지향 4특성 · Photon↔Steam

- **캡슐화**: 시간표에 마지막 단계 `Docked`(왼쪽 위에 머묾)를 넣는다. `RoleCardTimeline.Sample`은 Exit가 끝나면 Done 대신 Docked를 돌려준다(`Done`은 카드가 없는 경우에만).
- **다형성**: `RoleCardFace.FlyToBadge`를 두 얼굴 모두 true로 하고(기본값을 true로), 남는 카드 아래 이름표 `DockLabel`(스파이 "스파이", 도망자 "도망자")를 얼굴마다 정한다(글자는 `EscapeTextsSO`에서 — 데이터).
- **표시**(`RoleCardPresenter`): 도킹 자리 = 지금 배지 자리 그대로, 배율 `DockScale`(카드 높이 600 → 약 120px), 흐려짐 없음(1.0). 도킹하면 매 프레임 계산을 멈춘다(`enabled = false` — Update 비용 0, GameObject는 켠 채).
- 스파이 빨간 글자 상자: 카드가 도킹하면 켜지 않는다(카드가 대신). 카드 그림이 없을 때만 예전처럼 상자 + 알림.
- 숨김: 마녀 장면 동안은 HUD와 함께 흐려진다(이미 부모 CanvasGroup을 따름). 결과 화면이 나오면 끈다(`GamePhase.Result`).
- 내 화면에만 그리는 표시라 네트워크로 보내는 것이 없다 — 공유 상태(RoomState)만 읽는다(Photon·Steam·Local 같음).

## 131. 단계

| 단계 | 상태 | 내용 |
|---|---|---|
| Y0 | ✅ | 백업 `F:\3DTagOfChaos\Backup\part15\` |
| Y1 | ✅ | `RoleCardTimeline` Docked 단계 · `RoleCardFace`(FlyToBadge 둘 다, DockLabel) · `EscapeTextsSO` 이름표 글자 |
| Y2 | ✅ | `RoleCardPresenter` 도킹(크기·흐려짐 없음·이름표·Update 멈춤·결과 화면에서 끔) · `EscapeHud` 스파이 상자 조건 |
| Y3 | ✅ | 시험 수정(10부 시험의 Done·0.6 기대값) + `Request1127Part15Tests` |
| Y4 | ✅ | 컴파일·Console·EditMode, Play Mode(스파이·도망자 각각: 날아감 → 왼쪽 위 작은 카드, 마녀 장면에 숨음, 사진 + 겹침 검사) |
| Y5 | ✅ | 진행 기록 |

## 132. 시험
- 시간표: Exit 뒤 `Docked`(배율·위치 고정, 알파 1), 카드가 없으면 Done.
- 두 얼굴 모두 FlyToBadge, 이름표 글자.
- 표시: 도킹 뒤 카드 크기 ≈ 120px, 왼쪽 위 자리, 스파이 빨간 상자 꺼짐, 결과 단계에서 카드 꺼짐.
- Play Mode: 오프라인 Photon으로 스파이·도망자 각각.

## 133. 위험과 대처
| 위험 | 대처 |
|---|---|
| 왼쪽 위 다른 HUD와 겹침 | 지금 배지 자리 그대로(그동안 겹침 없음), 겹침 자동 검사 |
| 10부 시험(Done 기대) 깨짐 | 새 동작에 맞게 고치고 예전 줄은 주석 |
| 카드가 계속 그려져 비용 | 도킹 뒤 Update 끔, 정적 이미지 2장 |

## 134. 확인 질문
- **Q1 크기**: 왼쪽 위 카드 높이 **120px**(지금 날아가 사라지는 끝 크기 72px보다 조금 크게, 그림의 Spy/Runner 글자가 겨우 보이는 정도)로 할까요?
- **Q2 이름표**: 카드 그림 글자가 영어라, 카드 아래에 작게 한국어 **"스파이" / "도망자"** 이름표를 붙일까요? (빨간 "스파이" 글자 상자는 없애고 카드가 대신)
- **Q3 보이는 동안**: 판 내내 보이고, 마녀 장면 동안은 HUD와 함께 숨고, 결과 화면에서 사라지게 할까요? (도망자가 탈출하거나 잡혀도 그대로 둠)

## 135. 상태
- ~~계획 작성 완료, **사용자 승인 대기**.~~
- 승인 → **✅ 구현·검증 완료**(§136).

## 136. 사용자 답변 · 진행 기록 (2026-11-29)

- 답: **Q1** 글자가 읽힐 정도로만 → 높이 **160px**(120px은 그림 속 글자 약 12px라 읽기 어려움 — 플레이 화면 확대로 "Spy"·"Runner" 읽힘 확인) · **Q2** 이름표 없음 · **Q3** 판 내내, 마녀 장면에 숨음, 결과 화면에서 사라짐.

| 단계 | 상태 | 내용 |
|---|---|---|
| Y0 | ✅ | 백업 `F:\3DTagOfChaos\Backup\part15\` |
| Y1 | ✅ | `RoleCardStage.Docked`(Exit 뒤 머묾, Done = 카드 없이 끝남), `RoleCardFace.FlyToBadge` 기본값 true(스파이·도망자 모두) |
| Y2 | ✅ | `RoleCardPresenter`: 왼쪽 위 여백 (24, 24)에 카드 왼쪽 위 모서리, 높이 `DockHeight` 160, 흐려짐 없음, `Docked` 상태, 결과 단계에서 끔. `EscapeHud`: 카드가 남아 있으면 빨간 "스파이" 상자를 켜지 않음(그림이 없을 때만 예전 상자·알림) |
| Y3 | ✅ | 10부 시험 4줄 새 동작으로(예전 줄 주석), `Request1127Part15Tests` 4개(시간표·두 얼굴·스파이/도망자 크기와 자리) |
| Y4 | ✅ | 컴파일 오류 0, Console 오류·경고 0, EditMode 10·15부 26/26. Play Mode(Photon 오프라인): 스파이·도망자 각각 — 날아감 → 왼쪽 위 작은 카드(겹침 0), 마녀 장면에 HUD와 함께 숨음(알파 0), 결과 화면에서 꺼짐 |
| Y5 | ✅ | 이 기록 |

- 계획과 다른 점: 자리는 예전 배지 가운데(210, −60) 대신 **왼쪽 위 모서리 여백 24** — 160px 카드는 예전 자리에 두면 위가 화면 밖으로 나간다.

# 16부 — 대기실 준비 버튼 · 로비 밝기 (2026-11-29)

## 137. 요청
- A. 방장이 아닌 사람: "준비" 버튼 → 누르면 "준비 완료", 다시 누르면 "준비". 방장: "게임 시작" 버튼은 평소 눌리지 않고(Interactable 꺼짐), 모든 사람이 준비 완료이면 눌려 시작한다.
- B. 로비 밝기를 지금보다 약 30% 높인다.

## 138. 코드·에셋 추적 (조사한 사실)
- `GameLobbyController.RefreshStartButton`: 시작 버튼은 호스트에게만 보이고(`SetActive(isHost)`), `interactable = CanStartGame()`. 방장 아닌 사람에게는 버튼이 없다.
- 시작 조건 `GameStartAuthority.IsReady()` = `StartReadiness.IsReady(정원 참, 술래 정해짐, 모두 대기실 도착)`. 진행 방장이 받는 `TryStart`도 같은 `IsReady`로 다시 확인한다.
- 사람별 값은 `Net.State.SetPlayer(Net.Session.Local, …)`로 본인이 쓰고(예: `HasVoice`), `NetKeys.Scopes` 표에 대상·수명을 적으면 판이 끝날 때 `RoundStateResetter`가 Round 키를 자동으로 지운다.
- 상태 문구는 인스펙터 값(코드에 한글 없음) — 예: "술래: {0} - 게임을 시작할 수 있어요".
- 밝기:
  - **첫 로비(LobbyScene)**: 2D 배경 그림(`BackGround` Image) + 분위기 효과. 3D 조명 영향 없음 — 그림 색이 이미 흰색(1.0)이라 그대로는 더 밝게 할 수 없고, 밝기 배율이 있는 UI 재질(셰이더)이 필요하다.
  - **대기실(GameLobbyScene)**: 3D 장면 — 환경광(Trilight 0.22, 0.18, 0.34) + 달빛(1.0) + 점·스포트 조명 21개(0.9~3.2), 안개 켬. 지금 화면이 꽤 어둡다.

## 139. 설계 — 객체지향 4특성 · Photon↔Steam
- **준비 값**: `NetKeys.Ready`(bool, Player, **Round**, Writer.Self) — 본인만 쓰고, 판이 끝나 대기실로 돌아오면 자동으로 지워진다. 감싸는 층(`Net.State`)만 쓰므로 Photon·Steam 같음.
- **규칙(순수, 시험 가능)**: `ReadyRules`(새) — `AllReady(players, hostActor, isReady)` = 방장 외 모두 준비 완료. `StartReadiness.IsReady`에 `allReady` 조건 추가 → 호스트 버튼과 진행 방장의 `TryStart`가 같은 규칙을 쓴다(호스트 화면만 속여 시작 요청을 보내도 진행 방장이 막는다).
- **버튼(캡슐화·다형성)**: 같은 자리 하나의 버튼을 역할에 따라 다르게 — `LobbyActionButton`(추상) → `StartGameAction`(방장: "게임 시작", 조건 만족 시 눌림) / `ReadyToggleAction`(그 밖: "준비" ↔ "준비 완료", 늘 눌림). `GameLobbyController`는 "지금 역할의 행동"만 고른다. 준비 완료일 때 버튼 모양은 13부 `TabStyle`(보라 = 준비 완료, 나무 = 준비).
- 글자("준비"·"준비 완료"·"게임 시작"·상태 문구)는 인스펙터/텍스트 에셋(코드에 한글 없음).
- **밝기**: 고르신 장면의 조명 값을 1.3배로 바꾸는 편집기 도구(한 번만 적용되도록 표시, 다시 실행해도 그대로).

## 140. 단계
| 단계 | 상태 | 내용 |
|---|---|---|
| R0 | ✅ | 백업 `F:\3DTagOfChaos\Backup\part16\` |
| R1 | ✅ | `NetKeys.Ready` + `RoomState.IsReady` + `ReadyRules` + `StartReadiness` 조건 |
| R2 | ✅ | `LobbyActionButton`·두 행동, `GameLobbyController` 연결, 문구·목록 표시 |
| R3 | ✅ | 밝기 도구 + 적용 |
| R4 | ✅ | 시험(`Request1127Part16Tests`), 컴파일·Console, Play Mode(Photon 오프라인: 방장 버튼 잠김/풀림, 준비 토글, 판 끝나면 초기화 / 밝기 전후 사진) |
| R5 | ✅ | 진행 기록 |

## 141. 위험과 대처
| 위험 | 대처 |
|---|---|
| 준비 안 한 사람 때문에 방이 막힘 | 방장은 목록에서 누가 준비했는지 보고 강퇴할 수 있다(기존 기능) |
| 이전 판 준비 값이 남음 | Round 수명 — RoundStateResetter가 지움(시험) |
| 혼자 시험할 때(최소 2명) 시작 못 함 | 방장 혼자면 "방장 외 모두" = 0명 → 준비 조건 통과(정원 조건은 그대로) |
| 밝게 하면 분위기·글자 대비가 달라짐 | 전후 사진 비교, 1.3배 한 번만 |

## 142. 확인 질문
- **Q1 어느 로비**: 밝게 할 곳은 ① 대기실(GameLobbyScene, 3D, 지금 어두움) ② 첫 로비(LobbyScene, 배경 그림) ③ 둘 다 중 어디인가요?
- **Q2 술래도 준비**: 가마솥에 들어가 술래가 된 사람도(방장이 아니면) 준비를 눌러야 시작되게 할까요?
- **Q3 목록 표시**: 대기실 오른쪽 참가자 목록에서 준비한 사람 이름 옆에 "준비 완료" 표시(초록)를 붙일까요?
- **Q4 초기화**: 판이 끝나 대기실로 돌아오면 모두 "준비"로 돌아가게 할까요? (방 설정이 바뀌어도 준비 상태는 그대로)
- **Q5 상태 문구**: 방장 화면 위 상태 줄에 "준비 {n} / {m}"(아직 준비 안 된 사람이 있을 때)을 보여 줄까요?

## 143. 상태
- ~~계획 작성 완료, **사용자 승인 대기**.~~
- 승인 → **✅ 구현·검증 완료**(§144).

## 144. 사용자 답변 · 진행 기록 (2026-11-29)

- 답: **Q1** ① 대기실 · **Q2** 응 + **아무도(또는 모자라게) 가마솥에 들어가지 않았는데 모두 준비하면 무작위로 술래** · **Q3** 응 · **Q4** 응 · **Q5** 응.

| 단계 | 상태 | 내용 |
|---|---|---|
| R0 | ✅ | 백업 `F:\3DTagOfChaos\Backup\part16\` |
| R1 | ✅ | `NetKeys.Ready`(Player·Round·Self — 판이 끝나면 각자 지움), `RoomState.IsReady/AllNonHostReady/ReadyCount`, `ReadyRules`(새, 순수), `StartReadiness.IsReady(…, everyoneReady)` → `GameStartAuthority.IsReady`(호스트 버튼·진행 방장 TryStart 공통) |
| R1+ | ✅ | Q2 추가: `MonsterAssignmentAuthority.PickRandomIfAllReady` — 정원 참·모두 도착·방장 외 모두 준비(1명 이상)·술래 모자람·가마솥 신청 모으는 중 아님·판 시작 전 → `ReadyRules.FillRandom`으로 남은 자리를 무작위(방장 포함)로 채움(가마솥에 들어간 사람은 자리 유지). 같은 술래 목록 기록이라 Photon·Steam 같음 |
| R2 | ✅ | `LobbyAction`(새, 추상) → `StartGameAction`(방장, 조건 만족 시만 눌림, 보라) / `ReadyToggleAction`(그 밖, 준비 ↔ 준비 완료, 완료면 보라 `TabStyle`). `GameLobbyController`: 버튼을 모두에게 보이고 역할에 맞는 행동, 준비 값이 바뀌면 목록·버튼 갱신, 상태 문구(방장 "준비 완료 n / m", 미준비 "준비 버튼을 눌러 주세요", 술래 선정 "가마솥에 들어가거나 모두 준비하세요"). 목록 이름 뒤 초록 "준비 완료"(`PlayerListItem.readyMark`) |
| R3 | ✅ | `SceneBrightness`(새, 원래 값 기억) + `SceneBrightnessTool`(메뉴 Tools/TagOfChaos/Lighting/Brighten Waiting Room): 대기실 환경광·실시간 조명 21개·안개 색·카메라 바탕 ×1.3. 두 번 실행해도 1.3배(겹치지 않음) |
| R4 | ✅ | 아래 |
| R5 | ✅ | 이 기록 |

### 계획과 다른 점
- **혼자일 때 무작위 술래 금지**: 방장 혼자면 "방장 외 모두 준비"가 0명이라 바로 통과돼 방장이 즉시 술래가 됐다 → 준비해야 할 사람이 1명 이상일 때만 무작위로 뽑는다(혼자 시험할 때는 예전처럼 가마솥).
- **상태 문구를 짧게**: 처음 넣은 긴 문구가 대기실 창(500px)을 넘어 줄임(새 문구 3개 모두 한 줄).
- 시험 `AuditFixTests.NetKeys_WritersMatchAuthority`의 "각자 쓰는 판 키" 기대값에 Ready 추가(예전 줄 주석).

### 검증
- 컴파일 오류 0, Play Mode 동안 Console 오류·경고 0(테스트 실행기 자체의 예외 1건은 끊긴 실행 흔적 — 게임 코드 무관).
- EditMode `Request1127Part16Tests` 7/7, `AuditFixTests` 통과. 전체(968개 실행)에서 새 실패 없음 — 남은 실패 2개는 예전부터(`EscapeTests` 최소 4명 알림, `Request1122` 음악 길이).
- Play Mode(Photon 오프라인, 방장 혼자): 시작 버튼 "게임 시작" 잠김, 술래 저절로 안 정해짐, 상태 문구 한 줄. 준비 행동을 직접 눌러 `Ready` 값이 참 ↔ 거짓으로 바뀌고 글자 "준비 완료" ↔ "준비" 확인.
- 밝기: 같은 자리 화면 평균 밝기 0.0985 → 0.1192(조명 1.3배), 전후 사진 비교.

### 남은 것
- **방장이 아닌 사람 화면**(준비 버튼 모양·눌림, 목록 표시, 모두 준비 → 무작위 술래 → 방장 시작)은 오프라인 방이 1명뿐이라 **두 PC에서 확인 필요**.
- 참고(이번 범위 밖, 예전부터): 대기실 채팅 입력칸은 아직 흰 상자("Enter text...")이고, 대기실 위 알림 두 줄이 겹쳐 보인다 — 원하면 다음에.
