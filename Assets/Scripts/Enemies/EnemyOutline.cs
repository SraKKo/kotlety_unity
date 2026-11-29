using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RetyKotlety {
// Separate back-face hulls preserve the imported materials and animate on the same bones.
[DisallowMultipleComponent]
public sealed class EnemyOutline : MonoBehaviour {
 public const string HullName="Enemy outline hull";
 [Range(1,6)] public float pixelWidth=2;
 static Material sharedMaterial;
 readonly List<Entry> entries=new List<Entry>();
 MaterialPropertyBlock properties;
 float nextInventory;
 sealed class Entry {public Renderer source,hull;public Mesh mesh;}
 public int HullCount=>entries.Count;
 public static EnemyOutline Install(Enemy enemy){
  if(!enemy)return null;
  var outline=enemy.GetComponent<EnemyOutline>();
  return outline?outline:enemy.gameObject.AddComponent<EnemyOutline>();
 }
 static Material Material {
  get {
   if(!sharedMaterial){var shader=Resources.Load<Shader>("Effects/EnemyOutline");if(shader&&shader.isSupported)sharedMaterial=new Material(shader){name="Enemy outline / shared",hideFlags=HideFlags.HideAndDontSave};}
   return sharedMaterial;
  }
 }
 void OnEnable(){nextInventory=0;RefreshNow();}
 public void RefreshNow(){
  var material=Material;if(!material)return;
  for(int i=entries.Count-1;i>=0;i--)if(!entries[i].source||!entries[i].hull||MeshOf(entries[i].source)!=entries[i].mesh){Delete(entries[i].hull);entries.RemoveAt(i);}
  foreach(var source in GetComponentsInChildren<Renderer>(true)){
   if(source.name==HullName||(!(source is MeshRenderer)&&!(source is SkinnedMeshRenderer)))continue;
   var mesh=MeshOf(source);if(!mesh)continue;
   bool known=false;foreach(var entry in entries)if(entry.source==source){known=true;break;}if(known)continue;
   var go=new GameObject(HullName);go.transform.SetParent(source.transform,false);go.layer=source.gameObject.layer;
   Renderer hull;
   if(source is SkinnedMeshRenderer skin){
    var copy=go.AddComponent<SkinnedMeshRenderer>();copy.sharedMesh=mesh;copy.bones=skin.bones;copy.rootBone=skin.rootBone;copy.localBounds=skin.localBounds;copy.quality=skin.quality;copy.updateWhenOffscreen=skin.updateWhenOffscreen;hull=copy;
   }else{go.AddComponent<MeshFilter>().sharedMesh=mesh;hull=go.AddComponent<MeshRenderer>();}
   var materials=new Material[Mathf.Max(1,mesh.subMeshCount)];for(int slot=0;slot<materials.Length;slot++)materials[slot]=material;hull.sharedMaterials=materials;
   hull.shadowCastingMode=ShadowCastingMode.Off;hull.receiveShadows=false;hull.lightProbeUsage=LightProbeUsage.Off;hull.reflectionProbeUsage=ReflectionProbeUsage.Off;hull.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
   entries.Add(new Entry{source=source,hull=hull,mesh=mesh});
  }
  nextInventory=Time.unscaledTime+.5f;Sync();
 }
 static Mesh MeshOf(Renderer renderer){if(renderer is SkinnedMeshRenderer skin)return skin.sharedMesh;var filter=renderer?renderer.GetComponent<MeshFilter>():null;return filter?filter.sharedMesh:null;}
 void LateUpdate(){if(Time.unscaledTime>=nextInventory)RefreshNow();else Sync();}
 void Sync(){
  if(properties==null)properties=new MaterialPropertyBlock();
  properties.SetFloat("_OutlinePixels",pixelWidth);
  foreach(var entry in entries){
   if(!entry.source||!entry.hull)continue;
   entry.hull.enabled=entry.source.enabled&&entry.source.gameObject.activeInHierarchy;
   entry.hull.gameObject.layer=entry.source.gameObject.layer;
   entry.hull.SetPropertyBlock(properties);
  }
 }
 static void Delete(Renderer renderer){if(!renderer)return;renderer.enabled=false;if(Application.isPlaying)Destroy(renderer.gameObject);else DestroyImmediate(renderer.gameObject);}
 void Clear(){foreach(var entry in entries)Delete(entry.hull);entries.Clear();}
 void OnDisable(){Clear();}
 void OnDestroy(){Clear();}
}
}
