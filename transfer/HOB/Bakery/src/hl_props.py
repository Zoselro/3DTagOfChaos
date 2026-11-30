import bpy, subprocess, os
d = r"F:\3DTagOfChaos\베이커리 맵\_work\hobsrc"; out = r"F:\3DTagOfChaos\베이커리 맵\_work\props"
log = open(os.path.join(d, "props.log"), "w")
p = subprocess.Popen([bpy.app.binary_path, "--background", "--factory-startup", "--python", os.path.join(d, "build_bakery.py"), "--", out, "ONLY"], stdout=log, stderr=subprocess.STDOUT, cwd=d)
print("pid", p.pid)
