using System;
using System.IO;
using System.Linq;
using UnityEngine;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
namespace DodgeDislodge.Editor {
 public static class OutfitPoseAudit {
  [Serializable] class Pose {public string label;public string[] names;public Vector3[] positions;public Quaternion[] rotations;public Vector3 rootPosition;public Quaternion rootRotation;}
  public static void Save(GameObject root,string label){
   var body=root.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name.Contains("Body"));
   var p=new Pose{label=label,names=body.bones.Select(b=>b.name).ToArray(),positions=body.bones.Select(b=>root.transform.InverseTransformPoint(b.position)).ToArray(),rotations=body.bones.Select(b=>Quaternion.Inverse(root.transform.rotation)*b.rotation).ToArray(),rootPosition=root.transform.position,rootRotation=root.transform.rotation};
   Directory.CreateDirectory("Temp/OutfitPoses");File.WriteAllText("Temp/OutfitPoses/"+label+".json",JsonUtility.ToJson(p));
  }
 }
}
