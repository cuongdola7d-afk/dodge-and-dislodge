using System;
namespace DodgeDislodge.M0b {
 // Monotonic within one bound room. An unbound process uptime is never a room clock.
 public sealed class M0bRoomClock {
  string room="";double last;
  public double Sample(string scope,double networkTime){
   if(string.IsNullOrEmpty(scope))return networkTime;
   if(room!=scope){room=scope;last=networkTime;}
   last=Math.Max(last,networkTime);return last;
  }
  // Only fresh Bind may reset the timeline. Reconnect to the same room preserves it.
  public void BindFresh(string scope,double networkTime){room=scope;last=networkTime;}
  public void Clear(){room="";last=0;}
 }
}
