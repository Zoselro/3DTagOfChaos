import bpy, numpy as np
lo = bpy.data.objects["LO_Fruit"]; me = lo.data
uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
print("uv layers", [u.name for u in me.uv_layers], "active", me.uv_layers.active.name, "render", [u.active_render for u in me.uv_layers])
print("uv min", uv.min(0), "max", uv.max(0), "unique", len(np.unique(uv.round(4), axis=0)))
