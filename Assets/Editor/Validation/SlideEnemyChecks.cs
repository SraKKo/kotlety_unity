using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
namespace RetyKotlety.Editor {
// Synchronous real-physics assertions. Called by an isolated Play Mode test harness.
public static class SlideEnemyChecks {
 const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Get(PlayerController player,string field)=>typeof(PlayerController).GetField(field,Private).GetValue(player);
 static void Set(PlayerController player,string field,object value)=>typeof(PlayerController).GetField(field,Private).SetValue(player,value);
 static void Call(PlayerController player,string method,params object[] args)=>typeof(PlayerController).GetMethod(method,Private).Invoke(player,args);
 static void Check(bool valid,string text,List<string> results){if(!valid)throw new Exception(text);results.Add("PASS "+text);}
 public static void RunAssertions(PlayerController player,List<string> results){
  if(!Application.isPlaying)throw new Exception("SlideEnemyChecks require Play Mode");
  var session=GameSession.Instance;var body=player.GetComponent<CharacterController>();
  bool enabled=player.enabled,bodyEnabled=body.enabled,paused=session.paused,globalIgnore=Physics.GetIgnoreLayerCollision(8,9);
  var oldPosition=player.transform.position;var oldRotation=player.transform.rotation;var oldVelocity=player.velocity;
  var oldMotor=Get(player,"motor");var oldInput=Get(player,"moveInput");var oldSlideHeld=Get(player,"slideHeld");var oldFilter=Get(player,"slideEnemyFilterActive");var oldEnemyExcluded=Get(player,"enemyLayerWasExcluded");
  float oldHeight=body.height,oldRadius=body.radius;var oldCentre=body.center;int oldExclude=body.excludeLayers.value;
  var fixtures=new GameObject("Slide collision checks");var origin=new Vector3(1200,150,1200);
  GameObject bystander=null,destroyProbe=null;
  try {
   player.enabled=false;body.enabled=false;
   body.height=player.standingHeight;body.radius=player.movement.bodyRadius;body.center=Vector3.zero;body.excludeLayers=1<<10;
   player.transform.rotation=Quaternion.identity;
   var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Slide test floor";floor.transform.SetParent(fixtures.transform);floor.transform.position=origin-Vector3.up*.125f;floor.transform.localScale=new Vector3(20,.25f,20);
   var enemy=new GameObject("Enemy capsule / layer 9");enemy.transform.SetParent(fixtures.transform);enemy.layer=9;enemy.transform.position=origin+Vector3.forward*3+Vector3.up;var capsule=enemy.AddComponent<CapsuleCollider>();capsule.height=2;capsule.radius=.5f;
   player.enabled=true;session.paused=false;
   Set(player,"jumpQueued",false);Set(player,"dashQueued",false);Set(player,"slidePressedQueued",false);Set(player,"flightHeld",false);Set(player,"hooked",false);Set(player,"hookedEnemy",null);Set(player,"groundNormal",Vector3.up);
   Action reset=()=>{
    body.enabled=false;body.height=player.standingHeight;player.transform.position=origin+Vector3.up*(body.height*.5f+.03f);body.enabled=true;Physics.SyncTransforms();body.Move(Vector3.down*.15f);
    player.velocity=Vector3.forward*18;Set(player,"moveInput",Vector3.zero);Set(player,"motor",new ArenaMovementMotor(player.movement));Set(player,"lastWallContact",float.NegativeInfinity);
   };
   Action<int> advance=(ticks)=>{for(int i=0;i<ticks;i++){Physics.SyncTransforms();Call(player,"FixedUpdate");}};
   reset();Set(player,"slideHeld",true);advance(20);
   Check((body.excludeLayers.value&(1<<9))!=0,"Real motor slide locally excludes enemy contacts",results);
   Check(player.transform.position.z>origin.z+4.5f&&player.velocity.z>15,"Slide crosses an enemy capsule while retaining momentum",results);
   Check((body.excludeLayers.value&(1<<10))!=0,"Slide preserves pre-existing controller layer exclusions",results);
   Check(Physics.Raycast(origin+Vector3.up*.7f+Vector3.forward,Vector3.forward,out var enemyHit,4,1<<9,QueryTriggerInteraction.Ignore)&&enemyHit.collider==capsule,"Enemy collider remains hittable by attack and hook raycasts during slide",results);
   bystander=new GameObject("Other character retains enemy collisions");bystander.layer=8;var other=bystander.AddComponent<CharacterController>();other.height=player.standingHeight;other.radius=body.radius;other.skinWidth=.03f;other.center=Vector3.zero;bystander.transform.position=origin+Vector3.up*(other.height*.5f+.03f);Physics.SyncTransforms();for(int i=0;i<30;i++)other.Move(Vector3.forward*.2f);
   Check(bystander.transform.position.z<origin.z+2.4f,"Another character still collides with enemies during the player's slide",results);UnityEngine.Object.DestroyImmediate(bystander);bystander=null;
   var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Solid slide wall";wall.transform.SetParent(fixtures.transform);wall.transform.position=origin+Vector3.forward*6.5f+Vector3.up*1.5f;wall.transform.localScale=new Vector3(6,3,.4f);
   reset();Set(player,"slideHeld",true);advance(45);
   Check(player.transform.position.z<origin.z+6.1f&&player.transform.position.z>origin.z+5,"Slide remains blocked by world walls after passing through enemies",results);
   Check(Mathf.Abs(player.velocity.z)<.1f,"World wall still removes blocked slide momentum",results);
   reset();Set(player,"slideHeld",false);Set(player,"moveInput",Vector3.forward);advance(30);
   Check((body.excludeLayers.value&(1<<9))==0&&player.transform.position.z<origin.z+2.4f,"Releasing slide restores walking collision with enemy capsules",results);
   reset();Set(player,"slideHeld",true);advance(1);player.enabled=false;
   Check((body.excludeLayers.value&(1<<9))==0,"Disabling the player immediately restores enemy collision",results);
   for(int i=0;i<30;i++)body.Move(Vector3.forward*.2f);
   Check(player.transform.position.z<origin.z+2.4f,"Disabled player controller no longer passes through enemies",results);
   player.enabled=true;Check((body.excludeLayers.value&(1<<9))==0,"Re-enabling or script reload starts with restored collision state",results);
   reset();Set(player,"slideHeld",true);advance(1);bool pauseBefore=session.paused;session.SetPause(true);Call(player,"FixedUpdate");
   Check((body.excludeLayers.value&(1<<9))!=0,"Pausing mid-slide keeps its local collision state until movement resumes",results);session.SetPause(false);session.paused=pauseBefore;
   Set(player,"slideHeld",false);advance(1);Check((body.excludeLayers.value&(1<<9))==0,"Resuming and ending slide restores enemy collision",results);
   body.excludeLayers=(1<<9)|(1<<10);Call(player,"SetSlideEnemyCollision",true);Call(player,"SetSlideEnemyCollision",false);
   Check(body.excludeLayers.value==((1<<9)|(1<<10)),"An enemy layer exclusion present before sliding is preserved on restore",results);
   destroyProbe=new GameObject("Destroyed slide component cleanup");destroyProbe.layer=8;var probeBody=destroyProbe.AddComponent<CharacterController>();var probe=destroyProbe.AddComponent<PlayerController>();Call(probe,"SetSlideEnemyCollision",true);UnityEngine.Object.DestroyImmediate(probe);
   Check((probeBody.excludeLayers.value&(1<<9))==0,"Destroying the movement component restores its surviving controller",results);
   Check(Physics.GetIgnoreLayerCollision(8,9)==globalIgnore,"No global player/enemy layer collision setting is changed",results);
  }finally{
   player.enabled=false;body.enabled=false;body.height=oldHeight;body.radius=oldRadius;body.center=oldCentre;body.excludeLayers=oldExclude;
   player.transform.SetPositionAndRotation(oldPosition,oldRotation);body.enabled=bodyEnabled;player.velocity=oldVelocity;Set(player,"motor",oldMotor);Set(player,"moveInput",oldInput);Set(player,"slideHeld",oldSlideHeld);Set(player,"sliding",oldMotor is ArenaMovementMotor motor&&motor.Sliding);Set(player,"previousPosition",oldPosition);Set(player,"currentPosition",oldPosition);
   player.enabled=enabled;Set(player,"slideEnemyFilterActive",oldFilter);Set(player,"enemyLayerWasExcluded",oldEnemyExcluded);session.SetPause(paused);Physics.SyncTransforms();
   if(bystander)UnityEngine.Object.DestroyImmediate(bystander);if(destroyProbe)UnityEngine.Object.DestroyImmediate(destroyProbe);UnityEngine.Object.DestroyImmediate(fixtures);
  }
 }
}
}
