using UnityEngine;
namespace RetyKotlety {
public class UpgradeChest : MonoBehaviour {
 // Preserve authored/legacy forced upgrades. Runtime selection is frozen separately at Open.
 public UpgradeDefinition reward;public bool opened;
 [Min(.1f)] public float disappearDelay=4f;
 GameSession session;PlayerController owner;bool displaying,claimed;float openedAt;GUIStyle title,body,small,button;UpgradeDefinition[] pool;readonly ChestLoot[] cards=new ChestLoot[24];
 const float RollDuration=3.2f;const int Winner=18;const float CardWidth=176,Gap=12,Step=CardWidth+Gap;
 public ChestLoot SelectedReward {get;private set;}
 public bool Claimed=>claimed;
 public bool ReadyToClaim=>displaying&&!claimed&&Time.unscaledTime-openedAt>=RollDuration;
 public bool CanOpen {get{
  if(opened)return false;var player=GameSession.Instance?GameSession.Instance.player:null;if(!player)return false;
  var upgrades=player.GetComponent<PlayerUpgrades>();
  if(reward&&reward.IsWeaponUpgrade&&(!upgrades||upgrades.CanAcquire(reward)))return true;
  return ChestLootRules.MissingWeapons(player).Count>0||ChestLootRules.EligibleUpgrades(upgrades,Catalog()).Count>0;
 }}
 UpgradeDefinition[] Catalog(){if(pool==null)pool=Resources.LoadAll<UpgradeDefinition>("Upgrades");return pool;}
 void Awake(){if(reward&&!reward.IsWeaponUpgrade)reward=null;Catalog();}
 void Start(){if(!opened)ChestSpawnEffect.Play(this);}
 public void Open(PlayerController player){
  session=GameSession.Instance;
  if(!session||!player||session.player!=player||player.health<=0||session.menuScene||session.won||session.paused||session.upgradeOpen||session.buildOpen||session.debugOpen||session.shopOpen||session.merchantOpen||Time.frameCount==session.modalClosedFrame||!CanOpen)return;
  if(!player.GetComponent<PlayerUpgrades>())player.gameObject.AddComponent<PlayerUpgrades>();
  var selected=ChestLootRules.Roll(player,Catalog(),reward);if(!selected.IsValid)return;
  SelectedReward=selected;reward=selected.Upgrade;owner=player;
  for(int i=0;i<cards.Length;i++)cards[i]=ChestLootRules.Roll(player,pool);
  cards[Winner]=SelectedReward;
  opened=true;displaying=true;openedAt=Time.unscaledTime;session.upgradeOpen=true;session.SetPause(true);
 }
 void Update(){if(ReadyToClaim&&Input.GetKeyDown(KeyCode.Escape))Claim();}
 // Keep the existing Claim method for authored tests while all callers share the same guards.
 void Claim(){TryClaim();}
 public bool TryClaim(){
  if(!ReadyToClaim||!session||GameSession.Instance!=session||!owner||session.player!=owner||owner.health<=0||session.won||!session.upgradeOpen||!session.paused||session.shopOpen||session.merchantOpen||session.buildOpen||session.debugOpen)return false;
  if(SelectedReward.IsWeapon){
   if(StageMerchant.Owns(owner,SelectedReward.Weapon))return false;
   owner.Receive(SelectedReward.Weapon);
  }else{
   var upgrades=owner.GetComponent<PlayerUpgrades>();if(!upgrades||!SelectedReward.Upgrade||!SelectedReward.Upgrade.IsWeaponUpgrade||!upgrades.Grant(SelectedReward.Upgrade))return false;
  }
  claimed=true;Close();var visual=GetComponent<UpgradeChestVisual>();if(visual)visual.RefreshState();
  var collider=GetComponent<Collider>();var bounds=collider?collider.bounds:new Bounds(transform.position,Vector3.one);
  float delay=Mathf.Max(.1f,disappearDelay);ChestSmoke.Emit(bounds,delay);Destroy(gameObject,delay);return true;
 }
 void Close(){
  displaying=false;
  if(session&&GameSession.Instance==session){
   session.upgradeOpen=false;session.modalClosedFrame=Time.frameCount;
   if(!session.won&&!session.shopOpen&&!session.merchantOpen&&!session.buildOpen&&!session.debugOpen)session.SetPause(false);
  }
 }
 void OnDisable(){if(displaying)Close();}
 static void Panel(Rect rect,Color color){var previous=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=previous;}
 void Styles(){
  if(title!=null)return;var font=Resources.Load<Font>("UI/PixelAE-Bold");
  title=new GUIStyle(GUI.skin.label){font=font,fontSize=30,alignment=TextAnchor.MiddleCenter};
  body=new GUIStyle(title){fontSize=18,wordWrap=true};small=new GUIStyle(body){fontSize=13};button=new GUIStyle(GUI.skin.button){font=font,fontSize=22};
 }
 void OnGUI(){
  if(!displaying||!SelectedReward.IsValid)return;Styles();var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;GUI.depth=-100;
  GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1280f,Screen.height/720f,1));
  Panel(new Rect(0,0,1280,720),new Color(.015f,.02f,.03f,.91f));Panel(new Rect(140,100,1000,520),new Color(.055f,.065f,.09f));
  Panel(new Rect(140,100,1000,4),SelectedReward.Color);GUI.Label(new Rect(180,126,920,50),"SKRZYNIA / ŁUP",title);
  GUI.Label(new Rect(180,179,920,30),"Losujesz nową broń ALBO ulepszenie broni. Jedna skrzynia — jedna nagroda.",small);
  float elapsed=Time.unscaledTime-openedAt,t=Mathf.Clamp01(elapsed/RollDuration);bool revealed=t>=1;
  float eased=1-Mathf.Pow(1-t,4);float final=Winner*Step+CardWidth*.5f-440;
  GUI.BeginGroup(new Rect(200,235,880,205));
  for(int i=0;i<cards.Length;i++){
   float x=i*Step-final*eased;if(x>880||x+CardWidth<0)continue;
   var card=cards[i];if(!card.IsValid)continue;
   var rect=new Rect(x,0,CardWidth,195);Panel(rect,new Color(.105f,.12f,.17f));Panel(new Rect(x,189,CardWidth,6),card.Color);
   if(card.Icon)GUI.DrawTexture(new Rect(x+20,12,CardWidth-40,92),card.Icon,ScaleMode.ScaleToFit);
   GUI.Label(new Rect(x+8,111,CardWidth-16,23),card.IsWeapon?"NOWA BROŃ":"ULEPSZENIE",small);
   GUI.Label(new Rect(x+8,137,CardWidth-16,28),card.WeaponName,body);
   GUI.Label(new Rect(x+8,168,CardWidth-16,22),card.IsWeapon?"ODBLOKUJ":card.Upgrade.CardName,small);
  }
  GUI.EndGroup();Panel(new Rect(638,225,4,222),new Color(1,.8f,.25f));
  if(revealed){
   var upgrades=owner?owner.GetComponent<PlayerUpgrades>():null;
   string stack=!SelectedReward.IsWeapon&&SelectedReward.Upgrade.stackable&&upgrades?"  x"+(upgrades.Count(SelectedReward.Upgrade)+1):"";
   GUI.Label(new Rect(200,461,880,34),SelectedReward.Title+stack,title);GUI.Label(new Rect(240,502,800,46),SelectedReward.Description,body);
   if(GUI.Button(new Rect(440,559,400,44),SelectedReward.IsWeapon?"ODBIERZ BROŃ":"ODBIERZ ULEPSZENIE",button))Claim();
  }else GUI.Label(new Rect(240,493,800,60),"OTWIERANIE...",body);
  GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;
 }
}
}
