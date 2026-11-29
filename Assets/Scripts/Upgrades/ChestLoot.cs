using System.Collections.Generic;
using UnityEngine;
namespace RetyKotlety {
// A chest grants exactly one branch: a missing ranged weapon OR a weapon upgrade.
public readonly struct ChestLoot {
 public readonly UpgradeDefinition Upgrade;
 public readonly FoodKind Weapon;
 public readonly bool IsWeapon;
 public bool IsValid=>IsWeapon?ChestLootRules.IsRangedWeapon(Weapon):Upgrade&&Upgrade.IsWeaponUpgrade;
 public ChestLoot(UpgradeDefinition upgrade){Upgrade=upgrade;Weapon=FoodKind.Pan;IsWeapon=false;}
 public ChestLoot(FoodKind weapon){Upgrade=null;Weapon=weapon;IsWeapon=true;}
 public Color Color=>IsWeapon?new Color(1,.72f,.22f):Upgrade?Upgrade.color:UnityEngine.Color.white;
 public Texture2D Icon=>IsWeapon?Resources.Load<Texture2D>(PlayerClassSelection.IconPath(Weapon)):Upgrade?Upgrade.icon:null;
 public string WeaponName=>(IsWeapon?Weapon:Upgrade?Upgrade.Weapon:FoodKind.Pan)==FoodKind.Pan?"Patelnia":PlayerClassSelection.WeaponName(IsWeapon?Weapon:Upgrade.Weapon);
 public string Title=>IsWeapon?"NOWA BROŃ / "+WeaponName:Upgrade?Upgrade.title:"";
 public string Description=>IsWeapon?"Odblokuj broń na resztę podejścia. Możesz ją od razu wybrać.":Upgrade?Upgrade.description:"";
}
public static class ChestLootRules {
 static readonly FoodKind[] Weapons={FoodKind.Schabowy,FoodKind.Chrupiaca,FoodKind.Mielony,FoodKind.Losos};
 public static bool IsRangedWeapon(FoodKind weapon)=>weapon==FoodKind.Schabowy||weapon==FoodKind.Chrupiaca||weapon==FoodKind.Mielony||weapon==FoodKind.Losos;
 public static List<FoodKind> MissingWeapons(PlayerController player){
  var result=new List<FoodKind>();if(!player)return result;
  foreach(var weapon in Weapons)if(!StageMerchant.Owns(player,weapon))result.Add(weapon);return result;
 }
 public static List<UpgradeDefinition> EligibleUpgrades(PlayerUpgrades upgrades,IEnumerable<UpgradeDefinition> catalog){
  var result=new List<UpgradeDefinition>();var ids=new HashSet<string>();if(catalog==null)return result;
  foreach(var definition in catalog)if(definition&&definition.IsWeaponUpgrade&&!string.IsNullOrEmpty(definition.id)&&(!upgrades||upgrades.CanAcquire(definition))&&ids.Add(definition.id))result.Add(definition);
  return result;
 }
 public static ChestLoot Roll(PlayerController player,UpgradeDefinition[] catalog,UpgradeDefinition forced=null){
  if(!player)return default;
  var upgrades=player.GetComponent<PlayerUpgrades>();
  if(forced&&forced.IsWeaponUpgrade&&(!upgrades||upgrades.CanAcquire(forced)))return new ChestLoot(forced);
  var missing=MissingWeapons(player);var available=EligibleUpgrades(upgrades,catalog);
  // Choose the category before choosing an item: a larger upgrade pool never biases 50/50.
  if(missing.Count>0&&(available.Count==0||Random.value<.5f))return new ChestLoot(missing[Random.Range(0,missing.Count)]);
  if(available.Count==0)return default;
  var owned=new List<UpgradeDefinition>();foreach(var definition in available)if(StageMerchant.Owns(player,definition.Weapon))owned.Add(definition);
  // Favor an immediately useful effect while keeping all weapon effects in the loot pool.
  var source=owned.Count>0&&Random.value<.75f?owned:available;
  return new ChestLoot(source[Random.Range(0,source.Count)]);
 }
}
}
