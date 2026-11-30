import bpy
w = bpy.context.window
print("window", w is not None, "screen", w.screen.name if w else None)
for wm_w in bpy.context.window_manager.windows:
    print([ (a.type, [r.type for r in a.regions]) for a in wm_w.screen.areas])
