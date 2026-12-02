# 조사 보고서: TagOfChaos 13차 — 구조 정리(AgentPlan 0~7단계) 뒤 전체 동작 · Photon ↔ Steam 스위치 · 객체지향 4특성 · 하네스/에이전트 운영 (2026-12-02)

> 기준 커밋: `feature/gameplay-overhaul` `96aa0069`(PR #2, 병합 전).
> 이전 판인 12차(2026-12-01, 구조 정리 전)는 `Plan.md/archive/research.12.md`에 그대로 옮겨 두었다.
> 이번 조사는 **조사 전용**이었다. 코드·설정·하네스는 바꾸지 않았고, 이 문서와 12차 보관만 새로 썼다.
> 표기 규칙은 다음과 같다.
> - **[확인]**: 메인 세션이 코드나 실행으로 직접 확인한 것.
> - **[보고]**: 조사 담당자가 코드를 읽고 보고한 것으로, 메인 세션이 다시 확인하지 않았다.
> - **[가설]**: 근거가 부족한 것.

---

## 0. 한눈에 보는 결론

| 항목 | 12차(구조 정리 전) | 13차(지금) |
|---|---|---|
| 런타임 C#(`02. Scripts`) | 476개 · 약 57,650줄 | **544개 · 60,144줄** |
| 클래스 / `sealed` / `static` / `abstract` | 604 / 198 / 165 / 21 | 675 / **257** / 175 / 23 |
| 인터페이스 / 구조체 / 열거형 | 77 / 100 / 83 | **93** / 101 / 83 |
| 게임 어셈블리의 Photon 참조 | PUN·Voice 직접 참조 | **0**(`TagOfChaos.Scripts.asmdef` → `TagOfChaos.Net`만) |
| `EscapeAuthority` | 2,360줄, 요청 `switch` 33갈래 | **1,588줄**, 처리기 표 31종 |
| `ToolKind` 비교 | 약 100곳 | **22곳**(그중 옮길 것 3곳 — 3.3) |
| 탈출 모드 밖의 `EscapeManager.Instance` | 36 | **4**(조립 자리 2 · 개발 도구 2) |
| 시험 | 717개 | **897개**(EditMode 895 통과 · 기존 실패 2, 2026-12-02 `50d8f7df`) |
| 12차 발견 11건 | — | 해소 4 · 부분 해소 4 · 그대로 3(7장) |
| 13차 새 발견(Info 제외) | — | **18건 — High 0 · Medium 9 · Low 9**(6장) |
| 하네스 발견 | — | **확인된 문제 9건**, 개선 권장 12건(8장) |

**한 줄 결론**
- **경계는 이제 코드가 지킨다.**
  - 요청별 처리기, 도구 전략, 상태 보기·쓰기 창구, `IEscapeSession`, Photon 전용 어셈블리, 캐릭터 계약이 모두 들어갔다.
  - 지킴 시험(`AgentBoundaryTests`)과 `pr_checks.py`가 이 경계를 고정한다.
  - 객체지향 점수는 게임 쪽이 크게 올랐다(5장).
- **남은 큰 구조 문제는 세 가지다.**
  1. `EscapeAuthority`에 아이템 도메인 약 350줄과 사람별 표가 남아 있다.
  2. 처리기 13개가 `IEscapeHost`를 거치지 않고 구체 `EscapeAuthority`를 들고 있다.
  3. `HideOrSeekPlayer`·`MonsterController`·`EscapeManager`·`GiantBrain`이 아직 다중 책임 클래스다.
- **스위치 쪽 가장 큰 위험은 "출시 설정"이다.** 코드 구조는 건전하다. 하지만 출시 정의에서 `NET_PHOTON`을 빼는 장치가 없고, `-net` 실행 옵션이 출시 빌드에서도 우선하며, AppId 480이면 Steam 재시작 검사를 건너뛴다(Y-01·Y-02, [확인]).
- **하네스는 "검증·리뷰를 LLM이 하는 비용"과 "LLM 판정 Stop 훅의 오탐"이 가장 큰 낭비다.**
  - `unity-verifier`는 스크립트 한 줄을 돌리는 데 실측 약 67k 토큰을 썼다.
  - 한국어 Stop 훅은 이번 세션에서 한국어 답변을 여러 번 다시 쓰게 했다(8.2 H-01·H-02).

**객체지향 4특성(5점 만점, 12차 → 13차)**

| 특성 | `Net/` | 게임 코드 | 근거(5장) |
|---|:---:|:---:|---|
| 추상화 | 5 → 5 | 3.5 → **4** | `IEscapeRequestHandler`·`IToolBehavior`·`IEscapeStateView`·`IEscapeSession`·`IProjectileLanding`. 남은 것: 처리기의 구체 `EscapeAuthority` 의존, 로컬 쿠키 찾기 다운캐스트 7곳 |
| 캡슐화 | 4.5 → 4.5 | 2.5 → **3.5** | 상태 목록 `internal` + Writer. 남은 것: `EscapeAuthority.State`·`EscapeManager.State`가 public 구체형, 같은 어셈블리라 `internal`은 시험으로만 지킴, 정적 상태(`GrabKillAuthority` 등) |
| 상속 | 5 → 5 | 4 → **4.5** | 템플릿 부모 1단(`EscapeRequestHandler`·`ToolBehavior`), 처리기 전부 `sealed` |
| 다형성 | 4.5 → 4.5 | 3 → **4** | 요청·도구 `switch`가 사라짐. 남은 것: `EscapeAuthority.Tick`의 `if` 덩어리, `IToolBehavior` 플래그 약 20개, `NetRpc`의 `object[]` |

**가장 먼저 볼 것 5가지**
1. **Y-01·Y-02(Medium, 출시 위험)**: 출시 정의 강제 장치가 없다. `-net photon`이 출시 빌드에서도 먹힌다. AppId 480이면 Steam 재시작 검사를 건너뛴다. 출시 직전에 반드시 정리해야 한다.
2. **Y-03(Medium, 보안)**: `ReplicatedState`가 쓰기 정책이 없으면 모든 쓰기를 허용한다(12차 X-02 그대로, [확인]).
3. **Y-05(Medium, 방장 교체)**: 잡기 간격 기록(`GrabKillAuthority`의 정적 필드)과 탈출 처리기의 사람별 쿨타임 표를 새 방장이 이어받지 않는다.
4. **Y-07(Medium, 성능)**: `EscapeAuthority.Commit`이 커밋마다 `Encode` 두 번과 `Decode` 한 번을 하고, 방장 화면은 같은 상태로 `RefreshViews`를 두 번 돈다([확인]).
5. **H-01·H-03(하네스)**: 검증 담당과 Stop 훅에 LLM을 쓰지 말고 스크립트로 바꾼다. 같은 품질에 토큰을 크게 줄인다(8장).

---

## 1. 조사 범위와 방법

### 1.1 분담(파일 겹침 없음)

| 담당 | 모델 | 범위 | 실측 토큰 |
|---|---|---|---:|
| 메인 세션 | — | 전체 수치, 하네스(`.claude/**`·`tools/*.py`·`.github/workflows/*`), 결과 통합, 핵심 주장 재확인 | — |
| `net-specialist` | Sonnet | `Net/**`·`PhotonOnly/**`·`Core/Net*`·`Room*`·`Authority*`·로비 접속·`Dev/`·정의 기호 | 94,725 |
| `escape-core` | Sonnet | `EscapeAuthority`·`EscapeState(View)`·`EscapeManager`·`EscapeNet`·`IEscapeSession`·`Requests/Core` | 74,498 |
| `escape-items` | Sonnet | `Tools/`·`Requests/Items`·`Projectile/`·`DecoyAI/`·`ToolUser`·`ToolHitReceiver`·`ItemDropper` | 70,770 |
| `monster-specialist` | Sonnet | `Monster/**`·`Escape/Giant/**` | 75,835 |
| `player-specialist` | Sonnet | `Unit/`·`Camera/`·`Interaction/`·`GameManager/`·`Core/` 공용 | 60,189 |
| `ui-audio-specialist` | Sonnet | `UI/`·`Lobby/` 화면·`Audio/`·`Cinematic/`, 맵(`Environment/`·`Editor/Maps`)은 규모만 | 63,403 |

- **재사용**
  - 12차 보고서 4·6장과 `Plan.md/AgentPlan.md` 10.6·10.7을 담당자에게 "이미 아는 것"으로 넘겼다. 담당자는 다시 조사하지 않고 현재 상태만 확인했다.
  - 바로 앞의 구조 정리 세션에서 얻은 맥락도 재사용했다. 실측 토큰, Play Mode 관찰, 리뷰 결과가 여기에 해당한다.
- **메인 세션이 다시 확인한 주장**
  - `Commit` 이중 직렬화
  - 처리기 13개의 구체 `EscapeAuthority` 의존
  - `ForgetPlayer` 호출처 0
  - `ReplicatedState` 정책 없음 = 허용
  - AppId 480 건너뜀
  - `-net` 우선순위
  - `fallRespawnHeight = -100`

### 1.2 읽지 않은 것
- `프로젝트 리소스/`, 외부 패키지(Photon·Steamworks.NET·TMP) 내부, 아트·셰이더·씬/프리팹 YAML(인스펙터 배선)
- `Editor/Maps` 맵 빌더 본문(약 16.4k줄): 규모와 역할만 봤다.
- `EscapeState.Encode/Decode` 본문, `PhotonBackend`·`PhotonState`·`SteamBackend` 로비 세부, `NetSpawner`, `ResultScreenController`·`SpectatorController`·`GiantPresenter`·`DestructionPresenter` 본문 — 10장 참고

### 1.3 방식의 한계
- 이번 조사는 정적 분석과 정독이다.
- 다만 실행 근거로 같은 날의 Unity 검증과 Play Mode 결과를 함께 쓴다.
  - Unity 검증: `50d8f7df`, EditMode 897개 중 895 통과
  - Play Mode: CandyForest 오프라인 쿠키·괴물 판
- 두 대 이상 멀티, Steam 실기, 프로파일러 측정은 하지 않았다.

---

## 2. 프로젝트 구성

### 2.1 저장소와 Unity 프로젝트
- 저장소 루트는 기획·리소스·하네스이고, Unity 프로젝트는 `TagOfChaos/`다(`Claude.md`). Unity 6000.0.58f2.
- 계획 문서는 `Plan.md/`에 있다. 가장 큰 `Request1009Plan.md`는 **2.06MB**이고, 코드 주석의 `§번호`가 이 문서를 가리킨다(8.2 H-07).

### 2.2 어셈블리와 의존 방향 [확인]
```
TagOfChaos.Scripts (게임 전부, 544파일)  ──▶ TagOfChaos.Net (Net/Core, 참조 없음)
TagOfChaos.Net.Photon  [NET_PHOTON] ──▶ Net + PUN·Realtime
TagOfChaos.Net.Steam   [NET_STEAM]  ──▶ Net + Steamworks.NET
TagOfChaos.Photon (PhotonOnly) [NET_PHOTON] ──▶ Scripts + Net + PUN·Realtime·Voice  (게임은 이 어셈블리를 모른다)
TagOfChaos.Editor / TagOfChaos.EditorTests ──▶ 위 전부 + Photon(조건 없이 — Y-15)
```
- 게임 어셈블리에서 Photon 이름이 남은 곳은 `Net/Core/NetTypes.cs`의 모드 이름 상수와 주석뿐이다.
- 시험·에디터 어셈블리만 `EscapeState` 목록에 접근한다. `02. Scripts/AssemblyInfo.cs`가 `InternalsVisibleTo`로 이 둘에만 열어 준다.

### 2.3 폴더 규모(런타임 줄 수)
`Escape` 29,958 · `Net` 5,371 · `Core` 5,216 · `Monster` 3,921 · `Audio` 2,942 · `Lobby` 2,844 · `Unit` 2,663 · `UI` 2,040 · `Environment` 1,409 · `Camera` 1,344 · `Dev` 755 · `GameManager` 748 · `PhotonOnly` 491 · `Interaction` 369 · `Cinematic` 65.

큰 파일(700줄 이상):
- `EscapeAuthority` 1,588
- `EscapeManager` 963
- `SteamBackend` 850(그중 주석 처리된 옛 코드 약 396줄 [보고])
- `HideOrSeekPlayer` 846
- `MonsterController` 808
- `GiantBrain` 712

### 2.4 담당자별 양(`tools/owners.py --report`)
| 담당자 | 파일 | 줄 | 비율 |
|---|---:|---:|---:|
| `map-specialist` | 97 | 21,438 | 20.8% |
| (시험 `tests`) | 77 | 15,181 | 14.8% |
| `escape-core` | 95 | 15,144 | 14.7% |
| `escape-items` | 121 | 12,359 | 12.0% |
| `ui-audio-specialist` | 88 | 11,051 | 10.7% |
| `net-specialist` | 104 | 10,902 | 10.6% |
| `monster-specialist` | 76 | 9,465 | 9.2% |
| `player-specialist` | 73 | 7,298 | 7.1% |

---

## 3. 게임이 동작하는 방식

### 3.1 씬·판 단계·스폰 [보고: player]
- **판 단계**: `Core/GamePhaseState.Current`는 `RoomState`의 `PrepareEndTime`·`GameResult`·`TimeAttackEndTime`을 순수 함수 `Evaluate`로 해석한다. 단계는 Lobby → Prepare → Hunt → TimeAttack → Result다.
- **스폰**: `GameManager/PlayerSpawner.SpawnWhenInRoom` → `SpawnLocalPlayer`. 이미 괴물이면 건너뛴다(`IsAlreadyMonster`). 자리는 `QuadrantSpawnPoint`가 고르고, 생성은 `NetEntities.Spawn`이 한다.
- **방 나가기**: `EscMenu` → `ConfirmDialog` → `RoomExitController.OnClickBackBtn`(`Net.Lobby.LeaveRoom`) → `OnLeftRoom`에서 로비 씬 로드.

### 3.2 탈출 판 흐름(요청 → 방장 판정 → 공유 상태 → 모든 화면) [보고: escape-core, 핵심은 확인]
1. **로컬 요청**: `EscapeManager.Request` → `Send`.
   - 방장이면 `HandleAsMaster`가 처리한다. 이어받기 유예 중이면 `deferred`에 쌓는다.
   - 방장이 아니면 `Seq`를 붙여 `outbox`에 넣고 `NetEvents.ToHost`로 보낸다. `TickOutbox`가 재전송한다.
2. **방장 수신**: `ReceiveRequest`가 `RequestAck`를 보내고, `RequestSeqWindow`로 중복을 거른 뒤 `HandleAsMaster`로 넘긴다.
3. **`EscapeAuthority.Handle`**: 앞단 검사 → 처리기 → 커밋 순서다.
   - 앞단 검사: `State == null` → `ActionsAllowed`(결과 뒤 무시) → `IsSuspect && NeedsTrustedPosition`
   - 처리기 표에서 꺼낸 처리기의 `EscapeRequestHandler.Handle`(non-virtual)이 `RequiresActiveEscaper` → `Validate` → `Apply`를 순서대로 부른다.
   - 처리기는 `Host.View`로 읽고 `Writer`로 쓴다. 성공하면 `Commit()`.
4. **`Commit`**(`EscapeAuthority.cs:1571`) [확인]: `BumpRevision` → `AuthorityProps.SetRoom(EscapeState, State.Encode())` → `manager.ApplyLocalState(State.Clone())`. 여기서 `Clone() => Decode(Encode())`다.
5. **모든 화면**: `OnRoomStateChanged`가 `EscapeState.Decode`(`FormatVersion` 15)를 거쳐 `ApplyLocalState`를 부른다. 방장은 옛 `Revision`을 무시한다(F-18). 그 뒤 `RefreshViews`와 `StateChanged`가 이어진다.
6. **방장 틱**: `EscapeManager.Update` → `authority.Tick`. 수리·무지개 상자·폭탄·마차·대포·껌·워프·AI를 돌리고, 바뀐 게 있으면 `Commit`한다.
7. **방장 교체**: `OnMasterClientSwitched` → `AdoptDelay` 동안 요청을 `deferred`에 모은다 → `FinishAdopt` → `ReadStateFromRoom` → `authority.Adopt`.
   - 이어받는 것: 상태 사본, `launchRequested`, `witchTimerRequested`
   - 이어받지 않는 것: 사람별 표(Y-05)
8. **늦게 들어온 사람**: `OnJoinedRoom` → `ReadStateFromRoom`. 방 속성의 `EscapeState` 바이트가 곧 스냅숏이다.

### 3.3 아이템·도구·투척 [보고: escape-items]
- **클릭 도구**
  - 경로: `ToolUser.Use` → `IToolBehavior.BeginUse` → (요청) `ToolUseHandler.Apply` → `ToolBehavior.TryUse` → `Host.StartToolCooldown`·`Writer.SetItem` → `NetEvents.ToAll(ToolHit)` → 모든 화면의 `ToolHitReceiver.Handle` → `behavior.PlayShot/PlayHit`
- **던지기**
  - 던진 사람: `ProjectileSystem.Throw`(`:69`)가 예측 투사체(`Id` 0, `LocalKey`)를 바로 띄우고 `EscapeManager.RequestThrow`(`Stamp`, `Targets[0] = localKey`)를 보낸다.
  - 방장 검증: `ThrowHandler.Apply`(`:24`)가 보유, `Charges`, 쿨타임(`GrabIntervalClock`), 손 위치(`ThrowOriginOk` + `PositionHistory`), 속도 상한을 검사한다.
  - 승인: `AuthorizeSpawn`이 `ProjectileSpawn`을 모두에게 보낸다. 거절: `ThrowRejected` → `OnThrowRejected`가 예측체를 지우고 쿨타임을 돌려준다.
  - 각 화면: `OnSpawn`에서 예측체를 방장 값으로 다시 `Launch`한다.
  - 진행: 모든 화면이 공용 시계로 `BallisticSim.Advance`를 돈다. 판정은 방장(`Id != 0`)만 한다(`Conclude`).
- **도구 전략**: 15종(`Escape/Tools/`). 남은 `ToolKind` 비교 22곳의 분류:
  - 정당(데이터·전용 처리기·연출): `HeldItemPresenter:131`, `NoiseBombPresenter:25`, `BazookaSkill:54,60`, `DismantleHandler:38`, `DismantleBeginHandler:34`, `GlideOpenHandler:18`, `HatFlyHandler:21`, `ColaCannonBehavior:31`, `QuadrantBuilding:235`, `OfflineModeBootstrap:274`
  - **전략으로 옮길 것**: `ToolFx.cs:19-21`(색·크기·수명), `EscapeVisuals.cs:22-23`(임시 도형, 우선순위 낮음), `EscapeAuthority.cs:1291`(`Kind == WaterBalloon`, 이미 있는 `Behavior.TrapsInBubble`로 대체 가능)
- **AI(`DecoyAI/`)**
  - 경로 계산은 방장만 하고 `DecoyRoute`만 공유한다. 프레임당 `PathBudget`으로 `NavMesh.CalculatePath`를 제한한다.
  - 방장 교체 때는 `AdoptRoutes`로 이어받는다. 구조는 적절하다.

### 3.4 괴물 [보고: monster]
- **조작**: `MonsterController.FixedUpdate`가 WarpHeld → Slam → 돌진 → 돌진 준비 → 일반 이동 순서로 처리한다. 속도는 `MonsterModifiers.Speed`(`IMonsterModifier` 목록)가 정한다.
- **돌진**
  - 로컬: `FixedUpdateDash` → `TryStopBeforeCookieOnDashPath` → `grabKillTrigger.TryCatchOnContact`
  - 예고: `NetRpc` `OpDashIntent/Started/End`로 보낸다. 받는 쪽은 `MonsterDashLedger.Record`에 기록하고, 원격 화면은 `TickRemoteDash`로 그린다.
- **잡기 판정**
  - `GrabKillAuthority.TryConfirm`은 방장만 돈다.
  - 순서: `GrabPreconditions` → `Judge`. `Judge`는 괴물이 본 시각(`GrabClaim.SeenStamp`)으로 `PositionHistory`를 되감고, 시계 차이는 `SkewCorrectedClock`으로 지운다.
  - 구르는 중이면 거절한다. 확정하면 `AuthorityProps`로 HitCount·DeathCause·CatchCount를 쓴다.
- **배정·방장 정책**
  - `MonsterAssignmentAuthority`가 가마솥 근처인지와 인원을 확인하고 `NetKeys.MonsterActorNumbers`를 쓴다.
  - `MasterClientPolicy`(`EarliestNonMonsterHostPolicy`)가 방장을 정한다. Photon은 `HostReclaim`으로 되찾고, Steam은 `ClaimHost`를 쓴다.
- **규칙**: `GameRuleController.Update`(방장만, 한 판에 한 번)가 탈출 판이면 `EscapeRules`(순수 계산)로 판정한다.
- **거대 괴물**
  - `GiantBrain.Update`는 방장만 돈다. 상태는 방 속성 `NetKeys.Giant` 하나다.
  - 방장이 바뀌면 `GiantRules.AdoptJudgedStomp`로 이미 판정한 밟기를 건너뛴다.
  - 생각 주기는 0.25초이고, 경로는 `BuildRoute`·경사로가 만든다.

### 3.5 플레이어 [보고: player]
- **`HideOrSeekPlayer`**
  - `Awake`(435)에서 협력 객체를 조립한다(`AddComponent` 8개).
  - `Update`(539)는 입력·스태미나·원격 보간을, `FixedUpdate`(610)는 `Move`(776)를 맡는다.
  - 입력은 `Check*Input` 4종이 처리한다.
- **들기·잡기**: `PlayerGrabController`, `PlayerCarryFollower`, `CarriedBodyPresenter`가 맡는다. RPC 수신(`OnGrabbedByOwner`·`TickStruggle` 등)은 `HideOrSeekPlayer` 207~434줄에 있다.
- **상호작용**: `IInteractable` 계약과 보조 인터페이스 4종, `InteractableRegistry`, `CharacterInteractor`(`IGameCharacter.CanInteract`)가 있다.
- **추락 보호**: `FallGuard.FixedUpdate`가 `FallRespawnHeight`(설정값 −100, `Resources/GameSettings.asset:58`) 아래면 되돌린다. 하늘 추락 맵이면 `FellFromSky` 요청으로 부서짐을 판정한다.

### 3.6 UI·소리·연출·맵 [보고: ui-audio]
- **로비 화면**
  - `LobbyController`(463줄, 방 목록·지역)와 `GameLobbyController`(437줄, 대기실)가 있다.
  - 쓰기는 권한 클래스(`GameStartAuthority`·`LobbyKick`·`RoomSettingsAuthority`)로만 한다. 예외는 방장 강퇴 때의 `ForceDisconnect` 직접 호출(`GameLobbyController:274`)이다.
- **소리**
  - `GameAudio`는 정적 퍼사드다. 뒤에 `AudioRuntime`(DontDestroyOnLoad, 3D 24칸·2D 8칸 풀)이 있다.
  - `MusicRules`가 순수 함수로 곡을 고르고, `EscapeAudioPresenter`는 상태 차이로 소리를 낸다. 방장 코드는 소리를 내지 않는다.
- **맵**
  - 맵 빌더(`Editor/Maps`, 약 16.4k줄)가 씬을 만든다. 큰 것은 `HeavenOfBakeryMapBuilder` 1,682줄 등이다.
  - 런타임: `InteractableDoor`(방장이 확정, `DoorStateRequest`), 놀이기구(`VikingRide`·`Coaster*`), `MapLayoutRandomizer`, `RuntimeNavMeshBaker`(판 시작 때 비동기 NavMesh).

---

## 4. 네트워크 감싸는 층과 Photon ↔ Steam 스위치 [보고: net, 핵심은 확인]

### 4.1 무엇이 언제 골라지나(`Net/Core/NetBackendFactory.cs`)
1. 실행 옵션 `-net photon|steam|local`(`ReadArg`) — **가장 먼저**, 출시 빌드도 같다([확인] `ResolveMode` `:88~99`)
2. EditorPrefs `TagOfChaos.NetMode`(`Editor/Net/NetModeMenu.cs`)
3. `BuildDefault`: `NET_STEAM`이고 에디터·개발 빌드가 아니면 Steam, 아니면 `NET_PHOTON`이면 Photon, 아니면 Local
4. 실패하면 빌드 기본값으로, 그것도 실패하면 Local로 물러난다.

- **등록**: 백엔드 어셈블리가 스스로 `NetBackendRegistry.Register`를 부른다(`PhotonBackendRegistration`·`SteamBackendRegistration`, SubsystemRegistration·`InitializeOnLoadMethod`). 팩토리에는 방식별 `#if`가 `BuildDefault`에만 있다.
- **Photon 전용 게임 기능**: 계약 4개(`RegionServices`·`OfflineRooms`·`NetDiagnostics`·`RoomPropertyGuard`/`IRoomWriterCheck`)를 `PhotonOnly/PhotonServicesRegistration`이 채운다. 어셈블리가 빠지면 빈 구현이 남는다. 음성은 `NetVoiceRegistry`가 맡는다.

### 4.2 계층과 흐름
- **인터페이스**: `INetBackend` = `INetSession` + `INetClock` + `INetMessenger` + `ILobbyService` + `IDisposable`, 거기에 `State`(`INetState`)·`Scenes`(`ISceneSync`).
- **공통 부모**: `NetBackendBase`(템플릿 메서드: `SendRaw`·`PollRaw` abstract, `CreateState`·`CreateSceneSync` virtual).
- **공유 상태**(`ReplicatedState`)
  - 방장이 `StateDelta`를 보낸다(byte[]는 `BlobPatch`로 차이만).
  - 클라이언트는 `StateWriteRequest`를 보내고, 방장이 `IStateWritePolicy`(`NetKeysWritePolicy`)로 거른다.
  - 받는 쪽은 `FromHost`만 받는다. 판 번호에 빈 칸이 있으면 `RequestSnapshot`을 보낸다.
- **방장 이전**
  - Steam·Local: `HostMigration`이 처리한다. 각자 `Revision`을 `Report`하고, 새 방장이 0.5초 동안 모은 뒤 최신 사본을 `Pull`/`Push`한다(`AdoptSnapshot` → `Announce`).
  - Photon: 서버가 정하고, `ClaimHost`로 되찾는다.
  - 게임 쪽은 `AuthorityLedger`와 `MasterRequestResend`로 받는다.
- **시계**: Steam·Local은 `HostClock`(Ping, RTT 최소 표본, 틱당 5ms 슬루), Photon은 `PhotonNetwork.Time`·`ServerTimestamp`.
- **메시지**
  - 형식은 `[코드 1바이트][본문]`이고, `MessageRouter.Dispatch`가 처리기 예외를 따로 잡는다.
  - Photon: `RaiseEvent` 199, 보낸 사람은 서버가 찍는다.
  - Steam: `SteamNetworkingMessages`, 로비 멤버가 아니면 버린다(`SteamBackend.Accept` `:387~396`).
- **늦게 들어온 사람**: 방장이 `SendSnapshot(Only(player))`를 보내고, 입장자도 `RequestSnapshot`을 보낸다. 씬 로드 중 메시지는 `Holding`에 보류한다.

### 4.3 스위치 설계 판단
- **잘된 점**
  - 컴파일러가 지키는 경계다. 게임 asmdef에 Photon이 없다.
  - 방식 차이는 `NetCapabilities`로 묻는다.
  - 레지스트리로 `switch`를 없앴다.
  - Photon 전용 기능은 계약과 빈 구현으로 처리한다.
- **남은 구멍**
  - 출시 설정(Y-01·Y-02)
  - 정책 없음 = 허용(Y-03)
  - `ILobbyService`에 Photon식 개념(`ClaimHost`·`ForceDisconnect`·`IsOffline`)이 섞임(Y-16)
  - PUN 호환 이름(`ActorNumber` 144줄·`ViewID`·`OnMasterClientSwitched` 18곳)이 게임 전역에 남음(X-08)

---

## 5. 객체지향 4특성 상세 평가

### 5.1 추상화
- **잘됨**
  - `IEscapeRequestHandler`(요청), `IToolBehavior`(도구), `IProjectileLanding`(투사체 ↔ 도구)
  - `IEscapeStateView`(읽기), `IEscapeSession`(탈출 모드 밖), `IGameCharacter`(+ `IsBroken`·`IsDodgeInvulnerable`)
  - `IMonsterModifier`, `IHostPolicy`, `ISenderClock`, `IInteractable`, `ILobbyTool`·`ILobbyNotice`·`INoticeOutput`, `IRegionService`
  - 순수 규칙 클래스(`*Rules`, `GamePhaseState.Evaluate`, `MusicRules`)
- **남음**
  - `Requests/` 13개 파일이 `EscapeAuthority authority`를 직접 든다([확인]). 예: `RocketInsertHandler`가 `authority.FindRocketSlotFor`를 부른다. 계약(`IEscapeHost`)을 우회한다.
  - 로컬 쿠키 찾기 패턴 `c is HideOrSeekPlayer cookie && cookie.IsMine && IsAlive`가 7곳에 복붙되어 있다(`StaminaHud:49`·`FallWarningHud:76`·`PumpkinCarriageView:136`·`ColaCannonView:176`·`SkyCannonView:278`·`CarryStruggleHud:60`·`SpeedBoostHud:47`).
  - `IEscapeHost`가 약 40개 멤버로 넓다. 인터페이스 분리 원칙이 약하다.

### 5.2 캡슐화
- **잘됨**
  - `EscapeState` 목록 16개 `internal`, 쓰기는 `EscapeStateWriter`만(지킴 시험)
  - 처리기의 사람별 표는 처리기 안 private
  - `ReplicatedState` 저장소 private, `Net.Replace`·`Tick` internal
- **남음**
  - `EscapeAuthority.State`·`EscapeManager.State`가 public 구체 `EscapeState`다.
  - `Revision`·`ChestResets`·`ChestReset8Done`이 public 가변 필드다. 중첩 구조체 필드도 public이다(`A`/`B` 이름 그대로).
  - `internal`은 같은 어셈블리 안에서는 보호가 아니다. 보호는 지킴 시험뿐이고, 줄 단위 검사의 한계도 있다.
  - 정적 상태: `GrabKillAuthority`의 `interval`·`catches`·`confirmedVictims`, `CharacterRegistry`·`InteractableRegistry` 정적 목록, `EscMenu.Instance`, `AudioRuntime.Instance`
  - `EscapeAuthority.Commit`이 public이다.

### 5.3 상속
- 템플릿 부모 1단을 쓴다: `EscapeRequestHandler.Handle`(non-virtual, 자격 → 검증 → 적용), `ToolBehavior`, `NetBackendBase`, `LobbyToolBase`·`LobbyNoticeBase`.
- 처리기·`EscapeAuthority`·`EscapeState`·`EscapeManagerSession`은 `sealed`다. 컴포지션 중심이라 상속 남용은 없다.
- 남은 것: `NetBehaviour`가 알림 5개를 늘 구독한다(X-I3).

### 5.4 다형성
- **잘됨**
  - 요청 분기는 등록 표와 가상 호출로 바뀌었다.
  - `ToolUseHandler`·`ProjectileSystem.Conclude`·`ToolHitReceiver`는 종류 분기 없이 `Behavior.X`를 부른다.
  - 백엔드·`INetState`·`IVoiceService`·`IStateWritePolicy`가 같은 자리에서 갈린다.
  - `EscapeSessions`는 Null Object다.
- **남음**
  - `EscapeAuthority.Tick`의 `if` 덩어리(주기 작업 목록 후보)
  - `IToolBehavior`의 속성 약 20개(플래그 덩어리 — 능력 인터페이스로 나눌 후보)
  - `NetRpc`의 `object[]` 인자(X-07)
  - `VoiceChat.cs:61`의 `Net.Mode` 문자열 키

---

## 6. 확인된 문제(13차 새 발견)

| 번호 | 심각도 | 분류 | 요약 | 근거 |
|---|---|---|---|---|
| Y-01 | Medium | 스위치·출시 | 출시 빌드에서도 `-net` 실행 옵션이 방식을 정한다. 출시 정의에서 `NET_PHOTON`을 빼는 장치(빌드 스크립트·검사)가 없고, Standalone 정의에 `NET_PHOTON`과 `NET_STEAM`이 함께 있다 | [확인] `NetBackendFactory.ResolveMode`(`:88~99`), [보고] `ProjectSettings.asset:675` |
| Y-02 | Medium | 스위치·출시 | `SteamBackend.AppId == 480`이면 `RestartAppIfNecessary`를 건너뛴다. 출시 때 바꾸는 것을 잊으면 Spacewar로 뜨고 보호가 꺼진다 | [확인] `SteamBackendRegistration.cs:24`, `SteamBackend.cs:20` |
| Y-03 | Medium | 보안 | 쓰기 정책이 없으면 모든 쓰기를 허용한다. 정책은 BeforeSceneLoad에 한 번만 꽂히고, 런타임 `Replace`로 백엔드를 바꾸면 빠진다(12차 X-02) | [확인] `ReplicatedState.cs:323~325`, [보고] `NetKeysWritePolicy.cs:21` |
| Y-04 | Medium | 방장 이전 | `HostMigration.OnMessage`가 `collecting` 전에 도착한 `Report`를 버린다. 새 방장이 `HostChanged`를 늦게 받으면 더 오래된 자기 사본으로 확정할 수 있다 | [보고] `HostMigration.cs:92~96`, [가설] 재현 안 함 |
| Y-05 | Medium | 방장 교체 | 판정 기록을 새 방장이 이어받지 않는다. `GrabKillAuthority`의 정적 `interval`·`catches`·`confirmedVictims`, 탈출 처리기의 사람별 쿨타임(`ThrowHandler`·`MonsterWarpHandler` 등)이 그렇다. 교체 직후 한 번 간격 검사를 통과하거나, 같은 피해자를 다시 확정할 수 있다 | [보고] `GrabKillAuthority.cs:20~32,66,99`, `EscapeAuthority.Adopt` |
| Y-06 | Medium | 계약 미연결 | `IPlayerScoped`·`ForgetPlayer`가 정의만 있고 호출처가 0이다. 나간 사람의 쿨타임 표가 판 내내 남는다. AgentPlan 10.1 0b에서 "원본과 같게 비우지 않는다"고 정한 결과지만, 계약이 죽은 채 남아 있다 | [확인] `EscapeAuthority.cs:749`, grep 결과 0 |
| Y-07 | Medium | 성능 | `Commit`마다 `Encode` 두 번과 `Decode` 한 번을 한다. 방장은 직접 반영 뒤 같은 Revision의 메아리로 `Decode`와 `RefreshViews`(`new bool[]`, 전체 순회)를 한 번 더 한다. 요청이 몰리면(`CageMash` 연타 등) 방장 CPU와 GC가 늘어난다 | [확인] `EscapeAuthority.cs:1571~1577`, `EscapeState.cs:593`, [보고] `EscapeManager.cs:395,405` |
| Y-08 | Medium | 설계 | 처리기 13개가 구체 `EscapeAuthority`를 직접 들고 있어 `IEscapeHost`를 우회한다. 처리기를 시험하거나 교체하기 어렵고, 경계를 고정하지 못한다 | [확인] `grep -rl "EscapeAuthority authority" Escape/Requests` = 13 |
| Y-09 | Medium | 단일 책임 | 다중 책임 클래스가 남았다. `EscapeAuthority`(아이템 도메인 약 350줄: 껌 `:817~886`·바주카 `:887~957`·하늘 대포 `:1227~1260`·AI 맞음 `:1272~1318`·개발 지급 `:1179~1226`), `EscapeManager`(책임 5가지), `HideOrSeekPlayer`(들림·버둥 207~434 등), `MonsterController`(약 9가지), `GiantBrain`(약 7가지), `GameLobbyController`(방장 이벤트 처리 + 화면) | [보고] 각 담당 |
| Y-10 | Low | 순간이동 | `MonsterWarpPresenter`가 `WarpRelease`할 때 괴물이 뚜껑 아래 깊이에 있으면 그대로 떨어진다. Play Mode에서 y −4.7까지 떨어진 뒤 스폰 자리로 돌아간 것을 관찰했다(AgentPlan 10.5 #3). 괴물 담당의 첫 가설("`FallGuard` 높이에 걸림")은 `fallRespawnHeight = -100`이라 맞지 않는다. 다른 후보는 `phase == Before` 동안 아무것도 걸지 않는 것과, `started`에 한 번 들어가면 다시 시도하지 않는 것이다 | [확인] Play Mode 관찰·설정값, [가설] 원인 |
| Y-11 | Low | 순간이동 | `MonsterController.RespawnToSpawnPoint`가 `WarpHeld`를 풀지 않는다. 붙잡힌 채 되돌려지면 `isKinematic`이 켜진 채 얼어붙을 수 있다 | [보고] `MonsterController.cs:466,725~740` |
| Y-12 | Low | 화면 | 대기실 방 설정 창의 지역 칸이 Steam·Local에서도 보인다. 바꿔도 아무 일이 없다(`ShouldMoveRegion`이 `current != null`). 로비 화면은 `HasRegions`로 정상으로 숨긴다 | [보고] `GameManager/RoomSettingsMenu.cs:17,42,59`, `LobbyController.cs:74` |
| Y-13 | Low | 예측 | 던지기 예측체와 방장 확정이 어긋날 수 있다. 예측 물풍선이 사람에게 닿아 멈췄는데 방장 판정은 빗나간 경우다 | [보고] `ProjectileSystem.cs:107`·`Step`, `ThrowHandler.cs:60~61` |
| Y-14 | Low | 성능 | 할당이 남아 있다: 메시지마다 `new byte[]`·`GCHandle`(X-10), 착지마다 `new List`·`ToArray`, `RocketTargets`의 `new int[0]`, `live.Find` 람다 캡처, `ToolFx`·`EscapeVisuals`의 `CreatePrimitive`/`Destroy`, `DecoyBrain.TryRoute`의 배열. 모두 이벤트 단위이고, 측정하지 않았다 | [보고] `NetBackendBase.cs:140`, `SteamBackend.cs:335,377`, `ProjectileSystem`, `DecoyBrain.cs:521~552` |
| Y-15 | Low | 빌드 | `TagOfChaos.EditorTests`·`TagOfChaos.Editor` asmdef가 Photon을 조건 없이 참조한다. `NET_PHOTON`이 없는 에디터 정의에서는 컴파일이 깨질 수 있다 | [보고] asmdef |
| Y-16 | Low | 추상화 | `ILobbyService`에 Photon식 개념(`ClaimHost`·`ForceDisconnect`·`IsOffline`)이 섞여 있다. 화면 코드가 `ForceDisconnect`를 직접 부르는 곳이 하나 있다 | [보고] `GameLobbyController.cs:274` |
| Y-17 | Low | 시험 설계 | 소스 문자열을 검사하는 시험이 리팩터링 때 깨진다(`Request1031Tests:301` `StringAssert.Contains("Stamina => …")`). 4단계에서 실제로 실패했다 | [확인] 2026-12-02 검증 기록 |
| Y-18 | Low | 가독성 | 주석 처리된 옛 코드가 남아 있다: `SteamBackend` 약 396줄, `GiantBrain:304~389` 약 90줄, `// using Photon` 180줄(12차 X-11 그대로). 코드에 Photon 시간 이름이 남은 틀린 주석도 있다(`EscapeAuthority.cs:1274`, `EscapeNet.cs:43,118`) | [확인] grep 수치, [보고] 줄 범위 |

**근거 불충분(문제로 세지 않음)**
- `EscapeManager.ApplyLocalState`는 `authority.State == null`일 때만 `Adopt`한다. 판을 초기화한 뒤에도 옛 상태가 남는다는 우려가 있었다. 하지만 방장 교체 경로(`FinishAdopt`)는 `Adopt`를 따로 부르므로 재현 경로를 찾지 못했다.
- 재접속한 사람이 이전 쿨타임을 물려받는지는 `ActorNumber` 재사용 여부를 확인하지 못했다.
- `DecoyBrain.SyncAgents`가 O(n²)인지는 `DecoyIndex` 구현을 확인하지 못했다.

---

## 7. 12차 발견의 현재 상태

| 번호 | 12차 요약 | 13차 상태 | 근거 |
|---|---|---|---|
| X-01 | 게임 어셈블리가 PUN·Voice 직접 참조 | **해소** | `TagOfChaos.Scripts.asmdef` → `TagOfChaos.Net`만, `PhotonOnly/`(`TagOfChaos.Photon`), `NetLayerTests.PhotonAllowed` 빈 표 |
| X-02 | 정책 없음 = 모두 허용 | **그대로** → Y-03 | `ReplicatedState.cs:323~325` |
| X-03 | `EscapeAuthority` 신 클래스 | **부분** | 2,360 → 1,588줄, `switch` 0. 남은 것은 Y-08·Y-09 |
| X-04 | `EscapeState` 공개 가변 | **부분** | 목록 `internal` + Writer. 남은 것은 5.2 |
| X-05 | `Net.Mode` 문자열 비교 | **해소**(경미한 잔재) | `RoomPropertyGuard` → `IRoomWriterCheck`. `VoiceChat.cs:61`의 레지스트리 키만 남음 |
| X-06 | 캐릭터 계약 우회 다운캐스트 | **부분** | 판정용 6곳 제거. 로컬 쿠키 찾기 7곳과 쿠키 전용 값이 남음 |
| X-07 | `NetRpc` `object[]` | **그대로** | `Core/NetRpc.cs:30,40,46,60` |
| X-08 | PUN 호환 이름 | **그대로(증가)** | `.ActorNumber` 138 → 141~144줄 |
| X-09 | 정적 상태·네임스페이스 없음 | **부분** | 탈출 모드 밖 `EscapeManager.Instance` 36 → 4, `EscapeSessions`. 네임스페이스는 43/544 파일 |
| X-10 | 메시지마다 `new byte[]` | **그대로** → Y-14 | |
| X-11 | 주석 처리된 옛 코드 | **그대로** → Y-18 | `// using Photon` 180줄 |
| X-I1 | Steam 출시 전 남은 일 | **그대로** → Y-01·Y-02 | AppId 480, 출시 정의 |
| X-I2 | 탈출 상태 한 키 통째로 | **그대로** | Steam·Local은 차이만, Photon은 통째로 |
| X-I3 | `NetBehaviour` 알림 5개 | **그대로** | `Core/NetBehaviour.cs:11~18` |

---

## 8. 하네스·에이전트 실행 구조 분석

### 8.1 지금의 구조
| 층 | 파일 | 하는 일 |
|---|---|---|
| 항상 읽힘 | `Claude.md`(2.5KB), `.claude/rules/01~03`(24KB) | 프로젝트·폴더 규칙, MCP 사용, Git·PR 절차, 담당자 배분·모델·지시 작성 규칙 |
| 담당자 8명 | `.claude/agents/*.md`(각 2~5.7KB, 합계 36KB) | 영역·기준·시험 모드·공통 규칙. 구현 Opus, 리뷰는 호출 때 Sonnet, 검증 Sonnet |
| 파일 주인 | `.claude/agents/OWNERS` + `tools/owners.py` | 처음 맞는 규칙으로 담당자 결정, `--report`로 주인 없는 파일 점검 |
| 훅 | `.claude/settings.json` | `UserPromptSubmit`: 한국어 규칙 주입(`korean-context.mjs`). `PreToolUse`: GitHub 리뷰·`ReportFindings`의 한국어 검사(`korean-review.mjs`, 결정적). `SubagentStop`·`Stop`: **LLM 판정 프롬프트 훅** |
| 검증 | `tools/verify.py`(452줄) | PC 안전 받아오기 → 새로고침·컴파일 → Console → EditMode 전체 → 결과 표 |
| PR 검사 | `tools/pr_checks.py` + `pr-checks.yml` | meta·photon·size·owners·body |
| 원격 리뷰 | `claude-review.yml` | `@claude review` → 담당자 리뷰 동시 실행 → **담당자별로 차례로 시험 모드** → PR 리뷰 → 메일 |
| 기타 | `.mcp.json`(터널 URL), `.claude/skills/using-unity`(4.5MB, 362파일) | |

### 8.2 확인된 문제(하네스)

근거는 실제 사용 기록이다. 바로 앞 구조 정리 세션(2026-12-01~02)과 이번 조사 세션의 기록을 썼다.

| 번호 | 영향 | 문제 | 근거 |
|---|---|---|---|
| H-01 | 토큰 높음 | **스크립트 하나를 돌리는 일에 LLM 담당자를 띄운다.** `unity-verifier`는 `verify.py` 한 번에 약 67k 토큰을 썼다. 사용량 한도에 걸려 끝나지 못한 적도 있다(그 뒤 메인 세션이 Bash 백그라운드로 직접 돌렸고, 같은 결과 표를 얻었다) | 실측 67,217토큰, 2026-12-01 한도 오류 |
| H-02 | 토큰·품질 | **`Stop`/`SubagentStop`이 LLM 판정 프롬프트 훅이다.** 이번 세션에서 한국어로 쓴 답변을 "대화 전반에 영어가 섞였다"며 다시 쓰게 한 일이 여러 번 있었다(오탐). 매 Stop마다 판정 호출과 재작성 비용이 든다. 같은 검사를 결정적으로 하는 `korean-review.mjs`가 이미 있다 | 이번 세션 Stop 훅 피드백 기록 |
| H-03 | 토큰 | **원격 리뷰가 담당자마다 따로 시험을 돌린다**(`claude-review.yml` 3단계). Unity 에디터는 하나라 차례로 돌고, 담당자 LLM 세션이 시험 수만큼 늘어난다. 모델 지정도 없어 정의의 Opus로 리뷰한다(규칙 "리뷰 = Sonnet"과 다름) | `.github/workflows/claude-review.yml:80~95` |
| H-04 | 정확도 | **담당자 정의에 이미 끝난 지시가 남아 있다.** 예: `escape-core.md`의 "근본 해결은 `EscapeAuthority`를 요청별 처리기로 쪼개는 것이다(12차 X-03)". 바뀐 구조를 반영하지 않은 정의는 잘못된 전제로 읽게 만든다 | `.claude/agents/escape-core.md` "반드시 지킬 기준" |
| H-05 | 토큰 | **공통 규칙이 정의 7개에 복붙되어 있다**(각 약 1.5KB). 담당자를 띄울 때마다 같은 문장을 다시 읽고, 고칠 때 7곳을 맞춰야 한다 | 각 `.claude/agents/*.md` "공통 규칙" |
| H-06 | 운영 | **세션이 시작할 때의 브랜치가 원격보다 뒤처질 수 있다.** 2026-12-01 세션은 원격보다 50커밋 뒤에서 시작해 `.claude`가 없었고, 이름 있는 담당자를 바로 쓸 수 없었다(정의는 세션 시작 때만 읽힘) | 그날 세션 첫 단계 |
| H-07 | 토큰 | **주석의 `§번호`가 2MB짜리 계획 문서를 가리킨다.** 담당자가 근거를 따라가면 큰 문서를 읽게 된다. 절 단위 색인이 없다 | `Plan.md/Request1009Plan.md` 2.06MB |
| H-08 | 운영 | **Stop 명령 훅("미커밋·미푸시가 있다")이 의도적인 보류와 충돌한다.** 검증이 PC를 받아오는 동안 일부러 푸시를 미룰 때도 매번 푸시를 요구했다 | 2026-12-01 세션 기록 |
| H-09 | 품질 | **소스 문자열 시험과 줄 단위 지킴 시험이 깨지기 쉽다**(Y-17, 3c 리뷰 Low). 리팩터링 때마다 오탐이나 미탐이 생긴다 | `Request1031Tests`, `AgentBoundaryTests` 주석 |

**잘 된 것(그대로 둘 것)**
- 담당자 경계를 `OWNERS`·`owners.py`·`pr_checks owners`·지킴 시험이 기계로 지킨다. 담당자 지시를 좁게 써도 그물이 있다.
- `verify.py`의 안전한 PC 받아오기(같은 브랜치, 저장 안 한 변경 없음, 빨리 감기만)와 실패 세 분류(새/기존/환경)가 있다.
- 리뷰를 단계당 Sonnet 1명이 diff만 본다. 실측 22k~41k 토큰이었다. 이번 조사의 6명은 61k~95k 토큰으로, 범위가 겹치지 않아 중복 정독이 없었다.
- 후속 수정은 같은 담당자에게 이어 보낸다(`SendMessage`). 작은 후속은 리뷰를 생략한다.
- 구현 Opus는 실측 약 130k 토큰(3c, 파일 약 15개 수정)이었다.

### 8.3 개선 권장(하네스) — 효과 큰 순서
1. **검증을 LLM 없이 돌린다(H-01).**
   - `verify.py`를 메인 세션이 Bash 백그라운드로 돌리고 `verify.md` 표만 읽는다.
   - `unity-verifier` 정의는 "실패를 분석할 때만" 부른다.
   - 예상 절감: 검증 1회당 약 60k 토큰.
2. **Stop·SubagentStop을 결정적 명령 훅으로 바꾼다(H-02).**
   - `korean-review.mjs`의 `isKorean`(한글 비율)을 마지막 답변 한 개에만 적용한다.
   - 대화 전체가 아니라 마지막 메시지만 본다. 오탐과 매 Stop 판정 비용이 함께 사라진다.
3. **원격 리뷰의 시험을 한 번으로 모은다(H-03).**
   - 담당자들이 돌려준 시험 클래스를 합쳐 `verify.py --tests A,B,C`를 메인이 한 번만 돌린다.
   - 리뷰 담당자 호출에는 `model: sonnet`을 명시한다(`claude-review.yml` 프롬프트).
4. **담당자 정의를 "정적 기준 + 현재 구조 요약"으로 나눈다(H-04·H-05).**
   - 공통 규칙은 `.claude/rules/04_AgentCommon.md` 같은 한 곳으로 옮긴다. 담당자 정의에는 "공통 규칙은 그 파일"이라는 한 줄만 둔다.
   - 끝난 과거 지시(X-03 쪼개기 등)는 "현재 구조: 처리기 표·`IEscapeHost`·`EscapeStateWriter`"로 바꾼다.
5. **세션 시작 때 브랜치를 맞춘다(H-06).**
   - 클라우드 환경 설정 스크립트나 SessionStart 훅으로 `git fetch && git merge --ff-only`(변경 없을 때만)를 돈다.
   - 또는 PR #2를 `main`에 병합해 기본 브랜치에서도 같은 하네스를 읽게 한다.
6. **`§번호` 색인을 만든다(H-07).** `Plan.md/index/§번호 → 파일·줄` 표를 두거나 큰 계획 문서를 절별로 나눈다. 담당자 지시에는 "근거 문서는 색인으로 찾고 해당 절만 읽어라"를 넣는다.
7. **미푸시 경고 훅에 보류 표지를 둔다(H-08).** 예: 스크래치에 `verify.lock`이 있으면 미푸시 경고를 끈다.
8. **지킴 시험을 리플렉션·Roslyn 기반으로 바꾸고, 소스 문자열 시험은 동작 시험으로 바꾼다(H-09).**
9. **담당자 지시 템플릿을 고정한다.** 범위(파일·줄), 이미 아는 것, 답할 것(번호), 보고 형식(줄 수 상한, 확인됨·가설 구분), 고정 문구를 쓴다. 이번 조사에 쓴 틀이 61k~95k 토큰으로 효과적이었다.
10. **작은 기계적 변경은 메인 세션이 하고 리뷰만 붙인다.** 4·6단계처럼 치환 위주인 작업은 담당자 5명으로 나누면 영역별 정독 비용(각 수십k)이 든다. 메인이 grep과 치환으로 하고 리뷰 1명을 붙이는 쪽이 싸고, 품질은 지킴 시험·검증·리뷰가 지킨다.
11. **PR 흐름**: 단계마다 PR 리뷰 하나를 올리고 메일을 보내는 구조는 유지한다. 리뷰 본문의 `<!-- claude-review sha=… -->` 이어 보기는 원격 리뷰 범위를 줄여 주므로 계속 넣는다.
12. **사용량 한도에 대한 대비**: Sonnet 한도에 걸리면 검증·Play Mode는 스크립트(`verify.py`·`tools/mcp.py`)로 메인이 대신할 수 있다는 것을 규칙에 적는다. 이번에 실제로 그렇게 처리했다.

---

## 9. 개선 권장(코드) — 우선순위

| 순위 | 대상 | 권장 | 관련 |
|---|---|---|---|
| 1 | 출시 설정 | 출시용 빌드 스크립트·에디터 검사로 `NET_STEAM`만 정의하게 강제하고, 출시 빌드(`!Debug.isDebugBuild`)에서는 `-net` 옵션을 무시한다. AppId·`steam_appid.txt` 출시 점검 목록을 만든다 | Y-01·Y-02 |
| 2 | 공유 상태 보안 | 정책이 없으면 "방장만 허용"으로 닫거나, `Net` 초기화 때 정책을 주입한다 | Y-03 |
| 3 | 방장 교체 | `Adopt`에서 이어받을 값과 비울 값을 문서로 정하고 `ForgetAll`/`ForgetPlayer`를 연결한다. 잡기 간격은 방 속성으로 이어받는다(`GiantRules.AdoptJudgedStomp`와 같은 방식). `HostMigration`은 `collecting` 전 `Report`를 보관한다 | Y-04·Y-05·Y-06 |
| 4 | 커밋 비용 | `Commit`에서 `Encode` 결과를 재사용하고, 방장 메아리(같은 Revision)는 건너뛴다. `RefreshViews`는 바뀐 부분만 갱신한다 | Y-07 |
| 5 | 처리기 경계 | 처리기 13개의 `EscapeAuthority` 의존을 `IEscapeHost` 메서드로 바꾸고, `IEscapeHost`를 도메인별(쿨타임·낙하·이륙·상자)로 쪼갠다 | Y-08 |
| 6 | 큰 클래스 | `EscapeAuthority`의 아이템 350줄은 `escape-items` 서비스로, `Tick`은 `ITickJob` 목록으로, `EscapeManager`는 `IEscapeWorld` 좌표 서비스와 `EscapeRequestSender`로 나눈다. `HideOrSeekPlayer`는 들림·버둥(`CookieCarriedState`)과 `CookieMotor`로, `MonsterController`는 `MonsterDashNet`·`MonsterDashMotor`로, `GiantBrain`은 `GiantTargeting`·`GiantRouter`로 나눈다 | Y-09 |
| 7 | 캐릭터 계약 | `CharacterRegistry.LocalCookie`(또는 `IGameCharacter.IsMine`)를 두고, `IsCarryingSomeone`·`MaxMoveSpeed`·`Stamina` 중 필요한 것만 계약에 올린다 → 다운캐스트 대부분 제거 | X-06 |
| 8 | 순간이동 | 뚜껑 아래 붙잡기·놓기 경로를 사람이 직접 재현한 뒤 원인을 정하고, `RespawnToSpawnPoint`에서 `WarpRelease`를 부른다 | Y-10·Y-11 |
| 9 | 도구 | `ToolFx` 색·크기를 전략으로, `EscapeAuthority.cs:1291`을 `Behavior.TrapsInBubble`로 옮긴다. `IToolBehavior`는 능력 인터페이스로 나누는 것을 검토한다 | 3.3 |
| 10 | 정리 | 주석 처리된 옛 코드, 틀린 Photon 주석, `GameLobbyController:96`의 중복 조건을 정리하고, 방 설정 창 지역 칸을 `HasRegions`로 숨긴다 | Y-12·Y-18 |
| 11 | 이름·형식 | `NetPlayer.Slot`·`OnHostChanged` 같은 중립 이름을 도입하고 옛 이름은 `Obsolete`로 표시한다. `NetRpc`를 형식 있는 메시지로 바꾼다 | X-07·X-08 |
| 12 | 성능 | 프로파일러로 먼저 측정한 뒤 `ArrayPool`, 메시지 크기 상한, 할당 제거를 한다 | Y-14 |

> 모든 코드 수정은 `Claude.md`대로 **계획 → 승인 → 담당자 구현 → 검증 → 리뷰** 순서로 따로 진행한다. 이번 조사에서는 아무것도 고치지 않았다.

---

## 10. 조사하지 못한 것 · 근거가 불충분한 것

| 항목 | 이유 | 확인 방법 |
|---|---|---|
| 두 대 이상 멀티(방장 교체 중 요청, 늦게 들어온 사람), Steam 두 PC 실기 | 환경 없음 | Photon 두 창 + Steam 두 PC로 방장 나가기·재접속 |
| Y-04·Y-05·Y-13의 실제 발생 | 재현하지 않음(코드 근거만) | 위 멀티 시험, `Request1112ThrowTests`에 경우 추가 |
| Y-10 순간이동 낙하의 원인 | 관찰은 했으나 원인 가설 셋 중 어느 것인지 미확정 | 사람이 직접 순간이동, `MonsterWarpPresenter`에 로그 |
| 성능(Y-07·Y-14) | 프로파일러 미실행 | 8명 + AI 판에서 `GC.Alloc`·`Commit` 빈도·상태 바이트 크기 측정 |
| `EscapeState.Encode/Decode` 정확성, `NetSpawner`의 늦게 들어온 사람 처리, `PhotonBackend`·`PhotonState`·`SteamBackend` 로비 세부, `SteamVoiceService` | 범위·시간 | 담당자 조사 추가 |
| `ResultScreenController`·`SpectatorController`·`GiantPresenter`·`DestructionPresenter`·`CharacterInteractor`·`Camera_Ctrl` 본문 | 훑기만 함 | 해당 담당자 조사 |
| 씬·프리팹 인스펙터 배선, 맵 빌더 본문 | 정적 코드만 봄 | 11차처럼 Unity로 검사 |
| 출시 정의(`NET_STEAM`만) 플레이어 빌드에 Photon DLL이 빠지는지 | 빌드하지 않음(컴파일만 2026-12-01에 확인) | 출시 정의로 빌드 후 `Managed/` 확인 |
| 수치 방법 차이 | 공개 가변·정적 가변 필드 수는 12차와 셈 방식이 달라 비교하지 않음 | 12차 스크립트를 저장소에 남겨 같은 방식으로 재측정(8.3 권장) |

---

## 부록 A. 이번 조사 수치(2026-12-02, `96aa0069`)

| 항목 | 값 |
|---|---|
| 런타임 C# 파일 / 줄 | 544 / 60,144 |
| 클래스 / sealed / static / abstract | 675 / 257 / 175 / 23 |
| 인터페이스 / 구조체 / 열거형 | 93 / 101 / 83 |
| 네임스페이스가 있는 파일 | 43 |
| 게임 어셈블리의 Photon 이름(주석 제외) | 모드 상수 2파일(`NetTypes`·`NetBackendFactory`) |
| `.ActorNumber` 사용 줄(주석 제외) | 141(셈 방식에 따라 144) |
| `// using Photon` 남은 줄 | 180 |
| `Find*` 호출 | `FindFirstObjectByType` 11 · `FindObjectsByType` 11 · `FindAnyObjectByType` 2 · `GameObject.Find` 1 |
| `ToolKind` 비교 | 22 |
| `is/as HideOrSeekPlayer` | 약 17~20(셈 방식에 따라) |
| 처리기 / 도구 전략 | 31 / 15 |
| 시험 파일 / 시험 수 | 77 / 897(실행 2026-12-02: 895 통과 · 기존 실패 2) |
| 자동으로 읽히는 하네스 문서 | `Claude.md` + 규칙 3개 약 26KB, 담당자 정의 8개 약 36KB |
| 조사 담당자 토큰(6명) | 61k~95k, 합계 약 439k |
