using System;
using System.Collections.Generic;
using System.Linq;
using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

[assembly: System.Reflection.AssemblyVersion("0.3.0.0")]

namespace DynastyBranches
{
    public sealed class Entry : MBSubModuleBase
    {
        private WeakReference<Campaign> failed;
        private WeakReference<Campaign> session;

        private string Guard()
        {
            var campaign = Campaign.Current;
            if (campaign == null || session == null || !session.TryGetTarget(out var active) || active != campaign)
                return "当前战局已经改变，请重新打开菜单。";
            if (failed != null && failed.TryGetTarget(out var prior) && prior == campaign)
                return "上次操作异常，请不要保存，直接读回操作前的备份。";
            var v = MBSaveLoad.CurrentVersion;
            return Compatibility.Block(v.ApplicationVersionType == ApplicationVersionType.Release,
                v.Major, v.Minor, v.Revision, v.ChangeSet, CampaignOptions.IsIronmanMode,
                campaign.SaveHandler == null || campaign.SaveHandler.IsSaving, MBSaveLoad.IsUpdatingGameVersion);
        }

        protected override void OnApplicationTick(float dt)
        {
            if (!Input.IsKeyDown(InputKey.LeftControl) || !Input.IsKeyPressed(InputKey.F8)) return;
            Safe(() => {
                if (!(Game.Current?.GameStateManager.ActiveState is MapState) || Campaign.Current == null ||
                    !(ScreenManager.TopScreen is MapScreen map) || !map.IsReady || map.IsEscapeMenuOpened ||
                    map.IsInMenu || map.IsInBattleSimulation || map.IsMapIncidentActive || map.IsInArmyManagement ||
                    map.IsInTownManagement || map.IsInRecruitment || map.IsInCampaignOptions ||
                    map.IsMarriageOfferPopupActive || map.IsHeirSelectionPopupActive || PlayerEncounter.IsActive ||
                    Campaign.Current.TimeControlModeLock || InformationManager.IsAnyInquiryActive()) return;
                session = new WeakReference<Campaign>(Campaign.Current);
                var problem = Guard();
                if (problem != null) { Alert(problem); return; }
                Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
                Menu();
            });
        }

        private static void Safe(Action callback)
        {
            try { callback(); }
            catch (Exception ex) { Message("菜单异常，已中止。 " + ex.GetType().Name + " " + ex.Message); }
        }
        private void Apply(Action change)
        {
            var reason = Guard();
            if (reason != null) { Alert(reason); return; }
            try { change(); }
            catch (Exception ex)
            {
                failed = new WeakReference<Campaign>(Campaign.Current);
                string error = "游戏可能已经写入部分变更。请勿保存，请读回操作前的备份。\n" + ex.GetType().Name + " " + ex.Message;
                Message(error);
                Alert(error);
            }
        }
        private static void Message(string text) => InformationManager.DisplayMessage(new InformationMessage("【宗族分封】" + text));
        private static void Alert(string text) => InformationManager.ShowInquiry(new InquiryData(
            "宗族分封", text, true, false, "知道了", "", () => {}, null), true);
        private void Confirm(string text, Action ok)
        {
            var origin = Campaign.Current;
            bool used = false;
            InformationManager.ShowInquiry(new InquiryData("确认变更", text, true, true, "确认", "取消",
                () => { if (!used && origin == Campaign.Current) { used = true; Safe(ok); } }, () => {}), true);
        }
        private static InquiryElement Row(object id, string text, Banner banner = null, string error = null) =>
            new InquiryElement(id, text, banner == null ? null : new BannerImageIdentifier(banner), error == null, error ?? text);

        private static void Choose<T>(string title, string help, IEnumerable<InquiryElement> options, Action<T> next)
        {
            var rows = options.ToList();
            if (rows.Count == 0) { Alert(help); return; }
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(title, help, rows,
                true, 1, 1, "继续", "取消", selected => Safe(() => {
                    if (selected?.Count == 1 && selected[0].Identifier is T choice) next(choice);
                }), _ => {}, isSeachAvailable: rows.Count > 12), true);
        }
        private static void AskName(Clan existing, string initial, Action<string> next)
        {
            InformationManager.ShowTextInquiry(new TextInquiryData("家族名称", "输入 1 到 24 个字符，可用中文。", true, true,
                "继续", "取消", text => Safe(() => {
                    var error = Branch.ValidateName(text, existing);
                    if (error == null) next(text.Trim()); else Alert(error);
                }), () => {}, textCondition: text => {
                    var error = Branch.ValidateName(text, existing);
                    return Tuple.Create(error == null, error ?? "");
                }, defaultInputText: initial), true);
        }

        private void Menu()
        {
            if (!Branch.Sovereign) { Alert("需由本国君主在大地图上操作。"); return; }
            var branches = Clan.All.Where(Branch.CanEdit).ToList();
            string issue = Branch.CheckPrice();
            var rows = new List<InquiryElement> { Row(0, "册封亲属", Branch.House.Banner, issue),
                Row(2, "册封已招募同伴", null, issue),
                Row(1, "管理分支家族（" + branches.Count + "）", null, branches.Count == 0 ? "本国尚无本模组创建的分支。" : null) };
            Choose<int>("宗族分封 · 测试版", "请先单独备份存档。仅在测试存档中使用。\n" +
                ("亲属与同伴同价：" + Rules.Fee + "，另授一座领地。\n" + (issue ?? "新家族初始关系 100。")), rows, index => {
                if (index != 1) SelectFounder(index == 2);
                else Choose<Clan>("选择分支", "只显示本模组创建且仍效忠本国的家族。",
                    branches.Select(c => Row(c, c.Name.ToString(), c.Banner)), Edit);
            });
        }
        private void SelectFounder(bool companion)
        {
            var candidates = companion ? Branch.House.Companions.Where(Branch.Companion) :
                Branch.House.Heroes.Where(Branch.Relative);
            if (!candidates.Any()) { Alert(companion ? "没有可册封的成年流浪者同伴。" : "没有可册封的成年亲属。"); return; }
            Choose<Hero>(companion ? "选择同伴族长" : "选择亲属族长", "本人和在世配偶须在本家领地待命，不能带队、随队或任总督。悬停查看原因。",
                candidates.OrderBy(h => Branch.Block(h) != null)
                .Select(h => Row(h, h.Name + " · " + (h.CurrentSettlement?.Name?.ToString() ?? "在外"), null, Branch.Block(h))),
                h => Choose<Settlement>("选择封地", "限本家城镇和城堡，须无总督、无围城、无待决归属投票。",
                    Branch.House.Fiefs.Select(f => f.Settlement).Where(Branch.CanGive)
                    .Select(s => Row(s, s.Name.ToString(), s.OwnerClan.Banner)),
                    s => AskName(null, s.Name + "家族", name => Design(new Banner(Branch.House.Banner),
                        banner => SelectRetinue(h, s, name, banner)))));
        }

        private void SelectRetinue(Hero founder, Settlement seat, string name, Banner banner)
        {
            bool wasCompanion = Branch.Companion(founder);
            var people = Branch.Family(founder);
            int adults = people.Count(p => !p.IsChild);
            Choose<bool>("分支随员", $"目前有 {adults} 名成年人、{people.Count - adults} 名未成年子女。\n" +
                "可从酒馆流浪者模板随机生成两名成年贵族。只在最终确认后抽取，不占你的同伴名额。",
                new[] { Row(false, "不额外招募"), Row(true, "额外加入 2 名随机 NPC（不加价）") }, add => {
                    var detail = add ? "随机新增 2 名成年贵族" : "不额外招募";
                    Confirm("新家族　" + name + "\n族长　" + founder.Name + "\n封地　" + seat.Name +
                        "\n迁入成员　" + string.Join("、", people.Select(x => x.Name.ToString())) +
                        "\n随员　" + detail + "\n费用　" + Rules.Fee + "\n初始关系 100。确认前请确保有独立备份。",
                        () => {
                            var reason = Guard() ?? Branch.CheckPrice() ?? Branch.Block(founder);
                            if (wasCompanion != Branch.Companion(founder)) reason = "候选人身份已改变，请重新选择。";
                            if (reason != null) { Alert(reason); return; }
                            Retinue plan = null;
                            if (add)
                            {
                                try { plan = Retinue.Draw(); }
                                catch (Exception ex) { Message("抽取模板失败：" + ex.Message); }
                                if (plan == null)
                                {
                                    Alert("无法抽到两个不同的流浪者模板。本次未分封，可重新选择「不额外招募」。");
                                    return;
                                }
                            }
                            Apply(() => {
                                var c = Branch.Create(founder, seat, name, banner, people, plan);
                                string joined = add ? " 新增成员：" + string.Join("、", c.AliveLords
                                    .Where(x => !people.Contains(x)).Select(x => x.Name.ToString())) + "。" : "";
                                Message(c.Name + "已受封。" + joined + "已支付 " + Rules.Fee + "。");
                                Safe(() => {
                                    string notice = c.GetRelationWithClan(Branch.House) == Rules.InitialRelation
                                        ? "" : "注意：游戏报告的关系未达到 100。\n";
                                    if (string.IsNullOrWhiteSpace(c.EncyclopediaText?.ToString()))
                                        notice += "百科未写入介绍，以下显示分支档案。\n";
                                    Alert(notice + BranchProfile.Report(c));
                                });
                            });
                        });
                });
        }
        private void Edit(Clan c)
        {
            Choose<int>(c.Name.ToString(), "修改只影响这个分支。", new[]{Row(2, "家族介绍与联姻状态"), Row(0, "更改家族名称"), Row(1, "编辑家族旗帜", c.Banner)}, k => {
                if (k == 2) { Alert(BranchProfile.Report(c)); return; }
                if (k == 0) AskName(c, c.Name.ToString(), name => Confirm(c.Name + " 将改名为「" + name + "」。", () => {
                    if (!Branch.CanEdit(c) || Branch.ValidateName(name, c) != null) { Alert("目标状态已变化。"); return; }
                    Apply(() => { Branch.Rename(c, name); Message("已改名为 " + c.Name); });
                }));
                else Design(new Banner(c.Banner), b => Confirm("将新旗帜应用到「" + c.Name + "」？", () => {
                    if (!Branch.CanEdit(c)) { Alert("目标已不属于本国。"); return; }
                    Apply(() => { Branch.Heraldry(c, b); Message("已更新 " + c.Name + " 的旗帜。"); });
                }));
            });
        }

        private static void Design(Banner preview, Action<Banner> done)
        {
            Choose<int>("编辑家族旗帜", "第一行展示当前设计。可反复调整，最后选第一行继续。王国规则可能统一旗色。",
                new[]{ Row(0, "采用此旗帜", preview), Row(1, "更换徽记"), Row(2, "更换底色"), Row(3, "更换徽记颜色") }, mode => {
                    if (mode == 0) { done(preview); return; }
                    if (mode == 1)
                    {
                        var icons = BannerManager.Instance.BannerIconGroups.Where(g => !g.IsPattern)
                            .SelectMany(g => g.AvailableIcons.Keys).Distinct().OrderBy(i => i);
                        Choose<Banner>("选择徽记", "选择一个图案替换主徽记。", icons.Select(id => {
                            var b = new Banner(preview);
                            b.SetIconMeshId(id);
                            return Row(b, "徽记 " + id, b);
                        }), b => Design(b, done));
                        return;
                    }
                    bool bg = mode == 2;
                    var palette = BannerManager.Instance.ReadOnlyColorPalette
                        .Where(p => bg ? p.Value.PlayerCanChooseForBackground : p.Value.PlayerCanChooseForSigil)
                        .Where(p => p.Value.Color != (bg ? preview.GetFirstIconColor() : preview.GetPrimaryColor()));
                    Choose<Banner>(bg ? "选择底色" : "选择徽记颜色", "按预览选取颜色。", palette.Select(p => {
                        var b = new Banner(preview);
                        if (bg) b.ChangeBackgroundColor(p.Value.Color, p.Value.Color);
                        else b.ChangeIconColors(p.Value.Color);
                        return Row(b, "#" + (p.Value.Color & 0xFFFFFF).ToString("X6"), b);
                    }), b => Design(b, done));
                });
        }
    }
}
