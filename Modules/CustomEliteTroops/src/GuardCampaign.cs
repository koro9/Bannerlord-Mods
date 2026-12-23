using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.ModuleManager;
using TaleWorlds.ObjectSystem;

namespace CustomEliteTroops
{
    internal sealed class GuardWages : DefaultPartyWageModel
    {
        private readonly GuardCampaign behavior;
        internal GuardWages(GuardCampaign behavior) { this.behavior = behavior; }
        public override int GetCharacterWage(CharacterObject character)
        {
            if (character != null && behavior.Origins.TryGetValue(character, out var source))
                return checked(2 * base.GetCharacterWage(source));
            return base.GetCharacterWage(character);
        }
    }

    internal sealed class GuardCampaign : CampaignBehaviorBase
    {
        private static readonly string[] Ids = { "empire", "vlandia", "battania", "khuzait", "aserai", "sturgia", "nord" };
        private readonly Dictionary<string,string> records = new Dictionary<string,string>();
        internal readonly Dictionary<CharacterObject,CharacterObject> Origins = new Dictionary<CharacterObject,CharacterObject>();
        internal readonly List<Line> Lines = new List<Line>();
        internal int Budget = 50;
        internal bool Preview = true;
        internal string Notice = "";
        private bool blocked;
        private Campaign owner;
        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, Start);
        }

        public override void SyncData(IDataStore store)
        {
            if (store.IsLoading) records.Clear();
            foreach (string id in Ids)
            {
                records.TryGetValue(id, out string value);
                if (value == null) value = "";
                store.SyncData("cet_v1_" + id, ref value);
                if (store.IsLoading && !string.IsNullOrEmpty(value)) records[id] = value;
            }
        }

        private void Settings()
        {
            try
            {
                var xml = new XmlDocument { XmlResolver = null };
                string path = Path.Combine(ModuleHelper.GetModuleFullPath("CustomEliteTroops"), "Settings.xml");
                using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
                    xml.Load(reader);
                Budget = Design.Budget(xml.DocumentElement.GetAttribute("BonusSkillPoints"));
                if (bool.TryParse(xml.DocumentElement.GetAttribute("Preview3D"), out bool enabled)) Preview = enabled;
            }
            catch { Notice = "设置文件读取失败，已采用默认值。"; }
        }

        private void Start(CampaignGameStarter starter)
        {
            owner = Campaign.Current;
            Lines.Clear(); Origins.Clear(); Notice = "";
            Settings();
            foreach (string id in Ids)
            {
                try
                {
                    var culture = MBObjectManager.Instance.GetObject<CultureObject>(id);
                    if (culture == null && id == "nord")
                        culture = MBObjectManager.Instance.GetObject<CultureObject>("nords");
                    var source = culture == null ? null : Line.Noble(culture);
                    if (source == null)
                    {
                        if (id == "nord" && !records.ContainsKey(id)) continue;
                        throw new InvalidOperationException("找不到六阶贵族兵");
                    }
                    var line = new Line(id, source);
                    line.Guard.HiddenInEncyclopedia = true;
                    Origins.Add(line.Guard, source);
                    if (records.TryGetValue(id, out string raw))
                    {
                        try
                        {
                            var saved = Design.Decode(raw, line.OriginalSkills);
                            bool removed = false;
                            for (int i = 0; i < saved.Items.Length; i++)
                            {
                                if (!Armory.IsTestItem(saved.Items[i])) continue;
                                saved.Items[i] = "";
                                removed = true;
                            }
                            line.Apply(saved);
                            line.Saved = saved;
                            if (removed)
                            {
                                line.Warning = "已卸下测试装备，请检查空位后重新保存设计";
                                records[id] = saved.Encode();
                            }
                        }
                        catch (Exception ex)
                        {
                            // Preserve the original record until the player explicitly saves a replacement.
                            line.Warning = "设计未载入，暂用原兵种装备 · " + ex.Message;
                            line.Apply(line.Initial);
                        }
                        line.Refresh(line.Holders());
                    }
                    Lines.Add(line);
                }
                catch (Exception ex)
                {
                    Notice += id + " · " + ex.Message + "  ";
                    if (records.ContainsKey(id)) blocked = true;
                }
            }
            if (Notice != "") Entry.Message(Notice);
            foreach (var l in Lines.Where(l => l.Warning != null)) Entry.Message(l.CultureName + " · " + l.Warning);
        }

        internal string Guard()
        {
            if (owner == null || owner != Campaign.Current || !Compatibility.Matches()) return "战役已变化，或版本不符";
            if (blocked) return "禁军数据异常，请勿覆盖原档。" + Notice;
            if (Lines.Count == 0) return "没有可用兵种。" + Notice;
            if (CampaignOptions.IsIronmanMode) return "请用可另存的普通战役副本测试";
            if (owner.SaveHandler == null || owner.SaveHandler.IsSaving || MBSaveLoad.IsUpdatingGameVersion)
                return "保存或转换存档中，请稍后再试";
            if (Hero.MainHero == null || MobileParty.MainParty == null || MobileParty.MainParty.MapEvent != null ||
                Hero.MainHero.IsPrisoner) return "当前无法操作部队";
            return null;
        }

        internal void Check(Line line)
        {
            var error = Guard();
            if (error != null || !Lines.Contains(line)) throw new InvalidOperationException(error ?? "战役已变化");
        }

        internal void Save(Line line, Design draft)
        {
            Check(line);
            string error = draft.Error(line.SkillPool(Budget));
            if (error != null) throw new InvalidOperationException(error);
            Armory.Resolve(draft, out var kit);
            if (kit.Error() != null) throw new InvalidOperationException(kit.Error());
            var holders = line.Holders();
            if (holders.Any(p => p.MapEvent != null)) throw new InvalidOperationException("该禁军正在交战，战斗结束后再修改");
            var next = draft.Copy();
            var data = next.Encode();
            try
            {
                line.Apply(next);
                line.Refresh(holders);
            }
            catch
            {
                try { line.Apply(line.Saved ?? line.Initial); line.Refresh(holders); }
                catch { blocked = true; throw new InvalidOperationException("还原失败，请勿保存，请重载操作前的副本"); }
                throw;
            }
            records[line.Id] = data;
            line.Saved = next;
            line.Warning = null;
        }

        internal void Promote(Line line, Design snapshot, int count)
        {
            Check(line);
            if (snapshot == null || snapshot != line.Saved) throw new InvalidOperationException("设计已修改，请再次确认");
            try { line.Promote(count, snapshot.Price); }
            catch (Exception ex) { if (ex.Message.Contains("回退不完整")) blocked = true; throw; }
        }

        internal int Restore()
        {
            if (Guard() != null || records.Keys.Any(id => !Lines.Any(l => l.Id == id)))
                throw new InvalidOperationException("战役或文化不完整，无法还原");
            var moves = new List<Exchange>();
            var seen = new HashSet<TroopRoster>();
            int total = 0;
            foreach (var party in Line.Parties())
                foreach (var roster in new[] { party.MemberRoster, party.PrisonRoster })
                {
                    if (roster == null || !seen.Add(roster)) continue;
                    foreach (var line in Lines)
                    {
                        int n = NativeRoster.Read(roster, line.Guard).Total;
                        if (n == 0) continue;
                        if (party.MapEvent != null) throw new InvalidOperationException("部分禁军正在战斗，请稍后重试");
                        moves.Add(new Exchange(new NativeRoster(roster, line.Guard, line.Source), 0, true));
                        total += n;
                    }
                }
            try
            {
                Exchange.Commit(moves, () => 0, _ => { }, 0);
                if (Lines.Any(line => line.Holders().Count != 0))
                    throw new InvalidOperationException("仍有禁军引用，请读回操作前的备份");
            }
            catch { blocked = true; throw; }
            records.Clear();
            foreach (var line in Lines) { line.Saved = null; line.Warning = null; }
            return total;
        }
    }
}
