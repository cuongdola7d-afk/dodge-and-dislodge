using System;
using System.Linq;
using DodgeDislodge.M1;
using DodgeDislodge.M6b;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace DodgeDislodge.M6a
{
    // A visual-only, manually rendered stage. No network/player components are cloned.
    // Renderers are forced off outside this synchronous render, and lights use a private
    // rendering layer. Neither the world camera nor the world lights see the stage.
    public sealed class M6aLobbyPreview : IDisposable
    {
        readonly M6aLobbyStyle style;
        readonly bool characterScreen;
        public float ViewYaw {get;set;}
        public bool HeadFraming {get;set;}
        public RenderTexture PreviewTexture=>HeadFraming&&characterScreen?PortraitTarget:slots[0].Target;
        RenderTexture portraitTarget;
        RenderTexture PortraitTarget {
            get { if(!portraitTarget){portraitTarget=new RenderTexture(640,640,24,RenderTextureFormat.ARGB32){name="Character portrait capture",filterMode=FilterMode.Bilinear};portraitTarget.Create();}return portraitTarget; }
        }
        public string PreviewHair=>slots[0].Hair?slots[0].Hair.ActiveId:"";
        readonly GameObject stage;
        static int nextStage;
        readonly float stageX;
        readonly Camera camera;
        readonly Light key, fill, rim, bounce;
        readonly Slot[] slots;
        readonly bool mainMenu;
        readonly Material shadowMaterial;
        readonly Texture2D shadowTexture;
        readonly Mesh shadowQuad;
        readonly UniversalRenderPipeline.SingleCameraRequest request=new UniversalRenderPipeline.SingleCameraRequest();
        bool visible;
        double next;
        readonly System.Diagnostics.Stopwatch watch=new System.Diagnostics.Stopwatch();
        public int RenderCount { get; private set; }
        public int BlinkCount { get; private set; }
        public int PlayerBlinkCount(int index)=>slots[index].Blinks;
        public float MaximumIdleFootShift { get; private set; }
        public double LastRenderMilliseconds { get; private set; }
        sealed class Slot
        {
            public Image Image;
            public RenderTexture Target;
            public GameObject Model, Shadow;
            public Renderer[] Renderers;
            public Material[][] BaseMaterials;
            public int MaterialRevision=-1;
            public M1HairPresentation Hair;public M1OutfitPresentation Outfit;public string RequestedOutfit;public M1AccessoryPresentation Accessory;public string RequestedAccessory;
            public PlayableGraph Graph;
            public AnimationClipPlayable Idle, Scratch, Look;
            public AnimationMixerPlayable Mixer;
            public Transform ThighL, ShinL, ThighR, ShinR, Hips;
            public Vector3 AnchorL, AnchorR;
            public Quaternion FootRotationL, FootRotationR;
            public float Clock, IdlePhase, NextGesture, GestureAge;
            public int Gesture, LastGesture, ScratchStarts, LookStarts;
            public System.Random MotionRandom;
            public SkinnedMeshRenderer Eyes;
            public Transform Head, ShoulderL, ShoulderR, FootL, FootR;
            public Transform ContactL, ContactR;
            public Renderer BodyShadowRenderer, ContactLRenderer, ContactRRenderer;
            public Vector3 SoleL,SoleR;
            public Vector3 HeadOffset, LeftOffset, RightOffset;
            public M1ExpressionSettings Settings;
            public int Blink = -1, Gaze=-1, Blinks;
            public byte Choice;
            public string Identity;
            public string RequestedHair="hair.default";
            public float Time, BlinkAt, BlinkAge = -1;
            public System.Random Random;
            public GameObject MainBall;
            public Transform MainUpper, MainFore, MainHand;
            public Vector3 MainContact;
            public DodgeDislodge.M0d.M0dBallSettings MainBallSettings;
        }
        public M6aLobbyPreview(M6aLobbyStyle settings, VisualElement root, bool mainMenu = false, bool characterScreen = false)
        {
            style = settings;
            this.mainMenu=mainMenu;this.characterScreen=characterScreen;slots=new Slot[mainMenu||characterScreen?1:2];
            stage = new GameObject("Room Lobby - isolated visual stage / "+(mainMenu?"Main":characterScreen?"Character":"Lobby"));
            stageX=10000+64*(nextStage++);
            camera = new GameObject("Room Lobby - manual preview camera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            camera.enabled = false; camera.cameraType = CameraType.Preview;
            camera.orthographic = true; camera.orthographicSize = mainMenu||characterScreen?1.25f:1.10f;
            camera.nearClipPlane = .1f; camera.farClipPlane = 12;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
            camera.allowHDR = false; camera.allowMSAA = false;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false; data.renderShadows = false;
            data.requiresColorOption = data.requiresDepthOption = CameraOverrideOption.Off;
            key = MakeLight("Room Lobby key", new Vector3(30,150,0), 1.55f, new Color(1,.96f,.88f));
            fill = MakeLight("Room Lobby fill", new Vector3(10,-45,0), .45f, new Color(.81f,.91f,1));
            rim = MakeLight("Room Lobby rim", new Vector3(25,-35,0), 0, Color.white);
            bounce = MakeLight("Room Lobby bounce", new Vector3(-55,180,0), 0, Color.white);
            shadowQuad = MakeShadowDiscMesh();
            shadowTexture = new Texture2D(64,64,TextureFormat.RGBA32,false) { name="Lobby shared foot shadow", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
            var pixels = new Color[4096];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            { float r=new Vector2((x-31.5f)/31.5f,(y-31.5f)/31.5f).magnitude;pixels[y*64+x]=new Color(.24f,.20f,.14f,Mathf.Pow(Mathf.Clamp01(1-r),2)*(mainMenu?.62f:characterScreen?.56f:.34f)); }
            shadowTexture.SetPixels(pixels); shadowTexture.Apply(false,true);
            var markerShader = Resources.Load<Shader>("ItemPickupMarker");
            shadowMaterial = new Material(markerShader ? markerShader : Shader.Find("Universal Render Pipeline/Unlit")) { name="Lobby shared soft foot shadow" };
            shadowMaterial.SetFloat("_Fade", 1f);
            shadowMaterial.renderQueue = 3000;
            for(int i=0;i<slots.Length;i++)
            {
                var host=root.Q(characterScreen?"character-preview":mainMenu?"hero":i==0?"left-portrait":"right-portrait");host.style.backgroundImage=StyleKeyword.None;
                var image=new Image { name="lobby-model-"+i, scaleMode=ScaleMode.ScaleToFit, pickingMode=PickingMode.Ignore };
                image.style.position=Position.Absolute;image.style.left=image.style.top=image.style.right=image.style.bottom=0;host.Add(image);
                slots[i]=new Slot { Image=image };EnsureTarget(i);
            }
            stage.SetActive(false);
        }
        // Edge smoothing for the preview: at High the target is rendered at 2x and minified with mips by the UI.
        // (A 4x MSAA target was tried first and came out empty for this manual preview camera.)
        public static int Supersample=>M6bGraphics.Instance&&M6bGraphics.Instance.High?2:1;
        // Set by capture tooling while it renders into its own target; the preview then leaves the target alone.
        public bool ExternalTarget {get;set;}
        void EnsureTarget(int i)
        {
            var s=slots[i];int scale=Supersample,width=(mainMenu||characterScreen?768:512)*scale,height=(mainMenu||characterScreen?960:640)*scale;
            if(s.Target&&s.Target.width==width)return;
            if(s.Target){s.Image.image=null;s.Target.Release();Object.Destroy(s.Target);}
            var rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32) { name="Lobby preview "+i, antiAliasing=1, useMipMap=scale>1, autoGenerateMips=scale>1, filterMode=scale>1?FilterMode.Trilinear:FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp };rt.Create();
            s.Target=rt;s.Image.image=rt;next=0;
        }
        Light MakeLight(string name,Vector3 rotation,float intensity,Color color)
        {
            var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(stage.transform,false);
            light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(rotation);light.color=color;light.intensity=intensity;
            light.shadows=LightShadows.None;light.GetUniversalAdditionalLightData().renderingLayers=128;light.renderingLayerMask=128;light.cullingMask=(1<<27)|(1<<28);light.enabled=false;return light;
        }
        public void SetVisible(bool value) { visible=value;if(stage)stage.SetActive(value);next=0; }
        public void SetPlayer(int index,string identity,byte choice,bool empty,string hairId="hair.default",string outfitId="",string accessoryId="accessory.none")
        {
            var s=slots[index];s.RequestedHair=hairId;s.RequestedOutfit=outfitId;s.RequestedAccessory=accessoryId;s.Image.style.display=empty?DisplayStyle.None:DisplayStyle.Flex;
            if(empty) { Clear(s);return; }
            if(s.Model&&s.Identity==identity&&s.Choice==choice){s.Hair.Apply(s.RequestedHair,true);s.Outfit.Apply(s.RequestedOutfit);s.Accessory.Apply(s.RequestedAccessory);RegisterAccessory(s);next=0;return;}
            bool keepMotion=s.Model&&s.Identity==identity;
            float prevClock=s.Clock,prevPhase=s.IdlePhase,prevNextGesture=s.NextGesture,prevGestureAge=s.GestureAge,prevTime=s.Time,prevBlinkAt=s.BlinkAt,prevBlinkAge=s.BlinkAge;
            int prevGesture=s.Gesture,prevLastGesture=s.LastGesture,prevScratch=s.ScratchStarts,prevLook=s.LookStarts,prevBlinks=s.Blinks;
            var prevRandom=s.Random;var prevMotionRandom=s.MotionRandom;
            Clear(s);var prior=RenderTexture.active;RenderTexture.active=s.Target;GL.Clear(true,true,Color.clear);RenderTexture.active=prior;s.Identity=identity;s.Choice=choice;
            s.Model=Object.Instantiate(choice==1?style.Female:style.Male,stage.transform);
            s.Model.name="Lobby visual "+index+" "+(choice==1?"female":"male");
            s.Model.SetActive(true);s.Model.transform.SetPositionAndRotation(new Vector3(stageX+index*20,0,0),Quaternion.identity);s.Model.transform.localScale=Vector3.one;
            foreach(var t in s.Model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=27+index;
            // These references must be model-only assets, never a player prefab.
            foreach(var component in s.Model.GetComponentsInChildren<MonoBehaviour>(true))component.enabled=false;
            foreach(var body in s.Model.GetComponentsInChildren<Rigidbody>(true)){body.isKinematic=true;body.detectCollisions=false;}
            foreach(var collider in s.Model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            foreach(var r in s.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.gameObject.SetActive(r.name.Contains("Body")||(choice==0?r.name.Contains("CurrentHair"):r.name=="DD_Female_Hair"));
                r.updateWhenOffscreen=true;r.forceMatrixRecalculationPerRender=true;
                for(int shape=0;shape<r.sharedMesh.blendShapeCount;shape++)r.SetBlendShapeWeight(shape,0);
                if(style.Look)r.sharedMaterials=r.sharedMaterials.Select(m=>{int n=Array.IndexOf(style.Look.Originals,m);return n>=0?style.Look.Trial[n]:m;}).ToArray();
            }
            s.Outfit=M1OutfitPresentation.Ensure(s.Model,choice);s.Outfit.Apply(s.RequestedOutfit);
            s.Accessory=M1AccessoryPresentation.Ensure(s.Model,choice);s.Accessory.Apply(s.RequestedAccessory);
            s.Hair=M1HairPresentation.Ensure(s.Model,choice);
            s.Hair.Apply(s.RequestedHair,true);
            foreach(var r in s.Model.GetComponentsInChildren<MeshRenderer>(true))if(style.Look)r.sharedMaterials=r.sharedMaterials.Select(m=>{int n=Array.IndexOf(style.Look.Originals,m);return n>=0?style.Look.Trial[n]:m;}).ToArray();
            s.Settings=choice==1?style.FemaleEyes:style.MaleEyes;
            if(s.Settings)
            {
                s.Eyes=s.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r=>M1OutfitPresentation.OriginalMesh(r.sharedMesh)==s.Settings.OriginalBody||M1OutfitPresentation.OriginalMesh(r.sharedMesh)==s.Settings.ExpressionBody);
                if(s.Eyes){s.Eyes.sharedMesh=s.Outfit.BodyMesh(s.Settings.ExpressionBody);for(int shape=0;shape<s.Eyes.sharedMesh.blendShapeCount;shape++)s.Eyes.SetBlendShapeWeight(shape,0);s.Blink=s.Eyes.sharedMesh.GetBlendShapeIndex("ExpressionBlink");s.Gaze=s.Eyes.sharedMesh.GetBlendShapeIndex("ExpressionGazeHorizontal");}
            }
            if(s.Eyes)
            {
                Transform Bone(string name)=>s.Eyes.bones.FirstOrDefault(t=>t.name==name);
                s.ThighL=Bone("Thigh.L");s.ShinL=Bone("Shin.L");s.ThighR=Bone("Thigh.R");s.ShinR=Bone("Shin.R");s.Hips=Bone("Hips");
                s.Head=Bone("Head");s.ShoulderL=Bone("Clavicle.L");s.ShoulderR=Bone("Clavicle.R");s.FootL=Bone("Foot.L");s.FootR=Bone("Foot.R");
            }
            var animator=s.Model.GetComponent<Animator>();if(!animator)animator=s.Model.AddComponent<Animator>();
            animator.runtimeAnimatorController=null;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            s.Graph=PlayableGraph.Create("Room Lobby unified motion "+index);s.Graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            AnimationClipPlayable Make(AnimationClip clip){var p=AnimationClipPlayable.Create(s.Graph,clip);p.SetSpeed(0);p.SetApplyFootIK(false);p.SetApplyPlayableIK(false);return p;}
            s.Idle=Make(style.LobbyIdleSoft?style.LobbyIdleSoft:style.Idle);s.Scratch=Make(style.LobbyScratchHead?style.LobbyScratchHead:style.Idle);s.Look=Make(style.LobbyLookAround?style.LobbyLookAround:style.Idle);
            s.Mixer=AnimationMixerPlayable.Create(s.Graph,3);s.Graph.Connect(s.Idle,0,s.Mixer,0);s.Graph.Connect(s.Scratch,0,s.Mixer,1);s.Graph.Connect(s.Look,0,s.Mixer,2);s.Mixer.SetInputWeight(0,1);
            AnimationPlayableOutput.Create(s.Graph,"One lobby pose and expression owner",animator).SetSourcePlayable(s.Mixer);s.Graph.Play();s.Graph.Evaluate(0);
            if(s.FootL){s.AnchorL=s.Model.transform.InverseTransformPoint(s.FootL.position);s.FootRotationL=s.FootL.rotation;}
            if(s.FootR){s.AnchorR=s.Model.transform.InverseTransformPoint(s.FootR.position);s.FootRotationR=s.FootR.rotation;}
            s.SoleL=SolePoint(s.Eyes,s.FootL);s.SoleR=SolePoint(s.Eyes,s.FootR);
            if(keepMotion&&prevRandom!=null&&prevMotionRandom!=null)
            {
                s.Random=prevRandom;s.MotionRandom=prevMotionRandom;
                s.Time=prevTime;s.BlinkAt=prevBlinkAt;s.BlinkAge=prevBlinkAge;s.Blinks=prevBlinks;
                s.Clock=prevClock;s.IdlePhase=prevPhase;s.NextGesture=prevNextGesture;s.Gesture=prevGesture;s.GestureAge=prevGestureAge;s.LastGesture=prevLastGesture;
                s.ScratchStarts=prevScratch;s.LookStarts=prevLook;
                AdvanceMotion(s,0);
            }
            else
            {
                int seed=17+index;foreach(char ch in identity??"")seed=unchecked(seed*31+ch);s.Random=new System.Random(seed);s.MotionRandom=new System.Random(seed^0x517cc1b7);
                s.Time=(float)s.Random.NextDouble()*3;s.BlinkAt=s.Time+Rest(s);s.BlinkAge=-1;s.Blinks=0;
                s.Clock=0;s.IdlePhase=(float)s.MotionRandom.NextDouble()*3.6f;s.NextGesture=characterScreen?1.4f:GestureRest(s);s.Gesture=0;s.LastGesture=0;s.ScratchStarts=s.LookStarts=0;
            }
            s.Shadow=new GameObject("Lobby soft foot shadows");s.Shadow.transform.SetParent(stage.transform);s.Shadow.transform.position=s.Model.transform.position;
            var bodyShadow=Shadow(s,"Soft body shadow",new Vector3(.96f,1,1.50f),27+index,.22f);s.BodyShadowRenderer=bodyShadow.GetComponent<Renderer>();
            s.ContactL=Shadow(s,"Left foot contact",new Vector3(.54f,1,1.45f),27+index,.72f);s.ContactLRenderer=s.ContactL.GetComponent<Renderer>();
            s.ContactR=Shadow(s,"Right foot contact",new Vector3(.54f,1,1.45f),27+index,.72f);s.ContactRRenderer=s.ContactR.GetComponent<Renderer>();
            if(mainMenu) ConfigureMainGrip(s,index);
            s.Renderers=s.Model.GetComponentsInChildren<Renderer>(true).Concat(s.Shadow.GetComponentsInChildren<Renderer>()).ToArray();
            s.BaseMaterials=s.Renderers.Select(r=>r.sharedMaterials).ToArray();
            s.MaterialRevision=-1;
            foreach(var r in s.Renderers){r.renderingLayerMask=128;r.shadowCastingMode=ShadowCastingMode.Off;r.forceRenderingOff=true;}
            next=0;
        }
        // Main-only prop and pose; never participates in gameplay or the lobby gestures.
        void RegisterAccessory(Slot s){
            RegisterCosmetic(s,s.Outfit.Shirt,s.Outfit.SourceMaterials);
            RegisterCosmetic(s,s.Accessory.Visual,s.Accessory.SourceMaterials);
        }
        void RegisterCosmetic(Slot s,Renderer r,Material[] source){
            if(!r)return;
            int index=System.Array.IndexOf(s.Renderers,r);
            if(index>=0){
                if(source!=null&&!s.BaseMaterials[index].SequenceEqual(source)){
                    s.BaseMaterials[index]=source;s.MaterialRevision=-1;
                }
                return;
            }
            r.renderingLayerMask=128;r.shadowCastingMode=ShadowCastingMode.Off;r.forceRenderingOff=true;
            s.Renderers=s.Renderers.Concat(new Renderer[]{r}).ToArray();s.BaseMaterials=s.BaseMaterials.Concat(new[]{source??r.sharedMaterials}).ToArray();s.MaterialRevision=-1;
        }
        void ConfigureMainGrip(Slot s,int index)
        {
            var settings=DodgeDislodge.M0d.M0dArena.Instance?.Settings;
            if(!settings||!settings.BallVisualPrefab||!s.Eyes)return;
            s.MainUpper=s.Eyes.bones.FirstOrDefault(t=>t.name=="UpperArm.R");
            s.MainFore=s.Eyes.bones.FirstOrDefault(t=>t.name=="ForeArm.R");
            s.MainHand=s.Eyes.bones.FirstOrDefault(t=>t.name=="Hand.R");
            if(!s.MainUpper||!s.MainFore||!s.MainHand)return;
            int bone=Array.IndexOf(s.Eyes.bones,s.MainHand),count=0;Vector3 sum=Vector3.zero;
            var mesh=s.Eyes.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;var bind=mesh.bindposes[bone];
            for(int i=0;i<vertices.Length;i++)
            {
                var w=weights[i];
                if(w.boneIndex0==bone&&w.weight0>.9f||w.boneIndex1==bone&&w.weight1>.9f||w.boneIndex2==bone&&w.weight2>.9f||w.boneIndex3==bone&&w.weight3>.9f){sum+=bind.MultiplyPoint3x4(vertices[i]);count++;}
            }
            s.MainContact=(count>0?sum/count:Vector3.up*.085f)+new Vector3(-.065f,0,0);
            s.MainBallSettings=settings;
            s.MainBall=Object.Instantiate(settings.BallVisualPrefab,s.Model.transform);
            s.MainBall.name="Main cherry ball - visual prop only";s.MainBall.transform.localScale=Vector3.one*settings.Diameter;
            foreach(var t in s.MainBall.GetComponentsInChildren<Transform>(true))t.gameObject.layer=27+index;
        }
        static void ApplyMainGrip(Slot s)
        {
            if(!s.MainBall)return;
            var model=s.Model.transform;var settings=s.MainBallSettings;
            if(s.ShoulderR)s.ShoulderR.rotation=Quaternion.FromToRotation(s.MainUpper.position-s.ShoulderR.position,model.right+model.forward*.3f)*s.ShoulderR.rotation;
            var rotation=model.rotation*Quaternion.LookRotation(-Vector3.up,Vector3.forward);
            var normal=model.TransformDirection(new Vector3(1,-.15f,s.Choice==1?-.25f:0).normalized);
            var target=model.TransformPoint(settings.CharacterGripOffset+new Vector3(.16f,0,-.10f))+normal*(settings.Radius+.024f)-rotation*s.MainContact;
            M6aLobbyKinematics.Solve(s.MainUpper,s.MainFore,s.MainHand,target,model.TransformPoint(new Vector3(.9f,.75f,.35f)));
            s.MainHand.rotation=rotation;
            // Follow the achieved contact, including tiny idle changes; never stretch bones.
            s.MainBall.transform.position=s.MainHand.TransformPoint(s.MainContact)-normal*(settings.Radius+.024f);
            s.MainBall.transform.rotation=model.rotation;
        }
        static Mesh MakeShadowDiscMesh()
        {
            const int segments=48;float[] radii={0,.16f,.30f,.41f,.50f},alpha={1,.80f,.42f,.12f,0};
            var v=new Vector3[1+segments*(radii.Length-1)];var c=new Color[v.Length];var uv=new Vector2[v.Length];
            var tri=new System.Collections.Generic.List<int>();
            var shade= new Color(.14f,.10f,.07f,1);
            if(QualitySettings.activeColorSpace==ColorSpace.Linear)shade=shade.linear;
            v[0]=Vector3.zero;c[0]=shade;uv[0]=new Vector2(.5f,.5f);
            for(int r=1;r<radii.Length;r++)for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments;int n=1+(r-1)*segments+i;
                float x=Mathf.Cos(a)*radii[r],z=Mathf.Sin(a)*radii[r];
                v[n]=new Vector3(x,0,z);c[n]=new Color(shade.r,shade.g,shade.b,alpha[r]);uv[n]=new Vector2(.5f+x,.5f+z);
                int next=1+(r-1)*segments+(i+1)%segments;
                if(r==1)tri.AddRange(new[]{0,next,n});
                else{int p=n-segments,pn=next-segments;tri.AddRange(new[]{p,pn,n,n,pn,next});}
            }
            var mesh=new Mesh{name="Lobby shared shadow quad",vertices=v,colors=c,uv=uv,triangles=tri.ToArray()};
            mesh.RecalculateBounds();return mesh;
        }
        Transform Shadow(Slot slot,string name,Vector3 scale,int layer,float fade)
        {
            var quad=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));quad.layer=layer;quad.transform.SetParent(slot.Shadow.transform,false);quad.transform.localPosition=Vector3.up*.006f;quad.transform.localScale=scale;
            quad.GetComponent<MeshFilter>().sharedMesh=shadowQuad;var mr=quad.GetComponent<MeshRenderer>();mr.sharedMaterial=shadowMaterial;
            mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;mr.lightProbeUsage=LightProbeUsage.Off;mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
            var block=new MaterialPropertyBlock();block.SetFloat("_Fade",fade);mr.SetPropertyBlock(block);
            return quad.transform;
        }
        static float Rest(Slot s)
        {
            float minimum=s.Settings?Mathf.Max(.2f,s.Settings.MinimumRest):3;
            float maximum=s.Settings?Mathf.Max(minimum,s.Settings.MaximumRest):6;
            return Mathf.Lerp(minimum,maximum,(float)s.Random.NextDouble());
        }
        float GestureRest(Slot s)=>characterScreen?Mathf.Lerp(2.4f,4.0f,(float)s.MotionRandom.NextDouble()):Mathf.Lerp(Mathf.Max(1,style.GestureMinimumRest),Mathf.Max(style.GestureMinimumRest,style.GestureMaximumRest),(float)s.MotionRandom.NextDouble());
        static float Soft(float value){float t=Mathf.Clamp01(value);return t*t*t*(10+t*(-15+6*t));}
        static float EyeLook(float t)
        {
            t+=.23f;if(t<.9f)return Soft(t/.9f);if(t<1.5f)return 1;if(t<2.35f)return Mathf.Lerp(1,-.75f,Soft((t-1.5f)/.85f));if(t<2.8f)return -.75f;return Mathf.Lerp(-.75f,0,Soft((t-2.8f)/1f));
        }
        void AdvanceMotion(Slot s,float step)
        {
            s.Clock+=step;
            if(!mainMenu&&s.Gesture==0&&s.Clock>=s.NextGesture)
            {
                s.Gesture=s.LastGesture==0?s.MotionRandom.Next(1,3):3-s.LastGesture;s.GestureAge=0;
                if(s.Gesture==1)s.ScratchStarts++;else s.LookStarts++;
            }
            float idleLength=style.LobbyIdleSoft?style.LobbyIdleSoft.length:style.Idle.length;
            s.Idle.SetTime((s.Clock+s.IdlePhase)%Mathf.Max(.01f,idleLength));float weight=0;
            if(s.Gesture!=0)
            {
                float duration=s.Gesture==1?(style.LobbyScratchHead?style.LobbyScratchHead.length:3.1f):(style.LobbyLookAround?style.LobbyLookAround.length:3.8f);
                s.GestureAge+=step;
                if(s.GestureAge>=duration){s.LastGesture=s.Gesture;s.Gesture=0;s.NextGesture=s.Clock+GestureRest(s);}
                else
                {
                    weight=Soft(s.GestureAge/.35f)*Soft((duration-s.GestureAge)/.40f);
                    if(s.Gesture==1)s.Scratch.SetTime(s.GestureAge);else s.Look.SetTime(s.GestureAge);
                }
            }
            s.Mixer.SetInputWeight(0,1-weight);s.Mixer.SetInputWeight(1,s.Gesture==1?weight:0);s.Mixer.SetInputWeight(2,s.Gesture==2?weight:0);s.Graph.Evaluate(0);
            if(mainMenu)ApplyMainGrip(s);
            // Only correct the tiny nonlinear foot drift introduced by blending two baked IK poses.
            // This is the same pose owner, after its one graph; no second controller or bone scale.
            if(s.ThighL&&s.ShinL&&s.FootL)
            {
                var target=s.Model.transform.TransformPoint(s.AnchorL);M6aLobbyKinematics.Solve(s.ThighL,s.ShinL,s.FootL,target,s.Model.transform.TransformPoint(new Vector3(-.30f,.30f,.50f)));s.FootL.rotation=s.FootRotationL;
                MaximumIdleFootShift=Mathf.Max(MaximumIdleFootShift,Vector3.Distance(target,s.FootL.position));
            }
            if(s.ThighR&&s.ShinR&&s.FootR)
            {
                var target=s.Model.transform.TransformPoint(s.AnchorR);M6aLobbyKinematics.Solve(s.ThighR,s.ShinR,s.FootR,target,s.Model.transform.TransformPoint(new Vector3(.30f,.30f,.50f)));s.FootR.rotation=s.FootRotationR;
                MaximumIdleFootShift=Mathf.Max(MaximumIdleFootShift,Vector3.Distance(target,s.FootR.position));
            }
            if(s.Eyes&&s.Gaze>=0)s.Eyes.SetBlendShapeWeight(s.Gaze,s.Gesture==2?EyeLook(s.GestureAge)*60*weight:s.Gesture==1?12*weight:0);
        }
        public readonly struct MotionInfo
        {
            public readonly bool Present;public readonly int Gesture,Scratch,Look;public readonly float Clock,Phase,Age;public readonly Vector3 Hips,FeetL,FeetR,Root;public readonly Quaternion RootRotation;public readonly Vector3 Scale;
            public MotionInfo(bool present,int gesture,int scratch,int look,float clock,float phase,float age,Vector3 hips,Vector3 feetL,Vector3 feetR,Vector3 root,Quaternion rotation,Vector3 scale)
            {Present=present;Gesture=gesture;Scratch=scratch;Look=look;Clock=clock;Phase=phase;Age=age;Hips=hips;FeetL=feetL;FeetR=feetR;Root=root;RootRotation=rotation;Scale=scale;}
        }
        public MotionInfo Motion(int index)
        {
            var s=slots[index];return s.Model?new MotionInfo(true,s.Gesture,s.ScratchStarts,s.LookStarts,s.Clock,s.IdlePhase,s.GestureAge,s.Hips.position,s.FootL.position,s.FootR.position,s.Model.transform.position,s.Model.transform.rotation,s.Model.transform.localScale):default;
        }
        public void Tick(float delta)
        {
            if(!visible)return;
            if(!ExternalTarget)for(int i=0;i<slots.Length;i++)EnsureTarget(i);
            foreach(var s in slots)if(s.Model)
            {
                if(s.MaterialRevision!=M6bGraphics.Revision){
                    for(int i=0;i<s.Renderers.Length;i++)s.Renderers[i].sharedMaterials=s.BaseMaterials[i].Select(m=>M6bGraphics.Resolve(M6bGraphics.Unresolve(m))).ToArray();
                    s.MaterialRevision=M6bGraphics.Revision;
                }
                s.Hair.Apply(s.RequestedHair,true);
                float step=Mathf.Min(.1f,Mathf.Max(0,delta));s.Time+=Mathf.Min(.05f,step);AdvanceMotion(s,step);
                if(s.BlinkAge<0&&s.Time>=s.BlinkAt){s.BlinkAge=0;BlinkCount++;s.Blinks++;}
                float weight=0;
                if(s.BlinkAge>=0)
                {
                    s.BlinkAge+=Mathf.Min(.05f,delta);float p=s.BlinkAge/Mathf.Max(.08f,s.Settings?s.Settings.BlinkSeconds:.15f);
                    weight=p<.4f?Mathf.SmoothStep(0,1,p/.4f):Mathf.SmoothStep(1,0,(p-.4f)/.6f);
                    if(p>=1){weight=0;s.BlinkAge=-1;s.BlinkAt=s.Time+Rest(s);}
                }
                if(s.Eyes&&s.Blink>=0)s.Eyes.SetBlendShapeWeight(s.Blink,weight*100);
                bool sole=M6bGraphics.ActiveRefinement&&M6bGraphics.ActiveRefinement.PreviewSoleContact;
                var shadowRot=characterScreen?Quaternion.Euler(0,ViewYaw,0):Quaternion.identity;
                if(s.BodyShadowRenderer)s.BodyShadowRenderer.transform.localRotation=shadowRot;
                if(s.FootL&&s.ContactL){var p=sole?s.FootL.TransformPoint(s.SoleL):s.FootL.position;p.y=.004f;s.ContactL.SetPositionAndRotation(p,shadowRot);}
                if(s.FootR&&s.ContactR){var p=sole?s.FootR.TransformPoint(s.SoleR):s.FootR.position;p.y=.004f;s.ContactR.SetPositionAndRotation(p,shadowRot);}
            }
            if(Time.unscaledTimeAsDouble<next)return;next=Time.unscaledTimeAsDouble+1.0/30;
            watch.Restart();
            var mode=RenderSettings.ambientMode;var sky=RenderSettings.ambientSkyColor;var equator=RenderSettings.ambientEquatorColor;var ground=RenderSettings.ambientGroundColor;
            var reflectionMode=RenderSettings.defaultReflectionMode;var reflection=RenderSettings.customReflection;float strength=RenderSettings.reflectionIntensity;
            var previousSun=RenderSettings.sun;
            try
            {
                var refinement=M6bGraphics.ActiveRefinement;
                if(refinement&&refinement.PreviewOwnSun)RenderSettings.sun=key;
                key.transform.rotation=Quaternion.Euler(refinement?refinement.PreviewKeyEuler:new Vector3(30,150,0));
                // The Character screen lights the model from the mirrored side.
                if(characterScreen){var e=refinement?refinement.PreviewKeyEuler:new Vector3(35,125,0);key.transform.rotation=Quaternion.Euler(e.x,-e.y,0);}
                bool extra=refinement;float mirror=characterScreen?-1:1;
                rim.enabled=extra&&refinement.PreviewRimIntensity>0;if(rim.enabled){rim.color=refinement.PreviewRim;rim.intensity=refinement.PreviewRimIntensity;rim.transform.rotation=Quaternion.Euler(refinement.PreviewRimEuler.x,refinement.PreviewRimEuler.y*mirror,0);}
                bounce.enabled=extra&&refinement.PreviewBounceIntensity>0;if(bounce.enabled){bounce.color=refinement.PreviewBounce;bounce.intensity=refinement.PreviewBounceIntensity;bounce.transform.rotation=Quaternion.Euler(refinement.PreviewBounceEuler.x,refinement.PreviewBounceEuler.y*mirror,0);}
                shadowMaterial.SetColor("_BaseColor",new Color(1,1,1,refinement?refinement.PreviewContactOpacity:1));
                key.color=refinement?refinement.PreviewKey:new Color(1,.96f,.88f);key.intensity=refinement?refinement.PreviewKeyIntensity:1.55f;
                fill.color=refinement?refinement.PreviewFill:new Color(.81f,.91f,1);fill.intensity=refinement?refinement.PreviewFillIntensity:.45f;
                if(characterScreen)fill.intensity=.55f;
                fill.transform.rotation=Quaternion.Euler(refinement?refinement.PreviewFillEuler:new Vector3(10,-45,0));
                if(characterScreen)fill.transform.rotation=Quaternion.Euler(10,45,0);
                RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.68f,.75f,.83f);RenderSettings.ambientEquatorColor=new Color(.55f,.56f,.57f);RenderSettings.ambientGroundColor=new Color(.4f,.35f,.28f);
                if(refinement){RenderSettings.ambientSkyColor=refinement.PreviewSky;RenderSettings.ambientEquatorColor=refinement.PreviewEquator;RenderSettings.ambientGroundColor=refinement.PreviewGround;}
                if(style.Look&&style.Look.Reflection){RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflection=style.Look.Reflection;RenderSettings.reflectionIntensity=.65f;}
                if(refinement)RenderSettings.reflectionIntensity=refinement.PreviewReflection;
                key.enabled=fill.enabled=true;
                for(int i=0;i<slots.Length;i++)
                {
                    var s=slots[i];if(!s.Model)continue;camera.cullingMask=1<<(27+i);
                    bool head=characterScreen&&HeadFraming;camera.orthographicSize=head?(s.Choice==1?.66f:.57f):characterScreen?1.16f:mainMenu?1.25f:1.10f;
                    var center=s.Model.transform.position+new Vector3(mainMenu?.10f:0,head?(s.Choice==1?1.65f:1.72f):characterScreen?1.06f:1.025f,0);
                    if(head)center+=Vector3.back*(s.Choice==1?.17f:.10f);
                    var offset=new Vector3(.02f,head?.15f:mainMenu?.75f:.45f,5);
                    if(characterScreen)offset=Quaternion.Euler(0,ViewYaw,0)*offset;
                    camera.transform.position=center+offset;camera.transform.LookAt(center);
                    foreach(var r in s.Renderers)r.forceRenderingOff=false;
                    try{request.destination=head?PortraitTarget:s.Target;RenderPipeline.SubmitRenderRequest(camera,request);RenderCount++;}
                    finally{foreach(var r in s.Renderers)r.forceRenderingOff=true;}
                }
            }
            finally
            {
                key.enabled=fill.enabled=rim.enabled=bounce.enabled=false;RenderSettings.ambientMode=mode;RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;
                RenderSettings.sun=previousSun;
                RenderSettings.defaultReflectionMode=reflectionMode;RenderSettings.customReflection=reflection;RenderSettings.reflectionIntensity=strength;
                LastRenderMilliseconds=watch.Elapsed.TotalMilliseconds;
            }
        }
        static Vector3 SolePoint(SkinnedMeshRenderer skin,Transform foot){
            if(!skin||!foot)return Vector3.zero;
            int bone=Array.IndexOf(skin.bones,foot);if(bone<0)return Vector3.zero;
            var mesh=skin.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;var bind=mesh.bindposes[bone];
            bool Owned(BoneWeight w)=>w.boneIndex0==bone&&w.weight0>.8f||w.boneIndex1==bone&&w.weight1>.8f||w.boneIndex2==bone&&w.weight2>.8f||w.boneIndex3==bone&&w.weight3>.8f;
            float bottom=float.PositiveInfinity;
            for(int i=0;i<vertices.Length;i++)if(Owned(weights[i]))bottom=Mathf.Min(bottom,foot.TransformPoint(bind.MultiplyPoint3x4(vertices[i])).y);
            Vector3 sum=Vector3.zero;int count=0;
            for(int i=0;i<vertices.Length;i++)if(Owned(weights[i])){var local=bind.MultiplyPoint3x4(vertices[i]);if(foot.TransformPoint(local).y<bottom+.025f){sum+=local;count++;}}
            return count>0?sum/count:Vector3.zero;
        }
        static void Clear(Slot s){if(s.Graph.IsValid())s.Graph.Destroy();if(s.Model){s.Model.SetActive(false);Object.Destroy(s.Model);}if(s.Shadow){s.Shadow.SetActive(false);Object.Destroy(s.Shadow);}s.Model=null;s.Shadow=null;s.Eyes=null;}
        public void Dispose(){foreach(var s in slots){Clear(s);s.Image.image=null;s.Target.Release();Object.Destroy(s.Target);}if(portraitTarget){portraitTarget.Release();Object.Destroy(portraitTarget);}Object.Destroy(stage);Object.Destroy(shadowMaterial);Object.Destroy(shadowTexture);Object.Destroy(shadowQuad);}
    }
}
