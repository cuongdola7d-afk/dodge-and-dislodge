using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M1;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEditor;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  [Serializable]class ArmSurface {public string sample;public Vector3[] points;public int[] triangles;}
  static void CompactArmPoseEvidence(){
   var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath));var v=go.GetComponent<M1CharacterVisual>();v.enabled=false;v.Character.gameObject.SetActive(true);v.Character.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
   foreach(var t in v.Character.GetComponentsInChildren<Transform>(true))t.gameObject.layer=29;
   var camera=new GameObject("TEST exact phase front camera").AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=1.25f;camera.aspect=16f/9;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.65f,.7f,.71f);camera.cullingMask=1<<29;camera.transform.SetPositionAndRotation(new Vector3(0,1,3),Quaternion.LookRotation(Vector3.back));
   var body=v.Character.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name.Contains("Body"));var head=body.bones.First(t=>t.name=="Head");var mesh=new Mesh();var source=body.sharedMesh;var weights=source.boneWeights;var bones=body.bones;
   bool RigidHead(int i)=>bones[weights[i].boneIndex0]==head&&weights[i].weight0>.999f;
   int slot=Array.FindIndex(body.sharedMaterials,m=>m.name.Contains("Turquoise"));var tr=source.GetTriangles(slot);var triangles=Enumerable.Range(0,tr.Length/3).Where(i=>RigidHead(tr[i*3])&&RigidHead(tr[i*3+1])&&RigidHead(tr[i*3+2])).SelectMany(i=>new[]{tr[i*3],tr[i*3+1],tr[i*3+2]}).ToArray();
   var armIndices=Enumerable.Range(0,source.vertexCount).Where(i=>weights[i].weight0>.5f&&(bones[weights[i].boneIndex0].name.StartsWith("UpperArm.")||bones[weights[i].boneIndex0].name.StartsWith("ForeArm.")||bones[weights[i].boneIndex0].name.StartsWith("Hand."))).ToArray();
   string folder=Path.Combine(M1MaleIntegrationTools.Evidence,"MatchedPhase");Directory.CreateDirectory(folder);
   using(var output=new StreamWriter(Path.Combine(M1MaleIntegrationTools.Evidence,"arm_surface.jsonl"))){
    void Correct(float amount){typeof(M1CharacterVisual).GetMethod("ConfigureSkins",F).Invoke(v,null);typeof(M1CharacterVisual).GetMethod("ConfigureGrip",F).Invoke(v,null);foreach(string name in new[]{"leftArm","rightArm"}){var arm=typeof(M1CharacterVisual).GetField(name,F).GetValue(v);typeof(M1CharacterVisual).GetMethod("ClearLocomotionArm",F).Invoke(v,new object[]{arm,amount});}}
    bool first=true;
    void Surface(string name){body.BakeMesh(mesh);var vertices=mesh.vertices;Vector3 P(int i)=>head.InverseTransformPoint(body.transform.TransformPoint(vertices[i]));
     if(first){output.WriteLine(JsonUtility.ToJson(new ArmSurface{sample="torso",points=Enumerable.Range(0,vertices.Length).Select(P).ToArray(),triangles=triangles}));first=false;}
     // Exclude only the proximal 60% of upper arm: the attachment seam is intentional.
     var points=armIndices.Where(i=>{var bone=bones[weights[i].boneIndex0];if(!bone.name.StartsWith("UpperArm."))return true;var fore=bones.First(b=>b.name==bone.name.Replace("UpperArm.","ForeArm."));var p=body.transform.TransformPoint(vertices[i]);return Vector3.Dot(p-bone.position,(fore.position-bone.position).normalized)>Vector3.Distance(bone.position,fore.position)*.6f;}).Select(P).ToArray();
     output.WriteLine(JsonUtility.ToJson(new ArmSurface{sample=name,points=points}));
    }
    foreach(bool before in new[]{true,false})foreach(float phase in new[]{0f,.25f,.5f}){
     (RunIdleArms?RunIdleArmsTools.Clips(before):CompactRunArmsTools.Clips(before))[0].SampleAnimation(v.Character.gameObject,phase*.4f);typeof(M1CharacterVisual).GetField("compactPoleBias",F).SetValue(v,RunIdleArms?(before?.35f:.15f):.35f);Correct(RunIdleArms?1:before?0:1);
     ToyRender(camera,Path.Combine(folder,(before?"Before":"After")+"_Front_Phase"+phase.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+".png"));
    }
    foreach(var clip in (RunIdleArms?RunIdleArmsTools.Clips(false):CompactRunArmsTools.Clips(false)))for(int f=0;f<48;f++){clip.SampleAnimation(v.Character.gameObject,clip.length*f/48);typeof(M1CharacterVisual).GetField("compactPoleBias",F).SetValue(v,RunIdleArms?.15f:.35f);Correct(1);Surface(clip.name+"/"+f);}
    var graph=PlayableGraph.Create("TEST blend surface audit");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var mix=AnimationMixerPlayable.Create(graph,2);var run=AnimationClipPlayable.Create(graph,(RunIdleArms?RunIdleArmsTools.Clips(false):CompactRunArmsTools.Clips(false))[0]);var walk=AnimationClipPlayable.Create(graph,v.WalkDirections[0]);run.SetSpeed(0);walk.SetSpeed(0);graph.Connect(walk,0,mix,0);graph.Connect(run,0,mix,1);AnimationPlayableOutput.Create(graph,"TEST",v.Character).SetSourcePlayable(mix);graph.Play();
    try{foreach(float weight in new[]{0f,.25f,.5f,.75f,1f})for(int f=0;f<24;f++){walk.SetTime(v.WalkDirections[0].length*f/24);run.SetTime(.4f*f/24);mix.SetInputWeight(0,1-weight);mix.SetInputWeight(1,weight);graph.Evaluate(0);typeof(M1CharacterVisual).GetField("compactPoleBias",F).SetValue(v,RunIdleArms?Mathf.Lerp(.35f,.15f,weight):.35f);Correct(1);Surface("WalkRunBlend/"+weight+"/"+f);}}finally{graph.Destroy();}
   }
   UnityEngine.Object.Destroy(mesh);UnityEngine.Object.Destroy(camera.gameObject);UnityEngine.Object.Destroy(go);
  }
 }
}
