var sb=new System.Text.StringBuilder();
var b=new Bounds(new Vector3(0,-7.5f,0), new Vector3(520,145,520));
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var ds=MapNavMeshRules.DecoySettings(); var gs=MapNavMeshRules.GiantSettings();
var dsrc=MapNavMeshRules.DecoySources(b,null,0f); var gsrc=MapNavMeshRules.GiantSources(b,scene);
var dd=UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(ds,dsrc,b,Vector3.zero,Quaternion.identity);
var gd=UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(gs,gsrc,b,Vector3.zero,Quaternion.identity);
var di=UnityEngine.AI.NavMesh.AddNavMeshData(dd); var gi=UnityEngine.AI.NavMesh.AddNavMeshData(gd);
Vector3 start=new Vector3(0,0,-30);
Vector3[] goals={new Vector3(0,24,168),new Vector3(-145.5f,24,-84),new Vector3(145.5f,24,-84),new Vector3(0,0,70), new Vector3(10.5f,6f,95f)};
foreach(var g in goals){
 foreach(int k in new[]{0,1}){
  var f=new UnityEngine.AI.NavMeshQueryFilter(); f.agentTypeID=k==0?ds.agentTypeID:gs.agentTypeID; f.areaMask=UnityEngine.AI.NavMesh.AllAreas;
  UnityEngine.AI.NavMeshHit h1,h2; bool a=UnityEngine.AI.NavMesh.SamplePosition(start,out h1,6,f); bool c=UnityEngine.AI.NavMesh.SamplePosition(g,out h2,6,f);
  string st="nosample";
  if(a&&c){var p=new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.CalculatePath(h1.position,h2.position,f,p); float L=0; for(int i=1;i<p.corners.Length;i++) L+=Vector3.Distance(p.corners[i-1],p.corners[i]); st=p.status+" len="+L.ToString("F0");}
  sb.AppendLine((k==0?"decoy ":"giant ")+g+" "+st+(c?" at "+h2.position.ToString("F1"):""));
 }}
UnityEngine.AI.NavMesh.RemoveNavMeshData(di); UnityEngine.AI.NavMesh.RemoveNavMeshData(gi);
return sb.ToString();
