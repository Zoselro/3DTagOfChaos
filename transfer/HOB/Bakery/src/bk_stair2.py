# Play Mode: 계단 옆(난간이 빈 아래쪽) 방 바닥에서 계단 쪽으로 1.6초, 그다음 계단 방향으로 3초 — 다락 높이에 닿는지
import json, time, sys, ux
D = "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/cloud/export/"
def U(p): return "new Vector3(%.3ff,%.3ff,%.3ff)" % (-p[0], p[2], -p[1])
def Ud(p): return "new Vector3(%.3ff,0f,%.3ff)" % (-p[0], -p[1])
F = 'Transform b=null; foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if(t.name=="%s" && t.parent!=null && t.parent.name!="Model"){ b=t; break; } var pl=UnityEngine.Object.FindFirstObjectByType<HideOrSeekPlayer>(); var rb=pl.GetComponent<Rigidbody>();'
GO = 'Vector3 d=b.TransformDirection(%s).normalized; var c=Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up).normalized; var r=Vector3.Cross(Vector3.up,c); PlayerInput.EditorMove=new Vector2(Vector3.Dot(d,r),Vector3.Dot(d,c)); return "go";'
RD = 'return b.InverseTransformPoint(pl.transform.position).ToString("F2");'
AL = float([a for a in sys.argv[1:] if a.startswith("al=")][0][3:]) if any(a.startswith("al=") for a in sys.argv[1:]) else 0.6
for n in [a for a in sys.argv[1:] if not a.startswith("al=")] or ["FruitWarehouse","JamFactory","WheatMill","AppleWorkshop","AlmondFactory","OrangeWorkshop","ChocoFactory"]:
    n = "HOB_BLD_" + n
    j = json.load(open(D + n + "/" + n + ".json")); L = j["loft"]; z0 = j["room"]["lo"][2]
    s0 = L["stair_start"]; sd = L["stair_dir"]; ss = L["stair_side"]; w = L["width"]
    openside = 1.0 if (L["mode"] == "Y" and L["side"] < 0) else -1.0     # 열린 옆: stair_side 방향(+1) 또는 반대(-1)
    edge = (w if openside > 0 else 0.0)
    start = (s0[0] + ss[0] * (edge + openside * 0.75) + sd[0] * AL, s0[1] + ss[1] * (edge + openside * 0.75) + sd[1] * AL, z0 + 0.1)
    toward = (-openside * ss[0], -openside * ss[1])
    ux.run(F % n + 'Vector3 p=b.TransformPoint(%s); rb.linearVelocity=Vector3.zero; rb.position=p; pl.transform.position=p; return "tp";' % U(start), safe=False)
    time.sleep(1.0)
    ux.run(F % n + GO % Ud(toward), safe=False); time.sleep(0.9)
    mid = ux.run(F % n + RD)
    ux.run(F % n + GO % Ud(sd), safe=False); time.sleep(2.5)
    end = ux.run(F % n + RD)
    ux.run('PlayerInput.EditorMove=Vector2.zero; return "s";', safe=False)
    try: h = float(end.strip("()").split(",")[1]) - z0
    except Exception: h = -9
    print(n, "loft %.2f" % (L["zd"] - z0), "start", tuple(round(v, 2) for v in (-start[0], start[2], -start[1])), "mid", mid, "end", end, "h %.2f" % h, "OK" if h > L["zd"] - z0 - 0.3 else "FAIL")
