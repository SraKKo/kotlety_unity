using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
namespace RetyKotlety.Editor {
public static class StageChestSpawnChecks {
 const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Call(StageRunDirector stage,string name)=>typeof(StageRunDirector).GetMethod(name,Private).Invoke(stage,null);
 static void Set(StageRunDirector stage,string name,object value)=>typeof(StageRunDirector).GetField(name,Private).SetValue(stage,value);
 static int Pending(StageRunDirector stage)=>(int)typeof(StageRunDirector).GetField("pendingChests",Private).GetValue(stage);
 public static void RunAssertions(GameSession game,List<string> results){
  var stage=StageRunDirector.Active;var player=game.player;var body=player.GetComponent<CharacterController>();var original=player.transform.position;
  Action<bool,string> check=(valid,message)=>{if(!valid)throw new Exception(message);results.Add("PASS "+message);};
  try{
   Call(stage,"InitializeChests");Set(stage,"nextChestAttempt",0f);Call(stage,"ProcessChestDrops");
   var initial=UnityEngine.Object.FindObjectsByType<UpgradeChest>();check(initial.Length==1&&Pending(stage)==0,"Stage starts with one reachable chest before the first wave");
   foreach(var chest in initial){
    check(!chest.opened&&chest.CanOpen,"Initial chest is unopened and has possible loot");
    NavMesh.SamplePosition(player.transform.position,out var start,3,NavMesh.AllAreas);NavMesh.SamplePosition(chest.transform.position,out var end,3,NavMesh.AllAreas);var path=new NavMeshPath();
    check(NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Initial chest is reachable over navigation");
    var collider=chest.GetComponent<Collider>();var bounds=collider.bounds;bool clear=true;
    foreach(var overlap in Physics.OverlapBox(bounds.center,bounds.extents*.97f,Quaternion.identity,~((1<<8)|(1<<9)|(1<<11)),QueryTriggerInteraction.Ignore))if(overlap!=collider&&!overlap.transform.IsChildOf(chest.transform))clear=false;
    check(clear,"Spawned chest body is outside world geometry");
   }
   Call(stage,"DropChest");check(UnityEngine.Object.FindObjectsByType<UpgradeChest>().Length==2,"Wave reward adds a new chest");
   for(int i=0;i<10;i++)Call(stage,"DropChest");check(UnityEngine.Object.FindObjectsByType<UpgradeChest>().Length==3&&Pending(stage)<=1,"Unopened chest and queued reward caps prevent unbounded map clutter");
   foreach(var chest in UnityEngine.Object.FindObjectsByType<UpgradeChest>())UnityEngine.Object.DestroyImmediate(chest.gameObject);
   Set(stage,"pendingChests",1);Set(stage,"nextChestAttempt",0f);body.enabled=false;player.transform.position=original+Vector3.up*100;body.enabled=true;Physics.SyncTransforms();Call(stage,"ProcessChestDrops");
   check(Pending(stage)==1&&UnityEngine.Object.FindObjectsByType<UpgradeChest>().Length==0,"Temporarily invalid player navigation keeps chest reward queued");
   body.enabled=false;player.transform.position=original;body.enabled=true;Physics.SyncTransforms();Set(stage,"nextChestAttempt",0f);Call(stage,"ProcessChestDrops");
   check(Pending(stage)==0&&UnityEngine.Object.FindObjectsByType<UpgradeChest>().Length==1,"Queued chest appears after safe navigation becomes available");
  }finally{
   body.enabled=false;player.transform.position=original;body.enabled=true;Set(stage,"pendingChests",0);
   foreach(var chest in UnityEngine.Object.FindObjectsByType<UpgradeChest>())UnityEngine.Object.DestroyImmediate(chest.gameObject);Physics.SyncTransforms();
  }
 }
}
}
