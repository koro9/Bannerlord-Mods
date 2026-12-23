// Small in-memory substitutes for the game. No TaleWorlds binaries are loaded by these tests.
using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace CustomEliteTroops
{
    internal static class Compatibility { internal static bool Matches() => true; }

}
namespace TaleWorlds.ModuleManager { public static class ModuleHelper { public static string GetModuleFullPath(string name) => AppContext.BaseDirectory; } }
namespace TaleWorlds.Library
{
    public class DataSourcePropertyAttribute : Attribute {}
    public class MBBindingList<T> : List<T> {}
    public class ViewModel { public void OnPropertyChanged(string name) {} public virtual void OnFinalize() {} }
}
namespace TaleWorlds.Localization
{
    public class TextObject(string name) { public override string ToString() => name.Replace("{=!}", ""); }
}
namespace TaleWorlds.ObjectSystem
{
    public class MBObjectManager
    {
        public static readonly MBObjectManager Instance = new();
        public readonly Dictionary<string,object> Items = new();
        public T GetObject<T>(string id) where T:class => Items.GetValueOrDefault(id) as T;
        public IEnumerable<T> GetObjectTypeList<T>() => Items.Values.OfType<T>();
    }
}
namespace TaleWorlds.MountAndBlade
{
    public static class MBItem
    {
        public static ItemObject.ItemUsageSetFlags GetItemUsageSetFlags(string usage) =>
            usage == "foot" ? ItemObject.ItemUsageSetFlags.RequiresNoMount : 0;
    }
}
namespace TaleWorlds.Core.ViewModelCollection
{
    public class CharacterViewModel : TaleWorlds.Library.ViewModel
    {
        public bool IsTableauEnabled;
        public void FillFrom(CharacterObject troop,int seed) {}
        public void SetEquipment(Equipment set) {}
    }
}
namespace TaleWorlds.Core
{
    public static class MBSaveLoad { public static bool IsUpdatingGameVersion; }
    public enum FormationClass { Infantry, Ranged, Cavalry, HorseArcher }
    public enum ItemFlags { NotUsableByMale=1 }
    public enum WeaponFlags { CantReloadOnHorseback=1 }
    public enum EquipmentIndex { Cape=9, Horse=10, HorseHarness=11 }
    public class HorseComponent { public bool IsRideable=true; public int Maneuver,Speed; public Monster Monster=new(); }
    public class Monster { public int FamilyType; }
    public class ArmorComponent { public int FamilyType,ArmArmor,HeadArmor,BodyArmor,LegArmor; }
    public class WeaponComponentData
    {
        public bool IsMeleeWeapon,IsRangedWeapon;
        public string ItemUsage="all";
        public WeaponFlags WeaponFlags;
        public int SwingDamage,ThrustDamage,MissileSpeed,WeaponLength,Accuracy,SwingSpeed,BodyArmor;
        public int MissileDamage => ThrustDamage;
        public short MaxDataValue;
    }
    public class ItemObject
    {
        public enum ItemTypeEnum { OneHandedWeapon, TwoHandedWeapon, Polearm, Bow, Arrows, Crossbow, Bolts, Thrown, Sling, SlingStones, Shield, HorseHarness, Horse, BodyArmor }
        public enum ItemUsageSetFlags { RequiresNoMount=2,RequiresMount=1 }
        public TextObject Name;
        public string StringId;
        public bool IsReady=true, IsCraftedByPlayer, NotMerchandise, MultiplayerItem;
        public ItemFlags ItemFlags;
        public int Value;
        public float Weight, Tierf;
        public ItemTypeEnum Type;
        public CultureObject Culture;
        public ArmorComponent ArmorComponent;
        public HorseComponent HorseComponent;
        public WeaponComponentData PrimaryWeapon;
        public IEnumerable<WeaponComponentData> Weapons => new[]{PrimaryWeapon};
    }
    public readonly struct EquipmentElement(ItemObject item)
    {
        public readonly ItemObject Item=item;
        public int GetModifiedHeadArmor()=>Item?.ArmorComponent?.HeadArmor??0;
        public int GetModifiedBodyArmor()=>Item?.ArmorComponent?.BodyArmor??0;
        public int GetModifiedArmArmor()=>Item?.ArmorComponent?.ArmArmor??0;
        public int GetModifiedLegArmor()=>Item?.ArmorComponent?.LegArmor??0;
        public int GetModifiedMountBodyArmor()=>GetModifiedBodyArmor();
        public float GetEquipmentElementWeight()=>Item?.Weight??0;
    }
    public class Equipment(Equipment.EquipmentType type)
    {
        public enum EquipmentType { Battle }
        private readonly EquipmentElement[] items=new EquipmentElement[12];
        public EquipmentType Type => type;
        public EquipmentElement this[EquipmentIndex i] { get=>items[(int)i]; set=>items[(int)i]=value; }
        public void FillFrom(Equipment other) => other.items.CopyTo(items,0);
        public bool IsEquipmentEqualTo(Equipment other) => items.SequenceEqual(other.items);
        public static bool IsItemFitsToSlot(EquipmentIndex i, ItemObject item) => true;
        private IEnumerable<EquipmentElement> Armor => items.Skip(5).Take(5);
        public float GetHeadArmorSum()=>Armor.Sum(i=>i.GetModifiedHeadArmor());
        public float GetHumanBodyArmorSum()=>Armor.Sum(i=>i.GetModifiedBodyArmor());
        public float GetArmArmorSum()=>Armor.Sum(i=>i.GetModifiedArmArmor());
        public float GetLegArmorSum()=>Armor.Sum(i=>i.GetModifiedLegArmor());
        public float GetTotalWeightOfArmor(bool human)=>human ? Armor.Sum(i=>i.GetEquipmentElementWeight()) : items[11].GetEquipmentElementWeight();
    }
    public class SkillObject {}
    public static class DefaultSkills
    {
        public static readonly SkillObject OneHanded=new(), TwoHanded=new(), Polearm=new(), Bow=new(),
            Crossbow=new(), Throwing=new(), Riding=new(), Athletics=new();
    }
    public class SkillMap : Dictionary<SkillObject,int>
    {
        public IEnumerable<SkillObject> GetProperties()=>Keys;
        public void SetPropertyValue(SkillObject key,int value)=>this[key]=value;
    }
    public class MBCharacterSkills { public readonly SkillMap Skills=new(); }
    public class BasicCharacterObject
    {
        private TextObject _basicName = new("original");
        private bool _isMounted=false, _isRanged=false;
        private readonly MBCharacterSkills skills=new();
        public TextObject Name=>_basicName;
        public bool IsMounted=>_isMounted;
        public bool IsRanged=>_isRanged;
        public int Race,DefaultFormationGroup;
        public bool IsFemale;
        public CultureObject Culture;
        public object BodyPropertyRange {get;protected set;} = new();
        public FormationClass DefaultFormationClass {get;protected set;}
        public MBCharacterSkills GetDefaultCharacterSkills()=>skills;
        public int GetSkillValue(SkillObject skill)=>skills.Skills.GetValueOrDefault(skill);
    }
}
namespace TaleWorlds.CampaignSystem.GameComponents
{
    public class DefaultPartyWageModel { public virtual int GetCharacterWage(CharacterObject c) => c.Tier * 3; }
}
namespace TaleWorlds.CampaignSystem
{
    public class Campaign
    {
        public static Campaign Current=new();
        public bool TimeControlModeLock;
        public CampaignTimeControlMode TimeControlMode;
        public Campaign Models=>this;
        public GameComponents.DefaultPartyWageModel PartyWageModel;
        public Campaign SaveHandler=>this;
        public bool IsSaving;
    }
    public static class CampaignOptions { public static bool IsIronmanMode; }
    public class CampaignGameStarter : IGameStarter
    {
        public void AddBehavior(CampaignBehaviorBase b) => b.RegisterEvents();
        public void AddModel(GameComponents.DefaultPartyWageModel w) => Campaign.Current.PartyWageModel=w;
    }
    public class CampaignEvents
    {
        public static CampaignEvents OnSessionLaunchedEvent=new();
        public Action<CampaignGameStarter> Start;
        public void AddNonSerializedListener(object instance,Action<CampaignGameStarter> action)=>Start=action;
    }
    public class Hero
    {
        public static Hero MainHero=new();
        public int Gold;
        public bool IsPrisoner;
        public void ChangeHeroGold(int amount)=>Gold+=amount;
    }
    public class CultureObject { public CharacterObject EliteBasicTroop; public TextObject Name=new("帝国"); }
    public class CharacterObject : BasicCharacterObject
    {
        public string StringId;
        public int Tier;
        public bool IsHero,HiddenInEncyclopedia,IsRegular=true;
        public CharacterObject[] UpgradeTargets=Array.Empty<CharacterObject>();
        public Equipment FirstBattleEquipment=new(Equipment.EquipmentType.Battle);
        public IEnumerable<Equipment> BattleEquipments=>new[]{FirstBattleEquipment};
    }
    public abstract class CampaignBehaviorBase
    {
        public abstract void RegisterEvents();
        public abstract void SyncData(IDataStore store);
    }
    public class IDataStore
    {
        public bool IsLoading;
        public Dictionary<string,string> Records=new();
        public void SyncData(string key,ref string value)
        { if (IsLoading) value=Records.GetValueOrDefault(key); else Records[key]=value; }
    }
}
namespace TaleWorlds.CampaignSystem.Roster
{
    public class TroopRoster
    {
        private readonly List<(CharacterObject troop,int n,int w,int xp)> rows=new();
        public int Updates;
        public void UpdateVersion()=>Updates++;
        public int FindIndexOfTroop(CharacterObject c)=>rows.FindIndex(x=>x.troop==c);
        public int GetTroopCount(CharacterObject c)=>rows.Where(x=>x.troop==c).Sum(x=>x.n);
        public int GetElementNumber(int i)=>rows[i].n;
        public int GetElementXp(int i)=>rows[i].xp;
        public int GetElementWoundedNumber(int i)=>rows[i].w;
        public void AddToCounts(CharacterObject c,int n,int woundedCount=0,int xpChange=0)
        {
            int i=FindIndexOfTroop(c);
            if(i>=0){ n+=rows[i].n; woundedCount+=rows[i].w; xpChange+=rows[i].xp; rows.RemoveAt(i); }
            if(n<0 || woundedCount<0 || woundedCount>n || xpChange<0)throw new Exception("bad stack");
            if(n>0) rows.Add((c,n,woundedCount,xpChange));
        }
    }
}
namespace TaleWorlds.CampaignSystem.Party
{
    public class PartyBase
    {
        public object MapEvent;
        public TroopRoster MemberRoster=new(),PrisonRoster=new();
        public void SetLevelMaskIsDirty(){}
        public void SetVisualAsDirty(){}
    }
    public class MobileParty
    {
        public static MobileParty MainParty=new();
        public static List<MobileParty> All=new(){MainParty};
        public PartyBase Party=new();
        public object MapEvent=>Party.MapEvent;
        public TroopRoster MemberRoster=>Party.MemberRoster;
    }
}
namespace TaleWorlds.CampaignSystem.Settlements
{
    public class Settlement { public static List<Settlement> All=new(); public PartyBase Party=new(); }
}
