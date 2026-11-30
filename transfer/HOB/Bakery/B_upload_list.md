# §89.24 B안(문 7 m) — Unity 연결되면 올릴 것

| 클라우드 | Unity |
|---|---|
| cloud/export/HOB_BLD_{JamFactory,AlmondFactory,ChocoFactory,WheatMill}/*.fbx, *.json | Assets/09. Environment/HeavenOfBakery/Bakery/<이름>/ (텍스처 3장은 그대로 — 같은 파일) |
| cloud/fracout/HOB_BLD_{…}_Fractured.fbx, _Collapse.fbx (8개) | 조각 모델 폴더(§89.22 K5와 같은 자리) |
| bk/unity/HobBakeryBuildings.cs | Assets/Editor/Maps/HobBakeryBuildings.cs (Info.bscale, 조명 범위 ×2.59) |
| m24/HeavenOfBakeryMapBuilder.cs | Assets/Editor/Maps/ (LotHalf 27, SubGroundR 52, BuildingRect = 실제 건물 바닥) |

순서: 올림 → 컴파일 → HobBakeryBuildings.BuildAll → HeavenOfBakeryMapBuilder.Build → Decoy/Giant NavMesh 굽기 → 저장 → 사진(섬 장식이 건물에 묻히지 않는지) → §89.24 시험 전부(술래 건물 4채 들어가기·대포·거대 괴물 1층·AI 길) + EditMode 전체.
