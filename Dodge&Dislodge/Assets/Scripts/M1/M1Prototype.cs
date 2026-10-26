using UnityEngine;
using UnityEngine.InputSystem;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
namespace DodgeDislodge.M1
{
    [DefaultExecutionOrder(-1000)]
    public sealed class M1Prototype : MonoBehaviour
    {
        public static M1Prototype Instance{get;private set;}
        public M1MovementSettings Settings;
        public Camera CourtCamera;
        public float FramingHeight=7, CameraMargin=0.8f;
        public bool BroadcastCamera=true;
        public float BroadcastPitch=35,BroadcastFov=48,BroadcastActionHeight=4.2f;
        public float BroadcastHorizontalFill=.92f,BroadcastVerticalFill=.80f;
        public float BroadcastTargetHeight=-1;
        private bool _debug;
        public Rect HudRect=>new Rect((Screen.width-410)*0.5f,DodgeDislodge.M4a.M4aMatchLoop.Find(M0aSessionController.Instance?.Netcode)?.Panel.yMax+8??12,410,_debug?156:65);
        private void Awake(){Instance=this;}
        private void OnDestroy(){if(Instance==this)Instance=null;}
        public static bool TryAim(Vector3 feet,out Vector3 aim)
        {
            aim=default;var mouse=Mouse.current;var camera=Instance?.CourtCamera?Instance.CourtCamera:Camera.main;var local=M0aSessionController.Instance;
            if(mouse==null || camera==null || Instance==null)return false;
            var p=mouse.position.ReadValue();
            if(p.x<0||p.x>Screen.width||p.y<0||p.y>Screen.height)return false;
            if(M0dArena.Instance?.MouseOverUi(p)==true)return false;
            return M1CameraControls.FloorAim(camera,p,feet,Instance.Settings.CourtHalfWidth,Instance.Settings.CourtHalfDepth,out aim);
        }
        public static float FrameSize(float aspect,float width,float depth,float height,float margin)
            => Mathf.Max((width+margin)/Mathf.Max(0.05f,aspect),
                depth*Mathf.Sin(60*Mathf.Deg2Rad)+height*0.25f+margin);
        private void LateUpdate()
        {
            if(CourtCamera==null)return;
            if(BroadcastCamera){M1CameraControls.FrameBroadcast(CourtCamera,(float)Screen.width/Mathf.Max(1,Screen.height),Settings.CourtHalfWidth,Settings.CourtHalfDepth,BroadcastActionHeight,BroadcastPitch,BroadcastFov,CameraMargin,BroadcastHorizontalFill,BroadcastVerticalFill,BroadcastTargetHeight);return;}
            CourtCamera.rect=new Rect(0,0,1,1);CourtCamera.orthographic=true;
            CourtCamera.transform.SetPositionAndRotation(new Vector3(0,20+FramingHeight*0.5f,-20/Mathf.Tan(60*Mathf.Deg2Rad)),Quaternion.Euler(60,0,0));
            CourtCamera.orthographicSize=FrameSize((float)Screen.width/Mathf.Max(1,Screen.height),
                Settings.CourtHalfWidth,Settings.CourtHalfDepth,FramingHeight,CameraMargin);
        }
        private void OnGUI()
        {
            if (DodgeDislodge.M0a.M0aSessionController.Instance?.HidePrototypeUi == true) return;
            var c=M0aSessionController.Instance;var m=M0bMatchState.FindFor(c?.Netcode);var r=m?.GetComponent<M0cRecoveryState>();
            M1Movement body=null;
            if(c?.Netcode?.SpawnManager!=null)foreach(var o in c.Netcode.SpawnManager.SpawnedObjects.Values)
                if(o.IsPlayerObject && o.OwnerClientId==c.Netcode.LocalClientId && o.TryGetComponent<M1Movement>(out var movement))body=movement;
            var s=body?.Snapshot??default;
            var held=r?.Ready==true?r.Snapshot:c?.Recovery.CachedRecovery??default;
            int slot=m?.Ready==true?m.FindSlot(c.PlayerId):c?.Recovery.CachedMatch.FindSlot(c.PlayerId)??-1;
            if(slot>=0 && (held.Stage!=M0cRecoveryStage.Running || !s.Enabled))s=held.Peer(slot).Motion;
            var match=c?.Recovery.LocalStopped==true?c.Recovery.CachedMatch:m?.Ready==true?m.Snapshot:c?.Recovery.CachedMatch??default;
            double now=c?.Recovery.Now??0;
            string status=c?.Recovery.LocalStopped==true?"LOCAL MATCH STOPPED":match.Phase==M0bPhase.MatchEnd?"MATCH END":held.Stage==M0cRecoveryStage.ResumeCountdown?"RESUME "+System.Math.Max(0,held.ResumeAt-now).ToString("F1")+"s":held.Stage==M0cRecoveryStage.Reconnecting?"RECONNECT "+System.Math.Max(0,held.Deadline-now).ToString("F1")+"s":r?.GameplayPaused!=false?"PAUSED":match.Loop.Enabled&&match.Phase!=M0bPhase.Playing?"LOCKED "+match.Phase:held.Stage.ToString();
            GUILayout.BeginArea(HudRect,GUI.skin.box);
            if(GUILayout.Button(_debug?"M1 movement DEBUG [-]":"M1 | WASD Shift Ctrl Space C [+]"))_debug=!_debug;
            if(!match.Initialized){GUILayout.Label("Create/join room; M4a: both Ready. Older scene: start in ball panel.");GUILayout.EndArea();return;}
            GUILayout.Label($"HP {match.Left.Hp}/{match.Right.Hp} | stamina {s.Stamina:F2}/{Settings.StaminaCapacity:F0} | dash {(s.DashCooldown<=0?"READY":s.DashCooldown.ToString("F2")+"s")} | {status}");
            if(_debug)
            {
                GUILayout.Label($"Speed {new Vector2(s.Velocity.x,s.Velocity.z).magnitude:F2} | grounded {s.Grounded} | crouch {s.Crouched}");
                GUILayout.Label($"sprint {s.Sprinting} / jump {s.Jumping} {s.JumpElapsed:F3}s / dash {s.Dashing} {s.DashElapsed:F3}s");
                GUILayout.Label($"Collider r={s.Radius:F2} h={s.Height:F2} | feet {s.Feet:F2} | stamina wait {s.StaminaWait:F2}s");
                GUILayout.Label($"Auth slot {c?.LocalSide} / motion revision {s.Revision} epoch {s.Epoch} | ball controls: see ball panel");
            }
            GUILayout.EndArea();
        }
    }
}
