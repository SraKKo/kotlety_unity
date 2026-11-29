using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace RetyKotlety.Editor {
public static class UpgradeChestLootChecks {
 public static void RunAssertions(GameSession session){
  if(!Application.isPlaying||!session||!session.player)throw new InvalidOperationException("Chest loot checks require an active player/session in Play Mode.");
  var results=new List<string>();Action<bool,string> check=(valid,message)=>{if(!valid)throw new Exception(message);results.Add("PASS "+message);};
  var original=session.player;bool paused=session.paused,won=session.won,upgradeOpen=session.upgradeOpen,shopOpen=session.shopOpen,merchantOpen=session.merchantOpen,buildOpen=session.buildOpen,debugOpen=session.debugOpen;int closedFrame=session.modalClosedFrame;
  var randomState=UnityEngine.Random.state;
  var fixture=new GameObject("Chest reward assertions");fixture.SetActive(false);
  var player=fixture.AddComponent<PlayerController>();var upgrades=fixture.GetComponent<PlayerUpgrades>();if(!upgrades)upgrades=fixture.AddComponent<PlayerUpgrades>();
  var catalog=Resources.LoadAll<UpgradeDefinition>("Upgrades");var globals=Array.Find(catalog,definition=>definition&&definition.IsGlobal);var chests=new List<UpgradeChest>();var temporary=new List<UpgradeDefinition>();
  try{
   session.player=player;session.won=false;session.upgradeOpen=session.shopOpen=session.merchantOpen=session.buildOpen=session.debugOpen=false;session.SetPause(false);session.modalClosedFrame=-1;
   check(ChestLootRules.MissingWeapons(player).Count==4&&!ChestLootRules.MissingWeapons(player).Contains(FoodKind.Pan),"Fresh classless player can loot exactly four ranged weapons; pan is never a new weapon reward");
   var eligible=ChestLootRules.EligibleUpgrades(upgrades,catalog);var ids=new HashSet<string>();
   check(eligible.Count>0,"Weapon upgrade pool is available");
   foreach(var definition in eligible)check(definition.IsWeaponUpgrade&&!definition.IsGlobal&&ids.Add(definition.id),"Eligible upgrade is a unique weapon effect / "+definition.id);
   UnityEngine.Random.InitState(86192);int guns=0,effects=0;bool validPool=true;
   for(int i=0;i<2000;i++){var loot=ChestLootRules.Roll(player,catalog);if(loot.IsWeapon)guns++;else effects++;validPool&=loot.IsValid&&(loot.IsWeapon?ChestLootRules.IsRangedWeapon(loot.Weapon)&&!StageMerchant.Owns(player,loot.Weapon):loot.Upgrade.IsWeaponUpgrade&&!loot.Upgrade.IsGlobal);}
   check(validPool,"Every random chest reward comes from missing guns or eligible weapon upgrades, never globals");
   check(guns>=900&&guns<=1100&&effects==2000-guns,"Chest chooses category near 50/50 independent of pool sizes / guns="+guns);
   var forced=Make("chest-test-schabowy",UpgradeEffect.SchabowyRicochet);temporary.Add(forced);
   var chest=Create(chests,forced);
   chest.Open(original);check(!chest.opened&&!session.upgradeOpen,"A caller other than the current player cannot open a chest");
   session.shopOpen=true;chest.Open(player);check(!chest.opened,"Shop modal blocks chest opening");session.shopOpen=false;
   session.merchantOpen=true;chest.Open(player);check(!chest.opened,"Merchant modal blocks chest opening");session.merchantOpen=false;
   session.buildOpen=true;chest.Open(player);check(!chest.opened,"Build modal blocks chest opening");session.buildOpen=false;
   session.debugOpen=true;chest.Open(player);check(!chest.opened,"Debug modal blocks chest opening");session.debugOpen=false;
   chest.Open(player);
   check(chest.opened&&session.paused&&session.upgradeOpen&&chest.SelectedReward.Upgrade==forced&&!chest.SelectedReward.IsWeapon&&chest.reward==forced,"Authored forced weapon upgrade stays deterministic and pauses the chest modal");
   check(!chest.TryClaim()&&!chest.Claimed&&upgrades.Count(forced)==0,"Reward cannot be claimed before roulette finishes");
   FinishRoll(chest);session.player=original;
   check(!chest.TryClaim()&&upgrades.Count(forced)==0,"Claim cannot redirect a reward to a different current player");session.player=player;
   int stacks=upgrades.TotalStacks;
   check(chest.TryClaim()&&upgrades.Count(forced)==1&&upgrades.TotalStacks==stacks+1&&WeaponCount(player)==0,"Upgrade claim grants one effect without unlocking a free related gun");
   check(chest.Claimed&&!chest.TryClaim()&&upgrades.Count(forced)==1&&!chest.CanOpen,"Consumed chest cannot grant twice or be reopened");
   check(!session.paused&&!session.upgradeOpen&&Time.timeScale==1,"Claim releases only the chest modal and restores gameplay");
   var upgradeOnly=Make("chest-test-mielony",UpgradeEffect.MielonyBounce);temporary.Add(upgradeOnly);
   var immutable=Create(chests,upgradeOnly);session.modalClosedFrame=-1;immutable.Open(player);
   immutable.reward=globals;FinishRoll(immutable);
   check(immutable.TryClaim()&&upgrades.Count(upgradeOnly)==1&&(!globals||upgrades.Count(globals)==0)&&WeaponCount(player)==0,"Changing the public legacy field after opening cannot replace the frozen reward or grant a gun");
   var weaponChest=Create(chests);SetPool(weaponChest,Array.Empty<UpgradeDefinition>());session.modalClosedFrame=-1;
   check(weaponChest.CanOpen,"Chest remains openable when only a missing gun is eligible");weaponChest.Open(player);
   var selected=weaponChest.SelectedReward;
   check(selected.IsWeapon&&selected.Upgrade==null&&weaponChest.reward==null,"Gun branch contains only a new weapon, without an upgrade reward");
   stacks=upgrades.TotalStacks;FinishRoll(weaponChest);
   check(weaponChest.TryClaim()&&StageMerchant.Owns(player,selected.Weapon)&&WeaponCount(player)==1&&upgrades.TotalStacks==stacks,"Weapon claim grants exactly one missing gun and no upgrade");
   bool noDuplicates=true;for(int i=0;i<60;i++){var loot=ChestLootRules.Roll(player,Array.Empty<UpgradeDefinition>());noDuplicates&=loot.IsWeapon&&loot.Weapon!=selected.Weapon;}
   check(noDuplicates,"Already owned gun cannot be rolled again");
   player.hasSchabowy=player.hasChrupiaca=player.hasMielony=player.hasLosos=true;
   var fallback=ChestLootRules.Roll(player,catalog);check(fallback.IsValid&&!fallback.IsWeapon&&fallback.Upgrade.IsWeaponUpgrade,"All-guns-owned fallback selects only a weapon upgrade");
   var exhausted=Create(chests);SetPool(exhausted,Array.Empty<UpgradeDefinition>());check(!exhausted.CanOpen,"Chest closes eligibility when neither category has a remaining reward");
   var legacyGlobal=Create(chests,globals);session.modalClosedFrame=-1;legacyGlobal.Open(player);
   check(legacyGlobal.opened&&legacyGlobal.SelectedReward.IsValid&&!legacyGlobal.SelectedReward.IsWeapon&&legacyGlobal.SelectedReward.Upgrade.IsWeaponUpgrade,"Legacy global reward is rejected and replaced by an eligible weapon upgrade");
   var cards=(ChestLoot[])typeof(UpgradeChest).GetField("cards",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(legacyGlobal);
   bool cardValidity=true;foreach(var card in cards)cardValidity&=card.IsValid&&(card.IsWeapon||card.Upgrade.IsWeaponUpgrade);
   check(cardValidity,"Roulette cards display only supported loot categories and icons");
   session.won=true;UnityEngine.Object.DestroyImmediate(legacyGlobal.gameObject);
   check(session.won&&session.paused&&Time.timeScale==0,"Closing a chest after Win cannot unpause the victory screen");
  }finally{
   foreach(var chest in chests)if(chest)UnityEngine.Object.DestroyImmediate(chest.gameObject);
   session.player=original;session.won=won;session.upgradeOpen=upgradeOpen;session.shopOpen=shopOpen;session.merchantOpen=merchantOpen;session.buildOpen=buildOpen;session.debugOpen=debugOpen;session.modalClosedFrame=closedFrame;session.SetPause(paused);
   UnityEngine.Random.state=randomState;foreach(var definition in temporary)if(definition)UnityEngine.Object.DestroyImmediate(definition);UnityEngine.Object.DestroyImmediate(fixture);
  }
  Directory.CreateDirectory("Validation/Reports");File.WriteAllLines("Validation/Reports/chest-loot-results.txt",results);
 }
 static UpgradeDefinition Make(string id,UpgradeEffect effect){var definition=ScriptableObject.CreateInstance<UpgradeDefinition>();definition.id=id;definition.effect=effect;return definition;}
 static UpgradeChest Create(List<UpgradeChest> cleanup,UpgradeDefinition forced=null){var root=new GameObject("Chest regression");var chest=root.AddComponent<UpgradeChest>();chest.reward=forced;cleanup.Add(chest);return chest;}
 static int WeaponCount(PlayerController player)=>(player.hasSchabowy?1:0)+(player.hasChrupiaca?1:0)+(player.hasMielony?1:0)+(player.hasLosos?1:0);
 static void FinishRoll(UpgradeChest chest)=>typeof(UpgradeChest).GetField("openedAt",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(chest,Time.unscaledTime-3.3f);
 static void SetPool(UpgradeChest chest,UpgradeDefinition[] pool)=>typeof(UpgradeChest).GetField("pool",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(chest,pool);
}
}
