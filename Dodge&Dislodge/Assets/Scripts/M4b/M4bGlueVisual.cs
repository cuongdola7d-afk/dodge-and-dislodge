using System;
using UnityEngine;
using DodgeDislodge.M0b;
namespace DodgeDislodge.M4b {
 // One fixed pool per view, no network/physics objects and no per-frame allocation.
 public sealed class M4bGlueVisual:MonoBehaviour {
 sealed class Entry {public ulong Id;public bool SawFlight;public GameObject Bomb,Puddle;public GameObject[] Drops;public Renderer Renderer;public double End;public bool SplashEligible;}
 readonly Entry[] pool=new Entry[16];M4bGlueVisualSettings settings;MaterialPropertyBlock block;
 string scope="";bool baseline;public int SplashCount{get;private set;}
 public Vector3 FlightPosition(int i)=>pool[i]?.Bomb?pool[i].Bomb.transform.position:Vector3.zero;
 public bool FlightVisible(int i)=>pool[i]?.Bomb&&pool[i].Bomb.activeSelf;
 public bool PuddleVisible(int i)=>pool[i]?.Puddle&&pool[i].Puddle.activeSelf;
 GameObject MeshPart(string name,Mesh mesh){var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(transform,false);o.layer=gameObject.layer;o.GetComponent<MeshFilter>().sharedMesh=mesh;var r=o.GetComponent<Renderer>();r.sharedMaterial=settings.Puddle;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;o.SetActive(false);return o;}
 Entry Ensure(int i){if(pool[i]!=null)return pool[i];var e=new Entry();e.Bomb=Instantiate(settings.Grenade,transform);e.Bomb.name="Glue deterministic flight ONLY";e.Bomb.transform.localScale=Vector3.one*settings.PropScale;foreach(var t in e.Bomb.GetComponentsInChildren<Transform>(true))t.gameObject.layer=gameObject.layer;e.Bomb.SetActive(false);e.Puddle=MeshPart("Glue cosmetic puddle (hit radius unchanged)",settings.PuddleMesh);e.Renderer=e.Puddle.GetComponent<Renderer>();e.Drops=new GameObject[6];for(int j=0;j<6;j++)e.Drops[j]=MeshPart("Glue splash drop",settings.Droplet);pool[i]=e;return e;}
 public void Draw(M0bMatchSnapshot s,double game){
 settings??=Resources.Load<M4bGlueVisualSettings>("GlueVisualSettings");if(!settings)return;block??=new MaterialPropertyBlock();
 string key=s.RoomId+"/"+s.Loop.MatchGeneration+"/"+s.Round;if(scope!=key){Clear();scope=key;}
 if(s.Phase!=M0bPhase.Playing||!s.Utilities.Enabled){Clear();return;}
 block.SetVector("_Court",new Vector4(s.Utilities.Parameters.HalfWidth,s.Utilities.Parameters.HalfDepth,0,0));
 for(int i=0;i<16;i++){var z=s.Utilities.Zone(i);var e=pool[i];if(z.Id==0){if(e!=null){e.Bomb.SetActive(false);foreach(var d in e.Drops)d.SetActive(false);float fade=Mathf.Clamp01((float)(game-e.End)/Mathf.Max(.01f,settings.FadeSeconds));e.Puddle.SetActive(fade<1&&e.Id!=0);block.SetFloat("_Alpha",1-fade);e.Renderer.SetPropertyBlock(block);e.Puddle.transform.localScale=Vector3.one*(s.Utilities.Parameters.GlueRadius*(1-.08f*fade));if(fade>=1)e.Id=0;}continue;}
 e=Ensure(i);if(e.Id!=z.Id){e.Id=z.Id;e.SawFlight=false;e.SplashEligible=false;}e.End=z.ExpiresAt;
 bool flight=z.Released&&game>=z.ReleaseAt&&game<z.ImpactAt;e.Bomb.SetActive(flight);if(flight){e.SawFlight=true;var rot=M4bGlueTrajectory.Rotation(z.Aim,(float)((game-z.ReleaseAt)*210));e.Bomb.transform.SetPositionAndRotation(M4bGlueTrajectory.At(z,game)-rot*Vector3.up*(.378f*settings.PropScale),rot);}
 bool active=z.Active(game);e.Puddle.SetActive(active);if(active){if(e.SawFlight){SplashCount++;e.SawFlight=false;e.SplashEligible=true;}float age=(float)(game-z.ImpactAt);e.Puddle.transform.position=z.Center+Vector3.up*settings.FloorLift;e.Puddle.transform.localScale=Vector3.one*(s.Utilities.Parameters.GlueRadius*Mathf.Lerp(.85f,1,Mathf.SmoothStep(0,1,age/.12f)));block.SetFloat("_Age",age);block.SetFloat("_Alpha",1);e.Renderer.SetPropertyBlock(block);}
 for(int j=0;j<6;j++){float age=(float)(game-z.ImpactAt);bool splash=e.SplashEligible&&baseline&&active&&age>=0&&age<settings.SplashSeconds; // late reconstruction must not replay splash
 if(!baseline||e.Id!=z.Id)splash=false;
 e.Drops[j].SetActive(splash);if(splash){float t=age/settings.SplashSeconds,a=j*2*Mathf.PI/6;var reach=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(.35f+.10f*(j%3));e.Drops[j].transform.position=z.Center+reach*Mathf.SmoothStep(0,1,t)+Vector3.up*(settings.FloorLift+4*t*(1-t)*(.20f+.035f*j));e.Drops[j].transform.localScale=new Vector3(.075f,.11f,.075f)*(1-.7f*t);}}
 }
 baseline=true;
 }
 public void Clear(){baseline=false;foreach(var e in pool)if(e!=null){e.Id=0;e.SawFlight=false;e.Bomb.SetActive(false);e.Puddle.SetActive(false);foreach(var d in e.Drops)d.SetActive(false);}}
 void OnDisable()=>Clear();
 }
}
