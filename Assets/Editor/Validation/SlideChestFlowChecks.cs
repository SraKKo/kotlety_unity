using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
namespace RetyKotlety.Editor {
[InitializeOnLoad]
public static class SlideChestFlowChecks {
 const string Key="Kotlety.SlideChestFlowChecks";static int phase;static double began,phaseAt;
 static GameSession session;static PlayerProgression progression;static LevelShop shop;static PointPickup manual;
 static readonly List<string> results=new List<string>(),errors=new List<string>();
 static SlideChestFlowChecks(){if(SessionState.GetBool(Key,false)){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}}
 public static void Run(){Directory.CreateDirectory("Validation/Reports");phase=0;began=phaseAt=0;results.Clear();errors.Clear();SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
 static void Log(string message,string stack,LogType type){if(type!=LogType.Exception&&type!=LogType.Error&&type!=LogType.Assert)return;if(stack.Contains("UnityEditor.Search.SearchDatabase"))return;errors.Add(message+"\n"+stack);}
 static void Check(bool valid,string message){if(!valid)throw new Exception(message);results.Add("PASS "+message);File.WriteAllLines("Validation/Reports/slide-chest-flow-results.txt",results);}
 static void Tick(){
  if(!EditorApplication.isPlaying)return;if(began==0)began=EditorApplication.timeSinceStartup;
  try{
   if(EditorApplication.timeSinceStartup-began>60)throw new Exception("Slide/chest validation timeout / phase "+phase);
   if(phase==0){
    var root=new GameObject("Regression session");session=root.AddComponent<GameSession>();session.enabled=false;
    var playerRoot=new GameObject("Regression player");playerRoot.layer=8;var player=playerRoot.AddComponent<PlayerController>();player.enabled=false;session.player=player;
    var body=player.GetComponent<CharacterController>();body.height=player.standingHeight;body.radius=player.movement.bodyRadius;body.center=Vector3.zero;body.skinWidth=.03f;player.transform.position=Vector3.up*(body.height*.5f+.03f);
    var camera=new GameObject("Regression camera").AddComponent<Camera>();camera.transform.SetParent(player.transform,false);camera.transform.localPosition=new Vector3(0,.73f,0);camera.enabled=false;player.view=camera;
    player.Receive(FoodKind.Schabowy);var stage=root.AddComponent<StageRunDirector>();stage.enabled=false;
    var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Regression ground";floor.transform.position=new Vector3(0,-.25f,0);floor.transform.localScale=new Vector3(90,.5f,90);Physics.SyncTransforms();
    var sources=new List<NavMeshBuildSource>();NavMeshBuilder.CollectSources(floor.transform,1,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
    var settings=NavMesh.GetSettingsByID(0);settings.agentRadius=.4f;settings.agentHeight=1.8f;settings.agentClimb=.5f;settings.agentSlope=55;
    session.navigation=NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(Vector3.zero,new Vector3(100,10,100)),Vector3.zero,Quaternion.identity);session.InstallNavigation();
    Check(session.navigation&&NavMesh.SamplePosition(Vector3.zero,out _,1,NavMesh.AllAreas),"Synthetic test stage has real navigation and floor collision");
    SlideEnemyChecks.RunAssertions(player,results);Check(true,"Slide physics suite passed");
    StageChestSpawnChecks.RunAssertions(session,results);Check(true,"Initial, repeated and deferred chest spawn suite passed");
    UpgradeChestLootChecks.RunAssertions(session);Check(true,"Weapon-or-upgrade chest reward and single-claim suite passed");
    var outlined=GameObject.CreatePrimitive(PrimitiveType.Cube);outlined.name="Outline regression enemy";outlined.layer=9;outlined.transform.position=new Vector3(0,1,8);outlined.transform.localScale=new Vector3(1.2f,1.8f,1.2f);
    var enemy=outlined.AddComponent<Enemy>();enemy.enabled=false;enemy.dummy=true;outlined.GetComponent<NavMeshAgent>().enabled=false;
    EnemyOutlineChecks.RunAssertions(session,results);Check(enemy.GetComponent<EnemyOutline>().HullCount>0,"Disabled enemy AI retains a visible independent outline");UnityEngine.Object.DestroyImmediate(outlined);
    progression=player.GetComponent<PlayerProgression>();shop=root.GetComponent<LevelShop>();session.modalClosedFrame=-1;session.SetPause(false);progression.RewardKill(new Vector3(15,0,15),30,5);phase=1;phaseAt=EditorApplication.timeSinceStartup;
   }else if(phase==1){
    if(EditorApplication.timeSinceStartup-phaseAt<3.3)return;
    Check(session.shopOpen&&session.paused&&shop.ReadyToTrade,"Level-up shop still opens and completes its reveal with the stage active");
    Check(progression.State.Points==5,"Level-up shop collects only its pending animated drops");
    foreach(var offer in shop.Offers)Check(offer.IsGlobal,"B shop keeps general upgrades separate from chest weapon loot");
    shop.Close();session.modalClosedFrame=-1;PointPickup.Spawn(new Vector3(25,0,25),7);foreach(var pickup in UnityEngine.Object.FindObjectsByType<PointPickup>())if(!pickup.IsCollected)manual=pickup;
    shop.Open();phase=2;phaseAt=EditorApplication.timeSinceStartup;
   }else if(phase==2){
    if(EditorApplication.timeSinceStartup-phaseAt<2)return;
    Check(session.shopOpen&&shop.ReadyToTrade,"Manual B shop path remains available after slide and chest interactions");
    Check(manual&&!manual.IsCollected&&manual.GetComponent<Renderer>().enabled,"Manual B opening still leaves ground points untouched");shop.Close();
    Check(errors.Count==0,"No runtime errors in slide, chest and B-shop integration");File.WriteAllLines("Validation/Reports/slide-chest-flow-errors.txt",errors);SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(0);
   }
  }catch(Exception error){SessionState.SetBool(Key,false);results.Add("FAIL "+error);File.WriteAllLines("Validation/Reports/slide-chest-flow-results.txt",results);File.WriteAllLines("Validation/Reports/slide-chest-flow-errors.txt",errors);Debug.LogException(error);EditorApplication.Exit(1);}
 }
}
}
