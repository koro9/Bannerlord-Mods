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
        private sealed class Patrol
        {
            internal MobileParty Party;
            internal Hero Leader;
            internal Clan Clan, Issuer;
            internal Kingdom Kingdom;
            internal Settlement Fort;
            internal double End, Started;
            internal string Status = "等待巡防";
            internal string Remaining => End == 0 ? "长期" :
                $"剩余 {Math.Max(0, Math.Ceiling((End - CampaignTime.Now.ToHours) / 24))} 天";
        }

        private readonly List<Patrol> patrols = new List<Patrol>();

        private void SyncPatrols(IDataStore data)
        {
            if (data.IsLoading) patrols.Clear();
            int count = patrols.Count;
            data.SyncData("ra_patrol_count", ref count);
            for (int i = 0; i < count; i++)
            {
                string key = "ra_patrol_" + i + "_";
                var o = data.IsLoading ? new Patrol() : patrols[i];
                data.SyncData(key + "party", ref o.Party);
                data.SyncData(key + "leader", ref o.Leader);
                data.SyncData(key + "clan", ref o.Clan);
                data.SyncData(key + "issuer", ref o.Issuer);
                data.SyncData(key + "realm", ref o.Kingdom);
                data.SyncData(key + "fort", ref o.Fort);
                data.SyncData(key + "start", ref o.Started);
                data.SyncData(key + "end", ref o.End);
                if (data.IsLoading && o.Party != null && o.Leader != null && o.Clan != null &&
                    o.Fort != null && o.Issuer != null && !patrols.Any(x => x.Party == o.Party)) patrols.Add(o);
            }
        }

        private static bool Home(Settlement fort) => fort != null && (fort.IsTown || fort.IsCastle) &&
            (Realm != null ? fort.MapFaction == Realm : fort.OwnerClan == Clan.PlayerClan);
        private bool CanAssign(MobileParty p) => Free(p) && Controls(p.LeaderHero.Clan) && !p.Ai.IsDisabled &&
            p.HasLandNavigationCapability && p.GetNumDaysForFoodToLast() >= 1 && !patrols.Any(o => o.Party == p);
        private static int PatrolPrice(MobileParty p, int days)
        {
            bool family = p.LeaderHero.Clan == Clan.PlayerClan;
            return PatrolRules.Quote(family, days, family ? 0 : Cost(MobileParty.MainParty, p));
        }

        private IEnumerable<Record> PatrolRows()
        {
            var data = new Intel();
            foreach (var order in patrols)
            {
                var party = order.Party;
                yield return new Record {
                    Title = $"巡防 · {order.Leader.Name}", Summary = $"{order.Fort.Name} · {order.Remaining}",
                    Subtitle = order.Status, Tags = $"{order.Clan.Name} {order.Status}",
                    Facts = new[] { ("驻防区域", $"{order.Fort.Name}"), ("所属家族", $"{order.Clan.Name}"),
                        ("剩余期限", order.Remaining), ("军令进度", order.Status),
                        ("当前兵力", party.IsActive ? $"{party.MemberRoster.TotalManCount} 人" : "已解散"),
                        ("当前位置", party.IsActive ? data.PartyAt(party).Label : "未知") },
                    Primary = "撤销巡防", First = () => Confirm("撤销巡防", $"结束 {order.Leader.Name} 在 {order.Fort.Name} 的巡防？已付影响力不退还。",
                        () => EndPatrol(order)), Hint = "撤销后部队交回原版 AI，正在进行的战斗不会中断。"
                };
            }
            foreach (var fort in data.Forts.Where(Home).OrderByDescending(s => s.BoundVillages.Any(v => v.Settlement.IsUnderRaid))
                .ThenBy(s => s.Name.ToString()))
            {
                var villages = fort.BoundVillages.Select(v => v.Settlement).ToList();
                var active = patrols.Where(o => o.Fort == fort).ToList();
                string names = string.Join("、", villages.Select(v => v.Name));
                yield return new Record {
                    Title = $"{fort.Name}", Summary = $"{(fort.IsCastle ? "城堡" : "城镇")} · {active.Count} 支巡防" +
                        (villages.Any(v => v.IsUnderRaid) ? " · 遭劫掠" : ""),
                    Subtitle = $"{fort.OwnerClan?.Name}", Tags = names,
                    Facts = new[] { ("附属村庄", names), ("正在遭劫", $"{villages.Count(v => v.IsUnderRaid)} 个村庄"),
                        ("巡防队伍", $"{active.Count} 支"), ("本家部队", "免费 · 可长期"),
                        ("封臣部队", Ruler ? "按期限收取影响力" : "仅君主可调遣") },
                    Primary = "派遣巡防", First = () => ChoosePatrol(fort),
                    Hint = "部队独立行动，优先救援遭劫村庄，再清剿附近匪帮。缺粮、遇强敌时优先自保。"
                };
            }
        }

        private void ChoosePatrol(Settlement fort)
        {
            if (!Home(fort)) { Notice("领地归属已改变。"); return; }
            var parties = MobileParty.All.Where(CanAssign).OrderByDescending(p => p.LeaderHero.Clan == Clan.PlayerClan)
                .ThenByDescending(p => p.MemberRoster.TotalManCount);
            Choose($"巡防 · {fort.Name}", "选择空闲领主部队。本家免费，封臣按原版召集费用和期限计费。",
                parties.Select(p => Row(p, $"{p.LeaderHero.Name} · {p.MemberRoster.TotalManCount} 人 · " +
                    (p.LeaderHero.Clan == Clan.PlayerClan ? "本家免费" : $"{p.LeaderHero.Clan.Name}"), p.LeaderHero.Clan)),
                id => ChooseTerm(fort, (MobileParty)id));
        }

        private void ChooseTerm(Settlement fort, MobileParty p)
        {
            if (!CanAssign(p) || !Home(fort)) { Notice("部队或领地已不可用。"); return; }
            var o = new Patrol { Party = p, Leader = p.LeaderHero, Clan = p.LeaderHero.Clan,
                Issuer = Clan.PlayerClan, Kingdom = Realm, Fort = fort };
            int[] terms = o.Clan == o.Issuer ? new[] { 7, 15, 30, 60, 0 } : new[] { 7, 15, 30, 60 };
            var prices = terms.ToDictionary(d => d, d => PatrolPrice(p, d));
            Choose("巡防期限", "确认后一次扣除影响力。提前撤销不退款。",
                terms.Select(d => Row(d, $"{Term(d)} · {prices[d]} 影响力", null,
                    prices[d] < 0 ? "报价不可用" : prices[d] > 0 && prices[d] > o.Issuer.Influence ? "影响力不足" : null)),
                id => {
                    int days = (int)id;
                    int cost = prices[days];
                    Confirm("下达区域巡防军令", $"{o.Leader.Name} 将巡防 {fort.Name} 及附属村庄，期限 {Term(days)}，消耗 {cost} 影响力。",
                        () => IssuePatrol(o, days, cost));
                });
        }

        private static string Term(int days) => days == 0 ? "长期" : days + " 天";
        private void IssuePatrol(Patrol o, int days, int cost)
        {
            if (!ValidPatrol(o) || !CanAssign(o.Party) || cost < 0 || cost != PatrolPrice(o.Party, days) ||
                (cost > 0 && o.Issuer.Influence < cost))
            { Notice("部队、领地或报价变动，或影响力不足。请重新选择。"); return; }
            o.Started = CampaignTime.Now.ToHours;
            o.End = days == 0 ? 0 : o.Started + 24 * days;
            if (cost > 0) ChangeClanInfluenceAction.Apply(o.Issuer, -cost);
            patrols.Add(o);
            Notice($"{o.Leader.Name} 已受命巡防 {o.Fort.Name}，期限 {Term(days)}。");
        }

        private static bool ValidPatrol(Patrol o) => o.Issuer == Clan.PlayerClan && o.Kingdom == Realm &&
            Home(o.Fort) && Controls(o.Clan) && o.Clan.Kingdom == Realm && !o.Clan.IsUnderMercenaryService &&
            o.Party.IsActive && o.Party.IsLordParty && !o.Party.IsMainParty && !o.Party.IsDisbanding &&
            o.Party.Army == null && o.Leader == o.Party.LeaderHero && o.Leader.PartyBelongedTo == o.Party &&
            o.Leader.IsAlive && !o.Leader.IsPrisoner && o.Leader.Clan == o.Clan &&
            !PatrolRules.Expired(o.End, CampaignTime.Now.ToHours);

        private void EndPatrol(Patrol o)
        {
            if (!patrols.Remove(o)) return;
            var p = o.Party;
            if (p.IsActive && p.Army == null && !p.IsMainParty && p.LeaderHero == o.Leader && p.Ai != null)
                p.Ai.RethinkAtNextHourlyTick = true;
            Notice($"{o.Leader.Name} 在 {o.Fort.Name} 的巡防已结束。");
        }

        private void AdvancePatrols()
        {
            for (int i = patrols.Count - 1; i >= 0; --i)
            {
                var o = patrols[i];
                try
                {
                    if (!ValidPatrol(o)) { EndPatrol(o); continue; }
                    o.Status = DirectPatrol(o);
                }
                catch (Exception e)
                {
                    patrols.Remove(o);
                    Notice("已停止异常巡防 · " + e.GetType().Name);
                }
            }
        }

        private static bool Near(Settlement fort, CampaignVec2 pos) =>
            Place.Valid(pos) && (PatrolRules.InRange(pos.DistanceSquared(fort.Position)) ||
            fort.BoundVillages.Any(v => PatrolRules.InRange(pos.DistanceSquared(v.Settlement.Position))));

        private static bool Reachable(MobileParty p, MobileParty enemy, Settlement raid = null) =>
            enemy != null && enemy.IsActive && enemy != p && enemy.MapFaction != null &&
            (enemy.CurrentSettlement == null || enemy.CurrentSettlement == raid) &&
            (enemy.IsCurrentlyAtSea ? p.HasNavalNavigationCapability :
            p.HasLandNavigationCapability) && FactionManager.IsAtWarAgainstFaction(p.MapFaction, enemy.MapFaction);

        private static string DirectPatrol(Patrol o)
        {
            var p = o.Party;
            if (p.MapEvent != null || p.SiegeEvent != null || p.CurrentSettlement?.IsUnderSiege == true) return "战斗或围城中";
            if (p.IsDisorganized || p.IsInRaftState || p.IsInNavalAutoTravel || p.Ai.IsDisabled ||
                p.Ai.DoNotMakeNewDecisions || MobileParty.IsFleeBehavior(p.ShortTermBehavior) || p.GetNumDaysForFoodToLast() < 1)
            {
                if (!p.Ai.IsDisabled) p.Ai.RethinkAtNextHourlyTick = true;
                return "暂缓 · 自保或补给";
            }
            var fort = o.Fort;
            float own = p.Party.EstimatedStrength;
            foreach (var village in fort.BoundVillages.Select(v => v.Settlement).Where(s => s.IsUnderRaid)
                .OrderBy(s => p.Position.DistanceSquared(s.Position)))
            {
                var raid = village.Party.MapEvent;
                var enemy = raid?.AttackerSide.LeaderParty?.MobileParty;
                if (raid == null || !raid.IsRaid || !Reachable(p, enemy, village) ||
                    !PatrolRules.SafeFight(own, raid.AttackerSide.Parties.Sum(x => x.Party.EstimatedStrength))) continue;
                Engage(p, enemy);
                return $"救援 · {village.Name}";
            }
            if (Near(fort, p.Position))
            {
                var target = Campaign.Current.BanditParties.Where(b => b != null && b.IsActive && b.IsBandit &&
                    b.MapEvent == null && !b.IsBanditBossParty && PatrolRules.InRange(p.Position.DistanceSquared(b.Position)) &&
                    Near(fort, b.Position) && Reachable(p, b) && PatrolRules.SafeFight(own, b.Party.EstimatedStrength))
                    .OrderBy(b => p.Position.DistanceSquared(b.Position)).FirstOrDefault();
                if (target != null)
                {
                    Engage(p, target);
                    return $"清剿 · {target.Name}";
                }
            }
            // Rotate the quiet route, but keep an approaching party headed to the fort first.
            int stop = Near(fort, p.Position) ? (int)(Math.Max(0, CampaignTime.Now.ToHours - o.Started) / 8)
                % (1 + fort.BoundVillages.Count) : 0;
            var center = stop == 0 ? fort : fort.BoundVillages[stop - 1].Settlement;
            if (p.TargetSettlement != center || p.DefaultBehavior != AiBehavior.PatrolAroundPoint)
                p.SetMovePatrolAroundSettlement(center, p.NavigationCapability, false);
            return $"巡逻 · {center.Name}";
        }

        private static void Engage(MobileParty p, MobileParty enemy)
        {
            if (p.TargetParty != enemy || p.DefaultBehavior != AiBehavior.EngageParty)
                p.SetMoveEngageParty(enemy, p.NavigationCapability);
        }
    }
}
