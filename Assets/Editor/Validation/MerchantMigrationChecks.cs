using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace RetyKotlety.Editor {
[InitializeOnLoad]
public static class MerchantMigrationChecks {
 const string Key="Kotlety.MerchantMigrationChecks";static double began;static readonly List<string> results=new List<string>(),errors=new List<string>();
 static MerchantMigrationChecks(){if(SessionState.GetBool(Key,false)){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}}
 public static void Run(){Directory.CreateDirectory("Validation/Reports");results.Clear();errors.Clear();began=0;SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/PostSovietDistrict.unity");EditorApplication.isPlaying=true;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
 static void Log(string message,string stack,LogType type){if(type!=LogType.Exception&&type!=LogType.Error&&type!=LogType.Assert)return;if(stack.Contains("UnityEditor.Search.SearchDatabase"))return;errors.Add(message+"\n"+stack);}
 static void Check(bool valid,string message){if(!valid)throw new Exception(message);results.Add("PASS "+message);File.WriteAllLines("Validation/Reports/merchant-migration-results.txt",results);}
 static int Count()=>UnityEngine.Object.FindObjectsByType<StageMerchant>().Length;
 static void Tick(){if(!EditorApplication.isPlaying)return;if(began==0)began=EditorApplication.timeSinceStartup;if(EditorApplication.timeSinceStartup-began<2)return;
  try{
   var session=GameSession.Instance;var stage=StageRunDirector.Active;if(!session||!session.player||!stage)throw new Exception("Stage did not initialize");stage.enabled=false;
   var migration=stage.GetComponent<MerchantMigration>();Check(migration,"Stage installs merchant migration");
   Check(migration.LastMigrationWave==0&&migration.ButcherPointCount==4&&migration.PimpPointCount==4,"Start discovers all four ButcherSpawn and four PimpSpawn objects in the real authored scene");
   Check(MerchantMigration.IsMarkerName("ButcherSpawn (2)",MerchantKind.Weapons)&&MerchantMigration.IsMarkerName("pimpspawn",MerchantKind.Upgrades)&&!MerchantMigration.IsMarkerName("PimpSpawnOther",MerchantKind.Upgrades)&&!MerchantMigration.IsMarkerName("ButcherSpawn",MerchantKind.Upgrades),"Marker names match exact roles and Unity duplicate suffixes");
   migration.absenceChance=1;Check(migration.RefreshForWave(2)&&Count()==0&&!migration.Butcher&&!migration.Pimp,"100 percent absence removes both merchants at the next migration");
   var markers=new List<Transform>();var floors=new Dictionary<Transform,Vector3>();
   foreach(var root in session.gameObject.scene.GetRootGameObjects())foreach(var marker in root.GetComponentsInChildren<Transform>(true))if(MerchantMigration.IsMarkerName(marker.name,MerchantKind.Weapons)||MerchantMigration.IsMarkerName(marker.name,MerchantKind.Upgrades))markers.Add(marker);
   Physics.SyncTransforms();foreach(var marker in markers){bool valid=migration.TryMarkerFloor(marker,out var floor);results.Add((valid?"PASS ":"WARN ")+marker.name+" marker "+marker.position+" floor "+floor);if(valid)floors.Add(marker,floor);}
   Check(floors.Count==8,"All eight authored marker locations fit a merchant body and have matching navigation");
   migration.absenceChance=0;Check(migration.RefreshForWave(4)&&migration.Butcher&&migration.Pimp&&Count()==2,"Zero absence spawns exactly one merchant per role");
   Check(Vector3.Distance(migration.Butcher.transform.position,floors[migration.LastButcherPoint])<.01f&&Vector3.Distance(migration.Pimp.transform.position,floors[migration.LastPimpPoint])<.01f,"NPC feet use the authored marker floor without mirroring or changing X/Z");
   var oldButcher=migration.Butcher;var oldPimp=migration.Pimp;var oldButcherPoint=migration.LastButcherPoint;var oldPimpPoint=migration.LastPimpPoint;
   Check(!migration.RefreshForWave(4)&&!migration.RefreshForWave(5)&&migration.Butcher==oldButcher&&migration.Pimp==oldPimp,"Repeated wave and odd waves keep current merchants instead of rerolling");
   Check(migration.RefreshForWave(6)&&migration.LastButcherPoint!=oldButcherPoint&&migration.LastPimpPoint!=oldPimpPoint&&Count()==2,"Next even wave relocates both roles to different points without duplicates");
   var player=session.player;var inventory=player.weapon;int stacks=player.GetComponent<PlayerUpgrades>().TotalStacks;int money=player.GetComponent<PlayerProgression>().State.Points;
   var randomState=UnityEngine.Random.state;var roll=typeof(MerchantMigration).GetMethod("RollPresent",BindingFlags.Instance|BindingFlags.NonPublic);int absentButcher=0,absentPimp=0;var outcomes=new HashSet<int>();
   try{UnityEngine.Random.InitState(192514);migration.absenceChance=.25f;for(int i=0;i<2048;i++){bool b=(bool)roll.Invoke(migration,null),p=(bool)roll.Invoke(migration,null);if(!b)absentButcher++;if(!p)absentPimp++;outcomes.Add((b?1:0)|(p?2:0));}}finally{UnityEngine.Random.state=randomState;}
   Check(outcomes.Count==4&&absentButcher>430&&absentButcher<590&&absentPimp>430&&absentPimp<590,"Independent 25 percent rolls allow both, neither, or either role alone");
   migration.absenceChance=1;Check(migration.RefreshForWave(8)&&Count()==0,"An absent cycle leaves no stale trader or collider");
   migration.absenceChance=0;Check(migration.RefreshForWave(10)&&Count()==2,"Absent merchants can return on a later even wave");
   var pimps=markers.FindAll(marker=>MerchantMigration.IsMarkerName(marker.name,MerchantKind.Upgrades));foreach(var marker in pimps)marker.gameObject.SetActive(false);
   Check(migration.RefreshForWave(12)&&migration.Butcher&&!migration.Pimp&&Count()==1,"Disabled authored Pimp markers do not fall back to an unrelated random position");foreach(var marker in pimps)marker.gameObject.SetActive(true);
   var blockers=new List<GameObject>();foreach(var marker in markers)if(MerchantMigration.IsMarkerName(marker.name,MerchantKind.Weapons)){var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Blocked authored marker";wall.transform.position=floors[marker]+Vector3.up*.95f;wall.transform.localScale=new Vector3(1.5f,1.9f,1.5f);blockers.Add(wall);}Physics.SyncTransforms();
   Check(migration.RefreshForWave(14)&&!migration.Butcher&&migration.Pimp,"Occupied authored points are skipped instead of spawning inside geometry");foreach(var blocker in blockers)UnityEngine.Object.DestroyImmediate(blocker);Physics.SyncTransforms();
   Check(migration.RefreshForWave(16)&&Count()==2,"A previously blocked role returns once its authored points are clear");
   oldButcher=migration.Butcher;session.SetPause(true);Check(!migration.RefreshForWave(18)&&migration.Butcher==oldButcher&&migration.LastMigrationWave==16,"Paused shopping or gameplay cannot migrate merchants");session.SetPause(false);Check(migration.RefreshForWave(18),"Migration resumes after pause ends");
   typeof(StageRunDirector).GetField("<Wave>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(stage,19);typeof(StageRunDirector).GetMethod("BeginWave",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(stage,null);
   Check(stage.Wave==20&&migration.LastMigrationWave==20,"Actual stage BeginWave invokes migration when starting every second wave");
   Check(player.weapon==inventory&&player.GetComponent<PlayerUpgrades>().TotalStacks==stacks&&player.GetComponent<PlayerProgression>().State.Points==money,"Migration preserves player equipment, upgrades and wallet");
   Check(errors.Count==0,"No runtime errors in merchant marker and migration integration");File.WriteAllLines("Validation/Reports/merchant-migration-errors.txt",errors);SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(0);
  }catch(Exception error){results.Add("FAIL "+error);File.WriteAllLines("Validation/Reports/merchant-migration-results.txt",results);File.WriteAllLines("Validation/Reports/merchant-migration-errors.txt",errors);SessionState.SetBool(Key,false);Debug.LogException(error);EditorApplication.Exit(1);}
 }
}
}
