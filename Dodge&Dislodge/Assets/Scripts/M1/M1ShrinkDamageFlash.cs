using System;
using System.Collections.Generic;
using DodgeDislodge.M0b;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace DodgeDislodge.M1
{
    // Existing authority-issued shrink damage counters identify the source and survive takeover.
    public sealed class M1ShrinkDamageObserver
    {
        FixedString64Bytes room,identity;
        ulong match,body,count;int round,slot=-1;bool initialized;
        public bool ScopeChanged {get;private set;}
        public void Clear(){initialized=false;ScopeChanged=true;}
        public bool Observe(M0bMatchSnapshot s,int index,ulong generation)
        {
            if(index<0||index>1||!s.Initialized||!s.Arena.Enabled||s.Arena.Round!=s.Round||s.Arena.MatchGeneration!=s.Loop.MatchGeneration){Clear();return false;}
            var id=s.Slot(index).AuthenticationId;ulong next=index==0?s.Arena.LeftDamageCount:s.Arena.RightDamageCount;
            ScopeChanged=!initialized||!s.RoomId.Equals(room)||!id.Equals(identity)||s.Loop.MatchGeneration!=match||s.Round!=round||index!=slot||generation!=body;
            bool hit=!ScopeChanged&&next>count;
            room=s.RoomId;identity=id;match=s.Loop.MatchGeneration;round=s.Round;slot=index;body=generation;count=ScopeChanged?next:Math.Max(count,next);initialized=true;
            return hit;
        }
    }

    // Apply in LateUpdate before Unity uploads renderer data, then restore the exact saved
    // property blocks after the camera context. Never edit materials or other tint owners.
    public sealed class M1ShrinkDamageFlash : IDisposable
    {
        sealed class Slot
        {
            public Renderer Renderer;public int Index;
            public readonly MaterialPropertyBlock Before=new MaterialPropertyBlock(),Tinted=new MaterialPropertyBlock();
            public bool Applied;
        }
        readonly M1ShrinkDamageObserver observer=new M1ShrinkDamageObserver();
        readonly List<Slot> slots=new List<Slot>();
        readonly List<Material> materials=new List<Material>(12);
        Renderer[] body,accessory;float age=10;double clock;bool haveClock;
        bool applied;Color color;float duration=.18f,attack=.018f;
        public float Strength {get;private set;}
        public int PulseCount {get;private set;}
        static readonly int BaseColor=Shader.PropertyToID("_BaseColor");
        public M1ShrinkDamageFlash()
        {RenderPipelineManager.endContextRendering+=EndContext;}
        public void Observe(M0bMatchSnapshot snapshot,int slot,ulong generation,double now,bool paused,bool visible,float seconds,float attackSeconds,Color tint)
        {
            Restore();
            bool hit=observer.Observe(snapshot,slot,generation);
            float dt=haveClock&&!paused?(float)Math.Max(0,now-clock):0;clock=now;haveClock=true;
            duration=Mathf.Max(.03f,seconds);attack=Mathf.Clamp(attackSeconds,.001f,duration*.4f);color=tint;
            if(observer.ScopeChanged){age=duration;Restore();}
            if(hit){PulseCount++;age=0;}
            else age+=dt;
            if(!visible){age=duration;Restore();}
            Strength=Envelope(age,duration,attack);
        }
        public static float Envelope(float seconds,float duration=.18f,float attack=.018f)
        {
            if(seconds<0||seconds>=duration)return 0;
            return seconds<attack?Mathf.SmoothStep(0,1,seconds/attack):1-Mathf.SmoothStep(0,1,(seconds-attack)/(duration-attack));
        }
        public void Targets(Renderer[] character,Renderer[] worn)
        {
            if(ReferenceEquals(body,character)&&ReferenceEquals(accessory,worn))return;
            Restore();body=character;accessory=worn;slots.Clear();Add(character);Add(worn);
        }
        void Add(Renderer[] renderers)
        {
            if(renderers==null)return;
            foreach(var r in renderers)
            {
                if(!r)continue;materials.Clear();r.GetSharedMaterials(materials);
                for(int i=0;i<materials.Count;i++)if(materials[i]&&materials[i].HasProperty(BaseColor))slots.Add(new Slot{Renderer=r,Index=i});
            }
        }
        public void Apply()
        {
            if(Strength<=0||applied)return;applied=true;
            Renderer previous=null;
            foreach(var slot in slots)
            {
                var r=slot.Renderer;if(!r||!r.enabled||!r.gameObject.activeInHierarchy)continue;
                if(r!=previous){materials.Clear();r.GetSharedMaterials(materials);previous=r;}
                if(slot.Index>=materials.Count)continue;var mat=materials[slot.Index];if(!mat||!mat.HasProperty(BaseColor))continue;
                r.GetPropertyBlock(slot.Before,slot.Index);r.GetPropertyBlock(slot.Tinted,slot.Index);
                if(slot.Tinted.isEmpty)r.GetPropertyBlock(slot.Tinted); // Preserve renderer-wide overrides too.
                Color original=slot.Tinted.HasColor(BaseColor)?slot.Tinted.GetColor(BaseColor):mat.GetColor(BaseColor);
                // Retain some value separation between hair/cloth/skin while keeping lighting intact.
                float value=Mathf.Max(original.r,Mathf.Max(original.g,original.b));
                Color red=color*Mathf.Lerp(.46f,1,Mathf.Sqrt(Mathf.Clamp01(value)));red.a=original.a;
                slot.Tinted.SetColor(BaseColor,Color.Lerp(original,red,Strength*.90f));r.SetPropertyBlock(slot.Tinted,slot.Index);slot.Applied=true;
            }
        }
        void EndContext(ScriptableRenderContext context,List<Camera> cameras){Restore();}
        public void Restore()
        {
            foreach(var slot in slots)if(slot.Applied)
            {if(slot.Renderer)slot.Renderer.SetPropertyBlock(slot.Before.isEmpty?null:slot.Before,slot.Index);slot.Applied=false;}
            applied=false;
        }
        public void Dispose()
        {Restore();RenderPipelineManager.endContextRendering-=EndContext;slots.Clear();}
    }
}
