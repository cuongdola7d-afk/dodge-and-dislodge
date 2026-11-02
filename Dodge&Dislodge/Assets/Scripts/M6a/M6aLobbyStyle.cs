using DodgeDislodge.M1;
using UnityEngine;
namespace DodgeDislodge.M6a
{
    // References only; no gameplay state or cosmetic networking lives here.
    [CreateAssetMenu(menuName = "Dodge & Dislodge/UI/Room Lobby")]
    public sealed class M6aLobbyStyle : ScriptableObject
    {
        public Texture2D Background, Shadow, Paper, BlueHeader, OrangeHeader, ReadyButton, EmptySlot, Tick, Dot, LeaveArrow;
        public Font HeadingFont, BodyFont;
        public GameObject Male, Female;
        public AnimationClip Idle;
        public AnimationClip LobbyIdleSoft, LobbyScratchHead, LobbyLookAround;
        public float GestureMinimumRest=12, GestureMaximumRest=22;
        public M1ToyLookSettings Look;
        public M1ExpressionSettings MaleEyes, FemaleEyes;
    }
}
