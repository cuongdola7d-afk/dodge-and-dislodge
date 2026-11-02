using System;
using System.Collections.Generic;
using System.Linq;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DodgeDislodge.Editor
{
    public static class CrowdTools
    {
        const string Root="Assets/Art/Arena/SchoolGym/Revision_v003";
        const string Output=Root+"/Crowd_v001";
        sealed class Source
        {
            public Mesh Mesh; public Material Material;public Vector3[] Vertices,Normals;
            public Vector2[] UV;public Vector4[] Tangents;public int[] Triangles;public bool[] Removed;
        }
        static readonly List<Vector3> positions=new List<Vector3>(), normals=new List<Vector3>();
        static readonly List<Vector2> uvs=new List<Vector2>();
        static readonly List<Material> materials=new List<Material>();
        static readonly List<List<int>> indices=new List<List<int>>();
        static readonly List<M1CrowdProfile.Part> parts=new List<M1CrowdProfile.Part>();
        static readonly List<M1CrowdProfile.Seat> seats=new List<M1CrowdProfile.Seat>();
        static Dictionary<string,Source> sources;
        static Mesh sphere,cube;
        [MenuItem("Dodge & Dislodge/Arena/Prepare seated crowd animation")]
        public static void Prepare()
        {
            EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
            var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();
            if(Mathf.Abs(layout.Profile.Depth*.5f-14.55f)>.001f)throw new Exception("Crowd extraction targets approved gym v003");
            positions.Clear();normals.Clear();uvs.Clear();materials.Clear();indices.Clear();parts.Clear();seats.Clear();
            sources=new Dictionary<string,Source>();
            foreach(var f in layout.Gym.GetComponentsInChildren<MeshFilter>())
            {
                if(!f.sharedMesh.name.StartsWith("GymBatch_"))continue;
                var m=f.sharedMesh;var mat=f.GetComponent<Renderer>().sharedMaterial;
                sources.Add(mat.name,new Source{Mesh=m,Material=mat,Vertices=m.vertices,Normals=m.normals,UV=m.uv,Tangents=m.tangents,Triangles=m.triangles,Removed=new bool[m.vertexCount]});
            }
            if(sources.Count!=16)throw new Exception("Unexpected saved gym batches: "+sources.Count);
            sphere=(Mesh)typeof(GymArenaPolishTools).GetMethod("CrowdSphere",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null);
            var primitive=GameObject.CreatePrimitive(PrimitiveType.Cube);cube=primitive.GetComponent<MeshFilter>().sharedMesh;UnityEngine.Object.DestroyImmediate(primitive);
            string[] shirts={"School_Banner_Blue","School_Banner_Orange","Ivory_Sills","Blue_Seats","School_Navy_Padding"};
            for(int row=0;row<4;row++)for(int col=-14;col<=14;col++)
            {
                if(Mathf.Abs(col)<2||(col+row*3+35)%13==0)continue;
                float x=col*1.08f+.10f*Mathf.Sin(col*3+row),z=14.55f+1.02f+row*.95f,h=2.17f+row*.55f;
                float size=1+Mathf.Sin(col*13+row*7)*.065f;
                var seat=new M1CrowdProfile.Seat{Origin=new Vector3(x,h,z),Head=new Vector3(x+.04f*Mathf.Sin(col),h+1.32f*size,z-.02f),Size=size,Seed=97*(col+20)+row*719};
                int person=seats.Count;seats.Add(seat);
                var shirt=shirts[(Mathf.Abs(col/3)+row)%shirts.Length];string flesh=(col+row+30)%2==0?"Crowd_Peach":"Crowd_Tan";
                Take(sphere,new Vector3(x,h+.65f*size,z),new Vector3(.62f,.85f*size,.40f),Quaternion.identity,shirt,person,0,0);
                Take(sphere,seat.Head,Vector3.one*.56f*size,Quaternion.identity,flesh,person,1,0);
                Take(sphere,new Vector3(x+.04f*Mathf.Sin(col),h+1.48f*size,z+.045f),new Vector3(.55f,.30f,.52f)*size,Quaternion.identity,"Crowd_Chocolate_Hair",person,1,0);
                foreach(int side in new[]{-1,1})
                {
                    var oldA=new Vector3(x+side*.28f,h+.88f,z);var oldB=new Vector3(x+side*.32f,h+.46f,z-.17f);
                    Take(cube,(oldA+oldB)*.5f,new Vector3(.14f,(oldB-oldA).magnitude,.14f),Quaternion.FromToRotation(Vector3.up,oldB-oldA),shirt,person,-1,side);
                    M1Crowd.RestArm(seat,side,out var shoulder,out var elbow,out var hand);
                    Beam(shoulder,elbow,shirt,person,2,side);Beam(elbow,hand,shirt,person,3,side);
                    Take(sphere,hand,Vector3.one*.18f,Quaternion.identity,flesh,person,4,side);
                    Take(cube,new Vector3(x+side*.17f,h+.22f,z-.17f),new Vector3(.22f,.23f,.50f),Quaternion.identity,"School_Navy_Padding",person,5,side);
                    Take(cube,new Vector3(x+side*.17f,h-.06f,z-.38f),new Vector3(.16f,.48f,.18f),Quaternion.identity,"School_Navy_Padding",person,5,side);
                }
            }
            System.IO.Directory.CreateDirectory(Output);AssetDatabase.Refresh();
            var replacements=new List<M1CrowdProfile.Replacement>();
            foreach(var source in sources.Values)
            {
                if(!source.Removed.Any(x=>x))continue;
                var remap=new int[source.Vertices.Length];var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var tan=new List<Vector4>();
                for(int i=0;i<remap.Length;i++)
                {
                    remap[i]=-1;if(source.Removed[i])continue;remap[i]=v.Count;v.Add(source.Vertices[i]);n.Add(source.Normals[i]);
                    if(source.UV.Length==remap.Length)uv.Add(source.UV[i]);if(source.Tangents.Length==remap.Length)tan.Add(source.Tangents[i]);
                }
                var triangles=new List<int>();for(int i=0;i<source.Triangles.Length;i+=3)
                {
                    int a=remap[source.Triangles[i]],b=remap[source.Triangles[i+1]],c=remap[source.Triangles[i+2]];
                    if(a<0||b<0||c<0){if(a>=0||b>=0||c>=0)throw new Exception("Partial primitive removal");continue;}
                    triangles.Add(a);triangles.Add(b);triangles.Add(c);
                }
                var mesh=new Mesh{name=source.Material.name+" architecture (crowd separated)",indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTangents(tan);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
                replacements.Add(new M1CrowdProfile.Replacement{Original=source.Mesh,Architecture=Save(mesh,source.Material.name+"_Architecture")});
            }
            var crowd=new Mesh{name="Shared seated spectators",indexFormat=IndexFormat.UInt32};crowd.SetVertices(positions);crowd.SetNormals(normals);crowd.SetUVs(0,uvs);crowd.subMeshCount=indices.Count;
            for(int i=0;i<indices.Count;i++)crowd.SetTriangles(indices[i],i);
            crowd.RecalculateBounds();var bounds=crowd.bounds;bounds.Expand(new Vector3(.8f,1.2f,1.0f));crowd.bounds=bounds;
            const string profilePath="Assets/Resources/GymCrowdProfile.asset";
            var profile=AssetDatabase.LoadAssetAtPath<M1CrowdProfile>(profilePath);if(!profile){profile=ScriptableObject.CreateInstance<M1CrowdProfile>();AssetDatabase.CreateAsset(profile,profilePath);}
            profile.Crowd=Save(crowd,"SeatedCrowd");profile.Materials=materials.ToArray();profile.Replacements=replacements.ToArray();profile.Seats=seats.ToArray();profile.Parts=parts.ToArray();EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
            Debug.Log($"CROWD_PREPARED people={seats.Count} parts={parts.Count} vertices={crowd.vertexCount} triangles={indices.Sum(x=>x.Count)/3} materials={materials.Count} originalGymTriangles={layout.Gym.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3)} originals preserved; scene NOT saved");
            UnityEngine.Object.DestroyImmediate(sphere);
        }
        static Mesh Save(Mesh mesh,string name)
        {
            string path=Output+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old){EditorUtility.CopySerialized(mesh,old);EditorUtility.SetDirty(old);return old;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static void Take(Mesh primitive,Vector3 center,Vector3 scale,Quaternion rotation,string material,int person,int kind,int side)
        {
            var source=sources[material];var expected=primitive.vertices;var matrix=Matrix4x4.TRS(center,rotation,scale);
            for(int i=0;i<expected.Length;i++)expected[i]=matrix.MultiplyPoint3x4(expected[i]);int found=-1;
            for(int start=0;start<=source.Vertices.Length-expected.Length;start++)
            {
                if(source.Removed[start]||(source.Vertices[start]-expected[0]).sqrMagnitude>1e-8f)continue;
                bool same=true;for(int j=1;j<expected.Length;j++)if((source.Vertices[start+j]-expected[j]).sqrMagnitude>1e-8f){same=false;break;}
                if(same){found=start;break;}
            }
            if(found<0)throw new Exception("Cannot match approved primitive "+material+" person="+person+" kind="+kind+" center="+center);
            for(int j=0;j<expected.Length;j++){if(source.Removed[found+j])throw new Exception("Duplicate primitive");source.Removed[found+j]=true;}
            if(kind<0)return;
            int first=positions.Count;
            for(int j=0;j<expected.Length;j++){positions.Add(source.Vertices[found+j]);normals.Add(source.Normals[found+j]);uvs.Add(source.UV.Length==source.Vertices.Length?source.UV[found+j]:Vector2.zero);}
            AddPart(primitive.triangles,source.Material,first,expected.Length,person,kind,side,center,Vector3.up);
        }
        static void Beam(Vector3 a,Vector3 b,string material,int person,int kind,int side)
        {
            int first=positions.Count;var rotation=Quaternion.FromToRotation(Vector3.up,b-a);var matrix=Matrix4x4.TRS((a+b)*.5f,rotation,new Vector3(.14f,(b-a).magnitude,.14f));
            var v=cube.vertices;var n=cube.normals;var uv=cube.uv;
            for(int i=0;i<v.Length;i++){positions.Add(matrix.MultiplyPoint3x4(v[i]));normals.Add(rotation*n[i]);uvs.Add(uv[i]);}
            AddPart(cube.triangles,sources[material].Material,first,v.Length,person,kind,side,(a+b)*.5f,b-a);
        }
        static void AddPart(int[] triangles,Material mat,int start,int count,int person,int kind,int side,Vector3 pivot,Vector3 direction)
        {
            int slot=materials.IndexOf(mat);if(slot<0){slot=materials.Count;materials.Add(mat);indices.Add(new List<int>());}
            foreach(int t in triangles)indices[slot].Add(start+t);
            parts.Add(new M1CrowdProfile.Part{Start=start,Count=count,Person=person,Kind=kind,Side=side,Pivot=pivot,Direction=direction});
        }
    }
}
