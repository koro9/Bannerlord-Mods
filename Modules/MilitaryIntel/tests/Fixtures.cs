// Minimal synthetic campaign objects for exercising the shipped queries offline.
using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace TaleWorlds.Library
{
    public class DataSourceProperty : Attribute { }
    public class MBBindingList<T> : List<T> { }
    public class ViewModel { public void OnFinalize() { } protected void OnPropertyChanged(string property) { } }
}
namespace TaleWorlds.CampaignSystem
{
    public record struct CampaignVec2(float X, float Y)
    {
        public bool IsValid() => X != -1;
    }
    public class Clan { public Kingdom Kingdom; public string Name; }
    public class Kingdom
    {
        public static List<Kingdom> All = new();
        public List<Army> Armies = new();
        public bool IsEliminated;
        public float CurrentTotalStrength;
        public string Name;
    }
    public class Army
    {
        public List<MobileParty> Parties = new();
        public MobileParty LeaderParty;
        public Hero ArmyOwner;
        public int TotalManCount;
        public Kingdom Kingdom;
        public string Name;
        public float Cohesion;
    }
    public class Hero
    {
        public static List<Hero> AllAliveHeroes = new();
        public static Hero MainHero;
        public string Name;
        public bool IsAlive = true, IsLord, IsDisabled, IsTemplate, IsWanderer, IsPlayerCompanion, IsChild,
            IsPrisoner, IsTraveling, IsFugitive, IsNotSpawned;
        public Settlement CurrentSettlement, StayingInSettlement, LastKnownClosestSettlement;
        public MobileParty PartyBelongedTo;
        public PartyBase PartyBelongedToAsPrisoner;
        public Clan Clan;
    }
}
namespace TaleWorlds.CampaignSystem.Settlements
{
    public class Settlement
    {
        public static List<Settlement> All = new();
        public CampaignVec2 Position;
        public string Name;
        public Kingdom MapFaction;
        public Clan OwnerClan;
        public bool IsTown, IsCastle, IsUnderSiege;
        public float Militia;
        public Town Town;
    }
    public class Town
    {
        public MobileParty GarrisonParty;
        public float Loyalty, Security, Prosperity, FoodStocks, FoodChange;
        public int FoodStocksUpperLimit() => 300;
    }
}
namespace TaleWorlds.CampaignSystem.Party
{
    public class PartyBase
    {
        public string Name;
        public bool IsMobile, IsSettlement;
        public Settlement Settlement;
        public MobileParty MobileParty;
    }
    public class Roster { public int TotalManCount, TotalWounded; }
    public class MobileParty
    {
        public static List<MobileParty> All = new();
        public CampaignVec2 Position;
        public Settlement CurrentSettlement;
        public string Name;
        public Kingdom MapFaction;
        public MobileParty AttachedTo;
        public Hero LeaderHero;
        public Roster MemberRoster;
        public bool IsActive = true, IsLordParty, IsMainParty, IsMilitia, IsGarrison, IsCurrentlyAtSea;
    }
}
