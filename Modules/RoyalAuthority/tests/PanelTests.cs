using SandBox.View.Map;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;
using System;
using System.Linq;
using System.Xml.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace RoyalAuthority
{
    internal static class PanelTests
    {
        private static int checks;
        private static void Check(bool ok, string label)
        {
            if (!ok) throw new Exception(label);
            checks++;
        }

        private static void CheckDiplomacy(LedgerVM vm, Kingdom a, Kingdom b)
        {
            var c = new Kingdom { Name = "西方" };
            Kingdom.All.Add(c);
            Clan.PlayerClan.Kingdom = null;
            b.FactionsAtWarWith.Add(a);
            a.AlliedKingdoms.Add(c);
            Check(vm.HasPrimary && vm.PrimaryText == "查看外交", "kingdom details link to diplomacy");
            vm.ExecutePrimary();
            Check(vm.Reading && vm.ShowIntel && vm.ShowDiplomacy && vm.Entries.Count == 2 && vm.Search == a.Name,
                "independent player can inspect one kingdom without closing the panel");
            Check(vm.Entries.First().Summary == "交战" && vm.Entries.Last().Summary == "结盟" &&
                vm.Entries.All(r => r.Title.Contains(a.Name)), "war precedes alliance from either side");
            Check(!vm.HasPrimary && !vm.HasSecondary && !vm.HasDisband, "read-only diplomacy");
            vm.ExecuteDiplomacy();
            Check(vm.Entries.Count == 3 && vm.Entries.Last().Summary == "和平" && vm.Facts.Count == 6,
                "all unique active pairs and no self or eliminated rows");
            vm.Search = "西方　盟友";
            Check(vm.Entries.Count == 1 && vm.DetailName == "结盟" && vm.Subtitle.Contains(a.Name), "alliance keyword");
            vm.Search = b.Name + " 西方";
            Check(vm.Entries.Count == 1 && vm.DetailName == "和平", "two-kingdom search");
            vm.Search = "交战";
            Check(vm.Entries.Count == 1 && vm.DetailName == "交战", "war filter");
            b.FactionsAtWarWith.Clear();
            vm.ExecuteDiplomacy();
            Check(vm.Entries.All(r => r.Summary != "交战"), "reopening refreshes wars");
            c.AlliedKingdoms = null;
            vm.ExecuteDiplomacy();
            Check(vm.Entries.Count(r => r.Summary == "未知") == 1, "incomplete data is not peace");
            Kingdom.All.Remove(c);
            a.AlliedKingdoms.Clear();
            var extra = Enumerable.Range(1, 6).Select(i => new Kingdom { Name = "王国" + i }).ToArray();
            Kingdom.All.AddRange(extra);
            vm.ExecuteDiplomacy();
            var pairs = new System.Collections.Generic.HashSet<string>();
            for (int page = 0; page < 4; page++)
            {
                Check(vm.HasNext == (page < 3) && vm.HasPrevious == (page > 0), "diplomacy page controls");
                foreach (var row in vm.Entries) pairs.Add(row.Title);
                if (vm.HasNext) vm.ExecuteNext();
            }
            Check(pairs.Count == 28 && vm.Entries.Count == 1, "eight kingdoms yield 28 unique pairs over four pages");
            vm.Search = a.Name;
            Check(!vm.HasPrevious && !vm.HasNext && vm.Entries.Count == 7, "diplomacy search resets pagination");
            foreach (var k in extra) Kingdom.All.Remove(k);
            b.IsEliminated = true;
            vm.ExecuteDiplomacy();
            Check(vm.Empty && vm.Facts.Count == 0 && !vm.HasPrimary, "one remaining kingdom clears old details");
            b.IsEliminated = false;
            Check(Clan.PlayerClan.Kingdom == null, "no change to player affiliation");
        }

        private static void CheckEncyclopedia()
        {
            var entry = new Entry();
            var map = new MapScreen();
            ScreenManager.TopScreen = map;
            entry.Tick();
            Check(map.Adds == 0, "no map UI when the encyclopedia is closed");
            map.EncyclopediaScreenManager.IsEncyclopediaOpen = true;
            var savedVersion = TaleWorlds.Core.MBSaveLoad.CurrentVersion;
            TaleWorlds.Core.MBSaveLoad.CurrentVersion.Revision = 7;
            entry.Tick();
            Check(map.Adds == 0, "incompatible build");
            TaleWorlds.Core.MBSaveLoad.CurrentVersion = savedVersion;
            entry.Tick();
            entry.Tick();
            var tab = map.Layer;
            Check(map.Adds == 1 && tab.Ledger.TabVisible && ScreenManager.Focus == null, "single nonmodal tab");
            tab.Click(tab.Ledger.ExecuteOpen);
            Check(tab.Ledger.Reading && ScreenManager.Focus == tab && tab.InputRestrictions.Mask == InputUsageMask.All, "click opens reader and captures input");
            tab.Click(tab.Ledger.ExecuteClose);
            Check(tab.Ledger.TabVisible && ScreenManager.Focus == null && map.HasLayer(tab) &&
                tab.InputRestrictions.Mask == InputUsageMask.MouseButtons, "return to clickable tab without keyboard capture");
            tab.Click(tab.Ledger.ExecuteOpen);
            Check(tab.Ledger.Reading && ScreenManager.Focus == tab, "second click reopens reader");
            map.EncyclopediaScreenManager.IsEncyclopediaOpen = false;
            entry.Tick();
            Check(map.Layer == null && tab.Released && ScreenManager.Focus == null && tab.InputRestrictions.Mask == InputUsageMask.Invalid, "close while reading");
            map.EncyclopediaScreenManager.IsEncyclopediaOpen = true;
            entry.Tick();
            var reopened = map.Layer;
            Check(reopened != tab && reopened.Ledger.TabVisible && reopened.InputRestrictions.Mask == InputUsageMask.MouseButtons, "reopen clean");
            Campaign.Current = new Campaign();
            entry.Tick();
            entry.Tick();
            Check(map.Adds == 3 && reopened.InputRestrictions.Mask == InputUsageMask.Invalid, "loaded another campaign and released previous tab");
            ScreenManager.TopScreen = null;
            entry.Tick();
            Check(map.Layer == null, "leave campaign screen");
            ScreenManager.TopScreen = map;
            GauntletLayer.Fail = true;
            entry.Tick();
            entry.Tick();
            Check(map.Layer == null && TaleWorlds.Library.InformationManager.Notices == 1, "missing XML does not block or retry every frame");
        }

        internal static void Run()
        {
            var a = new Kingdom { Name = "北方", CurrentTotalStrength = 9999 };
            var b = new Kingdom { Name = "南方" };
            Kingdom.All.AddRange(new[] { a, b, b, new Kingdom { IsEliminated = true } });
            var lead = new MobileParty { IsLordParty = true, MapFaction = a, Position = new(13,14),
                MemberRoster = new Roster { TotalManCount = 30, TotalWounded = 7 }, Name = "先锋" };
            var attached = new MobileParty { IsMainParty = true, MapFaction = a, AttachedTo = lead,
                MemberRoster = new Roster { TotalManCount = 20 } };
            var coming = new MobileParty { IsLordParty = true, MapFaction = a, MemberRoster = new Roster { TotalManCount = 12 } };
            var guard = new MobileParty { IsLordParty = true, IsGarrison = true, MapFaction = a, MemberRoster = new Roster { TotalManCount = 40 } };
            var gone = new MobileParty { IsActive = false, MapFaction = a, IsLordParty = true, MemberRoster = guard.MemberRoster };
            MobileParty.All.AddRange(new[] { lead, attached, lead, coming, guard, gone,
                new MobileParty { IsMilitia = true, MapFaction = a, IsLordParty = true, MemberRoster = guard.MemberRoster },
                new MobileParty { MapFaction = a, MemberRoster = guard.MemberRoster } });
            var army = new Army { LeaderParty = lead, Kingdom = a, Name = "北军", TotalManCount = 62, Cohesion = 78 };
            army.Parties.AddRange(new[] { lead, lead, attached, coming, gone });
            a.Armies.AddRange(new[] { army, army, new Army { LeaderParty = gone } });
            var town = new Settlement { Name = "甲城", Position = new(10,10), MapFaction = a, IsTown = true, Militia = 56.8f,
                Town = new Town { GarrisonParty = guard, Loyalty = 60, Security = 51, Prosperity = 702, FoodStocks = 17, FoodChange = -2 }};
            var castle = new Settlement { Name = "乙堡", IsCastle = true, IsUnderSiege = true, MapFaction = b,
                Town = new Town { Loyalty = 9 }, Position = new(80,80) };
            Settlement.All.AddRange(new[] { town, town, castle, new Settlement { IsCastle = true, Town = new Town(), Name = "独立堡" },
                new Settlement { Name = "村庄" } });
            var data = new Intel();
            var realms = data.Balance();
            Check(realms.Length == 2 && realms[0].Kingdom == a, "living kingdoms");
            var r = realms[0];
            Check(r.Field == 62 && r.Parties == 3 && r.Wounded == 7, "unique field forces including player");
            Check(r.Garrison == 40 && r.Militia == 56 && r.Total == 158, "headcount not combat score or army sum");
            Check(r.Armies.Length == 1 && realms[1].Total == 0, "no inactive/duplicate armies");
            Check(data.Force(army).Facts.Contains(("已集结", "50 人")) && data.Force(army).Sort == 62, "incoming vs assembled");
            Check(data.Force(army).Matches("北方"), "army kingdom search");
            Check(data.Forts.Length == 3, "enemy and independent forts, no villages");
            Check(data.Fort(castle,2).Sort == 0 && data.Fort(castle,2).Matches("围城中"), "empty besieged castle");
            Check(Enumerable.Range(0,6).Select(i => data.Fort(town,i).Sort).SequenceEqual(new double[]{60,51,40,56,702,17}), "six metrics");
            Check(data.PartyAt(attached).Label == "在甲城附近", "attached party fallback has no numeric distance");
            lead.Army = army;
            lead.NativeLocation = "在乙村附近";
            Check(data.Force(army).Summary == "在乙村附近" && data.PartyAt(attached).Label == "在乙村附近",
                "use the vanilla army landmark, including villages");
            lead.CurrentSettlement = town;
            Check(data.Force(army).Summary == "甲城", "current settlement takes precedence");
            lead.CurrentSettlement = null;
            lead.NativeLocation = null;
            Check(data.Force(army).Summary == "在甲城附近", "missing vanilla landmark has a fallback");
            lead.Army = null;
            Check(data.Nearby(new(float.NaN, 2)).Label == "位置未知" && data.Nearby(new(-1, 3)).Label == "位置未知", "invalid position");
            lead.IsCurrentlyAtSea = true;
            Check(data.PartyAt(lead).Label.StartsWith("海上"), "at sea");
            var hero = new Hero { Name = "Alda", Clan = new Clan { Name = "红山", Kingdom = a }, IsLord = true,
                PartyBelongedTo = lead, CurrentSettlement = town, IsPrisoner = true, LastKnownClosestSettlement = town };
            hero.PartyBelongedToAsPrisoner = new PartyBase { IsSettlement = true, Settlement = castle };
            Check(data.HeroAt(hero).Label == "囚于乙堡", "prison overrides prior party and town");
            hero.PartyBelongedToAsPrisoner = new PartyBase { IsMobile = true, MobileParty = attached };
            Check(data.HeroAt(hero).Label.Contains("被俘 · 海上"), "mobile captor");
            hero.PartyBelongedToAsPrisoner = null;
            Check(data.HeroAt(hero).Label.Contains("上次记录"), "missing captor");
            hero.IsPrisoner = false;
            hero.IsFugitive = true;
            Check(data.HeroAt(hero).Label.Contains("逃亡 · 上次记录"), "no stale fugitive location");
            hero.IsFugitive = false;
            Check(data.Person(hero).Matches("红山") && data.Person(hero).Matches(" ALDA ") && data.Person(hero).Matches("先锋"), "name, clan, party");
            hero.PartyBelongedTo = null;
            hero.IsTraveling = true;
            hero.LastKnownClosestSettlement = null;
            Check(data.HeroAt(hero).Label == "转移中 · 位置未知", "transit");
            hero.IsTraveling = false;
            Check(data.HeroAt(hero).Label == "甲城", "present in settlement");
            Hero.MainHero = new Hero { IsLord = true };
            Hero.AllAliveHeroes.AddRange(new[] { Hero.MainHero, hero, hero, new Hero { IsLord = true, IsAlive = false },
                new Hero { IsTemplate = true, IsWanderer = true }, new Hero { IsDisabled = true, IsLord = true },
                new Hero { IsWanderer = true, Name = "酒客", StayingInSettlement = castle },
                new Hero { IsPlayerCompanion = true, Name = "伙伴" } });
            Check(Intel.People(true).Single() == hero && Intel.People(false).Count() == 2, "population and exclusions");
            Check(data.HeroAt(Intel.People(false).First()).Label == "乙堡", "wanderer staying in settlement");
            bool modal = false;
            var vm = new LedgerVM(open => modal = open, Authority.Current, action => action(), true);
            Check(vm.TabVisible && !modal, "tab initially passive");
            vm.ExecuteOpen();
            Check(modal && vm.Reading && vm.Subtitle.Contains("158") && vm.ShowKingdoms && vm.Facts.Count == 7, "open kingdom details");
            Check(vm.Entries[0].Highlighted && !vm.HasPrevious && !vm.HasNext, "first kingdom selected");
            CheckDiplomacy(vm, a, b);
            vm.ExecuteArmies();
            vm.Search = "北方";
            Check(vm.DetailName.Contains("北军"), "army list");
            vm.ExecuteForts();
            Check(vm.ShowMetrics && vm.Search == "" && vm.DetailName.Contains("甲城"), "switch clears search");
            Check(vm.Facts.Count == 7 && vm.Facts.Single(f => f.Label == "守军合计").Value == "96 人", "fort details");
            vm.ExecuteDirection();
            Check(vm.DetailName.Contains("独立堡"), "ascending");
            for (int i = 0; i < 3; i++) vm.ExecuteKind();
            Check(vm.DetailName.Contains("乙堡") && vm.PageText.Contains("1 条"), "siege filter");
            vm.ExecuteMetric();
            Check(vm.Metric.Contains("治安"), "sort column");
            for (int i = 0; i < 18; i++) Hero.AllAliveHeroes.Add(new Hero { IsLord = true, Name = $"L{i:D2}" });
            vm.ExecuteLords();
            vm.ExecuteNext();
            Check(vm.ShowLords && vm.HasPrevious && vm.HasNext && vm.Entries.Count == 9, "full middle page");
            vm.Entries[8].ExecutePick();
            Check(vm.Entries.Single(item => item.Highlighted) == vm.Entries[8], "highlight moves to clicked row");
            Check(vm.PageText.Contains("2 / 3") && vm.DetailName.Contains("L16"), "selection on second page");
            vm.ExecuteNext();
            vm.ExecuteNext();
            Check(vm.Entries.Count == 1 && !vm.HasNext && vm.DetailName.Contains("L17"), "partial page");
            vm.Search = "absent";
            Check(vm.Entries.Count == 0 && vm.Facts.Count == 0 && vm.DetailName.Contains("没有") && vm.PageText.Contains("1 / 1"), "no stale results");
            vm.ExecuteClear();
            Check(vm.Entries[0].Title.Contains("Alda"), "clear filter");
            vm.ExecuteWanderers();
            vm.Search = "乙堡";
            Check(vm.DetailName.Contains("酒客"), "wanderer location search");
            Check(vm.Subtitle == "流浪者" && vm.Facts.Last().Value == "乙堡", "separate role and location from the name");
            vm.ExecuteClose();
            Check(!modal && vm.TabVisible && vm.Entries.Count == 0 && vm.Facts.Count == 0, "release input and results");
            lead.MemberRoster.TotalManCount++;
            vm.ExecuteOpen();
            Check(vm.Subtitle.Contains("159"), "fresh data after reopening");

            var xml = XDocument.Load(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../GUI/Prefabs/RoyalAuthorityPanel.xml"));
            var overlay = xml.Root.Element("Window").Element("Widget");
            var labels = overlay.Descendants().Where(w => w.Name == "TextWidget" || w.Name == "EditableTextWidget");
            Check(labels.Any() && labels.All(w => (string)w.Attribute("Brush") == "RundownTooltip.MoreInfo.Text"),
                "use native shadow-free text on every label and search input");
            Check(overlay.Descendants("ButtonWidget").All(w => w.Attribute("Brush.Color") != null || (string)w.Attribute("Brush") == "Encyclopedia.ListButton"),
                "apply button backgrounds to the rendered brush");
            Check((string)overlay.Attribute("DoNotAcceptEvents") == "true" &&
                (string)overlay.Attribute("DoNotPassEventsToChildren") != "true", "overlay passes through clicks outside the tab");
            var tab = overlay.Descendants("Widget").Single(w => (string)w.Attribute("IsVisible") == "@TabVisible");
            var open = tab.Descendants("ButtonWidget").Single();
            Check((string)open.Attribute("Command.Click") == nameof(LedgerVM.ExecuteOpen) &&
                (string)open.Attribute("DoNotAcceptEvents") != "true" &&
                open.Descendants("TextWidget").All(t => (string)t.Attribute("DoNotAcceptEvents") == "true"),
                "clicking the tab label reaches the open command");
            foreach (var attr in xml.Descendants().Attributes())
            {
                var template = attr.Parent.AncestorsAndSelf("ItemTemplate").FirstOrDefault();
                var source = (string)template?.Parent?.Attribute("DataSource");
                var model = source == "{Entries}" ? typeof(IntelRowVM) : source == "{Facts}" ? typeof(IntelFactVM) : typeof(LedgerVM);
                if (attr.Name == "DataSource")
                    Check(typeof(LedgerVM).GetProperty(attr.Value.Trim('{','}'))?.PropertyType == typeof(MBBindingList<>).MakeGenericType(
                        attr.Value == "{Entries}" ? typeof(IntelRowVM) : typeof(IntelFactVM)), attr.Value);
                if (attr.Name == "Command.Click")
                    Check(model.GetMethod(attr.Value, Type.EmptyTypes) != null, attr.Value);
                if (attr.Value.StartsWith("@") || attr.Value.StartsWith("*"))
                {
                    var prop = model.GetProperty(attr.Value.Substring(1));
                    Check(prop?.IsDefined(typeof(TaleWorlds.Library.DataSourceProperty), false) == true &&
                        (!attr.Value.StartsWith("*") || prop.SetMethod?.IsPublic == true), attr.Value);
                }
            }
            var nav = overlay.Descendants("Widget").Single(w => (string)w.Attribute("IsVisible") == "@ShowIntel" && w.Element("Children") != null);
            var tabs = nav.Element("Children").Elements("Widget").ToArray();
            Check(tabs.Length == 6 && tabs[1].Descendants("ButtonWidget").Single().Attribute("Command.Click").Value ==
                nameof(LedgerVM.ExecuteDiplomacy), "diplomacy between kingdom strength and armies");
            int end = 0;
            foreach (var button in tabs)
            {
                int left = (int)button.Attribute("MarginLeft");
                Check(left >= end, "no overlapping tabs");
                end = left + (int)button.Attribute("SuggestedWidth");
            }
            Check(end <= (int)nav.Attribute("SuggestedWidth"), "tabs fit intel strip");
            CheckEncyclopedia();
            var map = new MapScreen();
            ScreenManager.TopScreen = map;
            var entry = new Entry();
            GauntletLayer.Fail = false;
            TaleWorlds.InputSystem.Input.Press = true;
            entry.Tick();
            Check(map.Layer.Ledger.Reading && !map.Layer.Ledger.TabVisible && map.Layer.Ledger.CloseText == "返回地图", "map shortcut");
            var panel = map.Layer.Ledger;
            panel.ExecuteCommandPage();
            Check(panel.ShowCommand && !panel.ShowIntel, "army tab");
            panel.ExecuteContracts();
            Check(panel.ShowContracts, "contracts tab");
            panel.ExecuteFamilies();
            Check(panel.ShowFamilies, "families tab");
            panel.ExecuteIntrigue();
            Check(panel.ShowIntrigue, "intrigue tab");
            panel.ExecuteSettings();
            panel.ExecutePrimary();
            panel.ExecutePrimary();
            Check(Authority.Actions == 0, "defer native dialogs until panel releases focus");
            entry.Tick();
            Check(Authority.Actions == 1 && map.Layer == null && ScreenManager.Focus == null, "single action and cleanup");
            Console.WriteLine($"RoyalAuthority: {checks} offline scenario and UI binding checks passed.");
        }
    }
}
