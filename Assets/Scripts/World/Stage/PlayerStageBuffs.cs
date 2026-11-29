using UnityEngine;
namespace RetyKotlety {
public enum ControlPointKind {AttackSpeed,Damage,Mobility,Economy}
// Temporary bonuses belong to the current player. Scaled game time freezes them in every modal.
public sealed class PlayerStageBuffs : MonoBehaviour {
 readonly float[] until=new float[4],power=new float[4];
 GUIStyle text;
 public bool Active(ControlPointKind kind)=>Remaining(kind)>0;
 public float Remaining(ControlPointKind kind)=>Mathf.Max(0,until[(int)kind]-Time.time);
 public float Strength(ControlPointKind kind)=>Active(kind)?power[(int)kind]:0;
 public float AttackSpeedMultiplier=>1+Strength(ControlPointKind.AttackSpeed);
 public float DamageMultiplier=>1+Strength(ControlPointKind.Damage);
 public float MoveSpeedMultiplier=>1+Strength(ControlPointKind.Mobility);
 public float JumpMultiplier=>1+Strength(ControlPointKind.Mobility)*.6f;
 public float PointMultiplier=>1+Strength(ControlPointKind.Economy);
 public bool InfiniteJetpack=>Active(ControlPointKind.Mobility);
 public void Grant(ControlPointKind kind,float seconds,float strength) {
  int index=(int)kind;if(index<0||index>=until.Length||seconds<=0||strength<=0)return;
  // Refresh instead of multiplying permanent stats. A weaker pickup cannot reduce an active bonus.
  power[index]=Active(kind)?Mathf.Max(power[index],Mathf.Clamp(strength,0,2)):Mathf.Clamp(strength,0,2);
  until[index]=Mathf.Max(until[index],Time.time+Mathf.Min(seconds,180));
 }
 public readonly struct SavedBuff {
  public readonly ControlPointKind Kind;public readonly float Seconds,Strength;
  public SavedBuff(ControlPointKind kind,float seconds,float strength){Kind=kind;Seconds=seconds;Strength=strength;}
 }
 // Carry remaining duration onto the new player without counting scene-loading time.
 public SavedBuff[] Capture(){
  var saved=new System.Collections.Generic.List<SavedBuff>();
  for(int i=0;i<4;i++){var kind=(ControlPointKind)i;if(Active(kind))saved.Add(new SavedBuff(kind,Remaining(kind),Strength(kind)));}
  return saved.ToArray();
 }
 public void Restore(SavedBuff[] saved){
  System.Array.Clear(until,0,until.Length);System.Array.Clear(power,0,power.Length);
  if(saved==null)return;foreach(var buff in saved)Grant(buff.Kind,buff.Seconds,buff.Strength);
 }
 public static float StrengthForTime(ControlPointKind kind,float seconds) {
  float minutes=Mathf.Max(0,seconds)/60;
  switch(kind){case ControlPointKind.AttackSpeed:return Mathf.Min(1.1f,.35f+minutes*.025f);
   case ControlPointKind.Damage:return Mathf.Min(1.5f,.4f+minutes*.03f);
   case ControlPointKind.Mobility:return Mathf.Min(.6f,.2f+minutes*.015f);
   default:return Mathf.Min(2,.5f+minutes*.04f);}
 }
 public static float DurationForTime(float seconds)=>Mathf.Clamp(25+Mathf.Max(0,seconds)/120,25,60);
 public static Color Tint(ControlPointKind kind) {
  switch(kind){case ControlPointKind.AttackSpeed:return new Color(.12f,.5f,1);case ControlPointKind.Damage:return new Color(1,.16f,.13f);case ControlPointKind.Mobility:return new Color(.73f,.25f,1);default:return new Color(1,.8f,.12f);}
 }
 public static string Title(ControlPointKind kind) {
  switch(kind){case ControlPointKind.AttackSpeed:return "SZYBKOSTRZELNOSC";case ControlPointKind.Damage:return "OBRAZENIA";case ControlPointKind.Mobility:return "MOBILNOSC";default:return "EKONOMIA";}
 }
 public static string Description(ControlPointKind kind,float strength) {
  int percent=Mathf.RoundToInt(strength*100);
  switch(kind){case ControlPointKind.AttackSpeed:return "+"+percent+"% szybkosc ataku";case ControlPointKind.Damage:return "+"+percent+"% obrazen";case ControlPointKind.Mobility:return "+"+percent+"% ruch / +"+Mathf.RoundToInt(strength*60)+"% skok / lot bez paliwa";default:return "+"+percent+"% punktow z wrogow";}
 }
 void OnGUI(){
  var game=GameSession.Instance;if(!game||game.paused||game.won||game.player==null||game.player.gameObject!=gameObject)return;
  if(text==null)text=new GUIStyle(GUI.skin.label){font=Resources.Load<Font>("UI/PixelAE-Bold"),fontSize=13,wordWrap=true};
  var matrix=GUI.matrix;GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1280f,Screen.height/720f,1));
  var original=GUI.color;int row=0;
  for(int i=0;i<4;i++){var kind=(ControlPointKind)i;if(!Active(kind))continue;float y=415+row++*58;
   GUI.color=new Color(.035f,.03f,.04f,.87f);GUI.DrawTexture(new Rect(18,y,390,52),Texture2D.whiteTexture);
   GUI.color=Tint(kind);GUI.DrawTexture(new Rect(18,y,5,52),Texture2D.whiteTexture);
   GUI.Label(new Rect(30,y+3,360,20),Title(kind)+"  "+Mathf.CeilToInt(Remaining(kind))+" s",text);
   GUI.color=Color.white;GUI.Label(new Rect(30,y+24,365,27),Description(kind,Strength(kind)),text);
  }
  GUI.color=original;GUI.matrix=matrix;
 }
}
}
