import bpy, bmesh, random, time, os, re, sys
CL = "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/cloud"
os.makedirs(CL + "/fracout", exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
from mathutils import Vector, Matrix
from mathutils.kdtree import KDTree
NAME = os.environ["FR_NAME"]; INNER_RGB = tuple(float(x) for x in os.environ["FR_INNER"].split(","))
SRC = CL + "/frac/%s.obj" % NAME
OUT = CL + "/fracout/%s_Fractured.fbx" % NAME
t0 = time.time()
sc = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
    for d in list(coll):
        if d.users == 0: coll.remove(d)
bpy.ops.wm.obj_import(filepath=SRC)
objs = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith(NAME)]
for o in [o for o in bpy.data.objects if o.type == 'MESH' and o not in objs]: bpy.data.objects.remove(o, do_unlink=True)   # 소품(LOD0/LOD1)·밀 다발은 빼고 건물(외관·내부·움직이는 부품)만
# 2026-11-19 B안: FR_SCALE(7/2.7)로 원본(문 2.7 m 때 Unity에서 뽑은 OBJ)을 원점 기준으로 키운다 — 외관·문은 B 모델과 같은 배율
_FS = float(os.environ.get("FR_SCALE", "1"))
if _FS != 1.0:
    for _o in objs: _o.data.transform(Matrix.Scale(_FS, 4) @ _o.matrix_world); _o.matrix_world = Matrix.Identity(4)
doors = [o for o in objs if o.name.startswith("Door_")]
body = [o for o in objs if o not in doors]
# 합친 원본(조각용)
bm = bmesh.new(); mats = []; matidx = {}
for o in body:
    tmp = bmesh.new(); tmp.from_mesh(o.data); tmp.transform(o.matrix_world)
    remap = []
    for m in o.data.materials:
        key = m.name if m else "None"
        if key not in matidx: matidx[key] = len(mats); mats.append(m)
        remap.append(matidx[key])
    for f in tmp.faces:
        if remap: f.material_index = remap[min(f.material_index, len(remap) - 1)]
    me2 = bpy.data.meshes.new("tmp"); tmp.to_mesh(me2); tmp.free(); bm.from_mesh(me2); bpy.data.meshes.remove(me2)
inner = bpy.data.materials.new("M_Fracture_Inner_HOB")
inner.use_nodes = True
pb = inner.node_tree.nodes["Principled BSDF"]; pb.inputs["Base Color"].default_value = (*INNER_RGB, 1); pb.inputs["Roughness"].default_value = 0.9
mats.append(inner); INNER = len(mats) - 1
whole = bpy.data.meshes.new(NAME + "_whole"); bm.to_mesh(whole); bm.free()
for m in mats: whole.materials.append(m)
wo = bpy.data.objects.new(NAME + "_whole", whole); sc.collection.objects.link(wo)
dims = wo.dimensions.copy(); maxd = max(dims)
tri = len(whole.polygons)
ratio = min(1.0, 120000.0 / max(1, tri))
if ratio < 1.0:
    dec = wo.modifiers.new("dec", 'DECIMATE'); dec.ratio = ratio
dg = bpy.context.evaluated_depsgraph_get(); dmesh = bpy.data.meshes.new_from_object(wo.evaluated_get(dg))
bpy.data.objects.remove(wo, do_unlink=True); bpy.data.meshes.remove(whole)
for o in body: bpy.data.objects.remove(o, do_unlink=True)
N = max(30, min(60, int(round(1.5 * maxd))))
gap = maxd / 7.5
rng = random.Random(7)
verts = [v.co.copy() for v in dmesh.vertices]; rng.shuffle(verts)
seeds = []
for p in verts:
    if all((p - s).length >= gap for s in seeds): seeds.append(p)
    if len(seeds) >= N: break
kd = KDTree(len(seeds))
for i, s in enumerate(seeds): kd.insert(s, i)
kd.balance()
root = bpy.data.objects.new(NAME + "_Fractured", None); sc.collection.objects.link(root)
made = 0
for i, s in enumerate(seeds):
    b = bmesh.new(); b.from_mesh(dmesh)
    for (co, j, dist) in kd.find_n(s, 15):
        if j == i: continue
        bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(co + s) * 0.5, plane_no=(co - s).normalized(), clear_outer=True)
        if not b.faces: break
    if len(b.faces) < 12: b.free(); continue
    bound = [e for e in b.edges if e.is_boundary]
    if bound:
        for f in bmesh.ops.holes_fill(b, edges=bound, sides=0)["faces"]: f.material_index = INNER
    me = bpy.data.meshes.new("%s_Frag_%02d" % (NAME, made)); b.to_mesh(me); b.free()
    for m in mats: me.materials.append(m)
    c = sum((v.co for v in me.vertices), Vector()) / max(1, len(me.vertices))
    me.transform(Matrix.Translation(-c))
    ob = bpy.data.objects.new(me.name, me); ob.location = c; ob.parent = root; sc.collection.objects.link(ob)
    made += 1
bpy.data.meshes.remove(dmesh)
for k, d in enumerate(doors):
    me = d.data; me.transform(d.matrix_world)
    c = sum((v.co for v in me.vertices), Vector()) / max(1, len(me.vertices)); me.transform(Matrix.Translation(-c))
    d.matrix_world = Matrix.Translation(c); d.name = "%s_Frag_Door_%d" % (NAME, k); d.parent = root
# 재질 이름 뒤 .001 지우기(Unity가 이름으로 원래 재질에 다시 잇는다)
for m in bpy.data.materials:
    base = re.sub(r"\.\d{3}$", "", m.name)
    if base != m.name and base not in bpy.data.materials: m.name = base
os.makedirs(os.path.dirname(OUT), exist_ok=True)
for o in bpy.data.objects: o.select_set(o == root or o.parent == root)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={'EMPTY', 'MESH'}, add_leaf_bones=False, bake_anim=False, path_mode='STRIP', apply_unit_scale=True, mesh_smooth_type='FACE')
print("%s: %d fragments + %d doors, size %.1fx%.1fx%.1f, src tris %d -> %d%%, %.1fs, %d KB" % (NAME, made, len(doors), dims.x, dims.y, dims.z, tri, int(ratio * 100), time.time() - t0, os.path.getsize(OUT) // 1024))

# ===== 4방향 무너짐(bld82) =====
import math
FRAMES = 96
SRC = OUT
OUT = CL + "/fracout/%s_Collapse.fbx" % NAME
bpy.ops.wm.read_factory_settings(use_empty=True)

t0 = time.time(); rng = random.Random(82)
sc = bpy.context.scene
def ctx(**kw): return bpy.context.temp_override(scene=sc, **kw)

with ctx():
    if sc.rigidbody_world: bpy.ops.rigidbody.world_remove()
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.actions):
    for d in list(coll):
        if d.users == 0: coll.remove(d)
with ctx(): bpy.ops.import_scene.fbx(filepath=SRC)
sc.render.fps = 30; sc.render.fps_base = 1.0
root = next(o for o in bpy.data.objects if o.parent is None and o.type == 'EMPTY')
pieces = [o for o in root.children if o.type == 'MESH']
rest_local = {o.name: o.matrix_local.copy() for o in pieces}
ws = [o.matrix_world.translation.copy() for o in pieces]
zmin = min(min((o.matrix_world @ v.co).z for v in o.data.vertices) for o in pieces)
zmax = max(max((o.matrix_world @ v.co).z for v in o.data.vertices) for o in pieces)
cen = sum(ws, Vector()) / len(ws)
H = max(1.0, zmax - zmin)
print("pieces", len(pieces), "H %.1f" % H)

# ---------- 땅 ----------
gme = bpy.data.meshes.new("SimGround"); R = 200
GZ = zmin - 0.05
T = 4.0   # 두꺼운 땅 상자(두께 0 판은 무거운 조각이 뚫고 떨어지거나 튀어 올랐다)
vs = [(x, y, z) for z in (-T / 2, T / 2) for y in (-R, R) for x in (-R, R)]   # 강체 상자 모양은 물체 원점 가운데 — 원점을 상자 가운데에 둔다
gme.from_pydata(vs, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
ground = bpy.data.objects.new("SimGround", gme); sc.collection.objects.link(ground)
ground.location = (0, 0, GZ - T / 2)

DIRS = [Vector((1, 0, 0)), Vector((-1, 0, 0)), Vector((0, 1, 0)), Vector((0, -1, 0))]
track = {o.name: [] for o in pieces}   # 방향마다 FRAMES개 local 행렬
for di, D in enumerate(DIRS):
    for o in pieces:
        o.animation_data_clear(); o.matrix_local = rest_local[o.name]
    with ctx():
        if sc.rigidbody_world: bpy.ops.rigidbody.world_remove()
        bpy.ops.rigidbody.world_add()
    rw = sc.rigidbody_world; rw.substeps_per_frame = 10; rw.solver_iterations = 10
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
    for i, o in enumerate(pieces):
        rb = o.rigid_body; rb.type = 'ACTIVE'; rb.collision_shape = 'CONVEX_HULL'
        rb.collision_collections = [k == LAYER[o.name] for k in range(20)]   # 이웃 조각과 다른 층(땅은 모든 층) — 겹친 채 시작해 튕겨 나가지 않게
        d = o.dimensions; rb.mass = max(0.5, d.x * d.y * d.z * 450); rb.friction = 0.8; rb.restitution = 0.05
        rb.linear_damping = 0.35; rb.angular_damping = 0.5; rb.collision_margin = 0.01
        p = o.matrix_world.translation.copy(); rel = p - cen
        hor = Vector((rel.x, rel.y, 0)); hor = hor.normalized() if hor.length > 1e-3 else Vector((0, 0, 0))
        hfrac = (p.z - zmin) / H
        s = math.sqrt(H / 10.0)
        v = D * rng.uniform(1.0, 3.2) * (0.35 + hfrac) * s + hor * rng.uniform(0.0, 1.2) * s + Vector((0, 0, rng.uniform(0.0, 0.8)))
        w = (D.cross(Vector((0, 0, -1))) * rng.uniform(0.6, 1.6) + Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * 0.6) / max(1.0, max(d) * 0.5)
        rel_f = 1 + int(hfrac * 15) + rng.randint(0, 2)       # 아래부터 풀린다(위는 조금 늦게)
        low = min((o.matrix_world @ vv.co).z for vv in o.data.vertices)
        if low < zmin + 0.4:   # 땅에 닿은 조각(바닥·벽 밑동): 돌리면 땅을 파고들어 수백 m 튕겨 나갔다 — 돌지 않고 옆으로 조금만
            top = max((o.matrix_world @ vv.co).z for vv in o.data.vertices)
            if top - low > 3.0:   # 키 큰 벽 밑동(낮고 넓은 공방은 대부분 이것이라 거의 안 무너졌다): 땅에서 살짝 띄워 맞은 방향으로 넘어지게
                w = D.cross(Vector((0, 0, -1))) * rng.uniform(0.5, 0.9) / max(1.0, max(d) * 0.5)
                v = D * rng.uniform(1.2, 2.0) * s + Vector((0, 0, 0.9))
            else:
                w = Vector((0, 0, 0)); v = Vector((v.x, v.y, 0)) * 0.3 + Vector((0, 0, 0.3))
        o.rotation_mode = 'XYZ'
        base = o.matrix_local.copy()
        o.keyframe_insert("location", frame=1); o.keyframe_insert("rotation_euler", frame=1)
        o.keyframe_insert("location", frame=rel_f); o.keyframe_insert("rotation_euler", frame=rel_f)
        rb.kinematic = True; rb.keyframe_insert("kinematic", frame=1); rb.keyframe_insert("kinematic", frame=rel_f + 2)
        o.location = o.location + v * dt; o.rotation_euler = (o.rotation_euler.x + w.x * dt, o.rotation_euler.y + w.y * dt, o.rotation_euler.z + w.z * dt)
        o.keyframe_insert("location", frame=rel_f + 2); o.keyframe_insert("rotation_euler", frame=rel_f + 2)
        rb.kinematic = False; rb.keyframe_insert("kinematic", frame=rel_f + 3)
        o.matrix_local = base
    with ctx(): bpy.ops.ptcache.free_bake_all(); bpy.ops.ptcache.bake_all(bake=True)
    for f in range(1, FRAMES + 1):
        sc.frame_set(f)
        for o in pieces: track[o.name].append(o.matrix_world.copy())
    dist = sorted(((track[o.name][(di + 1) * FRAMES - 1].translation - track[o.name][di * FRAMES].translation).length, o.name) for o in pieces)
    print("dir", di, "farthest %.1f m (%s) median %.1f" % (dist[-1][0], dist[-1][1][-7:], dist[len(dist) // 2][0]), round(time.time() - t0, 1), "s")
    with ctx(): bpy.ops.rigidbody.world_remove()
    for o in pieces:
        if o.rigid_body:
            with ctx(object=o, active_object=o, selected_objects=[o]): bpy.ops.rigidbody.object_remove()

# ---------- 애니메이션만 든 빈 물체(이름 = 조각 이름) ----------
for o in pieces: o.animation_data_clear()
root_name = root.name; root_mw = root.matrix_world.copy()
names = [o.name for o in pieces]
root.name = root_name + "_src"
for o in pieces: o.name = o.name + "_src"
nroot = bpy.data.objects.new(root_name, None); sc.collection.objects.link(nroot); nroot.matrix_world = root_mw
inv_root = root_mw.inverted()
empties = []
for n in names:
    e = bpy.data.objects.new(n, None); sc.collection.objects.link(e); e.parent = nroot; e.matrix_parent_inverse = Matrix.Identity(4)
    e.rotation_mode = 'QUATERNION'; e.empty_display_size = 0.2; empties.append(e)
for di in range(len(DIRS)):
    for f in range(FRAMES):
        fr = di * FRAMES + f + 1
        for n, e in zip(names, empties):
            e.matrix_basis = inv_root @ track[n][di * FRAMES + f]
            e.keyframe_insert("location", frame=fr); e.keyframe_insert("rotation_quaternion", frame=fr); e.keyframe_insert("scale", frame=fr)
sc.frame_start, sc.frame_end = 1, FRAMES * len(DIRS)
for o in bpy.data.objects: o.select_set(o == nroot or o.parent == nroot)
with ctx():
    bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={'EMPTY'}, add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_bones=False, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0, apply_unit_scale=True)
print("DONE %s pieces=%d frames=%d fbx %d KB %.1fs" % (NAME, len(pieces), FRAMES * len(DIRS), os.path.getsize(OUT) // 1024, time.time() - t0))
