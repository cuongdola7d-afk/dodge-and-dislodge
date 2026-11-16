using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
namespace DodgeDislodge.M1 {
 // Opt-in presentation experiment. No input polling, animation or gameplay writes.
 public sealed class M1ToyLook:MonoBehaviour {
  public static M1ToyLookSettings Settings {get;private set;}
  public static bool MaterialsEnabled {get;private set;}
  public static bool LightingEnabled {get;private set;}
  static M1ToyLook instance;
  static M1ToyLookSettings presentationLighting;
  Light key;Quaternion rotation;Color color;float intensity,strength,bias,normalBias;LightShadows shadows;
  AmbientMode ambientMode;Color sky,equator,ground;DefaultReflectionMode reflectionMode;Texture reflection;float reflectionIntensity;
  bool captured,applied;
  Texture originalCookie;Vector3 originalPosition;Vector2 originalCookieSize,originalCookieOffset;
  bool originalPipelineBias;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  static void Boot(){
   presentationLighting=null;
   Settings=Resources.Load<M1ToyLookSettings>("MaleToyLookSettings");if(!Settings)return;
   string mode=DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-look","");
   MaterialsEnabled=mode=="toy"||mode=="materials"||(mode==""&&Settings.EnableMaterials);
   LightingEnabled=mode=="toy"||(mode==""&&Settings.EnableLighting);
   instance=new GameObject("Male toy look trial - presentation only").AddComponent<M1ToyLook>();DontDestroyOnLoad(instance.gameObject);
   SceneManager.sceneLoaded+=instance.Loaded;
  }
  void Loaded(Scene scene,LoadSceneMode mode){
   // Single scene loading already replaced RenderSettings. Do not restore the old
   // scene's environment over the new scene before capturing its baseline.
   if(mode==LoadSceneMode.Additive&&captured){ApplyLighting();return;}
   applied=false;captured=false;ApplyLighting();
  }
  public static void SetTrial(bool materials,bool lighting){MaterialsEnabled=materials;LightingEnabled=lighting;if(instance)instance.ApplyLighting();foreach(var b in UnityEngine.Object.FindObjectsByType<M1ToyLookBinding>(FindObjectsInactive.Include,FindObjectsSortMode.None))b.Refresh();}
  public static void SetPresentationLighting(M1ToyLookSettings lighting){presentationLighting=lighting;if(instance){instance.Restore();instance.ApplyLighting();}}
  // Source material behind whatever a renderer shows now (undoes Low/High replacement, then the toy trial swap).
  public static Material Source(Material material){
   material=DodgeDislodge.M6b.M6bGraphics.Unresolve(material);var s=Settings;
   if(s&&material){int i=Array.IndexOf(s.Trial,material);if(i>=0&&i<s.Originals.Length)return s.Originals[i];}
   return material;
  }
  // How a source material is presented now: toy trial swap (when enabled), then the current Low/High replacement.
  public static Material Present(Material material){
   var s=Settings;if(s&&material&&MaterialsEnabled){int i=Array.IndexOf(s.Originals,material);if(i>=0&&i<s.Trial.Length)material=s.Trial[i];}
   return DodgeDislodge.M6b.M6bGraphics.Resolve(material);
  }
  public static void Attach(GameObject root){if(!root||!Settings)return;var b=root.GetComponent<M1ToyLookBinding>();if(!b)b=root.AddComponent<M1ToyLookBinding>();b.Refresh();}
  void ApplyLighting(){
   if(!LightingEnabled){Restore();return;}if(!key){captured=false;applied=false;}if(applied)return;
   if(!captured){key=RenderSettings.sun;if(!key)key=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional&&l.enabled&&l.name!=DodgeDislodge.M6b.M6bGraphics.FillLightName);if(!key)return;
    rotation=key.transform.rotation;color=key.color;intensity=key.intensity;shadows=key.shadows;strength=key.shadowStrength;bias=key.shadowBias;normalBias=key.shadowNormalBias;
    ambientMode=RenderSettings.ambientMode;sky=RenderSettings.ambientSkyColor;equator=RenderSettings.ambientEquatorColor;ground=RenderSettings.ambientGroundColor;reflectionMode=RenderSettings.defaultReflectionMode;reflection=RenderSettings.customReflectionTexture;reflectionIntensity=RenderSettings.reflectionIntensity;
    originalCookie=key.cookie;originalPosition=key.transform.position;var data=key.GetUniversalAdditionalLightData();originalCookieSize=data.lightCookieSize;originalCookieOffset=data.lightCookieOffset;originalPipelineBias=data.usePipelineSettings;captured=true;
   }
   // Scene lighting and approved character material mapping share one lighting owner.
   // Other scenes keep the original ToyLook settings; no second LateUpdate light writer.
   var local=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();var lighting=presentationLighting?presentationLighting:local&&local.LightingOverride?local.LightingOverride:Settings;
   ApplyEnvironment(lighting,key);applied=true;
  }
  public static void ApplyEnvironment(M1ToyLookSettings lighting,Light sun){
   sun.transform.rotation=Quaternion.Euler(lighting.KeyEuler);sun.color=lighting.KeyColor;sun.intensity=lighting.KeyIntensity;sun.shadows=LightShadows.Soft;sun.shadowStrength=lighting.ShadowStrength;sun.shadowBias=lighting.ShadowBias;sun.shadowNormalBias=lighting.ShadowNormalBias;
   sun.cookie=lighting.WindowCookie;if(lighting.WindowCookie)sun.transform.position=lighting.CookieOrigin;
   var data=sun.GetUniversalAdditionalLightData();data.lightCookieSize=lighting.CookieSize;data.lightCookieOffset=lighting.CookieOffset;data.usePipelineSettings=!lighting.CustomShadowBias;
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=lighting.Sky;RenderSettings.ambientEquatorColor=lighting.Equator;RenderSettings.ambientGroundColor=lighting.Ground;
   RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=lighting.Reflection;RenderSettings.reflectionIntensity=lighting.ReflectionIntensity;
  }
  void Restore(){if(!applied)return;if(key){key.transform.rotation=rotation;key.transform.position=originalPosition;key.cookie=originalCookie;var data=key.GetUniversalAdditionalLightData();data.lightCookieSize=originalCookieSize;data.lightCookieOffset=originalCookieOffset;data.usePipelineSettings=originalPipelineBias;key.color=color;key.intensity=intensity;key.shadows=shadows;key.shadowStrength=strength;key.shadowBias=bias;key.shadowNormalBias=normalBias;}RenderSettings.ambientMode=ambientMode;RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;RenderSettings.defaultReflectionMode=reflectionMode;RenderSettings.customReflectionTexture=reflection;RenderSettings.reflectionIntensity=reflectionIntensity;applied=false;}
  void OnDestroy(){SceneManager.sceneLoaded-=Loaded;Restore();if(instance==this)instance=null;}
 }
 // Re-derives every renderer's materials from what it shows NOW (hair, outfit and accessory renderers are created and
 // re-dressed after this binding exists). A snapshot taken at creation would put a previous cosmetic's materials back
 // on the next Low/High change. Material property blocks used by tint systems are preserved.
 public sealed class M1ToyLookBinding:MonoBehaviour {
  bool? applied;int qualityRevision=-1;
  void OnEnable(){Refresh();}
  public void Refresh(){bool enabled=M1ToyLook.MaterialsEnabled;int revision=DodgeDislodge.M6b.M6bGraphics.Revision;if(applied==enabled&&qualityRevision==revision)return;
   foreach(var r in GetComponentsInChildren<Renderer>(true)){var current=r.sharedMaterials;var next=new Material[current.Length];bool changed=false;
    for(int i=0;i<current.Length;i++){next[i]=M1ToyLook.Present(M1ToyLook.Source(current[i]));changed|=next[i]!=current[i];}
    if(changed)r.sharedMaterials=next;}
   applied=enabled;qualityRevision=revision;
  }
 }
}
