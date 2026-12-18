// Lightweight domain doubles, no engine implementations or game code. Compile together with Branch.cs and Rules.cs only.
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
namespace TaleWorlds.Core { public class Banner {
    public uint primary=1,icon=2;
    public Banner(){} public Banner(Banner b){primary=b.primary;icon=b.icon;}
    public uint GetPrimaryColor()=>primary; public uint GetFirstIconColor()=>icon; public bool IsBannerDataListEmpty()=>false;
} }
namespace TaleWorlds.CampaignSystem.Settlements {
    public class Town { public Hero Governor; public bool IsOwnerUnassigned; }
    public class Settlement { public Clan OwnerClan; public bool IsTown=true,IsCastle,IsUnderSiege; public Town Town=new Town(); }
}
namespace TaleWorlds.CampaignSystem.Election {
    public class SettlementClaimantDecision {public Settlement Settlement;}
    public class SettlementClaimantPreliminaryDecision {public Settlement Settlement;}
}
namespace TaleWorlds.CampaignSystem {
    public class Kingdom {public Clan RulingClan; public List<object> UnresolvedDecisions=new List<object>();}
    public class Culture {public object BasicTroop=new object();}
    public class Hero {
        public static Hero MainHero; public Clan Clan,CompanionOf; public Hero Spouse;
        public bool IsActive=true,IsLord=true,IsAlive=true,IsChild,IsClanLeader,IsPlayerCompanion,IsPrisoner,IsFugitive,IsTraveling;
        public object GovernorOf,Issue,PartyBelongedTo; public Settlement CurrentSettlement; public int Gold;
        public List<Hero> Children=new List<Hero>(); public Culture Culture=new Culture();
        public void UpdateHomeSettlement(){} public bool CanLeadParty()=>!IsChild;
    }
    public class Clan {
        public static Clan PlayerClan; public static List<Clan> All=new List<Clan>();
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
        public int CompanionToLordClanStartingTier=>2; public int GetRequiredRenownForTier(int n)=>n*100;
    }
    public class CampaignEventDispatcher {public static CampaignEventDispatcher Instance=new CampaignEventDispatcher(); public void OnClanCreated(Clan c,bool b){}}
}
namespace TaleWorlds.CampaignSystem.Actions {
    public static class ChangeKingdomAction {public static void ApplyByJoinToKingdom(Clan c,Kingdom k,bool showNotification){c.Kingdom=k;}}
    public static class ChangeOwnerOfSettlementAction {public static void ApplyByGift(Settlement s,Hero h){s.OwnerClan.Fiefs.Remove(s.Town);s.OwnerClan=h.Clan;h.Clan.Fiefs.Add(s.Town);}}
    public static class GiveGoldAction {public static void ApplyBetweenCharacters(Hero a,Hero b,int gold,bool quiet){a.Gold-=gold;b.Gold+=gold;}}
}
class Test {
    static int count;
    static void Ok(bool ok,string label){if (!ok) throw new Exception(label);Console.WriteLine("PASS "+label);count++;}
    static void Main(){
        Ok(Rules.Eligibility(false,3,90000)!=null,"non-ruler blocked");
        Ok(Rules.Eligibility(true,1,90000)!=null,"last fief protected");
        Ok(Rules.Eligibility(true,2,19999)!=null,"insufficient gold");
        Ok(Rules.Eligibility(true,2,20000)==null,"boundary cost");
        foreach (var n in new[]{" ","{TAG}","<img>","a\nb",new string('x',25)}) Ok(Rules.NameError(n,x=>false)!=null,"reject invalid name "+count);
        var house=Clan.PlayerClan=Clan.CreateClan("player");house.Name=new TextObject("本家");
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
        Ok(Branch.CanEdit(branch)&&!Branch.CanEdit(house),"edit scope");
        Branch.Rename(branch,"河东家族");Ok(branch.Name.ToString()=="河东家族","rename");
        Branch.Heraldry(branch,new Banner{primary=42,icon=56});Ok(branch.Banner.primary==42&&house.Banner.primary==1,"independent flag");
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
        Ok(Compatibility.Block(true,1,5,7,125802,false,false,false)==null,"matching release");
        Ok(Compatibility.Block(true,1,5,7,0,false,false,false)==null,"build unspecified on matching patch");
        Ok(Compatibility.Block(false,1,5,7,125802,false,false,false)!=null,"early access blocked");
        Ok(Compatibility.Block(true,1,5,8,125802,false,false,false)!=null,"different patch blocked");
        Ok(Compatibility.Block(true,1,5,7,125803,false,false,false)!=null,"different known build blocked");
        Ok(Compatibility.Block(true,1,5,7,125802,true,false,false)!=null,"ironman blocked");
        Ok(Compatibility.Block(true,1,5,7,125802,false,true,false)!=null,"saving blocked");
        Ok(Compatibility.Block(true,1,5,7,125802,false,false,true)!=null,"migration blocked");
        Console.WriteLine(count+" checks passed with test doubles. No game runtime.");
    }
}
