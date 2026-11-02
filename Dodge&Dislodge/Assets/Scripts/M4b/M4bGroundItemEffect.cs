using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace DodgeDislodge.M4b
{
    // View-only marker and model transform. The parent remains at the snapshot's pickup position.
    public sealed class M4bGroundItemEffect : MonoBehaviour
    {
        public const float SpawnSeconds = .5f, PickupSeconds = .18f;
        public const float BobAmplitude = .03f, BobPeriod = 1.8f, TurnPeriod = 3.5f;
        const float Lift = .052f;
        static readonly int Fade = Shader.PropertyToID("_Fade");
        static Mesh ringMesh, sparkMesh;
        static Material markerMaterial;
        Transform model, ring, spark;
        MeshRenderer ringRenderer, sparkRenderer;
        MaterialPropertyBlock properties;
        float diameter, phase, retiringScale;
        double spawnedAt, pickedAt;
        bool intro, retiring;
        public M4bKind Kind { get; private set; }
        public bool Retiring => retiring;
        public float RingDiameter => diameter;
        public Transform Model => model;

        static void EnsureShared()
        {
            if (!markerMaterial)
            {
                var shader = Resources.Load<Shader>("ItemPickupMarker");
                if (!shader) throw new InvalidOperationException("Missing Resources/ItemPickupMarker shader");
                markerMaterial = new Material(shader) { name = "Shared ground item marker", hideFlags = HideFlags.DontSave };
            }
            if (!ringMesh)
            {
                const int segments = 64;
                var vertices = new Vector3[(segments + 1) * 4];
                var colors = new Color[vertices.Length];
                var indices = new int[segments * 12];
                // Duplicate the shared edge so the thin navy border stays solid instead of
                // interpolating into ivory and disappearing at gameplay distance.
                float[] radii = { .5f, .45f, .45f, .32f };
                Color navy=new Color(.035f,.075f,.15f,.98f), ivory=new Color(1,.96f,.84f,.98f);
                Color[] palette = { navy, navy, ivory, ivory };
                for (int i = 0; i <= segments; i++)
                {
                    float angle = i * 2 * Mathf.PI / segments;
                    for (int j = 0; j < 4; j++)
                    {
                        vertices[i * 4 + j] = new Vector3(Mathf.Cos(angle)*radii[j], 0, Mathf.Sin(angle)*radii[j]);
                        colors[i * 4 + j] = palette[j];
                    }
                    if (i == segments) continue;
                    for (int j = 0; j < 2; j++)
                    {
                        int edge=j*2,a=i*4+edge,b=(i+1)*4+edge,q=i*12+j*6;
                        indices[q]=a;indices[q+1]=b;indices[q+2]=a+1;
                        indices[q+3]=a+1;indices[q+4]=b;indices[q+5]=b+1;
                    }
                }
                ringMesh = new Mesh { name = "Shared ivory/navy pickup ring", hideFlags=HideFlags.DontSave };
                ringMesh.vertices=vertices;ringMesh.colors=colors;ringMesh.triangles=indices;ringMesh.RecalculateBounds();
            }
            if (!sparkMesh)
            {
                const int count=5;
                var vertices=new Vector3[count*4];var colors=new Color[vertices.Length];var indices=new int[count*6];
                for(int i=0;i<count;i++)
                {
                    float a=i*2*Mathf.PI/count+.18f;var center=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.36f;
                    float size=.055f+(i%2)*.018f;int n=i*4,k=i*6;
                    vertices[n]=center+Vector3.forward*size;vertices[n+1]=center+Vector3.right*size;
                    vertices[n+2]=center-Vector3.forward*size;vertices[n+3]=center-Vector3.right*size;
                    for(int j=0;j<4;j++)colors[n+j]=new Color(1,.93f,.65f,.95f);
                    indices[k]=n;indices[k+1]=n+1;indices[k+2]=n+2;indices[k+3]=n;indices[k+4]=n+2;indices[k+5]=n+3;
                }
                sparkMesh=new Mesh { name="Shared five pickup sparks",hideFlags=HideFlags.DontSave };
                sparkMesh.vertices=vertices;sparkMesh.colors=colors;sparkMesh.triangles=indices;sparkMesh.RecalculateBounds();
            }
        }

        public void Initialize(M4bKind kind, Transform visual)
        {
            EnsureShared();Kind=kind;model=visual;
            var filter=visual.GetComponentInChildren<MeshFilter>();
            if (!filter || !filter.sharedMesh) throw new InvalidOperationException("Pickup model has no mesh bounds");
            var b=filter.sharedMesh.bounds;
            float radius=new Vector2(b.center.x,b.center.z).magnitude+new Vector2(b.extents.x,b.extents.z).magnitude;
            diameter=Mathf.Max(.5f,3f*radius); // 1.5 times the largest width across a full rotation.
            properties=new MaterialPropertyBlock();
            ring=Create("Stationary pickup ring",ringMesh,out ringRenderer,.022f);
            spark=Create("Five temporary pickup sparks",sparkMesh,out sparkRenderer,.026f);
        }

        Transform Create(string label, Mesh m, out MeshRenderer renderer, float height)
        {
            var child=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));child.layer=2;
            child.transform.SetParent(transform,false);child.transform.localPosition=Vector3.up*height;
            child.GetComponent<MeshFilter>().sharedMesh=m;renderer=child.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=markerMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            return child.transform;
        }

        public void Begin(M4bDrop drop, double game, bool firstSnapshot)
        {
            gameObject.SetActive(true); transform.position=drop.Position;
            // Both natural spawns and re-drops carry their current floor lifetime in DropRemaining.
            spawnedAt=drop.ExpiresAt-drop.Item.DropRemaining;
            intro=!firstSnapshot && spawnedAt<=game+.05 && game-spawnedAt<SpawnSeconds;
            phase=(drop.Item.Id%17)*.371f;retiring=false;pickedAt=0;
            model.gameObject.SetActive(true);Draw(game);
        }

        static float Smooth(float p) { p=Mathf.Clamp01(p);return p*p*(3-2*p); }
        static float Pop(float p)
        {
            p=Mathf.Clamp01(p);const float c=1.35f;
            return 1+(c+1)*Mathf.Pow(p-1,3)+c*Mathf.Pow(p-1,2);
        }
        void Alpha(MeshRenderer renderer,float alpha)
        {
            properties.Clear();properties.SetFloat(Fade,Mathf.Clamp01(alpha));renderer.SetPropertyBlock(properties);
        }
        public void Picked(double game)
        {
            if(retiring)return;
            retiring=true;pickedAt=game;retiringScale=ring.localScale.x;
            model.gameObject.SetActive(false);Draw(game);
        }
        // Returns false only after confirmed pickup's visual tail has finished.
        public bool Draw(double game)
        {
            float p=Mathf.Clamp01((float)((game-spawnedAt)/SpawnSeconds));
            if(retiring)
            {
                float t=Mathf.Clamp01((float)((game-pickedAt)/PickupSeconds));
                ring.localScale=Vector3.one*(retiringScale*(1-Smooth(t)));
                Alpha(ringRenderer,1-Smooth(t));
                spark.gameObject.SetActive(t<1);
                spark.localScale=Vector3.one*(diameter*(.14f+.55f*Smooth(t)));
                Alpha(sparkRenderer,(1-Smooth(t))*.9f);
                return t<1;
            }
            float seconds=(float)game;
            float bob=BobAmplitude*Mathf.Sin(seconds*(2*Mathf.PI/BobPeriod)+phase);
            float spawn=intro?Pop(p):1;
            float bounce=0;
            if(intro&&p<.66f)bounce=.16f*Mathf.Pow(Mathf.Sin(Mathf.PI*p/.66f),2);
            else if(intro&&p<1)bounce=.035f*Mathf.Pow(Mathf.Sin(Mathf.PI*(p-.66f)/.34f),2);
            model.localPosition=Vector3.up*(Lift+bob+bounce);
            model.localRotation=Quaternion.Euler(0,seconds*360f/TurnPeriod+phase*Mathf.Rad2Deg,0);
            model.localScale=Vector3.one*spawn;
            ring.localScale=Vector3.one*(diameter*spawn);
            Alpha(ringRenderer,1);
            bool show=intro&&p<.8f;
            spark.gameObject.SetActive(show);
            if(show){spark.localScale=Vector3.one*(diameter*(.38f+.42f*Smooth(p/.8f)));Alpha(sparkRenderer,1-Smooth(p/.8f));}
            return true;
        }
    }
}
