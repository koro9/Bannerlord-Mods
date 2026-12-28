using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection;

namespace RoyalAuthority
{
    internal sealed class Place
    {
        internal readonly string Label;
        internal Place(string label) { Label = label; }
        internal static bool Valid(CampaignVec2 pos) => pos.IsValid() &&
            !float.IsNaN(pos.X) && !float.IsNaN(pos.Y) && !float.IsInfinity(pos.X) && !float.IsInfinity(pos.Y);
    }

    internal sealed class Record
    {
        internal string Title, Summary, Name, Subtitle, Tags;
        internal (string Label, string Value)[] Facts;
        internal Place Location;
        internal double Sort;
        internal object Subject;
        internal string Hint, Primary, Secondary;
        internal Action First, Second, Disband;
        internal Func<IEnumerable<Record>> Candidates { get; set; }
        internal bool Matches(string term) => string.IsNullOrWhiteSpace(term) ||
            (Title + " " + Summary + " " + Tags + " " + Location?.Label).IndexOf(term.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
    }

    internal sealed class Realm
    {
        internal Kingdom Kingdom;
        internal int Field, Garrison, Militia, Parties, Wounded;
        internal Army[] Armies;
        internal int Total => Field + Garrison + Militia;
    }

    internal sealed class Intel
    {
        // Read on demand only. No changes to visibility, last-seen records, rosters or save data.
        internal readonly Settlement[] Forts;
        internal readonly Kingdom[] Kingdoms;

        internal Intel()
        {
            Forts = Settlement.All.Where(s => s != null && (s.IsTown || s.IsCastle) && s.Town != null).Distinct().ToArray();
            Kingdoms = Kingdom.All.Where(k => k != null && !k.IsEliminated).Distinct().ToArray();
        }

        internal static int Men(MobileParty p) => p?.MemberRoster?.TotalManCount ?? 0;
        internal static int Militia(Settlement s) => Math.Max(0, (int)s.Militia);
        internal static string Faction(Settlement s) => s.MapFaction?.Name?.ToString() ?? s.OwnerClan?.Name?.ToString() ?? "无归属";
        internal static string Kind(Settlement s) => s.IsTown ? "城镇" : "城堡";

        internal Realm[] Balance()
        {
            var totals = Kingdoms.ToDictionary(k => k, k => new Realm
            {
                Kingdom = k,
                Armies = k.Armies.Where(a => a?.LeaderParty != null && a.LeaderParty.IsActive).Distinct().ToArray()
            });
            // Count each mobile lord party once, never add the army aggregate again.
            foreach (var p in MobileParty.All.Distinct())
            {
                if (p == null || !p.IsActive || !(p.IsLordParty || p.IsMainParty) || p.IsGarrison || p.IsMilitia ||
                    !(p.MapFaction is Kingdom k) || !totals.TryGetValue(k, out var r)) continue;
                r.Parties++;
                r.Field += Men(p);
                r.Wounded += p.MemberRoster?.TotalWounded ?? 0;
            }
            foreach (var s in Forts)
            {
                if (!(s.MapFaction is Kingdom k) || !totals.TryGetValue(k, out var r)) continue;
                r.Garrison += Men(s.Town.GarrisonParty);
                r.Militia += Militia(s);
            }
            return totals.Values.OrderByDescending(r => r.Total).ToArray();
        }

        internal IEnumerable<Record> Diplomacy()
        {
            // Use the kingdoms' own active lists, even when the player is independent.
            var realms = Balance().OrderBy(r => r.Kingdom.Name.ToString()).ToArray();
            for (int i = 0; i < realms.Length; i++)
            for (int j = i + 1; j < realms.Length; j++)
            {
                var a = realms[i];
                var b = realms[j];
                var left = a.Kingdom;
                var right = b.Kingdom;
                bool war = left.FactionsAtWarWith?.Contains(right) == true || right.FactionsAtWarWith?.Contains(left) == true;
                bool allied = left.AlliedKingdoms?.Contains(right) == true || right.AlliedKingdoms?.Contains(left) == true;
                bool known = left.FactionsAtWarWith != null && right.FactionsAtWarWith != null &&
                    left.AlliedKingdoms != null && right.AlliedKingdoms != null;
                string status = war ? "交战" : allied ? "结盟" : known ? "和平" : "未知";
                yield return new Record {
                    Title = $"{left.Name} · {right.Name}", Summary = status,
                    Name = status, Subtitle = $"{left.Name} · {right.Name}",
                    Tags = war ? "战争 开战 敌对" : allied ? "同盟 盟友 联盟" : "",
                    Sort = war ? 0 : allied ? 1 : known ? 2 : 3,
                    Facts = new[] {
                        ("王国甲", $"{left.Name}"), ("总兵力", $"{a.Total:N0} 人"), ("军团", $"{a.Armies.Length} 支"),
                        ("王国乙", $"{right.Name}"), ("总兵力", $"{b.Total:N0} 人"), ("军团", $"{b.Armies.Length} 支")
                    }
                };
            }
        }

        internal Place Nearby(CampaignVec2 position)
        {
            if (!Place.Valid(position)) return new Place("位置未知");
            float best = float.MaxValue;
            Settlement nearest = null;
            foreach (var s in Forts)
            {
                var q = s.Position;
                if (!Place.Valid(q)) continue;
                float dx = q.X - position.X, dy = q.Y - position.Y;
                float distance = dx * dx + dy * dy;
                if (distance < best) { best = distance; nearest = s; }
            }
            return new Place(nearest == null ? "野外" : $"在{nearest.Name}附近");
        }

        internal Place PartyAt(MobileParty party)
        {
            if (party == null || !party.IsActive) return new Place("部队位置未知");
            var target = party.AttachedTo != null && party.AttachedTo.IsActive ? party.AttachedTo : party;
            var s = target.CurrentSettlement;
            if (s != null) return new Place(s.Name.ToString());
            if (!Place.Valid(target.Position)) return new Place("位置未知");
            string label = null;
            if (target.Army?.LeaderParty == target)
            {
                // Match the vanilla kingdom army screen, including village landmarks and localization.
                try { label = CampaignUIHelper.GetPartyLocationText(target); }
                catch (Exception) { /* An incomplete map can lack a valid native landmark. */ }
            }
            if (string.IsNullOrWhiteSpace(label)) label = Nearby(target.Position).Label;
            return new Place((target.IsCurrentlyAtSea ? "海上 · " : "") + label);
        }

        private static Place Unknown(Hero h, string state)
        {
            var last = h.LastKnownClosestSettlement;
            return new Place(state + (last == null ? " · 位置未知" : $" · 上次记录在{last.Name}附近"));
        }

        internal Place HeroAt(Hero h)
        {
            if (h.IsPrisoner)
            {
                var captor = h.PartyBelongedToAsPrisoner;
                if (captor != null && captor.IsSettlement && captor.Settlement != null)
                    return new Place("囚于" + captor.Settlement.Name);
                if (captor != null && captor.IsMobile && captor.MobileParty != null)
                {
                    var cell = PartyAt(captor.MobileParty);
                    return new Place("被俘 · " + cell.Label);
                }
                return Unknown(h, "被俘");
            }
            if (h.IsFugitive) return Unknown(h, "逃亡");
            if (h.PartyBelongedTo != null)
            {
                var loc = PartyAt(h.PartyBelongedTo);
                return new Place("随队 · " + loc.Label);
            }
            if (h.IsTraveling) return Unknown(h, "转移中");
            if (h.IsNotSpawned) return Unknown(h, "尚未出现");
            var seat = h.CurrentSettlement ?? h.StayingInSettlement;
            if (seat != null) return new Place(seat.Name.ToString());
            return Unknown(h, "行踪未明");
        }

        internal Record Person(Hero h)
        {
            var place = HeroAt(h);
            string role = h.IsLord ? (h.IsChild ? "贵族子女" : "贵族") : (h.IsPlayerCompanion ? "已招募同伴" : "流浪者");
            string clan = h.Clan?.Name?.ToString() ?? "无家族";
            string faction = h.Clan?.Kingdom?.Name?.ToString() ?? "无王国";
            string party = h.IsPrisoner ? h.PartyBelongedToAsPrisoner?.Name?.ToString() : h.PartyBelongedTo?.Name?.ToString();
            var facts = new List<(string, string)> { ("所属王国", faction), ("所属家族", clan) };
            if (party != null) facts.Add((h.IsPrisoner ? "拘押方" : "所在部队", party));
            facts.Add(("所在位置", place.Label));
            return new Record {
                Subject = h,
                Title = $"{h.Name}", Summary = place.Label, Subtitle = role,
                Tags = $"{clan} {faction} {role} {party}", Facts = facts.ToArray(), Location = place
            };
        }

        internal static IEnumerable<Hero> People(bool nobles) =>
            Hero.AllAliveHeroes.Where(h => h != null && h != Hero.MainHero && h.IsAlive && !h.IsDisabled && !h.IsTemplate &&
                (nobles ? h.IsLord : (!h.IsLord && (h.IsWanderer || h.IsPlayerCompanion)))).Distinct();

        internal static readonly string[] Metrics = { "忠诚度", "治安", "驻军", "民兵", "繁荣度", "粮食" };
        internal Record Fort(Settlement s, int metric)
        {
            var town = s.Town;
            int soldiers = Men(town.GarrisonParty), militia = Militia(s);
            double[] values = { town.Loyalty, town.Security, soldiers, militia, town.Prosperity, town.FoodStocks };
            var place = new Place(s.Name.ToString());
            string owner = s.OwnerClan?.Name?.ToString() ?? "无家族";
            string siege = s.IsUnderSiege ? "围城中 · " : "";
            return new Record {
                Subject = s,
                Title = $"{s.Name} · {Faction(s)}", Summary = $"{Metrics[metric]} {values[metric]:0.#}",
                Name = $"{s.Name}", Subtitle = $"{Kind(s)} · {siege}{Faction(s)}",
                Tags = $"{owner} {Kind(s)} {siege}", Sort = values[metric], Location = place,
                Facts = new[] {
                    ("领主家族", owner),
                    ("守军合计", $"{soldiers + militia} 人"),
                    ("驻军 / 民兵", $"{soldiers} / {militia}"),
                    ("忠诚 / 治安", $"{town.Loyalty:0.0} / {town.Security:0.0}"),
                    ("繁荣度", $"{town.Prosperity:0.0}"),
                    ("粮食储量", $"{town.FoodStocks:0.0} / {town.FoodStocksUpperLimit()}"),
                    ("每日粮食", $"{town.FoodChange:+0.0;-0.0;0.0}")
                }
            };
        }

        internal Record Force(Army army)
        {
            var place = PartyAt(army.LeaderParty);
            string leader = (army.LeaderParty.LeaderHero ?? army.ArmyOwner)?.Name?.ToString() ?? "未知统帅";
            string faction = army.Kingdom?.Name?.ToString() ?? "无王国";
            var parties = army.Parties.Concat(new[] { army.LeaderParty }).Where(p => p != null && p.IsActive).Distinct().ToList();
            var together = parties.Where(p => p == army.LeaderParty || p.AttachedTo == army.LeaderParty).Sum(Men);
            return new Record {
                Subject = army,
                Title = $"{leader} · {army.TotalManCount} 人", Summary = place.Label,
                Name = $"{army.Name}", Subtitle = faction,
                Tags = $"{faction} {army.Name}", Sort = army.TotalManCount, Location = place,
                Facts = new[] {
                    ("统帅", leader), ("军团人数", $"{army.TotalManCount} 人"),
                    ("已集结", $"{together} 人"), ("编入部队", $"{parties.Count} 支"),
                    ("凝聚力", $"{army.Cohesion:0.0}"), ("统帅位置", place.Label)
                }
            };
        }
    }
}
