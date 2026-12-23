using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

namespace TaleWorlds.CampaignSystem.Actions
{
    // Only the native objective-completion path is available to the test assembly.
    public static class DisbandArmyAction
    {
        public static int Calls;
        public static void ApplyByObjectiveFinished(Army army)
        {
            Calls++;
            foreach (var party in army.Parties) party.Army = null;
            army.Parties.Clear();
            army.Kingdom.Armies.Remove(army);
            army.Kingdom = null;
        }
    }
}

namespace RoyalAuthority
{
    public sealed partial class Authority
    {
        internal static void CheckDisband(Action<bool,string> check)
        {
            var a = new Authority();
            var kingdom = new Kingdom { Name = "本国" };
            Kingdom.All = new() { kingdom };
            Clan.PlayerClan = new() { Kingdom = kingdom, Influence = 0 };
            var vassal = new Clan { Kingdom = kingdom, Influence = 75 };
            var hero = new Hero { Name = "统帅", Clan = vassal };
            var leader = new MobileParty { LeaderHero = hero };
            var ally = new MobileParty();
            var army = new Army { LeaderParty = leader, Kingdom = kingdom, Name = "北军" };
            leader.Army = ally.Army = army;
            army.Parties.AddRange(new[]{leader,ally});
            kingdom.Armies.Add(army);
            Ruler = false;
            check(!a.CommandArmies().Any(), "a vassal cannot disband another clan's army");
            hero.Clan = Clan.PlayerClan;
            leader.IsMainParty = true;
            var own = new Intel().Force(army);
            a.OfferDisband(own, army);
            check(own.Disband == null && !a.CommandArmies().Any(), "vassal cannot disband even their own army");
            leader.IsMainParty = false;
            a.orders.Add(new Order { Army = army, Target = new() { Name = "旧目标" }, Deadline = 40 });
            var tracked = a.CommandArmies().Single();
            a.OfferDisband(tracked, army);
            check(tracked.Disband == null, "vassal retains own siege order without permission to disband");
            a.orders.Clear();
            Ruler = true;
            leader.IsMainParty = true;
            a.OfferDisband(own, army);
            check(own.Disband != null, "king can disband own army");
            leader.IsMainParty = false;
            hero.Clan = vassal;
            army.Kingdom = new();
            a.OfferDisband(own, army);
            check(own.Disband == null && !a.CommandArmies().Any(), "king cannot disband foreign army");
            army.Kingdom = kingdom;
            var row = a.CommandArmies().Single();
            var vm = new LedgerVM(_=>{}, a, action=>action(), false);
            vm.ExecuteOpen();
            vm.ExecuteArmies();
            check(vm.HasDisband, "army intel offers disband to ruler");
            ally.MapEvent = new();
            vm.ExecuteCommandPage();
            check(!vm.HasDisband, "member in battle");
            ally.MapEvent = null;
            ally.CurrentSettlement = new() { IsUnderSiege = true };
            a.OfferDisband(row, army);
            check(row.Disband == null, "member inside besieged settlement");
            ally.CurrentSettlement = null;
            leader.SiegeEvent = new();
            a.OfferDisband(row, army);
            check(row.Disband == null, "leader in siege");
            leader.SiegeEvent = null;
            army.IsDispersing = true;
            check(!a.CommandArmies().Any(), "already dispersing");
            army.IsDispersing = false;
            var order = new Order { Army = army, Target = new() { Name = "城" }, Deadline = 50 };
            var other = new Order { Army = new Army(), Target = order.Target, Deadline = 51 };
            a.orders.AddRange(new[]{order,other});
            vm.ExecuteCommandPage();
            check(vm.HasDisband && vm.Entries.Count == 1, "one command row for ordered army");
            vm.ExecuteDisband();
            check(!vm.Reading && a.Accept != null && leader.Army == army && a.orders.Count == 2, "no effect before confirmation");
            var accept = a.Accept;
            ally.SiegeEvent = new();
            accept();
            ally.SiegeEvent = null;
            Ruler = false;
            accept();
            check(leader.Army == army, "losing crown cancels pending disband");
            Ruler = true;
            army.Kingdom = new();
            accept();
            check(leader.Army == army, "army changed kingdoms after prompt");
            army.Kingdom = kingdom;
            leader.LeaderHero = new Hero { Clan = vassal };
            accept();
            leader.LeaderHero = hero;
            vassal.Kingdom = new();
            accept();
            check(!a.CommandArmies().Any() && leader.Army == army && a.orders.Count == 2, "revalidate battle, command, leader and allegiance");
            vassal.Kingdom = kingdom;
            vm.ExecuteOpen();
            vm.ExecuteCommandPage();
            vm.ExecuteDisband();
            a.Accept();
            a.Accept();
            check(TaleWorlds.CampaignSystem.Actions.DisbandArmyAction.Calls == 1 && leader.Army == null && ally.Army == null,
                "release all parties once via objective completion");
            check(a.orders.Single() == other && !a.CommandArmies().Any(), "remove only this army's order");
            check(Clan.PlayerClan.Influence == 0 && vassal.Influence == 75, "no charge and no refund");
        }
    }
}
