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
  public readonly Rigidbody[] Parts=new Rigidbody[M3RigDefinition.Count];public readonly Scene Scene;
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
   var contact=Resources.Load<PhysicsMaterial>("MaleRagdollContact_v002");
   for(int i=0;i<M3RigDefinition.Count;i++) {
    var go=new GameObject("M3 "+M3RigDefinition.Names[i]);SceneManager.MoveGameObjectToScene(go,Scene);go.transform.SetParent(_root.transform);go.transform.SetPositionAndRotation(M3Rules.Offset(i),M3RigDefinition.RestRotation(i));go.AddComponent<M3FloorContact>();
    Collider collider;
    if(i==1){var sphere=go.AddComponent<SphereCollider>();sphere.radius=.28f;collider=sphere;}
    else{var capsule=go.AddComponent<CapsuleCollider>();capsule.direction=1;capsule.radius=i==0?.48f:i<4?.0425f:.0475f;capsule.height=i==0?1.24f:M3RigDefinition.Length(i);collider=capsule;}
    collider.sharedMaterial=contact;
    // The renderer is a child: physics transform and joint anchors always use unit scale.
    var debug=GameObject.CreatePrimitive(i==1?PrimitiveType.Sphere:PrimitiveType.Capsule);debug.name="Debug shape";UnityEngine.Object.DestroyImmediate(debug.GetComponent<Collider>());debug.transform.SetParent(go.transform,false);debug.transform.localScale=i==1?M3Rules.Size(i):new Vector3(M3Rules.Size(i).x,M3Rules.Size(i).y*.5f,M3Rules.Size(i).z);
    if(material!=null)debug.GetComponentInChildren<Renderer>().sharedMaterial=material;
    if(i==6||i==7){var hand=go.AddComponent<SphereCollider>();hand.center=Quaternion.Inverse(M3RigDefinition.RestRotation(i))*(M3RigDefinition.End(i)-M3Rules.Offset(i));hand.radius=.085f;hand.sharedMaterial=contact;}
    if(i>=8){var foot=new GameObject("Foot contact");foot.transform.SetParent(go.transform,false);foot.transform.localPosition=Quaternion.Inverse(M3RigDefinition.RestRotation(i))*(M3RigDefinition.End(i)+new Vector3(0,.005f,.065f)-M3Rules.Offset(i));foot.transform.localRotation=Quaternion.Inverse(M3RigDefinition.RestRotation(i));var box=foot.AddComponent<BoxCollider>();box.size=new Vector3(.15f,.075f,.24f);box.sharedMaterial=contact;}
    var rb=go.AddComponent<Rigidbody>();Parts[i]=rb;rb.isKinematic=true;rb.mass=M3RigDefinition.Mass(i);
    rb.linearDamping=.12f;rb.angularDamping=i<2?.45f:.12f;rb.sleepThreshold=.02f;rb.maxAngularVelocity=p.MaximumAngularSpeed;rb.maxLinearVelocity=p.MaximumLinearSpeed;rb.maxDepenetrationVelocity=2;
    rb.solverIterations=16;rb.solverVelocityIterations=8;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
   }
   // Establish joint reference frames in neutral BEFORE loading a received pose. Handoff must
   // not redefine an already bent elbow/knee as the zero angle of its new joint limits.
   for(int i=1;i<M3RigDefinition.Count;i++){
    int parent=M3RigDefinition.Parent(i);var joint=Parts[i].gameObject.AddComponent<ConfigurableJoint>();joint.connectedBody=Parts[parent];joint.autoConfigureConnectedAnchor=false;
    var anchor=M3RigDefinition.Anchor(i);joint.anchor=Quaternion.Inverse(M3RigDefinition.RestRotation(i))*(anchor-M3Rules.Offset(i));joint.connectedAnchor=Quaternion.Inverse(M3RigDefinition.RestRotation(parent))*(anchor-M3Rules.Offset(parent));
    // Joint relative twist uses the opposite sign from the model bend axis (measured in PhysX).
    joint.axis=Quaternion.Inverse(M3RigDefinition.RestRotation(i))*Vector3.left;joint.secondaryAxis=Quaternion.Inverse(M3RigDefinition.RestRotation(i))*Vector3.up;
    joint.xMotion=joint.yMotion=joint.zMotion=ConfigurableJointMotion.Locked;
    joint.angularXMotion=joint.angularYMotion=joint.angularZMotion=ConfigurableJointMotion.Limited;
    float low=i==1?-6:i<4?-95:i<6?-100:i<8?-135:-5;
    float high=i==1?6:i<4?80:i<6?35:i<8?5:135;
    joint.lowAngularXLimit=new SoftJointLimit{limit=low};joint.highAngularXLimit=new SoftJointLimit{limit=high};
    joint.angularYLimit=new SoftJointLimit{limit=i==1?6:i<4?65:i<6?35:8};joint.angularZLimit=new SoftJointLimit{limit=i==1?6:i<4?65:i<6?50:8};
    joint.projectionMode=JointProjectionMode.PositionAndRotation;joint.projectionDistance=.015f;joint.projectionAngle=8;joint.enableCollision=i==2||i==3;joint.enablePreprocessing=false;
    // Adjacent shapes intentionally overlap at sockets. Non-adjacent limbs/body still collide.
    if(!joint.enableCollision)foreach(var ca in Parts[i].GetComponentsInChildren<Collider>())foreach(var cb in Parts[parent].GetComponentsInChildren<Collider>())Physics.IgnoreCollision(ca,cb);
   }
   bool desired=authority&&(body.Phase==M3Phase.Ragdoll||body.Phase==M3Phase.Falling||body.Phase==M3Phase.Eliminated);_dynamic=!desired;SetDynamic(desired,body);
  }
  void Box(string name,Vector3 at,Vector3 size) {
   var go=new GameObject("M3 private "+name);SceneManager.MoveGameObjectToScene(go,Scene);go.transform.SetParent(_root.transform);go.transform.position=at;
   var collider=go.AddComponent<BoxCollider>();collider.size=size;if(name=="floor")_floor=collider;
  }
  public void Load(M3Body b) {
   for(int i=0;i<M3RigDefinition.Count;i++){
    var bone=b.Bone(i);var part=Parts[i];
    part.position=bone.Position;part.rotation=Quaternion.Dot(bone.Rotation,bone.Rotation)>.5f?bone.Rotation:Quaternion.identity;
    if(!part.isKinematic){part.linearVelocity=bone.Velocity;part.angularVelocity=bone.AngularVelocity;}
    // Readers never Simulate their private physics scene. Publish the captured WORLD pose now;
    // Rigidbody.position alone waits for a simulation step and leaves all six meshes at origin.
    // These parts are siblings under an identity root; no child transform propagation is needed.
    part.PublishTransform();
   }
  }
  public bool PoseMatches(M3Body b,float tolerance=.005f) {
   if(Generation!=b.Generation)return false;
   for(int i=0;i<M3RigDefinition.Count;i++){
    var part=Parts[i];var pose=b.Bone(i);var renderer=part.GetComponentInChildren<Renderer>();
    if(!part.gameObject.activeInHierarchy
     ||Vector3.Distance(part.transform.position,pose.Position)>tolerance
     ||Quaternion.Angle(part.transform.rotation,pose.Rotation)>.1f
     ||Vector3.Distance(part.transform.lossyScale,Vector3.one)>tolerance)return false;
   }
   return true;
  }
  public bool VisualsMatch(M3Body b,float tolerance=.005f){if(!PoseMatches(b,tolerance))return false;foreach(var part in Parts)if(!part.GetComponentInChildren<Renderer>().enabled)return false;return true;}
  // Visibility is independent from colliders/joints and from restore pose validation.
  public void SetVisible(bool visible){foreach(var part in Parts)if(part)part.GetComponentInChildren<Renderer>().enabled=visible;}
  public void SetDynamic(bool dynamic,M3Body b) {
   if(_dynamic==dynamic){if(!dynamic)Load(b);return;}
   _dynamic=dynamic;for(int i=0;i<M3RigDefinition.Count;i++){Parts[i].isKinematic=!dynamic;Parts[i].useGravity=dynamic;}
   Load(b);if(dynamic)foreach(var rb in Parts)rb.WakeUp();
  }
  public void Step(ref M3Body b,M3Parameters p,float seconds) {
   _physics.Simulate(seconds);
   for(int i=0;i<M3RigDefinition.Count;i++){
    var rb=Parts[i];if(rb.linearVelocity.sqrMagnitude>p.MaximumLinearSpeed*p.MaximumLinearSpeed)rb.linearVelocity=Vector3.ClampMagnitude(rb.linearVelocity,p.MaximumLinearSpeed);if(rb.angularVelocity.sqrMagnitude>p.MaximumAngularSpeed*p.MaximumAngularSpeed)rb.angularVelocity=Vector3.ClampMagnitude(rb.angularVelocity,p.MaximumAngularSpeed);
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
   for(int i=0;i<M3RigDefinition.Count;i++){var bone=b.Bone(i);Vector3 size=M3Rules.Size(i)*.5f;Vector3 up=Quaternion.Inverse(bone.Rotation)*Vector3.up;float extent=Mathf.Abs(up.x)*size.x+Mathf.Abs(up.y)*size.y+Mathf.Abs(up.z)*size.z;min=Mathf.Min(min,bone.Position.y-extent);}
   if(min<0)for(int i=0;i<M3RigDefinition.Count;i++){var bone=b.Bone(i);bone.Position.y-=min;b.SetBone(i,bone);}
   Load(b);
  }
  public void Dispose() {
   // Disable each renderer immediately too: disposal may precede deferred scene unload/destruction.
   foreach(var part in Parts)if(part!=null)part.GetComponentInChildren<Renderer>().enabled=false;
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
