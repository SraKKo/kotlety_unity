using System;
using System.Collections.Generic;
using UnityEngine;
namespace RetyKotlety {
public enum MerchantKind { Weapons, Upgrades }
[DefaultExecutionOrder(-150)]
public sealed class StageMerchant : MonoBehaviour {
 public MerchantKind Kind {get;private set;}
 public static StageMerchant Current {get;private set;}
 public static bool IsOpen=>Current;
 readonly List<UpgradeDefinition> offers=new List<UpgradeDefinition>();
 public IReadOnlyList<UpgradeDefinition> Offers=>offers;
 GameSession session;TextMesh marker;
 UpgradeDefinition[] catalog;
 GUIStyle title,body,small,button,cardTitle;
 float openedAt;
 string notice="";
 public static StageMerchant Spawn(MerchantKind kind,Vector3 groundPosition,Transform parent){
  var root=new GameObject(kind==MerchantKind.Weapons?"Rzeźnik / handel bronią":"Pimp / ulepszenia");
  root.transform.SetParent(parent,false);root.transform.position=groundPosition;
  var merchant=root.AddComponent<StageMerchant>();merchant.Kind=kind;merchant.session=GameSession.Instance;
  var collider=root.AddComponent<CapsuleCollider>();collider.height=1.8f;collider.radius=.32f;collider.center=Vector3.up*.9f;
  StageCharacterVisual.Create(kind==MerchantKind.Weapons?"Butcher":"Pimp",root.transform,1.8f);
  var labelObject=new GameObject("Szyld");labelObject.transform.SetParent(root.transform,false);labelObject.transform.localPosition=Vector3.up*2.08f;
  var label=labelObject.AddComponent<TextMesh>();merchant.marker=label;
  var font=Resources.Load<Font>("UI/PixelAE-Bold");if(font){label.font=font;label.GetComponent<Renderer>().sharedMaterial=font.material;}label.text=kind==MerchantKind.Weapons?"RZEŹNIK":"PIMP";label.anchor=TextAnchor.MiddleCenter;label.fontSize=48;label.characterSize=.07f;label.color=kind==MerchantKind.Weapons?new Color(1,.45f,.25f):new Color(.8f,.45f,1);
  merchant.catalog=Array.FindAll(Resources.LoadAll<UpgradeDefinition>("Upgrades"),definition=>definition&&definition.IsWeaponUpgrade);
  merchant.RefreshOffers();return merchant;
 }
 bool InReach(PlayerController player){
  if(!player||!player.view||Vector3.Distance(player.transform.position,transform.position+Vector3.up*.9f)>4.5f)return false;
  var origin=player.view.transform.position;var target=transform.position+Vector3.up*1.3f;var direction=target-origin;
  if(Vector3.Dot(player.view.transform.forward,direction.normalized)<.45f)return false;
  return !Physics.Raycast(origin,direction.normalized,out var hit,direction.magnitude,~((1<<8)|(1<<9)|(1<<11)),QueryTriggerInteraction.Ignore)||hit.transform.IsChildOf(transform);
 }
 bool CanTrade=>session&&Current==this&&session.merchantOpen&&session.player&&session.player.health>0&&!session.won&&InReach(session.player);
 public bool Open(){
  session=GameSession.Instance;
  if(!session||session.menuScene||session.paused||session.won||Current||session.upgradeOpen||session.buildOpen||session.debugOpen||session.shopOpen||Time.frameCount==session.modalClosedFrame||!InReach(session.player))return false;
  Current=this;session.merchantOpen=true;session.SetPause(true);openedAt=Time.unscaledTime;notice="";return true;
 }
 public void Close(){
  if(Current!=this)return;
  Current=null;
  if(!session)return;
  session.merchantOpen=false;session.modalClosedFrame=Time.frameCount;
  if(!session.won)session.SetPause(false);
 }
 void LateUpdate(){if(marker&&session&&session.player&&session.player.view)marker.transform.rotation=Quaternion.LookRotation(marker.transform.position-session.player.view.transform.position);}
 void OnDisable(){Close();}
 void Update(){
  if(!session)session=GameSession.Instance;
  if(!session||session.menuScene||session.won)return;
  if(Current==this){if(Time.unscaledTime-openedAt>.15f&&(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.F)))Close();return;}
  if(!session.paused&&!IsOpen&&Time.frameCount!=session.modalClosedFrame&&InReach(session.player)&&Input.GetKeyDown(KeyCode.F))Open();
 }
 public void RefreshOffers(){
  if(Kind!=MerchantKind.Upgrades)return;
  if(catalog==null)catalog=Array.FindAll(Resources.LoadAll<UpgradeDefinition>("Upgrades"),definition=>definition&&definition.IsWeaponUpgrade);
  var player=session?session.player:GameSession.Instance?GameSession.Instance.player:null;
  var upgrades=player?player.GetComponent<PlayerUpgrades>():null;
  if(!upgrades)return;
  var fresh=new List<UpgradeDefinition>();var ids=new HashSet<string>();
  foreach(var definition in catalog)if(definition&&definition.IsWeaponUpgrade&&upgrades.CanAcquire(definition)&&ids.Add(definition.id))fresh.Add(definition);
  for(int i=fresh.Count-1;i>0;i--){int other=UnityEngine.Random.Range(0,i+1);var swap=fresh[i];fresh[i]=fresh[other];fresh[other]=swap;}
  offers.Clear();for(int i=0;i<Mathf.Min(3,fresh.Count);i++)offers.Add(fresh[i]);
 }
 public static int WeaponPrice(FoodKind kind)=>kind==FoodKind.Schabowy?20:kind==FoodKind.Chrupiaca?25:kind==FoodKind.Mielony?30:kind==FoodKind.Losos?30:int.MaxValue;
 public static bool Owns(PlayerController player,FoodKind kind)=>player&&(kind==FoodKind.Pan||kind==FoodKind.Schabowy&&player.hasSchabowy||kind==FoodKind.Chrupiaca&&player.hasChrupiaca||kind==FoodKind.Mielony&&player.hasMielony||kind==FoodKind.Losos&&player.hasLosos);
 public bool TryBuyWeapon(FoodKind kind){
  if(!CanTrade||Kind!=MerchantKind.Weapons||kind!=FoodKind.Schabowy&&kind!=FoodKind.Chrupiaca&&kind!=FoodKind.Mielony&&kind!=FoodKind.Losos||Owns(session.player,kind))return false;
  var progression=session.player.GetComponent<PlayerProgression>();int price=WeaponPrice(kind);
  if(!progression||!progression.State.TrySpend(price))return false;
  session.player.Receive(kind);notice="Kupiono: "+PlayerClassSelection.WeaponName(kind)+". Broń jest już w dłoni.";return true;
 }
 public bool TryBuyUpgrade(UpgradeDefinition definition){
  if(!CanTrade||Kind!=MerchantKind.Upgrades||!definition||!definition.IsWeaponUpgrade||catalog==null||Array.IndexOf(catalog,definition)<0||!offers.Contains(definition))return false;
  var progression=session.player.GetComponent<PlayerProgression>();var upgrades=session.player.GetComponent<PlayerUpgrades>();
  if(!progression||!upgrades||!upgrades.CanAcquire(definition))return false;
  int price=progression.Price(definition);
  if(progression.State.Points<price||!upgrades.Grant(definition))return false;
  progression.State.TrySpend(price);notice="Kupiono: "+definition.CardName;RefreshOffers();return true;
 }
 void Styles(){
  if(title!=null)return;var font=Resources.Load<Font>("UI/PixelAE-Bold");
  title=new GUIStyle(GUI.skin.label){font=font,fontSize=30};body=new GUIStyle(title){fontSize=19,wordWrap=true};small=new GUIStyle(body){fontSize=15};button=new GUIStyle(GUI.skin.button){font=font,fontSize=19};cardTitle=new GUIStyle(body){fontSize=21,alignment=TextAnchor.MiddleCenter};
 }
 static void Panel(Rect rect,Color color){var previous=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=previous;}
 void OnGUI(){
  if(!session||session.menuScene||session.won||!session.player)return;
  Styles();var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;bool enabledBefore=GUI.enabled;
  GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1280f,Screen.height/720f,1));
  if(Current!=this){
   if(!session.paused&&!IsOpen&&InReach(session.player)){GUI.depth=-25;Panel(new Rect(410,520,460,46),new Color(.035f,.04f,.055f,.95f));GUI.Label(new Rect(430,530,420,30),Kind==MerchantKind.Weapons?"F — Rzeźnik / nowe bronie":"F — Pimp / ulepszenia broni",body);}
  }else{
   GUI.depth=-110;float reveal=Mathf.SmoothStep(0,1,(Time.unscaledTime-openedAt)/.25f);
   Panel(new Rect(0,0,1280,720),new Color(.015f,.02f,.03f,.95f*reveal));
   Panel(new Rect(80,60,1120,600),new Color(.055f,.065f,.085f));
   GUI.Label(new Rect(115,85,800,45),Kind==MerchantKind.Weapons?"RZEŹNIK / ŚWIEŻA DOSTAWA":"PIMP / ULEPSZENIA BRONI",title);
   var progression=session.player.GetComponent<PlayerProgression>();
   GUI.Label(new Rect(945,91,225,40),"PKT "+progression.State.Points,body);
   GUI.Label(new Rect(115,136,1050,45),Kind==MerchantKind.Weapons?"Każda broń zostaje z tobą do końca podejścia.":"Trzy ulepszenia broni. Nowa oferta po zakupie i przy kolejnej fali.",body);
   if(Kind==MerchantKind.Weapons){
    var weapons=new[]{FoodKind.Schabowy,FoodKind.Chrupiaca,FoodKind.Mielony,FoodKind.Losos};
    for(int i=0;i<weapons.Length;i++){
     var weapon=weapons[i];float x=115+i*267;
     Panel(new Rect(x,205,250,320),new Color(.105f,.12f,.15f));
     var icon=Resources.Load<Texture2D>(PlayerClassSelection.IconPath(weapon));if(icon)GUI.DrawTexture(new Rect(x+63,223,124,124),icon,ScaleMode.ScaleToFit);
     GUI.Label(new Rect(x+10,365,230,40),PlayerClassSelection.WeaponName(weapon),cardTitle);
     bool owned=Owns(session.player,weapon);int price=WeaponPrice(weapon);
     GUI.Label(new Rect(x+10,410,230,40),owned?"W TWOIM EKWIPUNKU":price+" PKT",cardTitle);
     GUI.enabled=enabledBefore&&CanTrade&&!owned&&progression.State.Points>=price;
     if(GUI.Button(new Rect(x+15,462,220,44),owned?"POSIADANA":"KUP BROŃ",button))TryBuyWeapon(weapon);
     GUI.enabled=enabledBefore;
    }
   }else{
    for(int i=0;i<offers.Count;i++){
     var offer=offers[i];float x=115+i*357;var upgrades=session.player.GetComponent<PlayerUpgrades>();int price=progression.Price(offer);
     Panel(new Rect(x,195,335,350),new Color(.105f,.12f,.15f));Panel(new Rect(x,195,335,4),offer.color);
     if(offer.icon)GUI.DrawTexture(new Rect(x+117,210,100,100),offer.icon,ScaleMode.ScaleToFit);
     GUI.Label(new Rect(x+15,322,305,58),(offer.Weapon==FoodKind.Pan?"Patelnia":PlayerClassSelection.WeaponName(offer.Weapon))+"\n"+offer.CardName,cardTitle);
     GUI.Label(new Rect(x+15,387,305,45),(offer.stackable?"Poziom "+upgrades.Count(offer)+" → "+(upgrades.Count(offer)+1):"Odblokuj nowy efekt"),cardTitle);
     GUI.Label(new Rect(x+15,432,305,55),offer.description,small);
     GUI.enabled=enabledBefore&&CanTrade&&upgrades.CanAcquire(offer)&&progression.State.Points>=price;
     if(GUI.Button(new Rect(x+15,490,305,40),"KUP / "+price+" PKT",button)){TryBuyUpgrade(offer);break;}
     GUI.enabled=enabledBefore;
    }
    if(offers.Count==0)GUI.Label(new Rect(180,300,900,80),"Wszystkie dostępne ulepszenia zostały zdobyte.",cardTitle);
   }
   GUI.enabled=enabledBefore;GUI.Label(new Rect(115,560,1040,35),notice,small);
   if(GUI.Button(new Rect(420,602,440,40),"WRÓĆ DO WALKI / F lub ESC",button))Close();
  }
  GUI.enabled=enabledBefore;GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;
 }
}
}
