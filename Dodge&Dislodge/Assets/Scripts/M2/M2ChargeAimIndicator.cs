using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
using UnityEngine;
using UnityEngine.Rendering;
namespace DodgeDislodge.M2 {
 // Local presentation. Never polls input, writes charge, movement, ball or network state.
 [DefaultExecutionOrder(300),DisallowMultipleComponent,RequireComponent(typeof(M1Movement))]
 public sealed class M2ChargeAimIndicator:MonoBehaviour {
  public M2ChargeAimSettings Settings;
  public bool Visible=>line&&line.enabled;
  public LineRenderer Renderer=>line;
  public float NormalizedCharge{get;private set;}
  public float DisplayLength{get;private set;}
  public M0dShotKind DisplayKind{get;private set;}
  M1Movement movement;LineRenderer line;Gradient gradient;
  bool armed,scoped;string room;ulong matchGeneration,bodyGeneration;int round;
  M0dShotKind gradientKind;M2ChargeAimSettings gradientSettings;float gradientOpacity=-1;
  void Awake(){movement=GetComponent<M1Movement>();}
  void Hide(){if(line)line.enabled=false;NormalizedCharge=0;DisplayLength=0;}
  void Retire(){Hide();armed=scoped=false;if(line){Destroy(line.gameObject);line=null;}}
  void OnDisable(){Retire();}
  void OnDestroy(){Retire();}
  void LateUpdate(){
   var local=M0aSessionController.Instance;var manager=movement?movement.NetworkManager:null;
   // IsOwner is scoped to this NetworkManager. Match/ball authority is irrelevant.
   bool own=movement&&movement.IsSpawned&&movement.IsOwner&&movement.IsLocalPlayer
    &&manager&&manager==local?.Netcode&&manager.IsConnectedClient&&!manager.ShutdownInProgress
    &&movement.OwnerClientId==manager.LocalClientId&&manager.LocalClient?.PlayerObject==movement.NetworkObject
    &&movement.Snapshot.AuthenticationId.ToString()==local.PlayerId;
   if(!own){Retire();return;}
   var prototype=M2Prototype.Instance;var charge=prototype?.Charge;var match=M0bMatchState.FindFor(manager);
   if(charge==null||match?.Ready!=true||local.Recovery==null||match.Snapshot.RoomId.ToString()!=local.Recovery.RoomId){Retire();return;}
   var s=match.Snapshot;var motion=movement.PresentationSnapshot;int slot=s.FindSlot(local.PlayerId);
   bool changed=scoped&&(room!=s.RoomId.ToString()||round!=s.Round||matchGeneration!=s.Loop.MatchGeneration||bodyGeneration!=motion.BodyGeneration);
   if(!scoped||changed){room=s.RoomId.ToString();round=s.Round;matchGeneration=s.Loop.MatchGeneration;bodyGeneration=motion.BodyGeneration;scoped=true;if(changed)armed=false;}
   // A newly owned/spawned body must observe idle before accepting a charge edge.
   // An active charge left over from the previous body cannot create a new indicator.
   if(!charge.Active){armed=true;Hide();return;}
   var engine=match.GetComponent<M0dBallState>();var physics=M0dArena.Instance?M0dArena.Instance.Settings:null;
   bool currentBody=M3Rules.Allows(s,slot)&&(!s.Bodies.Enabled||s.Bodies.Body(slot).Generation==motion.BodyGeneration);
   bool valid=armed&&Settings&&Settings.Material&&physics&&local.CanControl&&!local.InputBlocked
    &&engine?.Playable==true&&!s.GameplayPaused&&s.Phase==M0bPhase.Playing&&currentBody&&motion.CanThrow
    &&s.Ball.Mode==M0dBallMode.Held&&s.Ball.Loop.HolderSlot==slot&&s.Ball.Loop.HolderId.ToString()==local.PlayerId
    &&charge.Generation==s.Ball.ResetGeneration&&(charge.Kind==M0dShotKind.Low||charge.Kind==M0dShotKind.High);
   if(!valid){Hide();return;}
   var aim=Vector3.ProjectOnPlane(motion.Aim,Vector3.up);if(aim.sqrMagnitude<.001f){Hide();return;}aim.Normalize();
   bool wasVisible=Visible;EnsureLine();ApplyGradient(charge.Kind);
   NormalizedCharge=Mathf.Clamp01(charge.Seconds/Mathf.Max(.01f,DodgeDislodge.M4b.M4bRules.ChargeSeconds(s,slot)));
   float target=Mathf.Lerp(Settings.MinimumLength,Mathf.Max(Settings.MinimumLength,Settings.MaximumLength),NormalizedCharge);
   DisplayLength=!wasVisible||Settings.LengthSmoothSeconds<=0||NormalizedCharge>=1?target:Mathf.Lerp(DisplayLength,target,1-Mathf.Exp(-Time.unscaledDeltaTime/Settings.LengthSmoothSeconds));
   // Use the launch corridor, not the laterally offset held-ball/grip position.
   var start=M0dBallRules.LaunchPosition(physics,motion.Feet,aim,charge.Kind,motion.Crouch.Progress)+aim*Settings.StartOffset;
   if(charge.Kind==M0dShotKind.Low)start.y=Settings.GroundY+Settings.LowLift;
   // A flat horizontal ribbon rather than a strip that rotates to face the camera.
   line.transform.rotation=Quaternion.LookRotation(Vector3.up,aim);
   line.widthMultiplier=Settings.Width;line.SetPosition(0,start);line.SetPosition(1,start+aim*DisplayLength);line.enabled=true;DisplayKind=charge.Kind;
  }
  void EnsureLine(){
   if(line)return;
   var go=new GameObject("Charge aim - LOCAL ONLY");go.layer=2; // Ignore Raycast; no physics components.
   go.transform.SetParent(transform,false);line=go.AddComponent<LineRenderer>();line.enabled=false;
   line.useWorldSpace=true;line.positionCount=2;line.widthCurve=AnimationCurve.Constant(0,1,1);
   line.numCapVertices=line.numCornerVertices=0;line.alignment=LineAlignment.TransformZ;line.textureMode=LineTextureMode.Stretch;
   line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.generateLightingData=false;
   line.lightProbeUsage=LightProbeUsage.Off;line.reflectionProbeUsage=ReflectionProbeUsage.Off;
   line.sharedMaterial=Settings.Material;gradient=new Gradient();gradientSettings=null;
  }
  void ApplyGradient(M0dShotKind kind){
   if(gradientSettings==Settings&&gradientKind==kind&&gradientOpacity==Settings.Opacity)return;
   var source=kind==M0dShotKind.High?Settings.High:Settings.Low;var keys=source.alphaKeys;
   for(int i=0;i<keys.Length;i++)keys[i].alpha*=Settings.Opacity;
   gradient.SetKeys(source.colorKeys,keys);line.colorGradient=gradient;line.sharedMaterial=Settings.Material;
   gradientKind=kind;gradientSettings=Settings;gradientOpacity=Settings.Opacity;
  }
 }
}
