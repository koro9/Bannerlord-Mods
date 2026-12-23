using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.BarterSystem.Barterables;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.ScreenSystem;

namespace RoyalAuthority
{
    public sealed partial class Authority
    {
        // One conversation only. Never serialize a proposal, change a hero or patch normal courtship.
        private sealed class Match
        {
            internal Hero Relative, Candidate, Leader;
            internal Clan Other, Destination;
            internal Stopwatch Age;
            internal bool Greeted;
        }
        private Match pendingMatch;
        private bool marriageReady;

        private void AddMarriageLines(CampaignGameStarter starter)
        {
            try
            {
                starter.AddDialogLine("ra_match_open", "start", "ra_match_options",
                    "{=!}你想为{RA_RELATIVE}和{RA_CANDIDATE}议亲？我们可以谈谈两家的条件。",
                    MatchGreeting, () => { if (pendingMatch != null) pendingMatch.Greeted = true; }, 5000);
                starter.AddPlayerLine("ra_match_negotiate", "ra_match_options", "ra_match_end",
                    "{=!}好，就谈{RA_RELATIVE}和{RA_CANDIDATE}的婚事。", null, NegotiateMatch);
                starter.AddPlayerLine("ra_match_cancel", "ra_match_options", "close_window",
                    "{=!}容我再考虑一下。", null, () => pendingMatch = null);
                starter.AddDialogLine("ra_match_done", "ra_match_end", "close_window",
                    "{=!}今天就谈到这里吧。愿两家一切都好。", null, null);
                marriageReady = true;
            }
            catch (Exception e) { Notice("远程联姻暂不可用 · " + e.GetType().Name); }
        }

        private bool MatchGreeting()
        {
            var m = pendingMatch;
            if (m == null || m.Greeted) return false;
            if (m.Age.Elapsed.TotalSeconds > 30 || Hero.OneToOneConversationHero != m.Leader)
            { pendingMatch = null; return false; }
            MBTextManager.SetTextVariable("RA_RELATIVE", m.Relative.Name);
            MBTextManager.SetTextVariable("RA_CANDIDATE", m.Candidate.Name);
            return true;
        }

        private static bool Eligible(Hero h)
        {
            if (h == null || h == Hero.MainHero || !h.IsLord || h.IsPlayerCompanion || !h.IsAlive ||
                !h.IsActive || h.IsChild || h.IsPrisoner || h.Spouse != null || h.Clan == null ||
                !h.Clan.IsNoble || h.Clan.IsEliminated || h.Clan.Leader == null) return false;
            var model = Campaign.Current.Models.MarriageModel;
            return model.IsClanSuitableForMarriage(h.Clan) && model.IsSuitableForMarriage(h) && h.CanMarry();
        }

        private static bool Pair(Hero a, Hero b) => Clan.PlayerClan.Leader == Hero.MainHero &&
            a?.Clan == Clan.PlayerClan && b?.Clan != Clan.PlayerClan && Eligible(a) && Eligible(b) &&
            Campaign.Current.Models.MarriageModel.IsCoupleSuitableForMarriage(a, b);

        private static string MatchBlock(Match m)
        {
            var leader = m.Leader;
            if (m.Other == null || m.Candidate.Clan != m.Other || leader == null || leader != m.Other.Leader ||
                !Pair(m.Relative, m.Candidate) || m.Destination == null ||
                Campaign.Current.Models.MarriageModel.GetClanAfterMarriage(m.Relative, m.Candidate) != m.Destination)
                return "双方资格、族长或婚后归属已改变，请重选。";
            if (FactionManager.IsAtWarAgainstFaction(Clan.PlayerClan.MapFaction, m.Other.MapFaction))
                return "两家正在交战，暂时无法议亲。";
            if (!leader.IsAlive || !leader.IsActive || leader.IsPrisoner || leader.IsFugitive || leader.IsTraveling ||
                leader.PartyBelongedTo?.MapEvent != null || leader.PartyBelongedTo?.SiegeEvent != null ||
                leader.CurrentSettlement?.IsUnderSiege == true) return "对方族长暂时无法会谈。";
            if (new[] { m.Relative, m.Candidate }.Any(h => h.PartyBelongedTo?.MapEvent != null ||
                h.PartyBelongedTo?.SiegeEvent != null || h.CurrentSettlement?.IsUnderSiege == true))
                return "当事人正在战斗或围城，稍后再议。";
            return Campaign.Current.BarterManager.CanPlayerBarterWithHero(leader) ? null : "原版交易暂不可用，请稍后再试。";
        }

        private static Record Profile(Hero h, Clan after)
        {
            var c = h.Clan;
            string realm = c.Kingdom?.Name?.ToString() ?? "独立家族";
            string sex = h.IsFemale ? "女" : "男";
            string age = $"{(int)h.Age}岁";
            string relation = $"{h.GetRelationWithPlayer():0}";
            return new Record {
                Title = $"{h.Name} · {sex} · {age}", Name = $"{h.Name}", Summary = $"{c.Name} · {realm}",
                Tags = $"{h.Culture?.Name} {c.Tier}级 关系{relation} {c.Leader.Name} {after?.Name}",
                Subtitle = $"{sex} · {age} · {h.Culture?.Name} · {realm}",
                Facts = new[] { ("家族", $"{c.Name} · {c.Tier}级"), ("族长", $"{c.Leader.Name}"),
                    ("与玩家关系", relation),
                    ("管理 / 统御", $"{h.GetSkillValue(DefaultSkills.Steward)} / {h.GetSkillValue(DefaultSkills.Leadership)}"),
                    ("魅力 / 战术", $"{h.GetSkillValue(DefaultSkills.Charm)} / {h.GetSkillValue(DefaultSkills.Tactics)}"),
                    ("骑术 / 医术", $"{h.GetSkillValue(DefaultSkills.Riding)} / {h.GetSkillValue(DefaultSkills.Medicine)}"),
                    ("预计婚后家族", after?.Name?.ToString() ?? "选择对象后显示") }
            };
        }

        private IEnumerable<Record> MarriageRows()
        {
            if (!marriageReady || Clan.PlayerClan.Leader != Hero.MainHero)
            {
                yield return new Record { Title = "暂时无法议亲", Summary = marriageReady ? "仅家族族长可议亲" : "对话未就绪" };
                yield break;
            }
            foreach (var h in Clan.PlayerClan.Heroes.Where(Eligible).OrderBy(x => x.Age))
            {
                var row = Profile(h, null);
                row.Primary = "选择对象";
                row.Candidates = () => Suitors(h);
                row.Hint = "为本家适婚贵族选择对象。玩家本人仍走原版求婚流程。";
                yield return row;
            }
        }

        private IEnumerable<Record> Suitors(Hero relative)
        {
            if (!Eligible(relative) || relative.Clan != Clan.PlayerClan) yield break;
            var model = Campaign.Current.Models.MarriageModel;
            foreach (var h in Hero.AllAliveHeroes.Where(x => x.Clan != Clan.PlayerClan && Eligible(x) &&
                model.IsCoupleSuitableForMarriage(relative, x)).OrderBy(x => x.Age))
            {
                var m = new Match { Relative = relative, Candidate = h, Leader = h.Clan.Leader,
                    Other = h.Clan, Destination = model.GetClanAfterMarriage(relative, h) };
                var row = Profile(h, m.Destination);
                string block = MatchBlock(m);
                row.Hint = block ?? $"为 {relative.Name} 向 {m.Leader.Name} 提亲。由你亲自洽谈原版交易。";
                if (block == null)
                {
                    row.Primary = "拜会族长";
                    row.First = () => Confirm("远程联姻",
                        $"向 {m.Leader.Name} 商议 {relative.Name} 与 {h.Name} 的婚事？预计婚后归属 {m.Destination.Name}。进入对话后仍可取消。",
                        () => OpenMatch(m));
                }
                yield return row;
            }
        }

        private void OpenMatch(Match m)
        {
            var block = MatchBlock(m);
            if (block != null) { Notice(block); return; }
            var map = ScreenManager.TopScreen as MapScreen;
            if (map == null || map.IsFinalized || !map.IsReady || map.IsEscapeMenuOpened || map.IsInMenu || map.IsInBattleSimulation || map.IsMapIncidentActive ||
                map.IsInArmyManagement || map.IsInTownManagement || map.IsInRecruitment || map.IsInCampaignOptions ||
                map.IsMarriageOfferPopupActive || map.IsHeirSelectionPopupActive || PlayerEncounter.IsActive ||
                Campaign.Current.ConversationManager.IsConversationInProgress || Hero.MainHero.IsPrisoner ||
                MobileParty.MainParty.MapEvent != null || MobileParty.MainParty.SiegeEvent != null)
            { Notice("请在空闲大地图上发起议亲。"); return; }
            if (map.EncyclopediaScreenManager?.IsEncyclopediaOpen == true)
                map.EncyclopediaScreenManager.CloseEncyclopedia();
            pendingMatch = m;
            m.Age = Stopwatch.StartNew();
            m.Greeted = false;
            try
            {
                CampaignMapConversation.OpenConversation(
                    new ConversationCharacterData(Hero.MainHero.CharacterObject, MobileParty.MainParty.Party),
                    new ConversationCharacterData(m.Leader.CharacterObject, m.Leader.PartyBelongedTo?.Party));
            }
            catch { pendingMatch = null; throw; }
        }

        private void NegotiateMatch()
        {
            var m = pendingMatch;
            pendingMatch = null;
            if (m == null || !m.Greeted || Hero.OneToOneConversationHero != m.Leader) return;
            Safe(() => {
                var block = MatchBlock(m);
                if (block != null) { Notice(block); return; }
                var other = m.Leader.PartyBelongedTo?.Party;
                var offer = new MarriageBarterable(m.Leader, other, m.Candidate, m.Relative);
                offer.SetIsOffered(true);
                var manager = Campaign.Current.BarterManager;
                manager.StartBarterOffer(Hero.MainHero, m.Leader, MobileParty.MainParty.Party, other,
                    InitContext: (item, data, context) => item is MarriageBarterable marriage
                        ? marriage.ProposingHero == m.Relative && marriage.HeroBeingProposedTo == m.Candidate
                        : manager.InitializeMarriageBarterContext(item, data, context),
                    defaultBarterables: new Barterable[] { offer });
            });
        }
    }
}
