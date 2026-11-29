using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace RetyKotlety.Editor {
public static class DebugPresetChecks {
 const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static readonly List<string> results=new List<string>();
 static void Check(bool valid,string message){if(!valid)throw new Exception(message);results.Add("PASS "+message);}
 public static void Run(){
  Directory.CreateDirectory("Validation/Reports");var root=new GameObject("Debug preset checks");root.SetActive(false);
  try{
   var session=root.AddComponent<GameSession>();var console=root.AddComponent<DebugConsole>();
   var definitions=Resources.LoadAll<UpgradeDefinition>("Upgrades");Check(definitions.Length>0,"Real upgrade catalog loads");
   typeof(DebugConsole).GetField("session",Private).SetValue(console,session);typeof(DebugConsole).GetField("definitions",Private).SetValue(console,definitions);
   var player=root.AddComponent<PlayerController>();var upgrades=root.AddComponent<PlayerUpgrades>();session.player=player;typeof(PlayerController).GetField("stats",Private).SetValue(player,upgrades);
   var snapshots=new string[definitions.Length];for(int i=0;i<definitions.Length;i++)snapshots[i]=JsonUtility.ToJson(definitions[i]);
   var damage=Array.Find(definitions,d=>d.effect==UpgradeEffect.DoubleBreading);upgrades.Grant(damage);upgrades.Grant(damage);
   console.Execute("  DeBuG\t1  ");
   foreach(var item in definitions){int expected=!item.IsGlobal?0:!item.stackable?1:item.maxStacks>0?Math.Min(5,item.maxStacks):5;Check(upgrades.Count(item)==expected,"debug 1 tops up only stats and respects limits / "+item.id);}
   Check(Mathf.Abs(player.MaxHealth-200)<.01f&&Mathf.Abs(upgrades.BaseAttackRate-1.5f)<.01f&&upgrades.ExtraProjectiles==5,"Five stacks update real HP, attack speed and projectile count");
   Check(!player.hasSchabowy&&!player.hasChrupiaca&&!player.hasMielony&&!player.hasLosos,"Stat preset does not give weapons");
   int before=upgrades.TotalStacks;console.Execute("debug 1");Check(upgrades.TotalStacks==before,"Repeating debug 1 does not stack stats again");
   upgrades.Grant(damage);console.Execute("debug 1");Check(upgrades.Count(damage)==6,"debug 1 preserves a stat already above five");
   var selected=player.weapon;before=upgrades.TotalStacks;console.Execute("debug 2");
   Check(player.hasSchabowy&&player.hasChrupiaca&&player.hasMielony&&player.hasLosos,"debug 2 unlocks every ranged weapon");
   Check(player.weapon==selected&&upgrades.TotalStacks==before&&!player.canFly&&player.pierogi==0,"Weapon preset preserves equipped item and does not grant upgrades or consumables");
   console.Execute("debug 2");Check(player.weapon==selected&&upgrades.TotalStacks==before,"Repeating debug 2 keeps equipment stable");
   console.Execute("debug 3");foreach(var item in definitions)Check(upgrades.Count(item)>0,"debug 3 unlocks every catalog upgrade / "+item.id);
   Check(upgrades.Count(damage)==6&&upgrades.ExtraProjectiles==5,"All-upgrade preset preserves existing higher stat levels");
   Check(upgrades.SchabowyExtraTargets>0&&upgrades.LososOrbitLaps>0&&upgrades.MielonyGroundBounces>0&&upgrades.ChrupiacaPiercing&&upgrades.ChrupiacaBleedDamage>0&&upgrades.PanBowlingStacks==1,"Weapon upgrades affect actual weapon-specific stats");
   before=upgrades.TotalStacks;console.Execute("debug 3");Check(upgrades.TotalStacks==before,"Repeating debug 3 does not add duplicate upgrade stacks");
   foreach(var command in new[]{"debug","debug 0","debug 4","debug -1","debug 1 5","debug banana"}){Check(console.Execute(command).Contains("Uzycie")&&upgrades.TotalStacks==before,"Invalid preset syntax has no gameplay effect / "+command);}
   string help=console.Execute("help");Check(help.Contains("debug 1")&&help.Contains("debug 2")&&help.Contains("debug 3"),"Console help documents all three presets");
   Check(console.Execute("list").Contains(damage.id),"Existing list command still works");
   console.Execute("give "+damage.id);Check(upgrades.Count(damage)==7,"Existing give command still works");
   for(int i=0;i<definitions.Length;i++)Check(JsonUtility.ToJson(definitions[i])==snapshots[i],"Presets do not mutate shared upgrade definitions / "+definitions[i].id);
   session.player=null;Check(console.Execute("debug 1").Contains("Brak aktywnego gracza")&&console.Execute("debug 2").Contains("Brak aktywnego gracza")&&console.Execute("debug 3").Contains("Brak aktywnego gracza"),"Presets reject missing active player safely");
   session.player=player;player.hasSchabowy=player.hasChrupiaca=player.hasMielony=player.hasLosos=false;console.Execute("debug 3");Check(!player.hasSchabowy&&!player.hasChrupiaca&&!player.hasMielony&&!player.hasLosos,"All-upgrade preset keeps weapon unlocks separate from debug 2");
   File.WriteAllLines("Validation/Reports/debug-preset-results.txt",results);EditorApplication.Exit(0);
  }catch(Exception error){results.Add("FAIL "+error);File.WriteAllLines("Validation/Reports/debug-preset-results.txt",results);Debug.LogException(error);EditorApplication.Exit(1);}
  finally{UnityEngine.Object.DestroyImmediate(root);}
 }
}
}
