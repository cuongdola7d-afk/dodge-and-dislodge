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
        public bool Scripted=true,RecordFrames=true;
        public bool SawVisualOverlap;
        public bool HighFlightView; public float TestCharge;
        LineRenderer flightTrail; ulong trailShot; readonly System.Collections.Generic.List<Vector3> trailPoints=new System.Collections.Generic.List<Vector3>();
        StreamWriter log;double next;int image;string frames;Vector3[] hairHeadLocal;Transform head;
        static M1GameplayTrialCapture current;
        [Serializable]public class Row{
            public string test,view,phase,hair,bodyPhase;public int image,frame,hp,remoteHp,renderers,materials,submeshes,triangles,visibleHair;
            public double realtime;public float progress,remoteProgress,visualProgress,remoteVisualProgress,height,visualTop,bodyTop,hips,charge,throwProgress,handBallDistance,headError;
            public bool focused,canControl,allowed,rootMotion,modelVisible,capsuleEnabled,cosmeticCollider,readerModelVisible,rootFixed,charging,paused,visualSurfaceOverlap,capsuleOverlap,canDamage,allSkinUpdates;
            public float capsuleBallGap,renderedCapsuleBallGap;public Quaternion rootRotation;public Vector3 renderedBall,readerDisplayFeet;
            public ulong generation,remoteGeneration,shot,hits;public Vector3 feet,displayFeet,aim,modelPosition,modelScale,ball;public string ballMode,shotKind;
            public bool highLevel;public uint wallBounces;public Vector3 ballVelocity;public float launchSpeed,testCharge,speed,cycleRate,jumpProgress,dashProgress;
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
        void LateUpdate(){if(labels==null||!Owner||!RemoteReader||!Match)return;
                if(HighFlightView){var b=Match.Snapshot.Ball;
                    if(!flightTrail){flightTrail=new GameObject("TEST authority ball trajectory").AddComponent<LineRenderer>();flightTrail.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));flightTrail.sharedMaterial.SetColor("_BaseColor",new Color(1,.2f,.05f));flightTrail.widthMultiplier=.035f;}
                    if(trailShot!=b.ShotId||b.Mode==M0d.M0dBallMode.Held){trailShot=b.ShotId;trailPoints.Clear();}
                    if(b.Mode!=M0d.M0dBallMode.Held&&b.Mode!=M0d.M0dBallMode.Absent&&(trailPoints.Count==0||Vector3.Distance(trailPoints[trailPoints.Count-1],b.Position)>.025f)){trailPoints.Add(b.Position);if(trailPoints.Count>600)trailPoints.RemoveAt(0);}
                    flightTrail.positionCount=trailPoints.Count;flightTrail.SetPositions(trailPoints.ToArray());
                }
                var state=(RemoteView?RemoteReader:Owner).PresentationSnapshot;foreach(var label in labels){label.gameObject.SetActive(label.transform.parent==(Side?SideCamera:GameplayCamera).transform);label.text=$"MALE GAMEPLAY TRIAL / NGO+UTP LOOPBACK / {(Scripted?"scripted":"human")} input\n{Case} / {(RemoteView?"Reader":"Owner")} {(Side?"Side":"Gameplay")}\n{state.Crouch.Phase} p={state.Crouch.Progress:F3} capsule={state.Height:F3}m\nspeed={new Vector2(state.Velocity.x,state.Velocity.z).magnitude:F2}m/s jump={state.Jumping} dash={state.Dashing}\n{Match.Snapshot.Ball.Mode}/{Match.Snapshot.Ball.Kind} hits={Match.Snapshot.Ball.HitCount}\nVISUAL != HITBOX; no HIGH immunity";
                    var labelCamera=label.GetComponentInParent<Camera>();
                    if(!labelCamera.orthographic){float half=2*Mathf.Tan(labelCamera.fieldOfView*.5f*Mathf.Deg2Rad);label.transform.localPosition=new Vector3(-half*16f/9+.025f,half-.025f,2);label.characterSize=half*.01f;label.color=Color.white;}
                    if(HighFlightView){var camera=label.GetComponentInParent<Camera>();label.transform.localPosition=new Vector3(-camera.orthographicSize*16f/9+.15f,camera.orthographicSize-.15f,2);label.characterSize=camera.orthographicSize*.010f;
                        var b=(RemoteView?RemoteMatch:Match).Snapshot.Ball;label.text+=$"\nphase={(b.HoldsHighHeight?"HIGH LEVEL":"PHYSICS / INACTIVE")} walls={b.WallBounces} charge={TestCharge:F2}s\ny={b.Position.y:F3} velocity={b.Velocity:F2} launch={b.LaunchSpeed:F2}";}}
        }
        void CaptureFrame(){
            if(log==null||!Owner||!Match||!RemoteMatch||!RemoteReader||!RecordFrames)return;double now=Time.realtimeSinceStartupAsDouble;if(now<next)return;next=now+(Case.StartsWith("HIGH_FullCrouch")?0:1.0/24);

                // After FinishFrameRendering: rigid MeshRenderer matrices are now current too.
                // Running in MonoBehaviour.LateUpdate gave the ball a stale GPU transform.
                // No gameplay step, graph sampling or forced transform update occurs here.
                var target=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var camera=Side?SideCamera:GameplayCamera;camera.aspect=16f/9;
                camera.cullingMask=(camera.cullingMask&~(1<<30)&~(1<<31))|(1<<(RemoteView?31:30));
                for(int slot=0;slot<2;slot++){var a=Match.GetComponent<M3.M3State>()?.Rig(slot);if(a!=null)foreach(var part in a.Parts)part.GetComponent<Renderer>().forceRenderingOff=RemoteView;var b=RemoteMatch.GetComponent<M3.M3State>()?.Rig(slot);if(b!=null)foreach(var part in b.Parts)part.GetComponent<Renderer>().forceRenderingOff=!RemoteView;}
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});var previous=RenderTexture.active;RenderTexture.active=target;
                var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(frames,image.ToString("D6")+".png"),tex.EncodeToPNG());Destroy(tex);RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);
                var v=(RemoteView?RemoteReader:Owner).GetComponent<M1CharacterVisual>();var rv=RemoteReader.GetComponent<M1CharacterVisual>();var s=Owner.PresentationSnapshot;var rs=RemoteReader.PresentationSnapshot;var match=Match.Snapshot;
                var ballObject=(GameObject)typeof(M0d.M0dArena).GetField("_ball",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(M0d.M0dArena.Instance);
                var drawnBall=ballObject?ballObject.transform.position:match.Ball.Position;
                head=v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Head");
                var skins=v.Character.GetComponentsInChildren<SkinnedMeshRenderer>();float top=0,bodytop=0,error=0;bool overlap=false;
                foreach(var r in skins){var mesh=new Mesh();r.BakeMesh(mesh);var world=mesh.vertices.Select(p=>r.transform.TransformPoint(p)).ToArray();float y=world.Max(p=>p.y);top=Mathf.Max(top,y);if(r.name.Contains("Body"))bodytop=y;
                    else if(v.HairIndex==0){var local=world.Select(head.InverseTransformPoint).ToArray();if(hairHeadLocal==null)hairHeadLocal=local;else for(int j=0;j<local.Length;j++)error=Mathf.Max(error,Vector3.Distance(local[j],hairHeadLocal[j]));}
                    if(Case.StartsWith("HIGH_FullCrouch")&&match.Ball.Mode==DodgeDislodge.M0d.M0dBallMode.Attack){var tris=mesh.triangles;float radius=M0d.M0dArena.Instance.Settings.Radius;for(int j=0;j<tris.Length&&!overlap;j+=3)overlap=TriangleDistanceSquared(drawnBall,world[tris[j]],world[tris[j+1]],world[tris[j+2]])<radius*radius;}
                    Destroy(mesh);}
                var root=v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Root");var hips=v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Hips");var hand=v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Hand.R");
                float lineY=Mathf.Clamp(match.Ball.Position.y,s.Feet.y+s.Radius,s.Feet.y+s.Height-s.Radius);float gap=Vector3.Distance(match.Ball.Position,new Vector3(s.Feet.x,lineY,s.Feet.z))-s.Radius-M0d.M0dArena.Instance.Settings.Radius;
                float drawnY=Mathf.Clamp(drawnBall.y,s.Feet.y+s.Radius,s.Feet.y+s.Height-s.Radius);float drawnGap=Vector3.Distance(drawnBall,new Vector3(s.Feet.x,drawnY,s.Feet.z))-s.Radius-M0d.M0dArena.Instance.Settings.Radius;
                SawVisualOverlap|=overlap&&drawnGap>0&&match.Ball.CanDamage;
                var row=new Row{test=Case,view=(RemoteView?"Reader_":"Owner_")+(Side?"Side":"Gameplay"),phase=s.Crouch.Phase.ToString(),image=image++,frame=Time.frameCount,realtime=now,hp=match.Left.Hp,remoteHp=RemoteMatch.Snapshot.Left.Hp,
                    speed=v.PresentedSpeed,cycleRate=v.PresentedCycleRate,jumpProgress=s.Jumping?s.JumpElapsed/Mathf.Max(.001f,s.JumpSeconds):0,dashProgress=s.Dashing?s.DashElapsed/Mathf.Max(.001f,s.DashSeconds):0,highLevel=match.Ball.HoldsHighHeight,wallBounces=match.Ball.WallBounces,ballVelocity=match.Ball.Velocity,launchSpeed=match.Ball.LaunchSpeed,testCharge=TestCharge,
                    progress=s.Crouch.Progress,remoteProgress=rs.Crouch.Progress,visualProgress=v.PresentedCrouch,remoteVisualProgress=rv.PresentedCrouch,height=Owner.GetComponent<CapsuleCollider>().height,visualTop=top,bodyTop=bodytop,hips=hips.position.y,
                    focused=Application.isFocused,canControl=M0aSessionController.Instance.CanControl,allowed=Owner.GameplayAllowed,rootMotion=v.Character.applyRootMotion,modelVisible=v.ModelVisible,readerModelVisible=rv.ModelVisible,capsuleEnabled=Owner.GetComponent<CapsuleCollider>().enabled,
                    cosmeticCollider=v.Character.GetComponentsInChildren<Collider>(true).Length>0,generation=s.BodyGeneration,remoteGeneration=rs.BodyGeneration,feet=s.Feet,displayFeet=Owner.PresentationFeet,aim=s.Aim,modelPosition=v.Character.transform.position,modelScale=v.Character.transform.lossyScale,
                    rootFixed=root.localPosition.sqrMagnitude<1e-8f&&Vector3.Distance(root.localScale,Vector3.one)<1e-5f,rootRotation=root.localRotation,visualSurfaceOverlap=overlap,capsuleOverlap=gap<0,capsuleBallGap=gap,renderedCapsuleBallGap=drawnGap,renderedBall=drawnBall,readerDisplayFeet=RemoteReader.PresentationFeet,canDamage=match.Ball.CanDamage,allSkinUpdates=v.Character.GetComponentsInChildren<SkinnedMeshRenderer>(true).All(r=>r.updateWhenOffscreen&&r.forceMatrixRecalculationPerRender),ball=match.Ball.Position,ballMode=match.Ball.Mode.ToString(),shotKind=match.Ball.Kind.ToString(),shot=match.Ball.ShotId,hits=match.Ball.HitCount,
                    charging=M2Prototype.Instance.Charge.Active,charge=M2Prototype.Instance.Charge.Seconds,throwProgress=v.PresentedThrowProgress,handBallDistance=Vector3.Distance(hand.position,match.Ball.Position),visibleHair=v.VisibleHairCount,hair=M1CharacterVisual.HairNames[v.HairIndex],
                    bodyPhase=match.Bodies.Left.Phase.ToString(),renderers=skins.Length,materials=skins.SelectMany(r=>r.sharedMaterials).Distinct().Count(),submeshes=skins.Sum(r=>r.sharedMesh.subMeshCount),triangles=skins.Sum(r=>r.sharedMesh.triangles.Length/3),headError=error,paused=match.GameplayPaused};
                string json=JsonUtility.ToJson(row);log.WriteLine(json);File.WriteAllText(Path.Combine(Folder,"state.json"),json);
        }
        static float SegmentDistanceSquared(Vector3 p,Vector3 a,Vector3 b){var edge=b-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,edge)/Mathf.Max(1e-12f,edge.sqrMagnitude));return (p-(a+t*edge)).sqrMagnitude;}
        static float TriangleDistanceSquared(Vector3 p,Vector3 a,Vector3 b,Vector3 c){
            var ab=b-a;var ac=c-a;var n=Vector3.Cross(ab,ac);float d00=Vector3.Dot(ab,ab),d01=Vector3.Dot(ab,ac),d11=Vector3.Dot(ac,ac);float denominator=d00*d11-d01*d01;
            if(n.sqrMagnitude>1e-14f&&denominator>1e-14f){var q=p-n*(Vector3.Dot(p-a,n)/n.sqrMagnitude);var aq=q-a;float d20=Vector3.Dot(aq,ab),d21=Vector3.Dot(aq,ac);float v=(d11*d20-d01*d21)/denominator,w=(d00*d21-d01*d20)/denominator;if(v>=0&&w>=0&&v+w<=1)return(p-q).sqrMagnitude;}
            return Mathf.Min(SegmentDistanceSquared(p,a,b),Mathf.Min(SegmentDistanceSquared(p,a,c),SegmentDistanceSquared(p,b,c)));
        }
        void Update(){if(Application.isFocused&&Keyboard.current?.f5Key.wasPressedThisFrame==true)Side=!Side;
            if(!GameplayCamera||!SideCamera||!Owner||!RemoteMatch||!Match||!RemoteReader)return;
            GameplayCamera.enabled=!Side;SideCamera.enabled=Side;
            if(HighFlightView){SideCamera.orthographicSize=8;SideCamera.transform.SetPositionAndRotation(new Vector3(0,8,-22),Quaternion.LookRotation(new Vector3(0,-7,22)));return;}
            var feet=(RemoteView?RemoteReader:Owner).PresentationFeet;float top=feet.y+2;var body=Match.Snapshot.Bodies.Left;
            if(body.Enabled&&body.Phase!=M3.M3Phase.Playing){feet=body.Bone(0).Position;feet.y=0;top=0;for(int i=0;i<6;i++)top=Mathf.Max(top,body.Bone(i).Position.y+M3.M3Rules.Size(i).magnitude*.5f);}
            float middle=top*.5f;SideCamera.orthographicSize=Mathf.Max(1.65f,middle+.25f);
            SideCamera.transform.SetPositionAndRotation(new Vector3(feet.x,middle+.35f,feet.z-5),Quaternion.LookRotation(new Vector3(0,-.35f,5)));
        }
        void OnGUI(){if(!Owner||!Match)return;var s=Owner.PresentationSnapshot;var m=Match.Snapshot;
            GUI.Box(new Rect(10,10,Screen.width-20,92),$"MALE GAMEPLAY TRIAL / local NGO+UTP, Auth/Lobby fixture / {Case}\n{(Side?"Side":"Gameplay")} F5 view | {s.Crouch.Phase} p={s.Crouch.Progress:F3} capsule={s.Height:F3} m | body={m.Bodies.Left.Phase} gen={s.BodyGeneration} | HP={m.Left.Hp}\nBall={m.Ball.Mode}/{m.Ball.Kind} hits={m.Ball.HitCount} | charge={M2Prototype.Instance?.Charge.Seconds:F2} | rig visual != capsule silhouette");}
        public void StopCapture(){enabled=false;log?.Dispose();log=null;if(current==this){current=null;var loop=PlayerLoop.GetCurrentPlayerLoop();RemoveHook(ref loop);PlayerLoop.SetPlayerLoop(loop);}}
        void OnDestroy(){StopCapture();}
    }
}
#endif
