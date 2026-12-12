# Request1212Plan — 스토브·스팀 동시 출시: 스토어별 빌드와 Photon 출시 품질

## 0. 결정(사용자, 2026-12-12)
- 등급 심의는 스토브에서 받고, **스토브와 스팀에 동시에 출시**한다.
- **크로스플레이 없음(B안)**: 스팀판은 지금처럼 Steam 네트워크(`SteamBackend`), 스토브판은 Photon(`PhotonBackend`)을 쓴다. 각 스토어 유저끼리만 매칭된다.
- 그래서 두 방식을 **모두 출시 품질로** 유지하고 시험한다. 지금까지 "개발 빌드 한정"으로 낮춰 보던 Photon 쪽 문제를 출시 문제로 다시 본다.

## 1. 지금 상태(조사 사실, 2026-12-12 net-specialist 조사 2회 + 메인 세션 확인)
- 게임 코드는 `Net` 공용 층만 쓴다. `Net/`·`PhotonOnly/` 밖 Photon 코드 0줄(`NetLayerTests.PhotonAllowed` 빈 목록).
- PC 빌드 정의(`ProjectSettings` Standalone)에 `NET_PHOTON`·`NET_STEAM`·`STEAMWORKS_NET`이 함께 있다. 빌드 전용 도구(`BuildPipeline.BuildPlayer`·빌드 프로필)는 없다. 빌드는 에디터 Build Settings로 손으로 만든다. Unity 6000.0.58f2.
- `NetBackendFactory.BuildDefault`: 출시 빌드 = Steam(`NET_STEAM`이 있으면), 에디터·개발 빌드 = Photon.
- **스토브판에 Steam이 들어가면 안 되는 이유**: `SteamBackendRegistration.cs:24-25`가 출시 빌드에서 실제 앱 ID면 `SteamAPI.RestartAppIfNecessary`를 불러, 스토브에서 실행해도 게임을 끄고 Steam으로 다시 실행하려 한다.
- Photon 설정(`PhotonServerSettings`): 앱 ID 있음, `AppVersion`·`FixedRegion` 비어 있음.
- Photon과 Steam 차이(기능별 비교 표는 이 대화의 net-specialist 보고 — 요지):
  - 같음: 방장 판정, 늦게 들어온 사람, RPC 보류·버림 규칙, 개체 생성·위치 동기화
  - 다름(영향 있음): 방장 교체 경로(`ClaimHost`), 공유 상태(서버 방 속성 vs 방장 복제), 씬 이동(PUN 자동 따라가기), 시계, 음성 유령 규칙, 보안
- 시험: `LocalBackend`가 Steam과 같은 부품(`ReplicatedState`·`ReplicatedSceneSync`)을 써서 EditMode 시험은 사실상 Steam 쪽만 덮는다. Photon 전용 경로(`PhotonState`·`PhotonSceneSync`·`ClaimHost`)는 시험이 이름 확인뿐이다.
- "쓰고 바로 읽기" 전수 점검(49곳): A 7 · B 28 · C 6 · D 8. Photon에서 방장 본인만 한 박자(RTT) 늦는 곳 4가지, 모두 Low(§3 S2-b).
- Photon 보안: `AuditFixPlan.md` S-01~S-15(2026-10, Photon 주력 시절)에서 방장 회수·속성 감시·복구를 넣었다. 그 뒤(§115 Steam 전환, Request1127·1202·1206~1211) 더한 키·기능에 같은 방어가 걸렸는지는 확인하지 않았다. `RoomPropertyGuard.WrittenByMaster`를 쓰는 곳은 2곳(지역 이동·결과 화면).

## 2. 범위 밖
- 크로스플레이, 스토어 사이 친구·초대.
- 스팀판 네트워크 방식 변경(지금 그대로).

## 3. 단계(승인 대기)
| 단계 | 담당 | 일 | 비고 |
|---|---|---|---|
| S1 스토어별 빌드 | net-specialist(빌드 도구 `Editor/Net`) · harness-specialist(빌드 검사) | 스팀판·스토브판 빌드를 따로 만드는 방법. Unity 6 빌드 프로필(프로필별 정의) 또는 에디터 빌드 메뉴 중 고른다. 스토브판 = `NET_PHOTON`만(`NET_STEAM`·`STEAMWORKS_NET` 없음), `steam_appid.txt`·Steamworks 네이티브 DLL 빼기, 기본 방식 Photon. 스팀판 = 지금과 같음(Photon을 넣을지 뺄지 결정 Q4). 빌드 결과에 Steam 파일이 섞이지 않았는지 확인하는 검사 | 코드 먼저 |
| S2-a Photon 보안 재점검 | net-specialist(조사 → 수정) | S-01~S-15 방어가 §115 이후 새 방 키·플레이어 키·이벤트에도 걸리는지 전수 확인. 빠진 키는 감시·복구 대상에 더하거나 방장 확인(`WrittenByMaster`)을 붙인다 | 조사 결과 보고 → 수정 계획 다시 승인 |
| S2-b 방장 본인 늦게 읽기 4건 | escape-items·escape-core(인벤토리 칸) · ui-audio·net(쿠키 선택) · monster(거대 괴물 사망 이유) · escape-items(녹음기) | 방장 본인 요청이면 로컬 값이나 장부 기댓값(`AuthorityProps.ExpectedPlayer`)을 쓴다 | 작은 수정 |
| S2-c Photon 음성 유령 규칙 | net-specialist(`PhotonOnly/PhotonVoiceService`, `Core/VoiceChat`) | Steam처럼 보내는 쪽부터 유령 목소리를 산 사람에게 보내지 않는다. 번호 짝 찾기 전(`Slot = -1`)에도 막는다 | |
| S2-d Photon 설정·작은 것 | net-specialist | `PublishUserId` 켜기, `AppVersion`을 빌드 버전과 맞추기, 지역(Q3), `EscapeState` 실제 크기 재기(Photon 메시지 한도) | |
| S3-a Photon 시험 보강 | net-specialist | Photon 전용 경로를 덮는 EditMode 시험(PUN 오프라인 방 등으로 가능한 범위) | |
| S3-b 두 PC 시험 | 사용자 + 메인 세션(MCP) | Photon 체크리스트 9개(아래 §4) + 스팀판 회귀(지금 5인 시험 범위) | 출시 전 필수 |
| S4-a Steam 연결 끊김 감지 | net-specialist | Steam 연결 자체가 끊겨도 `LobbyMembership`이 "나 자신이 빠짐"을 알아채고 `Left`를 낸다 | 스팀판 출시 문제 |
| S4-b 스토브 SDK | (Q1 답 뒤 결정 — 새 담당 채용 가능) | 로그인·구매 확인 등 스토브 PC SDK 연동이 필수인지에 따라 | |
| S4-c 출시 직전 | 메인 세션 지시 → 각 담당 | 최소 인원 4명으로 되돌리기(Request1127 14부), 실제 Steam 앱 ID(`SteamBackend.AppId`·`steam_appid.txt`), 라이선스 표기(Steamworks.NET·Photon) | |

## 4. Photon 두 PC 체크리스트(S3-b)
1. `-net photon`으로 실행, 두 PC 빌드 버전(`Application.version`) 같음
2. 4인 판: 방 만들기 → 목록 → 참가 → 시작, 손님이 맵으로 따라 들어옴, 도착 대기 문구
3. 판 도중 방장 강제 종료: 새 방장 이어받기, `EscapeAuthority` 이어받기, 방장 다툼 로그 없음
4. 판 도중 세 번째 사람 참가: 개체·탈출 상태·음성 번호 짝
5. 결과 뒤 "먼저 대기실로"(G9): 방장 다툼 없음
6. 지역 이동, 대기실 복귀 뒤 방 다시 열림(`RoundStateResetter`)
7. 유령 음성 규칙과 근접 음량
8. 한 PC 창 두 개(`KeepAliveInBackground`), 강퇴(`ForceDisconnect`)
9. Console에서 `PhotonRoomPropertyGuard.RestoredCount`가 정상 플레이 중 0

## 5. 사용자에게 물을 것
- Q1 스토브 PC SDK(로그인·소유 확인·업적 등) 연동이 입점에 필수인가? 출시 일정은?
- Q2 Photon 요금제(동시 접속 수)는 누가 준비하나? 예상 동시 접속은?
- Q3 스토브판 Photon 지역: 한국(kr) 하나로 고정할지, 지금처럼 고를 수 있게 둘지
- Q4 스팀판 빌드에도 Photon을 남길지(개발·비상용) 뺄지. 빼면 스팀판이 더 가볍고 단순해진다.

## 6. 위험
- 두 방식을 출시 품질로 유지하므로 기능을 더할 때마다 두 방식에서 시험해야 한다. 자동 시험이 Steam 쪽만 덮는 지금 구조에서는 Photon 회귀를 놓치기 쉽다(S3-a로 줄임).
- Photon은 조작된 클라이언트가 방장인 동안은 막을 수 없다(`AuditFixPlan` §1 방어의 한계). 출시 뒤 신고·로그로 대응할 방법이 필요할 수 있다.
