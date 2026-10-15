using System;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace DodgeDislodge.M3 {
 public sealed class M3FloorContact:MonoBehaviour {
  public bool TouchingFloor {get;private set;}
  private void OnCollisionEnter(Collision c){if(c.collider.gameObject.name=="M3 private floor")TouchingFloor=true;}
  private void OnCollisionStay(Collision c){if(c.collider.gameObject.name=="M3 private floor")TouchingFloor=true;}
  private void OnCollisionExit(Collision c){if(c.collider.gameObject.name=="M3 private floor")TouchingFloor=false;}
 }
 // Private manually stepped PhysX world: only floor/walls and one jointed body.
 // Never enters the gameplay physics scene, so no layer matrix/Cloud/project settings mutation.
 public sealed class M3PhysicsRig:IDisposable {
  public readonly Rigidbody[] Parts=new Rigidbody[6];public readonly Scene Scene;
  private BoxCollider _floor;
  public void SetFloor(float width,float depth){_floor.size=new Vector3(Mathf.Max(.0001f,width*2),.2f,Mathf.Max(.0001f,depth*2));_floor.enabled=width>0&&depth>0;}
  private readonly PhysicsScene _physics;private readonly GameObject _root;private bool _dynamic;
  public ulong Generation {get;}
  public M3PhysicsRig(M3Body body,M3Parameters p,float width,float depth,Material material,bool authority) {
   Generation=body.Generation;Scene=SceneManager.CreateScene("M3 private body "+body.Slot+" "+Guid.NewGuid().ToString("N"),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
   _physics=Scene.GetPhysicsScene();_root=new GameObject("M3 generation "+Generation+" slot "+body.Slot);SceneManager.MoveGameObjectToScene(_root,Scene);
   Box("floor",new Vector3(0,-.1f,0),new Vector3(width*2,.2f,depth*2));
   Box("left wall",new Vector3(-width-.1f,1.5f,0),new Vector3(.2f,3,depth*2));
   Box("right wall",new Vector3(width+.1f,1.5f,0),new Vector3(.2f,3,depth*2));
   Box("near wall",new Vector3(0,1.5f,-depth-.1f),new Vector3(width*2,3,.2f));
   Box("far wall",new Vector3(0,1.5f,depth+.1f),new Vector3(width*2,3,.2f));
   for(int i=0;i<6;i++) {
    var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="M3 "+(i==0?"torso":i==1?"head":i==2?"left arm":i==3?"right arm":i==4?"left leg":"right leg");
    SceneManager.MoveGameObjectToScene(go,Scene);go.transform.SetParent(_root.transform);go.transform.localScale=M3Rules.Size(i);go.AddComponent<M3FloorContact>();
    var rb=go.AddComponent<Rigidbody>();Parts[i]=rb;rb.mass=i==0?4:i==1?1.2f:1;
    rb.linearDamping=.25f;rb.angularDamping=.8f;rb.maxAngularVelocity=p.MaximumAngularSpeed;rb.maxLinearVelocity=p.MaximumLinearSpeed;rb.maxDepenetrationVelocity=2;
    rb.solverIterations=12;rb.solverVelocityIterations=8;rb.collisionDetectionMode=CollisionDetectionMode.Discrete;
    if(material!=null)go.GetComponent<Renderer>().sharedMaterial=material;
   }
   Load(body); // set all joint anchors from the actual captured pose; preserved across handoff
   for(int i=1;i<6;i++){
    var joint=Parts[i].gameObject.AddComponent<ConfigurableJoint>();joint.connectedBody=Parts[0];joint.autoConfigureConnectedAnchor=false;
    Vector3 anchor=i==1?new Vector3(0,-.16f,0):new Vector3(0,.3f,0);
    // Transform includes mesh scaling; compensate to express the local physical anchor.
    joint.anchor=new Vector3(anchor.x/M3Rules.Size(i).x,anchor.y/M3Rules.Size(i).y,anchor.z/M3Rules.Size(i).z);
    Vector3 connected=M3Rules.Offset(i)+anchor-M3Rules.Offset(0);
    var torsoSize=M3Rules.Size(0);joint.connectedAnchor=new Vector3(connected.x/torsoSize.x,connected.y/torsoSize.y,connected.z/torsoSize.z);
    joint.xMotion=joint.yMotion=joint.zMotion=ConfigurableJointMotion.Locked;
    joint.angularXMotion=joint.angularYMotion=joint.angularZMotion=ConfigurableJointMotion.Limited;
    joint.lowAngularXLimit=new SoftJointLimit{limit=-40};joint.highAngularXLimit=new SoftJointLimit{limit=40};
    joint.angularYLimit=joint.angularZLimit=new SoftJointLimit{limit=45};
    joint.projectionMode=JointProjectionMode.PositionAndRotation;joint.projectionDistance=.05f;joint.projectionAngle=10;
    joint.enableCollision=false;joint.enablePreprocessing=false;
   }
   // Prevent neighbouring limbs causing an explosive self-collision chain.
   for(int i=0;i<6;i++)for(int j=i+1;j<6;j++)Physics.IgnoreCollision(Parts[i].GetComponent<Collider>(),Parts[j].GetComponent<Collider>());
   bool desired=authority && (body.Phase==M3Phase.Ragdoll||body.Phase==M3Phase.Falling||body.Phase==M3Phase.Eliminated);_dynamic=!desired;SetDynamic(desired,body);
  }
  void Box(string name,Vector3 at,Vector3 size) {
   var go=new GameObject("M3 private "+name);SceneManager.MoveGameObjectToScene(go,Scene);go.transform.SetParent(_root.transform);go.transform.position=at;
   var collider=go.AddComponent<BoxCollider>();collider.size=size;if(name=="floor")_floor=collider;
  }
  public void Load(M3Body b) {
   for(int i=0;i<6;i++){
    var bone=b.Bone(i);var part=Parts[i];
    part.position=bone.Position;part.rotation=Quaternion.Dot(bone.Rotation,bone.Rotation)>.5f?bone.Rotation:Quaternion.identity;
    if(!part.isKinematic){part.linearVelocity=bone.Velocity;part.angularVelocity=bone.AngularVelocity;}
    // Readers never Simulate their private physics scene. Publish the captured WORLD pose now;
    // Rigidbody.position alone waits for a simulation step and leaves all six meshes at origin.
    // These parts are siblings under an identity root; no child transform propagation is needed.
    part.PublishTransform();
   }
  }
  public bool VisualsMatch(M3Body b,float tolerance=.005f) {
   if(Generation!=b.Generation)return false;
   for(int i=0;i<6;i++){
    var part=Parts[i];var pose=b.Bone(i);var renderer=part.GetComponent<Renderer>();
    if(!renderer.enabled||!part.gameObject.activeInHierarchy
     ||Vector3.Distance(part.transform.position,pose.Position)>tolerance
     ||Quaternion.Angle(part.transform.rotation,pose.Rotation)>.1f
     ||Vector3.Distance(part.transform.lossyScale,M3Rules.Size(i))>tolerance)return false;
   }
   return true;
  }
  public void SetDynamic(bool dynamic,M3Body b) {
   if(_dynamic==dynamic){if(!dynamic)Load(b);return;}
   _dynamic=dynamic;for(int i=0;i<6;i++){Parts[i].isKinematic=!dynamic;Parts[i].useGravity=dynamic;}
   Load(b);if(dynamic)foreach(var rb in Parts)rb.WakeUp();
  }
  public void Step(ref M3Body b,M3Parameters p,float seconds) {
   _physics.Simulate(seconds);
   for(int i=0;i<6;i++){
    var rb=Parts[i];rb.linearVelocity=Vector3.ClampMagnitude(rb.linearVelocity,p.MaximumLinearSpeed);rb.angularVelocity=Vector3.ClampMagnitude(rb.angularVelocity,p.MaximumAngularSpeed);
    b.SetBone(i,new M3Bone{Position=rb.position,Rotation=rb.rotation,Velocity=rb.linearVelocity,AngularVelocity=rb.angularVelocity});
   }
  }
  public bool Landed {get {bool contact=false;foreach(var part in Parts)contact|=part.GetComponent<M3FloorContact>().TouchingFloor;return contact&&Mathf.Abs(Parts[0].linearVelocity.y)<.6f;}}
  public void GetUp(ref M3Body b,float fraction) {
   // A simple block get-up, root rises and rotates from a lying pose to standing.
   var rotation=Quaternion.Euler(0,0,Mathf.Lerp(80,0,fraction));
   M3Rules.Layout(ref b,b.SafeFeet,rotation,Vector3.zero,Vector3.zero);
   // Keep every block above the actual floor throughout the presentation.
   float min=float.PositiveInfinity;
   for(int i=0;i<6;i++){var bone=b.Bone(i);Vector3 size=M3Rules.Size(i)*.5f;Vector3 up=Quaternion.Inverse(bone.Rotation)*Vector3.up;float extent=Mathf.Abs(up.x)*size.x+Mathf.Abs(up.y)*size.y+Mathf.Abs(up.z)*size.z;min=Mathf.Min(min,bone.Position.y-extent);}
   if(min<0)for(int i=0;i<6;i++){var bone=b.Bone(i);bone.Position.y-=min;b.SetBone(i,bone);}
   Load(b);
  }
  public void Dispose() {
   // Disable each renderer immediately too: disposal may precede deferred scene unload/destruction.
   foreach(var part in Parts)if(part!=null)part.GetComponent<Renderer>().enabled=false;
   if(_root!=null){_root.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(_root);else UnityEngine.Object.DestroyImmediate(_root);}
   if(Scene.IsValid()&&Scene.isLoaded){
#if UNITY_EDITOR
    if(!Application.isPlaying)UnityEditor.SceneManagement.EditorSceneManager.CloseScene(Scene,true);else
#endif
    SceneManager.UnloadSceneAsync(Scene);
   }
  }
 }
}
