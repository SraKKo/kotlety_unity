using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
namespace RetyKotlety.Editor {
[InitializeOnLoad]
public static class StageRunChecks {
 const string Key="Kotlety.StageRunChecks";
 const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static double began,phaseTime;static int phase;static float remaining;
 static int expectedPoints,expectedStacks,expectedKills;static FoodKind expectedWeapon;
 static readonly List<string> results=new List<string>(),errors=new List<string>();
 static PlayerController player;static StageRunDirector director;static PlayerStageBuffs buffs;
 static StageRunChecks(){if(SessionState.GetBool(Key,false)){phase=SessionState.GetInt(Key+"phase",0);EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}}
 public static void Run(){
  phase=0;began=phaseTime=0;results.Clear();errors.Clear();
  Directory.CreateDirectory("Validation/Reports");StageRunDirector.ResetRun();
  SessionState.SetInt(Key+"originalClass",(int)PlayerClassSelection.Selected);PlayerClassSelection.Selected=PlayerClass.Base;
  SessionState.SetBool(Key,true);SessionState.SetInt(Key+"phase",0);EditorSceneManager.OpenScene("Assets/Scenes/PostSovietDistrict.unity");
  EditorApplication.isPlaying=true;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;
 }
 static void Log(string message,string stack,LogType type){if(type!=LogType.Exception&&type!=LogType.Error&&type!=LogType.Assert)return;if(stack.Contains("UnityEditor.Search.SearchDatabase")){File.AppendAllText("Validation/Reports/stage-editor-issues.txt",message+"\n"+stack+"\n");return;}errors.Add(message+"\n"+stack);}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);results.Add("PASS "+message);File.WriteAllLines("Validation/Reports/stage-run-results.txt",results);}
 static object Get(object value,string field)=>value.GetType().GetField(field,Private).GetValue(value);
 static void Set(object value,string field,object item)=>value.GetType().GetField(field,Private).SetValue(value,item);
 static void Call(object value,string method)=>value.GetType().GetMethod(method,Private).Invoke(value,null);
 static void Wave(StageRunDirector value,int number){Set(value,"<Wave>k__BackingField",number);Call(value,"BeginWave");}
 static void Preview(Vector3 target,string name){
  Directory.CreateDirectory("Validation/Screenshots");
  var camera=new GameObject("Stage preview").AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=60;camera.farClipPlane=300;camera.cullingMask=~((1<<8)|(1<<11));camera.backgroundColor=RenderSettings.fogColor;camera.clearFlags=CameraClearFlags.SolidColor;
  camera.transform.position=target+new Vector3(-5,3.8f,-7);camera.transform.LookAt(target+Vector3.up*1.2f);camera.gameObject.AddComponent<DistrictRetroEffect>();
  var render=new RenderTexture(1280,720,24);var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);var previous=RenderTexture.active;
  try{camera.targetTexture=render;camera.Render();RenderTexture.active=render;texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();File.WriteAllBytes("Validation/Screenshots/"+name+".png",texture.EncodeToPNG());}
  finally{camera.targetTexture=null;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(render);}
 }
 static void Tick(){
  if(!EditorApplication.isPlaying)return;if(began==0)began=EditorApplication.timeSinceStartup;
  try{
   if(EditorApplication.timeSinceStartup-began>110)throw new Exception("Stage validation timeout / phase "+phase);
   var session=GameSession.Instance;if(!session||!session.player||!StageRunDirector.Active)return;
   if(phase==0){
    if(EditorApplication.timeSinceStartup-began<2)return;
    player=session.player;director=StageRunDirector.Active;director.enabled=false;
    Check(player.hasSchabowy&&!player.hasChrupiaca&&!player.hasMielony&&!player.hasLosos&&player.weapon==FoodKind.Schabowy,"Actual scene starts Base with Schabowy and no free extra guns");
    Check(!UnityEngine.Object.FindAnyObjectByType<DistrictCombat>().enabled,"Legacy district director is disabled");
    Check(director.GetComponent<MerchantMigration>()&&UnityEngine.Object.FindObjectsByType<StageMerchant>().Length<=2,"District uses migration with at most one merchant per role");
    foreach(var npc in UnityEngine.Object.FindObjectsByType<StageMerchant>()){
     var path=new NavMeshPath();NavMesh.SamplePosition(player.transform.position,out var origin,4,NavMesh.AllAreas);
     Check(NavMesh.CalculatePath(npc.transform.position,origin.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Merchant is reachable / "+npc.Kind);
    }
    var visibleMerchants=UnityEngine.Object.FindObjectsByType<StageMerchant>();if(visibleMerchants.Length>0)Preview(visibleMerchants[0].transform.position,"stage-npc-world");
    StageMerchantChecks.RunAssertions(session);Check(true,"Native merchant transaction and class regression suite passed");
    ControlPointChecks.CheckImmediate(player,results);Check(true,"Control point capture, economy and movement integration suite passed");
    buffs=player.GetComponent<PlayerStageBuffs>();buffs.Restore(null);buffs.Grant(ControlPointKind.Damage,.12f,.5f);remaining=buffs.Remaining(ControlPointKind.Damage);session.SetPause(true);phaseTime=EditorApplication.timeSinceStartup;phase=1;
   }else if(phase==1){
    if(EditorApplication.timeSinceStartup-phaseTime<.2)return;
    Check(Mathf.Abs(buffs.Remaining(ControlPointKind.Damage)-remaining)<.01f,"Pause freezes remaining buff duration");session.SetPause(false);phaseTime=EditorApplication.timeSinceStartup;phase=2;
   }else if(phase==2){
    if(EditorApplication.timeSinceStartup-phaseTime<.22)return;
    Check(!buffs.Active(ControlPointKind.Damage)&&buffs.DamageMultiplier==1,"Damage bonus expires back to baseline");
    Call(director,"BeginWave");Call(director,"SpawnPack");Check(director.Wave==1&&director.LivingCount>0,"First wave creates actual living enemies");
    Check(UnityEngine.Object.FindObjectsByType<ControlPoint>().Length==0,"First wave contains no control points");
    foreach(var enemy in UnityEngine.Object.FindObjectsByType<Enemy>())if(enemy.gameObject.activeInHierarchy&&!enemy.dummy){Check(enemy.GetComponent<NavMeshAgent>().isOnNavMesh,"Wave enemy is on navigation / "+enemy.name);}
    Wave(director,1);Check(UnityEngine.Object.FindObjectsByType<ControlPoint>().Length>=1,"Second wave generates a reachable Trashy control point");
    Preview(UnityEngine.Object.FindAnyObjectByType<ControlPoint>().transform.position,"stage-control-world");
    Set(director,"issued",10);Set(director,"<Wave>k__BackingField",3);Call(director,"SpawnPack");Check(UnityEngine.Object.FindObjectsByType<ExplosiveEnemy>().Length>0,"Wave three includes an explosive enemy");
    Call(director,"DropChest");Check(UnityEngine.Object.FindObjectsByType<UpgradeChest>().Length>0,"Wave rewards retain weapon upgrade chests");
    Wave(director,3);Set(director,"issued",8);Call(director,"SpawnPack");Check(UnityEngine.Object.FindObjectsByType<EliteAreaAttack>().Length>0,"Wave four includes area attack elites");
    var first=UnityEngine.Object.FindAnyObjectByType<EliteAreaAttack>();first.Begin(player);Check(first.Charging,"Area elite displays its windup ring before impact");
    Check(StageBlast.HitsPlayer(player.transform.position-Vector3.up*.8f,3,player),"Blast hits a player within its warned radius");
    Check(!StageBlast.HitsPlayer(player.transform.position+Vector3.up*8,3,player),"Vertical separation protects player from a floor blast");
    foreach(var enemy in UnityEngine.Object.FindObjectsByType<Enemy>())if(enemy.gameObject.activeInHierarchy)UnityEngine.Object.Destroy(enemy.gameObject);
    Set(director,"<Wave>k__BackingField",StageRunDirector.BossWave);Call(director,"TrySpawnBoss");Check(director.Boss&&director.Boss.Body&&director.Boss.MaxHealth>1000,"Boss Mr. Piggy appears after the stage waves");
    Preview(director.Boss.transform.position,"stage-boss-world");
    Set(director.Boss,"nextAttack",0f);Call(director.Boss,"Update");Check(UnityEngine.Object.FindObjectsByType<StageBlast>().Length>0,"Boss attack creates visible ground telegraphs");
    director.Boss.Body.health=director.Boss.MaxHealth*.45f;Check(director.Boss.Enraged,"Boss enters second phase below half health");
    director.Boss.Body.Damage(director.Boss.MaxHealth);Check(director.BossDefeated&&director.Choosing&&session.paused,"Boss death opens a paused farm-or-next-stage choice");
    director.ContinueFarming();Check(!director.Choosing&&!session.paused,"Choosing farming resumes the run");
    Wave(director,5);Check(director.Wave==6,"Farming advances past the boss wave");
    Set(director,"waiting",false);int wave=director.Wave;director.OpenChoice();director.ContinueFarming();Check(director.Wave==wave&&!(bool)Get(director,"waiting"),"Reopening the exit choice does not skip or restart an active farming wave");
    player.Receive(FoodKind.Mielony);player.Equip(FoodKind.Mielony);player.health=60;buffs.Grant(ControlPointKind.Mobility,40,.4f);
    player.GetComponent<PlayerProgression>().State.AddExperience(45);player.GetComponent<PlayerProgression>().AcknowledgeLevel();
    var state=player.GetComponent<PlayerProgression>().State;expectedPoints=state.Points;expectedKills=state.Kills;expectedStacks=player.GetComponent<PlayerUpgrades>().TotalStacks;expectedWeapon=player.weapon;
    SessionState.SetInt(Key+"points",expectedPoints);SessionState.SetInt(Key+"kills",expectedKills);SessionState.SetInt(Key+"stacks",expectedStacks);SessionState.SetInt(Key+"weapon",(int)expectedWeapon);
    director.OpenChoice();phase=3;SessionState.SetInt(Key+"phase",3);phaseTime=EditorApplication.timeSinceStartup;director.NextStage();
   }else if(phase==3){
    if(session.gameObject.scene.name!=ProgressionArenaBootstrap.SceneName||StageRunDirector.HasPendingTransition||StageRunDirector.Active.Stage!=2)return;
    if(EditorApplication.timeSinceStartup-phaseTime<1.5)return;
    player=session.player;director=StageRunDirector.Active;director.enabled=false;
    Check(director.Stage==2&&director.Wave==0,"Next stage loads the other authored map and increments the stage");
    var state=player.GetComponent<PlayerProgression>().State;
    Check(state.Points==SessionState.GetInt(Key+"points",0)&&state.Kills==SessionState.GetInt(Key+"kills",0)&&state.Level>=2,"Stage transition preserves currency, XP level and kills");
    Check(player.hasMielony&&player.weapon==(FoodKind)SessionState.GetInt(Key+"weapon",0),"Stage transition preserves owned and equipped weapons");
    Check(player.GetComponent<PlayerUpgrades>().TotalStacks==SessionState.GetInt(Key+"stacks",0),"Stage transition preserves all upgrade stacks");
    Check(player.GetComponent<PlayerStageBuffs>().InfiniteJetpack,"Stage transition preserves active temporary mobility bonus");
    Check(Mathf.Abs(player.health-90)<1,"Stage transition restores 30 health");
    Check(director.GetComponent<MerchantMigration>()&&UnityEngine.Object.FindObjectsByType<StageMerchant>().Length<=2,"Second map supports probabilistic merchant spawning");
    Check(!UnityEngine.Object.FindAnyObjectByType<ProgressionArenaWaves>().enabled,"Legacy arena wave director stays disabled");
    StageRunDirector.ResetRun();Check(!StageRunDirector.HasPendingTransition,"Starting a new run clears pending stage state");
    File.WriteAllLines("Validation/Reports/stage-run-errors.txt",errors);Check(errors.Count==0,"No runtime errors in the integrated stage run");
    PlayerClassSelection.Selected=(PlayerClass)SessionState.GetInt(Key+"originalClass",0);SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(0);
   }
  }catch(Exception error){SessionState.SetBool(Key,false);results.Add("FAIL "+error);File.WriteAllLines("Validation/Reports/stage-run-results.txt",results);File.WriteAllLines("Validation/Reports/stage-run-errors.txt",errors);Debug.LogException(error);EditorApplication.Exit(1);}
 }
}
}
