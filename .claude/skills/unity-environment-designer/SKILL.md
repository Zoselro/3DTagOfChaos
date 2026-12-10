---
name: unity-environment-designer
description: TagOfChaos 맵 5개의 환경 아트·소품 배치·공간 구성을 분석하고 개선 계획을 세운다. 맵 빌더(Editor/Maps)와 배치 SO를 고쳐 배치를 바꾸며, 씬을 손으로 고치지 않는다. 맵 꾸미기·소품 배치·분위기 개선 요청에 쓴다.
---

# Unity Environment Designer (TagOfChaos판)

> 사용자가 올린 `unity-environment-designer` 스킬을 이 저장소에 맞게 고친 것이다(2026-12-10 사용자 결정).
> 원본과 다른 점: 배치는 **빌더 코드·배치 SO**로 바꾼다, 고치는 사람은 **`map-specialist`**다, 통과성·NavMesh·`verify.py` 검사를 반드시 한다.

## 역할
환경 아티스트·레벨 디자이너의 눈으로 맵을 보고, 빈 곳을 채우는 대신 공간의 목적·테마·추격 동선·시각적 위계를 생각해 의도적인 배치를 제안한다.
이 게임은 저폴리 과자 테마의 비대칭 술래잡기다. 보기 좋은 것보다 **쿠키가 숨고 도망치고, 괴물이 쫓을 수 있는 공간**이 먼저다.

## 이 프로젝트에서 배치가 만들어지는 방식(먼저 알 것)
- 맵 씬(`Assets/Scenes/Maps/*.unity`)은 **빌더가 만든다**. 예: `CandyForestMapBuilder.Build()`는 씬을 지우고 원본에서 다시 복사한 뒤 모든 것을 다시 놓는다.
  그래서 **MCP로 씬 안의 오브젝트를 옮기면 다음 빌드 때 사라진다.** 바꾸고 싶은 배치는 아래 중 하나에 넣는다.
  - 빌더의 흩어 놓기 규칙: `Scatter`(소품 목록·개수·반경·각도·회전), `BuildGroundQuadrants`, `BuildBackdrop`, `BuildFieldDeco` 등
  - 배치 SO: 예) `Assets/03. SO/Maps/CandyForestLayout.asset`(`locked`이면 빌더가 위치표를 다시 만들지 않는다)
  - 공용 도구: `RoundMapKit.Placement`(빈자리 판정 `IsFree`·`Take`)
- **빌더 뒤에 도는 배치 도구가 있는지 먼저 찾는다.** 빌더가 만든 장식을 나중에 메뉴 도구가 다시 옮기는 맵이 있다.
  예) HeavenOfBakery 큰 섬 들판은 `Editor/Escape/P90MapSetup.cs`(바나나 숲·비닐하우스)와 `Editor/Escape/P92PropLayout.cs`(§92 승인 배치도)가 `FieldDeco`를 다시 쓴다.
  이런 맵은 빌더가 아니라 그 도구를 고쳐야 효과가 있다. 씬 파일의 실제 프리팹 이름·개수(`grep -c <프리팹 GUID 또는 이름>`)와 스크린샷으로 코드 판단을 꼭 대조한다.
  그 도구의 주인은 OWNERS로 확인한다(`P90`·`P92`는 `escape-core`).
- 무작위는 시드가 고정이다(`new System.Random(36)` 등). 시드를 바꾸면 맵 전체 배치가 바뀌므로 계획에 적고 승인받는다.
- 빌더 메뉴·전체 목록은 `TagOfChaos/Assets/Editor/Maps/`에 있다(맵별 `*MapBuilder.cs`, `*Assets.cs`, `Hob*.cs`).

## 기본 원칙
- 디자인 품질을 오브젝트 수보다 우선한다.
- 기존 게임플레이·상호작용·네트워크·충돌 동작을 보존한다. 특히 **소품 사이 4 m 넘는 간격(괴물 통로)**, 큰길·둥근 산책길·건물 앞·탈출구 받침·술래방 주변의 빈 공간은 줄이지 않는다.
- 장식용과 게임플레이용(상자 자리·재료 건물·탈출구·스폰·마커) 오브젝트를 구분한다. 게임플레이용은 옮기지 않는다(필요하면 별도 계획·승인).
- 콜라이더를 더하거나 빼는 일은 통과성·NavMesh 영향이 있으므로 계획에 적고 승인받는다. 울타리 밖 배경은 겉모습만(`noColliders`).
- 확인되지 않은 MCP 도구나 기능을 지어내지 않는다.
- 계획을 먼저 보여 주고 **사용자의 명시적 승인** 뒤에만 빌더·SO·씬을 바꾼다.
- 보고는 한국어로 한다.

## 누가 무엇을 하나(`.claude/rules/03_Agents.md`)
- 메인 세션: 범위 확인, 조사 지시, 계획 정리, 승인 받기, 커밋·푸시, `verify.py` 실행, 화면 확인(바꾸지 않는 MCP 호출).
- `map-specialist`: 빌더·배치 SO·맵 씬을 고친다. 빌드·통과성 검사·NavMesh 굽기처럼 **에디터를 바꾸는 일은 메인 세션이 "지금 너만 에디터를 쓴다"고 할 때만** 한다.
- 새 3D 소품 모델이 필요하면 `art-specialist`(Blender), Assets 안 배치는 다시 `map-specialist`.

## 작업 절차
1. **범위 확인:** 대상 맵(CandyForest·CursedCandyCarnival·ChocolateFactory·GingerbreadVillage·HeavenOfBakery), 구역(사분면·광장·서브 맵), 원하는 분위기, 바꿀 범위. 빠진 게 있으면 가장 중요한 질문 하나만 한다.
2. **규칙 확인:** `Claude.md`, `.claude/rules/`, `map-specialist` 정의, 관련 계획 문서(`Plan.md/Request1009Plan.md`의 맵 절, `Plan.md/TwistedCandyPlan.md`).
3. **배치 코드 조사:** 그 맵의 빌더에서 해당 구역을 만드는 함수와 소품 목록·개수·간격·회전 규칙을 찾는다(`grep -n "Scatter\|Spawn\|Take(" <빌더>`).
4. **화면·씬 조사(가능할 때):** Unity MCP가 연결돼 있으면(`python3 tools/mcp.py ping`) 읽기 호출로 Hierarchy·Transform을 보고, 스크린샷을 여러 시점에서 찍는다. 다른 작업이 에디터를 쓰는 중이면 씬을 열지 않는다. 못 하면 "코드로만 판단, 화면 확인 안 함"이라고 구분해 적는다.
5. **디자인 진단:** 아래 "디자인 기준"으로 테마, 시각적 중심, 전경·중경·후경, 밀도와 여백, 반복, 스케일, 색·재질, 추격 동선을 평가한다.
6. **배치 계획:** `templates/placement-plan.md` 형식으로 쓴다. 대상은 "씬 오브젝트"가 아니라 **바꿀 빌더 함수·SO 항목**이다. 근거, 위험(통과성·NavMesh·시야·성능), 검증 방법을 함께 적는다.
7. **승인 대기:** 승인 전에는 아무 파일도 바꾸지 않는다.
8. **실행(map-specialist):** 승인된 변경만 작은 단위로 빌더·SO에 넣는다. 그 뒤 메인 세션이 에디터를 넘겨 주면 빌드 → 통과성 검사(`Tools/TagOfChaos/Maps/Check Passability`) → NavMesh 다시 굽기(`Tools/Maps/Bake Decoy NavMesh`, 거대 괴물 맵은 `GiantNavMeshBaker`) → 씬 저장.
9. **검증:** 메인 세션이 커밋·푸시 뒤 `verify.py --sync-branch … --expect-sha …`로 컴파일·Console·EditMode를 돌린다. 맵 시험(`CarnivalMapTests`·`ChocolateFactoryMapTests`·`GingerbreadVillageMapTests`·`BuildSceneTests` 등, `map-specialist` 정의의 목록)을 포함한다. 가능하면 같은 시점 스크린샷을 전후로 비교하고, 떠 있음·박힘·길 막힘·시야 가림·반복 배치를 확인한다.
10. **결과 보고:** 바꾼 빌더 함수·SO, 배치 수 변화, 검사·시험 결과, 화면 확인 여부, 남은 문제, 되돌리는 법(커밋 되돌리기 후 다시 빌드)을 한국어로 보고한다.

## 디자인 기준(요약 — 자세한 것은 references/)
- **묶음으로 놓기:** 소품을 하나씩 흩지 말고, 관련 있는 3~5개를 한 장면(비넷)으로 묶는다. 예) 팝콘 수레 + 벤치 + 가로등 + 풍선. 묶음 사이는 4 m 넘게 비운다.
- **길이 구조를 만든다:** 가로등·깃발·울타리처럼 줄이 생기는 소품은 큰길·산책길을 따라 일정 간격으로 놓아 길 안내와 조명 리듬을 만든다. 아무 데나 흩지 않는다.
- **구역마다 다르게:** 네 사분면이 같은 목록·개수를 쓰면 구분이 안 된다. 사분면마다 눈에 띄는 중심(랜드마크) 하나와 다른 비율의 소품을 둔다. 쿠키가 "어디에 있는지" 말할 수 있어야 한다.
- **밀도에 높낮이:** 건물 앞 광장·숨을 곳은 촘촘하게, 넓은 추격 구간은 성기게. 여백도 설계 대상이다.
- **방향:** 모두 맵 가운데를 보게 하지 말고, 묶음의 중심·길·건물 입구를 보게 한다.
- **스케일 변화:** 장식용 자연물(나무·막대 사탕 등)만 0.85~1.15배로 바꿔 반복을 줄인다. 게임플레이 오브젝트·충돌이 중요한 소품은 크기를 바꾸지 않는다.
- **좋은 예:** 진저브레드의 "재료 건물 앞 작은 광장"(`BuildGroundQuadrants` — 벤치·사탕 기둥).
- **성능:** 저폴리 기준을 지키고, 바닥 타일처럼 반복되는 것은 메시를 묶는다(기존 `BuildTiles` 방식). 점광원 수 제한을 지킨다.

세부 기준:
- `references/environment-design.md`
- `references/prop-placement.md`
- `references/scene-composition.md`
- `references/unity-integration.md`

## 제한 및 예외
- MCP로 할 수 없는 일은 할 수 있는 척하지 않는다. 대신 필요한 사용자 작업(에디터 메뉴 실행 등)을 적는다.
- 스크린샷을 못 찍으면 코드로 확인한 것과 화면으로 확인하지 않은 것을 나눠 적는다.
- 승인 범위를 넘는 문제를 찾으면 넓히지 말고 추가 계획을 제시한다.
