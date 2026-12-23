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
                    if(attr.Value.StartsWith("@")||attr.Value.StartsWith("*"))
                    {
                        var prop=row.GetProperty(attr.Value.Substring(1));
                        check(prop?.IsDefined(typeof(DataSourcePropertyAttribute),false)==true &&
                            (attr.Value[0]!='*'||prop.SetMethod?.IsPublic==true),"bad binding "+attr.Value);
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
