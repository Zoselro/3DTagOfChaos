# 임시 하늘 대포(HOB_SkyCannon): 받침(고정) + 회전대(SkyCannon_Turret) + 포신(SkyCannon_Barrel, 핀 높이 2.2 m) + 뒤 해치(SkyCannon_Hatch) + 뒤 계단
# Blender 축: 포구 = −Y(Unity +Z), 계단·해치 = +Y(Unity −Z). 원점 = 받침 가운데 바닥.
import bpy, bmesh, math, os
from mathutils import Vector as V, Matrix
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
def mat(name, rgb, metal=0.0, rough=0.5):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = rough
    return m
M = dict(pink=mat("SkyCannon_Pink", (0.95, 0.55, 0.62)), cream=mat("SkyCannon_Cream", (0.98, 0.92, 0.80)), gold=mat("SkyCannon_Gold", (0.95, 0.72, 0.25), 0.9, 0.3),
         choco=mat("SkyCannon_Choco", (0.35, 0.18, 0.09)), mint=mat("SkyCannon_Mint", (0.55, 0.88, 0.76)))
def obj(name, bm, m, parent=None, loc=(0, 0, 0)):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for f in me.polygons: f.use_smooth = True
    o = bpy.data.objects.new(name, me); o.data.materials.append(M[m]); sc.collection.objects.link(o)
    o.location = loc
    if parent: o.parent = parent
    return o
def cyl(r1, r2, h, seg=40, z0=0.0, axis="Z"):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=h)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, z0 + h / 2))
    if axis == "Y": bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(90), 3, "X"))
    return bm
def box(sx, sy, sz, c=(0, 0, 0)):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts); bmesh.ops.translate(bm, verts=bm.verts, vec=c); return bm
root = bpy.data.objects.new("HOB_SkyCannon", None); sc.collection.objects.link(root)
# 받침(고정): 크림 받침대 + 금 띠 + 초콜릿 바닥
obj("SkyCannon_Base", cyl(2.3, 2.0, 0.5), "choco", root)
obj("SkyCannon_BaseTop", cyl(2.0, 1.8, 0.35, z0=0.5), "cream", root)
obj("SkyCannon_BaseBand", cyl(2.05, 2.05, 0.12, z0=0.78), "gold", root)
# 뒤 계단(받침 +Y 쪽, 해치 높이까지 올라가는 계단 4칸)
for k in range(4):
    obj("SkyCannon_Step%d" % k, box(1.6, 0.55, 0.3 + k * 0.35, (0, 2.6 + (3 - k) * 0.55, (0.3 + k * 0.35) / 2)), "pink", root)
# 회전대(+ 포신 핀 받침 두 개)
turret = obj("SkyCannon_Turret", cyl(1.7, 1.6, 0.5, z0=0.0), "pink", root, loc=(0, 0, 0.9))
for s in (-1, 1):
    obj("SkyCannon_Cheek%s" % ("L" if s < 0 else "R"), box(0.35, 1.4, 1.5, (s * 1.25, 0, 0.5 + 0.75)), "cream", turret)
# 포신: 핀(로컬 원점)은 받침 바닥에서 2.2 m. 포구 −Y 2.8 m, 뒤 +Y 1.8 m. 쉬는 각도는 Unity 쪽에서(모델은 수평)
barrel = bpy.data.objects.new("SkyCannon_Barrel", None); sc.collection.objects.link(barrel); barrel.parent = turret; barrel.location = (0, 0, 1.3)
tube = cyl(0.75, 0.95, 4.6, seg=48, z0=-2.3, axis="Y"); bmesh.ops.translate(tube, verts=tube.verts, vec=(0, -0.5, 0))   # 포신 y −2.8(포구) ~ +1.8(뒤)
obj("SkyCannon_Tube", tube, "mint", barrel)
for y, r in ((-2.75, 0.95), (-1.6, 1.0), (0.4, 1.02), (1.6, 1.0)):
    obj("SkyCannon_Ring%.1f" % y, cyl(r, r, 0.22, seg=48, z0=-0.11, axis="Y"), "gold", barrel, loc=(0, y, 0))
mz = cyl(1.12, 1.12, 0.4, seg=48, z0=-0.2, axis="Y"); obj("SkyCannon_Muzzle", mz, "pink", barrel, loc=(0, -2.85, 0))
obj("SkyCannon_Bore", cyl(0.7, 0.7, 0.42, seg=40, z0=-0.21, axis="Y"), "choco", barrel, loc=(0, -2.86, 0))
obj("SkyCannon_Pin", cyl(0.22, 0.22, 2.9, seg=20, z0=-1.45, axis="Y"), "gold", barrel).rotation_euler = (0, 0, math.radians(90))
# 뒤 해치: 경첩 = 위쪽 뒤 끝(열리면 위로 젖혀짐)
hatch = bpy.data.objects.new("SkyCannon_Hatch", None); sc.collection.objects.link(hatch); hatch.parent = barrel; hatch.location = (0, 1.85, 0.8)
obj("SkyCannon_HatchLid", cyl(0.82, 0.82, 0.16, seg=40, z0=-0.08, axis="Y"), "pink", hatch, loc=(0, 0, -0.8))
obj("SkyCannon_HatchKnob", cyl(0.18, 0.12, 0.25, seg=16, z0=0, axis="Y"), "gold", hatch, loc=(0, 0.1, -0.8))
# 장식: 체리(포구 위)·딸기 리벳
cherry = bmesh.new(); bmesh.ops.create_uvsphere(cherry, u_segments=20, v_segments=12, radius=0.28); obj("SkyCannon_Cherry", cherry, "pink", barrel, loc=(0, -2.3, 1.05))
bpy.context.view_layer.update()
out = "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/cannon"
bpy.ops.wm.save_as_mainfile(filepath=out + "/HOB_SkyCannon.blend")
for o in sc.objects: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=out + "/HOB_SkyCannon.fbx", use_selection=True, object_types={"MESH", "EMPTY"}, apply_unit_scale=True, add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE")
# 미리보기: 쉬는 자세(30°)와 겨눈 자세(45°)·해치 열림
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 40
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sc.collection.objects.link(sun); sun.rotation_euler = (0.8, 0.2, 0.7); sun.data.energy = 3.5
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.8, 0.88, 0.98, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.7
gm = bmesh.new(); bmesh.ops.create_grid(gm, x_segments=1, y_segments=1, size=12); g = obj("ground", gm, "cream")
sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.render.resolution_x = 640; sc.render.resolution_y = 480
# 쿠키 크기 비교(2.27 m 기둥)
ck = cyl(0.42, 0.42, 2.27, seg=16); ckobj = obj("cookie_ref", ck, "choco", None, loc=(3.2, 3.6, 0))
for i, (pitch, hatch_a, loc, tgt) in enumerate(((30, 0, (9, -8, 4.5), (0, 0, 1.8)), (45, 115, (8, 9, 5), (0, 0, 2.0)))):
    barrel.rotation_euler = (math.radians(-pitch), 0, 0); hatch.rotation_euler = (math.radians(hatch_a), 0, 0)   # 포구(−Y)를 들어 올림·해치는 뒤 위로 젖힘
    cam.location = loc; cam.rotation_euler = (V(tgt) - V(loc)).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = out + "/prev_%d.png" % i; bpy.ops.render.render(write_still=True)
print("done")
