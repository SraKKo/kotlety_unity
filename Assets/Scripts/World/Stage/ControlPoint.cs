using UnityEngine;
namespace RetyKotlety {
public sealed class ControlPoint : MonoBehaviour {
 public ControlPointKind Kind {get;private set;}
 public bool Captured {get;private set;}
 public float CaptureProgress {get;private set;}
 public const float CaptureRadius=7f,CaptureSeconds=5;
 public float ElapsedRunSeconds=>spawnElapsed+Mathf.Max(0,Time.time-born);
 float spawnElapsed,born,completedAt;
 LineRenderer ring;ParticleSystem particles;TextMesh marker;Transform beaconModel;
 Material ringMaterial,particleMaterial;GUIStyle label;
 public static ControlPoint Spawn(Vector3 ground,Transform parent,int wave,float elapsedSeconds,ControlPointKind kind) {
  if(wave<2)return null;
  var go=new GameObject("Punkt kontrolny / "+PlayerStageBuffs.Title(kind));go.transform.SetParent(parent);go.transform.position=ground+Vector3.up*.08f;
  var point=go.AddComponent<ControlPoint>();point.Kind=kind;point.spawnElapsed=Mathf.Max(0,elapsedSeconds);point.born=Time.time;point.CreateVisual();return point;
 }
 void CreateVisual(){
  var color=PlayerStageBuffs.Tint(Kind);
  var model=StageCharacterVisual.Create("Trashy",transform,1.65f,color);
  if(model){beaconModel=model.transform;AnimateModel();}
  var shader=Shader.Find("Sprites/Default");if(!shader)shader=Shader.Find("Unlit/Color");
  ringMaterial=new Material(shader){name="Kolor punktu",color=color};
  ring=gameObject.AddComponent<LineRenderer>();ring.sharedMaterial=ringMaterial;ring.useWorldSpace=false;ring.loop=true;ring.widthMultiplier=.09f;ring.positionCount=72;ring.startColor=ring.endColor=color;
  for(int i=0;i<ring.positionCount;i++){float angle=i*Mathf.PI*2/ring.positionCount;ring.SetPosition(i,new Vector3(Mathf.Cos(angle)*CaptureRadius,.02f,Mathf.Sin(angle)*CaptureRadius));}
  var fx=new GameObject("Iskry punktu");fx.transform.SetParent(transform,false);particles=fx.AddComponent<ParticleSystem>();
  var main=particles.main;main.startLifetime=1.6f;main.startSpeed=.7f;main.startSize=.07f;main.startColor=color;main.maxParticles=100;main.simulationSpace=ParticleSystemSimulationSpace.World;
  var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.7f;shape.angle=8;
  fx.transform.localRotation=Quaternion.Euler(-90,0,0);
  particleMaterial=new Material(shader){name="Iskry punktu",color=color};particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=particleMaterial;
  var title=new GameObject("Oznaczenie");title.transform.SetParent(transform,false);title.transform.localPosition=Vector3.up*2.25f;marker=title.AddComponent<TextMesh>();marker.text=PlayerStageBuffs.Title(Kind);marker.anchor=TextAnchor.MiddleCenter;marker.alignment=TextAlignment.Center;marker.characterSize=.07f;marker.fontSize=48;marker.color=color;
  var font=Resources.Load<Font>("UI/PixelAE-Bold");if(font){marker.font=font;marker.GetComponent<Renderer>().sharedMaterial=font.material;}
 }
 void AnimateModel(){
  if(!beaconModel)return;
  float elapsed=Mathf.Max(0,Time.time-born);
  beaconModel.localPosition=Vector3.up*(.35f+Mathf.Sin(elapsed*1.8f)*.06f);
  beaconModel.localRotation=Quaternion.Euler(0,elapsed*18f,0);
 }
 void Update(){
  var game=GameSession.Instance;if(!game||game.paused||game.won||!game.player||game.player.health<=0)return;
  AnimateModel();
  if(Captured){if(Time.time-completedAt>2)Destroy(gameObject);return;}
  AdvanceCapture(game.player,Time.deltaTime);
  float intensity=1+Mathf.Min(2,ElapsedRunSeconds/600);
  var emission=particles.emission;emission.rateOverTime=10*intensity;
  float pulse=.75f+Mathf.Sin(Time.time*3)*.2f;ring.widthMultiplier=.07f+CaptureProgress*.12f+intensity*.015f;
  var color=PlayerStageBuffs.Tint(Kind);ring.startColor=ring.endColor=color*pulse;
 }
 // The director owns spawn placement; this component owns the single capture and its reward.
 public bool AdvanceCapture(PlayerController player,float deltaTime){
  if(Captured||!player||player.health<=0||deltaTime<=0)return false;
  // Crossing a roof above the beacon must not capture the point on the street.
  var offset=player.transform.position-transform.position;
  bool inside=new Vector2(offset.x,offset.z).sqrMagnitude<=CaptureRadius*CaptureRadius&&offset.y>=-.5f&&offset.y<=2.6f;
  CaptureProgress=Mathf.Clamp01(CaptureProgress+(inside?1f:-.5f)*deltaTime/CaptureSeconds);
  if(CaptureProgress<1)return false;
  var buffs=player.GetComponent<PlayerStageBuffs>();if(!buffs)buffs=player.gameObject.AddComponent<PlayerStageBuffs>();
  buffs.Grant(Kind,PlayerStageBuffs.DurationForTime(ElapsedRunSeconds),PlayerStageBuffs.StrengthForTime(Kind,ElapsedRunSeconds));
  Captured=true;completedAt=Time.time;marker.text="PRZEJETO / "+PlayerStageBuffs.Title(Kind);particles.Stop();return true;
 }
 void LateUpdate(){var game=GameSession.Instance;if(marker&&game&&game.player&&game.player.view)marker.transform.rotation=Quaternion.LookRotation(marker.transform.position-game.player.view.transform.position);}
 void OnGUI(){
  var game=GameSession.Instance;if(!game||game.paused||Captured||CaptureProgress<=0||!game.player)return;
  float displayRadius=CaptureRadius+2f;
  if((game.player.transform.position-transform.position).sqrMagnitude>displayRadius*displayRadius)return;
  if(label==null)label=new GUIStyle(GUI.skin.label){font=Resources.Load<Font>("UI/PixelAE-Bold"),fontSize=17,alignment=TextAnchor.MiddleCenter};
  var matrix=GUI.matrix;GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1280f,Screen.height/720f,1));var color=GUI.color;
  GUI.color=new Color(.03f,.03f,.04f,.9f);GUI.DrawTexture(new Rect(435,505,410,68),Texture2D.whiteTexture);
  GUI.color=PlayerStageBuffs.Tint(Kind);GUI.Label(new Rect(440,508,400,30),"PRZEJMOWANIE / "+PlayerStageBuffs.Title(Kind),label);GUI.DrawTexture(new Rect(450,548,380*CaptureProgress,8),Texture2D.whiteTexture);
  GUI.color=color;GUI.matrix=matrix;
 }
 void OnDestroy(){if(ringMaterial)Destroy(ringMaterial);if(particleMaterial)Destroy(particleMaterial);}
}
}
