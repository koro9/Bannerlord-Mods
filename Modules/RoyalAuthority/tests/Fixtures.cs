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
        public float DistanceSquared(CampaignVec2 b) => (X-b.X)*(X-b.X)+(Y-b.Y)*(Y-b.Y);
        public bool IsValid() => X != -1;
    }
    public class CultureObject { public string Name; public List<int> RebelliousHeroTemplates = new() { 1 }; }
    public partial class Clan { public static Clan PlayerClan = new(); public float Influence; public CultureObject Culture; public bool IsRebelClan; public Kingdom Kingdom; public string Name; }
    public class Kingdom
    {
        public static List<Kingdom> All = new();
        public List<Army> Armies = new();
        public List<Kingdom> FactionsAtWarWith = new();
        public List<Kingdom> AlliedKingdoms = new();
        public bool IsEliminated;
        public CultureObject Culture;
        public float CurrentTotalStrength;
        public string Name;
    }
    public class Army
    {
        public bool IsDispersing;
        public List<MobileParty> Parties = new();
        public MobileParty LeaderParty;
        public Hero ArmyOwner;
        public int TotalManCount;
        public Kingdom Kingdom;
        public string Name;
        public float Cohesion;
    }
    public partial class Hero
    {
        public static List<Hero> AllAliveHeroes = new();
        public static Hero MainHero;
        public int Gold;
        public void ChangeHeroGold(int amount) => Gold += amount;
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
    public partial class Settlement
    {
        public static List<Settlement> All = new();
        public static Settlement CurrentSettlement;
        public string StringId;
        public List<MobileParty> Parties = new();
        public PartyBase Party = new();
        public CultureObject Culture;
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
        public Raid MapEvent; public object SiegeEvent; public float EstimatedStrength;
        public Settlement Settlement;
        public MobileParty MobileParty;
    }
    public class Roster { public int TotalManCount, TotalWounded; }
    public partial class MobileParty
    {
        public static List<MobileParty> All = new();
        public static MobileParty MainParty = new();
        public List<MobileParty> AttachedParties = new();
        public object MapEvent, SiegeEvent;
        public Army Army;
        public CampaignVec2 Position;
        public Settlement CurrentSettlement;
        public string Name;
        public Kingdom MapFaction;
        public string NativeLocation;
        public MobileParty AttachedTo;
        public Hero LeaderHero;
        public Roster MemberRoster;
        public bool IsActive = true, IsLordParty, IsMainParty, IsMilitia, IsGarrison, IsCurrentlyAtSea;
    }
}
namespace TaleWorlds.CampaignSystem.ViewModelCollection
{
    public static class CampaignUIHelper
    {
        public static string GetPartyLocationText(MobileParty party) => party.NativeLocation;
    }
}
