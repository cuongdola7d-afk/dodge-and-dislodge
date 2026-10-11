namespace DodgeDislodge.M4b {
 // Hotkeys held across focus/menu/body/recovery must be released; a fresh press is accepted immediately.
 public sealed class M4bInputGate {
 bool fenced=true;
 public void Fence()=>fenced=true;
 public int Sample(bool allowed,bool q,bool e,bool pressQ,bool pressE){
 if(!allowed){fenced=true;return -1;}
 if(fenced&&!q&&!e)fenced=false;
 if(fenced)return -1;
 return pressQ&&q?0:pressE&&e?1:-1;
 }
 }

 // Movement keys held at heal start stay fenced until release, including after completion.
 public sealed class M4bHealInputFence {
 int held;
 public void Block(int currentlyHeld){held|=currentlyHeld;}
 public int Sample(int currentlyHeld,bool observeRelease=true){if(observeRelease)held&=currentlyHeld;return currentlyHeld&~held;}
 public bool IsBlocked(int key)=>(held&key)!=0;
 }
}
