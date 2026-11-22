# 2026-10-09 요청 11건 계획 (Request1009Plan)

- 2026-10-11 추가 요청 8건은 §16 — ✅ N0~N9 완료(2026-10-11).
- 작성: 2026-10-09 · 상태: **📝 계획 — §13 결정 반영(2026-10-09), 진행 승인 대기**
- 근거: 이 문서의 "원인"은 실제 소스(`Assets/02. Scripts`, `Assets/Editor`)와 씬을 열어 확인한 값이다. 줄 번호는 작성 시점 기준.
- 작업 규칙(Claude.md): 코드 변경마다 컴파일·콘솔 확인 → Play Mode 실제 동작 확인 → 단계가 끝나면 §12 표에 ✅. 한국어 UI 문자열은 `\uXXXX`로 씬·프리팹·SO에 넣는다. 원본 음원은 `Source~`에 따로 보관.

## 요청 목록
| # | 요청 | 묶음 |
|---|---|---|
| 1 | 상자는 E를 **2초 꾹 누르면** 열림 + 동그란 진행 표시 — **상자와 장치**에 적용(Q4) | R1 |
| 2 | 상자가 열릴 때 "무언가 얻는" 소리 대신 **상자 여는 소리** | R1 |
| 3 | 로비(LobbyScene) 배경음이 유아틱 → 바꾸기. **결과 화면은 전용 곡을 따로 제작 → 승인 후 넣기**(Q3) | R2·R7 |
| 4 | 캔디숲 로켓 발사 소리가 유아틱 → **불꽃 점화 + 솟구치는 소리** | R2 |
| 5 | 대기실(GameLobbyScene) 마녀 집이 너무 어두워 멀리서 안 보임 | R3 |
| 6 | 베이커리 탈출 문(오븐)이 열렸을 때 너무 밝음 → **밝기 50% 줄이기** | R3 |
| 7 | 진저브레드: 관전 중 대상이 지하로 내려가면 환경음(바람·물방울)이 안 들림 | R4 |
| 8 | 놀이공원 회전목마가 반대로 돈다 | R3 |
| 9 | 탈출한 사람(스파이·괴물 제외)은 관전 시점 + **Space로 시점 전환** | R4 |
| 10 | 놀이공원: MeshCollider가 아니라 BoxCollider라서 막히는 곳 | R5 |
| 11 | 놀이공원: 쿠키가 점프해 구조물 위에 올라가면 괴물이 못 잡는 곳 | R5 |

---

## 1. 상자·장치 길게 누르기(2초) + 진행 동그라미 (Q4: 상자와 장치만)

**지금 코드**
- E 입력은 `CharacterInteractor.Update`(`Assets/02. Scripts/Interaction/CharacterInteractor.cs:45-52`)가 받는다. `PlayerInput.InteractPressed`(=`GetKeyDown`) 한 번이면 `focused.Interact()`를 바로 부른다. 누르고 있는 상태(`GetKey`)를 보는 입력이 없다(`Core/PlayerInput.cs:60`).
- E로 쓰는 사물(`IInteractable` 구현) 4종: 상자 `MaterialChest`, 탈출 장치 `EscapeDevice`, 스파이 로켓 `SpyRocket`, 문 `InteractableDoor`(+ 땅 위 재료 `GroundItemView`는 줍기).
  - 상자 `MaterialChest.Interact`(`Escape/MaterialChest.cs:59`) → `EscapeOp.OpenChest`. 방장 `EscapeAuthority.OpenChest`(`Escape/EscapeAuthority.cs:146-159`)가 거리·스파이 상자 잠금을 검사하고 열며 안의 재료를 곧바로 손에 쥐어 준다(`:157 Give`).
  - 장치 `EscapeDevice.Interact`(`Escape/EscapeDevice.cs:235-249`)는 한 번에 세 가지 중 하나: **재료 넣기**(`EscapeOp.Install`, 손 닿는 빈 칸), **빼앗기**(스파이, `EscapeOp.Steal`), 완성 뒤 **탑승**(`EscapeOp.Exit`, 스파이는 "들어갈 수 없음" 알림). 칸 선택은 누른 순간 `ActionSlot()`이 정한다.
  - 스파이 로켓 `SpyRocket.Interact`(`Escape/SpyRocket.cs:209-217`): 재료 넣기(`RocketInsert`) / 완성 뒤 탑승(`RocketBoard`). 스파이에게만 보인다.
- 안내 아이콘 `InteractionPromptUI`(`Interaction/InteractionPromptUI.cs`)는 동그라미 + 키 글자 + 이름뿐이고 진행 표시가 없다. 프리팹 `Resources/UI/Scene/InteractionPromptUI`, 만드는 도구 `Assets/Editor/Interaction/InteractionPromptBuilder.cs`.

**적용 범위(Q4 결정 + 이 계획의 해석)**
| 사물·동작 | 누르기 | 이유 |
|---|---|---|
| 상자 열기(일반·스파이 상자를 스파이가) | **2초** | 요청 |
| 장치에 재료 넣기 | **2초** | 요청(장치) |
| 장치에서 재료 빼앗기(스파이) | **2초** | 넣기와 같은 시간이어야 동작으로 스파이가 드러나지 않는다(D35와 같은 취지) |
| 장치 탑승(완성 뒤) | 즉시 | 탈출 순간을 늦추면 쫓기는 중에 불리 — 넣기·빼기와 다른 동작. 원하시면 2초로 바꾸기 쉬움(값 하나) |
| 스파이 로켓 넣기 / 탑승 | 2초 / 즉시 | 장치와 같은 규칙 |
| 문, 땅의 재료 줍기 | 즉시 | Q4: 상자와 장치만 |

**바꿀 것**
1. `Interaction/IInteractable.cs`에 선택 계약 추가 — `IHoldInteractable : IInteractable { float HoldSecondsFor(IGameCharacter c); }` (0이면 즉시 = 지금과 같음). 동작마다 시간이 다르므로(장치: 넣기 2초·탑승 0초) 사물이 지금 상태로 정한다.
2. `Core/PlayerInput.cs`에 `InteractHeld`(`GetKey`, 채팅·메뉴 중 억제) 추가.
3. 순수 계산 `Interaction/HoldProgress.cs`(새 클래스): `Begin(target, seconds, now)`, `Tick(target, held, canInteract, now)` → 진행률·완료·취소. EditMode 시험 대상.
4. `CharacterInteractor.Update`:
   - 괴물 잡기 우선(`:45`)은 그대로.
   - E를 누른 순간 대상이 `IHoldInteractable`이고 `HoldSecondsFor > 0`이면 누르기 시작, 아니면 지금처럼 즉시 `Interact`.
   - 누르고 있는 동안 진행률을 아이콘에 보내고, 1이 되면 `Interact()` 한 번 → 초기화. 떼거나 · 초점 사물이 바뀌거나(범위 밖·다른 상자) · `CanInteract`가 거짓이 되면(다른 사람이 먼저 엶, 잡힘·부서짐, 변장 시간) 취소.
   - 누르는 동안 이동은 막지 않는다(범위를 벗어나면 자연히 취소).
5. `MaterialChest`: `HoldSecondsFor` = 스파이 상자를 일반 쿠키가 보면 0(잠김 — 지금처럼 아무 일 없음), 그 밖 2초(직렬화 필드 `holdSeconds = 2f`).
6. `EscapeDevice`: 완성 전(넣기·빼기) 2초, 완성 뒤(탑승) 0. 2초 뒤 `Interact`가 그 순간 `ActionSlot()`을 다시 계산하므로 칸이 바뀌어도 맞는 칸에 들어간다(지금 로직 그대로).
7. `SpyRocket`: 재료를 들고 있으면(넣기) 2초, 탑승은 0.
8. `InteractionPromptUI`에 진행 링 추가 — 동그라미 둘레 `Image`(Filled, Radial360, 시계 방향, 12시 시작) + `SetProgress(float)`(0이면 숨김). `InteractionPromptBuilder`가 링을 프리팹에 넣고 다시 저장(이미 있으면 갱신만).
- 네트워크: 누르기는 각자 화면에서만, 2초가 지나면 지금처럼 요청 한 번 → 방장이 검사. 방장 규칙·`EscapeAuthority`는 바꾸지 않는다(동시에 둘이 누르면 먼저 도착한 요청).

**검증**: `HoldProgress` EditMode 시험(2초 완료·1초에 뗌·대상 바뀜·CanInteract 거짓). Play Mode(오프라인): 상자 E 2초 → 링이 차고 열림 / 1초에 떼면 안 열림 / 장치에 재료 넣기 2초 / 완성 장치 탑승은 즉시. 링 스크린샷.

## 2. 상자 여는 소리 + 획득 소리 (Q2: C 다음 A)

**지금 코드·음원**
- 상자가 열리면 `EscapeAudioPresenter.PlayDifferences`(`Audio/EscapeAudioPresenter.cs:42`)가 `ChestOpen`을, 같은 상태 변화에서 재료가 손으로 들어오면 `:52`가 `ItemPickup`을 **같은 프레임에** 낸다.
- `ItemPickup`(`SFX/Escape/ItemPickup.wav`)은 S8 그대로인 "팝 + 마림바 두 음(E5·A5)" — "무언가 얻은 소리". V5의 `ChestOpen`도 끝에 오르골 두 음이 있다. 이제 1번으로 상자는 2초 누른 **뒤에** 열리므로, 그 순간 들리는 소리가 "뚜껑이 열리는 소리"여야 한다.

**바꿀 것**
1. (C) `ItemPickup` 다시 만들기(같은 ID·파일): 음정 없이 **재료를 움켜쥐는 손 소리** — 천·종이 바스락 + 과자 부스러기 + 작은 나무 딸깍(약 0.25초). 땅에서 줍기·상자에서 받기·장치에서 빼앗기(스파이가 손에 쥠) 모두 이 소리.
2. `ChestOpen` 다시 만들기(같은 ID·파일): 음정 없이 **무거운 나무 뚜껑** — 걸쇠 딸깍(0.05초) → 경첩 삐걱(0.5초) → 뚜껑이 젖혀지며 나무 쿵 + 먼지 바스락(총 약 0.9초).
3. (A) 상자에서 재료가 나온 경우 `ItemPickup`을 **0.45초 늦춰** 뚜껑 소리 뒤에 붙인다: `EscapeAudioPresenter.PlayDifferences`에서 같은 차이 안에 열린 상자가 있고 그 재료가 그 상자의 것이면 지연(코루틴 하나, `PlayOnActor` 재사용). 땅에서 줍기·장치는 지금처럼 바로.
- 크기는 각각 S8 같은 소리의 LUFS. 지금 파일은 `Source~/s8_backup/`(이미 있으면 두지 않음 — `ChestOpen`은 S8 원본이 이미 백업됨), 새 원본 `Source~/twisted/final/`.

**검증**: Play Mode 소리 기록(`amon2.cs`)으로 [2초 누름] → 0초 `ChestOpen` → 0.45초 `ItemPickup` 순서, 땅에서 줍기는 `ItemPickup` 바로. 청취 묶음(지금 → 새).

## 3. 로비 배경음 + 결과 화면 전용 곡 (Q3)

**지금 코드**: `MusicRules.Select`(`Audio/MusicRules.cs:38`) 로비 씬 → `MusicId.Lobby`, 그리고 **결과 단계(`:46 GamePhase.Result`)도 `Lobby`**. 결과 단계에서는 `MusicDirector.PlayStingers`(`Audio/MusicDirector.cs:58-62`)가 먼저 결과 징글(`JgEscapeSuccess`·`JgEscapeFail`·`JgMonsterWin`)을 내고, 이어서 `Select`의 곡이 `ResultFadeSeconds`로 들어온다. `MusicId`(`Audio/SoundId.cs:123`)는 반복 곡이 1~20번(`MusicCatalogSO.IsLoopById` = 100 미만이면 반복). 카탈로그는 `AudioCatalogBuilder.BuildMusic`이 파일 이름 = ID 이름으로 연결. `AudioTests`(`Editor/Tests/AudioTests.cs:210-224`)가 결과 단계 = `Lobby`를 시험한다.

**3-1 로비 곡(이번에 교체)**: `twisted_final.py`에 `bgm_lobby()` — 다른 맵과 같은 "망가진 동화"지만 메뉴에 맞게 **덜 무섭고 기억에 남는 주제**: D단조 3/4 약 76 BPM, 오르골 주선율(지금 로비 선율 윤곽을 단조로 바꿔 기억 유지) + 낮은 현 + 아주 약한 바람, 테이프 흔들림 약하게(늘어짐 1번), 약 90초 이음매 없는 반복, −18 LUFS. 같은 파일 이름 `BGM/Lobby.ogg`로 교체, 지금 파일은 `Source~/s8_backup/BGM/Lobby.ogg`.

**3-2 결과 화면 곡(만들기 → 승인 → 넣기, 두 단계)**
- 만들기(R2): `bgm_result()` — 판이 끝난 뒤 결과표를 보는 동안의 곡: 징글 뒤에 이어지는 **차분하고 낡은 오르골 회상곡**(A단조→C장조로 끝나는 진행, 승패와 관계없이 쓰므로 너무 기쁘거나 슬프지 않게), 3/4 약 66 BPM, 약 60초 반복, −20 LUFS(징글보다 작게). 게임에 넣지 않고 `Source~/twisted/review/Result_candidate.ogg` + 징글 3개 뒤에 이어 붙인 청취 묶음 3개(성공/실패/괴물 승리 → 결과 곡)를 드린다.
- 승인 후 넣기(R7):
  1. `MusicId.Result = 4` 추가(반복 곡 번호대, 기존 번호는 그대로).
  2. `MusicRules.Select`의 `:46`을 `MusicId.Result`로.
  3. `AudioTests`의 기대값(`:217-219` 결과 단계)을 `Result`로.
  4. 파일 `BGM/Result.ogg` → `Build Catalogs`(새 항목 자동, 반복 = true).
  5. Play Mode: 결과 단계에서 징글 → 결과 곡 재생 기록.

**검증**: 이음매 수치, 청취 묶음, Play Mode에서 LobbyScene 재생 클립 확인(3-1). 3-2는 승인 후.

## 4. 캔디숲 로켓 발사 소리

**지금 코드**: 캔디숲 탈출 장치는 `CakeRocketSequence`(`Escape/Sequences/CakeRocketSequence.cs:54-59`). 완성: `CakeRumble`(0초)·`CakeCrack`·`CakeBurst`·`CakeRocketRise`(로켓이 올라옴), 출발: `CakeIgnite`(0초)·`CakeLaunch`(점화 뒤).
- `CakeRocketRise` = 하프 글리산도(C4→C7) + 금속 딸깍, `CakeLaunch` = 반짝이(sparkle) + 글로켄 G6 — 이 두 개가 유아틱한 원인. `CakeIgnite`도 휘파람 같은 상승음.
- 스파이 로켓(`SpyRocket.cs:126-127` `RocketIgnite`·`RocketLiftoff`)은 이미 음정 없는 불꽃·굉음이라 그대로.

**바꿀 것**(같은 ID·길이, 음정·반짝이 없음):
- `CakeRocketRise`(3초): 케이크 속에서 로켓이 밀려 올라오는 기계음 — 낮은 유압 신음 + 금속 걸림 + 부서지는 케이크 부스러기.
- `CakeIgnite`(2초): **도화선 지글거림 → 점화 "푸웅"**(불꽃 탁탁 + 가스 붙는 소리 + 낮은 울림).
- `CakeLaunch`(5초): **추진 굉음이 커지며 위로 솟구쳐 멀어짐**(저역 굉음 + 불꽃 탁탁 + 위로 갈수록 고역이 줄고 작아짐, 끝에 멀리서 퍼지는 메아리).
- 크기는 S8 같은 소리의 LUFS. 원본은 `Source~/twisted/final/`, 지금 것은 `s8_backup`(이미 없는 경우만).

**검증**: Play Mode 캔디숲 장치 완성·출발 재생 기록, 청취 묶음.

## 5. 대기실 마녀 집 밝기

**지금(측정)**: 출발점 `PlayerSpawnPos` (55, 31, 59) → 마녀 집 (0, 10, 0)까지 약 80 m. 안개는 **지수 제곱 0.03**(V1 `TwistedAtmosphere.GameLobby`에서 제가 0.025 → 0.03으로 올림) — 80 m에서 보이는 비율 e^−(0.03·80)² ≈ 0.3%. 집 주변 등불은 범위 5 m·강도 0.68(V1에서 ×0.75), 정문 조명 범위 8 m. 25·45·65 m에서 찍은 사진: 45 m부터 거의 검정(`images/r1009/lobby_now.jpg`).

**바꿀 것**(`Assets/Editor/Maps/TwistedAtmosphere.cs`의 `GameLobby` 값 + 대기실 전용 보강, 다시 실행해도 같은 결과):
1. 안개 0.03 → **0.012**(80 m에서 약 40% 보임). 등불 배율 0.75 → 1.0.
2. 집을 비추는 조명 추가(`TwistedAtmosphere`가 만든다, 이름 `TW_WitchHouse_*`): 앞·양옆 아래에서 올려 비추는 보라·주황 스포트 3개(범위 25 m, 그림자 없음) + 지붕 테두리를 비추는 약한 달빛 보강.
3. 창문 발광 재질은 대기실 전용 사본으로 발광 ×1.8(공유 재질은 건드리지 않음 — GingerbreadNeonDimmer와 같은 방식).
4. 색 보정 노출 +0.3 → +0.5.

**검증**: 같은 세 지점(25·45·65 m) 전후 사진과 화면 평균 밝기, 집 영역 밝기 비율. 점광원 수 증가 3개(프레임 영향 미미).

## 6. 베이커리 오븐(탈출 문) 밝기 50%

**지금 코드**: `OvenSequence.Tick`(`Escape/Sequences/OvenSequence.cs:111-120`)
- 문이 열리면 `Oven_Light`(재질 `ME_Glow_White`, 발광 (3.0, 2.91, 2.64) — **탈출 모델들과 공유하는 재질**)를 켜고 크기를 키운다.
- 점광원 `OvenGlow` 강도 = `power×2.5 + open×4 + burst×14`(최대 6.5, 출발 섬광 때 최대 20.5), 범위 30 m(섬광 때 55 m).

**바꿀 것**: `OvenSequence`에 `BrightnessScale = 0.5f` 상수를 두고
- `glow.intensity` 세 항(불 붙음·문 열림·섬광)을 모두 0.5배 — 요청대로 열렸을 때 밝기 전체를 50%로.
- `Oven_Light` 발광은 `MaterialPropertyBlock`으로 이 렌더러만 0.5배(공유 재질 `ME_Glow_White`는 그대로).
- 출발 섬광 파티클(`Flash`)은 개수 120 → 60.

**검증**: Play Mode 베이커리 장치 완성 상태에서 같은 시점 전후 사진, 화면 밝기 50% 근처.

## 7. 진저브레드 관전 중 지하 환경음

**지금 코드**
- 듣는 위치는 `AudioListenerAnchor.ListenPoint`(`Audio/AudioListenerAnchor.cs`) = `Camera_Ctrl.FocusPoint` = 따라가는 대상 + 눈높이. 관전(`SpectatorController`)도 같은 `Camera_Ctrl.SetFollowTarget`을 쓰므로 **구조상 관전 대상 위치를 듣는다.**
- 지하 소리 `AmbientZone`(`AMB_Underground`, `Assets/Editor/Audio/AmbientPlacer.cs:57`) 상자 2개: (−34, −5.75, 0) 크기 41.5×9.5×41.5, (−4.7, −5.75, 0) 크기 20.6×9.5×11.2 — 지하 구조물(`EscapeSetup/Body` x −55~6, z ±21, y −10~10)의 대부분을 덮는다. 땅 위 바탕음은 y > −1만.
- 동굴 소리 `AmbCave`는 파일 −26 LUFS + 환경음 묶음 −12 dB → 게임 안 약 **−38 LUFS**로 가장 작다(V5에서 바람 저역 260 Hz로 더 어둡게 만듦). 지하에 들어가면 배경음이 0.15배로 줄어 다른 소리가 거의 없지만, 추격음·발소리가 있으면 묻힌다.

**확인 절차(원인 확정 후 수정)** — 관전은 다른 사람 캐릭터가 있어야 해서 오프라인 한 명으로는 그대로 재현할 수 없다. 대신
1. Play Mode(진저브레드 오프라인)에서 지하 여러 지점에 빈 대상(`GameObject`)을 두고 `Camera_Ctrl.SetFollowTarget`으로 관전과 똑같이 따라가게 한 뒤, `AmbientZone` 진입·동굴 소리 칸의 음량을 기록한다.
2. 같은 지점에 실제 쿠키를 걸어 보내(`MapPlaytestDriver`) 비교.
3. 나선 통로·터널의 실제 걷는 바닥을 격자로 훑어 상자 밖인 칸이 있는지 센다.

**수정(확인 결과에 따라)**
- 상자 밖 칸이 있으면 `AmbientPlacer.Zones`의 지하 상자를 실제 바닥 범위에 맞춰 넓히고(땅 위 y > −1과 겹치지 않게) `Place Ambience` 다시 실행.
- 관전 경로에서만 안 바뀌면(예: 관전 대상 전환 직후 듣는 위치가 카메라로 떨어짐) `AudioListenerAnchor`·`SpectatorController`를 고친다.
- 공통: **`AmbCave`를 −26 → −22 LUFS**(다른 바탕음과 같은 수준) + 물방울을 조금 더 또렷하게 다시 만든다(V5 스크립트).

**검증**: 위 1·2의 기록에서 지하 모든 시험 지점에서 동굴 소리 음량 > 0, 청취.

## 8. 회전목마 방향

**지금 코드**: `MapSceneBuilder.BuildAnimated`(`Assets/Editor/Maps/MapSceneBuilder.cs:713`)가 `CUR_Carousel_Top`에 `Carousel_Top_Spin` 클립(`Assets/Maps/Common/Animations/Carousel_Top_Spin.anim`, `localEulerAnglesRaw.y` 0 → **+360**, 40초)을 붙인다. Unity의 +Y 회전은 위에서 볼 때 **시계 방향** — 말 머리 방향과 반대라 거꾸로 달리는 것처럼 보인다(실제 회전목마는 위에서 볼 때 반시계).

**바꿀 것**: `:713`의 부호 `1f` → `-1f`(0 → −360). 맵을 다시 만들지 않고 클립만 다시 쓰는 메뉴(`Tools/TagOfChaos/Maps/Fix Carousel Direction` — `WriteSpinClip`을 같은 값으로 호출)를 실행. 먼저 위에서 찍어 말 머리 방향을 확인한 뒤 적용.

**검증**: Play Mode에서 1초 간격 위에서 두 장 — 말이 머리 방향으로 이동.

## 9. 관전 대상 규칙 + Space 전환 (Q1: A + 부서진 쿠키는 스파이 포함)

**지금 코드**
- 관전에 들어가는 길 3개, 모두 `SpectatorController.EnterSpectatorMode()`(`Monster/SpectatorController.cs:40-50`):
  - 부서짐(괴물에게 잡힘) — `Unit/HideOrSeekPlayer.cs:153`(연출 중이면 `CookieLifeStatePresenter`가 부서지는 순간)
  - 마녀에게 죽음 — `HideOrSeekPlayer.cs:240`
  - 탈출·탈것 탑승·스파이 로켓 탑승 — `Escape/EscapeCharacterState.cs:43-47`(대기 중 `Waiting` 포함)
- 대상 후보: `IsCandidate`(`SpectatorController.cs:146-152`) = 살아 있고 다른 사람이며 `IsSpectatable`이고 역할이 `Cookie`(기본 `SpectateTargets.AliveCookies`) → **괴물은 이미 제외, 스파이는 쿠키 역할이라 포함**. 관전하는 사람이 왜 관전 중인지(부서짐/탈출)를 구분하지 않는다.
- Space: `InputBindings.asset`의 `spectateNextKey = Space`(점프와 같은 키). `Update`(`:57-84`)는 **탈것을 따라 보는 동안(`VehicleFocus()`) Space를 확인하기 전에 return**(`:60-69`) → 탑승해서 기다리는 동안·출발 연출 중에는 Space가 안 먹는다.

**규칙(결정)**
| 관전하는 사람 | 볼 수 있는 대상 | Space |
|---|---|---|
| **탈출한 쿠키**(탈출구·장치 탈것 탑승/대기) | 남은 일반 쿠키 — **스파이·괴물 제외** | 언제든 다음 대상(탈것을 보는 중이어도) |
| 스파이 로켓으로 탈출한 스파이 | 탈출한 쿠키와 같은 규칙(스파이·괴물 제외) | 같음 |
| **부서진 쿠키**(괴물에게 잡힘·마녀) | 남은 쿠키 — **스파이 포함**, 괴물 제외(지금과 같음) | 지금과 같음 |

**바꿀 것**
1. 순수 규칙 `Monster/SpectateRules.cs`(새): `enum SpectatorKind { Broken, Escaped }`, `static bool IsCandidate(SpectatorKind viewer, CharacterRole role, bool targetIsSpy, bool spectatable)` — 위 표 그대로. EditMode 시험.
2. `SpectatorController`
   - 관전 종류: 진입 때 받는다 — `EnterSpectatorMode(SpectatorKind kind)`로 바꾸고 세 호출부에서 넘긴다(부서짐·마녀 = `Broken`, `EscapeCharacterState` = `Escaped`). 마녀 처치는 이미 탈출한 사람만 빼고(`EscapeCharacterState.cs:81` — `HasEscaped`만 검사) **탈것에 타서 출발을 기다리던 쿠키는 죽을 수 있다** → 이미 관전 중이어도 `Broken`이 들어오면 종류를 바꾸고 후보를 다시 고른다.
   - `IsCandidate`에서 `SpectateRules.IsCandidate(kind, character.Role, RoomState.IsSpy(actor), character.IsSpectatable)` 사용. 기존 `SpectateTargets` 열거는 `SpectateRules`로 옮기고 프리팹 직렬화 값은 그대로 둔다(기본 `AliveCookies`에 해당).
   - `Update`: **`SpectateNextPressed`를 `VehicleFocus` 분기보다 먼저** 처리. 탈출한 사람이 Space를 누르면 탈것 보기를 끝내고(`vehicleDismissed = true`) 다음 쿠키로 — 그 뒤에는 탈것으로 다시 붙지 않는다. 누르지 않으면 지금처럼 탈것 → 출발 연출 → 쿠키 순서.
   - 볼 대상이 없으면(남은 사람이 스파이뿐 등) 지금처럼 마지막 위치에 머문다.
3. 관전 안내 `SpectatorLabel`(`Monster/SpectatorLabel.cs`)에 "Space 다음 사람" 줄 추가 — 한국어는 씬/SO에 `\uXXXX`로(관전 대상 이름 표시와 같은 오브젝트).
4. 점프 키와 같은 Space: 관전 중인 자기 쿠키는 숨겨진 키네마틱 상태라 점프가 일어나지 않는지 시험으로 확인(`HideOrSeekPlayer`).

**검증**: `SpectateRules` EditMode 시험(표 6칸). Play Mode(오프라인)는 다른 사람 캐릭터가 없어 실제 순환은 볼 수 없으므로, 탈출 처리 → `EnterSpectatorMode(Escaped)` → 탈것 보는 중 Space → `SwitchToNext` 호출과 탈것 해제까지 기록. 실제 순환(일반 쿠키만/부서지면 스파이 포함)은 두 사람 이상 멀티에서(남은 확인 목록).

## 10. 놀이공원 BoxCollider 때문에 막히는 곳

**지금(씬 확인)** 놀이공원 충돌체 중 BoxCollider:
| 출처 | 개수 | 원인 |
|---|---|---|
| 맵 `GameplayProps`의 작은 서커스 텐트 `CUR_CircusTent_Small_17·21·23·26` | 4 | `MapSceneBuilder`(`:264-274`)가 convex 껍질이 면 256개를 넘는 `GameplayProps`를 **메시 경계 상자**로 바꿈 → 원뿔 텐트의 빈 모서리(약 12×9×12 m 상자)가 투명 벽이 된다 |
| 제가 V3·V4에서 넣은 `TwistedProps` 소품 | 37 | `TwistedPropBuilder.AddColliders` = 부품마다 메시 경계 상자 + **최소 높이 2.6 m 투명 확장**(쿠키가 올라서지 못하게) → 떨어진 말 머리·바람 빠진 풍선·광대 간판 기둥 사이 등 빈 곳까지 막음 |
| 탈출 상자 자리·문짝 | 26 | 정상(상자 모양) |

그 밖에 convex MeshCollider 73개(볼록 껍질이라 차양·아치 아래 빈 곳을 메울 수 있음).

**바꿀 것**
1. 맵 빌더: `GameplayProps`에서 껍질 한도를 넘으면 상자 대신 **오목 MeshCollider**(정적이라 허용)로 — `MapSceneBuilder.cs:266-274` 수정. 지금 씬은 맵을 다시 만들지 않고 메뉴 `Fix Prop Box Colliders`로 해당 4개만 바꾼다(5개 맵 모두 같은 규칙으로 검사).
2. 내 소품: 부품마다 **자기 메시 그대로의 MeshCollider**(정적 오목)로 바꾸고 2.6 m 투명 확장은 없앤다. 대신 낮은 소품 위에 쿠키가 올라서는 문제는 11번(괴물이 위의 쿠키도 잡음) + 통행 검사로 막는다. 숨을 곳(`COL_*` 상자)은 벽·가구가 실제 상자 모양이라 그대로.
3. convex 73개 점검: 메뉴 `Report Convex Gaps`가 각 볼록 충돌체 안에서 "원래 메시 밖인데 바닥에서 2 m 이상 빈 곳"(차양 아래·아치 아래)을 격자로 찾아 목록을 낸다 → 목록에 나온 것만 오목으로 바꾼다(움직이는 회전목마·관람차는 제외).

**검증**: `MapCompactTests`(통행 검사) + `TwistedTests`(소품 충돌체 규칙을 새 규칙으로 고침) 통과, Play Mode에서 막히던 곳(텐트 모서리·소품 사이)을 `MapPlaytestDriver`로 지나가기.

## 11. 구조물 위 쿠키를 괴물이 못 잡음

**지금 코드**: `MonsterGrabKillTrigger.FindAimTarget`(`Monster/MonsterGrabKillTrigger.cs:35-73`)
- 화면 가운데에서 구(반지름 `GrabAimRadius`)를 쏘아 **쿠키보다 먼저 맞은 아무 물체가 있으면 막힘**(`:55 blockDistance`, `:64`). 쿠키가 구조물 위에 서 있으면 아래에서 올려다보는 시선이 **구조물 모서리·윗면에 먼저 맞아** 막힌다.
- 거리 조건은 수평만(`:68` — 몸 앞면 + `GrabReachFromFront` 2 m = 중심에서 3.87 m). 넓은 지붕 가운데에 서면 수평 거리 밖이다.
- 통행 검사(`MapPassabilityCheck`)는 쿠키가 **1.8 m**까지 올라간다고 가정한다(`:18 CookieRise`). 실제 점프가 더 높으면 검사에서 "쿠키만 닿는 곳"이 빠진다 — 테스트는 통과했지만 실제로는 올라갈 수 있는 구조물이 있다는 뜻.

**바꿀 것**
1. 잡기 판정 보강: 구에 맞은 쿠키가 막힘 거리보다 뒤에 있어도, **괴물 눈(eyeSocket)에서 쿠키 가슴까지 직선이 비어 있으면** 잡을 수 있다(자기·쿠키 충돌체 제외한 `Linecast`). 높이 상한은 괴물 키 기준 `MaxGrabHeight`(GameSettingsSO, 기본 6 m — 괴물 발 기준 쿠키 발 높이) 추가.
2. 실제 점프 높이 측정(Play Mode에서 쿠키 점프 최고점, 달리기 점프 포함) → `MapPassabilityCheck.CookieRise`를 실측값으로. 그러면 통행 검사가 실제로 올라설 수 있는 곳을 찾는다.
3. 그래도 "쿠키만 닿는 곳"(괴물이 수평 3.87 m 밖)이 남는 구조물 윗면은, 그 윗면 위에 **보이지 않는 경사 지붕 충돌체**(쿠키가 미끄러져 내려옴)를 놓는 도구(`Fix Perches`, 맵별 표 — 자동 검출 결과로 채움)로 막는다.

**검증**: EditMode — 통행 검사 실측 높이로 5개 맵 통과. Play Mode(놀이공원) — 쿠키를 구조물 위(검출된 자리)에 두고 괴물 조준 → `HasGrabAimTarget` 참 → 잡기 성공 기록.

---

## 12. 단계

| 단계 | 내용 | 결과물·검증 | 상태 |
|---|---|---|---|
| R0 | §13 결정 | 이 문서 갱신 | ✅ 2026-10-09 |
| R1 | 1·2 상자·장치 길게 누르기 + 상자 여는 소리·획득 소리(C) + 획득 소리 지연(A) | 코드·프리팹·음원, EditMode 시험, Play Mode 사진·소리 기록 | ✅ 2026-10-09 — §15 R1 |
| R2 | 3·4·7(소리 부분) 로비 곡·캔디숲 로켓 3개·동굴 소리 교체 + **결과 화면 곡 후보 제작(넣지 않음)** | 음원 교체(백업), 청취 묶음(결과 곡은 징글 3개에 이어 붙인 묶음), Play Mode 재생 기록 | ✅ 2026-10-09 — §15 R2(결과 곡은 R7 승인 대기) |
| R3 | 5·6·8 대기실 마녀 집·베이커리 오븐 50%·회전목마 방향 | 전후 사진·밝기 수치 | ✅ 2026-10-09 — §15 R3 |
| R4 | 7(원인)·9 관전 소리·관전 대상 규칙(탈출 = 스파이·괴물 제외, 부서짐 = 스파이 포함)·Space 전환 | 재현 기록, 규칙 시험, Play Mode | ✅ 2026-10-09 — §15 R4(실제 순환은 멀티 확인 목록) |
| R5 | 10·11 놀이공원 충돌체·잡기 | 도구·빌더 수정, MapCompactTests·TwistedTests, Play Mode | ✅ 2026-10-09 — §15 R5 |
| R6 | 전체 테스트·Play Mode·빌드·문서 | 테스트 결과, 빌드 한 판, README·관련 문서 갱신 | ✅ 2026-10-09 — §15 R6 |
| R8 | 청취 의견(2026-10-09): 탑승·탈출 성공·스파이 로켓·상자 소리 싱크·결과 징글·상자 z-fighting | 음원 교체, Play Mode 기록, 상자 면 간격 측정·사진 | ✅ 2026-10-09 — §15 R8 |
| R9 | 괴물 잡기 소리 그로테스크(후보 3개 → 3번째 승인 2026-10-10) | 음원 교체, Play Mode 소리 시점·사진 | ✅ 2026-10-10 — §15 R9 |
| R10 | 괴물 발소리 질척·그로테스크(후보 승인 2026-10-10) | 음원 교체, Play Mode 걷기 기록 | ✅ 2026-10-10 — §15 R10 |
| R7 | (결과 곡 승인 뒤) `MusicId.Result` 추가·규칙·시험·카탈로그 | Play Mode 결과 단계 재생 기록 | ✅ 2026-10-11 — §20.3(R2 후보 대신 새 후보 `Result_A`) |

순서 이유: R1은 코드 변경이 가장 크고 다른 것과 겹치지 않는다. R5는 충돌체를 바꾸므로 통행 테스트를 마지막에 한 번 더 돌린다. R7은 결과 곡 청취 승인 뒤에만.

## 13. 결정 — ✅ 2026-10-09
| # | 질문 | 결정 |
|---|---|---|
| Q1 | 9번 "스파이, 몬스터 제외" | **A** — 탈출한 쿠키의 관전 대상에서 스파이·괴물 제외, Space로 남은 일반 쿠키 사이를 돈다. **부서진 쿠키의 관전 대상에는 스파이 포함**(괴물은 제외 — 지금과 같음) |
| Q2 | 2번 상자에서 재료를 받을 때의 획득 소리 | **C 다음 A** — `ItemPickup`을 음정 없는 소리로 다시 만들고, 상자에서 받을 때는 뚜껑 소리 뒤 0.45초에 낸다 |
| Q3 | 결과 화면 곡 | 로비 곡을 쓰지 않고 **결과 화면 전용 곡을 따로 제작** → 들어 보고 승인 후 넣기(R7) |
| Q4 | 길게 누르기 범위 | **상자와 장치만**(스파이 로켓은 장치와 같은 규칙으로 봄). 장치 탑승·문·줍기는 즉시 — 탑승을 2초로 할지는 진행 중 바꿀 수 있음(값 하나) |

## 14. 위험
| 위험 | 대응 |
|---|---|
| 소품 충돌체를 메시 그대로 바꾸면 쿠키가 낮은 소품 위에 올라감 | 11번 잡기 보강 + 실측 점프 높이 통행 검사 + 경사 지붕 |
| 오목 MeshCollider 증가로 물리 비용 | 정적 오목은 비용이 작다. 메시는 로우폴리(소품 500~3,000 삼각형). 프레임 확인 |
| 대기실 조명 추가로 프레임 | 그림자 없는 스포트 3개, 점광원 총 17 → 20 |
| 상자 누르는 동안 다른 사람이 먼저 엶 | 방장 판정은 그대로(먼저 도착), 취소 처리 |
| 장치 넣기가 2초로 길어져 탈출 속도가 느려짐 | 실제 플레이 뒤 시간 조정(직렬화 값). 빼앗기도 같은 2초라 공정 |
| 관전 종류를 진입 때 넘기면서 호출부를 빠뜨림 | 세 호출부 모두 바꾸고, 인자 없는 옛 메서드는 지운다(컴파일 오류로 잡힘) |
| 회전목마 방향 판단 착오 | 위에서 찍어 말 머리 방향을 먼저 확인 |

## 15. 결과 기록

### R1 ✅ 2026-10-09
- 코드: `IHoldInteractable`·`HoldProgress`(새 파일)·`CharacterInteractor` 길게 누르기·`InteractionPromptUI.SetProgress` + 프리팹 `ProgressRing`(Filled Radial360, 위에서 시계 방향). 상자 2초(스파이 상자는 스파이가 아니면 0 → 원래 동작), 장치 설치·훔치기 2초, 장치 탑승·로켓 탑승은 바로. `EscapeAudioPresenter`가 상자에서 나온 물건 획득 소리를 0.45초 늦게 냄.
- 시험용 에디터 전용 입력 `PlayerInput.EditorInteractPress/Held`(빌드에는 없음). 누름은 GetKeyDown처럼 **그 프레임의 모든 읽기**에 보이도록 함(처음엔 한 번 읽으면 지워져 괴물 잡기 검사에 먹혔음 → 고침).
- 음원: `ItemPickup`(종이·천·나무, 음정 없음, −27.1 LUFS), `ChestOpen`(걸쇠·삐걱·쿵·먼지, −17.2 LUFS) 교체, 이전 파일은 `Source~/s8_backup/`, 원본 `Source~/r1009/final/`.
- EditMode: `Request1009Tests` 2/2 통과. 컴파일·콘솔 깨끗.
- Play Mode(놀이공원, 프레임 단위 기록):
  - 상자 계속 누름: 링 0.01 → 1.00이 0.2초에 0.1씩, **2.00초**에 열림·물건 손에 쥠.
  - 1초에 뗌: 링 0.30에서 꺼지고 상자 그대로(물건 안 나옴).
  - 장치 설치: 2.00초 누른 뒤 칸 3 → 4.
  - 소리 기록: `ChestOpen` 12.60 → `ItemPickup` 13.05(**+0.45초**), `DeviceInsert` 정상.
  - 화면: `images/r1009/r1_ring.jpg`(E 아이콘 둘레 노란 링이 채워지는 중).

### R2 ✅ 2026-10-09
- 스크립트 `request1009_sound.py r2`(공용 도구 `twisted_final.py` — 바퀴 길이가 정수 초가 아닐 때 바탕 질감 샘플 수를 맞추도록 한 줄 고침).
- **로비 곡** `BGM/Lobby.ogg`: 오르골 주선율을 빼고 **낮게 친 피아노 + 첼로 같은 낮은 현**이 선율을 받는 D단조 왈츠(3/4 76, A16–B16–A′8, 94.7초, −18.0 LUFS, 이음매 0.0010). 오르골은 A′에서 멀리 늘어진 메아리로만, B에 작은 합창. Play Mode LobbyScene: `current=Lobby`, 덱 클립 `Lobby 94.7s` 재생 중, 콘솔 깨끗.
- **캔디숲 로켓**(음정·반짝이 없음, 크기는 S8과 같음): `CakeRocketRise` 3초 = 모터 떨림(잡음) + 금속 걸림 3번 + 부스러기 + 김 빠짐(−13.8/S8 −13.5 LUFS) · `CakeIgnite` 2초 = 도화선 0.5초 → 점화 '푸웅' → 불꽃 커지는 차오름이 2초 발사로 이어짐(−15.3) · `CakeLaunch` 5초 = 추진 굉음이 커졌다가 고역부터 줄며 멀어짐 + 끝 메아리(−18.7). Play Mode 캔디숲 장치 완성·탑승·출발: `CakeRumble → CakeCrack → CakeBurst → CakeRocketRise`, 출발 `CakeIgnite → CakeLaunch` 모두 재생 기록.
- **동굴** `AmbCave`: −26 → **−22 LUFS**, 잔향 밖에 또렷한 물방울 22개 추가(60초 반복).
- 교체 5개: 바로 앞 파일 `Source~/r1009/before/`, S8 원본 `Source~/s8_backup/`(없을 때만), 새 원본 `Source~/r1009/final/`.
- **결과 화면 곡 후보(넣지 않음)**: A단조 → C장조로 끝나는 3/4 66, 24마디 65.5초, −20.0 LUFS, 이음매 0.0023 — 셀레스타 선율 + 아주 작은 오르골 겹침 + 현 패드 + 하프. `Source~/twisted/review/Result_candidate.ogg`, 청취 묶음 `reel_Jg{EscapeSuccess,EscapeFail,MonsterWin}_to_Result.ogg`, 교체 소리 묶음 `reel_R2.ogg`. → 승인되면 R7.

### R3 ✅ 2026-10-09
- **대기실 마녀 집**(`TwistedAtmosphere`): 안개 0.03 → 0.012, 노출 +0.3 → +0.5, 등불 배율 0.75 → 1.0(V1이 이미 들어간 씬에서 한 번만 되돌림 — 등불 14개, 깜빡이 기준 강도도 같이). `TW_WitchHouse` 아래 앞(주황)·양옆(보라) 바닥 스포트 3개(범위 25 m, 75°, 그림자 없음) + 지붕 달빛 스포트 1개. 창문 재질 2개는 `Assets/Maps/GameLobby/Materials/*_Lobby.mat` 사본(발광 ×1.8)을 집에만(12칸). 새 메뉴 `Tools/TagOfChaos/Maps/Apply Game Lobby Look`(전체 메뉴에도 포함).
  - 집 영역 평균 밝기(출발점 방향): 25 m 0.039 → **0.155**, 45 m 0.025 → **0.115**, 65 m 0.013 → **0.062**. 사진 `images/r1009/r3_lobby_before_after.jpg`(왼쪽 전, 오른쪽 후).
- **베이커리 오븐**(`OvenSequence.BrightnessScale = 0.5`): 점광원 세 항 모두 ×0.5, `Oven_Light` 발광은 이 렌더러만 MaterialPropertyBlock으로 ×0.5(공유 `ME_Glow_White` 그대로), 출발 섬광 입자 120 → 60. Play Mode(문이 다 열린 뒤 같은 자리): 점광원 6.50 → **3.25**, 화면 평균 0.642 → 0.493, 하얗게 날아간 화소 1.9% → 0%. 사진 `images/r1009/r3_oven_before_after.jpg`.
- **회전목마**: 앞에서 찍어 보니 앞쪽 말 머리가 −X(화면 오른쪽)인데 +Y 회전은 앞쪽을 +X로 보냄 → 거꾸로 확인. `MapSceneBuilder.CarouselSpinSign = −1`, 메뉴 `Fix Carousel Direction`으로 클립만 다시 씀(0 → −360°, 40초, 반복). Play Mode: 5초에 yaw 310.9° → 265.7°(−9°/초), 앞쪽 점이 −X로 이동 = 말 머리 방향. 콘솔 깨끗.

### R4 ✅ 2026-10-09
- **§7 지하 소리 원인 확인**:
  1. 지하 바닥 격자 검사(1 m, 땅 아래에서 쿠키가 설 수 있는 바닥 2,353칸 중 지형 아랫면·땅 위 모서리 제외): **모두 `AMB_Underground` 안**. 영역은 고칠 곳 없음. 회귀 시험 `TwistedTests.Gingerbread_UndergroundFloorsAreInsideCaveZone` 추가.
  2. Play Mode(진저브레드 오프라인): 지하 (−34, −7.4, 0)에 빈 대상을 두고 관전과 같은 `Camera_Ctrl.SetFollowTarget`으로 따라감 → 듣는 위치 (−34, −5.8, 0), `AMB_Underground` 안·재생 중(`AmbCave` 음량 0.55), 바탕음 꺼짐. **마녀에게 죽어 관전 모드에 들어간 뒤에도 같은 결과**.
  3. 그래서 관전 경로·영역은 정상이고, 남은 원인은 **동굴 소리가 작고 물방울이 묻힌 것** → R2에서 `AmbCave` −26 → −22 LUFS + 또렷한 물방울 22개로 고침. 실제 다른 사람을 따라 내려가는 확인은 멀티 확인 목록에 남긴다.
- **관전 규칙**: `Monster/SpectateRules.cs`(새) — `SpectatorKind { Escaped, Broken }`, `IsCandidate`(탈출 = 일반 쿠키만, 부서짐 = 스파이 포함, 괴물은 부서짐 + 프리팹 설정일 때만), `Merge`(부서짐이 이김). `SpectatorController.EnterSpectatorMode(SpectatorKind)` — 부서짐 3곳(`HideOrSeekPlayer` 잡힘·마녀, `CookieLifeStatePresenter`)은 `Broken`, `EscapeCharacterState`는 `Escaped`. 이미 관전 중에 `Broken`이 오면 종류만 바꾸고 보던 대상이 후보가 아니면 넘김.
- **Space**: 탈것 분기보다 먼저 읽음 → 탈것을 보는 중 Space = 탈것 보기 끝(`vehicleDismissed`) + 다음 사람. 탈것을 보는 동안 안내 `SpectatorLabel.vehicleText` = "탈것을 보는 중 (Space: 다른 사람 보기)"(`GameSceneCore.prefab`, `\uXXXX`로 입력). 관전 중인 자기 쿠키는 `IsMovementLocked`라 Space가 점프로 가지 않음(코드 확인).
- 덤으로 고침: 탈것에서 기다리던(키네마틱) 쿠키가 마녀에게 죽을 때 "Setting linear velocity of a kinematic body" 경고 → `HideOrSeekPlayer` 두 곳에서 키네마틱이면 속도를 건드리지 않음.
- 시험: `Request1009Tests` 10/10(관전 표 6칸 + 괴물·숨김 + 병합), `TwistedTests` 19/19. 에디터 전용 `PlayerInput.EditorSpectateNextPress` 추가.
- Play Mode(놀이공원, 프레임 기록): 탑승 대기 0.33초 `kind=Escaped, vehicle=True, follow=Car_0, 안내 보임` → 0.51초 Space → `vehicle=False, dismissed=True`(남은 사람이 없어 마지막 자리에 머묾, 안내 숨김) → 2.50초 대기 중 마녀 → `kind=Broken`. 콘솔 깨끗.

### R5 ✅ 2026-10-09
- **맵 물체 상자 → 오목**: `MapSceneBuilder` — 껍질 한도(면 256)를 넘은 메시는 분류와 상관없이 정적 오목 MeshCollider(메시 경계 상자를 만들지 않음). 메뉴 `Fix Prop Box Colliders`로 지금 씬을 고침: 놀이공원 `CUR_CircusTent_Small_17·21·23·26` 4개(다른 맵 0개).
- **내 소품**: `TwistedPropBuilder.AddColliders` — 부품마다 자기 메시 그대로의 오목 MeshCollider, 2.6 m 투명 확장 삭제(`MinColliderHeight` 없앰). 숨을 곳의 `COL_*` 상자는 그대로. 프리팹 21개 다시 만듦 → 5개 맵 소품 상자 0개(놀이공원 메시 13·COL 상자 24).
- **볼록 껍질 빈 곳**: `Editor/Maps/ConvexGapScanner.cs`(새) — 껍질 안인데 실제 메시로는 빈(바닥 위 2 m 이상 비고 닫힌 덩어리 속이 아닌) 칸 면적을 잰다. 메뉴 `Report Convex Gaps`·`Fix Convex Gaps`. 5개 맵에서 133개가 걸렸지만 집·나무·컵케이크는 바꾸면 괴물이 못 들어가는 숨을 곳(문 안·가지 밑)이 생기므로 **검토한 목록만** 고침: 놀이공원 네온 부스 17개(차양이 카운터보다 넓어 껍질이 옆 통로까지 비스듬히 막음) + 풍선 다발 2개. 소나무 9개는 제외(가지 밑 숨을 곳). 맵 빌더도 같은 목록 규칙.
- **괴물 잡기**(`MonsterGrabKillTrigger`): 조준선이 쿠키보다 먼저 구조물에 맞아도, 괴물 **눈 또는 손 높이(1.6 m)**에서 쿠키 가슴까지 직선이 비어 있으면 잡음. 높이 상한 `GameSettingsSO.MaxGrabHeight` = 6 m(쿠키 발 − 괴물 발). 수평 거리 규칙은 그대로.
- **점프 높이 실측**: 쿠키 `jumpPower` 6, 중력 −9.81 → 최고 **1.78 m** = 통행 검사의 `CookieRise` 1.8 m와 같아 그대로 둠. 통행 검사에서 쿠키만 닿는 3 m² 이상 무리가 5개 맵 모두 0개라 `Fix Perches`(보이지 않는 경사 지붕)는 만들지 않음.
- 통행 검사(놀이공원): 쿠키가 닿는 칸 65,605 → **66,748**, 괴물이 닿는 칸 46,935 → **48,593**, 쿠키만 닿는 칸 30(무리 0). 다른 4개 맵도 깨끗.
- 시험: `MapCompactTests` 25/25, `TwistedTests` 20/20(소품 충돌체 규칙을 "자기 메시 오목"으로 바꿈 + `Carnival_NoBoundingBoxPropsAndListedHullGapsAreConcave` 추가), `Request1009Tests` 11/11(`Grab_ReachIsHorizontalWithHeightCap` 추가).
- Play Mode(놀이공원):
  - 부스 카운터 위(1.67 m, 차양 아래) 쿠키 + 3.5 m 앞 괴물: 조준선이 0.72 m에서 부스에 먼저 맞음 → **이전 규칙은 막힘**, 새 규칙 `HasGrabAimTarget = True` → 잡기 → 쿠키 부서짐. 사진 `images/r1009/r5_grab_counter.jpg`(괴물 눈에서는 간판에 가려 다리만 보임 — 그래서 손 높이 선을 더함).
  - 5 m 벽 너머 3.5 m 쿠키: `HasGrabAimTarget = False`(벽 너머로는 여전히 못 잡음).
  - 쿠키 자동 걷기(`MapPlaytestDriver`)로 텐트 17·26의 예전 상자 모서리를 대각선으로 통과: 둘 다 도착, 다시 찾기 0번(7.7 m·7.2 m).
  - 콘솔 깨끗(도구 실행 중 Unity가 내는 "Convex Mesh … partial hull" 경고 1건은 껍질 한도 검사용 굽기에서 나온 것 — `Fix Prop Box Colliders`에서 다시 굽지 않도록 고침).

### R6 ✅ 2026-10-09
- EditMode 전체 **215개 중 209개 통과**. 실패 6개는 V6 때와 같은 `BuildSceneTests.ReleaseScene_HasNoDevScripts` — 대기실·5개 맵 씬에 저장된 사용자의 시험용 `GameObject`(OfflineModeBootstrap)라 손대지 않음(README 남은 확인).
- Play Mode 점검(대기실 + 5개 맵, 오프라인, 추격 단계): 모두 방 입장, 콘솔 오류·경고 0. 대기실 곡 `GameLobby`, 맵 바탕 환경음 켜짐(공장은 바탕음 없음 — 원래 설계).
- 빌드 `Builds/R1009Check/`(Windows 64, 씬 7개): **성공**, 오류 0, 경고 2(셰이더 `pow` 경고·PUN 재컴파일 알림 — 이번 변경과 무관), 319 MB, 53초. 실행 20초: 로비 진입·서버(kr) 연결, 로그 예외 0.
- 문서: README의 `Request1009Plan.md` 행 ✅, 남은 확인에 결과 곡 청취·멀티 관전 확인·대기실 조명 추가.
- **R7(결과 화면 곡 넣기)은 청취 승인 뒤** — 후보 `Assets/10. Audio/Source~/twisted/review/Result_candidate.ogg`, 묶음 `reel_Jg*_to_Result.ogg`.

### R8 ✅ 2026-10-09 (청취 의견 반영)
- 사용자 의견: 로비 곡은 이대로 확정. 캔디숲 로켓 탑승 소리·스파이 로켓·게임 끝 소리가 유아틱, 상자 소리가 열림과 안 맞음, 상자 z-fighting.
- **원인**: 탑승 `BoardHop`(마림바 도·미·솔)·`EscapeSuccessSelf`(마림바+셀레스타+반짝이)·스파이 로켓 `RocketInsert`(스프링 '뾰잉')·`RocketLiftoff`(휘파람처럼 오르는 음)·결과 징글 3개(오르골·셀레스타·하프·오르골 웃음)가 장난감 음색. 상자 뚜껑은 상태가 바뀌는 프레임에 바로 젖혀지는데(`MaterialChest`) R1 소리의 '쿵'이 0.56초 뒤.
- **교체**(`request1009_sound.py r8`, S8과 같은 크기):
  - `ChestOpen`: 걸쇠·뚜껑 쿵을 0초(시작 0.016초)에, 삐걱·먼지는 짧게. 상자에서 나온 물건 줍는 소리 지연 0.45 → **0.3초**(`EscapeAudioPresenter.ChestPickupDelay`).
  - `BoardHop`(탈것 공용): 금속 발판 → 좌석 쿵 → 안전 바 철컥. `RocketHatch`: 무거운 해치 손잡이 → 기압 → 닫힘. `RocketInsert`: 금속 끼움 + 래칫.
  - `EscapeSuccessSelf`: 낮은 현 A 5도 + 멀리 종 하나 + 바람이 걷힘.
  - 스파이 로켓 `RocketIgnite`·`RocketLiftoff` = 캔디숲 `CakeIgnite`·`CakeLaunch`(같은 2초 점화 → 발사 시간표).
  - 결과 징글: `JgEscapeSuccess` 낮은 현 Am→F→C + 금관 + 종 · `JgEscapeFail` 내려가는 현·콘트라베이스 + 멀리 종 + 바람 · `JgMonsterWin` 금관 B♭→A + 큰 북 + 합창 + 짐승 숨(오르골 웃음 삭제). 각 5초 −16 LUFS.
  - 청취: `Source~/twisted/review/reel_R8.ogg`(이전/새 번갈아, 순서 `reel_R8_order.txt`), 결과 곡 후보 묶음 `reel_Jg*_to_Result.ogg`도 새 징글로 다시 만듦.
- **상자 z-fighting**(`CHEST.fbx`): 받침이 몸통 옆면과 같은 평면(간격 0)이고 띠·뚜껑 테두리가 5 mm 안쪽. `EscapeModelImportPostprocessor`(버전 4)가 임포트 때 부품별로 키움 — 받침 수평 ×1.010, 몸통 띠 ×1.012, 몸통 걸쇠 ×1.022, 뚜껑 껍질 ×1.022, 뚜껑 띠 ×1.034(+아래로 4 mm), 뚜껑 걸쇠 ×1.060(+앞으로 6 mm), 기준점은 껍질 바닥 가운데. 처음엔 법선 방향으로 띄웠는데 각진 모서리가 갈라져 선이 보여 부품별 배율로 바꿈.
  - 측정: 서로 다른 부품의 같은 방향 면이 4 mm 안으로 겹치는 곳 270쌍 → 보이는 면에서는 0(바닥 밑 면만 남음). 사진 `images/r1009/r8_chest_after.jpg`(가까이서 갈라짐·깜빡임 없음), 3 m·10 m에서도 깨끗.
- **Play Mode**:
  - 상자: 뚜껑이 젖혀진 프레임 2270에 `ChestOpen`, 0.3초 뒤 `ItemPickup`.
  - 캔디숲 한 판: 탑승 `BoardHop`·`EscapeSuccessSelf` → `CakeIgnite` → `CakeLaunch` → 결과 징글 `JgEscapeSuccess`(5.00초 새 클립).
  - 스파이 로켓: `RocketInsert`×2 → 탑승 `RocketHatch`·`EscapeSuccessSelf` → `RocketIgnite` → `RocketLiftoff` → `JgEscapeSuccess`.
  - 콘솔 깨끗. `AudioTests` 58/58, `Request1009Tests` 11/11.

### R9 ✅ 2026-10-10 (괴물 잡기 소리)
- 의견: 잡을 때 소리가 부실함 → 촉수로 잡는 그로테스크. 후보 1(빨판 팝 위주)은 "공포와 안 어울림", 후보 2(낮은 충격·불협 현·숨), **후보 3(후보 2 + 목구멍 꾸르륵·질척 짓이김·힘줄처럼 늘어나는 촉수·반죽처럼 찢기는 과자·가루를 빨아들이고 삼킴) 승인**. 피·내장 소리는 없음(고어 기준). 스크립트 `request1009_sound.py r9c`, 청취 `Source~/twisted/review/reel_R9c_grab.ogg`(후보 2·3 원본 `Grab_candidates_horror/`·`Grab_candidates_grotesque/`).
- 교체(S8과 같은 크기): `MonsterGrab` 1.1 → **1.55초**(잡기 애니메이션 1.1~1.53초의 무음 구간을 채움) · `MonsterSquash` 0.45 → 0.8초 · `CookieCrumble` 1.0 → 1.8초(빨아들임·꿀꺽·여운). 이전 파일 `Source~/r1009/before/`.
- **`CookieGrab`은 되돌림**: 괴물 잡기가 아니라 다른 쿠키가 들어 올릴 때 나는 소리(`CookieAudio` — 괴물 처형 중에는 내지 않음)라 촉수 소리를 넣으면 안 됨. 처음 분석에서 잘못 묶었던 것. 원래 파일로 복구(0.13초).
- Play Mode(놀이공원, 괴물이 3.2 m 앞 쿠키 조준 → 잡기): `MonsterGrab` 0초 → 애니메이션 진행 0.58에서 `MonsterSquash`(0.80초 클립) → 0.63에서 `CookieCrumble`(1.80초 클립) → 애니메이션 끝. 사진 `images/r1009/r9_grab_play.jpg`(들림 → 눌림). 콘솔: 이번 변경과 무관한 에디터 내부 경고(JobTempAlloc) 1건 외 깨끗. `AudioTests` 58/58.

### R10 ✅ 2026-10-10 (괴물 발소리)
- 의견: 걷는 소리가 "툭툭"뿐 → 질척·그로테스크. 지금 구조(0.5초마다 `MonsterStep_1~3` 중 무작위, `MonsterAudio.WalkStepInterval`)는 그대로, 3종만 새로(각 0.5초, S8과 같은 크기): 묵직한 쿵 + 질척 짓눌림 + 발밑 과자 부스러기 → 끈적한 바닥에서 촉수 발이 떼어짐(공명이 끌려 올라가는 '쩌억', 음정 있는 팝 없음) → 걸음 사이 낮게 끌림, 2번에만 목구멍 꾸르륵. 스크립트 `request1009_sound.py r10`, 청취 `Source~/twisted/review/reel_R10_steps.ogg`·`Step_candidates/`. 이전 파일 `Source~/r1009/before/`.
- 시험용 에디터 전용 입력 `PlayerInput.EditorMove`(이동 키를 누른 것처럼, 빌드에는 없음) 추가.
- Play Mode(놀이공원, 괴물 앞으로 걷기 7초): 상태 `Walk` 진입과 동시에 첫 발소리, 이후 **0.50초 간격 10걸음**, 3종이 무작위로 섞임(2·3·2·3·3·1·1·1·3·2), 클립 0.50초. 본인 괴물이라 2D(다른 사람 화면에서는 같은 클립이 몸을 따라가는 3D). 콘솔: 에디터 그래프 창 내부 NullReferenceException(`UnityEditor.Graphs.Edge.WakeUp`, 게임 코드 아님) 외 깨끗.

---

# 16. 2026-10-11 추가 요청 8건 계획 (단계 N0~N9)

- 작성: 2026-10-11 · 상태: **✅ 완료 N0~N9 (2026-10-11)**
- 근거: 아래 "지금 코드"는 D: 프로젝트(`D:\3DClaudeTagOfChaos\TagOfChaos`)의 실제 소스·프리팹·애니메이션·씬을 Unity에서 열어 확인한 값이다. 줄 번호는 작성 시점 기준. 참고 사진 `CookieCarrying.png` 확인함.
- 작업 규칙은 위와 같다(컴파일·콘솔 → Play Mode → 단계 끝나면 §16.9 표에 ✅, 한국어 UI는 `\uXXXX`, 원본 음원은 `Source~`).

## 16.0 요청 목록
| # | 요청 | 단계 |
|---|---|---|
| 1 | 대기 시간에는 상자가 안 보이다가 끝나면 나타남 | N1 |
| 2 | 탈출용 아이템(재료)을 들면 두 손으로 드는 모션 | N4 |
| 3 | F로 다른 쿠키를 들 때 공중에 떠 보임(특히 달릴 때) → 두 손으로 안아 들기 | N3 |
| 4 | 아이템을 얻으면 인벤토리 칸에 아이템 그림 | N2 |
| 5 | 들고 걷기·달리기 모션 없음 → 한 손 아이템은 오른손에 쥐고, 두 손 아이템은 쿠키 들기 모션 | N4 |
| 6 | 설정에 소리 출력 장치(스피커·헤드폰·헤드셋) | N6 |
| 7 | 베이커리 탈출구 주변: 열리기 전엔 고장 난 소리 → 열리면 지금 소리 | N7 |
| 8 | 어두운 분위기 작업 때 생긴 시야 감소(화면 가장자리 어둡게) 제거 | N5 |

## 16.1 상자 — 대기 시간에는 숨기기 (요청 1)

**지금 코드**
- 상자는 방장이 판을 시작하면(`EscapeManager.CanInitialize` — `PaintPhaseEndTime`과 괴물이 정해진 순간, `Escape/EscapeManager.cs:134-135`) 상태가 만들어지고, `RefreshViews`(`:190-201`)가 곧바로 `MaterialChest.Show`(`Escape/MaterialChest.cs:32-39`)로 켠다. 그래서 **색칠(변장) 시간부터 상자가 보인다**.
- 이미 "행동 가능" 판정은 있다: `EscapeManager.ActionsAllowed => GamePhaseState.Current != GamePhase.Paint`(`:75`). 상자 `CanInteract`도 이것을 본다(`MaterialChest.cs:58-59`) — 보이기만 하고 못 여는 상태다.
- 단계 해석은 `Core/GamePhaseState.cs`: Lobby(판 전) → **Paint(변장 시간)** → AwaitingMonster → Hunt.

**바꿀 것**
1. `EscapeManager`에 `ChestsVisible => ActionsAllowed` 기준을 두고, `Update`에서 단계가 바뀐 순간(이전 값과 비교, 프레임마다 RoomProps를 다시 읽지 않도록 0.2초 간격) `RefreshViews()`를 다시 부른다. 모든 클라이언트가 각자 계산 — 네트워크 변경 없음.
2. `RefreshViews`: `ChestsVisible`이 거짓이면 모든 상자 `Hide()`(상태·재료 배치는 그대로, 보이기만 끔).
3. `MaterialChest.Show`에 "처음 나타남" 연출: 0.35초 동안 크기 0→1.08→1(살짝 튀어나옴) + 작은 먼지 파티클. 이미 보이던 상자(뚜껑 열림 갱신 등)에는 연출 없음. 판 중간에 들어온 사람은 연출 없이 바로 보임.
4. 나타나는 소리: 결정 질문 Q2.

**검증**: EditMode 시험(단계별 `ChestsVisible`). Play Mode — 방을 시작 상태로 만들고(Paint 종료 시각을 미래로) 상자 0개 보임 → 시각을 지나게 하면 상자 전부 보임·E 2초로 열림. 전후 사진.

## 16.2 인벤토리 칸 아이템 그림 (요청 4)

**지금 코드**
- HUD는 이미 그림을 지원한다: `EscapeHud.RefreshHotbar`(`Escape/EscapeHud.cs:265-283`)가 `item.Icon`이 있으면 그 그림, 없으면 흰 사각형에 `item.Tint` 색을 칠한다.
- **아이템 19개 전부 `icon = null`**(`Assets/03. SO/Escape/Items/Item_*.asset` 확인). 모델 프리팹(`ITEM_*`)은 모두 있다. 그래서 지금은 칸에 색 사각형만 보인다.

**바꿀 것**
1. 에디터 도구 `Assets/Editor/Escape/ItemIconBaker.cs`(새): 각 `ItemSO.ModelPrefab`을 빈 미리보기 장면(`PreviewRenderUtility`)에 놓고 3/4 각도·부드러운 조명·투명 배경으로 256×256 렌더 → PNG `Assets/08. Resources/ItemIcons/Icon_{ItemId}.png`(Sprite로 가져오기) → `ItemSO.EditorSetVisuals(sprite, 모델)`로 연결. 메뉴 "Tools/Escape/Bake Item Icons". 다시 실행하면 덮어쓰기.
2. 같은 모델을 색만 바꾼 것(알사탕 전지 4색·룬 4색)도 각자 렌더하므로 색이 그대로 보인다.
3. 칸 그림 자리가 정사각형이 아니면 `preserveAspect = true`.

**검증**: 도구 실행 뒤 19개 모두 icon 연결 확인(EditMode 시험: 모든 ItemSO에 icon이 있음). Play Mode에서 상자를 열어 재료·도구를 얻고 칸 스크린샷(그림 크기·색 확인). 그림 19개 한 장 모음 사진.

## 16.3 쿠키 들기 — 공중에 떠 보이는 문제 (요청 3)

**지금 코드 — 원인 3가지**
1. **붙는 위치가 손이 아니라 등 뒤 위**: 드는 쪽 `PlayerGrabController.carrySocket`(`Unit/PlayerGrabController.cs:13`, 주석 "캐릭터 등/어깨 위치")이 프리팹에서 루트 기준 **(0, 1.40, −0.20)** — 머리 높이·등 뒤다. 한편 드는 쪽 상체 레이어(`PlayerAnimator.controller`의 "Carry" 레이어, 마스크 `CarryUpperBody` = 몸통·팔·손가락, 클립 `Cookie_Carrying`)는 **두 손을 몸 앞 (±0.3, 1.05, 0.25)** 에 모은 자세다(클립을 샘플링해 측정). 손과 들린 쿠키가 1m 가까이 어긋나 있다.
2. **들린 쿠키가 위치만 따라감**: `PlayerCarryFollower.TryFollow`(`Unit/PlayerCarryFollower.cs:71-80`)는 FixedUpdate에서 `rb.position = CarrySocket.position`만 대입한다. 회전은 따라가지 않고, 들린 쿠키 자세는 `Held = Cookie_Hanging_Idle`(두 팔을 머리 위로 든 매달림 자세, 손 높이 1.85m)이라 "떠 있는" 모습이 된다.
3. **다른 화면에서는 이중 지연**: 들기 RPC는 들린 사람에게만 간다(`PlayerGrabController.cs:64` → `HideOrSeekPlayer.OnGrabbedByOwner`, `HideOrSeekPlayer.cs:80-85`). 들린 사람 화면이 드는 사람의 **보간된(늦은) 위치**를 따라가 자기 위치를 보내고, 다른 화면은 그것을 다시 보간한다(`UpdateRemote`, `HideOrSeekPlayer.cs:278-284`). 드는 사람 화면에서도 들린 쿠키는 원격 보간 위치라 달릴수록(약 5m/s) 뒤로 처진다 — 사진에서 왼쪽 위로 멀리 떨어져 보이는 이유.

**바꿀 것**
1. **누가 누구를 드는지 모든 화면이 안다**: `PlayerNetworkSync`(`Unit/PlayerNetworkSync.cs`)에 `CarrierViewId`(int, 안 들렸으면 −1) 한 필드 추가 — 들린 쿠키 소유자가 보낸다. (늦게 들어온 사람도 다음 전송에서 바로 앎. 방 프로토콜 변경은 이 필드 하나.)
2. **손 사이에 붙이기**: `PlayerGrabController`의 소켓을 고정 자식 대신 매 `LateUpdate`(애니메이션 적용 뒤)에 **두 손 뼈(`Animator.GetBoneTransform(RightHand/LeftHand)`)의 가운데**로 옮기는 `HandsCarryAnchor`(새 작은 클래스)로 바꾼다. 달릴 때 몸통이 흔들리면 들린 쿠키도 같이 흔들린다.
3. **모든 화면에서 같은 프레임에 붙이기**: 들린 쿠키는 소유자·원격 모두 `LateUpdate`에서 **자기 화면의 드는 쪽 손 위치·회전**에 위치+회전을 맞춘다(원격은 이때 `networkSync.Interpolate`를 건너뜀). 이중 지연·처짐이 없어진다. 소유자 쪽 물리(키네마틱) 대입은 지금처럼 FixedUpdate에도 유지해 충돌 판정이 어긋나지 않게 한다.
4. **들린 자세**: 들린 쿠키를 드는 쪽 팔 위에 **가로로 눕혀 안기**(엉덩이가 두 손 가운데, 몸은 드는 쪽 좌우 방향) — 결정 질문 Q1. 들린 쪽 애니메이션은 `Held`에서 축 늘어진 자세로 바꾼다(`Cookie_Idle` 첫 프레임 고정 또는 `Cookie_Hanging_Idle` 중 사진 비교로 고름). 괴물에게 잡힌 처형 연출의 `Held`(`HideOrSeekPlayer.cs:143-145`)는 그대로 둔다 — 쿠키끼리 들 때만 새 상태 `Carried`를 쓴다.
5. 드는 쪽 상체 "Carry" 레이어는 지금처럼 켠다(로컬 `PlayerGrabController.cs:68`, 원격 `RemoteIsCarrying`). 사진상 드는 쪽 팔이 들기 자세로 보이지 않는 경우가 있어 Play Mode에서 레이어 가중치·자세를 실제로 확인하고, 하체(걷기·달리기)와 섞이는지 본다.
6. 내려놓기 `Detach`(`PlayerCarryFollower.cs:44-67`)는 지금처럼 앞 1.2m — 회전을 원래대로(세움) 되돌리는 것만 추가.
7. 들린 사람 카메라: 위치가 매 프레임 바뀌므로 흔들림이 생기면 카메라 추적을 LateUpdate 이후 순서로 맞춘다(확인 후 필요할 때만).

**검증**: EditMode 시험(소켓 = 손 가운데 계산, CarrierViewId 직렬화). Play Mode(오프라인 + 원격 흉내 쿠키 하나): 서기·걷기·달리기 각각에서 들린 쿠키 엉덩이와 손 사이 거리 측정(목표 0.15m 이하), 옆·뒤 사진. 멀티(빌드 2개) 확인은 README 멀티 목록에 추가.

## 16.4 손에 든 아이템 — 한 손은 오른손, 두 손은 들기 자세 (요청 2·5)

**지금 코드**
- `HeldItemPresenter`(`Escape/HeldItemPresenter.cs`)가 쿠키 **루트**에 `CarriedItemSocket`을 만들고 고정 위치에 둔다: 두 손 `(0, 1.0, 0.45)`, 한 손 `(0.38, 0.95, 0.25)`(`:10-11, :64`). 뼈에 붙지 않고 애니메이션도 바꾸지 않아 걷거나 달려도 아이템이 몸 앞에 떠 있다.
- 아이템 종류: 두 손 16개(재료 전부), 한 손 3개(뿅망치·스턴건·물풍선 — 도구). `ItemSO.holdType`(`Escape/Data/ItemSO.cs`).
- 아이템을 든 손으로는 쿠키를 들 수 없다(`PlayerGrabController.cs:47`) → 두 가지 들기가 겹치지 않는다.
- 쿠키 뼈대는 Humanoid(Mixamo, `mixamorig:RightHand`) — `GetBoneTransform`으로 손 뼈를 찾을 수 있다.

**바꿀 것**
1. **한 손**: 소켓을 `RightHand` 뼈의 자식으로 붙이고, 아이템별 쥐는 위치·각도 `ItemSO.gripPosition / gripEuler`(새 필드, 기본값 0) — 도구 3개 값은 사진 보며 맞춤. 오른팔은 기본 걷기·달리기 클립을 그대로 따르므로 팔을 흔들면 아이템도 같이 흔들린다.
2. **주먹 쥐기**: 오른손 손가락만 덮는 마스크 `RightGrip.mask` + 손가락을 굽힌 짧은 클립 `Cookie_RightGrip.anim`(Humanoid 손가락 근육 값으로 에디터 도구가 생성)을 새 레이어 "Grip"으로 추가. 한 손 아이템을 들 때만 가중치 1.
3. **두 손**: 쿠키 들기와 같은 "Carry" 상체 레이어를 켜고, 소켓은 §16.3의 `HandsCarryAnchor`(두 손 가운데)를 같이 쓴다. 아이템 크기만큼 앞으로(`ItemSO.gripPosition`으로 미세 조정).
4. **레이어 가중치 한 곳에서**: `PlayerAnimationDriver.SetCarryLayerWeight` 대신 `SetCarry(reason, bool)`(쿠키 들기·두 손 아이템 두 이유의 OR)와 `SetGrip(bool)`. 원격 화면도 `HeldItemPresenter`가 상태(EscapeState·SelectedSlot)로 각자 계산하므로 네트워크 추가 없음. `UpdateRemote`의 매 프레임 덮어쓰기(`HideOrSeekPlayer.cs:283`)는 "쿠키 들기" 이유만 바꾸도록 수정.
5. 도구 사용 연출(`ToolShotFx` — 망치 휘두르기 등)이 소켓 위치를 기준으로 하면 오른손 기준으로 자연히 따라간다 — 확인만.

**검증**: Play Mode 사진 — 한 손 도구 3개·두 손 재료 2개를 들고 서기·걷기·달리기 각각(옆·앞). 아이템 중심과 손(가운데) 거리 측정. 아이템 바꾸기(칸 전환)·내려놓기·장치에 넣기 후 레이어 꺼짐 확인.

## 16.5 시야 감소(비네트) 제거 (요청 8)

**지금 코드**
- 어두운 분위기 작업(V1)에서 맵 5개 + 대기실의 후처리 프로필에 **비네트**(화면 가장자리 어둡게)가 들어갔다: `CandyForest 0.42 · ChocolateFactory 0.45 · CursedCandyCarnival 0.5 · GameLobby 0.42 · GingerbreadVillage 0.45 · HauntedBakery 0.45`(`Assets/Maps/*/*_PostFX.asset`, 확인값).
- 만드는 곳 두 군데: `Editor/Maps/TwistedAtmosphere.cs:49-83`(Look 값) + `:358-360`(적용), 옛 빌더 `Editor/Maps/MapSceneBuilder.cs:62-66`(Mood 값) + `:601-605`.
- 시험 `Editor/Tests/TwistedTests.cs:46`이 "비네트가 있어야 한다"고 검사한다.
- 실행 코드(`02. Scripts`)에는 비네트를 켜는 곳이 없다(검색 확인).

**바꿀 것**
1. 프로필 6개에서 비네트 설정을 지운다(색보정·안개·블룸은 그대로).
2. `TwistedAtmosphere`의 Look `Vignette` 값을 0으로, 적용 함수는 0이면 비네트를 지우게. `MapSceneBuilder` Mood 값도 0(0이면 원래 추가하지 않는 코드라 그대로 둠). 빌더를 다시 돌려도 되살아나지 않게.
3. 시험을 "비네트가 없어야 한다"로 바꾼다.
4. 가장자리가 밝아지면 화면 전체가 조금 밝게 느껴질 수 있다 — 전후 사진으로 비교만 하고 노출은 건드리지 않는다(필요하면 따로 말씀).

**검증**: TwistedTests. 맵 6곳 같은 카메라 위치 전후 사진(가장자리 밝기 수치 비교).

## 16.6 소리 출력 장치 설정 — 스피커·헤드폰·헤드셋 (요청 6)

**지금 코드**
- 소리 설정 창 `Audio/SoundSettingsPanel.cs`: 막대 4개(전체·배경음·효과음·UI)만. 값은 `Audio/AudioVolumeSettings.cs`가 PlayerPrefs(`TOC_Volume_*`)에 저장하고 `Changed` 이벤트로 재생 중인 소리에 바로 반영.
- 3D 소리 재생 칸은 `AudioRuntime.MakeSource`(`Audio/AudioRuntime.cs:112-131`)에서 `spread = 0`(좌우를 끝까지 나눔), 거리 감쇠는 코드(`SpatialGain`)가 직접 계산.
- 프리팹은 에디터 도구 `Editor/Audio/SoundSettingsInstaller.cs`가 만든다.

**설계** — 게임이 실제 장치를 알아낼 방법은 없으므로(Unity·OS가 알려 주지 않음) 사용자가 고르고, 고른 장치에 맞게 소리 방향감·음색을 바꾼다.
| 모드 | 좌우 방향감(3D 소리 `spread`) | 음색 | 의도 |
|---|---|---|---|
| 스피커 | 넓힘 60°(반대쪽에서도 일부 들림) | 그대로 | 스피커는 두 귀가 다 들으므로 너무 한쪽으로 쏠리지 않게 |
| 헤드폰(기본) | 0°(지금과 같음 — 방향 가장 또렷) | 그대로 | 괴물 위치를 소리로 가장 정확히 |
| 헤드셋 | 20° | 아주 낮은 저음 자르기(90Hz) + 효과음 −1dB | 작은 드라이버에서 저음이 뭉개지거나 찢어지지 않게, 마이크 쓰는 동안 피로 줄이기 |

**바꿀 것**
1. `AudioVolumeSettings`에 `OutputMode { Speaker, Headphones, Headset }` + `Get/SetOutputMode`(PlayerPrefs `TOC_OutputMode`, 기본 Headphones = 지금 소리와 동일) + 같은 `Changed` 이벤트.
2. 모드별 값은 순수 함수 `OutputProfile.For(mode)`(spread·저음 자르기 주파수·효과음 dB) — 시험 대상.
3. `AudioRuntime`이 `Changed`를 받아 3D 칸 전부의 `spread`를 바꾸고, 듣는 쪽(`AudioListener`) 오브젝트에 `AudioHighPassFilter` 하나를 두고 헤드셋일 때만 켠다.
4. 설정 창에 "출력 장치" 줄 — 버튼 3개(고른 것 강조), 누르면 바로 적용 + 짧은 미리 듣기(왼쪽→오른쪽으로 지나가는 효과음 1회). `SoundSettingsInstaller`로 프리팹 갱신, 문구는 `\uXXXX`.
5. `AudioSettings.speakerMode`(OS 출력 채널)는 바꾸지 않는다 — 바꾸면 모든 소리가 재시작된다.

**검증**: EditMode 시험(저장·불러오기·프로필 값). Play Mode: 모드 바꿀 때 재생 중인 3D 소리의 spread·필터 값 확인, 설정 창 사진, 다시 켜도 유지. 청취는 직접 들어 보셔야 함(헤드셋 차이는 작음 — 결정 질문 Q3).

## 16.7 베이커리 탈출구 — 열리기 전 고장 난 소리 (요청 7)

**지금 코드**
- 베이커리 탈출 장치는 `ESC_HauntedBakery_Root`(씬 `Game_HauntedBakery`, 위치 (0, 0, −26.2)) + `OvenSequence`. 소리는 시간표로만 난다(`Escape/Sequences/OvenSequence.cs:65-69`): 완성 뒤 톱니 반복음 `OvenGears`, 피스톤 `OvenPiston`, 3초에 문 굴러감 `OvenDoorRoll`, 출발 때 `OvenFlash`.
- 반복음 조건은 `(완성 뒤 초 c, 출발 뒤 초 d)`로 정하고, **완성 전에는 c = −1**(`Escape/EscapeSequence.cs:66`) → 지금은 완성 전에 탈출구 주변이 조용하다(씬에 이 근처 `AmbientEmitter` 없음 — 확인).

**바꿀 것**
1. 새 소리 `SoundId.OvenBroken`(724, 반복음): 고장 난 오븐 — 걸렸다 멈추는 톱니, 헛도는 모터, 가끔 "칙—" 꺼지는 불꽃·스파크·쇳소리, 4~6초 주기로 시동 실패. 공포 분위기 톤(유아틱 금지). 음원은 `request1009_sound.py`에 `n7` 묶음으로 합성, 원본 `Source~` 보관, 들어 볼 수 있게 묶음 파일 제공.
2. `OvenSequence.Awake`에 `AddLoop(SoundId.OvenBroken, (c, d) => c < 0f, gearA)` 한 줄 — 완성되는 순간 멈추고, 지금 소리(`OvenGears`·피스톤)가 이어서 난다. 완성 순간 "덜컹 — 시동 걸림" 연결음이 필요하면 `OvenPiston`으로 충분한지 들어 보고 결정.
3. 카탈로그(`SoundCatalogSO`)에 항목: 거리·음량은 `OvenGears`와 같게(가까이 가야 들리게), 실내 감쇠 그대로.
4. 다른 맵 탈출 장치는 요청 범위가 아니므로 그대로(원하시면 같은 방식으로 쉽게 확장).

**검증**: EditMode 시험(완성 전에만 고장 소리). Play Mode(베이커리): 완성 전 탈출구 근처에서 `OvenBroken` 재생·멀어지면 멈춤 → 재료를 다 넣어 완성 → 고장 소리 멈추고 `OvenGears` 시작(시간 기록 `Temp/audio_log.txt`). 청취 후보는 먼저 들려 드리고 승인 뒤 넣는다.

## 16.8 영향·위험
| 위험 | 대응 |
|---|---|
| 동기화 필드(`CarrierViewId`) 추가 → 옛 빌드와 섞이면 오류 | 같은 빌드끼리만 접속(지금도 같음). 멀티 확인 목록에 추가 |
| 손 뼈 기준으로 붙이면 애니메이션 흔들림이 커 보임 | 소켓 위치를 손 가운데 값과 몸통 값 사이로 섞는 비율(0~1) 하나 두고 사진 보며 조정 |
| 들린 쿠키 가로 자세가 벽·천장에 박힘 | 충돌은 지금처럼 꺼진 상태(키네마틱) — 보이기만 함. 내려놓을 때 세우고 앞 1.2m |
| 상자를 숨겼다 보이는 사이 상자 열기 요청 | 이미 Paint 동안 `CanInteract` 거짓 — 변화 없음 |
| 아이콘 렌더가 너무 어두움(어두운 분위기 재질) | 아이콘 전용 조명으로 렌더(맵 조명과 무관) |
| 비네트 제거로 화면이 밝아짐 | 사진 비교. 노출 조정은 별도 요청 시 |
| 헤드셋/헤드폰 차이가 작게 느껴짐 | Q3에서 둘을 합칠지 결정 |

## 16.9 단계

| 단계 | 내용 | 결과물·검증 | 상태 |
|---|---|---|---|
| N0 | §16.10 결정 | 이 문서 갱신 | ✅ 2026-10-11 |
| N1 | 요청 1 상자 대기 시간 숨김 + 나타남 연출 | EditMode 시험, Play Mode 전후 사진 | ✅ 2026-10-11 — §16.11 N1 |
| N2 | 요청 4 아이템 아이콘 19개 굽기·연결 | 아이콘 모음 사진, 칸 사진, 시험 | ✅ 2026-10-11 — §16.11 N2 |
| N3 | 요청 3 쿠키 들기(손 가운데 고정·모든 화면 같은 프레임·들린 자세) | 거리 측정(서기·걷기·달리기), 사진, 시험 | ✅ 2026-10-11 — §16.11 N3 |
| N4 | 요청 2·5 아이템 들기(오른손·주먹 레이어·두 손 들기 자세) | 도구 3·재료 2 사진, 레이어 꺼짐 확인 | ✅ 2026-10-11 — §16.11 N4 |
| N5 | 요청 8 비네트 제거(프로필 6·빌더 2·시험) | 맵 6곳 전후 사진, TwistedTests | ✅ 2026-10-11 — §16.11 N5 |
| N6 | 요청 6 소리 출력 장치 설정 | 시험, 설정 창 사진, 값 확인 | ✅ 2026-10-11 — §16.11 N6 → §17로 대체 |
| N7 | 요청 7 베이커리 고장 소리(후보 → 승인 → 넣기) | 청취 묶음, Play Mode 소리 기록 | ✅ 2026-10-11 — §16.11 N7(넣은 뒤 청취 확인 요청) |
| N8 | 전체 테스트·Play Mode·빌드 한 판 | 테스트 결과, 빌드 | ✅ 2026-10-11 — §16.11 N8 |
| N9 | 문서(README·멀티 확인 목록) | | ✅ 2026-10-11 |

순서 이유: N1·N2·N5는 서로 독립이고 작다. N3이 들기 기준점(`HandsCarryAnchor`)과 레이어 정리를 만들고 N4가 그것을 쓴다. N7은 청취 승인이 필요해 후보를 일찍 만들어 두고 승인 뒤 넣는다.

## 16.10 결정 — ✅ 2026-10-11
| # | 질문 | 결정 |
|---|---|---|
| Q1 | 다른 쿠키를 드는 자세 | **A** — 가로로 눕혀 두 팔로 안기 |
| Q2 | 상자가 나타날 때 소리 | **없음** — 크기 연출만 |
| Q3 | 헤드폰·헤드셋 차이 | Claude 판단에 맡김 → **3개 유지**(요청 그대로). 헤드셋은 저음 자르기 + 좌우 폭 약간 좁힘으로 헤드폰과 구별 |
| Q4 | "대기 시간" | **변장(색칠) 시간**이 맞음 |

## 16.11 결과 기록

### N1 ✅ 2026-10-11
- `EscapeManager.ChestsVisibleIn(phase)`(변장 시간만 거짓) + 0.2초마다 단계 확인 → 바뀌면 `RefreshViews`. 처음 그릴 때(판 중간 입장)는 연출 없이 바로 보임.
- `MaterialChest.Show(..., appear)`: 0.35초 0→1.08→1 크기 연출(`AppearScale`) + 바닥 먼지 14개. 소리 없음(Q2).
- Play Mode(베이커리, 오프라인): 변장 시간 동안 상자 0개·상호작용 등록 없음 → 끝나는 순간 3개 모두 나타나며 크기 0.00→1.08→1.01 기록. 사진 `images/n1_chest_appear.jpg`(변장 중 / 끝난 직후 / 0.4초 뒤). 콘솔 오류·경고 0.

### N2 ✅ 2026-10-11
- 새 에디터 도구 `Assets/Editor/Escape/ItemIconBaker.cs`(메뉴 Tools/Escape/Bake Item Icons): 미리보기 장면에서 모델을 2배 해상도로 찍어 256×256 투명 PNG로 줄이고 어두운 테를 두른다. 뒤 3/4·앞 3/4 두 각도 중 색이 더 보이는 쪽을 고른다(룬 무늬·기어 불빛이 앞면에만 있음).
- 결과 19개 `Assets/08. Resources/ItemIcons/Icon_{ItemId}.png` → 각 `ItemSO.icon` 연결(모델 빌더는 `modelPrefab`만 바꾸므로 다시 돌려도 유지). 모음 `images/n2_item_icons.jpg`.
- Play Mode(베이커리): 상자에서 기어를 받자 1번 칸과 오른쪽 위 필요 재료 목록에 그림 표시 — `images/n2_hotbar.jpg`. 콘솔 오류·경고 0.

### N3 ✅ 2026-10-11
- 새 `Unit/CarryPose.cs`(순수 계산: 두 손 뼈 가운데, 눕힌 방향, 엉덩이 자리) + `Unit/CarriedBodyPresenter.cs`(`[DefaultExecutionOrder(-50)]` — 애니메이션 뒤·카메라 앞 LateUpdate에서 들린 몸을 그 화면의 드는 쪽 손 위에 놓음).
- `PlayerNetworkSync`에 `RemoteCarrierViewId` 추가(들린 사람이 보냄). 원격 화면은 들린 몸을 보간하지 않는다. 그랩버 화면은 동기화가 오기 전 0.6초 동안 로컬 값(`SetLocalCarrierOverride`)을 쓴다.
- 등 뒤 `carrySocket` 사용 제거. `PlayerCarryFollower`는 같은 계산으로 물리 몸 위치·회전을 맞추고, 내려놓을 때 세워서 드는 쪽을 보게 한다.
- 새 상태 `PlayerMoveState.Carried`(enum 끝에 추가 — 기존 값 그대로) + 애니메이터 `Carried` 상태(에디터 도구 `Assets/Editor/Cookie/CookieAnimatorSetup.cs`). 클립은 `Cookie_Idle`과 `Cookie_Hanging_Idle`을 사진으로 비교해 **매달림 클립**을 골랐다(무릎이 굽어 팔 위에 안긴 모습). 괴물 처형의 `Held`는 그대로. 들림·내려짐 소리는 `CookieAudio`가 `Carried`로도 낸다.
- 상체 두 손 자세는 이유별로 켠다(`PlayerAnimationDriver.SetCarry(CarryReason, bool)` — 쿠키 들기·두 손 아이템).
- Play Mode(베이커리, 쿠키 2명): 들린 엉덩이와 목표점(드는 쪽 손 가운데 + 위 0.06·앞 0.22m) 차이가 서기 41·걷기(4.9m/s) 121·달리기(6.4m/s) 220프레임 모두 **0.000m**. 드는 쪽 상체 레이어 1. 내려놓으면 세워지고(up=(0,1,0)) 0.92m 앞, 잠금 해제·레이어 0. 사진 `images/n3_carry.jpg`(위: 서기 옆·앞 / 아래: 달리기). 시험용으로 두 쿠키 색을 임시로 바꿈.
- `RuleTests` 27개 통과(동기화 왕복 시험에 `RemoteCarrierViewId` 추가). 콘솔 오류·경고 0. 원격 화면(다른 컴퓨터)에서의 모습은 README 멀티 확인 목록에 추가 예정.

### N4 ✅ 2026-10-11
- `HeldItemPresenter` 다시 씀: 매 LateUpdate(애니메이션 뒤) 위치를 맞춘다. **두 손** = 두 손 뼈 가운데 + 상체 두 손 자세(`CarryReason.TwoHandedItem`), **한 손** = 오른손 뼈 위치, 아이템 아래쪽(손잡이)을 쥐도록 모델을 올리고 쥔 곳을 축으로 위쪽을 앞으로 35° 기울인다. 방향은 몸 방향을 따른다(손목 회전에 뒤집히지 않게). 원격 화면도 상태로 각자 계산 — 네트워크 추가 없음.
- `ItemSO`에 미세 조정 값 `holdOffset`·`holdEuler`(기본 0) 추가.
- **계획과 다른 점**: 주먹 쥐기 레이어(Grip)는 만들지 않았다 — 쿠키 뼈대에 손가락 뼈가 없다(`RightHand` 자식 0, 벙어리장갑 손). 레이어를 만들어도 움직일 뼈가 없다.
- Play Mode(베이커리): 기어(두 손) — 아이템 소켓과 두 손 가운데 거리 서기 109·걷기 588·달리기 710프레임 모두 0.000m, 상체 레이어 1. 망치(한 손) — 소켓과 오른손 거리 서기 104·걷기 597·달리기 769프레임 모두 0.000m, 상체 레이어 0(팔을 그대로 흔듦). 내려놓으면 레이어 0·소켓 비움. 사진 `images/n4_two_handed.jpg`·`images/n4_one_handed.jpg`. 콘솔 오류·경고 0.
- 스턴건·물풍선도 같은 한 손 규칙(자동 손잡이 위치)이다. 이번 판 상자에는 망치만 있어 사진은 망치만.

### N5 ✅ 2026-10-11
- 후처리 프로필 6개(맵 5 + 대기실)에서 비네트 설정·하위 에셋 삭제 — 새 메뉴 `Tools/TagOfChaos/Maps/Remove Vignette (All Profiles)`(`TwistedAtmosphere.RemoveAllVignettes`). 색보정·안개·블룸·노출은 그대로.
- 빌더가 되살리지 않게: `TwistedAtmosphere` Look 6개 `Vignette = 0` + 0이면 설정을 지우는 `RemoveVignette`, `MapSceneBuilder` Mood 4개 `Vignette = 0`(0이면 원래 추가하지 않음).
- 시험 반대로: `TwistedTests`가 맵 5곳·대기실에 비네트가 **없어야** 통과 — 20개 통과.
- 같은 카메라(씬 Main Camera) 가장자리/가운데 밝기(0~255): 캔디숲 34→122 / 118→123, 진저브레드 8→70 / 31→33, 초콜릿 22→110 / 124→128, 놀이공원 9→72 / 97→102, 베이커리 17→80 / 80→84, 대기실 9→41 / 20→21. 가운데는 거의 그대로이고 가장자리만 밝아졌다. 전후 `images/n5_vignette_before_after.jpg`(왼쪽 전·오른쪽 후). Play Mode 게임 화면(베이커리)도 가장자리 어둠 없음 — `images/n5_play_bakery.jpg`. 콘솔 오류·경고 0.

### N6 ✅ 2026-10-11 → **§17로 대체(2026-10-11)** — 아래 3모드는 지웠다. 실제 장치 선택은 §17.7
- `AudioVolumeSettings`: `OutputMode { Speakers, Headphones, Headset }` + `Output`/`SetOutput`(PlayerPrefs `TOC_OutputMode`, 기본 헤드폰 = 예전 소리 그대로) + 순수 값 `OutputProfile.For(mode)`. 효과음·환경음 묶음 이득에 장치별 dB를 더한다.
- `AudioRuntime`: 바뀌면 3D 칸 24개의 `spread`를 바꾸고, 듣는 쪽(Listener)의 `AudioHighPassFilter`를 헤드셋일 때만 켠다. `AudioSettings.speakerMode`는 건드리지 않는다.

| 모드 | 3D 좌우 퍼짐 | 저음 자르기 | 효과음 |
|---|---|---|---|
| 스피커 | 60° | 없음 | 0 dB |
| 헤드폰(기본) | 0°(지금과 같음) | 없음 | 0 dB |
| 헤드셋 | 20° | 90 Hz | −1 dB |

- 설정 창: 막대 4줄 아래 "출력 장치" 줄 + 버튼 3개(고른 것 캐러멜색). 누르면 바로 적용하고 듣는 위치 오른쪽 3m에서 짧은 소리를 들려준다. 줄은 `SoundSettingsInstaller.EnsureOutputRow`(메뉴 Tools/TagOfChaos/Audio/Add Output Device Row)가 프리팹에 넣고, 한글 문구(출력 장치·스피커·헤드폰·헤드셋)는 프리팹에 `\uXXXX`로 넣었다. 프리팹 하나라 ESC 메뉴(맵 5개)·대기실·로비 창에 모두 들어감(버튼 3개 확인).
- Play Mode(베이커리): 헤드폰(0°·0Hz) → 헤드셋 버튼 → 20°·90Hz·효과음 이득 0.891·저장값 2 → 스피커 60°·0Hz·1.000 → 다시 불러와도 스피커 유지 → 헤드폰으로 되돌림. 사진 `images/n6_output_device.jpg`. 콘솔 오류·경고 0. 실제 귀로 듣는 차이는 직접 확인 필요(헤드셋은 헤드폰과 차이가 작다 — Q3).

### N7 ✅ 2026-10-11 (넣은 뒤 청취 확인 요청)
- 새 소리 `SoundId.OvenBroken = 724`(8초 반복, `Assets/10. Audio/SFX/Device/OvenBroken.wav`, 원본 `Source~/r1009/final/SFX/Device/`): 걸렸다 꺼지는 모터(시동 실패 2번), 헛돌다 덜컥 걸리는 톱니 쇳소리, 전기 스파크, 새는 증기, 낮은 불협 저음, 삐걱임. 합성은 `request1009_sound.py n7`. 처음 만든 것은 80Hz 아래가 거의 전부라 노트북 스피커에서 고장 디테일이 안 들려 저음을 줄이고 중·고음을 키웠다(대역 비율 80Hz↓ −3dB, 80~300 −4.6dB, 300~1500 −10.3dB, 1.5~6k −13.1dB). −24.3 LUFS(피크 −6dB 제한) → 카탈로그 볼륨 0.75(톱니 0.5), 거리 8~60m·맵 연출 묶음(톱니와 같음).
- `OvenSequence.Awake`: `AddLoop(SoundId.OvenBroken, (c, d) => c < 0f, gearA)` — 완성 전에만. 완성 순간 멈추고 기존 `OvenGears`·피스톤·문 소리가 이어진다.
- Play Mode(베이커리): 탈출구 16m — `OvenBroken` 재생(볼륨 0.19), 21m 0.03, 90m 0(멀어지면 들리지 않음) → 다시 가까이 → 완성(CompletedAt 기록) 즉시 `OvenBroken` 멈춤·`OvenGears` 시작(17m 0.15), 3초 뒤 `OvenDoorRoll`. 콘솔 오류·경고 0.
- 청취 묶음 `Assets/10. Audio/Source~/r1009/review/reel_N7_oven_broken.wav`: ① 고장 소리 16초 ② 고장 → 완성(지금 소리)으로 넘어가는 부분. 마음에 안 드시면 이 파일만 바꾸면 된다.

### N8·N9 ✅ 2026-10-11
- 새 시험 `Assets/Editor/Tests/Request1011Tests.cs` 19개 통과(상자 단계별 표시·튀어나옴 크기, 아이콘 19개, 들린 몸 방향·엉덩이 위치·세우기, `Carried` 값 7·애니메이터 상태, 동기화 기본값, 두 손 자세 이유 합치기, 한 손 손잡이 위치, 출력 장치 값·저장·효과음 이득, 설정 창 버튼 3개, `OvenBroken` 카탈로그).
- 전체 EditMode 234개: 통과 227, 실패 6, 판정 보류 1. 실패 6개는 모두 `BuildSceneTests.ReleaseScene_HasNoDevScripts` — 씬 6곳에 원래 저장돼 있던 꺼진 시험용 `GameObject`(OfflineModeBootstrap, 씬 파일 수정 시각이 이번 작업 전) 때문이고 README "남은 확인"에 이미 있는 항목이다. 이번 작업으로 생긴 실패는 없다.
  - 중간에 `AudioTests` 2개가 새 출력 장치 버튼에 UI 클릭 소리가 없어 실패 → `Tools/TagOfChaos/Audio/Attach UI Sounds`로 붙였다. 도구가 GameSceneCore를 먼저 처리해 그 안의 버튼에 소리가 두 개씩 붙은 것을 확인하고 덧붙은 쪽을 지웠다(모든 곳 버튼당 1개).
- 빌드: Windows 64 `Builds/R1011Check/` — 성공, 오류 0·경고 0, 씬 7개, 323MB, 1분 10초.
- 문서: README 현재 문서 표·남은 확인(멀티에서 들기·아이템·상자 확인, 고장 소리·출력 장치 청취, 손가락 뼈 없음) 갱신.

---

# 17. 2026-10-11 출력 장치 다시 — 실제 장치를 골라서 소리 내기 (단계 D0~D6)

- 작성: 2026-10-11 · 상태: **✅ 완료 D0~D6 (2026-10-11)**
- 요청: N6의 스피커·헤드폰·헤드셋 3개는 **소리 성격만 바꾸는 값**이었다. 원하신 것은 이 PC에 연결된 **실제 출력 장치**(예: "Realtek 스피커", "USB 헤드셋", "모니터 HDMI")를 목록에서 골라 게임 소리를 그쪽으로 내는 것. N6을 이 기능으로 바꾼다.

## 17.1 지금 상태(확인한 값)
- Unity 6000.0.58f2, 스크립팅 Mono, 빌드 대상 Windows 64, 개발 PC Windows 11(26100).
- **Unity에는 출력 장치를 고르는 기능이 없다.** `AudioSettings`에 있는 것은 `GetConfiguration`·`SetConfiguration`·`Reset`·`OnAudioConfigurationChanged`(장치가 바뀌었다는 알림)뿐 — 늘 Windows의 기본 장치로 소리를 낸다(Reflection으로 전부 확인).
- 지금 설정 창 줄 `Row_Output`(버튼 3개)과 코드: `AudioVolumeSettings.OutputMode`·`OutputProfile`, `AudioRuntime.ApplyOutputMode`(spread·저음 자르기), `SoundSettingsPanel.outputButtons`, `SoundSettingsInstaller.EnsureOutputRow`, 시험 `Request1011Tests` 3개.

## 17.2 방법 — Windows "앱별 출력 장치"
Windows 설정 → 소리 → **앱 볼륨 및 장치 기본 설정**에서 앱마다 출력 장치를 정할 수 있다. 게임이 같은 기능을 스스로 부른다.
1. **장치 목록**: Windows Core Audio(`IMMDeviceEnumerator.EnumAudioEndpoints(eRender, ACTIVE)`)로 켜져 있는 출력 장치의 ID·이름(예: "스피커(Realtek(R) Audio)")을 읽는다. 공개 API.
2. **이 게임만 그 장치로**: Windows 내부의 앱별 기본 장치 설정(`Windows.Media.Internal.AudioPolicyConfig`의 `SetPersistedDefaultAudioEndpoint` — Windows 설정 화면과 EarTrumpet 같은 프로그램이 쓰는 것)으로 **이 프로세스만** 고른 장치로 보낸다. **PC 전체 기본 장치는 바꾸지 않는다**(다른 프로그램 소리는 그대로).
3. **Unity가 새 장치를 열게**: `AudioSettings.Reset(지금 설정)`으로 소리 엔진을 다시 시작 → 새 장치로 나온다.
4. Reset하면 **재생 중인 소리가 모두 멈춘다** → `AudioRuntime`이 직후에 배경음(지금 곡)·추격음·반복음(환경음·장치음은 다음 확인 때 자동으로 다시 시작)을 되살린다.
- C#만으로(플러그인 파일 없이) `combase.dll`·`ole32.dll` 함수를 직접 부른다. Mono에서 안전하게 COM 함수표를 직접 호출하는 방식.

## 17.3 바꿀 것
| 파일 | 내용 |
|---|---|
| `Audio/OutputDevices.cs`(새) | 장치 목록(ID·이름), 지금 장치, `TrySelect(id)`(앱별 장치 설정 + Reset), "시스템 기본"으로 되돌리기. Windows가 아니거나 실패하면 `IsSupported = false` |
| `Audio/WindowsAudioEndpoints.cs`(새) | Core Audio·AudioPolicyConfig 호출(COM 함수표 직접 호출). Windows 10 1803~21H1과 21H2 이후는 인터페이스 번호가 달라 둘 다 시도 |
| `AudioVolumeSettings` | N6의 `OutputMode`·`OutputProfile`·장치별 dB **삭제**. 대신 `OutputDeviceId`(문자열, 빈 값 = 시스템 기본) 저장 `TOC_OutputDevice` |
| `AudioRuntime` | `ApplyOutputMode`·저음 자르기 필터 **삭제**(소리 성격은 예전 그대로). 시작할 때 저장된 장치 적용, Reset 뒤 소리 되살리기, `OnAudioConfigurationChanged`(장치를 뽑음 등) 처리 — 고른 장치가 사라지면 시스템 기본으로 |
| `SoundSettingsPanel` | 버튼 3개 → **장치 드롭다운**(첫 줄 "시스템 기본" + 장치 이름들) + **새로고침** 버튼. 바꾸면 바로 적용하고 그 장치에서 짧은 확인음. 지원 안 되면 "시스템 기본"만 보이고 회색 |
| `SoundSettingsInstaller` | `Row_Output` 줄을 드롭다운·새로고침으로 바꿔 다시 만듦(UI 클릭 소리도 같이). 한글 문구 `\uXXXX` |
| 시험 | N6 시험 3개를 바꿈: 저장·불러오기, 없는 장치 ID면 기본으로, 목록 첫 줄 "시스템 기본", 드롭다운 연결 |

## 17.4 검증
- 에디터 Play Mode(이 PC): 목록에 실제 장치들이 나오는지(Windows 소리 설정의 목록과 비교), 다른 장치를 고르면 Windows "앱 볼륨 및 장치 기본 설정"에 Unity가 그 장치로 바뀌어 있는지, Reset 뒤 배경음·환경음이 다시 나오는지, "시스템 기본"으로 되돌리기. 콘솔 오류·경고 0.
- 빌드(.exe)에서 같은 확인 — 앱별 설정은 실행 파일마다 따로 저장된다.
- 장치가 하나뿐인 PC에서도 목록·선택이 오류 없이 동작.
- **실제로 다른 장치에서 소리가 나는지는 귀로 확인이 필요**하다(제가 들을 수 없음) — 헤드셋을 꽂고 골라 봐 주셔야 한다.

## 17.5 위험
| 위험 | 대응 |
|---|---|
| 앱별 장치 설정은 Windows 내부 기능(공식 문서 없음) — Windows 업데이트로 바뀔 수 있다 | 실패하면 오류 없이 "시스템 기본"으로 남고 창에 지원 안 됨 표시. 두 버전 인터페이스 모두 시도 |
| Reset 순간 소리가 0.1~0.3초 끊긴다 | 고를 때·장치가 바뀔 때만. 직후 곡·반복음 되살림 |
| 에디터에서 시험하면 **Unity 에디터**의 앱별 장치가 바뀐다 | 시험 끝에 "시스템 기본"으로 되돌린다 |
| Windows가 아닌 빌드(맥 등) | 목록 대신 "시스템 기본"만 |

## 17.6 단계·결정
| 단계 | 내용 | 상태 |
|---|---|---|
| D0 | 결정(아래) — ✅ Q1 지우기 · Q2 이 게임만 · Q3 Windows 전용 | ✅ 2026-10-11 |
| D1 | `WindowsAudioEndpoints` 장치 목록 — 먼저 이 PC에서 목록이 나오는지 확인(가능성 확인) | ✅ 2026-10-11 |
| D2 | 앱별 장치 설정 + Reset + 소리 되살리기 | ✅ 2026-10-11 |
| D3 | N6 3모드 삭제, 저장값 교체 | ✅ 2026-10-11 |
| D4 | 설정 창 드롭다운·새로고침, 프리팹 3곳 반영 | ✅ 2026-10-11 |
| D5 | 시험·Play Mode·빌드 확인 | ✅ 2026-10-11 |
| D6 | 문서(N6 기록에 대체 표시, README) | ✅ 2026-10-11 |

| # | 질문 | 제안 |
|---|---|---|
| Q1 | N6의 스피커·헤드폰·헤드셋(소리 성격) 3개는 지우나 | **지운다** — 장치 선택으로 대체, 소리는 예전 그대로 |
| Q2 | 장치를 고르면 이 게임만 바뀌게(앱별) vs PC 전체 기본 장치를 바꾸게 | **이 게임만** — 다른 프로그램 소리를 건드리지 않음 |
| Q3 | Windows 전용으로 해도 되나 | **예** — 게임 빌드가 Windows 64. 다른 OS는 "시스템 기본"만 |

## 17.7 결과 기록 ✅ 2026-10-11
- **D1 가능성 확인**: 새 `Audio/WindowsAudioEndpoints.cs`(Core Audio를 C#에서 COM 함수표 직접 호출, 플러그인 없음)로 이 PC의 켜진 출력 장치 6개를 읽었다 — 스피커(High Definition Audio Device, 시스템 기본), HDMI(NVIDIA), 이어폰(Hi-Res Audio), Digital Audio(S/PDIF), ED2431HF VA(모니터), Speakers(NVIDIA Broadcast).
- **D2 이 게임만 다른 장치로**: `SetAppOutput`(Windows 앱별 기본 장치, 재생·통신 두 역할) + `AudioSettings.Reset` → 이 프로세스의 **재생 중 소리 세션이 스피커에서 이어폰으로 옮겨 감**을 Windows 세션 목록(`IAudioSessionManager2`)으로 확인. 되돌리면 다시 스피커. PC 전체 기본 장치는 그대로.
  - `AudioRuntime.ReopenOutput`: Reset 직전 반복음(배경음·추격음·환경음·장치음) 위치를 기록해 직후 되살린다. 장치를 꽂고 뺄 때 Unity가 스스로 다시 열면(`OnAudioConfigurationChanged`) 직전 프레임 기록으로 되살리고 설정 창을 새로 그린다.
- **D3**: N6의 `OutputMode`·`OutputProfile`·장치별 dB·저음 자르기·spread 변경을 모두 지웠다(소리 성격은 N6 이전 그대로). 예전 저장값 `TOC_OutputMode`는 처음 읽을 때 지운다.
- **새 `Audio/OutputDevices.cs`**: 고른 장치 ID 저장(`TOC_OutputDevice`, 빈 값 = 시스템 기본), 시작할 때 다시 적용(그 장치가 없으면 저장값은 두고 시스템 기본으로 남) — 다시 꽂으면 다음 실행에 다시 쓰인다.
- **D4 설정 창**: "출력 장치" 줄 = 드롭다운(첫 줄 "시스템 기본" + 장치 이름, 긴 이름은 …) + "새로고침" 버튼. 고르면 바로 적용하고 새 장치에서 짧은 확인음. Windows가 아니면 시스템 기본만, 잠김. 프리팹 하나라 ESC 메뉴(맵 5개)·대기실·로비에 모두 반영(예전 버튼 줄 없음 확인). `SoundSettingsInstaller.EnsureOutputRow`가 예전 줄을 지우고 다시 만들며 새로고침 버튼에 UI 소리도 붙인다(`UiSoundInstaller.Attach` 공개). 한글 문구는 프리팹에 `\uXXXX`.
- **D5 Play Mode(베이커리)**: 드롭다운 7줄 → 이어폰 선택: 저장값·앱별 장치 = 이어폰, 이어폰 세션 재생 중·스피커 세션 쉼, 반복음 2개 계속 재생 → 시스템 기본: 스피커로 복귀·저장값 빈 값. 이어폰 고른 채 Play Mode를 끝내고 에디터 앱별 설정을 지운 뒤 다시 시작 → 시작하자마자 이어폰으로 다시 적용(세션 확인), 배경음 BakeryPaint가 장치를 바꾸는 동안 처음으로 돌아가지 않고 이어짐(9.8초 → 15.9초). 시험 뒤 에디터 앱별 설정·저장값은 시스템 기본으로 되돌림. 사진 `images/d_output_device.jpg`. 콘솔 오류·경고 0.
- 시험: `Request1011Tests` 20개(장치 없음 → 시스템 기본, ID 포장 형식, 이 PC 목록 읽기, 드롭다운·새로고침 연결·예전 버튼 없음), `AudioTests` 58개 통과.
- 전체 EditMode 235개: 통과 228, 실패 6(맵 씬의 옛 시험용 OfflineModeBootstrap — README 기존 항목, 이번 작업과 무관), 판정 보류 1. 빌드 `Builds/R1011Check/` 성공(오류 0·경고 0, 324MB).
- **직접 확인 부탁**: 실제로 이어폰·헤드셋에서 소리가 나는지는 귀로 들어 봐야 한다. 빌드(.exe)는 실행 파일마다 Windows가 따로 기억한다.

---

# 18. 2026-10-11 요청 6건 — 포탈·새 마녀·상자·마녀 등장 카메라·베이커리 곡·로비 곡 (단계 W0~W8)

- 작성: 2026-10-11 · 상태: **✅ 완료(2026-10-11) — 로비 곡 교체까지 완료(§18.9 W6)**
- 프로젝트 위치가 `F:\3DTagOfChaos\TagOfChaos`로 바뀐 것을 확인했다(이번 세션 작업 파일 모두 있음). 마녀 모델은 `F:\3DTagOfChaos\마녀FBX`.

## 18.1 진저브레드 포탈에 떠 있는 쿠키 (요청 1)
- **지금 코드**: 탄 쿠키의 진짜 몸은 이미 숨겨진다(`EscapeCharacterState.ApplyHidden`). 사진(`images/w_portal_floaters.jpg`)의 쿠키는 `RuneAltarSequence.UpdateFloating`(`Escape/Sequences/RuneAltarSequence.cs:145, 158-187`)이 일부러 만드는 **탑승객 인형**(`PassengerModel`, 0.55배)이다 — "포탈 안에서 둥둥 떠 기다린다"는 예전 연출.
- **바꿀 것**: 떠 있는 인형을 없앤다(`UpdateFloating`·`CreateFloater`·관련 필드 삭제). 빨려 들어가는 순간 연출(`BoardingFx.Suck`)은 그대로.
- **검증**: Play Mode(진저브레드) — 완성 → 쿠키 2명 탑승 → 포탈 주변에 인형 0개, 빨려 드는 연출은 보임. 사진.

## 18.2 새 마녀 — Blender 리깅 + 주먹으로 맵을 내리치기 (요청 2)
- **받은 모델**(`마녀FBX/Meshy_AI_Tattered_Witch_Scarec_...fbx`, 텍스처 4장): 뼈대 없는 정지 메시 1개, 정점 15.7만·삼각형 31.5만, **T자 자세**, 키 1.64·팔 폭 1.9(단위 m), 앞이 −Y. 허수아비 마녀(찢어진 옷·긴 머리·큰 모자·뾰족 손가락·말린 신발). 사진 `images/w_witch_source.jpg`.
- **지금 게임의 마녀**: 맵 5개 모두 맵 밖 `WITCH_Anchor`(EscapeSetup 자식)에 높이 90m. `WitchPresenter`(`Escape/WitchPresenter.cs`)가 5초 동안 투명→불투명, 타임어택 동안 뒤→앞으로 돌아서고, `WitchStrike`가 기록되면 `SlamArm` 하나를 0.5초 돌려 내리친다(카메라 흔들림·충격음). 남은 쿠키는 기록 순간 바로 죽는다(`EscapeCharacterState.OnWitchStrike`).
- **Blender 작업**(Claude 작업 환경의 Blender 4.5, 결과 .blend도 `마녀FBX/Witch_Rigged.blend`로 드림):
  1. 메시 정리: 정점을 약 4만 개로 줄임(멀리 90m로 보이지만 카메라 클로즈업(§18.4)이 있어 얼굴은 남김), 텍스처 2048로 줄여 연결(색·노멀·거칠기).
  2. 뼈대: 엉덩이·척추 3·목·머리·모자 끝 2·팔(어깨·위팔·아래팔·손)·**손가락**(주먹을 쥘 수 있게 손가락마다 2마디)·다리·발 + 치마·머리카락 흔들림용 몇 개. 자동 가중치 후 어깨·손가락·치마를 손으로 다듬음.
  3. 동작 3개: **Idle**(숨쉬기·몸 흔들림·머리카락·치마 펄럭임, 반복), **Rise**(나타날 때 고개를 들고 팔을 내림), **Strike**(두 팔을 머리 위로 들며 **주먹을 꽉 쥐고**(0.6초) → 두 주먹으로 맵을 내리침(0.35초, 충격 순간) → 땅을 짚은 채 잠시 → 천천히 일어섬).
  4. FBX로 내보내기 → `Assets/09. Environment/Escape/Models/WITCH_Rigged.fbx`(+ 텍스처 폴더). 원본은 그대로.
- **Unity**:
  - 가져오기 설정(Generic 리그, 동작 3개 분리), 애니메이터 `WitchAnimator.controller`(Idle → Strike 트리거).
  - `WitchPresenter`: `SlamArm` 돌리기 대신 애니메이터 `Strike`. **충격 순간(동작 안의 시각)에 카메라 흔들림·충격음**, 앞뒤 돌기·투명→불투명은 그대로. 예전 임시 마녀(도형)·`WITCH.fbx`는 남겨 두되 새 모델이 기본.
  - 맵 5개의 `WITCH_Anchor`에 새 모델을 높이 90m로 넣는다(에디터 도구로 한 번에).
- **검증**: Blender 렌더(서기·주먹 쥐기·내리침 장면 사진), Unity Play Mode에서 타임어택 끝 → 주먹 내리침 사진·충격 순간 기록, 콘솔 0.

## 18.3 스파이가 재료를 끼우면 열려 있던 상자에 다시 생김 (요청 3)
- **지금 코드**: 이미 비슷하게 되어 있다 — `RocketInsert`(`Escape/EscapeAuthority.cs:237`) → `RespawnInEmptyChest`(`:469`)가 **재료가 없는 일반 상자** 중 하나에 넣고 닫는다(`Opened = false`). 문제: 처음부터 비어 있던(**한 번도 안 열린**) 상자도 후보라, "열려 있던 상자"가 아닐 수 있다(상자 수 > 재료 수인 맵).
- **바꿀 것**: 후보를 **열려 있고 빈 일반 상자**로 먼저 고른다 → 없으면 빈 일반 상자 아무거나 → 그것도 없으면 지금처럼 장치 옆 바닥. 고른 상자는 닫힌 모습으로(이미 그렇게 됨). 순수 계산 `PickRespawnChest`로 빼서 시험.
- **검증**: EditMode 시험(열린 빈 상자 우선·없을 때 차례), Play Mode — 상자 열기 → 장치에 넣기 → 스파이로 빼서 로켓에 끼우기 → 열려 있던 상자가 닫히며 재료가 들어감.

## 18.4 마녀 등장 카메라 연출 (요청 4)
- **지금**: 스파이가 로켓을 타면(`SpyEscapedAt` + `TimeAttackEndTime`) 마녀가 5초 동안 서서히 나타나고 알림 글자가 뜬다. 카메라는 그대로.
- **설계**: 새 `Camera/WitchRevealCamera`(Main Camera에 붙음, 모든 카메라 스크립트 뒤에 실행 `DefaultExecutionOrder(1000)`).
  - 0~3초: 지금 내 시점 → 마녀 **얼굴 정면 클로즈업**(머리 뼈 위치 + 얼굴 방향 앞, 얼굴이 화면을 채우는 거리)으로 부드럽게 이동.
  - 3~4초: 마녀 얼굴 정면을 본 채 멈춤.
  - 4~7초: 원래 시점으로 부드럽게 돌아옴. 내 시점(3인칭·괴물 1인칭·관전)은 그 아래에서 계속 계산되므로 돌아오는 곳이 정확하다.
  - 마녀가 처음엔 뒤돌아 있다 → 카메라는 **얼굴이 향한 쪽 앞**으로 간다(맵 밖 쪽일 수 있음).
  - 대상: 괴물·남은 쿠키(관전자 포함 여부 Q4). 공통 시계 기준이라 늦게 들어온 사람은 지난 부분은 건너뛴다.
- **검증**: Play Mode(오프라인, 스파이 로켓 발사 흉내) — 시간별 카메라 위치·마녀 얼굴까지 거리 기록, 0·3·3.5·7초 사진.

## 18.5 베이커리 배경음 — 벨 소리 (요청 5)
- **지금**: `BakeryPaint`/`BakeryHunt`는 "차가운 유령 자장가" — 셀레스타·오르골(벨 같은 소리)·온음 음계 반짝임·합창·하프시코드(`twisted_final.py bgm_bakery`). 말씀하신 "고요한 도시의 크리스마스 느낌"은 셀레스타·오르골·반짝임 때문으로 보인다.
- **결정 Q5 (a)**: 벨 같은 소리(셀레스타·오르골·반짝임)를 빼고 더 어두운 유령 베이커리로 바꾼다. 실제로 재생되는 곡은 `BakeryPaint`뿐이다(`BakeryHunt`는 MusicRules에서 쓰지 않는 예전 임시 파일).

## 18.6 로비(LobbyScene) 배경음 — 조금 밝게, 후보 4개 (요청 6)
- **지금**: R2에서 넣은 D단조 왈츠(낮게 친 피아노 + 첼로, 76bpm, 약 95초, `request1009_sound.py bgm_lobby`).
- **후보 4개**(같은 길이·반복 가능, "망가진 동화" 느낌은 남기되 더 밝게):
  - **A 장조 왈츠**: 같은 왈츠를 D장조로, 피아노 + 현 + 멀리 오르골, 템포 84.
  - **B 모험의 시작**: F장조 6/8, 피치카토 현 + 클라리넷 선율 + 가벼운 북, 살짝 장난스러움.
  - **C 따뜻한 밤 마을**: G장조 느린 4/4, 어쿠스틱 기타·첼레스타 대신 마림바·부드러운 패드, 아늑함.
  - **D 신비로운 축제 전야**: 리디안(밝지만 묘한) 3/4, 하프 아르페지오 + 플루트 + 합창 패드.
- 청취 묶음(지금 곡 → A·B·C·D 각 앞 30초)과 전곡 파일을 `Source~/r1011/review/`에 두고, **고르신 뒤에만** 교체한다.

## 18.7 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| W0 | §18.8 결정 — ✅ Q1~Q4·Q6 제안대로, Q5 (a) 벨 같은 소리 빼고 더 어둡게 | ✅ 2026-10-11 |
| W1 | 18.1 포탈 인형 삭제 | ✅ 2026-10-11 |
| W2 | 18.3 열린 상자 우선 | ✅ 2026-10-11 |
| W3 | 18.2 Blender 리깅·동작 3개·내보내기 | ✅ 2026-10-11 |
| W4 | 18.2 Unity 마녀 교체·주먹 내리침 | ✅ 2026-10-11 |
| W5 | 18.4 마녀 등장 카메라 연출 | ✅ 2026-10-11 |
| W6 | 18.6 로비 곡 후보 4개 → 승인 → 교체 / 18.5 베이커리 곡(Q5에 따라) | ✅ 베이커리 교체 · 로비 곡 `Lobby_Long1_25_Bass2`로 교체(한 번 재생) |
| W7 | 시험·Play Mode·빌드 | ✅ 2026-10-11 |
| W8 | 문서 | ✅ 2026-10-11 |

## 18.8 결정 질문
| # | 질문 | 제안 |
|---|---|---|
| Q1 | 쿠키가 죽는 시점: 주먹이 맵에 닿는 순간 vs 지금처럼 신호 즉시 | **닿는 순간**(신호 뒤 약 1초) — 보이는 것과 죽음이 맞음 |
| Q2 | 주먹: 두 주먹으로 함께 내리침 vs 한 주먹 | **두 주먹** — 90m 크기에서 가장 잘 보임 |
| Q3 | 카메라 연출 7초 동안 움직임 막기 + 그만큼 타임어택 7초 늘리기 | **둘 다 예** — 못 보는 동안 잡히거나 시간을 잃지 않게 |
| Q4 | 연출을 관전자(탈출·부서진 사람)에게도 보여 주나 | **예**(모두) |
| Q5 | 베이커리 곡: (a) 벨 같은 소리(셀레스타·오르골·반짝임)를 빼고 더 어두운 유령 베이커리로 / (b) 지금 그대로 둠 / (c) 반대로 그 크리스마스 느낌을 더 살림 | 말씀만으로는 확실하지 않아 골라 주세요. 제안은 **(a)** |
| Q6 | 마녀 나타나기 5초 투명→불투명이 카메라가 도착하는 3초보다 길어 클로즈업 때 반투명 | **나타나기를 3초로** 줄인다 |

## 18.9 결과 기록 ✅ 2026-10-11
- **W1 포탈 인형**: `RuneAltarSequence`에서 떠 있는 탑승객 인형(`UpdateFloating`·`CreateFloater`·관련 필드)을 지웠다. 탑승 순간 빨려 드는 연출(`BoardingFx.Suck`)은 그대로. Play Mode(진저브레드): 포탈 열림·2명 탑승 → `Float_` 자리 7개, 인형 0개. 사진 `images/w_portal_after.jpg`.
- **W2 열린 상자 우선**: `EscapeAuthority.PickRespawnChest` — 후보는 **열려 있고 빈 일반 상자** → 없으면 빈 일반 상자 → 없으면 장치 옆 바닥. 고른 상자는 닫는다. Play Mode: 상자 c0(안 열림·빈)·c1(열림·빈) 중 스파이가 로켓에 끼운 재료가 c1에 들어가고 c1이 닫힘.
- **W3 Blender 리깅**(Blender 4.5, `마녀FBX/Witch_Rigged.blend`): 정점 15.7만 → 3.98만, 뼈 52개(척추·목·머리·모자 3·팔·**손가락 3개×3마디 + 엄지 2마디**·다리·치마 4·머리카락 3). 자동 가중치 + 모자/얼굴은 규칙으로 다시 칠함(팔을 들 때 모자 챙이 휘던 문제). 동작 3개 — **Idle**(4초 반복), **Rise**(3초, 숙였다 일어섬), **Strike**(3.4초: 두 팔을 머리 위로 들며 주먹을 꽉 쥠 → 0.95초에 **두 주먹으로 맵을 내리침** → 짚은 채 잠시 → 일어섬).
- **W4 Unity 교체**: `Assets/09. Environment/Witch/`(FBX·텍스처·재질 `ME_WitchScarecrow`·`WitchAnimator`), 프리팹 `04. Prefabs/Escape/WITCH_Scarecrow`(키 90m, 발이 기준점에). 도구 `Tools/Escape/Setup Witch Model (Scarecrow)`로 맵 5개 `WITCH_Anchor`의 Model을 교체(5/5). 주의: `Escape/Models` 폴더는 가져오기 규칙이 애니메이션을 끄기 때문에 그 밖에 둔다.
  - `WitchPresenter`: 나타날 때 Rise, `WitchStrike` 때 Strike. 주먹이 닿는 순간 카메라 흔들림·충격음과 함께 **`WitchPresenter.Impacted`** 신호 → 쿠키·괴물이 그 순간 죽는다(Q1). 처음엔 1초 타이머로 죽였는데 Play Mode에서 주먹보다 약 0.3초 먼저 죽어서, 화면의 충격과 같은 프레임에 죽도록 신호로 바꿨다(마녀가 없거나 멈춘 화면 대비 1.95초 뒤 안전 처리).
  - Play Mode(베이커리) 기록: 신호 0초 → 주먹이 머리 위 80m(0.5초) → 0.93~1.0초 땅(2~4m)에 닿음 → **같은 프레임에 흔들림 시작·쿠키 파괴** → 3.5초 Idle. 사진 `images/w_witch_strike.jpg`(팔 듦·주먹 쥠·내리침·일어섬), `images/w_witch_unity.jpg`.
- **W5 마녀 등장 카메라**: 새 `Camera/WitchRevealCamera`(Main Camera, 모든 카메라 뒤에 실행). 0~3초 얼굴 정면 클로즈업으로 이동 → 3~4초 멈춤 → 4~7초 내 시점으로 복귀. 그동안 조작 잠금(`PlayerInput.CutsceneActive`), 타임어택은 7초 더 김(Q3), 관전자도 봄(Q4), 마녀 나타나기 3초(Q6).
  - 첫 Play Mode에서 이동 중 카메라가 마녀 몸 가까이(7m) 지나가고 화면이 엉뚱한 곳을 보는 구간이 있어 `BlendPose`로 고쳤다: 얼굴까지 거리는 클로즈업 거리(18m) 아래로 내려가지 않고, 시선은 위치보다 먼저 얼굴로 돈다. 다시 잰 값 — 거리 145m → 18m(2.3초) → 18m 유지 → 205m, 시선과 얼굴 각도 1.5~5.5초 0°, 7초에 잠금 해제. 사진 `images/w_reveal_camera.jpg`(0.3·1.5·3.3·3.8·5.5·7.6초).
- **W6 소리**:
  - 베이커리(Q5 a): `BakeryPaint`를 새로 만듦 — E단조 60bpm 24마디(96초 반복), 같은 주제를 **낮은 첼로**로, 떨리는 현·낮은 합창·드문 피치카토·콘트라베이스·오르간 저음. 셀레스타·오르골·반짝임 없음. 에너지 중심 316 → 173Hz, 셀레스타가 있던 1~2kHz 비율 13.6% → 0.5%. 예전 곡은 `Source~/r1011_backup/BGM/BakeryPaint.ogg`, 비교 `Source~/r1011/review/reel_bakery_before_after.ogg`. Play Mode(베이커리): 변장 시간에 `BakeryPaint`(96초) 재생 확인.
  - 로비 1차 후보 A~D(밝은 곡 4개)는 요청으로 **삭제**(2026-10-11).
  - 로비 2차 후보(96초 반복판)는 "너무 길다"는 요청으로 3차로 고쳤다(2026-10-11). 요청으로 2차 판도 같은 시드로 다시 만들어 **`BGM/Lobby_Long1~4.ogg`**로 함께 둔다(0~38초 밝게 → 38~70초 지지직·음 처짐 → 70~92초 공포 → 92~96초 되감기로 처음에 이어지는 반복판, 원본과 피크·크기 같음 확인).
  - **로비 3차 후보 4개** — `Source~/r1011/review/BGM/Lobby_Crash1~4.ogg`(각 30초, **한 번만 재생, 반복 없음**), 묶음 `reel_lobby_crash.ogg`(4곡 이어 붙임):
    - 흐름(5차, 2026-10-11 — 4차의 끝 나팔은 부자연스럽다는 의견으로 삭제): 0~10초 신나는 곡 → **10초부터 끝까지 점점** 지지직(레코드 먼지·라디오 잡음·전기 끊김·판 튐)이 커지고, 테이프가 늘어지듯 속도와 음이 함께 내려가며(끝쪽 약 −5~−7반음) 소리가 먹먹해지고, 공포(낮은 울림·불협 현·거꾸로 흐르는 합창 등)가 섞여 올라옴 → 27~30초 사라지며 **30초에 끝**(한 번 재생, 반복 없음). 측정: 5kHz 위 잡음 비율이 10~12초부터 오르기 시작해 24~26초에 가장 큼, 크기는 처음부터 끝까지 −20~−25dB로 고름.
    - 1 장난감 병정 행진곡 → 심장 박동, 2 사탕 가게 폴카 → 라디오 잡음·삐걱임, 3 생일 파티 오르골 왈츠 → 가장 깊게 처짐·속삭임, 4 오락실 칩튠 → 화면이 깨지듯 지직·찌그러진 저음.
    - 크기: 밝은 부분과 공포 부분 같은 크기(2초 평균 −20~−25dB), 끝은 0으로 닫힘. 스펙트로그램에서 10~13초에 음이 아래로 미끄러지는 것 확인.
  - **로비 6차 후보 `BGM/Lobby_Short_A~D.ogg`(각 25초, 한 번 재생)** — 요청: Lobby_Long1의 1:09~1:11처럼 끊어지되, 음이 오르내리지 않고 **점점 낮아지며 끊어지게**, 25초로 짧게, 기존 파일은 그대로. 묶음 `reel_lobby_short.ogg`.
    - 흐름: 0~9초 신나는 곡 → 9~20.5초 지지직이 커지며 **음이 한 방향으로만** 내려가고(떨림 없음) 공포가 섞임 → 20.5~23초 곡·공포·잡음이 **전축 전원이 꺼지듯 함께 쭉 내려가며 멈춤** → 23~25초 옅은 바늘 잡음이 사라지며 끝.
    - 오르내림 원인을 뺐다: 속도 떨림(wow)·끝 바닥에서 비틀거림 없음, 판 튐은 앞부분(10.5~15.5초)에만, 멈추기 직전 2.5초는 끊김 버스트 없음, 공포 바닥도 같은 속도로 함께 내려감.
    - A 장난감 병정 행진곡(Long1과 같은 곡), B 사탕 가게 폴카, C 생일 오르골 왈츠, D 오락실 칩튠. 측정: 20.5초부터 −21 → −25 → −30 → −38 → −50dB로 내려가 23초에 멈춤, 스펙트로그램에서 모든 음이 아래로 휘며 0으로.
  - **`BGM/Lobby_Short_A_Cut.ogg`(20.5초)** — 요청: Short_A가 낫지만 끝의 "띠요옹" 하며 꺼지는 부분이 애매하니 완벽하게 끊기게. Short_A와 같은 곡(20.4초까지 차이 −28dB, 크기 0.8% 차이)이고, "띠요옹"이 시작되던 **20.5초에 곡·공포·잡음·잔향이 한꺼번에 뚝 끊김**(15ms만 줄여 딸깍 소리 방지), 그 뒤 소리 없음·파일 끝. Short_A는 그대로 둠.
  - **`BGM/Lobby_A_Slow.ogg`(27.6초, 한 번 재생)** — 요청: 밝은 Lobby_A로 가다가 10~13초부터 두껍고 낮은 음으로 템포가 점점 느려지며 25~30초에 자연스럽게 끝나게.
    - 0~10.7초: 1차 후보 A(D장조 왈츠, 피아노·현·콘트라베이스, 84bpm) 그대로의 선율(같은 화음·시드).
    - 10.7~13초: 밝은 피아노 편성이 빠지고 낮은 편성이 들어옴 → 13초부터 선율을 첼로(한 옥타브 아래)·바순(두 옥타브 아래)이 받고 낮은 현·오르간·튜바·콘트라베이스·팀파니가 두껍게 받침. 화음 F#m → G → Bm → A → D.
    - 템포: 10.7초부터 MIDI 템포가 박마다 84 → 약 44bpm으로 점점 느려짐(음 높이는 그대로, 연주만 느려짐 — 테이프처럼 음이 처지지 않음).
    - 끝: 낮은 D 화음(팀파니 한 번)에 내려앉아 울리다 사라짐 → 27.6초 파일 끝.
    - 측정: 크기 밝은 부분 −20~−31dB(곡의 강약), 낮은 부분 −23~−24dB로 고름(넘어가는 곳에서 잔향이 겹쳐 커지던 것을 눌러 맞춤), 1kHz 위 비율 31% → 15%.
  - **`BGM/Lobby_Short_A_Slow.ogg`(27.7초, 한 번 재생)** — 요청: Lobby_A_Slow는 "아름다운 영화가 감동으로 끝나는 느낌"이라 아님, **Lobby_Short_A를 토대로** 10~13초부터 두껍고 낮은 음으로 템포가 점점 느려지며 25~30초에 자연스럽게 끝나게.
    - 0~9.5초: Short_A와 같은 장난감 병정 행진곡(실로폰 선율·튜바 쿵짝·피치카토·작은북, 같은 선율 시드).
    - 9.5~13초: 밝은 편성이 빠지고, 같은 행진곡을 바순·첼로(두 옥타브 아래)·트롬본 화음·튜바·콘트라베이스·팀파니·큰북·떨리는 낮은 현이 무겁게 이어받음. 화음은 단조로 일그러짐(Ab → Fm → G → Cm → G).
    - 템포: 9.5초부터 박마다 126 → 약 55bpm으로 점점 느려짐. Short_A처럼 음은 아래로만 살짝 처짐(약 −1.8반음, 떨림 없음), 넘어가고 5초 안에 먹먹하고 어두워짐. Short_A의 지지직(같은 종류)·공포 바닥(낮은 울림·불협 현·거꾸로 합창·심장 박동)이 함께 커짐.
    - 끝(22.5초): 낮고 불협한 C단조 화음(C2·G2·C3·E♭3·F♯3, 팀파니·큰북 "둥")이 울리며 공포·잡음과 함께 2.5초에 걸쳐 사그라짐 → 27.7초 끝. "띠요옹"·감동적인 마무리 없음.
    - 측정: 크기 1초 평균 −19~−26dB로 고름(넘어가는 곳 0.5초만 −27dB), 선율 음역 실로폰(약 520~1300Hz) → 바순·첼로(약 130~330Hz).
  - **`BGM/Lobby_Long1_Slow.ogg`(29.9초, 한 번 재생)** — 요청: Lobby_Long1을 끝까지 밝게 가져가 마지막까지 완벽하게 끝난 곡을 기준으로 25초로 줄이고, 10~13초부터 두껍고 낮은 음으로 템포가 점점 느려지며 30초쯤 자연스럽게 끝나게.
    - 기준 곡(밝은 완결판): Long1과 같은 장난감 병정 행진곡(C장조 126bpm, 같은 선율 시드) 13마디 = 약 24초 — C G C F | C G C C | F C G G | C "짠!".
    - 0~9.5초: 밝은 편성 그대로(실로폰·트럼펫·튜바 쿵짝·피치카토·작은북).
    - 9.5~13초: 밝은 편성이 빠지고 같은 행진곡을 튜바·바순(선율, 두 옥타브 아래)·낮은 트롬본 화음(작게)·튜바·콘트라베이스 쿵짝·팀파니·큰북이 이어받음. 화음은 장조 그대로, 지지직·공포는 섞지 않음(Long1 처음의 아주 옅은 레코드 먼지만). 낮은 편성은 1.2kHz 위를 덜어 내 먹먹하고 묵직하게.
    - 템포: 9.5초부터 126 → 59bpm으로 점점 느려짐(음 높이는 그대로).
    - 끝: 행진곡의 마지막 "짠!"(튜바·팀파니·큰북 한 번)이 28.0초 → 울림이 사라지며 29.9초 끝. 현·오르간 같은 영화 같은 긴 화음 없음.
    - 측정: 크기 1초 평균 −19~−25dB(넘어가는 10초쯤 −27dB), 뒷부분 1kHz 위 0.1%·150~400Hz 68%(앞부분은 1kHz 위 4%).
  - **`BGM/Lobby_Long1_25.ogg`(25초)** — 요청: Lobby_Long1이 딱 괜찮으니 그 곡을 25초쯤으로 줄이고, 마지막에 너무 시끄러운 "치이이익~"을 줄여 달라.
    - Long1과 같은 곡·같은 시드·같은 곡선을 시간 비율(25/96)대로 줄임: 0~9.9초 밝은 행진곡 → 9.9~18.2초 지지직·음 처짐 → 18.2~23.8초 공포 → 23.8~25초 되감기로 처음에 이어짐(반복 이음매 0.0005).
    - 끝 되감기("치이익"): 원본은 공포 부분보다 5dB 크고 69%가 3kHz 위 → 이번 판은 공포 부분보다 13dB 작고 3kHz 위 7%(크기 0.35배·높은 잡음 0.25 → 0.06·3.5kHz 위 깎음).
  - **`BGM/Lobby_Long1_25_End.ogg`(28.0초, 한 번 재생)** — 요청: Long1_25 그대로 두고, 마지막에 음이 올라가며 끊기는 부분(되감기)을 없애고 음을 더 길게 해도 되니 완벽하게 끝나게.
    - 0~23.8초: Long1_25와 같음(같은 곡선·잡음·공포 바닥, 차이 −21~−28dB).
    - 23.8초부터: 되감기 없음. 낮게 처진 곡·공포가 4.2초 더 이어지며 음은 아래로만 아주 조금 내려감(떨림 없음), 공포 바닥은 천천히 사라짐 → 마지막 2초에 잔향까지 모두 조용해져 28.0초에 완전히 끝(마지막 표본 0).
    - 측정: 22~28초 크기 −20 → −25 → −30 → −36 → −53 → −70dB.
  - **`BGM/Lobby_Long1_25_Bass.ogg`(28.0초, 한 번 재생)** — 요청: Long1_25_End에서 마지막 7초는 베이스음만 남기고 템포를 느리게 해 자연스럽게 끝내기.
    - 0~21초: Long1_25_End와 같음(차이 −33dB).
    - 21초부터: 선율·반주·북·공포·지지직이 1초 안에 빠지고 **튜바 베이스만** 남음(22.5초 뒤 300Hz 아래 99%). 베이스는 그 순간 처진 음 높이에 맞춰 일정하게(미끄러짐 없음) **E2 → D2 → C2로 내려가기만** 하고, 템포는 처음의 절반까지 느려짐(음 간격 1.8초 → 2.1초).
    - 끝: 낮은 C2가 길게 울리다 28.0초에 완전히 조용해짐(마지막 표본 0).
  - **`BGM/Lobby_Long1_25_Bass2.ogg`(28.0초)** — 요청: 16초에 나오는 "치이이익"이 13초쯤부터 나오게. 원인은 16.14초의 전기 끊김 버스트(0.46초, 60Hz 지직 + 곡이 잠깐 끊김) → 그 버스트만 13.0초로 옮기고 16초에서 나던 크기 그대로 맞춤. 나머지(판 튐·잡음 흐름·마지막 7초 베이스)는 Lobby_Long1_25_Bass와 같음.
  - **✅ 로비 곡 교체 완료(2026-10-11)** — 사용자 선택: `Lobby_Long1_25_Bass2`.
    - `BGM/Lobby.ogg` 내용을 교체(같은 .meta·GUID — 카탈로그 연결 그대로), 예전 곡(D단조 왈츠 94.7초)은 `Source~/r1011_backup/BGM/Lobby.ogg`, 새 곡 원본 사본은 `Source~/r1011/final/BGM/Lobby.ogg`.
    - **한 번만 재생**: `MusicCatalogSO.IsLoopById`에서 `MusicId.Lobby`만 반복 끔(다른 반복 곡·스팅어·징글 규칙은 그대로), 카탈로그 Lobby 항목 `loop = false`. 끝나면 `MusicPlayer`가 같은 곡을 다시 틀지 않아 조용해진다(로비 씬에 다시 들어오거나 결과 화면 뒤 로비 곡이 다시 고를 때만 처음부터).
    - 나머지 로비 후보(Crash1~4·Long1~4·Short_A~D·Short_A_Cut·A_Slow·Short_A_Slow·Long1_Slow·Long1_25·Long1_25_End·Long1_25_Bass·Long1_25_Bass2와 묶음 reel 2개, 총 24개)는 요청으로 삭제. 베이커리 비교 파일은 남김.
    - 작업 중 `Camera/WitchRevealCamera.cs` 38줄에 실수로 입력된 한글 자모("Proㅈㅇㅇㅇㅇㅁㅁ…jectOnPlane")로 컴파일 오류가 나 있어, 그 글자만 지워 `ProjectOnPlane`으로 되돌림(다른 줄 변경 없음 확인).
    - 시험: `Request1011Tests` 31개(새 `LobbyMusic_IsNewOneShotSong`), `AudioTests` 58개 통과. Play Mode(LobbyScene): `Lobby` 28.0초·loop 꺼짐으로 재생 → 26.5초로 건너뛰어 끝까지 → 재생 멈춘 뒤 다시 시작하지 않음, 콘솔 오류·경고 0.
- **W7 시험**: `Request1011Tests` 30개 통과(새로: 포탈 인형 없음, 열린 빈 상자 우선·차례, 마녀 FBX 동작 3개·애니메이터·프리팹·손가락 뼈, 카메라 가중치·클로즈업 자세·**이동 중 마녀를 뚫지 않음**, 연출 7초·나타나기 3초, 연출 중 조작 막힘, 새 베이커리 곡). 전체 EditMode 245개: 통과 238, 실패 6(맵 씬의 옛 OfflineModeBootstrap — 기존 항목), 판정 보류 1. 빌드 `Builds/R1011Check/`(새로 빌드) 성공 — 오류 0, 경고 1(TMP 동적 한글 글꼴 가져오기 경고, 기존). Play Mode 콘솔 오류·경고 0.

---

# 19. 2026-10-11 요청 4건 — 로켓 뒤 마녀 클로즈업·쿠키가 모두 탈출하면 마녀가 괴물·스파이를 없앰·훔치기 10초·대기실 강퇴 (단계 K0~K8)

- 작성: 2026-10-11 · 상태: **✅ 완료(2026-10-11) — 결과 §19.10**
- 요청
  1. 스파이가 로켓을 타고 날아가는 것을 보여 준 **다음에** 마녀 클로즈업 — **모두**(괴물·쿠키·관전자, Q1).
  2. 쿠키가 탈출구를 열고 **쿠키가 모두 탈출했을 때**, 스파이가 남아 있으면 **스파이·괴물 화면에서 탈출구(떠나는 탈것) 클로즈업 → 마녀 클로즈업**, 그 뒤 **마녀가 괴물과 스파이를 모두 없앤다**. 스파이가 없거나 이미 모두 잡혔으면 **지금처럼 바로 게임 끝**(Q2~Q4).
  3. 스파이가 장치에서 재료를 뺄 때 **E를 10초** 누르고 있어야 훔칠 수 있게.
  4. **GameLobbyScene에서 방장(호스트)이 플레이어를 강퇴** — 다시 들어오는 것은 막지 않음(Q6).

## 19.1 지금 코드(읽은 결과)
- **로켓 발사와 마녀**: `EscapeAuthority.TryLaunchRocket`(`Escape/EscapeAuthority.cs:373~391`)가 남은 스파이가 모두 타면 `SpyEscapedAt = 지금`, 남은 쿠키가 있으면 `TimeAttackEndTime = 지금 + 타임어택 + 7초`를 쓴다.
  - 마녀(`WitchPresenter.Update`, `:81`), 마녀 클로즈업(`WitchRevealCamera.TryElapsed`, `:62`), 멈춘 방 시간 표시(`PhaseCountdownDisplay`, `:39`)가 **모두 `SpyEscapedAt`을 시작 시각으로 쓴다** → 로켓이 막 점화될 때(0~2초) 이미 마녀가 나타나고 카메라가 마녀 얼굴로 간다. 로켓은 점화 2초 + 가속, 7초 뒤 사라진다(`SpyRocket`, `HideAfterSeconds = 7`).
  - 로켓을 따라 보는 카메라는 로켓에 탄 스파이 본인만(`SpectatorController.VehicleFocus`, `:121~129`).
- **쿠키 탈출**: 탈출구가 열리면(`Install` → `CompletedAt`) 쿠키가 타서 기다리고, 밖에 남은 쿠키(스파이 제외)가 없으면 한꺼번에 출발한다(`TryDepart`, `:282~291` → `DepartedAt`). 맵마다 출발 연출 `DepartureSeconds`(케이크 로켓·롤러코스터 7초, 오븐·포탈은 그보다 짧음)와 카메라가 따라 볼 곳 `DepartureFocus`(케이크 로켓·첫 차량·오븐 입구·포탈)가 이미 있다(`Escape/EscapeSequence.cs`, `Sequences/*.cs`).
- **출발 뒤 끝 판정**(`EscapeRules.Evaluate`, `Escape/EscapeRules.cs:28~53`): 출발 연출 중에는 미루고, 끝나면 "남은 쿠키·스파이가 모두 0"일 때만 끝(`EndAllResolved`). **스파이가 남아 있으면 방 제한시간까지 계속**된다(지금은 이때 마녀가 오지 않는다).
- **마녀가 내리칠 때 누가 죽나**: Room Prop `WitchStrike`(int 1) → 주먹이 닿는 순간(`WitchPresenter.Impacted`) 각 화면이 자기 캐릭터를 처리 — 탈출 안 한 쿠키(스파이 포함)는 죽음(`EscapeCharacterState.DieByWitch`), 괴물도 죽음(`MonsterEscapeState`). 지금은 **타임어택이 끝났을 때만** 방장(`GameRuleController`)이 쓴다.
- **훔치기**: `EscapeDevice.HoldSecondsFor`(`:238`)가 끼우기·빼기 모두 2초(`:8` "둘이 같은 시간이라 스파이가 드러나지 않게"). 방장(`EscapeAuthority.Steal`, `:220~235`)은 누른 시간을 검사하지 않는다. 길게 누르기는 `CharacterInteractor`가 진행 링을 그리고, 떼거나·다른 곳을 보거나·쓸 수 없게 되면 취소한다(`Interaction/CharacterInteractor.cs:50~81`).
- **대기실**: `GameLobbyController.RefreshPlayerList`가 `PlayerListItem`(이름만)을 입장 순서로 만든다. 시작 버튼 주인 = 호스트(가장 먼저 들어온 사람, `RoomState.HostActor`), 진행 권한 = Photon 방장(괴물이 아닌 사람) — 둘이 다를 수 있어 시작·방 설정은 "호스트 요청 → 방장 실행"(`NetEventCodes` 5·10). 강퇴 기능 없음. 확인 창 `GameManager/ConfirmDialog.cs`, 방 나가기 `GameManager/RoomExitController.cs`(나가면 LobbyScene, 로비 문구 `LobbyController.ShowError`)가 있다. PUN 2.55의 `CloseConnection`은 받는 쪽이 `EnableCloseConnection`을 켜야만 끊기는(본인 협조) 방식이다.

## 19.2 공통 — 마녀 등장 시각·연출 샷
- **새 Room Prop**(판마다 지움, `NetKeys` Round): `WitchAppearAt`(double) = 마녀가 나타나기 시작하는 시각, `WitchMode`(int) = 1 로켓 타임어택 / 2 탈출 뒤 스파이 처단.
- 마녀(`WitchPresenter`)·클로즈업 카메라·멈춘 시간 표시·마녀 등장 소리는 `SpyEscapedAt` 대신 `WitchAppearAt`을 기준으로 한다(로켓 발사 시각은 로켓 연출·관전 카메라에만).
- **카메라**: `WitchRevealCamera`를 "샷 목록 + 보는 사람" 방식으로 넓힌다(지금 섞기·얼굴까지 최소 거리·조작 잠금 그대로).
  - 샷 R(로켓): 로켓 발사부터 7초 — 로켓을 옆·아래에서 올려다보며 떠오르는 로켓을 따라감.
  - 샷 E(탈출구): 쿠키 출발부터 출발 연출 끝까지 — 그 맵의 `DepartureFocus`(떠나는 탈것)를 바라봄.
  - 샷 W(마녀): `WitchAppearAt`부터 3초 이동 → 1초 정면 → 3초 복귀(지금과 같음).
  - 앞 샷에서 다음 샷으로는 내 시점으로 돌아가지 않고 바로 이어서 옮겨 간다.

## 19.3 요청 1 — 로켓이 날아가는 것을 보여 준 뒤 마녀 클로즈업(모두)
- `TryLaunchRocket`: 남은 쿠키가 있으면(지금과 같은 조건) `WitchMode = 1`, `WitchAppearAt = 발사 + 7초`, `TimeAttackEndTime = WitchAppearAt + 7초 + 타임어택`(연출 14초 동안 잃는 시간 없음).
- 보는 사람: **모두**(괴물·남은 쿠키·관전자·탄 스파이). 샷 R 7초 → 샷 W 7초, 그동안 조작 잠금.
- 남은 쿠키가 없어 타임어택이 없으면(D10) 지금처럼 로켓만 떠나고 마녀는 없다.

## 19.4 요청 2 — 쿠키가 모두 탈출하면: 스파이·괴물 화면 탈출구 → 마녀 클로즈업, 마녀가 괴물·스파이를 없앰
- **방장 판정**(`EscapeAuthority`): 쿠키 탈것이 출발한 순간(`TryDepart`가 `DepartedAt`을 쓸 때, 방장 교체 뒤 `Reevaluate`에서도 한 번):
  - 살아 있고 로켓에 타지 않은 **스파이가 1명 이상**이고 로켓 타임어택 중이 아니면 → `WitchMode = 2`, `WitchAppearAt = DepartedAt + 출발 연출 길이`(샷 E가 끝나는 순간).
  - 스파이가 없거나 모두 잡혔으면 → 아무것도 쓰지 않는다 → 출발 연출 뒤 지금처럼 바로 끝(`EndAllResolved`).
- **보는 사람**: 남은 스파이와 괴물(Q4 — 쿠키는 다 탈출해 필요 없음). 샷 E → 샷 W, 그동안 조작 잠금(괴물이 스파이를 잡지 못하고, 스파이도 달아나지 못함).
- **내리침**: 방장(`GameRuleController`)이 `WitchAppearAt + 7초`(클로즈업이 끝난 순간)에 `WitchStrike = 2`를 한 번 쓴다 → 주먹이 닿는 순간 **괴물(모두)과 남은 스파이**가 죽는다(쿠키는 이미 탈출). 결과 사망 이유 "마녀에 의해 사망".
- **끝 판정**(`EscapeRules`): `WitchMode = 2`인 동안은 방 제한시간이 끝나도 기다리고(연출 도중 끝나지 않게), 내리친 뒤 2.5초에 `EndWitchStrike`로 끝. 쿠키 결과는 탈출 성공 그대로.
- **경계**: 연출 도중 스파이가 나가면 괴물만 처단하고 끝, 괴물이 모두 나가면 스파이만 처단하고 끝(괴물 이탈 복귀 경고보다 이 연출이 먼저 — `RoomLifecycleWatcher`가 `WitchMode = 2`면 대기실 복귀를 하지 않는다).

## 19.5 요청 3 — 훔치기는 E를 10초
- `EscapeDevice`: `[SerializeField] stealHoldSeconds = 10`, `HoldSecondsFor`가 지금 손댈 칸이 "빼기"면 10초, "끼우기"면 지금처럼 2초. 진행 링·취소 규칙은 `CharacterInteractor` 그대로.
- **Q5 제안 — 방장도 10초를 검사한다**:
  - 이유: 10초는 스파이 쪽 균형을 정하는 핵심 규칙인데, 화면 쪽에서만 세면 조작한 클라이언트가 바로 훔칠 수 있다. 추가 비용은 작다(요청 1개·몇 줄).
  - 방법: 누르기 시작할 때 `StealBegin(칸)` 요청을 하나 더 보내고, 방장은 그 시각·위치를 기억했다가 `Steal`이 왔을 때 **같은 칸·10초 − 0.5초(네트워크 여유) 이상 지남·여전히 장치 가까이**일 때만 허락한다. 중간에 떼면 기억을 버린다(다음 `StealBegin`이 덮어씀).
  - 다른 길: 화면 쪽만 세기(지금 2초와 같은 방식). 일반 플레이에는 차이가 없다.
- 바뀌는 점: 끼우기(2초)와 빼기(10초)의 시간이 달라 오래 서 있는 모습으로 스파이가 들킬 수 있다 — 훔치기를 어렵게 하려는 요청 의도와 맞다.

## 19.6 요청 4 — GameLobbyScene에서 강퇴(다시 들어오기는 막지 않음)
- **누가·언제**: 호스트(시작 버튼 주인, `RoomState.IsLocalHost`)만, 자기 자신 제외, 대기실 단계(`GamePhase.Lobby`)에서만 — 판이 진행 중일 때(괴물이 대기실에서 기다리는 동안 등)는 버튼이 없다.
- **화면**: 참가자 목록 줄(`PlayerListItem`)마다 오른쪽 "강퇴" 버튼(호스트 화면에만) → `ConfirmDialog`로 "○○님을 강퇴할까요?" 확인. 한글 문구는 프리팹·씬에 `\uXXXX`. 프리팹 수정은 에디터 도구로.
- **흐름**(시작 버튼과 같은 구조): 호스트 → 방장에게 `KickRequest`(새 이벤트 11, 대상 액터 번호; 호스트가 방장이면 바로 처리) → 방장 검증(보낸 사람 = 호스트, 대상이 방에 있음·호스트 아님, 대기실 단계) → **대상에게만 `Kicked` 이벤트(12)** → 대상은 방을 나가고(`RoomExitController` 경로) LobbyScene에서 "방장에 의해 강퇴되었습니다"를 본다(로비의 오류 문구 칸).
  - 대상이 응답하지 않는 경우(조작 등)를 위해 모두 `EnableCloseConnection = true`를 켜고 방장이 `CloseConnection`도 함께 보낸다 — PUN 2.55에서는 받는 쪽이 협조해야 하므로 정상 클라이언트는 둘 중 먼저 오는 것으로 나간다.
  - 괴물로 뽑혀 있던 사람을 강퇴하면 기존 "대기실에서 괴물이 나감" 처리(`MonsterAssignmentAuthority.OnPlayerLeftRoom`)가 다시 뽑는다.
- 다시 들어오기는 막지 않는다(Q6).

## 19.7 결정
| # | 질문 | 결정 |
|---|---|---|
| Q1 | 로켓이 날아가는 장면을 누가 보나 | ✅ **모두** |
| Q2 | 쿠키가 모두 탈출했을 때 스파이가 없거나 모두 잡혔으면 | ✅ **그대로 게임 끝** / 스파이가 있으면 마녀가 나와 스파이·괴물을 모두 없앰 |
| Q3 | 언제 시작하나 | ✅ **쿠키가 모두 탈출했을 때**(탈것 출발) — 스파이 화면: 탈출구(떠나는 탈것) 클로즈업 → 마녀 클로즈업 → 처단 |
| Q4 | 괴물·쿠키 화면 | ✅ **괴물은 봄**, 쿠키는 이미 탈출해 필요 없음 |
| Q5 | 10초를 방장도 검사하나 | ✅ **검사함**(`StealBegin` 요청 + 방장이 시간·위치 확인) |
| Q6 | 강퇴된 사람의 재입장 | ✅ **막지 않음** |

## 19.8 영향·위험
- `WitchAppearAt` 도입으로 마녀·카메라·멈춘 시간·마녀 등장 소리의 시작 시각이 바뀐다 — `Request1011Tests`의 카메라·마녀 시험은 새 기준으로 고친다.
- 로켓 경로는 연출이 14초로 늘어 그동안 모두 조작할 수 없다(타임어택은 그만큼 늘림).
- 탈출 뒤 처단 경로: 출발 연출(약 7초) + 마녀 클로즈업(7초) + 주먹(약 1초) + 결과까지 2.5초 — 쿠키가 모두 탈출한 뒤 약 18초 뒤에 결과 화면.
- 강퇴는 대기실 단계에서만이라 진행 중인 판에는 영향 없음.

## 19.9 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| K0 | §19.7 결정(Q5 확인) | ✅ 2026-10-11 |
| K1 | `WitchAppearAt`·`WitchMode` 키, 마녀·카메라·시간 표시·소리 기준 바꾸기, 카메라 샷 목록(R·E·W)과 보는 사람 | ✅ 2026-10-11 |
| K2 | 요청 1: 로켓 발사 → 모두 샷 R 7초 → 샷 W 7초, 타임어택 14초 연장 | ✅ 2026-10-11 |
| K3 | 요청 2: 출발 순간 방장 판정(스파이 있음/없음), 스파이·괴물 샷 E → 샷 W, `WitchStrike = 2` 처단(괴물·스파이만), 끝 판정·괴물 이탈·방장 교체 | ✅ 2026-10-11 |
| K4 | 요청 3: 훔치기 10초(+ Q5에 따라 `StealBegin` 방장 검사) | ✅ 2026-10-11 |
| K5 | 요청 4: 강퇴 요청·검증·퇴장·로비 문구, 목록 버튼·확인 창(에디터 도구로 프리팹) | ✅ 2026-10-11 |
| K6 | EditMode 시험: 샷 시각·보는 사람, 출발 순간 판정(Q2), 처단 대상, 끝 판정(WitchMode 2), 훔치기 시간·방장 검사, 강퇴 검증(호스트·자기 자신·단계) | ✅ 2026-10-11 |
| K7 | Play Mode(오프라인 스파이·괴물 흉내): ① 로켓 발사 → 로켓 7초 → 마녀 클로즈업 ② 쿠키 출발 → 탈출구 → 마녀 → 주먹 → 스파이·괴물 사망 → 결과 ③ 스파이 없음 → 바로 결과 ④ 훔치기 10초 링·조기 요청 거부 ⑤ 대기실 강퇴 버튼·확인 창(실제 강퇴는 빌드 + 에디터 2인) · 전체 시험 · 빌드 | ✅ 2026-10-11 |
| K8 | 문서·README | ✅ 2026-10-11 |

## 19.10 결과 기록 ✅ 2026-10-11
- **공통(K1)**: 새 Room Prop `WitchMode`(1 로켓 타임어택 / 2 쿠키 탈출 뒤 처단)·`WitchAppearAt`(마녀 등장 시각), 판마다 지움(`NetKeys` Round). 새 `Escape/WitchTimeline.cs`(시각 계산·처단 시작 조건·보는 사람·죽는 대상 — 순수 함수). 마녀(`WitchPresenter`)는 `WitchAppearAt`부터 나타나고(처단은 나타나는 3초 동안 맵을 향해 돌아섬), 카메라(`WitchRevealCamera`)는 **앞 샷(로켓 / 떠나는 탈것) → 마녀 클로즈업 → 내 시점**을 이어서 보여 준다(앞 샷 2초 이동, 대상에서 14 m·높이 4 m, 로켓이 떠오르면 35% 따라 오름). 로켓 발사 시각(`SpyEscapedAt`)은 로켓 연출·관전·멈춘 방 시간에만 남겼다.
- **요청 1(K2)**: `TryLaunchRocket`이 `WitchAppearAt = 발사 + 7초`, `TimeAttackEndTime = 등장 + 7초 + 타임어택`(연출 14초 동안 잃는 시간 없음). Play Mode(베이커리): 0~2초 모든 화면이 로켓으로 이동 → 2~7초 떠오르는 로켓(0 → 60 m)을 정면(각도 0°)으로 → 7.1초 마녀 등장 → 8.9~11.7초 얼굴 클로즈업(18 m) → 14.2초 조작 풀림. 사진 `images/k_rocket_witch.jpg`(1·3.5·6.5·9·10.5·13.5·15초).
- **요청 2(K3)**: 쿠키 탈것이 출발한 순간(`TryDepart`, 방장 교체 뒤 `Reevaluate`) 남은 스파이가 있으면 `WitchMode = 2`, `WitchAppearAt = 출발 + 출발 연출 길이`. 보는 사람 = 스파이·괴물. `GameRuleController`가 클로즈업이 끝난 순간 `WitchStrike = 2` → 주먹이 닿는 순간 괴물과 스파이만 죽음(`EscapeCharacterState`가 일반 쿠키는 건너뜀). 처단 중에는 방 제한시간이 끝나도 기다리고(`EscapeRules`), 괴물이 모두 나가도 대기실로 돌아가지 않는다(`RoomLifecycleWatcher`).
  - Play Mode(베이커리, 나 = 스파이, 괴물은 방에 없는 번호): 1.1초 출발 → 1.6~3.1초 카메라가 오븐 입구(탈출구)로 → 4.6초 마녀 등장(오븐 출발 연출 3.4초 뒤) → 7.7~8.7초 클로즈업 → 11.7초 조작 풀림·`WitchStrike = 2` → 12.7초 주먹이 닿으며 스파이 사망 → 14.2초 결과(이유 WitchStrike). 사진 `images/k_purge.jpg`.
  - 스파이 없음(나 = 탈출한 쿠키): 마녀 없음, 출발 연출이 끝난 4.6초에 결과(AllResolved) — 지금처럼 바로 끝.
- **요청 3(K4)**: 빼기만 10초(`EscapeAuthority.StealHoldSeconds`), 끼우기 2초 그대로. 누르기 시작할 때 `StealBegin`(새 요청 11)을 보내고(`IHoldStartListener` — `CharacterInteractor`가 길게 누르기를 시작할 때 부름), 방장은 같은 칸·9.5초 이상·장치 가까이일 때만 `Steal`을 허락한다. Play Mode: 시작 요청 없이 보낸 `Steal`은 거절(재료가 장치에 그대로), E를 누른 지 10초(1.0초 → 10.6~11.1초)에 재료가 스파이 손으로, 진행 링 사진 `images/k_steal_hold.jpg`.
- **요청 4(K5)**: 새 `Lobby/LobbyKick.cs`(검증·메시지), 이벤트 `KickRequest`(11)·`Kicked`(12). 호스트 화면 목록 줄마다 빨간 "강퇴" 버튼(`PlayerListItem.kickButton`, 자기 줄·판 진행 중에는 숨김) → 대기실의 기존 확인 창("○○님을 강퇴할까요?") → 호스트가 방장이면 바로, 아니면 방장에게 요청 → 방장이 검증해 대상에게만 `Kicked` → 대상은 평소 나가기 경로로 LobbyScene, "방장에 의해 강퇴되었습니다." 표시. 3초 뒤에도 남아 있으면 방장이 `CloseConnection`(모두 `EnableCloseConnection = true`). 다시 들어오기는 막지 않음. 프리팹·씬 문구는 에디터 도구 `Tools/Lobby/Setup Kick Button`(`Assets/Editor/Lobby/LobbyKickInstaller.cs`, 한글 `\uXXXX`).
  - Play Mode(대기실, 오프라인 혼자): 내 줄에는 버튼 없음, 다른 참가자 줄 모양·클릭 연결 확인(임시 줄), `Kicked` 이벤트를 받으면 로그 "[LobbyKick] Kicked by the host" → LobbyScene, 문구 표시. 사진 `images/k_kick.jpg`. **실제 2명 이상 온라인 강퇴는 사람이 직접 확인 필요**(오프라인은 혼자).
- **시험(K6)**: `Request1011Tests` 47개 통과(새 16개: 시각표·처단 조건·보는 사람·죽는 대상·처단 끝 판정(방 시간 무시)·훔치기 10초/여유·앞 샷 자세·강퇴 검증·버튼 프리팹·로비 문구 한 번). 전체 EditMode 262개: 통과 255, 실패 6(맵 씬의 옛 OfflineModeBootstrap — 기존 항목), 판정 보류 1. 빌드 `Builds/R1011Check/`(새로 빌드) 성공 — 오류 0, 경고 1(TMP 동적 한글 글꼴, 기존). Play Mode 콘솔 오류·경고 0(글꼴 가져오기 경고 1개는 기존).
- **알려 둘 점**: ~~처단에서 마녀가 내리치는 순간은 카메라가 내 시점으로 돌아온 뒤라 멀리 보인다~~ → §19.11에서 내리치기 샷으로 해결. 로켓 앞 샷으로 옮겨 가는 2초 동안 카메라가 건물 벽을 지나갈 수 있다.

## 19.11 추가: 처단 때 내리치는 장면도 클로즈업 ✅ 2026-10-11
- 요청: "처단 때 마녀가 내리치는 장면도 클로즈업으로 보여줘" — 예전에는 얼굴 클로즈업 뒤 내 시점으로 돌아온 다음 내리쳐서 멀리 보였다(§19.10 알려 둘 점).
- 바꾼 것(`Camera/WitchRevealCamera.cs`, `Escape/WitchTimeline.cs`): 처단(`WitchMode = 2`)만 얼굴 클로즈업(4초) 뒤 **1.5초 동안 "내리치기 샷"으로 옮겨 가 결과 화면까지 그대로 머문다**(최대 20초 안전장치). 내리치기 시각 `PurgeStrikeAt = 등장 + 3 + 1 + 1.5`(= 등장 + 5.5초)로 카메라가 자리 잡은 뒤 내리친다. 주먹이 닿을 때 화면 흔들림은 5배.
  - 샷 자리(`StrikePose`, 마녀 키 × 비율): 마녀 앞 0.8·옆 0.8(정면에서 45°)·높이 0.8, 바라보는 곳 = 발 앞 0.25·높이 0.54. 위에서 비스듬히 내려다봐 **맵 가장자리 나무에 가리지 않고**, 몸을 숙여 내리치는 팔이 옆모습으로 보이며, 머리부터 주먹이 닿는 바닥까지 한 화면(가로세로 60° 기준 화면 끝에서 15% 안쪽).
  - 타임어택(`WitchMode = 1`)은 그대로(클로즈업 → 내 시점).
- 시험: `Request1011Tests.PurgeStrikeShot_ShowsWholeWitchAndImpactGround`(발·머리·주먹 닿는 곳이 화면 안, 앞쪽 45° 옆, 거리), `PurgeStrikeAt` 기대값 수정 — 48개 통과. 전체 EditMode 263개: 통과 256, 실패 6·보류 1(기존 항목 그대로). 빌드 `Builds/R1011Check/` 성공(오류 0, 경고 1 기존 글꼴).
- Play Mode(베이커리, 나 = 스파이): 4.4초 마녀 등장 → 7~8초 얼굴 클로즈업(18 m) → 9.3초 45° 옆 위 샷에서 마녀 전체 → 9.9초 내리치기(`WitchStrike = 2`) → 10.4초 팔 들어올림 → 10.9~11.3초 숙여 주먹이 맵에 닿음·스파이 사망(11.1초) → 12.5초 결과 화면에서 조작 풀림. 사진 `images/k_purge_strike.jpg`(4·7.5·9.3·10.4·10.9·11.3·12.5·13.6초). 처음 시도(정면 낮은 자리)는 앞 나무가 마녀를 가려 버렸다.
- 알려 둘 점: 밤 맵이라 마녀 몸이 어둡다(얼굴은 보임). 더 밝게 보이게 하려면 샷 동안만 마녀를 비추는 조명을 더할 수 있다(요청 시).

# 20. 2026-10-11 소리 후보: 게임 뒤 결과 화면 곡 4개 · 베이커리 고장 톱니 4개(넣지 않음 — 들어 보고 고르기)

## 20.1 게임 뒤 결과 화면 곡 후보 4개
- 지금: 판이 끝나면(결과 단계) `MusicRules.Select`가 로비 곡(`MusicId.Lobby`)을 튼다(징글 → 4초에 걸쳐 들어옴). 로비 곡은 이제 28초 한 번 재생이라 결과 화면에 어울리지 않는다.
- 후보(모두 −20 LUFS, 이음매 없는 반복, 승패와 관계없이 듣는 차분한 여운) — `Assets/10. Audio/Source~/r1011/review/ResultBGM/`:
| 후보 | 분위기 | 박자·길이 | 악기 |
|---|---|---|---|
| `Result_A` 남은 불빛 | E단조, 조용한 회고 | 3/4 60, 72초 | 낮은 피아노 선율 → 가운데는 첼로, 왈츠 반주·현 패드 |
| `Result_B` 다 감긴 오르골 | D단조, 태엽이 풀리듯 두 번 늘어짐 | 3/4 72, 60초 | 오르골 + 셀레스타, 하프 아르페지오, 따뜻한 패드 |
| `Result_C` 문 닫은 놀이공원 | F단조, 사람 떠난 뒤의 쓸쓸함 | 3/4 56, 77초 | 멀리 아코디언 왈츠 + 칼리오페 메아리, 튜바, 긴 잔향 |
| `Result_D` 마녀의 자장가 | A 도리아, 꿈결 같지만 불길 | 3/4 54, 80초 | 허밍 합창 + 하프 반복음, 플루트, 작은 종 |
- 청취 묶음: `reel_result_candidates.ogg`(각 40초 A→B→C→D), `reel_jingle_to_result.ogg`(실패 징글 → 각 후보, 게임에서 들리는 순서), 순서 `reel_result_order.txt`.
- 고르면: `MusicId.Result` 추가 → `MusicRules`의 결과 단계를 `Result`로, 카탈로그·시험·Play Mode 확인(R7과 같은 절차).

## 20.2 베이커리 고장 톱니 효과음 후보 4개
- 지금: 탈출구(오븐) 완성 전 반복음 `SFX/Device/OvenBroken`에 **쉭 하는 증기(`steam`)가 계속 깔려** 톱니보다 증기처럼 들린다(§16.7 N7).
- 후보(증기 없음, 8초 이음매 없는 반복, −21 LUFS로 지금 소리와 같은 크기) — `Assets/10. Audio/Source~/r1011/review/OvenGearSFX/`:
| 후보 | 소리 |
|---|---|
| `OvenBroken_GearA` 이 빠진 톱니 | 일정한 쇠 톱니 딸깍딸깍 → 한 바퀴(12이)마다 빠진 이 틈에서 "덜컥 쾅" + 힘겨운 모터 웅웅 |
| `OvenBroken_GearB` 걸렸다 튕기는 톱니 | 점점 느려지며 끼익 갈리다 걸림 → "탕" 풀리며 빠르게 헛돎(8초에 두 번) |
| `OvenBroken_GearC` 헛도는 래칫 | 멈춤쇠가 이를 못 잡고 "드르르륵" 미끄러지다 "탁" 걸림 + 헐거운 볼트 달그락 |
| `OvenBroken_GearD` 녹슨 큰 톱니 | 느리고 무겁게 "끼익… 쿵" 한 이씩 겨우 넘어감 + 한 번 이가 부러져 쇳조각이 떨어짐 |
- 청취 묶음: `reel_gears.ogg`(지금 소리 → A×2 → B×2 → C×2 → D×2), 순서 `reel_gears_order.txt`. 고음 잡음(3 kHz 이상) 비율·끊김 정도로 확인: 지금 소리는 평평한 잡음, 후보는 툭툭 끊기는 기계음.
- 고르면: `OvenBroken.ogg`를 백업(`Source~/r1011_backup/`) 뒤 교체(같은 GUID) → 베이커리 Play Mode에서 완성 전 재생 확인.
- **2차(2026-10-11 요청: "중간중간 퉁 소리 대신 철과 철이 부딪히는 소리")**: 1차의 덜컥·쿵에 섞인 낮은 쿵(`low_thud`)·낮은 주철 울림·저음 웅을 빼고 `steel_clash`(날카로운 딱 + 오래 울리는 높은 비조화 공명 두 벌이 어긋나 떨림 + 작게 두 번 튕김, 300 Hz 아래 자름)로 바꿈 → `OvenBroken_Gear{A,B,C,D}2.ogg`, 청취 `reel_gears2.ogg`(1차 A → A2·B2·C2·D2 각 2번). 200 Hz 아래 비율 A 96→28%, B 81→26%, C 91→10%, D 99→0%. A2·C2는 쇳소리 순간이 커서 평균 크기가 2 dB·0.6 dB 작다(넣을 때 맞춤).
- **결정**: 결과 화면 곡 = **`Result_A`**(사용자 2026-10-11). 넣기는 톱니 선택과 함께(§20.1 "고르면" 절차).
- 만든 코드: `audio/final/r1011_result.py`, `audio/final/r1011_gears.py`, `audio/final/r1011_gears2.py`.

## 20.3 넣기 결과 ✅ 2026-10-11 (결정: 결과 곡 `Result_A`, 고장 오븐 `OvenBroken_GearB2`)
- **결과 화면 곡**: `MusicId.Result = 4`(반복 곡 구간) 추가(`Audio/SoundId.cs`), `MusicRules.Select`가 결과 단계에 `Result`를 고름(로비 곡은 로비 씬에서만). 음원 `Assets/10. Audio/BGM/Result.ogg`(= `Result_A`, 72초 반복, −20 LUFS, 원본 `Source~/r1011/final/BGM/Result.ogg`), 카탈로그는 `Tools/TagOfChaos/Audio/Build Catalogs`로 다시 만듦(loop 켬, 볼륨 1).
- **고장 오븐**: `Assets/10. Audio/SFX/Device/OvenBroken.wav`를 `OvenBroken_GearB2`로 교체(같은 파일·GUID, 8초 반복, −21 LUFS). 예전 소리 백업 `Source~/r1011_backup/SFX/Device/OvenBroken.wav`, 원본 `Source~/r1011/final/SFX/Device/OvenBroken.wav`. 소리 쪽 코드(`OvenSequence.AddLoop`)는 그대로.
- **시험**: `AudioTests.Music_SelectTable`(결과 단계 = `Result`) 수정, 새 `Request1011Tests.ResultMusic_IsResultALoop`(규칙·반복·카탈로그 클립 72초)·`OvenBroken_IsGearB2Loop`(8초, 이웃 샘플 차이 비율 > 0.17 — 쇳소리처럼 밝음, 예전 증기·쿵 소리는 0.10). `Request1011Tests` 50개·`AudioTests` 58개 통과. 전체 EditMode 265개: 통과 258, 실패 6·보류 1(기존 항목 그대로). 빌드 `Builds/R1011Check/` 성공(오류 0, 경고 1 기존 글꼴). 컴파일 오류·경고 0.
- **Play Mode(베이커리, 나 = 스파이, 처단으로 끝냄)**: 시작부터 탈출구 완성 전까지 `OvenBroken`(새 톱니, 반복) 재생 → 23초 결과 단계: 실패 징글 `JgEscapeFail`과 함께 `Result`가 0.03 → 0.20(4초 동안 커짐) → 28초 징글이 끝난 뒤 `Result` 0.40으로 반복. 콘솔 오류는 검증용 감시 코드(MCPDynamicCode)의 것 1건뿐, 게임 코드 오류·경고 0.

# 21. 2026-10-12 요청 2건 — 스파이가 로켓으로 떠난 뒤 괴물이 모두 나가도 판 계속 · 대기실에서 기다리는 괴물끼리 서로 안 보임 (단계 L0~L5)

- 작성: 2026-10-12 · 상태: **✅ L0~L4 완료(2026-10-12) — L5 멀티 확인은 사용자 · 결과 §21.7** (결정 Q1 a, Q2 D)
- 요청
  1. 스파이가 로켓을 타고 떠나 **마녀 타이머(타임어택)가 켜진 뒤에는**, 괴물이 나가서 0명이 되어도 대기실로 돌아가지 말고 판을 끝까지 진행. 지금은 5초 뒤 GameLobbyScene으로 간다.
  2. 7명 이상(괴물 2명)에서 A·B가 가마솥에 들어가고 방장이 시작하면, **대기실에 남아 기다리는 A·B가 서로를 못 본다**(서로의 시점에서 없어진 것처럼 보임).

## 21.1 지금 코드(읽은 결과)

### 요청 1 — 괴물 전원 이탈
- **판정 위치**: `Monster/RoomLifecycleWatcher.cs` `OnPlayerLeftRoom`(13~36행, 방장만). 나간 사람이 괴물이면 남은 괴물 = `MonsterRoster.Remaining(방장이 마지막으로 보낸 목록, 방에 남은 사람)`.
  - 남은 괴물이 0명이고 `witchPurging`(쿠키가 모두 탈출한 뒤 마녀가 스파이·괴물을 처단하러 오는 중, 27행)이 **아니면** `MonsterDepartedAt = 지금`을 쓴다(30~31행).
  - 그러면 5초(`GameSettings.MonsterDepartureReturnDelay`) 뒤 `Update`(45~53행)가 `RoomSceneTransition.LoadLevelForRoom(GameLobby)`로 모두 대기실에 보낸다.
  - 각 화면은 `MonsterDepartureBanner`(`MonsterDepartedAt`을 받으면 "괴물이 나가 n초 뒤 대기실로" 배너)를 띄운다.
- **즉 예외는 "처단(Purge)"뿐**이다. 스파이가 로켓을 탄 뒤의 타임어택(`WitchMode.TimeAttack`)은 예외에 없어서 요청 1의 현상이 난다.
- **스파이가 떠난 표시**: `EscapeAuthority.TryLaunchRocket`(`Escape/EscapeAuthority.cs`)이 남은 스파이가 모두 타면 `SpyEscapedAt`(로켓 발사 시각)을 **항상** 쓴다.
  - 남은 쿠키가 있으면 `WitchMode = TimeAttack`, `WitchAppearAt`, `TimeAttackEndTime`을 함께 쓴다.
  - 남은 쿠키가 없으면 타임어택 없이 발사 연출 뒤 끝난다.
- **괴물 0명이어도 판 진행 자체는 된다**(코드 확인):
  - `GameRuleController.Update`(23~44행)는 `MonsterActorNumbers`가 **빈 배열**이어도 진행한다. 이탈 처리 때 `remaining`을 빈 배열(null 아님)로 쓰므로 키가 남는다.
  - 타임어택 판정 `EscapeRules.Evaluate`(`Escape/EscapeRules.cs:50~57`)는 괴물 수를 보지 않는다. 쿠키가 모두 탈출·부서지면 `EndAllResolved`, 시간이 다 되면 `StrikeWitch` → 주먹 → `EndWitchStrike`.
  - 마녀 사망 `WriteWitchDeaths`는 괴물이 없으면 그 부분만 건너뛴다.
  - 결과 화면(`ResultScreenController`, 100·133행)은 방에 남은 사람만 줄로 그리므로 나간 괴물은 목록에 없다.
  - 방장 정책(`RoomState.DesiredMasterActor` — 괴물이 아닌 최선 입장자)도 영향이 없다.
- 결론: **요청 1은 `RoomLifecycleWatcher`의 예외 조건 하나**만 넓히면 된다.

### 요청 2 — 대기실에서 기다리는 괴물끼리 안 보임
- **원인 1(직접 원인)**: `Monster/MonsterLobbyWaitController.cs` `EnterWaiting`(76~95행)이 시작 신호(`PaintPhaseEndTime` 변경)를 받는 순간 `RemoveOtherPlayersAvatars`(133~140행)를 부른다.
  - 이 함수는 **내 것이 아닌 쿠키 역할 캐릭터를 모두** 지운다.
  - 대기실 아바타는 괴물이 될 사람도 쿠키 캐릭터(`HideOrSeekPlayer`, `PlayerSpawner`)다. 그래서 **함께 기다리는 다른 괴물(B)의 아바타도 지워진다.** A·B 모두 같은 순간에 서로를 지우므로 "서로 시점에서 없어진" 것처럼 보인다.
  - 이 함수는 원래 괴물 1명 규칙 때, 맵으로 떠난 쿠키들의 굳은 아바타를 치우려고 만든 것이다.
- **원인 2(지우지 않아도 남는 한계)**: 같은 함수 94행에서 **메시지 큐를 멈춘다**(`IsMessageQueueRunning = false`).
  - 멈추는 이유(파일 머리말 7~16행): 쿠키들이 맵에서 만든 캐릭터(Instantiate)와 **색칠 스트로크 이벤트**를 괴물이 맵에 도착할 때까지 쌓아 두었다가 맵에서 재생하기 위해서다.
  - 큐가 멈춘 동안에는 **B의 이동 동기화도 받지 못한다.** 그래서 B를 지우지 않아도 A 화면의 B는 **출발 신호 순간의 자리·자세로 굳는다**(B가 걸어도 A에게는 안 보임). 반대도 같다.
  - 색칠은 이벤트로만 오가고 늦게 온 사람에게 다시 보내는 기능이 없다(`ColorTag/PlayerPaintCanvas.cs` — 다시 보내기·기록 없음). 그래서 큐 멈춤을 없애면 괴물이 쿠키 위장을 못 보게 된다. 큐 멈춤은 유지해야 한다.
  - PUN 소스 확인(`PhotonNetwork.NetworkInstantiate` 2538~2600행): 다른 사람이 만든 캐릭터는 받는 즉시 현재 씬에 생기고, 활성화된다. 받는 쪽에서 미뤄 둘 공식 방법이 없다(관심 그룹은 이미 지나간 이벤트를 다시 주지 않음).

## 21.2 수정 방안

### 요청 1 — `Monster/RoomLifecycleWatcher.cs`
- 27행의 예외를 넓힌다. 괴물이 0명이 되어도 **대기실로 돌려보내지 않는** 경우:
  - ① 처단 중(지금과 같음)
  - ② **스파이 로켓이 떠났음** — `RoomState.TryGetDouble(NetKeys.SpyEscapedAt, out _)`. 마녀 타이머(`WitchMode.TimeAttack`)가 켜졌거나, 남은 쿠키가 없어 곧 끝나는 경우 둘 다 포함.
  - 결과가 이미 났으면(`GameResult` 있음) 원래대로 아무것도 하지 않는다(결과 화면이 대기실로 보낸다).
- 판단은 순수 함수로 뺀다: `MonsterRoster.ReturnWhenMonstersGone(bool spyRocketLaunched, bool witchPurging, bool resultDecided)` — EditMode 시험.
- 이 경우에도 **괴물 목록 갱신**(나간 괴물을 빼고 빈 배열로)은 그대로 쓴다. 그래야 마녀 사망 처리·추격 음악·결과 화면이 "괴물 없음"을 정확히 본다. `MonsterDepartedAt`만 쓰지 않는다 → 배너도 뜨지 않는다.
- 로그: `[RoomLifecycle] All monsters left after the spy rocket launched — the round continues (time attack).`
- **범위 밖(지금 그대로)**: 로켓이 떠나기 **전**(사냥 중)에 괴물이 모두 나가면 지금처럼 5초 경고 뒤 대기실로 간다. 요청이 "마녀 타이머가 켜졌을 때"이므로 바꾸지 않는다(결정 Q1).
- 경계: 괴물이 나가 5초 경고가 시작된 **뒤에** 로켓이 떠나는 경우는 경고대로 대기실로 간다(이미 쓴 `MonsterDepartedAt`을 되돌리지 않음). 경고 5초 안에 스파이가 모두 타는 일은 드물다. 바꾸려면 Q1-b.

### 요청 2 — `Monster/MonsterLobbyWaitController.cs` (+ 아바타 고정 보조)
큐 멈춤(원인 2)은 유지해야 하므로, **"서로 보인다 + 두 화면이 같은 장면"**을 목표로 한다.
- **A안(최소)**: `RemoveOtherPlayersAvatars`에서 주인이 **괴물 목록에 있는 아바타는 지우지 않는다**(맵으로 떠난 쿠키의 굳은 아바타만 지움).
  - 결과: 서로 보인다. 다만 상대는 출발 신호 순간의 자리에서 굳어 있고, 나는 계속 걸을 수 있어 화면이 서로 다르다.
- **B안(추천)**: A안 + 기다리는 동안 **괴물 아바타를 제자리 대기 자세로 고정**.
  - 내 캐릭터: `PlayerInput.IsGameplaySuppressed`(채팅·연출과 같은 입력 억제)를 대기 시작에 켜고, 출발·나가기·파괴 때 끈다. 정적 값이라 `OnDestroy`·`LoadLevel` 직전에 반드시 되돌린다(채팅 `GameManager`와 같은 규칙).
  - 상대 괴물 아바타: 마지막 동기화 상태가 "달리기"면 굳은 채 달리는 자세가 되므로 `NetworkTransformSync`에 `HoldAs(state)`(수신 상태를 대기 자세로 고정, 위치 보간 멈춤)를 추가하고 대기 시작 때 `PlayerMoveState.Idle`로 고정한다.
  - 결과: 두 화면 모두 "괴물 둘이 서서 기다리는" 같은 장면. 시점 회전(마우스)은 그대로.
- **C안**: B안 + 기다리는 괴물들을 **정해진 대기 자리**(가마솥 옆, 괴물 목록 순서대로 0·1번 자리)로 옮겨 세운다.
  - 대기실에 자리 표시 `MonsterWaitSpot_00/01`을 에디터 스크립트로 추가한다. 각 화면이 같은 순서로 계산하므로, 출발 신호 순간의 동기화 지연으로 생기는 자리 차이(수십 cm~수 m)도 없어진다.
- **D안(비추천)**: 큐를 멈추지 않는 구조로 바꿔 대기 중에도 서로 움직임까지 보이게 한다.
  - 필요한 것: 쿠키 캐릭터를 비활성 보관했다가 맵 도착 때 켜는 전용 PrefabPool, 색칠 스트로크를 따로 모아 맵에서 재생하는 버퍼, 대기 중 도착하는 RPC·이벤트(들기·기절·알림)를 미루는 처리.
  - PUN 내부 흐름에 깊게 기대고, 놓친 이벤트가 생기면 괴물이 위장·캐릭터를 못 보는 큰 회귀가 난다. 이번 요청 범위에 비해 위험이 크다.
- 대기 중 상대 괴물이 방을 나가면 큐가 멈춰 있어 그 사실을 모른다(아바타가 남음). 출발하면 씬이 바뀌어 사라지므로 그대로 둔다(지금도 참가자 목록을 숨기는 같은 이유).

## 21.3 결정이 필요한 질문
| # | 질문 | 선택지 | 추천 |
|---|---|---|---|
| Q1 | 로켓이 떠나기 **전**에 괴물이 모두 나가면 | a 지금처럼 5초 뒤 대기실 / b 이것도 계속 진행 | ✅ **a** — 마녀 타이머가 켜진 뒤(스파이 로켓 탑승·발사 뒤)에만 계속 진행 |
| Q2 | 대기실에서 기다리는 괴물끼리 어떻게 보일지 | A / B / C / D | ✅ **D — 서로 보이고 움직임까지 보여야 함** → 21.6 설계 |

## 21.4 영향·위험
- 요청 1:
  - 괴물이 없는 타임어택은 마녀 시간까지 쿠키가 탈출만 하면 된다(잡힐 위험 없음). 규칙상 의도한 결과다.
  - 결과 화면에 나간 괴물 줄이 없다(지금 처단 경로와 같음).
  - 괴물 승리 조건(`monsterWins` = 탈출 0명 & 잡은 수 > 0)은 바뀌지 않는다.
- 요청 2:
  - 입력 억제는 정적 값이라, 되돌리지 않으면 맵에서 괴물이 못 움직인다 → 출발(`LoadLevel` 직전)·나가기·`OnDestroy` 세 곳에서 되돌리고, 맵 도착 시 `MonsterJoinController`에서도 한 번 더 확인한다.
  - 괴물 1명 판은 지울 대상·고정 대상이 바뀌지 않아 영향이 없다.

## 21.6 Q2-D 설계 — 기다리는 동안 큐를 멈추지 않고 "맵에서 온 것"만 보관했다가 맵에서 꺼낸다
큐 멈춤이 하던 일 두 가지(맵 캐릭터 보존·색칠 재생)를 **필요한 것만 골라** 대신하고, 나머지 메시지(다른 괴물의 이동 등)는 정상 처리한다.
1. **보관 풀** — 새 `Core/NetHold.cs`(대기 괴물만 켬, 씬과 무관하게 남는 오브젝트).
   - `PhotonNetwork.PrefabPool`을 감싸, 보관 중에 **남이 만든** 캐릭터(쿠키들이 맵에서 Instantiate)는 꺼진 보관 루트(DontDestroyOnLoad) 아래에 만든다.
   - PUN 소스 확인: ViewID를 넣는 순간 등록되고(`PhotonView.ViewID` setter), `SetActive(true)`는 부모가 꺼져 있어 Awake·Start·Update가 돌지 않는다. 그래서 대기실 장면에 나타나지 않고, 씬이 바뀌어도 사라지지 않는다.
2. **동기화 값 보관** — PUN은 꺼진 컴포넌트에도 `OnPhotonSerializeView`·RPC를 부른다(PUN 소스: `DeserializeView`·`ExecuteRpc`에 enabled 검사 없음).
   - 보관 중에는 그 PhotonView의 관찰 목록을 보관 기록기 하나로 바꿔, **마지막으로 받은 값**만 저장한다.
   - 꺼낼 때 원래 목록으로 돌리고 저장한 값을 한 번 넣는다 → 숨어 있던 쿠키가 처음 위치가 아니라 **지금 위치**에 나타난다.
   - RPC: 쿠키 캐릭터 RPC는 대부분 주인에게만 가서(들기·놓기·거절) 괴물에게 오지 않는다. 모두에게 가는 `RequestGrabKill`은 사냥 때만 쓰이지만, 보관 중 도착해도 예외가 나지 않게 `pv == null` 가드를 둔다.
3. **색칠 이벤트 보관** — 보관 중 도착한 `PaintStroke`·`ClearColor`를 받은 시각의 색칠 시간 판정과 함께 모아 둔다.
   - 꺼낸 직후 해당 캔버스에 같은 순서로 재생한다(캔버스는 Awake에서 만들어져 바로 그릴 수 있다).
   - 판정은 **받은 시각** 기준이라, 맵 로딩이 2초를 넘어도 버려지지 않는다.
   - ⚠ 지금 코드의 회귀: P4에서 넣은 "색칠 시간 + 2초" 검사는 큐 멈춤 방식에서 맵 로딩이 2초를 넘으면 괴물이 받은 색칠을 모두 버린다. 이 설계로 함께 해소된다.
4. **꺼내기** — 괴물이 맵 씬을 다 불러온 순간(`sceneLoaded`, PUN이 큐를 다시 돌리기 전 프레임)에 실행한다.
   - 보관한 오브젝트를 맵 씬으로 옮겨 켠다 → 저장한 동기화 값 적용 → 색칠 재생.
   - 방을 나가면 보관한 것을 버린다.
5. **대기 컨트롤러** — `MonsterLobbyWaitController`:
   - 큐를 멈추지 않는다(`IsMessageQueueRunning=false`·`KeepAliveInBackground` 연장 삭제). 보관을 시작한다.
   - `RemoveOtherPlayersAvatars`는 괴물 목록에 있는 아바타를 **지우지 않는다**(맵으로 떠난 쿠키의 굳은 대기실 아바타만 지움).
   - 다른 괴물은 정상 동기화되어 움직임까지 보인다.
- 남는 차이: 대기 중 채팅은 지금처럼 막아 둔다(맵의 채팅 PhotonView와 겹침).

## 21.5 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| L0 | §21.3 결정(Q1·Q2) | ✅ 2026-10-12 (Q1 a, Q2 D) |
| L1 | 요청 1: `RoomLifecycleWatcher` 예외 넓히기 + `MonsterRoster.ReturnWhenMonstersGone` | ✅ 2026-10-12 |
| L2 | 요청 2(Q2-D, 21.6): `Core/NetHold.cs` 보관 풀·동기화 값 보관·색칠 보관·맵에서 꺼내기, `MonsterLobbyWaitController` 큐 멈춤 삭제·괴물 아바타 남기기, `PlayerPaintCanvas` 재생 진입점, `HideOrSeekPlayer` RPC 가드 | ✅ 2026-10-12 |
| L3 | EditMode 시험: `ReturnWhenMonstersGone` 표(로켓 전·후, 처단, 결과 뒤), 대기 아바타 지울 대상 고르기(괴물 목록에 있는 사람 제외) | ✅ 2026-10-12 (판단 표 5개; 지울 대상은 Play Mode·멀티로) |
| L4 | Play Mode(오프라인): 스파이 로켓 발사 → 가짜 괴물 퇴장(`OnPlayerLeftRoom`에 시험용 Player) → 배너 없음·`MonsterDepartedAt` 없음·마녀 내리침·결과 화면까지 진행 / 로켓 전 퇴장은 5초 뒤 대기실. 대기실: 괴물로 정해진 뒤 시작 신호 → 입력 억제·되돌림, 출발 뒤 맵에서 이동 가능 | ✅ 2026-10-12 |
| L5 | 멀티(사용자): ① 5명 이상(스파이) — 로켓 발사 뒤 괴물이 게임을 끔 → 판 계속·마녀·결과 ② 7명 이상(괴물 2) — A·B 가마솥 → 시작 → 서로 보임·대기 자세 → 맵 도착 후 정상 이동. 문서·README | ⬜ |

## 21.7 결과 기록 ✅ 2026-10-12
- **요청 1**: `Monster/RoomLifecycleWatcher.cs` — 괴물이 모두 나가도 `MonsterRoster.ReturnWhenMonstersGone(로켓 발사, 처단 중, 결과 남)`이 false면 판 계속. 목록은 빈 배열로 갱신하고 `MonsterDepartedAt`은 쓰지 않는다(배너 없음).
  - Play Mode(캔디숲, 가짜 괴물 퇴장):
    - 로켓 발사 뒤 → 경고 없음, 타임어택 계속 → 16초 마녀 내리침 → 19초 결과(`WitchStrike`) → 결과 화면 뒤 대기실.
    - 로켓 전 → 1초 퇴장, 6초에 대기실(지금과 같음).
- **요청 2(Q2-D)**:
  - 새 `Core/NetHold.cs`·`Core/HeldSyncRecorder.cs`.
  - `MonsterLobbyWaitController`: 큐 멈춤·`KeepAliveInBackground` 연장 삭제 → `NetHold.Begin()`, 함께 기다리는 괴물 아바타는 지우지 않음.
  - `PlayerPaintCanvas.ApplyRemote`(실시간·보관 공용, 받은 시각 판정), `HideOrSeekPlayer` RPC 4개 `pv == null` 가드.
  - Play Mode:
    - ① 보관: 만든 쿠키가 꺼진 채 등록됨, 동기화 값 기록 → 맵을 다시 불러오면 맵 씬으로 옮겨 켜짐, 관찰 목록 복구, 위치 (5,1,5) 적용, 색칠 스탬프 적용(알파 1.0).
    - ② 대기실(나 = 괴물): 시작 신호 → 대기 중에도 메시지 큐가 돈다, 보관 시작 → 6초 뒤 맵 → 꺼내기 → 괴물 스폰. 콘솔 오류·경고 0.
- **시험**: EditMode 288개 모두 통과(`AuditFixTests` 23 — `ReturnWhenMonstersGone` 5개 추가).
- **멀티 확인(L5, 사용자)**:
  - ① 5명 이상(스파이 1) — 로켓 발사 뒤 괴물이 게임을 끔 → 배너 없이 판 계속 → 마녀 → 결과.
  - ② 7명 이상(괴물 2) — A·B가 가마솥 → 시작 → 대기실에서 서로 보이고 움직임까지 보임 → 맵 도착 뒤 쿠키가 숨은 자리·위장 그대로 보임(보관한 위치·색칠 적용), 괴물 둘 모두 정상 이동.

## 21.8 멀티 시험에서 찾은 문제 — 대기실로 돌아오면 시점이 남의 캐릭터로 (2026-10-12) ✅ 수정 반영
- **현상**(사용자, 8명·에디터 방장): 에디터 = Player2806인데 카메라가 Player5842를 따라가고, 방향키 이동이 이상하다.
- **확인(실행 중인 에디터를 그대로 조사)**:
  - 내 쿠키(actor 1)의 `SpectatorController`가 대기실에서 관전 중이었다(`isSpectating=True`, 이유 `Broken`). 카메라 대상은 actor 4의 쿠키.
  - 그때 내 HitCount는 이미 지워져 있었다.
- **원인(P3 회귀)**:
  - P3에서 `CookieLifeStatePresenter.Reconcile`이 "부서짐"이면 관전으로 넘어가게 바꿨다(방장 확정이 처형 연출보다 늦게 오는 경우 대비).
  - 판 키(HitCount)는 P2부터 **방장이** 지운다(`RoundStateResetter` → `AuthorityProps.SetPlayer`). 그래서 대기실로 돌아온 직후 서버 응답이 올 때까지 이전 판 HitCount = 2가 잠깐 남는다.
  - 이 사이 새로 생긴 대기실 쿠키의 첫 `Reconcile`이 "부서짐"을 보고 관전에 들어갔다. 관전은 한 번 들어가면 풀리지 않는다.
  - 같은 이유로 대기실 쿠키가 잠깐 이동 잠금·부서진 모습이 될 수 있었다.
- **수정**(사용자가 Play Mode를 끈 뒤 반영):
  - 파괴는 맵에서만 본다(`PaintPhaseController.IsPaintScene`). 맵이 내려가는 순간 false가 되어 대기실에는 이전 판 값이 영향을 주지 않는다.
  - 적용한 곳: `HideOrSeekPlayer.IsBroken`, `CookieLifeStatePresenter.Reconcile`·`EnterSpectatorIfConfirmed`, `PlayerGrabController.TryGrab`(대상 `target.IsBroken`).
- **확인**:
  - 컴파일 오류·경고 0, EditMode 전체 통과.
  - 오프라인 Play Mode — 내 HitCount = 2로 만들었을 때:
    - 대기실: 부서짐 아님·잠금 없음·관전 아님·카메라는 내 캐릭터.
    - 캔디숲: 부서짐·잠금·관전(지금과 같음). 콘솔 오류·경고 0.
- **멀티 확인 예정**: 이전 판에 잡힌 사람이 대기실로 돌아와서도 자기 캐릭터 시점·이동이 정상인지.


# 22. 2026-10-12 8인 멀티 시험에서 나온 3건 — 대기실 상호작용·탈출 재료/칸 전수 검사·들린 쿠키가 길을 막음 (단계 M0~M7)

- 작성: 2026-10-12 · 상태: **✅ M0~M6 구현·검증 완료(2026-10-12), M7 멀티 확인 대기** — 결과 §22.9 — 코드·씬은 아직 바꾸지 않았다(조사·검사·설계만). 결정은 §22.4, 다시 검토한 문제는 §22.5, 상세 설계는 §22.6.

## 22.1 요청 1 — 게임 시작 뒤 대기실에 남은 괴물이 상호작용을 못 함

**조사**
- GameLobbyScene의 상호작용 사물은 **문 4개(`InteractableDoor`)뿐**이다(씬 전수 확인).
- 문은 E를 누르면 방장에게 "이 문을 열어 달라"(`DoorStateRequest`)를 보내고, 방장이 `DoorStates`(방 속성)를 써야 열린다(`Environment/InteractableDoor.cs` `RequestState`·`OnEvent`).
- 방장의 `OnEvent`는 **방장 씬에 있는 문**만 받는다(`id != DoorId`면 무시).

**원인(§21 Q2-D의 회귀)**
- 게임이 시작되면 방장(쿠키)은 맵에 있고, 맵에는 대기실 문이 없다 → 요청이 아무에게도 처리되지 않는다.
- 예전에는 기다리는 괴물의 메시지 큐가 멈춰 있어, `RequestState` 첫 줄(`!IsMessageQueueRunning`)에서 **자기 화면에서만** 열고 닫았다.
- §21에서 큐를 멈추지 않게 바꾸면서 이 분기를 타지 않게 됐다.

**수정안**(확정 설계는 §22.6 M1 — 문제 4 보강)
- 기다리는 괴물(`MonsterLobbyWaitController.IsLocalWaiting`)이 문을 쓰면, 내 화면에서 바로 열고 닫은 뒤 **새 이벤트 `LobbyDoorState`(문 ID, 상태)를 다른 사람에게 보낸다**.
- 받은 쪽은 그 문이 자기 씬에 있을 때만 적용한다(대기실에서 함께 기다리는 괴물끼리 같은 문 상태). 맵에 있는 쿠키는 그 문이 없어 무시한다.
- 보낸 사람이 괴물 목록에 있을 때만 받는다(조작 차단). 판이 끝나면 지금처럼 `DoorStates` 초기화로 모두 맞춰진다.

## 22.2 요청 2 — 모든 맵 탈출 재료·칸 전수 검사(결과)

**검사 방법(에디터에서 실제 씬·데이터로)**
- 맵 5개 씬을 열어 다음을 모았다: 장치 칸 자리(`Slot_00~`), 상자 자리 20개, 레시피, 카탈로그, 인원표.
- 각 자리마다 "쿠키가 **걸어 다니는 바닥**에 서서 E를 누를 수 있는가"를 검사했다.
  - E 조건(`CharacterInteractor`): 수평 범위 안 + 높이 차 ≤ 2.5 m + 쿠키가 설 공간.
  - 지붕·차체 위는 설 수 없는 곳으로 본다. 기준 바닥 = 주변 5~8 m 바닥 높이 중앙값.
- 인원 4~8명마다 실제 배치 코드(`RecipePlanner.Plan` + `EscapeAuthority.Initialize`의 재료 목록)를 **500번씩** 돌렸다.
  - 확인한 것: 필요 칸이 닿는 자리인지, 필요한 재료가 모두 상자에 들어가는지, 카탈로그에 없는 재료가 없는지.

**결과**

| 맵 | 방식 | 장치 칸 | 상자 자리 20 | 4~8명 배치(각 500판) |
|---|---|---|---|---|
| 캔디숲 | 개수(전지 4색) | 5칸 모두 닿음 | 모두 닿음 | 문제 없음 |
| 진저브레드 | 개수(룬 4색) | 5칸 모두 닿음(지하 −8.2 m) | 모두 닿음 | 문제 없음 |
| **초콜릿 공장** | 칸 | **Slot_04·05(초콜릿 원유) 닿지 않음** — 기관차 지붕 높이 2.9 m(바닥에서 2.9 m > 2.5 m) | 모두 닿음 | **원유가 필요한 판은 탈출 불가: 4~5명 31% · 6~7명 57% · 8명 79%** |
| 놀이공원 | 칸 | 8칸 모두 닿음 | 모두 닿음 | 문제 없음 |
| 베이커리 | 칸 | 8칸 모두 닿음(Slot_00은 2.1 m로 여유가 적음) | 모두 닿음 | 문제 없음 |

- 공통: 필요한 재료는 모든 판에서 상자 수 안에 들어갔다(최대 8명 = 재료 5 + 공구상자 1 + 뿅망치 3 = 9개 ≤ 일반 상자 15개). 카탈로그에 없는 재료도 없다.

**확정 1 — 공장 원유 칸(치명)**
- `Slot_04`·`Slot_05`는 모델(`ESC_ChocolateFactory.fbx`) 안 `Loco`의 자식으로 **지붕 위(로컬 y 2.8)**에 있다.
- 원유를 들고 다가가면 장치의 상호작용 위치가 그 칸이 되는데, 높이 차 2.5 m를 넘어 E가 아예 뜨지 않는다.

**확정 2 — "기어 1개가 없다"는 배치 누락이 아니라, 스파이 로켓에 넣은 재료가 조용히 다른 상자로 옮겨 간 것**
- 방장(에디터) 로그: 공장 두 판 모두 `Initialized ChocolateFactory: cookies=5 spies=1 deviceSlots=5 chests=17 items=11`.
  - 11 = 필요 재료 5 + 공구상자 1 + 뿅망치 3 + 스파이 도구 2. 기어 2개 모두 상자에 들어갔다.
  - 두 판 모두 `Rocket launched`.
- 공장 스파이 로켓 칸 = **초콜릿 원유 1 + 기어 1**. 이 재료는 쿠키 재료와 같은 묶음에서만 나온다.
- 스파이가 재료를 로켓에 넣으면(`EscapeAuthority.RocketInsert`) 그 재료는 사라지지 않고 `RespawnInEmptyChest`로 **이미 열린 빈 일반 상자 중 무작위 하나에 다시 생긴다**. 그 상자는 닫힌 모습으로 돌아간다(`PickRespawnChest`).
  - 알림·연출이 없어(주석 "로켓에 끼울 때는 알리지 않는다"), 이미 상자를 다 열어 본 쿠키에게는 누락으로 보인다.

**지금 구조(Q1 c)의 문제 — 2026-10-12 정정·상세**

| # | 문제 | 근거 | 심각도 |
|---|---|---|---|
| B1 | 로켓에 넣은 재료가 알림·연출 없이 이미 열어 본 상자 중 무작위 하나(맵 어디든)로 옮겨 감 → 누락처럼 보임 | `RocketInsert`·`RespawnInEmptyChest`, 뚜껑은 `MaterialChest.Show`에서 즉시 닫힘 | 높음(이번 신고의 원인) |
| B2 | 스파이 로켓을 완성할 수 없는 판이 많음 — 로켓 재료를 따로 놓지 않아 이번 판 필요 칸에 그 종류가 없으면 구할 곳이 없음(처음부터 채워진 칸은 훔칠 수 없음) | 1,000판 시뮬레이션 — 로켓 완성 가능 비율: 공장 5명 0%·6~7명 28%·8명 60% / 놀이공원·베이커리 5명 51%·6~7명 80%·8명 95% / 캔디숲·진저브레드 100% | 높음 |
| B3 | 스파이가 들고만 있으면(인벤토리 4칸) 잡혀서 떨어뜨릴 때까지 쿠키는 그 재료가 부족함(다시 생기는 것은 로켓에 넣을 때만) | `RespawnInEmptyChest` 호출 위치 | 중간(의도한 방해일 수 있음) |
| B4 | 맵마다 스파이 난이도 편차가 큼 | B2 표 | 중간 |
| B5 | 다시 생길 빈 상자가 없으면 장치 중심 좌표 그대로 바닥에 놓임(`SnapToGround` 없음 — 모델 안에 묻힐 수 있음). 지금 인원표에서는 빈 상자가 늘 남아 실제로 일어나지 않음 | `RespawnInEmptyChest` 바닥 분기 | 낮음 |

- c를 유지한다면 B1(알림·다시 닫히는 상자 연출·남은 수량 표시)과 B2(로켓 재료 종류 보장)가 필요하다. B5는 어느 안이든 함께 고친다.

## 22.3 요청 3 — B가 C를 들고 있을 때 A가 지나가지 못함(`막힘현상.png`)

**조사**
- 쿠키 프리팹 충돌체는 두 개다:
  - ① 몸 캡슐(`CapsuleCollider`, Cookie 레이어, 지름 0.92 m·높이 2 m)
  - ② 칠하기용 `Mesh_0`의 **볼록하지 않은 MeshCollider**(Default 레이어)
- 레이어 행렬은 Default·Cookie·Monster가 모두 서로 충돌한다.
- 들릴 때(`PlayerCarryFollower.TryAttach`) 충돌을 끄는 것은 **드는 사람(B)과 들린 사람(C) 사이뿐**이다(`PlayerGrabController.SetCollisionIgnored`).

**원인**
1. C는 B의 두 팔 위에 **눕혀서** 들린다. 그래서 C의 캡슐(2 m)이 가로로 누워 B 앞뒤로 약 1 m씩 튀어나오고, A·괴물·다른 쿠키와는 그대로 충돌한다(사진의 초록 캡슐).
2. `Mesh_0`는 칠하기 레이캐스트(`paintableCollider.Raycast` — 레이어와 무관)만을 위한 것인데 물리 충돌에도 참여한다.
   - 키네마틱 몸(남의 화면의 모든 쿠키, 들린·부서진 쿠키)에서는 볼록하지 않은 MeshCollider가 단단한 벽이 된다.
   - 모양이 애니메이션을 따르지 않는 **바인드 포즈**라, 너비 1.88 m(팔 벌린 자세, 캡슐의 2배)이고 절반이 발 아래에 있다.
   - 그래서 남의 쿠키 옆에 보이지 않는 벽이 있고, 들릴 때는 몸과 함께 돌아 길을 막는다.

**수정안**(처음 안 — 확정 설계는 §22.6 M5. (a)는 §22.5 문제 5로 `excludeLayers` 방식으로 바뀜)
- (a) `Mesh_0`을 새 레이어 `PaintSurface`로 옮기고, 이 레이어는 **아무것과도 물리 충돌하지 않게** 레이어 행렬을 정한다.
  - 칠하기는 `Collider.Raycast`라 그대로 동작한다.
  - 적용 전에 레이어 마스크로 몸 표면을 찾는 다른 레이캐스트(카메라 가림·괴물 조준·붓 커서)가 이 콜라이더에 기대는지 전수 확인한다.
- (b) 들려 있는 동안에는 **모든 클라이언트에서** 들린 쿠키의 충돌체와 **다른 모든 캐릭터** 사이 충돌을 끈다.
  - 본인 화면: `TryAttach`/`Detach`에서 처리한다.
  - 남의 화면: 동기화 값 `RemoteCarrierViewId`가 바뀌는 순간 처리한다.
  - 내려놓을 때는 지금처럼 잠시 뒤 되돌린다(겹침 튕김 방지).
  - 들린 동안 새로 생기는 캐릭터(괴물 합류)도 `CharacterRegistry` 등록 때 같이 적용한다.
  - 괴물 잡기는 트리거·겹침 검사라 영향이 없다.

## 22.4 결정(2026-10-12)

| # | 결정 | 내용 |
|---|---|---|
| Q1 | **A — 로켓 재료 종류를 매 판 필요 칸에 반드시 넣는다** | 스파이는 쿠키 재료를 훔쳐 로켓에 쓴다. 장치가 완성되면 더 훔칠 수 없고 잡히기만 기다린다(지금 설계 그대로). 로켓에 넣은 재료는 지금처럼 다른 빈 상자에 다시 생긴다. |
| B1 | **알림을 넣는다** | 로켓에 넣은 재료가 다른 상자(또는 바닥)에 다시 생기면 쿠키에게 알린다. |
| B5 | **빈 상자가 없으면 바닥에 맞춰 놓는다** | 장치 옆, 쿠키가 닿는 바닥 높이로. |
| Q2 | **a — 모델에서 원유 주입구를 옮기고 FBX를 다시 내보낸다** | Blender 스크립트 `escape_devices.py`의 `device_factory()`. |
| Q3 | **예 — 들린 쿠키는 어떤 캐릭터와도 부딪히지 않는다** | 괴물 포함. 잡기·조준은 영향 없음(§22.6 M5). |
| Q4 | **다 — 공장 레시피 데이터에서 쿠키바퀴 고정을 1 → 0** | §22.5 문제 1. 고정 칸 규칙·필요 수(= 쿠키 수)는 그대로. A를 지키는 코드(§22.6 M3)는 여전히 필요하다 — 다는 그 코드가 공장 3쿠키에서도 **가능하게** 만드는 데이터 수정이다. |

## 22.5 다시 검토하며 찾은 문제(소스·데이터 기준)

레시피 데이터(에디터에서 읽음):

| 맵 | 방식 | 묶음(칸 수·고정 수) | 로켓 칸 |
|---|---|---|---|
| 캔디숲 | 개수 | 전지 4색 | 아무 색 2 |
| 진저브레드 | 개수 | 룬 4색 | 아무 색 2 |
| 초콜릿 공장 | 칸 | 마카롱바퀴 2·고정1 / 쿠키바퀴 2·고정1 / 원유 2·고정0 / 기어 2·고정0 | 원유 + 기어 |
| 놀이공원 | 칸 | 빨간 버튼 1·고정1 / 안전벨트 1·고정1 / 배터리 3·고정0 / 공구상자 3·고정0 | 안전벨트 + 배터리 |
| 베이커리 | 칸 | 빨간 버튼 1·고정1 / 기어 1·고정1 / 배터리 3·고정0 / 공구상자 3·고정0 | 기어 + 배터리 |

필요 칸 수 = 쿠키 수(3~5). 칸 모드의 필요 칸 = 고정 칸 + 남은 자리 중 무작위(`RecipePlanner.Plan`).

**문제 1(치명) — 공장 3쿠키(4·5명 방)에서는 A가 산술적으로 불가능**
- 고정 2(바퀴 둘) + 무작위 1. 그런데 로켓은 원유와 기어 **둘 다** 필요하고, 둘 다 고정이 아니다.
- 무작위 1칸으로는 둘 중 하나만 넣을 수 있다.
- 놀이공원·베이커리는 로켓 재료 하나(안전벨트/기어)가 이미 고정이라 무작위 1칸에 배터리를 넣으면 된다(가능).
- 개수 모드(캔디숲·진저브레드)는 필요 칸이 아무 색이나 받으므로 필요 수(3 이상) ≥ 로켓 칸 수(2)면 늘 가능하다.

| Q4 선택지 | 결과 | 장단점 |
|---|---|---|
| 가 로켓 보장을 고정보다 앞세운다 — 모자라면 로켓 재료가 아닌 고정 칸을 무작위로 '채워진 칸'으로 돌린다 | 공장 3쿠키: 바퀴 1(무작위) + 원유 + 기어 = 3개 | 필요 수 = 쿠키 수 유지. 4쿠키 이상은 지금처럼 바퀴 둘 다 필요. 규칙이 코드 하나로 모든 맵에 적용된다. |
| 나 | 필요 재료 수를 늘린다(공장 3쿠키만 4개) | 고정 칸 의미 유지. 그 판만 쿠키 부담이 커진다. |
| **다(결정 ✅ 2026-10-12)** | 공장 레시피 데이터를 고친다(쿠키바퀴 고정 1 → 0) | 고정 칸·필요 수 규칙을 바꾸지 않는다. 바퀴는 마카롱 하나만 확정. 3쿠키 판은 늘 마카롱바퀴 + 원유 + 기어. |

**문제 2 — 로켓 재료를 넣은 순간 알림이 "훔침" 알림과 겹친다**
- 훔침 알림은 훔친 순간 + `StealNoticeDelaySeconds` 뒤에 뜬다(`AnnounceStolen`).
- 다시 생김 알림(B1)을 넣는 순간 바로 띄우면, 훔침 알림보다 먼저 뜰 수 있다. 또 스파이가 로켓 앞에 있다는 사실이 바로 드러난다.
- → 같은 지연을 넣는 순간부터 다시 센다. 넣기는 늘 훔친 뒤라 순서가 보장된다.

**문제 3 — 다시 생긴 상자가 순간적으로 닫힌다**
- `MaterialChest.Show`는 뚜껑 각도를 즉시 대입한다. 열려 있던 상자가 '탁' 하고 바로 닫혀 보인다.
- 알림만 있고 어느 상자인지 단서가 없으면, 다 열어 본 쿠키가 다시 맵을 돌아야 한다.
- → 열림 → 닫힘으로 바뀔 때만 뚜껑을 0.4초 동안 닫는 연출을 넣는다(근처에 있으면 보임). 알림 문장에는 위치를 넣지 않는다(맵 이름표 체계가 없음).

**문제 4 — 대기 괴물이 연 문을 방 속성 갱신이 도로 닫는다(M1 보강)**
- 문은 `OnRoomPropertiesUpdate`에서 `DoorStates` 표로 자기 상태를 다시 맞춘다. 표에 자기 ID가 없으면 '닫힘'이다.
- 맵에 있는 방장이 문 상태를 쓰거나 판 초기화로 표가 바뀌면, 대기실에서 혼자(또는 괴물끼리) 연 문이 갑자기 닫힌다.
- → 보관 중(`NetHold.IsHolding`)에는 `DoorStates` 갱신을 대기실 문에 적용하지 않는다. 대기실로 돌아오는 순간(`Start`의 `SyncFromRoom`) 다시 맞춰진다.

**문제 5 — `Mesh_0` 레이어를 옮기는 방법(§22.3 수정안 a)은 부작용이 넓다 → 방법을 바꾼다**
- 괴물 조준 `SphereCast`·시야 `Raycast`(`MonsterGrabKillTrigger`)와 `SnapToGround`는 `DefaultRaycastLayers`를 쓴다. 지금 `Mesh_0`(Default)를 맞힌다.
- 레이어를 옮기면 조준이 몸 표면 대신 캡슐만 맞히게 되어 잡기 판정이 미묘하게 바뀐다.
- → 레이어는 그대로 두고 **`Collider.excludeLayers`**(Unity 2022.2+, 물리 접촉만 거르고 레이캐스트 같은 검사는 그대로)를 쓴다.
  - TagManager·충돌 행렬을 고치지 않는다.
  - 칠하기(`Collider.Raycast`)·조준·시야 검사는 지금과 같다.
  - 트리거(`VoidKillZone`·`Cauldron`·`CauldronSplash`)는 모두 `GetComponentInParent`/`attachedRigidbody`로 루트 캡슐도 받으므로 영향이 없다.
- 확인 필요: 접촉 한쪽만 `excludeLayers`를 가져도 그 쌍이 걸러지는지 Play Mode 물리 시험으로 먼저 확인한다(M5 첫 단계). 안 되면 원래 방법(새 레이어)으로 돌아가고 위 검사 목록을 다시 본다.

**문제 6 — 들린 쿠키의 캡슐에서 Default 레이어까지 빼면 안 된다**
- 본인 화면에서는 내려놓는 순간 물리가 다시 켜진다(`Detach` → `isKinematic=false`).
- 그때 바닥(Default)과의 접촉까지 꺼져 있으면 바닥을 뚫고 떨어진다.
- → 들린 캡슐은 **Cookie·Monster 레이어만** 뺀다. 다른 쿠키의 `Mesh_0`(Default)는 문제 5에서 모두 꺼지므로 따로 뺄 필요가 없다.
- 되돌리는 시점:
  - 본인 화면: 내려놓는 즉시.
  - 남의 화면: 0.5초 뒤(지금 `RestoreCollisionDelay`와 같음). 내려놓은 위치 동기화가 도착하기 전 겹침으로 밀려나지 않게.

**문제 7 — 섞인 빌드 방지**
- 새 알림 종류(5)와 새 이벤트 코드(13)는 옛 빌드가 모르고 무시한다.
- 같은 방에 옛 빌드가 섞이면 문·알림이 어긋난다. → `LobbyController.GameVersion` "2" → "3".

**문제 8 — 처음 배치에서 상자가 모자랄 때도 바닥 높이를 맞추지 않는다**
- `Initialize`에서 일반 상자보다 재료가 많으면 `장치 위치 + 무작위 3 m`에 그대로 놓는다(`SnapToGround` 없음).
- 지금 인원표로는 일어나지 않지만(재료 최대 9 ≤ 일반 상자 15) B5와 같은 함수로 고친다.

**확인했지만 문제 없음**
- 훔치기는 `CompletedAt > 0`(완성)·`Prefilled`(처음부터 채워진 칸)·로켓에 안 맞는 재료를 거절한다 → A와 그대로 맞는다.
- 로켓 재료가 고정 칸에만 있는 경우(놀이공원 안전벨트·베이커리 기어 각 1개): 스파이가 훔쳐 로켓에 넣으면 다른 상자에 다시 생기므로 쿠키도 다시 구할 수 있다.
- 상태 형식(`EscapeState`)은 바뀌지 않는다(알림은 이벤트). `FormatVersion` 그대로.
- 기존 시험 `EscapeTests`(Plan 3곳)·`Request1011Tests`(PickRespawnChest)는 인자를 추가 선택값으로 두면 그대로 통과해야 한다.

## 22.6 상세 설계

### M1 — 대기실 문(요청 1)
파일: `Environment/InteractableDoor.cs`, `Core/NetEventCodes.cs`
- `NetEventCodes.LobbyDoorState = 13` 추가.
- `RequestState`:
  - 첫 분기 조건에 `|| NetHold.IsHolding` 추가 → 내 화면에서 바로 적용.
  - 보관 중이면 이어서 `RaiseEvent(LobbyDoorState, {DoorId, state}, Others, Reliable)`.
- `OnEvent`에 `LobbyDoorState` 처리 추가. 다음 조건을 모두 만족할 때만 `ApplyState(target, instant:false)`:
  - 나도 보관 중(`NetHold.IsHolding`).
  - 보낸 사람이 괴물(`RoomState.IsMonster(sender)`).
  - ID가 이 문.
  - 값이 범위 안.
- `OnRoomPropertiesUpdate`: 보관 중이면 무시(문제 4).
- 시험: 오프라인 흉내로는 "보관 중 → 로컬 적용 + 이벤트 내용"과 "보관 중 방 속성 무시"를 확인한다.

### M2 — 공장 원유 칸(Q2 a)
파일: `Assets/Maps/Source~/Scripts/escape_devices.py`, `Assets/09. Environment/Escape/Models/ESC_ChocolateFactory.fbx`

**모델 변경**
- 지붕의 원유 받침 두 개(`(±0.5, -0.05, 2.35)`)를 지운다.
- 보일러 앞쪽 양옆에 원유 받침 선반을 만든다(예: `(±1.08, -2.45, 1.25)`, 크기 `(0.3, 0.6, 0.16)`).
- `Slot_04`·`Slot_05`를 그 위로 옮긴다: `(+1.12, -2.45, 1.45)` / `(-1.12, -2.45, 1.45)`.

**위치 근거**
- 바퀴 `Slot_00~03`(y −1.9/−0.2, z 0.3)·기어 `Slot_06/07`(y −1.05, z 0.95)과 겹치지 않는다.
- 높이: 승강장(0.3 m)에서 약 1.3 m, 선로 쪽 바닥에서 약 1.6 m → E 조건(≤ 2.5 m) 안.
- 수평: 승강장 끝(x 1.6)에서 약 0.5 m.

**진행**
- 기존 방식(에디터에서 Blender 실행 스크립트)으로 FBX를 다시 내보낸다.
- Unity 다시 가져오기 뒤 씬의 `Loco` 아래 `Slot_04/05` 위치를 확인한다.
- 원유를 끼운 모습과 출발 연출(기차가 움직일 때 원유가 따라감)을 스크린샷으로 확인한다.
- 맵 5개 도달 검사를 다시 돌린다.

### M3 — 로켓 재료 보장(Q1 A + Q4 다)
파일: `03. SO/Escape/Recipes/Recipe_ChocolateFactory.asset`, `Editor/Escape/EscapeAssetsBuilder.cs`, `Escape/RecipePlanner.cs`, `Escape/EscapeAuthority.cs`

**M3-1 공장 데이터(Q4 다)**
- 에셋: 묶음 1(`CookieWheel`, 칸 2)의 `fixedRequired` 1 → 0.
  - `SerializedObject`로 바꾼다(에셋의 다른 값·참조는 그대로).
- 만드는 도구 `EscapeAssetsBuilder.cs:77`: `G(cookieWheel, 2, 1)` → `G(cookieWheel, 2, 0)`.
  - 메뉴 `Build Data Assets`를 다시 돌려도 되돌아가지 않게 한다.
- 결과(공장, 켜진 칸 5 = 최대 쿠키 수):

| 쿠키 | 필요 칸 | 나머지 켜진 칸(채워진 채 시작) |
|---|---|---|
| 3 | 마카롱바퀴(고정) + 원유 + 기어(로켓 몫) | 무작위 2 |
| 4 | 위 3 + 무작위 1 | 무작위 1 |
| 5 | 위 3 + 무작위 2 | 없음 |

- 무작위 후보는 남은 7자리: 마카롱바퀴 1, 쿠키바퀴 2, 원유 1, 기어 1.

**M3-2 `Plan` 인자**
- `Plan(recipe, required, rng, capacity = 0, IList<string[]> mustCover = null)`.
- 기존 호출(시험 3곳)은 `mustCover` 없이 그대로 동작한다. 지금과 같은 결과.

**M3-3 칸 모드 순서(`RecipePlanner.cs` 47~89행 자리)**
1. 지금처럼 묶음에서 `all`·`fixedSlots`·`freeSlots`를 만든다.
2. 로켓 몫 정하기 — `mustCover`의 로켓 칸마다 차례로(`used` 집합으로 한 칸을 두 로켓 칸이 나눠 쓰지 않게):
   - 필요로 정해진 칸(고정 + 이미 강제) 중 `used`에 없고 그 재료를 받는 칸이 있으면 그 칸을 `used`에 넣는다.
     - 놀이공원 안전벨트, 베이커리 기어가 이 경우다.
   - 없으면 `freeSlots` 중 그 재료를 받고 아직 강제가 아닌 자리 하나를 `rng`로 고른다. 그 자리를 강제(필요 + 켜짐) + `used`로 정한다.
   - 고를 자리가 없거나, 고정 + 강제가 `required`를 넘으면 그 로켓 칸은 건너뛰고 `Debug.LogWarning`을 남긴다.
     - 레시피 데이터 오류다. M6 시험이 모든 맵 × 인원에서 이 경고가 없음을 확인한다.
     - 다른 처리(고정 칸 강등·필요 수 늘리기)는 하지 않는다 — Q4 다.
3. 켜진 자리 = 고정 + 강제 + (`FillsCapacity`면) 나머지 자유 자리 중 무작위로 `capacity`까지. `FillsCapacity`가 아니면 모든 자리.
4. 남은 필요 수(`required − 고정 − 강제`)만큼 켜진 자유 자리 중 아직 필요가 아닌 칸에서 무작위로 고른다.
5. 결과 목록은 지금처럼 모델 자리 순서(`Anchor`)를 지킨다. `PlannedSlot` 모양은 바꾸지 않는다.

**M3-4 개수 모드**
- 필요 칸은 모든 색을 받는다. 그래서 `required ≥ 로켓 칸 수`이고 로켓 칸의 받는 색이 `CounterItems`와 겹치면 저절로 지켜진다.
- 아니면 경고만 남긴다. 지금 데이터는 필요 3 이상 ≥ 로켓 2.

**M3-5 `EscapeAuthority.Initialize`(57~60행)**
- 로켓 칸 목록(`recipe.RocketSlots`의 `accepts` → ID 배열)을 먼저 만들어 `Plan`에 넘긴다.
- 지금은 로켓 칸을 `Plan` 뒤 62~67행에서 만든다. 이 목록을 위로 올려 `s.RocketSlots` 만들기와 함께 쓴다(중복 계산 없음).
- 초기화 로그에 필요 칸 재료 목록을 덧붙인다(멀티 시험에서 바로 확인할 수 있게).

**M3-6 함께 확인할 것**
- 놀이공원·베이커리: 3쿠키 판은 늘 빨간 버튼 + 안전벨트/기어 + 배터리가 된다. A의 당연한 결과다.
- 공장 바퀴 모습: 켜지지 않은 칸 자리에는 부품이 보이지 않는다(`EscapeDevice.EnsureSlots` — 받침만). 지금도 바퀴 자리 2곳이 비는 판이 있다.
  - 바퀴 고정이 하나로 줄면 바퀴가 1~3개만 보이는 판이 생긴다(지금은 2~4개).
  - 기능 문제는 아니다. 출발 연출 스크린샷으로 어색한지 확인해 보고만 한다.
- `GameVersion` 3(문제 7)으로 옛 빌드(쿠키바퀴 고정 1)와 섞이지 않는다. 배치는 방장만 하고 결과를 방 상태로 보내므로 데이터 차이로 어긋날 일은 없다.

### M4 — 다시 생김 알림(B1) + 바닥 맞춤(B5, 문제 8)
파일: `Escape/EscapeNet.cs`, `Escape/EscapeAuthority.cs`, `Escape/EscapeHud.cs`, `Escape/StolenNotice.cs`, `Escape/EscapeTextsSO.cs` + 에셋, `Escape/MaterialChest.cs`, `Escape/EscapeManager.cs`

**알림 보내기**
- `EscapeNoticeKind.Respawned = 5` 추가.
- `RespawnInEmptyChest`가 끝나면 `AnnounceRespawn(item, onGround)`를 부른다.
  - 내용 `{kind, itemId, item, showAt, onGround}`.
  - 받는 사람은 괴물이 아닌 사람 — `AnnounceStolen`과 같다.
  - `showAt = 지금 + StealNoticeDelaySeconds`(문제 2).

**알림 받기**
- `EscapeHud`가 받아서 대기 목록에 넣는다.
  - `StolenNotice`에 `Kind`(훔침/다시 생김)와 `OnGround`를 더한다.
  - `Decide`는 그대로 쓴다(그 사이 장치에 다시 끼워졌으면 취소).

**문장(`EscapeTextsSO` 새 필드 4개)**
- 값은 에셋에 `\uXXXX`로 넣는다. 코드에는 한글을 쓰지 않는다.
- 받침에 따라 고르는 것은 `KoreanText.HasFinalConsonant`.

| 필드 | 문장 |
|---|---|
| `respawnedInChestWithFinal` | 스파이가 로켓에 쓴 {0}이 다른 상자에 다시 생겼습니다 |
| `respawnedInChestNoFinal` | 스파이가 로켓에 쓴 {0}가 다른 상자에 다시 생겼습니다 |
| `respawnedOnGroundWithFinal` | 스파이가 로켓에 쓴 {0}이 탈출 장치 옆에 떨어졌습니다 |
| `respawnedOnGroundNoFinal` | 스파이가 로켓에 쓴 {0}가 탈출 장치 옆에 떨어졌습니다 |

**상자 연출(문제 3)**
- `MaterialChest.Show`에서 이전 표시가 '열림'이고 새 값이 '닫힘'이면 뚜껑을 0.4초 동안 닫는다.
- 처음 표시·나타남은 지금처럼 즉시 맞춘다.

**바닥 맞춤(B5)**
- `EscapeManager.DeviceDropPoint(int roll)`을 새로 만든다.
  - 이번 판에 쓰는 장치 칸 자리 중 하나를 고른다.
  - 그 수평 위치를 장치 중심에서 바깥쪽으로 0.8 m 민다.
  - `SnapToGround`로 바닥 높이를 맞춘다.
  - 칸 자리는 M2 뒤 모두 닿는 곳이라, 그 옆 바닥도 닿는다.
- 쓰는 곳:
  - `RespawnInEmptyChest`의 바닥 분기.
  - `Initialize`에서 상자가 모자랄 때(문제 8).

### M5 — 들린 쿠키 충돌(Q3)
파일: `Unit/HideOrSeekPlayer.cs`, `Unit/CarriedBodyPresenter.cs`

**0단계 — 먼저 확인**
- Play Mode 물리 시험: 움직이는 캡슐(Rigidbody)이 `excludeLayers = 모두`인 키네마틱 MeshCollider와 키네마틱 캡슐을 지나가는지 본다.
- 실패하면 문제 5의 대안(새 레이어)으로 바꾸고 계획을 다시 보고한다.

**`Mesh_0`(모든 쿠키, 늘)**
- `HideOrSeekPlayer`의 기존 `IgnoreCollision` 자리에서 `bodyMeshCollider.excludeLayers = ~0`.
- 칠하기용 표면이라 물리 접촉이 필요 없다.

**들린 동안(모든 화면)**
- `CarriedBodyPresenter.LateUpdate`가 이미 매 프레임 모든 화면에서 `CurrentCarrierViewId`를 본다.
- 값이 −1 ↔ ≥0으로 바뀔 때 루트 캡슐의 `excludeLayers`를 바꾼다.
  - 들림: `excludeLayers = Cookie | Monster`.
  - 풀림: 본인 화면은 즉시, 남의 화면은 0.5초 뒤 원래 값으로.
  - 그 사이 다시 들리면 되돌리기를 취소한다.
- 들린 동안 새로 합류한 괴물: 접촉을 거르는 쪽이 들린 쿠키의 캡슐이라 따로 처리할 것이 없다.
- 기존 B–C `SetCollisionIgnored`는 그대로 둔다(드는 쪽 내려놓기 타이밍 로직이 기대고 있음).

**영향 없음**
- 쿠키 들기 `OverlapSphere`(Cookie 마스크)·괴물 조준·대시 정지 검사는 모두 검사(쿼리)라 들린 쿠키를 지금처럼 찾는다.
- 괴물이 들린 쿠키를 잡는 것도 지금과 같다.

## 22.7 재발 방지(시험)

**EditMode**
- `RecipePlanner`
  - 맵 5개 × 쿠키 3~5 × 1,000 시드에서 로켓 칸마다 그 재료를 받는 필요 칸이 따로 하나씩 있다.
  - 필요 수 = 쿠키 수, 고정 칸은 모두 필요(Q4 다 — 고정 규칙 그대로).
  - 로켓 몫 경고가 한 번도 나오지 않는다(`LogAssert.NoUnexpectedReceived`).
  - 공장 3쿠키는 늘 마카롱바퀴·원유·기어.
  - 공장 데이터: 쿠키바퀴 `fixedRequired == 0`(에셋과 만드는 도구 둘 다).
  - 기존 3개 시험은 그대로 통과(`FixedAnchors`가 에셋에서 읽으므로 바뀐 고정 수를 따른다).
- `DeviceDropPoint`/바닥 분기: 빈 상자가 없을 때 바닥 위치가 장치 칸 옆이고, 높이가 바닥에 맞는다(씬 사용).
- `StolenNotice` 다시 생김 종류: 대기 → 표시, 장치에 다시 끼우면 취소.
- `EscapeReachabilityTests`(새): 이번 전수 검사를 시험으로 옮긴다.
  - 맵 5개의 모든 장치 칸·상자 자리가 걸어 다니는 바닥에서 E 조건(수평 범위·높이 ≤ 2.5 m) 안에 있다.
  - 인원 4~8명 배치에서 로켓 재료가 처음부터 불가능한 판이 0%다.
- 문: 보관 중 로컬 적용·방 속성 무시.

**Play Mode(오프라인)**
- 접촉 거르기 물리 시험(M5 0단계).
- 더미 셋으로 B가 C를 든 옆을 A가 지나간다.
- 공장에서 원유를 새 자리에 끼운다.
- 스파이로 로켓에 넣으면 지연 뒤 알림이 뜨고 상자 뚜껑이 닫힌다.

**전체 시험**: 전체 EditMode 시험 통과. Console에 Exception·Warning 없음.

## 22.8 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| M0 | 결정 Q1~Q3 ✅ · B1·B5 ✅ · Q4 다 ✅ | ✅ 2026-10-12 |
| M1 | 대기실 문: 보관 중 로컬 적용 + `LobbyDoorState` + 방 속성 무시 | ✅ 2026-10-12 |
| M2 | 공장 원유 주입구 모델 이동·FBX 다시 내보내기·도달 검사 | ✅ 2026-10-12 |
| M3 | 공장 데이터(쿠키바퀴 고정 0) + 로켓 재료 보장(`RecipePlanner` + `Initialize`) | ✅ 2026-10-12 |
| M4 | 다시 생김 알림·뚜껑 닫힘 연출·바닥 맞춤 | ✅ 2026-10-12 |
| M5 | `Mesh_0` 접촉 끄기 + 들린 쿠키 접촉 끄기(모든 화면) | ✅ 2026-10-12 |
| M6 | 시험(§22.7)·Play Mode 확인·`GameVersion` 3·문서 | ✅ 2026-10-12 |
| M7 | 멀티 확인(사용자, 8명): 대기실 문, 공장 원유, 로켓 재료·알림, 들고 지나가기 | ⬜ |

- 코드 반영·컴파일은 **사용자 에디터가 Play Mode(멀티)가 아닐 때만** 한다. 컴파일하면 PUN 연결이 끊긴다.

## 22.9 결과 기록 ✅ 2026-10-12

**바뀐 파일**

| 단계 | 파일 | 내용 |
|---|---|---|
| M1 | `Environment/InteractableDoor.cs`, `Core/NetEventCodes.cs` | 보관 중(`NetHold.IsHolding`)이면 내 화면에서 바로 열고 닫고 `LobbyDoorState`(13)를 다른 사람에게 보냄. 받는 쪽은 자기도 보관 중 + 보낸 사람이 괴물 + 값이 맞을 때만 적용. 보관 중에는 `DoorStates` 갱신 무시 |
| M2 | `Source~/Scripts/escape_devices.py`, `ESC_ChocolateFactory.fbx` | 지붕 원유 받침 삭제. 보일러 앞쪽 양옆 받침 `(±1.1, −2.1, 1.05)`. `Slot_04/05` → `(±1.2, −2.1, 1.5)`. 씬 실측: 원유 칸이 바닥에서 1.41 m(승강장 쪽)·1.64 m(선로 쪽) |
| M3 | `Recipe_ChocolateFactory.asset`, `EscapeAssetsBuilder.cs`, `RecipePlanner.cs`, `EscapeAuthority.cs` | 쿠키바퀴 고정 1 → 0(에셋·만드는 도구). `Plan(…, mustCover)`: 로켓 칸마다 필요 칸 하나를 로켓 몫으로(고정 칸 우선, 없으면 그 재료 자리 중 무작위). 초기화 로그에 `needs=` 추가 |
| M4 | `EscapeNet.cs`, `EscapeAuthority.cs`, `EscapeHud.cs`, `StolenNotice.cs`, `EscapeTextsSO.cs` + `Resources/Escape/EscapeTexts.asset`, `MaterialChest.cs`, `EscapeManager.cs`, `EscapeDevice.cs` | `EscapeNoticeKind.Respawned = 5`. 넣은 순간 + `StealNoticeDelaySeconds` 뒤에 괴물이 아닌 사람에게 알림. 문장 4개는 SO에 한국어로. 다시 닫히는 상자는 뚜껑 0.4초 닫힘 + 먼지. `EscapeManager.DeviceDropPoint`: 칸 자리에서 바깥으로 0.8 m씩 나가며 그 자리 둘레 5 m 바닥 높이(중앙값 ±0.6 m)에 닿는 첫 곳 → `SnapToGround`. 로켓 재생성 바닥 분기와 처음 배치 넘침에 사용. 안 쓰게 된 `EscapeVectorExtensions.WithY` 삭제 |
| M5 | `Unit/HideOrSeekPlayer.cs`, `Unit/CarriedBodyPresenter.cs` | `Mesh_0.excludeLayers = ~0`(접촉만 끔, 칠하기·조준 검사는 그대로). 들린 동안 루트 캡슐 `excludeLayers = Cookie | Monster`(모든 화면). 되돌리기는 본인 즉시, 남의 화면 0.5초 뒤 |
| M6 | `Lobby/LobbyController.cs`, `Editor/Tests/EscapeReachabilityTests.cs`(새, 17개), `Editor/Tests/EscapeTests.cs`(+1) | `GameVersion` "3" |

**검증**
- 컴파일 오류 없음. 전체 EditMode 시험 **306/306 통과**.
- 새 시험 `EscapeReachabilityTests`:
  - 맵 5개의 모든 장치 칸 자리·상자 자리가 걸을 수 있는 바닥에서 E 조건 안.
  - 장치 옆 바닥 자리가 바닥 높이이고 장치 곁.
  - 쿠키 3~5 × 1,000 시드에서 로켓 칸마다 따로 필요 칸이 있고, 필요 수 = 쿠키 수, 고정 칸 유지, 경고 없음.
  - 공장 3쿠키 = 마카롱바퀴·원유·기어.
  - 로켓 몫 없는 호출은 예전과 같은 결과.
- 시뮬레이션(실제 `Plan`, 맵 5 × 쿠키 3~5 × 1,000판): **로켓 재료가 빠지는 판 0**(예전: 공장 5명 100%·6~7명 72%·8명 40%, 놀이공원·베이커리 5명 49%·6~7명 20%·8명 5%). 3쿠키 구성은 공장 마카롱바퀴+원유+기어, 놀이공원 빨간 버튼+안전벨트+배터리, 베이커리 빨간 버튼+기어+배터리.
- **물리 실험**(에디터 물리 시뮬레이션): 움직이는 캡슐이 `excludeLayers`를 가진 키네마틱 캡슐·볼록하지 않은 MeshCollider를 지나감. 제외가 없으면 막힘. 바닥은 그대로 밟음.

**Play Mode(오프라인)**
- 공장
  - 선로 쪽 바닥에 서서 원유를 들면 E 대상이 장치(새 `Slot_05`)로 잡히고 끼워짐. 받침 위 원유 병 스크린샷 확인.
  - 승강장 쪽 `Slot_04`는 이번 판에 켜지지 않아 도달 시험으로 확인.
- 스파이 로켓 넣기
  - 빈 상자가 없을 때: 원유가 장치 칸 옆 바닥(높이 0, 칸에서 0.22 m)에 놓임. 5초 뒤 "스파이가 로켓에 쓴 초콜릿 원유가 탈출 장치 옆에 떨어졌습니다".
  - 열린 빈 상자가 있을 때: 기어가 그 상자에 들어감 + 상자 닫힘. 넣은 프레임에 뚜껑 닫힘 연출 시작, 잠시 뒤 완전히 닫힘. 5초 뒤 "스파이가 로켓에 쓴 기어가 다른 상자에 다시 생겼습니다".
- 들기(놀이공원)
  - 들린 C의 캡슐 제외 = 1536(Cookie+Monster), 모든 `Mesh_0` = 전부 제외.
  - 드는 쪽 B에서 0.9 m 떨어진, 들린 몸만 지나는 경로로 쿠키 레이어 시험 캡슐을 보냄: **통과(1.98 m 지나감)**. 같은 경로에서 제외를 지우면 0.65 m 앞에서 막힘.
  - 내려놓으면 제외가 원래(0)로 돌아오고, 바닥 위에 섬(y 0.46).
- 대기실 문
  - 보관 중 E → 내 화면에서 바로 열림. 맵 방장이 `DoorStates`를 써도 그대로.
  - 함께 기다리는 괴물(99)의 '닫힘' 이벤트 → 닫힘. 괴물이 아닌 사람(55)·잘못된 값·보관 중이 아닐 때 → 무시.
- Console:
  - 오류·경고 없음. 시험 중 순간이동으로 생긴 `[NetGuard]` 경고는 예외.
  - 혼자 하는 오프라인 방(필요 칸 1)은 로켓 몫을 지킬 수 없다. 이 경우는 경고가 아니라 일반 로그로 남긴다(레시피 데이터 오류만 경고).

**남은 것 / 알아 둘 것**
- M7 멀티 확인(사용자, 8명): 대기실 문(괴물 둘), 공장 원유, 로켓 재료·알림, 들고 지나가기. 방장 로그 `Initialized … needs=`로 필요 재료 확인 가능.
- 빌드 버전이 "3"으로 바뀌어 옛 빌드와는 같은 방에 들어가지 않는다. **모든 PC가 새로 빌드해야 한다.**
- 원유 칸만 다시 내보냄(`ONLY ESC_ChocolateFactory`). 그래서 확인용 `TagOfChaos_Escape.blend`는 저장되지 않았다(이전 방식과 같음, FBX가 기준).
- 공장 바퀴는 판에 따라 1~3개만 보인다(켜지지 않은 바퀴 자리는 받침만). 기능 문제는 아님.


# 23. 2026-10-13 마녀 연출 다시 짜기 — 로켓 탈출(타임어택)·쿠키 모두 탈출(처단)·멀리서 걸어오는 마녀·내리칠 때 맵 박살 (단계 X0~X9)

- 작성: 2026-10-13 · 상태: **✅ X0~X8 구현·검증 완료(2026-10-13), X9 멀티 확인 대기** — 결과 §23.9

## 23.1 요청

**A. 스파이가 로켓으로 탈출(쿠키가 남음 → 타임어택)**
1. 로켓 시점 3초.
2. 마녀 얼굴 클로즈업 3초(괴물·스파이·쿠키 모두).
3. 마녀가 2초 동안 뒤돌아보는 동작.
4. 3초에 걸쳐 각자 시점으로 돌아온다.
5. 타임어택 동안 마녀가 점점 맵 쪽으로 걸어온다.
6. 시간이 다 되면 카메라가 마녀 쪽으로 바뀌고, 마녀가 주먹으로 내리친다. 맵 구조물·쿠키·괴물이 박살 나며 끝난다.

**B. 쿠키가 모두 탈출하고 스파이만 남음(처단)**
1. 괴물·스파이·탈출한 쿠키 모두 탈출구 시점 3초.
2. 마녀 얼굴 클로즈업 3초.
3. 마녀가 10초 만에 맵 쪽으로 걸어와 괴물과 스파이를 내리친다. 이 과정이 모두 화면에 담긴다.
4. 게임 종료.

**C. 배경**
- 지금은 Ground가 다닐 수 있는 경계이고, 그 밖 Background는 갈 수 없다.
- 마녀가 멀리서 걸어오는 느낌이 나도록 Background를 넓힌다.

## 23.2 지금 코드(읽은 결과)

**시각표(`Escape/WitchTimeline.cs`)**
- 로켓: 발사 + `RocketShotSeconds`(7초)에 마녀 등장(`WitchAppearAt`). 처음 2초(`LeadInSeconds`)는 카메라가 로켓 쪽으로 옮겨 가는 시간.
- 처단: 쿠키 탈것 출발 + 맵별 출발 연출 시간에 등장. 출발 연출 시간(실측): 캔디숲 7.0·진저 2.8·공장 7.5·놀이공원 7.0·베이커리 3.4초.
- 타임어택 끝 = 등장 + 클로즈업 7초(`WitchRevealCamera.TotalSeconds`) + 방 설정 타임어택 시간(기본 1분).
- 처단 내리침 = 등장 + 3 + 1 + 1.5초(`PurgeStrikeAt`).

**카메라(`Camera/WitchRevealCamera.cs`, 실행 순서 1000 — 다른 카메라 다음)**
- 앞 샷(로켓·탈것) 2초 이동 → 0~3초 얼굴로 이동 → 1초 정지 → 3초 복귀.
- 처단은 복귀 대신 내리침 장면(`StrikePose`, 옆 45° 위)에 머문다.
- **보는 사람(`WitchTimeline.Watches`)**: 타임어택은 모두, 처단은 스파이·괴물만(탈출한 쿠키 제외).
- **타임어택 끝의 내리침은 카메라가 바뀌지 않는다**(각자 시점 + 흔들림만).

**마녀(`Escape/WitchPresenter.cs`)**
- 프리팹 `WITCH_Scarecrow`, 키 90 m, 동작은 **Idle·Rise(3초)·Strike(3.4초, 0.95초에 주먹이 닿음)** 3개뿐.
- 위치는 맵마다 `WITCH_Anchor`에 고정. 실측: 맵 중심에서 155 m, 모두 +Z 방향을 봄.
- 타임어택 동안 등 → 앞모습으로 **몸 전체를 아주 천천히(타임어택 전체에 걸쳐) 돌린다**. 걷는 동작·이동은 없다.
- 동작은 Blender 스크립트 `witch_rig/anim.py`(뼈대 포즈를 코드로 만드는 방식). 리그에 다리(Thigh/Shin/Foot)·몸통·머리 뼈가 있어 **걷기·돌아보기 동작을 같은 방식으로 추가할 수 있다**.

**죽음 처리**
- 방장이 주먹이 닿는 순간(`StrikeImpactSeconds`) `DeathCause=Witch`를 쓴다(`GameRuleController.WriteWitchDeaths`).
- 괴물: `MonsterEscapeState`가 렌더러를 끄기만 한다(즉시 사라짐).
- 쿠키: `CookieLifeStatePresenter.ApplyBroken`이 숨긴다. 가루(`SpawnCrumbs`)는 괴물 처형 때만 터진다.
- 맵 구조물은 아무 변화가 없다.
- 결과는 내리친 뒤 2.5초(`EscapeRules.WitchSlamSeconds`).
- `WitchPresenter.Impacted` 이벤트는 있지만 구독하는 곳이 없다.

**맵(5개 씬 실측)**

| 맵 | 다닐 수 있는 땅(`Ground`, 경계벽) | 배경(`Background`) | 마녀 위치 | 안개(지수) |
|---|---|---|---|---|
| 캔디숲 | ±71 m | ±132 m(나무 51개 + `Terrain_Decor`) | (−110, 0, −110) | 0.018 |
| 진저브레드 | ±71 | ±132(33개) | (−91, 0, 126) | 0.016 |
| 초콜릿 공장 | ±71 | **±325**(통메시 1개) | (−141, 0, 65) | 0.022 |
| 놀이공원 | ±71 | ±132(38개) | (−144, 0, −57) | 0.020 |
| 베이커리 | ±71 | ±132 | (90, 0, 126) | 0.016 |

- 카메라 시야 거리 1000 m.
- **안개가 진해서 멀리 있으면 거의 안 보인다**: 지수 안개 0.018이면 155 m에서 보이는 정도 약 6%, 450 m에서는 0%.
  → 멀리서 걸어오는 마녀를 보이게 하려면 안개를 조절해야 한다(Q5).

## 23.3 바꿀 시각표(요청 그대로, 시각 0 = 로켓 발사 / 탈것 출발)

**A. 타임어택(로켓)** — Q1 결정 반영

| 구간 | 시간 | 화면(모두) | 마녀 |
|---|---|---|---|
| 로켓 샷 | 0~3초 | 로켓 쪽으로 옮겨 가 날아오르는 로켓을 봄(조작 멈춤) | 없음 |
| 등장 | 3~6초 | 마녀 **전신**이 보이는 자리(맵 쪽, 등을 보는 자리)로 3초 이동 | 시작 지점(450 m)에 **맵을 등진 채** 서서히 나타나며 일어섬(Rise) |
| 돌아봄 | 6~8초 | 전신 자리에 멈춰 **돌아서는 모습 전체**를 봄 | **2초 동안 뒤돌아섬(새 동작 TurnBack)** — 끝나면 얼굴이 맵(카메라)을 향함 |
| 얼굴 | 8~10초 | **얼굴 클로즈업 2초**(전신 자리 → 얼굴 앞으로 다가가 머묾) | 서 있음 |
| 복귀 | 10~13초 | 각자 시점으로 3초 | 서 있음 |
| 타임어택 | 13초 ~ 끝 | 각자 플레이 | **걸어서 맵 쪽으로(새 동작 Walk)**. 걷는 속도 = 남은 거리 ÷ 타임어택 시간(방 설정이 바뀌면 속도도 바뀜) |
| 내리침 샷 | 끝 −1.5초 ~ | 마녀 어깨 너머(Q2 a)로 1.5초 이동(조작 멈춤) | **Ground 경계에 닿아** 멈춤(Q6) |
| 내리침 | 끝 | 장면 유지 | Strike → 0.95초에 주먹이 닿음 → **맵·쿠키·괴물 박살** |
| 결과 | 내리침 + 5초(Q7) | 결과 화면 | — |

- 타임어택 끝 = 등장 + 10초(등장 3 + 돌아봄 2 + 얼굴 2 + 복귀 3) + 방 설정 타임어택 시간.
- 조작이 멈추는 연출 시간만큼 지금처럼 더 준다(지금은 7초).
- 얼굴 2초 안의 나눔(다가감 1초 + 머묾 1초)은 Play Mode에서 보고 맞춘다.

**B. 처단(쿠키 모두 탈출, 스파이 남음)**

| 구간 | 시간 | 화면(**모두 — 탈출한 쿠키 포함**) | 마녀 |
|---|---|---|---|
| 탈출구 샷 | 0~3초 | 탈출구(떠나는 탈것) | 없음 |
| 클로즈업 | 3~6초 | 얼굴로 이동 | 시작 지점에 나타남 + 일어섬. 처음부터 맵을 봄 |
| 다가옴 | 6~16초 | 맵 가장자리 낮은 곳에서 다가오는 마녀를 올려다봄(Q3 a) | **10초 동안 걸어 Ground 경계에 닿음**(Q6) |
| 내리침 | 16초~ | 어깨 너머 장면(Q2 a, 도착 1.5초 전부터 옮겨 감) | Strike → 괴물·스파이·맵 박살 |
| 결과 | 내리침 + 5초(Q7) | 결과 화면 | — |

- 처단 시작 = 출발 + **3초**(지금은 맵별 출발 연출 시간 2.8~7.5초). 탈것이 떠나는 연출은 뒤에서 계속된다.
- 처단 내리침 = 등장 + 3 + 10초.

## 23.4 결정(2026-10-13)

| # | 질문 | 결정 | 사용자 답(계획서에 직접 적음) |
|---|---|---|---|
| Q1 | 뒤돌아보는 장면 | **맵을 등지고 나타남 → 전신 2초 동안 돌아섬 → 얼굴 2초 클로즈업 → 3초 복귀** | "마녀는 맵을 등지고 나타나고, 카메라는 마녀가 뒤돌아보는 전체 모습을 2초간 보여준 후, 다 뒤돌아 봤으면, 마녀의 얼굴을 2초간 클로즈업 하는 연출을 보여준 후, 다시 각자의 시점으로 3초간 돌아간다." |
| Q2 | 타임어택 끝 "마녀 시점" | **a** 마녀 어깨 너머(뒤·위)에서 맵을 내려다봄 | "a로 간다." |
| Q3 | 처단 10초 동안 카메라 | **a** 맵 가장자리 낮은 곳에서 올려다봄 → 도착 1.5초 전 어깨 너머로 | "a로 한다." |
| Q4 | 박살 범위 | **a** 맵 전체 충격파. **맵을 바꿔도 그대로 동작하는 일반 규칙**(이름 목록이 아니라 Ground 범위로 고름 — X7) | "a로 간다. 맵이 바뀌더라도 박살이 나는 형식으로 가져갔으면 좋겠음. 후에 맵을 교체예정임" |
| Q5 | 안개 | **a** 등장 때 3초에 걸쳐 옅게 | "a방안으로 간다." |
| Q6 | 내리칠 자리 | **마녀가 맵 오브젝트 `Ground`의 사각형 경계(변 또는 모서리)에 닿는 순간 내리치기 시작**. 시작 거리는 맵 중심에서 450 m | "맵 오브젝트 Ground 모서리 또는 Ground의 사각형 변 에 닿으면 그때부터 시작을 한다." |
| Q7 | 내리친 뒤 결과까지 | **5초** | "5초로 한다." |
| — | 걷는 속도 | **고정 속도 없음**: 걷는 거리 ÷ 걷는 시간(타임어택은 방 설정 시간에 따라, 처단은 10초). 걷기 동작 재생 속도도 함께 맞춘다 | "걷는 속도는 시간초에 따라 바뀌게 된다. (이는 게임 방향성에 따라 시간초가 변화 할 수 있기 때문이다.)" |

**Q6 해석 — 내리칠 자리 계산(맵을 바꿔도 동작)**
- 맵 씬의 `Ground` 오브젝트(지금은 `Map/Ground`, 걷는 바닥 + 경계벽 4개) 렌더러·콜라이더 범위로 수평 사각형을 구한다. 지금 맵 5개 모두 ±71 m.
- 마녀가 걷는 선: 시작 지점(맵 중심 → `WITCH_Anchor` 방향 450 m)에서 맵 중심을 향한다.
- 이 선이 사각형에 닿는 점을 구한다. 변이든 모서리든 같은 계산(선분-사각형 교차).
- 마녀 **발끝**(몸 앞쪽 반지름)이 그 점에 닿는 위치가 걷기 끝 = 내리칠 자리다.
- 주먹은 앞쪽 약 0.5 × 키(45 m)에 떨어지므로 맵 안쪽을 친다.
- `Ground`가 없는 맵: 경고 로그 + 지금 앵커 위치(155 m)를 쓰고, 시험(X8)이 실패로 알려 준다.

## 23.5 상세 설계

### X1 — 시각표(순수 계산) `Escape/WitchTimeline.cs`
- 새 상수:
  - `LeadShotSeconds = 3`(로켓·탈출구 샷)
  - `RevealSeconds = 3`(등장 — 전신 자리로 / 처단은 얼굴로)
  - `TurnSeconds = 2`(타임어택만, 전신)
  - `FaceSeconds = 2`(타임어택만, 얼굴 클로즈업)
  - `ReturnSeconds = 3`
  - `PurgeWalkSeconds = 10`
  - `StrikeShotMoveSeconds = 1.5`
  - `ResultAfterStrikeSeconds = 5`(Q7)
- 바꿀 계산:
  - `RocketAppearAt = 발사 + 3`
  - `PurgeAppearAt = 출발 + 3`(맵별 출발 연출 시간을 쓰지 않음 — 호출부 `EscapeAuthority.TryStartPurge` 인자 정리)
  - `TimeAttackEnd = 등장 + 3 + 2 + 2 + 3 + 타임어택`
  - `PurgeStrikeAt = 등장 + 3 + 10`
- 새 계산:
  - `WalkWindow(mode, appearAt, end)` → 걷기 시작·끝 시각. 타임어택 = 복귀가 끝난 때(등장 + 10초) ~ `TimeAttackEnd`. 처단 = 등장 + 3초 ~ `PurgeStrikeAt`.
  - 걷는 속도는 따로 두지 않는다: 위치 = 시작 + (끝 − 시작) × 진행률. 걷는 시간이 바뀌면(방 설정) 속도가 저절로 바뀐다.
  - `WalkProgress(now)` → 0~1(부드럽게 출발·도착).
  - `WitchPosition(start, strike, progress)` → 위치.
  - `StrikeShotStart(mode)` → 내리침 장면으로 옮겨 가기 시작하는 시각.
- `Watches(mode, …)`: **처단도 모두**(탈출한 쿠키 포함, 요청 B).
- 모두 공통 시계(`PhotonNetwork.Time`)와 방 속성(`WitchAppearAt`·`TimeAttackEndTime`)만 쓴다.
  - 모든 화면이 같고, 늦게 들어온 사람·방장이 바뀐 경우도 맞다(지금 구조 유지).

### X2 — 방장 판정 `EscapeAuthority.cs`, `GameRuleController.cs`, `EscapeRules.cs`
- 로켓 발사 시 `TimeAttackEndTime`을 새 계산으로 쓴다. `PurgeAppearAt`을 출발 + 3으로 바꾼다.
- `EscapeRules.WitchSlamSeconds` 2.5 → 5초(Q7).
- 처단·타임어택 모두 내리치는 시각 판정은 지금 구조 그대로(`StrikeWitch` → `WitchStrike`·`WitchStrikeAt`).
- 기존 시험(`EscapeTests`·`Request1011Tests`의 시각표·처단 시험)은 새 값으로 고친다.

### X3 — 마녀 동작 2개 추가(Blender) `witch_rig/anim.py` → `WITCH_Scarecrow.fbx` → `Editor/Escape/WitchModelSetup.cs`
- **Walk**(반복, 2.4초 한 주기): 다리(Thigh/Shin/Foot) 번갈아 들기, 엉덩이 오르내림, 치마·팔·모자 흔들림. 팔은 허수아비처럼 벌린 채 흔든다.
  - 제자리 걷기 동작이다. 이동은 코드가 하고, 걷는 속도에 맞춰 재생 속도를 맞춘다.
- **TurnBack**(2초): 등진 자세에서 고개 → 가슴 → 엉덩이 순서로 돌며 발을 두 번 옮겨 딛는다.
  - 몸 전체 180° 회전은 코드가 같은 2초에 맞춰 돌린다. 뼈대 동작은 비틀림·발 디딤만 담는다.
- 기존 방식 그대로 만든다: `anim.py` → `export.py` → Unity `WitchModelSetup`(Clips에 Walk·TurnBack 추가).
  - 애니메이터 상태 추가: `Walk`(Bool `Walking`), `TurnBack`(Trigger). 전이: Rise → Idle → TurnBack → Idle ↔ Walk → Strike.
- 확인: 동작별 스크린샷(지금 `r_*` 사진처럼), 주먹이 닿는 시각(0.95초)은 그대로.

### X4 — 마녀 표시 `Escape/WitchPresenter.cs`
- **위치**
  - `WITCH_Anchor`는 방향만 쓴다(맵 중심 → 앵커). 시작 지점 = 중심에서 450 m.
  - 내리칠 자리 = §23.4 Q6 해석(`Ground` 사각형에 발끝이 닿는 점). 새 순수 함수 `WitchPath.StrikePoint(groundRect, start, center, footReach)`로 구한다.
  - 사각형은 씬이 열릴 때 한 번 `Ground`에서 구해 둔다. 모든 화면이 같은 씬이라 같은 값이다.
  - 매 프레임 `WalkProgress`로 위치를 정한다(공통 시계).
- **방향**
  - 타임어택: 맵을 등진 채 나타남 → 6~8초 `TurnBack`과 함께 180° 돌아섬 → 8~13초 서 있음 → 맵을 향한 채 걸음.
  - 처단: 처음부터 맵을 향함.
  - 지금의 "타임어택 내내 천천히 돌기"는 없앤다.
- **동작**
  - 걷는 동안 `Walking = true`, `animator.speed = 걷는 속도 ÷ (한 걸음 길이 ÷ 주기)`. 1분/10초 모두 발이 미끄러지지 않게 한다.
  - 도착하면 Idle. 내리침은 지금처럼 `WitchStrike`로 Strike.
- **발걸음**
  - 발이 땅에 닿는 순간(Walk 주기의 두 시점)마다 쿵 소리(새 `SoundId.WitchStep`, 거리에 따라 작게).
  - 가까워질수록 커지는 카메라 흔들림.
- `FacePoint`·`FaceForward`는 움직이는 마녀를 따라간다. 카메라는 그대로 쓴다.
- **안개(Q5 a)**: 새 `Escape/WitchFog.cs`(맵 씬 `EscapeSetup`에 붙음). 등장 시각부터 3초 동안 `RenderSettings.fogDensity`를 원래 값 → 0.003으로 바꾼다. 씬을 떠나면 원래 씬 설정으로 돌아간다.

### X5 — 카메라 `Camera/WitchRevealCamera.cs`
구간 판단을 시각표(X1) 한 곳에서 받아 아래 단계로 정리한다(지금의 bool 여러 개 조합 대신 `WitchShot` 단계 하나).

| 단계 | 타임어택 | 처단 |
|---|---|---|
| `Lead` | 0~3초 로켓(2초 이동 후 따라 봄) | 0~3초 탈출구(떠나는 탈것) |
| `Reveal` | 3초 동안 **전신 자리**로: 맵 쪽에서 마녀 몸 전체(발~모자)가 화면에 들어오는 거리 | 3초 동안 얼굴로 |
| `Turn` | 2초 전신 자리에 멈춰 돌아서는 모습 전체 | — |
| `Face` | 2초: 전신 자리 → 얼굴 앞으로 다가가 머묾 | — |
| `Return` | 3초 동안 각자 시점으로 | — |
| `Approach` | — | 10초: 맵 가장자리(마녀가 닿을 `Ground` 경계 쪽) 낮은 자리에서 다가오는 마녀를 올려다봄(Q3 a) |
| `Strike` | 끝 1.5초 전부터 어깨 너머(Q2 a), 결과까지 | 도착 1.5초 전부터 어깨 너머, 결과까지 |

- 새 장면 자리: `FullBodyPose(발·방향·키)` — 전신이 화면 세로의 약 80%가 되는 거리, 맵 쪽 약간 아래에서 올려다봄. 마녀가 돌아서도 카메라는 움직이지 않는다(돌아서는 동안 등 → 옆모습 → 얼굴이 차례로 보임).
- 각 장면 자리는 순수 함수다(`LeadPose`·`CloseUpPose`·`StrikePose`처럼): `ShoulderPose(마녀 발·방향·키)`, `ApproachPose(맵 가장자리·마녀 위치)`.
- 조작 멈춤(`PlayerInput.CutsceneActive`): `Lead`~`Return`, `Approach`, `Strike`.
- 타임어택 중 걷는 동안은 각자 플레이(카메라 영향 없음).
- 흔들림은 지금처럼 위치를 정한 뒤 더한다. 내리침 장면은 크게(`StrikeShakeScale`).

### X6 — 배경 넓히기 `Editor/Maps/WitchBackdropBuilder.cs`(새) → 맵 5개 씬
- 맵 씬의 `Map/Background` 밖에 `Map/FarBackdrop`을 만든다.
  - ① 바닥: 반지름 132 m(공장 325 m)부터 900 m까지 고리 모양 바닥. 재질은 그 맵 `Terrain_Decor`의 재질. 낮은 언덕 높낮이를 조금 준다.
  - ② 배경 소품: 그 맵 `Background`의 메시(나무·사탕·컵케이크 등)를 복제해 흩뿌린다. 거리가 멀수록 드물고 크게.
    - **마녀가 걷는 길(앵커 방향 ±25 m 폭)은 비워 둔다.** 그래야 마녀 발이 소품을 뚫지 않고, 걸어오는 모습이 가려지지 않는다.
- 콜라이더 없음(쿠키는 지금처럼 `Ground` 경계 안에서만), 그림자 끔, 정적 배칭.
  - 개수 상한: 맵당 소품 약 150개. 프레임 확인을 시험 단계에 포함한다.
- 공장은 이미 ±325 m 통메시라 그 밖만 넓힌다.
- 여러 번 실행해도 같은 결과(기존 `MapSceneBuilder`·`TwistedAtmosphere`처럼 이름으로 찾아 다시 만든다).
- 확인: 맵마다 마녀 시작 지점·걷는 길·내리칠 자리에서 찍은 스크린샷.

### X7 — 박살 `Escape/WitchShatter.cs`(새), `ColorTag/CookieLifeStatePresenter.cs`, `Escape/MonsterEscapeState.cs`
**맵 구조물(Q4 a)**
- `WitchPresenter.Impacted`(이 화면에서 주먹이 닿은 순간, 지금은 구독자 없음)에 `WitchShatter`가 반응한다.
- 대상(맵을 바꿔도 동작하는 일반 규칙, Q4):
  - 씬의 렌더러 중 **중심이 `Ground` 사각형 안에 있는 것**. 오브젝트 이름 목록을 쓰지 않는다.
  - 빼는 것: `Ground` 자신과 그 자식(바닥·경계벽), 캐릭터(`IGameCharacter`), 마녀, `Background`·`FarBackdrop`, 카메라·UI·입자·물(`Water` 같은 평면 — 높이 0.3 m 미만인 넓은 렌더러), 크기 0.3 m 미만.
  - 같은 물체의 여러 렌더러는 가장 가까운 부모(LOD·모델 루트) 단위로 묶어 한 번에 부순다.
  - 새 맵에서도 `Ground`만 있으면 그대로 동작한다. 시험(X8)이 맵마다 대상 수가 0보다 큰지 본다.
- 충격파: 주먹이 닿은 곳에서 초속 약 60 m로 퍼진다. 도착한 물체는 렌더러를 끄고, 그 물체의 크기·재질로 만든 조각을 튕겨 낸다.
  - 조각 2~8개(크기 비례): 상자 조각, 회전·위로 튀는 힘·중력.
  - 먼지 입자.
- 조각은 새 레이어 `Debris`에 둔다. 바닥(Default)과만 부딪히고 캐릭터와는 부딪히지 않는다(충돌 행렬 한 줄).
- 3초 뒤 작아지며 사라진다.
- 전체 조각 상한 약 400개(맵마다 대상 100~250개). 미리 만들어 둔 조각을 다시 쓴다.
- 판이 끝나는 장면이라 네트워크로 맞출 필요가 없다. 각 화면이 같은 시각(공통 시계)에 같은 규칙으로 보여 준다.

**쿠키**
- `DeathCause=Witch`로 부서지면, 숨기기 전에 지금 있는 가루 터짐(`SpawnCrumbs`, 몸 색)과 몸 크기 조각 몇 개를 같은 순간에 낸다.

**괴물**
- `MonsterEscapeState.ApplyIfDead`가 그냥 숨기는 대신, 몸 크기·색으로 큰 조각 + 먼지를 낸 뒤 숨긴다.

**소리**
- 새 `SoundId.WitchShatter`(무너지는 소리, 기존 `WitchSlam`에 이어서).
- 발걸음과 함께 시험음을 합성해 넣고 카탈로그에 등록한다(이전 소리 작업과 같은 방식).

### X8 — 문서·시험
**EditMode**
- 시각표 표(두 모드 각 구간 시각, 타임어택 1·3분)
- `WalkProgress` 양 끝·단조 증가, 걷는 시간(1·3분·10초)이 달라도 시작·끝 위치가 같음
- `WitchPath.StrikePoint`: 변에 닿는 경우·모서리에 닿는 경우·사각형이 아주 큰 경우(공장 Background와 무관하게 `Ground`만 씀). 맵 5개 씬에서 발끝이 `Ground` 경계 위에 있음
- `Watches`(처단도 모두)
- 카메라 단계 판정(구간마다 `WitchShot`)
- 장면 자리 함수(마녀·맵 쪽을 바라봄)
- `EscapeRules` 새 결과 시간
- 배경 빌더: 맵마다 `FarBackdrop` 있음, 콜라이더 0, 걷는 길에 소품 없음
- 박살 대상 고르기: 맵 5개 씬에서 대상 수 > 0, `Ground`·`Background`·`FarBackdrop`·캐릭터·물 제외
- 애니메이터에 Walk·TurnBack

**Play Mode(오프라인)**
- 맵 5개에서 A·B 흐름을 시간을 줄여(타임어택 짧게) 처음부터 끝까지 돌린다.
- 구간마다 스크린샷: 로켓 → 얼굴 → 돌아봄 → 복귀 → 걷는 중 → 내리침 → 박살.
- 박살 순간 프레임 시간을 잰다(조각 상한 확인).
- Console 오류·경고 없음.

**멀티(사용자)**
- 8명: 모든 화면이 같은 순간에 같은 장면, 탈출한 쿠키도 처단 장면을 보는지, 늦게 들어온 사람.

## 23.6 영향·위험
- **조작 시간**: 타임어택 시작 연출이 13초(로켓 3 + 등장 3 + 돌아봄 2 + 얼굴 2 + 복귀 3)로 지금(로켓 7 + 7 = 14초)보다 1초 짧다. 타임어택 끝의 내리침 장면 1.5초 전부터 조작이 멈춘다 — 그동안 잡히거나 탈출하는 판정은 그대로 진행된다.
- **로켓 샷 3초**: 로켓은 7초 동안 날아오른다(`SpyRocket`). 3초에 카메라가 떠나도 로켓 연출은 뒤에서 이어진다. 스파이 화면의 "로켓을 보는 관전"(`SpectatorController.VehicleFocus`, 6초)은 마녀 카메라가 위에서 덮으므로 그대로 둔다.
- **처단 3초**: 출발 연출이 긴 맵(공장 7.5초)은 탈것이 아직 떠나는 중에 마녀가 나타난다. 결과는 마녀 내리침 뒤라 탈출 판정에는 영향이 없다.
- **안개**: 판 후반 분위기가 밝아진다(Q5). 맵 안 구조물은 그대로 보인다.
- **맵 교체**: 새 맵은 `Ground`(걷는 바닥 + 경계)와 `WITCH_Anchor`만 있으면 마녀 걷기·내리칠 자리·박살이 그대로 동작한다. `FarBackdrop`은 빌더를 다시 돌리면 그 맵의 `Background` 소품으로 만들어진다.
- **성능**: 넓힌 배경(소품 약 150개, 콜라이더 없음·그림자 없음)과 박살 조각(상한 400)은 시험에서 프레임을 잰다. 느리면 조각 상한·소품 수를 낮춘다.
- **동작 FBX 다시 내보내기**: 마녀 모델이 다시 가져와지므로, 맵 5개 `WITCH_Anchor/Model`을 `WitchModelSetup`으로 다시 넣는다(기존 메뉴, 여러 번 실행해도 같은 결과).
- **옛 빌드와 섞임**: 시각표가 바뀌어 화면마다 다른 장면이 나온다 → `GameVersion` 3 → 4.

## 23.7 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| X0 | 결정 Q1~Q7 | ✅ 2026-10-13 |
| X1 | 시각표(`WitchTimeline`) + 시험 | ✅ 2026-10-13 |
| X2 | 방장 판정(로켓·처단 시각, 결과까지 시간) + 기존 시험 고치기 | ✅ 2026-10-13 |
| X3 | 마녀 동작 Walk·TurnBack(Blender) → FBX → 애니메이터·맵 5개 다시 넣기 | ✅ 2026-10-13 |
| X4 | 마녀 이동(`Ground` 경계까지)·돌아섬·걷기·발걸음 + 안개 | ✅ 2026-10-13 |
| X5 | 카메라 단계(로켓·탈출구 3초 → 전신 등장 → 돌아섬 2초 → 얼굴 2초 → 복귀 3초 / 다가옴 → 어깨 너머 내리침), 처단도 모두 봄 | ✅ 2026-10-13 |
| X6 | 배경 넓히기(맵 5개 `FarBackdrop`, 걷는 길 비움) | ✅ 2026-10-13 |
| X7 | 박살(`Ground` 범위 일반 규칙 — 맵 구조물 충격파·쿠키·괴물) + 소리 2개 | ✅ 2026-10-13 |
| X8 | 시험·Play Mode(맵 5 × A·B)·성능·`GameVersion` 4·문서 | ✅ 2026-10-13 |
| X9 | 멀티 확인(사용자) | ⬜ |

## 23.9 결과 기록 ✅ 2026-10-13

**바뀐 파일**

| 단계 | 파일 | 내용 |
|---|---|---|
| X1 | `Escape/WitchTimeline.cs` | 시각표 다시 짬. 새 `WitchShot` 장면(Lead·Reveal·Turn·Face·Return·Approach·Strike)과 `ShotAt`. 로켓·탈출구 3초 → 등장 3초 → (타임어택) 돌아섬 2초·얼굴 2초·복귀 3초 / (처단) 10초 걸어옴. 걷기 시간·진행률(`WalkStart`·`WalkEnd`·`WalkProgress`) — 걷는 속도는 따로 없고 걷는 시간에 따라 바뀜. `Watches`는 두 모드 모두 모두에게 |
| X2 | `Escape/EscapeAuthority.cs`, `Escape/EscapeRules.cs` | 처단 등장 = 출발 + 3초(맵별 출발 연출 시간 안 씀). 타임어택 끝 = 등장 + 10초 + 방 설정 시간. 내리친 뒤 결과까지 2.5 → 5초 |
| X3 | `09. Environment/Witch/Source~/witch_rig/`(anim.py·export.py·rig.py — 원본을 프로젝트에 둠), `WITCH_Scarecrow.fbx`, `Editor/Escape/WitchModelSetup.cs` | 동작 Walk(2.4초 반복, 두 걸음)·TurnBack(2초) 추가 → 동작 5개. 애니메이터: `Walking`(Bool)·`TurnBack`(Trigger). 맵 5개 `WITCH_Anchor/Model` 다시 넣음 |
| X4 | `Escape/WitchPath.cs`(새), `Escape/WitchPresenter.cs` | 길: 맵 중심(Ground 가운데)에서 앵커 방향 450 m에 나타나 발끝이 `Ground` 사각형(변·모서리)에 닿는 곳까지 걸음. 타임어택은 등진 채 나타나 2초 동안 돌아섬. 걷기 동작 재생 속도 = 걷는 속도에 맞춤. 한 걸음(22.5 m)마다 발걸음 소리·흔들림(가까울수록 큼). 등장 3초 동안 안개 → 0.003. 문구 "마녀가 다가오고 있습니다..."(SO) |
| X5 | `Camera/WitchRevealCamera.cs`, `Interaction/CharacterInteractor.cs` | 장면 단계로 다시 씀: 전신(`FullBodyPose`)·얼굴·어깨 너머(`ShoulderPose`)·다가옴(`ApproachPose`). 다가옴 장면은 걷는 길 네 지점의 얼굴까지 시야가 트이는 가장 낮은 높이를 자동으로 고름(공장처럼 가장자리가 높은 맵 — 보이지 않는 Ground 경계벽은 뺌). 연출 중에는 E 안내 아이콘을 숨김 |
| X6 | `Editor/Maps/WitchBackdropBuilder.cs`(새), 맵 5개 `Map/FarBackdrop`, `09. Environment/WitchBackdrop/*_FarGround.asset` | 배경 바닥 가장자리(130 m, 공장 319 m) ~ 900 m 고리 바닥 + 소품 150개(그 맵 Background 메시, 공장은 Decoration). 마녀가 걷는 길 비움, 콜라이더 없음, 그림자 끔, 정적 배칭. 메뉴 `Tools/TagOfChaos/Escape/Build Witch Backdrops`(맵을 바꾸면 다시 실행) |
| X7 | `Escape/WitchShatter.cs`(새), `ColorTag/CookieLifeStatePresenter.cs`, `Escape/MonsterEscapeState.cs`, `Audio/SoundId.cs`, `Editor/Audio/AudioCatalogBuilder.cs`, 소리 `WitchStep_1~3.wav`·`WitchShatter.wav` | 주먹이 닿은 곳에서 초속 60 m 충격파 — 중심이 Ground 안인 물체를 숨기고 조각(최대 400)·먼지로. 대상 고르기는 이름 목록 없는 일반 규칙(Ground·Background·FarBackdrop·캐릭터·마녀·물 같은 평면·아주 작은 것 제외). 마녀가 나타나면 대상·조각을 미리 준비. 쿠키는 가루 + 몸 조각, 괴물은 몸 조각 |
| X8 | `Editor/Tests/WitchFinaleTests.cs`(새, 8개), `Editor/Tests/Request1011Tests.cs`(마녀 시험 다시 씀), `Lobby/LobbyController.cs` | `GameVersion` "4". 1인 오프라인 방의 로켓 몫 안내(개수 모드)도 경고 대신 일반 로그 |

**검증**
- 컴파일 오류 없음.
- 마녀 관련 시험 통과:
  - `Request1011Tests` 49/49(새 시각표·장면·걷기 속도·돌아섬·어깨 너머·전신·다가옴 자리)
  - `WitchFinaleTests` 8/8(내리칠 자리 — 변·모서리·중심이 원점이 아닌 사각형, 맵 5개의 길·넓힌 배경·박살 대상)
  - `EscapeTests` 통과
- **Play Mode(오프라인)** — 공통 시계로 정해진 순간 Unity 안에서 화면을 찍어 확인:
  - **타임어택(맵 5개)**: 로켓 → 등진 마녀 → 돌아섬(요 225° → 45°, TurnBack 재생) → 얼굴 → 복귀 → 걸어옴(Walk, 재생 속도 0.9~1.5) → 끝 1.5초 전 어깨 너머 → Strike → 맵 박살(캔디숲 106개) → 5초 뒤 결과(`EscapeEnded WitchStrike`). 내 쿠키는 가루와 함께 부서짐.
  - **처단(공장·캔디숲)**: 탈출구 → 얼굴 → 10초 동안 걸어와 Ground 경계(공장 (−81, 38), 캔디숲 모서리 (−79, −79))에서 멈춤 → 어깨 너머 내리침 → 박살. 진저브레드·놀이공원·베이커리는 처단 흐름을 따로 돌리지 않음(타임어택으로만 확인).
  - **고친 것**:
    - 공장 다가옴 장면이 벽에 가려 → 시야 자동 높이
    - 어깨 너머에서 모자가 맵을 가려 → 옆·위로
    - 얼굴 클로즈업이 너무 가까워 → 거리 0.2 → 0.28 × 키
    - 내리침 순간 프레임이 23fps로 떨어져 → 미리 준비해 58fps
    - 괴물 조각이 안 나와 → 조각 한도를 처음부터 채움. 오프라인에서는 괴물이 내 소유라 사망 값을 직접 넣어 확인(조각 3개)
- Console: 게임 코드의 오류·경고 없음. 시험 도우미(장면 전환 뒤 마녀를 찾는 촬영 코드)의 예외와 폰트 에셋 가져오기 경고(`NotoSansKR SDF`, 이번 작업과 무관)는 제외.

**남은 것 / 알아 둘 것**
- **전체 시험에서 `MapCompactTests.MapScene_PassabilityIsClean(CursedCandyCarnival)` 실패 1건** — 탈출 장치 근처 (14, 69)에 "괴물이 2.5 m 안으로 갈 수 없는 칸" 20개. 원인은 밝히지 못했다(이번에 놀이공원 씬은 마녀 모델 재설치·배경 추가로만 다시 저장, 배경에는 콜라이더 없음). **맵을 새로 만들 예정이라 손대지 않음(사용자 결정 2026-10-13).** 전체 시험은 이 실패로 중단돼 끝까지 돌지 않았다.
- 맵을 바꾸면:
  - 새 맵에는 `Map/Ground`(걷는 바닥 + 경계)와 `WITCH_Anchor`가 있어야 한다. 그러면 마녀 길·내리칠 자리·박살이 그대로 동작한다.
  - 메뉴 `Build Witch Backdrops`로 넓힌 배경을 다시 만든다.
  - `WitchModelSetup`으로 마녀 모델을 다시 넣는다.
  - `WitchFinaleTests`가 위 조건을 확인한다.
- 빌드 버전 4 — 모든 PC가 새로 빌드해야 같은 방에 들어간다.
- X9 멀티 확인(사용자): 모든 화면이 같은 순간 같은 장면인지, 탈출한 쿠키도 처단 장면을 보는지, 늦게 들어온 사람, 박살 순간 프레임.


# 24. 2026-10-13 마녀 도착 뒤 연출 — (처음 5테이크 → 확정 3테이크: 로우 앵글 · 밑에서 본 밟기 · 박살 End, 마녀 3배) (단계 Y0~Y9)

- 작성: 2026-10-13 · 상태: **✅ Y0~Y8 완료(결과 §24.12), Y9 멀티 확인 대기 — 확정안 §24.10, 단계 §24.11** (아래 §24.1~24.9는 처음 5테이크 안과 사용자 결정 기록)

## 24.1 요청(5테이크)

마녀가 도착했을 때(타임어택 끝·처단 도착):

1. **로우 앵글**
   - 마녀가 아래의 쿠키·괴물을 내려다본다.
   - 카메라는 낮은 곳에서 쿠키·괴물을 먼저 보여 주고, 천천히 위로 올라가 아래를 보는 마녀 얼굴까지 보여 준다.
   - 로우 앵글을 유지한 채 뒤로 빠지며 풀샷(쿠키·괴물·마녀)이 된다.
   - 이때 모든 플레이어는 이동·상호작용이 멈춰 있고, 괴물은 쿠키를 촉수로 들어 올린 상태다.
2. 마녀가 주먹을 **서서히** 올린다.
3. **하이 앵글**: 위에서 마녀와 마을을 내려다본다. 마녀는 주먹을 든 채.
4. **클로즈업**된 주먹이 속도감 있게 내려친다.
5. **하이 앵글 풀샷**: 마을과 쿠키·괴물이 박살 나고 게임이 끝난다.

질문: 괴물을 순간이동시켜 쿠키를 잡게 할지, 괴물·쿠키 프리팹을 가져다 쓸지 — 알아보고 괜찮은 방법을 알려 달라.

## 24.2 지금 코드(읽은 결과)

- **도착 뒤 장면**: `WitchShot.Strike` 하나(어깨 너머, `WitchRevealCamera.ShoulderPose`)뿐이다. 도착 1.5초 전부터 옮겨 가고, 도착하는 순간 방장이 `WitchStrike`를 쓴다.
  - 타임어택: `EscapeRules`가 `TimeAttackEndTime`에 `StrikeWitch`.
  - 처단: `PurgeStrikeAt`에 `StrikeWitch`.
- **마녀 내리침 동작 `Strike`(3.4초)**: 들기 0~0.6초 → 내리침 0.6~0.95초(0.95초 충격) → 짚은 채 → 일어섬. 들기가 빠르고 들고 있는 동작이 없다 — 2·3테이크(서서히 올림·든 채 유지)에 맞지 않는다.
- **결과**: 내리친 뒤 5초(`EscapeRules.WitchSlamSeconds`). 죽음은 방장이 주먹이 닿는 순간(`StrikeImpactSeconds` 0.95초) 확정.
- **괴물 촉수 잡기**: `MonsterPlayer`의 `GrabKill` 상태(클립 2.63초)가 `Grab_Socket` 본을 들어 올렸다 내리찍는다.
  - 정규화 0.582부터 눌림, 0.658에 부서짐 → **0.4~0.55 부근이 "들어 올린 채"인 자세**.
  - 쿠키는 소켓에 몸 중심을 맞추고 `Held` 상태(`Cookie_Hanging_Idle`, 반복)로 매달린다(`CookieLifeStatePresenter.FollowGrabSocket`).
  - 이 경로는 실제 처형(사망 확정·가루)과 묶여 있다.
- **캐릭터 구성**
  - 쿠키 프리팹: `PhotonView`·`HideOrSeekPlayer`·`PlayerPaintCanvas`·`Rigidbody`·`CapsuleCollider`·`PlayerSkinApplier`·`PlayerGrabController`·`CookieLifeStatePresenter`·`SpectatorController`·이름표(`TextMeshPro`)·`Mesh_0`(SkinnedMeshRenderer + MeshCollider).
  - 괴물 프리팹: `PhotonView`·`MonsterController`·`MonsterGrabKillTrigger`·`Rigidbody`·콜라이더·`Mesh_0`.
  - 칠한 색은 `PlayerPaintCanvas`가 몸 렌더러에 만든 합성 재질(RenderTexture)에 있다. 스킨·스파이 표시는 `PlayerSkinApplier`가 재질을 바꾼다. → **렌더러를 복제하면 색이 그대로 따라온다.**
  - 괴물 1인칭에서는 본인 화면의 괴물 몸 렌더러가 그림자만(`ShadowsOnly`, `MonsterViewSwitcher`).
- **기존 화면용 복제의 예**: `EscapeVisuals.CreatePassenger`(탈것에 앉은 쿠키 — 카탈로그의 기본 모델, 색 없음).

## 24.3 괴물·쿠키를 어떻게 보여 줄까(질문에 대한 답)

| 방법 | 내용 | 문제 |
|---|---|---|
| A. 실제 캐릭터를 순간이동시켜 실제로 잡게 | 방장이 각 주인에게 이동·잡기를 요청 | ① 캐릭터마다 주인이 달라 방장이 직접 옮길 수 없다(RPC·동기화 지연, 화면마다 어긋남). ② 실제 잡기는 처형 경로라 그 순간 쿠키가 **죽고 가루가 터진다**(사망 확정·결과 화면이 꼬임). ③ 물리·중력·충돌·경계벽 때문에 원하는 자리에 정확히 세우기 어렵다. ④ 나간 사람·늦게 들어온 사람 처리가 복잡하다. |
| B. 프리팹(Resources의 `MonsterPlayer`·`HideOrSeekPlayer`)을 새로 만들어 쓰기 | 화면마다 로컬로 생성 | 그대로 만들면 `PhotonView`·게임 스크립트가 돌아 등록 충돌·입력·카메라를 건드린다(떼어 내야 함). 그리고 **칠한 색·스킨·이름이 없는 기본 모습**이라 "그 플레이어"로 보이지 않는다. |
| **C. 지금 화면의 실제 캐릭터를 복제한 대역(추천)** | 연출이 시작되면 각 화면이 살아 있는 쿠키·괴물을 **보이는 부분만** 복제한다. 복제는 꺼진 부모 아래에서 만들어 스크립트가 깨어나지 않게 하고, 렌더러·애니메이터만 남기고 나머지를 지운다. 실제 캐릭터는 그동안 숨긴다. | 칠한 색·스킨·스파이 표시가 그대로. 네트워크가 필요 없고, 모든 화면이 같은 규칙(액터 번호 순)으로 같은 자리에 세운다 → 같은 장면. 판이 끝나는 장면이라 실제 위치를 바꿀 필요가 없다. |

**추천: C.** 괴물 대역은 `GrabKill`을 "들어 올린 순간"(정규화 약 0.45 — Play Mode에서 맞춤)에서 멈추고(`animator.speed = 0`), 쿠키 대역을 그 `Grab_Socket`에 `Held` 자세로 매단다. 실제 처형 경로를 쓰지 않으므로 아무도 미리 죽지 않는다.

## 24.4 결정이 필요한 질문

| # | 질문 | 선택지 | 추천 |
|---|---|---|---|
| Q1 | 대역 방식 | **C 복제 대역** / A 실제 순간이동 / B 프리팹 새로 만들기 | **C**(§24.3) | - C안으로 한다.
| Q2 | 누구를 세우나 | 타임어택: 탈출하지 않은 살아 있는 쿠키 + 괴물 / 처단: 남은 스파이 + 괴물. 부서진·탈출한 사람은 빼고, 액터 번호 순 | 제안대로 | - 추천대로
| Q3 | 괴물이 몇 명을 드나 | **a 괴물 한 명당 쿠키 한 명**(남는 쿠키는 괴물 앞 반원에 서서 마녀를 올려다봄, 남는 괴물은 빈손) / b 쿠키를 괴물들에게 모두 나눠 촉수 하나에 하나씩만 | **a**(촉수 소켓이 하나라 자연스러움) |
- 괴물 한 명당 쿠키 한 명

| Q4 | 이름표 | **숨김**(영화 장면처럼) / 보임 | **숨김** | - 이름표 숨김
| Q5 | 테이크 길이(초) | **1 = 6 · 2 = 3 · 3 = 2.5 · 4 = 1.2(내려침 0.9초째 충격) · 5 = 5** → 도착부터 결과까지 17.7초 | 제안대로(Play Mode에서 보고 조정) | - 도착부터 결과까지
| Q6 | 대역을 세울 곳 | **마녀가 닿는 Ground 경계에서 맵 안쪽 22 m**(주먹이 떨어지는 곳 근처 — 박살 장면에 함께 담김) / 맵 가운데 | **경계 안쪽** | - 마녀가 닿는 Ground 경계에서 맵 안쪽
추가 사항으로 만약 살아있는 쿠키나 괴물이 카메라 앵글 주위로 보일 수 있기에 모습은 감추는거로 한다.

## 24.5 시각표(도착 = 0)

| 테이크 | 시각 | 카메라 | 마녀 | 대역 |
|---|---|---|---|---|
| 1 로우 앵글 | 0 ~ 6 | ① 0~2초: 땅 가까이(눈높이 0.8 m)에서 쿠키·괴물을 올려다봄 → ② 2~4초: 고개를 들어 아래를 보는 마녀 얼굴까지 → ③ 4~6초: 로우 앵글 유지하며 뒤로 빠져 풀샷 | 도착해 멈춤, 고개를 숙여 아래를 봄(새 동작 `LookDown`) | 세워짐(괴물은 쿠키를 든 채) |
| 2 주먹 올림 | 6 ~ 9 | 마녀 허리 아래 앞쪽에서 올려다보는 중간 샷 | 3초 동안 두 주먹을 머리 위로(새 동작 `RaiseFists`) | 그대로 |
| 3 하이 앵글 | 9 ~ 11.5 | 마을 위 높은 곳에서 마녀(주먹 든 채)와 마을을 내려다봄 | 든 채 유지(새 동작 `RaisedHold`, 반복) | 그대로 |
| 4 주먹 클로즈업 | 11.5 ~ 12.7 | 오른 주먹 옆 가까이에서 주먹을 따라 아래로 | 빠르게 내려침(새 동작 `SlamFast` — 0.9초째 충격) | 그대로 |
| 5 박살 | 12.7 ~ 17.7 | 하이 앵글 풀샷(Ground 전체 + 마녀) | 짚은 채 | 충격파에 쿠키는 가루·조각, 괴물은 조각 |
| 결과 | 17.7 | 결과 화면 | — | — |

- 방장: `WitchStrike`는 도착 + 11.5초(4테이크 시작)에 쓴다. 죽음 확정은 그 뒤 0.9초(충격), 결과는 충격 + 5초.
- 연출 동안 모두 조작이 멈춘다(지금처럼 `PlayerInput.CutsceneActive`). 타임어택은 이미 끝난 뒤라 잃는 시간이 없다.

## 24.6 상세 설계

### Y1 — 시각표 `Escape/WitchTimeline.cs`, `Escape/EscapeRules.cs`, `Monster/GameRuleController.cs`
- `WitchShot`에 `Finale1LowAngle`·`Finale2Raise`·`Finale3HighAngle`·`Finale4FistClose`·`Finale5Destruction`을 추가한다. 지금의 `Strike`는 없앤다.
- `ShotAt`: 걷기 끝(도착)부터 위 표대로. 결과가 나오면 `None`.
- 새 상수(Q5): `FinaleTake1..5Seconds`, `SlamImpactSeconds = 0.9`.
- `StrikeAt(arrival) = arrival + Take1 + Take2 + Take3`.
- `EscapeRules.Evaluate`:
  - 타임어택: `now >= timeAttackEnd + 11.5`일 때 `StrikeWitch`(지금은 끝 순간).
  - 처단: `purgeStrikeAt`도 도착 + 11.5.
  - 그 사이(연출 중)에는 판정을 미룬다(쿠키가 다 잡혀도 끝내지 않음 — 조작이 멈춰 있어 일어나지 않지만 방어).
- `GameRuleController`: 죽음 확정 시각 `WitchPresenter.StrikeImpactSeconds` → `SlamImpactSeconds`(0.9).
- `WitchSlamSeconds`는 5초 그대로(충격 기준으로 맞춤).

### Y2 — 마녀 동작(Blender) `witch_rig/anim.py` → FBX → `WitchModelSetup`
- **LookDown**(1.5초, 끝 자세 유지): 고개·가슴을 숙여 발아래를 본다.
- **RaiseFists**(3초): Idle/LookDown → 기존 `raised()` 자세로 천천히(주먹 쥐기 포함), 끝 자세 유지.
- **RaisedHold**(2초 반복): 든 채 살짝 떨림.
- **SlamFast**(2초): raised → 0.6~0.9초 사이 가속 내려침(0.9초 충격) → `slam()` 자세 유지.
- 기존 `Strike`는 남겨 둔다(지금 쓰는 곳이 없어지면 Y8에서 정리).
- 애니메이터: 트리거 `LookDown`·`RaiseFists`·`SlamFast`, `RaiseFists` 끝 → `RaisedHold` 자동 전환.
- 스크린샷(동작별)으로 확인한다.

### Y3 — 대역 `Escape/WitchFinaleStage.cs`(새)
도착 순간 각 화면에서 한 번:
1. **누구를 세울지**(Q2): `CharacterRegistry`의 살아 있는 캐릭터 중 규칙에 맞는 것. 액터 번호 순(모든 화면이 같은 순서).
2. **복제**
   - 꺼진 보관 루트 아래로 `Instantiate`(Awake가 돌지 않아 `PhotonView` 등록·스크립트가 깨어나지 않음).
   - `Transform`·`Animator`·렌더러·`MeshFilter`를 뺀 모든 컴포넌트를 지운다(`DestroyImmediate`, 의존 순서대로).
   - 이름표는 Q4에 따라 끈다. 렌더러 그림자 모드는 `On`으로 되돌린다(1인칭 괴물 본인 화면에서 그림자만이던 것).
   - 그 뒤 연출 루트로 옮겨 켠다. 칠한 색은 원본 재질을 그대로 공유한다(원본이 숨겨져 있어도 유지됨).
3. **배치**(Q6)
   - 자리: `groundContact + 안쪽 × 22 m`, 바닥 높이(`EscapeManager.SnapToGround`).
   - 괴물들은 마녀를 등지고(쿠키를 마녀에게 들어 보이는 방향) 가로로 4 m 간격.
   - 남는 쿠키는 그 앞 반원.
4. **자세**
   - 괴물: `animator.Play("GrabKill", 0, LiftedNormalizedTime)` + `speed = 0`(들어 올린 순간에 멈춤 — 값은 Play Mode에서 맞춤, 약 0.45).
   - 들린 쿠키: `Held` 상태, 매 `LateUpdate` `Grab_Socket`에 몸 중심을 맞춘다(`CookieLifeStatePresenter.FollowGrabSocket`과 같은 계산 — 순수 함수로 빼서 함께 쓴다).
   - 서 있는 쿠키: `Idle`, 마녀 쪽을 향함.
5. **실제 캐릭터 숨기기**
   - 연출 동안 실제 캐릭터 렌더러를 모두 끈다(모든 화면, 본인 포함).
   - 실제 캐릭터의 마녀 죽음 연출(가루·조각 — §23 X7)은 연출 중이면 내지 않는다. 대신 대역이 부서진다.
6. **부서짐**: 충격파가 대역 자리에 닿는 순간
   - 쿠키 대역: 가루(쿠키 프리팹의 `breakVfxPrefab`) + 몸 조각(`WitchShatter.ShatterBody`).
   - 괴물 대역: 몸 조각. 그 뒤 숨긴다.

### Y4 — 마녀 표시 `Escape/WitchPresenter.cs`
- 도착하면 `LookDown`, 2테이크 시작에 `RaiseFists`, `WitchStrike`가 오면 `SlamFast`(기존 `Strike` 대신).
- 충격 순간(`SlamImpactSeconds`)에 흔들림·`WitchSlam` 소리·`Impacted`(박살 시작).
- 새 속성: `FistPoint`(오른손 본 위치 — 4테이크 카메라용), `HeadForward`(숙인 얼굴 방향).

### Y5 — 카메라 `Camera/WitchRevealCamera.cs`
테이크별 자리는 순수 함수(EditMode 시험):
- **`LowAngleRisePose(stage, witchFace, t)`**
  - 0~1/3: 대역 앞 3 m·높이 0.8 m에서 대역 가슴을 본다.
  - 1/3~2/3: 같은 자리에서 시선을 마녀 얼굴로 올린다.
  - 2/3~1: 마녀 반대쪽으로 25 m 뒤로 빠지며 높이는 2 m 이하 — 카메라는 늘 대역·마녀보다 아래에서 올려다본다.
  - 시험: 모든 t에서 카메라 높이 < 시선 대상 높이(로우 앵글).
- **`RaiseShotPose(witch)`**: 마녀 발 앞 0.5 × 키, 높이 0.15 × 키에서 가슴~머리 위(주먹이 올라갈 곳)를 본다.
- **`HighAnglePose(groundRect, witch)`**: 맵 중심 위 0.9 × 키 높이, 마녀 반대쪽으로 약간 빠진 곳에서 마녀와 마을을 함께 내려다본다. 시험: 시선이 아래로, 마녀 머리·Ground 모서리가 화면 안.
- **`FistClosePose(fist, towardMap, t)`**: 주먹 옆 8 m에서 주먹을 따라 내려가며 본다(위치는 매 프레임 주먹 본을 따라감).
- **`DestructionPose(groundRect, witch)`**: 하이 앵글 풀샷 — Ground 전체와 마녀가 들어오는 높이·거리.
- 테이크 사이는 컷(바로 바뀜). 다만 1테이크 안의 상승·후퇴, 4테이크의 따라감은 연속. 흔들림은 4·5테이크에서 크게.
- 다가옴(처단)·복귀(타임어택) 장면은 지금 그대로. 1테이크 직전(도착 1.5초 전부터) 옮겨 가던 것은 없앤다 — 도착 순간 컷.

### Y6 — 박살 연동 `Escape/WitchShatter.cs`
- 대역(`WitchFinaleStage`가 등록)을 충격파 대상에 넣는다. 대역 자리까지의 거리로 도착 시각을 정해 같은 파도에 부서지게 한다.
- 실제 캐릭터의 `ShatterBody`·가루는 연출 중 막는다(Y3-5).

### Y7 — 시험
**EditMode**
- 시각표: 테이크 경계, `StrikeAt` = 도착 + 11.5, 결과 = 충격 + 5.
- `EscapeRules`: 연출 중에는 끝내지 않음, 도착 + 11.5에 `StrikeWitch`(타임어택·처단).
- 대역 고르기·배치: 액터 번호 순, 괴물 한 명당 쿠키 한 명, 남는 쿠키 반원, 경계 안쪽 22 m.
- 복제: 복제본에 `PhotonView`·게임 스크립트·콜라이더·리지드바디가 없음.
- 카메라 자리: 1테이크 로우 앵글 유지, 3·5테이크 하이 앵글, 4테이크 주먹이 화면 안.
- 애니메이터에 새 동작 4개.

**Play Mode(오프라인)**
- 맵 5개 × 타임어택·처단을 처음부터 끝까지.
- 테이크마다 화면을 찍는다(지금의 공통 시계 촬영 방식).
- 괴물 대역이 쿠키 대역을 든 모습, 칠한 색이 그대로인지.
- 박살 순간 프레임.
- Console 오류·경고 없음.

**멀티(사용자)**: 8명 — 모든 화면이 같은 장면(같은 대역 배치), 괴물 1인칭인 사람 화면에도 괴물 대역이 보이는지.

## 24.7 영향·위험
- **대역 복제 시 컴포넌트 제거 순서**: `RequireComponent` 의존이 있으면 지우는 순서가 중요하다(예: `PhotonView`를 요구하는 스크립트를 먼저). 실패하면 경고가 남으므로 시험으로 확인한다.
- **화면마다 실제 캐릭터의 마지막 위치는 다르지만** 대역은 같은 규칙으로 세우므로 모든 화면이 같다. 실제 위치는 쓰지 않는다.
- **판정 시각이 늦어짐**: 도착 뒤 11.5초 뒤에 내리친다. 타임어택 시작 연출처럼 조작이 멈춘 시간이라 플레이 손해는 없지만, 판 전체가 그만큼 길어진다.
- **동작 FBX 다시 내보내기** → 맵 5개 마녀 모델 다시 넣기(기존 메뉴). 맵을 새로 만들 예정이므로 새 맵에도 같은 메뉴로 넣으면 된다.
- **`GameVersion`** 4 → 5(시각표가 바뀌어 옛 빌드와 화면이 어긋남).

## 24.8 단계(처음 5테이크 안 — 쓰지 않음, §24.11로 대체)

| 단계 | 내용 | 상태 |
|---|---|---|
| Y0 | 결정 Q1~Q6 | ⬜ |
| Y1 | 시각표·방장 판정(테이크, 내리침 = 도착 + 11.5) | ⬜ |
| Y2 | 마녀 동작 LookDown·RaiseFists·RaisedHold·SlamFast | ⬜ |
| Y3 | 대역(복제·배치·자세·실제 캐릭터 숨김·부서짐) | ⬜ |
| Y4 | 마녀 표시(동작 전환·주먹 위치) | ⬜ |
| Y5 | 카메라 5테이크 | ⬜ |
| Y6 | 박살 연동 | ⬜ |
| Y7 | 시험·Play Mode(맵 5 × 2)·`GameVersion` 5·문서 | ⬜ |
| Y8 | 멀티 확인(사용자) | ⬜ |

## 24.9 스토리보드(이해 확인용)

- `images/r1009/s24_storyboard.jpg` — CandyForest에 실제 마녀·괴물·쿠키 모델을 놓고 테이크별 카메라 자리에서 찍은 그림(에디터, 씬은 저장하지 않음).
- 마녀 자세는 지금 있는 `Strike` 동작에서 가져온 근사치다. 주먹을 서서히 올리기·든 채 유지·빠른 내려침은 Y2에서 새 동작으로 만든다.
- 박살 장면은 소품을 흩뜨린 모형이다. 실제로는 §23 X7 충격파·조각이 쓰인다.

## 24.10 확정안(2026-10-13, 스토리보드 v10) — 3테이크 · 마녀 3배

§24.1~24.9의 5테이크 안은 사용자 그림(`F:\3DTagOfChaos\WitchScene` 1~6·12~17)과 스토리보드 v1~v10을 거쳐 아래 **3테이크**로 바뀌었다. 단계는 §24.11(옛 §24.8 표는 쓰지 않는다).

- 그림: `images/r1009/s24_storyboard_v10.jpg`(왼쪽 사용자 그림 ↔ 오른쪽 실제 장면).
- 결정(§24.4 사용자 답): Q1 **C 복제 대역** · Q2 제안대로(타임어택 = 남은 쿠키 + 괴물, 처단 = 남은 스파이 + 괴물, 액터 번호 순) · Q3 **괴물 한 명당 쿠키 한 명** · Q4 **이름표 숨김** · Q6 **Ground 경계 안쪽** · 추가: **실제(살아 있는) 쿠키·괴물은 연출 동안 모습을 감춘다**(카메라 앵글에 걸리지 않게).
- 추가 결정(대화): **마녀 크기 3배**(키 90 m → 270 m), **FarGround는 그대로**, 테이크 2·3은 그림 12~17(밟기)로 교체, 마녀는 **Idle 자세**에서 밟는다(T자세 X).

### 24.10.1 시각표(도착 = 걷기 끝 = 0, 공통 시계)

| 구간 | 시각(초) | 카메라 | 마녀 | 대역 |
|---|---|---|---|---|
| 테이크 1 로우 앵글(그림 1~6) | 0 ~ 6 | 0~0.4 검은 화면, 1.2까지 밝아지며 땅 높이(0.05 → 0.3 m)에서 올라와 쿠키·괴물(12 m 앞) → 2~6 로우 앵글(높이 ≤ 0.6 m)을 유지한 채 뒤로(키 × 0.49) 빠지며 시선이 아래를 보는 마녀 얼굴까지 | 도착해 멈춤, Idle, 고개를 숙여 발아래를 봄 | 세워짐(괴물이 쿠키를 든 채) |
| 테이크 2 밑에서 본 밟기(그림 12~16) | 6 ~ 10 | 고정: 대역 뒤 16 m·눈높이 1.6 m에서 마녀 쪽 위를 넓게 올려다봄. 9.75~10 검게 | Idle 자세에서 왼발을 들어(0~1.2초) 정강이를 세운 채 밑창이 서서히 내려와(1.2~4초) 카메라 앞에 닿음. 들린 발이 늘 카메라 바로 위에 오도록 몸이 한 걸음 들어온다 | 그대로 |
| 충격 | 10 | 검은 화면(10 ~ 10.4) | 발이 땅에 닿음 — 흔들림·충격음·`Impacted`(박살 시작) | 부서짐(조각·가루) |
| 테이크 3 박살·End(그림 17) | 10.4 ~ 15 | 정면 위: 밟은 발에서 맵 쪽 키 × 0.85, 높이 키 × 0.35 — 밟고 선 마녀와 튀는 파편 | 밟은 채 | 없음 |
| 결과(End) | 15 | 결과 화면 | — | — |

- 방장: `WitchStrike`는 지금처럼 도착 순간(타임어택 끝·처단 도착)에 쓴다. **죽음 확정 = 내리친 뒤 10초**(`WitchTimeline.FinaleImpactSeconds`), **결과 = 내리친 뒤 15초**(`EscapeRules.WitchSlamSeconds`).
- 연출 동안 모두 조작 정지(`PlayerInput.CutsceneActive`). 예전 "도착 1.5초 전 어깨 너머 장면"은 없앤다 — 처단은 도착까지 다가옴 장면, 타임어택은 도착까지 각자 플레이.

### 24.10.2 설계(파일별)

- **Y1 시각표·방장 판정** `Escape/WitchTimeline.cs`, `Escape/EscapeRules.cs`, `Monster/GameRuleController.cs`
  - `WitchShot`: `Strike` → `FinaleLowAngle`·`FinaleStomp`·`FinaleEnd`. 상수 `FinaleLowAngleSeconds 6`·`FinaleStompSeconds 4`·`FinaleBlackSeconds 0.4`·`FinaleImpactSeconds 10`·`FinaleEndSeconds 5`.
  - `ShotAt`: 걷기 끝부터 위 표대로(결과가 나오면 None, 안전장치 30초).
  - `EscapeRules.WitchSlamSeconds` = 10 + 5 = 15. `GameRuleController`: 죽음 확정 `sinceStrike >= FinaleImpactSeconds`.
- **Y2 마녀 3배** `Editor/Escape/WitchModelSetup.cs`(TargetHeight 270, 프리팹·맵 5개 다시 설치 + `WitchPresenter.height` 270), `WitchPresenter.WitchFogDensity` 0.003 → 0.001.
- **Y3 밟기 동작(코드)** `Escape/WitchPresenter.cs` — Blender 동작을 새로 굽지 않고 Idle 위에 본을 더 돌린다(LateUpdate, 공통 시계라 모든 화면이 같다).
  - 고개 숙임(도착 0.6초 동안 0 → 28°). 왼쪽 허벅지·정강이 각도 = `StompLegAngle(t)`(0 → 90° 들기, 90° → 0 내리기, 정강이는 늘 수직 = 밑창이 아래).
  - 몸 위치: 들기 동안 서서히, 그 뒤로는 왼발(`Foot.L`)이 밟을 곳(`StompTarget`) 바로 위에 오도록 옮긴다.
  - 충격 = 도착 + 10초: 흔들림·`WitchSlam`·`Impacted`. `ImpactPoint` = 밟을 곳. 늦게 들어온 화면은 소리·흔들림 없이 결과만.
  - `Strike` 트리거는 쓰지 않는다(동작은 FBX에 남겨 둠).
- **Y4 대역** `Escape/WitchFinaleStage.cs`(새, 마녀가 붙인다)
  - 도착 순간 각 화면이 한 번: 고르기(Q2) → 복제(꺼진 부모 아래 `Instantiate` → Transform·Animator·Renderer·MeshFilter만 남기고 제거, 이름표 제거, 그림자 On) → 배치(Q6: `GroundContact + 안쪽 × 22 m`, 괴물은 가로 7 m 간격으로 마녀를 등지고, 괴물 k가 쿠키 k를 든다, 남는 쿠키는 앞 반원) → 자세(괴물 `GrabKill` 0.45에서 멈춤, 들린 쿠키 `Held`로 `Grab_Socket`에 매달림, 남은 쿠키 `Idle`).
  - **실제 캐릭터 숨김**: 연출 동안 매 프레임 실제 쿠키·괴물 렌더러를 끈다(본인 포함). 실제 캐릭터의 마녀 죽음 가루는 연출 중 내지 않는다.
  - 충격 순간 대역이 부서진다(쿠키 = 몸 조각 + 가루, 괴물 = 몸 조각) 뒤 숨김.
- **Y5 카메라** `Camera/WitchRevealCamera.cs` — 순수 함수 `LowAnglePose`·`StompCameraPose`·`EndPose`(화면에 두 점이 들어오는 위치·회전·화각), 화각은 연출 동안만 바꾸고 끝나면 되돌림. 검은 화면은 새 `Camera/CutsceneFade.cs`(화면 덮개, 알파만).
- **Y6 박살 연동** `Escape/WitchShatter.cs` — 충격점 = 밟은 곳, 범위 3배에 맞게 `WaveSpeed` 60 → 120.
- **Y7 시험·버전**: EditMode(시각표·판정·다리 각도·카메라 자리·대역 고르기·배치·복제 정리·모델 3배) + `GameVersion` 4 → 5.
- **Y8 Play Mode 검증**(오프라인, 공통 시계 촬영): ① 스파이 탈출 → 쿠키 남음 → 타임어택 시간 끝 ② 쿠키 탈출 → 스파이·괴물 남음 → 처단. 테이크별 화면, 콘솔 오류·경고, 결과 화면까지.

## 24.11 단계(확정안)

| 단계 | 내용 | 상태 |
|---|---|---|
| Y0 | 결정(§24.4 사용자 답 + 3테이크·3배·FarGround 유지) | ✅ |
| Y1 | 시각표·방장 판정(죽음 = 내리침 + 10초, 결과 = + 15초) | ✅ |
| Y2 | 마녀 3배(모델·맵 5개·안개) | ✅ |
| Y3 | 밟기 동작(고개 숙임·다리·몸 위치·충격) | ✅ |
| Y4 | 대역(복제·배치·자세·실제 캐릭터 숨김·부서짐) | ✅ |
| Y5 | 카메라 3테이크·검은 화면 | ✅ |
| Y6 | 박살 연동 | ✅ |
| Y7 | EditMode 시험·`GameVersion` 5 | ✅ |
| Y8 | Play Mode 검증(타임어택·처단) | ✅ |
| Y9 | 멀티 확인(사용자) | ⬜ |

## 24.12 결과(2026-10-13)

**바뀐 파일**
- 시각표·판정: `Escape/WitchTimeline.cs`(`WitchShot.FinaleLowAngle·FinaleStomp·FinaleEnd`, `FinaleShotAt`·`InFinale`, 상수 6·4·10·0.4·5초 — 예전 `Strike` 장면·"도착 1.5초 전" 이동 삭제), `Escape/EscapeRules.cs`(`WitchSlamSeconds` = 10 + 5 = 15), `Monster/GameRuleController.cs`(죽음 확정 = 내리침 기록 + `FinaleImpactSeconds`).
- 마녀: `Escape/WitchPresenter.cs` — 키 270 m(`DefaultHeight`), 안개 0.001, `StagePoint`·`StompTarget`·`ImpactPoint`, `LateUpdate`에서 고개 숙임(28°)·왼다리 밟기(`StompLegAngle`: 1.2초 들기 → 처음엔 천천히·끝으로 빠르게 내려옴)·몸 옮김(`StompShiftWeight`), 충격 = 도착 + 10초(늦게 들어온 화면은 소리·흔들림 없이). `Strike` 트리거는 더 쓰지 않는다(FBX 동작은 남김).
- 대역: `Escape/WitchFinaleStage.cs`(새) — `Choose`·`Arrange`(순수 계산), 꺼진 부모 아래 복제 + `StripToVisuals`(RequireComponent 순서를 지켜 Transform·Animator·Renderer·MeshFilter만 남김, 이름표 삭제), 괴물 `GrabKill` 0.45에서 멈춤·쿠키 `Held`로 소켓에 매달림·남는 쿠키 반원 `Idle`, 실제 캐릭터 매 프레임 숨김, 밟는 순간 몸 조각 + 쿠키 가루. 같은 사람의 쿠키·괴물(오프라인 시험)도 둘 다 세운다.
- 카메라: `Camera/WitchRevealCamera.cs` — `FramePose`·`LowAnglePose`·`StompPose`·`EndPose`·`FinaleFadeAlpha`(순수 계산), 화각은 연출 동안만(끝나면 되돌림), 테이크 1·2에서 카메라와 대역·밑창·마녀 사이를 가리는 맵 물체를 숨겼다가 밟는 순간 되돌림(`OccluderCandidates` — 맵 안 배경 나무·소품 포함, 땅·넓은 바닥·FarBackdrop 제외). 예전 `ShoulderPose` 삭제. `Camera/CutsceneFade.cs`(새) 검은 화면.
- 그 밖: `Escape/WitchShatter.cs`(충격점 = 밟은 곳, `WaveSpeed` 60 → 120), `Escape/WitchPath.cs`(`FarBackdropName`), `ColorTag/CookieLifeStatePresenter.cs`(연출 중 실제 몸 가루 생략, 가루 정보 공개), `Escape/MonsterEscapeState.cs`(조각 색 공개), `Editor/Escape/WitchModelSetup.cs`(TargetHeight 270 + 맵 5개 `WitchPresenter.height` 270 — 다시 설치함), `Editor/Maps/WitchBackdropBuilder.cs`, `Lobby/LobbyController.cs`(`GameVersion` 5). FarGround는 그대로.
- 시험: `WitchFinaleTests` +8(시각표·판정, 밟기 각도, 카메라 3테이크 자리·화면 안, 검은 화면, 대역 고르기·배치, 복제 정리(쿠키·괴물), 모델 3배) + 맵 5개 키 270 확인, `Request1011Tests` 시각표·모델 다리 본 갱신(어깨 너머 시험 삭제).

**검증**
- 컴파일 오류·경고 0. EditMode 전체 321개 중 실패 1개 = `MapCompactTests` CursedCandyCarnival(§23.9와 같은 것, 맵을 다시 만들 예정이라 그대로 둠).
- Play Mode(CandyForest, 오프라인 + 괴물 1, 공통 시계 촬영 — `images/r1009/s24_play_ta.jpg`·`s24_play_purge.jpg`):
  - **① 스파이 탈출 → 쿠키 남음 → 타임어택 시간 끝**: 도착까지 각자 플레이(조작 가능) → 도착 순간 조작 정지·검은 화면 → 대역 2(괴물이 쿠키를 든 채, 실제 캐릭터 렌더러 0) → 로우 앵글로 뒤로 빠지며 마녀 얼굴 → 테이크 2 화각 86°, 밑창 높이 50 → 34 → 16 m로 내려와 화면을 덮음 → 도착 + 10초 검은 화면·쿠키 사망 확정·맵 106개 박살 → 정면 위 밟고 선 마녀·파편 → 도착 + 15.6초 결과 화면(`Escape mode ended: WitchStrike`), 화각 60°·조작 복귀.
  - **② 쿠키 탈출 → 스파이·괴물 남음 → 처단**: 다가옴 장면 → 도착 3테이크(스파이 대역을 괴물 대역이 듦) → 스파이 사망·박살 → 결과(같은 시각표).
  - 콘솔 오류·경고 0, 박살 순간 최저 77~107 fps.
- 처음 촬영에서 맵 소품(배경 나무·롤리팝·버섯)이 테이크 1 뒤쪽과 테이크 2를 가려서 가림막 숨기기를 넣고 다시 확인했다.

**남은 것**: Y9 멀티 확인(사용자) — 여러 화면이 같은 대역 배치·같은 순간 밟기·결과를 보는지, 괴물 1인칭인 사람 화면에서도 괴물 대역이 보이는지.



---

# 25. 2026-10-15 게임 구성 개편 — 사분면 맵 · 건물 4곳 · 탈출구 4개 중 2개 · 마녀 타이머 · 무지개 상자 · AI 복제 · 새 아이템/스킬 (단계 G0~G17) — ✅ G0~G15 완료(결과 §25.9), G16·G17 대기

> 상태: **확정(2026-10-15, G0 ✅)** — G1부터 구현. 맵 그림(이해 확인용, 2026-10-15): `images/r1015/map_all.jpg`, `images/r1015/map_<Map>.png`.

## 25.1 요청 정리

| # | 요청 | 지금 |
|---|---|---|
| 1 | 색칠 기능 제외 | 60초 색칠(변장) 단계 → 괴물 합류 |
| 2 | 최대 5명(4~5명). 인원에 따라 괴물·쿠키가 늘던 인원표 삭제 | 4~8명, 인원표(7~8명 괴물 2) |
| 3 | 방 설정(로비 방 만들기·대기실 방장 설정)에서 스파이 0~1명 | 5명 이상이면 스파이 1명 자동 |
| 4 | 캐릭터 4종(마카롱 할아버지·쿠키신사·에이드공주·마들렌잉어)이 색상 A/B/C 고르기를 대체, 중복 선택 불가. 모델은 나중에 | 같은 몸에 재질만 바꾸는 스킨 3종(중복 허용) |
| 5 | 일반 상자 쿠키 1인당 8개, 스파이 상자 스파이 1인당 5개(스파이 없으면 0개) | 일반 = 필요 재료 × 3, 스파이 = 스파이 × 2 |
| 6 | 게임 시간(기본 10분) 없앰 | 방 제한시간 10~40분, 끝나면 탈출 실패 |
| 7 | 사분면마다 건물 1곳(4곳). 건물에 맞는 재료를 넣어 "가동" → 모두 가동되면 동서남북 탈출구 4개 중 2개가 무작위로 열림 | 맵마다 탈출 장치 1개, 탈것을 타고 출발 |
| 8 | 활성 건물 수는 생존자 수에 따라(예전 "쿠키 2명 → 재료 3개, 3명 → 4개" 느낌 그대로) | 필요 재료 = 쿠키 수 |
| 9 | 건물에 필요한 재료는 생존자(쿠키)에게만 보인다. 스파이는 모르고, 상자에서 꺼내도 무슨 재료인지 모른다 | 모두 보인다 |
| 10 | 재료 넣기 E 10초, 중간에 멈추면 게이지가 매우 천천히 줄어듦 | E 2초, 떼면 0으로 |
| 11 | 건물 안에는 동·서·남·북 4방향 문 | — |
| 12 | 한 명이라도 탈출하면 마녀 타이머 시작, 타이머가 끝나면 게임 끝, 모두 나가면 바로 끝 | 스파이 로켓 발사 → 타임어택, 쿠키 모두 탈출 → 처단 |
| 13 | 맵의 AI가 모두 사라짐(Q1 — 탈출구가 열리는 순간) | — |
| 14 | 쿠키는 탈출구가 열리면 위치를 적외선 투시처럼 본다. 괴물도 탈출구 위치를 본다 | — |
| 15 | 마녀 시간에 무지개 상자 1개가 무작위 장소에 생김 → 헬리콥터 모자 → 쓰면 탈출구까지 자동 비행. 괴물이 상자를 부술 수 있음 | — |
| 16 | 괴물: 스킬 2개 = 돌진(있음) + 소음폭탄 설치(스턴, 건물 수리 때 터지며 비상벨). 무지개 상자 부수기. 탈출구 위치 보임 | 돌진만 |
| 17 | 괴물 모니터실(1분 쿨타임)·최단 루트 | **보류** |
| 18 | AI: 생존자·스파이 1인당 10마리가 판 시작부터 맵에 깔림(Q5), 녹음기를 붙인 내 AI가 내 목소리를 냄(Q6). 춤·괴물 무시 동작은 **보류** | — |
| 19 | 쿠키 상자 아이템: 건물 재료, 방해용 접착 목소리 녹음기, 호박마차(무작위 이동), 인라인스케이트(5초, 이동속도 +100%) | 재료 + 뿅망치 |
| 20 | 스파이 상자: 수리키트, 해체용 도구, 스턴건, 망치, 색깔 물풍선, 함정(감옥 풍선 — 맞은 쿠키·괴물이 일정 시간 풍선에 갇힘) | 스턴건 + 물풍선 |
| 21 | 스파이 1인용 로켓: 맵 안 무작위 위치. 수리키트 2번으로 고쳐 탈출. 못 하면 아웃. 자기 로켓 위치를 투시로 본다. 스파이가 탈출해도 마녀 타이머 시작 | 맵마다 고정 위치, 재료 2개(쿠키 재료를 훔쳐서) |
| 22 | 맵 5개(캔디숲·진저브레드 마을·초콜릿 공장·베이커리·놀이공원)를 사분면 + 가운데 술래방 구조로. 진저브레드 룬·캔디숲 캔디는 꽂는 자리별 색 고정 | 맵마다 다른 구조 |

## 25.2 지금 코드(읽은 결과) — 바뀌는 곳

| 영역 | 파일 | 지금 동작 | 개편 |
|---|---|---|---|
| 인원·역할 | `Core/GameSettingsSO.cs` | `maxPlayers 8`, `roleTable`(인원별 괴물 수), `spyMinPlayers 5`, `MaxCookieCount` | 4~5명, 괴물 늘 1명, 스파이는 방 속성(0~1). `roleTable` 삭제 |
| 방 설정 | `Lobby/RoomSettingField.cs`(Kind: Players·TimeLimit·TimeAttack), `Lobby/RoomSettingsAuthority.cs`, `GameManager/RoomSettingsMenu.cs`, `Lobby/LobbyController.cs`(방 만들기) | 인원·제한시간·타임어택·지역 | 인원·**스파이 수**·**마녀 타이머**·지역. 제한시간 칸 삭제 |
| 스파이 뽑기 | `Lobby/GameStartAuthority.PickSpies` | `SpyCountFor(인원)` | 방 속성 `RoomSpyCount` |
| 스킨 | `Unit/SkinCatalogSO.cs`, `Lobby/PlayerSkinSelector.cs`, `Unit/PlayerSkinApplier.cs` | 재질 3개, 중복 가능 | 캐릭터 4종(모델 프리팹), 중복 불가(방장 확인) |
| 색칠 | `ColorTag/*`(`PaintPhaseController`, `PlayerPaintCanvas`, 붓 UI), `Monster/GamePhaseStarter.cs` | 맵 시작 60초 색칠 | 단계·UI 삭제. 색깔 물풍선이 몸을 칠하므로 `PlayerPaintCanvas.ForceFillColor`만 남긴다 |
| 괴물 합류 | `Monster/MonsterLobbyWaitController.cs`, `Monster/MonsterJoinController.cs`, `Core/NetHold.cs` | 괴물은 대기실에서 60초 기다렸다 혼자 맵으로(NetHold로 메시지 보관) | 모두 함께 맵으로, 괴물은 **술래방에서 시작**(§25.3 Q2) |
| 단계 | `Core/GamePhaseState.cs` | Lobby·Paint·AwaitingMonster·Hunt·TimeAttack·Result | Lobby·**Prepare**·Hunt·TimeAttack·Result |
| 게임 시간 | `MonsterJoinController`(GameEndTime), `EscapeRules`(EndTimeUp), `RoomState.TimeLimitSeconds`, HUD 남은 시간 | 제한시간이 끝나면 탈출 실패 | 삭제 |
| 판정 | `Escape/EscapeRules.cs`, `Monster/GameRuleController.cs` | 타임어택(로켓) + 처단(쿠키 모두 탈출) 두 길 | 첫 탈출 → 마녀 타이머 한 길. 모두 끝나면 바로 끝 |
| 탈출 상태 | `Escape/EscapeState.cs`(v4, Room Prop byte[]) | 장치 칸·로켓 칸·상자·아이템·탈출·탑승 | v5: 건물·탈출구·로켓 자리·무지개 상자·소음폭탄·AI 복제·수리 게이지 추가 |
| 방장 규칙 | `Escape/EscapeAuthority.cs` | `Initialize`(칸·상자·아이템 배치), Install/Steal/RocketInsert/Exit… | 건물 수리(10초·감소), 탈출구 열기, 새 아이템·스킬 요청 |
| 칸 계획 | `Escape/RecipePlanner.cs`, `Escape/Data/EscapeRecipeSO.cs` | 칸 모드/개수 모드, 로켓 몫 보장 | 건물 4곳 × 재료 1종(맵 SO에 고정) — 단순해짐 |
| 장치 | `Escape/EscapeDevice.cs` + 맵별 `Sequences/*`(오븐·롤러코스터·기차·룬 제단·케이크 로켓) | 장치 1개, 완성 → 탈것 출발 | **건물 4개**(`QuadrantBuilding`) + **탈출구 4개**(`EscapeGate`). 맵별 탈것 연출은 쓰지 않는다(§25.7) |
| 로켓 | `Escape/SpyRocket.cs` | 맵에 1개 고정, 재료 칸 2 | 후보 자리 중 무작위, 수리키트 2번 |
| 상자 | `Escape/MaterialChest.cs`, `EscapeManager.chestAnchors` | 열면 아이템 1개 | 그대로 + 개수 규칙 변경, 스파이에게 재료 이름 숨김 |
| 도구 | `Escape/ToolUser.cs`, `ToolHitReceiver.cs`, `Data/ToolSO.cs`(Hammer·StunGun·WaterBalloon) | 3종 | + 감옥 풍선·해체 도구·녹음기·호박마차·스케이트·수리키트·헬리콥터 모자 |
| 길게 누르기 | `Interaction/HoldProgress.cs`, `CharacterInteractor.cs` | 떼면 진행 0, 각자 화면에서만 잼 | 건물 수리만 **방장이 진행을 들고 있는** 별도 방식(§25.5 E) |
| 괴물 | `Monster/MonsterController.cs`, `MonsterTentacleDash.cs` | 돌진(좌Shift) | + 소음폭탄 설치, 무지개 상자 부수기, 술래문 통과 |
| 마녀 | `Escape/WitchTimeline.cs`, `WitchPresenter.cs`, `Camera/WitchRevealCamera.cs` | 로켓 → 마녀 등장 → 타임어택 / 처단 | 앞 샷 = 첫 탈출 지점. 처단 길 삭제(타임어택 하나로) |

## 25.3 질문과 답(2026-10-15 사용자 답 반영)

사용자가 표에 적은 답은 아래 "결정"으로 정리했고, 원문은 §25.3.3에 그대로 남겼다. 답이 없던 질문은 권장안 그대로 확정.

| Q | 질문 | 결정 |
|---|---|---|
| Q1 | AI가 사라지는 때 | ✅ **탈출구가 열리는 순간**(활성 건물 모두 가동) — 권장안 |
| Q2 | 색칠이 없어진 뒤 괴물 출발 | ✅ 모두 같이 맵으로, 괴물은 **술래방**에서 시작, 술래문은 **15초** 뒤 열림 — 권장안 |
| Q3 | 활성 건물 수 | ✅ **쿠키 수 + 1(최대 4)**, 쓰지 않는 건물은 처음부터 가동 — 권장안 |
| Q4 | 판이 끝나지 않을 때 | ✅ 안전 상한 **30분** → 마녀 타이머 강제 시작 — 권장안 |
| Q5 | 생존자 스킬·AI 소환 | ✅ **AI는 판 시작 때부터 맵에 깔려 있다**(소환 스킬 아님). **생존자 스킬 1개는 아직 정하지 않음** → 스킬 칸만 비워 둔다 |
| Q6 | 접착 목소리 녹음기 | ✅ **게임 시작 전 5초 동안 내 목소리를 녹음**할 수 있다. 녹음기를 쓰면 **내 AI 한 마리**가 일정 시간 동안 **그 녹음된 목소리를 내며 돌아다닌다** (세부 R1·R5·S2) |
| Q7 | 호박마차 | ✅ **맵 안 무작위 지점**으로 이동(후보 자리·방장 선택 아님). **오브젝트에 끼면 안 된다** |
| Q8 | 해체용 도구 | ✅ 가동된 건물 앞 **E 20초** → 재료 1개 빼냄, 1회용 |
| Q9 | 수리키트 | ✅ 수리키트 = **스파이의 만능 재료**(로켓의 어느 칸이든 채움, 예전 공구상자 D18). **일반 상자 1개 + 스파이 상자 1개 고정**. 쿠키가 일반 상자 수리키트를 먼저 써 버리면 스파이는 **진짜 재료를 로켓에 붙여야** 한다 (세부 R3·R4) |
| Q10 | 일반 상자 내용 | ✅ 활성 건물 재료 각 2개(권장안), **스케이트 50% · 호박마차 30% · 녹음기 50%** 확률 (세부 R5) |
| Q11 | 헬리콥터 모자·스파이 탈출 | ✅ 모자를 들고 **E** → **점점 날아올라 맵 밖으로 나가면 탈출**(탈출구로 가지 않는다). 쿠키·스파이 모두 쓸 수 있다. 날아오르는 동안 **일정 높이 안이면 술래가 잡아 부술 수 있다** (세부 R6) |
| Q12 | 무지개 상자 부순 뒤 | ✅ 다시 생기지 않음, 괴물 E 3초 — 권장안 |
| Q13 | 캐릭터 4종 · 5명 | ✅ 남은 캐릭터 자동 배정, 괴물은 캐릭터 없음 — 권장안 |
| Q14 | 마녀 타이머 길이 | ✅ 타임어택 방 설정(1~10분, 기본 1분)을 "마녀 타이머"로 — 권장안 |
| Q15 | 소음폭탄 | ✅ 최대 3개·반경 4 m 스턴 2초·비상벨·위치 표시 5초. **쿨타임 20초는 폭탄이 터진 뒤부터** 돈다 (세부 R7) |
| Q16 | 감옥 풍선 | ✅ 쿠키 4초, 괴물 3초 — 권장안 |
| Q17 | 모자 비행 중 잡힘 | ✅ Q11로 대체(일정 높이 안이면 잡힘) |

## 25.3.1 2차 질문과 답(2026-10-15 사용자 답 반영)

| R | 질문 | 결정 |
|---|---|---|
| R1 | AI가 두 종류인가 | ✅ **한 종류**(R5 답): 판 시작 때 쿠키·스파이 1인당 **10마리**가 그 사람 모습으로 맵에 깔린다. 녹음기는 새 AI를 부르지 않고 **내 AI 중 한 마리에 붙는다** |
| R2 | 녹음 장소 | ✅ 대기실 5초 녹음 버튼, 안 하면 기본 목소리 — 권장안 |
| R3 | 스파이 로켓에 붙이는 재료 | ✅ 로켓 칸은 **수리키트 또는 아무 건물 재료** — 권장안 |
| R4 | 쿠키에게 수리키트 | ✅ 쿠키에게 **만능 재료가 아니다**. 맵에 **수리키트가 필요한 건물**이 있으면(베이커리·놀이공원의 "공구함" 건물) 쿠키가 그 건물에 쓴다 → 스파이 몫이 줄어든다. 스파이가 로켓에 넣은 재료·수리키트는 **빈 상자에 다시 생기므로**(지금 `RespawnInEmptyChest`) 쿠키 재료가 모자랄 일은 없다 |
| R5 | 확률 기준 | ✅ **상자를 열었을 때 그 아이템이 나올 확률**(스케이트 50%·호박마차 30%·녹음기 50%) — 계산 방식은 §25.3.2 S1 |
| R6 | 모자 비행 | ✅ 40 m까지 떠오른 **뒤 수평(X·Z)으로 날아가 맵 밖 경계를 넘으면 탈출**. 떠오르는 낮은 구간에서 잡힐 수 있음 — 세부 S3 |
| R7 | 소음폭탄 | ✅ 3칸, 터진 뒤 20초에 칸이 다시 참. **술래가 자기 폭탄을 E로 제거**할 수 있고, 제거해도 **같은 20초** 쿨타임 |
| R8 | 스파이 상자 나머지 | ✅ **수리키트 1 + 해체 도구 1 고정**, 나머지 3개는 스턴건·망치·색깔 물풍선·감옥 풍선 중 **겹치지 않게 3종** |
| R9 | 탈출구 모양 | ✅ 지금은 **테스트 맵**으로 시험. 게임이 어느 정도 완성되면 제대로 된 맵(모양은 그때) |
| R10 | 스파이가 탈출구로 | ✅ 안 됨(로켓·모자만) — 권장안 |

## 25.3.2 3차 질문 — ✅ 2026-10-15 모두 권장안으로 확정

| S | 질문 | 결정(권장안) |
|---|---|---|
| S1 | 확률 합이 130%(50+30+50)라 상자 하나에서 셋이 동시에 나올 수 없다. 재료가 들어가지 않은 상자를 열었을 때 어떻게 정할까 | **비율로 나눔(5 : 3 : 5)** — 재료가 없는 상자는 반드시 셋 중 하나가 나오고, 스케이트 38% · 호박마차 23% · 녹음기 38%. (다른 안: 차례로 굴림 — 스케이트 50% → 아니면 호박마차 30% → 아니면 녹음기 50% → 아니면 빈 상자: 실제 50% · 15% · 17.5% · 빈 17.5%) |
| S2 | 녹음기를 쓰면 붙는 AI는 어느 것이고, 붙은 AI는 무엇을 하나 | 남아 있는 **내 AI 중 무작위 1마리**에 붙어, **30초** 동안 맵을 천천히 걸어 다니며 내 녹음을 3D로 반복 재생 → 끝나면 그 자리에 다시 선다(AI는 남음). 내 AI가 하나도 없으면(모두 잡힘·탈출구 열림) 쓸 수 없다 |
| S3 | 모자 수평 비행은 누가 방향을 정하나 | **본인이 WASD로 조종**(높이는 40 m 고정, 초당 10 m). 맵 경계(사분면 바깥 벽 + 10 m)를 넘으면 탈출. 40 m에 닿기까지(20초) 조작 불가, 처음 3초(발 6 m 아래)만 잡힐 수 있음 |
| S4 | "공구함" 건물 재료 = 수리키트인가 | **같은 아이템**(지금 `Toolbox` 그대로 — 화면 이름만 수리키트). 베이커리·놀이공원은 공구함 건물이 활성이면 상자에 공구함(수리키트) 2개가 재료로 더 들어간다 |

**작업 중 정한 것**(2026-10-15 사용자 확인)
- ✅(사용자 결정) 첫 탈출 때 마녀 등장 연출(앞 샷 3초 + 등장 10초, 조작 멈춤)은 그대로 두고, **마녀 타이머는 연출이 끝난 뒤부터 흐른다**. 지금도 판정 시각(`TimeAttackEnd = 등장 + 10초 + 타이머`)은 연출 뒤부터지만, 화면 남은 시간(`EscapeHud`)이 첫 탈출 순간부터 "타이머 + 13초"로 줄어들어 보였다 → 연출 중에는 숨기고, 연출이 끝나는 순간 정확히 타이머 값부터 센다. 무지개 상자도 연출이 끝나는 순간 나타난다.
- ✅(사용자 결정) 스파이도 무슨 재료인지 모르는 채로 건물에 재료를 넣을 수 있다. **그 건물 재료가 아니면 넣을 수 없다**(방장 검사 — 지금 `Install`의 `slot.Allows`와 같음). 넣을 수 있으면 쿠키가 넣은 것과 같다.
- ✅ 스파이가 맞지 않는 재료를 들고 있어도 **재료를 든 스파이에게는 모든 미가동 건물에 E 아이콘**이 뜨고, 누르면 10초를 기다리지 않고 바로 "맞지 않는 재료" 안내(맞으면 10초 수리). 쿠키는 지금처럼 맞는 건물에서만 E가 뜬다.
- ✅ 테스트 맵 5개는 **배치가 모두 같고** 바닥·소품 색과 재료 종류만 다르다.
- ✅ 결과 화면 규칙 그대로.
- ✅ 테스트 맵: 사분면 약 60 m, 단순 도형 + 테마 색.

## 25.3.3 사용자 답 원문(2026-10-15)

> | Q5 | 생존자 스킬 1개는 무엇인가(목록에 이름이 없다) | **AI 복제 소환**(Q키, 쿨타임 5초, 1인당 최대 10마리) | - 아니다. ai는 처음부터 맵에 깔려있어야 된다.
> 생존자 스킬 1개는 아직 정하지 않았다.
> | Q6 | "방해용 접착 목소리 녹음기" 동작 | 바닥에 놓으면 **녹음된 쿠키 발소리·목소리를 반복**(30초)해 괴물을 끌어들이고, 밟은 괴물은 **2초 끈끈이(느려짐 50%)** | - 그게 아니다. 게임 시작전에 5초동안 녹음이 가능하며, ai 복제 소환을 했을 때 ai는 일정 시간동안 그 녹음된 목소리를 내면서 다닌다.
> | Q7 | 호박마차 "무작위 이동" | 쓰면 1초 뒤 **맵 안 무작위 안전 지점으로 순간이동**(술래방·건물 안 제외, 방장이 지점 결정) | -> 방장이 지점 결정하지 않는다. 맵 안 무작위 지점으로 이동한다. (오브젝트에 끼는 현상은 없어야된다.)
> | Q8 | 해체용 도구 | 스파이가 가동된 건물 앞에서 **E 10초 → 그 건물 재료 1개를 빼냄**(예전 맨손 훔치기 10초를 이 도구로 옮김). 쓰면 사라짐(1회) | -> E 20초로 설정한다.
> | Q9 | 스파이 상자 5개에 아이템 7종 | **수리키트 2개 고정 + 나머지 3개는 해체 도구·스턴건·망치·색깔 물풍선·감옥 풍선 중 무작위(중복 없음)** | -> 수리키트는 스파이에게는 만능 아이템으로 사용하게 되어있었다. 그렇기에 일반상자에서 1개를 확정적으로 나오도록 설계 되어 있었던거로 기억한다. 그래서 일반상자에서 1개, 스파이 상자에서 1개를 고정으로 한다. (만약, 쿠키가 수리키트를 일반상자에서 꺼내서 썼다면, 수리키트로 사용하는게 아닌, 직접 재료를 써서 로켓에 부착해야된다.)
> | Q10 | 일반 상자 8개/쿠키 안의 내용 | 활성 건물 재료 각 **2개**, 스케이트·호박마차·녹음기 각 **쿠키 수만큼**, 나머지 빈 상자. 스파이가 있으면 수리키트 **1개 추가**(일반 상자에서도 나옴) | - 스케이트 나올 확률 50% 호박마차 나올 확률 30% 녹음기 50%로 한다.
> | Q11 | 스파이도 탈출구로 나갈 수 있나 | **헬리콥터 모자로만 가능**, 걸어서는 탈출구 불가(예전 D35 유지) — 아니면 탈출구도 허용 | - 아니다. 헬리콥터 모자를 쓰면 탈출구쪽으로 가는 형태가 아닌, 헬리콥터 모자를 들고 E키(상호작용키) 를 누르면 점점 날아 오르면서 맵밖으로 나가 탈출을 성공하도록 한다. 하지만, 술래가 스파이 또는 쿠키가 날아오를 때 일정 높이 안에 있으면 잡아서 쿠키를 부술수도 있다.
> | Q15 | 소음폭탄 수치 | 최대 **3개** 설치, 쿨타임 **20초**, 반경 **4 m 스턴 2초**, 터지면 비상벨(괴물에게 2D, 쿠키에게 3D) + 괴물에게 그 건물 위치 표시 5초 | - 소음폭탄은 터진 후 쿨타임이 돌도록 한다.
> | Q17 | 헬리콥터 모자 비행 중 잡힘 | 비행 중에는 **잡히지 않는다**. 열린 탈출구 중 가까운 쪽으로 날아가 도착하면 탈출 | -> Q11에서 답변함.
> | R4 | 쿠키가 수리키트를 "쓴다"는 것은 무엇에 쓰는 것인가 | 쿠키는 수리키트를 **아무 건물의 재료 대신** 넣을 수 있다(만능 재료) — 그래서 쿠키가 먼저 쓰면 스파이 몫이 줄어든다 | - 아니다. 쿠키입장에서는 수리키트는 만능재료가 아니다. 쿠키 입장에서 만약에, 맵에서 수리키트가 필요한 곳이 있다면, 쓰게 되면, 스파이는 수리키트를 2번을 써야되는데 1번밖에 못쓰니 줄어든다. 만약, 스파이가 수리키트를 썼다면, 게임 룰 특성상 스파이가 쓴 재료는 다시 상자에 리스폰이 되기에 재료가 부족할 일은 없다.
> | R5 | 확률 50%·30%·50%는 무엇 기준인가 | **쿠키 1명마다 따로** 굴린다 — 예: 쿠키 3명이면 스케이트 3번(각 50%), 호박마차 3번(각 30%), 녹음기 3번(각 50%) | - 아니다. 확률은 상자에서 아이템이 나올 확률이다. 녹음기는 썼을 때 지금 소환되어있는 나의 AI 중 한마리한테 녹음기가 부착이 된다.
> | R6 | 모자 비행 수치 | 초당 **2 m**로 떠오름, 발이 **6 m**(지금 괴물 잡기 최대 높이 `maxGrabHeight`) 아래인 **처음 3초** 동안 잡힐 수 있음, **40 m**에 닿으면 탈출. 무지개 상자는 마녀 타이머 때만 생기므로 모자도 그때만 | - 아니다. 높이 40m에 떠올랐을 때 탈출이 아닌, 40m 떠오르고 나서 X축이던 Z축이던 비행을 한 후 일정 맵 밖을 벗어나면 탈출이라고 정한다.
> | R7 | 소음폭탄 "터진 뒤 쿨타임" | 폭탄 **3칸**: 놓으면 한 칸이 빔 → 그 폭탄이 **터진 뒤 20초**에 그 칸이 다시 참. 터지지 않은 폭탄은 판 끝까지 남는다 | -> 술래가 제거하고싶으면 제거 할 수 있어야된다. 제거는 상호작용 키를 사용하여 제거하도록한다. 제거 됐을 때는 쿨타임 20초가 동일하게 작동하도록 한다.
> | R8 | 스파이 상자 5개 중 수리키트 1개 뒤 나머지 4개 | 해체 도구·스턴건·망치·색깔 물풍선·감옥 풍선 5종 중 **겹치지 않게 4종 무작위** | 해체 도구도 하나 필수로 넣어두고, 나머지 3개는 겹치지 않게 무작위로 한다.
> | R9 | `게임룰.txt`의 "생존자는 로켓, 기차, 포탈" — 탈출구 모양 | 탈출구는 걸어 들어가면 탈출. **모양만 맵 테마**(캔디숲 = 케이크 로켓 문, 공장 = 기차 문, 진저브레드 = 포탈 문 …)로 사용자 3D에 맡긴다 | 일단 각 테스트 맵을 만들어서 시험을 하도록 한다. -> 게임 전반적으로 어느정도 완성이 됐다 싶으면 제대로 된 맵을 구현 할 예정.

## 25.4 새 판 흐름

```
대기실: 캐릭터 고르기(중복 불가) · 5초 목소리 녹음(선택) · 가마솥으로 괴물 1명 · 방 설정(인원 4~5 · 스파이 0~1 · 마녀 타이머)
 └ 시작 → 모두 같은 맵으로(색칠 없음) · 각자 녹음을 방에 보냄
준비(15초): 괴물은 술래방 안(술래문 잠김), 쿠키·스파이는 사분면에 흩어져 시작. 상자가 나타나고 AI(1인당 10)가 맵에 깔린다
사냥: 상자에서 아이템 → 건물(활성 N곳)에 재료 넣기(E 10초) · 녹음기를 내 AI에 붙여 목소리 미끼 · 아이템 · 괴물 돌진/소음폭탄
 ├ 스파이: 수리키트(만능)·건물 재료 2개로 무작위 위치 로켓 수리(투시로 위치 보임) → 탑승 = 탈출
 └ 활성 건물이 모두 가동 → 탈출구 4개 중 2개 열림(쿠키·괴물에게 투시) · AI 모두 사라짐
첫 탈출(쿠키가 탈출구로 · 스파이가 로켓으로 · 누구든 모자로) → 마녀 타이머 시작
 ├ 마녀 등장 연출(앞 샷 3초 → 등장·돌아섬·얼굴·복귀 10초) → 마녀가 걸어옴
 ├ 무지개 상자 1개가 무작위 장소에(괴물이 부술 수 있음) → 헬리콥터 모자 → E로 40 m 떠오름 → 수평 비행으로 맵 경계를 넘으면 탈출(낮을 때 잡힐 수 있음)
 └ 타이머 끝 → 도착 3테이크(§24) → 남은 쿠키·스파이·괴물 박살 → 결과
괴물이 아닌 사람이 모두 탈출·잡힘 → 바로 결과
```

## 25.5 상세 설계

### A. 인원·역할·방 설정
- `GameSettingsSO`: `maxPlayers 5`, `minPlayers 4`, `defaultPlayers 4`. `roleTable`·`spyMinPlayers`·`SpyCountFor` 삭제, `MonsterCountFor` → 늘 1. 새 값 `maxSpies 1`, `defaultSpies 0`. `MaxCookieCount`(칸 수 계산용)는 건물 4곳 고정이라 삭제.
- 방 속성 새 키 `RoomSpyCount`(int, Session, Master). `RoomTimeLimit` 삭제, `TimeAttackDuration`은 그대로(화면 이름만 "마녀 타이머").
- `RoomSettingField.Kind`: `Players`, `SpyCount`, `WitchTimerMinutes`(= 예전 TimeAttack). `TimeLimitMinutes` 삭제. 로비 방 만들기 창·대기실 방 설정 창의 제한시간 줄 → 스파이 수 줄로 바꾼다(문구는 씬에서 `\uXXXX`).
- `RoomSettingsAuthority.Request(players, spies, witchMinutes, region)` — 이벤트 배열 순서 변경. 스파이 수는 0~`maxSpies`, 그리고 쿠키가 최소 2명 남게(4명 방 + 스파이 1 = 쿠키 2명) 맞춘다.
- `GameStartAuthority.PickSpies(RoomSpyCount)`.

### B. 캐릭터 4종(중복 불가)
- `SkinCatalogSO` → **`CharacterCatalogSO`**(SO 이름 변경, 같은 자리): 항목 = `id`, `displayName`(에셋 입력), `portrait`(버튼 그림), `modelPrefab`(겉모습만 — 메시·뼈·Animator Avatar), `fallbackMaterial`(모델이 오기 전 임시 색).
- 쿠키 프리팹 구조는 그대로 두고, 겉모습 자식(`Mesh_0`)만 고른 캐릭터 모델로 바꿔 끼운다(`CharacterModelApplier`, 예전 `PlayerSkinApplier` 대체). 4종이 같은 뼈 이름·같은 Animator 컨트롤러를 쓰는 것이 조건(§25.6) — 다르면 캐릭터마다 Avatar를 둔다.
- 선택: 본인이 `SkinIndex`를 쓰는 건 그대로, **방장이 겹침을 확인**해 늦게 고른 사람의 값을 되돌린다(`RoomPropertyGuard`와 같은 방식). 버튼은 다른 사람이 고른 캐릭터를 회색으로.
- 시작 때 쿠키·스파이 중 안 고른 사람·겹친 사람에게 남은 캐릭터를 방장이 배정(Q13). 괴물은 대상 아님.
- 모델이 오기 전에는 지금 쿠키 몸 + 임시 색 4개로 동작한다.

### C. 색칠 제거 · 시작 흐름(Q2)
- 단계: `GamePhase.Paint`·`AwaitingMonster` → **`Prepare`**. Room Prop `PaintPhaseEndTime` → **`PrepareEndTime`**(시작 버튼이 씀 = 지금 + 로딩 여유 + 15초), `MonsterJoined` 삭제(Prepare가 끝나면 Hunt).
- 괴물도 쿠키와 함께 `LoadLevel`로 맵에 간다 → `MonsterLobbyWaitController`·`NetHold`·`MonsterJoinController`의 "혼자 늦게 로드" 경로 삭제. 괴물은 `PlayerSpawner`가 `Spawn_Monster`(술래방 안)에 만든다.
- 술래방 문 4개(`MonsterDoor`): 쿠키·스파이 몸은 막고 괴물만 지나간다(괴물 본인 화면에서 문 충돌체를 `Physics.IgnoreCollision`). Prepare 동안은 괴물도 막힌다.
- 색칠 UI·붓 커서·팔레트 패널·`PaintPhaseController`·`PaintColliderUpdater`를 맵에서 뺀다. `PlayerPaintCanvas`는 색깔 물풍선의 `ForceFillColor`용으로 남긴다(입력·스탬프 동기화 코드 삭제).
- 결과 화면·관전·잡기 규칙은 그대로.

### D. 게임 시간 삭제 · 판정
- `GameEndTime`·`RoomTimeLimit`·`RoomState.TimeLimitSeconds`·HUD 남은 시간 표시 삭제. 마녀 타이머가 돌 때만 남은 시간을 띄운다.
- `EscapeRules.Evaluate` 새 규칙:
  1. 괴물이 아닌 사람(쿠키·스파이)이 모두 탈출·잡힘 → `EndAllResolved`(마녀 타이머 중이어도 바로).
  2. 마녀 타이머 끝 → `StrikeWitch` → 도착 3테이크(§24) → `EndWitchStrike`.
  3. 안전 상한(Q4)이 지나면 방장이 마녀 타이머를 강제로 시작.
- `WitchMode.Purge` 삭제(처단 길은 첫 탈출 = 타이머 하나로 합친다). `WitchTimeline`의 앞 샷 시작 = `FirstEscapeAt`, 앞 샷 위치 = 첫 탈출 지점(탈출구 / 로켓).
- 새 Room Prop `FirstEscapeAt`(double)·`FirstEscapePoint`(Vector3) — 방장이 첫 탈출을 승인하는 순간 `WitchMode`·`WitchAppearAt`·`TimeAttackEndTime`과 함께 한 번에 쓴다(지금 `TryLaunchRocket`과 같은 자리).
- 마녀 박살 때 남은 쿠키·스파이·괴물 모두 사망(지금 타임어택과 같음).

### E. 건물 4곳(`QuadrantBuilding`) — 재료·10초 수리·감소
- 맵 SO `EscapeRecipeSO` 단순화: `materials[4]` = 이 맵의 재료 4종(진저브레드 룬 4색, 캔디숲 캔디 4색, 나머지 맵은 재료 4종 — §25.6 표).
- ✅(2026-10-15 결정) **판마다 섞는다**: 판 시작 때 방장이 4개 건물에 재료 4종을 무작위로 하나씩 나눠 준다(상태에 건물별 재료 기록). 꽂는 자리 색(룬·캔디)·건물 위 아이콘은 그 판의 재료를 따른다 — 쿠키는 아이콘으로 보고, 스파이는 판마다 바뀌어 외울 수 없다.
- 판 시작 때 방장이 활성 건물 = `min(4, 쿠키 수 + 1)`(Q3)을 무작위로 고르고, 나머지는 처음부터 가동.
- 수리(재료 넣기): 그 건물 재료를 손에 들고 E를 누르고 있으면 게이지가 10초에 찬다. **진행은 방장이 들고 있다** — 클라이언트는 `RepairBegin(건물)`/`RepairStop(건물)`만 보내고, 방장이 시작 시각과 지금까지의 게이지로 계산한다(누르는 사람 화면은 같은 공식으로 미리 그려서 끊김 없음). 떼면 그 게이지에서 **초당 1% 감소**(10초 게이지가 0이 되려면 100초, "매우 천천히"). 게이지가 차는 순간 방장이 재료를 건물에 넣는다(손에서 사라짐).
- 한 건물에 한 사람만 수리(다른 사람이 누르면 "수리 중" 표시).
- 상태(EscapeState v5) 건물 항목: `Quadrant`, `MaterialId`, `Active`, `Repaired`, `Progress`(0~1, ushort), `ProgressAt`(double, 마지막 변경 시각), `Repairer`(액터, 없으면 0). 클라이언트는 `Progress ± 경과 × 속도`로 그린다 — 매 프레임 보내지 않는다.
- 재료 보이기: 건물 위 아이콘·HUD 목록은 **쿠키에게만**(로컬이 스파이·괴물이면 숨김). 스파이가 든 재료·바닥 재료·상자에서 나온 재료는 스파이 화면에서 **"?" 아이콘·"알 수 없는 재료"**(괴물은 아이템을 볼 일 없음 — 지금처럼).
- 건물 모델은 동·서·남·북 문 4개(사람이 드나드는 열린 문, 상호작용 없음). 수리 자리 = 모델의 `Repair_Point`.
- 가동 연출: 건물 `ESC_Glow` 켜짐 + 소리(지금 `DeviceComplete` 소리 재사용). 맵별 탈것 연출(`Sequences/*`)은 쓰지 않는다.

### F. 탈출구 4개(`EscapeGate`) · 투시
- 맵에 `Exit_N/E/S/W`. 활성 건물이 모두 가동되는 순간 방장이 2개를 무작위로 골라 상태에 쓴다(`OpenExits` 비트 4개).
- 열린 탈출구 문이 열리고(모델 `Door` 회전 또는 사라짐), 안쪽 트리거에 쿠키가 들어가면 `Exit` 요청 → 방장이 거리 확인 후 바로 탈출(탈것 대기·출발 없음). 탈출한 사람은 숨김 + 관전(지금과 같음).
- **투시(`XRayMarker`)**: 대상 렌더러를 한 번 더 그리는 머티리얼(`ZTest Always`, 가장자리 빛, 색 지정) — Built-in RP 셰이더 1개(`TagOfChaos/XRaySilhouette`)를 새로 만든다. 누구에게 보일지는 각자 화면에서 정한다:
  - 열린 탈출구 → 쿠키·괴물(스파이는 탈출구로 나가지 않으므로 보이지 않음, R10).
  - 스파이 로켓 → 그 스파이만.
  - 무지개 상자 → 보이지 않음(찾아야 함). 소음폭탄 → 괴물만.

### G. 마녀 타이머(첫 탈출)
- 첫 탈출을 승인하는 세 곳(탈출구 `Exit`, 로켓 `RocketBoard`, 모자 비행 `HatEscape`)에서 같은 함수 `StartWitchTimer(at, point)`를 부른다(방장, 한 번만). 모자는 마녀 타이머 중에만 생기므로 실제 첫 탈출은 탈출구·로켓뿐이다.
- 마녀 시작 연출(앞 샷 3초 + 등장 10초 동안 조작 멈춤)은 그대로. 앞 샷 카메라는 `FirstEscapePoint`를 본다.
- 무지개 상자(H)는 마녀 등장 연출이 끝나는 순간(= 마녀 타이머가 흐르기 시작하는 순간) 놓는다. 화면 남은 시간도 그때부터 보인다.

### H. 무지개 상자 · 헬리콥터 모자(Q11·R6·S3)
- 맵의 `RainbowSpawn_nn` 후보 중 방장이 1곳(마녀 타이머 시작 때). 상자 모델 = 빛나는 상자(무지개 무늬), 상태: 닫힘 / 열림 / 부서짐.
- 쿠키·스파이: E 2초로 열기 → 모자 아이템이 손에. 괴물: E 3초로 부수기 → 모자 사라짐 + 부서지는 연출. 다시 생기지 않음.
- 모자(`HeliHat`, 한 손): 손에 들고 **E** → 머리에 쓰고 제자리에서 **초당 2 m로 40 m까지 떠오른다**(본인 화면이 몬다, 떠오르는 동안 조작 불가, 프로펠러가 돈다 — 모든 화면). 시작 시각을 상태에 기록해 다른 화면도 같은 높이로 그린다.
- 발이 **6 m** 아래인 처음 3초 동안은 **괴물이 잡을 수 있다** → 잡히면 지금 잡기처럼 부서짐(모자 사라짐). 지금 잡기 높이 검사(`maxGrabHeight` 6 m)를 그대로 쓴다.
- 40 m에 닿으면 **수평 비행**(S3): 높이 고정, 본인이 WASD로 방향, 초당 10 m. 위치는 지금 캐릭터 동기화로 모두에게 보인다.
- **맵 경계**(사분면 바깥 벽 + 10 m)를 넘으면 `HatEscape` 요청 → 방장이 그 사람 위치가 경계 밖인지·비행 시작 뒤 걸린 시간이 가능한지 확인 → 탈출, 몸 숨김 + 관전.

### I. 쿠키 아이템
| 아이템 | 손 | 쓰기 | 효과 |
|---|---|---|---|
| 건물 재료(맵마다) | 두 손 | 건물 앞 E 10초 | §E. 베이커리·놀이공원의 "공구함" 건물 재료 = 수리키트(S4) |
| 접착 목소리 녹음기 | 한 손 | 왼쪽 클릭 | Q6·R5·S2: 남아 있는 **내 AI 중 무작위 1마리**에 녹음기가 붙어 **30초** 동안 맵을 천천히 걸으며 **내 녹음 목소리**(없으면 기본 목소리)를 3D로 반복 → 끝나면 그 자리에 선다. 1회용. 내 AI가 없으면 쓸 수 없다 |
| 호박마차 | 한 손 | 왼쪽 클릭 | Q7: 1초 연출 뒤 **맵 안 무작위 지점**으로 이동. 본인 화면이 맵 바닥(`Ground` 범위)에서 무작위 점을 골라 **바닥 확인 + 캡슐 겹침 검사**(`Physics.CheckCapsule`)를 통과할 때까지 다시 뽑는다(술래방 안은 제외). 방장은 그 점이 맵 안·술래방 밖·비어 있는지만 확인한다 |
| 인라인스케이트 | 한 손 | 왼쪽 클릭 | 5초 이동속도 +100%. `HideOrSeekPlayer` 속도 배율 + 발에 스케이트 모습. 방장 이동 검사(`MaxMoveSpeed`)에 배율 반영 |

- 쿠키에게 수리키트는 만능 재료가 아니다(R4) — 수리키트를 받는 건물(공구함)에만 넣을 수 있다.

**목소리 녹음(R2)**: 대기실에 녹음 버튼(`VoiceRecorderPanel`) — Unity `Microphone`으로 5초, 8 kHz 한 채널로 줄여 약 40 KB. 판이 시작되면 각자 자기 녹음을 Photon 이벤트로 조각내어 방 안에 보낸다(판마다 한 번, 받은 쪽은 `AudioClip`으로 만들어 둔다). 마이크가 없거나 녹음하지 않으면 기본 목소리 클립.

### J. 스파이
- 스파이 상자 = 스파이 수 × 5: **수리키트 1 + 해체 도구 1 고정**, 나머지 3개는 스턴건·망치·색깔 물풍선·감옥 풍선 중 **겹치지 않게 3종**(R8). 스파이가 없으면 0.
- 로켓: 맵의 `RocketSpawn_nn` 후보(6곳) 중 방장이 1곳 → 상태에 자리 번호. 칸 2개(E 2초씩 = "2번 수리"). 칸마다 **수리키트(만능) 또는 아무 건물 재료**(R3)를 받는다 — 지금 `FitsAnyRocketSlot`(공구상자 D18) 방식 그대로. 수리키트는 일반 상자 1개 + 스파이 상자 1개라 둘 다 손에 넣으면 재료 없이 고칠 수 있다. 로켓에 넣은 재료·수리키트는 **빈 상자에 다시 생긴다**(지금 `RespawnInEmptyChest`, R4) — 쿠키 재료가 모자라지 않는다. 다 고치면 빈손 E로 탑승 = 탈출(→ G 마녀 타이머).
- 해체용 도구(Q8): 가동된 건물 앞 **E 20초** → 재료 1개가 빠져 건물이 다시 미가동, 재료는 무작위 빈 상자에 다시 생김(지금 `RespawnInEmptyChest`). 1회용. 지금의 맨손 10초 훔치기는 삭제. 방장이 시작 시각부터 20초를 검사(지금 `StealBegin`과 같은 방식).
- 망치 = 지금 뿅망치(일반 상자에서 스파이 상자로 옮김), 스턴건·색깔 물풍선 = 지금 그대로.
- 감옥 풍선(Q16): 물풍선처럼 던짐 → 맞은 쿠키·괴물 1명이 풍선 안에 갇힘(쿠키 4초·괴물 3초, 움직임 잠금, 괴물은 잡기 불가, 쿠키는 잡히지 않음). `StunReceiver`에 "갇힘" 상태를 더하고, 모습 = 투명 풍선 구.
- 스파이는 자기 로켓을 투시로 본다(F). 탈출구로 걸어 나갈 수 없다(R10).

### K. 괴물
- 돌진: 그대로(좌Shift).
- 소음폭탄(Q15·R7, 새 키 `Q`): 발밑에 설치 — **3칸**, 놓으면 한 칸이 비고 그 폭탄이 **터진 뒤 20초**에 칸이 다시 찬다. 터지지 않은 폭탄은 판 끝까지 남는다. 괴물은 **자기 폭탄 앞에서 E로 제거**할 수 있고, 제거해도 같은 20초 뒤 칸이 찬다(R7). 상태에 기록(괴물·위치·터진/제거 시각). 반경 안 건물에서 누가 수리를 시작하면(방장이 `RepairBegin` 받을 때 검사) 터짐: 반경 4 m 쿠키·스파이 2초 스턴 + 비상벨 + 괴물 화면에 그 위치 5초 표시.
- 무지개 상자 부수기(H), 술래문 통과(C), 열린 탈출구 투시(F).
- 모니터실·최단 루트: 보류(이번에 만들지 않음).

### L. AI(Q5·R1·S2)
- 판 시작 때 방장이 쿠키·스파이 1인당 **10마리**를 사분면에 고르게 흩어 놓는다(그 사람 캐릭터 모습 — 정체를 가리는 미끼). 최대 40마리, 평소엔 **가만히 서서 Idle**(걷기·춤·괴물 무시 동작은 보류).
- **녹음기가 붙은 AI**(S2): 30초 동안 천천히 걸으며 주인 녹음 목소리를 3D로 낸다. 걷기 경로는 모든 화면이 **같은 씨앗값으로 같게 계산**(상태에는 시작 시각·씨앗만) — 매 프레임 위치를 보내지 않는다. 끝나면 도착한 자리를 방장이 상태에 적는다.
- PhotonView 없이 상태로만 동기화: EscapeState v5 `Decoys`(주인 액터, 위치, 방향, 녹음기 시작 시각, 씨앗). 각 화면이 주인 캐릭터를 겉모습만 복제해 세운다(`WitchFinaleStage.StripToVisuals` 재사용). 충돌체는 캡슐 1개.
- 괴물이 AI를 잡으면(잡기 조준 대상에 포함) 방장이 지우고 "펑" 연출 — 괴물 잡은 수에는 세지 않는다.
- 사라짐(Q1): 탈출구가 열리는 순간 방장이 `Decoys`를 비운다. 그 뒤 녹음기는 쓸 수 없다.
- 생존자 스킬(Q5): 아직 정하지 않음 → 스킬 칸 UI 자리만 만든다.

### M. 상자 수·내용
- 일반 상자 = 쿠키 수 × 8, 스파이 상자 = 스파이 수 × 5. 쿠키 4명이면 32 + 0, 쿠키 3 + 스파이 1이면 24 + 5 = 29 → **맵마다 상자 자리(`CHEST_Slot`) 40개**(사분면마다 10개).
- 일반 상자: 활성 건물 재료 각 **2개**(공구함 건물이면 수리키트 2개), **수리키트 1개**(스파이가 있을 때), 남은 상자는 S1 방식으로 스케이트·호박마차·녹음기(권장: 5 : 3 : 5 비율). 사분면마다 고르게 흩어지도록 사분면별로 섞어 넣는다.
- 스파이 상자: §J.

### N. 네트워크·보안
- `EscapeState` v5(형식 번호 5 — 옛 상태는 읽지 않음): 건물·탈출구 비트·로켓 자리·무지개 상자(자리·상태·모자 착용자)·소음폭탄 목록·녹음기 목록·AI 복제 목록 추가. 칸 모드 장치 칸·`Waiting`·`DepartedAt`·`CompletedAt`(탈것 대기용) 삭제.
- 크기: AI 최대 52개(시작 40 + 녹음기 12) × 약 24 B + 상자 40개 + 아이템 약 50개 → 약 3 KB. 지금 방식(바뀔 때마다 통째로)으로 충분하다. AI는 놓일 때·지워질 때만 바뀐다.
- `EscapeOp` 추가: `RepairBegin`, `RepairStop`, `DismantleBegin`, `Dismantle`, `RainbowOpen`, `RainbowBreak`, `HatFlyBegin`, `HatEscape`, `PlaceNoiseBomb`, `UseRecorder`, `TeleportPumpkin`. 목소리 녹음은 별도 이벤트 `VoiceClipChunk`(판 시작 때 한 번, 받은 쪽은 보낸 사람 본인 것만 받는다). 모두 방장이 역할·거리·쿨타임·개수를 확인한다(지금 `EscapeAuthority`와 같은 틀).
- `NetKeys` 추가: `RoomSpyCount`(Session), `PrepareEndTime`, `FirstEscapeAt`, `FirstEscapePoint`(Round). 삭제: `RoomTimeLimit`, `GameEndTime`, `MonsterJoined`, `PaintPhaseEndTime`, `ForcedPaint*`, `RegisteredSlotCount`. 표(`Scopes`)·초기화 목록은 자동.
- `LobbyController.GameVersion` 6(옛 클라이언트와 같은 방에 들어가지 않게).

### O. 맵 — 테스트용 블렌더 맵 5개
- 처음에는 **필요한 구성만** 있는 간단한 맵을 블렌더로 만들어 규칙을 시험한다(지금 맵 씬은 그대로 두고 새 씬 `Game_<Map>` 교체는 사용자 3D가 준비된 뒤). 새 씬 `Test_<Map>`(빌드 목록·`gameMapScenes`에는 시험 동안만 넣는다).
- 한 맵의 구성(모두 이름으로 찾는다 — 에디터 도구 `EscapeMapSetup`이 연결):

| 이름 | 수 | 설명 |
|---|---|---|
| `Ground` | 1 | 사분면 + 가운데 술래방이 붙어 있는 바닥(맵 가이드) |
| `Divider_*` | 여러 | 십자 경계 = 테마 소품 줄(지나갈 틈 있음 — 이웃 사분면 1↔2, 1↔3, 2↔4, 3↔4) |
| `MonsterRoom` + `MonsterDoor_0~3` | 1 + 4 | 가운데 방, 사분면마다 술래문 |
| `Building_Q1~Q4` | 4 | 동서남북 문 4개 + `Repair_Point` + `ESC_Glow` |
| `Exit_N/E/S/W` | 4 | 맵 가장자리 탈출구(문 + 트리거) |
| `CHEST_Slot_00~39` | 40 | 사분면마다 10 |
| `RocketSpawn_00~05` | 6 | 스파이 로켓 후보 |
| `RainbowSpawn_00~07` | 8 | 무지개 상자 후보(사분면마다 2) |
| `Teleport_00~11` | 12 | 호박마차 도착 후보 |
| `Spawn_Cookie_Q1~Q4`, `Spawn_Monster` | 5 | 시작 자리 |
| `WitchPath`, `FarBackdrop` | — | 지금 마녀 경로·배경(맵마다 다시 배치) |

- 블렌더에서는 상자·소품을 단순 도형으로, 색만 맵 테마로. 사분면 크기는 지금 Ground(143 m)에 맞춰 사분면 약 60 m.

### P. HUD·UI
- 오른쪽 위 목록: 칸 목록 → **건물 4곳 상태**(쿠키: 재료 아이콘 + 게이지 / 스파이: "?" + 가동 여부만 / 괴물: 가동 수만). 탈출구가 열리면 "탈출구 열림" 알림.
- 마녀 타이머 남은 시간(타이머 중에만). 제한시간 표시 삭제.
- 수리 게이지는 건물 위 월드 게이지(모두에게 보임 — 수리 중임은 괴물도 알 수 있다).
- 스킬 칸(아래): 쿠키·스파이 = 생존자 스킬 자리(미정, 비워 둠), 괴물 = 돌진·소음폭탄(쿨타임·남은 칸).
- 문구는 모두 `EscapeTextsSO`·씬에 `\uXXXX`로.

## 25.6 필요한 오브젝트(프리팹)

### 사용자가 만들 3D(만든 뒤 넘겨주면 연결·배치는 내가 한다)
| # | 오브젝트 | 필요한 구성(이름) | 맵 |
|---|---|---|---|
| 1 | **캐릭터 4종** — 마카롱 할아버지·쿠키신사·에이드공주·마들렌잉어 | 지금 쿠키와 **같은 뼈 이름**(같은 Animator 쓰기), 키 비슷하게(약 2 m), 머리 뼈 `Head`(모자), 오른손 `Hand.R`(아이템). 다르면 캐릭터마다 Avatar | 공통 |
| 2 | **건물** × 맵 5종 × 사분면 4 = 20(또는 맵마다 1종 × 색 4) | 동·서·남·북 열린 문 4개, 안에 `Repair_Point`, 가동 불빛 `ESC_Glow`. 진저브레드·캔디숲은 꽂는 자리 색 표시 | 맵별 |
| 3 | **탈출구** × 맵 5종 | 문(`Door` — 열림 회전 또는 내려감), 바깥 빛 | 맵별 |
| 4 | **술래방** × 맵 5종 | 방 + 술래문 4개(`MonsterDoor_0~3`) | 맵별 |
| 5 | **무지개 상자** | 몸통 + 뚜껑(`Lid`), 무지개 무늬, 부서진 조각(선택) | 공통 |
| 6 | **헬리콥터 모자**(무지개 무늬 + 프로펠러) | 프로펠러 `Spin` | 공통 |
| 7 | **해체용 도구** | 한 손 | 공통 |
| 8 | **감옥 풍선**(던지는 풍선 + 갇힌 큰 풍선) | 두 모양 | 공통 |
| 9 | **접착 목소리 녹음기** | 한 손 | 공통 |
| 10 | **호박마차**(손에 드는 작은 모양 + 순간이동 연출용 큰 모양 선택) | 한 손 | 공통 |
| 11 | **인라인스케이트**(발에 신는 모양 좌우) | 발 뼈 | 공통 |
| 12 | **소음폭탄** | 바닥 설치 | 공통 |

### 지금 것을 그대로 쓰는 것(✅ 2026-10-15 사용자 결정 — 새로 만들지 않는다)
| 오브젝트 | 지금 에셋 | 비고 |
|---|---|---|
| 맵 재료 | 진저브레드 룬 4색(빨강·파랑·노랑·분홍), 캔디숲 캔디 전지 4색(빨강·주황·노랑·초록), 공장(마카롱 바퀴·쿠키 바퀴·원유·톱니바퀴), 베이커리(빨간 버튼·톱니바퀴·배터리·공구함), 놀이공원(빨간 버튼·안전벨트·배터리·공구함) | 모델·아이콘·색 그대로. 놀이공원은 지금 재료가 빨간 버튼·안전벨트·배터리·공구함 4종이라 그대로 4건물에 맞는다 |
| 수리키트 | 지금 `Toolbox`(공구상자) 모델·아이콘 | 아이템 ID `Toolbox` 그대로 두고 화면 이름만 수리키트(에셋 입력). 공구함 건물 재료와 같은 아이템(S4) |
| 망치 | 지금 뿅망치 `Hammer` | 일반 상자 → 스파이 상자로 옮김 |
| 스파이 로켓 | 지금 맵별 로켓 모델 5종(`SpyRocket`) | 위치만 `RocketSpawn_nn` 중 무작위. 칸 2개·`Slot_00/01_Empty/Filled`·`Hatch`·`Flame` 그대로 |
| 스턴건·색깔 물풍선 | 지금 `StunGun`·`WaterBalloon` | 그대로 |

### 내가 코드로 만드는 것(3D 없이)
투시 셰이더·머티리얼(`XRaySilhouette`), 건물 수리 월드 게이지, 모자 비행(떠오름) 연출, 대기실 목소리 녹음 창(`VoiceRecorderPanel`)·전송, 감옥 풍선 임시 구, 소음폭탄 폭발·비상벨 연출(파티클), AI(캐릭터 겉모습 복제 — 시작 배치·녹음기 걷기), 호박마차 이동 연출(연기), 스킬 칸 UI, 캐릭터 고르기 버튼(그림 칸), 임시 모델(위 3D가 오기 전 단순 도형 + 색).

### 소리(지금 소리 목록에 새로 필요한 것)
수리 중 반복음, 건물 가동, 탈출구 열림, 비상벨, 소음폭탄 터짐, 녹음기 AI 기본 목소리(녹음이 없을 때), 호박마차 이동, 스케이트 달리기, 감옥 풍선 갇힘/터짐, 무지개 상자 열림/부서짐, 헬리콥터 모자 프로펠러, AI 잡힘·사라짐 "펑" — 임시음으로 넣고 `SoundReplacementList.md`에 추가.

## 25.7 영향·위험
- **맵별 탈출 연출(`Sequences/*` 5개)·오븐·롤러코스터·기차·룬 제단·케이크 로켓**은 새 규칙(걸어서 나가는 탈출구)에서 쓰지 않는다. 지우지 않고 `EscapeDevice`와 함께 새 맵에서 빼기만 한다(되살릴 수 있게). 관련 테스트(EscapeTests·EscapeReachabilityTests의 장치·칸 부분)는 새 규칙에 맞게 고친다.
- 옛 맵 씬 5개(`Game_*`)는 새 규칙의 이름(건물 4곳·탈출구 4개…)이 없어 **새 맵(`Test_*` → 사용자 3D 반영본)으로 바꿀 때까지 플레이할 수 없다**. 시험 기간 동안 `gameMapScenes`에는 `Test_*`만 둔다.
- 괴물 대기실 대기 경로 삭제로 `NetHold`·대기 UI·관련 테스트가 빠진다. 괴물·쿠키가 같은 씬에서 함께 로드되므로 오히려 단순해진다.
- 테스트 수정량이 크다(지금 321개 중 색칠·인원표·장치 칸·처단 관련 약 60개 예상) — 지우는 테스트는 같은 단계에서 새 규칙 테스트로 바꾼다.
- 캐릭터 4종 모델의 뼈가 지금 쿠키와 다르면 들기(`CarryPose`)·아이템 손 위치·관전 카메라 높이를 다시 맞춰야 한다.
- **목소리 녹음**: 마이크 권한이 필요하고, 사람 목소리를 다른 사람에게 보내는 기능이다(욕설 등은 막을 수 없다 — 방 안에만, 판마다 버림). 4명 × 40 KB를 판 시작 때 한 번 보내므로 Photon 메시지 수 제한 안이지만 시작 직후 1~2초 몰린다.
- **호박마차 지점을 본인이 고름**(Q7): 조작된 클라이언트가 원하는 곳으로 이동할 수 있다. 방장은 맵 안·술래방 밖·빈 곳인지만 막을 수 있다(무작위인지는 확인 불가).
- 멀티 확인 필요: 수리 게이지 공유, 첫 탈출 동시 발생(두 사람이 같은 프레임에 탈출 — 방장이 먼저 받은 것만), 모자 비행 동기화, AI 40개 프레임.

## 25.8 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| G0 | Q1~Q17 · R1~R10 · S1~S4 답 반영, 문서 확정 | ✅ 2026-10-15 |
| G1 | 테스트 맵 5개 블렌더 제작(§25.5 O 이름 규칙) → FBX → `Test_<Map>` 씬 + `EscapeMapSetup` 확장(건물·탈출구·후보 자리 연결) | ✅ 2026-10-15 |
| G2 | 인원·역할·방 설정(A): 설정 SO·방 설정 칸·스파이 수·마녀 타이머 이름 + 테스트 | ✅ 2026-10-15 |
| G3 | 캐릭터 4종 선택(B): 카탈로그·중복 확인·자동 배정·겉모습 교체(임시 색) + 테스트 | ✅ 2026-10-15 |
| G4 | 색칠 삭제·준비 단계·괴물 술래방 시작·술래문(C) + 테스트 | ✅ 2026-10-15 |
| G5 | 게임 시간 삭제·판정·첫 탈출 마녀 타이머·처단 통합(D·G) + 테스트 | ✅ 2026-10-15 |
| G6 | EscapeState v5·레시피 단순화·건물 4곳·10초 수리·감소·재료 숨김(E) + 테스트 | ✅ 2026-10-15 |
| G7 | 탈출구 4개 중 2개·탈출·투시 셰이더(F) + 테스트 | ✅ 2026-10-15 |
| G8 | 상자 수·내용(M) + 스파이 로켓 무작위 자리·수리키트(J 일부) + 테스트 | ✅ 2026-10-15 |
| G9 | 쿠키 아이템(스케이트·호박마차·수리키트 만능 재료)(I) + 테스트 | ✅ 2026-10-15 |
| G10 | 스파이 아이템(해체 도구·망치 이동·감옥 풍선)(J) + 테스트 | ✅ 2026-10-15 |
| G11 | 괴물 소음폭탄·무지개 상자 부수기(K) + 테스트 | ✅ 2026-10-15 |
| G12 | 무지개 상자·헬리콥터 모자 비행(H) + 테스트 | ✅ 2026-10-15 |
| G13 | AI(시작 배치·녹음기 걷기·잡기·사라짐)(L) + 대기실 목소리 녹음·전송(I) + 테스트 | ✅ 2026-10-15 |
| G14 | HUD·스킬 칸·문구(P), 임시 소리 | ✅ 2026-10-15 |
| G15 | 전체 테스트·Play Mode(맵 5개 × 역할 3개, 스파이 0/1, 끝나는 길 3개)·빌드·문서 | ✅ 2026-10-15 |
| G16 | 멀티 확인(사용자) — 확인 목록 §25.9.4 | ⬜ |
| G17 | 사용자 3D(§25.6) 도착 → 연결·배치(별도 계획) | ⬜ |

## 25.9 결과(2026-10-15)

### 25.9.1 만든 것·바꾼 것
- **테스트 맵 5개**(G1): `Assets/Maps/Source~/Scripts/testmaps.py`(Blender) → `Assets/09. Environment/TestMaps/TestMap_<Map>.fbx` → `Tools/TagOfChaos/Test Maps/Build All Test Map Scenes`(`TestMapBuilder`)가 `Assets/Scenes/Maps/Test/Test_<Map>.unity`를 만들고 끝에서 `EscapeMapSetup.Apply`로 건물 4·탈출구 4·술래문 4·상자 40·로켓 자리 6·무지개 자리 8·마녀를 연결한다. 빌드 목록·`GameSettings.gameMapScenes`는 `Test_` 5개, 예전 `Game_` 맵 씬은 빌드에서 뺐다(파일은 원본으로 둠).
- **인원·역할**(G2): 4~5명, 괴물 1명, 스파이 0~1명(방 설정 "스파이(명)"), 쿠키 최소 2명, 마녀 타이머 1~10분(방 설정 "마녀 타이머(분)"). `GameVersion` 6.
- **캐릭터 4종**(G3): `SkinCatalog` = 마카롱 할아버지·쿠키신사·에이드공주·마들렌잉어(임시 색, 4번째 재질 `Cookie_BaseSkin_D`), 다른 사람이 고른 캐릭터 버튼은 눌리지 않고, 판 시작 때 방장이 겹치지 않게 배정(`CharacterAssignments`).
- **색칠 삭제·준비 단계**(G4): 단계 = 대기실 → 준비(15초, 괴물은 술래방) → 사냥 → 마녀 타이머 → 결과. 술래문은 준비가 끝나면 괴물에게만 열린다(`MonsterRoomDoor`, 괴물 화면에서 충돌만 끔). 카운트다운 문구 "준비 시간".
- **판정**(G5): 게임 제한시간 없음, 모두 해결되면 바로 끝, 첫 탈출(탈출구·로켓·모자) → 앞 샷 3초 + 마녀 등장 10초 뒤 타이머가 흐르고 끝나면 마녀가 밟는다(§24 연출), 안전 상한 30분이면 방장이 타이머를 강제로 시작.
- **상태 v5·건물**(G6): `EscapeState` 형식 5. 건물 4곳 재료는 판마다 섞고 활성 = min(4, 쿠키+1). E 10초(초당 10%) 수리, 떼면 초당 1% 감소, 한 건물에 한 사람, 재료 이름·받침 색은 쿠키에게만(스파이·괴물은 "?").
- **탈출구**(G7): 모든 건물이 가동되면 N·E·S·W 중 2곳이 열리고 AI가 모두 사라진다. 열린 탈출구는 쿠키(스파이 제외)·괴물에게 투시(`TagOfChaos/XRaySilhouette`, `Resources/Escape/XRay.mat`).
- **상자·로켓**(G8): 일반 상자 = 쿠키×8, 스파이 상자 = 스파이×5. 일반 = 활성 건물 재료 ×2 + (스파이 있으면) 수리키트 1 + 나머지 스케이트:호박:녹음기 = 5:3:5. 스파이 = 수리키트·해체 도구 + {스턴건·망치·물풍선·감옥 풍선} 중 3. 로켓은 후보 6곳 중 무작위, 칸 2개(수리키트 또는 건물 재료), 넣은 재료는 상자로 다시 생긴다.
- **아이템**(G9·G10): 스케이트(5초 2배)·호박 마차(맵 안 무작위 빈 곳으로 이동, 방장이 확인)·녹음기(내 AI 하나가 30초 걸으며 목소리)·해체 도구(가동 건물 E 20초 → 재료가 상자로, 1회)·감옥 풍선(쿠키 4초·괴물 3초, 잡히지 않음). 공구상자 → 표시 이름 "수리키트". 새 아이템 이름은 한글(에셋), 아이콘은 모델이 올 때까지 색 도형으로 구움.
- **괴물**(G11): Q 소음폭탄(3칸, 터지거나 치운 뒤 20초에 다시 참), 12 m 안 건물에서 수리를 시작하면 터짐(4 m 기절 2초 + 비상벨·5초 표시), 자기 폭탄은 E로 치움. 무지개 상자 E 3초로 부숨.
- **무지개 상자·모자**(G12): 마녀 타이머가 흐르기 시작할 때 8곳 중 한 곳에 나타남, 쿠키·스파이 E 2초로 열면 헬리콥터 모자. 모자 E → 초속 2 m로 40 m까지(처음 3초·6 m 아래는 잡힘) → WASD 초속 10 m → 맵 경계 +10 m 밖이면 탈출.
- **AI**(G13): 쿠키·스파이 1명당 10개를 그 사람 모습으로 배치, 녹음기로 걸으며 3D 목소리(대기실 5초 녹음 → 판 시작 때 8 KB 조각으로 전송, 없으면 기본 합성 목소리). 괴물 E로 잡음, 탈출구가 열리면 모두 사라짐.
- **HUD**(G14): 건물 줄(쿠키 = 아이콘·이름·%, 스파이·괴물 = "?"), 스파이 로켓 줄, 폭탄 칸, 마녀 타이머(등장 연출이 끝난 뒤부터), 새 알림 문구 한글(에셋).
- 예전 탈출 장치·연출 코드는 `Legacy~` 폴더로 옮겼다(Unity가 읽지 않음, 파일은 그대로).

### 25.9.2 시험
- 컴파일 오류·경고 0. EditMode 전체 **291개 중 290개 통과**. 실패 1개 = `MapCompactTests.MapScene_PassabilityIsClean("CursedCandyCarnival")` — §23.9·§24.12에 적어 둔 예전 `Game_` 맵 실패 그대로(이제 판에 쓰지 않는 맵).
- 새·고친 시험: 역할 수(스파이 제한), 설정 에셋, 캐릭터 배정, 끝 판정·안전 상한, 단계 해석, 활성 건물 수, 수리 게이지 계산, 상태 v5 왕복, 폭탄 칸, AI 걷기 결정성, μ-law, 다시 생길 상자, 새 문구 한글, 카탈로그 새 아이템, 테스트 맵 배치(5개), 쿠키 길찾기(스폰 → 건물 4곳·탈출구 4곳).
- Windows 빌드 성공(오류·경고 0, 씬 7개, `Builds/Reform25Check/`).

### 25.9.3 Play Mode 확인(오프라인, 맵 5개)
| 맵 | 역할 | 확인한 것 |
|---|---|---|
| CandyForest | 쿠키 | 준비 단계, 상자 열기·줍기, 수리 게이지 초당 10% · 떼면 초당 1% 감소 · 다시 눌러 완료, 두 건물 가동 → 탈출구 2곳 열림·AI 사라짐, 마녀 타이머(첫 탈출 +3초 등장, +13초부터 흐름, 1분), 무지개 상자 등장·열기, 헬리콥터 모자 상승(40 m)·수평 비행·경계 밖 탈출 |
| HauntedBakery | 괴물 | 술래방 시작, 준비 중 문에 막힘 → 사냥 시작 뒤 괴물만 통과, Q 폭탄 3→2칸·E로 치움·20초 뒤 다시 참, AI 잡기, 무지개 상자 부수기, 건물 줄 "?" |
| ChocolateFactory | 스파이 | 스파이 상자 5개(수리키트·해체 도구·감옥 풍선·망치·물풍선), 맞지 않는 재료 → 바로 "맞지 않는 재료입니다", 맞는 재료로 수리, 해체 도구 20초 → 재료가 상자로, 로켓 2칸(수리키트·기어) → 탑승 → 발사, 넣은 아이템 상자로 다시 생김 |
| GingerbreadVillage | 쿠키 | 인라인 스케이트(속도 2배 → 5초 뒤 원래대로), 녹음기(내 AI가 걸으며 기본 목소리 재생) |
| CursedCandyCarnival | 쿠키 | 호박 마차(맵 안 다른 곳으로 이동), 소음폭탄이 수리 시작 때 터짐(수리 끊김), 열린 탈출구로 들어가 탈출 |
| GameLobbyScene | — | 캐릭터 버튼 4개(이름), 목소리 녹음 버튼 |

- 고친 것(확인 중 발견): ① Blender가 건물 2~4의 `Repair_Point`·`ESC_Glow`에 `.001`을 붙여 건물 2~4의 수리 자리·불빛을 못 찾던 문제(이름 앞부분으로 찾음, 재질 규칙도 같이), ② 모자 비행 중 탈출하면 "kinematic 속도" 경고, ③ 걷는 AI가 다른 AI 몸 위(1.9 m)에 서던 문제, ④ 4번째 캐릭터 버튼이 1번과 같은 색.
- 솔로 시험의 한계: 혼자서는 다른 사람이 남지 않아 "로켓 발사 → 마녀 타이머"는 규칙대로 시작하지 않는다(EditMode 시험으로 확인). 감옥 풍선·소음폭탄 기절은 대상이 다른 사람이라 멀티 확인.

### 25.9.4 멀티 확인 목록(G16, 사용자)
- 4~5명 방 만들기: 스파이 0/1 설정, 캐릭터 버튼 중복 막힘·자동 배정, 모두 같은 겉모습으로 보이는지.
- 괴물: 술래방 문이 준비 15초 뒤 괴물에게만 열리고 쿠키는 못 들어가는지.
- 수리 게이지가 모든 화면에서 같은지, 한 건물에 두 사람이 동시에 누르면 한 사람만 되는지.
- 탈출구가 열린 순간 모든 화면에서 AI가 사라지고 투시가 쿠키·괴물에게만 보이는지(스파이는 안 보임).
- 첫 탈출 → 모든 화면에서 같은 마녀 등장·타이머, 남은 사람이 모두 해결되면 바로 결과.
- 무지개 상자·모자 비행이 다른 화면에서 부드럽게 보이는지, 처음 3초에 괴물이 잡을 수 있는지.
- 소음폭탄 기절·비상벨(괴물 화면 표시), 감옥 풍선(쿠키 4초·괴물 3초, 갇힌 쿠키는 잡히지 않음).
- 녹음 목소리가 다른 사람 화면의 AI에서 들리는지, AI 40개일 때 프레임.

### 25.9.5 남은 것
- G17: 사용자 3D 12종(§25.6)이 오면 연결(아이템 아이콘은 그때 다시 굽기 — `Tools/Escape/Bake Item Icons`).
- 생존자 스킬(미정)·모니터실(보류)은 이번 범위 밖.


---

# 26. 2026-10-16 개편 후속 — 재료 안전장치 · 수리 게이지 버그 · 로켓 재료/수리키트 · 훔치기 · 괴물(폭탄 1개·이름표·AI 잡기 동작) · AI 목소리 · 자동 비행 · 스킬 UI · 입력 장치 · 대기실 음성 채팅 · 안 쓰는 것 정리 (단계 H0~H14)

> 상태: **계획 확정(2026-10-16) + 추가 §26.8(관전) — 질문 모두 확정(2026-10-16) — 구현 시작**. 소스를 읽은 결과(§26.2)를 바탕으로 썼다.

## 26.1 요청 정리

| # | 요청(2026-10-16) |
|---|---|
| R1 | 재료 누수 A~D 모두 고치기(§25 검토: A 모자 비행 중 줍기/모자 탈출 때 맵 밖에 떨굼, B 위치 모를 때 술래방 한가운데 떨굼, C 술래방 안·맵 밖에 버리기, D 필요한 재료가 줍을 수 있는 곳에 하나도 없으면 다시 만들기) |
| R2 | 준비 시간 동안 상자가 나오지 않게, 녹음 기능도 그때 나오지 않게("LobbyScene에서 녹음기능과 상자는 준비시간동안 나오지 않도록") |
| R3 | 스파이 HUD: "로켓 0/2" 대신 로켓에 **어떤 재료가 필요한지** 보이기 |
| R4 | 괴물 소음폭탄: 최대 3개 → **1개 고정**. 치우거나 터진 뒤 20초 쿨타임 |
| R5 | 괴물·쿠키·스파이가 쓸 수 있는 스킬을 보여 주는 임시 UI(**우측 하단**), 쿨타임이 도는 것이 보이게 |
| R6 | 설정에 **입력 장치(마이크) 선택**(출력 장치 선택처럼) |
| R7 | 마이크 소통은 **대기실에서만**(다른 곳에서는 불가), 대기실에서 5초 녹음 기능만 |
| R8 | 녹음 목소리는 AI에서 계속 나오지 않고 **5~20초 사이 무작위 간격**으로 나온다. AI가 없어지기 전까지 계속 |
| R9 | 괴물 화면에서 쿠키·스파이 **이름표가 안 보이게**(괴물끼리는 보임) |
| R10 | 괴물이 AI를 잡을 때 **잡는 동작**이 있어야 한다(지금은 E를 누르면 그냥 사라짐) |
| R11 | 헬리콥터 모자: 사용자가 조종하지 않고 **자동으로 날아 맵 밖으로** |
| R12 | 버그: 재료를 들고 E를 꾹 눌러도 **가끔 게이지가 차지 않음** |
| R13 | **마녀 타임 동안 AI가 모두 사라진다** |
| R14 | 스파이 수리키트: **2번 써야 재료 1개**를 채운다(예: 기어 1·원유 1이 필요할 때 키트 2번 → 둘 중 하나가 채워짐, 키트 1번 + 원유 → 키트 1번 더 쓰면 기어가 채워짐) |
| R15 | 해체로 훔친 재료는 **스파이 인벤토리로**(지금은 일반 상자로 다시 생김 — 기획과 다름). 단, 두 손으로 무언가를 들고 있으면 해체 불가 |
| R16 | 지금 쓰지 않는 오브젝트·클래스 지우기(예: 색칠 기능은 없어졌는데 UI가 남아 있음) |

## 26.2 지금 코드(읽은 결과)

**재료 흐름(R1)** — `EscapeAuthority`
- 아이템이 바닥에 떨어지는 곳: `DropAll`(잡힘 `OnPlayerBroken`·나감 `OnPlayerLeft`·탈출구 `Exit`·로켓 탑승 `RocketBoard`·모자 탈출 `HatEscape`), `Drop`(`ValidDropPosition` — 요청 위치가 본인에게서 3.5 m 안이면 그대로), `Give` 실패 시 상자 앞.
- `OnPlayerLeft`/`OnPlayerBroken`: 위치를 모르면 `manager.transform.position` = EscapeSetup 루트 = **원점(술래방 한가운데)**.
- `HatEscape`: `lastPositions`(맵 밖 40 m)에 `DropAll` → `SnapToGround`가 맵 밖 배경에 놓거나 허공에 둔다.
- `HatFly` 뒤에도 `PickUp`·`OpenChest`는 비행 중인지 보지 않는다(높이 4 m 안이면 통과).
- 줍기: `GroundItemView.InteractionRange` 1.8 m(수평), `CharacterInteractor`는 벽을 보지 않는다.

**수리 게이지(R12)** — `QuadrantBuilding`·`CharacterInteractor`·`EscapeAuthority.Handle`
- 링은 누른 시간으로 화면에서 미리 채운다(`DisplayProgress` = 시작 게이지→1 보간). 실제 게이지(건물 위 막대)는 방장이 `RepairBegin`을 받아야 찬다.
- `Handle` 첫머리 `if (IsSuspect(r.Sender)) return;` — 방장이 그 사람의 "불가능한 이동"을 본 뒤 **3초 동안 모든 요청을 말없이 버린다**(`TrackPositions`, 판정 = 이동 거리 > 최대 속도×1.5×시간 + 2 m).
  - 원격 캐릭터 위치는 초당 10번 동기화돼 끊김·위치 보정·낙하 복귀(`RespawnToSpawnPoint`)·들렸다 풀림 때 한 번에 튈 수 있다 → 정상 플레이에도 걸릴 수 있다.
  - 이때 `RepairBegin`이 버려지면 링은 차지만 건물 게이지는 0, 끝에 보낸 `RepairFinish`도 거절 → **"게이지가 안 찬다"와 증상이 같다**(가장 유력).
- 그 밖의 거절 사유(`RepairBegin`): 수리 자리 5.5 m 밖(화면 범위 3.2 m라 드묾), 다른 사람이 수리 중, 손에 든 칸의 재료가 아님. 거절해도 화면에는 아무 안내가 없다.
- 방장이 바뀌면 `repairSlots`가 비어 수리가 멈춘다(다시 누르면 됨).

**상자·녹음(R2)**
- `EscapeManager.ChestsVisibleIn(phase)` = 대기실이 아니면 보임 → 준비 시간에도 보인다. 상자 열기도 막지 않는다.
- `VoiceRecorderPanel`은 `GameLobbyScene`에 들어올 때만 만들어진다(맵에는 없음). 대기실에서 게임 시작 뒤에도 그대로 떠 있다.

**로켓·수리키트·스파이 HUD(R3·R14)**
- 로켓 칸 2개는 모두 "이 맵 건물 재료 4종 + 수리키트 아무거나"(`Initialize`의 `rocketAccepts`). 넣은 것은 모두 상자에 다시 생긴다(`RocketInsert` → `RespawnInEmptyChest`).
- HUD(`EscapeHud` 320행)는 `로켓 n/2`만 보여 준다. 스파이 화면에서 재료 이름·아이콘은 "?"(수리키트만 예외).
- 레시피(`EscapeRecipeSO.rocketSlots`)에는 예전 맵별 로켓 재료(카니발 안전벨트·배터리, 베이커리 기어·배터리, 공장 원유·기어, 진저브레드·캔디숲 아무 색)가 남아 있지만 지금은 쓰지 않는다.

**해체(R15)** — `Dismantle`: 재료를 건물에서 빼 `RespawnInEmptyChest`로 상자에 넣고, 도구를 쓰고, 쿠키에게 "가져갔다"+"다시 생겼다" 알림.

**폭탄(R4)** — `EscapeAuthority.BombMaxCharges = 3`, `BombCooldown = 20`, `EscapeState.BombChargesLeft`, HUD `폭탄 n/3`. 쿨타임 규칙(치우거나 터진 뒤 20초)은 이미 맞다.

**스킬(R5)**
- 괴물 돌진: `MonsterTentacleDash`(Shift, 쿨타임 `GameSettings.tentacleDashCooldown` 15초, `cooldownTimer`는 private).
- 괴물 소음폭탄: Q(`NoiseBombPresenter`).
- 쿠키·스파이 회피: Ctrl(`HideOrSeekPlayer.CheckDodgeInput`, 0.5초, **쿨타임 없음**).
- 생존자 스킬: 미정(§25). 화면 우측 하단은 지금 비어 있다(인벤토리는 아래 가운데, 채팅은 왼쪽 아래).

**입력 장치·음성(R6·R7)**
- 출력 장치: `OutputDevices`(Windows 엔드포인트, PlayerPrefs `TOC_OutputDevice`) + `SoundSettingsPanel`의 드롭다운·새로고침 버튼(`SoundSettingsInstaller`가 프리팹에 만든다).
- 녹음은 `Microphone.devices[0]`을 쓴다(선택 없음).
- **Photon Voice가 프로젝트에 없다**(`Assets/Photon`에는 Chat·Libs·Realtime·PUN만). 지금 음성 채팅 기능은 없다.
- `LobbyScene`은 방 목록 화면이라 사람들이 같은 방에 있지 않다 — 방에 들어가면 바로 `GameLobbyScene`(대기실)으로 간다(`LobbyController.OnJoinedRoom`). 판이 끝나면 대기실로 돌아온다(`ResultScreenController`).

**AI(R8·R10·R13)**
- 녹음기 아이템: 내 AI 하나가 30초 동안 걸으며 목소리를 반복 재생(`AttachRecorder`, `DecoyView.SetVoice`). 30초 뒤 멈춘다.
- AI는 탈출구가 열릴 때만 지워진다(`OpenExits`). 마녀 타이머는 AI를 건드리지 않는다.
- 괴물 E → `DecoyCatch` → 방장이 상태에서 지움 → 모든 화면에서 즉시 사라짐(`DecoyView.Vanish`). 동작 없음.
- 괴물 처형 동작은 있다: `MonsterController.PlayGrabKill()`(GrabKill 클립 2.63초, 상태 동기화로 모두에게 보임, 그동안 이동 멈춤, 쿠키는 `Grab_Socket`에 붙어 눌림·축소 진행값 `GrabKillSquash*`).

**이름표(R9)** — `PlayerBillBoard`(캐릭터 프리팹 자식, 늘 닉네임 표시). AI는 겉모습만 복제하며 글자를 지워 **이름표가 없다**(`WitchFinaleStage.StripToVisuals`).

**모자(R11)** — `HatFlight`: 2 m/s로 40 m까지 상승 → 40 m에서 WASD(카메라 기준) 10 m/s → 맵 경계 +10 m 밖이면 `HatEscape` 요청(1초마다 다시 보냄).

**안 쓰는 것(R16)** — 씬·프리팹·SO와 코드 참조를 함께 조사:
- `GameSceneCore.prefab`의 색칠 UI: `Canvas/ColorSlotPanel`(`ColorSelectionPanel`, `SwatchRow`의 `ColorSwatchGroup`·`ColorSwatchButton` 10개, `ResetButton`·`EraseButton`의 `PaintToolButton`), `PaintManagers`(`BrushCursorController`), `Canvas/SurvivalTimer`(게임 제한시간 표시 — 끝 시각이 없어 늘 숨음), `GameRuleManagers`의 `PaintPhaseController`(지금은 표시용 껍데기).
- 스크립트: `BrushCursorController`·`PaintToolButton`(코드 참조 0), `ColorSelectionPanel`·`ColorSwatchGroup`·`ColorSwatchButton`·`BrushSettingsSO`(색칠 UI만 씀).
- **남겨야 하는 것**: `PlayerPaintCanvas`·`PaintColliderUpdater`·`ColorPaletteSO`(색깔 물풍선이 쿠키에 색을 칠한다), `CookieLifeStatePresenter`.
- 그 밖 후보: `Legacy~` 폴더 2곳(옛 탈출 장치·연출·괴물 대기 코드), 옛 맵 씬 `Game_*` 5개(빌드에서 빠짐, 테스트 맵의 원본·배경), 옛 탈출 장치 모델·재질(`09. Environment/Escape`의 장치 FBX 등), 레시피의 옛 필드(칸 그룹·카운터·`EscapeExitKind`·`fillsCapacity`), `GameSettings`의 색칠 값, 쓰지 않는 소리 ID(옛 장치 연출), `GamePhase`의 옛 주석, `EscapeTextsSO`의 `boardingFormat`·`departing`·`deviceComplete`·`escapeDevice`, `PhaseCountdownDisplay.CountdownPhase.Survival`.

## 26.3 질문

| # | 질문 | 권장안 |
|---|---|---|
| Q1 | "LobbyScene에서 소통·녹음"은 **대기실(GameLobbyScene)** 을 말하는 것인가? LobbyScene(방 목록)에서는 같은 방에 있지 않아 음성 소통을 할 수 없다. | 대기실 | - 잘못 말했어 GameLobbyScene이야
| Q2 | 음성 채팅 방식 | **Photon Voice 2**(무료). 사용자가 Asset Store에서 가져오기 + Photon 대시보드에서 Voice 앱 ID 발급 필요. 직접 구현(지금 녹음 전송 방식)은 음질·지연이 나쁘다 | - 에셋 다운과 ID 발급하여 넣었어.
| Q3 | 말하기 방식 | 늘 켜짐 + 내 마이크 끄기 버튼(대기실 화면), 말하는 사람 이름 옆 표시 | - A키를 눌러서 말할 수 있고, 아니면 설정을 통해 누르면서 말하기 또는 항상 말하기로 설정이 가능해야해
| Q4 | "준비 시간 동안 녹음·상자 안 나오게"의 뜻 | 상자: 맵의 준비 15초 동안 숨기고 열 수 없음(예전 변장 시간과 같게). 녹음 버튼: 대기실에서만, 방장이 게임 시작을 누른 뒤(맵으로 넘어가는 동안)는 숨김 | 권장안으로 간다.
| Q5 | 로켓에 필요한 재료 | 판마다 **이번 판 수리할 건물 재료 중 서로 다른 2개**를 무작위(상자에 반드시 있다). 대안: 맵별 고정(옛 레시피) | 대안으로 간다.
| Q6 | 로켓에 넣은 것이 다시 생기는지 | 재료는 지금처럼 상자에 다시 생김(쿠키가 막히지 않게). **수리키트는 다시 안 생김**(2번=1칸의 의미 유지) | - 수리키트는 다시 안생긴다면, 쿠키입장에서 탈출이 불가능하게 될 수 있는지에 대해 살펴보고 알려줘
| Q7 | 수리키트 2번으로 채울 칸 | 남은 칸 중 목록 첫 칸. 수리키트는 스파이 상자 1 + 일반 상자 1 = 2개라 키트로는 딱 1칸 | - 권장안 대로 간다.
| Q8 | 스파이가 재료 이름을 아는 범위 | 로켓 줄(필요한 재료 이름·아이콘·채움)과 **손에 든 재료 이름은 보임**, 건물 재료는 계속 "?" | - 스파이는 자신이 필요한 재료는 보여야한다. 
| Q9 | 해체로 훔친 재료 | 스파이 인벤토리로. 해체 조건에 "두 손 아이템 없음 + 빈 칸 있음" 추가. 쿠키 알림은 "스파이가 ○○을 가져갔다"만(다시 생김 알림 없앰) | - 권장안 대로 간다.
| Q10 | 녹음 목소리를 내는 AI | 녹음기 아이템은 그대로(내 AI 1개에 붙임). 붙은 AI는 **걷지 않고 서서** 5~20초마다 한 번씩 목소리(모든 화면 같은 순간), AI가 사라질 때까지. 대안: 내 AI 10개 모두 처음부터 | - AI 10개중 하나만 붙인다.
| Q11 | 녹음하지 않은 사람 | 지금 기본 합성 목소리 유지 | - 녹음하지 않은 사람은 쓸 수 없다.
| Q12 | 스킬 UI 칸 | 괴물: 돌진(Shift·15초)·소음폭탄(Q·20초, 놓여 있으면 "설치됨"). 쿠키·스파이: 회피(Ctrl)·생존자 스킬(빈 칸 "미정"). 스파이 추가 칸 없음. **회피는 지금 쿨타임이 없는데 둘지**(예: 3초)? | - 회피 기능은 3초로 한다.
| Q13 | 이름표 | 괴물 화면: 쿠키·스파이 이름표 숨김, 괴물끼리 보임. 쿠키·스파이 화면: 지금처럼 모두 보임. (쿠키 화면에서 AI는 이름표가 없어 구별된다 — AI에도 주인 이름표를 달지?) | - AI에는 달 필요 없다. 
| Q14 | AI 잡기 동작 | 괴물 GrabKill(2.6초) + AI가 처형당하는 쿠키처럼 들려 눌려 사라짐, 그동안 괴물 이동 멈춤 | - 대안대로 간다.
| Q15 | 모자 자동 비행 방향 | 40 m에 오른 뒤 **가장 가까운 맵 가장자리로 직진**(10 m/s, 약 3~7초) | - 대안대로 간다.
| Q16 | 마녀 타임에 AI가 사라지는 시점 | 마녀 타이머가 시작되는 순간(첫 탈출, 등장 연출 전) | - 등장 연출 전으로 하고, 마녀 타임이 동작하면서 모든 AI가 사라졌다 라는 문구가 나와야 될거같다.
| Q17 | 정리 방식 | 지울 목록을 문서로 먼저 보여 드리고 확인 뒤 삭제. `Game_*` 맵 씬·`Legacy~`·옛 장치 모델은 지울지(지우면 복구 어려움) | - 일단 보류한다.
| Q18 | 입력 장치 설정 | Unity `Microphone` 장치 목록 드롭다운 + 새로고침 + 마이크 소리 크기 막대(테스트용). 녹음·음성 채팅이 같은 장치를 씀 | - 뭐가 됐든 입력장치와 출력장치는 구분되어있어야 한다.


## 26.3.1 답 정리(2026-10-16)와 바뀐 설계

| # | 답 | 설계에 반영 |
|---|---|---|
| Q1 | GameLobbyScene(대기실) | 음성 채팅·녹음은 대기실에서만 | - 이 방안대로 간다.
| Q2 | Photon Voice 2 가져옴, Voice 앱 ID 넣음 | 확인함: `Assets/Photon/PhotonVoice`(어셈블리 PhotonVoice·PhotonVoice.PUN·PhotonVoice.Unity 등), 컴파일 오류 0. 데모 씬 7개가 같이 들어옴(빌드 목록에는 없음) | - 이 방안대로 간다.
| Q3 | 키로 말하기, 설정에서 "누르면서 말하기 / 항상 말하기" 선택 | 말하기 키 **T**(Q19 답)·말하기 방식을 §27 설정에 넣는다 | - 이 방안대로 간다.
| Q4 | 권장안 | 상자는 준비 15초 동안 숨김·열기 금지, 녹음 버튼은 게임 시작 뒤 숨김 | - 이 방안대로 간다.
| Q5 | **대안**(맵별 고정 로켓 재료) | 옛 레시피 로켓 칸: 카니발 안전벨트·배터리 / 베이커리 기어·배터리 / 공장 원유·기어 / 진저브레드·캔디숲 아무 색 2개. **그 재료의 건물이 이번 판 수리 대상이 아니면 상자에 그 재료가 없다** → 스파이가 있으면 빠진 로켓 재료를 일반 상자에 1개씩 더 넣는다(§26.3.2 Q20) | - 스파이 상자에 넣는 방법으로 해줘. 
| Q6 | 수리키트가 다시 안 생기면 쿠키가 막힐 수 있는지 검토 | **막힐 수 있다** — 아래 검토. 수리키트를 건물 재료 공구상자와 다른 아이템으로 나누고, D 안전장치로 한 번 더 막는다 | - 검토를 해야될거같다.
| Q7 | 권장안 | 키트 2번 = 남은 로켓 칸 중 첫 칸 | - 검토를 해야될거같다.
| Q8 | 스파이는 자기가 필요한 재료가 보여야 한다 | 로켓에 필요한 재료는 스파이 화면 어디서나(로켓 줄·손·바닥·상자 문구) 이름·아이콘이 보이고, 그 밖의 재료와 건물은 "?" | 지금보면 ? ... ? ... 로켓 0/2 라고 되어있다. 이게 아니라. 스파이가 스파이 로켓을 타고 탈출을 할 때의 재료가 표시가 되어이된다. 쿠키 재료는 필요도없다.
| Q9 | 권장안 | 해체 → 스파이 인벤토리, 두 손 아이템이 있으면 불가, 쿠키 알림은 "가져갔다"만 | - 이 방안대로 간다.
| Q10 | AI 10개 중 하나만 | 녹음기 아이템 → 내 AI 1개, 서서 5~20초마다 재생, AI가 사라질 때까지 | - 이 방안대로 간다.
| Q11 | 녹음하지 않은 사람은 쓸 수 없다 | 기본 합성 목소리 삭제. 녹음이 없으면 녹음기를 쓸 때 "녹음된 목소리가 없습니다" 알림·사용 거절(방장은 플레이어 속성 `HasVoice`로 확인) | - 이 방안대로 간다.
| Q12 | 회피 쿨타임 3초 | `HideOrSeekPlayer`에 회피 쿨타임 3초, 스킬 UI에 표시 | - 이 방안대로 간다.
| Q13 | AI에는 이름표 필요 없음 | 괴물 화면에서만 쿠키·스파이 이름표 숨김 | - 이 방안대로 간다.
| Q14 | 그대로(Q21 답) | 괴물 GrabKill(2.6초) + AI가 눌려 사라짐, 그동안 괴물 이동 멈춤 | - 이 방안대로 간다.
| Q15 | 가장 가까운 맵 가장자리로 직진(Q22 답) | 40 m 뒤 자동 직진 10 m/s | - 이 방안대로 간다.
| Q16 | 등장 연출 전에, "모든 AI가 사라졌다" 문구 | 마녀 타이머 시작 순간 AI 모두 삭제 + 모든 사람에게 알림 `allDecoysGone` | - 이 방안대로 간다.
| Q17 | 일단 보류 | `Game_*`·`Legacy~`·옛 장치 모델은 그대로 둔다. 요청하신 색칠 UI 잔재 정리(§26.4 R16 2번)만 한다 | - 이 방안대로 간다.
| Q18 | 입력 장치와 출력 장치는 구분 | 설정에 "출력 장치"와 "입력 장치"를 서로 다른 칸으로(§27) | - 이 방안대로 간다.

### Q6 검토: 수리키트가 다시 생기지 않으면 쿠키가 막히는가
- 수리키트는 지금 **공구상자(`Toolbox`)와 같은 아이템**이다(§25 결정 — 표시 이름만 "수리키트"). 베이커리·카니발에는 재료가 "공구상자"인 건물이 있다.
- 그 건물이 이번 판 수리 대상이면 맵에 같은 아이템이 4개 있다: 일반 상자에 건물용 2개 + 수리키트 1개, 스파이 상자에 1개. 쿠키는 스파이 상자를 열 수 없으니 쿠키가 닿는 것은 3개.
- 키트를 로켓에 넣을 때 다시 생기지 않으면, 스파이는 로켓 칸 2개를 키트로만 채우며(키트 4번) **일반 상자의 공구상자 3개를 모두 없앨 수 있다** → 공구상자 건물을 고칠 수 없어 탈출구가 열리지 않는다. 키트 2번만 써도 쿠키 몫이 1개로 줄어, 그 1개를 쿠키가 잃으면(괴물에게 잡힌 자리 등) 막힌다.
- 다른 맵(공장·진저브레드·캔디숲)은 수리키트가 건물 재료가 아니라 쿠키에게 영향이 없다.
- **고침**: ① 수리키트를 새 아이템 `RepairKit`(같은 모델, 표시 이름 "수리키트")으로 나눈다 — 건물은 공구상자만, 로켓은 수리키트(2번=1칸)와 로켓 재료를 받는다. ② D 안전장치가 수리 안 된 건물의 재료가 닿는 곳에 하나도 없으면 다시 만든다. ③ 로켓에 넣은 재료(키트 제외)는 지금처럼 상자에 다시 생긴다.

## 26.3.2 2차 질문

| # | 질문 | 권장안 |
|---|---|---|
| Q19 | 말하기 기본 키 A는 왼쪽 이동(WASD의 A)과 겹친다. 대기실에서는 걸어 다니므로 A를 누르면 말하면서 왼쪽으로 간다 | 말하기 기본 키를 **B**(또는 T)로. A로 두려면 §27의 중복 경고가 빨갛게 뜬다 | - T로 할게
| Q20 | 맵별 고정 로켓 재료가 이번 판 수리 대상이 아니라 상자에 없을 때 | 스파이가 있으면 빠진 로켓 재료를 **일반 상자에 1개씩** 더 넣는다(쿠키가 봐도 쓸 데 없는 재료). 대안: 스파이 상자에 넣는다(스파이 상자 6~7개) | - 맵별 고정 스파이 로켓 재료가 이번 판 수리 대상이 아니라는건지? 무슨말인지 모르겠다. 이해하게 설명해줘
| Q21 | Q14(AI 잡기 동작)의 "대안대로" — 표에는 하나의 안만 있었다 | 괴물 GrabKill(2.6초) + AI가 눌려 사라짐, 그동안 괴물 이동 멈춤 = 그대로 진행해도 될지. 다른 동작을 원하시면 알려 주세요(예: 이동은 멈추지 않는 짧은 휘두르기 1초) | - 그대로 진행
| Q22 | Q15(모자 자동 비행)의 "대안대로" — 표에는 하나의 안만 있었다 | 가장 가까운 맵 가장자리로 직진. 다른 방식(예: 맵 바깥 정해진 한 방향, 무작위 방향)이면 알려 주세요 | - 가장 가까운 맵 가장자리로 직진.

### Q20 설명(2026-10-16) — 로켓 재료가 상자에 없을 수 있는 이유
- 판이 시작될 때 건물 4곳 중 **쿠키 수 + 1곳만** 수리 대상이 된다(쿠키 2명이면 3곳). 나머지 건물은 처음부터 가동 중이다.
- 일반 상자에는 **수리 대상 건물의 재료만** 2개씩 들어간다. 처음부터 가동 중인 건물의 재료는 맵 어디에도 없다.
- 로켓 재료를 맵별로 고정하면(Q5 답), 예를 들어 **베이커리 로켓 = 기어 + 배터리**다. 이번 판에 배터리 건물이 "처음부터 가동"으로 뽑히면 맵에 배터리가 하나도 없어, 스파이는 배터리 칸을 재료로는 채울 수 없다.
- 그때 스파이가 쓸 수 있는 길은 수리키트 2번(= 1칸)뿐이다. 키트는 스파이 상자 1개 + 일반 상자 1개라, 쿠키가 일반 상자의 키트를 먼저 주워 가지고 있으면 스파이는 탈출할 수 없다.
- 쿠키가 3명 이상이면 건물 4곳이 모두 수리 대상이라 이 일은 생기지 않는다. 진저브레드·캔디숲은 로켓이 "아무 색"을 받아 생기지 않는다.
- **권장**: 이런 판에는 빠진 로켓 재료를 일반 상자에 1개 더 넣는다(쿠키에게는 쓸 데 없는 재료). 대안: 스파이 상자에 넣는다.

## 26.3.3 3차 답(2026-10-16)과 Q6·Q7 검토

- **Q5(로켓 재료)**: 맵별 고정. 그 재료의 건물이 이번 판 수리 대상이 아니면(상자에 없음) **스파이 상자에 1개** 넣는다 — 스파이 상자는 그런 재료 수만큼 늘어난다(5 → 최대 6).
- **Q8(스파이 HUD)**: 스파이 화면에는 쿠키 건물 줄(`? ...`)을 **아예 보이지 않고**, 스파이 로켓으로 탈출하는 데 필요한 재료만 보인다 — `스파이 로켓` 제목 아래 재료마다 아이콘·이름·채움(✓/✗), 그리고 `수리키트 n/2`. 로켓 재료는 스파이 화면 어디서나(손·바닥·상자 문구) 이름이 보이고, 쿠키 재료는 "?"로 둔다.

### Q6 검토 — 수리키트가 다시 생기지 않을 때
전제: 수리키트를 공구상자와 **다른 아이템**(`RepairKit`, 같은 모델)으로 나눈다. 로켓에 넣은 **재료**는 지금처럼 상자에 다시 생기고, **수리키트**만 다시 안 생긴다. 수리키트는 스파이 상자 1 + 일반 상자 1(스파이가 있을 때).

| 누구 | 막히는가 | 이유 |
|---|---|---|
| 쿠키 | **안 막힌다** | 나눈 뒤 수리키트는 건물 재료가 아니다(공구상자 건물은 공구상자만 받는다). 스파이가 로켓에 넣은 재료는 다시 생긴다. 해체로 가져간 재료는 1개뿐이고 같은 재료의 다른 1개가 맵에 있다 |
| 쿠키(남는 위험) | 드묾 | 스파이가 해체한 재료를 들고 버티고, 다른 1개도 잃어버린 경우(예: 괴물이 술래방 근처에서 잡음) → **D 안전장치가 "스파이가 든 것"은 쿠키 몫으로 세지 않게** 바꾼다(스파이 손 + 다른 곳에 없음 = 다시 만듦) |
| 스파이 | **안 막힌다** | 로켓 두 칸은 재료로 채울 수 있다. 재료 경로: 수리 대상 건물 재료 = 일반 상자 2개(넣으면 다시 생김), 수리 대상이 아닌 재료 = 스파이 상자 1개(쿠키는 못 엶). 수리키트는 "재료 하나를 대신하는 지름길"일 뿐 꼭 필요하지 않다 |
| 스파이(남는 위험) | 드묾 | 쿠키가 남은 재료를 일부러 들고 다니거나, 스파이가 잡혀 떨군 재료를 쿠키가 들고 있는 경우 → D 안전장치를 로켓 재료에도 적용(일반 상자·스파이 상자·바닥·스파이 손에 하나도 없으면 다시 만듦. 쿠키가 든 것은 세지 않음) |

**결론**: 수리키트를 공구상자에서 나누면 키트를 다시 만들지 않아도 쿠키·스파이 모두 막히지 않는다. 나누지 않으면 베이커리·카니발에서 쿠키가 막힐 수 있다(§26.3.1 Q6 검토). → 권장: 나눈다 + D 안전장치(위 두 줄 보완).

### Q7 검토 — 수리키트 2번이 "남은 칸 중 첫 칸"을 채울 때
- 예시(기어 칸·원유 칸): 키트 → 원유 → 키트 = 기어 칸이 채워진다(요청 예와 같음). 키트 → 키트 = 기어 칸이 채워지고 원유가 남는다. 기어 → 키트 → 키트 = 원유 칸. 모두 맞다.
- **문제 하나**: 스파이가 **기어를 들고 있는 채로** 키트 2번째를 넣으면 "첫 칸 = 기어 칸"이 채워져, 들고 있는 기어가 쓸모없어지고 원유를 새로 찾아야 한다.
- **보완(권장)**: 키트가 채울 칸 = 남은 칸 중 **스파이가 그 재료를 들고 있지 않은 칸**, 그런 칸이 없거나 둘 다 해당하면 첫 칸. 스파이 화면의 로켓 줄에 "다음 수리키트 → ○○ 칸"을 보여 준다.
- 키트를 1번만 넣고 두 칸을 재료로 다 채우면 남은 반 개는 그냥 버려진다(로켓 완성 → 발사).
- 스파이가 잡히면 들고 있던 키트는 그 자리에 떨어지고(쿠키가 주울 수 있음, 쿠키에게는 쓸모없음), 이미 넣은 반 개는 로켓에 남는다.

- 그렇다면, 예시로 원유, 기어가 필요 할 때, 키트를 채웠을 때 예시로 원유와 기어가 50%가 차고, 이후 또 키트를 썼을 때 원유 또는 기어 둘 중 하나가 50%로가 차는 설계는 어떠한가? 만약 중간에 원유 기어가 50%인 상태에서
기어를 넣었다면 키트 또는 원유를 사용했을 때 원유만 무조건 차는거로

### Q7 사용자 제안 검토(2026-10-16) — 수리키트 50% 방식
**제안**: 키트 1번 → 남은 칸(원유·기어)이 **모두 50%**. 키트 2번 → 그중 **하나가 100%**. 둘 다 50%일 때 기어를 넣으면 기어 100%, 그다음 키트나 원유를 쓰면 원유가 찬다.

**규칙으로 정리**
- 칸마다 0% / 50% / 100%.
- 재료를 넣으면 그 칸은 바로 100%(50%였어도).
- 키트를 쓰면: 남은 칸 중 0%인 칸이 있으면 **0%인 칸 모두 +50%**. 0%인 칸이 없으면(모두 50%) **하나만 +50% → 100%**. 그 하나 = 스파이가 그 재료를 들고 있지 않은 칸, 아니면 첫 칸.

**순서별 결과(원유·기어 칸)**

| 순서 | 결과 |
|---|---|
| 키트 → 키트 | 원유·기어 50% → 하나 100%, 다른 하나 50%(재료나 키트 1개 더 필요) |
| 키트 → 기어 → 키트 | 둘 다 50% → 기어 100% → 원유 100% = **완성** |
| 키트 → 기어 → 원유 | 둘 다 50% → 기어 100% → 원유 100% = 완성(키트 반 개는 쓰지 않은 것과 같음) |
| 기어 → 키트 → 키트 | 기어 100% → 원유 50% → 원유 100% = 완성 |
| 기어 → 원유 | 완성(키트 안 씀) |

**평가**
- 좋은 점: 키트를 쓸 때마다 로켓 줄에 진행이 바로 보인다. 들고 있는 재료가 헛되지 않는다(재료는 늘 100%로 채우고, 키트는 들고 있지 않은 칸으로 간다). 이전 안("2번 = 첫 칸")의 문제가 사라진다.
- 주의: 키트를 **먼저** 쓰면 키트 1개가 두 칸을 반씩 채워 더 이득이다(키트 2개 = 칸 1.5개 몫). 재료를 먼저 넣으면 키트 2개 = 칸 1개 몫. 어느 경우든 키트 2개만으로는 로켓이 완성되지 않고 **재료가 최소 1개는 필요**하다 — 스파이 탈출 난이도는 크게 달라지지 않는다.
- 막힘 검토(§26.3.3 Q6)는 그대로: 쿠키·스파이 모두 막히지 않는다.

**권장**: 제안대로 채택. 상태는 칸마다 `KitHalf`(50% 여부)를 둔다(`EscapeState` v6). 스파이 HUD 로켓 줄: `원유 50%`, `기어 100% ✓`, `수리키트 1개 남음`.

### 로켓 재료가 3개 이상이 될 때의 난이도 검토(2026-10-16)
지금 키트는 2개(스파이 상자 1 + 일반 상자 1)로 정해져 있다. 50% 방식에서 **키트 수가 칸 수보다 적으면 칸이 늘수록 스파이가 구해야 할 재료가 늘어난다.**

| 로켓 칸 | 키트 2개(지금) | 키트 = 칸 수 |
|---|---|---|
| 2칸 | 재료 **1개** 필요 | 재료 1개 |
| 3칸 | 재료 **2개** 필요 | 재료 **1개** |
| 4칸 | 재료 **3개** 필요 | 재료 **1개** |

- 계산(키트 = 칸 수일 때): 키트 1번 → 모든 칸 50% → 남은 키트마다 한 칸씩 100% → 마지막 한 칸만 50%로 남아 **재료 1개**로 완성. 재료를 먼저 넣어도 같다(예: 3칸에 재료 1개 → 키트 3개로 남은 두 칸 완성).
- 어떤 순서든 **키트만으로는 완성되지 않고 재료가 최소 1개 필요**하다는 성질은 그대로다.
- **권장**: 키트 수를 레시피에 두고 기본값 = 로켓 칸 수(스파이 상자 1개 + 나머지는 일반 상자). 지금 맵은 모두 2칸이라 지금과 같고, 나중에 3칸 맵을 만들면 키트가 3개로 자동으로 늘어 재료 1개면 된다. 더 어렵게/쉽게 하고 싶으면 레시피의 키트 수만 바꾸면 된다.
- 칸이 많아지면 로켓 줄도 길어진다 → 스파이 HUD는 칸 수만큼 줄을 만든다(고정 2줄 아님).

### 확정(2026-10-16)
- 수리키트를 공구상자와 **다른 아이템**(`RepairKit`, 같은 모델, 표시 이름 "수리키트")으로 나눈다.
- 수리키트 수 = **로켓 칸 수**(레시피 값, 기본 = 칸 수). 1개는 스파이 상자, 나머지는 일반 상자.
- 수리키트 50% 방식(위 Q7 사용자 제안 검토) 채택.
- → §26 질문 모두 확정, 구현 대기.

## 26.4 상세 설계(권장안 기준)

### A~D 재료 안전장치(R1) — `EscapeAuthority`·`EscapeManager`
- **A**: `PickUp`·`OpenChest`·`RainbowOpen`이 `State.FlightIndex(actor) >= 0`이면 거절. `HatFly` 때 이륙 위치를 `takeoffPositions[actor]`에 저장하고, `HatEscape`의 `DropAll`은 그 위치(바닥 맞춤)에.
- **B**: `OnPlayerLeft`·`OnPlayerBroken`의 위치 기본값을 원점 대신 `FallbackDropPoint()` = 쿠키 스폰(`Spawn_Cookie_Q1`) 근처 `DropPointNear`로.
- **C**: `SafeDropPosition(pos)` 하나로 모든 바닥 놓기를 거른다 — 술래방 안(`InMonsterRoom`)·맵 밖(`IsOutsideMap`)·높이 차가 줍기 범위(2.5 m) 밖이면 가장 가까운 건물 둘레 `DropPointNear`로 옮긴다. `PutOnGround`에서 부른다.
- **D**: 방장 `Tick`에서 2초마다 검사(순수 함수 `MissingMaterials(state, needed, isReachable)`로 분리해 시험): 수리 안 된 활성 건물 재료와 로켓에 아직 필요한 재료 각각에 대해 "닿는 복사본"(일반 상자 안, 닿는 바닥, 판에 남은 사람이 든 것)이 0개면 새 아이템을 빈 일반 상자에 만들고 쿠키에게 "○○이(가) 다시 생겼다" 알림. 건물·로켓에 이미 들어간 것은 세지 않는다.

### 수리 게이지 버그(R12)
1. **원인 확인(먼저)**: 방장이 거절할 때마다 사유를 `Debug.Log`(`[EscapeAuthority] RepairBegin rejected: suspect/far/busy/notMaterial`)하고, 시험용으로 `IsSuspect`를 강제로 켠 Play Mode에서 증상을 재현한다.
2. **NetGuard**: 이동 의심 중 거절은 "위치가 중요한 요청"(줍기·상자·탈출·로켓·수리 시작)만으로 좁히고, `RepairStop`·`RepairFinish`·`DropAll` 같은 끝내는 요청은 받는다. 의심 시간 3초 → 1초, 판정에 낙하 복귀·들림 풀림을 예외로 추가(`moveExemptUntil`).
3. **화면**: 링을 누른 시간이 아니라 **방장 게이지 기준**으로 그린다(시작 0.6초 안에 `Repairer`가 내가 아니면 `RepairBegin`을 다시 보내고, 3번 실패하면 손 떼고 "잠시 후 다시 시도" 알림).
4. 방장 교체 뒤 `repairSlots`가 없으면 그 사람이 들고 있는 맞는 재료 칸을 다시 찾는다(멈추지 않게).

### 준비 시간(R2)
- `ChestsVisibleIn(Prepare) = false`(사냥부터 등장 연출, 예전 N1과 같게), 방장 `OpenChest`도 준비 중이면 거절.
- `VoiceRecorderPanel`: 대기실에서만, `PrepareEndTime`이 기록되면(게임 시작) 숨김. 녹음 중이면 멈추고 저장.

### 로켓 재료·수리키트·스파이 HUD(R3·R14) — `EscapeState` v6
- `Initialize`: 활성 건물 재료 중 서로 다른 2개를 골라 로켓 칸 2개의 `Accepts`를 **그 재료 하나씩**으로.
- 상태에 `RocketKitHalves`(0~1) 추가: 수리키트를 넣으면 키트는 없어지고 +1. 2가 되면 남은 칸 중 첫 칸을 `RocketFilled`로 채우고 0으로.
- 재료를 넣으면 그 칸이 채워지고 재료는 상자에 다시 생김(지금과 같음). 수리키트는 다시 안 생김.
- HUD 스파이 로켓 영역(3줄): `기어 ✓/✗`, `원유 ✓/✗`(아이콘·이름), `수리키트 1/2`. 스파이 화면에서 손에 든 재료 이름이 보이게(`EscapeHud` 296행의 "?" 조건을 건물 줄에만 남김).

### 해체 → 스파이 인벤토리(R15)
- `CanDismantle`에 `!HoldsTwoHanded(actor)` 추가(화면 `QuadrantBuilding.CurrentMode`도 같은 조건). 도구를 쓰면 칸이 비므로 빈 칸은 늘 있다.
- `Dismantle`: 재료를 `Give(actor, item, 건물 옆)`으로 스파이에게. 쿠키 알림은 "스파이가 ○○을 가져갔다"만.
- D 안전장치 덕분에 스파이가 훔친 채 맵 밖으로 사라져도(잡힘·나감은 떨굼) 재료가 없어지지 않는다.

### 괴물(R4·R9·R10)
- 폭탄: `BombMaxCharges = 1`. HUD 문구 "폭탄 준비됨 / 설치됨 / 20초"(스킬 UI로 옮김).
- 이름표: `PlayerBillBoard`가 0.5초마다 "내가 괴물이고 이 캐릭터가 괴물이 아니면 숨김"으로 `nameText.enabled`를 정한다.
- AI 잡기: 방장 `DecoyCatch` → 상태에서 지우면서 알림 `DecoyCaught(id, 괴물 액터)`(새 `EscapeNoticeKind`). 괴물 본인은 `PlayGrabKill()`(상태 동기화로 모두에게). 모든 화면의 `DecoyView`는 알림을 받으면 바로 사라지지 않고 괴물 `Grab_Socket`에 붙어 처형 쿠키와 같은 진행값으로 눌림·축소 후 2.6초 뒤 사라짐.

### AI(R8·R13)
- 마녀 타임: `StartWitchTimer`에서 `State.Decoys.Clear()`(탈출구 열림과 같은 방식).
- 목소리 간격: 녹음기가 붙은 AI는 `VoiceAt` 이후 `DecoyVoice.PlaysAt(voiceAt, seed, n)` = 앞 재생 끝 + 5~20초(씨앗값으로 모든 화면 같은 순간)에 한 번씩 재생, AI가 사라질 때까지. 걷기 없음(Q10 답에 따라). 시험: 간격이 5~20초이고 화면마다 같다.

### 모자 자동 비행(R11)
- `HatFlight`: 40 m에 오른 뒤 입력을 보지 않고 `AutoDirection(pos, mapRect)` = 가장 가까운 가장자리 방향으로 10 m/s 직진. 순수 함수 시험.

### 스킬 UI(R5) — 새 `SkillBarHud`(코드로 만듦, 우측 하단)
- 칸마다: 키 글자·이름·아이콘(임시 색 사각형)·쿨타임 어둡게 덮기(남은 비율로 위에서 아래)·남은 초.
- 칸 정보는 `ISkillSlot`(이름·키·`CooldownRemaining`·`CooldownTotal`·`State` 준비/사용 중/설치됨) — 괴물 돌진(`MonsterTentacleDash`에 남은 시간 공개 속성 추가), 소음폭탄(상태의 폭탄·`SpentAt`), 회피(쿨타임을 두면 `HideOrSeekPlayer`에 추가), 생존자 스킬(빈 칸 "미정").
- 역할이 바뀌면(판 시작·관전) 칸을 다시 만든다. 문구는 `EscapeTextsSO`(한글은 에셋).

### 입력 장치(R6) — 새 `InputDevices`(OutputDevices와 같은 모양)
- `Microphone.devices` 목록, PlayerPrefs `TOC_InputDevice`(빈 값 = 기본 장치), 없으면 기본으로.
- `SoundSettingsInstaller`가 설정 창에 "입력 장치" 줄(드롭다운·새로고침·소리 크기 막대)을 프리팹에 추가. `VoiceRecorderPanel`과 음성 채팅이 이 장치를 쓴다.

### 대기실 음성 채팅(R7) — Photon Voice 2(Q2 답에 따라)
- 사용자: Asset Store에서 **Photon Voice 2** 가져오기, Photon 대시보드에서 Voice 앱 ID를 만들어 `PhotonServerSettings`에 넣기.
- 코드: `LobbyVoiceChat`(대기실에만): 대기실에 들어오면 음성 연결·송신 켬, 나가면(맵·LobbyScene) 끔. 마이크 = `InputDevices.Selected`, 출력 = 게임 출력 장치(AudioSource라 출력 장치 설정을 따른다). 내 마이크 끄기 버튼, 말하는 사람 이름 옆 표시.
- 녹음(5초)과 음성 채팅이 마이크를 동시에 잡지 않게, 녹음하는 동안은 송신을 잠시 끈다.

### 안 쓰는 것 정리(R16)
1. 목록 만들기: 위 §26.2 후보 + 에디터 스크립트로 "씬·프리팹·SO·코드 어디에도 안 쓰이는 스크립트·프리팹·재질·소리" 표를 문서에 붙인다.
2. 확인 받은 뒤 지움: `GameSceneCore`의 `ColorSlotPanel`·`PaintManagers`·`SurvivalTimer`, 색칠 UI 스크립트 6개, 레시피·설정·문구의 옛 필드(`FormerlySerializedAs` 없이 지워도 되는 것만), 시험 정리.
3. `PlayerPaintCanvas`(색깔 물풍선)는 남긴다.

## 26.5 필요한 것
- 패키지: **Photon Voice 2**(사용자 가져오기) + Voice 앱 ID.
- 3D 없음(스킬 아이콘은 임시 색 사각형, 나중에 그림으로 교체).

## 26.6 영향·위험
- `EscapeState` 형식 5 → 6(로켓 키트 진행값) — 멀티는 모두 같은 빌드여야 한다(`GameVersion` 7).
- NetGuard 완화: 끝내는 요청만 받으므로 조작으로 얻는 것은 없다.
- Photon Voice: 무료 요금제 동시 접속 20명, 음성 트래픽이 메시지 수에 더해진다(대기실에서만 켜서 최소화).
- 정리: 지운 스크립트를 쓰는 씬·프리팹이 있으면 Missing Script가 된다 → 지우기 전에 참조 0 확인, 지운 뒤 전체 시험·빌드.

## 26.7 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| H0 | §26.3 질문 답 반영, 문서 확정 | ✅ 2026-10-16 |
| H1 | A~D 재료 안전장치 + 시험 | ✅ 2026-10-16 — 재료 복구(2초 검사·빈 상자에 다시 만듦)·안전 바닥 위치·대체 위치(쿠키 시작점 옆)·비행 중 줍기/상자 금지. Play Mode: 초록 재료 2개를 없애자 4초 안에 상자로 복구 |
| H2 | 수리 게이지 버그: 원인 확인 → NetGuard·재시도·화면 링 + 시험 | ✅ 2026-10-16 — NetGuard는 위치가 필요한 요청만 막음(1초)·시작점 이동 예외·거절 사유 로그·링은 방장 게이지·0.6초 재시도 3번·뗄 때까지 누르고 방장 Tick이 완료. Play Mode: 계속 누르자 방장이 완료(가동됨) |
| H3 | 준비 시간 상자 숨김·열기 금지, 녹음 버튼 표시 조건 | ✅ 2026-10-16 — 준비 시간 상자 숨김(ChestsVisibleIn(Prepare)=false)·열기 금지(클라·방장)·녹음 버튼은 방장이 시작하면 숨김·녹음하면 HasVoice. Play Mode: 준비 시간에 상자 0개 |
| H4 | 로켓 재료 지정·수리키트 2번=1칸(상태 v6)·스파이 HUD + 시험 | ✅ 2026-10-16 — 로켓 재료 맵별 고정·없는 재료는 스파이 상자에 추가·수리키트 별도 아이템(공구상자 모델)·키트 수=칸 수·50% 규칙(v6 KitHalf)·스파이 HUD(제목+칸별 %/✓+키트 사용 수)·로켓 재료 이름은 스파이에게 보임. Play Mode(공장): 키트1 → 50%/50%, 키트2 → 원유 ✓ |
| H5 | 해체 → 스파이 인벤토리, 두 손이면 불가 + 시험 | ✅ 2026-10-16 — 해체한 재료는 스파이 손으로·두 손이면 불가·쿠키에게는 '가져갔다'만. Play Mode: 해체 후 손에 마카롱 바퀴, 알림 1개 |
| H6 | 괴물: 폭탄 1개·이름표 숨김·AI 잡기 동작 | ✅ 2026-10-16 — 폭탄 1개(치움·터짐 뒤 20초)·괴물 화면에서 쿠키·스파이 이름표 숨김·AI 잡기 = GrabKill 2.63초(손에 들려 눌림 → 사라짐, 그동안 괴물 정지). Play Mode: 진행도 0→0.86 동안 AI가 Grab_Socket을 따라 올라가 눌리고 사라짐, 폭탄 두 번째는 거절 |
| H7 | AI: 마녀 타임에 모두 사라짐, 녹음 목소리 5~20초 간격 + 시험 | ✅ 2026-10-16 — 마녀 타이머 시작 때 AI 모두 사라짐 + 알림(4초 뒤)·녹음기 AI는 제자리에서 5~20초 간격 재생(DecoyVoice)·녹음 없으면 녹음기 못 씀·기본 합성 목소리 삭제·DecoyWalk 삭제. Play Mode: AI 10 → 0 |
| H8 | 헬리콥터 모자 자동 비행 + 시험 | ✅ 2026-10-16 — 40 m 뒤 가장 가까운 가장자리로 초당 10 m 자동 비행(입력 없음). Play Mode: 왼쪽 가장자리로 날아가 탈출 |
| H9 | 스킬 UI(우측 하단·쿨타임) | ✅ 2026-10-16 — 오른쪽 아래 스킬 칸 2개(SkillHud): 괴물 돌진(15초)·소음폭탄(20초/설치됨), 쿠키·스파이 회피(새 3초 쿨타임)·미정. 키 이름은 KeyBindings. Play Mode: 회피 18초 표시, 괴물 설치됨 |
| H10 | 입력 장치 선택(설정) → §27 K3로 옮김 | ✅ 2026-10-16 — §27 K3(입력 장치 탭)으로 구현 |
| H11 | 대기실 음성 채팅(Photon Voice 2 — 가져옴 ✅): 말하기 키(Q3·Q19)·누르면서/항상 말하기(§27 K3) | ✅ 2026-10-16 — 대기실 거리 음성 채팅(VoiceChat: PunVoiceClient+Recorder, 3 m~25 m, VoiceChatSettingsSO로 씬 지정)·T 누르면서/항상 말하기·마이크 선택·다시 녹음·들어보기·녹음 중 송신 멈춤·목록 녹음 표시·녹음 안 한 사람 있으면 시작 확인창. Play Mode(온라인 방): 음성 방 입장·모드별 송신 켜짐/꺼짐·실제 5초 녹음 중 마이크 넘김·목록 ●. 실제 소리 전달·확인창은 멀티 확인(H14) |
| H12 | 안 쓰는 것 목록 → 확인 → 삭제 | ✅ 2026-10-16 — GameSceneCore에서 ColorSlotPanel·PaintManagers·SurvivalTimer·PaintPhaseController 삭제, 스크립트 7개·BrushSettings 에셋·PhotonVoice Demos 삭제, IsPaintScene → EscapeManager.IsActive. Play Mode: 맵에 없음·누락 스크립트 경고 없음 |
| H13 | 전체 시험·Play Mode·빌드·문서 | ✅ 2026-10-16 — EditMode 300개 중 299 통과(실패 1 = 예전부터 기록된 옛 Game_CursedCandyCarnival 통행 시험)·빌드 Builds/Reform26Check 성공(오류·경고 0)·결과 §26.10 |
| H14 | 멀티 확인(사용자) | ⬜ |

## 26.8 추가(2026-10-16) — 탈출 뒤 관전

### 요청
- R17: 쿠키가 모두 탈출하면 스파이 시점을 볼 수 없다 → **탈출한 쿠키도 일반 쿠키와 스파이를 함께** 볼 수 있게.
- R18: 지금은 탈출 뒤 Space를 눌러야 관전이 된다 → **탈출하면 자동으로 다른 사람 관전**으로.

### 지금 코드(읽은 결과)
- 규칙 `Monster/SpectateRules.IsCandidate`: 탈출(`SpectatorKind.Escaped`) → 남은 **일반 쿠키만**(스파이·괴물 제외). 잡힘(`Broken`) → 남은 쿠키 전부(스파이 포함), 괴물은 프리팹 설정(`HideOrSeekPlayer.prefab`의 `SpectatorController.targets` = `AliveCookies` → 괴물 안 봄). 시험: `Request1009Tests`(관전 표).
- 탈출 순간 `EscapeCharacterState.OnStateChanged` → `SpectatorController.EnterSpectatorMode(Escaped)` → `SwitchToNext()`로 첫 후보를 바로 따라가고, 보던 사람이 후보가 아니게 되면 0.5초마다 다시 찾는다(코드상 자동 전환은 있다).
- 후보가 하나도 없으면(`SwitchToNext`) 카메라 추적을 풀고 **마지막 자리에 멈춘다**. 쿠키가 모두 나가고 스파이만 남으면 탈출한 쿠키는 늘 이 상태 → "스파이를 못 본다"가 이 경우다.
- "Space를 눌러야 관전"은 코드만으로는 원인을 확정하지 못했다. 유력한 경우: ① 위처럼 후보가 없어 화면이 멈춘 것을 Space로 넘기려 한 것, ② 첫 탈출 순간 마녀 등장 연출(앞 샷 3초 + 10초)이 카메라를 잡아, 연출이 끝날 때까지 관전 화면이 보이지 않는 것(연출 중에는 Space도 막힌다), ③ 탈출 순간 고른 사람이 곧바로 탈출·잡혀 다음 사람을 찾는 사이(0.5초) 멈춘 것.

### 설계
1. **규칙**: `SpectateRules.IsCandidate` — 탈출한 사람도 **쿠키 전부(스파이 포함)** 를 본다. 괴물은 지금처럼 보지 않는다(잡힌 사람만 프리팹 설정에 따름). 탈출한 스파이도 같다(로켓 발사 7초를 본 뒤 남은 쿠키·다른 스파이). 시험 표를 고친다.
2. **자동 관전 보장**(`SpectatorController`):
   - 탈출 순간 바로 후보 중 첫 사람을 따라간다(지금과 같음) + **"관전 중인데 카메라가 아무도 따라가지 않거나 내 숨겨진 몸을 따라가면"** 0.5초마다 다시 고른다.
   - 마녀 연출이 끝나는 순간(`PlayerInput.CutsceneActive`가 꺼질 때) 한 번 더 확인해 관전 대상으로 돌아온다.
   - 보던 사람이 탈출·잡히면 즉시(0.5초 기다리지 않고) 다음 사람으로.
   - 원인 확인용으로 대상이 바뀔 때마다 `Debug.Log`(누구 → 누구, 이유)를 남기고, 멀티에서 재현되면 그 로그로 확정한다.
3. **볼 사람이 없을 때**: 실제로는 스파이 로켓 발사 연출(약 7초)뿐 — 그동안 관전 중인 모두가 발사되는 로켓을 본다(§26.9.1 Q23 검토).

### 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| H15 | 관전 규칙(탈출해도 스파이 포함) + 자동 관전 보장 + 시험 | ✅ 2026-10-16 — 탈출한 사람도 스파이 포함 남은 쿠키 전부를 봄(괴물 제외)·보던 사람이 사라지면 바로 넘김·연출 끝나면 다시 붙임·로켓 발사 동안 모두 로켓·대상 바뀔 때 로그·모자 비행·들림·갇힘도 관전 대상. 시험 통과(Spectate_CandidateTable). 여러 명 관전은 멀티 확인(H14) |

## 26.9 전체 계획에서 남은 질문(2026-10-16)

| # | 질문 | 권장안 |
|---|---|---|
| Q23 | 관전할 사람이 아무도 없을 때(예: 남은 사람이 괴물뿐이거나, 잡힌 사람 화면) | 지금처럼 마지막 자리에 멈추지 않고 **맵 전체를 위에서 내려다보는 화면**으로 바꾼다(남은 사람이 생기면 다시 따라감) | - 이런 예외적인 상황이 있는지 알려줘
| Q24 | **채팅**: 지금 채팅은 방 안 모두에게 간다(`GameManager` RPC `RpcTarget.All`). 탈출·잡힌 사람이 스파이를 관전하면서 채팅으로 "○○가 스파이"라고 알려 줄 수 있다 | 판 진행 중에는 **탈출·잡힌 사람의 채팅은 탈출·잡힌 사람끼리만** 보인다(남은 사람·괴물에게 안 보임). 판이 끝나면 다시 모두 | - 권장안대로 간다.
| Q25 | 대기실 음성 채팅 범위 | 거리와 상관없이 **방 안 모두가 같은 크기로** 듣는다(가까울수록 크게 하는 방식은 쓰지 않음) | - 거리와 상관 있어야된다. 거리가 멀어지면 멀어지고, 가까우면 가까워진다. 이는 나중에 GameScene에서도 사용이 될 수 있기 때문이다.
| Q26 | 녹음: 다시 녹음·들어보기 | 대기실에서 게임 시작 전까지 몇 번이든 다시 녹음, **"들어보기"** 버튼, 마지막 녹음을 쓴다 | - 권장안대로 간다. 방장은 녹음을 못한사람이 있을 때 녹음하지 못한 플레이어가 있습니다. 게임을 진행하시겠습니까? 라는 문구를 한 번 보여주고 예, 아니오 버튼으로 게임 시작 여부를 판단할 수 있어야 한다.
| Q27 | 녹음기 아이템이 상자에서 나왔는데 주운 사람이 녹음을 안 했다면 | 그 사람은 쓸 수 없다(Q11). 쿠키·스파이 중 **아무도 녹음하지 않은 판에는 녹음기를 상자에 넣지 않고** 스케이트·호박으로 바꾼다 | - 아니다. 바꾸지 않는다.
| Q28 | Photon Voice와 같이 들어온 **데모 폴더**(`Assets/Photon/PhotonVoice/Demos`, 데모 씬 7개·데모 어셈블리) | 지운다(빌드에는 안 들어가지만 컴파일 시간·검색에 섞인다). Q17 보류는 옛 게임 파일만으로 본다 | - 지운다.
| Q29 | 구현 순서 | ① 버그·안전(H1 재료 안전장치, H2 수리 게이지, H15 관전) → ② 판 규칙(H3~H8) → ③ 설정 메뉴(§27 K1~K6) → ④ 음성 채팅·녹음(H11, 입력 장치가 필요) → ⑤ 스킬 UI(H9)·정리(H12) → ⑥ 전체 시험(H13·K7·K8). 단계마다 컴파일·시험·Play Mode 확인 뒤 문서에 ✅ | - 권장안대로 간다.

### 26.9.1 답 정리(2026-10-16)
- Q24: 판 진행 중 탈출·잡힌 사람의 채팅은 탈출·잡힌 사람끼리만, 판이 끝나면 모두.
- Q25: **거리에 따라 커지고 작아지는 음성**(3D). 대기실에서 먼저 쓰고, 나중에 게임 씬에서도 켤 수 있게 만든다(씬별 켜기 설정).
- Q26: 다시 녹음·들어보기, 마지막 녹음 사용. **방장이 시작을 누를 때 녹음 안 한 사람이 있으면 "녹음하지 못한 플레이어가 있습니다. 게임을 진행하시겠습니까?" + 예/아니오**(예 = 시작, 아니오 = 취소). 녹음 여부는 플레이어 속성 `HasVoice`(본인이 씀).
- Q27: 녹음기 아이템은 바꾸지 않는다(아무도 녹음 안 해도 상자에 그대로).
- Q28: `Assets/Photon/PhotonVoice/Demos`를 지운다.
- Q29: 권장 순서대로.

### Q23 검토 — 관전할 사람이 아무도 없는 상황이 실제로 있는가
관전 후보 = 아직 판에 남은 쿠키·스파이(§26.8 규칙 변경 뒤, 괴물 제외). 남은 사람이 없으면 방장이 **바로 게임을 끝낸다**(모두 해결 → 결과 화면, `EscapeRules`). 그래서 "볼 사람이 없는데 판이 계속되는" 경우는 거의 없다.

| 상황 | 볼 사람 없음 | 얼마나 |
|---|---|---|
| 마지막 남은 사람이 스파이이고 로켓을 타서 발사 연출 중(판 끝을 연출 동안 미룸) | 있음 — 스파이는 탑승 순간 후보에서 빠진다 | 약 7초(발사 연출) 뒤 결과 화면 |
| 보던 사람이 탈출·잡힌 순간, 다음 사람을 찾기 전 | 순간 | 0.5초 이하(§26.8에서 즉시 전환으로 줄임) |
| 마녀 연출(등장·밟기) | 없음 — 모두 같은 연출 화면을 본다 | — |
| 남은 사람이 모자로 비행 중·들려 감·갇힘 | 없음 — 이 사람들도 관전할 수 있다 | — |
| 남은 사람이 방을 나감 | 나간 사람이 마지막이면 바로 결과 화면 | — |

- **결론**: 실제로 생기는 것은 **스파이 로켓 발사 연출 동안(약 7초)** 하나다. 이때 관전 중인 모든 사람이 **발사되는 로켓을 보게** 한다(로켓에 탄 스파이가 지금 보는 것과 같은 화면). 위에서 내려다보는 화면은 만들지 않는다.

### 26.9.3 Q23 답(2026-10-16)
1. 마지막 스파이가 로켓을 타고 발사되는 동안 관전 중인 모두가 로켓을 본다(그 뒤 게임이 끝난다).
2. 보던 사람이 탈출하거나 잡히면 **바로** 다음 사람으로 넘어간다.
3. 보던 사람이 마지막이면 게임이 끝나므로 따로 처리하지 않는다.
4. 마녀 연출은 모두 같은 화면이라 그대로.
5. 모자로 나는 사람·다른 쿠키에게 들려 가는 사람·감옥 풍선에 갇힌 사람도 관전할 수 있다(지금 코드도 이 셋을 빼지 않는다 — `HideOrSeekPlayer.IsSpectatable` = 맵을 떠나지 않았고 잡히지 않음. 시험에 넣어 지킨다).

### 26.9.2 추가 질문
| # | 질문 | 권장안 |
|---|---|---|
| Q30 | 거리 음성의 거리 값 | **3 m 안은 최대 크기, 멀어질수록 작아져 25 m 밖에서는 안 들림**(대기실 크기 기준, 설정 SO 값이라 나중에 바꾸기 쉬움). 게임 씬에서 켤 때는 따로 정한다 | - 권장안대로(2026-10-16). 시험하면서 수치 조정 가능 |
| Q31 | 녹음 여부 표시 | 대기실 플레이어 목록 이름 옆에 녹음 아이콘(했음/안 했음)을 모두에게 보인다 — 방장이 시작 전에 누가 안 했는지 알 수 있다 | - 권장안대로(2026-10-16) |

---


## 26.10 결과(2026-10-16) — §26 H1~H15 · §27 K1~K8 구현 완료

| 항목 | 한 일 | 확인 |
|---|---|---|
| H1 재료 안전장치 | 2초마다 방장이 닿을 수 있는 재료를 세어 없으면 빈 상자에 다시 만듦(`MaterialRestored` 알림), 바닥 위치 보정(`SafeGroundPoint`), 위치 모를 때 쿠키 시작점 옆(`FallbackDropPoint`), 비행 중 줍기·상자 금지, 모자 탈출 때 이륙 자리에 떨굼 | Play Mode: 재료 2개를 없애자 4초 안에 상자로 복구 |
| H2 수리 게이지 | NetGuard는 위치가 필요한 요청만 1초 막음, 시작점 이동 예외, 거절 사유 로그, 링 = 방장 게이지, 0.6초 재시도 3번 → "다시 시도", 뗄 때까지 누르면 방장 Tick이 완료 | Play Mode: 계속 누르자 가동 |
| H3 준비 시간 | 상자 숨김·열기 금지, 녹음 버튼은 시작하면 숨김 | 준비 시간 상자 0개 |
| H4 로켓·수리키트 | 상태 v6(`KitHalf`·AI `CaughtBy`), 맵별 로켓 재료, 없는 재료는 스파이 상자에 추가, 수리키트 별도 아이템(아이콘 새로 구움), 키트 수 = 칸 수, 50% 규칙, 스파이 HUD | 공장: 키트1 → 50/50, 키트2 → ✓ |
| H5 해체 | 뺀 재료는 스파이 손으로, 두 손이면 불가, "가져갔다"만 | 해체 뒤 손에 재료 |
| H6 괴물 | 폭탄 1개·20초, 괴물 화면에서 쿠키·스파이 이름표 숨김, AI 잡기 = GrabKill 2.63초 | 진행도 0→0.86 동안 손에 들려 눌리고 사라짐 |
| H7 AI·목소리 | 마녀 타이머 때 AI 전부 삭제 + 4초 뒤 알림, 녹음기 AI는 제자리에서 5~20초 간격(`DecoyVoice`), 녹음 없으면 못 씀, 기본 합성 목소리·`DecoyWalk` 삭제 | AI 10 → 0 |
| H8 모자 | 40 m 뒤 가장 가까운 가장자리로 자동 비행 | 왼쪽 가장자리로 날아가 탈출 |
| H9 스킬 UI | `SkillHud`(오른쪽 아래 2칸), 회피 3초 쿨타임 | 쿠키 회피 18초·괴물 돌진/설치됨 |
| H11 음성 채팅 | `VoiceChat`(Photon Voice, 3~25 m 거리, `VoiceChatSettingsSO`로 씬 지정 — 지금 GameLobbyScene), T 누르면서/항상, 녹음 중 송신 멈춤·마이크 넘김, 다시 녹음·들어보기, 목록 ●, 시작 확인창 | 온라인 방: 음성 방 입장·모드별 송신·실제 녹음 |
| H12 정리 | 색칠 UI·`PaintManagers`·`SurvivalTimer`·`PaintPhaseController` 등 스크립트 7개·BrushSettings·PhotonVoice Demos 삭제 | 맵에 없음, 누락 스크립트 없음 |
| H15 관전 | 탈출해도 스파이 포함 쿠키 전부, 즉시 넘김, 연출 뒤 다시 붙임, 로켓 발사는 모두가 봄, 로그 | 시험 통과 |
| 채팅(Q24) | 판 중 탈출·부서진 사람 채팅은 같은 처지에게만(`ChatRules`) | 시험 통과 |
| K1~K7 설정 | `KeyBindings`(조작 21개, PC 저장, 같은 묶음 겹침 빨강), `SettingsMenu` 프리팹(조작키·출력 장치·입력 장치), ESC 메뉴 계속하기·방 설정·설정·나가기, LobbyScene ESC(게임 종료 확인), 괴물 V 전환 삭제 | 세 씬 Play Mode |

- 시험: EditMode 300개 중 299 통과. 실패 1 = `MapCompactTests.MapScene_PassabilityIsClean("CursedCandyCarnival")`(옛 `Game_` 맵, 예전부터 기록됨).
- 빌드: `Builds/Reform26Check/` 성공(오류·경고 0, 58초).
- 남은 일(H14·G16 멀티 확인, 사용자): ① 두 PC에서 대기실 음성이 3 m 안에서 크게, 25 m에서 0으로 들리는지·T 누르면서 말하기 ② 녹음 안 한 사람이 있을 때 시작 확인창 ③ 관전: 쿠키가 모두 탈출한 뒤 스파이를 보는지·보던 사람이 탈출하면 바로 넘어가는지·로켓 발사를 모두 보는지 ④ 괴물 화면 이름표 ⑤ 다른 사람 AI 잡기 동작이 세 번째 화면에서도 보이는지.
- 참고: Play Mode 중 한 번 Unity 내부 assert(`PersistentManager.cpp`, 스택 없음)가 떴고 다시 나지 않았다 — 게임 코드와 무관.

### 26.10.1 후속 수정(2026-10-19, 사용자 확인 결과)

| 요청 | 원인 | 고침 | 확인(Play Mode) |
|---|---|---|---|
| AI를 잡을 때 쿠키 부서지는 연출이 없음 | AI 가루를 따로 만들지 않고 소리만 냈다 | `DecoyView`가 진짜 쿠키(`CookieLifeStatePresenter`)와 같은 진행도에 눌림 소리 → 같은 가루 VFX 프리팹(괴물 손 위치, 앞쪽으로) → 사라짐 | 진행도 0.66에서 가루 파티클 생성·화면에 가루 |
| E 조준 때 빨간 표시가 안 보임(흰 E 안내) | AI는 일반 상호작용(흰 E 아이콘)으로 잡았다 | `MonsterGrabKillTrigger`가 AI도 조준 대상으로 찾는다(`AimDecoy`) — 조준점 빨강·머리 위 빨간 마름모·조준 소리·E 잡기가 진짜 쿠키와 같다. AI는 더 이상 흰 E 안내를 띄우지 않는다 | 조준 시 빨간 표시, 흰 안내 없음, 잡기 동작 |
| 진짜 쿠키를 잡으면 "'닉네임'이(가) 잡혔습니다!" | 없었다 | 방장 `OnPlayerBroken`(괴물이 잡음)이 `CookieCaught` 알림 → 모두에게. 닉네임 끝 글자로 이/가/이(가). 스파이면 스파이 알림은 2.5초 뒤 | 알림 표시 |
| 부서진 쿠키의 AI가 모두 사라져야 함 | 남아 있었다 | `OnPlayerBroken`이 그 사람 AI(잡히는 중 제외)를 지운다 — 가루와 함께 사라짐 | AI 10 → 0 |
| 녹음 "들어보기"가 안 들림 | ① 녹음 시작 순간 음성 채팅이 마이크를 닫으며 녹음까지 끊을 수 있었다 ② 8 kHz 직접 녹음(지원 안 하는 마이크 많음) ③ 녹음이 매우 작았다(최대 0.045) | 음성 채팅이 마이크를 놓은 뒤 시작, 마이크 본래 주파수(48 kHz)로 녹음 → 8 kHz로 줄임, 자동 크기 맞춤(최대 12배) | 온라인 방: 48 kHz 녹음, 크기 0.018 → 0.22, 들어보기 재생 중 |

- 이 PC의 마이크는 `Microphone (High Definition Audio Device)`(기본 선택)와 `머리에 거는 수화기 (Buds3 Pro …)` 두 개 — 실제로 쓰는 마이크가 다르면 설정 → 입력 장치에서 고른다.
- 시험: 303개 중 302 통과(실패 1 = 예전부터 기록된 옛 `Game_` 맵 통행 시험), 새 시험 4개(받침 조사·녹음 줄이기·크기 맞춤).
- 추가(2026-10-19): 녹음하는 5초 동안 들어오는 음성 채팅도 끈다(`VoiceChat` — 스피커로 나온 남의 목소리가 녹음에 섞이지 않게). 녹음 중에는 원래도 내 음성을 보내지 않는다. Play Mode(온라인 방): 녹음 중 들어오는 소리 꺼짐 → 끝나면 다시 켜짐.
- 추가(2026-10-19): 조작키 "기본값으로"는 확인창("모든 키를 기본값으로 되돌리시겠습니까?" 예/아니오, Esc = 아니오)을 거친다(`KeyBindingsPage`, 프리팹은 `SettingsMenuInstaller.AddResetConfirmToPrefab`). Play Mode: 아니오 → 그대로, 예 → 기본값. 시험 304개 중 303 통과(실패 1 = 옛 `Game_` 맵).

# 27. 2026-10-16 설정 메뉴 개편 — 조작키 설정(키 바꾸기·중복 경고) · 방 설정 이름 · 설정 = 조작키/출력 장치/입력 장치 · 세 씬 모두 ESC (단계 K0~K8)

> 상태: **계획 — 질문 답 반영(§27.3.1), 구현 대기**. §26의 입력 장치(H10)·말하기 설정은 이 메뉴에 들어간다.

## 27.1 요청 정리

| # | 요청 |
|---|---|
| S1 | 설정 창에 **조작키 설정**. 예: 상호작용 E — E를 누른 상태에서 다른 키를 누르면 그 키로 바뀐다 |
| S2 | 중복 키는 허용하되 **빨간색으로 중복 경고** |
| S3 | 지금 게임에서 키로 조작하는 **모든 것**을 넣는다 |
| S4 | 대기실에서 방장만 보이는 "설정"의 이름을 **"방 설정"** 으로 |
| S5 | 메뉴에 새 **"설정"**: 그 안에 지금 "소리"를 넣고 이름을 **"출력 장치"** 로. 설정을 누르면 **조작키 설정·출력 장치·입력 장치**가 보인다 |
| S6 | 이 설정 메뉴는 **LobbyScene·GameLobbyScene·게임 씬** 모두 ESC로 연다 |

## 27.2 지금 코드(읽은 결과)

**입력** — 모든 게임 입력은 `Core/PlayerInput`(정적) 한 곳에서 읽고, 키 값은 `Resources/InputBindings`(`InputBindingsSO`)에서 온다. 다른 파일에서 키를 직접 읽는 곳은 ESC(`EscMenu`·`SoundSettingsPanel`)뿐이다.

| 동작 | 지금 키 | 읽는 곳 |
|---|---|---|
| 이동(앞·뒤·왼·오른) | W·S·A·D(+방향키) — **Input Manager 축 "Horizontal"/"Vertical"**, 실행 중에 바꿀 수 없다 | `PlayerInput.Move` |
| 달리기 | Left Shift | `RunHeld` |
| 점프 | Space | `JumpPressed` |
| 회피 | Left Ctrl | `DodgePressed` |
| 들기(다른 쿠키) | F | `GrabPressed` |
| 상호작용(상자·건물·문·잡기 등) | E | `InteractPressed`·`InteractHeld` |
| 아이템 떨어뜨리기 | G | `DropPressed` |
| 도구 쓰기 | 마우스 왼쪽 | `UseToolPressed` |
| 인벤토리 칸 1~4 | 1~4(+숫자 패드) — **코드에 고정** | `SlotKeyPressed` |
| 시점 회전 / 스턴건 조준 | 마우스 오른쪽 | `CameraRotateHeld` |
| 괴물 돌진 | Left Shift(달리기와 같은 키 — 역할이 달라 겹치지 않음) | `TentacleDashPressed` |
| 괴물 소음폭탄 | Q | `SkillPressed` |
| 괴물 1·3인칭 전환(시험용, `AllowMonsterViewToggle`) | V | `ToggleViewPressed` |
| 관전 다음 사람 | Space | `SpectateNextPressed` |
| 채팅 보내기 | Enter | `ChatSubmitReleased` |
| ESC 메뉴 | Esc — 코드에 고정 | `EscMenu.Update` |
| (색칠 버튼 `paintButton`·붓 크기 휠 — 색칠 삭제로 쓰지 않음) | | |
| (새) 말하기 | §26 Q3·Q19 | — |

**메뉴**
- `GameManager/EscMenu`: 계속하기 · (방장만) **설정**(= 방 설정 `RoomSettingsMenu`) · **소리**(`SoundSettingsPanel`) · 나가기. 열리면 `PlayerInput.IsMenuOpen = true`(조작 멈춤, 커서 풀림).
  - 게임 씬: `GameSceneCore.prefab/Canvas/EscMenu`(계속하기·소리·나가기).
  - 대기실: `GameLobbyScene/Canvas/EscMenu`(계속하기·소리·설정·나가기).
  - **LobbyScene에는 ESC 메뉴가 없다** — 오른쪽 위 "소리" 버튼이 `SoundSettingsPanel`을 열고, 그 창이 ESC로 닫힌다(`closeOnEscape`).
- `SoundSettingsPanel`(프리팹 `04. Prefabs/UI/SoundSettingsPanel.prefab`, 세 곳에 사본): 볼륨 막대 4개(전체·음악·효과·UI) + 출력 장치 드롭다운·새로고침(`Row_Output`). 설치는 에디터 도구 `SoundSettingsInstaller`.
- 문구는 씬·프리팹에 한글로 들어 있다(코드는 영문 기본값).

## 27.3 질문

| # | 질문 | 권장안 |
|---|---|---|
| Q1 | 키 바꾸는 방식: "E를 누른 상태에서 다른 키를 누르면 바뀐다"를 글자 그대로(설정 창이 열린 동안 **지금 키를 누른 채로 새 키를 누르면** 그 동작의 키가 바뀜) 할지, 흔한 방식(**칸을 클릭 → "새 키를 누르세요" → 누른 키로**) 할지 | 둘 다: 칸 클릭 방식 + 설정 창에서 지금 키를 누른 채 새 키를 누르는 방식. Esc는 바꾸기 취소 | - 칸을 클릭 -> 키보드에서 누른키로 바뀜. ESC 기능은 취소
| Q2 | 이동(W·A·S·D)도 바꿀 수 있게 할지 | 바꿀 수 있게. 지금 축 방식을 키 4개(앞·뒤·왼·오른)로 바꾼다. **방향키는 고정 보조 키로 계속 동작**(설정에는 안 보임) | - 바꿀 수 있게 한다.
| Q3 | 마우스 버튼(도구 쓰기·시점 회전)도 바꿀 수 있게 할지 | 바꿀 수 있게(마우스 왼·오른·가운데 + 키보드 키) | - 바꿀 수 있게 한다.
| Q4 | 인벤토리 1~4, 채팅 Enter, Esc는 | 1~4·채팅은 바꿀 수 있게, **Esc는 고정**(메뉴를 못 열게 될 수 있어서) | - 바꿀 수 있게 한다. ESC는 고정.
| Q5 | 중복 경고의 범위: 달리기(Shift)와 괴물 돌진(Shift), 점프(Space)와 관전 다음(Space)은 지금도 같은 키지만 쓰는 때가 달라 문제가 없다 | 같은 때 쓰는 키끼리만 비교: **쿠키 묶음**(이동·달리기·점프·회피·들기·상호작용·떨어뜨리기·도구·칸·말하기·채팅), **괴물 묶음**(이동·돌진·폭탄·상호작용·시점·말하기·채팅), **관전 묶음**. 같은 묶음 안에서 겹치면 빨간색 | - 권장안대로 간다.
| Q6 | 괴물 1·3인칭 전환(V, 시험용)을 목록에 넣을지 | `AllowMonsterViewToggle`이 켜져 있을 때만 보인다 | - 괴물 3인칭 전환은 없애는 방향으로 간다.
| Q7 | 저장 | PC마다 저장(PlayerPrefs), "기본값으로" 버튼, 바꾸면 바로 적용(게임 중에도) | - PC마다 저장으로 한다.
| Q8 | LobbyScene에서 ESC를 누르면 | 작은 메뉴(설정·게임 종료)를 띄운다. 오른쪽 위 "소리" 버튼은 "설정" 버튼으로 바꾼다(또는 없앤다) | - 권장안 대로 한다.
| Q9 | "출력 장치" 칸에 볼륨 막대 4개도 같이 둘지 | 같이 둔다(출력 장치 선택 + 전체·음악·효과·UI 크기). 입력 장치 칸 = 마이크 선택·새로고침·소리 크기 막대·말하기 방식(누르면서/항상)·말하기 키 안내 | - 권장안 대로 한다.
| Q10 | 설정 창 모양 | 한 창 왼쪽에 탭 3개(조작키·출력 장치·입력 장치), 오른쪽에 내용. 조작키는 묶음별 제목 + 줄(동작 이름 · 키 칸)로 스크롤 |  - 권장안대로 간다.

### 27.3.1 답 정리(2026-10-16)
- Q1: **칸 클릭 → 키보드(또는 마우스)에서 누른 키로 바뀜**, Esc = 취소. ("누른 채 바꾸기"는 하지 않는다.)
- Q2·Q3·Q4: 이동 4개·마우스 버튼·인벤토리 1~4·채팅 모두 바꿀 수 있게. Esc만 고정.
- Q5·Q8·Q9·Q10: 권장안(같은 묶음 안에서만 중복 경고 / LobbyScene ESC 메뉴 = 계속하기·설정·게임 종료 / 출력 장치 탭 = 출력 장치 + 볼륨 4개 / 탭 3개 창).
- Q6: **괴물 1·3인칭 전환 기능을 없앤다** — `MonsterViewSwitcher`의 전환 키 처리, `PlayerInput.ToggleViewPressed`, `InputBindingsSO.toggleViewKey`, `GameSettingsSO.allowMonsterViewToggle`을 지우고, 괴물은 늘 기본 시점(`monsterDefaultView`, 지금 1인칭)으로 시작한다.
- Q7: PC마다 저장(PlayerPrefs), "기본값으로" 버튼, 바꾸면 바로 적용.

## 27.4 상세 설계(권장안 기준)

### 키 저장과 읽기 — `Core/KeyBindings`(새, 정적) + `InputBindingsSO`
- 동작 목록 `enum GameAction { MoveForward, MoveBack, MoveLeft, MoveRight, Run, Jump, Dodge, Grab, Interact, Drop, UseTool, Slot1..Slot4, CameraRotate, TentacleDash, Skill, ToggleView, SpectateNext, ChatSubmit, PushToTalk }`.
- 기본값은 `InputBindingsSO`(에셋은 바꾸지 않는다). 사용자가 바꾼 값만 PlayerPrefs `TOC_Key_<동작>`에 저장(KeyCode 이름 — 마우스는 `Mouse0~2`).
- `KeyBindings.Get(action)`, `Set(action, key)`, `ResetAll()`, `event Changed`.
- `PlayerInput`의 각 속성이 `KeyBindings.Get(...)`을 읽도록 바꾼다(호출하는 쪽 코드는 그대로). `Move`는 키 4개 + 방향키로 계산(축 대신).
- 중복 검사(순수 함수, 시험): `KeyBindings.Conflicts(map, groups)` → 같은 묶음 안에서 같은 키를 쓰는 동작 목록.

### 키 바꾸기 UI — `UI/KeyBindingPanel`(새)
- 묶음별 제목(쿠키·괴물·관전·공통) + 줄마다 `동작 이름 | [키 칸]`.
- 칸 클릭 → "새 키를 누르세요" → 다음 키·마우스 입력으로 바꿈(Esc = 취소).
- 겹치는 칸은 빨간 글자·빨간 테두리 + 줄 오른쪽 "중복: ○○"(상대 동작 이름). 겹쳐도 저장된다.
- "기본값으로" 버튼.
- 키 이름 표기: 영문 키 이름 → 짧은 표시(예: `LeftShift` → "L Shift", `Mouse0` → "마우스 왼쪽") — 표시 문자열 표는 SO(한글은 에셋).
- 화면의 E 아이콘(`InteractionPromptUI`)·스킬 UI(§26 H9)는 바뀐 키를 따라간다.

### 설정 창 — `UI/SettingsMenu`(새, 프리팹 `04. Prefabs/UI/SettingsMenu.prefab`)
- 탭 3개: **조작키**(`KeyBindingPanel`) · **출력 장치**(지금 `SoundSettingsPanel` 내용 — 볼륨 4개 + 출력 장치) · **입력 장치**(마이크 드롭다운·새로고침·소리 크기 막대·말하기 방식 "누르면서 말하기/항상 말하기"·말하기 키 표시).
- 지금 `SoundSettingsPanel`은 이 창 안의 "출력 장치" 탭으로 옮긴다(코드는 재사용, 닫기 버튼은 창 하나).
- 설치·갱신은 에디터 도구(`Tools/TagOfChaos/UI/Install Settings Menu`)로 프리팹을 만들고 세 씬에 넣는다(씬을 손으로 고치지 않게). 한글 문구는 도구가 `\u` 로 넣는다.

### ESC 메뉴 — `EscMenu` 개편
- 버튼: **계속하기 · 방 설정(대기실 방장만) · 설정 · 나가기**.
  - "설정"(지금, 방 설정) → 이름만 **"방 설정"** 으로.
  - "소리" → **"설정"** 으로 바꾸고 `SettingsMenu`를 연다.
- 게임 씬(`GameSceneCore`)·대기실(`GameLobbyScene`)은 지금 ESC 메뉴를 그대로 쓴다.
- **LobbyScene**: 같은 `EscMenu` 프리팹을 넣는다 — 버튼 = 계속하기 · 설정 · 게임 종료(방이 없으니 "나가기" 대신 프로그램 종료 확인). 오른쪽 위 "소리" 버튼은 "설정"으로 바꿔 같은 창을 연다.
- 키 바꾸기를 기다리는 동안 Esc는 "취소"로만 쓰이고 메뉴를 닫지 않는다.
- 설정 창이 열린 동안 게임 조작은 지금처럼 멈춘다(`IsMenuOpen`).

### 회피 쿨타임·말하기 키 연결
- 회피 쿨타임 3초(§26 Q12)는 `HideOrSeekPlayer`에 넣고 스킬 UI가 읽는다.
- 말하기 키는 `GameAction.PushToTalk`, 말하기 방식은 PlayerPrefs `TOC_VoiceMode`(누르면서/항상). 대기실 음성 채팅(§26 H11)이 읽는다.

## 27.5 영향·위험
- 이동을 축 → 키로 바꾸면 게임패드 축 입력은 없어진다(지금도 게임패드는 쓰지 않음).
- 키를 지워 버리면(예: 상호작용을 쓰지 않는 키로) 게임이 막힐 수 있다 → 키는 "없음"으로 비울 수 없고, "기본값으로"가 늘 있다.
- 세 씬에 같은 프리팹을 넣으므로, 씬마다 따로 있던 `SoundSettingsPanel` 사본 3개는 지운다(설정값 저장 키는 그대로라 사용자 설정은 유지).

## 27.6 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| K0 | §27.3 질문 답 반영 | ✅ 2026-10-16 |
| K1 | `KeyBindings`(저장·읽기·중복 검사) + `PlayerInput` 연결 + 이동을 키 4개로 + 시험 | ✅ 2026-10-16 — KeyBindings(PlayerPrefs TOC_Key_*, 기본값=InputBindings, 겹침은 같은 묶음 안에서만)·PlayerInput 전부 연결·이동 4키+방향키 보조·괴물 시점 전환(V) 삭제·시험(Request1016Tests) |
| K2 | 조작키 탭 UI(칸 클릭·누른 채 바꾸기·빨간 중복 경고·기본값) | ✅ 2026-10-16 — 조작키 탭: 칸 클릭→키/마우스 입력, Esc 취소, 겹치면 빨간 글씨, 기본값으로. Play Mode: 점프=E → 점프·상호작용 빨강, 저장값 101, 기본값으로 → Space |
| K3 | 입력 장치 탭(`InputDevices` — §26 H10) + 말하기 방식·키 | ✅ 2026-10-16 — 입력 장치 탭: 마이크 드롭다운(InputDevices, TOC_MicDevice)·새로고침·입력 크기 막대·말하기 방식(누르면서/항상)·말하기 키 안내. Play Mode: 마이크 5개 표시 |
| K4 | 출력 장치 탭(지금 소리 창을 옮김, 이름 변경) | ✅ 2026-10-16 — 출력 장치 탭: 예전 소리 창(막대 4 + 출력 장치)을 옮김. Play Mode: 막대·장치 드롭다운 표시 |
| K5 | `SettingsMenu` 프리팹·설치 도구, ESC 메뉴 버튼 정리(방 설정·설정) | ✅ 2026-10-16 — SettingsMenu 프리팹 + SettingsMenuInstaller, ESC 메뉴 계속하기·방 설정·설정·나가기, 따로 있던 소리 창 3개 삭제. Play Mode(맵·대기실): 버튼 순서·설정 닫으면 메뉴로 |
| K6 | LobbyScene에 ESC 메뉴(계속하기·설정·게임 종료), 소리 버튼 → 설정 | ✅ 2026-10-16 — LobbyScene ESC 메뉴(계속하기·설정·게임 종료+확인), 위쪽 소리 → 설정. Play Mode 확인 |
| K7 | 세 씬 Play Mode 확인(ESC·탭·키 바꾸기·중복·저장·적용) | ✅ 2026-10-16 — LobbyScene·GameLobbyScene(온라인 방)·맵에서 ESC·탭·키 바꾸기·겹침·저장·적용 확인 |
| K8 | 전체 시험·빌드·문서 | ✅ 2026-10-16 — 시험(Request1016Tests·AudioTests 설정 창 연결) 포함 전체 시험·빌드 성공, 결과 §26.10 |

# 28. 2026-10-19 캔디숲(CandyForest) 실제 모델 맵 — 받은 FBX 11개 · 배치 그림 기준 다시 계획(v2) (단계 C0~C13)

> 상태: **✅ C0~C12 완료(결과 §28.13, 2026-10-19) · 10-20 후속 4건 완료(§28.14), C13 멀티 확인 대기**. v1(받은 소품 8개만 보고 쓴 계획)을 사용자 배치 그림(`CandyForestMap.png`)과 재료 건물·내부 모델을 받아 다시 썼다.

## 28.1 요청

- `E:\3DTagOfChaos\CandyForest`의 모델로 캔디숲 맵을 만든다. 폴더 이름이 각 모델의 역할이다.
- **재료 건물**(`캔디숲재료건물`)과 그 **안쪽 공간**(`캔디숲재료공간내부`)이 새로 왔다 — 건물 안을 내부 모델처럼 꾸민다.
- 전체 배치 방향은 `CandyForestMap.png`를 따른다.
- 바닥 모델로 바닥을 깐다. 괴물·플레이어 모두 지나다닐 수 있어야 하고, 앞으로 만들 캐릭터 4종(마카롱 할아버지·쿠키신사·에이드공주·마들렌잉어)이 **괴물이 잡을 수 없는 자리**에 있게 되면 안 된다.

## 28.2 배치 그림에서 읽은 것

![캔디숲 배치 그림(사용자)](images/r28_candyforest_mapguide.jpg)

| 항목 | 그림 | 지금 테스트 맵 | 계획 |
|---|---|---|---|
| 맵 모양 | **둥근** 맵, 가장자리는 줄무늬 사탕 울타리, 바깥은 빽빽한 숲 | 141 m 정사각, 벽 | 둥근 울타리로 바꾼다(§28.6) |
| 가운데 | 술래방(술래만 출입), 네 모서리에 뾰족한 빨간 탑 | 24 m 방, 대각선 문 4개, 괴물만 통과(이미 구현) | 그대로 + 겉모습 교체 |
| 탈출구 | 동·서·남·북 4개(초록 문), 판마다 2개 열림 | 같음 | 위치 그대로, 모양 교체 |
| 큰길 | 술래방에서 탈출구까지 십자 큰길(분홍 돌 길) | 십자 축에 칸막이 28개 | 분홍 돌 길 + 길가 장식 |
| 사분면 이동 | 큰길 위 초록 화살표 = "지나갈 수 있는 통로" (1↔2 북쪽, 1↔3 서쪽, 2↔4 동쪽, 3↔4 남쪽 길 위에 하나씩) | 칸막이 틈으로 어디서나 | **Q7에서 확인** |
| 재료 건물 | 사분면마다 하나 — 1 빨강 · 2 파랑 · 3 초록 · 4 노랑 캔디 | 사분면 가운데(±41, ±41), 재료는 판마다 섞음 | 위치 그대로, 모양 교체 |
| 재료 | "캔디 꽃" 4색(빨강·파랑·초록·노랑) | 빨강·주황·노랑·초록 | 받은 막대사탕 4색과 같다 → 주황 → 파랑 |
| 사분면 장식 | 1: 체리 케이크 집·막대사탕 나무 / 2: 파랑 컵케이크 집·서커스 천막·지팡이 사탕 / 3: 연못·나무·버섯 / 4: 줄무늬 가게 천막·나무 | 장식 16개 | 받은 소품으로 같은 느낌 |
| 가장자리 괴물 입 건물 | 다섯 곳(분홍 돼지·보라 입·광대·주황 입·쿠키 괴물) | 없음 | **받은 모델에 없음 — Q9** |

## 28.3 받은 모델(11개)

v1에서 확인한 소품 8개(사진 `images/r28_candyforest_models.jpg`) + 새로 받은 3개:

![재료 건물·내부(앞 · 위)](images/r28_candyforest_buildings.jpg)

| 폴더 | 들어 있는 것 | 삼각형 | 메모 |
|---|---|---|---|
| 캔디숲재료건물 | 건물 4채: **과자 성**(분홍 깃발) · **유리 사탕병 집**(파랑) · **보라 나무 집** · **체리 컵케이크 집**(빨강) | 17.2만(4조각) | 겉 껍데기만 있음 — 문이 그려져 있지만 실제 구멍은 없다 |
| 캔디숲재료공간내부1 | 내부 1개: 하트 모양 분홍 방, 가운데 받침대, 선로 2줄, 아래쪽 입구 1개 | **41.4만**(한 덩어리) | 빨강 건물(1) 안 |
| 캔디숲재료공간내부234 | 내부 3개: 방패 모양 방 — 갈색·금색 / 보라·알록달록 / 보라·분홍 | 21.5만(3조각) | 2·3·4 건물 안, 각 입구 1개(아래쪽) |
| 사탕 나무 · 솜사탕 나무 | 나무 각 1 | 13~14만 | |
| 술래방출구탈출재료 | 막대사탕 재료 4색 · 작은 판 2 · 빨간 큰 문(닫힘) · 빨간 문틀(열림) | 5.2만(8조각) | |
| 캔디 하우스 | 체리 케이크 집 | 20만 | 그림 1사분면 집 |
| 캔디더미터널바닥 | 바닥 3종(용암·포장·풀밭) · 체크 터널 · 캔디 더미 | 4.8만(5조각) | |
| 캔디상점버섯식물울타리 | 보라 나무 덤불 · 사탕 가게 · 둥근 울타리 · 버섯 무리 | 33만(4조각) | |
| 캔디울타리가로등연못이정표벤치 | 벤치 · 이정표 · 연못 · 가로등 · 울타리 문 | 4.5만(5조각) | 그림 3사분면 연못 |
| 캔디텐트기둥괴물집 | 컵케이크 집 · 지팡이 사탕 기둥 · 서커스 천막 | 15만(3조각) | 그림 2사분면 |

공통: 파일마다 메시 하나(조각으로 나눠야 함), 긴 변 1.9 m로 맞춰짐(실제 크기 정해야 함), 삼각형이 많음(줄여야 함), 텍스처는 따로 연결해야 함.

## 28.4 재료 건물 + 내부(핵심)

**한 덩어리로 만든다(권장, Q4)**: 겉 건물 안에 내부 모델을 그 자리에 넣고, 겉 건물 벽의 입구 자리에 **실제 구멍**을 낸다(Blender에서 잘라 냄). 걸어서 들어가고, 괴물도 그대로 따라 들어온다. 순간이동 문 방식은 쫓기는 흐름이 끊기고 통행 검사도 어려워 쓰지 않는다.

| 항목 | 값(초안) | 이유 |
|---|---|---|
| 건물 바닥 넓이 | 지름 약 18 m | 지금 건물(15 m)보다 조금 큼 — 내부 길·받침대가 들어갈 자리 |
| 내부 벽 높이 | 8 m 이상 | 괴물 겉모습 높이 6.5 m |
| 입구 | **폭 6.5 m · 높이 7.4 m 이상**(지금 맵 문 기준), 내부 모델 입구 자리와 맞춤 | 괴물이 걸리지 않음 |
| 입구 수 | 내부 모델대로 1개(막다른 방) — **Q5** | 쿠키가 갇힐 위험이 있는 곳 = 긴장감. 괴물이 들어갈 수 있으니 "못 잡는 곳"은 아니다 |
| 입구 방향 | 맵 가운데(술래방) 쪽 | 그림의 건물 앞면 방향 |
| 수리 자리 | 내부 가운데 받침대 위(`Repair_Point`·`Socket_`·`ESC_Glow`) | 지금 게임 규칙 이름 그대로 |
| 지붕 | 겉 건물 지붕은 남긴다. 카메라가 지붕에 걸리면 안쪽에서는 겉 건물 지붕이 보이지 않게 한 면 그리기·카메라 충돌 레이어에서 뺀다 | 3인칭 카메라가 안에서 막히지 않게 |
| 바닥 충돌 | 내부 바닥은 **평평한 판 하나**(선로·장식 턱은 겉모습만) | 괴물 0.15 m 턱 문제 없앰 |
| 내부 벽 충돌 | 내부 모양을 따라 상자 여러 개로 둘러침 — 벽과 장식 사이 틈 0.5 m 미만 | 쿠키만 끼는 틈 없음 |
| 겉 건물 충돌 | 바깥 둘레만(입구 빼고), 지붕 위에 올라설 수 없게 둥글게/높게 | 지붕 위 피신 없음 |

건물·내부 짝(사분면 색): **Q2·Q3**에서 확정. 권장: 1 빨강 = 체리 컵케이크 집 + 내부1(분홍 하트) · 2 파랑 = 유리 사탕병 집 · 3 초록 = 보라 나무 집 · 4 노랑 = 과자 성, 내부234는 2·3·4에 하나씩.

## 28.5 재료(캔디 꽃)

- 받은 막대사탕 4색을 재료 아이템 모양으로 쓴다(지금 색 도형 대신). 아이콘도 다시 굽는다.
- 캔디숲 재료를 **빨강·파랑·초록·노랑**으로 바꾼다(주황 → 파랑, `EscapeAssetsBuilder`·레시피·로켓 칸).
- 지금은 판마다 재료와 건물 짝을 섞는다. 그림은 사분면마다 색이 정해져 있다 — **Q1**.

## 28.6 맵 모양 · 크기

| 항목 | 값(초안) |
|---|---|
| 모양 | 둥근 울타리(반지름 80 m, 지름 160 m). 지금 정사각(±70)보다 조금 넓다 — 건물이 18 m로 커지고 가장자리 둘레 길이 필요 |
| 울타리 | 줄무늬 지팡이 사탕 울타리(받은 울타리 문·지팡이 기둥을 이어 붙임), 충돌은 원을 따라 상자 48개(높이 7 m) |
| 탈출구 | 울타리 위 동·서·남·북 4곳(반지름 80 m) |
| 바깥 | 울타리 밖은 나무·솜사탕 나무 숲(겉모습만, 충돌 없음, 못 감) |
| 코드 | 맵 사각형(`MapRect`)을 쓰는 곳 — 헬리콥터 모자 탈출 방향(가장 가까운 가장자리 → **원 바깥 방향**), 맵 밖 판정, 순간이동·대체 위치 — 을 원으로도 계산하게 바꾼다 |
| 다시 놓을 자리 | 상자 40개 · 로켓 6 · 무지개 상자 8 · 쿠키 스폰 4가 지금 모서리(±62)에 있어 원 밖으로 나간다 → 원 안(반지름 70 m 이내)으로 다시 놓는다. 각 자리 둘레 3 m 비움 |

## 28.7 사분면 배치(그림 따라)

| 사분면 | 재료 건물 | 랜드마크 | 소품 |
|---|---|---|---|
| 1 (북서) 빨강 | 체리 컵케이크 집(권장) | 체리 케이크 집(캔디 하우스) | 막대사탕 나무 · 솜사탕 나무 · 가로등 · 벤치 |
| 2 (북동) 파랑 | 유리 사탕병 집 | 컵케이크 집(괴물집) · 서커스 천막 · 지팡이 사탕 | 파랑 계열 나무 · 버섯 |
| 3 (남서) 초록 | 보라 나무 집 | 연못 | 나무 · 버섯 · 막대사탕 · 이정표 |
| 4 (남동) 노랑 | 과자 성 | 사탕 가게 · 캔디 더미 | 나무 · 울타리 · 가로등 |

- 큰길(폭 10 m)은 분홍 돌 길(포장길 타일), 길가에 가로등·지팡이 사탕을 둔다(길 위에는 두지 않음).
- 사분면 사이 경계: Q7 답에 따라 "큰길 따라 낮은 울타리 + 지나가는 곳(폭 6 m 이상)만 열기" 또는 "어디서나 건너기".
- 술래방: 용암 바닥 + 네 모서리 빨간 탑(받은 빨간 큰 문을 탑처럼) + 문 4개(지금 문 동작 그대로).

## 28.8 바닥

- 걷는 면은 평평한 판 하나(원 모양). 바닥 타일은 **겉모습만**(충돌 없음).
- 풀밭 타일 = 사분면, 포장길 타일 = 큰길, 용암 타일 = 술래방, 건물 안은 내부 모델 바닥.
- 타일 약 6 × 10 m, 원 안 약 400장 → 장당 1.5천 삼각형으로 줄이고 같은 재질로 묶어 한 번에 그림. 5% 겹치고 180° 돌린 것을 섞어 이음매를 숨김.

## 28.9 모델 정리(공통)

1. 조각 나누기(떨어진 덩어리 + 3차원 겹침으로 묶기), 바닥 가운데로 기준점.
2. 삼각형 줄이기(Blender): 재료 건물 2.5만 · 내부 4만 · 랜드마크 2만 · 나무 1만 · 소품 3천 · 타일 1.5천 · 재료 1천. 화면 전체 150만 이하.
3. 겉 건물에 입구 구멍 내기, 내부와 맞추기(Blender).
4. 재질: Standard(색·노멀·금속+매끄러움 합침).
5. 위치: 원본 `Assets/09. Environment/CandyForest/Source~/`, 정리본 `.../CandyForest/Models/`, 프리팹 `Assets/04. Prefabs/Maps/CandyForest/`.

## 28.10 통행 안전 규칙(그대로 + 건물 내부 추가)

v1 §S1~S8 그대로:
- S1: 틈은 4 m 이상 또는 0.5 m 미만
- S2: 충돌체는 0.15 m 이하 또는 2.2 m 이상
- S3: 올라설 수 있는 윗면은 괴물 손 2.5 m 안
- S4: 닫힌 집·천막은 속이 찬 충돌체
- S5: 들어가는 곳은 폭 4 m·높이 7.4 m 이상
- S6: 6 m 위에 못 감
- S7: 나무 머리는 충돌 없음
- S8: 울타리와의 틈도 S1

추가:
- **S9 건물 안**: 내부 바닥은 평평한 판. 받침대(수리 자리)는 괴물이 손 닿는 높이·폭. 내부 벽 장식과 벽 사이 틈 0.5 m 미만. 입구 폭·높이 §28.4.
- **S10 둥근 울타리**: 원을 따르는 상자 사이 틈 없음(겹치게), 울타리와 건물·소품 사이 4 m 이상.
- **S11 술래방**: 쿠키는 못 들어감(지금 문 그대로) — 통행 검사에서 술래방은 "괴물 전용"으로 빼고 본다.

**앞으로 만들 캐릭터 4종**: 통행 검사(`MapPassabilityCheck`)를 캐릭터 몸 크기마다 돌리게 넓힌다.
- 설계 범위: 반경 0.35~0.6 m, 키 2.4 m 이하, 점프 1.8 m 이하
- 범위를 벗어난 캐릭터가 들어오면 시험이 실패해 알린다

**완료 기준**:
1. 몸 크기 5가지 모두 "갇힌 바닥 0 · 쿠키만 있는 자리 0 · 스폰 연결"
2. 모든 상자·수리 자리(건물 안)·탈출구·로켓·무지개 자리에 괴물·쿠키 모두 닿음
3. Play Mode에서 괴물·쿠키로 큰길·각 건물 안을 한 바퀴씩 자동 이동해 끼임 없음
4. 위에서 본 통행 지도를 그림으로 뽑아 확인

## 28.11 질문(답을 적어 주세요)

| 번호 | 질문 | 권장안 | 답 |
|---|---|---|---|
| Q1 | 재료 색을 그림처럼 **사분면마다 고정**(1 빨강·2 파랑·3 초록·4 노랑)할까, 지금처럼 **판마다 섞을까**? (건물은 판마다 일부만 켜지는 규칙 그대로) | 고정 — 그림과 같게, 외우기 쉬움 | | - 판마다 섞음
| Q2 | 재료 건물 4채 ↔ 사분면: 체리 컵케이크=1 빨강, 유리 사탕병=2 파랑, 보라 나무 집=3 초록, 과자 성=4 노랑 맞나? | 이대로 | | - 맞다.
| Q3 | 내부234의 세 가지(갈색·금색 / 보라·알록달록 / 보라·분홍)를 2·3·4 어디에? | 2 = 보라·알록달록, 3 = 보라·분홍, 4 = 갈색·금색 | | - 캔디숲재료공간내부1에 fbx 한개에 하나가 들어있고, 캔디숲재료공간내부234에 fbx에 내부의 모습 세가지가 들어있음. 확인 부탁함.
| Q4 | 건물 안: 겉 건물에 구멍을 내고 내부를 그 안에 넣기(걸어서 들어감) vs 문을 누르면 다른 곳의 내부로 순간이동 | 걸어서 들어감 | | - 걸어서 들어감
| Q5 | 입구 수: 내부 모델대로 **1개**(막다른 방) vs 2개(뒤쪽에 구멍 하나 더) | 1개 | | - 건물 안의 내부에 있는 입구 수를 말을 하는거면 두개로 한다. 뒤쪽에 구멍 하나 더
| Q6 | 맵을 **둥글게**(반지름 80 m) 바꿀까? 상자·로켓 자리를 원 안으로 다시 놓아야 한다 | 둥글게 | | - 맵을 둥글게
| Q7 | 사분면 사이 이동: 그림 화살표는 1↔2(북)·1↔3(서)·2↔4(동)·3↔4(남)인데 오른쪽 아래 설명은 "1→2,4 / 2→1,3 / 3→2,4 / 4→1,2"로 다르다. 어느 쪽인가? 그리고 큰길이 **경계**(통로로만 건넘)인가, **어디서나 건널 수 있는** 길인가? | 그림 화살표대로, 큰길은 낮은 울타리 경계 + 통로(폭 6 m) 하나씩 | | - 그림의 화살표를 토대로 따라가지 않는다. 원래 내가 말했던 설계 방향대로 간다.
| Q8 | 탈출구 모양: 받은 빨간 문틀을 **초록으로 다시 칠해** 쓸까(그림은 초록 문)? | 초록으로 | | - 3DTagOfChaos\TagOfChaos\Plan.md\images\탈출구.png 에 탈출구에 대한 이미지를 확인해주면 된다.
| Q9 | 그림 가장자리의 **괴물 입 모양 건물**(5곳)은 받은 모델에 없다 — 빼고 다른 소품으로 채울까, 모델이 올 때까지 자리만 둘까? | 자리만 비워 두고 소품으로 임시 채움 | | - 괴물입모양건물.png 를 참고해주면 된다. 이거로 대체를한다.
| Q10 | 회색·초록 **작은 판 2개** 쓰임은? | 술래방 문 앞 표지판 | | - 쓰임은 없다. 그냥 배치용품일 뿐
| Q11 | 어느 씬에? | `Test_CandyForest`를 복사한 새 씬 `CandyForest`, 확인 뒤 게임 맵 목록 교체 | | - 이대로 간다.
| Q12 | 예전 배경 나무·점광원 393개 | 새 배치에 맞춰 다시 둠(어두운 곳 검사 통과) | | - Q11에 답변 했던거처럼 새 배치에 맞춰 다시 둔다.
| Q13 | 새 캐릭터 4종의 대략 크기(키·몸 폭) | 모르면 §28.10 범위 | | - 일단 28.10 대로간다.

### 28.11.1 답 정리(2026-10-19)와 바뀐 설계

| 번호 | 답 | 계획에 반영 |
|---|---|---|
| Q1 | 판마다 섞음 | 재료 색은 사분면에 고정하지 않는다 — 지금 규칙 그대로(판마다 건물·재료 짝을 섞고 일부만 켬). 건물 겉모양 색과 필요한 재료 색이 다를 수 있으니, 필요한 재료는 지금처럼 쿠키에게만 보이는 받침 색·떠 있는 재료 모양으로 알린다. §28.5의 "고정"은 취소 |
| Q2 | 맞다 | 1 체리 컵케이크 · 2 유리 사탕병 · 3 보라 나무 집 · 4 과자 성 |
| Q3 | 내부234 파일 확인 요청 | 확인함: 파일 하나에 방 3개(갈색·금색 / 보라·알록달록 / 보라·분홍)가 나란히 들어 있다 → 조각으로 나눠 2·3·4에 하나씩. 짝은 추가 질문 F3 |
| Q4 | 걸어서 들어감 | §28.4 그대로 |
| Q5 | **입구 2개**(뒤쪽에 하나 더) | 겉 건물과 내부 모두 앞(맵 가운데 쪽)·뒤(가장자리 쪽)에 입구를 낸다 — 막다른 방이 아니게. 두 입구 모두 폭 6.5 m · 높이 7.4 m 이상 |
| Q6 | 둥글게 | 반지름 80 m 둥근 맵, 상자·로켓·무지개·스폰 자리 다시 놓기 |
| Q7 | 그림 화살표를 따르지 않음, **원래 설계대로** | §25 설계: 십자 경계 = 테마 소품 줄 + 지나갈 틈(이웃 사분면 1↔2·1↔3·2↔4·3↔4). 해석은 추가 질문 F1 |
| Q8 | `Plan.md/images/탈출구.png` 참고 | 열림 = 초록 문틀 + 아래 화살표, 닫힘 = 회색 돌 문 + 자물쇠 + 빨간 X(아래 그림). 받은 모델과 다름 → 추가 질문 F2 |
| Q9 | `괴물입모양 건물.png`로 대체 | 그림 = 받은 `캔디텐트기둥괴물집` 세 개(천막 · 지팡이 사탕 · **입 벌린 괴물집**). 가장자리 다섯 곳을 이것으로 채운다 → 추가 질문 F4 |
| Q10 | 쓰임 없음, 배치용 | 작은 판 2개는 장식 소품 |
| Q11 | 이대로 | 새 씬 `CandyForest` |
| Q12 | 새 배치에 맞춰 다시 둠 | 점광원·배경 다시 둠 |
| Q13 | §28.10대로 | 반경 0.35~0.6 m · 키 2.4 m 이하 범위로 설계·시험 |

![탈출구 열림/닫힘(사용자 그림)](images/탈출구.png)

### 28.11.2 추가 질문(답을 적어 주세요)

| 번호 | 질문 | 권장안 | 답 |
|---|---|---|---|
| F1 | Q7 "원래 설계" 확인: 십자 큰길(술래방 → 탈출구)을 따라 **소품 줄을 두고 그 사이에 지나갈 틈 여러 개(폭 4 m 이상)** — 이웃 사분면끼리는 틈으로 오가고, 대각선 사분면은 술래방 둘레를 돌아서 간다. 이렇게 이해하면 되나? 아니면 큰길에 아무것도 두지 않아 **어디서나 건널 수 있게** 할까? | 소품 줄 + 틈 여러 개(지금 테스트 맵 칸막이와 같은 방식, 틈 간격 약 6 m) | | - 이웃 사분면끼리는 틈으로 오가고, 대각선 사분면은 술래방 둘레를 돌아서 간다. 이렇게 이해하면 된다.
| F2 | 탈출구 모양: 그림(초록 열림 / 회색 자물쇠 닫힘)과 받은 모델(빨간 문틀 / 빨간 큰 문)이 다르다. ① 받은 빨간 모델을 그림 색으로 다시 칠하고 화살표·자물쇠 표시를 붙여 쓸까, ② 그림과 같은 탈출구 모델을 따로 만들어 줄 때까지 기다릴까? | ① 다시 칠해 먼저 쓰고, 모델이 오면 바꿈 | | - 받은 빨간 모델을 그림 색으로 다시 칠하고 화살표·자물쇠 표시를 붙여 쓰면 될거같다.
| F3 | 내부 짝: 2 파랑(유리 사탕병) = 보라·알록달록, 3 초록(보라 나무 집) = 보라·분홍, 4 노랑(과자 성) = 갈색·금색 — 이대로 할까? | 이대로 | | - 이대로
| F4 | 가장자리 다섯 곳: 모두 **입 벌린 괴물집**으로 둘까, 괴물집·천막·지팡이 사탕을 섞을까? 그리고 괴물 입은 **막힌 장식**(못 들어감)으로 할까? | 다섯 곳 모두 괴물집(돌려 놓기) + 사이사이 지팡이 사탕, 입은 막힌 장식 | | - 다섯 곳 모두 입 벌린 괴물집이고, 괴물집과 천막 지팡이 사탕을 섞으면 좋을거같다. 그리고 괴물 입은 열린 장식으로 들어갈 수 있다. (재료 넣는공간은 아님.)

### 28.11.3 추가 답 정리(2026-10-19)

| 번호 | 답 | 계획에 반영 |
|---|---|---|
| F1 | 그렇게 이해하면 됨 | 십자 큰길을 따라 소품 줄 + 지나갈 틈 여러 개(폭 4 m 이상, 간격 약 6 m). 이웃 사분면은 틈으로, 대각선 사분면은 술래방 둘레로 |
| F2 | 받은 빨간 모델을 다시 칠해 표시를 붙여 씀 | 열림 = 빨간 문틀 → 초록 + 아래 화살표 표시, 닫힘 = 빨간 큰 문 → 회색 돌 + 자물쇠·빨간 X 표시. 탈출구가 열리면 닫힌 문 → 열린 문틀로 바뀐다 |
| F3 | 이대로 | 2 유리 사탕병 = 보라·알록달록 · 3 보라 나무 집 = 보라·분홍 · 4 과자 성 = 갈색·금색 |
| F4 | 다섯 곳 모두 입 벌린 괴물집 + 천막·지팡이 사탕 섞기, **괴물 입으로 들어갈 수 있음**(재료 넣는 곳은 아님) | 가장자리 다섯 곳 = 괴물집 중심 + 주변에 천막·지팡이 사탕. 괴물집은 입이 실제 입구인 빈 방(아래 G1·G2) |

### 28.11.4 추가 질문 2(답을 적어 주세요)

괴물집 안으로 들어갈 수 있게 되면서 "괴물이 못 잡는 곳이 없게" 규칙을 지키려면 크기·모양을 정해야 한다.
- 받은 괴물집은 겉 껍데기만 있고 입도 막힌 표면이다. 그래서 Blender에서 입 자리를 뚫고, 안에 단순한 방(둥근 벽·평평한 바닥·어두운 목구멍 색)을 만들어 넣어야 한다.
- 괴물 겉모습은 높이 6.5 m이고, 지금 맵의 문 기준은 폭 6.5 m·높이 7.4 m 이상이다.

| 번호 | 질문 | 권장안 | 답 |
|---|---|---|---|
| G1 | 괴물집 크기·안쪽: ① **크게**(지름 약 16 m, 입 폭 6.5 m·높이 7.4 m 이상) — 괴물도 걸어 들어온다, ② **작게**(지름 약 9 m, 입 높이 3 m) — 괴물은 못 들어가지만 안쪽 깊이를 2 m 이하로 얕게 해서 입 밖에서 손이 닿게 한다(잠깐 숨는 곳) | ② 작게·얕게 — 다섯 곳이 가장자리 둘레 길을 막지 않고, 숨어도 잡힐 수 있다 | | - 크게한다.
| G2 | 괴물집 입구 수: 입 하나(막다른 곳)로 괜찮은가? | ①이면 하나도 괜찮음(괴물이 들어옴), ②이면 얕아서 하나로 충분 | | - 입 하나에 뒤에는 그냥 일반적인 쿠키 문으로 해주면 좋을거같다.
| G3 | 천막(서커스 천막)에도 문 모양이 있다. 천막도 들어갈 수 있게 할까? | 막힌 장식(못 들어감) — 들어가는 곳을 늘리지 않음 | | - 들어갈 수 있게 해야된다.
| G4 | 각 가장자리 자리 구성: 괴물집 1 + 천막 1 + 지팡이 사탕 2 정도를 한 무리로, 다섯 무리를 울타리 안쪽 둘레에 고르게(탈출구 4곳은 피해서) 둘까? | 이대로 | | - 이대로

### 28.11.5 추가 답 정리 2(2026-10-19)

| 번호 | 답 | 계획에 반영 |
|---|---|---|
| G1 | 크게 | 괴물집 지름 약 16 m, 입 = 입구(폭 6.5 m · 높이 7.4 m 이상) — 괴물도 걸어 들어온다. 안은 Blender로 만든 단순한 방(둥근 벽 · 평평한 바닥 · 어두운 목구멍 색) | - 이대로 간다.
| G2 | 앞은 입 하나, 뒤에는 일반 쿠키 문 | 뒤쪽 벽에 쿠키 크기 문을 하나 더 낸다 → 막다른 방이 아니다(H2에서 문 방식 확인) | - 이대로 간다.
| G3 | 천막도 들어갈 수 있게 | 천막도 문 자리를 뚫고 안에 단순한 방(H1에서 크기 확인) | - 천막도 뚫는데, 천막도 문자리를뚫고 안에는 단순한 방으로 한다.
| G4 | 이대로 | 괴물집 1 + 천막 1 + 지팡이 사탕 2 = 한 무리, 다섯 무리를 울타리 안쪽 둘레에(탈출구·큰길·재료 건물 대각선은 피해서) | - 이대로간다.

배치 확인(계산): 재료 건물은 대각선 방향 반지름 58 m(건물 반지름 9 m → 67 m까지), 가장자리 무리는 큰길(0°·90°·180°·270°)과 대각선(45°…) 사이 각도(22.5° 간격 자리 중 다섯 곳)에 괴물집 중심 반지름 약 68 m로 두면 울타리(80 m)와 4 m 이상, 재료 건물과 약 35 m, 큰길과 약 26 m 떨어진다 — 반지름 80 m 그대로 들어간다.

### 28.11.6 추가 질문 3(답을 적어 주세요)

| 번호 | 질문 | 권장안 | 답 |
|---|---|---|---|
| H1 | 천막 크기: ① 괴물집처럼 **크게**(지름 약 14 m, 문 폭 6.5 m · 높이 7.4 m 이상 — 괴물도 들어감), ② **작게 얕게**(괴물은 못 들어가지만 안쪽 깊이 2 m 이하라 문 밖에서 손이 닿음) | ① 크게 — 괴물집과 같은 규칙이라 헷갈리지 않고 "괴물이 못 잡는 곳" 걱정이 없다. 천막도 뒤에 쿠키 문 하나(괴물집과 같게) | | - 크게한다.
| H2 | 뒤쪽 "일반 쿠키 문"은 ① **쿠키만 지나가는 좁은 열린 구멍**(폭 1.4 m · 높이 2.6 m — 괴물은 몸이 커서 못 지나감, 쿠키의 빠져나갈 길), ② **E로 여닫는 문짝**(지금 다른 맵의 `InteractableDoor`처럼 — 괴물도 열 수 있음) 중 어느 쪽? | ① 좁은 열린 구멍 — 쿠키는 뒤로 빠져나가고, 괴물은 돌아서 쫓는다. 구멍 안쪽 깊이가 얕아(벽 두께 1 m) 괴물 손이 닿으니 "못 잡는 곳"이 아니다 | | - 쿠키만 지나가는 좁은 열린 구멍으로 한다.

### 28.11.7 추가 답 정리 3 — 계획 확정

| 번호 | 답 | 계획에 반영 |
|---|---|---|
| G1~G4 | 이대로 | §28.11.5 그대로 |
| H1 | 크게 | 천막 지름 약 14 m, 앞 문 폭 6.5 m · 높이 7.4 m 이상(괴물도 들어감), 안은 단순한 방(평평한 바닥·둥근 벽). 뒤에 쿠키 구멍 하나 — 괴물집과 같은 규칙 |
| H2 | 좁은 열린 구멍 | 괴물집·천막 뒤쪽 벽에 폭 1.4 m · 높이 2.6 m 열린 구멍(문짝 없음). 벽 두께 1 m 이하로 만들어 구멍 안·바로 바깥 모두 괴물 손(2.5 m)이 닿게 한다. 통행 검사(C9)에서 "쿠키만 지나가는 칸"으로 나오되 주머니(괴물이 못 잡는 곳)로는 나오면 안 된다 |

**안전 확인(S1~S11)**: 큰 천막·괴물집은 괴물이 안까지 들어가고, 뒤 구멍은 얕아서 괴물 손이 닿으므로 "괴물이 못 잡는 곳"이 생기지 않는다. 새 캐릭터 크기 범위(§28.10, 반경 0.35~0.6 m · 키 2.4 m 이하)로 구멍을 지나가는지도 C9에서 함께 확인한다(반경 0.6 m 캐릭터 → 폭 1.2 m 필요, 1.4 m 구멍 통과).

→ 질문 끝. 계획 확정, C1부터 진행 가능.

## 28.12 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| C0 | 질문 답 반영 | ✅ (§28.11.7) |
| C1 | 원본 11개 가져오기(`Source~`) · 조각 나누기 · 이름(폴더 기준) | ✅ 11개 → 32조각(§28.13) |
| C2 | 삼각형 줄이기 · 기준점 · 조각별 FBX(Blender) | ✅ `cf_build.py` 32개(§28.13) |
| C3 | 재료 건물: 겉 건물 입구 구멍 + 내부 맞추기 + 충돌체 + 수리 자리 이름 | ✅ 건물 4 · 괴물집 · 천막(§28.13) |
| C4 | 재질 · 크기 · 충돌체 · 소품 프리팹 | ✅ `CandyForestAssets` 프리팹 32개(§28.13) |
| C5 | 재료 4색(빨강·파랑·초록·노랑) 아이템 모양 · 아이콘 · 레시피 | ✅ 막대사탕 4색, 주황 → 파랑(§28.13) |
| C6 | 둥근 맵: 울타리 · 걷는 판 · 코드(맵 밖·모자 방향·대체 위치)를 원으로 | ✅ `MapArea`(§28.13) |
| C7 | 바닥 타일(겉모습만) | ✅ 415장(§28.13) |
| C8 | 배치(위치표 SO → 씬): 술래방 · 큰길 · 사분면 · 탈출구 · 상자/로켓/무지개/스폰 다시 놓기 | ✅ 위치표 165 · 표시 58(§28.13) |
| C9 | 통행 검사를 캐릭터 크기별로 확장 · 시험 · 깨끗할 때까지 고치기 | ✅ 몸 5가지 모두 깨끗(§28.13) |
| C10 | 조명(점광원 다시 두기) · 어두운 곳 검사 | ✅ 점광원 24 · 어두운 곳 0(§28.13) |
| C11 | Play Mode(쿠키·괴물 순회, 건물 안 수리, 모든 목표 지점) · 스크린샷 · 성능 | ✅ 쿠키 42/42 · 괴물 32/32 · 수리 OK(§28.13) |
| C12 | 전체 시험 · 빌드 · 문서 | ✅ 시험 309/310(남은 1개는 예전 놀이공원 맵 실패) · 빌드 성공(§28.13) |
| C13 | 멀티 확인(사용자) | ⬜ |

## 28.13 결과(2026-10-19)

### 만든 것

| 단계 | 내용 | 파일 |
|---|---|---|
| C1 | 원본 11개를 `Assets/09. Environment/CandyForest/Source~/<세트>/`로 복사(파일 이름은 세트 이름 — SwirlTree · BubblegumTree · GateItems · Cottage · Tiles · Trinkets · MatBuildings · Park · Whimsical · Interior1 · Interior234). 떨어진 덩어리를 3차원 겹침으로 묶어 **32조각**으로 나눔 | `Source~/Scripts/cf_split.py` |
| C2·C3 | 조각마다 실제 크기 · 기준점(바닥 가운데) · 삼각형 줄이기 · FBX(`Models/CF_*.fbx`) + 충돌용 정보(`CF_*.json`). 재료 건물 = 겉 건물(23 m) 안에 내부(17 m)를 넣고 앞·뒤 문(7.2 × 7.9 m)을 뚫음 + 안쪽 어두운 천장. 괴물집(16 m)·천막(14 m) = 앞 입구 + 뒤 쿠키 구멍 + 안쪽 천장 + 바닥 | `cf_build.py` |
| C4 | 텍스처(금속+매끄러움 합침) · 세트별 재질 · 충돌체 붙인 프리팹 32개(`Assets/04. Prefabs/Maps/CandyForest/`) | `Editor/Maps/CandyForestAssets.cs` |
| C5 | 재료 4색 = 받은 막대사탕(빨강·파랑·초록·노랑). 주황 → 파랑(같은 에셋을 옮겨 참조 유지), 이름 "OO 막대사탕", 아이템 모델 프리팹 `Assets/04. Prefabs/Items/ITEM_CandyCell_*`, 아이콘 다시 굽기 | `EscapeAssetsBuilder` · `EscapeModelBuilder`(프리팹 우선) |
| C6 | 둥근 맵 판정 `MapArea`(맵 밖 · 모자 비행 방향 = 바깥쪽 · 무작위 지점). `EscapeManager.mapRadius = 80` | `Escape/MapArea.cs` · `EscapeManager` · `HatFlight` |
| C7 | 바닥 타일 415장(풀밭 · 큰길 포장 · 술래방 용암, 겉모습만 — 걷는 면은 평평한 바닥 하나) | `CandyForestMapBuilder` |
| C8 | 위치표 SO(`Assets/03. SO/Maps/CandyForestLayout.asset`, 165개 — `locked`를 켜면 손으로 고친 위치를 지킴) → 씬 `Assets/Scenes/Maps/CandyForest.unity`. 상자 40 · 로켓 6 · 무지개 8 · 쿠키 스폰 4 다시 놓음. 판 맵 목록에서 `Test_CandyForest` → `CandyForest` | `CandyForestLayout.cs` · `CandyForestLayoutSO.cs` · `CandyForestMapBuilder.cs` |
| C9 | 통행 검사를 몸 크기 여러 개로(`MapPassabilityCheck.Options/Body`), 목표 지점 검사 · 통행 지도 그림 | `MapPassabilityCheck.cs` |
| C10 | 예전 점광원 393개 끔 → 가로등 10 · 괴물집·천막 10 · 재료 건물 안 4 = 점광원 24개. 지붕 아래 어두운 곳 검사 | `CandyForestMapBuilder.BuildLights` |
| C12 | 시험 `Request1019Tests` 6개 | `Editor/Tests/Request1019Tests.cs` |

에디터 메뉴: `Tools/TagOfChaos/CandyForest/1 Import Models` → `2 Build Map Scene` → `3 Check Passability (5 body sizes)`. Blender는 `cf_split.py` → `cf_build.py` 순서(다시 만들 때 같은 결과).

![받은 모델 32조각(정리 후)](images/r28_cf_models.jpg)

### 배치(위에서 본 모습)

![캔디숲 실제 맵 위에서](images/r28_cf_top.jpg)

- 재료 건물 4채: 사분면 대각선 반지름 45 m, 앞문이 술래방(가운데) 쪽. 1 체리 컵케이크 + 하트 방 · 2 유리 사탕병 + 보라·알록달록 · 3 보라 나무 집 + 보라·분홍 · 4 과자 성 + 갈색·금색.
- 가장자리 다섯 무리(괴물집 1 + 천막 1 + 지팡이 사탕 2): 반지름 66~68 m, 큰길과 재료 건물에서 4 m 넘게 — 2사분면 두 무리(1사분면은 케이크 집 자리), 1·3·4사분면 한 무리씩.
- 큰길 4개(폭 10 m): 양쪽 가장자리에 울타리 문 · 가로등 · 지팡이 사탕 줄, 틈 5 m(이웃 사분면은 틈으로, 대각선 사분면은 술래방 둘레로 — F1). 길마다 사탕 아치 하나(아래 높이 7.7 m — 괴물 지나감).
- 술래방: 벽·문 그대로(괴물만), 바닥 용암 타일, 벽 바깥 가운데에 빨간 상자 4, 안에 제단.
- 탈출구 4: 받은 모델에 이미 초록 열림(아래 화살표)·회색 닫힘 무늬가 있어 다시 칠하지 않고 그대로 씀(F2). 닫힌 돌 문이 땅으로 내려가면 열린 문틀이 켜짐(`EscapeGate`의 `ExitOpenLook_`). 문 밖 받침은 양옆·뒤를 막아 괴물이 맵 밖으로 못 나감.
- 둥근 울타리(반지름 80 m): 겉모습 = 울타리 문 모델 76개, 충돌 = 겹친 상자 고리(탈출구 자리만 기둥으로).
- 울타리 밖 숲: 나무 64그루(충돌 없음), 예전 배경은 반지름 95 m 안을 지움.

### 계획과 다른 점

| 항목 | 계획 | 실제 | 이유 |
|---|---|---|---|
| 탈출구 색 | 빨간 모델을 다시 칠함(F2) | 그대로 씀 | 텍스처를 붙여 보니 이미 초록 열림 문틀(화살표)·회색 닫힘 문(그림과 같음) |
| 빨간 큰 문 | 술래방 네 모서리 탑 | 술래방 벽 바깥 장식 상자(높이 4 m) | 텍스처를 붙여 보니 탑이 아니라 큰 빨간 상자. 빨간 탁자 모델은 술래방 안 제단 |
| 재료 이름 | 그대로 | "빨간/파란/초록/노란 막대사탕" | 모양이 알사탕 전지에서 막대사탕으로 바뀜. 텍스처의 노랑이 황토색이라 재질에 아이템 색을 살짝 곱함 |
| 뒤 쿠키 구멍 | 폭 1.4 m 열린 구멍 | 1.4 m 구멍 + **괴물만 막는 보이지 않는 벽**(`CookieHole`) | 실제 괴물 충돌체는 반경 0.31 m라 1.4 m 틈도 지나감 — H2 "괴물은 못 지나감"을 지키려고. 술래방 문(`MonsterRoomDoor`)과 반대 동작 |
| 재료 건물 수리 자리 | 받침대 위 | 받침대 앞, 높이 1.3 m | 받침대 꼭대기(3.9 m)는 상호작용 높이 차(2.5 m)를 넘음 |
| 가장자리 무리 | 다섯 곳 고르게 | 2사분면 둘 · 나머지 하나씩 | 재료 건물(23 m)·큰길과 4 m를 지키며 들어가는 자리 |

### 통행 검사(C9) — 몸 5가지 모두 깨끗

| 몸 | 갇힌 바닥 | 쿠키 전용(3 m² 이상 무리) | 스폰 연결 | 목표 66곳(상자·수리 자리·탈출구·로켓·무지개·스폰)에 쿠키·괴물 모두 3 m 안 |
|---|---|---|---|---|
| 쿠키(반경 0.46 · 키 2.0) | 0 | 0 | 예 | 66/66 |
| 가늘고 작음(0.35 · 1.6) | 0 | 0 | 예 | 66/66 |
| 가늘고 큼(0.35 · 2.4) | 0 | 0 | 예 | 66/66 |
| 넓고 작음(0.6 · 1.6) | 0 | 0 | 예 | 66/66 |
| 넓고 큼(0.6 · 2.4) | 0 | 0 | 예 | 66/66 |

- 점프는 모두 1.8 m. 술래방은 괴물 전용으로 빼고, 울타리 밖은 놀이 공간이 아니므로 뺌(S11). 탈출구는 열린 것으로, 쿠키 구멍은 쿠키에게 열린 것으로 봄.
- 술래방 문(폭 3 m)은 괴물 통로 기준(4 m) 격자로는 막혀 있어 문 바로 바깥을 괴물 출발점으로 더함(실제 괴물은 지나감 — 기존 테스트 맵과 같은 문).
- 고친 것: 둥근 울타리 충돌 고리가 0°/360° 넘김 계산으로 동쪽 탈출구 옆 2° 틈이 생겨 쿠키가 맵 밖으로 나갔다 → 고침.

![통행 지도(초록 = 쿠키·괴물 모두, 노랑 = 벽가라 괴물 손이 닿는 쿠키 자리, 빨강 = 쿠키 전용, 보라 = 갇힌 곳)](images/r28_cf_passmap.png)

### Play Mode(C11)

- 쿠키(실제 프리팹, 통행 격자 경로): 재료 건물 4곳 앞문 → 수리 자리 → 뒷문, 괴물집·천막 10곳 입구 → 안 → **뒤 쿠키 구멍으로 나감** — **42/42 도착**(쿠키 구멍 벽을 넣은 뒤 다시 돌려도 42/42).
- 괴물: 재료 건물 4곳 앞문 → 수리 자리 → 뒷문, 괴물집·천막 10곳 입구 → 안 — **32/32 도착**.
- 건물 안 수리: 초록 막대사탕을 들고 받침대 앞에서 E를 누르고 있으면 "초록 막대사탕 0%" → 12초 뒤 "OK", 빛기둥이 지붕을 뚫고 켜짐.
- 콘솔 오류·경고 0. 전체 EditMode 시험 310개 중 309개 통과(실패 1개 = 예전 `MapCompactTests…CursedCandyCarnival`, 이번 작업 전부터). Windows 빌드 성공(오류·경고 0, 씬 7개). 놀이 공간 삼각형 약 126만(목표 150만 이하), 점광원 24.

![건물 안 수리 전 · 후](images/r28_cf_repair.jpg)
![막대사탕 재료 4색 아이콘](images/r28_cf_lollipops.jpg)
![눈높이에서(에디터)](images/r28_cf_views.jpg)

### 남은 것

- C13 멀티 확인(사용자): 여러 명이 같은 판에서 건물 안 수리·쿠키 구멍(괴물은 막힘)·탈출구 열림 모습을 확인.
- 겉모습 다듬기는 사용자 확인 뒤: 문 구멍 가장자리(잘라 낸 자리)가 거침, 내부 방의 원래 입구 장식은 충돌 벽 뒤에 남음.

### 28.14 2026-10-20 후속 요청(4건)

| 요청 | 원인 | 고친 것 |
|---|---|---|
| 메시 충돌체가 없는 구조물 — 그 속에 숨을 수 있음 | 작은 장식·나무 머리·건물 바닥 장식은 충돌이 없거나 기둥·상자만 있었다 | `cf_build.py`가 모델마다 **충돌용 메시**(`COL_*`, 겉모습에서 바닥 0.25 m 아래 면만 뺀 것)를 함께 내보내고, `CandyForestAssets`가 Mesh Collider로 붙인다(그리지는 않음). 소품 전부 · 괴물집 · 천막 · 재료 건물 겉. 바닥 근처 낮은 턱은 빼서 괴물(턱 0.15 m)이 걸리지 않는다. 연못·바닥 타일·움직이는 탈출구 문·아이템은 그대로 |
| ↳ 재료 건물 안 장식 | 장식에 메시 충돌을 붙였더니 장식과 벽 사이에 쿠키만 들어가는 틈이 생겼다(통행 검사) | 방 벽 충돌 고리를 **장식까지 두껍게**(5°마다 가장 가까운 장식, ±15° 최솟값 − 0.3 m). 장식 구역 전체가 막혀 숨을 수 없고, 가운데 방(반지름 6.8 m 이상 — 받침대 둘레를 괴물이 돈다)은 괴물이 다 닿는다. 겉 건물 메시가 방 안으로 들어온 부분(나무 집 줄기 등)은 충돌에서 뺌 |
| 술래방 바닥이 초록색 | 용암 타일의 붉은 면이 바닥보다 낮아 금 무늬만 보였다 | 붉은 용암 바닥판(`RoomLavaFloor`, 은은한 발광) + 용암 타일 13 cm 올림 |
| 재료를 넣으면 빛기둥이 공중에 떠 보임 | 빛기둥이 받침대 꼭대기(3.9 m)부터 시작해 지붕 위로 조금만 보였다 | 꽂는 자리(높이 1 m)에서 시작해 60 m까지 — 안에서는 넣은 막대사탕에서, 밖에서는 지붕을 뚫고 올라간다 |
| 새 초록 바닥(`CandyForest\바닥`) 재배치 | — | 윗면이 풀밭인 네모 흙덩이 하나 → 10 × 9 m 타일(`CF_Tile_Moss`, 높이를 눌러 풀 덤불을 낮춤)로 만들어 **풀밭 전체를 이 바닥으로 다시 깔았다**(예전 풀밭 타일 대신). 큰길·술래방 타일은 그대로 |

![새 초록 바닥 모델](images/r28_cf_greenfloor.jpg)

배치도 따라 바뀜: 바닥 장식까지 충돌이 생겨 재료 건물 충돌 반지름이 약 13 m가 되었다 → 재료 건물을 반지름 45 → **42 m**로(가장자리 무리와 4 m 넘게). 자리가 없어진 작은 소품 5개(보라 나무 2 · 둥근 울타리 1 · 버섯 1 · 막대사탕 나무 1)는 뺐고, 사탕 가게(4사분면)는 바깥쪽으로 옮겼다. 위치표 160개, 경고 0.

![다시 만든 맵 위에서](images/r28_cf_top2.jpg)

검증:
- 통행 검사 몸 5가지 모두 **깨끗**(갇힌 바닥 0 · 쿠키 전용 무리 0 · 목표 66곳 모두 쿠키·괴물 3 m 안).
- Play Mode: 쿠키 42/42 · 괴물 32/32 도착, 건물 안 수리 정상(빛기둥이 꽂는 자리에서 켜짐).
- 시험 `Request1019Tests` 8개(메시 충돌·빛기둥 시험 추가) 통과, 전체 312개 중 311개(남은 1개는 예전 놀이공원 맵), 빌드 성공.

![통행 지도(10-20)](images/r28_cf_passmap2.png)
![빛기둥(밖·안) · 술래방 바닥 · 새 풀밭](images/r28_cf_fix1020.jpg)

**10-21 추가(`탈출재료 빛 오브젝트.png`)**: 빛기둥이 받침대 옆(꽂는 자리 위)에 붙어 올라가 보였다 → 받침대 **한가운데** 바닥에서 시작해 받침대 속을 지나 꼭대기(돔)에서 솟고 지붕을 뚫게 옮김. 넣은 막대사탕·받침은 그대로 받침대 앞(쿠키 손 높이). 시험 `BuildingGlow_StartsAtSocket_AndClearsTheRoof`를 받침대 가운데 기준으로 바꿈(8/8 통과).

**10-21 추가 2(다른 건물 점검)**: 2·3·4번 건물도 빛기둥이 받침대 옆에 서 있었고, 4번은 받침대가 낮아 아예 못 찾고 있었다 → `cf_build.py`에 `find_pedestal`(방 가운데에서 가장 높은 칸부터 높이맵을 넓혀 가며 그 높이의 60% 이상인 칸만 받침대로 잡음)을 넣어 네 건물 받침대 중심·높이를 다시 구해 `COL_Pedestal`을 다시 내보냄(Q1 중심(0.49,0.05)·높이 3.79 / Q2 (0.05,-0.48)·2.34 / Q3 (0.11,1.59)·3.86 / Q4 (0.27,-0.57)·1.49, Blender 좌표). 공중에 떠 있던 꽂는 받침 원판(`Socket_Bld`)은 바닥에서 올라오는 기둥으로 바꿈. 통행 검사 5종 모두 막힘 없음(목표 66/66), `Request1019Tests` 8/8 통과.

![네 건물 빛기둥](images/r28_cf_glow1021b.jpg)

![빛기둥 — 받침대 가운데에서(안) · 지붕을 뚫고(밖)](images/r28_cf_glow1021.jpg)


### 28.15 2026-10-21 후속 요청(2건)

1. **술래방에 쿠키·스파이가 어떻게든 들어갔을 때**(답: 1번 — 자동으로 밖으로 내보내기). 지금은 문이 쿠키에게 늘 벽이라 안에 갇히고, 용암 바닥도 겉모습뿐이다.
2. **흰 땅 어긋남**(`images/맵어긋남.png`): 탈출구 앞 흰 땅이 초록 바닥보다 높게 솟아 쿠키 다리가 묻혀 보인다. 원인 — 테스트 씬에서 가져온 옛 캔디숲 지형 고리(`Background/CAN_Terrain_Decor`, 충돌체 있음)가 울타리 안쪽 반지름 60~80 m까지 들어와 최대 1.45 m로 솟아 있다(울타리 밖은 반지름 90~130 m에서 5~7 m 언덕). 울타리 밖 숲(반지름 87~120 m)은 높이 0에 서 있어 언덕에 묻힌다.

**설계**
- E1 `MonsterRoomGuard`(술래방 루트에 붙음, 각 화면이 자기 캐릭터만): 내 캐릭터가 괴물이 아니고 살아 있고 들려 있지 않은데 술래방 **안쪽**(벽 안쪽 면·문 면 안)에 0.5초 넘게 있으면, 가장 가까운 술래방 문 바깥의 빈 자리(`EscapeManager.IsValidTeleport` — 맵 안·술래방 밖·끼지 않음)로 옮기고 되돌아오는 소리를 낸다. 방장 이동 속도 검사는 "술래방 안 → 바로 밖(10 m 안)" 이동을 예외로 둔다. 벽 안쪽 면은 맵 설정 도구가 `RoomWall_` 충돌체에서 재어 넣는다.
- E2 지형 고리를 이 맵에 맞게 다시 깐다(맵 만들기 도구가 원본에서 새 메시 `CF_TerrainRing`을 만든다): 울타리 안(반지름 80 m 안) 면은 지우고, 울타리 둘레~86 m는 바닥 높이로 평평하게(초록 타일이 그 위에 보임), 86~98 m에서 원래 언덕 높이로 부드럽게 올라간다. 탈출구 받침(울타리 밖 10 m)은 93 m까지 평평. 울타리 밖 숲·꾸미기는 그 자리 지형 높이에 세운다.
- E3 시험(편집 모드 + 통행 검사) · Play Mode 확인 · 문서.

**단계**
- [x] E1 술래방 안 쿠키 자동 내보내기
- [x] E2 흰 땅(옛 지형 고리) 다시 깔기 + 숲 높이 맞춤
- [x] E3 시험·Play Mode·문서

**결과(2026-10-21)**
- E1 `MonsterRoomGuard`(새 파일 `Assets/02. Scripts/Escape/MonsterRoomGuard.cs`): 술래방 루트에 붙는다(맵 설정 도구가 `RoomWall_`에서 벽 안쪽 면 11.7 m를 재어 넣음). 새 메뉴 `Tools/TagOfChaos/Escape/Setup Monster Room Guard (All Map Scenes)`로 맵 씬 5개(캔디숲·진저브레드·초콜릿 공장·저주받은 카니발·유령 베이커리)에 모두 붙였다. 방장 이동 속도 검사(`EscapeAuthority.TrackPositions`)는 `EscapeManager.IsRoomEjectMove`(방 안 → 문 바깥 8.5 m 안)를 예외로 둔다.
- E2 `CandyForestMapBuilder`: 옛 지형 고리를 원본에서 새 메시 `CF_TerrainRing`(Models)으로 다시 만든다 — 울타리 안 면 삭제, 반지름 86 m(탈출구 앞 93 m)까지 높이 0.015 m로 평평, 그 바깥 12 m에서 원래 언덕으로. 바닥판(220 m)은 흰 땅과 같은 재질, 울타리 안은 초록 원판 `CF_GrassDisc`(반지름 80.6 m). 울타리 밖 숲 64그루는 그 자리 언덕 높이에 세운다.
- 통행 검사(몸 5가지) 모두 CLEAN, 목표 66/66. 새 시험 `Request1021Tests` 3/3, 전체 EditMode 314/315(실패 1은 예전부터의 `MapCompactTests` CursedCandyCarnival 통행 검사).
- Play Mode(캔디숲, 오프라인): 술래방 가운데·제단 옆·동쪽 벽 옆에 옮긴 쿠키가 0.5초 안에 가장 가까운 문 바깥으로 나옴. 문 바깥·벽 바깥에 선 쿠키는 그대로. 이동 검사 경고·Console 오류/경고 없음. 탈출구 앞 땅 턱 없음.

![흰 땅 전/후·위에서 본 맵](images/r29_cf_ground1021.jpg)

### 28.16 2026-10-21 바닥 타일·소품 뭉개짐(가공 방식 고치기)

사용자 사진(`images/3D땅 오브젝트 fbx.png` 원본 / `images/3D 땅 오브젝트 fbx 뭉게짐.png` 게임)과 비교 렌더(`images/r30_tile_compare.jpg`)로 본 원인 — 받은 FBX 문제가 아니라 `cf_build.py` 가공:
- 길 타일을 6×10 m에 맞추며 축마다 다른 배율(가로 21배·세로 19배)로 늘이고 두께 2.67 m → 0.3 m(약 9배 납작). 용암 2.0 → 0.3 m, 초록 바닥 높이 ×0.45.
- 면 수를 길 10,214 → 500(5%), 용암 6,176 → 500(8%), 초록 바닥 81,194 → 900(1%)으로 줄여 UV까지 뭉개져 틈 무늬가 큰 삼각형 위에서 번진다.
- 텍스처 공유(세트마다 2048 한 장)는 원인이 아니다(§ 답: 나눠도 픽셀은 같음 — 사용자 결정: 1번 가공 고치기부터).

재본 값(비율 유지): 길 5.49×10 m, 걷는 면 위 사탕 알 최대 1.14 m, 땅속 면 22% / 용암 5.9×10 m, 테두리 0.97 m / 초록 바닥 10×9 m, 덤불 최대 1.72 m, 땅속 면 40%.

**설계**
- 바닥 타일: 가로·세로·두께 같은 배율(원본 비율). 걷는 면을 바닥 충돌체 4 cm 위에 두고, 걷는 면 0.6 m 아래(땅속)는 잘라낸다. 걷는 면 위로 솟은 장식만 낮춘다(사탕 알·용암 테두리 ≤ 약 0.4 m, 덤불 ≤ 약 0.8 m — 충돌체 없는 높은 장식에 숨거나 통과하지 않게). 면 수 길 3000·용암 2500·풀 2500·초록 바닥 3500. 길 타일 간격 5.7 → 5.2 m(길이 5.49 m).
- 개수가 적은데 많이 줄였던 소품 면 수 올림: 가게 9000→20000, 버섯·링 울타리 3500→10000, 연못 4000→10000, 가로등 1500→원본(2888), 지팡이 사탕 2000→4500, 표지판·벤치 1500→4000, 아치·사탕 더미 3000→6000. 숲 나무·울타리 문·건물은 그대로.
- 전체 면 수 약 223만 → 약 300만 예상.

**단계**
- [x] T1 `cf_build.py` 바닥 타일·초록 바닥 가공 바꾸기 + 소품 면 수
- [x] T2 FBX 다시 내보내기 → 프리팹·맵 다시 만들기(길 간격) → 통행 검사
- [x] T3 비교 렌더·시험·Play Mode·문서

**결과(2026-10-21)**
- `cf_build.py`: 새 `ground_block`(한 배율·땅속 0.6 m 아래 잘라냄·걷는 면 위 장식만 낮춤). 길 5.48×10 m·면 3000(사탕 알은 타일 본체에 붙은 한 덩어리라 떼지 못해 1.14 → 0.6 m 젤리 모양), 용암 5.9×10 m·면 2500(테두리 0.97 → 0.4 m), 풀 2500, 초록 바닥 10×9 m·면 3500(덤불 1.77 → 0.8 m). 소품 10종 면 수 올림(위 설계대로). 맵: 길 간격 5.2 m, 용암 간격 5.8 m.
- 분석용 스크립트(Source~/Scripts): `cf_tilecompare.py`(원본/게임 비교 렌더), `cf_atlasprobe.py`(공용 텍스처 몫), `cf_tileprobe.py`(걷는 면·장식 높이), `cf_partprobe.py`(떨어진 조각).
- 전체 면 수 약 223만 → 약 312만(초록 바닥 80만 포함).
- 통행 검사(몸 5가지) 모두 CLEAN·목표 66/66, 위치표 경고 0. 전체 EditMode 314/315(실패 1은 예전부터의 `MapCompactTests` CursedCandyCarnival). Console 오류/경고 없음.
- Play Mode(캔디숲, 오프라인): 길·초록 바닥·탈출구 앞에서 쿠키가 바닥 높이 0.00에 섬(가라앉거나 뜨지 않음), 길 따라 걷기 도착. 틈 무늬·사탕 알·덤불이 살아남.

![사용자 사진(위) / 고친 뒤 쿠키 시점(아래)](images/r30_ground_after.jpg)

## 29. 2026-10-21 저주받은 놀이공원 회전목마 교체(받은 FBX 2개)

**요청**: `3DTagOfChaos\CursedCandyCarnival`의 FBX 두 개(회전목마의 목마·회전목마의 본체)를 Blender에서 조립해 `Game_CursedCandyCarnival` 씬의 `CUR_Carousel_Top` 대신 붙인다.

**지금**: `CUR_Carousel_Top`(지름 33.2 m·높이 18 m, 면 14,526) — `MapSceneBuilder.BuildAnimated`가 Animator(`Carousel_Top_Spin`, 40초에 −360°, 위에서 볼 때 반시계)·키네마틱 Rigidbody·볼록 MeshCollider를 붙인다. 바닥 `CUR_Carousel_Base`(지름 29.6 m·두께 0.47 m)는 그대로.

**받은 모델(원본 `Assets/Maps/CursedCandyCarnival/Source~/Carousel/Body`·`Horse`)**: 본체 = 3단 받침·가운데 기둥·기둥 16개(22.5° 간격)·줄무늬 지붕, 면 395,294, 텍스처 2048 4장. 목마 = 서 있는 유니콘 한 마리(머리 −Y), 면 633,232, 텍스처 4장.

**설계**
- Blender 스크립트 `Source~/Scripts/cur_carousel_build.py`: 본체를 지름 29.6 m(바닥 원판과 같은 지름, 원본 비율 — 높이 약 27.5 m)로, 목마는 기둥 사이 간격의 90% 길이로 한 배율. 목마 16마리를 기둥 16개에 꿰어(기둥이 몸통 가운데를 지남) 머리를 회전 방향(위에서 볼 때 반시계)으로, 높이를 번갈아 위아래로.
- 면 수: 본체 → 약 30,000, 목마 → 약 6,000 × 16. 바닥 타일에서 본 뭉개짐을 피하려고 **원본(고해상도)에서 텍스처를 새로 굽는다**(새 UV, 색 + 노멀, 본체 2048·목마 1024).
- 충돌: 단순 충돌 메시(본체를 줄인 것)를 Unity에서 볼록으로 — 지금처럼 들어갈 수 없는 단단한 놀이기구(숨을 곳 없음).
- Unity: 에디터 도구 `CarouselModelSwap` — `CUR_Carousel_Top`의 메시 겉모습을 끄고 새 모델을 자식으로 붙이고(돌기·Rigidbody·Animator는 그대로) 충돌 메시를 바꾼다. `MapSceneBuilder.BuildAnimated`에서도 불러 맵을 다시 만들어도 유지.

**단계**
- [x] K1 Blender 조립·텍스처 굽기·FBX 내보내기
- [x] K2 Unity 가져오기·재질·`CarouselModelSwap`·씬 적용
- [x] K3 시험·통행 검사·Play Mode(도는 방향·충돌)·문서

**결과(2026-10-21)**
- K1 `cur_carousel_build.py`(+ 살펴보기 `cur_carousel_probe.py`): 본체 배율 15.59(지름 29.6 m·높이 27.5 m), 받침 윗면 4.95 m·지붕 아래 14.98 m, 기둥 16개(반지름 11.66 m, 11.25°부터 22.5°마다). 목마 배율 2.11(길이 4.0 m·높이 3.4 m), 몸통이 기둥에 꿰이고 머리는 반시계 방향, 발이 받침 위 약 1.3 m에서 위아래 번갈아. 면 수 본체 30,000 + 목마 6,000×16 = 126,000(옛 14,526). 원본에서 새 UV로 색·노멀을 구움(본체·목마 각 2048). 충돌 `COL_Carousel` = 본체 바깥 점(높이 5단×24방향)의 볼록 껍질 110면(Unity 볼록 한도 256 안, 받침 바닥~꼭대기). 출력 `Assets/Maps/CursedCandyCarnival/Models/Carousel/`(FBX·PNG 4장·carousel.json), 재질 `M_CUR_CarouselBody`·`M_CUR_CarouselHorse`.
- K2 `Assets/Editor/Maps/CarouselModelSwap.cs`(메뉴 `Tools/TagOfChaos/Maps/Swap Carousel Model (Cursed Candy Carnival)`): `CUR_Carousel_Top`의 옛 MeshRenderer·MeshFilter를 지우고 `Model` 자식으로 새 모델, MeshCollider = `COL_Carousel`(볼록). Animator(`Carousel_Top_Spin`)·키네마틱 Rigidbody 그대로. `MapSceneBuilder.BuildAnimated`도 이 도구를 부름. 옛 바닥 원판 `CUR_Carousel_Base`는 새 받침 속에 들어감.
- 회전목마가 작아져(옛 지름 33.2 → 29.6 m) 옆 광대 간판·머리 없는 말과 사이에 괴물이 못 들어가는 좁은 틈이 생겨 → `TwistedPropPlacer`로 이 맵 소품만 다시 배치(같은 시드, 2.5 m 여유 규칙).
- 시험: `Request1021Tests.CarnivalCarousel_NewModelSpinsHorsesForward`(옛 메시 없음·돌기·볼록 충돌이 받침 바닥까지·목마 16마리 모두 진행 방향) 포함 4/4. 통행 검사 `MapCompactTests(CursedCandyCarnival)`은 교체 전과 같은 결과(예전부터의 (14, 69) 쿠키 전용 1곳만). 전체 EditMode 315/316(같은 실패 1).
- Play Mode(`Game_CursedCandyCarnival` 오프라인): yaw 232.6° → 176.4°(위에서 볼 때 반시계, 목마도 같이 돔), 쿠키가 반지름 17 m에서 걸어 들어가다 15.1 m에서 막힘. Console의 "missing script" 2건은 `EscapeSetup/ESC_CursedCandyCarnival_Root`의 예전 것(손대지 않은 `Game_HauntedBakery`·`Game_ChocolateFactory`에도 같은 GUID).
- 참고: 지금 판 맵 목록(`GameSettings.GameMapScenes`)은 `Test_CursedCandyCarnival`을 쓰고, 그 씬에는 회전목마 모델이 없다(조명·소리만).

![본체·목마 원본(위)과 씬에 붙인 회전목마(아래)](images/r31_carousel.jpg)

## 30. 2026-10-21 저주받은 놀이공원 롤러코스터 탈출구(받은 FBX: 입구·레일·지지대·Car)

**요청**: 루트의 `롤러코스터 3D 모델링.png`(빨간 트랙 + 보라 지지대 + 괴물 입 성 입구, 조립 예시)를 참고해 `3DTagOfChaos\CursedCandyCarnival`의 롤러코스터 입구·레일·지지대를 조립해 지금 롤러코스터의 탈출 용도 대신 쓴다. 입구는 뒤가 막혀 있으니 앞 계단처럼 뒤에도 계단을 만든다(Blender 재작업). 레일·지지대는 텍스처가 없으니 그림을 참고해 입힌다. 재료 끼우는 곳은 임시로(나중에 캔디숲처럼 1~4사분면 재료 + 탈출구 4개 중 2개로 바꿀 예정 — 지금은 정상 작동 확인). Car는 레일에 붙여 자연스럽게 움직이게 할 계획만 세운다.

**지금(`Game_CursedCandyCarnival`)**: 북쪽 큰길 끝 (7.7, 67.5)의 예전 롤러코스터 탈출 장치 `EscapeSetup/ESC_CursedCandyCarnival_Root`(역 건물·열차 3칸·맵 밖으로 가는 경로 점 44개)는 예전 방식(`Legacy~/CoasterSequence`) — 스크립트가 없어 동작하지 않는다(missing script 2). 현재 방식 `EscapeManager`는 있지만 재료 건물 0·탈출구 0이라 탈출구로 나갈 수 없다. 상자 20·스파이 로켓·마녀는 있다.

**받은 모델(원본 `Assets/Maps/CursedCandyCarnival/Source~/Coaster/`)**
- 입구(Entrance): 괴물 입 성, 면 578,774, 텍스처 4장. 앞(−Y) 계단이 입 안 통로 바닥까지, 통로는 뒤쪽 얇은 벽까지 이어지지만 폭 0.2·높이 0.28(원본 단위)로 좁고 뒤는 막힘.
- 레일(Track): 8자 고리 트랙, 면 71,614, UV·재질 없음, 1.89 × 0.29 × 0.78.
- 지지대(Support, 다시 받음): 비계 묶음 7덩어리(기둥·가로대), 면 199,066, UV·재질 없음, 1.9 × 1.6 × 1.11 — 레일(앞뒤 폭 0.29)과 바닥 모양이 맞지 않아 그대로 겹치면 레일 밑에 오지 않는다.
- Car: 머리(용 입) + 좌석 차량 줄 2편성, 면 89,298, 텍스처 4장.

**설계**
- Blender `Source~/Scripts/cur_coaster_build.py`:
  - 입구: 한 배율 9.0(높이 약 16.7 m), 원본에서 색·노멀을 새 UV로 굽고(§29와 같은 방법) 면 약 60,000. 통로 바닥 높이에 폭 3 m·높이 3 m 통로를 뒤까지 뚫고(안쪽 면은 어두운 재질), 앞 계단(난간 포함)을 앞뒤로 뒤집어 뒤쪽 출구 아래에 붙인다.
  - 레일: 길이 48 m(한 배율), 가장 낮은 곳 1.5 m 위. 빨간 플라스틱 재질 + 그늘(AO) 굽기.
  - 지지대: 받은 지지대 모델의 따로 떨어진 기둥 한 개(받침판·마디)를 잘라 레일 밑 일정 간격마다 땅~레일 높이로 세움(받침판·마디는 그대로, 몸통만 늘림) + 기둥 사이 가로대. 보라 재질 + AO.
- Unity 에디터 도구 `CoasterExitBuilder`: 예전 장치 삭제, 입구를 북쪽 큰길 끝(앞이 맵 가운데)에, 트랙은 그 뒤(맵 가장자리 밖 배경), `Exit_N`(입 안 내려가는 창살 문 `Door_N`·뒤 계단 아래 `ExitTrigger_N`·열리면 켜지는 초록 표시) + 걷는 충돌(계단 경사판·통로 바닥·건물 덩어리). 임시 재료 꽂는 곳 `Building_Q1~Q4`(받침·`Repair_Point`·`Socket_`·`ESC_Glow`)를 입구 앞 광장에. `EscapeManager`의 건물·탈출구 연결(상자·로켓·마녀는 그대로).

**단계**
- [x] R1 Blender 입구 재작업(통로·뒤 계단)·레일·지지대 조립·재질·내보내기
- [x] R2 Unity 가져오기·씬 적용(예전 장치 삭제·탈출구·임시 재료 받침·연결)
- [x] R3 시험·통행 검사·Play Mode(재료 넣기 → 탈출구 열림 → 통로·뒤 계단으로 탈출)
- [x] R4 Car를 레일에 붙여 움직이는 계획(코드 근거)

### 30.1 결과(2026-10-21) — R1~R3

- **R1 Blender** `Source~/Scripts/cur_coaster_build.py`(+ 살펴보기 `cur_coaster_probe.py`·`cur_entrance_probe.py`), 출력 `Assets/Maps/CursedCandyCarnival/Models/Coaster/`:
  - 입구 `CUR_CoasterEntrance.fbx`: 배율 9.0(15.2 × 15.2 × 16.7 m), 원본(578,774면)에서 새 UV로 색·노멀 구움(2048), 면 64,276. 통로 바닥 3.97 m, **통로 폭 4.4 m·높이 4.2 m**를 입에서 뒤 벽(7.15 m)까지 뚫음(안쪽은 어두운 재질). 앞 계단(난간 포함, 7,808면)을 뒤집어 뒤 출구 아래에 붙임 — 앞 계단 끝 −7.58 m, 뒤 계단 끝 +13.5 m(입구 중심 기준).
  - 트랙 `CUR_CoasterTrack.fbx`: 레일 길이 48 m(배율 25.4, 7.3 × 19.8 m, 바닥 1.5 m 위, 71,614면, 빨강). 지지대는 받은 지지대 모델의 따로 선 기둥 한 개(받침판·마디)로 레일 밑 21곳에 땅~레일 높이로 세움(몸통만 늘림) + 가로대 48개(보라, 64,428면). 레일·지지대 모두 그늘(AO) 1024 구움. 받은 지지대 묶음(1.9 × 1.6)은 레일 폭(0.29)과 맞지 않아 기둥 모양만 썼다.
- **R2 Unity** `Assets/Editor/Maps/CoasterExitBuilder.cs`(메뉴 `Tools/TagOfChaos/Maps/Build Coaster Exit (Cursed Candy Carnival)`, 여러 번 실행해도 같은 결과):
  - 예전 장치 `ESC_CursedCandyCarnival_Root`(missing script 2) 삭제. 입구를 (0, 0, 55)에 앞(계단)이 맵 가운데로, 트랙을 맵 경계 밖 z 76에.
  - 입구 자리에 걸리는 장식 텐트 `CUR_CircusTent_Small_06`·`_09` 삭제, 계단 앞 상자 `CHEST_Slot_05`는 (1, 41)로.
  - 탈출구 `Exit_N`: **앞 계단 아래 창살 문 `Door_N`**(폭 6 m·높이 3.6 m — 닫혀 있으면 계단에 못 오름, 열리면 땅속으로), 계단 양옆 난간 벽, `ExitTrigger_N` = 뒤 계단 아래(z 69.7), 열리면 통로 양옆 초록 빛줄 + 초록 빛(`ExitOpenLook_N`). 건물 뒤 마당은 양옆 쇠창살 울타리(맵 경계벽까지)로 막아 통로로만 간다.
  - 걷는 충돌: 계단 = 속이 찬 볼록 쐐기(계단 밑에 숨지 못함), 통로 바닥·지붕, 건물 양쪽 덩어리.
  - **임시 재료 꽂는 곳** `Map/TempSockets/Building_Q1~Q4`(받침·`Repair_Point`·`Socket_`·`ESC_Glow`) — 입구 앞 빈 자리 (−9, 46)·(7, 38)·(9, 48)·(−6, 35), 출발 자리·계단 앞길은 비움. `EscapeManager`에 건물 4·탈출구 1 연결(상자·로켓·마녀 그대로). 탈출구가 1개라 다 가동되면 그것이 열린다(`OpenExits`가 `Min(4, 탈출구 수)` 중 2개).
  - 통행 검사: 탈출 구역 표시 `ExitZone_N`(충돌체 없이 위치·크기만) 안은 쿠키 전용으로 따지지 않게 `MapPassabilityCheck`에 더함 — 괴물 몸(바닥 위 1.95 m의 반지름 1.8 m 구)은 32° 계단에 닿아 못 오르므로, 문을 계단 아래에 두어 닫혀 있을 때 아무도 들어가지 못하게 하고, 열린 뒤에는 캔디숲 울타리 밖 받침처럼 쿠키가 나가는 길로 본다.
- **R3 확인**
  - 전체 EditMode **317/317 통과**(예전부터 실패하던 `MapCompactTests` CursedCandyCarnival 포함). 시험 `Request1021Tests.CarnivalCoasterExit_WiredForEscape` 포함 5/5. `MapCompactTests` 25/25 — 저주받은 놀이공원 통행 검사가 이번에 처음 통과(예전 롤러코스터 역 옆 (14, 69) 쿠키 전용 구역이 장치 삭제로 사라짐).
  - Play Mode(`Game_CursedCandyCarnival` 오프라인, 쿠키 1명): 닫힌 문 앞에서 막힘 (0, 0, 46.4), 계단 옆으로는 땅 높이에서 건물 앞면에 막힘 (4.5, 0, 52.1) → 켜진 임시 받침 2개(Battery·Toolbox)에 재료를 들고 E 길게 → "All buildings running: exits 1 open", 문 −6.6 m로 내려감·충돌 꺼짐·초록 표시 켜짐 → 앞 계단·통로·뒤 계단을 걸어 "Actor 1 escaped through exit 0", 판 끝(AllResolved). Console 오류·경고 0.

![롤러코스터 탈출구(앞·계단 아래 문·열림·뒤 계단)와 Blender 조립·참고 그림](images/r32_coaster_exit.jpg)

### 30.2 R4 계획 — Car(용 열차)를 레일에 붙여 자연스럽게 움직이기

**받은 Car**(`Source~/Coaster/Car/Car.fbx`): 한 덩어리 면 89,298, 1.90 × 0.21 × 0.31(원본 단위) — 앞에서 보면 용 머리 차 + 좌석 차 6칸이 두 줄(서로 반대를 보는 두 편성), 텍스처 4장.

**지금 코드에서 쓸 수 있는 것 / 없는 것**
- 예전 `Legacy~/Sequences/CoasterSequence`: 이름 붙인 경로 점(`Path_nn`) 사이를 **직선으로** 잇고 `0.5·a·t²`로만 가속, 차 방향은 `LookRotation(구간 방향, Vector3.up)` — 곡선·고리에서 꺾이고(점마다 방향이 튐), 기울기(뱅크)·뒤집힘(고리)이 없고, 칸마다 한 점이라 긴 칸이 레일을 벗어난다. 지금 판 규칙(§25)에서는 쓰지 않는다(Legacy~).
- 공통 시계: `WitchTimeline`처럼 `PhotonNetwork.Time` + 방 속성만으로 모든 화면이 같은 위치를 계산(늦게 들어온 사람·방장 교체에도 맞음) — 열차도 이 방식이면 네트워크 메시지가 필요 없다.
- 도는 물체: 회전목마·관람차는 `MapSceneBuilder.AttachLoopAnimator`(Animator 클립, 충돌체가 있으면 키네마틱 Rigidbody + 물리 스텝 갱신). 열차는 경로가 곡선이라 클립보다 스크립트가 맞다.
- 소리: `SoundId.CoasterStartup/CoasterDepart/CoasterLapBar/CoasterSparks/CoasterBulbOn`(710~714)이 있고, 움직이는 물체에 붙이는 `GameAudio.PlayOn(id, transform)`, 가까울 때만 반복음을 켜는 `AmbientEmitter`(회전목마 `AMB_Carousel`)가 있다. 달리는 소리·오르막 체인 소리는 새로 필요.
- **레일에는 경로 데이터가 없다**(한 덩어리 메시, UV·재질 없음) — 가운데 선을 메시에서 뽑아야 한다.

**설계**
1. **Blender: 레일 가운데 선 뽑기**(`cur_coaster_build.py`에 단계 추가 → `coaster_path.json`, Unity 축)
   - 레일 메시 꼭짓점을 0.4 m 격자로 묶어 무게중심 점들을 만들고, 가장 가까운 점을 차례로 이어 닫힌 고리 순서를 정한다(8자 교차는 높이가 달라 3D 거리로 구분). 순서가 끊기거나(이웃 거리 > 2 m) 되돌아가면 실패로 멈춘다.
   - 점마다 **위쪽 방향(up)** = 두 레일을 잇는 방향 × 진행 방향(레일 단면에서 양쪽 레일 꼭짓점을 찾아 계산) — 고리·기울어진 곡선에서 차가 레일 면을 따라 눕는다.
   - Catmull-Rom(centripetal)으로 매끄럽게 하고 0.5 m 간격으로 다시 뽑아 저장(점·up·누적 길이). 레일 두 줄 간격(궤간)도 잰다.
2. **Blender: 열차 나누기·굽기**(`cur_coaster_car_build.py`)
   - 한 덩어리 Car를 x 방향 빈틈으로 칸마다 자른다(머리 1 + 좌석 6 × 2편성 → 쓰는 것은 1편성, 나머지는 두 번째 열차 후보). 칸마다 원점을 바퀴 가운데 바닥으로.
   - 배율: 차 폭 = 궤간 + 0.4 m. 칸마다 면 약 3,000으로 줄이고 원본에서 색·노멀을 구움(§29 방식, 1편성이 한 텍스처 2048 공유).
3. **Unity 실행 코드**(`Assets/02. Scripts/Map/` 새 파일 3개, OOP·할당 없음)
   - `CoasterTrack`(MonoBehaviour, 데이터만): 점·up·누적 길이 배열. `Sample(s, out pos, out forward, out up)` — 길이 s를 이분 탐색으로 구간 찾고 Hermite 보간, up은 두 점 사이 Slerp 후 forward에 직교화. 닫힌 고리라 s는 전체 길이로 나머지.
   - `CoasterTrain`: 칸 목록(머리부터), 칸마다 **앞·뒤 바퀴 두 점**을 레일 위에 놓고 칸 방향 = (앞 바퀴 − 뒤 바퀴), up은 두 바퀴 up의 평균 → 곡선·고리에서도 칸이 레일 위에 딱 맞고 칸 사이가 자연스럽게 꺾인다. 칸 간격은 레일 길이로 고정.
   - 속도(자연스러움의 핵심): 에디터에서 미리 **시간표 t(s)** 를 만든다 — 오르막 체인 구간(경사가 큰 첫 오르막)은 일정 속도 2.5 m/s, 그 뒤는 에너지 보존 v = √(v₀² + 2g(h₀ − h(s))) − 마찰(구름 저항 0.015·g·거리 + 공기 저항 ∝ v²)로 내려가며 빨라지고 올라가며 느려짐, 최저 속도 아래로 떨어지면 체인으로 끌어올림, 한 바퀴 끝에 역(입구 뒤)에서 감속·정차 몇 초. 실행 중에는 `PhotonNetwork.Time`(방 속성 기준 시각부터)을 한 바퀴 시간으로 나눈 나머지로 s(t)를 표에서 찾기만 한다(모든 화면 같음, 프레임 비용 거의 0).
   - 연출 연결(나중에 정함 — 두 방식 모두 가능): ① 판 내내 도는 배경 놀이기구, ② 역에 서 있다가 탈출구가 열리면(`EscapeState.ExitsOpenedAt`) 출발 — 예전 연출(전구 켜짐·시동 떨림·불꽃·안전바)을 새 차에 옮김.
   - 소리: 앞 칸에 `GameAudio.PlayOn`으로 달리는 소리 반복(속도에 따라 음높이·크기), 체인 오르막 "딸각딸각", 내리막 바람 — 새 `SoundId` 2~3개 + `AudioCatalogBuilder` 등록, 멀면 끄기(`AmbientEmitter` 방식).
   - 물리: 트랙은 맵 경계 밖이라 쿠키·괴물이 닿지 않는다 → 차에 충돌체를 두지 않는다(트랙이 맵 안으로 들어오게 바꾸면 회전목마처럼 키네마틱 Rigidbody + 볼록 충돌체).
4. **에디터 도구**: `CoasterExitBuilder`에 열차 배치 단계 추가(`coaster_path.json`을 `CoasterTrack`에 굽고, 칸 프리팹을 `CoasterTrain` 아래에).
5. **시험**: EditMode — 경로가 닫혀 있고 이웃 간격 ≤ 0.6 m, `Sample` 연속(작은 s 변화에 위치 변화 작음), 시간표 단조 증가·한 바퀴 시간 > 0, 칸의 두 바퀴가 레일 가운데 선에서 0.05 m 안. Play Mode — 같은 `PhotonNetwork.Time`에서 두 번 계산해 같은 자리, 10초 동안 차 위치가 레일 메시에서 0.3 m 안, 고리에서 up이 뒤집힘, 프레임 시간 확인.

**정할 것(사용자)**: 열차를 판 내내 돌릴지(①) / 탈출구가 열릴 때 출발할지(②), 1편성(머리 + 6칸)만 쓸지 2편성 모두 쓸지, 쿠키가 타는 연출이 필요한지.

## 31. 2026-10-21 Test 씬에 롤러코스터(움직이는 놀이기구)·회전목마 넣기

**요청**: 앞으로 시험은 `Test_CursedCandyCarnival`에서만 하므로 롤러코스터와 회전목마를 그 씬에 넣는다. 롤러코스터는 탈출구가 아니라 **회전목마처럼 움직이는 일반 오브젝트** — 열차 2편성이 판 내내 돈다. 탈출은 캔디숲과 같은 사분면 재료 + 탈출구 4개 중 2개 방식 그대로. 롤러코스터의 모델·열차 2편성·소리·충돌을 구현한다. 자리는 **맵 안**(걸리는 상자·장식·표시는 가까운 빈 곳으로). `Game_CursedCandyCarnival`의 §30 탈출구 연결·안 쓰게 된 메서드·오브젝트 정리는 나중에 한다(지금은 손대지 않음).

**지금(`Test_CursedCandyCarnival`)**: 140 × 140 m 네모 맵(벽 ±70, 각 벽 가운데 탈출구 4), 가운데 술래방(±12.3), 사분면 건물 4곳 (±41, ±41)(15 m), 축 따라 칸막이 공, 사분면 장식 공 4개씩, 상자 40개(격자), 표시(무지개·로켓·쿠키 출발). 회전목마는 조명 `LGT_Carousel_Top`과 소리 `AMB_Carousel`(0, 4, 0)만 있고 모델이 없다.

**배치(맵 안)**
- 롤러코스터 = 남서(Q3) 구석: 트랙(길이 48 m·높이 21 m·폭 7.3 m의 세로 8자 고리)을 **서쪽 벽 띠**(x −64~−56, z −66~−18)에 세로로, 입구(괴물 입 성)를 **남쪽 띠**(z 약 −61)에 앞(계단)이 동쪽을 보게 — 통로를 지나 뒤 계단으로 내려가면 트랙 울타리 앞. 트랙 둘레는 쇠창살 울타리(벽까지)로 막아 달리는 열차·낮은 레일 밑에 들어가거나 숨지 못하게 한다.
- 회전목마 = 북동(Q2) 건물과 북쪽 칸막이 사이 (17.5, 45) 근처, 배율 0.65(지름 약 19 m·높이 18 m). 기존 회전(Animator `Carousel_Top_Spin`, 40초에 한 바퀴)·키네마틱 Rigidbody·볼록 충돌 그대로, `AMB_Carousel`·`LGT_Carousel_Top`을 그 자리로.
- 걸리는 상자·장식 공·무지개/로켓/쿠키 출발 표시는 가까운 빈 곳으로 옮긴다(술래·쿠키 출발 자리는 비움). 통행 검사(`MapPassabilityCheck`, 몸 5가지)로 쿠키 전용 틈이 없는지 확인.

**설계**
1. **레일 가운데 선**(에디터 `CoasterPathBaker`): 가져온 `CUR_CoasterTrack.fbx`의 레일 메시(Unity 축)에서 — 가장 낮은 점에서 시작해 반지름 1.5 m 안 꼭짓점의 주성분으로 진행 방향·레일 면 법선(위쪽)을 구하고, 0.5 m씩 나아가며 진행 방향에 수직인 얇은 판 안 꼭짓점 무게중심으로 가운데를 맞춘다(8자 교차는 이전 법선 기준 판 두께로 다른 줄을 거름) → 처음 자리로 돌아오면 닫힌 고리. 위쪽 방향은 앞 점과 같은 쪽으로 이어(고리 꼭대기에서 뒤집힘), 궤간을 잰다. 결과를 SO `Assets/03. SO/Maps/CUR_CoasterPath.asset`(`CoasterPathSO`: 점·위쪽·누적 길이·속도표)에 굽는다.
2. **속도표**(같은 도구): 가장 높은 점에서 체인 속도 2.5 m/s로 출발 → 에너지 보존 v² = v₀² + 2g(h₀ − h) − 마찰(구름 0.015·g·거리 + 공기 ∝ v²), 최저 속도(2.5 m/s) 아래면 체인/부스터가 끌어올림 → 한 바퀴 시간 T와 t(s) 표. 두 번째 편성은 T/2 늦게 — 두 열차 사이 최소 간격이 열차 길이 + 여유보다 큰지 확인.
3. **열차 모델**(Blender `Source~/Scripts/cur_coaster_car_build.py`): 받은 Car(한 덩어리)를 칸마다 빈틈으로 자르고 원점을 바퀴 가운데 바닥으로, 레일 폭에 맞춘 배율로 `Models/Coaster/CUR_CoasterTrain.fbx`(원래 UV·텍스처 그대로 — 면 수를 줄이지 않으므로 다시 굽지 않음). ※ 받은 Car는 **1편성(머리 + 좌석 6칸)** 이었다(§30.2에서 2편성으로 본 것은 앞·뒤 렌더를 나란히 붙인 그림을 잘못 읽은 것) → 2편성은 같은 모델을 두 번 쓴다.
4. **실행 코드**(`Assets/02. Scripts/Map/`): `CoasterPathSO.Sample(s, out pos, out fwd, out up)`(이분 탐색 + Hermite, 위쪽 Slerp 후 직교화), `CoasterTrain`(칸마다 앞·뒤 바퀴 두 점을 레일 위에 놓아 칸 방향·기울기, 키네마틱 Rigidbody `MovePosition/MoveRotation`), `CoasterRide`(편성 2개·공통 시계 `PhotonNetwork.Time`(방 밖이면 `Time.timeAsDouble`)를 T로 나눈 나머지 → 모든 화면이 같은 위치, 네트워크 메시지 없음).
5. **소리**: 새 `SoundId` — 달리는 소리(반복, 속도에 따라 크기·음높이), 체인 오르막 딸각(반복, 체인 구간에서만), 내리막 바람/비명(속도 클 때). 열차 앞 칸에 `GameAudio.StartLoop` + `SetLoopFade`, 멀면 끔(`AmbientEmitter`처럼 거리 기준). `AudioCatalogBuilder` 등록 + 시험음 합성.
6. **충돌**: 레일·지지대 = 고정 MeshCollider(볼록 아님), 입구 = §30처럼 걷는 충돌(계단 경사·통로 바닥·건물 덩어리 — 회전한 자리에 맞춰 입구 기준 로컬로), 칸 = 키네마틱 Rigidbody + BoxCollider, 트랙 둘레 울타리.
7. **에디터 도구** `CarnivalRidesBuilder`(메뉴, 여러 번 실행해도 같은 결과): Test 씬에 롤러코스터(입구·트랙·열차·울타리·소리)와 회전목마를 놓고 걸리는 것들을 옮긴다.

**단계**
- [x] Q1 레일 가운데 선·위쪽·궤간 뽑기 + 속도표 → `CoasterPathSO`
- [x] Q2 Blender 열차 나누기·배율·내보내기
- [x] Q3 실행 코드(`CoasterPathSO`·`CoasterTrain`·`CoasterRide`) + 소리(SoundId·카탈로그·시험음)
- [x] Q4 `CarnivalRidesBuilder` — Test 씬 배치(롤러코스터·회전목마·충돌·울타리·옮기기)
- [x] Q5 시험(EditMode·통행 검사)·Play Mode(두 열차가 레일 위·겹치지 않음·소리·충돌·회전목마 돎)·문서

### 31.1 결과(2026-10-21) — Q1~Q5

- **Q1 레일 가운데 선** `Assets/Editor/Maps/CoasterPathBaker.cs`(메뉴 `Tools/TagOfChaos/Maps/Bake Coaster Path (Cursed Candy Carnival)`) → `Assets/03. SO/Maps/CUR_CoasterPath.asset`(`CoasterPathSO`).
  - 받은 레일은 8자 하나가 아니라 **두 고리(A·B)가 아래쪽 한 구간을 같이 쓰는 θ 모양**(왼쪽 아래에서 합류, 오른쪽 아래에서 분기)이었다. 그래서 경로를 공용 구간 → A 고리 → 공용 구간 → B 고리로 번갈아 이었다 — 한 바퀴 **188.6 m**에 레일 전체를 지난다(레일 꼭짓점이 경로에서 1.8 m 넘게 떨어진 것 0개).
  - 따라가기: 0.5 m씩 나아가며 진행 방향에 수직인 얇은 상자(폭 2.8 · 두께 1.2 · 길이 0.5 m) 안 꼭짓점의 무게중심 → 가운데, 그 단면의 짧은 축 → 레일 면 법선(위쪽). 처음엔 넓은 공으로 찾아 8자 교차에서 다른 줄로 넘어갔다(108 m만 따라감). 메시 연결(측지 거리)도 교차에서 이어져 있어 쓸 수 없었다. 이음매 꺾임은 라플라스 다듬기 30번.
  - 레일 단면 폭 1.83 m, 가운데 선에서 윗면까지 0.40 m. 고리 꼭대기는 뒤집힘(위쪽 y −1).
  - 속도표: 가장 높은 곳(20.4 m)에서 출발, 에너지 보존 − 구름 저항 0.015·g − 공기 저항. 뒤집힌 고리 꼭대기 두 곳(각 약 9 m)은 부스터가 8 m/s를 지킨다. **한 바퀴 13.7초, 최고 19.9 m/s**.
  - 두 번째 편성: 반 바퀴 차이면 공용 구간에서 두 열차가 겹친다(최소 0.1 m). 한 바퀴 동안 두 열차 사이 최소 거리가 가장 큰 차이를 찾아 **0.8바퀴 앞(= 0.2바퀴 뒤), 최소 4.5 m**.
- **Q2 열차** `cur_coaster_car_build.py`(+ 살펴보기 `cur_car_probe.py`): 머리(용) 4.7 m + 좌석 칸 6개(2.5~3.1 m), 폭 1.8 m, 열차 길이 20 m(배율 10.5). 칸마다 바퀴 가운데 바닥이 원점, 머리가 +Z. `CUR_CoasterTrain.fbx`(Car_0~6, 89,298면 그대로)·`CoasterTrain_albedo/normal/metal.png`(금속·거칠기 → Unity Standard 금속 맵)·`coaster_train.json`(칸 사이 거리·바퀴 간격).
- **Q3 실행 코드**(`Assets/02. Scripts/Environment/`)
  - `CoasterPathSO`: `Sample`(이분 탐색 + Hermite, 위쪽 Slerp 후 직교화)·`DistanceAtTime`·`SpeedAt`·`IsChainAt`.
  - `CoasterRide`(트랙 루트): 공통 시계 = `PhotonNetwork.Time`(방 밖이면 `Time.timeAsDouble`), 화면 시계는 프레임 시간으로 흐르며 차이를 천천히 따라잡음(0.5초 넘으면 바로 맞춤) — 네트워크 메시지 없이 모든 화면이 같은 자리. 물리 스텝마다 두 편성을 놓는다.
  - `CoasterTrain`: 칸마다 앞·뒤 바퀴 두 점을 레일 윗면에 놓아 칸 방향·기울기를 정하고 키네마틱 Rigidbody `MovePosition/MoveRotation`(보간).
  - `CoasterTrainAudio`: 머리 칸을 따라가는 반복음 — `CoasterRoll`(715, 속도에 따라 25~100%)·`CoasterChain`(716, 부스터 구간에서만)과 15 m/s를 넘는 순간 `CoasterWhoosh`(717). 듣는 위치가 가까울 때만 켬(`AmbientEmitter.ShouldPlay`). 시험음 3개 합성(`audio/synth_coaster.py` → `Assets/10. Audio/SFX/Device/`), 카탈로그 등록(`AudioCatalogBuilder`: 거리 6~45·4~30·5~40 m).
- **Q4 배치** `Assets/Editor/Maps/CarnivalRidesBuilder.cs`(메뉴 `Tools/TagOfChaos/Maps/Build Carnival Rides (Test Cursed Candy Carnival)`, 여러 번 실행해도 같은 결과) → `Test_CursedCandyCarnival`의 `Map/Rides`:
  - 롤러코스터(남서 Q3 구석): 트랙을 서쪽 벽 띠(중심 (−62, −42.5), 90° 돌림)에, 레일·지지대 = 고정 MeshCollider, 열차 2편성 × 7칸(칸마다 키네마틱 Rigidbody + BoxCollider). 트랙 둘레 쇠창살 울타리(동쪽 x −56.6·북쪽 z −16, 높이 3.6 m — 나머지 두 변은 맵 벽).
  - 입구(괴물 입 성): 남쪽 벽에 붙여 (−38, −61.9), 앞(계단)이 동쪽. 탈출구가 아닌 장식이라 앞·뒤 계단 아래 창살 문은 늘 닫힘(괴물이 32° 계단을 못 올라 통로 위가 쿠키만의 피난처가 되지 않게), 건물 덩어리·계단 밑 쐐기·계단 옆 난간 벽.
  - 회전목마(북동 Q2, (17.5, 45), 배율 0.65 = 지름 19 m·높이 18 m): `CarouselModelSwap` + 기존 Animator 컨트롤러 `Carousel_Top_Spin`(40초 한 바퀴, Fixed 갱신)·키네마틱 Rigidbody·볼록 충돌. `AMB_Carousel`·`LGT_Carousel_Top`을 그 자리로.
  - 옮긴 것(같은 사분면 안, 놀이기구·사분면 건물·다른 장애물에서 괴물이 지나갈 4 m 이상, 출발 자리·술래방 둘레 비움): 상자 8개(Slot 11·12·24~29), 장식 기둥 2개(Q3 34_56·56_30), 무지개 상자 자리 1, 로켓 자리 2, 쿠키 출발 Q3.
  - `CarouselModelSwap.Apply`는 MeshCollider가 없는 `CUR_Carousel_Top`에서 멈춘다(`?? AddComponent`가 Unity의 가짜 null을 거르지 못함) — 이 도구에서는 미리 붙여 피했다(그 파일은 고치지 않음).
- **Q5 확인**
  - EditMode 전체 **319/319 통과**. 새 시험 `Request1021Tests.CoasterPath_ClosedSmoothAndTimed`(닫힌 고리·간격 < 0.6 m·위쪽 직교·뒤집힘·시간표 늘어남·한 바퀴마다 되풀이)·`TestCarnivalRides_CoasterAndCarousel`(2편성 × 7칸·충돌·울타리·문, 한 바퀴 120번 놓아 두 열차 최소 거리 > 3 m·칸이 레일 윗면 0.6 m 안, 회전목마 회전·소리 자리, 상자·표시가 놀이기구 자리에 없음).
  - 통행 검사(몸 5가지, 결과 `Temp/TestCarnival_Passability.txt`): 주머니 0, 목표 66곳 모두 쿠키·괴물이 닿음, 출발 자리 연결. 쿠키 전용 칸은 네 사분면에 똑같이(537칸씩) 나오는 맵 벽 바깥 띠뿐 — 놀이기구 둘레에는 없다.
  - Play Mode(`Test_CursedCandyCarnival` 오프라인): 두 열차가 레일을 따라 8~20 m/s로 돌고 고리 꼭대기에서 뒤집혀 지나감, 회전목마 돎(yaw 134° → 93°, 위에서 볼 때 반시계). 트랙 옆(14~26 m)에서 두 열차의 달리는 소리가 켜지고 멀리(70~90 m)서는 꺼짐. 쿠키가 걸어 들어가다 울타리(x −56.0, z −15.4)·입구 앞 문(x −29.4)·회전목마 가장자리(z 55.1)에서 막힘. Console 오류 0(경고는 시험 순간이동에 대한 NetGuard 2건).
  - `Game_CursedCandyCarnival`의 §30 탈출구 연결은 그대로 두었다(나중에 정리).

![롤러코스터 2편성·회전목마·입구(Play Mode)와 위에서 본 배치·통행 지도](images/r34_rides.jpg)

## 32. 2026-10-21 캔디숲 재료방 멀리·맵 확장·술래방 문 12·3·6·9시

**요청**: 캔디숲(`CandyForest` 씬)에서 술래방과 재료 넣는 곳이 너무 가까워 술래가 보면서 바로 잡을 수 있다. 재료방을 `Building_Q1` 기준 (−82.2, 0, 82.2) 정도로, 나머지 3개도 같은 거리로 옮기고 맵도 그에 맞춰 넓힌다. 술래방 문은 지금 대각선(재료방 쪽)이라 문에서 바로 꽂는 곳이 보인다 → 문을 12·3·6·9시 방향으로.

**지금**: 맵 반지름 80 m, 재료 건물 4채가 대각선 42 m((±29.7, ±29.7)), 술래방(±12 m) 문 4개가 대각선 (±9, ±9)(벽 가운데는 막힘, 큰길은 동서남북).

**정한 것(사용자)**: 맵 크기 = 건물 바깥 여유를 지금과 같게 → **반지름 155 m**(지름 310 m). 사이 배치(사분면 꾸미기·상자·로켓·무지개·쿠키 출발·큰길 소품·아치·가장자리 무리·울타리 밖 숲) = **가운데에서 바깥으로 같은 비율(155/80 = 1.94배)로 펼침**, 개수는 그대로.

**설계**
- `CandyForestLayout`: `MapRadius` 155, `BuildingRadius` 116.25(= (±82.2, ±82.2)), 나머지 거리 값은 `Spread`(= 155/80)를 곱한다(꾸미기 원하는 자리, 가장자리 무리 66~74 m, 큰길 소품 줄 17~74 m, 아치 42 m, 표시 자리 범위, 숲 87~109 m). 겹침 검사(빈자리 찾기)는 그대로.
- `CandyForestMapBuilder`: 반지름에 묶인 상수를 `MapRadius`에서 계산 — 배경 비우는 반지름, 흰 땅(지형 고리) 평평한 곳·안쪽 지우기, 바닥판 크기(사각 220 m → 맵을 덮게), 울타리 조각 수(둘레에 비례), 풀밭 타일 범위. 옛 지형 고리(반지름 약 132 m)는 울타리 안에 들어가므로 수평으로 늘려 언덕이 울타리 밖에서 시작하게.
- 술래방 문: 대각선 문 4곳은 막고(모서리 조각 사이를 벽으로), 동서남북 벽 가운데를 문 폭만큼 열어 문(`MonsterRoomDoor`)을 옮긴다. 벽 바깥 가운데 빨간 상자·안쪽 제단은 문 앞을 막지 않는 대각선 쪽으로. 술래방 자동 내보내기(`MonsterRoomGuard`)·통행 검사의 괴물 출발점도 새 문 기준으로.
- 마녀 자리·탈출 관리자 맵 반지름 등 맵 크기를 쓰는 곳 확인·조정.

**단계**
- [x] B1 배치 규칙(`CandyForestLayout`) 확장·재료 건물 (±82.2, ±82.2)
- [x] B2 맵 빌더 반지름 연동(바닥·흰 땅·울타리·타일·배경·숲·마녀)
- [x] B3 술래방 문 12·3·6·9시(벽·문·상자·제단·내보내기·통행 검사 괴물 출발점)
- [x] B4 씬 다시 만들기·통행 검사(몸 5가지)·시험
- [x] B5 Play Mode(문으로 나오기·재료방까지 거리·탈출구)·문서

### 32.1 결과(2026-10-22) — B1~B5

- **B1 배치 규칙** `CandyForestLayout`: `MapRadius` 155, `BuildingRadius` 116.25 → `Building_Q1~Q4` = (±82.2, 0, ±82.2)(앞문은 그대로 맵 가운데를 봄). 나머지 거리는 예전 80 m 맵 기준 값 × `Spread`(1.9375): 사분면 꾸미기·가장자리 무리(괴물집·천막·지팡이 사탕)·아치(81 m)·표시 자리 범위(상자·로켓·무지개·쿠키 출발), 큰길 소품 줄은 울타리 6 m 앞까지(줄 길이가 늘어 소품 44 → 116개), 울타리 밖 숲은 울타리 + 7~29 m. 위치표 232개, 겹침 경고 0.
  - 빌드가 멈춘 원인: 큰길 소품 줄에서 아치 자리를 건너뛸 때 옮긴 자리가 조건 경계와 같아, 아치 거리가 정수가 아니게 되자(42 × 1.9375) 부동소수 오차로 같은 자리를 끝없이 되풀이했다 → 경계보다 0.05 m 더 멀리 옮김.
- **B2 맵 빌더** `CandyForestMapBuilder`(반지름에 묶인 값을 모두 `MapRadius`에서 계산)
  - 바닥판은 400 m 사각, 초록 원판 반지름은 155.6 m.
  - 흰 땅 지형 고리는 수평으로 1.94배 늘려(±256 m) 울타리 둘레 6 m까지 평평하게 깔고(탈출구 앞 13 m), 그 바깥에서 언덕으로 이었다.
  - 울타리: 문 모델 147개, 충돌 조각 233개.
  - 풀밭 타일은 1.4배로 키워 634장(그대로면 약 1,100장이라 무거움).
  - 울타리·숲에 걸리던 먼 배경 나무는 바깥으로 75 m 밀었고, 마녀 자리는 울타리 밖 230 m로 옮겼다.
  - 배경 정리 기준(아주 큰 배경은 남김)을 190 m로 고정했다 — 반지름에 묶여 있어서 처음에 지형 고리까지 지워졌었다.
- **B3 술래방 문 12·3·6·9시**
  - 대각선 모서리 조각 8개와 대각선 문을 없애고 네모 방(벽 바깥 ±12.3 m)으로 바꿨다. 동서남북 벽은 가운데를 문 폭(4 m)만큼 비워 두 조각(10.3 m)으로 나눴고, 문 `MonsterDoor_0~3`(북·동·남·서)은 벽 가운데로 옮겼다.
  - 빨간 상자 4개는 문 앞을 막지 않게 바깥 모서리 대각선(모서리에서 4 m)에, 제단은 안쪽 북서 모서리에 두었다. 용암 타일은 4 × 2장으로 방 안에 맞췄다(예전 3줄은 북·남 벽 밖으로 2 m씩 나왔다).
  - 쿠키 내보내기(`MonsterRoomGuard`)는 그대로 쓴다 — 문 면과 벽 안쪽 면이 같은 네모라 판정이 방 모양과 일치한다. 통행 검사의 괴물 출발점도 네 문 바로 바깥으로 바꿨다.
- **B4 확인**
  - 통행 검사(몸 5가지) **5/5 깨끗**: 주머니 0, 쿠키 전용 덩어리 0, 목표 66곳 모두 쿠키·괴물이 3 m 안까지 닿음, 출발 자리 연결.
  - EditMode 전체 **320/320 통과**. 새 시험 `Request1021Tests.CandyForest_FarBuildingsAndCardinalRoomDoors`(건물 (±82.2, ±82.2), 모서리 조각 없음, 네 문이 12·3·6·9시, 대각선이 벽으로 막힘, 네모 방 안 판정)를 넣었고, 지형 높이 시험은 맵 반지름 기준으로 고쳤다.
- **B5 Play Mode**(`CandyForest` 오프라인, 쿠키)
  - 북문·동문 앞에서 막힘((0, 12.61)·(12.61, 0)). 예전 문 자리였던 북동 모서리도 벽으로 막힘((12.63, 12.63)).
  - 방 안 (0, 4)에 넣으면 0.5초 뒤 북문 앞 (0, 15)로 내보내짐. 서쪽 울타리에서 막힘(반지름 154.2 m).
  - 재료방까지 거리: 북문에서 Q1·Q2 108 m, Q3·Q4 125 m(예전 약 30 m).
  - Console 오류 0(경고는 시험 순간이동에 대한 NetGuard 1건).

![넓힌 캔디숲(위)·네모 술래방과 동서남북 문·북문에서 북서쪽(재료방 방향)을 본 화면](images/r35_candyforest_wide.jpg)


## 33. 2026-10-22 놀이공원 새 모델(자이로드롭·바이킹·맵 오브젝트) Unity로 옮기기 + 받은 바이킹 선체 확인

**요청**: Blender에서 만든 자이로드롭·바이킹·맵 오브젝트를 `Assets/Maps/CursedCandyCarnival/Models/`로 옮긴다. 그리고 받은 바이킹 선체 FBX(`CursedCandyCarnival/바이킹 선체/Meshy_AI_Infernal_Lantern_Long_…`)를 내가 그린 선체 대신 넣을 수 있는지 확인한다.

**단계**
- [x] V1 받은 선체 FBX 분석·바이킹 조립에 끼워 보기(팔·흔들림 여유)
- [x] V2 묶음 3개를 `Models/GyroDrop`·`Models/Viking`·`Models/MapObjects`로 옮기기(FBX·텍스처·재질 값), .blend·스크립트는 `Source~/Rides/`
- [x] V3 가져오기 도구 `Assets/Editor/Maps/CarnivalRideModelsImporter.cs`(재질 만들기·슬롯 다시 잇기·텍스처 설정)
- [x] V4 컴파일·Console·Unity 안 렌더 확인
- [ ] V5 맵 배치·움직임 코드(자이로드롭 오르내림·바이킹 흔들림) — 요청이 오면

### 33.1 결과(2026-10-22)

- **받은 선체**
  - 한 덩어리 메시이고 삼각형 158,264개, 정점 79,066개, UV 1개다. 텍스처는 2048 px 4장(색·노멀·금속·거칠기)이다.
  - 좌석 5줄, 해골 뱃머리, 랜턴 2개가 포함되어 있다. 원본 크기는 1.9 × 0.64 × 1.08이고, 뱃머리는 −X 쪽이다.
  - 길이 14 m로 맞추면(×7.367) 폭 4.69 m, 높이 7.95 m가 된다. 내 선체(14 × 4.4 m)와 거의 같은 비율이다.
- **끼워 보기**(`gyro/viking_meshy.py`)
  - 선체를 180° 돌려 뱃머리를 +X로 했다. 가운데 뱃전을 내 선체와 같은 높이(회전축 아래 9.1 m)에 맞췄다.
  - 팔은 측정한 뱃전(x = ±3 m)에 붙였다. 폭이 0.3 m 넓어 팔 간격은 ±2.65 m, A프레임은 ±3.7 m로 넓혔다.
  - 결과: 팔과 선체·좌석이 겹치는 정점 0개. ±75° 흔들림에서 가장 낮은 점은 바닥 위 2.32 m이고, 프레임과도 닿지 않는다. → **대체 가능.**
  - 주의할 점:
    - 선체 밑에 Meshy가 붙인 받침판이 있다(필요하면 잘라낸다. UV는 그대로).
    - 삼각형이 내 선체 전체의 약 50배다(줄이면 뭉개지므로 줄이지 않았다).
- **옮긴 것**

  | 폴더 | FBX | 재질 | 텍스처 |
  |---|---|---|---|
  | `Models/GyroDrop` | 5개 | 11 | 1024 px 10장 |
  | `Models/Viking` | 5개 | 17 | 13장 |
  | `Models/MapObjects` | 17개 | 25 | 17장 |

  - 각 폴더에 `materials.json`(Blender 재질 값)과 치수 json이 있다. 재질은 `Materials/M_*.mat`(Standard)에 있다.
- **도구** `Tools/TagOfChaos/Maps/Import Carnival Ride Models`
  - 재질 슬롯 185개를 모두 다시 이었다(빠진 재질 0).
  - 텍스처는 원본 크기 그대로, 밉맵, 이방성 8, Trilinear, Repeat로 설정했다.
  - 메시 압축은 끔이고, 인덱스는 자동(32비트 허용)이다.
- **확인**
  - 컴파일 오류 0, Console 오류·경고 0.
  - 미리보기 씬 렌더에서 잘못된 재질 0, 텍스처·발광이 정상이다.

![Unity로 옮긴 자이로드롭·바이킹·맵 오브젝트(미리보기 씬 렌더)](images/r36_ride_models.jpg)
![받은 선체로 바꾼 바이킹(Blender 렌더)](images/r36_viking_meshy.jpg)


## 34. 2026-10-22 바이킹 받은 선체로 교체·숨을 수 있는 텐트·놀이공원 바닥 타일

**요청**
1. 바이킹 선체를 받은 Meshy 선체로 바꾸고, 받침판은 잘라낸다.
2. 텐트를 쿠키와 괴물이 모두 직접 들어가 숨을 수 있게 만든다. 입구는 앞·뒤 하나씩, 문은 찢어진 천막처럼.
3. 놀이공원 바닥 오브젝트를 만든다.
   - 지난번 바닥은 너무 크게 만들어 이질감이 있었다. 이번에는 캔디맵 크기에 맞게 촘촘하게 하고, 텍스처까지 꼼꼼히 입힌다.
   - 참고 그림의 종류: 기본·젖은·돌바닥·하수구 타일과 패턴 조합 4종.

**설계**
- **선체 교체**
  - 받침판(옆 막대 |y| 0.5~0.8 m, 끝 막대, 높이 0.25 m 아래)을 정점으로 잘라낸다. 남는 구멍은 메운다. UV·텍스처는 그대로 둔다.
  - `VK_Ship.fbx` = 팔(원점 = 회전축) + 자식 `VK_ShipHull`.
  - 선체 재질은 2048 px 색·노멀·금속+매끄러움 합본으로 만든다.
- **텐트(MO_Tent, 숨을 곳)**
  - 크기는 몸 크기를 재서 정했다.
    - 쿠키: 캡슐 지름 0.92 m·높이 2 m, 몸 메시 폭 1.88 m.
    - 괴물: 캡슐 지름 0.63 m·높이 1.1 m(겉모습은 6.5 m라 지붕을 뚫고 보일 수 있다).
  - 둥근 텐트: 반지름 4.2 m, 벽 3.2 m, 꼭대기 7 m.
  - 입구: 앞·뒤 문 폭 2.8 m·높이 2.9 m.
  - 문: 찢어진 천(아래가 들쭉날쭉, 구멍, 한쪽은 묶어 젖힘). 천에는 충돌체를 넣지 않아 지나갈 수 있다.
  - 숨을 곳 규칙은 기존 V4 텐트 규칙을 그대로 따른다.
    - `COL_*` → BoxCollider(벽 조각).
    - `Light_Inside`·`Light_Exit_*` → 빛.
    - `Zone_*` → `IndoorZone`(실내 소리).
  - 프리팹은 `TwistedPropBuilder.AddColliders`·`AddShelterParts`를 다시 쓰는 도구로 만든다.
- **바닥 타일**
  - 2 m 정사각 모듈(판석 1 m, 조약돌 0.3~0.4 m)로 만든다. 패턴 4종은 4 m(2×2 모듈)이다.
  - 평평한 판 + 2048 px 색·노멀·매끄러움 텍스처를 쓴다. 이음새는 줄눈 위에 오게 해 이어 붙여도 끊기지 않는다.
  - 종류:
    - `FL_Basic`·`FL_Wet`(물웅덩이 반짝임)·`FL_Cobble`·`FL_Sewer`(쇠 맨홀).
    - 패턴: `FL_PatternCompass`·`FL_PatternWheel`·`FL_PatternDiamond`·`FL_PatternFlower`.

**단계**
- [x] VH1 바이킹 선체 교체(받침판 제거)·Unity 반영
- [x] VH2 숨을 수 있는 텐트(앞뒤 찢어진 천막 문·충돌·빛·실내 소리)·프리팹
- [x] VH4 바닥 타일 8종(Blender·텍스처·FBX)·Unity 반영
- [x] VH3 컴파일·Console·Unity 렌더·Play Mode(텐트 출입: 쿠키·괴물)·문서

### 34.1 결과(2026-10-22) — VH1~VH4

- **VH1 바이킹 선체 교체**
  - 받침판(정점 2,318개)을 잘라냈고, 구멍 2곳을 메웠다. UV·텍스처는 그대로다.
  - `VK_Ship.fbx` = 팔(원점 = 회전축 14.7 m) + 자식 `VK_ShipHull`(정점 88,318개, 32비트 인덱스).
  - 선체 폭이 4.69 m라 팔 간격을 ±2.65 m, A프레임을 ±3.7 m로 넓혔다. 팔·선체 겹침 0, ±75° 흔들림에서 바닥과 2.32 m 떨어진다.
  - 선체 재질 `M_VK_ShipHull`: 색·노멀·금속+매끄러움, 2048 px.
  - 더는 안 쓰는 옛 선체 텍스처 5장·재질 7개를 지웠다.
  - 제작 스크립트 `viking_build.py`는 받은 선체 판으로 바꿨다(옛 판은 `viking_build_drawnhull.py.bak`).
- **VH2 숨을 수 있는 텐트**(`MO_Tent`)
  - 크기: 반지름 4.2 m, 벽 3.2 m, 앞·뒤 문 폭 2.8 m·높이 2.9 m.
  - 문: 찢어진 천막(양쪽을 밧줄 고리로 묶어 젖힘, 들쭉날쭉한 끝단, 구멍, 문틀 위 너덜 조각). 천에는 충돌체가 없다.
  - 안쪽 양옆에 상자·통을 두어 뒤에 숨을 수 있다. 문 사이 통로는 비웠다.
  - 프리팹 `Assets/04. Prefabs/Carnival/MO_Tent.prefab`(`CarnivalRideModelsImporter.BuildShelterPrefabs`, V4 숨을 곳 규칙)
    - 벽 BoxCollider 14 + 상자·통 2
    - 빛: `Light_Inside`, `Light_Exit_Front`·`Light_Exit_Back`
    - `IndoorZone`: 가운데는 실내, 6 m 밖은 실외
  - 문은 Unity ±Z 방향이다.
- **VH4 바닥 타일 8종**(`Models/Floor`)
  - 종류: `FL_Basic`·`FL_Wet`·`FL_Cobble`·`FL_Sewer`(2 m), `FL_PatternCompass`·`FL_PatternWheel`·`FL_PatternDiamond`·`FL_PatternFlower`(4 m).
  - 판석 줄 0.5 m, 조약돌 약 0.29 m, 텍스처 1 m당 1024 px(2048·4096 px)이다. 색·노멀(OpenGL)·금속+매끄러움 맵이 있다.
  - 모든 테두리가 줄눈이라 어떤 타일끼리 붙여도 이음새가 맞는다.
  - 젖은 타일은 전체가 젖어 반짝이고, 줄눈·움푹한 곳에 물이 고여 있다.
  - 생성기: `make_floor.py`·`floor_build.py`(`Source~/Rides/`).
- **가져오기 도구** `CarnivalRideModelsImporter`
  - 묶음에 `Floor`를 더했고, 텍스처 최대 크기를 4096으로 올렸다.
  - 숨을 곳 프리팹 만들기를 넣었다(`Import Carnival Ride Models` 메뉴 한 번에 처리).
- **VH3 확인**
  - 컴파일 오류 0, Console 오류·경고 0.
  - 파일 91개 크기 일치. 업로드 목록 마지막 줄이 빠진 것을 찾아 다시 올렸다.
  - 재질 연결: Viking 5·MapObjects 17·Floor 8 FBX 모두 빠진 재질 0.
  - Unity 렌더: 텐트 앞문·실내, 바닥, 바이킹.
  - **Play Mode**(빈 시험 씬, CharacterController)
    - 쿠키(r 0.46·h 2)·괴물(r 0.31·h 1.1) 모두 앞문→뒷문, 뒷문→앞문 끝까지 통과했다. 멈춘 걸음 0, 지나는 동안 실내 판정 됨.
    - 옆으로 오면 벽에서 멈춘다(쿠키 4.77 m, 괴물 4.62 m = 벽 + 몸 반지름).
    - 쿠키 팔 MeshCollider 크기(1.88 × 1.97 × 0.36) 상자도 두 문을 막힘 없이 지난다.
    - 시험 뒤 원래 씬(`Test_CursedCandyCarnival`)을 다시 열었다.
- **남은 것**
  - 괴물 겉모습(6.5 m)은 텐트 지붕 밖으로 보일 수 있다.
  - 맵 배치(텐트·바닥·바이킹)와 움직임 코드는 요청이 오면 한다.

![Unity 안 렌더: 전체·텐트 앞문·실내·바닥·바이킹](images/r37_unity_tent_floor_viking.jpg)
![텐트(Blender)](images/r37_tent.jpg)
![바닥 타일 8종](images/r37_floor_tiles.jpg)
![바닥 광장 예시·눈높이](images/r37_floor.jpg)
![바이킹(받은 선체)](images/r37_viking.jpg)


## 35. 2026-10-22 놀이공원 재료 건물 4종 — 입구 뚫기·크기·텍스처

**요청**
- 받은 재료 건물 FBX 4개를 캔디숲 재료 건물처럼 드나들 수 있게 만든다: 레드버튼(CONTROL), 배터리(BATTERY), 수리도구(REPAIR), 안전벨트(SAFETY BELT).
- 동그라미 친 부분(패널·문·가게 카운터·좌석)의 공간을 없앤다.
- 캔디숲 재료 건물 크기로 늘렸을 때 괜찮은지 판단해 Blender로 다시 만든다.
- 크게 했을 때 텍스처가 깨지면 다시 입힌다.

**측정**

| 기준 | 크기 |
|---|---|
| 캔디숲 재료 건물(CF_Bld_Q1~Q4) | 바닥 약 22 × 22 m, 높이 21~25 m |
| 캔디숲 앞·뒤 문 | 6.6 × 7.6 m |
| 캔디숲 방 | 약 16 × 17 m |
| 캔디숲 방 최소 반지름 | 6.8 m (받침대 둘레를 괴물이 도는 넓이) |

받은 건물은 Meshy 한 덩어리 메시(삼각형 45~70만 개)이고, 텍스처는 2048 px 한 장이다.

| 가로 22 m로 맞춤 | 깊이 | 높이 | 동그라미 부분(폭 × 높이) |
|---|---|---|---|
| CONTROL | 15.4 m | 13.0 m | 7.8 × 4.4 m (차양 아래) |
| BATTERY | 20.6 m | 15.9 m | 문 3.5 × 5.3 m |
| REPAIR | 14.9 m | 12.8 m | 8.2 × 4.0 m (차양 아래) |
| SAFETY BELT | 18.6 m | 15.9 m | 8.2 × 4.2 m (차양 아래) |

- CONTROL 안쪽 빈 공간은 약 13 × 6 m(천장 5.5 m)이다.

**판단**

*캔디숲 가로(22 m)로만 늘리면 안 맞는다.*
- 높이가 13~16 m로 캔디숲(21~25 m)보다 낮다.
- 입구 높이가 4~5 m라 괴물 문(7.6 m, 괴물 겉모습 6.5 m)에 모자란다.
- 방이 좁아 받침대 둘레를 돌 수 없다.

*캔디숲 높이에 맞추려고 1.5배(가로 33 m)로 늘린다.*
- 높이 19~24 m로 캔디숲과 같아진다.
- 입구 높이 6~8 m, 방은 약 19 × 9 m 이상이 된다.

*텍스처는 다시 입혀야 한다.*
- 2048 px 한 장이 건물 전체(겉넓이 약 6,000 m²)를 덮는다. 33 m 크기에서 약 21 px/m이다.
- 지금까지 만든 소품은 512~1024 px/m이라, 그대로 쓰면 가까이서 크게 뭉개진다.

**설계**
- 입구
  - 앞: 동그라미 부분을 차양·간판 아래까지 잘라낸다. 그 폭 안의 계단·난간·카운터도 없앤다.
  - 뒤: 같은 방식으로 뒤쪽 가운데를 뚫는다(캔디숲처럼 앞·뒤로 드나듦).
- 방
  - 방 바닥이 땅(0 m)에 오게 건물을 내린다.
  - 안쪽 빈 공간을 재서 그 안쪽에 새 방을 만든다: 벽(나무)·허리 판(보라 금속)·평평한 천막 천장·바닥 타일(`FL_Basic`).
  - 문 통로 양옆과 위에 보라 기둥·금 테두리를 두어 잘린 가장자리를 가린다.
- 받침대(넣는 곳): 문과 문 사이 길을 막지 않게 넓은 쪽 옆에 둔다. 재료별 장식을 올린다.
  - 레드버튼: 빨간 큰 버튼
  - 배터리: 번개 충전기
  - 수리도구: 모루와 렌치
  - 안전벨트: 좌석 버클
- 텍스처
  - 원래 그림을 살리려고, 색 텍스처를 4096으로 키우고 선명하게 한다.
  - 세계 크기 세부 결 층(두 번째 UV, 0.75 m 반복, 1024 px)을 곱하고 노멀을 더해 가까이서도 표면이 살아 있게 한다. Unity Standard의 Detail Albedo/Normal, UV2로 연결한다.
  - 새로 만든 방·문틀·받침대는 1024 px 세계 크기 타일 텍스처를 쓴다.
  - 겉 메시는 줄이지 않는다(충돌용 사본만 8,000면).
- 내보내기: `CUR_Bld_<재료>.fbx`, 캔디숲과 같은 형식의 json을 함께 낸다(문·방·받침대·바깥 반지름).
  - 파일 속 물체: Exterior, Interior, COL_Exterior, Repair_Point

**단계**
- [x] MB1 받은 FBX 4개·캔디숲 건물 크기 측정·판단
- [x] MB2 4개 건물 뚫기·방·받침대·텍스처(Blender), 건물마다 완성 사진 먼저 보이기
- [x] MB3 문서·결과

### 35.1 결과(2026-10-22) — MB1~MB2

모두 받은 모델을 1.5배(가로 33 m)로 키웠고, 방 바닥 = 땅(0 m)이다.

| 건물 | 크기(가로×깊이×높이) | 앞문(폭×높이) | 뒷문 | 방 | 천장(가운데 / 벽 쪽) | 겉 삼각형 |
|---|---|---|---|---|---|---|
| 레드버튼 `CUR_Bld_RedButton` | 33 × 23.1 × 19.5 m | 11.7 × 5.7 m | 9.0 × 6.3 m | 21.4 × 7.9 m | 7.7 / 5.3 m | 43만 |
| 배터리 `CUR_Bld_Battery` | 33 × 30.8 × 23.9 m | 7.8 × 5.0 m | 7.2 × 7.6 m | 14.5 × 15.3 m | 13.4 / 5.3 m | 42만 |
| 수리도구 `CUR_Bld_RepairKit` | 33 × 22.3 × 19.3 m | 12.3 × 4.3 m | 9.0 × 4.7 m | 21.9 × 6.9 m | 6.0 / 5.3 m | 29만 |
| 안전벨트 `CUR_Bld_SafetyBelt` | 33 × 26.8 × 23.8 m | 12.3 × 4.7 m | 9.0 × 5.6 m | 15.6 × 11.4 m | 8.0 / 5.3 m | 54만 |

- **잘라낸 것**
  - 동그라미 부분: CONTROL 패널, BATTERY 문, REPAIR 가게 카운터·작업대, SAFETY BELT 좌석.
  - 그 폭 안의 계단·난간도 없앴다. 차양·간판은 남겼다.
  - 수리도구·안전벨트는 안이 물건으로 차 있어서 방 상자를 직접 정하고, 그 안의 원래 메시를 모두 지웠다.
- **방**
  - 안쪽 빈 공간을 걷는 높이(0.6~5.4 m)에서 재서 그 벽을 따라 만들었다(180방향).
  - 천장은 지붕 아래면을 따라 만들었다(천막·박공 지붕은 가운데가 높다).
  - 벽: 나무. 허리: 보라 금속. 천장: 줄무늬 천. 바닥: `FL_Basic` 타일. 문 통로: 보라 기둥·금 테두리·작은 빛 구슬.
- **받침대**(넣는 곳): 문과 문 사이 길을 막지 않게 넓은 쪽 옆에 두었다. 반지름 1.25 m, 높이 2.6 m.
  - 레드버튼: 빨간 큰 버튼
  - 배터리: 파란 빛 충전 셀·번개
  - 수리도구: 모루·렌치
  - 안전벨트: 좌석 등받이·버클
- **텍스처**
  - 원래 색 텍스처를 4096으로 키웠다(중간값 필터 + 강한 언샤프 = 가장자리 보존).
  - 세계 크기 세부 결 층(두 번째 UV `UVDetail`, 0.75 m 반복, 1024 px → 약 1,365 px/m)을 곱하고 결 범프를 더했다.
  - 원래 그림의 해상도 한계(33 m에서 21 → 42 px/m)는 남는다. 아주 가까이서는 색 경계가 부드럽지만, 표면은 결이 살아 있다.
- **파일**: `scratchpad/deliver/MaterialBuildings/`
  - 건물마다 `CUR_Bld_*.fbx`와 json(캔디숲 형식: 문·방·받침대·바깥 반지름·문 2개)이 있다.
  - FBX 속 물체: Exterior, Interior, COL_Exterior(충돌용 8,000면), Repair_Point
  - Textures(건물별 4096 색 / 노멀 / 금속+매끄러움, 공용 Detail 2장)
  - 스크립트: `mb_build.py`·`mb_tex.py`
- **남은 것**
  - 문 높이 4.3~7.6 m는 차양·간판 높이(동그라미 부분의 위 끝)로 정해진다. 캔디숲 괴물 문 7.6 m보다 낮은 곳은 괴물 겉모습(6.5 m)이 지나갈 때 차양에 닿아 보일 수 있다. 쿠키·괴물 충돌체(2 m·1.1 m)는 모두 지나간다.
  - Unity 반영(재질 Detail 맵 연결·충돌·받침대 자리)은 요청이 오면 한다.

![재료 건물 4종 정면·실내](images/r38_material_buildings.jpg)

### 35.2 괴물 출입 확인(2026-10-22, Play Mode)

- **방법**
  - 건물마다 충돌 메시만 내보냈다: `COL_Exterior` + `Interior`(벽·문틀·받침대) + `Repair_Point`.
  - 임시 폴더(`Assets/__MBColTest`)에 넣고 빈 씬에서 MeshCollider로 세웠다.
  - 실제 괴물과 같은 Rigidbody 캡슐을 썼다: 괴물 r 0.314·h 1.1, 쿠키 r 0.46·h 2.
  - 앞·뒤에서 1 m 간격(x −10~10)으로 5 m/s로 걸어 방 한가운데까지 닿는지, 받침대까지 다가가는지 봤다.
  - 쿠키 팔 크기 상자(1.88 × 1.97 × 0.36 m)는 BoxCast로 따로 확인했다.
- **결과**: 괴물·쿠키 모두 네 건물 앞·뒤로 들어와 방 가운데까지 간다.
  - 괴물이 지나간 폭:

    | 건물 | 앞 | 뒤 |
    |---|---|---|
    | 레드버튼 | x −4~3 | x −5~3 |
    | 배터리 | x −2~3 | x −2~3 |
    | 수리도구 | x −4~5 | x −4~3 |
    | 안전벨트 | x −2~5 | x −2~4 |

  - 쿠키 팔 상자도 모든 문을 지난다(가장 좁은 배터리 앞뒤 2칸).
  - 받침대: 괴물은 넣는 곳에서 1.85~1.90 m, 쿠키는 1.75~1.80 m까지 간다(받침대 반지름 1.25 m — 바로 옆까지 닿음).
- **남는 점**: 문 높이가 괴물 겉모습(6.5 m)보다 낮은 곳은 지나갈 때 차양·간판에 겉모습이 걸쳐 보인다. 충돌은 없다.
  - 레드버튼 앞 5.7 m, 배터리 앞 5.0 m, 수리도구 4.3 / 4.7 m, 안전벨트 4.7 / 5.6 m
- 시험 뒤 임시 폴더를 지웠고 원래 씬을 다시 열었다. Console 오류 0.

### 35.3 1.7배·문 높이·괴물 카메라 근접 클립(2026-10-22)

**요청**
- 괴물 시점이 얼굴에서 보는 1인칭이라, 천장·문틀과 섞여 이상하게 보일 수 있다 → 1.7배로 키운다.
- 괴물 카메라 근접 클립을 0.1로 바꾼다.

**근거**
- 괴물 눈(EyeSocket) 3.27 m, 시야각 60°, 위로 최대 70°, 겉모습은 땅 위 약 5.5 m.
- 1.5배일 때 문틀은 눈 위 1.1~1.7 m(수리도구 4.3 m)였다 → 문을 지날 때 화면 위가 차양으로 가득 찼다.

**결과**

| 건물 | 크기(가로×깊이×높이) | 앞문(폭×높이) | 뒷문 | 방 | 천장(가운데 / 벽 쪽) |
|---|---|---|---|---|---|
| 레드버튼 | 37.4 × 26.2 × 22.1 m | 13.3 × 6.5 m | 10.2 × 7.2 m | 24.3 × 9.0 m | 8.7 / 6.0 m |
| 배터리 | 37.4 × 34.9 × 27.0 m | 8.8 × 8.8 m | 8.2 × 8.6 m | 16.4 × 17.4 m | 15.2 / 6.0 m |
| 수리도구 | 37.4 × 25.3 × 21.8 m | 13.9 × 5.8 m | 10.2 × 6.2 m | 24.8 × 7.8 m | 6.8 / 6.0 m |
| 안전벨트 | 37.4 × 30.4 × 27.0 m | 13.9 × 6.9 m | 10.2 × 6.3 m | 17.7 × 12.9 m | 9.0 / 6.0 m |

- **문 높이 계산을 고쳤다.**
  - 원래는 벽 쪽 천장 계산이 문 위를 깎았다. 이제 문은 차양·간판 높이까지 열린다(방 가운데 천장 −0.6 m 안).
  - 문 위 천장은 문 높이 + 0.6 m까지 올렸다.
  - 문 뒤 1.5 m 안에 매달린 원래 메시도 지웠다.
- **수리도구**: 앞 차양 끝 술 장식 0.5 m를 정리해 앞문이 5.8 m가 됐다.
- 모든 문틀이 괴물 눈보다 2.5 m 이상 높다(수리도구 앞 2.5 m, 나머지 3 m 이상). 수리도구 앞문(5.8 m)을 빼면 괴물 겉모습(5.5 m)도 걸리지 않는다.
- **괴물 출입 Play Mode 재확인**(§35.2와 같은 방법): 괴물·쿠키 모두 네 건물 앞·뒤로 방 가운데까지 들어간다. 받침대 옆 1.8~1.9 m까지 간다. 쿠키 팔 상자도 모든 문을 지난다.
- 시험용 임시 폴더는 지웠고 원래 씬을 다시 열었다.
- **근접 클립**: `MonsterFirstPersonCamera`
  - 1인칭이 켜지면 카메라 `nearClipPlane`을 0.1(`nearClip` 필드)로 바꾸고, 꺼지면(3인칭 `Camera_Ctrl`) 원래 값으로 되돌린다.
  - Play Mode 확인: 처음 0.3 → 1인칭 0.1 → 3인칭 0.3 → 1인칭 0.1. Console 오류 0.
- 가로가 캔디숲 건물(22 m)보다 커서, 맵 배치 때 건물 자리를 넓게 잡아야 한다.

![재료 건물 1.7배 — 정면·앞문·실내](images/r39_material_buildings_17.jpg)

## 36. 2026-10-22 저주받은 놀이공원 실제 맵 — Unity 옮기기·배치·꾸미기

**요청**
- 만든 오브젝트를 예시 스크린샷대로 배치한다(가운데 술래방, 십자 큰길, 사분면 재료 건물, 가장자리 놀이기구).
  - 좌상 Q1 안전벨트, 우상 Q2 배터리, 좌하 Q3 수리, 우하 Q4 컨트롤(빨간 버튼).
- 맵 타일은 사분면마다 바닥 예시처럼 섞어 깐다.
- 사분면마다 쿠키가 숨을 수 있는 오브젝트(텐트)를 4개씩 둔다.
- 맵 크기를 캔디숲처럼 늘린다(반지름 155 m).
- 바이킹이 자연스럽게 흔들리고 자연스러운 효과음이 난다.
- 괴물이 쿠키를 잡을 수 없는 자리가 없어야 한다. 괴물·쿠키가 못 지나가는 공간이 없어야 한다.
- 재료 건물 방 안에 재료를 끼우는 오브젝트를 캔디숲처럼 자연스럽게 FBX로 만들어 둔다.
- 배치 미리보기(Blender)를 확인받은 뒤 꾸미기까지 이어서 한다.

**배치 미리보기(확인받음)**
- 재료 건물: 반지름 100 m, 사분면 가운데 방향, 정문이 술래방을 본다.
- 텐트: 사분면마다 4개(반지름 38·42·66·70 m).
- 놀이기구(가장자리): 바이킹 북(Q1 뒤), 회전목마 동(Q2 아래), 롤러코스터 서(Q3 위), 자이로드롭 남(Q4 아래).
- 반지름 80 m 둥근 산책길, 사분면 분수 광장, 노점·벤치·가로등·상자.

![배치 미리보기 — 놀이기구 4개](images/r40_carnival_layout_preview.jpg)

**설계**
- 재료와 건물: 지금 레시피는 재료 4종을 판마다 섞어 건물에 준다. 놀이공원 건물은 간판이 재료를 말하므로 레시피에 "건물 재료 고정" 값을 두고 Q1 안전벨트·Q2 배터리·Q3 수리 도구·Q4 빨간 버튼으로 고정한다(다른 맵은 그대로 섞음).
- 꽂는 오브젝트: 받침대 앞(방 가운데 쪽) 손 높이 받침. 재료가 놓이는 자리(Repair_Point + 0.2 m)에 맞춘 홈이 있고, 홈 안쪽 판(`Socket_`)이 쿠키에게만 재료 색으로 빛난다(QuadrantBuilding 규칙 그대로).
- 바이킹 움직임: 방장 시계(PhotonNetwork.Time)로 모든 화면이 같은 각도를 계산한다(롤러코스터와 같은 방식, 네트워크 메시지 없음). 출발 → 점점 커짐 → 최대 흔들림 → 줄어듦 → 쉼을 되풀이하는 진자 운동. 소리는 끝에서 나무 삐걱임, 아래를 지날 때 바람, 축 쇠 소리, 승객 비명.
- 놀이기구는 몸이 들어갈 수 없는 장애물로 둘러싼다(받침·레일 밑 틈이 숨는 곳이 되지 않게).
- 통행 검사: 캔디숲 `MapPassabilityCheck`(몸 크기 5가지)로 쿠키·괴물 모두 막힌 공간 0, 목표(상자·수리 자리·탈출구·로켓·무지개·스폰·텐트 안) 모두 닿음.

**단계**
- [x] CM1 꽂는 오브젝트 FBX 4종(Blender) — 완성 사진 먼저 보이기
- [x] CM2 꾸미기 소품 추가(Blender) — 완성 사진 먼저 보이기
- [x] CM3 Unity 반영: 재료 건물·꽂는 오브젝트·꾸미기 소품 텍스처·재질·프리팹(충돌)
- [x] CM4 레시피 건물 재료 고정 + 시험
- [x] CM5 바이킹 흔들림 + 효과음 + 시험
- [x] CM6 실제 맵 씬 `CursedCandyCarnival` 만들기(배치·바닥·텐트·놀이기구·탈출구·울타리·표시·조명·빌드 설정)
- [x] CM7 통행·잡기 검사와 수정
- [x] CM8 컴파일·Console·EditMode 시험·Play Mode 확인·사진·문서

### 36.1 결과(2026-10-22) — CM1~CM8

**새 씬** `Assets/Scenes/Maps/CursedCandyCarnival.unity`
- 빌드 설정과 판마다 고르는 맵 목록(`GameSettings.gameMapScenes`)에서 `Test_CursedCandyCarnival`을 대신한다. 테스트 씬은 빌드에서 꺼 두었다.
- `SceneNames.RealMapScenes`에 넣었다.
- 다시 만들기: `Tools/TagOfChaos/Maps/Build Carnival Map Prefabs` → `Build Cursed Candy Carnival Map Scene` → `Check Cursed Candy Carnival Passability`

| 항목 | 내용 |
|---|---|
| 크기 | 반지름 155 m(캔디숲과 같음), 둥근 울타리, 탈출구 4(동서남북), 울타리 밖 소나무 숲 84그루 |
| 가운데 | 둥근 술래방(`MO_MonsterRoom`), 문 4(12·3·6·9시, 괴물만 지나감), 술래방 지킴이 안쪽 8 m |
| 재료 건물 | 반지름 100 m, 정문이 가운데: Q1 안전벨트 · Q2 배터리 · Q3 수리 도구 · Q4 빨간 버튼 |
| 숨을 곳 | 사분면마다 텐트 4 = 16 |
| 놀이기구 | 바이킹(북, 흔들림·소리) · 회전목마(동) · 롤러코스터(서, 트랙 둘레 울타리) · 자이로드롭(남), 계단이 맵 안쪽 |
| 꾸미기 | 사분면 분수 광장(분수·벤치 3·가로등 2·화단 2), 노점 4, 매표소 2, 흩어 놓은 소품, 큰길 양옆 가로등·깃발 줄, 둥근 산책길 가로등, 이정표 4 — 모두 272개 |
| 바닥 | 큰길·산책길·탈출구 받침 = 기본 타일. Q1 조약돌+기본·나침반 무늬, Q2 기본+젖은 바닥·바퀴 무늬, Q3 조약돌+젖은 바닥+하수구·다이아 무늬, Q4 기본+조약돌·꽃 무늬. 18,473장, 32 m 조각 289개 |
| 표시 | 상자 40 · 로켓 6 · 무지개 8 · 쿠키 스폰 4 |
| 조명 | 점광원 63(큰길 가로등 둘에 하나, 광장·산책길 가로등, 놀이기구), 건물·텐트 안 빛은 프리팹 |

![실제 맵 — 위에서](images/r41_overview.jpg)
![실제 맵 — 비스듬히](images/r41_persp.jpg)
![사분면 재료 건물](images/r41_quadrants.jpg)
![놀이기구·탈출구·술래방](images/r41_rides_exit_room.jpg)

**CM1 재료 꽂는 오브젝트**
- `CUR_Socket_SafetyBelt`·`_Battery`·`_RepairKit`·`_RedButton`(Blender `decor_build.py`): 좌석 받침·충전대·작업대·조종대.
- 홈 판 `Socket_<재료>`를 QuadrantBuilding이 쿠키에게만 재료 색으로 칠한다.
- 받침대 앞, 방 가운데 쪽에 둔다. 수리 자리(`Repair_Point`)는 홈 위 1.3 m이고, 재료는 홈 위(1.5 m)에 놓인다.

![재료를 꽂은 모습(시험용으로 재료를 올려 찍음)](images/r41_sockets.jpg)

**CM2 꾸미기 소품**: 깃발 줄 `MO_Bunting`, 꽃 화단 `MO_Planter`, 이정표 `MO_Signpost`, 풍선 수레 `MO_BalloonCart`, 매표소 `MO_TicketBooth`.

**CM3 Unity 반영**
- **재료 건물** `Models/MaterialBuildings/`
  - FBX 4, 4K 텍스처, 재질 17. 겉 재질에 세부 결 층(UV2 Detail Albedo ×2·Detail Normal)을 넣었다 → `CarnivalRideModelsImporter`에 `detail`·`detailNormal`을 추가.
- **프리팹** `CarnivalMapAssets` → `Assets/04. Prefabs/Carnival/`: 재료 건물 4, 소품 14, `CUR_Viking`, `CUR_GyroDrop`.
- **건물 충돌**: 받은 모델의 바깥 메시 충돌은 쓰지 않는다. 계단·통·차양을 타고 올라 건물 속 빈 곳이나 지붕에 숨을 수 있었다(통행 검사).
  - 대신 0.5 m 격자로 건물 자리를 높이 9 m 상자로 채운다. 방 바닥과 앞·뒤 문 통로만 비운다.
  - 2.5 m보다 좁은 틈은 막는다. 좁은 방(수리 도구·빨간 버튼)은 받침대 뒤 막다른 곳도 막는다.
- **받침판 제거**: 받은 모델의 땅 높이 받침판(연보라 맨바닥으로 타일을 덮었다)을 뺀 메시 사본을 `Generated/`에 둔다.
- **받침대 x 부호**: json 받침대 x가 Blender 축 그대로여서(Unity x = −x) 꽂는 곳이 반대편에 놓였다. 방 단면을 재어 고쳤다.

**CM4 재료 고정**
- `EscapeRecipeSO.fixedBuildingOrder` 추가. 켜면 섞지 않고 `buildingMaterials` 순서대로 Building_Q1~Q4에 준다.
- 놀이공원 레시피 = 안전벨트·배터리·수리 도구·빨간 버튼. 다른 맵은 그대로 섞는다.

**CM5 바이킹**
- `VikingRide`: 롤러코스터와 같은 공통 시계(`CoasterRide.NetworkTime`)라 모든 화면에서 각도가 같다(네트워크 메시지 없음).
- 쉼 8초 → 점점 커짐 14초 → 최대 70° 18초 → 줄어듦 14초. 흔들림 주기 6.2초(팔 9.5 m 진자).
- 소리(합성, `SFX/Device/`):

  | 소리 | 나는 때 |
  |---|---|
  | `VikingBell` | 출발 종 |
  | `VikingHum` | 움직이는 동안 반복, 진폭에 따라 크기 |
  | `VikingCreak` ×3 | 끝에서 나무·쇠 삐걱 |
  | `VikingWhoosh` | 아래를 지날 때 바람 |

**CM7 통행·잡기 검사** `MapPassabilityCheck`, 몸 크기 5가지
- **5/5 CLEAN**: 갇힌 빈터 0, 괴물이 2.5 m 안으로 못 오는 쿠키 자리 0(3 m² 이상 무리 기준), 목표 66곳(상자·수리 자리·탈출구·로켓·무지개·스폰·텐트 안) 모두 쿠키·괴물이 닿음.
- 텐트 문(2.8 m)은 격자 괴물(지름 3.6 m)보다 좁다. 그래서 실제 괴물이 지나가는 것을 확인하고(§34.1), 괴물 출발점을 텐트 안에 더했다.

![통행 지도(초록 = 쿠키·괴물 모두)](images/r41_passability.png)

**바닥 깜빡임(Z-fighting) 수정**(Play Mode에서 발견)
- 원인: 바닥 타일(0.02 m)과 재료 건물 방 바닥(0.02~0.05 m)이 같은 높이였다.
- 고침:
  - 타일을 0.06 m로 올렸다. 방 바닥이 다 덮는 칸은 타일을 깔지 않는다.
  - 바닥 근처의 다른 평면(텐트 0.05·꽂는 곳 0.07·술래방 0.04·노점 0.07~0.10 m)과 1 cm 넘게 떨어진 것을 씬 전체에서 확인했다.
  - 타일을 맵 한 덩어리에서 32 m 조각으로 나눴다. 물체당 점광원 수 제한 때문에 가로등·방 빛이 바닥에 닿지 않던 것도 같이 고쳤다.

**CM8 시험**
- 컴파일 오류 0, EditMode 325/325 통과. 새 `CarnivalMapTests` 5개: 바이킹 각도·재료 고정·건물 프리팹·씬 배치·소리.
- Play Mode(오프라인 방):
  - 재료: Q1 Seatbelt·Q2 Battery·Q3 Toolbox·Q4 RedButton.
  - 바이킹: 흔들림(±70°, 쉼 0°)과 소리(Hum·Bell·Creak·Whoosh).
  - 걷기: 실제 쿠키·괴물이 네 건물 꽂는 곳(쿠키 1.1~1.7 m), 텐트 4곳 안, 탈출구까지 간다.
  - 술래방 안에 넣은 쿠키는 문 밖(15 m)으로 나온다.
  - Console: 시험용 순간이동 때문에 나온 `[NetGuard]` 경고만 있고 오류는 0.

**남은 것**
- 대관람차 모델은 없다(예시 스크린샷에는 있음).
- 두 사람 이상 멀티에서 바이킹 각도·소리가 화면끼리 같은지 확인.

## 37. 2026-10-22 놀이공원 탈출구가 잘 보이게·맵 밝게(가로등 늘리기)·술래방

> "지금 보면 탈출구가 열렸을 때 멀리서 잘 안보여. 선명하게 출입구가 어디인지에 대해 잘 보여야 되고, 또한 너무 어두워. MO_StreetLamp가 곳곳에 깔려서 Light가 지금보다 더 나오도록 해줘. 술래방도 마찬가지야."

**지금 상태**(게임 화면 그대로 후처리 포함해 찍음)
- 가로등 빛: 12 m·세기 1.6, 큰길 가로등은 둘에 하나만 → 바닥에 빛 웅덩이가 거의 안 보인다.
- 열린 탈출구: 문이 내려가고 투시 테두리만 생긴다. 안개(0.02) 때문에 맵 반대쪽에서는 보이지 않는다.
- 술래방: 둘레 가로등이 없고 안쪽 빛도 없다.

**고칠 것**
- 열린 탈출구 표시(`ExitOpenLook_<방향>`, 열리면 EscapeGate가 켠다)
  - 하늘까지 닿는 초록 빛기둥: 새 셰이더 `TagOfChaos/Beacon` — 더하기 섞기, 안개 영향 없음, 위로 갈수록 옅어짐.
  - 문틀 안쪽 초록 빛 띠.
  - 바닥 빛 원.
  - 강한 초록 점광원.
- 닫혀 있어도 자리를 알 수 있게 탈출구 안쪽 양옆에 가로등 2개씩.
- 가로등 늘리기:
  - 모든 가로등에 빛을 단다(세기·거리 올림).
  - 둥근 산책길 안쪽 줄을 더한다.
  - 사분면에 흩어 놓는 가로등을 늘린다.
  - 재료 건물 앞 양옆에도 가로등을 둔다.
- 술래방:
  - 둘레 가로등 8개.
  - 안쪽 빛.
  - 문마다 붉은 문 빛 — 문이 어디인지 보이게.
- 전체 밝기: 이 씬만 주변광을 조금 올리고 안개를 조금 옅게 한다. 분위기(밤·안개)는 유지한다.
- 새 가로등은 충돌체가 있으므로 통행 검사를 다시 한다.

**단계**
- [x] L1 Beacon 셰이더·열린 탈출구 표시(`ExitOpenLook_`)·탈출구 옆 가로등
- [x] L2 가로등 늘리기·모든 가로등 빛 세기 올림·주변광/안개 조정
- [x] L3 술래방 둘레 가로등·안쪽 빛·문 빛
- [x] L4 씬 다시 만들기·통행 검사·컴파일·Console·EditMode 시험·Play Mode(탈출구 열기)·사진·문서

### 37.1 결과(2026-10-23) — L1~L4

사진은 모두 게임 카메라(색보정·빛 번짐 후처리 포함)로 찍었다. Play Mode에서 방장이 동·남 탈출구를 연 상태다.

| 항목 | 전 | 후 |
|---|---|---|
| 가로등 | 큰길 가로등 둘에 하나만 빛 | **131개 모두 빛**(16 m, 세기 2.6) — 큰길·둥근 산책길 두 줄·탈출구 옆 8·사분면마다 10·술래방 둘레 8 |
| 점광원 | 63 | 139 |
| 주변광·안개 | (0.12, 0.31, 0.49), 0.02 | (0.17, 0.37, 0.56), 0.013 — 이 씬만 |
| 열린 탈출구 | 문이 내려가고 투시 테두리만 | 초록 빛기둥(120 m, 안개 무시)·문틀 빛 띠·바닥 빛 원·초록 점광원 |
| 술래방 | 둘레 빛 없음 | 둘레 가로등 8, 안쪽 빛, 문마다 문 위 붉은 빛·문 앞 붉은 바닥 빛 |

![전·후(같은 자리)](images/r42_before_after.jpg)
![열린 탈출구·술래방·위에서](images/r42_lighting.jpg)

**L1 열린 탈출구**
- 새 셰이더 `TagOfChaos/Beacon`(`Assets/09. Environment/Shaders/`): 더하기 섞기, 안개를 받지 않는다. 기둥은 위로 갈수록 옅어지고 바닥 원은 가운데에서 바깥으로 옅어진다.
- `ExitOpenLook_<방향>`을 탈출구마다 만든다. EscapeGate가 원래 이 이름을 찾아 열릴 때만 켠다(캔디숲과 같은 규칙, 코드 변경 없음).
  - 빛기둥 둘(가운데 1.8 m·바깥 안개 6 m)
  - 문틀 빛 띠 3
  - 바닥 빛 원(지름 14 m)
  - 초록 점광원 26 m
- 충돌체는 없다. 재질은 `Generated/CUR_Exit*.mat`.
- 닫힌 탈출구도 자리가 보이도록 안쪽 양옆에 가로등을 둔다. 이 가로등은 탈출구 루트 밖(`Roads`)에 있어 열린 탈출구 투시 테두리에 들지 않는다.
- 맵 반대쪽에서도, 건물에 가려져도 기둥이 보인다. 가려진 부분은 기존 투시 테두리로 보인다.

**L2 가로등·밝기**
- 빈자리 검사(가로등 둘레 3 m — 괴물 지름 3.6 m 통로)를 지나야 놓는다:
  - 둥근 산책길 안쪽 줄(바깥 줄과 엇갈림)
  - 사분면에 흩어 놓는 가로등 4 → 8
- 바닥 하얀 네모를 고쳤다. 가로등이 세지자 매끈한 바닥 타일 하나하나가 하얀 네모로 튀었다. 그래서 바닥 세트만 매끈함 배율을 0.65로 낮췄다(`CarnivalRideModelsImporter.GlossScale`). 젖은 느낌은 남는다.
- 카메라는 이미 Deferred라 가로등 수가 늘어도 물체당 빛 수 제한이 없다.

**L3 술래방**
- 둘레 가로등 8(사분면 방향 ±20°, 반지름 16 m — 문·이정표를 피함)
- 안쪽 빛(6 m 높이, 15 m)
- 문 위 붉은 빛 4
- 문 앞 붉은 바닥 빛(`DoorGlow_0~3`, 겉모습만)

**L4 시험**
- 통행 검사 **5/5 CLEAN**: 목표 66곳 모두 쿠키·괴물이 닿는다.
- 컴파일 오류 0. EditMode **326/326 통과**(새 시험 `Scene_ExitsHaveOpenBeaconsAndEveryLampIsLit`).
- Play Mode:
  - 탈출구: 연 동·남만 표시가 켜지고 문이 6.6 m 내려간다. 닫힌 북·서는 꺼진 채다.
  - 걷기: 괴물·쿠키가 네 건물 꽂는 곳, 텐트 4곳, 동쪽 탈출구까지 간다.
  - 술래방 지킴이가 동작한다(15.2 m로 내보냄).
- Console 오류 0.
  - `[NetGuard]` 경고는 오프라인 시험에서만 나온다. 쿠키와 괴물이 같은 사람(Actor 1)이라, 둘 사이 거리를 이동으로 잘못 센다.

**남은 것**
- 실제 PC에서 프레임 확인. 점광원 139개(그림자 없음)라 Deferred에서 부담은 크지 않을 것으로 본다. 다만 아직 재 보지 않았다.


## 38. 2026-10-23 죽은 코드·씬 정리·미사용 에셋 정리 (research.md 8차 → A·B·D)

**요청**: research.md 8차의 권장 조치 중 A(죽은 코드) → B(빌드 씬의 쓸모없는 오브젝트) → D(고아 에셋)를 순서대로 진행한다. C(옛 `Game_`·`Original/` 씬 삭제)는 이번 범위가 아니다(결정 대기).

**원칙**
- 게임 동작은 바꾸지 않는다. 지우는 것은 "실행되지 않음"을 확인한 것만.
- 네트워크 번호(`NetEventCodes`, `GameResult`, `SoundId`·`MusicId` 정수)는 다른 값으로 재사용하지 않는다. 지운 코드 자리는 주석으로 "비워 둠"을 남긴다.
- 파일·에셋은 지우지 않고 **프로젝트 밖 `_CleanupBackup/2026-10-23/<원래 경로>`로 옮긴다**(.meta 포함 — 되돌리기 쉽게). 확인이 끝나면 사용자가 폴더를 지운다.
- 빌더가 원본으로 쓰는 씬(`Test_CandyForest`·`Test_CursedCandyCarnival`)과 빌더 입력 에셋은 지우지 않는다.
- 단계마다: 컴파일 오류 0 → Console Exception·Warning 확인 → EditMode 시험. 끝에 Play Mode로 실제 동작 확인.

### 38.1 A — 죽은 코드

| 단계 | 내용 | 상태 |
|---|---|---|
| A0 | 기준선: 컴파일·Console·EditMode 전체 결과 기록 | ✅ |
| A1 | **괴물 대기실 대기(NetHold) 제거** — `NetHold`·`HeldSyncRecorder` 삭제(PrefabPool 감싸기 제거), `InteractableDoor`의 보관·`LobbyDoorState`·큐 정지 분기, `HideOrSeekPlayer`·`PlayerPaintCanvas`의 보관 분기, `MusicRules/MusicDirector.LocalMonsterWaiting`, `GameManager`·`PlayerSpawner`·`RoomExitController`의 낡은 대기 주석 | ✅ |
| A2 | **손 색칠 제거** — `PlayerPaintCanvas`는 물풍선 전신 칠하기(`ForceFillColor`)·받기·가루 색 샘플·스킨 합성만 남긴다. `PaintColliderUpdater` 삭제, `GamePhaseState.IsPaintActive`, `CookieAudio.TickPaint`, `PlayerInput.PaintHeld/PaintButton`(+`InputBindingsSO.paintButton`), `BrushSizeDelta`→`SlotWheelDelta`, `NetKeys` 색칠 키 3개(`ForcedPaint*`·`RegisteredSlotCount`), `NetEventCodes.ClearColor`, `GameSettingsSO` 색칠 필드 5개, 시험·`NetTamperMenu` 정리 | ✅ |
| A3 | **마녀 처단(Purge) 제거** — `WitchMode.Purge`, `WitchTimeline`의 Purge 함수·분기, `WitchShot.Approach`·`WitchRevealCamera.ApproachPose/ApproachEyeHeightFor`, `WitchPresenter.Facing` 분기, `RoomLifecycleWatcher`·`MonsterRoster`의 `witchPurging`, 관련 시험 | ✅ |
| A4 | **작은 죽은 멤버** — research.md 6.2 표의 나머지(`MonsterRevealTime`·`MonsterSelectDeadline`·`ClearLegacyDeadline`, `CanSelectMonster`, `CurrentMapScene`, `MapRect`·`BuildingView`·`ExitView`, `DecodeSlot`, `RequestDropAll`, `StopMusic`·`CurrentMusic`, `CountBusy`, `IsTransmitting`·`SpeakerCount`, `HasAny`, `Gauge`·`DistanceAt`, `CurrentAngle`, `IsConfirmingReset`, `CurrentTab`, `StepBy`, `GetModel`, `FinaleSince`, `colorName`, `EscapeNoticeKind.StolenToRocket`), 쓰지 않는 SO 필드·문구, `Dev/MonsterTestSpawner`, `Legacy~` 폴더 4개, `Camera_Ctrl` 낡은 주석·깨진 글자 | ✅ |
| A5 | 검증 — 컴파일·Console·EditMode 전체, Play Mode(물풍선 색칠·가루 색, 대기실 문, 마녀 타임어택 연출·결과, 음악) | ✅ |

**남기는 것(이유)**
- `GameRuleController`의 비탈출 판정(`MonsterWins`/`CookiesWin`): 탈출 장치가 없는 맵을 열었을 때의 안전장치이고, `GameResult` 값은 방 속성 정수라 그대로 둔다.
- `SoundId`·`MusicId` 값: 소리 카탈로그가 정수로 연결돼 있어 번호를 지킨다(쓰지 않는 소리 정리는 별도).

### 38.2 B — 빌드 씬 안의 쓸모없는 오브젝트

| 단계 | 내용 | 상태 |
|---|---|---|
| B1 | 맵 씬의 꺼진 `MapLighting/PointLights` 묶음 삭제 — 빌드 맵 5개(`CandyForest`·`CursedCandyCarnival`·`Test_GingerbreadVillage`·`Test_ChocolateFactory`·`Test_HauntedBakery`) + 실제 맵의 원본 틀 2개(`Test_CandyForest`·`Test_CursedCandyCarnival`). 빌더는 이 묶음이 없으면 그냥 넘어간다 | ✅ |
| B2 | `CursedCandyCarnival` — 겉모습 울타리(`MO_Fence`) 아래 빈 `COL` 오브젝트(충돌체를 지운 껍데기) 삭제 + 빌더(`CarnivalMapBuilder.Spawn`)가 다시 만들지 않게 수정, 지운 물 위의 꺼진 반사 프로브 2개 삭제 | ✅ |
| B3 | `GameLobbyScene` — 옛 대기 화면 `MonsterWaitPanel` 삭제 | ✅ |
| B4 | 검증 — 씬별 오브젝트 수 전후 비교, Missing 0, 통행 검사(놀이공원), EditMode, Play Mode(대기실·맵 걷기·조명 모습) | ✅ |

### 38.3 D — 고아 에셋(빌드·빌더 어디서도 참조하지 않는 것)

| 단계 | 내용 | 상태 |
|---|---|---|
| D1 | 대상 확정 — 빌드 의존성 그래프 + 씬·프리팹 역참조 + **에디터 코드의 경로 문자열**을 다시 검사해, 셋 다 0인 것만 | ✅ |
| D2 | `_CleanupBackup/2026-10-23/`로 옮기기(.meta 포함) → 에셋 새로 고침 | ✅ |
| D3 | 검증 — 빌드 씬 의존성 수 비교(옮긴 것 말고는 그대로), Missing 0, 컴파일·EditMode·Play Mode | ✅ |
| D4 | 문서 — research.md 8차에 "처리 결과" 표, README 행 갱신 | ✅ |

**대상 후보(D1에서 다시 확인)**: 쿠키 애니메이션 FBX 3개(`Cookie_Dodge/Idle/StandUp.fbx`)와 백업 `.anim` 2개, 맵별 `*_Effects.fbx` 5개, 받은 선체로 바뀐 `VK_Viking.fbx`, `CF_Tile_Grass`·`Ground_Floor_Tile` 프리팹+FBX, 쓰지 않는 재질 6개(`Lobby_*` 4·`TestGround`·`ColorReplaceMaterial`), `Scenes/SampleScene/NavMesh.asset`, `Monster_Rigged_textures`의 중복 텍스처 3장, `Assets/Screenshots/` 57장, `02. Scripts/Player.md`(→ `Plan.md/archive/`).
**이번에 손대지 않는 것**: 빌더 입력(`Maps/Common/Models` 97개, `FL_*`, `GD_GyroDrop`, `ITEM_CandyCell_*`, `ESC_CursedCandyCarnival`, `CandyForestLayout`, `CF_Lollipop_*`), 옛 `Game_`·`Original/` 씬과 그 씬만 쓰는 에셋(C 결정 대기), `07. Expression` 표정 그림·`LobbySceneBackGround.png`(만든 그림 — 쓸 계획이 있는지 사용자 확인 필요), `SoundSettingsPanel.prefab`(설치 도구가 경로로 씀), `~` 원본 폴더.

### 38.4 결과 기록

**A — 죽은 코드 ✅ (2026-10-23)**
- 바꾼 파일 약 50개, 백업으로 옮긴 파일: `NetHold.cs`·`HeldSyncRecorder.cs`·`PaintColliderUpdater.cs`·`Dev/MonsterTestSpawner.cs`, `Legacy~` 폴더 4개(`_CleanupBackup/2026-10-23/`).
- A1 NetHold: PrefabPool 감싸기가 사라졌다. 문은 방 밖일 때만 로컬로 바꾸고, 대기 괴물끼리 나누던 `LobbyDoorState`(13)·큐 정지 분기를 지웠다. `MusicContext.LocalMonsterWaiting` 삭제.
- A2 손 색칠: `PlayerPaintCanvas` 649 → 약 200줄(물풍선 전신 칠하기·받기·가루 색 샘플·스킨 합성만). 칠하기 전송은 `{viewId, 팔레트 번호}` 하나로 단순해졌다(받는 쪽 주인 검증·팔레트 범위 검사 유지). `GamePhaseState.IsPaintActive`, 입력 `PaintHeld`·`PaintButton`·`PointerPosition`, 키 `ForcedPaint*`·`RegisteredSlotCount`, 이벤트 `ClearColor`(3, 비워 둠), 설정 색칠 필드 5개 삭제. 휠 입력 이름 `BrushSizeDelta` → `SlotWheelDelta`.
- A3 처단(Purge): `WitchMode.Purge`(2, 비워 둠)·`WitchShot.Approach` 삭제, `WitchTimeline.WalkStart/WalkEnd`는 모드 인자 없이. 다가옴 카메라·`LineBlocked`, 마녀 `faceMap`, 대역 고르기의 스파이 구분, `MonsterRoster`의 `witchPurging` 인자 삭제.
- A4: 계획 표의 작은 멤버 모두 삭제(`EscapeNoticeKind` 2는 비워 둠), `EscapeCatalogSO.spyChestTools/hammersPerCookie`, `ItemSO.fitsAnyRocketSlot`, `EscapeTextsSO` 안 쓰는 문구 10개, `Camera_Ctrl` 낡은 주석·깨진 글자 고침. `MonsterAssignmentAuthority`의 옛 키(`MonsterRevealTime`·`MonsterSelectDeadline`) 쓰기·지우기 제거.
- **남긴 것**: `ColorEntry.colorName`(팔레트 인스펙터에서 색 이름표로 쓰임), `EscapeRecipeSO`의 옛 칸·개수 필드(에셋 만드는 도구 `EscapeAssetsBuilder`가 아직 채움 — 도구와 함께 정리해야 해서 다음으로), `GameRuleController`의 비탈출 판정(안전장치), `SoundId`·`MusicId` 값.
- 검증: 컴파일 오류 0, Console 0건. EditMode **320/320**(기준 326 − 지운 Purge·색칠 시험 6개).
- Play Mode(놀이공원, 4명 오프라인):
  - 물풍선 전신 칠하기: 직접 `ForceFillColor`, 원격 `ApplyRemote`, 도구 명중 `ToolHitReceiver` 모두 캔버스 색이 바뀐다. 남의 viewId·범위 밖 색은 무시. 가루 색 샘플 64개 정상.
  - 마녀 타임어택: 첫 탈출 → `Reveal → Turn → Return → None → FinaleLowAngle → FinaleStomp → FinaleEnd` → 결과(`EscapeEnded`, 이유 3 마녀). 남은 쿠키·스파이·괴물 모두 `DeathCause = Witch`, 탈출한 쿠키는 그대로. 결과 곡 `Result`.
  - 대기실 문: 오프라인 방장 경로로 `Closed → OpenInward`, 방 속성 기록 정상. 녹음 패널 생성 정상.
  - `[NetGuard]` 경고는 오프라인에서 쿠키·괴물이 같은 사람(Actor 1)이라 나오는 기존 현상.

**B — 빌드 씬 정리 ✅ (2026-10-23)** — 고치기 전 씬 8개는 `_CleanupBackup/2026-10-23/scenes_before_B/`에 복사해 두었다.

| 씬 | 오브젝트 수(전 → 후) | 지운 것 |
|---|---|---|
| `CandyForest` | 7,430 → 7,036 | 꺼진 `PointLights` |
| `CursedCandyCarnival` | 4,404 → 3,948 | 꺼진 `PointLights` 112, 꺼진 물 위 반사 프로브 2, 울타리 아래 빈 `COL_0` 342 |
| `Test_GingerbreadVillage` | 1,237 → 846 | 꺼진 `PointLights` |
| `Test_ChocolateFactory` | 937 → 865 | 〃 |
| `Test_HauntedBakery` | 961 → 881 | 〃 |
| `Test_CandyForest`(실제 맵 원본 틀) | 1,207 → 813 | 〃 |
| `Test_CursedCandyCarnival`(원본 틀) | 1,105 → 993 | 〃 |
| `GameLobbyScene` | 2,420 → 2,418 | 옛 대기 화면 `MonsterWaitPanel` |

- 빈 `COL_0`은 울타리 프리팹의 충돌체 자식이다. 빌더가 겉모습 울타리에서 충돌체만 지워 빈 껍데기가 남았다. 프리팹 인스턴스의 "지운 자식" 덮어쓰기로 지웠고, `CarnivalMapBuilder.Spawn`이 다시 만들 때도 함께 지우게 고쳤다.
- 검증:
  - 씬 재검사: 지운 묶음 0, 누락 스크립트 0. 남은 비활성은 실행 중 켜지는 UI(결과 화면·ESC 메뉴·채팅 입력)뿐이다.
  - 놀이공원 통행 검사 **5/5 clean**.
  - EditMode **320/320**.
  - Play Mode: 대기실(빛 21), 캔디숲(빛 49, 50 m 걷기), 놀이공원(빛 192, 41 m 걷기) 모두 Console 오류·경고 0.

**D — 고아 에셋 ✅ (2026-10-23)**
- D1 대상 확정: 후보 80개를 세 가지로 다시 검사했다.
  - 빌드 의존성
  - 모든 씬·프리팹·재질·SO·애니메이터의 역참조
  - 에디터 코드의 경로 문자열
- 결과:
  - `Monster_Rigged_textures`의 3개(`Image_0_BaseColor`·`Image_2_Normal`·`M_Monster`)는 실제로 쓰여 뺐다.
  - `*_Effects.fbx` 5개는 `MapSceneBuilder`가 분류 이름으로 읽는 빌더 입력이라 뺐다.
- D2 이동 77개(약 54 MB) → `_CleanupBackup/2026-10-23/`:
  - `Animation/Cookie/Cookie_Dodge.fbx`·`Cookie_Idle.fbx`·`Cookie_StandUp.fbx`
  - `Cookie_Dodge_Original.anim`·`Cookie_Dodge_Retimed_Backup_PreRootFix.anim`
  - `Viking/VK_Viking.fbx`
  - `CF_Tile_Grass`(프리팹+FBX), `Ground_Floor_Tile`(프리팹+FBX)
  - 재질 6개(`Lobby_Crate/Fence/Grass/Parasol`·`TestGround`·`ColorReplaceMaterial`)
  - `Monster_Rigged_textures`의 중복 텍스처 3장(` 1` 붙은 것·ORM)
  - `Scenes/SampleScene/`(NavMesh.asset만 있던 폴더)
  - `Screenshots/` 57장
- `02. Scripts/Player.md`는 `Plan.md/archive/Player.md`로 옮겼다.
- D3 검증:
  - 빌드 의존성 1,776개로 정리 전과 같다(옮긴 것은 하나도 포함되지 않음).
  - 빌드 씬·Resources에서 풀리지 않는 GUID 참조: 게임 에셋 0. 15개는 Photon 패키지 데모 안의 기존 문제다.
  - 컴파일 오류 0, EditMode **320/320**.
  - Play Mode(놀이공원): 쿠키 걷기 애니메이션 `Cookie_Walking`, 쿠키·괴물 애니메이터의 빠진 클립 0, 괴물 재질 누락 0, Console 0건.
- D4 문서: research.md 앞에 「0. 처리 결과」 표를 넣었고, README의 research·Request1009Plan 행을 갱신했다.
- **사용자에게 남긴 일**:
  - 확인이 끝나면 프로젝트 루트의 `_CleanupBackup/` 폴더를 지운다(되돌리려면 같은 경로로 다시 옮기면 된다).
  - C(옛 `Game_`·`Original/` 씬), 표정 그림 20장, `LobbySceneBackGround.png`를 남길지 결정한다.


## 39. 2026-10-24 놀이공원 분수 물줄기·롤러코스터 입구 열기·열차 1편성

**요청**: ① `MO_Fountain`의 물줄기가 자연스럽게 나오게, ② 늘 닫혀 있던 롤러코스터 입구를 열어 두기, ③ 롤러코스터 열차(Car) 2편성 → 1편성.
**사용자 결정**: 입구는 "통로까지 지나가게" — 앞 계단 → 입 안 통로 → 뒤 계단으로 지나간다. 괴물도 지나갈 수 있는지 Play Mode에서 확인하고, 못 오르면 오르게 맞춘다(쿠키만의 피난처 금지, 처음에 문을 닫아 둔 이유).

**원칙**
- 빌더(`CarnivalRidesBuilder`·`CarnivalMapAssets`)와 씬을 같이 고친다 — 빌더를 다시 돌려도 같은 결과가 나오게.
- 씬은 전체 재생성 대신 바뀌는 부분만 고치는 도구로 적용한다(`Test_CursedCandyCarnival` → 원본 틀, `CursedCandyCarnival` → 실제 맵).
- 단계마다 컴파일 오류 0 → Console 확인 → EditMode 시험. 끝에 Play Mode로 실제 모습·통행 확인.

### 39.1 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| F1 | 분수 모델: 고정된 물줄기 막대 6개(물 재질의 세로 조각)를 Blender에서 빼고 같은 설정으로 다시 내보내기(나머지 형태·재질 3칸·축은 원본과 같게) | ✅ |
| F2 | 물줄기 효과: 위 그릇 밑 6곳에서 포물선으로 떨어지는 물줄기(파티클, 늘린 빌보드) + 떨어지는 자리 물보라·물결 고리 + 위·아래 물 표면이 흔들리게(물 재질 칸만 MaterialPropertyBlock) — `FountainWater`(Environment) + `FountainWaterBuilder`(Editor)가 `MO_Fountain` 프리팹에 붙임, `CarnivalMapAssets.BuildProp`도 같은 것을 붙임 | ✅ |
| F3 | 물소리: `SoundId.FountainWater`(807, 환경음 묶음) 시험음 합성(이음매 없는 반복) + 카탈로그 + 분수마다 `AmbientEmitter`(가까이서만) | ✅ |
| G1 | 입구 열기: 창살 문 `Gate_Front`·`Gate_Back` 삭제, 건물 충돌 `COL_Body`를 통로만 비운 `COL_BodyLeft/Right`·`COL_PassRoof`·`COL_PassFloor`로(탈출구 판 `CoasterExitBuilder`와 같은 모양), 빌더 주석·시험 갱신 | ✅ |
| G2 | 통행 확인: 쿠키·괴물이 앞 계단 → 통로 → 뒤 계단을 지나가는지(Play Mode), 뒤 계단 아래 마당이 막힌 곳(갇히는 곳)이 아닌지, 괴물이 못 오르면 계단 충돌 조정 | ✅ |
| T1 | 열차 1편성: `CarnivalRidesBuilder.BuildCoaster` 편성 수 1, 씬의 `Train_B` 삭제·`CoasterRide.trains` 1개, `CoasterRide`·빌더 주석, `Request1021Tests` 갱신 | ✅ |
| V1 | 검증: 컴파일·Console·EditMode 전체, 놀이공원 통행 검사, Play Mode(분수 물줄기·소리, 입구 통과, 열차 1편성 주행) | ✅ |
| V2 | 문서: 결과 기록, README 행 갱신 | ✅ |

### 39.2 결과 기록

- F1 분수 모델: 물 재질의 세로 조각 6개(위 그릇 밑 반지름 0.33·높이 2.02 → 아래 물 반지름 1.18·높이 0.53)를 지우고 같은 설정으로 다시 내보냈다(Blender 4.5, 변형 적용 후 내보내 축이 원본과 같음). Unity에서 재질 칸 3개·전체 크기 그대로, 물 칸 범위만 높이 0.46~2.12로 줄었다. 원본은 `_CleanupBackup/2026-10-24/`.
- G1 입구: `CarnivalRidesBuilder.BuildEntranceColliders` — 문 2개·`COL_Body` 삭제, `COL_BodyLeft/Right`·`COL_PassRoof`·`COL_PassFloor`·`COL_MouthFloor`. 이미 만든 두 씬에는 `UpdateRides`(메뉴 Update Coaster Entrance & Train)로 적용.
- T1 열차: `CarnivalRidesBuilder.TrainCount = 1`, 두 씬의 `Train_B` 삭제·`CoasterRide.trains` 1개.
- 시험: `Request1021Tests` 8/8(열차 1편성·입구 통로가 비고 바닥이 있음 `AssertEntranceOpen`), `CarnivalMapTests` 6/6(실제 맵도 같은 검사).

- G2 통행(Play Mode, 실제 맵, 매 프레임 조종 + 0.1초 기록):
  - 쿠키: 입구 앞 → 앞 계단 → 통로(높이 5.0~6.1 m, 통로 바닥 3.97 m) → 뒤 계단 아래까지 1.7초 만에 지나감.
  - 괴물: 같은 길을 3.7초에 지나감(통로 안 높이 4.0~5.2 m). 32° 계단을 오르므로 쿠키만의 피난처가 되지 않는다.
  - 처음 시험에서 쿠키가 앞 계단 끝에서 멈췄다 — 입 앞에 둔 바닥 상자(`COL_MouthFloor`)가 계단 위에 0.7 m 턱을 만들었다. 계단 쐐기가 입까지 올라가므로 그 상자를 뺐다.
  - 통행 검사 5/5 깨끗(막힌 주머니 0). 격자 검사의 괴물(반경 1.8 m 구)은 32° 계단에 설 수 없어 계단을 "쿠키 전용"으로 보고했다. 실제 괴물이 지나감을 확인했으므로 `MapPassabilityCheck.Options.MonsterVerified`(새 항목)에 입구 길(`CarnivalRidesBuilder.EntranceRoute`, 계단 폭 × 앞·뒤 계단 발치 사이)을 넣어 그 칸만 판정에서 뺐다.

- F2 물줄기 효과(`FountainWaterBuilder` → `MO_Fountain` 프리팹의 `Water`, 맵의 분수 4곳이 프리팹을 따라 함께 바뀜):
  - Jets: 위 그릇 밑(반지름 0.33, 높이 1.97)에서 60°마다 6줄기, 수평 1.57 m/s로 나와 포물선으로 아래 물(반지름 1.18~1.20, 높이 0.46~0.54)에 떨어짐 — Play Mode 측정 228개, 각도 6곳.
  - Spill(위 그릇 가장자리에서 가늘게 넘침)·Splash(떨어지는 6곳 물방울, 물 표면 근처에서 사라짐)·Mist(옅은 물안개)·Ripples(퍼지는 물결 고리).
  - 물 표면: `FountainWater`가 물 재질 칸에만 `MaterialPropertyBlock`으로 텍스처 위치를 흘리며 흔듦(공유 재질은 그대로, 보일 때만 갱신).
  - 재질 `M_FX_FountainDrop/Ring`(Particles/Standard Unlit, Fade — 재질 에셋이라 빌드에 셰이더 변형 포함), 텍스처는 코드로 만든 64×64 PNG. 화면 밖이면 파티클 멈춤.
  - 사진으로 확인한 뒤 물줄기를 조금 굵고 진하게(크기 0.09~0.13, 알파 0.65), 물방울 수명을 짧게(0.18~0.3초) 고쳤다.
- F3 물소리: `SoundId.FountainWater = 807`(환경음 묶음, 최소 3 m·최대 18 m, 음량 0.7, 동시 2개), 12초 이음매 없는 시험음(떨어지는 물 쏴아 + 물방울 + 낮은 물소리) `Assets/10. Audio/SFX/Ambience/FountainWater.wav`, 분수마다 `AMB_Fountain`(AmbientEmitter) — Play Mode에서 가까이 가면 재생 확인.
- V1 검증:
  - 컴파일 오류 0, EditMode **320/320**(15개 클래스).
  - 통행 검사 5/5 CLEAN.
  - Play Mode(실제 맵): 분수 4곳 모두 물줄기·소리 동작, 열차 1편성(`Train_B` 없음)이 레일을 따라 이동, 입구 통과(G2), Console 오류·경고 0.
  - 시험 중 Unity 시험 실행기가 "실행 중" 상태로 멈춘 일이 한 번 있었다(스크립트 다시 불러오기로 풀림) — 게임 코드와 무관.
- 끝 상태: 에디터는 Edit Mode, `CursedCandyCarnival` 열림, 저장 안 된 변경 없음. 원본 분수 FBX는 `_CleanupBackup/2026-10-24/`.


## 40. 2026-10-24 초콜릿 공장 맵 꾸미기 오브젝트 10종·바닥 타일 5종(Blender, 텍스처)

**요청**: 오브젝트 안내 그림을 토대로 꾸미기 오브젝트(가로등·깃발·배너·의자/벤치·상자/나무상자·파이프·카카오 열매·운반용 카트·펜스·원료 자루)와 바닥 타일(기본·초콜릿 조각·젤리·분쇄기·격자)을 Blender로 직접 만들고 텍스처까지 입힌다. 크기는 우리 캐릭터 기준. 바닥은 캔디숲처럼 크게(5.8×10 m 판) 만들지 말고 촘촘하게. 끝나면 스크린샷으로 보여준다.

**크기 기준**: 쿠키 키 2.0 m(캡슐 반경 0.46 m), 괴물 키 약 3 m. 소품은 쿠키 옆에서 자연스러운 실제 비율(벤치 앉는 높이 0.5 m, 상자 1 m, 가로등 3.4 m 등).
**바닥**: 1 m 정사각 타일(0.5 m 조각 2×2), 1 m당 1024 px(1 px ≈ 1 mm) — 쿠키 발 하나 크기의 조각이 보이도록. 기본·초콜릿·젤리는 평평한 판 + 법선 맵, 분쇄기·격자는 실제 구멍이 뚫린 판(윗면 높이 0 — 걸을 때 걸리지 않게) + 아래 바닥.
**이름**: `CHO_`(초콜릿 공장) — 소품 `CHO_StreetLamp` 등, 바닥 `CHO_FL_*`. 기존 도우미(`ride_common`)와 텍스처 방식(`make_floor` 타일 클래스, PBR albedo·normal·metalSmooth)을 그대로 쓴다.
**범위**: Blender 모델·텍스처·FBX·사진까지. Unity 반영(프리팹·배치)은 맵 작업 때(사용자 결정 후).

| 단계 | 내용 | 상태 |
|---|---|---|
| O1 | 소품 텍스처: 배너(백합 문장)·깃발(바퀴 문장)·자루 천·붉은 나무·상자 나무·초콜릿 판 등(1024 px, 코드 생성) | ✅ |
| O2 | 소품 10종 모델(캐릭터 기준 크기, 원점 = 바닥 가운데) + FBX | ✅ |
| F1 | 바닥 타일 텍스처 5종(1 m, 1024 px, albedo·normal·metalSmooth, 테두리 이음매 없음) | ✅ |
| F2 | 바닥 타일 모델 5종(평판 3 + 구멍 판 2) + FBX | ✅ |
| S1 | 사진: 소품 줄 세우기(2 m 마네킹·3 m 괴물 키 막대), 소품별 사진, 타일 위에서 본 모습, 타일을 섞어 깐 광장 + 소품 + 마네킹(높은 각도·눈높이) | ✅ |
| S2 | 문서: 결과 기록, README 행 갱신, 사진 전달 | ✅ |

### 40.1 결과 기록

- O1 소품 텍스처(1024 px, 코드 생성 `cho/make_textures_cho.py`): 배너(보라 + 금 백합 문장)·깃발(빨강 + 금 키 바퀴)·자루 천(크림 + 빨간 마름모 띠)·붉은 나무·상자 나무·초콜릿 판·방패 문장. 금·붉은 금속·보라 금속·쇠는 기존 텍스처를 다시 썼다. 첫 시안에서 나무 판자 줄이 너무 촘촘하고 초콜릿 빗면 빛 방향이 틀려 고쳤다.
- O2 소품 10종(`cho/cho_props_build.py`, 원점 = 바닥 가운데, 앞 = −Y, 크기 = 쿠키 2 m 기준):

| 오브젝트 | 크기(가로×세로×높이 m) | 삼각형 |
|---|---|---|
| CHO_StreetLamp 가로등 | 0.72×0.72×3.85 | 3,318 |
| CHO_FlagStand 깃발 | 1.12×0.60×2.75 | 1,722 |
| CHO_Banner 배너 | 1.31×0.48×3.27 | 2,150 |
| CHO_Bench 벤치(앉는 높이 0.48) | 1.90×0.76×1.12 | 3,060 |
| CHO_Crate 나무상자 | 1.10×1.10×1.23 | 2,124 |
| CHO_Pipe 파이프(꺾임·밸브) | 1.54×0.92×2.51 | 6,988 |
| CHO_CacaoCrate 카카오 열매 상자 | 1.19×0.88×1.05 | 2,324 |
| CHO_Cart 운반용 카트 | 2.68×1.50×1.59 | 12,112 |
| CHO_Fence 펜스 한 칸 | 2.06×0.20×1.52 | 2,154 |
| CHO_IngredientSack 원료 자루 | 0.96×0.89×0.99 | 2,198 |

  - 원료 자루는 첫 모양이 항아리처럼 보여, 아래가 퍼지고 목이 주름져 묶인 자루 모양으로 다시 만들었다.
- F1 바닥 텍스처(`cho/make_floor_cho.py`, 1 m = 1024 px, albedo·normal·metalSmooth, 테두리 이음매 없음): 기본(갈색 리벳 판 2×2)·초콜릿 조각(주황 초콜릿 + 가운데 원형 문양·금 마름모)·젤리(분홍 젤리 2×2 + 설탕 알갱이, 반질반질)·분쇄기(쇠 창살 4×4)·격자(보라 쇠 3×3 + 리벳), 구멍 아래 바닥 2종(카카오 닙스·녹은 초콜릿).
- F2 바닥 모델(`cho/cho_floor_build.py`): 1 m 정사각. 기본·초콜릿·젤리는 평판(삼각형 2), 분쇄기·격자는 실제 구멍이 뚫린 6 cm 판(윗면 높이 0) + 0.16 m 아래 바닥(삼각형 1,974 / 1,162). Unity에서는 윗면 상자 충돌체를 주면 걸을 때 걸리지 않는다.
- S1 사진: 소품 줄 세우기(2 m 쿠키 캡슐·3 m 괴물 막대), 소품별 10장, 타일 5종 위에서, 9×7 m 광장(타일 섞어 깔기 + 소품 + 쿠키 2명) 높은 각도·눈높이 — 캔디숲의 5.8×10 m 판과 달리 쿠키 발 아래로 0.5 m 조각이 촘촘하게 보인다.
- 전달: `cho/CHO_ChocolateFactory_Objects.zip`(FBX 15·텍스처·.blend 2·제작 스크립트·사진 6장). Unity 반영은 맵 작업 때.
- 참고: 이 단계 동안 사용자가 Unity MCP를 끊었다 — 계획서·README 갱신은 다시 연결된 뒤에 올린다.


## 41. 2026-10-25 초콜릿 공장 건물 8종 — 받은 FBX 재작업(Blender)·내부·여닫이 문·애니메이션·재료 넣는 곳·공장 소리

**요청**: `E:\3DTagOfChaos\ChocolateFactory`의 받은 FBX(Meshy AI) 8개를 Blender로 재작업한다.
- 재료 건물 4: 기어 공장(Gear)·마카롱 바퀴 공장(MacaronWheel)·초콜릿 원유 공장(ChocolateOil)·쿠키 바퀴 공장(CookieWheel) — `Recipe_ChocolateFactory`의 건물 재료 4종과 같다.
- 일반 건물 4: 초콜릿 가마솥(배수관으로 초콜릿이 흘러나오는 애니메이션)·초콜릿 공장(굴뚝 연기가 계속 모락모락)·초콜릿 바·초콜릿 톱니바퀴와 분쇄기(톱니바퀴가 돌며 초콜릿을 만드는 애니메이션).
- 모든 건물 안에 그 건물에 맞는 오브젝트를 만들어 배치. 재료 건물은 캔디숲·놀이공원처럼 어떤 재료를 넣어야 하는지 한눈에 보이게.
- 문이 있는 건물은 여닫이 문(E키로 열고 닫음, GameLobbyScene·옛 초콜릿 공장과 같은 `InteractableDoor`).
- 공장 소리는 옛 `Game_ChocolateFactory`의 효과음(`SoundId.AmbFactory`, 기계실 4곳의 3D 반복음)을 그대로 쓴다.

**원칙·결정**
- 크기: 쿠키 2 m 기준. 재료 건물은 놀이공원 재료 건물과 같은 틀(가로 약 37 m, 괴물이 문을 지나갈 수 있는 크기), 일반 건물은 모양에 맞춰 비슷한 덩치.
- 문: 출입구마다 두 장 문(`Leaf_L`·`Leaf_R`, 경첩 피벗) + `InteractableDoor` + 공용 컨트롤러(옛 초콜릿 공장 `MapDoor`와 같은 4클립). 문은 건물 프리팹 안에 두고 문 ID가 겹치지 않게. 괴물도 연다(쿠키만의 피난처 금지). 폭 2.8 m 이상.
- 움직이는 부분은 Blender에서 따로 떼어(톱니바퀴·분쇄 롤러·흐르는 초콜릿 줄기·굴뚝 연기 자리) Unity에서 가벼운 컴포넌트(회전·텍스처 흐름·파티클)로 돌린다. 네트워크와 무관한 겉모습.
- 재료 넣는 곳: 재료 모양에 맞춘 받침(기어 축·바퀴 축받이·원유 주입 깔때기 등, 이름 규칙 `Repair_Point`·`Socket_`·`ESC_Glow` — `QuadrantBuilding`이 그대로 씀) + 문 위 간판에 재료 그림.
- 받은 모델은 줄이지 않되(충돌용 사본만 단순화) 텍스처가 흐리면 놀이공원 때처럼 세부 층을 더한다.
- 확인용 씬 `Test_ChocolateFactoryBuildings`에 8개 건물 + §40 바닥·소품을 놓고 Play Mode로 문·내부·애니메이션·소리를 확인한다(실제 맵 배치는 맵 작업 때).

| 단계 | 내용 | 상태 |
|---|---|---|
| P0 | 받은 FBX 8개 내려받기·분석(크기·면 수·텍스처 해상도·속 구조·앞뒤 사진) | ✅ |
| P1 | 건물별 크기·문 위치·내부 공간·움직이는 부분 결정 | ✅ |
| B1 | 재료 건물 4: 문 구멍·문틀·두 장 문짝, 내부 방·바닥, 재료별 받침과 간판, 내부 소품 | ✅ |
| B2 | 일반 건물 4: 문·내부·건물별 소품 + 움직이는 부분 분리(가마솥 배수관 초콜릿 줄기·받는 통, 공장 굴뚝 연기 자리, 톱니바퀴·분쇄 롤러·나오는 초콜릿) | ✅ |
| B3 | 텍스처 보강(필요하면 세부 층)·FBX 내보내기·Blender 사진 | ✅ |
| U1 | Unity: 가져오기·프리팹(충돌·문·받침), 애니메이션 컴포넌트(회전·흐름·연기), 공장 소리 | ✅ |
| U2 | 확인용 씬(8개 건물 + 바닥 타일 + 소품) | ✅ |
| V1 | 검증: 컴파일·Console·EditMode, Play Mode(문 E키 여닫기·쿠키/괴물 출입·애니메이션·소리·받침 표시), 사진 | ✅ |
| V2 | 문서: 결과 기록·README | ✅ |

### 41.1 결과 기록

- P0 받은 FBX 8개(Meshy, 각 한 덩어리 메시 46만~95만 삼각형, 2048 px PBR 텍스처 4장): 가로 37 m로 맞추면 높이 25~35 m, 모두 속이 비어 있다(겉 껍데기 + 받침판). 앞·뒤·옆·위 직교 사진에 1 m 격자를 그려(`chb/ortho.py`·`grid.py`) 문 자리·방 자리·톱니·굴뚝·배수관 위치를 쟀다.
- P1 결정(37 m 틀, 앞 = Blender −Y = Unity +Z):

| 건물 | 방(가로×세로 m) | 앞문 x / 뒷문 x | 움직이는 부분 |
|---|---|---|---|
| Gear 기어 공장(재료) | 14×12 | −3.5 / 0 | 앞 큰 톱니·작은 톱니·뒤 큰 톱니 + 방 안 작업대 톱니(회전 4) |
| MacaronWheel 마카롱 바퀴 공장(재료) | 7×12 | 1.5 / 2.0 | — (방 안 마카롱 탑) |
| ChocolateOil 초콜릿 원유 공장(재료) | 5.6×9.5(탱크 안) | 3.3 / 4.0 | — (원유 탱크·밸브) |
| CookieWheel 쿠키 바퀴 공장(재료) | 17×14 | 2.0 / −3.0 | 앞 큰 톱니(회전 1) + 오븐 |
| Cauldron 초콜릿 가마솥 | 13×13(솥 안, 천장 11 m) | 0 / 0 | 배수관 → 초콜릿 줄기 → 받는 통(흐름 2) + 방 안 끓는 솥(흐름·거품) |
| Factory 초콜릿 공장 | 13×15 | −2.2 / −3.0 | 굴뚝 3개 연기 + 방 안 생산 줄(롤러 2·초콜릿 조각) |
| ChocoBar 초콜릿 바 | 19×14 | −5.0 / −1.0 | — (선반·틀 작업대·프레스) |
| Cogworks 톱니바퀴와 분쇄기 | 14×13 | −2.2 / −1.5 | 톱니 3·벨트 롤러 2·분쇄 롤러 2·벽 톱니 3(회전 10) + 벨트 위 초콜릿 조각 + 출구 초콜릿 줄기·바 트레이 |

- B1·B2 `chb/chb_build.py`(건물 하나 = 한 번 실행, 같은 규칙):
  - 크기·높이: 가로 37 m. 방 바닥(방 상자 안 위를 보는 넓은 면, 3.5 m 아래)이 땅(0)이 되게 내린다 — 받침판보다 낮게 잡히면 받침판 높이를 쓴다(마카롱이 처음에 6 m 위층 바닥을 잡아 건물이 묻혀 고쳤다).
  - 방: 정한 직사각형 안(바닥~천장)의 받은 면을 모두 지우고 벽(초콜릿 판 무늬, 아래 1.2 m 붉은 나무 판), 바닥(§40 `CHO_FL_Basic` 1 m 타일), 평평한 천장(지붕 아래, 6.8~11 m)과 들보, 매단 램프.
  - 문: 앞·뒤 출입구 폭 5 m·높이 5.6 m를 방 벽에서 건물 바깥까지 뚫고, 건물 앞면 선에 초콜릿 문틀(금 테·초콜릿 방울·램프)과 두 장 문짝(각 2 m × 5.4 m, 초콜릿 판 무늬 붉은 나무, 원점 = 경첩) `Door_<Front/Back>_L/R`. 문이 앞면보다 안쪽이면 그 사이에 통로(벽·천장·램프).
  - 톱니: 받은 모델의 톱니 면을 지우고 같은 자리에 도는 톱니(금 톱니 고리·붉은 살·금 축)를 따로 만든다(`Spin_*`, 원점 = 축). 뒤에는 검은 판을 대 속이 보이지 않게.
  - 공장 연기: 굴뚝 위에 붙어 있던 하얀 연기 덩어리를 지우고 굴뚝 입구에 검은 판 + 연기 자리 `FX_Smoke_A~C`.
  - 가마솥: 솥 앞 오른쪽 몸통(광선으로 찾은 겉면)에서 나오는 붉은 배수관(금 띠·밸브) → 입에서 떨어지는 초콜릿 줄기 `Flow_Drain`(세로로 흐르는 UV) → 받는 통 `Flow_DrainPool` + 물방울·튐 자리.
  - 분쇄기: 오른쪽 벨트 양 끝 롤러(`Spin_BeltRoller0/1`)와 조각이 오르는 경로 `Path_Belt_0/1` + 조각 본보기 `Item_ChocoChunk`, 왼쪽 앞 출구에서 쏟아지는 초콜릿 줄기와 바 트레이.
  - 재료 건물: 방 옆벽 쪽 받침대 + 재료 모양 꽂는 곳 `Socket_<재료>`(기어 = 톱니판, 원유 = 깔때기, 바퀴 둘 = 바퀴 홈, 흰색 — `QuadrantBuilding`이 쿠키에게만 필요한 재료 색으로 칠함) + `Repair_Point`(1.3 m). 어떤 재료인지 한눈에 보이게 재료 그림 간판을 문 양옆 기둥(앞·뒤 문 모두), 문 위(톱니에 가리지 않는 건물), 받침대 뒤 벽에 건다(`CHO_Sign_<재료>`: 초콜릿 원판 + 금 테 + 재료 그림). 좁은 방(원유)은 받침대를 작게 벽에 붙여 통로를 남긴다.
  - 방 안 소품(문 앞 3 m·앞뒤 문을 잇는 길 2.6 m는 비움): 기어 = 톱니 선반·작업대, 마카롱 = 마카롱 탑, 원유 = 원유 탱크·밸브·통, 쿠키 바퀴 = 불 켜진 오븐·쿠키, 가마솥 = 끓는 솥·통, 공장 = 생산 줄·기계·상자·자루, 초콜릿 바 = 바 선반·틀 작업대·프레스, 분쇄기 = 분쇄기(호퍼 + 반대로 도는 롤러 2)·벽 톱니.
  - 충돌: `COL_Interior`(방 벽·바닥·천장·통로·문틀·소품을 덮는 상자), `COL_Exterior`(겉 1만 2천 삼각형 사본 — Unity에서 건물 자리 채움 상자를 잴 때만 씀). 소리 자리 `AMB_*`.
- B3 텍스처: 받은 2048 px 겉 텍스처를 4096으로 키우고 세계 크기 세부 결(0.75 m 반복, 두 번째 UV)을 더함(놀이공원 재료 건물과 같은 방식, `chb_tex.py`). 새 부분은 §40·놀이공원 1024 px 타일 텍스처(초콜릿 판·나무·금·쇠·붉은 금속·자루 천)와 흐르는 초콜릿(`CHO_Flow`), 간판 4장.

| 건물 | 내린 높이 | 겉 삼각형 | 방·소품 삼각형 | FBX |
|---|---|---|---|---|
| Gear | 1.17 m | 779,006 | 39,768 | 115 MB |
| MacaronWheel | 0.65 m | 909,306 | 18,596 | 133 MB |
| ChocolateOil | 1.87 m | 462,036 | 13,332 | 63 MB |
| CookieWheel | 2.22 m | 482,760 | 25,184 | 67 MB |
| Cauldron | 0.61 m | 553,612 | 47,264 | 79 MB |
| Factory | 0.16 m | 491,279 | 18,400 | 66 MB |
| ChocoBar | 1.86 m | 453,462 | 31,132 | 63 MB |
| Cogworks | 1.85 m | 589,528 | 33,892 | 84 MB |

  - Blender 사진(건물마다 앞·뒤 3/4, 문 앞, 방 안 두 방향): `chb/out/<건물>/*.png`, 묶음 `chb/sheet_<건물>.jpg`.

- U1 Unity(`Assets/Maps/ChocolateFactory/Models/Buildings/` FBX 8 + json + 텍스처 41 + `materials.json`, 프리팹 `Assets/04. Prefabs/ChocolateFactory/CHO_Bld_<이름>.prefab`):
  - `ChocolateFactoryAssets`(메뉴 Tools/TagOfChaos/Maps/Build Chocolate Factory Buildings): 가져오기(재질 다시 잇기 — `CarnivalRideModelsImporter.ImportFolder`로 묶음 폴더를 그대로 씀) → 건물마다 프리팹.
    - 겉: 땅 아래 받침판을 잘라 낸 사본(`TrimGroundPlate`, 폴더 인자 추가). 충돌은 겉 메시가 아니라 건물 자리 채움 상자(`BuildingFill`, 0.5 m 격자, 높이 9 m — 계단·통을 타고 지붕에 숨지 못하게) + 방 충돌 상자(`COL_Interior`). 방·통로는 json 방 크기·문 폭으로 비워 둔다.
    - 문: 출입구마다 `Doors/Door_Front`·`Door_Back`(경첩 L 자리, +Z = 방 안쪽) 아래 `Leaf_L`·`Leaf_R` + Animator(공용 `MapDoor.controller` — 옛 초콜릿 공장 문과 같은 4클립: 안쪽 열기·닫기·바깥 열기·닫기 90°) + kinematic Rigidbody + `InteractableDoor`(E키, 방장 확정·Room Prop, 문 ID `CHO_Bld_<이름>_<Front/Back>`).
    - 움직이는 부분: `SpinPart`(톱니·롤러, 시각에서 바로 계산하는 각도 — 화면마다 같음), `TextureScroll`(초콜릿 줄기·받는 통·솥 표면, MaterialPropertyBlock), `ConveyorItems`(벨트·생산 줄 위 초콜릿 조각), `ChocolateFactoryFx`(굴뚝 연기·튐·방울·거품·부스러기 파티클 — `ParticleFxKit`, 분수 파티클 도구를 함께 쓰게 뺐다). 모두 화면에 보일 때만 움직이는 겉모습(네트워크 무관).
    - 공장 소리: `AMB_*` 자리마다 `AmbientEmitter(SoundId.AmbFactory)` — 옛 `Game_ChocolateFactory` 기계실 4곳과 같은 소리(건물마다 1~3곳: 방·톱니·배수관·굴뚝).
    - 재료 건물: `Socket_<재료>`(받침 위 재료 모양, `QuadrantBuilding`이 칠함)·`Repair_Point`(1.3 m)·`ESC_Glow`(가동 빛기둥, 꺼 둔 채 — 가동되면 켜짐)·방 빛. 일반 건물에는 꽂는 곳이 없다.
    - 빛: 방 빛 1 + 문 통로마다 1(그림자 없음).
    - 모델 방향: 가져온 FBX(축 변환 굽기)는 Blender 앞(−Y)이 −Z를 봐서, json(앞 = +Z) 기준으로 모델을 180° 돌린다(처음 빌드에서 문 통로 시험이 뒷문 간판 기둥에 걸려 찾았다).
  - 정리: 놀이공원 재료 건물의 채움 상자 계산을 `BuildingFill`로 옮겨 두 맵이 함께 쓴다 — 놀이공원 4건물을 다시 만들어 상자 수가 그대로임을 확인(113/119/78/108).
  - §40 소품 10종도 같은 방식으로 가져와 프리팹(`Prefabs/ChocolateFactory/Props/CHO_*`, 기둥 3종 캡슐·나머지 상자 충돌).
- U2 확인용 씬 `Assets/Scenes/Maps/Test/Test_ChocolateFactoryBuildings.unity`(`ChocolateFactoryBuildingsScene`): `Test_ChocolateFactory`(놀 수 있는 테스트 맵)를 복사해 놀이 공간 밖(x +320 m)에 건물 8개를 두 줄로(앞문이 가운데 길을 봄), `CHO_FL_Basic` 바닥(220×120 m), §40 소품 59개(가로등·벤치·깃발·상자·자루·카트·파이프·펜스·배너), 쿠키·괴물 스폰을 길로.
- V1 검증:
  - 컴파일·Console: 오류 0(새 스크립트 11개 + 놀이공원 빌더·분수 빌더 정리). EditMode `ChocolateFactoryBuildingTests` 8/8 — 회전 각도·흐름·컨베이어 계산, 건물마다 두 장 문 2개(문 ID 다름·컨트롤러·kinematic·문짝 상자 2×5.4 m·경첩 간격 4 m), 채움 상자·방 충돌·겉 메시 충돌 없음·공장 소리 AmbFactory·방 빛, 움직이는 부분(기어 공장 톱니 4, 분쇄기 회전 10·컨베이어·초콜릿 줄기, 가마솥 줄기·받는 통·튐, 공장 연기 3개 반복·미리 돎), 재료 건물 꽂는 곳·수리 자리 1.3 m·빛기둥·재료 간판, 확인 씬 건물 8·문 16 ID, **문 16개를 연 채 바깥 3 m → 문 → 방 벽 → 방 안 2 m, 앞문 안 → 뒷문 안을 쿠키(반경 0.46)·괴물(반경 0.9 — 실제 0.31) 캡슐로 쓸어 막힘 없음**. 놀이공원 `CarnivalMapTests` 6/6·`Request1021Tests` 8/8(정리한 빌더 영향 없음).
  - Play Mode(`Test_ChocolateFactoryBuildings`, 실제 쿠키 + 실제 입력 `EditorMove`·`EditorInteractPress`): 8개 건물 모두 앞문 바깥에서 E → 문이 안쪽으로 열림(OpenInward) → 통로·방을 지나 → 뒷문 안에서 E → 바깥쪽으로 열림(OpenOutward) → 뒷문 밖 6 m까지 6/6 지점 도착. 분쇄기 건물 안에서 1.5초 동안 회전 부품 10/10 돎, 벨트 조각 7/7 움직임, 초콜릿 흐름 2/2, 확인 씬 파티클 9/9 재생, 쿠키 30 m 안 공장 소리(AmbFactory) 3곳 재생. Console 오류 0(경고는 순간이동에 대한 NetGuard 안내뿐).
  - 처음 빌드에서 고친 것: 가져온 FBX 방향이 json과 180° 달라 문 통로 시험이 뒷문 간판 기둥에 걸림 → 모델을 180° 돌리고 회전축을 부품 로컬로 바꿈. 확인 씬에서 재료 건물 빛기둥이 켜져 보임 → 프리팹에서는 꺼 둠(가동 때 `QuadrantBuilding`이 켬). 초콜릿 줄기가 어두워 안 보임 → 흐름 텍스처를 밝히고 약하게 빛나게.
  - 사진: Unity Play Mode `chb/unity_exteriors.jpg`(건물 8 앞 + 공장 연기)·`unity_doors.jpg`(열린 문·문 옆 재료 간판)·`unity_interiors.jpg`(방 안 8 + 분쇄기)·`unity_moving.jpg`(가마솥 배수관·분쇄기 출구·벨트·꽂는 곳), Blender `chb/sheet_<건물>.jpg`.
- 남은 것(맵 작업 때): 실제 초콜릿 공장 맵 씬에 배치(사분면 재료 건물 `QuadrantBuilding` 연결·통행 검사), 문 ID는 건물마다 한 번 놓는 전제(같은 건물을 한 씬에 두 번 놓으면 ID가 겹침).

## 42. 2026-10-26 초콜릿 공장 실제 맵 — Unity 옮기기·배치·꾸미기

**요청**
- 만든 오브젝트를 캔디숲·놀이공원 때처럼 배치한다(가운데 술래방, 십자 큰길, 사분면 재료 건물, 가장자리 볼거리).
- 맵 타일은 사분면마다 바닥 예시(§40 광장)처럼 섞어 깐다.
- 사분면마다 쿠키가 숨을 수 있는 오브젝트를 4개씩 둔다.
- 맵 크기를 캔디숲처럼 늘린다(반지름 155 m).
- 괴물이 쿠키를 잡을 수 없는 자리가 없어야 한다. 괴물·쿠키가 못 지나가는 공간이 없어야 한다.
- 사분면마다 재료를 넣는 방 안에 재료를 끼우는 오브젝트를 둔다.
- 먼저 빠진 오브젝트 9종(술래방·출구 게이트·공장 기계·지게차·포장 기계·CCTV·안내판·초콜릿 진열대·케이크 장식) + 숨는 창고를 Blender로 만들고 사진을 보인다(완료, 아래 MP0).

**배치**(놀이공원 §36과 같은 틀)

| 항목 | 내용 |
|---|---|
| 크기 | 반지름 155 m, 둥근 펜스(`CHO_Fence` 1.6배), 출구 게이트 4(동서남북), 펜스 밖 큰 공장 기계·배관·상자 더미 고리(충돌 없음) |
| 가운데 | 초콜릿 술래방 `CHO_MonsterRoom`(반지름 12 m, 문 4 = 12·3·6·9시, 괴물만 지나감) |
| 재료 건물 | 반지름 100 m, 정문이 가운데: Q1 북서 기어 · Q2 북동 마카롱 바퀴 · Q3 남서 초콜릿 원유 · Q4 남동 쿠키 바퀴(§41 프리팹 — 방 안 꽂는 곳 `Socket_<재료>`·수리 자리·재료 간판). 레시피 건물 재료 고정 |
| 일반 건물 | 반지름 124 m, 큰길에서 20°: 가마솥(Q1 북쪽) · 공장(Q2 동쪽) · 톱니바퀴와 분쇄기(Q3 서쪽) · 초콜릿 바(Q4 남쪽) — 문으로 드나드는 큰 볼거리 |
| 숨을 곳 | 사분면마다 숨는 창고 `CHO_Shed` 4 = 16(반지름 46·68 m, 앞뒤 문이 둘레 방향) |
| 꾸미기 | 사분면 케이크 광장(케이크 장식·벤치 3·가로등 2·깃발 2), 작업장 4(공장 기계·포장 기계·초콜릿 진열대·지게차), CCTV 2, 흩어 놓은 소품, 큰길 양옆 가로등·배너, 둥근 산책길(반지름 80 m) 가로등, 안내판 4 |
| 바닥 | 1 m 타일(§40). 큰길 = 기본 + 가운데 초콜릿 조각 두 줄 + 가장자리 격자 배수구, 산책길 = 초콜릿 조각 길. 사분면은 4 m 칸마다 무늬 — Q1 분쇄기 창살·격자 많이, Q2 젤리 많이, Q3 초콜릿 길·격자, Q4 고루 |
| 표시 | 상자 · 로켓 · 무지개 · 쿠키 스폰(캔디숲 규칙) |

![배치 미리보기(위에서)](images/r43_chocolate_layout_preview.png)

**설계**
- 맵 빌더 `ChocolateFactoryMapBuilder`(Test_ChocolateFactory → `Assets/Scenes/Maps/ChocolateFactory.unity`). 둥근 맵 공통 부분(술래방 벽 고리·문, 출구 충돌·받침·열린 표시, 펜스 충돌 고리, 표시 자리, 빛, 스폰·마녀, 빌드 설정, 레시피 고정, 통행 목표)은 `RoundMapKit`으로 빼서 놀이공원 빌더와 함께 쓴다(놀이공원 결과는 그대로).
- 바닥: 창살 타일은 실제 구멍·구덩이가 있어 맵용은 모서리 깎기를 뺀 판(342·202 삼각형)을 쓰고, 32 m 조각·종류마다 한 메시로 묶는다. 걷는 판(0 m 충돌)은 그대로, 맨땅은 0.3 m 아래 보이는 판으로 바꿔 구덩이가 가려지지 않게 한다. 방·창고처럼 제 바닥이 있는 곳은 타일을 깔지 않는다(깜빡임 방지).
- 소품 충돌: 기둥 모양(가로등·깃발·배너·CCTV·안내판·케이크)은 캡슐, 나머지는 상자(최소 2.6 m — 위에 올라가 괴물 손이 안 닿는 자리 방지, 벤치 1.1 m).
- 통행 검사: 몸 크기 5가지, 쿠키·괴물 모두 막힌 공간 0, 괴물이 못 오는 쿠키 자리 0, 목표(상자·수리 자리·탈출구·로켓·무지개·스폰·창고 안·건물 방) 모두 닿음. 창고 문 2.8 m는 격자 괴물(3.6 m)보다 좁아 놀이공원 텐트처럼 안에서도 출발시키고 Play Mode로 실제 괴물 출입을 확인한다.

| 단계 | 내용 | 상태 |
|---|---|---|
| MP0 | 빠진 오브젝트 9종 + 숨는 창고 Blender 제작·사진, 배치 설계·미리보기 | ✅ |
| MP1 | Unity 가져오기(맵 오브젝트·창고·바닥 타일 묶음, 재질)·소품/창고 프리팹 | ✅ |
| MP2 | 실제 맵 씬 `ChocolateFactory`(배치·바닥·창고·건물·출구·펜스·표시·조명·레시피·빌드 설정) | ✅ |
| MP3 | 통행·잡기 검사 CLEAN과 수정 | ✅ |
| MP4 | 컴파일·Console·EditMode 시험·Play Mode 확인·사진·문서 | ✅ |

### 42.1 결과 기록

- MP0 Blender(`cho/cho_props2_build.py`·`cho_shelter_build.py`, FBX 모두 1 MB 이하 — 100 MB 규칙: 내보낼 때 90 MB를 넘으면 겉 메시를 줄이는 장치를 `ride_common.export`에 넣었다):

| 오브젝트 | 크기(m) | 삼각형 |
|---|---|---|
| CHO_MonsterRoom 술래방(반지름 12, 벽 5 m, 문 4×4.5) | 25.5×25.5×7.6 | 34,604 |
| CHO_MonsterRoomDoor 술래방 문 | 4.0×0.55×4.5 | 2,256 |
| CHO_ExitGate 출구 게이트(트인 폭 5.6) + 문짝 L/R + 레버 | 9.1×2.2×8.6 | 6,676 |
| CHO_FactoryMachine 공장 기계 | 2.7×1.8×3.3 | 5,148 |
| CHO_Forklift 지게차 | 2.9×1.4×2.8 | 4,924 |
| CHO_PackingMachine 포장 기계 | 4.2×1.4×3.4 | 2,232 |
| CHO_CCTV | 0.6×1.4×3.3 | 1,268 |
| CHO_Signboard 안내판 | 2.1×0.9×3.1 | 1,930 |
| CHO_ChocoShelf 초콜릿 진열대 | 2.0×0.7×2.6 | 6,550 |
| CHO_CakeDeco 케이크 장식 | 2.1×2.1×1.9 | 9,928 |
| CHO_Shed 숨는 창고(안 8×8 m, 벽 4 m, 앞뒤 문 2.8×3.2, 충돌 상자·빛·실내 소리 표시) | 9.7×9.7×7.1 | 11,060 |

- MP1 Unity(`Assets/Maps/ChocolateFactory/Models/MapObjects/` FBX 15 + 텍스처 9 + `materials.json`, `Models/Floor/` FBX 5 + 텍스처 21): `ChocolateFactoryAssets.BuildMapObjects`(메뉴 `Build Chocolate Factory Buildings`에 포함) — 재질 다시 잇기 96칸, 소품 프리팹 17(§40 10 + §42 7, `Prefabs/ChocolateFactory/Props/`), 숨는 창고 `Prefabs/ChocolateFactory/CHO_Shed.prefab`(충돌 상자 13·빛 3·실내 소리 상자). 구조물(술래방·게이트·문짝·레버)은 맵 빌더가 FBX를 그대로 놓고 충돌을 상자로 준다.
  - 소품 충돌: 기둥 모양(가로등·깃발·배너·CCTV·안내판·케이크)은 캡슐, 나머지 상자는 최소 2.6 m(벤치 1.1 m, 펜스 2.4 m).
  - 맵용 창살 타일은 모서리 깎기를 뺐다(분쇄기 1,974 → 342, 격자 1,162 → 202 삼각형).
- MP2 씬 `Assets/Scenes/Maps/ChocolateFactory.unity`(`ChocolateFactoryMapBuilder`, 메뉴 `Build Chocolate Factory Map Scene`): 일반 건물 4, 꾸미기 317, 펜스 밖 배경 52, 바닥 타일 73,840장(1 m, 32 m 조각·종류마다 메시 하나), 표시 58(상자 40·로켓 6·무지개 8·스폰 4), 점광원 134. 레시피 건물 재료 고정 Q1 Gear·Q2 MacaronWheel·Q3 ChocolateOil·Q4 CookieWheel. 빌드 설정·판마다 고르는 맵 목록에서 `Test_ChocolateFactory`를 대신하고 `SceneNames.RealMapScenes`에 넣었다.
  - 공통 도구 `RoundMapKit`: 놀이공원 빌더도 이것을 쓰도록 정리했다 — 놀이공원 씬을 다시 만들어 정리 전과 묶음별 물체 수·충돌체 수·위치가 같음을 확인.
  - 바닥: 걷는 판(0 m 충돌)은 보이지 않게 하고 0.3 m 아래 보이는 판을 맵 바로 아래 눕혀 둔다(처음에 테스트 맵 `Ground` 묶음 아래에 넣었더니 FBX 축 변환 때문에 판이 세로로 서서 큰 벽처럼 보였다 — Play Mode 사진에서 찾아 고쳤다).
- MP3 통행 검사(`Check Chocolate Factory Passability`) — **10/10 CLEAN**: ① 맵 전체(기준 괴물 반경 1.8 m) 몸 5가지, ② 건물 방·문 복도 안(괴물 반경 0.9 m — 실제 0.31 m의 세 배, §41 문 통로 시험과 같은 값) 몸 5가지. 갇힌 빈터 0, 괴물이 2.5 m 안으로 못 오는 쿠키 자리 0, 목표 90곳(상자·로켓·무지개·스폰·탈출구·창고 안 16·건물 방 8·꽂는 곳 앞 4) 모두 닿음. 검사 도구에 괴물 몸 반경 옵션(`Options.MonsterRadius`)을 더했다.
  - 처음 검사에서 고친 것:
    - 창고 16채 안이 쿠키 전용: 기준 괴물은 머리 위 3.75 m까지 비어야 하는데 지붕 아래가 3.2 m → 벽 4.0 m·문 3.2 m로 다시 만들었다(Blender).
    - 건물 문짝(2 m, 경첩 간격 4 m)을 열면 5 m 복도가 3.8 m만 남아 기준 괴물이 못 들어감 → 문짝을 2.4 m로 늘려 경첩을 복도 벽 쪽으로(열었을 때 4.6 m).
    - 방 안 소품(마카롱 탑·가마솥·원유 탱크·생산 줄)은 기준 몸이 돌 수 없어 방 안은 ②로 따로 잰다. 꽂는 곳은 받침 가운데 대신 쿠키가 재료를 꽂으며 서는 자리(받침 앞 1.5 m)를 목표로 한다.
    - 분쇄기 건물 정문 앞 초콜릿 바 받침(0.75 m)에 얇은 쿠키만 올라가 벽 틈에 숨음 → 방·복도 밖 낮은 받침을 2.6 m 상자로 덮는다(건물 프리팹 `COL_Ledges`, 가마솥·분쇄기에 1개씩).
- MP4 검증
  - 컴파일·Console 오류 0. EditMode 전체 335/335 통과(문 방향 시험을 더하기 전), 이후 초콜릿·놀이공원 맵 시험 22/22, 새 `ChocolateFactoryMapTests` 8개(레시피 고정·바닥 무늬·창고 프리팹 문/안·소품 충돌 높이·씬 배치·45° 문 안쪽 방향·가로등 빛·통행 보고)와 `ChocolateFactoryBuildingTests` 8/8(문짝 2.4 m·경첩 4.8 m로 갱신, 빈 씬에서 재도록 고침)·`CarnivalMapTests` 6/6.
  - **문 버그 수정(`InteractableDoor`)**: 상자 문짝의 두께 방향을 월드 범위로 골라, 건물째 45° 돌려 놓은 문은 범위가 정사각형에 가까워 방향을 잘못 알았다 — 옆에서 다가온 캐릭터를 "안쪽"으로 보고 문을 캐릭터 쪽으로 열어 막혔다(Play Mode에서 마카롱 정문·원유 뒷문). 상자 자기 축으로 재도록 고쳤다(반듯한 문은 결과가 같다).
  - Play Mode(오프라인 방, 실제 쿠키·괴물, 가는 길의 문은 E키처럼 연다): 걷기 21개 모두 도착 — 괴물: 재료 건물 4곳 정문 → 꽂는 곳 앞, 일반 건물 4곳 방 가운데, 창고 4곳 안 / 쿠키: 재료 건물 4곳 뒷문 → 꽂는 곳 앞, 창고 4곳 안, 동쪽 출구. 재료 Q1 Gear·Q2 MacaronWheel·Q3 ChocolateOil·Q4 CookieWheel. 술래방 안에 넣은 쿠키는 문 밖(15 m)으로 나온다. Console 오류 0(경고는 시험용 순간이동 NetGuard 안내뿐).

![실제 맵 — 술래방·출구·큰길·가장자리 건물·꽂는 곳·창고 안](images/r43_overview.jpg)
![사분면 — 재료 건물·숨는 창고·광장과 바닥](images/r43_quadrants.jpg)
![통행 지도(초록 = 쿠키·괴물 모두)](images/r43_passability.png)
![새 오브젝트(Blender) — 술래방·게이트·창고](images/r43_structures.jpg)
![새 오브젝트(Blender) — 소품 7종](images/r43_props.jpg)

- 남은 것: 두 사람 이상 멀티에서 45° 문 여닫기·건물 안 잡기 확인. 초콜릿 공장 건물 FBX 중 100 MB 넘는 2개(기어 115·마카롱 133 MB)는 §41에서 만든 그대로다(이번에 다시 내보내지 않음 — 다시 만들 때 90 MB 장치로 줄어든다).


### 42.2 사용자 확인 후 수정(2026-10-26)

- **창고 선반 깜빡임(z-fighting)**: 꽉 찬 선반 상자에 같은 길이의 금색 판 3장이 박혀 면이 같은 평면에 겹쳤다 → 뒤판·옆판 2·윗판의 열린 틀 + 옆판 사이에 끼운 판으로 다시 만들었다(Blender `cho_shelter_build.py`). 바닥판도 벽 안쪽 면에서 1 cm 떨어뜨렸다. 충돌 상자 `COL_Shelf`는 그대로.
- **스파이 시점 로켓이 무엇인지 알 수 없음**: 스파이는 로켓을 벽 너머 투시 실루엣(`XRayMarker`)으로 보는데, 투시 재질을 재질 목록 끝에 한 장 덧붙이는 방식이라 Unity가 **마지막 부분 메시에만** 그렸다. 초콜릿 공장 로켓은 재질 13개라 조각만 빛났다.
  - `XRayMarker`: 렌더러마다 같은 메시를 모든 부분 메시에 투시 재질로 그리는 사본(자식 `XRay`)을 둔다(정적 배칭된 렌더러만 예전 방식). 안쪽 채움 세기 인자(`Init(color, fill)`)와 가까이 오면 끄기(`HideWithin`)를 더했다 — 다른 맵 로켓·열린 탈출구·경보 표시도 같은 코드를 쓴다.
  - `SpyRocket`: 채움 0.55(기본 0.25)로 멀리서도 로켓 모양 덩어리로 보이고, 14 m 안에서는 끈다(가까이서는 자기 부품끼리 가린 곳까지 비쳐 얼룩져 보인다).
  - 확인: EditMode `EscapeTests.XRayMarker_CoversEverySubMesh`(부분 메시 3개 모두 칠함·원래 재질 그대로·가까운 카메라에서 꺼짐) 포함 56/56. Play Mode 스파이: 창고 안·60 m 밖 벽 뒤에서 로켓 전체가 주황 실루엣으로 보임, 6 m에서 꺼지고 37·57 m에서 다시 켜짐. Console 오류 0.

![스파이 시점 로켓 투시 — 창고 안, 60 m 벽 뒤, 가까이](images/r43_spy_rocket.jpg)


## 43. 2026-10-27 괴물 이탈·재입장을 반복하면 시작 때 호스트만 대기실에 남고 괴물 없는 판이 시작됨

**요청**
- 이 순서를 여러 번 반복하면 가끔 생긴다: 괴물이 게임 중간에 나감 → 대기실로 돌아옴 → 괴물이었던 사람이 다시 들어옴.
  - 호스트가 시작 버튼을 눌러도 호스트만 GameScene으로 가지 않는다.
  - GameScene에 간 사람들은 괴물이 없는데도 판이 진행된다.
- 소스를 읽고 실제 코드에 맞춰 상세 계획을 쓴다(이번에는 계획만, 구현은 승인 뒤).

### 43.1 지금 코드의 흐름(읽은 파일 기준)

| 단계 | 코드 | 하는 일 |
|---|---|---|
| 시작 버튼 | `GameLobbyController.StartGame`(310~314) → `GameStartAuthority.RequestStart`(27~41) | 호스트가 실행 방장이면 바로 `TryStart`. 아니면 `StartGameRequest`를 `ReceiverGroup.MasterClient`로 보낸다 |
| 방장 쪽 실행 | `GameLobbyController.OnEvent`(112~133) → `GameStartAuthority.TryStart`(44~81) | 아래 순서로 확인한다. 하나라도 걸리면 시작하지 않는다.<br>① `IsIntendedMaster`: 로컬 캐시로 지금 방장이고 정책상 자격자인지<br>② 요청자가 호스트인지<br>③ 이미 시작했는지(3초)<br>④ `IsReady` = 정원이 찼고 괴물 수(배열 길이)가 맞는지<br>통과하면 Room Props(PrepareEndTime·맵·스파이·캐릭터)를 쓰고, `IsOpen=false`, `LoadLevelForRoom(map)` |
| 씬 이동 | `RoomSceneTransition.LoadLevelForRoom`(13~24) → PUN `LoadLevel`(PhotonNetwork.cs:3057) | 방장이 `curScn` Room Prop을 바꾸고 자기는 바로 로드한다. 로드 중에는 메시지 큐를 멈춘다 |
| 따라가기 | PUN `PhotonHandler.OnRoomPropertiesUpdate`(271) → `LoadLevelIfSynced`(PhotonNetworkPart.cs:2093) | **이 순간 로컬에서 방장이면 아무것도 하지 않는다**(2095행 `PhotonNetwork.IsMasterClient` → return). 다시 확인하는 때는 다음 Room Props 변경과 방 입장 응답뿐이다 |
| 호스트·방장 | `RoomState.HostActor`(106~113)<br>`DesiredMasterActor`(128~139) | 호스트 = 최소 ActorNumber(괴물 여부와 무관)<br>실행 방장 = 괴물이 아닌 사람 중 최소 ActorNumber<br>→ **호스트가 괴물이면 둘이 다른 사람이다** |
| 방장 정책 | `MasterClientPolicy.EnforcePolicy`(77~90)<br>`ReclaimIfTaken`(43~58) | 방장이 자격자에게 `SetMasterClient`를 보낸다. `requestedActor`는 `OnMasterClientSwitched`가 와야만 풀린다<br>방장이 바뀔 때마다 모든 클라이언트가 자기 캐시로 "자격자 = 나"인지 보고 즉시 되찾는다(10초에 3번까지) |
| 괴물 이탈(맵) | `RoomLifecycleWatcher.OnPlayerLeftRoom`(13~40) | 방에서 **나간** 괴물만 센다. 남은 괴물이 0명이면 5초 뒤 대기실로 돌아간다 |
| 대기실 복귀 | `RoundStateResetter`(14~55) | 방장이 판 키(괴물 목록 포함)를 지우고 방을 다시 연다. 괴물 목록이 지워지면 자격 방장은 다시 최소 번호(대개 호스트)가 된다 |

### 43.2 원인 분석

**두 증상이 한 사람에게서 나온다**
- "호스트만 못 감"과 "괴물 없는 판"이 함께 나오는 경우는 **호스트가 이번 판 괴물(가마솥에 들어간 사람)인 판**으로 좁혀진다.
- 호스트가 실행 방장이면 `TryStart` 안의 `LoadLevel`로 자기가 가장 먼저 씬을 로드하므로 남을 수 없다(PhotonNetwork.cs:3069~3071).
- 그러니 남은 호스트는 실행하지 않은 쪽이다. 실행 방장이 아닌 호스트는 정책상 괴물인 호스트뿐이다.
- 괴물이 대기실에 남으면 맵에는 괴물이 없다. 그 괴물은 방을 나간 게 아니어서 맵의 이탈 감시도 반응하지 않는다.

**코드에서 확인한 빈틈**

| # | 빈틈 | 위치 | 결과 |
|---|---|---|---|
| H1 | PUN은 `curScn`이 바뀐 순간 **로컬 방장인 클라이언트는 따라가지 않는다**. 이후에는 다음 Room Props 변경이 있어야 다시 확인한다. 우리 코드에는 "내 씬이 방의 씬과 같은가"를 보는 곳이 없다 | PhotonNetworkPart.cs:2095 | 시작 직후 방장이 괴물 호스트에게 넘어가면(아래 R1·R2) 호스트가 대기실에 그대로 남는다. 방장이 대기실에 있으니 맵에는 방장이 없다. 맵의 방장 전용 로직(이탈 감시·`GamePhaseStarter`·권위 처리)이 돌지 않는다. 다만 PrepareEndTime은 이미 써졌으므로 각자 화면의 준비 카운트다운은 흘러간다 = "괴물 없이 진행" |
| H2 | `TryStart`가 **방장 교체가 진행 중인지 모른다**. `IsIntendedMaster`는 로컬 캐시만 본다. `requestedActor`(보낸 교체 요청)는 `MasterClientPolicy` 안에 숨어 있다 | GameStartAuthority.cs:127, MasterClientPolicy.cs:18 | 교체 요청을 보낸 직후, 또는 남이 되찾기를 보낸 직후에도 시작이 실행된다. 서버는 교체를 먼저 처리하고 `curScn`을 나중에 처리할 수 있다 → H1 |
| H3 | `requestedActor`에 시간 제한이 없다. `SetMasterClient`의 반환값을 보지 않는다. CAS 실패(서버의 방장이 이미 다른 사람)면 콜백이 없어 다시 시도하지 않는다 | MasterClientPolicy.cs:82·87·88 | 괴물이 방장으로 남거나, 자격자가 아닌 사람이 방장으로 남는 창이 생긴다 |
| H4 | 되찾기가 **방장 교체 콜백 안에서 로컬 캐시로 즉시** 판단한다. 횟수 제한은 `static`이라 씬을 넘어 누적된다 | MasterClientPolicy.cs:24~25·43~58 | 사이클마다 교체가 몰린다(복귀 → 괴물 목록 초기화 → 재입장 → 가마솥 확정). 캐시가 늦은 사람의 되찾기와 정책 교체가 엇갈려 방장이 오간다(R2). 3번을 넘기면 10초 동안 되찾지 않아 잘못된 방장이 남는다 |
| H5 | 맵에서 **도착하지 않은 괴물**을 감지하지 않는다. 방에 남아 있으면 `OnPlayerLeftRoom`이 오지 않는다 | RoomLifecycleWatcher.cs:13 | 괴물 없는 판이 끝까지 간다 |
| H6 | 시작 조건이 "모두 대기실에 들어와 메시지를 받고 있음"을 보지 않는다. 괴물 수는 배열 길이만 센다(방에 있는지 교집합을 내지 않음) | GameStartAuthority.cs:24, RoomState.cs:82~91 | 막 재입장한 사람이 아직 대기실을 로드하는 중일 때도 시작된다. 이미 나간 번호가 목록에 남아 있어도 "괴물 완료"로 본다 |
| H7 | 씬 로드가 끊기면 메시지 큐를 되살리는 장치가 PUN에만 있다. PUN은 새 로드를 시작할 때 진행 중이던 로드를 `allowSceneActivation=false`로 버린다 | PhotonNetworkPart.cs:2166~2175 | 드물지만 큐가 멈춘 채 남으면 그 클라이언트는 이후 씬 동기화를 아예 받지 못한다(안전망 수준) |

**왜 반복하면 생기나**
- 한 사이클 안에서 방장 교체가 짧게 여러 번 일어난다.
  - 맵에서 괴물이 나감
  - 복귀하면 `RoundStateResetter`가 괴물 목록을 지움 → 자격 방장이 호스트로 바뀜
  - 재입장
  - 가마솥 확정 → 호스트가 괴물이면 방장이 두 번째 입장자에게 넘어감
- 이 교체가 시작 버튼과 1초 안팎으로 겹치는 판에서만 엇갈린다. 그래서 "가끔" 생긴다.

**엇갈림 후보**(로그로 확정할 것 — SY0)
- **R1 시작과 교체 요청이 엇갈림**
  - 방장 A가 `TryStart`를 실행하는 순간, A가 보낸 교체 요청이나 다른 클라이언트의 되찾기 요청이 아직 서버에서 처리 중이다.
  - 서버 처리 순서: "방장 = 호스트(괴물)" → A의 `curScn` 변경.
  - 호스트는 `curScn`을 받는 순간 방장이다 → H1로 남는다.
- **R2 되찾기 다툼**
  - 호스트는 가마솥 확정 직후 자기 캐시로 "나는 자격자"라고 판단해 되찾는다. 캐시 응답 순서와 교체가 엇갈린 경우다.
  - 동시에 A의 정책은 "호스트는 괴물"이라 넘겨준다.
  - 이렇게 방장이 오가는 도중에 시작 요청이 A에 닿는다 → R1과 같은 결과.
- **R3 교체 요청이 멈춤**
  - H3 때문에 괴물 호스트가 방장으로 남는다.
  - 시작 요청은 `ReceiverGroup.MasterClient`, 곧 호스트 자신에게 가서 `NotMaster`로 끝난다.
  - 그 사이 다른 교체 때문에 A가 방장이 되고, 쌓인 요청이 처리되면 R1 상황이 된다.

> 세 후보 모두 끝은 같다: **"`curScn`이 바뀔 때 씬에 없는 사람이 방장"**. 그래서 고칠 때는 어느 후보였든 스스로 복구되게 만들고(F1·F2), 엇갈림 자체도 줄이며(F3·F4), 로그로 실제 경로를 확인한다(F5).

### 43.3 고치는 방법

**F1 방 씬 따라가기 `RoomSceneFollower`**(`Assets/02. Scripts/Core/`, 씬 전환에도 남는 오브젝트 — `RoomPropertyGuard`와 같은 방식으로 만든다)
- 0.5초마다 확인한다. 방 안에 있고, `curScn`이 있고, 활성 씬이 그와 다르고, PUN 로드 중(`PhotonNetwork.LevelLoadingProgress` 0~1)이 아닌 상태가 1초 넘게 이어지면 `PhotonNetwork.LoadLevel(curScn)`을 부른다.
  - **방장이어도 부른다** — H1을 메운다.
  - 방장이 부를 때 PUN의 `SetLevelInPropsIfSynced`는 값이 같으니 Props를 다시 쓰지 않는다(2144행). 그래서 다른 사람에게 영향이 없다.
- 남아 있던 방장이 맵에 들어가면 맵의 `MasterClientPolicy`가 자격자에게 권한을 다시 넘긴다(괴물이면 쿠키에게). 맵에 방장이 없는 상태도 함께 풀린다.
- 큐 안전망(H7): `IsMessageQueueRunning=false`이고 로드 중이 아닌 상태가 3초 넘게 이어지면 다시 켜고 경고 로그를 남긴다.
- 씬이 로드될 때마다 Player Prop `LoadedScene`(본인이 씀, 판이 바뀌어도 유지)에 활성 씬 이름을 쓴다 — F2·F4가 쓴다.
  - `NetKeys` Scope 표에 Writer.Self로 등록해 `RoomPropertyGuard`가 정상 쓰기로 본다.
- 판단은 순수 함수 `SceneSyncRules.ShouldFollow(curScn, activeScene, isLoading, mismatchSeconds)`로 빼서 EditMode로 시험한다.
- 대상: GameLobbyScene ↔ 맵 씬 전부. 방 밖의 LobbyScene은 `curScn`이 없으니 해당 없음.

**F2 맵 도착 감시**(맵 씬, 방장 — `RoomLifecycleWatcher`에 추가)
- 맵에 들어온 뒤 `SceneLoadGrace + MonsterArrivalTimeout`(새 `GameSettingsSO` 값, 기본 10초) 동안 괴물들의 `LoadedScene`을 본다(`MonsterRoster.Current()` ∩ 방에 있는 사람).
  - 그동안은 F1이 늦은 괴물을 끌어온다.
- 시간이 다 됐는데 도착한 괴물이 0명이면 기존 "괴물 모두 이탈" 흐름과 똑같이 처리한다.
  - `MonsterDepartedAt` → 5초 경고(`MonsterDepartureBanner`) → 대기실 복귀. 지금 이 처리를 하는 부분은 `BeginMonstersGoneReturn(reason)` 메서드로 묶어 두 경로가 같이 쓴다.
- 일부만 도착했으면 판을 계속한다(여러 괴물 중 일부 이탈과 같은 규칙). 늦게 들어온 괴물은 `PlayerSpawner`가 평소대로 술래방에 스폰한다.
- 순수 함수 `MonsterArrival.Missing(monsters, loadedScenes, mapScene)`(EditMode 시험).

**F3 방장 정책 보강**(`MasterClientPolicy`)
- 교체 요청에 시간을 기록한다. 2초 안에 교체 콜백이 없으면 다시 보낼 수 있게 한다. `SetMasterClient`가 false를 돌려주면 바로 풀고 로그를 남긴다(H3).
- 바깥에서 읽을 수 있게 `static bool SwitchPending`과 `static double LastSwitchTime`(마지막 교체 시각)을 둔다. F4가 쓴다.
- 되찾기(H4):
  - 콜백에서 바로 보내지 않고 0.5초 뒤 다시 판단한다. 그때도 "자격자 = 나, 방장 ≠ 나"일 때만 보낸다(캐시 응답이 따라올 시간을 준다).
  - **내 활성 씬이 `curScn`과 다르면 되찾지 않는다** — 씬에 없는 사람은 방장이 되면 안 된다.
  - 판단은 `NetSecurityRules.ShouldReclaimMaster`에 인자(`inRoomScene`)를 더해 순수 함수로 둔다.
- 횟수 제한 값은 인스턴스(씬) 단위로 바꿔 사이클 사이에 누적되지 않게 한다.

**F4 시작 조건 보강**(`GameStartAuthority`)
- `IsReady()`(호스트 버튼 활성과 방장 실행이 같이 씀)에 조건을 더한다. 조건이 모자라면 버튼이 잠겨 있으니 엇갈린 클릭 자체가 줄어든다.
  - 모든 사람의 `LoadedScene == GameLobby` — 재입장자가 아직 로드 중이면 시작하지 않는다.
  - 괴물 수는 **방에 있는 괴물만** 센다(`MonsterRoster.Remaining`). `RoomState.IsMonsterSelectionComplete`도 같은 계산으로 고친다.
- `TryStart`에서만 더 확인하는 것(새 결과 `Result.Settling`):
  - 방장 교체 요청이 진행 중(`MasterClientPolicy.SwitchPending`)
  - 마지막 방장 교체 뒤 1초가 지나지 않음
  - 실행 방장 판단 `IsIntendedMaster`를 캐시 대신 방장이 마지막으로 보낸 괴물 목록(`MonsterRoster.Current()`) 기준으로 계산
- `Settling`이면 호스트는 버튼 쿨다운(2초) 뒤 다시 누르면 된다.
  - 호스트 화면에는 안내 문구를 짧게 보인다. 문구는 기존 상태 문구처럼 인스펙터 필드에 둔다 — 코드에는 한글을 넣지 않는다.
- 판단은 순수 함수 `StartReadiness.Evaluate(...)`(교체 중·안정 시간·모두 대기실·방에 있는 괴물 수)로 빼서 EditMode로 시험한다.

**F5 진단 로그 `RoomSyncLog`**(`Core/`, 정적)
- 다음 순간마다 한 줄씩 남긴다:
  - 방장 교체
  - `curScn` 변경
  - 시작 요청 보냄·받음과 `TryStart` 결과
  - 정책의 교체·되찾기 요청
  - F1의 따라가기·큐 복구
  - F2의 도착 판정
- 한 줄 내용:
  - 나 / 방장 / 호스트 / 자격 방장
  - 괴물 목록(캐시 / 방장이 보낸 값)
  - `curScn` / 활성 씬
  - 큐 / 로드 중 / 교체 요청 중
- 접두어 `[RoomSync]`. 문제가 다시 생기면 각 클라이언트의 Player.log에서 이 줄만 모아 보면 R1~R3 중 어느 경로였는지 바로 보인다.

### 43.4 확인 방법

- **EditMode 시험**(새 시험 묶음 `RoomSyncTests`):
  - `SceneSyncRules.ShouldFollow`: 방장도 따라감, 로드 중이면 기다림, 1초 미만은 기다림, 같은 씬이면 아무것도 안 함
  - `StartReadiness.Evaluate`: 교체 중 → Settling, 교체 0.5초 뒤 → Settling, 한 명이 아직 맵/로비 씬 → NotReady, 나간 괴물 번호만 남음 → NotReady, 정상 → Ready
  - `ShouldReclaimMaster`: 씬 밖이면 되찾지 않음, 기존 경우는 그대로
  - 교체 요청 시간 제한: 2초 뒤 다시 보낼 수 있음
  - `MonsterArrival.Missing`: 일부 도착 / 모두 도착 / 0명 도착
  - 기존 시험 전부 통과
- **Play Mode(오프라인 방, 한 사람)**:
  - 대기실에서 방장인 채로 `curScn`만 다른 맵 이름으로 바꿔 → 1초 안팎에 그 맵으로 넘어가는지(F1, 방장 쪽 빈틈 재현)
  - 큐를 일부러 끄고 3초 뒤 다시 켜지는지
  - 맵에서 괴물 도착 판정이 정상 흐름에서 오작동하지 않는지
  - Console 오류 0
- **멀티(사용자 확인, 3명 이상)** — Player.log의 `[RoomSync]` 줄을 함께 보내 주면 경로를 확인한다:
  1. 호스트가 가마솥에 들어가자마자 바로 시작 버튼 누르기(R1) × 5
  2. 괴물이 판 중간에 나감 → 복귀 → 재입장 → 시작을 10번 반복. 반은 호스트가 괴물.
  3. 확인할 것:
     - 시작하면 매번 모두(괴물 호스트 포함) 맵으로 가는지
     - 교체 중에 누르면 버튼이 잠깐 잠겼다가 다시 눌러서 시작되는지
  4. 괴물 클라이언트를 일부러 멈춰(창 비활성·디버거 정지) 맵에 늦게 들어가게 하기 → 10초 안에 들어오면 판 계속, 못 들어오면 5초 경고 뒤 모두 대기실로 돌아오는지

| 단계 | 내용 | 상태 |
|---|---|---|
| SY0 | `RoomSyncLog` 진단 로그(F5) — 먼저 넣어 이후 단계와 멀티 확인에 쓴다 | ✅ |
| SY1 | `RoomSceneFollower` 방 씬 따라가기·큐 안전망·`LoadedScene` Player Prop, `NetKeys` 등록(F1) | ✅ |
| SY2 | `MasterClientPolicy` 교체 요청 시간 제한·반환값·지연 되찾기·씬 밖 되찾기 금지·`SwitchPending`(F3) | ✅ |
| SY3 | `GameStartAuthority`·`RoomState` 시작 조건 보강·`Result.Settling`·호스트 안내 문구(F4) | ✅ |
| SY4 | `RoomLifecycleWatcher` 맵 도착 감시·`BeginMonstersGoneReturn` 공용화, `GameSettingsSO.MonsterArrivalTimeout`(F2) | ✅ |
| SY5 | EditMode `RoomSyncTests` + 기존 시험 전부 | ✅ |
| SY6 | 컴파일·Console·Play Mode(오프라인 재현) 확인·문서 결과 기록 | ✅ |
| SY7 | 멀티 3명 이상 반복 확인(사용자) — `[RoomSync]` 로그로 경로 확정 | ⬜ |

### 43.5 결과 기록(2026-10-27)

**바꾼 파일**

| 파일 | 내용 |
|---|---|
| `Core/RoomSyncLog.cs` (새) | `[RoomSync]` 한 줄 진단 로그 — 나/방장/호스트/자격 방장, 괴물 목록(캐시·방장이 보낸 값), curScn/활성 씬, 큐, 로드 중, 교체 요청 중 |
| `Core/RoomSceneFollower.cs` (새) | 씬이 바뀌어도 남는 오브젝트(스스로 생성). 0.25초마다 확인한다.<br>· 방 씬과 내 씬이 2초 넘게 다르면 **방장이어도** `LoadLevel`로 따라간다.<br>· 방장이 직접 옮긴 직후 10초 동안 캐시가 옛 값이어도 되돌아가지 않는다.<br>· 로드 없이 큐가 3초 멈추면 되살린다.<br>· `LoadedScene` Player Prop을 쓴다. |
| `Core/SceneSyncRules.cs` (새) | 따라가기·큐 복구·직접 옮김 신뢰·방에 있는 괴물 수 판단(순수 함수) |
| `Core/RoomSceneTransition.cs` | 방 전체를 옮길 때 `RoomSceneFollower.NoteOwnLoad` |
| `Core/NetKeys.cs` | `LoadedScene`(Player, Session, Self) |
| `Core/NetSecurityRules.cs` | `ShouldReclaimMaster(…, inRoomScene)` — 방 씬에 없는 사람은 되찾지 않음 |
| `Core/RoomState.cs` | `PresentMonsterCount`(나간 번호 제외), `IsMonsterSelectionComplete`가 그것을 씀, `LoadedScene`, `AllPlayersInScene` |
| `Core/GameSettingsSO.cs` | `monsterArrivalTimeout` 10초 |
| `Monster/MasterClientPolicy.cs` | 교체 요청 2초 시간 제한, 1초마다 다시 적용, `SetMasterClient` 반환값 확인, 되찾기 0.5초 뒤 재판단·씬 밖 금지, 횟수 제한을 씬 단위로, `SwitchPending`·`LastSwitchAt` |
| `Lobby/StartReadiness.cs` (새) | 시작 조건·교체 안정 판단(순수 함수) |
| `Lobby/GameStartAuthority.cs` | 시작 조건에 "모두 대기실"을 더함.<br>`Result.Settling`: 교체 중이거나 교체 뒤 1초 안이면 시작하지 않고, 요청을 4초 동안 기억했다가 방장이 다시 시도(`TickPending`).<br>실행 방장 판단은 방장이 보낸 괴물 목록 기준. |
| `Lobby/GameLobbyController.cs` | `TickPending` 호출, `LoadedScene` 변경 때 버튼 갱신, 상태 문구 `waitingArrivalFormat`(GameLobbyScene 인스펙터 값: "모두 대기실에 들어오기를 기다리는 중... ({0}명 남음)") |
| `Monster/RoomLifecycleWatcher.cs` | 맵 도착 감시 `CheckMonsterArrival`(준비 유예 3초 + 10초). 기존 이탈 처리와 함께 쓰는 `BeginMonstersGoneReturn` |
| `Editor/Tests/RoomSyncTests.cs` (새) | 18개 |

**확인**
- 컴파일 오류 0.
- EditMode: 새 `RoomSyncTests` 18/18, 기존 시험 포함 **354/354** 통과.
- Play Mode(오프라인 방, `AutomaticallySyncScene`을 실제 게임처럼 켬):
  - **방장이 남는 경우 재현**: 대기실에서 방장인 채 curScn만 `ChocolateFactory`로 바꿈.
    - PUN은 따라가지 않는다(버그 재현).
    - `RoomSceneFollower`가 약 2초 뒤 맵으로 옮겼다(`Stranded in GameLobbyScene … Loading it (master: True)`). `LoadedScene`도 `ChocolateFactory`로 바뀌었다.
    - `CandyForest`로 한 번 더 해도 같다.
  - **방장이 직접 옮김**: `LoadLevelForRoom(GameLobby)`로 대기실에 돌아온 뒤 거짓 따라가기 0번.
  - **큐**: 일부러 멈춘 큐가 약 3초 뒤 되살아났다.
  - **나간 괴물 번호**: 괴물 목록이 `[99]`(방에 없음)면 괴물 수 0 → 시작 조건 false, `TryStart` = NotReady. 예전에는 배열 길이만 세어 시작됐다.
  - **괴물이 시작 방장인 경우**: `NotMaster`로 실행되지 않는다(정상).
  - **맵 도착 감시**: 괴물(나)이 대기실에 있는 것으로 꾸밈.
    - 13초에 `Monster arrival check: 0/1` → `No monster arrived … Returning to lobby in 5s` → 대기실 복귀 → `RoundStateResetter`가 판 키를 지웠다.
    - 결과가 이미 난 판(혼자라 바로 결과)에서는 결과 화면이 처리하므로 돌려보내지 않았다(기존 규칙 그대로).
  - **대기실 문구**: 내 `LoadedScene`이 다르면 "모두 대기실에 들어오기를 기다리는 중... (1명 남음)"이 뜨고 시작 버튼이 꺼진다. 따라가기가 다시 쓰면 "술래: #1 — 게임을 시작할 수 있습니다"와 버튼이 돌아온다.
  - Console: 경고 0.
    - 오류 1개: `CreateRoom failed. In offline mode…`. 시험 스크립트가 Play 전에 열린 씬에 넣은 `__OfflineBoot`가 같은 씬을 다시 불러올 때 되살아나 나온 것이다. 실제 씬에는 부트스트랩이 0개다(빌드 씬 10개 확인).
- 오프라인은 한 사람이라 방장 교체(`SetMasterClient`)와 교체가 엇갈리는 순서(R1~R3)는 재현할 수 없다. 이 부분은 EditMode 규칙 시험과 SY7 멀티 확인으로 본다.

**남은 것 — SY7(사용자, 3명 이상 온라인)**: 43.4의 멀티 순서대로 확인한다.
- 문제가 다시 생기면 각자 `Player.log`에서 `[RoomSync]` 줄을 모아 보내 주세요.
- 특히 `Stranded … Loading it` 줄이 있으면 예전에는 그 사람이 남았을 경우다(이제 스스로 따라감).
- `Start … waits for the master switch to settle` 줄은 R1 엇갈림을 미룬 경우다.


## 44. 2026-10-27 AI(미끼)가 진짜 플레이어처럼 움직이기 — 걷기·뛰기·재료 건물 들어가기·숨기·술래 접근 시 도망

**요청**
- 지금은 판이 시작돼도 AI가 제자리에 서 있기만 한다.
- 일반 플레이어처럼 움직이게 한다.
  - 걷고 뛴다.
  - 재료 넣는 건물로 들어간다.
  - 숨을 곳(창고·텐트)에 숨는다.
  - 술래가 다가와 추격 BGM이 들릴 거리가 되면 도망간다.
- 캐릭터 FBX 리깅은 나중에 한다. 지금 쿠키 모델과 애니메이션을 그대로 쓴다.
- 소스를 읽고 실제 코드에 맞춰 상세 계획을 쓴다(이번에는 계획만).

### 44.1 지금 코드

| 부분 | 코드 | 지금 하는 일 |
|---|---|---|
| AI 데이터 | `EscapeState.Decoy`(EscapeState.cs 133~146) | Id·주인·**위치 1개·방향**·목소리 시각·씨앗·잡힘. 움직임 정보가 없다 |
| 동기화 | `EscapeAuthority.Commit`(1216~) | 판 상태 전체를 `NetKeys.EscapeState` byte[] 한 덩어리로 다시 쓴다 → 바뀔 때마다 전체 전송. AI에는 PhotonView가 없다 |
| 만들기 | `EscapeAuthority` 초기화(166~176) | 쿠키·스파이 1명당 `DecoysPerPlayer = 10`마리를 `EscapeManager.TryRandomMapPoint`로 흩어 놓는다(4~5명이면 30~50마리) |
| 모습 | `DecoyPresenter` → `DecoyView` | 쿠키 프리팹을 `WitchFinaleStage.StripToVisuals`로 겉모습만 남겨 복제한다(Transform·**Animator**·Renderer는 남음).<br>`Apply`(DecoyView.cs 48)는 위치·방향만 `SnapToGround`로 맞춘다. 애니메이션은 늘 Idle |
| 잡기 | `MonsterGrabKillTrigger`(AimDecoy) → `EscapeOp.DecoyCatch` → `EscapeAuthority.DecoyCatch`(860) | 방장이 `IsNear(actor, d.Pos)`로 거리를 확인한다 — **저장된 위치** 기준 |
| 사라짐 | 마녀 시간 시작(753~757)·주인이 부서짐(`RemoveDecoysOf` 1021)·잡힘 후 2.63초(291) | 그대로 둔다 |
| 추격 BGM | `ChaseDirector`·`ChaseIntensity` | 내 쿠키와 가장 가까운 술래의 거리로 세기를 정한다. 들리기 시작하는 거리 = `ChaseAudioSettingsSO.audibleRadius`(기본 20 m). 사냥(Hunt)·마녀 시간(TimeAttack)에만 |
| 쿠키 이동·애니 | `HideOrSeekPlayer.Move`(540~)·`PlayerAnimationDriver.ChangeState` | 걷기 `speed`, 달리기 ×1.3(Shift), 상태 Idle/Walk/Run/Jump/Dodge … — AI도 같은 Animator 상태로 맞출 수 있다 |
| 재료 건물 | `QuadrantBuilding.RepairPoint`·`Index` | 사분면 건물 4곳, 방 안 수리 자리 |
| 숨을 곳 | 맵 빌더가 만든 오브젝트 이름 | `CHO_Shed`(초콜릿 공장 16)·`MO_Tent`(놀이공원 16)·`CF_Tent`(캔디숲). 실행 중에 찾을 표시(컴포넌트)는 없다 |
| 문 | `InteractableDoor` | 상태는 `NetKeys.DoorStates`, 방장만 쓴다. 누른 사람이 방장에게 요청한다 |
| 길 찾기 | — | **NavMesh가 없다**. AI Navigation 패키지 2.0.14는 설치돼 있다. 통행 검사(`MapPassabilityCheck`)는 에디터 전용 격자 |

### 44.2 설계 방향(결정)

1. **판단은 방장만, 화면은 모두 같은 계산으로**
   - 방장의 `DecoyBrain`이 AI마다 할 일과 경로를 정한다.
   - 각 화면은 경로와 시작 시각을 받아 `PhotonNetwork.Time`으로 같은 위치를 계산한다.
   - 위치를 계속 보내지 않는다. AI 목소리(`DecoyVoice`)와 같은 방식이다.
2. **경로는 판 상태와 따로 보낸다**
   - `EscapeState`는 바뀔 때마다 전체를 보내므로, 50마리 경로를 넣으면 몇 초마다 수 KB를 보내게 된다.
   - AI마다 Room Prop 키 하나(`DR_<id>`, byte[] 약 60 B)를 두고, 바뀐 AI만 보낸다.
   - 방장이 쓴다. 판이 끝나면 지운다.
3. **길은 NavMesh**: 맵마다 에디터에서 쿠키 크기로 굽는다. 경로 계산(`NavMesh.CalculatePath`)은 방장만 한다.
4. **물리 없음**: AI는 지금처럼 Rigidbody 없이 경로를 따라 놓인다(가볍다). 괴물 조준용 캡슐 충돌체는 그대로 둔다.
5. **진짜 쿠키와 구별되지 않게**: 같은 걷기·달리기 속도, 같은 Animator 상태, 발소리를 쓴다. AI는 아이템을 줍거나 수리 게이지를 채우지 않는다. 겉으로만 한다.

### 44.3 경로 데이터 `DecoyRoute`(새, Escape/)

| 항목 | 형식 | 뜻 |
|---|---|---|
| StartAt | double | 출발 시각(PhotonNetwork.Time) |
| Gait | byte | Idle / Walk / Run / Hide / Repair(건물 방 안에서 수리하는 척) |
| Speed | half(ushort) | m/s(걷기 = 쿠키 `speed`, 달리기 ×1.3) |
| HoldUntil | float(StartAt 기준 초) | 끝에 도착한 뒤 멈춰 있는 시간 — 그 뒤에는 방장이 다음 경로를 보낸다 |
| Points | ≤ 12개, 각 (x, y, z) short 1 cm 단위 | 길 모퉁이(NavMesh 경로), 첫 점 = 출발 위치 |
| DoorMask | ushort | 이 점 앞에 문이 있다(방장이 지나가기 직전에 연다) |

- 순수 함수:
  - `DecoyRoute.Sample(route, now) → (위치, 방향, 이동 중인지)`
  - `Encode`·`Decode`
  - `Length`
- EditMode로 시험한다.
- 끝에 도착하면 마지막 점에서 멈추고, 방향은 마지막 구간 방향을 유지한다.

### 44.4 행동(방장 `DecoyBrain`, Escape/, 사냥 시작부터)

- **AI마다 성격**(`Decoy.Seed`로 정함):
  - 겁(도망 시작 거리 배율 0.8~1.2)
  - 활동 범위(자기 사분면 위주 / 맵 전체)
  - 행동 가중치(배회 · 건물 · 숨기 · 쉬기)
- **상태**

| 상태 | 들어가는 조건 | 하는 일 | 끝 |
|---|---|---|---|
| 배회 Wander | 기본 | 맵 안의 무작위 지점이나 관심 지점(상자 자리·큰길·광장)까지 걷는다. 가끔(20%) 뛴다 | 도착 → 2~6초 쉼(Idle) → 다음 행동 |
| 재료 건물 Visit | 가중치 | 사분면 건물 문 → 방 안 `RepairPoint` 옆으로 걸어 들어가 5~12초 수리하는 척(Repair 자세 = Idle + 건물 쪽 바라보기) | 끝나면 밖으로 나가 배회 |
| 숨기 Hide | 가중치, 또는 도망 끝에 가까운 숨을 곳이 있으면 | 가까운 창고·텐트 안 자리로 가서 10~30초 가만히 | 술래가 가까우면 도망, 아니면 배회 |
| 도망 Flee | 술래와의 거리 < `audibleRadius`(20 m) × 겁, 같은 층 | 술래 반대쪽 15~25 m 지점을 NavMesh에서 골라(점수 = 술래와의 거리↑, 막다른 곳↓, 다른 AI가 몰린 곳↓) **뛴다**. 6 m 안이면 1~2초마다 방향을 조금씩 튼다(지그재그) | 술래가 `audibleRadius` + 5 m 밖에 3초 있으면 → 숨기(50%) 또는 배회 |
| 쉬기 Idle | 가중치 | 제자리 3~8초, 가끔 몸 돌리기 | 다음 행동 |
| 춤 Dance | **한 행동(배회·재료 건물·숨기·쉬기·도망)이 끝난 뒤** 아주 가끔 무작위로 | 제자리에서 춤 목록 중 하나를 무작위로 춘다(첫 춤 = 두 손을 위로 들고 허리를 좌우로 흔들기). 길이도 무작위 | 끝나면 다음 행동 |

- **부하 줄이기**:
  - 한 프레임에 AI 몇 마리만 판단한다(0.3초 간격으로 돌아가며).
  - 경로 계산은 프레임당 최대 4개.
  - 술래 거리 검사는 위치만 비교한다(`CharacterRegistry`의 괴물).
- **자리 나눠 쓰기**: 건물 방·숨을 곳은 동시에 최대 2~3마리. 같은 곳으로 몰리지 않는다.
- **문**: 경로의 문 직전 2 m에서 방장이 그 문을 연다. 방장 쪽 새 메서드 `InteractableDoor.OpenByAuthority()`를 만들고, 사람이 여는 것과 같은 `DoorStates` 경로를 쓴다.
- **멈춤**: 결과 화면·마녀 시간(AI가 사라짐)·잡힘 → 그 AI 경로를 지운다.
- **준비 시간(Prepare)**: 진짜 쿠키도 흩어지는 때이므로 배회만 한다(도망 없음).

### 44.5 화면(`DecoyView`·`DecoyPresenter`)

- `Apply`는 위치를 직접 놓지 않는다. 매 프레임 `Tick`에서 `DecoyRoute.Sample`로 위치·방향을 구한다.
- 높이:
  - NavMesh 점 높이를 선형 보간한다.
  - 0.2초마다 아래로 한 번 쏘아(`Physics.Raycast`) 바닥에 맞춘다.
  - 지금 쓰는 `SnapToGround`(RaycastAll)는 50마리 매 프레임에는 무겁다.
- 애니메이션: 남아 있는 Animator로 `PlayerAnimationDriver`를 만들어, 움직이면 Walk/Run, 멈추면 Idle로 바꾼다. 진짜 쿠키와 같은 상태 이름과 전환을 쓴다.
- 방향: 진행 방향으로 부드럽게 돌린다(초당 540°).
- 발소리: 진짜 쿠키 발소리(`CookieAudio`가 쓰는 소리 칸)를 걸음 주기에 맞춰 `GameAudio.PlayAt`으로 낸다.
  - 25 m 밖이면 내지 않는다.
  - 괴물이 발소리로 AI와 진짜를 구별할 수 없게 하기 위해서다.
- 경로가 바뀌면 이어서 계산한다. 방장은 새 경로의 첫 점을 지금 위치로 보내므로 순간이동이 없다.
- 늦게 도착한 경로(받은 시점이 이미 지남)도 시각으로 계산하므로 모든 화면이 같은 자리에 있다.

### 44.6 방장 판정 맞추기

- `EscapeAuthority.DecoyCatch`의 거리 검사는 `d.Pos`가 아니라 `DecoyBrain.PositionOf(id, now)`(경로 위치)로 한다.
- `ToolHitReceiver` 등 AI 위치를 쓰는 곳도 같은 함수를 쓴다.
- `EscapeState.Decoy.Pos`는 "마지막으로 확정한 자리"로 남긴다. 방장이 바뀔 때 시작점 역할이다.
- **방장 교체**: 새 방장의 `DecoyBrain`이 `DR_*` 키들을 읽어 각 AI의 현재 경로를 이어받는다. 경로가 끝나면 새로 판단한다.
- `NetKeys`:
  - 접두어 키 `DecoyRoutePrefix = "DR_"`를 둔다(Writer Master, Round).
  - `NetKeys.IsMasterKey`·`RoundStateResetter`·`RoomPropertyGuard`가 접두어로도 알아보게 한다.
  - 판이 끝나 대기실로 돌아오면 모두 지운다.
- 보안:
  - 방장이 아닌 사람이 `DR_*`를 바꾸면 기존 권위 속성 감시가 되돌린다.
  - 경로 점은 맵 안·술래방 밖인지 받는 쪽에서 확인한다(`IsOutsideMap`·`InMonsterRoom`). 벗어나면 그 점에서 멈춘다.

### 44.7 NavMesh 굽기(에디터 도구, 맵 씬 수정)

- 새 메뉴 `Tools/Maps/Bake Decoy NavMesh`(`Assets/Editor/Maps/DecoyNavMeshBaker.cs`).
  - 대상 씬: `CandyForest`·`CursedCandyCarnival`·`ChocolateFactory`·`Test_GingerbreadVillage`·`Test_HauntedBakery`.
  - 맵 루트에 `NavMeshSurface`를 붙이고 굽는다.
    - 에이전트: 쿠키 반경 0.46·높이 2·오르막 계단 0.45·경사 40°.
    - 문 잎은 `NavMeshModifier`(굽기 제외)로 열린 것처럼 둔다.
    - 술래방은 굽기 제외(AI가 들어가지 않음).
  - 씬을 저장한다.
- 숨을 곳 표시를 붙인다. 이름이 `CHO_Shed`·`MO_Tent`·`CF_Tent`인 오브젝트에 `DecoyHideSpot`(안쪽 자리 1~3개, 바닥에 맞춤)을 붙인다.
  - 사분면 건물은 이미 있는 `QuadrantBuilding`을 쓴다.
- 굽기 결과 확인:
  - 맵마다 NavMesh 면적이 걷는 바닥의 90% 이상인지
  - 숨을 곳·건물 방·상자 자리가 모두 NavMesh 위에 있는지
  - 두 가지를 로그와 EditMode 시험으로 본다.
- `MapSceneBuilder`·`MapCompactor`는 쓰지 않는다(§42 이후 사용자 결정). 위 도구만 씬에 NavMesh와 표시를 더한다.
- 용량: NavMesh 데이터는 맵마다 수 MB 이하로 예상한다. 굽기 후 확인한다.

### 44.8 확인 방법

- **EditMode**(새 시험 묶음 `DecoyAiTests`):
  - `DecoyRoute` Sample(시작 전·중간·끝·모퉁이·멈춤), Encode/Decode 왕복·크기
  - 도망 지점 점수(술래 반대쪽·막다른 곳 감점)
  - 도망 시작/끝 히스테리시스(20 m 진입, 25 m + 3초 해제)
  - 자리 나눠 쓰기(최대 인원)
  - 성격 씨앗의 결정성
  - `NetKeys` 접두어 키가 판 초기화 목록에 들어감
  - 굽힌 맵마다 숨을 곳·건물 방·상자 자리가 NavMesh 위에 있음
- **Play Mode**(오프라인 방, 실제 맵):
  1. 사냥 시작 → AI 30마리 이상이 걷고 뛰는지(Animator 상태 Walk/Run 비율, 서 있기만 하는 AI 0), 벽·건물을 뚫지 않는지
  2. 재료 건물 4곳에 AI가 들어가 수리하는 척을 하고 나오는지
  3. 창고·텐트 안에 숨었다 나오는지
  4. 괴물로 시작해 AI에게 다가가면 → 20 m 안에서 뛰어 도망가는지, 문을 열고 지나가는지, 멀어지면 숨거나 배회로 돌아오는지
  5. 괴물로 AI를 조준 + E로 잡기 — 움직이는 AI도 잡히는지(방장 거리 검사가 경로 위치 기준)
  6. 마녀 시간 시작 → AI가 모두 사라지고 경로 키가 지워지는지, 대기실로 돌아오면 `DR_*`가 남지 않는지
  7. 프레임: AI 50마리에서 방장 판단 + 화면 계산이 프레임당 1 ms 안팎인지(Profiler)
  8. Console 오류·경고 0
- **멀티(사용자, 2명 이상)**: 두 화면에서 같은 AI가 같은 자리·같은 동작인지, 방장이 나가도 AI가 계속 움직이는지. `[RoomSync]` 같은 진단 로그 `[DecoyBrain]`을 남긴다.

| 단계 | 내용 | 상태 |
|---|---|---|
| AI0 | NavMesh 굽기 도구·숨을 곳 표시 `DecoyHideSpot`, 5개 맵 굽기·확인(§44.7) | ✅ |
| AI1 | `DecoyRoute`(경로·Sample·Encode/Decode)·`NetKeys` 접두어 키·판 초기화·권위 감시 연동 | ✅ |
| AI2 | `DecoyView`·`DecoyPresenter` 경로 따라가기·높이·방향·애니메이션(Walk/Run/Idle)·발소리(§44.5) | ✅ |
| AI3 | 방장 `DecoyBrain` — 배회·쉬기·재료 건물·숨기 상태, 성격, 자리 나눠 쓰기, 부하 분산, 문 열기(§44.4) | ✅ |
| AI3D | 춤 — 춤 목록 `DanceCatalogSO`(춤이 늘어나도 코드 수정 없이 추가), 첫 춤 `Cookie_Dance_HandsUp` 클립(Blender 키프레임, 1.2초 반복: 두 팔 위로 + 골반·허리 좌우 흔들기), `PlayerAnimator`의 Dance 하위 상태 머신·`DanceId`, `DecoyRoute.Gait.Dance` + 춤 번호, `DecoyBrain` 춤 상태, B키(§44.9) | ✅ |
| AI4 | 도망 — 술래 거리(추격 BGM 거리 20 m 기준)·도망 지점 고르기·뛰기·지그재그·해제 후 숨기(§44.4) | ✅ |
| AI5 | 방장 판정 맞추기(잡기 거리·도구), 방장 교체 이어받기, 마녀 시간·주인 부서짐·결과 화면 정리(§44.6) | ✅ |
| AI6 | EditMode `DecoyAiTests` + 기존 시험 전부 | ✅ |
| AI7 | 컴파일·Console·Play Mode 확인(§44.8 1~8)·문서 결과 기록 | ✅ |
| AI8 | 멀티 2명 이상 확인(사용자) | ⬜ |

**정할 것(기본값으로 진행 가능)**
- AI가 실제로 재료를 넣거나 수리 게이지를 채우지는 **않는다**(겉모습만). 바꾸려면 판 규칙이 달라지므로 따로 결정한다.
- AI 수는 지금처럼 1인당 10마리. 성능 확인(AI7-7) 뒤 필요하면 맵 크기에 맞게 조정한다.
- **2026-10-29 사용자 결정**: AI 수리는 겉모습만(게이지·재료 영향 없음).

### 44.9 AI 춤(2026-10-29 추가 요청)

- **춤은 여러 개로 늘어날 수 있다(2026-10-29 사용자 요청)** → 춤 하나를 코드에 박지 않고, **목록으로 다룬다.**
  - 새 `DanceCatalogSO`(`Assets/03. SO/Dance/DanceCatalog.asset`, 스크립트 `Assets/02. Scripts/Player/Dance/`). 항목 `DanceEntry`:
    - `id`(byte, 한 번 정하면 바꾸지 않음 — 네트워크로 이 번호만 보낸다)
    - `label`(표시 이름), `clip`(AnimationClip, Humanoid·루프), `loop`(반복 / 한 번)
    - `aiWeight`(AI가 고를 가중치, 0이면 AI는 안 춤), `playerUsable`(플레이어가 출 수 있는지)
    - `music`(선택, 춤 소리), `icon`(선택, 나중 춤 고르기 UI용)
  - **Animator**: `PlayerAnimator.controller` Base 레이어에 `Dance` **하위 상태 머신**을 두고, int 매개변수 `DanceId` + `Dance` 트리거로 들어간다. 상태 전환을 손으로 만들지 않고, 에디터 메뉴 `Tools/Characters/Rebuild Dance States`가 목록을 읽어 상태를 자동으로 다시 만든다. → 춤 추가 = 클립을 만들고 목록에 한 줄 + 메뉴 한 번.
  - 움직이기 시작하면(Walk/Run)·점프·회피·아이템 사용 시 어느 춤에서든 바로 빠져나간다(공통 전환 하나).
  - 춤 클립은 모두 쿠키 Humanoid 뼈대 기준이라 §45의 캐릭터 5종에 그대로 맞는다.
- **첫 춤 `HandsUp`**: 두 손을 머리 위로 들고, 허리·골반을 좌우로 흔든다. 무릎을 살짝 굽혔다 편다(박자감). 1.2초 한 주기를 반복한다. Blender에서 쿠키 뼈대에 직접 키를 잡는다 → `Assets/Animation/Cookie/Dance/Cookie_Dance_HandsUp.fbx`.
- **AI**: `DecoyRoute.Gait`에 `Dance`를 더하고, 경로 데이터에 **춤 번호(byte)**를 함께 보낸다(크기 +1 B). `DecoyView`는 그 번호의 춤을 튼다. 모든 화면이 같은 경로 데이터로 같은 시각에 같은 춤을 춘다.
- **판단(2026-10-29 사용자 정정)**: AI가 하던 행동을 다 끝낸 뒤, 다음 행동으로 넘어가기 전에 작은 확률(약 3%)로 춤을 춘다 — AI 한 마리가 평균 수 분에 한 번. 술래 거리 같은 조건은 두지 않는다. 길이는 3~8초 무작위. 춤이 끝나면 평소처럼 다음 행동을 고른다.
- **진짜 쿠키(2026-10-29 사용자 결정)**: 진짜 플레이어도 **`B` 키**로 춤을 춘다. 춤이 하나면 그 춤, 여러 개면 B를 누를 때마다 `playerUsable` 춤 중 무작위(나중에 춤 고르기 UI를 붙일 수 있게 `DanceCatalogSO`에서 고르는 함수 하나로 둔다). 고른 번호는 Animator `DanceId`로 동기화된다. 움직이거나 점프·회피·아이템을 쓰면 멈춘다. 조작키 설정 메뉴(§27)에 "춤" 항목으로 넣어 바꿀 수 있게 한다. 다른 화면에는 기존 Animator 동기화로 보인다.

### 44.10 결과(2026-10-29, AI0~AI7 ✅ — AI8 멀티 확인 대기)

**새 파일**
| 파일 | 하는 일 |
|---|---|
| `Escape/DecoyAI/DecoyRoute.cs` | 경로(시작 시각·걸음·춤 번호·속도·머무는 시간·바라볼 방향·점 ≤12) · `Sample`(시각 → 위치·방향·움직임) · `Encode`/`TryDecode`(18 + 6×점 B, 최대 90 B, 1 cm 격자) |
| `Escape/DecoyAI/DecoyRouteBook.cs` | 모든 화면의 경로 모음 — Room Prop `DR_<id>`를 읽고, 맵 밖·술래방 안 점은 그 앞에서 자른다. `PositionOf`/`PoseOf`(경로 없으면 상태의 자리) |
| `Escape/DecoyAI/DecoyBrain.cs` | 방장 판단 — 배회(20% 달리기)·쉬기·재료 건물(수리 자리 옆, 건물 쪽 바라봄 5~12초)·숨기(창고·텐트 6~15초)·도망(추격 BGM 거리 20 m × 겁 0.8~1.2, 반대쪽 15~25 m 후보 10개 점수, 6 m 안 1~2초마다 다시 골라 지그재그, 25 m 밖 3초 → 숨기 50%/배회)·춤(한 행동이 끝날 때 3%, 3~8초, 춤 중에는 도망 판단 안 함). 0.3초에 한 바퀴 나눠 판단, 길 계산 프레임당 4번, 바뀐 경로는 0.1초마다 모아 `AuthorityProps.SetRoom`. 건물 3·숨을 곳 2마리까지. 지나가는 길 2.5 m 안의 닫힌 문을 연다. 방장이 되면 `DR_*`를 이어받는다 |
| `Escape/DecoyAI/DecoyRules.cs` | 순수 규칙(성격 씨앗·행동 고르기·도망 시작/해제·도망 점수·춤 확률·달리기 1.3배) |
| `Escape/DecoyAI/DecoyNavMesh.cs`·`DecoyHideSpot.cs` | 맵 NavMesh를 씬이 켜질 때 올림 · 숨을 곳 안쪽 자리 |
| `Unit/Dance/DanceCatalogSO.cs` + `Assets/Resources/Dance/DanceCatalog.asset` | 춤 목록(id·이름·클립·반복·AI 가중치·플레이어 사용·소리·아이콘). 첫 춤 0 = "손 들고 흔들기". 런타임에 읽는 SO라 다른 카탈로그와 같이 `Resources/`에 둔다 |
| `Assets/Animation/Cookie/Dance/Cookie_Dance_HandsUp.fbx` | Blender 키프레임 1.2초 반복(두 팔 위 + 골반·허리 좌우 + 무릎 박자), Humanoid(Cookie_IdleAvatar 복사), 7.4 MB. 높이 기준 = 발(Feet) — 처음에 원본 기준이라 **B키 춤에서 몸이 0.98 m 바닥에 묻히던 문제**(사용자 제보)를 고침: 발 높이 -0.98 → 0.02 m |
| `Editor/Maps/DecoyNavMeshBaker.cs` | `Tools/Maps/Bake Decoy NavMesh (All Maps / Open Scene)` — 쿠키 크기(반지름 0.45·높이 2·턱 0.45·경사 40°), 문 잎·트리거·캐릭터 제외, 술래방 못 걷는 곳, 숨을 곳 표시, 확인 로그 |
| `Editor/Characters/DanceStateBuilder.cs` | `Tools/Characters/Rebuild Dance States` — 목록대로 `Dance_<id>` 상태 + Any State 전환(Dance 트리거 && DanceId) |
| `Editor/Tests/DecoyAiTests.cs` | 14개(경로·부호화·잘림·도망·점수·성격·행동·춤 확률·인원·접두어 키·춤 목록/Animator·B키·맵 NavMesh) |

**바꾼 파일**: `NetKeys`(접두어 키 `DR_` — 방장 전용·판 끝나면 지움), `RoundStateResetter`(DR_* 지움), `EscapeManager`(`Routes`·`DecoyBrain`·`BuildingCount`, 방장은 자기가 쓴 경로의 늦은 메아리를 읽지 않음), `EscapeAuthority.DecoyCatch`(경로 위치로 거리 확인·자리 확정), `DecoyView`(경로 따라가기·바닥 0.2초 검사·초당 540° 돌기·Walk/Run/Idle/Dance·달릴 때 0.3초 발소리 25 m), `InteractableDoor.OpenByAuthority`, `HideOrSeekPlayer`(`WalkSpeed`, B키 춤 — 움직이기·점프·회피·도구·상호작용·잡기·두 손 들기 중 멈춤, 원격은 춤 번호로 같은 춤), `PlayerNetworkSync`(+춤 번호 1 B), `PlayerMoveState.Dance`, `PlayerAnimationDriver.PlayDance`, `KeyAction.Dance`(끝에 추가)·`InputBindingsSO.danceKey = B`·`PlayerInput.DancePressed`, 조작키 화면 이름표 "춤"(`SettingsMenu`·`GameSceneCore` 프리팹), `PlayerAnimator.controller`(DanceId·Dance·Dance_0), `RuleTests`(동기화 6칸).

**NavMesh 굽기 결과**
| 맵 | NavMesh | 숨을 곳 | 상자·건물 자리 밖 | 바닥 덮음 |
|---|---|---|---|---|
| CandyForest | 601 KB | CF_Tent 21 | 0 | 97% |
| CursedCandyCarnival | 489 KB | MO_Tent 16 | 0 | 99% |
| ChocolateFactory | 627 KB | CHO_Shed 48 | 0 | 99% |
| Test_GingerbreadVillage | 105 KB | 0(건물만) | 0 | 100% |
| Test_HauntedBakery | 103 KB | 0(건물만) | 0 | 99% |
- 초콜릿 공장: 쿠키 스폰 → 건물 4곳 수리 자리·창고 48곳 모두 길이 이어짐(PathComplete).

**확인**
- 컴파일 오류 0. EditMode: `DecoyAiTests` 14/14, `RuleTests` 26/26, 나머지 17묶음 모두 통과. **`BuildSceneTests` 1건 실패** — `ChocolateFactory.unity`에 개발용 `__OfflineBoot`(OfflineModeBootstrap)가 들어 있음(이번 작업 전부터 있던 오프라인 시험용 오브젝트). 배포 전 지워야 한다.
- Play Mode(ChocolateFactory, 오프라인, Console 오류·경고 0):
  1. AI 10마리 모두 경로를 받아 배회·쉬기·건물·숨기를 돈다. 걷기 20 m/s(진짜 쿠키 `speed`와 같음), 달리기 26 m/s. 50마리로 늘려 30초: 매 순간 16~30마리가 걷거나 뛰고, 49/50이 움직였다(1마리는 그동안 쉬기). 경로 위치와 화면 위치 차이 0.00 m, 경로와 애니메이션 상태 불일치 0, 벽에 낀 AI 0.
  2. 재료 건물 문 6개를 AI가 지나가며 열었다(DoorStates).
  3. 창고 안 숨기(Hide)가 돈다.
  4. 도망: 8 m 옆에 술래(에디터 전용 `DecoyBrain.EditorThreat`)를 두자 바로 Flee + Run으로 56 m 넘게 달아나고, 25 m 밖 3초 뒤 배회·건물·숨기로 돌아왔다.
  5. 잡기: 괴물 조준 대상(DecoyView)은 경로 위치와 같고, 방장 거리 판정도 경로 위치를 쓴다. 오프라인 혼자서는 괴물 + 쿠키를 동시에 할 수 없어(순간이동은 이동 검사가 막음) 실제 잡기는 멀티 확인(AI8)에서 본다.
  6. 마녀 시간처럼 AI를 모두 지우면 `DR_*` 10 → 0, 화면 AI 0. 판 초기화는 접두어 키 시험으로 확인.
  7. 부하(50마리): Brain 0.024 ms, 화면 갱신 0.060 ms / 프레임(Animator는 화면 밖이면 뼈 계산 생략).
  8. 춤: AI가 저절로 춤춘다(50마리 중 1~2마리). B키 춤(플레이어) 발이 바닥 위 — 사진 `dance_ingame.png`.
- 판 시간 조정: 걷기가 빨라 이동이 금방 끝나 서 있는 AI가 많아 보여 쉬기 2~6초, 배회 뒤 쉼 1~4초, 숨기 6~15초로 줄였다.
- 남은 것: **AI8 멀티(2명 이상)** — 두 화면에서 같은 AI가 같은 자리·같은 동작인지, 방장이 나가도 AI가 계속 움직이는지, 괴물로 움직이는 AI 잡기.

## 45. 2026-10-29 캐릭터 4종 리깅·쿠키 애니메이션 공유·대기실 5종 선택 + 뿅망치·물풍선·스턴건 개편

**요청**
- **캐릭터**: 루트 `Charatctor` 폴더의 캐릭터 4종을 리깅한다.
  - 지금 쿠키가 하는 동작(대기·걷기·달리기·점프·회피·들림·잡힘·부서짐·두 팔로 들기)을 똑같이 하게 한다.
  - GameLobbyScene에서 **쿠키를 포함한 5종**을 고를 수 있게 한다. 같은 캐릭터는 고를 수 없다.
- **뿅망치**(`뿅망치 아이템 가이드.png`):
  - 전방 5 m 안에 플레이어가 있을 때 쓸 수 있다.
  - 들고 있을 때 **거대**하다. 휘두르는 동작이 있다.
  - 맞으면 **기절**한다. 날아가는 모션은 필요 없다.
- **물풍선**(`물풍선 아이템 연출 가이드.png`):
  - 전방 10 m 안의 플레이어 쪽으로 위로 던져 **포물선**으로 날아간다. 궤적 높이는 거리에 맞춰 실시간으로 계산한다.
  - 맞은 사람은 별 이펙트 대신 **5 m 공중에 뜬 물풍선 안에 5초** 갇힌다. 그 뒤 터지는 효과와 함께 나온다.
  - 물방울 크기는 캐릭터 5종 + 괴물 크기에 맞춘다.
  - 모양:
    - 완전한 구체
    - 밝은 하늘색·청록색이 섞인 투명한 물
    - 매끄러운 광택
    - 위쪽에 작게 묶인 부분
    - 안이 선명하게 보이는 투명함
    - 빛이 살짝 굴절되는 테두리
- **스턴건**: 전방 20 m 안이면 맞는다.
- **새 애니메이션 4개**: 스턴건 조준(우클릭 유지), 물풍선 던지기, 물풍선에 갇힘, 뿅망치 휘두르기.
- 소스를 읽고 실제 코드에 맞춰 상세 계획을 쓴다(이번에는 계획만).

### 45.1 지금 코드(읽은 것)

| 부분 | 코드 | 지금 |
|---|---|---|
| 쿠키 모델 | `Resources/HideOrSeekPlayer.prefab` | 스킨 메시 1개(`Mesh_0`, 뼈 25개, 정점 16.7만), Animator = **Humanoid** 아바타 `Cookie_IdleAvatar`(`Assets/Animation/Cookie/UV/Cookie_Idle.fbx`) |
| 쿠키 애니메이션 | `Assets/Animation/PlayerAnimator.controller` | Base: Idle·Walk·Run·Jump·Dodge·Held·Carried(트리거 8개)<br>Carry 층: Carrying<br>클립은 `Assets/Animation/Cookie/*.fbx` + `Cookie_Dodge_Retimed.anim`<br>`PlayerAnimationDriver`가 상태를 바꾼다 |
| 손·몸 위치 | `HeldItemPresenter`(오른손)·`CarryPose`(양손)·`CarriedBodyPresenter`(엉덩이) | 모두 `animator.GetBoneTransform(HumanBodyBones.*)` → **Humanoid면 어떤 캐릭터든 그대로 동작** |
| 캐릭터 목록 | `SkinCatalogSO`(GameSettings.CharacterCatalog) | 4개: 마카롱 할아버지·쿠키신사·에이드공주·마들렌잉어<br>항목마다 `material`(지금 쓰는 임시 색)과 `modelPrefab`(**쓰는 코드 없음**) |
| 겉모습 적용 | `PlayerSkinApplier`(플레이어)·`DecoyPresenter.ApplySkin`(AI)·`WitchFinaleStage`(대역) | **모두 쿠키 몸에 머티리얼만** 바꾼다 |
| 선택 UI | `PlayerSkinSelector` | 목록 수만큼 버튼을 만든다. 다른 사람이 고른 캐릭터는 누를 수 없다 = **중복 막기는 이미 있음** |
| 판 시작 배정 | `CharacterAssignment.Assign` | 동시에 눌러 겹치면 입장 순으로 인정하고 남은 캐릭터를 준다. 캐릭터 수는 목록 수를 따른다 |
| 도구 쓰기 | `ToolUser.Use` → `EscapeOp.ToolUse` → `EscapeAuthority.ToolUse`·`ValidTargets` → `ToolHit` 이벤트 → `ToolHitReceiver` | 쓰는 사람 화면에서 대상을 고르고, 방장이 사거리(Range + 3 m 여유)를 확인한 뒤 모두에게 알린다 |
| 뿅망치 | `Tool_Hammer`(range 2, hitRadius 1.2, 기절 쿠키 1.5초·괴물 1초) | 앞쪽 구 하나에서 1명. 손 모델 `ITEM_Hammer`(한 손) |
| 스턴건 | `Tool_StunGun`(range 8) | 우클릭 동안 조준(시야 확대·조준점)·좌클릭 발사·광선(`ToolShotFx.Beam`). 몸 동작은 없음 |
| 물풍선 | `Tool_WaterBalloon`(range 12, hitRadius 1.5, 기절 1초, 색칠) | 화면 가운데로 던져 떨어진 자리 반경 안 최대 8명.<br>`ToolShotFx.ThrowBalloon`으로 날아간 뒤 물보라 + 기절 별 |
| 감옥 풍선 | `Tool_JailBalloon`(range 12, 기절 4초) | 1명, `StunReceiver.Jail` — 몸에 붙은 투명 구(기본 Sphere) |
| 기절 표시 | `StunReceiver` | 머리 위 별 3개가 돈다. 이동 잠금은 본인 코드가 `IsStunned`로 한다 |
| 크기 | 쿠키 겉모습 1.25 × 2.27 × 0.83 m(캡슐 h 2 r 0.46), 괴물 6.97 × 6.47 × 3.69 m | 물풍선 크기 기준 |

### 45.2 캐릭터 4종 리깅(Blender) — CH0~CH3

| 캐릭터(목록 이름) | 원본 FBX | 비고 |
|---|---|---|
| 마카롱 할아버지 | `분홍 마카롱 할아버지 캐릭터/Meshy_AI_Strawberry_Macaron_Gentleman_…fbx`(12 MB, 정점 8.7만) | 마카롱 모자·큰 수염 |
| 몽블랑백작(옛 쿠키신사) | `몽블랑백작 캐릭터/Meshy_AI_Sir_Crumblesworth_…fbx`(11 MB, 7.1만) | 실크햇·외알 안경(얼굴에 붙은 장식) |
| 에이드공주 | `에이드공주 캐릭터/Meshy_AI_Sweet_Lemonade_Princess_…fbx`(16 MB) | 새로 받은 모델 — 치마·머리 장식 확인 필요 |
| 붕어빵 소년(지금 이름 "마들렌잉어") | `붕어빵 소년/…_NoTail.fbx`(꼬리 지운 판, 9 MB) | 목록 이름을 바꾼다 |

1. **CH0 정리**:
   - 크기를 쿠키 키(2.27 m)에 맞추고, 발을 0, 정면을 +Z로 둔다.
   - 면을 줄인다(Decimate). 캐릭터당 **2만 삼각형 안팎**이 목표다(AI 10마리 × 인원 때문에, 지금 쿠키 16.7만 정점도 무겁다).
   - 텍스처는 2048 px 하나(Albedo + Normal). FBX는 100 MB 아래로 한다.
2. **CH1 뼈대**:
   - 쿠키 FBX의 뼈대(25개, Humanoid 매핑 그대로)를 가져와, 캐릭터마다 관절 위치만 맞춘다.
   - 맞추는 기준은 머리·목·어깨·팔꿈치·손목·엉덩이·무릎·발목이다. 몸 경계 상자와 팔·다리 끝 정점으로 자동 추정하고, 사진으로 확인한다.
   - 뼈 이름·계층이 쿠키와 같아야 Unity Humanoid 설정이 쉽다.
3. **CH2 피부 무게**:
   - 자동 무게(Automatic Weights)를 쓴다.
   - Meshy 메시는 구멍·겹침이 있어 실패할 수 있다. 실패하면 둘레를 감싼 대리 메시에 무게를 먼저 주고 데이터 전송(Data Transfer)으로 옮긴다.
   - 모자·수염·치마처럼 붙어 있는 장식은 머리·엉덩이 뼈에 100% 묶는다(흔들림 없음).
4. **CH3 확인 사진**: 캐릭터마다 쿠키 클립 4개(대기·걷기·달리기·들기)를 입혀 프레임 사진을 찍는다. 팔이 몸을 뚫거나 늘어지는 곳을 확인하고 무게를 고친다.

- **자세 규칙(2026-10-29 사용자 지시)**: 받은 FBX가 T-Pose인 것은 리깅을 쉽게 하기 위해서다. 게임 안에서는 **절대 T-Pose로 보이면 안 되고, 팔을 내린 자세**여야 한다.
  - 리깅은 T-Pose 그대로 한다(Humanoid 아바타 구성에도 T-Pose가 필요).
  - 게임에 보이는 모든 곳(대기실 캐릭터 미리보기, AI, 마녀 연출 대역, 물풍선 갇힘, 결과 화면)은 Animator가 첫 프레임부터 Idle(팔 내림)을 틀게 한다. Animator가 없거나 꺼진 복제본은 Idle 첫 프레임 자세를 굽어 둔다.
  - 확인: 캐릭터 5종 × 위 화면마다 사진을 찍어 팔이 내려가 있는지 본다(§45.9).

### 45.3 Unity 캐릭터 교체 — CH4~CH6

- **CH4 가져오기**: `Assets/Animation/Characters/<이름>/`에 FBX·텍스처를 둔다.
  - 가져오기 설정: Rig = Humanoid. 아바타는 그 모델로 만들고, 쿠키 아바타와 뼈 매핑을 맞춘다.
  - 머티리얼은 URP/Standard 쪽 프로젝트 셰이더를 쓴다.
  - 프리팹 `CHR_<이름>` = 모델 + Animator(아바타만, 컨트롤러는 런타임).
- **CH5 목록 5종**: `SkinCatalog` 에셋을 5칸으로 만든다.
  - 0 쿠키(지금 모델)
  - 1 마카롱 할아버지
  - 2 몽블랑백작
  - 3 에이드공주
  - 4 붕어빵 소년
  - 각 칸에 `modelPrefab`을 넣는다. 버튼은 `PlayerSkinSelector`가 목록 수만큼 자동으로 만든다. 문구는 에셋에 입력한다(코드에 한글 없음).
  - 저장된 `SkinIndex`는 칸 번호라, 순서가 바뀌면 이미 고른 사람의 값이 달라진다. 대기실에 들어올 때 고르지 않은 상태가 기본이므로 문제는 없다.
- **CH6 모델 교체 코드**: 새 `CharacterModelBinder`(Unit/)를 만든다. 쿠키 프리팹에 붙이고 `PlayerSkinApplier`를 대신한다.
  - 배정된 캐릭터의 `modelPrefab`을 쿠키 겉모습 자리에 넣는다. 쿠키 원래 몸(`Mesh_0`)은 끈다.
  - 그 모델의 아바타로 **같은 `PlayerAnimator.controller`**를 돌린다(`Animator.avatar` 교체 → `Rebind`).
  - Humanoid 리타깃이므로 쿠키 클립을 그대로 쓴다. 0번(쿠키)은 지금 몸 그대로 둔다.
  - 손·몸 위치(`HeldItemPresenter`·`CarryPose`·`CarriedBodyPresenter`)는 `GetBoneTransform`이라 바뀐 아바타를 다시 읽기만 하면 된다. 교체 뒤 각 컴포넌트의 `Rebind()` 호출을 추가한다.
  - 같은 교체를 AI(`DecoyPresenter` — 캐릭터별 겉모습 본보기를 하나씩 만들어 복제)와 마녀 연출 대역(`WitchFinaleStage`)에도 쓴다.
  - 색칠 기능(`PlayerPaintCanvas.bodyRenderer`): 새 캐릭터는 텍스처가 달라 지금 방식(쿠키 UV에 칠하기)이 맞지 않는다. 그래서 새 캐릭터에서는 칠하기를 끈다. 아래 물풍선 개편으로 물풍선 색칠도 없어진다(F-Q2).
  - 이름표·관전 카메라 높이·`StunReceiver.Init(키)`·물풍선 크기는 캐릭터 겉모습 경계 상자에서 다시 잰다.
- 판 시작 배정(`CharacterAssignment`)은 이미 목록 수를 따르므로 바꿀 것이 없다. 정원 5명에서 괴물 1명을 빼면 쿠키는 4명이고 캐릭터는 5종이라, 남는 사람이 생기지 않는다.

### 45.4 새 애니메이션 4개 — AN0~AN3

- 만드는 곳: Blender에서 **쿠키 뼈대**에 키프레임을 손으로 잡아 FBX 클립으로 낸다. Humanoid라 다섯 캐릭터 모두 같은 클립을 쓴다.
- 하체는 지금 움직임(걷기·뛰기)을 유지하고 상체만 덮는다. 그래서 Animator에 **상체 층(UpperBody, 아바타 마스크 = 척추 위·양팔·머리)**을 새로 만든다. 던지기·휘두르기는 서서 해도, 걸으면서 해도 자연스럽다.

| # | 클립 | 길이 | 층·재생 | 내용 |
|---|---|---|---|---|
| AN0 | `Cookie_StunAim` | 반복 | UpperBody, 우클릭 유지 동안(`ToolUser.Aiming`) | 스턴건을 든 오른팔을 앞으로 뻗고 왼손으로 받친다. 몸통이 카메라 정면을 본다(조준 방향은 Animator IK 쳐다보기로 머리·몸통 약간). |
| AN1 | `Cookie_ThrowBalloon` | 0.8초 | UpperBody, 한 번 | 오른팔을 뒤로 젖혔다가 위로 던진다. 0.35초에 손에서 풍선이 떠난다(이벤트) |
| AN2 | `Cookie_BalloonTrapped` | 반복 | Base(전신), 갇힌 동안 | 웅크려 둥둥 뜬 자세. 양손으로 풍선 벽을 짚고 발을 버둥거린다 |
| AN3 | `Cookie_HammerSwing` | 0.7초 | UpperBody, 한 번 | 두 손으로 큰 망치를 머리 위로 들었다가 앞 아래로 크게 내리친다. 0.32초가 타격. **망치 머리는 자루와 직각, 휘두르는 면 안에 놓여 두드리는 면이 앞·아래(상대)를 향한다**(2026-10-29 예시 사진 수정) |

- 컨트롤러 추가:
  - 트리거 `Throw`·`Swing`
  - 불 값 `Aim`·`Trapped`
  - `PlayerAnimationDriver`에 `PlayUpperBody(kind)`·`SetAim(bool)`·`SetTrapped(bool)`
- 동기화:
  - 다른 사람 화면에서는 `ToolHit` 이벤트를 받을 때 그 쓴 사람의 던지기·휘두르기를 재생한다(이미 모두가 받는 이벤트).
  - 조준은 스턴건을 든 사람의 상태를 `HideOrSeekPlayer`의 기존 동기화 값(IPunObservable)에 1비트 더해 보낸다.
- 괴물: 괴물도 물풍선에 갇힌다. 괴물은 Humanoid가 아니라 새 클립을 쓸 수 없다. 갇힌 동안 기존 대기 동작을 느리게(0.4배) 틀고 풍선과 함께 뜨게만 한다.

### 45.5 뿅망치 — HM0~HM2

- **HM0 거대한 손 모델**: 들고 있을 때 손 모델 `ITEM_Hammer`를 **3배**(머리 지름 약 1 m, 자루 1.6 m)로 키운다.
  - 아이템별 배율 `heldScale`을 `ItemSO`에 추가한다. 바닥에 놓인 모습은 그대로 작다.
  - 크기가 커서 한 손 → **두 손**(`HoldType.TwoHanded`)으로 바꿔 양손으로 든다. 그러면 들고 있는 동안 칸 바꾸기·줍기가 막힌다(기존 규칙).
- **HM1 쓰기 조건과 판정**: `Tool_Hammer` range 2 → **5 m**.
  - 내 화면(`ToolUser`): 몸 정면 기준 **좌우 60° 부채꼴, 5 m 안**의 가장 가까운 대상 1명.
  - 대상이 없으면 휘두르지 않고 "가까이 가야 한다"는 짧은 안내를 띄운다. 문구는 EscapeTexts 에셋에 넣는다.
  - 휘두르기(AN3)를 시작하고, **0.32초 타격 시점에** 요청을 보낸다. 쿨다운·횟수 소모는 지금처럼 방장이 한다.
  - 방장 확인(`ValidTargets`)은 지금처럼 거리 ≤ 5 + 3 m.
- **HM2 효과**:
  - 맞은 사람: 기절(지금 값: 쿠키 1.5초·괴물 1초), 별 표시, 들고 있던 아이템 하나 떨어뜨리기(기존 규칙)
  - 타격 소리(`HammerBonk`), 노란 별 섬광 파티클
  - 날아가는 모션은 넣지 않는다(요청대로)
  - 망치를 휘두르는 동안 망치 뒤로 노란 곡선 잔상(Trail)

### 45.6 스턴건 — SG0

- `Tool_StunGun` range 8 → **20 m**(`ToolUser`의 광선 길이와 방장 확인이 이 값을 함께 쓴다).
- 우클릭을 누르고 있는 동안 조준 동작(AN0)을 하고, 다른 사람 화면에도 보인다. 지금 있는 시야 확대·조준점·윙 소리는 그대로 둔다.

### 45.7 물풍선 — WB0~WB5

- **WB0 대상 고르기**(`ToolUser`):
  - 몸 정면 좌우 45°, 10 m 안에 있는 가장 가까운 플레이어(쿠키·스파이·괴물)를 고른다.
  - 들고 있는 동안 그 사람 머리 위에 **작은 표시**와 **예상 궤적 점선**(10개 점)을 실시간으로 그린다(내 화면만).
  - 대상이 없으면 던지지 않는다.
  - `Tool_WaterBalloon` range 12 → **10 m**, 1명만 맞는다.
- **WB1 궤적**(순수 함수 `BalloonArc`, EditMode 시험):
  - 출발 = 내 손(어깨 높이), 도착 = 대상의 가슴 높이
  - 꼭대기 높이 = 출발·도착 중 높은 쪽 + `max(1.5, 수평거리 × 0.35)`. 10 m면 3.5 m 위, 가이드의 "약 5 m" 느낌
  - 비행 시간 = `0.5 + 수평거리 × 0.05`초(10 m면 1초)
  - 위 두 값으로 포물선(중력 방향 2차 곡선)을 만든다.
  - 던지는 순간 대상의 현재 위치와 이동 속도로 도착 지점을 조금 앞쪽으로 예측한다. 날아가는 동안 대상이 움직여도 마지막 0.2초에 대상 쪽으로 살짝 끌어당겨 맞힌다(유도). 판정은 방장이 이미 승인했으므로 빗나가지 않는다.
- **WB2 네트워크·권한**:
  - 던진 사람이 요청한다 → 방장이 거리·대상·쿨다운을 확인한다 → `ToolHit`에 **맞는 시각(PhotonNetwork.Time + 비행 시간)**을 실어 보낸다.
  - 모든 화면이 같은 시각에 풍선을 날리고 도착시킨다.
  - 갇힘 시작·끝 시각은 방장이 정한다. 맞는 시각부터 5초 + 떠오르기 0.6초.
  - 갇힘 상태는 새 Room Prop `NetKeys.Trapped`(액터 → 끝 시각, Writer Master, Round)에 쓴다. 늦게 들어온 화면이나 방장이 바뀌어도 상태가 유지된다.
  - 갇힌 사람 본인의 캐릭터 코드:
    - 이동 잠금
    - 중력·충돌 끄기
    - 0.6초 동안 바닥에서 **5 m 위**로 부드럽게 떠오르기 → 5초 동안 그 자리에서 살짝 위아래로 흔들림(±0.15 m)
    - 위치는 기존 위치 동기화로 다른 화면에 보인다. 괴물도 같은 방식(MonsterController)으로 처리한다.
  - 갇힌 동안 괴물은 그 쿠키를 **잡을 수 없다**(지금 감옥 풍선 규칙 `IsJailed`와 같음). 다른 도구에도 맞지 않는다.
- **WB3 물풍선 모양**(새 `WaterBubbleView`, Escape/):
  - **구체**: Unity 구(UV 구 48 × 32 분할)
  - **크기**: 캐릭터 겉모습 경계 상자의 가장 긴 변 × 1.35
    - 쿠키 약 3 m
    - 새 캐릭터 4종: 각자 크기
    - 괴물 약 9.4 m
    - 키 기준이 아니라 경계 상자로 재므로 넓은 괴물도 다 들어간다
  - **셰이더**: 새 `TagOfChaos/WaterBubble`(URP 투명, 앞면만, 깊이 쓰기 끔). 맨 뒤 단계에서 안의 캐릭터가 선명하게 보인다.
    - 바탕색: 밝은 하늘색 (0.55, 0.85, 1.0)과 청록색 (0.25, 0.85, 0.8)을 시간·높이에 따라 천천히 섞는다. 알파 0.12.
    - 테두리: 프레넬로 가장자리만 진하게(알파 0.6) + 살짝 밝은 흰빛
    - 굴절 느낌: 테두리 쪽만 화면을 살짝 비틀어 보이게 한다(URP Opaque Texture 사용, 세기 0.02)
    - 광택: 위쪽 왼편에 반사 하이라이트 점 2개
    - 표면: 노멀이 아주 느리게 일렁이는 물결(세기 낮게)
  - **묶인 부분**: 위쪽에 작은 매듭(작은 구 + 짧은 원뿔, 같은 재질에 알파 조금 높게)
  - **떠다니는 물방울**: 풍선 둘레에 작은 물방울 파티클 몇 개
- **WB4 터짐·나옴**(5초가 되었을 때, 모두의 화면):
  - 풍선 메시를 0.1초 만에 1.15배로 부풀렸다가 끈다.
  - **물 조각 파티클**: 하늘색 반투명 조각 40개가 사방으로 튀고 중력으로 떨어진다(가이드 5번).
  - 물보라 + 물방울 소리(`BalloonSplash` + 새 `BubblePop`)
  - 캐릭터: 0.5초 동안 물줄기와 함께 아래로 떨어져 착지한다. 착지 자리에 물웅덩이 파문(가이드 6번).
  - 착지 뒤 이동 잠금을 풀고 Trapped 상태를 지운다.
- **WB5 손에 든 물풍선**: 지금 손 모델 `ITEM_WaterBalloon`을 같은 물풍선 재질의 작은 버전(지름 0.35 m)으로 바꾼다. 던질 때 날아가는 풍선도 같은 모습이다(`ToolShotFx.ThrowBalloon` 교체).
- 빼는 것: 물풍선의 기절 별·색칠(`paintsTarget`)·반경 안 여러 명.

### 45.8 정할 것(기본값으로 진행 가능)

| # | 질문 | 기본값 |
|---|---|---|
| Q1 | **감옥 풍선**(`Tool_JailBalloon`)은 이번 물풍선과 하는 일이 거의 같다 | 감옥 풍선을 아이템 목록(상자에서 나오는 것)에서 빼고, 물풍선 하나로 합친다. 코드의 `Jail`은 새 갇힘으로 바꾼다 | - 물풍선을 하나로 합친다.
| Q2 | 물풍선 색칠(맞은 사람을 칠하는 기능) | 뺀다. 새 캐릭터는 텍스처가 달라 칠하기가 맞지 않는다 | - 기존의 물풍선을 삭제하고, 지금 새로운 물풍선으로 대체한다.
| Q3 | 갇힌 동안 다른 쿠키가 구해 줄 수 있나 | 없음(5초 고정) | - 없다.
| Q4 | 뿅망치 크기 | 들고 있는 내내 거대(요청 글 기준). 가이드 그림처럼 "평소 작게, 휘두를 때만 크게"를 원하시면 휘두르기 0.7초 동안만 키운다 | - 아니다. 들고있을 때는 거대해야된다.
| Q5 | 5번째 캐릭터 "쿠키" 칸 | 지금 쿠키 모델 그대로, 목록 맨 앞(0번) | - 그렇게 요청한다.

### 45.10 괴물에게 잡혀 부서질 때 가루(캐릭터 5종)

**지금 코드**
- 잡힌 쿠키는 괴물 손 위치(`GrabSocket`)를 따라가며 눌리고(가로 1.2배·세로 0.5배) 작아져 사라진다(`CookieLifeStatePresenter.CrushScale`). 크기 비율로 계산하므로 캐릭터 모양이 달라도 그대로 동작한다.
- 가루는 `CookieCrumbBurst.prefab`(과자 부스러기 메시 `Crumb_00`, 12개)이고, 조각 색은 몸에 칠한 색(`PlayerPaintCanvas.SampleSurfaceColors`)에서 고른다. 못 읽으면 갈색 `fallbackCrumbColor`(쿠키 색)다.
- AI(`DecoyView.SpawnCrumbs`)는 갈색과 몸 재질 색을 섞는다. 마녀 연출의 조각(`WitchShatter.ShatterBody`)은 몸 크기로 조각 크기를 정하고, 색은 같은 갈색이다.

**문제**
- 오류는 나지 않는다. 그러나 새 캐릭터는 칠하기를 끄므로(§45.3), 분홍 마카롱 할아버지·노란 에이드공주도 모두 **갈색 쿠키 가루**가 된다. 새 캐릭터는 재질 색이 흰색(텍스처 사용)이라 AI 쪽 색도 맞지 않는다.

**고칠 것(CH7)**
- `SkinEntry`에 `crumbColors`(3~4색)를 더한다. 에디터 도구가 각 캐릭터 텍스처에서 많이 쓰인 색 3~4개를 뽑아 채운다(쿠키는 지금 갈색).
- `CookieLifeStatePresenter`·`DecoyView`·`WitchFinaleStage`는 칠한 색 대신 고른 캐릭터의 `crumbColors`를 쓴다.
- 부스러기 모양(과자 조각)은 다섯 캐릭터 모두 과자라 그대로 쓴다. 개수는 몸 크기에 맞춘다(지금 12개 기준).
- 확인: Play Mode에서 다섯 캐릭터를 차례로 괴물에게 잡히게 해 사진을 찍는다.

**2026-10-29 추가 결정**
- Q6 새 동작 4개: 참고 모션이 없으므로 쿠키 Humanoid 뼈대에 Blender로 직접 키프레임을 잡아 만든다.
- Q7 캐릭터 이름: `Sir_Crumblesworth` 캐릭터의 표시 이름을 "쿠키신사" → **"몽블랑백작"**으로 바꾼다.
- 초콜릿 공장 Cogworks 컨베이어 벨트: 지금 상태(start=Path_Belt_0, end=Path_Belt_1)를 유지한다.
- 진행 순서: §44(AI0~AI7) → §45(CH0~T2) 순서대로 구현한다.

### 45.9 확인 방법

- **Blender**: 캐릭터마다 T자세·대기·걷기·달리기·들기·새 클립 4개 프레임 사진을 찍는다. 정점 수·FBX 크기를 기록한다.
- **EditMode 시험**(`Request1029Tests`):
  - `BalloonArc`: 꼭대기 높이·비행 시간·끝점이 대상, 0~10 m 모든 거리에서 땅을 뚫지 않음
  - 뿅망치 부채꼴 대상 고르기: 5 m 경계·60° 경계·가장 가까운 사람
  - 물풍선 크기: 쿠키·괴물 경계 상자 → 지름
  - 목록 5칸·모델 프리팹 있음·Humanoid 아바타
  - 중복 선택 막기(`IsTakenByOther`)
  - 도구 사거리 값(5·10·20 m)
  - Trapped 키가 판 초기화 목록에 들어 있음
- **Play Mode**(오프라인 방):
  1. 대기실 버튼 5개, 고른 캐릭터로 몸이 바뀜. 걷기·달리기·점프·회피 애니메이션 확인
  2. 맵에서 쿠키를 두 손으로 들기, 괴물에게 잡혀 부서지기까지 새 캐릭터 5종 모두
  3. AI 10마리가 주인 캐릭터 모습
  4. 뿅망치: 5 m 밖에서는 안 휘둘러지고, 안에서는 휘둘러 맞은 대상이 기절
  5. 물풍선: 3·6·10 m에서 포물선 → 갇힘(쿠키·괴물 크기 각각) → 5초 뒤 터짐·착지
  6. 스턴건: 20 m 명중, 21 m 빗나감, 조준 동작
  7. Console 오류·경고 0
- **멀티(사용자)**: 두 화면에서 캐릭터 겉모습·던지기·휘두르기·갇힘 위치가 같은지, 갇힌 동안 괴물이 잡지 못하는지.

| 단계 | 내용 | 상태 |
|---|---|---|
| CH0 | Blender 정리: 크기·방향·면 줄이기(2만 삼각형)·텍스처 2048 | ✅ |
| CH1 | 쿠키 뼈대 가져와 캐릭터별 관절 맞추기 | ✅ |
| CH2 | 피부 무게(자동 + 실패 시 대리 메시 전송)·장식 고정 | ✅ |
| CH3 | 쿠키 클립 입혀 확인 사진·무게 수정 | ✅ |
| CH4 | Unity 가져오기(Humanoid 아바타)·캐릭터 프리팹 | ✅ |
| CH5 | 캐릭터 목록 5종(쿠키 + 4)·대기실 버튼·이름 | ✅ |
| CH6 | `CharacterModelBinder` 모델 교체 — 플레이어·AI·마녀 대역, 손·몸 뼈 다시 읽기, 키 다시 재기 | ✅ |
| CH7 | 잡혀 부서질 때 가루·조각 색을 캐릭터별로(§45.10) | ✅ |
| AN0 | 스턴건 조준 클립 + 상체 층·아바타 마스크 | ✅ |
| AN1 | 물풍선 던지기 클립 | ✅ |
| AN2 | 물풍선 갇힘 클립 | ✅ |
| AN3 | 뿅망치 휘두르기 클립 | ✅ |
| HM0 | 뿅망치 거대한 손 모델(배율·두 손) | ✅ |
| HM1 | 뿅망치 5 m 부채꼴 판정·타격 시점 요청 | ✅ |
| HM2 | 뿅망치 기절·잔상·타격 연출 | ✅ |
| SG0 | 스턴건 20 m·조준 동작 동기화 | ✅ |
| WB0 | 물풍선 10 m 대상 고르기·예상 궤적 표시 | ✅ |
| WB1 | 포물선 궤적 계산(`BalloonArc`)·유도 | ✅ |
| WB2 | 맞는 시각·갇힘 상태(`NetKeys.Trapped`)·5 m 떠오르기·잡기 막기(쿠키·괴물) | ✅ |
| WB3 | 물풍선 모양 — 셰이더·크기·묶인 부분·물방울 | ✅ |
| WB4 | 5초 뒤 터짐·물 조각·떨어져 착지 | ✅ |
| WB5 | 손에 든·날아가는 물풍선 모양 | ✅ |
| T0 | EditMode `Request1029Tests` + 기존 시험 전부 | ✅ |
| T1 | 컴파일·Console·Play Mode 확인(§45.9)·사진·문서 | ✅ |
| T2 | 멀티 확인(사용자) | ⬜ |

### 45.11 결과(2026-10-29, CH0~T1 ✅ — T2 멀티 확인 대기) + 마녀 T-Pose 수정

**캐릭터 4종 리깅·5종 선택(CH0~CH7)**
- Blender(`bl/rig.py` 방식): 쿠키 키(1.97 m)·발 0·정면 -Y로 맞추고, 2.2만 삼각형으로 줄였다(원본 12.8만~27.7만).
  - 뼈: 쿠키와 같은 이름·계층의 Mixamo 뼈 25개. 관절은 메시에서 자동 추정했다(손끝·팔 높이·몸통 폭·발, 사타구니 = 팔 높이 × 0.5).
  - 무게: 구멍 없는 대리 메시(복셀 리메시)에 자동 무게를 준 뒤 원래 메시로 옮겼다(정점당 4개, 남는 정점은 가까운 뼈에).
  - 팔을 내린 자세 확인 사진 `rig_armsdown.png`.
  - 결과 `Assets/Animation/Characters/<Macaron|Montblanc|Lemonade|Bungeo>/CHR_<이름>.fbx`(각 약 1 MB) + 색·노멀·거칠기·금속 2048 텍스처.
- Unity: Humanoid 아바타 4개(모두 valid), 머티리얼 `05. Materials/Character/CHR_<이름>.mat`(Standard), 프리팹 `04. Prefabs/Characters/CHR_<이름>.prefab`.
- 캐릭터 목록 5칸: 0 쿠키(지금 몸) · 1 마카롱 할아버지 · 2 몽블랑백작 · 3 에이드공주 · 4 붕어빵 소년(이름은 에셋 값). 칸마다 가루 색 3~4개(텍스처에서 뽑음).
- 대기실 선택 패널을 버튼 5개가 들어가게 넓혔다(560 × 110). 중복 선택 막기는 기존 그대로 동작한다.
- `CharacterModelSwap`: 모델을 루트 아래 붙이고, 쿠키 뼈는 이름을 바꿔 숨긴 뒤, 아바타를 교체하고 Rebind한다(같은 PlayerAnimator).
  - `PlayerSkinApplier`(플레이어)와 `DecoyPresenter`(캐릭터별 본보기)가 쓴다. 마녀 대역은 살아 있는 몸을 복제하므로 따라온다.
  - 손·엉덩이 뼈(`HeldItemPresenter`·`CarriedBodyPresenter`)는 아바타가 바뀌면 다시 찾는다.
- 잡혀 부서질 때 가루 색: 캐릭터 색(`CookieLifeStatePresenter`·`DecoyView`·`WitchFinaleStage`).
- 자세 규칙: Rebind 뒤 Idle부터 돌아 T-Pose가 보이지 않는다.
  - Play Mode 사진 `chr_ingame_idle.png`: 5종 모두 팔 내림, 발 바닥 위 0.06 m.
  - `chr_anims.png`: 걷기·달리기·춤·들림.
  - `decoy_model.png`: AI 10마리가 붕어빵 소년으로 걷는다.

**새 동작 4개(AN0~AN3)** — Blender에서 쿠키 뼈대에 키프레임(`Assets/Animation/Cookie/Actions/`, Humanoid, 발 기준 높이)
- `Cookie_StunAim`(1초 반복)·`Cookie_ThrowBalloon`(0.8초, 0.35초 손 놓음)·`Cookie_HammerSwing`(0.7초, 0.32초 타격)·`Cookie_BalloonTrapped`(1.6초 반복).
- 컨트롤러: `Action` 층(상체 마스크, Carry 층 위 — 두 손 들기 위를 덮음)·`Trapped` 층(온몸). 무게는 `PlayerActionPose`가 정한다(빈 상태 없음).
  - 메뉴 `Tools/Characters/Rebuild Action Layers`.
- 조준 자세는 동기화 칸(`PlayerNetworkSync`, +1)으로 다른 화면에도 보인다.
- 던지기·휘두르기는 도구 명중(ToolHit)을 받은 다른 화면에서 튼다.

**뿅망치(HM0~HM2)**
- 두 손 들기(2026-10-29 사용자 결정)·들고 있는 내내 3배·기절 3초(쿠키·괴물, 사용자 지시).
- 휘두르기 동작 0.32초에 전방 5 m·60° 안 가장 가까운 한 명을 골라 보낸다(방장 확인 1명·5 + 3 m).
- 휘두르는 동안 자루가 가슴 → 두 손 방향을 따라 눕고, 머리(모델 X축 원통)를 90° 돌려 두드리는 면이 휘두르는 방향을 본다(사용자 지시 "방향 회전"). 두 손은 자루 아래쪽을 쥔다.
  - 사진 `hammer_ingame.png`: 들기 → 머리 위 → 앞 아래.
- Play Mode: 4 m·4.9 m 명중, 5.2 m·6.5 m·옆 35° 빗나감, 요청 즉시 기절.

**스턴건(SG0)**: 사거리 20 m. 맞은 대상의 몸 중심까지 수평 거리가 20 m를 넘으면 빗나간다(큰 괴물 몸 겉면 대비). Play Mode: 19.5 m 명중, 21 m 빗나감. 조준 사진 `stun_aim_ingame.png`.

**물풍선(WB0~WB5)** — 감옥 풍선을 합쳤다(스파이 도구 목록에서 뺌, Q1), 색칠 없앰(Q2), 구출 없음(Q3)
- 들고 있으면 전방 10 m·45° 안 대상에 고리 + 손에서 대상까지 예상 포물선(`BalloonAimPreview`).
- 궤적: 꼭대기 = 시작·끝 중 높은 쪽 + max(1.5 m, 거리 × 0.35), 비행 = 0.5 + 거리 × 0.05초.
  - 방장이 맞는 시각(hitAt)을 정해 모두 같은 순간에 갇힌다. 끝점이 대상을 따라간다(유도).
- 갇힘(`StunReceiver.Trap`·`WaterTrapMotion`): 주인 화면이 0.6초 동안 5 m 띄워 5초 머물고, 터지면 떨어진다(0.8초 더 못 움직임). 괴물은 갇힌 쿠키를 잡지 못한다(기존 IsJailed).
- 물방울(`WaterBubbleView` + 셰이더 `TagOfChaos/WaterBubble`): 완전한 구체·하늘색 가운데 + 청록 테두리·GrabPass 테두리 굴절·반사 하이라이트 2개·출렁임·위쪽 매듭.
  - 크기 = 몸 경계 상자 가장 긴 변 × 1.35(쿠키 2.85 m, 괴물 10.2 m — 실측 경계 7.6 m).
  - 터질 때 물 조각 70개 + 물보라 + 소리. 손에 든·날아가는 물풍선도 같은 모양.
- Play Mode: 괴물 5.00 m로 떠서 10.2 m 물방울·느린 동작 → 5초 뒤 터져 착지(0.00). 쿠키 5.00 m·2.85 m·갇힘 자세(`trap_ingame.png`).
- 갇힘 상태는 계획의 Room Prop 대신 방장이 보내는 명중 이벤트의 맞는 시각(hitAt)으로 모든 화면이 같은 시각표를 돈다(기존 감옥 풍선과 같은 방식, 늦게 받은 화면은 지난 만큼 건너뜀).

**마녀 T-Pose → 늘 대기 자세(2026-10-29 사용자 지시, 마지막 작업)**
- 원인: 마녀(`WITCH_Scarecrow`) 클립 5개(Generic)가 리깅용 T-Pose 팔 그대로였다(Idle·Walk·Rise 실루엣 폭 = 바인드 자세 277 m).
- 고침: `WitchArmsDown`(마녀가 생길 때 코드로 붙임, 씬 수정 없음). Animator 뒤에 위팔을 아래·살짝 바깥·앞으로 돌린다. 내리치기 중에는 옆으로 수평에 가깝게 벌어진 순간에만.
  - 사진 `witch_armsdown.png`: 대기 → 내리치기 0.1·0.3·0.5·0.7.

**시험·정리**
- EditMode: `Request1029Tests` 10/10, `DecoyAiTests` 14/14, 나머지 19묶음 모두 통과(EscapeTests의 옛 기준 2개 — 캐릭터 4 → 5, 스파이 도구 4 → 3 — 를 새 결정에 맞춤).
- `ChocolateFactory.unity`의 개발용 `__OfflineBoot`을 지웠다(사용자 확인) → `BuildSceneTests` 9/9. 오프라인 Play 확인은 시험 코드가 Play 중에 오프라인 방을 만든다.
- Console 오류·경고 0(오프라인에서 쿠키·괴물을 한 사람이 동시에 가진 시험 때만 NetGuard 이동 경고가 났다 — 실제 판에는 없는 상황).
- 남은 것: **T2 멀티(2명 이상)** — 두 화면에서 캐릭터 겉모습·던지기·휘두르기·갇힘 위치가 같은지, 갇힌 동안 괴물이 잡지 못하는지, 조준 자세가 보이는지.

## 46. 2026-10-31 추격음 30 m · 잡는 순간 도망친 쿠키가 "못 잡음"이 되는 문제 · 스태미나(쿠키·AI)

**요청**
- 추격음 거리를 30 m로 늘린다 — **바로 적용**.
- 괴물이 잡는 거리에서 딱 잡는 순간 쿠키가 도망가면, 잡는 동작은 나오는데 쿠키는 도망친 것(못 잡음)으로 처리된다.
- 스태미나 시스템을 넣는다. AI에도 똑같이 적용한다.
- 나머지 두 가지는 소스를 읽고 실제 코드에 맞춰 상세 계획을 쓴다(이번에는 계획만).

### 46.0 추격음 30 m — 적용함 ✅

- `Assets/Resources/Audio/ChaseAudioSettings.asset`의 `audibleRadius`: **실제 저장값은 35 m였다**(코드 기본값 20 m와 달랐다) → **30 m**.
  - 최대 음량 반경 = 30 × 0.25 = 7.5 m. 북 단계 시작 거리는 비율을 따라 30 m · 7.5 m로 자동으로 다시 계산됐다.
- 코드 기본값(`ChaseAudioSettingsSO.audibleRadius`)도 30 m로, AI 도망 판단의 대비값(`DecoyBrain`, 설정을 못 읽을 때)도 30 m로 맞췄다.
- AI 도망은 같은 거리를 쓴다 → 30 m × 겁 0.8~1.2 = 24~36 m에서 도망을 시작한다(이전 35 m 기준 28~42 m).
- 시험: `DistanceFadeTests` 12/12, `AudioTests` 57/57, `DecoyAiTests` 14/14, 컴파일 오류 0.

### 46.1 지금 코드 — 잡기

| 부분 | 코드 | 지금 하는 일 |
|---|---|---|
| 조준 | `MonsterGrabKillTrigger.FindAimTarget` | **괴물 화면**에 보이는 쿠키 위치(보간된 원격 위치)로 몸 앞면 + `GrabReachFromFront` 2 m(중심에서 1.87 + 2 = 3.87 m) 안인지 본다 |
| 잡기 시작 | `TryGrabKill` | 괴물 주인 화면에서 바로 `PlayGrabKill()`(잡는 동작) + 모든 화면에 RPC `RequestGrabKill`. 괴물 쿨다운 시작 |
| 받는 쪽 | `HideOrSeekPlayer.RequestGrabKill` | 모든 화면이 `CookieLifeStatePresenter.BeginGrabKill`로 쿠키를 괴물 손에 붙이는 연출을 **먼저** 시작한다. 쿠키 본인은 4초(`GrabKillConfirmTimeout`) 동안 멈추고 확정을 기다린다 |
| 확정 | `GrabKillAuthority.TryConfirm` → `NetSecurityRules.CanConfirmGrabKill` | **방장 화면의 지금 위치**로 거리를 다시 잰다: 3.87 + 여유 `GrabReachSlack` 3 m = 6.87 m. 넘으면 거절(로그만) |
| 거절되면 | `CancelAwaitedDeath`(4초 뒤) | 쿠키 본인만 4초 뒤 풀린다. 괴물에게는 거절을 알리지 않는다 |
| 위치 동기화 | `NetworkTransformSync.Interpolate` | 초당 10번 보내고, 받는 쪽은 초당 10 비율로 따라간다(약 0.1~0.3초 뒤처짐) |

**원인**
- 쿠키 달리기는 20 m/s × 1.3 = **26 m/s**(회피 2배면 40 m/s)다. 괴물 화면과 방장 화면은 각자 0.1~0.3초 뒤처진 위치를 보고, RPC가 가는 데도 시간이 든다.
- 그래서 괴물 화면에서는 손 안이던 쿠키가 방장 화면에서는 이미 **5~10 m 밖**이다. 여유 3 m로는 모자라 확정이 거절된다.
- 그런데 연출은 확정을 기다리지 않고 모든 화면에서 시작한다. 결과: **잡는 동작은 나오는데, 4초 뒤 쿠키가 풀린다**(사용자가 본 현상).

### 46.2 잡기 고치기 설계(GK0~GK5)

1. **방장이 "괴물이 본 순간"으로 되돌려 잰다(지연 보정)** — GK0·GK1
   - 새 `PositionHistory`(Core/): 방장이 모든 캐릭터의 위치를 0.05초마다 1.5초분 기록한다(`PhotonNetwork.Time` 기준, 원형 버퍼). 기존 `EscapeAuthority.TrackPositions`(0.2초)와 별도로, 캐릭터마다 30칸.
   - 괴물 RPC에 **"괴물 화면이 본 쿠키 위치·괴물 위치"**와 보낸 시각(`info.SentServerTime`)을 함께 보낸다.
   - 방장 판정(`CanConfirmGrabKill` 확장):
     - (a) 괴물이 보낸 두 위치의 거리 ≤ 잡기 거리 + 0.5 m(괴물 화면 판정이 맞는지)
     - (b) 괴물이 보낸 쿠키 위치가, 방장 기록에서 [보낸 시각 − 0.5초, 받은 시각] 사이 쿠키가 실제로 있던 길에서 **2 m 안**(조작 막기 — 없는 곳을 주장하지 못함)
     - (c) 괴물 위치도 같은 방식으로 기록과 맞는지
   - 셋 다 맞으면 확정한다. 지금의 "방장 화면 현재 위치 + 3 m" 규칙은 기록이 없을 때(입장 직후)만 쓴다.
   - 효과: 괴물 화면에서 손 안에 있었으면 쿠키가 그 뒤에 도망쳐도 잡힌다(잡는 쪽 기준, 액션 게임의 일반적인 방식). 다만 0.5초보다 오래된 주장은 받지 않는다.
2. **잡힌 쿠키는 확정 전까지 그 자리에 "붙잡힘"** — GK2
   - 쿠키 본인 화면: RPC를 받는 순간 이미 멈추고 손으로 옮겨지는 것은 지금과 같다. 그대로 둔다.
   - 확정이 오면 지금처럼 부서진다. 확정까지 걸리는 시간은 0.1~0.3초다.
3. **거절되면 바로 모두에게 알린다** — GK3
   - 새 RPC `GrabKillRejected`(방장 → 모두): 쿠키 연출을 바로 끝낸다(`CookieLifeStatePresenter.CancelGrabKill` 새로 — 크기·위치 복원). 쿠키 본인은 4초 기다리지 않고 바로 움직인다. 괴물은 잡는 동작을 끊고 쿨다운도 돌려준다.
   - 거절은 지연 보정 뒤에도 실제로 먼 경우(벽 너머·조작)만 남는다.
4. **AI 잡기도 같은 규칙** — GK4
   - `EscapeAuthority.DecoyCatch`는 경로 위치로 잰다(§44.6). AI는 경로가 결정적이라 "괴물이 본 시각"의 경로 위치를 계산할 수 있다 → 같은 0.5초 되돌림을 쓴다(`DecoyRoute.Sample(route, 보낸 시각)`).
5. **원격 쿠키를 덜 뒤처지게(선택)** — GK5
   - 받는 쪽 보간을 "속도 + 받은 시각"으로 앞질러 그리는 방식(외삽 0.1초까지)으로 바꾸면 괴물 화면의 쿠키가 실제와 더 가깝다. 다만 방향을 확 틀 때 튀어 보일 수 있어 **GK0~GK3을 먼저 하고, 시험해 보고 필요하면** 한다.
6. **진단 로그**: `[GrabKill] confirm/reject` 줄에 괴물이 본 거리, 방장 기록의 거리, 지연(ms)을 남긴다.

### 46.3 스태미나 설계 — 쿠키(ST0~ST5)

**지금**: 걷기 20 m/s, Shift 달리기 ×1.3(`HideOrSeekPlayer.Move`, `PlayerInput.RunHeld`)이 **무한**이다. 회피(×2, 0.5초)는 3초 쿨다운(`SkillHud`가 남은 시간을 보여 줌). 점프는 제한 없음.

**규칙(값은 `GameSettingsSO` 새 묶음 `Stamina`, 코드 수정 없이 조정)**

| 항목 | 기본값(제안) | 뜻 |
|---|---|---|
| 최대 | 100 | |
| 달리기 소모 | 초당 20 | 가득 차 있으면 5초 달릴 수 있다 |
| 회복 | 초당 25(달리기를 멈추고 0.8초 뒤부터) | 0 → 100이 4초 |
| 걷는 중 회복 배율 | × 0.7 | 서 있으면 100%, 걸으면 70% |
| 지침(바닥남) | 0이 되면 **35까지 찰 때까지 달릴 수 없다** | Shift를 눌러도 걷는다. 숨차는 소리 1번 |
| 회피 | 25 소모, 25 미만이면 못 함 | 쿨다운 3초는 그대로 |
| 점프 | 소모 없음(제안) | |

- **계산은 본인 화면**(`PlayerStamina` 새 컴포넌트, Unit/): 달리기·회피 판단에 쓴다. 다른 사람은 몰라도 된다(움직임으로 보인다).
- **방장 검사**: 지금 이동 속도 검사(`IsPlausibleMove`)가 최대 속도를 막는다. 스태미나 조작(무한 달리기)은 방장이 "달리기 속도로 움직인 시간"을 누적해 같은 규칙으로 추정하고, 크게 넘으면 경고 로그를 남긴다(1차는 로그만 — 정상 플레이를 잘못 막지 않게).
- **화면**:
  - 쿠키 발밑 또는 화면 아래 가운데에 가로 막대(가득 차면 1초 뒤 사라짐).
  - 지치면 막대가 빨갛게 깜빡이고 숨소리가 난다.
  - 스킬 칸(회피)은 스태미나가 모자라면 어둡게 표시한다.
- **동작**: 지친 동안 달리기 대신 걷기 애니메이션을 쓴다(속도가 걷기라서). 숨찬 동작 클립은 이번 범위 밖(원하면 추가).
- **괴물**: 이번에는 넣지 않는다(돌진은 쿨다운 15초가 이미 있다) — 아래 질문 Q4.

### 46.4 스태미나 설계 — AI(ST6~ST7)

- AI는 방장의 `DecoyBrain`이 경로(`DecoyRoute`)로 움직인다. AI마다 스태미나를 방장이 같은 규칙(같은 `GameSettingsSO` 값)으로 계산한다.
  - 경로를 정할 때: 달리기(Run) 경로는 **지금 스태미나로 달릴 수 있는 거리까지만** 달리고, 그 뒤 구간은 걷는다.
  - 경로 한 개에 속도가 하나뿐이라 **경로 데이터에 "달리기 끝 지점(m)"을 1개 더한다**(`DecoyRoute.RunUntil`, half 2 B — 부호화 크기 +2 B, 형식 번호 1 → 2). `Sample`은 그 거리까지는 달리기 속도, 그 뒤는 걷기 속도로 위치를 계산한다. 화면(`DecoyView`)도 그 지점에서 Run → Walk 애니메이션으로 바꾼다.
  - 도망(Flee) 중 지치면 걸어서 도망가고, 35까지 찰 때까지 다시 달리지 않는다(진짜 쿠키와 같다). 지친 AI는 술래에게 잡히기 쉬워진다 — 진짜 쿠키와 구별되지 않게 하는 것이 목적.
  - 회복: 경로의 걷기·쉬기·숨기·춤 시간 동안 같은 회복 규칙.
- 방장 교체: 새 방장은 스태미나를 모르므로 경로의 남은 달리기 거리로 추정해 이어받는다(가득으로 시작하지 않고 50으로 시작 — 순간 회복 꼼수 방지).

### 46.5 정할 것(기본값으로 진행 가능)

| | 질문 | 기본값(제안) |
|---|---|---|
| Q1 | 스태미나 수치 | 위 표(5초 달리기, 4초 회복, 0이면 35까지 못 달림) |
| Q2 | 회피도 스태미나를 쓰나 | 쓴다(25). 쿨다운 3초도 유지 |
| Q3 | 점프도 쓰나 | 안 쓴다 |
| Q4 | 괴물(술래)에도 스태미나 | 넣지 않는다(돌진 쿨다운으로 충분) |
| Q5 | 스태미나 막대 위치 | 화면 아래 가운데 가로 막대(가득 차면 숨김) |
| Q6 | 잡기 판정 기준 | 괴물 화면 기준(잡는 쪽 우선, 0.5초 안의 실제 위치로 확인) |
| Q7 | 추격음 거리 | 30 m 적용함 — 실제로는 35 m에서 **줄인** 것이다. 더 늘리길 원하면 숫자를 알려 달라 |

### 46.6 확인 방법

- **EditMode**(`Request1031Tests`):
  - `PositionHistory`: 시각으로 위치 찾기·사이 보간·1.5초 넘은 기록 버리기
  - 잡기 판정: 괴물 화면 거리 OK + 기록과 맞음 → 확정 / 기록과 3 m 어긋난 주장 → 거절 / 0.6초 넘은 주장 → 거절 / 쿠키가 26 m/s로 달아나는 중 0.25초 지연 → 확정
  - 스태미나: 5초 달리면 0, 0이면 35 전까지 달리기 불가, 회복 시작 0.8초 지연, 회피 25 소모·부족하면 불가
  - AI 경로: 달리기 끝 지점에서 속도가 바뀌는 `Sample`, 부호화 왕복·크기(≤ 92 B), 지친 AI는 Run 경로를 만들지 않음
- **Play Mode**(오프라인, 쿠키 + 괴물 생성 — §45와 같은 방식):
  1. 괴물이 쿠키를 조준해 잡는 순간 쿠키를 26 m/s로 반대쪽에 달리게 한다(시험 코드) — 확정되는지, 연출과 결과가 같은지
  2. 벽 너머·10 m 밖에서 강제로 보낸 잡기 → 즉시 거절, 쿠키 바로 움직임, 괴물 쿨다운 반환
  3. Shift 달리기 5초 → 걷기로 바뀜, 막대·숨소리, 35까지 회복 뒤 다시 달림
  4. 회피 연속 사용 → 스태미나 부족으로 막힘
  5. AI 도망: 지치면 걷기로 바뀌는 지점(경로의 달리기 끝)에서 애니메이션도 Walk
  6. Console 오류·경고 0
- **멀티(사용자, 2명 이상)**: 실제 지연에서 "잡는 순간 도망" 상황이 잡힘으로 처리되는지, 거절될 때 바로 풀리는지, AI가 두 화면에서 같은 지점에서 걷기로 바뀌는지.

| 단계 | 내용 | 상태 |
|---|---|---|
| CA0 | 추격음 30 m(에셋 35 → 30, 코드 기본값·AI 대비값 30) | ✅ |
| GK0 | `PositionHistory`(Core/, 방장 전용 기록기) + 순수 `PositionTrack`(원형 버퍼 30칸, 구간 안 길과의 최소 거리) | ✅ |
| GK1 | 잡기 RPC `RequestGrabKill(viewId, seenMonster, seenCookie, ServerTimestamp)`, `GrabKillAuthority.GrabClaim`, `NetSecurityRules.GrabPreconditions`·`JudgeGrabClaim`(`GrabVerdict`) — 기록 없으면 옛 규칙 | ✅ |
| GK2 | 연출 유지, `[GrabKill] Confirmed/Rejected (verdict)` 로그에 본 거리·지금 거리·길 오차·지연(ms) | ✅ |
| GK3 | RPC `GrabKillRejected`(방장 → 모두): `CookieLifeStatePresenter.CancelGrabKill`(붙잡힌 자리·크기·충돌 복원), 본인 즉시 해제, `MonsterController.CancelGrabKill`(동작·쿨다운) | ✅ |
| GK4 | AI 잡기 요청에 본 위치·ServerTimestamp(`EscapeRequest.Pos`·`B`), `DecoyRoute.MinDistance`로 [본 시각 − 0.5초, 지금] 경로와 비교 | ✅ |
| GK6 | (사용자 추가 요청) 잡힌 AI도 진짜 쿠키와 같은 잡힌 동작(Held)을 재생 — `DecoyView.TickCaught` | ✅ |
| GK5 | (필요하면) 원격 쿠키 외삽 보간 — 되돌림 판정으로 26 m/s·0.25초 지연도 확정되어 이번에는 하지 않음 | ➖ |
| ST0 | `GameSettingsSO.Stamina`(`StaminaSettings` — 100·20/s·25/s·0.8 s·×0.7·35·회피 25) | ✅ |
| ST1 | 순수 `StaminaModel`(Core/, 쿠키·AI 공용) + `HideOrSeekPlayer` 연결(지치면 Shift에도 걷기·Walk 동작, 회피 25 소모) | ✅ |
| ST2 | `StaminaHud`(아래 가운데, 가득 차면 1초 뒤 사라짐, 지침 빨강 깜빡임) + 숨소리 `SoundId.CookieBreath`(218, 합성 클립 `10. Audio/SFX/Character/CookieBreath.wav`) | ✅ |
| ST3 | `SkillHud` 회피 칸: 스태미나 < 25면 어둡게 덮음 | ✅ |
| ST4 | `StaminaWatch` + `EscapeAuthority.WatchStamina`(TrackPositions 0.2초) — 지친 뒤 3초 넘게 달리면 `[NetGuard]` 경고 로그만 | ✅ |
| ST5 | 쿠키 시험(EditMode·Play Mode) — §46.7 | ✅ |
| ST6 | `DecoyBrain` AI마다 `StaminaModel`(경로대로 달리기→걷기→멈춤 시간만큼 진행), `DecoyRoute.RunUntil`(형식 2, +2 B, 0 = 끝까지), `Pose.Running`, `DecoyView` Run → Walk | ✅ |
| ST7 | `DecoyBrain.AdoptedStamina` 50 — `AdoptRoutes`에서 시작 | ✅ |
| T0 | EditMode `Request1031Tests` 17/17 + 기존 시험 전부(20개 클래스) 통과 | ✅ |
| T1 | 컴파일·Console(예외·오류 0)·Play Mode 확인·문서 — §46.7 | ✅ |
| T2 | 멀티 확인(사용자) | ⬜ |

### 46.7 결과(2026-10-31)

- **잡기 되돌림(GK0~GK2)**: 방장 `PositionHistory`가 캐릭터마다 0.05초 × 30칸을 기록한다. 괴물은 잡는 순간 자기 화면의 괴물·쿠키 위치와 `ServerTimestamp`를 함께 보내고, 방장은 (a) 그 두 위치가 잡기 거리 + 0.5 m 안, (b)(c) 두 위치가 [본 시각 − 0.5초, 지금] 동안 기록된 길에서 2 m 안, (d) 0.6초보다 오래되지 않았으면 확정한다. 기록이 없으면(입장 직후) 옛 규칙.
  - EditMode: 쿠키가 26 m/s로 달아나 방장이 0.25초 뒤 받으면 옛 규칙은 거절(지금 거리 > 6.87 m), 새 규칙은 확정. 길에서 2.5 m 벗어난 주장 → `CookieMismatch`, 0.7초 전 → `ClaimTooOld`.
  - Play Mode(실제 기록): 쿠키를 Shift로 달리게 하고 0.25초 전 위치로 판정 → `Confirmed`(본 3.2 m, 지금 5.0 m, 길 오차 0.0 m), 옆으로 2.5 m 비튼 주장 → `CookieMismatch`, 0.8초 전 → `ClaimTooOld`.
- **거절 즉시 알림(GK3)**: Play Mode에서 거절되는 잡기(오프라인이라 `NotMonster`)를 보냄 → 같은 프레임에 쿠키 연출 취소(크기 1, 자리 그대로), 본인 잠금·키네마틱 해제, 괴물 잡는 동작 끝·쿨다운 반환. 처음에는 방장 자신에게 거절 RPC가 "확정 대기" 설정보다 먼저 실행돼 4초 동안 묶였다 → 본인 처리 뒤에 보내도록 고침.
- **AI 잡기(GK4)**: 요청에 본 위치·시각(`EscapeRequest.Pos`·`B`), 방장은 경로를 0.05초 간격으로 되짚어 2 m 안인지 본다(`[GrabKill] Decoy … caught/rejected` 로그).
- **잡힌 AI 동작(GK6, 사용자 추가 요청)**: Play Mode에서 AI를 잡힘 상태로 만들면 `DecoyView` 동작 상태 `Held`, Animator도 Held 상태 — 진짜 쿠키와 같은 매달림 동작.
- **스태미나(ST0~ST4)**: Play Mode(Unity 시각으로 측정) — Shift 달리기 20/s 소모(2.08초에 41.6), 0이 되면 Walk 동작·걷기 속도, 걷는 중 0.8초 뒤 17.5/s 회복, 서 있으면 25/s, 35에서 다시 달림. 막대는 아래 가운데에 보이고(가득 차면 1초 뒤 사라짐) 지친 동안 빨강, 25 미만이면 회피 칸이 덮인다. 바닥나는 순간 숨소리(`CookieBreath` 218, 합성 클립). 방장 추정 검사는 정직한 플레이(자기 규칙대로 지침) 30초 동안 경고 0, 쉬지 않고 20초 달리면 경고(EditMode).
- **AI 스태미나(ST6·ST7)**: Play Mode에서 AI 스태미나를 낮춘 뒤 도망시키면 경로 `RunUntil` 7.4 m(남은 0.95초 × 7.8 m/s) — 그 지점부터 `Pose.Running` false, 애니메이션 Run → Walk. 여유가 있으면 `RunUntil` 0(끝까지 달림). 경로 형식 2는 92 B 이하, 형식 1도 읽는다. 방장이 바뀌면 50에서 시작.
- **Console**: 예외·오류 0. 오프라인 시험에서 `[NetGuard]` 경고가 나는 것은 한 사람이 쿠키와 괴물을 같이 가진 시험 구성 탓(두 캐릭터 위치가 같은 사람 칸에 번갈아 기록됨) — 실제 게임은 한 사람당 캐릭터 1개.
- **시험**: `Request1031Tests` 17/17, 기존 20개 클래스 전부 통과(`DecoyAiTests` 경로 크기 기준 90 → 92 B로 갱신).
- **후속(2026-10-31, 사용자 요청 3건)** — 모두 ✅
  | 단계 | 내용 | 상태 |
  |---|---|---|
  | F1 | AI가 올라갈 수 없는 곳(문 기둥 위 들보 등)에 생김: 무작위 지점이 위에서 쏜 광선의 가장 높은 면에 놓였다 → `EscapeManager.IsWalkableFromSpawn` — AI NavMesh 위(0.6 m 안)이고 쿠키 스폰 자리에서 길이 이어지는 곳만(`TryRandomMapPoint` — AI 배치·AI 배회·호박마차 공통). 맵 5개 검사: 맵 안쪽에서 걸러진 곳은 전부 지붕·구조물 위(높이 3~14 m), Play Mode AI 10마리 모두 갈 수 있는 바닥 | ✅ |
  | F2 | 스태미나 막대를 인벤토리 1~4칸 바로 위로(칸 줄 너비와 같게, `EscapeHud.HotbarTop`·`HotbarWidth`) — Play Mode 화면 확인 | ✅ |
  | F3 | 대기실(GameLobbyScene — EscapeManager 없음)에서는 스태미나 무한(`HideOrSeekPlayer.Stamina`가 null → 달리기·회피 제한 없음) — Play Mode 8.7초 연속 달리기 확인 | ✅ |
  - 시험: `Request1031Tests` 18/18, EscapeTests·DecoyAiTests 통과, Console 오류·경고 0.
- **멀티 확인 후속(2026-10-31) — "잡는 순간 도망치면 간혹 안 잡힘"** ✅
  - 증거: 빌드 Player-prev.log `[GrabKill] Decoy 3 rejected: path error 0.1 m, now 0.6 m apart, age 101 ms` — 대상 위치·지연은 정상인데 괴물 쪽 검사에서 거절.
  - 원인: 방장 화면의 원격 괴물은 실제보다 (보낸 뒤 걸린 시간 + 보간 약 0.15초) 늦다. 달려와 잡은 괴물이 보낸 "지금 내 위치"는 방장이 아직 그리지 못한 앞쪽이라, 쿠키 잡기는 `MonsterMismatch`(2 m 초과), AI 잡기는 0.2초마다 잰 방장 화면 위치로 손 거리(6 m)를 재서 거절됐다. 괴물이 빨리 달리다 잡을 때만 생겨 "간혹".
  - 고침: `PositionTrack.TryMinDistanceLeading` — 방장 기록의 끝을 마지막 속도(상한 60 m/s)로 `RemoteLead(age)` = 지연 + 0.15초만큼 앞으로 늘린 길까지 비교한다(괴물 본인이 방장이면 늘리지 않음). AI 잡기도 같은 방식(`EscapeAuthority.MonsterCouldReach`, 로그에 `monster gap`).
  - 시험: `Request1031Tests` 19/19(20 m/s로 달리는 괴물·지연 0.12초 → 예전 거절, 이제 확정 / 10 m 넘게 앞선 주장은 여전히 거절), AuditFix·Rule·Escape·DecoyAi·RoomSync 통과, Play Mode 거절·되돌림 판정 정상, Console 오류 0.
  - 참고: 한 컴퓨터에서 빌드 여러 개를 켜면 Player.log 하나에 섞여 써져 쿠키 잡기 줄이 남지 않았다 — 다음 멀티 확인은 방장 쪽 로그의 `[GrabKill] Rejected (…)` 줄로 남은 거절 원인을 볼 수 있다.
- **멀티 확인 후속(2026-10-31) — "게임 시작 때 간혹 방장만 맵으로 안 넘어감"** ✅ (§43 SY 계열 보강)
  - 증거(방장 Player.log): 방 씬이 CursedCandyCarnival → ChocolateFactory로 두 번 바뀜, `[NetGuard] … restoring: GameMapScene, PrepareEndTime`(방장이 두 번 쓴 값의 메아리), 이후 `Stranded in GameLobbyScene … Loading it` ↔ `Message queue was paused without a scene load` 무한 반복. 다른 사람은 두 맵을 차례로 불러 ChocolateFactory 도착, 방장 화면은 "모두 대기실에 들어오기를 기다리는 중… (3명 남음)".
  - 원인: 첫 맵을 불러오는 동안 방장에서 시작이 한 번 더 처리됨(직전 맵을 피해 다른 맵 선택) → PUN `LoadLevel`이 방장일 때 진행 중이던 로드를 `allowSceneActivation = false`로 "취소"하고 참조를 버림(PhotonNetworkPart.SetLevelInPropsIfSynced) → Unity에서 그 로드가 90 %에서 영원히 대기하며 이후 모든 씬 로드를 막음. `RoomSceneFollower`는 대기 중 로드(진행도 0)를 "안 불러옴"으로 보고 큐 복구·재시도만 반복.
  - Play Mode 재현: 씬 동기화를 켠 방장에서 `PhotonNetwork.LoadLevel`을 연달아 두 번 → 30초 뒤에도 옛 씬, 새 로드 0 %, 큐 멈춤, curScn은 새 맵(멀티와 동일).
  - 고침:
    - `PunSceneLoad`(Core/) — PUN 로드 상태(`IsBusy`: 대기 중 포함), `Load`(PhotonNetwork.LoadLevel 대신 — PUN이 취소한 옛 로드를 즉시 다시 허용), `RescueCancelled`(주기 검사). 모든 씬 로드가 이 경로를 거친다(시험으로 강제).
    - `RoomSceneTransition.LoadLevelForRoom` — 로드 중이면 미뤘다가 끝나면 이어서(`TickDeferred`).
    - `GameStartAuthority.TryStart` — 방 씬이 이미 대기실이 아니거나 로드 중이면 `AlreadyStarted`(`StartReadiness.IsRoomMoving`).
    - `RoundStateResetter` — 방이 맵으로 옮겨지는 중이면 판 키를 지우지 않음(방장 교체로 다시 들어와 새 판의 맵·준비 시각을 지우던 구멍).
    - `RoomSceneFollower.IsPunLoading` = `PunSceneLoad.IsBusy`(대기 중 로드를 큐 복구로 끊지 않음).
  - 두 번 처리된 이유(사용자 확인): 시작을 눌렀는데 맵 로드가 몇 초 걸려 화면이 안 바뀌자 **시작 버튼을 한 번 더 누름**. → `GameLobbyController`: 시작을 누른 뒤 5초, 그리고 방이 맵으로 옮겨 가는 동안(`IsStarting` = 방 씬이 대기실이 아님·로드 중) 버튼 잠금, 상태 문구 `startingText`("게임을 시작하는 중...", GameLobbyScene에 저장). Play Mode: 맵 이동 시작 즉시 문구 바뀜·버튼 잠김, Console 오류·경고 0.
  - 확인: Play Mode — 고친 경로로 연달아 두 번 불러도 마지막 씬 도착·큐 정상(rescue 1), 로드 중 방 이동은 미뤘다가 이어서 ChocolateFactory 도착, Console 오류 0. EditMode `Request1031Tests` 21/21, RoomSync·AuditFix·Rule·Request1011 통과.
- **멀티 확인 후속(2026-11-02) — "술래가 나가 대기실로 돌아온 뒤 로비에서 3/4인데 입장 불가"** ✅
  - 증상: 1회차(술래=방장) 시작 → 술래 나감 → 방장 교체 → 2회차 시작 → 술래 나감 → 대기실. 로비 목록에 3/4로 보이지만 입장 버튼 회색(방 `IsOpen = false`).
  - 로그(방장 actor 2): `All monsters left` → `Moving the room to GameLobbyScene` → `Spawned cookie … IsMasterClient=True`(이미 대기실) → **그 뒤에** `Room scene changed to GameLobbyScene`. 로그 전체에 `[RoundStateResetter] Cleared … reopened the room.`이 없음. 빌드(11-02 18:51)는 §46 후속 수정 포함.
  - 원인: 씬을 불러오는 동안 PUN이 메시지 큐를 멈춰, 방장이 보낸 curScn = 대기실의 서버 응답이 대기실 첫 프레임에는 아직 처리 전(캐시 = 옛 맵). `RoundStateResetter`가 지난 수정의 방어("방 씬이 맵이면 새 판 시작 → 지우지 않음")에 걸려 건너뛰고, 첫 프레임 한 번만 시도하는 구조라 다시 하지 않음 → 시작 때 닫은 방이 닫힌 채 남음. **지난 수정이 만든 회귀**(오프라인은 캐시가 바로 바뀌어 재현되지 않았음).
  - 고침: `RoundStateResetter` — 될 때까지 매 프레임 재시도(`roomResetPending`), 방 씬이 대기실이 아니거나 로드 중이면 다음 프레임에(새 판이 시작된 경우는 씬이 바뀌며 사라짐).
  - 확인: Play Mode에서 응답 지연을 흉내(대기실 첫 순간 curScn을 옛 맵으로, 1.5초 뒤 대기실로) — 옛 코드: 방 닫힌 채·흔적 남음(멀티와 동일), 새 코드: 응답 즉시 `Cleared 14 round room keys and reopened the room.`·방 열림. Console 오류 0. `Request1031Tests` 22/22, RoomSync·AuditFix·Rule·Request1011·Escape 통과.
- **남은 것**: T2 멀티(2명 이상) — 실제 지연에서 "잡는 순간 도망"이 잡힘으로 처리되는지, 거절될 때 바로 풀리는지, AI가 두 화면에서 같은 지점에서 걷기로 바뀌는지, 스태미나 막대·숨소리.

## 47. 2026-11-02 안 쓰는 리소스·코드 정리 (research.md 10차 보정 6장 · K-02 · N-01)

**요청**
- research.md 6장(10차 보정)의 조사 결과대로 정리한다. 사용자 결정은 아래와 같다.
  - **옛 `Game_` 맵 파이프라인**: 정리한다. 에디터 도구와 시험도 포함한다.
  - **캐릭터 Metallic/Roughness 텍스처**: 삭제한다.
  - **안 쓰는 사운드 32개와 음악 6곡**: 모두 정리한다. enum 번호는 유지한다.
  - **바로 진행**: A1·A2·C 삭제, `Source~` 이동, 물방울 셰이더 버그(N-01), 죽은 코드 정리(K-02).

**원칙**
- **완전 삭제는 하지 않는다.** 파일은 `.meta`와 함께 프로젝트 루트의 `_CleanupBackup/2026-11-02/<원래 경로>`로 옮긴다. `Assets` 밖이라 Unity는 가져오지 않고, 필요하면 같은 경로로 되돌리면 된다(§38과 같은 방식).
- `Source~` 원본은 백업이 아니라 프로젝트 루트 `ArtSource/<원래 경로>`로 옮긴다. 계속 쓰는 원본이기 때문이다.
- 판의 맵 순서(`GameSettings.gameMapScenes`)는 그대로다: `CandyForest, Test_GingerbreadVillage, ChocolateFactory, CursedCandyCarnival, Test_HauntedBakery`. 빌드 설정의 켜진 씬 7개도 바꾸지 않는다.
- MapSceneBuilder의 "Build Map Scenes"와 MapCompactor의 "Compact"는 실행하지 않는다(사용자 규칙). 두 도구 자체를 정리 대상으로 옮긴다.

### 47.1 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| CL0 | 계획 작성 | ✅ |
| CL1 | **A1·A2·C와 캐릭터 텍스처를 백업으로 이동.** 대상: 붓 커서(`Brush.fbx`·`BrushCursor.prefab`·`BrushCursorMaterial.mat`), `BackArrow.png`, Photon `Demos` 3폴더, 6.3 C 목록(캐릭터 Metallic/Roughness 8, `Maps/Common/Models` 97, `Cogworks_Interior_NoBelt`, `GD_GyroDrop.fbx`, 원본 로비 배경, `ITEM_CandyCell_*.fbx`·주황 아이콘, `07. Expression`, `CF_Lollipop_*.prefab`, `Cookie_BaseSkin_B~D`, 붓·지우개 도장 재질·`PaintErase.shader`, `PlayerNoFriction*`, `_TerrainAutoUpgrade`, `M_Glow_Yellow_HauntedBakery`, `Test_ChocolateFactoryBuildings` 씬·재질). `Test_ChocolateFactoryBuildings`를 만드는 `ChocolateFactoryBuildingsScene` 도구와 그 시험도 함께 정리한다 | ✅ |
| CL2 | **사운드 32개·음악 6곡 정리.** `SoundCatalog`·`MusicCatalog`에서 항목을 빼고 wav/ogg는 백업으로 옮긴다. `SoundId`·`MusicId` 번호는 남기고, `[System.Obsolete]` 대신 "은퇴" 주석으로 표시한다(직렬화 값 보호). 카탈로그 빌더(`AudioCatalogBuilder`)가 다시 넣지 않게 은퇴 목록을 두고, "모든 ID에 클립이 있다"는 시험은 은퇴 ID를 빼고 본다 | ✅ |
| CL3 | **N-01 물방울 셰이더를 빌드에 포함.** `TagOfChaos/WaterBubble`을 GraphicsSettings의 "항상 포함" 셰이더에 넣는다. 빌드 포함 여부를 확인하는 시험을 추가한다 | ✅ |
| CL4 | **K-02 죽은 코드 정리.** 몸 색칠 캔버스: `PlayerPaintCanvas` 삭제, 쿠키 프리팹에서 컴포넌트 제거, `PlayerSkinApplier`·`CookieLifeStatePresenter`·`WitchFinaleStage`의 분기 정리, `NetEventCodes.PaintStroke` 은퇴, `NetTamperMenu` 색칠 조작 항목 제거. A6 재질·셰이더, `ColorPaletteSO`·`DefaultColorPalette`도 정리한다. 감옥 풍선: `ToolKind.JailBalloon` 분기 8곳과 `Item_JailBalloon` 정리(enum 번호는 유지) | ✅ |
| CL5 | **옛 `Game_` 맵 파이프라인 정리.** 에셋: 6.2 L 목록(`Game_*.unity` 5, `Maps/*/Compact`, 맵별 통짜 FBX, 옛 탈출 장치 `ESC_<Map>.fbx`, Twisted 소품 FBX·프리팹, GingerDim 등 재질, 관람차·마법 오븐 애니메이션). 에디터: `MapSceneBuilder`·`MapCompactor`·`TwistedPropPlacer`·`GingerbreadNeonDimmer`·`PaletteCoverageMeter`·`AmbientPlacer`·`TwistedModelImportPostprocessor`·`MapCompactTests`를 백업으로 옮긴다. 공용 상수(맵 이름 5개, 통행 격자 반경 등)는 새 `Editor/Maps/MapScenes.cs`로 옮긴다. `Game_` 씬을 열던 도구와 시험(`MapPassabilityCheck`·`MapPlaytestDriver`·`WitchBackdropBuilder`·`ConvexGapScanner`·`WitchModelSetup`·`EscapeMapSetup`·`TestMapBuilder`, `EscapeTests`·`WitchFinaleTests`·`Request1021Tests`·`TwistedTests`·`AudioTests`·`BuildSceneTests`)은 **판에 쓰는 씬**을 보도록 바꾸거나, `Game_` 전용 부분만 지운다. `CoasterExitBuilder`·`CarouselModelSwap`·`TwistedPropBuilder`는 실제 맵 빌더가 쓰는 도우미만 남긴다. 런타임 `SceneNames.MapScenePrefix`(`Game_`)도 지운다 | ✅ |
| CL6 | **`Source~` 4곳(약 909 MB)을 `ArtSource/`로 이동.** 대상: `09. Environment/CandyForest/Source~`, `Maps/CursedCandyCarnival/Source~`, `Maps/Source~`, `10. Audio/Source~`, 그리고 `09. Environment/Witch/Source~`. 코드 주석이 가리키는 원본 경로도 고친다 | ✅ |
| CL7 | **확인.** 컴파일 오류 0, Console 예외·경고 확인, EditMode 시험 전체 실행, 미사용 에셋 재스캔(빌드 씬에서 끊긴 참조 0 · Missing 스크립트 0), Play Mode에서 로비 → 대기실 → 맵 이동·물풍선 물방울·쿠키 스킨 확인. 문서: research.md(K-02·K-14~K-17·N-01 완료 표시), README 행 갱신 | ✅ |

### 47.2 결과 (2026-11-02) ✅

**옮긴 것** — `_CleanupBackup/2026-11-02/<원래 경로>`에 357항목(파일 654개, 125 MB)을 옮겼다. `.meta`도 함께다. 되돌리려면 같은 경로로 다시 옮기고 Unity에서 Refresh한다.
- CL1(162): 붓 커서 3종, `BackArrow.png`, Photon `Demos` 3폴더(Chat·Realtime·PUN, 30.9 MB), 캐릭터 Metallic/Roughness 8, `Maps/Common/Models` 97, `Cogworks_Interior_NoBelt`, `GD_GyroDrop.fbx`, 원본 로비 배경, `ITEM_CandyCell_*.fbx` 4와 주황 아이콘, `07. Expression` 20, `CF_Lollipop_*.prefab` 4, `Cookie_BaseSkin_B~D` 5, 붓·지우개 도장 재질과 `PaintErase.shader`, `PlayerNoFriction*` 2, `_TerrainAutoUpgrade` 4, `M_Glow_Yellow_HauntedBakery`, `Test_ChocolateFactoryBuildings` 씬·재질과 `ChocolateFactoryBuildingsScene.cs`.
- CL2(38): 사운드 32개와 음악 6곡의 wav.
- CL4(9): `PlayerPaintCanvas.cs`, `ColorPaletteSO.cs`, `FinalizeStampMaterial.mat`, `PaintStamp.shader`, `PlayerPaintedSkin.shader`, `DefaultColorPalette.asset`, `Item_JailBalloon`·`Tool_JailBalloon`·`Icon_JailBalloon`.
- CL5(148, 52.6 MB):
  - `Game_*.unity` 5.
  - `Maps/*/Compact` 결과 메시. 단, 빌드 씬이 쓰는 `*_Terrain_Decor` 4개는 남겼다.
  - 맵별 통짜 FBX 33.
  - 옛 탈출 장치 `ESC_<Map>.fbx` 4.
  - Twisted 소품 FBX·프리팹 각 18(처음 기록의 "각 15"는 잘못 — 2026-11-03 정정). 단, 대기실이 쓰는 `TW_CrackedFence`·`TW_EyeLollipop_Warm`·`TW_HangingJellyBears` 3종과 `MT_*` 재질은 남겼다.
  - GingerDim 등 재질 15, 관람차 애니메이션·컨트롤러.
  - 에디터: `MapSceneBuilder`·`MapCompactor`·`TwistedPropPlacer`·`GingerbreadNeonDimmer`·`PaletteCoverageMeter`·`AmbientPlacer`·`MapCompactTests`.
- Windows가 폴더째 옮기기를 막아서(Photon `Demos`) 폴더 안 파일을 하나씩 옮겼다. 그 뒤 비게 된 폴더 9곳(`ColorTag/Shaders`, `03. SO/ColorTag`, `07. Expression`, `06. Physics`, `_TerrainAutoUpgrade` 등)은 `.meta`와 함께 지웠다.

**CL6** — `Source~` 5곳(파일 999개, 907 MB)을 `ArtSource/<원래 경로에서 Assets/를 뺀 것>`으로 옮겼다(폴더째 이동). 깊이가 같아서 Blender·소리 스크립트의 "스크립트 위치 기준" 상대 경로는 그대로 맞는다. 코드 쪽은 이렇게 고쳤다.
- `CandyForestAssets.SourceDir` → `ArtSource/09. Environment/CandyForest/Source~`.
- 주석 4곳의 원본 경로도 고쳤다.

**코드 변경**
- 런타임(15파일):
  - **몸 색칠 제거**: `PlayerSkinApplier`(합성 재질 분기), `CookieLifeStatePresenter`·`WitchFinaleStage`(가루 색 대체 경로)를 정리했다. 가루 색은 캐릭터 표(`SkinCatalogSO`)에서만 온다.
  - **이벤트 코드 은퇴**: `NetEventCodes.PaintStroke`(1)를 은퇴시켰다.
  - **감옥 풍선 제거**: `ToolKind`에 **번호를 고정**했다(`JailBalloon`=3 은퇴, 나머지 값은 그대로 — 에셋 직렬화 보호). `ToolUser`·`ToolHitReceiver`·`HeldItemPresenter`·`EscapeAuthority`의 감옥 풍선 분기 6곳을 지웠다.
  - **소리 ID 은퇴**: `SoundId` 32개와 `MusicId` 6개를 enum에서 뺐다. 은퇴 번호는 enum 위 주석에 적고 다시 쓰지 않는다. 다른 ID 번호는 바뀌지 않는다.
  - **`Game_` 접두사 제거**: `SceneNames.MapScenePrefix`(`Game_`)를 없앴다. 맵 판정은 `Test_` 또는 실제 모델 맵이다.
  - `WaterBubbleView.ShaderName`을 공개해 시험이 확인한다.
- 에셋:
  - `HideOrSeekPlayer.prefab`에서 `PlayerPaintCanvas` 컴포넌트를 뺐다.
  - `EscapeCatalog.items`에서 감옥 풍선을 뺐다(27 → 26).
  - `SoundCatalog` 항목 107 → 75, `MusicCatalog` 23 → 17.
  - **GraphicsSettings "항상 포함"에 `TagOfChaos/WaterBubble`을 추가했다(N-01).**
- 에디터:
  - 새 `MapScenes`(맵 이름 5개, 판에 쓰는 씬 경로 = 실제 맵 또는 `Test_`, 기본 격자 반경 70).
  - 옛 `Game_` 씬을 열던 도구는 판에 쓰는 씬을 보도록 바꿨다: `MapPassabilityCheck`(All Game Map Scenes), `MapPlaytestDriver`, `WitchBackdropBuilder`, `ConvexGapScanner`, `WitchModelSetup`, `EscapeMapSetup`.
  - 실제 맵 빌더가 쓰는 도우미만 남긴 것:
    - `CoasterExitBuilder`: 모델·재질·쐐기 메시만 남김. 옛 탈출구 조립은 삭제.
    - `CarouselModelSwap`: Game_ 메뉴 삭제.
    - `TwistedPropBuilder`: 충돌체·숨을 곳·폴더 도우미만 남김. TW 프리팹·팔레트 재질 만들기는 삭제.
    - `TwistedAtmosphere`: 로비·대기실만 남김(메뉴 "Apply Twisted Atmosphere (Lobbies)").
    - `TestMapBuilder`: 경로 상수만 남김. Game_ 복사 재생성과 판 맵 목록 덮어쓰기는 위험해서 삭제.
  - 그 밖: `EscapeAssetsBuilder`에서 감옥 풍선 항목 삭제, `UiSoundInstaller`에서 색칠 버튼 소리 삭제, `AudioCatalogBuilder`에서 은퇴 ID 분기 삭제, `NetTamperMenu` 5번(색칠 조작) 삭제.
- 시험:
  - **바꾼 것**
    - `AudioTests`: 맵 곡 규칙을 판에 쓰는 씬 이름으로 바꿨다.
    - `EscapeTests`·`WitchFinaleTests`: `MapScenes`를 보도록 바꿨다.
    - `RoomSyncTests`: 씬 이름을 `CandyForest`로 바꿨다.
  - **새로 넣은 것**
    - `BuildSceneTests.RuntimeFoundShaders_AreAlwaysIncluded`.
  - **지운 것**
    - 옛 `Game_` 씬을 검사하던 것: `TwistedTests`의 맵 분위기·소품·숨을 곳·지하 소리·놀이공원 충돌체 시험, `Request1021Tests`의 Game_ 회전목마·롤러코스터 탈출구, `BuildSceneTests`의 Game_ 삭제 오브젝트 확인, `AudioTests`의 AmbientPlacer 표 3개.
    - 은퇴 소리를 검사하던 것: `Request1011Tests`의 고장 오븐 소리 2개.
    - `ChocolateFactoryBuildingTests`의 확인 씬 시험.

**확인**
- 컴파일 오류 0, Console 오류·경고 0(업로드·Refresh 직후).
- 빌드 씬 7개 + `04. Prefabs`·`Resources` 프리팹 + `Resources`·`03. SO` 데이터, 모두 217개 파일의 GUID 참조를 전수 검사했다 → **끊긴 참조 0**. 지운 형식(`PlayerPaintCanvas`·`ColorPaletteSO`·`MapSceneBuilder`·`MapCompactor`·`AmbientPlacer`·`TwistedPropPlacer`)이 어셈블리에 없는 것도 확인했다.
- EditMode 전체 350개 중 실패 1개(`Request1011Tests.OvenBroken_IsGearB2Loop` — 은퇴한 소리 파일 검사). 그 시험을 지운 뒤 `Request1011Tests` 39/39, `BuildSceneTests` 9/9(새 셰이더 시험 포함)을 통과했다.
- Play Mode(`CandyForest` 오프라인 방, 쿠키 + 괴물):
  - 쿠키 몸 재질 = `Cookie_BaseSkin_A/Standard`(합성 셰이더 없음).
  - 물방울 = `TagOfChaos/WaterBubble`(괴물 몸에 만들어 확인).
  - 잡기 요청 → 방장 거절(NotMonster) → 즉시 해제 정상.
  - 맵 판정 `IsMapScene(CandyForest)` = 참.
  - 예외 0. 경고 3: 잡기 거절 로그(의도한 시험), `[NetGuard]` 스태미나 경고 2(오프라인에서 쿠키·괴물이 같은 액터 1이라 생긴 시험 환경 현상, §46 기능, 이번 정리와 무관).
- 결과 크기:
  - `Assets` 2,688 MB(약 1 GB 감소).
  - 빌드에서 빠진 것은 이렇다: 붓 커서 3.8 MB, Photon 데모 `Resources` 2 MB, 사운드·음악 10.5 MB.

**남은 것 / 주의**
- `Editor/Escape/Legacy~`(옛 배치 도구 보관)는 그대로 두었다.
- 옛 `Game_` 맵을 다시 만들 수는 없다(도구·원본 메시는 백업에 있음). 원본 `.blend`는 `ArtSource/Maps/Source~`에 있다.
- 대기실의 Twisted 소품 3종은 남았지만, 그것을 배치하던 `TwistedPropPlacer`는 없어졌다(지금 배치는 씬에 저장돼 있음).
- 6.5 큰 건물 FBX(133 MB·115 MB)는 이번 범위가 아니다(K-18).
- 멀티 빌드 확인이 필요하다: 새 빌드에서 물풍선 물방울이 셰이더로 보이는지.

## 48. 2026-11-03 진저브레드 마을 꾸미기 오브젝트 — 지상·지하 소품과 바닥 타일(Blender, 텍스처)

**요청**: 오브젝트 안내 그림(1장)을 토대로 진저브레드 마을에 놓을 오브젝트를 Blender로 만들고 텍스처까지 입힌다. 진저브레드 마을은 지상(분홍 과자 마을)과 지하(보라 돌 유적·수정 동굴)가 있으므로 그에 맞게 나눈다. 두 번째 그림은 나중 배치 예시다(건물은 아직 만들지 않는다). 오브젝트마다 사진을 보여준다.

**크기 기준**: 쿠키 키 2.0 m(캡슐 반경 0.46 m), 괴물 키 약 3 m(§40과 같음). 원점 = 바닥 가운데, 앞 = −Y.
**이름**: `GIN_`(지상 소품), `GIN_UG_`(지하 소품), `GIN_FL_`(바닥 타일 1 m).
**텍스처**: 코드로 만든다(albedo·normal·metalSmooth, Unity Standard 기준). 소품은 재질별 이음매 없는 반복 텍스처, 바닥은 1 m = 1024 px.
**작업 위치**: Blender 제작·사진은 작업 컨테이너(bpy 4.4)에서 한다. Unity 반영(모델·텍스처 → `Assets/09. Environment/GingerbreadVillage/`, 재질·프리팹·충돌체)은 MCP가 연결된 뒤에 한다. 배치는 맵 작업 때 한다.

| 단계 | 내용 | 상태 |
|---|---|---|
| G0 | 계획 작성 | ✅ |
| G1 | 텍스처(크림·진저브레드·사탕 줄무늬·나무·돌·보라 돌·수정·천 배너·금속 등) | ✅ |
| G2 | 지상 소품 + FBX | ✅ |
| G3 | 지하 소품 + FBX | ✅ |
| G4 | 바닥 타일 9종 + FBX | ✅ |
| G5 | 오브젝트별 사진·줄 세우기 사진(2 m 쿠키 기준 막대) → 사용자에게 보여주기 | ✅ |
| G6 | (MCP 연결 후) Unity 가져오기·재질·프리팹, §47 기록 정정(Twisted 소품 18개), 문서 올리기 | ✅ 2026-11-04 (§48.2) |

### 48.1 결과 (2026-11-03) — G1~G5 ✅

**G1 텍스처**(코드 생성 `gin/make_textures.py`·`make_floor.py`)
- 소품용 반복 텍스처 34종(512 px): 크림 3(분홍 스프링클·흰 스프링클·민무늬), 진저브레드, 쿠키 반죽, 초콜릿, 사탕 줄무늬 3(빨강·분홍·보라), 차양, 나무 2, 돌 벽돌 3(라일락·보라 이끼·회보라), 보라 바위, 수정, 금, 쇠, 체리, 초, 마카롱 2, 리본 금, 상자 3, 잎, 컵케이크 종이, 배너 2(분홍·보라 + 토끼 문장), 토끼 표지판 등.
- 바닥 9종(1 m = 1024 px): 테두리가 있어 이어 깔아도 맞는다.
- 모두 albedo·normal·ms(R 금속, A 매끄러움). 빛나는 금 타일은 emission도 있다.
- 보로노이 돌 무늬는 씨앗이 겹쳐 쐐기 모양 얼룩이 생겨서, 흩뿌린 격자 씨앗으로 바꿨다.

**G2 지상 소품 22종**(`gin/props_ground.py`, 원점 = 바닥 가운데, 앞 = −Y)

| 오브젝트 | 크기(가로×세로×높이 m) | 삼각형 |
|---|---|---:|
| `GIN_FrostedPineTree` 크림 트리 | 2.30×2.30×3.15 | 2,580 |
| `GIN_CandyTree` 사탕 케이크 나무 | 3.17×3.11×3.45 | 7,718 |
| `GIN_Lollipop` 막대사탕 | 1.30×0.64×2.80 | 7,952 |
| `GIN_GingerbreadMan` 진저브레드맨 | 1.46×1.00×1.92 | 4,748 |
| `GIN_HeartCookie` 하트 쿠키 | 1.17×0.42×1.41 | 3,056 |
| `GIN_GiftBoxes` 선물 상자 | 1.63×1.36×1.51 | 2,508 |
| `GIN_CandyCane` 사탕 지팡이 | 0.96×0.52×2.18 | 2,016 |
| `GIN_SignPost` 토끼 표지판 | 1.18×0.48×2.21 | 2,222 |
| `GIN_StreetLamp` 가로등 | 0.64×0.60×3.79 | 2,192 |
| `GIN_BannerStand` 배너 2개 | 2.00×0.40×3.32 | 2,784 |
| `GIN_CakeBench` 케이크 벤치 | 1.98×0.75×1.67 | 6,752 |
| `GIN_CandyFence` 사탕 울타리 | 2.62×0.32×1.56 | 3,376 |
| `GIN_CherryPillar` 체리 기둥 | 0.72×0.72×3.47 | 2,182 |
| `GIN_CandyCart` 과자 수레 | 3.27×2.29×3.05 | 14,842 |
| `GIN_MeringueSwirl` 머랭 소용돌이 | 2.05×1.76×1.52 | 1,924 |
| `GIN_GiantCookie` 큰 쿠키 | 1.52×0.57×1.54 | 688 |
| `GIN_ChocolateBar` 초콜릿 판 | 1.06×0.28×1.42 | 864 |
| `GIN_Macaron` 마카롱 | 1.34×1.35×0.82 | 1,080 |
| `GIN_Cupcake` 컵케이크 | 1.18×1.18×1.56 | 2,120 |
| `GIN_PillarFence` 돌기둥 담 | 3.05×0.55×1.74 | 4,940 |
| `GIN_WoodFence` 나무 울타리 | 2.02×0.22×1.15 | 1,260 |
| `GIN_CandyArch` 사탕 아치 문(통과 폭 2.5 m) | 3.80×0.72×4.15 | 3,278 |

**G3 지하 소품 13종**(`gin/props_ug.py`)

| 오브젝트 | 크기(가로×세로×높이 m) | 삼각형 |
|---|---|---:|
| `GIN_UG_StoneArch` 돌 아치 문(입구 1.8×2.7 m) | 3.86×0.99×3.37 | 2,772 |
| `GIN_UG_SkullPortal` 해골 왕관 포털(빛 문 1.4 m) | 3.90×1.03×4.28 | 10,532 |
| `GIN_UG_RuinWall` 무너진 돌담 | 3.72×1.39×2.02 | 2,268 |
| `GIN_UG_RockSpire` 보라 바위 기둥 | 2.08×1.81×2.76 | 340 |
| `GIN_UG_Crystals` 수정 무리(빛남) | 1.63×1.25×1.97 | 248 |
| `GIN_UG_StoneFence` 돌기둥 쇠 울타리 | 2.92×0.52×1.74 | 1,494 |
| `GIN_UG_CrownArch` 왕관 아치 | 3.40×0.96×4.47 | 4,088 |
| `GIN_UG_Banner` 보라 깃발 | 1.05×0.44×3.34 | 632 |
| `GIN_UG_RockPile` 돌무더기 | 1.88×1.27×0.98 | 120 |
| `GIN_UG_MineCart` 광산 수레(레일 1칸 포함) | 2.60×1.41×1.54 | 2,304 |
| `GIN_UG_CrateStack` 나무 상자 더미 | 1.94×1.14×1.72 | 3,240 |
| `GIN_UG_Barrels` 나무통(큰·작은) | 1.60×0.95×1.15 | 1,840 |
| `GIN_UG_ArrowSign` 화살 표지판 | 2.11×0.56×2.53 | 1,150 |

**G4 바닥 타일 9종**(`gin/build_floor.py`): 1 m 정사각 판(두께 5 cm, 윗면 높이 0, 윗면 UV 0..1).
- 지상: 분홍 체크(0.25 m 칸), 왕관(황갈 돌), 쿠키, 물, 풀밭 디딤돌.
- 지하: 왕관(보라 돌), 돌 벽돌(이끼), 빛나는 금 간 보라 돌, 연못(연잎·돌 테두리).

**G5 사진**
- 오브젝트별 사진 44장(2 m 쿠키 막대 포함), 이름·크기 표가 붙은 모음 5장, 지상·지하 줄 세우기 2장, 바닥 3×3.
- 사용자에게 보냈다.
- 묶음: `GIN_GingerbreadVillage_Objects.zip`(FBX 44 — Ground 22·Underground 13·Floor 9, 텍스처 162장, `.blend` 2, 제작 스크립트, 사진).

**만들면서 고친 것**
- 크림 껍질이 돔 안으로 묻혀 보이지 않았다 → 밑 윤곽을 따라 감싸게 했다(`cream_on`).
- 곡선에서 만든 관(크림 줄·소용돌이)이 회색으로 보였다. 원인은 변환할 때 생긴 두 번째 UV였다 → UV를 `UVMap` 한 장만 쓰게 했다.
- 배너 가로대 위치가 두 번 적용돼 떠 있었다.
- 포털·수정이 너무 밝아 하얗게 날아갔다 → 발광을 낮췄다.

**다음(G6, MCP 연결 후)**
- 무엇을 넣나: FBX·텍스처를 `Assets/09. Environment/GingerbreadVillage/(Models|Textures)`에 넣는다.
- 재질: Standard 재질(빛나는 것은 Emission).
- 프리팹: 충돌체를 붙인다(통과하는 문·아치는 기둥만).
- 범위: 배치는 맵 작업 때 한다.

### 48.2 Unity 반영(G6 + §49 CT4) ✅ 2026-11-04
- **전송**: FBX 45개(지상 22·지하 13·바닥 9·시계탑 1, 약 8 MB)를 `GinStaging/Props/`로 올렸다. 텍스처 162장은 §50 때 `GinStaging/Shared`로 이미 올라가 있었다.
- **새 메뉴**: `Tools/TagOfChaos/Gingerbread/5. Import And Build Village Props`(`Assets/Editor/Gingerbread/GingerbreadPropSetup.cs`).
  - 모델은 `Assets/09. Environment/GingerbreadVillage/Models/(Ground|Underground|Floor|ClockTower)`에 넣는다.
  - 프리팹은 `Assets/04. Prefabs/Environment/GingerbreadVillage/<같은 그룹>/`에 만든다.
  - 재질은 건물과 같은 `M_GIN_*` 공용 재질을 쓴다(`GingerbreadBuildingSetup`의 재질 표·FBX 재질 연결을 같이 쓰도록 `internal`로 바꿈).
  - `_emission.png`가 있는 공용 재질(시계판·금 간 빛 돌)은 발광 텍스처를 쓴다.
- **충돌체**: 부품 메시 그대로의 오목 MeshCollider라 아치·문 아래 빈 곳은 지나갈 수 있다. `COL_*`는 충돌 전용이다.
- **시계탑**: `Door_L`·`Door_R` → 양문 `Door_Front`(MapDoor 애니메이터·InteractableDoor, 안쪽 −90°, ID `GIN_ClockTower_Front`). `COL_StairRamp`는 계단 걷기 경사다. 양문을 만드는 코드는 건물 도구의 `MakeDoorPair`를 같이 쓴다.
- **검사**: 프리팹 45개 모두 충돌체가 있다. 텍스처 없는 재질은 `glow_*`·`cherry_gloss`(색·발광만 쓰도록 만든 것)뿐이다. Unity 안에서 프리팹별 사진 46장(시계탑 문 열림 포함)을 찍었다(`unity_props_all.png`, `unity_clocktower.png`). 컴파일 오류·Console 경고 0.
- **배치**는 맵 작업 때 한다(§48 범위). §47 정정(Twisted 소품 18개)은 §47 본문에 이미 반영돼 있다.

## 49. 2026-11-03 진저브레드 마을 시계탑(지하로 내려가는 입구) — Blender 모델·텍스처

**요청**
- 참고 그림의 시계탑을 Blender로 만들고 텍스처까지 입힌다. 지하로 내려가는 곳에 둔다.
- 가운데 문이 열리고 안으로 들어갈 수 있어야 한다.
- 쓸지는 사용자가 사진을 보고 정한다.

| 단계 | 내용 | 상태 |
|---|---|---|
| CT1 | 텍스처: 진저브레드 판벽 2(진한·밝은), 시계판(로마 숫자, 빛나는 판 + emission), 빨간 깃발 | ✅ |
| CT2 | 모델(`gin/clocktower.py`) + FBX(몸통 + 문 두 짝 + 걷기 경사 충돌) + `.blend` | ✅ |
| CT3 | 사진 4장(전체·정면·문 열림·단면) → 사용자 확인 | ✅ (판단 대기) |
| CT4 | (사용하기로 하면, MCP 연결 후) Unity 가져오기·재질·프리팹·문 상호작용(InteractableDoor)·충돌체 | ✅ 2026-11-04 (§48.2) |

### 49.1 결과

**크기·좌표**
- 13.5 × 8.2 m, 땅 위 높이 15.6 m(깃발 끝), 땅 아래 3.6 m. 앞 = −Y.
- 원점 = 탑 가운데 바닥(땅 높이 0). 문 바깥 면은 y = −3.4.

**구성**
- 아래층: 속이 빈 진저브레드 판벽(5 × 6.8 m). 라일락 돌 아치 문틀과 금 마름모 장식이 있다.
- 시계층: 빛나는 시계판(지름 3.4 m), 금 테·바늘, 모서리 기둥 4개.
- 위층: 모서리 등불 4개, 작은 층(빛나는 창), 분홍 크림 돔(흘러내림), 체리, 빨간 깃발.
- 층마다 분홍 크림 띠와 흰 크림 흘러내림을 둘렀다.
- 양옆 날개: 빛나는 아치 창, 분홍 크림 지붕.
- 작은 탑 2개: 크림 지붕과 분홍 소용돌이를 올렸다.
- 서 있는 등불 2개.

**문**
- 두 짝 여닫이 `Door_L`·`Door_R`. 원점은 경첩 아래(x = ±1.2, y = −3.12)이고, 몸통의 자식이다.
- 통과 폭 2.4 m, 높이 4.2 m(아치). 쿠키 2 m와 괴물 3 m가 모두 지나간다.
- **안쪽(+Y)으로 열린다**: `Door_L`은 +Z축 기준 +100°, `Door_R`는 −100°.
- 문짝마다 금 띠, 빛나는 둥근 창, 손잡이, 쇠 경첩이 있다.

**안**
- 문 안 층계참(깊이 1.35 m — 문짝이 안으로 열리는 자리).
- 계단 12칸: 높이 0.3 m, 깊이 0.32 m, 폭 4.3 m.
- 지하 바닥(−3.6 m, 보라 돌).
- 뒷벽 아래 지하 통로 구멍(폭 2.4 m, 높이 3.3 m): 지하 맵과 이을 자리다.
- 안쪽 등불 6개.
- 땅 아래 벽은 회보라 돌이다.

**걷기 충돌**
- `COL_StairRamp`: 층계참 끝(0 m)에서 계단 끝(−3.6 m)까지 이어지는 쐐기. 렌더하지 않는다.
- 계단 한 칸 0.3 m를 캐릭터가 오르내리지 못할 수 있어, 롤러코스터 계단처럼 경사 충돌을 둔다.

**규모**
- 삼각형: 몸통 39,520, 문 1,136 × 2.
- 재질 15종: 판벽·밝은 판벽·라일락 돌·회보라 돌·보라 돌·분홍/흰 크림·시계판·금·빛·나무·체리·잎·깃발.

**확인**
- FBX를 다시 불러와 확인했다: 몸통 + `Door_L`·`Door_R`(경첩 원점) + `COL_StairRamp`. 셋 다 몸통의 자식이다.
- 사진: 전체(3/4)·정면·문 열림(층계참과 계단)·단면(오른쪽 절반을 잘라 계단·지하 바닥·문이 보임).

### 49.2 2판 — 참고 그림에 다시 맞춤 (사용자: "너무 밋밋하다, 사진대로 맞나")

**1판과 참고 그림의 차이(직접 나란히 놓고 비교)**
- 비율: 1판은 낮고 넓었다. 참고 그림은 시계층이 넓고 크다.
- 시계: 1판은 크림 판에 숫자였다. 참고 그림은 노랗게 빛나는 판에 바큇살 무늬다.
- 탑몸: 1판에는 시계 아래 별 장식 판과 양쪽 굵은 기둥이 없었다.
- 바닥층: 1판은 날개가 따로였다. 참고 그림은 넓은 한 덩어리이고, 문 칸이 앞으로 나와 있으며 문이 빛난다.
- 모서리: 1판은 둥근 작은 탑이었다. 참고 그림은 네모 기둥 + 소프트아이스크림 장식 + 등불이다.
- 크림: 1판은 흰 구슬 줄이었다. 참고 그림은 두꺼운 분홍 크림 판과 긴 흘러내림이다.
- 벽: 1판은 세로 판자였다. 참고 그림은 큰 진저브레드 블록이다.
- 조명: 1판은 밋밋한 낮 조명이었다.

**2판(`gin/clocktower2.py`)**
- 그대로 둔 것: 문·속 빈 아래층·계단·지하 통로·경사 충돌 수치(1판 `clocktower.py`의 상수를 같이 씀).
- 크기: 15.5 × 8.0 m, 땅 위 23 m(깃발 끝), 땅 아래 3.6 m.

| 부분 | 구성 |
|---|---|
| 바닥층 | 문 칸 높이 5.3 m(밝은 진저브레드 아치 블록·쐐기돌), 날개 높이 4.4 m(어두운 아치 창·분홍 창턱), 반폭 7.0 m |
| 모서리 기둥 | 네모 1.35 m · 높이 7 m + 크림 + 분홍 소프트아이스크림, 앞 땅에 등불 |
| 탑몸 | 높이 3 m. 굵은 기둥 2개 + 어두운 판에 금 별 3개 |
| 시계층 | 8.2 m 폭 · 높이 5.7 m. 두꺼운 네모 틀, 빛나는 노란 시계(지름 4.9 m, 바큇살), 금 테·바늘·징 4개, 모서리 전구 4개 |
| 꼭대기 | 블록 + 금 박공 + 보라 보석 |
| 돔 | 휘핑 크림 2단 + 크림 테 2개 |
| 맨 위 | 큰 체리(지름 1.7 m) · 빨간 제비꼬리 깃발 |

- 크림: 두꺼운 분홍 판 + 길게 흘러내리는 치마(옆면마다 따로 만든 흘러내림 판). 새 텍스처 `icing_pink`(스프링클 없는 진한 분홍).
- 벽: 큰 블록 텍스처 `ginger_block`·`ginger_block_light`.
- 문짝: 밝은 판벽 + 앞면 빛 판(안에서 새어 나오는 빛).
- 사진 조명: 해 질 녘(어두운 회보라 배경, 따뜻한 해, 빛나는 것 강조).

**규모·확인**
- 삼각형: 몸통 63,168, 문 1,244 × 2.
- FBX를 같은 이름으로 다시 내보냈다(`GIN_ClockTower.fbx`: 몸통 + `Door_L`·`Door_R` + `COL_StairRamp`).
- 사진: 참고 그림과 나란히 놓은 모음, 정면·전체·문 열림·단면.
- 1판은 `ClockTower_*.png` 사진으로 남겨 비교할 수 있게 했다.

### 49.3 3판 — 사용자가 짚은 두 곳(꼭대기, 문 주위)을 참고 그림에 맞춤

**꼭대기**
- 시계 둘레에 두꺼운 고리 틀을 두르고, 맨 위에 금 패를 달았다.
- 앞 모서리 기둥에 빛나는 금빛 마름모 창을 냈다.
- 모서리 등은 금 받침의 양파 모양 호박색 등으로 바꿨다.
- 시계층 위 크림은 연한 분홍(`icing_light`)으로 바꿨다. 두껍고, 둥글게 길게 흘러내린다.
- 꼭대기 블록은 작은 진한 진저브레드 집으로 바꾸고, 앞에 쿠키 장식 2개를 달았다.
- 금 오각 문장을 크림 위에 서서 앞으로 나오게 했다. 안은 초콜릿 판 + 금 별 + 작은 수정이다.
- 돔은 매끈한 분홍 크림 한 덩이(부드러운 곡선, 약한 소용돌이)로 바꿨다.
- 체리는 반질반질한 단색으로 바꿨다. 텍스처 때문에 딸기처럼 보였다.

**문 주위**
- 아치는 큰 밝은 진저브레드 블록 5개 + 뾰족 쐐기돌로 바꿨다.
- 문설주는 큰 블록 3단 + 받침이다. 양옆 진한 기둥은 굵게 했다.
- 문짝은 전체가 따뜻하게 빛나게 하고, 가운데 금 손잡이 판을 달았다. 둥근 창과 띠는 없앴다.
- 창은 뾰족 아치 창(분홍빛 돌 틀, 십자 창살, 창턱)으로 바꿨다.
- 날개에 진한 기둥을 세웠다. 처마는 밝은 블록 + 금 징이다.
- 아랫단에 라일락 돌 블록을 줄지어 놓았다.
- 모서리 기둥 옆에 육각 등불을 매달았다(쇠 팔).
- 모서리 기둥은 베이지 바탕에 넓은 분홍 소용돌이 띠(`swirl_pillar`)를 입혔다.

**사진·고친 것**
- 사진은 Standard 색 변환으로 찍었다. AgX는 빛나는 금빛을 흰색으로 바래게 해서 바꿨다. 다른 소품 사진은 AgX 그대로다.
- 크림 판과 흘러내림 사이에 생긴 검은 틈을 없앴다. 흘러내림 판 위쪽이 크림 판 옆면을 덮게 했다.

**규모·FBX**
- 17.3 × 8.0 m, 땅 위 23 m, 땅 아래 3.6 m. 삼각형: 몸통 73,902, 문 708 × 2.
- FBX 구성은 그대로다: 몸통 + `Door_L`·`Door_R`(경첩 원점) + `COL_StairRamp`.

### 49.4 울퉁불퉁 벽 블록 ✅
- 요청: "벽 블록도 사진처럼 울퉁불퉁하게 만들어줘"
- ✅ 텍스처: `ginger_rough`, `ginger_rough_light`, `stone_lilac_rough` (줄눈 없음, 부스러기 점·움푹한 곳)
- ✅ `lumpy_block` (둥근 모서리 + 꼭짓점 흔들기), `clad` (벽면을 크기 다른 블록으로 덮기, 문·창 자리 비움), `stack_pillar` (기둥을 어긋나게 쌓기)
- ✅ 덮은 곳: 날개 앞·뒤·옆, 문 칸 뒤, 기둥, 시계층·꼭대기 옆, 문설주·아치·쐐기돌, 라일락 받침·문턱
- ✅ 결과: 17.26×8.05×27.23 m, 125,850 tris, 문 708 tris ×2, 문 경첩·COL_StairRamp 유지
- ✅ 사진: `sheet_ct3_compare/detail/views.png`, zip 갱신

---

# 50. 2026-11-04 진저브레드 마을 큰 건물 5채 — 문(앞·뒤)·내부·텍스처 다시 만들기 (단계 B0~B6)

## 50.1 요청
- 받은 FBX 5개(Meshy): `Candy_Cane_Cottage`(분홍 지붕 집), `Candy_Cog_Cottage`(마카롱·톱니 집), `Candy_Cottage`(초콜릿 판 집), `Gingerbread_Mill`(톱니바퀴 방앗간), `Bubblegum_Skull_Cauldron`(해골 가마솥 집).
- 꾸밈 + 쿠키가 숨는 건물. 괴물·쿠키가 문으로 들어갈 수 있게, 분위기에 맞는 내부, 텍스처까지. 해상도 때문에 깨지지 않게 확실히 확인 후 다시 만들기. 겉·내부 사진.
- 추가 요청: 앞뒤로 나갈 수 없는 건물은 뒤쪽에 나가는 문.

## 50.2 원본 검사 결과(B1)
| 항목 | 값 | 문제 |
|---|---|---|
| 메시 | 한 덩어리, 닫힌 메시(구멍·비다양체 0), 삼각형 22.5만~31.6만, 크기 약 1.2~1.6 × 0.8~1.5 × 1.9 단위 | 속이 꽉 차 있어 들어갈 수 없음. 문은 그림뿐 |
| 텍스처 | 2048² albedo·normal·roughness·metallic(전부 0) | UV 조각 수천 개가 **여백 없이 붙어 있음** → 유니티 밉맵·압축에서 옆 조각 색이 번져 이음매가 깨져 보임 |
| 해상도 | 원본 크기로 키우면 약 35 px/m | 가까이서 흐림 |
| 뒷문 | 분홍 지붕 집·마카롱 집은 뒤에 그려진 문 있음, 나머지 3채 없음 | |

## 50.3 결정
| 항목 | 값 | 이유 |
|---|---|---|
| 문 크기 | 폭 6.6 m · 높이 7.6 m(반원 아치), 앞·뒤 모두 | 맵 문 기준(괴물 겉모습 6.5 m → 폭 6.5·높이 7.4 m 이상) |
| 건물 높이 | 분홍 지붕 집 28 · 마카롱 집 28 · 초콜릿 집 26 · 방앗간 30 · 가마솥 32 m | 시계탑(23 m)과 비슷하게. 그려진 문은 6.6 m 문이 들어가기엔 작아서 그 자리에 문틀을 새로 붙임 |
| 내부 | 1층 방(벽 높이 8.6 m), 벽 두께 0.7 m 이상 남김(광선 검사로 가장 큰 상자) | 내부 벽 8 m 이상 기준 |
| 뒷문 | 5채 모두. 그려진 뒷문이 있는 2채는 그 자리, 나머지는 가운데 | 앞→뒤 통과 |
| 텍스처 | 7만 삼각형으로 줄이고 UV 새로(조각 사이 8~10 px 여백) → 원본에서 4096²로 굽기(albedo·normal·roughness) + ms·emission(창 불빛) | 밉맵 1/8까지 번짐 없음 |

## 50.4 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| B0 | 계획 | ✅ |
| B1 | 원본 검사(메시·UV·텍스처·문 위치 앞·뒤) | ✅ |
| B2 | 겉 다시 만들기: 크기 맞춤, 7만 삼각형, 새 UV, 4096 굽기 5채 | ✅ 밀도 54~60 px/m(원본 35), UV 사용 50~55% |
| B3 | 방·앞뒤 문 뚫기, 문틀, 양문 4짝(경첩 원점), 주제별 가구, 충돌체(껍데기 9천 삼각형 + 가구 상자), 통행 검사 | 진행 중 |
| B4 | 밉맵 깨짐 비교(원본 vs 새 것, 1/4·1/8) | ⬜ |
| B5 | 사진(겉 앞·뒤, 문 열림 + 크기 비교, 내부 2, 위에서 본 평면) | ⬜ |
| B6 | 묶음 zip, 유니티 가져오기 설정 안내(Max Size 4096) | ⬜ |

## 50.5 범위 늘어남(사용자 요청)
- 지하 건물 5채(`지하 마녀 항아리·마카롱·사탕·초콜릿·쿠키 바퀴`)도 같은 작업. 룬 건물 4채(노랑·빨강·분홍·파랑)도 같은 작업 + 가운데 꽂는 받침.
- 룬 건물 B안(사용자 결정): 판마다 정해진 룬 색 건물을 **쿠키에게만** 보여 주고, 스파이·괴물에게는 4곳 모두 같은 **기본(무채색) 건물**. 충돌체·문·받침·길찾기는 공통.
- Unity 전송: 사용자 결정 3번(MCP로 천천히). 프로젝트 밖 `GinStaging/`에 올린 뒤 도구로 `Assets/09. Environment/GingerbreadBuildings/`에 옮긴다.

## 50.6 만들면서 고친 것
| 문제 | 고친 방법 |
|---|---|
| 밉맵 1/8에서 크림에 가는 금(UV 조각 간격 8 px) | 간격 16 px로 다시 굽기(지상 5채 다시, 지하·룬은 처음부터) |
| 방앗간은 속이 빈 얇은 벽 → 방이 안 잡힘 | 단면에서 벽에 둘러싸인 빈 곳도 안으로 세고, 방·통로 둘레를 먼저 채운 뒤 깎기 |
| 지하·룬 건물은 앞뒤가 뚫린 홀 + 무너진 들보 → 불리언 실패(몸통 34삼각형) | '지우고 덧대기': 방·통로 안의 원래 면을 지우고 깨끗한 안쪽 면을 덧댐(문 앞 길까지 비우고 돌길) |
| 덧댄 면 재질 번호가 모두 0(겉 텍스처가 벽에) | 면 위치·방향으로 바닥·천장·벽·통로 재질을 다시 정함 |
| 원래 벽을 지운 자리에서 덧댄 면 뒷면이 보임(유니티에서는 뚫려 보임) | 덧댄 면 바깥쪽에 0.08 m 겉면을 하나 더(문틀 재질) |
| 통로를 가로지르는 긴 막대(빨강 룬) | 모서리 중간 점도 검사해 지움 |
| 좁은 방에 가구 0개(초콜릿·마녀 항아리) | 좁은 방은 통로 4 m + 문짝 열리는 앞뒤 3.6 m 비우고 배치 |
| 가구가 벽을 보고 섬 | 회전 방향 고침 |

## 50.7 결과(2026-11-04) ✅
| 건물 | 방(가로 × 깊이, 높이 8.6 m) | 내부 | 통행(문 6.6 × 7.6 m, 앞→뒤) |
|---|---|---|---|
| 지상 사탕 `GIN_BLD_CandyCaneCottage` | 11.5 × 10.8 | 거실(벽난로·책장·소파·식탁·트리·샹들리에) | 막힘 0 |
| 지상 마카롱 `GIN_BLD_CandyCogCottage` | 12.5 × 12.0 | 공방(톱니 장식·작업대·상자·통) | 막힘 0 |
| 지상 초콜릿 `GIN_BLD_ChocoCottage` | 10.8 × 8.5 | 과자 가게(계산대·병 선반·컵케이크) | 막힘 0 |
| 지상 방앗간 `GIN_BLD_GingerbreadMill` | 11.8 × 6.0 | 밀가루 자루·통 | 막힘 0 |
| 지상 마녀 항아리 `GIN_BLD_SkullCauldron` | 9.5 × 9.3 | 물약 선반·해골 초 | 막힘 0 |
| 지하 사탕 `GIN_UG_CandyCaneCottage` | 12.2 × 16.8 | 거실 | 막힘 0 |
| 지하 쿠키 바퀴 `GIN_UG_GearworksGate` | 11.5 × 15.8 | 공방 | 막힘 0 |
| 지하 초콜릿 `GIN_UG_CrookedChocoCottage` | 15.8 × 18.8 | 과자 가게 | 막힘 0 |
| 지하 마녀 항아리 `GIN_UG_GloomgumFortress` | 15.8 × 16.2 | 마녀 작업실(가마솥) — 뒷문 새로 | 막힘 0 |
| 지하 마카롱 `GIN_UG_MacaronCottage` | 13.2 × 12.0 | 과자 가게 | 막힘 0 |
| 룬 노랑·빨강·분홍·파랑 `GIN_RUNE_*` | 4채 공통 21.1 × 11.8 | 제단 + 받침(Socket_·Repair_Point 1.2 m·ESC_Glow) + 촛대·크리스털 | 제단 양옆 복도 막힘 0 |

- 텍스처: 4096², UV 조각 간격 16 px(밉맵 1/8까지 번짐 없음, `*_7_mipcheck.png`). 지상 약 55 px/m · 지하 30~42 px/m · 룬 약 45 px/m(원본 정보량은 19~35 px/m라 그 이상은 흐림 — 깨짐은 없음).
- 삼각형: 몸 6.3만~7.8만 + 문틀 0.4만~0.7만 + 내부 1만~3.5만 + 문짝 1,300 × 4. 충돌: 껍데기 9천 + 가구 상자. FBX 3.3~4.6 MB.
- 사진(건물마다 앞·뒤·문 열림+크기 비교·내부 2·위에서 본 방): `scratchpad/bld/out/sheet_*.png`.

## 50.8 Unity ✅
- 전송: MCP(사용자 3번) — 프로젝트 밖 `GinStaging/`(약 250 MB, JPG). 4개 동시·Play Mode 중 자동 멈춤.
- 도구 `Assets/Editor/Gingerbread/GingerbreadBuildingSetup.cs`(메뉴 `Tools/TagOfChaos/Gingerbread/1~4`):
  1. 가져오기: `Assets/09. Environment/GingerbreadBuildings/{Ground,Underground,Rune}/<이름>/`, 겉 텍스처 최대 4096·노멀맵·ms(거칠기에서 만듦)·HQ 압축.
  2. 재질(Standard, `Materials/`)·FBX 재질 이름 연결·프리팹 `Assets/04. Prefabs/Environment/GingerbreadBuildings/<이름>.prefab`: 충돌 `COL_*` MeshCollider, 양문 `Door_Front/Back`(MapDoor Animator·Rigidbody·`InteractableDoor`, 안쪽 방향 자동, Leaf_L/R BoxCollider), 빛 `LIGHT_*` Point Light.
  3. 룬 `GIN_RuneBuilding.prefab`: `Common`(노랑의 충돌체·문·받침·빛) + `RuneVariants/Var_Rune_<색>`·`Var_Neutral`(몸·문틀·내부만).
  4. 열린 씬의 `QuadrantBuilding`마다 설치(옛 임시 조각은 꺼진 `OldPlaceholder`로, 이름 `Old_` — 되돌릴 수 있음), 문 ID = `<사분면>_Front/Back`.
- `QuadrantBuilding`(B안): `RuneVariants`가 있으면 쿠키(스파이 제외)에게는 이번 판 재료의 `Var_<ItemId>`, 스파이·괴물·쉬는 건물은 `Var_Neutral`.
- `Test_GingerbreadVillage`: 룬 건물 4채 설치·저장, NavMesh 다시 굽기(덮음 84%, 길 밖 점 0).
- 확인: 컴파일 오류·경고 0. Play Mode(오프라인 쿠키 1): 가동 Q2 파랑·Q4 노랑 건물과 그 색 받침, 쉬는 Q1·Q3 기본 건물, 콘솔 오류 0. 사진 `scratchpad/play_rune_check.png`.
- 남은 확인(사용자): 멀티(스파이·괴물 화면에서 4곳 모두 기본 건물로 보이는지), 지상·지하 건물 10채 맵 배치(프리팹만 만듦).

---

# 51. 2026-11-04 진저브레드 마을 실제 맵 — 지상·지하 두 층 배치 (단계 V0~V6)

**요청**
- 참고 그림처럼 배치한다: 가운데 술래방, 술래방 뒤 시계탑, 시계탑 밑으로 내려가면 지하층.
- 지하층 크기는 지상층의 2/3(사용자 답).
- 지상: 사분면마다 지상 건물 2 + 재료 건물 1.
- 지하: 사분면마다 지하 건물 3. 지하에는 술래방과 재료 건물이 없다(사용자 답).
- 출구 4개(12·3·6·9시)는 지하에만 둔다(사용자 답).
- 시계탑에서 지하로는 완만한 내리막 굴로 걸어 내려간다(사용자 답).
- 소품과 Ground는 알맞게 배치한다.

| 단계 | 내용 | 상태 |
|---|---|---|
| V0 | 계획(새 씬 `GingerbreadVillage` = 테스트 씬 복사 + 빌더) | ✅ |
| V1 | 지상: 바닥(걷는 판·타일)·시계탑·재료 건물 4·지상 건물 8·울타리·꾸미기 | ✅ |
| V2 | 지하: 동굴(바닥·천장·돌벽)·나선 내리막·지하 건물 12·출구 4(굴)·꾸미기·등불 | ✅ |
| V3 | 탈출 배치·환경음 상자·낙하 영역·빌드 설정·판 맵 목록 | ✅ |
| V4 | AI NavMesh(두 층) | ✅ |
| V5 | 확인: 겹침 검사, 시험, Play Mode 걷기(쿠키·괴물), 탈출 | ✅ |
| V6 | 문서·사진 | ✅ |

## 51.1 결과(2026-11-04) ✅

**도구**
- 메뉴 `Tools/TagOfChaos/Maps/Build Gingerbread Village Map Scene`(`Assets/Editor/Maps/GingerbreadVillageMapBuilder.cs`).
- 하는 일: `Test_GingerbreadVillage`를 복사해 `Assets/Scenes/Maps/GingerbreadVillage.unity`를 만들고 놀이 공간을 바꾼다. 다시 실행해도 같은 결과다(고정 난수).
- 판 맵 목록·빌드 설정을 새 씬으로 바꿨다. 테스트 씬은 빌드에서 껐고, 지우지 않고 원본 틀로 둔다.
- `SceneNames.RealMapScenes`에 `GingerbreadVillage`를 넣었다.

**지상(반지름 155 m)**
- 가운데: 술래방(테스트 맵 것 그대로).
- 12시: 시계탑(가운데 z 24 m, 정문이 술래방 쪽). 문 ID는 `GIN_ClockTower_Front`.
- 재료 건물: 룬 건물 `Building_Q1~Q4`(반지름 75 m, 정문이 가운데 쪽). 문 ID는 `Building_Qn_Front/Back`.
- 지상 건물 8: 반지름 118 m, 사분면 방향 ±25°. 지상 5종을 돌려 쓴다.
- 길: 큰길 4(체크 타일, 폭 10 m)와 둥근 산책길(반지름 45 m)이 있다. 사분면 입구 아치와 안내판도 둔다.
- 울타리: 둘레 `GIN_PillarFence`(충돌 고리, 출구 없음).
- 소품: 316개(나무·사탕·케이크 벤치·쿠키 등 지상 소품 22종). 큰길·건물과 떨어지게 놓았고, 소품끼리 4 m 넘게 띄워 괴물이 지나갈 수 있다.
- 바닥: 걷는 판은 보이지 않는 평판이고, 시계탑 계단 자리만 비웠다. 보이는 것은 1 m 타일(`GIN_FL_*` 재질)과 0.3 m 아래 아래판이다.
- 배경: 테스트 맵 크림 퍼프 나무 등 32개는 울타리 밖(172~205 m)으로 옮겼다. 땅 덩어리는 지웠다.

**지하(반지름 108 m ≈ 지상의 2/3, 바닥 −36 m)**
- 동굴:
  - 바닥은 보이지 않는 판과 타일이다(돌 벽돌, 길·광장은 보라 왕관 돌, 빛나는 금 간 돌을 섞음).
  - 천장(−0.35 m)은 시계탑 계단 자리만 비웠다.
  - 돌벽은 충돌 고리로 막고, 출구 자리만 비웠다.
- 시계탑 → 지하 연결:
  - 탑 안 계단(−3.6 m)에서 뒷벽 통로로 나가 다리를 건넌다.
  - 그다음 나선 내리막을 탄다: 폭 5 m, 기울기 18°, 가운데 돌기둥(반지름 7.5 m)을 약 1.6바퀴 돈다.
  - 동굴 바닥 −36 m에서 끝난다. 바깥 가장자리에 1.3 m 담이 있다.
- 지하 건물 12:
  - 안쪽 4채(반지름 58 m): 크고 휜 초콜릿 집과 글룸검 요새.
  - 바깥 8채(반지름 86 m, ±30°): 기어 문·마카롱·사탕 지팡이 집.
- 출구 4(12·3·6·9시, 반지름 108 m):
  - 테스트 맵 탈출구(문틀·문·받침·트리거)를 동굴 벽 틈으로 옮겼다.
  - 받침 뒤는 굴로 막았다(양옆·뒤·지붕). 틈 옆에 돌기둥을 세워 문을 돌아가지 못하게 했다.
- 소품 133개: 길가 깃발·수정, 화살표 안내판, 출구 앞 왕관 아치, 바위·뾰족 바위·폐허 벽·수레·통·상자·해골 문.
- 등불: 길·광장·나선 기둥 둘레·지하 건물 정문 앞. 수정과 아치에도 빛을 둔다.

**그 밖**
- 환경음: `AMB_Bed`는 땅 위만, `AMB_Underground`(동굴 소리)는 동굴과 시계탑 계단.
- 낙하 영역(`VoidKillZone`)을 −76 m로 내렸다.
- 점광원 179개. 고친 공용 코드: `DecoyNavMeshBaker`가 −80~65 m 높이까지 굽고, 대상 씬을 새 씬으로 바꿨다.

**확인**
- 겹침 검사(바닥에 그린 건물 사각형, 같은 층 + 나선): 0(건물 25).
- 바닥 검사(광선): 탑 계단 → 다리 → 나선 −3.6 m에서 −36 m까지 끊김 없음. 출구 4 받침까지 바닥이 있다.
- NavMesh: 덮음 98%, 길 밖 점 0. 쿠키 스폰(지상)에서 지하 출구 4·지하 건물 12까지 모두 `PathComplete`.
- 시험: `GingerbreadVillageMapTests` 4/4(새로 만듦). 함께 돌린 것은 `EscapeTests` 48/48, `AudioTests` 53/53, `ChocolateFactoryMapTests` 7/7, `DecoyAiTests` 14/14.
- Play Mode(오프라인, 실제 쿠키·괴물 프리팹을 `MapPlaytestDriver`로 걷게 함):
  - 쿠키: 시계탑 앞 → 문 열기 → 계단 → 다리 → 나선 → 동굴 바닥(25초) → 남쪽 출구. 출구를 열면 지나가서 **탈출 1**이 기록된다.
  - 괴물: 같은 길로 동굴 바닥까지 간다.
  - 콘솔 오류 0. 경고는 시험용 순간 이동 때문에 나온 `NetGuard`뿐이다.
- 사진: `scratchpad/gv_sheet.png`(지상·지하 위·옆, 시계탑, 계단, 나선, 출구), `scratchpad/gv_ground.png`(안개를 끄고 찍은 지상).

**남은 확인(사용자)**
- 멀티 판에서 확인할 것: 출구가 지하에만 있으므로 쿠키는 지하로 내려가야 탈출한다. 마녀 연출은 지상 기준이다.
- 술래방은 테스트 맵의 네모 방 그대로다. 그림의 왕좌 방 모델이 필요하면 따로 만든다.

---

# 52. 2026-11-04 진저브레드 마을 술래방 = 왕좌 방 (Blender) ✅

**요청**: 술래방을 참고 그림처럼 왕좌 방으로 Blender에서 만들고 사진을 보여준다.

| 단계 | 내용 | 상태 |
|---|---|---|
| TR1 | Blender 모델 `gin/throneroom.py` → `GIN_ThroneRoom.fbx`(1.9 MB, 67k tris)·`GIN_ThroneRoomDoor.fbx` | ✅ |
| TR2 | Unity 프리팹(메뉴 5) + 맵 빌더에서 옛 네모 술래방을 왕좌 방으로 바꿈 | ✅ |
| TR3 | 확인: 겹침·시험·Play Mode(괴물 문 통과, 쿠키 막힘) | ✅ |

**모델**
- 치수는 술래방 규칙(초콜릿 공장과 같음)을 따른다: 벽 안쪽 11.9 m · 바깥 12.55 m, 문 12·3·6·9시 폭 4 m.
- 바닥: 라일락 돌 테두리 + 보라 돌 + 빛나는 마법진(고리 2·살 8·가운데 별)이 있고, 남쪽 문에서 단상까지 보라 융단이 깔려 있다.
- 벽: 진저브레드 블록 벽(높이 3.2 m, 블록 뒤 속벽 + 분홍 크림 테두리) · 금 기둥 16 + 등불 · 보라 깃발 4.
- 문 4곳: 라일락 돌 아치 + 금 쐐기돌·보석. 문짝은 보라 쇠창살 문 `GIN_ThroneRoomDoor`다.
- 왕좌: 북쪽 단상(둥근 계단 2, 금 테) 위에 있다. 높이 약 6.8 m, 금 틀 + 보라 쿠션 + 별 장식 + 왕관·보석. 양옆에 촛대 4.

**Unity**
- `GingerbreadVillageMapBuilder.BuildThroneRoom` 구성:
  - 모델(180° 돌려 왕좌가 시계탑 쪽에서 남쪽을 봄).
  - 벽 충돌 고리(9 m)와 `MonsterDoor_0~3`(왕좌 방 문 모델).
  - 문 바닥 빛, 방 둘레 가로등 8, 방 점광원 6.
- `MonsterRoomGuard` 안쪽 반 폭 8 m(둥근 방이라 직접 지정).
- 타일은 방 원(12.25 m) 안에 깔지 않는다.
- 공용 금 재질 `M_GIN_gold`: 금속 1 → 0.35. 밤 맵에서 반사가 없어 검게 보였기 때문이다(`gin_materials.json`도 같이 고침).

**고친 버그 — `MonsterRoomDoor`**
- 예전 방식: 괴물 본인 화면에서 `Physics.IgnoreCollision`으로 문과 괴물 몸의 충돌만 껐다.
- 문제: Play Mode에서 괴물이 문에 막히는 일이 있었다. 괴물 몸은 연속 충돌 검사(ContinuousDynamic)다.
- 지금 방식: 괴물 본인 화면에서 열린 문의 **충돌체를 끈다**. 각 화면은 자기 캐릭터만 물리로 움직이므로, 다른 사람의 쿠키는 자기 화면에서 그대로 막힌다. 모든 맵의 술래방 문에 적용된다.

**확인**
- 맵 다시 만들기: 겹침 0(건물 26), 탈출 배치 그대로, NavMesh 다시 굽기.
- 시험: `GingerbreadVillageMapTests` 4/4, `EscapeTests` 48/48, `Request1009Tests` 11/11, `ChocolateFactoryMapTests` 7/7.
- Play Mode:
  - 괴물이 방 가운데에서 동쪽 문과 북쪽 문(왕좌를 돌아서)으로 나갔다. 연속 충돌 검사는 켠 채였다.
  - 쿠키는 동쪽 문 밖(13.2 m)에서 막혔다(옛 코드로 확인).
  - 콘솔 오류 0.
  - 시험 드라이버는 걷기 동안 `MonsterController`를 꺼서 괴물이 캐릭터 목록에서 빠진다. 그래서 시험할 때만 다시 등록했다.
- 사진: `scratchpad/throne_v2.png`(Blender), `scratchpad/throne_unity.png`(Unity).

---

# 53. 2026-11-04 시계탑 자리 옮김 — 술래방 뒤(12시) → 11시·5시 2곳 ✅

**요청**: 지하로 내려가는 시계탑을 술래방 뒤가 아니라 맵 11시·5시 쪽에 알맞게 둔다.

**바꾼 것**(`GingerbreadVillageMapBuilder`)
- 시계탑 2: `GIN_ClockTower_11`은 120°, `GIN_ClockTower_05`는 300°이고 둘 다 반지름 70 m에서 정문이 맵 가운데를 본다. 문 ID는 `<이름>_Front`.
- 탑마다 뒷벽 통로 → 다리 → 나선 내리막(`Underground/Helix_0`·`Helix_1`)이 있다. 나선 중심은 반지름 87.6 m, 동굴 벽(108 m) 안쪽이다.
- 바닥 구멍:
  - 지상 걷는 판·아래판·동굴 천장은 탑마다 축에 맞춘 20 m 정사각 구멍을 둔다.
  - 그 안은 탑 방향으로 돈 계단 구멍까지 띠 판(`RingFill`)이 채운다.
  - 여러 구멍을 비우는 판은 `SquareWithHoles`가 만든다.
- 재료 건물 Q1·Q4: 시계탑을 비켜 150°·330°(+15°)에 둔다.
- 지하 Q1·Q4: 안쪽 52 m + 88 m(사분면 +7°) + 86 m(+30°)로 놓아 나선을 피한다. 큰 글룸검 요새는 Q2·Q3로 옮겼다.
- 환경음: 동굴 소리 상자에 탑 계단 2곳을 넣었다.

**확인**
- 겹침 0(건물 27, 같은 층·나선).
- 바닥 광선: 두 탑 모두 계단 → 다리 → 나선 −36 m까지 끊김 없음.
- NavMesh: 덮음 98%. 쿠키 스폰 Q1·Q4에서 지하 출구 4곳까지 모두 `PathComplete`.
- 시험: `GingerbreadVillageMapTests` 4/4.
- Play Mode: 쿠키가 11시 탑 앞 → 문 열기 → 계단 → 나선 → 지하 바닥(−35.4 m, 24초)까지 갔다. 콘솔 오류 0.
- 사진: `scratchpad/gv_towers.png`.

---

# 54. 2026-11-04 숨는 큰 건물 6채 + 문 Z-Fighting·재료 건물 나갈 때 걸림·빛기둥 고침

**요청**
- 받은 Meshy FBX 6채는 꾸밈이면서 쿠키가 숨을 수 있는 큰 건물이다. 괴물과 쿠키가 앞뒤 문으로 드나들 수 있어야 한다. 앞뒤로 나갈 수 없는 건물에는 뒷문을 낸다.
- 건물 분위기에 맞는 내부를 Blender로 만들고 텍스처까지 입힌다. Unity 해상도에서 텍스처가 깨지지 않는지 확인하고, 깨지면 다시 만든다.
- 앞·뒤·내부 사진을 보여준다.
- 맵 배치는 사진을 보여준 뒤 사용자가 "배치하라"고 할 때만 한다.
- 버그 3건:
  - (a) 재료 건물이 아닌 건물에서 문을 열면 Z-Fighting이 생긴다.
  - (b) 재료 건물에서 밖으로 나갈 때 무언가에 걸려 점프하지 않으면 못 나간다.
  - (c) 재료를 넣으면 빛기둥이 건물 안에서만 보인다.
  - 새로 만드는 건물에도 같은 문제가 있는지 보면서 만든다.
- 질문 "100 MB를 넘겨도 되나?"
  - Unity 자체에는 크기 제한이 없다.
  - GitHub 한 파일 제한은 100 MB다.
  - 이번 FBX는 4.1~4.7 MB다.

| 단계 | 내용 | 상태 |
|---|---|---|
| HD0 | 6채를 Blender 파이프라인(`s1_exterior`~`s4_verify`)에 넣는다. 모두 18배·앞뒤 문 가운데·80k 삼각형 | ✅ |
| HD1 | 내부 방(`s2_interior`): 깊이가 6 m보다 얕은 방은 홀 모드로 다시 잡는다(풍차 3.8 m → 12.2 m) | ✅ |
| HD2 | 사진 6장 묶음·텍스처 밉 확인(경계 점수 원본 대비 같거나 나음) | ✅ |
| HD3 | Unity 올리기 → `ImportStaged`·`BuildPrefabs` → `GIN_HD_*` 프리팹 6(그룹 `Hide`) | ✅ |
| HD4 | 프리팹 문 통과·Z-Fighting 확인 | ✅ |
| HD5 | 맵 배치(`GingerbreadVillageMapBuilder.PlaceHideBuildings`) — 사용자 승인 뒤 | ✅ (§54.4) |
| BF1 | (b) 문 터널 안에 남은 `COL_*_Shell` 조각 삼각형 지우기(`CleanShell`) | ✅ |
| BF2 | (a) 문틀이 몸체와 같은 면에 겹침 → 문틀 꼭짓점 5 cm 안쪽(`InsetFrame`). 열린 문짝이 터널 벽과 겹침 → 경첩 0.18 m 안쪽·폭 줄임 | ✅ |
| BF3 | (c) 재료 건물 지붕 위 빛기둥 `RoofBeam`(110 m, 속 2.2 m·겉 7 m) | ✅ |

## 54.1 숨는 건물 6채(Blender) ✅

| 이름 | 테마 | 방(m) | FBX | 밉 점수 원본 → 새로 |
|---|---|---|---|---|
| `GIN_HD_CandyMughouse` | 초코 | 12.0 × 12.0 | 4.1 MB | 0.23 → 0.20 |
| `GIN_HD_GingerbreadWindmill` | 방앗간 | 13.0 × 12.2 | 4.1 MB | 0.26 → 0.25 |
| `GIN_HD_HauntedGingerHouse` | 지하 집 | 12.0 × 11.2 | 4.5 MB | 0.27 → 0.27 |
| `GIN_HD_HauntedWindmill` | 지하 작업장 | 12.2 × 12.8 | 4.7 MB | 0.10 → 0.12 |
| `GIN_HD_WitchTeapot` | 마녀 | 10.8 × 13.8 | 4.1 MB | 0.18 → 0.16 |
| `GIN_HD_HolidayHideaway` | 집 | 11.2 × 11.0 | 4.4 MB | 0.61 → 0.63 |

- 모두 앞뒤 6.6 × 7.6 m 양문이고, 높이는 8.6 m다. 받은 모델에 뒷문이 없어서 6채 모두 뒷문을 냈다.
- 밉 점수는 밉 0·2·3 단계에서 UV 경계 얼룩을 잰 값이다. 낮을수록 좋다. 원본보다 크게 나빠진 곳은 없다.
- 사진: `scratchpad/hd6.png`, `scratchpad/bld/out/*_sheet.png`.
- 배치 자리 안(승인 대기):
  - 지상 4채: 반지름 128 m, 사분면 가운데.
  - `GIN_HD_HolidayHideaway`: 12시(90°).
  - `GIN_HD_WitchTeapot`: 지하 가운데.

## 54.2 버그 고침 ✅
- (b) 걸림:
  - 원인: 줄인 껍데기 충돌체 `COL_*_Shell`이 문 터널 안에 얇은 조각을 남겼다. 광선은 빠져나가는데 캡슐이 걸렸다.
  - 고침: `GingerbreadBuildingSetup.FixDoorways` → `CleanShell`이 문 터널 안(문 기준 |x| < 3.18, |z| < 3.5, 바닥 0.3 m 위·아치 아래)에 무게중심이 있는 삼각형을 지운다.
  - 건물마다 3~22개를 지웠다. 메시는 `Generated/Doorways/`에 있다.
- (a) Z-Fighting:
  - `InsetFrame`: 문틀(`<이름>_Frame`)에서 문설주 면·아치 반지름 0.12 m 안에 있는 꼭짓점을 열린 쪽으로 5 cm 옮긴다(건물마다 1,680개).
  - `MakeDoorPair`: 문짝을 경첩 쪽으로 0.18 m 안쪽에 두고, 그만큼 폭을 줄였다(`k = (half − 0.18) / half`).
- (c) 빛기둥:
  - `BuildRunePrefab` 끝에 `AddRoofBeam`을 넣었다. 빛기둥은 `ESC_Glow` 아래 `RoofBeam`이다. 건물 꼭대기 −1 m에서 위로 110 m 금색 기둥 2겹(`GIN_RuneBeamCore`·`GIN_RuneBeamHaze`)이다.
  - 재료를 넣으면 기존 `ESC_Glow`와 함께 켜진다.
- 확인:
  - Play Mode에서 24채 48문을 모두 쿠키로 안 → 밖으로 통과했다. 지하 캔디케인 뒷문 2개는 시험 드라이버 한계로 직접 밀어서 확인했다.
  - 빛기둥이 밖에서 보인다(`scratchpad/fix_check.png`).
  - 열린 문 렌더에 Z-Fighting이 없다(`scratchpad/zf_after2.png`).
  - NavMesh를 다시 구웠다(98%).
  - `GingerbreadVillageMapTests` 4/4.

## 54.3 Unity 프리팹 ✅
- 6채를 모두 올렸다(파일 30개, 60 MB).
- 프리팹 위치: `Assets/04. Prefabs/Environment/GingerbreadBuildings/GIN_HD_*.prefab`. 모델·텍스처 위치: `Assets/09. Environment/GingerbreadBuildings/Hide/`.
- 건물마다 문 2개(앞·뒤 `InteractableDoor`), 메시 충돌체 2개, 방 조명 1~3개가 있다.
- 크기는 약 20~25 × 35 m(가로 × 높이)다.
- `FixDoorways`가 지운 충돌 삼각형은 머그하우스 4개, 유령 풍차 4개, 하이드어웨이 1개, 나머지 3채 0개다. 문틀 꼭짓점은 건물마다 1,680개를 옮겼다.
- 확인:
  - 광선 검사: 12문 모두 바닥 0.15 m 위로는 막힘이 없다. 문 밖 약 2 m 지점의 10 cm 이하 턱은 캐릭터가 넘는다.
  - 캡슐 검사(반지름 0.45·0.9 m, 안→밖·밖→안): 12문 모두 통과했다. 재료 건물도 다시 통과했다.
  - 열린 문 렌더에 Z-Fighting이 없다(`scratchpad/zf_hd.png`). 닫힌 문에 틈이 없다(`scratchpad/zf_closed.png`).
  - 앞·뒤 사진: `scratchpad/unity_hd6.png`.
  - 콘솔 오류 0. `GingerbreadVillageMapTests` 4/4.
- 맵 배치(HD5)는 §54.4에 적었다.


## 54.4 맵 배치 ✅ (HD5, 사용자 승인 "배치해줘 알맞게" → "사분면마다 3개씩" → "지하는 2개씩, 지하 공간을 늘려서")
- 기존 배치는 그대로 두고 숨는 건물 20채를 더했다. 사분면마다 지상 3 · 지하 2다.
  - 지상: 밝은 3종(캔디 머그하우스·진저브레드 풍차·홀리데이 하이드어웨이)을 사분면마다 1채씩. 바깥 둘레(반지름 136~139 m)에 2채, 홀리데이 하이드어웨이는 Q2·Q3에서 재료 건물 옆(반지름 87~88 m)에 둔다.
  - 지하: 어두운 3종(유령 진저 하우스·유령 풍차·마녀 찻주전자)을 돌려 쓴다. 반지름 117~118 m의 넓힌 바깥 둘레에 둔다.
- 지하 동굴: 반지름 108 → 134 m(`UgRadius`). 기존 지하 건물 12채·나선 2·출구 4는 그대로이고, 출구는 새 벽(134 m)으로 나간다. 108 m에서는 건물·나선·출구 굴 때문에 사분면당 1채도 들어가지 않았다.
- 자리 찾기: `scratchpad/lay/lay.py`(OBB, 옆 1 m·문 앞뒤 4 m 여유, 큰길·사분면 길·시계탑·나선·출구 앞을 피함). 표는 `GingerbreadVillageMapBuilder.HideGround`·`HideUnderground`.
- 길 판정 수정(`NavPath.Reaches`, 새 파일 `Assets/02. Scripts/Escape/DecoyAI/NavPath.cs`):
  - 넓힌 지하 끝까지의 긴 길(지상 → 시계탑 나선 → 지하 동쪽 출구)은 `NavMesh.CalculatePath` 한 번의 탐색 한도를 넘어 `PathPartial`이 됐다. 각 구간(지상 → 지하 가운데, 지하 가운데 → 출구)은 `PathComplete`다.
  - 이제 부분 길의 끝에서 이어 찾는다(4번까지, 더 못 가면 끊김).
  - `EscapeManager.IsWalkableFromSpawn`과 맵 시험이 이것을 쓴다.
- 확인:
  - 맵 빌드: 숨는 건물 20, 겹침 0(건물 47).
  - NavMesh: 덮음 98 %, 숨을 곳 100, NavMesh 밖 0.
  - 시험: `GingerbreadVillageMapTests` 4/4(지상 숨는 건물 12·지하 8·동굴 안 확인 추가), `DecoyAiTests` 14/14. 콘솔 오류·경고 0.
  - Play Mode: 숨는 건물 40문 중 39문에서 쿠키가 안 → 밖으로 나갔다.
    - Q1 홀리데이 하이드어웨이 뒷문만 쿠키가 처음 자리에서 움직이지 않았다(직접 밀어도 그대로였고, 그 직후 Play Mode가 끝났다).
    - 같은 문을 맵 씬 충돌체로 캡슐 검사하면 막힘이 없다. 같은 프리팹 Q2~Q4 뒷문은 Play Mode에서 통과했다.
- 사진: `scratchpad/gvh/m1.png`(지상 위), `gvh/m2.png`(지하 위), `gvh/views.png`.

---

# 55. 2026-11-04 문 겹침 — 원본 아치와 새 문틀이 겹쳐 보임 + 통로 벽이 허공에 튀어나옴

**요청**
- 숨는 건물 사진의 동그라미 친 앞문에서 원래 FBX의 문과 새로 만든 문이 겹쳐 보인다.
- 만든 다른 건물 대부분에도 같은 현상이 있는 것 같으니 확인해 달라.

**원인**(20채 원본 앞·뒤 면 깊이 지도로 확인 — `scratchpad/mdoor_F.png`·`mdoor_r.png`)
1. 받은 Meshy 모델은 몸 메시 하나에 아치 문 자리(테두리 + 움푹한 홈)가 새겨져 있다. 문짝 오브젝트는 없다.
2. 새 문(6.6 × 7.6 m)을 뚫고 그 둘레에 아치 블록·문설주 블록(`<이름>_Frame`)을 붙였다. 그래서 원본 아치 바로 안쪽에 아치가 하나 더 생겼다.
   - 숨는 건물 6·지하 5·재료 4는 원본 문 자리가 새 문과 크기가 비슷하다.
   - 지상 건물 일부는 원본 문이 3~4 m로 작지만, 원본 아치 테두리는 더 크다.
3. 홀 모드(`line_mode`)와 채움 상자(`FILL_tf/tb`)가 만든 통로 벽·바닥이 원본 홈 안 허공까지 이어졌다. 그래서 몸 밖으로 평평한 판이 튀어나와 보였다.

| 단계 | 내용 | 상태 |
|---|---|---|
| DF0 | 20채 원본 문 자리 측정(앞·뒤 깊이 지도, 영역 키우기) | ✅ |
| DF1 | Unity `FixDoorways` → `StripFrame`: 원본 아치가 있는 문은 새 문틀 삼각형(문 기준 옆 5.4 m·앞뒤 3 m·바닥 0.2 m 위)을 지운다. 문턱 돌판은 남긴다 | ✅ |
| DF2 | Blender `s2_interior.prune_air`: 통로 면을 0.35 m(앞뒤)·0.5 m(높이)로 자른다. 면 뒤 0.15·0.4 m가 원본 몸 속이 아니면 지운다. 통로 바닥은 위로 원본 몸이 없으면(문 앞·홈 안) 지운다 | ✅ |
| DF2b | `darken_reveal`: 원본 아치 문에서 문짝 앞 통로 옆벽·천장과 앞을 향한 판(방 앞벽 겉면·채움 상자 앞면)을 `dark_void`로 칠한다. 원본 문 자리의 어두운 홈처럼 보이고, 밝은 판이 두 번째 문틀처럼 보이지 않는다 | ✅ |
| DF3 | 20채 s2 다시 → FBX만 다시 내보내기(`s3x.py`, 텍스처 그대로) → 올리기 | ✅ |
| DF4 | Unity 프리팹 다시 → 문 근접 사진·통과 검사·NavMesh·시험 | ✅ |

**새 문틀을 빼는 문**(원본 아치가 문틀이 된다)
- 앞문: 숨는 건물 6, 재료 4, 지하 5, 지상 캔디케인·캔디톱니·초코 코티지.
- 뒷문: 재료 4, 지하 캔디케인·크룩드초코·기어웍스·마카롱, 지상 캔디톱니.

**새 문틀을 남기는 문**
- 방앗간·해골 가마솥 앞문: 원본 문 둘레에 아치가 없다. 빼 보면 자른 자리가 들쭉날쭉하다.
- 원본에 문이 없던 뒷문: 빼 보면 평평한 판만 남는다.

## 55.1 결과 ✅
- `StripFrame`이 27개 문에서 새 문틀 삼각형을 지웠다(문마다 1,800개, 캔디케인 지팡이가 있는 문은 2,640개). `prune_air`는 건물마다 17~2,743개, `darken_reveal`은 2~653개 면을 처리했다.
- 통과 검사: 17채(재료 건물은 공용 프리팹 1개) 34문을 캡슐(쿠키 0.45 m·괴물 0.9 m)로 안→밖·밖→안 모두 통과했다.
- 사진:
  - 고치기 전: `scratchpad/dc_sheet.png`, `zf_hd.png`.
  - 1차(문틀만 뺌): `scratchpad/after_hd.png`·`after_ug.png`·`after_bld.png`.
  - 어둡게 칠한 시험: `scratchpad/rdoor_dark.png`.
- 그대로 둔 것: 좁은 방 규칙(통로 4 m)으로 6채의 방 안 괴물 폭 가장자리(±2.9 m)에 가구가 걸린다. 이전에도 있던 규칙이다.

## 55.2 2026-11-04 후속: 재료 건물 검은 판·바깥으로 열린 문짝이 튀어나옴
- 사용자 사진(재료 건물 안·밖, 크룩드초코 앞문 `Door_FL`):
  - 앞을 향한 판을 `dark_void`로 칠했더니, 게임 조명에서 검고 위가 평평한 상자처럼 보였다(재료 건물이 가장 심함).
  - 안에서 열어 바깥으로 젖힌 3.3 m 문짝이 원본 아치·기둥 앞으로 튀어나왔다. 문에서 방까지 통로가 0.5~2.5 m로 짧다.
- Unity에서 고침(`GingerbreadBuildingSetup.InwardOnly`): 건물 문 34개를 안쪽(방 쪽)으로만 열게 했다. `InteractableDoor.outwardParameter`를 비우면 바깥 열림 파라미터가 없는 것으로 보고 항상 안쪽으로 연다. 런타임 코드는 그대로다.
  - 문짝을 통로 안으로 밀어 넣는 방법도 시험했지만 통로가 짧아 대부분 0.2~3 m밖에 못 넣었고, 문짝 앞 통로 면이 드러나 되돌렸다.
- 확인:
  - Play Mode: 모든 건물 문 88개(지상·지하·재료·숨는 건물, 앞·뒤)를 닫아 두고, 쿠키가 안에서 열고 나갔다. 85개는 시험 드라이버로 통과했고, 3개(지하 캔디케인 뒷문 2·Q1 홀리데이 하이드어웨이 뒷문)는 드라이버 한계라 조정자를 끄고 직접 밀어 7.5 m 밖까지 나갔다.
  - 맵 씬 안쪽 열림 사진: `scratchpad/sv_open.png`.
  - 시험: `GingerbreadVillageMapTests` 4/4, `DecoyAiTests` 14/14. 콘솔 오류 0.
- 검은 판(남음): Blender `texture_reveal`이 문짝 앞 통로 면과 앞을 향한 판에 가장 가까운 원본 벽의 UV와 겉 재질을 입힌다(시험 사진 `scratchpad/rdoor_tex.png`). FBX 20개를 다시 올려야 한다 → §55.3에서 올렸다 ✅.

## 55.3 2026-11-05 후속: 닫힌 문짝이 벽 밖으로 튀어나옴 + 재료 건물 검은 판 ✅
- 사용자 보고(장면 사진 2장): 닫힌 문짝이 건물 벽면보다 앞으로 나와 있다. 문짝 자리가 앞면 중앙값 + 0.55 m라, 둥근 벽이나 문 둘레가 들어간 건물에서 평평한 6.6 m 문짝 가장자리가 벽 밖으로 나왔다.
- Blender `s2_interior.leaf_line`: 원본 아치 문은 문짝 앞면 평면에서 문 둘레 바로 바깥(0.35 m) 점의 90 % 이상이 원본 몸 속이 되는 첫 깊이에 문짝을 둔다(방 앞 0.4 m까지).
  - 20채 중 대부분 1~5.5 m 안으로 들어갔다. 지상 캔디톱니·초코·방앗간·해골 가마솥은 그대로다.
  - 새 문틀 문(방앗간·해골 앞문, 원본에 문이 없던 뒷문)은 그대로다.
- `texture_reveal`: 문짝 앞 통로 면과 앞을 향한 판에 가장 가까운 원본 벽의 UV와 겉 재질을 입힌다(`dark_void` 대신). 0.25 m 조각마다 꼭짓점별 가까운 원본 점의 UV를 쓰고, UV 섬 경계에서는 면 가운데 삼각형 하나를 쓴다.
- Unity `GingerbreadBuildingSetup`: 문짝이 깊어진 만큼 `StripFrame`·`CleanShell` 범위를 문 바깥 9 m로 넓혔다(`OutSign`). 문은 안쪽으로만 연다(`InwardOnly`, §55.2).
- 확인:
  - Unity 프리팹 17종 앞·뒷문을 정면·양옆에서 찍었다(`scratchpad/unity_doors_1.png`·`_2.png`, Blender 20채 `all_doors_1/2.png`).
  - 캡슐 통과 34문 모두 통과했다(문 바깥 10 m부터, 재료 건물은 방 가운데 제단만 걸림).
  - NavMesh 98 %·숨을 곳 100.
  - 맵 조건(건물 수·출구 4곳 `NavPath` 도달)은 직접 확인했다. 테스트 실행기는 "tests_running"으로 멈춰 있어 돌리지 못했다.
  - Play Mode 88문: 87문은 드라이버로, Q1 홀리데이 하이드어웨이 뒷문은 직접 밀어 7.5 m 밖까지 통과했다.
- 남은 것: 문 앞 분홍 문턱·길 판(14 cm)이 옆으로 조금 보인다. 재료 건물 앞문 위 단면 텍스처가 정면에서 약간 모자이크로 보인다.

## 55.4 2026-11-05 후속: 문턱·길 판·재료 건물 모자이크·새 문틀 문도 벽 속으로 ✅
- 사용자 요청("두 개 다 고쳐줘"): 문 앞 분홍 문턱·길 판이 옆으로 보이는 것과, 재료 건물 앞문 위 단면이 모자이크로 보이는 것.
- Blender `s2_interior`:
  - 새 문틀 문(방앗간·해골 앞문, 원본에 문이 없던 뒷문)도 `leaf_line`(바깥 1.3 m 고리, 앞 0.95 m)으로 문틀과 문짝을 함께 벽 속에 넣었다.
  - 원본 아치 문은 넓은 문턱(`frFsill`/`frBsill`)과 길 판(LINE_PATH)을 뺐다. 대신 문짝 아래에 좁은 안쪽 문턱(`sill_in`, 문 폭 − 0.1 m)만 둔다. 새 문틀 문턱은 문 폭 + 2 m로 줄였다.
  - `texture_reveal`: 조각을 연결된 덩어리로 묶었다. 덩어리마다 가장 가까운 원본 점의 UV에 평면 투영(K = 0.0025)을 더해 한 장처럼 이어 붙인다. 모자이크가 사라졌다.
- 전송: 업로드가 502로 자주 끊겨, FBX 20개·에디터 스크립트를 `GingerbreadBuildings_Fix55.zip`(81 MB)으로 만들었다. 사용자가 `F:\3DTagOfChaos\GingerbreadVillage\GingerbreadBuildings_Fix55`에 풀었고, 프로젝트 `GinStaging/Buildings`로 복사해 다시 가져왔다.
- Unity `GingerbreadBuildingSetup.FixDoorways`:
  - `StripFrame`: 원본 아치 문은 |x| < 5.4 m, 문 바깥 −3~9 m의 새 문틀을 문턱까지 모두 지운다(홀리데이 흰 바닥 판이 이것).
  - `SillLikeFrame`: 새 문틀 문은 분홍 `stone_lilac` 슬롯을 문틀에서 가장 많이 쓰인 재질로 바꾼다.
  - `StripPassageFloor`: 몸 메시의 `M_GIN_` 안쪽 재질(Exterior 제외)에서 문 앞 통로 바닥(|n.y| > 0.7, y < 0.35, 문 바깥 0.2~12 m)을 지운다. 사본은 `*_Floorless`로 저장한다.
- 확인:
  - 프리팹 17종 6방향 사진: 튀어나옴·흰 판 없음(`scratchpad/unity_doors_1.png`·`_2.png`).
  - 캡슐 통과 34문 모두 통과(문 바깥 10 m부터).
  - NavMesh 다시 구움: 98 %·숨을 곳 100·메시 밖 점 0.
  - 맵 조건: 지상 건물 8·지하 12·시계탑 2·숨는 건물 지상 12·지하 8, 출구 4곳(r 134) 모두 `NavPath`로 도달.
  - Play Mode 88문(닫힌 문, 안에서 열고 나감): 87문 드라이버로 통과. Q1 홀리데이 하이드어웨이 뒷문은 드라이버 한계로, 조정자를 끄고 문을 연 뒤 직접 밀어 문선 밖 8.7 m까지 나갔다.
  - EditMode: `GingerbreadVillageMapTests` 4/4, `DecoyAiTests` 14/14. 콘솔 오류 0(경고는 MCP 재연결 2·시험이 일부러 내는 `DecoyBrain` 1).
- 남은 것(작음): 해골 가마솥 앞문 단면이 원본 리본 색(붉은빛)을 받는다. 일부 문 아래쪽에 작은 어두운 틈이 보인다.

## 56 2026-11-05 문제: 안에서 열어도 밖에서 연 것처럼 문짝이 안쪽(내 쪽)으로 열림 ✅
### 56.1 원인 확인
- 사용자 사진 2장(지하 건물 방 안, 닫힘 → E → 열림): 문짝 두 장이 방 안쪽, 곧 누른 쿠키 쪽으로 젖혀진다. 밖에서 열 때와 같은 방향이다.
- `InteractableDoor` 규칙(파일 머리 주석): 여는 방향은 누른 캐릭터의 반대쪽이다. 밖에서 누르면 `OpenInward`, 안에서 누르면 `OpenOutward`. 단 `hasOutwardParameter`가 참일 때만 바깥으로 연다(`Interact` 119행, AI `OpenByAuthority` 128행도 같다).
- §55.2 `GingerbreadBuildingSetup.InwardOnly`가 건물 문 34종(맵 88문)의 `outwardParameter`를 비웠다. 그래서 `hasOutwardParameter`가 거짓이 되어 안·밖 어디서 눌러도 `OpenInward`다. **이번 현상은 이 설정 때문이다.**
- 예전 버그(§41.x, 2026-10): 45° 돌린 건물에서 문짝 두께 방향을 월드 범위로 재서 안·밖을 거꾸로 알았다. 그래서 캐릭터 쪽으로 열려 막혔다. 상자 자기 축으로 재도록 고쳐 지금 코드에 남아 있다(`ComputeGeometry`). 겉모습은 같지만 원인은 다르다.
- 같이 생기는 문제:
  - 안에서 열면 문짝(kinematic BoxCollider)이 쿠키 쪽으로 돌아 쿠키를 밀거나 막을 수 있다.
  - AI도 안에서 안쪽으로 연다.
- §55.2에서 안쪽 열기로 바꾼 이유: 바깥으로 90° 연 3.3 m 문짝이 원본 아치·기둥을 뚫고 건물 앞으로 튀어나왔다. 당시에는 문짝이 앞면 0.55 m 안에 있었다.
- §55.3·§55.4에서 문짝을 벽 속 0.55~5.45 m로 넣었으므로 상황이 바뀌었다. 문짝 깊이(Blender 기록): 룬 4채 3.6~5.4 m, 지하 캔디케인 2.6~2.8 m, 지하 글룸검 앞 4.5 m, 다수 0.55~2.7 m. 깊이가 3.3 m를 넘는 문은 바깥으로 열어도 통로 안에 들어갈 수 있다.

### 56.2 목표
- 다시 "누른 사람 반대쪽으로 열기"(안 → 바깥, 밖 → 안쪽). 사람과 AI 모두.
- 바깥으로 연 문짝이 원본 벽·아치·기둥을 뚫지 않고, 보기 싫게 튀어나오지 않는다.
- 쿠키·괴물(0.9 m)이 열린 문 사이를 지나간다. 88문 Play Mode 통과.

### 56.3 단계
| 단계 | 내용 | 확인 |
|---|---|---|
| DR0 | 현재 상태 재기(Play Mode 아닐 때): 프리팹 34문의 `outwardParameter`·`hasOutwardParameter`, Play Mode에서 안에서 E → 상태가 `OpenInward`임을 로그로 확인 | 34문 표 |
| DR1 | 바깥 열림 자리 재기(에디터 도구 `GingerbreadBuildingSetup.MeasureOutwardSwing`): 문마다 Leaf_L·R를 바깥으로 θ = 90°, 85°, …, 60° 돌린 상자를 건물 메시(Shell·Body·Frame 원본 메시, 문짝 자신 제외)와 겹침 검사(`Physics.ComputePenetration`, 임시 MeshCollider). 각 문의 "깨끗한 가장 큰 각도"와 앞면 밖으로 나오는 길이 기록 | 34문 표 + 문마다 위에서 본 사진 |
| DR2 | 문마다 방법 고르기(규칙): ① 90° 깨끗 → 그대로 바깥 열기. ② 70° 이상에서 깨끗 → 그 각도로 바깥 열기(괴물 0.9 m 통과 폭 확인). ③ 둘 다 안 됨 → Blender에서 그 문의 통로를 넓히거나 문짝을 더 깊이(≥ 3.4 m) 넣기. 안 되면 접이식 두 칸 문짝(1.65 m × 2) | 표에 문마다 ①/②/③ |
| DR3 | 코드: `InteractableDoor`에 `outwardOpenAngle`(기본 90°)을 더한다. 바깥 열기 각도를 문마다 정할 수 있게 `MapDoor.controller`의 `OpenOut` 클립을 각도별 `AnimatorOverrideController`(에디터 도구가 `Generated/DoorClips/OpenOut_<각도>.anim` 생성)로 바꾼다. 런타임 규칙(누른 사람 반대쪽)은 그대로 | 컴파일 0, EditMode 문 시험 추가: 안에서 누르면 OpenOutward, 밖에서 OpenInward(45° 돌린 건물 포함) |
| DR4 | `InwardOnly` 대신 `ApplyDoorSwing`: ①·② 문은 `outwardParameter = "OpenOutward"` + 각도별 컨트롤러, ③ 문은 DR5 전까지 임시로 안쪽만(지금과 같음). 맵 빌더 재실행 없이 프리팹만 갱신(맵은 프리팹 인스턴스) | 프리팹 17종 |
| DR5 | ③ 문만 Blender `s2_interior` 수정 → 해당 FBX만 다시 내보내기(압축 파일로 전달) → Unity 가져오기·`FixDoorways` | 해당 건물 6방향 사진 |
| DR6 | 확인: 34문 바깥 열림 사진(위·옆·정면, 열린 상태)을 사용자에게 보여 줌 → 승인 뒤 적용. 캡슐 통과(열린 상태, 안→밖·밖→안), NavMesh 다시 굽기(문짝은 NavMesh에서 빠짐 — 바뀌는 것 없음 확인), Play Mode 88문: 닫힌 문을 **안에서** 열어 `OpenOutward` + 밖 6 m 도착, **밖에서** 열어 `OpenInward` + 방 안 도착, AI 문 열기 1회, 콘솔 오류 0 | 88 × 2 방향 |
| DR7 | 문서 §56 결과·README 줄 갱신 | |

### 56.4 위험·결정할 것
- 바깥으로 연 문짝은 건물 앞 길을 일부 막는다(문짝 깊이가 3.3 m보다 얕은 문). 각도를 줄이면 덜 막지만 통로 폭이 줄어든다 → DR1 표로 문마다 판단.
- 열린 문 방향이 섞이면(누가 안에서 열고 다른 사람이 밖에서 닫음) 지금처럼 방장이 상태를 확정하므로 네트워크 문제는 없다.
- 사용자 결정: ③ 문을 Blender로 고칠지, 그 문은 안쪽 열기로 둘지.

### 56.5 결과 ✅ (2026-11-05)
- 사용자 결정: 바깥으로 연 문짝이 건물 앞 길을 조금 막아도 된다. 쿠키와 괴물이 지나갈 수만 있으면 된다. 그래서 DR2~DR5(문마다 각도 줄이기·Blender로 통로 넓히기)는 하지 않고, 34문 모두 90°로 바깥 열기를 되살렸다.
- DR0: 프리팹 34문 모두 `outwardParameter = ''`(§55.2 `InwardOnly`)였다. 원인을 확인했다.
- DR1: 바깥 90° 열림 사진 34문(`scratchpad/sw_sheet_1~4.png`). 문짝은 건물 앞으로 0~2.4 m 나온다. 겹침 검사로는 문틀 옆면·바닥에 0.05~0.25 m 닿는 정도이고, 안쪽 열림도 같은 수준이다.
- 코드: `GingerbreadBuildingSetup.InwardOnly` → `OpenAwayFromPresser`(`outwardParameter = "OpenOutward"`). 다시 만들지 않고 프리팹만 고치는 메뉴 `Tools/TagOfChaos/Gingerbread/Doors Open Away From Presser`를 더했다. 런타임 `InteractableDoor`는 그대로다(누른 사람 반대쪽).
- 적용: 프리팹 17종 34문, 맵 씬 90문(시계탑 2 포함)이 모두 `OpenOutward`다. 씬 덮어쓰기는 0이다.
- 시험:
  - 새 EditMode `GingerbreadVillageMapTests.BuildingDoors_OpenAwayFromPresser`: 88문에 바깥 열림 파라미터가 있고, 건물 안 3 m 점은 "안", 밖 3 m 점은 "밖"으로 판정된다(돌려 놓은 건물 포함). 맵 시험 5/5, `DecoyAiTests` 14/14.
  - 괴물 캡슐(반지름 0.9 m): 88문을 바깥 열림·안쪽 열림 두 경우 모두 밖 10 m → 안 5.5 m로 쓸었다. 문 사이에서 막힌 곳은 없다. 룬 건물 방 가운데 제단(안 3.7 m)만 걸렸는데, 원래 있던 것이다.
  - Play Mode 안→밖 88문: 모두 `OpenOutward`. 85문은 드라이버로 통과했고, 3문(Q1 홀리데이 뒷문·지하 캔디케인 뒷문 2)은 직접 밀어 문선 밖 8.8~9.7 m까지 나갔다.
  - Play Mode 밖→안 88문: 모두 `OpenInward`. 83문은 드라이버로 통과했고, 5문(방앗간 Q1 뒷문·초코 Q4 앞문·홀리데이 Q1 앞문·지하 캔디케인 뒷문 2)은 직접 밀어 방 안 7.1~7.4 m까지 들어갔다.
  - 콘솔 오류 0(경고는 시험이 일부러 내는 `DecoyBrain` 1).
  - 사진: `scratchpad/door_dir_56.png`(닫힘 / 안에서 엶 → 바깥 / 밖에서 엶 → 안 / 안에서 연 문을 밖에서 봄).

## 57 2026-11-05 버그: 진저브레드 지하 (0, −36, −4)에 가면 술래방에 들어간 것으로 보고 지상으로 옮김 ✅
- 원인: 술래방 판정 두 곳이 수평(x·z)만 보고 높이를 보지 않았다. 진저브레드 마을은 두 층 맵이라, 지상 술래방(가운데, 바닥 y 0) 바로 밑 지하 −36 m도 방 안이었다.
  - `MonsterRoomGuard.IsInside`(쿠키·스파이 내보내기, §28.15 E1): 지하에서 0.5초 머물면 지상 술래방 문 밖으로 순간이동했다.
  - `EscapeManager.InMonsterRoom`(순간이동 자리·호박마차·AI 길 금지 구역, 반폭 13 m): 술래방 밑 지하 26 m 네모 안에는 순간이동·AI 길 자리가 생기지 않았다.
- 고침: `MonsterRoomGuard.WithinRoomHeight` — 방 바닥(루트 높이) 아래 2 m ~ 위 12 m 안에서만 방 안이다. 두 판정이 같은 범위를 쓴다.
- 맵 5개(유령 베이커리·캔디숲·저주받은 카니발·초콜릿 공장·진저브레드): 술래방 바닥이 모두 루트 높이(진저브레드 +0.11)이고 방 높이는 5~7.8 m라, 지상 판정은 그대로다(바닥 점 안 판정 5/5).
- 시험:
  - 새 EditMode `GingerbreadVillageMapTests.MonsterRoom_UndergroundBelowIsOutside`(지하 밑 = 밖, 방 바닥 = 안, 두 판정 모두). 맵 6/6, `Request1021Tests` 6/6, `DecoyAiTests` 14/14.
  - Play Mode: 쿠키를 지하 (0, −36, −4)에 두면 4초 뒤에도 그 자리에 있다. 지상 방 안 (1.5, 0.3, −4)에 두면 문 밖 (−0.5, 0, −15.2)으로 나간다. 콘솔 오류 0(경고는 시험 순간이동에 대한 `NetGuard` 2).

## 58 2026-11-05 진저브레드 마을 줄이기·건물 수 줄이기·룬 건물 층 나누기·괴물 엘리베이터 ✅
- 사용자 요청: 맵을 절반으로 줄인다. 지상은 사분면마다 3채(룬 포함), 지하는 사분면마다 2채(룬 포함)로 줄인다. 룬 건물은 지상 Q2·Q3, 지하 UQ1·UQ4에 둔다. 술래방 자리에 지하로 가는 엘리베이터를 만든다.
- 크기 결정(사용자 답):
  - 정확히 절반(77.5 m)은 지금 건물 크기로 들어가지 않는다(룬 37 × 30 m; 시계탑을 빼도 9채가 남음, `scratchpad/lay/lay57.py`).
  - 그래서 **약 0.65배**: 지상 155 → 100 m, 지하 134 → **105 m**(지하 건물 5종을 모두 넣는 A안).
  - 시계탑 2개·나선은 유지한다. 탑은 반지름 40 m, 105°·285°로 옮겼다(지하 1·4사분면에 나선과 룬이 함께 들어가게).
  - 엘리베이터는 **괴물 전용**이다.
- 배치(`GingerbreadVillageMapBuilder` `GroundPlan`·`UgPlan`·`RuneGround`·`RuneUnderground`, 옆 1 m·문 앞뒤 4 m 여유 — `lay57.py`·`pair57.py`):
  - Q1: 방앗간·캔디케인 집·숨는 건물 홀리데이 하이드어웨이
  - Q2: **룬**·초코 집·숨는 건물 캔디 머그하우스
  - Q3: **룬**·해골 가마솥·숨는 건물 진저브레드 풍차
  - Q4: 캔디톱니 집·초코 집·숨는 건물 캔디 머그하우스
  - UQ1: **룬**·마카롱 집
  - UQ2: 글룸검 요새·비뚤어진 초코 집
  - UQ3: 기어웍스 게이트·지하 캔디케인 집
  - UQ4: **룬**·숨는 건물 마녀 찻주전자
  - 지상 일반 건물 5종·지하 건물 5종이 모두 들어간다. 숨는 건물은 지상 4·지하 1이다(유령 풍차·유령 진저 하우스는 자리가 없어 뺐다).
- 빌더 변경:
  - 산책길 반지름 45 → 22 m, 바깥 배경 고리를 맵 반지름 기준으로 바꿨다.
  - 표지판을 산책길 밖으로 옮겼다.
  - 룬 건물 앞 광장은 지상 룬 건물에만 둔다.
  - 상자·로켓·무지개·스폰 표시 자리를 맵 크기에 맞췄다(`CandyForestLayout.PlaceMarkers`·`RoundMapKit.Markers`에 `spread` 인자, 기본값은 그대로라 다른 맵은 같다).
  - 탈출 판정 반지름은 `max(지상, 지하)` = 105 m다.
  - 지하 룬 건물의 지붕 빛기둥(110 m)이 동굴 천장을 뚫고 지상에 섰다 → 천장 아래에서 끝나게 줄였다(`TrimRoofBeam`).
- 엘리베이터(`Assets/02. Scripts/Escape/MonsterElevator.cs`, 새 파일):
  - 술래방 가운데 `Elevator_Top` ↔ 지하 동굴 가운데 `Elevator_Bottom` 발판 한 쌍이다.
  - 괴물이 발판에서 E를 누르면 빛기둥 1.2초 → 반대쪽 발판으로 옮긴다(`MonsterController.TeleportTo` 추가, 각자 화면이 자기 괴물만 옮긴다). 다시 타기까지 1.5초다.
  - 쿠키·스파이는 쓸 수 없다. 괴물 스폰 자리는 가운데에서 5.5 m 남쪽으로 옮겼다.
- 결과: 지상 건물 10 + 룬 2, 지하 건물 6 + 룬 2, 겹침 0, 상자 40·로켓 자리 6·무지개 8·탈출구 4, NavMesh 95 %·숨을 곳 25·메시 밖 점 0.
- 시험:
  - `GingerbreadVillageMapTests` 8/8. 새 시험 2개: 룬 층·사분면 3/2채, 엘리베이터 연결·도착 자리. 건물 수·문 40개도 고쳤다.
  - `DecoyAiTests` 14/14, `Request1021Tests` 6/6.
  - 괴물 캡슐 40문 양방향 통과(룬 방 가운데 제단만 걸림).
  - Play Mode:
    - 쿠키 안→밖 40/40.
    - 밖→안 34문은 드라이버로 통과했다. 6문(울타리·동굴 벽 쪽 뒷문)은 드라이버 출발점(문 밖 6 m)이 울타리 너머라 막혔다. 문 밖 3.5 m에서 밀면 9.7 m 안까지 들어간다.
    - 괴물이 엘리베이터로 지상 (0, 0.1, 0) → 지하 (0, −36, 0) → 지상으로 이동했다. 쿠키는 탈 수 없다.
    - 콘솔 오류 0(경고는 시험에서 한 사람이 쿠키·괴물을 함께 가진 탓의 `NetGuard`).
- 사진: `scratchpad/plan57A.png`(배치도), `scratchpad/top58.jpg`(Unity 위에서 본 지상·지하).

## 59 2026-11-05 요청 4건 ✅
1. 스턴건 말고는 술래(괴물)를 공격할 수 없게 한다.
2. 게임 맵에서 Tab을 누르고 있는 동안 참여 플레이어 목록을 보이고, 떼면 숨긴다.
3. 추격음이 들리는 거리를 1.5배로 늘리고, 음량을 15 % 낮춘다.
4. 쿠키도 괴물처럼 우클릭 없이 마우스만으로 시점을 돌린다.

### 59.1 지금 코드(읽은 곳)
- **도구 명중**
  - 쓰는 쪽 `Escape/ToolUser.cs`:
    - 뿅망치 `HammerHit`(224행), 물풍선(188행)은 `PickTarget`(237행)으로 앞 부채꼴의 가장 가까운 캐릭터를 고른다. 괴물도 후보에 든다.
    - 물풍선 조준선 `UpdateBalloonPreview`(60행)도 같은 함수로 괴물에 붙는다.
    - 스턴건(156행)은 화면 가운데 광선에 처음 맞은 캐릭터를 고른다.
    - 그 밖의 도구(`default`, 207행)는 `CollectInSphere`로 둘레 캐릭터를 모은다.
  - 방장 `Escape/EscapeAuthority.cs`:
    - `ToolUse`(926행) → `ValidTargets`(994행)는 거리만 보고 역할은 보지 않는다.
  - 받는 쪽 `Escape/ToolHitReceiver.cs`:
    - `Apply`(83행~)는 괴물에게 `StunSecondsMonster`만큼 기절을 주고, 물풍선이면 `Trap`으로 가둔다.
  - 도구 종류 `Escape/Data/ToolSO.cs`: `Hammer`·`StunGun`·`WaterBalloon`·`Skates`·`Pumpkin`·`Recorder`·`Dismantle`·`HeliHat`·`NoiseBomb`.
  - 남을 때리는 것은 뿅망치·스턴건·물풍선 셋이다(`NoiseBomb`는 괴물 쪽 기술의 기절 수치).
- **Tab**
  - 게임 맵(`CandyForest`·`CursedCandyCarnival`·`ChocolateFactory`·`GingerbreadVillage`·`Test_HauntedBakery`, `EscapeManager`가 있는 씬)에 플레이어 목록 화면이 없다.
  - 키 설정은 `Core/KeyBindings.cs`다. `KeyAction` 순서가 설정 창 줄 순서이고, 새 항목은 끝에 붙인다.
  - 기본 키는 `Core/InputBindingsSO.cs`, 조작 이름은 `UI/KeyBindingsPage.cs`의 `actionLabels`(프리팹에서 입력)다.
  - HUD는 `Escape/EscapeHud.cs`가 코드로 만든다(Canvas 정렬 40, 문구는 `EscapeTextsSO`).
- **추격음**
  - `Resources/Audio/ChaseAudioSettings.asset`(`Audio/ChaseAudioSettingsSO.cs`): `audibleRadius` 30 m, `maxVolume` 0.8.
  - 최대 음량 반경(×0.25)·북 단계(×1, ×0.25)는 반경에 대한 비율이라 반경만 바꾸면 함께 커진다.
  - AI(미끼)도 이 반경을 도망 판단에 쓴다(`DecoyBrain.cs` 195행).
- **쿠키 시점**
  - `Camera/Camera_Ctrl.cs` 113행: `PlayerInput.CameraRotateHeld`(우클릭, `KeyAction.CameraRotate`)일 때만 마우스로 돈다.
  - 커서는 우클릭을 누르는 동안만 잠근다(`UpdateCursorLock`, 139행).
  - 괴물 1인칭(`Camera/MonsterFirstPersonCamera.cs`)은 늘 잠그고 `PlayerInput.LookDelta`로 돈다. 결과 화면·ESC 메뉴(`FreeCursor`)에서만 푼다.
  - `Camera_Ctrl`은 쿠키·괴물 3인칭·관전·대기실(GameLobbyScene)이 함께 쓴다.
  - 우클릭은 도구 조준(`ToolUser.Aiming`, 41행 — 확대·조준점)에도 쓰인다.

### 59.2 바꿀 것
**AT — 스턴건만 괴물을 맞힌다**
- AT1 규칙 한 곳: `ToolSO`에 `public bool CanHitMonster => kind == ToolKind.StunGun;`을 둔다(자산 값이 아니라 규칙이라 코드로 고정).
- AT2 쓰는 쪽(`ToolUser`):
  - `PickTarget`에 `bool includeMonsters` 인자를 더한다. 뿅망치·물풍선·물풍선 조준선은 `tool.CanHitMonster`(false)를 넘겨 괴물을 건너뛴다. 괴물 뒤의 쿠키는 그대로 고를 수 있다.
  - `CollectInSphere`도 같은 규칙으로 괴물을 뺀다.
  - 스턴건은 그대로다.
- AT3 방장(`EscapeAuthority.ValidTargets`): `!tool.CanHitMonster`이면 대상 중 괴물(`IGameCharacter.Role == Monster`)을 버린다. 조작된 요청도 막는다(신뢰 경계).
- AT4 받는 쪽(`ToolHitReceiver.Apply`): 같은 규칙으로 괴물이면 기절·가둠을 건너뛴다(옛 클라이언트·경합 대비 이중 안전장치). 맞은 곳 효과·소리는 대상이 없을 때처럼 낸다.
- AT5 문구 확인: 아이템 설명(`ItemSO`·`EscapeTextsSO`)에 "괴물을 기절" 같은 말이 있으면 고친다.
- AT6 시험(EditMode `Request1105Tests`):
  - `CanHitMonster`(StunGun만 true).
  - `ValidTargets`가 뿅망치·물풍선의 괴물 대상을 지우고 스턴건은 남긴다.
  - `PickTarget`이 괴물을 건너뛰고 뒤의 쿠키를 고른다.
  - 기존 시험(`Request1029Tests` 뿅망치·물풍선이 괴물을 맞히는 경우가 있으면)을 고친다.

**PL — Tab 플레이어 목록**
- PL1 키:
  - `KeyAction.PlayerList`를 맨 끝에 더한다(저장된 키 번호가 밀리지 않게).
  - 기본 Tab(`InputBindingsSO.playerListKey = KeyCode.Tab`), 묶음 `KeyGroup.All`.
  - `PlayerInput.PlayerListHeld`를 더한다(채팅 입력 중에는 false — 채팅 창 Tab과 겹치지 않게).
  - `KeyBindingsPage` 프리팹 `actionLabels` 끝에 "플레이어 목록"을 넣는다.
- PL2 화면(`Escape/PlayerListHud.cs`, 새 파일):
  - `EscapeHud.Create`에서 함께 만든다(게임 맵에만 생김). Canvas 정렬 45, 화면 가운데 반투명 판.
  - `PlayerListHeld`인 동안만 `CanvasGroup.alpha = 1`이고, 떼면 0이다.
  - 열 때와 `OnPlayerEnteredRoom`·`OnPlayerLeftRoom`·`OnPlayerPropertiesUpdate`·`OnRoomPropertiesUpdate` 때만 다시 그린다(매 프레임 만들지 않음 — 줄은 미리 만든 10개를 재사용).
- PL3 줄 내용(문구는 `EscapeTextsSO`):
  - 닉네임(`Player.NickName`), 나 표시, 방장 표시.
  - 역할: 괴물 / 쿠키. **스파이는 쿠키로 보인다** — 본인 화면과 판이 끝나 공개된 뒤(`RevealedSpies`)에만 스파이 표시.
  - 상태(플레이 중·잡힘·탈출)는 **보여 주지 않는다**(59.3 결정 1, 사용자 답).
  - 순서: 괴물 → 쿠키(액터 번호 순).
- PL4 결과 화면·ESC 메뉴가 열려 있으면 띄우지 않는다. 관전 중에도 Tab으로 볼 수 있다.
- PL5 시험:
  - EditMode: 줄 정렬·스파이 숨김(순수 함수 `PlayerListRows.Build`).
  - Play Mode: Tab 누름 → 보임, 뗌 → 숨김, 채팅 중 무시.

**CS — 추격음**
- CS1 `ChaseAudioSettings.asset`:
  - `audibleRadius` 30 → **45 m**. 최대 음량 반경 7.5 → 11.25 m, 북 2단계 7.5 → 11.25 m가 비율대로 따라간다.
  - `maxVolume` 0.8 → **0.68**(15 % 낮춤).
  - 바꾸는 방법: `ChaseAudioSettingsSO.EditorSetRadius`와 새 `EditorSetMaxVolume` → 저장(직렬화 값 기록, 코드 기본값 주석도 고침).
- CS2 AI 도망 거리: 지금은 추격음 반경을 같이 써서 45 m가 되면 AI가 훨씬 일찍 도망친다(맵이 100~155 m라 자주 달아남). **AI는 지금처럼 30 m로 둔다** — `DecoyRules.FleeRadius = 30f`를 따로 두고 `DecoyBrain` 195행을 바꾼다(59.3 결정 2).
- CS3 시험: `DistanceFadeTests`(반경 비율), `Request1031Tests`(추격음 30 m 값을 보는 시험이 있으면 45로)를 고친다. 새 시험: 반경 45·음량 0.68.

**CL — 쿠키 시점 우클릭 없이**
- CL1 `Camera_Ctrl`에 "늘 마우스로 돌기" 상태를 둔다. 켜는 조건: 게임 맵(`EscapeManager.IsActive`)이고, 결과 화면·ESC 메뉴·채팅 입력 중이 아닐 때. 이때는 매 프레임 `PlayerInput.LookDelta`로 돌고 커서를 잠근다(괴물 1인칭과 같은 규칙 — `FreeCursor`를 같이 쓰도록 `PlayerInput.CursorShouldBeFree`로 옮긴다).
- CL2 (B안으로 바뀜) 대기실도 자유 시점. Alt를 누르는 동안 커서 표시 — 아래 문장은 처음 안.
- CL2(처음 안) 대기실(GameLobbyScene)은 그대로 우클릭 드래그로 돈다. 대기실에는 스킨·녹음·준비 버튼 등 마우스로 누르는 UI가 많다(59.3 결정 3).
- CL3 우클릭(`KeyAction.CameraRotate`)은 게임 맵에서 **도구 조준(확대·조준점)** 으로만 남는다.
  - `ToolUser.Aiming`은 그대로다.
  - 설정 창 이름은 "시점 회전" → "시점 회전(대기실)·조준"으로 고친다.
  - enum 이름은 저장 키 때문에 그대로 둔다.
- CL4 관전(탈출·잡힌 뒤)도 같은 `Camera_Ctrl`이라 마우스로 돈다. 관전 대상 바꾸기는 키(`SpectateNext`)라 영향이 없다.
- CL5 시험(Play Mode): 쿠키로 마우스 이동(`EditorLookDelta` 주입)만으로 `m_RotH`가 바뀐다. ESC 메뉴를 열면 커서가 풀리고 회전이 멈춘다. 결과 화면에서 커서가 풀린다. 대기실은 우클릭 없이는 돌지 않는다.

### 59.3 정할 것(사용자)
1. Tab 목록에 **상태(플레이 중/잡힘/탈출)** 를 보여 줄까? (추천: 보여 줌 — 잡힘·탈출은 이미 알림으로 모두에게 알려진다.) 스파이는 끝날 때까지 쿠키로 보인다.
2. AI 도망 거리는 지금처럼 30 m로 두고 **추격음만 45 m** — 추천.
3. 대기실(GameLobbyScene)은 지금처럼 우클릭으로 돌리기 — 추천(UI 버튼을 눌러야 함). 게임 맵만 마우스 자유 시점.

- 사용자 답(2026-11-05): 1 → 상태를 보여 주지 않는다. 2 → 추천대로(AI 도망 30 m 유지, 추격음만 45 m). 3 → **B안**: 대기실도 자유 시점, Alt(바꿀 수 있는 키 `KeyAction.ShowCursor`)를 누르는 동안 커서를 보이고 시점을 멈춘다(그동안 버튼 클릭). 확인 창이 떠 있는 동안에도 커서를 푼다.
  - 대기실에서 늘 보이는 클릭 UI: 게임 시작(방장), 스킨 선택 4칸, 참가자 목록(스크롤·방장 화면의 강퇴 버튼과 확인 창), 목소리 녹음 패널(녹음·들어보기), 채팅 기록 스크롤.
  - ESC 메뉴·설정·방 설정은 ESC로 열고, 그때는 커서가 풀린다.

### 59.4 단계
| 단계 | 내용 |
|---|---|
| AT1~AT6 ✅ | 스턴건만 괴물 명중(쓰는 쪽·방장·받는 쪽·문구·시험) |
| PL1~PL5 ✅ | Tab 플레이어 목록(키·HUD·줄 내용·시험) |
| CS1~CS3 ✅ | 추격음 45 m·음량 0.68, AI 도망 30 m 유지 |
| CL1~CL5 ✅ | 쿠키 마우스 자유 시점(3인칭 유지, 게임 맵·대기실), Alt = 커서, 우클릭은 조준 |
| V ✅ | 컴파일·EditMode 전체·Play Mode(쿠키 뿅망치/물풍선 → 괴물 기절 안 함·스턴건 기절, Tab, 추격음 거리, 시점)·문서 |

### 59.5 결과 ✅
- **AT 스턴건만 괴물 명중**
  - `ToolSO.CanHitMonster`(StunGun만 true) 규칙 하나를 세 곳이 본다.
  - `ToolUser.PickTarget`·`CollectInSphere`: 뿅망치·물풍선·조준선이 괴물을 건너뛴다.
  - `EscapeAuthority.ValidTargets` → `WithoutMonsters`: 위치를 모르는 입장 직후도 걸러진다.
  - `ToolHitReceiver.Apply`가 한 번 더 막는다.
  - 아이템 설명 문구에 괴물 기절 언급은 없었다(바꾼 것 없음).
- **PL Tab 참가자 목록**
  - 키: `KeyAction.PlayerList`(기본 Tab), `KeyAction.ShowCursor`(기본 왼쪽 Alt)를 맨 끝에 더했다(묶음 All). 기본값은 `InputBindingsSO`에 있다.
  - 설정 창 이름: "참가자 목록"·"커서 보이기", 우클릭 줄은 "조준(도구)"로 바꿨다(`SettingsMenu`·`GameSceneCore` 프리팹, 씬 11개 24줄).
  - 화면: `Escape/PlayerListHud.cs`(새, `EscapeHud.Create`가 만든다).
    - 닉네임·(나)·방장·괴물/쿠키를 보여 준다. 상태는 보여 주지 않는다.
    - 스파이는 본인과 공개 뒤에만 보인다.
    - 인원수만큼 판이 늘어난다. 문구는 `EscapeTexts`: 참가자·괴물·쿠키·(나)·방장.
- **CS 추격음**
  - `ChaseAudioSettings` 반경 30 → 45 m(최대 음량 반경 11.25 m), 음량 0.8 → 0.68(`EditorSetMaxVolume` 추가).
  - AI 도망은 `DecoyRules.FleeRadius` = 30 m로 떼었다.
- **CL 자유 시점**
  - `Core/CursorPolicy.cs`(새): 결과 화면·ESC 메뉴·채팅·확인창(`ConfirmDialog.AnyOpen`)·Alt를 누르는 동안 커서를 푼다.
  - `Camera_Ctrl`(3인칭 그대로, 거리 3.2 m)은 우클릭 없이 `LookDelta`로 돈다. `MonsterFirstPersonCamera`도 같은 규칙을 쓴다.
  - 우클릭은 도구 조준(`ToolUser.Aiming`)으로만 쓴다.
- **시험**
  - 새 `Request1105Tests` 5개. `DecoyAiTests`의 "춤이 맨 끝 키"를 "춤 = 21번"으로 고쳤다. EditMode 전체 **361/361**.
  - Play Mode(진저브레드):
    - 대상 목록을 조작해 보내도 뿅망치·물풍선은 괴물이 기절·갇힘 없음이고, 스턴건은 기절한다(0.25초·1.6초에 확인). `PickTarget`은 망치·풍선 규칙이면 괴물 없음, 스턴건 규칙이면 괴물을 고른다.
    - Tab: 누르면 보이고(참가자 1 · "#1 (나)" · "방장 쿠키"), 채팅 중이면 숨고, 떼면 숨는다.
    - 추격음: 괴물 60 m 무음, 40 m 들림(세기 0.06), 5 m 최대 0.68.
    - 시점: 우클릭 없이 마우스만으로 회전하고 커서가 잠긴다. Alt·채팅이면 커서가 풀리고 멈춘다.
  - Play Mode(대기실):
    - 마우스만으로 회전한다.
    - Alt를 누르면 커서가 풀린다. 스킨 버튼 위치의 UI 레이캐스트가 버튼에 닿고, 눌러서 스킨 2로 바뀌었다.
    - ESC 메뉴에서는 풀리고, 닫으면 잠긴다.
  - 콘솔 오류 0(시험 스크립트 자체의 NullReference 1건은 스크립트를 고친 뒤 없음).

## 60 2026-11-05 진저브레드 건물 고르게 다시 배치 ✅
- 사용자 요청(사진에 빈자리 동그라미): §58 배치는 건물이 바깥 둘레(r 80~90 m)에 몰려 가운데가 비었다 → 지상·지하를 고르게.
- 방법(`scratchpad/lay/even60.py`): 사분면마다 **안쪽 고리 1채**(지상 r 50~60, 지하 r 46~62)와 **바깥 고리**(지상 2채 ±25° r 82~88, 지하 1채 r 82~88)를 둔다. 옆 1 m·문 앞뒤 4 m 여유는 그대로이고, 겹치지 않는 자리 중 목표 자리에 가깝고 서로 가장 떨어진 곳을 고른다.
- 배치(건물 종류·룬 사분면은 §58과 같음, 자리만 바뀜):
  - Q1: 안쪽 홀리데이 / 바깥 캔디케인·방앗간
  - Q2: 안쪽 **룬** / 바깥 초코·캔디 머그하우스
  - Q3: 안쪽 **룬** / 바깥 해골 가마솥·진저브레드 풍차
  - Q4: 안쪽 캔디 머그하우스 / 바깥 캔디톱니·초코
  - UQ1: 안쪽 마카롱 / 바깥 **룬**
  - UQ2: 안쪽 비뚤어진 초코 / 바깥 글룸검 요새
  - UQ3: 안쪽 캔디케인 / 바깥 기어웍스 게이트
  - UQ4: 안쪽 마녀 찻주전자 / 바깥 **룬**
- 빌더: `RuneGround`·`RuneUnderground`·`GroundPlan`·`UgPlan` 값을 바꿨다. 사분면 표지판은 안쪽 건물 문 앞이면 세우지 않는다(`placed.IsFree`).
- 결과: 겹침 0(23채), 상자 40·로켓 6·무지개 8·탈출구 4, NavMesh 95 %·숨을 곳 25.
- 시험:
  - `GingerbreadVillageMapTests` 8/8(사분면 지상 3·지하 2, 지상 → 지하 출구 길).
  - 괴물 캡슐 40문 양방향 통과(룬 방 제단만 걸림).
  - Play Mode 안→밖 38문은 드라이버로 통과했다. 지하 룬 2문(UQ1 앞, UQ4 뒤)은 드라이버 출발점이 방 가운데 제단 쪽이라 막혔다. 직접 밀면 문 밖 9 m까지 나간다.
  - 밖→안 35문은 드라이버로 통과했다. 울타리 쪽 뒷문 5문은 출발점(문 밖 6 m)이 울타리 너머라 막혔다. 문 밖 3.5 m에서 밀면 방 안 10 m까지 들어간다.
  - 콘솔 오류 0(경고는 시험 순간이동 `NetGuard`).
- 사진: `scratchpad/plan60.png`(배치도), `scratchpad/top60.jpg`(Unity 위에서 본 지상·지하).

## 61 2026-11-05 아이템 시험(진저브레드, Play Mode) ✅
- 방법: 오프라인 방(괴물 목록 [99]). 아이템을 손에 쥐어 주고 실제 요청(`EscapeManager.Request` → 방장 `EscapeAuthority`)을 보낸 뒤 효과를 확인했다. 대상은 같은 액터 소유의 시험용 쿠키·괴물이다.
- 결과(모두 기대대로):

| 아이템 | 확인 |
|---|---|
| 뿅망치 | 쿠키 기절(3초). 괴물에게는 효과 없음(§59) |
| 스턴건 | 쿠키 기절(2초), 괴물 기절(1.5초) |
| 물풍선 | 쿠키 물방울에 갇힘(5초). 괴물에게는 효과 없음(§59) |
| 인라인 스케이트 | 이동 배율 2(5초), 1회 쓰면 사라짐 |
| 호박 마차 | 1초 뒤 고른 지점으로 이동(오차 0 m) |
| 접착 녹음기 | 목소리 녹음이 있으면 내 AI 하나가 말하기 시작(0 → 1) |
| 헬리콥터 모자 | 떠오름 → 40 m → 가까운 맵 가장자리로 순항 → 맵 밖에서 탈출 처리(반지름 115 m), 판 끝 |
| 재료(룬) 상자 열기·버리기·줍기 | 상자 열림·손 0 → 1, 버리면 바닥에, 다시 줍기 1 |
| 괴물 소음 폭탄 | 건물 옆 폭탄이 수리 시작 때 터짐(소모), 수리하던 쿠키 기절 |
| 해체 도구(스파이) | 가동된 건물을 20초 누르면 재료가 빠져 스파이 손으로, 도구는 사라짐 |
| 수리키트(스파이) | 로켓 칸 0 → 0.5씩(두 칸) |
| 로켓 재료(스파이) | §57 시험에서 확인(칸 채움·탑승·발사) |

- 시험 중 알게 된 것(게임 버그 아님):
  - 시험이 캐릭터를 순간이동시키면 방장 이동 감시(NetGuard)가 1초 동안 요청을 무시한다(정상 동작). 한 액터가 쿠키 두 개를 가진 시험 구조에서는 위치가 계속 튀어 무시가 이어졌다. 대상 쿠키를 지우거나 감시 표시를 지우고 다시 확인했다.
- 콘솔 오류 0.

## 62 2026-11-05 괴물 엘리베이터는 준비 시간에 막기 ✅
- 사용자 요청: 술래가 준비 시간에는 엘리베이터를 타지 못하게.
- `MonsterElevator.PhaseAllows(GamePhase)`: 사냥(Hunt)·타임어택(TimeAttack)에서만 탄다. 준비·결과·대기실에서는 타지 못한다.
- `CanInteract`에서 막고, 1.2초 타는 연출 뒤 옮기기 직전에도 한 번 더 본다(연출 중 단계가 바뀌는 경우).
- 시험:
  - EditMode `Request1105Tests.MonsterElevator_ClosedDuringPrepare`.
  - Play Mode(진저브레드): 준비 시간에 괴물이 술래방 발판에서 타면 `canRide=False`, 2초 뒤에도 지상(y 0.1)이다. 사냥 시간에는 `canRide=True`, 지하(y −36)로 내려갔다.
  - 콘솔 오류 0.

## 63 2026-11-06 나중에 쓸 몬스터 MixedMonster 텍스처 입히기 ✅
- 사용자 요청: `Assets/Animation/Monster/NewAnimation/MixedMonster.fbx`(Idle·Walk 애니메이션 포함, 지금은 쓰지 않음)에 텍스처만 입힌다.
- 텍스처 가져오기 설정(`MixedMonster_Rigged_textures/`):
  - 색: 4096, sRGB.
  - 노멀: 노멀 맵, 4096(그전에는 일반 색 텍스처 2048이었다).
  - 메탈릭·러프니스(2048 흑백)는 선형으로 바꾸고, Standard 셰이더용 한 장 `…_metallicSmoothness.png`로 합쳤다(R = 메탈릭, A = 1 − 러프니스, 선형).
- 재질 `M_MixedMonster_Body.mat`(Standard: 색·노멀·메탈릭/스무스니스 맵). FBX의 몸통 재질(`MixedMonster_Body`)을 이 재질로 연결했다(Remap).
- 시럽 5개(`M_Syrup`·`_Pink`·`_Green`·`_Cream`·`_Cookie`)는 FBX에 들어 있던 색을 그대로 쓴다.
- 애니메이션·리그·게임 코드·맵은 건드리지 않았다.
- 확인: 정면·옆·뒤와 걷기 렌더(`scratchpad/mixed_monster.jpg`). 콘솔 오류 0.

## 64 2026-11-07 거대 괴물(MixedMonster) ✅
사용자 요청: MixedMonster를 술래보다 큰 거대 괴물로 쓴다. 크기 5배. 걷는 속도는 3에서 시작해 (방장이 정한 마녀 시간 ÷ 10)마다 1씩 오른다. 밟히면 쿠키 부스러기가 굴러가듯 바닥에 흩어지고, 에이드공주는 분홍 액체가 슬라임처럼 흘러나와 약 3초 머문 뒤 사라진다. 술래도 밟힌다. 확률적으로 나오며, 나올 때는 마녀 연출 → 나오는 곳으로 카메라 전환 → 마법진(원이 서서히 그려지고 안에 별이 그려짐, 약 3초) → 괴물이 서서히 나타남. 밟는 동작은 Blender에서 만들고, 사용자가 Blender MCP로 실시간으로 본다.

### 64.1 지금 코드에서 확인한 것
- **MixedMonster**(`Assets/Animation/Monster/NewAnimation/MixedMonster.fbx`, 31.7 MB):
  - Generic 리그, 네 발 짐승. 다리는 `Thigh/Shin/Foot_FL·FR·BL·BR`, IK 조절점은 `IK_Foot_*`·`Pole_*`. 그 밖에 `Pelvis`·`Chest`·`Head`·`Hat`·`Spring_*`·`Tail_Puff`·`Drip_01~18`·`Puddle_01~18` 뼈가 있다.
  - 동작은 Idle·Walk(각 5.97초)뿐이다. 크기는 1.76 × 2.05 × 2.20 m, 앞이 +Z다. §63에서 텍스처를 입혔다.
  - 지금 술래 `MonsterPlayer`는 렌더러 범위 6.97 × 6.47 × 3.69 m, 쿠키는 1.25 × 2.27 × 0.83 m다.
  - 5배로 키우면 약 8.8 × 10.3 × 11 m가 되어 키가 술래(6.5 m)보다 크다.
- **에이드공주** = 스킨 카탈로그(`Assets/03. SO/Unit/SkinCatalog.asset`) 3번 칸이고 모델은 `CHR_Lemonade.prefab`이다.
  - 캐릭터 번호는 `PlayerSkinApplier.CharacterIndexOf(owner)`로 알 수 있다(판마다 배정한 값).
- **마녀 시간**은 `WitchMode.TimeAttack` 하나뿐이다. 로켓 발사나 첫 탈출 때 `EscapeAuthority.StartWitchTimer(point)`가 한 번 시작하고, 시각을 모두 Room Prop에 쓴다(`FirstEscapeAt`·`WitchAppearAt`·`TimeAttackEndTime`).
  - 방장이 정하는 마녀 시간은 `NetKeys.TimeAttackDuration`(초)이고, `RoomState.TimeAttackSeconds()`로 읽는다. 1~10분, 기본 1분이다.
  - `WitchTimeline`이 연출 순서를 정한다: 앞 샷 3초 → Reveal 3 → Turn 2 → Face 2 → Return 3(합 `IntroSeconds` 10초, 조작 정지) → 걷기 → 도착 3테이크.
  - 카메라는 `WitchRevealCamera`가 `ShotAt`으로 장면을 고르고, `PlayerInput.CutsceneActive`로 조작을 막는다.
  - 마녀 시간이 시작되면 AI(미끼)는 모두 사라진다.
- **죽음**은 방장만 확정한다.
  - 쿠키는 `AuthorityProps.SetPlayer(victim, HitCount 2, DeathCause)`로 정한다(`GrabKillAuthority`·`GameRuleController.WriteWitchDeaths`). `DeathCause`는 {None, Monster, Witch}다.
  - 쿠키 쪽 연출은 `CookieLifeStatePresenter`가 맡는다. 가루 `SpawnCrumbs()`는 스킨별 `crumbColors`(에이드공주 4색)와 파티클 12개를 쓰고, 마녀에게 죽으면 `WitchShatter.ShatterBody`를 쓴다.
  - 술래는 `HitCount`가 없다. `MonsterEscapeState`가 `DeathCause == Witch`일 때만 몸을 조각내 숨기고 조작을 끈다(판 끝에만 일어남).
- **AI 이동 방식**(그대로 빌려 쓴다):
  - 방장의 `DecoyBrain`이 `NavMesh.CalculatePath`로 길을 찾는다.
  - 경로(`DecoyRoute`: 시작 시각·속도·점 12개, 30~90 B)를 Room Prop으로 한 번 쓴다.
  - 모든 화면은 공통 시계로 같은 위치를 계산한다(`Sample`). 위치를 계속 보내지 않는다.
  - 다만 NavMesh는 맵마다 쿠키 몸(반지름 0.45, 높이 2)으로 구운 것 하나뿐이다(`DecoyNavMesh`).
- **Blender**: Unity가 있는 컴퓨터에 Blender 5.2 GUI가 켜져 있고, Blender MCP 애드온 소켓(127.0.0.1:9876)이 응답한다(`get_scene_info` 성공, 지금은 기본 Cube 장면). 내가 보내는 명령이 사용자 화면의 Blender에 바로 보인다.

### 64.2 흐름(제안)
1. 마녀 타이머가 시작될 때 방장이 한 번 주사위를 굴린다(확률 고정 30 %(결정 1·2)).
2. 나오기로 정해지면 나올 자리를 고른다. 지상 맵 바닥 위에서, 살아 있는 쿠키와 술래 모두에게서 25 m 이상 떨어진 곳 중 무작위다.
3. Room Prop `GiantSpawn = { 자리, 방향 }`을 `WitchAppearAt`과 함께 쓴다.
4. 연출 순서(`WitchTimeline` 확장, 모두 공통 시계):
   - 앞 샷 3초 → 마녀 Reveal 3 → Turn 2 → Face 2. 여기까지는 지금과 같다.
   - **GiantCircle 3초**(새 장면): 카메라가 나올 자리 위 비스듬한 곳으로 옮겨 간다. 원이 1.5초에 걸쳐 그려지고, 안쪽에 별(오각별)이 1.5초에 걸쳐 그려진다.
   - **GiantReveal 2초**(새 장면): 마법진에서 빛이 오르며 괴물이 서서히 나타난다(알파 0 → 1, 아래에서 위로 살짝 올라옴). 마법진은 그 뒤 1초 동안 사라진다.
   - → Return 3초(내 시점으로) → 타임어택이 흐른다.
   - 거대 괴물이 나오는 판은 `IntroSeconds`가 10초에서 15초가 된다. `TimeAttackEnd`도 그만큼 늦어져서 마녀 시간 길이는 줄지 않는다.
5. 걷기는 GiantReveal이 끝난 때부터 마녀 도착까지다.
   - 속도: `v(t) = 3 + floor(t ÷ (마녀 시간 ÷ 10))` m/s(t = 걷기 시작 뒤 초).
   - 예를 들어 1분이면 6초마다, 5분이면 30초마다 +1이다. 끝 무렵에는 12 m/s가 된다.
   - 쿠키 걷기는 6, 달리기는 7.8이다. 그래서 절반쯤 지나면 걸어서는 피할 수 없다(의도대로 점점 위협이 커짐).
6. 마녀가 도착하면(도착 3테이크 시작) 거대 괴물은 0.5초 동안 사라진다. 마녀 연출만 남는다.

### 64.3 거대 괴물 두뇌(방장) — `GiantBrain`
- 새 파일 `Assets/02. Scripts/Escape/Giant/`:
  - `GiantBrain.cs`(방장).
  - `GiantView.cs`(모든 화면: 모델·동작·발소리).
  - `GiantRules.cs`(순수 계산: 속도표·밟기 판정·자리 고르기 — 시험 대상).
  - `GiantState.cs`(Room Prop 직렬화).
- 목표 고르기(0.5초마다):
  - 산 쿠키·스파이·술래 중 가장 가까운 대상이다(같은 층 우선, 탈출했거나 이미 죽은 사람은 뺀다).
  - 대상이 바뀌거나 대상 위치가 3 m 넘게 달라지면 직선 경로를 다시 쓴다.
- 경로 전달: `DecoyRoute` 형식을 그대로 쓴다(Gait Walk, Speed = 그때 속도). Room Prop 키는 `GR`이다.
  - 속도가 오르는 순간에도 다시 쓴다. 그래서 쓰는 횟수는 초당 1~2번, 100 B 안쪽이다.
  - 화면들은 `DecoyRoute.Sample`로 위치·방향을 계산하고, 방장이 바뀌면 새 방장이 `GR`에서 이어 받는다.
- **밟는 범위에 들어오면 잡힌 것이다(2026-11-07 사용자 결정).** 그 사람은 도망치지 못하고 그대로 밟혀 죽는다.
- 밟기 결정(방장):
  - 대상이 밟는 범위(앞발 두 개 사이 원, 반지름 3.5 m, 바닥 ±3 m, 크기 비례) 안에 들어오면 밟기를 시작한다.
  - 이때 범위 안에 있는 산 사람 모두를 **잡힌 사람 목록**으로 정한다.
  - Room Prop `GS = { 밟기 시작 시각, 자리, 방향, 잡힌 액터 목록 }`을 쓰고, 동작 길이(약 1.6초) 동안 거대 괴물은 멈춘다.
  - 내려찍는 동안(발이 닿기 전) 범위에 새로 들어온 사람도 목록에 더한다(`GS` 다시 쓰기).
  - 같은 자리 연속 밟기를 막는 쿨다운은 0.8초다.
- 잡힌 사람(각자 화면):
  - `GS` 목록에 내 액터가 있으면 그 순간부터 이동·달리기·회피·점프·아이템·스킬·상호작용(문·상자·엘리베이터·탈출)이 모두 막힌다. 쿠키는 `HideOrSeekPlayer.IsMovementLocked`, 술래는 `MonsterController`의 이동 잠금을 쓴다.
  - 자리에 굳어 위를 올려다보는 자세가 된다(기존 기절 자세 재사용). 카메라는 조금 흔들린다.
  - 다른 화면에서도 그 자리에 서 있다. 방장은 잡힌 사람의 탈출·순간이동 요청(헬리콥터 모자·호박 마차 등)을 거절한다.
- 밟는 순간(밟기 시작 + 발 닿는 시점 약 0.9초), 방장이 **목록에 있는 사람 모두**를 죽인다. 위치를 다시 재지 않으므로, 잠금을 무시하고 움직여도(조작된 클라이언트) 죽는다.
  - 쿠키·스파이: `HitCount 2`, `DeathCause.Giant(3)`.
  - 술래: `DeathCause.Giant`. 그 술래는 숨겨지고 관전으로 넘어간다(64.6).
- 범위 판정은 방장 화면의 위치로 한다. 거대 괴물은 모든 화면이 공통 시계로 계산하는 방장 물체라, 차이는 사람 쪽 지연뿐이다. 그래서 잡기처럼 되돌려 재지 않고 반지름에 0.5 m 여유를 둔다.
- 죽음은 밟는 동작에서만 생긴다(결정 5). 걷는 발에 닿아서는 죽지 않는다.
- 거대 괴물은 아이템(스턴건 포함)에 맞지 않는다. 건물은 돌아가고 소품은 통과하며, 지하·떨어진 구역은 마법진으로 오간다(64.4).

### 64.4 이동 방식 — 건물은 돌아가고 소품은 통과(2026-11-07 결정 변경)
- 처음 결정(건물·소품 모두 통과)을 바꿨다: **건물·벽은 막고 작은 소품만 통과**한다. 사용자 결정:
  - 걸어서 갈 길이 없는 곳(떨어진 구역·다른 층)에 대상이 있으면 마법진으로 가라앉았다가 그 근처 빈 곳에서 솟아오른다.
  - 대상이 건물 안이면 문 앞에서 기다린다(A).
- 거대 괴물 NavMesh(`GiantNavMesh`, 에이전트 종류 "Giant": 반지름 3, 키 10, 오르기 0.6, 경사 30°)를 맵마다 굽는다(`GiantNavMeshBaker`). 가로·세로 모두 5 m 미만, 높이 14 m 미만 충돌체는 소품이라 굽기에서 뺀다.
- 쿠키 AI 길(종류 0)과 섞이지 않게 쿠키 쪽 길 찾기는 모두 `DecoyNavMesh.Filter`(종류 0)를 쓴다(`DecoyBrain`·`NavPath`·`EscapeManager`).
- 보완:
  - 대상은 4초 동안 유지하고, 절반 거리보다 가까운 사람이 생겨야 바꾼다.
  - 문 앞 자리 = 대상에게서 쿠키 길로 가장 가까운 문(`InteractableDoor`)의 바깥 거대 괴물 길이고, 문 쪽을 본다.
  - 마법진 이동은 8초에 한 번만 한다.

### 64.5 모델·동작(Blender, 사용자가 실시간으로 봄)
- Blender MCP 소켓으로 열린 Blender에 `MixedMonster.fbx`를 들여온다. 화면 보기 설정을 맞추고, 동작마다 미리보기를 렌더해서 보여 준다.
- 새 동작 **`Monster_Stomp`**(약 1.6초, 30 fps 48프레임). 네 발 짐승이라 뒷다리로 일어서 앞발 둘로 내리찍는다:
  - 0~0.55초: `Pelvis`를 뒤로 낮추며 `Chest`·`Head`를 들어 올린다. 앞발 IK(`IK_Foot_FL/FR`)를 위로 올린다(일어섬).
  - 0.55~0.75초: 정점에서 잠깐 멈춘다(예비 동작). `Spring_*`·`Tail_Puff`가 늦게 따라오게 한다.
  - 0.75~0.9초: 앞발 두 개를 빠르게 내리찍는다. 0.9초에 땅에 닿는다(= 판정·충격 시점, `GiantRules.StompImpact`).
  - 0.9~1.6초: 찌그러지듯 눌렀다가 Idle 자세로 돌아온다.
  - `Drip_*`(흘러내림)은 내려찍을 때 크게 출렁이게 한다.
- `Puddle_01~18`은 제자리걸음용 가짜 웅덩이다(제자리 −Z로 약 1.27 m/s 미끄러짐). 실제로 움직이면 발밑에서 미끄러져 보인다. 그래서:
  - 게임에서는 이 뼈를 크기 0으로 숨긴다.
  - 대신 걷는 동안 몸 아래에 월드 고정 시럽 웅덩이(평평한 데칼 원판, 2초 뒤 사라짐)를 0.7초마다 하나씩 남긴다(§63 질문의 해결안).
- 내보내기: 기존 Idle·Walk 클립은 그대로 두고 Stomp를 더해 `MixedMonster.fbx`를 다시 내보낸다(100 MB 아래). 원본은 `_CleanupBackup/`에 백업한다.
- **걷기 동작 빨라짐(2026-11-07 확인)**: 속도가 오를 때마다 걷기 동작도 그만큼 빨라진다.
  - 측정: Walk 클립에서 발이 땅에 닿아 있는 동안 뒤로 미는 속도는 평균 1.26 m/s다(네 발 1.23~1.28). 5배 크기면 6.3 m/s이고, 이것이 재생 1배일 때 발이 미끄러지지 않는 이동 속도다.
  - 재생 배율 = 이동 속도 ÷ 6.3. 3 m/s → 0.48배(한 발 주기 약 1.0초), 7 → 1.1배, 12 → 1.9배(주기 약 0.26초).
  - 방법: Animator의 Walk 상태에 속도 배율 파라미터(`WalkRate`)를 걸고 `GiantView`가 매 프레임 넣는다. 배율이 바뀌어도 걸음 위상은 이어진다(동작이 처음부터 다시 시작하지 않음).
  - 속도가 오르는 순간 툭 바뀌지 않게, 이동 속도와 재생 배율을 함께 0.5초 동안 부드럽게 올린다. 위치 계산(경로)도 같은 곡선을 써서 발이 미끄러지지 않는다.
  - 모든 화면이 공통 시계로 같은 속도를 계산하므로, 다른 화면에서도 같은 빠르기로 보인다. 발소리·흔들림은 걸음 위상에 맞춰 함께 빨라진다.
  - 손볼 것: 클립 처음과 끝 발 위치가 4~8 cm 어긋나고 loop가 꺼져 있다. Blender에서 끝 프레임을 처음과 맞추고 Unity에서 loop를 켠다(GM1·GM2).

### 64.6 밟힌 연출
- **쿠키(에이드공주 빼고)**:
  - 0.12초 동안 납작하게 눌린다(y 0.1배). 그 뒤 기존 몸 숨기기를 쓴다.
  - **구르는 부스러기**(새 `CrumbScatter`): 캐릭터 가루색으로 조각 20~28개가 나온다.
  - 바닥 평면 충돌 파티클(World 충돌, 튕김 0.3, 마찰 0.4)이 밟은 자리에서 사방으로 굴러간다(수평 3~7 m/s, 회전 360~900°/s).
  - 1.2초 뒤 멈추고, 2.5초 뒤 서서히 작아져 사라진다.
  - 소리는 기존 `CookieCrumble`과 `WitchSlam`(작게)을 쓴다.
- **에이드공주(스킨 3)**: 부스러기 없이 **분홍 슬라임만**(결정 3)(새 `SlimeSplat`)이 나온다.
  - 0.4초 동안 바닥 웅덩이가 반지름 0.3 → 2.2 m로 불규칙하게 퍼진다(테두리 흔들림 셰이더, 반짝이는 분홍 `#FF6FB5`).
  - 작은 방울 6~8개가 튀어 올라 웅덩이에 떨어진다.
  - 3초 동안 머문 뒤 0.6초에 걸쳐 줄어들며 사라진다.
  - 분홍 액체 색과 모양은 첫 화면 확인 때 사용자에게 보여 준다.
- **술래**:
  - `MonsterEscapeState`를 넓혀서 `DeathCause.Giant`도 받게 한다. 몸을 조각내 숨기고(`WitchShatter.ShatterBody`, 괴물 조각 색), 조작을 끄고, 관전으로 넘어간다.
  - 판은 계속된다. 쿠키와 거대 괴물만 남는다.
  - 결과 화면에는 "거대 괴물에게 밟힘"을 표시한다(`EscapeTextsSO`·`ResultScreenController`).
- 모든 화면이 같은 시각에 본다. `GS` 밟기 시각과 `DeathCause` 값 도착 중 먼저 오는 쪽으로 처리하고, 두 번 터지지 않게 한다.

### 64.7 마법진·등장 연출
- 새 `GiantSummonPresenter`(모든 화면, 공통 시계):
  - 마법진은 LineRenderer 두 개로 그린다. 원(점 96개)은 그린 비율만큼 점을 늘린다. 별(오각별 {0,2,4,1,3,0})은 한 획씩 이어 그린다.
  - 붉은 보라 빛 HDR 재질에 바닥 빛 원판(가산)을 겹친다.
  - 지름은 괴물 크기 × 1.3 ≈ 14 m다.
- 괴물이 나타나는 방식: Standard 재질을 Fade 모드로 바꿔 알파 0 → 1로 올리고, 동시에 2 m 아래에서 올라온다. 다 나타나면 Opaque로 되돌린다(마녀 `WitchPresenter` 페이드와 같은 방식).
- 카메라: `WitchShot`에 `GiantCircle`·`GiantReveal`을 더한다.
  - `WitchRevealCamera`가 나올 자리에서 18 m 떨어진 12 m 높이에서 마법진 가운데를 내려다본다.
  - GiantReveal 동안 괴물 머리 높이 쪽으로 천천히 올려다본다.
- 소리: 마법진은 기존 `WitchAppear`(작게)를, 다 나타났을 때는 `StWitchAppear` 스팅어를 쓴다. 새 소리를 원하면 나중에 바꾼다.

### 64.8 설정·데이터
- `GameSettingsSO`(`Assets/03. SO/`): `giantSpawnChance 0.3`, `giantScale 5`, `giantBaseSpeed 3`, `giantSpeedStep 1`, `giantSpeedSteps 10`, `giantStompRadius 3.5`, `giantStompTrigger 6`, `giantSpawnMinDistance 25`.
- 새 SO `GiantVisualsSO`: 모델 프리팹·마법진 재질·슬라임 색·부스러기 설정.
- 새 프리팹 `Assets/04. Prefabs/Giant/Giant_MixedMonster.prefab`: 스케일 5, Animator(Idle·Walk·Stomp), `GiantView`. 씬마다 두지 않고 `EscapeManager`가 판 시작 때 만든다.
- `NetKeys`: `GiantSpawn`·`GR`·`GS`. 방 속성 권한(`AuthorityProps`/`RoomPropertyGuard`) 목록에 넣고, 판이 끝나면 지운다(`RoundStateResetter`).
- `DeathCause.Giant = 3`.

### 64.9 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| GM0 | 계획(이 절) | ✅ |
| GM1 | Blender(실시간): FBX 들여오기 → Stomp 동작 → 미리보기 렌더 → 사용자 확인 → 내보내기 | ✅ (64.11) |
| GM2 | Unity 가져오기: 클립 3개(Idle·Walk loop, Stomp), 설정 에셋 `GiantSettings`(모델·클립), 5배 크기·Puddle 뼈 숨김은 `GiantPresenter` | ✅ |
| GM3 | 거대 괴물 NavMesh 굽기(맵 5개)와 통행 그림 | ✅ |
| GM4 | `GiantRules`·`GiantState`·`GiantBrain`(방장: 등장 주사위·자리·추적·밟기 판정) + 시간표 확장 | ✅ |
| GM5 | `GiantPresenter`(경로 따라가기·동작 속도·발소리·흔들림·월드 시럽 웅덩이) | ✅ |
| GM6 | 마법진·등장 카메라(`GiantSummonCircle`, `WitchShot.GiantCircle/GiantReveal`) | ✅ |
| GM7 | 밟힘 연출: 쿠키 구르는 부스러기·에이드공주 분홍 슬라임 3초·술래 조각+관전·결과 문구 | ✅ |
| GM8 | EditMode 시험(속도표·밟기 반지름·자리 고르기·시간표·직렬화) + 전체 시험 | ✅ |
| GM9 | Play Mode 확인(진저브레드·캔디숲): 등장 연출 → 추적(건물은 돌아감·문 앞 기다림) → 지하로 층 이동 → 쿠키/에이드공주/술래 밟힘 → 마녀 도착 때 사라짐, 콘솔 오류 0 | ✅ |

### 64.10 결정(사용자, 2026-11-07)
1. 마녀 타이머 시작 때 확률로 정하고, 마녀 연출 뒤에 이어 붙인다.
2. 확률은 고정 30 %.
3. 에이드공주는 부스러기 없이 분홍 슬라임만.
4. 진저브레드 지하에도 온다. 목표는 술래를 포함한 모두를 밟아 죽이는 것이고, 걸리는 구간이 없어야 한다 → 건물·소품 통과 + 마법진 층 이동(64.4).
5. 밟는 동작에서만 죽는다.
6. 밟는 범위에 들어오면 잡힌 것이다 — 쿠키·술래 모두 그 자리에 묶여 도망치지 못하고 밟혀 죽는다(64.3).

### 64.11 GM1 결과(2026-11-07) — 빠른 내리찍기로 바꿈
- 결정 변경(사용자): "범위에 들어오면 잡혀서 묶임"(§64.3 잡힌 사람 목록·조작 잠금) 대신 **못 피할 만큼 빠르게 내리찍는다.**
  - 대상이 3 m 안에 들어오면 밟기를 시작하고, 0.4초에 발이 땅에 닿는다. 그 순간 방장이 판정한다(반지름 3.5 m + 여유 0.5 m, 잡기처럼 본 순간으로 되돌려 잼).
  - 조작 잠금·잡힌 사람 목록·탈출 요청 거절은 하지 않는다. 내리찍은 뒤 0.5초 동안은 다시 쫓지 않는다(그 틈에 도망칠 수 있음).
- Blender(사용자 화면에서 실시간): 열린 Blender에 `MixedMonster.fbx`를 들여와 `Monster_Stomp`을 만들었다(Blender MCP 소켓, `bl.py`).
  - 0.9초(28프레임 = Unity 0~27): 0~0.27초 뒷다리로 버티며 몸 앞쪽을 52°까지 들고 앞다리를 접어 올림 → 0.3초 정점 56°(앞발 높이 5배 크기 약 5 m) → 점점 빨라지며 0.4초에 두 앞발이 땅에 닿음 → 0.9초에 대기 자세로.
  - 사용자 확인 1: "조금 더 위로" → 정점 38° → 56°.
  - 사용자 확인 2: 오른쪽 앞다리 뒤틀림 → 원인: 앞발을 IK로 다리 길이보다 높이 올려 다리가 일자가 되며 허벅지가 축을 따라 비틀림(내리찍은 뒤에도 약 23°). 앞다리는 IK 대신 앞뒤로만 돌리는 직접 굽힘(허벅지·정강이), 내리찍을 때는 발이 땅(7 cm)에 닿는 각도를 계산해서 씀. 뒷다리는 IK로 땅에 붙이고 정강이·허벅지에 구워 넣음.
  - 시럽 흘러내림·스프링·꼬리는 Idle 움직임을 그대로 씀.
- 걷기·대기 반복 이음: Walk 처음·끝 발 위치가 4~8 cm 어긋났다 → 끝 12프레임을 처음 값으로 부드럽게 맞춤 → 0 mm.
- 내보내기: 원본을 `_CleanupBackup/2026-11-07/Animation/Monster/NewAnimation/MixedMonster.fbx`(+ .meta)로 백업하고 같은 자리에 다시 내보냄(34.9 MB, .meta 유지 → GUID·§63 재질 연결 그대로). 재질 이름에 `.001`이 붙어 §63 연결이 끊긴 것을 Blender에서 고쳐 다시 내보냄.
- Unity: 클립 `Monster_Idle`(5.97초, loop)·`Monster_Walk`(5.97초, loop)·`Monster_Stomp`(0.9초). 크기 1.76 × 2.05 × 2.20 m(전과 같음), 재질 6개 연결.
  - 5배 크기에서 앞발 높이: 0초 0.35~0.58 m → 0.27초 4.6~5.3 m → 0.3초 4.9~5.6 m → 0.4초 0.35 m(땅) → 0.9초 원래 자세.
  - 확인 그림: 술래·쿠키와 함께 5배 크기 Stomp(`scratchpad/gm/unity_stomp.jpg`). 콘솔 오류 0.

### 64.12 GM1 이후 추가(2026-11-07)
- 사용자 확인 3: 오른쪽 앞발이 내려찍은 뒤 흔들림 → 원인은 키 프레임마다 앞다리 각도를 따로 정해 발이 땅 위에서 최대 47 cm 미끄러진 것.
  - 13~22프레임 동안 두 앞발을 닿은 자리에 고정했다(매 프레임 다리 각도를 다시 계산). 발바닥은 대기 자세처럼 평평하게 했다.
  - 미끄러짐은 왼쪽 0.1 cm, 오른쪽 2 cm 이내가 됐다.
- 사용자 요청: Idle에 두리번거리는 동작을 넣었다. 머리만 돌려서 발은 그대로다.
  - 정면 → 왼쪽 38°(42~70프레임) → 정면 → 오른쪽 38°(112~140) → 정면(162~180). 반복 이음도 맞췄다.
- 사용자 요청: `OfflineModeBootstrap`에 시험용 칸 세 개를 넣었다.
  - "Spawn Giant" 체크박스: 체크하면 오프라인 방에서 늘 나오고, 끄면 안 나온다. 온라인은 30 %.
  - "Witch Time Seconds": 마녀 시간(초).
  - "Start Witch Timer On Hunt": 사냥이 시작되면 바로 마녀 타이머를 시작한다.
  - 이 컴포넌트는 지금 어느 씬에도 붙어 있지 않다. 시험할 맵 씬에 붙여 쓴다(붙이면 그 씬은 오프라인이 된다).

### 64.13 구현 결과(2026-11-07)
- 새 파일(`Assets/02. Scripts/Escape/Giant/`):
  - `GiantRules`: 속도표·밟기·시각표(순수 계산).
  - `GiantState`: Room Prop `Giant`, NavMesh 길 점 10개까지, 약 150 B.
  - `GiantBrain`: 방장 — 대상·길·문 앞·마법진 이동·밟기 판정, 등장 확률과 자리.
  - `GiantPresenter`: 모든 화면 — PlayableGraph로 Idle·Walk·Stomp 섞기, Walk 재생 배율 = 속도 ÷ 6.3, 솟아오름·페이드, 쿵 소리·흔들림, 걸어간 자리 시럽 웅덩이, Puddle 뼈 숨김.
  - `GiantSummonCircle`: 원 → 오각별 선.
  - `GiantDeathFx`: 구르는 쿠키색 조각, 분홍 슬라임 웅덩이.
  - `GiantNavMesh`, `GiantSettingsSO`(`Assets/Resources/Escape/GiantSettings.asset` — 모델·클립 3개·확률 0.3·슬라임 캐릭터 3).
- 에디터: `Assets/Editor/Maps/GiantNavMeshBaker.cs`(메뉴 `Tools/Maps/Bake Giant NavMesh (All Maps)`, 씬을 덧붙여 열어 굽고 닫음).
  - NavMesh 에셋은 `Assets/Maps/GiantNavMesh/<맵>.asset`.
  - 프로젝트 설정에 에이전트 종류 "Giant"를 더했다.
- 고친 파일:
  - `NetKeys`(Giant, 판 끝에 지움), `DeathCause.Giant = 3`, `RoomState.TryGetBytes`.
  - `WitchTimeline`: 거대 괴물이 나오는 판은 얼굴 다음에 `GiantCircle` 3초·`GiantReveal` 2초를 넣는다. 시작 연출 15초, 타임어택 끝도 5초 늦어진다.
  - `EscapeAuthority.StartWitchTimer`: 30 % 굴림·자리·Room Prop.
  - `WitchRevealCamera`: 마법진 위에서 내려다봄 → 땅 가까이에서 올려다봄 → 복귀.
  - `CookieLifeStatePresenter`: 밟히면 부스러기, 에이드공주는 슬라임만.
  - `MonsterEscapeState`: 밟힌 술래는 조각나 숨고, 충돌을 끄고, 관전(`SpectatorController.Init`)으로 넘어간다.
  - `GameRuleController`: 마녀가 이미 밟혀 죽은 술래의 사망 원인을 덮어쓰지 않는다.
  - `ResultScreenController`·`PlayerResultRow`: "거대 괴물에게 밟힘" 표시(프리팹 문구).
  - `EscapeManager`: 두뇌·연출을 붙인다. `OfflineModeBootstrap`.
- 통행 그림(초록 = 걸어서 감, 빨강 = 건물 안·문 앞에서 기다림, 노랑 = 떨어진 곳·마법진). 막혀서 갇히는 바깥 길은 없다.

  | 맵 | 걸어서 가는 바닥 |
  |---|---|
  | 진저브레드 지상 | 79 % |
  | 진저브레드 지하 | 74 % |
  | 캔디숲 | 74 % |
  | 저주받은 놀이공원 | 92 % |
  | 초콜릿 공장 | 82 % |
  | Test 베이커리 | 80 % |

- 시험:
  - EditMode `Request1107Tests` 14/14, 전체 376/376.
- Play Mode(진저브레드):
  - 등장: 마녀 얼굴 → 마법진(원 1.5초 → 별 1.5초, 보라 빛) → 마법진에서 솟아오름 → 복귀.
  - 추적: 속도 3 → 4 → 5(마녀 시간 60초면 6초마다).
  - 쿠키 밟힘: 2.8 m 판정, 쿠키색 조각이 흩어졌다가 약 3.5초 뒤 사라짐.
  - 에이드공주가 건물 안에 있을 때: 건물을 돌아 문 앞(문 쪽을 봄)에서 기다리다, 문밖으로 나오자 0.4초에 밟음 → 분홍 슬라임 3초.
  - 지하 대상: 지상에서 가라앉아 대상에게서 약 17 m 떨어진 지하에 솟아오른 뒤 걸어가 밟음.
  - 술래 밟힘: DeathCause 3, 몸 숨김, 조작 끔, 관전 시점으로 전환.
  - 마녀 도착 때 사라짐.
  - 시험 중 바닥 타일 그림이 충돌체보다 6 cm 위라 웅덩이·조각이 묻히던 것, 조각이 바닥을 뚫고 지하로 떨어지던 것(World 충돌 → 바닥 높이 평면 충돌)을 고쳤다.
  - 거대 괴물 NavMesh가 추가되면서 쿠키 AI 길 찾기에 "에이전트 종류를 모름" 경고 27개가 나던 것을 종류 0으로 고정해 고쳤다 → 경고·오류 0.
- Play Mode(캔디숲): 등장 → 추적(3 → 8 m/s) → 밟기 1.4 m.
- 남은 확인: 실제 멀티(여러 화면이 같은 위치·같은 밟기 시각을 보는지).

## 65 2026-11-07 거대 괴물 보완 — 텐트도 건물·벽이 막아 줌(A)·입구 기준·어그로 보완 (계획 — §66으로 일부 대체)
사용자 결정(2026-11-07):
1. 놀이공원 텐트도 건물처럼 막는다.
2. 밟기 판정은 벽이 막아 준다(A): 벽 너머 사람은 죽지 않는다.
3. 입구 기준 ①: 거대 괴물 몸이 실제로 맞는 입구(안쪽 폭 6 m 이상, 높이 10 m 이상)로만 건물에 들어간다.
4. 어그로 보완 두 가지를 넣는다.
   - 문 앞에서 10초 동안 아무도 나오지 않으면 다른 사람을 쫓는다.
   - 거리는 직선이 아니라 실제로 걸어가는 길 길이로 잰다.

계획은 MCP가 끊긴 동안 클라우드에서 쓰고, 2026-11-07 연결 뒤 Plan.md로 옮겼다.

### 65.1 지금 코드에서 확인한 것(§64 구현 기준)
- **굽기**: `GiantNavMeshBaker.IsPassable`이 다음을 길을 막지 않는 것으로 뺀다.
  - 트리거, 문짝(`InteractableDoor` 아래 충돌체), 캐릭터 몸.
  - 작은 충돌체(가로·세로 모두 5 m 미만, 높이 14 m 미만).
  - 텐트는 이 크기 안이라 소품으로 빠졌을 가능성이 크다. 근거: 놀이공원 굽기에서 소품 1078개를 통과시켰고, 통행 그림에 큰 건물 몇 개만 빨갛게 나왔다(걸어서 감 92 %).
- **입구**: 문짝을 이미 열린 것으로 보고, 에이전트 반지름 3·키 10으로 굽는다. 그래서 기준 ①은 굽기에 이미 들어 있다.
  - 진저브레드 문(6.6 × 7.6 m)은 키보다 낮아 막힌다. 다른 맵 입구는 확인하지 못했다.
- **문 앞 기다리기**: `GiantBrain.TryDoorFront`가 `InteractableDoor`만 문으로 찾는다. 텐트의 찢어진 천막 입구는 이 컴포넌트가 아닐 가능성이 크다 → 텐트 입구용 표시가 필요하다.
- **밟기 판정**: `GiantBrain.Judge`는 판정 원(반지름 3.5 m, 높이 ±3 m) 안이면 벽과 상관없이 죽인다.
  - 작은 텐트는 입구 앞에서 내리찍으면 안쪽까지 원에 들어간다 → A로 바꿔야 한다.
- **어그로**: `GiantBrain.PickTarget`(0.25초마다)의 규칙:
  - 직선 거리로 잰다. 다른 층은 +1000 m.
  - 정한 뒤 4초는 고정한다.
  - 그 뒤에는 절반 거리보다 가까운 사람이 생겨야 바꾼다.
  - 죽음·탈출·맵 떠남·퇴장이면 바로 다시 고른다.
  - 그래서 건물 안에 숨은 사람이 안 나오면 문 앞에 계속 묶일 수 있다.
- **숨는 곳 목록**: `DecoyNavMeshBaker.HidePrefixes` = `CHO_Shed`(초콜릿 공장 창고), `MO_Tent`·`CF_Tent`(텐트), `GIN_HD_`(진저브레드 숨는 건물).

### 65.2 막는 물체 규칙 하나로 합치기 — `GiantObstacles`(새 정적 클래스)
- 새 파일 `Assets/02. Scripts/Escape/Giant/GiantObstacles.cs`. 굽기(에디터)와 밟기 판정(실행)이 같은 규칙을 쓴다.
  - `Blocks(Collider c)`: 거대 괴물을 막는 벽인지.
    - 트리거·캐릭터 몸은 false.
    - 숨는 곳(이름이 `HidePrefixes`로 시작하는 뿌리 아래)은 크기와 상관없이 true — **텐트·창고도 건물**.
    - 그 밖에는 지금처럼 크기로 정한다(작은 소품은 false).
  - `IsDoorLeaf(Collider c)`: 문짝인지. 굽기에서는 열린 것으로 빼고, 판정에서는 지금 닫혔으면 벽으로 본다.
- `HidePrefixes`를 실행 코드에서도 쓰도록 `GiantObstacles.ShelterPrefixes`로 옮기고, `DecoyNavMeshBaker`는 그것을 참조한다(목록이 한 곳에만 있게).
- `GiantNavMeshBaker.IsPassable` = `!GiantObstacles.Blocks(c)`(문짝은 빼는 것 그대로).

### 65.3 입구 기준 ① 확인과 텐트 입구 표시 — `GiantEntrance`(새 컴포넌트)
- 기준 ①은 굽기에 이미 들어 있으므로 바꾸지 않는다(반지름 3 = 안쪽 폭 6 m, 키 10 m).
- 굽기 도구가 맵마다 **입구 보고**를 남긴다. 들어갈 수 있으면 그 건물 안은 거대 괴물이 따라 들어온다(벽이 막아 주지 않음).
  - 모든 `InteractableDoor`와 숨는 곳 입구마다 바깥 거대 괴물 길 → 안쪽 점 길이 이어지는지 본다.
  - 결과는 "들어감 n / 못 들어감 m"과 들어가는 입구 이름 목록이다.
- 텐트·창고 입구: 굽기 도구가 숨는 곳 뿌리마다 `GiantEntrance`를 붙이고 입구 점과 바깥 방향을 채운다.
  - 입구 찾기: 안쪽 숨을 자리(`DecoyHideSpot`)에서 바깥 10 m 점까지 쿠키 길(`DecoyNavMesh.Filter`)을 계산한다. 그 길이 숨는 곳 경계 상자를 처음 벗어나는 지점이 입구 점이고, 바깥 방향 = 그 구간 방향.
  - 문이 둘인 곳은 바깥 점을 4방향으로 잡아 서로 다른 입구를 모두 남긴다(1 m 안 중복은 합친다).
- `GiantBrain.TryDoorFront`는 문 목록으로 `InteractableDoor`와 `GiantEntrance` 입구 점을 함께 쓴다.
  - 고르는 방법은 지금과 같다: 대상에게서 쿠키 길로 가장 가까운 입구 → 바깥 거대 괴물 길 → 입구 쪽을 본다.

### 65.4 벽이 막아 줌(A) — 판정·밟기 시작
- `GiantBrain.Judge`: 판정 원 안이어도 발이 닿는 곳과 대상 사이가 벽으로 막혀 있으면 살린다.
  - 보는 선: 판정 원 가운데 + 1 m 높이 → 대상 몸 가운데(+1 m). 중간에 `GiantObstacles.Blocks` 또는 닫힌 문짝 충돌체가 있으면 막힌 것이다(`Physics.RaycastAll`, 트리거 무시).
  - 열린 입구로 바로 보이는 사람(입구에 서 있는 사람)은 막히지 않는다 → 나오는 순간·입구에 선 순간 밟힌다.
- 밟기 시작(`ShouldStomp`)에도 같은 검사를 한다. 벽 너머 사람에게는 내리찍지 않고 문 앞 기다리기로 간다(헛밟기 방지).
- 순수 판정 함수 `GiantRules.Protected(bool blocked)`는 두지 않는다. 선 검사는 씬 의존이라 Play Mode와 EditMode 장면 시험(작은 상자 벽을 만들어)으로 확인한다.

### 65.5 어그로 보완
- **길 길이로 재기**: 대상마다 비용 = 거대 괴물 길 길이(지금 자리 → 그 대상의 목표점, `NavMesh.CalculatePath` + `GiantNavMesh.Filter`) + 목표점 → 대상 직선 거리.
  - 걸어서 못 가면(다른 층·떨어진 곳) 비용 = 직선 거리 + 마법진 이동 비용. 마법진 이동 비용 = 이동 시간 5초 × 그때 속도, 최소 30 m.
  - 다른 층 +1000 m는 없애고 이 비용으로 대신한다.
  - 사람 수가 최대 5명이라 0.25초마다 길 계산 5번 — 방장에서만 한다.
  - 길 계산이 한도를 넘으면 `NavPath`처럼 이어 찾는다.
- **문 앞 10초 버티기 끝내기**: 문 앞(목표점이 입구 앞이고 대상이 건물 안)에 서서 기다린 지 `CampGiveUpSeconds = 10`초가 지나도 대상이 안 나오면, 그 사람을 "숨음 — 건너뜀"으로 표시하고 다른 사람을 고른다.
  - 표시가 풀리는 때: 그 사람이 건물 밖으로 나오면(목표점이 대상 4 m 안) 바로 풀리고 다시 대상이 될 수 있다.
  - 건너뛸 사람밖에 없으면(모두 숨음): 가장 가까운 숨은 사람의 문 앞으로 간다(10초마다 다음 숨은 사람으로 돈다).
  - **목표점이 없는 곳도 숨음으로 본다**(2026-11-07 확인): 진저브레드 시계탑 나선 내리막처럼 거대 괴물 길이 근처에 없고 문도 없는 길목에 있는 대상.
    - §64 코드는 이때 아무것도 하지 않고 서 있는다(그 자리가 사실상 숨는 곳).
    - §65에서는 가장 가까운 거대 괴물 길(같은 층 판정 없이, 높이 차이가 작은 쪽)로 다가가 기다린다. 10초 지나면 다른 사람을 쫓고, 그 사람이 길목을 벗어나면 다시 대상이 될 수 있다.
- 그대로 두는 것: 4초 고정, 절반 비용 규칙, 죽음·탈출 즉시 해제, 밟는 중 고정.
- 순수 함수로 뺀다: `GiantRules.ChooseTarget(candidates[(actor, cost, skipped)], currentActor, heldSeconds)` → EditMode 표 시험.

### 65.6 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| GT0 | 계획(이 절) | ✅ |
| GT1 | `GiantObstacles`(막는 물체·문짝·숨는 곳 목록 한 곳), `DecoyNavMeshBaker`·`GiantNavMeshBaker` 참조 바꿈 | |
| GT2 | `GiantEntrance` + 굽기 도구: 숨는 곳 입구 찾기·입구 보고(들어감/못 들어감) | |
| GT3 | 맵 5개 다시 굽기 → 통행 그림 + 입구 보고를 사용자에게 보여 줌 | |
| GT4 | `GiantBrain`: 문 목록에 `GiantEntrance`, 벽 검사(판정·밟기 시작) | |
| GT5 | `GiantBrain`: 길 길이 비용, 문 앞 10초 건너뛰기, `GiantRules.ChooseTarget` | |
| GT6 | EditMode 시험: 텐트는 막음·작은 소품은 통과, 벽 너머 살림/입구에 서면 죽음(상자 벽 장면), ChooseTarget 표(4초·절반·건너뛰기·풀림·모두 숨음), 길 비용 + 전체 시험 | |
| GT7 | Play Mode(놀이공원·진저브레드): 텐트 안 쿠키 → 입구 앞 대기, 안쪽은 안 죽음, 나오면 밟힘 / 텐트 안 쿠키 + 바깥 술래 → 10초 뒤 술래 쪽으로 / 다시 나오면 다시 대상 / 건물 뒤 사람보다 길이 짧은 사람 먼저, 콘솔 오류 0 | |
| GT8 | 계획서 결과·README | |

### 65.7 알아 둘 점
- 초콜릿 공장 창고(`CHO_Shed`)도 숨는 곳이라 같은 규칙(건물)으로 처리한다.
- 입구 기준 ①에서는 진저브레드 문(키 7.6 m)으로는 못 들어간다. 다른 맵에 큰 입구가 있으면 그 건물 안은 안전하지 않다(입구 보고로 확인).
- 텐트 사이가 좁아 막히는 구역이 생기면 마법진 이동이 맡는다(통행 그림의 노랑).

## 66 2026-11-07 거대 괴물이 건물·오브젝트를 부순다 (계획)
사용자(기획자와 협의) 요청: 거대 괴물이 지나갈 때 모든 건물과 오브젝트를 부순다. 숨는 의미가 사라진다.
- 일반 소품은 데칼로 한 번 만에 부서진다.
- 텐트 같은 오브젝트는 데칼로 두 번에 부서진다.
- 건물 오브젝트는 데칼로 네 번에 부서지고, 부서질 때는 붕괴하듯 무너진다.

결정(2026-11-07):
1. 맞는 방식 A: 소품은 걸어가며 닿기만 해도 부서진다(멈추지 않음). 텐트·건물은 멈춰서 밟기로 한 번씩 때린다(밟기 1번 = 1단계).
2. 재료 건물(룬 건물)도 부서진다. **안의 재료 꽂는 곳(받침·소켓)은 없어지지 않는다.**
3. 무너질 때 안에 있던 사람은 살아서 드러난다(B). 그 뒤 밟기에는 맞는다.
4. 부수는 대상 A: 쫓는 길에 걸리는 것을 부수고, 대상이 안에 있는 건물은 일부러 부수러 간다.
5. 주요 건물은 Blender에서 미리 조각낸 모델로 무너진다(MCP로 사용자가 실시간으로 봄).

### 66.1 §64·§65와의 관계
- §65 중 그대로 쓰는 것:
  - 막는 물체 규칙을 한 곳으로(`GiantObstacles`).
  - 벽이 막아 줌(A): 단, 벽이 서 있는 동안만 막아 준다.
  - 어그로 길 길이 비용: 부수는 시간도 비용에 넣는다.
  - 길목처럼 목표점이 없는 곳도 숨음으로 보고 10초 뒤 다른 사람을 쫓는다.
- §65 중 바뀌는 것:
  - 텐트를 막는 건물로 만드는 것 → 2단계로 부서지는 물체로 바뀐다.
  - 입구 기준 ①·입구 앞 기다리기·문 앞 10초 포기는 부서지는 건물에는 쓰지 않는다. 부서지지 않는 것(66.2 제외 목록)에만 남는다.
- §64 마법진 이동: 지상은 부수며 걸어가므로 거의 쓰지 않는다. 다른 층(진저브레드 지하)과 부서지지 않는 것으로 막힌 구역에만 쓴다.

### 66.2 무엇이 몇 번에 부서지는가
| 등급 | 맞는 횟수 | 대상 | 맞는 방식 | 마지막 연출 |
|---|---|---|---|---|
| 소품 | 1 | 등, 사탕·과자 장식, 상자 더미, 울타리 조각, 나무 등 작은 물체(가로·세로 5 m 미만 — §64 소품 기준) | 몸이 닿으면 | 데칼이 번쩍 → 조각·먼지 튀고 사라짐(코드 연출) |
| 텐트 | 2 | 놀이공원 텐트(`MO_Tent`·`CF_Tent`), 초콜릿 공장 창고(`CHO_Shed`) | 밟기 | 1번: 금 데칼·흔들림 / 2번: 천이 찢어지며 주저앉음(코드 연출 + 조각) |
| 건물 | 4 | 맵의 큰 건물 — 진저브레드 지상·지하·숨는 건물·재료 건물, 놀이공원·초콜릿 공장·캔디숲 건물 | 밟기 | 1~3번: 금 데칼이 늘고 흔들림·먼지 / 4번: Blender 조각 모델로 붕괴 |

- 부서지지 않는 것(게임 진행에 필요 — 추천안 그대로, 사용자 이의 없음):
  - 탈출구(`EscapeGate`), 스파이 로켓·로켓 자리, 술래방(왕좌 방)·`MonsterRoomGuard`, 괴물 엘리베이터.
  - 진저브레드 시계탑 몸체, 재료 상자·무지개 상자. (계단 길은 §68에서 10번에 부서지는 것으로 바뀜)
  - 바닥·맵 경계·지하 동굴 벽·배경.
- 재료 건물: 건물 몸만 부서지고, 재료 꽂는 받침(`QuadrantBuilding`의 소켓·수리 자리·상호작용·빛기둥)은 그대로 남는다.
  - 무너진 뒤에도 쿠키가 재료를 꽂고 수리할 수 있다.
  - 굽기 도구가 소켓 쪽 오브젝트를 "부서지지 않음"으로 표시한다.

### 66.3 부서지는 물체 표시와 상태 공유
- 새 컴포넌트 `Destructible`: 등급(소품·텐트·건물), 번호(맵 안에서 고정), 경계 상자, 조각 모델(건물만).
  - 에디터 도구가 맵마다 붙이고 번호를 매긴다(계층 경로 순서 — 모든 화면이 같은 번호).
  - 재료 건물 소켓 같은 제외 부분은 `DestructibleKeep`으로 표시해 함께 숨겨지지 않게 한다.
- 상태: Room Prop `GD`(byte[]) 하나.
  - 물체마다 맞은 횟수(2비트: 0~3, 부서짐 = 등급 횟수).
  - 800개면 약 200 B. 방장만 쓰고, 바뀐 것만 모아 0.1초마다 보낸다(§44 AI 경로와 같은 방식).
- 화면: 값이 오르면 그 단계 연출(데칼·흔들림·붕괴). 늦게 들어온 사람은 연출 없이 최종 상태로 맞춘다.
- 판이 끝나면 지운다(`NetKeys` 표에 Round로).
- 무너진 물체는 충돌체를 끈다. 쿠키·술래도 잔해 자리를 지나갈 수 있다. 큰 잔해 더미만 낮은 충돌체로 남길지는 GD6에서 본다.

### 66.4 거대 괴물 두뇌
- 거대 괴물 NavMesh를 다시 굽는다: 부서지는 물체(소품·텐트·건물)는 없는 것처럼 빼고 굽는다(안쪽 바닥까지 길). 부서지지 않는 것(66.2 제외)만 막는다.
  - 그래서 길은 건물을 가로지르는 직선에 가깝다.
- 걷는 동안(방장):
  - 몸 앞 부채꼴(몸 폭 9 m, 앞 4 m)에 서 있는 소품 → 닿은 순간 1단계(부서짐). 멈추지 않는다.
  - 서 있는 텐트·건물 → 그 앞에서 멈춰 그쪽을 보고 밟기(0.9초 + 0.3초)를 반복한다. 밟을 때마다 1단계, 다 부서지면 계속 걷는다.
  - 건물 4번 ≈ 5초, 텐트 2번 ≈ 2.5초.
- 밟기 하나가 물체와 사람을 함께 맞힌다.
  - 사람 판정은 §65 A: 아직 서 있는 벽 너머 사람은 살고, 입구에 서 있거나 이미 무너진 곳에 있는 사람은 죽는다.
  - 마지막(붕괴) 단계 밟기에서 안에 있던 사람은 살아서 드러난다(결정 3). 판정 순서 = 사람 판정 먼저(벽이 아직 있음) → 붕괴.
- 대상이 건물 안이면 그 건물로 가서 부순다(결정 4). 문 앞 기다리기는 하지 않는다.
- 어그로 비용 = 길 길이 + 길 위에서 부숴야 할 텐트·건물의 남은 단계 × 밟기 시간 × 그때 속도.
  - 4초 고정·절반 비용 규칙은 그대로다.
  - 부서지지 않는 곳(시계탑 길목·술래방 등)에 숨은 사람에게만 10초 포기를 쓴다(§65).
- 부서지는 수 제한: 동시에 붕괴 연출 최대 3채. 더 오면 다음 프레임으로 미룬다(성능).

### 66.5 데칼(금 간 자국)
- 프로젝트는 기본 렌더 파이프라인이라 데칼 기능이 없다 → 물체 표면에 붙이는 얇은 판(메시 데칼)을 코드로 만든다.
  - 밟은 쪽에서 물체로 광선을 쏴 맞은 면에 붙인다. 단계마다 1~3장, 크기는 물체 크기에 맞춘다.
- 금 간 텍스처: Blender에서 3단계(작은 금 → 넓게 퍼진 금 → 깨져 떨어진 구멍 가장자리)를 만든다. 알파·노멀 포함, 1024 px, `Assets/Textures/Giant/`.
- 소품(1단계)은 0.1초 번쩍인 뒤 바로 부서진다. 데칼은 짧게만 보인다.

### 66.6 붕괴 연출
- **주요 건물(Blender 미리 조각, 결정 5)**:
  - 대상(GD1에서 맵별 목록 확정): 진저브레드 지상 5종·숨는 건물 6종·지하 5종·재료 건물 4종(+ 중립), 놀이공원 재료 건물 4종 + 큰 건물, 초콜릿 공장 건물 8종, 캔디숲 큰 건물.
    - 같은 모델은 한 번만 조각낸다.
  - 방법(Blender MCP, 사용자가 실시간으로 봄):
    - 건물 메시를 보로노이로 30~60조각 낸다(Cell Fracture 애드온 또는 bmesh 자르기). 안쪽 면은 같은 텍스처의 어두운 단면 재질.
    - 재료 건물은 소켓 부분을 조각에서 뺀다.
    - 첫 건물 하나를 먼저 보여 드리고 승인받은 뒤 나머지를 한꺼번에 한다.
  - 내보내기: `<원본>_Fractured.fbx`(100 MB 아래), 원본 텍스처 공유.
  - Unity: 붕괴 순간 원본을 숨기고 조각 프리팹을 같은 자리에 켠다.
    - 조각은 화면마다 따로 물리로 무너진다(겉모습만이라 화면마다 조금 달라도 됨 — 판정에는 쓰지 않음).
    - 아래층부터 순서대로 풀어 주저앉는 느낌을 낸다. 먼지 기둥·흔들림·소리(`WitchShatter`).
    - 4초 뒤 작은 조각은 가라앉아 사라지고, 큰 잔해 몇 개만 바닥에 남는다.
- **소품·텐트·조각 모델이 없는 건물(코드 연출)**: 흔들림 → 기울며 가라앉음 → `WitchShatter` 조각·먼지(마녀 피날레 박살 재사용).
- 성능: 조각·먼지 재사용(풀링), 동시 물리 조각 최대 200개, 멀리(60 m 밖)서는 조각 대신 가라앉기만 한다.

### 66.7 확인할 것(GD1, Unity 연결 뒤)
- 맵마다 소품이 하나씩 따로 떨어진 물체인지, 여러 개가 합쳐진 덩어리인지.
  - 덩어리면 그 덩어리가 한꺼번에 부서진다 → 필요하면 나눌지 사용자에게 묻는다.
- 등급별 개수, 주요 건물 목록(모델 종류별), 재료 건물 소켓 오브젝트 구조, 제외 목록이 맵마다 맞는지.
- 결과는 맵별 표와 그림으로 보여 드리고, 승인 뒤 진행한다.

### 66.8 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| GD0 | 계획(이 절) | ✅ |
| GD1 | Unity: 맵별 부서지는 물체 조사(등급·덩어리 여부·주요 건물 목록·소켓 구조·제외 목록) → 사용자 확인 | ✅ (66.9) |
| GD2 | Blender(실시간): 첫 주요 건물 조각내기 → 사용자 승인 → 나머지 주요 건물 조각·내보내기 | ✅ (66.10) |
| GD3 | 금 간 데칼 텍스처 3단계(Blender) | ✅ (66.11) |
| GD4 | Unity: `Destructible`·`DestructibleKeep`·에디터 표시 도구(번호·등급·조각 모델 연결), Room Prop `GD`, 상태 공유·늦게 들어온 사람 맞춤 | ✅ (66.11 — 씬 표시 대신 규칙 에셋으로 모든 화면이 같은 번호) |
| GD5 | 거대 괴물: NavMesh 다시 굽기(부서지는 것 뺌), 걸으며 소품 부수기, 멈춰 밟아 텐트·건물 부수기, 사람 판정(A, 붕괴 땐 살아서 드러남), 어그로 비용, 10초 포기는 부서지지 않는 곳만 | ✅ (66.11, 10초 포기 66.12) |
| GD6 | 연출: 메시 데칼, 소품 부서짐, 텐트 주저앉음, 건물 조각 붕괴(아래부터), 잔해, 풀링·거리별 줄임, 소리·흔들림 | ✅ (66.11) |
| GD7 | 재료 건물: 몸만 부서지고 소켓·수리·빛기둥은 남는지, 무너진 뒤 수리 가능한지 | ✅ (66.11) |
| GD8 | EditMode 시험(등급별 횟수·상태 직렬화·제외 목록·소켓 남음·어그로 비용·벽 판정) + 전체 시험 | ✅ Request1108Tests 10/10, 전체 386/386 |
| GD9 | Play Mode(맵 4개): 지나가며 소품 부서짐, 텐트 2번, 건물 4번 붕괴, 안의 사람 살아서 드러남 → 다음 밟기에 죽음, 재료 건물 소켓 남음, 진저브레드 지하 마법진, 성능(프레임), 콘솔 오류 0 | ✅ (66.11) |
| GD10 | 계획서 결과·README | ✅ |

## 67 2026-11-07 게임 전체 흐름 문서 대조 — 수치 확정 ✅
사용자가 쓰는 "게임 전체 흐름" 기획 문서(목적·역할·로비·상자·도구)를 게임과 대조했다. 저장소 `Zoselro/3DTagOfChaos`(11-06 커밋)의 `Assets/03. SO/Escape/Tools/*.asset`과 §45·§59·§61 결과로 확인했다.

### 67.1 결정(2026-11-07)
- 뿅망치는 지금 값 **3초를 유지**한다(문서 초안의 1.5초는 쓰지 않는다). 대상은 생존자·스파이(쿠키)뿐이고 술래에게는 효과가 없다(§59).
- 쿠키 스케이트는 지금 값을 유지한다: **5초 동안 이동 속도 2배, 1회용**.
- 인원은 4~5인(문서 수정본과 게임이 같다).
→ 게임 코드·설정 변경 없음. 문서만 이 값으로 맞춘다.

### 67.2 문서에 쓸 도구 수치(게임 현재 값)
| 도구 | 사거리 | 쿠키 기절 | 술래 | 재사용 대기 | 효과 |
|---|---|---|---|---|---|
| 뿅망치 | 5 m | 3초 | 효과 없음 | 3초 | |
| 스턴건 | 20 m | 2초 | 1.5초 기절 | 3초 | 술래를 맞히는 유일한 도구 |
| 물풍선 | 10 m | 5초 갇힘 | 효과 없음 | 3초 | |
| 쿠키 스케이트 | — | — | — | — | 5초 동안 속도 2배, 1회용 |
| 목소리 녹음기 | — | — | — | — | 내 AI가 30초 동안 내 목소리로 말함 |
| 호박 마차 | — | — | — | — | 고른 지점으로 이동 |
| 헬리콥터 모자 | — | — | — | — | 날아서 맵 밖으로 탈출 |
| 해체 도구(스파이) | — | — | — | — | 수리된 건물의 재료를 빼냄 |
| 소음 폭탄(술래) | 4 m | 2초 | — | — | 건물 옆 설치, 수리 시작 때 터짐 |

- 뿅망치·물풍선 설정 파일에는 술래 기절 값(3초·5초)이 남아 있지만, §59 코드(`ToolSO.CanHitMonster` — 스턴건만)로 막혀 실제로는 효과가 없다.
  - 정리할지(값을 0으로)는 다음 Unity 작업 때 정한다 — 동작은 같다.

### 67.3 남은 것
- 문서 6번 이후 항목(맵·마녀·거대 괴물·결과 등)을 받으면 같은 방식으로 대조한다.
- 거대 괴물은 저장소(11-06)에 아직 없다(§64는 Unity에만 있음). 문서 수치는 §64·§66 결정값으로 쓴다: 30 % 등장, 속도 3에서 (마녀 시간 ÷ 10)마다 +1, 0.4초 빠른 밟기, 소품 1번·텐트 2번·건물 4번 부숨.

## 68 2026-11-07 기획 개편 — 새 도구·술래 스킬·거대 괴물 계단 부수기 (계획 확정)
기획자와 정리한 "게임 전체 흐름" 문서를 지금 게임·저장소(11-06)·§64~§67과 대조했다.
- 같은 부분: 역할 4가지, 로비, 상자, 마녀 타임, 탈출 순서, 거대 괴물 대부분. 저장소 상자 목록 기준으로 스파이 무작위 도구 = 스턴건·뿅망치·물풍선, 쿠키 아이템 = 스케이트·호박 마차·녹음기.
- 아래는 새로 만들거나 바뀌는 것이다.

### 68.1 결정(2026-11-07)
1. 뿅망치는 3초 기절(§67 그대로, 문서의 1.5초는 3초로 고침).
2. **섬광탄**: 시야 방해 + 3초 기절, **술래도 포함**.
   - 지금 술래를 기절시키는 것은 스턴건(1.5초)뿐이다(§59). 섬광탄은 두 번째 예외가 된다(`ToolSO.CanHitMonster`에 섬광탄 추가).
3. 거대 괴물은 텐트·건물을 **밟기로** 부순다(건물 4번 — §66 그대로).
4. 층마다 괴물 1마리(총 2마리)는 **철회**한다. 거대 괴물은 1마리이고, 다른 층은 원래대로 마법진 이동(§64).
5. 계단 부수기는 넣는다. 진저브레드 시계탑 계단 길목에서 버티면 거대 괴물이 계단을 **10번** 밟아 부순다.
   - 그 뒤 지상·지하가 끊겨 지하 재료 건물(UQ1·UQ4)·탈출구에 갈 수 없게 되는 것은 **허용**한다(사용자: "어쩔 수 없다").
   - 거대 괴물은 마법진으로 계속 오간다.

### 68.2 새로 만드는 것
| 기능 | 누가 | 내용 | 비고 |
|---|---|---|---|
| 권투 글러브 | 생존자(상자) | 쿠키끼리만 때림(술래 제외). 맞을 때마다 0.2초 멈칫, 3초 안에 3번 맞으면 쓰러져 3초 기절 | 뿅망치 판정·기절 구조 재사용 |
| 섬광탄 | 생존자(상자) | 던져서 터지는 범위 안 모두(술래 포함) 화면 하얗게 + 3초 기절 | 화면 섬광(`CutsceneFade` 비슷한 흰 판), 범위·던지는 거리는 물풍선 조준 재사용 |
| ~~콜라 대포~~ | — | 만들지 않는다. 기획 문서의 콜라 대포 자리는 지금의 **호박 마차**(1초 뒤 맵 안 무작위 지점으로 순간이동)로 대신한다(2026-11-07 확정) | 변경 없음 |
| 수색 폭탄 | 술래(스킬) | 범위 안 **진짜** 사람만 기침(소리·몸짓) → 복제 AI와 구별 | AI는 기침하지 않음 |
| 앞 돌진 | 술래(스킬) | 순간적으로 앞으로 돌진해 붙잡음 | 지금 촉수 돌진(`MonsterTentacleDash`)과 같음 — 새로 만들지 않음 |
| 사이렌 함정 | 술래(스킬) | 건물에 설치. 걸리면 큰 소리와 함께 건물 전체가 큰 빼빼로 철창에 갇힘. 안의 생존자는 키 연타 게이지로 부숨 | 소음 폭탄을 대신함(소음 폭탄 삭제). 철창 모델(Blender) 필요 |
| 계단 부수기 | 거대 괴물 | 계단 길목에 있는 대상 → 계단을 10번 밟아 부숨 → 계단 충돌체 끔·붕괴 연출 | §66 부서지는 물체에 "계단" 등급(10번) 추가. 시계탑 몸체는 남기고 계단 길만 부서짐 |

### 68.3 확인할 것(사용자)
1. 콜라 대포는 **만들지 않고 호박 마차로 대신한다**(2026-11-07 확정). 호박 마차는 지금 그대로: 쓰면 연기 뒤 1초 만에 맵 안 무작위 지점(바닥 있고 술래방 밖·빈 곳)으로 순간이동.
2. 사이렌 함정은 소음 폭탄을 **대신한다**(2026-11-07 확정).
3. 앞 돌진은 지금의 촉수 돌진(`MonsterTentacleDash`)과 **같다**(2026-11-07 확정) → 새로 만들지 않고, 붙잡기로 이어지는지만 확인한다.
4. 권투 글러브는 **3초 안에 3번** 맞으면 쓰러져 3초 기절(2026-11-07 확정).

### 68.4 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| GP0 | 계획(이 절) | ✅ |
| GP1 | 68.3 확인 | ✅ (4건 모두 확정) |
| GP2 | 섬광탄(던지기·범위·흰 화면·3초 기절, 술래 포함) | ✅ (68.5) |
| GP3 | 권투 글러브(멈칫·연속 맞음 → 쓰러짐 3초) | ✅ (68.5) |
| GP4 | 콜라 대포 — 2026-11-08 다시 넣음(68.6): 정해진 자리에 설치 → 보는 방향 멀리 포물선으로 날아감(도망용, 맵 밖으로 나가지 않음). Blender 모델 사진 먼저 → 승인 뒤 구현 | 진행 중(모델) |
| GP5 | 술래 스킬: 수색 폭탄(진짜만 기침)·앞 돌진(촉수 돌진 확인만)·사이렌 함정(소음 폭탄 대체 — 철창 모델·연타 게이지) | ✅ (68.5) |
| GP6 | 계단 부수기(§66과 함께 — 10번, 지상·지하 끊김 허용) | ✅ (§66.12) |
| GP7 | 상자 목록·스킬 UI·텍스트(`EscapeTextsSO`)·키 설정·전용 소리 | ✅ (68.5 — 상자·스킬 칸·문구·키·모델·아이콘, 68.6 — 전용 소리 5종) |
| GP10 | 임시 상자·원통 아이템 모델을 Blender 모델로(해체·스케이트·호박 마차·녹음기·헬리콥터 모자·사이렌 함정·수색 폭탄) + 사진 | ✅ (68.6) |
| GP8 | EditMode 시험 + Play Mode(새 도구·스킬 각각) + 콘솔 0 | ✅ (68.5) |
| GP9 | 계획서 결과·README | ✅ |

### 66.9 GD1 조사 결과(2026-11-07)
- 소품은 4개 맵 모두 물체마다 따로 떨어져 있다 → 물체 단위로 부술 수 있다. 덩어리는 맵 밖 배경·바닥뿐이고, 둘 다 부수지 않는다.
- 맵별 대상:

| 맵 | 건물(4번, Blender 조각) | 텐트 등급(2번) | 소품(1번) |
|---|---|---|---|
| 진저브레드 | 재료(룬) 건물 4(같은 모델), 지상 5종(`GIN_BLD_` 사탕지팡이·방앗간·초코·해골가마솥·톱니), 숨는 4종(`GIN_HD_` 홀리데이·머그하우스·풍차·마녀 찻주전자), 지하 5종(`GIN_UG_` 마카롱·비뚤어진 초코·검껌 요새·사탕지팡이·톱니바퀴 문) = 15종 | — | 울타리 203, 길 장식 84, 사분면 소품 157, 배경 나무 32 + 시계탑 계단 10번(§68) |
| 놀이공원 | 재료 건물 4종(`CUR_Bld_`), **놀이기구 4개**(회전목마·바이킹·자이로드롭·롤러코스터, 2026-11-07 사용자: 부서지게) | 텐트(`MO_Tent`) 16 | 깃발 줄 48, 울타리 274, 사분면 소품 약 140, 분수 4 |
| 초콜릿 공장 | 재료 건물 4종(`CHO_Bld_`), **랜드마크 4개**(가마솥·공장·톱니공장·초코바, 가로 40~130 m — 사용자: 무너지게) | 창고(`CHO_Shed`) 48 | 울타리 280, 길 장식 133, 사분면 소품 약 170 |
| 캔디숲 | 재료 건물 4종(`CF_Bld_`), 오두막·가게 2종, 몬스터 하우스 1종(가장자리 22채) | 텐트(`CF_Tent`) 21 | 나무 63, 울타리 146, 길 장식 116, 사분면 소품 약 25 |

- 주요 건물 조각 모델: 약 34종 + 놀이기구 4 + 랜드마크 4 = 약 42종(같은 모델은 한 번만).
- 큰 나무(6 m 넘음)도 자연물이라 소품(1번).
- 롤러코스터 입구는 탈출구라 놀이기구를 부숴도 남긴다.
- **재료 꽂는 곳은 어느 건물(랜드마크 포함)에서도 부서지지 않는다**(2026-11-07 사용자 재확인). 조각에서 빼고 `DestructibleKeep`으로 남긴다.

### 66.10 GD2 결과(2026-11-07) — 주요 건물 조각 38종
- 흐름: Unity `FractureSourceExporter`(에디터)가 게임 속 모양 그대로 OBJ+MTL로 내보냄(건물 뿌리 기준, 문짝은 `Door_n` 따로, `Socket_`·`ESC_Glow`·`Repair_Point`·`COL_`·`LIGHT_` 빼고) → Blender가 합치고 면 12만 개 이하로 줄인 뒤 Voronoi 조각(30~60개, 크기 비례)·잘린 면은 맵별 속살 색 재질(`M_Fracture_Inner_*`)·조각마다 중심 원점 → `Assets/09. Environment/Fractured/<이름>_Fractured.fbx` → Unity 가져오기(원래 재질에 이름으로 다시 연결, 애니메이션 없음).
- 결과: 진저브레드 15·놀이공원 8(재료 건물 4 + 회전목마·바이킹·자이로드롭·롤러코스터)·초콜릿 공장 8(재료 건물 4 + 랜드마크 4)·캔디숲 7(재료 건물 4·몬스터 하우스·오두막·가게) = **38종**, 조각 19~61개, 재질 연결 누락 0, 크기 = 원본과 같음.
- 재료 꽂는 곳(`Socket_*`)·빛·수리 자리는 조각에 들어가지 않음(무너진 뒤에도 그대로 남김 — GD5에서 원본에서 떼어 둠). 랜드마크 4개에는 꽂는 곳이 없음.
- 고친 것: ① 처음 면 1만 6천 개 기준은 큰 건물(35~85만 면)을 1~4 %로 줄여 조각이 파편처럼 보임 → 12만 개로 올려 38종 모두 다시 만듦. ② UV 없는 메시(캔디숲 몬스터 하우스 바닥)가 끼면 뒤 메시 텍스처 번호가 밀리던 내보내기 버그 → v/vt/vn 번호를 따로 셈(`FractureSourceExporter`), 몬스터 하우스 다시 만듦. 나머지 37종은 번호가 맞았음(확인).
- 확인 그림: 맵별 Unity 렌더(조각 사이를 조금 벌림) 4장을 사용자에게 보냄.

### 66.11 GD3~GD10 결과(2026-11-07)
- **GD3 금 간 데칼**: Blender(numpy)로 3단계(작은 금 → 퍼진 금+고리 금 → 깨진 구멍) 색(알파)·노멀 1024 px → `Assets/Textures/Giant/T_GiantCrack_1~3(_N).png`, 재질 `Assets/Materials/Giant/M_GiantCrack_1~3`(Standard Fade + 노멀 — 에셋이라 빌드에 셰이더 변형이 들어감).
- **GD4 표시·상태 공유** (`Assets/02. Scripts/Escape/Giant/`):
  - 계획의 "씬에 컴포넌트 붙이기" 대신 **규칙 에셋** `DestructionRulesSO`(Resources/Escape/DestructionRules)로 모든 화면이 같은 순서(계층)로 고른다(`DestructibleCatalog`) — 맵을 다시 만들어도(MapSceneBuilder) 그대로 맞는다. 묶음(Buildings·Landmarks·Rides·Edge·Quadrant_* 등)·텐트 이름(MO_Tent·CF_Tent·CHO_Shed)·부서지지 않는 것(시계탑·탈출구·롤러코스터 입구·엘리베이터·재료 상자)·남기는 부분(Socket_·ESC_Glow·Repair_Point)·조각 모델 38종·데칼 재질. 갱신 메뉴 `TagOfChaos/Giant/Refresh Destruction Rules`.
  - 맵별: 진저브레드 638(소품 618·건물 20), 놀이공원 581(557·텐트 16·건물 8), 초콜릿 공장 637(581·창고 48·건물 8), 캔디숲 411(362·텐트 21·건물 28). 건물은 모두 조각 모델과 짝지어짐.
  - 상태: Room Prop `GD`(byte[], 물체마다 4비트, 최대 319 B, 판마다 지움) — 방장만 쓰고 0.1초마다 모아 보냄(`DestructionNet`), 늦게 들어온 화면은 연출 없이 최종 상태.
- **GD5 거대 괴물** (`GiantDestruction`·`GiantBrain`):
  - 거대 괴물 NavMesh를 부서지는 물체를 빼고 다시 구움 → 걸을 수 있는 곳 95~100 %(건물을 가로질러 감).
  - 걷는 동안 몸 앞 상자(폭 9 m)에 닿은 소품은 바로 부서짐, 앞을 막는 텐트·건물은 멈춰 밟음(1번 = 1단계), 밟은 자리 둘레 소품도 함께.
  - 사람 판정: 서 있는 텐트·건물 안은 살고(붕괴 밟기도 판정 먼저), 무너진 뒤 드러난 사람은 다음 밟기에 죽음. 어그로: 숨은 건물의 남은 단계 × 밟기 시간 × 속도를 거리에 더함.
- **GD6 연출** (`DestructionPresenter`): 맞을 때 밟힌 쪽 표면에 금 데칼 + 흔들림 + 먼지 / 소품: 부풀었다 사라지며 그 재질 조각·먼지 / 텐트: 기울며 주저앉음 / 건물: 원본을 숨기고 조각 모델을 같은 자리에 켜 **아래부터** 떨어뜨림(물리 엔진 없이 자체 낙하), 4초 뒤 큰 잔해 8개만 남고 나머지는 가라앉음, 바닥에는 조각 단면 색의 들쭉날쭉한 잔해판(건물 바닥까지 숨겨 맵 바탕이 드러나던 것 가림). 동시 붕괴 3채, 60 m 밖은 조각 없이 먼지만, 조각 풀링(최대 120).
- **GD7 재료 건물**: 무너져도 재료 꽂는 곳(소켓)·빛기둥·수리 자리(`RepairPoint`)는 남음 — 수리는 거리로 재므로 무너진 뒤에도 그대로 수리 가능.
- **GD9 Play Mode**(오프라인, 쿠키를 건물 안에 숨기고 거대 괴물 소환):
  - 놀이공원: 재료 건물 4·롤러코스터·바이킹·텐트를 부숨, 수리키트 건물 안 쿠키는 4번 밟기 동안 살고 무너진 뒤 다음 밟기에 죽음.
  - 진저브레드: 지상 → 마법진으로 지하 → 마카롱 오두막 4번 붕괴 → 드러난 쿠키 죽음.
  - 초콜릿 공장: 창고 2채(2번씩) 지나 마카롱 휠 붕괴 → 쿠키 죽음. 캔디숲: 텐트 1채 지나 재료 건물 붕괴 → 쿠키 죽음.
  - 프레임 중앙값 7~10 ms(상위 5 % 9~13 ms), 오류 0(경고는 시험용 순간이동에 대한 NetGuard뿐).
- 고친 것: 꺼진·방금 켜진 렌더러의 경계(원점 빈 상자)가 건물 상자를 키워 옆 건물 안으로 잘못 판정 → 켜진 렌더러만·빈 상자 빼고 재고, 서 있는 동안 2초마다 다시 잼(룬 색 변형이 판의 재료가 정해진 뒤 바뀜).
- 남은 것: 멀티(여러 화면) 확인. (계단 10번·10초 포기는 §66.12에서 끝남)

### 66.12 계단 10번 부수기(§68 GP6)·10초 포기(§65) 결과(2026-11-08)
- 2026-11-08 사용자 요청: "§68 계단 10번 밟아 부수기(GP6), 10초 포기 규칙 적용해줘".
- 고친 것: 진저브레드 나선 내리막(`Helix_0/1`)이 소품(1번) 등급으로 잡혀 거대 괴물이 스치기만 해도 계단이 부서질 수 있었다 → 새 등급 **계단(10번)**.
- **계단(10번)**:
  - 규칙 에셋에 `stairsPrefixes = Helix_`, 이어진 몸체 `GIN_ClockTower`(30 m 안 가장 가까운 것). 계단 구역 = 나선 내리막 + 이어진 시계탑 몸체(그 안 계단 경사에 숨은 사람도 계단에 있다고 봄).
  - 지나가다 닿아서는 부서지지 않는다(몸 앞 검사에서 뺌). 대상이 계단 구역에 있을 때만 거대 괴물이 구역 옆(같은 층 거대 괴물 길)으로 가서, 몸에서 구역까지 약 8 m 안이면 계단을 밟는다(1번 = 1단계, 금 데칼 3단계로 나눠 보임).
  - 서 있는 동안 계단 구역 안 사람은 산다. 10번째에 충돌체·모습을 끄고 그 재질 조각·먼지·소리 → 지상·지하가 끊긴다(허용, 거대 괴물은 마법진으로 계속 오감).
  - 거대 괴물 NavMesh에서는 계단이 계속 막는 물체(다시 구움: 진저브레드 지상 98 %·지하 92 %).
- **10초 포기**(`GiantPatience`): 대상에게 갈 수도 부술 것도 없이 목표점(또는 계단 옆)에서 10초 기다리면 그 사람을 15초 동안 빼고 다른 사람을 쫓는다. 그 사람이 6 m 넘게 움직이면 바로 다시 쫓는다. 걷거나 밟으면 기다린 시간이 처음부터.
- 시험: Request1108Tests 13/13(계단 10번·구역·밟는 거리, 10초 포기·움직이면 다시·시간 지나면 풀림, 진저브레드 나선 2개 = 계단 + 시계탑 연결), 전체 389/389.
- Play Mode(진저브레드, 쿠키를 11시 시계탑 안 계단에 숨김): 거대 괴물이 시계탑 옆 지상에서 계단을 1/10 → 10/10 밟아 무너뜨림 → 쿠키는 부서지지 않는 시계탑 몸체 안에 남아 갈 수 없음 → 10초 뒤 포기(쿠키 생존). 오류·경고 0, 프레임 중앙값 11 ms.


### 68.5 GP2·GP3·GP5 결과(2026-11-08)
- 2026-11-08 사용자 요청: "GP2 ~ GP5를 구현시작해줘"(GP4 콜라 대포는 만들지 않음 — 호박 마차 유지).
- **GP2 섬광탄**(`ToolKind.Flashbang`, 쿠키 상자, 1회): 물풍선처럼 앞으로 던져(대상이 있으면 그쪽, 12 m) 방장이 정한 시각에 터지고, 터진 자리 반경 6 m 안 모두(**술래 포함**, 던진 사람 제외) 3초 기절. 모든 화면에 흰 빛(구·점광원), 맞은 사람 본인 화면은 0.8초 완전히 하얗다가 남은 시간 동안 걷힘(`FlashbangFx`). 술래를 맞히는 도구 = 스턴건·섬광탄(`ToolSO.CanHitMonsterKind`).
- **GP3 권투 글러브**(`ToolKind.BoxingGlove`, 쿠키 상자, 10회·0.5초 간격): 뿅망치처럼 휘둘러 0.15초에 앞 2.6 m·45° 안 가장 가까운 쿠키 한 명(술래 제외). 방장이 연타를 센다(`GloveCombo`): 한 대 = 0.2초 멈칫(별 없음, 아이템 안 떨어뜨림), **3초 안 3대 = 쓰러져 3초 기절**(별·손에 든 것 떨어뜨림).
- **GP5 술래 스킬**:
  - 수색 폭탄(`EscapeOp.SearchBomb`, 새 키 `MonsterSearch` = R, 쿨타임 25초): 보는 쪽 10 m 앞에 던지면 반경 12 m 안 **진짜 사람(쿠키·스파이)만** 기침 — 머리 위 회색 연기 3번·움찔·기침 소리, 떨어진 자리 보라 연기(`SearchBombFx`). AI(미끼)는 캐릭터가 아니라 기침하지 않는다. 스킬 칸 3번째.
  - 앞 돌진: 지금 촉수 돌진이 쿠키 앞에서 멈춰 바로 잡기 거리 안에 들어오고 E로 잡는다(GameFixPlan F1 그대로) — 코드 변경 없음.
  - 사이렌 함정(소음 폭탄 대신, 같은 Q키·한 번에 하나·20초): 근처 건물에서 수리가 시작되면 기절 대신 **건물 둘레가 빼빼로 철창**(과자 25 %·초콜릿 75 % 막대 1.5 m 간격, 보이지 않는 벽 고리 48개로 막음)에 갇히고 사이렌·비상벨·술래 화면 위치 표시. 안의 사람은 점프 키 연타(합쳐 30번)로 부순다(게이지·안내 표시), 20초 지나면 저절로 풀림(`SirenCage`·`SirenTrapPresenter`). 상태는 `EscapeState.Bomb`(Building·CagedAt·Mash, 형식 v7).
- **GP7 일부**: 쿠키 상자 비율 스케이트 5 : 호박 마차 3 : 녹음기 5 : 섬광탄 3 : 권투 글러브 4, 아이템 에셋·Blender 모델 2종(`ITEM_BoxingGlove`·`ITEM_Flashbang`)·아이콘, 문구(사이렌 함정·수색 폭탄·철창 연타), 키 설정 화면 "수색 폭탄 (술래)". 남은 것: 전용 소리(섬광·주먹·기침·사이렌 — 지금은 기존 소리로 대신).
- 시험: Request1108GpTests 6/6(술래 맞히는 도구·아이템 수치·글러브 3대·철창 풀림/안쪽·상태 왕복·키), 바뀐 결정에 맞춰 기존 시험 3건 수정(쿠키 아이템 5개, 술래 맞히는 도구, 마지막 키). 전체 EditMode 25개 클래스 394/394 통과.
- Play Mode(놀이공원, 오프라인): 섬광탄 → 술래 3초 기절·흰 화면 후 걷힘 / 글러브 3대 → 1·2대 멈칫, 3대째 쓰러짐 3초 / 수색 폭탄 → 진짜 쿠키 2명 기침 / 사이렌 함정 → 철창·게이지, 연타 30번에 부서짐, 20초 자동 풀림. 콘솔 오류 0(경고는 시험용 순간이동·한 사람이 캐릭터 여럿을 가진 시험 구성 때문).

### 68.6 2026-11-08 후속: 전용 소리 5종·콜라 대포 다시 넣음·아이템 모델
- 사용자 요청: "전용 소리 4종도 만들어서 넣어줘", "섬광은 삐~소리가 나야돼 / 마치 섬광이 맞은 듯한 소리", "펑~소리는 모두가 들을 수 있지만, 섬광에 맞은 사람들 한해서 삐~ 소리가 나오도록 해야돼", "콜라 대포를 구현을 하려고해 … 블렌더로 작업을 한 후 나한테 사진으로 보여줘".
- **섬광 소리 규칙(확정)**: 터지는 소리 `FlashBang`('펑')은 터진 자리에서 **모두가 3D로** 듣는다(35 m까지). 귀울림 `FlashRing`('삐~', 3.6 kHz 3.2초)은 **섬광에 맞은 사람 본인에게만 2D로** 난다 — 흰 화면과 같은 곳(`FlashbangFx.Blind`, `ToolHitReceiver`에서 맞은 대상의 `view.IsMine`일 때만 부른다). 옆 사람·던진 사람·안 맞은 사람에게는 '삐~'가 들리지 않는다.
- 전용 소리 5종(코드로 합성, 44.1 kHz 모노 — `Assets/10. Audio/SFX/`): `FlashBang`(607, Tool) · `FlashRing`(608, Tool, Flat2D·한 번에 1개) · `GlovePunch`(609, Tool — 글러브가 맞을 때 '퍽', 18 m) · `Cough`(219, Character — 수색 폭탄 기침 '콜록콜록', 14 m) · `SirenAlarm`(518, Escape — 철창에 갇힌 건물 두 음 사이렌 1.4초마다, 8~60 m). 임시로 쓰던 PortalFlash·HammerBonk/CookieLand·CookieBreath·VikingBell 대체.
- 시험: AudioTests·EscapeTests·Request1105Tests·Request1108GpTests 통과, 컴파일 오류 0. Play Mode: 5종 모두 실제 재생(3D 4종 + 본인 2D '삐~'), 콘솔 오류·경고 0.
- **GP10 아이템 모델 7종**(Blender, 0.2~0.3 m, `Assets/09. Environment/Escape/Models/ITEM_*.fbx`): 해체 도구(드라이버 + 스패너) · 인라인 스케이트(바퀴 4) · 호박 마차(홈 8줄·금 바퀴·창) · 접착 녹음기(화면·녹음 버튼·뒤 분홍 껌) · 헬리콥터 모자(3색 조각·프로펠러) · 사이렌 함정(빨간 경광등·경고 줄무늬·확성기) · 수색 폭탄(보라 폭탄·돋보기 표시). 아이템 에셋에 모델 연결·아이콘 29개 다시 굽기, 시험 `Items_AllHaveBlenderModels`(예외 목록 없앰). EscapeTests 48/48·Request1011Tests 39/39, Play Mode 손에 든 스케이트 모델 확인·콘솔 0.
- **콜라 대포 모델 초안**(`PROP_ColaCannon`, 아직 내보내지 않음 — 사용자 확인 대기): 빨강·흰 줄무늬 도는 받침 + 박하사탕 바퀴 2 + 35° 들린 콜라병 포신(빨간 상표·흰 물결 띠·금 입구 테·입구 거품) + 뒤 병뚜껑 마개·안장 + 뒤 계단 3단. 크기 1.5 × 2.4 × 1.8 m(쿠키 2 m 기준). 포구 = 앞.
- **콜라 대포(GP4 다시 넣음)**: 정해진 자리에 설치 → 올라탄 사람이 **지금 바라보는 방향으로 가장 멀리** 포물선으로 날아간다. 목적은 탈출이 아니라 **위험에서 도망**이므로 맵 경계 안에 떨어진다. 먼저 Blender 모델 사진을 보이고 승인 뒤 구현한다. 호박 마차와의 관계(둘 다 둘지)는 구현 때 정한다.

### 68.7 호박 마차 다시 짜기 — 소환 → E로 문 열기 → 타면 문 닫힘 → 순간이동 (계획)
- 2026-11-08 사용자 요청: "호박마차는 사용하면 호박마차가 연기를 뿜으면서 소환이 되고, 상호작용 E키를 누르면 문이 열리고 플레이어가 탑승후 문이 닫힌후 텔레포트를 하는거야 그렇기때문에 호박마차는 그런식으로 모델링이 필요해" / "이를 위한 계획을 작성하고, 모델링도 블렌더 MCP를 통해 제작해줘 그리고 제작된거를 사진을 통해서 보여줘".
- 지금(§25.3 Q7): 쓰면 연기 뒤 1초 만에 맵 안 무작위 지점으로 바로 순간이동(`ToolUser` 무작위 점 → 방장 `IsValidTeleport` 확인 → `ToolHitReceiver` `TeleportAfter(1초)`). 마차 모델은 없고, 손에 드는 작은 호박(`ITEM_Pumpkin`)만 있다.
- 바뀌는 흐름:
  1. **사용**(클릭): 내 앞 약 2.5 m 바닥에 호박 마차가 **연기를 뿜으며 소환**된다(모두에게 보임, 방장이 자리를 확인 — 바닥 있고 끼지 않는 곳, 안 되면 사용 거절·아이템 그대로).
  2. **E 상호작용**(문 앞 2 m): 문이 바깥으로 **열린다**(경첩 회전 약 0.4초).
  3. **탑승**: 플레이어가 마차 안 의자 자리로 들어가고(조작 잠금·몸 숨김), 문이 **닫힌다**(약 0.4초).
  4. **순간이동**: 문이 닫히고 약 0.5초 뒤 마차가 다시 연기를 뿜으며 사라지고, 플레이어는 맵 안 무작위 지점(지금 규칙 그대로)에 연기와 함께 나타난다.
- 정할 것(기본안 — 사용자 확인 필요):
  1. 탈 수 있는 사람: **소환한 사람만**(기본안). 다른 쿠키가 E를 눌러도 반응 없음.
  2. 소환 뒤 타지 않으면: **10초 뒤 연기와 함께 사라짐**(아이템은 이미 씀).
  3. 타는 동안 잡힘: 문이 닫히기 전(약 1초)은 잡힐 수 있고, 문이 닫힌 뒤에는 잡히지 않음(기본안).
  4. 도착 지점에는 마차 없이 플레이어만 연기와 함께 나타남(기본안).
- 단계:
| 단계 | 내용 | 상태 |
|---|---|---|
| PC0 | 계획(이 절) | ✅ |
| PC1 | Blender 탈것 모델 `PROP_PumpkinCarriage`(속 빈 호박 몸통 3.5 × 3.3 × 3.5 m·안 의자·바닥·천장 등·양옆 둥근 창(왼쪽 벽·오른쪽 문짝, 앞뒤 창 없음 — 사용자 요청)·금 바퀴 4·발판·등불 2) + 따로 움직이는 문 `PROP_PumpkinCarriage_Door`(원점 = 경첩, 바깥으로 열림) + 사진 | ✅ (FBX 내보냄 — 사용자 "기본안대로 내보낸 후 구현을 진행해줘") |
| PC2 | 상태: `EscapeState`에 마차(주인·자리·방향·단계 Summoned/Open/Boarded/Gone·시각), 형식 v8 | ✅ (68.8) |
| PC3 | 방장: 소환 자리 확인·E 요청(주인·거리)·탑승 → 문 닫힘 → 순간이동 시각 정하기·10초 만료 | ✅ (68.8) |
| PC4 | 화면: `PumpkinCarriagePresenter` — 소환/사라짐 연기, 문 열림·닫힘 회전, 안에 탄 플레이어 숨김·조작 잠금, 도착 연기 | ✅ (68.8) |
| PC5 | 입력·안내: 문 앞 "[E] 타기" 표시(기존 상호작용 키), 소리(소환 펑·문 삐걱·출발 반짝) | ✅ (68.8) |
| PC6 | 충돌체(몸통·바퀴, 문 열린 틈으로 들어감)·NavMesh 영향 없음(임시 물체) | ✅ (68.8) |
| PC7 | EditMode 시험(상태 왕복·주인만·만료·순간이동 지점) + Play Mode(소환 → E → 탑승 → 이동) + 콘솔 0 | ✅ (68.8) |
| PC8 | 계획서 결과·README | ✅ |

### 68.9 콜라 대포 모델 v2 — 들어가서 발사되는 탈것(2026-11-08)
- 사용자: "콜라 대포도 마찬가지로 플레이어가 대포 안으로 들어가고 바로 쏘는 것까지 모션이 필요하기 때문에 그에 맞게 블렌더로 제작을 해야해. 이를 위한 모델링을 한 후 나한테 사진으로 보여줘".
- v1(통짜 한 덩어리, 포신 반지름 0.3 m)은 버리고, 움직이는 부품을 따로 나눈 v2(`cola_cannon2.py`, 아직 내보내지 않음 — 사용자 확인 대기):
  - `PROP_ColaCannon`(받침, 고정): 빨강·흰 줄무늬 원판 반지름 1.35 m.
  - `ColaCannon_Turret`(좌우 회전, 원점 = 가운데): 돌림판·받침대 2·박하사탕 바퀴 2(반지름 0.7 m)·뒤 계단 2단·금 난간.
  - `ColaCannon_Barrel`(위아래 회전, 원점 = 받침대 핀 높이 1.65 m): **속이 빈** 콜라병 길이 3.5 m, 몸통 안 반지름 0.66 m(2 m 쿠키가 웅크려 들어감)·입구 안 반지름 0.46 m, 빨간 상표·흰 물결 띠·금 입구 테·옆 압력계 2. 쉬는 각도 30°, 발사 각도 최대 45°(그 이상은 뒤 끝이 바닥에 닿음).
  - `ColaCannon_Hatch`(뒤 병뚜껑 해치, 원점 = 위 경첩): 톱니 가장자리 빨간 뚜껑·흰 면·금 손잡이, 위로 약 115° 젖혀 열림.
- 동작 안(구현 때 확정): 설치 → 주인이 뒤 계단에서 E → 해치 열림 → 쿠키가 병 안으로 들어감 → 해치 닫힘 → 회전대가 보는 방향으로 돌고 포신이 겨눔 → 입구에서 콜라 거품과 함께 포물선으로 발사(맵 안 착지).
- 사진: 쉬는 자세 4방향, 탑승(해치 열림·쿠키 들어감) 2방향, 발사(45°·회전대 25°·입구 거품·날아가는 쿠키) 2방향.

#### 68.9.1 콜라 대포 구현 결과(2026-11-08)
- 사용자: "내보낸 후 구현을 진행해줘". 정하지 않은 것은 호박 마차(68.7) 기본안과 같게: 주인만 탐, 타지 않으면 10초 뒤 사라짐, 해치가 닫히기 전에는 잡힘·닫힌 뒤 착지까지 안 잡힘.
- 얻는 법: 쿠키 상자 아이템 `ColaCannon`("콜라 대포", 1회) — 상자 비율 스케이트 5 : 호박 마차 3 : 녹음기 5 : 섬광탄 3 : 권투 글러브 4 : **콜라 대포 3**. 손 모델 `ITEM_ColaCannon.fbx`(설치형을 0.085배), 아이콘 구움. `ToolKind.ColaCannon = 13`.
- 모델: `PROP_ColaCannon.fbx`(받침 > `ColaCannon_Turret` > `ColaCannon_Barrel` > `ColaCannon_Hatch`) → 프리팹 `Assets/Resources/Escape/ColaCannon.prefab`(메뉴 `TagOfChaos/Escape/Build Cola Cannon Prefab`). Unity 축: 포구 = +Z, 계단·해치 = −Z.
- 시간표 `ColaCannonRules`: E부터 0.4초 해치 115° 열림 → 1.1초 병 안으로 다 들어감(이때부터 발사까지 모든 화면에서 몸 숨김) → 1.5초 해치 닫힘(잡힘 보호 시작) → 1.5~2.3초 회전대가 E 순간 보던 방향으로 돌고 포신 30° → 45° → 2.3초 발사(입구 콜라 거품·'펑'·뿜는 소리·반동) → 포물선(꼭대기 = 거리×0.3, 최소 5 m) → 착지(갈색 연기·착지 소리, 비행 1.2초 + 거리/30) → 0.8초 뒤 대포가 연기와 함께 사라짐.
- 착지 지점(방장 `TryCannonLanding`): ~~45 m부터 줄여 가며~~ → **2026-11-08 사용자 "콜라대포는 그 방향의 맵의 끝부분까지 날아가야해"**: 입구에서 보는 방향으로 2 m씩 나아가 맵 끝(경계에서 4 m 안쪽, 찾는 한도 400 m)을 찾고, 그 끝에서부터 3 m씩 안쪽으로 바닥이 있고 맵 안·술래방 밖·빈 곳·스폰에서 걸어서 이어진 첫 곳. 6 m 안에도 없으면 탑승 거절. 맵 밖으로는 가지 않는다(도망용). 비행 시간 = 1 + 거리/40초(최대 7초), 꼭대기 = 거리×0.25(5~40 m).
  - Play Mode(진저브레드 마을 지상 반지름 100 m): 설치 방향 +60°로 쏨 → 약 135 m 날아 (39.5, 0, 91.3) 착지 = 맵 가운데에서 99.5 m(맵 끝), 비행 4.35초·꼭대기 약 37 m. Request1108CnTests 9/9(맵 끝 비행 상한 검사 추가), 도구 에셋 사거리 400.
- 상태 `EscapeState.Cannon`(Id·Owner·Pos·Yaw·SummonedAt·BoardAt·AimYaw·Dest·Flight), 형식 v9. 요청 `EscapeOp.CannonBoard = 27`(A = 대포, B = 보던 방향).
- 화면 `ColaCannonPresenter`·`ColaCannonView`, 공용 `VehicleSpot`(설치 자리 찾기·연기·부품 회전 — 호박 마차도 이것으로 바꿈), 프리팹 만들기 공용 `PumpkinCarriageSetup.BuildVehicle<T>`. 이동 잠금·잡기 보호는 `EscapeManager.IsRidingVehicle`·`IsVehicleProtected`(마차·대포 공통).
- 시험: 새 `Request1108CnTests` 9/9(시간표·회전대 짧은 쪽·포구 방향·포물선·잠금/보호·계단이 쓴 사람을 봄·상태 왕복·상자 아이템·프리팹 계층), EscapeTests(쿠키 아이템 6개·비율), Request1108PcTests 형식 번호 수정. 전체 EditMode 27개 클래스 410/410 통과, 컴파일 오류 0.
- Play Mode(진저브레드 마을, 오프라인): 설치(계단이 나를 봄) → E(설치 방향 +60°) → 0.37초 해치 113° → 쿠키 계단 → 병 안 → 1.12초부터 몸 숨김 → 1.50초 해치 닫힘·보호 → 회전대 0 → 60°, 포신 30 → 45° → 2.37초 발사·몸 보임 → 꼭대기 약 15.7 m → 2.70초 비행 → (13.7, 0, 6.2) 착지(입구에서 약 44 m)·잠금 풀림 → 대포 사라짐. 콘솔 오류 0(경고 2건은 시험용 사진 캡처의 Unity 내부 JobTempAlloc 경고). 사진 `cannon_playmode.jpg`(12컷)·`cannon_flight.jpg`(비행 3컷).

### 68.10 오프라인 아이템 시험(`OfflineModeBootstrap`, 2026-11-08) ✅
- 사용자: "OfflineModeBootstrap.cs에 아이템 관련 테스트 할 수 있도록 추가해줘"(키 설정의 춤·커서는 이미 있어 작업하지 않음).
- 인스펙터 "Item test (offline room only)": `itemTest`(켜기), `startItems`(사냥이 시작되면 칸 1~4에 줄 아이템 ID — 기본 콜라 대포·호박 마차·섬광탄·권투 글러브), `infiniteItems`(다 쓴 아이템이 1초 뒤 같은 칸에 다시 생김), 키 F5/F6 = 선택한 칸을 다음/이전 아이템으로(전체 아이템, 도구 먼저 — 괴물 스킬 제외), F7 = 횟수·쿨타임 다시 채우기, F8 = 모두 비우기, `showItemHelp`(게임 화면 왼쪽 위 안내).
- 아이템은 방장 판정을 그대로 거친다: `EscapeManager.OfflineAuthority`(오프라인 방 방장일 때만, 온라인은 null) → `EscapeAuthority.DevGive/DevRefill/DevClear`.
- Play Mode: 시작 아이템 4개 지급, 칸 1 다음 → 섬광탄 → 헬리콥터 모자 → 이전 → 섬광탄, 모두 비운 뒤 3초 안에 다시 채워짐, 콘솔 오류 0. EscapeTests 48/48·Request1108CnTests 9/9.

### 68.8 호박 마차 결과(2026-11-08)
- 사용자: "기본안대로 내보낸 후 구현을 진행해줘" — 68.7 기본안 4개(주인만 탐·10초 뒤 사라짐·문 닫히기 전에만 잡힘·도착은 사람만) 그대로.
- 모델: `Assets/09. Environment/Escape/Models/PROP_PumpkinCarriage.fbx`(몸통 + 자식 문 `PROP_PumpkinCarriage_Door`, 원점 = 경첩) → 프리팹 `Assets/Resources/Escape/PumpkinCarriage.prefab`(몸통·문 메시 충돌체 + `PumpkinCarriageView`, 메뉴 `TagOfChaos/Escape/Build Pumpkin Carriage Prefab` = `PumpkinCarriageSetup`). Unity 축: 문 = 로컬 −X, 앞 = +Z.
- 규칙·시간표 `PumpkinCarriageRules`(순수 계산): E부터 0.4초 문 다 열림 → 1.0초 안으로 다 들어감 → 1.4초 문 다 닫힘(이때부터 잡히지 않음) → 1.9초 마차가 연기와 함께 사라지고 도착 지점에 연기와 함께 나타남 → 2.4초 방장이 목록에서 지움. 타지 않으면 10초 뒤 사라짐. 소환 자리 = 보는 쪽 3.4 m(막히면 ±40°·±80°·뒤), 문이 쓴 사람을 본다.
- 상태: `EscapeState.Carriage`(Id·Owner·Pos·Yaw·SummonedAt·BoardAt·Dest), 형식 v8. 요청 `EscapeOp.CarriageBoard = 26`.
- 방장(`EscapeAuthority`): 호박 마차 사용 = 소환(뛰는 쿠키·스파이, 한 사람 한 대, 6 m 안, `IsValidTeleport`), `CarriageBoard`(주인·문 앞 3.6 m·기다리는 중) → 도착 지점은 이때 `TryRandomMapPoint`(예전 호박마차 규칙)로 정하고 이동 검사에서 잠시 뺌, `Tick`에서 만료·도착 끝·주인이 잡히거나 나가면 지움.
- 화면(`PumpkinCarriagePresenter`·`PumpkinCarriageView`): 소환 연기·통통 커지며 등장(0.35초)·`PortalOpen` 소리, 주인 문 앞 "[E] 호박 마차 타기"(다른 사람에게는 안 뜸), 문 회전·`DoorOpen`/`DoorClose`, 주인 화면은 캐릭터를 문 앞 → 안 바닥으로 옮기고(마차 충돌체와 부딪히지 않게) 1.9초에 도착 지점으로 순간이동, 모든 화면에 출발·도착 연기와 `PortalFlash`. 빈 곳이 없으면 "마차를 세울 빈 곳이 없다"(아이템 그대로).
- 잠금·보호: 탄 순간부터 도착까지 이동 잠금(`HideOrSeekPlayer.IsMovementLocked` ← `EscapeManager.IsRidingCarriage`), 문이 닫힌 뒤 도착까지 괴물 잡기 거절(`GrabKillAuthority` ← `EscapeManager.IsCarriageProtected`).
- 예전 동작(쓰자마자 1초 뒤 무작위 순간이동, `ToolHitReceiver.TeleportAfter`) 삭제.
- 시험: 새 `Request1108PcTests` 6/6(시간표·10초 만료·잡힘 보호·문이 쓴 사람을 봄·상태 왕복·프리팹), `Request1108GpTests` 형식 번호 검사 수정, 전체 EditMode 26개 클래스 401/401 통과, 컴파일 오류 0.
- Play Mode(진저브레드 마을, 오프라인): 사용 → 3.4 m 앞 소환(문이 나를 봄) → E → 0.13초 문 25° · 0.39초 100° → 0.5~1.0초 안으로 들어감(이동 잠금) → 1.38초 문 닫힘 → 1.50초부터 보호 → 2.00초 도착 지점(−87.7, 0, 43.3)으로 이동·잠금 풀림 → 2.4초 뒤 마차 목록에서 빠짐. 타지 않으면 12초 시점에 마차 0개. 콘솔 오류·경고 0. 사진 `pumpkin_playmode.jpg`(8컷).

## 69 2026-11-09 플레이 시험 피드백 37건 (계획 — 확인 후 구현)
사용자 요청 원문(요약 아님, 번호 그대로): 1 강퇴 뒤 다시 들어오면 녹음 초기화 · 2 상대 마이크 3배 · 2-1 대기실 목록에서 사람별 마이크 음량 · 3 방장 위임 문구 · 4 스케이트를 발에 · 5 로비 캐릭터 선택 뒤 스페이스바로 캐릭터가 바뀜 · 6 상자 위에 나온 아이템을 보여 주고 원하면 E로 줍기("내가 원하는거면 먹는거고 아니면 마는 형식") · 7 녹음기는 원하는 AI에 좌클릭으로 붙이기 · 8 스케이트 게이지 · 9 콜라 대포 뒤 기본 쿠키와 합체 · 10 카메라 더 뒤로 · 11 들렸을 때 좌우 연타로 풀기 · 12 섬광탄 고각 점선·지속 시간·삐~와 흰 화면 · 13 스파이 상자 다크레드 · 14 회피 중 무적 · 15 마녀 시간 뒤 서 있기만 함 · 16 AI가 지하 내려가는 길에서 멈춤 · 17 진저브레드 지하에서 콜라 대포 E가 안 됨 · 18 지하에도 상자 · 19 헬리콥터 모자 더 빠르게 · 20 기본 상자 파란색 · 21 재료 건물 가시성 · 22 술래 엘리베이터 가시성 · 23 술래 점프 · 24 빨간·분홍 룬 구별(하나는 초록) · 25 돌진에 닿으면 죽음 · 26 돌진 후딜 · 27 술래 잡기 E → 좌클릭 · 28 술래 화면에 손 · 29 수색 폭탄 설치 3개 · 30 사이렌 앞에 있었는데 안 터짐 · 31 술래 잡기 거리 +50% · 32 수색 폭탄 진짜 플레이어 기침 소리 · 33 내 사이렌 함정 위치 표시 · 34 수색 폭탄 쿨타임 3초 · 35 수색 폭탄은 재료 건물에만 설치 · 36 돌진 쿨타임 5초 · 37 돌진 속도 −15%·준비 자세. "전체적으로 블렌더 MCP로 구현이 필요하면 사용해줘."

코드는 2026-11-09 기준 `Assets/02. Scripts` 315개 파일을 내려받아 읽고 원인·고칠 곳을 적었다(파일:줄은 그때 기준).

### 69.1 확인할 것(구현 전 — 사용자)
| # | 질문 | 기본안(답이 없으면 이대로) |
|---|---|---|
| Q1 | 29·35번 "수색 폭탄 **설치** 3개 / 재료 건물에만 설치"는 **사이렌 함정**(Q키, 건물 옆에 설치) 얘기인가? 수색 폭탄(R키)은 던지면 바로 터지고 설치하지 않는다(`EscapeAuthority.SearchBomb`). | 29·35 = **사이렌 함정**: 한 번에 3개까지, 재료 건물 둘레(12 m)에만 설치. 32·34 = 수색 폭탄(기침 소리·쿨타임 3초). |
| Q2 | 30번 "사이렌 앞에 플레이어가 있었는데 안 터짐": 지금은 **누가 근처 건물 수리를 시작할 때만** 터진다(`DetonateBombsAt`, `RepairBegin`에서만 부름). 다가가기만 해도 터지게 바꾸나? | 생존자가 함정 **3 m 안에 들어오면** 터진다(수리 시작도 그대로 터짐). |
| Q3 | 24번: 분홍 → 초록, 빨강 → 초록 중 어느 쪽? | **분홍 → 초록**(분홍이 빨강과 더 비슷). |
| Q4 | 10번 카메라: 지금 쿠키 3.2 m(`Camera_Ctrl.m_DefaultDist`). 얼마나? | **4.5 m**(+40 %), 높이도 조금 올림. 인스펙터에서 다시 조정 가능. |
| Q5 | 12번 섬광탄 "지속 시간 늘리기"는 흰 화면 시간인가, 기절 시간(3초)인가? | 흰 화면 **5초**(완전히 하얀 2초 + 3초 동안 걷힘), 기절 3초 그대로. |
| Q6 | 6번 상자 위 아이템을 **다른 사람도** 주울 수 있나? | 연 사람만 **5초** 먼저 주울 수 있고, 그 뒤에는 누구나. 아무도 안 주우면 계속 떠 있음. |
| Q7 | 27번 잡기를 좌클릭으로: 키 설정에 "괴물: 잡기" 줄을 새로 넣어 바꿀 수 있게 하나? | 넣는다(기본 = 마우스 왼쪽, 괴물 묶음). |
| Q8 | 25번 돌진에 닿으면 죽음: 처형 동작(잡아서 부수는 연출)까지 하나, 바로 부서지나? | 지금 잡기와 **같은 처형 동작**으로(방장 판정 그대로, 돌진 경로에 닿았는지만 새로 봄). |

### 69.1.1 확정(2026-11-09 사용자 답)
- Q1 29·35 = **사이렌 함정**(3개까지, 재료 건물 둘레에만 설치). 32·34 = 수색 폭탄.
- Q2 "재료를 끼울 때 터지게 해줘" — 지금 규칙(수리 시작 = 재료를 끼우기 시작할 때 `DetonateBombsAt`) 그대로. 30번은 이 경로에서 안 터진 원인을 재현해 고친다(설치 자리가 건물 12 m 밖이면 걸리지 않는 문제 → 35번 '재료 건물 둘레에만 설치'로 함께 막음).
- Q3 분홍 → 초록. Q4 카메라 4.5 m. Q5 흰 화면 5초·기절 3초 그대로.
- Q6 상자 위 아이템은 **누구나 바로** 주울 수 있다(연 사람 우선 없음).
- Q7 잡기 기본 키 = 마우스 왼쪽(키 설정 "괴물: 잡기" 줄). Q8 돌진에 닿으면 지금 잡기와 같은 처형 연출.
- 21번: "괴물도 재료가 뭐가 필요한지 보이게(스파이 재료 제외)" — **쿠키와 술래 모두** 건물 지붕 위에 필요한 재료 아이콘 + 멀리서 보이는 빛기둥, 가동되면 초록 체크. 스파이 로켓 재료는 표시하지 않는다.
- 7번 녹음기: **내 AI만**. 25번 돌진: **AI도** 닿으면 잡힘. 28번 술래 손: **괴물 발톱 손**(MixedMonster 색·질감).
- "작업해야 되는것은 모든 5가지 맵에 필요하면 작업해줘" — 맵 관련(재료 건물 표지·상자·대포 착지·마녀 마무리·AI 길)은 캔디숲·진저브레드·초콜릿 공장·놀이공원·베이커리 5개 맵 모두 확인.

### 69.2 항목별 원인과 고칠 곳

**A. 대기실·음성(1·2·2-1·3·5)**
- **A1 녹음 초기화(1)**: 원인 — 내 녹음은 `VoiceStore.localSamples`(static, `Escape/VoiceStore.cs:15`)에 남고 방을 나가도 지우지 않는다. 강퇴는 `GameLobbyController.LeaveKicked → RoomExitController`로 평소처럼 나가므로 다시 들어오면 그대로 있다. 고침: `VoiceStore.ClearLocal()`(로컬 샘플·클립·`NetKeys.HasVoice` 표시)을 만들어 **방을 나갈 때(OnLeftRoom)와 강퇴 때** 부른다. `VoiceRecorderPanel` 표시도 "녹음 안 됨"으로. 강퇴뿐 아니라 그냥 나갔다 들어와도 초기화(새 방 = 새 녹음).
- **A2 상대 마이크 3배(2)**: 원인 — 음성 스피커는 `AudioSource` 3D(Linear, 3 m~25 m, `Core/VoiceChat.cs:48-55`), volume 1이 최대라 더 키울 수 없다. 고침: 스피커 틀에 `VoiceGain`(OnAudioFilterRead에서 샘플 × 이득, 부드러운 제한으로 찢어짐 방지) 붙이고 `VoiceChatSettingsSO`에 `remoteGain = 3`. 거리 감쇠(3 m까지 그대로)도 5 m로.
- **A3 사람별 마이크 음량(2-1)**: `PlayerListItem`(이름·녹음 표시·강퇴)에 **음량 슬라이더**(0~200 %, 내 줄은 숨김) 추가 → `VoiceVolumes`(이 PC, 상대 UserId별 PlayerPrefs) → `VoiceChat.FollowSpeakers`에서 그 사람 스피커의 `VoiceGain`에 곱함. 프리팹 `PlayerListItem` 줄에 슬라이더 UI 추가(대기실 씬 UI 배치는 사진으로 보이고 진행).
- **A4 방장 위임 문구(3)**: 대기실의 "방장"은 `RoomState.HostActor()`(가장 먼저 들어온 사람, `Core/RoomState.cs:132`)이고 `GameLobbyController.Update`가 바뀜을 이미 감지한다(`lastKnownHostActor`, 72~78행). 그때 "{0}이(가) 방장이 되었습니다." 알림(대기실 알림 문구 + `UiSoundCues.Toast`). 문구는 텍스트 에셋(코드에는 영어 기본값). 맵에서 진행 권한(Photon 방장)이 넘어갈 때는 표시하지 않는다(호스트가 바뀔 때만).
- **A5 스페이스바로 캐릭터가 바뀜(5)**: 원인 — `PlayerSkinSelector`(`Lobby/PlayerSkinSelector.cs`)의 버튼을 누르면 그 버튼이 Unity UI 선택 상태로 남는다. WASD(가로축 = UI 이동)로 선택이 옆 버튼으로 옮겨진 뒤 스페이스(= UI 확인)를 누르면 그 버튼이 눌린다. 고침: 클릭 뒤 `EventSystem.SetSelectedGameObject(null)`, 버튼 `Navigation = None`. 같은 문제가 있는 대기실 버튼(시작·방 설정·강퇴)도 같이 확인.

**B. 아이템·도구(4·6·7·8·9·12·19)**
- **B1 스케이트를 발에(4)**: 지금은 손에 든 `ITEM_Skates` 한 짝만 보인다. 고침: 쓰는 순간부터 효과가 끝날 때까지(모든 화면 — 명중 알림이 이미 모든 화면에 옴, `ToolHitReceiver` Skates → `ApplySpeedBoost`) 좌우 발 뼈(`Animator.GetBoneTransform(LeftFoot/RightFoot)`, 4종 캐릭터 모두 Humanoid)에 스케이트를 붙이고 손의 것은 숨김. **Blender**: 발에 맞는 좌·우 스케이트(`ITEM_Skates_Foot_L/R`, 원점 = 발목, 발 길이에 맞춤) 새로 만들고 캐릭터 4종에 붙인 사진 확인.
- **B2 상자 위 아이템 보여 주기(6)**: 원인 — `EscapeAuthority.OpenChest`(503~517행)가 열자마자 `Give`로 손에 넣는다. 고침: 열면 아이템을 **상자 위 1.2 m에 떠서 도는 상태**로 둔다(새 `ItemLocation.Shown` — A = 상자, B = 연 사람, 시각; 형식 v10). 이름표(`GroundItemView`처럼 아이템 이름·아이콘)와 E 줍기(`PickUp` 경로, Q6 규칙). 안 주우면 그대로 떠 있음. 재료 안전장치(`RestoreMissingMaterials`)는 Shown도 "닿는 곳"으로 센다.
- **B3 녹음기 좌클릭으로 AI 고르기(7)**: 지금 `AttachRecorder`(1190행)는 내 AI 중 무작위 하나. 고침: 녹음기를 든 동안 화면 가운데 조준점에 걸린 **내 AI**(20 m 안)에 테두리 표시, 좌클릭하면 그 AI 번호를 `ToolUse.Targets`로 보내고 방장이 주인·거리·안 잡힘을 확인해 붙인다. 내 AI가 아니면 사용 안 됨 + 안내.
- **B4 스케이트 게이지(8)**: `StaminaHud`처럼 `SpeedBoostHud`(남은 시간 막대, 스태미나 막대 위) — `HideOrSeekPlayer.SpeedBoost`·남은 시간 공개.
- **B5 콜라 대포 뒤 기본 쿠키와 합체(9)**: 원인 — `ColaCannonView.ShowRider`가 숨길 때 캐릭터의 **모든** Renderer를 끄고, 보일 때 **모두 다시 켠다**. 캐릭터 모델 교체(`CharacterModelBinder`)가 꺼 둔 기본 쿠키 몸까지 켜져 두 몸이 겹친다. 고침: `enabled`를 건드리지 않고 `Renderer.forceRenderingOff`로 숨김/보임(원래 꺼진 것은 그대로). 호박 마차는 몸을 숨기지 않아 해당 없음.
- **B6 섬광탄(12)**: 고각 점선 — 물풍선의 포물선 미리보기(`BalloonAimPreview`, `ToolUser`에서 물풍선일 때만)를 섬광탄에도(떨어질 자리 + 터지는 반경 원). 지속 — Q5. 흰 화면·삐~는 이미 `FlashbangFx.Blind`(본인만)에서 나오지만 완전히 하얀 시간이 0.8초라 짧다 → 2초. 맞은 사람이 안 하얘지는 경우가 있는지 Play Mode에서 반경 안 여러 자리로 확인.
- **B7 헬리콥터 모자 더 빠르게(19)**: `HatFlight.RiseSpeed 2 → 5 m/s`(40 m까지 20초 → 8초), `CruiseSpeed 10 → 18 m/s`, 방장 검사 `EscapeAuthority.HatRiseSeconds 20 → 8`(같은 값에서 계산하게 묶음).

**C. 쿠키 조작·카메라(10·11·14)**
- **C1 카메라(10)**: Q4. 쿠키 `CameraDistance`(−1 = 기본값)는 그대로 두고 `Camera_Ctrl.m_DefaultDist` 기본값과 씬 값 변경, 벽에 막힐 때 당기는 처리 확인.
- **C2 들렸을 때 좌우 연타(11)**: 들린 쿠키는 이동이 잠긴다(`IsMovementLocked`). 고침: 들린 동안 좌(A/←)·우(D/→)를 **번갈아** 누른 횟수를 세어 2초 안에 10번이면 드는 사람에게 "풀어 줘" RPC → 드는 쪽 `PlayerGrabController.Release()`. 화면에 연타 게이지·안내.
- **C3 회피 중 무적(14)**: 회피 상태(`isDodge`, 0.5초)는 동기화되지 않아 방장이 모른다. 고침: 회피 시작 시각을 `PlayerNetworkSync`로 보내고, 방장 잡기 판정(`GrabKillAuthority.Judge` — 괴물이 본 시각으로 되돌려 잼)과 도구 명중(`ValidTargets`)에서 그 순간 회피 중이면 빼기. 괴물 화면 조준도 회피 중인 쿠키는 건너뜀.

**D. 상자·맵·가시성(13·18·20·21·22·24)**
- **D1 상자 색(13·20)**: `MaterialChest.Show`에서 MaterialPropertyBlock으로 몸통 색 — 기본 = 파랑, 스파이 상자 = 다크레드(지금은 일부러 같은 모습 — 바뀐 결정). 뚜껑·장식은 그대로.
- **D2 지하 상자(18)**: 상자 자리는 맵의 `CHEST_Slot_nn` 표시(`EscapeMapSetup`이 상자로 만듦). 진저브레드 지하에 표시가 없다. 고침: 지하 동굴(반지름 105 m) 사분면마다 상자 자리 추가(바닥·통행·NavMesh 확인) — 배치도 그림을 먼저 보이고 승인 뒤 씬에 넣음(맵 빌더 "Build Map Scenes"는 쓰지 않고 표시만 추가).
- **D3 재료 건물 가시성(21)**: 지금 필요한 재료 아이콘·꽂는 자리 색은 건물 안 받침에만 있다(`QuadrantBuilding`). 고침 안: ① 건물 지붕 위 큰 재료 아이콘 + 빛기둥(쿠키에게만, 멀리서 보임, 가동되면 초록 체크) ② 그 재료를 들고 있으면 해당 건물 빛기둥이 반짝 + 화면 가장자리 방향 표시 ③ 화면 구석에 "넣어야 할 재료 4개" 목록(아이콘·넣음 표시). 그림(목업)을 먼저 보이고 고름.
- **D4 술래 엘리베이터 가시성(22)**: `MonsterElevator`(진저브레드 술래방 ↔ 지하) — 괴물에게만 보이는 빛나는 바닥 고리·위아래 화살표 표지판(Blender)·빛기둥, 술래방에서 화면 방향 표시.
- **D5 룬 색(24)**: Q3. 분홍 룬 → 초록: 아이템 `Rune_Pink`의 이름·색·재질(`ME_Rune_Pink`)·손 모델·아이콘, 룬 건물 겉모습(`Var_Rune_Pink` — Blender 텍스처 색 바꿔 다시 굽기), 레시피·시험. 아이템 ID도 `Rune_Green`으로 바꾸고 참조를 모두 고침.

**E. 탈출·AI·탈것 버그(15·16·17)**
- **E1 마녀 시간 뒤 서 있기만 함(15)**: 흐름 = 타이머 끝 → `EscapeRules.Decision.StrikeWitch` → 마녀 걸어와 내려침(`WitchFinaleStage`·`WitchShatter`) → `EndWitchStrike` → 결과(`GameRuleController.FinishEscape`). 재현부터: 맵 4개 × 오프라인 마녀 시간 60초(거대 괴물 켜고/끄고)로 단계 로그를 남겨 어디서 멈추는지 찾는다(예상 후보: 거대 괴물이 있을 때의 마녀 경로, 진저브레드 두 층에서의 마녀 자리·카메라). 원인 확인 뒤 고침.
- **E2 AI가 지하 내려가는 길에서 멈춤(16)**: AI 경로(`DecoyBrain`·`DecoyRoute`·`NavPath`)가 나선 내리막에서 멈춘다. 재현 → 나선 구간 NavMesh 끊김(경사·좁은 폭)인지 경로 길이 한도인지 확인. 고침 후보: 진저브레드 AI NavMesh 다시 굽기(나선 경사 허용), 경로가 막히면 다른 목표로 바꾸기.
- **E3 지하 콜라 대포 E가 안 됨(17)**: 원인 — `TryCannonLanding`이 착지점을 **입구 + 40 m 위에서 아래로** 찾는데 지하(−36 m)에서는 그 높이가 지상층이라 지상 바닥(입구보다 36 m 위)이 잡혀 "너무 높다"로 모두 걸러지고, 맵 끝도 지상 경계로 잰다 → 착지점이 없어 탑승 거절. 고침: 입구에서 위로 쏴 천장 높이를 찾아 그 아래에서 바닥을 찾고, 꼭대기 높이를 천장 −2 m로 제한, 맵 끝은 그 층 경계(지하 105 m)로. 호박 마차 도착 지점(`TryRandomMapPoint`)도 같은 층에서 고르는지 확인.

**F. 술래(23·25~37)**
- **F1 점프(23)**: `MonsterController`에 점프 없음. 쿠키 점프(`HideOrSeekPlayer` 479행 근처)와 같은 방식으로 추가(점프 키를 괴물 묶음에도), 거대 몸 크기에 맞는 높이.
- **F2 돌진(25·26·36·37)**: 수치는 `GameSettingsSO` Monster Tentacle Dash: 쿨타임 15 → **5초**(36), 속도 −15 %(37) = 거리 20 m 그대로 시간 0.25 → 0.294초. 준비 자세(37) — 시작 전 0.35초 몸을 낮추고 촉수를 뒤로 당기는 동작(**Blender로 괴물 리그에 새 동작 `TentacleDashWindup`** 만들기, 그동안 방향 고정). 후딜(26) — 지금 돌진 클립 길이(약 2초) 동안 `IsTentacleDashing`이 이동·잡기를 막는다(`MonsterController` 91~102·251~254행). 이동이 끝난 뒤 0.4초부터 움직일 수 있게(상체만 동작 이어서). 닿으면 죽음(25) — 돌진 이동 중 몸 앞 반경 안 쿠키를 처형 요청(방장은 새 판정: 그 시각 돌진 경로에서 닿았는지, Q8).
- **F3 잡기 좌클릭·거리(27·31)**: 지금 E(상호작용, `CharacterInteractor` → `MonsterGrabKillTrigger.TryGrab`). Q7: 새 `KeyAction.MonsterGrab`(기본 마우스 왼쪽, 괴물 묶음, 키 설정 줄 추가) — `MonsterGrabKillTrigger.Update`에서 직접 받기. 거리 `GameSettingsSO.grabReachFromFront 2 → 3 m`(+50 %, 방장 판정도 같은 값).
- **F4 술래 손(28)**: 술래는 1인칭. **Blender**로 괴물 팔 2개(MixedMonster 색·질감) + 대기 흔들림·잡기·돌진 동작을 만들어 카메라에 붙임(괴물 본인 화면만, 그림자 없음, 근접 클립 0.1 그대로).
- **F5 사이렌 함정(29·30·33·35)**: Q1·Q2. 3개까지(`BombMaxCharges 1 → 3`, 스킬 칸에 남은 수 표시), 재료 건물 둘레 12 m에서만 설치(`PlaceBomb`에서 가장 가까운 건물 거리 검사 + 놓을 수 없는 곳은 빨간 미리보기), 다가가면 터짐(방장 `Tick`에서 생존자 거리), 내 함정 위치를 괴물에게만 벽 너머로 보이는 표시(빨간 빛기둥 + 화면 가장자리 화살표, `NoiseBombPresenter`).
- **F6 수색 폭탄(32·34)**: 쿨타임 25 → **3초**(`EscapeAuthority.SearchCooldown`·`NoiseBombPresenter.SearchReadyAt`). 기침 소리 — 지금도 `SearchBombFx.Cough`가 3D로 내지만 `Cough` 최대 거리 14 m라 던진 술래(10 m 앞 + 반경 12 m)에게 잘 안 들린다 → 최대 35 m, 그리고 **술래 본인에게는 거리와 상관없이** 들리게(본인 화면은 작은 2D로 함께).

### 69.3 Blender 작업(사진 먼저 보이고 진행)
1. 발에 신는 스케이트 좌·우(B1) 2. 괴물 1인칭 팔 + 동작(F4) 3. 괴물 돌진 준비 자세 동작(F2) 4. 엘리베이터 표지판(D4) 5. 초록 룬 건물 텍스처 다시 굽기·초록 룬 손 모델(D5) 6. 재료 건물 지붕 표지(D3, 고른 안에 따라).

### 69.4 단계
| 단계 | 내용 | 상태 |
|---|---|---|
| PF0 | 계획(이 절)·코드 조사 | ✅ |
| PF1 | 69.1 확인(Q1~Q8) | ✅ (69.1.1) |
| PF2 | 대기실·음성 A1~A5(1·2·2-1·3·5) | ✅ VoiceStore.ClearLocal(방 나감)·VoiceGain/VoiceVolumes(사람별 0~200%)·방장 바뀜 알림(ScreenToast)·스킨 선택 포커스 해제 |
| PF3 | 버그 B5·E3·E1·E2(9·17·15·16) — 재현 → 원인 → 고침 | ✅ 대포 탑승자 몸 겹침(forceRenderingOff)·지하 대포 천장(상태 v10 Ceiling)·마녀 내리치기 맵 반지름 원·AI 긴 경로 이어 가기 |
| PF4 | 아이템 B2·B3·B4·B6·B7(6·7·8·12·19), 상자 색 D1(13·20) — 상태 v10 | ✅ 상자 위 아이템(누구나 E)·녹음기 내 AI 조준·모자 속도·섬광 5초·스케이트 막대·점선 미리보기·상자 파랑/검붉음 |
| PF5 | 쿠키 조작 C1~C3(10·11·14) | ✅ 카메라 4.5 m(HideOrSeekPlayer.CookieCameraDistance)·들림 좌우 번갈아 10번/2.5초 → RequestBreakFree(드는 쪽 1.5초 다시 들기 금지, CarryStruggleHud)·회피 무적(구르는 중 + 0.25초, 방장 GrabKill·도구 명중 거절) |
| PF6 | 술래 F1~F6(23·25~27·29~37) | ✅ 코드: 점프 1.3 m(실측 1.25)·돌진 쿨 5초/0.294초·준비 0.35초(방향 고정)·후딜 이동 끝 +0.4초·돌진 닿으면 같은 잡기(쿠키·AI, 구르는 중 제외)·잡기 키 MonsterGrab(기본 마우스 왼쪽, E 잡기 없앰)·잡기 3 m·사이렌 함정 3개·재료 건물 12 m 안만(초록/빨강 미리보기, 내 함정만 보임 + 벽 너머 화면 표시 ScreenEdgeMarkers)·수색 쿨 3초·기침 35 m(술래는 멀어도 2D). 준비 자세 동작·발톱 손은 PF7 |
| PF7 | Blender 69.3(스케이트 발·괴물 팔·준비 자세·표지판·초록 룬) + 연결(4·28·37·22·24) | ✅ 발 스케이트(ITEM_Skates_Foot 롤러 프레임 — 신발 정점으로 크기 재서 끼움, 바퀴 높이 + 보이는 바닥까지 OnAnimatorIK로 몸 올림, PlayerAnimator Base IK Pass 켬, 옛 SkateVisual 떼어냄)·1인칭 발톱 손(FP_ClawArm, MonsterClawHands — 평소/걷기/잡기/준비/돌진)·돌진 준비 클립(MonsterWindupClipBuilder: 돌진 첫 자세 샘플 → Monster_TentacleDashWindup.anim + 상태·트리거)·엘리베이터 표지판(PROP_ElevatorSign + 고리·빛기둥·화면 방향, 괴물만)·초록 룬(RuneGreenSetup: Item_Rune_Green(GUID 유지)·아이콘·손 모델·건물 텍스처 색 돌림·Var_Rune_Green) |
| PF8 | 맵 D2·D3·D4(18·21·22) — 배치도·목업 승인 후 | ✅ D2 진저브레드 지하 상자 자리 8곳(CHEST_Slot_40~47, 배치도 승인 2026-11-09, 상자 목록 40→48) · D3 RoofMarker(지붕 위 재료 아이콘 + 재료 색 빛기둥, 가동 시 초록 체크·초록 기둥, 쿠키·술래 O·스파이 X, 지하 건물은 동굴 천장 아래로) · D4는 PF7(MonsterElevatorMarker) |
| PF9 | EditMode 시험(항목별) + Play Mode(맵 4개, 쿠키·스파이·술래) + 콘솔 0 | ✅ Request1109Tests 7/7, 옛 기대값 고친 시험 4개(사이렌 3개·진저브레드 상자 48·점프 키 묶음·키 순서), 전체 417개 중 실패는 VirtualArtifacts 손상 오류 7개(코드 무관, Unity 재시작 필요)·거대 괴물 확률 1개(설정값 100 % — 사용자 확인 필요), 맵 4개 Play Mode 오류 0 |
| PF10 | 계획서 결과·README | ✅ §69.5 |

### 69.5 결과(2026-11-09)
- PF2~PF8은 §69.4 표의 각 줄에 적었다.
- **추가 요청 1 — 사이렌 함정 스페이스 연타 25번**: `SirenCage.MashNeeded 30 → 25`. 시험(`Request1108GpTests`)은 홀수에서도 맞게 허용 범위를 계산식으로.
- **추가 요청 2 — 진저브레드 지하에서 맵이 이상하게 보임(오른쪽 큰 검은 판·파란 하늘 가장자리)**: 원인 — 3인칭 카메라(`Camera_Ctrl`)에 벽 막힘 처리가 없어, 벽 가까이에서 카메라가 동굴 벽(한쪽 면만 그리는 원통) 밖으로 나가 벽 뒷면이 검은 판처럼 보이고 바깥 하늘이 비쳤다(카메라 4.5 m로 더 자주). 고침 — 대상에서 카메라 쪽으로 반지름 0.3 m 구를 쏘아 벽·지형에 막히면 그 앞(0.15 m 여유, 최소 0.6 m)까지 당기고, 트이면 초당 5 m로 되돌아간다. 캐릭터·AI·트리거는 무시. 지하 벽 앞에서 카메라 거리 4.5 → 3.0 m로 동굴 안에 남는 것 확인(사진).
- 발견해 고친 것: 진저브레드는 보이는 바닥 타일이 물리 바닥보다 6 cm 높아 캐릭터 발이 원래 6 cm 묻혀 있다 — 스케이트는 그 높이까지 더해 올린다(`SkateFeetView.VisibleGroundAbove`). 바닥 자체는 바꾸지 않았다.
- 남은 것: VirtualArtifacts 손상 오류(시험 7개, Unity 재시작으로 확인), 거대 괴물 등장 확률 설정값이 100 %(`GiantSettings.SpawnChance`, 시험은 30 % 기대 — 사용자 확인), 멀티 확인.

- **술래 1인칭 손 변경(2026-11-09 사용자: 새 손이 아니라 기존 촉수·손이 보이게, 상대는 다 보이게)**: Blender 발톱 손(FP_ClawArm·MonsterClawHands·FPClaws 프리팹)은 지웠다. 본인 화면에서만 몸 메시 중 팔(UpperArm·Forearm·Hand)·촉수 뼈에 붙은 삼각형만 남긴 메시를 같은 뼈로 그린다(`MonsterFirstPersonLimbs`, 원래 몸은 그림자만 — Monster_Rigged Read/Write 켬). `MonsterTentacleFlourish`가 본인 화면에서만 애니메이션 뒤에 팔·촉수 끝을 카메라 앞 지점으로 겨눈다: 평소 = 촉수 화면 위 양옆·손 아래 양옆(물결), 돌진 준비 = 치켜들고 당김, 돌진 = 가운데 앞으로 뻗음 → 출렁이며 복귀, GrabKill·기절 = 원래 동작 그대로. 상대 화면은 원래 몸·동작.

---

## 70. 2026-11-12 요청 — 투척 아이템(시점 투척·물리 충돌) · 돌진 잡기 판정 · 권한 구조와 Dedicated Server 검토

요청: ① 수색 폭탄(술래)·섬광탄(스파이)·물풍선(쿠키)을 "내가 바라본 시점에서 던지는" 방식으로(정크랫 기본 공격처럼, 참고: `\3DTagOfChaos\투척 아이템 구현 방식\`). ①-1 섬광탄 자동 조준 없애기. ①-2 물풍선은 플레이어에게 실제로 닿았을 때 발동. ② 술래가 AI에게 돌진해 잡아도 AI가 안 죽음(간혹 죽음). ③ 술래가 플레이어에게 돌진해 잡으면 잡는 동작이 취소됨. (질문) 이동·애니메이션은 어디서 처리하나, AI 경로·잡기·처치 확정은 방장 권한인가, 나중에 Dedicated Server로 바꿀 수 있나.

읽은 코드(2026-11-12 기준 실제 파일): `ToolUser` · `ToolAim` · `ToolShotFx` · `ToolHitReceiver` · `NoiseBombPresenter` · `SearchBombFx` · `EscapeAuthority`(ToolUse·ValidTargets·SearchBomb·DecoyCatch·DecoyWithinReach·MonsterCouldReach·TrackPositions) · `EscapeNet`(EscapeRequest) · `GrabKillAuthority` · `NetSecurityRules` · `PositionHistory` · `PositionTrack` · `NetworkTransformSync` · `MonsterController` · `MonsterGrabKillTrigger` · `MonsterTentacleDash` · `HideOrSeekPlayer`(RequestGrabKill·GrabKillRejected) · `DecoyView` · `DecoyRoute` · `DecoyRouteBook` · `DecoyBrain` · `NetworkDefaults` · `NetEventCodes`, 참고 폴더의 문서 1개·그림 6개.

### 70.0 요약(결론 먼저)

- **②③ 원인은 하나다.** 방장은 "방장 화면에 그려진 술래 위치"를 0.05초마다 기록해 두고, 술래가 보낸 "잡은 순간 내 위치"가 그 기록의 길에서 2 m(쿠키)·6 m(AI) 안인지 본다. 그런데 돌진은 초속 68 m(20 m ÷ 0.294초)이고 위치 동기화는 초당 10번이라, 방장 화면의 원격 술래는 돌진 중 실제보다 7~14 m 뒤에 있다. 게다가 돌진 직전 0.35초는 준비 자세로 서 있어서, 기록을 앞으로 늘려 주는 보정(마지막 속도 × 지연)이 0이 된다. → 방장이 "술래가 그 자리에 있을 수 없다"고 거절한다.
  - 쿠키: 거절 알림(`GrabKillRejected`)이 모두에게 가서 **잡는 동작이 취소**된다(③).
  - AI: 거절 알림이 없어 술래는 빈손으로 잡는 동작을 끝까지 하고 **AI는 살아 있다**(②). 통과하는 경우(긴 돌진·지연이 맞아떨어질 때)만 죽는다.
  - **술래가 방장(호스트)일 때는 정상**이다(기록이 곧 실제 위치). 원격 술래일 때만 실패한다.
- 실제 판정 코드(`PositionTrack`·`NetSecurityRules`)로 모의 실험한 결과, 3~6 m 짧은 돌진에서 쿠키 주장 33~100 %, AI 주장 0~67 %가 거절됐다(70.2.3).
- **고침**: 준비 자세가 시작될 때 "돌진 예고"(시작 위치·방향·출발 시각)를 모두에게 보낸다. 준비 0.35초가 지연보다 길어서, 출발 전에 방장과 모든 화면이 돌진 길을 안다. 방장은 주장 위치가 "예고된 돌진 길 위, 그 시각까지 갈 수 있는 거리 안"이면 인정한다. 허용 오차(2 m)는 늘리지 않는다(70.2.5).
- **① 투척**: 지금 세 가지 모두 "실제로 날아가는 물체"가 없다(물풍선·섬광탄 = 대상을 미리 골라 놓고 그리는 포물선 연출, 수색 폭탄 = 10 m 앞 즉시 판정). 공통 투척 시스템을 새로 만든다: 카메라 가운데 광선으로 목표 지점 → 손에서 포물선 속도 계산 → 중력·튕김·구름이 있는 투사체. 궤적은 모든 화면이 같은 수식으로 계산하고, **닿음·폭발 판정은 방장이 한 번만** 한다(70.3).
- **권한 구조**: 이동은 조작하는 사람 화면, 판정은 "화면이 주장 → 방장이 검증·확정". 서버(Photon)는 중계만 한다. Dedicated Server로 가는 길은 열려 있지만 이동 권한과 전송 계층이 걸림돌이다(70.1).

### 70.1 질문 답 — 누가 무엇을 처리하나

| 항목 | 지금 처리하는 곳 | 근거 |
| --- | --- | --- |
| 내 캐릭터 이동(쿠키·술래) | **조작하는 사람 화면**(Rigidbody 물리) | `HideOrSeekPlayer.FixedUpdate`·`MonsterController.FixedUpdate`의 `if (!pv.IsMine) return;`, 원격은 `rb.isKinematic = !pv.IsMine` |
| 위치 전달 | 소유자 → 모두, 초당 10번(위치·회전·상태 번호) | `NetworkTransformSync.Write`, `PhotonNetwork.SerializationRate = CharacterSyncRate(10)` |
| 남의 캐릭터 그리기 | 각 화면이 받은 위치로 부드럽게 따라감(초당 비율 10, 10 m 넘게 벌어지면 순간이동) | `NetworkTransformSync.Interpolate` |
| 애니메이션 | **각 화면이 직접 재생**. 네트워크로는 상태 번호만 온다(걷기·달리기·돌진·잡기…) | `ChangeState(networkSync.RemoteState)`, 던지기·휘두르기는 `ToolHit` 이벤트를 받아 각 화면이 재생 |
| 서버(Photon Cloud) | **중계만**. 게임 규칙·물리·판정 없음 | PUN2 구조 |
| AI 판단·경로 | **방장** `DecoyBrain`이 정해 방 속성 `DR_<id>`로 공유 → 모든 화면이 같은 경로 + 같은 시계(`PhotonNetwork.Time`)로 위치를 계산 | `DecoyRoute.Sample`, `DecoyRouteBook` |
| AI 잡기 | 술래 화면이 주장(본 위치·시각) → **방장이 검증·확정** → 상태(`EscapeState`) | `DecoyView.RequestCatch` → `EscapeAuthority.DecoyCatch` |
| 플레이어 처치 | 술래 화면이 주장(모두에게 RPC — 연출을 먼저 시작) → **방장이 검증** → 확정(`HitCount`) 또는 거절(`GrabKillRejected`) | `MonsterGrabKillTrigger.TryGrabKill` → `GrabKillAuthority.TryConfirm` |
| 아이템·상자·수리·탈출·도구 명중 | 요청(`EscapeOp`) → **방장** `EscapeAuthority` → 상태·알림 | `EscapeManager.Request`, `ToolHit` |
| 이동 감시 | 방장이 속도·스태미나만 살핌(막지 않고 "의심" 표시 → 위치가 중요한 요청을 잠깐 무시) | `EscapeAuthority.TrackPositions`, `NetSecurityRules.IsPlausibleMove` |

한 줄로: **"소유자 권한 이동 + 방장이 검증하는 주장(claim)"** 구조다. 서버 권한(server-authoritative)이 아니다. 방장이 나가면 PUN이 다음 사람을 방장으로 올리고, 방장 전용 기록(`PositionHistory`·AI 스태미나 등)은 새 방장이 다시 쌓는다.

#### 70.1.1 Dedicated Server 전환 검토

**이미 유리한 점**
- 판정 코드가 한곳에 모여 있다: `EscapeAuthority`(1,535줄)·`GrabKillAuthority`·`DecoyBrain`·`PositionHistory`·`RoomPropertyGuard`.
- 규칙이 네트워크를 모르는 순수 계산으로 떨어져 있다: `NetSecurityRules`·`PositionTrack`·`DecoyRoute`·`ToolAim`·`ColaCannonRules`·`PumpkinCarriageRules`·`SirenCage` — 서버에서 그대로 쓸 수 있고 EditMode 시험이 있다.
- "주장 → 되돌려 검증"(지연 보정) 설계는 Dedicated Server에서도 표준 방식이라 그대로 옮겨 간다.

**걸림돌**
1. **이동이 소유자 권한**이다. 서버가 위치를 계산하지 않으므로 속도·순간이동 조작을 근본적으로 막지 못한다(지금은 의심 표시뿐). 서버 권한 이동으로 바꾸려면 입력 전송 + 서버 물리 + 클라이언트 예측·보정이 필요하다 — 가장 큰 작업.
2. **전송 계층이 코드에 박혀 있다**: `PhotonNetwork.IsMasterClient` 54곳(28개 파일), `PhotonNetwork.Time` 91곳, `RaiseEvent` 12곳, `SetCustomProperties` 15곳, `[PunRPC]` 6개, `OnPhotonSerializeView` 2개 파일.
3. **판정이 Unity 씬에 기대고 있다**(레이캐스트·NavMesh·충돌체). 서버도 맵 씬을 띄운 Unity(헤드리스)여야 한다.
4. 방장도 플레이어라고 가정한 곳이 있다(예: `EscapeManager.Request`의 `if (IsMasterClient) authority.Handle(r)` 지름길, 인원 수 계산).

**권장 경로(단계)**
- **0단계(지금)**: PUN 유지. 판정 정확도를 고친다(이 절).
- **1단계 "헤드리스 방장"**: 플레이하지 않는 Unity 인스턴스(서버 PC·클라우드)를 방에 넣고 항상 방장으로 고정한다(`PhotonNetwork.SetMasterClient`). 판정이 특정 플레이어 PC에서 돌지 않으므로 호스트 유리·방장 교체 끊김·방장 조작이 사라진다. 코드 변경은 "방장이 캐릭터가 없는 경우" 처리와 화면·소리 끄기 정도 — **Dedicated Server 이점의 대부분을 적은 비용으로 얻는다.**
- **2단계 "진짜 Dedicated Server"**: 서버 권한 이동 + 전송 교체(Photon Fusion 서버 모드, Photon Server 플러그인, Mirror/NGO 등). 걸림돌 1·2를 모두 풀어야 한다.

**이번 작업부터 지킬 원칙(전환 비용을 늘리지 않게)**
- 새 판정은 **순수 계산 클래스**로 만든다(`DashWindow`, `BallisticSim`, `ThrowSolver`) — Unity 씬 접근은 인자로 받는다.
- 새 코드는 `PhotonNetwork.IsMasterClient`·`PhotonNetwork.Time`을 직접 부르지 않고 얇은 래퍼를 쓴다. 기존 54곳은 이번에 건드리지 않는다(나중에 한 번에 치환).

```csharp
// Core/NetAuthority.cs (새 파일) — 판정을 맡은 쪽인지와 공용 시계. 지금은 PUN 방장, 나중에 서버로 바꿀 한 곳.
public static class NetAuthority
{
    public static bool IsAuthority => PhotonNetwork.IsMasterClient;   // 2단계: 서버 프로세스에서만 true
    public static double Time => PhotonNetwork.Time;
    public static int Stamp => PhotonNetwork.ServerTimestamp;
    public static float AgeOf(int stamp) => unchecked(PhotonNetwork.ServerTimestamp - stamp) / 1000f;
}
```

- 투사체·돌진 판정은 "방장만 아는 것"에 기대지 않게 한다: 진행 중인 투사체·돌진 예고는 모든 화면이 갖고 있어서, 방장이 바뀌어도(또는 서버가 맡아도) 이어서 판정한다.

### 70.2 돌진 잡기 판정 분석(②③)

#### 70.2.1 지금 흐름(코드 그대로)

**돌진** — `MonsterController`
1. Shift → `dashWindupRemaining = 0.35`(준비 자세, 제자리·방향 고정).
2. 0.35초 뒤 `tentacleDash.TryStartDash(dashWindupForward)` → `FixedUpdateDash`가 물리 스텝(0.02초)마다 `rb.linearVelocity = 방향 × 68 m/s`(한 스텝 1.36 m).
3. 스텝마다 `TryStopBeforeCookieOnDashPath`가 Cookie 레이어(쿠키·AI 둘 다 여기 있다 — 확인함)를 구로 훑어, 걸리면 그 앞까지만 가고 `grabKillTrigger.TryCatchOnContact(hitCookie, hitDecoy)`.

**쿠키 처치** — `MonsterGrabKillTrigger.TryGrabKill` → `HideOrSeekPlayer.RequestGrabKill`(RPC, 모두) → 방장 `GrabKillAuthority.TryConfirm`
```csharp
// 술래 화면: 주장 = (내 위치, 내가 본 쿠키 위치, 시각)
cookiePv.RPC(HideOrSeekPlayer.RpcRequestGrabKill, RpcTarget.All, monsterPv.ViewID,
    monsterPv.transform.position, cookie.transform.position, PhotonNetwork.ServerTimestamp);

// 방장: 주장한 술래 위치가 방장 기록의 길에서 벗어난 거리
float lead = monster.View.IsMine ? 0f : NetSecurityRules.RemoteLead(age);           // 지연 + 0.15초
bool monsterKnown = monsterTrack.TryMinDistanceLeading(claim.Monster, from, now, monsterNow, lead, out float monsterError);
...
if (monsterPathError > GrabClaimPathTolerance /* 2 m */) return GrabVerdict.MonsterMismatch;   // → 거절
```
거절되면 `pv.RPC(RpcGrabKillRejected, RpcTarget.All, …)` → 모든 화면이 붙잡힘 연출을 끝내고 술래 화면은 `monster.CancelGrabKill()` — **③의 "잡는 동작이 취소"가 바로 이 경로다.**

**AI 잡기** — `MonsterGrabKillTrigger.TryGrabDecoy` → `DecoyView.RequestCatch` → 방장 `EscapeAuthority.DecoyCatch`
```csharp
// 술래 화면
onCooldown = true; monsterController.PlayGrabKill(); decoy.RequestCatch();   // 잡는 동작을 먼저 시작
manager.Request(EscapeOp.DecoyCatch, id, PhotonNetwork.ServerTimestamp, transform.position);

// 방장: DecoyWithinReach
float error = DecoyRoute.MinDistance(route, seen, from, now);                 // AI가 본 자리에 있었나(2 m)
bool reach = MonsterCouldReach(actor, seen, from, now, age, out float monsterGap);   // 술래 기록이 그 자리 6 m 안을 지났나
bool ok = age <= 0.6f && age >= -0.1f && error <= 2f && reach;
```
`ok`가 false면 `return false`로 끝난다. **술래에게 알리는 코드가 없다** → 빈손 잡기 동작 2.63초, AI는 그대로(②).

**방장의 기록** — `PositionHistory.Update`
```csharp
track.Record(now, c.gameObject.transform.position);   // 0.05초마다, "방장 화면에 그려진" 위치
```
원격 캐릭터의 `transform.position`은 `NetworkTransformSync.Interpolate`가 받은 위치를 향해 초당 비율 10으로 따라가는 값이다.

#### 70.2.2 숫자로 본 어긋남

| 값 | 크기 | 출처 |
| --- | --- | --- |
| 돌진 속도 | 20 m ÷ 0.294초 = **68 m/s** | `GameSettings` (실측) |
| 물리 한 스텝 이동 | 1.36 m | `fixedDeltaTime 0.02` |
| 위치 패킷 간격 | 0.1초 = 돌진 중 **6.8 m** | `SerializationRate 10` |
| 주장(RPC) 전송 | 다음 전송 틱(초당 30번) — **위치 패킷보다 먼저 도착**하기 쉽다 | `SendRate 30` |
| 방장 화면 보간 | 초당 비율 10(절반 따라잡는 데 약 0.07초), 10 m 넘으면 순간이동 | `Interpolate` |
| 방장 기록 간격 | 0.05초(그려진 위치) | `PositionHistory.SampleInterval` |
| 앞으로 늘리기 | (그려진 위치의 마지막 두 기록 속도, 상한 60 m/s) × (지연 + 0.15초) | `PositionTrack.Velocity`·`RemoteLead` |
| 허용 오차 | 쿠키 주장 2 m, AI는 술래 기록이 6 m 안 | `GrabClaimPathTolerance`, `InteractReach` |

허용 오차 2 m는 걷기·달리기(4~8 m/s) 기준 0.25~0.5초분이지만, 돌진에서는 **0.03초분**이다. 지연(0.04~0.15초) + 패킷 간격(0~0.1초) + 보간 지연(약 0.1초)을 합친 0.15~0.35초 동안 술래는 10~24 m를 간다.

#### 70.2.3 모의 실험(실제 판정 클래스 사용, Unity 에디터에서 계산)

조건: 술래가 0.35초 서 있다가 68 m/s로 D m 돌진해 닿는 순간 주장. 방장은 지연 L 뒤 패킷을 받아 화면에 보간해 그리고 0.05초마다 기록. 패킷 타이밍 3가지. `PositionTrack.TryMinDistanceLeading`·`NetSecurityRules` 실제 코드로 계산.

| 돌진 거리 | 지연 | 쿠키 주장: 술래 위치 오차(허용 2 m) | AI 주장: 술래 기록까지 거리(허용 6 m) |
| --- | --- | --- | --- |
| 3 m | 40 ms | 1.9~3.0 m — **거절 2/3** | 4.2~5.3 m — 거절 0/3 |
| 6 m | 40 ms | 2.4~6.0 m — **거절 3/3** | 4.7~8.3 m — **거절 2/3** |
| 10 m | 40 ms | 0.0~1.9 m — 거절 0/3 | 0.3~4.2 m — 거절 0/3 |
| 15 m | 40 ms | 0.0~3.3 m — 거절 1/3 | 2.2~5.6 m — 거절 0/3 |
| 20 m | 40 ms | 0.0~0.8 m — 거절 0/3 | 0.0~3.1 m — 거절 0/3 |
| 3 m | 80 ms | 1.1~3.0 m — **거절 2/3** | 3.4~5.3 m — 거절 0/3 |
| 6 m | 80 ms | 0.0~3.8 m — 거절 1/3 | 0.5~6.1 m — 거절 1/3 |
| 6 m | 150 ms | 0.1~5.1 m — **거절 2/3** | 2.4~7.4 m — 거절 1/3 |
| 10 m | 150 ms | 0.0~6.6 m — 거절 1/3 | 0.0~8.9 m — 거절 1/3 |

- **가까이에서 돌진할수록 잘 실패한다**: 닿을 때까지 방장이 돌진 패킷을 하나도 못 받아, 기록상 술래는 아직 출발 전(속도 0)이다. 긴 돌진은 패킷 1~2개가 도착해 "늘리기"가 덮어 준다.
- 실제 플레이는 쿠키가 움직이고 프레임이 흔들리므로 표보다 나쁠 수 있다. AI는 아래 C6·C7이 더해진다.
- 이 실험은 한 대에서 한 계산이다. 실제 두 대 재현은 단계 DG1에서 한다.

#### 70.2.4 원인 목록

| # | 원인 | 영향 |
| --- | --- | --- |
| C1 | 방장 기록이 "그려진 위치"(초당 10번 패킷 + 보간)라 돌진 중 실제보다 7~14 m 뒤 | ②③ 주원인 |
| C2 | 앞으로 늘리기가 그려진 위치의 속도를 쓴다 — 준비 자세 0.35초 동안 서 있어서 출발 직후 속도 = 0 | ②③ 주원인 |
| C3 | 주장(RPC, 초당 30번 틱)이 위치 패킷(초당 10번)보다 먼저 도착 | C1을 키움 |
| C4 | 허용 오차(2 m·6 m)가 걷기·달리기 속도 기준 | 돌진에는 0.03~0.09초분 |
| C5 | 주장 위치가 이번 물리 스텝 이동 전의 `transform.position`(보간 켜짐) — 실제 멈춘 곳보다 최대 1.4~2.7 m 뒤. 잡기 거리 한도 5.37 m(몸 앞면 1.87 + 잡기 3 + 여유 0.5) 대비 최악 5.2 m | 드물게 OutOfReach |
| C6 | (AI) 방장이 AI 경로를 바꾼 직후 — 도망·지그재그는 **술래가 다가올 때** 일어난다 — 술래 화면은 0.05~0.15초 동안 옛 경로로 그리는데 방장은 새 경로로만 비교. 달리는 AI에서 0.3~1 m, 지연이 크면 2 m 근처 | ② 보조 원인("AI 이동 경로와 술래 위치 판정 불일치") |
| C7 | (AI) 거절을 술래에게 알리지 않음 + 경로 없는 AI는 0.2초마다 잰 `lastPositions`로만 잼(`IsNear`) | ② "잡았는데 안 죽음"으로 보이는 이유 |
| C8 | 다른 화면에서 술래 돌진이 10 m 넘게 벌어지면 순간이동으로 보임(같은 뿌리의 연출 문제) | 보는 사람 화면 |

**확인 방법(사용자 쪽에서도 가능)**: 방장 PC의 로그에 `[GrabKill] Rejected (MonsterMismatch): … path error cookie x / monster y m`, `[GrabKill] Decoy N rejected: … monster gap y m`가 찍힌다. 술래가 호스트인 판에서는 생기지 않아야 한다.

#### 70.2.5 고침 설계

**D1. 돌진 예고(핵심)** — 준비 자세가 시작될 때 시작 위치·방향·출발 시각을 모두에게 보낸다. 준비 0.35초 > 지연이므로 출발 전에 도착한다.

```csharp
// Monster/DashWindow.cs (새 파일, 순수 계산 — EditMode 시험)
public struct DashWindow
{
    public Vector3 Start, Direction;      // Direction은 수평 단위 벡터
    public double MoveStartsAt;           // 출발 시각(공용 시계)
    public float Speed, Distance;         // 68 m/s, 20 m

    public double MoveEndsAt => MoveStartsAt + Distance / Speed;
    public bool Covers(double t, float slack) => t >= MoveStartsAt - slack && t <= MoveEndsAt + slack;

    // t 시각까지 돌진으로 갈 수 있는 거리
    public float ReachableAt(double t) => Mathf.Clamp((float)(t - MoveStartsAt) * Speed, 0f, Distance);

    // 주장한 위치가 "시작 ~ 그 시각까지 갈 수 있는 곳" 선분에서 벗어난 수평 거리
    public float PathError(Vector3 claimed, double t, float timeSlack)
    {
        Vector3 a = Start, b = Start + Direction * ReachableAt(t + timeSlack);
        a.y = b.y = claimed.y;            // 경사·계단은 높이 검사가 따로 본다
        return PositionTrack.SegmentDistance(claimed, a, b);
    }
}
```

```csharp
// MonsterController.Update — 준비 자세 시작(지금 코드에 RPC 한 줄 추가)
if (PlayerInput.TentacleDashPressed && tentacleDash.CooldownLeft <= 0f && !tentacleDash.IsDashing)
{
    dashWindupRemaining = DashWindupSeconds;
    dashWindupForward = viewSwitcher != null && viewSwitcher.IsFirstPerson ? viewSwitcher.YawRotation * Vector3.forward : transform.forward;
    pv.RPC(nameof(DashIntent), RpcTarget.All, rb.position, dashWindupForward, NetAuthority.Time + DashWindupSeconds);
    ...
}

[PunRPC]
private void DashIntent(Vector3 start, Vector3 direction, double moveStartsAt, PhotonMessageInfo info)
{
    if (info.Sender != pv.Owner) return;                       // 그 술래의 주인만
    var window = new DashWindow { Start = start, Direction = direction.normalized, MoveStartsAt = moveStartsAt,
                                  Speed = GameSettings.Current.TentacleDashDistance / GameSettings.Current.TentacleDashDuration,
                                  Distance = GameSettings.Current.TentacleDashDistance };
    MonsterDashLedger.Record(pv.ViewID, window, info.SentServerTime);   // 모든 화면이 보관(방장이 바뀌어도 이어진다)
    if (!pv.IsMine) remoteDash = window;                       // 원격 화면: 출발 시각부터 길 따라 직접 움직인다(D6)
}
```

```csharp
// Monster/MonsterDashLedger.cs (새 파일) — 술래별 최근 돌진 예고. 방장은 받을 때 검증한다.
public static class MonsterDashLedger
{
    private static readonly Dictionary<int, DashWindow> windows = new Dictionary<int, DashWindow>();
    private const float CooldownSlack = 0.3f, StartTolerance = 2f, IntentMaxAge = 0.5f;

    public static void Record(int viewId, DashWindow w, double sentAt)
    {
        if (NetAuthority.IsAuthority)
        {
            // 쿨타임보다 자주 예고할 수 없다 · 출발 시각은 보낸 시각 + 준비 시간 근처여야 한다 · 시작 위치는 방장 기록 근처여야 한다
            if (windows.TryGetValue(viewId, out DashWindow last) && w.MoveStartsAt < last.MoveStartsAt + GameSettings.Current.TentacleDashCooldown - CooldownSlack) return;
            if (Math.Abs(w.MoveStartsAt - (sentAt + MonsterController.DashWindupSeconds)) > IntentMaxAge) return;
            if (PositionHistory.TryGet(viewId, out PositionTrack t)
                && t.TryMinDistance(w.Start, sentAt - 0.5, NetAuthority.Time, w.Start, out float off) && off > StartTolerance) return;
        }
        windows[viewId] = w;
    }

    public static bool TryGet(int viewId, double at, out DashWindow w) => windows.TryGetValue(viewId, out w) && w.Covers(at, 0.5f);
}
```
조작 대비: 예고는 쿨타임(5초)마다 한 번, 길이는 20 m, 시작 위치는 방장 기록 2 m 안, 갈 수 있는 거리는 지난 시간 × 속도. 지금보다 술래 화면을 더 믿는 부분은 "예고한 방향으로 실제로 돌진했다"는 것뿐이다.

**D2. 판정에 돌진 길을 넣는다** — 기록 오차와 돌진 길 오차 중 작은 쪽.

```csharp
// GrabKillAuthority.Judge — monsterError 계산 뒤
double seenAt = now - Mathf.Max(0f, age);
if (MonsterDashLedger.TryGet(monster.View.ViewID, seenAt, out DashWindow dash))
    monsterError = Mathf.Min(monsterError, dash.PathError(claim.Monster, seenAt, DashTimeSlack /* 0.1초 */));
```
```csharp
// EscapeAuthority.MonsterCouldReach — AI도 같은 규칙. 돌진 길이 AI가 있던 자리 InteractReach 안을 지났는지.
if (MonsterDashLedger.TryGet(monster.View.ViewID, now - age, out DashWindow dash))
    gap = Mathf.Min(gap, dash.PathError(seen, now - age, DashTimeSlack));
return gap <= InteractReach;
```
허용 오차(2 m·6 m)는 그대로 둔다. 숫자를 키워 덮는 방식은 쓰지 않는다(20 m를 덮으려면 사실상 검증이 없어진다).

**D3. 주장 위치를 물리 위치로** — 술래 화면이 실제로 멈출 자리(물리 위치 + 이번 스텝 이동)를 보낸다(C5).

```csharp
// MonsterGrabKillTrigger.TryCatchOnContact(cookie, decoy, Vector3 stopAt)   ← FixedUpdateDash가 rb.position + velocity * dt를 넘긴다
// TryGrabKill(cookie, stopAt): RPC의 술래 위치 인자를 monsterPv.transform.position 대신 stopAt으로
```

**D4. 방장 기록을 패킷 기준으로** — 그려진 위치 대신 "받은 위치 + 보낸 시각"을 기록한다. 보간 지연이 기록에서 빠지고, 서버로 옮겨도 같은 코드다.

```csharp
// MonsterController·HideOrSeekPlayer.OnPhotonSerializeView
else
{
    networkSync.Read(stream, transform);
    PositionHistory.RecordRemote(pv.ViewID, info.SentServerTime, networkSync.RemotePosition);   // 원격: 패킷마다
}
// PositionHistory.Update: 내 캐릭터(IsMine)만 0.05초마다 표본. 원격은 RecordRemote가 채운다.
```
이러면 `RemoteLead`의 "보간 지연 0.15초" 보정이 필요 없어진다(지연 보정만 남긴다). 걷다가 잡는 보통 잡기(§46)도 더 정확해진다 — 기존 시험(`Request1031Tests`) 기대값을 함께 맞춘다.

**D5. AI 쪽 보강**
- 경로 이력(C6): `DecoyRouteBook`이 바뀌기 직전 경로를 0.5초 보관하고, 비교 구간 중 새 경로 시작 전(그리고 시작 뒤 0.3초까지 — 술래 화면이 아직 옛 경로일 수 있는 시간)은 옛 경로로도 잰다.

```csharp
// DecoyRouteBook
private readonly Dictionary<int, DecoyRoute> previous = new Dictionary<int, DecoyRoute>();
public const float RouteSwitchGrace = 0.3f;

public void SetLocal(int id, DecoyRoute route)
{
    if (routes.TryGetValue(id, out DecoyRoute old)) previous[id] = old;   // Read()도 같은 처리
    routes[id] = route; Revision++;
}

// [from, to] 동안 AI가 point에 가장 가까이 온 거리 — 지금 경로 + (겹치는 동안) 직전 경로
public float MinDistance(int id, Vector3 point, double from, double to)
{
    if (!routes.TryGetValue(id, out DecoyRoute cur)) return float.MaxValue;
    float best = DecoyRoute.MinDistance(cur, point, Math.Max(from, cur.StartAt), to);
    if (previous.TryGetValue(id, out DecoyRoute prev) && from < cur.StartAt + RouteSwitchGrace)
        best = Mathf.Min(best, DecoyRoute.MinDistance(prev, point, from, Math.Min(to, cur.StartAt + RouteSwitchGrace)));
    return best;
}
```
- 경로 없는 AI(서 있는 AI)도 `IsNear(lastPositions)` 대신 `MonsterCouldReach`(기록 + 돌진 길)로 잰다.
- 거절 알림(C7): 방장이 거절하면 요청한 술래에게만 `EscapeNoticeKind.DecoyCatchRejected`(AI 번호)를 보낸다 → 술래 화면은 `monster.CancelGrabKill()`로 동작을 끊고 바로 다시 잡을 수 있다. 쿠키 처치의 `GrabKillRejected`와 같은 모양으로 맞춘다.

**D6. 다른 화면의 돌진 표시(C8)** — 예고를 받은 원격 화면은 출발 시각부터 길 따라 직접 움직인다. 술래 화면은 돌진이 끝나면(다 감·벽에 막힘·닿음) `DashEnd(끝 위치)`를 보낸다.

```csharp
// MonsterController.Update — 원격
if (!pv.IsMine)
{
    double t = NetAuthority.Time;
    if (remoteDash.Covers(t, 0f) && !remoteDashEnded)
        transform.position = SnapToGround(remoteDash.Start + remoteDash.Direction * remoteDash.ReachableAt(t));
    else networkSync.Interpolate(transform, Time.deltaTime);
    ChangeState(networkSync.RemoteState);
    return;
}
```
벽에 막혀 일찍 끝난 돌진은 `DashEnd`가 오기 전까지 다른 화면에서 조금 더 나아가 보일 수 있다(지연만큼, 최대 약 0.1초 = 6 m) → `DashEnd` 위치로 0.1초에 걸쳐 되돌린다. 판정에는 영향이 없다(판정은 주장 위치 기준).

**D7. (선택) 보류 판정** — 기록이 주장 시각까지 못 왔고 돌진 예고도 없으면, 최대 0.25초 기다렸다가 판정한다(그동안 연출은 지금처럼 진행). 돌진 외의 급한 이동(대포 착지 직후 잡기 등)까지 덮는 안전망. D1~D5 뒤에도 거절 로그가 남으면 넣는다.

**하지 않는 것**: 동기화 빈도를 30으로 올리기(트래픽 3배인데 68 m/s에는 여전히 부족), 허용 오차 키우기, "잡기 확정 뒤에야 동작 시작"으로 바꾸기(술래 화면 반응이 지연만큼 늦어진다 — 지금처럼 먼저 시작하고 거절을 드물게 만드는 쪽을 택함. 70.4 Q5).

#### 70.2.6 검증 방법

- **한 대 재현 도구**(DG1): `OfflineModeBootstrap`에 "원격 술래 흉내" 스위치 — 방장 기록에 실제 위치 대신 `지연 L + 초당 10번 패킷 + 보간`을 거친 복사본을 넣는다. 고치기 전 거절이 재현되는지, 고친 뒤 0인지 본다.
- **두 대 재현**: 에디터 + 빌드 한 대, PUN 지연 시뮬레이션(`PhotonNetwork.NetworkingClient.LoadBalancingPeer.NetworkSimulationSettings` 지연 80·150 ms, 흔들림 20 ms). 술래 = 비방장. 쿠키 20회·AI 20회 돌진 잡기(3 m·6 m·10 m·20 m).
- **EditMode 시험**: 70.2.3 표를 시험으로 고정(고친 뒤 거절 0), `DashWindow.PathError`, 쿨타임보다 잦은 예고 거부, 경로 이력 `MinDistance`, 패킷 기준 기록.
- 합격 기준: 지연 150 ms에서 돌진 접촉 잡기 거절 0/40, 걷다가 잡기 회귀 없음, 예고 없는 20 m 순간이동 주장은 여전히 거절.

### 70.3 투척 아이템(①)

#### 70.3.1 지금 구조와 문제

| | 물풍선 | 섬광탄 | 수색 폭탄 |
| --- | --- | --- | --- |
| 쓰는 곳 | `ToolUser.Use` | `ToolUser.Use` | `NoiseBombPresenter.UpdateSearch` |
| 목표 정하기 | 전방 45° 부채꼴에서 가장 가까운 사람(`PickTarget`) **자동 조준**, 없으면 보는 곳 땅 | 같음(**자동 조준**) | 카메라 수평 방향 **10 m 앞 땅**(고정) |
| 날아가는 것 | `ToolShotFx.ThrowBalloon` — 대상을 **따라가는** 포물선 그림 | `ToolShotFx.ThrowCanister` — 포물선 그림(흰 캡슐) | **없음**(즉시 판정) |
| 충돌 | 없음(벽·천장을 뚫고 지나감) | 없음 | 없음 |
| 누가 맞나 | 던질 때 고른 한 명(방장은 거리만 확인) | 던질 때 떨어질 자리 둘레를 **던진 사람 화면이** 모음 | 방장이 그 자리 둘레 진짜 사람 |
| 맞는 시각 | 방장이 정한 `hitAt`(손 떠남 0.35초 + 거리로 정한 비행 시간) | 같음 | 즉시 |

```csharp
// ToolUser.Use — 지금 섬광탄(물풍선도 같은 꼴)
IGameCharacter aimed = PickTarget(aim, tool.Range, ToolAim.BalloonHalfAngle, true);            // ← 자동 조준
point = aimed != null ? aimed.gameObject.transform.position : GroundAhead(cam, origin, aim, tool.Range);
CollectInSphere(point, tool.HitRadius, targets, 16, true);                                     // ← 맞을 사람을 던지는 순간 정함
```
즉 "던진다"는 느낌은 그림뿐이고, 결과는 클릭하는 순간 이미 정해진다. 벽 뒤 사람도 맞고, 피할 수도 없다.

#### 70.3.2 참고 문서와의 대조

참고 폴더(설계안 그림·문서)의 요구: 카메라 가운데 레이캐스트로 목표 지점 → 45° 포물선 → 부딪히면 튕기고 구른 뒤 → 일정 시간 뒤 폭발. 섬광탄 8 m(최대 10 m, 꼭대기 약 2.0 m), 수색 폭탄 10 m(최대 12 m, 꼭대기 약 2.5 m). 방장이 투사체와 폭발을 관리, 폭발 판정은 방장에서 한 번. 점선 미리보기(장애물에 가리면 끊기). 새 투척 아이템이 늘 수 있게 확장성.

**따르는 것**: 위 전부. 클래스 나누기도 문서 제안과 같다(이름만 프로젝트 규칙에 맞춤).

**다르게 하는 것 하나 — Rigidbody 대신 "같은 수식 계산"**
문서는 `Rigidbody.linearVelocity`로 발사한다고 적었다. 그대로 하면 화면마다 물리 결과가 조금씩 달라 **같은 자리에서 터지지 않는다**. 방장의 Rigidbody만 믿고 위치를 동기화하면 초당 10번이라 끊겨 보이고 지연만큼 늦다. 그래서:
- 중력·튕김·구름을 직접 계산하는 작은 시뮬레이션(`BallisticSim`)을 만들고, **모든 화면이 같은 입력(시작점·속도·출발 시각)으로 같은 계산**을 한다 → 추가 동기화 없이 어디서나 같은 궤적.
- 벽·바닥과의 충돌은 Unity 충돌체에 구를 쏘아(`Physics.SphereCast`) 찾는다 — "실제 물리 충돌"이 맞다. 캐릭터와의 닿음은 방장이 검사한다.
- 보이는 느낌(포물선·튕김·구름)은 Rigidbody와 같다. 얻는 것: 화면 간 일치, 던진 사람 화면 즉시 반응, 서버 이전 쉬움, EditMode 시험 가능.

#### 70.3.3 새 구조

```
던지는 사람 화면                     방장(권한)                             모든 화면
───────────────────────────────────────────────────────────────────────────────────────────
들고 있는 동안: 조준점 + 점선 궤적 미리보기(같은 계산)
클릭 → 던지는 동작
0.35초 뒤 손을 떠남(그 순간 보는 방향으로)
 ├ 예측 투사체를 내 화면에 바로 생성
 └ EscapeOp.Throw(칸, 시작점, 속도, 시각) ─→ 검증: 횟수·쿨타임·시작점이 그 사람 손 근처·속도 상한·시각
                                          ├ 통과: ProjectileSpawn(id, 아이템, 주인, 시작점, 속도, t0) ─→ 같은 계산으로 날아감
                                          │        (던진 사람은 예측 투사체를 이것으로 바꿈)
                                          └ 거절: 던진 사람에게만 알림 → 예측 투사체 지움
                                          물리 스텝마다 진행:
                                           · 물풍선: 캐릭터 몸에 닿으면 → 그 사람 명중
                                           · 섬광탄·수색 폭탄: 첫 충돌 뒤 시한이 지나면 → 그 자리 둘레 대상 계산
                                          └ ToolHit(아이템, 주인, 대상들, 터진 자리, 시각, id) ─────→ 투사체 지우고 기존 효과
                                                                                                   (갇힘·섬광·기침 — ToolHitReceiver.Apply 그대로)
```
- 효과(갇힘 5초, 섬광 5초 + 기절 3초, 기침)와 그 수치는 바꾸지 않는다. 바뀌는 것은 "어디로 날아가 언제 누구에게 닿는가"뿐이다.
- 진행 중인 투사체 목록은 모든 화면이 갖는다 → 방장이 바뀌면 새 방장이 이어서 판정한다.

#### 70.3.4 코드

**설정(아이템마다 에셋 하나) — 새 투척 아이템은 에셋만 추가**
```csharp
// Escape/Projectile/ProjectileConfigSO.cs
[CreateAssetMenu(menuName = "TagOfChaos/Escape/Projectile", fileName = "Projectile_")]
public class ProjectileConfigSO : ScriptableObject
{
    [Header("Throw")]
    [Min(1f)] public float baseRange = 8f;        // 허공을 볼 때 떨어지는 거리
    [Min(1f)] public float maxRange = 10f;        // 바닥·벽을 봐도 이보다 멀리는 안 간다
    [Range(10f, 75f)] public float launchAngle = 45f;
    [Header("Flight")]
    [Min(0.02f)] public float radius = 0.12f;
    [Min(1f)] public float gravity = 9.81f;
    [Range(0f, 0.9f)] public float bounciness = 0.35f;   // 부딪힌 면 방향 속도를 이만큼 되돌린다
    [Range(0f, 1f)] public float surfaceFriction = 0.25f; // 부딪힐 때마다 면을 따라가는 속도가 줄어든다(구름)
    [Min(0f)] public float restSpeed = 0.4f;             // 이보다 느려지면 멈춘 것으로
    [Header("Trigger")]
    public bool hitsCharacters;                   // 물풍선: 캐릭터 몸에 닿으면 발동
    [Min(0f)] public float fuseAfterImpact = 1f;  // 첫 충돌 뒤 이 시간에 폭발(0 = 닿는 즉시)
    [Min(0.5f)] public float maxLifeSeconds = 4f; // 아무것도 안 닿아도 이때 폭발
    [Header("Look")]
    public GameObject model;                      // 날아가는 모습(없으면 아이템 모델)
}
```
`ToolSO`에 `[SerializeField] private ProjectileConfigSO projectile;` + `public ProjectileConfigSO Projectile => projectile;` 추가. `IsThrown`은 `projectile != null`로.

**던지는 속도 계산(순수 계산)**
```csharp
// Escape/Projectile/ThrowSolver.cs
public static class ThrowSolver
{
    // 카메라 가운데 광선이 닿은 곳. 허공이면 baseRange 앞의 땅. 사거리(maxRange) 밖이면 안으로 당긴다.
    public static Vector3 TargetPoint(Ray aim, Vector3 origin, ProjectileConfigSO c, int worldMask, float cameraToOrigin)
    {
        bool looked = Physics.Raycast(aim, out RaycastHit hit, c.maxRange + cameraToOrigin, worldMask, QueryTriggerInteraction.Ignore);
        Vector3 point = looked ? hit.point : aim.origin + aim.direction * (c.baseRange + cameraToOrigin);
        Vector3 flat = new Vector3(point.x - origin.x, 0f, point.z - origin.z);
        bool pulledIn = flat.magnitude > c.maxRange;
        if (pulledIn) point = new Vector3(origin.x, point.y, origin.z) + flat.normalized * c.maxRange;
        // 허공을 봤거나 사거리 안으로 당겨진 경우: 그 아래 땅을 목표로 삼는다
        if ((!looked || pulledIn) && Physics.Raycast(point + Vector3.up * 2f, Vector3.down, out RaycastHit ground, 30f, worldMask, QueryTriggerInteraction.Ignore))
            point = ground.point;
        return point;
    }

    // 방장 검증용 상한: 평지에서 maxRange를 던지는 속도(45°일 때 √(g·d))
    public static float MaxSpeed(ProjectileConfigSO c) =>
        LaunchVelocity(Vector3.zero, Vector3.forward * c.maxRange, c.launchAngle, c.gravity).magnitude;

    // origin에서 target에 떨어지는 처음 속도. 목표가 높으면 각을 세운다.
    //   h = d·tanθ − g·d² / (2·v²·cos²θ)  →  v² = g·d² / (2·cos²θ·(d·tanθ − h))
    public static Vector3 LaunchVelocity(Vector3 origin, Vector3 target, float angleDeg, float gravity)
    {
        Vector3 flat = new Vector3(target.x - origin.x, 0f, target.z - origin.z);
        float d = Mathf.Max(0.5f, flat.magnitude), h = target.y - origin.y;
        float theta = Mathf.Max(angleDeg * Mathf.Deg2Rad, Mathf.Atan2(h, d) + 12f * Mathf.Deg2Rad);
        theta = Mathf.Clamp(theta, 5f * Mathf.Deg2Rad, 80f * Mathf.Deg2Rad);
        float cos = Mathf.Cos(theta);
        float v = Mathf.Sqrt(gravity * d * d / Mathf.Max(0.01f, 2f * cos * cos * (d * Mathf.Tan(theta) - h)));
        return flat.normalized * (v * cos) + Vector3.up * (v * Mathf.Sin(theta));
    }
}
```
45°로 평지 8 m → 꼭대기 2.0 m, 10 m → 2.5 m(= 거리 ÷ 4). 설계안 그림의 숫자와 같다.

**궤적 계산(순수 계산 — 모든 화면·방장·미리보기가 같은 함수)**
```csharp
// Escape/Projectile/BallisticSim.cs
public struct ProjectileState
{
    public Vector3 Position, Velocity;
    public float Age;            // 출발 뒤 지난 시간
    public float FirstImpactAt;  // 처음 부딪힌 시각(-1 = 아직)
    public int Bounces;
    public bool Resting;
}

public static class BallisticSim
{
    public const float Step = 1f / 60f;   // 고정 간격 — 프레임 속도와 무관하게 같은 결과

    // world: 구를 쏘아 벽·바닥을 찾는 함수(실행 때는 Physics.SphereCast, 시험에서는 가짜 바닥).
    public delegate bool Sweep(Vector3 from, Vector3 direction, float distance, float radius, out Vector3 centerAtHit, out Vector3 normal);

    public static void Advance(ref ProjectileState s, ProjectileConfigSO c, Sweep world)
    {
        if (!s.Resting)
        {
            s.Velocity += Vector3.down * (c.gravity * Step);
            Vector3 move = s.Velocity * Step;
            float distance = move.magnitude;
            if (distance > 1e-5f && world(s.Position, move / distance, distance, c.radius, out Vector3 at, out Vector3 normal))
            {
                s.Position = at + normal * 0.002f;
                Vector3 vn = Vector3.Project(s.Velocity, normal);
                s.Velocity = (s.Velocity - vn) * (1f - c.surfaceFriction) - vn * c.bounciness;   // 면 따라 구르고, 면 방향으로 튕김
                s.Bounces++;
                if (s.FirstImpactAt < 0f) s.FirstImpactAt = s.Age;
                if (s.Velocity.magnitude < c.restSpeed) { s.Velocity = Vector3.zero; s.Resting = true; }
            }
            else s.Position += move;
        }
        s.Age += Step;
    }

    public static bool FuseDone(in ProjectileState s, ProjectileConfigSO c) =>
        s.Age >= c.maxLifeSeconds || (s.FirstImpactAt >= 0f && s.Age - s.FirstImpactAt >= c.fuseAfterImpact);
}
```

**요청 형식** — `EscapeRequest`에 방향·시각 칸을 덧붙인다(옛 요청은 길이 5로 그대로 읽힌다).
```csharp
// EscapeNet.cs
public UnityEngine.Vector3 Dir; public int Stamp;
public object[] ToPayload() => new object[] { (byte)Op, A, B, Pos, Targets ?? new int[0], Dir, Stamp };
// TryParse: if (d.Length > 6 && d[5] is Vector3 dir && d[6] is int stamp) { request.Dir = dir; request.Stamp = stamp; }
// EscapeOp.Throw = 28,  NetEventCodes.ProjectileSpawn = 15
```

`EscapeManager.Request`는 지금 `Request(EscapeOp op, int a = 0, int b = 0, Vector3 pos = default, int[] targets = null)`이다. 뒤에 `Vector3 dir = default, int stamp = 0`을 덧붙인다(기존 호출 40여 곳은 그대로 컴파일된다).

**던지는 사람** — `ToolUser`(물풍선·섬광탄), `NoiseBombPresenter`(수색 폭탄)가 같은 도우미를 쓴다.
```csharp
// Escape/Projectile/ThrowAim.cs — "지금 보는 곳으로 던지면" 시작점과 처음 속도. 미리보기와 실제 던지기가 같은 함수를 쓴다.
public readonly struct ThrowAim
{
    public readonly Vector3 Origin, Velocity, Target;
    private ThrowAim(Vector3 origin, Vector3 velocity, Vector3 target) { Origin = origin; Velocity = velocity; Target = target; }

    public static ThrowAim FromCamera(Camera cam, Vector3 hand, ProjectileConfigSO c)
    {
        Ray aim = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));                 // 화면 가운데
        float cameraToHand = Vector3.Dot(hand - aim.origin, aim.direction);            // 3인칭 카메라는 캐릭터 뒤에 있다
        Vector3 target = ThrowSolver.TargetPoint(aim, hand, c, ProjectileWorld.Mask, Mathf.Max(0f, cameraToHand));
        return new ThrowAim(hand, ThrowSolver.LaunchVelocity(hand, target, c.launchAngle, c.gravity), target);
    }
}
```
```csharp
// ToolUser.Use
case ToolKind.Flashbang:
case ToolKind.WaterBalloon:
    if (pose != null) pose.Play(PlayerActionPose.OneShot.Throw);
    StartCoroutine(ReleaseThrow(slot, item));     // 자동 조준(PickTarget)·CollectInSphere 없음
    return;

private IEnumerator ReleaseThrow(int slot, ItemSO item)
{
    yield return new WaitForSeconds(PlayerActionPose.ThrowRelease);                  // 손을 떠나는 순간(0.35초)
    if (inventory.HeldItem != item) yield break;                                      // 그 사이 칸을 바꿨으면 취소
    ThrowAim aim = ThrowAim.FromCamera(Camera.main, ToolShotFx.HandPosition(transform), item.Tool.Projectile);  // 시작점·속도
    int stamp = NetAuthority.Stamp;
    ProjectilePresenter.SpawnPredicted(item, aim.Origin, aim.Velocity, NetAuthority.Time);
    manager.Request(EscapeOp.Throw, slot, Random.Range(0, 10), aim.Origin, null, aim.Velocity, stamp);
}
```
```csharp
// NoiseBombPresenter.UpdateSearch — 10 m 앞 고정 대신
ThrowAim aim = ThrowAim.FromCamera(Camera.main, MonsterHand(t), manager.Catalog.SearchBomb.Tool.Projectile);
manager.Request(EscapeOp.Throw, -1 /* 술래 스킬: 인벤토리 칸 없음 */, 0, aim.Origin, null, aim.Velocity, NetAuthority.Stamp);
```

**방장** — 검증 뒤 투사체를 등록하고, 스텝마다 진행·판정.
```csharp
// EscapeAuthority.Throw(r)
ItemSO def = r.A < 0 ? catalog.SearchBomb : catalog.Find(State.Items[State.HeldItemAt(r.Sender, r.A)].Id);
ProjectileConfigSO cfg = def.Tool.Projectile;
// 지금 ToolUse와 같은 검사: 횟수·쿨타임(술래는 SearchCooldown)·IsActiveEscaper / IsMonster
if (!IsNear(r.Sender, r.Pos, ThrowOriginReach /* 3 m */)) return false;              // 시작점이 그 사람 근처
float maxSpeed = ThrowSolver.MaxSpeed(cfg) * 1.1f;                                   // maxRange를 던지는 속도 + 10 %
Vector3 velocity = Vector3.ClampMagnitude(r.Dir, maxSpeed);
float age = NetAuthority.AgeOf(r.Stamp); if (age < -0.1f || age > 0.5f) age = 0f;    // 던진 시각(이상하면 지금)
// 횟수 차감(지금 코드 그대로) 뒤
projectiles.Launch(def, r.Sender, r.Pos, velocity, NetAuthority.Time - age, r.B);    // → ProjectileSpawn 이벤트
```
```csharp
// Escape/Projectile/ProjectileAuthority.cs — 방장 Tick(물리 스텝마다)
foreach (LiveProjectile p in live)
{
    while (p.State.Age < now - p.T0)
    {
        BallisticSim.Advance(ref p.State, p.Config, ProjectileWorld.Sweep);
        if (p.Config.hitsCharacters && TryHitCharacter(p, out int viewId)) { Finish(p, new[] { viewId }); break; }   // 물풍선
        if (BallisticSim.FuseDone(p.State, p.Config)) { Finish(p, AreaTargets(p)); break; }                          // 섬광탄·수색 폭탄
    }
}

// 캐릭터 닿음: 투사체 구와 캐릭터 몸이 겹치는지(방장 화면의 충돌체). 던진 사람 본인, 죽은·나간·탈것 안·구르는 중(무적)·
// 그 도구가 못 맞히는 대상(물풍선은 술래 제외 — ToolSO.CanHitMonster)은 건너뛴다.
// AreaTargets: 터진 자리 둘레 HitRadius — 섬광탄은 모두(술래 포함, 던진 사람 제외 — 지금 규칙), 수색 폭탄은 진짜 사람만(지금 SearchBomb 규칙).
// Finish: ToolHit 이벤트(아이템, 주인, 대상들, 터진 자리, 색, 지금 시각, knock, 투사체 id) — 지금 형식 뒤에 id만 덧붙인다.
```

**모든 화면** — 같은 계산으로 그리고, 결과가 오면 지운다.
```csharp
// Escape/Projectile/ProjectilePresenter.cs
// OnSpawn(id, item, owner, origin, velocity, t0): 투사체 모습 생성(내 예측 투사체가 있으면 그것을 이어 씀)
// Update: while (state.Age < NetAuthority.Time - t0) BallisticSim.Advance(...); transform.position = state.Position; 굴러가는 회전
// ToolHitReceiver.Handle: 투사체 id가 있으면 그 투사체를 터진 자리로 옮겨 지우고 Apply(...) — ThrowBalloon/ThrowCanister 연출은 부르지 않는다
// 예측 투사체: 0.5초 안에 Spawn이 안 오면(방장 거절) 조용히 지운다
```

#### 70.3.5 아이템별 설정(안)

| | 물풍선(쿠키) | 섬광탄(스파이) | 수색 폭탄(술래) |
| --- | --- | --- | --- |
| 허공을 볼 때 거리 | 10 m(지금 사거리) | **8 m**(지금 12 m → 설계안) | 10 m |
| 최대 거리 | 12 m | 10 m | 12 m |
| 발사 각 | 45° | 45° | 45° |
| 사람 몸에 닿으면 | **터짐 → 그 사람 5초 갇힘** | 튕김(Q2) | 튕김(Q2) |
| 벽·바닥에 닿으면 | Q1 | 튕기고 구름 | 튕기고 구름 |
| 폭발 | Q1 | 첫 충돌 뒤 1.0초 → 반경 6 m 섬광 5초·기절 3초(술래 포함) | 첫 충돌 뒤 1.0초 → 반경 12 m 진짜 사람만 기침 |
| 안 닿아도 폭발 | 4초 | 4초 | 4초 |
| 쿨타임·횟수 | 그대로 | 그대로 | 3초 그대로 |

수치는 모두 에셋(`Projectile_WaterBalloon/Flashbang/SearchBomb.asset`)에 있어 코드 없이 조정한다.

#### 70.3.6 미리보기와 조준점

- 투척 아이템을 들고 있으면(술래는 수색 폭탄 쿨타임이 끝났을 때 R을 누르고 있는 동안 — Q4) 화면 가운데 **작은 조준점** + **점선 궤적**을 그린다.
- 궤적은 지금 조준으로 `BallisticSim`을 앞으로 돌려 얻은 점들이다(첫 충돌까지 점선, 그 뒤 튕기는 구간은 옅게). 벽에 막히면 거기서 끊긴다 — 실제 던졌을 때와 같은 계산이라 어긋나지 않는다.
- 끝에 범위 고리: 섬광탄 6 m, 수색 폭탄 12 m는 "굴러가 멈출 것으로 예상되는 자리" 기준. 물풍선은 고리 없이 닿는 자리 표시만.
- `BalloonAimPreview`에 `ShowPath(Vector3[] points, int count, int firstImpactIndex, Vector3 end, float radius, Color color)`를 더하고 기존 `Show`(대상 따라가기)·`ShowArea`는 지운다.

#### 70.3.7 Blender

- **수색 폭탄 투사체**(요청): 설계안 그림처럼 어두운 쇠 구슬 + 붉게 빛나는 렌즈 + 심지. 지금 `ITEM_SearchBomb.fbx`(§68에서 만든 손 모델)를 바탕으로 굴러가도 어색하지 않게 원점을 가운데로 한 `PROJ_SearchBomb.fbx`를 만든다. 사진을 먼저 보이고 승인 뒤 내보낸다.
- 섬광탄: 지금 날아갈 때 흰 캡슐(기본 도형)이다 → 손에 든 `ITEM_Flashbang` 모델을 그대로 투사체로 쓴다(새 모델 불필요, 그림의 보라빛 통과 비슷한지 사진으로 확인).
- 물풍선: 지금 물방울(`WaterBubbleView.CreateSmall`) 그대로.
- 술래가 던지는 팔 동작은 없다(1인칭 팔·촉수 연출에 "던지기" 자세를 하나 더할지 Q4).

#### 70.3.8 없애거나 바꾸는 것

- `ToolUser`: 물풍선·섬광탄의 `PickTarget` 자동 조준, `CollectInSphere`(섬광탄), `UpdateBalloonPreview`·`UpdateFlashbangPreview`의 대상 따라가기 → 새 미리보기.
- `ToolShotFx.ThrowBalloon`·`ThrowCanister`와 유도 포물선, `ToolAim.ArcPoint`·`ApexHeight`·`FlightSeconds`(다른 곳에서 안 쓰면).
- `EscapeAuthority.ToolUse`의 던지는 도구 분기(`hitAt` 계산, `ValidTargets`의 `area` 경로), `EscapeAuthority.SearchBomb`(→ `Throw`로 합침), `EscapeOp.SearchBomb`.
- `ToolSO.Range`(물풍선·섬광탄)는 `ProjectileConfigSO`로 옮긴다. 기존 시험(`Request1029Tests` 물풍선 포물선, `Request1108GpTests` 섬광탄·수색 폭탄) 기대값을 새 규칙으로 바꾼다.
- 뿅망치·권투 글러브·스턴건·스케이트·마차·대포·녹음기는 건드리지 않는다.

### 70.4 확인할 것(사용자)

| # | 질문 | 권장 |
| --- | --- | --- |
| Q1 | **물풍선이 사람이 아닌 벽·바닥에 먼저 닿으면?** (A) 그 자리에서 바로 터지고 아무도 안 갇힘 — 직접 맞혀야만 함 (B) 바로 터지되 1.5 m 안 가장 가까운 한 명은 갇힘 (C) 정크랫처럼 튕기고 구르다가, 구르는 동안 사람에게 닿으면 그 사람이 갇히고 1초 뒤에는 그냥 터짐 | C — "공통적으로 정크랫처럼" + "닿았을 때 발동"을 둘 다 만족 |
| Q2 | **섬광탄·수색 폭탄이 사람 몸에 직접 맞으면?** (A) 튕겨 나가고 시한(첫 충돌 뒤 1초)에 폭발 (B) 맞는 즉시 폭발(정크랫 직격) | A — 범위 효과라 직격 폭발이 없어도 됨. 시한 1초가 적당한지도 확인 |
| Q3 | **거리**: 섬광탄 허공 8 m·최대 10 m(지금 12 m에서 줄어듦), 수색 폭탄 10 m·12 m, 물풍선 10 m·12 m로 할까? | 설계안대로 |
| Q4 | **술래 수색 폭탄**: R을 누르는 즉시 던질까, 누르고 있는 동안 궤적을 보이고 떼면 던질까? 던지는 팔 동작(1인칭)도 넣을까? | 누르고 있는 동안 궤적, 떼면 던짐 + 팔 동작 추가 |
| Q5 | **잡기 동작 시작 시점**: 지금처럼 술래 화면에서 바로 시작하고 방장이 거절하면 취소(고친 뒤 거절은 드묾) vs 방장 확정 뒤 시작(취소는 없지만 지연만큼 늦음) | 지금 방식 유지 |
| Q6 | **Rigidbody 대신 같은 수식 계산**(70.3.2)으로 가도 될까? | 그렇게 진행 |

#### 70.4.1 확정(2026-11-12 사용자 답)

| # | 확정 |
| --- | --- |
| Q1 | **A** — 물풍선은 벽·바닥에 닿으면 그 자리에서 바로 터지고 아무도 안 갇힌다. 사람 몸에 직접 맞혀야 갇힌다(튕김·구름 없음). |
| Q2 | **A** — 섬광탄·수색 폭탄은 사람 몸에 맞아도 튕기고, **첫 충돌 뒤 2초**에 폭발. |
| Q3 | 섬광탄 허공 **12 m**·최대 **20 m**, 수색 폭탄 10 m·12 m(설계안), 물풍선 **12 m**·최대 **20 m**. (실제로 던져 보고 다시 조정할 수 있음 — 에셋 값) |
| Q4 | 수색 폭탄: R을 누르고 있는 동안 궤적, 떼면 던짐. (팔 동작 추가는 하지 않음) |
| Q5 | 잡기 동작: 지금 방식 유지(바로 시작, 거절되면 취소). |
| Q6 | Rigidbody 대신 같은 수식 계산으로 진행. |

### 70.5 단계

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| S0 | 코드 조사·모의 실험·계획(이 절) | ✅ |
| S1 | 확인(Q1~Q6) | ✅ 70.4.1 |
| NA1 | `NetAuthority` 래퍼(새 코드만 사용) | ✅ |
| DG1 | 재현 도구: `OfflineModeBootstrap` "원격 술래 흉내" + 두 대 지연 시뮬레이션 절차. 지금 코드로 거절 재현·로그 확보 | ✅ 한 대 재현(70.7.2) · 두 대 절차는 문서만 |
| DG2 | `DashWindow`·`MonsterDashLedger` + EditMode 시험(70.2.3 표 고정) | ✅ |
| DG3 | `MonsterController` 돌진 예고·끝 RPC, 원격 돌진 표시(D1·D6) | ✅ (원격 표시는 두 대 확인 대기) |
| DG4 | `GrabKillAuthority`·`EscapeAuthority` 돌진 길 판정, 주장 위치(D2·D3), AI 경로 이력·거절 알림·경로 없는 AI(D5) | ✅ |
| DG5 | `PositionHistory` 패킷 기준(D4) + 기존 잡기 시험 맞추기. 필요하면 보류 판정(D7) | ✅ D4 (D7은 필요 없어 안 함) |
| DG6 | 검증: 재현 도구 거절 0, 두 대(지연 80·150 ms) 쿠키 20회·AI 20회, 걷다가 잡기 회귀 | ✅ 한 대(80 ms 흉내) · 두 대 멀티 확인 대기 |
| TH1 | `ThrowSolver`·`BallisticSim` + EditMode 시험(8 m 꼭대기 2.0 m, 착지 오차, 같은 입력 = 같은 궤적, 튕길수록 느려짐, 멈춤) | ✅ |
| TH2 | `ProjectileConfigSO` + 에셋 3개, `ToolSO` 연결, `EscapeRequest` 확장, `EscapeOp.Throw`, `ProjectileSpawn` | ✅ |
| TH3 | 방장 `ProjectileAuthority`(진행·닿음·시한·대상) + 모든 화면 `ProjectilePresenter`(예측 포함) + `ToolHitReceiver` 연결 | ✅ (`ProjectileSystem` 하나로 합침) |
| TH4 | `ToolUser`(물풍선·섬광탄)·`NoiseBombPresenter`(수색 폭탄) 교체, 자동 조준 제거, 조준점·점선 미리보기 | ✅ |
| TH5 | Blender 수색 폭탄 투사체(사진 승인) + 섬광탄 투사체 모습 확인 | ✅ 모델·사진 보냄(모양 변경 요청 시 다시) |
| TH6 | 옛 경로 정리(70.3.8) + 기존 시험 갱신 | ✅ 자동 조준·옛 수색 즉시 판정 막음(옛 클라이언트용 연출 코드는 남김) |
| TH7 | Play Mode(맵 4개: 벽·계단·지하 천장·문·건물 안), 두 대(던진 사람·맞는 사람·보는 사람 화면 일치, 방장 교체 중 투사체) | ✅ 진저브레드 마을 한 대 · 다른 맵·두 대 확인 대기 |
| DOC | 결과·README | ✅ 70.7 |

순서: DG(버그)를 먼저, TH(투척)를 다음에. 둘은 서로 기대지 않는다(`NetAuthority`만 공유).

### 70.6 위험과 주의

- **화면 간 계산 차이**: 같은 수식이라도 CPU에 따라 소수점 끝자리가 달라질 수 있고, 움직이는 충돌체(문·탈것·거대 괴물이 부순 건물)는 화면마다 상태가 조금 다를 수 있다. 결과(터진 자리·대상)는 방장 것을 쓰므로 어긋나도 마지막에 방장 자리로 맞춰진다. 2초 남짓한 비행에서 눈에 띄는 차이는 드물 것으로 본다 — TH7에서 확인.
- **맞는 사람 입장의 지연**: 방장은 방장 화면의 캐릭터 위치로 닿음을 본다. 맞는 사람 화면에서는 물풍선이 살짝 뒤를 지나갔는데 맞는 경우가 생길 수 있다(투사체 게임의 공통 한계, 지연만큼). D4(패킷 기준 위치)가 이를 줄인다.
- **돌진 예고 악용**: 방장이 쿨타임·시작 위치·출발 시각을 검사한다(70.2.5). 예고 없이 20 m를 건너뛴 주장은 지금처럼 거절된다.
- **기존 잡기(§46) 회귀**: D4가 기록 방식을 바꾸므로 걷다가·달리다가 잡는 경우를 DG6에서 함께 본다.
- **섬광탄 거리 축소**(12 → 8~10 m)는 밸런스 변경이다(Q3).
- 규칙: Play Mode 중 업로드·컴파일 금지, 배치·모델은 사진 승인 뒤, 맵 빌더 "Build Map Scenes"·Compact 실행 안 함.

### 70.7 결과(2026-11-12)

#### 70.7.1 바뀐 것

**돌진 잡기(②③)**
- 새 파일: `Core/NetAuthority.cs`(판정 쪽·공용 시계 래퍼), `Monster/DashWindow.cs`(돌진 길 계산), `Monster/MonsterDashLedger.cs`(술래별 돌진 예고 보관·방장 검증).
- `MonsterController`: 준비 자세 시작 때 `DashIntent`(시작 위치·방향·출발 시각)를 모두에게, 이동이 끝나면 `DashEnd`. 준비 자세는 예고한 출발 시각(공용 시계)에 끝나고, 그래도 늦게 출발하면 `DashStarted`로 실제 시각을 다시 알린다(1초 안까지만 받음). 원격 화면은 예고를 받아 출발 시각부터 돌진 길을 직접 그린다(초당 10번 위치 패킷 대신).
- `GrabKillAuthority`·`EscapeAuthority`(AI): 주장 위치를 "기록의 길"과 "예고된 돌진 길" 중 가까운 쪽으로 잰다. 돌진이 끝난 뒤 1.5초까지는 그 길(끝 자리) 위에 서 있을 수 있다. 허용 오차(2 m·6 m)는 그대로.
- `PositionHistory`: 남의 캐릭터는 그려진 위치 대신 받은 패킷(보낸 시각·위치)을 기록, 앞으로 늘리기는 마지막 패킷 뒤 시간 + 0.05초.
- 주장 위치: 돌진 접촉 때 이번 물리 스텝에 멈출 자리(`TryCatchOnContact(…, stopAt)`).
- AI: 경로가 바뀐 직후 0.3초는 직전 경로로도 잼(`DecoyRouteBook.MinDistance`), 서 있는 AI도 같은 규칙, 거절되면 술래에게만 `DecoyCatchRejected` → 빈손 잡기 동작을 바로 끊음. 술래 캐릭터를 역할로 찾음(`MonsterOf`).
- 재현 도구: `OfflineModeBootstrap`의 "Grab judgment test"(원격 술래 흉내 지연·예고 무시), `GrabKillAuthority.DebugJudgeSameActor`(오프라인 같은 사람일 때도 위치 판정 로그).

**투척(①)**
- 새 폴더 `Escape/Projectile/`: `ProjectileConfigSO`, `ThrowSolver`(카메라 가운데 목표·포물선 속도), `BallisticSim`(중력·튕김·구름·시한 — 모든 화면 같은 계산), `ProjectileWorld`(벽·바닥·몸 충돌, 던진 사람 제외), `ThrowAim`, `ThrowPreview`(조준점·점선), `ProjectileSystem`(예측·출발·진행·방장 판정·표시).
- 에셋: `Assets/03. SO/Escape/Projectiles/Projectile_WaterBalloon·Flashbang·SearchBomb.asset`(70.4.1 값), 도구 에셋 3개에 연결(`Tools/Escape/Setup Projectiles (§70)`).
- 요청: `EscapeOp.Throw = 28`, `EscapeRequest`에 `Dir`·`Stamp`(옛 길이 5 요청도 읽힘), `NetEventCodes.ProjectileSpawn = 15`, `ToolHit` 끝에 투사체 번호.
- `ToolUser`: 물풍선·섬광탄 자동 조준(`PickTarget`)·둘레 모으기 삭제 → 던지는 동작 0.35초 뒤 그때 보는 곳으로. `NoiseBombPresenter`: R을 누르는 동안 궤적, 떼면 던짐.
- 방장 `Throw`: 횟수·쿨타임·시작점(그 사람 4 m 안)·속도 상한(평지 최대 거리 속도 × 1.6)·시각을 확인. 옛 `ToolUse`로 던지는 도구는 받지 않고, 옛 즉시 수색 폭탄(`EscapeOp.SearchBomb`)도 받지 않는다.
- 3인칭 카메라가 몸 뒤·아래를 볼 때 목표가 뒤로 잡히던 문제(광선이 카메라와 몸 사이 땅에 먼저 닿음) → 광선을 손 깊이부터 쏘고, 뒤·1.5 m 안이면 앞 1.5 m로.
- Blender: `PROJ_SearchBomb.fbx`(지름 30 cm 쇠 구슬·금속 띠·붉은 렌즈 3개·심지, 원점 가운데) → `Assets/09. Environment/Escape/Models/`.

#### 70.7.2 검증

- 컴파일 오류 0, Console 오류 0(경고는 시험 중 술래를 순간이동시켜 생긴 `[NetGuard]` 이동 감시뿐).
- EditMode 전체 435/436 통과(`Request1112DashTests` 11/11, `Request1112ThrowTests` 9/9 포함). 실패 1건은 이전부터 남은 거대 괴물 등장 확률(설정 100 %, 시험 30 % — 사용자 결정 대기). `Request1109Tests`의 쿠키 카메라 거리 기대값은 프로젝트의 현재 값 5.4 m(사용자가 바꿈)로 맞췄다.
- Play Mode(진저브레드 마을, 오프라인, 원격 술래 흉내 80 ms·초당 10번 패킷):

| 경우 | 예전 판정(예고 무시) | 새 판정 |
| --- | --- | --- |
| 쿠키 4 m 돌진 | 거절(술래 위치 오차 3.5 m) | 인정(0.0 m) |
| 쿠키 6 m | 거절(5.5 m) | 인정(0.0 m) |
| 쿠키 10 m | 거절(9.5 m) | 인정(0.0 m) |
| AI 5 m 돌진 | 거절 2/2 | 잡힘 3/3 |

- 검증 중 찾아 고친 것: 술래 화면의 프레임이 끊기면(에디터 백그라운드 등) 준비 자세가 프레임 시간으로 늦게 끝나고, 접촉을 잡는 물리 스텝이 늦은 프레임에 돌아 주장 시각이 돌진 끝보다 1~1.5초 뒤가 됐다 → 준비 자세를 공용 시계로 끝내기·늦은 출발 알림·돌진 뒤 1.5초 유지.
- 투척(Play Mode): 물풍선 — 땅에 닿으면 그냥 터짐(대상 0), 다른 사람이 던져 내 몸에 닿으면 갇힘. 섬광탄 — 튕기고 구르다 첫 충돌 2초 뒤 폭발(4번 튕김, 3.15초), 내 몸에 맞고 튕긴 뒤 터져 흰 화면 + 기절 3초. 수색 폭탄 — 3번 튕긴 뒤 폭발, 대상 1. 같은 입력으로 두 번 던져 끝 자리가 같음(결정적). 쓴 횟수 1 감소, 투사체 모습 정리됨.

#### 70.7.3 남은 것

- 두 대 멀티 확인: 다른 화면의 돌진 표시(D6), 던진 사람·맞는 사람·보는 사람 화면 일치, 방장 교체 중 투사체, 실제 지연 80·150 ms에서 쿠키·AI 각 20회.
- 다른 맵(놀이공원·초콜릿 공장·사탕 숲) 투척 Play Mode.
- 거리 값은 사용자가 직접 던져 보고 조정(에셋 `Projectile_*`).
- 수색 폭탄 렌즈 발광은 FBX 가져오기에서 기본 재질로 들어와 붉은색만 — 필요하면 발광 재질로 바꿈.

---

## 71. 2026-11-12 요청 — 물풍선 속도·각도, 섬광탄 1초, 수색 폭탄이 사라짐, 네트워크 순간이동, 로비 술래 선정

요청: ① 물풍선이 너무 느리다 → 지금보다 1.5배 빠르게, 각도 45° → 20°. ② 섬광탄 터지는 시간 1초. ③ 술래 수색 폭탄을 던지면 사라진다. ④ 들고 있는 플레이어·이동하던 AI가 갑자기 순간이동한다. 로비에서 술래가 될 사람이 항아리(가마솥)에 들어가도 술래가 정해지지 않는다. "Dedicated Server를 위한 리팩토링 때문인지" 확인.

읽은 것(2026-11-12, 프로젝트 실제 파일과 git 이력): `ProjectileConfigSO`·`ThrowSolver`·`BallisticSim`·`ProjectileSystem`·`NoiseBombPresenter`·`EscapeAuthority`(Throw·IsNear·TrackPositions·NeedsTrustedPosition)·`EscapeManager`(OnEvent·Routes)·`MonsterController`(DashIntent·DashEnd·DashStarted·TickRemoteDash)·`PositionHistory`·`DecoyBrain`(TryRoute·Write·Flush·AdoptRoutes)·`DecoyRouteBook`·`DecoyRoute`·`DecoyView.Follow`·`PlayerCarryFollower`·`PlayerNetworkSync`·`CarriedBodyPresenter.TryPose`·`Cauldron`·`MonsterAssignmentAuthority`·`PhotonServerSettings.asset`. git: `c0aef665`(§70 커밋)·`ecd35dec`(§69)·그 뒤 변경 없음.

### 71.0 요약

- **①②는 에셋 값 변경**이다(코드 계산은 그대로). 물풍선은 각도 20° + 중력 14.2 m/s²로 하면 **모든 거리에서 정확히 지금 속도의 1.5배**가 되고, 목표 자리에 그대로 떨어진다(71.1). 섬광탄은 `fuseAfterImpact` 2 → 1초.
- **③ 수색 폭탄이 사라짐**: 던진 사람 화면은 "예측 투사체"를 바로 띄우고 방장 승인(`ProjectileSpawn`)을 기다린다. **방장이 받아주지 않으면 1초 뒤 아무 말 없이 지운다** — 이것이 "던지자마자 사라짐"과 정확히 같은 모습이다. 방장이 받지 않는 경우: (a) 방장 PC가 §70 이전 빌드라 `EscapeOp.Throw`를 모름, (b) 손 위치 검사(`IsNear`, 4 m)가 방장 화면의 늦은 술래 위치(0.2초마다, 보간)로 재서 돌진·엘리베이터 직후 실패, (c) 쿨타임 시계 차이. 오프라인에서 (방장 거절 상황을) 재현해 1초 뒤 사라짐을 확인했다. 고침: 거절 이유를 알리고(던진 사람 화면 즉시 정리·쿨타임 돌려줌·로그), 손 위치는 패킷 기준 기록 + 돌진 길로 재고, 빌드 버전이 다르면 방 입장 단계에서 막는다.
- **④ 순간이동·술래 선정**: §70에서 바꾼 코드 중 **쿠키·AI 위치나 로비를 움직이는 것은 없다**(71.4.1 표 — 원격 화면의 *술래* 돌진 표시만 위치를 움직인다). 로비 가마솥·선정 코드는 2026-10월 이후 바뀌지 않았다(git). "Dedicated Server용 리팩토링" 래퍼(`NetAuthority`)는 §70 새 코드에서만 쓰고 기존 코드는 건드리지 않았다. 다만 코드를 읽어 **실제로 순간이동을 만드는 원인**을 찾았다:
  - AI: 방장이 경로를 바꿀 때 시작 시각을 "지금"으로 적고 0.1초 모아 보낸다 → 다른 화면은 (모으는 시간 + 지연)만큼 늦게 받아 **그만큼 앞으로 튄다**(달리는 AI 8 m/s × 0.15~0.3초 = 1~2.5 m). §69 E2(긴 경로를 12점에서 잘라 이어 가기)로 이런 경로 교체가 잦아졌고, 잘린 끝에서 다른 화면은 잠깐 멈췄다가 튄다. `DecoyView.Follow`는 위치를 보정 없이 바로 놓는다.
  - 들기: 내려놓을 자리를 **들린 사람 화면**이 자기에게 늦게 보이는 드는 사람 위치로 정한다 → 다른 화면에서 손 위 → 내려놓은 자리로 튄다. 원격 보간은 10 m 넘게 벌어지면 순간이동(`Interpolate` snap)한다.
  - 술래 돌진 표시(§70 D6): 준비 자세 중 기절·잡기로 돌진이 취소되면, 다른 화면은 끝 알림이 올 때까지(지연만큼) 길을 따라 움직였다가 되돌아간다.
  - 빌드 섞임: §70이 RPC 3개(`DashIntent`·`DashEnd`·`DashStarted` — `PhotonServerSettings` RPC 목록에 추가됨), 이벤트 15, 요청 28, 요청 칸 2개를 더했다. **모든 PC가 같은 빌드여야** 한다. 이전 빌드가 섞이면 투척·돌진·잡기가 반쪽만 동작한다.
  - 로비: 방장이 거절하는 이유 4가지(정원 미달·가마솥에서 3 m 밖·이미 정해짐·자리 없음)가 **방장 로그에만** 남고 들어간 사람에게는 아무 표시가 없다. 정원이 차기 전부터 안에 서 있던 사람은 **다시 들어와야** 신청된다(§30.7-2 사용자 결정). 방장 화면의 늦은 위치로 "가마솥 근처"를 재서 뛰어 들어가면 빗나갈 수 있다.
- 순간이동은 원인이 여럿일 수 있어 **먼저 기록 도구**(어떤 캐릭터·AI가 한 프레임에 몇 m 튀었는지 + 그때 상황)를 넣고, 위 원인들을 고친 뒤 두 대 시험으로 0건을 확인한다.

### 71.1 물풍선 속도 1.5배·각도 20°(①)

#### 71.1.1 지금 값과 계산

`Projectile_WaterBalloon.asset`: `launchAngle 45`, `gravity 9.81`, `baseRange 12`, `maxRange 20`. 던지는 속도는 `ThrowSolver.LaunchVelocity`가 "목표 자리에 떨어지는 속도"로 계산한다 — 각도·중력·거리로 정해진다.

```csharp
// ThrowSolver.LaunchVelocity — 평지: v² = g·d / sin(2θ)
float v = Mathf.Sqrt(gravity * d * d / Mathf.Max(0.01f, 2f * cos * cos * (d * Mathf.Tan(theta) - h)));
```

| | 45°, g 9.81(지금) | 20°만 바꿈(g 9.81) | **20° + g 14.2(권장)** |
| --- | --- | --- | --- |
| 12 m 던지는 속도 | 10.8 m/s | 13.5 m/s(1.25배) | **16.3 m/s(1.50배)** |
| 20 m 던지는 속도 | 14.0 m/s | 17.5 m/s(1.25배) | **21.0 m/s(1.50배)** |
| 12 m 도착 시간 | 1.56초 | 0.94초 | **0.79초** |
| 12 m 꼭대기 높이 | 3.0 m | 1.1 m | **1.1 m** |

- 각도만 20°로 바꾸면 1.25배에 그친다. 같은 자리에 떨어지면서 정확히 1.5배가 되려면 중력을 `9.81 × 1.5² × sin40° = 14.19`로 올리면 된다 — **거리와 상관없이 늘 1.5배**(평지 기준 v² ∝ g이므로).
- 화면에서는 "더 빠르게, 더 낮게 쭉 날아가는" 모양이 된다. 미리보기 점선·방장 판정·속도 상한(`ThrowSolver.MaxSpeed`)이 모두 같은 에셋 값을 읽으므로 따로 고칠 코드가 없다.
- 낮은 각도라 앞에 낮은 담·난간이 있으면 먼저 부딪혀 터진다(Q1 A 규칙대로 아무도 안 갇힘). 높은 곳을 겨누면 각도가 저절로 선다(`올려다보는 각 + 12°`).

#### 71.1.2 바꾸는 것

```csharp
// Editor/Escape/ProjectileSetup.cs — 다시 실행해도 값이 돌아가지 않게 같은 값으로
ProjectileConfigSO balloon = Config("Projectile_WaterBalloon", c =>
{
    c.baseRange = 12f; c.maxRange = 20f;
    c.launchAngle = 20f;   // 45 → 20 (§71 ①)
    c.gravity = 14.2f;     // 9.81 → 14.2: 20°에서 지금(45°)보다 정확히 1.5배 빠름 = 9.81 × 1.5² × sin40°
    c.radius = 0.2f; c.burstOnImpact = true; c.fuseAfterImpact = 0f; c.maxLifeSeconds = 5f; c.spinSpeed = 0f; c.model = null;
});
```

```csharp
// Editor/Tests/Request1112ThrowTests.cs — 새 시험: 20° + g 14.2는 45° + g 9.81보다 1.5배 빠르고 같은 자리에 떨어진다
[Test]
public void Balloon_TwentyDegreesWithHeavierGravityIsOneAndAHalfTimesFaster()
{
    foreach (float d in new[] { 6f, 12f, 20f })
    {
        Vector3 o = Vector3.zero, t = new Vector3(0f, 0f, d);
        float before = ThrowSolver.LaunchVelocity(o, t, 45f, 9.81f).magnitude;
        Vector3 v = ThrowSolver.LaunchVelocity(o, t, 20f, 14.2f);
        Assert.AreEqual(1.5f, v.magnitude / before, 0.01f);
        float flight = 2f * v.y / 14.2f;
        Assert.AreEqual(d, new Vector2(v.x, v.z).magnitude * flight, 0.05f, "still lands on the aimed spot");
    }
}
```

### 71.2 섬광탄 1초(②)

`Projectile_Flashbang.asset`의 `fuseAfterImpact` 2 → **1**(첫 충돌 뒤 1초에 폭발). `ProjectileSetup`의 값도 1로. 판정(`BallisticSim.FuseDone`)·모든 화면이 같은 값을 읽는다.

```csharp
ProjectileConfigSO flash = Config("Projectile_Flashbang", c =>
{
    ... c.fuseAfterImpact = 1f; // 2 → 1 (§71 ②). 아무것도 안 닿아도 maxLifeSeconds(5초)에 폭발은 그대로
});
```

수색 폭탄은 2초 그대로(요청 없음). 바꿀지 Q2.

### 71.3 수색 폭탄이 던지자마자 사라짐(③)

#### 71.3.1 흐름(코드 그대로)

```csharp
// 술래 화면 — NoiseBombPresenter.ThrowSearchBomb → ProjectileSystem.Throw
var p = new Live { LocalKey = key, ... SpawnedAt = Time.time };   // 예측 투사체(Id 0)를 바로 띄움
manager.RequestThrow(slot, color, aim.Origin, aim.Velocity, NetAuthority.Stamp, key);

// ProjectileSystem.Update — 방장 승인(ProjectileSpawn)이 PredictedTimeout(1초) 안에 안 오면
if (p.Id == 0) { if (Time.time - p.SpawnedAt > PredictedTimeout) { Remove(p); continue; } }   // ← 말없이 사라짐

// 방장 — EscapeAuthority.Throw(r): 하나라도 걸리면 return false (알림 없음)
if (def == null || !def.IsTool || !RoomState.IsMonster(r.Sender)) return false;
if (searchReadyAt.TryGetValue(r.Sender, out float searchReady) && Time.time < searchReady) return false;
if (!IsNear(r.Sender, r.Pos, ThrowOriginReach /* 4 m */)) return false;     // lastPositions: 0.2초마다, 방장 화면의 보간된 위치
```

#### 71.3.2 원인 후보

| # | 원인 | 근거 |
| --- | --- | --- |
| T-a | 방장 PC가 §70 이전 빌드 → `EscapeOp.Throw(28)`를 모름 → 무시 | 요청·이벤트 번호가 새로 생김. 이전 빌드 방장은 `default` 분기로 버린다 |
| T-b | 손 위치 검사 실패: `lastPositions`는 0.2초마다 방장 화면의 *보간된* 술래 위치. 돌진(20 m)·괴물 엘리베이터 직후, 지하↔지상 이동 직후에는 4 m를 넘는다 | `TrackPositions`, `IsNear` |
| T-c | 쿨타임 경합: 술래 화면 `SearchReadyAt`(Time.time)과 방장 `searchReadyAt`(방장 Time.time)이 따로 돈다. 쿨타임 3초를 딱 맞춰 누르면 방장 쪽이 아직 3초 전일 수 있다(지연·프레임 차) | `NoiseBombPresenter.SearchReadyAt`, `EscapeAuthority.searchReadyAt` |
| T-d | 방장이 거절해도 던진 사람에게 알리지 않음 → 이유를 알 수 없고 그냥 사라짐 | 위 코드 |

오프라인 재현: 판이 끝나 방장이 요청을 받지 않는 상태에서 술래가 던지자 예측 투사체가 정확히 1초 뒤 사라졌다(71.3 확인). 수색 폭탄 모델(0.35 m, 기본 렌더 파이프라인 Standard 재질)·설정 연결은 정상이었다.

#### 71.3.3 고침

**T1. 거절 알림** — 방장이 받지 않으면 던진 사람에게만 이유와 던진 사람 번호를 보낸다. 던진 사람 화면은 예측 투사체를 바로 지우고, 쿨타임을 돌려준다(물풍선·섬광탄이면 `ToolUser.readyAt`도).

```csharp
// EscapeNet.cs
public enum ThrowReject : byte { Unknown = 0, Cooldown = 1, NotHolding = 2, FarFromHand = 3, NoCharges = 4, NotAllowed = 5 }
// EscapeNoticeKind
ThrowRejected = 15, // 던지기 거절(던진 사람에게만). 내용: "던진 사람 번호|이유"

// EscapeAuthority.Throw — 각 return false 자리에서
private bool RejectThrow(EscapeRequest r, ThrowReject why)
{
    int key = r.Targets != null && r.Targets.Length > 0 ? r.Targets[0] : 0;
    NoticeTo(r.Sender, EscapeNoticeKind.ThrowRejected, key + "|" + (byte)why);
    Debug.Log($"[Projectile] Throw from actor {r.Sender} rejected: {why}.");
    return false;
}

// ProjectileSystem — 던진 사람 화면
public void OnThrowRejected(int localKey, ThrowReject why)
{
    Live p = live.Find(x => x.Id == 0 && x.LocalKey == localKey);
    if (p != null) Remove(p);
    if (why == ThrowReject.Cooldown || why == ThrowReject.FarFromHand) NoiseBombPresenter.RefundSearchCooldown(); // 술래
    ...
}
```

**T2. 손 위치를 패킷 기준 기록 + 돌진 길로** — §70의 `PositionHistory`(받은 위치·보낸 시각, 1.5초)와 `MonsterDashLedger`를 쓴다. 엘리베이터는 순간이동 예외(`moveExemptUntil`)를 그대로 쓴다.

```csharp
// EscapeAuthority — IsNear 대신
private bool ThrowOriginOk(int actor, Vector3 origin, int stamp)
{
    IGameCharacter c = MonsterOf(actor);   // 쿠키면 그 사람 캐릭터
    if (c == null || c.View == null) return IsNear(actor, origin, ThrowOriginReach);
    double at = NetAuthority.Time - Mathf.Clamp(NetAuthority.AgeOf(stamp), 0f, ThrowMaxAge);
    if (PositionHistory.TryGet(c.View.ViewID, out PositionTrack t)
        && t.TryMinDistance(Flat(origin), at - 0.5, NetAuthority.Time, t.NewestPoint, out float off) && off <= ThrowOriginReach) return true;
    if (MonsterDashLedger.TryGet(c.View.ViewID, at, out DashWindow dash) && dash.PathError(origin, at, MonsterDashLedger.ClaimTimeSlack) <= ThrowOriginReach) return true;
    return IsMoveExempt(actor) || IsNear(actor, origin, ThrowOriginReach);
}
```
(손은 몸에서 최대 2.6 m 위·1.4 m 앞이므로 수평 거리로 잰다 — `Flat`.)

**T3. 쿨타임 여유** — 방장 쿨타임 검사에 0.25초 여유(`searchReady - 0.25f`). 연타 막기에는 충분하고 시계 차이로 인한 거절은 없어진다.

**T4. 예측 시간** — `PredictedTimeout` 1 → 2초(느린 연결에서 승인이 1초 넘게 걸리면 멀쩡한 던지기도 사라졌다). 거절은 T1로 바로 오므로 늘려도 남지 않는다.

**T5. 빌드 버전 확인(T-a)** — 71.4.4.

### 71.4 순간이동(④)

#### 71.4.1 §70 변경이 위치를 움직이는가

| §70 변경 | 쿠키 위치 | AI 위치 | 로비 | 비고 |
| --- | --- | --- | --- | --- |
| `NetAuthority` 래퍼 | 아니오 | 아니오 | 아니오 | 새 코드에서만 씀. 기존 54곳 그대로 |
| `PositionHistory` 패킷 기준 기록 | 아니오 | 아니오 | 아니오 | 방장 판정용 기록만(읽기 전용) |
| `HideOrSeekPlayer.OnPhotonSerializeView`에 `RecordRemote` 한 줄 | 아니오 | — | 아니오 | 받은 값을 기록할 뿐, 위치를 바꾸지 않음 |
| `DecoyRouteBook` 직전 경로 보관 | — | 아니오 | — | `PositionOf`·`PoseOf`·`Sample`은 그대로(판정에서만 직전 경로 사용) |
| AI 잡기 판정·거절 알림 | — | 아니오 | — | 판정만 |
| **술래 원격 돌진 표시(D6)** | — | — | — | **원격 화면의 술래만** 움직인다(71.4.3 N-C) |
| 투척 시스템 | 아니오 | 아니오 | 아니오 | 투사체만 |
| RPC 3개·이벤트 15·요청 28 추가 | — | — | — | **빌드가 섞이면** 문제(71.4.4 N-D) |

→ 쿠키·AI 순간이동과 로비 문제는 §70 리팩토링이 직접 만든 것이 아니다. 아래 원인들은 그 전부터 있었거나(들기·로비), §69 E2로 잦아졌다(AI).

#### 71.4.2 N-A AI가 경로를 바꿀 때 튐(가장 유력)

```csharp
// DecoyBrain.TryRoute — 새 경로는 "지금" 시작, 지금 자리에서 출발
var route = new DecoyRoute { StartAt = now, Gait = gait, Speed = ..., Points = points };   // points[0] = from(지금 자리)
// DecoyBrain.Write/Flush — 모아서 0.1초마다 방 속성으로
pending[DecoyRouteBook.KeyOf(a.Id)] = DecoyRoute.Encode(route);   // WriteInterval = 0.1f
// DecoyView.Follow — 모든 화면: 그 시각의 경로 위치를 그대로 놓음(보정 없음)
transform.position = pose.Position + Vector3.up * groundOffset;
```

- 다른 화면은 새 경로를 (모으는 시간 0~0.1초 + 서버 왕복 지연)만큼 늦게 받는다. 그동안은 옛 경로로 그리다가, 받는 순간 "이미 그만큼 지난" 새 경로 위치로 **바로 놓는다** → 달리는 AI(약 8 m/s)는 1~2.5 m, 지연이 크면 그 이상 튄다. 방향이 바뀌는 도망(0.3초마다 생각)에서 특히 잦다.
- §69 E2: NavMesh 길이 12점을 넘으면 잘라서 끝에서 이어 간다. 방장은 끊김 없이 다음 경로로 가지만, 다른 화면은 잘린 끝에서 **멈춰 서 있다가** 새 경로가 오면 튄다(지하 나선 내리막 등 꺾임이 많은 길).
- 방장이 바뀌면(`AdoptRoutes`) 남은 경로를 이어받으므로 큰 문제는 없지만, 경로가 없는 AI는 상태의 마지막 자리(`d.Pos`)에서 다시 시작해 튈 수 있다.
- 20초 측정(진저브레드, 오프라인): 받는 쪽에서 경로가 잘리는 경우(`Sanitize`)는 0건 — 이 원인은 아님.

**고침 A1. "미래에 시작하는 경로"** — 돌진 예고와 같은 방식. 방장은 새 경로를 `StartAt = now + RouteLead(0.25초)`로 만들고, 시작점은 옛 경로의 그 시각 위치로 한다. 방장 자신도 그때까지 옛 경로로 간다 → 다른 화면이 시작 전에 받으므로 튀지 않는다.

```csharp
// DecoyBrain
private const float RouteLead = 0.25f; // 모으기 0.1초 + 왕복 지연 여유

private double LeadStart(Agent a, double now, out Vector3 from)
{
    double startAt = now + RouteLead;
    from = a.HasRoute ? DecoyRoute.Sample(a.Route, startAt).Position : manager.Routes.PositionOf(State(a.Id), now);
    return startAt;
}
// TryRoute: double startAt = LeadStart(a, now, out Vector3 leadFrom); points[0] = leadFrom; route.StartAt = startAt;
// NavMesh 길 찾기도 leadFrom에서 시작(SamplePosition(leadFrom, ...))
// 잘린 경로 이어 가기(§69 E2): 다음 경로를 잘린 경로가 끝나기 RouteLead 전에 미리 만들어 StartAt = 앞 경로 EndsAt
```
- 도망 반응이 0.25초 늦어진다(술래에게는 AI가 0.25초 늦게 방향을 트는 것으로 보임). 잡기 판정은 §70 직전 경로 비교가 그대로 받쳐 준다. 대신 0.15초로 줄이는 것도 가능(Q3).

**고침 A2. 화면 쪽 이음(안전망)** — 새 경로를 받은 순간 위치가 0.3 m 넘게 바뀌면, 그 차이를 0.25초 동안 줄여 가며 보탠다(지연이 RouteLead보다 클 때·방장 교체 때).

```csharp
// DecoyView
private Vector3 correction;            // 남은 보정(화면 위치 - 경로 위치)
private int seenRevision = -1;
private const float BlendSeconds = 0.25f, BlendMin = 0.3f, BlendMax = 6f;

private void Follow(EscapeState.Decoy d, double now)
{
    ...
    Vector3 target = pose.Position + Vector3.up * groundOffset;
    if (manager.Routes.Revision != seenRevision)
    {
        seenRevision = manager.Routes.Revision;
        Vector3 jump = transform.position - target;
        if (jump.sqrMagnitude > BlendMin * BlendMin && jump.sqrMagnitude < BlendMax * BlendMax) correction = jump;  // 6 m 넘으면 그냥 옮김(진짜 순간이동)
    }
    correction = Vector3.MoveTowards(correction, Vector3.zero, correction.magnitude / BlendSeconds * Time.deltaTime + 0.01f);
    transform.position = target + correction;
    ...
}
```
잡기 판정은 경로 위치로 하므로(술래가 보낸 AI 위치를 방장이 경로 + 직전 경로와 비교, 2 m) 화면 보정 0.3~6 m가 판정 오차를 키우지 않도록, 술래 화면에서 `DecoyView.RequestCatch`가 보내는 위치는 `transform.position - correction`(경로 위치)로 바꾼다.

#### 71.4.3 N-B 들기에서 튐, N-C 술래 돌진 표시

**N-B 들기**
```csharp
// PlayerCarryFollower.Detach — 들린 사람 화면에서: 자기 화면의 드는 사람(늦게 보임) 앞 1.2 m에 내려놓음
Vector3 dropPos = carrier.position + carrier.forward * ReleaseDropDistance;
rb.position = dropPos; self.transform.SetPositionAndRotation(dropPos, upright);
// 다른 화면: 들린 동안은 CarriedBodyPresenter가 손 위에 놓다가, 들기가 끝나면 NetworkTransformSync.Interpolate로 받은 위치를 따라감
if (snapDistance < (transform.position - RemotePosition).magnitude) transform.position = RemotePosition;   // 10 m 넘으면 순간이동
```
- 드는 사람이 달리면(8 m/s, 스케이트 16 m/s) 들린 사람 화면의 드는 사람은 지연 + 보간만큼 뒤에 있다 → 내려놓는 자리가 다른 화면의 손 위치보다 뒤 → 손 위에서 뒤로 튐(1~4 m).
- 들린 사람이 연타로 빠져나갈 때(§69 C2)도 같은 경로.
- 고침 B1: 내려놓을 자리를 **드는 사람 화면**이 정해 RPC로 알리고(`Release(dropPos)`), 들린 사람은 그 자리로 간다. B2: 들기가 끝난 원격 화면은 손 위치에서 받은 위치까지 0.2초에 걸쳐 옮긴다(위 A2와 같은 이음).

**N-C 술래 돌진 표시(§70 D6)**
```csharp
// MonsterController.TickRemoteDash — 원격: 예고 시각이 되면 끝 알림을 기다리지 않고 길을 따라 움직임
if (now < remoteDash.MoveStartsAt) return false;
Vector3 point = remoteDash.PointAt(now);   // 기절·잡기로 돌진이 취소돼도 DashEnd가 올 때까지(지연만큼, 약 0.1초 = 6.8 m) 앞으로 감
```
- 고침 C1: 술래 화면은 실제로 출발할 때 **늘** `DashStarted`를 보내고(지금은 늦을 때만), 원격 화면은 그것을 받은 뒤부터 움직이되 늦은 만큼 빠르게 따라잡는다(0.15초 안에). 취소되면 아예 움직이지 않는다.
```csharp
// 원격: 출발 확인 전에는 제자리, 확인 뒤에는 (지금 - 출발 시각)만큼 간 자리로 최대 2배 속도로 따라감
if (!remoteDashConfirmed) return false;
Vector3 want = remoteDash.PointAt(now);
transform.position = Vector3.MoveTowards(transform.position, want, remoteDash.Speed * 2f * Time.deltaTime);
```

#### 71.4.4 N-D 빌드 섞임과 버전 확인

`PhotonServerSettings.asset`의 RPC 목록에 `DashEnd`·`DashIntent`·`DashStarted`가 붙었다(git diff). PUN은 RPC를 이 목록 번호로 보낸다. 새 이름은 끝에 붙어서 옛 RPC 번호는 그대로지만, **옛 빌드는 새 RPC·이벤트 15·요청 28을 모른다**. 에디터(새 코드) + 옛 빌드로 시험하면: 투척이 사라지고(T-a), 돌진 예고가 무시되고, 원격 돌진 표시가 없다.

고침: 빌드마다 프로토콜 번호를 정하고, 방 속성/플레이어 속성으로 비교해 다르면 입장 단계에서 알린다(막을지·경고만 할지 Q4).

```csharp
// Core/NetProtocol.cs
public static class NetProtocol
{
    public const int Version = 71; // 네트워크 형식(이벤트·RPC·요청 칸)이 바뀔 때마다 올린다
}
// 방 만들 때: room props[NetKeys.Protocol] = NetProtocol.Version
// 입장 직후(OnJoinedRoom): 방 값과 다르면 "다른 버전의 게임입니다" 안내 후 방을 나간다(또는 경고)
```

#### 71.4.5 N0 기록 도구(먼저 넣음)

원인이 여럿일 수 있어, 두 대 시험에서 **무엇이 몇 m 튀었는지와 그때 상황**을 남긴다. 모든 화면에서 돌고, 빌드에서도 로그 파일에 쓴다.

```csharp
// Dev/NetJumpProbe.cs — 남의 캐릭터·AI가 한 프레임에 JumpMeters 넘게 움직이면 기록
public class NetJumpProbe : MonoBehaviour
{
    public const float JumpMeters = 1.5f;
    private readonly Dictionary<Transform, Vector3> last = new Dictionary<Transform, Vector3>();
    private void LateUpdate()
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
        {
            if (c.View == null || c.View.IsMine) continue;
            Check(c.gameObject.transform, $"{c.Role} actor {c.View.OwnerActorNr}", Describe(c));
        }
        foreach (DecoyView v in DecoyView.All) Check(v.transform, $"AI {v.Id}", $"route rev {EscapeManager.Instance.Routes.Revision}");
    }
    private void Check(Transform t, string who, string why)
    {
        if (last.TryGetValue(t, out Vector3 p) && (t.position - p).sqrMagnitude > JumpMeters * JumpMeters)
            Debug.LogWarning($"[NetJump] {who} jumped {Vector3.Distance(p, t.position):F1} m ({why}, master {PhotonNetwork.MasterClient?.ActorNumber}, ping {PhotonNetwork.GetPing()} ms)");
        last[t] = t.position;
    }
    // Describe: 들림/들고 있음·carrier id, 원격 돌진 중, 마지막 패킷 뒤 시간, Interpolate snap 여부
}
```

### 71.5 로비 가마솥에서 술래가 정해지지 않음(④)

#### 71.5.1 흐름과 거절 이유(코드 그대로)

```csharp
// Cauldron.OnTriggerEnter — 들어간 사람 화면
if (!RoomState.IsRoomFull()) return;                                            // ① 정원 미달: 아무 반응 없음
if (RoomState.IsMonsterSelectionComplete() || RoomState.IsLocalMonster()) { revealController.ShowAgain(); return; }
PhotonNetwork.RaiseEvent(NetEventCodes.ClaimMonster, content, new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient }, ...);

// MonsterAssignmentAuthority.OnEvent — 방장
if (!RoomState.IsRoomFull()) { Debug.Log("[MonsterAssignment] Claim ignored: room not full."); return; }        // ②
if (!IsNearCauldron(claimant)) { Debug.LogWarning("... is not at the cauldron."); return; }                       // ③ 방장 화면 위치 3 m
int[] next = MonsterRoster.TryAppend(MonsterRoster.Current(), claimant, capacity);
if (next == null) { Debug.Log("... already a monster or no seat is left."); return; }                             // ④
```

- 이 두 파일은 2026-10월 이후 바뀌지 않았다(git `766f357f` 이후 없음). §70과 무관.
- 거절 이유는 **방장 PC 로그에만** 남는다. 들어간 사람 화면에는 아무 표시가 없어 "고장"으로 보인다.
- ① 방 정원(방 설정 인원)보다 적게 들어와 있으면 가마솥은 반응하지 않는다(§30.2 의도). 예: 5명 방에 4명.
- 정원이 차기 **전부터 안에 서 있던** 사람은 나왔다가 다시 들어가야 신청된다(§30.7-2 사용자 결정).
- ③ 방장은 자기 화면에 보이는(보간·지연된) 위치로 재므로, 뛰어 들어가 트리거에 닿는 순간 방장 화면에서는 아직 3 m 밖일 수 있다(달리기 8 m/s × 0.3초 = 2.4 m + 트리거 가장자리).
- 방장 교체가 겹치면(§43 방장 정책) 신청이 옛 방장에게 가서 버려질 수 있다.

#### 71.5.2 고침

**L1. 결과 알림** — 방장이 신청을 처리하면 결과를 신청한 사람에게 보낸다. 들어간 사람 화면에 짧은 안내(정원 미달·가마솥에서 멂·이미 정해짐·자리 없음·술래 확정).

```csharp
// NetEventCodes
public const byte ClaimResult = 16; // 방장 → 신청한 사람: 가마솥 신청 결과(byte)
public enum ClaimOutcome : byte { Confirmed = 0, RoomNotFull = 1, NotAtCauldron = 2, NoSeat = 3 }

// MonsterAssignmentAuthority — 각 return 자리에서
private static void Reply(int actor, ClaimOutcome o) =>
    PhotonNetwork.RaiseEvent(NetEventCodes.ClaimResult, (byte)o, new RaiseEventOptions { TargetActors = new[] { actor } }, SendOptions.SendReliable);
// Cauldron(또는 LobbyHud): ClaimResult를 받으면 EscapeTextsSO/LobbyTextsSO의 문구로 ScreenToast
```

**L2. 가마솥 근처를 패킷 기준 기록으로** — `PositionHistory`는 GameScene뿐 아니라 로비에서도 돈다(DontDestroyOnLoad). 최근 0.6초 동안 받은 위치 중 트리거에 가장 가까웠던 거리로 잰다.

```csharp
private bool IsNearCauldron(int actor)
{
    ...
    if (PositionHistory.TryGet(character.View.ViewID, out PositionTrack t))
    {
        // 기록된 길(최근 0.6초)에서 트리거에 가장 가까운 점
        Vector3 closest = cauldronTrigger.ClosestPoint(t.NewestPoint);
        if (t.TryMinDistance(closest, PhotonNetwork.Time - 0.6, PhotonNetwork.Time, t.NewestPoint, out float d) && d <= CauldronReachSlack) return true;
    }
    return Vector3.Distance(cauldronTrigger.ClosestPoint(at), at) <= CauldronReachSlack;
}
```

**L3. 이미 안에 있다가 정원이 찬 경우** — 지금은 다시 들어와야 한다(사용자 결정 §30.7-2). 안에 서 있는 사람을 정원이 차는 순간 자동 신청할지 Q5.

**L4. 신청 재전송** — 신청 후 1초 안에 결과(L1)가 없으면 한 번 더 보낸다(방장 교체 경합). 방장 쪽은 같은 사람의 중복 신청을 `TryAppend`가 이미 걸러 준다.

### 71.6 Dedicated Server 리팩토링과의 관계

- §70에서 넣은 것은 `Core/NetAuthority.cs`(4줄짜리 래퍼)와 순수 계산 클래스들뿐이고, **기존 코드의 `PhotonNetwork.IsMasterClient`·`PhotonNetwork.Time` 54·91곳은 하나도 바꾸지 않았다**. 그래서 로비·들기·AI 이동의 동작이 바뀌지 않았다.
- 다만 §70은 네트워크 *형식*(RPC 3개·이벤트 1개·요청 칸 2개)을 늘렸다 → **모든 PC가 같은 빌드**여야 한다. 시험할 때 한 PC라도 옛 빌드면 ③과 같은 "반쪽 동작"이 생긴다(71.4.4 버전 확인으로 막음).
- 앞으로 서버 전환 때도 같은 원칙: 새 형식을 넣을 때마다 `NetProtocol.Version`을 올린다.

### 71.7 확인할 것(사용자)

| # | 질문 | 권장 |
| --- | --- | --- |
| Q1 | 물풍선: (A) 20° + 중력 14.2 = 정확히 1.5배·0.79초 도착·꼭대기 1.1 m (B) 20°만(1.25배·0.94초) | A |
| Q2 | 수색 폭탄 터지는 시간도 1초로 맞출까? (지금 2초) | 2초 유지(요청 없음) |
| Q3 | AI 경로 미리 보내기 시간: 0.25초(튐 거의 없음, 도망 반응 0.25초 늦음) / 0.15초(반응 빠름, 지연 큰 사람은 조금 튐 → 화면 이음이 덮음) | 0.25초 |
| Q4 | 빌드 버전이 다를 때: (A) 입장 막고 안내 (B) 경고만 | A |
| Q5 | 로비: 가마솥 안에 서 있는 채로 정원이 차면 자동으로 술래 신청? (지금은 다시 들어와야 함, §30.7-2) | 자동 신청 |
| Q6 | 지난 시험 때 **모든 PC가 같은(§70 이후) 빌드**였는지, 가능하면 방장 PC의 Console/Player.log에서 `[MonsterAssignment]`·`[Projectile]`·`[NetGuard]` 줄을 보내 주실 수 있는지 | — |

#### 71.7.1 확정(2026-11-12 사용자 답)

| # | 확정 |
| --- | --- |
| Q1 | A — 물풍선 20° + 중력 14.2(정확히 1.5배) |
| Q2 | 수색 폭탄도 **1초**(섬광탄과 같게) |
| Q3 | AI 경로 미리 보내기 0.25초 |
| Q4 | 빌드 버전이 다르면 입장을 막고 안내 |
| Q5 | 가마솥 안에 서 있는 채로 정원이 차면 자동 신청 |
| Q6 | 시험은 모두 같은 PC(GTX 1060·RAM 16 GB, 핫스팟)에서 빌드 4개를 동시에 켰다(에디터 실행 없음). 집 PC(RTX 3070 Ti·RAM 32 GB)에서는 문제 없음 → 느린 PC + 핫스팟에서 드러나는 약점으로 판단(§72 E1·E2·E3 등) |

#### 71.7.2 추가 확정(2026-11-12 사용자 답, 구현 중 질문)

| # | 확정 |
| --- | --- |
| 미리보기 | 물풍선·섬광탄: 점선 궤적과 조준점 **둘 다 없앤다**. 수색 폭탄은 처음에 R 길게 누르기 미리보기를 남겼다가, 구현 중 추가 요청("수색 폭탄도 물풍선이랑 동일하게 던져지게")으로 **수색 폭탄도 없앰** — 아래 B3 |
| 선착순 | 가마솥 자리보다 들어간 사람이 많으면 **먼저 들어간 사람**(들어간 시각 기준) |
| 버전 | 빌드 버전은 **Player Settings의 Version**(`Application.version`)을 쓴다 — 별도 상수(`NetProtocol.Version`)는 만들지 않음 |
| 범위 | 이번에는 §71·§72만. 새 진행 목록 항목은 다음으로 |

### 71.8 단계

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| R0 | 코드·git 조사, 오프라인 재현(수색 폭탄 1초 사라짐·AI 경로 잘림 0건), 계획(이 절) | ✅ |
| R1 | 확인(Q1~Q6) | ✅ 71.7.1 |
| B1 | 물풍선 20°·중력 14.2, 섬광탄 1초, 수색 폭탄 1초(에셋 + `ProjectileSetup`) + 시험, 물풍선·섬광탄 점선·조준점 삭제 | ✅ |
| T1~T4 | 던지기 거절 알림(`ThrowRejected` + 이유 `ThrowReject`, 쿨타임 돌려줌, 알림 문구)·손 위치(패킷 기록 0.5초 + 돌진 길 4 m)·쿨타임 여유 0.25초·예측 2초 + 시험 | ✅ |
| V1 | 빌드 버전 = `Application.version`을 `PhotonNetwork.GameVersion`으로 — 버전이 다르면 서로의 방이 보이지도, 들어가지도 않는다(71.7.2) | ✅ |
| N0 | `NetJumpProbe` 기록 도구(빌드 로그 포함, 긴 프레임은 25 m/s × 프레임만큼 여유), F9 핫스팟 흉내(150 ms·50 ms·2 %) | ✅ |
| A1~A2 | AI 미래 시작 경로(0.25초 뒤 시작, 시작 전까지 직전 경로)·새 경로 시작점 = 그 시각의 옛 경로 위치·화면 이음(0.25초 보정)·잡기 요청은 경로 위치로 + 시험. `RouteSwitchGrace`(0.3초)는 이제 화면이 실제로 바뀌는 시작 시각부터 세므로 늘리지 않았다 | ✅ |
| B1~B2 | 들기: 드는 사람 화면이 내려놓을 자리(앞 1 m)를 정해 RPC로 보냄, 6 m 넘게 다르면 받은 쪽 위치 | ✅ |
| C1 | 술래 원격 돌진: `DashStarted`(실제 출발) 확인 뒤 움직임, 0.6초 안에 확인이 없으면 취소, 속도 2배로 따라잡기, 바닥 찾기 +1 m·6 m·1.5 m 위 무시(E8) | ✅ |
| L1~L4 | 로비: 결과 알림(`ClaimResult` 16, `ClaimOutcome`)·패킷 기록 근처 판정(1.5초)·안에 서 있으면 정원이 찰 때 자동 신청·먼저 들어간 사람(0.4초 모아 들어간 시각 순)·1초마다 재전송 3번 | ✅ |
| P1 | Play Mode(진저브레드·대기실): 물풍선·섬광탄·수색 폭탄 던지기, AI 경로 교체 튐 기록 0(긴 프레임 제외), 거절 알림, 로비 가마솥 자동 신청 — 71.10 | ✅ (진저브레드만) |
| P2 | 두 대(같은 빌드, PUN 지연 시뮬레이션 80·150 ms): `[NetJump]` 0건 목표, 수색 폭탄 20회 사라짐 0, 로비 술래 선정 10회 | 사용자 대기(에디터 한 대로는 원격 화면을 만들 수 없음) |
| B3 | (추가 요청) 수색 폭탄도 물풍선처럼: 20°·중력 14.2, 누르면 바로 던짐, 조준점·점선 없음(튕김·첫 충돌 1초 뒤 터짐은 그대로) | ✅ |
| DOC | 결과(71.10)·README | ✅ |

순서: B1(값) → T(수색 폭탄) → V1·N0 → A·B·C(순간이동) → L(로비) → P → DOC.

### 71.9 위험과 주의

- 물풍선 20°는 낮게 날아 앞 장애물에 먼저 맞기 쉽다 — 실제로 던져 보고 각도·중력은 에셋에서 바로 조정할 수 있다.
- AI 미래 시작(A1)은 방장이 0.25초 앞을 미리 정하므로 아주 가까이 온 술래에게 AI 반응이 0.25초 늦다. 잡기 판정(§70 직전 경로 0.3초)과 맞물리도록 `RouteSwitchGrace`를 RouteLead + 0.3초로 늘린다.
- 버전 확인을 넣으면 옛 빌드로는 새 방에 들어갈 수 없다 — 시험 PC 모두 새로 빌드해야 한다.
- 규칙: Play Mode 중 업로드·컴파일 금지, 맵 빌더 실행 안 함, 위험한 변경은 확인 뒤.

### 71.10 결과(2026-11-12)

- **값**: 물풍선 20°·중력 14.2(정확히 1.5배), 섬광탄·수색 폭탄 첫 충돌 1초 뒤 터짐. 수색 폭탄도 20°·중력 14.2(추가 요청 B3).
- **미리보기**: 물풍선·섬광탄·수색 폭탄 모두 점선 궤적·조준점 없음(`ToolUser`에서 미리보기 제거, `NoiseBombPresenter`는 수색 키를 누르면 바로 던짐). `ThrowPreview` 클래스는 이제 쓰는 곳이 없다(지워도 됨 — 지우기는 확인 뒤).
- **거절**: 방장이 던지기를 받지 않으면 던진 사람에게만 `ThrowRejected`(이유 포함) → 예측 투사체를 바로 지우고 쿨타임을 돌려주며 "던지기가 취소됐어요"(쿨타임 거절은 문구 없음). 손 위치는 받은 패킷 기록·돌진 길로 확인.
- **버전**: `PhotonNetwork.GameVersion = Application.version` — **새 빌드마다 Player Settings → Version을 올리고, 시험하는 모든 PC가 같은 빌드여야 한다**(다르면 방 목록에 안 보임).
- **순간이동**: AI 경로는 0.25초 뒤에 시작하도록 미리 보내고 시작 전까지는 직전 경로를 따른다. 들린 사람 내려놓을 자리는 드는 사람이 정한다. 원격 돌진은 실제 출발 신호 뒤에 움직인다. `[NetJump]` 기록 도구 + F9 핫스팟 흉내.
- **로비**: 가마솥 결과 알림(정원 미달·가마솥 밖·자리 없음·답 없음), 1초 재전송 3번, 안에 서 있는 채로 정원이 차면 자동 신청, 자리보다 많으면 먼저 들어간 사람.
- **시험**: EditMode — 새·관련 시험 `Request1113NetTests`·`Request1112ThrowTests`·`Request1109Tests`·`Request1011Tests` 통과(18 + 62), 전체 416/417(실패 1개 `Request1107Tests.Settings_HaveModelClipsAndSlimeCharacter`는 §70 전부터 실패하던 설정값 시험 — 이번 변경과 무관).
- **Play Mode(진저브레드 오프라인)**: 물풍선 0.48초 도착·미리보기 선 0개 / 섬광탄 1.88초(튕김 2번 + 1초)·선 0개 / 수색 폭탄 방장 승인·낮게 날아 튕김 2번·1.92초·선 0개 / 없는 칸 던지기 → `rejected: NotHolding` 알림 왕복 / AI 10마리 30초 — `[NetJump]`는 모두 1.3~1.9초짜리 긴 프레임(에디터 도구 호출 중 멈춤)에서만 나와 기록 도구에 프레임 여유를 넣음, 보통 프레임에서는 0건. **대기실(GameLobbyScene 오프라인)**: 가마솥 안으로 옮기자 자동 신청 → `Accepted` → 괴물 확정. Console 예외 0.
- **못 한 것**: 두 대 시험(P2)은 에디터 한 대로 원격 화면을 만들 수 없어 사용자 시험 대기. 놀이공원·초콜릿 공장·사탕 숲 맵 Play Mode는 하지 않음(이번 변경은 맵과 무관한 공통 코드).

---

## 72. 2026-11-12 요청 — 네트워크 전수 조사(§71에서 말한 것 외에 문제가 될 수 있는 곳)

기준: GitHub `feature/gameplay-overhaul` 최신(`db1d9dbc`, 2026-11-12 20:28)을 받아 스크립트 272개 전부를 훑었다. 본 범위: RPC 10개(정의 3개 파일)·RPC 호출 12곳, `RaiseEvent` 31곳(방장에게 보내는 요청 7종), 방 속성 쓰기(`AuthorityProps` 43곳·`SetCustomProperties` 15곳), 위치 동기화(`OnPhotonSerializeView` 2곳·`NetworkTransformSync`), 방장 교체 처리(`OnMasterClientSwitched` 11곳), 공용 시계(`PhotonNetwork.Time` 92곳), 씬 전환(`LoadLevel`·`IsMessageQueueRunning`), 생성·삭제(`PhotonNetwork.Instantiate` 6곳·`Destroy` 1곳), 프로젝트 설정(`runInBackground`).

표시: **높음** = 실제 플레이에서 자주 보일 수 있음 / **중간** = 특정 상황에서 보임 / **낮음** = 드묾·부하·로그. §71에서 이미 다룬 것(71.x)은 짧게만 적는다.

### 72.0 요약

| # | 내용 | 정도 | 보이는 증상 |
| --- | --- | --- | --- |
| E1 | **에디터가 방장일 때, 에디터 창이 포커스를 잃으면 Play Mode가 크게 느려짐**(실측: 한 프레임 1초 이상) | 높음 | AI 순간이동·잡기 거절·투척 사라짐·문/상자 늦음 — 방장 일이 통째로 멈춤 |
| E2 | 판 시작 때 모든 사람이 목소리 조각(1인당 40 KB, 신뢰 전송)을 한꺼번에 보냄 | 높음 | 시작 직후 1~수 초 동안 모든 동기화가 밀림 → 시작 직후 순간이동·느린 시작 |
| E3 | 방장에게 보내는 요청 7종이 방장 교체 중이면 **조용히 사라짐**(재전송·응답 없음) | 중간 | 상자·문·던지기·AI 잡기·가마솥·시작 버튼이 가끔 "안 먹음" |
| E4 | 방장이 바뀐 직후 상태 경합: 새 방장이 옛 상태로 커밋 → 이전 방장의 늦은 쓰기와 엇갈림 | 중간 | 줍기·상자·재료가 되돌아가거나 두 번 처리 |
| E5 | 방장 교체 때 판정용 기록이 비워짐(위치 기록 1.5초·쿨타임·잡기 간격) | 중간 | 교체 직후 잡기 거절, 도구 쿨타임 무시 |
| E6 | 들고 있는 사람이 탈것(호박 마차·대포·모자)을 타면 들린 사람이 **함께 맵 반대편으로** 내려질 수 있음 | 중간 | 들린 플레이어 순간이동 |
| E7 | 방장 자신의 방 속성 메아리를 감시 코드가 "조작"으로 보고 다시 씀 | 낮음 | 트래픽 2배·`[NetGuard] ... restoring` 경고 로그(실제 조작처럼 보여 혼란) |
| E8 | 원격 술래 돌진 표시의 바닥 찾기가 발 3 m 위에서 쏨 | 낮음 | 지하·건물 안에서 돌진하는 술래가 천장 위로 떴다 내려옴 |
| E9 | 문 상태: 방장 화면에서 앞선 표의 메아리가 다른 문을 잠깐 되돌림 | 낮음 | 방장 화면에서만 문이 깜빡 |
| E10 | 원격 캐릭터 보간이 "마지막 위치로 비율 따라가기"(시간 버퍼 없음) | 낮음 | 지연이 흔들릴 때 끊겨 보임, 10 m 넘으면 순간이동(탈것·엘리베이터는 정상) |
| — | §71: AI 경로 교체 지연(71.4.2)·들기 내려놓기(71.4.3)·술래 돌진 취소(71.4.3)·빌드 섞임(71.4.4)·투척 거절 무알림(71.3)·가마솥 결과 무알림(71.5) | — | — |

**괜찮았던 것**(문제 없음 확인): RPC 보낸 사람 확인(들기·놓기·거절·잡기·빠져나가기·돌진 예고 모두 `info.Sender`로 주인 확인), 방장 전용 알림·명중의 보낸 사람 확인(`SentByMaster`), 방장 속성 보호(`RoomPropertyGuard`), 씬 전환 대기열 처리(`RoomSceneFollower`·`PunSceneLoad`), 빌드의 `runInBackground: 1`, 방장 화면이 자기 쓰기의 늦은 메아리로 AI 경로·상태를 되돌리지 않는 처리(`EscapeManager.OnRoomPropertiesUpdate` 282행·306행).

### 72.1 E1 에디터 방장의 백그라운드 저속(높음)

- 빌드는 `ProjectSettings.runInBackground: 1`이라 창을 내려도 돈다. 하지만 **Unity 에디터의 Play Mode는 에디터 창이 포커스를 잃으면 크게 느려진다**. §70 검증 중 실제로 한 프레임이 1~1.5초가 되는 것을 쟀다(돌진 접촉이 1.3~1.7초 늦게 기록됨).
- 한 PC에서 에디터(방장) + 빌드(다른 플레이어)로 시험하면서 빌드 창을 클릭해 플레이하면, 방장이 하는 일 — AI 판단·경로(`DecoyBrain`), 상태 커밋, 잡기·던지기 판정, 문 — 이 모두 멈췄다 몰아서 처리된다. 다른 화면에서는 AI가 멈췄다가 순간이동하고, 잡기·던지기가 거절되거나 사라진다.
- 확인: 시험할 때 에디터를 방장이 아닌 쪽으로 하거나, 서로 다른 PC로 시험. 에디터를 꼭 방장으로 써야 하면 Unity 설정 *Preferences → General → Interaction Mode = No Throttling*과 *Game 뷰를 별도 창으로 띄워 포커스 유지*.
- 코드 보완(선택): 에디터에서 방장일 때 프레임 간격이 0.5초를 넘으면 경고 로그(`[Perf] Master editor is throttled`)를 남겨 시험 결과를 걸러낼 수 있게 한다.

```csharp
// Dev/MasterFrameWatch.cs (에디터 전용)
#if UNITY_EDITOR
private void Update()
{
    if (PhotonNetwork.IsMasterClient && Time.unscaledDeltaTime > 0.5f)
        Debug.LogWarning($"[Perf] Master editor frame took {Time.unscaledDeltaTime:F2}s (window unfocused?). Network judgments are delayed.");
}
#endif
```

### 72.2 E2 판 시작 때 목소리 한꺼번에 전송(높음)

```csharp
// Escape/VoiceStore.cs 95~112행 — VoiceNet.SendLocalVoice
float[] samples = VoiceStore.LocalSamples;      // 8000 Hz × 5초 = 40,000 바이트
for (int c = 0; c < total; c++)                  // 8,000 바이트씩 5조각
    PhotonNetwork.RaiseEvent(NetEventCodes.VoiceClip, new object[] { c, total, chunk },
        new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);   // 같은 프레임에 전부
```
- 5명이면 각자 40 KB × 4명에게 = 160 KB를 판 시작과 동시에 **신뢰 전송**으로 쏟는다. 신뢰 전송은 순서를 지켜야 하므로, 그 뒤에 오는 방 속성(첫 상태·AI 경로)·잡기 RPC가 모두 이 짐 뒤에 줄을 선다. 업로드가 느린 PC가 있으면 시작 직후 수 초 동안 다른 사람들 화면이 밀린다 — "시작 직후 순간이동", "방장 사양(연결)에 따라 시작이 느림"의 한 원인.
- 고침: (a) 대기실에서 녹음이 끝나면 바로 보내 두기(판 시작과 분리), (b) 조각을 0.2초 간격으로 나눠 보내기, (c) 같은 목소리면 다시 보내지 않기(해시 비교).

```csharp
// VoiceNet: 한 프레임에 한 조각씩, 0.2초 간격(코루틴)
private static IEnumerator SendChunks(byte[] bytes)
{
    int total = (bytes.Length + ChunkBytes - 1) / ChunkBytes;
    for (int c = 0; c < total; c++)
    {
        ... RaiseEvent(...);
        yield return new WaitForSecondsRealtime(0.2f);
    }
}
```

### 72.3 E3 방장에게 보낸 요청이 교체 중 사라짐(중간)

방장에게만 보내는 이벤트 7종: `EscapeRequest`(상자·줍기·던지기·AI 잡기 등, `EscapeManager.cs` 363·378행), `ClaimMonster`(`Cauldron.cs` 32행), `DoorStateRequest`(`InteractableDoor.cs` 155행), `StartGameRequest`·`RoomSettingsRequest`·`KickRequest`(로비). 모두 **한 번 보내고 끝**이며, 받았다는 응답이 없다.
- 방장이 나가거나(§43 방장 정책으로 바뀌거나) 요청이 이동 중일 때 방장이 바뀌면, 옛 방장에게 간 요청은 버려진다. 보낸 사람은 모른다(문은 `RequestTimeout`으로 화면만 되돌림).
- `MasterClientPolicy`는 게임 중에도 "자격 있는 사람(괴물 아닌 최선 입장자)"으로 방장을 되돌리므로 교체가 생각보다 잦을 수 있다.
- 고침: 요청에 번호를 붙이고, 방장은 처리 결과(성공·거절 이유)를 그 사람에게 알린다. 1초 안에 결과가 없거나 그 사이 방장이 바뀌었으면 한 번 다시 보낸다. 방장은 같은 사람의 같은 번호를 두 번 처리하지 않는다.

```csharp
// EscapeRequest에 Seq(요청 번호) 칸 추가. 방장: 최근 처리 번호를 사람별로 기억
private readonly Dictionary<int, int> lastSeq = new Dictionary<int, int>();
public void Handle(EscapeRequest r)
{
    if (r.Seq > 0 && lastSeq.TryGetValue(r.Sender, out int done) && r.Seq <= done) { Ack(r, duplicate: true); return; }
    ...처리...
    if (r.Seq > 0) lastSeq[r.Sender] = r.Seq;
    Ack(r, changed);
}
// EscapeManager(보낸 쪽): 결과가 안 온 요청 목록 → OnMasterClientSwitched 또는 1초 경과 시 다시 보냄
```
(§71 T1 투척 거절 알림·L1 가마솥 결과 알림이 이 틀의 일부가 된다.)

### 72.4 E4 방장 교체 직후 상태 경합(중간)

```csharp
// EscapeAuthority.Commit (1609행) — 상태 전체를 한 덩어리로 다시 씀
State.Revision++;
AuthorityProps.SetRoom(new Hashtable { { NetKeys.EscapeState, State.Encode() } });
// EscapeManager.ApplyLocalState (306행) — 방장만 낮은 번호를 무시, 다른 화면은 온 순서대로 적용
if (PhotonNetwork.IsMasterClient && State != null && state.Revision < State.Revision) return;
```
- 옛 방장이 나가기 직전 쓴 상태(번호 r+1)가 아직 서버에 가는 중인데, 새 방장은 자기 캐시(번호 r)로 이어받아(`authority.Adopt`) 다음 요청을 처리하며 r+1을 쓴다. 두 r+1이 엇갈려 도착하면 다른 화면은 나중 것을 적용 → 한쪽 변경(상자 열림·줍기)이 사라지거나 두 번 일어난다. 이전 방장 유예(1.5초) 동안 옛 방장 쓰기도 정상으로 받아들인다.
- 고침: 상태 쓰기에 Photon의 조건부 쓰기(`expectedProperties` — 서버에 있는 번호가 내가 아는 번호일 때만 씀)를 쓴다. 실패하면 서버 값을 다시 읽어 이어서 처리.

```csharp
// AuthorityProps.SetRoomIfRevision(Hashtable props, int expectedRevision)
PhotonNetwork.CurrentRoom.SetCustomProperties(props, new Hashtable { { NetKeys.EscapeRevision, expectedRevision } });
// 상태 번호를 별도 키(NetKeys.EscapeRevision)로도 함께 써서 서버가 비교할 수 있게 한다
```

### 72.5 E5 방장 교체 때 판정 기록이 비워짐(중간)

| 기록 | 위치 | 교체 직후 |
| --- | --- | --- |
| 위치 기록 1.5초 | `PositionHistory`(방장 아니면 비움) | 새 방장은 빈 기록 → 잡기는 "기록 없음" 판정(방장 화면 지금 위치 + 3 m) → 돌진 잡기 거절 |
| 도구·수색 쿨타임 | `EscapeAuthority.toolReadyAt`(38행)·`searchReadyAt`(40행) | 비어 있음 → 교체 직후 쿨타임 없이 다시 쓸 수 있음 |
| 잡기 간격·잡은 수 | `GrabKillAuthority.lastConfirmAt` | 비어 있음(잡은 수는 속성에서 이어 셈 — 정상) |
| 투사체 번호 | `ProjectileSystem.nextId` | Spawn 받을 때마다 올려 두므로 정상 |

- 고침: (a) 위치 기록은 방장이 아니어도 **모두가** 쌓아 두게 한다(패킷 받을 때 적기만 — 비용 작음). 그러면 새 방장이 바로 판정할 수 있다. (b) 쿨타임은 "다음에 쓸 수 있는 시각(공용 시계)"을 상태(`EscapeState`)에 넣어 이어받는다.

```csharp
// PositionHistory.RecordRemote — IsMasterClient 조건 제거, TryGet도 방장 조건 제거(판정은 여전히 방장만)
public static void RecordRemote(int viewId, double sentAt, Vector3 position)
{
    if (instance == null || !PhotonNetwork.InRoom) return;
    instance.TrackOf(viewId).Record(sentAt, position);
}
```

### 72.6 E6 탈것을 타며 내려놓은 들린 사람의 순간이동(중간)

```csharp
// PlayerGrabController.Update — 드는 사람이 탈것에 타면(맵을 떠남) 내려놓기
if (HasCarryReference && pv.Owner != null && EscapeManager.HasLeftMap(pv.Owner.ActorNumber)) Release();
// PlayerCarryFollower.Detach (55행) — 들린 사람 화면: 그 순간의 드는 사람 위치 앞에 내려놓음
Vector3 dropPos = carrier.position + carrier.forward * ReleaseDropDistance;
```
- 놓기 RPC(`OnReleased`)가 들린 사람에게 도착할 때, 들린 사람 화면의 드는 사람은 이미 호박 마차 순간이동·대포 비행·모자 비행으로 다른 곳에 있을 수 있다 → 들린 사람이 그 자리 앞으로 내려진다(맵 반대편·공중).
- 고침(§71 B1과 같음): 놓기 RPC에 **드는 사람이 정한 내려놓을 자리**를 담는다(탈것을 타기 직전 위치 기준). 들린 사람은 그 자리가 자기 위치에서 너무 멀면(예: 6 m) 자기 자리에 그냥 내린다.

```csharp
// PlayerGrabController.Release(Vector3? dropAt = null)
Vector3 drop = dropAt ?? transform.position + transform.forward * 1.2f;
targetPv.RPC(HideOrSeekPlayer.RpcOnReleased, targetPv.Owner, drop);
// HideOrSeekPlayer.OnReleased(Vector3 drop, PhotonMessageInfo info) → carryFollower.Detach(restorePhysics, drop)
```

### 72.7 E7 방장 자신의 속성 메아리를 조작으로 오인(낮음)

```csharp
// RoomPropertyGuard.OnRoomPropertiesUpdate (86행)
cache.TryGetValue(key, out object now);                      // 서버에서 돌아온 값(내가 0.1초 전에 쓴 옛 값일 수 있음)
object expected = AuthorityProps.ExpectedRoom(key);           // 내가 마지막으로 쓴 값(더 새 값)
if (NetSecurityRules.ValuesEqual(now, expected)) continue;    // 다르면 → "조작" → 다시 씀 + 경고
```
- PUN은 방 속성을 서버를 거쳐 돌아온 뒤에 반영한다. 방장이 같은 키를 왕복 시간 안에 두 번 쓰면(AI 경로 `DR_*`는 0.1초마다, 상태는 요청마다) 첫 메아리가 "기댓값과 다름"으로 보여 **다시 쓰기 + `[NetGuard] Room keys changed by someone other than the master — restoring` 경고**가 난다. 동작은 맞지만 트래픽이 늘고, 진짜 조작 경고와 섞여 원인 찾기를 어렵게 한다.
- 고침: 이벤트 기록(`OnEvent`의 `lastRoomWriter`)으로 **보낸 사람이 나(방장)이면** 되돌리지 않는다. 또는 기댓값에 "최근에 쓴 값 몇 개"를 두어 그중 하나면 정상으로 본다.

```csharp
if (instance.lastRoomWriter.TryGetValue(key, out int writer) && writer == PhotonNetwork.LocalPlayer.ActorNumber) continue; // 내 메아리
```
(`OnEvent`가 같은 프레임에 먼저 와야 하므로, 순서가 보장되지 않으면 "최근 값 3개" 방식으로.)

### 72.8 E8 원격 술래 돌진의 바닥 찾기(낮음, §70 코드)

```csharp
// MonsterController.TickRemoteDash (471행)
if (Physics.Raycast(point + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 9f, groundLayer, ...)) point.y = ground.point.y;
```
- 발 3 m 위에서 아래로 쏜다. 지하 동굴·건물 안처럼 천장이 3 m보다 낮은 곳(계단 밑·문틀)에서는 천장 윗면에 맞아 술래가 천장 위로 올라갔다 내려온다.
- 고침: 지금 높이 + 1 m에서 쏘고, 맞은 높이가 지금보다 1.5 m 넘게 높으면 무시.

### 72.9 E9 문 상태 메아리(낮음)

```csharp
// InteractableDoor.OnRoomPropertiesUpdate (197행) — 모든 문이 받은 표를 그대로 적용
ApplyState(ReadState(doors), instant: false);
```
- 방장이 문 A를 열고 곧바로 문 B를 열면, A만 반영된 첫 표의 메아리가 와서 방장 화면의 B를 잠깐 닫았다가 다시 연다(다른 화면은 순서대로 받아 정상). 고침: 이 문에 아직 확정 안 된 쓰기(`masterPendingWrites`)가 있으면 그 값을 우선 적용.

### 72.10 E10 원격 보간 방식(낮음)

```csharp
// NetworkTransformSync.Interpolate (50행)
if (snapDistance < (transform.position - RemotePosition).magnitude) transform.position = RemotePosition;   // 10 m
else transform.position = Vector3.Lerp(transform.position, RemotePosition, deltaTime * lerpRate);          // 비율 10
```
- 마지막으로 받은 위치를 비율로 따라가므로 패킷 간격이 흔들리면(와이파이) 빨라졌다 느려졌다 하고, 프레임에 따라 지연도 달라진다. 보통은 괜찮지만, 순간이동처럼 보이는 "툭툭 끊김"의 원인이 될 수 있다.
- 고침(선택, 큰 작업 아님): 받은 위치를 보낸 시각과 함께 2~3개 쌓아 두고, 0.1초 전 시각을 기준으로 두 점 사이를 이어 그리는 시간 버퍼 보간. §70의 `PositionHistory.RecordRemote`가 이미 받은 시각을 갖고 있어 재사용할 수 있다.

### 72.11 기타(문제는 아니지만 알아 둘 것)

- **AI 경로 `DR_*` 보호**: 접두어 키로 방장 전용이 맞게 설정돼 있다(`NetKeys.PrefixScopes`). 정상.
- **괴물 아닌 사람의 괴물 캐릭터 삭제**(`MonsterController.cs` 173행): 괴물 목록이 아직 안 온 화면은 건너뛰므로(`!RoomState.HasMonster()`) 정상 괴물을 지우지 않는다. 정상.
- **문 요청 거리 검사**: 방장 화면의 보간 위치로 잼 + 여유. 가마솥과 같은 이유로 달려와서 누르면 드물게 거절될 수 있다 → E3의 결과 알림으로 보완.
- **방장 PC 사양과 시작 속도**(진행목록 질문): 맞다. 맵 씬을 불러오고 첫 상태(`EscapeState`)를 만드는 것은 방장이 하므로, 방장 PC가 느리면 모두가 상태를 기다린다. 또 E2(목소리 전송)가 시작 순간에 겹친다. 고침: E2 + 첫 상태를 만들 때 무거운 계산(상자 배치·AI 자리 찾기 NavMesh 경로)을 여러 프레임에 나눔.

### 72.12 확인할 것(사용자)

| # | 질문 | 권장 |
| --- | --- | --- |
| A1 | 시험할 때 **에디터가 방장**이었는지, 한 PC에서 에디터 + 빌드였는지 | 서로 다른 PC, 또는 빌드를 방장으로 |
| A2 | 목소리 전송: (a) 대기실에서 녹음 끝나면 바로 보냄 (b) 시작 때 나눠 보냄 | (a) + (b) |
| A3 | 요청 재전송·결과 알림(E3)을 모든 요청에 넣을까, 투척·가마솥·AI 잡기부터 넣을까 | 모든 요청(틀 하나로) |
| A4 | 시간 버퍼 보간(E10)도 이번에 할까 | §71·E1~E9 뒤에, 시험해 보고 |

#### 72.12.1 확정(2026-11-12 사용자 답)

| # | 확정 |
| --- | --- |
| A1 | 에디터는 쓰지 않았고, 같은 PC에서 빌드 4개를 동시에 실행(GTX 1060·핫스팟). E1(에디터 저속)은 이번 증상의 원인이 아니지만, 한 PC에 4개를 띄우면 각 창의 프레임이 크게 떨어져 방장 창도 느려진다 — 같은 효과 |
| A2 | 목소리: 대기실에서 미리 보내고, 나눠 보냄 |
| A3 | 요청 결과 알림·재전송을 모든 요청에 |
| A4 | 시간 버퍼 보간(E10)은 나머지를 고친 뒤 시험해 보고 결정 |

### 72.13 단계

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| AU0 | 전수 조사(이 절) | ✅ |
| AU1 | 확인(A1~A4) | ✅ 72.12.1 |
| — | §71 단계(B1·T·V1·N0·A·B·C·L) | ✅ 71.8 |
| E1 | 방장 저속 경고(`Dev/MasterFrameWatch` — 방장 평균 15 fps 아래 2초면 `[MasterFrame]` 경고, 10초 간격) | ✅ |
| E2 | 목소리: 녹음하자마자·새로 들어온 사람에게 대기실에서 미리, 8 KB 조각을 0.2초 간격으로, 이미 보낸 사람은 생략(판 시작 때는 빠진 사람만), 받는 쪽은 씬과 무관하게 늘 받음(`VoiceNet` 송수신기), 녹음 번호로 섞임 방지 | ✅ |
| E3 | 탈출 요청: 번호(`Seq`)·방장 확인(`RequestAck` 16)·1초마다 재전송 3번·같은 번호 두 번 처리 안 함(`RequestSeqWindow`)·방장이 바뀌면 두 번 처리돼도 되는 요청만 새 방장에게(던지기·도구·떨어뜨리기·연타 제외)·끝내 답이 없으면 알림. 대기실 요청(시작·설정·강퇴·문)은 `MasterRequestResend`로 방장이 바뀌면 3초 안의 요청을 새 방장에게 다시. 가마솥은 L1~L4, 던지기는 T1 | ✅ |
| E4 | 방장 교체 유예: 새 방장은 0.5초 동안 요청을 모아 두고(Tick도 쉼) 그사이 도착한 최신 상태(높은 번호)로 이어받은 뒤 처리. 조건부 쓰기(`expectedProperties`)는 쓰지 않았다 — 늦게 온 옛 상태는 이미 번호(Revision)로 거르고, 유예로 경합 창을 닫아 충분 | ✅ |
| E5 | 위치 기록을 모든 화면이 쌓음(`PositionHistory`), 쿨타임은 모두에게 오는 승인 신호(ProjectileSpawn·ToolHit)를 보고 모든 화면이 따라 적음(`NoteApprovedUse`) | ✅ |
| E6 | 들기 놓기 자리 드는 사람이 정함(§71 B1) | ✅ |
| E7~E9 | 방장이 최근 5초 안에 쓴 값의 늦은 메아리는 되돌리지 않음(`AuthorityProps.WasRecentlyWritten*`)·돌진 바닥(§71 C1)·문은 확정 안 된 내 값을 먼저 보임 | ✅ |
| E10 | (선택) 시간 버퍼 보간 | 보류(A4 — 두 대 시험 뒤 결정) |
| P | 한 대: EditMode 통과, Play Mode 오프라인(방장 교체 유예 → "Took over as master (revision 5, 1 deferred request)"). 두 대 시험(서로 다른 PC, 같은 빌드, F9 핫스팟 흉내, 방장 강제 교체 포함)은 사용자 대기 | 일부 ✅ |

### 72.14 결정(2026-11-12 사용자): Dedicated Server 대비 설계 철회

- **PUN2 방장 방식으로 간다.** "나중에 Dedicated Server로 전환할 수 있게 설계"하라는 요구(§70 요청)는 철회한다. 같은 장르(R.E.P.O.는 PUN 방장 방식, 리썰 컴퍼니는 호스트 방식)가 이 구조로 출시됐고, 지금 문제들은 PUN에서 코드로 줄일 수 있다(§71·§72).
- 앞으로의 설계 기준:
  - 새 코드에서 Dedicated Server 전환을 위한 추상화·구조를 따로 만들지 않는다. §70.1.1의 "이번 작업부터 지킬 원칙"(새 코드는 `NetAuthority` 래퍼만 사용, 서버 이전을 위한 분리)은 더 이상 지키지 않아도 된다.
  - §70.1.1의 단계(헤드리스 방장 → Dedicated Server)는 계획에서 뺀다. 나중에 공개 매칭·조작 문제가 커지면 그때 다시 검토한다.
  - §71·§72 계획에서 서버 전환을 이유로 든 부분은 판단 근거에서 뺀다. 각 고침은 PUN에서의 문제 해결(순간이동·요청 유실·방장 교체·조작 방지)만으로 필요성이 있어 그대로 유지한다.
- 이미 들어간 코드: `Core/NetAuthority.cs`(4줄짜리 래퍼)와 순수 계산 클래스(`DashWindow`·`MonsterDashLedger`·`BallisticSim`·`ThrowSolver`)는 동작 중이고 버그 원인이 아니므로 그대로 둔다. `NetAuthority`를 `PhotonNetwork` 직접 호출로 되돌리는 정리는 필요하면 별도로 한다(동작 차이 없음).

---

## 73. 2026-11-12 요청 — 게임 시작 때 씬 이동이 느림·사양 낮은 PC가 방장이면 방이 터짐(조사)

> 요청: "멀티 플레이 할 때, 방장이 게임 시작을 누르면, 씬 이동이 느리게 가지는 현상에 대해서 조사해줘" + "사양 안좋은 컴퓨터가 방장이 된 후 게임 시작을 누르면 게임 방이 터지는 경우도 있어"
> 시험 환경(§71.7.1 Q6): 한 PC(GTX 1060·RAM 16 GB·핫스팟)에서 빌드 4개 동시 실행. 집 PC(RTX 3070 Ti·32 GB)에서는 문제 없음.

### 73.0 요약

- **씬 이동이 느린 가장 큰 원인은 맵 크기, 특히 텍스처 메모리다.** 진저브레드 마을을 한 번 불러오면 에디터 측정으로 **RAM +2.2 GB, 그래픽 메모리 +2.2 GB**가 늘어난다. 건물 텍스처 76장이 모두 4096×4096(BC7, 장당 21 MB)이고, 밉맵 스트리밍이 꺼져 있어 전부 한꺼번에 올라간다.
- 한 PC에 빌드 4개면 그래픽 메모리 약 9 GB가 필요해 GTX 1060(3/6 GB)을 넘는다. 넘친 만큼 시스템 RAM(16 GB)으로 밀려나 디스크 스왑이 생기고, 로딩이 몇 배로 느려진다. 메모리가 바닥나면 **프로세스가 죽거나(메모리 부족·그래픽 장치 제거) 멈춘다 → "방이 터짐"의 가장 유력한 원인.** 방장이 죽으면 Photon이 끊김을 알아채는 데 약 10초가 걸리고, 그동안 모두가 시작 도중에 멈춘다.
- 코드 쪽 약점도 있다.
  - 비동기 로딩 우선순위가 기본값(BelowNormal)이다.
  - 준비 시간이 "시작을 누른 순간"부터 18초로 고정이다. 늦게 들어온 사람은 준비 시간을 잃고, 방장이 늦으면 판 초기화도 늦다.
  - 괴물 도착 확인이 방장 로드 뒤 13초다. 괴물 PC가 그보다 늦으면 모두 대기실로 돌아가 방이 터진 것처럼 보인다.
- §71·§72에서 고친 것 중 이 증상과 관련된 것은 없다(시작 직후 목소리 일괄 전송(E2)만 시작 뒤 부하를 조금 줄였다).

### 73.1 시작 경로(코드)

```
방장(호스트) 시작 버튼
 → GameStartAuthority.TryStart: 시작 조건 확인, 방장 교체 직후면 1초 대기(§43 SettleSeconds)
 → AuthorityProps.SetRoom(PrepareEndTime = 지금 + SceneLoadGrace 3 + PrepareSeconds 15, 맵, 스파이, 캐릭터)
 → RoomSceneTransition.LoadLevelForRoom → OpRemoveCompleteCache → PunSceneLoad.Load → PhotonNetwork.LoadLevel
     (PUN: IsMessageQueueRunning = false, SceneManager.LoadSceneAsync(map) — 우선순위 Application.backgroundLoadingPriority)
 다른 사람: curScn(방 속성) 도착 → PUN AutomaticallySyncScene이 같은 LoadLevel → 각자 로드
 각자 로드 끝 → PlayerSpawner가 메시지 큐 재개·캐릭터 생성 → RoomSceneFollower가 LoadedScene(플레이어 속성) 게시
 방장: EscapeManager가 PrepareEndTime·괴물이 있으면 판 초기화(EscapeAuthority.Initialize)
 방장: RoomLifecycleWatcher — 방장 로드 뒤 3 + 10초에 괴물이 맵에 하나도 없으면 5초 경고 뒤 모두 대기실로
```

### 73.2 측정(에디터, 2026-11-12)

| 항목 | 진저브레드 마을 | 초콜릿 공장 | 저주받은 놀이공원 | 사탕 숲 | 대기실 |
| --- | --- | --- | --- | --- | --- |
| 텍스처 수 | 281 | 172 | 189 | 125 | — |
| 4096 텍스처 | **76** | 81 | 88 | 0 | 0 |
| 텍스처 그래픽 메모리 추정(밉 포함) | **약 1.7 GB** | 약 0.35 GB | 약 0.6 GB | 약 0.18 GB | 작음 |
| 맵 불러온 뒤 증가(실측, Play Mode) | RAM +2.2 GB · 그래픽 +2.2 GB | — | — | — | — |

- 공장·놀이공원의 4096 텍스처는 원본이 더 작은 것이 많아 실제 크기가 작다. 진저브레드 건물(지상·지하·룬·숨는 건물 20채)은 albedo·normal·ms·emission이 **모두 실제 4096**이다. 예: `GIN_HD_WitchTeapot_albedo`, `GIN_RUNE_Red_emission`, `GIN_UG_CrookedChocoCottage_ms` — 장당 21 MB.
- 설정:
  - 품질 Ultra, 텍스처 밉 제한 0(원본 크기).
  - 밉맵 스트리밍 꺼짐(`streamingMipmapsActive: 0`).
  - 비동기 로딩 우선순위 `BelowNormal`(기본값 그대로).
  - Photon `KeepAliveInBackground` 60초, `RunInBackground` 켜짐.
- 에디터 로드 시간은 3초(3프레임, 한 프레임이 약 1초 멈춤)였다. 에디터는 자산을 미리 들고 있어 빌드보다 훨씬 빠르므로 절대값보다 "한 프레임이 길게 멈춘다"는 점이 중요하다.

### 73.3 원인

| # | 원인 | 증상과 관계 | 근거 |
| --- | --- | --- | --- |
| C1 | 진저브레드 건물 텍스처 4096 × 76장, 밉 스트리밍 없음 | 로딩이 느림, 한 PC 4개면 메모리 초과 → 스왑·**프로세스 종료** | 73.2 실측 +2.2 GB / +2.2 GB |
| C2 | 비동기 로딩 우선순위 BelowNormal | 빌드에서 로딩 마무리(객체 생성·자산 올리기)를 프레임마다 조금씩만 함 → 프레임이 낮은 PC일수록 오래 걸림 | `Application.backgroundLoadingPriority` 설정 없음 |
| C3 | 준비 시간이 시작 순간부터 고정(3 + 15초) | 늦게 들어온 사람은 준비 시간을 잃는다. 방장이 늦으면 다른 사람은 맵에 와도 판 초기화(상자·AI)가 안 된 채 기다림 | `GameStartAuthority` PrepareEndTime |
| C4 | 괴물 도착 확인이 방장 로드 뒤 13초 | 괴물 PC가 방장보다 13초 넘게 늦으면 "괴물이 오지 않음" → 5초 뒤 **모두 대기실** = 방이 터진 것처럼 보임 | `RoomLifecycleWatcher.CheckMonsterArrival` |
| C5 | 로딩 화면·진행 표시 없음 | 대기실 화면이 멈춘 채 남아 "씬 이동이 느림"으로 보임 | — |
| C6 | 방장이 로드 중 죽으면 Photon이 알아채는 데 약 10초, 그동안 시작 절차가 멈춤 | 사양 낮은 방장일 때 방이 터지는 체감 | PUN 기본 끊김 판정 |

"방이 터짐"이 정확히 어떤 모습인지(① 방장 창이 꺼짐/멈춤 ② 모두 대기실로 돌아감 ③ 모두 첫 화면(로비)으로 튕김)에 따라 C1·C6(①·③)인지 C4(②)인지 갈린다. 해당 PC의 로그로 확인할 수 있다(73.6).

### 73.4 고칠 방법

#### L1 텍스처 줄이기(C1, 효과 가장 큼)

- 진저브레드 건물 텍스처를 Standalone 최대 2048로 줄인다(albedo·normal 2048, ms·emission 1024). 4096 → 2048이면 메모리가 4분의 1이다. 추정 1.7 GB → 약 0.4 GB. 원본 파일은 그대로 두고 가져오기 설정만 바꾸므로 언제든 되돌릴 수 있다.
- 놀이공원·공장의 실제 4096 텍스처도 같은 기준을 적용한다.

```csharp
// Editor/Optimization/TextureBudget.cs (계획)
var imp = (TextureImporter)AssetImporter.GetAtPath(path);
var ps = imp.GetPlatformTextureSettings("Standalone");
ps.overridden = true;
ps.maxTextureSize = IsDetailMap(path) ? 1024 : 2048; // _ms·_emission은 1024
ps.format = TextureImporterFormat.Automatic;
imp.SetPlatformTextureSettings(ps);
imp.SaveAndReimport();
```

#### L2 밉맵 스트리밍(C1)

- `QualitySettings.streamingMipmapsActive = true`로 하고 예산을 정한다(예: 1024 MB). 멀리 있는 건물은 작은 밉만 올린다. 텍스처마다 `streamingMipmaps` 켜기(L1 도구에서 같이).

#### L3 로딩 우선순위(C2)

```csharp
// PunSceneLoad.Load (계획)
Application.backgroundLoadingPriority = ThreadPriority.High;   // 로드하는 동안만
PhotonNetwork.LoadLevel(sceneName);
// RoomSceneFollower가 로드 끝(IsBusy == false)을 보면 BelowNormal로 되돌림
```

#### L4 모두 도착한 뒤 준비 시간 시작(C3·C4)

- 시작할 때는 맵만 정하고, PrepareEndTime은 방장이 "방 안 모든 사람의 LoadedScene == 맵"을 확인한 순간(최대 30초)에 쓴다. 늦게 온 사람도 준비 시간 15초를 온전히 받는다. 그전까지는 모두 로딩 화면.
- 괴물 도착 확인은 "괴물이 방에 있고 아직 로딩 중"이면 기다린다(LoadedScene이 대기실이면서 로딩 중 표시가 있는 동안). 최대 대기를 13초 → 45초로 늘리고, 방을 나간 경우만 바로 처리한다.

```csharp
// GameStartAuthority / 새 MapArrivalGate (계획)
if (!RoomState.TryGetDouble(NetKeys.PrepareEndTime, out _) &&
    (MapArrival.AllArrived(players, loadedScenes, map) || Time.unscaledTime - loadStartedAt > MaxArrivalWait))
    AuthorityProps.SetRoom(new Hashtable { { NetKeys.PrepareEndTime, PhotonNetwork.Time + settings.PrepareSeconds } });
```

#### L5 로딩 화면(C5)

- 시작을 누르면 모두 로딩 화면: 진행도(`PunSceneLoad.Current.progress`), "다른 참가자를 기다리는 중 (3/4)". 맵이 열린 뒤에도 PrepareEndTime이 정해질 때까지 유지.

#### L6 방장이 맵에 먼저 들어가야 하는 일 줄이기(C3·C6)

- 판 초기화(`EscapeAuthority.Initialize`)는 방장이 맵에 도착해야만 된다. 방장이 늦으면 모두 기다린다. L4로 "모두 도착 뒤 시작"이 되면 방장이 늦어도 판 시간이 줄지 않는다.
- 방장 정책(§43)은 "괴물이 아닌 최선 입장자"로 고정이다. 시작 전 대기실에서 방장 PC의 프레임이 많이 낮으면(`MasterFrameWatch`, §72 E1) 시작 버튼 옆에 "방장 PC가 느립니다" 안내만 넣는다. 자동으로 방장을 바꾸지는 않는다(사용자 결정 필요 — Q3).

#### L7 측정 로그

- `[LoadTiming]`: 시작 누름 · LoadLevel · curScn 받음 · 씬 열림 · 첫 프레임 · 모두 도착 시각과 그때 메모리(`Profiler.GetTotalAllocatedMemoryLong`). 빌드 Player.log에 남는다. 고친 뒤 효과를 같은 시험으로 비교한다.

### 73.5 확인할 것(사용자)

| # | 질문 | 권장 |
| --- | --- | --- |
| Q1 | 건물 텍스처를 2048(ms·emission 1024)로 줄여도 될까? 가까이서 보면 약간 흐려질 수 있다 | 줄임(효과 가장 큼, 되돌리기 쉬움) |
| Q2 | 로딩 화면 + "모두 도착한 뒤 준비 시간 시작"(L4·L5)을 넣을까? | 넣음 |
| Q3 | 사양 낮은 PC가 방장일 때: (a) 안내만 (b) 대기실에서 더 빠른 PC에게 방장을 자동으로 넘김 | (a) |
| Q4 | 방이 터졌을 때 모습: ① 방장 창이 꺼짐/멈춤 ② 모두 대기실로 ③ 모두 로비로 튕김 — 그리고 가능하면 그 PC의 로그 | — |

### 73.6 로그 위치(Windows 빌드)

- `%USERPROFILE%\AppData\LocalLow\DefaultCompany\TagOfChaos\Player.log`(직전 실행은 `Player-prev.log`). 같은 PC에서 4개를 띄우면 마지막에 켠 것만 남는다 — 각 창을 `-logFile` 옵션으로 따로 남기면 좋다(예: `TagOfChaos.exe -logFile log1.txt`).
- 프로세스가 죽었으면 `%TEMP%\DefaultCompany\TagOfChaos\Crashes\` 폴더에 crash.dmp와 Player.log가 남는다.
- 찾을 줄: `[RoomSync]`(씬 이동), `[RoomLifecycle]`(괴물 도착 확인·대기실 복귀), `Disconnect`/`DisconnectByServer`/`ClientTimeout`(끊김), `Out of memory`/`Could not allocate`(메모리 부족), `[MasterFrame]`(§72 E1).

### 73.5.1 확정(2026-11-12 사용자 답)

| # | 확정 |
| --- | --- |
| Q1 | 텍스처는 줄이지 않는다(L1·L2 하지 않음) |
| Q2 | 로딩 화면 + 모두 도착한 뒤 준비 시간 시작 — 넣음 |
| Q3 | 사양 낮은 방장: 안내만(자동으로 방장을 넘기지 않음) |
| Q4 | 방장 창이 멈추고, 모두 대기실로 돌아감 — 방장 PC의 Player.log 받음(73.5.2) |

### 73.5.2 받은 로그 분석(방장 PC, Player.log)

| 줄 | 내용 | 뜻 |
| --- | --- | --- |
| `Renderer: NVIDIA GeForce GTX 1050`, `VRAM: 4021 MB` | 방장 PC는 GTX 1050 4 GB | 진저브레드 맵 하나에 그래픽 메모리 약 2.2 GB(73.2) — 같은 PC에 창이 여럿이면 바로 넘친다 |
| `Mono path[0] = '\\192.168.219.100\3DTagOfChaosGame/...'` | **게임을 네트워크 폴더(다른 PC의 공유 폴더)에서 실행** | 맵·텍스처·모델을 모두 네트워크로 읽는다 |
| `Loaded All Assemblies, in 29.592 seconds` | 코드 파일 읽기만 30초(보통 1초 안) | 네트워크 폴더 읽기가 매우 느림 → **씬 이동이 느린 가장 큰 원인**. 여러 창이 동시에 같은 폴더에서 맵(초콜릿 공장 모델·에셋 약 1.3 GB)을 읽으면 더 느리다 |
| `[MasterFrame] ... runs at 9 fps` | 대기실에서 방장 창이 초당 9프레임 | §72 E1 경고가 실제로 잡힘 |
| `Moving the room to ChocolateFactory` → `Spawned cookie` → `Connection lost. OnStatusChanged to DisconnectByServerTimeout` | 맵을 불러온 직후 **서버가 방장의 응답을 오래 못 받아 끊음** | 방장 창이 멈춘 동안(로딩 마무리·메모리 부족) + 같은 네트워크로 게임 파일을 읽느라 Photon 패킷이 밀림. PUN의 보조 스레드(로딩 중 ACK, 60초)로도 막지 못할 만큼 PC나 네트워크가 막혔다 |
| `[RoomExit] Left room. Loading lobby scene.` | 방장은 첫 화면으로 | — |

- 다른 사람이 "모두 대기실로" 돌아간 이유: 방장이 끊기면 새 방장이 이어받는다. 그런데 괴물(actor 5) 창이 아직 로딩 중이면, 예전 코드는 새 방장 로드 뒤 13초에 "괴물이 오지 않음"으로 보고 5초 뒤 모두 대기실로 돌려보냈다(C4). 이번 L4로 45초까지 기다린다.
- **가장 효과 큰 조치(코드 밖)**: 게임 폴더를 각 PC의 로컬 디스크(C:·D:)에 복사해서 실행한다. 네트워크 폴더에서 바로 실행하지 않는다. 한 PC에는 창 하나.

### 73.7 단계

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| R0 | 시작 경로 코드 조사, 맵 텍스처·메모리 측정(이 절) | ✅ |
| R1 | 확인(Q1~Q4)·로그 분석 | ✅ 73.5.1·73.5.2 |
| L7 | 측정 로그 `Dev/LoadTiming` — 시작 누름·방 씬 바뀜·씬 열림·첫 프레임·모두 도착 시각과 메모리, 첫 5초 가장 긴 프레임 | ✅ |
| L1~L2 | 텍스처 예산 도구·밉 스트리밍 | 하지 않음(Q1) |
| L3 | 로딩 우선순위 High(로드 중만, `PunSceneLoad.Load`·방 씬 변경 받음·`RoomSceneFollower` 틱, 끝나면 BelowNormal) | ✅ |
| L4~L5 | 시작 때 PrepareEndTime = 지금 + 3 + 45 + 15초(임시), 방장이 모두 맵에 온 것을 보면(최대 45초) 지금 + 15초로 당김(늘리지는 않음 — `MonsterArrival.ShouldShortenPrepare`), 괴물 도착 확인 13 → 45초까지 기다림, 로딩 화면 `UI/LoadingOverlay`(전체 화면 진행도 + 맵에서 "다른 참가자를 기다리는 중 (n/m)") + 시험 | ✅ |
| L6 | 방장 저속 안내: 대기실에서 방장 창이 15 fps 아래면 방장 본인에게 알림(60초 간격) | ✅ |
| P | Play Mode(대기실 → 진저브레드, 오프라인): 로딩 화면 표시, 우선순위 High → 끝나고 BelowNormal, 도착 1/1 → 준비 시간 15.0초로 당김, `[LoadTiming]` 기록, 예외 0. 여러 PC 시험은 사용자 대기 | 일부 ✅ |
| DOC | 결과(73.9)·README | ✅ |

### 73.8 참고

- 한 PC(RAM 16 GB·GTX 1060)에서 빌드 4개는 이 게임 규모로는 사양을 넘는다. L1~L3를 해도 4개 동시 실행은 빠듯하다. 실제 멀티 시험은 PC마다 하나씩 띄우는 것이 정확하다.

### 73.9 결과(2026-11-12)

- 구현:
  - L3 로딩 우선순위.
  - L4 모두 도착 뒤 준비 시간 + 괴물 도착 45초 대기.
  - L5 로딩 화면, L6 방장 저속 안내, L7 `[LoadTiming]`.
  - 문구 3개(`loadingMap`·`waitingPlayers`·`masterSlow`)는 EscapeTexts 에셋(한국어).
  - 텍스처는 그대로(Q1).
- 시험: EditMode `Request1113NetTests`·`Request1011Tests` 47/47(새 시험 `MapArrival_CountsPlayersAndOnlyShortensPrepare`). 컴파일 오류 0.
- Play Mode(에디터, 대기실 → 진저브레드, 오프라인):
  - 로딩 중 로딩 화면이 뜨고 우선순위 High, 맵이 열린 뒤 BelowNormal.
  - 모두 도착 1/1 → 준비 시간 15.0초.
  - 첫 실행(자산이 메모리에 없을 때) 씬 열림 +10.7초. 두 번째(자산이 메모리에 남음) +1.7초. 메모리 사용 664 → 2,977 MB.
  - 에디터 수치는 빌드와 다르다 — 빌드의 `[LoadTiming]` 로그로 비교한다.
- 다음 시험에서 부탁할 것:
  - ① 게임 폴더를 각 PC 로컬 디스크로 복사.
  - ② PC마다 창 하나.
  - ③ Player.log의 `[LoadTiming]`·`[MasterFrame]`·`Disconnect` 줄 확인.
  - ④ 빌드 버전(Player Settings → Version)을 올려 새로 빌드.

### 73.10 2차 시험(2026-11-12): 방장 GTX 1050 + 핫스팟, 클라이언트 3개는 RTX 3070 Ti 한 PC(모두 로컬 디스크)

| 누구 | 맵(사탕 숲) 열림 | 첫 프레임 | 그 뒤 |
| --- | --- | --- | --- |
| 방장(1050) | +1.0초 | +6.5초 | 괴물 도착 확인 0/1 → +57.4초에 모두 대기실로 |
| 클라이언트 3개(3070 Ti) | +9.4초 | **+63.7초**(셋 모두 같음) | 곧바로 대기실로 |

- 로컬 디스크로 옮기자 코드 읽기가 30초 → 0.17초가 되었다(73.5.2의 네트워크 폴더 문제는 해결).
- 클라이언트 창 3개가 맵을 연 뒤 **첫 프레임에서 54초 동안 멈춤**("응답 없음", 로딩 화면 100%). 그동안 LoadedScene을 알리지 못해 방장은 "괴물이 오지 않음"(0/1)으로 보고 모두 대기실로 돌려보냈다.
- 셋이 똑같이 +63.7초에 풀렸다. 이 시각은 이번에 바꾼 준비 끝 시각(시작 + 3 + 45 + 15 = 63초)과 1초 안으로 맞는다. 예전 준비 끝 시각은 시작 + 18초 — 처음 요청의 "씬 이동이 느림"도 같은 멈춤일 가능성이 크다.
- 확인한 것(에디터): 클라이언트가 받는 방 속성 처리 비용은 1 ms 미만(AI 경로·탈출 상태), PUN 콜백 대상 18개, 맵의 PhotonView 2개. 방장으로 같은 상황(준비 40초 남김 + 맵 다시 불러오기)을 만들면 멈추지 않는다 → **클라이언트에서만** 생긴다. 에디터 한 대로는 재현할 수 없다.
- 조치:
  1. 준비 끝 시각을 예전 값(시작 + 3 + 15초)으로 되돌림. 피해를 54초 → 예전 수준으로 줄인다.
  2. `Dev/StallWatch` 추가: 메인 스레드가 3초 넘게 프레임을 못 끝내면 다른 스레드가 `[Stall]` 로그를 남긴다 — 멈춘 단계(FixedUpdate·Update·PreLateUpdate 등), 멈춘 동안 받은 Photon 이벤트 수(코드별)·마지막 이벤트·메시지 큐 상태. 에디터에서 4.5초 멈춤으로 시험해 로그 확인.
  3. 괴물 도착 확인 45초 대기·로딩 화면·로딩 우선순위·`[LoadTiming]`은 그대로.
- 다음: 새 빌드로 같은 시험 → 클라이언트 로그의 `[Stall]` 두 줄(멈춘 단계·이벤트 수)로 원인을 정하고 고친다.

### 73.11 3차 시험과 원인 확정(2026-11-12)

받은 클라이언트 로그(새 `[Stall]` 감시):
- 클라이언트 3개 모두 `stuck in EarlyUpdate`, `Photon events during the stall: none`, 멈춤 50.6·50.6·50.9초. 그 뒤 `DisconnectByServerTimeout`으로 LobbyScene. 방장은 정상(맵 열림 2.8초, 첫 프레임 5.1초)이었고, 괴물 도착 0/1로 45초 뒤 대기실로 돌아감.
- 네트워크 메시지 처리는 원인이 아니다. 맵이 열린 직후 스크립트 시작(`Start`) 중 하나가 오래 걸렸다.

에디터에서 같은 감시(단계 표시 추가)로 찾음:
- `EscapeManager.Start`의 `DestructionNet` 추가 한 줄이 **13.8초**. 다른 단계는 모두 0.0~0.7초였다.
- `DestructionNet.Awake` → `DestructionRulesSO.Current`(Resources.Load) → 규칙 에셋이 **조각 모델 38개(모든 맵의 건물, 개당 6~45 MB)를 직접 가리킴** → 의존 자산 474개·**876 MB**(텍스처 565 MB·모델 218 MB)를 맵을 열 때마다 화면을 멈춘 채 한꺼번에 읽었다.
- 방장 PC는 창 하나라 빨리 끝났다. 3070 Ti PC는 창 3개가 같은 디스크(F:)에서 동시에 2.6 GB를 읽어 셋이 같은 시간(약 50초) 멈췄다. 그동안 서버 응답이 끊겨 연결이 끊겼다. 첫 시험(1050 한 대에 4개, 네트워크 폴더)의 멈춤·끊김, 처음 요청의 "씬 이동이 느림"도 같은 원인이다.

고침:

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| F1 | `FracturedModelSO`(조각 모델 하나를 가리키는 작은 에셋) 38개 — `Resources/Escape/Fractured/<원본 이름>.asset` | ✅ |
| F2 | `DestructionRulesSO`는 모델 대신 이름 목록(`fracturedNames`)만 — 규칙 에셋 의존 자산 876 MB → **1.7 MB**(금 간 데칼 재질만) | ✅ |
| F3 | `DestructibleCatalog`는 이름으로 짝(건물 판정 동일). `DestructionPresenter`는 건물이 처음 맞을 때 그 건물 조각 모델만 비동기로 읽기 시작(`FracturedModels.Request`), 무너질 때 아직이면 최대 3초 기다리고 없으면 먼지·조각 연출로 대신 | ✅ |
| F4 | `DestructionRulesSetup.Refresh`가 작은 에셋과 이름 목록을 만든다(다시 실행해도 같은 결과) | ✅ |
| F5 | 시험: `Request1108Tests`(규칙 에셋이 조각 모델 FBX를 직접 가리키지 않음·이름마다 작은 에셋과 모델 있음·맵 4개 건물 판정 그대로) + `Request1113NetTests` 21/21 | ✅ |
| F6 | Play Mode(진저브레드, 오프라인): 맵 시작 멈춤 13.8초 → `[Stall]` 없음. 건물 첫 타격 → 2초 안에 그 건물 조각 모델만 읽힘 → 4번째 타격에 조각 모델로 무너짐, 경고·오류 0 | ✅ |
| F7 | 멈춤 감시 보강: 단계 표시(`StallWatch.Mark` — 맵 시작 각 단계·`[LoadTiming]`·음성 채팅 마이크 놓기), 실행 옵션 `-novoice`(음성 채팅 끄기, 시험용) | ✅ |
| P | 4차 시험(v020, 1050 방장 + 3070 Ti 창 3개, 6판 — 빵집·놀이공원·사탕 숲 2·공장·진저브레드): 모든 판에서 `[Stall]` 없음, 맵 열림 → 첫 프레임 0.0~0.1초, 연결 끊김 없음, 괴물 도착 1/1·모두 도착 4/4. 방장 맵 로드 0.4~6.4초, 3070 Ti 한 PC 3창은 0.4~47.7초(진저브레드가 가장 김 — 창 3개가 같은 디스크로 맵을 읽음). 판은 괴물 창이 방을 나가서 끝남(사용자 조작) | ✅ |
| F8 | `[NetJump]` 오탐 제거: 대기실에 새로 들어온 캐릭터의 첫 위치 패킷(생성 자리 → 실제 자리, 80 m대)은 2초 동안 세지 않는다 | ✅ |

---

## 74. 2026-11-13 요청 — 플레이 피드백 20건 + 질문 2건(계획)

> 요청: 물풍선·섬광탄 포물선 제거 / 재료 꽂았을 때 빛기둥 제거 / 스파이 로켓에 다른 재료가 끼워짐 / 괴물도 필요한 재료 알기 / 마우스 감도 설정 / 인원이 다 왔을 때 준비 시간 시작 / 초록 룬 자리에 분홍 룬 / 마녀 타임 설정 삭제(10분 고정) / 공구상자 그림·이름 없음 / 수리키트·공구상자 모델 구분 / 사탕 숲 상자가 수풀에 가림 / 사이렌 함정 건물당 1개·발동 위치 표시 / 뿅망치 드는 자세 / 헬리콥터 모자 등 Blender 모델 적용 확인 / 괴물 1인칭 촉수 숨김 / AI 춤 확률 / 나간 사람의 AI가 남음 / 무너진 건물 조각이 서서히 사라지게 / 안 쓰는 씬 삭제 + 질문 2건.
> 이 절은 계획이다(코드·에셋을 바꾸지 않았다). 번호는 요청 순서대로 P1~P20으로 다시 붙였다.

### 74.0 요약

| # | 요청 | 원인·현재 코드 | 방법 | Blender |
| --- | --- | --- | --- | --- |
| P1 | 물풍선·섬광탄 포물선 제거 | 점선 미리보기는 §71에서 이미 뺐다(v020). 남은 것은 옛 방식 연출 `ToolShotFx.ThrowBalloon/ThrowCanister`(포물선으로 날아가는 가짜 물체)인데 지금 투척 경로에서는 불리지 않는다 | Play Mode로 다시 확인 + 안 쓰는 옛 포물선 코드 정리(Q1) | — |
| P2 | 재료 꽂았을 때 빛기둥 제거 | `QuadrantBuilding.Refresh`가 수리되면 `ESC_Glow`를 켠다 | 켜지 않게(지붕 표시 `RoofMarker`는 유지) | — |
| P3 | 스파이 로켓에 다른 재료가 끼워짐 | 사탕 숲·진저브레드 레시피의 로켓 칸 2개가 **4색 모두** 받는다(`accepts` 4개). 로켓에는 첫 번째 색 모양만 보인다 | 판 시작 때 칸마다 재료 1개로 확정(서로 다른 색, 쿠키 건물이 안 쓰는 색 우선) | — |
| P4 | 괴물도 필요한 재료 알기 | `EscapeHud.RefreshRequirements`가 괴물에게는 "?"만 보인다 | 괴물에게도 건물 재료 그림·이름·진행도(스파이 로켓 재료는 제외) | — |
| P5 | 마우스 감도 설정 | 감도가 코드 상수(`Camera_Ctrl` 5.0/2.4, `MonsterFirstPersonCamera` 3/2) | `PlayerInput`에 배율 + 설정 창 "조작" 탭에 슬라이더(PlayerPrefs) | — |
| P6 | 모두 맵에 온 뒤 준비 시간 | §73.10에서 멈춤 원인을 찾기 전에 준비 끝 시각을 "시작 + 18초"로 되돌려 둠. 멈춤 원인(§73.11)은 고쳤다 | 시작 때 넉넉한 임시 시각 → 모두 도착하면 "지금 + 15초"(이미 만든 `StartPrepareWhenEveryoneArrives`) + 기다리는 동안 카운트다운 숨김 | — |
| P7 | 초록 룬 자리에 분홍 룬 | `ITEM_Rune_Green.fbx`의 재질이 `ME_Rune_Pink`(분홍) 그대로 | 초록 재질 `ME_Rune_Green`을 만들어 모델 재질 연결 교체. 옛 분홍 에셋 정리(Q7) | — |
| P8 | 마녀 타임 설정 삭제·10분 고정 | 방 만들기·방 설정에 마녀 타이머 칸, `NetKeys.TimeAttackDuration` | 상수 `WitchTimerMinutes = 10`, 칸 숨김, 방 속성은 쓰지 않음 | — |
| P9 | 공구상자 그림·이름 없음 | 스파이 화면에서 `IsUnknownToLocal`이 공구상자를 "모르는 재료"로 처리(회색 칸 + "?") | 스파이 공구상자(`recipe.SpyToolbox`)는 아는 물건으로 | — |
| P10 | 수리키트·공구상자 모델이 같음 | `RepairKit`의 모델이 `ITEM_Toolbox.fbx` | Blender로 수리키트 모델 새로(사진 승인 뒤 적용) | ✅ |
| P11 | 사탕 숲 상자가 수풀에 가림 | 상자 자리(`chestAnchors`)와 수풀 소품 겹침 | 겹친 자리 찾기 → 옮길 배치도 → 승인 뒤 적용 | — |
| P12 | 사이렌 함정 건물당 1개·발동 위치 표시 | `PlaceBomb`은 건물 둘레면 몇 개든 놓임. 발동 표시는 5초짜리 `AlarmBeacon` | 건물당 1개·재료가 꽂힌 건물엔 불가, 발동한 철창은 풀릴 때까지 벽 너머로 보이는 빛기둥 | — |
| P13 | 뿅망치 드는 자세 | 두 손 아이템 공통 자세(쿠키 들기 = 머리 위)를 써서 망치가 머리를 뚫는다 | Blender로 "망치 들기" 자세 클립 + 손잡이를 두 손에 맞춤 | ✅ |
| P14 | 헬리콥터 모자 등 모델 적용 확인 | 손에 든 모델은 Blender 모델이 맞다. **쓴 모습**(`HatFlight.BuildHat`)과 **놓인 사이렌 함정**(`NoiseBombView`)이 기본 도형으로 그려진다 | 두 곳을 Blender 모델로 교체, 7종 전부 점검표 | (프로펠러 분리가 필요하면 ✅) |
| P15 | 괴물 1인칭 촉수 숨김 | `MonsterFirstPersonLimbs`가 팔·촉수를 늘 그린다 | 촉수는 잡기·돌진·스킬 동안만(팔은 Q15) | — |
| P16 | AI 춤 확률 | `DecoyRules.DanceChance = 0.03` 따로 굴림 | 춤을 배회·쉬기·방문·숨기와 같은 급으로(Q16) | — |
| P17 | 나간 사람의 AI가 남음 | `EscapeAuthority.OnPlayerLeft`에 `RemoveDecoysOf`가 없다(잡혔을 때만 지움) | 나갈 때도 지움 | — |
| P18 | 무너진 조각이 서서히 사라지게 | `DestructionPresenter.Collapse` 끝에서 조각이 땅속으로 가라앉음(`SinkDepth 2.5`) | 가라앉지 않고 투명해지며 사라짐 | — |
| P19 | 안 쓰는 씬 삭제 | `Assets/Scenes/Maps/Test/`의 Test_ 씬 5개 중 4개가 빌드에서 꺼져 있음 | 4개를 백업 폴더로 옮김(확인 뒤) | — |
| P20 | (참고) 맵 목록 | `GameSettings.gameMapScenes`에 `Test_HauntedBakery` 포함 — 유지(요청대로) | 변경 없음 | — |

### 74.1 P1 물풍선·섬광탄 포물선

- 점선 궤적·조준점: §71 B1에서 `ToolUser.UpdateThrowPreview`를 지웠고, 수색 폭탄도 B3에서 지웠다. v020 빌드에 들어 있다.
- 지금 투척은 `ProjectileSystem`이 실제 물리 궤적으로 날린다. 끝나면 `ToolHit`에 투사체 번호(`d[7]`)가 실려 와 아래 옛 연출을 건너뛴다.

```csharp
// ToolHitReceiver.Handle — 옛 방식(던질 때 대상을 정하던 시절)의 포물선 연출. 지금은 d[7](투사체 번호)가 늘 있어 오지 않는다.
if (balloon && user != null) { ToolShotFx.ThrowBalloon(...); return; }
if (item.Tool.Kind == ToolKind.Flashbang && user != null) { ToolShotFx.ThrowCanister(...); return; }
```

- 할 일:
  - Play Mode에서 물풍선·섬광탄·수색 폭탄을 던지며 선·가짜 물체가 하나도 없는지 다시 확인.
  - 위 두 갈래와 `ToolShotFx.ThrowBalloon/ThrowCanister`, `ToolAim.ArcPoint/ApexHeight/FlightSeconds`, `BalloonAimPreview.Show/ShowArea/ShowPath`, `Projectile/ThrowPreview.cs`를 지운다. 쓰는 곳이 없는지 grep으로 확인한 뒤 지운다.
  - `BalloonAimPreview`는 녹음기 고리(`ShowRingOnly`)·사이렌 자리(`ShowSpot`)에 쓰이므로 남긴다.
- **Q1**: 혹시 "포물선"이 날아가는 **궤적 자체**(직선으로 날아가게)를 뜻하신 건지? 미리보기 선을 뜻하신 거라면 이미 반영된 상태다.

### 74.2 P2 재료 꽂았을 때 빛기둥

```csharp
// QuadrantBuilding.Refresh (지금)
if (glow != null && glow.activeSelf != b.Repaired) glow.SetActive(b.Repaired);
// → 바꿈: ESC_Glow는 켜지 않는다(지붕 표시가 가동 여부를 보여 준다, §69 D3)
if (glow != null && glow.activeSelf) glow.SetActive(false);
```

- 지붕 위 재료 아이콘·기둥(`RoofMarker`, 가동되면 `#done` 모양)은 그대로 둔다.
- 탈출구가 열렸을 때의 초록 빛기둥(§37)은 이 변경과 무관하다.

### 74.3 P3 스파이 로켓 칸 재료 확정

- 지금: `EscapeAuthority.Initialize`가 레시피의 `accepts` 전체를 칸에 넣는다. 사탕 숲·진저브레드는 두 칸 모두 4색을 받는다. 그래서 로켓에 빨간 모양이 보여도 파란 것이 들어간다. 같은 색 2개로도 두 칸이 찬다.

```csharp
// Initialize (바꿈) — 칸마다 재료 하나로 확정. 이미 고른 색·쿠키 건물이 쓰는 색은 뒤로 미룬다.
var taken = new HashSet<string>();
foreach (EscapeRecipeSO.RocketSlot r in recipe.RocketSlots)
{
    List<string> options = /* r.accepts의 ItemId */;
    if (options.Count == 0) continue;
    string pick = EscapeRules.PickRocketMaterial(options, taken, activeIds, rng.Next()); // 순수 계산(시험)
    taken.Add(pick);
    s.RocketSlots.Add(new EscapeState.Slot { Accepts = new[] { pick }, ItemIndex = -1, Anchor = s.RocketSlots.Count });
    if (!activeIds.Contains(pick) && spies > 0) spyExtras.Add(catalog.Find(pick));
}
```

- `PickRocketMaterial` 우선순위: ① 아직 안 고른 것 중 쿠키 건물이 안 쓰는 색 → ② 아직 안 고른 것 → ③ 아무거나.
- 로켓 모양(`SpyRocket.Refresh`의 `Accepts[0]`), HUD(`AddRocketEntries`), 안전장치(`RestoreMissingMaterials`의 `slot.Accepts[0]`)는 그대로 맞는다.
- 초콜릿 공장·놀이공원·빵집은 이미 칸마다 1개라 변화 없다.
- 시험: 칸마다 `Accepts.Length == 1`, 두 칸이 서로 다른 재료, 다른 색은 `RocketInsert` 거절.

### 74.4 P4 괴물도 필요한 재료 알기

```csharp
// EscapeHud.RefreshRequirements (바꿈)
bool seesMaterials = !RoomState.IsLocalSpy(); // 괴물도 본다(스파이만 모름). 스파이 로켓 재료는 스파이 화면에만(AddRocketEntries)
```

- 괴물 화면 오른쪽 목록: 활성 건물마다 재료 그림·이름·진행도 %(쿠키와 같은 줄).
- **Q4**: 건물 겉모습(룬 색 건물 `ShowVariant`)도 괴물에게 보이게 할까? 지금은 쿠키에게만 색 건물, 괴물·스파이는 기본 건물이다. 지붕 아이콘은 이미 괴물에게 보인다. 권장: 목록만.

### 74.5 P5 마우스 감도

```csharp
// Core/PlayerInput.cs
public const string SensitivityKey = "MouseSensitivity";
public const float MinSensitivity = 0.2f, MaxSensitivity = 3f, DefaultSensitivity = 1f;
private static float sensitivity = -1f;
public static float MouseSensitivity
{
    get { if (sensitivity < 0f) sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity), MinSensitivity, MaxSensitivity); return sensitivity; }
    set { sensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity); PlayerPrefs.SetFloat(SensitivityKey, sensitivity); }
}
public static Vector2 CameraRotateDelta => IsMenuOpen ? Vector2.zero
    : new Vector2(Input.GetAxis(Bindings.MouseXAxis), Input.GetAxis(Bindings.MouseYAxis)) * MouseSensitivity + EditorLook;
```

- 쿠키(`Camera_Ctrl`)·괴물(`MonsterFirstPersonCamera`) 모두 `LookDelta`를 쓰므로 한 곳에서 적용된다.
- 설정 창: `SettingsMenu` 프리팹(에디터 도구 `SettingsMenuInstaller`가 만든다)의 조작키 탭에 "마우스 감도" 줄을 추가한다 — 슬라이더 + 숫자(0.2~3.0, 기본 1.0). 새 스크립트 `UI/MouseSensitivityRow.cs`. 문구는 프리팹(한국어).
- "설정 초기화" 때 감도도 1.0으로.
- 시험: 범위 고정·저장·초기화, 배율이 `CameraRotateDelta`에 곱해지는지.

### 74.6 P6 모두 맵에 온 뒤 준비 시간

- 지금(§73.10 되돌림): 시작 누를 때 `PrepareEndTime = 지금 + 3 + 15`. 늦게 온 사람은 맵에 오자마자 판이 시작된다.
- 멈춤 원인(§73.11)을 고쳤으므로 원래 계획(§73 L4)대로 한다.

```csharp
// GameStartAuthority.TryStart (바꿈) — 임시로 넉넉히
{ NetKeys.PrepareEndTime, PhotonNetwork.Time + settings.SceneLoadGrace + RoomLifecycleWatcher.MaxArrivalWait + settings.PrepareSeconds },

// RoomLifecycleWatcher.StartPrepareWhenEveryoneArrives (이미 있음) — 모두 도착(또는 45초 지남)이면 지금 + PrepareSeconds로 당김
if (MonsterArrival.ShouldShortenPrepare(prepareEnd, PhotonNetwork.Time, prepare))
    AuthorityProps.SetRoom(new Hashtable { { NetKeys.PrepareEndTime, PhotonNetwork.Time + prepare } });
```

- 기다리는 동안 화면: 위쪽 "다른 참가자를 기다리는 중 (n/4)"(이미 있음). 준비 카운트다운(`PhaseCountdownDisplay`)은 기다리는 동안 숨긴다 — 63초부터 세는 숫자가 보이지 않게.

```csharp
// PhaseCountdownDisplay.Update (추가)
if (phase == CountdownPhase.Prepare && LoadingOverlay.Waiting) { Hide(); return; }
```

- 술래방 문(`MonsterRoomDoor`)·AI(`DecoyBrain` 준비 상태)는 `GamePhase.Prepare` 동안 그대로다. 변경 없음.
- 시험: 순수 계산(당기기만·늘리지 않음)은 이미 있음. 두 대 시험에서 늦게 온 쪽도 15초를 받는지 `[LoadTiming] players in the map 4/4` 뒤 남은 시간으로 확인.

### 74.7 P7 초록 룬이 분홍으로 보임

- 확인: `ITEM_Rune_Green.fbx`의 재질 3개 중 룬 부분이 `ME_Rune_Pink`(1.0, 0.35, 0.8). §69에서 아이템 이름·아이콘은 초록으로 바꿨지만 모델 재질 연결이 분홍 그대로다. 상자 위·손·재료 꽂는 곳 모두 이 모델을 쓴다.
- 방법(에디터 도구 `Editor/Escape/RuneGreenFix.cs`, 다시 실행해도 같은 결과):
  - `ME_Rune_Green.mat` 생성(다른 룬 재질과 같은 셰이더·발광, 색만 초록).
  - `ModelImporter.AddRemap`으로 `ITEM_Rune_Green.fbx`의 `ME_Rune_Pink` → `ME_Rune_Green`.
- 건물 겉모습 `Var_Rune_Green`은 이미 초록 텍스처(`M_GIN_RUNE_Green_Exterior`)다. 메시 이름만 `GIN_RUNE_Pink_*`(이름일 뿐 겉모습은 초록).
- **Q7**: 안 쓰는 옛 분홍 에셋(`ITEM_Rune_Pink.fbx`, `Icon_Rune_Pink.png`, `ME_Rune_Pink.mat`, `GIN_RUNE_Pink/` 폴더의 원본 FBX·텍스처)을 백업 폴더로 옮길까? `GIN_RUNE_Pink_Floorless` 등 생성 메시는 초록 건물이 쓰고 있어 남긴다. 권장: 참조가 0인 것만 `_CleanupBackup/2026-11-13/`로.

### 74.8 P8 마녀 타임 10분 고정

```csharp
// Core/GameRules.cs(새) 또는 RoomState
public const int WitchTimerMinutes = 10;
// RoomState (바꿈)
public static int TimeAttackSeconds() => GameRules.WitchTimerMinutes * 60; // 방 속성 TimeAttackDuration은 더 읽지 않는다
```

- 방 만들기(`LobbyController` 273~280행): `witchTimerField`를 읽지 않고, `NetKeys.TimeAttackDuration`을 쓰지 않는다. 칸 오브젝트는 `SetActive(false)`.
- 방 설정(`RoomSettingsMenu` 42·59행): 마녀 타이머 칸 숨김. `RoomSettingsAuthority.Request/TryApply`의 `witchMinutes` 인자는 지운다. 이벤트 내용은 `[players, spies, 0, regionIndex]`로 길이를 유지한다(옛 형식과 호환).
- `GameSettingsSO`의 min/max/defaultTimeAttackMinutes, `RoomSettingField.Kind.WitchTimerMinutes`, `RegionMove`의 값 옮기기는 지운다.
- 대기실·방 목록에 마녀 시간 표시가 있으면 함께 정리(구현 때 grep).
- 오프라인 시험 도구(`OfflineModeBootstrap.witchTimeSeconds`)는 개발용이라 남긴다(오프라인에서만 덮어씀).
- 시험: 기존 방 설정 시험 수정 + `TimeAttackSeconds() == 600`.

### 74.9 P9 공구상자 그림·이름

```csharp
// EscapeHud.IsUnknownToLocal (지금) — 스파이는 건물 재료를 모른다. 수리키트·로켓 재료만 예외
RoomState.IsLocalSpy() && item.Category == ItemCategory.Material && item != manager.Catalog.RepairKit && !RocketAccepts(...)
// → 예외 추가: 스파이에게 주는 공구상자(레시피 spyToolbox)
&& item != manager.Recipe.SpyToolbox
```

- 공구상자(`Toolbox`)는 분류가 재료(Material)라, 스파이 화면에서는 회색 칸 + "?"로 나왔다. 에셋의 아이콘(`Icon_Toolbox`)·이름("공구상자")은 정상이다.
- 놀이공원처럼 공구상자가 **건물 재료이기도 한** 맵에서는 스파이가 그 재료를 알게 된다(스파이도 받는 물건이라 어쩔 수 없음).
- 쿠키 화면에서도 안 보였다면 다른 원인이다 — 구현 때 쿠키·스파이 둘 다 Play Mode로 확인한다.

### 74.10 P10 수리키트 모델(Blender)

- 지금: `RepairKit.modelPrefab = ITEM_Toolbox.fbx`(공구상자와 같은 모델, 0.73 × 0.57 × 0.36 m).
- Blender MCP로 수리키트 새 모델: 한 손 아이템이라 작게(약 0.3 m). 안: 빨간 십자·렌치 그림이 있는 작은 천 가방/상자. 공구상자(금속 상자)와 실루엣이 다르게.
- 순서: 모델 → 사진 → **승인** → `ITEM_RepairKit.fbx` 내보내기(100 MB 미만) → `RepairKit.modelPrefab` 교체 → 아이콘은 기존 `Icon_RepairKit` 유지(모양이 많이 다르면 새로 찍음).

### 74.11 P11 사탕 숲 상자가 수풀에 가림

- 방법:
  1. 에디터 스크립트로 `EscapeManager.chestAnchors` 각 자리에서 반경 1.5 m 안의 수풀 렌더러(이름 `CF_Bush*` 등)·경계 상자 겹침을 찾는다.
  2. 겹친 자리마다 옮길 후보(가까운 빈 바닥, NavMesh 위, 다른 상자와 6 m 이상)를 계산한다.
  3. **배치도 그림(전·후)을 보여 드리고 승인받은 뒤** 씬에 적용한다(규칙).
- 다른 맵 3개도 같은 검사를 돌려 결과만 보고한다(옮기는 것은 요청하신 사탕 숲만).
- **Q11**: 상자를 옮기는 대신 가리는 수풀을 치우는 쪽이 나은 자리도 있을 수 있다 — 배치도에서 자리별로 제안하겠다.

### 74.12 P12 사이렌 함정

현재:
- `PlaceBomb`: 재료 건물 둘레(`BombBuildingRadius`)면 놓인다. 한 건물에 여러 개 가능. 재료가 꽂혀 있어도 놓인다.
- 발동(`DetonateBombsAt`): 수리 시작 때 철창. 괴물 화면에는 `AlarmBeacon` 5초.

바꿈:

```csharp
// EscapeState.Bomb (상태 버전 +1)
public int Site;   // 놓은 재료 건물 번호(-1 = 옛 상태)

// EscapeAuthority.PlaceBomb
int site = manager.NearestMaterialBuilding(pos, BombBuildingRadius);       // 없으면 -1
if (site < 0) return false;
EscapeState.Building b = State.Buildings[site];
if (b.ItemIndex >= 0 || b.Repaired) return RejectBomb(actor, BombReject.MaterialInstalled); // 재료가 꽂힌 건물엔 불가
foreach (EscapeState.Bomb other in State.Bombs)
    if (!other.Spent && other.Site == site) return RejectBomb(actor, BombReject.AlreadyThere); // 건물당 1개(철창 선 것 포함)
State.Bombs.Add(new EscapeState.Bomb { ..., Site = site, Building = -1 });
```

- 스파이가 재료를 빼면(`Dismantle`) `ItemIndex = -1`이 되어 다시 놓을 수 있다 — 상태만 보므로 따로 처리할 것이 없다.
- 거절 이유는 괴물에게 알림(`EscapeNotice` → 문구 2개: "이 건물에는 이미 함정이 있어요" / "재료가 꽂힌 건물에는 놓을 수 없어요"). 놓기 전 미리보기 고리(`NoiseBombPresenter.placePreview`)도 같은 조건으로 빨강/초록.
- 발동 위치 표시: 철창이 서 있는 동안(`bomb.Caged`) 괴물 화면에 그 건물 위 빨간 빛기둥. 탈출구 빛기둥과 같은 셰이더(`TagOfChaos/Beacon`, 벽 너머로 보임). 철창이 부서지면(Spent) 사라진다.

```csharp
// SirenTrapPresenter.Sync (추가) — 괴물 본인 화면만
foreach (EscapeState.Bomb b in s.Bombs)
    if (b.Caged && RoomState.IsLocalMonster()) beacons.Show(b.Id, manager.BuildingRepairPoint(b.Building), CageBeaconColor);
beacons.HideExcept(/* 지금 선 철창 */);
```

- 5초짜리 `AlarmBeacon`은 지운다(위 표시로 대체). 사이렌 소리·화면 가장자리 표시는 유지.
- **Q12**: 발동 표시는 괴물 **모두**에게(괴물 2명일 때)? 지금 알림은 모든 괴물에게 간다. 권장: 모든 괴물.
- 시험: 건물당 1개, 꽂힌 건물 거절, 뺀 뒤 가능, 총 개수 제한(`BombMaxCharges = 3`) 유지.

### 74.13 P13 뿅망치 드는 자세(Blender)

- 지금 `HeldItemPresenter`: 두 손 아이템은 쿠키를 들 때와 같은 상체 자세(Carry 레이어, 두 손이 머리 위)를 쓰고, 망치는 두 손 가운데에서 가슴을 축으로 세운다. 3배 크기라 머리를 뚫는다.
- 바꿈:
  - Blender: 쿠키 뼈대(4종 공용 Humanoid)에 **"HammerHold"** 상체 자세 클립 — 두 손으로 손잡이를 쥐고 오른쪽 어깨에 걸친 자세(머리 옆·뒤로 망치 머리). 휘두르기(`Swing`)와 자연스럽게 이어지게 시작 자세를 맞춘다. 사진 승인 뒤 내보내기.
  - Unity: Animator 상체 레이어에 `HammerHold` 상태(파라미터 `HoldKind`), `PlayerAnimationDriver.SetCarry(CarryReason.TwoHandedItem)`에서 망치면 이 자세로.
  - `HeldItemPresenter`: 망치는 **손잡이 아래쪽 두 점**(오른손·왼손)을 손뼈에 맞춘다 — 오른손 위치에 손잡이 끝, 방향은 오른손 → 왼손.

```csharp
// HeldItemPresenter.LateUpdate (망치) — 가슴 축 대신 두 손을 잇는 선에 손잡이를 놓는다
Vector3 r = rightHand.position, l = leftHand.position;
Quaternion rot = Quaternion.LookRotation((l - r).normalized, transform.up) * HammerGripRotation;
socket.SetPositionAndRotation(r + rot * HammerGripOffset, rot);
```

- 확인: 4종 캐릭터 모두 머리·몸을 뚫지 않는지 사진(앞·옆).

### 74.14 P14 Blender 아이템 모델 7종 적용 점검

| 아이템 | 손에 든 모델 | 쓰는 중/놓인 모습 | 상태 |
| --- | --- | --- | --- |
| 헬리콥터 모자 | `ITEM_HeliHat.fbx` ✅ | `HatFlight.BuildHat`가 **구·막대 도형**으로 그림 | ❌ 고칠 것 |
| 사이렌 함정 | `ITEM_NoiseBomb.fbx` ✅ | `NoiseBombView`가 **구 도형**으로 그림 | ❌ 고칠 것 |
| 인라인 스케이트 | `ITEM_Skates.fbx` ✅ | `SkateVisual`(발) — §69에서 Blender 발 스케이트. 도형 fallback 2곳 남음 | 확인 |
| 호박 마차 | `ITEM_Pumpkin.fbx` ✅ | 마차 모델(§68.7) | 확인 |
| 접착 녹음기 | `ITEM_Recorder.fbx` ✅ | AI에 붙은 모습 | 확인 |
| 해체 도구 | `ITEM_Dismantle.fbx` ✅ | — | 확인 |
| 수색 폭탄 | `ITEM_SearchBomb.fbx` ✅ | 투사체 `PROJ_SearchBomb.fbx` ✅ | ✅ |

```csharp
// HatFlight.BuildHat (바꿈) — 아이템 모델을 머리에 씌우고, 이름이 Propeller/Blade로 시작하는 노드를 돌린다
ItemSO def = EscapeCatalogSO.Current.Find("HeliHat");
GameObject model = EscapeVisuals.CreateItemModel(def, hat);          // 지금 손에 드는 것과 같은 모델
propeller = EscapeCue.FindDeep(model.transform, "Propeller") ?? model.transform;
```

- 모자 모델에 프로펠러가 따로 떨어진 노드가 없으면 Blender에서 `Propeller` 노드로 나눠 다시 내보낸다(모양은 그대로).
- 놓인 사이렌 함정도 `ITEM_NoiseBomb` 모델 + 깜빡이는 빨간 불(기존 불빛 유지).
- 나머지 4종은 Play Mode에서 사진으로 확인하고, 다른 곳이 나오면 같은 방식으로 고친다.

### 74.15 P15 괴물 1인칭 촉수

- 지금: `MonsterViewSwitcher`가 1인칭일 때 `MonsterFirstPersonLimbs`(팔 + 촉수 한 메시)를 늘 켠다.
- 바꿈: 메시를 **팔 / 촉수 둘로** 만든다(`IsLimbBone`을 `IsArmBone`·`IsTentacleBone`으로 나눔). 촉수 렌더러는 동작 중에만 켠다.

```csharp
// MonsterViewSwitcher (추가)
bool acting = monster.IsGrabKilling || monster.CurrentMoveState == MonsterMoveState.TentacleDashWindup
           || monster.CurrentMoveState == MonsterMoveState.TentacleDash || Time.time < actionShownUntil; // 스킬(수색 폭탄·함정) 0.8초
foreach (SkinnedMeshRenderer t in tentacleRenderers) if (t.gameObject.activeSelf != (firstPerson && acting)) t.gameObject.SetActive(firstPerson && acting);
```

- 수색 폭탄 던지기·사이렌 함정 놓기 때 `MonsterViewSwitcher.ShowAction(0.8f)`를 부른다.
- **Q15**: 팔(발톱 손)도 평소에 숨길까, 팔은 늘 보이게 둘까? 요청은 "촉수"라서 권장은 팔 유지·촉수만 숨김.

### 74.16 P16 AI 춤 확률

```csharp
// DecoyRules (지금) — 행동을 고르기 전에 3 %로 따로 굴림
public const float DanceChance = 0.03f;
// → 바꿈: 춤을 다른 행동과 같은 급으로. 춤 몫 = 다른 행동 몫의 평균(성격마다 다름) → 대략 5번에 1번
public static Activity PickActivity(Personality p, double roll, bool prepare, bool hasBuildings, bool hasHideSpots, bool canDance)
{
    int visit = ..., hide = ...;
    int kinds = 2 + (visit > 0 ? 1 : 0) + (hide > 0 ? 1 : 0);
    int dance = canDance ? Mathf.Max(1, (p.Wander + p.Rest + visit + hide) / kinds) : 0;
    int total = p.Wander + p.Rest + visit + hide + dance;
    ...
    if ((pick -= dance) < 0) return Activity.Dance;
}
```

- `canDance` = 방금 춤추지 않았고 춤 목록이 있음(연달아 춤추지 않게 — 지금 규칙 유지). 준비 시간에도 춤출 수 있음(지금과 같음).
- **Q16**: "동일하게"를 위처럼 **다른 행동과 같은 비중(약 20 %)**으로 이해했다. 맞는지?
- 시험: 굴림 분포(각 행동이 고르게 나오는지), 연속 춤 없음.

### 74.17 P17 나간 사람의 AI

```csharp
// EscapeAuthority.OnPlayerLeft (바꿈)
bool changed = DropAll(player.ActorNumber, pos);
changed |= ClearPersonal(player.ActorNumber);
changed |= RemoveDecoysOf(player.ActorNumber); // 잡혔을 때(OnPlayerBroken)와 같게 — 네트워크 끊김·강제 종료·나가기 모두 이 경로
```

- `EscapeManager.OnPlayerLeftRoom` → 방장만 부른다. 방장이 나간 경우: PUN이 방장을 바꾼 뒤 이 콜백을 부르므로 새 방장이 처리한다. 단 §72 E4의 0.5초 유예 중이면 `authority.State`가 아직 옛 것일 수 있다 → 유예가 끝날 때(`FinishAdopt`) "방에 없는 사람의 AI"를 한 번 더 정리한다.

```csharp
// EscapeManager.FinishAdopt (추가)
authority.RemoveDecoysOfAbsentPlayers(); // 방 안에 없는 주인의 AI를 지운다(방장이 나가며 못 한 처리)
```

- 괴물이 나간 경우는 AI와 무관(괴물은 AI가 없음).
- 시험: 순수 계산 `DecoysToRemove(state, presentActors)`.

### 74.18 P18 무너진 건물 조각이 서서히 사라지게

```csharp
// DestructionPresenter.Collapse 끝 (지금) — 조각을 SinkDepth(2.5 m)만큼 땅속으로 내린 뒤 지움
// → 바꿈: 제자리에서 FadeSeconds(1.5초) 동안 투명해진 뒤 지움
foreach (Fragment f in sinking) Faders.Add(f.T.GetComponentsInChildren<Renderer>());
for (float e = 0f; e < FadeSeconds; e += Time.deltaTime) { SetAlpha(1f - e / FadeSeconds); yield return null; }
```

- 투명도: 조각 재질을 조각마다 복사해 Standard **Fade** 모드로 바꾼다(금 간 데칼이 이미 Standard Fade라 빌드에 셰이더 변형이 있다). 끝나면 복사한 재질도 지운다.
- 남기는 큰 잔해 8개(`RubbleKept`)·바닥 판(`RubbleGround`)은 그대로.
- 재질이 Standard가 아니면(특수 셰이더) 크기를 0으로 줄이는 방식으로 대신한다.

### 74.19 P19 안 쓰는 씬 삭제

| 씬 | 빌드 | 처리 |
| --- | --- | --- |
| `Scenes/LobbyScene`, `GameLobbyScene` | 켜짐 | 유지 |
| `Scenes/Maps/CandyForest`, `CursedCandyCarnival`, `ChocolateFactory`, `GingerbreadVillage` | 켜짐 | 유지 |
| `Scenes/Maps/Test/Test_HauntedBakery` | 켜짐 | 유지(요청) |
| `Scenes/Maps/Test/Test_CandyForest`, `Test_GingerbreadVillage`, `Test_ChocolateFactory`, `Test_CursedCandyCarnival` | 꺼짐 | **삭제 대상 4개** |

- 프로젝트 `Assets/` 안의 씬은 위 11개가 전부다.
- 삭제는 되돌리기 어려우므로 예전 정리(§47)처럼 `_CleanupBackup/2026-11-13/Scenes/`로 옮기고(빌드 목록에서도 뺌), 한동안 문제 없으면 지운다.
- 옮기기 전에 확인: 이 씬들을 가리키는 코드·시험·에디터 도구(`SceneNames`, 테스트의 씬 경로, NavMesh 굽기 도구, 맵 빌더)를 grep해서 함께 고친다. 씬 전용 NavMesh·라이트 데이터 폴더도 같이 옮긴다.
- **Q19**: 백업 폴더로 옮기기(권장) / 완전 삭제 중 어느 쪽?

### 74.20 질문 답

**(질문 1) 방장 컴퓨터 사양에 따라 게임 시작이 느릴 수 있는가?**

- 다른 사람의 **맵 로딩 속도**는 방장 사양과 무관하다. 각자 자기 PC에서 맵을 읽는다. 방장이 시작을 누르면 다른 사람은 그 신호(방 속성)를 받는 즉시 — 핑만큼 뒤에 — 각자 로딩을 시작한다(§73.1). 지난 시험에서도 1050 방장은 0.4~6초, 다른 PC는 그와 상관없이 자기 속도로 열렸다.
- 방장 사양이 영향을 주는 것:
  - **판 초기화**(상자·재료·AI 배치)는 방장이 맵에 들어와야 된다. 방장 로딩이 가장 늦으면 다른 사람은 맵에 먼저 와서 기다린다. P6을 넣으면 그동안 준비 시간이 흐르지 않고 "기다리는 중"만 보인다(최대 45초).
  - 판 도중: 방장 화면이 느리면(`[MasterFrame]`, 1050은 9~14 fps) AI 움직임·잡기 판정·아이템 요청 처리가 그만큼 늦게 느껴진다.
- 정리: 시작 버튼 → 맵 진입은 방장이 느려도 다른 사람이 느려지지 않는다. 다만 **판이 실제로 시작되는 시점과 판 중 반응**은 방장 PC를 따라간다. 가장 빠른 PC가 방장을 하는 것이 좋다(대기실 안내는 §73 L6으로 들어가 있다).

**(질문 2) 지금 탈출이 불가능한 상황이 나올 수 있는가?**

코드를 읽은 범위에서는 막힌 채 끝나는 일반 경로는 없다. 안전장치:
- 재료가 손 닿는 곳(일반 상자·바닥·쿠키 손)에 하나도 없으면 방장이 빈 상자에 새로 만든다(`RestoreMissingMaterials`, 주기 검사). 스파이가 들고 있는 것·로켓에 넣은 것은 세지 않으므로 스파이가 숨겨도 다시 생긴다. 로켓 재료도 같다.
- 사람이 나가거나 잡히면 들고 있던 것을 그 자리에 떨어뜨린다. 바닥이 닿을 수 없는 곳이면(`IsReachableGround`) 없는 것으로 보고 새로 만든다.
- 사이렌 철창은 연타 25번으로 부순다. 아무도 탈출 못 한 채 오래 지나면 마녀 타이머가 강제로 시작돼 판은 끝난다(`SafetyCapSeconds`).

남아 있는 위험(구현 때 시험으로 확인할 것):

| # | 상황 | 판단 |
| --- | --- | --- |
| R1 | 진저브레드: 거대 괴물이 시계탑 계단(10번)을 부수면 지상 ↔ 지하가 끊긴다. 탈출구 4개가 모두 지하라, 지상에 남은 쿠키는 탈출 불가 | §68에서 "지하 끊김 허용"으로 정했다. 거대 괴물은 마녀 시간(첫 탈출 뒤)에만 나오므로 의도된 압박이지만, **탈출 불가는 맞다** — 바꿀지 Q20 |
| R2 | 무너진 건물 자리의 상자·바닥 아이템 | 건물이 무너져도 재료 꽂는 곳은 남긴다(§66). 무너진 건물 **안의 상자**가 잔해 밑에서 열리는지는 확인 필요 — 안 열리면 안전장치가 그 상자를 "닿는 곳"으로 세는 문제가 된다 |
| R3 | 모든 쿠키가 스파이·괴물만 남는 인원 구성 | 판정(`EscapeRules.Evaluate`)이 "모두 해결"로 끝낸다 — 막히지 않음 |
| R4 | 사이렌 함정을 P12로 바꾼 뒤 | 재료가 꽂힌 건물엔 못 놓으므로 탈출을 막는 새 경로는 없다 |
| R5 | 방장이 판 도중 나감 | 새 방장이 이어받는다(§72 E4). P17로 나간 사람 AI도 정리 |

- **Q20**: R1(계단이 부서지면 지상 쿠키 탈출 불가)을 그대로 둘까, 아니면 계단은 부서지지 않게 / 지상에도 탈출구를 열까? 권장: 그대로(마녀 시간의 긴장 요소) — 단 R2는 이번에 시험으로 확인하고 문제면 고친다.

### 74.21 확인할 것(모음)

| # | 질문 | 권장 |
| --- | --- | --- |
| Q1 | "포물선 제거" = 미리보기 선(이미 제거) 맞는지, 날아가는 궤적을 직선으로 바꾸라는 뜻인지 | 미리보기 선(추가 변경 없음, 옛 코드만 정리) |
| Q4 | 괴물에게 건물 색(룬 색 건물)도 보일까 | 목록만 |
| Q7 | 안 쓰는 옛 분홍 룬 에셋을 백업 폴더로 | 옮김 |
| Q11 | 가린 상자: 상자를 옮김 / 수풀을 치움 | 배치도에서 자리별 제안 → 승인 |
| Q12 | 사이렌 발동 표시는 모든 괴물에게 | 모든 괴물 |
| Q15 | 괴물 1인칭: 촉수만 숨김 / 팔도 숨김 | 촉수만 |
| Q16 | AI 춤 = 다른 행동과 같은 비중(약 20 %) | 맞음 |
| Q19 | Test_ 씬 4개: 백업 폴더로 / 완전 삭제 | 백업 폴더로 |
| Q20 | 계단이 부서지면 지상 쿠키 탈출 불가(R1) 유지? | 유지 |
| Q21 | 수리키트 새 모델 방향: 작은 빨간 구급 가방 느낌 / 다른 안 | 사진으로 2안 제시 |

#### 74.21.1 확정(2026-11-13 사용자 답)

| # | 확정 |
| --- | --- |
| Q1 | "포물선" = 미리보기 선(이미 제거됨) — 옛 포물선 코드만 정리 |
| Q4 | 괴물에게는 재료 목록만(건물 색은 그대로) |
| Q15 | 촉수만 숨김. 공격(잡기)·돌진 때는 보여야 한다. 팔은 그대로 |
| Q16 | AI 춤 = 다른 행동과 같은 비중(약 20 %) |
| Q12 | 사이렌 발동 표시는 모든 괴물에게 |
| Q19 | Test_ 씬 4개는 백업 폴더로 |
| Q7 | 옛 분홍 룬 에셋도 백업 폴더로 |
| Q20 | 계단이 부서지면 지상 쿠키 탈출 불가 — 유지 |
| — | 구현은 아직 하지 않는다(추가 질문 확인 뒤) |

#### 74.21.2 추가 확정(2026-11-13 사용자 답)

| 항목 | 확정 |
| --- | --- |
| P9 공구상자 | 사용자는 어느 화면이었는지 기억 안 남. Play Mode 확인: 쿠키 화면은 정상("공구상자"·`Icon_Toolbox`), **스파이 화면만** "?"·회색 칸 → 계획대로 스파이 공구상자 예외 |
| P18 무너진 건물 | 작은 조각만 서서히 사라짐. 큰 잔해 8개·바닥 판은 유지 |
| P12 사이렌 함정 | 전체 최대 3개 유지. 이번 판에 쓰는(활성) 재료 건물에만 설치 |
| P6 준비 시간 | **모든 사람이 입장했을 때 시작**(45초 제한 없앰). 로딩 중 끊긴 사람은 방에서 빠지므로 남은 사람 기준. 방에 남아 있는데 영영 못 들어오는 경우만 **2분 뒤 그 사람 없이 시작**(a안). 괴물 도착 확인도 같은 규칙: 괴물이 방에 있는 동안은 기다리고, **괴물이 방에서 빠졌을 때만** 대기실로(시간 제한으로 돌려보내지 않음) |
| P3 로켓 칸 | 계획대로(칸마다 서로 다른 재료 1개, 판마다 무작위, 쿠키 건물이 안 쓰는 색 우선) |
| P5 마우스 감도 | 슬라이더 하나(쿠키·괴물 공용, 0.2~3.0, 기본 1.0) |
| P10 수리키트 모델 | 몽키스패너와 드라이버가 X자로 겹친 형태(사진 승인 뒤 적용) |
| P13 뿅망치 | 어깨에 걸친 자세, 사진으로 확인 |
| P4 괴물 재료 목록 | 그림과 이름만(진행도 % 없음) |

P6 구현 메모: `RoomLifecycleWatcher.MaxArrivalWait` 45 → 120초(안전 상한), 시작 때 임시 `PrepareEndTime = 지금 + 3 + 120 + 15`. `CheckMonsterArrival`의 "시간이 지나면 대기실로"는 지우고, 괴물이 방을 나간 경우(`OnPlayerLeftRoom`)만 남긴다. 2분이 지나도 맵에 없는 괴물이 방에 남아 있으면 그 괴물 없이 시작한다(a안과 같은 규칙).

### 74.22 단계

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| R0 | 코드·에셋 조사, 계획(이 절) | ✅ |
| R1 | 확인(Q1~Q21) | ✅ 74.21.1·74.21.2 |
| C1 | 코드 1: P2 빛기둥·P4 괴물 재료 목록·P9 공구상자·P17 나간 사람 AI·P16 AI 춤·P1 옛 포물선 코드 정리 + 시험 | ✅ 구현 완료 |
| C2 | 코드 2: P3 로켓 칸 확정·P12 사이렌 함정(상태 버전 +1·거절 알림·철창 빛기둥) + 시험 | ✅ 구현 완료 |
| C3 | 코드 3: P6 준비 시간(임시 시각 + 카운트다운 숨김)·P8 마녀 10분 고정(방 만들기·방 설정 UI) + 시험 | ✅ 구현 완료 |
| C4 | 코드 4: P5 마우스 감도(설정 창 줄)·P15 1인칭 촉수·P18 조각 사라짐 | ✅ 구현 완료 |
| A1 | 에셋: P7 초록 룬 재질·P14 모자/함정 모델 적용·7종 점검 사진 | ✅ 초록 룬·모자·함정 구현 완료(나머지 4종은 손 모델 그대로 사용) |
| B1 | Blender: P10 수리키트 모델(사진 승인)·P13 망치 자세 클립(사진 승인)·필요하면 모자 프로펠러 분리 → Unity 적용 | ✅ 구현 완료(모자 프로펠러 분리·수리키트 모델·망치 어깨 걸침 자세 — 사진 승인 뒤 적용) |
| M1 | 맵: P11 사탕 숲 상자 검사 → 배치도 승인 → 적용 | ✅ 구현 완료(가려진 7곳 옮김 — 배치 그림 승인 뒤 적용) |
| S1 | P19 Test_ 씬 4개 정리(확인 뒤) + 참조 정리 | ✅ 구현 완료 |
| T | EditMode 전체 + Play Mode(쿠키·스파이·괴물 화면 각각) + R2 확인 | ✅ 완료(74.24) |
| DOC | 결과·README | ✅ 완료 |

순서: R1 → C1 → C2 → C3 → C4 → A1 → B1 → M1 → S1 → T → DOC. Blender·배치도처럼 승인이 필요한 것은 사진을 먼저 보내고 기다리는 동안 코드 단계를 진행한다.

### 74.23 위험과 주의

- P3·P12는 탈출 상태(`EscapeState`) 내용이 바뀐다 → 상태 버전을 올린다. 옛 빌드와 섞이면 안 되므로 빌드 버전(Player Settings)을 올려 배포한다.
- P8은 방 설정 이벤트 형식을 건드린다 — 길이는 유지하고 값만 무시한다.
- P13·P10은 사진 승인 전에는 Unity에 넣지 않는다. FBX 100 MB 미만.
- P19는 되돌리기 어려운 작업이라 확인 뒤, 백업 폴더로 옮기는 방식으로 한다.
- 규칙: Play Mode 중 업로드·컴파일 금지, 맵 빌더(Build Map Scenes)·Compact 실행 안 함, 코드에 한국어는 주석만(문구는 에셋).

### 74.24 결과(2026-11-13)

| 항목 | 한 일 | 확인 |
| --- | --- | --- |
| P1 포물선 | 옛 투척 미리보기 코드 정리(`ThrowPreview` 삭제, `BalloonAimPreview`·`ToolShotFx`·`ToolHitReceiver` 안 쓰는 부분 제거) | 컴파일 0 |
| P2 빛기둥 | 재료를 꽂으면 건물 빛기둥(`ESC_Glow`) 끔, 지붕 표시는 그대로 | 코드 |
| P3 로켓 칸 | 칸마다 재료 하나(`Accepts` 1개), 두 칸은 서로 다르게, 쿠키 건물이 안 쓰는 재료 먼저(`EscapeRules.PickRocketMaterial`) | Play Mode: 칸 [Rune_Green]/[Rune_Blue], [Rune_Red]/[Rune_Blue] — 모두 쓰지 않는 건물 재료 |
| P4 괴물 재료 목록 | 괴물 HUD는 그림·이름만(진행 상태 없음), 건물 색은 그대로 숨김 | 코드 |
| P5 마우스 감도 | `MouseSensitivity`(0.2~3.0, 기본 1.0, PlayerPrefs) — 시점 회전 입력에 곱함. 설정 창 조작키 탭 아래 왼쪽에 "마우스 감도" 줄(`MouseSensitivityRow`) | Play Mode: 막대 2.4 → 값 2.4 저장·표시, 범위 0.2~3 |
| P6 준비 시간 | 시작 때 준비 끝 시각 = 임시 값(+최대 대기 120초), 모두 맵에 들어오면(또는 2분 뒤) "지금 + 준비 시간". 임시 값인 동안 카운트다운 숨김. 시간 지났다고 괴물 때문에 대기실로 돌아가지 않음(괴물이 방을 나갈 때만) | 시험 `ArrivalWait_IsTwoMinutes`, Play Mode 1/1 도착 즉시 시작 |
| P7 초록 룬 | 가져오기 후처리(`EscapeModelImportPostprocessor`)가 매번 이름으로 분홍 재질에 다시 연결하던 것이 원인 → 파일별 예외(`ITEM_Rune_Green`: ME_Rune_Pink → ME_Rune_Green) | 모델 재질 ME_Rune_Green 확인 |
| P8 마녀 10분 | `RoomState.WitchTimerMinutes = 10` 고정, 방 만들기·방 설정의 마녀 타이머 줄 숨김, 방 속성에 더 쓰지 않음(설정 이벤트 셋째 칸은 0으로 형식 유지) | Play Mode 600초, 두 씬 줄 숨김 확인 |
| P9 공구상자 | 스파이 화면에서 공구상자를 아는 아이템으로 | Play Mode(스파이): 모름 = false |
| P12 사이렌 함정 | 쓰는 재료 건물마다 하나(재료 꽂힌 건물·쓰지 않는 건물 불가, 스파이가 빼면 다시 가능), 최대 3개 유지, 거절 이유 알림 3종, 철창이 서 있는 동안 괴물 모두에게 빛기둥. 상태 버전 11(`Bomb.Site`) | 시험 `CanPlaceBomb_*`·`BombSite_*` |
| P14 모자·함정 모델 | 모자: Blender에서 프로펠러를 따로 떼어 다시 내보내고(`ITEM_HeliHat` + `Propeller`), 머리에 손 모델을 씌워 프로펠러만 돌림. 놓인 함정도 `ITEM_NoiseBomb` 모델. **추가 버그 수정**: 모자가 머리뼈를 못 찾아(`mixamorig:Head`) 몸 기준 2.1 m에 떠 있던 것 → Humanoid 머리뼈·정수리 뼈 기준 | Play Mode 사진(모자 머리 위·함정 모델) |
| P15 1인칭 촉수 | 팔·촉수 메시 따로, 촉수는 잡기·돌진(준비 포함, 끝난 뒤 1.2초)·잡기 키·수색 폭탄·사이렌 함정 때만 | Play Mode: 평소 촉수 꺼짐·팔 켜짐, 잡기/동작 때 켜짐 |
| P16 AI 춤 | 춤 비중 = 다른 행동 평균(4종이면 20 %) | 시험 `DanceProbability_*` |
| P17 나간 사람 AI | 나간 사람 AI 지움(방장 교체 뒤에도 정리) | 코드 |
| P18 조각 사라짐 | 작은 조각은 제자리에서 1.5초 동안 투명해지며 사라짐(원본 재질마다 Standard Fade 복사본 하나, 끝나면 지움), 큰 잔해 8개·바닥 판 유지 | Play Mode(느리게): 조각 44개 투명도 95 → 75 %…, 끝난 뒤 복사 재질 0 |
| P19 씬 정리 | Test_ 씬 4개·옛 진저브레드 Test NavMesh·안 쓰는 분홍 에셋 3개(`ITEM_Rune_Pink.fbx`·`Icon_Rune_Pink.png`·`GIN_RUNE_Pink_rough.jpg`) → `_CleanupBackup/2026-11-13/`, 빌드 목록에서 뺌, 맵 빌더 원본 경로 갱신. `ME_Rune_Pink.mat`·`GIN_RUNE_Pink.fbx`는 아직 쓰여 남김 | 빌드 목록 확인 |
| P10 수리키트 | Blender 몽키스패너 + 드라이버 X자 → `ITEM_RepairKit.fbx`(0.55 m, 재질은 기존 ME_Gray_Light·ME_Gray_Dark·ME_Red_Button·ME_Gold에 연결), `Item_RepairKit` 모델 교체(공구상자는 그대로 `ITEM_Toolbox`). 손에 들 때 세워서 앞을 보게(`holdEuler (-90,0,0)`·`holdOffset (0.12,0,0.15)`) | 사진 승인 뒤 적용, Play Mode 손 사진 |
| P13 망치 자세 | Blender `Cookie_HammerHold`(두 손으로 자루를 쥐고 오른쪽 어깨에 걸침, 반복) → Action 층 `HammerHold` 상태(`ActionLayerBuilder`), `PlayerActionPose.SetHammerHold` — 망치를 든 동안 켬(휘두르기·조준이 우선). `HeldItemPresenter`: 들고만 있을 때 자루를 몸 기준 오른쪽·위·뒤 방향으로(망치 머리가 등 뒤) | 사진 승인 뒤 적용, Play Mode 앞·옆 사진 |
| P11 사탕 숲 상자 | 상자 40곳을 8방향 렌더로 검사 → 수풀(이끼 바닥 타일의 덩굴)에 가려진 7곳(10·17·18·20·23·26·37)을 2~7 m 옆 빈자리로 옮겨 `CandyForest` 씬 저장(맵 빌더는 실행하지 않음) | 배치 그림 승인 뒤 적용 |

- 시험: 새 `Request1114Tests` 8/8. EditMode 전체 455개 중 454 통과 — 남은 1개 `Request1107Tests.Settings_HaveModelClipsAndSlimeCharacter`(거대 괴물 등장 확률이 에셋에서 100 %, 기대 30 %)는 §70부터 있던 실패로 이번 작업과 무관. `EscapeTests` 맵 검사는 옮긴 Test_ 씬 대신 실제 맵 씬을 열도록 고침(진저브레드 상자 48 = 지하 포함) 48/48.
- Play Mode(진저브레드·사탕 숲, 오프라인): 쿠키·스파이·괴물(1인칭) 화면, 망치·수리키트 들기, 콘솔 오류·경고 0. 승인 뒤 적용분 포함 다시 돌린 시험도 같은 결과(실패는 위 1개뿐).

## 75. 2026-11-13 요청 — 아이템 드는 모습·쓰는 동작 다듬기(계획)

요청: 망치 덜렁거림·내려찍기 동작·뒤로 써짐, 권투 글러브 양손 원투, 던질 때·레이저 총 조준할 때 카메라 쪽으로 돌아보기, 한 손 아이템이 안 보임, 마카롱 바퀴 Z-Fighting. 질문: 망치 머리에 콜라이더를 붙이는 방식.

### 75.0 요약

| 번호 | 증상 | 원인(코드·에셋에서 확인) | 고칠 방향 |
| --- | --- | --- | --- |
| A1 | 망치를 들고 있을 때 덜렁거림 | `HeldItemPresenter.LateUpdate`가 망치를 **두 손 가운데 점**에 놓고 방향은 **몸 기준 고정값**으로 준다. 손은 걷기·숨쉬기로 움직이는데 방향은 손을 안 따라가서 자루가 손안에서 미끄러진다. Carry 층(머리 위 두 손)과 Action 층(어깨 걸침)이 섞이는 순간도 있다 | 망치를 **오른손 뼈에 고정**(잡는 점·방향을 클립에서 잰 값으로). 망치일 때 Carry 층은 켜지 않음 |
| A2 | 내려찍기가 예전 동작 | `Swing` 상태가 옛 클립 `Cookie_HammerSwing`(머리 위 두 손 → 앞) 그대로. 어깨 걸침 자세와 시작 자세가 다르다 | Blender 새 클립: 오른쪽 어깨에서 시작 → 머리 위 → 앞 아래 → 어깨로 복귀(사진 승인) |
| A3 | 망치가 뒤로 써짐 | 판정은 **카메라 방향**(`HammerHit`의 `cam.transform.forward`), 동작은 **몸 방향**. 쿠키는 자유 시점(§59)이라 몸은 마지막으로 걸은 쪽을 본다 → 카메라와 몸이 반대면 뒤로 휘두르는 것처럼 보임 | 쓰는 순간 몸을 카메라 쪽으로 돌림(B1과 같은 기능) + 판정을 망치 머리 기준으로(A4) |
| A4 | (질문) 망치 머리 콜라이더 | 지금: 닿는 순간(0.32초) 전방 5 m·60° 부채꼴에서 가장 가까운 한 명 | **찬성 — 다만 물리 콜라이더 대신 "머리가 지나간 길 훑기"**(75.4) |
| B1 | 던질 때 몸이 던지는 쪽을 안 봄 | `ToolUser.Use`는 조준만 카메라로 하고 몸은 그대로(`Move()`의 `lookDir`은 이동 입력뿐) | `HideOrSeekPlayer.FaceAim` 추가, 던지기·휘두르기·주먹에서 부름 |
| B2 | 레이저 총 조준 중 몸이 안 돌아봄 | 같음(`Aiming`일 때 회전 없음) | 조준하는 동안 매 프레임 `FaceAim` |
| C1 | 권투 글러브가 망치 동작 | `ToolUser.Use`·`ToolHitReceiver` 모두 `OneShot.Swing` 재사용. 모델도 한 손에 하나 | 양손에 글러브, 가드 자세, 오른손 → 왼손 번갈아 치는 클립 2개 |
| D1 | 한 손 아이템이 안 보임 | 한 손 아이템은 오른손 뼈(팔을 내린 허리 옆)에 붙고 크기 8~30 cm. 카메라가 등 뒤라 몸에 가린다 | 한 손 들기 자세(팔꿈치를 굽혀 가슴 옆 앞) + 작은 아이템 손 크기 키움 |
| E1 | 마카롱 바퀴 Z-Fighting | `ITEM_MacaronWheel.fbx` 위쪽 껍질이 **0.11 m 낮게** 들어가 크림 속에 묻혔고, 껍질 윗면(z 0.075)과 크림 윗면(z 0.075)이 같은 평면 | Blender에서 위 껍질을 0.11 m 올림 + 다른 아이템 모델 같은 문제 검사 |

### 75.1 A1 망치 덜렁거림 — 손뼈에 고정

지금(`HeldItemPresenter.LateUpdate`):

```csharp
Vector3 anchor = holdType == HoldType.TwoHanded || rightHand == null
    ? CarryPose.HandsCenter(transform, animator)   // 두 손 가운데 — 걷는 동안 계속 움직인다
    : rightHand.position;
...
Vector3 up = pose != null && pose.IsSwinging && dir.sqrMagnitude > 0.01f ? dir.normalized : body * ShoulderCarryDirection; // 몸 기준 고정
hammerUp = Vector3.Slerp(hammerUp, up, Mathf.Clamp01(Time.deltaTime * 30f));
socket.SetPositionAndRotation(anchor + body * holdOffset, rotation);
```

바꿈: 망치는 **오른손 → 왼손을 잇는 선이 자루**가 되게 매 프레임 두 손뼈에서 직접 계산한다(휘두르는 동안도 같은 식 — 클립이 자루 방향을 정한다).

```csharp
// HeldItemPresenter.LateUpdate (망치)
Vector3 r = rightHand.position, l = leftHand.position;
Vector3 shaft = (r - l).normalized;                         // 자루 아래(왼손) → 위(오른손) → 망치 머리
Vector3 side = Vector3.Cross(shaft, body * Vector3.forward).normalized;
Quaternion rot = Quaternion.LookRotation(Vector3.Cross(side, shaft), shaft) * holdRotation;
socket.SetPositionAndRotation(r - shaft * HammerGripBelowHead, rot);   // 오른손이 쥐는 점(머리 아래 일정 거리)
```

- 두 손뼈가 클립에서 늘 자루 위 두 점에 있으므로(Blender에서 IK로 맞춤) 자루가 손에서 미끄러지지 않는다.
- `PlayerAnimationDriver.SetCarry(CarryReason.TwoHandedItem, …)`는 망치일 때 부르지 않는다(Carry 층의 "머리 위 두 손" 자세가 섞이지 않게). `HammerHold`가 Action 층에서 온 상체를 맡는다.
- `hammerUp` Slerp·`HammerPivotHeight`·`ShoulderCarryDirection`·`HammerGripLift`는 지운다.

### 75.2 A2 내려찍기 새 클립(Blender)

- `Cookie_HammerSwing`을 다시 만든다(같은 파일 이름·길이 0.7초·닿는 순간 0.32초 유지 → `PlayerActionPose.SwingSeconds/SwingHit` 그대로).
  - 0프레임 = `Cookie_HammerHold` 자세(오른쪽 어깨에 걸침) → 0.15초 머리 위 뒤로 젖힘 → **0.32초 앞 아래로 내려찍음** → 0.7초 어깨로 복귀.
  - 두 손은 내내 자루를 쥔다(IK 대상 2개를 자루에 자식으로 붙여 굽기).
- 사진(연속 4장, 앞·옆) 승인 뒤 내보내기. `ActionLayerBuilder.Rebuild()`로 다시 연결.

### 75.3 A3·B1·B2 쓰는 쪽으로 몸 돌리기

지금 몸 회전은 이동 입력뿐이다(`HideOrSeekPlayer.Move`):

```csharp
lookDir = new Vector3(rotation.x, 0f, rotation.z);          // rotation = 카메라 기준 이동 입력
if (lookDir != Vector3.zero) rb.MoveRotation(Quaternion.LookRotation(lookDir));
```

추가:

```csharp
// HideOrSeekPlayer
private Vector3 aimFaceDir; private float aimFaceUntil;
// 도구를 쓰는 동안 몸이 조준 방향(수평)을 본다. seconds 동안 이동 입력보다 우선한다(본인 화면 — 회전은 기존 위치 동기화로 퍼진다).
public void FaceAim(Vector3 worldDir, float seconds)
{
    worldDir.y = 0f;
    if (worldDir.sqrMagnitude < 1e-4f) return;
    aimFaceDir = worldDir.normalized;
    aimFaceUntil = Mathf.Max(aimFaceUntil, Time.time + seconds);
}

// Move(): 회피 중이 아니면 조준 방향이 우선
if (!isDodge && Time.time < aimFaceUntil) lookDir = aimFaceDir;
if (lookDir != Vector3.zero)
    rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.LookRotation(lookDir), AimTurnSpeed * Time.fixedDeltaTime)); // 720°/초 — 조준일 때만 부드럽게, 평소는 지금처럼 즉시
```

부르는 곳(`ToolUser`):

```csharp
// Use(): 망치·글러브·던지기 — 동작 길이만큼
cookie.FaceAim(aim, tool.Kind == ToolKind.Hammer ? PlayerActionPose.SwingSeconds : PlayerActionPose.ThrowSeconds);
// Update(): 스턴건 조준 중 매 프레임
if (Aiming && cam != null) cookie.FaceAim(cam.transform.forward, 0.15f);
```

- 조준하며 옆·뒤로 걸으면 몸은 조준 쪽을 본 채 이동한다(걷기 동작은 그대로 — 옆걸음 전용 동작은 없음).
- 수색 폭탄(술래)은 1인칭이라 해당 없음.
- 확인할 것: 회전이 다른 화면에 그대로 가는지(`PlayerNetworkSync`의 회전 동기화) — 구현 때 두 창으로 본다.

### 75.4 A4 망치 판정 — 머리가 지나간 길 훑기(질문 답)

**의견: 망치 머리에 닿아야 맞는 방식이 맞습니다.** 지금 부채꼴(5 m·60°)은 화면에 보이는 망치와 판정이 달라 "안 닿았는데 맞음 / 닿았는데 안 맞음"이 생깁니다. 다만 Unity 물리 트리거 콜라이더를 뼈에 붙이면 0.17초 만에 끝나는 빠른 휘두름에서 프레임 사이를 **건너뛰어**(터널링) 놓칠 수 있고, 프레임 수가 낮은 PC일수록 불리합니다. 그래서:

- 휘두르는 사람 화면에서, 내려찍는 구간(0.20~0.45초) 동안 **매 프레임 "직전 머리 위치 → 지금 머리 위치"를 캡슐로 훑어** 처음 닿은 캐릭터 한 명을 고른다(프레임이 낮아도 길 전체를 훑으므로 놓치지 않음).
- 방장 검사는 지금 그대로(`ValidTargets` — 거리·회피 무적·괴물 제외). 구조(쓴 사람이 고르고 방장이 확인)는 안 바뀐다.

```csharp
// ToolUser — HammerHit 대신
private IEnumerator HammerSweep(int slot, ToolSO tool)
{
    Transform head = heldPresenter.HammerHead;            // 망치 모델 머리 가운데(모델 경계에서 한 번 계산)
    Vector3 last = head.position; float t = 0f; IGameCharacter hit = null;
    while (t < PlayerActionPose.SwingSeconds && hit == null)
    {
        yield return null; t += Time.deltaTime;
        if (t >= SweepFrom && t <= SweepTo)
            hit = FirstCharacterInCapsule(last, head.position, HammerHeadRadius, tool.CanHitMonster); // OverlapCapsuleNonAlloc, 나·부서진·나간 사람 제외
        last = head.position;
    }
    Vector3 point = hit != null ? hit.gameObject.transform.position + Vector3.up : head.position;
    manager.Request(EscapeOp.ToolUse, slot, 0, point, hit != null ? new[] { hit.View.ViewID } : new int[0]);
}
```

- 머리 반지름: 모델 머리 지름 0.32 m × 3배 = 약 0.5 m 반지름 캡슐.
- **범위가 바뀝니다**: 지금 5 m → 망치가 실제로 닿는 약 2.2 m(자루 1.7 m + 팔). → **Q1**.
- 권투 글러브도 같은 방식(주먹 뼈 훑기, 반지름 0.35 m)으로 맞춘다.

### 75.5 C1 권투 글러브 — 양손·원투

- **모델**: 글러브 아이템을 들면 `HeldItemPresenter`가 모델을 **두 개** 만들어 오른손·왼손 뼈에 끼운다(왼손은 좌우 뒤집기). 소켓 하나에 놓는 지금 방식 대신 뼈에 직접.

```csharp
// HeldItemPresenter.Refresh (글러브)
if (isGlove)
{
    gloveR = EscapeVisuals.CreateItemModel(def, rightHand);  gloveR.transform.localPosition = GloveLocalPos; gloveR.transform.localRotation = GloveLocalRot;
    gloveL = EscapeVisuals.CreateItemModel(def, leftHand);   gloveL.transform.localScale = Vector3.Scale(gloveL.transform.localScale, new Vector3(-1, 1, 1));
}
```

- **클립 3개(Blender, 사진 승인)**: `Cookie_GloveGuard`(두 주먹을 턱 앞에 든 가드, 반복) · `Cookie_PunchR`(오른손 스트레이트, 0.4초, 닿는 순간 0.15초) · `Cookie_PunchL`(왼손).
- **순서**: 첫 타 오른손, 다음 왼손, 번갈아. 1.5초 동안 안 치면 다시 오른손부터.

```csharp
// PlayerActionPose
public enum OneShot { Throw, Swing, PunchR, PunchL }
public const string GuardState = "GloveGuard", PunchRState = "PunchR", PunchLState = "PunchL";
public void SetGloveGuard(bool on) => gloveGuard = on;      // HammerHold와 같은 방식(들고 있는 동안)

// ToolUser.Use (글러브)
bool left = Time.time - lastPunchAt < PunchComboWindow && lastPunchWasRight;
pose.Play(left ? PlayerActionPose.OneShot.PunchL : PlayerActionPose.OneShot.PunchR);
lastPunchWasRight = !left; lastPunchAt = Time.time;
manager.Request(EscapeOp.ToolUse, slot, left ? 1 : 0, point, targets);   // B 칸(지금 0)에 손을 실어 보낸다
```

- 다른 화면: `ToolHitReceiver`가 받은 `color`(B 칸) 값으로 `PunchR/PunchL`을 고른다(형식 변화 없음 — 지금도 B가 그대로 전달됨: `payload = { it.Id, r.Sender, targets, r.Pos, r.B, … }`).
- 3초 안 3대 = 쓰러짐(`gloveCombo`)·쿨타임 0.5초는 그대로.

### 75.6 D1 한 손 아이템이 안 보임

지금 한 손 아이템 크기(모델 경계): 섬광탄 0.09×0.18, 녹음기 0.08×0.18, 해체 도구 0.20×0.07, 호박 0.22×0.24, 스케이트 0.10×0.28, 스턴건 0.10×0.27×0.42, 물풍선 0.27×0.35 — 키 2 m 쿠키의 허리 옆(내린 오른손)에 붙어 등 뒤 카메라에서는 몸에 가린다.

- **자세**: 새 클립 `Cookie_ItemHold`(오른 팔꿈치를 굽혀 손을 가슴 옆·앞쪽 어깨 높이 아래에 듦, 반복). **오른팔만** 덮는 새 마스크(`RightArm.mask`)의 "Hold" 층 — 왼팔·몸은 걷기 동작 그대로.

```csharp
// ActionLayerBuilder — 새 층(Carry 위, Action 아래)
AddLayer(controller, PlayerActionPose.HoldLayer, rightArmMask, new[] { (PlayerActionPose.ItemHoldState, "Cookie_ItemHold") });
// PlayerActionPose.Update — 한 손 아이템을 든 동안 무게 1(던지기·조준·휘두르기 중에는 Action 층이 위에서 덮는다)
animator.SetLayerWeight(holdLayer, Mathf.MoveTowards(holdWeight, oneHandedHeld ? 1f : 0f, BlendSpeed * Time.deltaTime));
```

- **크기**: 손에 든 동안만 `ItemSO.HeldScale`을 키운다(바닥·상자 위 크기는 그대로) — 섬광탄·녹음기 2배, 해체 도구·스케이트·호박·사이렌 함정·모자 1.5배, 스턴건·물풍선·수리키트 1.2배(값은 사진 보고 조정).
- **방향**: 한 손 아이템은 지금 "몸 방향 + 35° 기울임"(`OneHandedTilt`). 새 자세에서는 손뼈 위치 + 몸 방향 그대로 두되 아이템별 `HoldEuler`로 앞면이 카메라(뒤)에서도 보이게 맞춘다.
- 4종 캐릭터 모두 사진(뒤·옆)으로 확인.

### 75.7 E1 마카롱 바퀴 Z-Fighting

`ITEM_MacaronWheel.fbx` 부품(높이 축 z, m):

| 부품 | z 범위 | 비고 |
| --- | --- | --- |
| 아래 껍질 | −0.185 ~ −0.075 | 정상 |
| 크림 | −0.075 ~ 0.075 | 정상 |
| **위 껍질** | **−0.035 ~ 0.075** | 0.075 ~ 0.185여야 함 — 0.11 낮음. 윗면이 크림 윗면과 같은 평면 → 깜빡임 |
| 축 | −0.14 ~ 0.14 | 정상 |

- Blender에서 위 껍질만 +0.11 m 올려 다시 내보낸다(모양·재질 그대로). 조각 모델·꽂힌 모습도 같은 FBX를 쓰므로 함께 고쳐진다.
- 같은 문제 검사: `Models/ITEM_*.fbx` 전체에서 "서로 다른 부품의 같은 방향 면이 1 mm 안에 겹치는 곳"을 찾는 스크립트를 돌려 결과를 보고한다(고칠 것이 더 나오면 목록으로 확인받음).

### 75.8 확인할 것

- **Q1 망치 범위**: 머리에 닿아야 맞게 하면 범위가 5 m → 약 2.2 m로 줄어든다. ① 그대로 받아들임(권장 — 보이는 대로 맞음) ② 망치를 더 크게(지금 3배 → 4배, 약 2.9 m) ③ 지금 부채꼴 유지하고 방향만 고침.
- **Q2 조준 중 이동**: 레이저 총을 조준한 채 걸을 때 몸은 조준 쪽을 본 채 옆·뒤로 미끄러지듯 걷는다(전용 옆걸음 동작 없음). 괜찮은지, 아니면 조준 중에는 걷는 속도를 줄일지.
- **Q3 한 손 들기 자세**: 가슴 옆 앞(권장)인지, 머리 위로 치켜드는지.
- **Q4 글러브 가드**: 들고만 있을 때 두 주먹을 턱 앞에 든 가드 자세(권장)인지, 팔을 내린 채 글러브만 끼고 있는지.
- **Q5**: 망치·글러브로 쿠키뿐 아니라 AI(미끼)도 맞는 지금 규칙은 그대로 둔다(변경 없음) — 확인만.

#### 75.8.1 답(2026-11-13)

| 질문 | 답 |
| --- | --- |
| Q1 망치 범위 | ① 그대로 받아들임 — 머리에 닿아야 맞음(약 2.2 m) |
| Q2 조준 중 이동 | **옆걸음·뒷걸음 전용 동작을 만든다**(Blender) — 범위·속도는 추가 질문 Q6~Q8 |
| Q3 한 손 들기 | 가슴 옆 앞 |
| Q4 글러브 | 들고만 있을 때 가드 자세 |
| Q5 맞는 대상 | 그대로(쿠키·AI) |

추가 질문: **Q6** 옆걸음·뒷걸음이 나오는 때 — 몸이 조준 쪽으로 돌아가 있는 동안 전부(스턴건 조준·던지기·휘두르기·주먹, 권장) / 스턴건 조준 때만. **Q7** 조준 중 달리기(Shift) — 조준 중에는 걷기 속도만(권장: 달리기 옆걸음 클립을 안 만들어도 됨) / 달리기도 허용(클립 3개 더). **Q8** 뒤로 걸을 때 속도 — 앞과 같게(권장, 조작감 유지) / 느리게.

### 75.9 단계

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| R0 | 코드·에셋 조사, 계획(이 절) | ✅ |
| R1 | 확인(Q1~Q8) | ✅ Q6~Q8 모두 권장안 |
| E1 | 마카롱 바퀴 모델 고침 + 아이템 모델 겹친 면 검사 | ✅ 구현 완료 |
| B1 | `FaceAim`(던지기·휘두르기·주먹·스턴건 조준) | ✅ 구현 완료 |
| BL1 | Blender 클립 8개: 망치 내려찍기(새)·글러브 가드·오른 주먹·왼 주먹·한 손 들기·왼쪽 옆걸음·오른쪽 옆걸음·뒷걸음 → 사진 승인 | ✅ 구현 완료(+ 어깨 걸침 다시 만듦, 사진은 Play Mode에서) |
| A1 | 망치 손뼈 고정·Carry 층 끔·새 내려찍기 연결 | ✅ 구현 완료 |
| A4 | 망치·글러브 판정 = 머리/주먹 훑기 | ✅ 구현 완료 |
| C1 | 글러브 양손 모델·가드·원투 순서(B 칸으로 손 전달) | ✅ 구현 완료 |
| D1 | 한 손 들기 층(오른팔 마스크)·손 크기·아이템별 방향 | ✅ 구현 완료 |
| T | EditMode 시험(원투 순서·훑기 캡슐 계산·FaceAim 우선순위) + Play Mode 사진(4종 캐릭터) | ✅ 완료(Play Mode 사진은 기본 캐릭터, 75.11) |
| DOC | 결과·README | ✅ 완료 |

순서: R1 → E1 → B1 → BL1(사진 승인) → A1 → A4 → C1 → D1 → T → DOC.

### 75.10 위험과 주의

- 클립 5개는 Humanoid 4종 캐릭터가 함께 쓴다 — 팔 길이가 달라 손이 자루·몸을 뚫는지 4종 모두 사진으로 본다.
- Action 층 상태가 늘어난다(`HammerHold`·`GloveGuard`) — 우선순위: 한 번 동작(던지기·휘두르기·주먹) > 스턴건 조준 > 들기 자세.
- 판정 범위 변경(Q1)은 밸런스에 영향 — 결정 뒤 `Item_Hammer`의 Range도 방장 검사 여유에 맞춰 정리.
- 규칙: Play Mode 중 업로드·컴파일 금지, 코드에 한국어는 주석만, Blender 결과는 사진 승인 뒤 적용, FBX 100 MB 미만.

### 75.11 결과(2026-11-13)

| 항목 | 한 일 | 확인 |
| --- | --- | --- |
| E1 겹친 면 | 마카롱 바퀴 위 껍질 +0.11 m. 아이템 모델 전체를 "다른 부품·재질의 같은 방향 면이 같은 평면에서 겹치는 곳"으로 검사해 2개 더 찾음 — 콜라 대포 바퀴의 흰 원판 면(빨간 바퀴 면과 같은 평면)·헬리콥터 모자 챙 아래면(챙·차양 겹침) → 작은 쪽 면을 1 mm 띄움. 원본은 `Temp/bak75/` | 다시 검사: 겹친 면 0 |
| B1·B2 몸 돌리기 | `HideOrSeekPlayer.FaceAim(방향, 초)` — 그동안 이동 입력보다 우선해 몸이 조준 쪽(수평)을 본다(초당 720°). 망치·주먹·던지기는 동작 길이만큼, 스턴건은 우클릭 조준 중 매 프레임 | Play Mode: 몸이 오른쪽을 보던 상태에서 휘두르자 0.16초 안에 카메라 쪽으로 돌아섬 |
| Q2 옆걸음·뒷걸음 | Blender 클립 3개(`Cookie_StrafeLeft/Right`·`Cookie_WalkBack`, 다리 IK로 발 걸음·무릎 앞) → Base 층 상태 3개(1.5배 재생). `AimMotion.Classify`: 조준 쪽을 보는 동안 이동 방향이 몸 앞 ±60° = 걷기, 뒤 = 뒷걸음, 나머지 = 옆걸음. 조준 중에는 달리기 없음(Q7), 뒤로도 같은 속도(Q8). 이동 상태는 끝에 덧붙여(9·10·11) 동기화 번호 유지 | Play Mode: 오른쪽·왼쪽·뒤 입력 → StrafeRight·StrafeLeft·WalkBack, 몸 방향 그대로, Shift를 눌러도 Run 아님 |
| A1 망치 덜렁거림 | 망치 = 오른손 뼈에 소켓, 자루 = 왼손 → 오른손 선(클립이 두 손을 늘 자루 위에 둔다). 망치일 때 Carry 층(머리 위 두 손) 끔. 옛 몸 기준 고정 방향·Slerp 삭제 | Play Mode: 어깨 걸침(머리가 오른쪽 어깨 뒤), Carry 층 무게 0 |
| A2 내려찍기 | `Cookie_HammerSwing` 새로(0.7초): 어깨 걸침 → 0.17초 머리 위로 젖힘 → 0.27초 머리 위 → 0.33초 앞 아래로 내려찍음 → 0.47초 끝까지 → 0.7초 어깨로. `Cookie_HammerHold`도 같은 손 위치로 다시 | Play Mode(0.02배속 사진): 머리 위 → 앞 아래 |
| A4 머리 닿아야 맞음 | `ToolUser.Sweep`: 0.18~0.48초 동안 매 프레임 "직전 → 지금 망치 머리 위치" 캡슐(반지름 = 머리 반지름 0.48 m)에 처음 닿은 캐릭터 한 명. 부채꼴 판정(`HammerHit`) 삭제 | Play Mode: 머리가 지나는 길의 캐릭터만 골라짐, 옆 길은 0, 괴물 제외 규칙 그대로 |
| C1 글러브 | 양손에 모델 2개(왼손 좌우 뒤집기, 손목 → 주먹 방향), 들고 있는 동안 가드(두 주먹을 어깨 너비로 턱 앞에 — 뒤에서도 보이게), `Cookie_PunchR/L`(0.4초). 첫 주먹 오른손, 1.5초 안에 이어 치면 왼손·오른손 번갈아. 주먹 판정도 주먹 훑기(반지름 0.32 m). 다른 화면에는 요청 B 칸(0 = 오른손, 1 = 왼손)으로 같은 손 | Play Mode: 두 글러브 보임, 오른 주먹(앞으로 0.3 m) → 왼 주먹 |
| D1 한 손 아이템 | 새 Hold 층(오른팔 마스크 `RightArm.mask`) — 한 손 아이템을 든 동안 `Cookie_ItemHold`(가슴 옆 앞). 아이템은 주먹 위에 올려 든다(예전: 위에서 0.12 m 아래를 쥐어 작은 아이템이 손 속에 묻힘). 손에 든 크기: 섬광탄·녹음기 2배, 해체 도구·스케이트·호박·사이렌 함정·모자·콜라 대포 1.5배, 스턴건·물풍선·수리키트 1.2배, 글러브 1.3배 | Play Mode(뒤에서 사진): 섬광탄·스턴건·녹음기·물풍선이 어깨 옆에 보임 |

- 시험: 새 `Request1115Tests` 5개(옆걸음 분류·원투 순서·이동 상태 번호·애니메이터 층/상태/클립·클립 길이와 판정 시각). EditMode 전체 460개 중 459 통과 — 남은 1개는 §70부터 있던 거대 괴물 등장 확률(에셋 100 %, 시험 30 %).
- Play Mode(진저브레드, 오프라인, 기본 쿠키 캐릭터): 망치·글러브·한 손 아이템·옆걸음·몸 돌리기 확인, 콘솔 오류·경고 0. 다른 캐릭터 3종과 두 대 멀티(다른 화면에서 주먹 손·옆걸음이 보이는지)는 아직 확인하지 않음.

### 75.12 후속: 망치가 몸을 뚫음 + 캐릭터별 시험(2026-11-13)

요청: "망치로 내려 찍을 때 몸을 뚫는 현상이 있어. 이것만 고친 후 캐릭터 별로 고쳤던 아이템 하나씩 테스트 진행해줘"

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| F1 | 쿠키 클립 고침: `Cookie_HammerHold`·`Cookie_HammerSwing` 손 위치를 몸 오른쪽 바깥으로(머리 위를 지나지 않고 오른쪽 어깨 옆으로 올렸다 내려찍기) — Blender에서 매 프레임 망치 머리와 머리·몸통 거리 검사 후 내보내기 | ✅ |
| F2 | 큰 머리 캐릭터: `HammerClearance`(새) — 몸 메시에서 목 위 꼭짓점으로 머리 타원체를 재고(캐릭터가 바뀔 때 한 번), 망치 머리·자루가 겹치면 쥔 손을 축으로 머리에서 먼 쪽(바깥·앞)으로 돌린다. 원래 방향에 가장 가까운 트인 방향, 부드럽게 따라가되 아직 머리 속이면 바로. 쿠키는 겹치지 않아 그대로 | ✅ |
| T1 | 캐릭터 5종(쿠키·마카롱·몽블랑·레모네이드·붕어빵) × 망치·글러브·한 손 아이템(섬광탄)·옆걸음/뒷걸음·몸 돌리기 Play Mode 시험 + 사진 | ✅ |
| T2 | EditMode 시험 `HammerClearance_TiltsOnlyWhenHeadIsInTheWay` 추가 | ✅ |

원인
- 쿠키: 예전 클립은 0.22~0.26초에 망치 머리가 정수리 위(몸 축에서 0.17 m)를 지났다 → 손을 오른쪽 바깥으로 옮겨 이제 내려찍기 내내 몸 축에서 0.8 m 이상.
- 다른 4종: 뼈대는 쿠키의 절반 크기(손 높이 0.3~0.4 m)인데 머리는 목(0.8 m)부터 2.0 m까지로 아주 크다. 같은 Humanoid 동작을 쓰면 들기·내려찍기 모두 망치가 머리 속을 지난다 — 클립 하나로는 못 고쳐 코드로 비킨다.
- 덤으로 고친 것: 모델 Transform 크기가 100인 캐릭터는 `BakeMesh(…, true)`가 크기를 두 번 적용해 머리 크기가 0으로 재졌다 → `BakeMesh(…, false)` + 회전·위치만.

| 캐릭터 | 망치(들기·내려찍기, 머리와 겹침) | 글러브(가드 → 오른 → 왼) | 한 손(섬광탄) | 옆걸음·뒷걸음 | 몸 돌리기 |
| --- | --- | --- | --- | --- | --- |
| 쿠키 | 비킴 0°, 겹침 0, 몸 축에서 최소 0.82 m | ✅ | 보임(Hold 층 1.0) | ✅ | 0.5초 뒤 0° |
| 마카롱 | 겹침 0(들기는 바깥으로 약 85° 돌림) | ✅ | 보임 | ✅ | 0° |
| 몽블랑 | 겹침 0 | ✅ | 보임 | ✅ | 0° |
| 레모네이드 | 0.7초 중 한 순간(0.14초) 경계에 살짝 — 사진에선 머리 옆 | ✅ | 보임 | ✅ | 0° |
| 붕어빵 | 겹침 0 | ✅ | 보임 | ✅ | 0° |

- 옆걸음 판정은 "그 순간 속도·몸 방향으로 계산한 기대값"과 비교해 일치(에디터에서 마우스가 움직이면 카메라가 돌아 입력 방향이 바뀌므로 고정 기대값 대신).
- 사진: `sfx_preview/fix_*.png`(쿠키 들기·내려찍기), `h1~h4_*`(4종 망치), `c1~c4_*`, `c0_*`(글러브·한 손·옆걸음).
- 남은 점: 작은 캐릭터에게 망치(손에 든 크기 3배)가 상대적으로 크다 — 판정 범위를 같게 두려고 크기는 그대로 둠. 두 대 멀티 확인은 아직.
- 시험: EditMode 전체 461개 중 460 통과 — 남은 1개는 §70부터 있던 거대 괴물 등장 확률(에셋 100 %, 시험 30 %). 콘솔 오류·경고 0.

### 75.13 옆걸음·뒷걸음 다시(2026-11-13)

요청: "옆뒤로 걷는 동작이 뭔가 발목이 꺾이고, 부자연스럽게 다리가 움직이는거같은데 일반적으로 움직이는거처럼 할 수 없을까?"

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| W1 | 뒷걸음 = 앞으로 걷기 클립 `Cookie_Walking`을 거꾸로 재생(Base 층 `WalkBack` 상태 speed −1, 걷기와 같은 빠르기). 따로 만든 `Cookie_WalkBack`은 쓰지 않음 | ✅ |
| W2 | 옆걸음 2개 Blender 다시: 다리 IK + 발 회전 고정(발바닥 평평·발끝 앞, 발목 꺾임 없음), 무릎 앞으로 굽힘, 두 발 간격이 서 있는 폭(±0.23 m)보다 좁아지지 않는 "벌렸다 모으기" 걸음(가장 넓을 때 ±0.39 m), 발 들기 0.09 m, 엉덩이 살짝 내림·위아래·좌우 흔들림 | ✅ |
| W3 | 다시 가져오기·`ActionLayerBuilder` 다시 실행, 시험 `Request1115Tests` 6/6(뒷걸음 = 걷기 거꾸로 확인 추가), Play Mode(쿠키·마카롱) 오른쪽·왼쪽·뒤 입력 → StrafeRight·StrafeLeft·WalkBack(−1배), 콘솔 오류·경고 0, 사진 `sfx_preview/w76_*`·`w76m_*` | ✅ |

### 75.14 스턴건 팔 꼬임·손에 떠 있음(2026-11-13)

요청: "레이저 건을 들었을 때 팔이 뒤틀려있는 모습과 레이저건이 손에 떠다녀 이를 고쳐줘"

원인
- 한 손 들기 클립 `Cookie_ItemHold`의 팔꿈치가 가슴 가운데(몸 안쪽)에 있었다 → 위팔이 몸을 가로질러 꼬여 보임.
- 한 손 아이템은 "주먹 위에 올려 35° 기울여 든다"(§75 D1, 작은 아이템이 손에 묻히지 않게) → 손잡이가 있는 스턴건은 손잡이 아래 끝이 주먹 위 0.09 m에 떠서 세워져 보였다.

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| G1 | Blender `Cookie_ItemHold` 다시: 팔꿈치는 어깨 아래·옆, 아래팔은 앞으로, 손은 오른쪽 배 앞(총을 낮게 든 자세). 다른 한 손 아이템도 같은 자세 | ✅ |
| G2 | `ItemSO`에 손잡이 점(`useGripPoint`·`gripPoint`, 모델 기준) 추가 — 켜면 그 점을 손이 쥐고, 기울이거나 주먹 위에 올리지 않는다(`HeldItemPresenter`) | ✅ |
| G3 | `Item_StunGun`: 손잡이 점 (0, −0.088, −0.089)(Blender로 잰 손잡이 가운데), 손 위치 보정 (0, −0.01, 0.06) | ✅ |
| T | `Request1115Tests` 7/7(스턴건 손잡이 시험 추가)·`Request1011Tests` 39/39, Play Mode 사진: 들기(앞·옆·뒤)·우클릭 조준·섬광탄 — 총구가 앞을 보고 손잡이가 손 안, 콘솔 오류·경고 0 | ✅ |

- MCP 주소: 새 터널 주소로 `.mcp.json`을 바꿔 `Zoselro/3DTagOfChaos`의 `feature/gameplay-overhaul`에 올림(새 세션은 이 저장소·브랜치로).

### 75.15 캐릭터 5종 아이템 다시 시험(2026-11-13)

요청: "캐릭터별로 아이템 테스트 진행해줘" — §75.12~75.14(망치 머리 비키기·옆걸음·스턴건 손잡이·한 손 자세) 반영 뒤.

| 캐릭터 | 망치(머리와 겹침) | 글러브 가드 → 오른 → 왼 | 섬광탄 | 스턴건(총구 방향·손잡이) | 옆걸음·뒷걸음 | 몸 돌리기 |
| --- | --- | --- | --- | --- | --- | --- |
| 쿠키 | 0, 몸 축에서 최소 0.83 m | ✅ | 보임 | 앞(0,0,1)·손 안 | ✅ | ✅ |
| 마카롱 | 0 | ✅ | 보임 | 앞·손 안 | ✅ | ✅ |
| 몽블랑 | 0 | ✅ | 보임 | 앞·손 안 | ✅ | ✅ |
| 레모네이드 | 0.7초 중 0.13초 한 순간 경계(§75.12와 같음) | ✅ | 보임 | 앞·손 안 | ✅ | ✅ |
| 붕어빵 | 0 | ✅ | 보임 | 앞·손 안 | ✅ | ✅(카메라가 돌아 30° 남은 1회는 시험 중 시점 이동) |

- 덤으로 고침: `Camera_Ctrl` 벽 막힘 검사에서 회전 보간 뒤 방향이 아주 살짝 길이 1이 아니어서 `Assertion failed: IsNormalized(direction)`가 한 번 떴다 → 방향을 정규화. 다시 Play Mode에서 콘솔 오류·경고 0.
- 사진: `sfx_preview/t0~t4_*`(망치·글러브·섬광탄·스턴건·옆걸음).

### 75.16 쿠키 시점 올려다보기 20 %·물풍선 1.5배 빠르게(2026-11-14)

요청: "술래시점이 아닌 시점에서 올려다 보는 각도를 지금보다 20%정도 올려줘 그리고 물풍선 속도도 지금보다 1.5배 더 빠르게 해줘"

| 항목 | 바꾼 것 | 확인 |
| --- | --- | --- |
| 올려다보기 | `Camera_Ctrl.vMinLimit` −7° → −8.4°(쿠키·관전 3인칭 카메라, 술래 1인칭은 그대로) | Play Mode에서 값 −8.4 |
| 물풍선 | `Projectile_WaterBalloon.gravity` 14.2 → 31.95(× 2.25). 같은 각도(20°)에서 속도 × 1.5, 겨눈 자리에 그대로 떨어짐. 미리보기·방장 판정 상한(33.6 → 50.4 m/s)도 같은 값으로 자동 | 12 m 16.3 → 24.4 m/s, 20 m 21.0 → 31.5 m/s. Play Mode 던지기 정상, 콘솔 오류 0 |

- 수색 폭탄은 그대로(20°·중력 14.2). `Request1112ThrowTests.SearchBomb_IsThrownLikeTheBalloon`을 "수색 폭탄 14.2 유지 + 물풍선 1.5배·같은 자리 착지"로 고침 — 11/11 통과.

## 76. AI도 맞음·우클릭 1인칭 조준·물풍선 3개(2026-11-14 계획)

요청:
1. AI한테도 스턴건, 물풍선, 섬광탄을 맞았을 때 적용되도록 수정.
2. 스턴건, 물풍선, 섬광탄은 우클릭을 한 번 눌렀을 때 3인칭에서 0.5초 동안 1인칭으로 전환. 스턴건의 3인칭 조준선은 폐기.
3. 물풍선은 한 번 얻었을 때 3개를 얻을 수 있도록 수정.

> 이 절은 계획만 적는다. 코드는 아직 바꾸지 않았다. 아래 "76.6 확인 질문"에 답을 받은 뒤 구현한다.

### 76.1 지금 코드(읽은 파일)

| 파일 | 지금 하는 일 |
| --- | --- |
| `Escape/ToolUser.cs` | 스턴건: 우클릭을 **누르고 있는 동안** `Aiming`(조준 자세·FOV 0.72배·화면 가운데 십자선 `CreateCrosshair`). 좌클릭이면 카메라 가운데 `SphereCastAll`로 첫 충돌체까지 — `IGameCharacter`만 대상(`ToolUser.cs:239~248`). 물풍선·섬광탄: 좌클릭 → 던지기 동작 → 0.35초 뒤 `ThrowAim.FromCamera`로 카메라 가운데를 겨눠 던짐(`ReleaseThrow`) |
| `Escape/Projectile/ProjectileSystem.cs` | 방장이 투사체를 진행. 물풍선은 처음 닿은 충돌체가 `IGameCharacter`일 때만 그 사람(`DirectTarget`), 섬광탄은 터진 곳 둘레 `CharacterRegistry.All`만(`AreaTargets`) |
| `Escape/EscapeAuthority.cs` | `ToolUse`(스턴건 등) → `ValidTargets`(PhotonView 번호만 검사) → `ToolHit` 이벤트. `Throw`(물풍선·섬광탄)는 횟수·쿨타임·속도 검사 뒤 `AuthorizeSpawn` |
| `Escape/ToolHitReceiver.cs` | 대상 번호를 `PhotonView.Find`로 찾아 `StunReceiver.Stun`(별)·`Trap`(물방울)·`FlashbangFx.Blind`(본인 화면 흰색) |
| `Escape/DecoyPresenter.cs`·`DecoyView.cs` | AI = 쿠키 프리팹의 겉모습 + **트리거가 아닌 CapsuleCollider**(`DecoyPresenter.cs:92`). PhotonView·`IGameCharacter`·`StunReceiver`가 없다 |
| `Escape/DecoyAI/DecoyBrain.cs`·`DecoyRoute.cs` | 방장이 AI마다 경로(`DR_<id>`)를 쓰고 모든 화면이 같은 시각으로 따라간다. `DecoyGait.Idle` + `HoldUntil`로 제자리 서기 가능 |
| `Escape/EscapeState.cs` | `Decoy { Id, Owner, Pos, Yaw, VoiceAt, Seed, CaughtBy, CaughtAt }` — 맞음 상태 칸이 없다(형식 v11) |
| `Camera/Camera_Ctrl.cs`·`MonsterFirstPersonCamera.cs`·`MonsterViewSwitcher.cs` | 쿠키는 3인칭 궤도 카메라만. 1인칭은 괴물 전용(눈 소켓·몸 렌더러 그림자만 남기기) |
| `03. SO/Escape/Tools/Tool_WaterBalloon.asset` | **횟수(charges) = 3** — 상자·바닥에서 얻는 새 아이템은 `NewItem`이 `Tool.Charges`로 채운다(`EscapeAuthority.cs:207`) |

#### 왜 지금 AI는 안 맞나
- AI 충돌체는 캐릭터가 아니라 **벽처럼** 취급된다.
  - 스턴건 광선은 AI 몸에서 "벽에 맞음"으로 멈춘다(`c == null && !isTrigger` → `point = hit.point; break`).
  - 물풍선은 AI 몸에 닿으면 "벽에 닿음"으로 그냥 터진다(`DirectTarget` → `CharacterOf` = null → 0명).
  - 섬광탄 둘레 검사는 `CharacterRegistry`만 돈다.
- 맞혀도 효과를 줄 곳이 없다. AI에는 PhotonView·`StunReceiver`가 없다. 위치도 방장 경로로 정해지므로 화면마다 따로 멈추게 할 수 없다.

#### 물풍선 3개
- 지금도 물풍선 하나를 얻으면 **3번** 던질 수 있다. 상자·무지개 상자·DevGive 모두 `Tool.Charges = 3`으로 채우고, 칸 오른쪽 위 숫자도 3이다.
- 요청의 뜻이 다르면(76.6 Q5) 그에 맞춰 바꾼다.

### 76.2 설계 — ① AI도 맞음(A)

원칙: 진짜 쿠키와 **같은 효과·같은 시간**을 낸다. 판정은 방장이 하고, 모든 화면이 같은 시각표로 보인다.

| 도구 | 쿠키(지금) | AI(새로) |
| --- | --- | --- |
| 스턴건 | 2초 기절 + 별 | 2초 제자리 + 별, 끝나면 하던 일 다시 |
| 물풍선 | 5초 물방울에 갇혀 5 m 떠오름 → 터지고 떨어짐(+0.8초) | 같은 물방울·떠오름. 갇힌 동안 괴물이 잡지 못함 |
| 섬광탄 | 둘레 6 m, 3초 기절 + 본인 화면 흰색 | 둘레 6 m, 3초 제자리 + 별(화면 효과는 없음) |

**A1 대상 번호.**
- `ToolHit`의 `targets`(int[])에 AI를 **음수 `-DecoyId`**로 넣는다.
- PhotonView 번호는 늘 양수(1001~)이므로 겹치지 않는다. 이벤트 형식은 그대로라 옛 클라이언트도 음수는 `PhotonView.Find` 실패로 건너뛴다.

```csharp
// 새 파일 Escape/DecoyHit.cs — AI 대상 번호 규칙(순수 계산, 시험 가능)
public static class DecoyHit
{
    public static int ToTarget(int decoyId) => -decoyId;
    public static bool IsDecoy(int target) => target < 0;
    public static int DecoyId(int target) => -target;
}
```

**A2 쓰는 사람 화면(스턴건).**
- `ToolUser.Use` 스턴건 반복에서 `IGameCharacter`가 없으면 `DecoyView`를 본다.

```csharp
IGameCharacter c = hit.collider.GetComponentInParent<IGameCharacter>();
DecoyView decoy = c == null ? hit.collider.GetComponentInParent<DecoyView>() : null;
...
point = hit.point;
if (decoy != null && decoy.IsHittable && Flat(decoy.transform.position - transform.position) <= tool.Range)
    targets.Add(DecoyHit.ToTarget(decoy.Id));
else if (c != null && ...) targets.Add(c.View.ViewID);
break;
```

**A3 방장 판정 — 스턴건.**
- `EscapeAuthority.ValidTargets`에서 음수 대상은 AI 검사로 보낸다.
  - 상태에 있는지, 잡히는 중(`Caught`)이 아닌지 본다.
  - `manager.Routes.PositionOf(d, now)`가 쓴 사람 기록 위치에서 사거리 + 여유 안인지 본다.
  - 지금 맞음 효과 중이면 갇힘만 덧씌우지 않는다.

**A4 방장 판정 — 투사체.** `ProjectileSystem`에서:
- `DirectTarget`: `CharacterOf(touched) == null`이면 `touched.GetComponentInParent<DecoyView>()` → 그 AI 한 명(물풍선).
- `AreaTargets`: `CharacterRegistry.All`에 더해 `State.Decoys`(잡히지 않은 것)를 `Routes.PositionOf`로 돌며 둘레 안을 넣는다(섬광탄). 수색 폭탄은 지금처럼 AI를 빼서, 진짜 사람만 기침하는 규칙을 유지한다.

**A5 상태(형식 v12).**
- `EscapeState.Decoy`에 `HitKind`(byte: 0 없음, 1 기절, 2 갇힘)·`HitAt`(double)·`HitUntil`(double)을 더한다.
- 방장이 `ToolHit`을 보낼 때 같이 쓴다(`Commit`). 방장이 바뀌거나 늦게 들어온 사람도 같은 상태를 본다.

```csharp
public struct Decoy
{
    ... // 기존 칸
    public byte HitKind;    // 0 = 없음, 1 = 기절(스턴건·섬광탄), 2 = 물풍선에 갇힘
    public double HitAt, HitUntil;
    public bool IsHeldStill(double now) => HitKind != 0 && now < HitUntil;
    public bool IsJailed(double now) => HitKind == 2 && now < HitUntil;
}
```

**A6 방장 AI 두뇌.**
- `DecoyBrain.Think`에서 `IsHeldStill(now)`인 AI는 건너뛴다.
- 맞는 순간 그 AI 경로를 "지금 자리 `DecoyGait.Idle`, `HoldUntil = 남은 시간`"으로 다시 쓴다(`Write(a, …)`). 그래서 모든 화면이 그 자리에 멈춘다.
- 끝나면 `DecideAt = HitUntil`로 하던 일을 다시 고른다. 술래가 가까우면 기존 규칙대로 도망부터.

**A7 모든 화면 — 모습(`DecoyView`).**
- `StunReceiver`를 붙인다(`DecoyPresenter.Template` 또는 `Create`에서 `AddComponent`, `Init(1.9f)`).
- `ToolHitReceiver.Apply`에서 음수 대상은 `DecoyPresenter.TryGetView(id)` → `Stun`/`Trap`을 쿠키와 같은 값으로 부른다.
- 물풍선 떠오름(`WaterTrapMotion`)은 본인 캐릭터를 직접 옮기는 코드라 AI에 맞지 않는다. 그래서 `DecoyView.Tick`이 갇힌 동안 경로 위치에 높이(0 → 5 m → 0)만 더한다. 시각표는 `WaterTrapMotion`과 같게 한다.
- 별·물방울은 `StunReceiver`가 그대로 그린다.

**A8 괴물이 잡기.**
- 갇힌 AI는 진짜 쿠키처럼 잡지 못한다.
  - 화면: `DecoyView.IsCatchable`에 `!jailed`를 넣는다.
  - 방장: `DecoyCatch`에서 `d.IsJailed(now)`면 거절한다.
- 기절(스턴건·섬광탄)은 쿠키와 같게 잡을 수 있다.

### 76.3 설계 — ② 우클릭 0.5초 1인칭 조준(F)

해석(76.6 Q1·Q2에서 확정): 스턴건·물풍선·섬광탄을 든 채 **우클릭을 한 번 누르면** 조준 모드로 들어간다. 이때 카메라가 3인칭 자리에서 머리(눈) 자리로 **0.5초 동안 부드럽게** 옮겨 1인칭이 된다. **다시 우클릭**하면 0.5초 동안 3인칭으로 돌아간다. 조준 중 좌클릭으로 쏘기·던지기.

| 단계 | 내용 |
| --- | --- |
| F1 새 `Camera/CookieAimCamera.cs` | Main Camera에 `Camera_Ctrl`과 함께 붙는다. 0~1 섞음 값(`blend`)을 0.5초에 걸쳐 올리고 내린다. 카메라 위치·회전 = `Lerp(3인칭 결과, 눈 위치·같은 시선, blend)`. 시선 회전(가로·세로)은 `Camera_Ctrl`의 값을 그대로 이어 받아, 전환 중에도 겨눈 방향이 튀지 않게 한다. 1인칭 근접 클립 0.1 m(괴물 카메라와 같은 이유) |
| F2 눈 위치 | 쿠키 프리팹·캐릭터 4종 모두 `Animator.GetBoneTransform(Head)`에서 앞 0.12 m·위 0.05 m(큰 머리 캐릭터는 머리 메시 밖으로 나가도록 `HammerClearance.MeasureHead` 결과의 앞쪽 끝을 쓴다) |
| F3 내 몸 숨기기 | 1인칭이 된 뒤(blend > 0.7)에는 본인 화면에서만 몸 렌더러를 "그림자만"으로 바꾼다(`MonsterViewSwitcher`와 같은 방식, `CharacterModelSwap.BodyRenderers`). 든 아이템(`HeldItemPresenter` 모델)은 보인다 — 화면 오른쪽 아래에 총·물풍선이 보이게 |
| F4 `ToolUser` | `Aiming`을 "누르고 있는 동안"에서 **켜고 끄기(우클릭 `CameraRotatePressed`)**로 바꾼다. 대상: 스턴건·물풍선·섬광탄(`ToolKind`). 칸을 바꾸거나 기절·갇힘·메뉴 열림·아이템이 없어지면 자동으로 끈다. FOV 확대(0.72배)는 1인칭과 겹치므로 0.85배로 줄인다(또는 없앤다 — Q4) |
| F5 십자선 폐기 | `CreateCrosshair`·`crosshair` 필드·켜고 끄는 코드를 지운다(요청 "3인칭 조준선 폐기"). 1인칭에서 겨눌 점이 없으면 맞히기 어려우므로, 1인칭일 때만 화면 가운데 **작은 점 하나**를 남길지 Q3로 묻는다 |
| F6 던지기 | 물풍선·섬광탄은 지금처럼 카메라 가운데로 던진다(`ThrowAim.FromCamera`). 1인칭이면 손 위치가 카메라 바로 앞이므로 `cameraToOrigin`(카메라 → 손 깊이)이 작아진다. 계산은 그대로 맞는다. 조준하지 않고 좌클릭했을 때 던질지는 Q2 |
| F7 다른 화면 | 1인칭은 본인 화면만. 다른 사람에게는 지금처럼 조준 자세(`PlayerActionPose.SetAiming` — 스턴건만 동기화 중)를 보인다. 물풍선·섬광탄 조준 자세는 새로 만들지 않고 몸이 조준 쪽을 보는 것(`FaceAim`)만 |

```csharp
// CookieAimCamera(뼈대) — Camera_Ctrl.LateUpdate 뒤에 돈다(스크립트 실행 순서 +10)
public class CookieAimCamera : MonoBehaviour
{
    public const float BlendSeconds = 0.5f;
    private float blend;           // 0 = 3인칭, 1 = 1인칭
    public bool Want;              // ToolUser가 켜고 끈다
    private Transform eye;
    private void LateUpdate()
    {
        blend = Mathf.MoveTowards(blend, Want ? 1f : 0f, Time.deltaTime / BlendSeconds);
        if (eye == null || blend <= 0f) return;
        float k = Mathf.SmoothStep(0f, 1f, blend);
        Vector3 firstPerson = eye.position;
        transform.position = Vector3.Lerp(transform.position, firstPerson, k); // Camera_Ctrl이 정한 3인칭 자리에서 눈으로
        // 회전은 Camera_Ctrl의 시선을 그대로 — 겨눈 방향 유지
    }
}
```

### 76.4 설계 — ③ 물풍선 3개(B)
- 지금 횟수 3은 유지한다.
- Q5 답에 따라:
  - **(a) 지금 그대로(3번 던짐)면:** 바꿀 것 없음. 확인 시험만 넣는다.
  - **(b) "3번 쓰는 물풍선 1개"가 아니라 칸 하나에 물풍선 3개가 쌓여 보이고, 줍는 만큼 늘어나게(+3, 최대 9)면:**
    - `EscapeAuthority`의 줍기(`PickUp`, `EscapeAuthority.cs:527`)에서 같은 칸에 이미 물풍선이 있으면 `Charges += Tool.Charges`(상한 `MaxStack`)로 합친다. 새 칸을 쓰지 않는다.
    - `ToolSO`에 `stackable`·`maxStack`을 더하고, 물풍선만 켠다.
  - **(c) 손에 3개가 보이게:** `HeldItemPresenter`에서 남은 횟수만큼 물풍선 모델 1~3개를 손에 겹쳐 놓는다.

### 76.5 단계·시험

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| R0 | 코드 조사·계획(이 절) | ✅ |
| R1 | 확인 질문 Q1~Q7(76.8) | ✅ |
| A1~A4 | AI 대상 번호·스턴건 광선·투사체 직격/둘레·방장 검사 | ✅ |
| A5~A6 | ~~상태 v12~~ → 방장 경로(제자리 Idle 경로)·방장 갇힘 기록으로 대신(76.9)·방장 두뇌 제자리 → 도망 | ✅ |
| A7~A8 | AI 별·물방울·떠오름 모습, 갇힌 AI 잡기 막기 | ✅ |
| F1~F3 | `CookieAimCamera`(0.5초 섞기·눈 위치·내 몸 숨기기) | ✅ |
| F4~F7 | 우클릭 켜고 끄기(3종), 십자선 폐기, 던지기 확인 | ✅ |
| B1 | 물풍선 3개(Q5 답대로) | ✅ |
| T | EditMode: `DecoyHit` 번호 규칙, v12 직렬화 왕복, 투사체 둘레에 AI 포함·수색 폭탄은 AI 빼기, 조준 켜고 끄기 상태 전이, 섞기 0.5초. Play Mode: 오프라인에서 AI에게 스턴건·물풍선·섬광탄(별·물방울·떠오름·멈춤·다시 움직임), 갇힌 AI를 괴물이 못 잡음, 우클릭 → 0.5초 1인칭 → 다시 우클릭 3인칭(사진), 캐릭터 5종 눈 위치 | ✅ (76.9 — v12는 쓰지 않아 해당 없음) |
| DOC | 결과·README | ✅ |

### 76.6 확인 질문

- **Q1 우클릭 방식:**
  - (가) 한 번 누르면 조준을 켜고, 다시 누르면 끈다(토글, 추천).
  - (나) 누르고 있는 동안만 1인칭(지금처럼), 전환에만 0.5초.
  - (다) 한 번 누르면 0.5초 동안만 1인칭이었다가 저절로 3인칭으로 돌아온다.
- **Q2 조준 없이 좌클릭:**
  - (가) 물풍선·섬광탄은 조준 없이도 지금처럼 던지고, 스턴건만 조준해야 쏜다(추천).
  - (나) 셋 다 조준해야만 쓴다.
- **Q3 1인칭 가운데 점:** 3인칭 십자선은 없애고, 1인칭일 때 화면 가운데 작은 점 하나는 둘까요(추천: 둔다)?
- **Q4 확대:** 조준할 때 지금의 약간 확대(0.72배)를 유지할지, 1인칭이니 없앨지(추천: 0.85배로 약하게).
- **Q5 물풍선 3개:** 지금도 한 번 얻으면 3번 던질 수 있습니다(칸 숫자 3). 원하시는 것은?
  - (a) 지금 그대로 확인만.
  - (b) 물풍선을 또 주우면 같은 칸에 +3씩 쌓이게(최대 9).
  - (c) 손에 물풍선 3개가 보이게.
- **Q6 AI 섬광탄:** AI가 섬광탄에 맞으면 3초 제자리(별) — 괜찮은지, 아니면 맞은 뒤 반대쪽으로 도망치게 할지.

### 76.7 위험과 주의
- **상태 형식 v12:** 방 안의 모든 클라이언트가 같은 빌드여야 한다(버전 확인 `Application.version` 그대로).
- **AI 떠오름:** 경로 위치 + 높이 보정만 한다. 바닥 검사(0.2초마다)와 겹치지 않게, 갇힌 동안은 바닥 보정을 멈춘다.
- **1인칭 시야:** 큰 머리 캐릭터 4종은 머리 메시가 시야를 가릴 수 있다 → F3에서 머리까지 그림자만으로 바꾼다.
- **규칙:** Play Mode 중 업로드·컴파일 금지. 코드에 한국어는 주석만. `3DTagOfChaos` git은 건드리지 않는다(바뀐 파일 목록만 알린다).

### 76.8 확인 답(2026-11-14)

| 질문 | 답 | 반영 |
| --- | --- | --- |
| Q1 우클릭 방식 | 기본 (가) 한 번 누르면 켜고 다시 누르면 끔. (나) "누르고 있는 동안"은 설정에서 고를 수 있게 | F4: `GameSettings`(PlayerPrefs)에 조준 방식(토글/누르고 있기) — 설정 메뉴 조작 탭에 항목 하나. 문구는 `EscapeTextsSO`/설정 텍스트 에셋 |
| Q2 조준 없이 좌클릭 | 물풍선·섬광탄은 조준 없이도 지금처럼 던짐. 우클릭하면 에임(가운데 점)이 생기고 그걸로도 던짐. 스턴건은 조준해야 쏨(지금 그대로) | F4·F6 |
| Q3 1인칭 가운데 점 | 둔다 — 3인칭 십자선은 지우고 1인칭일 때만 작은 점 | F5 |
| Q3-2 던지기 조준 | 가운데 점만(점선 궤적 없음) | F5 |
| Q4 확대 | 0.85배로 약하게 | F4 |
| Q5 물풍선 | 지금 그대로(얻으면 3번) — 확인 시험만 | B1 |
| Q6 AI 섬광탄 | 3초 기절(별) 뒤 도망 | A6 |
| Q6-2 AI 스턴건·물풍선 | 세 가지 모두 효과가 끝나면 쓴 사람 반대쪽으로 도망(기존 `Flee` 경로, 지친 규칙 그대로) | A6: 맞은 AI에 `FleeFrom = 쓴 사람 위치`를 남기고 `HitUntil`에 `Flee` 시작 |
| Q7 내 AI | 모든 AI가 맞음(내 AI도) | A2·A4: 주인 검사 없음(던진 사람 본인 몸만 제외 — 지금 그대로) |

- 76.5 단계표 R1 → ✅.

### 76.9 결과(2026-11-14)

**설계에서 바뀐 점**

- A5 상태 v12 칸은 만들지 않았다. 그 대신 방장 두뇌가 맞은 AI에게 **제자리 Idle 경로**(`DecoyBrain.OnHit`)를 써서 모든 화면이 멈춰 서게 한다. 방장은 갇힘이 풀리는 시각을 `EscapeAuthority.decoyJailedUntil`에 적어 잡기 요청을 막는다(`DecoyCatchRejected`).
- 별·물방울·떠오름은 ToolHit을 받은 모든 화면이 AI의 `StunReceiver`로 그린다.
- 결과: 저장 형식이 바뀌지 않아 옛 방과도 호환된다.

**고친 문제(구현 중 발견)**

- 방장의 `lastPositions`는 늦을 수 있다. 그래서 사거리 검사는 쏜 사람의 지금 몸 위치로 한다.
- 도망길을 못 찾으면 0.2초 간격으로 최대 3초까지 다시 찾는다.

**Play Mode(오프라인 GingerbreadVillage, 실제 `ToolUser.Use` 경로)**

| 도구 | 흐름 | 결과 |
| --- | --- | --- |
| 스턴건 | 광선 → 대상 `-7` → 방장 유지 → `OnHit`(2초) → 받는 쪽 `Stun` | 2초 기절·제자리 → 바로 Run 경로로 쓴 사람 반대쪽 도망 ✅ |
| 물풍선 | 투사체 직격, 1명 | 갇힘(`jailed=True`)·5 m 떠오름(y=5.00)·`catchable=False`. 풀린 뒤 떨어지고 도망 ✅ |
| 섬광탄 | 2초 뒤 터짐, 둘레 | 3초 기절 → 도망 ✅ |

- 우클릭 조준 켜짐: 0.5초 섞기 뒤 `Blend=1`. 시야각 60 → 51(0.85배). 가운데 점이 켜지고 위로 넓게 보기도 켜진다 ✅
- 설정 조작키 탭에 **"조준 방식"** 줄이 있다. 버튼을 누를 때마다 "우클릭 한 번(켜기/끄기)"과 "누르고 있는 동안"이 바뀌고 저장된다 ✅
  - 처음에는 조작키 목록 마지막 줄과 겹쳤다. 목록 아래 끝을 줄 위로 올려 고쳤다.
- 물풍선을 한 번 얻으면 칸에 3이 표시된다 ✅
- 시험 중 착각 하나: MCP 호출 한 번이 약 3.5초 걸려 "0.3초 뒤" 측정이 실제로는 3초 뒤였다. 동작 오류가 아니었다.

**확인하지 못한 것**

- 갇힌 AI를 괴물이 잡으려 할 때 방장이 거절하는 장면은 실제로 보지 못했다. 오프라인 방에 괴물이 없었다. 코드 경로(`DecoyCatch` → `decoyJailedUntil`)와 `catchable=False`까지만 확인했다.
- 실제 두 사람 화면 동기화는 시험하지 못했다. 쓰는 코드는 모든 화면이 같다.

**EditMode**

- `Request1116Tests` 10/10 통과.
- 전체 472개 중 471개 통과. 실패 1개는 `Request1107Tests.Settings_HaveModelClipsAndSlimeCharacter`다.
  - `GiantSettings.SpawnChance`가 1.0이고, 시험은 0.3을 기대한다.
  - 이번 작업에서 바꾼 값이 아니다(시험용으로 바꿔 둔 값으로 보인다). 손대지 않았다.

## 77. FPS처럼 보이는 1인칭 조준 + 다른 사람에게 보이는 쏘기·던지기 동작(2026-11-14)

요청: 오버워치처럼 1인칭에서 손과 든 아이템이 오른쪽 아래에 보이게. 상대 화면에서는 가만히 서서 쏘는 것처럼 보이지 않게.

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| FP1 | `CookieFirstPersonArms`: 몸 메시에서 위팔 두 개와 그 아래 뼈(아래팔·손·손가락)에 붙은 삼각형만 골라 팔 메시를 만든다(`MonsterFirstPersonLimbs` 방식). 본인 1인칭에서만 켠다. 캐릭터 모델을 바꾸면 다시 만든다(옛 쿠키 몸 팔이 남던 버그를 고침) | ✅ |
| FP2 | 눈 자리 = 머리 뼈에서 뒤 0.3·위 0.15·왼쪽 0.08 m. 사진 네 장을 비교해 골랐다 — 두 손과 스턴건이 화면 오른쪽 아래 | ✅ |
| FP3 | 물풍선·섬광탄의 1인칭: 던지기 준비는 팔을 머리 위로 젖혀 손이 화면에 안 보인다. 그래서 본인 1인칭에서만 두 손을 앞으로 모으고, 풍선을 오른손 앞에 0.55배로 든다. 다른 화면은 아래 TP1 | ✅ |
| FP4 | 가운데 점 8 px + 어두운 테두리, 1080p 기준 크기 고정 | ✅ |
| TP1 | 3인칭 조준 자세: 스턴건 = StunAim(두 손 겨눔), 물풍선·섬광탄 = Throw 동작을 팔 젖힌 순간(정규화 0.28)에 멈춘 "던지기 준비". 던지면 Throw를 끝까지 재생 | ✅ |
| TP2 | 스턴건 반동: 0.18초 동안 팔(14°)·가슴(4°)을 위로 튕긴다(애니메이션 뒤, 든 아이템보다 먼저). 본인은 쏠 때, 다른 화면은 ToolHit을 받을 때 | ✅ |
| TP3 | 조준 동기화: 예전에는 스턴건만(`ToolUser.Aiming`) 보냈다. 이제 세 도구 모두(`ToolUser.AimView`) 보낸다. 자세 모양은 각 화면이 든 아이템으로 정한다(`HeldItemPresenter` → `SetThrowAim`) | ✅ |
| T | EditMode(`Request1116Tests`): 반동 곡선, 준비 시각 < 손 떠나는 시각, 팔 뼈 고르기. Play Mode 사진: 캐릭터 5종 × 스턴건·물풍선 1인칭/3인칭, 반동 전후 | ✅ |

바꾼 파일:

- 새 파일: `Camera/CookieFirstPersonArms.cs`
- `Camera/CookieAimCamera.cs`
- `Unit/PlayerActionPose.cs`
- `Escape/HeldItemPresenter.cs`
- `Escape/ToolUser.cs`
- `Escape/ToolHitReceiver.cs`
- `Unit/HideOrSeekPlayer.cs`

### 77.1 후속(2026-11-14): 1인칭에서도 던지기 동작 유지

- 사용자: 물풍선·섬광탄을 들고 우클릭하면, 1인칭으로 넘어가는 순간 스턴건 자세로 바뀐다. 던지는 동작이 계속 보여야 한다.
- 원인: FP3가 본인 1인칭에서만 StunAim 자세를 쓰게 했다.
- 고침: 1인칭에서도 던지기 준비 자세(Throw 0.28)를 유지한다. 풍선도 손에 원래 크기로 든다.
- 바꾼 파일: `PlayerActionPose.cs`, `HeldItemPresenter.cs`
- Play Mode(1인칭 Blend=1):
  - 조준: ThrowReady
  - 던짐: Throw
  - 끝: 다시 ThrowReady(StunAim으로 가지 않음) ✅
- 사용자가 쿠키 시점 올려다보기 한계를 −25°로 바꿈(`Camera_Ctrl.vMinLimit`). 확인함.

## 78. 몸 회전 부드럽게·호박 마차 층 유지·콜라 대포 지하 버그·진저브레드 지하 바닥 구멍(2026-11-14 계획)

요청(2026-11-14):

- ① 키 방향으로 몸이 한 번에 휙 돈다(0·90·180·−90°처럼 보임). 0~360° 사이를 거쳐 돌게(이전 답의 1번 = 부드러운 회전).
- ② 진저브레드 마을에서 호박 마차를 지상에서 쓰면 지상의 무작위 자리로, 지하에서 쓰면 지하의 무작위 자리로.
- ③ 진저브레드 지하에서 콜라 대포가 써지지 않는다.
- ④ 맵 바닥이 뚫려 보인다(받은 사진: 지하 보라 타일 끝과 동굴 벽 사이가 검다).

> 이 절은 계획만 적는다. 코드는 아직 바꾸지 않았다.
> 원인은 Unity 에디터·Play Mode에서 직접 재고 확인했다(아래 "확인한 값").

### 78.1 ① 몸 회전 — 지금 코드

- `Unit/HideOrSeekPlayer.cs`
  - 570~574행: `moveDir = PlayerInput.CameraRelativeMove(cam)`가 그대로 `rotation` → `lookDir`이 된다.
  - 717행: `rb.MoveRotation(Quaternion.LookRotation(lookDir))` — 한 물리 스텝 만에 목표 방향으로 돈다.
- `Monster/MonsterController.cs` 347행: 3인칭 술래도 `rb.MoveRotation(Quaternion.LookRotation(moveInput))`로 같은 방식이다.
- `Core/PlayerInput.cs` 45~51행
  - 키 입력은 눌림 1, 안 눌림 0이다.
  - 그래서 카메라 정면 기준 8방향만 나온다. 키 하나만 누르면 정확히 0/90/180/−90°다.
- 이미 부드러운 것: 우클릭 조준 중 `HideOrSeekPlayer.cs:715` `RotateTowards(..., AimMotion.AimTurnDegreesPerSecond * dt)`.
- 몸 방향을 판정에 쓰는 곳을 찾아보았다. 잡기 판정은 거리로 재므로 몸 방향을 쓰지 않는다. 몸 방향은 아래처럼 모습에만 쓴다.
  - `CookieLifeStatePresenter.cs:200`·`DecoyView.cs:267`: 들린 몸을 놓는 방향
  - `PlayerGrabController.cs:101`: 내려놓는 자리
  - 결과: 회전이 조금 늦어도 판정은 바뀌지 않는다.

**설계**

| 단계 | 내용 |
| --- | --- |
| R1 | 공용 규칙 `MoveTurn`(새 파일 `Core/MoveTurn.cs`) 하나를 만든다. 값은 `DegreesPerSecond = 720f`(180° = 0.25초), 함수는 `Step(Quaternion from, Vector3 lookDir, float dt) => RotateTowards(from, LookRotation(lookDir), DegreesPerSecond·dt)`. |
| R2 | 쿠키 717행을 `rb.MoveRotation(MoveTurn.Step(rb.rotation, lookDir, Time.fixedDeltaTime))`로 바꾼다. 회피(Ctrl) 중에는 지금처럼 즉시 돈다(`isDodge`면 그대로). |
| R3 | 술래 347행도 같게 바꾼다. 아래는 지금 그대로 둔다. ① 1인칭(`viewSwitcher.IsFirstPerson` → `YawRotation`) ② 돌진 준비(324행 `dashWindupForward`) ③ 돌진 중 |
| R4 | 이동 방향(속도)은 지금처럼 키를 누르는 순간 바뀐다. 몸이 도는 모습만 바뀐다. 회전은 원래 동기화되므로 다른 화면도 부드럽게 보인다. |

### 78.2 ② 호박 마차 — 지금 코드

- 탈 때 도착지를 고르는 곳: `EscapeAuthority.CarriageBoard`(968행) `manager.TryRandomMapPoint(...)`
- `EscapeManager.TryRandomMapPoint`(636행)
  - 높이 30 m에서 아래로 `SnapToGround` → 가장 높은 면을 잡는다.
  - `point.y > 20` 이면 버리고 30번까지 다시 고른다.
  - 진저브레드는 지상 바닥(y 0)이 지하(y −36) 위를 덮고 있어 늘 지상만 나온다.
- 걸어 갈 수 있는지는 `IsWalkableFromSpawn`이 쿠키 스폰(지상) → 도착지 NavMesh 길로 확인한다.
  - 지하 자리 5곳을 재 보니 1곳이 실패했다. 나선 계단을 지나는 긴 길이라 그렇다.

**설계**

| 단계 | 내용 |
| --- | --- |
| P1 | `EscapeManager.TryRandomPointOnLevel(System.Random, Vector3 near, out Vector3)`를 새로 만든다. 무작위 xz에서 `near.y + 12 m`부터 아래로 `TryGroundBelow`(시작 높이 위는 보지 않음)로 바닥을 찾는다. 받아들이는 조건은 셋이다. ① `|바닥.y − near.y| ≤ 8 m` ② 술래방 밖·캐릭터가 끼지 않음 ③ `near`에서 걸어서 이어짐. 60번까지 시도한다. |
| P2 | 걸어서 이어지는지는 스폰이 아니라 마차를 부른 자리(`c.Pos`, 이미 걸어 들어온 곳)에서 잰다. `IsWalkableFrom(anchor, feet)`를 `IsWalkableFromSpawn`에서 떼어 낸다(지금 함수는 anchor = 스폰으로 그대로 둔다). |
| P3 | `CarriageBoard`: 마차 자리 위가 막혀 있고(`TryCeilingAbove`, ③의 고친 함수) `c.Pos.y < −5 m`(`RoofMarker.UndergroundBelow`와 같은 기준)이면 지하로 보고 P1을 쓴다. 그 밖(지상, 한 층짜리 맵)은 지금 `TryRandomMapPoint` 그대로다. 결과: 다른 맵은 바뀌지 않는다. |
| P4 | 지하에서 자리를 못 찾으면 탑승을 거절한다(지금과 같다 — 마차는 그대로 있고 다시 E 가능). 로그에 이유를 남긴다. |
| P5 | 받는 쪽(`PumpkinCarriageView`)은 `Dest`로 옮기기만 하므로 바꿀 것이 없다. 이동 검사 예외(`moveExemptUntil`)도 그대로다. |

### 78.3 ③ 콜라 대포 지하 — 원인(재현함)

- 지하에서 설치(`VehicleSpot.TryFind`)는 된다. 지하 65/67곳에서 설치 자리를 찾았다.
- 그런데 **E로 타서 쏠 때** 방장의 `TryCannonLanding`(1060행)이 내릴 곳을 못 찾아 거절한다.

| 층 | 착지 성공 |
| --- | --- |
| 지상 | 256/260 |
| 지하 | 21/260 |

- 원인: `EscapeManager.CeilingAbove`(747행)는 천장이 없으면 **0**을 돌려준다. 진저브레드 지하의 천장(= 지상 바닥 충돌체)은 **정확히 y 0.0**에 있다.
  - 그래서 `TryCannonLanding`의 `ceiling > 0f`가 거짓이 되어 "천장 없음"으로 본다.
  - 바닥을 지상 위 +7 m에서 찾게 되고, 지상 바닥(y 0)이 잡혀 "너무 높음"으로 모두 걸러진다(§69 E3에서 고친 것이 이 경우를 놓쳤다).
  - 성공한 21번은 위에 지상 소품이 있어 천장이 0.1 m로 잡힌 곳뿐이다.
- 같은 문제가 하나 더 있다. 날아가는 곡선(`ColaCannonRules.FlightPoint` 107행 `if (ceiling > 0f)`)도 천장 0을 "없음"으로 본다. 그래서 착지를 고쳐도 대포가 천장(지상 바닥)을 뚫고 올라갔다 내려오는 모습이 된다.
- `RoofMarker.cs:49`도 `CeilingAbove`를 쓴다. 지하 건물 지붕 표시는 천장이 y 0이면 "없음"으로 본다(같이 고친다).

**설계**

| 단계 | 내용 |
| --- | --- |
| C1 | `EscapeManager.TryCeilingAbove(Vector3 pos, float maxUp, out float y)`(bool)를 새로 만든다. 천장 높이가 0이어도 "있음"과 "없음"을 가른다. `CeilingAbove`는 이것을 부르는 옛 이름으로 남기거나 쓰는 곳을 모두 바꾼다. |
| C2 | `TryCannonLanding`: `TryCeilingAbove`로 바꾼다. 천장이 있으면 `probe.y = min(mouth.y + 40, ceiling − 0.6)`. |
| C3 | 상태의 `Cannon.Ceiling`은 그대로 float 한 칸이다. "없음"을 0이 아니라 `ColaCannonRules.NoCeiling = float.PositiveInfinity`로 둔다. `FlightPoint`는 `!float.IsPositiveInfinity(ceiling)`일 때만 천장 아래로 낮춘다. 저장 형식(바이트 수)은 같다. 같은 빌드끼리만 들어오므로(§71 V1 버전 확인) 옛 클라이언트 문제는 없다. |
| C4 | `RoofMarker.cs:49`도 `TryCeilingAbove`로 바꾼다. |

### 78.4 ④ 진저브레드 지하 바닥 구멍 — 원인(확인함)

- 지하 바닥은 두 가지로 되어 있다.
  - 충돌체 `Floor`: y −36. 보이지 않는다. 반 폭은 `UgFloorHalf` = 135 m라 다 덮는다.
  - 보이는 바닥: 1 m 타일 메시 `Tiles_U_*`
- 타일은 `Editor/Maps/GingerbreadVillageMapBuilder.cs`의 `BuildTiles`(874행)가 만든다. 이 반복문이 원인이다.
  ```csharp
  int count = Mathf.CeilToInt(MapRadius + 1f);          // 지상 반지름 100 → 101
  for (int ix = -count; ix < count; ix++) for (int iz = -count; iz < count; iz++) { ... 지상 ... 지하(r ≤ UgRadius+1 = 106, 출구 굴 r < 117) ... }
  ```
  - 지하 반지름(`UgRadius` = 105)과 출구 굴(117 m까지)이 지상(100 m)보다 크다. 그런데 칸을 |x|, |z| < 101 안에서만 돈다.
  - 그래서 **|x| 또는 |z|가 101 m를 넘는 곳에는 지하 타일이 하나도 없다.** 네 방향(북·동·남·서) 큰길 끝, 그리고 동굴 벽(105.5 m)까지와 출구 굴 안이 그렇다.
  - 충돌체는 있어 걸을 수는 있지만 보이는 바닥이 없어 검게 뚫려 보인다.
  - 위에서 찍은 사진(`sfx_preview/ug_floor_hole_north.png`)에서 북쪽 타일이 z 101에서 끝나고 그 뒤가 비었다. 타일 조각 경계도 모두 ±101에서 끝난다(에디터에서 잼).
- 지상은 반지름 100이라 해당 없다.

**설계**

| 단계 | 내용 |
| --- | --- |
| F1 | `BuildTiles` 반복 범위를 `CeilToInt(Mathf.Max(MapRadius, UgRadius + 12f) + 1f)`로 넓힌다. 다음에 맵을 다시 만들 때도 안 생기게 한다. |
| F2 | 맵 전체를 다시 만들지는 않는다. 건물·소품·NavMesh가 다시 배치되는 위험이 있다. 대신 **빠진 지하 타일만 덧붙이는 에디터 메뉴** `GingerbreadVillageMapBuilder.PatchUndergroundTiles()`를 만든다. 지금 씬의 `Tiles_U_*`가 덮는 칸을 빼고 남은 칸만 같은 규칙(종류·재질·1 m·회전)으로 새 메시 `Tiles_U_*_Patch`를 만든다. 지하 `Tiles` 묶음 아래에 넣고 씬을 저장한다. |
| F3 | 확인 방법: ① 위에서 다시 찍어 빨간 빈칸이 없는지 본다(네 출구 끝·굴 안). ② Play Mode에서 그 자리에 서서 사진을 찍는다. ③ 충돌체·NavMesh·조명은 바꾸지 않는다. |

### 78.5 단계·시험

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| R0 | 코드 조사·재현·계획(이 절) | ✅ |
| R1~R4 | 몸 회전 720°/초(쿠키·술래 3인칭, 회피·돌진 준비·1인칭 술래 제외) | ✅ (78.9) |
| P1~P5 | 호박 마차 같은 층 무작위(지하면 지하, 걸어서 이어짐은 마차 자리에서) | ✅ |
| C1~C4 | 천장 0과 "없음" 구분(`TryCeilingAbove`·`NoCeiling`) — 콜라 대포 지하 착지·비행 곡선·지붕 표시 | ✅ |
| F1~F2 | 지하 타일 범위 고침 + 빠진 칸만 덧붙이기 | ✅ |
| T | EditMode와 Play Mode 시험(아래) | ✅(회전 제외) |
| DOC | 결과·README | ✅ |

T 단계 시험 내용:

- EditMode
  - `MoveTurn.Step`: 180°를 0.25초에, 한 스텝에 4.8°보다 많이 돌지 않음
  - `FlightPoint`: 천장 y 0이면 곡선 꼭대기가 0 − 여유 아래, `NoCeiling`이면 원래 높이
  - `TryRandomPointOnLevel`: 층 판정 계산
  - 진저브레드 씬: 지하 타일이 |x|·|z| 101~105 칸과 출구 굴을 덮음
- Play Mode(진저브레드 오프라인)
  - 90°·180° 돌 때 매 프레임 각도 기록(쿠키·술래)
  - 호박 마차: 지상 10번 → 모두 지상 / 지하 10번 → 모두 지하, 걸어서 이어짐
  - 콜라 대포: 지하 여러 자리 × 4방향 착지 성공률(목표: 지상과 비슷하게 95 % 이상), 날아가는 동안 천장 아래
  - 바닥: 네 출구 끝 사진

### 78.6 확인 질문

- Q1. 몸 회전 빠르기: 초당 720°(뒤돌기 0.25초)로 할까요? 더 빠르게(1080°, 0.17초) 또는 느리게(540°, 0.33초)도 됩니다.
- Q2. 호박 마차 지하 도착지: 지하 어디든(지하 건물 안 포함, 걸어서 갈 수 있는 곳) 무작위로 할까요? 아니면 건물 밖 길·광장만으로 할까요?
- Q3. 바닥 구멍은 맵을 통째로 다시 만들지 않고 빠진 지하 타일만 덧붙이는 방식(F2)으로 할까요? 다시 만들면 건물·소품 배치와 NavMesh가 바뀔 수 있어 권하지 않습니다.
- Q4. 나선 계단(지상↔지하 경사로) 위에서 호박 마차를 쓰면, 서 있는 높이가 −5 m보다 낮으면 지하, 높으면 지상으로 보면 될까요?

### 78.7 확인한 값(2026-11-14 에디터·Play Mode)

- 콜라 대포
  - 지하 무작위 67곳 중 설치 자리 찾음 65곳
  - E 착지 성공: 지상 256/260, 지하 21/260
  - 실패 예: (−6, −36, 20) 북쪽 — 천장 0, 시작 높이 7.1 m → 모든 거리에서 지상 바닥(0.0)이 잡혀 "너무 높음"
- 천장: 지하에서 위로 쏘면 지상 바닥 충돌체에 y 0.0으로 닿는다.
- 지하 타일 조각: x·z 범위가 모두 −101~101 안
- 동굴 벽: 반지름 105.5 m

### 78.8 확인 답·결과(2026-11-14)

**확인 답**

- 회전(R): 아직 고치지 않는다.
- Q2: 지하 건물 안 포함, 걸어서 갈 수 있는 곳.
- Q3: 빠진 타일만 덧붙이기.
- Q4: −5 m 기준 그대로.

**원인 정정(C)**

- 실제로는 천장이 y 0에서 "잡혀서" 0이 된 것이 아니었다. 지하에서 **위로 쏜 광선이 지상 바닥 충돌체(한 면짜리)를 그냥 뚫고 지나가** 아무것에도 닿지 않았다.
  - 그래서 `CeilingAbove`가 "없음"(0)을 돌려주었다.
  - 결과(착지 시작 높이가 지상 위가 되어 모두 걸러짐)는 같았다.
- 고침: `TryCeilingAbove`가 위로 쏘기와 함께 **위에서 아래로도 쏘아**, 그 자리 위에 있는 가장 낮은 면을 천장으로 본다.
  - "없음"을 0이 아니라 무한대(`ColaCannonRules.NoCeiling`)로 둔다.
  - 착지(`TryCannonLanding`)·날아가는 곡선(`FlightPoint`)·지하 건물 지붕 표시(`RoofMarker`)가 모두 이것을 쓴다.

**바꾼 파일**

- `Escape/EscapeManager.cs` — `TryCeilingAbove`·`IsLowerLevel`·`TryRandomPointOnLevel`·`IsWalkableFrom`
- `Escape/EscapeAuthority.cs` — `CarriageBoard` 같은 층, `TryCannonLanding`
- `Escape/ColaCannonRules.cs` — `NoCeiling`·`HasCeiling`
- `Escape/RoofMarker.cs`
- `Editor/Maps/GingerbreadVillageMapBuilder.cs` — 타일 범위·`PatchUndergroundTiles` 메뉴
- `Scenes/Maps/GingerbreadVillage.unity`(덧붙인 타일 24개)
- `09. Environment/GingerbreadVillage/Generated/GIN_Tiles_U_*_Patch.asset` 24개
- `Editor/Tests/Request1117Tests.cs`(새)

**Play Mode(진저브레드 오프라인)**

- 콜라 대포 착지 성공
  - 지하: 21/260 → **260/260**. 모든 도착지가 지하이고, 날아가는 꼭대기는 천장보다 1.9 m 이상 아래다.
  - 지상: 256/260으로 그대로다.
- 호박 마차
  - 지하에서 부름: 19곳 모두 지하로 판정, 18곳에서 지하 도착지를 찾음(2곳은 지하 건물 안). 못 찾으면 탑승이 거절되고 다시 E를 누를 수 있다.
  - 지상에서 부름: 15곳 모두 지상.
  - 실제 소환 → E 탑승 → 이동: 지하 (30, −36, −20) → (−26.3, −36, −8.4) ✅, 지상 → (68.4, 0, 23.5) ✅
- 바닥: 빠진 지하 타일 1,224칸(24 메시)을 덧붙였다. 위에서 다시 찍은 사진(`sfx_preview/hole_n_fixed.png`·`ugx_e_fixed.png`)에서 동굴 벽·출구까지 타일이 깔렸다.

**EditMode**

- `Request1117Tests` 2/2, `Request1108CnTests`·`Request1108PcTests`까지 17/17 ✅

### 78.9 몸 회전 720°/초 결과(2026-11-14)

- 사용자: 720°로 먼저 해 보고, 마음에 안 들면 되돌린다(앞 작업은 커밋·푸시함).
- 새 파일 `Core/MoveTurn.cs`
  - `DegreesPerSecond = 720`
  - `Step(from, lookDir, dt)` = `RotateTowards`. 입력이 없으면 그대로.
- 쿠키 `HideOrSeekPlayer.Move`: 걷기·달리기는 `MoveTurn.Step`으로 돈다. 회피 중에는 지금처럼 바로 돈다.
- 술래 `MonsterController.FixedUpdate`: 3인칭 이동만 `MoveTurn.Step`으로 바꿨다. 1인칭(`YawRotation`)과 돌진 준비는 그대로다.
- Play Mode(쿠키, 시간 1/100): 오른쪽을 보다가 왼쪽 키를 누르면 물리 한 번마다 14.4°씩 돈다(0 → −14 → −29 → −43 → −58 → −72 → −86 …). 한 번에 꺾이지 않는다 ✅
- 술래는 같은 함수를 쓴다. 오프라인 방에 술래가 없어 Play Mode로 직접 보지는 못했다.
- EditMode: `Request1117Tests.MoveTurn_TurnsAt720DegreesPerSecond` 등 10/10 ✅

## 79. 로비(LobbyScene) 새 모양·마녀 타이머 설정 삭제(2026-11-15)

- 요청: 받은 그림(고딕 판타지 보라·나무 UI)처럼 로비를 바꾸고, 쓰지 않는 마녀 타이머 설정을 없앤다.
- 결정(사용자)
  - 비밀번호 없음. 첫 칸 = 닉네임, 둘째 칸 = 방 이름(지금 기능 그대로).
  - 마녀 타이머 줄을 지우고 남은 줄을 같은 간격으로 위로 당긴다.
  - 국가는 ◀▶ 그대로(드롭다운 아님).
  - 그림은 `ArtSource/LobbySource`의 4번째 시트에서 오려 쓴다.
  - 효과: ① 마우스 올림·누름·선택 보라 빛 ② 보석 반짝임 ③ 방 만들기 빛줄기 + 마법 가루 ④ 배경 분위기(반딧불·포자·등불 깜빡임·달빛·안개).

### 79.1 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| W1 | 마녀 타이머 줄 삭제: `RoomSettingField.Kind`에서 `WitchTimerMinutes` 빼기, `LobbyController`·`RoomSettingsMenu` 필드 정리, 두 씬의 `Row_WitchTimerMinutes` 삭제 후 위로 당김(`RoomState.WitchTimerMinutes = 10`은 그대로) | ✅ |
| S1 | 시트에서 그림 20장 오려내기(체크 무늬 배경 지우기·가장자리 정리·2배 크기) → `Assets/08. Resources/LobbyUI/` | ✅ |
| S2 | 9분할 가져오기 설정(버튼·입력칸·액자·목록 줄·스크롤·받침) | ✅ |
| E1 | `UiHoverGlow` — 뒤에 보라 빛 0.15초, 누르면 0.96배, 입력칸은 선택하는 동안 | ✅ |
| E2 | `UiGemSparkle` — 액자 네 귀퉁이·스크롤 손잡이 보석이 숨 쉬듯 빛나고 가끔 별 반짝임 | ✅ |
| E3 | `UiShineSweep` — 방 만들기 버튼에 3.5초마다 빛줄기(버튼 모양으로 가림) + 보라 가루 | ✅ |
| E4 | `LobbyAmbience` — 반딧불·포자 34개, 등불 5곳 깜빡임, 달빛, 안개 두 겹(위쪽은 서서히 사라짐) | ✅ |
| I1 | 설치 도구 `Tools/TagOfChaos/UI/Apply Lobby Skin`(`LobbySkinInstaller`) — 기존 오브젝트에 그림·자리·글꼴·효과를 입힘(연결·기능 그대로), 한글 문구는 `Texts`로 받음, 여러 번 실행해도 같은 결과 | ✅ |
| I2 | 방 목록 한 줄 프리팹(`RoomListItem`) 같은 모양 | ✅ |
| T1 | 컴파일·콘솔·Play Mode 확인 | ✅ |

- 효과는 모두 그림 파일 없이 코드로 만든 부드러운 빛·점·별·안개(`UiSoftSprites`)를 쓴다. 캔버스가 Screen Space - Overlay라 파티클 시스템 대신 UI 이미지 조각을 코드로 움직인다.

### 79.2 결과(2026-11-15 에디터·Play Mode)

- 바뀐 파일
  - 코드: `Lobby/LobbyController.cs`, `GameManager/RoomSettingsMenu.cs`, `Lobby/RoomSettingField.cs`, `Editor/UI/RegionRowBuilder.cs`
  - 새 코드: `UI/LobbySkin/UiSoftSprites.cs`·`UiHoverGlow.cs`·`UiGemSparkle.cs`·`UiShineSweep.cs`·`LobbyAmbience.cs`, `Editor/UI/LobbySkinInstaller.cs`
  - 씬·프리팹: `Scenes/LobbyScene.unity`, `GameLobbyScene.unity`, `Resources/UI/Scene/LobbyPanel/LobbyPanel.prefab`, `Resources/UI/Scene/RoomListItem/RoomListItem.prefab`
  - 그림: `08. Resources/LobbyUI/*.png` 20장 + meta
- 고친 문제
  - `LobbyPanel`이 프리팹 인스턴스라 장면에서 바꾼 값이 저장되지 않았다 → 덮어쓰기 기록 후 프리팹(이 장면만 씀)에 반영하고, 그리는 순서(목록 → 받침 → 버튼)는 프리팹 안에서 맞춘다. 처음에는 아래 받침이 방 만들기 버튼을 가렸다.
  - 처음 실행 때 막 가져온 그림이 아직 스프라이트로 안 읽혀 일부가 빠졌다 → 다시 실행으로 해결(지금은 한 번에 됨).
  - 안개 위 끝이 가로 줄로 보였다 → 안개 무늬 위쪽을 서서히 투명하게.
  - 버튼 글자가 양 끝 장식에 겹쳤다 → 버튼 9분할 장식을 조금 작게(2.6), 글자 자동 크기, 작은 값 칸은 장식 3배 작게·굵은 진한 글씨.
- Play Mode
  - 화면: 배경·큰 액자·입력칸·랜덤 입장·장식선·설정 3줄(인원·스파이·국가)·방 목록 액자·스크롤·아래 받침(새로고침·볼 국가·방 만들기)·설정 버튼 모두 그림으로 나옴(`sfx_preview/lobby_e.png`)
  - 마우스 올림 빛(랜덤 입장·새로고침)·입력칸 선택 빛 확인(`lobby_hover.png`)
  - 방 목록 줄 4개 넣어 모양 확인(`lobby_list.png`)
  - 기능: 볼 국가 ◀▶(한국 → 일본 → 한국)·인원 ◀▶(5 → 4 → 5)·스파이 ◀▶(0 → 1)·새로고침 오류 없음, 방 만들기 → `GameLobbyScene` 입장(최대 5명) 확인
  - 대기실 방 설정 창: 인원·스파이·국가 3줄만 나옴(`gamelobby_settings.png`)
  - 콘솔 오류·경고 0(창이 뒤에 있을 때 나오는 방장 1 fps 안내만)
- 남은 점
  - 배경 그림은 받은 시트에서 약 785 px 너비를 1920으로 키운 것이라 조금 흐리다. 더 큰 원본을 주면 바꿔 넣는다.
  - 랜덤 입장은 실제 서버의 다른 방에 들어갈 수 있어 눌러 보지 않았다(코드·연결은 그대로).

### 79.3 후속(2026-11-15)

- 스크롤 손잡이가 두 개로 보임: 홈 그림(`ScrollTrack.png`) 가운데에 보라 보석 손잡이가 그려져 있었다 → 그 부분을 빈 홈으로 칠함. 이제 움직이는 손잡이 하나만 보인다 ✅
- 입력칸(닉네임·방 이름·인원·스파이)을 눌렀을 때 효과 삭제: `UiHoverGlow` 제거 + 색 변화(Transition) 없음 ✅
- Play Mode 확인(`sfx_preview/lobby_f_crop.png`), 콘솔 오류 0

## 80. 판이 끝나 대기실로 돌아온 뒤 호스트에게 강퇴 버튼이 안 보임(2026-11-16)

- 처음 보고: 방장(술래)이 팅기면 방장이 없어진다 → 시험해 보니 방장은 정상(아래), 사용자가 다시 확인: **강퇴 버튼이 안 보이는 것**.
- 시험(에디터 + 빌드 3, 방 `crashtest`)
  - 방장(쿠키)이 맵에서 정상 퇴장: 방장 1 → 2로 바로 넘어감 ✅
  - 호스트 = 술래가 맵에서 팅김(패킷 100% 손실로 흉내): 괴물 0명 → 5초 뒤 대기실, 빌드 기록 `master 2 host 2 desired 2` ✅
- 원인: 대기실에 들어오는 순간 목록을 그리는데, 이전 판 방 속성(준비 끝 시각·결과)이 `RoundStateResetter`가 지우기 전이라 단계가 대기실이 아니어서 강퇴 버튼을 숨긴다. 목록은 인원·호스트가 바뀔 때만 다시 그려서, 누가 새로 들어올 때까지 버튼이 안 보였다(전 방장이 다시 들어오면 보이던 이유).
- 고침: `GameLobbyController.Update` — "내가 호스트이고 대기실 단계"가 바뀌면 목록을 다시 그린다(`lastKickable`) ✅
- 확인: 컴파일·콘솔 0, Play Mode에서 목록을 "강퇴 불가" 상태로 만들면 다음 프레임에 스스로 다시 그려짐 ✅. 빌드에는 새로 빌드해야 반영된다.

## 81. 대기실 스킨 바꾸면 동작이 Idle로 풀림·거대 괴물이 건물 안에서 나옴(2026-11-16 계획)

- 요청
  1. GameLobbyScene에서 동작 도중 스킨을 바꾸면 동작이 Idle로 바뀐다. 예: 다른 사람을 들고 달리다 바꾸면 Idle 자세로 미끄러지듯 달리고, 멈췄다 다시 달리면 드는 자세 없이 그냥 달린다(들린 사람은 계속 들려 있음).
  2. 마녀의 괴물(거대 괴물 MixedMonster, §64)이 소환될 때 건물 안에서 나온다 → 건물이 아닌 곳에서만 나오게.
- 상태: **✅ 구현 완료(2026-11-16, 결과 §81.8)** — ②는 사용자 결정으로 "술래방 가운데에서 부수며 나옴"으로 바뀜(§81.7)

### 81.1 ① 스킨 바꾸면 동작이 풀림 — 원인(코드 확인)

**흐름:** 스킨 버튼 → `PlayerSkinSelector`가 `SkinIndex`(Player Prop) 저장 → 모든 화면의 `PlayerSkinApplier.OnPlayerPropertiesUpdate` → `CharacterModelSwap.Apply` → 아바타 바꾸고 **`animator.Rebind()`**.

`Unit/CharacterModelSwap.cs`
```csharp
if (animator != null)
{
    animator.avatar = avatar;
    animator.Rebind();   // ← 모든 층의 상태·가중치·파라미터가 기본값으로
}
```

`Rebind()`는 Animator를 처음 켠 것처럼 되돌린다. `Assets/Animation/PlayerAnimator.controller`(에디터에서 확인):

| 층 | 기본 가중치 | 상태 |
|---|---|---|
| Base Layer | — | Idle(기본)·Walk·Run·Jump·Dodge·Held·Carried·Dance_0·StrafeLeft/Right·WalkBack |
| Carry | **0** | Carrying (두 손 드는 자세) |
| Hold | 0 | ItemHold |
| Action | 0 | StunAim·Throw·Swing·HammerHold·GloveGuard·PunchR·PunchL |
| Trapped | 0 | Trapped |

파라미터는 `DanceId`(Int) 말고 모두 Trigger다 → Rebind 뒤 바닥 층은 Idle, Carry 층 가중치는 0.

그런데 코드는 "값이 바뀔 때만" Animator에 보낸다.

`Unit/PlayerAnimationDriver.cs`
```csharp
public void ChangeState(PlayerMoveState newState)
{
    if (previousState == newState) return;   // ← 계속 Run이면 Run 트리거를 다시 안 보냄 → Idle 자세로 달림
    animator.ResetTrigger(previousState.ToString());
    animator.SetTrigger(newState.ToString());
    ...
}

public void SetCarry(CarryReason reason, bool on)
{
    CarryReason next = on ? carryReasons | reason : carryReasons & ~reason;
    if (next == carryReasons && carryLayerIndex != -1) return;   // ← 계속 들고 있으면 가중치 1을 다시 안 보냄
    ...
}
```

- 달리기 → Idle 자세: `ChangeState(Run)`이 같은 값이라 무시된다.
- 멈춘 뒤 다시 달리면 Run은 돌아오지만 드는 자세는 없음: Carry 층 가중치가 0으로 남고, `SetCarry(Cookie, true)`는 이미 true라 무시된다. 들린 사람 쪽(`PlayerCarryFollower`·`CarriedBodyPresenter`)은 Animator와 상관없어 계속 들려 있다 — 보고와 같다.
- 같은 문제가 더 있다(같은 원인)
  - `Unit/PlayerActionPose.cs`: `if (actionState != holdState) animator.Play(...)` — 망치·글러브·스턴건 조준 자세도 같은 값이면 다시 틀지 않는다. 가중치는 매 프레임 넣지만 그 층 상태가 기본값으로 돌아가 엉뚱한 자세가 된다.
  - 춤: `PlayDance`가 같은 춤이면 무시 → 춤추다 바꾸면 Idle.
  - 다른 화면(원격): `HideOrSeekPlayer.UpdateRemote`도 같은 `ChangeState`·`SetCarry`를 쓰고, 다른 화면의 `PlayerSkinApplier`도 Rebind를 하므로 **모든 화면에서** 같이 풀린다.
- 손·엉덩이 뼈 위치는 이미 아바타가 바뀌면 다시 찾는다(`HeldItemPresenter.RefreshBones`, `CarriedBodyPresenter.TryPose`) — 고칠 것 없음.

### 81.2 ① 고치는 방법

**A안(추천): Rebind 앞뒤로 Animator 상태를 찍어 두었다가 그대로 되돌린다** — 한 곳(`CharacterModelSwap`)에서 끝나고, 층·파라미터가 늘어도 따로 손볼 곳이 없다. 플레이어·AI 본보기(`DecoyPresenter`) 모두 같은 함수를 쓰므로 함께 고쳐진다.

새 파일 `Unit/AnimatorSnapshot.cs`
```csharp
using UnityEngine;

// Animator.Rebind()(아바타 교체) 앞뒤로 모든 층의 상태·재생 위치·가중치와 Int/Float/Bool 파라미터를 그대로 되돌린다(§81 S1).
// Trigger는 이미 쓴 신호라 되돌리지 않는다 — 상태를 직접 틀므로 필요 없다.
public sealed class AnimatorSnapshot
{
    private struct Layer { public int Hash; public float Time; public float Weight; }
    private Layer[] layers;
    private AnimatorControllerParameter[] pars;
    private float[] floats; private int[] ints; private bool[] bools;
    private float speed;

    public static AnimatorSnapshot Take(Animator a)
    {
        if (a == null || a.runtimeAnimatorController == null || !a.isInitialized) return null;
        var s = new AnimatorSnapshot { speed = a.speed, layers = new Layer[a.layerCount] };
        for (int i = 0; i < a.layerCount; i++)
        {
            // 넘어가는 중이면 넘어갈 상태(다음 상태)를 기억한다
            AnimatorStateInfo st = a.IsInTransition(i) ? a.GetNextAnimatorStateInfo(i) : a.GetCurrentAnimatorStateInfo(i);
            s.layers[i] = new Layer { Hash = st.fullPathHash, Time = st.loop ? Mathf.Repeat(st.normalizedTime, 1f) : st.normalizedTime, Weight = i == 0 ? 1f : a.GetLayerWeight(i) };
        }
        s.pars = a.parameters;
        s.floats = new float[s.pars.Length]; s.ints = new int[s.pars.Length]; s.bools = new bool[s.pars.Length];
        for (int i = 0; i < s.pars.Length; i++)
        {
            int h = s.pars[i].nameHash;
            switch (s.pars[i].type)
            {
                case AnimatorControllerParameterType.Float: s.floats[i] = a.GetFloat(h); break;
                case AnimatorControllerParameterType.Int: s.ints[i] = a.GetInteger(h); break;
                case AnimatorControllerParameterType.Bool: s.bools[i] = a.GetBool(h); break;
            }
        }
        return s;
    }

    public void Restore(Animator a)
    {
        if (a == null || a.runtimeAnimatorController == null) return;
        for (int i = 0; i < pars.Length; i++)
        {
            int h = pars[i].nameHash;
            switch (pars[i].type)
            {
                case AnimatorControllerParameterType.Float: a.SetFloat(h, floats[i]); break;
                case AnimatorControllerParameterType.Int: a.SetInteger(h, ints[i]); break;
                case AnimatorControllerParameterType.Bool: a.SetBool(h, bools[i]); break;
            }
        }
        for (int i = 0; i < layers.Length && i < a.layerCount; i++)
        {
            if (i > 0) a.SetLayerWeight(i, layers[i].Weight);
            if (layers[i].Hash != 0 && a.HasState(i, layers[i].Hash)) a.Play(layers[i].Hash, i, layers[i].Time);
        }
        a.speed = speed; // 점프 정점 멈춤(speed 0)도 그대로
    }
}
```

`Unit/CharacterModelSwap.cs` — 두 군데(쿠키로 되돌리기·새 모델) 모두
```csharp
public static bool Apply(Transform root, GameObject modelPrefab)
{
    ...
    if (wanted == shown) return false;
    AnimatorSnapshot snap = Application.isPlaying ? AnimatorSnapshot.Take(animator) : null; // 지금 동작을 기억(§81 S1)
    ...
    if (modelPrefab == null)
    {
        SetCookieVisible(root, true);
        if (animator != null && CookieAvatar != null) { animator.avatar = CookieAvatar; animator.Rebind(); snap?.Restore(animator); }
        return true;
    }
    ...
    if (animator != null)
    {
        animator.avatar = avatar;
        animator.Rebind();
        snap?.Restore(animator); // 들고 달리던 중이면 Run + Carry 층 1 그대로
    }
    return true;
}
```

- 코드 쪽 기억 값(`PlayerAnimationDriver.previousState`·`carryReasons`, `PlayerActionPose.actionState`)과 Animator가 다시 같아지므로, "값이 바뀔 때만 보냄" 가드는 그대로 둬도 된다.
- 지금 주석 "Rebind 뒤 Animator는 기본 상태(Idle, 팔 내림)부터 돈다 — T-Pose가 보이지 않는다"는 처음 생길 때(스냅샷 없음, `isInitialized` 전)에 그대로 맞다.

**B안(보조, A안이 어떤 층에서 안 먹으면):** `PlayerAnimationDriver.Reapply()`를 두어 Rebind 뒤 지금 상태 트리거·Carry 가중치·춤 번호를 강제로 다시 넣고, `PlayerActionPose`의 `actionState`를 비운다.
```csharp
// PlayerAnimationDriver
public void Reapply()
{
    if (animator == null) return;
    if (currentState == PlayerMoveState.Dance) animator.SetInteger(DanceCatalogSO.IdParameter, DanceId);
    animator.SetTrigger(currentState.ToString());       // 가드 없이
    carryLayerIndex = -1;                               // 층 번호 다시 찾기
    SetCarryLayerWeight(carryReasons != CarryReason.None ? 1f : 0f);
}
```
(B안은 0.1초 넘어가기 블렌드가 보이고, 소리 이벤트(`StateChanged`)를 부르지 않게 주의해야 해서 A안을 먼저 한다.)

### 81.3 ② 거대 괴물이 건물 안에서 나옴 — 원인(코드 확인)

마녀 타이머가 켜질 때 방장이 자리를 고른다: `EscapeAuthority.cs:806`
```csharp
bool giant = GiantBrain.RollSpawn(rng) && GiantBrain.TryPickSpawn(manager, rng, out giantState);
```

`Escape/Giant/GiantBrain.cs` `TryPickSpawn`
```csharp
for (int i = 0; i < SpawnTries; i++)   // 40번
{
    Vector2 xz = manager.Area.RandomPoint(rng, 15f);
    if (!GiantNavMesh.Sample(new Vector3(xz.x, groundY, xz.y), 4f, out Vector3 p)) continue;
    if (Mathf.Abs(p.y - groundY) > 4f || manager.InMonsterRoom(p)) continue;   // ← 건물 검사 없음
    float nearest = ...모든 사람과의 거리...;
    float score = Mathf.Min(nearest, GiantRules.SpawnMinDistance * 2f);
    if (score > bestScore) { bestScore = score; bestPoint = p; found = true; }
}
```

- 거르는 것은 "거대 괴물 NavMesh 위·지상 높이·술래방 아님"뿐이다. 거대 괴물 NavMesh(`GiantNavMesh`, 반지름 3 m·키 10 m)는 "건물·벽은 막고 소품은 통과"로 굽지만, 큰 홀·넓은 문(진저브레드 6.6 m 양문, §50)·지붕 없는 통로처럼 몸이 들어갈 만한 실내에도 길이 생길 수 있다. 그리고 "모두에게서 가장 먼 곳"을 고르므로 사람이 없는 건물 안이 오히려 잘 뽑힌다.
- 정확히 어떤 건물 안에 길이 있는지는 아직 재지 않았다 → G0에서 맵마다 잰다.
- 같은 위험: 마법진으로 가라앉았다 솟는 순간이동 자리(`WarpPoint`)도 같은 검사만 한다.

이미 있는 "건물 안" 판정 재료
- `DestructibleCatalog.Units` — 텐트·건물·계단의 `Zone`(세계 경계). 거대 괴물 판정에 이미 쓴다(`GiantDestruction.IsProtected`).
- `Audio/IndoorZone` — 숨는 곳(텐트·진저브레드 집) 안을 덮는 상자. `IndoorZone.At(point)`.
- `EscapeManager.TryCeilingAbove(pos, maxUp, out ceiling)` — 위아래 두 방향 레이로 천장 찾기(§78).

### 81.4 ② 고치는 방법

"바깥인지"를 세 가지로 본다 — 하나라도 걸리면 그 자리를 버리고 다음 후보.
1. 텐트·건물·계단 `Zone`(몸 반지름 + 여유만큼 넓힘) 안이 아님 — 몸 일부도 건물에 겹치지 않게
2. `IndoorZone` 안이 아님
3. 머리 위가 열려 있음: 몸 가운데와 둘레 4점에서 위로 12 m 안에 **건물·텐트에 속한** 천장이 없음(나뭇잎 같은 소품은 무시 — 거대 괴물은 소품을 지나간다)

새 파일 `Escape/Giant/GiantSpawnRules.cs`(순수 계산 — 시험하기 쉽게)
```csharp
using System.Collections.Generic;
using UnityEngine;

// 거대 괴물이 나오는/솟는 자리 규칙(§81 G1): 건물·텐트·계단 구역과 몸이 겹치지 않는 바깥.
public static class GiantSpawnRules
{
    public const float BodyClearance = GiantNavMesh.AgentRadius + 1.5f; // 몸 반지름 3 m + 여유
    public const float SkyCheck = 12f;                                   // 키 10 m + 여유

    // 이 자리 둘레(BodyClearance)가 서 있는 텐트·건물·계단 구역과 겹치면 false
    public static bool ClearOfStructures(Vector3 p, IReadOnlyList<DestructibleUnit> units)
    {
        if (units == null) return true;
        foreach (DestructibleUnit u in units)
        {
            if (u.Grade == DestructibleGrade.Prop || u.Broken) continue;
            Bounds z = u.Zone;
            if (p.y < z.min.y - 1f || p.y > z.max.y) continue;
            if (GiantRules.FlatDistance(p, z.ClosestPoint(p)) < BodyClearance) return false;
        }
        return true;
    }

    // 몸 가운데·둘레 네 점에서 본 머리 위(소품은 무시)
    public static readonly Vector2[] Footprint = { Vector2.zero, new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) };
}
```

`GiantBrain.cs`
```csharp
// 바깥인지(§81 G1): 건물 구역·실내 상자·건물 천장
private static bool IsOpenGround(EscapeManager manager, Vector3 p)
{
    if (!GiantSpawnRules.ClearOfStructures(p, Units)) return false;
    if (IndoorZone.At(p + Vector3.up) != null) return false;
    foreach (Vector2 o in GiantSpawnRules.Footprint)
    {
        Vector3 q = p + new Vector3(o.x, 0f, o.y) * GiantNavMesh.AgentRadius;
        if (StructureAbove(q, GiantSpawnRules.SkyCheck)) return false;
    }
    return true;
}

// 위로 maxUp 안에 텐트·건물(부서지는 목록의 소품 아닌 것) 또는 부서지는 목록에 없는 큰 충돌체(지붕)가 있으면 true
private static bool StructureAbove(Vector3 q, float maxUp)
{
    foreach (RaycastHit h in Physics.RaycastAll(q + Vector3.up * 0.5f, Vector3.up, maxUp, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
    {
        if (h.collider.GetComponentInParent<IGameCharacter>() != null) continue;
        if (Catalog != null && Catalog.TryGet(h.collider, out DestructibleUnit u) && u.Grade == DestructibleGrade.Prop) continue; // 나무·소품
        if (GiantNavMesh.IsPropSized(h.collider.bounds)) continue;  // 굽기 때와 같은 "소품 크기" 기준(5 m 미만)
        return true;
    }
    return false;
}
```

`TryPickSpawn` 한 줄 + 후보 수
```csharp
private const int SpawnTries = 80;   // 40 → 80(바깥 조건이 늘어 버려지는 후보가 많아진다)
...
if (Mathf.Abs(p.y - groundY) > 4f || manager.InMonsterRoom(p)) continue;
if (!IsOpenGround(manager, p)) continue;   // §81 G1: 건물 안·처마 밑 제외
```

`GiantNavMesh.cs` — 굽기와 같은 "소품" 기준을 함수로(지금은 굽는 도구에만 숫자로 있다)
```csharp
public static bool IsPropSized(Bounds b) =>
    (b.size.x < PropFootprint && b.size.z < PropFootprint) && b.size.y < PropHeight;
```

- 순간이동(`WarpPoint`)에도 같은 줄을 넣을지 → 질문 Q1.
- 80번 다 버려지면 지금처럼 `false` → 그 판은 거대 괴물이 안 나온다. 맵에 바깥 자리가 충분해서 거의 없겠지만, G0에서 맵마다 "바깥 후보 비율"을 재서 확인한다.
- 판정은 방장만 하고 자리(`GiantState.Spawn`)는 방 속성으로 모두에게 가므로 네트워크 변경 없음.

### 81.5 단계·시험

| 단계 | 내용 | 상태 |
|---|---|---|
| S0 | 재현: 대기실에서 (a) 다른 사람 들고 달리며 (b) 망치 들고 (c) 춤추며 (d) 점프 중 스킨 바꾸기 → 지금 Idle로 풀리는 것 Play Mode로 확인(본인·다른 화면) | |
| S1 | `AnimatorSnapshot` + `CharacterModelSwap` 앞뒤 기억·되돌리기 | |
| S2 | EditMode 시험: 쿠키 프리팹에 Run + Carry 층 1 + HammerHold를 틀고 `animator.Update` → 다른 모델로 `Apply` → `Update` 뒤 바닥 층 Run, Carry 가중치 1, Action 층 HammerHold인지. 쿠키 ↔ 모델, 모델 ↔ 모델 둘 다 | |
| S3 | Play Mode: S0 네 경우 다시 — 동작 유지, 멈췄다 다시 달려도 드는 자세 유지, 다른 화면도 같음 | |
| G0 | 재기: 맵 5개(사탕 숲·놀이공원·초콜릿 공장·진저브레드·베이커리)에서 `TryPickSpawn` 후보 1,000개를 뽑아 건물 구역·실내 상자·천장에 걸리는 비율, 지금 고른 자리가 건물 안인 비율 | |
| G1 | `GiantSpawnRules` + `IsOpenGround` + `IsPropSized`, `SpawnTries` 80 | |
| G2 | EditMode 시험: `ClearOfStructures`(건물 경계 안·가장자리 4 m·바깥), 천장 아래 점은 거절 | |
| G3 | Play Mode: 맵 5개 × 소환 20번(오프라인 `GiantOverride`) — 모두 바깥, 마법진이 벽·지붕에 안 겹침, 소환 실패 0 | |
| DOC | 결과 기록·README | |

### 81.6 확인 질문

- **Q1** 거대 괴물이 마법진으로 가라앉았다 대상 근처에서 솟아오르는 순간이동(`WarpPoint`)도 건물 안 금지를 같이 넣을까요? (추천: 넣음 — 지금도 건물 안에 솟을 수 있다)
- **Q2** "마녀의 괴물" = 마녀 타이머 때 30 % 확률로 나오는 거대 괴물(MixedMonster) 맞나요? (코드상 마녀 타이머에 새로 소환되는 괴물은 이것뿐)
- **Q3** 지붕은 없지만 벽으로 둘러싸인 마당(울타리 안 등)도 "건물"로 볼까요? 이번 계획은 부서지는 목록의 텐트·건물·계단 구역 + 실내 상자 + 지붕만 막습니다.

### 81.7 결정·바뀐 계획(2026-11-16)

- ① 추천안(A안 AnimatorSnapshot) 그대로.
- ② 바뀜: 거대 괴물은 **술래방 정가운데**에서 솟아오르며 **술래방을 부수고** 나온다. Q2 맞음(마녀 타이머 거대 괴물).
  - 부수는 범위: 방 전체(벽·지붕·문·장식), 바닥·진저브레드 엘리베이터는 남김
  - 무너진 뒤 술래방 가드(쿠키 내보내기)·술래방 문은 끈다(그 판만)
  - 그 순간 술래방 안의 사람(술래 포함)은 밟혀 죽음
  - 순간이동(마법진) 자리는 큰 건물·계단 구역 안 금지(Q1 넣음, Q3 = 큰 건물·계단만)

### 81.8 결과(2026-11-16 에디터·Play Mode)

| 단계 | 내용 | 상태 |
|---|---|---|
| S1 | `Unit/AnimatorSnapshot.cs`(새) + `CharacterModelSwap` Rebind 앞뒤 기억·되돌리기 | ✅ |
| S2 | EditMode `Request1118Tests.SkinSwap_KeepsRunCarryAndActionPose`(쿠키 → 몽블랑 → 다른 모델 → 쿠키, Run·Carry 1·HammerHold·DanceId 유지), `Snapshot_NullForUninitializedAnimator` | ✅ |
| S3 | Play Mode 대기실(온라인 방): 드는 자세 켜고 스킨 0 → 2: Carry 가중치 1·Carrying 그대로(예전 0) | ✅ |
| R1 | `Escape/Giant/MonsterRoomBreak.cs`(새): 솟기 시작(RevealStart)에 모든 화면이 술래방을 건물 붕괴 연출로 무너뜨림(`DestructionPresenter.PresentExtra`), 가드 끔, 방장이 안의 사람 판정. `MonsterRoomDoor`는 무너진 뒤 꺼진 채 | ✅ |
| R2 | `GiantBrain.TryPickSpawn`: 술래방 가운데(거대 괴물 길 위로 4 m 안 보정), 맵 가운데를 봄. 술래방 없는 맵만 예전 방식 + 건물 제외 | ✅ |
| R3 | `GiantBrain.WarpPoint`: 큰 건물·계단 구역 안 제외(`GiantSpawnRules.ClearOfBuildings`, 몸 반지름 + 1.5 m) | ✅ |
| R4 | `GiantNavMeshBaker`: 술래방 벽·지붕은 길을 막지 않게(바닥·엘리베이터 남김, `MonsterRoomBreak.Keep` 같은 규칙) → 맵 5개 다시 굽기 | ✅ |
| T | EditMode `Request1118Tests` 5/5(술래방 남기는 것·건물 제외 규칙 포함). 관련 묶음 106/107 — 실패 1은 예전부터(`SpawnChance` 설정이 1.0, §76) | ✅ |

**Play Mode(오프라인, 거대 괴물 강제, 맵 5개)**

| 맵 | 나온 자리 | 무너짐(솟기 +1초) | 남은 충돌체 | 그 뒤 걸어 나간 거리(순간이동 없음) |
|---|---|---|---|---|
| 사탕 숲 | 술래방 가운데 | 렌더러 17 → 0 | 0 | 39 m(쿠키에게 5.9 m까지) |
| 진저브레드 | 술래방 가운데 | 19 → 6(바닥·엘리베이터) | 0 | 27 m, 엘리베이터 그대로 |
| 놀이공원 | 술래방 가운데 | 17 → 4(바닥) | 0 | 41 m |
| 초콜릿 공장 | 술래방 가운데 | 17 → 4(바닥) | 0 | 47 m |
| 베이커리(시험 맵) | 술래방 가운데 | 17 → 1(바닥) | 0 | 63 m |

- 밟혀 죽음: 사탕 숲에서 쿠키를 술래방 안에 두고(가드 잠시 끔) 시험 → 무너지는 순간 `DeathCause = Giant`, 부서짐 ✅(술래도 같은 코드)
- 사진: `sfx_preview/<맵>_room_grid.png`(앞·무너짐·솟음·뒤 4장: cf·gv·cc·ch·hb)
- 남은 점: 빌드 두 대 이상 멀티에서 모든 화면이 같은 때 무너지는지(시각은 마녀 등장 시각 + 공통 시계로 정해지므로 같아야 함)

## 82. 큐브 조각 없애기 — 진짜 구조물이 무너지는 파괴 연출(모든 물체)·헬리콥터 모자 아이템 사용 키(2026-11-16 계획)

- 요청
  1. 거대 괴물 등장(술래방)·건물이 부서질 때·마녀가 맵을 부술 때 나오는 **큐브 조각**을 없앤다. 그 물체를 미리 조각낸 진짜 모델이 무너지게 한다(무너지는 애니메이션은 매번 같아도 됨). 금은 데칼로 보여 준다. **모든 물체**에 적용하고, Blender를 써도 된다. 참고: 사용자 명세서 `3DTagOfChaos_Destruction_System_Plan.md`, 예시 사진 4장(나무 상자가 판자로 쪼개짐·드럼통 껍데기 파편·상자 조각이 튐·건물 벽이 덩어리로 떨어지고 먼지).
  2. 헬리콥터 모자 쓰기를 E(상호작용)에서 **아이템 사용 키**로 옮긴다.
- 상태: **📝 계획 — 승인 대기**

### 82.1 지금 코드(확인함)

**큐브가 나오는 곳 — 네 군데**

`Escape/Giant/DestructionPresenter.cs` — 조각 풀 = 기본 도형 큐브
```csharp
private Piece NewPiece()
{
    GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);   // ← 큐브
    go.name = "DestructionPiece";
    ...
}
private void Debris(DestructibleUnit u, int count) { ... p.R.sharedMaterial = mat; ... 무작위 속도 ... }
```
| 부르는 곳 | 대상 | 큐브 수 |
|---|---|---|
| `PropBreak` | 소품(맵마다 360~610개) | 3~8 |
| `TentBreak` | 텐트·창고 | 8 |
| `Collapse`에서 조각 모델이 없을 때 | 계단(Helix)·**술래방(§81 MonsterRoomBreak)** — 첨부 사진의 큐브 | 14 |

`Escape/WitchShatter.cs` — 마녀가 내리칠 때 Ground 안의 모든 물체(씬 3단계 묶음)를 숨기고 큐브를 튕긴다(최대 400개). 쿠키·괴물 몸도 `ShatterBody`로 몸 색 큐브.
```csharp
private Piece NewPiece()
{
    GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);   // ← 큐브
    go.name = "WitchDebris";
    ...
}
```

**이미 있는 것(그대로 살림)**
- 건물 조각 모델 38종(§66 GD2): Unity가 건물을 `Temp/fracture/<이름>.obj`로 내보내면 → Blender 스크립트(`frac_one.py`)가 30~60조각 + 안쪽 단면 재질로 나눔 → `Assets/09. Environment/Fractured/<이름>_Fractured.fbx` → `DestructionRulesSetup`이 `Resources/Escape/Fractured/<이름>.asset`(`FracturedModelSO`) 생성 → 맞을 때만 비동기로 읽음(§73.11).
- 건물 붕괴 `Collapse`: 원본을 숨기고 조각 모델을 켜서 아래부터 떨어뜨림(물리 엔진 없는 가벼운 낙하). 4초 뒤 작은 조각은 투명하게 사라지고 큰 잔해 8개만 남음. 멀면(60 m) 먼지만.
  - 단, 떨어지는 방향·회전이 `Random`이라 **매번·화면마다 다르다**.
- 금 데칼: 맞은 단계마다 3단계 금 재질 판(`AddDecal`, `crackMaterials` 3장) + 흔들림 + 먼지.
- 네트워크: 방장 판정 → 방 속성 `DestructionNet`(맞은 횟수) → 모든 화면이 연출, 늦게 들어오면 연출 없이 숨김. 명세서 §6(방장 권한·상태 저장·늦은 입장·방장 교체·판마다 초기화)과 이미 같다 — 바꿀 필요 없음.

**조각 모델이 없는 물체(에디터에서 맵 5개 전수 조사)**

| 종류 | 수 | 예 |
|---|---|---|
| 소품 | **87종**(맵에 약 2,100개) | CF_Bench·CF_Lamp·CF_CottonTree·CHO_Crate·CHO_Forklift·MO_Popcorn·MO_Fountain·GIN_Cupcake·GIN_UG_Barrels·GIN_UG_MineCart … |
| 텐트·창고 | 3종 | CF_Tent(18 m)·MO_Tent·CHO_Shed |
| 계단 | 1종 | 진저브레드 Helix(나선 내리막) |
| 술래방 | 5개 | 맵마다 하나(§81) |
| 마녀가 부수는 그 밖의 물체 | 재야 함 | 탈출구·놀이기구 장식 등 부서지는 목록 밖 묶음 — W0에서 맵마다 센다 |
| 건물 | 38종 | 조각 모델 있음 ✅ |

### 82.2 만드는 방법(설계)

**원칙**
1. 물체마다 Blender에서 **미리 조각낸 모델 + 미리 구운 무너지는 애니메이션**(강체 물리로 계산해 키프레임으로 굽기)을 만든다. 게임은 그 애니메이션을 틀기만 한다 → 매번·모든 화면에서 같은 모습. 실시간 물리를 쓰지 않아 가볍다.
2. 조각은 **재질에 맞게** 나눈다(예시 사진 기준).

| 재질 묶음 | 나누는 방식 | 예 |
|---|---|---|
| 나무·판자(상자·벤치·울타리·간판·카트) | 판자 단위로 나눔(원래 판 경계 + 길쭉한 쪼개짐), 조각마다 두께 | 사진 1·3 |
| 얇은 껍데기(드럼통·통·랜턴 갓·컵케이크 포장) | 얇은 껍데기 파편(구부러진 판) + 뚜껑·바닥은 덩어리 | 사진 2 |
| 덩어리(돌·사탕·케이크·초콜릿·쿠키·바위) | Voronoi 덩어리 + 작은 부스러기(대 20 %·중 50 %·소 30 %) | 명세서 §2.2 |
| 건물·텐트·술래방 | 벽·지붕·기둥 단위로 크게 + Voronoi 덩어리 + 작은 잔해. 맞은 쪽부터 무너짐 | 사진 4 |
| 가는 물체(가로등·기둥·사탕 지팡이) | 2~4토막으로 꺾여 쓰러짐 | |

3. 조각 수: 소품 8~16, 큰 소품 16~24, 텐트 20~30, 건물(이미 30~60), 술래방 30~40. 소품 조각 모델은 원본 삼각형 수 이하.
4. 단면(안쪽 면)은 재질 묶음별 안쪽 재질(나무 결·사탕 속·초콜릿 속·돌). 지금 건물의 `M_Fracture_Inner_*`와 같은 방식.
5. 금: **데칼**(지금 3단계 재질 판). 명세서 2단계 "큰 균열 + 소량 파편"은 조각 모델에서 작은 조각 2~3개만 미리 떨어뜨려 보여 준다(큐브 아님).

**애니메이션 방향 문제와 해결**
- 조각은 원본과 딱 겹쳐야 하므로 실행 중에 조각 묶음을 돌릴 수 없다. 대신 Blender에서 **네 방향(앞·뒤·왼쪽·오른쪽에서 맞음) 애니메이션**을 굽고, 맞은 쪽(거대 괴물 몸·마녀 내리친 곳)에 가장 가까운 것을 고른다. 소품은 바깥으로 터지는 1개(방향 무관)로 충분하다.
- 땅 높이가 다른 곳(진저브레드 비탈)은 마지막에 조각을 땅에 맞춰 내린다(지금 `RubbleGround`처럼 아래 바닥을 한 번 레이캐스트).

**Blender 일괄 처리(새 스크립트 `fracture_batch.py`, 지금 `frac_one.py` 확장)**
```python
# 한 물체: OBJ 불러오기 → 재질 묶음별 나누기 → 강체 굽기 → FBX(조각 메시 + 애니메이션 4개)
KIND_RULES = {"wood": plank_split, "shell": shell_split, "chunk": voronoi_split, "building": structural_split, "pole": pole_split}

def bake(pieces, push_dir, frames=75):          # 30 fps × 2.5초
    scene.rigidbody_world.point_cache.frame_end = frames
    ground = add_ground_plane()                  # 원본 바닥 높이
    for p in pieces:
        bpy.context.view_layer.objects.active = p
        bpy.ops.rigidbody.object_add(); p.rigid_body.mass = volume(p) * DENSITY[kind]
        p.rigid_body.collision_shape = 'CONVEX_HULL'
    apply_impulse(pieces, push_dir)              # 첫 프레임 속도(맞은 쪽 반대로), 위쪽 조각은 늦게 풀림
    bpy.ops.rigidbody.bake_to_keyframes(frame_start=1, frame_end=frames, step=2)
    action_name = f"Collapse_{dir_name(push_dir)}"   # FBX 안 애니메이션 이름
```
- 같은 시드를 쓰므로 다시 돌려도 같은 결과(재현 가능).
- 내보내기: `Assets/09. Environment/Fractured/<이름>_Fractured.fbx` 한 파일에 조각 메시들 + 애니메이션(Collapse_PX/NX/PZ/NZ 또는 Burst). 파일이 많으므로 하루치 묶음(재질 묶음별)으로 나눠 돌리고 사진으로 확인한다.

**Unity 쪽**

1) 내보내기 도구 확장 — 지금은 건물만 OBJ로 내보낸다. 소품·텐트·계단·술래방·마녀 대상까지(종류마다 하나: 이름 끝 ` (3)`·`_02` 떼고 같은 프리팹이면 한 번).

2) `FracturedModelSO`에 애니메이션 클립 넣기
```csharp
public class FracturedModelSO : ScriptableObject
{
    public const string ResourceFolder = "Escape/Fractured/";
    [SerializeField] private GameObject model;
    [SerializeField] private AnimationClip[] collapse = new AnimationClip[0]; // 0 = 바깥으로 터짐(소품) 또는 +X,-X,+Z,-Z(건물)
    [SerializeField] private FractureStyle style;                             // Wood·Shell·Chunk·Building·Pole
    public AnimationClip ClipFor(Vector3 localPush) => ...; // 맞은 방향에 가장 가까운 것
}
```

3) 조각 재생(새 `Escape/Giant/FracturePlayer.cs`) — Animator 컨트롤러 없이 Playables로 클립 하나를 튼다. 끝나면 작은 조각은 지금처럼 투명하게 사라지고(FragmentFader) 큰 잔해만 남긴다. 같은 종류 소품은 조각 인스턴스를 풀로 다시 쓴다.
```csharp
public sealed class FracturePlayer : MonoBehaviour
{
    private PlayableGraph graph;
    public void Play(AnimationClip clip, System.Action done)
    {
        var animator = gameObject.GetComponent<Animator>() ?? gameObject.AddComponent<Animator>();
        graph = PlayableGraph.Create("Fracture");
        var output = AnimationPlayableOutput.Create(graph, "out", animator);
        output.SetSourcePlayable(AnimationClipPlayable.Create(graph, clip));
        graph.Play();
        StartCoroutine(Finish(clip.length, done));
    }
    private void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
}
```

4) `DestructionPresenter` — 큐브 코드(`NewPiece`·`Debris`·`pieces` 풀) **삭제**, 모두 조각 모델로
```csharp
private void OnLevel(DestructibleUnit u, int from, int to, bool animate)
{
    ...
    if (!u.Broken) { AddDecal(u, to); if (to == u.HitsToBreak - 1) ChipPieces(u); Wobble(...); Dust(...); return; }
    StartCoroutine(PlayFracture(u, PushDirection(u)));   // 소품·텐트·건물·계단·술래방 모두 같은 길
}

private IEnumerator PlayFracture(DestructibleUnit u, Vector3 push)
{
    FracturedModelSO set = ResolveSet(u, out bool loading);           // 비동기(§73.11) — 소품도 같은 방식
    while (set == null && loading && ...) yield return null;
    DestructionNet.SetBroken(u, true);                                 // 원본 숨김(판정 상태는 그대로 방 속성)
    if (set == null || IsFar(u)) { Dust(...); yield break; }           // 멀거나 모델이 없으면 먼지만 — 큐브 없음
    GameObject inst = FracturePool.Get(set, u.ModelRoot);              // 원본 자리·크기 그대로
    inst.GetComponent<FracturePlayer>().Play(set.ClipFor(u.ModelRoot.InverseTransformDirection(push)), () => Settle(inst, set));
    GameAudio.PlayAt(SoundFor(set.Style), u.Center); Shake(...); Dust(...);
}
```
- `PushDirection`: 거대 괴물이 때렸으면 거대 괴물 → 물체 방향, 마녀면 내리친 곳 → 물체, 술래방은 아래(가운데에서 솟음).
- 소리: 재질 묶음별(나무 부서짐·금속·돌 무너짐) — 지금 `WitchShatter` 소리 하나를 묶음별로 나눌지는 Q3.

5) `DestructibleCatalog` — 지금 `FractureName`은 건물에만 붙는다. 소품·텐트·계단도 종류 이름으로 붙인다.
```csharp
u.FractureName = FractureNames.Has(BaseName(child.name)) ? BaseName(child.name) : null; // "CF_Bench (3)" → "CF_Bench"
```

6) `MonsterRoomBreak.BuildUnit` — `FractureName = "MonsterRoom_" + 씬 이름`.

7) `WitchShatter` — 큐브 풀 삭제. 대상마다
   - 부서지는 목록에 있는 물체(또는 그 묶음 안에 있음) → 같은 조각 모델·애니메이션(마녀 내리친 곳에서 바깥 방향).
   - 목록 밖(탈출구 등) → W0에서 센 종류에 조각 모델을 만들어 같은 방식. 끝까지 모델이 없으면 가라앉으며 먼지(큐브 없음).
   - 한 번에 수백 개가 부서지므로 카메라에서 가까운 **40개만 조각**, 나머지는 먼지 + 가라앉기(판 끝 장면이라 판정과 무관).
   - 쿠키·괴물 몸(`ShatterBody`) → 큐브 대신 부스러기 파티클(쿠키 부스러기 색, §45 크럼 색) — Q2.

8) 규칙 수(명세서 §1과 다른 점)
   - 명세서: 건물 **3번**에 무너짐, 일반 물체는 닿으면 바로. 지금: 건물 4번(`DestructibleGrade.Building = 4`), 텐트 2번, 소품 닿으면 바로, 계단 10번. → Q1.
   - 데칼 단계: 3번이면 1번째 = 작은 금, 2번째 = 큰 금 + 작은 조각 2~3개, 3번째 = 붕괴(명세서 §4 표 그대로).

**성능·용량**
- 조각 모델은 맞을 때만 그 종류만 비동기로 읽는다(지금 건물 방식). 소품 87종 × 약 0.1~0.4 MB 예상.
- 실행 중 물리 없음(애니메이션만). 조각에는 충돌체를 넣지 않는다 — 잔해가 길을 막지 않음(지금과 같음, 명세서 §10 "잔해는 시각 효과만").
- 동시 붕괴 상한(지금 3채)·조각 인스턴스 풀·멀면 먼지만은 그대로 둔다.

### 82.3 ② 헬리콥터 모자 — 지금 코드와 고침

`Escape/PlayerInventory.cs`
```csharp
if (PlayerInput.UseToolPressed && EscapeManager.ActionsAllowed && !IsPointerOverUi() && HeldItem != null && HeldItem.IsTool)
    toolUser.Use(Selected, HeldItem);                       // 아이템 사용 키(기본 마우스 왼쪽)

// 헬리콥터 모자: 들고 E — 근처에 E로 쓰는 사물이 없을 때(Request1009Plan.md §25.5 H)
if (PlayerInput.InteractPressed && EscapeManager.ActionsAllowed && !CharacterInteractor.HasFocus
    && HeldItem != null && HeldItem.IsTool && HeldItem.Tool.Kind == ToolKind.HeliHat)
    manager.Request(EscapeOp.HatFly, Selected);             // ← E
```
`ToolSO.UsedByClick`이 HeliHat을 빼서 `ToolUser.Use`가 무시한다.

고침
```csharp
if (PlayerInput.UseToolPressed && EscapeManager.ActionsAllowed && !IsPointerOverUi() && HeldItem != null && HeldItem.IsTool)
{
    if (HeldItem.Tool.Kind == ToolKind.HeliHat) manager.Request(EscapeOp.HatFly, Selected); // §82: 아이템 사용 키로 통합
    else toolUser.Use(Selected, HeldItem);
}
// (E로 쓰던 블록 삭제)
```
- `ToolSO.cs` 주석 "들고 E" → "들고 아이템 사용 키". 방장 쪽(`EscapeAuthority` HatFly)은 그대로.
- 아이템 설명·키 안내 UI에 E가 적힌 곳이 있으면 함께 바꾼다(H1에서 확인).
- 시험: 모자 들고 마우스 왼쪽 → 떠오름, E로는 안 뜸, E 상호작용(문·상자)은 그대로.

### 82.4 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| H1 | 헬리콥터 모자 아이템 사용 키 + 안내 문구 + EditMode·Play Mode | |
| W0 | 마녀가 부수는 목록 밖 물체 종류를 맵마다 세기, 소품 87종 재질 묶음 분류표(사진과 함께 확인 받기) | |
| B0 | Blender 시범 4종: 나무 상자(CHO_Crate)·드럼통(GIN_UG_Barrels)·사탕 소품(GIN_Cupcake)·텐트(MO_Tent) — 조각 + 애니메이션 사진·영상으로 **확인 받은 뒤** 일괄 진행 | |
| B1 | 소품 87종 일괄(재질 묶음별) | |
| B2 | 텐트 3·계단 1·술래방 5 + W0 대상 | |
| B3 | 건물 38종: 지금 조각 그대로 4방향 애니메이션만 굽기 | |
| U1 | 내보내기 도구 확장·`FracturedModelSO` 클립·`DestructionRulesSetup` 모든 종류 | |
| U2 | `FracturePlayer`·`FracturePool`·`DestructionPresenter` 큐브 삭제·`DestructibleCatalog` 종류 이름 | |
| U3 | `MonsterRoomBreak`·`WitchShatter` 조각 모델로 | |
| U4 | 규칙 수(Q1)·데칼 2단계 작은 조각·재질별 소리(Q3) | |
| T | EditMode(모든 종류에 모델·클립 있음, 큐브 생성 0)·Play Mode 맵 5개(거대 괴물 걷기·밟기·술래방·마녀) 사진·프레임 시간 | |
| DOC | 결과 | |

### 82.5 확인 질문

- **Q1** 건물을 명세서대로 **3번**에 무너지게 바꿀까요(지금 4번)? 텐트(지금 2번)·계단(지금 10번)은 그대로 둘까요?
- **Q2** 마녀가 부술 때 쿠키·괴물 몸이 터지는 것(지금 몸 색 큐브)도 큐브 대신 **부스러기 파티클**로 바꿀까요?
- **Q3** 부서지는 소리를 재질별(나무·금속·돌/사탕)로 새로 만들까요, 지금 소리 하나로 둘까요?
- **Q4** 시범 4종(B0)을 먼저 보여 드리고 확인 받은 뒤 나머지 약 130종을 일괄로 만드는 순서로 갈까요? (모델이 많아 일괄 처리에 시간이 꽤 걸린다)

### 82.6 결정(2026-11-16)

- Q1 건물은 지금처럼 **4번**. Q2 몸 터짐 → **부스러기 파티클**. Q3 재질별 소리 **새로 만들어 들려 주기**. Q4 **시범 4종 먼저** 확인 → 일괄.

### 82.7 진행(2026-11-16)

| 단계 | 내용 | 상태 |
|---|---|---|
| H1 | 헬리콥터 모자: `PlayerInventory` E 경로 삭제, 아이템 사용 키(기본 마우스 왼쪽)로 `HatFly`. 시험용 `PlayerInput.EditorUseToolPress`(그 프레임 동안 유지 — 춤 취소와 인벤토리가 같은 프레임에 읽어도 됨). Play Mode: E → 그대로(높이 0), 사용 키 → 떠오름(26.7 m)·모자 사용됨 | ✅ |
| Q2 | `WitchShatter.ShatterBody`: 큐브 → 부스러기 파티클(불규칙 조각 4종 2×2 그림·몸 크기에 맞춘 크기·색 변화·땅에 튕겨 구름·끝에 사라짐, 충돌 품질 High — Medium은 땅을 뚫었다). Play Mode 사진 `sfx_preview/crumb_grid.png` | ✅ |
| Q3 | 소리 6종 합성(`sfx_preview/break82/`): 나무·금속 껍데기·사탕/돌·텐트·건물 붕괴(3.6 초)·몸 부스러짐 → 사용자 청취 대기 | ✅(청취 대기) |
| W0 | 소품 87종·텐트 3·계단 1 재질 묶음 제안표 `sfx_preview/frac_classes.md`(나무 18·껍데기 14·덩어리 34·가는 물체 16·천 9) | ✅(확인 대기) |
| B0 | 시범 4종 Blender(`frac82.py`): 나누기 → 1~3프레임 날려 보내기(애니메이션) → 4프레임부터 강체 → 키프레임으로 굽기 → FBX(조각 + 애니메이션) | ✅(확인 대기) |

**시범 결과**

| 물체 | 방식 | 조각 | 2초 뒤 가장 먼 조각 | FBX |
|---|---|---|---|---|
| CHO_Crate(나무 상자) | 판자 부품을 가까운 것끼리 10묶음 + 0.6 m 넘는 판은 비스듬히 한 번 부러짐(나무 단면) | 20 | 3.1 m | 412 KB |
| GIN_UG_Barrels(드럼통 2개) | 통마다 둘레 5칸 × 위아래 2칸, 테두리 띠는 통에 붙음, 두께 2.5 cm | 20 | 3.7 m | 617 KB |
| GIN_Cupcake | Voronoi 덩어리 + 반죽색 단면 | 12 | 2.1 m | 367 KB |
| MO_Tent | 천·기둥 큰 판 28장, 두께 4 cm, 3초 동안 주저앉음 | 28 | 8.6 m(텐트 10 m) | 2.1 MB |

- 고친 문제: 판자 부품이 762개라 처음엔 220조각 → 묶음(k-평균). 텐트는 큰 판이 같은 회전 속도로 돌아 끝이 초속 36 m로 이웃을 쳐서 터짐 → 회전을 크기에 맞춰 줄이고, 얇은 천 판끼리는 부딪히지 않게(땅하고만) 함. 이웃 조각과 겹쳐 시작하지 않게 조각을 아주 조금 줄여 틈을 둠.
- 미리보기: `sfx_preview/pilot4_grid.png`(처음·0.2초·0.5초·끝), 영상 `sfx_preview/frac_<이름>.mp4`
- 아직 Unity에 넣지 않음(시범 FBX는 `Temp/frac82/`). 승인 뒤 B1(87종 일괄)·U1~U4.

### 82.8 결과(2026-11-16)

| 단계 | 내용 | 상태 |
|---|---|---|
| B1 | 소품·텐트·계단·술래방 96종 일괄(`frac82.py` + `batch82.py`): 나무 18·껍데기 14·덩어리 34·가는 물체 16·천 9·술래방 5, 조각 1,776개·FBX 66 MB. 고친 것: 기계·통(껍데기)은 몸통마다 나눠 200~1,000조각 → Voronoi N개(13~20), 벤치·울타리·텐트는 크기의 3~6배 날아감 → 세기 줄임(CALM 0.5), 술래방 2곳(사탕 숲·테스트 베이커리)은 뿌리가 누워 있어 옆으로 쓰러짐 → 위쪽을 Z로 돌려 굽고 뿌리에 되돌림, 배경 집(면 12개 상자)은 조각 0 → 잘게 나눔. 사진 `sfx_preview/frac82_sheet_1.jpg`·`_2.jpg`(처음·끝) | ✅ |
| B3 | 건물 38종 4방향 애니메이션(`bld82.py`): 지금 조각 그대로, 맞은 쪽 반대로 밀고 아래부터 풀림(위는 0.5초까지 늦게) → 애니메이션만 든 `<이름>_Collapse.fbx`(조각 이름과 같은 빈 물체, 96프레임 × 4를 이어 붙임 — Unity가 `Collapse_0~3`으로 자름). 고친 것: 땅 강체 상자가 물체 원점 가운데라 밑동 조각과 겹쳐 수백 m 튕김 → 상자 원점을 땅 가운데로, 조각 층을 `i % 19`로 나눠 겹친 둘이 튕김 → 경계 상자가 닿는 조각끼리 다른 층(그래프 색칠, `frac82.py`도 같게). 가장 먼 조각 = 건물 높이 이하(38/38) | ✅ |
| U1 | `FracturedModelSO`에 클립·방향(`pushes` — 클립 끝 자세에서 조각들이 평균으로 움직인 수평 방향, 모델 뿌리 기준)·재질 묶음(`FractureStyle`)·`ClipFor`. `DestructionRulesSetup`: 건물 38(`FracturedNames`) + 소품 96(`PropFracturedNames`, `Props82/`·`_styles.txt`) 모두 담기·방향 재기. FBX 가져오기: Generic·애니메이션·재질 이름으로 다시 잇기 | ✅ |
| U2 | 새 `FracturePlayer`(감싸개 = 원본 노드 위치·회전·크기, `AnimationClip.SampleAnimation`, 소품은 끝나고 2.5초(텐트 4초) 뒤 작아지며 사라지고 풀로 다시 씀). `DestructionPresenter`: 큐브 코드(`Debris`·`NewPiece`·조각 풀) 삭제, 소품·텐트 `SmallBreak`, 건물·계단 `Collapse`가 구운 애니메이션(거대 괴물이 밟은 쪽 → 물체 방향에 가장 가까운 클립) 뒤 작은 조각 투명하게 사라짐·큰 잔해 8개 남김, 무너지기 한 번 전 맞은 자리 작은 조각 3개 떨어짐(`ChipPieces`). `DestructibleCatalog`: 소품·텐트·계단은 종류 이름(`KindName`)으로 조각 모델 | ✅ |
| U3 | `MonsterRoomBreak`: `FractureName = MonsterRoom_<씬>`(판 시작 때 미리 읽음). `WitchShatter`: 큐브 풀·`Burst` 삭제 — 대상 묶음을 부서지는 목록 물체 단위로 나누고, 마녀가 보이면 카메라 가까운 40개 조각 모델을 미리 읽어 두었다가 그 40개는 구운 애니메이션(내리친 곳 → 바깥), 나머지는 먼지만. 몸 부스러기에 소리 | ✅ |
| U4 | 소리 6종 연결(`SoundId` 750~755, `Assets/10. Audio/SFX/Escape/`, 목록 다시 만듦): 나무·껍데기·사탕/돌/가는 물체·텐트·건물/계단/술래방 붕괴·몸 부스러짐. 건물 4번 그대로(Q1) | ✅ |
| W0 | 마녀가 부수는 목록 밖 물체: 사탕 숲 1,038개 대상 중 조각 40·먼지 998(목록 밖은 종류 이름이 같은 모델이 있을 때만 조각) | ✅ |
| T | EditMode `Request1119Tests` 7/7(종류마다 모델·클립, 건물 4방향이 서로 다름, `ClipFor`, `KindName`, 맵 5개 모든 부서지는 물체·술래방에 모델, 첫 프레임이 원본과 겹침, 큐브 코드 없음, 재질별 소리). 전체 486개 중 483 통과 — 실패: `TwistedTests` 로비 배경(§79 로비 스킨으로 바뀐 것을 시험이 몰랐음 → 시험 고침, 통과), `Request1114Tests` 마녀 10분(시험 스크립트가 남긴 정적 값 — 다시 돌려 통과), `Request1107Tests` 거대 괴물 등장 30 %(에셋 `SpawnChance`가 1.0 — §76 때부터, 이번 작업과 무관). Play Mode(사탕 숲): 소품 4종·텐트·건물 부서짐 사진 `sfx_preview/frac82_play_cf2.jpg`(큐브 0), 술래방 `frac82_room_cf.jpg`(벽이 바깥으로 무너짐, 바로 선 채), 마녀 `frac82_witch_cf.jpg`(조각 40·먼지 998·큐브 0), 오류·경고 0 | ✅ |

- 실행 중 물리 없음 — 모든 화면이 같은 모습. 조각에는 충돌체 없음(잔해가 길을 막지 않음).
- 비탈에서 조각이 땅에 맞춰 내려오지는 않는다(Blender 땅 = 원본 가장 낮은 점). 고정 배치 맵은 맵이 정적 배치라 "가라앉기" 대신 먼지만.

## 83. 사탕 숲 재료방 원기둥·술래방 다시 만들기·쿠키 초콜릿 단추·안전벨트 재료 모델(2026-11-16)

요청: ① 사탕 숲 재료방마다 있던 원기둥 없애기 ② 사탕 숲 술래방을 다시 모델링(예전 테스트 씬 술래방이라 어울리지 않음) ③ 기본 쿠키 앞 단추를 초콜릿 단추로 ④ 놀이공원 안전벨트 재료를 다른 모델로 — ③④는 미리보기 먼저.

결정(질문 답): 술래방 = **둥근 방 25 m**(다른 맵과 같은 크기·문 12·3·6·9시) · 콘셉트 **무너진 과자 오두막**.

| 단계 | 내용 | 상태 |
|---|---|---|
| S1 | 원기둥 = `Socket_Bld`(재료 꽂는 자리 원기둥, `CandyForestAssets` 기본 원기둥). `CF_Bld_Q1~Q4` 프리팹에서 지움, 빌더도 더는 만들지 않고 남은 것을 지운다. `QuadrantBuilding`의 꽂는 자리 색은 없으면 건너뛴다(null 확인) | ✅ |
| R1 | Blender `gin/cfroom.py`(진저브레드 도구·재질 재사용): 쿠키·진저브레드 블록 벽(높이 3.6~6.4 m 들쭉날쭉, 위 블록 빠짐·무너진 구간 4곳)·부서진 크림 테두리·깨진 창 8·벽에 기대 쓰러진 초콜릿 서까래/쿠키 지붕판·잔해 더미·사탕 지팡이 문기둥 + 부러진 초콜릿 상인방·등불 4, 바닥(초콜릿 + 쿠키 테두리 + 보라 빛 금 + 부스러기)은 따로 `CF_MonsterRoomFloor`(무너질 때 남음, 위 끝 0.57 m), 문짝 `CF_MonsterRoomDoor`(흰 막대사탕 창살·초콜릿 가로대·금 간 쿠키 판). 가운데 반지름 8.5 m 비움. 49k + 5k 삼각형, 사진 `sfx_preview/cf_room_v1.jpg` | ✅ |
| R2 | Unity: FBX 3개(`09. Environment/CandyForest/Models`, 재질 = 진저브레드 `M_GIN_*` 이름으로 다시 잇기 + 새 `M_GIN_glow_crack`), 프리팹 3개. 씬 `MonsterRoom`: 예전 네모 벽·문·장식 지우고 뿌리 회전(90°) 바로잡음, 모델·바닥 + `RoundMapKit.RoomRing`(9 m 상자 고리) + 문 4 + 분홍 문빛, 가드 안쪽 반 폭 8 m. 예전 붉은 용암 바닥판·용암 타일 9개 지움. `CandyForestMapBuilder.BuildMonsterRoom`·`BuildTiles`도 같은 결과를 만들게 고침(`EscapeMapSetup` 뒤 가드 다시 묶음) | ✅ |
| R3 | NavMesh 다시 굽기(미끼 AI 97 %·거대 괴물 100 % 걸을 수 있음), 술래방 조각 모델 `MonsterRoom_CandyForest` 다시(26조각, 뿌리 바로 섬 → 위쪽 보정 필요 없음) | ✅ |
| R4 | 시험: `Request1019Tests`(원기둥 없음)·`Request1021Tests`(문 = 둥근 벽 가운데 12.2 m, 가드 8 m, 대각선은 벽 고리)·`Request1118/1119` 26/26. Play Mode: 거대 괴물이 솟으며 새 방이 무너짐(바닥은 남음) `sfx_preview/cf_room_break83.jpg`, 방 사진 `cf_room_unity.jpg`. 전체 486 중 482 → 시험 고친 뒤 실패는 `SpawnChance` 1.0 하나(이번과 무관) | ✅ |
| B1 | 쿠키 단추: 모델(`Cookie_Idle.fbx` 스킨 메시 하나, 64 px 크림 단색 텍스처)의 가슴 앞 볼록한 단추 두 개(앞면보다 7 cm 나옴) 꼭짓점 954개를 골라 텍스처의 빈 칸(UV 0.02~0.23, 0.38~0.49)에 칠한 초콜릿색으로 — 미리보기 `sfx_preview/cookie_choc_buttons.jpg`(왼쪽 지금·가운데·오른쪽 바꾼 뒤) → **적용**(사용자 승인): 새 `Editor/Cookie/CookieChocolateButtons.cs`(가져오기 후처리 — `Cookie_Idle.fbx` 단추 꼭짓점 4,959개 UV를 초콜릿 칸으로, FBX·뼈·아바타는 그대로) + `Cookie_BaseSkin_A_Color.png` 초콜릿 칸. Unity 사진 `sfx_preview/cookie_choc_unity.jpg` | ✅ |
| B2 | 안전벨트 재료 `ITEM_Seatbelt` 새 모델(`sb/seatbelt.py`): 납작한 보라 띠(금 박음질 두 줄·가운데 짙은 결)가 한 바퀴 감기고 검은 버클(빨간 누름 단추)·은색 걸쇠(혀)·길이 조절 고리. 크기 0.59 × 0.31 × 0.25 m(예전과 같음), 재질 = 공용 `ME_*` — 미리보기 `sfx_preview/seatbelt_new.jpg`(왼쪽 지금) → **적용**: `ITEM_Seatbelt.fbx` 같은 파일에 덮어씀(아이템·상자·손에 든 모습 모두 그대로 이어짐), 재질 이름으로 다시 잇기, 아이콘 `Icon_Seatbelt.png` 다시 굽기(`ItemIconBaker.Render`). Play Mode(놀이공원): 쿠키가 새 안전벨트를 들고 초콜릿 단추가 보임 `sfx_preview/play83_cookie_belt.jpg`. 전체 시험 486 중 485(실패 = `SpawnChance` 1.0, 이번과 무관) | ✅ |

## 84. 얼굴 없는 캐릭터 4종으로 교체(2026-11-17)

요청: 표정을 2D로 덮어 씌울 수 있게 얼굴(눈·입)을 지운 캐릭터 4종(`Charatctor/얼굴 없는 *.zip`, Meshy)을 게임에 반영 — 얼굴만 붙일지 다시 리깅할지 판별 → **다시 리깅**(얼굴만 붙이면 목 이음새·텍스처 2장, 몸 전체가 1~7 cm 다름, 에이드공주는 머리 모양도 다름). 동작이 지금과 같은지 확인한 뒤 적용(사용자 승인). 정체성 장식(마카롱 수염·몽블랑 외눈 안경·마들렌 볼·에이드 잔 위 볼/레몬)은 남아 있다.

| 단계 | 내용 | 상태 |
|---|---|---|
| R0 | 판별: 새 모델 = 뼈 없는 메시 하나(15~22만 면)·같은 T자·같은 키. §45 자동 리깅 스크립트(`bl/rig.py` → `bl/rig_faceless.py`)로 같은 Mixamo 뼈 25개 + 휴머노이드 → 같은 파일 이름으로 바꾸면 프리팹·동작·아이템 손 위치가 그대로 이어짐 | ✅ |
| R1 | 리깅 고침: ① 몽블랑 — 외눈 안경 줄 같은 떠 있는 작은 조각 때문에 열 가중치가 통째로 실패 → 대리 메시에서 1 % 미만 조각 빼기 ② 마들렌 잉어 — 새 모델 등 뒤 붕어 꼬리(바닥까지)를 발뒤꿈치로 읽어 다리가 찢어짐 → 예전 NoTail처럼 꼬리 지우고 구멍 메움(`cut_tail`) ③ 어깨 옆 머리카락 때문에 어깨가 바깥으로 → 잉어 어깨 0.23 m 고정 ④ 이름 = `Armature`·`<이름>_Body`·`<이름>_Albedo/Normal`(살아 있는 Blender 새 장면에서만 작업, 사용자 장면 그대로). 에이드공주는 사용자가 파일을 바꿔 줌(Pink Lemonade Bot — 잔 머리) → 다시 리깅 | ✅ |
| R2 | 동작 비교(시험 폴더 `Assets/_RigTest`, Unity에서 지금 동작 클립 7개 걷기·달리기·물풍선·점프·망치·주먹·옆걸음, 앞·옆): 지금 모델과 같은 동작, 골반·머리·발 1~3 cm·팔 관절 1~2 cm(에이드 어깨 +7 cm = 부푼 소매) — 사진 `sfx_preview/rig_fix_*.jpg`, `rig_fix_Lemonade_v2.jpg` | ✅ |
| R3 | 적용: 예전 FBX·텍스처 백업 `_CleanupBackup/2026-11-17/Characters/`, `Assets/Animation/Characters/<이름>/CHR_<이름>.fbx`·`<이름>_Albedo.png`·`<이름>_Normal.png` 덮어씀(GUID 그대로), 아바타 뼈대 자세를 새 모델로 다시 만듦(예전 뼈 자리가 남으면 아바타가 깨짐 — 시험 중 실제로 발생), `CharacterBuilder.Build()`로 프리팹·가루 색 다시 | ✅ |
| T | EditMode 전체 485/486(실패 = `SpawnChance` 1.0, 이번과 무관) + 새 `Request1120Tests` 2/2(휴머노이드·이름·뼈 25·면 수, 팔 가중치가 머리로 새지 않음). Play Mode(진저브레드): 캐릭터 4종 망치(몸 겹침 예전 3~4번 → 0~1번)·글러브 가드/원투·한 손 들기·스턴건 손잡이·옆걸음/뒷걸음·몸 돌리기, 1인칭 팔 + 스턴건 `sfx_preview/c84_firstperson.jpg`, Console 오류 0 | ✅ |
| R4 | 마들렌 잉어 다시(사용자가 새 FBX — 꼬리 없는 "Cupcake Sailor Chick", 13:46): 처음 판은 등 뒤 꼬리를 지우고 메운 자리가 부자연스러웠음(사용자 지적) → 새 모델로 교체. 팔이 지느러미 머리보다 짧아 팔 끝을 머리 옆에서 잡던 문제 → `ARM_ZMAX`(머리 아래에서만 팔 끝 찾기). Blender MCP에서 리깅 → `CHR_Bungeo.fbx`·텍스처 교체·아바타·프리팹. 동작 7개 앞·옆 비교(원래 얼굴 있던 판과 같음) `sfx_preview/rig_Bungeo_v3_motion.jpg`, 시험 60/60, Play Mode 망치(겹침 0)·글러브·한 손·스턴건·옆걸음/뒷걸음·1인칭 팔 `bungeo_v3_play.jpg`, Console 오류 0 | ✅ |

## 85. 테스트 모드에서 캐릭터 고르기(2026-11-17)

요청: "테스트 모드에서 캐릭터를 고를 수 있는 환경이 있어?" → 없었음(오프라인 방은 늘 기본 캐릭터) → 추가.

| 단계 | 내용 | 상태 |
|---|---|---|
| C1 | `OfflineModeBootstrap`에 **Start Character**(0 쿠키·1 마카롱·2 몽블랑·3 에이드공주·4 붕어빵 소년 — `SkinCatalog` 순서) — 오프라인 방에 들어갈 때 적용. 플레이 중 **F9 = 다음, Shift+F9 = 이전**(오프라인 방·쿠키일 때만). 내 `SkinIndex`를 바꾸고, 방에 `CharacterAssignments`가 있으면 내 칸도 바꿔서 `PlayerSkinApplier`가 모델을 다시 씌움. 화면 왼쪽 위에 "Character  번호 이름   F9 next (Shift = prev)" 한 줄 | ✅ |
| T | `Request1120Tests.OfflineCharacterTest_CyclesThroughCatalog`(앞·뒤로 돌기·0개일 때) 통과, 컴파일 0. Play Mode(진저브레드, 새 방): 시작 2 → 몽블랑 아바타, 3 → 에이드공주, 4 → 붕어빵 소년, 0 → 쿠키 모델 교체 확인, Console 오류·경고 0 | ✅ |

쓰는 법: 씬에 `OfflineModeBootstrap`이 있어야 함(지금 빌드 씬에는 없음 — `MapPlaytestDriver`가 플레이 시험 때 넣거나, 시험할 씬에 빈 오브젝트를 만들어 붙임). 인스펙터 "Character test" → Start Character, 플레이 중 F9.

## 87. 뿅망치 쥐는 곳·들기 자세·내려찍기 몸 뚫림(2026-11-17)

요청: 망치를 잡은 모습이 이상함 — 두 손이 자루 끝을 쥐어야 함(사진 네모 부분), 참고 사진처럼 몸 앞에서 대각선으로 들기, 내려찍을 때 몸을 뚫음(마카롱).

| 단계 | 내용 | 상태 |
|---|---|---|
| H1 | 쥐는 곳: 오른손이 자루 아래 40 %(머리 바로 아래)를 쥐어 손 밖으로 자루가 0.4 m 튀어나왔음 → 두 손이 자루 끝을 쥠(왼손 손목에서 6 cm 위가 자루 끝, 오른손은 지금 손 간격만큼 위 — `HeldItemPresenter.ApplyHammerGrip`, 매 프레임 손 간격을 따라감) | ✅ |
| H2 | 들기 자세: 클립(`Cookie_HammerHold`)은 두 손을 가슴 앞에 수평으로 두어 망치가 옆으로 길게 뻗었음. 어깨에 걸치기는 머리가 큰 4종(머리 폭 1.2 m 안팎 + 망치 머리 반지름 0.48 m)에서 어느 방향이든 머리와 겹쳐 불가 → 참고 사진처럼 Action 층 IK로 두 손을 몸 앞 대각선 자루 위에(아래 손 배 앞, 망치 머리 오른쪽 위·얼굴 옆). 내려찍기(Swing) 동안은 IK를 끄고 클립 손을 따라감(0.12초 이어 붙임). `PlayerAnimator` Action 층 IK Pass·`CarryUpperBody` 마스크 손 IK 켬(`ActionLayerBuilder`도 같게) | ✅ |
| H3 | 몸 뚫림: 머리 피하기 판정이 머리를 타원체로 봐서 마카롱처럼 각진 머리의 모서리를 놓침(내려찍고 돌아올 때 0.75에서 8 cm 파고듦) → 둥근 상자(네제곱 합) 판정(`HammerClearance.Overlaps`) | ✅ |
| T | `Request1120Tests` +2(Action 층 손 IK, 머리 모서리 판정), Request1109·1115·1118·1120 24/24. Play Mode(진저브레드) 5종: 들기·내려찍기 0~1(0.025 간격) 망치 머리가 몸에 파고든 곳 0(예전 마카롱 8 cm), 자루는 몽블랑 0.125에서 스침 3 cm 이하. 사진 `sfx_preview/hammer_hold_ik.png` | ✅ |

## 88. 두 손 아이템 — 가로 길이에 맞춰 잡기(2026-11-17 계획)

요청: 두 손으로 드는 물건은 가로 길이가 저마다 다르니, 그 길이에 맞춰 잡는 손 위치가 달라져야 함. 들어 올리는 높이는 지금 상태 그대로(사용자 확인). 애니메이션도 고치고 메서드·클래스도 고칠 것.

### 88.1 지금 코드(읽은 파일 기준)

| 파일 | 지금 하는 일 | 문제 |
|---|---|---|
| `Escape/HeldItemPresenter.cs` `Refresh()` | `cookie.SetCarry(CarryReason.TwoHandedItem, def.LocksSlotSwitch && !isHammer)` → Carry 층 켬, 모델을 `socket`에 붙임 | 아이템 크기를 손 자세에 전혀 쓰지 않음 |
| 같은 파일 `LateUpdate()` | `anchor = CarryPose.HandsCenter(transform, animator)` → `socket = anchor + body * holdOffset`, 회전 `body * holdRotation` | 아이템은 두 손 가운데에 붙기만 함 — 손이 아이템 끝에 있는지 모름 |
| 같은 파일 `TwoHandedIK()`·`RaiseHand()`(§87 뒤 추가, Unity 반영됨) | Carry 층 IK: 손 높이 = 어깨 − 팔 길이 × 0.12, 앞 = 팔 길이 × 0.9, **좌우 = 어깨 폭 × 0.9(`TwoHandWidth`)** | 좌우가 캐릭터 어깨 폭에만 맞음 → 좁은 배터리(0.35 m)는 손이 허공, 넓은 공구상자(0.73 m)는 손이 상자 속 |
| `Unit/PlayerAnimationDriver.cs` `SetCarry()` | 이유(Cookie·TwoHandedItem) 하나라도 있으면 Carry 층 가중치 1 | 쿠키를 들 때와 물건을 들 때 같은 클립(`Cookie_Carrying`) — 쿠키 몸을 팔 위에 눕히는 자세라 물건 옆면을 잡는 손 모양이 아님 |
| `Unit/CarryPose.cs` `HandsCenter()` | 두 손 뼈 가운데 | 그대로 씀(아이템 기준점) |
| `Escape/Data/ItemSO.cs` | `holdType`·`holdOffset`·`holdEuler`·`heldScale`·`gripPoint`(한 손 전용) | 두 손 잡는 폭을 아이템별로 정하는 값 없음 |
| `Escape/EscapeVisuals.cs` `CreateItemModel()` | 프리팹을 `socket` 아래에 그대로 생성 | 모델 루트 크기가 100인 것(마카롱 바퀴)이 있어 **메시 경계만 보면 0.01 m로 잘못 잼** |
| `Unit/HideOrSeekPlayer.cs:443` | 모든 플레이어(내 화면·남의 화면)에 `HeldItemPresenter` 추가 | 계산이 아이템 정의·뼈만으로 정해지므로 네트워크 변경 불필요 |

두 손 아이템 17종 가로 길이(손에 든 방향, Unity에서 잼 — 렌더러 경계, 루트 크기 포함):

| 아이템 | 가로 | 높이 | 깊이 | 비고 |
|---|---|---|---|---|
| Battery | 0.35 | 0.64 | 0.36 | 가장 좁음 |
| CandyCell ×4 | 0.50 | 0.80 | 0.50 | 깊음 |
| ChocolateOil | 0.48 | 0.56 | 0.48 | |
| CookieWheel | 0.60 | 0.60 | 0.26 | 사용자 사진 |
| Gear | 0.67 | 0.63 | 0.19 | |
| MacaronWheel | 0.52 | 0.52 | 0.37 | 모델 루트 크기 100 — 메시 경계로는 0.01 |
| RedButton | 0.58 | 0.38 | 0.58 | |
| Rune ×4 | 0.60 | 0.60 | 0.16 | |
| Seatbelt | 0.59 | 0.25 | 0.31 | |
| Toolbox | 0.73 | 0.57 | 0.36 | 가장 넓음, 가운데가 x −0.06 치우침 |

캐릭터: 쿠키 팔 길이 약 0.5 m·어깨 x ±0.23, 머리 큰 4종 팔 길이 약 0.30 m·어깨 x ±0.20(§87 측정). → 머리 큰 캐릭터는 넓은 물건(0.6 m 이상)의 양 끝을 몸 앞 0.27 m에서 잡으면 팔이 모자람(손 ±0.32 m, 어깨에서 거리 0.33 m > 팔 0.30 m). 계획에 "팔이 모자랄 때" 규칙을 넣는다(88.3 G3).

### 88.2 방향

1. **애니메이션**: 물건 전용 들기 클립 `Cookie_CarryItem`(두 팔을 앞으로 들고 팔꿈치를 살짝 벌림, 손바닥이 안쪽을 보고 손가락을 오므린 쥐기) — 쿠키 몸을 드는 `Cookie_Carrying`과 나눈다. 클립은 기본 자세만 맡고, 폭은 IK가 맞춘다.
2. **계산을 한 클래스로**: 손 위치 계산을 `HeldItemPresenter`에서 떼어 순수 함수 클래스 `TwoHandGrip`(새 파일)으로 — EditMode 시험이 쉬워진다.
3. **아이템 폭 재기**: 렌더러 경계(루트 크기 포함)로 아이템 가로·깊이·가운데를 잰다(`ItemGripMeasure`). 필요한 아이템만 `ItemSO`의 덮어쓰기 값으로 고친다.
4. **손바닥 방향**: 손 IK 회전을 손바닥이 아이템 옆면을 보게 돌린다(손가락 뼈로 손바닥 방향을 재서 — 캐릭터마다 뼈 축이 달라도 같은 결과).
5. **높이 규칙은 그대로**: 어깨 − 팔 길이 × 0.12, 앞 팔 길이 × 0.9(§87 뒤 Unity 반영값).

### 88.3 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| G0 | 지금 상태 정리: Unity에는 높이 IK(어깨 폭 × 0.9)까지 반영. 로컬에만 있는 "폭 맞춤" 초안은 버리고 이 계획대로 다시 짠다 | 완료 |
| G1 | `ItemGripMeasure` — 아이템 폭·깊이·가운데 재기(렌더러 경계, 소켓 기준) | 완료 |
| G2 | `ItemSO` 두 손 잡기 값 3개(자동 0 = 잰 값) + 에셋 빌더 setter | 완료 |
| G3 | `TwoHandGrip.Solve()` — 손 위치·아이템 가운데(팔 길이·몸 앞면·아이템 깊이 고려) | 완료 (+ Fit §88.9) |
| G4 | 손바닥 방향 IK(`PalmInward`) | 완료 |
| G5 | Blender 클립 `Cookie_CarryItem` + Carry 층 상태 `CarryItem` + `PlayerAnimationDriver` 상태 고르기 | 완료 |
| G6 | `HeldItemPresenter` 연결(IK·소켓 위치) | 완료 |
| G7 | 1인칭(§77)·남의 화면·쿠키 들기와 겹칠 때 확인 | 완료 (1인칭은 해당 없음 — §88.9) |
| T | EditMode 시험 + Play Mode 17종 × 5캐릭터 사진·수치 | 완료 (16종 × 5캐릭터 80/80) |
| DOC | 계획 문서·README | 완료 |

#### G1 아이템 폭 재기 — `Assets/02. Scripts/Escape/ItemGripMeasure.cs`(새 파일)

메시 경계(`sharedMesh.bounds`)만 쓰면 마카롱 바퀴처럼 모델 루트 크기가 100인 것을 0.01 m로 잰다 → 꼭짓점 8개를 렌더러의 `localToWorldMatrix` → 소켓 기준 → `holdRotation`으로 옮긴다(크기·회전 모두 포함). `SkinnedMeshRenderer`도 `sharedMesh`로 같은 방법.

```csharp
// 두 손 아이템의 몸 기준 크기(Request1009Plan.md §88 G1). 소켓 회전 = 몸 회전 × holdRotation 이므로
// 소켓 기준 좌표에 holdRotation을 곱하면 몸 기준(오른쪽 x·위 y·앞 z) 크기가 된다. 모델 루트 크기(마카롱 바퀴 100배)도 들어간다.
public readonly struct ItemGripSize
{
    public readonly float HalfWidth, HalfDepth; public readonly Vector3 Center; // Center: 소켓 기준 아이템 가운데(몸 방향)
    public ItemGripSize(float halfWidth, float halfDepth, Vector3 center) { HalfWidth = halfWidth; HalfDepth = halfDepth; Center = center; }
}

public static class ItemGripMeasure
{
    public static ItemGripSize Measure(GameObject model, Transform socket, Quaternion holdRotation)
    {
        Vector3 min = Vector3.one * float.MaxValue, max = Vector3.one * float.MinValue;
        Matrix4x4 toSocket = socket.worldToLocalMatrix;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            Mesh mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
            if (mesh == null) continue;
            Bounds b = mesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = holdRotation * toSocket.MultiplyPoint3x4(r.transform.localToWorldMatrix.MultiplyPoint3x4(c));
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
        }
        if (min.x > max.x) return new ItemGripSize(0.2f, 0.15f, Vector3.zero); // 렌더러 없음 — 기본
        return new ItemGripSize((max.x - min.x) * 0.5f, (max.z - min.z) * 0.5f, (min + max) * 0.5f);
    }
}
```

#### G2 아이템별 덮어쓰기 — `Escape/Data/ItemSO.cs`

자동으로 잰 값이 맞지 않는 모양(손잡이가 따로 있는 것, 둥근 것의 잡는 높이 등)만 고친다. 0이면 자동.

```csharp
[Header("두 손 잡기(§88) — 0이면 모델에서 잰다")]
[Tooltip("두 손 사이 거리의 절반(m, 몸 좌우). 0 = 모델 가로 길이의 절반.")]
[SerializeField, Min(0f)] private float gripHalfWidth;
[Tooltip("손이 잡는 높이(아이템 높이 비율, 0 = 아래 끝, 0.5 = 가운데, 1 = 위 끝).")]
[SerializeField, Range(0f, 1f)] private float gripHeight = 0.5f;
[Tooltip("손이 아이템 끝에서 안쪽으로 들어가는 정도(m). 음수 = 바깥(손바닥이 감쌈).")]
[SerializeField] private float gripInset = -0.02f;

public float GripHalfWidth => gripHalfWidth;
public float GripHeight => gripHeight;
public float GripInset => gripInset;
#if UNITY_EDITOR
public void EditorSetTwoHandGrip(float halfWidth, float height, float inset) { gripHalfWidth = Mathf.Max(0f, halfWidth); gripHeight = Mathf.Clamp01(height); gripInset = inset; }
#endif
```

- `gripHeight`는 G1에서 높이(y)도 재서 `Center.y`를 대신 `min.y + (max.y − min.y) × gripHeight`로 쓴다(가운데 0.5가 지금과 같음).
- 처음에는 모든 에셋이 기본값(자동) — Play Mode 사진에서 어색한 것만 `EscapeAssetsBuilder`에서 `EditorSetTwoHandGrip`으로 고친다.

#### G3 손 위치 계산 — `Assets/02. Scripts/Escape/TwoHandGrip.cs`(새 파일, 순수 함수)

입력은 모두 몸 기준(오른쪽 x·위 y·앞 z). 아이템 가운데를 몸 가운데(x 0)에 두고 두 손을 그 가로 끝에 놓는다. 규칙:

1. 높이·앞: 지금 규칙 그대로 — `y = 어깨 y − 팔 × 0.12`, `z = 어깨 z + 팔 × 0.9`.
2. 몸에 안 박히게: 아이템 뒷면(`z − 깊이/2`)이 몸 앞면(`bodyFrontZ`) + 2 cm보다 앞.
3. 팔이 모자라면(어깨→손 거리 > 팔 × 0.95): 손을 앞으로 덜 뻗는다(같은 좌우·높이에서 닿는 z). 그래도 2번 때문에 아이템이 앞에 있어야 하면, **손은 아이템 옆면의 뒤쪽**을 잡는다(옆면은 깊이 전체가 잡을 수 있는 곳 — 손 z를 `[뒷면 + 5 cm, 앞면 − 5 cm]` 안에서 닿는 곳으로).
4. 그래도 안 닿으면(머리 큰 캐릭터 + 공구상자처럼 아주 넓은 것): 손은 닿는 만큼만(IK가 팔을 다 편 자리), 아이템은 두 손 가운데에 둔다 — 결과 `Reachable = false`로 알려 Play Mode 측정에서 찾는다.

```csharp
// 두 손 아이템을 가로 끝에서 잡는 손 자리(Request1009Plan.md §88 G3). 모든 값은 몸 기준(오른쪽 x·위 y·앞 z).
public static class TwoHandGrip
{
    public const float Drop = 0.12f;     // 어깨에서 팔 길이 × 0.12 아래(§87 뒤 사용자 확인 높이)
    public const float Reach = 0.9f;     // 어깨에서 팔 길이 × 0.9 앞
    public const float MaxStretch = 0.95f;
    public const float BodyGap = 0.02f;  // 아이템 뒷면과 몸 앞면 사이
    public const float SideMargin = 0.05f;
    public const float MinHalfWidth = 0.1f;

    public struct Input
    {
        public Vector3 ShoulderR, ShoulderL; public float ArmR, ArmL;
        public float BodyFrontZ;            // 손 높이에서 몸통 앞면(G6에서 잼)
        public float HalfWidth, HalfDepth, Inset;
    }

    public struct Result { public Vector3 HandR, HandL, ItemCenter; public bool Reachable; }

    public static Result Solve(in Input g)
    {
        float half = Mathf.Max(g.HalfWidth, MinHalfWidth) - g.Inset;          // 손목이 놓일 좌우(가운데에서)
        float y = Mathf.Min(g.ShoulderR.y - g.ArmR * Drop, g.ShoulderL.y - g.ArmL * Drop);
        float wantZ = Mathf.Min(g.ShoulderR.z + g.ArmR * Reach, g.ShoulderL.z + g.ArmL * Reach);
        float itemZ = Mathf.Max(wantZ, g.BodyFrontZ + BodyGap + g.HalfDepth); // 규칙 2
        float zR = HandZ(g.ShoulderR, g.ArmR, half, y, itemZ, g.HalfDepth, out bool okR);
        float zL = HandZ(g.ShoulderL, g.ArmL, -half, y, itemZ, g.HalfDepth, out bool okL);
        return new Result
        {
            HandR = new Vector3(half, y, zR), HandL = new Vector3(-half, y, zL),
            ItemCenter = new Vector3(0f, y, itemZ), Reachable = okR && okL,
        };
    }

    // 옆면(아이템 z ± 깊이) 안에서 어깨에 가장 가까운 z — 팔이 닿으면 아이템 가운데 높이, 아니면 닿는 끝(규칙 3·4).
    private static float HandZ(Vector3 shoulder, float arm, float x, float y, float itemZ, float halfDepth, out bool reachable)
    {
        float lo = itemZ - halfDepth + SideMargin, hi = itemZ + halfDepth - SideMargin;
        float z = Mathf.Clamp(itemZ, lo, Mathf.Max(lo, hi));
        float r = arm * MaxStretch, dx = x - shoulder.x, dy = y - shoulder.y;
        float flat = r * r - dx * dx - dy * dy;
        float reachZ = flat > 0f ? shoulder.z + Mathf.Sqrt(flat) : shoulder.z;
        reachable = flat > 0f && reachZ >= lo;
        return reachable ? Mathf.Min(z, reachZ) : Mathf.Min(lo, reachZ);
    }
}
```

#### G4 손바닥이 안쪽 — 손 IK 회전

캐릭터마다 손뼈 축이 다르므로 고정 각도 대신 **손가락 뼈로 손바닥 방향을 재서** 원하는 방향(오른손 = 몸 왼쪽, 왼손 = 몸 오른쪽)으로 돌린다. 지난 프레임 뼈를 쓰지만 IK 목표가 같아서 한두 프레임 안에 자리 잡는다.

```csharp
// 손바닥 법선(손바닥이 보는 쪽) = (검지 뿌리 − 손목) × (새끼 뿌리 − 손목), 오른손/왼손 부호 맞춤.
private static Vector3 PalmNormal(Transform hand, Transform index, Transform little, bool right)
{
    Vector3 n = Vector3.Cross(index.position - hand.position, little.position - hand.position).normalized;
    return right ? n : -n;
}

// OnAnimatorIK(Carry 층) 안에서:
Quaternion now = animator.GetIKRotation(goal);
Vector3 palm = PalmNormal(hand, index, little, right);
Vector3 want = transform.rotation * (right ? Vector3.left : Vector3.right);
animator.SetIKRotation(goal, Quaternion.FromToRotation(palm, want) * now);
animator.SetIKRotationWeight(goal, twoHandIK * PalmWeight); // PalmWeight 0.7 — 손목이 꺾여 보이면 낮춘다
```

- 손가락 뼈(`LeftIndexProximal`·`LeftLittleProximal` 등)가 없는 아바타는 회전 가중치 0(위치만).
- 부호(`right ? n : -n`)는 Play Mode에서 쿠키로 한 번 확인해 고정한다.

#### G5 애니메이션 — 물건 전용 들기 클립

- **Blender**(클라우드 세션 bpy 5.1 또는 Blender MCP): 쿠키 뼈대(`Assets/Animation/Cookie/` 클립과 같은 Mixamo 25뼈)로 `Cookie_CarryItem.fbx` 1프레임 반복 클립 — 두 팔 앞으로(어깨 높이 조금 아래), 팔꿈치 바깥으로 15°, 손바닥 안쪽, 손가락 오므림(쥐기). §75 BL1 클립과 같은 내보내기 설정.
- **Animator**: Carry 층에 상태 `CarryItem` 추가(`ActionLayerBuilder`에 Carry 층 상태 추가 함수 — 지금 Carry 층은 빌더가 없으므로 같은 파일에 `EnsureCarryItemState()`를 둔다). Carry 층 IK Pass는 이미 켰음(§87 뒤).
- **`PlayerAnimationDriver`**: 이유에 따라 Carry 층 상태를 고른다 — 쿠키를 들면 `Carry`(쿠키 몸을 팔 위에), 물건만 들면 `CarryItem`. 둘 다면 쿠키 쪽(지금처럼 쿠키 몸이 우선).

```csharp
private const string CarryStateName = "Carry", CarryItemStateName = "CarryItem";

public void SetCarry(CarryReason reason, bool on)
{
    CarryReason next = on ? carryReasons | reason : carryReasons & ~reason;
    if (next == carryReasons && carryLayerIndex != -1) return;
    carryReasons = next;
    SetCarryLayerWeight(carryReasons != CarryReason.None ? 1f : 0f);
    if (carryReasons != CarryReason.None && carryLayerIndex >= 0)
    {
        string state = (carryReasons & CarryReason.Cookie) != 0 ? CarryStateName : CarryItemStateName;
        int hash = Animator.StringToHash(state);
        if (animator.HasState(carryLayerIndex, hash)) animator.CrossFade(hash, 0.12f, carryLayerIndex);
    }
}
```

- `AnimatorSnapshot`(§81, 스킨 바꿀 때 상태 보존)이 Carry 층 상태도 담는지 확인 — 담지 않으면 스킨을 바꾸면 `Carry`로 돌아가므로 같이 고친다.

#### G6 `HeldItemPresenter` 연결

- `Refresh()`: 두 손 아이템이면 `gripSize = ItemGripMeasure.Measure(model, socket, holdRotation)`(덮어쓰기 값 적용), `bodyFrontZ`는 새 몸이 붙은 뒤 한 번 잰다(머리 재기 `HammerClearance.MeasureHead`와 같은 방식 — 몸 메시에서 |x| < 0.12, 손 높이 ±0.1 m 꼭짓점의 최대 z).
- `TwoHandedIK()`(지금 `RaiseHand` 두 번) → `TwoHandGrip.Solve()` 한 번 + `SetIKPosition` 두 손 + G4 회전.
- `LateUpdate()` 두 손 아이템: 지금 `anchor = HandsCenter + body * holdOffset` → **`anchor = transform.TransformPoint(result.ItemCenter) + body * holdOffset − body * gripSize.Center`**(아이템 가운데가 계산한 자리에. 손이 덜 닿아도 아이템은 몸에 안 박힘). 공구상자 가운데 치우침(x −0.06)도 `gripSize.Center`로 상쇄.
- `TwoHandWidth`·`RaiseHand`·`TwoHandTarget`(§87 뒤 임시 코드)는 지운다.

```csharp
private void TwoHandedIK()
{
    bool on = model != null && !isHammer && !isGlove && holdType == HoldType.TwoHanded && rightUpperArm != null && leftUpperArm != null;
    twoHandIK = Mathf.MoveTowards(twoHandIK, on ? 1f : 0f, (Application.isPlaying ? Time.deltaTime : 1f) / HammerIKBlendSeconds);
    animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, twoHandIK);
    animator.SetIKPositionWeight(AvatarIKGoal.RightHand, twoHandIK);
    if (twoHandIK <= 0f || !on) return;
    var input = new TwoHandGrip.Input
    {
        ShoulderR = transform.InverseTransformPoint(rightUpperArm.position), ArmR = ArmLength(rightUpperArm, rightForearm, rightHand),
        ShoulderL = transform.InverseTransformPoint(leftUpperArm.position), ArmL = ArmLength(leftUpperArm, leftForearm, leftHand),
        BodyFrontZ = bodyFrontZ, HalfWidth = gripSize.HalfWidth, HalfDepth = gripSize.HalfDepth, Inset = def.GripInset,
    };
    grip = TwoHandGrip.Solve(input);
    animator.SetIKPosition(AvatarIKGoal.RightHand, transform.TransformPoint(grip.HandR));
    animator.SetIKPosition(AvatarIKGoal.LeftHand, transform.TransformPoint(grip.HandL));
    PalmInward(AvatarIKGoal.RightHand, true);
    PalmInward(AvatarIKGoal.LeftHand, false);
}
```

#### G7 함께 확인할 곳

- **1인칭(§77 FP)**: 1인칭은 몸에서 팔만 떼어 그리므로 같은 IK 결과가 보여야 함 — 두 손 아이템이 화면 아래 가운데에서 양 끝을 잡는지 사진 확인. 팔이 화면 밖으로 나가면 1인칭에서만 `Reach`를 줄이는 값을 둔다.
- **남의 화면**: `HideOrSeekPlayer.cs:443`에서 모든 플레이어에 붙고, 입력은 아이템 정의·뼈뿐이라 같은 결과 — 네트워크 변경 없음. 두 클라이언트 멀티에서 한 번 확인.
- **쿠키를 든 채 + 두 손 아이템**: 지금은 동시에 못 하는지(`HandsLocked`·잡기 조건) 코드로 확인. 가능하면 G5 규칙대로 쿠키 들기 우선, 아이템 IK 끔.
- **뿅망치·글러브**: `TwoHandedIK`의 `!isHammer && !isGlove` 그대로(§87 망치 IK와 겹치지 않음).
- **캐릭터 바꿈(F9)**: `RefreshBones()`에서 `bodyFrontZ`를 다시 재게 플래그(머리 재기 `headMeasured = false`와 같은 자리).

#### T 시험

EditMode(`Request1121Tests`, 새 파일):

```csharp
[Test] public void Grip_HandsAtItemEdges()          // 배터리 0.35 / 공구상자 0.73 — 손 x = ±(가로/2 − inset), 아이템 가운데 x 0
[Test] public void Grip_ItemNeverInsideBody()        // 깊은 사탕 전지(깊이 0.5) — 아이템 뒷면 ≥ 몸 앞면 + 2 cm
[Test] public void Grip_ShortArmsHoldSideBack()      // 팔 0.30·어깨 ±0.20 + 0.6 m 바퀴 — 손이 옆면 뒤쪽, Reachable 판정
[Test] public void Measure_UsesModelRootScale()      // 마카롱 바퀴(루트 크기 100) 가로 0.52 ± 0.03(메시 경계 0.01이 아님)
[Test] public void Controller_HasCarryItemState()    // Carry 층 IK Pass + CarryItem 상태 + 클립 연결
```

Play Mode(진저브레드, 테스트 모드 F9로 캐릭터·`DevGive`로 아이템):
- 두 손 아이템 17종 × 캐릭터 5종 앞·옆 사진 시트(`sfx_preview/twohand_grip_*.png`).
- 수치: 손목 뼈에서 아이템 옆면까지 거리(목표 0~4 cm), 아이템과 몸 메시 겹침 0, `Reachable=false`인 조합 목록(있으면 그 아이템만 `gripHalfWidth`로 좁혀 잡게 덮어쓰기).
- 걷기·달리기·점프 중에도 손이 아이템에 붙어 있는지(움직이는 동안 3프레임 간격 사진).
- Console 오류·경고 0, EditMode 전체.

### 88.4 위험·결정할 것

| 항목 | 내용 | 기본 결정 |
|---|---|---|
| 머리 큰 캐릭터 + 넓은 물건 | 팔 0.30 m로 0.6~0.73 m 물건 양 끝을 몸 앞에서 잡기 어려움 | 옆면 뒤쪽 잡기(G3 규칙 3). 그래도 안 되면 그 아이템만 잡는 폭을 좁힘(아이템 양 끝보다 안쪽을 잡는 모습) |
| 손목 꺾임 | 손바닥 회전 IK가 손목을 크게 비틀 수 있음 | 회전 가중치 0.7에서 시작, 사진 보고 조정 |
| 클립 vs IK | 새 클립 없이 IK만으로도 폭은 맞출 수 있음 | 팔꿈치·손가락 모양 때문에 클립을 만든다(사용자 요청 "애니메이션도 고치면서") |
| 들어 올리는 높이 | 지금 상태가 맞음(사용자 확인) | `Drop 0.12`·`Reach 0.9` 그대로, 시험에서 바뀌지 않았는지 확인 |

### 88.9 결과(2026-11-17) — 완료

**Play Mode 1차(코드 그대로)**: 쿠키·몽블랑·레모네이드 16종 모두 정상. **마카롱 15/16·붕어 14/16 손이 아이템에 안 닿음**.
- 원인(높이별 몸 앞면 측정): 큰 머리가 앞으로 튀어나옴(마카롱 0.80 m 위 앞면 0.36~0.39, 몸통 0.17 / 붕어 0.90 m 위 0.21~0.34, 몸통 0.11~0.16). 아이템 위 끝이 머리 높이에 걸려 아이템이 머리 앞까지 밀림 + 팔이 짧음(마카롱 0.41 m, 붕어 0.36 m, 어깨 z −0.10/−0.14).
- 사용자 결정: **"낮춰 들고, 모자라면 작게"**.

**고친 것**
| 파일 | 내용 |
|---|---|
| `TwoHandGrip.cs` | `FitParams`(더 낮춘 길이·배율·옆면 여유·팔 펴기)·`Fit()`·`SolveWith()` 추가. `Solve()`는 `SolveWith(Normal)`로. 찾는 순서: 같은 높이에서 옆면 뒤 끝(여유 0.05 → 0.02 m)·팔 끝까지(0.95 → 1.0) → 2 cm씩 낮추기(어깨 − 팔 × 0.75까지, 높이마다 몸 앞면 다시) → 마지막에 5 %씩 줄이기(최소 0.5배) |
| `HeldItemPresenter.cs` | 몸 앞면을 높이 2.5 cm 칸 표(`MeasureFrontProfile`·`FrontInBand`)로 잼 — 옛 `MeasureBodyFront`는 주석. Fit은 아이템·캐릭터가 바뀔 때만(매 프레임 흔들림 없음). 줄일 때는 소켓 크기와 소켓→아이템 가운데 거리를 같이 줄임, 새 아이템을 들면 소켓 크기 1로 되돌림 |
| `Request1121Tests.cs` | `Fit_CookieKeepsNormalGrip`·`Fit_BigHeadShortArms_LowersThenShrinks`·`Fit_PrefersLoweringOverShrinking` |

**Play Mode 최종(16종 × 5캐릭터 = 80)**: 80/80 손이 아이템 옆면 위(양 끝에서 2~3 cm = 손바닥 두께), 아이템·몸 겹침 0.
| 캐릭터 | 잡는 높이(m) | 아이템 배율 |
|---|---|---|
| 쿠키 | 1.19 | 1.0 (그대로) |
| 몽블랑 | 0.62~0.76 | 1.0 |
| 레모네이드 | 0.85 | 0.64~1.0 (깊은 캔디셀이 가장 작음) |
| 마카롱 | 0.51~0.65 (허리) | 0.60~1.0 |
| 붕어 | 0.71 | 약 0.5 |
- 걷기·달리기 중에도 같음(마카롱·붕어 공구상자, 쿠키 배터리). F9 캐릭터 바꾸기 뒤 다시 잼(`RefreshBones`에서 `bodyFrontMeasured = false`).
- 1인칭(§77): 스턴건·물풍선·섬광탄 우클릭 조준에서만 켜짐(`ToolUser` → `CookieAimCamera.Want`) — 두 손 아이템은 1인칭이 없음.
- 남은 것: Fit은 잴 때의 몸 자세(Carry 클립 섞이는 중)에 따라 배율이 0.05 정도 달라질 수 있음(마카롱 캔디셀 0.60/0.70).
- EditMode 전체 502 중 501 통과. `Request1107Tests.Settings_HaveModelClipsAndSlimeCharacter`(설정 30 % 값)은 §88 전부터 실패 — 손대지 않음.

## 89. Heaven Of Bakery 맵 완성(2026-11-17 계획)

요청(사용자 그림 2장: 밀 이삭 확대, 맵 구상도):
1. 밀이 너무 단순하다 → 사진처럼(통통한 낟알이 엇갈려 붙은 이삭·긴 까락) 다시 만들어 **먼저 보여주기**.
2. 폭포가 너무 단순하다 → 사진처럼 **파티클**로.
3. 없는 건물을 뺀 나머지를 배치한다. 동그라미 친 곳(초콜릿 고원 아래, 다리 밑)이 **북쪽 탈출구** — 탈출구는 **4개**(북·동·남·서).
4. **4번째 재료 건물은 과일 밭의 무작위 자리**, **서브 맵 3개(아몬드·초콜릿·밀가루)의 자리도 판마다 무작위**.
5. 재료 건물·일반 건물 모델은 아직 배치하지 않았다. 메인 맵(과일 밭)에는 **재료 건물 1 + 일반 건물 3**이 들어간다.
6. 이름 Haunted Bakery → **Heaven Of Bakery**(§HOB 계획 그대로).

### 89.1 지금 코드(읽은 파일 기준)

| 파일 | 지금 하는 일 | 이번 작업과의 관계 |
|---|---|---|
| `Escape/EscapeState.cs:30-31` | `BuildingCount = 4`, `ExitCount = 4` | 재료 건물 4·탈출구 4 그대로 맞음 — 코드 수 변경 없음 |
| `Escape/EscapeAuthority.cs:75-96` `Initialize()` | 방장이 재료 4종을 섞어(`Shuffle(materials)`) 건물 0~3에 하나씩, 활성 = 쿠키 수 + 1 | 건물 **자리**는 섞지 않는다 — 씬의 `Building_Q1~4` 그대로. 자리 무작위는 새로 만든다 |
| `Escape/EscapeAuthority.cs:660-661` | 탈출구 `Shuffle(exits)` 뒤 2곳 열기 | 4곳이면 그대로 동작 |
| `Escape/EscapeManager.cs:16-29, 188-213` | 상자 자리·건물·탈출구·로켓·무지개·술래방을 **씬에 직렬화된 참조**로 들고, `Awake`에서 `Bind` | 위치는 그때그때 `transform`에서 읽음(`RepairPoint`, `TriggerPoint`, `ExitPosition`) → **Awake 전에 옮기면 그대로 따라온다** |
| `Editor/Escape/EscapeMapSetup.cs:66-135` `Apply()` | 씬에서 이름으로 찾음: `Building_Q1~4`, `Exit_N/E/S/W`, `CHEST_Slot_nn`(→ `EscapeSetup` 아래 상자로 바꾸고 표시 삭제), `RocketSpawn_nn`, `RainbowSpawn_nn`, `MonsterRoom`·`MonsterDoor_n`, `WITCH_Anchor` | 이름 규칙을 지키면 새 맵도 같은 도구로 연결됨. 단 **상자는 `EscapeSetup` 아래로 옮겨지므로** 서브 맵과 같이 움직이게 다시 붙여야 함(89.5 L3) |
| `Editor/Maps/GingerbreadVillageMapBuilder.cs:100-166` `Build()` | Test_ 씬을 복사 → `Map` 아래 정리 → 배경·술래방·건물·길·출구·타일·빛 → `EscapeMapSetup.Apply` → 술래방 `MonsterRoomGuard.EditorBind` → 저장·빌드 목록 | 새 `HeavenOfBakeryMapBuilder`가 같은 흐름·`RoundMapKit`(Polar·FaceCenter·Placement·RoomDoor·Markers·MoveSpawn·MoveWitchAnchor·AddToBuildSettings)을 그대로 쓴다 |
| `Escape/DecoyAI/DecoyNavMesh.cs` + `Editor/Maps/DecoyNavMeshBaker.cs:71-127` | AI 길(NavMesh)을 **에디터에서 한 번 구워** 에셋으로 저장 → 씬이 켜질 때 `NavMesh.AddNavMeshData` | 서브 맵·건물 자리가 판마다 바뀌면 **구워 둔 길이 틀림** → 이 맵만 판 시작 때 다시 굽기(89.5 L4). `GiantNavMesh`도 같음 |
| `Lobby/GameStartAuthority.cs:86-96` | 시작 때 방장이 방 속성 한 번에 씀(`PrepareEndTime`·`GameMapScene`·`SpyActorNumbers`·`CharacterAssignments`) 뒤 `LoadLevel` | 같은 묶음에 **배치 값**(`MapLayout`)을 넣으면 씬보다 먼저 모두에게 도착(주석: 같은 클라이언트의 Props는 보낸 순서대로) |
| `Core/NetKeys.cs` | 방 속성 키 | `MapLayout` 키 추가 |
| `Core/SceneNames.cs:22` | `RealMapScenes = { CandyForest, CursedCandyCarnival, ChocolateFactory, GingerbreadVillage }` | `HeavenOfBakery` 추가 |
| `Editor/Maps/MapScenes.cs:7` | `MapNames`에 `"HauntedBakery"` | 이름 변경 |
| `Audio/MusicRules.cs:32` | `case "HauntedBakery": return MusicScene.Bakery;` | 이름 변경(곡은 Bakery 그대로) |
| `Editor/Escape/EscapeAssetsBuilder.cs:88,102` | `Recipe("HauntedBakery", EscapeExitKind.BakeryMachine, …)`, `SetBuildingMaterials(… redButton, gear, battery, toolbox)` | 레시피 이름 변경, 재료 4종은 그대로(결정 D4) |
| `Editor/Maps/DecoyNavMeshBaker.cs:27` | 굽는 씬 목록에 `Test/Test_HauntedBakery.unity` | 새 씬 경로로 |
| `Environment/SpinPart.cs` | 도는 부품(테스트 씬 `SpinGear`) | 풍차 날개(`HOB_Bld_FlourMill_Blades`)에 그대로 씀 |
| 셰이더 | **Built-in 렌더 파이프라인**(URP 아님), Linear. 프로젝트 셰이더: `Beacon`·`WaterBubble`·`XRaySilhouette`, 파티클은 `Particles/Standard Unlit` | §HOB 첫 계획의 "URP Shader Graph"는 틀림 → Built-in 표면 셰이더로 쓴다 |
| 에셋(이름 변경 대상) | `Recipe_HauntedBakery.asset`, `SPY_Rocket_HauntedBakery.fbx`(`EscapeMapSetup`이 `SPY_Rocket_{map}`로 찾음), `HauntedBakery_FarGround.asset`, `Maps/HauntedBakery/*`(PostFX·Lighting·Doors), `DecoyNavMesh/·GiantNavMesh/Test_HauntedBakery.asset`, `MonsterRoom_Test_HauntedBakery`(조각 모델·`Resources/Escape/Fractured`) | 89.7 |

테스트 씬 `Test_HauntedBakery`(5.8만 줄): 사분면 건물 `Building_Q1~4`(`Repair_Point`·`Socket_Q`·`ESC_Glow`), `Exit_N/E/S/W`(`ExitPad_`·`ExitTrigger_`·`ExitPillar_`·`ExitLintel_`), `CHEST_Slot` 40, `RocketSpawn` 6, `RainbowSpawn` 8, `MonsterRoom`(`RoomWall_`·`MonsterDoor` 4), `Spawn_Cookie_Q` 4, `DecoyNavMesh`·`GiantNavMesh`, `FarGround`·`FarBackdrop`, `PostFX`·`MapLighting`·`VoidKillZone`·`WITCH_Anchor`. → 새 맵은 이 씬을 복사해 틀(EscapeSetup·빛·킬존·카메라)만 쓰고 `Map` 아래는 새로 짓는다(진저브레드와 같은 방법).

### 89.2 맵 배치(구상도 → 좌표)

좌표: Unity 월드, +Z = 북, 각도 0° = 동(+X), 반시계. 과일 밭 바닥 높이 0.

```
                      [N 슬롯] 초콜릿 자리  (0, 92) 윗면 15 m, r 32
   [NW 슬롯] (-66, 64) 윗면 12 m ── 다리(높이 12 m, z≈58) ── [NE 슬롯] (66, 64) 윗면 12 m
          ↑ 나선 경사로 W(12 m)        │ 계단 3 m(다리 → N)        ↑ 나선 경사로 E(12 m)
          (-62, 18)                  Exit_N (0, 54) 다리 밑·절벽 앞            (62, 18)
   Exit_W (-93, 0)            술래방(정자 r 5.5) + 둥근 광장 r 16 (0, 0)          Exit_E (93, 0)
            Lot_1 200°   Lot_2 250°        Exit_S (0, -93)        Lot_3 290°   Lot_4 340°   (r 55)
   폭포: 섬 바깥 절벽 205°·235°·305°·335°(+ 밀가루 서브 맵 안 작은 폭포 1)
```

| 구역 | 놓을 것(있는 모델) | 수 |
|---|---|---|
| 섬 바탕 | **새 모델** `HOB_Island_Main`(r 100 잔디 판 + 아래 바위 기둥 고리, 깊이 30 m — 고원 빌더 `plateau()`로 만듦) | 1 |
| 서브 맵 슬롯 | `HOB_Plateau_Flour`(12 m) ×2(NW·NE) — 고원 높이는 **슬롯에 고정**, 위에 올라가는 내용만 바뀐다(결정 D1). N은 `HOB_Plateau_Choco`(15 m) | 3 |
| 경사로 | `HOB_SpiralRamp_12m` ×2(W→NW, E→NE), 아래 입구 건물 `HOB_House_Cake`(W)·`HOB_House_Strawberry`(E), 꼭대기 `HOB_House_TierCake` 지붕 정자(구상도 컵케이크 탑) | 2 |
| 다리·계단 | `HOB_Bridge_10m` ×8(NW 가장자리 → (0,58) → NE 가장자리, 호를 따라), `HOB_Stairs_3m` ×1(다리 가운데 → N 윗면) | 9 |
| 술래방 | `HOB_TaggerGazebo`(r 5.5, 문 ±X·±Z) + `HOB_RoundPlaza` 2배(r 16) | 1 |
| 탈출구 | `HOB_ExitPortal` ×4 → `Exit_N/E/S/W` 아래에 `ExitPad_`·`ExitTrigger_`(EscapeGate 이름 규칙) | 4 |
| 길 | 둥근 길 r 22~26 + 방사 길 5(S·W·E·북 다리 밑·경사로 둘) — `HOB_Tile_*`(시각용, 진저브레드 `BuildTiles`와 같은 방식) | 약 600판 |
| 과일 밭 꾸미기 | 과일 조형물 6종, `HOB_Cupcake_*`, `HOB_MarketStall`, `HOB_FruitCart`, 나무·덤불·꽃·울타리 — `RoundMapKit.Placement`로 겹침 없이 흩기(씨앗 고정) | 약 120 |
| 섬 가장자리 | `HOB_CrownFence_2m`(r 96, 탈출구·경사로 자리 비움), `HOB_BannerLamp`/`HOB_LampPost_Tall` 15°마다, `HOB_CandyArch` 탈출구 앞 | 약 280 |
| 하늘 | `HOB_Cloud_L/S` r 120~170, 높이 −25~+10(섬 아래에 구름 바다), `FarBackdrop` | 약 40 |
| **자리만**(모델 없음) | 과일 밭 `Lot_1~4`(16×16 m 평평한 자리, 둘레 타일) — 재료 건물 1(`Building_Q4`) + 일반 건물 3(`General_1~3`)이 판마다 이 넷에 나뉘어 들어감 | 4 |

서브 맵 내용 묶음(슬롯 로컬: 원점 = 고원 윗면 가운데, 로컬 −Z = 맵 가운데 쪽 입구):

| 묶음 | 재료 건물 자리 | 나머지(있는 모델) |
|---|---|---|
| `SubMap_Almond` | `Building_Q1`(모델 대기 — 결정 D2) | `HOB_AlmondTree` ×8, `HOB_Crate`·`HOB_Sack`·`HOB_Barrel` 무리 3, `HOB_Urn`, `HOB_Bench` ×2, 등불 6, 상자 자리 `CHEST_Slot` 8, 로켓 자리 1, 무지개 자리 2 |
| `SubMap_Chocolate` | `Building_Q2`(구상도의 초콜릿 분수 — 결정 D6) | `HOB_ChocoFountain`, `HOB_ChocoPillar` ×6, `HOB_ChocolateBar`·`HOB_Truffles`·`HOB_StrawberryChocoCake`, `HOB_CandyCanes`, 상자 8, 로켓 1, 무지개 2 |
| `SubMap_Flour` | `Building_Q3` | `HOB_WheatField`(89.3 새 밀) 2구역 12×8 m, `HOB_Sack` 무리, `HOB_Signpost`, `HOB_WoodFootbridge` + 작은 폭포(89.4), 상자 8, 로켓 1, 무지개 2 |
| 과일 밭 | `Building_Q4`(Lot 중 하나) | 상자 16, 로켓 3, 무지개 2, `Spawn_Cookie_Q1~4`(남쪽 반) |

### 89.3 밀 다시 만들기(Blender — 먼저 보여주기)

사진의 특징: 이삭 하나에 낟알 20~28개가 **두 줄로 엇갈려**(층마다 90° 돌아) 붙어 옆에서 4줄로 보임, 낟알은 통통한 물방울 모양 + 가운데 홈, 낟알 끝마다 이삭 길이 1.5~2배의 까락, 이삭이 15~35° 숙임, 줄기 마디 2개·잎 1~2장, 금색(아래 진하고 끝 밝음).

| 단계 | 내용 |
|---|---|
| W1 | `hob/objs_wheat.py`: `wheat_ear()`(축 곡선 + 낟알 엇갈림 + 까락), `wheat_stalk()`(마디 줄기 + 잎 리본), `wheat_clump(n=7)` |
| W2 | LOD 3단: LOD0 이삭 낟알 하나하나(포기 7줄기 ≈ 8k 삼각형, 12 m 안), LOD1 낟알을 4줄 혹으로 합친 이삭(≈ 900), LOD2 십자 카드 2장(LOD0을 Blender에서 렌더한 알파 그림, 8 삼각형) |
| W3 | 흔들림 정점 색 그대로: R = 흔들림 세기(뿌리 0 → 끝 1, 제곱), G = 포기 위상. 세 LOD 모두 같은 값 → LOD가 바뀌어도 튀지 않음 |
| W4 | 사진 비교 렌더(가까이·밭 전체) + 흔들림 GIF → **사용자 확인 뒤** Unity로 |

```python
# hob/objs_wheat.py — 이삭 하나(엇갈린 두 줄 낟알 + 까락)
def wheat_ear(base, axis, n=12, length=0.16, droop=0.45, rng=None):
    """axis: 줄기 끝 방향. 층마다 낟알 2개(좌우), 층이 바뀔 때 90° 돌아 옆에서 4줄로 보인다."""
    side0, up0 = frame_vecs(axis)
    for i in range(n):
        t = i / (n - 1)
        d = (axis + up0 * (-droop * t * t)).normalized()            # 끝으로 갈수록 숙임
        p = base + axis * (length * t) + up0 * (-droop * length * t ** 3 / 3)
        s, u = frame_vecs(d)
        rot = (i % 2) * (math.pi / 2)
        for k in (0, 1):
            a = rot + k * math.pi
            out = s * math.cos(a) + u * math.sin(a)
            r = 0.0085 * (1.0 - 0.35 * t)                            # 끝 낟알이 조금 작다
            kernel(p + out * r * 1.1, d * 0.6 + out * 0.8, r, 'WheatGold')   # 물방울 낟알(lathe 6×5, 홈 한 줄)
            awn(p + out * r * 1.6 + d * r, d * 0.85 + out * 0.15, length * rng.uniform(1.4, 1.9))  # 까락: 가는 원뿔 3면
```

### 89.4 폭포(파티클)

구상도: 섬 바깥 절벽에서 떨어져 구름 속으로 사라지는 파란 물줄기 4개 + 밀가루 쪽 작은 폭포. 지금 `HOB_WaterfallCliff`는 휜 판 한 장이라 밋밋함.

| 층 | 만드는 것 | 값(시작점) |
|---|---|---|
| F1 물줄기 판 | 절벽을 따라 내려가는 리본 메시(폭 3.4 m, 길이 ~35 m) + 새 셰이더 `TagOfChaos/WaterfallScroll`(노이즈 2장이 다른 속도로 아래로 흐름, 가장자리·아래 끝 투명) | 흐름 1.2 / 2.1 m/s |
| F2 줄기 파티클 | 끝 가장자리(상자 폭 3.4 m)에서 나와 중력으로 떨어지는 **늘인 빌보드**(`Stretch`) | 수명 2.2~2.8 s, 크기 0.6~1.2, 초당 110, 최대 260, 중력 1 |
| F3 가장자리 거품 | 떨어지기 시작하는 곳의 흰 작은 입자 | 수명 0.6 s, 초당 40 |
| F4 물보라 | 아래쪽에서 옆으로 튀는 작은 방울(중력 0.6) | 수명 1 s, 초당 30 |
| F5 안개 | 구름에 닿는 곳의 큰 부드러운 덩어리(천천히 위로) | 크기 4~8 m, 수명 4 s, 알파 0.25, 초당 10 |
| F6 소리 | 폭포 고리 소리(3D, 30 m) — 기존 소리 체계(`GameAudio`)에 새 ID | 결정 D7 |

텍스처 3장은 코드로 만든다(`HOB_FX_Streak` 64×256 세로 줄, `HOB_FX_Mist` 256 부드러운 덩어리, `HOB_FX_Droplet` 32 점). 셰이더는 프로젝트에 있는 `Particles/Standard Unlit`(Fade·Additive).

```csharp
// Assets/Editor/Maps/HobWaterfallBuilder.cs — 폭포 프리팹을 코드로 만든다(값을 바꿔 다시 굽기 쉽게)
private static ParticleSystem Layer(Transform parent, string name, Material mat, float life, float rate, int max, float gravity,
    Vector2 size, ParticleSystemRenderMode mode, Vector3 boxScale)
{
    var go = new GameObject(name);
    go.transform.SetParent(parent, false);
    var ps = go.AddComponent<ParticleSystem>();
    var main = ps.main;
    main.loop = true; main.prewarm = true;
    main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.85f, life * 1.15f);
    main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
    main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
    main.gravityModifier = gravity;
    main.maxParticles = max;
    main.simulationSpace = ParticleSystemSimulationSpace.World;   // 판이 움직이지 않으므로 월드
    var em = ps.emission; em.rateOverTime = rate;
    var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = boxScale;
    var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
    vel.x = new ParticleSystem.MinMaxCurve(0f); vel.y = new ParticleSystem.MinMaxCurve(0f);   // 세 축 모두 같은 방식이어야 한다
    vel.z = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);                                      // 절벽에서 바깥으로
    var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeInOut(new Color(0.8f, 0.93f, 1f));
    var r = go.GetComponent<ParticleSystemRenderer>();
    r.renderMode = mode; r.sharedMaterial = mat;
    if (mode == ParticleSystemRenderMode.Stretch) { r.lengthScale = 4f; r.velocityScale = 0.12f; }
    return ps;
}
```

확인: Unity Play Mode에서 폭포 하나를 앞·옆에서 찍은 GIF를 보여 드린 뒤 4개로 늘린다.

### 89.5 판마다 무작위 배치

**L1 배치 값(방 속성)** — 방장이 시작 버튼 때 한 번 뽑는다. 씬보다 먼저 모두에게 도착하고 늦게 들어온 사람도 같은 값을 읽는다.

```csharp
// Core/NetKeys.cs
public const string MapLayout = "MapLayout"; // int[] {서브 맵 순서 0~5, 과일 밭 재료 건물 자리 0~3} — 시작 버튼 때 방장(§89)

// Lobby/GameStartAuthority.cs (같은 Hashtable에 한 줄)
{ NetKeys.MapLayout, MapLayout.Roll(new System.Random()) },
```

```csharp
// Escape/MapLayout.cs(새 파일) — 순수 계산(시험하기 쉽게)
public static class MapLayout
{
    // 슬롯(NW, N, NE)마다 들어갈 묶음(0 아몬드, 1 초콜릿, 2 밀가루) — 3! = 6가지
    public static readonly int[][] Permutations =
        { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };
    public const int LotCount = 4;

    public struct Layout { public int SubMapOrder, MaterialLot; }

    public static int[] Roll(System.Random rng) => new[] { rng.Next(Permutations.Length), rng.Next(LotCount) };

    public static Layout Decode(int[] v) => v != null && v.Length >= 2
        ? new Layout { SubMapOrder = Mathf.Clamp(v[0], 0, Permutations.Length - 1), MaterialLot = Mathf.Clamp(v[1], 0, LotCount - 1) }
        : default;

    // 방 밖(에디터 테스트 모드)이나 값이 없으면 이 기계에서 뽑는다.
    public static Layout FromRoom() =>
        RoomState.TryGetIntArray(NetKeys.MapLayout, out int[] v) ? Decode(v) : Decode(Roll(new System.Random()));
}
```

**L2 씬에서 옮기기** — `EscapeManager`·`DecoyNavMesh`·`MonsterRoomGuard`보다 먼저(Awake 순서) 묶음과 건물을 옮긴다. 참조는 그대로이고 위치만 바뀌므로 `RepairPoint`·`TriggerPoint`·상자 위치가 그대로 따라온다.

```csharp
// Environment/MapLayoutRandomizer.cs(새 파일)
[DefaultExecutionOrder(-500)]
public class MapLayoutRandomizer : MonoBehaviour
{
    [SerializeField] private Transform[] subSlots = new Transform[3];      // SubSlot_NW, SubSlot_N, SubSlot_NE(고원 윗면 가운데, 앞 = 맵 가운데)
    [SerializeField] private Transform[] subContents = new Transform[3];   // SubMap_Almond, SubMap_Chocolate, SubMap_Flour
    [SerializeField] private Transform[] fieldLots = new Transform[MapLayout.LotCount];
    [SerializeField] private Transform fieldMaterialBuilding;              // Building_Q4
    [SerializeField] private Transform[] generalBuildings = new Transform[3];

    public static MapLayout.Layout Current { get; private set; }
    public static bool Applied { get; private set; }

    private void Awake()
    {
        Current = MapLayout.FromRoom();
        Apply(Current);
    }

    public void Apply(MapLayout.Layout l)
    {
        int[] order = MapLayout.Permutations[l.SubMapOrder];
        for (int slot = 0; slot < subSlots.Length; slot++)
        {
            Transform c = subContents[order[slot]];
            if (c != null && subSlots[slot] != null) c.SetPositionAndRotation(subSlots[slot].position, subSlots[slot].rotation);
        }
        int g = 0;
        for (int lot = 0; lot < fieldLots.Length; lot++)
        {
            Transform t = lot == l.MaterialLot ? fieldMaterialBuilding : g < generalBuildings.Length ? generalBuildings[g++] : null;
            if (t != null && fieldLots[lot] != null) t.SetPositionAndRotation(fieldLots[lot].position, fieldLots[lot].rotation);
        }
        Physics.SyncTransforms();   // 같은 프레임의 레이(SnapToGround·DropPointNear)가 새 자리를 보게
        Applied = true;
    }
}
```

**L3 따라 움직일 것 묶기**(빌더에서): `EscapeMapSetup.Apply`가 상자를 `EscapeSetup` 아래로 옮기므로, Apply 뒤에 서브 맵 안에 있던 상자·`RocketSpawn_`·`RainbowSpawn_`·숨을 곳(`DecoyHideSpot`)을 그 묶음 아래로 다시 붙인다(월드 위치 유지). 과일 밭 것은 그대로.

```csharp
// HeavenOfBakeryMapBuilder — Apply 뒤
foreach (MaterialChest chest in escapeRoot.GetComponentsInChildren<MaterialChest>(true))
{
    Transform owner = SubMapAt(chest.transform.position);          // 고원 r 안 + 높이 > 5 m 이면 그 묶음
    if (owner != null) chest.transform.SetParent(owner, true);
}
```

**L4 AI 길 다시 굽기** — 이 맵만 판 시작 때 구운 길을 쓰지 않고 그 자리에서 굽는다(비동기, 로딩 화면 동안). 길 계산은 방장의 `DecoyBrain`만 하지만 방장이 바뀔 수 있으므로 모두 굽는다. 에디터 굽기의 빼기 규칙·설정(`DecoyNavMeshBaker.IsExcluded`·`Settings()`)은 런타임 공용 클래스로 옮겨 같은 값을 쓴다.

```csharp
// DecoyAI/DecoyNavMesh.cs — 추가
[SerializeField] private bool bakeAtRuntime;     // 배치가 판마다 바뀌는 맵(Heaven Of Bakery)
[SerializeField] private Bounds bakeBounds;

private IEnumerator Start()
{
    if (!bakeAtRuntime) yield break;
    while (!MapLayoutRandomizer.Applied) yield return null;
    var sources = new List<NavMeshBuildSource>();
    NavMeshBuilder.CollectSources(bakeBounds, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders, 0,
        new List<NavMeshBuildMarkup>(), sources);
    DecoyNavMeshRules.Prune(sources, EscapeManager.Instance);    // 문 잎·트리거·캐릭터 빼기 + 술래방 못 걷는 상자(에디터와 같은 코드)
    var fresh = new NavMeshData(DecoyNavMeshRules.Settings().agentTypeID);
    AsyncOperation op = NavMeshBuilder.UpdateNavMeshDataAsync(fresh, DecoyNavMeshRules.Settings(), sources, bakeBounds);
    while (!op.isDone) yield return null;
    if (instance.valid) instance.Remove();
    instance = NavMesh.AddNavMeshData(fresh);
    Ready = instance.valid;                                       // DecoyBrain은 Ready 전에는 걷지 않는다
}
```

- `GiantNavMesh`(거대 괴물 길)도 같은 방법.
- 굽는 시간을 판 시작 로그(`LoadTiming`, §73 L7)에 남긴다. 목표: 2 s 이하. 넘으면 서브 맵 묶음마다 길을 나눠 굽고 `NavMeshLink`로 잇는 방법으로 바꾼다(위험 89.8).
- 숨을 곳 안쪽 자리(`MarkHideSpots`)는 숨을 곳 로컬 좌표로 저장되는지 확인하고, 아니면 로컬로 바꾼다.

**L5 건물 번호**: `Building_Q1~3` = 서브 맵 묶음 안(아몬드·초콜릿·밀가루), `Building_Q4` = 과일 밭 Lot. 재료는 `EscapeAuthority.Initialize`가 지금처럼 섞으므로 어느 건물이 무슨 재료를 받는지도 판마다 다르다(코드 변경 없음).

### 89.6 Unity 맵 빌더 — `Assets/Editor/Maps/HeavenOfBakeryMapBuilder.cs`(새 파일)

```csharp
public static class HeavenOfBakeryMapBuilder
{
    public const string MapName = "HeavenOfBakery";
    public const string ScenePath = "Assets/Scenes/Maps/" + MapName + ".unity";
    private const string PropPrefabs = "Assets/04. Prefabs/Environment/HeavenOfBakery";
    public const float FieldRadius = 100f, FenceRadius = 96f, PlazaRadius = 16f, GazeboRadius = 5.5f;
    public static readonly (string name, Vector3 pos, float top)[] SubSlots =
        { ("SubSlot_NW", new Vector3(-66f, 0f, 64f), 12f), ("SubSlot_N", new Vector3(0f, 0f, 92f), 15f), ("SubSlot_NE", new Vector3(66f, 0f, 64f), 12f) };
    public static readonly float[] LotDeg = { 200f, 250f, 290f, 340f };
    public const float LotRadius = 55f;
    public static readonly (string name, Vector3 pos)[] Exits =
        { ("Exit_N", new Vector3(0f, 0f, 54f)), ("Exit_E", new Vector3(93f, 0f, 0f)), ("Exit_S", new Vector3(0f, 0f, -93f)), ("Exit_W", new Vector3(-93f, 0f, 0f)) };
    public static readonly float[] WaterfallDeg = { 205f, 235f, 305f, 335f };

    [MenuItem("Tools/TagOfChaos/Maps/Build Heaven Of Bakery Map Scene")]
    public static void BuildMenu() { /* Play Mode면 멈춤 — 진저브레드와 같음 */ Debug.Log(Build()); }

    public static string Build()
    {
        // 1) Test_HauntedBakery(이름 바꾼 뒤 Test_HeavenOfBakery)를 ScenePath로 복사 → Map 아래 비우기(Background·FarBackdrop 빼고)
        // 2) BuildIsland → BuildPlaza + BuildTaggerGazebo(MonsterRoom, MonsterDoor_0~3, Spawn_Monster)
        // 3) BuildSlots(고원 3) → BuildSubMaps(SubMap_Almond/Chocolate/Flour — 슬롯 NW/N/NE 기본 자리에 만들어 둔다)
        // 4) BuildRamps(W·E) → BuildBridge + Stairs → BuildExits(HOB_ExitPortal + ExitPad_/ExitTrigger_) → BuildLots(Lot_1~4)
        // 5) BuildPaths → BuildFieldDeco(RoundMapKit.Placement, 씨앗 1117) → BuildRim(울타리·등불·아치) → BuildWaterfalls → BuildClouds
        // 6) 표시: CHEST_Slot_nn 40(과일 밭 16 + 묶음마다 8), RocketSpawn_nn 6, RainbowSpawn_nn 8, Spawn_Cookie_Q1~4
        // 7) EscapeMapSetup.Apply(scene, MapName) → L3 다시 붙이기 → MonsterRoomGuard.EditorBind(GuardInnerHalf 3.8, 문 4)
        // 8) MapLayoutRandomizer 연결(슬롯·묶음·Lot·Building_Q4·General_1~3) → DecoyNavMesh/GiantNavMesh bakeAtRuntime = true
        // 9) manager.EditorSetMapRadius(FieldRadius + 30f)(고원이 섬 밖으로 나감) → 저장 → RoundMapKit.AddToBuildSettings
        return "";
    }
}
```

- 모델 가져오기: `HOB_*` FBX 83개 → `Assets/09. Environment/HeavenOfBakery/Models`, 프리팹 `Assets/04. Prefabs/Environment/HeavenOfBakery`. 충돌체: 바닥·고원·경사로·계단·다리는 Mesh Collider, 소품은 단순 상자/원기둥, 밀·구름·파티클은 없음.
- 재질: `HOB_<이름>` 재질은 FBX에서 나온 색 그대로(텍스처 없음). 물·초콜릿 흐름은 `WaterfallScroll`, 밀은 `WheatSway`(아래).

```hlsl
// Assets/09. Environment/Shaders/WheatSway.shader — Built-in 표면 셰이더(정점 흔들림, GPU 인스턴싱)
Shader "TagOfChaos/WheatSway"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff (LOD2 cards)", Range(0,1)) = 0.4
        _WindDir ("Wind dir (xz)", Vector) = (1,0,0.35,0)
        _Sway ("Sway (m)", Float) = 0.06
        _Gust ("Gust (m)", Float) = 0.10
        _Speed ("Speed", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert addshadow alphatest:_Cutoff
        #pragma multi_compile_instancing
        sampler2D _MainTex; fixed4 _Color; float4 _WindDir; float _Sway, _Gust, _Speed;
        struct Input { float2 uv_MainTex; };
        void vert (inout appdata_full v)
        {
            float w = v.color.r;                          // 0 뿌리 ~ 1 이삭 끝(Blender 정점 색)
            float ph = v.color.g * 6.2832;                // 포기 위상
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            float t = _Time.y * _Speed;
            float gust = 0.5 + 0.5 * sin(t * 1.57 + wp.x * 0.6);                  // 밭을 건너가는 큰 바람
            float sway = sin(t * 3.14 + wp.x * 1.3 + wp.z * 0.9 + ph);
            float2 d = normalize(_WindDir.xz);
            float amp = w * (_Sway + _Gust * gust);
            float2 off = d * amp * (0.6 + 0.4 * sway) + float2(-d.y, d.x) * amp * 0.25 * sin(t * 6.28 + ph);
            wp.xz += off;
            wp.y -= 0.35 * w * dot(off, off);             // 휘면 살짝 내려간다
            v.vertex.xyz = mul(unity_WorldToObject, float4(wp, 1)).xyz;
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb; o.Alpha = c.a;
        }
        ENDCG
    }
}
```

### 89.7 이름 바꾸기 Haunted Bakery → Heaven Of Bakery

| 바꿀 곳 | 내용 |
|---|---|
| `Core/SceneNames.cs:22` | `RealMapScenes`에 `"HeavenOfBakery"` 추가(실제 모델 맵) |
| `Editor/Maps/MapScenes.cs:7` | `"HauntedBakery"` → `"HeavenOfBakery"` |
| `Audio/MusicRules.cs:32` | `case "HeavenOfBakery":` |
| `Editor/Escape/EscapeAssetsBuilder.cs:88,102` | `Recipe("HeavenOfBakery", …)`, `SetBuildingMaterials(recipes, "HeavenOfBakery", …)` |
| `Editor/Maps/DecoyNavMeshBaker.cs:27` | `"Assets/Scenes/Maps/HeavenOfBakery.unity"` |
| `Editor/Maps/TestMapBuilder.cs:2` | 주석 |
| 시험 | `AudioTests.cs:180`(`[TestCase("HeavenOfBakery", MusicScene.Bakery)]`), `EscapeTests.cs:399,411,445` |
| 에셋 | `Recipe_HauntedBakery` → `Recipe_HeavenOfBakery`(`mapName`), `SPY_Rocket_HauntedBakery.fbx` → `SPY_Rocket_HeavenOfBakery.fbx`, `HauntedBakery_FarGround`, `Maps/HauntedBakery/` 폴더·PostFX·Lighting, `DecoyNavMesh/·GiantNavMesh/` 에셋, 조각 모델 `MonsterRoom_Test_HauntedBakery`(→ 새 술래방 조각 `MonsterRoom_HOB`, §81 R 거대 괴물이 술래방 가운데에서 솟음 규칙에 맞춤) |
| 설정 | `GameSettings.asset` 판 맵 목록, Build Settings(옛 Test_ 씬 빼고 새 씬) |
| 표시 | 로비 맵 이름 문구(있으면) |

모두 `AssetDatabase.MoveAsset`/`RenameAsset`으로 바꿔 GUID를 지킨다(참조 끊김 없음). 옛 `Test_HauntedBakery.unity`는 `_CleanupBackup/`으로 옮긴다.

### 89.8 위험·결정할 것

| 번호 | 항목 | 기본 결정(바꾸려면 알려 주세요) |
|---|---|---|
| D1 | 서브 맵 고원 높이 | 슬롯에 고정(NW·NE 12 m, N 15 m). 바뀌는 것은 위의 내용 묶음뿐 — 경사로·다리·계단이 늘 맞는다 |
| D2 | 재료 건물·일반 건물 모델 | 지금은 **자리만**(`Building_Q1~4`의 `Repair_Point`·`Socket_`·`ESC_Glow`와 바닥, `General_1~3` 빈 자리). 모델이 오면 그 아래에 끼운다. 시험용으로 만든 `HOB_Bld_*`(아몬드 공장·풍차·케이크 가게·초콜릿 집)를 임시로 넣을지 |
| D3 | 과일 밭 자리 수 | Lot 4곳 = 재료 1 + 일반 3(자리 넷을 판마다 나눔). 재료 건물 후보를 더 늘리려면 Lot을 늘리고 남는 자리는 꾸미기로 채움 |
| D4 | 재료 4종 | 지금 레시피 그대로(빨간 버튼·톱니·배터리·공구상자). 맵 주제 재료(예: 초콜릿 오일)로 바꿀지 |
| D5 | 경사로 아래 입구 건물 | 처음 요청대로 건물을 지나 경사로로(케이크·딸기 집). 구상도에는 건물 없이 경사로만 보임 |
| D6 | 초콜릿 서브 맵 재료 건물 | 구상도 이름표가 "초콜릿 분수"라 분수를 재료 건물 자리로(수리 자리 = 분수 앞) |
| D7 | 폭포 소리 | 새 고리 소리 1개 만들기 |
| R1 | 런타임 굽기 시간 | 2 s 넘으면 묶음별 굽기 + `NavMeshLink`(com.unity.ai.navigation 2.0.14 설치됨) |
| R2 | 무작위 배치와 거대 괴물 | `GiantSpawnRules`·조각 모델(§73.11 이름으로 맞는 건물만 로드)은 건물 이름 기준이라 자리 무관 — 시험에서 확인 |
| R3 | 밀 성능 | 밀가루 서브 맵 밀밭 ≈ 400포기. LOD0 12 m 안·GPU 인스턴싱·그림자 끔(LOD1 이상) |

### 89.9 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| HB1 | 밀 다시 만들기(W1~W3) + 렌더·GIF → 사용자 확인 | 완료 — 사용자 확인(“밀 좋아”). LOD0 14.6k·LOD1 4.1k, `WheatSway` 셰이더(정점 색 흔들림·GPU 인스턴싱) |
| HB2 | 폭포 파티클 프리팹(F1~F5) + 텍스처 3장 + `WaterfallScroll` 셰이더 → GIF 확인 | 완료 — 사용자 확인(“폭포 좋아”). `HOB_Waterfall`(35 m)·`HOB_Waterfall_Small`(8 m) + 부드러운 물소리 |
| HB3 | 없는 바탕 모델 `HOB_Island_Main`(Blender) | 완료 — 섬 206 × 56 m + 재료 3종(아몬드 자루·밀가루 포대·딸기잼) 모델·아이콘 |
| HB4 | 이름 바꾸기(89.7) + 컴파일·시험 | 완료 — GUID 유지 이동, 재료 `ItemSO` 3(한글 이름·아이콘), 레시피 4재료·로켓 칸 2 |
| HB5 | FBX 가져오기·프리팹·충돌체·`WheatSway` | 완료 — `HobPrefabBuilder` 83개(Mesh 27·Box 46·없음 10, 빈 뿌리 아래 모델 — FBX 뿌리 X −90° 보존) + `HOB_Wheat` LOD 프리팹 |
| HB6 | `HeavenOfBakeryMapBuilder`(89.6) — 기본 배치 씬 | 완료 — `Assets/Scenes/Maps/HeavenOfBakery.unity`, 89.11 |
| HB7 | `MapLayout`·`NetKeys.MapLayout`·`GameStartAuthority`·`MapLayoutRandomizer`·L3 다시 붙이기 | 완료 — 서브 맵 상자 24개를 묶음 아래로 |
| HB8 | 런타임 NavMesh 굽기(Decoy·Giant) + 굽기 규칙 공용화 | 완료 — Play Mode 굽기 0.99~1.18 초 |
| T | EditMode: `MapLayout` 6×4 = 24가지 모두 겹침 없음·Decode 범위, 씬: 건물 4·탈출구 4·상자 40(묶음마다 8)·술래방 문 4·`Building_Q4`가 Lot 위 / Play Mode: 24가지 배치마다 수리 자리·탈출구·상자·AI 길(고원 위 AI 걷기), 술래방 술래만 통과, 폭포·밀 프레임 시간 | 거의 완료 — 89.11(술래만 문 통과·프레임 시간은 여러 명 시험 때) |
| DOC | 계획 문서·README | 완료 |

진행 순서: HB1·HB2(보여 드리고 확인) → HB3~HB8 → T → DOC. 재료 건물·일반 건물 모델이 오면 D2 자리에 끼우고 다시 굽기만 하면 된다.

### 89.10 결정(사용자, 2026-11-17)

| 번호 | 결정 |
|---|---|
| D1 | 기본안 — 고원 높이는 슬롯에 고정(NW·NE 12 m, N 15 m) |
| D2 | 기본안 — 재료 건물·일반 건물은 자리만(모델은 나중에) |
| D3 | 기본안 — 과일 밭 Lot 4곳(재료 1 + 일반 3) |
| D4 | **맵 주제 재료로 바꿈**: 아몬드 자루(새), 초콜릿 오일(있음), 밀가루 포대(새), 딸기잼 병(새) — 두 손 아이템 3종 새 모델·아이콘·`ItemSO`. **스파이 로켓 칸 재료도 같은 4종에서**(레시피 rocketSlots) |
| D5 | **경사로 아래 입구 건물 없음** — 경사로만(케이크·딸기 집은 꾸미기로만 쓰거나 빼기) |
| D6 | 맞음 — 초콜릿 분수가 초콜릿 서브 맵의 재료 건물(수리 자리 = 분수 앞) |
| D7 | 새 폭포 소리: **부드러운 물소리**(잔잔한 쏴아 + 작은 물방울, 3D 30 m 고리) |

HB1 밀 v2(Blender) 끝 — 사용자 확인 대기: 이삭 1개 1.6k 삼각형, 포기 LOD0 9줄기 14.6k(12 m 안), LOD1 4.1k, 흔들림 정점 색 R·G 그대로, 겹친 면 0. 파일 `transfer/HOB/wheat_v2/`(Blender 저장소).

### 89.11 결과(2026-11-18)

- **씬** `Assets/Scenes/Maps/HeavenOfBakery.unity`(메뉴 `Tools/TagOfChaos/Maps/Heaven Of Bakery/Build Map Scene`, 여러 번 돌려도 같은 결과). 빌드 설정에 넣고 `Test_HeavenOfBakery`는 끔, `GameSettings.gameMapScenes`·`SceneNames.RealMapScenes`·`DecoyNavMeshBaker` 경로를 실제 씬으로.
- 놓은 것: 섬·광장(1.67배)·술래방 정자(보이지 않는 둥근 벽 r 5.8~6.6 + 문 4 + 낮은 왕관 울타리, 지킴이 안쪽 3.8, AI 못 걷는 상자 6.6), 고원 슬롯 3(NW·NE = `HOB_Plateau_Almond` 12 m — 계획의 `Plateau_Flour`는 실제 9 m라 바꿈, N = `Plateau_Choco` 15 m) + 윗면 둘레 울타리(경사로·다리·계단 자리만 비움), 나선 경사로 2, 다리 4토막 × 2 + 가운데 발판(7 × 7 m) + 계단(위에 보이지 않는 경사판 26° — 계단 턱 0.4 m가 길 검사·AI에 끊기지 않게), 탈출구 4(N = (0, 46) 다리 밑 절벽 앞, E·S·W r 93), 과일 밭 자리 4, 길 타일 437, 꾸미기 110 + 서브 맵 284(밀 포기 포함), 둘레 191, 폭포 4, 구름 54, 표시 58.
- 건물: 재료 건물 모델이 아직 없어 **Building_Q1·Q3·Q4는 테스트 맵의 임시 정자**(수리 자리·소켓·빛)를 옮겨 씀, **Q2 = 초콜릿 분수**(수리 자리는 분수 앞). `General_1~3`은 빈 자리 + 표지판.
- 낮 하늘 분위기(절차 하늘·하늘색 안개 140~460 m·3색 주변광·해), 떨어짐 판정 y −80, 맵 반경 130.
- 시험: EditMode `EscapeTests`·`Request1123Tests`·`AudioTests` **104/104**(통행 검사 격자를 이 맵만 130 m로 — 고원이 70 m 밖). 24가지 배치(순서 6 × 자리 4) 모두 수리 자리·상자·로켓·무지개 자리 아래 바닥 있음, `Building_Q4`가 뽑힌 자리 위.
- Play Mode(오프라인 방 2회): 배치 2/2·5/2 적용, 런타임 AI 길 굽기 1.18·0.99 초, 남쪽 밭 → N 고원 길 완성, Console 오류·경고 0(임시 정자 원본 `TestMap_HeavenOfBakery.fbx` Read/Write 켬 — 빌드에서 런타임 굽기가 읽게).
- 함께 고침: `EscapeAssetsBuilder`를 다시 돌리면 §68 아이템(섬광탄·권투 글러브·콜라 대포·수색 폭탄)이 카탈로그에서 빠지던 문제 — 다시 넣고 빌더가 남기게 고침(쿠키 상자 6종·가중치 5·3·5·3·4·3).
- 남은 것: 재료 건물 4·일반 건물 3 모델(오면 Building_Qn 아래 임시 정자만 바꾸면 됨), 술래만 문 통과·폭포/밀 프레임 시간은 여러 명 시험 때.

### 89.12 오브젝트 품질 개선(2026-11-18, 건물 제외 전부)

요청: "3D 오브젝트가 너무 퀄리티가 다 별로야 … 밀에서 퀄리티를 올렸던 것처럼 훨씬 더 고퀄리티로"(구상도 3장 — 분홍 돌·금 테두리·빛나는 등불·이끼 낀 바위 절벽·벚꽃 나무·윤기 나는 과일·컵케이크·초콜릿 분수). 순서(사용자 승인): ① 금 재질 → ② 지형·구조물 → ③ 나무·덤불·과일·과자 → ④ 남은 소품·타일.

| 단계 | 내용 | 상태 |
|---|---|---|
| Q0 | 방식: Blender 절차 재질 → **이음새 없는 512² 타일**(알베도 + A = 매끄러움, 노멀) + 모델마다 **정점 색 = 직접 쏜 광선 접촉 그림자(AO)**. Unity 새 셰이더 `TagOfChaos/HOB_TriPBR`(월드 축 3방향 투영·노멀 섞기·정점 AO·위를 보는 면 이끼 층·큰 무늬 변화·발광) — UV 굽기는 작은 조각이 검게 나와 버림 | 완료 |
| Q1 | 금: 금속 0.85·색 (1.15, 1, 0.8), 반사 프로브 굽기(`Probe_Probe_Map.exr`) — 검게 보이던 금 고침 | 완료 |
| Q2 | 지형·구조물: 섬·고원 3(바위 기둥 절벽·윗면 고리)·나선 경사로 2·다리·계단·둥근 광장·난간(난간 기둥·금 테두리)·등불 기둥·길 포장·담쟁이 | 완료 |
| Q3 | 자연·과자: 둥근 나무·전나무·아몬드 나무·벚꽃 나무·덤불·꽃밭·산울타리·바위 덤불·버섯 바위·포도·체리·호박·딸기·사과·오렌지(단면)·컵케이크 3종·초콜릿 케이크·초콜릿 바·트러플·사탕 지팡이·초콜릿 기둥·초콜릿 분수(10 × 10 m)·케이크 집 3종 | 완료 |
| Q4 | 소품·타일: 나무 상자·통·벤치·자루·항아리·표지판·보물 상자·작은 다리·사탕 아치·사탕 지팡이 등·과일 수레·구름, 바닥 타일(체크·마름모·원·빨강·꽃 잔디) | 완료 |
| U1 | Unity: `HobHQBuilder`(메뉴 `Import HQ Pack (Blender repo)` — 사용자 Blender 저장소 사본 `F:\Blender`에서 `git fetch` + `git archive`로 `transfer/HOB/HQ`만 꺼냄, 작업 폴더는 그대로) → 타일 67장·공용 재질 `M_HQ_<재질>` 69·FBX 78 재질 다시 잇기 → `HobPrefabBuilder.BuildAll`(HQ 모델 우선, 프리팹 경로·GUID 그대로 → 씬 바로 바뀜). 프리팹 86 중 HQ 78·빈 재질 0 | 완료 |
| U2 | 화면: 카메라 배경 단색 → 하늘(검은 하늘 고침, `SetLook`), 후처리 온도 8 → 3·색조 3 → 0·채도 14 → 10(지평선 노란 띠 줄임)·AO(MSVO 0.75)·비네트 0.2·블룸 1.1, 잔디 색 (0.7, 0.8, 0.62)·큰 무늬 0.6(밝고 형광빛이던 잔디밭) | 완료 |
| T | EditMode 505개 중 502 통과(아래), Play Mode(오프라인 방): 배치 0/1 적용·런타임 AI 길 굽기 1.13초·남쪽 → N 고원 길 완성·Console 오류 0(경고는 Unity 내부 `JobTempAlloc` 2줄뿐) | 완료 |
| DOC | 이 절·README | 완료 |

함께 고친 것:
- `EscapeAssetsBuilder`를 다시 돌리면 순서를 고정한 레시피(초콜릿 공장 `Gear, MacaronWheel, ChocolateOil, CookieWheel`·놀이공원 `Seatbelt, Battery, Toolbox, RedButton`)의 재료 순서가 섞이던 문제 — 두 레시피 되돌림, 빌더는 `FixedBuildingOrder` 레시피가 같은 재료 묶음이면 순서를 지킨다.
- `QuadrantBuilding.RepairPoint`: `Bind` 전(에디터 검사·NavMesh 확인)에는 건물 한가운데를 돌려줬다 → 그때도 `Repair_Point` 자식을 찾는다. 새 초콜릿 분수는 가운데 탑이 막혀 수리 자리(분수 앞)와 달랐음. HOB 미끼 AI NavMesh 다시 굽기(점 5개 모두 NavMesh 위·93 %)·거대 괴물 NavMesh 다시 굽기.

남은 실패 3(이번 작업 전부터 있던 것):
- `Request1107Tests` 거대 괴물 등장 30 % — 에셋 `SpawnChance` 1.0(§76 때부터, §82 T에 적힘).
- `Request1119Tests` HOB 부서지는 물체 0 — `DestructionRulesSO`에 `HOB_` 소품 규칙·조각 모델이 없다(§89 때 빠짐). 거대 괴물·마녀가 HOB에서 부술 것이 없음 → 결정 필요(아래 Q1).
- `WitchFinaleTests` HOB 마녀가 걸어오는 먼 땅 160 m < 450 m — 떠 있는 섬이라 `FarBackdrop`이 구름뿐 → 결정 필요(Q2).

| 번호 | 질문 |
|---|---|
| Q1 | HOB 소품 조각 모델: §82 방법(`frac82.py` + `batch82.py`)으로 HQ 소품 종류마다 조각 + 무너지는 애니메이션을 만들고 규칙에 `HOB_` 넣기(일이 큼) |
| Q2 | 마녀 등장 땅: 섬 아래 구름 바다 높이(약 −25 m)에 구름 바닥 고리(반경 900 m)를 깔고 마녀가 구름 위를 걸어오게 할지, 다른 방식(하늘에서 내려옴 등) |

성능 참고: 무거운 모델 벚꽃 나무 15.6만·나선 경사로 약 9.1만·섬 10.4만 삼각형 — 여러 명 시험 때 프레임 시간을 보고 LOD를 정한다.

### 89.13 하늘에 떠 있는 섬 3개(2026-11-18)

요청: "하늘의 3개 맵은 지금보다 2배 더 높여줘" + "3개의 맵 자체가 과일 맵이랑 붙어있는거처럼 보이는데 … 하늘에 있어야해"(그림: 큰 섬 위쪽에 떨어져 뜬 타원 3개). 결정(사용자): 큰 섬 밖으로 옮기고 틈을 둔다 · 올라가는 길은 경사로 + 하늘 다리.

| 단계 | 내용 | 상태 |
|---|---|---|
| S1 | Blender `hq_sky_island(R, H, D)`: 풀 윗면 + 바위 기둥 띠(6 m) + 뾰족한 바위 밑면(깊이 22~24 m, 매달린 바위·이끼·늘어진 덩굴), 원점 = 윗면 — `HOB_Plateau_Almond`(R 30)·`HOB_Plateau_Choco`(R 32) 다시, 발판 밑 작은 바위 `HOB_SkyIslet`(R 5.2). 띠 원기둥 윗면이 풀 윗면과 겹쳐 검게 보이던 것·작은 섬 윗면 고리 접힘 고침 | 완료 |
| S2 | `HOB_SwitchRamp_24m`: 다리 3줄 지그재그(줄 간격 5 m, 한 줄 26 m, 머리핀 2) → 24 m, 기울기 약 25 %(예전 나선 12 m와 같음), 꼭대기 3 m 평평한 발판, 장식 기둥·난간·등불·덩굴(13.7만 삼각형) | 완료 |
| S3 | 맵 빌더: 섬 NW (−88, 121)·NE (88, 121) = r 150, 윗면 24 m / N (0, 152) 30 m(예전 12·15·12 m, 큰 섬에 붙음) — 큰 섬(r ≈ 103)과 약 15 m 틈. 경사로는 큰 섬 가장자리(꼭대기 끝 r 93, 24 m) → 하늘 다리 3토막 → NW·NE 섬. 가운데 발판 (0, 24, 103.5) + 밑 작은 바위, NW·NE ↔ 발판 다리 6토막(기둥 없음 — 아래는 하늘), 발판 → N 섬 6 m 계단(`HOB_Stairs_6m`). `Exit_N`은 다른 셋처럼 가장자리 (0, 93). 맵 반경 130 → 190, 안개 140~460 → 220~750 m, 반사 프로브 크기, 구름은 섬과 겹치지 않게, 마녀는 섬이 없는 남동쪽 하늘(315°)에서 | 완료 |
| S4 | 프리팹 빌더: 예전 모델 폴더에 없는 HQ 전용 모델(경사로·작은 바위)도 프리팹으로, 메시 충돌체 목록에 `HOB_SkyIslet`·`HOB_SwitchRamp` | 완료 |
| S5 | 계단 위 보이지 않는 경사판: 끝이 층계참보다 0.3 m 위로 튀어나와 계단 꼭대기에서 통행 검사 길이 끊기고, 계단 턱 모서리와 0.15 m 안이라 칸이 비던 것 → 모서리보다 0.15 m 이상 위의 경사판 + 섬 윗면 아래로 묻히는 짧은 판(`COL_StairsTop`) | 완료 |
| T | NavMesh(미끼 94 %·거대 괴물) 다시 굽기, 큰 섬 → NW·NE·N 길 완성(255·249·357 m), EditMode 505 중 502(실패 3은 이전부터 — 아래 §89.14 뒤 2), Play Mode: 배치 0/1·런타임 AI 길 굽기 1.64초·N 섬까지 길 완성·오류 0. 사진 `sfx_preview/sky_ingame/sheet.jpg` | 완료 |

함께 고친 것: `HobHQBuilder.Git`이 표준 출력을 끝까지 읽는 동안 오류 출력이 차서 git과 에디터가 서로 기다리며 멈추던 문제(`git add` 1,165파일의 줄바꿈 경고) → 두 출력을 동시에 읽고 10분 넘으면 끝냄.

### 89.14 HOB 조각 모델(§82 방식, 2026-11-18)

§89.12 Q1 결정(사용자: 진행). 거대 괴물·마녀가 HOB에서 부술 것이 없던 문제(부서지는 물체 0).

| 단계 | 내용 | 상태 |
|---|---|---|
| F1 | 규칙 에셋 `DestructionRules`: 묶음에 `FieldDeco`·`FieldBuildings`·`SubMaps`·`SubMap_Almond/Chocolate/Flour`·`Rim`, 건물 묶음에 `FieldBuildings`, 안 부서짐에 `WheatFields`·`Waterfalls`·`HOB_WaterfallCliff`·`SmallWaterfall`, 2번에 부서지는 등급에 `HOB_House_`. 맵 빌더: 서브 맵 재료 건물을 `SubMap_X/Buildings` 아래로(건물 등급 4번) | 완료 |
| F2 | 부서지는 물체 479(건물 7·집 3·소품 469), 소품 종류 42 + 술래방 → `FractureSourceExporter`로 OBJ(73 MB) → 사용자 Blender 저장소 사본에 올려 이쪽으로 | 완료 |
| F3 | `frac82.py`를 헤드리스로(`hfrac.py`: 화면 문맥 대신 장면 문맥, 강체 굽기 → 프레임마다 자세를 읽어 직접 키프레임, 15만 면 HQ 모델은 2.4만 면으로 줄인 뒤 조각) + `hbatch.py` 43종 모두 성공. 재질 묶음: 나무 6·껍데기 2·가는 물체 4·천 1·덩어리 29·술래방 1. 너무 멀리 날아간 4종(버섯 바위·포도·과일 수레·바위 덤불) 세기 줄여 다시. 미리보기 `sfx_preview/hob_frac_1.jpg`·`_2.jpg` | 완료 |
| F4 | Unity: `HobHQBuilder.FetchFractures`(메뉴 `Import Fracture Models (Blender repo)`) → `Props82` 43개(Generic·클립 `Collapse`·재질 이름으로 `M_HQ_*`에 다시 잇기), `_styles.txt`에 더함, `DestructionRulesSetup.Refresh` → 소품 조각 이름 96 → 139 | 완료 |
| T | `Request1119Tests.AllMaps_EveryDestructibleHasFractureModel` 통과(HOB 포함). EditMode 505 중 503. Play Mode: 소품 6개 부숨 → 조각 7개가 원래 재질로 날아가고 사라짐, 오류 0. 사진 `sfx_preview/hob_frac_play.jpg` | 완료 |

남은 실패 2: `Request1107Tests` 거대 괴물 등장 30 %(에셋 1.0, §76부터), `WitchFinaleTests` HOB 마녀가 걸어오는 먼 땅(§89.12 Q2 — 결정 대기).

### 89.15 마녀 구름 바닥·다리 위 금 장식 없애기(2026-11-18)

요청: §89.12 Q2 결정 "구름 바닥 깔아서 마녀가 구름 위로 걸어오게" + 다리 위에 떠 있는 작은 금 장식(사진의 동그라미)을 없애기.

| 단계 | 내용 | 상태 |
|---|---|---|
| C1 | 맵 빌더 `BuildCloudFloor`: 마녀 앵커를 놓은 뒤 마녀 길과 같은 중심·방향(Ground 사각형 가운데 → 앵커)으로 구름 바닥 `FarBackdrop/FarGround`(r 195~900 m, 높이 −1.5 m — 마녀 발은 0 m라 발목이 구름에 잠김, 길 ±45 m는 평평, 나머지는 살짝 울퉁불퉁·멀수록 조금 낮게, 재질 `M_HQ_CloudPink`, 충돌체·그림자 없음, 메시 `Generated/HOB_CloudFloor.asset`) + 섬들 아래 한 층 낮은 구름(`FarGround/LowerClouds`, −45 m, 가장자리가 위 바닥 밑으로 이어짐 — 위에서 볼 때 구멍 대신 구름) + 바닥 위 큰 뭉게구름 110개. 마녀 길 위(폭 30 m + 구름 크기)의 구름은 지우고, 예전 `Clouds` 묶음(원점이 길 위로 잡혀 시험이 막음)은 없애고 구름을 `FarBackdrop` 바로 아래로 | 완료 |
| C2 | 금 장식: `hq_struct.lantern()`의 금 받침 하나에 위치(`loc`)가 빠져 등불 기둥을 쓰는 모델마다 모델 원점(다리 한가운데 1.4 m 위 등)에 금 받침이 떠 있었다 → 고치고 12개 다시(다리·계단 3/6 m·나선 경사로 3·지그재그 경사로·둥근 광장·초콜릿 분수·사탕 지팡이 등·낮은 등·등 기둥) → Unity 가져오기·프리팹·씬. 다리 모든 토막에서 사라짐 확인. 사탕 지팡이 등 조각 모델도 다시 | 완료 |
| T | EditMode 505: 실패 1(`Request1107Tests` 거대 괴물 등장 30 % — 에셋 1.0, §76부터). `WitchFinaleTests` HOB 통과(먼 땅 900 m·배경 충돌체 없음·길 위 물체 없음). Play Mode: 배치 0/3·AI 길 굽기 1.42초·오류·경고 0. 사진 `sfx_preview/cloud/sheet.jpg` | 완료 |

### 89.16 서브 맵 테마 타일·소품·폭포 교체(2026-11-18)

요청: 콘셉트 그림과 비교해 차이가 크다. 가까이 가면 A4 용지처럼 보이는 `HOB_WaterfallCliff`를 `HOB_Waterfall`로 바꾼다. 소품 시트에서 건물을 뺀 나머지를 Blender로 만든 뒤 아몬드 공장·초콜릿 분수·밀가루 공장에 맞는 타일과 오브젝트를 배치한다.

| 단계 | 내용 | 상태 |
|---|---|---|
| M1 | Blender `hq_theme.py`(새 파일): 테마 타일 3 m × 3종 + 무늬 없는 판 3종(`HOB_Tile_Almond/Choco/Flour` + `…Plain` — 흰 대리석 줄눈과 금 모서리, 아몬드는 금·초콜릿은 분홍·밀가루는 흰 테두리, 가운데 원판 엠블럼). 구조물: 금 울타리(흰 기둥 + 금 난간 9개)·금 기둥·밀 깃발·금 가로등. 소품: 아몬드 큰 알·반쪽·상자(알 무더기)·자루, 초콜릿 판(부러진 조각)·트러플·하트 봉봉·큐브, 밀 다발(20줄기)·밀가루 자루·밀가루 더미 위 나무 국자, 분홍 꽃 덤불. 벚꽃 나무 작은 것은 삼각형 15.5만 개라 빼 둠. FBX 22개, 저장소 `transfer/HOB/HQ` | 완료 |
| M2 | Unity 가져오기(`FetchFromBlenderRepo`, 재질 `M_HQ_*`)·`HobPrefabBuilder.BuildAll`(나쁜 재질 0) | 완료 |
| P1 | 맵 빌더 `BuildThemeGround`: 서브 맵마다 건물 앞 길에 테마 타일(폭 3장 × 9줄, 엠블럼 3장)과 건물 옆 작은 광장, 길 양쪽 금 울타리 2쌍과 금 기둥, 금 가로등 3쌍, 밀가루 공장만 밀 깃발 2쌍. 타일은 부서지지 않는 `Tiles` 묶음(규칙 `keepUnits`에 `Tiles` 추가). 흩뿌리기 소품을 테마별로 교체: 아몬드(큰 알·반쪽·상자·자루)·초콜릿(판·트러플·봉봉·큐브)·밀가루(밀 다발·자루·국자). 모두에 분홍 꽃 덤불 | 완료 |
| P2 | 폭포: 밀가루 섬의 `HOB_WaterfallCliff` + `HOB_Waterfall_Small`(주석 처리) → 섬 뒤 가장자리 `Waterfalls/IslandWaterfall`(`HOB_Waterfall`, 바깥을 봄, 반지름 topR + 1.2 m — −0.6 m에서는 절벽 기둥 뒤로 숨었음). 구름으로 떨어짐 | 완료 |
| F | 새 부서지는 소품 16종 조각 모델(§89.14 순서: OBJ 내보내기 → 헤드리스 Blender 일괄 → `FetchFractures`). 금 울타리는 wood, 금 기둥·금 가로등·밀 깃발은 pole, 국자는 조각이 멀리 날아가서(더미와 국자가 겹친 탓) squash, 나머지는 chunk. 소품 조각 모델 155개, 부서지는 물체 541개, 조각 모델 없는 물체 0 | 완료 |
| T | 씬 다시 만들기 → AI NavMesh 94 %, 거대 괴물 길 굽기, 콘솔 오류 0. EditMode 505: 실패 2 → 국자 squash 클립 1초가 `Request1119Tests`(소품 클립 > 1.5초)에 걸려 squash를 50프레임으로 늘림 → 다시 돌려 실패 1(`Request1107Tests` 거대 괴물 등장 30 % — 에셋 1.0, §76부터). Play Mode: 배치 3/1(밀가루 섬이 북쪽 30 m 자리로, 폭포도 같이 움직임)·AI 길 굽기 1.33초·섬 3곳 NavMesh 위·남쪽 → 북쪽 섬 길 완성·오류·경고 0. 오프라인 방에서 금 울타리·금 기둥·금 가로등·밀가루 자루·밀 다발 13개를 부숴 조각 13개 재생 확인. 사진 `sfx_preview/s8916/sheet.jpg` | 완료 |

### 89.17 서브 맵 바닥에서 잔디 없애기: 밀밭·초코 퐁듀·아몬드 타일과 나무(2026-11-18)

요청: 밀가루 공장은 건물을 뺀 나머지를 밀밭으로, 초콜릿 분수는 건물 자리를 뺀 나머지를 초코 퐁듀와 초콜릿으로, 아몬드 공장은 건물 자리를 뺀 나머지를 아몬드 나무와 아몬드 타일로 채운다. 세 곳 모두 초록 잔디 같은 바닥이 없어야 한다.

| 단계 | 내용 | 상태 |
|---|---|---|
| G1 | 고원 3개 윗면의 `M_HQ_Grass`를 `M_HQ_Cream`으로 바꿈(`NoGrassTop`, 씬 사본만 — 큰 섬 잔디는 그대로). 서브 맵마다 바닥 원판 `Floor/SubGround`(r 27.6 m — 아몬드 고원 가장자리 덤불·꽃 28 m와 둘레 울타리 29.8 m 안쪽이라 세 고원에 모두 맞음, 묶음과 함께 옮겨짐, 충돌체 없음, 메시 `Generated/HOB_SubGround_<테마>.asset`). 규칙 `keepUnits`에 `Floor` 추가 | 완료 |
| A | 아몬드: 크림 원판 위에 건물 자리를 뺀 3 m 아몬드 타일 184장(4칸마다 무늬 타일, `Tiles`) + 아몬드 나무 14그루(밑동의 잔디 둔덕은 흙 재질로). §89.16 길 타일·울타리·가로등·소품은 주석 처리 | 완료 |
| C | 초콜릿: 녹은 초콜릿 바닥(물결 원판, 새 재질 `M_HQ_ChocoFondue` — ChocoFlow 무늬 크게, 반들반들. 너무 반들거리면 하늘이 비쳐 보라색이라 1.25로 둠). Blender `hq_fondue.py`: 퐁듀 냄비(금 받침·초 + 분홍 냄비 + 녹은 초콜릿 소용돌이·흘러내림 + 초콜릿 묻힌 딸기·마시멜로 꼬치 5개), 땅에 꽂힌 큰 퐁듀 꼬치(딸기·마시멜로·바나나), 밝은 초콜릿 웅덩이 2종(충돌체 없음, 앞쪽에도 14개). 냄비 5·꼬치 9·초콜릿 판/트러플/봉봉/큐브. 케이크·사탕 지팡이·꽃은 뺌 | 완료 |
| F | 밀가루: 흙 원판 + Blender 새 밀밭 덩어리 `HOB_WheatPatch`(2 m 정사각형, 줄기 110개, LOD0 8,580 / LOD1 2,860 삼각형 — 예전 포기는 하나에 14,643). 처음에는 LOD1이 줄기를 1/3만 남겨 멀리서 맨땅 띠가 보였다 → LOD1도 같은 줄기, 거친 모양으로. 상자 표시를 놓은 뒤 `FillWheat`가 건물 자리·입구 → 건물 흙길·상자/로켓/무지개 자리 둘레(2.1 m)를 빼고 397개를 깖. 흔들림 셰이더 LOD 프리팹(`BuildSwayLod`). 예전 밀밭 2개·소품은 주석 처리 | 완료 |
| X | 쓰지 않게 된 `BuildThemeGround`·`BuildWheatField`는 주석 처리 | 완료 |
| D | 새 부서지는 소품 2종(퐁듀 냄비 shell, 퐁듀 꼬치 pole) 조각 모델 → 소품 조각 모델 157개, 부서지는 물체 462개, 조각 모델 없는 물체 0 | 완료 |
| T | EditMode 505: 실패 1(`Request1107Tests` 거대 괴물 등장 30 % — 에셋 1.0, §76부터). Play Mode: 배치 4/0(아몬드 북쪽 30 m·초콜릿 북동·밀가루 북서 — 바닥·밀밭이 묶음과 함께 옮겨짐)·AI 길 굽기 1.40초·섬 3곳 바닥 위 96/96 지점 모두 NavMesh 위·남쪽 → 북쪽 섬 길 완성·오류·경고 0. 서브 맵·고원에 잔디 재질 0. 오프라인 방에서 퐁듀 냄비 2·꼬치 4를 부숴 조각 6개 재생 확인. 사진 `sfx_preview/s8917/sheet.jpg` | 완료 |

### 89.18 AI가 공중(다리·경사로 밑)을 걸어 다님(2026-11-18)

증상(사용자 사진): Heaven Of Bakery에서 AI 쿠키가 하늘 섬 경사로·계단 밑 공중을 걸었다.

원인: AI 경로(`DecoyRoute`)는 NavMesh 길의 꺾이는 점(`path.corners`)만 담고, 모든 화면이 두 점 사이 높이를 곧게 이어 계산한다(`DecoyRoute.Sample`). corners는 수평으로 방향이 바뀌는 곳에만 생기므로, 경사로가 평평한 하늘 다리·발판으로 곧게 이어지는 곳(높이만 꺾이는 곳)에는 점이 없다. 그래서 경사로 중간(예: 17.7 m)부터 멀리 있는 다리 위 점(24 m)까지 높이를 곧게 이어, 평평한 다리 구간에서 AI가 다리보다 최대 3 m 밑을 지나갔다. 재현 때 측정한 위치는 다리 밑 18~21 m 공중이었고, 바로 밑 땅은 큰 섬(약 0 m)이었다.

| 단계 | 내용 | 상태 |
|---|---|---|
| R1 | `DecoyBrain.TryRoute`: corners를 `FollowSlopes`에 통과시킨다. 구간마다 1.5 m 간격으로 NavMesh 높이를 재어, 곧은 선과 0.3 m보다 어긋나는 가장 큰 곳에 점을 넣고 양쪽을 다시 나눈다(깊이 5까지). 점이 12개(`MaxPoints`)를 넘으면 예전처럼 잘린 끝에서 같은 목표로 이어 간다(§69 E2). 경로 형식·네트워크 크기 규칙은 그대로 | 완료 |
| T | 고치기 전: 오프라인 판(거대 괴물·마녀 시간 끔, AI 10)에서 경로 위치 아래를 재면 다리·경사로 밑 3~21 m 공중이 여러 번 나왔다. 고친 뒤: 4초마다 45번(3분), 하늘 섬 위 AI 3~8마리를 재어 NavMesh 면과의 차이 0.5~0.7 m(땅 메시와 NavMesh 면의 보통 간격) — 공중 0. 콘솔 오류·경고 0. EditMode 505: 실패 1(`Request1107Tests` 거대 괴물 등장 30 % — 에셋 1.0, §76부터). 시험용 `OfflineModeBootstrap` 임시 물체는 지우고 씬 저장 | 완료 |

### 89.19 Heaven Of Bakery 환경 오브젝트 배치(조사 → 계획 승인 → 배치, 2026-11-18)

요청: 기존 에셋만으로(새 모델링 없음) 아몬드 공장·초콜릿 분수·밀가루 공장과 공통 장식을 배치. 먼저 씬·에셋을 조사해 계획을 보고하고 승인 뒤 배치.
승인 내용: ① 테마 장식은 각 서브 맵 아래 `Environment`(판마다 자리가 바뀌므로), 큰 섬 공통 장식만 `Map/Environment` ② 새 장식도 거대 괴물이 부숨 ③ 초콜릿 공장 맵 배관·공장 기계 사용 ④ §89.17 바닥 위에 건물 옆 군집·입구 길 장식만 추가. Blender 작업은 Blender MCP로.

| 단계 | 내용 | 상태 |
|---|---|---|
| S | 조사: 맵 반경 190 m, 큰 섬 r ≈ 100 m(높이 0 평평), 고원 3(NW·NE 24 m r 30.5, N 30 m r 32.5), 광장 r 9.6, 돌길 0/90/180/270°(탈출구 r 93)·경사로 쪽 45°/120°, 큰 섬 부지 4(21.7 m), 서브 맵 건물 자리 x ±8.5·z 0.5~17.5. HOB 프리팹 115·FBX 193·재질 175, 테마 분류표 보고 | 완료 |
| H | Hierarchy: `SubMap_<테마>/Environment/{<테마>_Decor, Shared_Decor, Lighting_Decor, GroundTiles}`(예전 Deco·Tiles 대신, 밀밭은 `FlourFactory_Decor/WheatFields`), `Map/Environment/{Shared_Decor, Lighting_Decor}`. 규칙 containers += Environment·AlmondFactory_Decor·ChocolateFountain_Decor·FlourFactory_Decor·Shared_Decor·Lighting_Decor, keepUnits += GroundTiles. `DestructibleCatalog` 묶음 깊이 3 → 4(서브 맵 안 Environment/<테마>_Decor까지) | 완료 |
| A | 아몬드(`BuildAlmondDecor`): 과수원 16그루(x ±17.6·±22.5 격자 + ±0.5 m 흔들기, 회전 무작위, 밑동 흙) · 서쪽 견과 창고 군집(아몬드 상자 3·자루 3·나무통 2) · 동쪽 배관 2·공장 기계 1(`CHO_Pipe`·`CHO_FactoryMachine`) · 입구 큰 알 1·반쪽 2 · 과수원 앞 금 울타리 8·금 기둥 8(사이 통로) · 입구 길 금 가로등 4 · 아몬드 타일 184 그대로 | 완료 |
| C | 초콜릿(`BuildChocoDecor`): 분수(0, 9) 둘레 r 11 고리(초콜릿 바 4·트러플 묶음 2·하트 봉봉 2, 앞 수리 자리 ±30° 비움, 분수를 바라봄) · 대각선 금 가로등 4 · 분수 앞 초콜릿 타일 6(무늬 1) · 뒤쪽 퐁듀 묶음 2(냄비 1 + 꼬치 3, 2.7 m) · 나머지 냄비 3·꼬치 3·초콜릿 판 4·트러플 4·큐브 5 · 웅덩이 14(타일 마당은 피함) | 완료 |
| F | 밀가루(`BuildFlourDecor`): 건물 앞 밀가루 타일 6(무늬 1) · 서쪽 군집(밀가루 자루 4·국자 1·밀 다발 3 + 나무통 2·상자 2) · 흙길 나무 울타리 4(입구 12 m 안 — 그 밖은 경사로·다리 도착 공간) · 밀 깃발 4 · 낮은 가로등 4. 밀밭은 이 장식들 둘레와 타일 마당을 비우고 깖(397 → 약 370) | 완료 |
| P | 큰 섬 광장(`BuildPlazaDecor`): 돌길 사이 8방향, 광장 둘레 돌 고리(r 16) 밖 잔디 r 18에 벤치 4·꽃밭 4, 높은 가로등 4(r 19.4). 처음 r 13은 돌 고리(걷는 길) 위라 옮김. 돌길·기존 장식과 1.6 m 안이면 건너뜀 | 완료 |
| B | 새로 부서지는 종류 2(나무 울타리 wood, 높은 가로등 pole) 조각 모델을 **Blender MCP**(사용자 PC Blender 5.2)로 §89.14 스크립트 실행 → `F:\Blender\transfer\HOB\frac_out`에 바로 저장·푸시·가져오기. 울타리는 조각 하나가 9.9 m 날아가 0.5로 다시. 소품 조각 모델 159, 부서지는 물체 540, 조각 모델 없는 물체 0 | 완료 |
| V | 검증: 장식 125개 — 콜라이더 겹침 0(처음 퐁듀 냄비·꼬치 7 cm → 꼬치 2.7 m로), 파묻힘·공중 0(모든 물체 아래 레이캐스트), 돌길 4방향(r 10~90) 1.2 m 안 장식 0. Play Mode(배치 1/0·0/3): 서브 맵 3곳 가장자리 5방향 → 건물 앞 길 모두 완성(23~28 m), 남쪽 → 초콜릿 섬 길 완성, AI 길 굽기 1.2~2.2초, 콘솔 오류·경고 0. 오프라인 방에서 나무 울타리·높은 가로등·배관·공장 기계·금 울타리·초콜릿 바 부서짐 확인. EditMode 505: 실패 1(`Request1107Tests` 거대 괴물 등장 30 % — 에셋 1.0, §76부터). 사진 `sfx_preview/s8919/top_sheet.jpg`·`game_sheet.jpg` | 완료 |

### 89.20 술래가 끼어 못 나옴 · 서브 맵 3곳이 판마다 바뀌지 않음(2026-11-18)

원인 두 가지가 겹쳐 있었다.
1. **재료 건물이 옆으로 누움**: 테스트 맵에서 가져온 임시 정자(Building_Q1·Q3·Q4)는 부품이 Z-위(−Z = 위) 좌표로 놓여 있어 뿌리에 X 90°가 있어야 선다. 맵 빌더(`PlaceBuilding`, 과일 밭 자리)와 판 시작 때 `MapLayoutRandomizer`가 자리 회전(Y만)으로 덮어써서 정자가 옆으로 누웠다. 절반이 땅·고원 윗면 속(−7.6 m)에 묻히고, 벽·기둥 충돌체가 이상한 각도로 튀어나와 술래가 끼었다. 큰 섬 밑에도 NavMesh가 생겼다. 화면에는 갈색 "ㄇ"자 문처럼 보였다.
2. **정적 일괄 그리기**: 같은 정자 부품(기둥·지붕 테·벽·소켓, 57개)이 테스트 맵의 정적(Batching Static) 표시를 그대로 갖고 있었다. 판 시작 때 서브 맵·과일 밭 건물을 옮기면 충돌체만 새 자리로 가고, 모습은 처음 자리에 남았다. 그래서 맵이 안 바뀌는 것처럼 보이고, 보이지 않는 벽과 지나갈 수 있는 겉모습이 생겼다(배치 값 자체는 판마다 뽑혔다).

| 단계 | 내용 | 상태 |
|---|---|---|
| F1 | 맵 빌더: 테스트 맵 정자 원래 자세에서 "위" 축을 찾아(`UprightTilt`) 놓을 때 Y 회전 × 보정으로(`PlaceBuilding`·과일 밭 자리). 초콜릿 분수(Q2)는 부품을 지우고 분수를 Y-위로 붙이므로 보정 없음 | 완료 |
| F2 | `MapLayoutRandomizer`: Awake에서 과일 밭 건물마다 놓인 자세 − 가까운 자리 회전을 기억(`RememberTilts`)했다가, 다른 자리로 옮길 때 자리 회전 × 기억한 보정 | 완료 |
| F3 | 맵 빌더 `MarkStatic`: 옮겨지는 묶음(SubMaps·FieldBuildings) 아래는 정적 표시를 모두 끔 | 완료 |
| T | 다시 짓기 후 Q1·Q3 24→34 m, Q4 0→10 m로 섬(14 × 14 m, 건물 자리 안). Play Mode 3판(배치 4/1·1/3·1/1): 옮겨지는 묶음 안 정적 일괄 렌더러 0, 서브 맵마다 건물 모습이 묶음과 같은 자리로 이동, 과일 밭 건물 서 있음, 큰 섬 밑 NavMesh는 섬 바깥 절벽 끝(r 99.6, 울타리 밖) 3점뿐, 오류·경고 0. 장식 겹침·공중·돌길 막힘 0. EditMode 505: 실패 1(`Request1107Tests` 거대 괴물 등장 30 % — 에셋 1.0, §76부터). 사진 `sfx_preview/s8920/sheet.jpg` | 완료 |

### 89.21 재료 건물 재료를 테마에 맞게 고정(2026-11-18)

요청: 판마다 섞이던 재료 건물 4곳의 재료를 테마에 맞게 고정.

| 단계 | 내용 | 상태 |
|---|---|---|
| R1 | `Recipe_HeavenOfBakery`의 `fixedBuildingOrder` 켬 → `EscapeAuthority`가 섞지 않고 레시피 순서 그대로(Q1 아몬드 섬 = 아몬드 자루, Q2 초콜릿 섬 = 초콜릿 원액, Q3 밀가루 섬 = 밀가루 포대, Q4 과일밭 = 딸기잼). 건물은 서브 맵 묶음과 함께 옮겨지므로 섬 자리가 바뀌어도 짝은 그대로. `EscapeAssetsBuilder`를 다시 돌려도 순서가 고정된 레시피는 같은 재료 묶음이면 건드리지 않음 | 완료 |
| T | Play Mode 2판(배치 3/0·1/2): 두 판 모두 `buildings=AlmondSack,ChocolateOil,FlourSack,StrawberryJam` 순서(필요 여부 표시 `-`만 판마다 다름) | 완료 |

### 89.22 베이커리 건물 7채(Meshy) 적용(2026-11-18)

요청: `베이커리 맵` 폴더의 과일 창고·딸기잼 공장·오렌지 공방·사과 공방·아몬드 공장·초콜릿 공장·밀 공장 FBX를 텍스처가 깨지지 않게 손보고, 과일 창고 깃발 펄럭임·초콜릿 공장 퐁듀 흘러내림·밀 공장/사과 공방 풍차 회전·밀 흔들림, 가운데 문을 뚫어 들어갈 수 있게(겉보기 자연스럽게, 진저브레드 때 같은 문틀 겹침 없음), z-fighting 없음, 건물마다 어울리는 내부(1층 + 다락)와 소품, 맵 배치, 기존 건물과 같은 부서짐 연출.

결정(질문 답): 아몬드 = Q1(아몬드 섬)·초콜릿 = Q2(초콜릿 섬, 분수·기둥 자리)·밀 = Q3(밀가루 섬)·딸기잼 = Q4(과일밭 재료 건물), 과일 창고·오렌지·사과 = 과일밭 일반 건물. 문은 벽 색으로 마감한 열린 출입구, 내부는 1층 + 다락. 폭 14 m 대신 쿠키 키(2.27 m)에 맞춰 문 높이 2.7 m가 되게 키움(폭 16~24 m).

| 단계 | 내용 | 상태 |
|---|---|---|
| K1 | Meshy 7채: 크기 맞춤·110k 줄이기·매끈한 사본으로 UV 펼치기(회전 없는 AABB 묶기, 5.2의 CONCAVE/CONVEX는 UV가 뭉개짐)·GPU 굽기(albedo/normal 4096, rough/metal 2048) → `F:\3DTagOfChaos\베이커리 맵\_work\out\<키>` | 완료 |
| K2 | 문: 칠해진 문 모양(아치, 0.04 m 안쪽)대로 외관을 잘라 원래 문틀은 그대로(겹침 없음), 통로 안벽·바닥은 벽 색. 방 = 상자 여러 개를 합친 안쪽 껍데기(외관에서 0.4 m 안 → z-fighting 없음)·0.6 m 격자 AO·대들보. 다락 X/Y 방식 자동 선택(머리 높이 검사, 경사 ≤ 41°)·계단·난간 | 완료 |
| K3 | 소품: Blender로 21종 새로 제작(`hob/hq_bakery.py`) + 기존 HOB 소품 — 건물마다 테마 배치(벽 따라 앞면이 방 안, 문 길·계단·꽂는 자리 비움, 다락 위 따로). 주인공 소품(보일러·압착기·화덕·맷돌 등)을 먼저 놓고 좁은 방은 0.85·0.72배로 줄여서라도 둠(`props.json` `s`) | 완료 |
| K4 | 움직이는 부품: 밀 공장·사과 공방 풍차 날개 분리 → `SpinPart`(−22·−32 °/초), 과일 창고 깃발 새로 만듦(제비꼬리, `FlagWave` 셰이더 세계 좌표 펄럭임 — 가져오기 배율 100 때문에 물체 좌표로는 18 m 늘어났음), 초콜릿 퐁듀 단 테두리에서 흘러내리는 줄기 77개 → `TextureScroll`, 밀 공장 앞 노란 밀 면을 지우고 `HOB_WheatPatch` 12곳(흔들리는 밀) | 완료 |
| K5 | 내보내기·Unity: `HobBakeryBuildings`(재질 다시 잇기·COL_ 충돌체·소품/빛/밀 표시점·움직이는 부품·`SocketPoint`) → 프리팹 7개. `HeavenOfBakeryMapBuilder`: 자리 반쪽 8 → 12.5 m, 재료 건물 자리·금지 구역 넓힘, `InstallBakery`(임시 건물 지우고 프리팹, 수리 지점·꽂는 자리·빛 기둥을 `SocketPoint`로), 초콜릿 섬 분수·기둥·일반 건물 표지판 주석 처리 | 완료 |
| K6 | 부서짐: Unity에서 건물 원본 OBJ 내보내기 → 클라우드 Blender에서 Voronoi 30~36조각(속은 빵색, 초콜릿은 진갈색) + 4방향 무너짐(강체 굽기, 96프레임 × 4) → `Fractured/HOB_BLD_*_Fractured.fbx`·`_Collapse.fbx`(Collapse_0~3), `DestructionRulesSetup.Refresh` → 건물 45종. 낮고 넓은 공방이 거의 안 무너지던 것 → 땅에 닿은 키 큰 벽 밑동도 맞은 방향으로 넘어지게 | 완료 |
| K7 | 들어가기 고침(Play Mode에서 발견): ① 계단 바깥 난간 충돌체가 발치부터 막아 벽에 붙은 발치로 올라설 길이 없음 → 아래 1.4 m 난간 비움 + 열린 옆에 낮은 쐐기(0.7 m 구간·폭 0.85 m) + 그 앞 소품 비움. ② 문턱이 땅 위 0.8~2.6 m인데 문 앞 계단이 줄인 껍데기 충돌체에서 빠지거나 경사판 위로 턱이 남음 → 문 앞 보이지 않는 진입 경사(11~29°) + 문턱 평판, 그 구간의 껍데기 계단 면 지움 | 완료 |
| T | Play Mode(HeavenOfBakery, 오프라인 방): 7채 모두 땅에서 걸어 문 안으로 들어감 · 방 바닥에서 계단 옆으로 올라 다락 높이 도달 · 쿠키 AI 길(문 안쪽·방 가운데) 7채 모두 PathComplete · 거대 괴물 4번 밟기로 과일 창고·밀 공장 무너짐(조각 자리 맞음, 나머지 5채는 에디터에서 조각 모델 위치 0.4 m 안) · 밀 공장 날개 회전·밀 흔들림 12곳. EditMode 504개 중 501 통과 → 조각 건물 수 기대값 38 → 45(Request1108·1119, 옛 줄 주석) 고친 뒤 통과, 남은 실패는 이전부터의 Request1107 1개 | 완료 |
| DOC | 이 절·README. Blender 스크립트(`bk/`)·`hq_bakery.py`·Unity 스크립트 사본은 Zoselro/Blender 저장소에 보관 | 완료 |

참고: 사과 압착기 0.72배·과일 창고 게시판 0.85배·통 0.72배·잼 보일러 0.72배·맷돌 0.72배(좁은 방). 잼 공장 꽂는 자리는 방 가운데라 문에서 곧장 들어가면 부딪히고 옆으로 돌아 들어감.

### 89.23 Heaven Of Bakery 다시 배치 — 섬 크기 맞춤·서브 맵 세 방향·짧은 나선 경사로·넓은 다리·술래 건물 입장(계획, 2026-11-19)

요청(요약):
1. 1층(큰 섬)이 다른 맵(서브 맵 섬)보다 너무 크다 → 크기를 비슷하게, 1층만 조금 더 크게.
2. 술래가 건물에 들어가기 너무 힘들다 → 술래도 들어갈 수 있게 건물 수정.
3. 1층을 가운데에 두고 초콜릿·아몬드·밀 공장 섬이 1층 둘레 세 방향(12시·4시·8시)에 떠 있고, 1층에서 각 섬으로 나선형 경사로로 올라간다. 12시 섬은 지금보다 더 멀리. 섬끼리는 그림의 직선(삼각형)으로 오간다. 나선 경사로 길이는 지금의 75%.
4. 마녀가 소환한 괴물(거대 괴물)이 다리를 못 건넌다 → 다리 폭을 넓혀 거대 괴물·술래 모두 다니게.

#### 0. 지금 코드 기준 사실(읽은 소스)

| 항목 | 지금 값 | 소스 |
|---|---|---|
| 큰 섬 | 반지름 100 m(`hq_island(100.0, 30.0, 15)`), 울타리 r 96, 맵 반경 190 | `HeavenOfBakeryMapBuilder.FieldRadius/FenceRadius/MapRadius`, `hob/build_hq_all.py` |
| 서브 맵 섬 | 윗면 반지름 30.5/32.5/30.5 m, 높이 24/30/24 m, 자리 NW(−88, 121)·N(0, 152)·NE(88, 121) — 셋 다 북쪽 | `Slots` |
| 서브 맵 내용 | 반지름 26 m 안에만 둠(`LocalFree` `d + r > 26f`), 바닥 `SubGroundR = 27.6f` | `LocalFree`, `SubGround` |
| 경사로 | `HOB_SwitchRamp_24m` = 3줄 지그재그, 폭 3.4 m·줄 간격 5 m·한 줄 26 m(+3), 길이 약 96.7 m, 기울기 약 14°. NW·NE 2개만(N은 다리 발판 + 6 m 계단) | `hq_switch_ramp(H=24.0, W=3.4, lane=5.0, leg=26.0, …)`, `BuildRamps` |
| 다리 | `HOB_Bridge_10m` 폭 4.0 m(난간 포함 겉 4.3 m), 10 m 토막(`SpanMax`) | `hq_bridge(L=10.0, W=4.0)`, `Spans` |
| 거대 괴물 길 | 몸 반지름 3 m·키 10 m·오를 턱 0.6 m·기울기 30°, 굽는 층 = 땅(y 1) 한 층뿐(`floor0 y=1`) | `GiantNavMesh.AgentRadius…`, `GiantNavMeshBaker.BakeScene` |
| 술래(MonsterPlayer) | 크기 3.14배 → 겉모습 키 6.47 m·폭 7 m, 충돌 캡슐은 반지름 0.31 m·높이 1.1 m(발밑)뿐, 카메라 거리 4.5 m | `Resources/MonsterPlayer`, `MonsterController.cameraDistance` |
| 베이커리 건물 문 | 높이 2.7 m·폭 약 2.4 m(쿠키 키 2.27 m 기준), 방 높이 3.2~6 m | §89.22 `cfgk.py` `f = 2.7/(zt−zb)` |
| 배치 무작위 | 서브 맵 묶음 3개를 슬롯 3곳에 순열로 옮김, 과일밭 4자리에 재료 건물 1·일반 3 | `MapLayoutRandomizer.Apply` |
| 실내 상자 | 숨을 곳 실내를 상자로 등록(소리용), `IndoorZone.At(point)` 제공 | `IndoorZone` |

원인:
- 4번: 다리 폭 4 m에서 거대 괴물 몸 반지름 3 m를 빼면 걸을 띠가 없다(폭 6 m 이상이어야 길이 생김). 게다가 굽는 층이 땅 하나라 하늘 섬 높이(24·30 m)는 길이 아예 없다.
- 2번: 술래의 충돌 캡슐은 작아서 몸은 문을 지나가지만, 키 6.47 m 몸과 4.5 m 뒤 카메라가 2.7 m 문·3~6 m 방에 걸리고 묻힌다.

#### 1. 크기·자리 설계(제안 값)

```
큰 섬(1층)      반지름 62 m(지금 100) — 서브 맵 섬의 약 1.24배("조금 더 크게")
서브 맵 섬 3개   윗면 반지름 50 m(지금 30.5~32.5), 세 섬 모두 같은 모델·같은 높이 24 m
방향            초콜릿 12시(90°) · 밀 4시(330°) · 아몬드 8시(210°) — 무작위 배치는 그대로(순열)
경사로          큰 섬 가장자리 r 58에서 바깥 공중으로 3줄 지그재그(길이 약 72 m = 지금의 75%, 기울기 약 19°)
                꼭대기 r ≈ 84, 높이 24 m → 하늘 다리 20 m → 섬 가장자리
섬 가운데 거리   62 + 22(경사로) + 20(다리) + 50 = r ≈ 154 (12시 섬: 지금 가장자리 틈 16 m → 42 m, 더 멀리)
섬끼리 다리      삼각형 세 변: 중심 사이 154·√3 ≈ 267 m, 가장자리 사이 약 167 m → 쉬는 발판(작은 떠 있는 바위) 2곳씩
다리·경사로 폭   9 m(난간 안쪽 8.4 m) — 거대 괴물 몸 지름 6 m + 여유, 술래 몸 폭 7 m도 지나감
마녀             315°(남동, 이제 밀 섬 쪽) → 270°(남쪽, 4시·8시 섬 사이 빈 하늘)
```

큰 섬 안(반지름 62 m)에 들어갈 것:

| 것 | 지금 | 바꾼 뒤 |
|---|---|---|
| 광장·술래방 | r 16(`PlazaScale 1.67`) | 그대로 |
| 둥근 길 | r 23/25 | 그대로 |
| 과일밭 자리 4곳(25 m) | r 55, 200°·250°·290°·340° | r 40, 60°·120°·240°·300°(경사로 입구 90°·210°·330° 사이) |
| 탈출구 4곳 | r 93, N·E·S·W | r 56, 0°·150°·270°의 빈 곳 + 30°(경사로·자리 피해 다시 고름, `Exits`) |
| 쿠키 시작·폭포 | 215~335° | 자리 사이 빈 각도로 다시 계산 |

#### 2. 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| L0 | 시험 기준 잡기: 지금 맵에서 술래로 건물 7채 문 통과·방 안 이동을 Play Mode로 재고(카메라가 벽에 묻히는 위치·끼는 곳 기록), 거대 괴물 길 굽기 결과(층별 면적) 기록 | ⬜ |
| B1 | Blender 모델: 큰 섬 `HOB_Island_Main` 반지름 62, 서브 섬 `HOB_Plateau_Sky50`(반지름 50, 세 섬 공용), 넓은 다리 `HOB_Bridge_Wide_10m`(폭 9 m), 넓고 짧은 경사로 `HOB_SwitchRamp_Wide_24m`(폭 9 m·줄 간격 10.5 m·한 줄 13 m, 받침 기둥), 쉬는 발판 바위 `HOB_SkyIslet_L`(반지름 8 m) → FBX → `HobPrefabBuilder.BuildAll` | ⬜ |
| M1 | `HeavenOfBakeryMapBuilder` 상수·`Slots`·`LotRadius/LotDeg`·`Exits`·`WitchDeg`·`MapRadius` 바꿈(아래 코드), `BuildRamps` 3개(초콜릿 쪽도 경사로), `BuildBridge`(N 발판·6 m 계단) 대신 `BuildSkyLinks`(섬끼리 삼각형 다리 + 쉬는 발판), `SlotGaps` 3방향(경사로 다리 1 + 이웃 섬 다리 2) | ⬜ |
| M2 | 서브 맵 내용 반지름 26 → 46 m: `LocalFree`·`LocalSpot`·`SubGround`(`SubGroundR`)·타일 바닥·나무 격자·밀밭(`FillWheat`)·상자 자리를 반지름 상수 하나(`SubContentR`)로 묶고, 장식 개수는 넓이 비례(약 3배)로 늘림. 건물 앞(−Z) 길 비움 각도는 경사로 다리 쪽 + 이웃 섬 다리 두 쪽으로 | ⬜ |
| M3 | 거대 괴물 길: `GiantNavMeshBaker` 굽는 층에 하늘 섬 높이(24 m)를 더하고 경사로·다리를 이어서 굽기(층마다 따로 굽던 것 → 한 덩어리 범위), `RuntimeNavMeshBaker`도 같은 범위(`MapNavMeshRules.BoundsFor`는 이미 −80~+65 m라 높이는 들어감). 경사로 기울기 19° < `AgentSlope 30°` 확인 | ⬜ |
| S1 | 술래 건물 입장(결정 필요 — 아래 Q2). 추천안: 실내에 들어가면 술래를 줄임 — 베이커리 건물 프리팹에 `IndoorZone`(방 상자 + 문 통로)을 붙이고, `MonsterController`가 실내에서 몸·카메라를 0.45배(키 약 2.9 m)로 0.3초에 걸쳐 줄였다가 나오면 되돌림. 줄인 정도는 위치로 정해지므로(각 화면이 같은 상자로 계산) 네트워크 동기화가 따로 필요 없음. 문은 높이 2.7 → 3.3 m로 조금 올림(§89.22 `cfgk.py` 문 높이 기준) | ⬜ |
| S2 | 줄었을 때 잡기 판정·돌진 거리·발소리 크기·카메라 충돌 반지름도 같은 비율 적용(`MonsterGrabKillTrigger` 반지름, 돌진 `bodyRadius`, `cameraDistance`) — 줄인 술래가 쿠키보다 약하지 않게 잡기 판정 최소값 유지 | ⬜ |
| T | EditMode: 새 시험 `Request1123Tests` — 섬 반지름 비(1.15~1.35), 세 섬 각도 120° 간격, 경사로 길이 ≤ 지금의 76%, 다리·경사로 충돌 폭 ≥ 8 m, 거대 괴물 길이 섬 셋에 닿음, 실내에서 술래 배율 < 0.5. Play Mode: 쿠키·술래·거대 괴물로 1층 → 경사로 → 섬 → 이웃 섬 다리 → 섬 돌아오기, 술래 7채 입장·잡기, 배치 무작위 6순열, 콘솔 오류 없음 | ⬜ |
| DOC | 이 절 완료 표시·README | ⬜ |

#### 3. 코드 스니펫(계획 — 실제 소스에 맞춘 바꿀 자리)

M1 — 상수와 슬롯(`HeavenOfBakeryMapBuilder.cs` 24~55행):

```csharp
// public const float FieldRadius = 100f, FenceRadius = 96f;
public const float FieldRadius = 62f, FenceRadius = 58f;          // §89.23 큰 섬을 서브 섬(50 m)의 약 1.24배로
// public const float MapRadius = 190f;
public const float MapRadius = 215f;                               // §89.23 섬 중심 r 154 + 반지름 50 + 여유

public const float SkyR = 50f, SkyTop = 24f, SkyDist = 154f;       // §89.23 서브 섬 세 개 같은 크기·같은 높이
public static readonly float[] SkyDeg = { 210f, 90f, 330f };       // 슬롯 0 = 8시(아몬드), 1 = 12시(초콜릿), 2 = 4시(밀) — 무작위 배치 순열은 그대로
public static readonly (string name, Vector3 pos, string plateau, float top, float topR, float footR)[] Slots =
{
    ("SubSlot_SW", Polar(SkyDist, SkyDeg[0]), "HOB_Plateau_Sky50", SkyTop, SkyR, SkyR + 2.5f),
    ("SubSlot_N",  Polar(SkyDist, SkyDeg[1]), "HOB_Plateau_Sky50", SkyTop, SkyR, SkyR + 2.5f),
    ("SubSlot_SE", Polar(SkyDist, SkyDeg[2]), "HOB_Plateau_Sky50", SkyTop, SkyR, SkyR + 2.5f),
    // 예전 §89.13: NW (−88.17, 121.35) 24 m · N (0, 152) 30 m · NE (88.17, 121.35) 24 m
};

// public const float LotRadius = 55f, LotHalf = 12.5f;
public const float LotRadius = 40f, LotHalf = 12.5f;
// public static readonly float[] LotDeg = { 200f, 250f, 290f, 340f };
public static readonly float[] LotDeg = { 60f, 120f, 240f, 300f };  // 경사로 입구(90·210·330°) 사이
// public const float WitchDeg = 315f;
public const float WitchDeg = 270f;                                 // 4시·8시 섬 사이 빈 하늘
```

(`Polar`는 189행 `private static Vector3 Polar(float r, float deg) => RoundMapKit.Polar(r, deg);` — 메서드라 정적 필드 초기화에서 그대로 쓸 수 있다.)

M1 — 경사로 3개(지금 `for (int s = 0; s <= 2; s += 2)` → 셋 다):

```csharp
// private const float RampTopR = 93f, RampLane = 5f, RampEndY = 32f, RampBackY = 4.2f;
private const float RampBaseR = 58f;                               // 큰 섬 가장자리(울타리 틈)에서 시작해 바깥 공중으로
private const float RampLane = 10.5f, RampEndY = 22f, RampBackY = 4.5f, RampWidth = 9f;   // 새 모델 HOB_SwitchRamp_Wide_24m
public static Vector3 RampTopEnd(int slot) => RampOut(slot) * (RampBaseR + RampEndY);
private static void BuildRamps(Transform ground)
{
    Transform group = Group(ground, "Ramps");
    for (int s = 0; s < Slots.Length; s++)                          // 예전: s = 0, 2(N은 계단)
    {
        GameObject ramp = Put("HOB_SwitchRamp_Wide_24m", group, RampOrigin(s), RampRot(s));
        if (ramp != null) ramp.name = $"Ramp_{Slots[s].name.Substring(8)}";
        Spans(group, RampTopEnd(s) + Vector3.up * SkyTop, SkyBridgeEnd(s) + Vector3.up * SkyTop, "Sky" + s, "HOB_Bridge_Wide_10m");
    }
}
```

M1 — 섬끼리 삼각형 다리(지금 `BuildBridge`의 N 발판·계단은 주석 처리):

```csharp
// 섬 a → b 가장자리를 잇고 가운데 1/3·2/3 지점에 쉬는 발판(떠 있는 바위)
private static void BuildSkyLinks(Transform ground)
{
    Transform group = Group(ground, "SkyLinks");
    for (int a = 0; a < 3; a++)
    {
        int b = (a + 1) % 3;
        Vector3 ca = Flat(Slots[a].pos), cb = Flat(Slots[b].pos), d = (cb - ca).normalized;
        Vector3 ea = ca + d * (SkyR - 1f), eb = cb - d * (SkyR - 1f);
        Vector3 p1 = Vector3.Lerp(ea, eb, 1f / 3f), p2 = Vector3.Lerp(ea, eb, 2f / 3f);
        foreach (Vector3 p in new[] { p1, p2 }) Put("HOB_SkyIslet_L", group, p + Vector3.up * (SkyTop - 1.0f), Quaternion.LookRotation(d));
        Spans(group, ea + Vector3.up * SkyTop, eb + Vector3.up * SkyTop, $"Link{a}{b}", "HOB_Bridge_Wide_10m");
    }
}
// Spans(group, a, b, tag) → Spans(group, a, b, tag, model): 모델 이름을 받게(넓은 다리)
```

M2 — 서브 맵 내용 반지름 하나로:

```csharp
public const float SubContentR = SkyR - 4f;                         // 46 m(예전 26 = 30 − 4)
// if (d + r > 26f) return false;
if (d + r > SubContentR) return false;
// 앞 ±55° 비움 → 길이 닿는 세 방향(경사로 다리·이웃 섬 다리 2) 각각 ±12°·r > 8 비움
foreach (float g in LocalGapDeg(slot)) if (d > 8f - r && Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(l.x, -l.z) * Mathf.Rad2Deg, g)) < 12f) return false;
```

M3 — 거대 괴물 굽는 층(`GiantNavMeshBaker` 125행 근처):

```csharp
var floors = new List<float> { ground };
// §89.23 하늘 섬(24 m)도 거대 괴물이 다닌다 — 경사로·다리로 이어지므로 같은 굽기 범위에 넣는다
if (scene.name == HeavenOfBakeryMapBuilder.MapName) floors.Add(HeavenOfBakeryMapBuilder.SkyTop);
```

S1 — 실내에서 술래 줄이기(`MonsterController`, 새 필드):

```csharp
public const float IndoorScale = 0.45f, IndoorScaleSeconds = 0.3f;   // §89.23 베이커리 건물 안: 키 6.47 → 약 2.9 m
private float baseScale, indoorT, indoorK = 1f;                      // Awake(140행)에서 baseScale = transform.localScale.x
private void LateUpdate()
{
    // 위치만으로 정한다(모든 화면이 같은 IndoorZone 상자로 계산) — 원격 술래도 따로 알림 없이 같은 크기
    bool inside = IndoorZone.At(transform.position + Vector3.up * 0.5f) != null;
    indoorT = Mathf.MoveTowards(indoorT, inside ? 1f : 0f, Time.deltaTime / IndoorScaleSeconds);
    float k = Mathf.Lerp(1f, IndoorScale, indoorT);
    transform.localScale = Vector3.one * baseScale * k;
    indoorK = k;
}
// public float CameraDistance => cameraDistance;                     // 119행 — 카메라가 읽는 값
public float CameraDistance => cameraDistance * indoorK;             // 실내에서 카메라도 가깝게(벽에 묻히지 않게)
```

S1 — 건물 프리팹에 실내 상자(`HobBakeryBuildings.BuildOne`, json의 방 상자·문 통로에서):

```csharp
var zone = root.AddComponent<IndoorZone>();
zone.EditorSetBoxes(info.boxes.Select(b => BoxToLocal(b, ex, ey, ez)).Append(DoorTunnelBox(info.door, ex, ey, ez)).ToArray());
```

#### 4. 위험·확인할 것

- 섬끼리 다리가 약 167 m로 길다(쉬는 발판 2곳). 더 짧게 하려면 섬 거리를 줄여야 하는데 그러면 12시 섬이 다시 가까워진다 — Q1.
- 큰 섬이 62 m로 줄면 과일밭 4자리·탈출구 4곳·광장이 빽빽해진다. 장식(`BuildFieldDeco`)·폭포·쿠키 시작 자리 개수를 넓이 비율(약 0.38배)로 줄인다.
- 서브 섬 모델이 커져(반지름 50) 서브 맵 장식·상자·밀밭 개수가 늘어나면 그리는 양이 늘어난다 — 정적 묶음은 서브 맵 묶음이 옮겨져서 못 쓰므로(§89.20) 장식은 GPU 인스턴싱 재질로.
- 경사로가 큰 섬 밖 공중으로 나가므로 아래 받침(기둥·떠 있는 바위)이 없으면 떠 보인다 — 모델에 받침 기둥을 섬 아래 바위까지 내림.
- §89.22 조각 모델·건물 프리팹은 그대로 쓴다(S1을 고르면 문 높이만 바뀌어 건물 7채를 다시 내보내고 조각 모델도 다시 만든다).
- Unity 프로젝트가 F: → E: 드라이브로 옮겨졌다 — Blender 스크립트(`bk/`)의 F: 경로를 E:로 바꾼다.

#### 5. 질문

- Q1 섬 크기·거리: 큰 섬 r 62 / 서브 섬 r 50 / 섬 중심 거리 154(12시 섬 가장자리 틈 16 → 42 m, 섬끼리 다리 약 167 m)로 할지. 다리를 짧게(약 120 m) 하려면 거리 130으로 줄임(틈 18 m).
- Q2 술래 건물 입장 방식: (A, 추천) 실내에서 술래가 0.45배로 줄어듦 + 문 3.3 m · (B) 건물·문을 술래 키에 맞게 크게(문 약 7 m — 건물 폭 40~60 m가 되어 줄어든 큰 섬에 4채가 안 들어감) · (C) 이 맵에서만 술래를 항상 작게(약 0.6배).
- Q3 삼각형 다리를 섬 가장자리끼리 곧게 잇는 것(그림 그대로)으로 할지, 경사로 꼭대기끼리 잇는 것으로 할지.

### 89.24 §89.23 고침 — 다리 모두 없앰·섬마다 하늘 대포 2개(AI도 사용)·1층 일반 건물 뺌·술래 크기 건물(계획, 2026-11-19)

§89.23에서 바뀐 결정(사용자):
- 1층(큰 섬)에는 재료 건물(딸기잼 공장)만 둔다 — 일반 건물 3채(과일 창고·오렌지 공방·사과 공방)는 뺀다.
- 다리는 모두 없앤다(지금의 하늘 다리·N 발판·계단, §89.23의 섬끼리 삼각형 다리). 1층 → 세 섬은 나선 경사로 3개(지금의 75% 길이)로만.
- 세 섬 사이는 대포로 오간다. 섬마다 대포 2개: 초콜릿 섬 → 밀·아몬드, 아몬드 섬 → 밀·초콜릿, 밀 섬 → 초콜릿·아몬드. AI(쿠키 미끼)도 쓴다.
- 술래 입장: B안 — 건물·문을 술래 키(6.47 m)에 맞게 키움(문 높이 7 m, 건물 2.59배). 텍스처 깨짐·z-fighting 없게.
- 대포 모델은 사용자가 FBX로 줄 예정 — 그전까지 임시 대포(`HOB_SkyCannon`)를 쓴다.

배치도: `layout_8923_v3.png`(위에서 본 그림) · 임시 대포: `skycannon_prev.png`

#### 1. 배치(제안 값)

| 항목 | 값 |
|---|---|
| 큰 섬(1층) | 반지름 85 m. 광장·술래방 + 남쪽(270°) 재료 건물 자리 1곳(64 × 50 m) + 탈출구 4곳(30°·150°·240°·300°) |
| 서브 섬 3개 | 반지름 68 m(큰 섬이 약 1.25배), 모두 높이 24 m, 같은 모델 |
| 섬 방향·거리 | 초콜릿 90°·아몬드 210°·밀 330°, 섬 중심 r 177(큰 섬 가장자리 85 + 경사로 24 + 섬 반지름 68) |
| 나선 경사로 | 큰 섬 가장자리 → 서브 섬 가장자리에 바로 닿음(다리 없음). 3줄 지그재그, 길이 약 72 m(지금 96.7 m의 75%), 폭 9 m, 기울기 약 19° |
| 대포 | 섬마다 2개, 가장자리에서 12 m 안쪽, 포구가 목표 섬을 봄. 착지 자리 = 목표 섬 가장자리에서 18 m 안쪽(흰 원) |
| 대포 비행 | 약 201 m, `ColaCannonRules.FlightSeconds` = min(7, 1 + 201/40) ≈ 6초, 꼭대기 +40 m(`ApexHeight` 상한) |
| 마녀 오는 쪽 | 270°(아몬드·밀 섬 사이 빈 하늘) |
| AI 경로 좌표 | 가장 먼 곳 r 177 + 68 = 245 m < `DecoyRoute.CoordLimit` 327 m — 그대로 담김 |

#### 2. 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| A0 | 임시 대포 `HOB_SkyCannon`(클라우드 Blender): 받침 + `SkyCannon_Turret` + `SkyCannon_Barrel`(핀 2.2 m, 포구 +Z 2.8 m, 뒤 −Z 1.8 m) + `SkyCannon_Hatch`(뒤, 위로 젖혀짐) + 뒤 계단 4칸. 사용자 FBX가 오면 같은 이름(Turret/Barrel/Hatch) 규칙으로 바꿔 끼움 | 모델 완료(미리보기) · Unity 넣기 ✅(`HOB_SkyCannon` 프리팹·섬마다 2대 배치) |
| M1 | `HeavenOfBakeryMapBuilder`: 큰 섬 r 85·서브 섬 r 68(모델 다시 만듦)·`Slots` 세 방향·`LotDeg` 1자리·`Exits`·`WitchDeg 270`·`MapRadius`. `BuildBridge`·`Spans`·`SkyBridgeEnd` 호출 주석 처리, `BuildRamps` 3개(경사로 꼭대기가 섬 가장자리에 바로 닿게), `SlotGaps`는 경사로 1곳만 | ✅ 2026-11-19 — 사용자 확인 뒤 하늘 섬 고도 24 → 48 m(섬 중심 r 168 → 192, `MapRadius` 270), 경사로 `HOB_SwitchRamp_Wide_48m`(같은 기울기, 한 줄 36.4 m, 길 145 m). 시험 굽기: 쿠키 AI 1층→세 섬 PathComplete(275~321 m), 거대 괴물 섬·경사로 못 감 |
| M2 | 1층 일반 건물 빼기: `BuildLots`의 `generalModels` 설치 주석, `LotDeg` 1개, `MapLayout.LotCount` 4 → 1(재료 건물 자리 고정), `MapLayoutRandomizer`의 `generalBuildings` 빈 배열 허용 | ✅ 2026-11-19 |
| C1 | 고정 대포 데이터: `EscapeState.Cannon`에 `FixedId`(sbyte, −1 = 콜라 대포 아이템) 추가, 직렬화 1바이트. 씬의 `SkyCannonPoint`(번호·목표 섬·착지 자리) 6개를 `EscapeManager`가 들고 있음 | ✅ 2026-11-19 |
| C2 | 탑승: 새 요청 `EscapeOp.SkyCannonBoard = 29`(A = 대포 번호, B = 탈 사람 — 0이면 보낸 사람, AI면 AI 번호). 방장 `EscapeAuthority.SkyCannonBoard`가 쓰는 중인지·거리·쿨다운을 보고 `State.Cannons`에 `FixedId` 항목을 넣음(Dest = 착지 자리, AimYaw = 대포 방향 고정) — 시간표·보호·`IsRidingCannon`은 콜라 대포 것을 그대로 씀 | ✅ 2026-11-19 |
| C3 | 화면: `SkyCannonView`(씬에 놓인 대포 — 생성·사라짐 없음) — `ColaCannonView`의 해치·회전대·포신·거품·비행·착지 그리기를 공통 함수로 빼서 같이 씀. 다른 사람도 탈 수 있게 안내 문구 "E 대포 타기(→ 밀 공장)". 한 번에 한 명, 쿨다운 2초 | ✅ 2026-11-19 |
| C4 | AI: `DecoyGait.Fly = 6` 추가 — `DecoyRoute.Sample`이 Fly 경로를 `ColaCannonRules.FlightPoint`(입구 → 착지, 모든 화면이 같은 시각으로 계산)로 그림. `DecoyBrain`: 목표 지점이 다른 섬이고 대포 쪽이 더 가까울 때(또는 도망칠 때 술래 반대쪽 섬으로) → 대포 계단까지 걷기 경로 → 도착 시각에 `SkyCannonBoard`(B = AI 번호) → 들어가기 1.5초 + 비행 경로(Fly) → 착지 뒤 다음 행동 | ✅ 2026-11-19 |
| C5 | 거대 괴물·술래: 대포는 쿠키·AI만(술래·거대 괴물은 경사로) — 확인 필요(Q1) | ✅ 2026-11-19 |
| B1 | 건물 B안: §89.22 파이프라인(`bk/cfgk.py`)의 문 높이 기준 2.7 → 7.0 m(`f = 7.0/(zt−zb)`, 2.59배) → s1(UV·굽기 4096을 다시 — 늘린 크기에 맞춰 텍스처 늘이지 않고 새로 굽기) → s2(방은 외관 0.4 m 안·문 통로) → 소품(쿠키 크기 그대로, 넓어진 방에 더 놓음) → s3 → 조각 모델 다시. 1층 재료 건물 1채 + 섬 3채 = 4채만(일반 3채는 보관) | ✅ 2026-11-19 — 잼·아몬드·초코·밀 4채 2.59배(`BSCALE`), 문 높이 7.0 m·폭 5.7~6.6 m, 텍스처는 새로 굽기(늘이지 않음), 조각·4방향 무너짐 다시. A안 백업 `cloud/out_A`·`export_A`·`fracout_A` |
| B2 | 건물 내부 높이가 커지므로 다락 높이(`deck_h`)·계단 길이·조명 범위·`IndoorZone` 상자 다시 계산. 술래 카메라(4.5 m)가 방 안에서 벽에 묻히지 않는지 Play Mode로 확인 | ✅ 2026-11-19 — 다락 바닥 3 m, 조명 `range 9×bs`·`intensity 1.3×√bs`, 맵 빌더 건물 자리(`BuildingRect`)를 모델 크기에서 다시 잼(`LotHalf 27`·`SubGroundR 52`). `IndoorZone`은 소리 전용이라 §89.22 건물엔 원래 없음(바꿀 것 없음). 천장(소켓 위) 10.9~17.9 m > 술래 카메라 4.5 m(오프라인 판은 술래로 시작할 수 없어 Play Mode 카메라 대신 천장 높이를 잼) |
| N1 | 거대 괴물 길: 하늘 섬 높이(24 m) 굽기 추가(`GiantNavMeshBaker` floors), 경사로 폭 9 m라 몸 반지름 3 m가 지나감. 쿠키 AI 길(`DecoyNavMesh`)은 섬 셋이 경사로로만 이어지고, 섬끼리는 대포(길 밖)로 이어짐 | ✅ 2026-11-19 — 사용자 답에 따라 거대 괴물은 1층만: `MapNavMeshRules.GiantSources`가 `Ramps` 아래 충돌체를 못 걷는 곳으로 둠. 시험 굽기: 쿠키 AI 1층→세 섬 PathComplete(199~247 m), 거대 괴물 세 섬 PathPartial·경사로 위 샘플 없음 |
| T | EditMode `Request1124Tests`: 대포 6개가 각자 다른 두 섬을 봄·착지 자리가 목표 섬 위·비행 ≤ 7초, `DecoyRoute` Fly 직렬화 왕복, `SkyCannonBoard` 거절(이미 탄 중·멀리·술래). Play Mode: 쿠키가 대포 6개 모두 타고 착지, AI가 대포를 써서 섬을 옮김(방장 교체 중에도), 술래가 4채 모두 들어가 방 안을 돎, 거대 괴물이 경사로로 섬에 올라감, 콘솔 오류 없음 | ✅ 2026-11-19 — EditMode 전체 512 중 511(실패 1 = `Request1107Tests` 거대 괴물 등장 확률 1.0, 이번과 무관). 술래 몸(반지름 1 m·키 6.47 m와 충돌체 0.31 m·1.1 m)이 4채 문을 모두 통과(물리 캡슐 쓸기). B안 맵에서 Play Mode 대포: 쿠키 6.6초 비행·착지, 쿨다운 중 AI 거절, AI가 대포로 섬 이동. NavMesh: AI 1층→세 섬 PathComplete(244~285 m), 거대 괴물 섬 PathPartial(1층만). 콘솔 오류 없음 |
| DOC | 이 절 완료 표시·README | ✅ 2026-11-19(이 절·§89.25 결과) |

#### 3. 코드 스니펫(실제 소스 기준 바꿀 자리)

C1 — `EscapeState.Cannon`(지금 175~189행)에 고정 대포 번호:

```csharp
public struct Cannon
{
    public int Id;
    public int Owner;        // 탄 사람(쿠키 액터 번호 또는 AI 번호)
    public Vector3 Pos;
    public float Yaw;
    public double SummonedAt;
    public double BoardAt;   // 0 = 아직 안 탐
    public float AimYaw;
    public Vector3 Dest;
    public float Flight;
    public float Ceiling;
    public sbyte FixedId;    // §89.24 −1 = 콜라 대포 아이템, 0~5 = 하늘 섬에 놓인 대포(SkyCannonPoint 번호) — 모델을 새로 만들지 않고 씬의 대포를 움직인다
    public bool Boarded => BoardAt > 0;
}
```

C2 — 요청과 방장 처리(`EscapeNet.cs` 35행 뒤, `EscapeAuthority.cs` 481행 `switch`):

```csharp
// EscapeNet.cs
SkyCannonBoard = 29, // A = 하늘 대포 번호(0~5), B = 탈 AI 번호(0 = 보낸 쿠키) — 섬 → 다른 섬으로 발사(§89.24)

// EscapeAuthority.cs
case EscapeOp.SkyCannonBoard: changed = SkyCannonBoard(r.Sender, r.A, r.B); break;

private bool SkyCannonBoard(int actor, int fixedId, int decoyId)
{
    SkyCannonPoint p = manager.SkyCannon(fixedId);
    if (p == null) return false;
    int rider = decoyId != 0 ? decoyId : actor;
    if (decoyId != 0 ? !PhotonNetwork.IsMasterClient || actor != PhotonNetwork.LocalPlayer.ActorNumber : !IsActiveEscaper(actor) || RoomState.IsMonster(actor)) return false;
    double now = PhotonNetwork.Time;
    foreach (EscapeState.Cannon c in State.Cannons)
        if (c.FixedId == fixedId && now < c.BoardAt + ColaCannonRules.LandAt(c.Flight)) return false;   // 한 번에 한 명
    Vector3 steps = ColaCannonRules.StepsPoint(p.transform.position, p.Yaw);
    if (decoyId == 0 && !IsNear(actor, steps, ColaCannonRules.BoardReach + 1f)) return false;
    Vector3 mouth = ColaCannonRules.Mouth(p.transform.position, p.Yaw, ColaCannonRules.FirePitch);
    float flight = ColaCannonRules.FlightSeconds(Flat(p.Landing.position - mouth));
    State.Cannons.Add(new EscapeState.Cannon
    {
        Id = State.NextId++, Owner = rider, Pos = p.transform.position, Yaw = p.Yaw, SummonedAt = now, BoardAt = now,
        AimYaw = p.Yaw, Dest = p.Landing.position, Flight = flight, Ceiling = ColaCannonRules.NoCeiling, FixedId = (sbyte)fixedId,
    });
    if (decoyId == 0) moveExemptUntil[actor] = Time.realtimeSinceStartup + ColaCannonRules.LandAt(flight) + 3f;
    return true;
}
```

(지금 `CannonBoard`의 착지 찾기 `TryCannonLanding`은 "보는 방향 맵 끝"이라 하늘 대포에는 쓰지 않는다 — 착지 자리를 맵 빌더가 정한다.)

C3 — 화면: `ColaCannonPresenter.Sync`(지금 `Instantiate(prefab, …)`)에서 고정 대포는 만들지 않고 씬 대포에 붙인다:

```csharp
foreach (EscapeState.Cannon c in s.Cannons)
{
    if (c.FixedId >= 0) { SkyCannonView sky = manager.SkyCannon(c.FixedId)?.View; if (sky != null) sky.Apply(c); continue; }   // §89.24
    if (views.TryGetValue(c.Id, out ColaCannonView view) && view != null) { view.Apply(c); continue; }
    ...
}
```

C4 — AI 비행 경로(`DecoyRoute.cs`):

```csharp
public enum DecoyGait : byte { Idle = 0, Walk = 1, Run = 2, Hide = 3, Repair = 4, Dance = 5,
    Fly = 6,   // §89.24 하늘 대포: Points = {입구, 착지}, HoldUntil = 비행 초 — 포물선은 ColaCannonRules.FlightPoint
}

public static Pose Sample(DecoyRoute r, double now, float fallbackYaw = 0f)
{
    if (r.Gait == DecoyGait.Fly && r.Points != null && r.Points.Length == 2)
    {
        float t = (float)(now - r.StartAt);
        Vector3 a = r.Points[0], b = r.Points[1];
        return new Pose { Position = ColaCannonRules.FlightPoint(a, b, t, r.HoldUntil), Yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg, Moving = true };
    }
    ...   // 지금 그대로
}
```

C4 — `DecoyBrain`(지금 `Begin`·`PickMapPoint`·`TryRoute` 둘레):

```csharp
// 목표가 다른 하늘 섬이면: 걸어서 경사로 2개(내려갔다 올라감)보다 대포가 가까울 때 대포를 쓴다
private bool TryCannonHop(Agent a, Vector3 pos, Vector3 target, double now)
{
    int from = manager.IslandOf(pos), to = manager.IslandOf(target);
    if (from < 0 || to < 0 || from == to) return false;              // 1층(−1)이나 같은 섬이면 걷기
    SkyCannonPoint c = manager.SkyCannonFor(from, to);
    if (c == null || !TryRoute(a, pos, ColaCannonRules.StepsPoint(c.transform.position, c.Yaw), DecoyGait.Walk, now, 0f, c.Yaw)) return false;
    a.PendingCannon = c.Id;                                           // 경로 끝(HoldUntil)에서 SkyCannonBoard(c.Id, a.Id)를 보내고
    a.PendingAfter = target;                                          // 비행 경로(Fly)를 쓴 뒤 착지점에서 target으로 이어 간다
    return true;
}
```

M1 — 다리 없애기(`Build()` 131행 근처, `BuildRamps`):

```csharp
BuildRamps(ground);
// BuildBridge(ground);                                  // §89.24 다리 모두 없앰(N 발판·6 m 계단·하늘 다리)
BuildSkyCannons(ground);                                 // §89.24 섬마다 대포 2개 + 착지 자리
...
private static void BuildSkyCannons(Transform ground)
{
    Transform group = Group(ground, "SkyCannons");
    int id = 0;
    for (int s = 0; s < Slots.Length; s++)
        for (int t = 0; t < Slots.Length; t++)
        {
            if (t == s) continue;
            Vector3 cs = Flat(Slots[s].pos), ct = Flat(Slots[t].pos), d = (ct - cs).normalized, side = Vector3.Cross(Vector3.up, d) * 7f;
            Vector3 at = cs + d * (SkyR - 12f) + side + Vector3.up * SkyTop;
            Vector3 land = ct - d * (SkyR - 18f) + side + Vector3.up * SkyTop;
            GameObject gun = Put("HOB_SkyCannon", group, at, Quaternion.LookRotation(d));
            var point = gun.AddComponent<SkyCannonPoint>();
            point.EditorSet(id++, s, t, Empty(group, $"SkyLanding_{s}{t}", land, Quaternion.LookRotation(-d)));
        }
}
```

(번호는 콜라 대포 설치와 같이 `State.NextId++`(1225행). 대포·착지 자리는 서브 맵 묶음이 아니라 슬롯(땅)에 붙인다 — 섬 내용은 판마다 옮겨지지만 섬 자리·방향은 그대로라 대포가 가리키는 섬도 그대로다. 안내 문구의 목표 이름은 `MapLayoutRandomizer.Current`로 그 판에 그 슬롯에 온 섬 이름을 쓴다.)

B1 — 건물 크기(`bk/cfgk.py`):

```python
# f = max(1, 2.7 / (zt - zb))          # §89.22: 쿠키 키(2.27 m)에 맞춰 문 2.7 m
f = 7.0 / (zt - zb)                    # §89.24 B안: 술래 키 6.47 m + 여유 → 문 7 m(2.59배)
```

(텍스처는 늘이지 않는다 — s1에서 키운 모델로 UV를 다시 펼치고 4096으로 다시 굽는다. 방·통로는 §89.22와 같이 외관에서 0.4 m 안쪽이라 겹친 면이 없다.)

#### 4. 질문

- Q1 대포는 쿠키·AI만 쓰나요, 술래도 쓰나요? (거대 괴물은 경사로로만 — 대포 안에 안 들어감)
- Q2 대포 쿨다운: 한 대에 한 명씩, 착지 뒤 2초면 다음 사람이 탈 수 있게 할까요?
- Q3 이 배치(큰 섬 r 85 · 서브 섬 r 68 · 섬 중심 r 177 · 대포 비행 약 201 m/6초)로 진행할까요?

### 89.25 §89.24 확정 — 하늘 대포는 쿠키·AI만·한 대 한 명·착지 2초 뒤·배치 v3 그대로, Heaven Of Bakery에서 콜라 대포 아이템 뺌(계획, 2026-11-19)

§89.24 질문 답(사용자):
- Q1 대포는 쿠키와 AI만. 술래는 나중에 텔레포트 스킬을 따로 만든다.
- Q2 대포 한 대에 한 명, 착지 2초 뒤 다음 사람.
- Q3 배치도 v3 그대로(큰 섬 r 85·서브 섬 r 68·섬 중심 r 177·대포 비행 약 201 m/6초).
- 추가: 하늘 대포가 생기면 콜라 대포는 필요 없으므로 **이 맵에 한해** 콜라 대포를 없앤다(다른 맵은 그대로).

#### 0. 지금 코드 — 콜라 대포가 맵에 들어오는 길(읽은 소스)

| 길 | 소스 | 지금 값 |
|---|---|---|
| 일반 상자의 쿠키 아이템 | `EscapeAuthority.cs` 132~137행 `while (normalItems.Count < normalChests) { ItemSO extra = PickWeighted(catalog.CookieItems, catalog.CookieItemWeights); … }` | `EscapeCatalog.cookieItems` = Skates 5 · Pumpkin 3 · Recorder 5 · Flashbang 3 · BoxingGlove 4 · **ColaCannon 3**(23 중 3, 약 13%) — 맵 구분 없음 |
| 설치(아이템 사용) | `ToolUser.cs` 275행 `case ToolKind.ColaCannon:` → `EscapeAuthority.cs` 1222~1225행 `State.Cannons.Add(…)`, 검사 `CanSummonCannon`(1035행) | 맵 구분 없음 |
| 개발용 시작 아이템 | `OfflineModeBootstrap.cs` 29행 `startItems = { "ColaCannon", "Pumpkin", "Flashbang", "BoxingGlove" }` → `DevGive`(990행) | 오프라인 시험 판에서 1칸에 콜라 대포 |
| 그리기 | `ColaCannonPresenter.Sync` — `State.Cannons`에 생긴 것을 `Resources/Escape/ColaCannon`으로 만든다 | §89.24 C3에서 `FixedId >= 0`(하늘 대포)은 만들지 않고 씬 대포에 붙인다 |

맵별 값은 이미 레시피(`EscapeRecipeSO`, 맵마다 `Recipe_<맵>`, `catalog.RecipeFor(mapName)`)에 둔다 — 콜라 대포 빼기도 레시피에 둔다(카탈로그는 모든 맵 공용이라 거기서 지우면 다른 맵에서도 사라진다).

#### 1. 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| X1 | `EscapeRecipeSO`에 `excludedItems`(ItemSO[]) — 이 맵에서 상자·시작 아이템으로 나오지 않는 아이템. `Recipe_HeavenOfBakery`에 ColaCannon 넣음(`EscapeAssetsBuilder`가 레시피를 다시 만들 때도 유지) | ✅ 2026-11-19 |
| X2 | 상자 채우기: `PickWeighted`에 제외 목록을 넘겨 콜라 대포 몫(3)을 빼고 나머지 비율(5:3:5:3:4)로 고름 | ✅ 2026-11-19 |
| X3 | 설치 거절(방어): `CanSummonCannon`이 이 맵(`recipe.Excludes`)이면 false — 다른 경로(개발 주기·옛 상태)로 들어와도 설치되지 않게. `ToolUser`는 설치 자리를 못 찾았을 때와 같은 거절 알림을 띄운다(문구는 구현 때 지금 쓰는 것 확인) | ✅ 2026-11-19 |
| X4 | 개발용: `OfflineModeBootstrap`의 시작 아이템 중 제외 아이템은 건너뜀(Heaven Of Bakery 오프라인 시험 판에서 콜라 대포가 손에 들리지 않게) — 다른 맵은 그대로 | ✅ 2026-11-19 |
| S1 | 하늘 대포 탈 사람: 쿠키(`IsActiveEscaper && !IsMonster`)·AI만 — `SkyCannonBoard`에서 술래·스파이 술래 모습 거절, 술래 화면에는 E 안내를 띄우지 않음(`SkyCannonView.CanInteract`) | ✅ 2026-11-19 |
| S2 | 한 대 한 명·쿨다운: 같은 `FixedId`가 비행 중이거나 착지 뒤 2초(`SkyCannonRules.Cooldown = 2f`) 안이면 거절. AI는 쓰기 전에 대포가 비었는지 보고, 차 있으면 기다리거나 경사로로 감 | ✅ 2026-11-19 |
| T | EditMode `Request1125Tests`: Heaven Of Bakery 레시피로 상자 1000개를 채워도 ColaCannon 0개·다른 쿠키 아이템 비율 유지, 다른 맵 레시피는 ColaCannon이 나옴, `CanSummonCannon` 이 맵에서 거절, 하늘 대포 술래 거절·쿨다운 2초. Play Mode: HOB 오프라인 판 시작 아이템에 콜라 대포 없음, 상자에서 안 나옴, 쿠키·AI가 하늘 대포로 섬을 옮김 | ✅ 2026-11-19 |
| DOC | 이 절·§89.24 완료 표시·README | ✅ 2026-11-19 |

(§89.24의 A0~N1 단계는 그대로 하고, C5는 "쿠키·AI만"으로 확정한다.)

#### 2. 코드 스니펫(실제 소스 기준 바꿀 자리)

X1 — `EscapeRecipeSO.cs`(지금 `repairKitCount` 다음):

```csharp
[Header("Request1009Plan.md §89.25 — 이 맵에서 빼는 아이템")]
[Tooltip("이 맵의 상자·시작 아이템에서 나오지 않고, 써도 설치되지 않는 아이템(예: Heaven Of Bakery의 콜라 대포 — 섬 사이 하늘 대포가 대신한다).")]
[SerializeField] private ItemSO[] excludedItems = new ItemSO[0];
public bool Excludes(ItemSO item) => item != null && System.Array.IndexOf(excludedItems, item) >= 0;
public bool Excludes(string itemId)
{
    foreach (ItemSO it in excludedItems) if (it != null && it.ItemId == itemId) return true;
    return false;
}
```

X2 — `EscapeAuthority.cs` 134행과 209행:

```csharp
// ItemSO extra = PickWeighted(catalog.CookieItems, catalog.CookieItemWeights);
ItemSO extra = PickWeighted(catalog.CookieItems, catalog.CookieItemWeights, recipe);   // §89.25 이 맵에서 뺀 아이템(Heaven Of Bakery의 콜라 대포)은 고르지 않는다

private ItemSO PickWeighted(IReadOnlyList<ItemSO> items, IReadOnlyList<int> weights, EscapeRecipeSO except = null)
{
    if (items == null || items.Count == 0) return null;
    int total = 0;
    for (int i = 0; i < items.Count; i++) if (except == null || !except.Excludes(items[i])) total += WeightAt(weights, i);
    if (total <= 0) return null;                                                  // 예전: 무게가 없으면 아무거나 — 빼야 할 것까지 나올 수 있었다
    int roll = rng.Next(total);
    for (int i = 0; i < items.Count; i++)
    {
        if (except != null && except.Excludes(items[i])) continue;
        roll -= WeightAt(weights, i);
        if (roll < 0) return items[i];
    }
    return null;
}
```

(`total <= 0`일 때 예전처럼 `items[rng.Next(items.Count)]`를 돌려주면 빼야 할 아이템이 나올 수 있어 `null`로 바꾼다 — 호출하는 쪽(137행)은 이미 `if (extra == null) break;`.)

X3 — `EscapeAuthority.cs` 1035행:

```csharp
private bool CanSummonCannon(int actor, Vector3 pos)
{
    if (!IsActiveEscaper(actor) || RoomState.IsMonster(actor)) return false;
    if (recipe != null && recipe.Excludes(catalog.Find("ColaCannon"))) return false;   // §89.25 Heaven Of Bakery: 하늘 대포가 대신한다
    foreach (EscapeState.Cannon c in State.Cannons) if (c.Owner == actor && c.FixedId < 0) return false;   // §89.24 하늘 대포 탑승은 세지 않는다
    return IsNear(actor, pos, ColaCannonRules.SummonReach) && manager.IsValidTeleport(pos);
}
```

X4 — `OfflineModeBootstrap.cs` 164~165행:

```csharp
EscapeRecipeSO recipe = EscapeCatalogSO.Current != null ? EscapeCatalogSO.Current.RecipeFor(gameObject.scene.name) : null;   // 맵 씬 이름 = 레시피 mapName
for (int slot = 0; slot < slotItems.Length && slot < startItems.Length; slot++)
{
    if (string.IsNullOrEmpty(startItems[slot]) || (recipe != null && recipe.Excludes(startItems[slot]))) continue;   // §89.25 이 맵에서 뺀 아이템은 주지 않는다
    if (auth.DevGive(actor, startItems[slot], slot)) slotItems[slot] = startItems[slot];
}
```

S1·S2 — 하늘 대포 규칙(§89.24 `SkyCannonBoard`에 더함):

```csharp
public static class SkyCannonRules
{
    public const float Cooldown = 2f;   // §89.25 착지 뒤 다음 사람이 탈 수 있을 때까지
    // 같은 대포가 비행 중이거나 착지 뒤 Cooldown 안이면 바쁨
    public static bool Busy(EscapeState s, int fixedId, double now)
    {
        foreach (EscapeState.Cannon c in s.Cannons)
            if (c.FixedId == fixedId && now < c.BoardAt + ColaCannonRules.LandAt(c.Flight) + Cooldown) return true;
        return false;
    }
}

// SkyCannonBoard: 쿠키·AI만(술래 거절 — 술래는 나중에 텔레포트 스킬, §89.25 Q1)
if (decoyId == 0 && (!IsActiveEscaper(actor) || RoomState.IsMonster(actor))) return false;
if (SkyCannonRules.Busy(State, fixedId, now)) return false;
```

(방장이 목록을 지우는 곳 — `EscapeAuthority.cs` 334행 `bool done = c.Boarded ? now >= c.BoardAt + LandAt + LandGrace …` — 하늘 대포는 `LandGrace`(0.8초) 대신 `Cooldown`(2초)까지 남겨 둬야 `Busy`가 맞다: `float keep = c.FixedId >= 0 ? SkyCannonRules.Cooldown : ColaCannonRules.LandGrace;`)

#### 3. 영향·확인할 것

- 상자 쿠키 아이템이 6종 → 5종(이 맵): 일반 상자 수(쿠키 × 8)는 그대로라 나머지 아이템이 조금씩 더 나온다(스케이트 5/20 = 25% 등).
- `ColaCannonPresenter`·`ColaCannonView`·콜라 대포 모델은 지우지 않는다 — 다른 맵에서 쓰고, 하늘 대포가 화면 코드(해치·회전대·포신·비행)를 같이 쓴다.
- 아이템 설명 화면·튜토리얼에 콜라 대포가 맵별로 나오는 곳이 있으면(로비 아이템 목록) 이 맵에서는 하늘 대포 안내로 바꿀지 — 이번 계획에는 넣지 않고 확인만 한다.

#### 89.25 추가 결정(2026-11-19, 구현 전 질문 답)

| 항목 | 결정 |
|---|---|
| 섬 크기 | 1층(큰 섬) 반지름 85 m · 하늘 섬 3개 모두 68 m(높이 24 m) · 섬 중심 r 177 |
| 거대 괴물 | 1층만 — 경사로·하늘 섬은 거대 괴물 길(NavMesh)에서 뺀다(굽는 층 추가 안 함, 경사로 입구에 못 걷는 상자) |
| 나선 경사로 폭 | 9 m(술래 몸 겉 폭 약 7 m) |
| 하늘 섬 장식 | 건물 둘레(약 30 m 안)만 지금 밀도로, 바깥은 바닥 타일만 |
| 1층 빈 땅 | 숨을 곳 장식(나무·꽃밭·수레·큰 과일 등)으로 촘촘히 |
| 자리 배분 | 탈출구 4곳은 1층 가장자리, 상자·로켓·무지개 상자 자리는 1층과 섬 3곳에 고르게, 쿠키 시작은 1층 |
| 대포 모델 | 임시 대포 `HOB_SkyCannon`으로 끝까지 구현·시험(부품 이름 Turret/Barrel/Hatch) — 사용자 FBX가 오면 교체 |
| 일반 건물 3채 | 지금 크기로 보관(프리팹·조각 모델 유지, 맵에는 안 놓음) |
| 아이템(상자 내용) | 나중에 따로 고침(이번 범위 아님) |
| 진행 | 단계마다 Unity 사진으로 확인받고 다음 단계 |

#### 4. 구현 결과(2026-11-19)

- 하늘 섬 고도 24 → 48 m(사용자: "지금 고도의 2배"), 섬 중심 r 192, 맵 반경 270. 나선 경사로 `HOB_SwitchRamp_Wide_48m`(한 줄 36.4 m, 길 145 m) — 반환점 두 곳은 평평하게(오르는 반환점은 안쪽 가장자리가 약 60°라 걷지 못했다), 곧은 세 줄만 약 23°로 오른다.
- 상태 v12: `EscapeState.Cannon.Sky`(0 = 콜라 대포, n = 하늘 대포 n−1). 요청 `EscapeOp.SkyCannonBoard = 29`. 방장 `SkyCannonBoard`(쿠키만, 술래 거절, 이미 탄 중 거절, 계단 앞 4.3 m), `DecoySkyCannonBoard`(AI, Owner = −AI 번호). 기록은 착지 + 2초(`SkyCannonRules.Cooldown`)까지 남아 `Busy`가 그 대포를 막는다.
- 화면: 씬에 박힌 대포마다 `SkyCannonView`(맵 빌더가 붙임) — 해치·포신(쉬는 20° → 발사 40°)·거품·착지 연기, 탄 쿠키 화면만 몸을 옮김, E 안내 "대포 타기 → (섬 이름)"(판마다 바뀌는 섬 내용을 따라감). `ColaCannonPresenter`는 하늘 대포 기록을 건너뛴다.
- AI: `DecoyGait.Fly = 6`(계단 앞 → 병 안(숨김) → 포물선 → 착지, 모든 화면 같은 시각), `DecoyBrain`이 하늘 섬에서 행동을 마칠 때 30% 확률로 같은 섬의 빈 대포 계단으로 걸어가 탄다(바쁘면 8초까지 기다림). 비행 중에는 도망·맞기·잡기 없음. `NetJumpProbe`는 대포 비행을 순간이동으로 세지 않는다.
- 콜라 대포: `Recipe_HeavenOfBakery.excludedItems = [ColaCannon]` — 상자(`PickWeighted` 제외), 개발용 시작·주기 아이템(`DevGive`), 설치(`CanSummonCannon`) 모두 막음. 다른 맵 레시피는 그대로.
- 거대 괴물: `MapNavMeshRules.GiantSources`가 `Ramps` 아래를 못 걷는 곳으로 — 1층만.
- 시험: EditMode `Request1124Tests` 7개 + 관련 묶음(DecoyAi·Escape·Request1123) 72개 통과. 전체 512개 중 실패 1개는 이번 작업과 무관(`Request1107Tests` 거대 괴물 등장 확률이 설정 에셋에서 1.0 — 30% 기대).
- Play Mode(오프라인 판): 쿠키가 대포 0(SW → N)에 E → 병 안(몸 숨김·잡기 보호) → 6.6초 비행 → 착지 자리, 착지 + 2초 동안 AI 탑승 거절, 그 뒤 비어 있음. AI가 75초 동안 대포 6대를 모두 써서 섬을 옮김(숨김·비행·착지 뒤 걷기). 상자·손에 콜라 대포 없음. 콘솔 오류 없음(시험용 순간이동 NetGuard 경고만).

#### 5. 건물 B안 결과(2026-11-19)

- Blender: `bk/cfgk.py`의 `BSCALE`(7.0/2.7 = 2.593)로 잼·아몬드·초코·밀 공장 4채를 키움 — 외관·방·문 통로는 배율대로, 쿠키 크기 소품은 그대로 두고 넓어진 방에 더 놓음, 다락 바닥 3 m. 텍스처·UV는 새로 구워 늘어나지 않음. 조각 모델·4방향 무너짐도 다시 만듦. 일반 3채는 A안 크기로 보관.
- Unity: FBX·json·조각 모델 교체, `HobBakeryBuildings`가 `bscale`로 조명 범위·세기를 맞춤. 맵 빌더는 건물마다 모델 크기에서 `BuildingRect`를 다시 재서(소품·조명 제외, 메시 로컬 경계) 장식·상자 자리가 건물과 겹치지 않게 하고, 섬 장식 자리 반경을 `SubGroundR`(52 m)로 넓힘. 다시 만든 맵: 자리 58·상자 40·로켓 6·무지개 8·섬 장식 415, AI·거대 괴물 NavMesh 다시 굽고 저장.
- 문 통과(술래): 문 높이 7.0 m, 폭 잼 6.3·아몬드 6.6·초코 5.7·밀 6.3 m. 술래 겉모습 크기(반지름 1 m·키 6.47 m)와 실제 충돌체(0.31 m·1.1 m) 모두 4채 문을 막힘 없이 지나감. 소켓 위 천장 잼 17.9·아몬드 13.0·초코 15.6·밀 10.9 m.
- 사진: `sfx_preview/bk2/mB_sheet.jpg`(맵 전체·잼·초코·남서·남동).

## 90. 플레이 피드백 9건 — 섬 밑면·술래 순간이동/바주카포·사탕 숲 재료·패러글라이더·껌 트랩·과일 장식·상자 규칙·비행 동작(2026-11-19 계획)

요청(사용자 원문 요약):
1. 아몬드·초콜릿·밀 하늘 섬 밑에 텍스처가 없다 → 각 섬 바닥(초콜릿은 초콜릿 퐁듀 색)에 맞는 텍스처.
2. 술래 기술: 재료 건물로 순간이동(쓸 때 건물을 고름). 도착하면 재료방 안 문이 "드르륵" 2초 울린 뒤 열리고 술래가 나온다(방 안 생존자에게 들림) → 건물마다 술래 도착 자리.
3. 술래 기술: 바주카포(쿨타임 10초) — 재료 건물은 못 부수고 다른 건물은 한 방. AI·사람도 잡힘(범위는 의논). 뒤로 불꽃을 뿜으며 날아가고 닿으면 파편과 함께 터짐. 참고: `NewItem/술래의 바주카포 애니메이션 및 바주카포 모델링 예시.png`, `NewItem/술래 바주카포.zip`.
4. 사탕 숲: 덤불(이끼)에 재료가 떨어지면 너무 찾기 어렵다.
5. Heaven Of Bakery: 콜라 대포를 뺐으니 패러글라이더로 1층에 내려간다(높이 날 수 있어야 함). 이 맵만, 하늘 섬 세 곳에서 패러글라이더 없이 떨어지면 바로 죽는다. 참고: `NewItem/패러글라이더 예시 및 애니메이션.png`.
6. 권투 글러브 폐기 → 껌 트랩: 수류탄처럼 던지되 튀지 않고 닿은 자리에 바로 깔림. 밟은 술래 3.5초 이동속도 50% 감소(마녀 제외), 끈끈이는 3.5초 동안 서서히 사라짐. 참고: `NewItem/껌 트랩*.png`, `NewItem/끈끈이 수류탄.zip`.
7. 중간중간 나무는 바나나 나무, 양쪽에 비닐하우스 — 수박(건물 크기)·포도(수박의 1/2)·사과(1/2.5)·딸기(1/3).
8. 상자 아이템 규칙 변경(연 순간 게임 상태를 보고 정함, 스파이 상자 = 로켓 부품 2 + 수리 도구 1, 리셋 규칙).
9. 콜라 대포·하늘 대포로 날아가는 동안 점프 동작.

### 90.1 조사 결과(실제 코드·씬 기준)

| 번호 | 지금 | 원인·근거 |
|---|---|---|
| 1 | 하늘 섬 몸체 `Plateau_N/SE/SW/Model`(메시 `HOB_Plateau_Sky68`, 부분 메시 9개)이 `HOBHQ_RockDark·Grass·Rock·Moss·Foliage·Frosting·Seed·Glaze·Sprinkle1` — **Standard 셰이더·텍스처 없음** → 밑에서 보면 회백색 단색(사진 `sfx_preview/p90/under_sheet.jpg`). 윗면 바닥(`SubGround`)은 `M_HQ_ChocoFondue`·`M_HQ_Cream`·`M_HQ_Soil`(셰이더 `TagOfChaos/HOB_TriPBR`)이라 정상. 1층 큰 섬 `HOB_Island_Main85`도 같은 `HOBHQ_*`(7개) | FBX 가져올 때 생긴 기본 재질을 `M_HQ_*`로 바꾸지 않음. 서브 맵(`SubMap_Almond/Chocolate/Flour`)은 판마다 `MapLayoutRandomizer.Apply`가 세 자리(`SubSlot_N/SE/SW`)에 섞어 놓으므로, 섬 몸체 재질도 **그 자리에 온 서브 맵을 따라** 바뀌어야 한다 |
| 2 | 술래 기술은 돌진(Shift, `MonsterController`)·사이렌 함정(`KeyAction.MonsterSkill`)·수색 폭탄(R, `EscapeOp.Throw`의 `A < 0`). 순간이동은 `MonsterElevator`(본인 화면만 옮김, 방장 판정 없음)뿐. 재료 건물 = 맵마다 `QuadrantBuilding` 4채(`Building_Q1~Q4`) | 술래 도착 자리·문 연출·건물 고르기 화면이 없다 |
| 3 | 부서짐은 `DestructionNet.Hit/Break(id)`(방장만, Room Prop). Heaven Of Bakery 부서지는 물체 = 건물 4(전부 재료 건물 `QuadrantBuilding`)·텐트 3·소품 379. 거대 괴물 사람 판정은 `GiantBrain.Judge`(`HitCount 2` + `DeathCause.Giant`) | 투사체는 `ProjectileSystem`(방장 판정·모든 화면 같은 계산)을 그대로 쓸 수 있다. 재료 건물 제외는 `DestructibleUnit.Root`에 `QuadrantBuilding`이 있는지로 가른다 |
| 4 | 사탕 숲 바닥 전체(514장, 약 9만 m²)가 `CF_Tile_Moss`(높이 −0.8~1.2 m, 덩어리 대부분 0~0.4 m, 재질 `CF_GreenFloor`)로 덮임. 바닥 아이템은 `GroundItemView`가 바닥 + 0.25 m에 0.3~0.6 m 모델을 그린다 | 아이템이 이끼 덩어리 속에 묻히고, 초록 재료는 이끼 색과 같다. 표시(빛·윤곽)도 없다 |
| 5 | 낙하 처리는 `FallGuard`·`VoidKillZone` = 스폰으로 되돌림(죽지 않음). 날기는 `HatFlight`(헬리콥터 모자, 맵 밖 탈출). 사망은 방장이 `HitCount 2` + `DeathCause`를 씀(`GrabKillAuthority`·`GiantBrain`) | 패러글라이더 아이템·낙하 사망 판정이 없다. `EscapeRecipeSO.excludedItems`(§89.25)는 "이 맵에서 뺌"만 있고 "이 맵에만"은 없다 |
| 6 | 권투 글러브 = `ToolKind.BoxingGlove = 11`, `GloveCombo`, `HeldItemPresenter.isGlove`, `ToolHitReceiver`·`ToolUser`·`EscapeAuthority`(1322·1450행)·`OfflineModeBootstrap.startItems`. 던지기 = `ProjectileConfigSO`(`burstOnImpact`·`bounciness`) | 껌 트랩은 `burstOnImpact`로 첫 닿음에서 멈추고, 그 자리에 함정 기록을 남기면 된다(사이렌 함정 `State.Bombs`와 같은 방식) |
| 7 | 맵이 적혀 있지 않음 — Heaven Of Bakery 1층(§89.25 "1층 빈 땅 숨을 곳 장식 촘촘히")으로 본다(질문 Q7) | 과일·바나나 나무·비닐하우스 모델 없음 |
| 8 | `EscapeAuthority.Initialize`가 **판 시작 때** 모든 상자에 아이템을 미리 넣는다(일반 = 활성 건물 재료 ×2 + 수리키트 + 쿠키 아이템, 스파이 = 수리키트·해체 도구·무작위 3 + 상자에 없는 로켓 재료). `OpenChest`는 미리 넣은 것을 꺼낸다. 로켓에 넣은 재료는 `RespawnInEmptyChest`로 다시 생김. 안전장치 `RestoreMissingMaterials` | "연 순간 정하기"로 바꾸려면 상자에 미리 넣지 않고 `OpenChest`에서 고른다 |
| 9 | 콜라 대포·하늘 대포 비행 중 쿠키는 `IsMovementLocked`(탑승)라 마지막 동작(대개 Idle·걷기)이 굳은 채 날아간다. AI는 `DecoyView.Follow`가 Fly 경로에서 위치만 바꾸고 동작은 Idle | 비행 구간에 `PlayerAnimationDriver.ReplayJump()`/`ChangeState(Jump)`를 걸면 된다(점프 클립은 공중에서 정점 자세를 유지) |

받은 모델(클라우드 Blender에서 확인):
- 바주카포 `Meshy_AI_Skull_Blaster`: 1.90 × 0.46 × 0.65 m, 면 49,012, 텍스처 4장(색·금속·노멀·거칠기). → 면 8천 개 정도로 줄이고 색 텍스처 2048로 다시 굽기.
- 껌 수류탄 `Meshy_AI_Purple_Slime_Bomb`: 1.72 × 1.72 × 1.90 m, **면 492,772** → 손에 드는 크기(지름 0.22 m)·면 3천 개로 줄이고 다시 굽기. 바닥에 깔린 끈끈이는 따로 만든다(아래 M2).

### 90.2 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| U1 | 섬 몸체 재질: 테마별 `HOB_TriPBR` 재질 3벌 — 초콜릿(초콜릿 퐁듀 흐름 텍스처·짙은 초코 바위·흘러내린 초코), 아몬드(크림·구운 아몬드 바위), 밀(흙·밀짚 바위). 부분 메시 9칸(`RockDark…Sprinkle1`)에 대응표. 1층 큰 섬 `HOB_Island_Main85`도 기본 바위/잔디 재질로 바꿈. 경사로·기둥(지금 흰 단색)은 Q1 답에 따라 | ✅ |
| U2 | `SubMapTheme`(새 컴포넌트, `SubMap_*`에 붙음): 섬 몸체 재질 배열. `MapLayoutRandomizer.Apply`가 서브 맵을 자리에 옮길 때 그 자리의 `Plateau_<slot>/Model`에 재질을 넣는다(모든 화면 같은 배치) | ✅ |
| T2 | 술래 순간이동 기술 — 아래 90.3 | ✅ |
| B3 | 술래 바주카포 기술 — 아래 90.4 | ✅ |
| F4 | 사탕 숲 바닥 아이템 보이기 — 아래 90.5 | ✅ |
| P5 | 패러글라이더 + 하늘 섬 낙하 사망(Heaven Of Bakery 한정) — 아래 90.6 | ✅ |
| G6 | 권투 글러브 폐기 + 껌 트랩 — 아래 90.7 | ✅ |
| V7 | 바나나 나무·비닐하우스·과일 — 아래 90.8 | ✅ |
| C8 | 상자 아이템 규칙 — 아래 90.9 | ✅ |
| J9 | 대포 비행 = 점프 동작 — 아래 90.10 | ✅ |
| T | EditMode 시험(항목마다) + Play Mode 확인 + 콘솔 | ✅ |
| DOC | 이 절 완료 표시 | ✅ |

### 90.3 T2 술래 순간이동(재료 건물 고르기)

흐름(방장 판정 — 문 소리를 모두가 같은 시각에 듣게):
1. 술래가 기술 키(제안 **T**, Q2)를 누르면 건물 고르기 창: 이번 판 재료 건물(활성 4채 중) 목록 — 이름·수리됨 여부·거리. 숫자 1~4 또는 마우스로 고름, 다시 T/Esc = 닫기. 창이 떠 있는 동안 술래는 그대로 움직일 수 있다(창은 커서만 보임).
2. 고르면 `EscapeOp.MonsterWarp(A = 건물 번호)` → 방장 `MonsterWarp`: 술래인지·사냥 시간인지·쿨타임(제안 45초, Q2)·이미 순간이동 중인지 확인 → `State.Warps`에 `{Actor, Building, At}`(At = 지금 + 0.3초).
3. 모든 화면(`MonsterWarpPresenter`):
   - At: 출발 자리에 연기·사라짐 소리, 술래 몸 숨김.
   - At ~ At+2초: 그 건물 술래 문(`MonsterCloset_Qn`) 앞에서 "드르륵"(덜컹거리는 문 소리, 3D, 들리는 거리 = 방 크기 + 6 m, 2초) + 문이 덜컹덜컹 흔들림.
   - At+2초: 문이 열리고(0.5초) 술래가 문 안에서 한 걸음 나와 보임. 문은 3초 뒤 닫힘.
   - 본인 화면: At에 문 안쪽 자리로 옮기고(`TeleportTo`) 2.5초 이동 잠금(문이 열릴 때까지).
4. 방장: At+2.5초 지나면 `Warps`에서 지움. 술래 이동 검사(`TrackPositions`)는 쿠키만 보므로 따로 예외는 필요 없다.

술래 도착 자리:
- 건물마다 `MonsterCloset_Qn`(문 달린 벽장, 술래가 서는 자리 `Stand`·나오는 자리 `Exit`). 5개 맵 × 재료 건물 4채 = 20곳(Heaven Of Bakery 4곳 포함). 방 안 벽에 붙이고, 술래 키(6.47 m)가 들어가는 깊이 2.5 m·높이 7 m(HOB B안 건물은 문 7 m라 들어감. 다른 맵 재료 건물 실내 높이는 맵마다 재서 맞춤 — 낮은 건물은 벽장 대신 바닥 뚜껑(지하에서 올라옴)으로 바꾸는 안, Q2).
- 자리 확인 시험: 각 `Exit`가 NavMesh 위, `Stand` → `Exit` 캡슐(반지름 1 m·키 6.47 m) 막힘 없음.

코드 스니펫(실제 소스 기준):

```csharp
// EscapeNet.cs — EscapeOp 끝에 추가(번호 고정)
MonsterWarp = 30,    // §90 T2 A = 재료 건물 번호(0~3)

// EscapeState.cs — v13
public const byte FormatVersion = 13; // §90 술래 순간이동(Warps)·껌 트랩(Bombs.Kind)·상자 내용 지연(Chest.Filled)
public struct Warp { public int Actor; public byte Building; public double At; }
public readonly List<Warp> Warps = new List<Warp>();

// EscapeAuthority.Handle
case EscapeOp.MonsterWarp: changed = MonsterWarp(r.Sender, r.A); break;

private bool MonsterWarp(int actor, int building)
{
    if (!RoomState.IsMonster(actor) || building < 0 || building >= State.Buildings.Count) return false;
    if (!MonsterElevator.PhaseAllows(GamePhaseState.Current) || !State.Buildings[building].Active) return false;
    if (warpReadyAt.TryGetValue(actor, out float ready) && Time.time < ready - CooldownSlack) return false;
    foreach (EscapeState.Warp w in State.Warps) if (w.Actor == actor) return false;
    warpReadyAt[actor] = Time.time + MonsterWarpRules.Cooldown;
    State.Warps.Add(new EscapeState.Warp { Actor = actor, Building = (byte)building, At = PhotonNetwork.Time + MonsterWarpRules.Lead });
    return true;
}

// 새 파일 MonsterWarpRules.cs
public static class MonsterWarpRules
{
    public const float Lead = 0.3f;        // 요청 → 사라짐(모든 화면이 받을 여유)
    public const float RattleSeconds = 2f; // 문 덜컹 소리(사용자: 2초)
    public const float OpenSeconds = 0.5f;
    public const float Cooldown = 45f;     // Q2
    public static double DoneAt(EscapeState.Warp w) => w.At + RattleSeconds + OpenSeconds;
}
```

`SkillHud`: 술래 칸 3 → 5(돌진·사이렌·수색·순간이동·바주카포). 소리: 새 `SoundId.ClosetRattle`(나무 문 덜컹 2초, 합성) 1개.

### 90.4 B3 술래 바주카포

동작:
- 키(제안: **우클릭을 누르고 있으면 어깨에 메고 조준, 그 상태에서 좌클릭 발사**, Q3 — 좌클릭 단독은 이미 잡기 `MonsterGrab`). 쿨타임 10초.
- 발사: 로켓이 곧게(중력 거의 없음) 초속 45 m로 최대 90 m. 꼬리에 불꽃 + 연기 줄. 발사 순간 포구 불꽃·반동.
- 닿으면 폭발: 불꽃 구 + 연기 + 파편(닿은 물체 재질 색 조각 20~30개) + 소리 + 카메라 흔들림(가까운 사람).
- 판정(방장, 제안값 — Q3에서 의논):
  - 사람·AI: 폭발 중심 **3.5 m 안**은 잡힘(쿠키·스파이 = `HitCount 2`·`DeathCause.Bazooka`, AI = 잡힌 AI와 같이 사라짐). 3.5~6 m는 넘어짐(기절 1.5초)만. 벽 뒤(중심에서 몸까지 막힌 선)는 맞지 않음.
  - 건물: 맞은 물체가 재료 건물이 아닌 건물·텐트·소품이면 `DestructionNet.Break(id)`(한 방). 재료 건물은 그을음 자국만, 안 부서짐. 폭발 둘레 6 m 소품도 부서짐.
  - 무너진 건물 안 사람: 폭발 3.5 m 안이면 잡힘, 밖이면 살아서 드러남(거대 괴물 결정 3과 같게).
  - 술래 자신·다른 술래·마녀는 맞지 않음.
- Heaven Of Bakery는 재료 건물 말고 건물이 없어 소품·텐트만 부서진다(그대로 둠).

모델·동작(Blender):
- M1 바주카포: 받은 Meshy FBX를 면 8천으로 줄이고 2048 텍스처 굽기, 손잡이 기준 원점. 로켓(빨간 몸통·은색 머리·꼬리 날개 — 사진 오른쪽)은 새로 만듦(0.6 m).
- A1 술래 동작 2개: `Bazooka_Aim`(어깨에 메고 겨눔, 반복) · `Bazooka_Fire`(반동 0.4초). 술래 리그에 맞춰 만들고 사진 확인.

코드 스니펫:

```csharp
// ToolSO.cs ToolKind 끝에
Bazooka = 14,   // §90 B3 술래 바주카포: 곧게 나는 로켓, 닿으면 폭발(사람·AI 잡힘, 재료 건물 제외 한 방)
GumTrap = 15,   // §90 G6 껌 트랩

// EscapeNet.cs DeathCause
Bazooka = 4,    // §90 B3
Fall = 5,       // §90 P5 하늘 섬에서 떨어짐

// EscapeAuthority.Throw — 술래 투척(A < 0)에 바주카포 추가: A = -1 수색 폭탄, A = -2 바주카포
if (r.A < 0)
{
    def = r.A == -2 ? catalog.Bazooka : catalog.SearchBomb;
    if (def == null || !def.IsTool || !RoomState.IsMonster(r.Sender)) return RejectThrow(r, ThrowReject.NotAllowed);
    Dictionary<int, float> ready = r.A == -2 ? bazookaReadyAt : searchReadyAt;
    if (ready.TryGetValue(r.Sender, out float at) && Time.time < at - CooldownSlack) return RejectThrow(r, ThrowReject.Cooldown);
}
...
else if (r.A == -2) bazookaReadyAt[r.Sender] = Time.time + BazookaRules.Cooldown;
else searchReadyAt[r.Sender] = Time.time + SearchCooldown;

// 새 파일 BazookaRules.cs — 순수 계산(시험)
public static class BazookaRules
{
    public const float Cooldown = 10f;
    public const float KillRadius = 3.5f;   // Q3
    public const float StunRadius = 6f;
    public const float PropRadius = 6f;
    public static bool CanBreak(DestructibleUnit u) => u != null && !u.Broken && u.Root.GetComponentInChildren<QuadrantBuilding>(true) == null
                                                       && u.Root.GetComponentInParent<QuadrantBuilding>() == null;
}

// ProjectileConfigSO "Projectile_Bazooka": gravity 1, bounciness 0, burstOnImpact = true, maxLifeSeconds 2(90 m), radius 0.2, spinSpeed 0
// 방장이 끝낼 때(ProjectileSystem → ToolHit) 효과는 ToolHitReceiver.Apply가 처리 — 새 case ToolKind.Bazooka:
//   모든 화면: BazookaFx.Explode(point, normal, 맞은 물체 색)
//   방장: BazookaAuthority.Judge(point) — 사람·AI·물체 판정(위 규칙)
```

### 90.5 F4 사탕 숲 바닥 아이템 보이기

이끼를 낮추면 맵 분위기가 바뀌므로, 아이템 쪽을 보이게 한다(제안 — Q4에서 고름):
- (가) 바닥 아이템을 이끼 위로: `GroundItemView.Show`에서 그 자리 위로 이끼 덩어리(풀·이끼 표시가 붙은 렌더러)가 덮는지 재서 모델을 덮는 높이 + 0.2 m(최대 1.3 m)에 띄워 천천히 위아래로 흔들림.
- (나) 재료(건물·로켓 재료)만 바닥에 있을 때 쿠키 화면에 옅은 재료 색 빛기둥(높이 6 m, 15 m 안에서만) + 바닥 빛 고리.
- (다) 윤곽선: 쿠키 화면에서 12 m 안 바닥 아이템을 이끼 너머로도 흰 윤곽(깊이 무시 셰이더).
권장: (가) + (나). 모든 맵에 같은 규칙(사탕 숲에서 가장 효과가 큼).

```csharp
// GroundItemView.Show — 이끼·덤불 위로 띄우기(§90 F4)
model.transform.localPosition = Vector3.up * (0.25f + FoliageCover(position));

private static float FoliageCover(Vector3 p)
{
    // 위에서 아래로 쏴서 바닥보다 위에 맞는 첫 렌더러 경계(충돌체 없는 이끼라 렌더러 경계로 잰다 — 시작 때 한 번 모아 둔 GroundCover 목록)
    float top = GroundCover.TopAt(p);              // 없으면 p.y
    return Mathf.Clamp(top - p.y + 0.2f, 0f, 1.3f);
}
```

### 90.6 P5 패러글라이더 + 하늘 섬 낙하 사망(Heaven Of Bakery)

아이템:
- 새 쿠키 아이템 `Paraglider`(`ToolKind.Paraglider = 16`). **이 맵에서만 상자에 나옴** — `EscapeRecipeSO`에 `exclusiveItems`(이 맵에만 나오는 아이템) 추가, 다른 레시피는 자동으로 뺌. 콜라 대포가 차지하던 비율(3)을 그대로 받음(Q5).
- 쓰기: 아이템 칸에서 고르고 공중(또는 섬 가장자리에서 뛰어내리며) 사용 키 → 펼침(0.4초). 펴는 동안 `PlayerMoveState.Glide`(새 상태, 끝에 추가).
- 비행(본인 화면 물리, 위치는 캐릭터 동기화로 보임): 앞으로 초속 11 m, 내려가는 속도 초속 1.6 m(48 m 섬 → 1층까지 약 30초·330 m 활공), 마우스·A/D로 방향, W = 빠르게(앞 14 m/s, 하강 3 m/s), S = 천천히(앞 7 m/s, 하강 1.2 m/s). "고공 비행" = 높은 곳에서 오래 활공(오르지는 않음 — Q5에서 상승 기류 여부 확인).
- 땅에 닿거나 Space를 누르면 접힘. 1회용(접히면 없어짐) 또는 3회(Q5).
- 비행 중 술래가 잡을 수 있음(높이 6.5 m 아래일 때만), 상자 열기·줍기 불가(모자 비행과 같은 규칙).

낙하 사망(이 맵만):
- 하늘 섬 세 곳 윗면(높이 48 m)에서 떨어져 **높이 30 m 아래로 내려가면** 패러글라이더를 펴지 않은 쿠키·스파이는 죽음(`DeathCause.Fall`). 경사로 위는 섬 밖이 아니므로 경사로에서 떨어져도 같음(경사로 아래쪽 줄 높이 < 30 m에서 떨어진 것은 1층 착지로 살아남음 — 낮은 높이).
- 판정: 본인 화면이 `EscapeOp.FellFromSky`를 보내고, 방장이 위치 기록(`PositionHistory`)으로 "최근 3초 안에 섬 윗면(높이 ≥ 44 m)에 있었고 지금 30 m 아래·패러글라이더 아님"을 확인한 뒤 `HitCount 2`. 요청이 안 와도(조작) 방장이 0.2초마다 같은 조건으로 판정.
- 술래·AI: 술래는 죽지 않고 지금처럼 스폰으로(`FallGuard`), AI는 떨어지지 않는다(길 위만).
- 시각 효과: 땅에 부딪히면 쿠키 부서짐 연출(기존 `Broken`).

```csharp
// EscapeRecipeSO.cs — §89.25 excludedItems 옆에
[Tooltip("§90 P5 Items that appear ONLY on this map (other maps skip them).")]
[SerializeField] private ItemSO[] exclusiveItems = new ItemSO[0];
public bool OwnsExclusive(string id) { foreach (ItemSO i in exclusiveItems) if (i != null && i.ItemId == id) return true; return false; }

// EscapeAuthority.WeightOf — 다른 맵 전용 아이템은 무게 0
if (EscapeCatalogSO.Current.IsExclusiveElsewhere(items[i].ItemId, recipe)) return 0;

// 새 파일 SkyFallRules.cs
public static class SkyFallRules
{
    public const float IslandTop = 48f, WasOnIsland = 44f, DeathHeight = 30f, MemorySeconds = 3f;
    public static bool Dies(bool mapHasSkyFall, float recentMaxY, float y, bool gliding) =>
        mapHasSkyFall && !gliding && recentMaxY >= WasOnIsland && y < DeathHeight;
}
```

모델·동작(Blender) — 사진 `NewItem/패러글라이더 예시 및 애니메이션.png` 기준:
- M3 패러글라이더: 분홍·크림 줄무늬 캐노피(셀 11칸, 앞쪽 공기 구멍, 바느질 결이 보이는 부드러운 천·말랑한 점토 느낌), 줄 10가닥(밝은 회색), 고리·버클(짙은 갈색), 엉덩이 받침 안장 + 등 가방(짙은 가죽). 캐노피 폭 약 4.5 m(쿠키 키 1.1 m의 4배 — 사진 비율). 손에 들 때 모습 = 접힌 가방(0.35 m).
- A2 쿠키 동작 `Glide_Sit`: 안장에 앉아 두 손으로 줄을 잡음(반복, 몸이 살짝 흔들림) + 좌·우 기울기 2개(돌 때). 쿠키 4종 리그 공용.
- 품질: 텍스처 2048(색·노멀·거칠기) — 캐노피 칸마다 부풀어 오른 모양, 바느질 노멀. 사진처럼 나오는지 Blender 렌더 사진으로 먼저 확인받는다.

### 90.7 G6 권투 글러브 폐기 + 껌 트랩

폐기(주석 처리 — 지우지 않음): 상자 목록(`EscapeCatalogSO.cookieItems`)에서 뺌, `ToolKind.BoxingGlove = 11`은 번호를 비워 두고 주석, `GloveCombo`·`isGlove`·`ToolHitReceiver`/`ToolUser`/`EscapeAuthority`의 글러브 분기 주석, `OfflineModeBootstrap.startItems`의 "BoxingGlove" → "GumTrap". 글러브 모델·동작 파일은 남겨 둠.

껌 트랩:
- 던지기: 물풍선과 같은 손 동작·같은 조준(20°·중력 14.2, §64). `Projectile_GumTrap`: `burstOnImpact = true`, `bounciness = 0`.
- 깔림: 처음 닿은 자리에서 아래로 바닥을 찾아(벽에 맞으면 벽 아래 바닥) 지름 2.4 m 보라 끈끈이 웅덩이. 방장이 `State.Bombs`에 `Kind = Gum`으로 기록(사이렌 함정과 같은 목록, v13에 `Kind` 1바이트).
- 밟음: 술래(`MonsterController`)가 웅덩이 반지름 + 몸 반지름 안에 들어오면(방장 판정) → 술래 이동속도 50% 3.5초. 마녀는 대상 아님. 쿠키·AI는 영향 없음.
- 밟힌 뒤: 끈끈이가 술래 발에 늘어붙는 줄(사진 아래 줄) + 3.5초 동안 웅덩이가 줄어들며 사라짐. 한 번 밟히면 끝(1회용).
- 안 밟히면: 90초 뒤 사라짐(Q6).
- 아이템 횟수 2회(Q6), 쿨타임 2초.

```csharp
// EscapeState.Bomb — v13
public byte Kind;          // §90 G6 0 = 사이렌 함정, 1 = 껌 트랩
public double TriggeredAt; // 껌 트랩: 술래가 밟은 시각(0 = 아직)

// MonsterController — 이동속도(FixedUpdate의 horizontal = moveInput * speed)
Vector3 horizontal = moveInput * speed * GumTrapRules.SpeedFactor(EscapeManager.Instance?.State, ActorNumber, PhotonNetwork.Time);

// 새 파일 GumTrapRules.cs
public static class GumTrapRules
{
    public const float SlowSeconds = 3.5f, SlowFactor = 0.5f, Radius = 1.2f, IdleSeconds = 90f;
    public static float SpeedFactor(EscapeState s, int monsterActor, double now)
    {
        if (s == null) return 1f;
        foreach (EscapeState.Bomb b in s.Bombs)
            if (b.Kind == 1 && b.Victim == monsterActor && b.TriggeredAt > 0 && now < b.TriggeredAt + SlowSeconds) return SlowFactor;
        return 1f;
    }
    public static float PuddleScale(double triggeredAt, double now) =>
        triggeredAt <= 0 ? 1f : Mathf.Clamp01(1f - (float)(now - triggeredAt) / SlowSeconds);
}
```

모델(Blender):
- M2 껌 수류탄: 받은 Meshy FBX(면 49만)를 면 3천·지름 0.22 m로 줄이고 2048 텍스처 다시 굽기. 사진 1(`껌 트랩 핀 없는 버전`)과 사진 2(핀 있는 버전) 중 어느 것인지 Q6.
- M2b 바닥 끈끈이: 납작한 보라 웅덩이 + 초콜릿색 껌 조각 테두리(사진 아래 왼쪽), 지름 2.4 m, 면 1,500. 밟을 때 늘어나는 끈 = 실행 중 만드는 선(LineRenderer 3~5가닥, 발 뼈 ↔ 웅덩이).
- 소리 2개: 펴질 때 "철퍽", 밟을 때 "쩍".

### 90.8 V7 바나나 나무·비닐하우스·과일(Heaven Of Bakery 1층, Q7)

- 1층 장식 중 지금 나무(케이크·과자 나무)를 바나나 나무로 바꿈(같은 자리·같은 수).
- 비닐하우스 2동: 1층 양쪽(탈출구를 막지 않는 동·서 가장자리, Q7), 길이 30 m·폭 14 m·높이 8 m 반원 터널(투명한 비닐 + 흰 뼈대), 입구 양쪽 열림 — 안을 지나가며 숨을 수 있음.
- 과일(하우스 안팎에 놓음, 숨을 곳): 수박 기준 = "건물 크기" → Q7(제안: 수박 지름 12 m — 1층 숨는 건물 높이와 비슷). 포도송이 6 m(1/2), 사과 4.8 m(1/2.5), 딸기 4 m(1/3). 모두 부서지는 소품(§82 조각 모델).
- 모델(Blender): M4 바나나 나무, M5 비닐하우스, M6 수박·포도·사과·딸기 4종 + 조각 모델. 사진 확인 뒤 배치.

### 90.9 C8 상자 아이템 규칙

새 규칙(사용자 원문 그대로 옮김):
1. 상자를 열 때 지금 게임 상태를 보고 정한다(판 시작 때 미리 넣지 않음).
2. 아직 수리하지 않은 건물의 재료, 또는 스파이 재료를 먼저 준다.
3. 스파이 상자 = 로켓에 필요한 부품 2개 + 수리 도구 1개.
4. 수리가 끝난 재료는 더 나오지 않는다(단, 스파이가 건물에서 빼서 자기 로켓에 붙이면 그 재료는 다시 상자에 들어간다 — 지금 `RocketInsert`의 `RespawnInEmptyChest`와 같은 뜻).
5. 필요한 재료가 없으면 쿠키 아이템.
6. 이미 연 상자는 내용을 유지한다.
7. 상자가 모두 열렸거나 판 시작 8분이 지나면 모든 상자를 되돌린다(닫힘·빈 상자). 이때 끼운 재료·스파이가 끼운 재료도 다시 나올 수 있다.

고르는 순서(일반 상자, 방장 `OpenChest` 순간):

```
필요 = 수리 안 된 활성 건물의 재료 중  "쿠키가 닿는 곳(일반 상자에 들어 있음·바닥·쿠키 손)에 있는 수" < 목표 수(2) 인 것
       + (스파이가 남아 있으면) 로켓 빈 칸 재료 중 스파이가 닿는 곳에 없는 것
필요가 있으면 → 그중 가장 모자란 것(같으면 무작위)
없으면 → 쿠키 아이템(PickWeighted, 이 맵 제외·전용 규칙 그대로)
리셋 뒤(규칙 7)에는 "수리 끝난 재료 안 나옴"을 끄고, 모든 재료를 같은 목록에 넣는다
```

스파이 상자(스파이만 엶): 로켓 빈 칸 재료 2개 + 수리키트 1개를 한 번에(스파이 손에 빈칸만큼, 나머지는 상자 위에 떠서 스파이만 주울 수 있음 — Q8). 스파이 상자 수는 지금(스파이 × 5)대로.

```csharp
// EscapeState.Chest — v13
public bool Filled;     // §90 C8 열 때 내용을 정했다(연 뒤에도 내용을 유지)

// EscapeAuthority.Initialize — 일반·스파이 상자에 미리 넣던 부분(127~171행)을 주석 처리하고 상자만 만든다.
// (수리키트·해체 도구는 스파이 상자 규칙으로 옮김 — 해체 도구를 어디서 주는지 Q8)

// EscapeAuthority.OpenChest — 꺼내기 전에 정한다
if (!c.Filled) { FillChest(chest); c = State.Chests[chest]; }

private void FillChest(int chest)
{
    EscapeState.Chest c = State.Chests[chest];
    var ids = c.Spy ? ChestRules.SpyContents(State, catalog, rng) : new List<string> { ChestRules.NormalPick(State, catalog, recipe, afterReset, rng, PickCookieItem) };
    foreach (string id in ids) { ItemSO def = catalog.Find(id); if (def == null) continue; var e = NewItem(def); e.Loc = ItemLocation.Chest; e.A = chest; State.Items.Add(e); }
    c.Filled = true;
    State.Chests[chest] = c;
}

// Tick — 리셋(규칙 7)
if (!chestsReset8 && now >= huntStartedAt + ChestRules.ResetSeconds || ChestRules.AllOpened(State)) ResetChests(now);   // 8분은 한 번, 모두 열림은 될 때마다
```

- `ChestRules`(새 파일, 순수 계산)로 빼서 시험: 수리된 재료 안 나옴, 모자란 재료 먼저, 스파이 상자 3개 구성, 모두 열면 리셋, 8분 리셋.
- 안전장치 `RestoreMissingMaterials`는 그대로 둔다(닫힌 상자가 없을 때 바닥·빈 상자에 만듦).
- 상자 위에 떠 있는 아이템(연 상자, §69 B2)은 리셋 때 그대로 바닥 아이템으로 남는다(Q8).

### 90.10 J9 대포 비행 = 점프 동작

```csharp
// ColaCannonView.RideLocal·SkyCannonView.RideLocal — 발사 뒤(else 구간)
me.PlayAirborne();   // 처음 한 번 ReplayJump, 이후 Jump 유지(동기화로 다른 화면도 Jump)

// HideOrSeekPlayer
public void PlayAirborne() { if (animationDriver.CurrentState != PlayerMoveState.Jump) animationDriver.ReplayJump(); }
// 탑승 잠금(IsMovementLocked) 동안에도 networkSync가 currentState를 보내므로 다른 화면에도 점프 동작이 보인다. 착지 때 Idle.

// DecoyView.Follow — Fly 경로
if (flyRoute) SetMotion(pose.Flying ? PlayerMoveState.Jump : PlayerMoveState.Idle, 0);
```

### 90.11 모델링 목록(Blender)

| 번호 | 모델 | 바탕 |
|---|---|---|
| M1 | 바주카포 + 로켓 | 받은 Meshy FBX(면 줄이기·다시 굽기) + 로켓 새로 |
| M2 | 껌 수류탄 + 바닥 끈끈이 | 받은 Meshy FBX + 끈끈이 새로 |
| M3 | 패러글라이더(펼친 것·접힌 가방) | 사진 보고 새로(또는 사용자 Meshy FBX — Q5) |
| M4~M6 | 바나나 나무·비닐하우스·수박·포도·사과·딸기(+ 조각 모델) | 새로 |
| M7 | 술래 벽장(드르륵 문 — 미닫이 나무 문 두 짝, 맵 테마 색 4벌) | 새로 |
| A1 | 술래 `Bazooka_Aim`·`Bazooka_Fire` | 술래 리그 |
| A2 | 쿠키 `Glide_Sit`(+ 좌우 기울기) | 쿠키 리그 |
| U1 | 하늘 섬 몸체 테마 재질 3벌 + 1층 섬 재질 | Unity 재질(HOB_TriPBR) |

### 90.12 질문

- Q1 하늘 섬 밑면: 초콜릿 섬 = 흘러내리는 초콜릿 바위(퐁듀 색), 아몬드 섬 = 크림·구운 아몬드 바위, 밀 섬 = 흙·밀짚 바위로 하면 될까? 1층 큰 섬 밑면도 같은 문제(텍스처 없음)인데 같이 고칠까? 경사로·기둥(흰 단색)은 대리석처럼 둘까, 섬 테마를 따를까?
- Q2 순간이동: 키(제안 T)·쿨타임(제안 45초)? 고를 수 있는 건물 = 이번 판 활성 재료 건물 모두(수리 끝난 건물 포함)? 실내가 낮은 맵(진저브레드 지하 등)은 벽장 대신 바닥 뚜껑으로 올라와도 될까?
- Q3 바주카포: 키(제안 우클릭 조준 + 좌클릭 발사), 잡힘 반경 3.5 m·기절 6 m, 사거리 90 m, 벽 뒤 안전 — 이대로? 스파이도 같이 잡히나?
- Q4 사탕 숲: (가) 이끼 위로 띄우기 + (나) 재료 빛기둥으로 할까, 윤곽선(다)도 넣을까?
- Q5 패러글라이더: 사진 보고 Blender로 만들기 vs 사용자가 Meshy FBX 제공 — 어느 쪽? (권장: 캐노피·줄·안장은 단순한 모양이라 Blender로 사진 품질에 맞춰 만들고 렌더 사진으로 확인, 마음에 안 들면 Meshy). 상승(위로 오르기) 필요? 1회용? 상자 확률 3(콜라 대포 몫)?
- Q6 껌 트랩: 핀 있는 모델/없는 모델 중? 안 밟힌 웅덩이 유지 시간(제안 90초)? 아이템 횟수(제안 2회)? 술래 말고 AI·쿠키는 영향 없음 맞나?
- Q7 바나나 나무·비닐하우스·과일은 어느 맵? (Heaven Of Bakery 1층으로 이해) 수박 "건물 크기" = 지름 몇 m(제안 12 m)? 비닐하우스 위치 "양쪽" = 동·서?
- Q8 상자: 스파이 상자의 "수리 도구" = 수리키트 맞나? 해체 도구는 어디서 주나(지금은 스파이 상자 첫 칸)? 스파이 상자 3개 중 손에 다 못 들면 상자 위에 띄워 둘까? 리셋 때 상자 위에 떠 있던 아이템은 남길까 없앨까? 8분 리셋은 한 번만(8분 시점)인가, 8분마다인가?

### 90.13 질문 답(사용자, 2026-11-19) — 확정

| 질문 | 결정 |
|---|---|
| Q1 섬 밑면 | 추천안: 초콜릿 = 흘러내리는 초코 바위(퐁듀 색), 아몬드 = 크림·구운 아몬드 바위, 밀 = 흙·밀짚 바위. 1층 큰 섬 밑면도 같이 고침. 경사로·기둥은 대리석 느낌 그대로 |
| Q2 순간이동 | 키 T, **쿨타임 10초**. 활성 재료 건물 모두(수리 끝난 건물 포함). 실내가 낮은 건물은 벽장 대신 바닥 뚜껑 |
| Q3 바주카포 | 우클릭 조준 + 좌클릭 발사, 잡힘 3.5 m·기절 6 m·사거리 90 m·벽 뒤 안전. **스파이도 잡힘** |
| Q4 바닥 아이템 | 이끼 위로 띄우기 + 빛기둥 대신 **반짝이게**(별빛 반짝임·은은한 빛 테두리). **모든 아이템, 모든 맵** |
| Q5 패러글라이더 | 사진 보고 Blender로 만듦(렌더 사진 확인 뒤, 안 되면 Meshy). **높은 곳에서 오래 활공으로 충분**(오르기 없음). 1회용, 상자 비율 3(콜라 대포 몫) |
| Q6 껌 트랩 | **핀 없는 모델**. 안 밟힌 웅덩이는 **사라지지 않음**, 대신 사람당 최대 4개(5번째를 깔면 그 사람의 가장 오래된 웅덩이가 사라짐). 아이템 2회 |
| Q7 과일 장식 | Heaven Of Bakery 1층, 수박 지름 12 m(포도 6·사과 4.8·딸기 4 m), 비닐하우스 동·서 |
| Q8 상자 | "수리 도구" = 수리키트. **스파이 상자는 하나에 하나씩**(상자 수를 늘림: 스파이 × 5 → 스파이 × 8). 스파이가 연 스파이 상자에서 나오는 차례: 그 스파이의 첫 상자 = 해체 도구 → 그 뒤로는 로켓 부품 2 : 수리키트 1 비율(로켓에 아직 필요한 부품·스파이가 닿는 곳에 없는 것 먼저, 필요한 부품이 없으면 수리키트, 둘 다 필요 없으면 스파이 무작위 도구). 리셋: 상자가 모두 열렸을 때마다 + **게임 시작 8분 시점에 한 번만** |

90.9의 스파이 상자 설명("세 개를 한 번에")은 위 Q8 결정으로 바뀐다:

```csharp
// ChestRules.SpyPick — 스파이 상자 하나 = 아이템 하나(§90.13 Q8)
public static string SpyPick(EscapeState s, EscapeCatalogSO catalog, int spy, ISet<int> gotDismantle, int partsGiven, int kitsGiven, System.Random rng)
{
    if (!gotDismantle.Contains(spy)) return catalog.DismantleTool.ItemId;                 // 그 스파이의 첫 상자
    string part = MissingRocketPart(s, catalog);                                            // 로켓 빈 칸 재료 중 스파이가 닿는 곳에 없는 것
    bool kitTurn = kitsGiven * 2 < partsGiven;                                              // 부품 2 : 수리키트 1
    if (part != null && !kitTurn) return part;
    if (catalog.RepairKit != null && RocketNeedsKit(s)) return catalog.RepairKit.ItemId;
    if (part != null) return part;
    return catalog.SpyRandomTools[rng.Next(catalog.SpyRandomTools.Count)].ItemId;
}
```

껌 트랩 90.7 고침: `IdleSeconds` 없음 — `GumTrapRules.MaxPerOwner = 4`, 깔 때 그 주인의 웅덩이가 4개면 가장 오래된 것을 지운다.
바닥 아이템 90.5 고침: (나) 빛기둥 → 반짝임(`GroundItemSparkle` — 작은 별 입자 3~5개가 모델 둘레에서 깜박임 + 모델 가장자리 밝아짐, 쿠키·스파이 화면, 모든 아이템·모든 맵). (가) 이끼 위로 띄우기는 그대로.

### 90.14 재료 부족 검토와 보완(2026-11-19, 사용자 확인)

확정: 스파이 상자 = 스파이 1명당 8개(하나에 하나씩). 로켓에 필요한 부품은 쿠키 건물에서 이미 수리된 재료라도 스파이 상자에서 나온다(규칙 4 "수리 끝난 재료 안 나옴"은 일반 상자에만).

이미 막혀 있는 경우(지금 코드): 스파이 해체 → 건물 수리 풀림 + 2초 검사(`RestoreMissingMaterials`, 스파이 손은 쿠키 몫으로 안 셈) → 없으면 새로 만듦. 로켓에 끼우면 `RocketInsert`가 상자에 다시 넣음. 잡히거나 탈출하면 들고 있던 것을 떨어뜨림(`OnPlayerBroken`·`Exit` → `DropAll`, 닿지 않는 곳이면 `SafeGroundPoint`가 건물 옆으로).

보완(C8에 포함):
| 번호 | 내용 |
|---|---|
| R1 | 안전장치가 새로 만든 재료: 닫힌(내용 안 정한) 일반 상자가 남아 있으면 "다음에 열리는 상자에서 먼저"(필요 목록 맨 앞), 닫힌 상자가 없으면 그 건물 옆 바닥에 바로 놓고 쿠키에게 알림(`MaterialRestored`) |
| R2 | 하늘 섬에서 떨어져 죽거나(§90 P5) 패러글라이더 비행 중 잡히면, 들고 있던 것은 마지막으로 서 있던 땅(위치 기록에서 최근 3초 안 바닥 위 점) 또는 가까운 건물 옆에 떨어뜨린다 |
| R3 | 시험: 스파이가 재료를 빼서 숨음 → 4초 안에 쿠키 쪽에 같은 재료가 생김 / 일반 상자를 다 연 뒤 재료가 없어짐 → 바닥에 생김 / 로켓 부품이 수리된 건물 재료여도 스파이 상자에서 나옴 |

### 90.15 추가 질문 답(사용자, 2026-11-19) — 껌은 "던져 맞히기 + 빗나가면 웅덩이"

| 질문 | 결정 |
|---|---|
| 껌 사용 방식 | 껌 수류탄을 **술래에게 던져 맞히면** 이동속도 50% 3.5초. 사진처럼 끈적임이 몸(발·다리)에 붙고 3.5초 동안 서서히 없어짐 |
| 맞는 범위 | 처음 닿은 자리에서 터지고 둘레 **1.5 m 안** 술래가 맞음(물풍선과 같은 방식, 몸 반지름 포함) |
| 빗나가면 | **바닥에 웅덩이로 남음**(벽에 맞으면 벽 아래 바닥). 술래가 밟으면 같은 효과(50% 3.5초, 웅덩이는 3.5초 동안 줄며 사라짐). 안 밟히면 사라지지 않음, 사람당 최대 4개(넘으면 가장 오래된 것 사라짐) |
| 웅덩이 보이기 | 모두에게 보임(사진처럼 보라 웅덩이) |
| 거대 괴물 | 제외(밟아도 효과 없음, 웅덩이만 사라짐). 마녀도 제외 |
| 바닥 아이템 반짝임 | 쿠키·스파이 화면만 |
| 일반 상자 "필요한 재료" | 수리 안 된 건물의 재료가 쿠키가 닿는 곳(상자 위·바닥·쿠키 손)에 **2개 미만**일 때 |

90.7 고침 — 판정(방장):
```csharp
// ToolHitReceiver / EscapeAuthority — 껌 투사체가 끝났을 때(ProjectileSystem → 방장 판정)
// 1) 터진 자리 1.5 m(+ 술래 몸 반지름) 안 술래(마녀·거대 괴물 제외)가 있으면: State.Slows에 {Actor, At} → 50% 3.5초, 웅덩이 없음
// 2) 없으면: 아래 바닥을 찾아 State.Bombs에 Kind = Gum 웅덩이(주인별 최대 4개)
// 3) 웅덩이: 방장이 0.2초마다 술래 발 위치와 거리 확인 → 밟으면 TriggeredAt = now, Slows에 추가, 3.5초 뒤 지움
public static class GumTrapRules
{
    public const float SlowSeconds = 3.5f, SlowFactor = 0.5f, HitRadius = 1.5f, PuddleRadius = 1.2f;
    public const int MaxPuddlesPerOwner = 4;
    public static float StickAmount(double hitAt, double now) => Mathf.Clamp01(1f - (float)(now - hitAt) / SlowSeconds); // 몸에 붙은 껌 = 1 → 0
}
```
모습: 맞으면 술래 발·다리에 보라 껌 덩어리(모델 M2c) + 발과 바닥을 잇는 늘어나는 껌 줄(걸을 때), 3.5초 동안 줄어듦. 모델: M2 껌 수류탄(**핀 없는** 판 `껌 트랩 핀 없는 버전.png`), M2b 바닥 웅덩이, M2c 몸에 붙는 껌 덩어리.

### 90.16 추가 질문 답(사용자, 2026-11-19)

| 질문 | 결정 |
|---|---|
| 바주카포 조준 중 | 천천히 걷기(이동속도 50%), 돌진·잡기 불가, 카메라는 어깨 너머로 조금 당김 |
| 순간이동 건물 고르기 | T → 화면 가운데 작은 맵 지도에 재료 건물 4채(번호·수리 여부), 1~4 키 또는 마우스 클릭으로 고름, T/Esc로 닫기 |
| 상자 리셋 알림 | 쿠키·스파이 화면에만 "상자가 다시 채워졌습니다" + 짧은 소리 |
| 1층 과일 장식 수 | 총 40개 정도 — 비닐하우스 2동 안팎(하우스마다 수박 1·포도 2·사과 3·딸기 4 = 20) + 1층 빈 땅에 고루 20개(수박 2·포도 4·사과 6·딸기 8). 탈출구·길·상자 자리·건물 자리와 겹치지 않게 맵 빌더가 놓음 |
| 바나나 나무 | 1층 나무만 같은 자리·같은 수의 바나나 나무로 바꿈. 하늘 섬은 섬 테마 나무 그대로 |

### 90.17 낙하 규칙 고침 + 경고 문구(사용자, 2026-11-19)

낙하 사망(Heaven Of Bakery, 90.6 고침): 섬 윗면만이 아니라 **경사로 포함, 떨어지기 시작한 높이보다 12 m 넘게 떨어지면** 패러글라이더를 펴지 않은 쿠키·스파이는 부서진다(`DeathCause.Fall`). 경사로 맨 아래 줄·1층 안 계단·건물 위에서 내려서는 것은 12 m가 안 되어 괜찮다. 경사로 반환점 높이는 약 18 m·30 m(설정값 계산 — 구현 때 맵에서 다시 잼).

```csharp
// SkyFallRules — 떨어지기 시작한 높이(마지막으로 땅을 디딘 높이) 기준
public const float LethalDrop = 12f;
public static bool Dies(bool mapHasSkyFall, float lastGroundY, float y, bool gliding) =>
    mapHasSkyFall && !gliding && lastGroundY - y > LethalDrop;
// 방장: 위치 기록(PositionHistory)에서 최근 5초 안 마지막으로 땅을 디딘 높이를 쓰고, 땅에 닿은 순간(또는 높이 차가 12 m를 넘는 순간) 판정
```

경고 문구:
| 번호 | 내용 |
|---|---|
| W1 | 경사로 아래·위 입구와 반환점 두 곳에 세운 표지판(맵 빌더가 놓음, 경사로마다 4개): "⚠ 낙하 주의 — 떨어지면 부서집니다" + 작은 글씨 "패러글라이더가 있으면 안전". 과자 판자 모양, 쿠키·스파이 화면에만(술래는 해당 없음) |
| W2 | 화면 경고: 이 맵에서 쿠키·스파이가 경사로나 섬 가장자리 3 m 안에 있고, 그 아래로 12 m 넘게 비어 있으면(아래로 레이) 화면 위쪽에 "⚠ 떨어지면 부서집니다"(노란 글씨, 깜박임 없이 0.3초 서서히 보였다 사라짐). 패러글라이더를 들고 있으면 "패러글라이더를 펴면 안전합니다"로 바뀜 |
| W3 | 판 시작 안내(준비 시간 중 1회, 이 맵만): "하늘 섬과 경사로에서 떨어지면 부서집니다. 패러글라이더로 내려가세요." |
| W4 | 문구는 `EscapeTextsSO`에 `fallWarning`·`fallWarningGlider`·`fallIntro`·`fallSign` 추가(나중에 바꾸기 쉽게) |

W 고침(사용자): **1층 바닥에서 12 m보다 낮은 곳에 있으면 경고를 모두 멈춘다.** 화면 경고(W2)는 (1층 바닥까지 높이 > 12 m) 그리고 (가장자리 3 m 안)일 때만 보이고, 내려와 12 m 아래가 되면 바로 사라진다. 표지판(W1)도 경사로 높이 12 m 지점(아래 입구 대신)·두 반환점·위 입구에만 세운다.
```csharp
// FallWarningHud — 매 0.2초(본인 쿠키·스파이, 이 맵만)
bool high = transform.position.y - SkyFallRules.FloorY > SkyFallRules.LethalDrop;   // FloorY = 1층 바닥 높이(0)
bool show = high && NearDropEdge(transform.position, 3f) && !gliding;
```

### 90.18 구현 결과(2026-11-20)

| 항목 | 결과 |
|---|---|
| U1/U2 | 하늘 섬 3곳 테마 재질(초콜릿·아몬드·밀) + 1층 섬 `M_HQ_*`, `SubMapTheme`가 `MapLayoutRandomizer.Apply`에서 자리마다 재질을 넣음 |
| T2 | `MonsterWarpPresenter`(T → 작은 지도, 1~4 또는 클릭), `MonsterCloset`(벽장 미닫이 2짝·바닥 뚜껑), 5맵 배치(`P90MapSetup.PlaceAll`). Play Mode: 고르기 → 0.3초 뒤 벽장 안, 2초 덜컹, 0.5초 열림, 잠금 풀림. 쿨타임 10초(6.5초·7.5초 재요청 거절, 10.8초 허용) |
| B3 | `BazookaSkill`(우클릭 조준 = 걷기 50%·FOV 0.85배·상체 "Bazooka" 층, 좌클릭 발사, 10초), 로켓 초속 45 m·최대 90 m(재 보니 2.07초 96 m에서 터짐), 폭발 = 3.5 m 잡힘·6 m 기절·벽 뒤 안전·재료 건물 외 부서짐(과일 1개 + 옆 소품 1개 부서짐 확인) |
| F4 | `GroundCover`(덮개 위로 최대 1.3 m 띄움) + `GroundItemSparkle`(별 입자·빛, 술래 화면 제외) |
| P5 | `GliderFlight`(공중에서만 펴기, 11 / 1.6 m/s, W 14/3, S 7/1.2) — 재 보니 1.8 m/s로 가라앉아 물리 한 칸의 중력을 미리 빼도록 고침 → 1.6 m/s. 착지하면 접히고 아이템 소모, 부서지지 않음. 패러글라이더 없이 15 m 떨어지면 `DeathCause.Fall`. 경고 W1(표지판 12개)·W2(`FallWarningHud`)·W3·W4(`EscapeTextsSO`). R2 = 마지막으로 디딘 자리에 아이템 |
| G6 | 권투 글러브 상자에서 뺌(코드는 주석), 껌 수류탄: 맞으면 50% 3.5초(4.3초 뒤 1.0으로 돌아옴 확인), 빗나가면 웅덩이(사람당 4개) |
| V7 | 1층 바나나 나무 30그루(A 16·B 14), 비닐하우스 동·서 2동, 과일 38개(수박 2·포도 8·사과 12·딸기 16). 7종 조각 모델(`Props82/HOB_*_Fractured.fbx`, 비닐하우스 = panel 28조각, 나머지 chunk 20~28조각) |
| C8 | 상자는 비어 시작(쿠키 × 8, 스파이 × 8), 열 때 정함: 일반 = 닿는 곳에 2개 미만인 재료 중 가장 모자란 것(Play Mode: 처음 연 상자에서 필요한 재료가 나옴), 스파이 = 해체 도구 → 부품·수리키트 2:1. 모두 열리면 + 8분에 한 번 리셋·알림 |
| J9 | 콜라·하늘 대포 비행 중 `PlayAirborne()`(점프 동작), 하늘 대포를 타는 AI는 Jump |
| T | EditMode `Request1121Tests` 11개 통과. 전체 512개 중 511개 통과 — 남은 1개 `Request1107Tests.Settings_HaveModelClipsAndSlimeCharacter`는 `GiantSettings.asset`의 거대 괴물 확률이 1.0(시험은 30%), 이 절 작업 전(11-13)에 바뀐 값이라 그대로 둠. 옛 시험 4개는 §90 결정에 맞춰 고침(글러브 → 껌·패러글라이더, 키 순서, T 겹침). 콘솔: 오류 없음(Unity 내부 JobTempAlloc 경고와 시험용 순간이동 NetGuard 경고만) |

알려진 겹침: 술래 순간이동 T(§90.13 Q2)와 말하기(PushToTalk) T가 같다. 설정에서 바꿀 수 있고, 시험은 이 한 쌍만 알려진 겹침으로 둔다.

시험 도우미: `EscapeRules.EditorKeepAlive`(에디터 전용) — 술래 혼자 Play Mode에서 확인할 때 판이 바로 끝나지 않게 한다.

## 91. 플레이 피드백 — 패러글라이더·낙하 연출·계단 z-fighting·혼자 술래 시험·글러브 삭제·하늘 대포 6종(2026-11-20)

| 번호 | 요청 | 결과 |
|---|---|---|
| A | 패러글라이더가 목에 걸림 | 펼 때 한 번 엉덩이 높이에 두던 하네스를 매 프레임 엉덩이 뼈 아래·뒤(`GliderFlight.SeatOffset` (0, −0.28, −0.14))에 맞춤. 앉는 활공 자세에서도 허리 뒤에 앉음(Play Mode 사진 확인) |
| B | 패러글라이더 없이 떨어지면 땅에 닿을 때 부서지는 연출, 에이드 공주는 다른 연출 | `CookieLifeStatePresenter.FallBreak`: 방장이 떨어지는 도중 확정(DeathCause.Fall)해도 몸은 계속 떨어지다가 땅에 닿는 순간(또는 허공 아래 끝) 부서짐 — 쿠키 = 부스러기(GiantDeathFx.Crumbs·CookieCrumble), 슬라임 캐릭터(에이드 공주) = 철퍽 퍼지는 슬라임(GiantDeathFx.Slime·GumSplat). 관전 전환도 닿은 뒤 |
| B2 | 허공으로 떨어지면 지상으로 텔레포트하지 말고 부서지게 | `FallGuard`: Heaven Of Bakery의 쿠키·스파이는 되돌리지 않고 `EscapeOp.FellFromSky`로 알림 → 방장이 위치 기록(1층 바닥보다 12 m 넘게 아래)으로 확인해 부서짐. 3초 안에 확정되지 않으면(판 밖 등) 예전처럼 되돌림. 술래는 그대로 되돌림 |
| C | 술래 나오는 곳 계단 z-fighting | 광장(HOB_RoundPlaza) 맨 아래 계단판(y 0)이 섬 바닥(y 0)과 겹침 → 광장을 2 cm 올림(`HeavenOfBakeryMapBuilder.PlazaLift`) |
| D | 술래 스폰 때 지면에 끼어 못 움직임 | 원인: 씬에 직접 놓은 `MonsterPlayer`(0,0,0, 바닥에 묻힘)가 같은 입력을 받음. 정상 스폰된 술래는 움직임(2.5초에 4.3 m). 직접 놓은 복사본은 빼야 한다 |
| E | 혼자 술래 시험: 바주카포 "던지기가 취소됐어요", T 무반응 | 원인 1: `OfflineModeBootstrap.spawnAsMonster`가 몸만 술래로 낳고 방의 술래 목록에 넣지 않아 방장이 쿠키로 판정(바주카포 거절·순간이동 지도는 술래만 열림) → 목록에 넣고 탈출 배치를 다시 짜며, 남은 쿠키가 없어도 판이 끝나지 않게(`EscapeRules.EditorKeepAlive`, 에디터 전용). 원인 2: 씬에 직접 놓은 MonsterPlayer 복사본의 BazookaSkill이 그 자리(0,0,0)에서 쏨 → 주인 없는 복사본은 입력을 받지 않게. 확인: T 지도 열림·순간이동·바주카포 발사(순간이동 직후 포함) |
| F | 권투 글러브 완전 삭제 | 코드 주석 처리(ToolKind.BoxingGlove·GloveCombo·글러브 자세/주먹 상태·SoundId.GlovePunch 등), 에셋 8개(Item/Tool/아이콘/모델/소리/클립 3) Blender 저장소 `transfer/P91/glove_backup`에 백업 후 삭제, 애니메이터 GloveGuard·PunchR·PunchL 상태 제거, 카탈로그·소리 목록에서 뺌, 시험 정리 |
| G | 대포 FBX 6종(`F:\3DTagOfChaos\베이커리 맵\대포 모음`) | Blender: 252k 삼각형 → 4만, 텍스처 그대로(UV 유지), 받침(바퀴)·포신(원점 = 핀)·뒤 해치(원점 = 경첩)로 나눔(포신 둘레 반지름 측정으로 나팔 포구까지 포신에), 포신 반지름 0.95 m로 크기 맞춤. Unity: `P91CannonSetup`이 재질(Standard: 색·노멀·금속/매끈)·프리팹 6개(`HOB_SkyCannon_<출발>To<도착>`)·씬 대포 6대에 `SkyCannonSkin` 연결 — 판마다 서브 맵 배치에 따라 출발 섬·도착 섬 테마 쌍의 모델로 바꿈. `SkyCannonRules` 핀 4.2 m·앞 2.9·뒤 1.95. 대포 계단은 없앰(사용자 요청 — 탑승은 대포 뒤 바닥에서 E). Play Mode: 탑승 → 해치 열림 → 포신 20°→40° → 발사·비행 |

시험: 전체 510개 중 508개 통과. 남은 2개 — `Request1107Tests.Settings_HaveModelClipsAndSlimeCharacter`(거대 괴물 확률 1.0, 이전부터), `BuildSceneTests.ReleaseScene_HasNoDevScripts`(시험 실행기가 열린 씬을 저장하면서 사용자가 넣어 둔 시험 물체가 저장됨 → 씬을 다시 깨끗이 저장한 뒤 9/9 통과).

## §92 Heaven Of Bakery 피드백 9건 (2026-11-21)

| # | 요청 | 상태 | 내용 |
|---|---|---|---|
| 1 | 브금을 하프 연주로 | ✅ (곡 고르기 대기) | 첫 하프 곡(D장조 101초)을 `BakeryPaint.ogg`에 넣음(옛 곡은 Blender 저장소 `transfer/P92/bgm_backup`). 사용자: "하프 소리가 안 들림" → 현을 튕기는 방식(Karplus–Strong, 삼각형 당김·울림통)으로 다시 합성한 5곡 미리듣기 `sfx_preview/HOB_Harp5`(왈츠·아침 빵집·구름 자장가·하늘 정원·설탕 요정, 모두 −18 LUFS·끊김 없는 반복). 고른 곡을 `BakeryPaint.ogg`로 바꾼다. 시험 `Request1011Tests.BakeryPaint_IsAHarpLoop` |
| 2 | 마녀가 부른 거대 괴물도 다리(경사로)를 건넘 | ✅ | 경사로 폭(약 5 m) < 거대 괴물 반지름 3 m라 NavMesh에 경사로가 없다 → `GiantRampLinks`: 경사로 윗면 가운데 선을 재서(격자 높이·가장자리 깎기·너비 우선 길·꺾임만 남김) 본섬 끝 ↔ 고원 끝을 NavMesh 연결로 잇고, 길이 연결을 쓰면 가운데 선 점을 끼워 넣음(`GiantBrain.Walk`), 경사로 위에서 다시 길을 찾으면 가까운 끝까지 가운데 선을 앞에 붙임(`LeaveRamp`). `GiantState.MaxPoints` 10 → 32. Play Mode: 고원 위 쿠키를 쫓아 경사로 N으로 0 → 48.5 m 걸어 올라가 밟음(순간이동 없음) |
| 3 | 껌 수류탄 속도 = 물풍선 | ✅ | `Projectile_GumTrap` 중력 14.2 → 71.89(물풍선과 같은 20°·중력 → 같은 발사 속도, 떨어지는 자리는 조준점). `P90AssetSetup.GumThrowGravity`. 시험 `Request1112ThrowTests.GumGrenade_FliesAsFastAsTheBalloon` |
| 4 | 물풍선이 공기 방울 같음 → 물이 들어 있게 | ✅ | 새 `ITEM_WaterBalloon.fbx`(Blender): 반투명 고무 껍질 + 안의 물(수면 66 %·평평한 물 윗면) + 공기방울 5개 + 묶은 매듭. 재질 `ME_BalloonSkin/Water/Bubble/Knot`(투명 순서 물 → 방울 → 껍질). 옛 모델 `transfer/P92/balloon_backup` |
| 5 | 순간이동: 문이 열리기 전에 술래가 나옴 | ✅ | 원인: 바닥 뚜껑(해치) 건물 3채는 기다리는 자리가 바닥 위라 뚜껑이 열리기 시작하자마자 몸이 보임. → 뚜껑 아래 1.8 m에서 기다리다가(물리 끔 `MonsterController.WarpHold`) 뚜껑이 0.2초 열린 뒤 0.7초에 걸쳐 솟아오름, 다 올라올 때까지 숨김·이동 잠금(`MonsterWarpRules.BodyHidden/Rise01/LockUntil`). 벽장(미닫이)은 그대로(문이 몸을 가림). 시험 `Request1122Tests.Hatch_*`, Play Mode 확인(48.4 → 50.1 m) |
| 6 | 바주카 연기가 네모남 | ✅ | 원인: 입자 재질에 텍스처가 없어 사각형으로 그려짐 + 정육면체 파편. → 부드러운 연기·불꽃 2×2 묶음 텍스처와 빛 텍스처(`Resources/FX/Bazooka`), 입자마다 다른 장·회전·흔들림(noise)·공기 끌림·크기 부풂·옅어짐, 불티(늘어진 빛), 파편 = 울퉁불퉁한 덩어리 메시 3종. Linear 색 공간에 맞춰 TintColor 보정. Play Mode 사진 확인 |
| 7 | 비닐하우스: 흙밭 + 하우스 하나에 과일 하나(딸기·수박·포도) | 모델 ✅ / 배치 코드 ✅ / Unity 넣기는 사용자 | 새 `SK_Greenhouse`(화분 틀·새싹 대신 다진 흙 바닥 + 갈아 놓은 흙 두둑 2줄 + 가운데 나무 디딤판), 장식 `SK_StrawberryRow`(딸기 포기·흰 꽃·작은 딸기), `SK_MelonVineRow`(덩굴·갈라진 잎·덩굴손·노란 꽃), `SK_GrapeTrellis`(나무 기둥·들보·철선·잎 지붕). `P90MapSetup.Greenhouses`: 동 = 딸기(두둑마다 딸기 포기 + 큰 딸기 0.55배 3개), 서 = 수박(덩굴 + 수박 0.3배 2개), 남(없으면 북) = 포도(시렁 + 송이 0.42배 10개를 시렁에 매달기). 사용자가 FBX를 직접 넣은 뒤 `§90 Setup Assets` → `§90 Setup Heaven Of Bakery` |
| 8 | 수박 꼭지 위치 | 모델 ✅ | 줄무늬가 모이는 긴 축 끝(꼭지 자리, 살짝 오목)에 꼭지 + 바닥으로 이어진 덩굴·잎. 예전에는 옆 배 위에 꽂혀 있었다 |
| 9 | 바나나 나무 | 모델 ✅ | 사용자 참고 그림대로: 마디가 층층이 쌓인 굽은 갈색 줄기, 넓고 밝은 잎이 늘어짐, 잎 밑 짧은 꼭지에 통통한 바나나 3단(끝이 위로 휨, 양 끝 갈색), 밑동 풀 덤불·돌. A 6.5 m / B 4.8 m 모두 송이 |

모델 묶음: Blender 저장소 `transfer/P92/P92_models.zip`(FBX + 색·노멀·금속/매끈 텍스처 + Blender 스크립트). 넣을 곳 = `Assets/09. Environment/HeavenOfBakery/Farm`(FBX), `.../Farm/Textures`(PNG). 옛 모델 백업 `transfer/P92/farm_backup`. 조각 모델(HOB_Greenhouse·Watermelon·BananaTree_A/B _Fractured)은 새 모델을 넣은 뒤 다시 만들어야 한다(§89.14 파이프라인).

시험: 전체 516개 중 515개 통과. 남은 1개 `Request1107Tests.Settings_HaveModelClipsAndSlimeCharacter`(거대 괴물 확률 1.0 — 사용자 설정, 이전부터).

### §92 추가 (2026-11-21~22)

| # | 요청 | 상태 | 내용 |
|---|---|---|---|
| 7-후속 | 하우스 3동 Unity 배치 | ✅ | 사용자가 넣은 FBX로 `§90 Setup Heaven Of Bakery` 실행: 딸기(58,0,0)·수박(−52,0,16)·포도(20,0,56, 90° 돌림). 딸기 두둑은 줄이지 않고 다시 구움(잎이 검은 고리처럼 보이던 것 고침) |
| 1-후속 | 하프 곡 예시 | 고르기 대기 | 2차(낮은 음 위주 5곡 `HOB_HarpLow5`), 3차(낮은 음 + 높은 음 섞어 5곡 `HOB_HarpFull5`, 참고: 사용자 유튜브 솔로 하프) 미리 듣기 전달. 고른 곡을 `BakeryPaint.ogg`에 넣는 일은 사용자 결정 뒤 |
| 10 | 본섬 사물을 그림처럼 자연스럽게 배치(구조는 그대로) | ✅ | 배치도 `HOB_props_layout.png`(승인)대로 새 도구 `P92PropLayout`(메뉴 `Heaven Of Bakery/§92 Prop Layout`). 높이·탈출구 4곳·숨는 건물·상자 수·길·경사로·하우스·딸기 집은 그대로, FieldDeco만 옮김(있는 것 먼저 쓰고 모자란 것만 같은 프리팹 복제, 그림에 없는 것은 지움). ① 광장 둘레 과일 정원 6곳(큰 과일 + 작은 과일 2 + 꽃 둘레, 7번째 자리는 잼 공장 땅이라 뺌) ② 탈출구마다 문지기 딸기 2개(0.8배) + 꽃 ③ S·SW 길 사이 작은 장터(노점 3·수레 3·벤치 2) ④ 섬 가장자리 바나나 숲 6곳(그림의 (14,−76)은 잼 공장 땅, (±58,−60)은 섬 밖이라 안쪽으로) ⑤ 울타리 안쪽 꽃·덤불·바위 띠 ⑥ 하우스 입구 옆 같은 과일 바구니 ⑦ 갈림길 덤불. 놓을 때 막는 것: 길 타일·가로등, 상자 3 m, 탈출구 10 m(문지기 5.5 m), 로켓·쿠키·무지개 자리, 경사로 12 m, 폭포, 잼 공장 땅, 하우스·딸기 집, 본섬 바닥 높이 0 아닌 곳, 다른 충돌체. 놓은 뒤 쿠키·거대 괴물 NavMesh 다시 구움 |
| 11 | 컵케이크 오브젝트 빼기 | ✅ | 본섬 컵케이크 4개 지움(갈림길 컵케이크 자리 → 꽃덤불). `HeavenOfBakeryMapBuilder.BuildFieldDeco` 목록에서도 컵케이크 3종을 주석으로 빼서 맵을 다시 만들어도 안 생김 |
| 4-후속 | 물풍선 새 모델이 게임에 안 보임 | ✅ | 원인: 손에 든 것(`HeldItemPresenter`)과 날아가는 것(`ProjectileSystem.CreateView`)이 모델 대신 옛 공기 방울(`WaterBubbleView.CreateSmall`)을 그리고 있었다 → 둘 다 아이템 모델(`ITEM_WaterBalloon`) 사용(날아갈 때 1.35배 `BalloonFlightScale`). 맞았을 때 갇히는 물방울(`StunReceiver`)은 그대로. Play Mode: 손(껍질·물·방울·매듭 재질 4개, 방울 없음)·날아가는 중 사진 확인 |

시험: `Request1122Tests` 8개 통과(새 3개: `PropLayout_HasNoCupcakes_AndKeepsTheDrawingGroups`, `PropLayout_LeavesChestsExitsAndPathsClear`, `WaterBalloon_UsesTheWaterFilledModel_InHandAndInFlight`). Console: 오류 없음(Unity 내부 JobTempAlloc 경고만).


## §93 Heaven Of Bakery 피드백 (2026-11-22)

| # | 요청 | 상태 | 내용 |
|---|---|---|---|
| 1 | 마녀가 부른 거대 괴물이 밀 → 초콜릿·아몬드 고원으로 갈 때 이상해짐 | ✅ (§93.A 적용) | 고친 것: ① 경사로 끝 구간(가운데 선 끝 ↔ 거대 괴물 길)에서 "걸어서 못 감"으로 보고 가라앉았다 솟던 것(`GiantRampLinks.OnRampEnd` + `ReachableOnFoot`) ② 경사로 위에서 길을 다시 찾을 때 연결의 곧은 거리로 재서 되돌아 내려가기를 되풀이하던 것(`LeaveRamp`가 `Expand`한 실제 길이로 잼) ③ 고원→고원 길(약 30점)이 잘리지 않게 `GiantState.MaxPoints` 32 → 48. Play Mode: 밀 → 초콜릿 → 아몬드 → 밀 순서로 왕복 없이 따라감. 남은 것: 대상이 경사로 위에 있을 때 멍청해짐(사진: "Gave up on actor 1 … unreachable at (101.95, 43.03, −45.78)") → §93.A |
| 1-후속 | 앞발 찍기를 걸어서 피할 수 있음 | ✅ (§93.B 적용) | 임시: 판정을 앞발 원 → 몸 중심~앞발 자리 선분 둘레 3.5 m(`GiantRules.InStompZone`). 사용자 결정(2026-11-22): **몸통 기준** — 몸통 둘레 범위에 들어오면 찍고, 찍는 순간 그 범위 안이면 죽는다 → §93.B |
| 2 | 하늘 섬 경사로 입구 걸림돌(바위·꽃 조각) | ✅ | `P93RampEntryClear`: 고원 메시를 복사해 경사로 입구 8 m 안의 작은 덩어리(9 m 미만)만 지운 `HOB_Plateau_Sky68_RampClear`를 세 고원 MeshFilter·MeshCollider에 넣음(58조각·3,200삼각형). 원본 FBX는 그대로. 쿠키·거대 괴물 NavMesh 다시 구움 |
| 3 | 술래가 재료 건물 계단 쪽으로 직진하면 건물을 뚫음 / 잼 공장 문고리에 걸림 / 잼 공장만 눈부심 | ✅ (§93.E) | 눈부심: 잼 공장 안 불빛 세기 2.09 → 0.90, 범위 23.3 → 14.0(`HobBakeryBuildings.GlowScale/RangeScale` 0.43/0.6). 건물 뚫림·문고리: 조사 중(술래 `MonsterController` = ContinuousDynamic + 속도 이동, 건물 Shell/Room = 볼록 아닌 MeshCollider) |
| 4 | 아몬드·밀 고원 z-fighting | ✅ (§93.E 추가) | 하늘 섬 SubGround 3개를 +0.035 m 올림(바닥 48.050). `HeavenOfBakeryMapBuilder.SubGroundLift = 0.05` |
| 5 | 호박 마차가 1층 안에서만 이동 → 맵 4곳에 무작위 | ✅ | `EscapeManager.TryRandomPointAnyFloor`(본섬 + `SubSlot_` 하늘 섬 3곳 중 고르게, 안 되면 다음 층). Play Mode 200번: 본섬 49 / 하늘 섬 56·53·42 / 실패 0 |
| 6 | 맞은 자리 효과 | ✅ | `ImpactFx` 새로 만듦. 물풍선 = 고무 조각 + 늘어난 물방울 + 물안개 + 물 고리. 레이저 건(스턴건)·뿅망치 = 효과 없음(`ToolHitReceiver`의 `ToolFx.Play` 주석). 껌 수류탄 = 네모 파편 대신 뾰족한 금속 파편 + 껌 껍질 + 불꽃 + 연기 + 빛(`GumTrapPresenter.Splat` → `ImpactFx.GumShrapnel`). Play Mode 사진 확인 |
| 7 | 대포 뒷문이 깨진 것처럼 보임 | ✅ | Blender `c93/door.py`: 옛 문을 몸통에 다시 붙이고 새 문(뚜껑·테·안쪽 고리·손잡이·경첩·리벳)과 구멍(검은 원판 + 금빛 테) 메시 따로. 문은 위로 열려 몸통 위로 넘어감(`SkyCannonView.Pose`). 원본은 Blender 저장소 `transfer/P91` |
| 8 | HeavenOfBakery BGM | ✅ 완료 — HarpFull11(55초) 반영 (§93.F-4) | 사용자 결정: TwinHands로 시작(7~8초) → Cascade(낮은 첫 부분 5~7초로 줄임) → 페르마타로 끝 |

### §93.A 거대 괴물 NavMesh 분석 — 왜 멍청해지는가

**A0. 확인한 사실(Play Mode·에디터에서 잰 값)**

| 확인 | 결과 |
|---|---|
| 판 시작 때 다시 구운 거대 괴물 NavMesh(실제 게임에서 쓰는 것) — 세 경사로 가운데 선 34점 둘레 4 m | **34점 모두 길 없음** |
| 같은 자리, 에디터에서 구운 에셋(`Assets/Maps/GiantNavMesh/HeavenOfBakery.asset`) | 거의 모든 점이 0~1 m 안에 길 있음 |
| 사진의 쿠키 자리(초콜릿 경사로 위 (101.95, 43.03, −45.78))에서 `TryGoal` | 목표점 = 고원 위 (110, 48, −62) — 대상에서 **수평 18 m, 5.5 m 위** |
| 다른 경사로 위 점 3곳((85,27,−51), (9,8,100), (−90,22,−55))에서 `TryGoal` | **3곳 모두 실패** (목표점 없음) |
| 쿠키 달리기 속도 | 6 m/s (`HideOrSeekPlayer.speed`) |

**A1. 굽는 규칙이 두 벌이다 (에디터 ≠ 게임)**
- 게임(판 시작 `RuntimeNavMeshBaker`)은 `MapNavMeshRules.GiantSources`로 굽고, 여기서 §89.24 규칙으로 경사로(`Ramps` 아래) 윗면을 못 걷는 곳(Area 1)으로 만든다.
- 에디터 `GiantNavMeshBaker.BakeScene`은 소스를 따로 모으고 그 경사로 규칙이 없다 → 에디터 에셋에는 경사로 위 길이 있다.
- 결과: 에디터에서 하는 확인·EditMode 시험·확인 그림은 게임과 다른 길을 본다(§93 앞부분 조사 때 경사로 위에 길이 있는 것처럼 보였다). 실제 게임 길은 판 시작 때 다시 굽는 것 하나뿐이라 에디터 에셋은 그 사이의 "임시 길"이다.

**A2. 경사로에는 거대 괴물 길이 없고, 연결(link) 3개로만 이어져 있다**
- 경사로 폭(약 5 m) < 거대 괴물 몸 지름(6 m) + 못 걷는 곳 표시 → 경사로 위에는 길(폴리곤)이 하나도 없다.
- `GiantRampLinks`가 경사로마다 "본섬 끝 ↔ 고원 끝" NavMesh 연결 하나를 걸고, 그 사이를 가운데 선 점(12~15개)으로 채워 걷게 한다.
- 그래서 **경사로 위의 모든 점은 NavMesh로는 "갈 수 없는 곳"**이고, 경사로 위 일은 전부 예외 처리(`OnRamp` 반경 3 m, `OnRampEnd`, `LeaveRamp`)에 기대고 있다.

**A3. 대상이 경사로 위에 있으면 갈 곳을 못 정한다 (사진의 멍청해짐)**
- `GiantBrain.TryGoal`은 대상 둘레의 거대 괴물 길 위 점을 찾는다(`GiantNavMesh.Sample` 10 m → 문 앞 → 20 m).
- 경사로 위 대상 → (a) 20 m 안에 고원·본섬 길이 있으면 그 점(사진: 18 m 떨어진 고원 위)으로 가서 선다 → 거기서 대상에게 더 못 가니 `waitingNow` → **10초 뒤 포기**(`GiantPatience`, 로그 "Gave up … unreachable"). (b) 20 m 안에 길이 없으면(경사로 중간 높이 16 m·31 m 층) `TryGoal` 실패 → `Think`가 그냥 끝남 → **아무 것도 안 하고 서 있음**.
- 쿠키는 경사로에만 서 있어도 거대 괴물을 따돌릴 수 있다(경사로 3개 × 길이 약 150 m).

**A4. 거대 괴물이 경사로 위에 있을 때도 길 밖이다**
- `ReachableOnFoot`·`WarpPoint`·`StairsGoal`은 몸이 길 위에 있다고 보고 `Sample(from, 4 m)`부터 한다. 경사로 위에서는 늘 실패 → `OnRamp`(가운데 선 3 m 안)일 때만 살아난다.
- 가운데 선은 0.5 m 격자를 0.9 m 오차로 줄인 선이라 꺾이는 곳(층참·U턴)에서 실제 몸 자리와 3 m 넘게 벌어질 수 있다 → 그 순간 "걸어서 못 감" → 마법진 이동(가라앉았다 솟음). §93-1에서 고친 끝 구간 문제가 같은 뿌리다.
- 층 판정(`GiantRules.OtherFloor` 12 m)은 경사로 중간(16 m·31 m)을 본섬·고원 어느 층으로도 안 본다 → 경사로 위 대상은 늘 "다른 층" 비용(+1000)을 받아 다른 사람이 있으면 뒤로 밀린다.

**A5. 경사로 연결 비용**
- 연결 비용 = 곧은 거리 × (실제 길이 ÷ 곧은 거리) — NavMesh 길 찾기 자체는 맞다. 다만 우리 코드가 길 길이를 잴 때(`PathLength`) 연결을 곧은 거리로 재던 곳이 있었다(§93-1 ② 되풀이 원인, `LeaveRamp`는 고침). 같은 실수가 남은 곳: `TryDoorFront`(쿠키 길이라 영향 없음), `PickTarget`(수평 거리만 씀 — 고원 위 대상이 실제로는 150 m 경사로 너머여도 가깝게 봄).

### §93.A 고치는 계획

| 단계 | 할 일 | 파일 |
|---|---|---|
| A-1 | **굽는 규칙 하나로**: `GiantNavMeshBaker.BakeScene`이 `MapNavMeshRules.GiantSources`를 그대로 쓰게 한다(옛 소스 모으기는 주석). 에디터 에셋 = 게임 길. HOB 다시 구움 | `GiantNavMeshBaker.cs` |
| A-2 | **경사로 위치 판정 하나로**: `GiantRampLinks.Locate(p, out ramp, out float along)` — 경사로 충돌체 둘레(폭 절반 2.5 m + 여유 1.5 m, 높이 ±3 m) 안이면 가운데 선 위 가장 가까운 자리(처음부터 잰 거리 `along`)를 준다. 끝 구간 포함. `OnRamp`/`OnRampEnd`는 이것을 부르게 바꿈(옛 것 주석) | `GiantRampLinks.cs` |
| A-3 | **경사로 위 대상에게 가는 목표**: `TryGoal` 맨 앞에서 대상이 경사로 위(`Locate`)면 목표점 = 가운데 선 위 그 자리. 길 = (거대 괴물 → 가까운 끝: NavMesh 길 + 연결 펼침) + (끝 → 대상 자리까지 가운데 선 일부). 거대 괴물도 같은 경사로 위면 가운데 선만 따라간다(앞·뒤 어느 쪽이든). `GiantRampLinks.LeadBetween(ramp, fromAlong, toAlong)` 새로 | `GiantBrain.cs`, `GiantRampLinks.cs` |
| A-4 | **경사로 위 출발**: `ReachableOnFoot`에서 `Sample` 전에 `Locate`부터(지금은 `OnRamp` 3 m) — 층참·U턴에서 벌어져도 경사로로 본다 | `GiantBrain.cs` |
| A-5 | **층 판정**: 경사로 위 사람·거대 괴물은 "경사로 층"으로 보아 `OtherFloor`(+1000)·`ShouldStomp` 높이 판정을 경사로 높이 기준으로(대상과 같은 경사로면 같은 층) | `GiantRules.cs`, `GiantBrain.cs` |
| A-6 | **대상 고르기 거리**: `PickTarget`이 수평 거리 대신 걷는 길이(경사로 펼침 포함, 0.5초마다 한 번 계산해 기억)를 쓴다 — 고원 위 쿠키가 실제로는 먼데 가깝게 보던 것 | `GiantBrain.cs` |
| A-7 | 시험(EditMode, 경사로 예시 선으로): `Locate` 끝 구간·U턴 3.5 m 벗어남, `LeadBetween` 앞·뒤, `TryGoal` 경사로 대상 = 선 위 점. Play Mode: 쿠키를 세 경사로 중간·층참·끝에 두고 거대 괴물이 마법진 없이 걸어와 밟는지, "Gave up" 로그가 없는지 | `Request1122Tests.cs` |

### §93.B 앞발 찍기 — 왜 걸어서 피해지는가, 몸통 기준으로 바꾸기

**B0. 지금 규칙(§64.11)**
- 시작: 0.25초마다(`ThinkSeconds`) **고른 대상 한 명만** 본다. 대상 쪽을 봤을 때 앞발 자리(몸 중심 앞 2.9 m)에서 3 m 안(= 몸 중심에서 0~5.9 m), 높이 ±4 m면 내리찍기 시작.
- 판정: 0.4초 뒤(`StompImpactSeconds`) **앞발 자리 둘레 3.5 m 원**만 죽는다. 방향은 시작 때 정해져 바뀌지 않는다.

**B1. 피해지는 이유**
1. 판정 원이 몸 앞쪽에 치우쳐 있다: 몸 중심 뒤 0.6 m부터는 원 밖. 0.4초 동안 쿠키는 2.4 m(6 m/s) 움직인다 → 몸통 밑으로 들어와 옆·뒤로 빠지면 산다.
2. 시작 판단이 0.25초마다라 최대 0.25초 늦고, 그 사이 1.5 m 더 움직인다(시작 때 본 자리와 실제 자리가 다름).
3. 고른 대상만 본다: 대상이 아닌 쿠키는 몸통에 붙어 있어도 찍기가 시작되지 않는다(판정 원에 우연히 있을 때만 죽음).
4. 방장 화면 위치로 판정한다: 다른 사람의 쿠키는 네트워크 지연(보통 0.1~0.2초)만큼 뒤에 있는 자리로 판정된다 → 실제로는 원 안이어도 살 수 있다.

**B2. 바꿀 규칙(사용자 결정: 몸통 기준)**

| 값 | 지금 | 바꿀 값 | 이유 |
|---|---|---|---|
| 시작 조건 | 대상 한 명, 앞발 자리에서 3 m | **산 사람 누구든 몸 중심에서 5.5 m 안**(높이 ±4 m), 매 프레임(방장) | 몸통 쪽으로 들어오면 바로 찍는다 |
| 판정 범위 | 앞발 자리 둘레 3.5 m | **몸 중심 둘레 7.5 m**(높이 ±3 m) | 5.5 m 안에서 시작 → 0.4초 동안 6 m/s로 곧장 달아나도 2.4 m → 7.9 m. 지연 몫(0.5 m)을 더해 가장자리에서 곧장 달아날 때만 겨우 사는 크기 |
| 방향 | 대상 쪽 | 가장 가까운 사람 쪽(모습만 — 판정은 방향과 상관없음) | 앞발이 사람 쪽으로 내려가 보이게 |
| 멈춤 | 0.9초 + 0.3초 | 그대로 | |
| 건물 안 보호 | `GiantDestruction.IsProtected` | 그대로 | 서 있는 벽 안은 산다(결정 3) |

- `GiantRules`: `StompBodyTrigger = 5.5f`, `StompBodyRadius = 7.5f`, `ShouldStompBody(body, target)`, `InStompBody(body, target)` 새로. 옛 `ShouldStomp`·`InStompRange`·임시 `InStompZone`은 주석.
- `GiantState`에 찍을 때의 몸 자리를 따로 싣지 않는다: 찍는 동안 몸은 서 있으므로 `StompCenter − Forward(Yaw) × FrontReach` = 몸 중심(지금 데이터 그대로, 형식 번호 안 바뀜).
- `GiantBrain.Update`: 생각 주기와 따로 매 프레임 "몸 5.5 m 안 산 사람" 검사 → 있으면 바로 `StartStomp`(밟기 중·마법진 이동 중·쿨타임 중이면 안 함). `Think` 안의 옛 `ShouldStomp` 분기는 주석.
- 화면(`GiantPresenter`)은 그대로(`StompCenter`에 먼지·흔들림 — 앞발 자리).
- 시험: `InStompBody` 몸 밑·뒤 1 m·옆 7 m 안/밖, 시작 5.5 m. Play Mode: 쿠키를 몸 밑·뒤·옆으로 걷게 해서(자동 조종) 죽는지, 8 m 밖은 사는지.

### §93.C 순서
A-1 → A-2 → A-4 → A-3 → A-5 → B → A-6 → A-7·B 시험 → Play Mode(경사로 3개 × 중간·층참·끝, 몸통 밑 걷기) → 이 표 갱신.

### §93.D 적용 결과 (2026-11-22)

| 단계 | 상태 | 한 일 |
|---|---|---|
| A-1 | ✅ | `GiantNavMeshBaker.BakeScene` → `MapNavMeshRules.GiantSources`(옛 소스 모으기·`InScene` 주석). HOB 다시 구움: 에디터 에셋도 경사로 가운데 선 34점 중 0점(게임과 같음) |
| A-2 | ✅ | `GiantRampLinks.Locate`(수평 4 m·높이 ±3 m, 끝 구간 포함)·`Cumulative`·`PointAt`·`LeadBetween`. 옛 `OnRamp`·`OnRampEnd`는 남김(시험) |
| A-3 | ✅ | `GiantBrain.TargetOnRamp` + `ChaseOnRamp` + `RouteToRamp`: 같은 경사로면 가운데 선만, 아니면 위·아래 끝 중 짧은 쪽 → 가운데 선으로 대상 자리. `Walk(…, tail)` + `BuildRoute` |
| A-4 | ✅ | `ReachableOnFoot`: 길 위(1.5 m 안)가 아니고 `Locate`면 `LeaveRamp(ramp, along, goal)`(가운데 선 거리 기준, 옛 구간 번호판 주석) |
| A-5 | ✅ | 경사로 위 대상은 A-3이, 밟기 높이는 몸통 기준(±4 m)이 처리 — 대상 고르기의 "다른 층 +1000"은 A-6 걷는 길이로 바뀜(못 가면 +1000) |
| A-6 | ✅ | `PickTarget` → `RouteDistance`(대상별 0.5초 기억, 경사로 펼침 포함 걷는 길이) |
| B | ✅ | `GiantRules.StompBodyTrigger 5.5`·`StompBodyRadius 7.5`·`ShouldStompBody`·`InStompBody`·`BodyOfStomp`. `GiantBrain.TryBodyStomp`(매 프레임, 산 사람 누구든 가장 가까운 사람 쪽). `Judge` = 몸 중심 둘레. 옛 `ShouldStomp`·`InStompRange`·임시 `InStompZone`·`Think` 안 밟기 분기 주석 |
| 시험 | ✅ | `Request1122Tests` 15개 통과(새 7개: 몸통 밟기 2, `Locate`, `LeadBetween`, 굽기 규칙 하나, 맞은 자리 효과, §93 에셋). `Request1107Tests`의 옛 앞발 원 시험 2개는 주석(몸통 시험으로 바뀜). 같은 묶음의 `Settings_HaveModelClipsAndSlimeCharacter`는 `GiantSettingsSO.SpawnChance`가 1.0(시험 기대 0.3)이라 실패 — 이번 변경과 무관(시험하려고 100%로 둔 값으로 보임) |
| Play Mode | ✅ | 쿠키가 아몬드 경사로를 오르는 동안 거대 괴물이 경사로 아래 끝(9,0,80) → 가운데 선 → 쿠키 자리로 걸어 올라감 → 고원 → 쿠키가 대포로 밀 쪽으로 가자 되돌아 내려와 본섬을 가로질러 쫓음. 마법진 이동·"Gave up" 없음. 쿠키가 몸 5.5 m 안에 들어오자 바로 찍어 1.3 m에서 죽임. 한 번은 시작 가장자리에서 곧장 달아나 "hit nobody"(설계한 좁은 탈출 폭) |


### §93.E 재료 건물 4채 고침 (2026-11-22, `P93BakeryFix`)

| 문제 | 원인(잰 값) | 고친 것 |
|---|---|---|
| 술래가 계단 옆으로 직진하면 건물을 뚫음 | 충돌체(`COL_*_Shell`, 줄인 껍데기)에 계단 옆 볼(벽) 안쪽 면이 빠져 땅 높이에 폭 0.5~1 m 틈이 건물 뒤 벽까지 뚫림. 술래 몸 충돌체는 반지름 0.31 m·키 1.1 m(모습은 6.5 m)라 그 틈으로 지나감. Play Mode: 잼 공장 계단 오른쪽 끝(x 3.5)으로 걸으니 땅 높이(y 0)로 z −37 → −57(건물 뒤)까지 통과 | 프리팹마다 `Model/P93_SolidFill` 상자: ① 방 바닥 아래 받침(바닥보다 8 cm 아래까지) ② 네 방향에서 수평으로 쏜 광선이 방 아래까지 들어간 틈마다 높이 층(0.35 m)별 상자(층마다 그 높이의 바깥 면부터 — 앞이 낮은 볼 위로 보이지 않는 벽이 솟지 않게). 잼 27·아몬드 11·초콜릿 15·밀 18개. 다시 재면 새는 광선 0 |
| 잼 공장 문고리에 걸림 | 문 가운데(방 바닥 위 약 3 m)에 떠 있는 갈색 조각 2개 = 문을 오려낸 뒤 남은 문고리(모습 메시만, 충돌체 없음) | 모습 메시에서 따로 떨어진 작은 덩어리(1.5 m 미만, 문 자리) 삼각형 지움 — 잼 22·아몬드 25·밀 4(같은 조각이 아몬드·밀에도 있었다) |
| 방 바닥 깜빡임(아몬드·밀 등) | 덧붙인 방(`_Interior`) 바닥 바로 아래·위(−5~+25 cm)의 껍데기 윗면이 비침 | 방 바닥 삼각형 위에 있는 껍데기 윗면 지움(잼 3·아몬드 2). 고친 메시는 `Assets/09. Environment/HeavenOfBakery/Bakery/P93/*_P93.asset`, 원본 FBX 그대로 |

- 쿠키·거대 괴물 NavMesh 다시 구움, 장면 저장.
- Play Mode(술래): 틈 10곳으로 곧장 걸으니 모두 건물 앞(출발 4.7 m)에서 멈춤(예전 잼 공장은 뒤까지 통과). 계단 가운데로는 그대로 올라가 방에 들어감(잼 바닥 4.95, 초콜릿 2.75).
- 시험: `Request1122Tests` 17개 통과(새 2개 `MaterialBuildings_HaveSolidFillBoxes_AndNoDoorHandles`, `LeakScan_FindsAGapRayThatReachesUnderTheRoom`). 전체 EditMode 524/526 → 남은 실패 1: `Request1107Tests.Settings_HaveModelClipsAndSlimeCharacter`(거대 괴물 확률 `GiantSettingsSO.SpawnChance` = 1.0, 시험 기대 0.3 — 시험하려고 100%로 둔 값). 다른 1개 `Request1119Tests.AllMaps_EveryDestructibleHasFractureModel`은 §92-7 하우스의 딸기·멜론·포도 줄(`HOB_StrawberryRow`·`HOB_MelonVineRow`·`HOB_GrapeTrellis`, 조각 모델 없음)이 부서지는 소품으로 잡혀 실패 → `DestructionRules.keepUnits`에 넣어 예전처럼 부서지지 않게(7/7 통과).
- Blender 저장소 `transfer/P93`: 대포 뒷문 스크립트·FBX 6개·확인 사진(커밋, 푸시는 사용자).


### §93.F 하늘 섬 가장자리 z-fighting · HeavenOfBakery 하프 곡 (2026-11-22)

| 항목 | 원인·결정 | 한 것 |
|---|---|---|
| 경사로 입구 가장자리 갈색 쐐기(사진) | 고원 모델(`HOB_Plateau_Sky68`) 가장자리(가운데에서 60~70 m)에 윗면보다 0~10 cm 솟은 얕은 띠(꼭짓점 1,758개)가 있어 하늘 섬 바닥(+5 cm, 반지름 67 m)과 몇 cm 차이로 겹쳐 톱니처럼 깜빡였다(카메라를 1 mm 옮겨 바뀌는 픽셀 = 빨강으로 확인: `Plateau_N/Model y48.0`) | `P93RampEntryClear.FlattenRimBand`: 그 띠(0~11 cm)를 윗면 높이로 내림 — +18 cm 넘는 가장자리 턱은 그대로. `HOB_Plateau_Sky68_RampClear` 다시 만들고 NavMesh 다시 구움. Play Mode 같은 자리: 가장자리 빨간 줄 없어짐 |
| BGM | 사용자: TwinHands는 처음부터 끝까지 음정이 같고, Cascade는 22초까지 낮은 부분이 너무 길다 → TwinHands로 시작해 7~8초 뒤 Cascade로, Cascade 첫 부분은 5~7초로, 끝은 페르마타 | 두 곡을 만든 같은 하프 합성기로 새로 연주(`h92/harp6.py`, 조성·빠르기 이음새가 튀지 않게): ① 0~7.3 s TwinHands 1~2마디(낮은 손 묻고 높은 손 대답, F→G장조로 옮겨 Cascade와 같은 조), 66 BPM, 마지막 박 G장조 글리산도로 넘김 ② 7.3~13.0 s Cascade 낮은 오스티나토 2마디(원래 8마디 ≈ 23초), 84 BPM ③ 13.0~79 s Cascade 높은 음이 쏟아지는 부분(원래 22.9초부터) 끝까지 ④ 마지막 마디 점점 느리게(리타르단도) → E단조(add9) 큰 화음을 굴리고 위 성부를 여리게 떨며(비스비글리안도) 약 6초 머문 뒤 사라짐(페르마타). 93.0 s, −18 LUFS, 반복 재생(끝나면 TwinHands 시작으로). `Assets/10. Audio/BGM/BakeryPaint.ogg` 교체(옛 파일: Blender 저장소 `transfer/P93/bgm_backup`), 미리듣기 `sfx_preview/HOB_HarpFull5/HarpFull6_TwinCascade.mp3` |

시험: `Request1122Tests` 19개 통과(새 2개 `PlateauRim_HasNoShallowBandNearTheSkyFloor`, `BakeryPaint_IsTheTwinCascadeHarp_EndingOnAFermata`), `Request1011Tests` 통과(`BakeryPaint_IsAHarpLoop` 포함).


#### §93.F-2 BGM 다시 — 60초 두 가지, 게임에는 아직 안 넣음 (2026-11-22)

사용자: 게임에 넣지 말고 들어 보고 정함, 60초로 줄임, TwinHands 뒤 Cascade로 바뀌는 시점이 7~8초인 것과 13~14초인 것 두 가지. 끝은 둘 다 페르마타.
- `BakeryPaint.ogg` 는 옛 곡(101 s)으로 되돌림, 93초짜리 시험 `BakeryPaint_IsTheTwinCascadeHarp_EndingOnAFermata` 는 주석 처리(고른 뒤 길이 바꿔 다시 켬).
- `h92/harp7.py` (harp6과 같은 합성기, 전체 60.0 s, −18 LUFS):
  - `HarpFull7_Twin8_Cascade60`: TwinHands 2마디 66 BPM(0~7.3 s) → Cascade 낮은 부분 2마디(~13.0 s) → 높은 음 11마디(Em C G B Em Am D B | Em Am D) → 느려지는 B7 마디 → 48.4 s E단조 페르마타, 60 s까지 울림.
  - `HarpFull8_Twin14_Cascade60`: TwinHands 4마디 70 BPM(묻고 답하기 2번, 0~13.7 s) → Cascade 낮은 부분 2마디(~19.4 s) → 높은 음 9마디 → 느려지는 B7 마디 → 49.1 s 페르마타.
- 미리듣기: Blender 저장소 `sfx_preview/HOB_HarpFull5/*.mp3`, ogg: `transfer/P93/bgm/`.

시험: `Request1122Tests`·`Request1011Tests` 57개 통과.


#### §93.F-3 경사로 꼭대기 z-fighting 다시 (2026-11-22, Play Mode 사진 105~107)

- 원인: 경사로(`HOB_SwitchRamp_Wide_48m`, 세 경사로가 같은 메시) 꼭대기 흰 돌 발판이 경사로 바닥에서 정확히 48.000 m이고 고원 윗면도 48.000 m라, 두 면이 겹친 띠(입구 난간 옆)가 깜빡였다. §93.F에서 고원 가장자리 띠(0~11 cm)를 윗면 높이로 내리면서 발판과 높이가 똑같아져 생겼다 — 앞서 확인한 곳은 발판 옆 하늘 섬 바닥 가장자리였다.
- 고친 것: `P93RampEntryClear.LiftRampLandings` — 원본 FBX는 두고 복사 메시 `HOB_SwitchRamp_Wide_48m_P93.asset`에서 48.000 m 높이의 위를 보는 면(꼭짓점 10개)만 2 cm 올림(하늘 섬 바닥 +5 cm보다 아래). 세 경사로의 MeshFilter·MeshCollider 교체, NavMesh 다시 굽고 씬 저장.
- 확인: 편집 화면·Play Mode 모두 세 경사로 꼭대기에서 카메라 1 mm 흔들기 비교 → 발판 띠의 빨간 줄 없어짐(남은 점은 먼 무늬의 반짝임). 시험 `RampLandings_AreLiftedOffThePlateauTop_InAllThreeRamps` 추가, `Request1122Tests` 19개 통과.
- 주의: `HeavenOfBakeryMapBuilder`로 맵을 다시 만들면 원본 메시로 돌아가므로 메뉴 §93 Clear Ramp Entries → §93 Lift Ramp Landings 를 다시 실행.

#### §93.F-4 BGM 확정 — HarpFull11, 55초 (2026-11-22)

사용자 요청 순서: HarpFull7에서 글리산도 뒤 낮은 부분만 나오는 2마디(멈춘 것처럼 들림) 삭제·55초(HarpFull9) → 글리산도도 삭제(HarpFull10) → 그 자리에 2~4초 쉼(HarpFull11) → "게임에 반영".
- `h92/harp8.py` (harp7 + 환경 변수 `NOB`=낮은 도입 빼기, `NOGL`=글리산도 빼기, `GAP`=쉼 초, `TOTAL`=전체 길이, `REPA`=TwinHands 2마디를 그대로 한 번 더).
- 반영한 곡 `HarpFull11_Twin_Rest_Cascade55`: TwinHands 2마디 66 BPM(0~7.3 s) → 1마디(2.86 s, Cascade 박자) 쉼 → 10.1 s부터 Cascade 높은 음 11마디 → 느려지는 B7 마디 → 45.5 s E단조 페르마타, 55.0 s까지 울림. 구간 음량: 9.5 s −57 dB(쉼), 10.0 s −28 dB.
- `Assets/10. Audio/BGM/BakeryPaint.ogg` 교체(55.0 s, 스테레오, 반복). 시험 `BakeryPaint_IsTheChosen55sTwinRestCascadeHarp` 추가(옛 93초 시험은 주석으로 둠). `Request1122Tests`·`Request1011Tests` 59개 통과.
- Play Mode(HeavenOfBakery, 쿠키 오프라인): Lobby·Prepare 단계에서 MusicB = BakeryPaint 재생 확인(음량 0.40). 준비가 끝나면(추격·타임어택) 배경음이 꺼지는 것은 원래 규칙(MusicRules.Select).
- 게임에 넣지 않은 후보: `HarpFull12_TwinX2_Rest2_Cascade`(TwinHands 2마디를 두 번 → 2초 쉼 → Cascade → 51.9 s 페르마타, 61.4 s) — 사용자가 들어 보고 정함.
