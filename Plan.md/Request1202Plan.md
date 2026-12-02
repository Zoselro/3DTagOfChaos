# Request1202Plan — 2026-12-02 플레이 시험(5인, Steam) 피드백 31건

> 출처: 사용자 우선순위 목록(P0 7 · P1 11 · P2 6 · P3 7)과 플레이어 로그 5개(`Player1~5.log`, 서로 다른 PC 5대 — 설치 경로가 모두 다름).
> 진행: 우선순위 묶음(P0 → P1 → P2 → P3)마다 **조사 → 결정 질문 → 계획 → 승인 → 구현 → 검증 → Play Mode → PR**. 이 문서에 묶음마다 절을 더한다.

## 0. 전체 목록(사용자 원문 순위)

| 순위 | 묶음 | 작업 | 상태 |
|---|---|---|---|
| 1 | P0 | 캔디맵 바닥의 오브젝트에 걸려 이동하지 못하는 문제. 불필요한 콜라이더 제거 | ✅ 덤불 막는 높이 맵 0.6 m(`SolidHeight` 0.43 — 타일 1.4배), 막는 덤불 1,722 → 671, AI 길 다시 굽기 |
| 2 | P0 | HeavenOfBakery 갈색 버터 공장 내부 진입을 막는 흰색 오브젝트 오류 | ⚠️ 흰 물체는 못 찾음(배치 24가지 검사) — 입구 경사판 옆 1.45 m 구덩이(빠지면 못 나옴)를 메움(Q5 36칸·Q1 7칸). 사용자 재확인 필요 |
| 3 | P0 | HeavenOfBakery 나선형 계단에서 롤러스케이트 사용 시 사망하는 현상 | ✅ 발밑에 땅이 있으면 디딘 높이 갱신(EditMode 시험) — 스케이트 실주행은 사용자 확인 |
| 4 | P0 | 방에서 나간 후 새로고침해도 방 목록이 나타나지 않는 현상 | ✅ 목록 진단 한 줄 + 나간 직후 0건 재요청(최대 3회) — 실기 확인은 사용자 |
| 5 | P0 | 콜라 대포 및 호박 마차 사용 중 술래에게 잡히는 현상 수정 | ✅ 보호 = 탑승 순간 ~ 도착/착지 +1.0 s, 보호 중 잡기 동작 안 함(Play Mode 확인) |
| 6 | P0 | GameScene 음성 채팅 추가. 사망자와 탈출자끼리도 대화 가능하도록 개선 | ✅ 맵 음성 + 유령(사망·탈출)끼리 대화, 산 사람에게 안 들림(Play Mode: 등록 확인) — 멀티 확인은 사용자 |
| 7 | P0 | 대기실에서 자유롭게 쿠키 변경 가능하도록 개선. GameScene에서는 캐릭터 중복 금지 | ✅ 대기실 자유 선택·겹침 표시, 먼저 고른 시각 우선·남은 무작위, 시계 맞은 뒤 기록·입장 때 다시 기록 |
| 8 | P1 | 술래 잡기 기술의 선딜레이 및 후딜레이 증가 | 대기 |
| 9 | P1 | 껌 수류탄 적중 시 술래 5초간 스킬 봉인 | 대기 |
| 10 | P1 | 사이렌 함정 발동 시 술래가 무지개 상자를 부수고 철창을 직접 파괴할 수 있도록 개선 (1회) | 대기 |
| 11 | P1 | 사이렌 함정 발동 위치를 술래에게 X-ray 형태로 표시 | 대기 |
| 12 | P1 | 수색 폭탄 탐지 범위 및 속도 증가, 지면 접촉 즉시 폭발 | 대기 |
| 13 | P1 | 녹음 부착기를 들고 바라보는 방향의 자신의 AI에게 부착 가능하도록 개선 | 대기 |
| 14 | P1 | AI 사망 후 10초 뒤 리스폰 및 AI 수 증가 | 대기 |
| 15 | P1 | 분신술 폭탄 사용 시 생존자와 AI 3마리가 흩어지도록 개선 | 대기 |
| 16 | P1 | 콜라 대포 발사 전 멀리 날아갈 수 있는 위치를 조준하도록 개선 | 대기 |
| 17 | P1 | 스파이에게도 생존자와 동일하게 건물 빛기둥 및 재료 표시. 재료 투입 여부는 비공개 | 대기 |
| 18 | P1 | AI를 잡았을 때 5초간 이동 속도 50% 감소 패널티 추가 | 대기 |
| 19 | P2 | 마녀 타임에 재료 건물 가동 중지, 무지개 상자 2개 찾기, 크기 1.3배 확대 및 파괴 알람 | 대기 |
| 20 | P2 | 천국맵 1층 섬 5개 구역에 상자 분산 배치 | 대기 |
| 21 | P2 | 상자 테두리 반짝임 효과 추가 및 크기 1.3배 확대 | 대기 |
| 22 | P2 | 스파이 망치 아이템 제거 | 대기 |
| 23 | P2 | 무전기 녹음 기능을 로비뿐 아니라 GameScene에서도 사용 가능하도록 개선 | 대기 |
| 24 | P2 | HeavenOfBakery 섬에 있는 버터집 추가 | 대기 |
| 25 | P3 | 텔레포트 연출 개선: 문 열기 → 연기와 함께 사라짐 → 도착 위치에서 문 두드리기 | 대기 |
| 26 | P3 | 재료 투입 구역 텔레포트 위치를 재료 건물 외부로 이동 | 대기 |
| 27 | P3 | 술래 대포 발사 전 2초간 띠띠띠띠 표적 안내 음성 추가 | 대기 |
| 28 | P3 | 튜토리얼 안내문 위치 조정, 테두리 추가 및 가시성 개선 | 대기 |
| 29 | P3 | 천국맵 추락 안내문 검은 테두리 추가 및 계단 진입 시 1회만 표시 | 대기 |
| 30 | P3 | 놀이공원 맵 회전목마에 천이 덮여 보이는 현상 수정 | 대기 |
| 31 | P3 | 플레이어가 잡혔을 때 Tab키를 누르면 해당 플레이어에게 X 표시 | 대기 |

**기록만(이번에 고치지 않음)**: 로그에 `[NetJump] Monster actor N jumped 60~375 m in one frame (state Idle)`이 여러 판에서 반복 — 술래 순간이동 때 개발용 감시(`Dev/NetJumpProbe`)가 오경보를 내는 것으로 추정(사용자 결정 Q10).

---

## 1. P0 계획(2026-12-02 조사·사용자 결정, 승인 → 구현 완료)

### 1.1 조사 결과와 결정
| # | 원인(확인 여부) | 결정 |
|---|---|---|
| 1 | 캔디숲 `CF_Tile_Moss` 타일 514장 안의 `COL_Decor/COL_Bush_N`(MeshCollider, 층 13 `ItemSurface`) 약 1,411개가 0.35~0.69 m 높이로 캐릭터를 막는다. 쿠키는 Rigidbody 이동이라 턱 오르기가 없다(`HideOrSeekPlayer`). 근거 `Editor/Maps/CandyMossDecorCollider.cs:16` `SolidHeight = 0.25f` **[확인]** | Q1: `SolidHeight` 0.25 → **0.6**. 0.35~0.41 m 덤불은 통과(층 14 ItemOnly), 0.69 m 이상만 막음. 프리팹 `CF_Tile_Moss` 다시 적용(`CandyMossDecorCollider.Apply`) + 씬 사본·`OpenGaps` 반영 |
| 2 | 버터 공장 = `SubMaps/SubMap_Butter/Buildings/Building_Q5`(`HobButterIsland.cs:81-90`, 모델 `B5_HeavenOfBakery`). 문 앞·문틀 안에서 흰 물체를 정적 조회로 **찾지 못함**. 후보: 문 안쪽 `HOB_FlourSack`(흰 재질 `M_HQ_White`), 보이지 않는 받침 `COL_PlinthFill`(문 앞 ±3 m) | Q2: 스크린샷 없음 → **메인 세션이 Play Mode에서 쿠키로 문 진입을 직접 시험**해 막히는 지점을 찾고, 찾은 물체를 치운다(콜라이더 제거·위치 이동). 끝내 재현이 안 되면 사용자에게 보고 |
| 3 | 하늘 추락 판정 `SkyFallRules.UpdateGroundY`가 내려가는 속도가 `FallSpeed`(4 m/s)보다 빠르면 디딘 높이를 갱신하지 않는다. 스케이트(6×1.3×2 = 15.6 m/s)로 경사로(평균 경사 약 0.33)를 내려가면 약 5 m/s라 경사로 위에서 추락 거리가 쌓여 `LethalDrop` 12 m에서 사망. 로그 `fell 12.4 m`·`14.6 m without a paraglider` **[확인]** | Q3: **발밑에 땅이 있으면(0.8 m 레이캐스트, `OnGround`) 속도와 무관하게 디딘 높이를 갱신**. 허공 낙하만 추락 |
| 4 | 로그에 목록 요청·결과가 없어 미확정. 5명은 서로 다른 PC(계정도 다를 것)라 `SelfOwnedLobbyFilter`는 원인이 아니다. 유력: 나간 직후 Steam이 0건을 주고 자동 재요청이 없음(`SteamBackend.RequestList`/`OnLobbyList`, `LobbyController`) | Q4: **목록 결과마다 진단 로그 한 줄**(받은 수·필터별 숨긴 수·요청 원인, 출시 빌드에도) + **방을 나온 직후 0건이면 2초 간격 최대 3회 자동 재요청** |
| 5 | 보호(`PumpkinCarriageRules.Protected`·`ColaCannonRules.Protected`)가 E 뒤 문/해치가 닫힌 1.4/1.5 s부터라, 탑승 직후 이동은 잠기고 보호는 없다. 로그: 탑승 다음 줄에 `GrabKill Confirmed` **[확인]**. 로컬 예측 `MonsterGrabKillTrigger.IsCatchable`은 보호를 보지 않아 헛손질 연출 | Q5: 보호 시작 = **E 누른 순간(`BoardAt`)**, 도착·착지 뒤 보호 **1.0 s**(마차 0.5 → 1.0, 대포 0.3 → 1.0), 보호 중인 쿠키는 **괴물이 잡는 동작 자체를 안 함**(`IsCatchable`), 하늘 대포 동일 |
| 6 | 음성은 `VoiceChatSettings.asset`의 `enabledScenes`(대기실만)에서만 켜지고, 모든 사람 → 모든 사람 + 거리 감쇠(`VoiceChat.FollowSpeakers`)뿐, 듣는 범위 규칙 없음. 몸이 없으면 위치가 방 가운데 | Q6·Q7: **산 사람(쿠키·괴물)끼리 거리 음성**(괴물도 근처 쿠키 목소리를 들음), **사망자·탈출자끼리 거리 무관 전체 대화**, 사망·탈출자의 말은 **산 사람에게 안 들림**, 사망·탈출자는 관전 화면 기준으로 산 사람 거리 음성을 **들음**, 탈출한 스파이는 탈출자 쪽 |
| 7 | 판 시작 때 중복 해소는 이미 있다(`GameStartAuthority.AssignCharacters` → `CharacterAssignment.Assign`, 먼저 들어온 사람(액터 번호) 우선, 남은 캐릭터는 낮은 번호부터). 대기실 `PlayerSkinSelector`가 남이 고른 버튼을 막는다 | Q8: 대기실에서는 **겹쳐 고르기 허용**(겹침 표시만), 판 시작 때 **먼저 고른 시각이 빠른 사람**이 그 캐릭터, 고르지 않았거나 밀린 사람은 **남은 캐릭터에서 무작위**(방장이 정해 방 값으로 — 모두 같은 결과) |

### 1.2 설계(객체지향 4특성·Photon ↔ Steam)
- **#3**: `SkyFallRules`(순수 규칙)에 `UpdateGroundY(lastGroundY, y, verticalSpeed, exempt, grounded)` — 땅을 디디면 갱신. `JudgeSkyFall`은 이미 있는 `OnGround(pos)`를 넘긴다. 방장 판정 그대로, 네트워크 형식 불변.
- **#4**: `SteamBackend`(감싸는 층) 안에서 재요청·진단 — 게임 쪽 계약(`ILobbyService.RoomListUpdated`) 불변. 진단은 `LobbyTrace`를 출시 빌드에도 한 줄 요약으로. Photon·Local은 그대로.
- **#5**: 보호 구간은 규칙 클래스(`PumpkinCarriageRules`·`ColaCannonRules`)만 바꾼다(모든 판정이 `IsVehicleProtected`로 모임 — 다형성 경로 그대로). 로컬 연출 `MonsterGrabKillTrigger.IsCatchable`에 `EscapeSessions.Current.IsVehicleProtected(owner)`(4단계 계약)를 더한다.
- **#6**: 듣는 범위를 **계약으로**: `Net/Core`에 `IVoiceAudience`(예: `bool CanHear(int speaker, int listener)`, `bool IsGhost(int slot)`) — 감싸는 층은 게임 상태를 모른다. 게임 쪽 구현 `EscapeVoiceAudience`(사망: `RoomState.IsBroken`, 탈출: `EscapeSessions.Current.HasLeftMap`)를 등록. **보내는 쪽**에서 들을 사람에게만 보내고(`NetTarget` 지정 — 대역폭 감소), **받는 쪽**도 `CanHear`로 한 번 더 거른다(조작 방지). 몸이 없는 사람(사망·탈출)의 목소리는 2D 재생. Photon 전용 기능(InterestGroup)에는 새로 기대지 않는다(규칙 5). `VoiceChatSettings.asset`에 맵 씬 5개 추가. 네트워크 형식: 음성 메시지 형식 불변(대상만 좁아짐).
- **#7**: 플레이어 값 `SkinPickedAt`(본인 쓰기, `Net.Clock` 시각) 새로 — `NetKeys`에 등록(쓰는 사람 = 본인, 수명 = 세션). `CharacterAssignment.Assign`을 "고른 시각 오름차순 → 남은 캐릭터 무작위(방장 난수)"로. 결과는 지금처럼 방 값 `CharacterAssignments`(방장이 시작 때 한 번) — 늦게 들어온 사람·방장 교체는 지금처럼 방 값을 읽는다. 대기실 `PlayerSkinSelector`는 막음 제거 + 겹침 표시.
- **#1·#2**: 에디터 작업(한 번에 한 명) — `map-specialist`가 Unity MCP로 프리팹·씬 반영, 저장 뒤 `.meta`·씬 커밋.

### 1.3 담당과 순서
| 작업 | 담당(구현 Opus) | 방식 | 리뷰(Sonnet 1명) |
|---|---|---|---|
| #3 추락 판정 | `escape-core` | worktree, 코드 | `escape-items` |
| #4 방 목록 | `net-specialist` | worktree, 코드 | `ui-audio` |
| #5 탈것 보호 | `escape-items`(규칙) + `monster`(`IsCatchable` 한 줄은 메인 세션이 직접) | worktree, 코드 | `monster` |
| #6 게임 음성 | `net-specialist`(#4 다음 이어서) | worktree, 코드 + 설정 에셋 | `escape-core` |
| #7 캐릭터 | `ui-audio`(선택 화면) → `net-specialist`(`NetKeys`·`CharacterAssignment`·`GameStartAuthority`) | 순서대로 | `player` |
| #1 캔디맵 콜라이더 | `map-specialist` | 에디터(혼자) | `player` |
| #2 버터 공장 | 메인 세션 Play Mode 재현 → `map-specialist` 수정 | 에디터(혼자) | 같이 |

- 코드 작업(#3·#4·#5·#6·#7)은 각자 가벼운 worktree에서 **동시에**, 에디터 작업(#1 → #2)은 그동안 한 명씩.
- 합친 뒤 커밋·푸시 → 메인 세션이 `verify.py` 전체 한 번 → 담당자들이 돌려준 시험 클래스는 그 안에 포함.
- 끝에 **Play Mode 한 번**: CandyForest(#1 풀밭 걷기), HeavenOfBakery(#2 버터 공장 진입·#3 스케이트 경사로), 탈것 탑승 직후 잡기 시도(#5 — 오프라인 괴물 판), 대기실 캐릭터 겹쳐 고르기(#7). #4·#6은 두 대 이상이 필요해 **사용자 시험 항목**.
- PR: `feature/gameplay-overhaul` → `main` **새 PR**(P0 한 묶음, 항목별 커밋). 리뷰 본문에 담당자별 시험 목록 표.

### 1.4 시험
- EditMode: `SkyFallRules`(내리막 + 땅 디딤 = 추락 아님, 허공 = 추락), 탈것 보호 시간표(`BoardAt`부터·도착 뒤 1.0 s), `CharacterAssignment`(고른 시각 순, 남은 무작위가 방장 난수로 결정적), `IVoiceAudience`(산 사람/사망/탈출 조합 표), 방 목록 재요청 횟수, `CandyMossDecorCollider.SolidHeight`(기존 `Request104Tests` 갱신).
- 사용자 시험(멀티): #4 방 나간 뒤 목록 + 진단 로그 줄, #6 사망자·탈출자 대화·산 사람에게 안 들림, #7 판 시작 배정.

### 1.5 위험
| 위험 | 대응 |
|---|---|
| #1 높이를 올리면 큰 덤불 사이 숨을 곳이 줄어듦 | 0.69 m 이상은 계속 막음. Play Mode로 풀밭 걷기 확인 |
| #2 재현이 안 될 수 있음 | 찾지 못하면 그대로 보고(추측으로 고치지 않음) |
| #3 땅 디딤 레이캐스트가 경사로 끝 허공에서 오판 | 0.8 m 짧은 레이 + 기존 `exempt` 유지, 시험으로 허공 낙하 사망 유지 확인 |
| #5 보호를 넓히면 탈것으로 도망치기가 강해짐 | 소환만 하고 서 있는 동안은 보호하지 않음(타는 순간부터) |
| #6 음성 대역폭·마이크 재시작 지연 | 보내는 쪽에서 대상을 좁힘. 씬마다 다시 만드는 구조는 유지(이번 범위에서 바꾸지 않음) |
| #7 `SkinPickedAt` 새 플레이어 값 — 옛 빌드와 섞이면 | 같은 빌드만 같은 방(버전 필터 `Protocol`) — 영향 없음. 값이 없으면 "고르지 않음"으로 처리 |

### 1.6 P0 결과(2026-12-02)
- 커밋: #3 `a1890363` · #5 `d022c1dd`(+ `56777994` 최근 마차 우선) · #1 `895449b0`+`4d46a12d`(에디터 결과, PC에서 바이트 그대로) · #4 `fadf1b19` · #6 `61b8b7fe` · #7 `0a564fc2`+`90220c13`(리뷰 High 2건 — 사용자 승인 뒤 수정) · #2 `65545780`+`26a464a9`.
- 하네스: `tools/verify.py` PC 받아오기가 "에디터가 바꾼 파일이 받을 커밋과 바이트가 같으면(지움 포함) 허용"(사용자 결정, `03_Agents.md` 반영).
- Unity: EditMode 913개 중 911 통과 · 새 실패 0 · 기존 실패 2. Console 오류 0.
- Play Mode(CandyForest 오프라인, Photon 잠깐 → steam 복원, 씬 저장 안 함): #5 탑승 즉시 보호 true(고치기 전 1.4 s 뒤), 도착 뒤 2.26 s도 보호, 3.0 s에 끝. #6 맵에서 `VoiceChat` 켜짐·`EscapeVoiceAudience` 등록. 3c 잠금(목록 `internal`)이 실제 에디터 코드에서도 막음 확인.
- 리뷰(Sonnet 1명씩): #3·#4·#5·#6 High 0, #7 High 2 → 수정. 남은 Medium·Low는 PR 리뷰에 기록.
- **기록만**: Photon 개발 모드에서 `SpeakerTemplate`가 켜진 채라 `[Speaker] Cannot start playback because speaker is not linked` 경고(대기실에서도 원래 나던 것, 이번에 맵에도 보임, Steam 출시 무관). PC 한글 폰트 `NotoSansKR SDF.asset`(TMP 동적 아틀라스)이 에디터 작업 때마다 채워져 PC 받아오기를 막음 — 저장소 버전으로 되돌려 해결(근본 대책은 사용자 결정 필요).
- **사용자 확인 필요**: #2 막힌 자리가 이 구덩이였는지, #3 스케이트 경사로 실주행, #4·#6·#7 멀티.

### 1.7 P0 추가 요청(2026-12-02, 사용자 플레이 시험 뒤)
| 항목 | 원인 | 수정 |
|---|---|---|
| A. 캔디숲에서 지나갈 수 있어 보이는데 막힘 | 맵 0.70 m·1.18 m 덤불을 막도록 남겨 둠(Q1) | 사용자 결정: 0.70 m도 통과, 1.18 m 덤불만 막음 — `SolidHeight` 0.72(맵 약 1.0 m), 에디터 다시 적용·AI 길 다시 굽기 |
| B. 구조물 쪽으로 W를 누른 채 점프하면 몸이 안 뜸 | 막 점프한 몇 프레임은 땅 검사 여유(0.3 m)로 grounded라 `Move`가 벽 쪽 미는 성분을 남겨 마찰이 상승을 깎음 | `HideOrSeekPlayer.DropsWallPush` — 올라가는 중에도 벽 쪽 성분을 뺌(`ffaf2d00`, 리뷰 High·Medium 0) |

**PC 폰트 캐시**: `TagOfChaos/Assets/Fonts/NotoSansKR SDF.asset`(TMP 동적 아틀라스)은 에디터·Play Mode에서 글자가 채워져 바뀐다 → 사용자 결정으로 PC에서 `git update-index --skip-worktree "TagOfChaos/Assets/Fonts/NotoSansKR SDF.asset"`(이 폰트를 일부러 바꿀 때는 `--no-skip-worktree`로 되돌린 뒤). 이 파일 때문에 `verify.py` 받아오기가 막히면 이 설정이 빠진 PC다.
