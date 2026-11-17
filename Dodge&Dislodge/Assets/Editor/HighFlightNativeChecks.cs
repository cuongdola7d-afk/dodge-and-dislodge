using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static partial class M1MaleGameplayChecks
    {
        public static void RunHighFlightBatch(){
            batch=true;UnityEditor.SessionState.SetBool("dd.male.batch",true);
            try{HighFlightChecks.Run();M0dRegressionChecks.Run();M1CrouchRegressionChecks.Run();M2RegressionChecks.Run();M4bRegressionChecks.Run();
                File.AppendAllText(Path.Combine(HighFlightChecks.Evidence,"regression.txt"),"M0d/M1Crouch/M2/M4b existing regressions PASS\n");EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
                UnityEditor.SessionState.SetBool("dd.male.human",false);UnityEditor.SessionState.SetBool("dd.male.pending",true);EditorApplication.EnterPlaymode();}
            catch(Exception e){Fail(e);}
        }
        static async Task HighReady(bool crouch,Vector3 victim,Vector3 shooter){
            drive.enabled=true;drive.Input=default;drive.Input.Aim=Vector3.right;drive.Input.Crouch=crouch;
            opponent.Input=default;opponent.Input.Aim=Vector3.left;
            Seed(left,0,victim);await Delay(.2);await Pickup(1);Seed(right,1,shooter);await Delay(.15);
        }
        static async Task NativeHit(string name,M0dShotKind kind,bool wall){
            Mark(name);await HighReady(kind==M0dShotKind.Low||wall,new Vector3(wall?-4:-1,0,0),new Vector3(wall?5:1,0,0));
            int hp=match.Snapshot.Left.Hp;ulong hits=match.Snapshot.Ball.HitCount;capture.TestCharge=1;
            peer.GetComponent<M0dBallState>().RequestThrow(wall?Vector3.right:Vector3.left,kind,1);
            await Wait(()=>match.Snapshot.Left.Hp==hp-1,"native "+name+" HP",4);
            Check(match.Snapshot.Ball.HitCount==hits+1&&!match.Snapshot.Ball.CanDamage,"one native hit consumed "+name);
            Check(!wall||match.Snapshot.Ball.WallBounces>0,"fallen HIGH had real wall history");
            await Wait(()=>peer.Snapshot.Left.Hp==hp-1&&peer.Snapshot.Ball.HitCount==hits+1,"remote atomic HP/hit");
            Check(match.Snapshot.Bodies.Left.Phase==M3Phase.Ragdoll,"native ragdoll entered "+name);
            results.Add($"IMPACT {name} at={match.Snapshot.Bodies.Left.ImpactPosition:F6} velocity={match.Snapshot.Bodies.Left.ImpactVelocity:F6} walls={match.Snapshot.Ball.WallBounces}");
            for(int i=0;i<2;i++){var rig=match.GetComponent<M3State>().Rig(i);if(rig!=null)foreach(var part in rig.Parts)Layers(part.gameObject,30);}
            await Delay(.5);
            await Wait(()=>match.Snapshot.Bodies.Left.Phase==M3Phase.Playing&&left.GetComponent<M1CharacterVisual>().ModelVisible,"native get-up/recovery",18);
            match.TryDebug(M0bDebugOperation.Hp,0,3);await Receiver(1);
        }
        static async Task HighPause(bool postWall){
            Mark(postWall?"HIGH_PostWall_Pause_LateJoin_Takeover":"HIGH_Level_Pause_Resume");
            // The court is widened at runtime by M1ArenaLayout (CourtHalfWidth = Profile.Width/2, no longer the asset's 12), so
            // the shooter stands 1.2 m from the actual right wall instead of at the old fixed x=11.
            float shooterX=M0dArena.Instance.Settings.CourtHalfWidth-1.2f;
            await HighReady(true,new Vector3(-3,0,3),new Vector3(shooterX,0,0));results.Add("HIGH pause shooter x="+shooterX.ToString("F2")+" (CourtHalfWidth "+M0dArena.Instance.Settings.CourtHalfWidth.ToString("F2")+")");capture.TestCharge=1;
            peerRecovery.TestMuteHeartbeat=true;
            // The throw must be accepted, and (post-wall) reach the right wall, before the lease pause. The old 0.09 s margin raced
            // both ways: paused at x=11.58 with walls=0 (post-wall), and paused while still Held (level). Release 0.25 s before
            // expiry: post-wall hits the wall (~15 ms) and is still falling at the pause; level travels ~5.5 m of its ~1 s to the
            // far wall, so it still holds HIGH height.
            const double margin=.25;
            await Wait(()=>recovery.Snapshot.Right.SeenAt+M0cRecoveryRules.LeaseSeconds-match.ClockNow<margin,"lease near expiry");
            peer.GetComponent<M0dBallState>().RequestThrow(postWall?Vector3.right:Vector3.left,M0dShotKind.High,1);
            await Wait(()=>recovery.GameplayPaused&&peerRecovery.GameplayPaused,"actual recovery pause");
            var held=match.Snapshot.Ball;
            Check(held.HoldsHighHeight==!postWall&&(postWall?held.WallBounces>0:held.WallBounces==0),"paused expected phase "+postWall+" (walls="+held.WallBounces+" holdsHigh="+held.HoldsHighHeight+" mode="+held.Mode+" pos="+held.Position.ToString("F2")+" vel="+held.Velocity.ToString("F1")+" floor="+held.HasTouchedFloor+")");
            await Delay(.25);Check(match.Snapshot.Ball.Equals(held)&&peer.Snapshot.Ball.Equals(held),"both peers freeze phase and velocity");
            if(postWall){
                var observer=new GameObject("HIGH late-join observer",typeof(NetworkManager),typeof(UnityTransport)).GetComponent<NetworkManager>();
                try{var t=observer.GetComponent<UnityTransport>();observer.NetworkConfig=Config(t);t.SetConnectionData("127.0.0.1",host.GetComponent<UnityTransport>().GetLocalEndpoint().Port);
                    Check(observer.StartClient(),"late observer starts");await Wait(()=>observer.IsConnectedClient&&M0bMatchState.FindFor(observer)!=null,"late observer sync");
                    await Wait(()=>M0bMatchState.FindFor(observer).Snapshot.Ball.Equals(held),"late join receives actual falling snapshot");
                    Check(!M0bMatchState.FindFor(observer).Snapshot.Ball.HoldsHighHeight,"late join cannot restore hold");
                }finally{await M0aNetworkShutdown.StopAsync(observer,null);UnityEngine.Object.Destroy(observer.gameObject);}
                typeof(NetworkManager).GetMethod("PromoteSessionOwner",BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).Invoke(host,new object[]{client.LocalClientId});
                peerRecovery.TestMuteHeartbeat=false;
                await Wait(()=>peer.CanWrite&&peerRecovery.Snapshot.Stage==M0cRecoveryStage.ResumeCountdown,"actual takeover and ACK countdown");
                Check(peer.Snapshot.Ball.Equals(held),"takeover preserves falling snapshot exactly");
            }else peerRecovery.TestMuteHeartbeat=false;
            await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"resume countdown",8);
            await Delay(.1);var active=postWall?peer:match;
            Check(active.Snapshot.Ball.HoldsHighHeight==!postWall,"resume correct phase "+postWall);
            if(postWall){typeof(NetworkManager).GetMethod("PromoteSessionOwner",BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).Invoke(host,new object[]{host.LocalClientId});await Wait(()=>match.CanWrite,"restore fixture writer");}
            await Receiver(1);
        }
        static async Task HighFlightSuite(){
            capture.HighFlightView=true;capture.Side=true;capture.GameplayCamera.orthographic=true;
            foreach(float charge in new[]{0f,.5f,1f}){
                Mark("HIGH_Level_FullCrouch_charge_"+charge);await HighReady(true,new Vector3(-5,0,0),new Vector3(5,0,0));capture.TestCharge=charge;
                int hp=match.Snapshot.Left.Hp;peer.GetComponent<M0dBallState>().RequestThrow(Vector3.left,M0dShotKind.High,charge);
                await Wait(()=>match.Snapshot.Ball.Mode==M0dBallMode.Attack,"HIGH throw accepted");
                await Wait(()=>peer.Snapshot.Ball.HoldsHighHeight,"reader receives level phase");
                double end=Time.realtimeSinceStartupAsDouble+(10.3/match.Snapshot.Ball.LaunchSpeed);
                while(Time.realtimeSinceStartupAsDouble<end){Check(match.Snapshot.Ball.HoldsHighHeight&&Mathf.Abs(match.Snapshot.Ball.Position.y-1.6f)<.001f&&match.Snapshot.Ball.Velocity.y==0,"native HIGH level");await Task.Yield();}
                Check(match.Snapshot.Left.Hp==hp&&left.Snapshot.Crouch.Progress==1,"native full crouch clears first pass");await Receiver(1);
            }
            await NativeHit("HIGH_Standing_Hit",M0dShotKind.High,false);
            await NativeHit("HIGH_RealWall_Fall_Crouch_Hit",M0dShotKind.High,true);
            await NativeHit("LOW_Crouch_Hit",M0dShotKind.Low,false);
            await HighPause(false);await HighPause(true);
            capture.RemoteView=true;Mark("Reader_HIGH_Level_FullCrouch");await HighReady(true,new Vector3(-5,0,0),new Vector3(5,0,0));capture.TestCharge=1;
            peer.GetComponent<M0dBallState>().RequestThrow(Vector3.left,M0dShotKind.High,1);await Delay(.45);
            Check(peer.Snapshot.Left.Hp==3&&peer.Snapshot.Ball.HoldsHighHeight,"reader full crouch no hit");
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"high_network_results.txt"),results);
        }
    }
}
