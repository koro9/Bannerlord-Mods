using System;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace DynastyBranches
{
    internal static class Branch
    {
        internal static Clan House => Clan.PlayerClan;
        internal static Kingdom Realm => House?.Kingdom;
        internal static bool Sovereign => Realm != null && Realm.RulingClan == House &&
            House.Leader == Hero.MainHero && Hero.MainHero.IsActive && !Hero.MainHero.IsPrisoner;
        internal static bool CanEdit(Clan c) => Sovereign && c != null && c != House && !c.IsEliminated &&
            c.Kingdom == Realm && Clan.All.Contains(c) && c.StringId?.StartsWith(Rules.Prefix, StringComparison.Ordinal) == true;
        internal static string CheckPrice() => Rules.Eligibility(Sovereign, House.Fiefs.Count, Hero.MainHero.Gold, House.Influence);
        internal static bool CanGive(Settlement s) => s != null && (s.IsTown || s.IsCastle) &&
            s.OwnerClan == House && s.Town != null && !s.Town.IsOwnerUnassigned && !s.IsUnderSiege && s.Town.Governor == null &&
            !Realm.UnresolvedDecisions.Any(d => (d is SettlementClaimantDecision a && a.Settlement == s) ||
                (d is SettlementClaimantPreliminaryDecision b && b.Settlement == s));
        internal static bool Relative(Hero h) => h != null && h != Hero.MainHero && h != Hero.MainHero.Spouse &&
            h.Clan == House && h.IsLord && !h.IsChild && h.IsAlive && !h.IsClanLeader &&
            !h.IsPlayerCompanion && h.CompanionOf == null;
        internal static bool Companion(Hero h) => h != null && h != Hero.MainHero && h != Hero.MainHero.Spouse &&
            h.IsWanderer && h.IsPlayerCompanion && h.CompanionOf == House && House.Companions.Contains(h) &&
            h.IsAlive && !h.IsChild && !h.IsClanLeader && (h.Clan == null || h.Clan == House);
        private static bool Idle(Hero h) => h.IsActive && !h.IsPrisoner && !h.IsFugitive &&
            !h.IsTraveling && h.PartyBelongedTo == null && h.GovernorOf == null && h.Issue == null &&
            h.CurrentSettlement != null && (h.CurrentSettlement.IsTown || h.CurrentSettlement.IsCastle) &&
            !h.CurrentSettlement.IsUnderSiege && h.CurrentSettlement.OwnerClan == House;
        internal static List<Hero> Family(Hero h)
        {
            var family = new List<Hero> {h};
            if (h.Spouse != null && h.Spouse.IsAlive) family.Add(h.Spouse);
            family.AddRange(h.Children.Where(k => k.IsAlive && k.IsChild && k.Clan == House).Distinct());
            return family;
        }
        internal static string Block(Hero h)
        {
            if (!Relative(h) && !Companion(h)) return "候选人已不属于本家或不再符合分封条件。";
            if (!Idle(h) || !h.CanLeadParty()) return "请让本人卸任总督、离开队伍，在本家未被围攻的城堡或城镇内待命，且没有任务、能率领部队。";
            if (h.Spouse != null && h.Spouse.IsAlive && (!Relative(h.Spouse) || !Idle(h.Spouse))) return "配偶也须在本家领地内待命，且无职务、队伍或任务。";
            if (Family(h).Skip(1).Any(k => k.IsChild && (k.IsPrisoner || k.IsTraveling || k.PartyBelongedTo != null ||
                k.CurrentSettlement?.IsUnderSiege == true || k.GovernorOf != null || k.Issue != null)))
                return "随行子女中有人暂时无法转移。";
            return null;
        }
        internal static string ValidateName(string value, Clan except) => Rules.NameError(value,
            name => Clan.All.Any(c => c != except && !c.IsEliminated &&
                string.Equals(c.Name?.ToString()?.Trim(), name, StringComparison.OrdinalIgnoreCase)));
        internal static void Rename(Clan c, string value)
        {
            var name = new TextObject("{=!}" + value.Trim());
            c.ChangeClanName(name, name);
        }
        internal static void Heraldry(Clan c, Banner b)
        {
            c.Banner = new Banner(b);
            c.Color = b.GetPrimaryColor();
            c.Color2 = b.GetFirstIconColor();
            c.UpdateBannerColor(c.Color, c.Color2);
        }
        internal static Clan Create(Hero founder, Settlement seat, string name, Banner banner, List<Hero> expected, Retinue retinue = null)
        {
            var kingdom = Realm;
            var members = Family(founder);
            var error = CheckPrice() ?? Block(founder) ?? ValidateName(name, null);
            if (error != null || !CanGive(seat) || !House.Fiefs.Contains(seat.Town) || !members.SequenceEqual(expected))
                throw new InvalidOperationException(error ?? "领地或随行名单已变化，已取消。");
            bool companion = Companion(founder);
            var tier = Campaign.Current.Models.ClanTierModel;
            int renown = tier.GetRequiredRenownForTier(tier.CompanionToLordClanStartingTier);
            var culture = founder.Culture ?? House.Culture;
            var troop = culture.BasicTroop ?? House.BasicTroop;
            if (troop == null || banner.IsBannerDataListEmpty()) throw new InvalidOperationException("文化或旗帜数据缺失。");
            // The engine has no transaction for clan changes. Check everything above before registering.
            var branch = Clan.CreateClan(Rules.Prefix + Guid.NewGuid().ToString("N"));
            branch.Culture = culture;
            branch.BasicTroop = troop;
            branch.IsNoble = true;
            Rename(branch, name);
            branch.Banner = new Banner(banner);
            branch.Color = banner.GetPrimaryColor();
            branch.Color2 = banner.GetFirstIconColor();
            branch.SetInitialHomeSettlement(seat);
            branch.IsReady = true;
            if (companion)
            {
                RemoveCompanionAction.ApplyByByTurningToLord(House, founder);
                founder.SetNewOccupation(Occupation.Lord);
                if (!founder.IsActive) founder.ChangeState(Hero.CharacterStates.Active);
                if (founder.CompanionOf != null || House.Companions.Contains(founder))
                    throw new InvalidOperationException("同伴身份未解除。");
            }
            founder.Clan = branch;
            branch.SetLeader(founder);
            foreach (var member in members.Skip(1)) member.Clan = branch;
            if (branch.Renown < renown) branch.AddRenown(renown - branch.Renown, false);
            ChangeKingdomAction.ApplyByJoinToKingdom(branch, kingdom, showNotification: false);
            ChangeOwnerOfSettlementAction.ApplyByGift(seat, founder);
            branch.ConsiderAndUpdateHomeSettlement();
            House.ConsiderAndUpdateHomeSettlement();
            foreach (var member in members) member.UpdateHomeSettlement();
            var recruits = retinue?.Join(branch, seat);
            Heraldry(branch, banner);
            BranchProfile.Record(branch, founder, seat, companion);
            CampaignEventDispatcher.Instance.OnClanCreated(branch, companion);
            if (branch.Leader != founder || !BranchProfile.IsVassal(branch, kingdom) || seat.OwnerClan != branch ||
                !branch.Fiefs.Contains(seat.Town) || !branch.AliveLords.Contains(founder) ||
                !Clan.All.Contains(branch) || members.Any(m => m.Clan != branch) || branch.HomeSettlement == null ||
                (recruits != null && (recruits.Count != 2 || recruits.Any(x => !branch.AliveLords.Contains(x)))))
                throw new InvalidOperationException("游戏内核验未通过。");
            // Creation and fief events can adjust relations. Set the starting value once, after those events.
            int gold = Hero.MainHero.Gold;
            float influence = House.Influence;
            if (gold < Rules.Grant || !(influence >= Rules.InfluenceCost))
                throw new InvalidOperationException("分封期间资源发生变化。");
            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, founder, Rules.Grant, true);
            ChangeClanInfluenceAction.Apply(House, -Rules.InfluenceCost);
            if (Hero.MainHero.Gold != gold - Rules.Grant || Math.Abs(House.Influence - (influence - Rules.InfluenceCost)) > 0.01f)
                throw new InvalidOperationException("分封费用核对失败。");
            ChangeRelationAction.SetRelationBetweenHeroes(Hero.MainHero, founder, Rules.InitialRelation, false);
            return branch;
        }
    }
}
