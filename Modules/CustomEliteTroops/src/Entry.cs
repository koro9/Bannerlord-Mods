using System;
using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;
using TaleWorlds.TwoDimension;

[assembly: System.Reflection.AssemblyVersion("0.1.1.0")]

namespace CustomEliteTroops
{
    public sealed class PartyLinkVM : ViewModel
    {
        internal bool Requested { get; private set; }
        [DataSourceProperty] public string Label => Requested ? "完成后打开 · 点击取消" : "禁军晋升";
        public void ExecuteRequest()
        {
            Requested = !Requested;
            OnPropertyChanged(nameof(Label));
        }
    }

    public sealed class Entry : MBSubModuleBase
    {
        private GuardCampaign behavior;
        private string failure;
        private GauntletLayer layer;
        private GauntletMovieIdentifier movie;
        private SpriteCategory art;
        private ScreenBase host, failedScreen;
        private WorkshopVM workshop;
        private PartyLinkVM link;
        private PartyScreenLogic logic;
        private bool requested;
        internal static void Message(string text) =>
            InformationManager.DisplayMessage(new InformationMessage("【自建禁军】" + text));

        protected override void OnGameStart(Game game, IGameStarter starter)
        {
            base.OnGameStart(game, starter);
            if (!(starter is CampaignGameStarter campaign)) return;
            behavior = null;
            failure = null;
            requested = false;
            try
            {
                if (!Compatibility.Matches()) { failure = $"仅支持正式版 v{Compatibility.GameVersion}.{Compatibility.ReferenceBuild}。"; return; }
                var state = new GuardCampaign();
                campaign.AddBehavior(state);
                campaign.AddModel(new GuardWages(state));
                behavior = state;
            }
            catch (Exception e) { failure = "初始化失败 · " + e.GetBaseException().Message; }
        }

        public override void OnGameEnd(Game game)
        {
            Detach();
            behavior = null; failedScreen = null; requested = false;
            base.OnGameEnd(game);
        }

        protected override void OnApplicationTick(float dt)
        {
            try { Tick(); }
            catch (Exception ex)
            {
                failedScreen = ScreenManager.TopScreen;
                Detach();
                Message("界面已关闭 · " + ex.GetBaseException().Message);
            }
        }

        private static bool Ready(MapScreen map) => map.IsReady && !map.IsEscapeMenuOpened && !map.IsInMenu &&
            !map.IsInBattleSimulation && !map.IsMapIncidentActive && !map.IsInArmyManagement &&
            !map.IsInTownManagement && !map.IsInRecruitment && !map.IsInCampaignOptions &&
            !map.IsMarriageOfferPopupActive && !map.IsHeirSelectionPopupActive &&
            map.EncyclopediaScreenManager?.IsEncyclopediaOpen != true && !PlayerEncounter.IsActive &&
            !Campaign.Current.TimeControlModeLock && !InformationManager.IsAnyInquiryActive();

        private void Tick()
        {
            var top = ScreenManager.TopScreen;
            var state = Game.Current?.GameStateManager?.ActiveState;
            if (top != failedScreen) failedScreen = null;
            if (layer != null && (top == null || top != host || host.IsFinalized || layer.IsFinalized ||
                !top.HasLayer(layer) || Campaign.Current == null || (workshop != null && !(state is MapState)) ||
                (link != null && !(state is PartyState)))) Detach();
            if (top == null || top.IsFinalized || Campaign.Current == null) return;
            bool key = Input.IsKeyDown(InputKey.LeftControl) && Input.IsKeyPressed(InputKey.F10);
            if (state is PartyState party)
            {
                if (layer == null && behavior != null && top != failedScreen && !(top is MapScreen) &&
                    (int)party.PartyScreenMode == 0 && !party.IsDonating && party.PartyScreenLogic != null &&
                    party.PartyScreenLogic.RightOwnerParty == MobileParty.MainParty?.Party &&
                    !party.PartyScreenLogic.IsTroopUpgradesDisabled && behavior.Guard() == null)
                {
                    logic = party.PartyScreenLogic;
                    logic.PartyScreenClosedEvent += PartyClosed;
                    link = new PartyLinkVM();
                    Attach(top, "EliteParty", link, false);
                }
                if (key) link?.ExecuteRequest();
                return;
            }
            if (!(state is MapState) || !(top is MapScreen map)) { requested = false; return; }
            if (workshop != null)
            {
                if (!Ready(map)) { Detach(); return; }
                if (key || Input.IsKeyPressed(InputKey.Escape)) workshop.ExecuteClose();
                workshop.Flush();
                if (workshop.Closed) Detach();
                return;
            }
            if (!key && !requested) return;
            if (!Ready(map))
            {
                if (key) Message("请先返回空闲的战役大地图");
                if (map.IsReady) requested = false;
                return;
            }
            requested = false;
            string reason = failure ?? (behavior == null ? "战役尚未准备好" : behavior.Guard());
            if (reason != null) { Message(reason); return; }
            Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
            workshop = new WorkshopVM(behavior);
            Attach(top, "EliteWorkshop", workshop, true);
        }

        // The vanilla party screen edits a temporary roster. Only open the editor after
        // Done commits that roster. Cancel, reset or an unrelated screen never spends gold.
        private void PartyClosed(PartyBase left, TaleWorlds.CampaignSystem.Roster.TroopRoster lm,
            TaleWorlds.CampaignSystem.Roster.TroopRoster lp, PartyBase right,
            TaleWorlds.CampaignSystem.Roster.TroopRoster rm, TaleWorlds.CampaignSystem.Roster.TroopRoster rp, bool cancelled)
        {
            requested = !cancelled && link?.Requested == true && right == MobileParty.MainParty?.Party;
        }

        private void Attach(ScreenBase top, string prefab, ViewModel vm, bool modal)
        {
            host = top;
            if (!UIResourceManager.GetSpriteCategory("ui_encyclopedia").IsLoaded)
                art = UIResourceManager.LoadSpriteCategory("ui_encyclopedia");
            layer = new GauntletLayer("CustomEliteTroops", 4050);
            movie = layer.LoadMovie(prefab, vm);
            if (movie == null) throw new InvalidOperationException("无法加载 " + prefab);
            layer.IsFocusLayer = modal;
            layer.InputRestrictions.SetInputRestrictions(true, modal ? InputUsageMask.All : InputUsageMask.MouseButtons);
            host.AddLayer(layer);
            if (modal) ScreenManager.TrySetFocus(layer);
        }

        private void Detach()
        {
            var old = layer;
            layer = null;
            if (logic != null) logic.PartyScreenClosedEvent -= PartyClosed;
            logic = null;
            try
            {
                if (old != null && !old.IsFinalized)
                {
                    old.InputRestrictions.ResetInputRestrictions();
                    if (old.IsFocusLayer) { old.IsFocusLayer = false; ScreenManager.TryLoseFocus(old); }
                    if (movie != null) old.ReleaseMovie(movie);
                }
            }
            catch (Exception e) { Message("释放界面 · " + e.Message); }
            finally
            {
                try
                {
                    if (old != null && host != null && !host.IsFinalized && host.HasLayer(old)) host.RemoveLayer(old);
                    workshop?.OnFinalize();
                    link?.OnFinalize();
                    if (art != null && (host as MapScreen)?.EncyclopediaScreenManager?.IsEncyclopediaOpen != true)
                        art.Unload();
                }
                catch (Exception e) { Message("清理界面 · " + e.Message); }
                movie = null; host = null; art = null; workshop = null; link = null;
            }
        }
    }
}
