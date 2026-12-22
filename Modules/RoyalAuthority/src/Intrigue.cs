using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace RoyalAuthority
{
    public sealed partial class Authority
    {
        private readonly Cooldowns cooldowns = new Cooldowns();
        private bool applying, interrupted;
        private static double Today => CampaignTime.Now.ToDays;
        private static float AvailableInfluence => Realm == null ? 0 : Math.Max(0, Clan.PlayerClan.Influence);

        private void SyncRebellions(IDataStore data)
        {
            string state = data.IsLoading ? "" : cooldowns.Encode(Today);
            data.SyncData("ra_revolt_expiries", ref state);
            if (data.IsLoading) cooldowns.Decode(state);
        }

        private static Price Estimate(Settlement site) => Price.Quote(site.Culture != site.OwnerClan.Culture,
            site.Culture != site.OwnerClan.Kingdom.Culture, site.Town.Loyalty);

        private static IEnumerable<MobileParty> Residents(Settlement town) =>
            town.Parties.Where(p => p != null && p.IsActive && p.CurrentSettlement == town && p.IsLordParty &&
                p.MapFaction == town.MapFaction);

        private string Blocked(Settlement site)
        {
            if (interrupted || applying) return "策反流程忙碌或已中断。";
            if (site == null || !site.IsTown || site.Town == null) return "仅城镇可以策反。";
            int days = cooldowns.Days(site.StringId, Today);
            if (days > 0) return $"本城策反冷却还剩 {days} 天。";
            var owner = site.OwnerClan;
            if (owner == null || owner == Clan.PlayerClan) return "不可策反自家城镇。";
            if (owner.IsRebelClan || owner.Kingdom == null || owner.Kingdom.IsEliminated) return "叛军或无王国城镇不可策反。";
            if (site.IsUnderSiege || site.Party.SiegeEvent != null || site.Party.MapEvent != null)
                return "围城或交战中不可策反。";
            if (site == Settlement.CurrentSettlement || site == MobileParty.MainParty?.CurrentSettlement)
                return "请先离开目标城镇。";
            if (owner.Culture == null || owner.Kingdom.Culture == null || site.Culture?.RebelliousHeroTemplates == null ||
                !site.Culture.RebelliousHeroTemplates.Any() || site.Town.GarrisonParty == null ||
                Campaign.Current.GetCampaignBehavior<RebellionsCampaignBehavior>() == null)
                return "原版叛乱所需的城镇数据不完整。";
            if (Residents(site).Any(p => p.MapEvent != null || p.SiegeEvent != null || p.IsMainParty ||
                p.AttachedParties.Any(a => a.IsMainParty))) return "暂时无法安全调离驻城部队。";
            return null;
        }

        private IEnumerable<Record> Targets(int sort, bool cooling)
        {
            var sites = Settlement.All.Where(s => s.IsTown && s.Town != null && s.OwnerClan != null);
            if (cooling)
                return sites.Where(s => cooldowns.Days(s.StringId, Today) > 0)
                    .OrderBy(s => cooldowns.Days(s.StringId, Today)).Select(s => new Record {
                        Title = $"{s.Name} · {Intel.Faction(s)}", Summary = $"剩余 {cooldowns.Days(s.StringId, Today)} 天",
                        Subtitle = "冷却中", Hint = "同一城镇两次资助需间隔 30 天。其他城镇不受影响。"
                    });
            var eligible = sites.Where(s => Blocked(s) == null);
            return (sort == 1 ? eligible.OrderBy(s => s.Town.Loyalty) :
                sort == 2 ? eligible.OrderBy(Intel.Faction).ThenBy(s => Estimate(s).Total) :
                eligible.OrderBy(s => Estimate(s).Total)).Select(Dossier);
        }

        private Record Dossier(Settlement site)
        {
            var owner = site.OwnerClan;
            var kingdom = owner.Kingdom;
            var price = Estimate(site);
            bool a = owner.Culture != site.Culture, b = kingdom.Culture != site.Culture;
            string conflict = a && b ? "双重文化冲突" : a || b ? "单重文化冲突" : "文化一致";
            return new Record {
                Title = $"{site.Name} · {kingdom.Name}", Name = $"{site.Name}", Tags = $"{owner.Name} {site.Culture.Name} {conflict}",
                Summary = $"{price.Total:N0} 第纳尔", Subtitle = $"{conflict} · 忠诚度 {site.Town.Loyalty:0.#}",
                Facts = new[] {
                    ("城镇文化", $"{site.Culture.Name}"), ("统治家族", $"{owner.Name}"),
                    ("家族文化", $"{owner.Culture.Name} · {(a ? "冲突" : "一致")}"),
                    ("王国文化", $"{kingdom.Culture.Name} · {(b ? "冲突" : "一致")}"),
                    ("驻军 / 民兵", $"{Intel.Men(site.Town.GarrisonParty)} / {Intel.Militia(site)}"),
                    ("常规费用", $"{price.Gold:N0} 第纳尔"), ("所需影响力", $"{price.Influence} 点")
                },
                Hint = "可用第纳尔补足影响力。叛军独立，资助者保密。",
                Primary = "资助叛乱", First = () => Offer(site)
            };
        }

        private void Offer(Settlement site)
        {
            string reason = Blocked(site);
            if (reason != null) { Notice(reason); return; }
            var owner = site.OwnerClan;
            var kingdom = owner.Kingdom;
            Price quote = Estimate(site);
            var options = new[] { Payment.Standard, Payment.Mixed, Payment.Gold }.Select(mode => {
                var cost = quote.Pay(mode, AvailableInfluence);
                var label = mode == Payment.Standard ? "常规" : mode == Payment.Mixed ? "优先用影响力" : "全额金钱";
                return Row(mode, label + " · " + cost.Amount, null, cost.Fits(Hero.MainHero.Gold, AvailableInfluence) ? null :
                    "第纳尔或影响力不足");
            });
            Choose($"资助 {site.Name} 叛乱", $"每点影响力抵扣 250 第纳尔。可用 {Hero.MainHero.Gold:N0} 第纳尔，{AvailableInfluence:0} 影响力。", options, choice => {
                var mode = (Payment)choice;
                var cost = quote.Pay(mode, AvailableInfluence);
                Confirm("确认发动叛乱", $"支付 {cost.Amount}，立即在 {site.Name} 发动叛乱？{kingdom.Name} 驻城领主将出城。叛军独立，本城冷却 30 天。建议先另存。",
                    () => Revolt(site, owner, kingdom, quote, mode, cost));
            });
        }

        private void Revolt(Settlement site, Clan owner, Kingdom kingdom, Price quoted, Payment mode, Price cost)
        {
            var reason = Blocked(site);
            if (reason != null) { Notice(reason); return; }
            var price = Estimate(site);
            if (site.OwnerClan != owner || owner.Kingdom != kingdom || price.Total != quoted.Total ||
                price.Pay(mode, AvailableInfluence).Influence != cost.Influence || !cost.Fits(Hero.MainHero.Gold, AvailableInfluence))
            { Notice("归属、报价或可用资源已变动，请重新选择。"); return; }

            var behavior = Campaign.Current.GetCampaignBehavior<RebellionsCampaignBehavior>();
            var payer = Hero.MainHero;
            var clan = Clan.PlayerClan;
            // LeaveSettlementAction also moves attached parties. Recheck each before sending it out.
            var residents = Residents(site).OrderByDescending(p => p.Army?.LeaderParty == p).ToArray();
            applying = true;
            try
            {
                foreach (var party in residents)
                    if (party.CurrentSettlement == site) LeaveSettlementAction.ApplyForParty(party);
                if (Residents(site).Any() || site.OwnerClan != owner || site.IsUnderSiege)
                    throw new InvalidOperationException("驻城部队状态发生变化");
                behavior.StartRebellionEvent(site);
                if (site.OwnerClan == owner || site.OwnerClan?.IsRebelClan != true)
                    throw new InvalidOperationException("未确认叛军接管");
                cooldowns.Start(site.StringId, Today);
                payer.ChangeHeroGold(-cost.Gold);
                if (cost.Influence > 0) ChangeClanInfluenceAction.Apply(clan, -cost.Influence);
                Notice($"{site.Name} 已由独立叛军接管，支付 {cost.Amount}。");
            }
            catch (Exception ex)
            {
                interrupted = true;
                Notice("策反中断，原版可能已变更城镇。请勿存档，重载操作前的存档。 " + ex.GetBaseException().Message);
            }
            finally { applying = false; }
        }
    }
}
