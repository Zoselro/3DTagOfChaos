# TagOfChaos 코드 구조 · 객체지향 4가지 특성 · Steam 이전 조사 (2026-11-26)

> 조사만 했다. 게임 프로젝트의 코드·씬·에셋·문서는 하나도 바꾸지 않았다.
> 근거: 2026-11-26 Play Mode를 멈춘 상태의 작업 트리에서 받은 스크립트 전부(런타임 `Assets/02. Scripts` 381개 · 47,497줄, 에디터·시험 `Assets/Editor` 포함 546개), `Plan.md/research.md`(11차 감사, 2026-11-23), `Request1009Plan.md`(§70·§72·§105·§108·§111 등), `NetSecurityPlan.md`, `Claude.md`.
> 수치는 정규식으로 센 값이다(주석은 뺐다). ±몇 개 오차가 있을 수 있다.

---

## 0. 요약

| 질문 | 답 |
|---|---|
| 어떻게 동작하나 | **방장(Master Client) 권위 + 방 속성 상태 저장 + 시각 함수 재생** 구조다. 모든 판정은 방장 PC가 하고, 결과는 Photon 방 속성(Room Property)에 써서 모두가 읽는다. AI·거대 괴물·투척물·마녀는 위치를 보내지 않고 "공용 시계로 계산하는 함수"로 모든 화면이 똑같이 그린다. |
| 객체지향 4가지를 지켰나 | **대체로 지켰다(기능 단위로는 잘 지킴, 중심 클래스 몇 개가 크게 어긋남).** 추상화(인터페이스 51개·순수 규칙 클래스)와 다형성(교체 가능한 규칙·연출 단계)은 좋다. 캡슐화는 데이터 구조체·텍스트 SO의 공개 필드와 정적 전역 상태가 약하다. 상속은 얕고 조합 위주로 적절하다. 가장 큰 예외는 `EscapeAuthority`(2,354줄, 요청 38종을 `switch`로 처리)와 도구 종류 `switch`(4개 파일 36곳)다. |
| Steam으로 옮기려면 | Photon을 직접 쓰는 파일이 **115개**다. 할 일은 크게 9가지: ① 전송 계층 ② 방 속성 대신 방장이 복제하는 상태 저장소 ③ 플레이어 속성 ④ 공용 시계 ⑤ 방장 이전 ⑥ 씬 동기화 ⑦ 캐릭터 생성·소유권·위치 동기화 ⑧ 로비·매칭 ⑨ 음성. 지금 구조(방장 권위, 상태를 모두가 가진 사본, 시각 함수 재생, 순수 규칙)는 **P2P 방장 방식인 Steam과 잘 맞는다.** 게임 규칙은 거의 그대로 두고 네트워크 아랫단만 바꾸는 방식(4~8주)이 현실적이다. |

---

## 1. 규모

| 도메인 | 파일 | 줄 | 비고 |
|---|---|---|---|
| Escape | 176 | 26,773 | 탈출 모드 전체(상자·건물·탈출구·로켓·도구·AI·거대 괴물·마녀·지옥 변신·투척) — 전체의 56% |
| Core | 49 | 3,593 | 네트워크 공통(속성 키·권위 쓰기·씬 이동·시계·위치 동기화)·입력·설정·음성 |
| Monster | 32 | 3,499 | 술래 이동·돌진·잡기 판정·방장 정책·판 수명·결과 |
| Audio | 28 | 2,896 | 배경음·효과음·추격음·출력 장치 |
| Unit | 18 | 2,083 | 쿠키 이동(`HideOrSeekPlayer`)·애니메이션·스킨·춤 |
| Lobby | 16 | 2,091 | 로비·방 목록·대기실·시작·강퇴·지역 이동 |
| 그 외 | 62 | 6,562 | UI·Environment·GameManager·Camera·Dev·Interaction·ColorTag·Cinematic |
| **합계** | **381** | **47,497** | 시험 59개 파일, `[Test]` 545개 |

**큰 클래스(500줄 이상)**: `EscapeAuthority` 2,354 · `EscapeManager` 931 · `HideOrSeekPlayer` 813 · `MonsterController` 779 · `DecoyBrain` 691 · `GiantBrain` 687 · `EscapeState` 611 · `HeldItemPresenter` 578 · `DestructionPresenter` 557.

**타입**: 클래스 486(MonoBehaviour 190 · ScriptableObject 19 · 정적 130 · 추상 13 · sealed 125) · 인터페이스 51 · 구조체 63 · enum 72.

---

## 2. 어떻게 동작하나

### 2.1 씬과 판 하나의 흐름

```
LobbyScene ──(방 만들기·참가)──▶ GameLobbyScene(대기실)
   가마솥에 들어가 술래 신청 → 방장 MonsterAssignmentAuthority가 0.4초 모아 입장 순으로 확정
   호스트 "시작" → GameStartAuthority(방장이 아니면 MasterRequestResend로 방장에게 요청)
      → 방장이 판 시작 값(준비 끝 시각·맵·배치·스파이·캐릭터)을 AuthorityProps.SetRoom으로 한 번에 씀
      → RoomSceneTransition → PunSceneLoad (모두 같은 맵으로)
맵 씬
   EscapeManager.Awake/Start : 상자·건물·탈출구 연결, EscapeAuthority 생성, 하위 연출 15종을 AddComponent
   PlayerSpawner / MonsterJoinController : PhotonNetwork.Instantiate(쿠키·술래)
   RoomLifecycleWatcher(방장) : 모두 도착 → 준비 시간 확정, 술래 이탈 → 대기실로
   요청 : 누른 사람 EscapeManager.Request → (방장) EscapeAuthority.Handle / (그 외) RaiseEvent(번호) → 방장이 확인·중복 제거 → Handle
         → 상태가 바뀌면 Commit : EscapeState 전체를 byte[]로 Room Prop에 씀 → 모두 ApplyState로 화면을 맞춤
   GameRuleController(방장) : EscapeRules.Evaluate → 마녀 → GameResult
   ResultScreenController : 12초 뒤 대기실로
```

### 2.2 누가 무엇을 정하나(권위)

| 영역 | 정하는 쪽 | 퍼지는 통로 |
|---|---|---|
| 탈출 모드 상태(아이템·상자·건물·탈출구·로켓·탈것·함정…) | 방장 `EscapeAuthority` | 요청 이벤트 → Room Prop `EscapeState`(전체 이진, 형식 v15) |
| 사망·탈출·잡힌 횟수 | 방장 | Player Prop(`HitCount`·`DeathCause`…), `AuthorityProps.SetPlayer` |
| 잡기 | 방장 `GrabKillAuthority`(위치 기록·돌진 장부로 되감아 검증) | RPC 요청 → Player Prop |
| AI(미끼) | 방장 `DecoyBrain` | Room Prop `DR_<id>`(경로) → `DecoyView`가 시각 함수로 그림 |
| 거대 괴물·파괴 | 방장 `GiantBrain`·`DestructionNet` | Room Prop `Giant`·`GD` |
| 투척물 | 방장 승인 | `ProjectileSpawn` 이벤트 → 모든 화면이 `BallisticSim`으로 같은 궤적 |
| 캐릭터 이동 | **본인(소유자)** | `OnPhotonSerializeView`(`NetworkTransformSync`) — 방장은 이상만 감지 |
| 방장 자리 | `MasterClientPolicy`("술래가 아닌 사람 중 가장 먼저 들어온 사람") | `SetMasterClient` + 되찾기 |

### 2.3 설계의 뼈대(유지할 장점)

1. **방장 권위 + 검증**: 요청은 방장에게만 가고, 확정은 `AuthorityProps`(방장만 쓰기)로 쓰며, `RoomPropertyGuard`가 남이 쓴 값을 되돌린다.
2. **모두가 상태 사본을 가진다**: `EscapeState`가 방 속성에 통째로 있어서, 방장이 바뀌면 새 방장이 이어받는다(`EscapeAuthority.Adopt`). 늦게 들어온 사람도 바로 같은 상태를 본다.
3. **시각 함수 재생**: AI 경로(`DecoyRoute`), 거대 괴물(`GiantState.Sample`), 투척(`BallisticSim`), 마녀(`WitchTimeline`)가 공용 시계만으로 계산된다. 전송량이 적고 화면이 서로 맞는다.
4. **요청 신뢰성**: 요청 번호·확인·재전송·중복 제거(`RequestSeqWindow`), 방장 교체 때 다시 보내기(`MasterRequestResend`).
5. **순수 규칙 클래스 + 시험**: `*Rules` 21개 중 17개가 Unity·Photon을 모른다. `NetSecurityRules`·`SceneSyncRules`·`BallisticSim` 등에 EditMode 시험 545개.
6. **시계 보정**: `SkewCorrectedClock`(§108)이 PC마다 다른 서버 시계 추정 차이를 사람별로 지운다.

---

## 3. 객체지향 4가지 특성 점검

판정 기준: ✅ 잘 지킴 · ⚠️ 부분적으로 어긋남 · ❌ 크게 어긋남

### 3.1 캡슐화 — ⚠️

**잘 지킨 점**
- MonoBehaviour 설정값은 `[SerializeField] private`이 기본이다(463곳). 외부에는 읽기 전용 속성(`=> 값`, `{ get; private set; }`)만 연다. 예: `HideOrSeekPlayer.SpeedBoost`, `MonsterClientPolicy.SwitchPending`.
- 쓰기 경로를 하나로 묶었다: 방 속성 쓰기는 `AuthorityProps`, 대기실 요청은 `MasterRequestResend`, 씬 이동은 `PunSceneLoad`, 키 목록은 `NetKeys.Scopes`(시험이 강제).
- 협력 객체 분리: `HideOrSeekPlayer`는 입력(`PlayerInput`)·접지(`CharacterGroundDetector`)·애니메이션(`PlayerAnimationDriver`)·업기(`PlayerCarryFollower`)를 각자에게 맡긴다.
- `EscapeState`를 고치는 코드는 `EscapeAuthority`(방장) 밖에서 찾지 못했다. 화면 쪽은 `Clone()`한 사본만 받는다.

**어긋난 점**
- **공개 가변 필드 464개**: 데이터 구조체 185 · ScriptableObject 136 · MonoBehaviour 122 · 일반 클래스 21.
  - `EscapeState`(74): `Item`·`Chest`·`Building` 구조체와 배열이 전부 public이다. 네트워크 이진 형식이라 의도된 면이 있다. 하지만 사본을 가진 화면 코드 어디서든 고칠 수 있는 모양이다.
  - `EscapeTextsSO`(106): 화면 문구가 public 필드다. 다른 SO는 `[SerializeField] private` + 읽기 속성인데 이것만 다르다.
- **정적 가변 상태 131곳, 정적 `Instance` 21개**: `EscapeManager.Instance`·`HasLeftMap`·`ActionsAllowed`를 45개 파일이 직접 읽는다(11차 V-10). 씬·방이 바뀔 때 초기화를 각자 챙겨야 하고, 과거 버그(V-12·V-19)의 원인이 됐다.
- **`CharacterRegistry.All` 직접 순회 40곳**: "내 캐릭터 찾기"가 곳곳에 다시 쓰였다.

### 3.2 추상화 — ✅(일부 과함)

**잘 지킨 점**
- 인터페이스 51개. 게임 쪽 계약이 분명하다:
  - `IGameCharacter`·`IRespawnable`: 관전·카메라·낙하 복귀가 쿠키·술래를 구분하지 않는다.
  - `IInteractable`·`IHoldInteractable`·`IInteractionLabel`: 상자·건물·탈것·로켓 7종을 한 상호작용 시스템이 다룬다.
  - `ISenderClock`·`IMonsterRoomView`·`IFractureSampler`·`IDestructionSound`: 시험할 때 가짜를 넣는다.
- 규칙과 화면 분리: `ColaCannonRules`↔`ColaCannonView`↔`ColaCannonPresenter`, `PumpkinCarriageRules`, `SkyCannonRules` 등.
- `NetAuthority`(판정 쪽인지·공용 시계)라는 얇은 추상화가 있다. 다만 §72.14 결정으로 더 넓히지 않았다(4장 참고).

**어긋난 점**
- **구현이 하나뿐인 인터페이스가 많다**: 51개 중 약 35개(예: `ILobbyTool`·`ILobbyNotice`·`IRequirementView`·`IMoodLayer`·`IPortalStage`). 그중 상당수는 "인터페이스 + 추상 기반 클래스 + 실제 구현" 3단이다. 확장을 대비한 구조지만 지금은 읽는 사람이 따라갈 단계만 늘린다.
- **네트워크는 추상화되어 있지 않다**: 게임 로직이 `PhotonNetwork.*`를 직접 부른다(4.2). 이것이 Steam 이전 비용의 대부분이다.

### 3.3 상속 — ✅

- 상속이 얕다. 사용자 정의 기반 클래스는 13개, 하위 클래스는 32개이고, 깊이는 대부분 2단이다.
  - 연출 단계: `PortalStageBase` → 5종, `RainbowStageBase` → 2종, `MoodLayer` → 3종, `NoticeLane` → 3종.
  - 규칙: `GiantPursuit` → `FollowPursuit`·`InterceptPursuit`, `LootDemandSourceBase` → 3종.
  - 제네릭 기반: `NetworkTransformSync<TState>` → `PlayerNetworkSync`(쿠키·술래가 같은 동기화 코드를 쓴다).
- 쿠키(`HideOrSeekPlayer`)와 술래(`MonsterController`)는 일부러 서로 상속하지 않았다. 공통점은 인터페이스(`IGameCharacter`)와 협력 객체(`CharacterGroundDetector`·`NetworkTransformSync`)로 나눴다. **"상속보다 조합"을 잘 따른 예**다.
- ⚠️ 다만 두 캐릭터의 이동·점프·원격 보간·리스폰 코드 일부가 비슷하게 두 번 있다. 공통 협력 객체로 더 뺄 여지가 있다.

### 3.4 다형성 — ⚠️

**잘 지킨 점**
- 교체 가능한 규칙: `IReturnRule`(3종), `IMonsterModifier`(조준 감속·껌 감속·마지막 재료 분노), `IFillerTable`(쿠키·스파이 상자), `IExitPassRule`, `IHellTrigger`(2종), `ICatchPresentation`(잡기·폭발).
- 상호작용은 `IHoldInteractable` 하나로 7종이 같은 진행 동그라미·라벨을 쓴다.

**어긋난 점(새 기능을 넣을 때 여러 파일을 고쳐야 하는 곳)**
- **요청 처리 `switch` 38갈래**: `EscapeAuthority.Handle`이 `EscapeOp` 38종을 한 `switch`로 나눈다. 요청 하나를 추가하면 enum + `switch` + 검증 표(`NeedsTrustedPosition`) + 클라이언트 쪽을 함께 고친다. 요청별 처리 객체(명령 패턴)로 나누면 2,354줄 클래스도 함께 줄어든다.
- **도구 종류 `switch` 36곳**: `ToolUser` 19 · `ToolHitReceiver` 11 · `EscapeAuthority` 4 · `EscapeVisuals` 2. 도구 하나를 추가하면 네 파일을 고친다. 도구별 동작 객체(예: `IToolBehaviour`)로 모으면 한 곳에서 끝난다.
- **구체 타입 검사 33곳**: `is HideOrSeekPlayer`·`is MonsterController`(예: `FallGuard`·`StaminaHud`·`ProjectileSystem`). `IGameCharacter`에 `IsBroken`·`IsInvulnerable` 같은 질문을 올리면 없앨 수 있다.

### 3.5 종합

| 특성 | 판정 | 한 줄 |
|---|---|---|
| 캡슐화 | ⚠️ | 쓰기 경로는 잘 묶였다. 데이터 공개 필드와 정적 전역 상태가 약하다 |
| 추상화 | ✅ | 규칙·화면 분리와 인터페이스가 좋다. 구현 하나짜리가 과하고, 네트워크는 추상화되어 있지 않다 |
| 상속 | ✅ | 얕고 조합 위주. 쿠키·술래를 상속으로 묶지 않은 판단이 옳다 |
| 다형성 | ⚠️ | 규칙·연출 교체는 좋다. 요청·도구 `switch`와 타입 검사가 남았다 |

**우선 정리할 곳(효과 큰 순)**: ① `EscapeAuthority` 요청 처리 분리 ② 도구 동작 객체화 ③ `EscapeManager` 정적 멤버 의존(45개 파일) 줄이기 ④ `IGameCharacter`에 질문 올려 타입 검사 제거 ⑤ `EscapeTextsSO`를 다른 SO처럼 private + 읽기 속성으로.

---

## 4. Steam 이전에 필요한 작업

### 4.1 지금 구조가 유리한 점

- Steam P2P는 "방장 PC가 서버"인 방식이고, 지금 게임도 방장 권위 방식이다. **권위 모델을 바꿀 필요가 없다.**
- 상태를 모두가 사본으로 가지고, 새 방장이 이어받는 구조(`Adopt`)가 이미 있다. Steam에서 방장이 나가도 판을 이어 가는 데 그대로 쓴다.
- 시각 함수 재생 방식이라 보내는 양이 적다. 공용 시계만 새로 만들면 된다.
- 규칙이 순수 클래스라 네트워크를 바꿔도 시험 545개로 규칙이 깨지지 않았는지 확인할 수 있다.
- 참고: §72.14(2026-11-12)에서 "Dedicated Server 대비 설계"는 철회됐다. Steam P2P는 전용 서버가 아니라 방장 방식이므로 그 결정과 충돌하지 않는다.

### 4.2 Photon 의존 지도(주석 제외, Photon을 쓰는 파일 115개)

| 기능 | 쓰는 곳 | 많이 쓰는 파일 |
|---|---|---|
| 공용 시계 `PhotonNetwork.Time`·`ServerTimestamp` | 110곳 · 42파일 | `EscapeAuthority`(35), `GameRuleController`, `QuadrantBuilding`, `SkyCannonView` |
| 방장 판정 `IsMasterClient`·교체 콜백 | 102곳 · 36파일 | `EscapeManager`(18), `RoomPropertyGuard`, `MasterClientPolicy`, `RoomLifecycleWatcher` |
| 방 속성 읽기·쓰기 | 64곳 · 34파일 | `RoundStateResetter`, `EscapeManager`, `InteractableDoor`, `MonsterAssignmentAuthority` |
| 플레이어 속성 | 57곳 · 27파일 | `RoomPropertyGuard`, `RoomState`, `RoundStateResetter`, `GrabKillAuthority` |
| 이벤트 `RaiseEvent`·`OnEvent` | 42곳 · 12파일 | `EscapeAuthority`, `MonsterAssignmentAuthority`, `Cauldron`, `VoiceStore`, `ProjectileSystem` |
| `PhotonView`·위치 동기화 | 66곳 · 23파일 | `HideOrSeekPlayer`(16), `ToolHitReceiver`, `EscapeAuthority`, `SpectatorController` |
| RPC | 26곳 · 6파일 | `HideOrSeekPlayer`(11), `MonsterController`(8), `GameManager`(채팅) |
| 매칭·접속 | 55곳 · 18파일 | `LobbyController`(25), `GameStartAuthority`, `MasterRequestResend`, `RegionMove` |
| 씬 동기화 | 21곳 · 11파일 | `RoomSceneFollower`, `PunSceneLoad`, `RoomExitController`, `RegionMove` |
| 네트워크 생성 `Instantiate` | 4곳 · 3파일 | `PlayerSpawner`, `MonsterJoinController` |
| 음성 | 1파일 | `VoiceChat`(161줄) |

이벤트 코드는 `NetEventCodes`에 모여 있다(12종: 술래 신청·결과, 시작·방 설정·강퇴, 문, 탈출 요청·알림, 도구 명중, 투척 출발, 목소리 조각).

### 4.3 Photon 기능 → Steam 대응

| Photon | Steam에서 | 주의 |
|---|---|---|
| 방(Room)·방 목록·`JoinRandom` | Steam 로비(만들기·검색 필터·친구 초대) | 지역 개념이 없다. `RegionMove`(지역 옮기기)는 없애거나 로비 검색 거리 필터로 바꾼다 |
| 방장(Master Client) | 로비 주인 = 방장. 주인이 나가면 Steam이 다음 사람에게 넘긴다 | **`MasterClientPolicy`의 "술래는 방장이 될 수 없다" 규칙은 직접 로비 주인을 넘겨서 지켜야 한다** |
| 방 속성(Room Prop) | **방장이 복제하는 상태 저장소(새로 만듦)** + 로비 데이터는 방 이름·인원·맵 같은 목록용만 | 로비 데이터는 자주·크게 바꾸는 용도가 아니다. `EscapeState`(약 4~5 KB)를 바뀔 때마다 통째로 쓰는 지금 방식을 그대로 옮기면 안 된다. 정확한 크기·횟수 제한은 Steamworks 문서로 확인 필요 |
| 플레이어 속성 | 같은 상태 저장소의 "플레이어 칸" | 로비 멤버 데이터는 **본인만 쓸 수 있다.** 지금은 방장이 남의 속성(`HitCount`·`DeathCause`)을 쓰므로 그대로 대응되지 않는다 |
| `RaiseEvent`·RPC | Steam 네트워킹 메시지(신뢰/비신뢰 채널) | 보낸 사람 검사(`NetSecurityRules`)는 그대로 쓴다 |
| `OnPhotonSerializeView` | 직접 만드는 위치 스냅숏(비신뢰 채널, 초당 10~20회) | `NetworkTransformSync`의 Write/Read만 바꾸면 되도록 이미 한 곳에 모여 있다 |
| `PhotonNetwork.Time` | **직접 만드는 공용 시계**(방장 시계에 맞추는 핑 기반 보정) | 110곳이 기대므로 가장 중요한 부품. `SkewCorrectedClock` 방식을 이어 쓴다 |
| `PhotonNetwork.Instantiate`·소유권 | 생성 메시지 + 네트워크 ID 표 | 4곳뿐이라 작다 |
| `LoadLevel`·자동 씬 동기화 | 방장의 "씬 이동" 메시지 + 도착 보고 | `PunSceneLoad`·`RoomSceneFollower` 한 통로라 바꾸기 쉽다 |
| Photon Voice | Steam 음성(`ISteamUser` 음성) 또는 Vivox | 3D 거리감·녹음기 아이템과 마이크 충돌을 다시 맞춰야 한다 |
| `RoomPropertyGuard`·`AuthorityProps`(조작 방지) | 방장 저장소는 방장만 쓰므로 "되돌리기"가 필요 없어진다 | 보안이 오히려 단순해진다(NetSecurityPlan N-01·N-02가 구조적으로 사라짐). 단 방장 PC 자체의 조작은 여전히 못 막는다 |

### 4.4 해야 할 작업(순서대로)

| 단계 | 내용 | 대략 |
|---|---|---|
| S0 | **감싸는 층 만들기**: `Net`(시계·방장 여부·상태 저장소·메시지·로비) 인터페이스를 만들고, 처음에는 Photon으로 구현한다. 동작은 그대로다 | 1일 |
| S1 | 단순 호출 바꾸기: 시계 110, 방장 102, 방·플레이어 속성 121, 이벤트 42를 `Net`으로 | 2~4일 |
| S2 | 상태 저장소 설계: `EscapeState`·판 시작 값·`DR_`·`Giant`·`GD`·문 상태를 "방장이 보내는 신뢰 메시지 + 새로 들어온 사람에게 전체 스냅숏"으로. 지금의 Room Prop 키 표(`NetKeys.Scopes`)가 설계도다 | 1주 |
| S3 | Steam 구현: Steamworks 래퍼(Steamworks.NET 또는 Facepunch.Steamworks), 로비, 메시지, 공용 시계 | 1~2주 |
| S4 | 캐릭터 생성·`PhotonView`·RPC·위치 동기화 교체(`HideOrSeekPlayer`·`MonsterController`·`ToolHitReceiver` 등 23파일) | 1주 |
| S5 | 방장 이전: 로비 주인 변경 → 새 방장이 `Adopt` → 모두 새 방장에게 다시 연결. 술래 방장 금지 정책 유지 | 3~5일 |
| S6 | 음성 교체, 지역 이동 제거, 로비 UI 연결 | 3~5일 |
| S7 | 시험: Steam 계정·PC 여러 대(한 PC 여러 창 시험이 어려워진다). 개발 중에는 Steam 시험용 앱 ID(480) 사용 가능 | 1~2주 |

합계 **약 4~8주**(혼자 기준). S0~S1은 지금 해 둬도 손해가 없고, 실제 이전 때 고칠 파일 수를 크게 줄인다.

### 4.5 위험

1. **방장 PC 성능**: Steam P2P에서는 모든 판정·AI·거대 괴물이 방장 PC에서 돈다(지금과 같다). §73·§105에서 저사양 방장이 로딩 중 멈춰 방이 터진 문제가 그대로 남는다. 방장 정책에 "성능"을 넣거나 로딩 부담을 줄이는 작업이 계속 필요하다.
2. **연결 구조**: 모두가 방장에게만 연결(별 모양)하면 방장이 나갈 때 전원이 새 방장에게 다시 연결하는 짧은 공백이 생긴다. 서로 다 연결(그물 모양)하면 공백은 없지만 연결 수가 늘어난다. 4~5명이면 그물 모양도 가능하다.
3. **Steam 전용**: 다른 플랫폼·크로스플레이를 하려면 다른 전송 계층이 필요하다. S0의 감싸는 층이 있으면 그때도 아랫단만 바꾼다.
4. **정보 엿보기(N-03)**: 상태를 모두에게 보내는 구조라 Steam에서도 스파이 명단·AI 경로를 볼 수 있다. 숨겨야 할 값은 방장이 사람별로 골라 보내도록 S2에서 같이 설계하는 게 좋다.

---

## 5. 확인하지 못한 것

- 두 대 이상 실제 멀티플레이, Play Mode, 시험 545개 실행 — 이번에는 코드 읽기와 수치만 했다.
- Steam 로비 데이터·메시지의 정확한 크기·빈도 제한 — Steamworks 공식 문서로 확인해야 한다.
- 씬·프리팹에 직접 붙은 Photon 컴포넌트(`PhotonView`·`PhotonTransformView` 등) 수 — 이번에는 C# 코드만 셌다.
