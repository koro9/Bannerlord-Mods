using System;
using System.Linq;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.TwoDimension;
using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

[assembly: System.Reflection.AssemblyVersion("0.4.2.0")]

namespace RoyalAuthority
{
    public sealed class Entry : MBSubModuleBase
    {
        private string failure;
        protected override void OnGameStart(Game game, IGameStarter starter)
        {
            base.OnGameStart(game, starter);
            if (!(starter is CampaignGameStarter campaign)) return;
            failure = null;
            legacyBook = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "MilitaryIntel");
            if (!Compatibility.Matches()) { failure = $"仅支持正式版 v{Compatibility.GameVersion}.{Compatibility.ReferenceBuild}。"; return; }
            try
            {
                Policies.Install();
                campaign.AddBehavior(new Authority());
            }
            catch (Exception ex)
            {
                failure = "初始化失败，请检查 Harmony 和游戏版本。 " + ex.GetBaseException().Message;
            }
        }

        private MapScreen host;
        private Campaign campaign;
        private GauntletLayer layer;
        private GauntletMovieIdentifier movie;
        private LedgerVM ledger;
        private SpriteCategory ownArt;
        private bool book, legacyBook, failedBook;
        private Action pending;

        protected override void OnApplicationTick(float dt)
        {
            try { UpdatePanel(); }
            catch (Exception ex)
            {
                failedBook = true;
                Detach();
                Authority.Notice("界面加载失败 · " + ex.GetBaseException().Message);
            }
        }

        private void UpdatePanel()
        {
            var map = ScreenManager.TopScreen as MapScreen;
            if (map == null || map.IsFinalized || Campaign.Current == null ||
                !(Game.Current?.GameStateManager?.ActiveState is MapState))
            {
                if (layer != null) Detach();
                return;
            }
            bool encyclopedia = map.EncyclopediaScreenManager?.IsEncyclopediaOpen == true;
            if (!encyclopedia) failedBook = false;
            bool hotkey = Input.IsKeyDown(InputKey.LeftControl) && Input.IsKeyPressed(InputKey.F9);
            if (layer != null)
            {
                if (campaign != Campaign.Current || host != map || layer.IsFinalized || !map.HasLayer(layer) || encyclopedia != book)
                { Detach(); return; }
                if (pending != null)
                {
                    var command = pending;
                    pending = null;
                    if (!book) Detach();
                    Authority.Current?.Perform(command);
                    return;
                }
                if (hotkey && !InformationManager.IsAnyInquiryActive())
                {
                    if (ledger.Reading) ledger.ExecuteClose();
                    else ledger.ExecuteOpen();
                }
                if (!book && !ledger.Reading) Detach();
                return;
            }

            if (encyclopedia)
            {
                if (legacyBook || failedBook) return;
            }
            else if (!hotkey || !map.IsReady || map.IsEscapeMenuOpened || map.IsInMenu || map.IsInBattleSimulation ||
                map.IsMapIncidentActive || map.IsInArmyManagement || map.IsInTownManagement || map.IsInRecruitment ||
                map.IsInCampaignOptions || map.IsMarriageOfferPopupActive || map.IsHeirSelectionPopupActive ||
                PlayerEncounter.IsActive || Campaign.Current.TimeControlModeLock || InformationManager.IsAnyInquiryActive()) return;
            if (failure != null || Authority.Current == null)
            {
                if (hotkey) Authority.Notice(failure ?? "当前战役尚未就绪。");
                return;
            }

            host = map;
            campaign = Campaign.Current;
            book = encyclopedia;
            if (!book)
            {
                campaign.TimeControlMode = CampaignTimeControlMode.Stop;
                var category = UIResourceManager.GetSpriteCategory("ui_encyclopedia");
                if (!category.IsLoaded) ownArt = UIResourceManager.LoadSpriteCategory("ui_encyclopedia");
            }
            layer = new GauntletLayer("RoyalAuthority", 4000);
            ledger = new LedgerVM(SetModal, Authority.Current, command => pending = command, book);
            movie = layer.LoadMovie("RoyalAuthorityPanel", ledger);
            if (movie == null) throw new InvalidOperationException("RoyalAuthorityPanel");
            EnableTabInput();
            host.AddLayer(layer);
            if (!book) ledger.ExecuteOpen();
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
            pending = null;
            var old = layer;
            try
            {
                if (old != null && !old.IsFinalized)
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
                if (old != null && host != null && !host.IsFinalized && host.HasLayer(old)) host.RemoveLayer(old);
                ledger?.OnFinalize();
                ledger = null;
                if (ownArt != null && host?.EncyclopediaScreenManager?.IsEncyclopediaOpen != true)
                    ownArt.Unload();
                ownArt = null;
                host = null;
                campaign = null;
            }
        }
    }
}
