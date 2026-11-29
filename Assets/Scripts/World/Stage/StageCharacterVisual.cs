using UnityEngine;
namespace RetyKotlety {
// Visuals only: gameplay colliders and navigation remain on the owning actor.
public static class StageCharacterVisual {
 public static GameObject Create(string id,Transform parent,float height,Color? tint=null){
  var source=Resources.Load<GameObject>("StageCharacters/"+id);
  if(!source){Debug.LogError("Missing stage character: "+id);return null;}
  var wrapper=new GameObject(id+" / model");wrapper.transform.SetParent(parent,false);
  var model=Object.Instantiate(source,wrapper.transform);model.name=id;
  model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;model.transform.localScale=Vector3.one;
  var material=Resources.Load<Material>("StageCharacters/"+id);
  foreach(var body in model.GetComponentsInChildren<Collider>(true))body.enabled=false;
  foreach(var animator in model.GetComponentsInChildren<Animator>(true)){animator.applyRootMotion=false;animator.enabled=false;}
  var renderers=model.GetComponentsInChildren<Renderer>(true);
  foreach(var renderer in renderers){
   if(material){var slots=renderer.sharedMaterials;for(int i=0;i<slots.Length;i++)slots[i]=material;renderer.sharedMaterials=slots;}
   if(tint.HasValue){var properties=new MaterialPropertyBlock();renderer.GetPropertyBlock(properties);properties.SetColor("_Color",Color.Lerp(Color.white,tint.Value,.72f));renderer.SetPropertyBlock(properties);}
   if(renderer is SkinnedMeshRenderer skin)skin.updateWhenOffscreen=true;
  }
  // Imported clips are authored in place; sampling idle also provides stable rest bounds.
  Animate(model,"idle");
  foreach(var animation in model.GetComponentsInChildren<Animation>(true)){
   foreach(AnimationState state in animation)if(state.name.ToLowerInvariant().Contains("idle")){state.enabled=true;state.weight=1;state.time=0;animation.Sample();state.enabled=false;break;}
  }
  var bounds=LocalBounds(wrapper.transform,renderers);
  if(bounds.size.y>.001f){
   float scale=Mathf.Max(.1f,height)/bounds.size.y;
   model.transform.localScale=Vector3.one*scale;
   model.transform.localPosition=new Vector3(-bounds.center.x*scale,-bounds.min.y*scale,-bounds.center.z*scale);
  }
  SetLayer(wrapper,parent?parent.gameObject.layer:0);Animate(model,"idle");
  return wrapper;
 }
 static Bounds LocalBounds(Transform parent,Renderer[] renderers){
  bool set=false;var result=new Bounds();
  foreach(var renderer in renderers){var bounds=renderer.bounds;for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++){
   var corner=parent.InverseTransformPoint(new Vector3(x==0?bounds.min.x:bounds.max.x,y==0?bounds.min.y:bounds.max.y,z==0?bounds.min.z:bounds.max.z));
   if(set)result.Encapsulate(corner);else{result=new Bounds(corner,Vector3.zero);set=true;}
  }}return result;
 }
 static void SetLayer(GameObject root,int layer){root.layer=layer;foreach(Transform child in root.transform)SetLayer(child.gameObject,layer);}
 public static bool Animate(GameObject model,string key){
  if(!model)return false;
  foreach(var animation in model.GetComponentsInChildren<Animation>(true)){
   foreach(AnimationState state in animation){
    if(!state.name.ToLowerInvariant().Contains(key.ToLowerInvariant()))continue;
    bool loop=key=="idle"||key=="walk"||key=="run"||key=="guard";
    state.wrapMode=loop?WrapMode.Loop:WrapMode.Once;
    if(!state.enabled||!animation.IsPlaying(state.name))animation.CrossFade(state.name,.12f);
    return true;
   }
  }return false;
 }
}
}
