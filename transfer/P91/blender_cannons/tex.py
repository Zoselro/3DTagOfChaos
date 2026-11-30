import bpy, numpy as np, os, sys
d=sys.argv[-1]
names=["WheatToAlmond","WheatToChoco","AlmondToWheat","AlmondToChoco","ChocoToWheat","ChocoToAlmond"]
sc=bpy.context.scene
for n in names:
    for k,q in [("color",92),("normal",95)]:
        im=bpy.data.images.load(f"{d}/tex/SkyCannon_{n}_{k}.png")
        if k=="normal": im.colorspace_settings.name='Non-Color'
        sc.render.image_settings.file_format='JPEG'; sc.render.image_settings.quality=q; sc.render.image_settings.color_mode='RGB'
        im.save_render(f"{d}/up/SkyCannon_{n}_{k}.jpg", scene=sc)
    me=bpy.data.images.load(f"{d}/tex/SkyCannon_{n}_metallic.png"); ro=bpy.data.images.load(f"{d}/tex/SkyCannon_{n}_roughness.png")
    me.scale(1024,1024); ro.scale(1024,1024)
    a=np.array(me.pixels[:]).reshape(-1,4); b=np.array(ro.pixels[:]).reshape(-1,4)
    out=np.zeros_like(a); out[:,0]=a[:,0]; out[:,1]=a[:,0]; out[:,2]=a[:,0]; out[:,3]=1.0-b[:,0]
    img=bpy.data.images.new(f"ms_{n}",1024,1024,alpha=True); img.colorspace_settings.name='Non-Color'; img.pixels=out.ravel().tolist()
    img.filepath_raw=f"{d}/up/SkyCannon_{n}_ms.png"; img.file_format='PNG'; img.save()
    print(n, "metal mean", round(float(a[:,0].mean()),3), "smooth mean", round(float(out[:,3].mean()),3))
