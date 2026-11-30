import json, sys, subprocess
tpl = open("hf/hfrac.py", encoding="utf-8").read()
INNER = {"wood": "(0.62, 0.45, 0.26)", "pole": "(0.85, 0.8, 0.75)"}
for name, style, n in [(a.split(":")[0], a.split(":")[1], int(a.split(":")[2])) for a in sys.argv[1].split(",")]:
    src = (tpl.replace("__NAME__", name).replace("__STYLE__", style).replace("__INNER__", INNER[style]).replace("__N__", str(n))
           .replace("__BATCH__", "True").replace("__SRCDIR__", r"F:\Blender\transfer\HOB\frac_src").replace("__OUTDIR__", r"F:\Blender\transfer\HOB\frac_out").replace("__CALM__", sys.argv[2] if len(sys.argv) > 2 else "__CALM__"))
    out = subprocess.run(["python3", "bmcp.py", "execute_blender_code", json.dumps({"code": src})], capture_output=True, text=True, timeout=1200)
    txt = out.stdout + out.stderr
    lines = [l for l in txt.splitlines() if any(k in l for k in ("DONE", "ratio", "pieces", "fbx", "rror", "Trace", "farthest"))]
    print(name, "\n  " + "\n  ".join(lines[-8:]) if lines else txt[-800:], flush=True)
