using System.Collections.Generic;
using UnityEngine;
namespace RetyKotlety {
// Only the presentation animates: the chest's solid collider stays in its final safe position.
[DisallowMultipleComponent,RequireComponent(typeof(UpgradeChest))]
public sealed class ChestSpawnEffect : MonoBehaviour {
 public const float AppearSeconds=.7f;
 const float EffectSeconds=1.05f;
 struct VisualPose {public Transform target;public Vector3 position,scale;public Quaternion rotation;}
 readonly List<VisualPose> visuals=new List<VisualPose>();
 static Material sharedMaterial;static Mesh sparkMesh;
 UpgradeChest chest;GameObject effectRoot;LineRenderer ring;Light flash;Vector3 centre;float age;bool started;
 public bool IsAppearing=>started&&age<AppearSeconds;
 public static ChestSpawnEffect Play(UpgradeChest owner){
  if(!Application.isPlaying||!owner)return null;
  var effect=owner.GetComponent<ChestSpawnEffect>();if(!effect)effect=owner.gameObject.AddComponent<ChestSpawnEffect>();
  effect.Begin(owner);return effect;
 }
 void Begin(UpgradeChest owner){
  if(started)return;started=true;chest=owner;
  foreach(Transform child in transform)if(child.name.StartsWith("Skrzynka - "))visuals.Add(new VisualPose{target=child,position=child.localPosition,scale=child.localScale,rotation=child.localRotation});
  var body=GetComponent<Collider>();centre=body?new Vector3(body.bounds.center.x,body.bounds.min.y+.04f,body.bounds.center.z):transform.position-Vector3.up*.65f;
  effectRoot=new GameObject("Pojawienie skrzyni / zlote iskry");effectRoot.transform.SetParent(transform.parent,true);effectRoot.transform.position=centre;
  if(!sharedMaterial)sharedMaterial=new Material(Shader.Find("Sprites/Default")){name="Chest spawn / gold",hideFlags=HideFlags.HideAndDontSave};
  var halo=new GameObject("Rozchodzacy sie krag");halo.transform.SetParent(effectRoot.transform,false);ring=halo.AddComponent<LineRenderer>();ring.sharedMaterial=sharedMaterial;ring.loop=true;ring.useWorldSpace=false;ring.positionCount=40;
  flash=effectRoot.AddComponent<Light>();flash.type=LightType.Point;flash.color=new Color(1,.69f,.22f);flash.range=4;flash.shadows=LightShadows.None;flash.transform.position=centre+Vector3.up*.5f;
  // Keep the ring anchored to the floor while the light sits above it.
  halo.transform.position=centre;
  var sparkObject=new GameObject("Kanciaste iskry");sparkObject.transform.SetParent(effectRoot.transform,false);sparkObject.transform.position=centre+Vector3.up*.25f;sparkObject.transform.rotation=Quaternion.Euler(-90,0,0);
  var sparks=sparkObject.AddComponent<ParticleSystem>();sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  var main=sparks.main;main.playOnAwake=false;main.loop=false;main.duration=.75f;main.startLifetime=new ParticleSystem.MinMaxCurve(.35f,.8f);main.startSpeed=new ParticleSystem.MinMaxCurve(1.5f,3.3f);main.startSize=new ParticleSystem.MinMaxCurve(.035f,.085f);main.startColor=new Color(1,.78f,.25f);main.gravityModifier=1.1f;main.maxParticles=24;main.simulationSpace=ParticleSystemSimulationSpace.World;
  var emission=sparks.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,22)});
  var shape=sparks.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=65;shape.radius=.35f;
  var size=sparks.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
  var color=sparks.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(1,.35f,.08f),1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});color.color=gradient;
  var renderer=sparks.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=sharedMaterial;renderer.renderMode=ParticleSystemRenderMode.Mesh;if(!sparkMesh)sparkMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");renderer.mesh=sparkMesh;
  sparks.Play();ApplyVisual(0);ApplyHalo(0);
 }
 void Update(){
  if(!started)return;
  age+=Time.deltaTime;
  ApplyVisual(chest&&chest.opened?1:Mathf.Clamp01(age/AppearSeconds));ApplyHalo(Mathf.Clamp01(age/EffectSeconds));
  if(age>=EffectSeconds){RestoreVisuals();ClearEffects();enabled=false;}
 }
 void ApplyVisual(float t){
  float back=t-1;float scale=t>=1?1:1+2.70158f*back*back*back+1.70158f*back*back;
  scale=Mathf.Max(.08f,scale);float lift=.45f*(1-t)*(1-t);
  foreach(var pose in visuals)if(pose.target){pose.target.localScale=pose.scale*scale;pose.target.localPosition=pose.position+Vector3.up*lift;pose.target.localRotation=pose.rotation*Quaternion.Euler(0,-18*(1-t),0);}
 }
 void ApplyHalo(float t){
  if(ring){float radius=Mathf.Lerp(.2f,1.9f,1-(1-t)*(1-t));ring.widthMultiplier=.13f*(1-t);ring.startColor=ring.endColor=new Color(1,.76f,.24f,.85f*(1-t));for(int i=0;i<ring.positionCount;i++){float a=i*Mathf.PI*2/ring.positionCount;ring.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}}
  if(flash)flash.intensity=3.2f*(1-Mathf.Clamp01(age/.22f));
 }
 void RestoreVisuals(){foreach(var pose in visuals)if(pose.target){pose.target.localPosition=pose.position;pose.target.localScale=pose.scale;pose.target.localRotation=pose.rotation;}}
 void ClearEffects(){if(effectRoot)Destroy(effectRoot);effectRoot=null;}
 void OnDisable(){RestoreVisuals();ClearEffects();}
}
}
