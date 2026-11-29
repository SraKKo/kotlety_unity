using UnityEngine;
using UnityEngine.SceneManagement;
namespace RetyKotlety {
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour {
 public Animation armAnimation;
 public Camera view; public Transform hand; public GameObject pan,schabowy,chrupiaca;
 public WeaponPresentation weapons; public HookHand hookHand; public SausageRope rope;
 PlayerUpgrades stats;
 PlayerStageBuffs stageBuffs;
 public float MaxHealth=>100+(stats?stats.BonusHealth:0);
 public void RestoreHealth(float amount){if(health>0 && amount>0)health=Mathf.Min(MaxHealth,health+amount);}
 public float health=100,fuel; public int pierogi; public bool canFly,hasSchabowy,hasChrupiaca,hasMielony,hasLosos;
 public FoodKind weapon=FoodKind.Pan; public string pickupHint="";
 [Header("Profil ruchu arenowego")]
 public MovementTuning movement;
 [Header("Slam - profil bazowy")]
 public SlamTuning slamTuning;
 public SlamStats SlamStats {get;private set;}
 bool slamConfigured;
 void ConfigureSlam(){if(slamConfigured)return;if(!slamTuning)slamTuning=Resources.Load<SlamTuning>("Combat/Slam");SlamStats=slamTuning?slamTuning.CreateStats():RetyKotlety.SlamStats.Default;slamConfigured=true;}
 [HideInInspector]
 public float speed=20,jumpForce=7.265f,gravity=9.8f;
 [HideInInspector] public float groundAcceleration=20,airAcceleration=5,groundFriction=15,airFriction=1;
 [HideInInspector] public float wallJumpOutwardSpeed=6,wallJumpTangentSpeed=8,wallJumpCooldown=.3f;
 public float standingHeight=1.7f,crouchingHeight=.9f;
 public Vector3 cameraRest=new Vector3(0,.73f,-.294f);
 public Vector3 velocity;
 [SerializeField,HideInInspector] bool slideEnemyFilterActive,enemyLayerWasExcluded;
 const int EnemyLayerMask=1<<9;
 CharacterController controller; Vector3 moveInput,wallNormal,groundNormal=Vector3.up,hookPoint;
 Quaternion cameraRotation; Enemy hookedEnemy; float pitch,hookCooldown,ropeLength;
 float shakeAge,shakeDuration,shakeStrength;
 float jetpackAvailableAt;
 float lastWallContact=float.NegativeInfinity; bool sliding,hooked,jumpQueued,slideHeld,flightHeld;
 ArenaMovementMotor motor;bool dashQueued,slidePressedQueued;float eyeHeight,roll,baseFov,landingKick;Vector3 previousPosition,currentPosition;
 public float DashStamina=>motor!=null?motor.stamina:3;
 public bool IsDashing=>motor!=null&&motor.Dashing;
 public bool IsSlamming=>motor!=null&&motor.Slamming;
 public int WallJumpsRemaining=>motor!=null?motor.WallJumpsRemaining:3;
 const int WorldMask=~((1<<8)|(1<<11));
 public bool IsFlying=>((stageBuffs&&stageBuffs.InfiniteJetpack)||(canFly&&fuel>0))&&flightHeld&&controller&&!controller.isGrounded&&Time.time>=jetpackAvailableAt&&!IsDashing&&!IsSlamming&&GameSession.Instance&&!GameSession.Instance.paused;
 public bool Blocking=>weapon==FoodKind.Pan && weapons && weapons.Blocking;
 void Awake(){
  ConfigureSlam();
  if(!TryGetComponent(out stats))stats=gameObject.AddComponent<PlayerUpgrades>();
  if(!TryGetComponent(out stageBuffs))stageBuffs=gameObject.AddComponent<PlayerStageBuffs>();
  if(!GetComponent<PlayerProgression>())gameObject.AddComponent<PlayerProgression>();
  if(!GetComponent<MovementUpgradeEffects>())gameObject.AddComponent<MovementUpgradeEffects>();
  controller=GetComponent<CharacterController>();if(!movement)movement=Resources.Load<MovementTuning>("Movement/ArenaMovement");if(!movement)movement=ScriptableObject.CreateInstance<MovementTuning>();motor=new ArenaMovementMotor(movement);
 }
 void OnEnable(){
  ConfigureSlam();
  if(!stats)stats=GetComponent<PlayerUpgrades>();
  if(!stageBuffs)stageBuffs=GetComponent<PlayerStageBuffs>();
  // Script reloads in the open editor can recreate non-serialized motor state.
  if(!controller)controller=GetComponent<CharacterController>();
  SetSlideEnemyCollision(false);
  if(!movement)movement=Resources.Load<MovementTuning>("Movement/ArenaMovement");
  if(!movement)movement=ScriptableObject.CreateInstance<MovementTuning>();
  if(motor==null){motor=new ArenaMovementMotor(movement);motor.velocity=velocity;}
  previousPosition=currentPosition=transform.position;
  if(view&&baseFov<=0){baseFov=view.fieldOfView;eyeHeight=cameraRest.y;cameraRotation=Quaternion.Euler(0,view.transform.localEulerAngles.y,0);}
 }
 void ConfigureBody(){
  standingHeight=movement.bodyHeight;
  crouchingHeight=movement.crouchHeight;
  controller.radius=movement.bodyRadius;
  TryHeight(standingHeight);
  cameraRest.y=movement.eyeHeight-standingHeight*.5f;
  view.transform.localPosition=cameraRest;
 }
 void Start(){ConfigureBody();speed=movement.runSpeed;jumpForce=movement.jumpSpeed;gravity=movement.gravity;groundAcceleration=movement.groundAcceleration;airAcceleration=movement.airAcceleration;groundFriction=movement.groundBraking;airFriction=movement.airFriction;wallJumpOutwardSpeed=movement.wallOutwardSpeed;wallJumpTangentSpeed=movement.wallTangentSpeed;wallJumpCooldown=movement.wallCooldown;eyeHeight=cameraRest.y;baseFov=view.fieldOfView;previousPosition=currentPosition=transform.position;cameraRotation=Quaternion.Euler(0,view.transform.localEulerAngles.y,0);var game=GameSession.Instance;if(game)game.player=this;Equip(FoodKind.Pan);}
 void Update(){
  var game=GameSession.Instance;if(!game||game.paused){jumpQueued=dashQueued=slidePressedQueued=flightHeld=false;motor?.ClearJumpBuffer();return;}
  if(stats && stats.RegenPerSecond>0)RestoreHealth(stats.RegenPerSecond*Time.deltaTime);
  transform.Rotate(0,Input.GetAxisRaw("Mouse X")*game.sensitivity*10,0);
  pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*game.sensitivity*10,-89,89);
  moveInput=Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),1);
  roll=Mathf.LerpAngle(roll,-moveInput.x*2,1-Mathf.Exp(-movement.cameraResponse*Time.deltaTime));
  view.transform.localRotation=cameraRotation*Quaternion.Euler(pitch,0,roll);
  if(Input.GetKeyDown(KeyCode.Space))jumpQueued=true;
  if(Input.GetKeyDown(movement.dashKey))dashQueued=true;
  slideHeld=Input.GetKey(movement.slideKey)||Input.GetKey(KeyCode.RightControl)||Input.GetKey(movement.alternateSlideKey);
  if(Input.GetKeyDown(movement.slideKey)||Input.GetKeyDown(KeyCode.RightControl)||Input.GetKeyDown(movement.alternateSlideKey))slidePressedQueued=true;
  flightHeld=Input.GetKey(KeyCode.Space);
  if(Input.GetKeyDown(KeyCode.V))Equip(FoodKind.Pan);
  if(Input.GetKeyDown(KeyCode.Alpha1)&&hasSchabowy)Equip(FoodKind.Schabowy);
  if(Input.GetKeyDown(KeyCode.Alpha2)&&hasChrupiaca)Equip(FoodKind.Chrupiaca);
  if(Input.GetKeyDown(KeyCode.Alpha3)&&hasMielony)Equip(FoodKind.Mielony);
  if(Input.GetKeyDown(KeyCode.Alpha4)&&hasLosos)Equip(FoodKind.Losos);
  if(Input.mouseScrollDelta.y!=0)CycleWeapon(Input.mouseScrollDelta.y>0?1:-1);
  Interact();if(game.paused)return;if(Input.GetKeyDown(KeyCode.E))Heal();
  if(Input.GetKeyDown(KeyCode.Q)){
   if(hooked||hookedEnemy||(hookHand&&hookHand.IsBusy))ReleaseHook();
   else if(hookCooldown<=0&&hookHand){
    bool hit=Physics.Raycast(view.transform.position,view.transform.forward,out var target,80,WorldMask,QueryTriggerInteraction.Ignore);
    hookHand.Begin(hit?(System.Action)(()=>AttachHook(target)):null,hit);
    game.Sound(game.hookSound,transform.position);
   }
  }
  if(hookedEnemy)hookPoint=hookedEnemy.transform.position+Vector3.up;
  if(hooked||hookedEnemy){if(rope)rope.Show(hookPoint);if(hookHand)hookHand.Aim(hookPoint);}
  else if(rope)rope.Hide();
  if(weapons){weapons.SetBlock(weapon==FoodKind.Pan&&Input.GetMouseButton(1));if((weapon==FoodKind.Chrupiaca?Input.GetMouseButton(0):Input.GetMouseButtonDown(0)))weapons.Attack(AttackImpact);}
 }
 void FixedUpdate(){
  var game=GameSession.Instance;if(!game||game.paused)return;
  float dt=Time.fixedDeltaTime;hookCooldown=Mathf.Max(0,hookCooldown-dt);
  previousPosition=transform.position;
  bool freshWall=Time.fixedTime-lastWallContact<=.08f;
  if(!freshWall&&(jumpQueued||motor.HasBufferedJump)){ProbeWall();freshWall=Time.fixedTime-lastWallContact<=.08f;}
  bool jump=jumpQueued;
  if(jump&&(hooked||hookedEnemy)){ReleaseHook();velocity.y=Mathf.Max(velocity.y,movement.jumpSpeed*.5f);jump=false;}
  motor.velocity=velocity;
  motor.MoveSpeedMultiplier=stageBuffs?stageBuffs.MoveSpeedMultiplier:1;
  motor.JumpMultiplier=stageBuffs?stageBuffs.JumpMultiplier:1;
  var input=new ArenaMoveInput{wish=transform.TransformDirection(moveInput),forward=transform.forward,jump=jump,dash=dashQueued,slidePressed=slidePressedQueued,slideHeld=slideHeld};
  bool groundedBeforeMove=controller.isGrounded;
  motor.Step(input,new ArenaMoveContact{grounded=groundedBeforeMove,wall=freshWall,wallNormal=wallNormal,groundNormal=groundNormal,height=transform.position.y+controller.center.y-controller.height*.5f},dt);
  jumpQueued=dashQueued=slidePressedQueued=false;
  velocity=motor.velocity;sliding=motor.Sliding;
  SetSlideEnemyCollision(sliding);
  if(motor.DashStarted||motor.Slamming){if(hooked||hookedEnemy)ReleaseHook();}
  if(motor.Jumped){jetpackAvailableAt=Time.time+.18f;game.Sound(game.jumpSound,transform.position);lastWallContact=float.NegativeInfinity;}
  if(motor.SlamLanded){
   var point=transform.position+controller.center-Vector3.up*controller.height*.5f;
   var normal=groundNormal.normalized;
   var bonuses=CombatBonuses.FromOwner(gameObject);
   var impact=SlamStats.Resolve(motor.SlamFallDistance,bonuses.AreaMultiplier);
   SlamCombat.Strike(point,normal,impact,bonuses);
   Effect.Slam(point,normal,impact);
   shakeAge=0;shakeDuration=impact.ShakeDuration;shakeStrength=impact.ShakeAmplitude;
   landingKick=Mathf.Lerp(.07f,.16f,impact.Power);
  }
  TryHeight(sliding?crouchingHeight:standingHeight);
  if(IsFlying){velocity.y=Mathf.MoveTowards(velocity.y,6,48*dt);if(!stageBuffs||!stageBuffs.InfiniteJetpack)fuel=Mathf.Max(0,fuel-30*dt);}
  if(hooked){
   if(Input.GetKey(KeyCode.R))ropeLength=Mathf.Max(2,ropeLength-15*dt);
   var offset=transform.position-hookPoint;float distance=offset.magnitude;
   if(distance>ropeLength){var normal=offset/distance;float outward=Vector3.Dot(velocity,normal);if(outward>0)velocity-=normal*outward;velocity-=normal*Mathf.Min((distance-ropeLength)/dt,15);}
   velocity+=input.wish*10*dt;
  }
  if(hookedEnemy){hookedEnemy.Pull(transform.position,25*dt);if(Vector3.Distance(transform.position,hookPoint)<2)ReleaseHook();}
  motor.velocity=velocity;
  var flags=controller.Move(velocity*dt);
  if(sliding&&groundedBeforeMove&&!motor.Jumped&&velocity.y<=0)flags|=FollowSlideGround();
  velocity=motor.velocity;
  if((flags&CollisionFlags.Above)!=0&&velocity.y>0)velocity.y=0;
  if((flags&CollisionFlags.Below)!=0&&velocity.y<0)velocity.y=-2;
  GetComponent<MovementUpgradeEffects>().Step(sliding,controller.isGrounded,motor.DashStarted,transform.position+controller.center-Vector3.up*controller.height*.5f);
  currentPosition=transform.position;
  if(transform.position.y < -50)Damage(1000);
 }
 void LateUpdate(){
  if(!view||!GameSession.Instance||GameSession.Instance.paused)return;
  float dt=Time.deltaTime;float response=1-Mathf.Exp(-movement.cameraResponse*dt);
  bool low=controller.height<standingHeight-.1f;
  eyeHeight=Mathf.Lerp(eyeHeight,cameraRest.y*(low?.5f:1),response);landingKick=Mathf.Lerp(landingKick,0,response);
  var target=cameraRest;target.y=eyeHeight-landingKick;
  if((currentPosition-transform.position).sqrMagnitude>4)previousPosition=currentPosition=transform.position;
  if(movement.interpolateCamera){float alpha=Mathf.Clamp01((Time.time-Time.fixedTime)/Time.fixedDeltaTime);target+=transform.InverseTransformVector(Vector3.Lerp(previousPosition,currentPosition,alpha)-transform.position);}
  if(shakeAge<shakeDuration){
   float t=shakeAge/Mathf.Max(.001f,shakeDuration);float strength=shakeStrength*(1-t)*(1-t);
   target+=new Vector3(Mathf.Sin(shakeAge*137),Mathf.Sin(shakeAge*173+.7f),0)*strength;shakeAge+=dt;
  }
  view.transform.localPosition=target;
  float fast=Mathf.Clamp01((new Vector3(velocity.x,0,velocity.z).magnitude-movement.runSpeed)/Mathf.Max(1,movement.dashSpeed-movement.runSpeed));
  view.fieldOfView=Mathf.Lerp(view.fieldOfView,baseFov+movement.speedFov*fast,response);
 }
 void ProbeWall(){
  var directions=new[]{transform.forward,-transform.forward,transform.right,-transform.right};float nearest=.16f;
  foreach(var direction in directions)if(Physics.SphereCast(transform.position+controller.center,controller.radius*.9f,direction,out var hit,nearest,WorldMask&~(1<<9),QueryTriggerInteraction.Ignore)&&Mathf.Abs(hit.normal.y)<.2f){nearest=hit.distance;wallNormal=hit.normal;lastWallContact=Time.fixedTime;}
 }
 bool TryHeight(float height){
  if(Mathf.Abs(controller.height-height)<.001f)return true;
  float old=controller.height;Vector3 feet=transform.position+controller.center-Vector3.up*old*.5f;
  if(height>old){float r=controller.radius*.95f;if(Physics.CheckCapsule(feet+Vector3.up*(controller.radius+.03f),feet+Vector3.up*(height-controller.radius),r,WorldMask,QueryTriggerInteraction.Ignore))return false;}
  controller.height=height;controller.center=Vector3.zero;controller.Move(Vector3.up*(height-old)*.5f);return true;
 }
 CollisionFlags FollowSlideGround(){
  var feet=transform.position+controller.center-Vector3.up*controller.height*.5f;
  if(!Physics.Raycast(feet+Vector3.up*.2f,Vector3.down,out var hit,.65f,WorldMask&~(1<<9),QueryTriggerInteraction.Ignore)||hit.normal.y<Mathf.Cos(controller.slopeLimit*Mathf.Deg2Rad))return CollisionFlags.None;
  groundNormal=hit.normal;
  float drop=Mathf.Clamp(hit.distance-.2f+controller.skinWidth,0,.45f);
  return drop>0?controller.Move(Vector3.down*drop):CollisionFlags.None;
 }
 // A controller-local layer override keeps enemy contacts intact for every other actor.
 void SetSlideEnemyCollision(bool ignore){
  if(!controller)return;
  if(ignore){
   if(slideEnemyFilterActive)return;
   enemyLayerWasExcluded=(controller.excludeLayers.value&EnemyLayerMask)!=0;
   controller.excludeLayers=controller.excludeLayers.value|EnemyLayerMask;
   slideEnemyFilterActive=true;
  }else if(slideEnemyFilterActive){
   int mask=controller.excludeLayers.value;
   controller.excludeLayers=enemyLayerWasExcluded?mask|EnemyLayerMask:mask&~EnemyLayerMask;
   slideEnemyFilterActive=false;
  }
 }
 void OnControllerColliderHit(ControllerColliderHit hit){
  if(slideEnemyFilterActive&&hit.gameObject.layer==9)return;
  if(hit.normal.y>.5f)groundNormal=hit.normal;
  else if(Mathf.Abs(hit.normal.y)<.2f&&Vector3.Dot(hit.moveDirection,hit.normal)<-.001f){wallNormal=hit.normal;lastWallContact=Time.fixedTime;motor?.HitWall(hit.normal);}
 }
 void AttachHook(RaycastHit hit){if(!hit.collider){ReleaseHook();return;}hookPoint=hit.point;ropeLength=Vector3.Distance(transform.position,hookPoint);hookedEnemy=hit.collider.GetComponentInParent<Enemy>();hooked=!hookedEnemy;}
 public void ReleaseHook(){hooked=false;hookedEnemy=null;hookCooldown=1;if(rope)rope.Hide();if(hookHand)hookHand.Release();}
 static readonly FoodKind[] WeaponOrder={FoodKind.Pan,FoodKind.Schabowy,FoodKind.Chrupiaca,FoodKind.Mielony,FoodKind.Losos};
 void CycleWeapon(int step){int current=System.Array.IndexOf(WeaponOrder,weapon);for(int i=1;i<=WeaponOrder.Length;i++){var next=WeaponOrder[(current+step*i+WeaponOrder.Length*2)%WeaponOrder.Length];if(next==FoodKind.Pan||next==FoodKind.Schabowy&&hasSchabowy||next==FoodKind.Chrupiaca&&hasChrupiaca||next==FoodKind.Mielony&&hasMielony||next==FoodKind.Losos&&hasLosos){Equip(next);return;}}}
 public void Equip(FoodKind kind){weapon=kind;if(weapons)weapons.Equip(kind);else{if(pan)pan.SetActive(kind==FoodKind.Pan);if(schabowy)schabowy.SetActive(kind==FoodKind.Schabowy);if(chrupiaca)chrupiaca.SetActive(kind==FoodKind.Chrupiaca);}}
 public void Receive(FoodKind kind){switch(kind){case FoodKind.Pan:Equip(kind);break;case FoodKind.Schabowy:hasSchabowy=true;Equip(kind);break;case FoodKind.Mielony:hasMielony=true;Equip(kind);break;case FoodKind.Losos:hasLosos=true;Equip(kind);break;case FoodKind.Chrupiaca:hasChrupiaca=true;Equip(kind);break;case FoodKind.Pierog:pierogi++;break;case FoodKind.Jetpack:canFly=true;fuel=100;break;}}
 void Interact(){pickupHint="";if(Physics.Raycast(view.transform.position,view.transform.forward,out var hit,4,WorldMask,QueryTriggerInteraction.Collide)){var chest=hit.collider.GetComponentInParent<UpgradeChest>();if(chest){pickupHint=chest.CanOpen?"F — Otworz skrzynie":chest.opened?"Skrzynia otwarta":"Brak dostępnych nagród";if(chest.CanOpen&&Input.GetKeyDown(KeyCode.F))chest.Open(this);return;}var pickup=hit.collider.GetComponentInParent<Pickup>();if(pickup){pickupHint="F — "+pickup.kind;if(Input.GetKeyDown(KeyCode.F)){Receive(pickup.kind);Destroy(pickup.gameObject);}}}}
 public void Heal(){if(pierogi<=0||health>=MaxHealth)return;pierogi--;RestoreHealth(20);var g=GameSession.Instance;if(g)g.Sound(g.healSound,transform.position);}
 public void Damage(float amount){health=Mathf.Max(0,health-amount);if(health<=0)SceneManager.LoadScene(SceneManager.GetActiveScene().name);}
 System.Collections.IEnumerator pendingBurst;
 void OnDisable(){SetSlideEnemyCollision(false);if(pendingBurst!=null){StopCoroutine(pendingBurst);pendingBurst=null;}}
 void OnDestroy(){SetSlideEnemyCollision(false);}
 void AttackImpact(){
  var game=GameSession.Instance;if(!game||game.paused){jumpQueued=dashQueued=slidePressedQueued=flightHeld=false;motor?.ClearJumpBuffer();return;}
  if(weapon==FoodKind.Pan){
   var hits=Physics.OverlapSphere(view.transform.position+view.transform.forward*1.5f,1.5f,WorldMask,QueryTriggerInteraction.Ignore);
   var seen=new System.Collections.Generic.HashSet<Enemy>();var bonuses=CombatBonuses.FromOwner(gameObject);var panUpgrades=GetComponent<PlayerUpgrades>();
   foreach(var c in hits){
    var e=c.GetComponentInParent<Enemy>();if(!e||e.health<=0||!seen.Add(e)||Vector3.Dot(view.transform.forward,(e.transform.position-transform.position).normalized)<=0)continue;
    bool airborne=e.IsAirborne;
    if(panUpgrades&&panUpgrades.PanBowlingStacks>0)e.Bat(view.transform.forward,new PanBowlingStats(panUpgrades.PanBowlingStacks),bonuses);
    e.Damage(bonuses.Damage(100+5*velocity.magnitude,airborne),c.ClosestPoint(view.transform.position),-view.transform.forward,true);
   }
   return;
  }
  var upgrades=GetComponent<PlayerUpgrades>();int extra=upgrades?upgrades.ExtraProjectiles:0;int count=1+extra;
  if(((weapon==FoodKind.Schabowy||weapon==FoodKind.Losos)&&pendingBurst!=null)||(weapon==FoodKind.Losos&&LososBoomerang.InFlight))return;
  game.Sound(game.throwSound,transform.position);var origin=view.transform.position+view.transform.forward*.65f;
  if(weapon==FoodKind.Chrupiaca){
   var shots=Projectile.SpawnVolley(origin,view.transform.forward,view.transform.up,game.chrupiacaModel,gameObject,6,extra);
   if(upgrades)foreach(var shot in shots)upgrades.ConfigureChrupiaca(shot);return;
  }
  if(weapon==FoodKind.Mielony){
   for(int i=0;i<count;i++){
    var direction=ProjectileFan.Direction(view.transform.forward,view.transform.up,i,count,ProjectileFan.HalfSpread(count));
    var shot=MielonyProjectile.Spawn(origin,direction,gameObject);if(upgrades)upgrades.ConfigureMielony(shot);
   }
   return;
  }
  pendingBurst=FireBurst(weapon,count,upgrades);StartCoroutine(pendingBurst);
 }
 System.Collections.IEnumerator FireBurst(FoodKind kind,int count,PlayerUpgrades upgrades){
  for(int i=0;i<count;i++){
   if(i>0)yield return new WaitForSeconds(.09f/(upgrades?upgrades.AttackSpeedMultiplier:1));
   var game=GameSession.Instance;if(!game||!view)break;
   var direction=view.transform.forward;var origin=view.transform.position+direction*.65f;
   if(kind==FoodKind.Losos){var fish=LososBoomerang.Spawn(origin,direction,view.transform.right,gameObject,view.transform);if(upgrades)upgrades.ConfigureLosos(fish);}
   else{var shot=Projectile.Spawn(origin,direction,30,50,5,false,game.schabowyModel,gameObject);if(upgrades)upgrades.ConfigureSchabowy(shot);}
  }
  pendingBurst=null;
 }
}
}
