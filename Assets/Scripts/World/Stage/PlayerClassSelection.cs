using UnityEngine;
namespace RetyKotlety {
public enum PlayerClass { Base, Ninja, Fisherman }
public static class PlayerClassSelection {
 const string Preference="playerClass";
 public static PlayerClass Selected {
  get=>(PlayerClass)Mathf.Clamp(PlayerPrefs.GetInt(Preference,0),0,2);
  set {PlayerPrefs.SetInt(Preference,Mathf.Clamp((int)value,0,2));PlayerPrefs.Save();}
 }
 public static string Name(PlayerClass kind)=>kind==PlayerClass.Ninja?"NINJA":kind==PlayerClass.Fisherman?"RYBAK":"BASE";
 public static FoodKind StartingWeapon(PlayerClass kind)=>kind==PlayerClass.Ninja?FoodKind.Chrupiaca:kind==PlayerClass.Fisherman?FoodKind.Losos:FoodKind.Schabowy;
 public static string WeaponName(FoodKind kind)=>kind==FoodKind.Chrupiaca?"Chrupiąca":kind==FoodKind.Losos?"Ryba":kind==FoodKind.Mielony?"Mielony":"Schabowy";
 public static string IconPath(FoodKind kind)=>"UI/"+(kind==FoodKind.Chrupiaca?"chrupiaca-v2":kind==FoodKind.Losos?"losos-v2":kind==FoodKind.Mielony?"kotlet_mielony-v2":"kotlet_schabowy-v2");
 public static void Apply(PlayerController player){
  if(!player||player.GetComponent<ClassLoadoutApplied>())return;
  var marker=player.gameObject.AddComponent<ClassLoadoutApplied>();marker.StartingWeapon=StartingWeapon(Selected);
  player.hasSchabowy=player.hasChrupiaca=player.hasMielony=player.hasLosos=false;
  player.Receive(StartingWeapon(Selected));
 }
 public static void DrawMenu(Font font){
  var old=GUI.color;GUI.color=new Color(.035f,.045f,.055f,.96f);GUI.DrawTexture(new Rect(25,245,335,360),Texture2D.whiteTexture);GUI.color=old;
  var title=new GUIStyle(GUI.skin.label){font=font,fontSize=25,alignment=TextAnchor.MiddleCenter};
  var detail=new GUIStyle(title){fontSize=16,wordWrap=true};
  var button=new GUIStyle(GUI.skin.button){font=font,fontSize=20,alignment=TextAnchor.MiddleLeft};
  GUI.Label(new Rect(45,260,295,38),"KLASA POSTACI",title);
  for(int i=0;i<3;i++){
   var kind=(PlayerClass)i;var weapon=StartingWeapon(kind);var selected=Selected==kind;
   GUI.backgroundColor=selected?new Color(.92f,.65f,.24f):Color.white;
   if(GUI.Button(new Rect(45,310+i*75,295,65),(selected?"✓ ":"   ")+Name(kind)+"\n   "+WeaponName(weapon),button))Selected=kind;
   var icon=Resources.Load<Texture2D>(IconPath(weapon));if(icon)GUI.DrawTexture(new Rect(266,316+i*75,53,53),icon,ScaleMode.ScaleToFit);
  }
  GUI.backgroundColor=Color.white;
  GUI.Label(new Rect(45,543,295,50),"Patelnię masz zawsze.\nPozostałe bronie kupisz u Rzeźnika.",detail);
 }
}

}
