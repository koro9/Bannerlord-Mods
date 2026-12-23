using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace RoyalAuthority
{
    public sealed partial class Authority : CampaignBehaviorBase
    {
        internal static Authority Current => Campaign.Current?.GetCampaignBehavior<Authority>();
        internal readonly Rules Rules = new Rules();
        private static Kingdom Realm => Clan.PlayerClan?.Kingdom;
        private static bool Ruler => Realm != null && Realm.RulingClan == Clan.PlayerClan && Clan.PlayerClan.Leader == Hero.MainHero;
        internal static bool Controls(Clan clan) => clan != null && !clan.IsEliminated &&
            (clan == Clan.PlayerClan || (Ruler && clan.Kingdom == Realm && !clan.IsUnderMercenaryService && clan.IsNoble));

        private sealed class Order
        {
            internal Army Army;
            internal Settlement Target;
            internal double Deadline;
        }
        private readonly List<Order> orders = new List<Order>();

        public override void RegisterEvents()
        {
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, Advance);
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, AdvancePatrols);
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, AddMarriageLines);
            CampaignEvents.ConversationEnded.AddNonSerializedListener(this, _ => pendingMatch = null);
        }

        public override void SyncData(IDataStore data)
        {
            SyncRebellions(data);
            SyncPatrols(data);
            data.SyncData("ra_candidate", ref Rules.Candidate);
            string filters = Rules.Encode();
            data.SyncData("ra_filters", ref filters);
            if (data.IsLoading) Rules.Decode(filters);
            // Save only native references. A disbanded army must never transfer an order to a new army.
            if (data.IsLoading) orders.Clear();
            int count = orders.Count;
            data.SyncData("ra_count", ref count);
            for (int i = 0; i < count; ++i)
            {
                var order = data.IsLoading ? new Order() : orders[i];
                data.SyncData("ra_army_" + i, ref order.Army);
                data.SyncData("ra_target_" + i, ref order.Target);
                data.SyncData("ra_deadline_" + i, ref order.Deadline);
                if (data.IsLoading && order.Army != null && order.Target != null) orders.Add(order);
            }
        }

        private static bool Company(Clan c) => c != null && c != Clan.PlayerClan && !c.IsEliminated &&
            !c.IsBanditFaction && !c.IsRebelClan && (c.IsMinorFaction || c.IsClanTypeMercenary || c.IsUnderMercenaryService);

        private static string HireBlock(Clan c)
        {
            if (!Ruler) return "只有本国君主可签约";
            if (!Company(c) || c.Leader == null || !c.Leader.IsAlive) return "家族或族长已失效";
            return Rules.HireBlock(c.Kingdom == Realm, FactionManager.IsAtWarAgainstFaction(Realm, c.MapFaction),
                c.Kingdom != null, c.IsUnderMercenaryService, c.WarPartyComponents.Any(w =>
                    w.MobileParty != null && (w.MobileParty.MapEvent != null || w.MobileParty.SiegeEvent != null || w.MobileParty.Army != null)));
        }

        private static int Rate(Clan clan) =>
            Campaign.Current.Models.MinorFactionsModel.GetMercenaryAwardFactorToJoinKingdom(clan, Realm, false);

        private static void Hire(Clan company, Kingdom employer, Kingdom destination, int rate)
        {
            string reason = HireBlock(company);
            if (reason != null) { Notice(reason); return; }
            if (Realm != destination || company.Kingdom != employer || Rate(company) != rate)
            { Notice("雇主或报价已改变，请重新选择。"); return; }
            // StartMercenaryServiceAction handles the old contract. Do not dismiss the clan separately.
            ChangeKingdomAction.ApplyByJoinFactionAsMercenary(company, Realm, default(CampaignTime), rate, true);
            Notice(company.Kingdom == destination && company.IsUnderMercenaryService ?
                $"{company.Name} 已受雇于 {destination.Name}。" : "未能签约，请检查王国状态。");
        }

        private static bool Free(MobileParty p) => p != null && p.IsActive && p.IsLordParty && !p.IsMainParty &&
            p.LeaderHero != null && p.LeaderHero.IsActive && p.LeaderHero.PartyBelongedTo == p &&
            p.LeaderHero.Clan != null && p.LeaderHero.Clan.Kingdom == Realm && !p.LeaderHero.Clan.IsUnderMercenaryService &&
            !p.IsDisbanding && !p.IsDisorganized && !p.IsInRaftState && !p.IsCurrentlyAtSea && p.Army == null &&
            p.MapEvent == null && p.SiegeEvent == null && p.CurrentSettlement?.IsUnderSiege != true &&
            !p.Ai.DoNotMakeNewDecisions && p.MemberRoster.TotalManCount > 0;

        private static bool Commander(MobileParty leader) => Realm != null && Free(leader) && Controls(leader.LeaderHero.Clan);
        private static bool Available(MobileParty p, MobileParty leader)
        {
            if (p == leader || !Free(p) || p.LeaderHero == Realm.Leader) return false;
            var model = Campaign.Current.Models.ArmyManagementCalculationModel;
            // The vanilla player picker measures from MainParty. This army gathers at its own leader.
            return model.GetPartySizeScore(p) >= model.AIMobilePartySizeRatioToCallToArmy &&
                p.GetNumDaysForFoodToLast() >= model.MinimumNeededFoodInDaysToCallToArmy &&
                Helpers.DistanceHelper.FindClosestDistanceFromMobilePartyToMobileParty(leader, p, leader.NavigationCapability)
                    <= model.MaximumDistanceToCallToArmy;
        }
        private static bool EnemyFort(Settlement target) => Realm != null && target != null && target.IsFortification &&
            target.MapFaction != null && target.MapFaction != Realm && FactionManager.IsAtWarAgainstFaction(Realm, target.MapFaction);
        private static int Cost(MobileParty leader, MobileParty other) =>
            Campaign.Current.Models.ArmyManagementCalculationModel.CalculatePartyInfluenceCost(leader, other);

        private void Mobilize(MobileParty leader, Clan payer, List<MobileParty> parties, Settlement target, int quote)
        {
            if (!Commander(leader) || leader.LeaderHero.Clan != payer || !EnemyFort(target) || target.IsUnderSiege ||
                parties.Count == 0 || parties.Distinct().Count() != parties.Count || parties.Any(p => !Available(p, leader)))
            { Notice("统帅、应召部队或目标已改变，请重新选择。"); return; }
            var costs = parties.Select(p => Cost(leader, p)).ToList();
            if (!Rules.Affordable(payer.Influence, costs) || costs.Sum() != quote)
            { Notice("影响力不足或征召费用已变动，请重新选择。"); return; }

            float before = payer.Influence;
            var armyParties = new MBList<MobileParty>();
            foreach (var party in parties) armyParties.Add(party);
            // Army.OnAddPartyInternal charges the AI commander's clan. Never debit the player here.
            Realm.CreateArmy(leader.LeaderHero, target, Army.ArmyTypes.Besieger, armyParties);
            var army = leader.Army;
            if (army?.LeaderParty != leader) { Notice("原版未能创建军团。"); return; }
            orders.Add(new Order { Army = army, Target = target, Deadline = CampaignTime.Now.ToHours + 24 * 14 });
            Notice($"{leader.LeaderHero.Name} 已组军，目标 {target.Name}。{payer.Name} 消耗影响力 {before - payer.Influence:0.#}。");
        }

        private void Advance()
        {
            for (int i = orders.Count - 1; i >= 0; i--)
            {
                var order = orders[i];
                try
                {
                    var army = order.Army;
                    var p = army?.LeaderParty;
                    if (p == null || !p.IsActive || p.Army != army || army.IsDispersing || p.IsMainParty ||
                        p.LeaderHero == null || !Controls(p.LeaderHero.Clan) || p.LeaderHero.Clan.Kingdom != Realm ||
                        !EnemyFort(order.Target) || order.Deadline <= CampaignTime.Now.ToHours ||
                        p.SiegeEvent != null || order.Target.IsUnderSiege)
                    {
                        orders.RemoveAt(i);
                        continue;
                    }
                    if (p.MapEvent != null || army.IsWaitingForArmyMembers() || p.IsDisorganized ||
                        p.Ai.DoNotMakeNewDecisions || p.IsInRaftState || p.GetNumDaysForFoodToLast() < 1) continue;
                    if (army.AiBehaviorObject != order.Target) army.AiBehaviorObject = order.Target;
                    if (p.TargetSettlement != order.Target || p.DefaultBehavior != AiBehavior.BesiegeSettlement)
                        p.SetMoveBesiegeSettlement(order.Target, p.NavigationCapability);
                }
                catch (Exception ex)
                {
                    orders.RemoveAt(i);
                    Notice("已停止跟进这道军令 · " + ex.GetType().Name);
                }
            }
        }
    }
}
