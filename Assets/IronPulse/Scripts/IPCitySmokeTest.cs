using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace IronPulse
{
 [DefaultExecutionOrder(-1000)]
 public sealed class IPCitySmokeTest:MonoBehaviour
 {
  readonly List<IPSmokeTest.Entry> checks=new List<IPSmokeTest.Entry>();
  IPGame game;IPPlayer player;Keyboard keyboard,previousKeyboard;Mouse mouse,previousMouse;
  InputSettings.BackgroundBehavior oldBackground;
#if UNITY_EDITOR
  InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
#endif
  string output,reportFileName,firstError;int errors,frames;float frameSeconds;bool deviceSettingsSaved;
  public void Run(string directory,string reportName="iron-pulse-city-validation.json")
  {
   output=directory;reportFileName=reportName;Directory.CreateDirectory(output);DontDestroyOnLoad(gameObject);
   Application.logMessageReceived+=LogErrors;StartCoroutine(Check());
  }
  void Record(string name,bool passed,string detail)
  {checks.Add(new IPSmokeTest.Entry{name=name,passed=passed,detail=detail});Debug.Log("[CITY CHECK] "+name+": "+passed+" // "+detail);}
  void LogErrors(string message,string stack,LogType kind)
  {if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert){errors++;if(firstError==null)firstError=message;}}
  void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
  void MouseDelta(Vector2 delta)=>InputSystem.QueueStateEvent(mouse,new MouseState{delta=delta});
  void SetupDevices()
  {
   previousKeyboard=Keyboard.current;previousMouse=Mouse.current;oldBackground=InputSystem.settings.backgroundBehavior;
   InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
   oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
   InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
   deviceSettingsSaved=true;keyboard=InputSystem.AddDevice<Keyboard>("CityValidationKeyboard");mouse=InputSystem.AddDevice<Mouse>("CityValidationMouse");
   InputSystem.onAfterUpdate+=Pin;Pin();Keys();MouseDelta(Vector2.zero);
  }
  IEnumerator Check()
  {
   game=IPGame.Instance;player=game.Player;SetupDevices();game.BeginRun();
   Record("Dedicated city scene",game.IsCity&&SceneManager.GetActiveScene().name==IPGame.CitySceneName,"level="+game.Level);
   Record("Both locations available",Application.CanStreamedLevelBeLoaded(IPGame.FurnaceSceneName)&&Application.CanStreamedLevelBeLoaded(IPGame.CitySceneName),"build settings contain both locations");
   Record("City player spawn",Vector3.Distance(player.transform.position,IPInfectedCity.PlayerSpawn)<1f,"spawn="+player.transform.position);
   var live=FindObjectsByType<IPEnemy>(FindObjectsSortMode.None);var starts=new Dictionary<IPEnemy,Vector3>();foreach(var e in live)starts[e]=e.transform.position;
   yield return new WaitForSeconds(2.1f);int moved=0;foreach(var e in live)if(e&&Vector3.Distance(starts[e],e.transform.position)>.4f)moved++;
   Record("City enemies navigate streets",moved>=2,"moving enemies="+moved+" / "+live.Length);
   foreach(var e in live)if(e)Destroy(e.gameObject);foreach(var bolt in FindObjectsByType<IPProjectile>(FindObjectsSortMode.None))Destroy(bolt.gameObject);yield return null;
   int supported=0,clear=0;foreach(var spawn in IPInfectedCity.EnemySpawns)
   {
    if(Physics.Raycast(spawn+Vector3.up*2,Vector3.down,out var hit,6f,~(1<<2),QueryTriggerInteraction.Ignore)&&hit.normal.y>.55f)supported++;
    if(!Physics.CheckCapsule(spawn+Vector3.up*.42f,spawn+Vector3.up*1.6f,.30f,~(1<<2),QueryTriggerInteraction.Ignore))clear++;
   }
   Record("Enemy spawn floors",supported==IPInfectedCity.EnemySpawns.Length,"supported="+supported);
   Record("Enemy spawn clearance",clear==IPInfectedCity.EnemySpawns.Length,"clear="+clear);
   int deck=0;bool routesSupported=true;foreach(var point in IPInfectedCity.TraversalPoints)
   {
    if(!Physics.Raycast(point+Vector3.up*.8f,Vector3.down,out var hit,2.5f,~(1<<2),QueryTriggerInteraction.Ignore)||hit.normal.y<.55f)routesSupported=false;
    if(point.y>2.5f)deck++;
   }
   Record("Traversal surfaces and raised deck",routesSupported&&deck>0,"elevated samples="+deck);
   yield return LookAt(new Vector3(0,12,26));yield return Capture("iron-pulse-city-street.png");
   bool route=true;float routeStart=Time.time;
   foreach(var point in IPInfectedCity.GroundRoute)
   {
    bool reached=false;yield return WalkTo(point,7f,value=>reached=value);if(!reached){route=false;break;}
   }
   Record("Playable ground loop",route,"seconds="+(Time.time-routeStart).ToString("F1")+", finish="+player.transform.position);
   player.transform.rotation=Quaternion.identity;player.ResetAt(new Vector3(-16,1,-23));yield return new WaitForSeconds(.4f);
   bool elevated=true;foreach(var point in IPInfectedCity.ElevatedRoute)
   {
    bool reached=false;yield return WalkTo(point,6f,value=>reached=value);if(!reached){elevated=false;break;}
   }
   Record("Parking ramp and upper route",elevated&&player.transform.position.y>2.5f,"finish="+player.transform.position);
   yield return LookAt(new Vector3(0,12,26));yield return Capture("iron-pulse-city-parking.png");
   player.transform.rotation=Quaternion.identity;player.ResetAt(IPInfectedCity.PlayerSpawn);yield return new WaitForSeconds(.4f);
   Keys(Key.W,Key.LeftShift);yield return new WaitForSeconds(.11f);Keys();yield return new WaitForSeconds(.07f);
   Keys(Key.W,Key.LeftShift);yield return new WaitForSeconds(.11f);Keys();yield return new WaitForSeconds(.1f);
   Record("Double dash on city avenue",player.DashesPerformed==2&&player.transform.position.z-IPInfectedCity.PlayerSpawn.z>7f,"dash count="+player.DashesPerformed+", position="+player.transform.position);
   player.transform.rotation=Quaternion.identity;player.ResetAt(IPInfectedCity.PlayerSpawn);yield return new WaitForSeconds(.4f);
   float floor=player.transform.position.y;Keys(Key.Space);yield return new WaitForSeconds(.12f);Keys();yield return new WaitForSeconds(.10f);
   Keys(Key.Space);yield return new WaitForSeconds(.12f);Keys();yield return new WaitForSeconds(.14f);
   Record("Double jump in city",player.JumpsRemaining==0&&player.transform.position.y>floor+2f,"rise="+(player.transform.position.y-floor).ToString("F2"));
   player.transform.rotation=Quaternion.identity;player.ResetAt(IPInfectedCity.PlayerSpawn);yield return new WaitForSeconds(.4f);
   var target=new GameObject("City validation victim").AddComponent<IPEnemy>();target.Initialize(IPEnemyKind.Melee,player.transform.position+Vector3.forward*2.8f,player);target.enabled=false;
   target.transform.rotation=Quaternion.LookRotation(Vector3.back);target.ReceiveShot(999,target.ExecutionChestPoint,Vector3.forward);Physics.SyncTransforms();
   player.TakeDamage(50,player.transform.position-Vector3.forward);int kills=game.Executions;yield return new WaitForSeconds(.08f);
   Keys(Key.E);yield return new WaitForSeconds(.06f);Keys();bool began=player.IsExecuting;yield return new WaitForSeconds(1.6f);
   Record("City glory kill and healing",began&&!player.IsExecuting&&game.Executions==kills+1&&player.Health>=84f,"health="+player.Health+", executions="+game.Executions);
   int lit=0,shadow=0;foreach(var lamp in FindObjectsByType<Light>(FindObjectsSortMode.None))if(lamp.enabled){lit++;if(lamp.shadows!=LightShadows.None)shadow++;}
   Record("City physical lighting",lit>=8&&shadow>=4,"lights="+lit+", shadow lights="+shadow);
   int clips=Resources.LoadAll<AudioClip>(IPAudio.LibraryResourcePath).Length;
   Record("Replacement SFX available",clips>=20&&IPAudio.MissingBankCount==0,"clips="+clips+", missing banks="+IPAudio.MissingBankCount);
   Record("Recorded audio played in city",IPAudio.PlayCount>10,"events="+IPAudio.PlayCount);
   bool music=false;int ambience=0;foreach(var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))if(source.loop&&source.isPlaying){if(IPAudio.IsEnvironmentSource(source))ambience++;else music=true;}
   Record("Environmental recordings without music",!music&&ambience>0,"environment sources="+ambience+", music="+music);
   // The test object survives the two location changes; the actual UI key is tested.
   bool originalMute=game.Muted;game.ReturnToTitle();Keys(Key.M);yield return null;Keys();yield return null;bool muted=game.Muted;
   Keys(Key.Tab);yield return null;bool loaded=false;yield return AwaitLocation(false,value=>loaded=value);Keys();yield return null;
   if(!loaded){Record("Tab returns to Furnace",false,"Location did not load within eight seconds.");FinishReport();yield break;}
   game=IPGame.Instance;player=game.Player;
   Record("Tab returns to Furnace",game&&!game.IsCity&&SceneManager.GetActiveScene().name==IPGame.FurnaceSceneName,"active scene="+SceneManager.GetActiveScene().name);
   Record("Mute preserved between locations",game.Muted==muted&&Mathf.Approximately(AudioListener.volume,muted?0:1),"muted="+game.Muted);
   Keys(Key.Tab);yield return null;loaded=false;yield return AwaitLocation(true,value=>loaded=value);Keys();yield return null;
   if(!loaded){Record("Tab reopens city",false,"Location did not load within eight seconds.");FinishReport();yield break;}
   game=IPGame.Instance;player=game.Player;
   Record("Tab reopens city",game&&game.IsCity&&Vector3.Distance(player.transform.position,IPInfectedCity.PlayerSpawn)<1f,"active scene="+SceneManager.GetActiveScene().name);
   if(game.Muted!=originalMute){Keys(Key.M);yield return null;Keys();yield return null;}
   yield return Capture("iron-pulse-city-title.png");
   Record("No city runtime errors",errors==0,errors==0?"No errors, exceptions or assertions":errors+" errors: "+firstError);
   FinishReport();
  }
  void FinishReport()
  {
   Application.logMessageReceived-=LogErrors;RestoreDevices();
   var report=new IPSmokeTest.Report{unity=Application.unityVersion,allPassed=checks.TrueForAll(x=>x.passed),averageFrameMilliseconds=frames>0?frameSeconds/frames*1000:0,sampledFrames=frames,checks=checks.ToArray()};
   File.WriteAllText(Path.Combine(output,reportFileName),JsonUtility.ToJson(report,true));Debug.Log("INFECTED CITY validation complete: "+report.allPassed);Destroy(gameObject);
  }
  IEnumerator AwaitLocation(bool city,Action<bool> complete)
  {
   float began=Time.realtimeSinceStartup;
   while(Time.realtimeSinceStartup-began<8f)
   {
    var current=IPGame.Instance;
    if(current&&current.Player&&current.IsCity==city&&SceneManager.GetActiveScene().name==(city?IPGame.CitySceneName:IPGame.FurnaceSceneName)){complete(true);yield break;}
    yield return null;
   }
   complete(false);
  }
  IEnumerator WalkTo(Vector3 point,float timeout,Action<bool> complete)
  {
   float began=Time.time;bool reached=false;
   while(Time.time-began<timeout)
   {
    Vector3 delta=point-player.transform.position;Vector3 flat=Vector3.ProjectOnPlane(delta,Vector3.up);
    if(flat.magnitude<1.25f&&Mathf.Abs(delta.y)<.8f){reached=true;break;}
    float angle=Vector3.SignedAngle(player.transform.forward,flat.normalized,Vector3.up);
    MouseDelta(new Vector2(Mathf.Clamp(angle/.105f,-38f,38f),0));Keys(Mathf.Abs(angle)<65?new[]{Key.W}:Array.Empty<Key>());yield return null;
   }
   Keys();MouseDelta(Vector2.zero);yield return null;complete(reached);
  }
  IEnumerator LookAt(Vector3 point)
  {
   Keys();float began=Time.time;
   while(Time.time-began<1.2f)
   {
    Vector3 delta=(point-player.ViewCamera.transform.position).normalized;
    float yaw=Vector3.SignedAngle(player.transform.forward,Vector3.ProjectOnPlane(delta,Vector3.up),Vector3.up);
    float pitch=Vector3.SignedAngle(player.ViewCamera.transform.forward,delta,player.ViewCamera.transform.right);
    if(Mathf.Abs(yaw)<1f&&Mathf.Abs(pitch)<1f)break;
    MouseDelta(new Vector2(Mathf.Clamp(yaw/.105f,-38,38),Mathf.Clamp(-pitch/.105f,-38,38)));yield return null;
   }
   MouseDelta(Vector2.zero);yield return new WaitForSeconds(.12f);
  }
  IEnumerator Capture(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(output,name));}
  void Pin(){if(keyboard!=null&&keyboard.added)keyboard.MakeCurrent();if(mouse!=null&&mouse.added)mouse.MakeCurrent();}
  void Update(){if(keyboard==null)return;Pin();frames++;frameSeconds+=Time.unscaledDeltaTime;if(game&&!IPGame.IsPaused)Cursor.lockState=CursorLockMode.Locked;}
  void RestoreDevices()
  {
   InputSystem.onAfterUpdate-=Pin;if(keyboard!=null){InputSystem.RemoveDevice(keyboard);keyboard=null;}if(mouse!=null){InputSystem.RemoveDevice(mouse);mouse=null;}
   if(previousKeyboard!=null&&previousKeyboard.added)previousKeyboard.MakeCurrent();if(previousMouse!=null&&previousMouse.added)previousMouse.MakeCurrent();
   if(!deviceSettingsSaved)return;InputSystem.settings.backgroundBehavior=oldBackground;
#if UNITY_EDITOR
   InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput;
#endif
   deviceSettingsSaved=false;
  }
  void OnDestroy(){Application.logMessageReceived-=LogErrors;RestoreDevices();}
 }
}
