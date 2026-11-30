var path=DestructionRulesSetup.AssetPath; var r=UnityEditor.AssetDatabase.LoadAssetAtPath<DestructionRulesSO>(path);
var so=new UnityEditor.SerializedObject(r);
System.Func<string,string[],string> Add=(name,vals)=>{ var p=so.FindProperty(name); var have=new System.Collections.Generic.List<string>(); for(int i=0;i<p.arraySize;i++) have.Add(p.GetArrayElementAtIndex(i).stringValue); foreach(var v in vals) if(!have.Contains(v)){ p.arraySize++; p.GetArrayElementAtIndex(p.arraySize-1).stringValue=v; have.Add(v);} return name+"="+string.Join(",",have); };
var o=Add("containers",new[]{"FieldDeco","FieldBuildings","SubMaps","SubMap_Almond","SubMap_Chocolate","SubMap_Flour","Rim"})+"\n";
o+=Add("buildingContainers",new[]{"FieldBuildings"})+"\n";
o+=Add("keepUnits",new[]{"WheatFields","Waterfalls","HOB_WaterfallCliff","SmallWaterfall"})+"\n";
o+=Add("tentPrefixes",new[]{"HOB_House_"})+"\n";
so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(r); UnityEditor.AssetDatabase.SaveAssets();
return o;
