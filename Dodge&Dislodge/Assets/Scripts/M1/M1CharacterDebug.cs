using UnityEngine;
using UnityEngine.InputSystem;
namespace DodgeDislodge.M1
{
    // Development-only toggles; no gameplay state changes or redesigned match UI.
    public sealed class M1CharacterDebug:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install(){
            if(!Application.isEditor&&!Debug.isDebugBuild)return;
            if(!FindFirstObjectByType<M1CharacterDebug>())new GameObject("Male trial visual debug (F6/F7/F9/F10)").AddComponent<M1CharacterDebug>();
        }
        void Update(){var k=Keyboard.current;if(k==null)return;
            if(k.f9Key.wasPressedThisFrame)M1HairPresentation.OverrideId=M1HairPresentation.RequestedId==M1HairPresentation.IvyId?"hair.default":M1HairPresentation.IvyId;
            foreach(var v in FindObjectsByType<M1CharacterVisual>(FindObjectsSortMode.None)){
                if(k.f6Key.wasPressedThisFrame)v.ShowCapsuleWire=!v.ShowCapsuleWire;
                if(k.f7Key.wasPressedThisFrame)v.UseModel=!v.UseModel;
                if(k.f10Key.wasPressedThisFrame)v.SetHairVisible(!v.HairVisible);
            }
        }
        public bool LobbyHidesDebug => DodgeDislodge.M6a.M6aFrontend.RoomLobbyOnScreen;
        void OnGUI(){if(LobbyHidesDebug)return;var all=FindObjectsByType<M1CharacterVisual>(FindObjectsSortMode.None);if(all.Length==0)return;
            GUI.Label(new Rect(12,Screen.height-28,Screen.width-24,24),"Male rig trial | F6 capsule wire | F7 model/capsule | F9 hair | F10 hide hair | nominal walk; crouch-move/jump/dash/release animations missing");
        }
    }
}
