using System.Linq;
using DodgeDislodge.M0b;
using DodgeDislodge.M3;
using UnityEngine;
namespace DodgeDislodge.M1 {
 public sealed partial class M1CharacterVisual {
  M3VisualPose bodyReturn;Transform[] bodyReturnBones;string bodyReturnRoom;ulong bodyReturnGeneration;float bodyReturnAge,bodyReturnSeconds;
  public bool ReturningFromBody=>bodyReturn!=null;
  public void ReceiveBodyReturn(M3VisualPose pose,string bodyRoom,ulong bodyGeneration,float seconds){
   if(!Character||seconds<=0)return;
   var names=Character.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
   if(pose.Names.Any(n=>!names.ContainsKey(n)))return;
   bodyReturn=pose;bodyReturnBones=pose.Names.Select(n=>names[n]).ToArray();bodyReturnRoom=bodyRoom;bodyReturnGeneration=bodyGeneration;bodyReturnAge=0;bodyReturnSeconds=seconds;
  }
  void BlendBodyReturn(M0bMatchState match,M1MovementSnapshot s,bool paused,float dt){
   if(bodyReturn==null)return;
   if(!match||match.Snapshot.RoomId.ToString()!=bodyReturnRoom||s.BodyGeneration!=bodyReturnGeneration){ClearBodyReturn();return;}
   if(!paused)bodyReturnAge+=Mathf.Min(.05f,dt);
   float fraction=Mathf.Clamp01(bodyReturnAge/bodyReturnSeconds);bodyReturn.Apply(Character.transform,bodyReturnBones,Mathf.SmoothStep(0,1,fraction));if(fraction>=1)ClearBodyReturn();
  }
  void ClearBodyReturn(){bodyReturn=null;bodyReturnBones=null;}
 }
}
