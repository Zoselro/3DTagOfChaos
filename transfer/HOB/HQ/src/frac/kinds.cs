var r=UnityEngine.Object.Instantiate(DestructionRulesSO.Current);
var so=new UnityEditor.SerializedObject(r);
System.Action<string,string[]> SetArr=(name,vals)=>{ var p=so.FindProperty(name); p.arraySize=vals.Length; for(int i=0;i<vals.Length;i++) p.GetArrayElementAtIndex(i).stringValue=vals[i]; };
var cont=new System.Collections.Generic.List<string>(DestructionRulesSO.Current.Containers); cont.AddRange(new[]{"FieldDeco","FieldBuildings","SubMaps","SubMap_Almond","SubMap_Chocolate","SubMap_Flour","Rim"});
SetArr("containers",cont.ToArray());
var keep=new System.Collections.Generic.List<string>(DestructionRulesSO.Current.KeepUnits); keep.AddRange(new[]{"WheatFields","Waterfalls"});
SetArr("keepUnits",keep.ToArray());
var bc=new System.Collections.Generic.List<string>(DestructionRulesSO.Current.BuildingContainers); bc.Add("FieldBuildings");
SetArr("buildingContainers",bc.ToArray());
so.ApplyModifiedPropertiesWithoutUndo();
var map=GameObject.Find("Map").transform;
var cat=DestructibleCatalog.Build(map,r);
var o="units "+cat.Units.Count+"\n";
foreach(var g in cat.Units.GroupBy(u=>u.Grade+" "+DestructibleCatalog.KindName(u.Root.name)).OrderBy(g=>g.Key)){ var u=g.First(); o+=g.Key+" x"+g.Count()+" size "+u.Bounds.size.ToString("F1")+" parent "+u.Root.parent.name+"\n"; }
UnityEngine.Object.DestroyImmediate(r);
return o;
