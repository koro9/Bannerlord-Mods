// Synthetic campaign for exercising payment, ejection, cooldown and stale-confirmation paths.
using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace TaleWorlds.CampaignSystem
{
    public class CampaignTime { public static CampaignTime Now = new(); public double ToDays; public double ToHours => ToDays * 24; }
    public partial class IDataStore
    {
        public bool IsLoading;
        public string Value;
        public void SyncData(string key, ref string data) { if (IsLoading) data = Value; else Value = data; }
    }
}
namespace TaleWorlds.CampaignSystem.Actions
{
    public static class ChangeClanInfluenceAction { public static void Apply(Clan clan, float amount) => clan.Influence += amount; }
    public static class LeaveSettlementAction
    {
        public static void ApplyForParty(MobileParty p)
        {
            if (p.CurrentSettlement == null) throw new Exception("duplicate ejection");
            p.CurrentSettlement = null;
            foreach (var child in p.AttachedParties) child.CurrentSettlement = null;
        }
    }
}
namespace TaleWorlds.CampaignSystem.CampaignBehaviors
{
    public class RebellionsCampaignBehavior
    {
        public static int Starts;
        public void StartRebellionEvent(Settlement town)
        {
            Starts++;
            town.OwnerClan = new Clan { IsRebelClan = true };
        }
    }
}
namespace RoyalAuthority
{
    public sealed partial class Authority : IPanelSource
    {
        private static readonly Authority Instance = new();
        internal static Authority Current => Compatibility.Supported ? Instance : null;
        private static Kingdom Realm => Clan.PlayerClan.Kingdom;
        internal static void Notice(string text) => InformationManager.Notices++;
        private static object Row(object id, string label, Clan clan = null, string reason = null) => id;
        private void Choose(string title, string help, IEnumerable<object> rows, Action<object> next) { Choices = rows.ToList(); Next = next; }
        private void Confirm(string title, string help, Action confirm) { Accept = confirm; }
        internal static int Actions;
        internal void Perform(Action action) => action();
        string IPanelSource.Resources => "100";
        void IPanelSource.Decorate(Record item)
        {
            if (item.Subject is Army army) OfferDisband(item, army);
            if (item.Subject is Settlement fort && fort.IsCastle)
            {
                item.Secondary = "委任攻城";
                item.Second = () => Actions++;
            }
        }
        IEnumerable<Record> IPanelSource.List(Section section, int sort, bool cooling)
        {
            if (section == Section.Command)
            {
                foreach (var row in CommandArmies()) yield return row;
                yield break;
            }
            if (section == Section.Marriage || section == Section.Patrol)
            {
                foreach (var item in section == Section.Marriage ? MarriageRows() : PatrolRows()) yield return item;
                yield break;
            }
            yield return new Record { Title = "test", First = () => Actions++ };
        }

        internal static void CheckIntrigue(Action<bool, string> check)
        {
            var a = new Authority();
            var price = Price.Quote(true, true, 15);
            check(price.Gold == 12500 && price.Influence == 50 && price.Total == 25000, "double conflict");
            check(Price.Quote(true, false, 45).Total == 100000 && Price.Quote(false, true, 45).Total == 100000, "single conflict");
            check(Price.Quote(false, false, 95).Total == 900000, "matching cultures");
            check(Price.Quote(true, true, 0).Total == 15000, "lower bound");
            check(Enumerable.Range(0, 100).All(i => Price.Quote(true, false, i).Total <= Price.Quote(true, false, i+1).Total), "loyalty curve");
            check(price.Pay(Payment.Mixed, 20.9f).Gold == 20000 && price.Pay(Payment.Mixed, 20.9f).Influence == 20, "whole points");
            check(price.Pay(Payment.Mixed, -3).Gold == 25000 && price.Pay(Payment.Gold, 90).Influence == 0, "gold conversion");
            check(!price.Fits(12500,49) && !price.Fits(12499,50) && price.Fits(12500,50), "exact funds");
            var local = new CultureObject { Name = "local" };
            var foreign = new CultureObject { Name = "foreign" };
            var realm = new Kingdom { Culture = foreign, Name = "realm" };
            var other = new Clan { Kingdom = realm, Culture = foreign };
            var town = new Settlement { StringId = "a;,b", Culture = local, IsTown = true, Name = "city",
                Town = new Town { Loyalty = 15, GarrisonParty = new MobileParty() }, OwnerClan = other, MapFaction = realm };
            var general = new MobileParty { CurrentSettlement = town, IsLordParty = true, MapFaction = realm };
            var support = new MobileParty { CurrentSettlement = town, IsLordParty = true, MapFaction = realm };
            var trader = new MobileParty { CurrentSettlement = town, MapFaction = realm };
            general.Army = new Army { LeaderParty = general };
            general.AttachedParties.Add(support);
            town.Parties.AddRange(new[] { support, trader, general });
            Clan.PlayerClan.Kingdom = realm;
            check(a.Blocked(town) == null, "same kingdom, other clan");
            var city2 = new Settlement { StringId = "other", Name = "second", OwnerClan = other, Culture = foreign,
                MapFaction = realm, IsTown = true, Town = new Town { Loyalty = 5, GarrisonParty = new MobileParty() } };
            Settlement.All.Clear();
            Settlement.All.AddRange(new[] { city2, town });
            check(a.Targets(0,false).First().Name == "city", "rank by full payment");
            check(a.Targets(1,false).First().Name == "second", "rank by loyalty");
            check(a.Targets(2,false).All(r => r.Matches("realm")), "kingdom search");
            other.IsRebelClan = true;
            check(a.Blocked(town) != null, "no repeat revolt in rebel settlement");
            other.IsRebelClan = false;
            check(a.Blocked(new Settlement { IsCastle = true }) != null, "no castles");
            town.OwnerClan = Clan.PlayerClan;
            check(a.Blocked(town) != null, "no own town");
            town.OwnerClan = other;
            town.IsUnderSiege = true;
            check(a.Blocked(town) != null, "no sieges");
            town.IsUnderSiege = false;
            Clan.PlayerClan.Kingdom = null;
            Clan.PlayerClan.Influence = 300;
            Hero.MainHero.Gold = 24999;
            var cash = price.Pay(Payment.Gold,0);
            a.Revolt(town, other, realm, price, Payment.Gold, cash);
            check(town.OwnerClan == other && general.CurrentSettlement == town && Hero.MainHero.Gold == 24999, "no side effects without funds");
            Hero.MainHero.Gold++;
            town.Town.Loyalty = 30;
            a.Revolt(town, other, realm, price, Payment.Gold, cash);
            check(general.CurrentSettlement == town && Hero.MainHero.Gold == 25000, "revalidate price");
            town.Town.Loyalty = 15;
            check(AvailableInfluence == 0 && a.Blocked(town) == null, "independent player");
            a.Revolt(town, other, realm, price, Payment.Gold, cash);
            check(town.OwnerClan.IsRebelClan && Hero.MainHero.Gold == 0 && Clan.PlayerClan.Influence == 300, "independent cash purchase");
            check(general.CurrentSettlement == null && support.CurrentSettlement == null && trader.CurrentSettlement == town, "only former lord parties leave");
            town.OwnerClan = other;
            var data = new IDataStore();
            a.SyncRebellions(data);
            data.IsLoading = true;
            var loaded = new Authority();
            loaded.SyncRebellions(data);
            check(loaded.Blocked(town) != null && loaded.cooldowns.Days(town.StringId, 0) == 30, "persist cooldown");
            check(loaded.cooldowns.Days("other", 0) == 0, "no global cooldown");
            check(loaded.Targets(0,true).Count() == 1 && loaded.Targets(0,false).Single().Name == "second", "separate cooldown list");
            CampaignTime.Now.ToDays = 30;
            check(loaded.Blocked(town) == null, "cooldown expires");
            Clan.PlayerClan.Kingdom = realm;
            Clan.PlayerClan.Influence = 20;
            Hero.MainHero.Gold = 20000;
            loaded.Revolt(town, other, realm, price, Payment.Mixed, price.Pay(Payment.Mixed,20));
            check(Hero.MainHero.Gold == 0 && Clan.PlayerClan.Influence == 0, "mixed payment");
            check(TaleWorlds.CampaignSystem.CampaignBehaviors.RebellionsCampaignBehavior.Starts == 2, "two valid starts only");
            var normal = Estimate(city2);
            Hero.MainHero.Gold = normal.Gold;
            Clan.PlayerClan.Influence = normal.Influence + 1;
            loaded.Revolt(city2, other, realm, normal, Payment.Standard, normal);
            check(Hero.MainHero.Gold == 0 && Clan.PlayerClan.Influence == 1 && city2.OwnerClan.IsRebelClan, "standard payment");
        }
    }
}
