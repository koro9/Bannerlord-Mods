using System;
using System.Collections.Generic;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;

namespace DynastyBranches
{
    // This is a short-lived plan. Never register it with the campaign save system.
    internal sealed class Retinue
    {
        private readonly CharacterObject first;
        private readonly CharacterObject second;
        private Retinue(CharacterObject first, CharacterObject second)
        {
            this.first = first;
            this.second = second;
        }

        private static bool Eligible(CharacterObject t) =>
            t != null && t.Occupation == Occupation.Wanderer && !t.IsChildTemplate &&
            t.Culture != null && !string.IsNullOrWhiteSpace(t.StringId);

        // Only draw after confirmation. No heroes are created while selecting templates.
        internal static Retinue Draw()
        {
            var a = CharacterHelper.GetRandomCompanionTemplateWithPredicate(Eligible);
            if (!Eligible(a)) return null;
            var b = CharacterHelper.GetRandomCompanionTemplateWithPredicate(t => Eligible(t) && t.StringId != a.StringId);
            if (!Eligible(b) || b.StringId == a.StringId) return null;
            return new Retinue(a, b);
        }

        internal List<Hero> Join(Clan branch, Settlement seat)
        {
            var result = new List<Hero>(2);
            int adult = Math.Max(18, Campaign.Current.Models.AgeModel.HeroComesOfAge);
            foreach (var template in new[] { first, second })
            {
                int age = MBRandom.RandomInt(adult, adult + 18);
                var hero = HeroCreator.CreateSpecialHero(template, seat, age: age);
                if (hero == null || result.Contains(hero) || hero.IsChild ||
                    hero.Clan != null || hero.CompanionOf != null || hero.PartyBelongedTo != null)
                    throw new InvalidOperationException("随机角色创建异常。");
                // Assign the noble occupation before adding to the clan's lord roster.
                hero.SetNewOccupation(Occupation.Lord);
                hero.Clan = branch;
                if (!hero.IsActive) hero.ChangeState(Hero.CharacterStates.Active);
                hero.UpdateHomeSettlement();
                if (hero.CurrentSettlement == null) EnterSettlementAction.ApplyForCharacterOnly(hero, seat);
                if (hero.Clan != branch || !hero.IsActive || !hero.IsLord || !hero.IsAlive ||
                    hero.CurrentSettlement != seat || hero.CompanionOf != null)
                    throw new InvalidOperationException("随机角色未能加入分支或抵达封地。");
                result.Add(hero);
            }
            return result;
        }
    }
}
