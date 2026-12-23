using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace CustomEliteTroops
{
    internal sealed class NativeRoster : IExchange
    {
        private readonly TroopRoster roster;
        private readonly CharacterObject source, target;
        internal NativeRoster(TroopRoster roster, CharacterObject source, CharacterObject target)
        { this.roster = roster; this.source = source; this.target = target; }
        internal static Stack Read(TroopRoster roster, CharacterObject troop)
        {
            int index = roster.FindIndexOfTroop(troop);
            return index < 0 ? default : new Stack(roster.GetElementNumber(index),
                roster.GetElementWoundedNumber(index), roster.GetElementXp(index));
        }
        public Stack Source => Read(roster, source);
        public Stack Target => Read(roster, target);
        public void Adjust(bool from, int count, int wounded, int xp) =>
            roster.AddToCounts(from ? source : target, count, woundedCount: wounded, xpChange: xp);
    }

    internal sealed class Line
    {
        internal readonly CharacterObject Source, Guard;
        internal Design Saved;
        internal readonly Design Initial;
        internal readonly int[] OriginalSkills;
        internal int SkillPool(int extra) => OriginalSkills.Sum() + extra;
        internal readonly string Id;
        internal string CultureName => Source.Culture.Name.ToString();
        internal Stack Available => NativeRoster.Read(MobileParty.MainParty.MemberRoster, Source);
        internal int Wage => Campaign.Current.Models.PartyWageModel.GetCharacterWage(Source) * 2;
        internal string Warning;

        internal static IEnumerable<PartyBase> Parties() => MobileParty.All.Select(m => m.Party)
            .Concat(Settlement.All.Select(s => s.Party)).Where(p => p != null).Distinct();

        // Follow the noble tree, never match ordinary tier-6 units or soldiers by localized name.
        internal static CharacterObject Noble(CultureObject culture)
        {
            var queue = new Queue<CharacterObject>();
            var seen = new HashSet<CharacterObject>();
            queue.Enqueue(culture.EliteBasicTroop);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (c == null || !seen.Add(c) || c.IsHero || c.Culture != culture || c.StringId.StartsWith("cet_")) continue;
                if (c.Tier == 6) return c;
                if (c.UpgradeTargets != null) foreach (var target in c.UpgradeTargets) queue.Enqueue(target);
            }
            return null;
        }

        internal Line(string id, CharacterObject source)
        {
            Id = id;
            Source = source;
            Guard = MBObjectManager.Instance.GetObject<CharacterObject>("cet_" + id);
            if (Guard == null || Guard == Source || Guard.IsHero || !Guard.IsRegular ||
                Guard.UpgradeTargets?.Length > 0) throw new InvalidOperationException("禁军定义无效，请检查 ModuleData");
            Initial = Armory.Native(source, id == "empire" ? "虎狼骑" : CultureName + "禁军");
            OriginalSkills = Armory.Attributes.Select(s => source.GetSkillValue(s)).ToArray();
            Initial.Skills = OriginalSkills.Select(n => Math.Min(n, Design.Cap)).ToArray();
        }

        // Keep a single XML identity per culture, even across formation changes. Only the
        // module's own soldier is mutable. The native API has no public setters for these caches.
        private static readonly Type Basic = typeof(BasicCharacterObject);
        private const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        private static readonly FieldInfo Name = Basic.GetField("_basicName", Instance),
            Mounted = Basic.GetField("_isMounted", Instance), Ranged = Basic.GetField("_isRanged", Instance);
        private static readonly PropertyInfo Formation = Basic.GetProperty("DefaultFormationClass", Instance),
            Body = Basic.GetProperty("BodyPropertyRange", Instance);

        internal void Apply(Design design)
        {
            if (Name == null || Mounted == null || Ranged == null || Formation?.GetSetMethod(true) == null ||
                Body?.GetSetMethod(true) == null) throw new InvalidOperationException("游戏的兵种接口与适配版本不符");
            var equipment = Armory.Resolve(design, out var kit);
            var error = kit.Error();
            if (error != null) throw new InvalidOperationException(error);
            var battles = Guard.BattleEquipments.ToArray();
            var skills = Guard.GetDefaultCharacterSkills()?.Skills;
            if (battles.Length == 0 || skills == null || ReferenceEquals(skills, Source.GetDefaultCharacterSkills()?.Skills) ||
                battles.Any(b => Source.BattleEquipments.Any(s => ReferenceEquals(s, b))))
                throw new InvalidOperationException("缺少独立技能或装备模板");
            var formation = new[] { FormationClass.Infantry, FormationClass.Ranged,
                FormationClass.Cavalry, FormationClass.HorseArcher }[(int)kit.Role];
            var basic = (BasicCharacterObject)Guard;
            basic.Culture = Source.Culture;
            basic.Race = Source.Race;
            basic.IsFemale = Source.IsFemale;
            Guard.HiddenInEncyclopedia = true;
            Body.SetValue(Guard, Source.BodyPropertyRange);
            Name.SetValue(Guard, new TextObject("{=!}" + design.Name));
            foreach (var battle in battles) battle.FillFrom(equipment);
            Mounted.SetValue(Guard, kit.Mounted);
            Ranged.SetValue(Guard, kit.Ranged);
            Formation.SetValue(Guard, formation);
            basic.DefaultFormationGroup = (int)formation;
            foreach (var skill in Source.GetDefaultCharacterSkills().Skills.GetProperties())
                skills.SetPropertyValue(skill, Source.GetSkillValue(skill));
            var attributes = Armory.Attributes;
            for (int i = 0; i < attributes.Length; i++)
                skills.SetPropertyValue(attributes[i], design.Skills[i]);
            if (Guard.IsMounted != kit.Mounted || Guard.IsRanged != kit.Ranged || Guard.Culture != Source.Culture ||
                Guard.DefaultFormationClass != formation || Guard.Name.ToString() != design.Name ||
                !Guard.FirstBattleEquipment.IsEquipmentEqualTo(equipment) ||
                attributes.Where((s, i) => Guard.GetSkillValue(s) != design.Skills[i]).Any())
                throw new InvalidOperationException("游戏未接受装备、文化或编队变更");
        }

        internal List<PartyBase> Holders() => Parties().Where(p => p.MemberRoster?.FindIndexOfTroop(Guard) >= 0 ||
            p.PrisonRoster?.FindIndexOfTroop(Guard) >= 0).ToList();
        internal void Refresh(IEnumerable<PartyBase> parties)
        {
            foreach (var p in parties)
            {
                p.MemberRoster?.UpdateVersion();
                p.PrisonRoster?.UpdateVersion();
                p.SetLevelMaskIsDirty();
                p.SetVisualAsDirty();
            }
        }

        internal void Promote(int count, int quotedPrice)
        {
            var hero = Hero.MainHero;
            var roster = new NativeRoster(MobileParty.MainParty.MemberRoster, Source, Guard);
            if (Saved == null || quotedPrice != Saved.Price || Source.Tier != 6)
                throw new InvalidOperationException("请先保存设计，再重新确认价格");
            int cost = Design.Quote(count, roster.Source.Healthy, Saved.Price, hero.Gold);
            if (cost < 0) throw new InvalidOperationException("人数或余额已变更");
            Exchange.Commit(new[] { new Exchange(roster, count) }, () => hero.Gold, hero.ChangeHeroGold, cost);
        }
    }
}
