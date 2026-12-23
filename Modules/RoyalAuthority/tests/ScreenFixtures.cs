// Simulate the lifetime of the map encyclopedia. These fixtures never render a UI.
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
        public void Tick() => OnApplicationTick(0.016f);
    }
}
namespace TaleWorlds.CampaignSystem
{
    public partial class CampaignGameStarter : TaleWorlds.Core.IGameStarter { public void AddBehavior(object item) { } }
    public enum CampaignTimeControlMode { Stop }
    public partial class Campaign
    {
        public static Campaign Current = new();
        public CampaignTimeControlMode TimeControlMode;
        public bool TimeControlModeLock;
        public T GetCampaignBehavior<T>() where T : new() => new();
    }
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
    public class MapScreen
    {
        public bool IsReady = true;
        public bool IsEscapeMenuOpened, IsInMenu, IsInBattleSimulation, IsMapIncidentActive, IsInArmyManagement,
            IsInTownManagement, IsInRecruitment, IsInCampaignOptions, IsMarriageOfferPopupActive, IsHeirSelectionPopupActive;
        public bool IsFinalized;
        public Encyclopedia EncyclopediaScreenManager = new();
        public GauntletLayer Layer;
        public int Adds;
        public bool HasLayer(GauntletLayer layer) => layer == Layer;
        public void AddLayer(GauntletLayer layer) { Layer = layer; Adds++; }
        public void RemoveLayer(GauntletLayer layer) { if (HasLayer(layer)) Layer = null; }
    }
    public class Encyclopedia { public void CloseEncyclopedia() => IsEncyclopediaOpen = false; public bool IsEncyclopediaOpen; }
}
namespace TaleWorlds.ScreenSystem
{
    public static class ScreenManager
    {
        public static object TopScreen;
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
        public RoyalAuthority.LedgerVM Ledger;
        public GauntletLayer(string name, int order) { }
        public void Click(System.Action command)
        {
            if ((InputRestrictions.Mask & InputUsageMask.MouseButtons) != 0) command();
        }
        public GauntletMovieIdentifier LoadMovie(string name, RoyalAuthority.LedgerVM vm)
        {
            Ledger = vm;
            return Fail || name != "RoyalAuthorityPanel" ? null : new();
        }
        public void ReleaseMovie(GauntletMovieIdentifier movie) => Released = true;
    }
}
namespace RoyalAuthority
{
    internal static class Compatibility
    {
        internal static bool Supported = true;
        internal static bool Matches() => Supported;
    }
}

namespace TaleWorlds.CampaignSystem.Encounters { public static class PlayerEncounter { public static bool IsActive; } }
namespace TaleWorlds.InputSystem
{
    public enum InputKey { LeftControl, F9 }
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
namespace RoyalAuthority { internal static class Policies { internal static void Install() { } } }
