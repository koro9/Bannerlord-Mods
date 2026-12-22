// Simulate the lifetime of the map encyclopedia. These fixtures never render a UI.
using SandBox.View.Map;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;

namespace TaleWorlds.MountAndBlade
{
    public class MBSubModuleBase
    {
        protected virtual void OnApplicationTick(float dt) { }
        public void Tick() => OnApplicationTick(0.016f);
    }
}
namespace TaleWorlds.CampaignSystem
{
    public class Campaign { public static Campaign Current = new(); }
}
namespace TaleWorlds.CampaignSystem.GameState { public class MapState { } }
namespace TaleWorlds.Core
{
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
        public static int Notices;
        public static void DisplayMessage(InformationMessage msg) => Notices++;
    }
}
namespace SandBox.View.Map
{
    public class MapScreen
    {
        public bool IsFinalized;
        public Encyclopedia EncyclopediaScreenManager = new();
        public GauntletLayer Layer;
        public int Adds;
        public bool HasLayer(GauntletLayer layer) => layer == Layer;
        public void AddLayer(GauntletLayer layer) { Layer = layer; Adds++; }
        public void RemoveLayer(GauntletLayer layer) { if (HasLayer(layer)) Layer = null; }
    }
    public class Encyclopedia { public bool IsEncyclopediaOpen; }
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
        public MilitaryIntel.LedgerVM Ledger;
        public GauntletLayer(string name, int order) { }
        public void Click(System.Action command)
        {
            if ((InputRestrictions.Mask & InputUsageMask.MouseButtons) != 0) command();
        }
        public GauntletMovieIdentifier LoadMovie(string name, MilitaryIntel.LedgerVM vm)
        {
            Ledger = vm;
            return Fail || name != "MilitaryIntelPanel" ? null : new();
        }
        public void ReleaseMovie(GauntletMovieIdentifier movie) => Released = true;
    }
}
namespace MilitaryIntel
{
    internal static class Compatibility
    {
        internal static bool Supported = true;
        internal static bool Matches() => Supported;
    }
}
