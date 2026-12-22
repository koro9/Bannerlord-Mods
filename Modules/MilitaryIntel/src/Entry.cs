using System;
using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

[assembly: System.Reflection.AssemblyVersion("0.1.0.0")]

namespace MilitaryIntel
{
    public sealed class Entry : MBSubModuleBase
    {
        private MapScreen host;
        private Campaign campaign;
        private GauntletLayer layer;
        private GauntletMovieIdentifier movie;
        private LedgerVM ledger;
        private bool failed;

        protected override void OnApplicationTick(float dt)
        {
            try
            {
                var map = ScreenManager.TopScreen as MapScreen;
                if (map == null || map.IsFinalized || map.EncyclopediaScreenManager?.IsEncyclopediaOpen != true ||
                    Campaign.Current == null || !(Game.Current?.GameStateManager?.ActiveState is MapState))
                {
                    failed = false;
                    Detach();
                    return;
                }
                if (host == map && campaign == Campaign.Current && layer != null && !layer.IsFinalized && map.HasLayer(layer)) return;
                Detach();
                if (failed || !Compatibility.Matches()) return;
                host = map;
                campaign = Campaign.Current;
                // The encyclopedia owns time control and navigation. Only our tab accepts
                // input until the reader opens the ledger. Never take over the N binding.
                layer = new GauntletLayer("MilitaryIntel", 4000);
                ledger = new LedgerVM(SetModal);
                movie = layer.LoadMovie("MilitaryIntelPanel", ledger);
                if (movie == null) throw new InvalidOperationException("MilitaryIntelPanel");
                EnableTabInput();
                host.AddLayer(layer);
            }
            catch (Exception ex)
            {
                failed = true;
                Detach();
                InformationManager.DisplayMessage(new InformationMessage("军事情报加载失败 · " + ex.Message));
            }
        }

        private void EnableTabInput()
        {
            // A reset layer renders but receives no clicks, even when the tab is hit.
            layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.MouseButtons);
        }

        private void SetModal(bool active)
        {
            if (layer == null || layer.IsFinalized) return;
            layer.IsFocusLayer = active;
            if (active)
            {
                layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.All);
                ScreenManager.TrySetFocus(layer);
            }
            else
            {
                EnableTabInput();
                ScreenManager.TryLoseFocus(layer);
            }
        }

        private void Detach()
        {
            if (layer == null) return;
            var old = layer;
            try
            {
                if (!old.IsFinalized)
                {
                    old.InputRestrictions.ResetInputRestrictions();
                    if (old.IsFocusLayer)
                    {
                        old.IsFocusLayer = false;
                        ScreenManager.TryLoseFocus(old);
                    }
                    if (movie != null) old.ReleaseMovie(movie);
                }
            }
            finally
            {
                layer = null;
                movie = null;
                if (host != null && !host.IsFinalized && host.HasLayer(old)) host.RemoveLayer(old);
                ledger?.OnFinalize();
                ledger = null;
                host = null;
                campaign = null;
            }
        }
    }
}
