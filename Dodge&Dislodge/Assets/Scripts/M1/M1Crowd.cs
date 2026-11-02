using System;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace DodgeDislodge.M1
{
    // One local presentation controller, one shared mesh, no per-spectator objects/Animator/network.
    [DefaultExecutionOrder(1000)]
    public sealed class M1Crowd : MonoBehaviour
    {
        public M1CrowdProfile Profile;
        public bool Animate=true;
        public float PresentationSeconds { get; private set; }
        public int ReactionCount { get; private set; }
        public int LastReaction { get; private set; }
        public int ActivePeople { get; private set; }
        public Mesh AnimatedMesh => mesh;
        public int PersonLimit { get; set; } = int.MaxValue; // Cluster inspection; production uses every seat.
        public M0bMatchState SourceOverride { get; set; } // Optional explicit local presentation source.
        static readonly ProfilerMarker updateMarker=new ProfilerMarker("DD.Crowd.UpdateMesh");
        struct Person { public float Start,End,Next,Speed,Pending,PendingDuration; public int Action,Variant,Cycle; }
        Person[] people;
        NativeArray<float3> localVertices, restNormals, vertices, normals;
        NativeArray<int> vertexParts;
        NativeArray<float4x4> transforms;
        Mesh mesh; MeshFilter filter; MeshRenderer render;
        MeshFilter[] replaced; Mesh[] originals;
        M0bMatchState source; M0aSessionController session;
        readonly M1CrowdEvents events=new M1CrowdEvents();
        float lastSample=-1, lastReactionAt=-100; int lastPriority;
        public static M1Crowd Install(GameObject room)
        {
            if(!room)return null;
            var existing=room.GetComponentInChildren<M1Crowd>(true);if(existing)return existing;
            var profile=Resources.Load<M1CrowdProfile>("GymCrowdProfile");if(!profile||!profile.Crowd)return null;
            var filters=room.GetComponentsInChildren<MeshFilter>();int matches=0;
            foreach(var f in filters)foreach(var r in profile.Replacements)if(f.sharedMesh==r.Original){matches++;break;}
            if(matches!=profile.Replacements.Length)return null; // Never alter a different gym revision.
            var go=new GameObject("Seated crowd - shared local animation");go.transform.SetParent(room.transform,false);
            var crowd=go.AddComponent<M1Crowd>();crowd.Profile=profile;
            crowd.replaced=new MeshFilter[matches];crowd.originals=new Mesh[matches];int index=0;
            foreach(var f in filters)foreach(var r in profile.Replacements)if(f.sharedMesh==r.Original)
            {crowd.replaced[index]=f;crowd.originals[index++]=f.sharedMesh;f.sharedMesh=r.Architecture;break;}
            crowd.Initialize();return crowd;
        }
        public void Initialize()
        {
            if(mesh||!Profile||!Profile.Crowd)return;
            mesh=Instantiate(Profile.Crowd);mesh.name="Crowd shared animated mesh";mesh.MarkDynamic();
            filter=gameObject.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
            render=gameObject.AddComponent<MeshRenderer>();render.sharedMaterials=Profile.Materials;
            render.shadowCastingMode=ShadowCastingMode.On;render.receiveShadows=true;
            var originalVertices=mesh.vertices;var originalNormals=mesh.normals;int count=originalVertices.Length;
            localVertices=new NativeArray<float3>(count,Allocator.Persistent);restNormals=new NativeArray<float3>(count,Allocator.Persistent);
            vertices=new NativeArray<float3>(count,Allocator.Persistent);normals=new NativeArray<float3>(count,Allocator.Persistent);
            vertexParts=new NativeArray<int>(count,Allocator.Persistent);transforms=new NativeArray<float4x4>(Profile.Parts.Length,Allocator.Persistent);
            for(int i=0;i<Profile.Parts.Length;i++)
            {
                var part=Profile.Parts[i];transforms[i]=float4x4.Translate(part.Pivot);
                for(int k=part.Start;k<part.Start+part.Count;k++)
                {localVertices[k]=originalVertices[k]-part.Pivot;restNormals[k]=originalNormals[k];vertexParts[k]=i;}
            }
            people=new Person[Profile.Seats.Length];
            for(int i=0;i<people.Length;i++)
            {
                int seed=Profile.Seats[i].Seed;float speed=Mathf.Lerp(.9f,1.1f,Random01(seed+4));
                float duration=Profile.ActionSeconds/speed,period=duration/Profile.BackgroundActiveFraction;
                float age=Random01(seed+1)*period;
                people[i]=new Person{Speed=speed,Start=-age,End=duration-age,Next=period-age,
                    Action=Random01(seed+2)<.5f?1:2,Variant=(int)(Random01(seed+3)*3),Pending=-1};
            }
            Sample(0);
        }
        void LateUpdate()
        {
            if(!mesh)return;
            if(!session)session=M0aSessionController.Instance;
            var next=SourceOverride?SourceOverride:source;
            if(!next||!next.IsSpawned)next=M0bMatchState.FindFor(session?session.Netcode:null);
            if(next!=source){source=next;events.Clear();ClearReactions();}
            bool valid=source&&source.IsSpawned&&source.Snapshot.Initialized;
            bool paused=Time.timeScale==0||(valid&&source.Snapshot.GameplayPaused)||
                (session&&session.Recovery!=null&&session.Recovery.IsRecovering);
            if(valid)
            {
                int reaction=events.Observe(source.Snapshot);
                if(events.ScopeChanged)ClearReactions();
                if(reaction>0&&!paused)React(reaction);
            }
            else events.Clear();
            if(paused||!Animate)return;
            PresentationSeconds+=Time.deltaTime;
            if(PresentationSeconds-lastSample<1f/Mathf.Max(15,Profile.UpdatesPerSecond))return;
            Sample(PresentationSeconds);
        }
        void ClearReactions()
        {
            lastReactionAt=-100;lastPriority=0;
            if(people!=null)for(int i=0;i<people.Length;i++){var p=people[i];p.Pending=-1;people[i]=p;}
        }
        public void React(int priority)
        {
            float now=PresentationSeconds;
            if(priority<=lastPriority&&now-lastReactionAt<Profile.HitCooldown)return;
            lastReactionAt=now;lastPriority=priority;LastReaction=priority;ReactionCount++;
            float density=priority>=3?Profile.ResultDensity:priority==2?Profile.EliminationDensity:Profile.HitDensity;
            float duration=priority>=3?Profile.ResultSeconds:Profile.HitSeconds;
            for(int i=0;i<people.Length;i++)
            {
                int seed=Profile.Seats[i].Seed;
                if(Random01(seed+ReactionCount*73)>density)continue;
                var p=people[i];p.Pending=now+Random01(seed+17)*Profile.GroupDelay;p.PendingDuration=duration;people[i]=p;
            }
        }
        public void Sample(float time)
        {
            if(!mesh)return;
            using(updateMarker.Auto())
            {
                lastSample=time;ActivePeople=0;
                for(int i=0;i<people.Length;i++)
                {
                    var p=people[i];
                    if(p.Pending>=0&&time>=p.Pending)
                    {
                        // Let an already fading gesture finish rather than snapping its envelope up.
                        if(time<p.End&&time>p.End-Profile.BlendSeconds)
                        {p.Pending=p.End+.04f;people[i]=p;continue;}
                        if(time>=p.End)Begin(ref p,i,time);
                        p.End=Mathf.Max(p.End,time+p.PendingDuration);p.Next=p.End+RestSeconds(i,p);p.Pending=-1;
                    }
                    if(time>=p.Next)Begin(ref p,i,time);
                    if(time<p.End&&i<PersonLimit)ActivePeople++;
                    people[i]=p;
                }
                for(int partIndex=0;partIndex<Profile.Parts.Length;partIndex++)
                {
                    var part=Profile.Parts[partIndex];
                    if(part.Kind==5)continue; // Lap/shins stay seated, never lifted.
                    var seat=Profile.Seats[part.Person];var p=people[part.Person];
                    float weight=part.Person>=PersonLimit?0:Envelope(time,p.Start,p.End,Profile.BlendSeconds);
                    float phase=(time-p.Start)*p.Speed;
                    float idle=part.Person>=PersonLimit?0:Mathf.Sin(time*.68f+seat.Seed)*Mathf.Pow(.5f+.5f*Mathf.Sin(time*.21f+seat.Seed*.17f),3);
                    float sway=idle*.9f+weight*Mathf.Sin(phase*3.2f)*1.3f;
                    var torso=Quaternion.Euler(weight*1.8f,0,sway);
                    Vector3 hip=seat.Origin+Vector3.up*.23f,position;Quaternion rotation;
                    if(part.Kind<=1)
                    {
                        rotation=torso;position=hip+torso*(part.Pivot-hip);
                        if(part.Kind==1)
                        {
                            var head=seat.Head;
                            var yaw=Quaternion.Euler(idle*.8f,idle*2f,0);
                            position=hip+torso*(head-hip+yaw*(part.Pivot-head));rotation=torso*yaw;
                        }
                    }
                    else
                    {
                        ArmPose(seat,p.Action,p.Variant,phase,weight,part.Side,out var shoulder,out var elbow,out var hand);
                        shoulder=hip+torso*(shoulder-hip);elbow=hip+torso*(elbow-hip);hand=hip+torso*(hand-hip);
                        var a=part.Kind==2?shoulder:elbow;var b=part.Kind==2?elbow:hand;
                        position=part.Kind==4?hand:(a+b)*.5f;
                        rotation=part.Kind==4?torso:Quaternion.FromToRotation(part.Direction,b-a);
                    }
                    transforms[partIndex]=float4x4.TRS(position,new quaternion(rotation.x,rotation.y,rotation.z,rotation.w),new float3(1));
                }
                new RigidPartsJob{Local=localVertices,RestNormals=restNormals,Part=vertexParts,Transforms=transforms,Positions=vertices,Normals=normals}.Schedule(vertices.Length,512).Complete();
                const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
                mesh.SetVertices(vertices,0,vertices.Length,flags);mesh.SetNormals(normals,0,normals.Length,flags);
            }
        }
        [BurstCompile(CompileSynchronously=true)]
        struct RigidPartsJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float3> Local,RestNormals;
            [ReadOnly] public NativeArray<int> Part;
            [ReadOnly] public NativeArray<float4x4> Transforms;
            [WriteOnly] public NativeArray<float3> Positions,Normals;
            public void Execute(int i)
            {var matrix=Transforms[Part[i]];Positions[i]=math.transform(matrix,Local[i]);Normals[i]=math.rotate(matrix,RestNormals[i]);}
        }
        float RestSeconds(int i,Person p)=>Profile.ActionSeconds/p.Speed*(1/Profile.BackgroundActiveFraction-1)*Mathf.Lerp(.85f,1.15f,Random01(Profile.Seats[i].Seed+p.Cycle*13));
        void Begin(ref Person p,int i,float time)
        {
            p.Cycle++;p.Start=time;p.End=time+Profile.ActionSeconds/p.Speed;
            p.Action=Random01(Profile.Seats[i].Seed+p.Cycle*31)<.5f?1:2;
            p.Variant=(int)(Random01(Profile.Seats[i].Seed+p.Cycle*47)*3);p.Next=p.End+RestSeconds(i,p);
        }
        static float Envelope(float t,float start,float end,float blend)
            =>Mathf.SmoothStep(0,1,Mathf.Clamp01((t-start)/blend))*Mathf.SmoothStep(0,1,Mathf.Clamp01((end-t)/blend));
        public static float Random01(int seed)
        {unchecked{uint x=(uint)seed;x^=x>>16;x*=0x7feb352d;x^=x>>15;x*=0x846ca68b;x^=x>>16;return (x&0xffffff)/16777216f;}}
#if UNITY_EDITOR
        public void InspectGesture(int action,float phase,int limit)
        {
            Animate=false;PersonLimit=limit;
            for(int i=0;i<people.Length;i++){var p=people[i];p.Action=action;p.Variant=i%3;p.Start=-phase/p.Speed;p.End=100;p.Next=200;p.Pending=-1;people[i]=p;}
            Sample(0);
        }
#endif
        public static void RestArm(M1CrowdProfile.Seat s,int side,out Vector3 shoulder,out Vector3 elbow,out Vector3 hand)
        {
            shoulder=s.Origin+new Vector3(side*.28f,.88f,0);
            elbow=s.Origin+new Vector3(side*.32f,.65f,-.06f);
            hand=s.Origin+new Vector3(side*.26f,.40f,-.25f);
        }
        public static void ArmPose(M1CrowdProfile.Seat s,int action,int variant,float phase,float weight,int side,out Vector3 shoulder,out Vector3 elbow,out Vector3 hand)
        {
            RestArm(s,side,out shoulder,out var restElbow,out var restHand);
            float upper=Vector3.Distance(shoulder,restElbow),lower=Vector3.Distance(restElbow,restHand);
            Vector3 target=restHand;
            if(action==1)
            {
                float clap=.5f+.5f*Mathf.Cos(phase*Mathf.PI*2*1.65f);
                target=s.Origin+new Vector3(side*(.095f+.16f*clap),.80f,-.43f);
            }
            else if(action==2&&(variant==0||(variant==1?side<0:side>0)))
                target=s.Origin+new Vector3(side*(.35f+.004f*Mathf.Sin(phase*4.2f)),1.35f+.05f*Mathf.Cos(phase*4.2f),-.19f-.025f*Mathf.Sin(phase*4.2f));
            target=Vector3.Lerp(restHand,target,weight);
            var delta=target-shoulder;float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.005f,upper+lower-.002f);
            var axis=delta.normalized;hand=shoulder+axis*distance;
            var pole=Vector3.Lerp(restElbow-shoulder,new Vector3(side*.02f,-.15f,-.25f),weight);
            pole=(pole-axis*Vector3.Dot(pole,axis)).normalized;
            float along=(upper*upper-lower*lower+distance*distance)/(2*distance);
            elbow=shoulder+axis*along+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
        }
        void OnDestroy()
        {
            if(replaced!=null)for(int i=0;i<replaced.Length;i++)if(replaced[i])replaced[i].sharedMesh=originals[i];
            if(mesh)Destroy(mesh);
            if(localVertices.IsCreated)localVertices.Dispose();if(restNormals.IsCreated)restNormals.Dispose();
            if(vertices.IsCreated)vertices.Dispose();if(normals.IsCreated)normals.Dispose();
            if(vertexParts.IsCreated)vertexParts.Dispose();if(transforms.IsCreated)transforms.Dispose();
        }
    }

    // Confirmed snapshot transitions only. First sample/rejoin/round baseline never replays history.
    public sealed class M1CrowdEvents
    {
        bool initialized;M0bMatchSnapshot previous;
        public bool ScopeChanged {get;private set;}
        public void Clear(){initialized=false;ScopeChanged=true;}
        public int Observe(M0bMatchSnapshot next)
        {
            ScopeChanged=!initialized||!next.RoomId.Equals(previous.RoomId)||next.Loop.MatchGeneration!=previous.Loop.MatchGeneration||next.Round!=previous.Round;
            if(ScopeChanged){previous=next;initialized=true;return 0;}
            if(next.Revision<=previous.Revision)return 0;
            int result=0;
            if(next.Phase==M0bPhase.MatchEnd&&previous.Phase!=M0bPhase.MatchEnd)result=4;
            else if(next.Phase==M0bPhase.RoundEnd&&previous.Phase!=M0bPhase.RoundEnd)result=3;
            else if((next.Left.Present&&next.Left.Hp<=0&&previous.Left.Hp>0)||
                (next.Right.Present&&next.Right.Hp<=0&&previous.Right.Hp>0)||
                (next.Bodies.Left.Phase==M3.M3Phase.Eliminated&&previous.Bodies.Left.Phase!=M3.M3Phase.Eliminated)||
                (next.Bodies.Right.Phase==M3.M3Phase.Eliminated&&previous.Bodies.Right.Phase!=M3.M3Phase.Eliminated))result=2;
            else if(next.Ball.HitCount>previous.Ball.HitCount&&next.Ball.LastHitShotId!=previous.Ball.LastHitShotId)result=1;
            previous=next;return result;
        }
    }
}
