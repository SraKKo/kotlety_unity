using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
namespace RetyKotlety {
// One director owns each stage. Scene transitions preserve the run, restart/menu clear it.
public class StageRunDirector : MonoBehaviour {
 public static StageRunDirector Active {get;private set;}
 public static bool HasPendingTransition=>carry!=null;
 public int Wave {get;private set;}
 public int Stage {get;private set;}=1;
 public float RunSeconds {get;private set;}
 public int LivingCount {get{enemies.RemoveAll(e=>!e||e.health<=0);return enemies.Count;}}
 public bool BossDefeated {get;private set;}
 public bool Choosing {get;private set;}
 public MrPiggyBoss Boss {get;private set;}
 public const int BossWave=5;
 readonly List<Enemy> enemies=new List<Enemy>();
 readonly List<ControlPoint> points=new List<ControlPoint>();
 readonly List<UpgradeChest> chests=new List<UpgradeChest>();
 public const int InitialChestCount=1,ChestWaveInterval=3,MaxUnopenedChests=3;int pendingChests;float nextChestAttempt;Vector3 chestStart;
 GameSession session;int issued,waveSize;float nextWave,nextPack,spawnRetryAt;bool ready,waiting=true,farming,bossStarted;
 Vector3 exitPosition;StageMerchant butcher,pimp;MerchantMigration merchantMigration;GUIStyle text,title,button;
 class Carry {
  public int stage,level,xp,points,kills,pierogi;public float elapsed,health;
  public bool schabowy,chrupiaca,mielony,losos,canFly;public float fuel;public FoodKind equipped;
  public PlayerStageBuffs.SavedBuff[] buffs;
  public readonly List<string> upgrades=new List<string>();public readonly List<int> counts=new List<int>();
 }
 static Carry carry;
 public static void ResetRun(){carry=null;}
 public static void Install(GameSession game){
  string scene=game.gameObject.scene.name;
  if(game.menuScene||scene!=PostSovietDistrict.SceneName&&scene!=ProgressionArenaBootstrap.SceneName)return;
  foreach(var legacy in UnityEngine.Object.FindObjectsByType<DistrictCombat>())legacy.enabled=false;
  foreach(var legacy in UnityEngine.Object.FindObjectsByType<ProgressionArenaWaves>())legacy.enabled=false;
  if(!game.GetComponent<StageRunDirector>())game.gameObject.AddComponent<StageRunDirector>();
 }
 void Awake(){Active=this;session=GetComponent<GameSession>();}
 IEnumerator Start(){
  yield return null;
  if(!session||!session.player)yield break;
  RestoreCarry();
  merchantMigration=GetComponent<MerchantMigration>();if(!merchantMigration)merchantMigration=gameObject.AddComponent<MerchantMigration>();
  merchantMigration.Initialize(session,CreateMerchant);RefreshMerchants(0);
  InitializeChests();nextWave=Time.time+10;ready=true;
 }
 void RefreshMerchants(int wave){
  if(!merchantMigration||!merchantMigration.RefreshForWave(wave))return;
  butcher=merchantMigration.Butcher;pimp=merchantMigration.Pimp;
 }
 StageMerchant CreateMerchant(MerchantKind kind,StageMerchant other){
  var start=session.player.transform.position;
  for(int i=0;i<40;i++){
   float angle=(i%10)*Mathf.PI/5;float distance=4+(i/10)*2;
   var candidate=start+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*distance;
   var previous=kind==MerchantKind.Weapons?butcher:pimp;if(previous&&Vector3.Distance(previous.transform.position,candidate)<3)continue;
   if(!FindFloor(candidate,1.8f,.45f,out var floor)||other&&Vector3.Distance(other.transform.position,floor)<3||!ConnectedToPlayer(floor))continue;
   var npc=StageMerchant.Spawn(kind,floor,transform);
   var facing=start-floor;facing.y=0;if(facing.sqrMagnitude>.01f)npc.transform.rotation=Quaternion.LookRotation(facing);
   return npc;
  }
  Debug.LogError("No reachable free location for merchant "+kind);return null;
 }
 bool ConnectedToPlayer(Vector3 floor){
  if(!NavMesh.SamplePosition(session.player.transform.position,out var playerNav,4,NavMesh.AllAreas))return false;
  var path=new NavMeshPath();return NavMesh.CalculatePath(floor,playerNav.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
 }
 void Update(){
  if(!ready||!session||!session.player||session.paused||session.won||session.player.health<=0)return;
  RunSeconds+=Time.deltaTime;
  ProcessChestDrops();
  if(Boss){return;}
  if(BossDefeated&&!farming){CheckExit();return;}
  if(BossDefeated)CheckExit();
  if(Choosing)return;
  if(waiting){if(Time.time>=nextWave)BeginWave();return;}
  enemies.RemoveAll(e=>!e||e.health<=0);
  if(issued<waveSize){if(Time.time>=nextPack&&enemies.Count<28)SpawnPack();return;}
  if(enemies.Count>0)return;
  if(Wave==BossWave&&!bossStarted){TrySpawnBoss();return;}
  if(Wave%ChestWaveInterval==0)DropChest();
  waiting=true;nextWave=Time.time+8;session.player.RestoreHealth(15);
 }
 void InitializeChests(){
  chestStart=session.player.transform.position;
  foreach(var chest in UnityEngine.Object.FindObjectsByType<UpgradeChest>())if(chest.gameObject.scene==gameObject.scene&&!chest.opened)chests.Add(chest);
  pendingChests=Mathf.Max(0,InitialChestCount-chests.Count);ProcessChestDrops();
 }
 void DropChest(){pendingChests=1;nextChestAttempt=0;ProcessChestDrops();}
 void ProcessChestDrops(){
  if(pendingChests<=0||Time.time<nextChestAttempt)return;
  chests.RemoveAll(chest=>!chest||chest.opened);
  if(chests.Count>=MaxUnopenedChests)return;
  nextChestAttempt=Time.time+2;
  // Keep unsuccessful rewards queued: an airborne player or a cramped roof must not lose a chest.
  if(TrySpawnChest(out var spawned)){chests.Add(spawned);pendingChests--;}
 }
 bool TrySpawnChest(out UpgradeChest rewardChest){
  rewardChest=null;var player=session.player.transform.position;
  for(int i=0;i<64;i++){
   var anchor=i<40?player:chestStart;
   float angle=(i%16)*Mathf.PI/8+UnityEngine.Random.Range(-.1f,.1f);float distance=5+(i%4)*4;
   var candidate=anchor+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*distance;
   if(!FindFloor(candidate,1.7f,.8f,out var floor)||!ConnectedToPlayer(floor))continue;
   if(new Vector2(floor.x-player.x,floor.z-player.z).sqrMagnitude<16)continue;
   bool clear=true;foreach(var chest in chests)if(chest&&Vector3.Distance(chest.transform.position,floor)<3.5f){clear=false;break;}
   if(!clear||butcher&&Vector3.Distance(butcher.transform.position,floor)<3||pimp&&Vector3.Distance(pimp.transform.position,floor)<3)continue;
   const int mask=~((1<<8)|(1<<9)|(1<<11));
   if(Physics.CheckBox(floor+Vector3.up*.9f,new Vector3(.82f,.85f,.82f),Quaternion.identity,mask,QueryTriggerInteraction.Ignore))continue;
   var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.name="Skrzynia / etap "+Stage+" / fala "+Wave;box.transform.SetParent(transform);box.transform.position=floor+Vector3.up*.7f;box.transform.localScale=Vector3.one*1.4f;
   rewardChest=box.AddComponent<UpgradeChest>();box.AddComponent<UpgradeChestVisual>();ChestSpawnEffect.Play(rewardChest);return true;
  }
  return false;
 }
 void BeginWave(){
  Wave++;issued=0;waveSize=10+Wave*4+Mathf.Min(30,(Stage-1)*4);waiting=false;nextPack=Time.time;
  if(Wave%2==0)RefreshMerchants(Wave);else if(pimp)pimp.RefreshOffers();
  if(Wave>=2)CreateControlPoints();
 }
 void SpawnPack(){
  int amount=Mathf.Min(4+Wave,Mathf.Min(waveSize-issued,28-enemies.Count));
  for(int i=0;i<amount;i++){
   int ordinal=issued+1;bool bomber=Wave>=3&&ordinal%11==0;
   bool elite=Wave>=2&&ordinal%9==0&&!bomber;
   bool ranged=!bomber&&(ordinal%5==0||elite&&Wave>=4);
   var source=ranged?session.shootingPrefab:session.meleePrefab;
   if(!source)break;
   var capsule=source.GetComponent<CapsuleCollider>();var agent=source.GetComponent<NavMeshAgent>();
   float scale=source.transform.lossyScale.y*(elite?EliteAreaAttack.SizeMultiplier(ranged):1);
   float height=capsule.height*scale;float radius=capsule.radius*scale;
   if(!FindCombatSpawn(height,radius,out var floor))break;
   float offset=agent.baseOffset*scale;
   var enemy=Instantiate(source,floor+Vector3.up*offset,Quaternion.identity,transform).GetComponent<Enemy>();
   enemy.name=bomber?"Bombiarz":elite?(ranged?"Moździerznik":"Tłuczek"):ranged?"Strzelec":"Patrol";
   int difficulty=Wave+(Stage-1)*6+Mathf.FloorToInt(RunSeconds/100);
   enemy.ConfigureHorde(difficulty,elite);enemy.ScaleStageDamage(1+.08f*(Stage-1)+Mathf.Min(1,RunSeconds/1200));
   if(bomber)enemy.gameObject.AddComponent<ExplosiveEnemy>().Configure(enemy);
   enemy.gameObject.SetActive(true);enemies.Add(enemy);issued++;
  }
  nextPack=Time.time+Mathf.Max(1.2f,3-.12f*Wave);
 }
 bool FindCombatSpawn(float height,float radius,out Vector3 floor){
  var player=session.player.transform.position;
  for(int i=0;i<36;i++){
   var direction=UnityEngine.Random.insideUnitCircle.normalized;
   var candidate=player+new Vector3(direction.x,0,direction.y)*UnityEngine.Random.Range(15f,36f);
   if(FindFloor(candidate,height,radius,out floor)&&Vector3.Distance(floor,player)>12&&ConnectedToPlayer(floor))return true;
  }
  floor=default;return false;
 }
 public static bool FindFloor(Vector3 candidate,float height,float radius,out Vector3 floor){
  const int mask=~((1<<8)|(1<<9)|(1<<11));
  floor=default;
  if(!NavMesh.SamplePosition(candidate,out var nav,5,NavMesh.AllAreas))return false;
  if(!Physics.Raycast(nav.position+Vector3.up*.5f,Vector3.down,out var hit,1.2f,mask,QueryTriggerInteraction.Ignore)||hit.normal.y<.75f||Mathf.Abs(hit.point.y-nav.position.y)>.35f)return false;
  floor=hit.point;
  return !Physics.CheckCapsule(floor+Vector3.up*(radius+.08f),floor+Vector3.up*Mathf.Max(radius+.08f,height-radius+.08f),radius+.04f,mask,QueryTriggerInteraction.Ignore);
 }
 void CreateControlPoints(){
  for(int i=points.Count-1;i>=0;i--){if(points[i])Destroy(points[i].gameObject);}points.Clear();
  int count=Wave>=4?2:1;
  for(int i=0;i<count;i++)for(int attempt=0;attempt<30;attempt++){
   var offset=UnityEngine.Random.insideUnitCircle.normalized*UnityEngine.Random.Range(9f,24f);
   if(!FindFloor(session.player.transform.position+new Vector3(offset.x,0,offset.y),2,.8f,out var floor))continue;
   bool separated=true;foreach(var point in points)if(point&&Vector3.Distance(point.transform.position,floor)<ControlPoint.CaptureRadius*2+2)separated=false;
   if(!separated||!ConnectedToPlayer(floor))continue;
   var created=ControlPoint.Spawn(floor,transform,Wave,RunSeconds,(ControlPointKind)UnityEngine.Random.Range(0,4));
   if(created)points.Add(created);break;
  }
 }
 void TrySpawnBoss(){
  if(Time.time<spawnRetryAt)return;spawnRetryAt=Time.time+1;
  if(!FindCombatSpawn(3.4f,.7f,out var ground))return;
  bossStarted=true;Boss=MrPiggyBoss.Spawn(ground,Stage+Mathf.FloorToInt(RunSeconds/180),transform,OnBossDefeated);
 }
 void OnBossDefeated(){
  if(!session||!session.player||session.player.health<=0)return;
  BossDefeated=true;exitPosition=Boss?Boss.transform.position:session.player.transform.position;
  if(Physics.Raycast(exitPosition+Vector3.up,Vector3.down,out var hit,8,1,QueryTriggerInteraction.Ignore))exitPosition=hit.point;
  var marker=new GameObject("Przejscie do kolejnego etapu");marker.transform.SetParent(transform);marker.transform.position=exitPosition;
  var ring=marker.AddComponent<LineRenderer>();ring.sharedMaterial=new Material(Shader.Find("Sprites/Default"));ring.positionCount=48;ring.loop=true;ring.useWorldSpace=false;ring.widthMultiplier=.13f;ring.startColor=ring.endColor=new Color(.25f,1,.8f);
  for(int i=0;i<48;i++){float a=i*Mathf.PI/24;ring.SetPosition(i,new Vector3(Mathf.Cos(a)*2.5f,.1f,Mathf.Sin(a)*2.5f));}
  OpenChoice();
 }
 void CheckExit(){if(Vector3.Distance(session.player.transform.position,exitPosition)<4&&Input.GetKeyDown(KeyCode.F)&&Time.frameCount!=session.modalClosedFrame)OpenChoice();}
 public void OpenChoice(){
  if(!BossDefeated||!session||session.paused||session.player.health<=0)return;
  Choosing=true;session.upgradeOpen=true;session.SetPause(true);
 }
 public void ContinueFarming(){
  if(!Choosing)return;if(!farming){farming=true;waiting=true;nextWave=Time.time+8;}CloseChoice();
 }
 void CloseChoice(){Choosing=false;session.upgradeOpen=false;session.modalClosedFrame=Time.frameCount;session.SetPause(false);}
 public void NextStage(){
  if(!Choosing||!BossDefeated)return;
  CaptureCarry();Choosing=false;session.upgradeOpen=false;session.SetPause(false);
  string next=gameObject.scene.name==PostSovietDistrict.SceneName?ProgressionArenaBootstrap.SceneName:PostSovietDistrict.SceneName;
  SceneManager.LoadScene(next);
 }
 void CaptureCarry(){
  var player=session.player;var state=player.GetComponent<PlayerProgression>().State;
  carry=new Carry{stage=Stage+1,elapsed=RunSeconds,level=state.Level,xp=state.Experience,points=state.Points,kills=state.Kills,health=player.health,pierogi=player.pierogi,schabowy=player.hasSchabowy,chrupiaca=player.hasChrupiaca,mielony=player.hasMielony,losos=player.hasLosos,canFly=player.canFly,fuel=player.fuel,equipped=player.weapon};
  carry.buffs=player.GetComponent<PlayerStageBuffs>()?.Capture();
  var upgrades=player.GetComponent<PlayerUpgrades>();foreach(var item in upgrades.Acquired){carry.upgrades.Add(item.id);carry.counts.Add(upgrades.Count(item));}
 }
 void RestoreCarry(){
  if(carry==null)return;var snapshot=carry;carry=null;Stage=snapshot.stage;RunSeconds=snapshot.elapsed;
  var player=session.player;player.GetComponent<PlayerProgression>().State.Restore(snapshot.level,snapshot.xp,snapshot.points,snapshot.kills);
  var upgrades=player.GetComponent<PlayerUpgrades>();var catalog=Resources.LoadAll<UpgradeDefinition>("Upgrades");
  for(int i=0;i<snapshot.upgrades.Count;i++)foreach(var item in catalog)if(item.id==snapshot.upgrades[i])for(int n=0;n<snapshot.counts[i];n++)upgrades.Grant(item);
  var buffs=player.GetComponent<PlayerStageBuffs>();if(!buffs)buffs=player.gameObject.AddComponent<PlayerStageBuffs>();buffs.Restore(snapshot.buffs);
  player.health=Mathf.Min(player.MaxHealth,snapshot.health+30);player.pierogi=snapshot.pierogi;player.hasSchabowy=snapshot.schabowy;player.hasChrupiaca=snapshot.chrupiaca;player.hasMielony=snapshot.mielony;player.hasLosos=snapshot.losos;player.canFly=snapshot.canFly;player.fuel=snapshot.fuel;player.Equip(snapshot.equipped);
 }
 void OnDestroy(){if(Active==this)Active=null;}
 void OnGUI(){
  if(!ready||!session||!session.player||session.player.health<=0)return;
  if(text==null){text=new GUIStyle(GUI.skin.label){font=Resources.Load<Font>("UI/PixelAE-Bold"),fontSize=16,wordWrap=true};title=new GUIStyle(text){fontSize=24,alignment=TextAnchor.MiddleCenter};button=new GUIStyle(GUI.skin.button){fontSize=17,wordWrap=true};}
  var previous=GUI.matrix;GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1280f,Screen.height/720f,1));
  if(Choosing){
   var old=GUI.color;GUI.color=new Color(.025f,.03f,.045f,.97f);GUI.DrawTexture(new Rect(280,190,720,340),Texture2D.whiteTexture);GUI.color=old;
   GUI.Label(new Rect(310,215,660,50),"MR. PIGGY POKONANY",title);
   GUI.Label(new Rect(320,270,640,66),"Etap "+Stage+" oczyszczony. Ekwipunek, ulepszenia i zebrane punkty przechodzą z tobą. Punkty na ziemi zostają na tej mapie.",text);
   if(GUI.Button(new Rect(320,355,300,100),"FARMIĘ DALEJ\nKolejne fale będą trudniejsze",button))ContinueFarming();
   if(GUI.Button(new Rect(650,355,300,100),"NASTĘPNY ETAP\nEtap "+(Stage+1)+" / +30 HP",button))NextStage();
   GUI.Label(new Rect(320,475,640,40),"Do decyzji możesz wrócić przy zielonym kręgu po bossie [F].",text);
  }else if(!session.paused){
   string state=Boss?"Boss: Mr. Piggy":BossDefeated&&!farming?"Etap oczyszczony / zielony krąg: F":waiting?"Następna fala za "+Mathf.CeilToInt(Mathf.Max(0,nextWave-Time.time))+" s":"Fala "+Wave+" / Wrogowie: "+LivingCount;
   GUI.Label(new Rect(22,92,440,70),"ETAP "+Stage+" / "+Mathf.FloorToInt(RunSeconds/60)+":"+Mathf.FloorToInt(RunSeconds%60).ToString("00")+"\n"+state+"\nHandlarze migrują co 2 fale / punkty od fali 2",text);
   if(BossDefeated&&Vector3.Distance(session.player.transform.position,exitPosition)<4)GUI.Label(new Rect(430,530,500,45),"[F] Farma / przejście do następnego etapu",text);
  }
  GUI.matrix=previous;
 }
}
}
