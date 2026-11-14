#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M2;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.LowLevel;
namespace DodgeDislodge.M1
{
    // Evidence only. Live runtime camera readback; never graph sampling or gameplay advancement.
    [DefaultExecutionOrder(1000)]
    public sealed class M1GameplayTrialCapture:MonoBehaviour
    {
        public M1Movement Owner,RemoteReader;public M0bMatchState Match,RemoteMatch;public string Folder,Case="startup";
        public Camera GameplayCamera,SideCamera;public bool Side,RemoteView;
        public bool Scripted=true,RecordFrames=true,CaptureEveryFrame;
        public int Width=960,Height=540;public bool CompactArenaLabel;public string CompactTrialLabel="ARENA v003";
        public bool FastJpeg,AuditMeshes=true;
        public bool MatchPipelineAA=true;
        public bool ReadNormalGameplayFrame;
        RenderTexture normalTarget,previousCameraTarget;
        void PrepareNormalTarget(){
            if(!ReadNormalGameplayFrame||!GameplayCamera)return;
            int samples=MatchPipelineAA&&GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset p?p.msaaSampleCount:1;
            if(!normalTarget||normalTarget.width!=Width||normalTarget.height!=Height||normalTarget.antiAliasing!=samples){
                if(!normalTarget)previousCameraTarget=GameplayCamera.targetTexture;else{normalTarget.Release();Destroy(normalTarget);}
                normalTarget=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=samples};normalTarget.Create();
            }
            GameplayCamera.targetTexture=normalTarget;GameplayCamera.aspect=(float)Width/Height;
            GameplayCamera.cullingMask=(GameplayCamera.cullingMask&~(1<<30)&~(1<<31))|(1<<(RemoteView?31:30));
        }
        public bool SawVisualOverlap;
        public bool FrameVisualOverlap {get;private set;}
        public bool HighFlightView,TraceBall; public float TestCharge;public float EvidenceSideYaw;
        public bool BallCloseup;public M0d.M0dArena BallArena;
        public bool RagdollViews;public bool RagdollDebugPass;public bool RagdollCloseupPass;
        public RenderTexture UiOverlay;
        [NonSerialized]public Action UiRefresh;
        [NonSerialized]public Action FrameAudit;
        LineRenderer flightTrail; ulong trailShot; readonly System.Collections.Generic.List<Vector3> trailPoints=new System.Collections.Generic.List<Vector3>();
        StreamWriter log;double next;int image;string frames;Vector3[] hairHeadLocal;Transform head;
        static M1GameplayTrialCapture current;
        [Serializable]public class Row{
            public string test,view,phase,hair,bodyPhase;public byte character;public int image,frame,hp,remoteHp,renderers,materials,submeshes,triangles,visibleHair;
            public double realtime;public float progress,remoteProgress,visualProgress,remoteVisualProgress,height,visualTop,bodyTop,hips,charge,throwProgress,handBallDistance,headError;
            public bool focused,canControl,allowed,rootMotion,modelVisible,capsuleEnabled,cosmeticCollider,readerModelVisible,rootFixed,charging,paused,visualSurfaceOverlap,capsuleOverlap,canDamage,allSkinUpdates,meshAuditPerformed;
            public float capsuleBallGap,renderedCapsuleBallGap;public Quaternion rootRotation;public Vector3 renderedBall,readerDisplayFeet;
            public ulong generation,remoteGeneration,shot,hits;public Vector3 feet,displayFeet,aim,modelPosition,modelScale,ball;public string ballMode,shotKind;
            public bool highLevel;public uint wallBounces;public Vector3 ballVelocity;public float launchSpeed,testCharge,speed,cycleRate,jumpProgress,dashProgress;
            public float gripBefore,gripAfter,gripReach,releaseProgress,releaseWeight;public bool gripActive;public ulong releaseShot;public int releaseStarts;
            public Vector3 ballPixel;public float ballDiameterPixels;
        }
        TextMesh[] labels;
        void Start(){
            Directory.CreateDirectory(Folder);frames=Path.Combine(Folder,"Frames");Directory.CreateDirectory(frames);log=new StreamWriter(Path.Combine(Folder,"frames.jsonl"));log.AutoFlush=true;
            head=Owner.GetComponent<M1CharacterVisual>().Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Head");
            labels=new[]{GameplayCamera,SideCamera}.Select(c=>{var label=new GameObject("TEST_EVIDENCE_HUD").AddComponent<TextMesh>();label.transform.SetParent(c.transform,false);label.transform.localPosition=new Vector3(-c.orthographicSize*16f/9+.1f,c.orthographicSize-.1f,2);label.anchor=TextAnchor.UpperLeft;label.color=new Color(.025f,.035f,.05f,1);label.characterSize=c.orthographicSize*.010f;label.fontSize=40;label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;return label;}).ToArray();
            current=this;var loop=PlayerLoop.GetCurrentPlayerLoop();RemoveHook(ref loop);
            if(!AddHook(ref loop))throw new InvalidOperationException("No FinishFrameRendering stage found for evidence recorder");PlayerLoop.SetPlayerLoop(loop);
        }
        static bool AddHook(ref PlayerLoopSystem loop){
            if(loop.subSystemList==null)return false;var list=loop.subSystemList.ToList();
            for(int i=0;i<list.Count;i++){if(list[i].type?.Name=="FinishFrameRendering"){list.Insert(i+1,new PlayerLoopSystem{type=typeof(M1GameplayTrialCapture),updateDelegate=AfterRendererUpdate});loop.subSystemList=list.ToArray();return true;}var child=list[i];if(AddHook(ref child)){list[i]=child;loop.subSystemList=list.ToArray();return true;}}
            return false;
        }
        static void RemoveHook(ref PlayerLoopSystem loop){if(loop.subSystemList==null)return;var list=loop.subSystemList.Where(s=>s.type!=typeof(M1GameplayTrialCapture)).ToArray();for(int i=0;i<list.Length;i++)RemoveHook(ref list[i]);loop.subSystemList=list;}
        static void AfterRendererUpdate(){if(current&&current.enabled)current.CaptureFrame();}
        void FrameBallCloseup(){var a=BallArena?BallArena:M0d.M0dArena.Instance;if(a&&a.TryRenderedBall(out var p)){SideCamera.orthographicSize=.42f;var aim=(RemoteView?RemoteReader:Owner).PresentationSnapshot.Aim.normalized;var offset=aim*.75f+Vector3.Cross(Vector3.up,aim)*1.15f+Vector3.up*.35f;SideCamera.transform.SetPositionAndRotation(p+offset,Quaternion.LookRotation(-offset));}}
        void LateUpdate(){if(labels==null||!Owner||!RemoteReader||!Match)return;
                if(BallCloseup)FrameBallCloseup();
                if(HighFlightView||TraceBall){var b=Match.Snapshot.Ball;
                    if(!flightTrail){flightTrail=new GameObject("TEST authority ball trajectory").AddComponent<LineRenderer>();flightTrail.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));flightTrail.sharedMaterial.SetColor("_BaseColor",new Color(1,.2f,.05f));flightTrail.widthMultiplier=.035f;}
                    if(trailShot!=b.ShotId||b.Mode==M0d.M0dBallMode.Held){trailShot=b.ShotId;trailPoints.Clear();}
                    if(b.Mode!=M0d.M0dBallMode.Held&&b.Mode!=M0d.M0dBallMode.Absent&&(trailPoints.Count==0||Vector3.Distance(trailPoints[trailPoints.Count-1],b.Position)>.025f)){trailPoints.Add(b.Position);if(trailPoints.Count>600)trailPoints.RemoveAt(0);}
                    flightTrail.positionCount=trailPoints.Count;flightTrail.SetPositions(trailPoints.ToArray());
                }
                var state=(RemoteView?RemoteReader:Owner).PresentationSnapshot;foreach(var label in labels){label.gameObject.SetActive(label.transform.parent==(Side?SideCamera:GameplayCamera).transform);label.text=$"CHARACTER GAMEPLAY TRIAL / NGO+UTP LOOPBACK / {(Scripted?"scripted":"human")} input\n{Case} / {(RemoteView?"Reader":"Owner")} {(Side?"Side":"Gameplay")}\n{state.Crouch.Phase} p={state.Crouch.Progress:F3} capsule={state.Height:F3}m\nspeed={new Vector2(state.Velocity.x,state.Velocity.z).magnitude:F2}m/s jump={state.Jumping} dash={state.Dashing}\n{Match.Snapshot.Ball.Mode}/{Match.Snapshot.Ball.Kind} hits={Match.Snapshot.Ball.HitCount}\nVISUAL != HITBOX; HIGH hit uses capsule contact";
                    var labelCamera=label.GetComponentInParent<Camera>();
                    if(RagdollViews){var live=RemoteView?RemoteMatch:Match;var body=live.Snapshot.Bodies.Left;var visual=live.GetComponent<M3.M3State>()?.Model(0);label.text=$"CHARACTER RAGDOLL / scripted Play Mode / NGO+UTP localhost\n{Case} / {(RagdollCloseupPass?"PEER EFFECTS CLOSEUP":RagdollDebugPass?"PEER PHYSICS DEBUG":RemoteView?"PEER FIXED SIDE":"OWNER GAMEPLAY")}\n{body.Phase} / generation {body.Generation} / HP {live.Snapshot.Left.Hp}\nAuthority={live.CanWrite} / model skins={visual?.ActiveRenderers??0} / floor lift={visual?.FloorLift??0:F3}m\n10 physics parts / 9 joints; @ eyes + orbital stars";if(labelCamera.orthographic){float size=labelCamera.orthographicSize;label.transform.localPosition=new Vector3(-size*16f/9+.1f,size-.1f,2);label.characterSize=size*.010f;}}
                    if(!labelCamera.orthographic){float half=2*Mathf.Tan(labelCamera.fieldOfView*.5f*Mathf.Deg2Rad);label.transform.localPosition=new Vector3(-half*16f/9+.025f,half-.025f,2);label.characterSize=half*.01f;label.color=Color.white;}
                    if(UiOverlay&&!Side){var pos=label.transform.localPosition;pos.y=2*Mathf.Tan(labelCamera.fieldOfView*.5f*Mathf.Deg2Rad)-.28f;label.transform.localPosition=pos;}
                    if(CompactArenaLabel&&labelCamera==GameplayCamera){float half=2*Mathf.Tan(labelCamera.fieldOfView*.5f*Mathf.Deg2Rad);label.anchor=TextAnchor.LowerCenter;label.transform.localPosition=new Vector3(0,-half+.002f,2);label.characterSize=half*.012f;label.text=CompactTrialLabel+" / Unity Play Mode / scripted input / NGO+UTP localhost";}
                    if(BallCloseup&&labelCamera==SideCamera){label.transform.localPosition=new Vector3(-.42f*16/9+.025f,.40f,.5f);label.characterSize=.0042f;label.color=Color.white;}
                    if(HighFlightView){var camera=label.GetComponentInParent<Camera>();label.transform.localPosition=new Vector3(-camera.orthographicSize*16f/9+.15f,camera.orthographicSize-.15f,2);label.characterSize=camera.orthographicSize*.010f;
                        var b=(RemoteView?RemoteMatch:Match).Snapshot.Ball;label.text+=$"\nphase={(b.HoldsHighHeight?"HIGH LEVEL":b.Mode==M0d.M0dBallMode.Attack&&b.WallBounces>0?"POST WALL PHYSICS":b.Mode.ToString())} walls={b.WallBounces} charge={TestCharge:F2}s\ny={b.Position.y:F3} velocity={b.Velocity:F2} launch={b.LaunchSpeed:F2}";}}
        }
        void CaptureFrame(){
            if(log==null||!Owner||!Match||!RemoteMatch||!RemoteReader||!RecordFrames)return;double now=Time.realtimeSinceStartupAsDouble;if(now<next)return;next=now+(CaptureEveryFrame||Case.StartsWith("HIGH_FullCrouch")?0:1.0/24);
            if(!RagdollViews){CaptureOneFrame();return;}
            bool side=Side,remote=RemoteView;Side=false;RemoteView=false;CaptureOneFrame();Side=true;RemoteView=true;
            var state=M3.M3State.Find(RemoteReader.NetworkManager);var model=state?.Model(0);
            // Fixed world camera: do not follow the victim and hide its physical travel.
            SideCamera.orthographicSize=5.5f;SideCamera.transform.SetPositionAndRotation(new Vector3(-3,3.6f,-15),Quaternion.LookRotation(new Vector3(0,-.8f,15)));
            CaptureOneFrame();
            var rig=state?.Rig(0);if(rig!=null&&model!=null){
                bool blocks=state.ShowPhysicsBlocks;
                try{RagdollDebugPass=true;rig.SetVisible(true);CaptureOneFrame();}
                finally{RagdollDebugPass=false;rig.SetVisible(blocks);}
            }
            if(model!=null&&!state.ShowPhysicsBlocks){
                var focus=model.Head.position+Vector3.up*.1f;var forward=model.Root.transform.forward;forward.y=Mathf.Max(.3f,forward.y);var offset=forward.normalized*3+model.Root.transform.right*.5f+Vector3.up*.6f;
                SideCamera.orthographicSize=1.4f;SideCamera.transform.SetPositionAndRotation(focus+offset,Quaternion.LookRotation(-offset));
                try{RagdollCloseupPass=true;CaptureOneFrame();}finally{RagdollCloseupPass=false;}
            }
            Side=side;RemoteView=remote;
        }
        void CaptureOneFrame(){
                double now=Time.realtimeSinceStartupAsDouble;

                // Refresh recorder labels from the same final presentation snapshot as the readback.
                // This only updates camera annotations/traces, never gameplay or the animation graph.
                LateUpdate();

                // After FinishFrameRendering: rigid MeshRenderer matrices are now current too.
                // Running in MonoBehaviour.LateUpdate gave the ball a stale GPU transform.
                // No gameplay step, graph sampling or forced transform update occurs here.
                int samples=MatchPipelineAA&&GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline?pipeline.msaaSampleCount:1;
                bool normal=ReadNormalGameplayFrame&&!Side&&normalTarget;
                var target=normal?normalTarget:RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,samples);var camera=Side?SideCamera:GameplayCamera;camera.aspect=(float)Width/Height;
                camera.cullingMask=(camera.cullingMask&~(1<<28)&~(1<<30)&~(1<<31))|(RagdollDebugPass?0:1<<(RemoteView?31:30));
                if(RagdollViews&&(RagdollDebugPass||(RemoteView?RemoteMatch:Match).GetComponent<M3.M3State>().ShowPhysicsBlocks))camera.cullingMask|=1<<28;
                for(int slot=0;slot<2;slot++){var a=Match.GetComponent<M3.M3State>()?.Rig(slot);if(a!=null)foreach(var part in a.Parts){var shape=part.GetComponentInChildren<Renderer>();if(RagdollViews)shape.gameObject.layer=28;shape.forceRenderingOff=RemoteView;}var b=RemoteMatch.GetComponent<M3.M3State>()?.Rig(slot);if(b!=null)foreach(var part in b.Parts){var shape=part.GetComponentInChildren<Renderer>();if(RagdollViews)shape.gameObject.layer=28;shape.forceRenderingOff=!RemoteView;}}
                if(!normal)RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});var previous=RenderTexture.active;
                RenderTexture resolved=null;if(samples>1){resolved=RenderTexture.GetTemporary(Width,Height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);Graphics.Blit(target,resolved);}
                RenderTexture.active=resolved?resolved:target;
                var tex=new Texture2D(Width,Height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,Width,Height),0,0);tex.Apply();
                if(UiOverlay&&!Side){RenderTexture.active=UiOverlay;var overlay=new Texture2D(Width,Height,TextureFormat.RGBA32,false);overlay.ReadPixels(new Rect(0,0,Width,Height),0,0);overlay.Apply();var ui=overlay.GetPixels32();var scene=tex.GetPixels32();for(int i=0;i<scene.Length;i++){int inv=255-ui[i].a;scene[i]=new Color32((byte)Mathf.Min(255,ui[i].r+scene[i].r*inv/255),(byte)Mathf.Min(255,ui[i].g+scene[i].g*inv/255),(byte)Mathf.Min(255,ui[i].b+scene[i].b*inv/255),255);}tex.SetPixels32(scene);tex.Apply();Destroy(overlay);}
                File.WriteAllBytes(Path.Combine(frames,image.ToString("D6")+(FastJpeg?".jpg":".png")),FastJpeg?tex.EncodeToJPG(95):tex.EncodeToPNG());Destroy(tex);RenderTexture.active=previous;if(resolved)RenderTexture.ReleaseTemporary(resolved);if(!normal)RenderTexture.ReleaseTemporary(target);
                var v=(RemoteView?RemoteReader:Owner).GetComponent<M1CharacterVisual>();var rv=RemoteReader.GetComponent<M1CharacterVisual>();var s=Owner.PresentationSnapshot;var rs=RemoteReader.PresentationSnapshot;var match=(RagdollViews&&RemoteView?RemoteMatch:Match).Snapshot;
                var ballObject=(BallArena?BallArena:M0d.M0dArena.Instance).RenderedBall;
                var drawnBall=ballObject?ballObject.transform.position:match.Ball.Position;
                head=v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Head");
                var skins=v.Character.GetComponentsInChildren<SkinnedMeshRenderer>();float top=0,bodytop=0,error=0;bool overlap=false;
                foreach(var r in skins){if(!AuditMeshes){top=Mathf.Max(top,r.bounds.max.y);if(r.name.Contains("Body"))bodytop=r.bounds.max.y;continue;}var mesh=new Mesh();r.BakeMesh(mesh);var world=mesh.vertices.Select(p=>r.transform.TransformPoint(p)).ToArray();float y=world.Max(p=>p.y);top=Mathf.Max(top,y);if(r.name.Contains("Body"))bodytop=y;
                    else if(v.HairIndex==0){var local=world.Select(head.InverseTransformPoint).ToArray();if(hairHeadLocal==null)hairHeadLocal=local;else for(int j=0;j<local.Length;j++)error=Mathf.Max(error,Vector3.Distance(local[j],hairHeadLocal[j]));}
                    if(Case.StartsWith("HIGH_FullCrouch")&&match.Ball.Mode==DodgeDislodge.M0d.M0dBallMode.Attack){var tris=mesh.triangles;float radius=M0d.M0dArena.Instance.Settings.Radius;for(int j=0;j<tris.Length&&!overlap;j+=3)overlap=TriangleDistanceSquared(drawnBall,world[tris[j]],world[tris[j+1]],world[tris[j+2]])<radius*radius;}
                    Destroy(mesh);}
                var rigidHair=v.Character.GetComponent<M1HairPresentation>()?.ActiveRenderer as MeshRenderer;
                bool rigidVisible=rigidHair&&rigidHair.enabled&&rigidHair.gameObject.activeInHierarchy;
                var rigidMesh=rigidVisible?rigidHair.GetComponent<MeshFilter>().sharedMesh:null;
                if(rigidVisible)top=Mathf.Max(top,rigidHair.bounds.max.y);
                var root=v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Root");var hips=v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Hips");var hand=v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Hand.R");
                float lineY=Mathf.Clamp(match.Ball.Position.y,s.Feet.y+s.Radius,s.Feet.y+s.Height-s.Radius);float gap=Vector3.Distance(match.Ball.Position,new Vector3(s.Feet.x,lineY,s.Feet.z))-s.Radius-M0d.M0dArena.Instance.Settings.Radius;
                float drawnY=Mathf.Clamp(drawnBall.y,s.Feet.y+s.Radius,s.Feet.y+s.Height-s.Radius);float drawnGap=Vector3.Distance(drawnBall,new Vector3(s.Feet.x,drawnY,s.Feet.z))-s.Radius-M0d.M0dArena.Instance.Settings.Radius;
                SawVisualOverlap|=overlap&&drawnGap>0&&match.Ball.CanDamage;
                var row=new Row{test=Case,view=RagdollCloseupPass?"Reader_Closeup":RagdollDebugPass?"Reader_Debug":(RemoteView?"Reader_":"Owner_")+(Side?"Side":"Gameplay"),phase=s.Crouch.Phase.ToString(),image=image++,frame=Time.frameCount,realtime=now,hp=match.Left.Hp,remoteHp=RemoteMatch.Snapshot.Left.Hp,
                    ballPixel=Vector3.Scale(camera.WorldToViewportPoint(drawnBall),new Vector3(Width,Height,1)),ballDiameterPixels=Mathf.Abs(camera.WorldToViewportPoint(drawnBall+camera.transform.up*M0d.M0dArena.Instance.Settings.Radius).y-camera.WorldToViewportPoint(drawnBall-camera.transform.up*M0d.M0dArena.Instance.Settings.Radius).y)*Height,
                    gripBefore=v.GripSurfaceGapBefore,gripAfter=v.GripSurfaceGapAfter,gripReach=v.GripReachError,gripActive=v.GripActive,releaseProgress=v.PresentedReleaseProgress,releaseWeight=v.PresentedReleaseWeight,releaseShot=v.PresentedReleaseShot,releaseStarts=v.ReleaseStarts,
                    speed=v.PresentedSpeed,cycleRate=v.PresentedCycleRate,jumpProgress=s.Jumping?s.JumpElapsed/Mathf.Max(.001f,s.JumpSeconds):0,dashProgress=s.Dashing?s.DashElapsed/Mathf.Max(.001f,s.DashSeconds):0,highLevel=match.Ball.HoldsHighHeight,wallBounces=match.Ball.WallBounces,ballVelocity=match.Ball.Velocity,launchSpeed=match.Ball.LaunchSpeed,testCharge=TestCharge,
                    progress=s.Crouch.Progress,remoteProgress=rs.Crouch.Progress,visualProgress=v.PresentedCrouch,remoteVisualProgress=rv.PresentedCrouch,height=Owner.GetComponent<CapsuleCollider>().height,visualTop=top,bodyTop=bodytop,hips=hips.position.y,
                    focused=Application.isFocused,canControl=M0aSessionController.Instance.CanControl,allowed=Owner.GameplayAllowed,rootMotion=v.Character.applyRootMotion,modelVisible=v.ModelVisible,readerModelVisible=rv.ModelVisible,capsuleEnabled=Owner.GetComponent<CapsuleCollider>().enabled,
                    cosmeticCollider=v.Character.GetComponentsInChildren<Collider>(true).Length>0,generation=s.BodyGeneration,remoteGeneration=rs.BodyGeneration,feet=s.Feet,displayFeet=Owner.PresentationFeet,aim=s.Aim,modelPosition=v.Character.transform.position,modelScale=v.Character.transform.lossyScale,
                    rootFixed=root.localPosition.sqrMagnitude<1e-8f&&Vector3.Distance(root.localScale,Vector3.one)<1e-5f,rootRotation=root.localRotation,visualSurfaceOverlap=overlap,meshAuditPerformed=AuditMeshes,capsuleOverlap=gap<0,capsuleBallGap=gap,renderedCapsuleBallGap=drawnGap,renderedBall=drawnBall,readerDisplayFeet=RemoteReader.PresentationFeet,canDamage=match.Ball.CanDamage,allSkinUpdates=v.Character.GetComponentsInChildren<SkinnedMeshRenderer>(true).All(r=>r.updateWhenOffscreen&&r.forceMatrixRecalculationPerRender),ball=match.Ball.Position,ballMode=match.Ball.Mode.ToString(),shotKind=match.Ball.Kind.ToString(),shot=match.Ball.ShotId,hits=match.Ball.HitCount,
                    character=v.PresentedCharacter,charging=M2Prototype.Instance.Charge.Active,charge=M2Prototype.Instance.Charge.Seconds,throwProgress=v.PresentedThrowProgress,handBallDistance=Vector3.Distance(hand.position,match.Ball.Position),visibleHair=v.VisibleHairCount,hair=M1CharacterVisual.HairNames[v.HairIndex],
                    bodyPhase=match.Bodies.Left.Phase.ToString(),renderers=skins.Length+(rigidVisible?1:0),materials=skins.SelectMany(r=>r.sharedMaterials).Concat(rigidVisible?rigidHair.sharedMaterials:Array.Empty<Material>()).Distinct().Count(),submeshes=skins.Sum(r=>r.sharedMesh.subMeshCount)+(rigidMesh?rigidMesh.subMeshCount:0),triangles=skins.Sum(r=>r.sharedMesh.triangles.Length/3)+(rigidMesh?rigidMesh.triangles.Length/3:0),headError=error,paused=match.GameplayPaused};
                FrameVisualOverlap=overlap;
                string json=JsonUtility.ToJson(row);log.WriteLine(json);File.WriteAllText(Path.Combine(Folder,"state.json"),json);FrameAudit?.Invoke();
        }
        static float SegmentDistanceSquared(Vector3 p,Vector3 a,Vector3 b){var edge=b-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,edge)/Mathf.Max(1e-12f,edge.sqrMagnitude));return (p-(a+t*edge)).sqrMagnitude;}
        static float TriangleDistanceSquared(Vector3 p,Vector3 a,Vector3 b,Vector3 c){
            var ab=b-a;var ac=c-a;var n=Vector3.Cross(ab,ac);float d00=Vector3.Dot(ab,ab),d01=Vector3.Dot(ab,ac),d11=Vector3.Dot(ac,ac);float denominator=d00*d11-d01*d01;
            if(n.sqrMagnitude>1e-14f&&denominator>1e-14f){var q=p-n*(Vector3.Dot(p-a,n)/n.sqrMagnitude);var aq=q-a;float d20=Vector3.Dot(aq,ab),d21=Vector3.Dot(aq,ac);float v=(d11*d20-d01*d21)/denominator,w=(d00*d21-d01*d20)/denominator;if(v>=0&&w>=0&&v+w<=1)return(p-q).sqrMagnitude;}
            return Mathf.Min(SegmentDistanceSquared(p,a,b),Mathf.Min(SegmentDistanceSquared(p,a,c),SegmentDistanceSquared(p,b,c)));
        }
        void Update(){PrepareNormalTarget();UiRefresh?.Invoke();if(Application.isFocused&&Keyboard.current?.f5Key.wasPressedThisFrame==true)Side=!Side;
            if(!GameplayCamera||!SideCamera||!Owner||!RemoteMatch||!Match||!RemoteReader)return;
            GameplayCamera.enabled=!Side;SideCamera.enabled=Side;
            if(BallCloseup)return;
            if(HighFlightView){SideCamera.orthographicSize=8;SideCamera.transform.SetPositionAndRotation(new Vector3(0,8,-22),Quaternion.LookRotation(new Vector3(0,-7,22)));return;}
            var feet=(RemoteView?RemoteReader:Owner).PresentationFeet;float top=feet.y+2;var body=Match.Snapshot.Bodies.Left;
            if(body.Enabled&&body.Phase!=M3.M3Phase.Playing){feet=body.Bone(0).Position;feet.y=0;top=0;for(int i=0;i<M3.M3RigDefinition.Count;i++)top=Mathf.Max(top,body.Bone(i).Position.y+M3.M3Rules.Size(i).magnitude*.5f);}
            float middle=top*.5f;SideCamera.orthographicSize=Mathf.Max(1.65f,middle+.25f);
            SideCamera.transform.SetPositionAndRotation(new Vector3(feet.x,middle,feet.z)+Quaternion.Euler(0,EvidenceSideYaw,0)*new Vector3(0,.35f,-5),Quaternion.LookRotation(Quaternion.Euler(0,EvidenceSideYaw,0)*new Vector3(0,-.35f,5)));
        }
        void OnGUI(){if(!Owner||!Match)return;var s=Owner.PresentationSnapshot;var m=Match.Snapshot;
            GUI.Box(new Rect(10,10,Screen.width-20,92),$"CHARACTER GAMEPLAY TRIAL / local NGO+UTP, Auth/Lobby fixture / {Case}\n{(Side?"Side":"Gameplay")} F5 view | {s.Crouch.Phase} p={s.Crouch.Progress:F3} capsule={s.Height:F3} m | body={m.Bodies.Left.Phase} gen={s.BodyGeneration} | HP={m.Left.Hp}\nBall={m.Ball.Mode}/{m.Ball.Kind} hits={m.Ball.HitCount} | charge={M2Prototype.Instance?.Charge.Seconds:F2} | rig visual != capsule silhouette");}
        public void StopCapture(){enabled=false;log?.Dispose();log=null;if(normalTarget){if(GameplayCamera)GameplayCamera.targetTexture=previousCameraTarget;normalTarget.Release();Destroy(normalTarget);normalTarget=null;}if(current==this){current=null;var loop=PlayerLoop.GetCurrentPlayerLoop();RemoveHook(ref loop);PlayerLoop.SetPlayerLoop(loop);}}
        void OnDestroy(){StopCapture();}
    }
}
#endif
