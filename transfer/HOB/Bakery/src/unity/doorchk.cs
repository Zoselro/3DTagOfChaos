var sb=new System.Text.StringBuilder();
string[] names={"HOB_BLD_JamFactory","HOB_BLD_AlmondFactory","HOB_BLD_ChocoFactory","HOB_BLD_WheatMill"};
System.Func<Vector3,Vector3>[] maps={ v=>new Vector3(-v.x,v.z,-v.y), v=>new Vector3(v.x,v.z,v.y), v=>new Vector3(-v.x,v.z,v.y), v=>new Vector3(v.x,v.z,-v.y), v=>v, v=>new Vector3(v.x,-v.y,v.z) };
foreach(var n in names){
  Transform inst=null; foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if(t.name==n && t.Find("SocketPoint")!=null){inst=t;break;}
  var js=System.IO.File.ReadAllText("Assets/09. Environment/HeavenOfBakery/Bakery/"+n+"/"+n+".json");
  System.Func<string,float> num = key => { var mm=System.Text.RegularExpressions.Regex.Match(js, "\""+key+"\":\\s*(-?[0-9.eE+-]+)"); return float.Parse(mm.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture); };
  var sm=System.Text.RegularExpressions.Regex.Match(js, "\"socket\":\\s*\\[([^\\]]+)\\]"); var sp=sm.Groups[1].Value.Split(',');
  float[] socket={ float.Parse(sp[0],System.Globalization.CultureInfo.InvariantCulture), float.Parse(sp[1],System.Globalization.CultureInfo.InvariantCulture), float.Parse(sp[2],System.Globalization.CultureInfo.InvariantCulture) };
  float dxa=num("xa"), dxb=num("xb"), dzb=num("zb"), dzt=num("zt"), dyf=num("yfront");
  Transform model=inst.Find("Model"); Vector3 sockW=inst.Find("SocketPoint").position;
  int bi=-1; float bd=1e9f;
  for(int m=0;m<maps.Length;m++){ float d=(model.TransformPoint(maps[m](new Vector3(socket[0],socket[1],socket[2])))-sockW).magnitude; if(d<bd){bd=d;bi=m;} }
  var f=maps[bi]; float cx=(dxa+dxb)/2f;
  sb.Append(n+" map="+bi+" err="+bd.ToString("F2")+" door w="+(dxb-dxa).ToString("F1")+" h="+(dzt-dzb).ToString("F1"));
  foreach(var R in new[]{new Vector2(1.0f,6.47f), new Vector2(0.31f,1.1f)}){
    float r=R.x,h=R.y;
    Vector3 o=model.TransformPoint(f(new Vector3(cx, dyf-1.5f, dzb+0.06f))); Vector3 e=model.TransformPoint(f(new Vector3(cx, dyf+3.5f, dzb+0.06f)));
    Vector3 p0=o+Vector3.up*(r+0.3f), p1=o+Vector3.up*(h-r); Vector3 dir=(e-o); float L=dir.magnitude;
    string hit="clear";
    foreach(var hh in Physics.CapsuleCastAll(p0,p1,r,dir/L,L,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){ if(hh.collider.GetComponentInParent<InteractableDoor>()!=null) continue; if(hh.normal.y>0.6f) continue; hit="hit:"+hh.collider.name+" at "+hh.point.ToString("F1")+" d="+hh.distance.ToString("F1"); break; }
    if(hit=="clear" && Physics.CheckCapsule(p0,p1,r*0.98f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) hit="start-overlap";
    sb.Append(" | r"+r+"/h"+h+": "+hit);
  }
  RaycastHit up; Vector3 fl=sockW+Vector3.up*0.5f; float ceil=Physics.Raycast(fl,Vector3.up,out up,30f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)? up.distance+0.5f:-1;
  sb.AppendLine(" | ceiling above socket="+ceil.ToString("F1"));
}
return sb.ToString();
