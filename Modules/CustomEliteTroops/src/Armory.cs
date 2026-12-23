using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;
using Kind = TaleWorlds.Core.ItemObject.ItemTypeEnum;
using Usage = TaleWorlds.Core.ItemObject.ItemUsageSetFlags;

namespace CustomEliteTroops
{
    internal static class Armory
    {
        internal static readonly string[] Slots = { "武器一", "武器二", "武器三", "武器四", "", "头盔", "身甲", "腿甲", "护手", "肩甲", "坐骑", "马具" };
        internal static readonly string[] Skills = { "单手", "双手", "长杆", "弓术", "弩术", "投掷", "骑术", "跑动" };
        internal static readonly string[] Roles = { "步兵", "远程步兵", "骑兵", "骑射手" };
        internal static SkillObject[] Attributes => new[] { DefaultSkills.OneHanded, DefaultSkills.TwoHanded,
            DefaultSkills.Polearm, DefaultSkills.Bow, DefaultSkills.Crossbow, DefaultSkills.Throwing,
            DefaultSkills.Riding, DefaultSkills.Athletics };

        internal static Arm TypeOf(Kind kind)
        {
            switch (kind)
            {
                case Kind.OneHandedWeapon: case Kind.TwoHandedWeapon: case Kind.Polearm: return Arm.Melee;
                case Kind.Arrows: return Arm.Arrows;
                case Kind.Bolts: return Arm.Bolts;
                case Kind.Bow: return Arm.Bow;
                case Kind.Crossbow: return Arm.Crossbow;
                case Kind.Sling: return Arm.Sling;
                case Kind.SlingStones: return Arm.Stones;
                case Kind.Shield: return Arm.Shield;
                case Kind.Thrown: return Arm.Thrown;
                default: return Arm.None;
            }
        }
        internal static bool IsTestItem(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (id.StartsWith("mp_", StringComparison.OrdinalIgnoreCase)) id = id.Substring(3);
            return id.StartsWith("dummy_", StringComparison.OrdinalIgnoreCase) ||
                id.StartsWith("test_", StringComparison.OrdinalIgnoreCase) ||
                id.StartsWith("debug_", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool Fits(int slot, ItemObject item)
        {
            if (item == null || !item.IsReady || item.IsCraftedByPlayer || item.Name == null ||
                string.IsNullOrEmpty(item.StringId) || IsTestItem(item.StringId) || (item.ItemFlags & ItemFlags.NotUsableByMale) != 0 ||
                !Equipment.IsItemFitsToSlot((EquipmentIndex)slot, item)) return false;
            if (slot < 4) return TypeOf(item.Type) != Arm.None && item.PrimaryWeapon != null;
            if (slot == 10) return item.HorseComponent?.IsRideable == true && item.HorseComponent.Monster != null;
            if (slot == 11) return item.Type == Kind.HorseHarness && item.ArmorComponent != null;
            return slot >= 5 && slot <= 9 && item.ArmorComponent != null;
        }

        internal static bool ArmorSlot(int slot) => (slot >= 5 && slot <= 9) || slot == 11;

        private static int Protection(ItemObject item)
        {
            if (item.Type == Kind.HorseHarness) return new EquipmentElement(item).GetModifiedMountBodyArmor();
            var a = item.ArmorComponent;
            return a.HeadArmor + a.BodyArmor + a.ArmArmor + a.LegArmor;
        }

        internal static List<ItemObject> Catalog(int slot, IEnumerable<ItemObject> source)
        {
            // Market stock varies by town. Only list campaign merchandise, never debug/MP items.
            var valid = source.Where(i => Fits(slot, i) && !i.NotMerchandise && !i.MultiplayerItem);
            var ordered = ArmorSlot(slot) ? valid.OrderByDescending(Protection) :
                slot == 10 ? valid.OrderByDescending(i => i.HorseComponent.Speed) :
                valid.OrderByDescending(i => i.Tierf);
            return ordered.ThenBy(i => i.Weight).ThenBy(i => i.StringId, StringComparer.Ordinal).ToList();
        }

        internal static string WeaponWeight(ItemObject item)
        {
            var w = item.PrimaryWeapon;
            if (w == null) return "";
            if (Ammo(item.Type) && w.MaxDataValue > 0) return $"{item.Weight * w.MaxDataValue:0.0#} kg/袋";
            return $"{item.Weight:0.0##} kg";
        }

        private static bool Ammo(Kind type) => type == Kind.Arrows || type == Kind.Bolts || type == Kind.SlingStones;

        internal static string Summary(ItemObject item)
        {
            var a = item.ArmorComponent;
            var h = item.HorseComponent;
            var w = item.PrimaryWeapon;
            string weight = $"{item.Weight:0.0#} kg";
            if (item.Type == Kind.HorseHarness) return $"马防 {Protection(item)}   ·   {weight}";
            // Shield protection is stored on the weapon, not the wearable armor component.
            if (item.Type == Kind.Shield && w != null) return $"防护 {w.BodyArmor}";
            if (a != null) return $"头 {a.HeadArmor}   身 {a.BodyArmor}   臂 {a.ArmArmor}   腿 {a.LegArmor}   ·   {weight}";
            if (h != null) return $"速度 {h.Speed} · 操控 {h.Maneuver}";
            if (w == null) return weight;
            string length = w.WeaponLength > 0 ? $"  长度 {w.WeaponLength}" : "";
            if (Ammo(item.Type))
            {
                string unit = item.Type == Kind.SlingStones ? "颗" : "支";
                return $"伤害 {w.MissileDamage:+0;-0;0}  每袋 {w.MaxDataValue}{unit}  单{unit} {item.Weight * 1000:0.#}g" + length;
            }
            if (item.Type == Kind.Bow || item.Type == Kind.Crossbow)
                return $"伤害 {w.MissileDamage}  精度 {w.Accuracy}  射速 {w.SwingSpeed}  箭速 {w.MissileSpeed}" + length;
            if (w.IsMeleeWeapon) return $"挥砍 {w.SwingDamage}   穿刺 {w.ThrustDamage}" + length;
            if (w.IsRangedWeapon) return $"伤害 {w.MissileDamage}   弹速 {w.MissileSpeed}" + length;
            return length.Trim();
        }

        internal static string ShoulderSummary(Equipment eq)
        {
            var cape = eq[EquipmentIndex.Cape];
            if (cape.Item == null) return "肩甲   未装备";
            // Native armor totals already include the cape slot. Show its contribution only.
            return $"肩甲  头 {cape.GetModifiedHeadArmor():+0;-0;0}  身 {cape.GetModifiedBodyArmor():+0;-0;0}  " +
                $"臂 {cape.GetModifiedArmArmor():+0;-0;0}  腿 {cape.GetModifiedLegArmor():+0;-0;0}  ·  {cape.GetEquipmentElementWeight():0.0#}kg";
        }

        internal static Equipment Resolve(Design design, out Kit kit)
        {
            var eq = new Equipment(Equipment.EquipmentType.Battle);
            kit = new Kit();
            for (int i = 0; i < design.Items.Length; i++)
            {
                string id = design.Items[i];
                if (string.IsNullOrEmpty(id)) continue;
                var item = MBObjectManager.Instance.GetObject<ItemObject>(id);
                if (!Fits(i, item)) throw new InvalidOperationException(Slots[i] + "装备无效或已移除，需重选");
                eq[(EquipmentIndex)i] = new EquipmentElement(item);
                if (i >= 4) continue;
                Arm arm = kit.Arms[i] = TypeOf(item.Type);
                if (arm != Arm.Melee && arm != Arm.Bow && arm != Arm.Crossbow && arm != Arm.Sling && arm != Arm.Thrown) continue;
                bool mountedRanged = false;
                foreach (var w in item.Weapons)
                {
                    if (string.IsNullOrEmpty(w.ItemUsage)) continue;
                    var flags = MBItem.GetItemUsageSetFlags(w.ItemUsage);
                    bool riding = (flags & Usage.RequiresNoMount) == 0;
                    if (w.IsMeleeWeapon && arm == Arm.Melee)
                    {
                        kit.FootMelee |= (flags & Usage.RequiresMount) == 0;
                        kit.RidingMelee |= riding;
                    }
                    if (w.IsRangedWeapon && riding && (w.WeaponFlags & WeaponFlags.CantReloadOnHorseback) == 0)
                        mountedRanged = true;
                }
                if (arm != Arm.Melee && !mountedRanged) kit.BadMountedRanged = true;
            }
            var horse = eq[EquipmentIndex.Horse].Item?.HorseComponent;
            var harness = eq[EquipmentIndex.HorseHarness].Item?.ArmorComponent;
            kit.Mounted = horse != null;
            kit.Harness = harness != null;
            kit.Compatible = horse == null || harness == null || horse.Monster.FamilyType == harness.FamilyType;
            return eq;
        }

        internal static Design Native(CharacterObject original, string name)
        {
            var result = new Design { Name = name };
            // A modded noble may have a quest item or a mounted-only loadout. Allow
            // editing even if no native variant passes all checks for a new guard.
            Design first = null;
            foreach (var eq in original.BattleEquipments)
            {
                var candidate = result.Copy();
                for (int i = 0; i < candidate.Items.Length; i++)
                {
                    if (i == 4) continue;
                    var item = eq[(EquipmentIndex)i].Item;
                    if (Fits(i, item)) candidate.Items[i] = item.StringId;
                }
                if (first == null) first = candidate;
                Resolve(candidate, out var kit);
                if (kit.Error() == null) return candidate;
            }
            return first ?? result;
        }
    }
}
