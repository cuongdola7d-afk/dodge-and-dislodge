using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
using DodgeDislodge.M6a;
using DodgeDislodge.M6b;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Rendering.Universal;

namespace DodgeDislodge.Editor
{
    public static partial class M1MaleGameplayChecks
    {
        static bool RingVisible(M6bMatchUi ui) => ui.Root.Q("local-stamina-ring").resolvedStyle.display != DisplayStyle.None;
        static int hudChargeFrames; static float hudChargeError;
        static void HudChargeAudit(M6bMatchUi ui)
        {
            var badge=ui.Root.Q("charge");if(badge.resolvedStyle.display==DisplayStyle.None)return;
            var profile=Resources.Load<M6bHudStyle>("HudStyle");var visual=left.GetComponent<M1CharacterVisual>();var camera=M1Prototype.Instance.CourtCamera;
            var anchor=left.PresentationFeet+Vector3.up*.15f;
            var vp=camera.WorldToViewportPoint(anchor);var bounds=ui.Root.worldBound;
            float dx=badge.worldBound.center.x-bounds.xMin-vp.x*bounds.width;
            float dy=badge.worldBound.yMin-bounds.yMin-((1-vp.y)*bounds.height+20);
            hudChargeError=Mathf.Max(hudChargeError,Mathf.Abs(dx),Mathf.Abs(dy));hudChargeFrames++;
            if(hudChargeFrames==1)
            {
                var oldScreen=Camera.main.WorldToScreenPoint(left.Snapshot.Feet+Vector3.up*.15f);
                var oldPoint=ui.Root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(ui.Root.panel,new Vector2(oldScreen.x,Screen.height-oldScreen.y)));
                File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"charge_coordinates.txt"),$"Screen={Screen.width}x{Screen.height}; Camera.main={Camera.main.name}; court={camera.name}; camera pixels={camera.pixelWidth}x{camera.pixelHeight}; panel={bounds}; old feet-based top={oldPoint.y+20}; new presentation feet-adjacent top={badge.worldBound.yMin}; original screen offset=20; recorded in actual LateUpdate HUD\n");
            }
        }
        static async Task HudSuite()
        {
            capture.RecordFrames=false;capture.Side=false;capture.FastJpeg=true;capture.AuditMeshes=false;
            capture.Width=1280;capture.Height=720;capture.CompactArenaLabel=true;capture.CompactTrialLabel="HUD v003 | LOW | scripted localhost";
            capture.ReadNormalGameplayFrame=true;
            foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
            var f=M1Prototype.Instance;f.enabled=false;
            M1CameraControls.FrameBroadcast(capture.GameplayCamera,16f/9,f.Settings.CourtHalfWidth,f.Settings.CourtHalfDepth,f.BroadcastActionHeight,f.BroadcastPitch,f.BroadcastFov,f.CameraMargin,f.BroadcastHorizontalFill,f.BroadcastVerticalFill,f.BroadcastTargetHeight);
            await GymSourceHud();
            // Re-enable production Update + LateUpdate. No synthetic HUD snapshots or recorder-only ring updates.
            capture.UiRefresh=null;
            var ui=UnityEngine.Object.FindAnyObjectByType<M6bMatchUi>(FindObjectsInactive.Include);
            var frontend=ui.GetComponent<M6aFrontend>();frontend.Show(M6aFrontend.View.Gameplay);ui.enabled=true;
            await Wait(()=>ui.ScreenState==M6bScreen.Hud&&!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"production HUD ready",25);
            Check(ui.GetComponent<M6bHudFollower>().enabled,"production LateUpdate follower enabled");
            Check(ui.Root.Q("stamina-fill")==null,"horizontal stamina removed");
            Check(right.GetComponent<M0aCapsule>().SetCharacterChoice(1),"female opponent selected over existing replicated choice");
            await Delay(.3);
            var style=Resources.Load<M6bHudStyle>("HudStyle");
            capture.FrameAudit=()=>HudChargeAudit(ui);
            var portraits=Resources.Load<M6bHudPortraits>("HudPortraits");
            Check(style&&style.HealIcon&&style.GloveIcon&&style.GlueIcon&&portraits&&portraits.Entries.Length>=12&&portraits.Entries.All(e=>e.Texture),"item icons and per-hair-style portraits loaded");
            Check(ui.Root.Q("left-hp").Children().OfType<M6bHeart>().Count()==M0b.M0bMatchRules.MaximumHp&&ui.Root.Q("right-hp").Children().OfType<M6bHeart>().Count()==M0b.M0bMatchRules.MaximumHp,"vector hearts, one per HP, on both sides");
            Texture2D Expected(int side){string id=match.Snapshot.Slot(side).AuthenticationId.ToString();var cap=new[]{left.GetComponent<M0aCapsule>(),right.GetComponent<M0aCapsule>()}.First(x=>x.AuthenticationId==id);return portraits.Find(cap.HairId,cap.CharacterChoice);}
            var originalCharge=ui.Root.Q("charge");
            Check(originalCharge.Children().First().ClassListContains("meter")&&originalCharge.Children().Last() is Label,"original charge meter precedes CHARGE label");
            var chargeLabel=originalCharge.Q<Label>();
            // Typography v001 put CHARGE on the scoreboard face (same rule as M6bHairHudChecks.VerifyHudFonts); HUD v004 keeps it.
            Check(chargeLabel.resolvedStyle.unityFontDefinition.font==style.HeadingFont,"CHARGE keeps the scoreboard face (Baloo 2 ExtraBold)");
            Check(ui.Root.Q<Label>("left-score").resolvedStyle.unityFontDefinition.font==style.HeadingFont&&style.HeadingFont.name=="Baloo2-ExtraBold","actual runtime scoreboard uses static Baloo 2 ExtraBold 800 font, not fallback");
            Check(style.HeadingFont.HasCharacter('Đ')&&style.HeadingFont.HasCharacter('ộ')&&style.HeadingFont.HasCharacter('9'),"heading face includes current Latin/Vietnamese and digits");
            await Delay(.2);
            Check(ui.Root.Q<UnityEngine.UIElements.Image>("left-hud-portrait").image==Expected(0)&&ui.Root.Q<UnityEngine.UIElements.Image>("right-hud-portrait").image==Expected(1)&&Expected(0)!=Expected(1),"both portraits follow the actual replicated hair style and sex");
            Check(ui.Root.Q("right-hud-portrait").resolvedStyle.scale.value.x<0&&ui.Root.Q("left-hud-portrait").resolvedStyle.scale.value.x>0,"right portrait mirrored, left as painted (both face the centre)");
            Check(ui.Root.Q("left-name")==null&&ui.Root.Q("right-name")==null&&ui.Root.Q("player-name-tags")==null&&ui.HidesCapsuleNameTag,"no names under the cards, no overhead names, IMGUI capsule label suppressed");
            Check(ui.Root.Q("match-menu").Q<M6bGear>()!=null&&ui.Root.Q(className:"dash")==null,"gear menu button; dash card removed");
            Check(ui.Root.Q("left-hp").resolvedStyle.color==style.Blue&&ui.Root.Q("right-hp").resolvedStyle.color==style.Coral,"HP colours follow actual side, not local owner");
            Check(ui.Root.Q("local-stamina-ring").pickingMode==PickingMode.Ignore&&!ui.Root.Q("local-stamina-ring").focusable,"ring never takes pointer/focus");
            Check(ui.Root.Q<Button>("match-menu").focusable==false,"Esc HUD button remains unfocusable");
            Seed(left,0,new Vector3(-7,0,-2));Seed(right,1,new Vector3(6,0,-2));drive.Input=opponent.Input=default;
            await Delay(.2);Check(!RingVisible(ui),"initial full stamina hidden");
            Check(match.GetComponent<M4bState>().TestGrant(0,M4bKind.Heal),"fixture grants heal into actual inventory");
            Check(match.GetComponent<M4bState>().TestGrant(0,M4bKind.Glove),"fixture grants glove into actual inventory");
            await Delay(.2);Check(ui.Root.Q("q-icon").resolvedStyle.backgroundImage.texture==style.HealIcon&&ui.Root.Q("e-icon").resolvedStyle.backgroundImage.texture==style.GloveIcon,"Q/E icons reflect inventory");
            drive.FaceMovement=true;drive.UseJumpGate=true;
            capture.RecordFrames=true;Mark("HUD_Gameplay_Idle_Items");await Delay(.65);
            match.GetComponent<M4bState>().Request(1,M4bAction.Use);
            await Wait(()=>match.Snapshot.Utilities.Left.Glove,"consume glove from E through existing action");
            Check(match.GetComponent<M4bState>().TestGrant(0,M4bKind.Glue),"fixture grants glue to freed slot");await Delay(.2);
            Check(ui.Root.Q("e-icon").resolvedStyle.backgroundImage.texture==style.GlueIcon,"glue model icon replaces used glove");await Delay(.35);
            Mark("HUD_Gameplay_Stamina_Drain");drive.Input.Sprint=true;
            for(int i=0;i<8;i++)
            {
                drive.Input.Direction=i%4==0?Vector3.forward:i%4==1?Vector3.right:i%4==2?Vector3.back:Vector3.left;
                await Delay(.42);
                Check(RingVisible(ui),"stamina stays visible while used "+i);
                var ring=(M6bStaminaRing)ui.Root.Q("local-stamina-ring");
                Check(Mathf.Abs(ring.Fraction-left.PresentationSnapshot.Stamina/left.Settings.StaminaCapacity)<.04f,"ring reads live stamina "+i);
            }
            Check(left.Snapshot.SprintExhausted,"continuous sprint actually exhausts stamina");
            drive.Input=default;Mark("HUD_Gameplay_Refill_Then_Hide");
            await Wait(()=>left.Snapshot.Stamina>=left.Settings.StaminaCapacity-.0001f,"production stamina refills",9);
            await Delay(.3);Check(RingVisible(ui),"full holds before fading");
            await Delay(.55);drive.Input.Sprint=true;drive.Input.Direction=Vector3.forward;
            await Delay(.1);Check(RingVisible(ui)&&ui.Root.Q("local-stamina-ring").resolvedStyle.opacity>.99f,"renewed use interrupts fade immediately");
            drive.Input=default;await Wait(()=>left.Snapshot.Stamina>=left.Settings.StaminaCapacity-.0001f,"short sprint refill",4);
            await Delay(1.1);Check(!RingVisible(ui),"full stamina hides after hold + fade");
            Mark("HUD_Gameplay_Jump_Dash");drive.Input.JumpPressed=true;await Wait(()=>left.Snapshot.Jumping,"actual jump");await Delay(.1);
            drive.Input.Direction=Vector3.right;await Wait(()=>!left.Snapshot.Jumping,"landing",3);
            drive.Input.DashPressed=true;await Delay(.2);Check(left.Snapshot.DashCooldown>0&&ui.Root.Q("dash-time")==null,"C dash still works with no HUD dash card");
            drive.Input=default;await Delay(.3);
            capture.RecordFrames=false;
            await Pickup(0);Seed(left,0,new Vector3(-6,0,-2));drive.Input=default;drive.FaceMovement=false;drive.Input.Aim=Vector3.right;
            capture.RecordFrames=true;Mark("HUD_Gameplay_Charge_Move");AimStart(true);drive.Input.Direction=Vector3.forward;await AimHold(true,.75f);drive.Input.Direction=Vector3.zero;await Delay(.3);
            Check(ui.Root.Q("charge").resolvedStyle.display==DisplayStyle.Flex,"accepted held charge shows original feet-adjacent badge");
            Check(Mathf.Abs(originalCharge.resolvedStyle.width-122)<1.1f&&Mathf.Abs(originalCharge.Q(className:"meter").resolvedStyle.borderTopWidth-3)<1.1f,"original charge width and border thickness: "+originalCharge.resolvedStyle.width+" / "+originalCharge.Q(className:"meter").resolvedStyle.borderTopWidth);
            Mark("HUD_Gameplay_Charge_Crouch");drive.Input.Crouch=true;await AimHold(true,.6f);drive.Input.Direction=Vector3.right;await AimHold(true,.5f);drive.Input.Direction=Vector3.zero;drive.Input.Crouch=false;await AimHold(true,.35f);
            Mark("HUD_Gameplay_Charge_Jump_Cancels");drive.Input.JumpPressed=true;await Wait(()=>left.Snapshot.Jumping,"jump requested during charge accepted by unchanged gameplay");await AimHold(true,.15f);
            Check(!M2.M2Prototype.Instance.Charge.Active&&ui.Root.Q("charge").resolvedStyle.display==DisplayStyle.None,"existing airborne stance cancels charge; no floating badge");ChargeFlag(false);
            await Wait(()=>left.Snapshot.Grounded,"charge attempt jump lands",3);await Delay(.15);
            Mark("HUD_Gameplay_Charge_Landed_Release");AimStart(false);await AimHold(false,.6f);
            var release=M2.M2Prototype.Instance.Charge;ulong previousShot=match.Snapshot.Ball.ShotId;
            if(release.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,M4bRules.ChargeSeconds(match.Snapshot,0),out var kind,out var seconds))match.GetComponent<M0d.M0dBallState>().RequestThrow(Vector3.right,kind,seconds);
            ChargeFlag(false);await Wait(()=>match.Snapshot.Ball.ShotId>previousShot,"release accepted");await Delay(.2);Check(ui.Root.Q("charge").resolvedStyle.display==DisplayStyle.None,"release hides charge badge");
            M2.M2Prototype.Instance.Charge.Cancel();ChargeFlag(false);capture.RecordFrames=false;
            await Pickup(0);Seed(left,0,new Vector3(-8,0,3));drive.Input=default;drive.Input.Aim=Vector3.right;await Delay(.2);AimStart(true);await AimHold(true,.2f);
            await HudViewportChecks(ui);

            // Record the same camera in High as well; diagnostic ink/resolution frames are excluded.
            capture.Width=1280;capture.Height=720;var doc=ui.GetComponent<UIDocument>();var previousTarget=capture.UiOverlay;
            var highTarget=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);highTarget.Create();doc.panelSettings.targetTexture=highTarget;capture.UiOverlay=highTarget;
            await Delay(.3);previousTarget.Release();UnityEngine.Object.Destroy(previousTarget);
            await Wait(()=>session.CanControl&&ui.ScreenState==M6bScreen.Hud,"High video layout ready",30);
            Seed(left,0,new Vector3(-6,0,-2));drive.Input=default;drive.Input.Aim=Vector3.right;drive.FaceMovement=false;await Delay(.2);AimStart(true);await AimHold(true,.2f);
            capture.CompactTrialLabel="HUD v003 | HIGH | scripted localhost";capture.RecordFrames=true;Mark("HUD_Gameplay_High_Charge");await AimHold(true,.6f);
            drive.Input.Crouch=true;await AimHold(true,.5f);drive.Input.Direction=Vector3.forward;await AimHold(true,.7f);drive.Input.Direction=default;drive.Input.Crouch=false;await AimHold(true,.3f);
            AimStop();drive.FaceMovement=true;drive.Input.Sprint=true;Mark("HUD_Gameplay_High_Stamina");
            foreach(var direction in new[]{Vector3.forward,Vector3.right,Vector3.back}){drive.Input.Direction=direction;await Delay(.4);}
            drive.Input=default;await Delay(.65);capture.RecordFrames=false;
            Check(hudChargeFrames>20&&hudChargeError<2,"rendered charge anchor consistent across resolutions: frames="+hudChargeFrames+" max UI error="+hudChargeError);
            capture.FrameAudit=null;
            // The same local-HUD binding on the other real NGO endpoint, not match authority.
            Set(session,"<Netcode>k__BackingField",client);Set(session,"<PlayerId>k__BackingField","male-B");
            await Wait(()=>session.CanControl&&ui.ScreenState==M6bScreen.Hud,"peer control after viewport warmup",25);
            var rhs=right.Snapshot;rhs.Stamina=.4f;State(right).Value=rhs;await Delay(.25);
            Check((M1Movement)typeof(M6bMatchUi).GetField("staminaBody",F).GetValue(ui)==right,"peer local ring binds its owned body, not authority");
            Check(ui.Root.Query<M6bStaminaRing>().ToList().Count==1&&RingVisible(ui),"peer view has one local ring only: count="+ui.Root.Query<M6bStaminaRing>().ToList().Count+" stamina="+right.PresentationSnapshot.Stamina+" visible="+right.GetComponent<M1CharacterVisual>().ModelVisible+" control="+session.CanControl+" screen="+ui.ScreenState+" slot="+typeof(M6bMatchUi).GetField("localSlot",F).GetValue(ui));
            Set(session,"<Netcode>k__BackingField",host);Set(session,"<PlayerId>k__BackingField","male-A");await Delay(.25);
            Check((M1Movement)typeof(M6bMatchUi).GetField("staminaBody",F).GetValue(ui)==left,"return owner selects correct body");
            typeof(M6bMatchUi).GetMethod("OpenMenu",F).Invoke(ui,null);await Delay(.1);Check(!RingVisible(ui),"menu hides ring");
            Set(ui,"menu",false);Set(ui,"settings",false);await Delay(.1);
            Set(session,"<PlayerId>k__BackingField","spectator");await Delay(.1);Check(!RingVisible(ui),"spectator has no local ring");Set(session,"<PlayerId>k__BackingField","male-A");await Delay(.1);
            // Lifecycle cases use real pause and accepted-hit/round rules; the hit itself is a fixture.
            recovery.enabled=peerRecovery.enabled=false;match.SetGameplayPaused(true);await Delay(.2);
            Check(!RingVisible(ui),"actual gameplay pause hides stamina");
            match.SetGameplayPaused(false);recovery.enabled=peerRecovery.enabled=true;
            await Wait(()=>session.CanControl&&ui.ScreenState==M6bScreen.Hud,"resume HUD",20);
            var depleted=left.Snapshot;depleted.Stamina=1;State(left).Value=depleted;await Delay(.1);Check(RingVisible(ui),"resume reads current live stamina");
            InjectAcceptedHit(Vector3.left*12);await RagdollStarted();await Delay(.1);Check(!RingVisible(ui),"ragdoll has no detached stamina ring");
            var generation=match.Snapshot.Bodies.Left.Generation;await RagdollRecovered(generation);await Delay(.2);
            Check((M1Movement)typeof(M6bMatchUi).GetField("staminaBody",F).GetValue(ui)==left,"recovery binds current playing body");
            Check(ui.Root.Q("left-hp").Children().OfType<M6bHeart>().Last().Lost&&!ui.Root.Q("left-hp").Children().OfType<M6bHeart>().First().Lost,"damage turns the lost heart grey after its pop; remaining hearts stay full");
            int oldRound=match.Snapshot.Round;InjectAcceptedHit(Vector3.left*12,true);await Delay(.25);
            Check(!RingVisible(ui),"eliminated player hides ring");
            await Wait(()=>match.Snapshot.Round>oldRound&&match.Snapshot.Phase==M0b.M0bPhase.Playing,"native next round and respawn",20);await Delay(.25);
            Check(!RingVisible(ui)&&left.Snapshot.Stamina==left.Settings.StaminaCapacity,"respawn full stamina has no stale ring");
            Check(left.GetComponent<M0aCapsule>().SetCharacterChoice(1)&&right.GetComponent<M0aCapsule>().SetCharacterChoice(0),"change both cosmetic selections after round reset");await Delay(.3);
            foreach(int side in new[]{0,1})
            {
                Check(ui.Root.Q<UnityEngine.UIElements.Image>(side==0?"left-hud-portrait":"right-hud-portrait").image==Expected(side),"portrait follows hair style + sex on current side after round/character change "+side);
            }
            Check(match.GetComponent<M4c.M4cState>().TestNear(0),"fixture near actual shrink countdown");
            await Wait(()=>match.Snapshot.Arena.Stage>=1,"production arena shrink",8);
            Seed(left,0,new Vector3(-left.Settings.CourtHalfWidth+left.Settings.Radius+.08f,0,-2));await Delay(.15);
            Check(ui.Root.Q<Label>("shrink").text.Contains("DANGER ZONE")&&ui.Root.Q("shrink").ClassListContains("danger"),"actual outside-safe-area warning remains prominent");
            Seed(left,0,new Vector3(-5,0,0));await Delay(.15);
            await ChargeMoveJumpChecks.UiEvents();
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"hud_results.txt"),results);
        }
        static async Task HudViewportChecks(M6bMatchUi ui)
        {
            var doc=ui.GetComponent<UIDocument>();
            foreach(bool high in new[]{false,true})foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1080)})
            {
                M6bGraphics.Instance.SetQuality(high,false);
                capture.CompactTrialLabel="HUD v003 | "+(high?"HIGH":"LOW")+" | scripted localhost";
                capture.Width=size.x;capture.Height=size.y;
                var old=capture.UiOverlay;var target=new RenderTexture(size.x,size.y,24,RenderTextureFormat.ARGB32);target.Create();
                doc.panelSettings.targetTexture=target;capture.UiOverlay=target;await Delay(.3);old.Release();UnityEngine.Object.Destroy(old);
                // Shader/RT warmup can stall native heartbeat; inspect the real HUD only after recovery.
                await Wait(()=>session.CanControl&&ui.ScreenState==M6bScreen.Hud&&!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"viewport gameplay recovered "+size+" "+high,30);
                if(match.Snapshot.Ball.Mode!=M0d.M0dBallMode.Held||match.Snapshot.Ball.Loop.HolderSlot!=0)await Pickup(0);
                AimStart(true);await AimHold(true,.25f);
                Check(ui.Root.Q("charge").resolvedStyle.display==DisplayStyle.Flex,"visible charge at viewport "+size+" "+high);
                var root=ui.Root.worldBound;
                var scorePaper=ui.Root.Q("scoreboard").Q(className:"score-paper").worldBound;
                var inventory=ui.Root.Q("local-kit").Q(className:"inventory").worldBound;
                Check(Mathf.Abs(scorePaper.width/scorePaper.height-3.84f)<.02f,"reference scoreboard ratio 3.84 at "+size);
                Check(Mathf.Abs(inventory.width/inventory.height-226f/114)<.02f,"HUD v004 inventory ratio 226/114 at "+size);
                var cameraData=M1Prototype.Instance.CourtCamera.GetUniversalAdditionalCameraData();
                Check(cameraData.renderPostProcessing&&M6bGraphics.Instance.GetComponentInChildren<UnityEngine.Rendering.Volume>().sharedProfile==(M6bGraphics.ActiveRefinement?(high?M6bGraphics.ActiveRefinement.HighGrading:M6bGraphics.ActiveRefinement.LowGrading):(high?M6bGraphics.Instance.Profile.HighGrading:M6bGraphics.Instance.Profile.LowGrading)),"active quality uses correct scene grading (refinement profiles when enabled, as M6bGraphics.cs:103) "+high);
                var gym=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();
                var activeFloor=gym.Gym.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).First(m=>m.name.Contains("Maple"));
                var activeLight=RenderSettings.sun?RenderSettings.sun:UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional&&l.enabled&&l.name!=M6bGraphics.FillLightName);
                var fills=M6bGraphics.Instance.GetComponentsInChildren<Light>();
                Check(fills.Length==1&&fills[0].name==M6bGraphics.FillLightName&&fills[0].shadows==LightShadows.None,"one shadowless sky fill after quality switch");
                var toy=typeof(M1ToyLook).GetField("instance",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).GetValue(null);
                var ownedKey=(Light)typeof(M1ToyLook).GetField("key",F).GetValue(toy);
                var refinedLighting=M6bGraphics.ActiveRefinement?(high?M6bGraphics.ActiveRefinement.HighLighting:M6bGraphics.ActiveRefinement.LowLighting):(high?M6bGraphics.Instance.Profile.HighLighting:null);var expectedLighting=refinedLighting?refinedLighting:gym.LightingOverride; // as M6bGraphics.cs:111 + M1ToyLook.cs:59
                Check(ownedKey&&ownedKey!=fills[0]&&Mathf.Abs(ownedKey.intensity-expectedLighting.KeyIntensity)<.01f,"ToyLook keeps the primary key, not the sky fill");
                File.AppendAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"hud_active_look.txt"),$"{size} high={high} score={scorePaper} inventory={inventory} pipeline={UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name} post={cameraData.renderPostProcessing} volume={M6bGraphics.Instance.GetComponentInChildren<UnityEngine.Rendering.Volume>().sharedProfile.name} floor={activeFloor.name} albedo={UnityEditor.AssetDatabase.GetAssetPath(activeFloor.GetTexture("_BaseMap"))} key={activeLight.color}/{activeLight.intensity} ambient={RenderSettings.ambientEquatorColor} font={ui.Root.Q<Label>("left-score").resolvedStyle.unityFontDefinition} chargeFont={ui.Root.Q("charge").Q<Label>().resolvedStyle.unityFontDefinition}\n");
                foreach(string name in new[]{"left-card","right-card","scoreboard","local-kit","ball-context","match-menu"})
                {
                    var bounds=ui.Root.Q(name).worldBound;Check(root.Contains(bounds.min)&&root.Contains(bounds.max-Vector2.one),"HUD bounds "+name+" "+size+" "+high);
                }
                Check(!ui.Root.Q("left-card").worldBound.Overlaps(ui.Root.Q("scoreboard").worldBound)&&!ui.Root.Q("right-card").worldBound.Overlaps(ui.Root.Q("scoreboard").worldBound),"top panels do not overlap "+size);
                foreach(string side in new[]{"left","right"})
                {
                    var avatar=ui.Root.Q(side+"-avatar").worldBound;
                    // 1.5 UI units = about one screen pixel of panel rounding (112 x 0.667 = 74.67 px at 1280x720).
                    Check(Mathf.Abs(avatar.width-112)<1.5f&&Mathf.Abs(avatar.height-118)<1.5f,"portrait frame is 112 square + 6 lip in UI units (+-1 px rounding) "+side+" "+size+" actual "+avatar.size+" root "+ui.Root.worldBound.size);
                    Check(ui.Root.Q(side+"-card").Q(className:"hp-pill").worldBound.height<avatar.height,"hearts pill is lower than the portrait "+side);
                }
                foreach(string side in new[]{"left","right"})Check(ui.Root.Q(side+"-hp").worldBound.yMax<ui.Root.Q(side+"-card").worldBound.yMax,"HP fits "+side+" "+size);
                int chargeBefore=hudChargeFrames;
                Mark("Layout_"+size.x+"_"+size.y+"_"+(high?"High":"Low"));capture.RecordFrames=true;await AimHold(true,.3f);capture.RecordFrames=false;
                Check(hudChargeFrames>chargeBefore,"charge measured in rendered viewport "+size+" "+high);
                await HudTextRaster(ui,size,high);
            }
        }
    }
}
