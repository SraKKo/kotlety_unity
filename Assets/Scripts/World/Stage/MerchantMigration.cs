using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
namespace RetyKotlety {
[DisallowMultipleComponent]
public sealed class MerchantMigration : MonoBehaviour {
 [Range(0,1)] public float absenceChance=.25f;
 public StageMerchant Butcher {get;private set;}
 public StageMerchant Pimp {get;private set;}
 public Transform LastButcherPoint {get;private set;}
 public Transform LastPimpPoint {get;private set;}
 public int ButcherPointCount {get;private set;}
 public int PimpPointCount {get;private set;}
 public int LastMigrationWave {get;private set;}=-1;
 GameSession session;
 Func<MerchantKind,StageMerchant,StageMerchant> fallback;
 struct Entry {public Transform marker;public Vector3 floor;}
 public void Initialize(GameSession game,Func<MerchantKind,StageMerchant,StageMerchant> fallbackSpawn=null){session=game;fallback=fallbackSpawn;}
 public static bool IsMarkerName(string name,MerchantKind kind){
  string expected=kind==MerchantKind.Weapons?"ButcherSpawn":"PimpSpawn";
  if(string.Equals(name,expected,StringComparison.OrdinalIgnoreCase))return true;
  if(!name.StartsWith(expected+" (",StringComparison.OrdinalIgnoreCase)||!name.EndsWith(")",StringComparison.Ordinal))return false;
  return int.TryParse(name.Substring(expected.Length+2,name.Length-expected.Length-3),out int suffix)&&suffix>=0;
 }
 List<Transform> Markers(MerchantKind kind){
  var result=new List<Transform>();if(!session)return result;
  foreach(var root in session.gameObject.scene.GetRootGameObjects())foreach(var point in root.GetComponentsInChildren<Transform>(true))
   if(IsMarkerName(point.name,kind))result.Add(point);
  return result;
 }
 public bool RefreshForWave(int wave){
  if(!isActiveAndEnabled||!session||!session.player||session.player.health<=0||session.won||session.paused||StageMerchant.IsOpen||wave<0||wave!=0&&wave%2!=0||wave<=LastMigrationWave)return false;
  var butcherPoints=Markers(MerchantKind.Weapons);var pimpPoints=Markers(MerchantKind.Upgrades);
  ButcherPointCount=butcherPoints.Count;PimpPointCount=pimpPoints.Count;
  Despawn(Butcher);Despawn(Pimp);Butcher=Pimp=null;
  bool showButcher=RollPresent();
  bool showPimp=RollPresent();
  if(showButcher){Butcher=Spawn(MerchantKind.Weapons,butcherPoints,LastButcherPoint,null,out var selected);if(selected)LastButcherPoint=selected;}
  if(showPimp){Pimp=Spawn(MerchantKind.Upgrades,pimpPoints,LastPimpPoint,Butcher,out var selected);if(selected)LastPimpPoint=selected;}
  LastMigrationWave=wave;return true;
 }
 bool RollPresent(){float chance=Mathf.Clamp01(absenceChance);return chance<=0||chance<1&&UnityEngine.Random.value>=chance;}
 StageMerchant Spawn(MerchantKind kind,List<Transform> markers,Transform previous,StageMerchant other,out Transform selected){
  selected=null;
  // Maps without authored markers keep their previous near-start fallback. A blocked authored
  // marker never silently sends an NPC somewhere outside the designer's selected locations.
  if(markers.Count==0)return fallback!=null?fallback(kind,other):null;
  var candidates=new List<Entry>();
  foreach(var marker in markers){
   if(!marker.gameObject.activeInHierarchy||!TryMarkerFloor(marker,out var floor)||other&&Vector3.Distance(other.transform.position,floor)<3)continue;
   candidates.Add(new Entry{marker=marker,floor=floor});
  }
  if(candidates.Count==0)return null;
  if(candidates.Count>1&&previous)candidates.RemoveAll(entry=>entry.marker==previous);
  var choice=candidates[UnityEngine.Random.Range(0,candidates.Count)];selected=choice.marker;
  var npc=StageMerchant.Spawn(kind,choice.floor,transform);
  npc.transform.rotation=Quaternion.Euler(0,choice.marker.eulerAngles.y,0);return npc;
 }
 public bool TryMarkerFloor(Transform marker,out Vector3 floor){
  const int solids=~((1<<8)|(1<<9)|(1<<11));floor=default;
  if(!marker||!session)return false;
  if(!Physics.Raycast(marker.position+Vector3.up*.4f,Vector3.down,out var hit,2.8f,solids,QueryTriggerInteraction.Ignore)||hit.normal.y<.75f)return false;
  floor=hit.point;
  // Match the authored X/Z and selected floor, rather than snapping to another nearby rooftop.
  if(!NavMesh.SamplePosition(floor,out var nav,.65f,NavMesh.AllAreas)||Mathf.Abs(nav.position.y-floor.y)>.3f||new Vector2(nav.position.x-floor.x,nav.position.z-floor.z).sqrMagnitude>.25f)return false;
  if(Physics.CheckCapsule(floor+Vector3.up*.4f,floor+Vector3.up*1.5f,.36f,solids,QueryTriggerInteraction.Ignore))return false;
  return true;
 }
 static void Despawn(StageMerchant npc){if(!npc)return;npc.Close();npc.gameObject.SetActive(false);if(Application.isPlaying)Destroy(npc.gameObject);else DestroyImmediate(npc.gameObject);}
 void OnDisable(){Despawn(Butcher);Despawn(Pimp);Butcher=Pimp=null;}
}
}
