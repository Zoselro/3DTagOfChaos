# K4 소품 배치표: build.json(방·다락·계단·문·꽂는 자리) → props.json. 벽을 따라 앞면이 방 안을 보게, 문 통로·계단·꽂는 자리·서로 겹침은 피한다.
import json, os, math, random
exec(CFG)
KEY = "KEYNAME"; c = K[KEY]
WORK = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
info = json.load(open(WORK + "/build.json"))
RL, RH = info["room"]["lo"], info["room"]["hi"]; D = info["door"]; L = info["loft"]; S = info["socket"]
# 소품 크기(w = 좌우, d = 앞뒤, h = 높이) — hq_bakery.py·기존 HOB 소품
FP = {"HOB_FruitCrateFull": (0.95, 0.7, 0.6), "HOB_OrangeCrateFull": (0.95, 0.7, 0.6), "HOB_StrawberryCrate": (0.85, 0.6, 0.45), "HOB_NoticeBoard": (1.75, 0.4, 2.3),
      "HOB_JamJar": (0.4, 0.4, 0.7), "HOB_JamShelf": (2.05, 0.5, 2.0), "HOB_BrassBoiler": (2.0, 2.65, 2.7), "HOB_WorkTable": (2.05, 0.95, 1.0), "HOB_BrickOven": (2.6, 2.0, 2.6),
      "HOB_CakeStand": (0.95, 0.95, 1.35), "HOB_ApplePress": (1.35, 1.7, 2.2), "HOB_OrangeJuicer": (1.3, 0.8, 1.25), "HOB_Millstone": (3.4, 1.9, 2.3), "HOB_GrainBin": (1.45, 1.45, 1.4),
      "HOB_AlmondRoaster": (2.5, 2.2, 1.9), "HOB_AlmondShelf": (1.95, 0.55, 1.6), "HOB_TemperingTable": (2.05, 1.05, 1.2), "HOB_CocoaSacks": (1.3, 1.1, 0.9), "HOB_Stool": (0.5, 0.5, 0.7),
      "HOB_Barrel": (0.85, 0.85, 1.1), "HOB_Crate": (1.15, 1.15, 1.05), "HOB_FlourSack": (0.8, 0.8, 0.9), "HOB_WheatBundle": (0.7, 0.7, 1.2), "HOB_AlmondSackDeco": (0.9, 0.9, 1.0),
      "HOB_AlmondCrate": (1.15, 1.15, 1.1), "HOB_FonduePot": (2.3, 2.3, 1.9), "HOB_Truffles": (1.0, 1.0, 0.6), "HOB_FruitCart": (2.4, 1.4, 2.2)}
# 1층(벽 따라 순서대로) · 다락 · 작업대 위 작은 소품(작업대 기준 (x, y, 회전))
PLAN = {
 "Fruit":  dict(g=["HOB_NoticeBoard", "HOB_FruitCrateFull", "HOB_OrangeCrateFull", "HOB_FruitCrateFull", "HOB_Barrel", "HOB_StrawberryCrate", "HOB_FruitCrateFull", "HOB_Barrel"],
                l=["HOB_FruitCrateFull", "HOB_OrangeCrateFull", "HOB_Crate", "HOB_Barrel"]),
 "Jam":    dict(g=["HOB_BrassBoiler", "HOB_JamShelf", "HOB_StrawberryCrate", "HOB_StrawberryCrate", "HOB_JamJar", "HOB_Barrel", "HOB_JamJar"], l=["HOB_JamShelf", "HOB_StrawberryCrate"]),
 "Mill":   dict(g=["HOB_Millstone", "HOB_GrainBin", "HOB_FlourSack", "HOB_FlourSack", "HOB_WheatBundle", "HOB_WorkTable", "HOB_FlourSack"], l=["HOB_FlourSack", "HOB_WheatBundle", "HOB_FlourSack"]),
 "Apple":  dict(g=["HOB_BrickOven", "HOB_WorkTable", "HOB_ApplePress", "HOB_CakeStand", "HOB_FruitCrateFull", "HOB_Barrel", "HOB_Stool"], l=["HOB_FruitCrateFull", "HOB_FruitCrateFull", "HOB_Barrel", "HOB_Crate"]),
 "Almond": dict(g=["HOB_AlmondRoaster", "HOB_AlmondShelf", "HOB_AlmondSackDeco", "HOB_AlmondCrate", "HOB_AlmondSackDeco", "HOB_WorkTable"], l=["HOB_AlmondSackDeco", "HOB_AlmondCrate", "HOB_AlmondShelf"]),
 "Orange": dict(g=["HOB_BrickOven", "HOB_WorkTable", "HOB_OrangeJuicer", "HOB_CakeStand", "HOB_OrangeCrateFull", "HOB_OrangeCrateFull", "HOB_Stool"], l=["HOB_OrangeCrateFull", "HOB_Barrel", "HOB_OrangeCrateFull"]),
 "Choco":  dict(g=["HOB_TemperingTable", "HOB_FonduePot", "HOB_CocoaSacks", "HOB_WorkTable", "HOB_CocoaSacks", "HOB_Barrel", "HOB_Truffles"], l=["HOB_CocoaSacks", "HOB_Crate", "HOB_Barrel"]),
}
ONTABLE = {"Apple": ["HOB_PipingBag", "HOB_Whisk"], "Orange": ["HOB_PipingBag", "HOB_Whisk"], "Mill": ["HOB_Whisk"], "Almond": ["HOB_Whisk"], "Choco": ["HOB_PipingBag"], "Jam": [], "Fruit": []}
GAP = 0.25
blocked = []   # (x0, y0, x1, y1) 1층
def hit(r, lst):
    return any(r[0] < b[2] and r[2] > b[0] and r[1] < b[3] and r[3] > b[1] for b in lst)
dc = (D["xa"] + D["xb"]) / 2
blocked.append((D["xa"] - 0.3, RL[1] - 0.1, D["xb"] + 0.3, RL[1] + 1.6))                     # 문에서 들어오는 길
blocked.append((S[0] - 1.1, S[1] - 1.1, S[0] + 1.1, S[1] + 1.1))                             # 재료 꽂는 자리
lb = []
if L:
    s0x, s0y = L["stair_start"]; sd = L["stair_dir"]; ss = L["stair_side"]; run = L["run"]; sw = L["width"]
    ex = (s0x + sd[0] * run + ss[0] * sw, s0y + sd[1] * run + ss[1] * sw)
    blocked.append((min(s0x, ex[0]) - 0.3, min(s0y, ex[1]) - 0.3, max(s0x, ex[0]) + 0.3, max(s0y, ex[1]) + 0.3))   # 계단 + 0.3 m
    # 계단 바닥 앞(오르기 시작하는 곳) 1.2 m 더 비움
    bx, by = s0x - sd[0] * 1.2, s0y - sd[1] * 1.2
    blocked.append((min(bx, s0x) - 0.2, min(by, s0y) - 0.2, max(bx, s0x + ss[0] * sw) + 0.2, max(by, s0y + ss[1] * sw) + 0.2))
    # 계단 아래 1.4 m 옆(난간이 비어 올라서는 곳) 1.3 m 비움
    # 열린 옆: X 방식과 Y 방식 side>0은 stair_side 반대쪽, Y 방식 side<0은 계단 폭 너머(stair_side 쪽)
    o0, o1 = ((sw, sw + 1.0) if (L["mode"] == "Y" and L["side"] < 0) else (0.0, -1.0))
    xs = [s0x + ss[0] * o0, s0x + ss[0] * o1, s0x + ss[0] * o0 + sd[0] * 1.45, s0x + ss[0] * o1 + sd[0] * 1.45]
    ys = [s0y + ss[1] * o0, s0y + ss[1] * o1, s0y + ss[1] * o0 + sd[1] * 1.45, s0y + ss[1] * o1 + sd[1] * 1.45]
    blocked.append((min(xs), min(ys), max(xs), max(ys)))
    dl, dh = L["deck_lo"], L["deck_hi"]
    zclear = L["zd"] - 0.18 - RL[2]
    # 다락: 난간 쪽 0.6 m, 계단 머리 1.6 m 비움
    top = (s0x + sd[0] * run, s0y + sd[1] * run)
    lb.append((top[0] - 1.2, top[1] - 1.2, top[0] + 1.2, top[1] + 1.2))
def walls(lo, hi):
    """벽 띠: (시작점, 진행 방향, 벽에서 안쪽 법선, 길이, 회전) — 뒤·왼·오른·앞 순"""
    x0, y0, x1, y1 = lo[0], lo[1], hi[0], hi[1]
    return [((x0, y1), (1, 0), (0, -1), x1 - x0, 0.0), ((x0, y0), (0, 1), (1, 0), y1 - y0, 90.0), ((x1, y1), (0, -1), (-1, 0), y1 - y0, -90.0), ((x1, y0), (-1, 0), (0, 1), x1 - x0, 180.0)]
def place(names, lo, hi, z, block, maxh, rng, low=None):
    out = []; used = list(block)
    segs = walls(lo, hi)
    cursor = [0.15] * 4
    for nm in names:
        w, d, h = FP.get(nm, (0.8, 0.8, 1.0))
        if h > maxh: continue
        done = False
        for si in sorted(range(4), key=lambda i: -(segs[i][3] - cursor[i]) if w > 1.8 else cursor[i] / max(0.1, segs[i][3])):
            (px, py), (ux, uy), (nx, ny), Ls, yaw = segs[si]
            t = cursor[si]
            while t + w <= Ls - 0.1:
                cx = px + ux * (t + w / 2) + nx * (d / 2 + 0.06); cy = py + uy * (t + w / 2) + ny * (d / 2 + 0.06)
                hw, hd = (w / 2, d / 2) if abs(ux) > 0.5 else (d / 2, w / 2)
                r = (cx - hw, cy - hd, cx + hw, cy + hd)
                if low and h > low[1] and hit(r, [low[0]]): t += 0.2; continue
                if not hit(r, used):
                    used.append((r[0] - GAP, r[1] - GAP, r[2] + GAP, r[3] + GAP)); cursor[si] = t + w + GAP
                    out.append(dict(p=nm, pos=[round(cx, 3), round(cy, 3), round(z, 3)], yaw=yaw + rng.uniform(-4, 4))); done = True; break
                t += 0.2
            if done: break
    return out
rng = random.Random(7)
P = PLAN[KEY]
if c.get("bscale", 1.0) > 1.0:   # B안: 방 넓이가 약 6.7배 — 쿠키 크기 소품을 1층 3배·다락 2배로(자리 없으면 놓지 않음)
    P = dict(P, g=P["g"] + [n for n in P["g"] if n not in ("HOB_BrassBoiler", "HOB_Millstone", "HOB_FonduePot", "HOB_AlmondRoaster")] * 2, l=P["l"] * 2)
def rect_of(q):
    w, d, h = FP.get(q["p"], (0.8, 0.8, 1.0)); a = abs(round(q.get("yaw", 0) / 90.0)) % 2
    sc_ = q.get("s", 1.0); hw, hd = ((d / 2, w / 2) if a else (w / 2, d / 2))
    return (q["pos"][0] - hw * sc_, q["pos"][1] - hd * sc_, q["pos"][0] + hw * sc_, q["pos"][1] + hd * sc_)
lowr = ((L["deck_lo"][0], L["deck_lo"][1], L["deck_hi"][0], L["deck_hi"][1]), L["zd"] - 0.35 - RL[2]) if L else None
def grid_place(nm, props):
    """벽을 따라 못 놓은 1층 소품: 방 바닥 격자에서 빈 곳(0/90/180/-90°)을 찾고, 그래도 없으면 0.85·0.72배로 줄여 본다(좁은 방의 주인공 소품)"""
    w0, d0, h0 = FP.get(nm, (0.8, 0.8, 1.0))
    used = blocked + [tuple(k) for k in c.get("keep", [])] + [tuple(x + (0.2 if i > 1 else -0.2) for i, x in enumerate(rect_of(q))) for q in props if abs(q["pos"][2] - RL[2]) < 0.01]
    for sc_ in (1.0, 0.85, 0.72):
        w, d, h = w0 * sc_, d0 * sc_, h0 * sc_
        for yaw in (0.0, 90.0, 180.0, -90.0):
            hw, hd = (d / 2, w / 2) if abs(yaw) == 90.0 else (w / 2, d / 2)
            x = RL[0] + 0.1 + hw
            while x <= RH[0] - 0.1 - hw:
                y = RL[1] + 0.1 + hd
                while y <= RH[1] - 0.1 - hd:
                    r = (x - hw, y - hd, x + hw, y + hd)
                    if not hit(r, used) and not (lowr and h > lowr[1] and hit(r, [lowr[0]])):
                        q = dict(p=nm, pos=[round(x, 3), round(y, 3), round(RL[2], 3)], yaw=yaw + rng.uniform(-4, 4))
                        if sc_ < 1.0: q["s"] = sc_
                        return q
                    y += 0.15
                x += 0.15
    return None
# 주인공 소품(목록 첫째: 보일러·압착기·화덕 등)을 먼저 — 벽을 따라 안 되면 바닥 격자. 작은 소품이 자리를 먼저 차지해 주인공이 빠지던 것
hero = []
if P["g"]:
    hero = place(P["g"][:1], RL, RH, RL[2], blocked, 9.0, rng, low=lowr)
    if not hero:
        q = grid_place(P["g"][0], [])
        hero = [q] if q else []
    for q in hero:
        r = rect_of(q); blocked.append((r[0] - GAP, r[1] - GAP, r[2] + GAP, r[3] + GAP))
rest = P["g"][1:] if hero else P["g"]
props = hero + (place(rest, RL, RH, RL[2], blocked, (L["zd"] - 0.2 - RL[2]) if L else 9.0, rng) if not L else [])
if L:
    dl, dh = L["deck_lo"], L["deck_hi"]
    props = hero + place(rest, RL, RH, RL[2], blocked, 9.0, rng, low=lowr)
    # 다락 위: 난간 쪽(가장자리)과 계단 머리는 비움
    props += place(P["l"], dl, dh, L["zd"], lb, 2.2, rng)
# 다른 칸(통로 너머 높은 칸 등)의 바닥: 아직 못 놓은 1층 소품
placed_names = [p["p"] for p in props]
left = list(P["g"])
for p in placed_names:
    if p in left: left.remove(p)
for bi, (blo, bhi) in enumerate(info.get("boxes", [])[1:], 1):
    if not left or (bhi[0] - blo[0]) < 2.5 or (bhi[1] - blo[1]) < 2.5: continue
    extra_block = blocked + [tuple(k) for k in c.get("keep", [])] + [(q["pos"][0] - 0.6, q["pos"][1] - 0.6, q["pos"][0] + 0.6, q["pos"][1] + 0.6) for q in props if abs(q["pos"][2] - RL[2]) < 0.01]
    more = place(left, blo, bhi, RL[2], extra_block, 9.0, rng, low=lowr)
    props += more
    for q in more: left.remove(q["p"])
# 남은 1층 소품: 바닥 격자
for nm in list(left):
    if nm in ONTABLE.get(KEY, []): continue
    q = grid_place(nm, props)
    if q: props.append(q); left.remove(nm)
if left: print(KEY, "not placed", left)
# 작업대 위 소품
for p in list(props):
    if p["p"] == "HOB_WorkTable":
        a = math.radians(p["yaw"])
        for k, nm in enumerate(ONTABLE[KEY]):
            ox = (-0.45 + 0.6 * k); oy = 0.05
            props.append(dict(p=nm, pos=[round(p["pos"][0] + ox * math.cos(a) - oy * math.sin(a), 3), round(p["pos"][1] + ox * math.sin(a) + oy * math.cos(a), 3), round(p["pos"][2] + 0.95, 3)], yaw=p["yaw"] + 20 * k))
json.dump(props, open(WORK + "/props.json", "w"), indent=1)
print(KEY, "props", len(props), "loft", sum(1 for p in props if L and abs(p["pos"][2] - L["zd"]) < 0.01), [p["p"].replace("HOB_", "") for p in props])
