using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace IslandZero.Editor {
public static class ImportModels {
 const string src="Assets/IslandZero/Scenes/IslandZero_Game.unity", dst="Assets/IslandZero/Scenes/IslandZero_Sketchfab.unity";
 const string log="Logs/Sketchfab.txt";
 static Dictionary<string,GameObject> models=new();
 static void Note(string s)=>File.AppendAllText(log,s+"\n");
 [InitializeOnLoadMethod] static void Queue(){
  if(!AssetDatabase.IsAssetImportWorkerProcess() && File.Exists("Logs/Upgrade.request"))
   EditorApplication.delayCall+=()=>{if(File.Exists("Logs/Upgrade.request")&&!EditorApplication.isPlayingOrWillChangePlaymode){File.Delete("Logs/Upgrade.request");ImportAll();}};
 }
 [MenuItem("Island Zero/Import Sketchfab Models")]
 public static void ImportAll(){
  File.WriteAllText(log,"Starting\n");
  try{
   foreach(string id in new[]{"PalmTree","PineTree","Aircraft","Campfire","MaleCharacter"}){
    string path="Assets/IslandZero/Models/"+id+".glb";
    if(!AssetDatabase.LoadAssetAtPath<GameObject>(path)) AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
    var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
    if(!model) throw new System.Exception(path+" "+AssetImporter.GetAtPath(path));
    models[id]=model;
    Note(id+" "+model.GetComponentsInChildren<Renderer>(true).Length);
   }
   if(SceneManager.GetSceneByPath(dst).isLoaded) throw new System.Exception("Close the upgraded scene before regenerating");
   if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(dst)) AssetDatabase.CopyAsset(src,dst);
   else {File.Copy(src,dst,true);AssetDatabase.ImportAsset(dst);}
   var scene=EditorSceneManager.OpenScene(dst,OpenSceneMode.Additive);
   var old=SceneManager.GetActiveScene();
   SceneManager.SetActiveScene(scene);
   try{Populate(scene);if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");}
   finally{SceneManager.SetActiveScene(old);EditorSceneManager.CloseScene(scene,true);}
   Note("Building");
   var result=BuildPipeline.BuildPlayer(new[]{dst},"Builds/IslandZeroSketchfab/IslandZero.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
   Note(result.summary.result+" "+result.summary.totalSize);
  }catch(System.Exception e){Note(e.ToString());Debug.LogException(e);}
 }
 static HashSet<string> seen=new();
 static GameObject Place(string id,Transform parent,Vector3 pos,float size,float angle=0){
  var root=new GameObject(id);
  root.transform.SetParent(parent,false);
  var obj=Object.Instantiate(models[id],root.transform,false);
  var rs=obj.GetComponentsInChildren<Renderer>(true);
  Bounds b=rs[0].bounds;
  foreach(var r in rs){
   b.Encapsulate(r.bounds);
   foreach(var m in r.sharedMaterials) if(!m||m.shader.name.Contains("Error"))throw new System.Exception("Missing material "+id);
  }
  if(seen.Add(id))Note(id+" "+b+" "+rs[0].sharedMaterial.shader.name);
  bool horizontal=id=="Aircraft"||id=="Campfire";
  float scale=size/(horizontal?Mathf.Max(b.size.x,b.size.z):b.size.y);
  obj.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z)-root.transform.position;
  root.transform.localScale=Vector3.one*scale;
  root.transform.rotation=Quaternion.Euler(0,angle+(id=="Aircraft"&&b.size.x>b.size.z?90:0),0);
  root.transform.position=pos;
  if(id.EndsWith("Tree")){
   var lod=root.AddComponent<LODGroup>();
   lod.SetLODs(new[]{new LOD(id=="PineTree"?.085f:.025f,rs)});
   lod.RecalculateBounds();
  }
  return root;
 }
 static void Populate(Scene scene){
  var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
  var t=all.Select(x=>x.GetComponent<Terrain>()).First(x=>x);
  var a=all.First(x=>x.GetComponent<AircraftRepairStation>());
  var fire=all.First(x=>x.name=="Firepit");
  var group=new GameObject("Island scenery").transform;
  Note("Terrain "+t.transform.position+" "+t.terrainData.size+" aircraft "+a.position+" fire "+fire.position);
  Vector3 Ground(Vector3 p){p.y=t.SampleHeight(p)+t.transform.position.y;return p;}
  var origin=t.transform.position;
  var data=Object.Instantiate(t.terrainData);
  data.name="Island Zero Terrain";
  data.size=new Vector3(350,50,350);
  t.terrainData=data;
  t.GetComponent<TerrainCollider>().terrainData=data;
  t.transform.position=new Vector3(-175,0,-175);
  var landing=a.position-origin;
  landing.y=0;
  int n=data.heightmapResolution;
  var heights=data.GetHeights(0,0,n,n);
  float runway=data.GetInterpolatedHeight(.5f,.5f+landing.z/350)/50;
  for(int z=0;z<n;z++)for(int x=0;x<n;x++){
   var point=new Vector3(350f*x/(n-1)-175,0,350f*z/(n-1)-175);
   float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(11,26,Vector3.Distance(point,landing)));
   heights[z,x]=Mathf.Lerp(runway,heights[z,x],blend);
  }
  data.SetHeights(0,0,heights);
  t.Flush();
  foreach(Transform child in a.parent){
   if(child==t.transform||child.name.Contains("Ocean"))continue;
   var q=child.position-origin;
   float lift=child.GetComponent<Collectible>()?1f:child.name.Contains("Path")?.06f:.04f;
   child.position=Ground(q)+Vector3.up*lift;
  }
  var player=all.First(x=>x.GetComponent<PlayerController>());
  player.position=Ground(a.position+Vector3.back*10)+Vector3.up*2;
  player.rotation=Quaternion.identity;
  var items=all.Where(x=>x.GetComponent<Collectible>()).ToArray();
  Note("Spawn "+player.position+" aircraft "+a.position+" fire "+fire.position+" items "+items.Length+" terrain "+data.size);
  foreach(var item in items)Note(item.name+" "+item.position);
  if(items.Length!=15||items.Any(x=>x.position.y<.8f||Mathf.Abs(x.position.x)>175||Mathf.Abs(x.position.z)>175))throw new System.Exception("Invalid pickups");
  var box=a.GetComponent<BoxCollider>();
  box.center=new Vector3(0,1.6f,0);
  box.size=new Vector3(3,3.2f,15);
  foreach(var x in all.Where(x=>new[]{"AircraftBody","Wing","Tail","Firepit"}.Contains(x.name))){
   if(x.TryGetComponent<Renderer>(out var r))r.enabled=false;
   if(x.TryGetComponent<Collider>(out var c))c.enabled=false;
  }
  Place("Aircraft",a,Ground(a.position),16);
  Place("Campfire",group,Ground(fire.position),1.35f);
  Place("MaleCharacter",group,Ground(fire.position+Vector3.left*1.65f),1.76f,90).name="Researcher";
  Place("MaleCharacter",group,Ground(a.position+new Vector3(3,0,5)),1.8f,215).name="Pilot";
  var rand=new System.Random(451);
  float R()=>(float)rand.NextDouble();
  var taken=all.Where(x=>x.GetComponent<Collider>()||x.name.Contains("Path")).Select(x=>x.position).ToList();
  int palms=0,pines=0;
  for(int i=0;i<8000&&(palms<105||pines<60);i++){
   float u=.02f+.96f*R(),v=.02f+.96f*R();
   var p=Ground(t.transform.position+Vector3.Scale(t.terrainData.size,new Vector3(u,0,v)));
   bool palm=p.y<6;
   if(p.y<.6f||(palm?palms>=105:pines>=60)||t.terrainData.GetSteepness(u,v)>32||Vector3.Distance(p,a.position)<18||taken.Any(q=>(q-p).sqrMagnitude<25))continue;
   taken.Add(p);
   Place(palm?"PalmTree":"PineTree",group,p-Vector3.up*.18f,(palm?5:8)+R()*4,R()*360);
   if(palm)palms++;else pines++;
  }
  Note("Palms "+palms+" pines "+pines);
  if(palms*pines==0)throw new System.Exception("Check terrain");
 }
}
}

