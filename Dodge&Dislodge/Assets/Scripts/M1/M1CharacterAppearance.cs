using DodgeDislodge.M0a;
using DodgeDislodge.M3;
using UnityEngine;
namespace DodgeDislodge.M1 {
 public sealed partial class M1CharacterVisual {
  Animator maleAppearance,femaleAppearance;
  public byte PresentedCharacter {get;private set;}
  public M3ModelSettings RagdollAppearance => Resources.Load<M3ModelSettings>(PresentedCharacter==1?"FemaleRagdollVisualSettings":"MaleRagdollVisualSettings");
  void SyncAppearance(){
   var identity=GetComponent<M0aCapsule>();byte wanted=identity&&identity.IsSpawned?identity.CharacterChoice:(byte)0;
   if(wanted==PresentedCharacter)return;
   maleAppearance=maleAppearance?maleAppearance:Character;
   if(wanted==1&&!femaleAppearance){
    var prefab=Resources.Load<GameObject>("FemaleCharacterVisual");if(!prefab)return;
    var obj=Instantiate(prefab,Character.transform.parent);obj.SetActive(false);
    foreach(var t in obj.GetComponentsInChildren<Transform>(true))t.gameObject.layer=gameObject.layer;
    femaleAppearance=obj.GetComponent<Animator>();
   }
   // Tear down the existing graph before rebinding handles and skin caches.
   OnDisable();Character=wanted==1?femaleAppearance:maleAppearance;PresentedCharacter=wanted;
   HairIndex=0;ConfigureSkins();cycle=walkTime=walkWeight=jumpWeight=dashWeight=jumpPosePhase=0;
   jumpWasActive=jumpWasAirborne=false;Character.transform.localScale=Vector3.one;
  }
 }
}
