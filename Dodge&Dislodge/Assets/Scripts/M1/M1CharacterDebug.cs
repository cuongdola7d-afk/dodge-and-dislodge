using UnityEngine;
using UnityEngine.InputSystem;
namespace DodgeDislodge.M1
{
    // Development-only toggles; no gameplay state changes or redesigned match UI.
    public sealed class M1CharacterDebug:MonoBehaviour
    {
        public bool ShowHelp {get;private set;}
        void Awake()=>ShowHelp=DodgeDislodge.M0a.M0aLocalSettings.Argument(System.Environment.GetCommandLineArgs(),"-dd-rig-debug","0")=="1";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install(){
            if(!Application.isEditor&&!Debug.isDebugBuild)return;
            if(!FindFirstObjectByType<M1CharacterDebug>())new GameObject("Male trial visual debug (F6/F7/F9/F10)").AddComponent<M1CharacterDebug>();
        }
        void Update(){var k=Keyboard.current;if(k==null||!Application.isFocused)return;
            if(k.f11Key.wasPressedThisFrame)ShowHelp=!ShowHelp;
            if(k.f9Key.wasPressedThisFrame)M1HairPresentation.DebugOverrideId=M1HairPresentation.DebugOverrideId==M1HairPresentation.IvyId?null:M1HairPresentation.IvyId;
            foreach(var v in FindObjectsByType<M1CharacterVisual>(FindObjectsSortMode.None)){
                if(k.f6Key.wasPressedThisFrame)v.ShowCapsuleWire=!v.ShowCapsuleWire;
                if(k.f7Key.wasPressedThisFrame)v.UseModel=!v.UseModel;
                if(k.f10Key.wasPressedThisFrame)v.SetHairVisible(!v.HairVisible);
            }
        }
        public bool LobbyHidesDebug => DodgeDislodge.M6a.M6aFrontend.RoomLobbyOnScreen;
        void OnGUI(){if(!ShowHelp||LobbyHidesDebug)return;var all=FindObjectsByType<M1CharacterVisual>(FindObjectsSortMode.None);if(all.Length==0)return;
            GUI.Label(new Rect(12,Screen.height-28,Screen.width-24,24),"Rig visual debug | F11 help | F6 capsule wire | F7 model/capsule | F9 local hair override (not saved/networked) | F10 hide hair");
        }
    }
}
