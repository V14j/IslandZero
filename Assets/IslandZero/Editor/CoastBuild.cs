using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace IslandZero.Editor {
public static class CoastBuild {
 const string output="Assets/IslandZero/Scenes/Coast.unity",log="Logs/Coast.log";
 [InitializeOnLoadMethod] static void Init(){
 if(!AssetDatabase.IsAssetImportWorkerProcess()&&File.Exists("Logs/Coast.request"))
 EditorApplication.delayCall+=()=>{if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Logs/Coast.request")){File.Delete("Logs/Coast.request");Build();}};
 }
 static void Log(string s)=>File.AppendAllText(log,s+"\n");
 [MenuItem("Island Zero/Build Coast")]
 public static void Build(){
 File.WriteAllText(log,"Starting "+GraphicsSettings.currentRenderPipeline+"\n");
 try{
 var old=SceneManager.GetActiveScene();
 if(SceneManager.GetSceneByPath(output).isLoaded)throw new System.Exception("Close Coast before regenerating.");
 var sc=EditorSceneManager.OpenScene("Assets/IslandZero/Scenes/IslandZero_Sketchfab.unity",OpenSceneMode.Additive);
 SceneManager.SetActiveScene(sc);
 try{Dress(sc);if(!EditorSceneManager.SaveScene(sc,output,true))throw new System.Exception("Save failed");}
 finally{SceneManager.SetActiveScene(old);EditorSceneManager.CloseScene(sc,true);}
 Log("Building");
 var report=BuildPipeline.BuildPlayer(new[]{output},"Builds/Coast/IslandZero.exe",BuildTarget.StandaloneWindows64,BuildOptions.CompressWithLz4);
 Log(report.summary.result+" "+report.summary.totalSize);
 }catch(System.Exception e){Log(e.ToString());Debug.LogException(e);}
 }
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 static float N(float x,float z)=>PerlinNoise(x+31.2f,z+15.7f);
 static float H(float x,float z){
 float r=Sqrt(x*x+z*z);
 float hills=4+13*N(x*.027f,z*.027f)+3*N(x*.085f,z*.085f)+24*S(60,92,z)*N(x*.04f,z*.04f);
 return 2.5f*S(154,137,r)+hills*S(125+9*N(x*.08f,z*.06f),65,r);
 }
 static Terrain terrain;
 static Vector3 G(float x,float z)=>new Vector3(x,terrain.SampleHeight(new Vector3(x,0,z)),z);
 static Texture2D Grain(Color tint,bool noise=false){
 int n=256;var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,noise);
 var buf=new Color32[n*n];
 for(int j=0;j<n;j++)for(int i=0;i<n;i++){
 float u=i/256f,v=j/256f;
 float F(float f)=>Lerp(Lerp(N(u*f,v*f),N((u-1)*f,v*f),u),Lerp(N(u*f,(v-1)*f),N((u-1)*f,(v-1)*f),u),v);
 float f=.65f*F(7)+.24f*F(19)+.11f*F(52);
 var col=tint*(noise?Clamp01((f-.25f)*2):.45f+.78f*f+Random.value*.32f);
 col.a=noise?1:.08f;buf[j*n+i]=col;
 }
 tex.SetPixels32(buf);tex.Apply(true,true);return tex;
 }
 static Material Mat(string shader,Color c){
 var sh=Shader.Find(shader);if(!sh)throw new System.Exception(shader);
 var m=new Material(sh);if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
 if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.14f);return m;
 }
 static Material Lit(Color c)=>Mat("Universal Render Pipeline/Lit",c);
 static GameObject Shape(PrimitiveType type,Vector3 p,Vector3 size,Material m){
 var o=GameObject.CreatePrimitive(type);Object.DestroyImmediate(o.GetComponent<Collider>());
 o.transform.position=p;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=m;return o;
 }
 static void Dress(Scene scene){
 Random.InitState(285);
 var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
 T Get<T>() where T:Component=>all.Select(x=>x.GetComponent<T>()).First(x=>x);
 terrain=Get<Terrain>();
 var t=terrain;var data=new TerrainData();data.heightmapResolution=513;data.size=new Vector3(350,50,350);
 t.transform.position=new Vector3(-175,0,-175);
 var h=new float[513,513];
 for(int j=0;j<=512;j++)for(int i=0;i<=512;i++)h[j,i]=H(i*350f/512-175,j*350f/512-175)/50;
 data.SetHeights(0,0,h);
 data.terrainLayers=new[]{new Color(.79f,.68f,.46f),new Color(.46f,.59f,.21f),new Color(.27f,.42f,.15f),new Color(.44f,.42f,.35f)}.Select(c=>new TerrainLayer{diffuseTexture=Grain(c),tileSize=Vector2.one*5,smoothness=0,metallic=0}).ToArray();
 data.alphamapResolution=512;
 var splat=new float[512,512,4];
 for(int j=0;j<512;j++)for(int i=0;i<512;i++){
 float x=i*350f/511-175,z=j*350f/511-175,r=Sqrt(x*x+z*z);
 float f=N(x*.16f,z*.16f),sand=S(119,130,r+f*9);
 float rock=S(26,44,data.GetSteepness(i/511f,j/511f));
 float trail=(1-S(1,2.4f,Abs(x-5*Sin(z*.09f))))*S(0,-10,z);
 sand=Max(sand,trail*.73f);
 splat[j,i,0]=sand;splat[j,i,1]=(1-sand)*(1-rock)*f;splat[j,i,2]=(1-sand)*(1-rock)*(1-f);splat[j,i,3]=(1-sand)*rock;
 }
 data.SetAlphamaps(0,0,splat);
 t.terrainData=data;t.GetComponent<TerrainCollider>().terrainData=data;
 t.materialTemplate=Mat("Universal Render Pipeline/Terrain/Lit",Color.white);t.materialTemplate.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");t.heightmapPixelError=5;t.basemapDistance=450;t.drawInstanced=true;t.Flush();
 var noise=Grain(Color.white,true);
 for(int i=0;i<2;i++){
 var m=Mat("IslandZero/Lagoon",Color.white);m.SetTexture("_Noise",noise);m.SetFloat("_Sea",i);
 var o=Shape(i==0?PrimitiveType.Sphere:PrimitiveType.Plane,new Vector3(0,.65f,0),Vector3.one*(i==0?860:105),m);
 o.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
 }
 var station=Get<AircraftRepairStation>();var p=Get<PlayerController>();var cam=p.GetComponentInChildren<Camera>();
 foreach(var x in all){
 if(x.TryGetComponent<Camera>(out var c))c.enabled=c==cam;
 if(x.TryGetComponent<Canvas>(out var ui))ui.gameObject.SetActive(false);
 if(x.TryGetComponent<Light>(out var l))l.enabled=false;
 if(x.TryGetComponent<ParticleSystemRenderer>(out var ps))ps.enabled=false;
 if(x.name.StartsWith("PathMarker")||x.name.StartsWith("Ocean")||x.name=="PineTree"||x.name=="PalmTree"||x.name=="Pilot"||x.name.StartsWith("Lake"))x.gameObject.SetActive(false);
 if(x.parent==station.transform.parent&&x!=t.transform||x.name=="Campfire"||x.name=="Researcher"){
 x.position=G(x.position.x,x.position.z)+Vector3.up*(x.GetComponent<Collectible>()?1.05f:0);
 }
 }
 station.transform.position=G(0,-130);station.transform.rotation=Quaternion.Euler(0,12,0);
 var box=station.GetComponent<BoxCollider>();box.size=new Vector3(15,3,3);box.center=Vector3.up*1.5f;
 foreach(var o in station.PartVisuals)if(o)o.transform.localScale=Vector3.one*.01f;
 var plane=station.transform.Find("Aircraft");Log("Plane "+plane+" at "+station.transform.position);
 foreach(var child in p.GetComponentsInChildren<Renderer>(true)){Log("Hid "+child.name);child.enabled=false;if(child.name=="TEST_CUBE_REMOVE_ME")child.gameObject.SetActive(false);}
 var seedItems=all.Where(x=>x.GetComponent<GlowingSeed>()).OrderBy(x=>x.position.z).ToArray();
 var partItems=all.Where(x=>x.GetComponent<AircraftPart>()).OrderBy(x=>x.position.z).ToArray();
 seedItems[0].position=G(-5,-116)+Vector3.up;
 seedItems[1].position=G(-8,-89)+Vector3.up;
 partItems[0].position=G(9,-103)+Vector3.up;
 Log("Types "+string.Join(",",partItems.Select(x=>x.GetComponent<AircraftPart>().PartType)));
 var cc=p.GetComponent<CharacterController>();cc.enabled=false;
 p.transform.position=G(8,-142)+Vector3.up*.12f;p.transform.rotation=Quaternion.Euler(0,-44,0);cc.enabled=true;
 cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.74f,.86f,.94f);cam.farClipPlane=500;cam.nearClipPlane=.06f;cam.fieldOfView=60;
 var sun=new GameObject("Trade wind sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.LookRotation(new Vector3(.53f,-.55f,-.84f));sun.color=new Color(1,.91f,.74f);sun.intensity=1.22f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.8f;
 RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.67f,.78f,.93f);RenderSettings.ambientEquatorColor=new Color(.54f,.61f,.63f);RenderSettings.ambientGroundColor=new Color(.39f,.34f,.24f);
 RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0062f;RenderSettings.fogColor=new Color(.76f,.84f,.82f);
 Get<GameManager>().gameObject.AddComponent<CoastUI>();

 var palm=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IslandZero/Models/PalmTree.glb");
 var tree=Object.Instantiate(palm);var rs=tree.GetComponentsInChildren<Renderer>();var bounds=rs[0].bounds;
 foreach(var r in rs)bounds.Encapsulate(r.bounds);
 var parts=tree.GetComponentsInChildren<MeshFilter>();
 var leaves=rs[0].sharedMaterial;
 var stone=Lit(new Color(.34f,.36f,.31f));
 var grass=new[]{Lit(new Color(.36f,.53f,.13f)),Lit(new Color(.57f,.67f,.19f)),Lit(new Color(.18f,.37f,.09f))};
 foreach(var m in grass)m.SetFloat("_Cull",0);
 float R(float a,float b)=>Random.Range(a,b);
 for(int a=-4;a<4;a++)for(int b=-4;b<4;b++){
 var batch=new List<CombineInstance>();
 for(int k=0;k<27;k++){
 float x=(a+Random.value)*40,z=(b+Random.value)*40,r=Sqrt(x*x+z*z);
 if(r>143||r<50||Abs(x)<6||Abs(x)<24&&z< -110||r>119&&Random.value<.79f)continue;
 var pos=G(x,z)-Vector3.up*.25f;
 var mat=Matrix4x4.TRS(pos,Quaternion.Euler(R(-6,6),R(0,360),R(-7,7)),Vector3.one*R(6,15)/bounds.size.y)*Matrix4x4.Translate(-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z));
 foreach(var f in parts)batch.Add(new CombineInstance{mesh=f.sharedMesh,transform=mat*f.transform.localToWorldMatrix});
 if(k%6==0)Shape(PrimitiveType.Sphere,pos,new Vector3(R(2,5),R(1,3),R(2,5)),stone);
 }
 void Put(Mesh mesh,Material m,string name){
 var obj=new GameObject(name);obj.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=m;
 if(name=="Grass"){renderer.shadowCastingMode=ShadowCastingMode.Off;var lod=obj.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.68f,new Renderer[]{renderer})});lod.RecalculateBounds();}
 }
 if(batch.Count>0){var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(batch.ToArray());Put(mesh,leaves,"Grove");}
 var vertices=new List<Vector3>();var indices=new List<int>();
 for(int k=0;k<1550;k++){
 float x=(a+Random.value)*40,z=(b+Random.value)*40;
 if(x*x+z*z>15800||Abs(x-5*Sin(z*.09f))<2||N(x*.19f,z*.19f)<.39f)continue;
 var basePos=G(x,z)-Vector3.up*.07f;
 for(int q=0;q<6;q++){
 var v=basePos+new Vector3(R(-.23f,.23f),0,R(-.23f,.23f));var dir=Quaternion.Euler(0,R(0,360),0);
 int id=vertices.Count;vertices.Add(v);vertices.Add(v+dir*Vector3.right*.085f);vertices.Add(v+Vector3.up*R(.18f,.52f)+dir*Vector3.forward*.23f);indices.Add(id);indices.Add(id+1);indices.Add(id+2);
 }}
 if(vertices.Count>0){var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();Put(mesh,grass[Random.Range(0,3)],"Grass");}
 }
 var bushes=new List<CombineInstance>();
 var blade=new Mesh();
 blade.vertices=new[]{Vector3.zero,new Vector3(-.18f,.38f,.38f),new Vector3(.18f,.38f,.38f),new Vector3(-.15f,.48f,.76f),new Vector3(.15f,.48f,.76f),new Vector3(0,.36f,1.15f)};
 blade.triangles=new[]{0,1,2,1,3,2,2,3,4,3,5,4};blade.RecalculateNormals();
 for(int i=0;i<180;i++){
 float x=R(-45,45),z=R(-133,-95);
 if(Abs(x)<8||Abs(x)<15&&z< -119||x*x+z*z>143*143)continue;
 var pos=G(x,z);
 if(i%5==0)Shape(PrimitiveType.Sphere,pos,new Vector3(R(1,4),R(.8f,2.5f),R(1,3)),stone);
 for(int j=0;j<19;j++)bushes.Add(new CombineInstance{mesh=blade,transform=Matrix4x4.TRS(pos,Quaternion.Euler(R(-49,10),j*137,0),Vector3.one*R(.55f,2.3f))});
 }
 var under=new GameObject("Coastal undergrowth");var foliage=new Mesh();foliage.CombineMeshes(bushes.ToArray());under.AddComponent<MeshFilter>().sharedMesh=foliage;under.AddComponent<MeshRenderer>().sharedMaterial=grass[0];
 foreach(var anchor in new[]{new Vector2(13,-123),new Vector2(17,-128),new Vector2(-16,-129),new Vector2(-19,-124),new Vector2(21,-120),new Vector2(8,-115),new Vector2(-10,-112)}){
 var x=new GameObject("Shore palm");Object.Instantiate(palm,x.transform,false);x.transform.position=G(anchor.x,anchor.y)-Vector3.up*.4f;x.transform.localScale=Vector3.one*R(7,11)/bounds.size.y;x.transform.rotation=Quaternion.Euler(0,R(0,360),0);x.transform.position-=x.transform.rotation*(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*x.transform.localScale.x);
 }
 for(int i=0;i<54;i++){
 float angle=R(0,6.28f),radius=R(150,163);
 Shape(PrimitiveType.Sphere,new Vector3(Cos(angle)*radius,.09f,Sin(angle)*radius),new Vector3(R(2,7),R(1.6f,4),R(2,6)),stone);
 }
 Object.DestroyImmediate(tree);
 var crystal=Lit(new Color(.03f,.85f,.76f));crystal.EnableKeyword("_EMISSION");crystal.SetColor("_EmissionColor",new Color(.01f,.44f,.38f));
 var amber=Lit(new Color(1,.49f,.05f));
 var shrine=all.First(x=>x.name.StartsWith("SeedShrine"));
 for(int i=0;i<9;i++){
 float length=i==0?5:R(1,3.5f);var dir=Quaternion.Euler(0,i*45,0);
 var gem=Shape(PrimitiveType.Cube,shrine.position+dir*Vector3.forward*(i==0?0:2)+Vector3.up*length*.55f,new Vector3(.78f,length,.78f),crystal);
 gem.transform.rotation=dir*Quaternion.Euler(i==0?0:24,45,0);
 }
 foreach(var item in all.Select(x=>x.GetComponent<Collectible>()).Where(x=>x)){
 foreach(var r in item.GetComponentsInChildren<MeshRenderer>())r.sharedMaterial=item is GlowingSeed?crystal:amber;
 }
 Log("Items "+all.Count(x=>x.GetComponent<Collectible>())+" player "+p.transform.position);
 }
}
}


