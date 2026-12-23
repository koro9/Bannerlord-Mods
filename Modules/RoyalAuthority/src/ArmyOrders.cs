using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace RoyalAuthority
{
    public sealed partial class Authority
    {
        private sealed class Order
        {
            internal Army Army;
            internal Settlement Target;
            internal double Deadline;
        }
        private readonly List<Order> orders = new List<Order>();

        private static bool CanDisband(Army army)
        {
            var leader = army?.LeaderParty;
            var clan = leader?.LeaderHero?.Clan;
            return Ruler && !Clan.PlayerClan.IsUnderMercenaryService && army?.Kingdom == Realm &&
                clan != null && clan.Kingdom == Realm && leader.IsActive &&
                leader.Army == army && !army.IsDispersing && Realm.Armies.Contains(army);
        }

        private IEnumerable<Record> CommandArmies()
        {
            if (Realm == null) yield break;
            var data = new Intel();
            // Vassals retain access to their existing siege orders, never the disband action.
            var active = orders.Select(o => o.Army).Where(a => a?.LeaderParty?.IsActive == true &&
                a.LeaderParty.Army == a && a.Kingdom == Realm && a.LeaderParty.LeaderHero?.Clan?.Kingdom == Realm &&
                Controls(a.LeaderParty.LeaderHero.Clan));
            foreach (var army in active.Concat(Realm.Armies.Where(CanDisband).OrderByDescending(a => a.TotalManCount)).Distinct())
            {
                var row = data.Force(army);
                var order = orders.FirstOrDefault(o => o.Army == army);
                row.Summary = order != null ? "攻城 · " + order.Target.Name : "已组军 · " + row.Summary;
                yield return row;
            }
        }

        private static bool Engaged(Army army) => army.Parties.Concat(new[] { army.LeaderParty }).Any(p =>
            p == null || p.MapEvent != null || p.SiegeEvent != null || p.CurrentSettlement?.IsUnderSiege == true);

        private void OfferDisband(Record row, Army army)
        {
            row.Disband = null;
            if (!CanDisband(army)) return;
            if (Engaged(army))
            {
                row.Hint = "军团有部队正在交战或围城，暂时无法解散。";
                return;
            }
            var realm = Realm;
            var leader = army.LeaderParty;
            var hero = leader.LeaderHero;
            var clan = hero.Clan;
            bool Valid() => Realm == realm && CanDisband(army) && army.LeaderParty == leader &&
                leader.LeaderHero == hero && hero.Clan == clan && !Engaged(army);
            row.Disband = () => {
                const string changed = "军团状态或指挥权限已改变，未解散。";
                if (!Valid()) { Notice(changed); return; }
                string name = army.Name.ToString();
                Confirm("解散军团", $"确认解散「{name}」？各部队恢复独立行动，相关军令结束。\n不消耗影响力，不降低关系。已付征召费用不退。", () => {
                    if (!Valid()) { Notice(changed); return; }
                    // Native objective completion releases every party without the paid dismissal penalties.
                    DisbandArmyAction.ApplyByObjectiveFinished(army);
                    if (leader.Army == army) { Notice("军团未解散，请重新检查战局。"); return; }
                    orders.RemoveAll(o => o.Army == army);
                    Notice($"「{name}」已解散，各部队恢复独立行动。");
                });
            };
        }
    }
}
