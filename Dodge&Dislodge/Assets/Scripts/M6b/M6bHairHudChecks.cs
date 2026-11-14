using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using DodgeDislodge.M3;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace DodgeDislodge.M6b {
 public sealed partial class M6bSessionFlowTrial {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
  readonly HashSet<string> fontObservations=new HashSet<string>();
  static Font Face(Label label)=>label.resolvedStyle.unityFontDefinition.font??label.resolvedStyle.unityFont;
  void ObserveFont(Label label,string state){
   if(label==null||!fontObservations.Add(state))return;
   Log("HUD FONT "+state+" text="+label.text+" face="+(Face(label)?Face(label).name:"null")+" style="+label.resolvedStyle.unityFontStyleAndWeight+" size="+label.resolvedStyle.fontSize+" tracking="+label.resolvedStyle.letterSpacing+" bounds="+label.worldBound);
  }
  void ObserveHairHud(){
   if(hud?.Root?.panel==null)return;
   var timer=hud.Root.Q<Label>("overlay-timer");
   if(timer!=null&&(timer.text=="3"||timer.text=="2"||timer.text=="1"))ObserveFont(timer,"countdown/"+timer.text);
   if(M2Prototype.Instance?.Charge.Active==true)ObserveFont(hud.Root.Q("charge").Q<Label>(),"CHARGE visible");
   var dash=hud.Root.Q<Label>("dash-time");if(dash!=null&&dash.text!="READY")ObserveFont(dash,"dash cooldown visible");
  }
  void VerifyHudFonts(){
   var root=hud.Root;var reference=Face(root.Q<Label>("left-score"));
   if(!reference||reference!=Resources.Load<M6bHudStyle>("HudStyle").HeadingFont||reference.name!="Baloo2-ExtraBold")throw new Exception("Runtime scoreboard reference font changed");
   var labels=new List<Label>();foreach(string id in new[]{"left-name","right-name","shrink","ball-message","dash-time","overlay-timer","player-name-0","player-name-1"})labels.Add(root.Q<Label>(id));
   labels.Add(root.Q("charge").Q<Label>());labels.AddRange(root.Query<Label>(className:"small-label").ToList());
   foreach(var label in labels){if(label==null||Face(label)!=reference||label.resolvedStyle.letterSpacing!=0||label.resolvedStyle.unityFontStyleAndWeight!=FontStyle.Normal)throw new Exception("HUD font mismatch "+label?.name);ObserveFont(label,"final/"+label.name+"/"+label.text);}
   var debug=FindAnyObjectByType<M1CharacterDebug>();if(debug&&debug.ShowHelp)throw new Exception("Rig debug help must be off by default");
   Log("RUNTIME HUD FONT SAME AS TITLE/SCORE: "+reference.name+"; debug help OFF");
  }
  bool RagdollHairCorrect(){
   var model=Match.GetComponent<M3State>();for(int slot=0;slot<2;slot++){
    var root=model.Model(slot)?.Root;if(!root)return false;var hair=root.GetComponent<M1HairPresentation>();
    var identity=c.Netcode.SpawnManager.SpawnedObjects.Values.Select(o=>o.GetComponent<DodgeDislodge.M0a.M0aCapsule>()).FirstOrDefault(x=>x&&Match.FindSlot(x.AuthenticationId)==slot);if(!identity)return false;
    string expected=ExpectedHair(identity.CharacterChoice);if(!hair||hair.ActiveId!=expected||hair.ActiveChoiceCount!=1||hair.ActiveRenderer.transform.parent!=hair.Head)return false;
    var outfit=root.GetComponent<M1OutfitPresentation>();if(!outfit||outfit.ActiveId!=ExpectedOutfit(identity.NetworkDisplayName))return false;
   }return true;
  }
  async Task RunHairHudStates(){
   await Delay(.35);VerifyHudFonts();
   var keyboard=InputSystem.AddDevice<Keyboard>("Hair HUD test keyboard");var mouse=InputSystem.AddDevice<Mouse>("Hair HUD test mouse");
   int localSlot=Match.FindSlot(c.PlayerId),receiver=Match.Snapshot.Ball.Loop.ReceiverSlot;
   try{
    await Wait(()=>!c.InputBlocked&&Application.isFocused&&LocalMove.GameplayAllowed,"hair HUD actual input gates",8);
    if(localSlot==receiver){
     double end=Time.realtimeSinceStartupAsDouble+10;
     while(!M2BallRules.CanPickup(Match.Snapshot,localSlot,LocalMove.Snapshot.Feet)){
      if(Time.realtimeSinceStartupAsDouble>end)throw new Exception("Could not walk to pickup");
      var delta=Match.Snapshot.Ball.Position-LocalMove.Snapshot.Feet;delta.y=0;var cam=Camera.main;
      var forward=Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized;var right=Vector3.ProjectOnPlane(cam.transform.right,Vector3.up).normalized;
      float x=Vector3.Dot(delta,right),y=Vector3.Dot(delta,forward);Key key=Mathf.Abs(x)>Mathf.Abs(y)?(x>0?Key.D:Key.A):(y>0?Key.W:Key.S);
      InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));await Delay(.08);
     }
     InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Delay(.35);
     InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));await Delay(.12);InputSystem.QueueStateEvent(keyboard,new KeyboardState());
     await Wait(()=>Match.Snapshot.Ball.Mode==DodgeDislodge.M0d.M0dBallMode.Held&&Match.Snapshot.Ball.Loop.HolderSlot==localSlot,"real F pickup",4);
     await Wait(()=>LocalMove.Snapshot.CanThrow,"walk decelerated to throw stance",3);
     var target=LocalMove.Snapshot.Feet+(localSlot==0?Vector3.right:Vector3.left)*10;var screen=Camera.main.WorldToScreenPoint(target);var position=new Vector2(screen.x,screen.y);
     InputSystem.QueueStateEvent(mouse,new MouseState{position=position});await Delay(.3);
     InputSystem.QueueStateEvent(mouse,new MouseState{position=position}.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
     await Wait(()=>M2Prototype.Instance.Charge.Active,"real charge press",3);await Delay(1.5);
     if(hud.Root.Q("charge").resolvedStyle.display!=DisplayStyle.Flex)throw new Exception("Charge HUD not visible");
     ObserveFont(hud.Root.Q("charge").Q<Label>(),"CHARGE visible");Log("CAPTURE CHARGE REAL HUD; hair/outfit="+HairCorrect()+"/"+OutfitsCorrect());
     InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));await Delay(.12);InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.QueueStateEvent(mouse,new MouseState{position=position});
     await Wait(()=>!M2Prototype.Instance.Charge.Active,"R cancelled charge",2);Signal("hair-hud-demo-done");
    }else{
     InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.C));await Delay(.12);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Delay(.6);
     ObserveFont(hud.Root.Q<Label>("dash-time"),"dash after C");await Wait(()=>System.IO.File.Exists(PathFor("hair-hud-demo-done")),"peer charge demo",18);
    }
   }finally{
    InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.QueueStateEvent(mouse,new MouseState());
    await Task.Yield();InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);
   }
   await Delay(1);Signal(role+"-hud-done");await Wait(()=>System.IO.File.Exists(PathFor((role=="host"?"guest":"host")+"-hud-done")),"both HUD observations",8);
   ulong before=Match.Snapshot.Bodies.Body(localSlot).Generation;
   if(role=="host"){
    await Wait(()=>Match.CanWrite,"fixture authority",3);var next=Match.Snapshot;double now=next.MatchElapsed(Match.ClockNow);
    // Explicit test fixture through existing M3 path. No collision/hit-law claim.
    for(int slot=0;slot<2;slot++){if(slot==0)next.Left.Hp--;else next.Right.Hp--;var body=next.Bodies.Body(slot);if(!M3Rules.BeginHit(ref next,slot,(ulong)(900000+slot),body.Motion.Feet+Vector3.up,Vector3.right*(slot==0?8:-8),now))throw new Exception("M3 fixture rejected");}
    if(!Match.TryCommitBall(next,Match.Snapshot.Revision))throw new Exception("M3 fixture commit failed");Log("SCRIPTED M3 HIT FIXTURE (not a real ball collision) -> ragdoll/replacement/recover");
   }
   await Wait(RagdollHairCorrect,"both ragdoll replacements use replicated hair/outfit",5);Log("BOTH RAGDOLL HAIR/OUTFIT VERIFIED");
   await Wait(()=>Match.Snapshot.Bodies.Body(localSlot).Phase==M3Phase.Playing&&Match.Snapshot.Bodies.Body(localSlot).Generation>before,"M3 replacement and recover",18);
   await Delay(.4);await Wait(()=>HairCorrect()&&OutfitsCorrect(),"post-replacement live character hair/outfit",4);Log("BODY GENERATION "+before+" -> "+Match.Snapshot.Bodies.Body(localSlot).Generation+"; HAIR/OUTFIT VERIFIED");
  }
#endif
 }
}
