# §89.24 새 지형 모델(클라우드 bpy): 1층 섬 r 85, 하늘 섬 r 68(공용), 폭 9 m 나선 경사로(길이 75%) → OUT/<이름>.fbx
import sys, os, math, time; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Matrix
import lib
from lib import start, finish
from hq_struct import hq_island, hq_sky_island, hq_switch_ramp
from hq_ao import vertex_ao
import hqmat, hqbake
OUT = os.environ.get("OUT", "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/cloud/m8924")
os.makedirs(OUT, exist_ok=True)
CAT = {
    "HOB_Island_Main85": (lambda: hq_island(85.0, 30.0, 15), 30.0),
    "HOB_Plateau_Sky68": (lambda: hq_sky_island(68.0, 6.0, 40.0, 1), 6.0),
    # 폭 9 m · 줄 간격 10.5 m · 한 줄 12.2 m → 길 약 72.5 m(예전 96.7 m의 75%), 오름 24 m
    "HOB_SwitchRamp_Wide_24m": (lambda: hq_switch_ramp(24.0, W=9.0, lane=10.5, leg=12.2), 0.0),
    # 2026-11-19 하늘 섬 고도 24 → 48 m: 같은 기울기(약 19°)로 한 줄 36.4 m → 길 약 145 m
    # "HOB_SwitchRamp_Wide_48m": (lambda: hq_switch_ramp(48.0, W=9.0, lane=10.5, leg=36.4), 0.0),
    # 2026-11-19 flat hairpin turns (rising ones were ~60 deg steep at the inner edge); only the three straight legs climb (~23 deg)
    "HOB_SwitchRamp_Wide_48m": (lambda: hq_switch_ramp(48.0, W=9.0, lane=10.5, leg=36.4, flat_turns=True), 0.0),
}
only = os.environ.get("ONLY", "")
bpy.ops.wm.read_factory_settings(use_empty=True)
hqmat.PREVIEW[0] = True
for name, (fn, drop) in CAT.items():
    if only and name not in only.split(","): continue
    t0 = time.time(); start(); ret = fn(); o = finish(name)
    if drop: o.data.transform(Matrix.Translation((0, 0, -drop))); o.data.update()
    for p in o.data.polygons: p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(42))
    hqbake.hq_materials(o)
    vertex_ao(o, dist=3.0)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, mesh_smooth_type='FACE',
                             use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False, colors_type='LINEAR', path_mode='STRIP')
    tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
    print("OBJ", name, tuple(round(d, 1) for d in o.dimensions), "bounds z", round(min(v.co.z for v in o.data.vertices), 1), round(max(v.co.z for v in o.data.vertices), 1), "tris", tris, "ret", ret, "%.0fs" % (time.time() - t0), flush=True)
    o.hide_set(True); o.hide_render = True
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "m8924.blend"))
