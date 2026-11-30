# §93-7 하늘 대포 뒷문을 깨지지 않은 모양으로: 잘라 냈던 뒤 끝(옛 해치)을 포신에 다시 붙여 뒤를 막고,
# 둥근 뒤 끝(돔)에 맞춘 새 둥근 문(두꺼운 판 + 테두리 + 손잡이 + 경첩)과 문 아래 어두운 입구(검은 원 + 테두리)를 만든다.
# 이름은 그대로: SkyCannon_BarrelMesh(원점 = 핀), SkyCannon_HatchMesh(새 문, 원점 = 위 경첩), + SkyCannon_HatchHoleMesh(포신 자식).
import bpy, bmesh, sys, math, json, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
fbx, out, preview = sys.argv[-3], sys.argv[-2], sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
objs = {o.name: o for o in bpy.data.objects if o.type == 'MESH'}
bar, hat, car = objs['SkyCannon_BarrelMesh'], objs['SkyCannon_HatchMesh'], objs['SkyCannon_CarriageMesh']
for o in bpy.data.objects:
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
# 가져오기가 붙인 축 회전·크기를 메시에 굽는다(원래 build.py가 내보낼 때처럼 회전 없는 상태 — 자식 위치가 돌아가지 않게)
for o in (hat, bar, car):
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
bpy.ops.object.select_all(action='DESELECT')
for o in (hat, bar, car): o.select_set(True)
bpy.context.view_layer.objects.active = bar
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
pin = bar.matrix_world.translation.copy()

# 1) 옛 해치를 포신에 다시 붙인다(뒤가 막힌 원래 모양)
mw = hat.matrix_world.copy(); hat.parent = None; hat.matrix_world = mw
bpy.ops.object.select_all(action='DESELECT')
hat.select_set(True); bar.select_set(True); bpy.context.view_layer.objects.active = bar
bpy.ops.object.join()
bar = bpy.context.view_layer.objects.active; bar.name = bar.data.name = 'SkyCannon_BarrelMesh'

# 2) 뒤 끝 돔 모양 재기(+Y = 뒤): 가운데에서 바깥으로 광선
dg = bpy.context.evaluated_depsgraph_get()
m = bar.evaluated_get(dg).to_mesh(); m.transform(bar.matrix_world)
tree = BVHTree.FromPolygons([v.co.copy() for v in m.vertices], [tuple(p.vertices) for p in m.polygons])
def back_y(x, z):
    h = tree.ray_cast(Vector((x, 20.0, z)), Vector((0, -1, 0)))
    return h[0].y if h[0] else None
y0 = back_y(0, pin.z)
rmax = 0.0
for i in range(1, 40):
    r = i * 0.04
    ys = [back_y(r * math.cos(a), pin.z + r * math.sin(a)) for a in (0, math.pi / 2, math.pi, 1.5 * math.pi)]
    if any(y is None or y < y0 - 0.9 for y in ys): break
    rmax = r
Rd = round(0.7 * rmax, 3)                      # 문 반지름(뒤 끝 둥근 면의 안쪽)
samples = []
for r in (Rd * 0.5, Rd, Rd * 1.15):
    for a in range(0, 360, 30):
        y = back_y(r * math.cos(math.radians(a)), pin.z + r * math.sin(math.radians(a)))
        if y is not None: samples.append((r, y))
k = max(0.0, sum((y0 - y) * r * r for r, y in samples) / max(1e-6, sum(r ** 4 for r, _ in samples)))
def dome(r): return y0 - k * r * r
# 실제 면이 맞춘 돔보다 튀어나온 곳까지 덮도록 들뜸
lift = max([0.0] + [y - dome(r) for r, y in samples if r <= Rd * 1.02]) + 0.02
print("DOME", json.dumps(dict(y0=y0, rmax=rmax, Rd=Rd, k=k, lift=lift)))

def surf(r, extra): return dome(r) + lift + extra

def cap_mesh(name, radius, y_extra_out, y_extra_in, rings=10, seg=48, side=True):
    bm = bmesh.new()
    def layer(extra):
        vs = [[bm.verts.new((0, surf(0, extra), pin.z))]]
        for i in range(1, rings + 1):
            r = radius * i / rings
            vs.append([bm.verts.new((r * math.cos(2 * math.pi * j / seg), surf(r, extra), pin.z + r * math.sin(2 * math.pi * j / seg))) for j in range(seg)])
        return vs
    top = layer(y_extra_out)
    for j in range(seg): bm.faces.new((top[0][0], top[1][j], top[1][(j + 1) % seg]))
    for i in range(1, rings):
        for j in range(seg): bm.faces.new((top[i][j], top[i + 1][j], top[i + 1][(j + 1) % seg], top[i][(j + 1) % seg]))
    if y_extra_in is not None:
        bot = layer(y_extra_in)
        for j in range(seg): bm.faces.new((bot[0][0], bot[1][(j + 1) % seg], bot[1][j]))
        for i in range(1, rings):
            for j in range(seg): bm.faces.new((bot[i][j], bot[i][(j + 1) % seg], bot[i + 1][(j + 1) % seg], bot[i + 1][j]))
        if side:
            for j in range(seg): bm.faces.new((top[rings][j], bot[rings][j], bot[rings][(j + 1) % seg], top[rings][(j + 1) % seg]))
    return bm

def add_torus(bm, center_r, tube, extra, seg=48, tseg=10, z_off=0.0, x_off=0.0, ring_radius=None, along_surface=True):
    # 문 둘레(반지름 center_r)를 따라가는 고리 — 돔 면 위에 앉는다
    rings = []
    for j in range(seg):
        a = 2 * math.pi * j / seg
        c = Vector((x_off + center_r * math.cos(a), surf(center_r, extra), pin.z + z_off + center_r * math.sin(a)))
        radial = Vector((math.cos(a), 0, math.sin(a)))
        normal = Vector((0, 1, 0))
        rings.append([bm.verts.new(c + (radial * math.cos(2 * math.pi * t / tseg) + normal * math.sin(2 * math.pi * t / tseg)) * tube) for t in range(tseg)])
    for j in range(seg):
        for t in range(tseg):
            a, b = rings[j], rings[(j + 1) % seg]
            bm.faces.new((a[t], b[t], b[(t + 1) % tseg], a[(t + 1) % tseg]))

def add_cylinder_x(bm, center, length, radius, seg=16):
    l = [bm.verts.new(center + Vector((-length / 2, radius * math.cos(2 * math.pi * i / seg), radius * math.sin(2 * math.pi * i / seg)))) for i in range(seg)]
    r = [bm.verts.new(center + Vector((length / 2, radius * math.cos(2 * math.pi * i / seg), radius * math.sin(2 * math.pi * i / seg)))) for i in range(seg)]
    for i in range(seg): bm.faces.new((l[i], l[(i + 1) % seg], r[(i + 1) % seg], r[i]))
    bm.faces.new(list(reversed(l))); bm.faces.new(r)

def add_sphere(bm, center, radius):
    res = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=radius)
    bmesh.ops.translate(bm, verts=res['verts'], vec=center)

# 3) 새 문: 두께 7 cm 판 + 굵은 테두리 + 아래 손잡이(고리) + 위 경첩 2개
TH = 0.07
bm = cap_mesh("door", Rd, TH, 0.0)
add_torus(bm, Rd, 0.05, TH * 0.5)
add_torus(bm, Rd * 0.62, 0.018, TH)                       # 안쪽 장식 고리
hx = 0.0; hz = -Rd * 0.62
add_sphere(bm, Vector((0, surf(Rd * 0.62, TH) + 0.05, pin.z + hz)), 0.065)   # 손잡이 둥근 꼭지
for s in (-1, 1):
    add_cylinder_x(bm, Vector((s * Rd * 0.42, surf(Rd, TH * 0.5) + 0.01, pin.z + Rd + 0.02)), Rd * 0.32, 0.055)
    add_sphere(bm, Vector((s * Rd * 0.55, surf(Rd * 0.8, TH) + 0.015, pin.z - Rd * 0.25)), 0.03)   # 리벳
uv = bm.loops.layers.uv.new("UVMap")
for f in bm.faces:
    for lp in f.loops: lp[uv].uv = (0.5 + lp.vert.co.x / (2 * Rd + 0.3), 0.5 + (lp.vert.co.z - pin.z) / (2 * Rd + 0.3))
door = bpy.data.objects.new('SkyCannon_HatchMesh', bpy.data.meshes.new('SkyCannon_HatchMesh')); bm.to_mesh(door.data); bm.free()
bpy.context.collection.objects.link(door)
hinge = Vector((0, surf(Rd, TH * 0.5) + 0.01, pin.z + Rd + 0.02))
pivot = hinge + Vector((0, 0.3, 0.06))   # 회전 중심을 뒤로 — 115° 열릴 때 문이 포신 윗면을 파고들지 않게
door.data.transform(Matrix.Translation(-pivot)); door.location = pivot

# 4) 문 아래 입구: 검은 원(속이 깊어 보이게 가운데가 더 어두운 단면) + 금속 테두리
bm = cap_mesh("hole", Rd * 0.94, -0.015, None)
hole_faces = list(bm.faces)
bmesh.ops.reverse_faces(bm, faces=hole_faces)   # 한 겹 면: 바깥(+Y, 뒤쪽)을 보게(Unity는 뒷면을 그리지 않는다)
add_torus(bm, Rd * 0.98, 0.04, 0.0)
for f in bm.faces: f.material_index = 0 if f in hole_faces else 1
uv = bm.loops.layers.uv.new("UVMap")
for f in bm.faces:
    for lp in f.loops: lp[uv].uv = (0.5, 0.5)
hole = bpy.data.objects.new('SkyCannon_HatchHoleMesh', bpy.data.meshes.new('SkyCannon_HatchHoleMesh')); bm.to_mesh(hole.data); bm.free()
bpy.context.collection.objects.link(hole)
hole.data.transform(Matrix.Translation(-pin)); hole.location = pin

# 재질 이름(Unity 설정이 이름으로 바꿔 끼운다): 몸통 = 원래 하나, 문 = Door, 입구 = Hole + Door
body_mat = car.data.materials[0] if car.data.materials else bpy.data.materials.new("SkyCannon")
mdoor = bpy.data.materials.new("SkyCannon_Door"); mhole = bpy.data.materials.new("SkyCannon_Hole")
door.data.materials.append(mdoor)
hole.data.materials.append(mhole); hole.data.materials.append(mdoor)
for o in (bar, car):
    o.data.materials.clear(); o.data.materials.append(body_mat)
# 부모: 문·입구 = 포신 자식(포신과 함께 든다)
for o in (door, hole):
    wpos = o.location.copy()
    o.parent = bar; o.matrix_parent_inverse.identity(); o.location = wpos - bar.location   # 포신은 회전·크기 없음(원래 build.py와 같은 방식)
for o in bpy.data.objects: o.select_set(o.type == 'MESH')
os.makedirs(os.path.dirname(out), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'},
    axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP')
print("INFO", json.dumps(dict(pin=list(pin), hinge=list(pivot), Rd=Rd, tris={o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in (bar, car, door, hole)})))

# 미리보기: 닫힘 / 열림(115°)
cols = {'SkyCannon_BarrelMesh': (0.85, 0.55, 0.3, 1), 'SkyCannon_CarriageMesh': (0.6, 0.35, 0.2, 1)}
pv = {}
for o in (bar, car):
    mm = bpy.data.materials.new("pv" + o.name); mm.use_nodes = True; mm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = cols[o.name]
    o.data.materials.clear(); o.data.materials.append(mm)
for mat, c, met in ((mdoor, (0.78, 0.52, 0.28, 1), 0.5), (mhole, (0.03, 0.025, 0.025, 1), 0.0)):
    mat.use_nodes = True; b = mat.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = c; b.inputs["Metallic"].default_value = met; b.inputs["Roughness"].default_value = 0.4
sc = bpy.context.scene
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
l = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); l.data.energy = 4; l.rotation_euler = (0.9, 0.3, 2.4); sc.collection.objects.link(l)
wd = bpy.data.worlds.new("w"); sc.world = wd; wd.use_nodes = True; wd.node_tree.nodes["Background"].inputs[1].default_value = 0.9
sc.render.engine = 'CYCLES'; sc.cycles.samples = 12; sc.render.resolution_x = 560; sc.render.resolution_y = 420
cen = Vector((0, y0 - 0.3, pin.z))
for i, ang in enumerate((0, 115)):
    door.rotation_euler = (math.radians(ang), 0, 0)
    d = Vector((0.45, 1.0, 0.35)).normalized()
    cam.location = cen + d * 4.2; cam.rotation_euler = (cen - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = f"{preview}_{i}.png"; bpy.ops.render.render(write_still=True)
