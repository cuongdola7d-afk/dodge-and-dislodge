using UnityEngine;
namespace DodgeDislodge.M6b
{
    // After movement (50), character (250), and camera; keeps HUD input Update ordering intact.
    [DefaultExecutionOrder(1200)]
    public sealed class M6bHudFollower : MonoBehaviour
    {
        public M6bMatchUi Ui;
        void LateUpdate() { if (Ui && Ui.isActiveAndEnabled) { Ui.RenderStamina(); Ui.RenderCharge(); } }
    }
}
