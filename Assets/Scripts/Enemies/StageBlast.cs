using UnityEngine;
namespace RetyKotlety {
// Telegraph and damage share one centre and radius; walls and height can protect the player.
public class StageBlast : MonoBehaviour {
 const int TerrainMask=~((1<<8)|(1<<9)|(1<<11));
 static Material material;
 LineRenderer ring; float radius,damage,releaseAt; Color tint;
 public static StageBlast Spawn(Vector3 target,float radius,float damage,float delay,Color tint){
  if(!Physics.Raycast(target+Vector3.up*.5f,Vector3.down,out var floor,12,TerrainMask,QueryTriggerInteraction.Ignore))return null;
  var go=new GameObject("Ostrzezenie wybuchu");go.transform.position=floor.point+floor.normal*.06f;
  var blast=go.AddComponent<StageBlast>();blast.radius=radius;blast.damage=damage;blast.releaseAt=Time.time+delay;blast.tint=tint;
  blast.ring=go.AddComponent<LineRenderer>();if(!material)material=new Material(Shader.Find("Sprites/Default"));
  var ring=blast.ring;ring.sharedMaterial=material;ring.useWorldSpace=true;ring.loop=true;ring.positionCount=64;ring.startColor=ring.endColor=tint;
  var rotation=Quaternion.FromToRotation(Vector3.up,floor.normal);
  for(int i=0;i<64;i++){float angle=i*Mathf.PI/32;ring.SetPosition(i,go.transform.position+rotation*new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius);}
  return blast;
 }
 public static bool HitsPlayer(Vector3 centre,float radius,PlayerController player){
  if(!player)return false;var bounds=player.GetComponent<CharacterController>().bounds;
  var offset=bounds.center-centre;
  return offset.x*offset.x+offset.z*offset.z<=radius*radius&&Mathf.Abs(bounds.min.y-centre.y)<1.5f&&!Physics.Linecast(centre+Vector3.up*.35f,bounds.center,TerrainMask,QueryTriggerInteraction.Ignore);
 }
 void Update(){
  var session=GameSession.Instance;if(!session){Destroy(gameObject);return;}if(session.paused)return;
  ring.widthMultiplier=.09f+.12f*Mathf.PingPong(Time.time*5,1);
  if(Time.time<releaseAt)return;
  if(HitsPlayer(transform.position,radius,session.player))session.player.Damage(damage);
  var particles=Effect.Emit(transform.position,Vector3.up,ImpactEffect.Death);var main=particles.main;main.startColor=tint;main.startSize=new ParticleSystem.MinMaxCurve(.2f,.6f);main.startSpeed=new ParticleSystem.MinMaxCurve(2,6);
  for(int i=0;i<8;i++)Effect.Emit(ring.GetPosition(i*8),Vector3.up,ImpactEffect.Bounce);
  Destroy(gameObject);
 }
}
}
