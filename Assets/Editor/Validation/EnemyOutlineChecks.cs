using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace RetyKotlety.Editor {
public static class EnemyOutlineChecks {
 static void Check(bool valid,string label,List<string> results){if(!valid)throw new Exception(label);results.Add("PASS "+label);}
 public static void RunAssertions(GameSession session,List<string> results){
  var shader=Resources.Load<Shader>("Effects/EnemyOutline");
  Check(shader&&shader.isSupported,"Enemy outline shader is available and supported",results);
  Check(!ShaderUtil.ShaderHasError(shader),"Enemy outline shader has no compiler errors",results);
  foreach(var enemy in UnityEngine.Object.FindObjectsByType<Enemy>()){
   if(!enemy.gameObject.activeInHierarchy)continue;
   var outline=enemy.GetComponent<EnemyOutline>();Check(outline&&outline.enabled,"Active enemy has independent outline component: "+enemy.name,results);
   outline.RefreshNow();
   int sources=0;
   foreach(var renderer in enemy.GetComponentsInChildren<Renderer>(true)){
    if(renderer.name==EnemyOutline.HullName||(!(renderer is MeshRenderer)&&!(renderer is SkinnedMeshRenderer)))continue;
    var mesh=renderer is SkinnedMeshRenderer skin?skin.sharedMesh:renderer.GetComponent<MeshFilter>()?.sharedMesh;
    if(!mesh)continue;sources++;
    Check(Array.TrueForAll(renderer.sharedMaterials,m=>!m||m.shader!=shader),"Enemy keeps original source materials: "+renderer.name,results);
   }
   Check(outline.HullCount==sources,"Exactly one outline hull per source renderer: "+enemy.name,results);
  }
  var probe=new GameObject("Outline regression / disabled enemy");probe.layer=9;probe.SetActive(false);
  var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.transform.SetParent(probe.transform,false);cube.layer=9;
  var original=cube.GetComponent<Renderer>().sharedMaterial;
  var actor=probe.AddComponent<Enemy>();actor.dummy=true;actor.enabled=false;probe.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled=false;probe.SetActive(true);
  var component=probe.GetComponent<EnemyOutline>();component.RefreshNow();
  Check(component.enabled&&component.HullCount==1,"Disabled Enemy logic (boss/explosive) retains active outline",results);
  Check(cube.GetComponent<Renderer>().sharedMaterial==original,"Outline installation leaves shared source material unchanged",results);
  component.RefreshNow();Check(component.HullCount==1,"Repeated inventory refresh does not outline its own hull",results);
  cube.GetComponent<Renderer>().enabled=false;component.RefreshNow();
  Check(!cube.transform.Find(EnemyOutline.HullName).GetComponent<Renderer>().enabled,"Disabled source renderer disables matching hull",results);
  var skinModel=StageCharacterVisual.Create("MrPiggy",probe.transform,3.2f);
  Check(skinModel,"Boss model loads for skinned outline regression",results);component.RefreshNow();
  foreach(var source in skinModel.GetComponentsInChildren<SkinnedMeshRenderer>()){
   if(source.name==EnemyOutline.HullName)continue;
   var hull=source.transform.Find(EnemyOutline.HullName).GetComponent<SkinnedMeshRenderer>();
   Check(hull&&hull.sharedMesh==source.sharedMesh&&hull.rootBone==source.rootBone&&hull.bones.Length==source.bones.Length,"Animated outline shares boss mesh, root and bones",results);
  }
  component.enabled=false;
  foreach(var hull in probe.GetComponentsInChildren<Renderer>(true))if(hull.name==EnemyOutline.HullName)Check(!hull.enabled,"Disabling outline immediately hides owned hulls",results);
  UnityEngine.Object.Destroy(probe);
 }
}
}
