using System;using UnityEngine;using UnityEditor;using DodgeDislodge.M1;using DodgeDislodge.M3;using DodgeDislodge.M4c;
namespace DodgeDislodge.Editor {
 public static class M4cNativeChecks {
 public static void Run(){
 var config=AssetDatabase.LoadAssetAtPath<M3Settings>(M3ProjectTools.SettingsPath);var movement=AssetDatabase.LoadAssetAtPath<M1MovementSettings>(M1ProjectTools.SettingsPath);var arena=AssetDatabase.LoadAssetAtPath<M4cSettings>(M4cProjectTools.SettingsPath).Capture();
 arena.Stage=1;arena.HalfWidth*=Mathf.Sqrt(arena.FirstArea);arena.HalfDepth*=Mathf.Sqrt(arena.FirstArea);
 var body=new M3Body{Enabled=true,Slot=0,Generation=1,Phase=M3Phase.Ragdoll,Deadline=99,Motion=M1MovementRules.Create(movement,"native-floor","A",0,0)};
 body.Motion.BodyGeneration=1;body.Motion.Feet=new Vector3(-11,0,0);body.SafeFeet=M4cFloor.Safe(arena,0);M3Rules.Layout(ref body,body.Motion.Feet,Quaternion.identity,Vector3.zero,Vector3.zero);
 M3PhysicsRig rig=new M3PhysicsRig(body,M3Parameters.From(config),12,8,null,true);
 try{rig.SetFloor(arena.InitialWidth,arena.InitialDepth);Physics.SyncTransforms();var physics=rig.Scene.GetPhysicsScene();
 if(!physics.Raycast(new Vector3(-11,5,3),Vector3.down,out var hit,7)||!physics.Raycast(new Vector3(-3,5,3),Vector3.down,out hit,7))throw new Exception("M4c native private floor raycast");
 M3Simulation.Advance(ref body,M3Parameters.From(config),movement,ref rig,1,12,8,null,false,arena);
 if(body.Torso.Position.y<-.3f||body.Phase!=M3Phase.Ragdoll||!rig.VisualsMatch(body))throw new Exception("M4c native ragdoll ghost floor/renderer");
 body.Phase=M3Phase.Falling;body.Deadline=body.SimulatedSeconds+3;body.SafeFeet=M4cFloor.Safe(arena,0);body.SimulatedSeconds=body.LastGameplayClock=10;body.Deadline=13;body.Motion.Feet=body.SafeFeet;
 M3Rules.Layout(ref body,new Vector3(-11,3,0),Quaternion.identity,new Vector3(0,-1,0),Vector3.zero);rig.Load(body);ulong generation=body.Generation;
 M3Simulation.Advance(ref body,M3Parameters.From(config),movement,ref rig,.02f,12,8,null,false,arena);
 if(!M4cFloor.Contains(arena,body.Torso.Position)||body.Generation!=generation||body.Deadline!=13||body.Torso.Position.y<3)throw new Exception("M4c falling body safe retarget preserves phase/time/y");
 Debug.Log("[M4c] NATIVE OFFLINE PASS private PhysX actual full physical floor rays in safe/danger, ragdoll remains supported, six renderer poses; NOT Cloud/GUI.");
 }finally{rig.Dispose();}
 }
 }
}
