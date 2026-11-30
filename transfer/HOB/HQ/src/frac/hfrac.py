# §82 B0 — 조각내기(재질 묶음별) + 강체 굽기(키프레임) + FBX(애니메이션 포함) + 미리보기 영상·사진
import bpy, bmesh, random, math, os, time
from mathutils import Vector, Matrix
from mathutils.kdtree import KDTree
NAME = "__NAME__"; STYLE = "__STYLE__"; INNER_RGB = __INNER__; N_PIECES = __N__; BATCH = __BATCH__
UP = Vector(__UP__) if "__UP__"[0] != "_" else Vector((0, 0, 1))   # 원본 노드 기준 위쪽(Blender 좌표) — 술래방 2곳은 뿌리가 누워 있다
SRC = os.path.join(r"__SRCDIR__", NAME + ".obj")
OUTDIR = r"__OUTDIR__"
OUT = os.path.join(OUTDIR, "%s_Fractured.fbx" % NAME)
os.makedirs(OUTDIR, exist_ok=True)
t0 = time.time(); rng = random.Random(82)
sc = bpy.context.scene
def ctx(**kw): return bpy.context.temp_override(scene=sc, **kw)   # 헤드리스(창 없음) — §89.14

# ---------- 정리·불러오기 ----------
with ctx():
    if sc.rigidbody_world: bpy.ops.rigidbody.world_remove()
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.actions, bpy.data.cameras, bpy.data.lights):
    for d in list(coll):
        if d.users == 0: coll.remove(d)
sc.render.fps = 30; sc.render.fps_base = 1.0   # 굽기·FBX 시간 = 30 fps(물리 한 칸도 이것으로)
with ctx(): bpy.ops.wm.obj_import(filepath=SRC)
src_objs = [o for o in bpy.data.objects if o.type == 'MESH']
bm = bmesh.new(); mats = []; matidx = {}
for o in src_objs:
    tmp = bmesh.new(); tmp.from_mesh(o.data); tmp.transform(o.matrix_world)
    remap = []
    for m in o.data.materials:
        key = m.name if m else "None"
        if key not in matidx: matidx[key] = len(mats); mats.append(m)
        remap.append(matidx[key])
    for f in tmp.faces:
        if remap: f.material_index = remap[min(f.material_index, len(remap) - 1)]
    me2 = bpy.data.meshes.new("tmp"); tmp.to_mesh(me2); tmp.free(); bm.from_mesh(me2); bpy.data.meshes.remove(me2)
for o in src_objs: bpy.data.objects.remove(o, do_unlink=True)
inner = bpy.data.materials.new("M_Fracture_Inner_" + NAME)
inner.use_nodes = True
pb = inner.node_tree.nodes.get("Principled BSDF")
if pb: pb.inputs["Base Color"].default_value = (*INNER_RGB, 1); pb.inputs["Roughness"].default_value = 0.9
mats.append(inner); INNER = len(mats) - 1
if len(bm.verts) < 200: bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=6, use_grid_fill=True)   # 상자 몇 면짜리(배경 집)는 Voronoi 씨앗·단면이 모자라 조각이 0개였다
UPROT = UP.normalized().rotation_difference(Vector((0, 0, 1)))   # 위쪽을 Z로 돌려 물리를 돌리고, 내보낼 때 뿌리에 거꾸로 돌림을 준다
if UPROT.angle > 1e-3: bm.transform(UPROT.to_matrix().to_4x4())
MAXF = 24000
if len(bm.faces) > MAXF:   # §89.14 HQ 모델(나무 15만 면 등)은 조각 전에 줄인다 — 조각은 2초만 보인다
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.004)
    _me = bpy.data.meshes.new('dec'); bm.to_mesh(_me); bm.free()
    _ob = bpy.data.objects.new('dec', _me); sc.collection.objects.link(_ob)
    _md = _ob.modifiers.new('d', 'DECIMATE'); _md.ratio = MAXF / len(_me.polygons)
    with ctx(object=_ob, active_object=_ob, selected_objects=[_ob]): bpy.ops.object.modifier_apply(modifier='d')
    bm = bmesh.new(); bm.from_mesh(_ob.data); bpy.data.objects.remove(_ob, do_unlink=True); bpy.data.meshes.remove(_me)
    print('decimated to', len(bm.faces))
whole = bpy.data.meshes.new(NAME + "_whole"); bm.to_mesh(whole); bm.free()
for m in mats: whole.materials.append(m)
zmin = min(v.co.z for v in whole.vertices); zmax = max(v.co.z for v in whole.vertices)
cen = sum((v.co for v in whole.vertices), Vector()) / len(whole.vertices)
size = max(max(v.co[i] for v in whole.vertices) - min(v.co[i] for v in whole.vertices) for i in range(3))

# ---------- 조각 만들기 도우미 ----------
def loose_parts():
    b = bmesh.new(); b.from_mesh(whole); b.faces.ensure_lookup_table()
    seen = set(); parts = []
    for f in b.faces:
        if f.index in seen: continue
        stack = [f]; comp = []
        while stack:
            g = stack.pop()
            if g.index in seen: continue
            seen.add(g.index); comp.append(g.index)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen: stack.append(h)
        vs = {v.index for i in comp for v in b.faces[i].verts}
        co = [b.verts[i].co.copy() for i in vs] if False else None
        parts.append(comp)
    info = []
    b.verts.ensure_lookup_table()
    for comp in parts:
        vs = {v for i in comp for v in b.faces[i].verts}
        lo = Vector((min(v.co.x for v in vs), min(v.co.y for v in vs), min(v.co.z for v in vs)))
        hi = Vector((max(v.co.x for v in vs), max(v.co.y for v in vs), max(v.co.z for v in vs)))
        info.append({"faces": set(comp), "lo": lo, "hi": hi, "c": (lo + hi) * 0.5, "dim": hi - lo})
    b.free()
    return info

def from_faces(faces):
    b = bmesh.new(); b.from_mesh(whole); b.faces.ensure_lookup_table()
    kill = [f for f in b.faces if f.index not in faces]
    bmesh.ops.delete(b, geom=kill, context='FACES')
    return b

def cut(b, planes, fill):
    for co, no in planes:  # 법선 쪽(바깥)을 지운다
        bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=co, plane_no=no, clear_outer=True)
        if not b.faces: return b
    if fill:
        bound = [e for e in b.edges if e.is_boundary]
        if bound:
            for f in bmesh.ops.holes_fill(b, edges=bound, sides=0)["faces"]: f.material_index = INNER
    return b

def voronoi_planes(points, n, gap):
    pts = points[:]; rng.shuffle(pts); seeds = []
    for p in pts:
        if all((p - s).length >= gap for s in seeds): seeds.append(p)
        if len(seeds) >= n: break
    kd = KDTree(len(seeds))
    for i, s in enumerate(seeds): kd.insert(s, i)
    kd.balance()
    out = []
    for i, s in enumerate(seeds):
        planes = [((co + s) * 0.5, (co - s).normalized()) for (co, j, d) in kd.find_n(s, 14) if j != i]
        out.append(planes)
    return out

CALM = float("__CALM__") if "__CALM__"[0] != "_" else 1.0   # 너무 멀리 날아간 종류는 다시 돌릴 때 줄인다
root = bpy.data.objects.new(NAME + "_Fractured", None); sc.collection.objects.link(root)
pieces = []
def emit(b, min_faces=6, thick=0.0):
    if b is None or len(b.faces) < min_faces:
        if b: b.free()
        return
    me = bpy.data.meshes.new("%s_Frag_%02d" % (NAME, len(pieces))); b.to_mesh(me); b.free()
    for m in mats: me.materials.append(m)
    c = sum((v.co for v in me.vertices), Vector()) / max(1, len(me.vertices))
    me.transform(Matrix.Translation(-c))
    ob = bpy.data.objects.new(me.name, me); ob.location = c; ob.parent = root; sc.collection.objects.link(ob)
    if thick > 0:
        mod = ob.modifiers.new("solid", 'SOLIDIFY'); mod.thickness = thick; mod.offset = -1.0
        mod.material_offset_rim = INNER - 0 if False else 0; mod.use_rim = True
        mod.material_offset_rim = INNER  # 두께 면 = 안쪽 재질(재질 0번 + INNER)
        with ctx(object=ob, active_object=ob, selected_objects=[ob]): bpy.ops.object.modifier_apply(modifier="solid")
    shrink = {"panel": 0.94, "shell": 0.97}.get(STYLE, 0.985)   # 이웃 조각과 겹쳐 시작하면 물리가 터진다 — 아주 조금 줄여 틈을 둔다
    ob.data.transform(Matrix.Scale(shrink, 4))
    pieces.append(ob)

# ---------- 재질 묶음별 나누기 ----------
if STYLE == "squash":  # 케이크·빵: 깨지지 않고 납작하게 뭉개진다(모양 키 애니메이션) — §82.8
    b = bmesh.new(); b.from_mesh(whole)
    me = bpy.data.meshes.new("%s_Squash" % NAME); b.to_mesh(me); b.free()
    for m in mats: me.materials.append(m)
    ob = bpy.data.objects.new(me.name, me); ob.parent = root; sc.collection.objects.link(ob)
    pieces.append(ob)
elif STYLE == "wood":   # 판자 묶음 단위(옆판 하나가 판자 2~4장씩 떨어져 나감) — 판자 부품을 가까운 것끼리 N개로 묶는다(k-평균)
    parts = loose_parts()
    big = [p for p in parts if max(p["dim"]) > 0.25] or parts
    cents = [p["c"].copy() for p in rng.sample(big, min(N_PIECES, len(big)))]
    for it in range(12):
        groups = [[] for _ in cents]
        for p in big: groups[min(range(len(cents)), key=lambda k: (cents[k] - p["c"]).length)].append(p)
        cents = [sum((p["c"] for p in g), Vector()) / len(g) if g else cents[k] for k, g in enumerate(groups)]
    faces = [set() for _ in cents]
    for p in parts: faces[min(range(len(cents)), key=lambda k: (cents[k] - p["c"]).length)] |= p["faces"]
    for fs in faces:
        if not fs: continue
        b0 = from_faces(fs)
        lo = Vector((min(v.co.x for v in b0.verts), min(v.co.y for v in b0.verts), min(v.co.z for v in b0.verts)))
        hi = Vector((max(v.co.x for v in b0.verts), max(v.co.y for v in b0.verts), max(v.co.z for v in b0.verts)))
        ext = hi - lo; c0 = (lo + hi) * 0.5
        if max(ext) < 0.6 or len(b0.faces) < 12: emit(b0, min_faces=4); continue
        b0.free()
        ax = max(range(3), key=lambda i: ext[i])            # 큰 판은 긴 쪽을 비스듬히 한 번 부러뜨린다(나무 단면)
        no = Vector((0, 0, 0)); no[ax] = 1
        tilt = Vector((rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5))); tilt[ax] = 0
        no = (no + tilt).normalized(); co = c0 + no * ext[ax] * rng.uniform(-0.15, 0.15)
        emit(cut(from_faces(fs), [(co, no)], fill=True), min_faces=4)
        emit(cut(from_faces(fs), [(co, -no)], fill=True), min_faces=4)
elif STYLE == "shell" and not ("Barrel" in NAME and "Crate" not in NAME):  # 기계·통·부스: 얇은 껍데기 조각(Voronoi, 구멍 안 메움 + 두께) — 수는 N개로
    pts = [v.co.copy() for v in whole.vertices]
    for planes in voronoi_planes(pts, N_PIECES, size / 6.0):
        b = bmesh.new(); b.from_mesh(whole)
        emit(cut(b, planes, fill=False), min_faces=10, thick=0.03)
elif STYLE == "shell":  # 드럼통: 둘레를 세로로 나누고(부채꼴) 가로로 한 번 — 껍데기 파편에 두께
    parts = loose_parts()
    bodies = [p for p in parts if p["dim"].z > 0.3]
    for p in parts:
        if p in bodies: continue
        best = min(bodies, key=lambda q: Vector((q["c"].x - p["c"].x, q["c"].y - p["c"].y)).length)
        best["faces"] |= p["faces"]
    K = max(4, N_PIECES // (2 * max(1, len(bodies))))
    for p in bodies:
        c = p["c"]; base = rng.uniform(0, math.tau)
        angles = [base + math.tau * (k + rng.uniform(-0.15, 0.15)) / K for k in range(K)]
        zsplit = p["lo"].z + p["dim"].z * rng.uniform(0.4, 0.6)
        for k in range(K):
            a0, a1 = angles[k], angles[(k + 1) % K] + (math.tau if k == K - 1 else 0)
            n0 = Vector((math.sin(a0), -math.cos(a0), 0)); n1 = Vector((-math.sin(a1), math.cos(a1), 0))
            for zp in ((Vector((0, 0, 1)),), (Vector((0, 0, -1)),)):
                planes = [(c, n0), (c, n1), (Vector((c.x, c.y, zsplit + rng.uniform(-0.05, 0.05))), zp[0])]
                emit(cut(from_faces(p["faces"]), planes, fill=False), min_faces=4, thick=0.025)
elif STYLE == "pole":  # 가는 물체(가로등·사탕 지팡이·막대 사탕): 높이 방향으로 2~4토막(비스듬한 단면) — 한쪽으로 함께 쓰러진다
    H = max(0.01, zmax - zmin); k = 2 if H < 3 else (3 if H < 7 else 4)
    cuts = [zmin + H * (i / k + rng.uniform(-0.07, 0.07)) for i in range(1, k)]
    segs = [None] + cuts + [None]
    for i in range(k):
        planes = []
        for z, sgn in ((segs[i], -1), (segs[i + 1], 1)):
            if z is None: continue
            tilt = Vector((rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), 0))
            planes.append((Vector((cen.x, cen.y, z)), (Vector((0, 0, sgn)) + tilt).normalized()))
        b = bmesh.new(); b.from_mesh(whole)
        emit(cut(b, planes, fill=True), min_faces=6)
elif STYLE in ("chunk", "room"):  # 덩어리(사탕·과자·돌)·술래방 벽: Voronoi + 단면
    pts = [v.co.copy() for v in whole.vertices]
    for planes in voronoi_planes(pts, N_PIECES, size / 6.0):
        b = bmesh.new(); b.from_mesh(whole)
        emit(cut(b, planes, fill=True), min_faces=10)
elif STYLE == "panel":  # 텐트: 천·기둥을 큰 판으로(구멍 메우지 않고 두께)
    pts = [v.co.copy() for v in whole.vertices]
    for planes in voronoi_planes(pts, N_PIECES, size / 7.0):
        b = bmesh.new(); b.from_mesh(whole)
        emit(cut(b, planes, fill=False), min_faces=10, thick=0.04)
print("pieces", len(pieces), round(time.time() - t0, 1), "s")

# ---------- 뭉개짐(모양 키): 키 30 %로 납작 + 아래·가운데가 옆으로 불룩 + 울퉁불퉁 + 짧게 출렁 ----------
if STYLE == "squash":
    ob = pieces[0]; H = max(0.01, zmax - zmin)
    ob.shape_key_add(name="Basis", from_mix=False); sk = ob.shape_key_add(name="Squash", from_mix=False)
    for i, v in enumerate(ob.data.vertices):
        p = v.co; h = (p.z - zmin) / H
        r = Vector((p.x - cen.x, p.y - cen.y, 0))
        bulge = 1.0 + 0.28 * math.sin(math.pi * min(1.0, h * 0.9 + 0.1)) + 0.06  # 가운데가 살짝 불룩(웅덩이처럼 퍼지지 않게)
        lump = 1.0 + 0.06 * math.sin(p.x * 9.1 + p.y * 7.3) * math.sin(p.z * 8.7)
        nz = zmin + (p.z - zmin) * 0.45 * (1.0 + 0.07 * math.sin(p.x * 6.0 + p.y * 5.0))  # 키 45 %
        q = Vector((cen.x, cen.y, 0)) + r * bulge * lump
        sk.data[i].co = Vector((q.x, q.y, nz))
    FRAMES = 50  # 소품 클립은 1.5초보다 길어야 한다(Request1119Tests)
    sc.frame_start, sc.frame_end = 1, FRAMES
    for f, val in ((1, 0.0), (3, 0.75), (5, 1.12), (7, 0.94), (9, 1.03), (11, 1.0), (FRAMES, 1.0)):
        sk.value = val; sk.keyframe_insert("value", frame=f)
    gz = zmin - 0.01
    gme = bpy.data.meshes.new("SimGround"); R = max(30, size * 6)
    gme.from_pydata([(-R, -R, gz), (R, -R, gz), (R, R, gz), (-R, R, gz)], [], [(0, 1, 2, 3)])
    ground = bpy.data.objects.new("SimGround", gme); sc.collection.objects.link(ground)
    gm = bpy.data.materials.new("SimGroundMat"); gm.use_nodes = True
    gpb = gm.node_tree.nodes.get("Principled BSDF")
    if gpb: gpb.inputs["Base Color"].default_value = (0.32, 0.31, 0.3, 1)
    gme.materials.append(gm)
    print("squash keyed", FRAMES)
# ---------- 강체 굽기: 1~3프레임 날려 보내기(애니메이션) → 4프레임부터 물리 → 키프레임으로 ----------
if STYLE != "squash":
    FRAMES = 90 if STYLE in ("panel", "room") else 60
    REST = {"wood": 0.12, "shell": 0.2, "chunk": 0.1, "panel": 0.05, "pole": 0.15, "room": 0.05}[STYLE]
    DENS = {"wood": 500, "shell": 300, "chunk": 900, "panel": 120, "pole": 600, "room": 1500}[STYLE]
    gme = bpy.data.meshes.new("SimGround"); R = max(30, size * 6)
    gz = min(min((o.matrix_world @ v.co).z for v in o.data.vertices) for o in pieces) - 0.01  # 두께(안쪽으로 붙임)까지 아래 — 바닥 판이 땅과 겹쳐 시작하면 터진다
    gme.from_pydata([(-R, -R, gz), (R, -R, gz), (R, R, gz), (-R, R, gz)], [], [(0, 1, 2, 3)])
    ground = bpy.data.objects.new("SimGround", gme); sc.collection.objects.link(ground)
    gm = bpy.data.materials.new("SimGroundMat"); gm.use_nodes = True
    gpb = gm.node_tree.nodes.get("Principled BSDF")
    if gpb: gpb.inputs["Base Color"].default_value = (0.32, 0.31, 0.3, 1)
    gme.materials.append(gm)
    with ctx(): bpy.ops.rigidbody.world_add()
    rw = sc.rigidbody_world; rw.substeps_per_frame = 10; rw.solver_iterations = 20
    sc.frame_start, sc.frame_end = 1, FRAMES
    rw.point_cache.frame_start = 1; rw.point_cache.frame_end = FRAMES
    for o in pieces + [ground]:
        with ctx(object=o, active_object=o, selected_objects=[o]): bpy.ops.rigidbody.object_add()
    ground.rigid_body.type = 'PASSIVE'; ground.rigid_body.collision_shape = 'BOX'; ground.rigid_body.friction = 0.9
    ground.rigid_body.collision_collections = [True] * 20
    # 층 나누기: 경계 상자가 닿는(0.3 m 여유) 조각끼리는 다른 층 1~19 — 예전에는 i % 19라 i와 i+19가 같은 층이었고 겹쳐 시작한 둘이 수십~수백 m 튕겨 나갔다
    boxes = {}
    for o in pieces:
        cs = [o.matrix_world @ vv.co for vv in o.data.vertices]
        boxes[o.name] = (Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))) - Vector((0.3, 0.3, 0.3)),
                         Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs))) + Vector((0.3, 0.3, 0.3)))
    def touch(a, b): return all(a[0][j] <= b[1][j] and b[0][j] <= a[1][j] for j in range(3))
    LAYER = {}
    for o in pieces:
        used = {LAYER[q.name] for q in pieces if q.name in LAYER and touch(boxes[o.name], boxes[q.name])}
        free = [k for k in range(1, 20) if k not in used]
        LAYER[o.name] = free[0] if free else 1 + len(LAYER) % 19
    dt = 2.0 / 30.0
    ta = rng.uniform(0, math.tau); TOPPLE = Vector((math.cos(ta), math.sin(ta), 0))
    for o in pieces:
        rb = o.rigid_body; rb.type = 'ACTIVE'; rb.collision_shape = 'CONVEX_HULL'
        # 조각끼리 부딪히면 겹친 채 시작하거나 파고들어 수백 m 튕겨 나갔다(술래방·울타리·텐트) — 조각은 땅하고만 부딪힌다(층을 나눔)
        rb.collision_collections = [i == LAYER[o.name] for i in range(20)]   # 이웃 조각과 다른 층(땅은 모든 층)
        d = o.dimensions; rb.mass = max(0.05, d.x * d.y * d.z * DENS * 0.5); rb.friction = 0.7; rb.restitution = REST
        rb.linear_damping = 0.3; rb.angular_damping = 0.5; rb.collision_margin = 0.003  # 땅에서 오래 미끄러지지 않게
        if STYLE in ("pole", "room", "panel"): rb.linear_damping = 0.25; rb.angular_damping = 0.4
        p = o.location.copy(); rel = p - cen
        hor = Vector((rel.x, rel.y, 0)); hor = hor.normalized() if hor.length > 1e-4 else Vector((1, 0, 0))
        hfrac = (p.z - zmin) / max(0.01, zmax - zmin)
        if STYLE == "panel":   # 텐트: 바깥으로 살짝 + 높은 조각일수록 늦게·아래로 — 주저앉음
            v = hor * rng.uniform(0.4, 1.4) + Vector((0, 0, -0.5 * hfrac))
        elif STYLE == "pole":  # 한쪽(TOPPLE)으로 넘어진다: 위 토막일수록 빠르게 옆으로
            v = TOPPLE * (0.3 + 1.6 * hfrac) * math.sqrt(max(1.0, zmax - zmin) / 3.0) + Vector((0, 0, 0.2))
        elif STYLE == "room":  # 술래방 벽: 바깥으로 무너져 내림(거대 괴물이 가운데에서 솟는다)
            v = hor * rng.uniform(1.0, 2.5) * (0.4 + hfrac) + Vector((0, 0, rng.uniform(0.0, 1.0)))
        else:                  # 소품: 바깥·위로 터짐(크기에 맞춤)
            s = math.sqrt(max(0.3, size))   # 크기에 맞춘 세기: 날아가는 거리가 물체 크기쯤(예전에는 벤치·울타리가 크기의 4~6배)
            v = hor * rng.uniform(0.8, 1.6) * s + Vector((0, 0, rng.uniform(0.8, 1.8) * s * (0.5 + hfrac)))
        w = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * rng.uniform(4, 9) / max(1.0, max(o.dimensions) * 0.8)  # 큰 조각은 천천히 돈다(끝이 빨라져 이웃을 쳐서 터졌다)
        if STYLE == "pole": w = Vector((0, 0, 1)).cross(TOPPLE) * (1.5 + 2.5 * hfrac)  # 쓰러지는 축
        v = v * CALM; w = w * CALM
        if CALM < 1: rb.linear_damping += 0.4; rb.angular_damping += 0.6
        o.rotation_mode = 'XYZ'
        o.location = p; o.rotation_euler = (0, 0, 0)
        o.keyframe_insert("location", frame=1); o.keyframe_insert("rotation_euler", frame=1)
        rb.kinematic = True; rb.keyframe_insert("kinematic", frame=1); rb.keyframe_insert("kinematic", frame=3)
        o.location = p + v * dt; o.rotation_euler = tuple(w * dt)
        o.keyframe_insert("location", frame=3); o.keyframe_insert("rotation_euler", frame=3)
        rb.kinematic = False; rb.keyframe_insert("kinematic", frame=4)
    with ctx(): bpy.ops.ptcache.free_bake_all(); bpy.ops.ptcache.bake_all(bake=True)
    # 헤드리스에서는 bake_to_keyframes가 화면 문맥을 요구한다 → 프레임마다 자세를 읽어 직접 키프레임으로(§89.14)
    poses = {o.name: [] for o in pieces}
    for f in range(1, FRAMES + 1):
        sc.frame_set(f)
        for o in pieces: poses[o.name].append(o.matrix_world.copy())
    with ctx(): bpy.ops.rigidbody.world_remove()
    for o in pieces:
        o.animation_data_clear()
        o.rotation_mode = 'QUATERNION'
        prev = None
        for f, M in enumerate(poses[o.name], start=1):
            loc, rot, scl = M.decompose()
            if prev is not None and prev.dot(rot) < 0: rot = -rot
            prev = rot
            o.location = loc; o.rotation_quaternion = rot
            o.keyframe_insert("location", frame=f); o.keyframe_insert("rotation_quaternion", frame=f)
    moved = []
    for f in (1, FRAMES):
        sc.frame_set(f); moved.append([o.matrix_world.translation.copy() for o in pieces])
    travel = sum((a - b).length for a, b in zip(moved[0], moved[1])) / len(pieces)
    low = min(min(v.co.z for v in o.data.vertices) + o.matrix_world.translation.z for o in pieces) if False else None
    far = sorted(((a - b).length, o.name) for a, b, o in zip(moved[0], moved[1], pieces))[-3:]
    print("farthest", [(round(d, 1), n[-7:]) for d, n in far])
    print("ratio %.2f" % (far[-1][0] / max(0.5, size)))
    print("baked", FRAMES, "frames, mean travel %.2f m" % travel, round(time.time() - t0, 1), "s")

# ---------- FBX(조각 + 애니메이션) ----------
for m in bpy.data.materials:
    import re
    base = re.sub(r"\.\d{3}$", "", m.name)
    if base != m.name and base not in bpy.data.materials: m.name = base
root.rotation_mode = "QUATERNION"; root.rotation_quaternion = UPROT.inverted()   # 원본 노드 좌표로 되돌림(조각 애니메이션은 뿌리 기준)
for o in bpy.data.objects: o.select_set(o == root or o.parent == root)
with ctx():
    bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={'EMPTY', 'MESH'}, add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_bones=False, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0,
        path_mode='AUTO', apply_unit_scale=True, mesh_smooth_type='FACE', use_mesh_modifiers=False)  # 모양 키(뭉개짐)도 함께
print("fbx", os.path.getsize(OUT) // 1024, "KB")
root.rotation_quaternion = (1, 0, 0, 0)   # 미리보기는 서 있게

video = None   # 헤드리스: 미리보기 렌더는 따로(EGL 없음)
FRAMES = FRAMES if 'FRAMES' in dir() else 0
print("DONE %s style=%s pieces=%d %.1fs video=%s" % (NAME, STYLE, len(pieces), time.time() - t0, video))
