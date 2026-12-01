# 조사 보고서: TagOfChaos 12차 — 전체 동작 구조 · Photon ↔ Steam 스위치 · 객체지향 4특성 감사 (2026-12-01)

> **이 문서에 대해**
> - 12차는 새 번호 **`X-xx`(발견)** 를 쓴다. 11차(2026-11-23, `V-xx`·`W-xx`)와 그 부록(9·10차)은 한 글자도 바꾸지 않고 `archive/research.2026-11-23.md`로 옮겼다. 그보다 앞선 번호는 `archive/research.2026-10-23.md`, `archive/research.2026-10-12.md`에 있다.
> - **조사만 했다.** C# 코드·프리팹·씬·Project Settings·패키지·SO는 하나도 고치지 않았다. 바꾼 파일은 이 문서와, 옮긴 11차 문서뿐이다.
> - 요청 범위: 프로젝트 폴더 전체의 동작 이해, 네트워크 스위치(Photon ↔ Steam), 객체지향 4특성(추상화·캡슐화·상속·다형성)에 맞는 설계인지. **`프로젝트 리소스/` 폴더는 읽지 않았다(사용자 지시).**
> - 표기: ✅ 잘됨 / ⚠️ 개선 권장 / ❌ 결함 / ℹ️ 알아 둘 특성.
> - 경로는 따로 적지 않으면 `TagOfChaos/Assets/02. Scripts/` 기준이고, 줄 번호는 2026-12-01 작업 트리(커밋 `af160e67`) 기준이다.

---

## 0. 한눈에 보는 결론

| 항목 | 값 |
|---|---|
| 조사한 런타임 C# | **476개 파일 · 약 57,650줄**(`02. Scripts`). 에디터·시험 코드는 시험 수·네트워크 시험만 확인 |
| 형식 수 | 클래스 604(그중 `sealed` 198 · `static` 165 · `abstract` 21) · 인터페이스 77 · 구조체 100 · 열거형 83 |
| 어셈블리 | 4개 — `TagOfChaos.Net`(감싸는 층 공통) · `TagOfChaos.Net.Photon`(`NET_PHOTON`) · `TagOfChaos.Net.Steam`(`NET_STEAM`) · `TagOfChaos.Scripts`(게임) |
| 자동 시험 | `Editor/Tests` 146개 파일 · `[Test]`/`[UnityTest]` 717개(실행은 이번에 하지 않음 — 8장) |
| **발견(Info 제외)** | **11건 — Critical 0 · High 0 · Medium 4 · Low 7**, Info 3건 |

**한 줄 결론**
- **네트워크 감싸는 층(`Net/`)은 객체지향 4특성을 교과서적으로 지킨다.** 역할별 좁은 인터페이스, 템플릿 메서드 부모, 등록 표 기반 팩토리, 기능 플래그(`NetCapabilities`)로 방식 차이를 묻는 다형성까지 갖췄다. Photon ↔ Steam 스위치는 실행 옵션 한 줄(`-net steam`)로 바뀐다.
- **게임 쪽은 "구조는 좋은데 몇 곳이 너무 크다".** 순수 규칙 클래스(`*Rules`)·Presenter/View 분리·`IInteractable`·`IMonsterModifier` 같은 좋은 다형성이 있다. 하지만 `EscapeAuthority`(2,360줄)와 공개 가변 필드투성이 `EscapeState`가 단일 책임·캡슐화를 크게 깎는다.
- **스위치의 남은 구멍은 "의존 방향" 하나다.** 게임 어셈블리가 아직 PUN·Photon Voice를 직접 참조해서, Steam 전용 출시 빌드에도 Photon SDK가 함께 들어간다(X-02).

**객체지향 4특성 평가(5점 만점)**

| 특성 | 감싸는 층(`Net/`) | 게임 코드 | 근거 요약(5장) |
|---|:---:|:---:|---|
| 추상화 | **5** | 3.5 | `INetBackend` = 5개 역할 인터페이스의 합. 게임 쪽은 `IGameCharacter`·`IInteractable`이 있지만 구체 타입으로 내려가는 곳이 남음 |
| 캡슐화 | **4.5** | 2.5 | `PlayerId` 생성자·원래 값 `internal`, 상태 쓰기는 `IStateWritePolicy`로 거름. 게임 쪽은 공개 가변 필드 506개(`EscapeState` 74개), 정적 가변 필드 293개 |
| 상속 | **5** | 4 | 상속은 얕고(최대 2단) 목적이 뚜렷함. `sealed`를 기본으로 씀 |
| 다형성 | **4.5** | 3 | 방식 차이는 `Capabilities`로 물음. 게임 쪽은 `switch (r.Op)` 33갈래·`switch (def.Tool.Kind)`·`is HideOrSeekPlayer` 분기가 남음 |

**가장 먼저 볼 것 3가지**
1. **X-01(Medium)** — 게임 어셈블리가 PUN을 직접 참조해 Steam 출시 빌드에도 Photon SDK와 Photon 전용 코드 8개 파일이 들어간다. 스위치의 "출시 빌드에서 Photon이 빠진다"는 설계 의도와 다르다.
2. **X-03(Medium)** — `EscapeAuthority`가 탈출 모드 규칙 전부(요청 33종 판정, 쿨타임 표 약 20개, AI, 폭탄, 탈것, 이동 검사)를 한 클래스에 든다. 새 아이템·요청 하나마다 이 파일을 고쳐야 한다(개방·폐쇄 원칙 위반).
3. **X-04(Medium)** — `EscapeState`의 필드·목록이 모두 공개 가변이다. 방장 규칙(`EscapeAuthority`)만 바꿔야 할 상태를 화면 코드도 바꿀 수 있다.

---

## 1. 조사 범위와 방법

### 1.1 읽은 것
1. 저장소 규칙: `Claude.md`, `.claude/rules/01_Unity_Blender_MCP.md`, `.claude/rules/02_GitWorkflow.md`, `Plan.md/README.md`.
2. 네트워크 설계 문서: `Plan.md/Request1009Plan.md` §114(네트워크 습관 7가지)·§115(감싸는 층 + Steam 이전, S0~S7 진행 기록), `Plan.md/Request1127Plan.md`(Steam 두 PC 참가 실패 수정).
3. 코드 정독: `Net/` 44개 파일 중 핵심 18개(인터페이스 전부, `Net`, `NetBackendFactory`, `NetBackendRegistry`, `NetBackendBase`, `MessageRouter`, `ReplicatedState`, `HostMigration`, `HostClock`, `PhotonBackend`, `SteamBackend`, 등록 2개), 게임 쪽 어댑터(`NetBehaviour`, `NetEntity`, `NetPlayer`, `NetRpc`, `NetEvents`, `NetKeysWritePolicy`), 핵심 규칙·상태(`EscapeState`, `EscapeAuthority` 요청 분기·도구 분기, `HideOrSeekPlayer` RPC 수신, `GameCharacter`, `MonsterModifiers`, `IInteractable`, `PlayerInput`, `SceneNames`, `GamePhaseState`).
4. 자동 집계(주석·문자열을 뺀 사본 기준): 형식 종류, 기반 형식, 공개 가변 필드, 정적 가변 필드, 싱글톤, 타입 검사(`is`/`as`), `Find*` 호출, 큰 파일, Photon 직접 사용 줄, `ActorNumber` 사용, 주석 처리된 옛 코드.
5. 빌드 설정: 네 asmdef, `ProjectSettings.asset`의 `scriptingDefineSymbols`, `Packages/manifest.json`.

### 1.2 읽지 않은 것
- `프로젝트 리소스/` 폴더(사용자 지시).
- Photon·Steamworks.NET·TextMesh Pro 등 외부 패키지 내부 코드.
- 아트 에셋·셰이더·씬/프리팹 YAML(11차에서 Unity로 검사함 — 이번에는 다시 하지 않음).

### 1.3 방식의 한계
정적 분석과 정독만 했다. Play Mode, EditMode 시험 실행, 두 대 이상 멀티플레이, 실제 Steam 연결은 하지 않았다(8장). Unity MCP는 연결돼 있었지만 이번 조사는 저장소 코드만으로 했다.

---

## 2. 프로젝트 구성

### 2.1 저장소와 Unity 프로젝트
- 저장소 루트 = 전체 프로젝트 루트(`Claude.md`). Unity 프로젝트는 `TagOfChaos/` 안에 있다.
- 루트에는 기획(`Plan.md/`), 도구(`tools/mcp.py` — Unity MCP를 Bash로 부르는 창구), 보고(`reports/`), 전달(`transfer/`), 원본 아트(`ArtSource/`, `GinStaging/`)가 있다.

### 2.2 어셈블리와 의존 방향

```
TagOfChaos.Scripts (게임)  ──참조──▶  TagOfChaos.Net (감싸는 층 공통, 외부 참조 없음)
        │                                   ▲                ▲
        └──참조──▶ PhotonUnityNetworking·PhotonRealtime·PhotonVoice(.API/.PUN)   ⚠️ X-01
                                            │                │
                     TagOfChaos.Net.Photon (NET_PHOTON) ─────┘                │
                     TagOfChaos.Net.Steam  (NET_STEAM, Steamworks.NET) ───────┘
```

- `TagOfChaos.Net`은 아무것도 참조하지 않는다(`references: []`). ✅ 의존성 역전의 핵심이다.
- 두 백엔드 어셈블리는 `defineConstraints`로 빌드에서 켜고 끈다. 지금 PC(Standalone) 정의 기호는 `NET_PHOTON;STEAMWORKS_NET;NET_STEAM` 둘 다 켜져 있다(개발 빌드 결정 §115.9 #3).
- `InternalsVisibleTo`(`Net/Core/AssemblyInfo.cs`)로 두 백엔드와 시험만 `PlayerId`의 원래 값을 만들고 꺼낼 수 있다. ✅

### 2.3 폴더 규모(런타임)

| 폴더 | 파일 | 줄 | 역할 |
|---|---:|---:|---|
| `Escape/` | 191 | 28,138 | 탈출 모드 전부: 상태·방장 규칙·조립자·건물·상자·로켓·아이템·도구·투척·AI(`DecoyAI/`)·거대 괴물과 파괴(`Giant/`)·마녀 연출·HUD·탈것 |
| `Core/` | 65 | 5,407 | 게임 쪽 네트워크 어댑터(`NetBehaviour`·`NetEntity`·`NetPlayer`·`NetRpc`·`NetEvents`·`NetSync`·`NetSpawner`), 방 상태, 권위 속성, 씬 이동, 입력, 음성, 설정 SO |
| `Net/` | 44 | 5,327 | 감싸는 층(공통·Photon·Steam) |
| `Monster/` | 36 | 3,881 | 괴물 조작·돌진·잡기 판정·게임 규칙·결과·방장 정책·괴물 배정·강화(`IMonsterModifier`) |
| `Audio/` | 28 | 2,914 | 소리 엔진·음악·추격음·출력 장치 |
| `Lobby/` | 22 | 2,733 | 로비·대기방·방 목록 필터·시작 권한·스킨·지역 |
| `Unit/` | 20 | 2,643 | 쿠키 조작·애니메이션·들기·캐릭터 모델 |
| `UI/` | 24 | 2,016 | 공용 UI·스킨 |
| `Environment/` | 17 | 1,392 | 문·놀이기구·가마솥 연출 |
| `Camera/` | 8 | 1,337 | 3인칭·괴물 1인칭·마녀 연출 카메라 |
| `GameManager/` | 10 | 737 | 스폰·ESC 메뉴·방 설정·나가기·채팅 |
| `Dev/` | 5 | 699 | 진단 도구(오프라인 시험 방·멈춤 감시 등) |
| `Interaction/` | 5 | 364 | 상호작용 후보 선택·안내 문구 |
| `Cinematic/` | 1 | 64 | 시네마틱 |

큰 파일(500줄 초과 10개): `EscapeAuthority` 2,360 · `EscapeManager` 958 · `SteamBackend` 849 · `HideOrSeekPlayer` 845 · `MonsterController` 805 · `GiantBrain` 711 · `DecoyBrain` 692 · `EscapeState` 611 · `HeldItemPresenter` 609 · `DestructionPresenter` 557.

---

## 3. 게임이 동작하는 방식

### 3.1 씬과 단계
- 씬: `LobbyScene`(방 목록) → `GameLobbyScene`(대기방·괴물 대기실) → 맵 5개(`CandyForest`·`CursedCandyCarnival`·`ChocolateFactory`·`GingerbreadVillage`·`HeavenOfBakery`, `Core/SceneNames.cs`). `Test_` 접두사 씬은 시험 맵이다.
- 판 단계(`Core/GamePhaseState.cs:8`): `Lobby` → `Prepare`(괴물은 술래방에 갇힘) → `Hunt`(술래문 열림, 제한시간 없음) → `TimeAttack`(첫 탈출 뒤 마녀 타이머) → `Result`.
- 씬 이동은 `Net.Scenes`(`ISceneSync`)가 맡는다. Photon은 PUN `LoadLevel`·`curScn`을, Steam·Local은 공유 상태 + `SceneManager`를 쓴다(`PhotonSceneSync` / `ReplicatedSceneSync`). 씬을 여는 동안 받은 메시지는 `INetBackend.Holding`으로 보류했다가 순서대로 푼다(예전 `IsMessageQueueRunning` 자리).

### 3.2 권위 모델 — "요청 → 방장 판정 → 공유 상태 → 모든 화면"
1. 플레이어 화면은 상태를 직접 바꾸지 않고 **요청**을 보낸다(`EscapeRequest` 이벤트, `EscapeNet.cs`).
2. 방장의 `EscapeAuthority.Handle`이 요청을 검증한다(`EscapeAuthority.cs:750~797`). 행동 허용 여부, 이동 의심(`IsSuspect`), 거리, 단계, 쿨타임을 본다.
3. 바뀌면 `Commit()` — `EscapeState`를 `byte[]`로 직렬화해 방 키 `NetKeys.EscapeState` 하나에 쓴다.
4. 모든 화면의 `EscapeManager`가 방 속성 변경을 받아 사본을 갱신하고, Presenter/View들이 화면을 맞춘다.
5. 방장이 바뀌면 새 방장이 공유 상태의 사본을 이어받는다(`Adopt`, 0.5초 유예). Steam·Local은 `HostMigration`이 가장 최신 사본을 모아 이어받는다.

### 3.3 공용 시계로 "보내지 않고 계산하기"
- AI(미끼) 경로(`DecoyRoute`), 거대 괴물, 투척물, 수리 게이지(`EscapeState.Building.ProgressAtTime`, `EscapeState.cs:73`)는 시작 시각과 매개변수만 공유하고 각 화면이 공용 시계(`Net.Clock.Time`)로 같은 위치를 계산한다. 위치를 계속 보내지 않아 전송량이 적다. ✅
- Photon은 서버 시계(`PhotonNetwork.Time`), Steam은 방장 기준 NTP식 시계(`HostClock` — 왕복이 가장 짧은 표본을 믿고, 맞춘 뒤로는 한 번에 최대 5 ms만 움직임)를 쓴다. 결정적 계산이 튀지 않게 한 설계다. ✅

### 3.4 위치·개체·RPC
- 위치 동기화: `NetworkTransformSync` → `NetSync` 루프(바뀐 것만, 해시 비교 — `Core/NetSync.cs:71`).
- 개체 번호: `NetEntity`(PhotonView 자리). 장면 개체 1~999(주인 = 방장), 생성 개체 = 주인 번호 × 1000 + k(`NetSpawner`).
- RPC: `NetRpc.ToAll/ToOthers/ToPlayer(개체 번호, 동작 번호, 인자…)` → 받는 쪽 `INetRpcTarget.OnNetRpc(op, args, info)`. 보낸 사람은 전송 계층이 확인한 번호라 위조할 수 없다.

---

## 4. 네트워크 감싸는 층과 Photon ↔ Steam 스위치

### 4.1 계층

| 층 | 형식 | 하는 일 |
|---|---|---|
| 창구 | `Net`(정적) | 게임이 부르는 유일한 창구. `Net.Session`·`Clock`·`Messages`·`Lobby`·`State`·`Scenes`로 **역할별 좁은 인터페이스만** 내준다(`Net/Core/Net.cs:23~28`) |
| 계약 | `INetBackend` = `INetSession` + `INetClock` + `INetMessenger` + `ILobbyService` + `IDisposable` | 방식 하나가 갖춰야 할 것(`INetBackend.cs:6`) |
| 공통 부모 | `NetBackendBase`(추상) | 패킷 머리·자기 자신에게 전달·보류 큐·분배·이벤트 알림. 하위는 `SendRaw`/`PollRaw`와 세션·시계·로비 값만 채운다(템플릿 메서드) |
| 구현 | `PhotonBackend` · `SteamBackend` · `LocalBackend` | 각 방식 |
| 부품 | `ReplicatedState`/`PhotonState`, `HostClock`, `HostMigration`, `ReplicatedSceneSync`/`PhotonSceneSync`, `LobbyMembership`·`JoinGate`·`SlotTable`·`LobbyDirectory`, `IVoiceService` 구현 2개 | 방식마다 바꿔 끼우는 조각 |

### 4.2 스위치 — 무엇이 언제 골라지나
`NetBackendFactory.Create()`(`Net/Core/NetBackendFactory.cs:47`):
1. **실행 옵션** `-net photon|steam|local`(또는 `-net=steam`) →
2. **에디터 설정**(`EditorPrefs` `TagOfChaos.NetMode`, 메뉴 TagOfChaos/Network) →
3. **빌드 기본값**: `NET_STEAM`이고 에디터·개발 빌드가 아니면 Steam, 아니면 `NET_PHOTON`이면 Photon, 아니면 Local(`:24~33`).
4. 고른 방식이 빌드에 없거나 시작에 실패하면(예: Steam 미실행 → `SteamAPI.Init` 실패) **빌드 기본값 → Local** 순서로 물러난다(`:56~61`).

- 등록은 각 백엔드 어셈블리가 스스로 한다(`PhotonBackendRegistration`, `SteamBackendRegistration` — `SubsystemRegistration` 시점). 그래서 팩토리에는 `#if`가 거의 없고, 어셈블리가 빌드에서 빠지면 목록에서도 저절로 빠진다. ✅
- 선택은 Play마다 한 번(`Net.SelectOnPlay`, `BeforeSceneLoad`)이고 판 도중에는 바뀌지 않는다. 도메인 재로드를 끈 에디터에서도 `ResetOnPlay`가 새로 고르게 한다. ✅
- Steam 출시 빌드는 Steam 클라이언트를 거쳐 다시 실행된다(`RestartAppIfNecessary`, 앱 ID 480·에디터·개발 빌드는 건너뜀).

### 4.3 세 방식 비교

| 기능 | Photon | Steam | Local |
|---|---|---|---|
| 방 = | Photon 방 | Steam 로비 | 이 PC 허브 |
| 전송 | `RaiseEvent` 하나(코드 199)에 `[코드][본문]` 바이트 | `SteamNetworkingMessages`(Steam ID로 직접, Valve 중계), 채널 0 신뢰·1 비신뢰·2 음성 | 메모리 |
| 공유 상태 | `PhotonState`(서버가 든 방·플레이어 속성) | `ReplicatedState`(방장이 복제, 큰 `byte[]`는 차이만 — `BlobPatch`) | `ReplicatedState` |
| 쓰기 권한 | 서버는 누구 쓰기든 받음 → `RoomPropertyGuard`가 되돌림 | 방장이 `IStateWritePolicy`로 거름 | 같음 |
| 시계 | `PhotonNetwork.Time`·`ServerTimestamp` | `HostClock`(방장 기준) | 로컬 |
| 방장 이전 | 서버가 정함 + `ClaimHost`로 자격자가 되찾기 | `SetLobbyOwner` + `HostMigration`(최신 사본 모으기) | 없음 |
| 씬 | PUN `LoadLevel`·`curScn` | 공유 상태 + `SceneManager` | 같음 |
| 음성 | Photon Voice(`PhotonVoiceService`) | Steam 녹음·압축 → `NetChannel.Voice`(`SteamVoiceService`) | 없음 |
| `NetCapabilities` | `RegionSelect`·`MultiWindowSameAccount`·`ServerTimestamp`·`HostReclaim`·`ServerHeldState` | `FriendInvite` | — |
| 강제 끊기 | `CloseConnection` | 못 함 → 강퇴 알림으로 스스로 나감 | — |

### 4.4 게임 쪽 어댑터 — "이름은 그대로, 속은 감싸는 층"
이전 비용을 줄이려고 PUN이 쓰던 이름을 그대로 둔 어댑터를 만들었다(§115 S4~S7).

| 예전 PUN | 지금 | 파일 |
|---|---|---|
| `MonoBehaviourPunCallbacks` | `NetBehaviour`(추상) — `OnJoinedRoom`·`OnLeftRoom`·`OnPlayerEnteredRoom`·`OnPlayerLeftRoom`·`OnMasterClientSwitched`를 `Net` 알림으로 부름. 24개 클래스가 상속 | `Core/NetBehaviour.cs` |
| `Player` | `NetPlayer` — `ActorNumber`·`NickName`·`IsLocal`·`IsMasterClient`·`UserId`, 같은 사람 = 같은 객체 | `Core/NetPlayer.cs` |
| `PhotonView` | `NetEntity` — `ViewID`·`IsMine`·`Owner`·`OwnerActorNr`·`IsRoomView`·`Find` | `Core/NetEntity.cs` |
| `[PunRPC]`·`PhotonView.RPC` | `NetRpc` + `INetRpcTarget.OnNetRpc` | `Core/NetRpc.cs` |
| `RaiseEvent`·`IOnEventCallback` | `NetEvents`·`NetEventListener`(`NetObjectCodec`으로 바이트화) | `Core/NetEvents.cs` |
| `PhotonNetwork.Instantiate/Destroy` | `INetSpawner`·`INetPrefabSource` | `Core/NetSpawner.cs` |
| `IPunObservable` | `INetSyncTarget` + `NetSync` 루프 | `Core/NetSync.cs` |

### 4.5 아직 Photon을 직접 부르는 게임 코드(주석 제외)

| 파일 | 줄 | 이유 |
|---|---:|---|
| `Lobby/LobbyController.cs` | 22 | Photon 로비 접속·지역·`JoinLobby`, `MonoBehaviourPunCallbacks` 상속 |
| `Core/RoomPropertyGuard.cs` | 15 | Photon 서버가 받은 남의 방 속성 쓰기를 되돌림 |
| `Dev/OfflineModeBootstrap.cs` | 12 | Photon 오프라인 시험 방 |
| `Lobby/RegionMove.cs` | 7 | 지역 이동 |
| `Dev/StallWatch.cs` · `Dev/NetJumpProbe.cs` | 4 · 4 | Photon 진단 |
| `Lobby/RegionSelector.cs` | 2 | 지역 목록 |
| `GameManager/RoomExitController.cs` | 2 | `KeepAliveInBackground` |
| (+ `Core/PhotonVoiceService.cs`) | — | Photon Voice 구현(위 집계는 `Photon.Voice`를 따로 셈) |

§115 S7 기록과 같다(시작 114개 파일 413줄 → 11개 파일 88줄). `GameScripts_PhotonOnlyInAllowedFiles` 지킴 시험이 허용 목록 밖으로 늘지 않게 막는다. ✅

### 4.6 스위치 설계 판단
- ✅ **게임 로직은 방식을 모른다.** `Net.`을 쓰는 게임 파일 112개, Photon 직접 사용은 위 8~9개뿐이다.
- ✅ **보낸 사람 위조 방지가 전송 계층에 있다.** `MessageContext.From`은 Photon은 서버가 찍은 번호, Steam은 인증된 Steam ID다. Steam은 로비 멤버가 아닌 사람의 메시지를 버리고(`SteamBackend.cs:387~396`), 상태 Delta·Snapshot은 방장 것만 받는다(`ReplicatedState.cs:253, 278`).
- ✅ **깨진 메시지에 강하다.** `MessageRouter.Dispatch`가 처리기마다 `NetReadException`과 일반 예외를 따로 잡아 그 처리기만 건너뛴다(`MessageRouter.cs:45~66`). 개수 상한(패치 4096, 플레이어 256)도 검사한다.
- ⚠️ 남은 문제는 X-01(의존 방향), X-02(정책 기본값), X-05(방식 이름 분기), X-10(패킷 할당)이다.
- ℹ️ Steam 쪽은 **코드는 끝났지만 실제 두 PC 이상 시험이 남았다**(§115 S3·S5·S6·S7 ⏳, `Request1127Plan.md`). 출시 전에는 앱 ID 480을 실제 값으로 바꾸고, 출시 빌드 정의에서 `NET_PHOTON`을 빼야 한다.

---

## 5. 객체지향 4특성 상세 평가

### 5.1 추상화
**잘된 점**
- `INetBackend`를 하나의 큰 인터페이스로 두지 않고 역할 5개로 나눴고, `Net`이 필요한 역할만 내준다(인터페이스 분리). 시계만 필요한 코드는 `Net.Clock`만 본다.
- 방식마다 다른 부분은 부품 인터페이스로 뺐다: `INetState`·`ISceneSync`·`IVoiceService`·`ILobbyApi`·`IStateWritePolicy`. `ILobbyApi`는 Steam 호출을 감싸 로비 상태 기계(`LobbyMembership`)를 Steam 없이 시험할 수 있게 한다.
- 게임 쪽에도 의미 있는 추상이 있다.
  - `IGameCharacter`(`Core/GameCharacter.cs`): 관전·카메라·목록이 쿠키/괴물을 구분하지 않게 했다.
  - `IInteractable`(문·바닥 아이템·폭탄·엘리베이터가 구현), `IHoldInteractable`(7개), `IInteractionLabel`(9개).
  - `IMonsterModifier`(괴물 속도·쿨타임 강화 규칙), `IDropSite`, `IBreakReactor`, `IReturnRule`, `INoticeOutput`.
  - `PlayerInput`: 게임은 "의도"(이동·점프·잡기)만 묻고, 어떤 키·어떤 입력 API인지는 이 파일만 안다.
- 규칙을 순수 C#으로 떼어 낸 클래스가 많다(`BuildingRules`, `ChestRules`, `ColaCannonRules`, `BazookaRules`, `EscapeRules`, `GiantRules`, `NetSecurityRules`). 화면과 무관하게 시험할 수 있다.

**문제점**
- 게임 로직 어셈블리가 구체 SDK(PUN)를 참조한다 → X-01.
- `IGameCharacter`가 있는데도 `HideOrSeekPlayer`로 내려가는 곳이 있다 → X-06.
- 호환 이름(`ViewID`·`ActorNumber`·`OnMasterClientSwitched`)이 Photon 개념을 게임 전역에 남긴다 → X-08.

### 5.2 캡슐화
**잘된 점**
- `PlayerId`는 생성자와 원래 값(`Raw`)이 `internal`이다. 게임 코드는 비교·키·직렬화만 할 수 있고 Steam ID나 ActorNumber를 꺼낼 수 없다(`Net/Core/PlayerId.cs:12~16`).
- 상태 쓰기 권한이 한 곳에 있다. 방 키는 방장만, 방장용 플레이어 키는 방장만, 그 밖의 플레이어 키는 본인만(`Core/NetKeysWritePolicy.cs:8~16`). 표(`NetKeys.Scopes`)가 곧 규칙이라 Photon 쪽 `RoomPropertyGuard`와 같은 표를 쓴다.
- `NetBackendBase`의 보류 큐·자기 전달 큐·라우터는 `private`이고, 하위 클래스에는 `protected` 알림 메서드(`RaiseJoined` 등)와 `Receive`만 연다.
- `NetEntity.BindSpawned`는 `internal`이라 `NetSpawner`만 번호·주인을 정한다.

**문제점**
- `EscapeState`의 필드·목록이 모두 공개 가변이다(74개) → X-04.
- 공개 가변 필드가 프로젝트 전체 506개다. 상위는 `EscapeTextsSO` 106 · `EscapeState` 74 · `DecoyBrain` 22 · `WitchFinaleStage` 20 · `DestructibleCatalog` 17 · `WoodSkinSO` 17. SO의 데이터 필드는 Unity 관례상 흔하지만, 런타임 상태 클래스(`EscapeState`·`DecoyBrain`·`GiantState`·`ProjectileSystem`)의 공개 필드는 다르다.
- 정적 가변 필드 293개(상위: `PlayerInput` 52 · `Net` 9 · `StallWatch` 7 · `VoiceStore` 6 · `NetPlayer` 6). 정적 클래스 165개, 싱글톤 `Instance` 26곳 → X-09.

### 5.3 상속
**잘된 점**
- 상속이 얕고(최대 2단: `MonoBehaviour` → `NetBehaviour` → 게임 클래스) 목적이 뚜렷하다.
- 추상 부모 21개가 모두 "공통 흐름 + 바뀌는 한 지점" 구조다.
  - 네트워크: `NetBackendBase`(`SendRaw`/`PollRaw`), `MessageHandler<T>`(`Accept`/`OnMessage`), `NetBehaviour`.
  - 게임: `PortalStageBase`(5개 하위), `RainbowStageBase`, `RequirementViewBase`, `LootDemandSourceBase`, `LobbyListFilter`(4), `NoticeLane`, `MoodLayer`, `DoorOpenMotion`, `GiantPursuit`, `RampSourceBase`, `BrokenGroundFill`, `RoleCardFace`, `LobbyAction`, `LobbyToolBase`.
- 클래스 604개 중 198개가 `sealed`다. 상속을 열 이유가 없으면 닫는 방침이 지켜진다.
- `MonoBehaviour` 직접 상속 175개는 Unity 구성 요소 방식(합성)이라 자연스럽다.

**문제점**
- 큰 문제는 없다. 굳이 꼽으면 `NetBehaviour`가 알림 5개를 모두 붙여서, 하나만 필요한 하위 클래스도 이벤트 5개를 구독한다(Low, 따로 번호 매기지 않음).

### 5.4 다형성
**잘된 점**
- 방식 차이를 구체 타입 검사(`backend is PhotonBackend`) 대신 `NetCapabilities` 플래그로 묻는다. 게임 코드에서 `Capabilities` 사용 6곳.
- 방식마다 다른 부품을 가상 팩토리 메서드로 바꿔 끼운다: `NetBackendBase.CreateState()`·`CreateSceneSync()`를 Photon이 재정의.
- `IMonsterModifier`: 괴물 속도·쿨타임 강화를 목록으로 돌며 곱한다. 새 강화는 클래스 하나만 더하면 된다.
- `IInteractable`: 캐릭터는 대상이 문인지 아이템인지 모르고 `CanInteract`만 묻는다.
- `override` 281곳 · `virtual` 35곳 · 추상 멤버 52곳.

**문제점**
- 요청과 도구 종류를 열거형 `switch`로 나눈다 → X-03.
- RPC 수신이 `switch (op)` + `object[]` 형 변환이다 → X-07.
- `RoomPropertyGuard`가 방식 이름 문자열을 비교한다 → X-05.

---

## 6. 발견 목록

| 번호 | 심각도 | 분류 | 요약 |
|---|---|---|---|
| X-01 | Medium | 스위치·추상화 | 게임 어셈블리가 PUN·Photon Voice를 직접 참조 → Steam 출시 빌드에도 Photon SDK 포함 |
| X-02 | Low | 스위치·보안 | `ReplicatedState` 쓰기 정책이 없으면 모두 허용(실패 시 열림) |
| X-03 | Medium | 단일 책임·다형성 | `EscapeAuthority` 2,360줄 · 요청 33갈래 `switch` · 도구 종류 `switch` |
| X-04 | Medium | 캡슐화 | `EscapeState` 공개 가변 필드·목록 74개 |
| X-05 | Low | 다형성 | `RoomPropertyGuard`가 `Net.Mode == NetModes.Photon` 문자열 비교 |
| X-06 | Low | 추상화·다형성 | `IGameCharacter`가 있는데 `is HideOrSeekPlayer`로 내려감 |
| X-07 | Low | 형식 안전 | `NetRpc`가 `object[]` 인자(박싱·런타임 형 변환) |
| X-08 | Low | 추상화 | PUN 호환 이름(`ActorNumber` 138줄·`ViewID`)이 게임 전역에 남음 |
| X-09 | Medium | 캡슐화·시험성 | 정적 가변 필드 293개·싱글톤 26곳·게임 코드에 네임스페이스 없음 |
| X-10 | Low | 성능 | 보낼 때·받을 때마다 `new byte[]`, Steam은 보낼 때마다 `GCHandle` |
| X-11 | Low | 가독성 | 주석 처리된 옛 코드 약 1,126줄(`// using Photon…` 99개 파일) |
| X-I1 | Info | 스위치 | Steam 실기 두 PC 이상 시험이 남음, 앱 ID 480, 출시 정의 정리 필요 |
| X-I2 | Info | 네트워크 | 탈출 상태 전체를 한 키 `byte[]`로 씀 — Steam은 차이만 보내지만 Photon은 통째로 서버에 씀 |
| X-I3 | Info | 상속 | `NetBehaviour`가 알림 5개를 늘 모두 구독 |

### X-01 (Medium) 게임 어셈블리가 Photon SDK를 직접 참조한다
- **근거**: `TagOfChaos.Scripts.asmdef`의 `references`에 `PhotonUnityNetworking`·`PhotonRealtime`·`PhotonVoice`·`PhotonVoice.API`·`PhotonVoice.PUN`이 들어 있고 `defineConstraints`가 비어 있다. 4.5의 8개 파일과 `Core/PhotonVoiceService.cs`가 이 어셈블리에 있다.
- **영향**: `NET_PHOTON`을 빼도 `TagOfChaos.Net.Photon`만 빠지고, PUN·Photon Voice SDK와 위 파일들은 Steam 출시 빌드에 그대로 남는다. `NetBackendRegistry.cs:6~7` 주석("출시 빌드에서 Photon 어셈블리가 빠지면 목록에서도 저절로 빠진다")은 백엔드 등록에만 맞다. 게임 로직이 구체 SDK에 의존하므로 의존성 역전이 완성되지 않았다. §115 S7의 "NET_PHOTON을 뺀 정의로 컴파일 성공"은 사실이지만, 그것은 Photon SDK가 여전히 컴파일되기 때문이다.
- **권장**: Photon 전용 게임 코드(지역 선택·지역 이동·오프라인 시험 방·방 속성 보호·Photon Voice·진단 2개)를 `NET_PHOTON` 제약이 있는 별도 어셈블리(예: `TagOfChaos.Photon`)로 옮긴다. 게임 쪽에는 `IRegionService` 같은 인터페이스만 남긴다. `LobbyController`의 Photon 접속 부분은 `ILobbyService`/`NetCapabilities.RegionSelect` 뒤로 숨긴다. 그다음 `TagOfChaos.Scripts`에서 Photon 참조를 지운다.

### X-02 (Low) 공유 상태 쓰기 정책이 없으면 모두 허용한다
- **근거**: `Net/Core/ReplicatedState.cs:324~325` — `Policy == null || Policy.CanWrite…`. 정책은 `Core/NetKeysWritePolicy.cs:20~21`에서 `BeforeSceneLoad`에 한 번만 꽂는다.
- **영향**: 지금 순서에서는 정책이 늘 먼저 꽂혀 실제 구멍은 없다. 하지만 `Net.Replace`(시험·종료 뒤 다시 만들기)로 백엔드가 바뀌면 새 `ReplicatedState`에는 정책이 없다. 그 사이 클라이언트가 보낸 방장 키 쓰기를 방장이 받아 퍼뜨린다. 보안 기본값이 "열림"이다.
- **권장**: 정책이 없으면 방장만 허용(닫힘)으로 바꾼다. 또는 `Net.BackendReady` 이벤트에서 정책을 다시 꽂는다.

### X-03 (Medium) `EscapeAuthority`가 신(神) 클래스다
- **근거**: `Escape/EscapeAuthority.cs` 2,360줄, 메서드 약 155개, 사람별 표(`Dictionary<int, …>`) 약 20개(`:40~69` — 쿨타임·의심 이동·수리 칸·이륙 자리·스태미나 등). 요청 분기 `switch (r.Op)` 33갈래(`:757~795`), 도구 분기 `switch (def.Tool.Kind)`(`:1799`).
- **영향**: 새 요청·아이템 하나마다 이 파일의 `switch`와 표를 고친다(개방·폐쇄 원칙 위반). 방장 교체 때 표를 이어받거나 비우는 규칙(11차 V-01 같은 문제)이 한 파일 안에서 얽힌다. 단위 시험이 클래스 전체를 띄워야 한다.
- **권장**: 감싸는 층의 `MessageHandler<T>` 방식을 그대로 빌린다. `EscapeOp`마다 `IEscapeRequestHandler`(검증 + 적용)를 두고 표(`EscapeOp → 처리기`)로 고른다. 쿨타임 표는 `CooldownBook` 같은 작은 클래스로 묶는다. 도구 종류별 동작은 `ItemSO`/`ToolDef`가 가리키는 전략 객체(`IToolEffect`)로 옮긴다. 기존 순수 규칙 클래스(`ChestRules` 등)는 그대로 쓴다.

### X-04 (Medium) `EscapeState`가 공개 가변이다
- **근거**: `Escape/EscapeState.cs` — 구조체 필드와 목록이 모두 `public`이다(`Item.Id/Loc/A/B/Pos…` `:43~49`, `Chest` `:54~57`, `Building` `:63~68` 등 74개). 바꾸는 쪽은 `State.Chests[chest] = c`(`EscapeAuthority.cs:828`)처럼 목록 칸을 직접 덮어쓴다.
- **영향**: 원칙상 방장 규칙만 상태를 바꿔야 하는데(§114 습관 1), 화면 쪽 코드도 사본을 바꿀 수 있다. 화면이 실수로 바꾸면 방장 판정과 화면이 어긋나도 컴파일러가 막지 못한다. `A`·`B` 같은 범용 칸은 종류마다 뜻이 달라(`ItemLocation` 주석 `:7~11`) 잘못 읽기 쉽다.
- **권장**: 화면 쪽에는 읽기 전용 보기(`IEscapeStateView` 또는 `IReadOnlyList<Item>`)만 넘기고, 바꾸는 메서드는 `EscapeAuthority`(또는 `EscapeStateMutator`)에만 둔다. `A`·`B`는 위치 종류별 이름 있는 속성(`HolderSlot`·`ChestIndex`)으로 감싼다. 직렬화 형식(`FormatVersion` 15)은 그대로 둘 수 있다.

### X-05 (Low) 방식 이름 문자열로 분기한다
- **근거**: `Core/RoomPropertyGuard.cs:48` — `Net.Mode == NetModes.Photon`.
- **영향**: §115.3이 정한 "구체 방식 검사 대신 `NetCapabilities`" 규칙과 다르다. 서버가 상태를 드는 새 방식이 생기면 놓친다.
- **권장**: `Net.Session.Capabilities.HasFlag(NetCapabilities.ServerHeldState)`로 바꾼다. X-01을 하면 이 파일은 Photon 어셈블리로 옮겨져 검사 자체가 필요 없다.

### X-06 (Low) 캐릭터 계약을 우회하는 다운캐스트
- **근거**: `Escape/ToolUser.cs:374, 388`(`c is HideOrSeekPlayer other && other.IsBroken`), `Escape/EscapeAuthority.cs:312, 322, 324`(`c as HideOrSeekPlayer`, `c is HideOrSeekPlayer runner`).
- **영향**: `IsBroken`·이동 판정에 필요한 값이 `IGameCharacter`에 없어 구체 클래스로 내려간다. 새 캐릭터 종류가 생기면 이 분기를 모두 찾아 고쳐야 한다(리스코프 치환 원칙 약화).
- **권장**: `IGameCharacter`(또는 `IEscaper`)에 `IsBroken`·`IsDodgeInvulnerable`처럼 판정에 쓰는 값을 올린다.

### X-07 (Low) RPC 인자가 `object[]`이다
- **근거**: `Core/NetRpc.cs` `ToAll(int objectId, byte op, params object[] args)`, 받는 쪽 `Unit/HideOrSeekPlayer.cs:123~134`의 `(int)a[0]`, `(Vector3)a[1]` 형 변환.
- **영향**: 보낼 때 박싱·배열 할당이 생기고, 인자 순서·형을 잘못 맞추면 런타임 `InvalidCastException`이다. 감싸는 층에는 형식 있는 `INetMessage` 구조체 방식이 이미 있지만 게임 쪽 구현은 3개뿐이다.
- **권장**: 자주 오가는 RPC(잡기·놓기·돌진 판정)부터 `INetMessage` 구조체 + `MessageHandler<T>`로 옮긴다. `NetRpc`는 드문 동작용으로 남긴다.

### X-08 (Low) PUN 호환 이름이 게임 전역에 남았다
- **근거**: `.ActorNumber` 사용 138줄(주석 제외), `NetEntity.ViewID`·`OwnerActorNr`(`Core/NetEntity.cs:22~27`), `NetBehaviour.OnMasterClientSwitched`.
- **영향**: 이전 비용을 줄인 좋은 선택이었지만, §114 습관 3("`ActorNumber`를 직접 퍼뜨리지 않는다")과 이름이 충돌한다. Steam에서는 값이 ActorNumber가 아니라 자리 번호(`SlotTable`)라 이름이 뜻을 속인다.
- **권장**: 새 코드에서는 `NetPlayer.Slot`·`NetEntity.Id`·`OnHostChanged` 같은 중립 이름을 쓰고, 옛 이름은 `[Obsolete]`로 표시해 점진적으로 줄인다.

### X-09 (Medium) 정적 상태·전역 네임스페이스
- **근거**: 정적 가변 필드 293개(`Core/PlayerInput.cs` 52개 등), `Instance` 싱글톤 26곳(`EscapeManager`·`EscapeHud`·`ProjectileSystem`·`DecoyBrain`·`DestructionNet`·`VoiceStore` 등), 정적 클래스 165개. `Net/` 밖 게임 코드 432개 파일 중 `namespace`를 쓰는 파일이 0개다.
- **영향**: 전역 상태는 순서 의존·씬 전환 뒤 잔류 값 문제를 만들고(그래서 `SubsystemRegistration` 초기화가 곳곳에 필요하다), 단위 시험에서 바꿔 끼우기 어렵다. 네임스페이스가 없어 외부 패키지와 이름이 부딪힐 수 있다(예: `PlayerInput`은 Unity Input System의 형식 이름과 같다 — 패키지를 들이면 충돌).
- **권장**: 새 코드부터 `TagOfChaos.Game.*` 네임스페이스를 쓰고, 싱글톤은 맵 조립자(`EscapeManager`)가 만들어 넘기는 방식(생성자·`Init` 주입)으로 줄인다. `PlayerInput`은 Input System으로 옮길 때 이름을 바꾼다.

### X-10 (Low) 메시지마다 바이트 배열을 새로 만든다
- **근거**: `Net/Core/NetBackendBase.cs` `Send` — `var packet = new byte[1 + length]`. `Net/Steam/SteamBackend.cs` `PollRaw` — 받은 메시지마다 `new byte[msg.m_cbSize]`, `SendRaw` — 보낼 때마다 `GCHandle.Alloc`.
- **영향**: 위치 동기화(초당 여러 번 × 인원)처럼 잦은 메시지에서 GC 쓰레기가 꾸준히 생긴다. 8명 판에서 프레임 멈춤으로 이어질 수 있다(측정은 안 함).
- **권장**: `ArrayPool<byte>`로 빌려 쓰고 처리 뒤 돌려준다. Steam 보내기는 `fixed` 블록이나 미리 고정한 버퍼를 쓴다. 바꾸기 전에 프로파일러로 할당량을 먼저 잰다.

### X-11 (Low) 주석 처리된 옛 코드
- **근거**: 주석 처리된 코드 모양의 줄 약 1,126개, `// using Photon…`/`// using ExitGames…`가 남은 파일 99개. 예: `Escape/EscapeAuthority.cs:2~4, 41, 792`, `Lobby/GameLobbyController.cs:15`.
- **영향**: 읽을 때 지금 코드와 옛 코드를 가려야 한다. git 기록에 이미 남아 있으므로 정보 손실 없이 지울 수 있다.
- **권장**: 이전이 끝난 단계(§115 S1~S7)의 주석 처리 코드를 한 번에 정리한다(동작 변화 없음, 컴파일만 확인).

### X-I1 (Info) Steam 출시 전 남은 일
- 두 PC 이상 + Steam 계정 두 개로 로비 만들기·들어가기·빠른 입장, 위치·RPC·개체 생성·늦게 들어오기, 판 도중 방장 강제 종료(괴물이 방장이 되지 않는지), Steam 음성 시험(§115 S7 "남은 일", `Request1127Plan.md`).
- `SteamBackend.AppId = 480`(개발용 Spacewar, `SteamBackend.cs:20`)과 `steam_appid.txt`를 실제 앱 ID로 바꾸고, 출시 빌드 정의에서 `NET_PHOTON`을 뺀다.

### X-I2 (Info) 탈출 상태를 한 키로 통째로 쓴다
- `EscapeState` 전체를 `byte[]` 하나(`NetKeys.EscapeState`)로 쓴다. Steam·Local은 `ReplicatedState`가 직전 값과의 차이만 보내므로(`BlobPatch`, §115 S2b) 괜찮다. Photon은 서버 방 속성에 통째로 다시 쓴다(11차 V-07: 8인 방 약 3.8~5.2 KB). §114 습관 6("바뀐 것만 보내는 알림 + 필요할 때 전체")과는 방식별로 다르게 맞는 셈이다.

### X-I3 (Info) `NetBehaviour`가 알림 5개를 늘 구독한다
- `Core/NetBehaviour.cs:11~18`. 24개 하위 클래스 대부분이 1~2개만 재정의한다. 성능 문제는 아니다(이벤트 호출 수가 적음). 필요하면 재정의한 것만 구독하도록 바꿀 수 있다.

---

## 7. 권장 조치 우선순위

| 순위 | 조치 | 대상 | 기대 효과 | 위험 |
|---|---|---|---|---|
| 1 | Photon 전용 게임 코드를 `NET_PHOTON` 어셈블리로 옮기고 게임 어셈블리의 PUN 참조 제거 | X-01, X-05 | Steam 출시 빌드에서 Photon SDK 제거, 의존성 역전 완성 | 로비 화면 흐름. 개발 빌드(두 방식)·출시 정의 둘 다 컴파일과 Play Mode 확인 필요 |
| 2 | 정책 기본값을 닫힘으로 | X-02 | 보안 기본값 정상화 | 매우 낮음(한 줄) |
| 3 | `EscapeAuthority` 요청 처리기 표 + 도구 전략 분리 | X-03 | 새 아이템·요청 추가가 파일 추가로 끝남 | 높음 — 방장 교체(`Adopt`)·쿨타임 이어받기 회귀. 요청별 시험을 먼저 늘리고 한 번에 몇 개씩 옮긴다 |
| 4 | `EscapeState` 읽기 전용 보기 | X-04 | 화면 코드의 잘못된 쓰기를 컴파일러가 막음 | 중간 — 참조처 많음. 형식은 그대로 두고 접근만 좁힘 |
| 5 | 자주 쓰는 RPC를 형식 있는 메시지로 | X-07 | 박싱 제거·형 변환 오류를 컴파일 때 잡음 | 중간 — 잡기 흐름. 기존 시험 + 두 창 시험 |
| 6 | 캐릭터 계약 보강 | X-06 | 다운캐스트 제거 | 낮음 |
| 7 | 패킷 버퍼 풀 | X-10 | GC 감소 | 낮음. 프로파일러로 전후 비교 |
| 8 | 주석 처리된 옛 코드 정리, 새 코드 네임스페이스·중립 이름 | X-08, X-09, X-11 | 가독성·충돌 예방 | 낮음 |

`Claude.md` 네트워크 규칙에 따라 기존 코드는 이 보고서 때문에 바꾸지 않는다. 위 조치는 지시가 있을 때 계획을 먼저 보여 드리고 진행한다.

---

## 8. 검증하지 못한 것

| 항목 | 이유 | 확인 방법 |
|---|---|---|
| EditMode 시험 717개 실행 | 이번 조사는 정적 분석만 함 | Unity MCP(`tools/mcp.py`)로 Test Runner 실행, 특히 `NetLayerTests`·`RoomSyncTests`·`LobbyRulesTests`·`Request1127Part*Tests` |
| Play Mode·Console | 같음 | 세 방식(`-net photon/steam/local`)으로 방 만들기 → 대기실 → 맵 한 판 |
| Steam 실기(두 PC 이상) | 사용자 환경 필요 | X-I1 절차 |
| 출시 정의(`NET_STEAM`만) 빌드에 Photon SDK가 실제로 들어가는지 | 빌드를 하지 않음 | 출시 정의로 플레이어 빌드 후 `Managed/` 폴더에서 `PhotonUnityNetworking.dll` 확인(X-01 근거 보강) |
| X-10 GC 할당량 | 프로파일러 미실행 | 8명(또는 AI 포함) 판에서 `GC.Alloc` 측정 |
| 씬·프리팹 안의 참조(인스펙터 배치) | 11차에서 검사, 이번에는 안 함 | 11차 방법 재사용 |

---

## 부록 A. 이번 조사 수치

| 항목 | 값 |
|---|---|
| 런타임 C# 파일 / 줄 | 476 / 약 57,650 |
| 클래스 / sealed / static / abstract | 604 / 198 / 165 / 21 |
| 인터페이스 / 구조체 / 열거형 | 77 / 100 / 83 |
| `override` / `virtual` / 추상 멤버 | 281 / 35 / 52 |
| 기반 형식 상위 | `MonoBehaviour` 175 · `NetBehaviour` 24 · `ScriptableObject` 21 · `IInteractionLabel` 9 · `IHoldInteractable` 7 · `IMessageHandler` 6 · `PortalStageBase` 5 |
| 도메인별 인터페이스 수 | `Escape` 31 · `Net` 14 · `Core` 12 · `Interaction` 6 · `Lobby` 6 · `Monster` 4 · `Unit` 2 · `UI` 1 |
| 공개 가변 필드 / 정적 가변 필드 / `Instance` 싱글톤 | 506 / 293 / 26 |
| 타입 검사(`is`·`as`) 줄 | 96 |
| `Find*` 호출 | `FindFirstObjectByType` 11 · `FindObjectsByType` 11 · `FindAnyObjectByType` 2 · `GameObject.Find` 1 |
| Photon 직접 사용(주석 제외) | 8개 파일(+ `PhotonVoiceService`) |
| `Net.` 감싸는 층을 쓰는 게임 파일 | 112 |
| `.ActorNumber` 사용 줄(주석 제외) | 138 |
| `NetRpc.To*` 호출 / 게임 쪽 `INetMessage` 구현 | 14 / 3 |
| 주석 처리된 옛 코드 모양 줄 / `// using Photon` 남은 파일 | 약 1,126 / 99 |
| 시험 파일 / 시험 수 | 146 / 717 |
