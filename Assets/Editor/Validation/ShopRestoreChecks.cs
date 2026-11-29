using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace RetyKotlety.Editor {
[InitializeOnLoad]
public static class ShopRestoreChecks {
 const string Key="Kotlety.ShopRestoreChecks";static int phase;static double began,phaseAt;
 static GameSession session;static LevelShop shop;static PlayerProgression progression;static PointPickup manualPickup;
 static readonly List<string> results=new List<string>(),errors=new List<string>();
 static ShopRestoreChecks(){if(SessionState.GetBool(Key,false)){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}}
 public static void Run(){Directory.CreateDirectory("Validation/Reports");phase=0;began=phaseAt=0;results.Clear();errors.Clear();SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
 static void Log(string message,string stack,LogType type){if(type!=LogType.Exception&&type!=LogType.Error&&type!=LogType.Assert)return;if(stack.Contains("UnityEditor.Search.SearchDatabase"))return;errors.Add(message+"\n"+stack);}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);results.Add("PASS "+message);File.WriteAllLines("Validation/Reports/shop-restore-results.txt",results);}
 static void Tick(){
  if(!EditorApplication.isPlaying)return;if(began==0)began=EditorApplication.timeSinceStartup;
  try{
   if(EditorApplication.timeSinceStartup-began>40)throw new Exception("Shop restore check timeout / "+phase);
   if(phase==0){
    var root=new GameObject("Shop regression session");session=root.AddComponent<GameSession>();session.enabled=false;
    var playerRoot=new GameObject("Shop regression player");var player=playerRoot.AddComponent<PlayerController>();player.enabled=false;session.player=player;
    var camera=new GameObject("Player camera").AddComponent<Camera>();camera.transform.SetParent(player.transform,false);camera.transform.localPosition=new Vector3(0,.73f,0);camera.enabled=false;player.view=camera;
    player.Receive(FoodKind.Schabowy);
    var stage=root.AddComponent<StageRunDirector>();stage.enabled=false;
    shop=root.GetComponent<LevelShop>();progression=player.GetComponent<PlayerProgression>();
    Check(StageRunDirector.Active==stage,"Regression runs with the stage director active");
    progression.RewardKill(new Vector3(10,0,10),30,5);phase=1;phaseAt=EditorApplication.timeSinceStartup;
   }else if(phase==1){
    if(EditorApplication.timeSinceStartup-phaseAt<.25)return;
    Check(session.shopOpen&&session.paused&&Time.timeScale==0,"Level-up automatically opens and pauses the shop during a stage run");
    Check(!progression.LevelNoticePending,"Opening the level-up shop acknowledges the pending notice");phase=2;phaseAt=EditorApplication.timeSinceStartup;
   }else if(phase==2){
    if(EditorApplication.timeSinceStartup-phaseAt<3)return;
    Check(progression.State.Points==5,"Level-up animation collects pending ground currency");
    Check(shop.ReadyToTrade,"Level-up collection and shop reveal finish while the game is paused");
    Check(shop.Offers.Count==3,"Level-up shop retains three offers");foreach(var item in shop.Offers)Check(item.IsShopUpgrade&&!item.IsWeaponUpgrade,"Level-up shop offers a general upgrade / "+item.id);
    progression.State.AddPoints(100);var offer=shop.Offers[0];int before=progression.State.Points;int price=progression.Price(offer);
    Check(progression.TryBuy(offer)&&progression.State.Points==before-price,"General upgrade can be purchased for its exact price");
    shop.Close();session.modalClosedFrame=-1;PointPickup.Spawn(new Vector3(20,0,20),9);foreach(var pickup in UnityEngine.Object.FindObjectsByType<PointPickup>())if(!pickup.IsCollected)manualPickup=pickup;
    shop.Open();Check(session.shopOpen&&session.paused,"Manual B shop path remains available during a stage run");phase=3;phaseAt=EditorApplication.timeSinceStartup;
   }else if(phase==3){
    if(EditorApplication.timeSinceStartup-phaseAt<2)return;
    Check(manualPickup&&!manualPickup.IsCollected&&manualPickup.GetComponent<Renderer>().enabled,"Manual shop opening does not gather currency from the ground");
    shop.Close();session.merchantOpen=true;session.SetPause(true);progression.RewardKill(new Vector3(10,0,10),50,0);phase=4;phaseAt=EditorApplication.timeSinceStartup;
   }else if(phase==4){
    if(EditorApplication.timeSinceStartup-phaseAt<.2)return;
    Check(!session.shopOpen&&progression.LevelNoticePending,"Merchant conversation postpones level-up shop without discarding it");session.merchantOpen=false;session.SetPause(false);session.modalClosedFrame=-1;phase=5;phaseAt=EditorApplication.timeSinceStartup;
   }else if(phase==5){
    if(EditorApplication.timeSinceStartup-phaseAt<.25)return;
    Check(session.shopOpen&&session.paused,"Pending level-up shop opens after merchant conversation closes");shop.Close();
    StageMerchantChecks.RunAssertions(session);Check(true,"Pimp weapon-only catalog, transactions, general-upgrade rejection and forged-offer rejection pass");
    Check(errors.Count==0,"No runtime errors in shop restoration checks");File.WriteAllLines("Validation/Reports/shop-restore-errors.txt",errors);SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(0);
   }
  }catch(Exception error){SessionState.SetBool(Key,false);results.Add("FAIL "+error);File.WriteAllLines("Validation/Reports/shop-restore-results.txt",results);File.WriteAllLines("Validation/Reports/shop-restore-errors.txt",errors);Debug.LogException(error);EditorApplication.Exit(1);}
 }
}
}
