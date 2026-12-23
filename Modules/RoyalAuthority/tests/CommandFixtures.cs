// Simulated orders and conversation callbacks. No native game code or real save is executed.
using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.BarterSystem.Barterables;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace TaleWorlds.CampaignSystem
{
    public partial class IDataStore
    {
        public Dictionary<string, object> Saved = new();
        public void SyncData<T>(string key, ref T data)
        {
            if (!IsLoading) Saved[key] = data;
            else if (Saved.TryGetValue(key, out var value)) data = (T)value;
        }
    }
    public partial class Clan
    {
        public bool IsNoble = true, IsEliminated, IsUnderMercenaryService;
        public List<Hero> Heroes = new();
        public Hero Leader;
        public int Tier;
        public Kingdom MapFaction => Kingdom;
    }
    public partial class Hero
    {
        public static Hero OneToOneConversationHero;
        public Hero Spouse;
        public bool IsActive = true, IsFemale;
        public float Age = 22;
        public CultureObject Culture => Clan.Culture;
        public bool CanMarry() => !IsChild && Spouse == null;
        public int GetSkillValue(int skill) => skill;
        public float GetRelationWithPlayer() => 1;
        public Hero CharacterObject => this;
    }
    public static class FactionManager
    {
        public static bool IsAtWarAgainstFaction(Kingdom a, Kingdom b) => a != b;
    }
    public partial class Campaign
    {
        public List<MobileParty> BanditParties = new();
        public Campaign Models => this;
        public Campaign MarriageModel => this;
        public bool IsClanSuitableForMarriage(Clan c) => c.IsNoble;
        public bool IsSuitableForMarriage(Hero h) => h.CanMarry();
        public bool IsCoupleSuitableForMarriage(Hero a, Hero b) => a.IsFemale != b.IsFemale;
        public Clan GetClanAfterMarriage(Hero a, Hero b) => a.IsFemale ? b.Clan : a.Clan;
        public Campaign ConversationManager => this;
        public bool IsConversationInProgress;
        public Campaign BarterManager => this;
        public bool CanTrade = true;
        public bool CanPlayerBarterWithHero(Hero h) => CanTrade;
        public bool InitializeMarriageBarterContext(Barterable b, object data, object context) => true;
        public MarriageBarterable Offer;
        public Func<Barterable, object, object, bool> Filter;
        public void StartBarterOffer(Hero a, Hero b, PartyBase first, PartyBase other,
            Func<Barterable, object, object, bool> InitContext, IEnumerable<Barterable> defaultBarterables)
        {
            Offer = (MarriageBarterable)defaultBarterables.Single();
            Filter = InitContext;
        }
    }
    public partial class CampaignGameStarter
    {
        public Dictionary<string, Action> Actions = new();
        public Func<bool> Greeting;
        public void AddDialogLine(string id, string input, string output, string text, Func<bool> condition, Action action, int priority = 100)
        {
            if (input == "start") Greeting = condition;
            Actions.Add(id, action);
        }
        public void AddPlayerLine(string id, string input, string output, string text, Func<bool> condition, Action action) => Actions.Add(id, action);
    }
}
namespace TaleWorlds.CampaignSystem.Settlements
{
    public partial class Settlement
    {
        public List<Village> BoundVillages = new();
        public bool IsUnderRaid;
    }
    public class Village { public Settlement Settlement; }
}
namespace TaleWorlds.CampaignSystem.Party
{
    public class Raid
    {
        public bool IsRaid = true;
        public Raid AttackerSide => this;
        public PartyBase LeaderParty;
        public IEnumerable<(PartyBase Party, int Index)> Parties => new[] { (LeaderParty, 0) };
    }
    public enum AiBehavior { PatrolAroundPoint, EngageParty, Flee }
    public partial class MobileParty
    {
        public bool IsDisbanding, IsBandit, IsBanditBossParty, IsDisorganized, IsInRaftState, IsInNavalAutoTravel;
        public bool HasLandNavigationCapability = true, HasNavalNavigationCapability;
        public int NavigationCapability, Food = 4;
        public int GetNumDaysForFoodToLast() => Food;
        public MobileParty Ai => this;
        public bool IsDisabled, DoNotMakeNewDecisions, RethinkAtNextHourlyTick;
        public PartyBase Party = new();
        public AiBehavior DefaultBehavior, ShortTermBehavior;
        public static bool IsFleeBehavior(AiBehavior b) => b == AiBehavior.Flee;
        public MobileParty TargetParty;
        public Settlement TargetSettlement;
        public void SetMovePatrolAroundSettlement(Settlement s, int nav, bool port)
        { TargetParty = null; TargetSettlement = s; DefaultBehavior = AiBehavior.PatrolAroundPoint; }
        public void SetMoveEngageParty(MobileParty other, int nav)
        { TargetParty = other; TargetSettlement = null; DefaultBehavior = AiBehavior.EngageParty; }
    }
}
namespace TaleWorlds.CampaignSystem.BarterSystem.Barterables
{
    public class Barterable { public bool Offered; public void SetIsOffered(bool value) => Offered = value; }
    public class MarriageBarterable : Barterable
    {
        public Hero Owner, HeroBeingProposedTo, ProposingHero;
        public MarriageBarterable(Hero leader, PartyBase party, Hero candidate, Hero relative)
        { Owner = leader; HeroBeingProposedTo = candidate; ProposingHero = relative; }
    }
}
namespace TaleWorlds.CampaignSystem.Conversation
{
    public record ConversationCharacterData(Hero Hero, PartyBase Party);
    public static class CampaignMapConversation
    {
        public static void OpenConversation(ConversationCharacterData player, ConversationCharacterData other)
            => Hero.OneToOneConversationHero = other.Hero;
    }
}
namespace TaleWorlds.Core
{
    public static class DefaultSkills { public const int Steward=1, Leadership=2, Charm=3, Tactics=4, Riding=5, Medicine=6; }
}
namespace TaleWorlds.Localization
{
    public static class MBTextManager { public static void SetTextVariable(string key, string name) { } }
}
namespace RoyalAuthority
{
    public sealed partial class Authority
    {
        private List<object> Choices;
        private Action<object> Next;
        private Action Accept;
        private void Safe(Action action) => action();
        private static bool Ruler;
        private static bool Controls(Clan c) => c == Clan.PlayerClan || Ruler && c.Kingdom == Realm;
        private static bool Free(MobileParty p) => p.IsLordParty && !p.IsMainParty && p.Army == null && p.MapEvent == null;
        private static int Weekly;
        private static int Cost(MobileParty main, MobileParty p) => Weekly;
    }
}
