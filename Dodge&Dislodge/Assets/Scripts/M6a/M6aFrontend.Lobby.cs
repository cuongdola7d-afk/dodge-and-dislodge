using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.M6a
{
    public sealed partial class M6aFrontend
    {
        M6aLobbyStyle lobbyStyle;
        M6aLobbyPreview lobbyPreview;
        public static bool RoomLobbyOnScreen { get; private set; }
        void InitializeLobby()
        {
            lobbyStyle=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle");
            if(!lobbyStyle){Debug.LogError("[Room Lobby] Missing RoomLobbyStyle");return;}
            root.Query<VisualElement>(className:"room-shadow").ForEach(x=>x.style.backgroundImage=new StyleBackground(lobbyStyle.Shadow));
            var lobby=root.Q("lobby");lobby.style.backgroundImage=new StyleBackground(lobbyStyle.Background);
            lobby.style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.BodyFont);
            lobby.Query<Label>().ForEach(x=>{x.style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.HeadingFont);});
            var heading=root.Q("room-heading");heading.style.backgroundImage=new StyleBackground(lobbyStyle.Paper);
            heading.RegisterCallback<GeometryChangedEvent>(_=>root.Q(className:"room-private").style.top=heading.layout.yMax+4);
            root.Q("room-code-card").style.backgroundImage=new StyleBackground(lobbyStyle.Paper);
            readyAction.style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.HeadingFont);
            readyAction.style.backgroundImage=new StyleBackground(lobbyStyle.ReadyButton);
            foreach(string side in new[]{"left","right"})
            {
                var card=root.Q(side+"-card");card.style.backgroundImage=new StyleBackground(lobbyStyle.Paper);
                var shadow=root.Q(className:"room-shadow-"+side);
                card.RegisterCallback<GeometryChangedEvent>(_=>{var box=card.layout;shadow.style.left=box.x-12;shadow.style.top=box.y-12;shadow.style.width=box.width+24;shadow.style.height=box.height+24;});
                root.Q(side+"-empty").style.backgroundImage=new StyleBackground(lobbyStyle.EmptySlot);
                root.Q<Label>(side+"-waiting").style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.HeadingFont);
                root.Q<Label>(side+"-share").style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.BodyFont);
                root.Q(side+"-name").RegisterCallback<GeometryChangedEvent>(_=>FitLobbyText(root.Q<Label>(side+"-name"),58,22));
            }
            root.Q("lobby-code").RegisterCallback<GeometryChangedEvent>(_=>FitLobbyText(root.Q<Label>("lobby-code"),64,24));
            root.Q("lobby-status").style.unityFontDefinition=FontDefinition.FromFont(lobbyStyle.HeadingFont);
            root.Q(className:"room-leave-arrow").style.backgroundImage=new StyleBackground(lobbyStyle.LeaveArrow);
            // Remove the legacy icon image; the copy button now has two native outlined sheets.
            root.Q("copy-image").style.backgroundImage=StyleKeyword.None;
            lobbyPreview=new M6aLobbyPreview(lobbyStyle,root);
        }
        void LobbyVisible(bool shown)
        {
            RoomLobbyOnScreen=shown;
            root.EnableInClassList("room-lobby-active",shown);
            lobbyPreview?.SetVisible(shown);
        }
        void RenderLobbyCard(string prefix,M6aRoomPresenter.Card value)
        {
            var card=root.Q(prefix+"-card");card.EnableInClassList("room-empty",value.Empty);
            var name=root.Q<Label>(prefix+"-name");name.text=value.Empty?"OPEN SLOT":value.Name;name.tooltip=value.Empty?"Share the room code":value.Name;
            name.style.backgroundImage=new StyleBackground(value.Empty?lobbyStyle.Paper:prefix=="left"?lobbyStyle.BlueHeader:lobbyStyle.OrangeHeader);
            FitLobbyText(name,58,22);
            root.Q(prefix+"-you").style.display=value.You?DisplayStyle.Flex:DisplayStyle.None;
            root.Q(prefix+"-portrait").style.display=value.Empty?DisplayStyle.None:DisplayStyle.Flex;
            root.Q(prefix+"-empty").style.display=value.Empty?DisplayStyle.Flex:DisplayStyle.None;
            root.Q(prefix+"-question").style.display=value.Empty?DisplayStyle.Flex:DisplayStyle.None;
            root.Q(prefix+"-waiting").style.display=value.Empty?DisplayStyle.Flex:DisplayStyle.None;
            root.Q(prefix+"-share").style.display=value.Empty?DisplayStyle.Flex:DisplayStyle.None;
            root.Q(prefix+"-status").style.display=value.Empty?DisplayStyle.None:DisplayStyle.Flex;
            root.Q(prefix+"-status").EnableInClassList("room-is-ready",value.Ready);
            root.Q(prefix+"-state-icon").style.backgroundImage=new StyleBackground(value.Ready?lobbyStyle.Tick:lobbyStyle.Dot);
            root.Q<Label>(prefix+"-ready").text=value.Synchronized?(value.Ready?"READY":"NOT READY"):"CONNECTING";
            root.Q(prefix+"-status").tooltip=value.State;
            lobbyPreview?.SetPlayer(prefix=="left"?0:1,value.PlayerId,value.Character,value.Empty,value.HasAppearance?value.Hair:DodgeDislodge.M1.M1HairPresentation.RequestedFor(value.Character,value.You),value.HasAppearance?value.Outfit:DodgeDislodge.M1.M1OutfitPresentation.RequestedFor(value.Character,value.You),value.HasAppearance?value.Accessory:DodgeDislodge.M1.M1AccessoryPresentation.RequestedFor(value.Character,value.You));
        }
        static void FitLobbyText(Label label,float maximum,float minimum)
        {
            float available=label.contentRect.width;
            if(available<=0||string.IsNullOrEmpty(label.text))return;
            float measuredSize=label.resolvedStyle.fontSize;
            if(measuredSize<=0)measuredSize=maximum;
            float width=label.MeasureTextSize(label.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x;
            label.style.fontSize=Mathf.Clamp(measuredSize*available/Mathf.Max(1,width),minimum,maximum);
        }
        void OnDestroy(){DisposeCharacter();mainPreview?.Dispose();mainPreview=null;if(mainBackdrop)Destroy(mainBackdrop);lobbyPreview?.Dispose();lobbyPreview=null;}
    }
}
