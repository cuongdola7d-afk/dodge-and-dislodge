using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Unity.Netcode;
using Unity.Collections;
using DodgeDislodge.M0b;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
namespace DodgeDislodge.Editor {
 public static class MaleRagdollDynamicsChecks {
  [Serializable] public class Sample {public string direction;public float speed,age,travel,modelTravel,rootHorizontalError,readerError,jointAnchorError;public int parts,wireBytes;public Vector3 initialVelocity,torso,velocity,modelPosition;public M3Bone[] pose;}
  public static void Run(){
   var settings=AssetDatabase.LoadAssetAtPath<M3Settings>(M3ProjectTools.SettingsPath);var move=AssetDatabase.LoadAssetAtPath<M1MovementSettings>(M1ProjectTools.SettingsPath);var config=Resources.Load<M3ModelSettings>("MaleRagdollVisualSettings");var rows=new List<Sample>();
   foreach(var pair in new[]{("Front",Vector3.back),("Back",Vector3.forward),("Left",Vector3.right),("Right",Vector3.left)})foreach(float speed in new[]{12f,17f,22f}){
    var m=M0bMatchRules.Create("ragdoll-physics-audit","A",0);m.Phase=M0bPhase.Playing;m.Left.Hp=2;M3Rules.Ensure(ref m,settings,0);
    var body=m.Bodies.Left;body.Motion=M1MovementRules.Create(move,"ragdoll-physics-audit","A",0,0);body.Motion.Feet=Vector3.zero;body.Motion.Aim=Vector3.forward;body.Motion.BodyGeneration=body.Generation;m.Bodies.Left=body;
    M3Rules.BeginHit(ref m,0,1,Vector3.up*1.1f-pair.Item2*.45f,pair.Item2*speed,0);body=m.Bodies.Left;
    using(var rig=new M3PhysicsRig(body,m.Bodies.Parameters,50,30,null,true))using(var reader=new M3PhysicsRig(body,m.Bodies.Parameters,50,30,null,false))using(var model=new M3ModelVisual(config,body,null)){
     var initial=body.Torso;model.Present(body,50,30,null,false);var origin=model.Root.transform.position;int bytes;
     using(var w=new FastBufferWriter(16384,Allocator.Temp)){w.WriteValueSafe(m);bytes=w.Length;using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadValueSafe(out M0bMatchSnapshot copy);if(!copy.Equals(m))throw new Exception("physics audit wire mismatch");}}
     int steps=Mathf.RoundToInt(2.4f/settings.PhysicsStep);
     for(int step=0;step<=steps;step++){
      if(step>0){rig.Step(ref body,m.Bodies.Parameters,settings.PhysicsStep);body.SimulatedSeconds+=settings.PhysicsStep;}
      if(step%6!=0)continue;reader.Load(body);model.Present(body,50,30,null,false);
      float error=0,jointError=0;for(int i=0;i<rig.Parts.Length;i++){error=Mathf.Max(error,Vector3.Distance(reader.Parts[i].position,body.Bone(i).Position));var j=rig.Parts[i].GetComponent<ConfigurableJoint>();if(j)jointError=Mathf.Max(jointError,Vector3.Distance(j.transform.TransformPoint(j.anchor),j.connectedBody.transform.TransformPoint(j.connectedAnchor)));}
      var physicalRoot=body.Torso.Position-body.Torso.Rotation*M3Rules.Offset(0);var delta=model.Root.transform.position-physicalRoot;delta.y=0;
      rows.Add(new Sample{direction=pair.Item1,speed=speed,age=step*settings.PhysicsStep,parts=rig.Parts.Length,wireBytes=bytes,initialVelocity=initial.Velocity,torso=body.Torso.Position,velocity=body.Torso.Velocity,modelPosition=model.Root.transform.position,travel=Vector3.ProjectOnPlane(body.Torso.Position-initial.Position,Vector3.up).magnitude,modelTravel=Vector3.ProjectOnPlane(model.Root.transform.position-origin,Vector3.up).magnitude,rootHorizontalError=delta.magnitude,readerError=error,jointAnchorError=jointError,pose=Enumerable.Range(0,rig.Parts.Length).Select(body.Bone).ToArray()});
     }
    }
   }
   Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"dynamics_audit.jsonl"),rows.Select(JsonUtility.ToJson));Debug.Log("RAGDOLL_DYNAMICS_AUDIT_COMPLETE samples="+rows.Count);
  }
 }
}
