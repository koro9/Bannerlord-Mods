using System;
using System.Linq;
using System.IO;
using System.Xml.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;
using Kind=TaleWorlds.Core.ItemObject.ItemTypeEnum;

namespace CustomEliteTroops
{
    internal static class Program
    {
        private static int checks;
        private static void Check(bool value, string name)
        { if (!value) throw new Exception(name); checks++; }
        private static void Reject(Action call,string name)
        { try { call(); } catch { checks++; return; } throw new Exception(name); }
        private static ItemObject Item(string id,Kind type)
        {
            var i=new ItemObject{StringId=id,Name=new TextObject(id),Type=type};
            MBObjectManager.Instance.Items[id]=i;
            if(type==Kind.Horse) i.HorseComponent=new();
            else if(type==Kind.HorseHarness) i.ArmorComponent=new();
            else i.PrimaryWeapon=new(){IsMeleeWeapon=type==Kind.OneHandedWeapon,IsRangedWeapon=type==Kind.Bow};
            return i;
        }
        private static GuardCampaign Start(IDataStore store=null)
        {
            var state=new GuardCampaign();
            Campaign.Current=new(){PartyWageModel=new GuardWages(state)};
            state.RegisterEvents();
            if (store!=null) { store.IsLoading=true;state.SyncData(store); }
            CampaignEvents.OnSessionLaunchedEvent.Start(new());
            return state;
        }
        private static void Main()
        {
            var d=new Design{Name="虎狼骑 🐎|,+"};
            Check(d.Error(50)==null,"valid name");
            for(int i=0;i<5;i++) Check(d.Adjust(2,10,50),"manual ten points");
            Check(!d.Adjust(3,10,50)&&!d.Adjust(3,-10,50)&&!d.Adjust(1,1,50),"budget and step");
            Check(d.Adjust(2,-10,50)&&d.Adjust(6,10,50),"redistribute");
            d.Items[2]="custom,弓|";
            Check(Design.Decode(d.Encode()).Encode()==d.Encode(),"UTF8 and reserved delimiters");
            Reject(()=>Design.Decode("2|x|3||"),"unknown version");
            Reject(()=>Design.Decode(d.Encode()+"x"),"invalid encoding");
            Check(Design.Budget("75")==50&&Design.Budget("-20")==50&&Design.Budget("200")==200,"config");
            Check(Design.Quote(1,1,1999,5000)<0 && Design.Quote(2,1,2000,9000)<0,"minimum + healthy");
            Check(Design.Quote(1,1,2000,1999)<0 && Design.Quote(int.MaxValue,int.MaxValue,2000,int.MaxValue)<0,"funds + overflow");
            Check(Design.Quote(10,10,2000,20000)==20000,"exact quote");
            var k=new Kit { FootMelee=true, RidingMelee=true };
            foreach(var pair in new[]{(Arm.Bow,Arm.Arrows),(Arm.Crossbow,Arm.Bolts),(Arm.Sling,Arm.Stones)})
            {
                k.Arms[0]=pair.Item1; k.Arms[1]=Arm.None; Check(k.Error()!=null,"no ammo");
                k.Arms[1]=pair.Item2; Check(k.Error()==null && k.Role==Role.Archer,"matched ammo");
                k.Arms[0]=Arm.None; Check(k.Error()!=null,"orphan ammo");
            }
            k.Arms[1]=Arm.None; k.Harness=true;
            Check(k.Error()!=null,"no horse");k.Mounted=true;k.Compatible=false;
            Check(k.Error()!=null,"wrong harness");k.Compatible=true;k.RidingMelee=false;
            Check(k.Error()!=null,"no mounted weapon"); k.RidingMelee=true;k.FootMelee=false;
            Check(k.Error()!=null,"siege dismount");
            var db=MBObjectManager.Instance.Items;
            var culture=new CultureObject();
            db["empire"]=culture;
            var source=new CharacterObject{Tier=6,Culture=culture,StringId="noble"};
            var baseUnit=new CharacterObject{Tier=2,Culture=culture,StringId="basic"};
            culture.EliteBasicTroop=baseUnit;
            baseUnit.UpgradeTargets=new[]{baseUnit,source};
            Check(Line.Noble(culture)==source,"elite path handles cycles");
            var guard=new CharacterObject{Tier=7,StringId="cet_empire"};
            db["cet_empire"]=guard;
            var sword=Item("sword",Kind.OneHandedWeapon);
            source.FirstBattleEquipment[0]=new(sword);
            source.FirstBattleEquipment[EquipmentIndex.Horse]=new(Item("horse",Kind.Horse));
            source.GetDefaultCharacterSkills().Skills[DefaultSkills.OneHanded]=170;
            var bow=Item("bow",Kind.Bow); Item("arrows",Kind.Arrows);
            var hero=Hero.MainHero;
            hero.Gold=40000;
            var main=MobileParty.MainParty.MemberRoster;
            main.AddToCounts(source,12,2,99);
            var other=new MobileParty(); MobileParty.All.Add(other);
            var town=new Settlement(); Settlement.All.Add(town);
            var state=Start();
            var line=state.Lines.Single();
            Check(line.Wage==36 && Campaign.Current.Models.PartyWageModel.GetCharacterWage(guard)==36,"double wage");
            var vm=new WorkshopVM(state);
            Check(vm.Cultures.Count==1 && vm.Slots.Count==11 && vm.Stats.Count==8,"editor");
            vm.Stats[0].ExecutePlus(); vm.Flush();
            vm.TroopName="虎狼骑";vm.Price="1999";vm.ExecuteSave();vm.Flush();
            Check(!vm.Confirming && line.Saved==null,"bad price");
            vm.Price="2500";vm.ExecuteSave();vm.Flush();vm.ExecuteNo();vm.Flush();
            Check(line.Saved==null,"cancel save");
            vm.ExecuteSave();vm.Flush();vm.ExecuteYes();vm.Flush();
            Check(line.Saved!=null && guard.DefaultFormationClass==FormationClass.Cavalry,"save cavalry");
            Check(guard.GetSkillValue(DefaultSkills.OneHanded)==180 && source.GetSkillValue(DefaultSkills.OneHanded)==170,"independent skills");
            vm.ExecuteMax(); vm.Flush(); Check(vm.Amount=="10","max excludes wounded");
            vm.ExecutePromote();vm.Flush();vm.ExecuteNo();vm.Flush();
            Check(main.GetTroopCount(guard)==0 && hero.Gold==40000,"cancel promotion");
            vm.ExecutePromote();vm.Flush();hero.Gold=300;vm.ExecuteYes();vm.Flush();
            Check(main.GetTroopCount(guard)==0 && hero.Gold==300,"recheck balance");
            hero.Gold=40000;vm.ExecutePromote();vm.Flush();vm.ExecuteYes();vm.ExecuteYes();vm.Flush();
            Check(main.GetTroopCount(guard)==10 && line.Available.Total==2 && line.Available.Wounded==2 &&
                line.Available.Xp==99 && hero.Gold==15000,"single batch, no duplicate");
            var old=line.Saved;
            var design=old.Copy();
            design.Items[10]="";design.Name="陷阵营";
            town.Party.MemberRoster.AddToCounts(guard,5,2,31);
            other.Party.PrisonRoster.AddToCounts(guard,4,1,71);
            other.Party.MapEvent=new();
            Reject(()=>state.Save(line,design),"remote battle blocks edits");
            other.Party.MapEvent=null;
            state.Save(line,design);
            Check(!guard.IsMounted && guard.Name.ToString()=="陷阵营" && guard.DefaultFormationClass==FormationClass.Infantry,"infantry");
            Check(line.Holders().Count==3 && other.Party.PrisonRoster.Updates>0 && town.Party.MemberRoster.Updates>0,"all holders refreshed");
            Check(source.FirstBattleEquipment[EquipmentIndex.Horse].Item!=null && hero.Gold==15000,"source intact and free sync");
            Reject(()=>state.Promote(line,old,1),"stale offer");
            design.Items[1]="bow";design.Items[2]="arrows";state.Save(line,design);
            Check(guard.DefaultFormationClass==FormationClass.Ranged,"archer");
            design.Items[10]="horse";bow.PrimaryWeapon.ItemUsage="foot";
            Reject(()=>state.Save(line,design),"foot-only bow");
            bow.PrimaryWeapon.ItemUsage="all";state.Save(line,design);
            Check(guard.DefaultFormationClass==FormationClass.HorseArcher,"horse archer");
            var store=new IDataStore();state.SyncData(store);
            var loaded=Start(store);var saved=loaded.Lines.Single();
            Check(saved.Saved.Encode()==design.Encode() && saved.Guard.IsMounted,"reload");
            Reject(()=>state.Save(line,design),"stale campaign");
            Campaign.Current.IsSaving=true; Reject(()=>loaded.Save(saved,design),"saving guard"); Campaign.Current.IsSaving=false;
            CampaignOptions.IsIronmanMode=true;Check(loaded.Guard()!=null,"ironman");CampaignOptions.IsIronmanMode=false;
            var stale=new NativeRoster(main,guard,source);
            var expired=new Exchange(stale,1);
            main.AddToCounts(guard,1);
            Reject(()=>Exchange.Commit(new[]{expired},()=>0,n=>{},0),"stale roster");
            Check(stale.Source.Total==11,"preserve external changes on rejection");
            main.AddToCounts(guard,-1);
            var transfer=new NativeRoster(main,guard,source);int cash=42;
            Reject(()=>Exchange.Commit(new[]{new Exchange(transfer,2)},()=>cash,n=>{cash+=n;if(n<0)throw new Exception();},20),"payment failure");
            Check(cash==42&&transfer.Source.Total==10&&transfer.Target.Total==2&&transfer.Target.Wounded==2,"rollback both stacks and gold");
            Check(loaded.Restore()==19 && saved.Holders().Count==0,"restore all");
            Check(NativeRoster.Read(town.Party.MemberRoster,source).Equals(new Stack(5,2,31)) &&
                NativeRoster.Read(other.Party.PrisonRoster,source).Equals(new Stack(4,1,71)),"garrison and prisoners");
            var clean=new IDataStore();loaded.SyncData(clean);
            Check(clean.Records.Values.All(string.IsNullOrEmpty),"reset persisted");
            var broken=store.Records["cet_v1_empire"]="invalid";
            var bad=Start(store);Check(bad.Lines.Single().Saved==null,"corrupt fallback");
            var copy=new IDataStore();bad.SyncData(copy);Check(copy.Records["cet_v1_empire"]==broken,"preserve unreadable data");
            Check(Start().Lines.Single().Saved==null,"different save");
            foreach(var name in new[]{"EliteParty","EliteWorkshop","cet_troops","Settings","SubModule"})
                Check(XDocument.Load(Path.Combine(AppContext.BaseDirectory,name+".xml")).Root!=null,"XML "+name);
            PanelTests.Run(Check);
            Console.WriteLine($"CustomEliteTroops: {checks} offline checks passed");
        }
    }
}
