var rules=DestructionRulesSO.Current; var sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
string dir=@"F:/Blender/transfer/HOB/frac_src"; System.IO.Directory.CreateDirectory(dir);
var done=new System.Collections.Generic.HashSet<string>(); var manifest=new System.Text.StringBuilder(); var sb=new System.Text.StringBuilder();
var cat=DestructibleCatalog.Build(DestructibleCatalog.FindMap(sc),rules);
foreach(var u in cat.Units){
  if(u.Grade==DestructibleGrade.Building) continue;
  string n=DestructibleCatalog.KindName(u.Root.name);
  if(!done.Add(n)) continue;
  Transform t=u.ModelRoot!=null?u.ModelRoot:u.Root;
  string r=FractureSourceExporter.Export(t, dir+"/"+n+".obj");
  var b=u.Bounds; manifest.Append(n+"\t"+u.Grade+"\t"+sc.name+"\t"+b.size.x.ToString("F2")+","+b.size.y.ToString("F2")+","+b.size.z.ToString("F2")+"\n");
}
Transform room=null; foreach(var t in DestructibleCatalog.FindMap(sc).GetComponentsInChildren<Transform>(true)) if(t.name=="MonsterRoom"){room=t;break;}
float floorY=room.position.y; var off=new System.Collections.Generic.List<Renderer>();
foreach(var rr in room.GetComponentsInChildren<Renderer>()) if(MonsterRoomBreak.Keep(rr,rr.bounds,floorY)&&rr.enabled){rr.enabled=false; off.Add(rr);}
string rn="MonsterRoom_"+sc.name; sb.Append(FractureSourceExporter.Export(room, dir+"/"+rn+".obj"));
var bb=MonsterRoomBreak.BuildUnit(room).Bounds; manifest.Append(rn+"\tRoom\t"+sc.name+"\t"+bb.size.x.ToString("F2")+","+bb.size.y.ToString("F2")+","+bb.size.z.ToString("F2")+"\n");
foreach(var rr in off) rr.enabled=true;
System.IO.File.WriteAllText(dir+"/manifest.tsv", manifest.ToString());
long tot=0; foreach(var f in System.IO.Directory.GetFiles(dir)) tot+=new System.IO.FileInfo(f).Length;
return "kinds="+done.Count+" room "+sb+" kept "+off.Count+" total MB "+(tot>>20);
