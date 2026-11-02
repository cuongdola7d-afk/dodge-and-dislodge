using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.M6a
{
    // Presentation only: validation, persistence, service lifetime and cancellation remain in
    // M6aRoomPresenter / M0aSessionController. No additional connection timer or network state.
    public sealed partial class M6aFrontend
    {
        string playOperation = "";
        bool playAttempted;
        void InitializePlay()
        {
            var play=root.Q("play-screen");
            if(lobbyStyle)
            {
                play.style.backgroundImage=new StyleBackground(lobbyStyle.Background);
                play.style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.BodyFont);
                play.Query<Label>().ForEach(x=>x.style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.HeadingFont));
                play.Query<VisualElement>(className:"play-card").ForEach(x=>x.style.backgroundImage=new StyleBackground(lobbyStyle.Paper));
                play.Query<VisualElement>(className:"play-card-shadow").ForEach(x=>x.style.backgroundImage=new StyleBackground(lobbyStyle.Shadow));
                play.Q(className:"play-heading").style.backgroundImage=new StyleBackground(lobbyStyle.Paper);
                play.Query<Label>(className:"play-description").ForEach(x=>x.style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.BodyFont));
                play.Query<Label>(className:"play-feedback").ForEach(x=>x.style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.BodyFont));
                root.Q("play-status").style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.BodyFont);
                foreach(var button in new[]{createAction,joinAction,backAction})button.style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.HeadingFont);
                foreach(var button in new[]{createAction,joinAction})button.style.backgroundImage=new StyleBackground(lobbyStyle.ReadyButton);
            }
            Image("play-logo-ball",Theme.BallIcon); // Existing Main brand, not a new logo.
            Image("create-image",Resources.Load<Texture2D>("PlayUI/CreateRoom"));
            Image("join-image",Resources.Load<Texture2D>("PlayUI/JoinRoom"));
            playerName.textEdition.placeholder="Your player name";
            roomCode.textEdition.placeholder="Enter room code";
            playerName.tabIndex=1;createAction.tabIndex=2;roomCode.tabIndex=3;joinAction.tabIndex=4;backAction.tabIndex=5;
            // Intercept before the TextField default handler; do not also listen to submit.
            roomCode.RegisterCallback<KeyDownEvent>(e=>{
                if(e.keyCode!=KeyCode.Return&&e.keyCode!=KeyCode.KeypadEnter)return;
                e.StopImmediatePropagation();e.PreventDefault();
                if(Current==View.Play&&modalKind.Length==0&&!navigating&&!rooms.Busy)_=Connect(false);
            },TrickleDown.TrickleDown);
            playerName.EnableInClassList("is-empty",string.IsNullOrEmpty(playerName.value));
            roomCode.EnableInClassList("is-empty",string.IsNullOrEmpty(roomCode.value));
            playerName.RegisterValueChangedCallback(_=>{playerName.EnableInClassList("is-empty",string.IsNullOrEmpty(playerName.value));ClearPlayValidation();});
            roomCode.RegisterValueChangedCallback(_=>{roomCode.EnableInClassList("is-empty",string.IsNullOrEmpty(roomCode.value));ClearPlayValidation();});
        }
        void PreparePlayView(View next)
        {
            if(next!=View.Play)return;
            if(Current!=View.Play){playAttempted=false;playOperation="";localMessage="";}
            playerName.EnableInClassList("is-empty",string.IsNullOrEmpty(playerName.value));
            roomCode.EnableInClassList("is-empty",string.IsNullOrEmpty(roomCode.value));
        }
        void ClearPlayValidation()
        {
            if(Current!=View.Play||navigating||rooms.Busy)return;
            if(localMessage.Length>0){localMessage="";playAttempted=false;RefreshPlay();}
        }
        string PlayMessage(bool busy)
        {
            if(localMessage.Length>0)return localMessage;
            if(controller.UiConnectCleanupFailed)return "Cleanup failed. Use RETRY CLEANUP below.";
            if(controller.UiConnectCancellationPending)return "Cleaning up cancelled connection...";
            if(busy)return playOperation=="create"?"Creating your private room...":"Joining the room...";
            if(!playAttempted)return "";
            string status=rooms.Status??"";
            if(status.Contains("cancelled"))return "Connection cancelled. You can try again.";
            // Never display raw SDK messages, stack traces or identifiers in the view.
            return FriendlyPlayFailure(status);
        }
        public static string FriendlyPlayFailure(string status)
        {
            string text=(status??"").ToLowerInvariant();
            if(text.Contains("notfound")||text.Contains("not found"))return "Room not found. Check the code and retry.";
            if(text.Contains("full")||text.Contains("maxplayers")||text.Contains("capacity"))return "This room is full. Try another code.";
            if(text.Contains("locked")||text.Contains("reserved")||text.Contains("closed"))return "Room unavailable. Ask for a new code.";
            if(text.Contains("session error")||text.Contains("failed")||text.Contains("exception")||text.Contains("error")||text.Contains("timeout")||text.Contains("network")||text.Contains("connection"))return "Could not connect. Check your connection.";
            return "Could not connect. Please try again.";
        }
        void RefreshPlayFeedback(string status,bool busy)
        {
            var name=root.Q<Label>("name-error");var create=root.Q<Label>("create-feedback");var join=root.Q<Label>("join-feedback");
            name.text=create.text=join.text="";
            if(localMessage=="Enter a player name.")name.text=localMessage;
            else if(status.Length>0)(playOperation=="create"?create:join).text=status;
            create.EnableInClassList("busy",busy);join.EnableInClassList("busy",busy);
            // Retain the legacy status value for diagnostics, without drawing duplicate messages.
            root.Q("play-status").style.visibility=Visibility.Hidden;
        }
    }
}
