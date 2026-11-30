var rules=DestructionRulesSO.Current; var sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
string dir=@"F:/Blender/transfer/HOB/frac_src";
var mi=typeof(HobHQBuilder).GetMethod("Git",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
System.Func<string,string> G=(arg)=>(string)mi.Invoke(null,new object[]{@"F:\Blender",arg});
string pull=G("pull --ff-only origin claude/update-mcp-url").Split((char)10)[0];
var done=new System.Collections.Generic.HashSet<string>(); var manifest=new System.Text.StringBuilder();
var cat=DestructibleCatalog.Build(DestructibleCatalog.FindMap(sc),rules);
foreach(var u in cat.Units){
  if(u.Grade==DestructibleGrade.Building || u.FractureName!=null) continue;
  string n=DestructibleCatalog.KindName(u.Root.name);
  if(!done.Add(n)) continue;
  Transform t=u.ModelRoot!=null?u.ModelRoot:u.Root;
  FractureSourceExporter.Export(t, dir+"/"+n+".obj");
  var b=u.Bounds; manifest.Append(n+"\t"+u.Grade+"\t"+sc.name+"\t"+b.size.x.ToString("F2")+","+b.size.y.ToString("F2")+","+b.size.z.ToString("F2")+"\n");
}
System.IO.File.AppendAllText(dir+"/manifest.tsv", manifest.ToString());
string msg=System.IO.Path.GetFullPath("Temp/bc16.txt"); System.IO.File.WriteAllText(msg,"HOB theme prop fracture sources (16 kinds)\n\nCo-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>\nClaude-Session: https://claude.ai/code/session_01R45raZPBDY3kwYn19U8LJx\n",new System.Text.UTF8Encoding(false));
return "kinds "+done.Count+" "+string.Join(",",done)+" | "+pull+" | "+G("add transfer/HOB/frac_src")+G("commit -F \""+msg+"\"").Split((char)10)[0]+" | "+G("push origin HEAD:claude/update-mcp-url");
