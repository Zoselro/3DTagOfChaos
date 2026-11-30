# Heaven Of Bakery — 보조 오브젝트·배치 계획 (2026-11-17)

맵 이름 변경: **Haunted Bakery → Heaven Of Bakery** (파일 접두어 `HOB_`).
MCP가 끊긴 상태라 클라우드 세션의 Blender(5.1)로 만들었습니다. Unity 반영은 MCP 연결 뒤에 합니다.

## 1. 만든 보조 오브젝트 (46종, 보조 오브젝트.png 기준)

기준: 쿠키 키 2 m, 바닥 타일 1 m × 1 m. 원점 = 바닥 가운데(z 0), 정면 = Blender −Y. 재질은 이름 붙은 색 재질(`HOB_PinkStone`, `HOB_Gold`…), 빛나는 부분은 `HOB_Glow`(Unity에서 Emission 켜기).

| 분류 | 오브젝트 (가로×세로×높이) |
|---|---|
| 구조 | `HOB_SpiralRamp_9m` 15.6×32.5×11.4 m, `HOB_SpiralRamp_12m` 15.6×32.5×14.4 m, `HOB_SpiralRamp_15m` 15.6×32.5×17.4 m, `HOB_Stairs_3m` 4.9×8.1×4.8 m, `HOB_Stairs_6m` 4.9×14.3×7.8 m, `HOB_Bridge_10m` 4.3×10.0×4.8 m |
| 출입 건물 | `HOB_House_Cake` 9.0×9.0×8.5 m, `HOB_House_TierCake` 9.0×9.0×9.2 m, `HOB_House_Strawberry` 9.4×9.4×7.9 m |
| 울타리·기둥 | `HOB_LampPost_Tall` 0.6×0.6×4.5 m, `HOB_LampPost_Short` 0.5×0.5×2.5 m, `HOB_CandyCaneLamp` 1.4×0.6×3.8 m, `HOB_Pillar_Lamp` 0.5×0.5×2.4 m, `HOB_Pillar` 0.5×0.5×1.7 m, `HOB_Fence_2m` 2.0×0.2×1.1 m, `HOB_Gate` 3.2×0.5×3.2 m, `HOB_BannerPole` 1.4×0.6×4.1 m |
| 바닥 타일 | `HOB_Tile_Diamond` 1.0×1.0×0.1 m, `HOB_Tile_Circle` 1.0×1.0×0.1 m, `HOB_Tile_Star` 1.0×1.0×0.1 m, `HOB_Tile_Red` 1.0×1.0×0.1 m, `HOB_Tile_Checker` 1.0×1.0×0.1 m, `HOB_Tile_Grass` 1.0×1.0×0.2 m, `HOB_Tile_FlowerGrass` 1.0×1.0×0.2 m |
| 바닥 | `HOB_RoundPlaza` 19.2×19.2×2.2 m |
| 조경 | `HOB_Bush_Round` 1.2×1.3×1.1 m, `HOB_Bush_Berry` 1.3×1.3×1.1 m, `HOB_Tree_Round` 2.0×1.9×3.1 m, `HOB_Tree_Fruit` 2.1×2.1×3.3 m, `HOB_Tree_Pine_L` 2.2×2.2×5.2 m, `HOB_Tree_Pine_S` 2.2×2.2×3.1 m, `HOB_FlowerBed` 2.0×2.0×0.6 m, `HOB_Hedge_2m` 2.0×1.0×0.9 m |
| 기타 | `HOB_Urn` 1.0×1.0×1.2 m, `HOB_Barrel` 0.9×0.9×1.0 m, `HOB_Bench` 1.8×0.5×0.9 m, `HOB_MarketStall` 2.3×1.4×2.6 m, `HOB_FruitCart` 2.2×1.4×2.7 m |
| 과일 조형물 | `HOB_Fruit_Strawberry` 1.9×1.9×2.2 m, `HOB_Fruit_Apple` 2.1×2.1×2.1 m, `HOB_Fruit_Orange` 1.6×0.9×1.6 m, `HOB_Fruit_Grapes` 1.6×1.6×2.0 m, `HOB_Fruit_Cherries` 1.1×0.6×1.3 m, `HOB_Fruit_Pumpkin` 2.3×2.2×1.8 m, `HOB_Cupcake_Pink` 1.7×1.7×2.0 m, `HOB_Cupcake_Cream` 1.7×1.7×2.0 m |

- 미리보기: `HOB_props_sheet.png`, 원본 장면: `HOB_Props.blend`, 크기·면 수·검사 결과: `report.json`.
- **나선형 경사로**: S자 두 번 꺾임(반지름 6 m, 폭 3.4 m, 난간 1 m, 받침 기둥), 높이 9·12·15 m 세 종류(경사 약 11°·15°·18°). 아래·위 끝에 등불 기둥.
- **출입 건물 3종**(케이크 집·3단 케이크 집·딸기 집): 앞(−Y)·뒤(+Y)로 통과하는 문(폭 2.4 m, 높이 3.2 m, 아치) — 경사로 아래쪽 입구로 씀. 안이 비어 있어 걸어서 지나갈 수 있음.
- **계단**: 3 m(15칸)·6 m(30칸), 폭 4 m, 위 참 2~2.5 m, 양쪽 금 난간·등불 기둥. **다리** 10 m(아치 받침).

### Z-fighting 검사
- 오브젝트마다 "같은 방향을 보는 면이 같은 평면에서 겹치는 곳"을 자동으로 찾고(면 가운데·꼭짓점 쪽 5점, 0.8 mm 이내), 다른 부품 속에 묻혀 보이지 않는 면은 따로 셈.
- 결과: **46종 모두 보이는 겹침 0**. (오렌지의 자른 면 안쪽 10곳은 속살 원판 안에 묻힌 면 — 보이지 않음)
- 만드는 규칙: 무늬·장식은 바탕보다 6~7 mm 이상 높게 따로 세우고 아랫면은 바탕 속에 묻음(같은 높이 면을 겹치지 않음), 줄무늬(차양·지팡이)는 한 메시의 면 재질로 나눔(겹친 판 없음), 맞닿는 부품은 서로 반대 방향 면끼리만 닿게(안에 봉해짐).
- **맵에 놓을 때 지킬 것**: 타일은 1 m 칸에 딱 맞게(겹치지 않게), 타일 윗면 0.10 m — 지면(Terrain)은 타일 아래 0.02 m 이상 낮게. 경사로·계단·다리 바닥과 타일을 같은 높이로 겹쳐 놓지 않기. 같은 오브젝트를 같은 자리에 두 번 놓지 않기.

## 2. 배치 제안 (`HOB_layout_plan.png`)

구상도와 배치도를 합쳐, 위가 북쪽, 원점 = 술래방.

| 구역 | 위치·크기 | 내용 |
|---|---|---|
| 과일 밭(메인) | 지면 0 m, 반지름 100 m | 가운데 술래방(원형 광장 반지름 8 m 위), 방사형 길(타일), 과일 조형물·시장 가판·과일 수레·나무·울타리·꽃밭 |
| 아몬드 밭·공장 고원 | (−72, +70), 반지름 30, **+12 m** | 아몬드 공장(재료 건물 1), 아몬드 나무 |
| 초콜릿·분수 고원 | (0, +100), 반지름 32, **+15 m** | 초콜릿 분수(재료 건물 2), 초콜릿 장식 |
| 밀밭·밀가루 공장 고원 | (+72, +70), 반지름 30, **+9 m** | 밀가루 공장(재료 건물 3)·풍차, 밀밭 |

**이동 길** (배치도의 선 그대로):
- 과일 밭 → 고원: 출입 건물 → 나선형 경사로.
  - 아몬드: 딸기 집 (−60, 18) → 경사로 12 m
  - 초콜릿: 3단 케이크 집 (0, 24, 술래방 바로 북쪽) → 경사로 15 m
  - 밀가루: 케이크 집 (60, 18) → 경사로 9 m
  - 경사로 위 끝이 고원 가장자리에 닿음.
- 고원 ↔ 고원: 모두 계단. 높이를 일부러 달리해(12 / 15 / 9 m) 계단이 자연스럽게 필요하게 함.
  - 아몬드 → 초콜릿: 계단 3 m
  - 초콜릿 → 밀가루: 계단 6 m
  - 아몬드 ↔ 밀가루: 초콜릿 고원 앞을 지나는 다리(10 m × 4~5개) + 계단 3 m
- 고원 가장자리: 울타리 2 m + 등불 기둥, 고원 입구에 Gate.
- **술래방**: 가운데 원형 광장 위, 술래만 들어가는 방(기존 술래방 규칙 `MonsterRoomGuard`·`MonsterRoomDoor`). 4방향 계단 → 4방향 길.

**탈출구·재료 건물 — 게임 규칙과 맞추기 (결정 필요)**
- 게임은 재료 건물 4곳·탈출구 4곳(그중 2곳 열림, `EscapeState.BuildingCount = 4`, `ExitCount = 4`)이 기본입니다. 구상도에는 공장 3곳·탈출구 3곳(서·동·남)만 있습니다.
- 제안: **재료 건물 4 = 과일 밭 남쪽 "과일 창고"**, **탈출구 4 = 초콜릿 고원 북쪽 끝**. (다른 방법: 이 맵만 3곳으로 바꾸는 코드 수정)

## 3. 없는 오브젝트 (새로 필요함)

| 오브젝트 | 쓰는 곳 | 비고 |
|---|---|---|
| 아몬드 공장 (재료 건물) | 아몬드 고원 | 다른 맵처럼 Meshy 모델 + 방·재료 받침 필요 |
| 초콜릿 분수 (재료 건물) | 초콜릿 고원 | 분수 + 흐르는 초콜릿(파티클/셰이더) |
| 밀가루 공장 + 풍차 (재료 건물) | 밀가루 고원 | 도는 날개 |
| 재료 건물 4 (예: 과일 창고) | 과일 밭 남쪽 | 4곳 규칙을 지킬 때 |
| 술래방 건물 (보라 고딕 철창 정자) | 가운데 | 구상도 모양. 지금 있는 것은 `MonsterRoom_Test_HauntedBakery`(테스트용) |
| 탈출구 포털 문 ×3~4 (분홍 성문 + 보라 소용돌이) | 서·동·남(·북) | 구상도의 성문 모양 |
| 고원 지형·절벽 벽(바위 모듈), 폭포, 구름 바다 | 고원 3곳 아래·맵 가장자리 | 지형은 Terrain 또는 Blender 절벽 모듈 |
| 아몬드 나무, 아몬드 더미 | 아몬드 고원 | |
| 밀 덤불(밀밭 타일), 밀가루 포대 | 밀밭 | |
| 초콜릿 장식(초콜릿 바·트러플·초콜릿 웅덩이) | 초콜릿 고원 | |
| 경사로 위 컵케이크 탑(정자) | 경사로 위 끝 | 구상도의 경사로 꼭대기 장식(선택) |
| 바닥 큰 판(과일 밭 지면 텍스처) | 과일 밭 전체 | 타일만 깔면 판 수가 많음 — 지면은 Terrain/큰 판 추천 |

## 4. 이름 변경 Haunted Bakery → Heaven Of Bakery (Unity에서 할 일, MCP 연결 뒤)
- 씬: `Assets/Scenes/Maps/Test/Test_HauntedBakery.unity` → 새 맵 씬 `Assets/Scenes/Maps/HeavenOfBakery.unity` (Build Settings·`GameSettings.asset` 맵 목록 교체)
- 코드: `MapScenes.cs` MapNames, `MusicRules.cs`("HauntedBakery" → "HeavenOfBakery", 곡은 Bakery 그대로), `DecoyNavMeshBaker.cs` 씬 경로, `EscapeAssetsBuilder.cs` 레시피 이름, 테스트(`AudioTests`·`EscapeTests`)
- 에셋: `Recipe_HauntedBakery.asset`(mapName), `HauntedBakery_PostFX.asset`, `HauntedBakery_FarGround.asset`, `SPY_Rocket_HauntedBakery.fbx`, `DestructionRules.asset`·`MonsterRoom_Test_HauntedBakery`, `Assets/Maps/HauntedBakery/` 폴더
- 표시 이름: 로비 맵 이름 문구

## 5. 2차 모델 (구상 시트 기준) — `FBX2/` 37종, 보이는 겹친 면 0

순서대로 지형 → 재료 건물 4종·탈출구 → 소품 → 술래방 건물. 원점은 모두 바닥 가운데이고, 건물 문은 −Y 쪽(폭 2.6 m, 높이 3.4 m 아치)에 있습니다. 바닥 높이는 0.3 m입니다.

| 이름 | 분류 | 크기 (m, X×Y×Z) | 삼각형 |
|---|---|---|---|
| HOB_Plateau_Almond | 지형 | 64.83×65.04×13.46 | 3852 |
| HOB_Plateau_Choco | 지형 | 68.27×69.93×16.46 | 3924 |
| HOB_Plateau_Flour | 지형 | 63.59×66.37×10.47 | 3832 |
| HOB_CliffWall_10m | 지형 | 11.34×5.48×7.09 | 548 |
| HOB_WaterfallCliff | 지형 | 13.95×10.0×9.21 | 1464 |
| HOB_Cloud_L | 지형 | 8.39×5.51×3.35 | 720 |
| HOB_Cloud_S | 지형 | 4.62×2.35×1.42 | 720 |
| HOB_RockBush | 지형 | 3.06×2.14×1.67 | 420 |
| HOB_RockMushroom | 지형 | 2.74×2.19×2.25 | 872 |
| HOB_Bld_AlmondFactory | 재료 건물 | 12.0×10.0×16.86 | 5442 |
| HOB_Bld_FlourMill | 재료 건물 | 10.4×10.41×11.6 | 3672 |
| HOB_Bld_FlourMill_Blades | 재료 건물 | 9.68×0.9×9.68 | 476 |
| HOB_Bld_CakeShop | 재료 건물 | 11.0×9.41×8.66 | 3944 |
| HOB_Bld_ChocoHouse | 재료 건물 | 10.0×10.0×8.1 | 4844 |
| HOB_ChocoFountain | 광장 | 10.0×10.0×6.06 | 7698 |
| HOB_ExitPortal | 탈출구 | 7.0×4.0×8.07 | 2382 |
| HOB_AlmondTree | 소품 | 2.92×2.8×3.94 | 2132 |
| HOB_WheatPatch_3m | 소품 | 3.06×3.04×1.63 | 13836 |
| HOB_CrownFence_2m | 소품 | 2.28×0.27×1.36 | 1436 |
| HOB_ChocolateBar | 소품 | 2.02×1.08×0.39 | 1134 |
| HOB_Truffles | 소품 | 2.1×2.1×0.68 | 1068 |
| HOB_StrawberryChocoCake | 소품 | 2.2×2.2×1.12 | 2000 |
| HOB_CandyCanes | 소품 | 1.73×1.47×2.48 | 2616 |
| HOB_CandyCane_S | 소품 | 0.62×0.12×1.51 | 616 |
| HOB_Signpost | 소품 | 2.4×1.38×2.79 | 694 |
| HOB_BannerLamp | 소품 | 1.52×0.64×4.33 | 560 |
| HOB_CandyArch | 소품 | 4.9×0.9×4.93 | 1906 |
| HOB_WoodFootbridge | 소품 | 6.19×2.07×1.65 | 3788 |
| HOB_CrownBanner | 소품 | 1.3×0.6×3.8 | 276 |
| HOB_Crate | 소품 | 1.14×1.12×1.02 | 180 |
| HOB_TreasureChest | 소품 | 1.2×0.93×1.06 | 736 |
| HOB_Sack | 소품 | 1.25×1.31×1.04 | 340 |
| HOB_CrownStonePillar | 소품 | 0.9×0.9×3.05 | 774 |
| HOB_ChocoPillar | 소품 | 1.04×1.04×3.47 | 716 |
| HOB_FlowerBush | 소품 | 1.58×1.62×1.19 | 1120 |
| HOB_StrawberryCupcake | 소품 | 1.32×1.32×1.47 | 2844 |
| HOB_TaggerGazebo | 술래방 | 13.8×13.8×10.8 | 9666 |

**Unity에서 쓸 때 알아 둘 점**
- **고원 3종**: 윗면 높이가 계획 그대로입니다. 아몬드 12 m(r 30), 초콜릿 15 m(r 32), 밀가루 9 m(r 30). 바위 기둥 아래는 0.5~1.4 m 땅에 묻힙니다. 위 잔디 원판을 걷는 바닥 콜라이더로 쓰면 됩니다(Mesh Collider 또는 원기둥 콜라이더).
- **풍차 날개** `HOB_Bld_FlourMill_Blades`
  - 따로 떨어진 모델이고, 원점이 축 중심입니다.
  - 풍차 건물 기준 위치는 (0, 4.95, 6.1)입니다. 건물 뒤(+Y) 쪽이라 문 앞을 지나지 않습니다.
  - 로컬 Y축으로 돌리면 됩니다(초당 약 30°).
- **물·초콜릿 흐름**: 폭포와 초콜릿 분수에는 높이 방향으로 UV(v = 높이)가 들어 있습니다. Unity 재질의 텍스처 오프셋 v를 시간에 따라 움직이면 흘러내립니다.
- **탈출구 포털** `HOB_ExitPortal`
  - 보라 발광면은 재질 이름 `HOB_Portal`입니다. 소용돌이 셰이더나 파티클은 여기에 붙입니다.
  - 포털면 가장자리가 기둥과 아치 속에 묻혀 있어 틈이 없습니다.
- **술래방** `HOB_TaggerGazebo`
  - 반지름 5.5 m, 바닥 높이 0.4 m입니다.
  - ±X, ±Y 4곳이 문이고, 나머지 4칸은 쇠창살입니다.
  - 문 4곳에 `MonsterRoomDoor`, 안쪽에 `MonsterRoomGuard`를 둡니다(술래만 통과).
- **밀밭 흔들림** `HOB_WheatPatch_3m`(3×3 m 타일, 줄기 약 150개)
  - 정점 색 R = 흔들림 세기(뿌리 0 → 이삭 1, 제곱)
  - 정점 색 G = 포기별 위상(0~1). 한 포기의 줄기·이삭·까락은 같은 값이라 찢어지지 않습니다.
  - Unity URP Shader Graph(정점 위치) 식:
    ```
    w     = VertexColor.R
    phase = VertexColor.G * 6.283
    gust  = 0.5 + 0.5 * sin(Time * 1.57 + WorldPos.x * 0.6)            // 밭을 건너가는 큰 바람
    sway  = sin(Time * 3.14 + WorldPos.x * 1.3 + WorldPos.z * 0.9 + phase)
    amp   = w * (0.06 + 0.10 * gust)
    offset = WindDir * amp * (0.6 + 0.4 * sway) + Perp(WindDir) * amp * 0.25 * sin(Time * 6.28 + phase)
    ```
  - 미리보기: `HOB_wheat_sway.gif`(같은 식을 Blender에서 돌린 것)
  - 콜라이더는 넣지 않습니다(통과). 그림자는 성능을 봐서 끕니다.
- **이미 1차에 있어 다시 만들지 않은 것**: 술통(`HOB_Barrel`), 화단, 둥근 덤불, 등불 기둥.

**아직 결정이 필요한 것**: 재료 건물·탈출구를 4곳(게임 기본)으로 할지, 3곳으로 할지 정해야 합니다.
- 4곳이면 2차의 케이크 가게(`HOB_Bld_CakeShop`)나 초콜릿 집(`HOB_Bld_ChocoHouse`)을 과일 밭 남쪽 4번째 재료 건물로 쓰는 것을 제안합니다.
- 4번째 탈출구는 `HOB_ExitPortal`을 하나 더 놓으면 됩니다.
