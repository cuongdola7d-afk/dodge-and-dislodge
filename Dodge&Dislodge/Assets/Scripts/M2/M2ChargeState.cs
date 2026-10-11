using System;
using DodgeDislodge.M0d;
namespace DodgeDislodge.M2 {
 // A press belongs to the context in which it started. Rejected/cancelled holds
 // must be released before they can start again; release never queues a throw.
 public sealed class M2ChargeState {
  public bool Active{get;private set;}
  public M0dShotKind Kind{get;private set;}
  public float Seconds{get;private set;}
  public ulong Generation{get;private set;}
  public string LastTransition{get;private set;}="Idle";
  public event Action<string> Transition;
  bool _blockedLow,_blockedHigh;
  void Report(string value){LastTransition=value;Transition?.Invoke(value);}
  public void FenceHeldButtons(bool low,bool high) { _blockedLow|=low;_blockedHigh|=high; }
  public void Cancel(string reason="Cancelled") {
   if(!Active)return;
   if(Kind==M0dShotKind.Low)_blockedLow=true;else _blockedHigh=true;
   Active=false;Seconds=0;Report("CANCEL reason="+reason);
  }
  public bool Update(bool low,bool high,bool pressLow,bool pressHigh,bool cancel,
   bool inputValid,bool canThrow,bool paused,bool held,ulong generation,float dt,float fullSeconds,
   out M0dShotKind kind,out float charge,string inputReason="InputBlocked",string actionReason="InvalidStance") {
   kind=default;charge=0;
   if(!low)_blockedLow=false;if(!high)_blockedHigh=false;
   if(Active&&(!held||Generation!=generation||cancel||!inputValid||!canThrow)) {
    Cancel(!inputValid?inputReason:!held?"NotOwnHeldPlaying":Generation!=generation?"GenerationChanged":cancel?"R":actionReason);
    return false;
   }
   if(Active) {
    bool down=Kind==M0dShotKind.Low?low:high;
    if(!down) {
     kind=Kind;charge=Seconds;Active=false;Seconds=0;
     Report("RELEASE "+kind+" seconds="+charge.ToString("F3")+" result="+(paused?"cancelled:Paused":"throw"));
     return !paused&&inputValid&&canThrow&&held;
    }
    if(!paused)Seconds=Math.Min(fullSeconds,Seconds+Math.Max(0,dt));
    return false;
   }
   bool attemptLow=pressLow&&low,attemptHigh=pressHigh&&high;
   if(!attemptLow&&!attemptHigh)return false;
   string reason=!inputValid?inputReason:!held?"NotOwnHeldPlaying":paused?"Paused":
     !canThrow?actionReason:cancel?"R":(attemptLow&&_blockedLow||!attemptLow&&_blockedHigh)?"ReleaseRequired":null;
   if(reason!=null) {
    if(attemptLow)_blockedLow=true;if(attemptHigh)_blockedHigh=true;
    Report("START rejected reason="+reason);return false;
   }
   Kind=attemptLow?M0dShotKind.Low:M0dShotKind.High;Active=true;Generation=generation;Seconds=0;
   Report("START accepted "+Kind+" generation="+generation);return false;
  }
 }
}
