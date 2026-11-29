using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace RetyKotlety.Editor {
public static class StageMerchantChecks {
 public static void RunAssertions(GameSession session){
  if(!Application.isPlaying||!session||!session.player)throw new InvalidOperationException("Merchant checks require an active play-mode session.");
  var results=new List<string>();
  Action<bool,string> check=(ok,message)=>{if(!ok)throw new Exception(message);results.Add("PASS "+message);};
  var selected=PlayerClassSelection.Selected;
  try{foreach(var kind in new[]{PlayerClass.Base,PlayerClass.Ninja,PlayerClass.Fisherman}){
   var root=new GameObject("Class regression");root.SetActive(false);var testPlayer=root.AddComponent<PlayerController>();
   PlayerClassSelection.Selected=kind;PlayerClassSelection.Apply(testPlayer);
   var weapon=PlayerClassSelection.StartingWeapon(kind);
   check(testPlayer.weapon==weapon&&StageMerchant.Owns(testPlayer,weapon),"Class starts with its assigned gun / "+kind);
   int count=(testPlayer.hasSchabowy?1:0)+(testPlayer.hasChrupiaca?1:0)+(testPlayer.hasMielony?1:0)+(testPlayer.hasLosos?1:0);
   check(count==1,"Class receives exactly one ranged weapon / "+kind);
   testPlayer.Receive(FoodKind.Mielony);PlayerClassSelection.Apply(testPlayer);
   check(testPlayer.hasMielony,"Reapplying class never strips purchased equipment / "+kind);
   UnityEngine.Object.Destroy(root);
  }
  }finally{PlayerClassSelection.Selected=selected;}
  var player=session.player;var progression=player.GetComponent<PlayerProgression>();
  var originalPosition=player.transform.position;var originalRotation=player.transform.rotation;var originalViewRotation=player.view.transform.localRotation;
  var parent=new GameObject("Merchant regression");
  StageMerchant trader=null,pimp=null;
  try{
   // A clear isolated nav-independent location prevents authored map props blocking the sight test.
   var body=player.GetComponent<CharacterController>();body.enabled=false;player.transform.position=new Vector3(300,10,300);body.enabled=true;
   player.transform.rotation=Quaternion.identity;player.view.transform.localRotation=Quaternion.identity;
   var groundPosition=new Vector3(300,player.view.transform.position.y-1.3f,303);
   trader=StageMerchant.Spawn(MerchantKind.Weapons,groundPosition,parent.transform);
   trader.transform.rotation=Quaternion.Euler(0,180,0);
   var missing=FoodKind.Schabowy;if(player.hasSchabowy)missing=FoodKind.Chrupiaca;if(player.hasSchabowy&&player.hasChrupiaca)missing=FoodKind.Losos;
   check(!trader.TryBuyWeapon(missing),"Weapons cannot be bought outside the merchant modal");
   session.SetPause(false);session.modalClosedFrame=-1;
   check(trader.Open()&&session.paused&&session.merchantOpen,"Talking to butcher pauses play and opens his modal");
   int before=progression.State.Points;
   if(before<StageMerchant.WeaponPrice(missing))check(!trader.TryBuyWeapon(missing)&&progression.State.Points==before,"Insufficient funds leave wallet and ownership unchanged");
   progression.State.AddPoints(250);
   before=progression.State.Points;int price=StageMerchant.WeaponPrice(missing);
   check(trader.TryBuyWeapon(missing)&&StageMerchant.Owns(player,missing)&&progression.State.Points==before-price,"Weapon purchase grants gun and deducts the exact price");
   before=progression.State.Points;
   check(!trader.TryBuyWeapon(missing)&&progression.State.Points==before,"Duplicate gun purchase is rejected without charging");
   check(!trader.TryBuyWeapon(FoodKind.Jetpack),"Trader rejects weapons outside his catalog");
   trader.Close();check(!StageMerchant.IsOpen&&!session.paused&&!session.merchantOpen,"Closing merchant restores play and clears modal state");
   trader.gameObject.SetActive(false);
   pimp=StageMerchant.Spawn(MerchantKind.Upgrades,groundPosition,parent.transform);
   check(pimp.Offers.Count==3,"Pimp offers three random eligible weapon upgrades");
   foreach(var offer in pimp.Offers)check(offer.IsWeaponUpgrade&&!offer.IsGlobal,"Pimp offers only weapon effects / "+offer.id);
   var first=pimp.Offers[0];var second=pimp.Offers[1];var third=pimp.Offers[2];
   check(first!=second&&first!=third&&second!=third,"Pimp cards contain no duplicates");
   session.modalClosedFrame=-1;check(pimp.Open(),"Pimp conversation opens in reach");
   pimp.Close();session.modalClosedFrame=-1;pimp.Open();
   check(pimp.Offers[0]==first&&pimp.Offers[1]==second&&pimp.Offers[2]==third,"Reopening Pimp keeps the same offers");
   var global=Array.Find(Resources.LoadAll<UpgradeDefinition>("Upgrades"),definition=>definition&&definition.IsGlobal);
   check(global!=null,"Global upgrade catalog is available for rejection test");
   before=progression.State.Points;int globalOwned=player.GetComponent<PlayerUpgrades>().Count(global);
   check(!pimp.TryBuyUpgrade(global)&&progression.State.Points==before&&player.GetComponent<PlayerUpgrades>().Count(global)==globalOwned,"Pimp rejects actual global upgrade without charging or granting it");
   var forged=ScriptableObject.CreateInstance<UpgradeDefinition>();forged.id=first.id;forged.effect=first.effect;
   before=progression.State.Points;
   check(!pimp.TryBuyUpgrade(forged)&&progression.State.Points==before,"Forged weapon upgrade with a real offer ID cannot be purchased");UnityEngine.Object.Destroy(forged);
   int owned=player.GetComponent<PlayerUpgrades>().Count(first);price=progression.Price(first);before=progression.State.Points;
   check(pimp.TryBuyUpgrade(first)&&player.GetComponent<PlayerUpgrades>().Count(first)==owned+1&&progression.State.Points==before-price,"Weapon upgrade purchase grants one stack and deducts exact price");
   check(WeaponEffectApplied(player.GetComponent<PlayerUpgrades>(),first),"Purchased weapon effect updates the corresponding weapon stats");
   foreach(var offer in pimp.Offers)check(offer.IsWeaponUpgrade&&!offer.IsGlobal,"Refreshed Pimp offer stays weapon-only / "+offer.id);
   if(!player.GetComponent<PlayerUpgrades>().CanAcquire(first)){
    before=progression.State.Points;
    check(!pimp.TryBuyUpgrade(first)&&progression.State.Points==before,"Completed nonstacking weapon upgrade cannot be bought twice");
   }
   check(pimp.Offers.Count<=3,"Pimp refresh keeps the three-card limit");
   pimp.Close();
  }finally{
   if(trader)trader.Close();if(pimp)pimp.Close();
   var body=player.GetComponent<CharacterController>();body.enabled=false;player.transform.SetPositionAndRotation(originalPosition,originalRotation);body.enabled=true;player.view.transform.localRotation=originalViewRotation;
   UnityEngine.Object.Destroy(parent);PlayerClassSelection.Selected=selected;
  }
  Directory.CreateDirectory("Validation/Reports");File.WriteAllLines("Validation/Reports/stage-merchant-results.txt",results);
 }
 static bool WeaponEffectApplied(PlayerUpgrades upgrades,UpgradeDefinition definition){
  switch(definition.effect){
   case UpgradeEffect.SchabowyRicochet:return upgrades.SchabowyExtraTargets>=definition.extraTargets&&upgrades.SchabowyTargetRange>=definition.targetRange;
   case UpgradeEffect.ChrupiacaPiercing:return upgrades.ChrupiacaPiercing;
   case UpgradeEffect.ChrupiacaBleed:return upgrades.ChrupiacaBleedDamage>=definition.bleedDamage&&upgrades.ChrupiacaBleedDuration>=definition.bleedDuration;
   case UpgradeEffect.MielonyBounce:return upgrades.MielonyGroundBounces>=definition.groundBounces;
   case UpgradeEffect.LososOrbit:return upgrades.LososOrbitLaps>=definition.orbitLaps;
   case UpgradeEffect.PanBowling:return upgrades.PanBowlingStacks>0;
   default:return false;
  }
 }
}
}
