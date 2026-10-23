using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Linq;
using DodgeDislodge.M0a;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
using DodgeDislodge.M6b;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.Editor {
 public static class ChargeMoveJumpChecks {
  public static void AuditBindings(){
   var root=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
   try{var v=root.GetComponent<M1CharacterVisual>();
    File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"charge_bindings.txt"),
     new[]{"Animator "+v.Character.name}.Concat(v.Character.GetComponentsInChildren<Transform>(true).Select(t=>"TRANSFORM "+AnimationUtility.CalculateTransformPath(t,v.Character.transform))).Concat(AnimationUtility.GetCurveBindings(v.NeutralToThrowReady).Select(b=>"CURVE "+b.path+" "+b.propertyName)));
   }finally{PrefabUtility.UnloadPrefabContents(root);}
  }
  static readonly List<string> log=new List<string>();
  static void Check(bool ok,string msg){if(!ok)throw new Exception("[Charge/input] "+msg);log.Add("PASS "+msg);}
  public static void Run(){
   log.Clear();var c=AssetDatabase.LoadAssetAtPath<M1MovementSettings>("Assets/M4c/MovementSettings.asset");
   foreach(bool local in new[]{true,false})foreach(bool ctrl in new[]{true,false}){
    var s=M1MovementRules.Create(c,"charge-fix","A",0,0);var before=s.Feet;
    var u=new M4bSnapshot{Enabled=!local};u.Left.Charging=!local;
    M1MovementRules.Step(ref s,c,new M1MovementInput{Direction=Vector3.forward,Charging=local,Crouch=ctrl,Sprint=true},.1f,0,false,u);
    Check(Mathf.Abs((s.Feet-before).z-c.CrouchSpeed*.1f)<.0001f,"charge speed uses CrouchSpeed local="+local+" ctrl="+ctrl);
    Check(!s.Sprinting,"Shift cannot sprint during charge");
    if(!ctrl)Check(s.Height==c.StandingHeight&&s.Crouch.Progress==0,"slow charge does not change collider or crouch pose");
   }
   var moving=M1MovementRules.Create(c,"charge-fix","A",0,0);M1MovementRules.Step(ref moving,c,new M1MovementInput{Direction=Vector3.forward,JumpPressed=true},.05f,0,false);
   Check(moving.Jumping&&moving.Feet.y>0&&moving.Feet.z>0,"movement and Space same frame jumps and advances");
   var jumpFromCharge=M1MovementRules.Create(c,"charge-fix","A",0,0);M1MovementRules.Step(ref jumpFromCharge,c,new M1MovementInput{Charging=true,Direction=Vector3.forward,JumpPressed=true},.05f,0,false);
   Check(jumpFromCharge.Jumping&&Mathf.Abs(jumpFromCharge.Feet.z-c.WalkSpeed*.05f)<.0001f,"jump retains existing movement after cancelling legal grounded charge");
   M6bPresentationChecks.Run();MaleLocomotionChecks.Run();
   Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"charge_input_checks.txt"),log);
   Debug.Log("CHARGE_INPUT_RULES_PASS");
  }
  // Live UI Toolkit panel/events, before the network fixture disables the frontend.
  public static async Task UiEvents(){
   var ui=M6bMatchUi.Instance;Check(ui&&ui.Ready,"live match UI ready");
   var f=BindingFlags.Instance|BindingFlags.NonPublic;
   var document=ui.GetComponent<UIDocument>().rootVisualElement;var root=ui.Root;var button=root.Q<Button>("match-menu");
   ui.enabled=false;typeof(M6bMatchUi).GetField("active",f).SetValue(ui,true);
   typeof(M6bMatchUi).GetProperty("ScreenState").SetValue(ui,M6bScreen.Hud);
   root.style.display=DisplayStyle.Flex;root.Q("hud").SetEnabled(true);root.Q("overlay").style.display=DisplayStyle.None;
   await Task.Yield();await Task.Yield();
   typeof(M6bMatchUi).GetMethod("Subscribe",f).Invoke(ui,null);
   Check(!button.focusable&&button.tabIndex<0,"HUD menu is pointer-only; WASD/Space cannot select it");
   Check(root.panel!=null,"real UI Toolkit runtime panel attached");
   var fence=(M6bInputFence)typeof(M6bMatchUi).GetField("inputFence",f).GetValue(ui);fence.Block(false,true,false);fence.Block(false,true,false);
   M0aSessionController.Instance.ExternalUiBlocksInput=false;
   // Force the stale focus seen in the old build, then send actual navigation events.
   button.focusable=true;button.Focus();
   Check(root.panel.focusController.focusedElement==button,"reproduced stale orange HUD button focus");
   using(var e=NavigationMoveEvent.GetPooled(Vector2.down))button.SendEvent(e);
   Check(root.panel.focusController.focusedElement!=button,"WASD navigation clears stale HUD focus");
   Check(!fence.Block(false,true,true)&&!M0aSessionController.Instance.ExternalUiBlocksInput,"WASD handoff does not fence held Space/charge");
   button.Focus();using(var e=NavigationSubmitEvent.GetPooled())button.SendEvent(e);
   Check(!(bool)typeof(M6bMatchUi).GetField("menu",f).GetValue(ui),"Space submit cannot open HUD menu");
   Check(!fence.Block(false,true,true)&&!M0aSessionController.Instance.ExternalUiBlocksInput,"Space submit does not latch gameplay block");
   button.focusable=false;
   Check((bool)typeof(M6bMatchUi).GetMethod("CanAct",f).Invoke(ui,null),"fixture menu action available");
   using(var e=PointerDownEvent.GetPooled(new Event{type=EventType.MouseDown,button=0,mousePosition=button.worldBound.center}))button.SendEvent(e);
   using(var e=PointerUpEvent.GetPooled(new Event{type=EventType.MouseUp,button=0,mousePosition=button.worldBound.center}))button.SendEvent(e);
   Check((bool)typeof(M6bMatchUi).GetField("menu",f).GetValue(ui),"pointer click still opens menu");
   typeof(M6bMatchUi).GetProperty("ScreenState").SetValue(ui,M6bScreen.Menu);
   var primary=root.Q<Button>("primary");root.Q("overlay").style.display=DisplayStyle.Flex;await Task.Yield();await Task.Yield();primary.Focus();
   Check(primary.focusable,"modal buttons retain keyboard accessibility");
   using(var e=NavigationSubmitEvent.GetPooled())primary.SendEvent(e);
   Check(fence.Block(false,true,true),"modal submit retains release fence");
   typeof(M6bMatchUi).GetMethod("Unsubscribe",f).Invoke(ui,null);root.style.display=DisplayStyle.None;
   M0aSessionController.Instance.ExternalUiBlocksInput=false;
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"charge_ui_events.txt"),log);Debug.Log("CHARGE_INPUT_UI_EVENTS_PASS");
  }
 }
}
