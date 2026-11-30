# 조사 보고서: TagOfChaos 11차 — 아키텍처·코드 품질·Unity·Photon PUN2 종합 감사 (2026-11-23)

> **이 문서에 대해**
> - 이번 판(11차)은 새 번호 **`V-xx`(발견)·`W-xx`(권장 조치)** 를 쓴다. 9차(2026-11-02, `N-xx`·`K-xx`)와 10차 보정 본문은 **한 글자도 바꾸지 않고 이 문서 맨 끝 「부록 Z」에 그대로 남겼다.** 8차 이전 번호는 `archive/research.2026-10-23.md`, `archive/research.2026-10-12.md`에 있다.
> - **조사만 했다.** C# 코드·프리팹·씬·Project Settings·패키지·SO는 하나도 고치지 않았다. 바꾼 파일은 이 `Plan.md/research.md` 하나다(15장 끝 「변경 파일 점검」).
> - 표기: ✅ 문제 없음 / ⚠️ 개선 권장 / ❌ 결함 / 💀 죽은 코드 / ↗ 9차보다 나빠짐 / ↘ 9차보다 나아짐 / 🔁 9차 항목이 그대로 남음.
> - 줄 번호는 2026-11-23 작업 트리 기준이다. 경로는 따로 적지 않으면 `Assets/02. Scripts/` 기준이다(아래 조치로 일부 줄 번호가 바뀌었다).
> - **조치 현황(2026-11-23, `Plan.md/V11FixPlan.md`)**: V-01·V-02·V-03·V-04·V-05·V-11·V-12·V-13·V-14·V-15·V-16·V-19 ✅ 고침(V-01·V-02·V-05·V-11은 2대 이상 멀티 확인 대기). V-07 측정 완료 — 8인 방 약 3.8~5.2 KB로 기준(4 KB)을 넘어 줄이기는 별도 계획. V-08·V-09·V-10·V-17·V-18은 나중에 별도 계획(구조 정리). **정정**: V-06은 결함이 아니다(Info로 내림), V-05는 원인이 더 구체적이다(PUN `NewSceneLoaded`), V-03은 할당만 고치고 진단 도구는 빌드에서 유지(사용자 결정) — 아래 표·상세에 표시했다.

---

## 0. 한눈에 보는 수치

| 항목 | 값 |
|---|---|
| **확인된 문제 수(Info 제외)** | **19건** — Critical 0 · High 1 · Medium 9 · Low 9 |
| Info(결함 아님, 알아 둘 설계 특성) | 6건 |
| 확신 수준 | 확인됨 15 · 가능성 높음 4 · 추가 확인 필요 6(Info 포함 25건 기준) |
| 조사한 C# 파일 | **451개**(런타임 `02. Scripts` 325개 · 42,097줄 / 에디터·시험 `Editor` 126개 · 31,228줄). Photon·TextMesh Pro 등 외부 코드는 제외 |
| 그중 줄 단위로 끝까지 읽은 파일 | 약 48개(네트워크 Core 22, `EscapeManager`·`EscapeAuthority`·`EscapeNet`, Giant 파괴·상태 4, `HideOrSeekPlayer`, Monster 규칙·권한 9, GameManager 3, `InteractableDoor`, `GameStartAuthority`, Dev 4 등) + 부분 정독 10개(`EscapeState`·`ProjectileSystem`·`GiantBrain`·`MonsterController`·`ResultScreenController`·`VoiceStore`·`LobbyController`·`OfflineModeBootstrap`·`ToolUser`·`BazookaSkill`). 나머지는 주석을 뺀 사본에서 패턴·참조 자동 집계와 해당 부분 확인 |
| Unity 에디터에서 직접 확인한 것 | YAML 에셋 1,825개(씬·프리팹·`.asset`, 8 MB 이하)의 스크립트 GUID·버튼 `m_MethodName`·누락 스크립트, 8 MB 넘는 씬 2개는 대상 스크립트만, 빌드 설정 씬 8개(켜짐 7), 캐릭터 프리팹 2종·`GameSceneCore` 구성과 PhotonView 설정, 씬 PhotonView ID, `Resources.Load` 대상, Console(오류·경고 0건) |
| 문서 | `Plan.md/` 문서 46개를 받았고 `Claude.md`, `research.md`(9·10차), `AuditFixPlan.md` 목차, `Request1009Plan.md` 목차(§47~§93)를 읽었다 |
| **검증하지 못한 것** | 두 대 이상 멀티플레이 실행, Play Mode, 프로파일러(GC·프레임), 네트워크 전송량 측정, EditMode 시험 409개 실행, 에셋 미사용 전수 재조사(10차 이후 생긴 에셋), `Request1009Plan.md`(854 KB) 본문 전체 — 14장·15장에 절차와 함께 적었다 |

**가장 먼저 확인할 것 3가지**
1. **V-01(High)** — 방장이 바뀌면 거대 괴물의 **이미 끝난 마지막 밟기를 새 방장이 한 번 더 판정**한다. 그 자리에 지금 서 있는 사람이 죽고(`HitCount=2`, `DeathCause.Giant`) 소품·건물이 한 번 더 맞는다.
2. **V-02(Medium)** — 결과 화면의 자동 복귀(12초)는 **카운트다운이 끝나는 순간의 방장만** 대기실로 옮긴다. 방장 교체를 처리하지 않아, 다른 사람들의 카운트다운이 끝난 뒤 방장이 나가면 **모두가 결과 화면에 남는다.**
3. **V-03(Medium)** — `Scripts/Dev`의 진단 도구 4종이 **정식 빌드에서도 자동으로 켜진다.** 그중 `NetJumpProbe`는 매 프레임 원격 캐릭터·AI마다 문자열을 2개씩 만든다(AI 최대 70마리 + 원격 7명이면 프레임당 문자열 약 150개, 정수·enum 박싱 별도).

---

## 1. 조사 개요 및 범위

### 1.1 목적
`Assets/02. Scripts` 전체의 코드 품질·아키텍처·유지보수성과, Unity·Photon PUN2 규칙 위반 여부를 조사했다. 특히 2026-11-02(9차) 이후 늘어난 기능을 새로 점검했다(§47~§93: 거대 괴물·파괴, 투척 물리, 돌진 잡기, 하늘 대포·패러글라이더, Heaven Of Bakery 맵, 시네마틱, 개발 진단 도구).

### 1.2 방법
1. Unity MCP(`execute_code`, 읽기 전용 C#)로 Unity 프로젝트(`F:\3DTagOfChaos\TagOfChaos`)의 스크립트 451개를 원문 그대로 받아 사본을 만들었다. 주석과 문자열을 분리한 사본도 함께 만들었다(줄 번호 유지).
2. 핵심 파일을 줄 단위로 읽고, 호출 경로를 따라갔다(요청 → 방장 판정 → Room Prop/이벤트 → 모든 화면).
3. 자동 집계를 돌렸다: 선언 대비 참조 수(런타임+에디터+시험 전체), 이벤트 `+=`/`-=` 짝, `GameObject.Find`·`FindObjectsByType`·`AddComponent`·`RaycastAll`·정적 가변 필드, `[PunRPC]`·`RPC(`·`RaiseEvent`·`PhotonNetwork.Instantiate/Destroy`·`IsMessageQueueRunning`.
4. 정적 검색으로 알 수 없는 사용처를 Unity에서 확인했다: 씬·프리팹·에셋 안의 스크립트 GUID(인스펙터 배치), UnityEvent `m_MethodName`(버튼), `Resources.Load` 경로, PhotonView 설정·씬 ViewID, 누락 스크립트, Console.
5. 후보를 원문과 다시 대조해 거짓 양성을 걸렀다. 예: 버튼에서 부르는 `LobbyController.OnMakeRoomButtonClicked` 등 4개는 프리팹이 부르므로 제외했다. 씬에 직접 놓인 `PhaseCountdownDisplay` 등 6개 클래스도 제외했다.

### 1.3 범위 밖
- Photon·TextMesh Pro·외부 패키지 내부 코드(동작 규칙 판단에는 PUN 동작 지식을 썼다).
- 아트 에셋 품질, 셰이더 내용, 미사용 에셋 전수 재조사(10차 이후 생긴 에셋은 다시 세지 않았다 — 15장).

---

## 2. 프로젝트 구조와 주요 클래스의 책임

### 2.1 폴더 규모(런타임 `Assets/02. Scripts`)

| 폴더 | 파일 | 줄 | 역할 | 9차 대비 |
|---|---:|---:|---|---|
| `Escape/` | 140 | 23,141 | 탈출 모드 전부: 상태(`EscapeState`)·방장 규칙(`EscapeAuthority`)·조립자(`EscapeManager`)·건물·상자·로켓·아이템·도구·투척(`Projectile/`)·AI(`DecoyAI/`)·**거대 괴물·파괴(`Giant/`)**·마녀 연출·HUD·탈것 | +74파일 · +12,984줄 ↗ |
| `Core/` | 45 | 3,280 | 네트워크 키·권위 속성·방 상태·씬 이동 안전장치·위치 기록·입력·음성 | +8 |
| `Monster/` | 26 | 3,091 | 괴물 조작·돌진·잡기 판정·게임 규칙·결과·방장 정책·괴물 배정 | +4 |
| `Audio/` | 26 | 2,806 | 소리 엔진·음악·추격음·출력 장치 | ≈ |
| `Unit/` | 16 | 2,001 | 쿠키 조작·애니메이션·들기·캐릭터 모델·춤·동작 층 | +2 |
| `Lobby/` | 14 | 1,694 | 로비·대기실·시작 권한·캐릭터 배정·강퇴·방 설정 | ≈ |
| `UI/` | 13 | 1,304 | 설정 창·로딩·토스트·로비 꾸미기 | +9 |
| `Camera/` | 8 | 1,271 | 3인칭·괴물 1인칭·쿠키 조준·마녀 연출 카메라 | +2 |
| `Environment/` | 15 | 1,270 | 문·놀이기구·분수·맵 배치 섞기·런타임 NavMesh 굽기 | +2 |
| `GameManager/` | 10 | 717 | 채팅·스폰·나가기·ESC | ≈ |
| `Dev/` | 5 | 660 | 오프라인 시험 방·**진단 도구 4종(새)** | +4 |
| `ColorTag/` | 1 | 425 | 쿠키 생사·처형 연출(`CookieLifeStatePresenter`) | −2(§47 정리) ↘ |
| `Interaction/` | 5 | 372 | E 상호작용 | ≈ |
| `Cinematic/` | 1 | 65 | 시네마틱 인형(에디터 빌더가 붙임) | 새 |
| **합계** | **325** | **42,097** | | **+104파일 · +16,745줄** |

### 2.2 큰 클래스(500줄 이상)

| 클래스 | 줄 | 맡은 일 |
|---|---:|---|
| `Escape/EscapeAuthority` | **2,186** (9차 1,289) | 방장 규칙 전부 — 판 배치, 요청 27종 처리, 이동 감시·스태미나 추정·**추락 판정**, 재료 안전장치, 상자 초기화, 바주카 폭발, 껌·사이렌·마차·대포·하늘 대포·워프·글라이더, AI 잡기 되돌림 판정, 도구·투척 승인, 개발용 지급(`DevGive` 등) |
| `Escape/EscapeManager` | **905** (511) | 씬 조립자(런타임 컴포넌트 15종 붙임) · 상태 받기 · 요청 보내기(번호·확인·재전송·방장 교체 유예) · 이벤트 수신 · **지형 질의**(땅 찾기·천장·NavMesh 도달성·하늘 섬 지점) |
| `Unit/HideOrSeekPlayer` | 774 (682) | 쿠키 이동·점프·회피·춤·스태미나·들기 RPC 3·처형 RPC 2·**버둥 탈출 RPC**·동기화·리스폰·순간이동·조준 바라보기 |
| `Monster/MonsterController` | 697 | 괴물 이동·**촉수 돌진(예고 RPC 3개)**·잡기·관전 전환·동기화 |
| `Escape/DecoyAI/DecoyBrain` | 693 (519) | 방장 AI 두뇌 |
| `Escape/Giant/GiantBrain` | 676 (새) | 방장 거대 괴물 두뇌(목표 고르기·걷기·워프·밟기 판정·소품 부수기) |
| `Escape/EscapeState` | 580 | 판 상태 + 이진 부호화(형식 13) |
| `Escape/HeldItemPresenter` | 579 | 손에 든 아이템 그리기 |
| `Escape/Giant/DestructionPresenter` | 547 (새) | 파괴 연출(조각·먼지·흔들림) |

### 2.3 주요 시스템과 책임(현재)

| 시스템 | 진입점 | 권위 | 동기화 통로 |
|---|---|---|---|
| 방 수명·씬 이동 | `GameStartAuthority` → `RoomSceneTransition` → `PunSceneLoad` / `RoomSceneFollower`(DDOL) | 방장 | PUN `curScn` + `LoadedScene`(Player Prop) |
| 방장 정책 | `MasterClientPolicy` | "가장 먼저 들어온 비괴물" | `SetMasterClient` + 가로채기 되찾기 |
| 권위 속성 보호 | `AuthorityProps`(방장만 쓰기) + `RoomPropertyGuard`(DDOL, 남이 쓴 값 되돌림) | 방장 | Room/Player Prop |
| 게임 단계 | `GamePhaseState`(Room Prop에서 계산) | 방장(`GamePhaseStarter`·`RoomLifecycleWatcher`·`GameRuleController`) | `PrepareEndTime`·`TimeAttackEndTime`·`GameResult` |
| 탈출 모드 상태 | `EscapeManager` → `EscapeAuthority.Handle` → `Commit` | 방장 | `EscapeRequest` 이벤트(번호·확인·재전송) → Room Prop `EscapeState`(전체 이진) |
| 잡기(처형) | `MonsterGrabKillTrigger` → RPC `RequestGrabKill`(All) → 방장 `GrabKillAuthority.TryConfirm` | 방장 | `HitCount`·`DeathCause`·`CatchCount` |
| 돌진 | `MonsterController` RPC `DashIntent`·`DashStarted`·`DashEnd` | 본인(방장은 `MonsterDashLedger`로 검사) | RPC |
| 투척 | `ProjectileSystem.Throw`(예측) → `EscapeOp.Throw` → 방장 `AuthorizeSpawn` → `ProjectileSpawn` 이벤트 → 방장 판정 → `ToolHit` | 방장 | 이벤트 |
| AI | 방장 `DecoyBrain` → Room Prop `DR_<id>`(경로) → 모든 화면 `DecoyView`가 같은 시각 함수로 그림 | 방장 | Room Prop |
| 거대 괴물 | 방장 `GiantBrain` → Room Prop `Giant`(경로·밟기·워프) → `GiantPresenter` | 방장 | Room Prop |
| 파괴 | 방장 `DestructionNet.Hit/Break` → Room Prop `GD`(4비트 × 물체 수, 0.1초 묶음) → `DestructionPresenter` | 방장 | Room Prop |
| 문 | `InteractableDoor` → `DoorStateRequest`(재전송) → 방장 → Room Prop `DoorStates` | 방장 | Room Prop |
| 괴물 선정(대기실) | `Cauldron`(본인) → `ClaimMonster` → 방장 `MonsterAssignmentAuthority`(0.4초 모아 입장 순) | 방장 | Room Prop `MonsterActorNumbers` |

---

## 3. 클래스 간 의존성 및 호출 관계

### 3.1 호출 흐름(판 하나)

```
GameLobbyScene
  호스트 "시작" → GameStartAuthority.RequestStart
      (방장 아님) MasterRequestResend.Send(StartGameRequest) ──▶ 방장 TryStart
      (방장)      TryStart: 정책상 방장·호스트·준비·중복·씬 이동 중·방장 교체 정착 확인
                  → AuthorityProps.SetRoom(PrepareEndTime(넉넉히), 맵, 배치, 스파이, 캐릭터)
                  → IsOpen=false → RoomSceneTransition.LoadLevelForRoom(맵)
                        (로드 중이면 미룸) OpRemoveCompleteCache → PunSceneLoad.Load
맵 씬(GameSceneCore 프리팹 + EscapeManager 씬 객체)
  EscapeManager.Awake  : Instance·카탈로그·레시피·상자/건물/탈출구 Bind·EscapeAuthority 생성
  EscapeManager.Start  : HUD·소리·AI 두뇌/뷰·투척·사이렌·껌·워프·마차·대포·파괴 Net/연출·거대 두뇌/연출·술래방 파괴 (15종 AddComponent)
  PlayerSpawner(쿠키) / MonsterJoinController(괴물) → PhotonNetwork.Instantiate(Resources)
  HideOrSeekPlayer.Awake / MonsterController.Awake : EscapeManager.Instance를 읽어 탈출 모드 컴포넌트 추가
  RoomLifecycleWatcher(방장) : 모두 도착 → PrepareEndTime 줄이기, 괴물 도착 확인, 괴물 이탈 → 대기실
  EscapeManager.Update(방장) : 상태 없음 + 시작 조건 → authority.Initialize → Commit
  요청: EscapeManager.Request → (방장) Handle / (그 외) RaiseEvent(번호) → 방장 ReceiveRequest(확인·중복 제거) → Handle → Commit
  GameRuleController(방장) : EscapeRules.Evaluate → 마녀 내리치기 → FinishEscape(GameResult)
  ResultScreenController(모두) : 12초 뒤 OnLobbyButtonClicked → (방장만) LoadLevelForRoom(GameLobby)
GameLobbyScene
  RoundStateResetter : 판 키 지우기·방 다시 열기(될 때까지)
```

### 3.2 의존성 수치

| 대상 | 수치 | 9차 | 판정 |
|---|---|---|---|
| `EscapeManager` 정적 멤버를 쓰는 파일 | **45** (`Instance` 15 · `HasLeftMap` 15 · `ActionsAllowed` 15 · `IsActive` 9 · `IsRidingVehicle` 5 · `IsVehicleProtected` 2, 겹침 포함) | 32 | ⚠️ ↗ — Audio 3·Camera 1·ColorTag 1·Dev 2·Environment 1·GameManager 2·Monster 5·Unit 3 폴더가 탈출 모드 조립자를 직접 안다 |
| `EscapeManager`가 런타임에 붙이는 컴포넌트 | **15종** | 5 | ⚠️ ↗ |
| `CharacterRegistry.All` 직접 순회 | **40곳** | 23 | ⚠️ ↗ — "내 캐릭터/액터의 캐릭터/괴물 목록" 찾기가 곳곳에 다시 쓰임 |
| `MonoBehaviourPunCallbacks` 상속 | 25 | — | ✅ 대부분 콜백을 실제로 씀 |
| 정적 가변 필드 | 약 141 | 73 | ⚠️ — 씬·방이 바뀔 때 초기화 여부를 개별로 봐야 함(V-12·V-19) |
| Core·Escape 등 → `Dev` 참조 | `EscapeManager` 16(`StallWatch.Mark`) · `VoiceChat` 3 · `RoomSceneFollower`·`RoomLifecycleWatcher`·`GameStartAuthority`(`LoadTiming`) · `PlayerSpawner`·`GiantBrain`(`OfflineModeBootstrap`) | 1 | ⚠️ ↗ V-18 |

### 3.3 순환·강한 결합
- `EscapeManager` ↔ 하위 Presenter(15종): 하위가 `Init(manager)`로 받은 참조로 다시 `manager.State`·`StateChanged`를 쓴다. **같은 기능 묶음 안의 짝**이라 순환 자체는 문제 아니다(✅). 다만 `EscapeAuthority`가 `GiantBrain.CollectTargets`(정적)·`DestructionNet.Instance`·`ProjectileSystem.Instance`·`MonsterElevator.PhaseAllows`·`SkyCannonView.Find`를 직접 불러, **규칙 클래스가 씬 컴포넌트의 정적 진입점에 기대는 곳이 늘었다**(⚠️, V-09).
- `HideOrSeekPlayer`·`MonsterController`는 `EscapeManager`(정적)와 `EscapeManager.Instance`를 Awake에서 읽고, 탈출 모드일 때만 컴포넌트를 붙인다. 대기실에서도 같은 프리팹을 쓰기 위한 설계로, 의도는 분명하다.

---

## 4. 전체 조사 결과 요약

| 영역 | 판정 | 한 줄 요약 |
|---|---|---|
| Photon 권위 구조 | ✅ 우수 | 방장 권위 + 받는 쪽 검증 원칙이 새 기능(돌진·투척·파괴·거대 괴물)까지 지켜진다. RPC 9개 모두 보낸 사람 검증, 버퍼 RPC 0, 소유권 이전 0, `PhotonNetwork.Instantiate` 2곳(자기 캐릭터)·`Destroy` 1곳(가짜 괴물). 요청 번호·확인·재전송·방장 교체 0.5초 유예(§72)도 들어가 있다 |
| 방장 교체 | ❌/⚠️ | 상태를 Room Prop에서 다시 읽는 구조는 좋다. 다만 **"한 번만 판정해야 하는 일"을 클라이언트 지역 필드로 기억하는 곳**이 새 방장에게 넘어가지 않는다: 거대 괴물 밟기(V-01), 결과 화면 복귀(V-02), 날아가는 투척물(V-15) |
| 게임 진행·상태 전이 | ✅/⚠️ | `GamePhaseState`가 Room Prop만으로 단계를 계산해 일관적이다. 결과 → 대기실 복귀만 방장 교체에 약하다(V-02) |
| 죽은 코드 | ⚠️ | 9차의 큰 덩어리(몸 색칠·감옥 풍선)는 §47에서 정리됐다 ↘. 새로 생긴 것: `EscapeAuthority.SearchBomb`(도달 불가), `SkateVisual` 클래스, 마녀 시간 설정 3개, `TeleportAfter` 등(V-16) |
| 책임 분리 | ⚠️ ↗ | `EscapeAuthority` 2,186줄(+70%), `EscapeManager` 905줄(+77%) — 한 파일에 규칙 20여 종이 모여 변경 충돌·회귀 위험이 커졌다(V-09) |
| Manager 의존 | ⚠️ ↗ | `EscapeManager` 정적 사용 32 → 45파일, 런타임 조립 5 → 15종(V-10) |
| Prefab ↔ Script | ⚠️ ↗ | 런타임 `AddComponent` 89 → **166곳**. 캐릭터·HUD·Presenter가 코드로 조립돼 인스펙터에서 값을 볼 수 없다(V-10) |
| Scene 직접 의존 | ⚠️ | `GameObject.Find` 8곳(스폰 지점 이름, 그중 3곳은 판정 경로에서 호출마다), `FindObjectsByType` 21곳(대부분 씬당 1회 캐시), 이름 규칙 찾기 계속(V-13) |
| Singleton | ✅/⚠️ | 정적 Instance/Current 41곳. 파괴 시 해제는 지켜진다. DDOL 10개 중 **4개가 개발 도구**(V-03) |
| ScriptableObject | ✅ | 데이터 전용 원칙 유지 — 런타임에 SO 값을 쓰는 코드 0(에디터 `EditorSet*`도 런타임에서 부르지 않음). 정적 로더 상용구는 8 → 10벌(V-17) |
| Lifecycle | ✅/⚠️ | `[DefaultExecutionOrder]` 7곳 모두 의도 분명. **메시지 큐 강제 켜기 6곳**은 그대로(V-05) |
| Event 구독/해제 | ✅ | `+=`/`-=` 전수 대조 — 해제 누락 0(자식 객체·앱 수명 람다만 예외, 8장) |
| Object Pool | ✅ | 새 `FracturePlayer` 풀 포함 5종. 파괴된 항목을 꺼내지 않게 막혀 있다 |
| 성능·GC | ⚠️ | 정식 빌드에서 도는 진단 도구의 매 프레임 할당(V-03), 판정 경로의 `GameObject.Find`·`RaycastAll`(V-13·V-14), 전체 상태 재전송(V-07) |

---

## 5. 심각도별 문제 목록

### 5.1 요약표

| ID | 심각도 | 제목 | 확신 | 9차 |
|---|---|---|---|---|
| V-01 | **High** | 방장 교체 뒤 거대 괴물의 지난 밟기를 다시 판정 | 가능성 높음 | 새 · ✅ 고침(멀티 확인 대기) |
| V-02 | Medium | 결과 화면 자동 복귀가 방장 교체에 약함 — 모두 결과 화면에 남을 수 있음 | 가능성 높음 | 새 · ✅ 고침(멀티 확인 대기) |
| V-03 | Medium | 개발 진단 도구 4종이 정식 빌드에서 자동 실행 + `NetJumpProbe` 매 프레임 할당 | 확인됨 | 새 · ✅ 할당 제거(도구는 유지 — 결정 Q2) |
| V-04 | Medium | 바주카 처치가 잡기의 보호 조건(탈것 보호·회피 무적)을 거치지 않음 | 추가 확인 필요(기획 의도) | 새 · ✅ 고침(바주카·밟기 — 결정 Q1) |
| V-05 | Medium | 메시지 큐 강제 켜기 6곳 → **정정: 되살린 옛 씬이 먼저 열리면 PUN이 큐를 켜고 새 로드 참조를 버림** | 가능성 높음(정정) | 🔁 N-09 · ✅ 고침 |
| V-06 | ~~Medium~~ **Info(정정)** | 카메라 FOV를 4곳이 각자 저장·복원 — **결함 아님**: `MonsterJarStage`는 전용 카메라, `ToolUser`·`BazookaSkill`은 매 프레임 다시 써서 연출 뒤 스스로 돌아온다 | 정정 | 🔁 N-10 |
| V-07 | Medium | `EscapeState` 변경마다 전체 상태 전송 + `Items`가 판 내내 늘기만 함 | 추가 확인 필요(측정) | 새 · 측정 완료 — 별도 계획 |
| V-08 | Medium | 위치 기록 두 벌(액터 키 0.2초 / ViewID 키 0.05초) | 확인됨 | 🔁 N-06 |
| V-09 | Medium | 큰 클래스 비대(`EscapeAuthority` 2,186줄 등) | 확인됨 | 🔁↗ N-02~N-04 |
| V-10 | Medium | `EscapeManager` 정적 결합 45파일 + 런타임 조립 증가(`AddComponent` 166) | 확인됨 | 🔁↗ A-08·A-09 |
| V-11 | Low | 같은 쿠키를 두 괴물이 RTT 안에 잡으면 둘 다 확정(잡은 수 이중) | 가능성 높음 | 새 · ✅ 고침(멀티 확인 대기) |
| V-12 | Low | `InteractableDoor`의 정적 `masterPendingWrites`가 씬·방을 넘어 남음 | 추가 확인 필요 | 새 · ✅ 고침 |
| V-13 | Low | 스폰 지점 `GameObject.Find` — 방장 판정 경로에서 0.2초마다 쿠키 수만큼 | 확인됨 | 🔁↗ K-10 · ✅ 고침 |
| V-14 | Low | 자주 도는 경로의 할당 API(`RaycastAll`·`SphereCastAll`·녹음기 조준 중 매 프레임 `FindObjectsByType`) | 확인됨 | 새 · ✅ 고침 |
| V-15 | Low | 방장 교체 때 날아가던 투척물이 두 번 판정될 수 있음 | 추가 확인 필요 | 새 · ✅ 고침 |
| V-16 | Low | 죽은 코드·쓰지 않는 멤버 | 확인됨 | 🔁 K-03 · ✅ 정리 |
| V-17 | Low | 중복 로직(`Flat` 10벌, SO 로더 10벌, 캐릭터 찾기 40곳 등) | 확인됨 | 🔁↗ D-xx |
| V-18 | Low | 게임 코드 → `Dev` 역의존(진단 도구를 빌드에서 뺄 수 없음) | 확인됨 | 새 |
| V-19 | Low | `GameStartAuthority` 정적 상태가 방을 나가도 남음 | 확인됨 | 🔁 N-11 · ✅ 고침 |
| V-20 | Info | Photon 구조 — 확인한 범위와 근거 | — | |
| V-21 | Info | 이벤트 구독·해제 전수 결과 | — | |
| V-22 | Info | ScriptableObject 사용 — 데이터 전용 | — | |
| V-23 | Info | Object Pool 5종 — 충돌 없음 | — | |
| V-24 | Info | 초기화 순서 가정(`EscapeManager.Awake`가 캐릭터보다 먼저) | — | |
| V-25 | Info | 정적 `EscapeCatalogSO`의 쓰이지 않는 애니메이션 클립 3개 | 추가 확인 필요 | |

### 5.2 상세

#### V-01 · High · 방장 교체 뒤 거대 괴물의 지난 밟기를 다시 판정
- **위치**: `Escape/Giant/GiantBrain.cs` — 필드 `judgedStompAt`(38), `Update`(63-106, 판정 82-86), `Judge`(558-590). 상태 `Escape/Giant/GiantState.cs` `StompAt`(38).
- **현재 구현**: `GiantBrain`은 모든 클라이언트의 `EscapeManager`에 붙지만 방장만 돈다. 방장은 `state.StompAt`(마지막 밟기 시각, Room Prop `Giant`)이 `judgedStompAt`과 다르고 충격 시각이 지났으면 `Judge(state.StompCenter)`를 한 번 부르고 `judgedStompAt`에 기억한다. `StompAt`은 밟기가 끝나도 0으로 돌아가지 않는다(다음 밟기에서 새 값으로 덮일 뿐이다).
- **원인**: `judgedStompAt`은 **지역 필드**라 방장이 아니던 클라이언트에서는 −1 그대로다. 방장이 되면 `hasState`만 새로 읽고(`TryGetCurrent`), 지난 밟기를 "판정됨"으로 표시하지 않는다. 그래서 `state.StompAt != -1 && now >= StompAt + 충격`이 곧바로 참이 된다. `Judge` 안에는 "최근 밟기인가"를 보는 조건이 없다.
- **영향**: 방장이 바뀐 다음 프레임에 **지난 밟기 자리(몇 초~몇 분 전)에 지금 서 있는 쿠키·괴물이 죽는다**(쿠키 `HitCount=2·DeathCause.Giant`, 괴물 `DeathCause.Giant`). 주변 소품·건물도 한 번 더 맞는다(`PropsAround` → `net.Hit`). 텐트 2번·건물 4번에 무너지므로 한 단계 앞당겨질 수 있다.
- **발생 조건**: 거대 괴물이 나온 판(마녀 시간, 30%)에서 한 번 이상 밟은 뒤 방장이 나가거나 바뀔 때, 걷기 구간(`WalkEnd` 전)이면 매번. 그 자리에 사람이 없으면 "아무도 안 맞음" 로그만 남아 눈에 띄지 않는다.
- **수정 방향**: 방장이 된 첫 상태 읽기에서 `judgedStompAt = (now >= state.StompAt + StompImpactSeconds) ? state.StompAt : judgedStompAt`로 지난 밟기를 판정된 것으로 표시한다. 또는 `GiantState`에 판정 완료 번호를 두어 방장이 쓴다(형식 버전 올림). `Judge`에 `now - StompAt < 충격 + 작은 여유` 조건을 더하는 것도 안전장치가 된다.
- **영향받는 곳**: `GiantBrain`만. `GiantState` 형식을 바꾸면 `GiantPresenter`·`DestructionPresenter`·`GiantState` 시험도 함께.
- **확신**: 가능성 높음 — 코드 경로는 확인했다. 두 대 멀티로 "밟기 → 방장 나감"을 재현해야 확정된다(14장 E-1).

#### V-02 · Medium · 결과 화면 자동 복귀가 방장 교체에 약함
- **위치**: `Monster/ResultScreenController.cs` — `ShowResult`(63-70), `ShowAfterGrabKills`(72-77, 최대 5초 대기), `AutoReturnCountdown`(177-188), `OnLobbyButtonClicked`(190-197).
- **현재 구현**: 모든 클라이언트가 결과를 보이면 각자 12초 카운트다운을 시작하고, 끝나면 `OnLobbyButtonClicked`를 부른다. 그 순간 방장인 사람만 `LoadLevelForRoom(GameLobby)`을 한다. 방장 아닌 사람의 코루틴은 그냥 끝난다. `OnMasterClientSwitched`는 없다.
- **원인**: "누가 언제 돌아가게 하는가"가 클라이언트마다 따로 끝나는 지역 코루틴에 걸려 있다. 결과 표시 시각도 클라이언트마다 다르다(처형 연출 대기 최대 5초).
- **영향**: 다른 사람들의 카운트다운이 끝난 뒤, 방장 자신의 카운트다운이 끝나기 전에 방장이 나가면 새 방장의 코루틴은 이미 끝나 있다. 그러면 **아무도 대기실로 옮기지 않아 모두 결과 화면에 남는다**(ESC로 나가기만 가능). `RoomLifecycleWatcher`는 괴물 이탈만 보고, `RoomSceneFollower`는 방 씬이 그대로라 도와주지 않는다.
- **발생 조건**: 결과 화면에서 방장이 나가는 일은 흔하다. 다만 창은 "다른 사람 카운트다운 종료 ~ 방장 카운트다운 종료"(대개 0~5초)로 좁다.
- **수정 방향**: 방장이 결과를 쓸 때 `ReturnAt`(PhotonNetwork.Time 기준 복귀 시각)을 Room Prop로 함께 쓴다. 모든 클라이언트가 그 시각을 기준으로 세고, 그 시각이 지났는데 아직 맵이면 **지금 방장**이 옮긴다. `OnMasterClientSwitched`에서 남은 시간을 다시 계산한다.
- **영향받는 곳**: `GameRuleController.FinishEscape/Finish`(결과 쓰기), `NetKeys`(새 Round 키 → `RoundStateResetter`가 자동으로 지움), `RoomPropertyGuard`(방장 키 등록).
- **확신**: 가능성 높음.

#### V-03 · Medium · 개발 진단 도구 4종이 정식 빌드에서 자동 실행
- **위치**: `Dev/NetJumpProbe.cs`(25-32 부트스트랩, `LateUpdate` 53-83, `Describe` 85-92), `Dev/StallWatch.cs`(69-93), `Dev/LoadTiming.cs`(18-30, 39-45), `Dev/MasterFrameWatch.cs`(22-59).
- **현재 구현**: 네 클래스 모두 `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`로 **빌드·씬과 상관없이** 스스로 생긴다(DDOL). `#if UNITY_EDITOR`·`Debug.isDebugBuild` 조건은 `NetJumpProbe`의 네트워크 흉내 키(F9)에만 있다.
  - `NetJumpProbe.LateUpdate`: 매 프레임 원격 캐릭터마다 `$"{c.Role} actor {...}"`(enum 박싱 포함)와 `Describe(c)` 문자열을 만들고, AI마다 `$"AI {v.Id}"`·`$"route rev {...}"`를 만든다. 문자열은 `Check` 안에서 경고를 낼 때만 쓰인다. 1초마다 `FindObjectsByType<DecoyView>`도 한다.
  - `StallWatch`: PlayerLoop의 모든 단계 앞에 델리게이트를 끼우고, 배경 스레드와 Photon `EventReceived` 훅을 단다.
  - `LoadTiming`: 씬마다 `Profiler.GetTotalReservedMemoryLong` 로그.
  - `MasterFrameWatch`: 방장이 느리면 대기실에서 안내 토스트를 띄운다 — 이것은 **제품 기능**이다(§73 L6).
- **원인**: `Claude.md`는 "개발 도구(빌드 씬에 넣지 않음)"를 규칙으로 두지만, 자기 부트스트랩 클래스는 씬에 넣지 않아도 빌드에 들어가 실행된다. `BuildSceneTests`는 씬만 검사한다.
- **영향**: 모든 플레이어 PC에서 매 프레임 GC 할당이 생긴다. AI 70마리 + 원격 7명이면 프레임당 약 150개 문자열이다. 60 fps 기준 초당 수십만 바이트가 GC로 간다. §73에서 문제였던 저사양 방장 PC에서 GC 끊김이 생기기 쉽다. 정식 빌드 로그에 `[NetJump]`·`[Stall]`·`[LoadTiming]`이 계속 쌓인다.
- **발생 조건**: 항상(정식 빌드 포함).
- **수정 방향**: (1) `NetJumpProbe`: 문자열 인자를 "경고가 필요할 때만" 만들도록 `Check(Transform, IGameCharacter)`로 바꾼다. (2) 진단 부트스트랩을 `#if UNITY_EDITOR || DEVELOPMENT_BUILD`로 감싸거나 `GameSettingsSO`의 진단 스위치로 켠다. `MasterFrameWatch`의 안내 기능만 남길지는 사용자가 정한다. (3) V-18(역의존)을 함께 풀어야 `Dev`를 빌드에서 뺄 수 있다.
- **영향받는 곳**: `EscapeManager.Start`의 `StallWatch.Mark` 16곳, `RoomSceneFollower`·`RoomLifecycleWatcher`·`GameStartAuthority`의 `LoadTiming`, `Request1113NetTests.MasterFrameWatch_FlagsSlowFrames`.
- **확신**: 확인됨(코드). 실제 GC 양은 프로파일러로 재야 한다(14장 E-6).

#### V-04 · Medium · 바주카 처치가 잡기의 보호 조건을 거치지 않음
- **위치**: `Escape/EscapeAuthority.cs` `BazookaExplode`(762-804, 처치 784-788); 대상 수집 `Escape/Giant/GiantBrain.cs` `CollectTargets`(607-623); 비교 대상 `Monster/GrabKillAuthority.cs` `TryConfirm`(56-62).
- **현재 구현**: 바주카 폭발 거리 안·가림 없음이면 `AuthorityProps.SetPlayer(HitCount=2, DeathCause.Bazooka)`를 바로 쓴다. 대상은 `CollectTargets`가 고른다(탈출함·`DeathCause` 있음·부서짐 제외).
- **원인**: 잡기 확정은 `EscapeManager.IsVehicleProtected`(호박 마차 문이 닫힌 뒤·콜라 대포 비행)와 `IsDodgeInvulnerable`(회피 중)을 보고 거절한다. 바주카·거대 괴물 밟기 경로는 이 둘을 보지 않는다.
- **영향**: 마차 안에서 보호받는 쿠키, 대포로 날아가는 쿠키, 회피 중인 쿠키가 바주카에 죽는다. 잡기와 규칙이 달라 플레이어에게 일관성이 없어 보일 수 있다.
- **발생 조건**: 바주카가 탈것·회피 중인 쿠키 근처에서 터질 때.
- **수정 방향**: 기획 의도를 먼저 정한다. 보호가 맞다면 "죽일 수 있는가" 판단을 `NetSecurityRules`나 새 `KillRules`에 모아 잡기·바주카·밟기가 함께 쓴다(중복 판정 제거와 함께).
- **영향받는 곳**: `GiantBrain.Judge`(밟기), `GrabKillAuthority`, 관련 EditMode 시험.
- **확신**: 추가 확인 필요(기획).

#### V-05 · Medium · 메시지 큐 강제 켜기 6곳 (🔁 N-09)
> **정정·조치(2026-11-23)**: PUN 원문 `PhotonNetworkPart.NewSceneLoaded`(1468-1475)는 씬이 열리면 `_AsyncLevelLoadingOperation = null`로 만들고 큐를 켠다. 취소된 옛 로드를 되살리면 옛 씬이 먼저 열려 그 순간 큐가 켜지고 새 로드 참조가 사라진다(`PunSceneLoad.IsBusy`도 false). `PunSceneLoad.HoldQueueForNewestLoad`(매 프레임, `RoomSceneFollower` 실행 순서 -1000)로 새 로드가 끝날 때까지 큐를 잡아 두고, `GameManager`·`PlayerSpawner`의 강제 켜기를 지웠다. Play Mode 재현 확인(`V11FixPlan.md` 4.3).

- **위치**: `GameManager/GameManager.cs:49`(Start 무조건), `GameManager/PlayerSpawner.cs:78`(무조건), `GameManager/RoomExitController.cs:32,50`, `Lobby/RegionMove.cs:52`, `Core/RoomSceneFollower.cs:124`(복구용).
- **현재 구현·원인**: PUN은 씬을 로드하는 동안 메시지 큐를 멈췄다가 로드가 끝나면 스스로 켠다. 위 코드는 맵 씬의 `Start`에서 큐를 무조건 켠다. `PunSceneLoad`가 취소된 로드를 되살리고, `RoomSceneTransition`이 로드를 미루는 경로가 생긴 뒤로는 "중간 씬의 `Start`"가 실행될 수 있다.
- **영향**: 다음 씬으로 갈 메시지(인스턴스 생성·RPC)를 곧 사라질 씬에서 처리할 수 있다 — 캐릭터가 사라질 씬에 생겼다가 지워지거나 RPC가 받을 대상 없이 버려진다.
- **발생 조건**: 미뤄진 두 번째 로드, 되살린 로드, 방장 교체 직후의 연속 로드.
- **수정 방향**: 9차 K-04 그대로 — 큐 복구는 `RoomSceneFollower.RestoreQueueIfStuck` 한 곳에만 두고, `GameManager`·`PlayerSpawner`의 무조건 켜기는 지운다(나가기·지역 이동은 방을 떠날 때라 유지 가능).
- **영향받는 곳**: 씬 이동 전체 — `SceneSyncRules` 시험, Play Mode 씬 이동 시험 필요.
- **확신**: 추가 확인 필요(재현 시나리오가 드묾).

#### V-06 · Medium · 카메라 FOV를 4곳이 각자 저장·복원 (🔁↗ N-10)
> **정정(2026-11-23)**: 결함이 아니다 — Info로 내린다. `MonsterJarStage.cs:51`은 자기 RenderTexture 카메라라 메인 카메라와 무관하고, `ToolUser.cs:83-85`·`BazookaSkill.cs:166-174`는 매 프레임 FOV를 다시 써서 `WitchRevealCamera`가 연출을 끝내면 다음 프레임에 원래 값으로 돌아온다. 아래 원래 분석은 기록으로 남긴다.

- **위치**: `Escape/ToolUser.cs:85,175`(조준 확대), `Escape/BazookaSkill.cs:172,179`(바주카 조준), `Camera/WitchRevealCamera.cs:334,390`(마녀 연출), `Escape/MonsterJarStage.cs:51`(유리병 연출).
- **원인**: 각자 시작할 때 `baseFov`를 저장하고 끝날 때 그 값으로 되돌린다. 9차에는 2곳이었다.
- **영향**: 조준 확대 중에 마녀 연출이 시작되면, 연출이 저장한 값이 "확대된 FOV"가 된다. 연출이 끝나면 그 값으로 돌아가 **화면이 확대된 채 남거나**, 반대 순서로 연출 FOV가 남는다.
- **수정 방향**: FOV를 가진 컴포넌트를 하나 두고(`Camera_Ctrl` 또는 새 `CameraFovStack`), 각자는 "요청 우선순위·값"만 넣고 뺀다.
- **확신**: 가능성 높음(겹치는 시점은 실제로 있다: 첫 탈출 → 마녀 연출 때 조준 중인 쿠키·바주카 조준 중인 괴물).

#### V-07 · Medium · `EscapeState` 전체 전송 + `Items` 계속 증가
- **위치**: `Escape/EscapeAuthority.cs` `Commit`(2169-2175), `Escape/EscapeState.cs` `Items`(200), `Encode`(372-441); 상자 초기화 `ResetChests`(864-883)·재료 안전장치 `CreateMaterial`(529-564).
- **현재 구현**: 상태가 하나만 바뀌어도 전체를 이진으로 만들어 Room Prop에 쓰고(모두에게 보내고 서버 캐시에 남음), 방장 쪽에서 `Clone`도 한다. 아이템은 `Gone`으로 표시될 뿐 목록에서 빠지지 않는다(인덱스가 식별자라 일부러 지우지 않는 설계). 상자 초기화·재료 재생성 때마다 새 항목이 붙는다.
- **영향**: 판 후반으로 갈수록 한 번 커밋하는 크기가 커진다. AI 항목만 해도 48바이트 × 최대 10 × 쿠키 수다(탈출구가 열리면 비움). `CageMash`는 3번 누를 때마다 커밋한다. 저사양·핫스팟 환경에서 대역폭과 GC 부담이 된다(§72에서 걱정하던 것과 같은 축).
- **수정 방향**: (1) 먼저 실제 크기를 잰다(14장 E-7). (2) 크면 `Gone` 항목을 판 중간에 압축(인덱스 다시 매김 + 참조 갱신)하거나, 자주 바뀌는 부분(수리 진행·사이렌 연타)을 별도 키로 뺀다.
- **확신**: 추가 확인 필요(측정 전).

#### V-08 · Medium · 위치 기록 두 벌 (🔁 N-06)
- **위치**: `Escape/EscapeAuthority.cs` `lastPositions`·`lastPositionAt`(44, 51), `TrackPositions`(274-302, 0.2초, 액터 키); `Core/PositionHistory.cs`(0.05초 × 1.5초, ViewID 키, 모든 클라이언트).
- **원인·영향**: 같은 데이터를 다른 주기·다른 키로 두 번 모은다. 액터 키 쪽은 한 사람이 캐릭터를 둘 가지면 섞인다(오프라인 시험의 `[NetGuard]` 오경고). `IsNear`는 기록이 없으면 `true`(2109-2116)라, 새 캐릭터·방장 교체 직후에는 거리 검사가 열린다.
- **수정 방향**: 9차 K-05 그대로 — `PositionHistory` 하나로 모으고 `lastPositions`는 그 최신값을 읽는다.
- **확신**: 확인됨.

#### V-09 · Medium · 큰 클래스 비대 (🔁↗)
- **위치**: 2.2절 표.
- **원인·영향**: §47~§93의 새 규칙(추락·글라이더·하늘 대포·워프·껌·바주카·상자 초기화·투척 승인)이 거의 모두 `EscapeAuthority`에 더해졌다. 지형 질의(하늘 섬·층·천장)는 `EscapeManager`에 더해졌다. 한 파일에 여러 사람·여러 요청이 동시에 손대면 충돌이 나고, 회귀 시험 범위를 좁히기 어렵다. 규칙 판단(순수)과 Photon 쓰기(부수 효과)가 섞여 있어 EditMode 시험은 `*Rules` 정적 클래스로 우회하고 있다(그 자체는 좋은 패턴 — 11장).
- **수정 방향**: 동작을 바꾸지 않는 이동만 한다. `partial class EscapeAuthority`로 작업군별 파일 분리(아이템·건물·로켓·탈것·몬스터 스킬·이동 감시). `EscapeManager`의 지형 질의는 `EscapeGeometry`(씬 참조만 받음)로 뺀다(9차 K-07).
- **확신**: 확인됨(유지보수 위험).

#### V-10 · Medium · `EscapeManager` 정적 결합·런타임 조립 증가 (🔁↗)
- **위치**: `Escape/EscapeManager.cs` `Start`(235-271, 15종), `Unit/HideOrSeekPlayer.cs` `Awake`(374-403)·`AttachEscapeMode`(448-459, 10종), `Monster/MonsterController.cs` `Awake`(140-165, 5종), `Escape/EscapeHud.cs`(13종). 정적 사용 3.2절.
- **영향**: 컴포넌트 값(지연·반지름·색)이 상수라 조정에 코드 수정이 필요하다. 붙는 순서가 실행 순서가 되어(`Start` 순서) 조용한 의존이 생긴다(예: `DecoyBrain`보다 `DecoyPresenter`가 늦게 붙음). 결합 쪽은 "탈출 모드 밖에서도 쓰는 클래스"(Audio·Camera·Unit)가 탈출 모드의 존재를 알아야 한다.
- **수정 방향**: 9차 A-08/A-09 그대로 — (1) 항상 붙는 컴포넌트는 프리팹·씬에 미리 두고 `Init`만 코드로. (2) `HasLeftMap`·`ActionsAllowed`·`IsRidingVehicle`처럼 Room Prop만으로 답할 수 있는 질문은 정적 순수 클래스 `EscapeQuery`로 옮긴다.
- **확신**: 확인됨.

#### V-11 · Low · 같은 쿠키를 두 괴물이 RTT 안에 잡으면 둘 다 확정
- **위치**: `Monster/GrabKillAuthority.cs` `TryConfirm` — 생존 확인 `alive`(55, `RoomState.IsBroken` = 캐시), 쓰기(88), 잡은 수(91-94).
- **원인**: PUN 기본(`BroadcastPropsChangeToAll=true`)에서 방장이 쓴 Player Prop은 서버가 되돌려 줄 때까지 로컬 캐시가 옛 값이다. 이 팀도 알고 있는 규칙이다(`MonsterAssignmentAuthority.cs:17` 주석 — 괴물 목록은 그래서 `MonsterRoster.Current`를 쓴다). 처형 확정은 캐시만 본다.
- **영향**: 괴물 2명 이상인 판에서 같은 쿠키를 거의 동시에 잡으면 두 괴물 모두 `CatchCount`가 오른다(결과 화면 점수). 사망 자체는 같은 값이라 무해하다.
- **수정 방향**: `GrabKillAuthority`에 "이번 판 확정한 피해자" 집합을 두고(이미 `sceneLoaded`로 비우는 사전이 있음) 캐시보다 먼저 본다. `AuthorityProps.ExpectedPlayer(victim, HitCount)`를 읽어도 된다.
- **확신**: 가능성 높음(드묾).

#### V-12 · Low · `InteractableDoor` 정적 대기 쓰기가 씬을 넘어 남음
- **위치**: `Environment/InteractableDoor.cs` `masterPendingWrites`(32), `WriteState`(175-185), `OnRoomPropertiesUpdate`(187-200), `OnMasterClientSwitched`(202).
- **원인**: 정적 표는 "방장 교체"·"`DoorStates`가 null인 갱신을 어떤 문이 받았을 때"에만 비워진다. 방을 나가거나 씬이 바뀔 때는 비우지 않는다. 문 ID는 비어 있으면 오브젝트 이름이다.
- **영향**: 방장이 문을 쓴 직후(되돌림 확인 전) 씬이 바뀌면 그 항목이 남고, 다음 맵에서 방장이 처음 쓰는 `DoorStates`에 섞여 들어간다. 다음 맵에 같은 이름의 문이 있으면 열린 채로 시작할 수 있다. `RoundStateResetter`가 대기실에서 `DoorStates`를 null로 지우지만, 대기실에 문이 없으면 그 갱신을 받을 문이 없어 비워지지 않는다.
- **수정 방향**: `SceneManager.sceneLoaded`·`OnLeftRoom`에서 비우거나, 표를 씬 단위(문 레지스트리) 인스턴스로 옮긴다.
- **확신**: 추가 확인 필요(대기실에 `InteractableDoor`가 있는지, 맵 간 문 이름이 겹치는지 Unity 확인 — 14장 E-8).

#### V-13 · Low · 스폰 지점 `GameObject.Find` — 판정 경로에서 반복 (🔁↗ K-10)
- **위치**: `Escape/EscapeManager.cs:815`(`FallbackDropPoint`), `:822`(`IsNearCookieSpawn`), `:770`(캐시함 ✅), `Escape/Giant/GiantBrain.cs:650`, `Core/SceneSpawnPoints.cs:13`, `GameManager/PlayerSpawner.cs:51,69`, `Monster/MonsterJoinController.cs:28`.
- **영향**: `IsNearCookieSpawn`은 방장의 `EscapeAuthority.JudgeSkyFall`(335)이 **0.2초마다 쿠키마다** 부른다(하늘 섬 맵의 `skip` 식 안). `GameObject.Find`는 씬 전체 이름 검색이다. HOB처럼 오브젝트가 많은 맵에서 방장 부담이 된다.
- **수정 방향**: `EscapeManager`에 쿠키 스폰 지점 직렬화 필드 하나(에디터 빌더가 채움), 그 외는 `SceneSpawnPoints`가 씬당 1회 캐시.
- **확신**: 확인됨.

#### V-14 · Low · 자주 도는 경로의 할당 API
- **위치·내용**:
  - `Escape/ToolUser.cs:113-140` — 녹음기를 든 동안 **매 프레임** `FindObjectsByType<DecoyView>`(AI 최대 70).
  - `Escape/ToolUser.cs:397-400` — `SphereCastAll` + 람다 정렬(조준 대상 고르기).
  - `Escape/BazookaSkill.cs:109` — 조준 중 매 프레임 `RaycastAll`.
  - `Escape/EscapeManager.cs:830,854,856,867,879` — 방장 판정용 `OverlapCapsule`·`RaycastAll`(땅·천장·빈자리).
  - `Core/AuthorityProps.cs:105` — 쓸 때마다 `RemoveAll(람다)`.
  - `Lobby/GameLobbyController.cs:184`, `Monster/ResultScreenController.cs:104,139` — `PhotonNetwork.PlayerList.OrderBy`(화면 갱신 때 1회라 영향 작음).
- **수정 방향**: `NonAlloc` 버전 + 재사용 버퍼, 녹음기 대상은 `DecoyPresenter`가 가진 목록을 쓴다.
- **확신**: 확인됨(영향은 작다).

#### V-15 · Low · 방장 교체 때 날아가던 투척물이 두 번 판정될 수 있음
- **위치**: `Escape/Projectile/ProjectileSystem.cs` `Update`(146-167, `judge = authority && p.Id != 0`), `Conclude`(191-218).
- **원인**: 모든 화면이 같은 궤적을 계산하고, 판정은 "지금 방장"이 한다. 옛 방장이 결론을 내 `ToolHit`을 보낸 직후 나가면, 새 방장 화면에서 아직 끝나지 않은 같은 투척물을 다시 판정해 `ToolHit`(바주카면 `BazookaExplode`)을 한 번 더 보낼 수 있다. 반대로 옛 방장의 결론이 오기 전에 새 방장이 판정하면 둘 다 보낸다.
- **영향**: 기절·물방울 갇힘이 두 번 걸리거나 바주카가 두 번 터진다(사망은 같은 값이라 무해, 파괴는 한 번 더 맞음).
- **수정 방향**: `ToolHit`에 투척물 `Id`가 이미 실려 있다(215). 받는 쪽(`ToolHitReceiver`)과 새 방장이 "이미 끝난 Id"를 기억해 무시한다.
- **확신**: 추가 확인 필요.

#### V-16 · Low · 죽은 코드·쓰지 않는 멤버 (🔁 K-03) — 9장에 전체 목록

#### V-17 · Low · 중복 로직 — 9장에 전체 목록

#### V-18 · Low · 게임 코드 → `Dev` 역의존
- **위치**: `Escape/EscapeManager.cs:237-270`(`StallWatch.Mark` 16), `Core/VoiceChat.cs`(3), `Core/RoomSceneFollower.cs:158`·`Monster/RoomLifecycleWatcher.cs:105`·`Lobby/GameStartAuthority.cs:100`(`LoadTiming`), `GameManager/PlayerSpawner.cs:61`(`OfflineModeBootstrap.SpawnAsMonster`), `Escape/Giant/GiantBrain.cs:630`(`OfflineModeBootstrap.GiantOverride`).
- **영향**: `Dev` 폴더를 빌드에서 빼거나 조건부 컴파일로 감싸면 게임 코드가 컴파일되지 않는다. 그래서 V-03을 고치기 어렵다. 시험용 값(`SpawnAsMonster`·`GiantOverride`)이 정식 판정 코드 안에 들어 있다.
- **수정 방향**: 진단은 `Core`의 얇은 정적 `Diag.Mark(string)`(빌드에서 빈 메서드)로 감싸고, 오프라인 시험 값은 `GameSettings`의 "시험 덮어쓰기" 묶음으로 옮긴다.
- **확신**: 확인됨.

#### V-19 · Low · `GameStartAuthority` 정적 상태 (🔁 N-11)
- **위치**: `Lobby/GameStartAuthority.cs` `lastStartTime`(20), `lastMap`(132), `pendingRequester`(26).
- **영향**: 방을 나가도 남는다. 다른 방에서 3초 안에 시작하면 `AlreadyStarted`가 나온다(실제로는 거의 없음). `lastMap`(같은 맵 피하기)은 다른 방까지 이어진다 — 의도일 수 있다.
- **수정 방향**: `OnLeftRoom`(이미 있는 `MasterRequestResend.Watcher` 같은 콜백)에서 초기화.
- **확신**: 확인됨.

#### V-20~V-25 · Info — 6~8장에 근거와 함께

---

## 6. 필수 조사 항목별 상세 분석

### A. 코드 사용 현황 및 중복
- **미사용**: 9장. 선언 대비 참조 집계 후보 82개 중 인스펙터 버튼(4)·씬 배치 클래스(6)·자동 실행·확장 메서드를 걸렀다. 남은 실제 미사용은 9.1~9.2절의 37개다.
- **도달 불가 코드**: `EscapeAuthority.SearchBomb`(1510-1528) — `Handle`의 `case EscapeOp.SearchBomb`(614)가 `changed = false`만 하고 이 메서드를 부르지 않는다(수색 폭탄은 §70에서 투척으로 옮겨짐). `Initialize`의 `kitCount`·`spyExtras`(117, 183)는 계산 뒤 `_ =`로 버린다(118~175줄이 주석 처리된 옛 배치 코드).
- **복붙으로 갈라진 구현**: 9.3절. 대표는 "몸 크기"(`EscapeAuthority.BodyRadius/BodyHeight`를 `ProjectileSystem`이 빌려 씀 ✅)와 반대로, 땅 찾기(`SnapToGround`/`TryGroundBelow`/`CookieLifeStatePresenter.FallLanded`/`GiantDeathFx`/`DestructionPresenter`)가 각자 `RaycastAll` + "캐릭터 제외" 루프를 다시 쓴다.
- **불필요한 Update**: `void Update()` 117개 파일. 대부분 조건 검사 후 바로 반환하거나 주기 제한이 있다(`EscapeManager` 0.2초, `RoomSceneFollower` 0.25초, `GiantBrain` 0.25초 등 ✅). 문제 사례는 V-03(`NetJumpProbe.LateUpdate`), V-14(녹음기 조준)다.

### B. 아키텍처 및 책임 분리
- **책임 우회**: 대체로 "요청 → 방장 → Room Prop" 통로를 지킨다 ✅. 예외로 `GiantBrain`·`BazookaExplode`·`JudgeSkyFall`·`GameRuleController.WriteWitchDeaths`가 사망을 각자 `AuthorityProps.SetPlayer`로 쓴다. 사망을 쓰는 곳이 5곳(잡기·바주카·밟기·추락·마녀)으로 흩어져 "죽일 수 있는가" 규칙이 갈라졌다(V-04·V-11).
- **단일 클래스 과다 책임**: V-09.
- **Manager 간 의존**: V-10. 묶음 사이 순환은 없다 ✅.
- **캡슐화**: `RoomPropertyGuard`가 PUN 캐시(`CurrentRoom.CustomProperties`, `Player.CustomProperties`)를 직접 고친다(89, 112, 151). 조작 값을 즉시 되돌리려는 의도된 우회이고 범위가 한 클래스로 좁다(Info). `RoomExitController.OnClickBackBtn`도 나가기 직전 로컬 캐시에서 판 키를 지운다(40-41).
- **공개 범위**: `EscapeManager.MasterAuthority`/`OfflineAuthority`가 방장 권위 객체를 밖으로 내준다. 쓰는 곳은 `DecoyBrain`(AI 하늘 대포)과 `OfflineModeBootstrap`(시험 지급)뿐이다. `DevGive/DevRefill/DevClear`는 `public`이지만 `OfflineAuthority`(오프라인 + 방장)에서만 얻을 수 있다 ✅.
- **테스트 용이성**: 순수 규칙을 `*Rules` 정적 클래스(`EscapeRules`·`ChestRules`·`GiantRules`·`NetSecurityRules`·`SceneSyncRules`·`MonsterWarpRules` 등)로 빼서 EditMode 시험 409개가 붙어 있다 ✅. 방장 쓰기와 섞인 `EscapeAuthority` 메서드는 시험하기 어렵다.

### C. Unity 객체 및 리소스 관리
- **Prefab ↔ Script**: V-10. 캐릭터 프리팹 구성(Unity 확인): `HideOrSeekPlayer.prefab` = PhotonView(관찰 `HideOrSeekPlayer`, UnreliableOnChange, 소유권 Fixed) + `HideOrSeekPlayer`·`PlayerSkinApplier`·`PlayerGrabController`·`CookieLifeStatePresenter`·`SpectatorController`·`FallGuard`·이름표 `PlayerBillBoard`. 여기에 실행 중 10개가 더 붙는다. `MonsterPlayer.prefab` = PhotonView(관찰 `MonsterController`) + 3개, 실행 중 5개.
- **Scene 직접 의존**: `GameObject.Find` 8곳(V-13). `FindObjectsByType` 21곳 — `GroundCover`·`SkateFeetView`·`SkyCannonView`·`SkyCannonSkin`·`AudioListenerAnchor`·`ScreenToast`·`LoadingOverlay`는 씬당 1회 캐시 ✅. `DecoyBrain:114`·`GiantBrain:226`은 문 레지스트리(`InteractableRegistry`)가 있는데도 `FindObjectsByType<InteractableDoor>`를 쓴다(⚠️ 중복 통로). 이름 규칙 찾기는 9차와 같다(`SubSlot_`·`SubMap_`·`Spawn_Cookie_Q*`·`PlayerSpawnPos` 등).
- **Singleton·전역 상태**: 정적 `Instance/Current/Local` 41곳. 씬 싱글턴은 모두 `OnDestroy`에서 해제한다 ✅. DDOL 10개: `AudioRuntime`·`RoomPropertyGuard`·`RoomSceneFollower`·`PositionHistory`·`CharacterInteractor`·`LoadingOverlay`·`VoiceStore.Runner` + **개발 도구 3**(`LoadTiming`·`MasterFrameWatch`·`NetJumpProbe`, V-03). 정적 가변 필드 약 141개 중 확인한 위험은 V-12·V-19다. `GrabKillAuthority`·`MonsterDashLedger`는 `sceneLoaded`로 비움 ✅.
- **ScriptableObject**: V-22.
- **Instantiate/Destroy ↔ Pool**: V-23.
- **이벤트·코루틴·Invoke·비동기 정리**: `Invoke`/`async` 0. 코루틴 29곳 — 모두 자기 MonoBehaviour에서 돌아 객체와 함께 멈춘다. 다른 객체를 붙잡는 코루틴은 null 검사가 있다(`PlayerGrabController.RestoreCollisionLater:118-123` ✅). `ResultScreenController`는 `StopAllCoroutines` ✅.

### D. Unity Lifecycle 및 실행 순서
8장.

### E. Photon PUN2 멀티플레이 구조
7장.

### F. 성능 및 안정성
10장.

### G. 게임 규칙 및 상태 전이
- **단계**: `GamePhaseState.Evaluate` — `GameResult` 있으면 Result, `TimeAttackEndTime` 있으면 TimeAttack, `PrepareEndTime`이 지났으면 Hunt, 아니면 Prepare. 키가 없으면 Lobby. Room Prop만 보고 계산하므로 모든 화면이 같은 단계를 본다 ✅.
- **시작 → 준비**: `GameStartAuthority`가 `PrepareEndTime`을 넉넉히(로드 유예 + 도착 대기 120초 + 준비) 쓴다. `RoomLifecycleWatcher.StartPrepareWhenEveryoneArrives`가 모두 도착하면 준비 시간으로 줄인다 ✅(§74 C·§73 L4). `GamePhaseStarter`는 `PrepareEndTime`이 이미 있으면 아무것도 안 한다 — 정상 경로에서는 늘 있으므로 **오프라인·직접 맵 실행용 안전장치**다(Info).
- **승패 판정**: `EscapeRules.Evaluate`(순수) 한 곳 ✅. 사망 쓰기는 5곳으로 흩어짐(B절).
- **결과 → 대기실**: V-02.
- **괴물 전원 이탈**: `RoomLifecycleWatcher.OnPlayerLeftRoom` → `MonsterDepartedAt` → 지연 후 대기실. 방장 교체 시 `MonsterDepartedAt`을 다시 읽음 ✅.
- **판 초기화**: `RoundStateResetter`가 Round 키(`NetKeys.Scopes`에서 자동 수집)와 접두 키(`DR_*`)를 지우고 방을 연다. 될 때까지 매 프레임 재시도 ✅. 새 키 `Giant`·`GD`·`CharacterAssignments`도 Round로 등록돼 있다 ✅.
- **중복 실행**: `TryLaunchRocket`(`launchRequested`)·`StartWitchTimer`(`witchTimerRequested`)·`FinishEscape`(`resultRequested`)는 방장 교체 때 Room Prop에서 다시 읽거나 초기화한다 ✅. 거대 괴물 밟기만 빠졌다(V-01).

---

## 7. Photon PUN2 네트워크 구조 분석

### 7.1 확인 표(V-20)

| 확인 | 결과 | 근거 |
|---|---|---|
| `PhotonNetwork.Instantiate` | 2곳 — 자기 캐릭터만 | `PlayerSpawner.cs:82`, `MonsterJoinController.cs:36` |
| `PhotonNetwork.Destroy` | 1곳 — 방장이 "괴물이 아닌데 괴물 캐릭터를 가진" 객체 제거 | `MonsterController.cs:169-177` |
| 일반 `Instantiate`/`Destroy`로 만드는 네트워크 객체 | 없음. 일반 `Instantiate` 36곳은 모두 로컬 연출(조각·효과·UI 줄) ✅ | |
| 소유권 이전 | 0곳. 두 PhotonView 모두 `OwnershipTransfer=Fixed` ✅ | Unity 프리팹 확인 |
| 씬 PhotonView | `GameSceneCore` 프리팹 인스턴스 `sceneViewId=1`(맵 6개 모두), `GameLobbyScene` 1·2 ✅ | 씬 YAML |
| `[PunRPC]` | **9개**: `HideOrSeekPlayer` 6(`OnGrabbedByOwner`·`OnReleased`·`OnGrabRejected`·`RequestGrabKill`·`GrabKillRejected`·`RequestBreakFree`), `MonsterController` 3(`DashIntent`·`DashStarted`·`DashEnd`), `GameManager.LogMsg` — **모두 `info.Sender` 검증** ✅ | |
| RPC 대상 | 대상 RPC는 `Owner` 지정(들기·풀기·탈출 요청), 알림은 `All`/`Others`, 버퍼 RPC(`AllBuffered`) **0** ✅ — 늦게 들어온 사람에게 쌓인 RPC가 재생되는 문제 없음 | |
| `RaiseEvent` | 13곳 — 요청은 `ReceiverGroup.MasterClient`, 알림은 `All`/대상 액터. 받는 쪽 `SentByMaster`·`Sender` 확인 ✅ | `EscapeManager.OnEvent:554-612`, `Cauldron.OnEvent:89-92` |
| 요청 신뢰성 | `EscapeRequest`에 번호(`Seq`)·확인(`RequestAck`)·1초 재전송(3번)·방장 쪽 중복 제거(`RequestSeqWindow` 128) ✅. 방장이 바뀌면 다시 보내도 안전한 요청만 재전송(`IsResendSafe` — 투척·도구·버리기·연타는 버림) ✅. 문·시작 요청은 `MasterRequestResend`(3초 안 요청을 새 방장에게 다시) — 목표 상태를 보내므로 두 번 처리돼도 같다 ✅ | `EscapeManager.cs:437-536`, `EscapeNet.cs:97-146`, `MasterRequestResend.cs` |
| Room Prop 쓰기 | `AuthorityProps.SetRoom/SetPlayer`(방장만, 키 목록 `NetKeys.Scopes`) + `RoomPropertyGuard`가 남이 쓴 방장 키를 되돌림 ✅. 예외: `OfflineModeBootstrap`(오프라인), `RoomPropertyGuard` 자체 | |
| Player Prop 쓰기 | 본인 키만(`SkinIndex`·`SelectedSlot`·`HasVoice`·`LoadedScene`) — `NetKeys.Writer.Self` ✅ | |
| 씬 이동 | `OpRemoveCompleteCache` 후 `LoadLevel`(이전 씬의 인스턴스 이벤트가 새 씬에 재생되지 않음) ✅, 진행 중 로드 취소 되살리기 ✅, 미룬 로드 ✅, 방 씬 따라가기 ✅ | `RoomSceneTransition`, `PunSceneLoad`, `RoomSceneFollower` |
| 방장 교체 | `EscapeManager` 0.5초 유예 후 상태 다시 읽고 이어받기, 미룬 요청 처리 ✅. `GameRuleController`·`RoomLifecycleWatcher`·`RoundStateResetter`·`InteractableDoor` 교체 콜백 ✅. **빠진 곳: V-01, V-02, V-15** | |
| 위치 신뢰 | 잡기·AI 잡기·투척 시작점·가마솥 주장은 방장 위치 기록(`PositionHistory`)·돌진 장부(`MonsterDashLedger`)와 대조 ✅ | `GrabKillAuthority.Judge`, `EscapeAuthority.DecoyWithinReach/ThrowOriginOk`, `MonsterAssignmentAuthority.IsNearCauldron` |
| 로컬 vs 네트워크 상태 혼동 | 방장이 방금 쓴 값을 캐시에서 다시 읽는 곳: `GrabKillAuthority`(V-11), `GiantBrain.CollectTargets`의 `DeathCause`(같은 판정 주기에서는 무해). `EscapeAuthority`는 자기 `State`를 들고 있어 해당 없음 ✅. `MonsterRoster.Current`로 이미 피한 곳 ✅ | |
| 로컬로 충분한데 네트워크화된 것 | 찾지 못함. 반대로 화면 연출(조각·먼지·AI 위치)은 상태만 보내고 각자 계산한다 ✅ | |
| 네트워크화해야 하는데 로컬만 바뀌는 것 | 스태미나는 본인 화면만(방장 `StaminaWatch`는 로그만) — 의도된 설계(§46). 결과 복귀 타이머(V-02) | |

### 7.2 Master Client와 클라이언트 책임
- **방장**: 판 배치·요청 판정·AI·거대 괴물·파괴·투척 결론·사망 확정·단계 시각·결과·씬 이동·방 열기/닫기.
- **본인**: 자기 캐릭터 이동·애니메이션·조준(`PhotonView` 관찰), 돌진 예고, 들기 수락, 스태미나, 자기 Player Prop.
- **모두**: Room Prop을 읽어 같은 시각 함수로 그림(AI·거대 괴물·투척 궤적·마녀).
- **방장 선택 정책**: `MasterClientPolicy` — 가장 먼저 들어온 비괴물. 가로채면 0.5초 뒤 되찾되 10초에 3번까지 ✅.

### 7.3 Photon 위험 정리
- 방장이 한 명이고 서버 플러그인이 없다. 조작된 **방장**은 막을 수 없다 — 이 한계는 `AuditFixPlan.md` §0에서 이미 받아들였다(Info).
- 방장 PC 성능이 판 전체 판정 품질을 정한다(§73). V-03·V-13이 방장 부담을 키운다.

---

## 8. Unity Lifecycle 및 이벤트 흐름 분석

### 8.1 실행 순서
| 확인 | 결과 |
|---|---|
| `[DefaultExecutionOrder]` 7곳 | `MapLayoutRandomizer(-500)` 맵 배치 먼저 · `CarriedBodyPresenter(-50)` · `PlayerActionPose(-20)` · `CookieAimCamera(100)` · `WaterTrapMotion(200)` 이동 뒤 띄우기 · `WitchArmsDown(500)` Animator 뒤 · `WitchRevealCamera(1000)` 마지막 카메라 — 모두 의도 분명 ✅ |
| 다른 컴포넌트 초기화 순서 의존(V-24) | `HideOrSeekPlayer.Awake:396`·`MonsterController.Awake:146`이 `EscapeManager.Instance`/`IsActive`를 읽는다. 캐릭터는 씬 로드 뒤 `PhotonNetwork.Instantiate`로 생기므로 `EscapeManager.Awake`가 늘 먼저다 ✅. **씬에 캐릭터를 미리 두면 깨지는 가정**이며 코드에 주석으로만 남아 있다 |
| `EscapeManager.Start`의 `AddComponent` 순서 | 붙는 순서가 `Start` 순서가 된다(V-10). 현재는 각자 `Init`에서 상태를 읽고 `StateChanged`를 구독해 순서 의존이 없다 ✅ |
| `RuntimeInitializeOnLoadMethod` 18곳 | `BeforeSceneLoad` 4(`NetworkDefaults`·`AudioRuntime`·`GrabKillAuthority`·`MonsterDashLedger`), 나머지 `AfterSceneLoad`. 첫 씬 `Awake`에서 이들을 찾는 코드 없음 ✅ |
| 비활성화·재활성화 | `CharacterRegistry`·`InteractableRegistry`는 `OnEnable`/`OnDisable`에서 등록·해제 ✅ |
| 씬 전환 | 정적 사전은 `sceneLoaded`로 비우거나(✅) 남는다(V-12·V-19). `FracturePlayer` 정적 풀은 파괴된 항목을 걸러낸다 ✅ |
| 재접속 | 판 중에는 방이 닫혀(`IsOpen=false`) 재입장 경로가 없다. `OnJoinedRoom`에서 상태를 다시 읽는 코드는 있다(`EscapeManager`·`InteractableDoor`) ✅ |
| `OnPhotonInstantiate` | 쓰지 않는다. 생성 직후 처리는 `Awake`/`Start`에 있고 네트워크 의존은 `pv.IsMine` 분기로만 한다 ✅ |
| 메시지 큐 | V-05 |

### 8.2 이벤트 구독·해제(V-21)
- 클래스 이벤트·정적 이벤트 41쌍을 파일별로 대조했다: `StateChanged`(Escape 9곳)·`ThrowRejected`(3곳)·`LevelChanged`·`Impacted`(3곳)·`Changed`(설정 7곳)·`SpectateTargetChanged` 등 — **모두 `-=` 짝이 있다** ✅. `HeldItemPresenter`는 다시 붙을 때 `-=` 후 `+=` ✅.
- 짝이 없는 것과 판단:
  - `StallWatch:87` `sceneLoaded += 람다`, `:90` `Application.quitting += 람다` — 앱 수명 정적, 한 번만 붙음(`watcher != null` 가드) ✅. 단 V-03.
  - `LoadTiming:25` `sceneLoaded += 람다` — 부트스트랩 1회 ✅.
  - `EscapeVisuals.cs:93` `sceneUnloaded += 람다` — 가드 플래그 1회 ✅.
  - `EscMenu.cs:44,50`·`LobbyEscMenu.cs:33` — 자식 `RoomSettingsMenu`·`SettingsMenu`의 `Closed`. 같은 프리팹 안에서 함께 파괴되므로 누수 없음 ✅.
- `PhotonNetwork.AddCallbackTarget` 3곳 / `RemoveCallbackTarget` 1곳 — `Cauldron` 짝 ✅, `MasterRequestResend.Watcher`·`VoiceStore.RoomExitWatcher`는 앱 수명 정적 1회 ✅.
- `Button.onClick.AddListener` 39곳 / 해제 3곳 — 모두 자기 자식 버튼 ✅(9차와 같음).
- 파괴된 객체 콜백: `MonoBehaviourPunCallbacks`는 `OnDisable`에서 자동 해제 ✅. 정적 이벤트의 구독자는 모두 `OnDestroy`/`OnDisable`에서 해제 ✅.

---

## 9. 중복 코드와 미사용 코드 분석

> 판정 순서: 주석·문자열을 뺀 사본에서 이름 참조 수(런타임+에디터+시험) → Unity 씬·프리팹 GUID(인스펙터 배치) → 버튼 `m_MethodName` → 자동 실행·확장 메서드·인터페이스·Unity 메시지·`[PunRPC]` 제외 → 원문 확인. 같은 이름이 다른 곳에 있으면 놓칠 수 있다(거짓 음성 가능).

### 9.1 💀 죽은 기능·클래스
| 위치 | 내용 | 근거 |
|---|---|---|
| `Escape/EscapeAuthority.cs:1510-1528` `SearchBomb` | 옛 수색 폭탄 처리(도달 불가) | `Handle:614`의 `case EscapeOp.SearchBomb`가 부르지 않음. 수색 폭탄은 `Throw` 경로(§70) |
| `Escape/EscapeAuthority.cs:117,183` `kitCount`·`spyExtras` | 계산 뒤 버림 | `_ = kitCount; _ = spyExtras;` |
| `Escape/SkateVisual.cs`(46줄) | 스케이트 상자 모델 | 어떤 씬·프리팹에도 없고 `AddComponent`도 0. `SkateFeetView`가 대신 |
| `Core/GameSettingsSO.cs:114-116` 마녀 시간 최소·최대·기본 | 설정 UI 삭제(§79) 뒤 남음 | 참조 0. 온라인은 10분 고정(`RoomState.TimeAttackSeconds`) |
| `GameManager/RoomSettingsMenu.cs:76` `CurrentMinutes` | private, 참조 0 | 같은 이유 |
| `Escape/EscapeNet.cs:3-6` `EscapeNet`·`EncodeSlot` | 🔁 9차 | 파일 안 enum·구조체만 쓰임 |
| `Unit/HideOrSeekPlayer.cs:72-81` `TeleportAfter`·`TeleportRoutine` | 참조 0 | |
| `Escape/StunReceiver.cs:63` `Jail` | 감옥 풍선(§47 삭제) 흔적 | 참조 0 |

### 9.2 💀 작은 멤버(선언만, 참조 0)
`Audio/GameAudio.PlayMusic:64`🔁 · `Audio/SoundSettingsPanel.PickOutput:102`🔁 · `Core/PlayerInput.SearchBombHeld:136`·`CameraRotateReleased:173` · `Core/RoomSceneTransition.DeferredScene:16`🔁 · `Core/RoomState.HideSettingRow:95` · `Dev/OfflineModeBootstrap.itemsCleared:58` · `Environment/FountainWater.WaterMaterialIndex:23`🔁 · `Escape/BalloonAimPreview.MissColor:8` · `Escape/BazookaSkill.ModelVisible:28` · `Escape/Data/EscapeRecipeSO` 옛 필드 접근자 `ExitKind`·`CounterLabel`·`CounterItems`·`FillsCapacity`·`ExtraToolboxesPerSpy`·`MaxRequired`(96-107, 에셋 빌더가 채우는 직렬화 필드 — 9차 결정: 유지 또는 `[HideInInspector]`)🔁 · 같은 파일 `ExcludedItems:73`·`ExclusiveItems:91` 접근자(필드 자체는 `Excludes`·`IsExclusiveElsewhere`가 내부에서 씀) · `Escape/Data/EscapeTextsSO.skillBombPlaced:67` · `Escape/DecoyAI/DecoyBrain.AgentCount:107`🔁 · `Escape/EscapeAuthority.BombBlastRadius:26` · `Escape/EscapeManager.IsNearMaterialBuilding:136`·`PendingRequestCount:456`·`AdoptPending:457` · `Escape/EscapeVisuals.CreatePassenger:232`🔁 · `Escape/Giant/DestructionNet.LevelOf:39` · `Escape/Giant/FracturePlayer.Pooled:103` · `Escape/Giant/GiantPatience.WaitedSeconds:44` · `Escape/Giant/GiantPresenter.HeadPosition:54` · `Escape/Giant/GiantState.Stomping:46`·`Warping:47` · `Escape/MonsterCloset.ExitPoint:25` · `Escape/SkateFeetView.IsShowing:39` · `Escape/SkyCannonSkin.ShownVariant:20` · `Escape/SkyFallRules.GliderCatchHeight:14` · `Escape/SubMapTheme.PlateauMaterials:10` · `Escape/TwoHandGrip.Solve:86` · `Escape/VoiceStore.ClearRemote:37` · `Escape/WitchPresenter.GroundContact`·`MapCenter`·`StartPoint:78-81`🔁 · `Interaction/CharacterInteractor.HasFocus:26` · `Monster/MonsterController.HasGrabAimTarget:181` · `Monster/MonsterFirstPersonLimbs.IsLimbBone:16` · `UI/LoadingOverlay.Showing:23` · `Unit/HideOrSeekPlayer.IsRunning:649`🔁 · `Unit/PlayerActionPose.IsSwinging:62`·`IsThrowReady:73`·`HoldsThrowAim:78`·`SetHammerHold:96`.
- 🧪 시험 훅인데 시험에서도 안 씀: `ChaseAudioSettingsSO.EditorSetMaxVolume:91` · `VikingRide.EditorSetPhase:120`🔁 · `EscapeRecipeSO.EditorSetExcludedItems:87` · `ItemSO.EditorSetTwoHandGrip:84` · `DecoyBrain.EditorActivityOf:690` · `GiantSettingsSO.EditorSetSpawnChance:63` · `VoiceRecorderPanel.EditorFakeRecording:211`🔁 · `PlayerResultRow.EditorSetGiantLabel:43` · `KeyBindingsPage.EditorKeyText:170`🔁.
- ↘ 9차에서 해소: `NetSecurityRules.MaxRemoteLead`(이제 `PacketLead`가 씀), `PlayerActionPose.IsAiming`, `CharacterModelSwap.BodyRenderers`.
- **제외한 것(쓰임)**: `LobbyController.OnMakeRoomButtonClicked`·`OnRandomJoinButtonClicked`·`OnRefreshButtonClicked`(`LobbyPanel.prefab` 버튼), `GameLobbyController.OnStartGameButtonClicked`(`GameLobbyPanel.prefab`), `OpenSettings`(`LobbyScene`), `PhaseCountdownDisplay`·`GamePhaseStarter`·`MonsterDepartureBanner`·`SpectatorLabel`(`GameSceneCore.prefab`), `MonsterAssignmentAuthority`(`GameLobbyScene`), `PlayerBillBoard`(`HideOrSeekPlayer.prefab`), `HashtableCopyExtensions`(확장 메서드), `CinePuppet`(에디터 `CineHOB`가 붙임), `OfflineModeBootstrap`(에디터 `MapPlaytestDriver`가 붙임), `FallSign`·`SkyCannonView`·`SkyCannonSkin`·`SubMapTheme`·`MapLayoutRandomizer`·`RuntimeNavMeshBaker`(`HeavenOfBakery.unity` — 8 MB 넘는 씬이라 따로 확인).

### 9.3 중복 로직
| 중복 | 위치 | 권장 |
|---|---|---|
| 수평 거리 `Flat` **10벌**(9차 9) | `EscapeAuthority:1883`, `GrabKillAuthority:142`, `ToolUser:395`, `ToolAim:57`, `DecoyRules:97`, `MonsterRoomGuard:124`, `WitchShatter:386`, `WitchRevealCamera:178`, `GiantRampLinks:354`, `GiantRules.FlatDistance:145` | `VectorX.Flat/FlatDistance` 하나 |
| 캐릭터 찾기(내 것·액터·괴물 목록) **40곳**(23) | `CharacterRegistry.All` 순회 — `EscapeAuthority.MonsterOf:1611`(바로 아래에 `FindByOwner`가 있는데 같은 일을 다시 함), `SkillHud`, `StaminaHud`, `DecoyView`, `VoiceChat`, `ToolHitReceiver`, `ChaseDirector`, `PositionHistory`, `GiantBrain.CollectTargets` 등 | `CharacterRegistry.Local`·`Monsters`·`FindByOwner(actor, role)` |
| "죽일 수 있는가" 판정 5곳 | 잡기(`GrabKillAuthority`), 바주카(`EscapeAuthority.BazookaExplode`), 밟기(`GiantBrain.Judge`), 추락(`EscapeAuthority.JudgeSkyFall/FellFromSky`), 마녀(`GameRuleController.WriteWitchDeaths`) | 공통 `KillRules`(V-04·V-11) |
| 처형·부스러기 연출 3벌 | `CookieLifeStatePresenter.FollowGrabSocket:182`·`SpawnCrumbs:193`, `DecoyView.TickCaught:231`·`SpawnCrumbs:273`, `WitchFinaleStage.SpawnCrumbs:381` | 🔁 9차 D-09 |
| 땅 찾기 `RaycastAll` + 캐릭터 제외 6벌 | `EscapeManager.SnapToGround:876`·`TryGroundBelow:864`·`TryCeilingAbove:850`, `CookieLifeStatePresenter.FallLanded:320`, `GiantDeathFx:203`, `DestructionPresenter:481` | 공용 `GroundProbe`(NonAlloc) |
| `FindClipLength` 2벌 | `MonsterController:209`, `InteractableDoor:292` | 🔁 `AnimatorUtil` |
| `WhiteSprite` 2벌 | `EscapeHud:478`, `GrabAimReticle:55` | 🔁 `UiFactory` |
| SO 정적 로더 **10벌**(8) | `GameSettings`, `EscapeCatalogSO`, `EscapeTextsSO`, `SoundCatalogSO`, `MusicCatalogSO`, `ChaseAudioSettingsSO`, `VoiceChatSettingsSO`, `DanceCatalogSO`, **`GiantSettingsSO`·`DestructionRulesSO`**(새) | 🔁 `ResourceAsset<T>` |
| 문 목록 2통로 | `InteractableRegistry` vs `DecoyBrain:114`·`GiantBrain:226`의 `FindObjectsByType<InteractableDoor>` | 레지스트리 하나 |
| 스폰 지점 찾기 | `SceneSpawnPoints`(정식) vs `PlayerSpawner`·`MonsterJoinController`·`EscapeManager`·`GiantBrain` 각자 `GameObject.Find` | 🔁 D-13 |

---

## 10. 성능 및 메모리 관리 분석

| 항목 | 판정 | 내용 |
|---|---|---|
| 매 프레임 할당 | ❌ V-03 | `NetJumpProbe.LateUpdate` 문자열(정식 빌드) |
| 판정 경로 씬 검색 | ⚠️ V-13 | `IsNearCookieSpawn` → `GameObject.Find`, 0.2초 × 쿠키 수(방장) |
| 물리 질의 할당 | ⚠️ V-14 | `RaycastAll`·`OverlapCapsule`·`SphereCastAll`(+람다 정렬). `SpawnPositionFinder`·`GiantBrain.overlap`·`DecoyBrain`은 `NonAlloc` ✅ |
| 네트워크 전송량 | ⚠️ V-07 | `EscapeState` 전체 재전송, `Items` 증가. `GD`는 4비트 묶음 + 0.1초 모아 쓰기 ✅, AI 경로는 92 B 이하 ✅, 위치 동기화는 `UnreliableOnChange` ✅ |
| LINQ | ✅ | 7파일 — 대기실·결과 목록(1회)과 `Contains`(배열, 할당 없음). `Update` 안 무거운 LINQ 없음 |
| `Camera.main` | ✅ | 37곳 — Unity 2020.2부터 캐시되어 비용 작다 |
| `GetComponent` 반복 | ⚠️ 작음 | `EscapeAuthority.ApplyDecoyHits:1856`이 부를 때마다 `manager.GetComponent<DecoyBrain>()`(`DecoyBrain.Instance`가 있음), `BodyRadius/BodyHeight`가 캐릭터마다 `GetComponent` |
| 메모리 누수 | ✅ | 정적 사전은 씬 로드·방 나가기에서 비우거나 크기가 작다. `VoiceStore`의 `AudioClip.Create`는 액터당 1개, 방 나가기에서 비움 ✅ |
| NullReference 위험 | ✅ | 정적 진입점은 null 검사를 한다(`EscapeHud.Notice`, `DestructionNet.Instance`, `ProjectileSystem.Instance`). `EscapeManager.Awake`(200-211)가 레시피 없음으로 `enabled = false`가 되면 `authority`가 null로 남는다. 하지만 `OnEnable`이 불리지 않아 `MonoBehaviourPunCallbacks`의 콜백 등록 자체가 일어나지 않으므로 `OnPlayerLeftRoom`(365)·`OnEvent`(599, 607)도 불리지 않는다 ✅. 다만 `Instance`는 남으므로 정적 질의(`HasLeftMap` 등)는 `State == null`로 `false`를 돌려준다 |
| 인덱스 오류 | ✅ | 상태 접근은 `index >= 0 && < Count` 검사(`ItemDef`, `ChestPosition`, `BuildingTransform`) |
| 상태 전이 | ⚠️ | V-01·V-02 |

---

## 11. 기존 설계의 장점과 유지해야 할 구조

1. **방장 권위 + 받는 쪽 검증**: 요청은 이벤트로 방장에게, 확정은 Room Prop으로 모두에게. `AuthorityProps`(방장만 쓰기) + `RoomPropertyGuard`(되돌리기) + `NetKeys.Scopes`(키 목록 한 곳)는 보안·정합성의 뼈대다. 새 키를 넣을 때 `Scopes`만 고치면 판 초기화(`RoundStateResetter`)까지 따라온다.
2. **결정론 재생 방식**: AI 경로(`DecoyRoute`)·거대 괴물(`GiantState.Sample`)·투척(`BallisticSim`)·마녀(`WitchTimeline`)를 "시각 함수"로 만들어 위치를 보내지 않는다. 트래픽이 적고 늦게 들어온 사람도 같은 장면을 본다.
3. **순수 규칙 클래스 + EditMode 시험**: `*Rules`·`NetSecurityRules`·`SceneSyncRules`·`StartReadiness`로 판단을 빼서 시험 409개가 붙어 있다. 리팩터링할 때 이 경계를 유지해야 한다.
4. **요청 신뢰성 계층**: 번호·확인·재전송·중복 제거·방장 교체 유예·재전송 안전 분류(`IsResendSafe`)가 갖춰져 있다.
5. **씬 이동 안전장치**: `PunSceneLoad`(PUN 함정 회피) → `RoomSceneTransition`(미루기) → `RoomSceneFollower`(따라가기·큐 복구)의 한 통로. 시험이 "모든 씬 로드가 이 통로를 지난다"를 강제한다.
6. **ScriptableObject는 데이터만**: 런타임 쓰기 0.
7. **이벤트 수명 관리**: 구독·해제가 전부 짝을 이룬다.
8. **위치 주장 대조**: 잡기·AI 잡기·투척 시작점·가마솥 주장을 방장 기록과 돌진 장부로 확인한다(조작·지연 둘 다 대응).

---

## 12. 우선순위별 개선 권장 사항

| 순위 | 번호 | 조치 | 대상 | 효과 | 위험 |
|---|---|---|---|---|---|
| 1 | W-01 | 방장이 된 첫 상태 읽기에서 지난 밟기를 "판정됨"으로 표시(+ `Judge` 최근성 조건) | V-01 | 방장 교체 시 엉뚱한 사망·파괴 제거 | 낮음 |
| 2 | W-02 | 결과 복귀 시각을 Room Prop로, 지금 방장이 그 시각에 옮김 + `OnMasterClientSwitched` | V-02 | 결과 화면 멈춤 제거 | 낮음 — 새 Round 키 |
| 3 | W-03 | `NetJumpProbe` 문자열을 경고할 때만 만들기 + 진단 도구를 개발 빌드 전용으로 + `Diag` 얇은 층(V-18) | V-03·V-18 | 정식 빌드 GC·로그 제거 | 낮음 — `MasterFrameWatch` 안내 유지 여부는 결정 |
| 4 | W-04 | "죽일 수 있는가" 공통 규칙(`KillRules`) — 탈것 보호·회피 무적·이미 확정 집합 | V-04·V-11 | 규칙 일관성·잡은 수 이중 제거 | 중간 — **기획 결정 먼저** |
| 5 | W-05 | 메시지 큐 켜기를 `RoomSceneFollower` 한 곳으로 | V-05 | 씬 이동 안정 | 낮음 — 씬 이동 Play Mode 시험 |
| 6 | W-06 | FOV 소유자 하나(`CameraFovStack`) | V-06 | 화면 확대 고착 제거 | 낮음 |
| 7 | W-07 | `EscapeState` 크기 측정 → 크면 `Gone` 압축·자주 바뀌는 값 분리 | V-07 | 대역폭 | 중간 — 인덱스 참조 갱신 |
| 8 | W-08 | 위치 기록 통합(`PositionHistory`), `IsNear` 기록 없음 처리 재검토 | V-08 | 중복·오경고 제거 | 중간 — 이동 검사 시험 |
| 9 | W-09 | 투척 `Id` 끝남 기억(중복 `ToolHit` 무시) | V-15 | 방장 교체 시 이중 효과 제거 | 낮음 |
| 10 | W-10 | `InteractableDoor` 정적 표를 씬 단위로 | V-12 | 맵 간 누수 제거 | 낮음 |
| 11 | W-11 | 스폰 지점 캐시·`NonAlloc`·녹음기 대상 목록 | V-13·V-14 | 방장 부담·GC | 매우 낮음 |
| 12 | W-12 | 죽은 코드 정리(9.1·9.2) | V-16 | 읽기 쉬움 | 매우 낮음 — 직렬화 필드는 유지 |
| 13 | W-13 | 큰 클래스 `partial` 분리·`EscapeGeometry`·`EscapeQuery`·프리팹에 미리 붙이기 | V-09·V-10 | 유지보수 | 중간 — 동작 변경 없는 이동만, 회귀 시험 넓게 |
| 14 | W-14 | 중복 공용화(`Flat`·캐릭터 찾기·땅 찾기·SO 로더·연출) | V-17 | 중복 제거 | 낮음 |
| 15 | W-15 | `GameStartAuthority` 정적 값 방 나가기에서 초기화 | V-19 | 정합 | 매우 낮음 |

---

## 13. 수정 시 주의해야 할 의존 관계와 회귀 위험

| 조치 | 함께 볼 곳 | 회귀 위험 |
|---|---|---|
| W-01 | `GiantPresenter`(밟기 연출은 `StompAt`을 그대로 씀 — 바꾸지 말 것), `DestructionPresenter.StompCenter` 사용, 거대 괴물 EditMode 시험 | 판정 시점이 늦어지거나 빠지면 밟기에 아무도 안 죽음 → Play Mode로 첫 밟기 판정 확인 |
| W-02 | `GameRuleController.FinishEscape/Finish`, `NetKeys.Scopes`(Round·Master), `RoundStateResetter`, `RoomPropertyGuard` | 대기실에서 키가 안 지워지면 다음 판 결과 화면이 바로 뜸 → `Scopes`에 Round로 등록 필수 |
| W-03 | `EscapeManager.Start`의 `StallWatch.Mark` 16곳, `Request1113NetTests`, §73 진단 로그에 기대는 사용자 문서 | 조건부 컴파일 누락 시 정식 빌드 컴파일 실패 |
| W-04 | `GrabKillAuthority`, `BazookaExplode`, `GiantBrain.Judge`, `JudgeSkyFall`, `WriteWitchDeaths`, 관련 시험(`Request1031Tests`·거대 괴물·바주카) | 보호를 넓히면 "안 죽는" 버그 신고가 생길 수 있음 → 기획표 먼저 |
| W-05 | `PlayerSpawner`(스폰 직전 큐 켜기에 기대는지), `GameManager.Start`, `SceneSyncRules` 시험 | 큐가 안 켜져 캐릭터가 안 생기는 회귀 → 2대 시험 필요 |
| W-07 | `Building.ItemIndex`·`Item.A`(상자 번호) 등 **아이템 인덱스를 식별자로 쓰는 모든 곳**(`EscapeHud`·`HeldItemPresenter`·`GroundItemView`·알림 이벤트의 item 인덱스) | 압축 시 인덱스가 바뀌어 알림·화면이 엉뚱한 아이템을 가리킬 수 있음 → 형식 버전 올림 |
| W-08 | `TrackPositions`의 이동 의심·스태미나·추락 판정, `IsNear`(거리 검사 27곳), 드롭 위치 | 키를 ViewID로 바꾸면 액터 → 캐릭터 매핑 필요 |
| W-13 | 모든 탈출 모드 시험, 에디터 빌더가 `SerializedObject`로 쓰는 필드 이름 | 필드 이름을 바꾸면 씬·프리팹 직렬화가 끊김 → 이동만, 이름 유지 |

---

## 14. 추가로 Unity Editor에서 검증해야 할 항목

| # | 확인 | 절차 | 관련 |
|---|---|---|---|
| E-1 | 방장 교체 후 거대 괴물 재판정 | 빌드 + 에디터 2대, `OfflineModeBootstrap` 없이 실제 방. 마녀 시간 → 거대 괴물 등장 → 한 번 밟은 뒤 그 자리에 다른 쿠키를 세우고 방장 창을 닫는다. 새 방장 로그에 `[Giant] Stomped`가 다시 나오는지 확인 | V-01 |
| E-2 | 결과 화면 멈춤 | 2~3대. 결과 화면이 뜬 뒤 방장 아닌 쪽 카운트다운이 끝나고 나서 방장이 나간다. 남은 사람이 결과 화면에 머무는지 확인 | V-02 |
| E-3 | 바주카 보호 | 호박 마차 탑승(문 닫힘) 중·콜라 대포 비행 중·회피 중 쿠키 근처에 바주카를 쏜다 | V-04 |
| E-4 | FOV 고착 | 쿠키가 우클릭 조준 중에 첫 탈출 → 마녀 연출. 연출 뒤 FOV 값을 확인한다(바주카 조준 중 괴물도) | V-06 |
| E-5 | 메시지 큐 | `[RoomSync]` 로그를 켜고 "시작 직후 방장 교체", "대기실 로드 중 시작"을 반복해 사라질 씬에서 `Instantiate` 로그가 나오는지 본다 | V-05 |
| E-6 | 진단 도구 GC | 정식(비개발) 빌드 + Profiler 연결, AI가 많은 맵에서 `NetJumpProbe.LateUpdate`의 GC Alloc/프레임 측정 | V-03 |
| E-7 | 상태 크기 | Play Mode에서 `EscapeState.Encode().Length`를 판 시작·상자 초기화 뒤·8분 뒤에 기록(읽기 전용 `execute_code`로 가능) | V-07 |
| E-8 | 문 대기 쓰기 | `GameLobbyScene`에 `InteractableDoor`가 있는지, 맵 사이에 같은 문 이름이 있는지(`DoorId`) 확인 | V-12 |
| E-9 | EditMode 시험 | Test Runner로 409개 실행(이번에는 실행하지 않음 — 시험이 씬·에셋을 만들 수 있어 "수정 금지" 범위를 지켰다) | 전체 |
| E-10 | 마녀 시간 설정 잔재 | `GameSettings` 에셋의 `minTimeAttackMinutes` 등 값이 어디에도 쓰이지 않는지 인스펙터 확인 | V-16 |
| E-11 | `EscapeCatalogSO`의 `glideClip`·`bazookaAimClip`·`bazookaFireClip` | 에셋에 값이 있는지, 애니메이터 빌더가 직렬화 이름으로 읽는지 확인 | V-25 |

---

## 15. 조사하지 못했거나 결론을 내릴 수 없는 항목

| 항목 | 이유 | 필요한 것 |
|---|---|---|
| 멀티플레이 실제 동작(V-01·V-02·V-05·V-11·V-15) | 이 환경에서 2대 이상 실행 불가 | 14장 절차 |
| GC·프레임 시간·네트워크 전송량 수치 | 프로파일러·실측 없음 | E-6·E-7 |
| EditMode 시험 결과 | 실행하지 않음(수정 금지 범위 유지) | E-9 |
| 10차 이후 생긴 에셋의 미사용 여부 | 이번 범위는 코드·구조 중심. 스크립트 배치만 다시 셌다 | 10차 6장 방법으로 재조사 |
| 8 MB 넘는 씬 2개(`HeavenOfBakery`·`Cinematic_HeavenOfBakery`) | 전체 스캔에서 빠지고, 15개 스크립트만 따로 확인 | 큰 씬 전용 스캔 |
| `Assets/Editor` 코드 품질 | 참조 집계에만 썼고 줄 단위로 읽지 않음 | 별도 조사 |
| `Request1009Plan.md` 본문(854 KB) | 목차만 읽음 — 각 절의 의도·결정은 일부만 반영 | 필요한 절만 대조 |
| V-04 보호 규칙 | 기획 의도 문서(`GameRule.md`)와 대조하지 않음 | 사용자 결정 |

### 변경 파일 점검
- 이번 작업에서 Unity 프로젝트에 쓴 파일: **`Plan.md/research.md` 하나**(앞에 11차 본문 추가, 9·10차 본문은 부록 Z에 원문 그대로).
- 점검 방법: 작성 직전과 직후에 `Assets`·`Plan.md`·`ProjectSettings`·`Packages`·프로젝트 루트 파일 11,448개의 수정 시각·크기 서명을 비교했다(결과는 대화 기록에 남김).
- Unity 쪽에서 한 일: 읽기 전용 `execute_code`(파일 읽기·에셋 조회)와 `read_console`만. 씬 열기·저장, 에셋 가져오기, 시험 실행은 하지 않았다. Console 오류·경고는 0건이었다.

---

## 부록 A. 이번 조사 수치

| 항목 | 값 | 9차 |
|---|---|---|
| 런타임 코드 | 325파일 · 42,097줄 | 221 · 25,352 |
| 에디터·시험 | 126파일 · 31,228줄 · `[Test]` 409 | 83 · 약 23,200 |
| `AddComponent` | 166 | 89 |
| `GameObject.Find` / `FindObjectsByType` 등 / `Camera.main` | 8 / 21 / 37 | 7 / 11 / 21 |
| `transform.Find("…")` | 28 | — |
| `new GameObject(` | 112 | 52 |
| 정적 가변 필드 | 약 141 | 73 |
| `[PunRPC]` / `.RPC(` / `RaiseEvent` / `IsMasterClient` | 9 / 12 / 13 / 62(30파일) | 6 / — / 13 / 48 |
| `PhotonNetwork.Instantiate` / `Destroy` | 2 / 1 | 2 / 1 |
| `IsMessageQueueRunning = true` | 6곳 | 5 |
| `DontDestroyOnLoad` | 10 | 5 |
| `RuntimeInitializeOnLoadMethod` | 18 | 9 |
| `[DefaultExecutionOrder]` | 7 | 4 |
| `void Update()` | 117파일 | — |
| YAML 에셋 스캔 | 1,825개(8 MB 이하) + 큰 씬 2개 대상 스크립트 | 1,644 |
| 놓이지 않은 MonoBehaviour·SO | `SkateVisual` 1개(나머지는 코드·에디터가 붙임) | 0 |
| 누락 스크립트 참조 | 0 | — |

## 부록 B. 9차 조치 항목 상태

| 9차 | 내용 | 지금 |
|---|---|---|
| K-01 | 물방울 셰이더 빌드 포함 | ✅ §47 |
| K-02 | 몸 색칠·감옥 풍선 정리 | ✅ §47(흔적 `StunReceiver.Jail` 1개 — V-16) |
| K-03 | 작은 미사용 멤버 | 🔁 일부 해소, 새로 늘어남(V-16) |
| K-04 | 메시지 큐 단일화 | 🔁 안 됨(V-05) |
| K-05 | 위치 기록 통합 | 🔁 안 됨(V-08) |
| K-06 | 연출·`Flat`·캐릭터 찾기 공용화 | 🔁 안 됨, 늘어남(V-17) |
| K-07 | 큰 클래스 분리 | 🔁 안 됨, 커짐(V-09) |
| K-08 | `EscapeQuery` | 🔁 안 됨(V-10) |
| K-09 | 항상 붙는 컴포넌트 프리팹에 | 🔁 안 됨, 늘어남(V-10) |
| K-10 | 스폰 지점 직렬화 | 🔁 안 됨(V-13) |
| K-11 | FOV 소유자 | 🔁 안 됨, 2 → 4곳(V-06) |
| K-13 | SO 로더 제네릭 | 🔁 안 됨, 8 → 10벌(V-17) |
| K-14~K-17 | 에셋 정리 | ✅ §47 |
| K-18 | 큰 FBX | 이번 범위 밖 |

---

# 부록 Z. 9차 조사 보고서(2026-11-02) + 10차 보정 — 원문 보존

> 아래는 2026-11-23 11차 조사 전 `Plan.md/research.md`의 내용을 **한 글자도 바꾸지 않고** 그대로 옮긴 것이다. 그 안의 "이 문서", "현재"는 2026-11-02 시점을 가리킨다.


# 조사 보고서: TagOfChaos 구조 점검 9차 — §39~§46 이후 전수 재점검 · 미사용 코드/에셋 · 버그 위험 (2026-11-02)

> **이 문서에 대해**
> - 8차 판(2026-10-23, 911줄 — `A-xx`·`U-xx`·`D-xx` 번호)은 **`Plan.md/archive/research.2026-10-23.md`에 한 글자도 바꾸지 않고 옮겼다.** 7차 이전 번호(`R4.x`·`R5-x`·`F-xx`·`§12.x`)는 `archive/research.2026-10-12.md`에 있다. 코드 주석이 가리키는 옛 번호는 그 보관본에서 찾는다. 이 문서는 새 번호 **`N-xx`(발견)·`K-xx`(조치)** 를 쓴다.
> - 범위: `Assets/02. Scripts` 런타임 **221개 파일 · 25,352줄**, `Assets/Editor` 83개 파일(빌더·시험, 약 23,200줄)을 다시 읽었다. 8차 이후 바뀐 곳(§39~§46: AI 두뇌·캐릭터 5종·도구 개편·춤·스태미나·잡기 되돌림 판정·씬 이동 안전장치)은 줄 단위로 읽었고, 나머지는 8차 결론이 여전히 맞는지 근거 줄을 다시 확인했다.
> - 에셋은 Unity 에디터에서 직접 계산했다: YAML 에셋 1,644개(913 MB)의 GUID 참조 + `.meta`의 FBX 외부 재질 연결 9,544개 + 빌드 설정의 씬 7개 + `Resources` 폴더를 뿌리로 한 **의존성 그래프**, 버튼 `m_MethodName`, `GraphicsSettings`의 "항상 포함" 셰이더.
> - **10차 보정(2026-11-02, 같은 날)**: 사용자 지적(붓 커서)으로 미사용 에셋 조사를 다시 했다.
>   - 뿌리를 `Resources` 폴더 통째에서 "코드가 실제로 부르는 경로"로 좁혔다.
>   - Photon 폴더, `~` 원본 폴더, 3 MB 넘는 파일 209개를 실측했다.
>   - 사운드·음악 ID와 아이템 배포 목록을 대조했다.
>   - Unity에서 판 맵 목록을 확인했다.
>   - **6장 전체와 1장·8장·9장의 해당 줄을 고쳤다.** 나머지 장은 9차 그대로다.
> - **코드·에셋은 하나도 고치지 않았다**(조사만). 권장 조치는 8장에 우선순위로 적었다.
> - 표기: ✅ 문제 없음 / ⚠️ 개선 권장 / ❌ 문제 / 🐞 실제 버그 / 💀 죽은 코드 / 🧪 시험·에디터에서만 씀 / ↗ 8차보다 나빠짐 / ↘ 8차보다 나아짐.

---

## 목차

1. 한눈에 보는 결론
2. 게임 전체 구조와 실행 흐름 (현재)
3. 8차 이후 추가된 시스템 상세 해설 (어떻게 동작하는가)
4. 구조 점검 12항목
5. 미사용 코드 목록
6. 미사용 에셋 (10차 보정 — A 빌드 포함 미사용 / L 옛 `Game_` 맵 전용 / C 고아 / S 원본 폴더 / 크기 규칙)
7. 발견한 버그·위험 (구조 점검과 별개로 바로 영향이 있는 것)
8. 권장 조치 (우선순위)
9. 부록 — 조사 방법·수치·한계

---

## 1. 한눈에 보는 결론

| 영역 | 판정 | 한 줄 요약 |
|---|---|---|
| 🐞 바로 고칠 것 | ❌ 1건 | **물풍선 물방울 셰이더 `TagOfChaos/WaterBubble`이 빌드에 들어가지 않는다.** 코드가 `Shader.Find`로만 찾고(`WaterBubbleView.cs:22`), 그 셰이더를 쓰는 재질·씬·`Resources`가 없으며, "항상 포함" 목록에도 없다 → 빌드에서는 대체 재질(단순 반투명 하늘색)로 그려진다. 에디터에서는 정상이라 눈치채기 어렵다(N-01). |
| 네트워크 권위(Photon) | ✅ 우수(↘) | 방장 권위 Room Prop + 요청 이벤트 구조 유지. 8차 이후 **잡기 확정이 "괴물이 본 순간"으로 되돌려 재는 방식**(위치 기록 `PositionHistory`)으로 바뀌었고, 거절은 즉시 모두에게 알린다. RPC 6개 모두 보낸 사람 검증. Ownership 이전 0건. |
| 씬 이동 | ✅(↘) | PUN `LoadLevel`의 "진행 중 로드 취소 → 이후 로드 모두 막힘" 함정을 `PunSceneLoad`로 막았고, 모든 씬 로드가 한 통로를 지난다(시험으로 강제). 다만 **메시지 큐를 직접 켜는 곳이 5곳**으로 늘었다(N-09). |
| 죽은 코드 | ⚠️(↘) | 8차의 큰 덩어리(손 색칠·NetHold·Purge)는 정리됨. 새로 생긴 것: **몸 색칠 캔버스 전체가 사실상 죽음**(§45에서 물풍선 색칠을 없애 `ForceFillColor` 호출 0, 가루 색은 캐릭터 표에서 옴), **감옥 풍선(JailBalloon) 도구**가 어떤 상자에도 나오지 않음, 작은 멤버 약 25개(5장). |
| 미사용 에셋 | ⚠️ | 10차 재조사(6장): **빌드에 들어가지만 안 쓰는 것 ≈ 16 MB**(붓 커서 3.8 MB, Photon 데모 `Resources` 2 MB, 안 쓰는 사운드 32개 6 MB·음악 6곡 4.5 MB 등), **옛 `Game_` 맵 파이프라인 전용 ≈ 53 MB**(판에서 안 씀), **완전 고아 ≈ 28 MB**(캐릭터 Metallic/Roughness 9.2 MB·`Maps/Common/Models` 6.9 MB 등), `Assets` 안 `Source~` 원본 **≈ 909 MB**. FBX 100 MB 규칙 위반 2건(6.5). |
| 책임 분리 | ⚠️(↗) | 큰 클래스가 더 커졌다: `EscapeAuthority` 1,232 → **1,289줄**, `EscapeManager` 475 → **511줄**, `HideOrSeekPlayer` **682줄**(이동·점프·회피·춤·스태미나·들기 RPC·처형 RPC·동기화·리스폰·순간이동), `DecoyBrain` **519줄**. 위치 기록이 **두 벌**(N-06). |
| Manager 의존 | ⚠️ | `EscapeManager`가 하위 객체 11종을 알고(팬아웃 1위), `EscapeManager` 정적 멤버를 **32개 파일**이 부른다(8차 38 ↘). 서로 참조 짝 11쌍 — 모두 같은 기능 묶음 안. |
| Prefab ↔ Script | ⚠️(↗) | 런타임 `AddComponent` **89곳**(8차 75). 쿠키 9개·괴물 4개·`EscapeManager` 5개(AI 두뇌 포함)·HUD 10개가 실행 중 조립된다. |
| Scene 직접 의존 | ⚠️(↗) | `GameObject.Find` **7곳**(그중 `EscapeManager`의 쿠키 스폰 찾기가 **3곳·호출마다**), `FindObjectsByType` 11곳, `Camera.main` 21곳, 이름 규칙 찾기 29곳. |
| Singleton | ⚠️ | 정적 인스턴스/캐시 **24곳**(DDOL 5 · 씬 싱글턴 8 · SO 캐시 8 · 기타). 새로 `PositionHistory`(DDOL)·`DecoyBrain.Instance`·`DanceCatalogSO.Current`. 모두 파괴 시 해제 ✅. |
| ScriptableObject | ✅/⚠️ | 데이터 전용 원칙 유지(런타임에 SO 값을 쓰는 곳 0). "정적 `Current` 로더" 상용구가 **8벌** 반복, `EscapeRecipeSO` 옛 필드 7개 여전. |
| Lifecycle | ⚠️ | `[DefaultExecutionOrder]` 4곳(새로 `WaterTrapMotion(200)`·`WitchArmsDown(500)`) 의도 분명. 주의: **`GameManager.Start`·`PlayerSpawner`가 메시지 큐를 무조건 켠다** — PUN 씬 로드 중 일시정지와 겹칠 수 있다(N-09). |
| Event 구독/해제 | ✅ | `+=`/`-=` 전수 대조 — 해제 누락 0건(정적 이벤트 8개 포함). 람다 구독은 가드가 있는 1곳뿐. |
| Object Pool ↔ Instantiate | ✅ 충돌 없음 | 풀 4종(보이스·맵 조각·바닥 아이템·별). 가루 VFX는 프리팹 Stop Action = **Destroy 확인**(`CookieCrumbBurst.prefab`). |
| 중복 로직 | ⚠️(↗) | `Flat()` **9벌**, "로컬/액터 캐릭터 찾기" 루프 23곳, 처형 연출(소켓 따라가기·눌림·가루) **3벌**, `FindClipLength` 2벌, `WhiteSprite` 2벌, SO 로더 8벌. |

---

## 2. 게임 전체 구조와 실행 흐름 (현재)

### 2.1 폴더 규모

| 폴더 | 파일 | 줄 | 역할 | 8차 대비 |
|---|---:|---:|---|---|
| `Escape/` | 66 | 10,157 | 탈출 모드 — 상태·방장 규칙·건물·상자·로켓·아이템·도구·**AI 두뇌(DecoyAI/)**·마녀 연출·HUD | +13파일 · +1,899줄 |
| `Audio/` | 26 | 2,796 | 소리 엔진·음악·추격 북·출력 장치 | ≈ |
| `Core/` | 37 | 2,762 | 네트워크 키·권위 속성·방 상태·입력·**위치 기록·스태미나·씬 로드 안전장치** | +6파일 |
| `Monster/` | 22 | 2,285 | 괴물 조작·잡기 판정·게임 규칙·결과·관전·방장 정책·판 초기화 | +1 |
| `Unit/` | 14 | 1,638 | 쿠키 조작·애니메이션·들기·**캐릭터 모델 교체·춤·동작 층** | +3 |
| `Lobby/` | 14 | 1,589 | 로비·대기실·게임 시작·**캐릭터 배정** | +1 |
| `Environment/` | 13 | 1,136 | 문·놀이기구·분수·컨베이어 | +4 |
| `Camera/` | 6 | 835 | 3인칭·괴물 1인칭·마녀 연출·조준점 | ≈ |
| `GameManager/` | 10 | 686 | 채팅·스폰·나가기·ESC | ≈ |
| `ColorTag/` | 3 | 582 | 몸 색칠 캔버스(💀 대부분)·쿠키 생사 표시 | −1파일 |
| `UI/` | 4 | 465 | 설정 창 | ≈ |
| `Interaction/` | 5 | 370 | E 상호작용 | ≈ |
| `Dev/` | 1 | 51 | 오프라인 시험 방 | −1 |
| **합계** | **221** | **25,352** | | +15파일 · +821줄 |

### 2.2 씬 흐름

```
LobbyScene ──(방 만들기/참가, LobbyController → PunSceneLoad.Load(GameLobby))──▶ GameLobbyScene(대기실)
   ▲                                     │ 호스트 "시작" → GameStartAuthority.TryStart(방장)
   │                                     │   거절 조건: 방장 교체 중 · 이미 시작(PrepareEndTime) · 3초 안 중복
   │                                     │              · 방 씬이 이미 맵/로드 중(StartReadiness.IsRoomMoving)   ← §46 후속
   │                                     │   PrepareEndTime·맵·스파이·캐릭터 배정 기록 → 방 닫기(IsOpen=false)
   │                                     │   RoomSceneTransition.LoadLevelForRoom(맵)
   │                                     │     로드 중이면 미뤘다가 끝난 뒤(TickDeferred) · 아니면 OpRemoveCompleteCache → PunSceneLoad.Load
   │                                     ▼
   │                         맵 씬(CandyForest / ChocolateFactory / CursedCandyCarnival / Test_GingerbreadVillage / Test_HauntedBakery)
   │                           PlayerSpawner(쿠키)·MonsterJoinController(괴물) → PhotonNetwork.Instantiate
   │                           EscapeManager(모두: 상태 보기·요청) + EscapeAuthority(방장: 규칙) + DecoyBrain(방장: AI)
   │                           GameRuleController(방장) → GameResult · RoomLifecycleWatcher(괴물 이탈 → 대기실)
   │                                     ▼
   └──(RoomExitController 나가기)◀── ResultScreenController / RoomLifecycleWatcher → LoadLevelForRoom(GameLobby)
                                          대기실: RoundStateResetter가 판 키 지우고 방 다시 열기(될 때까지 매 프레임 재시도 — §46 후속)

어느 씬에서나(DontDestroyOnLoad 자기 부트스트랩): AudioRuntime · RoomPropertyGuard · RoomSceneFollower(방 씬 따라가기·큐 복구·
  취소된 로드 되살리기) · CharacterInteractor · PositionHistory(방장 위치 기록) · VoiceChat(설정된 씬만)
```

### 2.3 권위 모델 (누가 무엇을 쓰는가)

| 데이터 | 쓰는 사람 | 통로 | 검증 |
|---|---|---|---|
| 판 상태(아이템·상자·건물·로켓·탈출·폭탄·AI 목록) | 방장 | Room Prop `EscapeState`(이진 + `Revision`) | `EscapeRequest` 이벤트 → `EscapeAuthority.Handle`(거리·역할·소지품·의심 이동) |
| **AI 경로**(§44) | 방장(`DecoyBrain`) | Room Prop `DR_<id>`(경로 1개 ≤ 92 B, 형식 2) | 받는 쪽 `DecoyRouteBook.Sanitize`(맵 밖·술래방 점 제거), 방장 아닌 사람이 쓰면 `RoomPropertyGuard`가 되돌림 |
| 단계 시각·괴물 목록·결과·사망 | 방장 | `AuthorityProps.SetRoom/SetPlayer`(24곳) | `RoomPropertyGuard` |
| **처형 확정**(§46) | 방장(`GrabKillAuthority`) | `HitCount`·`DeathCause`·`CatchCount` | 괴물이 보낸 "본 순간"의 두 위치·시각을 방장 위치 기록과 대조(4.11) |
| 내 위치·애니메이션·춤 번호·조준 | 본인 | `PhotonView` + `PlayerNetworkSync`(7개 값) | 방장 0.2초 이동 속도 검사 + **스태미나 추정 검사**(로그만) |
| 스태미나 | 본인 화면만 | 없음(움직임으로 드러남) | 방장 `StaminaWatch` 추정 |
| 내 선택 칸·녹음·스킨·들어온 씬 | 본인 | Player Prop(`Writer.Self`) | `NetKeys.Scopes` |
| 들기·처형 연출 | 드는 쪽 / 괴물 | `PhotonView.RPC` | 받는 쪽 `info.Sender`·거리, 처형 거절은 방장만 보낼 수 있음 |
| 채팅 | 각자 | RPC `LogMsg` | `ChatText.Sanitize` + `ChatRateLimiter` |

---

## 3. 8차 이후 추가된 시스템 상세 해설

### 3.1 AI(미끼)가 플레이어처럼 움직이기 — `Escape/DecoyAI/` (§44)

| 클래스 | 줄 | 하는 일 |
|---|---:|---|
| `DecoyNavMesh` | 37 | 맵마다 구운 `NavMeshData`(쿠키 몸 크기: 반지름 0.45·높이 2·턱 0.45·경사 40°)를 `OnEnable`에서 등록, `Ready` 정적 플래그 |
| `DecoyHideSpot` | 28 | 창고·텐트 안 숨을 자리(정적 목록, 자리당 2마리) |
| `DecoyRules` | 94 | 순수 판단: 성격(씨앗 → 겁·배회 범위·행동 가중치), 다음 행동 고르기, 도망 시작/해제 거리, 도망 지점 점수, 춤 확률 3% |
| `DecoyRoute` | 199 | **경로 1개 = 시작 시각 + 걸음 종류 + 속도 + 점 ≤ 12개 + 달리기 끝 지점(`RunUntil`)**. `Sample(route, now)`가 순수 계산으로 위치·방향·`Moving`·`Running`을 낸다. 부호화 형식 2(형식 1도 읽음) |
| `DecoyRouteBook` | 91 | Room Prop `DR_<id>` ↔ 경로 사전(받는 쪽 점 검사) |
| `DecoyBrain` | 519 | **방장만**: 0.3초 주기로 AI를 나눠 생각(프레임당 길 찾기 4회), 행동(배회·쉬기·건물 방문·숨기·도망·춤)을 경로로 만들어 0.1초마다 모아 쓴다. 지나가는 문을 연다. 방장이 되면 남은 경로를 이어받는다(스태미나 50). 술래 위치는 `CharacterRegistry`에서 |
| `DecoyView` | 249 | **모든 화면**: 같은 경로를 `PhotonNetwork.Time`으로 따라가 그린다(위치를 보내지 않음). 바닥 높이 보정, 걷기/달리기/춤/잡힘(Held) 동작, 발소리·목소리, 잡히면 괴물 손을 따라가 눌리고 가루 |
| `DecoyPresenter` | 123 | 상태의 AI 목록 ↔ `DecoyView` 생성·삭제, 캐릭터별 템플릿 |

동작 요약: 방장이 "언제 어디서 어디로 어떤 속도로"만 정해 Room Prop에 쓰면, 모든 화면이 같은 시각 함수로 같은 위치를 계산한다. 위치 동기화 트래픽이 없고, 늦게 들어온 사람도 같은 장면을 본다. AI 스태미나(§46.4)는 방장이 경로별로 "달린 시간 → 걸은 시간 → 멈춘 시간"을 나눠 진행하고, 달리기 경로에는 **남은 스태미나로 달릴 수 있는 거리까지만** `RunUntil`을 넣는다. 그 뒤 구간은 걷기 속도로 `Sample`된다.

### 3.2 캐릭터 5종 — `Unit/CharacterModelSwap`·`PlayerSkinApplier`·`Lobby/CharacterAssignment` (§45)

- 방장이 시작 때 `CharacterAssignments`(입장 순서대로 선택 인정, 겹치면 남은 캐릭터)를 Room Prop으로 쓴다.
- 각 쿠키는 `PlayerSkinApplier.CharacterIndexOf`로 자기 번호를 정하고, `CharacterModelSwap`이 쿠키 뼈대를 `__cookie`로 이름을 바꾼 뒤 새 모델을 붙여 Humanoid 아바타를 바꾸고 `Animator.Rebind`한다. 같은 애니메이션 컨트롤러를 5종이 공유한다.
- 뼈를 캐시하는 쪽(`HeldItemPresenter`·`CarriedBodyPresenter`)은 아바타가 바뀌면 다시 읽는다.
- 가루 색은 `SkinCatalogSO.GetCrumbColors(index)` — 5종 모두 값이 있다(Unity 확인: 3·4·4·4·4색).

### 3.3 도구 개편 — `Escape/ToolUser`·`ToolAim`·`ToolHitReceiver`·`WaterBubbleView`·`WaterTrapMotion`·`Unit/PlayerActionPose` (§45)

- 사용 흐름: 본인 `ToolUser`가 조준·대상 고르기(`ToolAim.PickInCone`) → `EscapeRequest(ToolUse)` → 방장 `EscapeAuthority.ToolUse`가 사거리·대상 수(물풍선·뿅망치 1명) 확인 → `ToolHit` 이벤트(맞는 시각 `hitAt` 포함) → 모두의 `ToolHitReceiver`가 **맞은 사람 본인**에게만 기절·갇힘을 적용하고, 효과는 모두가 같은 시각에 그린다.
- 물풍선: `ToolAim.ArcPoint`로 포물선 미리보기(`BalloonAimPreview`), 비행 시간 `FlightSeconds`, 맞으면 `StunReceiver.Trap` → `WaterTrapMotion`(0.6초에 5 m 떠오름, `[DefaultExecutionOrder(200)]`) + `WaterBubbleView`(셰이더 — 7장 N-01).
- 뿅망치: 두 손 들기, 휘두르는 동작의 맞는 순간(0.32)에 명중 판정(`HammerHit` 코루틴), 3초 기절.
- 동작 층: `PlayerActionPose`가 Animator의 Action 층(상체 마스크)과 Trapped 층 가중치를 조절한다.

### 3.4 잡기 확정 — `Monster/MonsterGrabKillTrigger` → `Unit/HideOrSeekPlayer.RequestGrabKill` → `Monster/GrabKillAuthority` (§46 GK)

1. 괴물 본인 화면: 조준(구 캐스트 + 시야선) → E → `PlayGrabKill()` + RPC `RequestGrabKill(viewId, 괴물 위치, 쿠키 위치, ServerTimestamp)`를 **모두에게**.
2. 방장: `GrabKillAuthority.TryConfirm` — 공통 조건(`GrabPreconditions`: 보낸 사람이 괴물·사냥 단계·살아 있음·맵 안·간격) 뒤 `Judge`:
   - 기록이 있으면 **되돌림 판정**(`NetSecurityRules.JudgeGrabClaim`): 본 두 위치의 거리 ≤ 잡기 거리 + 0.5 m, 주장이 0.6초 이내, 쿠키 주장 위치가 방장 기록(`PositionTrack`, 0.05초 × 30칸)의 [본 시각 − 0.5초, 지금] 길에서 2 m 안, 괴물 주장 위치도 같은 검사(방장 화면의 원격 괴물은 늦으므로 **마지막 속도로 지연만큼 앞으로 늘린 길**까지 — `TryMinDistanceLeading`).
   - 기록이 없으면 옛 규칙(지금 위치 + 3 m).
3. 모든 화면: `CookieLifeStatePresenter.BeginGrabKill`(손 소켓 따라가기). 거절이면 방장이 **즉시** RPC `GrabKillRejected` → 연출 취소(자리·크기·충돌 복원), 쿠키 본인 바로 움직임, 괴물 동작·쿨다운 반환.
4. AI 잡기도 같은 원리(`EscapeAuthority.DecoyWithinReach` — 경로를 0.05초 간격으로 되짚고, 괴물 손 거리는 늘린 기록으로).

### 3.5 스태미나 — `Core/StaminaModel`·`StaminaWatch`, `Escape/StaminaHud` (§46 ST)

- `StaminaModel`(순수): 최대 100, 달리기 20/s, 회복 25/s(0.8초 지연, 걸으면 ×0.7), 0이면 35까지 달리기 금지, 회피 25. 값은 `GameSettingsSO.Stamina`.
- 쿠키 본인 `HideOrSeekPlayer`만 계산(대기실처럼 `EscapeManager`가 없으면 `Stamina == null` → 무한). 막대는 인벤토리 위(`StaminaHud`), 회피 칸 덮기(`SkillHud`), 바닥날 때 숨소리(`SoundId.CookieBreath`).
- 방장 `StaminaWatch`: 0.2초 위치 차이로 "달렸는지" 추정해 같은 규칙을 돌리고, 지쳤어야 할 때 3초 넘게 달리면 경고 로그(막지 않음).

### 3.6 씬 이동 안전장치 — `Core/PunSceneLoad`·`RoomSceneTransition`·`RoomSceneFollower`, `Lobby/GameStartAuthority`·`StartReadiness`, `Monster/RoundStateResetter` (§46 후속)

- `PunSceneLoad.Load`: PUN `LoadLevel`이 방장일 때 진행 중이던 로드를 `allowSceneActivation=false`로 버리는데, Unity에서는 그 로드가 90 %에서 멈춰 **이후 모든 로드를 막는다**. 부르기 직전 로드를 잡아 두었다가 취소됐으면 즉시 다시 허용한다. `IsBusy`는 PUN 내부 필드(`_AsyncLevelLoadingOperation`)를 리플렉션으로 읽는다(시험이 필드 존재를 확인).
- `RoomSceneTransition.LoadLevelForRoom`: 로드 중이면 미뤘다가 `TickDeferred`로 이어서.
- `GameStartAuthority.TryStart`: 방 씬이 이미 맵이거나 로드 중이면 거절. 대기실 버튼도 그동안 잠금("게임을 시작하는 중...").
- `RoundStateResetter`: 대기실 첫 프레임에 방장 쪽 `curScn` 응답이 아직 처리 전일 수 있어, 판 키 지우기·방 다시 열기를 **될 때까지 매 프레임** 재시도.

### 3.7 춤 — `Unit/Dance/DanceCatalogSO`, `PlayerAnimationDriver.PlayDance` (§44.9)

- B키: 플레이어용 가중치로 춤 하나를 골라 `Dance` 상태(Animator int `DanceId`). 움직이거나 다른 행동을 하면 멈춘다. 춤 번호는 `PlayerNetworkSync`로 전달.
- AI: 행동이 끝날 때 3% 확률로 AI용 가중치 춤(경로 `Gait.Dance`).
- 새 춤 추가 = 카탈로그 항목 + 클립(빌더 `DanceStateBuilder`가 상태를 만든다).

---

## 4. 구조 점검 12항목

각 항목: **판정 · 근거(파일:줄) · 8차 대비 · 권장**. `K-xx`는 8장 조치표 번호.

### 4.1 쓰이지 않는 메서드·변수·필드·클래스·리소스가 있는가 — ⚠️ 있음(8차보다 적음)

5장(코드)·6장(에셋)에 전부 적었다. 큰 묶음만:

| 묶음 | 규모 | 원인 |
|---|---|---|
| 💀 몸 색칠 캔버스 | `PlayerPaintCanvas` 208줄(+ `ColorPaletteSO`·`PaintStamp`·`PlayerPaintedSkin` 셰이더·`NetEventCodes.PaintStroke`) | §45에서 물풍선 색칠을 없애 `ForceFillColor`(`PlayerPaintCanvas.cs:86`) 호출 0. 남은 일은 ① 쿠키 스킨을 "빈 캔버스 합성" 셰이더로 바꿔 그리기(`:53`)와 ② 가루 색 샘플(`CookieLifeStatePresenter.cs:115`)인데, ②는 캐릭터 표에 5종 모두 가루 색이 있어 **실행되지 않는다**. 쿠키마다 512² RenderTexture 1장을 계속 들고 있다 |
| 💀 감옥 풍선 | `ToolKind.JailBalloon` 분기 8곳(`ToolUser.cs:189`, `ToolHitReceiver`, `HeldItemPresenter`, `EscapeAuthority.IsBalloon`…) + 카탈로그 아이템 | §45에서 스파이 도구 목록에서 뺐다. 카탈로그에는 남아 있지만 어떤 상자·레시피에도 들어가지 않는다(Unity 확인) |
| 💀 옛 레시피 | `EscapeRecipeSO` 필드 7개(`ExitKind`·`Mode`·`Groups`·`CounterLabel`·`CounterItems`·`FillsCapacity`·`SpyToolbox`·`ExtraToolboxesPerSpy`·`MaxRequired`) + `EscapeExitKind`·`RecipeMode` enum | 8차와 같음 — 에셋 빌더만 채움 |
| 💀 작은 멤버 | 약 25개(5.2절) — 그중 6개는 이번 §46 작업에서 생긴 것(`MaxRemoteLead`, `IsRunning`, `DeferredScene` 등) | |

### 4.2 기존 책임 분리를 무시하는 코드가 있는가 — ⚠️(↗)

| # | 근거 | 설명 | 권장 |
|---|---|---|---|
| N-02 | `Unit/HideOrSeekPlayer.cs` 682줄 | 이동 물리·점프·회피·**춤**·**스태미나**·들기 RPC 3개·**처형 RPC 2개**·동기화·리스폰·순간이동·속도 증가를 한 클래스가 한다(8차 이후 +약 100줄) | 처형 수신부(`RequestGrabKill`·`GrabKillRejected`·확정 대기)를 `CookieGrabKillReceiver`로, 춤·스태미나 입력을 `CookieLocomotion`으로 분리 |
| N-03 | `Escape/EscapeAuthority.cs` 1,289줄 | 20종 작업 + 이동 감시 + **스태미나 추정** + 재료 안전장치 + AI 잡기 되돌림 | 8차 A-04 그대로: `partial class` 작업군별 분리. 이동 감시(`TrackPositions`·`WatchStamina`·의심)는 `MovementWatch`로 |
| N-04 | `Escape/EscapeManager.cs` 511줄 | 상태 동기 + 뷰 갱신 + 요청 + 지형 질의에 **NavMesh 도달성 검사**(`IsWalkableFromSpawn`, 2026-10-31)까지 | 지형 질의 묶음을 `EscapeGeometry`로(8차 A-03) |
| A-01(계속) | `GameManager/GameManager.cs` | 이름은 게임 매니저, 하는 일은 채팅 + **시간 배율·메시지 큐 켜기**(`:48-49`) | `ChatController`로 이름 변경, 큐 조작은 제거(N-09) |
| A-02(계속) | `ColorTag/CookieLifeStatePresenter.cs` | 쿠키 생사·처형 연출이 색칠 폴더에 | `Unit/`로 |
| A-06(계속) | `Interaction/CharacterInteractor.cs:51,100` `is MonsterController` | 인터페이스 설계에 구체 타입 분기 | `IGameCharacter`에 "잡기 우선" 속성 |
| ↘ A-05 | `PlayerInput.SlotWheelDelta` | 8차의 `BrushSizeDelta` 이름 문제 해결됨 | — |
| N-05 | `Monster/` 폴더 | 게임 규칙·결과·방장 정책·판 초기화·관전이 "Monster" 폴더에 있다(방 수명 관리) | 이동은 비용이 크니 새 파일부터 `Round/`(또는 `Core/Room/`)에 |

### 4.3 Manager 간 의존성이 과도한가 — ⚠️

| 대상 | 수치 | 판정 |
|---|---|---|
| `EscapeManager` 팬아웃 | **11종**(`DecoyBrain`, `DecoyPresenter`, `EscapeAudioPresenter`, `EscapeAuthority`, `EscapeHud`, `EscapeState`, `GamePhaseState`, `MonsterRoomGuard`, `NoiseBombPresenter`, `RoomState`, `WitchPresenter`) | ⚠️ 탈출 모드의 조립자 역할이라 어느 정도는 정상. 다만 하위 객체가 다시 `EscapeManager`를 참조하는 **짝 6쌍** |
| `EscapeManager` 정적 멤버 사용 | **32개 파일**(`HasLeftMap` 11, `ActionsAllowed` 10, `IsActive` 7, `Instance` 8 — 겹침 포함) | ⚠️ 8차 A-08 그대로. Audio·Monster·Unit·Camera·GameManager까지 |
| `RoomState` 팬인 | 34 매니저류(전체 56파일) | ✅ 읽기 전용 정적 도우미 |
| `GamePhaseState.Current` | 10곳 · 매 호출 방 속성 3번 조회 | ✅ 동작 문제 없음, 매 프레임 여러 곳에서 불러 작은 낭비 |
| 서로 참조 짝 | 11쌍(`EscapeManager`↔하위 6, `EscapeHud`↔`SkillHud`·`StaminaHud`, `GameManager`↔`RoomExitController`, `MonsterController`↔`MonsterEscapeState`) | ✅ 모두 같은 묶음 안 — 묶음 사이 순환 없음 |

권장(K-08): 8차 A-08 유지 — `HasLeftMap`·`ActionsAllowed`처럼 방 속성만으로 답할 수 있는 질문은 `EscapeQuery`(정적·순수)로.

### 4.4 Prefab과 Script의 역할이 뒤섞이는가 — ⚠️(↗)

- 런타임 `AddComponent<…>` **89곳**(8차 75). 상위: `EscapeHud` 10, `HideOrSeekPlayer` 9(`CookieAudio`·`CarriedBodyPresenter`·`StunReceiver`·**`PlayerActionPose`**·`HeldItemPresenter`·`EscapeCharacterState`·`HatFlight`·`SkateVisual`·`PlayerInventory`), `EscapeManager` 5(**`DecoyBrain`** 포함), `VoiceRecorderPanel` 5, `VoiceChat` 5, `MonsterController` 4, `WitchPresenter` 4.
- 코드로 만드는 시각물: `WaterBubbleView`(구 + 매듭), `BalloonAimPreview`(LineRenderer), `StaminaHud`, `XRayMarker`, `ToolShotFx`, `MonsterJarTrophy`, 자리표시 마녀·무지개 상자.
- 판정: 프리팹을 덜 건드려 병합 충돌이 적은 장점은 그대로지만, **인스펙터에서 값을 볼 수 없는 컴포넌트가 늘었다**. `PlayerActionPose`의 수치(던지기 0.35·휘두르기 0.32)는 상수라 조정하려면 코드를 고쳐야 한다.
- 권장(K-09): 8차 A-09 유지 — 항상 붙는 컴포넌트(쿠키의 `StunReceiver`·`CookieAudio`·`CarriedBodyPresenter`·`PlayerActionPose`, 괴물 4개)는 프리팹에 미리 붙이고 `Init`만 코드로.

### 4.5 Scene에 직접 의존하는 코드가 늘어나는가 — ⚠️(↗)

| 방식 | 횟수 | 위치 |
|---|---:|---|
| `GameObject.Find(이름)` | 7 | `PlayerSpawner.cs:51,69`, `MonsterJoinController.cs:28`, `SceneSpawnPoints.cs:13`, **`EscapeManager.cs:406,451,458`**(쿠키 스폰 — 8차 2곳 → 3곳, `FallbackDropPoint`·`IsNearCookieSpawn`은 **호출마다** 찾음) |
| `FindObjectsByType` 등 | 11 | `GameLobbyController` 3, **`DecoyBrain.cs:65`(문 전체)**, `GameManager`, `MonsterAssignmentAuthority`, `VoiceRecorderPanel`, `SpectatorController`, `AudioListenerAnchor`, `IInteractable`, `GameCharacter` |
| `Camera.main` | 21 / 14파일 | 대부분 매 프레임 |
| 이름 규칙 찾기 | 29 | `EyeSocket`, `Lid`, `Model`/`SlamArm`/`Head`/`Thigh.L`(마녀), `Door_`/`ExitTrigger_`(탈출구), `Flame`/`Hatch`/`Spin`(로켓), `Map`(마녀 길), `CookieStack`, `Label`/`KeyButton`(조작키 화면) |
| `Resources.Load` 프리팹 | 2 | `DecoyBrain.cs:66`·`DecoyView.cs:226`이 쿠키 프리팹을 통째로 불러 걷기 속도·가루 설정을 읽음 |

권장(K-10): `EscapeManager`에 쿠키 스폰 지점 직렬화 필드 하나(3곳의 `GameObject.Find` 제거). `DecoyBrain`의 걷기 속도는 `GameSettingsSO`로, 문 목록은 `InteractableRegistry`에서.

### 4.6 Singleton이 남발되는가 — ⚠️ 24곳, 대부분 정당

| 종류 | 클래스 | 판정 |
|---|---|---|
| DDOL 자기 부트스트랩 | `AudioRuntime`, `RoomPropertyGuard`, `RoomSceneFollower`, `CharacterInteractor`, **`PositionHistory`**(새) | ✅ 앱 전역 서비스. `PositionHistory`는 방장만 기록하고 아니면 비운다 |
| 씬 싱글턴 | `EscapeManager`, `EscMenu`, `EscapeHud`, `WitchPresenter`, `WitchShatter`, `VoiceChat`, `VoiceRecorderPanel`, `AudioListenerAnchor`, **`DecoyBrain`**(새) | ✅ 모두 `OnDestroy`에서 해제 |
| `Local` 정적 | `PlayerInventory.Local` | ✅(8차의 `PlayerPaintCanvas.Local`은 제거됨 ↘) |
| SO 정적 캐시 | `GameSettings`, `EscapeCatalogSO`, `EscapeTextsSO`, `SoundCatalogSO`, `MusicCatalogSO`, `ChaseAudioSettingsSO`, `VoiceChatSettingsSO`, **`DanceCatalogSO`**(새) | ✅ 읽기 전용. 다만 같은 로더 코드 8벌(4.12) |
| 정적 상태 | `GameStartAuthority`(시작 시각·대기 요청·직전 맵), `MasterClientPolicy`(요청), `RoomSceneFollower`(자기 로드), `RoomSceneTransition`(미룬 씬), `PunSceneLoad`(지켜보는 로드), `GrabKillAuthority`(사전·마지막 판정), `CameraShake`, `IndoorZone` 등 73개 정적 가변 필드 | ⚠️ 씬·방이 바뀔 때 초기화하는지 개별 확인 필요. `GrabKillAuthority`는 `sceneLoaded`로 비움 ✅, `GameStartAuthority.lastMap`·`lastStartTime`은 **방을 나가도 남는다**(다른 방에서 3초 안에 시작하면 `AlreadyStarted` — 실제로는 거의 없음) |

### 4.7 ScriptableObject의 책임이 잘못 쓰이는가 — ✅/⚠️

- ✅ SO는 데이터만(설정·카탈로그·문구·경로). 런타임 SO 쓰기 0(에디터 `Editor*` 세터 제외). 새 `StaminaSettings`는 `GameSettingsSO` 안의 직렬화 묶음으로 들어가 원칙에 맞다. 조작키 변경은 SO가 아니라 PlayerPrefs ✅.
- ⚠️ "정적 `Current` + `Resources.Load` + 없으면 경고/기본값" 코드가 **8벌**(`GameSettings`, `EscapeCatalogSO`, `EscapeTextsSO`, `SoundCatalogSO`, `MusicCatalogSO`, `ChaseAudioSettingsSO`, `VoiceChatSettingsSO`, `DanceCatalogSO`). 동작은 맞지만 하나는 SO 밖(`GameSettings`), 나머지는 SO 안. → `ResourceAsset<T>.Get(path)` 제네릭 하나로(K-13).
- ⚠️ 카탈로그에 쓰이지 않는 아이템(`JailBalloon`)과 옛 레시피 필드가 남아 인스펙터가 헷갈린다(4.1).
- ⚠️ `ColorPaletteSO`는 죽은 색칠에만 쓰인다.

### 4.8 Unity Lifecycle 순서 문제가 있는가 — ⚠️ 1건 주의

| 확인 | 결과 |
|---|---|
| `[DefaultExecutionOrder]` | `CarriedBodyPresenter(-50)`, **`WaterTrapMotion(200)`**(이동 뒤 몸을 띄움), **`WitchArmsDown(500)`**(Animator 뒤 팔 내림), `WitchRevealCamera(1000)` — 모두 의도 분명 ✅ |
| Awake에서 다른 싱글턴 읽기 | `HideOrSeekPlayer.Awake`·`MonsterController.Awake`가 `EscapeManager.Instance/IsActive`를 읽는다. 캐릭터는 씬 로드 뒤 `PhotonNetwork.Instantiate`로 생기므로 `EscapeManager.Awake`가 늘 먼저 ✅(씬에 캐릭터를 미리 두면 깨지는 가정) |
| `RuntimeInitializeOnLoadMethod` | 9곳(`PositionHistory` 추가) — 첫 씬의 `Awake`보다 늦은 `AfterSceneLoad`라 첫 씬 코드가 `Awake`에서 이들을 찾으면 없다. 지금은 그런 코드 없음 ✅ |
| 스킨·모델 교체 순서 | `PlayerPaintCanvas.Start`가 `PlayerSkinApplier.Awake` 뒤를 가정(주석으로 명시). 모델 교체 뒤 뼈 캐시는 아바타 변경 감지로 다시 읽음 ✅ |
| ⚠️ N-09 **메시지 큐를 직접 켜는 곳 5곳** | `GameManager.cs:49`(Start), `PlayerSpawner.cs:78`, `RoomExitController.cs:32,50`, `RegionMove.cs:53`, `RoomSceneFollower.cs:115`. PUN은 씬 로드 동안 큐를 멈췄다가 로드가 끝나면 스스로 켠다. 위 코드는 대부분 "로드가 끝난 씬의 Start"라 평소엔 무해하지만, **미뤄진 두 번째 로드·취소된 로드를 되살린 경우**(3.6) 중간 씬의 `Start`가 큐를 켜면 다음 씬으로 갈 메시지(인스턴스 생성·RPC)를 사라질 씬에서 처리할 수 있다. → 큐 제어를 `RoomSceneFollower` 한 곳으로(K-04) |

### 4.9 Event 구독/해제가 제대로 되는가 — ✅

- 인스턴스 이벤트(`EscapeManager.StateChanged` 구독자 7곳, `PlayerAnimationDriver.StateChanged`, `MonsterController.StateChanged`): 모두 `Init`에서 구독 → `OnDestroy`에서 `manager != null` 확인 후 해제 ✅. `HeldItemPresenter`는 다시 붙을 때 `-=` 후 `+=`로 중복 방지 ✅.
- 정적 이벤트 8개(`SpectatorController` 2, `WitchPresenter.Impacted`, `KeyBindings/InputDevices/OutputDevices/AudioVolumeSettings/VoiceChatSettings.Changed`): 구독자 전부 짝 ✅.
- `SceneManager.sceneLoaded`: 정적 부트스트랩 3곳은 `-=` 후 `+=`로 중복 방지 ✅, `AudioListenerAnchor`는 OnEnable/OnDisable 짝 ✅. 람다 구독은 `EscapeVisuals.cs:93` 한 곳(가드 플래그로 1회) ✅.
- `Button.onClick.AddListener` 36곳 / 해제 3곳 — 모두 **자기 자식 버튼**이라 함께 파괴된다 ✅. `RoomListItem`·`ConfirmDialog`는 `Awake`에서 한 번만 등록해 다시 써도 중복 없음 ✅.

### 4.10 Object Pool과 Instantiate/Destroy가 충돌하는가 — ✅ 충돌 없음

| 풀 | 생성/파괴 방식 |
|---|---|
| `AudioVoicePool`(사전 생성 칸·세대 번호) · `WitchShatter`(`Stack<Piece>`, 미리 만들기) · `EscapeManager.groundPool`(`GroundItemView`, 숨김/재사용) · `StunReceiver` 별 | 짧은 효과(`ToolFx`·`ToolShotFx`·`WaterBubbleView`·`AlarmBeacon`·`NoiseBombView`·`XRayMarker`)는 매번 `new GameObject`/`Destroy`. `GameLobbyController` 목록은 매번 전부 파괴·재생성(같은 일을 하는 `UiListBuilder`가 있는데 안 씀) |

- 풀 객체를 `Destroy`하거나 파괴된 것을 풀에 돌려주는 경우 **없음** ✅.
- 가루 VFX(`CookieCrumbBurst.prefab`)는 Stop Action = **Destroy**, Loop 끔, 1초 — 코드가 지우지 않아도 사라짐 ✅(8차 A-13의 우려는 프리팹 설정으로 확인).
- 런타임 `new GameObject` 52곳 — 대부분 판 1회. 매 사용 생성하는 것은 도구 효과뿐이라 풀은 선택 사항.

### 4.11 Photon의 Ownership/RPC 구조를 무시하는가 — ✅ 잘 지킴

| 확인 | 결과 |
|---|---|
| `PhotonNetwork.Instantiate` | 2곳(쿠키·괴물 — 자기 캐릭터만) ✅ |
| `PhotonNetwork.Destroy` | 1곳(방장이 가짜 괴물 제거) ✅ |
| Ownership 이전 | 0곳 ✅ |
| `[PunRPC]` | **6개**: `HideOrSeekPlayer` 5(`OnGrabbedByOwner`·`OnReleased`·`OnGrabRejected`·`RequestGrabKill`·**`GrabKillRejected`**), `GameManager.LogMsg` — 모두 `info.Sender` 검증. `GrabKillRejected`는 방장만 받아들임 ✅ |
| `RaiseEvent` | 13곳 — 요청 → 방장, 방장 → 모두/대상. 받는 쪽 `SentByMaster`·`Sender` 확인 ✅ |
| Room Prop 쓰기 | `AuthorityProps` 24곳 + `OfflineModeBootstrap`(🧪) ✅. AI 경로 `DR_*`도 `AuthorityProps.SetRoom` ✅ |
| Player Prop 쓰기 | 본인 키만(`SkinIndex`·`SelectedSlot`·`HasVoice`·`LoadedScene`·판 초기화) ✅ |
| 위치 신뢰 | 처형은 괴물 주장을 **방장 기록과 대조**해 받아들임(조작 시 `CookieMismatch`·`MonsterMismatch`·`ClaimTooOld`) ✅ |
| ⚠️ N-06 **위치 기록 두 벌** | `EscapeAuthority.lastPositions`(액터 번호 키, 0.2초, 모든 클라이언트, 이동 검사·드롭 위치·도구 거리) ↔ `PositionHistory`(ViewID 키, 0.05초, 방장, 처형). 같은 데이터를 두 곳에서 다른 주기·다른 키로 모은다. **액터 키 쪽은 한 사람이 캐릭터 둘을 가지면 섞인다**(오프라인 시험에서 `[NetGuard]` 경고가 이것 때문) |
| ⚠️ N-07 PUN 내부 의존 | `PunSceneLoad`가 PUN의 private 필드를 리플렉션으로 읽는다 — PUN 업데이트로 이름이 바뀌면 `IsBusy`가 옛 방식(진행도)으로 떨어진다(시험 `Sources_AllSceneLoadsGoThroughPunSceneLoad`가 필드 존재를 확인하므로 업데이트 시 바로 드러남) |

### 4.12 중복 로직이 있는가 — ⚠️(↗)

| # | 중복 | 위치 | 권장 |
|---|---|---|---|
| D-10 | **수평 거리 `Flat()`** 9벌 | `EscapeAuthority:1023`, `GrabKillAuthority:115`, `ToolUser:273`, `ToolAim:57`, `MapArea`, `DecoyRules:82`, `MonsterRoomGuard:116`, `WitchShatter:287`, `WitchRevealCamera:158` | `VectorX.FlatDistance/Flat` 하나 |
| D-01(계속) | **액터로 캐릭터 찾기 / 내 캐릭터 찾기** | `CharacterRegistry.All` 순회 23곳: `SkillHud.LocalCharacter`, `CookieHole.LocalCharacter`, `StaminaHud.LocalStamina`, `DecoyView.FindMonster`, `VoiceChat.BodyOf`, `EscapeAudioPresenter.PlayOnActor`, `ToolHitReceiver.HandOf`, `NoiseBombPresenter`, `ChaseDirector` 2, `MonsterRoomGuard`, `MonsterRoomDoor`, `EscapeGate`, `DecoyBrain.CollectMonsters`… | `CharacterRegistry.Local`·`Monsters`·`FindByOwner`로 |
| D-09(계속·↗) | **처형 연출(소켓 따라가기·눌림·가루·소리)** 3벌 | `CookieLifeStatePresenter.FollowGrabSocket:188`·`SpawnCrumbs`, `DecoyView.TickCaught`·`SpawnCrumbs:202`, `WitchFinaleStage.SpawnCrumbs` | `GrabCrushPresenter`(진행도 → 크기·소리·가루) 하나를 쿠키·AI가 공유 |
| D-11 | `FindClipLength` 2벌 | `MonsterController:196`, `InteractableDoor:290` | 정적 `AnimatorUtil` |
| D-04(계속) | 코드 UI 도우미 | `EscapeHud.NewRect/NewImage/NewText/WhiteSprite`, `GrabAimReticle.WhiteSprite`(같은 코드), `VoiceRecorderPanel`, `MonsterJarTrophy`, `CutsceneFade` | `UiFactory` |
| D-12 | SO 정적 로더 8벌 | 4.7 | `ResourceAsset<T>` |
| D-13 | 스폰 지점 찾기 | `SceneSpawnPoints.TryFindClearPosition`(정식) vs `PlayerSpawner`·`MonsterJoinController`·`EscapeManager`가 각자 `GameObject.Find` | 정식 하나로 |
| D-14 | 위치 기록 | N-06 | `PositionHistory` 하나로 합치고 `lastPositions`는 거기서 읽기 |
| D-07(계속) | 목록 UI | `GameLobbyController.cs:175-179`가 `UiListBuilder`를 안 씀 | `UiListBuilder` |
| D-05·D-06·D-08(계속) | 레지스트리 2벌, 애니메이션 상태 전환 2벌, "등록 플래그" 상용구 6벌 | 8차와 같음 | 8차 권장 그대로 |

텍스트 그대로 복사된 6줄 이상 덩어리는 2곳뿐이다(`MonsterController:174`↔`HideOrSeekPlayer:337` 충돌 무시 설정, `CookieLifeStatePresenter` 안). 중복은 대부분 "같은 생각을 각자 다시 쓴" 형태다.

---

## 5. 미사용 코드 목록

> 판정: 이름 기반 전수 집계(주석 제거, 런타임 + 에디터 + 시험 전체에서 참조 수) → 씬·프리팹 GUID 참조(Unity 계산) → 버튼 `m_MethodName`(`OnMakeRoomButtonClicked`·`OnRandomJoinButtonClicked`·`OnRefreshButtonClicked`·`OnStartGameButtonClicked`·`OpenSettings`는 **씬 버튼이 부름 → 제외**) → 자동 실행(`AudioRuntime.Boot`·`NetworkDefaults.ApplyRates` — `[RuntimeInitializeOnLoadMethod]`, 제외) → 확장 메서드(`HashtableCopyExtensions.Merged` 사용 중, 제외) → 남은 후보를 직접 열어 확인.
> 런타임 MonoBehaviour·SO 스크립트는 **모두** 씬·프리팹·에셋에 놓였거나 코드가 붙인다(놓이지 않은 스크립트 0개).

### 5.1 죽은 기능 (호출 경로가 없음)

| 기능 | 근거 | 지울 때 함께 |
|---|---|---|
| 몸 색칠 | `PlayerPaintCanvas.ForceFillColor:86` 호출 0 / 가루 색 샘플은 캐릭터 표가 대신 | `PlayerPaintCanvas`(스킨 합성 재질 적용만 남기거나 통째로), `ColorPaletteSO`·팔레트 에셋, `PaintStamp`·`PlayerPaintedSkin` 셰이더, `NetEventCodes.PaintStroke`(번호는 비워 둠), `CookieLifeStatePresenter`의 샘플 분기 |
| 감옥 풍선 | 카탈로그에 있으나 배포 경로 0 | `ToolKind.JailBalloon` 분기 8곳(enum 값은 직렬화 번호라 남김), 카탈로그 아이템 |

### 5.2 작은 멤버 (선언만 있음 — 참조 0)

| 파일:줄 | 멤버 | 비고 |
|---|---|---|
| `Core/NetSecurityRules.cs:81` | `MaxRemoteLead` | §46 후속에서 생김 — `RemoteLead`가 `GrabClaimMaxAge`로 상한 |
| `Unit/HideOrSeekPlayer.cs:562` | `IsRunning` | §46 ST1 |
| `Core/RoomSceneTransition.cs:16` | `DeferredScene` | §46 후속(Play Mode 확인용으로만 썼음) |
| `Unit/PlayerActionPose.cs:32` | `IsAiming` | §45 |
| `Unit/CharacterModelSwap.cs:72` | `BodyRenderers()` | §45 |
| `Escape/DecoyAI/DecoyBrain.cs:58` | `AgentCount` | §44 |
| `Escape/EscapeNet.cs:3-6` | 클래스 `EscapeNet` + `EncodeSlot` | 파일 안 enum·구조체만 쓰임 |
| `Escape/EscapeVisuals.cs:232` | `CreatePassenger` | |
| `Escape/WitchPresenter.cs:78-81` | `GroundContact`·`MapCenter`·`StartPoint` 속성 | 필드는 내부에서 씀 |
| `Audio/GameAudio.cs:64` | `PlayMusic` | 음악은 `MusicDirector`가 직접 |
| `Audio/SoundSettingsPanel.cs:102` | `PickOutput` | |
| `Environment/FountainWater.cs:23`, `SpinPart.cs:15` | `WaterMaterialIndex`, `DegreesPerSecond` | |
| 🧪 `Environment/VikingRide.cs:120` `EditorSetPhase`, `Escape/VoiceRecorderPanel.cs:211` `EditorFakeRecording`, `UI/KeyBindingsPage.cs:170` `EditorKeyText` | 시험 훅인데 **시험에서도 안 씀** | |
| `ColorTag/ColorPaletteSO` `colorName` | 인스펙터 이름표(8차 결정: 유지) | |
| `EscapeRecipeSO` 옛 필드 7개 + `MaxRequired` | 8차 결정: 에셋 빌더가 채움 — 유지 또는 `[HideInInspector]` | |

---

## 6. 미사용 에셋 — 재조사(2026-11-02, 10차 보정)

> ✅ **조치 완료(같은 날, Request1009Plan.md §47):** 아래 A1~A6·C·L은 `_CleanupBackup/2026-11-02/`로 옮겼고(357항목, 되돌릴 수 있음), S(`Source~` 5곳, 907 MB)는 프로젝트 루트 `ArtSource/`로 옮겼다. 예외로 남긴 것은 셋이다: 빌드 씬이 쓰는 `*_Terrain_Decor` 4개, 대기실이 쓰는 Twisted 소품 3종, `MT_*` 재질. 6.5(큰 FBX)는 그대로다. 아래 표는 조치 전 조사 기록이다.

> **조사 방법.**
> - **뿌리**는 세 가지다.
>   - 빌드 설정에서 켜진 씬 7개.
>   - 코드가 `Resources.Load`로 실제로 부르는 경로 19종. 폴더 통째가 아니다. 9차는 `Resources` 폴더 전체를 뿌리로 잡는 실수를 했다.
>   - ProjectSettings가 참조하는 에셋.
> - **간선**은 YAML GUID 참조와 `.meta`의 외부 재질 연결이다.
> - **ID 수준**도 대조했다.
>   - 사운드·음악 카탈로그 항목: 코드의 `SoundId.X`·`MusicId.X`, 그리고 씬·프리팹에 직렬화된 `sound`·`click`·`hover` 값과 맞춰 봤다.
>   - 아이템: 상자·레시피 배포 목록과 맞춰 봤다.
> - **판의 맵 순서**는 Unity에서 `GameSettings.gameMapScenes`로 확인했다. 순서는 `CandyForest, Test_GingerbreadVillage, ChocolateFactory, CursedCandyCarnival, Test_HauntedBakery`다. **`Game_*` 씬은 하나도 쓰이지 않는다.**
> - 디스크 실측: `Assets` 아래 3 MB 넘는 파일 209개, `~` 폴더, Photon 폴더. 9차는 Photon을 아예 훑지 않았다.
> - 9차 6장 표의 "닿지 않는 365개 · 90.7 MB"는 아래 분류로 대체한다.

### 6.1 A — 빌드에 들어가지만 아무도 쓰지 않음 (빌드 크기에 직접 영향, 우선 정리)

| # | 에셋 | 크기 | 근거 |
|---|---|---:|---|
| A1 | `04. Prefabs/Resources/BrushCursor.prefab` + `Brush.fbx`, `ColorTag/Shaders/BrushCursorMaterial.mat` | 3.8 MB | 옛 손 색칠 붓 커서. 불러오는 코드·참조 0. `Resources` 안이라 빌드에 포함된다 |
| A1 | `Resources/UI/Button/BackArrow.png` | 1 KB | 참조 0 |
| A2 | **Photon 데모의 `Resources` 4곳**: `PhotonChat/Demos/Demo Chat/Resources`(1.7 MB·9개), `PUN/Demos/DemoAsteroids/Resources`(251 KB), `PunBasics-Tutorial/Resources`(60 KB), `DemoSlotRacer/Resources` | 2.0 MB | `Resources` 폴더는 위치와 관계없이 빌드에 들어간다. 데모 폴더 전체(`*/Demos` 3곳, **300개 · 30.9 MB**)는 게임과 무관하다. ⚠️ `PhotonUnityNetworking/Resources`(PhotonServerSettings)와 `PhotonVoice/Resources`는 **필수라 유지** |
| A3 | 사운드 카탈로그 항목 **32개**: `UiSlotSelect`(111)·`UiChat`(114)·Paint 300~303·305·`MonsterDeparted`(403)·`BoardHop`(506)·`BoardSuck`(507)·옛 탈출 장치 케이크 700~705·롤러코스터 710~714·오븐 720~724·기차 730~733·제단 740/741·`PortalClose`(744)·`LanternFlicker`(745) | 6.0 MB | 코드의 `SoundId.X` 0회, 직렬화 값 0회. `SoundCatalog`가 클립을 참조해 빌드에 포함된다. 정리할 때는 **enum 번호는 남기고**, 카탈로그 항목과 wav만 뺀다. 304 `PaintReset`은 버튼 `click: 304`로 쓰여서 제외했다 |
| A4 | 음악 `CandyForestHunt`(11)·`GingerbreadHunt`(13)·`FactoryHunt`(15)·`CarnivalHunt`(17)·`BakeryHunt`(19)·`TimeAttack`(20) | 4.5 MB | `MusicRules.cs:48`이 "쓰지 않지만 ID 번호를 지키려고 남긴다"고 명시한다. 번호는 enum이 지키므로 **카탈로그 클립은 빼도 된다** |
| A5 | 아이템 `Item_JailBalloon` | 작음 | 어떤 상자·레시피에도 없다. 코드 분기 8곳과 함께 정리한다(4.1) |
| A6 | `FinalizeStampMaterial.mat`·`PaintStamp.shader`·`PlayerPaintedSkin.shader`·`DefaultColorPalette.asset` | 작음 | 쿠키 프리팹의 `PlayerPaintCanvas`가 참조해 빌드에 들어간다. 죽은 몸 색칠(5.1)을 지울 때 같이 빠진다 |

**A 합계 ≈ 16.3 MB** (빌드 압축 전 기준).

### 6.2 L — 옛 `Game_` 맵 파이프라인 전용 (판에서 안 쓰임 · 빌드 제외 · 지우려면 에디터 도구도 같이)

`Game_<Map>` 씬은 MapSceneBuilder(맵별 통짜 FBX 배치)와 MapCompactor(결과 메시 굽기)가 만든 **1세대 맵**이다. 지금 판의 맵은 실제 모델 맵 3개와 `Test_` 2개다. 아래는 `Game_` 씬에서만 닿거나, 그 빌더만 쓰는 파일이다.

| MB | 파일 | 내용 |
|---:|---:|---|
| 8.5 | 5 | `Scenes/Maps/Game_*.unity` 5개 |
| 23.0 | 40 | `Maps/<Map>/Compact/` 5맵 — `*_COL_Boundary*`·`*_Terrain_Walkable*` 등 MapCompactor 결과 |
| 17.6 | 39 | `Maps/<Map>/Models/<Map>_<분류>.fbx`(맵별 통짜 FBX — Ground·Decoration·Effects·GameplayProps…), 그리고 `CursedCandyCarnival/Models`의 임시 소켓 재질 |
| 2.8 | 5 | `09. Environment/Escape/Models/ESC_<Map>.fbx` — 옛 탈출 장치(`CoasterExitBuilder`가 `LegacyDevice`로 지우는 대상) |
| 1.3 | 36 | `09. Environment/Twisted/Models` 18 + `04. Prefabs/Twisted` 18 — `TwistedPropPlacer`가 `Game_` 씬에만 놓는다 |
| 0.1 | 17 | `Maps/GingerbreadVillage/Materials/*GingerDim*`, `CursedCandyCarnival/Materials`, `HauntedBakery/Materials`, `Common/Doors`·`Animations`(관람차·마법 오븐) |

**L 합계 ≈ 53 MB · 142개.** 그 원본인 `Maps/Source~`(.blend, 163 MB)도 이 파이프라인용이다.

⚠️ **지우려면 함께 정리할 에디터 코드가 있다.**
- `MapSceneBuilder`, `MapCompactor`, `TwistedPropPlacer`, `GingerbreadNeonDimmer`.
- `TwistedAtmosphere`·`MapPassabilityCheck`·`MapPlaytestDriver`의 `Game_` 분기.
- 시험: `MapCompactTests`, `TwistedTests`, `BuildSceneTests`의 `Game_` 부분.

사용자 규칙("Build Map Scenes·Compact 실행 금지")과도 맞는다. 다만 1세대 맵을 다시 쓸 계획이 있으면 유지해야 하므로 **결정 필요**다.

### 6.3 C — 아무도 쓰지 않음 (빌드 제외 · 에디터 도구도 안 씀 · 삭제 안전)

| MB | 파일 | 에셋 | 확인 내용 |
|---:|---:|---|---|
| 9.2 | 8 | `Animation/Characters/<4종>/*_Metallic.png`·`*_Roughness.png` | §45에서 만들었지만 `CHR_*.mat`이 쓰지 않는다. `CharacterBuilder`는 `_Metallic`을 0으로만 설정한다. 재질에 연결할 계획이 없으면 삭제 |
| 6.9 | 97 | `Maps/Common/Models/*.fbx` | Blender에서 소품을 하나씩 내보낸 것. 맵별 통짜 FBX에 이미 합쳐져 있다. 코드·씬 참조 0(8차 "빌더 입력" 판단 정정 — 경로를 쓰는 코드 없음) |
| 4.7 | 1 | `Maps/ChocolateFactory/Generated/CHO_Bld_Cogworks_Interior_NoBelt.asset` | 예전 생성 메시. 지금 프리팹은 다른 메시를 쓴다. 참조 0 |
| 3.3 | 1 | `Maps/CursedCandyCarnival/Models/GyroDrop/GD_GyroDrop.fbx` | `CarnivalMapAssets.BuildGyroDrop`은 부품 4개(`GD_Platform`·`Tower`·`Ring`·`Crown`)만 불러온다. 통짜 FBX는 참조 0 |
| 2.1 | 1 | `08. Resources/LobbySceneBackGround.png` | 로비는 `LobbySceneBackGround_Twisted.png`를 쓴다(`TwistedAtmosphere.cs:22`). 원본은 참조 0 |
| 0.1 | 5 | `09. Environment/Escape/Models/ITEM_CandyCell_*.fbx` 4 + `08. Resources/ItemIcons/Icon_CandyCell_Orange.png` | 재료 프리팹은 `CF_Lollipop_*.fbx`로 만든다(`CandyForestAssets.cs:229`). FBX는 대체 경로라 쓰이지 않는다 |
| 0.1 | 20 | `07. Expression/얼굴1~5_*.png` | 참조 0. 지금 표정은 다른 방식이다. 파일 이름이 한글이라 경로 문제 위험도 있다 |
| 작음 | 4 | `04. Prefabs/Maps/CandyForest/CF_Lollipop_*.prefab` | 빌더가 만들지만 맵·아이템이 쓰지 않는다(아이템은 `ITEM_CandyCell_*`) |
| 작음 | 5 | `05. Materials/Character/Cookie_BaseSkin_B~D` + 색 텍스처 | `CharacterBuilder`는 `_A`만 쓴다 |
| 작음 | 3 | `ColorTag/Shaders/BrushStampMaterial.mat`·`EraseStampMaterial.mat`·`PaintErase.shader` | 옛 손 색칠 |
| 작음 | 2 | `06. Physics/PlayerNoFriction.physicMaterial`·`_tmp` | 참조 0. 시험 드라이버는 실행 중에 직접 만든다 |
| 작음 | 4 | `_TerrainAutoUpgrade/*.terrainlayer` | Unity가 자동 변환하며 남긴 것. 지형 참조 0 |
| 작음 | 1 | `Maps/HauntedBakery/Materials/M_Glow_Yellow_HauntedBakery.mat` | `Game_HauntedBakery`도 쓰지 않는다 |
| 1.8 | 2 | `Scenes/Maps/Test/Test_ChocolateFactoryBuildings.unity` + `M_CHO_PreviewGround.mat` | §41 건물 확인용 씬. 확인이 끝났다면 삭제 후보(`ChocolateFactoryBuildingsScene` 도구와 함께) |

**C 합계 ≈ 28 MB · 154개.**

목록에서 **제외(오탐)**한 것:
- `TagOfChaos.Scripts.asmdef`: 필수다.
- `09. Environment/Shaders/WaterBubble.shader`: 쓰이지 않는 것이 아니라 **빌드에서 빠지는 버그**다(N-01).
- `SoundSettingsPanel.prefab`: `SoundSettingsInstaller`가 만들고 시험이 검사하는 원본이다.
- `03. SO/Maps/CandyForestLayout.asset`: 캔디숲 빌더의 위치표다.
- 빌드 제외 `Test_CandyForest`·`Test_ChocolateFactory`·`Test_CursedCandyCarnival`: 실제 맵 빌더의 원본 틀이다.

### 6.4 S — `Assets` 안의 원본·작업 파일 (Unity가 가져오지 않음 · 빌드 영향 0 · 저장소·디스크만 차지)

| 크기 | 위치 | 내용 |
|---:|---|---|
| **430 MB** | `09. Environment/CandyForest/Source~` (178개) | 캔디숲 실제 모델 원본(.blend 분할본 + 중간 FBX) |
| **190 MB** | `Maps/CursedCandyCarnival/Source~` (89개) | 놀이공원 놀이기구 원본(Horse·Entrance·Viking.blend…) |
| **163 MB** | `Maps/Source~` (88개) | 1세대 `Game_` 맵 .blend — 6.2 L의 원본 |
| **126 MB** | `10. Audio/Source~` (528개) | 소리 원본·생성 스크립트 |
| 0.3 MB | `Maps/*`·`09. Environment/*` 안의 `.json`·`README.md` 80개 | Blender 내보내기 메타·설명 |

`~`로 끝나는 폴더는 Unity가 무시하므로 게임에는 영향이 없다. 합계 약 **909 MB**는 `Assets` 밖(예: 프로젝트 루트 `ArtSource/`)으로 옮기는 것을 권장한다. 그러면 백업·복제가 가벼워진다. `Maps/Source~`는 L을 정리할 때 함께 결정한다.

### 6.5 크기 규칙 위반 (미사용은 아님)

- **FBX 100 MB 규칙 위반 2건**:
  - `Maps/ChocolateFactory/Models/Buildings/CHO_Bld_MacaronWheel.fbx` **133 MB**.
  - `CHO_Bld_Gear.fbx` **115 MB**.
  - 생성 메시 `Generated/CHO_Bld_MacaronWheel_Exterior.asset`도 **101 MB**다.
- 프리팹은 FBX에서 문·내부·소켓만 쓰고, 외벽은 생성 메시(**정점 77만 개**)를 쓴다. FBX 안의 원래 외벽 메시는 빌드에 들어가지 않는다. 그래서 디스크 규칙 문제이면서 동시에 **실행 성능 위험**(외벽 한 채가 정점 77만 개)이다.
- 같은 폴더의 다른 건물 FBX도 63~84 MB로 한계에 가깝다.

### 6.6 코드 쪽 재확인

- 런타임 `MonoBehaviour` 중 빌드 씬·프리팹에 붙어 있지 않은 46종을 하나씩 확인했다. **모두** 코드가 `AddComponent`하거나 `[RuntimeInitializeOnLoadMethod]`로 만든다. **붙일 곳 없는 죽은 컴포넌트는 0개**다.
- 죽은 코드는 5장 그대로다: 몸 색칠 캔버스, 감옥 풍선, 옛 레시피 필드, 작은 멤버 약 25개.

### 6.7 정리 순서 제안 (모두 사용자 확인 후 진행 — 삭제는 되돌리기 어려움)

1. **A1·A2·C**: 참조 0이 확인된 것. 지워도 동작이 바뀌지 않는다. A2는 `Demos` 폴더째 지운다. 약 32 MB(빌드 2 MB+3.8 MB 감소).
2. **A3·A4**: 카탈로그 항목과 wav/ogg만 뺀다. enum은 유지한다. 빌드 10.5 MB 감소.
3. **A5·A6**: 5.1 죽은 코드 정리와 한 묶음으로 한다. 코드 변경이 있으므로 시험으로 확인한다.
4. **L**: 1세대 맵을 다시 쓸지 결정한 다음, 에디터 도구·시험과 함께 정리한다.
5. **S**: `Source~` 4곳을 `Assets` 밖으로 옮긴다.
6. **6.5**: 큰 건물 FBX를 다시 내보내고(분할·감량), 외벽 생성 메시를 LOD로 낮춘다.

---

## 7. 발견한 버그·위험

| # | 등급 | 내용 | 근거 | 권장 |
|---|---|---|---|---|
| N-01 | 🐞 **버그** | 물풍선 물방울 셰이더가 빌드에 없다. `Shader.Find("TagOfChaos/WaterBubble")`는 셰이더가 재질·씬·`Resources`에서 참조되거나 Graphics Settings "항상 포함"에 있어야 빌드에 들어간다. 지금은 둘 다 아니어서 빌드에서는 `EscapeVisuals.NewMaterial`의 대체(투명 하늘색 Standard)로 보인다 | `WaterBubbleView.cs:8,22`, 의존성 그래프에서 닿지 않음, `GraphicsSettings.m_AlwaysIncludedShaders`는 내장 6개뿐 | `Resources/`에 `WaterBubble.mat`을 두고 `Resources.Load`로 쓰거나, 셰이더를 직렬화 필드로 받기(K-01) |
| N-09 | ⚠️ 위험 | 메시지 큐를 켜는 곳이 5곳 — 씬 로드 중 PUN의 일시정지와 겹치면 사라질 씬에서 메시지를 처리할 수 있다 | 4.8 | 큐 제어 단일화(K-04) |
| N-06 | ⚠️ 위험 | 위치 기록 두 벌, 액터 키 쪽은 한 사람이 캐릭터 둘이면 섞여 이동 검사·스태미나 추정이 엉뚱한 경고를 낸다(실제 게임에선 1인 1캐릭터라 시험에서만) | 4.11 | ViewID 키 하나로(K-05) |
| N-10 | ⚠️ 위험 | `ToolUser`와 `WitchRevealCamera`가 같은 카메라의 FOV를 각자 저장·복원 — 8차 A-12 그대로 | `ToolUser.cs:47-49,102`, `WitchRevealCamera.cs:292-293,349` | FOV 소유자 하나(K-11) |
| N-11 | 낮음 | `GameStartAuthority`의 정적 `lastStartTime`·`lastMap`이 방을 나가도 남는다 | 4.6 | 방을 나갈 때 초기화 |
| N-12 | 낮음 | 쿠키마다 쓰지 않는 512² 색칠 RenderTexture(약 1 MB) + 합성 셰이더 | 5.1 | 색칠 제거 시 함께 |

---

## 8. 권장 조치 (우선순위)

| 순위 | 번호 | 조치 | 효과 | 위험 |
|---|---|---|---|---|
| 1 ✅ | K-01 | **물방울 셰이더를 빌드에 포함** — §47 CL3: GraphicsSettings "항상 포함"에 추가, `BuildSceneTests.RuntimeFoundShaders_AreAlwaysIncluded`(재질을 `Resources`에 두거나 직렬화 참조) | 빌드에서 §45 물방울이 의도대로 보임 | 매우 낮음 |
| 2 | K-04 | 메시지 큐 켜기를 `RoomSceneFollower` 한 곳으로(`GameManager`·`PlayerSpawner`의 무조건 켜기 제거) | 씬 이동 안정성 | 낮음 — 씬 이동 Play Mode 시험 필요 |
| 3 | K-05 | 위치 기록 통합(`PositionHistory`를 모든 클라이언트·ViewID 키, `lastPositions`는 그 마지막 값) | 중복 제거, 시험 거짓 경고 제거 | 중간 — 이동 검사·드롭 위치 시험 |
| 4 ✅ | K-02 | 죽은 몸 색칠·감옥 풍선 정리(5.1) + 6.1 A5·A6 — §47 CL4 완료 | 약 300줄·셰이더 3·RT 1장/쿠키 감소 | 낮음 — 쿠키 스킨이 합성 셰이더를 쓰므로 원래 재질로 되돌리는 확인 필요 |
| 5 | K-03 | 작은 미사용 멤버 정리(5.2, 이번 작업에서 생긴 6개 포함) | 읽기 쉬움 | 매우 낮음 |
| 6 | K-06 | 처형 연출 공용화(D-09) + `Flat` 공용화(D-10) + 캐릭터 찾기(D-01) | 중복 제거 | 낮음 |
| 7 | K-07 | 큰 클래스 분리(N-02·N-03·N-04) — 동작 변화 없는 이동만 | 유지보수 | 중간 — 회귀 시험 넓게 |
| 8 | K-08~K-13 | 8차 A-08~A-11 유지 + SO 로더 제네릭(K-13) + FOV 소유자(K-11) | 구조 | 낮음~중간 |
| ✅ §47 | K-14 | 6.1 A1·A2(붓 커서·`BackArrow`·Photon `Demos` 3폴더) + 6.3 C 전체 삭제 | 빌드 −5.8 MB, 저장소 약 −60 MB | 매우 낮음(참조 0 확인) — **사용자 확인 후** |
| ✅ §47 | K-15 | 6.1 A3·A4 — 안 쓰는 사운드 32개·음악 6곡을 카탈로그에서 빼고 파일 삭제(enum 번호 유지) | 빌드 −10.5 MB | 낮음 — 카탈로그 시험 |
| ✅ §47 | K-16 | 6.2 L — 옛 `Game_` 맵 파이프라인(씬 5·Compact·통짜 FBX·Twisted 소품 + 에디터 도구·시험) 정리 | 저장소 −53 MB(+ `Maps/Source~` 163 MB) | 중간 — 1세대 맵을 다시 쓸 계획이 없을 때만. **사용자 결정** |
| ✅ §47 | K-17 | 6.4 S — `Source~` 4곳(약 909 MB)을 `Assets` 밖으로 이동 | 프로젝트 가벼워짐 | 매우 낮음(Unity가 무시하는 폴더) |
| 결정 | K-18 | 6.5 — `CHO_Bld_MacaronWheel`(133 MB)·`CHO_Bld_Gear`(115 MB) FBX 재내보내기, 외벽 생성 메시(정점 77만) 감량 | 규칙 준수·실행 성능 | 중간 — 원본 Blender 작업 필요 |

---

## 9. 부록 — 조사 방법·수치·한계

| 항목 | 값 |
|---|---|
| 런타임 코드 | 221파일 · 25,352줄(`Assets/02. Scripts`) |
| 에디터·시험 | 83파일 · 약 23,200줄(`Assets/Editor`) |
| YAML 에셋 스캔 | 1,644파일 · 913 MB(Photon 제외), `.meta` 외부 참조 9,544개. 10차 보정에서 Photon 647파일(69.9 MB)·`~` 폴더 4곳(약 909 MB)·3 MB 넘는 파일 209개 실측 추가 |
| GUID 표 | 2,926개 |
| 빌드 씬 | 켜짐 7 / 꺼짐 3 |
| 닿는 에셋 | 2,279(10차 보정 뿌리 기준) |
| 미사용 분류(10차 보정) | A 빌드 포함 미사용 ≈ 16.3 MB · L 옛 `Game_` 전용 142개 ≈ 53 MB · C 고아 154개 ≈ 28 MB · S 원본 ≈ 909 MB · 작업 파일 80개 0.3 MB |
| `AddComponent` | 89 |
| `GameObject.Find` / `FindObjectsByType` / `Camera.main` / 이름 찾기 | 7 / 11 / 21 / 29 |
| 정적 가변 필드 | 73 |
| `[PunRPC]` / `RaiseEvent` / `AuthorityProps.Set*` / `IsMasterClient` | 6 / 13 / 24 / 48(24파일) |

**한계**
- 의존성 그래프는 직렬화 참조만 본다. 코드의 문자열 로드(`Resources.Load`는 뿌리에 포함), `Shader.Find`, 이름 찾기는 따로 확인했다. Addressables는 쓰지 않는다.
- 10차 보정 전에는 `Resources` 폴더 전체를 뿌리로 잡아, 그 안의 안 쓰는 파일(붓 커서 등)을 놓쳤다. 지금은 코드의 `Resources.Load` 경로 19종만 뿌리로 잡는다. `Resources`의 하위 폴더를 문자열로 조합해 부르는 코드가 새로 생기면 이 목록도 고쳐야 한다.
- "닿지 않음"은 "빌드에 안 들어감"이다. 에디터 빌더(`MapSceneBuilder` 등)의 입력일 수 있어 삭제 판단은 사용자 몫이다.
- 미사용 멤버는 이름 기반이라 같은 이름이 다른 곳에 있으면 놓칠 수 있다(거짓 음성). 거짓 양성은 직접 열어 걸렀다.
- 런타임 동작(성능 계측·메모리 프로파일)은 이번 범위가 아니다.
