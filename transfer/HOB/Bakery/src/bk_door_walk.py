# Play Mode: 문 앞 5 m 땅에서 문 안쪽으로 3초 걷기 → 방 바닥(앞벽 안쪽)에 들어갔는지
import json, time, sys, ux
D = "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/cloud/export/"
def U(p): return "new Vector3(%.3ff,%.3ff,%.3ff)" % (-p[0], p[2], -p[1])
F = 'Transform b=null; foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if(t.name=="%s" && t.parent!=null && t.parent.name!="Model"){ b=t; break; } var pl=UnityEngine.Object.FindFirstObjectByType<HideOrSeekPlayer>(); var rb=pl.GetComponent<Rigidbody>();'
for n in sys.argv[1:] or ["FruitWarehouse","JamFactory","WheatMill","AppleWorkshop","AlmondFactory","OrangeWorkshop","ChocoFactory"]:
    n = "HOB_BLD_" + n
    j = json.load(open(D + n + "/" + n + ".json")); d = j["door"]; lo = j["room"]["lo"]
    cx = (d["xa"] + d["xb"]) / 2
    out = (cx, d["yfront"] - 5.0, 0.0)
    r = ux.run(F % n + '''Vector3 p=b.TransformPoint(%s); RaycastHit h; if(Physics.Raycast(p+Vector3.up*6f,Vector3.down,out h,12f,~0,QueryTriggerInteraction.Ignore)) p=h.point+Vector3.up*0.05f; rb.linearVelocity=Vector3.zero; rb.position=p; pl.transform.position=p; return (p.y-b.position.y).ToString("F2");''' % U(out), safe=False)
    time.sleep(0.8)
    ux.run(F % n + 'Vector3 dd=b.TransformDirection(new Vector3(0f,0f,-1f)); var c=Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up).normalized; var rr=Vector3.Cross(Vector3.up,c); PlayerInput.EditorMove=new Vector2(Vector3.Dot(dd,rr),Vector3.Dot(dd,c)); return "go";', safe=False)
    time.sleep(3.0)
    e = ux.run(F % n + 'return b.InverseTransformPoint(pl.transform.position).ToString("F2");')
    ux.run('PlayerInput.EditorMove=Vector2.zero; return "s";', safe=False)
    yb = -float(e.strip("()").split(",")[2])
    print(n, "ground %s" % r, "door sill zb %.2f floor %.2f" % (d["zb"], lo[2]), "front wall y %.2f" % lo[1], "end", e, "INSIDE" if yb > lo[1] + 0.3 else "OUTSIDE")
