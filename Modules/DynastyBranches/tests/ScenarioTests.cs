// Lightweight domain doubles, no engine implementations or game code. These exercise logic without starting Bannerlord.
using System;
using System.Linq;
using System.Collections.Generic;
using DynastyBranches;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.Core;
using TaleWorlds.Localization;
namespace TaleWorlds.Localization { public class TextObject {string s; public TextObject(string x){s=x.Replace("{=!}","");} public override string ToString()=>s;} }
namespace Helpers {
    public static class CharacterHelper {
        public static List<CharacterObject> Pool = new List<CharacterObject>();
        public static CharacterObject GetRandomCompanionTemplateWithPredicate(Func<CharacterObject,bool> predicate) =>
            Pool.FirstOrDefault(predicate);
    }
}
namespace TaleWorlds.Core {
    public static class MBRandom { public static int RandomInt(int min,int max)=>min; }
    public class Banner {
    public uint primary=1,icon=2;
    public Banner(){} public Banner(Banner b){primary=b.primary;icon=b.icon;}
    public uint GetPrimaryColor()=>primary; public uint GetFirstIconColor()=>icon; public bool IsBannerDataListEmpty()=>false;
} }
namespace TaleWorlds.CampaignSystem.Settlements {
    public class Town { public Hero Governor; public bool IsOwnerUnassigned; }
    public class Settlement { public TextObject Name=new TextObject("奥尼拉"); public Clan OwnerClan; public bool IsTown=true,IsCastle,IsUnderSiege; public Town Town=new Town(); }
}
namespace TaleWorlds.CampaignSystem.Election {
    public class SettlementClaimantDecision {public Settlement Settlement;}
    public class SettlementClaimantPreliminaryDecision {public Settlement Settlement;}
}
namespace TaleWorlds.CampaignSystem {
    public class Kingdom { public TextObject Name=new TextObject("王国"); public List<Clan> Clans=new List<Clan>();public Clan RulingClan; public List<object> UnresolvedDecisions=new List<object>();}
    public class Culture {public object BasicTroop=new object();}
    public enum Occupation { Wanderer, Lord }
    public class CharacterObject {
        public string StringId; public Occupation Occupation; public bool IsChildTemplate; public Culture Culture=new Culture();
    }
    public static class HeroCreator {
        public static List<Hero> Created=new List<Hero>();
        public static Hero CreateSpecialHero(CharacterObject t, Settlement seat, int age=-1) {
            var h = new Hero{ IsLord=false, IsActive=false, IsChild=age<Campaign.Current.HeroComesOfAge,
                              SourceId=t.StringId, Culture=t.Culture };
            Created.Add(h);
            return h;
        }
    }
    public class Hero {
        public static readonly List<Hero> All=new List<Hero>();
        public Hero(){All.Add(this);}
        public string SourceId;
        public TextObject Name=new TextObject("测试族长");
        public int Relation;
        public bool IsWanderer=>!IsLord;
        public bool MarriageEnabled=true;
        public bool CanMarry()=>MarriageEnabled && Spouse==null && !IsChild;
        public enum CharacterStates { Active }
        public void SetNewOccupation(Occupation o){ IsLord=o==Occupation.Lord; }
        public void ChangeState(CharacterStates state){ IsActive=state==CharacterStates.Active; }
        public static Hero MainHero; public Clan Clan,CompanionOf; public Hero Spouse;
        public bool IsActive=true,IsLord=true,IsAlive=true,IsChild,IsClanLeader,IsPlayerCompanion,IsPrisoner,IsFugitive,IsTraveling;
        public object GovernorOf,Issue,PartyBelongedTo; public Settlement CurrentSettlement; public int Gold;
        public List<Hero> Children=new List<Hero>(); public Culture Culture=new Culture();
        public void UpdateHomeSettlement(){} public bool CanLeadParty()=>!IsChild;
    }
    public class Clan {
        public static Clan PlayerClan; public static List<Clan> All=new List<Clan>();
        public float Influence;
        public List<Hero> Companions=new List<Hero>();
        public bool IsUnderMercenaryService,IsMinorFaction,IsRebelClan;
        public TextObject EncyclopediaText { get; private set; }
        public int GetRelationWithClan(Clan c)=>Leader.Relation;
        public IEnumerable<Hero> AliveLords => Hero.All.Where(h=>h.Clan==this && h.IsAlive && h.IsLord);
        public Kingdom Kingdom; public Hero Leader; public bool IsEliminated,IsNoble,IsReady; public string StringId;
        public Culture Culture=new Culture(); public object BasicTroop; public Banner Banner=new Banner(); public uint Color,Color2;
        public List<Town> Fiefs=new List<Town>(); public TextObject Name; public int Renown; public Settlement HomeSettlement;
        public void ChangeClanName(TextObject n,TextObject shortName){Name=n;}
        public void UpdateBannerColor(uint a,uint b){}
        public static Clan CreateClan(string id){var c=new Clan{StringId=id};All.Add(c);return c;}
        public void SetInitialHomeSettlement(Settlement s){HomeSettlement=s;} public void SetLeader(Hero h){Leader=h;}
        public void AddRenown(int n,bool notify){Renown+=n;} public void ConsiderAndUpdateHomeSettlement(){}
    }
    public class Campaign {
        public static Campaign Current=new Campaign(); public Campaign Models=>this; public Campaign ClanTierModel=>this;
        public Campaign MarriageModel=>this;
        public bool ClanMarriage=true;
        public bool IsClanSuitableForMarriage(Clan c)=>ClanMarriage && c.IsNoble;
        public bool IsSuitableForMarriage(Hero h)=>h.CanMarry() && h.IsLord;
        public Campaign AgeModel=>this; public int HeroComesOfAge=>21;
        public int CompanionToLordClanStartingTier=>2; public int GetRequiredRenownForTier(int n)=>n*100;
    }
    public class CampaignEventDispatcher {public static CampaignEventDispatcher Instance=new CampaignEventDispatcher(); public void OnClanCreated(Clan c,bool b){c.Leader.Relation=40;}}
}
namespace TaleWorlds.CampaignSystem.Actions {
    public static class EnterSettlementAction {
        public static void ApplyForCharacterOnly(Hero h,Settlement s){h.CurrentSettlement=s;}
    }
    public static class RemoveCompanionAction {
        public static void ApplyByByTurningToLord(Clan house, Hero h) {
            if(!house.Companions.Remove(h)) throw new InvalidOperationException("not a companion");
            h.CompanionOf=null;h.IsPlayerCompanion=false;h.IsActive=false;h.Clan=null;
        }
    }
    public static class ChangeClanInfluenceAction {
        public static void Apply(Clan c,float amount){ c.Influence+=amount; }
    }
    public static class ChangeRelationAction {
        public static void SetRelationBetweenHeroes(Hero player, Hero h, int value, bool notify){
            if(player!=Hero.MainHero || h.Clan==player.Clan) throw new InvalidOperationException("bad relation target");
            h.Relation=value;
        }
    }
    public static class ChangeKingdomAction {public static void ApplyByJoinToKingdom(Clan c,Kingdom k,bool showNotification){c.Kingdom=k;k.Clans.Add(c);}}
    public static class ChangeOwnerOfSettlementAction {public static void ApplyByGift(Settlement s,Hero h){s.OwnerClan.Fiefs.Remove(s.Town);s.OwnerClan=h.Clan;h.Clan.Fiefs.Add(s.Town);}}
    public static class GiveGoldAction {public static void ApplyBetweenCharacters(Hero a,Hero b,int gold,bool quiet){a.Gold-=gold;b.Gold+=gold;}}
}
class Test {
    static int count;
    static void Ok(bool ok,string label){if (!ok) throw new Exception(label);Console.WriteLine("PASS "+label);count++;}
    static void Main(){
        Ok(Rules.Eligibility(false,3,90000,500)!=null,"non-ruler blocked");
        Ok(Rules.Eligibility(true,1,90000,500)!=null,"last fief protected");
        Ok(Rules.Eligibility(true,2,19999,500)!=null,"insufficient gold");
        Ok(Rules.Eligibility(true,2,20000,500)==null,"boundary cost");
        Ok(Rules.Eligibility(true,2,20000,499.99f)!=null,"fractional influence under threshold");
        Ok(Rules.Eligibility(true,2,20000,500.5f)==null,"influence over threshold");
        foreach (var n in new[]{" ","{TAG}","<img>","a\nb",new string('x',25)}) Ok(Rules.NameError(n,x=>false)!=null,"reject invalid name "+count);
        var house=Clan.PlayerClan=Clan.CreateClan("player");house.Name=new TextObject("本家");house.Influence=500;
        var ruler=Hero.MainHero=house.Leader=new Hero{Clan=house,Gold=20000};
        var realm=house.Kingdom=new Kingdom{RulingClan=house};
        var seat=new Settlement{OwnerClan=house};house.Fiefs.Add(seat.Town);house.Fiefs.Add(new Town());
        var founder=new Hero{Clan=house,CurrentSettlement=seat};var spouse=founder.Spouse=new Hero{Clan=house,CurrentSettlement=seat};
        var kid=new Hero{Clan=house,IsChild=true};var adult=new Hero{Clan=house};var other=new Hero{Clan=new Clan(),IsChild=true};
        founder.Children.AddRange(new[]{kid,adult,other});
        Ok(Branch.ValidateName(" 本家 ",null)!=null,"duplicate name");
        Ok(Branch.Family(founder).SequenceEqual(new[]{founder,spouse,kid}),"only spouse and own-clan minor");
        Ok(!Branch.Relative(ruler)&&!Branch.Relative(kid),"exclude self and minor");
        ruler.Spouse=spouse;Ok(!Branch.Relative(spouse),"exclude ruler spouse");ruler.Spouse=null;
        founder.PartyBelongedTo=new object();Ok(Branch.Block(founder)!=null,"party member blocked");founder.PartyBelongedTo=null;
        spouse.GovernorOf=new object();Ok(Branch.Block(founder)!=null,"spouse in office blocked");spouse.GovernorOf=null;
        kid.IsPrisoner=true;Ok(Branch.Block(founder)!=null,"captive child blocked");kid.IsPrisoner=false;
        seat.IsUnderSiege=true;Ok(!Branch.CanGive(seat),"siege blocked");seat.IsUnderSiege=false;
        seat.Town.IsOwnerUnassigned=true;Ok(!Branch.CanGive(seat),"unassigned blocked");seat.Town.IsOwnerUnassigned=false;
        realm.UnresolvedDecisions.Add(new SettlementClaimantDecision{Settlement=seat});Ok(!Branch.CanGive(seat),"vote blocked");realm.UnresolvedDecisions.Clear();
        try{Branch.Create(founder,seat,"支族",house.Banner,new List<Hero>{founder});}catch(InvalidOperationException){}
        Ok(Clan.All.Count==1 && ruler.Gold==20000 && seat.OwnerClan==house,"stale preview rejected before any mutation");
        var branch=Branch.Create(founder,seat,"北境家族",house.Banner,Branch.Family(founder));
        Ok(branch.Leader==founder && branch.Kingdom==realm && seat.OwnerClan==branch,"leader, realm and fief");
        Ok(founder.Clan==branch && spouse.Clan==branch && kid.Clan==branch && adult.Clan==house && other.Clan!=branch,"family transfer boundaries");
        Ok(founder.Gold==20000 && ruler.Gold==0,"funds transferred exactly once");
        Ok(house.Influence==0 && branch.GetRelationWithClan(house)==100,"relative fee and relation after game events");
        Ok(BranchProfile.IsVassal(branch,realm),"registered in kingdom as noble clan");
        realm.Clans.Remove(branch);
        Ok(!BranchProfile.IsVassal(branch,realm),"missing kingdom roster entry rejected");
        realm.Clans.Add(branch);
        branch.IsUnderMercenaryService=true;
        Ok(!BranchProfile.IsVassal(branch,realm),"mercenary status rejected");
        branch.IsUnderMercenaryService=false;
        Ok(branch.EncyclopediaText.ToString().Contains("奥尼拉") && branch.EncyclopediaText.ToString().Contains("亲族"),"family encyclopedia introduction");
        spouse.Spouse=founder;
        Ok(BranchProfile.Report(branch).Contains("暂无适婚成员"),"married founders and minors not counted");
        founder.Relation=61;
        Ok(Branch.CanEdit(branch)&&!Branch.CanEdit(house),"edit scope");
        Branch.Rename(branch,"河东家族");Ok(branch.Name.ToString()=="河东家族","rename");
        Branch.Heraldry(branch,new Banner{primary=42,icon=56});Ok(branch.Banner.primary==42&&house.Banner.primary==1,"independent flag");
        Ok(founder.Relation==61 && house.Influence==0 && ruler.Gold==0,"rename and banner edits do not reset relations or charge");
        branch.Kingdom=new Kingdom();Ok(!Branch.CanEdit(branch),"foreign clan locked");
        var savedId=branch.StringId;
        var restored=new Clan{StringId=savedId,Kingdom=realm};
        Clan.All.Add(restored);
        Ok(Branch.CanEdit(restored),"existing v0.1.0 prefix recognized on a fresh object");
        var unrelated=new Clan{StringId="other",Kingdom=realm};
        Clan.All.Add(unrelated);
        Ok(!Branch.CanEdit(unrelated),"unrelated clan untouched");
        Clan.All.Remove(restored);
        Ok(!Branch.CanEdit(restored),"stale object rejected");
        Ok(Compatibility.Block(true,1,5,8,128017,false,false,false)==null,"matching release");
        Ok(Compatibility.Block(true,1,5,8,0,false,false,false)==null,"build unspecified on matching patch");
        Ok(Compatibility.Block(false,1,5,8,128017,false,false,false)!=null,"early access blocked");
        Ok(Compatibility.Block(true,1,5,7,125802,false,false,false)!=null,"previous game release blocked");
        Ok(Compatibility.Block(true,1,5,9,128017,false,false,false)!=null,"different patch blocked");
        Ok(Compatibility.Block(true,1,5,8,128018,false,false,false)!=null,"different known build blocked");
        Ok(Compatibility.Block(true,1,5,8,128017,true,false,false)!=null,"ironman blocked");
        Ok(Compatibility.Block(true,1,5,8,128017,false,true,false)!=null,"saving blocked");
        Ok(Compatibility.Block(true,1,5,8,128017,false,false,true)!=null,"migration blocked");
        Ok(HeroCreator.Created.Count==0,"family-only path creates no heroes");
        var pool=Helpers.CharacterHelper.Pool;
        Ok(Retinue.Draw()==null,"empty template pool");
        pool.Add(new CharacterObject{StringId="lord",Occupation=Occupation.Lord});
        pool.Add(new CharacterObject{StringId="child",IsChildTemplate=true});
        pool.Add(new CharacterObject{StringId="invalid",Culture=null});
        pool.Add(new CharacterObject{StringId="a"});
        pool.Add(new CharacterObject{StringId="a"});
        Ok(Retinue.Draw()==null,"cannot reuse identical template IDs");
        pool.Add(new CharacterObject{StringId="b"});
        var plan=Retinue.Draw();
        Ok(plan!=null && HeroCreator.Created.Count==0,"planning alone never creates NPCs");
        var seat2=new Settlement{OwnerClan=house};
        house.Fiefs.Add(seat2.Town);
        ruler.Gold=20000;house.Influence=507.5f;
        var cousin=new Hero{Clan=house,CurrentSettlement=seat2};
        var originalCompanion=new Hero{Clan=house,CompanionOf=house,IsPlayerCompanion=true};
        var family=Branch.Family(cousin);
        var before=Clan.All.Count;
        seat2.IsUnderSiege=true;
        try{Branch.Create(cousin,seat2,"东境",house.Banner,family,plan);}catch(InvalidOperationException){}
        Ok(Clan.All.Count==before && HeroCreator.Created.Count==0 && ruler.Gold==20000,"invalid seat never spawns heroes");
        seat2.IsUnderSiege=false;
        var east=Branch.Create(cousin,seat2,"东境",house.Banner,family,plan);
        var npcs=HeroCreator.Created;
        Ok(npcs.Count==2 && npcs[0]!=npcs[1],"exactly two fresh heroes");
        Ok(npcs.Select(x=>x.SourceId).SequenceEqual(new[]{"a","b"}),"distinct adult wanderer templates");
        Ok(npcs.All(x=>x.IsActive && !x.IsChild && x.IsLord && x.IsAlive),"adult and active noble roster");
        Ok(npcs.All(x=>x.Clan==east && x.CurrentSettlement==seat2 && x.CompanionOf==null),"assigned to branch at its seat");
        Ok(originalCompanion.CompanionOf==house && originalCompanion.Clan==house,"existing companion retained");
        Ok(cousin.Spouse==null && cousin.Children.Count==0 && east.Leader==cousin,"no invented family links");
        Ok(cousin.Gold==20000 && ruler.Gold==0,"no additional cost");
        Branch.Rename(east,"东海家族");
        Branch.Heraldry(east,new Banner{primary=10,icon=20});
        Ok(east.Name.ToString()=="东海家族" && east.Banner.icon==20 && npcs.Count==2,"edits never spawn extra heroes");
        Ok(house.Influence==7.5f && cousin.Relation==100,"two optional retainers do not add influence cost");
        Ok(BranchProfile.Report(east).Contains("适婚 3 人"),"eligible founder and retainers counted");
        Campaign.Current.ClanMarriage=false;
        Ok(BranchProfile.Report(east).Contains("不具备联姻资格"),"marriage model refusal surfaced");
        Campaign.Current.ClanMarriage=true;
        var last=new Settlement{OwnerClan=house};
        house.Fiefs.Add(last.Town);
        ruler.Gold=21000;house.Influence=499;
        var npc=new Hero{Clan=house,IsLord=false,IsPlayerCompanion=true,CompanionOf=house,CurrentSettlement=last,Relation=-25};
        Ok(!Branch.Companion(npc),"unregistered companion not accepted");
        house.Companions.Add(npc);
        Ok(Branch.Companion(npc) && !Branch.Relative(npc),"eligible companion has separate path");
        npc.GovernorOf=new object();
        Ok(Branch.Block(npc)!=null,"governor not promoted");
        npc.GovernorOf=null;
        int prior=Clan.All.Count;
        try{Branch.Create(npc,last,"随从家族",house.Banner,Branch.Family(npc));}catch(InvalidOperationException){}
        Ok(Clan.All.Count==prior && ruler.Gold==21000 && house.Influence==499 && house.Companions.Contains(npc) && last.OwnerClan==house,
           "insufficient influence does not remove companion or change resources");
        house.Influence=600;
        var noble=Branch.Create(npc,last,"随从家族",house.Banner,Branch.Family(npc));
        Ok(npc.IsLord && npc.IsActive && npc.CompanionOf==null && !house.Companions.Contains(npc) && noble.Leader==npc,"NPC promoted and removed from companion roster");
        Ok(BranchProfile.IsVassal(noble,realm) && noble.Fiefs.Contains(last.Town),"NPC vassal and fief");
        Ok(ruler.Gold==1000 && npc.Gold==20000 && house.Influence==100,"identical cost for companion");
        Ok(noble.GetRelationWithClan(house)==100 && noble.EncyclopediaText.ToString().Contains("同伴"),"negative relationship replaced, companion intro");
        Ok(BranchProfile.Report(noble).Contains("适婚 1 人"),"single noble marriage status");
        Ok(BranchProfile.Report(new Clan{Leader=npc,Name=noble.Name}).Contains("分支家族"),"legacy intro fallback");
        Console.WriteLine(count+" checks passed with test doubles. No game runtime.");
    }
}
