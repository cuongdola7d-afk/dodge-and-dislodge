using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
namespace DodgeDislodge.M1
{
    // Optional presentation adapter. Attach to an unscaled child at the feet, never BodyVisual.
    // It consumes the owner snapshot; it does not advance gameplay or decide collisions.
    [DefaultExecutionOrder(100)]
    public sealed class M1CrouchVisual : MonoBehaviour
    {
        public M1Movement Movement;
        public Animator Character;
        public AnimationClip CrouchPoseSpace;
        public bool ShowCapsuleComparison;
        [Header("Model-specific cloth correction, metres (not gameplay timing)")]
        public float HipDrop=.57f, ClothTuckStartsAtDrop=.45f, ClothTuckFullAtDrop=.57f;
        PlayableGraph graph;
        AnimationClipPlayable sample;
        Renderer capsuleRenderer;
        public void Sample(float progress)
        {
            if(!Character||!CrouchPoseSpace)return;
            if(!graph.IsValid()) {
                Character.runtimeAnimatorController=null;Character.applyRootMotion=false;
                Character.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                graph=PlayableGraph.Create("M1 crouch snapshot presentation");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                sample=AnimationClipPlayable.Create(graph,CrouchPoseSpace);sample.SetApplyFootIK(false);sample.SetApplyPlayableIK(false);sample.SetSpeed(0);
                AnimationPlayableOutput.Create(graph,"Crouch",Character).SetSourcePlayable(sample);graph.Play();
                // Hair options start inactive. Configure them too, before the viewer enables one;
                // manual graph sampling can otherwise render stale skinning matrices while BakeMesh is correct.
                foreach(var r in Character.GetComponentsInChildren<SkinnedMeshRenderer>(true)){r.updateWhenOffscreen=true;r.forceMatrixRecalculationPerRender=true;}
            }
            sample.SetTime(Mathf.Clamp01(progress)*CrouchPoseSpace.length);graph.Evaluate(0);
            // Cloth-only corrective; no body/root/bone scaling. Shared by every hair variant.
            float p=Mathf.Clamp01(progress);float drop=HipDrop*p*p*(3-2*p);
            float tuck=Mathf.InverseLerp(ClothTuckStartsAtDrop,ClothTuckFullAtDrop,drop)*100;
            foreach(var r in Character.GetComponentsInChildren<SkinnedMeshRenderer>()) {
                int index=r.sharedMesh.GetBlendShapeIndex("CrouchClothTuck");if(index>=0)r.SetBlendShapeWeight(index,tuck);
            }
        }
        void LateUpdate()
        {
            if(!Movement||!Character||!Movement.Snapshot.Enabled)return;
            var s=Movement.Snapshot;
            bool visible=!Movement.BodyVisual||Movement.BodyVisual.gameObject.activeInHierarchy;
            Character.gameObject.SetActive(visible);
            if(!visible)return;
            Character.transform.SetPositionAndRotation(Movement.PresentationFeet,Quaternion.LookRotation(s.Aim));
            Character.transform.localScale=Vector3.one;
            if(Movement.BodyVisual) {
                capsuleRenderer??=Movement.BodyVisual.GetComponent<Renderer>();
                if(capsuleRenderer)capsuleRenderer.enabled=ShowCapsuleComparison;
            }
            Sample(s.Crouch.Progress);
        }
        void OnDisable(){if(graph.IsValid())graph.Destroy();if(capsuleRenderer)capsuleRenderer.enabled=true;}
    }
}
