using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace RoyalAuthority
{
    public sealed class IntelRowVM : ViewModel
    {
        private readonly Action select;
        internal IntelRowVM(string title, string summary, Action select)
        {
            Title = title;
            Summary = summary;
            this.select = select;
        }

        [DataSourceProperty] public string Title { get; }
        [DataSourceProperty] public string Summary { get; }
        [DataSourceProperty] public bool Highlighted { get; private set; }
        public void ExecutePick() => select();

        internal void Highlight(bool active)
        {
            if (Highlighted == active) return;
            Highlighted = active;
            OnPropertyChanged(nameof(Highlighted));
        }
    }

    public sealed class IntelFactVM : ViewModel
    {
        internal IntelFactVM(string label, string value) { Label = label; Value = value; }
        [DataSourceProperty] public string Label { get; }
        [DataSourceProperty] public string Value { get; }
    }

    internal enum Section { Kingdoms, Diplomacy, Armies, Forts, Lords, Wanderers, Command, Contracts, Intrigue, Families, Settings, Patrol, Marriage }

    internal interface IPanelSource
    {
        string Resources { get; }
        IEnumerable<Record> List(Section section, int sort, bool cooling);
        void Decorate(Record item);
    }

    public sealed class LedgerVM : ViewModel
    {
        private readonly IPanelSource provider;
        private readonly Action<Action> dispatch;
        private Record selected, relative;
        private int sort;
        private bool cooling;
        private static readonly string[] SortNames = { "全额费用", "忠诚度", "所属国家" };
        private const int PageSize = 9;
        private static readonly string[] LeftHeaders = { "王国", "双方王国", "统帅与兵力", "领地与王国", "贵族", "流浪者与同伴", "军团与统帅", "雇佣军家族", "城镇与王国", "家族", "王权设置", "巡防军令与领地", "适婚贵族" };
        private static readonly string[] RightHeaders = { "总兵力与军团", "外交状态", "统帅位置", "领地指标", "所在位置", "所在位置", "军令与目标", "当前雇主", "全额金钱 / 冷却", "自动招募", "当前状态", "区域与期限", "家族与王国" };
        private readonly Action setOpen, setClosed;
        private List<Record> source = new List<Record>(), rows = new List<Record>();
        private Section section;
        private int page, metric, kind;
        private bool ascending;
        private string query = "";

        internal LedgerVM(Action<bool> modal, IPanelSource provider, Action<Action> dispatch, bool inBook)
        {
            this.provider = provider;
            this.dispatch = dispatch;
            CloseText = inBook ? "返回百科" : "返回地图";
            setOpen = () => modal(true);
            setClosed = () => modal(false);
        }

        [DataSourceProperty] public bool Reading { get; private set; }
        [DataSourceProperty] public bool TabVisible => !Reading;
        [DataSourceProperty] public bool ShowMetrics => section == Section.Forts;
        [DataSourceProperty] public bool ShowKingdoms => section == Section.Kingdoms;
        [DataSourceProperty] public bool ShowDiplomacy => section == Section.Diplomacy;
        [DataSourceProperty] public bool ShowArmies => section == Section.Armies;
        [DataSourceProperty] public bool ShowLords => section == Section.Lords;
        [DataSourceProperty] public bool ShowWanderers => section == Section.Wanderers;
        [DataSourceProperty] public string LeftHeader => LeftHeaders[(int)section];
        [DataSourceProperty] public string RightHeader => RightHeaders[(int)section];
        [DataSourceProperty] public MBBindingList<IntelRowVM> Entries { get; } = new MBBindingList<IntelRowVM>();
        [DataSourceProperty] public MBBindingList<IntelFactVM> Facts { get; } = new MBBindingList<IntelFactVM>();
        [DataSourceProperty] public string DetailName { get; private set; } = "";
        [DataSourceProperty] public string Subtitle { get; private set; } = "";
        [DataSourceProperty] public bool Empty => rows.Count == 0;
        [DataSourceProperty] public bool HasPrevious => page > 0;
        [DataSourceProperty] public bool HasNext => page + 1 < Pages;
        [DataSourceProperty] public string CloseText { get; }
        [DataSourceProperty] public string Resources => provider.Resources;
        [DataSourceProperty] public bool ShowIntel => section <= Section.Wanderers;
        [DataSourceProperty] public bool ShowCommand => section == Section.Command;
        [DataSourceProperty] public bool ShowContracts => section == Section.Contracts;
        [DataSourceProperty] public bool ShowIntrigue => section == Section.Intrigue;
        [DataSourceProperty] public bool ShowFamilies => section == Section.Families;
        [DataSourceProperty] public bool ShowSettings => section == Section.Settings;
        [DataSourceProperty] public bool ShowPatrol => section == Section.Patrol;
        [DataSourceProperty] public bool ShowMarriage => section == Section.Marriage;
        [DataSourceProperty] public string MarriageHint => relative == null ? "选择一位本家亲属，再为其选择联姻对象。" :
            $"正在为 {relative.Name} 选择对象。可用空格组合搜索姓名、年龄、家族、文化和王国。";
        [DataSourceProperty] public string SortText => "排序 · " + SortNames[sort];
        [DataSourceProperty] public string FilterText => cooling ? "范围 · 冷却中" : "范围 · 可策反";
        [DataSourceProperty] public string PrimaryText => selected?.Primary ?? "";
        [DataSourceProperty] public string SecondaryText => relative != null ? "重选亲属" : selected?.Secondary ?? "";
        [DataSourceProperty] public bool HasDisband => selected?.Disband != null;
        [DataSourceProperty] public bool HasPrimary => (ShowKingdoms && selected?.Primary != null) || selected?.Candidates != null || selected?.First != null;
        [DataSourceProperty] public bool HasSecondary => relative != null || selected?.Second != null;
        [DataSourceProperty] public string Note => selected?.Hint ?? (ShowKingdoms ?
            "总兵力含野战部队、驻军和民兵，军团人数不重复计算。" :
            ShowDiplomacy ? "可搜索王国名、交战、结盟或和平。用空格组合多个条件。" :
            ShowIntel && !ShowMetrics ? "野外显示附近地名。「上次记录」仅供参考。" : "");
        [DataSourceProperty] public string EmptyText => Search.Length > 0 ? "没有匹配的记录，请更换关键词" :
            ShowDiplomacy ? "暂无可比较的王国" : ShowMarriage ? (relative == null ? "暂无符合原版条件的本家亲属" : "暂无符合原版条件的对象") :
            ShowPatrol ? "暂无可巡防的本国城镇或城堡" :
            ShowIntrigue && cooling ? "暂无冷却中的城镇" : ShowCommand ? "暂无可委任的统帅或军团" : "暂无符合条件的记录";
        [DataSourceProperty] public string Metric => "排序 · " + Intel.Metrics[metric];
        [DataSourceProperty] public string Direction => ascending ? "从低到高" : "从高到低";
        [DataSourceProperty] public string Kind => new[] { "全部领地", "只看城镇", "只看城堡", "围城中" }[kind];
        [DataSourceProperty] public string PageText => $"第 {page + 1} / {Pages} 页   ·   {rows.Count} 条";
        [DataSourceProperty] public string Search
        {
            get => query;
            set
            {
                if ((value ?? "") == query) return;
                query = value ?? "";
                OnPropertyChanged(nameof(Search));
                Filter();
            }
        }

        public void ExecuteOpen()
        {
            if (Reading) return;
            Select(Section.Kingdoms);
            Reading = true;
            setOpen();
            VisibilityChanged();
        }

        public void ExecuteClose()
        {
            if (!Reading) return;
            Reading = false;
            setClosed();
            relative = null;
            source.Clear();
            rows.Clear();
            Navigate(0);
            VisibilityChanged();
        }

        private void VisibilityChanged()
        {
            OnPropertyChanged(nameof(Reading));
            OnPropertyChanged(nameof(TabVisible));
        }

        public void ExecuteKingdoms() => Select(Section.Kingdoms);
        public void ExecuteDiplomacy() => Select(Section.Diplomacy);
        public void ExecuteArmies() => Select(Section.Armies);
        public void ExecuteForts() => Select(Section.Forts);
        public void ExecuteLords() => Select(Section.Lords);
        public void ExecuteWanderers() => Select(Section.Wanderers);
        public void ExecuteCommandPage() => Select(Section.Command);
        public void ExecuteContracts() => Select(Section.Contracts);
        public void ExecuteIntrigue() => Select(Section.Intrigue);
        public void ExecuteFamilies() => Select(Section.Families);
        public void ExecuteSettings() => Select(Section.Settings);
        public void ExecuteSort() { sort = (sort + 1) % SortNames.Length; RefreshRows(); }
        public void ExecuteCooling() { cooling = !cooling; RefreshRows(); }
        public void ExecutePatrol() => Select(Section.Patrol);
        public void ExecuteMarriage() => Select(Section.Marriage);
        public void ExecutePrimary()
        {
            if (Reading && ShowKingdoms && selected?.Primary != null)
                Select(Section.Diplomacy, search: selected.Title);
            else if (Reading && selected?.Candidates != null) Select(Section.Marriage, selected);
            else Run(selected?.First);
        }
        public void ExecuteDisband() => Run(selected?.Disband);
        public void ExecuteSecondary()
        {
            if (relative != null) ExecuteMarriage();
            else Run(selected?.Second);
        }
        private void Run(Action command)
        {
            if (!Reading || command == null) return;
            ExecuteClose();
            dispatch(command);
        }

        public void ExecuteClear() => Search = "";
        public void ExecuteMetric() { metric = (metric + 1) % Intel.Metrics.Length; RefreshRows(); }
        public void ExecuteKind() { kind = (kind + 1) % 4; RefreshRows(); }
        public void ExecuteDirection() { ascending = !ascending; RefreshRows(); }
        public void ExecutePrevious() => Navigate(page - 1);
        public void ExecuteNext() => Navigate(page + 1);

        private void Select(Section target, Record familyMember = null, string search = "")
        {
            relative = familyMember;
            section = target;
            query = search;
            OnPropertyChanged(nameof(Search));
            RefreshRows();
        }

        private void RefreshRows()
        {
            try
            {
                var data = new Intel();
                switch (section)
                {
                    case Section.Kingdoms:
                        source = data.Balance().Select(r => new Record {
                            Title = $"{r.Kingdom.Name}", Summary = $"{r.Total:N0} 人 · {r.Armies.Length} 军团",
                            Subtitle = $"总兵力 {r.Total:N0} 人", Primary = "查看外交",
                            Facts = new[] {
                                ("野战部队", $"{r.Field:N0} 人"), ("其中伤员", $"{r.Wounded:N0} 人"),
                                ("领主部队", $"{r.Parties} 支"), ("军团", $"{r.Armies.Length} 支"),
                                ("驻军", $"{r.Garrison:N0} 人"), ("民兵", $"{r.Militia:N0} 人"),
                                ("游戏战力", $"{r.Kingdom.CurrentTotalStrength:N0}")
                            }
                        }).ToList();
                        break;
                    case Section.Diplomacy:
                        source = data.Diplomacy().OrderBy(r => r.Sort).ToList();
                        break;
                    case Section.Armies:
                        source = data.Balance().SelectMany(r => r.Armies).Distinct().Select(data.Force)
                            .OrderByDescending(x => x.Sort).ToList();
                        break;
                    case Section.Forts:
                        var forts = data.Forts.Where(s => kind == 0 || (kind == 1 && s.IsTown) ||
                            (kind == 2 && s.IsCastle) || (kind == 3 && s.IsUnderSiege)).Select(s => data.Fort(s, metric));
                        source = (ascending ? forts.OrderBy(r => r.Sort) : forts.OrderByDescending(r => r.Sort)).ToList();
                        break;
                    case Section.Lords:
                    case Section.Wanderers:
                        source = Intel.People(section == Section.Lords).OrderBy(h => h.Name?.ToString()).Select(data.Person).ToList();
                        break;
                    case Section.Marriage when relative != null:
                        source = relative.Candidates().ToList();
                        break;
                    default:
                        source = provider.List(section, sort, cooling).ToList();
                        break;
                }
            }
            catch (Exception e)
            {
                source = new List<Record> { new Record { Title = "暂时无法读取本栏", Subtitle = "请重新选择分类", Summary = e.GetType().Name } };
            }
            foreach (var key in new[] { nameof(LeftHeader), nameof(RightHeader), nameof(ShowKingdoms),
                nameof(ShowDiplomacy), nameof(ShowArmies), nameof(ShowMetrics), nameof(ShowLords), nameof(ShowWanderers),
                nameof(ShowIntel), nameof(ShowCommand), nameof(ShowContracts), nameof(ShowIntrigue),
                nameof(ShowFamilies), nameof(ShowSettings), nameof(ShowPatrol), nameof(ShowMarriage), nameof(MarriageHint), nameof(SortText), nameof(FilterText), nameof(Resources),
                nameof(Note), nameof(Metric), nameof(Direction), nameof(Kind) })
                OnPropertyChanged(key);
            Filter();
        }

        private int Pages => Math.Max(1, (rows.Count + PageSize - 1) / PageSize);
        private void Filter()
        {
            var terms = ShowMarriage || ShowDiplomacy ? query.Split(new[] { ' ', '　' }, StringSplitOptions.RemoveEmptyEntries) : new[] { query };
            rows = source.Where(r => terms.All(r.Matches)).ToList();
            Navigate(0);
        }
        private void Navigate(int number)
        {
            if (number < 0 || number >= Pages) return;
            page = number;
            Entries.Clear();
            foreach (var row in rows.Skip(page * PageSize).Take(PageSize))
            {
                int index = Entries.Count;
                Entries.Add(new IntelRowVM(row.Title, row.Summary, () => Pick(index)));
            }
            Pick(0);
            OnPropertyChanged(nameof(PageText));
            OnPropertyChanged(nameof(Empty));
            OnPropertyChanged(nameof(EmptyText));
            OnPropertyChanged(nameof(HasPrevious));
            OnPropertyChanged(nameof(HasNext));
        }

        private void Pick(int index)
        {
            if (index < 0 || (!Empty && index >= Entries.Count)) return;
            for (int i = 0; i < Entries.Count; i++) Entries[i].Highlight(i == index);
            var item = Empty ? null : rows[page * PageSize + index];
            selected = item;
            if (item?.Subject != null)
            {
                try { provider.Decorate(item); }
                catch (Exception ex) { item.First = item.Second = item.Disband = null; item.Hint = "操作不可用 · " + ex.GetType().Name; }
            }
            foreach (var key in new[] { nameof(PrimaryText), nameof(SecondaryText), nameof(HasPrimary), nameof(HasSecondary), nameof(HasDisband), nameof(Note) })
                OnPropertyChanged(key);
            DetailName = item?.Name ?? item?.Title ?? "没有符合条件的记录";
            Subtitle = item?.Subtitle ?? "";
            Facts.Clear();
            if (item?.Facts != null)
                foreach (var fact in item.Facts) Facts.Add(new IntelFactVM(fact.Label, fact.Value));
            OnPropertyChanged(nameof(DetailName));
            OnPropertyChanged(nameof(Subtitle));
        }
    }
}
