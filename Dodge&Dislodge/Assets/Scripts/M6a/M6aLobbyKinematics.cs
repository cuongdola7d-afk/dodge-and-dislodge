using UnityEngine;
namespace DodgeDislodge.M6a
{
    // Shared by the lobby clip baker and its single runtime graph's foot pinning step.
    // Rotation-only two-bone solve: never changes segment length or scale.
    public static class M6aLobbyKinematics
    {
        public static void Solve(Transform upper,Transform lower,Transform end,Vector3 target,Vector3 pole)
        {
            var a=upper.position;float first=Vector3.Distance(a,lower.position),second=Vector3.Distance(lower.position,end.position);
            var delta=target-a;float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(first-second)+.00001f,first+second-.00001f);
            var direction=delta.normalized;var bend=Vector3.ProjectOnPlane(pole-a,direction).normalized;
            if(bend.sqrMagnitude<.001f)bend=Vector3.ProjectOnPlane(Vector3.forward,direction).normalized;
            float along=(first*first+distance*distance-second*second)/(2*distance);
            var knee=a+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,first*first-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-a,knee-a)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(end.position-lower.position,target-lower.position)*lower.rotation;
        }
    }
}
