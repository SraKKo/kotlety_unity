using System;
using UnityEngine;
using UnityEngine.AI;
namespace RetyKotlety {
public class MrPiggyBoss : MonoBehaviour {
 public Enemy Body {get;private set;}
 public float MaxHealth {get;private set;}
 public bool Enraged=>Body&&Body.health<=MaxHealth*.5f;
 NavMeshAgent agent;GameObject visual;float nextAttack,standUntil;int attack;Action defeated;
 public static MrPiggyBoss Spawn(Vector3 floor,int difficulty,Transform parent,Action onDefeated){
  var go=new GameObject("MR. PIGGY");go.SetActive(false);go.transform.SetParent(parent,false);go.transform.position=floor;go.layer=9;
  var nav=go.AddComponent<NavMeshAgent>();nav.radius=.7f;nav.height=3.4f;nav.baseOffset=0;nav.speed=3.8f;nav.angularSpeed=260;nav.stoppingDistance=3.2f;
  var capsule=go.AddComponent<CapsuleCollider>();capsule.height=3.4f;capsule.radius=.7f;capsule.center=Vector3.up*1.7f;
  var enemy=go.AddComponent<Enemy>();enemy.ConfigureHorde(difficulty+5,false);enemy.enabled=false;
  var boss=go.AddComponent<MrPiggyBoss>();boss.Body=enemy;boss.agent=nav;boss.MaxHealth=1100+220*Mathf.Max(0,difficulty-1);enemy.health=boss.MaxHealth;
  boss.defeated=onDefeated;enemy.Died+=boss.OnDefeated;boss.visual=StageCharacterVisual.Create("MrPiggy",go.transform,3.4f);
  foreach(var child in go.GetComponentsInChildren<Transform>(true))child.gameObject.layer=9;
  boss.nextAttack=Time.time+3;go.SetActive(true);return boss;
 }
 void Update(){
  var session=GameSession.Instance;if(!Body||Body.health<=0||!session||session.paused||!session.player||!agent.isOnNavMesh||Body.IsAirborne)return;
  var player=session.player;bool standing=Time.time<standUntil;
  agent.speed=Enraged?5.8f:3.8f;agent.isStopped=standing;
  if(!standing){agent.SetDestination(player.transform.position);StageCharacterVisual.Animate(visual,"walk");}
  if(Time.time<nextAttack)return;
  ++attack;standUntil=Time.time+1.5f;nextAttack=Time.time+(Enraged?3.7f:5.2f);StageCharacterVisual.Animate(visual,attack%2==1?"slam":"attack");
  if(attack%2==1){StageBlast.Spawn(transform.position,Enraged?8:6,Enraged?36:28,1.25f,new Color(1,.2f,.12f));}
  else{
   var target=player.transform.position;
   for(int i=0;i<(Enraged?5:3);i++){
    float angle=i*Mathf.PI*2/(Enraged?5:3);var offset=i==0?Vector3.zero:new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*4;
    StageBlast.Spawn(target+offset,3.2f,22,1.3f+i*.2f,new Color(.95f,.25f,.6f));
   }
  }
 }
 void OnDefeated(Enemy enemy){defeated?.Invoke();}
 void OnGUI(){
  var session=GameSession.Instance;if(!Body||Body.health<=0||!session||session.paused)return;
  float width=Mathf.Min(640,Screen.width*.55f);var rect=new Rect((Screen.width-width)/2,22,width,28);
  var old=GUI.color;GUI.color=new Color(.09f,.02f,.025f,.95f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
  GUI.color=Enraged?new Color(1,.15f,.35f):new Color(.85f,.22f,.1f);GUI.DrawTexture(new Rect(rect.x+3,rect.y+3,(width-6)*Mathf.Clamp01(Body.health/MaxHealth),22),Texture2D.whiteTexture);GUI.color=old;
  GUI.Label(new Rect(rect.x,rect.y+31,width,24),"MR. PIGGY"+(Enraged?" / FURIA":"")+"  "+Mathf.CeilToInt(Body.health)+" / "+MaxHealth,new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=17,fontStyle=FontStyle.Bold});
 }
}
}
