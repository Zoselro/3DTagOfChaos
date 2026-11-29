import bpy, math
from mathutils import Matrix, Quaternion, Vector, Euler
arm = bpy.data.objects['Monster_Rig']
IDLE = 'Monster_Rig|Monster_Rig|Monster_Idle'
NAME = 'Monster_Roar'
END = 163            # 5.4 s @ 30 fps — matches 'monster appear roar' sound (Request1127 part 14 Q5)
OLD_END = 135
FPS = 30
BONES = ['Thigh_BL', 'Thigh_BR', 'Thigh_FL', 'Thigh_FR', 'Pelvis', 'Chest', 'Spring_Neck', 'Head', 'Hat', 'Spring_Arm', 'Cupcake_Pink', 'Cupcake_Green', 'Spring_Tail', 'Tail_Puff']
def smooth(a, b, t):
    t = min(1.0, max(0.0, (t - a) / (b - a))) if b != a else (1.0 if t >= b else 0.0)
    return t * t * (3 - 2 * t)
def track(keys, f):
    if f <= keys[0][0]: return keys[0][1]
    for (f0, v0, _), (f1, v1, e) in zip(keys, keys[1:]):
        if f <= f1:
            t = (f - f0) / (f1 - f0)
            if e == 'snap': t = 1 - (1 - t) ** 4          # bursts to the pose, then settles
            elif e == 'smooth': t = t * t * (3 - 2 * t)
            elif e == 'back':                            # overshoot then settle
                s = 2.2; t = 1 + (s + 1) * (t - 1) ** 3 + s * (t - 1) ** 2
            if isinstance(v0, tuple): return tuple(a + (b - a) * t for a, b in zip(v0, v1))
            return v0 + (v1 - v0) * t
    return keys[-1][1]
def noise(f, seed, hz=(11.0, 17.0, 23.0)):
    t = f / FPS
    return sum(math.sin(2 * math.pi * h * t + seed * (i + 1) * 1.7) / (i + 1) for i, h in enumerate(hz)) / 1.83
def world_rot(x, y, z):
    return (Matrix.Rotation(math.radians(z), 3, 'Z') @ Matrix.Rotation(math.radians(y), 3, 'Y') @ Matrix.Rotation(math.radians(x), 3, 'X'))
def shake(f):
    return 0.35 * smooth(14, 22, f) * (1 - smooth(38, 44, f)) + 1.0 * smooth(54, 60, f) * (1 - smooth(96, 104, f))
CHEST_X = [(1, 0, 'smooth'), (12, 12, 'smooth'), (40, 10, 'hold'), (52, -6, 'back'), (98, -5, 'hold'), (114, 2, 'smooth'), (120, -1, 'smooth'), (135, 0, 'smooth')]
CHEST_Y = [(1, 0, 'smooth'), (135, 0, 'smooth')]
PELV_X = [(1, 0, 'smooth'), (12, 4, 'smooth'), (40, 4, 'hold'), (52, -26, 'back'), (98, -24, 'hold'), (114, 1, 'smooth'), (120, -1, 'smooth'), (135, 0, 'smooth')]
PELV_Z = [(1, 0, 'smooth'), (12, -0.04, 'smooth'), (40, -0.04, 'hold'), (52, 0.02, 'back'), (98, 0.02, 'hold'), (116, -0.03, 'smooth'), (124, 0, 'smooth'), (135, 0, 'smooth')]
HEAD = [(1, (0, 0, 0), 'smooth'), (12, (22, 0, 18), 'smooth'),
        (40, (20, 0, 16), 'hold'),
        (52, (-25, 35, 0), 'smooth'),
        (58, (-62, 40, 6), 'back'), (82, (-58, 150, -8), 'smooth'), (98, (-55, 158, -6), 'hold'),
        (102, (-20, 62, 10), 'snap'), (107, (-16, 58, 12), 'hold'),
        (110, (0, -14, -6), 'snap'), (116, (0, 0, 0), 'smooth'), (135, (0, 0, 0), 'smooth')]
NECK_S = [(1, 1.0, 'smooth'), (12, 0.85, 'smooth'), (40, 0.88, 'hold'), (52, 1.15, 'smooth'), (60, 1.45, 'back'), (98, 1.4, 'hold'), (110, 0.95, 'snap'), (120, 1.0, 'smooth'), (135, 1.0, 'smooth')]
HEAD_UP = [(1, 0.0, 'smooth'), (12, -0.06, 'smooth'), (40, -0.05, 'hold'), (52, 0.05, 'smooth'), (60, 0.15, 'back'), (98, 0.14, 'hold'), (110, -0.01, 'snap'), (120, 0, 'smooth'), (135, 0, 'smooth')]
CHEST_S = [(1, 1.0, 'smooth'), (12, 0.97, 'smooth'), (52, 1.0, 'smooth'), (57, 1.08, 'back'), (98, 1.06, 'hold'), (112, 1.0, 'smooth'), (135, 1.0, 'smooth')]
HAT = [(1, (0.0, 0.0), 'smooth'), (55, (0.0, 0.0), 'hold'), (59, (0.14, 40.0), 'snap'), (70, (0.05, 25.0), 'smooth'), (98, (0.03, 20.0), 'hold'), (112, (0.0, 0.0), 'smooth'), (135, (0.0, 0.0), 'smooth')]
TAIL_X = [(1, 0, 'smooth'), (12, 10, 'smooth'), (52, -40, 'back'), (98, -38, 'hold'), (116, 0, 'smooth'), (135, 0, 'smooth')]
def arm_flail(f, seed, amp):
    env = 0.25 * smooth(14, 22, f) * (1 - smooth(38, 44, f)) + smooth(52, 58, f) * (1 - smooth(100, 110, f))
    t = f / FPS
    return (amp * env * math.sin(2 * math.pi * 3.2 * t + seed), amp * 0.6 * env * math.sin(2 * math.pi * 4.7 * t + seed * 2.3), amp * 0.4 * env * math.sin(2 * math.pi * 2.1 * t + seed * 0.7))

# Re-time (part 14): the sound is loud 0.1-3.0 s and fades out by 4.2 s, so the old 4.5 s clip (twitchy wind-up 0.4-1.3 s,
# roar 1.7-3.3 s) is warped: short crouch, head thrown back at ~0.4 s, roar held to 2.9 s, snap back, settle by 4.3 s, then rest.
WARP = [(0.0, 1), (0.15, 12), (0.20, 40), (0.30, 52), (0.50, 58), (1.80, 82), (2.90, 98), (3.05, 102), (3.15, 107),
        (3.25, 110), (3.50, 116), (3.70, 120), (3.90, 124), (4.30, 135)]
def old_frame(f):
    t = (f - 1) / FPS
    if t >= WARP[-1][0]: return float(OLD_END)
    for (t0, f0), (t1, f1) in zip(WARP, WARP[1:]):
        if t <= t1: return f0 + (f1 - f0) * (t - t0) / (t1 - t0)
    return float(OLD_END)

def delta_for(name, f):
    s = shake(f)
    loc = Vector((0, 0, 0)); scl = None
    if name in ('Thigh_BL', 'Thigh_BR'):
        R = world_rot(-track(PELV_X, f), 0, 0)   # back legs stay under the body while the hips tilt
    elif name in ('Thigh_FL', 'Thigh_FR'):
        seed = 0.0 if name == 'Thigh_FL' else math.pi
        env = smooth(52, 58, f) * (1 - smooth(98, 112, f))
        R = world_rot(env * (-22 + 26 * math.sin(2 * math.pi * 2.6 * f / FPS + seed)), 0, 0)  # front paws claw the air
    elif name == 'Pelvis':
        R = world_rot(track(PELV_X, f) + 1.2 * s * noise(f, 1), 0, 0); loc = Vector((0, 0, track(PELV_Z, f)))
    elif name == 'Chest':
        R = world_rot(track(CHEST_X, f) + 2.5 * s * noise(f, 2), track(CHEST_Y, f) + 2.0 * s * noise(f, 3), 1.5 * s * noise(f, 4))
        c = track(CHEST_S, f); scl = (c, c, c)
    elif name == 'Head':
        p, r, y = track(HEAD, f)
        R = world_rot(p + 6 * s * noise(f, 5), r + 7 * s * noise(f, 6), y + 5 * s * noise(f, 7))
        loc = Vector((0, 0, track(HEAD_UP, f)))
    elif name == 'Spring_Neck':
        p, r, y = track(HEAD, f)
        R = world_rot(p * 0.5, r * 0.35, y * 0.5); ns = track(NECK_S, f); scl = (1.0, ns, 1.0)
    elif name == 'Hat':
        up, spin = track(HAT, f); R = world_rot(-spin * 0.4 + 4 * s * noise(f, 8), spin * 0.3, spin); loc = Vector((0, 0, up))
    elif name in ('Spring_Arm', 'Cupcake_Pink', 'Cupcake_Green'):
        seed, amp = {'Spring_Arm': (0.3, 55), 'Cupcake_Pink': (1.9, 30), 'Cupcake_Green': (3.1, 35)}[name]
        a, b, c = arm_flail(f, seed, amp); R = world_rot(a, b, c)
    elif name in ('Spring_Tail', 'Tail_Puff'):
        k = 1.0 if name == 'Spring_Tail' else 1.3
        R = world_rot(track(TAIL_X, f) * k + 8 * s * noise(f, 9 + k), 6 * s * noise(f, 11 + k), 10 * s * noise(f, 12 + k))
    else:
        R = Matrix.Identity(3)
    return R, loc, scl
act_idle = bpy.data.actions[IDLE]
arm.animation_data.action = act_idle
if act_idle.slots: arm.animation_data.action_slot = act_idle.slots[0]
idle = {}
for f in range(1, END + 1):
    bpy.context.scene.frame_set(f)
    idle[f] = {n: (arm.pose.bones[n].rotation_quaternion.copy(), arm.pose.bones[n].location.copy(), arm.pose.bones[n].scale.copy()) for n in BONES}
old = bpy.data.actions.get(NAME)
if old: bpy.data.actions.remove(old)
act = act_idle.copy(); act.name = NAME
arm.animation_data.action = act
if act.slots: arm.animation_data.action_slot = act.slots[0]
cb = act.layers[0].strips[0].channelbags[0]
for fc in list(cb.fcurves):
    if '"' in fc.data_path and fc.data_path.split('"')[1] in BONES: cb.fcurves.remove(fc)
for f in range(1, END + 1):
    for n in BONES:
        pb = arm.pose.bones[n]; M = arm.data.bones[n].matrix_local.to_3x3()
        q0, l0, s0 = idle[f][n]
        R, loc, scl = delta_for(n, old_frame(f))
        local = (M.inverted() @ R @ M).to_quaternion()
        pb.rotation_quaternion = local @ q0
        pb.location = l0 + M.inverted() @ loc
        pb.scale = Vector(scl) if scl else s0
        pb.keyframe_insert('rotation_quaternion', frame=f, group=n)
        pb.keyframe_insert('location', frame=f, group=n)
        pb.keyframe_insert('scale', frame=f, group=n)
for fc in cb.fcurves:
    kps = fc.keyframe_points
    for i in range(len(kps) - 1, -1, -1):
        if kps[i].co.x > END: kps.remove(kps[i])
    fc.update()
sc = bpy.context.scene
sc.frame_start, sc.frame_end = 1, END
sc.render.fps = FPS
act.use_fake_user = True
act.name = NAME
print("made", act.name, len(cb.fcurves), "fcurves", act.frame_range[:])
