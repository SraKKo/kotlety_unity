using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace RetyKotlety.Editor {
// Can be included by an isolated Play Mode validation harness without loading or saving the user's scenes.
public static class ControlPointChecks {
 static void Check(bool ok,string message,List<string> results){if(!ok)throw new Exception(message);results.Add("PASS "+message);}
 public static void CheckImmediate(PlayerController player,List<string> results){
  Check(!ControlPoint.Spawn(Vector3.zero,null,1,0,ControlPointKind.Damage),"No control point can spawn before wave two",results);
  foreach(ControlPointKind kind in Enum.GetValues(typeof(ControlPointKind))){Check(PlayerStageBuffs.StrengthForTime(kind,1200)>PlayerStageBuffs.StrengthForTime(kind,0),"Time increases control point power / "+kind,results);Check(PlayerStageBuffs.StrengthForTime(kind,100000)<=2,"Control point power is capped / "+kind,results);}
  Check(PlayerStageBuffs.DurationForTime(0)==25&&PlayerStageBuffs.DurationForTime(100000)==60,"Temporary bonuses have bounded duration",results);
  var state=new GameObject("Control point state checks");var buffs=state.AddComponent<PlayerStageBuffs>();var upgrades=state.AddComponent<PlayerUpgrades>();var progression=state.AddComponent<PlayerProgression>();
  var definition=ScriptableObject.CreateInstance<UpgradeDefinition>();definition.id="control-point-test";definition.effect=UpgradeEffect.DoubleBreading;definition.increment=.2f;
  try {
   upgrades.Grant(definition);var oldAttack=upgrades.Bonuses;
   buffs.Grant(ControlPointKind.Damage,10,.5f);
   Check(Mathf.Abs(oldAttack.Damage(100)-120)<.01f&&Mathf.Abs(upgrades.Bonuses.Damage(100)-180)<.01f,"Damage buff multiplies permanent upgrades and old attacks retain their snapshot",results);
   buffs.Grant(ControlPointKind.AttackSpeed,10,.4f);Check(Mathf.Abs(upgrades.AttackSpeedMultiplier-1.4f)<.001f,"Blue capture affects weapon attack speed",results);
   buffs.Grant(ControlPointKind.AttackSpeed,4,.1f);Check(Mathf.Abs(upgrades.AttackSpeedMultiplier-1.4f)<.001f,"Weaker repeat capture cannot erase a stronger active bonus",results);
   buffs.Grant(ControlPointKind.Mobility,10,.4f);Check(buffs.InfiniteJetpack&&buffs.MoveSpeedMultiplier>1&&buffs.JumpMultiplier>1,"Purple capture grants speed, jump and fuel-free flight",results);
   var carry=buffs.Capture();buffs.Restore(null);Check(buffs.MoveSpeedMultiplier==1&&!buffs.InfiniteJetpack,"Cleared player bonuses return all mobility stats to baseline",results);buffs.Restore(carry);Check(buffs.InfiniteJetpack&&Mathf.Abs(buffs.DamageMultiplier-1.5f)<.001f,"Stage snapshot restores active bonuses and remaining durations",results);
   buffs.Grant(ControlPointKind.Economy,10,1);progression.RewardKill(new Vector3(12345,100,12345),5,10);
   PointPickup reward=null;foreach(var pickup in UnityEngine.Object.FindObjectsByType<PointPickup>())if(pickup.name=="Punkty +20"&&pickup.transform.position.x>12000){reward=pickup;break;}
   Check(reward&&progression.State.Points==0&&progression.State.Experience==5,"Economy scales the kill's point drop and leaves XP and collection unchanged",results);
   reward.Collect(progression);Check(progression.State.Points==20,"Economy-adjusted currency is credited only on collection",results);
   var tuning=ScriptableObject.CreateInstance<MovementTuning>();
   try {var normal=new ArenaMovementMotor(tuning);var enhanced=new ArenaMovementMotor(tuning){MoveSpeedMultiplier=buffs.MoveSpeedMultiplier,JumpMultiplier=buffs.JumpMultiplier};var input=new ArenaMoveInput{wish=Vector3.forward,forward=Vector3.forward};var contact=new ArenaMoveContact{grounded=true,groundNormal=Vector3.up};for(int i=0;i<120;i++){normal.Step(input,contact,.02f);enhanced.Step(input,contact,.02f);}Check(enhanced.velocity.z>normal.velocity.z*1.3f&&Mathf.Abs(tuning.runSpeed-16.5f)<.001f,"Mobility increases actual motor speed without mutating shared tuning",results);input.jump=true;normal.Step(input,contact,.02f);enhanced.Step(input,contact,.02f);Check(enhanced.velocity.y>normal.velocity.y,"Mobility increases actual motor jump velocity",results);}finally{UnityEngine.Object.DestroyImmediate(tuning);}
   var point=ControlPoint.Spawn(player.transform.position-Vector3.up,null,2,600,ControlPointKind.Damage);
   try {Check(point&&!point.Captured,"Wave two creates an uncaptured Trashy control point",results);Check(!point.AdvanceCapture(player,2)&&point.CaptureProgress>.39f,"Capture requires time spent standing in its circle",results);var origin=point.transform.position;point.transform.position=origin+Vector3.up*8;point.AdvanceCapture(player,1);Check(point.CaptureProgress<.4f,"Leaving the floor or circle decays capture progress",results);point.transform.position=origin;Check(point.AdvanceCapture(player,5)&&point.Captured,"Holding the control point completes capture and grants a buff",results);Check(!point.AdvanceCapture(player,5),"A captured point cannot award its buff twice",results);}finally{if(point)UnityEngine.Object.DestroyImmediate(point.gameObject);}
  }finally{UnityEngine.Object.DestroyImmediate(definition);UnityEngine.Object.DestroyImmediate(state);}
 }
 public static IEnumerator Run(PlayerController player,List<string> results){
  CheckImmediate(player,results);
  var state=new GameObject("Control point clock checks");var buffs=state.AddComponent<PlayerStageBuffs>();float oldScale=Time.timeScale;
  try {buffs.Grant(ControlPointKind.Damage,.08f,.5f);Time.timeScale=0;float before=buffs.Remaining(ControlPointKind.Damage);yield return new WaitForSecondsRealtime(.15f);Check(Mathf.Abs(buffs.Remaining(ControlPointKind.Damage)-before)<.005f,"Paused game time freezes temporary buff expiry",results);Time.timeScale=1;yield return new WaitForSeconds(.12f);Check(!buffs.Active(ControlPointKind.Damage)&&buffs.DamageMultiplier==1,"Buff expires back to baseline after unpaused duration",results);}
  finally{Time.timeScale=oldScale;if(state)UnityEngine.Object.DestroyImmediate(state);}
 }
}
}
