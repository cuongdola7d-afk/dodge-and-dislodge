#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.M0a
{
    // Unity 6000.6.5f1 Error Pause enters ProgressScope on the Burst worker which logs
    // a Relay rejection. That throws, aborts the job and leaks its Temp logging allocations.
    // Keep logging intact; lease ONLY automatic Error Pause during this network prototype.
    public static class M0aEditorTransportSafety
    {
        const string HeldKey="dd.transport.error-pause-held", OriginalKey="dd.transport.error-pause-original";
        static readonly Type Console=typeof(EditorApplication).Assembly.GetType("UnityEditor.ConsoleWindow",true);
        static readonly MethodInfo Get=Console.GetMethod("GetConsoleErrorPause",BindingFlags.Public|BindingFlags.Static);
        static readonly MethodInfo Set=Console.GetMethod("SetConsoleErrorPause",BindingFlags.Public|BindingFlags.Static);
        public static bool ErrorPause => (bool)Get.Invoke(null,null);
        public static void SetErrorPause(bool enabled)=>Set.Invoke(null,new object[]{enabled});
        public static void Acquire()
        {
            if(!SessionState.GetBool(HeldKey,false))
            {
                SessionState.SetBool(OriginalKey,ErrorPause);SessionState.SetBool(HeldKey,true);
                if(ErrorPause)Debug.LogWarning("[DD NET] Editor transport safety: suspending automatic Error Pause for prototype Play only. Errors/stacks remain enabled; manual Pause is unchanged. Avoids Burst Relay log -> wrong-thread ProgressScope -> Temp allocator dump in Unity 6000.6.5f1.");
            }
            SetErrorPause(false);
            EditorApplication.update-=Enforce;EditorApplication.update+=Enforce;
            EditorApplication.playModeStateChanged-=StateChanged;EditorApplication.playModeStateChanged+=StateChanged;
        }
        static void Enforce(){if(!EditorApplication.isPlayingOrWillChangePlaymode){Release();return;}if(ErrorPause)SetErrorPause(false);}
        static void StateChanged(PlayModeStateChange state){if(state==PlayModeStateChange.ExitingPlayMode||state==PlayModeStateChange.EnteredEditMode)Release();}
        public static void Release()
        {
            EditorApplication.update-=Enforce;EditorApplication.playModeStateChanged-=StateChanged;
            if(!SessionState.GetBool(HeldKey,false))return;
            SetErrorPause(SessionState.GetBool(OriginalKey,false));SessionState.SetBool(HeldKey,false);
        }
    }
}
#endif
