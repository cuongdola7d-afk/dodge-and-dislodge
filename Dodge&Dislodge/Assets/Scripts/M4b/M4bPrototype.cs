using System;using System.Collections.Generic;using UnityEngine;using UnityEngine.InputSystem;using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M1;using DodgeDislodge.M2;using DodgeDislodge.M0d;
namespace DodgeDislodge.M4b {
 // Local UI/presentation only. All mutations go to the persistent authority.
 [DefaultExecutionOrder(80)]
 public sealed class M4bPrototype:MonoBehaviour {
 public static M4bPrototype Instance{get;private set;}public M4bSettings Settings;
 readonly M4bInputGate hotkeys=new M4bInputGate();bool expanded,preview;int cell,fenceFrame=-1;ulong previewItem;string scope="";Vector3 center;bool legal;string localReason="";M4bSnapshot rendered;string renderedRoom="";
 readonly Dictionary<ulong,GameObject> drops=new Dictionary<ulong,GameObject>(),zones=new Dictionary<ulong,GameObject>();readonly List<Material> materials=new List<Material>();readonly Dictionary<Color,Material> colorMaterials=new Dictionary<Color,Material>();LineRenderer previewRing,previewArc;M4bGlueVisual glueVisual;
 readonly HashSet<ulong> activeDrops=new HashSet<ulong>();readonly List<ulong> staleDrops=new List<ulong>();readonly List<M4bGroundItemEffect> retiringDrops=new List<M4bGroundItemEffect>();readonly Stack<M4bGroundItemEffect>[] pickupPool={new Stack<M4bGroundItemEffect>(),new Stack<M4bGroundItemEffect>(),new Stack<M4bGroundItemEffect>(),new Stack<M4bGroundItemEffect>()};bool hasRendered;
 public bool GluePreviewActive=>preview;public Vector3 GlueTarget=>center;public bool GlueTargetLegal=>legal;
 public bool BallInputBlocked=>preview||Time.frameCount<=fenceFrame;
 public bool PickupInputBlocked=>preview;
 public Rect Panel=>new Rect(12,Screen.height-(expanded?402:206)-12,DodgeDislodge.M4a.M4aMatchLoop.ColumnWidth(330),expanded?402:206);
 bool Read(out M0bMatchSnapshot s,out M0bMatchState m,out int slot,out M4bState state){
 var c=M0aSessionController.Instance;m=M0bMatchState.FindFor(c?.Netcode);state=m?.GetComponent<M4bState>();
 s=c?.Recovery?.LocalStopped==true?c.Recovery.CachedMatch:m?.Ready==true?m.Snapshot:c?.Recovery?.CachedMatch??default;
 slot=c==null?-1:s.FindSlot(c.PlayerId);return c!=null&&(c.Session!=null||c.Recovery.IsRecovering||c.Recovery.LocalStopped)&&s.Utilities.Enabled&&s.RoomId.ToString()==c.Recovery.RoomId&&slot>=0;
 }
 void Awake(){Instance=this;gameObject.AddComponent<M4bGluePreviewLate>().Owner=this;}
 void OnDestroy(){Clear();foreach(var m in materials)if(m!=null)Destroy(m);if(Instance==this)Instance=null;}
 void OnApplicationFocus(bool focused){hotkeys.Fence();if(!focused)CancelPreview("Focus lost");FenceMouse();}
 void OnDisable(){CancelPreview("Disabled");Clear();}
 void FenceMouse(){fenceFrame=Time.frameCount;var mouse=Mouse.current;M2Prototype.Instance?.Charge.FenceHeldButtons(mouse?.leftButton.isPressed==true,mouse?.rightButton.isPressed==true);}
 void CancelBall(string reason){M2Prototype.Instance?.Charge.Cancel(reason);FenceMouse();if(Read(out _,out _,out _,out var u)&&u?.Playable==true)u.Request(0,M4bAction.ChargeStop);}
 public void CancelPreview(string reason){if(preview){if(Read(out _,out _,out _,out var utility)&&utility?.Playable==true)utility.Request(cell,M4bAction.CancelGlue);preview=false;localReason=reason;Debug.Log("[M4b input] preview cancelled: "+reason);}if(previewRing!=null)previewRing.gameObject.SetActive(false);if(previewArc!=null)previewArc.gameObject.SetActive(false);FenceMouse();}
 public bool ConsumeEscape(){if(!preview)return false;CancelPreview("Escape");return true;}
 public bool VisualsMatch(M0bMatchSnapshot s)=>s.Utilities.Enabled&&renderedRoom==s.RoomId.ToString()&&rendered.Equals(s.Utilities);
 public void Use(int which){
 if(!Read(out var s,out _,out int slot,out var state)||state?.Playable!=true||!DodgeDislodge.M3.M3Rules.Allows(s,slot)||M0aSessionController.Instance.InputBlocked)return;
 var item=s.Utilities.Peer(slot).Item(which);
 if(preview){bool same=cell==which;CancelPreview(same?"Toggle same slot":"Switch slot");if(same)return;}
 if(!item.Exists){localReason="Empty slot";return;}
 if(item.Kind==M4bKind.Glove&&M2Prototype.Instance?.Charge.Active==true){localReason="Glove rejected while charging (item kept)";Debug.Log("[M4b input] "+localReason);return;}
 if(item.Kind==M4bKind.Glue){
 CancelBall("Glue selection");state.Request(which,M4bAction.AimGlue);preview=true;cell=which;previewItem=item.Id;localReason="Preview: L place, R/Esc cancel";Debug.Log("[M4b input] glue preview started");
 }
 else {if(item.Kind==M4bKind.Heal){if(s.Slot(slot).Hp>=M0bMatchRules.MaximumHp){localReason="HP full: item/charge kept";return;}
 if(!M4bRules.HealEligible(LocalMotion(M0bMatchState.FindFor(M0aSessionController.Instance.Netcode)))){localReason="Heal: grounded, no jump/dash";return;}
 if(s.Utilities.Peer(slot).Healing){localReason="Heal already active";return;}
 CancelBall("Heal start");LocalPlayer()?.BeginHealInput();}state.Request(which,M4bAction.Use);localReason="Requested "+item.Kind;}
 }
 M1Movement LocalPlayer(){
 var n=M0aSessionController.Instance?.Netcode;if(n?.SpawnManager==null)return null;
 foreach(var o in n.SpawnManager.SpawnedObjects.Values)if(o.IsPlayerObject&&o.OwnerClientId==n.LocalClientId&&o.TryGetComponent<M1Movement>(out var player))return player;return null;
 }
 public void Drop(int which){
 if(!Read(out var s,out _,out int slot,out var state)||state?.Playable!=true||!M0aSessionController.Instance.CanControl||M0aSessionController.Instance.InputBlocked||!Application.isFocused||!DodgeDislodge.M3.M3Rules.Allows(s,slot))return;
 if(!s.Utilities.Peer(slot).Item(which).Exists){localReason="Empty slot: no drop (queued glove is a buff)";return;}
 state.Request(which,M4bAction.Drop);localReason="Drop requested; rejected drop keeps item/action";
 }
 void Select(int which){if(Keyboard.current?.gKey.isPressed==true)Drop(which);else Use(which);}
 bool PointerAllowed(Vector2 p)=>Application.isFocused&&M2Prototype.PointerInView(p,Screen.width,Screen.height)&&M0aSessionController.Instance?.InputBlocked==false&&M0dArena.Instance?.MouseOverUi(p)!=true;
 bool AimPoint(out Vector3 point){
 point=default;var mouse=Mouse.current;if(mouse==null||Camera.main==null||!PointerAllowed(mouse.position.ReadValue()))return false;
 var ray=Camera.main.ScreenPointToRay(mouse.position.ReadValue());if(!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float d))return false;point=ray.GetPoint(d);point.y=0;return true;
 }
 void Update(){
 bool ready=Read(out var s,out var m,out int slot,out var state);string key=ready?$"{s.RoomId}/{s.Loop.MatchGeneration}/{s.Round}":"";
 if(key!=scope){CancelPreview("Room/match/round changed");scope=key;hotkeys.Fence();expanded=false;localReason="";Clear();}
 if(!ready){Clear();return;}
 Render(s);
 bool controllable=state?.Playable==true&&M0aSessionController.Instance.CanControl&&DodgeDislodge.M3.M3Rules.Allows(s,slot);
 if(preview&&(!controllable||M0aSessionController.Instance.InputBlocked||!Application.isFocused||s.Utilities.Peer(slot).Item(cell).Id!=previewItem))CancelPreview("Menu/recovery/body/item unavailable");
 var mouse=Mouse.current;var keys=Keyboard.current;
 int selected=hotkeys.Sample(controllable&&!M0aSessionController.Instance.InputBlocked&&Application.isFocused,keys?.qKey.isPressed==true,keys?.eKey.isPressed==true,keys?.qKey.wasPressedThisFrame==true,keys?.eKey.wasPressedThisFrame==true);
 if(selected>=0)Select(selected);
 if(!preview)return;
 bool point=AimPoint(out var nextCenter);if(point)center=nextCenter;legal=point&&M4bRules.Floor(s.Utilities,center,1-slot)&&M4bState.FloorExists(center);Circle(ref previewRing,"PRIVATE glue preview",center,s.Utilities.Parameters.GlueRadius,legal?new Color(1,.12f,.10f,.5f):new Color(.45f,.08f,.06f,.25f));previewRing.gameObject.SetActive(point);
 DrawGlueArc(s,LocalPlayer(),point);
 if(mouse?.rightButton.wasPressedThisFrame==true){CancelPreview("Right click");return;}
 if(mouse?.leftButton.wasPressedThisFrame==true&&PointerAllowed(mouse.position.ReadValue())){
 if(!legal){localReason="Invalid opponent floor: item kept";FenceMouse();}
 else {state.Request(cell,M4bAction.PlaceGlue,center);CancelPreview("Placement requested");}
 }
 }
 void DrawGlueArc(M0bMatchSnapshot s,M1Movement player,bool point){
 if(!previewArc){var o=new GameObject("PRIVATE glue trajectory");o.layer=2;o.transform.SetParent(transform,false);previewArc=o.AddComponent<LineRenderer>();previewArc.sharedMaterial=Resources.Load<M4bGlueVisualSettings>("GlueVisualSettings").Line;previewArc.useWorldSpace=true;previewArc.positionCount=49;previewArc.widthMultiplier=.05f;previewArc.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;previewArc.receiveShadows=false;}
 previewArc.gameObject.SetActive(point&&player);if(!point||!player)return;
 var v=player.GetComponent<M1CharacterVisual>();var motion=player.PresentationSnapshot;motion.Feet=player.PresentationFeet;
 var flight=new M4bZone{Start=v&&v.GluePropVisible?v.GluePropPosition:M4bGlueTrajectory.Start(motion,v&&v.HasPowerGlove),Center=center};M4bGlueTrajectory.Configure(ref flight,s.Utilities.Parameters);
 previewArc.startColor=new Color(1,.12f,.10f,legal?.35f:.08f);previewArc.endColor=new Color(1,.12f,.10f,legal?.70f:.18f);
 for(int i=0;i<=48;i++)previewArc.SetPosition(i,M4bGlueTrajectory.Evaluate(flight,i/48f));
 }
 internal void RefreshGluePreview(){if(isActiveAndEnabled&&preview&&Read(out var s,out _,out _,out _))DrawGlueArc(s,LocalPlayer(),previewRing&&previewRing.gameObject.activeSelf);}
 Material ColorMaterial(Color color){if(colorMaterials.TryGetValue(color,out var cached))return cached;var material=new Material(Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color"));material.color=color;materials.Add(material);colorMaterials[color]=material;return material;}
 static Color Tint(M4bKind k)=>k==M4bKind.Glove?new Color(1,.72f,.05f):k==M4bKind.Glue?new Color(.15f,1,.2f):new Color(1,.25f,.4f);
 GameObject Primitive(string name,PrimitiveType type,Transform parent,Vector3 scale,Material material){
 var o=GameObject.CreatePrimitive(type);o.name=name;var c=o.GetComponent<Collider>();c.enabled=false;Destroy(c);o.transform.SetParent(parent,false);o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=material;return o;
 }
 void Circle(ref LineRenderer line,string name,Vector3 at,float radius,Color color){
 if(line==null){var o=new GameObject(name);o.transform.SetParent(transform,false);line=o.AddComponent<LineRenderer>();line.sharedMaterial=Resources.Load<M4bGlueVisualSettings>("GlueVisualSettings").Line;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;line.gameObject.layer=2;line.useWorldSpace=true;line.widthMultiplier=.075f;line.positionCount=65;}
 line.startColor=line.endColor=color;
 for(int i=0;i<=64;i++){float a=i*Mathf.PI*2/64;line.SetPosition(i,at+new Vector3(Mathf.Cos(a)*radius,.045f,Mathf.Sin(a)*radius));}
 }
 static bool InInventory(M4bSnapshot u,ulong id)=>u.Left.Q.Id==id||u.Left.E.Id==id||u.Right.Q.Id==id||u.Right.E.Id==id;
 M4bGroundItemEffect Acquire(M4bKind kind){
 var pool=pickupPool[(int)kind];if(pool.Count>0)return pool.Pop();
 var o=new GameObject("M4b floor "+kind);o.transform.SetParent(transform,false);
 if(!M4bPickupVisual.Attach(kind,o.transform)){var model=new GameObject("Fallback item");model.transform.SetParent(o.transform,false);var mat=ColorMaterial(Tint(kind));
 if(kind==M4bKind.Heal){Primitive("Heal horizontal",PrimitiveType.Cube,model.transform,new Vector3(.55f,.15f,.2f),mat);Primitive("Heal vertical",PrimitiveType.Cube,model.transform,new Vector3(.2f,.15f,.55f),mat);}
 else Primitive(kind.ToString(),kind==M4bKind.Glove?PrimitiveType.Cube:PrimitiveType.Cylinder,model.transform,kind==M4bKind.Glove?Vector3.one*.45f:new Vector3(.5f,.14f,.5f),mat);
 foreach(Transform part in model.transform)part.localPosition+=Vector3.up*.28f;}
 var effect=o.AddComponent<M4bGroundItemEffect>();effect.Initialize(kind,o.transform.GetChild(0));return effect;
 }
 void Recycle(M4bGroundItemEffect effect){if(!effect)return;effect.gameObject.SetActive(false);pickupPool[(int)effect.Kind].Push(effect);}
 void Render(M0bMatchSnapshot s){
 var u=s.Utilities;bool first=!hasRendered||renderedRoom!=s.RoomId.ToString()||rendered.MatchGeneration!=u.MatchGeneration||rendered.Round!=u.Round;
 if(first&&hasRendered)Clear();
 if(!u.Enabled||s.Phase!=M0bPhase.Playing){Clear();return;}
 var match=M0bMatchState.FindFor(M0aSessionController.Instance?.Netcode);double game=match?s.MatchElapsed(Math.Min(match.ClockNow,match.GetComponent<M0cRecoveryState>()?.PredictedPauseAt??double.PositiveInfinity)):s.MatchSeconds;
 for(int i=retiringDrops.Count-1;i>=0;i--)if(!retiringDrops[i]||!retiringDrops[i].Draw(game)){Recycle(retiringDrops[i]);retiringDrops.RemoveAt(i);}
 activeDrops.Clear();
 for(int i=0;i<M4bSnapshot.DropCapacity;i++){var d=u.Drop(i);if(!d.Item.Exists)continue;activeDrops.Add(d.Item.Id);if(!drops.TryGetValue(d.Item.Id,out var o)){
 var effect=Acquire(d.Item.Kind);if(!effect)continue;o=effect.gameObject;o.name="M4b "+d.Item.Kind+" "+d.Item.Id;effect.Begin(d,game,first);drops[d.Item.Id]=o;
 }else{o.transform.position=d.Position;o.GetComponent<M4bGroundItemEffect>().Draw(game);}
 }
 staleDrops.Clear();foreach(var pair in drops)if(!activeDrops.Contains(pair.Key))staleDrops.Add(pair.Key);
 foreach(ulong id in staleDrops){var effect=drops[id].GetComponent<M4bGroundItemEffect>();drops.Remove(id);
 if(!first&&InInventory(u,id)&&!InInventory(rendered,id)){effect.Picked(game);retiringDrops.Add(effect);}else Recycle(effect);
 }
 if(!glueVisual){glueVisual=new GameObject("PUBLIC glue flight and puddles").AddComponent<M4bGlueVisual>();glueVisual.transform.SetParent(transform,false);}
 glueVisual.Draw(s,game);
 rendered=u;renderedRoom=s.RoomId.ToString();hasRendered=true;M4bPickupTrace.Visuals(s,match?.GetComponent<M0cRecoveryState>()?.Snapshot.Epoch??0);
 }
 void Clear(){if(glueVisual)glueVisual.Clear();if(previewArc)previewArc.gameObject.SetActive(false);foreach(var o in drops.Values)if(o!=null){o.SetActive(false);Destroy(o);}foreach(var o in zones.Values)if(o!=null){o.SetActive(false);Destroy(o);}foreach(var e in retiringDrops)if(e){e.gameObject.SetActive(false);Destroy(e.gameObject);}retiringDrops.Clear();foreach(var pool in pickupPool)while(pool.Count>0){var e=pool.Pop();if(e)Destroy(e.gameObject);}drops.Clear();zones.Clear();rendered=default;renderedRoom="";hasRendered=false;if(previewRing!=null)previewRing.gameObject.SetActive(false);}
 M1MovementSnapshot LocalMotion(M0bMatchState m)=>m?.Ready==true?m.GetComponent<M0dBallState>().MotionFor(m.NetworkManager.LocalClientId):default;
 void OnGUI(){
            if (DodgeDislodge.M0a.M0aSessionController.Instance?.HidePrototypeUi == true) return;
 if(!Read(out var s,out var m,out int slot,out var state))return;
 var p=s.Utilities.Peer(slot);double game=m?.Ready==true?s.MatchElapsed(Math.Min(m.ClockNow,m.GetComponent<M0cRecoveryState>()?.PredictedPauseAt??double.PositiveInfinity)):s.MatchSeconds;
 GUILayout.BeginArea(Panel,GUI.skin.box);
 if(GUILayout.Button(expanded?"M4b UTILITIES / PRIVATE / TEST [-]":"M4b Q/E utilities [+]"))expanded=!expanded;
 GUI.enabled=state?.Playable==true&&DodgeDislodge.M3.M3Rules.Allows(s,slot);GUILayout.BeginHorizontal();
 if(GUILayout.Button("Q: "+p.Q.Kind+(p.Q.Kind==M4bKind.Heal?$" {s.Utilities.Parameters.HealSeconds:F1}s":"")))Select(0);if(GUILayout.Button("E: "+p.E.Kind+(p.E.Kind==M4bKind.Heal?$" {s.Utilities.Parameters.HealSeconds:F1}s":"")))Select(1);GUILayout.EndHorizontal();GUI.enabled=true;
 GUILayout.Label("Q/E use | Hold G + Q/E drop one item (own floor)");
 GUILayout.Label(p.Glove?$"GLOVE pending | full {s.Utilities.Parameters.GloveCharge:F2}s | {s.Ball.Loop.MinimumSpeed*s.Utilities.Parameters.GloveMultiplier:F1}-{s.Ball.Loop.MaximumSpeed*s.Utilities.Parameters.GloveMultiplier:F1}m/s":"F: ball first, then closest utility (1.2m)");
 GUILayout.Label(preview?"GLUE: L place / R, Esc cancel":p.Healing?$"HEAL: {Math.Max(0,p.HealDeadline-game):F2}s / {s.Utilities.Parameters.HealSeconds:F1}s":DodgeDislodge.M4b.M4bRules.JumpLocked(s.Utilities,LocalMotion(m),game)?"GLUE: jump/dash LOCKED | speed 50%":"F pickup result below");
 GUILayout.Label(M4bPickupTrace.Hud);
 if(expanded){
 GUILayout.Label("Last utility action (not F result): "+p.LastReason.ToString());
 GUILayout.Label($"Floor {s.Utilities.Count(0)}/{s.Utilities.Count(1)} (cap3/side) | wave {s.Utilities.Wave}\nNext spawn {Math.Max(0,s.Utilities.NextSpawnAt-game):F1}s | spawn {s.Utilities.Parameters.SpawnSeconds:F0}s / native life30 / dropped life15\n{localReason}");
 GUI.enabled=state?.Playable==true&&m.CanWrite;GUILayout.BeginHorizontal();
 if(GUILayout.Button("TEST glove"))state.TestGrant(slot,M4bKind.Glove);
 if(GUILayout.Button("TEST glue"))state.TestGrant(slot,M4bKind.Glue);
 if(GUILayout.Button("TEST heal"))state.TestGrant(slot,M4bKind.Heal);GUILayout.EndHorizontal();
 if(GUILayout.Button("TEST floor glove near YOU")){var feet=m.GetComponent<M0dBallState>().MotionFor(m.NetworkManager.LocalClientId).Feet;state.TestSpawn(slot,M4bKind.Glove,new Vector3(feet.x,0,feet.z+1));}
 if(GUILayout.Button("TEST own HP2 (heal fixture)"))state.TestHp(slot);
 GUI.enabled=true;GUILayout.Label("TEST fixtures; not manual-input/network-loss evidence. Own inventory only.");
 }
 GUILayout.EndArea();
 if(Camera.main!=null)for(int i=0;i<M4bSnapshot.DropCapacity;i++){var d=s.Utilities.Drop(i);if(!d.Item.Exists)continue;var pos=Camera.main.WorldToScreenPoint(d.Position+Vector3.up*.75f);if(pos.z>0)GUI.Label(new Rect(pos.x-35,Screen.height-pos.y,80,24),d.Item.Kind.ToString().ToUpperInvariant()+$" {Math.Max(0,d.ExpiresAt-game):F0}s");}
 }
 }
}
