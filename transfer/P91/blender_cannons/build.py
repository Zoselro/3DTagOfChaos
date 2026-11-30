# §91 하늘 대포 6종(사용자 Meshy FBX) → 받침(바퀴)·포신·뒤 해치로 나누고 피벗·크기를 맞춰 FBX로 낸다.
import bpy, bmesh, sys, math, json, os
import numpy as np
from mathutils import Vector, Matrix
fbx, name, outdir = sys.argv[-3], sys.argv[-2], sys.argv[-1]
TARGET_R = 0.95; TRIS = 40000
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
src=[x for x in bpy.data.objects if x.type=='MESH'][0]
bpy.context.view_layer.objects.active=src; src.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
n0=sum(len(p.vertices)-2 for p in src.data.polygons)
m=src.modifiers.new("d","DECIMATE"); m.ratio=min(1.0,TRIS/n0); m.use_collapse_triangulate=True
bpy.ops.object.modifier_apply(modifier="d")
V=np.array([tuple(v.co) for v in src.data.vertices])
lo=V.min(0); hi=V.max(0); zmid=(lo[2]+hi[2])/2; ymid=(lo[1]+hi[1])/2; w=hi[1]-lo[1]
S=V[(V[:,2]>zmid)&(np.abs(V[:,1]-ymid)<0.3*w)]
c=S.mean(0); ax=np.linalg.svd(S-c,full_matrices=False)[2][0]
if ax[0]>0: ax=-ax                                   # 포구 = -X 쪽
d=S-c; t=d@ax; r=np.linalg.norm(d-np.outer(t,ax),axis=1)
Rb=float(np.median(r)); Rcut=float(np.percentile(r,96))*1.04
NB=24
def prof_bins(tmin_,tmax_):
    edges=np.linspace(tmin_,tmax_,NB+1); out=[]
    for i in range(NB):
        sel=r[(t>=edges[i])&(t<edges[i+1])]
        out.append(max(float(np.percentile(sel,98))*1.04 if len(sel)>20 else Rcut, Rb*1.06))
    return edges,out
tmin,tmax=float(np.percentile(t,0.5)),float(np.percentile(t,99.5)); L=tmax-tmin
pedges,prof=prof_bins(tmin-0.02*L,tmax+0.02*L)
def thr(tt):
    i=int(np.clip(np.searchsorted(pedges,tt)-1,0,NB-1)); return prof[i]
car=V[V[:,2]<c[2]-1.2*Rb]
tpin=float(((car.mean(0)-c)@ax)); tpin=min(max(tpin,tmin+0.3*L),tmax-0.3*L)
P=c+ax*tpin
# 면 나누기
bm=bmesh.new(); bm.from_mesh(src.data); bm.faces.ensure_lookup_table()
cls=[]
for f in bm.faces:
    q=np.array(tuple(f.calc_center_median())); dd=q-c; tt=float(dd@ax); rr=float(np.linalg.norm(dd-tt*ax))
    if rr<thr(tt) and tmin-0.03*L<=tt<=tmax+0.03*L and q[2]>c[2]-1.15*Rb:
        below=(q[2]-(c[2]+tt*ax[2]))<-0.45*Rb and abs(tt-tpin)<0.28*L   # 핀 둘레 포신 아래 껍질은 받침에도 남겨 요람처럼(구멍이 보이지 않게)
        cls.append(3 if below else 1)
    else: cls.append(0)
bm.free()
parts={}
for k,nm in [(0,"SkyCannon_CarriageMesh"),(1,"SkyCannon_BarrelMesh")]:
    o=src.copy(); o.data=src.data.copy(); o.name=nm; o.data.name=nm; bpy.context.collection.objects.link(o)
    b=bmesh.new(); b.from_mesh(o.data); b.faces.ensure_lookup_table()
    bmesh.ops.delete(b, geom=[f for i,f in enumerate(b.faces) if not (cls[i]==k or cls[i]==3)], context='FACES')
    b.to_mesh(o.data); b.free(); parts[k]=o
bpy.data.objects.remove(src, do_unlink=True)
# 해치: 포신 뒤 끝을 평면으로 깔끔하게 잘라 낸다(경계가 들쭉날쭉하지 않게)
bar=parts[1]
b=bmesh.new(); b.from_mesh(bar.data)
pc=Vector(c+ax*(tmin+0.12*L)); pn=Vector(ax)
res=bmesh.ops.bisect_plane(b, geom=b.verts[:]+b.edges[:]+b.faces[:], plane_co=pc, plane_no=pn)
b.faces.ensure_lookup_table()
back_faces=[f for f in b.faces if (f.calc_center_median()-pc).dot(pn)<0]
hb=bmesh.new(); hb.from_mesh(bar.data)  # placeholder
hb.free()
hat=bar.copy(); hat.data=bar.data.copy(); hat.name="SkyCannon_HatchMesh"; hat.data.name="SkyCannon_HatchMesh"; bpy.context.collection.objects.link(hat)
b.to_mesh(hat.data)
bmesh.ops.delete(b, geom=back_faces, context='FACES')
edges=[e for e in b.edges if e.is_boundary and all(abs((v.co-pc).dot(pn))<0.004 for v in e.verts)]
if edges: bmesh.ops.holes_fill(b, edges=edges, sides=0)
b.to_mesh(bar.data); b.free()
h2=bmesh.new(); h2.from_mesh(hat.data); h2.faces.ensure_lookup_table()
bmesh.ops.delete(h2, geom=[f for f in h2.faces if (f.calc_center_median()-pc).dot(pn)>=0], context='FACES')
edges=[e for e in h2.edges if e.is_boundary and all(abs((v.co-pc).dot(pn))<0.004 for v in e.verts)]
if edges: bmesh.ops.holes_fill(h2, edges=edges, sides=0)
h2.to_mesh(hat.data); h2.free()
old=parts.get(2)
if old is not None: bpy.data.objects.remove(old, do_unlink=True)
parts[2]=hat
# 변환: 핀을 원점으로 → 포신·해치는 수평으로 → 포구를 -Y로(90° Z) → 크기 → 바퀴 바닥 z=0
s=TARGET_R/Rb
tilt=math.asin(max(-1,min(1,ax[2])))
axis_perp=Vector(np.cross(ax,[0,0,1])).normalized()
T=Matrix.Translation(-Vector(P)); Rz=Matrix.Rotation(math.radians(90),4,'Z'); Sc=Matrix.Scale(s,4)
Rlvl=Matrix.Rotation(-tilt,4,axis_perp)   # 포신을 수평으로(아래로 tilt만큼)
for k,o in parts.items():
    M=Sc@Rz@((Rlvl if k>0 else Matrix.Identity(4))@T)
    o.data.transform(M)
carz=min((v.co.z for v in parts[0].data.vertices))
h=-carz
for o in parts.values(): o.data.transform(Matrix.Translation((0,0,h)))
# 피벗: 받침 = 바닥 가운데, 포신 = 핀(0,0,h), 해치 = 뒤 끝 위(경첩)
by=[v.co.y for v in parts[1].data.vertices]+[v.co.y for v in parts[2].data.vertices]
front=-min(by); back=max(by)                         # 포구 -Y
hinge=Vector((0, max(v.co.y for v in parts[2].data.vertices), h+TARGET_R*0.95))
def set_origin(o,p):
    o.data.transform(Matrix.Translation(-p)); o.location=p
set_origin(parts[1],Vector((0,0,h))); set_origin(parts[2],hinge)
parts[2].parent=parts[1]; parts[2].location=hinge-Vector((0,0,h))
for o in parts.values(): o.data.materials.clear()
mat=bpy.data.materials.new("SkyCannon_"+name)
for o in parts.values(): o.data.materials.append(mat)
tris={o.name:sum(len(p.vertices)-2 for p in o.data.polygons) for o in parts.values()}
os.makedirs(outdir,exist_ok=True)
info=dict(name=name,scale=s,pin_height=h,front=front,back=back,hinge=[hinge.x,hinge.y,hinge.z],tilt_deg=math.degrees(tilt),tris=tris,
          size=[max(v.co[i] for o in parts.values() for v in o.data.vertices)-min(v.co[i] for o in parts.values() for v in o.data.vertices) for i in range(3)])
json.dump(info,open(os.path.join(outdir,name+".json"),"w"),indent=1); print("INFO",json.dumps(info))
for o in bpy.data.objects: o.select_set(o.type=='MESH')
bpy.ops.export_scene.fbx(filepath=os.path.join(outdir,"SkyCannon_"+name+".fbx"), use_selection=True, object_types={'MESH'},
    axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP')
# 색 구분 미리보기
cols={0:(0.9,0.6,0.2,1),1:(0.3,0.6,1,1),2:(1,0.2,0.4,1)}
for k,o in parts.items():
    mm=bpy.data.materials.new("pv%d"%k); mm.use_nodes=True; mm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value=cols[k]; o.data.materials.clear(); o.data.materials.append(mm)
sc=bpy.context.scene
cam=bpy.data.objects.new("cam",bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera=cam
l=bpy.data.objects.new("sun",bpy.data.lights.new("sun","SUN")); l.data.energy=4; l.rotation_euler=(0.8,0.2,0.6); sc.collection.objects.link(l)
wd=bpy.data.worlds.new("w"); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes["Background"].inputs[1].default_value=0.8
sc.render.engine='CYCLES'; sc.cycles.samples=8; sc.render.resolution_x=500; sc.render.resolution_y=400
cen=Vector((0,0,h*0.7)); size=info["size"][1]*1.9
# 포신을 20° 들어 본다(게임의 쉬는 각도)
parts[1].rotation_euler=(math.radians(-20),0,0)
for i,(az,el) in enumerate([(60,15),(200,20)]):
    dvec=Vector((math.cos(math.radians(el))*math.sin(math.radians(az)), -math.cos(math.radians(el))*math.cos(math.radians(az)), math.sin(math.radians(el))))
    cam.location=cen+dvec*size; cam.rotation_euler=(cen-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=os.path.join(outdir,f"pv_{name}_{i}.png"); bpy.ops.render.render(write_still=True)
