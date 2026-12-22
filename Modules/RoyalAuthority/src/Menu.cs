using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Library;

namespace RoyalAuthority
{
    public sealed partial class Authority
    {
        internal static void Notice(string message) =>
            InformationManager.DisplayMessage(new InformationMessage("【王权与军令】" + message));

        private void Safe(Action action)
        {
            if (Current != this || Campaign.Current.SaveHandler?.IsSaving != false || MBSaveLoad.IsUpdatingGameVersion)
            { Notice("战局已变或正在存档，请稍后重新打开。"); return; }
            try { action(); }
            catch (Exception ex) { Notice("操作中断，请核对游戏状态再存档。 " + ex.GetBaseException().Message); }
        }

        private static InquiryElement Row(object id, string label, Clan clan = null, string blocked = null) =>
            new InquiryElement(id, label, clan?.Banner == null ? null : new BannerImageIdentifier(clan.Banner),
                blocked == null, blocked ?? label);

        private void Choose(string title, string help, IEnumerable<InquiryElement> source, Action<object> next)
        {
            var rows = source.ToList();
            if (rows.Count == 0) { Notice("没有可选项目。 " + help); return; }
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(title, help, rows,
                true, 1, 1, "继续", "取消", selected => Safe(() => {
                    if (selected?.Count == 1) next(selected[0].Identifier);
                }), _ => {}, isSeachAvailable: rows.Count > 8), true);
        }

        private void Confirm(string title, string message, Action change)
        {
            bool confirmed = false;
            InformationManager.ShowInquiry(new InquiryData(title, message, true, true, "确认", "取消", () => {
                if (!confirmed) { confirmed = true; Safe(change); }
            }, () => {}), true);
        }

        internal void Open() => Safe(Menu);

        private void Menu()
        {
            string armyBlock = Realm == null || Clan.PlayerClan.IsUnderMercenaryService ? "需要在王国担任君主或封臣" : null;
            Choose("王权与军令", "选择要处理的事务。设置随本次战役保存。", new[] {
                Row(0, "授地候选优先    " + (Rules.Candidate ? "已开启" : "已关闭")),
                Row(1, "远程招募雇佣军", null, Ruler ? null : "需要是本国君主"),
                Row(2, "委任统帅攻城", null, armyBlock),
                Row(3, $"查看与撤回军令    {orders.Count} 道", null, orders.Count == 0 ? "暂无军令" : null),
                Row(4, "家族招兵规则")
            }, option => {
                switch ((int)option)
                {
                    case 0:
                        Rules.Candidate = !Rules.Candidate;
                        Notice(Rules.Candidate ? "本家将优先入选新授地投票，仍需正常表决。" : "授地候选已恢复原版。");
                        Menu(); break;
                    case 1: Companies(); break;
                    case 2: Commanders(); break;
                    case 3: Recall(); break;
                    case 4: Families(); break;
                }
            });
        }

        private void Companies()
        {
            if (!Ruler) return;
            var options = Clan.All.Where(Company).OrderBy(c => HireBlock(c) != null).ThenBy(c => c.Name.ToString())
                .Select(c => Row(c, $"{c.Name}  ·  {c.Kingdom?.Name?.ToString() ?? "未受雇"}", c, HireBlock(c)));
            Choose("雇佣军家族", "右侧为当前雇主。可直接转签非敌对雇佣军，停用项悬停查看原因。", options, item => {
                var clan = (Clan)item;
                var block = HireBlock(clan);
                if (block != null) { Notice(block); return; }
                var employer = clan.Kingdom;
                var destination = Realm;
                int rate = Rate(clan);
                if (rate <= 0) { Notice("未获得有效的雇佣报价。"); return; }
                Confirm("确认签约", $"{clan.Name} 将为 {destination.Name} 效力。原版报酬为每点影响力 {rate} 第纳尔。" +
                    (employer == null ? "" : $" 与 {employer.Name} 的旧合同将结束。"),
                    () => Hire(clan, employer, destination, rate));
            });
        }

        private void Commanders()
        {
            var options = MobileParty.All.Where(Commander).OrderByDescending(p => p.MemberRoster.TotalManCount)
                .Select(p => Row(p, $"{p.LeaderHero.Name} · {p.LeaderHero.Clan.Name} · {p.MemberRoster.TotalManCount} 人", p.LeaderHero.Clan));
            Choose("委任统帅", "选择已有独立部队的本家成员或直属封臣。影响力由统帅家族承担。", options, item => {
                var leader = (MobileParty)item;
                var forts = Settlement.All.Where(s => EnemyFort(s) && !s.IsUnderSiege)
                    .OrderBy(s => s.Name.ToString()).Select(s => Row(s, $"{s.Name} · {s.MapFaction.Name}", s.OwnerClan));
                Choose("进攻目标", "选择尚未被围攻的敌国城镇或城堡。", forts, site => Muster(leader, (Settlement)site));
            });
        }

        private void Muster(MobileParty leader, Settlement target)
        {
            if (!Commander(leader)) { Notice("统帅已不可用。"); return; }
            var payer = leader.LeaderHero.Clan;
            var roster = MobileParty.All.Where(p => Available(p, leader)).OrderByDescending(p => p.MemberRoster.TotalManCount)
                .Select(p => Row(p, $"{p.LeaderHero.Name} · {p.MemberRoster.TotalManCount} 人 · 影响力 {Cost(leader, p)}", p.LeaderHero.Clan)).ToList();
            if (roster.Count == 0) { Notice("没有可征召的其他领主部队。"); return; }
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData("征召部队",
                $"{leader.LeaderHero.Name} 率领 {leader.MemberRoster.TotalManCount} 人。{payer.Name} 可用影响力 {payer.Influence:0.#}。可多选。",
                roster, true, 1, roster.Count, "核对军令", "取消", selected => Safe(() => {
                    var parties = selected.Select(i => (MobileParty)i.Identifier).Distinct().ToList();
                    if (parties.Count == 0 || !Commander(leader) || parties.Any(p => !Available(p, leader))) return;
                    var costs = parties.Select(p => Cost(leader, p)).ToList();
                    int quote = costs.Sum();
                    if (!Rules.Affordable(payer.Influence, costs)) { Notice($"{payer.Name} 需要 {quote} 影响力，当前不足。"); return; }
                    int size = leader.MemberRoster.TotalManCount + parties.Sum(p => p.MemberRoster.TotalManCount);
                    Confirm("颁布攻城令", $"统帅 {leader.LeaderHero.Name}，共 {parties.Count + 1} 支部队、{size} 人。集结后进攻 {target.Name}。预计由 {payer.Name} 支付 {quote} 影响力。军令最长跟进 14 天，交战后由原版接管。",
                        () => Mobilize(leader, payer, parties, target, quote));
                }), _ => {}, isSeachAvailable: roster.Count > 8), true);
        }

        private void Recall()
        {
            Choose("撤回军令", "停止持续指派目标。原版将接管军团，已消耗的影响力不退还。",
                orders.Select(o => Row(o, $"{o.Army.LeaderParty?.LeaderHero?.Name} · {o.Target.Name}")), item => {
                    var order = (Order)item;
                    Confirm("撤回军令", $"停止向 {order.Target.Name} 进军并交还指挥权？", () => {
                        if (!orders.Remove(order)) return;
                        var p = order.Army.LeaderParty;
                        if (p?.Army == order.Army && p.LeaderHero != null && Controls(p.LeaderHero.Clan) &&
                            p.MapEvent == null && p.SiegeEvent == null && order.Army.AiBehaviorObject == order.Target)
                            order.Army.FinishArmyObjective();
                        Notice("已撤回军令。");
                    });
                });
        }

        private void Families()
        {
            Choose("家族招兵规则", "仅管理本家与直属封臣的领主部队。手动招兵和现有士兵不变。",
                Clan.All.Where(Controls).OrderByDescending(c => c == Clan.PlayerClan)
                    .Select(c => Row(c, $"{c.Name} · {Rules.For(c.StringId).Description}", c)), c => Edit((Clan)c));
        }

        private void Edit(Clan clan)
        {
            if (!Controls(clan)) return;
            var rule = Rules.For(clan.StringId);
            Choose(clan.Name.ToString(), rule.Description + "。门槛过高时可能长期招不到兵。", new[] {
                Row(0, "禁止招募土匪    " + (rule.NoBandits ? "已开启" : "已关闭")),
                Row(1, "最低兵种等级    " + (rule.Minimum == 0 ? "不限" : rule.Minimum + " 级")),
                Row(2, "恢复该家族原版招兵"), Row(3, "返回家族列表")
            }, option => {
                if (!Controls(clan)) return;
                switch ((int)option)
                {
                    case 0: rule.NoBandits = !rule.NoBandits; SaveRule(clan, rule); break;
                    case 1:
                        Choose("最低兵种等级", "包含所选等级，禁止土匪的设置独立生效。",
                            Enumerable.Range(0, 7).Select(i => Row(i, i == 0 ? "不限等级" : $"{i} 级及以上")), level => {
                                rule.Minimum = (int)level;
                                SaveRule(clan, rule);
                            }); break;
                    case 2: SaveRule(clan, new Recruiting()); break;
                    case 3: Families(); break;
                }
            });
        }

        private void SaveRule(Clan clan, Recruiting rule)
        {
            if (!Controls(clan)) return;
            if (rule.Active) Rules.Clans[clan.StringId] = rule;
            else Rules.Clans.Remove(clan.StringId);
            Edit(clan);
        }
    }
}
