## 프로젝트 루트 규칙

- GitHub 저장소의 최상위 폴더를 전체 프로젝트 루트로 간주한다.
- Unity 프로젝트는 TagOfChaos/ 내부에 존재한다.
- FBX, 게임 규칙, 기획 문서, 작업 목록 등은 저장소 루트의 관련 폴더에서 관리한다.
- Unity 관련 코드를 수정할 때는 TagOfChaos/ 내부를 기준으로 작업한다.
- 리소스 및 기획 자료를 확인할 때는 저장소 루트 전체를 탐색한다.
- Unity 프로젝트 루트와 GitHub 저장소 루트를 혼동하지 않는다.

## 폴더 규칙

| 분류 | 경로 |
|---|---|
| Scripts | `Assets/02. Scripts/{도메인}/` |
| SO | `Assets/03. SO/{도메인}/` |
| Prefabs | `Assets/04. Prefabs/` |
| UI 프리팹 | `Resources/UI/{Popup|Scene|Tab}/{클래스명}` |
| 유닛 SO | `Assets/03. SO/Unit/{등급}Star/{UnitId}.asset` |
| 전역 SO | `Assets/Resources/GameSettings` |
| 에디터 | `Assets/Editor/` |

## 반드시 지켜야할 점
- 주석 제외 한글 사용 금지
- OOP 기반 설계
- 계획부터 말하고 승인 받은 후에 작업 진행
- 최적화를 고려한 코드 작성

## 네트워크 코드 규칙(나중에 Steam P2P로 옮길 때 대비 — `Plan.md/Request1009Plan.md` §114)
새로 짜거나 크게 고치는 네트워크 코드에 적용한다. 기존 코드는 이 규칙 때문에 바꾸지 않는다(정리는 지시가 있을 때만).
1. 쓰는 사람은 하나 — 새 상태는 방장만 쓰고, 남의 플레이어 속성을 새로 쓰지 않는다.
2. Photon 타입(`Hashtable`·`Player`·`PhotonStream`)을 게임 로직에 흘리지 않는다 — 숫자 ID·구조체·`byte[]`로 주고받고, Photon 변환은 보내는 곳 한 군데에서만.
3. 플레이어는 우리 ID로 — `ActorNumber`를 직접 퍼뜨리지 않고 변환은 한 곳에서.
4. 새 `PhotonView`·`[PunRPC]`를 늘리지 않는다 — 이미 있는 통로(`NetworkTransformSync`, `EscapeRequest`·`EscapeNotice` 이벤트)를 쓴다.
5. Photon만의 기능(이벤트 캐시, `OpRemoveCompleteCache`, 지역 이동, `SetMasterClient`의 서버 판단)에 새로 기대지 않는다.
6. 상태를 통째로 자주 보내지 않는다 — "바뀐 것만 보내는 알림 + 필요할 때 전체 스냅숏"으로 나눈다.
7. 새 기능마다 늦게 들어온 사람이 상태를 받는 방법과 방장이 바뀔 때 이어받는 방법을 계획에 적는다.
- 공용 시계·방장 여부는 새 코드에서 `NetAuthority`(`Core/NetAuthority.cs`)를 거친다.