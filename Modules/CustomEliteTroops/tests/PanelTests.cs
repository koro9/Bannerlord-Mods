using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace CustomEliteTroops
{
    internal static class PanelTests
    {
        internal static void Run(Action<bool,string> check)
        {
            foreach (string name in new[]{"EliteParty","EliteWorkshop"})
            {
                var xml=XDocument.Load(Path.Combine(AppContext.BaseDirectory,name+".xml"));
                var model=name=="EliteParty"?typeof(PartyLinkVM):typeof(WorkshopVM);
                if (name=="EliteWorkshop")
                {
                    // Gauntlet uses * for prefab parameters. Only @ binds to the view model.
                    var fields=xml.Descendants("EditableTextWidget").ToArray();
                    foreach(var key in new[]{"TroopName","Price","Amount","Search"})
                        check(fields.Count(w=>(string)w.Attribute("RealText")=="@"+key && w.Attribute("Text")==null)==1 &&
                            model.GetProperty(key)?.SetMethod?.IsPublic==true,"editable field must write back "+key);
                }
                foreach (var attr in xml.Descendants().Attributes())
                {
                    var element=attr.Parent;
                    if(element.Name=="CharacterTableauWidget" && attr.Name!="DataSource") continue;
                    var list=element.Ancestors("ItemTemplate").FirstOrDefault()?.Parent;
                    var row=list==null?model:((string)list.Attribute("DataSource")=="{Stats}"?typeof(StatVM):typeof(ChoiceVM));
                    if(attr.Name=="DataSource")
                        check(model.GetProperty(attr.Value.Trim('{','}'))!=null,"missing property "+attr.Value);
                    if(attr.Name=="Command.Click")
                        check(row.GetMethod(attr.Value,Type.EmptyTypes)!=null,"missing command "+attr.Value);
                    if(attr.Value.StartsWith("@"))
                    {
                        var prop=row.GetProperty(attr.Value.Substring(1));
                        check(prop?.IsDefined(typeof(DataSourcePropertyAttribute),false)==true,"bad binding "+attr.Value);
                    }
                }
            }
            var entry=new Entry();
            entry.Start();
            CampaignEvents.OnSessionLaunchedEvent.Start(new());
            var map=new MapScreen();
            ScreenManager.TopScreen=map;
            map.IsInMenu=true;
            Input.Press=true; entry.Frame();
            check(map.Layer==null,"menu guard");
            map.IsInMenu=false;
            Input.Press=true;entry.Frame();
            check(map.Layer?.Ledger is WorkshopVM && ScreenManager.Focus==map.Layer &&
                map.Layer.InputRestrictions.Mask==InputUsageMask.All,"capture on map");
            var old=map.Layer;
            var vm=(WorkshopVM)old.Ledger;
            var objects=TaleWorlds.ObjectSystem.MBObjectManager.Instance.Items;
            ItemObject Cape(string id, int body, int arms, float weight, int price) => new ItemObject
            {
                StringId=id, Name=new TaleWorlds.Localization.TextObject(id), Weight=weight, Value=price,
                ArmorComponent=new ArmorComponent { BodyArmor=body, ArmArmor=arms }
            };
            var cape=Cape("sample_cape",7,4,2.9f,1);
            var heavy=Cape("sample_heavy",8,3,5,999);
            var weak=Cape("sample_weak",3,1,0.3f,9999);
            var special=Cape("unique",30,20,1,15000); special.NotMerchandise=true;
            var mp=Cape("mp_only",30,20,1,1200); mp.MultiplayerItem=true;
            var dummy=Cape("dummy_armor_max",55,55,40,1);
            check(Armory.Catalog(6,new[]{special,mp,dummy,cape}).SequenceEqual(new[]{cape}),"only market goods");
            check(Armory.IsTestItem("mp_dummy_armor_higher_average") && Armory.IsTestItem("mp_test_sword"),"test items");
            check(Armory.Catalog(9,new[]{weak,heavy,cape}).SequenceEqual(new[]{cape,heavy,weak}),"protection then lighter armor, ignore price");
            objects[cape.StringId]=cape;
            vm.Slots.Single(s=>s.Title=="肩甲").ExecutePick(); vm.Flush();
            var choice=vm.Goods.Single(g=>g.Title==cape.StringId);
            check(choice.Detail==$"头 0   身 7   臂 4   腿 0   ·   {cape.Weight:0.0#} kg","all four armor values with weight");
            check(vm.Category.Contains("防护")&&!vm.Category.Contains("价格"),"armor sort label");
            string totals=vm.Summary, weight=vm.ArmorWeight, quote=vm.Total;
            choice.ExecutePick(); vm.Flush();
            check(vm.Shoulder.Contains("头 0  身 +7  臂 +4  腿 0"),"shoulder contributions including zeroes");
            var harness=Cape("sample_harness",62,0,21,100);
            harness.Type=ItemObject.ItemTypeEnum.HorseHarness;
            check(Armory.Summary(harness)==$"马防 62   ·   {harness.Weight:0.0#} kg","harness rates the mount");
            check(vm.Summary=="头 0     身 7     臂 4     腿 0","cape counted once");
            check(vm.ArmorWeight.Contains($"{cape.Weight:0.0#} kg") && vm.Total==quote,"armor weight and unchanged quote");
            vm.ExecuteRemove(); vm.Flush();
            check(vm.Summary==totals && vm.ArmorWeight==weight && vm.Shoulder.Contains("未装备"),"remove restores armor totals");
            objects.Remove(cape.StringId);
            ((WorkshopVM)old.Ledger).ExecuteClose();entry.Frame();
            check(ScreenManager.Focus==null&&old.Released&&map.Layer==null,"release map");
            foreach(bool cancel in new[]{true,false})
            {
                var ps=new PartyState();
                Game.Current.GameStateManager.ActiveState=ps;
                var party=new ScreenBase();
                ScreenManager.TopScreen=party;
                entry.Frame();
                check(party.Layer?.Ledger is PartyLinkVM && ScreenManager.Focus==null,"nonmodal party");
                var link=(PartyLinkVM)party.Layer.Ledger;
                party.Layer.Click(link.ExecuteRequest);
                check(link.Requested,"request");
                ps.PartyScreenLogic.Close(cancel);
                ScreenManager.TopScreen=map;
                Game.Current.GameStateManager.ActiveState=new MapState();
                entry.Frame();
                check((map.Layer==null)==cancel && party.Layer==null,"cancel or done");
            }
            entry.OnGameEnd(Game.Current);
            check(ScreenManager.Focus==null&&map.Layer==null,"campaign exit releases UI");
            entry.Start(); CampaignEvents.OnSessionLaunchedEvent.Start(new());
            GauntletLayer.Fail=true;Input.Press=true;entry.Frame();
            check(map.Layer==null&&ScreenManager.Focus==null,"failed prefab cleanup");
        }
    }
}
