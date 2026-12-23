using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace RoyalAuthority
{
    public sealed partial class Authority : IPanelSource
    {
        string IPanelSource.Resources => $"第纳尔 {Hero.MainHero.Gold:N0}   影响力 {Clan.PlayerClan.Influence:N0}";
        internal void Perform(Action action) => Safe(action);

        IEnumerable<Record> IPanelSource.List(Section section, int sort, bool cooling)
        {
            switch (section)
            {
                case Section.Patrol:
                    foreach (var row in PatrolRows()) yield return row;
                    break;
                case Section.Marriage:
                    foreach (var row in MarriageRows()) yield return row;
                    break;
                case Section.Command:
                    var data = new Intel();
                    foreach (var order in orders.Where(o => o.Army?.LeaderParty?.IsActive == true && o.Army.LeaderParty.Army == o.Army))
                    {
                        var entry = data.Force(order.Army);
                        entry.Summary = "攻城 · " + order.Target.Name;
                        yield return entry;
                    }
                    foreach (var p in MobileParty.All.Where(Commander).OrderByDescending(x => x.MemberRoster.TotalManCount))
                    {
                        var payer = p.LeaderHero.Clan;
                        yield return new Record {
                            Title = $"{p.LeaderHero.Name}", Summary = $"可委任 · {p.MemberRoster.TotalManCount} 人", Tags = $"{payer.Name}",
                            Subtitle = $"{payer.Name}", Primary = "选择攻城目标", First = () => Target(s => Muster(p, s)),
                            Facts = new[] { ("兵力", $"{p.MemberRoster.TotalManCount} 人"), ("所在位置", data.PartyAt(p).Label),
                                ("付费家族", $"{payer.Name}"), ("可用影响力", $"{payer.Influence:0.#}") },
                            Hint = "选择目标和应召部队后核对费用。影响力由统帅家族支付。"
                        };
                    }
                    break;
                case Section.Contracts:
                    foreach (var clan in Clan.All.Where(Company).OrderBy(c => HireBlock(c) != null).ThenBy(c => c.Name.ToString()))
                    {
                        var reason = HireBlock(clan);
                        var employer = clan.Kingdom?.Name?.ToString() ?? "未受雇";
                        yield return new Record {
                            Title = $"{clan.Name}", Summary = employer, Tags = $"{clan.Leader?.Name}",
                            Subtitle = "雇佣军家族", Primary = "远程签约", First = reason == null ? (Action)(() => Contract(clan)) : null,
                            Hint = reason ?? "签约后将结束原合同。确认前不会更换雇主。",
                            Facts = new[] { ("族长", $"{clan.Leader?.Name}"), ("当前雇主", employer),
                                ("部队数", $"{clan.WarPartyComponents.Count} 支"),
                                ("报酬系数", reason == null ? $"{Rate(clan)} 第纳尔 / 影响力" : "暂无报价") }
                        };
                    }
                    break;
                case Section.Intrigue:
                    foreach (var offer in Targets(sort, cooling)) yield return offer;
                    break;
                case Section.Families:
                    foreach (var clan in Clan.All.Where(Controls).OrderByDescending(c => c == Clan.PlayerClan))
                    {
                        var filter = Rules.For(clan.StringId);
                        yield return new Record {
                            Title = $"{clan.Name}", Summary = filter.Description, Subtitle = clan == Clan.PlayerClan ? "本家" : "封臣家族",
                            Primary = "调整招兵规则", First = () => Edit(clan), Tags = $"{clan.Leader?.Name}",
                            Facts = new[] { ("族长", $"{clan.Leader?.Name}"), ("禁止土匪", filter.NoBandits ? "是" : "否"),
                                ("最低等级", filter.Minimum == 0 ? "不限" : filter.Minimum + " 级") },
                            Hint = "只影响该家族今后自动招募的士兵。"
                        };
                    }
                    break;
                case Section.Settings:
                    yield return new Record {
                        Title = "授地候选优先", Summary = Rules.Candidate ? "已开启" : "已关闭",
                        Subtitle = "本家在合格候选中排第一，仍需投票。",
                        Primary = Rules.Candidate ? "关闭优先" : "开启优先",
                        First = () => { Rules.Candidate = !Rules.Candidate; Notice(Rules.Candidate ? "已开启授地候选优先。" : "授地已恢复原版。"); },
                        Hint = "设置随当前战役保存。"
                    };
                    break;
            }
        }

        void IPanelSource.Decorate(Record row)
        {
            if (row.Subject is Settlement site)
            {
                if (EnemyFort(site) && !site.IsUnderSiege && Realm != null && !Clan.PlayerClan.IsUnderMercenaryService)
                { row.Secondary = "委任攻城"; row.Second = () => Attack(site); }
                if (!site.IsTown) return;
                var reason = Blocked(site);
                row.Hint = reason ?? Estimate(site).Summary;
                if (reason == null) { row.Primary = "资助叛乱"; row.First = () => Offer(site); }
            }
            else if (row.Subject is Hero hero)
            {
                var clan = hero.Clan;
                if (Controls(clan)) { row.Primary = "家族招兵规则"; row.First = () => Edit(clan); }
                else if (Company(clan) && HireBlock(clan) == null)
                { row.Primary = "远程签约"; row.First = () => Contract(clan); }
                var party = hero.PartyBelongedTo;
                if (Commander(party) && party.LeaderHero == hero)
                { row.Secondary = "委任攻城"; row.Second = () => Target(s => Muster(party, s)); }
            }
            else if (row.Subject is Army army)
            {
                var order = orders.FirstOrDefault(o => o.Army == army);
                if (!CanDirect(army)) return;
                row.Primary = order == null ? "指定攻城目标" : "更改目标";
                row.First = () => Target(s => Retarget(army, s));
                if (order != null)
                {
                    row.Secondary = "撤回军令";
                    row.Second = () => Recall(order);
                    row.Hint = $"进攻 {order.Target.Name}，剩余 {Math.Max(0, (order.Deadline - CampaignTime.Now.ToHours) / 24):0.#} 天。";
                }
            }
        }

        private static bool CanDirect(Army army)
        {
            var p = army?.LeaderParty;
            return p?.LeaderHero != null && p.Army == army && !p.IsMainParty && p.IsActive && !army.IsDispersing &&
                p.LeaderHero.Clan?.Kingdom == Realm && Realm != null && Controls(p.LeaderHero.Clan) &&
                p.MapEvent == null && p.SiegeEvent == null && army.ArmyType == Army.ArmyTypes.Besieger;
        }

        private void Retarget(Army army, Settlement site)
        {
            Confirm("指定攻城目标", $"命令 {army.Name} 进攻 {site.Name}？原有军令将被替换，不重复扣除征召费用。", () => {
                if (!CanDirect(army) || !EnemyFort(site) || site.IsUnderSiege) { Notice("军团或目标状态已改变。"); return; }
                orders.RemoveAll(o => o.Army == army);
                orders.Add(new Order { Army = army, Target = site, Deadline = CampaignTime.Now.ToHours + 24 * 14 });
                Notice("新军令已下达。");
            });
        }
    }
}
