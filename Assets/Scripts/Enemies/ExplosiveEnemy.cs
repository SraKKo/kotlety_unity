using UnityEngine;
using UnityEngine.AI;
namespace RetyKotlety {
// A fuse begins in melee range, giving the player time to slide or dash away.
public class ExplosiveEnemy : MonoBehaviour {
 Enemy enemy;NavMeshAgent agent;GameObject visual;bool primed;float fuseAt;
 public void Configure(Enemy owner){
  enemy=owner;enemy.enabled=false;agent=GetComponent<NavMeshAgent>();agent.speed=4.8f;agent.stoppingDistance=2.4f;
  foreach(Transform child in transform)child.gameObject.SetActive(false);
  var capsule=GetComponent<CapsuleCollider>();
  var pivot=new GameObject("Model bombiarza");pivot.transform.SetParent(transform,false);pivot.transform.localPosition=Vector3.up*(capsule.center.y-capsule.height*.5f);
  visual=StageCharacterVisual.Create("Trashy",pivot.transform,capsule.height,new Color(1,.6f,.18f));
  StageCharacterVisual.Animate(visual,"walk");
 }
 void Update(){
  var session=GameSession.Instance;if(!enemy||enemy.health<=0||!session||session.paused||!session.player||enemy.IsAirborne)return;
  if(!agent.enabled||!agent.isOnNavMesh)return;
  if(primed){
   agent.isStopped=true;
   if(Time.time>=fuseAt){StageBlast.Spawn(transform.position,4,24,.15f,new Color(1,.4f,.12f));enemy.Damage(enemy.health);}
   return;
  }
  var player=session.player;
  if(Vector3.Distance(transform.position,player.transform.position)<3.6f&&!Physics.Linecast(transform.position+Vector3.up,player.view.transform.position,~((1<<8)|(1<<9)|(1<<11)),QueryTriggerInteraction.Ignore)){
   primed=true;fuseAt=Time.time+1.4f;StageCharacterVisual.Animate(visual,"attack");
   // The warning explodes at the same time as the fuse; the short death blast supplies the burst.
   StageBlast.Spawn(transform.position,4,0,1.4f,new Color(1,.4f,.12f));
  }else{agent.isStopped=false;agent.SetDestination(player.transform.position);if(agent.desiredVelocity.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(agent.desiredVelocity),Time.deltaTime*8);}
 }
}
}
