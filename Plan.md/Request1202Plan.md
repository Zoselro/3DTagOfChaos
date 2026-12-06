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
| 8 | P1 | 술래 잡기 기술의 선딜레이 및 후딜레이 증가 | ✅ 선딜레이 0.3 s(판정 시점에 범위 밖이면 헛손질)·후딜레이 0.5 s — 플레이 확인은 사용자 |
| 9 | P1 | 껌 수류탄 적중 시 술래 5초간 스킬 봉인 | ✅ 껌 적중 5 s 모든 스킬 봉인(잡기 포함), 느려짐 3.5 s 따로 — 플레이 확인은 사용자 |
| 10 | P1 | 사이렌 함정 발동 시 술래가 무지개 상자를 부수고 철창을 직접 파괴할 수 있도록 개선 (1회) | ✅ 사이렌 철창을 술래 내려찍기 1회로 부숨 — 플레이 확인은 사용자 |
| 11 | P1 | 사이렌 함정 발동 위치를 술래에게 X-ray 형태로 표시 | ✅ 화면 밖 가장자리 방향 표시 + 빛기둥·X-ray 보강 — 플레이 확인은 사용자 |
| 12 | P1 | 수색 폭탄 탐지 범위 및 속도 증가, 지면 접촉 즉시 폭발 | ✅ 탐지 16 m·사거리 16 m·땅에 닿는 즉시 폭발 — 플레이 확인은 사용자 |
| 13 | P1 | 녹음 부착기를 들고 바라보는 방향의 자신의 AI에게 부착 가능하도록 개선 | ✅ 조준 20°·40 m(방장 45 m) — 플레이 확인은 사용자 |
| 14 | P1 | AI 사망 후 10초 뒤 리스폰 및 AI 수 증가 | ✅ 사라진 뒤 10 s에 새 번호로 리스폰(AI 수 그대로) — 플레이 확인은 사용자 |
| 15 | P1 | 분신술 폭탄 사용 시 생존자와 AI 3마리가 흩어지도록 개선 | ✅ 새 아이템 분신술 폭탄(분신 3마리, 분신은 리스폰 없음, 상자 무게 3) — 플레이 확인은 사용자 |
| 16 | P1 | 콜라 대포 발사 전 멀리 날아갈 수 있는 위치를 조준하도록 개선 | ✅ 나타날 때 가장 먼 맵 끝으로 자동 조준(착지 표시 없음) — 플레이 확인은 사용자 |
| 17 | P1 | 스파이에게도 생존자와 동일하게 건물 빛기둥 및 재료 표시. 재료 투입 여부는 비공개 | ✅ 스파이도 빛기둥·재료 종류, 완료 표시·꽂힌 재료는 숨김 — 플레이 확인은 사용자 |
| 18 | P1 | AI를 잡았을 때 5초간 이동 속도 50% 감소 패널티 추가 | ✅ AI를 잡으면 5 s 50% 느려짐(껌과 곱하지 않음) — 플레이 확인은 사용자 |
| 19 | P2 | 마녀 타임에 재료 건물 가동 중지, 무지개 상자 2개 찾기, 크기 1.3배 확대 및 파괴 알람 | ✅ 마녀 시간 수리 정지·무지개 상자 2개(1.3배)·부서짐 경보음(모자를 든 사람도 다른 상자를 열 수 있음 — 사용자 결정) — 플레이 확인은 사용자 |
| 20 | P2 | 천국맵 1층 섬 5개 구역에 상자 분산 배치 | ✅ 큰 섬 8 + 하늘 섬 4곳 × 10 = 48(에디터 재배치) — 플레이 확인은 사용자 |
| 21 | P2 | 상자 테두리 반짝임 효과 추가 및 크기 1.3배 확대 | ✅ 닫힌 상자 반짝임(가까운 4개만 빛)·다시 닫히면 다시 켬·1.3배·여는 거리 2.9 m — 플레이 확인은 사용자 |
| 22 | P2 | 스파이 망치 아이템 제거 | ✅ 망치 완전 제거(번호 0·소리 605/606 자리만 보존) — 플레이 확인은 사용자 |
| 23 | P2 | 무전기 녹음 기능을 로비뿐 아니라 GameScene에서도 사용 가능하도록 개선 | ✅ 대기실 미녹음자만 판에서 녹음기로 5 s 녹음 — 플레이 확인은 사용자 |
| 24 | P2 | HeavenOfBakery 섬에 있는 버터집 추가 | ✖ 빼기(사용자: 잘못 적음, 2026-12-02) |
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

**에디터 시험 안정화(3fafb6d5)**: Unity를 새로 켜고 Play Mode 전이면 PUN 클라이언트가 없어 `PhotonNetwork.Time`이 터짐 → `GamePhaseState.Current`는 준비 끝 시각이 있을 때만 시계를 읽음. EditMode 915개 중 913 통과·새 실패 0.

## 2. P1 계획(2026-12-02 조사·사용자 결정)

### 2.1 결정
| # | 지금 | 결정 |
|---|---|---|
| 8 | 좌클릭 잡기에 따로 정한 선·후딜레이 없음(동작 = 클립 2.63 s, 방장 간격 검사 ×0.8, AI 사라짐 `DecoyCatchSeconds` 2.63 하드코딩) | 선딜레이 0.3 s + 후딜레이 0.5 s(클립 앞뒤 정지 구간). 잡힘 판정은 선딜레이가 끝날 때 — 그 사이 범위를 벗어나면 피함. 동작 길이에서 파생되는 값(간격 검사·`DecoyCatchSeconds`·화면 진행도)을 한 곳에서 계산 |
| 9 | 껌 적중 = 이동 50%·3.5 s, 스킬 봉인 장치 없음 | 적중 시 5 s 동안 **모든 스킬 봉인(잡기·돌진·순간이동·바주카·내려찍기)**. 느려짐 3.5 s는 따로 유지, 웅덩이는 느려짐만, 재적중은 5 s 새로 |
| 10 | 사이렌 철창은 갇힌 쿠키 점프 25회·20 s로만 풀림, 술래 불가 | 술래가 철창을 무지개 상자처럼 **내려찍기 1회**로 부숨(철창마다). 쿠키 연타·20 s 해제 유지 |
| 11 | 빛기둥 + X-ray 표시 있음 — 가시성 부족 | 술래 화면 가장자리 방향 표시 추가(화면 밖일 때) + 빛기둥 X-ray 대비 보강 |
| 12 | 탐지 12 m, 사거리 최대 12 m, 접촉 1 s 뒤 폭발 | 탐지 16 m, 사거리 16 m, 땅에 닿는 즉시 폭발(`fuseAfterImpact` 0) |
| 13 | 조준 12°·20 m, 방장 거리 25 m | 조준 20°·40 m, 방장 거리 40 m 이상 |
| 14 | 1인당 AI 10, 잡히면 2.63 s 뒤 지움, 리스폰 없음 | **잡히고 10 s 뒤 리스폰**(같은 주인, 무작위 맵 지점, 사람 근처 피함, 횟수 제한 없음, 건물 모두 가동으로 AI를 치우면 멈춤). AI 수 그대로 |
| 15 | 없음(새 아이템) | **분신술 폭탄**: 쓰면 "펑" 소리·연기와 함께 내 AI 3마리가 내 자리에 생겨 사방으로 흩어짐. 1회용, 상자에서 나옴 |
| 16 | 탈 때 카메라 방향의 맵 끝으로 자동 | 대포가 **나타날 때** 소환 지점에서 가장 먼 맵 끝을 방장이 정해 조준(대포가 그쪽을 향함·착지 표시), 타면 그 지점으로 |
| 17 | 스파이는 빛기둥·재료 표시를 못 봄 | 스파이도 빛기둥·필요 재료 종류를 봄. 완료 표시(초록 체크·기둥)와 꽂힌 재료 모델은 스파이에게 숨김 |
| 18 | 장치 없음(껌 느려짐 50% 재사용 가능) | AI를 잡으면 5 s 동안 50% 느려짐. 껌과 겹치면 더 긴 쪽(곱하지 않음), 다시 잡으면 5 s 새로. 진짜 쿠키는 적용 안 함 |

### 2.2 설계(객체지향 4특성·Photon ↔ Steam)
- **술래 효과 기록 하나로(#9·#18)**: `EscapeState.Slow`에 종류(`Kind`: 껌 적중·껌 웅덩이·AI 잡기)를 더하고(FormatVersion 15 → 16), 지속 시간·봉인 여부는 종류에서 파생하는 규칙 클래스(`MonsterEffectRules`)가 정한다(캡슐화). 속도는 기존 `IMonsterModifier`(다형성), 봉인은 `IsSealed(actor, now)` 하나를 모든 스킬 입구(괴물 화면)와 방장 처리기(잡기·순간이동·바주카·내려찍기)가 묻는다. 시각은 `Net.Clock` 기준 — Photon·Steam 같음.
- **철창 부수기(#10)**: 철창이 `ISlamTarget`을 구현(무지개 상자와 같은 추상화), 새 요청 `EscapeOp.CageBreak` → 처리기(방장)가 술래·거리·사이렌 발동 상태를 확인하고 `bomb.Spent`로 끝냄(새 칸 없음).
- **잡기 시간(#8)**: `GrabTiming`(선딜레이·동작·후딜레이)으로 묶고, 방장 간격 검사·AI 사라짐·화면 진행도가 같은 값을 쓴다.
- **#11·#17**: 화면 전용(상태는 이미 모두에게 공유).
- **#12·#13**: 설정값·상수.

### 2.3 담당과 순서
- **묶음 ①(작은 것)**: escape-core 먼저(`Slow.Kind`·FormatVersion 16·`IsSealed`·`EscapeOp.CageBreak`·`DecoyCatchSeconds` 파생·#13 방장 거리·#17 지붕 표시) → monster-specialist(#8 잡기 선·후딜레이, #9 괴물 스킬 입구 봉인, #18 속도)와 escape-items(#10 철창 처리기·`ISlamTarget`, #9 바주카·순간이동 처리기, #11 방향 표시, #12 SO, #13 조준) 동시(각자 worktree).
- **묶음 ②(큰 것)**: #14 리스폰(escape-core 상태 칸 → escape-items `DecoyBrain`), #16 대포 자동 조준, #15 분신술 폭탄(새 `ToolKind`·전략 클래스·연기·소리). 묶음 ① 검증 뒤 따로 계획을 보여 준다.
- 묶음마다: 커밋·푸시 → `verify.py` → PR #3 갱신 → 리뷰 1명(Sonnet, diff) → Play Mode.

### 2.4 위험
| 위험 | 대책 |
|---|---|
| FormatVersion 16 — 옛 빌드와 섞이면 | 같은 빌드만 같은 방(`Protocol`) |
| 선딜레이 동안 대상이 피하면 체감이 바뀜 | 판정 시점·범위를 시험으로 고정, Play Mode로 확인 |
| 봉인이 잡기까지 막아 껌이 너무 강해짐 | 5 s 고정(사용자 결정), 수치는 `MonsterEffectRules` 한 곳 |
| 철창을 1회에 부숨 — 사이렌이 약해짐 | 술래가 직접 와서 쳐야 함(빛기둥 표시와 함께). 사용자 결정 |

### 2.5 묶음 ① 결과(2026-12-02)
- 커밋: escape-core `b99cb0c5`(효과 종류·FormatVersion 16·`CageBreak`·`GrabTiming`·녹음기 45 m·스파이 지붕) + `994241ee`(내려찍기 봉인) · escape-items `93ddf390`(껌 표시 Kind 거르기·철창 처리기/내려찍기 대상·순간이동·바주카 봉인·사이렌 방향 표시·수색 폭탄·녹음기 조준) · monster `7cabcbc8`(잡기 선·후딜레이·잡기/돌진/내려찍기 봉인·방장 잡기 거절) · 메인 `bf652330`(내려찍기가 철창도 찾음)·`1dfaaf57`(방장 AI 잡기 봉인 거절) · 리뷰 후속 `57c9fc83` · `.meta` `df8eb743`.
- Unity: 전체 EditMode 945개 중 943 통과·새 실패 0(1dfaaf57), 후속 뒤 관련 9개 클래스 145개 중 144 통과·새 실패 0(57c9fc83). Console 오류 0.
- Play Mode(CandyForest 오프라인 술래, 씬 저장 안 함): 잡기 전체 3.43 s·AI 사라짐 3.13 s·FormatVersion 16. 껌 적중 → 1.4·3.1 s 봉인+느려짐 0.50, 4.8 s 봉인만, 6.3 s 끝(기록 지움). AI 잡기 → 4.7 s까지 느려짐만(봉인 없음), 6.2 s 끝. AI 잡기 때 발 껌 표시 없음.
- 리뷰(Sonnet 1명): High 0 · Medium 1(방장 봉인 판정이 받은 시각 기준 — 100 ms 안팎 경계, 기록만) · Low 6(AI 사라짐 시각·철창 판 단계·죽은 상수·시험 보강은 반영, 나머지 기록).
- **사용자 확인 필요**: #8 선딜레이 체감, #10 철창 내려찍기(높이·거리), #11 방향 표시 가시성, #12 수색 폭탄, #13 녹음기 조준, #17 스파이 화면(멀티).

### 2.6 묶음 ② 계획(2026-12-02 사용자 결정 QA·QB·QC, 승인)
| # | 결정 |
|---|---|
| 14 | 잡힌 AI는 지우지 않고 "죽음" 상태로 둔다. 사라진 순간(잡기 동작 끝·바주카 즉시)부터 **10 s 뒤** 같은 주인 AI로 맵 무작위 지점(사람 근처 피함)에 되살아남. 녹음기는 떨어짐. 건물 모두 가동으로 AI를 치우면 멈춤, 주인이 나가면 지움. AI 수 그대로 |
| 15 | **분신술 폭탄**(새 `ToolKind`): 던지지 않고 그 자리에서 사용 → 모두에게 "펑" 소리·연기(기존 효과 재사용), 내 AI 3마리가 새로 생겨 서로 다른 방향으로 흩어짐. 분신은 보통 AI처럼 움직이지만 **잡히면 되살아나지 않음**(QA, `Decoy.Clone` 표시 → FormatVersion 17). 1회용, 상자에서 기존 희귀 아이템 수준 확률(QB) |
| 16 | 대포가 **나타날 때** 방장이 소환 지점에서 가장 먼 맵 끝(걸어서 닿는 땅, 36방향)을 골라 대포가 그쪽을 향함. **착지 표시 없음**(QC). 타면 카메라 방향과 상관없이 그 지점으로 |

- 설계: 리스폰 시각은 `CaughtAt`에서 파생(`DecoyRespawnRules`), 분신 여부는 `Decoy.Clone` 한 칸. 대포 조준은 소환 때 `Cannon.AimYaw`·`Dest`를 채우고 탑승 요청의 방향은 무시. 분신술은 기존 전략 목록(`ToolBehaviors`)에 전략 클래스 하나 추가(다형성).
- 순서: escape-core(상태·방장 판정·새 요청) → escape-items(AI 이동·화면·새 아이템 에셋·효과) → 검증·리뷰·Play Mode·PR.

### 2.7 묶음 ② 결과(2026-12-02)
- 커밋: escape-core `a9a7cdc6`(리스폰 규칙·`Decoy.Clone`·FormatVersion 17·`SpawnClones`·`AimCannon`) · escape-items `96531a63`(분신술 폭탄 `ToolKind.CloneBomb = 17`·에셋·카탈로그 무게 3·분신 흩어짐·사라진 AI 숨김·대포 소환 연결) · 리뷰 후속 `21d6c61c`(돌린 방향에 대포가 안 놓이면 요청 방향으로) · 시험 부동소수점 수정 + `.meta` `17220c0e`.
- Unity: 전체 EditMode 968개 중 964 통과·새 실패 2(시험의 `100 + float` 반올림 — 시험 수정) → 관련 10개 클래스 174개 중 173 통과·새 실패 0(17220c0e). Console 오류 0.
- Play Mode(CandyForest 오프라인 쿠키, 씬 저장 안 함): 분신술 폭탄 → 분신 3마리(주인 = 나, 방향 120° 간격), 수십 초 뒤 21·62~70·123 m로 흩어짐, 자기 칸만 소모. 대포 → 요청 방향 24°에서 110°로 자동 조준(착지점 약 200 m), 카메라를 반대(290°)로 두고 타도 110°로 날아가 착지점 2 m 안에 내림. 리스폰 → 분신은 사라지는 즉시 지워지고 되살아나지 않음, 보통 AI는 약 10 s 뒤 새 번호로 같은 주인·가장 가까운 사람에게서 89 m에 되살아남(전체 수 유지), 사라진 동안 화면에 없음.
- 리뷰(Sonnet 1명): High 0 · Medium 2(대포 돌린 방향 설치 검사 → 반영, AI 주인의 술래 전환 → 판 도중 전환 경로 없음 확인) · Low 5(기록).
- **사용자 확인 필요**: 분신 흩어짐 체감·연기·소리, 대포 방향(벽 옆 좁은 곳), 리스폰 자리, 멀티(늦게 들어온 사람·방장 교체).

## 3. P2 계획(2026-12-02 조사·사용자 결정)

### 3.1 결정
| # | 지금 | 결정 |
|---|---|---|
| 19 | 마녀 시간에도 수리 가능, 무지개 상자 1개(열면 헬리콥터 모자), 내려찍기 3번에 부서지면 글자 알림 | 마녀 시간이 되면 **새 수리 시작 불가 + 진행 중 수리 멈춤**(가동된 건물·탈출구는 그대로). 무지개 상자 **2개**가 서로 다른 자리에 나타나고 각각 모자 1개(최대 2명 모자 탈출) → FormatVersion 17 → 18. 무지개 상자 **1.3배**(여는 거리도 비례). 부서지면 글자 알림 + **모두에게 경보음** |
| 20 | 천국 맵 상자 = 하늘 섬 4곳 × 12 = 48, 1층 큰 섬 0 | 합계 48 그대로, **1층 큰 섬 8 + 하늘 섬 4곳 × 10** |
| 21 | 일반 상자에 효과 없음 | 닫힌 상자에 반짝이는 입자 + 은은한 깜빡임 빛(모두에게), 열리면 끔. **아이템이 상자로 돌아가 다시 닫힌 상자에도 다시 켬**. 상자 1.3배, 여는 거리 2.2 → 2.9 m |
| 22 | 망치 = 스파이 상자 무작위 도구 3종 중 하나 | **망치 완전 제거**(아이템·도구 에셋·동작 클래스·들기 자세·소리 연결·카탈로그·시험). `ToolKind`의 망치 번호는 저장된 에셋 번호가 밀리지 않게 자리만 남김. 스파이 무작위 도구 = 기절총·물풍선 |
| 23 | 대기실 접착 녹음기(좌클릭 5 s)로만 녹음, 판에서는 녹음 없으면 녹음기 아이템을 못 씀 | **대기실에서 녹음하지 못한 사람만**, 판에서 녹음기 아이템을 주워 들면 그 아이템으로 5 s 녹음 가능(녹음 없는 동안 좌클릭 = 녹음). 녹음하면 그 판 끝까지 그 녹음을 씀. 대기실에서 녹음한 사람은 지금 그대로 |
| 24 | — | **빼기**(사용자: 잘못 적음) |

### 3.2 설계·순서
- **묶음 ①(코드)**: escape-core 먼저(#19 상태 v18·수리 정지·무지개 2개·크기·경보, #21 `MaterialChest` 효과·크기, #22 카탈로그·빌더의 망치 참조) → escape-items(#22 망치 동작·에셋·자세·소리·시험, #23 판에서 녹음 — `ToolUser`·`RecorderBehavior`·`VoiceRecordingSession`). 마지막에 검증·리뷰·Play Mode·PR.
- **묶음 ②(에디터)**: #20 map-specialist — `HobChestSpots`에 큰 섬 포함(8)·하늘 섬 10, 씬 다시 만들기, 도달성 검사(에디터 혼자).
- 원칙: 방장 판정, 네트워크 형식은 FormatVersion 18 외 불변, Photon 타입 금지, 시간 `Net.Clock`, Photon ↔ Steam 같은 코드.

### 3.3 묶음 ① 결과(2026-12-02)
- 커밋: escape-core `a77c707d`(마녀 시간 수리 정지·무지개 2개 v18·상자 반짝임·1.3배·카탈로그 망치) · 메인 `6525eb85`(무지개 소리 2칸·마녀 시간 수리 E 숨김) · escape-items `dcc21296`(망치 완전 제거 — `ToolKind.RemovedHammer = 0`·`SoundId` 605·606 자리 보존, 판 녹음) · 리뷰 후속 `00ee0e2c`(빛 가까운 4개) · `.meta` `08411dcd`.
- Unity: 전체 EditMode 981개 중 979 통과·새 실패 0(28955cdb), 후속 뒤 P2 시험 67개 중 66 통과·새 실패 0(08411dcd). Console 오류 0.
- Play Mode(CandyForest 오프라인 쿠키, 씬 저장 안 함): 상자 8개 모두 1.3배·반짝임 켜짐·여는 거리 2.9 m, 22 m 안 상자 1개만 빛(나머지 99~127 m는 입자만). 마녀 시간 → `RepairOpen` false, 무지개 상자 2개가 서로 다른 자리(약 160 m 떨어짐)에 1.3배로 나타남. 판 녹음 판단(녹음 없음+녹음기 = 녹음, 있음 = 붙이기), 스파이 도구 2종.
- 리뷰(Sonnet 1명): High 0 · Medium 2(빛 수 → 반영, **한 사람이 모자 두 개**를 가질 수 있음 → 사용자 결정: 모자를 든 사람도 다른 상자를 열 수 있게(거절 제거)) · Low 6(기록).
- 남은 것: 캐릭터 애니메이터의 망치 상태는 에디터에서 Rebuild Action Layers 때 지워짐(그 전에도 손 IK 무게 0). 망치 모델·아이콘·소리 파일은 참조 없음(삭제 가능, 남겨 둠).


### 3.4 묶음 ② 결과(2026-12-02)
- 커밋: map `b1488639`(`HobChestSpots` 섬별 표 — 큰 섬 8·하늘 섬 10, 큰 섬 회피 규칙) · 씬 `f9a99122`(PC 에디터 결과 바이트 그대로 — 상자 객체를 새로 만들어 YAML 번호가 다시 매겨짐).
- PC 에디터 확인: main 8 · SubMap_Almond/Chocolate/Flour/Butter 각 10.
- Unity: `Request110Tests`(모두 부서져도 도달)·`Request1122Tests`(소품 3 m)·`Request103Tests`·`EscapeTests` 117개 중 115 통과·새 실패 0·기존 실패 2.
- 판에 쓰는 상자 수 = (쿠키 + 스파이) × 8 → 5구역을 돌아가며 뽑음(32개면 구역마다 6~7, 40개면 8).
- 통과성 검사(`Check Passability`, 배치 뒤): 쿠키 76248칸 중 59506칸 도달, 막힌 빈 땅 5덩어리는 모두 섬 가장자리 모서리(큰 섬 상자 8곳은 그 밖). **술래 쪽은 `monster reached 0`·`spawns on graph … monster False`** — 상자만 옮겨 상자 탓일 가능성은 낮으나 이전과 비교하지 않음(원래부터인지 미확인, 판 시작 때 NavMesh를 다시 굽는 맵이라 에디터 검사와 다를 수 있음). 따로 조사 필요.


### 3.5 사용자 결정(2026-12-02)
- 무지개 상자 모자: 막지 않음 — **모자를 든 사람도 다른 상자를 열 수 있게** 거절을 뺌(사용자: "다른 상자도 열 수 있게").
- P3(#25~#31)와 HOB 술래 통과성 조사: 나중에.


## 4. P3 조사(2026-12-05, 담당자 3명 조사 모드 — 수정 없음)

| # | 지금 | 방안 | 담당 | 네트워크 |
|---|---|---|---|---|
| 25 순간이동 연출 | `MonsterWarpPresenter`: 출발 자리 연기(`PortalOpen` 742)+숨김 → 도착 벽장 덜컹 2 s(`ClosetRattle` 520) → 열림 0.5 s, 시간은 `MonsterWarpRules`(Lead 0.3·Rattle 2·Open 0.5·CloseAfter 3, 입력~나옴 2.8 s) | 출발 "문 열기" 단계 추가(출발 자리에 문 모델 없음 → 소리·연기로 대신 or 새 모델), 도착 덜컹 → 두드리기(노크 `SoundId` 없음 → 새 번호+소리 파일) | escape-items | 불변(`Warps.At`에서 파생), 시간 상수·시험 갱신 |
| 26 재료 건물 순간이동 위치 | 도착 = 건물별 `MonsterCloset.StandPoint`(없으면 `BuildingRepairPoint`) — 건물 안 | A 벽장 자체를 건물 밖으로(맵 데이터, map) · B 폴백만 밖으로 · C 도착 뒤 문 앞 밖으로 나오게 | escape-items(+map) | 불변 |
| 27 대포 표적음 | 술래가 타는 대포 없음(하늘·콜라 대포 모두 술래 거절). 쿠키 대포는 탑승 뒤 2.3 s 조준 구간이 이미 있음 | 조준 구간에 '띠띠띠띠'(새 `SoundId`+파일 또는 `UiTick` 반복) — 판정 영향 0 | escape-items(새 술래 대포면 escape-core 선행) | 소리만이면 불변 |
| 28 튜토리얼 안내문 | 코드만으로 대상 불확정 — 후보: 판 시작 Toast(`HudNoticeBoard` ToastTop -100, `FallWarningHud` `fallIntro` 등) | 대상 확정 뒤 위치·배경 패널·외곽선 | ui-audio(`UI/Notices`)+escape-core(문구) | 불변 |
| 29 천국맵 추락 안내문 | `FallWarningHud`: y>12 m + 가장자리 3 m면 0.2 s마다 계속 게시. 계단 영역 데이터 없음 | 테두리 = 알림판 외곽선. 계단 입구 트리거+마커(map) → 1회 게시(escape-items) | map → escape-items(+ui-audio 외곽선) | 불변 |
| 30 회전목마 천 | `CarouselModelSwap`이 `CUR_Carousel.fbx`(지붕 천 canopy 포함) 붙임, 불투명 Standard 머티리얼 하나 | 머티리얼(양면·따로) = map, 모양(천이 말을 덮음) = art가 FBX 수정 | map/art | 불변 |
| 31 Tab X 표시 | `PlayerListHud`: 이름·나·역할만 | `RoomState.IsBroken`(+`DeathCause`)·`HasLeftMap`으로 줄에 X — 새 상태 칸 불필요 | escape-core | 불변 |
| HOB 술래 통과성 | `MapPassabilityCheck`는 NavMesh가 아니라 격자 캡슐 검사, 술래 반지름 1.8 m(실제 이동 캡슐 0.31 m) | 오경보 가능성 큼 → Play Mode로 술래가 방을 나가는지 확인, 맞으면 도구 반지름·문 처리 조정 | map | 불변 |

### 4.1 사용자 결정(2026-12-05)
- #25: 출발 = 문 여는 소리+연기로 사라짐(문 모델 없음), 도착 = 덜컹 대신 **새 노크 소리**. 전체 시간 약 0.5 s 늘어도 됨.
- #26: **벽장(도착 지점)을 재료 건물 밖으로** 옮김(맵마다, map-specialist).
- #27: "술래 대포" = **술래 바주카포**(`BazookaSkill`). **발사 키 → 2 s 띠띠띠띠(주변 3D) → 발사**, 그동안 조준 방향은 바꿀 수 있고 조준을 풀면 취소.
- #28: 판 시작 위쪽 안내(Toast 줄) 전부 — 조금 아래로, 반투명 검은 배경·테두리·글자 외곽선.
- #29: 계단 입구 트리거를 새로 넣고 **판당 처음 1회**만 안내, 가장자리 연속 경고는 없앰. 검은 테두리.
- #30: 에디터에서 직접 확인 → 머티리얼이면 map-specialist, 모델이면 art-specialist.
- #31: **죽은 사람 모두(괴물·마녀·거대 괴물·추락·바주카 — `IsBroken`) 줄에 빨간 X**, 탈출자 표시 없음(사용자 재확인: "추락이나 바주카 등 죽은 사람들은 X야 무조건").
- HOB 술래 통과성: Play Mode로 술래가 방을 나가는지 확인(메인 세션) → 오경보면 검사 도구 반지름 조정(map).

### 4.2 계획(승인 대기)
| 단계 | 담당 | 일 | 비고 |
|---|---|---|---|
| A1 | map-specialist | #29 계단 입구 마커 컴포넌트(`Escape/Map/` 작은 MonoBehaviour)+HOB 빌더가 `Stairs_N` 입구에 트리거 배치 | 코드 먼저(작업 공간 A) |
| A2 | escape-items | #25 `MonsterWarpRules`/`MonsterWarpPresenter` 단계 추가 · #27 `BazookaSkill` 2 s 충전(다른 화면에 경고음을 들려주려면 `BzAim`처럼 플레이어 속성 하나 — 필요 시 형식 추가를 보고) · #29 `FallWarningHud` 마커 진입 판당 1회 | 작업 공간 B, A1 뒤 #29 |
| A3 | ui-audio-specialist | #28 `HudNoticeBoard` Toast 줄 위치·배경·테두리·외곽선, #29 경고 줄 검은 테두리, 노크·충전 경고음 `SoundId`·카탈로그(프로젝트 안 기존 소리로 만듦) | 작업 공간 C, `SoundId` 번호를 A2에 먼저 알림 |
| A4 | escape-core | #31 `PlayerListHud` X(순수 계산 분리·시험), `EscapeTextsSO` 칸 | 작업 공간 D |
| B | map-specialist(에디터, 한 명) | #26 맵마다 벽장 건물 밖으로 · #29 HOB 빌더 다시 실행 · #30 회전목마 확인·머티리얼 | 메인 세션 합치기·푸시 뒤, 검증과 겹치지 않게 |
| C | 메인 | 합치기 → 푸시 → `verify.py`(PC 받아오기) → Play Mode(순간이동·바주카·추락 안내·Tab X·HOB 술래) → PR → 리뷰 1명(Sonnet) | |

### 4.3 코드 단계 결과(2026-12-05)
- 커밋: map `05379422`(계단 입구 트리거 — 천국맵 `Stairs_N`은 다리 제거로 안 만들어져 섬마다 나선 경사로 `Ramp_*` 입구 4곳) · ui-audio `77e83a4e`(알림 줄 판·테두리·외곽선, Toast -150·경고 -350, 소리 526·527) · escape-items `85493ae7`(#25·#27 — 플레이어 속성 `BzChg` 추가·#29) · escape-core `a5b512e9`(#31, `EscapeState` 주석).
- 작업 공간(worktree)은 저장소가 커서 디스크 한도로 만들 수 없음 → 한 명씩 차례로.
- Unity(a5b512e9): 컴파일 ✅ · Console 오류 0 · EditMode 991개 중 987 통과 · 새 실패 2(`Request1202P1Tests.RainbowHit_RejectedWhileSealed`·`Request1202P2Tests.RainbowHit_RejectsUnplacedOrOutOfRangeBox`) — 이번 변경과 무관한 기존 문제(`RainbowHitHandler.cs:21` `Net.Clock.Time` → 방 밖 EditMode에서 Photon 시계 null, 순서 의존). 별도 수정 필요(escape-core).
- 남은 것: 에디터 단계 B(#26 벽장 밖으로·HOB 빌더 다시 실행·#30 회전목마) → Play Mode.

### 4.4 리뷰·에디터 단계·Play Mode 결과(2026-12-05)
- PR #4(Draft). 코드 리뷰(Sonnet 1명): High 0 · Medium 3 · Low 5 → 후속 `ed5e5bb3`(계단 안내가 녹음기 경고를 지우지 않음, 바주카 충전 중 판이 끝나면 취소, 순간이동 문 소리 캐릭터 대기, `KnockOffsets` 읽기 전용) — 리뷰 생략(작은 후속), 관련 시험 99개 중 98 통과·새 실패 0.
- 에디터 단계(map-specialist): 빌더 `d4db0d02` + PC 씬 5개 바이트 그대로 `79dd4124`. 벽장 26곳 앞문 바깥(통과성 수치 전후 같음, 카니발 Q2만 문에서 약 18 m). 천국맵 경사로 4곳 `StairEntry`. 회전목마 = `COL_Carousel` 충돌 껍데기 렌더러가 기본 재질로 덮음 → 제거(모델 문제 아님).
- Unity(79dd4124): 컴파일 ✅ · Console 0 · EditMode 991개 중 986 통과 · 새 실패 3 = `RainbowHit` 2개(기존, §4.3) + `ChocolateFactoryMapTests.Passability_ReportIsCleanForAllBodies` — 시험이 PC 캐시 `Temp/ChocolateFactory_Passability.txt`만 읽는데 에디터 단계에서 검사를 다시 돌려 캐시가 새로 써지며 원래부터 있던 ISSUES가 드러남(벽장 옮기기 전후 같은 결과, 5번째 건물 안을 술래 반지름 1.8 m로 재는 검사 도구 한계). 수정은 승인 필요(map — `CheckPassability`가 `Building_Q5` 안을 실내 검사로).
- Play Mode(HeavenOfBakery 오프라인 쿠키, Photon, 씬 저장 안 함): `StairEntryMarker` 4개, 쿠키가 Ramp_N 입구에 들어가면 경고 줄에 "⚠ 떨어지면 부서져요"가 한 번 뜨고(`stairShown`) 4 s 뒤 내려감, 경고 줄 -350·Toast -150, 검은 반투명 판·테두리·외곽선 글자 확인(캡처). Console 오류 0. 시험 주행 도구(`MapPlaytestDriver`)는 천국맵에서 격자 길을 못 찾아(술래·쿠키 모두 no path) 술래 이동은 Play Mode로 확인하지 못함 — 술래 통과성 0은 검사 격자(반지름 1.8 m, 실제 이동 캡슐 0.31 m)가 스폰 칸에 서지 못하는 것 — 도구 오경보 가능성이 크나 실제 판에서 술래가 방을 나가는지는 아직 확인 못 함(사용자 시험 항목).
- Play Mode로 못 본 것(사용자·두 대 시험): 순간이동 문 소리·노크, 바주카 충전 경고음·다른 화면 동기, Tab X 화면, 새 소리 청취.
- 결정 대기: ① `P90MapSetup`(escape-core) 벽장 배치 메뉴를 건물 밖 기준으로 고칠지 ② 초콜릿 통과성 검사 도구 수정 ③ `RainbowHit` 시험 2개 시계 수정(escape-core).

### 4.5 후속 ①②③ + 알림 UI A안(2026-12-05, 사용자 "1, 2, 3 전부 고쳐줘" + "눈이 아파" → A 나무 알림판, create-ui)
- 커밋: `b3fc1f6b`(escape-core — `P90MapSetup`은 이미 있는 벽장을 그대로 두고 새 벽장을 앞문 바깥에 놓음, `ClosetSpotRules`+시험; `RainbowHitHandler`가 `IEscapeHost.Now`를 읽음, 실행 중엔 `Net.Clock.Time`과 같음), `09485cb6`(map — `CheckPassability`가 B5를 실내(r 0.9)로 잼, `BuildingFootprint`+시험), `ea6da704`(ui-audio — 나무 알림판 A안), `f0f2ac5e`(ui-audio — 시험 어셈블리 TMP 참조 없이 `NoticeRow.UsesHudFont`, CS0012 수정).
- Unity(f0f2ac5e): 컴파일 ✅ · Console 0 · EditMode 1004개 중 1001 통과 · 새 실패 1 = `ChocolateFactoryMapTests.Passability_ReportIsCleanForAllBodies`(RainbowHit 2개 해결). 창고 문 시험은 열린 씬(HeavenOfBakery)에 걸려 실패 → 빈 씬에서 통과(시험이 열린 씬과 분리 안 됨).
- Play Mode: 나무 알림판 3줄·긴 글·경고성 표식·경고 줄·짧은 글 캡처 2회 확인, Console 0.
- 리뷰(새 리뷰어 3명, Sonnet): High 0 · Medium 1(`BuildingFootprint.Contains` 높이 무시) · Low 9 → PR #4 리뷰 6204551111.
- 초콜릿 통과성 조사(map, 읽기만): (0,−81) B5 경사판 아래 빈 공간 = `MapPassabilityCheck.Flood`가 판을 뚫고 떨어짐(도구); (−5,−80)·(4,−79) B5 난간 윗면(Thin, Play Mode 확인 필요 — 막이 `MeshyBuildingSetup`); (−101,48)·(−53,69) 계단 앞 골목(r 0.9는 들어감 — 검사 기준 한계, `CheckPassability`에서 계단 앞을 r 0.9 영역으로); Wide 몸은 B5 방에 못 감(셸 턱 0.1~0.2 m, 경사판 올리기).
- 결정 대기: 위 초콜릿 수정(공용 도구 + B5 프리팹) 진행 여부, 창고 문 시험 빈 씬 분리, 다른 처리기 `Host.Now` 이전.

### 4.6 초콜릿 공장 통과성 마무리(2026-12-05, 사용자 "둘 다 진행해줘" = (a) 검사 도구 + (b) B5 프리팹)
- 커밋: `101ab017`(map — `MapPassabilityCheck.LandsAbove` 판 뚫고 떨어지기 막기, `StairFoot` 계단 발 앞 r 0.9, `BuildingFootprint` `floorY`, 새 메뉴 `RampGuardAll` — 막이 `COL_RampSideGuard_L/R`·셸이 솟은 건물만 경사판 0.2 m(바깥 이동)·`COL_RampSillFill`), `bfdaeec0`(씬 3개 PC 바이트 그대로), `c1b66659`(리뷰 후속: 다시 돌려도 같은 결과 `LiftedGap`, 이중 상승 막기, 막이 안 빈 땅 경고), `fde3ef06`(주석), `332953c4`(빵집 Q5 받침대 다시 채움, PC 바이트 그대로).
- 결과: 초콜릿 공장 `CheckPassability` 10/10 CLEAN. Unity(332953c4) 컴파일 ✅ · Console 0 · EditMode 1005개 중 1003 통과 · 새 실패 0(기존 2). 중간 실패 `Request103Tests.HobPlinths_NoSunkCellsLeft_AndGapsClosed`는 Q5 받침대 다시 채우기로 해결(시험 그대로).
- 리뷰(Sonnet 1명): High 0 · Medium 1 · Low 3 → 3건 반영(리뷰 생략 — 작은 후속). PR #4 리뷰 6204947421, PR Draft 해제.
- Play Mode: 초콜릿 공장 쿠키가 B5 앞까지 93 m 도착, Console 0. 경사판 오르기는 시험 주행 격자가 이어지지 않아 확인 못 함(사용자 시험 항목).
- 남은 것: 빵집은 메뉴 뒤 Q5 받침대 다시 채우기 필요, PC `NotoSansKR SDF.asset` 자동 변경(가져오지 않음), 진저브레드·빵집 통과성 전후 비교 없음.

### 4.7 진저브레드·천국맵 맵 전용 통과성 검사(2026-12-05, 사용자 "여기도 검사가 필요해보여")
- 조사(map, 읽기만): 천국맵 술래 도달 0은 `MapPassabilityCheck.Flood`가 스폰 칸에 못 서면 `return seen`으로 출발점(`MonsterSeeds`)을 버리는 도구 결함. 진저브레드는 지하(y −36, r 108) 때문에 격자 ±120 필요, `COL_StairRamp`(43°)가 걷는 면으로 인정 안 돼 쿠키가 지하에 못 감 + 탑 계단 끝–다리 0.5~0.7 m 틈, `Covered`가 지하를 덮인 곳으로 셈, 지상 Q2·Q3 실내는 r 0.9로 따로, 수리 자리는 Stand 점. 천국맵 격자 ±262, Q5 = B5(`FifthFootprint` 재사용), Q1~Q4 발자국 새로.
- 사용자 결정: ① 진저브레드 탑 계단 틈은 **맵에서 메움** ② 천국맵 술래 스폰은 그대로, **검사에서 정자 문 밖 출발점을 스폰으로 인정** ③ 울타리 밖·1칸 난간 윗면은 **검사에서 빼고**, 판별 안 된 묶음(하늘 섬 등)은 하나씩 확인해 목록 보고.
- 계획: `MapPassabilityCheck`(출발점 결함·밟은 계단·`Covered` 한계·`gridCell`, 기존 세 맵 재확인) → 공용 도구로 옮기기(`FifthFootprint`·`MoveRepairToStand` 등) → `GingerbreadVillageMapBuilder`·`HeavenOfBakeryMapBuilder`.`CheckPassability` → `GingerbreadVillageMapTests`·새 `HeavenOfBakeryMapTests` 통과성 시험.
- 코드·씬 1차: `bc2be391`(검사 도구 확장·두 맵 `CheckPassability`·시험 2개) · `e104c50f`(진저브레드 계단 틈, PC 바이트 그대로). Unity(e104c50f) 1007개 중 1003 통과 · 새 실패 = 두 맵 통과성 시험(예상). 리뷰(Sonnet 1명) Medium 2(`ConcaveSlack` 전역 적용, 천국 `IgnorePocket` 높이 제한 없음).
- 사용자 결정 2차(2026-12-05): 천국 탈출구 **5.6 m**, 화단·덤불 **충돌체 빼기**(바나나 나무·수레·노점 유지), 쿠키만 가는 틈은 **보이지 않는 상자**(`PassabilityGapFill`, 건물 안 제외).
- 사용자 결정 3차(2026-12-06): 방앗간 자루 옮기기 → 효과 없어 되돌림(원인은 방 출발점이 두 겹 껍데기 틈) → **방 출발점을 홀 안으로**(`HallSeed`) + 껍데기 틈 막기(`FillShellGaps`); 천국 건물 안 쿠키 전용 칸은 **숨는 곳으로 인정**, 건물별 기준값(Q1 185·Q2 345·Q3 146·Q4 123·Q5 277·(none) 0)보다 늘면 실패(`Passability_InteriorHidingCellsDoNotGrow`).
- 커밋: `b88c03d0`·`bd243a9e`(리뷰 Medium 2 — 오르는 비탈 근처에서만 `ConcaveSlack`, 섬 테두리·아래 턱만 무시 / 탈출구·장식·틈 상자) → `9ead3831`·`e270dc49`(keepClear 2 m, 경사로·문 2.5 m 제외, 대각선 비탈 탐지, 건물 안 기준값 시험) → `71e4c0f7`·`3936ad64`(Q3 홀 출발점, 껍데기 틈, 문 경계상자 거리·꺼진 문 포함, 시험 보강). 씬·NavMesh는 모두 PC 바이트 그대로(SHA-256 확인).
- 결과: 진저브레드 10/10 CLEAN(틈 상자 998) · 천국 맵 전체 5/5 + 건물 안 5/5 CLEAN(틈 상자 약 2,090) · 초콜릿 10/10 CLEAN · 사탕숲·카니발 ISSUES(범위 밖, 수치만 기록). 진저브레드 "술래 18,663"은 잘린 숫자 오독(실제 184,555). 천국 Wide 58%는 하늘 섬 y≈41 숨은 층 → 상자로 막음. CHEST_Slot_02는 씬에서만 (−59,0,−13)으로 옮김(빌더 코드 없음).
- 남은 위험: 보이지 않는 상자 약 3,000개가 투명 벽처럼 느껴질 수 있고 장식이 부서져도 남음(Play Mode·사용자 확인 필요). 천국 decoy NavMesh hideSpots 0(전 값 비교 못 함).

### 4.8 main 병합과 다음 작업 메모(2026-12-06)
- PR #4 main 병합(`4776bd87`, 내용 = `ac40a59f`). 리뷰 스레드 11개 모두 근거 답글 후 해결, 마지막 Low 3건은 `b316bada`·`ac40a59f`, 전체 EditMode 1012개 중 1010 통과(기존 실패 2).
- `프로젝트 리소스/피드백.txt`는 사용자의 개인 메모 — 커밋·작업하지 않음, 사용자가 확정해 알려 줄 때만 반영(사용자 정정 2026-12-06). 참고로 메모 26번 '텔포 토도도동'의 원인은 `MonsterWarpKnock.wav` 한 번에 두드림 3번 × 2회 재생(조사만 함).
- 남은 사용자 확인: 순간이동 문 소리·노크, 바주카 충전음(두 대), Tab X, 보이지 않는 틈 상자 느낌, 5번째 건물 경사판, 새 소리 음량. 다음 작업 후보: 사탕숲·카니발 통과성, `CHEST_Slot_02` 빌더 반영, 다른 처리기 `Host.Now` 이전.

## 5. Request1206 — 천국 버터 공장·술래 문 z-fighting·순간이동 출발 문(2026-12-06)

### 5.1 조사(map·escape-items, 읽기만)
- 버터 섬 `Building_Q5`(B5, `B5_HeavenOfBakery.fbx`/프리팹, `MeshyBuildingSetup`·`FifthBuildingTool`·`FifthInteriorLayout`): ① 문 안 흰 판 = 겉 메시 submesh 1(`M_HQ_Cream`) tri 35·36, 렌더 전용(카니발·초콜릿 B5에도 같은 판) ② 계단 첫 디딤판이 앞벽에서 0.4 m, 난간이 앞벽부터, 오른쪽 문짝이 열리면 폭 약 0.87 m ③ z-fighting: 문지방(통로 바닥 vs 실내 바닥 0 mm), 선반 두 개 0~7 mm, 계단 메시 안쪽(원본).
- 술래 문: 해치형 벽장(모든 맵)을 바닥 타일이 3~28 mm 뚫음(빵집 섬·사탕숲 Q5 심함), 진저브레드 `Elevator_Top` Glow·`DoorGlow_0~3`이 술래방 바닥과 4~10 mm, 옷장형 벽장 FBX 안쪽(낮음, 이번 제외).
- 순간이동: 출발 문 = 씬 벽장(`MonsterCloset`) 복제 재사용, 걷기 클립 없음 → 잠금 중 Walk 허용(monster), 형식 변경 없음(`At`만). 기존 위험: 순간이동 중 좌클릭 잡기 가능성(`MonsterGrabKillTrigger`가 `WarpLockedUntil`을 안 봄).

### 5.2 사용자 결정(2026-12-06)
- 흰 판·문지방: B5 겉 메시 사본에서 지움(3개 맵 B5 모두).
- 계단: **뒤로 밀기(첫 디딤판 2.3 m 뒤, 30°) + 실내 동쪽 넓히기**(숨는 칸 기준값·수리 자리 다시 잼).
- 순간이동 출발: **완전하게** — 솟음 0.4 → 열림 0.3(문 소리) → 걸어 들어감 0.6 → 사라짐(문 닫힘·내려감), 출발 1.3 s, 전체 잠금 3.8 s, 노크 2 s 그대로. 키는 **T 그대로**. 순간이동 중 잡기 막기 포함.
- 해치 z-fighting: **벽장 자리 타일 비우기**. 진저브레드 빛 판은 띄움.

### 5.3 순서
map 코드(B5 메시 사본·계단·실내·선반·빛 판·타일 비우기) → escape-core(`P90MapSetup` 타일 비우기 필요 시) → escape-items(출발 문 연출·시험 시각) → monster(잠금 중 걷기·잡기 막기) → map 에디터(프리팹·씬·NavMesh·통과성) → 메인(합치기·검증·Play Mode·PR·리뷰).
