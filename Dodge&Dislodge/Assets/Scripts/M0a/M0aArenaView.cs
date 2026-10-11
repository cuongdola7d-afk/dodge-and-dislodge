using UnityEngine;

namespace DodgeDislodge.M0a
{
    [RequireComponent(typeof(Camera))]
    public sealed class M0aArenaView : MonoBehaviour
    {
        private Camera _camera;
        private void Awake() => _camera = GetComponent<Camera>();
        private void LateUpdate()
        {
            var panelFraction = DodgeDislodge.M0d.M0dArena.Instance != null ? 0 : Mathf.Min(0.48f, 354f / Mathf.Max(1, Screen.width));
            _camera.rect = new Rect(panelFraction, 0, 1 - panelFraction, 1);
            var aspect = Mathf.Max(0.1f, (Screen.width * (1 - panelFraction)) / Mathf.Max(1, Screen.height));
            _camera.orthographicSize = Mathf.Max(7.5f, 11.5f / aspect);
        }
    }
}
