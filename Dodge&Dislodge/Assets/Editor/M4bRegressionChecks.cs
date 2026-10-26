using System;using UnityEngine;using Unity.Collections;using Unity.Netcode;using DodgeDislodge.M0b;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;using DodgeDislodge.M3;using DodgeDislodge.M4a;using DodgeDislodge.M4b;
namespace DodgeDislodge.Editor {
 public static class M4bRegressionChecks {
 static M1MovementSettings move;static M2BallSettings ball;static M0dBallSettings physics;static M3Settings body;static M4bSettings utility;
 static void Check(bool x,string why){if(!x)throw new Exception("M4b: "+why);}
 static M0bMatchSnapshot New(){var m=M0bMatchRules.Create("room","A",0);m.Right=new M0bPlayerSlot{AuthenticationId=new FixedString64Bytes("B"),Present=true,Hp=3};M4aRules.Enable(ref m);M4bRules.Reset(ref m.Utilities,0,0,0,utility.Capture(10,6));m.Loop.LeftReady=m.Loop.RightReady=true;M4aRules.StartMatch(ref m,true,0,0,move,ball,physics,body,1);M4aRules.Tick(ref m,3,move,ball,physics,body,1);return m;}
 static void Setup(){move=ScriptableObject.CreateInstance<M1MovementSettings>();ball=ScriptableObject.CreateInstance<M2BallSettings>();physics=ScriptableObject.CreateInstance<M0dBallSettings>();body=ScriptableObject.CreateInstance<M3Settings>();utility=ScriptableObject.CreateInstance<M4bSettings>();}
 static void Done(){UnityEngine.Object.DestroyImmediate(move);UnityEngine.Object.DestroyImmediate(ball);UnityEngine.Object.DestroyImmediate(physics);UnityEngine.Object.DestroyImmediate(body);UnityEngine.Object.DestroyImmediate(utility);}
 static void Tick(ref M0bMatchSnapshot m,double game){int[] attempts={0,0};M4bRules.Tick(ref m,game,s=>M4bKind.Glove,s=>new Vector3(s==0?-3:3,0,attempts[s]++%2==0?-3:3),null,m.Bodies.Left.Motion,m.Bodies.Right.Motion);}
 // Deterministic fixture locations test rules; production placement additionally raycasts actual floor/obstacles.
 public static void RunPriority(){Setup();try{Priority();}finally{Done();}}
 static void PickupRouting(){
 Check(M4bPickupInput.Reason(true,true,false,true,true,true,false)==null,"fresh F accepts with focus, independent of mouse position/fence");
 Check(M4bPickupInput.Reason(true,true,true,true,true,true,false)=="MenuOrTextInput","menu F discarded, not queued");
 Check(M4bPickupInput.Reason(true,false,false,true,true,true,false)=="FocusLost","unfocused F discarded");
 Check(M4bPickupInput.Reason(true,true,false,true,true,true,true)=="GluePreview","preview blocks explicitly");
 for(int mode=0;mode<4;mode++){
 var m=New();Check(M4bRules.Spawn(ref m,0,M4bKind.Glue,new Vector3(-3,0,0),0),"routing spawn");
 Check(M4bRules.Spawn(ref m,0,M4bKind.Heal,new Vector3(-3,0,1),0),"routing second item");
 m.Ball.Position=new Vector3(-9,.15f,0);var motion=m.Bodies.Left.Motion;motion.Feet=new Vector3(-3,0,0);ulong shot=m.Ball.ShotId,gen=m.Ball.ResetGeneration;ulong item=m.Utilities.Drop(0).Item.Id;
 if(mode==0){m.Ball.ResetGeneration++;m.Ball.ShotId++;}
 if(mode==1){m.Ball.Loop.ReceiverSlot=1;m.Ball.Position=motion.Feet+Vector3.up*.15f;}
 if(mode==2){m.Ball.CanDamage=true;m.Ball.Mode=M0dBallMode.Attack;}
 if(mode==3)m.Utilities.Left.Glove=true;
 Check(M4bPickupRules.Resolve(ref m,physics,0,motion,10,1,shot,gen,0,out string reason,out ulong picked)&&reason=="PickedUtility"&&picked==item,"utility fallthrough mode="+mode+" outcome="+reason+" picked="+picked+" expected="+item);
 Check(m.Utilities.Left.Q.Id==item&&!m.Utilities.Left.E.Exists&&m.Utilities.Drop(1).Item.Exists,"one press one object nearest");
 var copy=m;Check(!M4bPickupRules.Resolve(ref m,physics,0,motion,10,1,shot,gen,0,out reason,out picked)&&reason=="DuplicateOrOldRequest"&&m.Equals(copy),"duplicate not pick second utility");
 }
 var priority=New();var pos=priority.Ball.Position;pos.y=0;priority.Ball.Position.z=2;pos.z=2;
 var savedBall=priority.Ball;priority.Ball.Mode=M0dBallMode.Absent;Check(M4bRules.Spawn(ref priority,0,M4bKind.Heal,pos,0),"priority utility");priority.Ball=savedBall;
 var mot=priority.Bodies.Left.Motion;mot.Feet=pos;
 Check(M4bPickupRules.Resolve(ref priority,physics,0,mot,10,1,priority.Ball.ShotId,priority.Ball.ResetGeneration,0,out string outcome,out _)&&outcome=="PickedBall"&&priority.Utilities.Count(0)==1,"valid ball first, no utility also");
 var protectedBody=New();var b=protectedBody.Bodies.Left;b.Phase=M3Phase.Ragdoll;protectedBody.Bodies.Left=b;
 Tick(ref protectedBody,0);Check(protectedBody.Utilities.Left.LastReason.ToString()!="Body protected/unavailable","maintenance not report F rejection");
 Check(!M4bPickupRules.Resolve(ref protectedBody,physics,0,mot,10,1,0,protectedBody.Ball.ResetGeneration,0,out outcome,out _)&&outcome=="BodyProtectedOrUnavailable","protection retained");
 b.Phase=M3Phase.GettingUp;b.Deadline=0;protectedBody.Bodies.Left=b;Check(M3Rules.Complete(ref b,0),"getup completes");protectedBody.Bodies.Left=b;
 Check(M3Rules.Allows(protectedBody,0)&&!b.Protected&&M3Rules.InputCurrent(protectedBody,0,b.Generation,b.InputGeneration),"immediate controllable after getup");
 protectedBody.Ball.Position=new Vector3(-9,.15f,0);Check(M4bRules.Spawn(ref protectedBody,0,M4bKind.Heal,new Vector3(-3,0,0),0),"after getup item");mot=b.Motion;mot.Feet=new Vector3(-3,0,0);
 Check(M4bPickupRules.Resolve(ref protectedBody,physics,0,mot,10,1,0,protectedBody.Ball.ResetGeneration,0,out outcome,out _)&&outcome=="PickedUtility","first F after getup");
 Debug.Log("[M4b F] OFFLINE PASS keyboard gate, ball priority/fallthrough token change/enemy/attack, glove, one press one nearest item/duplicate, protected/getup and stale maintenance. Source/fixture, NOT GUI.");
 }
 static void Priority(){
 var invalid=New();M4bRules.Grant(ref invalid.Utilities,0,M4bKind.Glove);var id=invalid.Utilities.Left.Q.Id;Check(!M4bRules.Action(ref invalid,0,0,id,(M4bAction)255,default,invalid.Bodies.Left.Motion,0)&&invalid.Utilities.Left.Q.Id==id,"unknown action cannot consume item");
 var m=New();var baseClock=m.Utilities.NextSpawnAt;Check(baseClock==20,"first spawn after20 Playing seconds");
 Tick(ref m,19.99);Check(m.Utilities.Wave==0,"not early");Tick(ref m,20);Check(m.Utilities.Count(0)==1&&m.Utilities.Count(1)==1,"one per side");
 ulong first=m.Utilities.Drop(0).Item.Id;Tick(ref m,40);Check(m.Utilities.Count(0)==2&&m.Utilities.Count(1)==2,"two live slots before next expiration");Tick(ref m,60);Check(m.Utilities.Count(0)==2&&m.Utilities.Count(1)==2&&m.Utilities.Drop(0).Item.Id!=first,"expire before wave");
 Check(!M4bRules.Pickup(ref m,0,new Vector3(3,0,-3),60),"cannot pick other half");var d=m.Utilities.Drop(0);
 Check(M4bRules.Pickup(ref m,0,d.Position,60),"utility F");ulong q=m.Utilities.Left.Q.Id;d=m.Utilities.Drop(1);Check(M4bRules.Pickup(ref m,0,d.Position,60),"duplicate kind E");
 Check(!M4bRules.Grant(ref m.Utilities,0,M4bKind.Heal)&&m.Utilities.Left.Q.Id==q,"full inventory unchanged");
 var motion=m.Bodies.Left.Motion;m.Utilities.Left.Charging=true;
 Check(!M4bRules.Action(ref m,0,0,q,M4bAction.Use,default,motion,60)&&m.Utilities.Left.Q.Id==q,"glove denied while charging");
 m.Utilities.Left.Charging=false;Check(M4bRules.Action(ref m,0,0,q,M4bAction.Use,default,motion,60)&&m.Utilities.Left.Glove&&!m.Utilities.Left.Q.Exists&&m.Utilities.Left.E.Exists,"use Q never moves E");
 var e=m.Utilities.Left.E.Id;Check(!M4bRules.Action(ref m,0,1,e,M4bAction.Use,default,motion,60)&&m.Utilities.Left.E.Id==e,"no stack/consumption");
 Check(M4bRules.Remember(ref m.Utilities,0,10,1)&&!M4bRules.Remember(ref m.Utilities,0,10,1),"duplicate action");
 var prev=m.Utilities;m.GameplayPaused=true;Tick(ref m,100);Check(m.Utilities.Equals(prev),"pause freezes waves/expiry");m.GameplayPaused=false;
 for(int side=0;side<2;side++)for(int high=0;high<2;high++){
 var s=New();M4bRules.Grant(ref s.Utilities,side,M4bKind.Glove);var mot=s.Bodies.Body(side).Motion;mot.Feet=s.Ball.Position;mot.AuthenticationId=s.Slot(side).AuthenticationId;mot.BodyGeneration=s.Bodies.Body(side).Generation;mot.Feet.y=0;
 if(side==1){s.Ball.Loop.ReceiverSlot=1;s.Ball.Position.x=Mathf.Abs(s.Ball.Position.x);mot.Feet=s.Ball.Position;mot.Feet.y=0;}
 ulong item=s.Utilities.Peer(side).Q.Id;Check(M4bRules.Action(ref s,side,0,item,M4bAction.Use,default,mot,0),"glove activation");
 Check(M2BallRules.Pickup(ref s,side,mot.Feet,(ulong)side,1,s.Ball.ShotId,s.Ball.ResetGeneration,0),"ball pickup priority");
 double deadline=s.Ball.Loop.ControlDeadline;Check(deadline==30,"glove cannot reset30");
 M4bRules.Action(ref s,side,0,0,M4bAction.ChargeStart,default,mot,0);M4bRules.Action(ref s,side,0,0,M4bAction.ChargeStop,default,mot,0);
 Check(s.Utilities.Peer(side).Glove&&s.Ball.Loop.ControlDeadline==deadline,"cancel keeps buff/timer");
 Check(!M2BallRules.Throw(ref s,physics,side,mot,Vector3.zero,(M0dShotKind)high,.5f,(ulong)side,2,s.Ball.ShotId,s.Ball.ResetGeneration,1)&&s.Utilities.Peer(side).Glove,"reject retains buff");
 ulong shot=s.Ball.ShotId,gen=s.Ball.ResetGeneration;
 Check(M2BallRules.Throw(ref s,physics,side,mot,side==0?Vector3.right:Vector3.left,(M0dShotKind)high,.5f,(ulong)side,3,shot,gen,1),"accepted glove shot");
 Check(Mathf.Abs(s.Ball.LaunchSpeed-28.6f)<.001f&&s.Ball.GloveApplied&&s.Ball.AppliedChargeSeconds==.5f&&!s.Utilities.Peer(side).Glove,".5s +30 consumed once");
 Check(!M2BallRules.Throw(ref s,physics,side,mot,Vector3.right,(M0dShotKind)high,.5f,(ulong)side,3,shot,gen,1),"repeat cannot shoot");
 var left=new M0dTargetPose{Present=true,HasGeometry=true,Radius=move.Radius,Height=move.StandingHeight,Before=new Vector3(-6,.9f,0),After=new Vector3(-6,.9f,0)};
 var right=new M0dTargetPose{Present=true,HasGeometry=true,Radius=move.Radius,Height=move.StandingHeight,Before=new Vector3(6,.9f,0),After=new Vector3(6,.9f,0)};
 for(int step=0;step<120;step++)M0dBallRules.Step(ref s,physics,1f/120,left,right);
 Check(s.Slot(1-side).Hp==2&&s.Slot(side).Hp==3&&s.Ball.HitCount==1&&!s.Ball.CanDamage,"boost28.6 swept hit exactly1, thrower ignored, no repeated damage");

 }
 var stale=m;ulong oldGen=m.Bodies.Left.Generation;var buff=m.Utilities.Left.Glove;var b=m.Bodies.Left;b.Generation++;m.Bodies.Left=b;
 Check(m.Utilities.Left.Glove==buff&&!M4bRules.Current(m,"room",m.Loop.MatchGeneration,m.Round,oldGen,b.InputGeneration,0),"body generation fence / buff persists");
 var wire=m;using(var w=new FastBufferWriter(16384,Allocator.Temp)){w.WriteValueSafe(wire);Check(w.Length<8192,"recovery wire size8KB");using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadValueSafe(out M0bMatchSnapshot read);Check(read.Equals(wire),"full utility/ball/body wire");}}
 M4aRules.ResetRound(ref m,60,move,ball,physics,body,1);Check(!m.Utilities.Left.Glove&&!m.Utilities.Left.Q.Exists&&!m.Utilities.Left.E.Exists&&m.Utilities.Count(0)==0&&m.Utilities.NextSpawnAt==m.MatchSeconds+20,"round resets utilities/spawn not body replacement");
 Check(!M4bRules.Current(m,"room",stale.Loop.MatchGeneration,stale.Round,stale.Bodies.Left.Generation,stale.Bodies.Left.InputGeneration,0),"old round request invalid");
 Debug.Log("[M4b priority] PASS: two fixed cells, duplicates/full/token, spawn20/life30/cap3/expire order, glove .5s/28.6 low-high both sides/consume only accepted, cancel/body keeps buff, pause/full snapshot/reset scope. Offline fixtures, NOT GUI/Cloud.");
 }
 static void Extended(){
 var m=New();M4bRules.Grant(ref m.Utilities,0,M4bKind.Glue);M4bRules.Grant(ref m.Utilities,0,M4bKind.Glue);var motion=m.Bodies.Left.Motion;ulong q=m.Utilities.Left.Q.Id,e=m.Utilities.Left.E.Id;
 Check(!M4bRules.Action(ref m,0,0,q,M4bAction.PlaceGlue,new Vector3(-2,0,0),motion,0)&&m.Utilities.Left.Q.Id==q,"invalid glue center retains item");
 Check(M4bRules.Action(ref m,0,0,q,M4bAction.PlaceGlue,new Vector3(.8f,0,0),motion,0)&&!m.Utilities.Left.Q.Exists&&m.Utilities.Left.E.Id==e,"valid glue consumes correct cell");
 Check(M4bRules.Action(ref m,0,1,e,M4bAction.PlaceGlue,new Vector3(.8f,0,0),motion,2),"second independent zone");
 Check(m.Utilities.Zone(0).ExpiresAt==m.Utilities.Zone(0).ImpactAt+5&&m.Utilities.Zone(1).ExpiresAt==m.Utilities.Zone(1).ImpactAt+5,"lifetime starts at each independent landing");
 Check(!M4bRules.InGlue(m.Utilities,new Vector3(1,0,0),0),"accepted flight is not an active zone");Tick(ref m,2);double landed=m.Utilities.Zone(1).ImpactAt+.01;Tick(ref m,landed);
 Check(M4bRules.InGlue(m.Utilities,new Vector3(-1,0,0),landed)&&M4bRules.InGlue(m.Utilities,new Vector3(1,0,0),landed),"both sides affected crossing center");
 Check(!M4bRules.InGlue(m.Utilities,new Vector3(1,.1f,0),landed),"air ignores glue");
 foreach(int stance in new[]{0,1,2}){
 var normal=m.Bodies.Left.Motion;normal.Feet=new Vector3(-1,0,0);var glued=normal;var input=new M1MovementInput{Direction=Vector3.forward,Aim=Vector3.forward,Sprint=stance==1,Crouch=stance==2};
 M1MovementRules.Step(ref normal,move,input,.1f,0,false);M1MovementRules.Step(ref glued,move,input,.1f,0,false,m.Utilities,landed);
 Check(Mathf.Abs((glued.Feet.z)/(normal.Feet.z)-.5f)<.001f,"50% walk/sprint/crouch, overlaps not stacked");Check(glued.Stamina==normal.Stamina,"glue doesn't refund sprint stamina");
 }
 var jump=m.Bodies.Left.Motion;jump.Feet=new Vector3(-1,0,0);M1MovementRules.Step(ref jump,move,new M1MovementInput{JumpPressed=true,Direction=Vector3.forward},.1f,0,false,m.Utilities,landed);
 Check(!jump.Jumping&&jump.Grounded&&jump.Feet.y==0,"grounded glue blocks jump");
 var blocked=m.Bodies.Left.Motion;blocked.Feet=new Vector3(-1,0,0);M1MovementRules.Step(ref blocked,move,new M1MovementInput{DashPressed=true},.01f,0,false,m.Utilities,landed);Check(!blocked.Dashing&&blocked.DashCooldown==0,"can't start dash in glue");
 var dash=m.Bodies.Left.Motion;dash.Feet=new Vector3(-3,0,0);float oldStep=move.MaxStep;move.MaxStep=.25f;
 M1MovementRules.Step(ref dash,move,new M1MovementInput{DashPressed=true,Direction=Vector3.right},.15f,0,false,m.Utilities,landed);move.MaxStep=oldStep;
 Check(!dash.Dashing&&Mathf.Abs(dash.Feet.x+1.2f)<.002f&&dash.DashCooldown>0,"swept dash clips entry, cooldown spent");
 Check(M4bRules.GlueEntry(m.Utilities,new Vector3(-3,0,0),new Vector3(5,0,0),landed)<.3f,"full segment through zone detected");
 var pending=m.Utilities;m.GameplayPaused=true;Tick(ref m,6);Check(m.Utilities.Equals(pending),"paused region lifetimes");m.GameplayPaused=false;Tick(ref m,m.Utilities.Zone(0).ExpiresAt);Check(m.Utilities.Zone(0).Id==0&&m.Utilities.Zone(1).Id!=0,"expire one overlap only");
 // Healing is deferred until the hit/elimination stage has completed.
 for(int side=0;side<2;side++){
 var h=New();if(side==0)h.Left.Hp=2;else h.Right.Hp=2;var mot=h.Bodies.Body(side).Motion;M4bRules.Grant(ref h.Utilities,side,M4bKind.Heal);ulong id=h.Utilities.Peer(side).Q.Id;
 Check(M4bRules.Action(ref h,side,0,id,M4bAction.Use,default,mot,0),"heal begin stationary");
 M4bRules.Heal(ref h,2.49,h.Bodies.Left.Motion,h.Bodies.Right.Motion);Check(h.Slot(side).Hp==2&&h.Utilities.Peer(side).Q.Exists,"no early consumption/heal");
 var held=h.Utilities;h.GameplayPaused=true;M4bRules.Heal(ref h,500,h.Bodies.Left.Motion,h.Bodies.Right.Motion);Check(h.Utilities.Equals(held),"recovery pauses heal progress");h.GameplayPaused=false;
 using(var w=new FastBufferWriter(8192,Allocator.Temp)){w.WriteValueSafe(h);using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadValueSafe(out M0bMatchSnapshot restored);Check(restored.Utilities.Equals(h.Utilities),"heal wire takeover progress");h=restored;}}
 M4bRules.Heal(ref h,2.5,h.Bodies.Left.Motion,h.Bodies.Right.Motion);Check(h.Slot(side).Hp==3&&!h.Utilities.Peer(side).Q.Exists&&!h.Utilities.Peer(side).Healing,"2.5s +1 consume");
 M4bRules.Heal(ref h,2.6,h.Bodies.Left.Motion,h.Bodies.Right.Motion);Check(h.Slot(side).Hp==3,"can't heal twice");
 M4bRules.Grant(ref h.Utilities,side,M4bKind.Heal);id=h.Utilities.Peer(side).Q.Id;Check(!M4bRules.Action(ref h,side,0,id,M4bAction.Use,default,mot,2)&&h.Utilities.Peer(side).Q.Exists,"full HP retains item");
 if(side==0)h.Left.Hp=2;else h.Right.Hp=2;M4bRules.Action(ref h,side,0,id,M4bAction.Use,default,mot,3);
 var moving=mot;moving.Velocity=Vector3.forward;M4bRules.Tick(ref h,3.2,s=>M4bKind.Glove,s=>new Vector3(s==0?-3:3,0,-3),null,side==0?moving:h.Bodies.Left.Motion,side==1?moving:h.Bodies.Right.Motion);
 Check(!h.Utilities.Peer(side).Healing&&h.Utilities.Peer(side).Q.Exists,"move cancels keeps item");M4bRules.Heal(ref h,5,h.Bodies.Left.Motion,h.Bodies.Right.Motion);Check(h.Slot(side).Hp==2,"not auto restart");
 M4bRules.Action(ref h,side,0,id,M4bAction.Use,default,mot,5);var hit=h.Bodies.Body(side);hit.Phase=M3Phase.Ragdoll;h.Bodies.Set(side,hit);if(side==0)h.Left.Hp=1;else h.Right.Hp=1;
 M4bRules.Tick(ref h,7.5,s=>M4bKind.Glove,s=>new Vector3(s==0?-3:3,0,-3),null,h.Bodies.Left.Motion,h.Bodies.Right.Motion);M4bRules.Heal(ref h,7.5,h.Bodies.Left.Motion,h.Bodies.Right.Motion);
 Check(h.Slot(side).Hp==1&&!h.Utilities.Peer(side).Healing&&h.Utilities.Peer(side).Q.Exists,"hit wins against heal completion/protection");
 }
 var timed=New();M4bRules.Grant(ref timed.Utilities,0,M4bKind.Heal);timed.Left.Hp=2;var tm=timed.Bodies.Left.Motion;tm.Feet=timed.Ball.Position;tm.Feet.y=0;
 Check(M2BallRules.Pickup(ref timed,0,tm.Feet,10,1,timed.Ball.ShotId,timed.Ball.ResetGeneration,0),"held heal scenario");
 M4bRules.Action(ref timed,0,0,timed.Utilities.Left.Q.Id,M4bAction.Use,default,tm,29);
 M2BallRules.Tick(ref timed,physics,30);Check(timed.Ball.Mode==M0dBallMode.Free&&timed.Ball.Loop.ReceiverSlot==1&&timed.Utilities.Left.Healing,"30s still expires while heal");
 var lethal=New();lethal.Left.Hp=1;M4bRules.Grant(ref lethal.Utilities,0,M4bKind.Heal);M4bRules.Action(ref lethal,0,0,lethal.Utilities.Left.Q.Id,M4bAction.Use,default,lethal.Bodies.Left.Motion,0);
 lethal.Left.Hp=0;M4bRules.Heal(ref lethal,2.5,lethal.Bodies.Left.Motion,lethal.Bodies.Right.Motion);Check(lethal.Left.Hp==0,"never revive");M4aRules.ResolveRound(ref lethal,4.5);Check(lethal.Phase==M0bPhase.RoundEnd&&!lethal.Utilities.Left.Healing&&!lethal.Utilities.Left.Q.Exists,"round end clears pending utility and never consumes late");
 var gate=new M4bInputGate();Check(gate.Sample(true,false,false,false,false)==-1&&gate.Sample(true,true,false,true,false)==0,"first hotkey accepted after neutral");
 gate.Fence();Check(gate.Sample(false,true,false,true,false)==-1&&gate.Sample(true,true,false,true,false)==-1,"held across menu/focus blocked");
 Check(gate.Sample(true,false,false,false,false)==-1&&gate.Sample(true,false,true,false,true)==1,"fresh E after release works");
 // Input fence after placement/cancel can't begin low/high or throw on release.
 var charge=new M2ChargeState();charge.Update(true,false,true,false,false,true,true,false,true,1,.1f,1,out _,out _);charge.Cancel("Glue");charge.FenceHeldButtons(true,true);
 Check(!charge.Update(false,true,false,true,false,false,true,false,true,1,.1f,1,out _,out _)&&!charge.Active,"preview right cancel cannot high charge");
 Check(!charge.Update(false,false,false,false,false,true,true,false,true,1,.1f,1,out _,out _)&&!charge.Active,"release after preview cannot throw");
 var terminalView=M3Rules.TerminalView(m);Check(!terminalView.Utilities.Left.Healing&&terminalView.Utilities.Zone(1).Id==0,"local unavailable terminal disables utility actions/visuals");
 M4bRules.End(ref m.Utilities);Check(m.Utilities.Zone(1).Id==0&&!m.Utilities.Left.Glove,"terminal clears all regions/buffs");
 Debug.Log("[M4b extended] PASS: glue own/enemy/invalid/token/5s overlap, 50% walk-sprint-crouch/grounded jump lock/segment dash clip and cooldown; heal2.5/full/movement/hit same step/pause/wire/no auto restart/30s unchanged/lethal; input preview fence and terminal. Offline fixtures, NOT GUI/Cloud.");
 }
 static M0bMatchSnapshot Launch(int side,int kind,float seconds){
 var s=New();var mot=s.Bodies.Body(side).Motion;s.Ball.Loop.ReceiverSlot=side;s.Ball.Position.x=side==0?-Mathf.Abs(s.Ball.Position.x):Mathf.Abs(s.Ball.Position.x);mot.Feet=s.Ball.Position;mot.Feet.y=0;
 Check(M4bRules.Grant(ref s.Utilities,side,M4bKind.Glove),"range glove grant");Check(M4bRules.Action(ref s,side,0,s.Utilities.Peer(side).Q.Id,M4bAction.Use,default,mot,0),"range activation");
 Check(M2BallRules.Pickup(ref s,side,mot.Feet,(ulong)side,1,s.Ball.ShotId,s.Ball.ResetGeneration,0),"range pickup");
 Check(M2BallRules.Throw(ref s,physics,side,mot,side==0?Vector3.right:Vector3.left,(M0dShotKind)kind,seconds,(ulong)side,2,s.Ball.ShotId,s.Ball.ResetGeneration,.1),"range accepted shot");return s;
 }
 static void Tuning(){
 Check(utility.HealSeconds==2.5f,"default heal2.5");
 for(int side=0;side<2;side++)for(int kind=0;kind<2;kind++)for(int level=0;level<4;level++){
 float seconds=level==0?0:level==1?.25f:level==2?.5f:2;
 float expected=level==0?15.6f:level==1?22.1f:28.6f;var shot=Launch(side,kind,seconds);
 Check(Mathf.Abs(shot.Ball.LaunchSpeed-expected)<.001f&&Mathf.Abs(shot.Ball.Velocity.magnitude-expected)<.001f,"both range endpoints and charge interpolation, no normal22 clamp");
 Check(shot.Ball.GloveApplied&&shot.Ball.ShotSpeedMultiplier==1.3f&&shot.Ball.AppliedChargeSeconds==.5f&&shot.Ball.DamageCutoffSpeed==8&&shot.Ball.Loop.Transfers==1&&!shot.Utilities.Peer(side).Glove,"single multiplier/single turn/cutoff unchanged");
 using(var w=new FastBufferWriter(8192,Allocator.Temp)){w.WriteValueSafe(shot);using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadValueSafe(out M0bMatchSnapshot restore);Check(restore.Ball.Equals(shot.Ball),"shot boost stays on snapshot takeover");}}
 }
 var m=New();m.Utilities.Zone0=new M4bZone{Id=1,Center=new Vector3(.8f,0,0),ExpiresAt=5};m.Utilities.Zone1=new M4bZone{Id=2,Center=new Vector3(.8f,0,0),ExpiresAt=7};
 var ground=m.Bodies.Left.Motion;ground.Feet=new Vector3(-1,0,0);
 Check(!M4bRules.JumpAllowed(m,0,ground,0)&&!M4bRules.JumpAllowed(m,0,ground,5.5),"authority overlap rejects until last region expires");
 Check(M4bRules.JumpAllowed(m,0,ground,7),"expiry returns jump without stored lock");var outside=ground;outside.Feet.x=-3;Check(M4bRules.JumpAllowed(m,0,outside,0),"leaving region returns jump");
 var airborne=outside;M1MovementRules.Step(ref airborne,move,new M1MovementInput{JumpPressed=true,Direction=Vector3.right},.5f,0,false,m.Utilities,0);
 Check(airborne.Jumping&&!airborne.Grounded&&airborne.Feet.y>0,"outside jump completes through airborne glue");
 float elapsed=airborne.JumpElapsed;M1MovementRules.Step(ref airborne,move,new M1MovementInput{JumpPressed=true},.1f,0,true,m.Utilities,.5);Check(airborne.JumpElapsed==elapsed,"pause keeps airborne progress");
 M1MovementRules.Step(ref airborne,move,default,.5f,0,false,m.Utilities,.5);Check(airborne.Grounded&&!airborne.Jumping&&M4bRules.JumpLocked(m.Utilities,airborne,1),"landing enters lock only when grounded");
 M1MovementRules.Step(ref airborne,move,new M1MovementInput{JumpPressed=true},.01f,0,false,m.Utilities,1);Check(!airborne.Jumping,"landing can't restart jump in glue");
 M1MovementRules.Step(ref airborne,move,new M1MovementInput{JumpPressed=true},.01f,0,false,m.Utilities,7);Check(airborne.Jumping,"fresh press after expiry works");
 var gate=new M4bJumpGate();gate.Begin(m,0,1,1,10,0);Check(gate.Decide(1,true,m,1,10,.1)&&gate.Consume(m,1,10,.1,outside,true,0)&&!gate.Consume(m,1,10,.1,outside,true,0),"reply one-shot");
 gate.Begin(m,0,2,1,10,0);gate.Cancel();Check(!gate.Decide(2,true,m,1,10,.1),"focus/menu cancel forbids late jump");
 gate.Begin(m,0,3,1,10,0);Check(!gate.Decide(3,true,m,2,11,.1),"takeover/epoch invalidates old authority reply");
 gate.Begin(m,0,4,1,10,0);var paused=m;paused.GameplayPaused=true;Check(!gate.Decide(4,true,paused,1,10,.1),"pause/countdown forbids reply");
 gate.Begin(m,0,5,1,10,0);Check(!gate.Decide(5,true,m,1,10,1.1),"expired input not buffered");
 gate.Begin(m,0,6,1,10,0);Check(gate.Decide(6,true,m,1,10,.1)&&!gate.Consume(m,1,10,.1,ground,true,0),"glue placed before application rechecked locally");
 gate.Begin(m,0,7,1,10,0);var next=m;M4aRules.ResetRound(ref next,9,move,ball,physics,body,1);Check(!gate.Decide(7,true,next,1,10,.1),"old round callback can't jump");
 for(int hp=1;hp<=2;hp++){
 var h=New();h.Left.Hp=hp;M4bRules.Grant(ref h.Utilities,0,M4bKind.Heal);var token=h.Utilities.Left.Q.Id;M4bRules.Action(ref h,0,0,token,M4bAction.Use,default,h.Bodies.Left.Motion,0);
 h.Ball.Mode=M0dBallMode.Absent;Check(M0dBallRules.Fire(ref h,physics,1,new Vector3(5,0,0),Vector3.left,M0dShotKind.Low,true,11,1,h.Ball.ShotId,h.Ball.ResetGeneration,2.5),"actual hit fixture");Check(M0dBallRules.Hit(ref h,0),"actual hit before heal at exact deadline");Tick(ref h,2.5);M4bRules.Heal(ref h,2.5,h.Bodies.Left.Motion,h.Bodies.Right.Motion);
 Check(h.Left.Hp==hp-1&&!h.Utilities.Left.Healing&&h.Utilities.Left.HealDeadline==0&&h.Utilities.Left.HealItem==0,"hit/death priority and zeroed heal progress");
 if(hp==1){M4aRules.ResolveRound(ref h,5.5);M4bRules.Heal(ref h,200,h.Bodies.Left.Motion,h.Bodies.Right.Motion);Check(h.Phase==M0bPhase.RoundEnd&&h.Left.Hp==0,"round end forbids late heal");}
 else Check(h.Utilities.Left.Q.Id==token,"cancelled hit keeps item");
 }
 var cancelled=New();cancelled.Left.Hp=2;M4bRules.Grant(ref cancelled.Utilities,0,M4bKind.Heal);var saved=cancelled.Utilities.Left.Q.Id;M4bRules.Action(ref cancelled,0,0,saved,M4bAction.Use,default,cancelled.Bodies.Left.Motion,0);
 M4bRules.Action(ref cancelled,0,0,saved,M4bAction.CancelHeal,default,cancelled.Bodies.Left.Motion,1);Check(cancelled.Utilities.Left.HealDeadline==0&&cancelled.Utilities.Left.Q.Id==saved,"input cancel zero progress/item kept");
 M4bRules.Action(ref cancelled,0,0,saved,M4bAction.Use,default,cancelled.Bodies.Left.Motion,2);Check(cancelled.Utilities.Left.HealDeadline==4.5,"restart from0 at2.5 duration");
 var buff=New();M4bRules.Grant(ref buff.Utilities,0,M4bKind.Glove);M4bRules.Action(ref buff,0,0,buff.Utilities.Left.Q.Id,M4bAction.Use,default,buff.Bodies.Left.Motion,0);buff.Left.Hp=2;
 Check(M3Rules.BeginHit(ref buff,0,1,buff.Bodies.Left.Motion.Feet,Vector3.right*22,1),"ragdoll fixture");Tick(ref buff,1);Check(buff.Utilities.Left.Glove,"ragdoll keeps queued glove");
 var b=buff.Bodies.Left;Check(M3Rules.DueReplacement(ref b,buff.Bodies.Parameters,b.Deadline),"replacement fixture");M3Rules.GettingUp(ref b,buff.Bodies.Parameters,b.Deadline,M3SafetyReason.None);Check(M3Rules.Complete(ref b,b.Deadline),"getup fixture");buff.Bodies.Left=b;Tick(ref buff,4);Check(buff.Utilities.Left.Glove,"new body keeps queued glove");
 Debug.Log("[M4b tuning] PASS: grounded glue jump/overlap/exit/expiry/air/landing/dash; scoped jump replies; heal2.5/cancel0/hit-lethal-round first; glove15.6-28.6 low-high both sides/shot wire/ragdoll. OFFLINE fixtures, not Cloud/GUI.");
 }

 static void DropHeal(){
 Check(utility.SpawnSeconds==20&&utility.DroppedLifetime==15,"defaults spawn20/drop15");
 var keys=new M4bHealInputFence();keys.Block(1|16);Check(keys.Sample(1|16)==0,"held W/Shift does not cancel/run");
 Check(keys.Sample(16)==0&&keys.Sample(1|16)==1,"release then new W cancels, old Shift fenced");
 keys.Block(1|16);Check(keys.Sample(0,false)==0&&keys.Sample(1|16)==0,"inactive focus/menu device reset is not a physical release");Check(keys.Sample(1|16)==0,"completion keeps old held keys fenced");
 Check(keys.Sample(0)==0&&keys.Sample(8|16)==(8|16),"fresh movement after release");
 var hot=new M4bInputGate();hot.Sample(true,false,false,false,false);Check(hot.Sample(true,true,false,true,false)==0&&hot.Sample(true,true,false,false,false)==-1,"G chord uses one Q edge only");
 for(int slot=0;slot<2;slot++){
 var h=New();if(slot==0)h.Left.Hp=2;else h.Right.Hp=2;M4bRules.Grant(ref h.Utilities,slot,M4bKind.Heal);
 var motion=h.Bodies.Body(slot).Motion;motion.Velocity=Vector3.forward*7;motion.Sprinting=true;motion.Stamina=1.2f;motion.StaminaWait=.7f;motion.DashCooldown=1.4f;
 ulong id=h.Utilities.Peer(slot).Q.Id;
 Check(M4bRules.Action(ref h,slot,0,id,M4bAction.Use,default,motion,0),"heal accepts grounded moving sprint");
 var peer=h.Utilities.Peer(slot);var stopped=M4bRules.AuthorityMotion(h,slot,motion);
 Check(peer.Healing&&peer.HealDeadline==2.5&&stopped.Velocity==Vector3.zero&&!stopped.Sprinting&&stopped.Feet==motion.Feet,"authority stop immediate");
 Check(stopped.Stamina==motion.Stamina&&stopped.StaminaWait==motion.StaminaWait&&stopped.DashCooldown==motion.DashCooldown,"stop preserves resources");
 Check(stopped.UtilityStopId==peer.HealStopId&&peer.HealStopId!=0,"snapshot stop identity");
 Check(!M4bRules.Action(ref h,slot,1,id+999,M4bAction.Use,default,stopped,.1)&&h.Utilities.Peer(slot).Healing&&h.Utilities.Peer(slot).HealDeadline==2.5,"stale item Use cannot cancel current heal");
 var held=h.Utilities;h.GameplayPaused=true;M4bRules.Heal(ref h,50,stopped,stopped);Check(h.Utilities.Equals(held),"heal progress pause");h.GameplayPaused=false;
 Check(M4bRules.Action(ref h,slot,0,id,M4bAction.CancelHeal,default,stopped,.7)&&!h.Utilities.Peer(slot).Healing&&h.Utilities.Peer(slot).Q.Id==id&&h.Utilities.Peer(slot).HealDeadline==0,"fresh action cancel keeps bottle/reset0");
 var invalid=motion;invalid.Grounded=false;invalid.Jumping=true;Check(!M4bRules.Action(ref h,slot,0,id,M4bAction.Use,default,invalid,1),"air rejects");
 invalid=motion;invalid.Dashing=true;Check(!M4bRules.Action(ref h,slot,0,id,M4bAction.Use,default,invalid,1),"dash rejects");
 invalid=motion;invalid.Crouched=true;invalid.Sprinting=false;Check(M4bRules.Action(ref h,slot,0,id,M4bAction.Use,default,invalid,1),"crouch walking accepted");
 var stop=h.Utilities.Peer(slot).HealStopMotion;
 Check(M4bRules.Action(ref h,slot,0,id,M4bAction.Drop,default,stop,1.2),"drop active heal");
 Check(!h.Utilities.Peer(slot).Healing&&h.Utilities.Peer(slot).HealDeadline==0&&!h.Utilities.Peer(slot).Q.Exists,"drop cancels same heal atomically");
 int index=slot*3;var drop=h.Utilities.Drop(index);
 Check(drop.Item.Id==id&&drop.Item.DropBudgetStarted&&drop.Item.DropRemaining==15&&Math.Abs(drop.ExpiresAt-16.2)<.0001&&M4bRules.Floor(h.Utilities,drop.Position,slot),"own floor and identity15");
 Check(!M4bRules.Action(ref h,slot,0,id,M4bAction.Drop,default,stop,1.2)&&h.Utilities.Count(slot)==1,"duplicate cannot create/drop twice");
 M4bRules.Grant(ref h.Utilities,slot,M4bKind.Glue);ulong glue=h.Utilities.Peer(slot).Q.Id;
 Check(M4bRules.Action(ref h,slot,0,glue,M4bAction.Drop,default,stop,1.3),"drop duplicate-kind independent slots");
 Check(M4bRules.Pickup(ref h,slot,drop.Position,3.2)&&h.Utilities.Peer(slot).Q.Id==id&&Math.Abs(h.Utilities.Peer(slot).Q.DropRemaining-13)<.0001,"pickup budget only ground elapsed");
 double remaining=h.Utilities.Peer(slot).Q.DropRemaining;Tick(ref h,9);Check(h.Utilities.Peer(slot).Q.DropRemaining==remaining,"inventory budget frozen");
 Check(M4bRules.Action(ref h,slot,0,id,M4bAction.Drop,default,stop,10),"redrop accepted");drop=h.Utilities.Drop(index);
 Check(drop.Item.Id==id&&Math.Abs(drop.ExpiresAt-23)<.0001,"redrop13 not15");
 h.GameplayPaused=true;var snapshot=h;Tick(ref h,50);Check(h.Equals(snapshot),"pause freezes drop/wave");
 using(var w=new FastBufferWriter(16384,Allocator.Temp)){w.WriteValueSafe(h);using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadValueSafe(out M0bMatchSnapshot wire);Check(wire.Equals(h),"full stop/drop budget wire");h=wire;}}
 h.GameplayPaused=false;Tick(ref h,23);Check(!h.Utilities.Drop(index).Item.Exists,"redrop lifetime expires");
 }

 var near=New();Check(M4bRules.Spawn(ref near,0,M4bKind.Heal,new Vector3(-3,0,-3),0),"native30 lifetime");
 ulong native=near.Utilities.Drop(0).Item.Id;Check(M4bRules.Pickup(ref near,0,new Vector3(-3,0,-3),29.5)&&near.Utilities.Left.Q.DropRemaining==.5,"native pickup retains remaining under15");
 Check(M4bRules.Action(ref near,0,0,native,M4bAction.Drop,default,near.Bodies.Left.Motion,40)&&near.Utilities.Drop(0).ExpiresAt==40.5,"first native redrop capped15 never increases half second");
 var cap=New();var cm=cap.Bodies.Left.Motion;
 for(int i=0;i<3;i++)Check(M4bRules.Spawn(ref cap,0,M4bKind.Glove,new Vector3(-2-i*2,0,-3),0),"3 floor shared slots");
 M4bRules.Grant(ref cap.Utilities,0,M4bKind.Heal);ulong token=cap.Utilities.Left.Q.Id;
 Check(!M4bRules.Action(ref cap,0,0,token,M4bAction.Drop,default,cm,20)&&cap.Utilities.Left.Q.Id==token&&cap.Utilities.Count(0)==3,"full drop keeps item");
 Tick(ref cap,20);Check(cap.Utilities.Count(0)==3&&cap.Utilities.Count(1)==1&&cap.Utilities.Wave==1&&cap.Utilities.NextSpawnAt==40,"full side skipped independent wave");
 var expired=cap.Utilities.Drop(0);expired.ExpiresAt=40;cap.Utilities.SetDrop(0,expired);
 Check(M4bRules.Action(ref cap,0,0,token,M4bAction.Drop,default,cm,40),"expire before drop capacity same tick");Tick(ref cap,40);
 Check(cap.Utilities.Count(0)<=3&&cap.Utilities.Count(1)<=3&&cap.Utilities.Wave==2,"spawn/drop same tick <=3");
 var reject=New();M4bRules.Grant(ref reject.Utilities,0,M4bKind.Glue);token=reject.Utilities.Left.Q.Id;
 Check(!M4bRules.Action(ref reject,0,0,token,M4bAction.Drop,default,reject.Bodies.Left.Motion,0,v=>false)&&reject.Utilities.Left.Q.Id==token,"no floor keeps item");
 var before=cap;M4aRules.ResetRound(ref cap,50,move,ball,physics,body,1);Check(cap.Utilities.Count(0)==0&&cap.Utilities.Count(1)==0&&!cap.Utilities.Left.Q.Exists&&!cap.Utilities.Left.Glove&&cap.Utilities.Left.HealStopId==0&&cap.Utilities.NextSpawnAt==cap.MatchSeconds+20,"round resets stop/items/buff/schedule");
 Check(!M4bRules.Current(cap,"room",before.Loop.MatchGeneration,before.Round,before.Bodies.Left.Generation,before.Bodies.Left.InputGeneration,0),"late round drop request rejected");
 M4bRules.End(ref cap.Utilities);cap.Phase=M0bPhase.MatchEnd;Check(!M4bRules.DropItem(ref cap,0,0,token,cm,50),"terminal rejects drop");
 Debug.Log("[M4b drop-heal] PASS: auto-stop run/crouch, W/Shift release fence, resources/2.5/cancel0/hit priority; fixed-cell drop/ID/own floor/full/no-floor/expiry; shared cap3 independent spawn20;15 remaining pickup/redrop/inventory/pause/wire/old-round. OFFLINE, not Cloud/GUI.");
 }
 public static void Run(){Setup();try{Priority();PickupRouting();Extended();Tuning();DropHeal();}finally{Done();}}

 }
}
