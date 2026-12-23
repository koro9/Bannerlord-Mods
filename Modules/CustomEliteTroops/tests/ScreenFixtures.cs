// Simulate the map and party screens. These fixtures never render a UI.
using SandBox.View.Map;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;

namespace TaleWorlds.MountAndBlade
{
    public class MBSubModuleBase
    {
        protected virtual void OnGameStart(TaleWorlds.Core.Game game, TaleWorlds.Core.IGameStarter starter) { }
        protected virtual void OnApplicationTick(float dt) { }
        public void Start() => OnGameStart(TaleWorlds.Core.Game.Current, new TaleWorlds.CampaignSystem.CampaignGameStarter());
        public virtual void OnGameEnd(TaleWorlds.Core.Game game) { }
        public void Frame() => OnApplicationTick(0.016f);
    }
}
namespace TaleWorlds.CampaignSystem
{
    public enum CampaignTimeControlMode { Stop }
}
namespace TaleWorlds.CampaignSystem.GameState { public class MapState { } }
namespace TaleWorlds.Core
{
    public interface IGameStarter { }
    public class Game
    {
        public static Game Current = new();
        public Manager GameStateManager = new();
    }
    public class Manager { public object ActiveState = new MapState(); }
}
namespace TaleWorlds.Library
{
    [System.Flags]
    public enum InputUsageMask { Invalid = 0, MouseButtons = 1, All = 7 }
    public class InformationMessage { public InformationMessage(string message) { } }
    public static class InformationManager
    {
        public static bool IsAnyInquiryActive() => false;
        public static int Notices;
        public static void DisplayMessage(InformationMessage msg) => Notices++;
    }
}
namespace SandBox.View.Map
{
    public class MapScreen : TaleWorlds.ScreenSystem.ScreenBase
    {
        public bool IsReady = true;
        public bool IsEscapeMenuOpened, IsInMenu, IsInBattleSimulation, IsMapIncidentActive, IsInArmyManagement,
            IsInTownManagement, IsInRecruitment, IsInCampaignOptions, IsMarriageOfferPopupActive, IsHeirSelectionPopupActive;
    }
    public class Encyclopedia { public bool IsEncyclopediaOpen; }
}
namespace TaleWorlds.ScreenSystem
{
    public class ScreenBase
    {
        public bool IsFinalized;
        public Encyclopedia EncyclopediaScreenManager = new();
        public GauntletLayer Layer;
        public int Adds;
        public bool HasLayer(GauntletLayer layer) => layer == Layer;
        public void AddLayer(GauntletLayer layer) { Layer = layer; Adds++; }
        public void RemoveLayer(GauntletLayer layer) { if (HasLayer(layer)) Layer = null; }
    }
    public static class ScreenManager
    {
        public static ScreenBase TopScreen;
        public static GauntletLayer Focus;
        public static void TrySetFocus(GauntletLayer layer) => Focus = layer;
        public static void TryLoseFocus(GauntletLayer layer) { if (Focus == layer) Focus = null; }
    }
}
namespace TaleWorlds.Engine.GauntletUI
{
    public class GauntletMovieIdentifier { }
    public class Restrictions
    {
        public InputUsageMask Mask;
        public void SetInputRestrictions(bool mouse, InputUsageMask mask) => Mask = mask;
        public void ResetInputRestrictions() => Mask = InputUsageMask.Invalid;
    }
    public class GauntletLayer
    {
        public static bool Fail;
        public bool IsFinalized, IsFocusLayer, Released;
        public Restrictions InputRestrictions = new();
        public ViewModel Ledger;
        public GauntletLayer(string name, int order) { }
        public void Click(System.Action command)
        {
            if ((InputRestrictions.Mask & InputUsageMask.MouseButtons) != 0) command();
        }
        public GauntletMovieIdentifier LoadMovie(string name, ViewModel vm)
        {
            Ledger = vm;
            return Fail || (name != "EliteParty" && name != "EliteWorkshop") ? null : new();
        }
        public void ReleaseMovie(GauntletMovieIdentifier movie) => Released = true;
    }
}
namespace TaleWorlds.CampaignSystem.Encounters { public static class PlayerEncounter { public static bool IsActive; } }
namespace TaleWorlds.InputSystem
{
    public enum InputKey { LeftControl, F10, Escape }
    public static class Input
    {
        public static bool Press;
        public static bool IsKeyDown(InputKey key) => Press;
        public static bool IsKeyPressed(InputKey key) { bool value = Press; Press = false; return value; }
    }
}
namespace TaleWorlds.TwoDimension
{
    public class SpriteCategory { public bool IsLoaded; public void Unload() => IsLoaded = false; }
}
namespace TaleWorlds.Engine.GauntletUI
{
    public static class UIResourceManager
    {
        public static TaleWorlds.TwoDimension.SpriteCategory GetSpriteCategory(string key) => new();
        public static TaleWorlds.TwoDimension.SpriteCategory LoadSpriteCategory(string key) => new() { IsLoaded = true };
    }
}
namespace TaleWorlds.CampaignSystem.GameState
{
    public class PartyState
    {
        public int PartyScreenMode;
        public bool IsDonating;
        public Party.PartyScreenLogic PartyScreenLogic=new();
    }
}
namespace TaleWorlds.CampaignSystem.Party
{
    public class PartyScreenLogic
    {
        public bool IsTroopUpgradesDisabled;
        public PartyBase RightOwnerParty=MobileParty.MainParty.Party;
        public event System.Action<PartyBase,Roster.TroopRoster,Roster.TroopRoster,PartyBase,Roster.TroopRoster,Roster.TroopRoster,bool> PartyScreenClosedEvent;
        public void Close(bool cancel) => PartyScreenClosedEvent?.Invoke(null,null,null,RightOwnerParty,null,null,cancel);
    }
}
