using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DodgeDislodge.M0a
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed class M0aCapsule : NetworkBehaviour
    {
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private Renderer body;
        [SerializeField] private Material leftMaterial;
        [SerializeField] private Material rightMaterial;

        private readonly NetworkVariable<int> _side = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<FixedString64Bytes> _authenticationId = new NetworkVariable<FixedString64Bytes>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<FixedString128Bytes> _displayName = new NetworkVariable<FixedString128Bytes>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public string AuthenticationId => _authenticationId.Value.ToString();

        public override void OnNetworkSpawn()
        {
            _side.OnValueChanged += OnSideChanged;
            var local = M0aSessionController.Instance;
            if (IsOwner && local != null)
            {
                NetworkObject.SetOwnershipStatus(NetworkObject.OwnershipStatus.None, true);
                NetworkObject.SetOwnershipLock(true);
                _side.Value = local.LocalSide;
                _authenticationId.Value = new FixedString64Bytes(local.PlayerId);
                _displayName.Value = new FixedString128Bytes(local.DisplayName);
                var start = new Vector3(_side.Value == 0 ? -5 : 5, 1, 0);
                if(GetComponent<DodgeDislodge.M1.M1Movement>()!=null) {start.y=0;transform.SetPositionAndRotation(start,Quaternion.identity);}
                else GetComponent<NetworkTransform>().Teleport(start, Quaternion.identity, Vector3.one);
                Debug.Log($"[M0a] Capsule spawned object={NetworkObjectId}, owner={OwnerClientId}, playerId={_authenticationId.Value}, side={_side.Value}");
            }
            ApplyMaterial();
        }

        public override void OnNetworkDespawn() => _side.OnValueChanged -= OnSideChanged;
        private void OnSideChanged(int previous, int current) => ApplyMaterial();
        private void ApplyMaterial()
        {
            if (body != null) body.sharedMaterial = _side.Value == 0 ? leftMaterial : rightMaterial;
        }

        private void Update()
        {
            if(GetComponent<DodgeDislodge.M1.M1Movement>()!=null)return;
            var local = M0aSessionController.Instance;
            // Ownership alone must not turn an abandoned remote body into a controllable local player.
            if (!IsSpawned || !NetworkObject.IsPlayerObject || !IsOwner || local == null || !local.CanControl
                || OwnerClientId != local.Netcode.LocalClientId || _authenticationId.Value.ToString() != local.PlayerId
                || local.InputBlocked || !Application.isFocused) return;
            if (_side.Value != local.LocalSide && local.LocalSide >= 0)
            {
                // Stable Authentication slot can differ from create/join role after an owner disconnects.
                _side.Value = local.LocalSide;
                GetComponent<NetworkTransform>().Teleport(new Vector3(_side.Value == 0 ? -5 : 5, 1, 0), Quaternion.identity, Vector3.one);
            }
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            var direction = new Vector3((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0), 0,
                (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
            direction = Vector3.ClampMagnitude(direction, 1);
            transform.position = M0aLocalSettings.ClampToHalf(transform.position + direction * (walkSpeed * Time.deltaTime), _side.Value);
            if (direction.sqrMagnitude > 0) transform.rotation = Quaternion.LookRotation(direction);
        }

        private void OnGUI()
        {
            if (!IsSpawned || Camera.main == null) return;
            var point = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.5f);
            if (point.z <= 0) return;
            GUI.Label(new Rect(point.x - 100, Screen.height - point.y, 200, 24),
                $"{_displayName.Value}{(IsOwner ? " (you)" : "")}");
        }
    }
}
