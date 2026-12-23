using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace CustomEliteTroops
{
    public sealed class ChoiceVM : ViewModel
    {
        private readonly Action pick;
        internal ChoiceVM(string title, string detail, bool selected, Action pick)
        { Title = title; Detail = detail; Selected = selected; this.pick = pick; }
        [DataSourceProperty] public string Title { get; }
        [DataSourceProperty] public string Detail { get; }
        [DataSourceProperty] public bool Selected { get; }
        public void ExecutePick() => pick();
    }

    public sealed class StatVM : ViewModel
    {
        private readonly Action<int> change;
        internal StatVM(string title, int original, int bonus, Action<int> change)
        { Title = title; Value = (original + bonus) + "  (+" + bonus + ")"; this.change = change; }
        [DataSourceProperty] public string Title { get; }
        [DataSourceProperty] public string Value { get; }
        public void ExecuteMinus() => change(-10);
        public void ExecutePlus() => change(10);
    }

    public sealed class WorkshopVM : ViewModel
    {
        private readonly GuardCampaign state;
        private readonly Dictionary<Line, Design> drafts = new Dictionary<Line, Design>();
        private readonly Dictionary<int, List<ItemObject>> catalog = new Dictionary<int, List<ItemObject>>();
        private const int PageSize = 9;
        private Line line;
        private Design draft;
        private int slot = 6, page, pages, kind;
        private string search = "", price = "", amount = "1";
        private Action pending, confirmed;
        private bool queryChanged;
        internal bool Closed { get; private set; }
        [DataSourceProperty] public MBBindingList<ChoiceVM> Cultures { get; } = new MBBindingList<ChoiceVM>();
        [DataSourceProperty] public MBBindingList<ChoiceVM> Slots { get; } = new MBBindingList<ChoiceVM>();
        [DataSourceProperty] public MBBindingList<ChoiceVM> Goods { get; } = new MBBindingList<ChoiceVM>();
        [DataSourceProperty] public MBBindingList<StatVM> Stats { get; } = new MBBindingList<StatVM>();
        [DataSourceProperty] public CharacterViewModel Preview { get; } = new CharacterViewModel();
        [DataSourceProperty] public bool PreviewVisible { get; private set; }
        [DataSourceProperty] public bool PreviewUnavailable => !PreviewVisible;
        [DataSourceProperty] public string Heading { get; private set; }
        [DataSourceProperty] public string Summary { get; private set; }
        [DataSourceProperty] public string Note { get; private set; }
        [DataSourceProperty] public string Balance { get; private set; }
        [DataSourceProperty] public string Points { get; private set; }
        [DataSourceProperty] public string PageText { get; private set; }
        [DataSourceProperty] public string Category { get; private set; }
        [DataSourceProperty] public string Total { get; private set; }
        [DataSourceProperty] public bool Confirming => confirmed != null;
        [DataSourceProperty] public string Question { get; private set; }
        [DataSourceProperty] public string TroopName
        {
            get => draft.Name;
            set { draft.Name = value ?? ""; OnPropertyChanged(nameof(TroopName)); }
        }
        [DataSourceProperty] public string Price
        {
            get => price;
            set { price = value ?? ""; int.TryParse(price, out draft.Price); OnPropertyChanged(nameof(Price)); Quote(); }
        }
        [DataSourceProperty] public string Amount
        {
            get => amount;
            set { amount = value ?? ""; OnPropertyChanged(nameof(Amount)); Quote(); }
        }
        [DataSourceProperty] public string Search
        {
            get => search;
            set { search = value ?? ""; page = 0; queryChanged = true; OnPropertyChanged(nameof(Search)); }
        }
        internal WorkshopVM(GuardCampaign state)
        {
            this.state = state;
            Select(state.Lines.OrderByDescending(l => l.Available.Healthy).First());
            if (!string.IsNullOrEmpty(state.Notice)) Hint(state.Notice);
        }

        private void Changed(params string[] names) { foreach (string n in names) OnPropertyChanged(n); }
        private void Hint(string message) { Note = message; Changed(nameof(Note)); }
        private void Do(Action action) { if (pending == null && !Confirming) pending = action; }
        internal void Flush()
        {
            try
            {
                var action = pending;
                pending = null;
                action?.Invoke();
                if (queryChanged && !Closed) Browse();
            }
            catch (Exception e) { Hint(e.GetBaseException().Message); }
        }
        private void Ask(string question, Action action)
        {
            Question = question; confirmed = action;
            Changed(nameof(Question), nameof(Confirming));
        }
        public void ExecuteYes()
        {
            var action = confirmed;
            ExecuteNo();
            if (action != null) Do(action);
        }
        public void ExecuteNo() { confirmed = null; Changed(nameof(Confirming)); }
        public void ExecuteClose()
        {
            if (Confirming) { ExecuteNo(); return; }
            Do(() => {
                if (drafts.Any(p => p.Value.Encode() != (p.Key.Saved ?? p.Key.Initial).Encode()))
                    Ask("放弃全部未保存的修改并退出？", () => Closed = true);
                else Closed = true;
            });
        }

        private void Select(Line selected)
        {
            line = selected;
            if (!drafts.TryGetValue(line, out draft)) drafts[line] = draft = (line.Saved ?? line.Initial).Copy();
            price = draft.Price.ToString(); amount = "1";
            Cultures.Clear();
            foreach (var l in state.Lines)
                Cultures.Add(new ChoiceVM(l.CultureName, $"可晋升 {l.Available.Healthy} 人", line == l, () => Do(() => Select(l))));
            Changed(nameof(TroopName), nameof(Price), nameof(Amount));
            RefreshStats(); Loadout(); Browse(); Quote();
            if (line.Warning != null) Hint(line.Warning);
        }

        private void RefreshStats()
        {
            Stats.Clear();
            var skills = Armory.Attributes;
            for (int j = 0; j < skills.Length; j++)
            {
                int i = j;
                Stats.Add(new StatVM(Armory.Skills[i], line.Source.GetSkillValue(skills[i]), draft.Bonus[i], change => Do(() => {
                    if (draft.Adjust(i, change, state.Budget)) RefreshStats();
                    else Hint("每次调整 10 点，不能扣减基础熟练度或超过可用点数");
                })));
            }
            Points = $"熟练度   ·   剩余 {state.Budget - draft.Bonus.Sum()} / {state.Budget}";
            Changed(nameof(Points));
        }

        private void Loadout()
        {
            Slots.Clear();
            for (int j = 0; j < draft.Items.Length; j++)
            {
                if (j == 4) continue;
                int i = j;
                var item = draft.Items[i] == "" ? null : MBObjectManager.Instance.GetObject<ItemObject>(draft.Items[i]);
                Slots.Add(new ChoiceVM(Armory.Slots[i], item?.Name?.ToString() ?? "空", i == slot, () => Do(() => {
                    slot = i; page = 0; kind = 0; Search = ""; Loadout(); Browse();
                })));
            }
            var eq = Armory.Resolve(draft, out var kit);
            Heading = line.Source.Name + "  →  " + Armory.Roles[(int)kit.Role];
            Summary = $"日薪 {line.Wage}    头 {eq.GetHeadArmorSum():0}    身 {eq.GetHumanBodyArmorSum():0}    腿 {eq.GetLegArmorSum():0}";
            Hint(kit.Error() ?? "保存后，本战役同类禁军将免费同步装备、属性和编队");
            PreviewVisible = false;
            Preview.IsTableauEnabled = false;
            if (state.Preview && (!kit.Harness || kit.Mounted) && kit.Compatible)
            {
                try
                {
                    Preview.FillFrom(line.Source, 1);
                    Preview.SetEquipment(eq);
                    Preview.IsTableauEnabled = true;
                    PreviewVisible = true;
                }
                catch (Exception) { Hint("本次预览不可用，仍可编辑装备"); }
            }
            Changed(nameof(Heading), nameof(Summary), nameof(PreviewVisible), nameof(PreviewUnavailable));
        }

        private static readonly string[] Filters = { "全部武器", "单手", "双手", "长杆", "盾牌", "弓和箭", "弩和弩矢", "投掷", "投石索和石弹" };
        private static int CategoryOf(ItemObject i)
        {
            switch (i.Type)
            {
                case ItemObject.ItemTypeEnum.OneHandedWeapon: return 1;
                case ItemObject.ItemTypeEnum.TwoHandedWeapon: return 2;
                case ItemObject.ItemTypeEnum.Polearm: return 3;
                case ItemObject.ItemTypeEnum.Shield: return 4;
                case ItemObject.ItemTypeEnum.Bow: case ItemObject.ItemTypeEnum.Arrows: return 5;
                case ItemObject.ItemTypeEnum.Crossbow: case ItemObject.ItemTypeEnum.Bolts: return 6;
                case ItemObject.ItemTypeEnum.Thrown: return 7;
                default: return 8;
            }
        }
        private void Browse()
        {
            queryChanged = false;
            if (!catalog.TryGetValue(slot, out var items))
                catalog[slot] = items = MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
                    .Where(i => Armory.Fits(slot, i)).OrderByDescending(i => i.Value).ThenBy(i => i.StringId).ToList();
            string q = search.Trim();
            var filtered = items.Where(i => (slot >= 4 || kind == 0 || CategoryOf(i) == kind) &&
                (q.Length == 0 || (i.Name + " " + i.StringId + " " + i.Culture?.Name).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            pages = Math.Max(1, (filtered.Count + PageSize - 1) / PageSize);
            page = Math.Max(0, Math.Min(page, pages - 1));
            Category = slot < 4 ? Filters[kind] + "  ›" : Armory.Slots[slot] + " · 价格降序";
            PageText = $"{page + 1} / {pages}   ·   {filtered.Count} 件";
            Goods.Clear();
            foreach (var item in filtered.Skip(page * PageSize).Take(PageSize))
                Goods.Add(new ChoiceVM(item.Name.ToString(), Armory.Summary(item), draft.Items[slot] == item.StringId,
                    () => Do(() => Equip(item.StringId))));
            Changed(nameof(PageText), nameof(Category));
        }
        private void Equip(string id)
        {
            string old = draft.Items[slot];
            draft.Items[slot] = id;
            try { Loadout(); Browse(); }
            catch { draft.Items[slot] = old; Loadout(); Browse(); throw; }
        }
        private void Quote()
        {
            var available = line.Available;
            int.TryParse(amount, out int count);
            int cost = Design.Quote(count, available.Healthy, draft.Price, Hero.MainHero.Gold);
            Balance = $"第纳尔 {Hero.MainHero.Gold:N0}   ·   可晋升 {available.Healthy}   ·   伤员 {available.Wounded}";
            Total = cost < 0 ? "请检查单价、人数和余额" : $"合计 {cost:N0} 第纳尔";
            Changed(nameof(Balance), nameof(Total));
        }
        public void ExecuteCategory() => Do(() => { if (slot < 4) { kind = (kind + 1) % Filters.Length; page = 0; Browse(); } });
        public void ExecutePrevious() => Do(() => { page--; Browse(); });
        public void ExecuteNext() => Do(() => { page++; Browse(); });
        public void ExecuteClear() => Search = "";
        public void ExecuteRemove() => Do(() => Equip(""));
        public void ExecuteResetStats() => Do(() => { Array.Clear(draft.Bonus, 0, 8); RefreshStats(); });
        public void ExecuteRevert() => Do(() => { drafts.Remove(line); Select(line); });
        public void ExecuteNative() => Do(() => { draft.Items = (string[])line.Initial.Items.Clone(); Loadout(); Browse(); });
        public void ExecuteMax() => Do(() => Amount = (draft.Price < Design.Minimum ? 0 :
            Math.Min(line.Available.Healthy, Hero.MainHero.Gold / draft.Price)).ToString());
        public void ExecuteSave() => Do(() => {
            var next = draft.Copy(); next.Name = next.Name.Trim();
            string error = next.Error(state.Budget);
            if (error != null) { Hint(error); return; }
            Armory.Resolve(next, out var kit);
            if (kit.Error() != null) { Hint(kit.Error()); return; }
            int n = line.Holders().Sum(p => (p.MemberRoster?.GetTroopCount(line.Guard) ?? 0) + (p.PrisonRoster?.GetTroopCount(line.Guard) ?? 0));
            Ask($"保存「{next.Name}」为{Armory.Roles[(int)kit.Role]}？\n每人 {next.Price:N0} 第纳尔。现有 {n} 人将免费同步，含驻军和俘虏。", () => {
                state.Save(line, next);
                drafts.Remove(line); Select(line); Hint("设计已应用，请在游戏中另存战役以保留修改");
            });
        });
        public void ExecutePromote() => Do(() => {
            var saved = line.Saved;
            if (saved == null || saved.Encode() != draft.Encode()) { Hint("请先保存当前设计，再晋升士兵"); return; }
            int.TryParse(amount, out int count);
            int cost = Design.Quote(count, line.Available.Healthy, saved.Price, Hero.MainHero.Gold);
            if (cost < 0) { Hint("请检查健康士兵人数、晋升数量和余额"); return; }
            Ask($"晋升 {count} 名{line.Source.Name}为「{saved.Name}」？\n扣除 {cost:N0} 第纳尔，不消耗战马、库存或经验。", () => {
                state.Promote(line, saved, count); Select(line);
                Hint($"已晋升 {count} 人，共支付 {cost:N0} 第纳尔");
            });
        });
        public void ExecuteRestore() => Do(() => Ask("将所有文化的禁军还原为六阶原兵种，并清空设计？\n含驻军与俘虏，不退款。请先保留备份。此操作不能保证安全卸载。", () => {
            int total = state.Restore(); drafts.Clear(); Select(line);
            Hint($"已还原 {total} 名禁军，请另存并重载验证，保留原始副本");
        }));
        public override void OnFinalize() { Preview.OnFinalize(); base.OnFinalize(); }
    }
}
