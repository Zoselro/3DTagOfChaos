# 건물 설정(14 m 폭 기준 좌표, f = 문 높이 2.7 m가 되게 키우는 배율)
DOOR_TARGET = 2.7
K = {
 "Fruit":      dict(dir="과일 창고",   unity="HOB_BLD_FruitWarehouse", door=(-1.26, 0.66, 0.88, 3.20), leafy=-2.14),
 "Jam":        dict(dir="딸기잼 공장", unity="HOB_BLD_JamFactory",     door=(-0.86, 0.90, 1.36, 3.28), leafy=-2.30),
 "Mill":       dict(dir="밀공장",      unity="HOB_BLD_WheatMill",      door=(-2.82, -1.22, 0.68, 2.44), leafy=-2.33),
 "Apple":      dict(dir="사과 공방",   unity="HOB_BLD_AppleWorkshop",  door=(0.45, 1.75, 1.15, 3.05), leafy=-2.05),
 "Almond":     dict(dir="아몬드 공장", unity="HOB_BLD_AlmondFactory",  door=(-0.31, 1.37, 0.52, 2.28), leafy=-2.35),
 "Orange":     dict(dir="오렌지 공방", unity="HOB_BLD_OrangeWorkshop", door=(-0.40, 1.12, 1.48, 3.04), leafy=-1.95),
 "Choco":      dict(dir="초콜릿 공장", unity="HOB_BLD_ChocoFactory",   door=(-0.92, 0.92, 0.88, 3.12), leafy=-4.43),
}
for k, c in K.items():
    x0, x1, zb, zt = c["door"]
    c["f"] = round(max(1.0, DOOR_TARGET / (zt - zb)), 3)
# 내부 재질(Unity 공용 M_HQ_<이름>)
THEMES = {
 "Fruit":  dict(floor="Plank", wall="Cream", trim="PlankDark", ceil="Wood", deck="Plank", rail="PlankDark"),
 "Jam":    dict(floor="StoneTile", wall="PinkWall", trim="Gold", ceil="Cream", deck="Plank", rail="Gold"),
 "Mill":   dict(floor="Plank", wall="Cream", trim="PlankDark", ceil="Wood", deck="Plank", rail="PlankDark"),
 "Apple":  dict(floor="RedTile", wall="Cream", trim="Wood", ceil="Wood", deck="Plank", rail="Wood"),
 "Almond": dict(floor="StoneTile", wall="Cream", trim="Gold", ceil="Wood", deck="Plank", rail="Gold"),
 "Orange": dict(floor="Plank", wall="Cream", trim="PlankDark", ceil="Wood", deck="Plank", rail="PlankDark"),
 "Choco":  dict(floor="StoneTile", wall="PinkWall", trim="Gold", ceil="Choco", deck="ChocoDark", rail="Gold"),
}
for k, t in THEMES.items(): K[k]["theme"] = t
# 방 칸 추가(문 뒤 큰 방 = room.json에 더해): 잼 = 항아리 아래 높은 칸, 밀 = 통로 + 둥근 지붕 건물 칸
K["Jam"]["boxes"] = [([-2.37, -2.03, 1.91], [0.23, 2.17, 8.81])]; K["Jam"].update(deck_h=2.5, stair_w=1.0, keep_margin=0.12); K["Jam"]["loft_box"] = 1
K["Mill"]["boxes"] = [([-0.6, -1.2, 1.04], [0.6, 0.8, 3.9]), ([0.5, -2.37, 1.04], [6.1, 2.43, 7.54])]; K["Mill"]["loft_box"] = 2
K["Mill"]["keep"] = [(0.5, -1.3, 2.2, 0.9), (-2.2, -1.3, -0.5, 0.9)]
# 2026-11-19 §89.24 B안: 재료 건물 4채(1층 잼 + 섬 아몬드·초콜릿·밀)는 문 높이 7.0 m(술래 키 6.47 m가 들어감) — 지금(2.7 m)의 2.593배.
# 줄인 메시(lo.blend)·room.json은 bscale.py가 같은 배율로 키운다(UV·텍스처 그대로라 깨지지 않음). 다락은 쿠키용(바닥 3.0 m, 넓게).
BSCALE = 7.0 / DOOR_TARGET
for _k in ("Jam", "Almond", "Choco", "Mill"):
    _c = K[_k]; _c["bscale"] = BSCALE; _c["f"] = round(_c["f"] * BSCALE, 3)
    _c["boxes"] = [([v * BSCALE for v in b[0]], [v * BSCALE for v in b[1]]) for b in _c.get("boxes", [])]
    _c["keep"] = [tuple(v * BSCALE for v in r) for r in _c.get("keep", [])]
    _c["deck_h"] = 3.0; _c["loft_scale"] = 2.0
