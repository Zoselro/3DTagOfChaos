# §89.14 HOB 조각 일괄(헤드리스 Blender): 매니페스트 종류마다 hfrac.py 실행 → hf/out/<이름>_Fractured.fbx, 기록 hf/log.tsv
import subprocess, sys, os, re, time
D = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(D, "src"); OUT = os.path.join(D, "out"); os.makedirs(OUT, exist_ok=True)
tpl = open(os.path.join(D, "..", "hf", "hfrac.py"), encoding="utf-8").read()
STYLE = {"wood": ["HOB_Crate", "HOB_Bench", "HOB_Signpost", "HOB_WoodFootbridge", "HOB_FruitCart", "HOB_CrownFence_2m", "HOB_GoldFence"],
         "shell": ["HOB_Barrel", "HOB_Urn", "HOB_FonduePot"],
         "pole": ["HOB_LampPost_Short", "HOB_BannerLamp", "HOB_CandyCaneLamp", "HOB_ChocoPillar", "HOB_GoldPost", "HOB_GoldLamp", "HOB_WheatBanner", "HOB_FondueSkewer"],
         "panel": ["HOB_MarketStall", "HOB_Greenhouse"], "squash": ["HOB_FlourScoop"]}
style_of = {n: s for s, ns in STYLE.items() for n in ns}
INNER = {"wood": "(0.62, 0.45, 0.26)", "shell": "(0.35, 0.33, 0.32)", "chunk": "(0.86, 0.66, 0.42)", "pole": "(0.85, 0.8, 0.75)",
         "panel": "(0.7, 0.62, 0.5)", "room": "(0.42, 0.34, 0.3)", "squash": "(0.95, 0.93, 0.9)"}
STONE = ("Rock", "Urn")
CALM = {"HOB_RockMushroom": "0.35", "HOB_RockBush": "0.45", "HOB_Fruit_Grapes": "0.4", "HOB_FruitCart": "0.45", "HOB_CrownFence_2m": "0.5", "HOB_Bench": "0.5", "HOB_Signpost": "0.5", "HOB_WoodFootbridge": "0.6", "HOB_CandyArch": "0.6", "HOB_FlourScoop": "0.15"}
only = sys.argv[1].split(",") if len(sys.argv) > 1 and sys.argv[1] else None
log = os.path.join(D, "log.tsv")
done = set(l.split("\t")[0] for l in open(log, encoding="utf-8") if "\tok" in l) if os.path.exists(log) and not only else set()
for line in open(os.path.join(SRC, "manifest.tsv"), encoding="utf-8"):
    if not line.strip(): continue
    name, grade, scene, size = line.rstrip("\n").split("\t")
    if (only and name not in only) or name in done: continue
    big = max(float(x) for x in size.split(","))
    style = "room" if grade == "Room" else style_of.get(name, "chunk")
    n = 36 if style == "room" else (10 if big < 1.5 else 14 if big < 4 else 20 if big < 10 else 28)
    FRUIT = {"HOB_Watermelon": "(0.92, 0.28, 0.32)", "HOB_Apple": "(0.96, 0.9, 0.7)", "HOB_Strawberry": "(0.95, 0.42, 0.45)", "HOB_Grape": "(0.6, 0.78, 0.4)", "HOB_BananaTree_A": "(0.92, 0.88, 0.62)", "HOB_BananaTree_B": "(0.92, 0.88, 0.62)"}
    inner = FRUIT[name] if name in FRUIT else "(0.45, 0.42, 0.4)" if style == "chunk" and any(k in name for k in STONE) else INNER[style]
    src = (tpl.replace("__NAME__", name).replace("__STYLE__", style).replace("__INNER__", inner).replace("__N__", str(n))
           .replace("__BATCH__", "True").replace("__SRCDIR__", SRC).replace("__OUTDIR__", OUT).replace("__CALM__", CALM.get(name, "__CALM__")))
    p = os.path.join(D, "run_%s.py" % name); open(p, "w", encoding="utf-8").write(src)
    t0 = time.time()
    try:
        r = subprocess.run(["python3.13", p], capture_output=True, text=True, timeout=1800, cwd=D); out = r.stdout + r.stderr; open(os.path.join(D, "last.out"), "w").write(out)
    except subprocess.TimeoutExpired as e: out = "TIMEOUT"
    m = re.search(r"DONE \S+ style=(\w+) pieces=(\d+)", out); far = re.search(r"ratio ([0-9.]+)", out); fbx = re.search(r"fbx (\d+) KB", out)
    status = "ok" if m else "FAIL " + out[-300:].replace("\n", " ")
    row = "\t".join([name, grade, style, str(n), m.group(2) if m else "-", far.group(1) if far else "-", fbx.group(1) if fbx else "-", "%.0fs" % (time.time() - t0), status])
    open(log, "a", encoding="utf-8").write(row + "\n"); print(row, flush=True)
