using System;
using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

[assembly: System.Reflection.AssemblyVersion("0.1.0.0")]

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
            if (!Compatibility.Matches()) { failure = "仅支持正式版 v1.5.7.125802。"; return; }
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

        protected override void OnApplicationTick(float dt)
        {
            if (!Input.IsKeyDown(InputKey.LeftControl) || !Input.IsKeyPressed(InputKey.F9)) return;
            if (!(Game.Current?.GameStateManager.ActiveState is MapState) || Campaign.Current == null ||
                !(ScreenManager.TopScreen is MapScreen map) || !map.IsReady || map.IsEscapeMenuOpened ||
                map.IsInMenu || map.IsInBattleSimulation || map.IsMapIncidentActive || map.IsInArmyManagement ||
                map.IsInTownManagement || map.IsInRecruitment || map.IsInCampaignOptions ||
                map.IsMarriageOfferPopupActive || map.IsHeirSelectionPopupActive || PlayerEncounter.IsActive ||
                map.EncyclopediaScreenManager?.IsEncyclopediaOpen == true ||
                Campaign.Current.TimeControlModeLock || InformationManager.IsAnyInquiryActive()) return;
            if (failure != null) { Authority.Notice(failure); return; }
            Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
            Authority.Current?.Open();
        }
    }
}
