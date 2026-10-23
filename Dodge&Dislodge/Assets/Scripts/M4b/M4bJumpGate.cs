using DodgeDislodge.M0b;using DodgeDislodge.M1;
namespace DodgeDislodge.M4b {
 public sealed class M4bJumpGate {
 public bool Pending{get;private set;}public bool Approved{get;private set;}
 string room,auth;int slot,round;ulong ticket,match,body,input,epoch,authority;double expires,started;
 public void Begin(M0bMatchSnapshot s,int player,ulong seq,ulong recoveryEpoch,ulong owner,double now){
 room=s.RoomId.ToString();slot=player;auth=s.Slot(player).AuthenticationId.ToString();round=s.Round;match=s.Loop.MatchGeneration;
 body=s.Bodies.Body(player).Generation;input=s.Bodies.Body(player).InputGeneration;epoch=recoveryEpoch;authority=owner;ticket=seq;started=now;expires=now+1;
 Pending=true;Approved=false;
 }
 bool Current(M0bMatchSnapshot s,ulong recoveryEpoch,ulong owner,double now)=>now<=expires&&epoch==recoveryEpoch&&authority==owner&&M4bRules.Current(s,room,match,round,body,input,slot)&&s.Slot(slot).AuthenticationId.ToString()==auth;
 public bool Decide(ulong seq,bool allowed,M0bMatchSnapshot s,ulong recoveryEpoch,ulong owner,double now){
 if(!Pending||seq!=ticket)return false;if(!Current(s,recoveryEpoch,owner,now)){Cancel();return false;}
 Pending=false;Approved=allowed;return true;
 }
 public bool Consume(M0bMatchSnapshot s,ulong recoveryEpoch,ulong owner,double now,M1MovementSnapshot motion,bool inputAllowed,double game){
 if(!inputAllowed||!Current(s,recoveryEpoch,owner,now)){Cancel();return false;}
 if(!Approved)return false;Approved=false;return M4bRules.JumpAllowed(s,slot,motion,game);
 }
 public void Cancel(){Pending=false;Approved=false;}
 // Read-only local leg response while authority decides. Never approves movement.
 public bool TryPreview(M0bMatchSnapshot s,ulong recoveryEpoch,ulong owner,double now,M1MovementSnapshot motion,bool inputAllowed,double game,out float age){
 age=0;if((!Pending&&!Approved)||!inputAllowed||!Current(s,recoveryEpoch,owner,now)||!M4bRules.JumpAllowed(s,slot,motion,game))return false;
 age=(float)System.Math.Max(0,now-started);return true;
 }
 }
}
