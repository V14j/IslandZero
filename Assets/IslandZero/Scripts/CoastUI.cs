using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
namespace IslandZero {
public class CoastUI:MonoBehaviour {
 Canvas canvas; Font font;GameManager game;PlayerController player;
 RectTransform menu,hud;Text title,action,quality,count,notice,help,marker;
 RectTransform[] buttons=new RectTransform[3]; Text[] labels=new Text[3];
 Color mint=new Color(.57f,1,.81f),ink=new Color(.025f,.1f,.105f,.84f);
 int mode,preset;Transform target;Collectible[] items;AircraftRepairStation station;
 RectTransform Box(Transform parent,string name,float x,float y,float w,float h,Color color,float ax=0,float ay=1){
 var obj=new GameObject(name,typeof(RectTransform));var r=(RectTransform)obj.transform;r.SetParent(parent,false);
 r.anchorMin=r.anchorMax=new Vector2(ax,ay);r.pivot=new Vector2(0,1);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,-y);
 if(color.a>0)obj.AddComponent<Image>().color=color;
 return r;
 }
 Text Label(Transform parent,string value,float x,float y,float w,float h,int size,Color color,bool bold=false,float ax=0,float ay=1){
 var t=Box(parent,"Type",x,y,w,h,Color.clear,ax,ay).gameObject.AddComponent<Text>();
 t.font=font;t.fontSize=size;t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;t.alignment=TextAnchor.MiddleLeft;t.color=color;t.text=value;return t;
 }
 void Start(){
 game=GetComponent<GameManager>();player=FindFirstObjectByType<PlayerController>();station=FindFirstObjectByType<AircraftRepairStation>();items=FindObjectsByType<Collectible>(FindObjectsSortMode.None);
 font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
 canvas=new GameObject("Coast interface",typeof(RectTransform)).AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
 var scaler=canvas.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1440,900);scaler.matchWidthOrHeight=.5f;
 menu=Box(canvas.transform,"Field journal",0,0,450,0,ink);menu.anchorMin=Vector2.zero;menu.anchorMax=Vector2.up;
 Box(menu,"Accent",55,72,46,4,mint);
 Label(menu,"E X P E D I T I O N     /     0 1",55,88,360,32,15,mint,true);
 title=Label(menu,"ISLAND\nZERO",49,132,395,183,84,Color.white,true);title.lineSpacing=.83f;
 Label(menu,"Recover the parts. Gather the seeds.\nRepair the aircraft and escape.",56,330,363,74,19,Color.white);
 for(int i=0;i<3;i++){
 var r=buttons[i]=Box(menu,"Action",55,-264+i*64,340,54,i==0?mint:new Color(1,1,1,.087f),0,0);
 labels[i]=Label(r,"",20,0,305,54,20,i==0?new Color(.03f,.13f,.13f):Color.white,true);
 }
 action=labels[0];quality=labels[1];labels[2].text="Quit game";
 hud=Box(canvas.transform,"Flight",0,0,0,0,Color.clear);hud.anchorMin=Vector2.zero;hud.anchorMax=Vector2.one;
 var bar=Box(hud,"Inventory",32,30,332,81,ink);Box(bar,"Rule",0,0,4,81,mint);
 Label(bar,"E S C A P E    K I T",21,9,260,25,13,mint,true);
 count=Label(bar,"",20,32,311,40,21,Color.white,true);
 Box(hud,"Aim",-2,-2,5,5,Color.white,.5f,.5f);
 marker=Label(hud,"",-170,27,340,38,18,Color.white,true,.5f,.5f);marker.alignment=TextAnchor.MiddleCenter;marker.gameObject.AddComponent<Shadow>();
 notice=Label(hud,"",-300,-135,600,46,21,mint,true,.5f,0);notice.alignment=TextAnchor.MiddleCenter;notice.gameObject.AddComponent<Shadow>();
 help=Label(Box(hud,"Guide",-285,-80,570,46,ink,.5f,0),"",0,0,570,46,17,Color.white,true);help.alignment=TextAnchor.MiddleCenter;
 preset=PlayerPrefs.GetInt("CoastQuality",1);Quality();State(0);
 }
 void State(int next){
 mode=next;bool play=mode==1;Time.timeScale=play?1:0;
 Cursor.lockState=play?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!play;
 menu.gameObject.SetActive(!play);hud.gameObject.SetActive(play);
 title.text=mode==3?"FLIGHT\nREADY":mode==2?"PAUSE":"ISLAND\nZERO";
 action.text=mode==3?"Play again":mode==2?"Resume":"New game";
 }
 void Quality(){
 var rp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
 if(rp){rp.renderScale=new[]{.67f,.85f,1f}[preset];rp.shadowDistance=new[]{18,36,58}[preset];}
 QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
 quality.text="Graphics    /    "+new[]{"Performance","Balanced","High"}[preset];
 }
 void Update(){
 var k=Keyboard.current;var mouse=Mouse.current;
 if(game.Won&&mode!=3)State(3);
 if(k!=null&&k.escapeKey.wasPressedThisFrame&&(mode==1||mode==2)){State(mode==1?2:1);return;}
 if(mode!=1){
 if(mode==0)player.transform.rotation=Quaternion.Euler(0,-44+Mathf.Sin(Time.unscaledTime*.19f)*3,0);
 for(int i=0;i<3;i++){
 bool over=mouse!=null&&RectTransformUtility.RectangleContainsScreenPoint(buttons[i],mouse.position.ReadValue());
 buttons[i].GetComponent<Image>().color=i==0?(over?Color.white:mint):new Color(1,1,1,over?.22f:.08f);
 if((over&&mouse.leftButton.wasPressedThisFrame)||(i==0&&k!=null&&k.enterKey.wasPressedThisFrame)){
 if(i==1){preset=(preset+1)%3;PlayerPrefs.SetInt("CoastQuality",preset);Quality();}
 else if(i==2)Application.Quit();
 else if(mode==3){Time.timeScale=1;SceneManager.LoadScene(0);}
 else State(1);return;
 }}
 return;
 }
 int parts=5-game.GetMissingPartsCount();
 if(Time.frameCount%6==0||count.text==""){
 count.text=$"Seeds  {game.Seeds} / 10      Parts  {parts} / 5";
 target=station.transform;float best=float.MaxValue;
 foreach(var item in items)if(item&&item.gameObject.activeInHierarchy){
 float d=(item.transform.position-player.transform.position).sqrMagnitude;if(d<best){best=d;target=item.transform;}}
 var diff=target.position-player.transform.position;
 float angle=Vector3.SignedAngle(player.transform.forward,Vector3.ProjectOnPlane(diff,Vector3.up),Vector3.up);
 var what=target==station.transform?"Aircraft":target.GetComponent<GlowingSeed>()?"Seed":"Part";
 help.text=game.Repairing?"Repair in progress":$"{(angle< -12?"<  ":"")}{what}   {diff.magnitude:0} m{(angle>12?"  >":"")}       /       E  Interact       /       Esc  Pause";
 }
 var eye=player.CameraTransform;
 marker.text=Physics.Raycast(eye.position,eye.forward,out var hit,3)&&hit.collider.GetComponent<IInteractable>()!=null?"[ E ]   Interact":"";
 notice.text=Time.time<game.Until?game.Notice:"";
 }
}
}

