using UnityEngine;
using UnityEngine.SceneManagement;
namespace RetyKotlety {
public class GameSession : MonoBehaviour {
 public static GameSession Instance { get; private set; }
 public bool menuScene, paused, options, won;
 [System.NonSerialized] public bool upgradeOpen,buildOpen,debugOpen,shopOpen,merchantOpen;
 [System.NonSerialized] public int modalClosedFrame=-1;
 public PlayerController player;
 public GameObject schabowyModel, chrupiacaModel, tomatoModel, meleePrefab, shootingPrefab;
 public Texture2D background,logo,healthEmpty,healthFill;
 public Font interfaceFont;
 public AudioClip menuMusic,jumpSound,throwSound,bounceSound,hookSound,healSound;
 public UnityEngine.AI.NavMeshData navigation;
 UnityEngine.AI.NavMeshDataInstance navInstance;
 AudioSource music; GUIStyle title,label,button,toggle;
 public float sensitivity=0.1146f;
 public static float Volume { get => PlayerPrefs.GetFloat("volume",0.8f); set { PlayerPrefs.SetFloat("volume",value); AudioListener.volume=value; } }
 public void InstallNavigation(){if(navInstance.valid)navInstance.Remove();if(navigation)navInstance=UnityEngine.AI.NavMesh.AddNavMeshData(navigation);}
 void Start(){
  if(!menuScene&&player&&SceneManager.GetActiveScene().name==PostSovietDistrict.SceneName&&!player.view.GetComponent<DistrictRetroEffect>())player.view.gameObject.AddComponent<DistrictRetroEffect>();
  if(!menuScene&&player){PlayerClassSelection.Apply(player);GameHud.Install(player);StageRunDirector.Install(this);}Cursor.lockState=menuScene?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=menuScene;if(menuScene&&menuMusic&&!music){music=gameObject.AddComponent<AudioSource>();music.clip=menuMusic;music.loop=true;music.volume=PlayerPrefs.GetFloat("music",.6f);music.Play();}}
 void Awake() {
  Instance=this;if(!GetComponent<FpsCounter>())gameObject.AddComponent<FpsCounter>();if(!GetComponent<BuildMenu>())gameObject.AddComponent<BuildMenu>();if(!GetComponent<DebugConsole>())gameObject.AddComponent<DebugConsole>();if(!GetComponent<LevelShop>())gameObject.AddComponent<LevelShop>(); Time.timeScale=1; AudioListener.volume=Volume;
  sensitivity=PlayerPrefs.GetFloat("sensitivity",0.1146f);
  if(navigation) navInstance=UnityEngine.AI.NavMesh.AddNavMeshData(navigation);
  Cursor.lockState=menuScene?CursorLockMode.None:CursorLockMode.Locked; Cursor.visible=menuScene;
  if(menuMusic && menuScene) { music=gameObject.AddComponent<AudioSource>(); music.clip=menuMusic; music.loop=true; music.volume=PlayerPrefs.GetFloat("music",0.6f); music.Play(); }
 }
 void OnDestroy() { if(navInstance.valid) navInstance.Remove(); Time.timeScale=1; if(Instance==this) Instance=null; }
 void Update() {
  if(menuScene||won||upgradeOpen||debugOpen||shopOpen||merchantOpen||Time.frameCount==modalClosedFrame)return;
  if(buildOpen){if(Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.Escape))SetBuildOpen(false);return;}
  if(Input.GetKeyDown(KeyCode.Tab)&&!paused){SetBuildOpen(true);return;}
  if(Input.GetKeyDown(KeyCode.Escape))SetPause(!paused);
 }
 public void SetBuildOpen(bool value){
  if(value&&(menuScene||won||upgradeOpen||debugOpen||shopOpen||merchantOpen||paused||!player))return;
  if(!value&&!buildOpen)return;
  buildOpen=value;if(!value)modalClosedFrame=Time.frameCount;SetPause(value);
 }
 public void SetPause(bool value) { if(options)PlayerPrefs.Save();paused=value; options=false; Time.timeScale=value?0:1; Cursor.lockState=value?CursorLockMode.None:CursorLockMode.Locked; Cursor.visible=value; }
 public void Win() { buildOpen=false;won=true; SetPause(true); }
 public void StartGame() { StageRunDirector.ResetRun();Time.timeScale=1; SceneManager.LoadScene(PostSovietDistrict.SceneName); }
 public void StartOriginalLevel(){StageRunDirector.ResetRun();Time.timeScale=1;SceneManager.LoadScene("Level001");}
 public void StartDistrict(){StageRunDirector.ResetRun();Time.timeScale=1;SceneManager.LoadScene(PostSovietDistrict.SceneName);}
 public void StartProgressionArena(){StageRunDirector.ResetRun();Time.timeScale=1;SceneManager.LoadScene(ProgressionArenaBootstrap.SceneName);}
 public void StartMovementArena(){StageRunDirector.ResetRun();Time.timeScale=1;SceneManager.LoadScene(ArenaLayout.SceneName);}
 public void StartTestLevel(){StageRunDirector.ResetRun();Time.timeScale=1;SceneManager.LoadScene("TestLevel");}
 public void RestartLevel(){StageRunDirector.ResetRun();Time.timeScale=1;SceneManager.LoadScene(SceneManager.GetActiveScene().name);}
 public void MainMenu() { StageRunDirector.ResetRun();Time.timeScale=1; SceneManager.LoadScene("MainMenu"); }
 public void Sound(AudioClip clip,Vector3 point) { if(clip) AudioSource.PlayClipAtPoint(clip,point,PlayerPrefs.GetFloat("effects",1)); }
 void Styles() {
  if(title!=null) return;
  title=new GUIStyle(GUI.skin.label){fontSize=48,alignment=TextAnchor.MiddleCenter}; title.normal.textColor=new Color(1,.85f,.35f);
  label=new GUIStyle(GUI.skin.label){fontSize=22};
  button=new GUIStyle(GUI.skin.button){fontSize=24};
  toggle=new GUIStyle(GUI.skin.toggle){fontSize=20};
  if(interfaceFont){title.font=interfaceFont;label.font=interfaceFont;button.font=interfaceFont;toggle.font=interfaceFont;}
 }
 void OnGUI() {
  if(upgradeOpen||buildOpen||debugOpen||shopOpen||merchantOpen)return;
  Styles(); GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1280f,Screen.height/720f,1));
  if(menuScene || paused) {
   if(menuScene && background) GUI.DrawTexture(new Rect(0,0,1280,720),background,ScaleMode.ScaleAndCrop);
   GUI.Box(new Rect(400,70,480,menuScene?640:580),GUIContent.none);
   if(logo && menuScene) GUI.DrawTexture(new Rect(435,82,410,150),logo,ScaleMode.ScaleToFit);
   else GUI.Label(new Rect(410,90,460,100),won?"Smacznego! Wygrana!":"Pauza",title);
   if(menuScene&&!options)PlayerClassSelection.DrawMenu(interfaceFont);
   if(options) {
    GUI.Label(new Rect(440,240,400,35),"Głośność główna",label); Volume=GUI.HorizontalSlider(new Rect(440,268,400,24),Volume,0,1);
    GUI.Label(new Rect(440,300,400,30),"Muzyka",label); float mv=GUI.HorizontalSlider(new Rect(440,328,400,24),PlayerPrefs.GetFloat("music",.6f),0,1); PlayerPrefs.SetFloat("music",mv); if(music) music.volume=mv;
    GUI.Label(new Rect(440,360,400,30),"Efekty dźwiękowe",label); PlayerPrefs.SetFloat("effects",GUI.HorizontalSlider(new Rect(440,388,400,24),PlayerPrefs.GetFloat("effects",1),0,1));
    GUI.Label(new Rect(440,420,400,30),"Czułość myszy",label); sensitivity=GUI.HorizontalSlider(new Rect(440,448,400,24),sensitivity,.02f,.4f); PlayerPrefs.SetFloat("sensitivity",sensitivity);
    GUI.Label(new Rect(440,480,400,30),"Skala HUD: "+Mathf.RoundToInt(GameHud.HudScale*100)+"%",label);
    GameHud.HudScale=Mathf.Round(GUI.HorizontalSlider(new Rect(440,508,400,24),GameHud.HudScale,.5f,1.2f)*20)/20;
    bool showFps=GUI.Toggle(new Rect(440,535,400,30),FpsCounter.Visible," Pokaz licznik FPS",toggle);if(showFps!=FpsCounter.Visible)FpsCounter.Visible=showFps;
    if(GUI.Button(new Rect(440,580,400,45),"Powrót",button)) {options=false;PlayerPrefs.Save();}
   } else {
    if(GUI.Button(new Rect(460,menuScene?240:260,360,60),menuScene?"Graj":won?"Zagraj ponownie":"Wznów",button)) {if(menuScene)StartGame();else if(won)RestartLevel();else SetPause(false);}
    if(menuScene&&GUI.Button(new Rect(460,310,360,60),"Poziom testowy",button))StartTestLevel();
    if(menuScene&&GUI.Button(new Rect(460,380,360,60),"Arena movementu"))StartMovementArena();
    if(GUI.Button(new Rect(460,menuScene?450:340,360,60),"Opcje",button)) options=true;
    if(!menuScene && GUI.Button(new Rect(460,420,360,60),"Menu główne",button)) MainMenu();
    if(menuScene&&GUI.Button(new Rect(460,650,360,45),"Poziom z Godota",button))StartOriginalLevel();
    if(menuScene&&GUI.Button(new Rect(460,585,360,50),"Arena progresji",button))StartProgressionArena();
    if(GUI.Button(new Rect(460,menuScene?520:500,360,60),"Wyjdź",button)) Application.Quit();
   }
   return;
  }
  if(!player) return;
  if(player.pickupHint!="") GUI.Label(new Rect(430,470,500,40),player.pickupHint,label);
 }
}
}




