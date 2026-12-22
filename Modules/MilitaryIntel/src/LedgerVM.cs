using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace MilitaryIntel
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

    public sealed class LedgerVM : ViewModel
    {
        private enum Section { Kingdoms, Armies, Forts, Lords, Wanderers }
        private const int PageSize = 9;
        private static readonly string[] LeftHeaders = { "王国", "统帅与兵力", "领地与王国", "贵族", "流浪者与同伴" };
        private static readonly string[] RightHeaders = { "总兵力与军团", "统帅位置", "领地指标", "所在位置", "所在位置" };
        private readonly Action setOpen, setClosed;
        private List<Record> source = new List<Record>(), rows = new List<Record>();
        private Section section;
        private int page, metric, kind;
        private bool ascending;
        private string query = "";

        internal LedgerVM(Action<bool> modal)
        {
            setOpen = () => modal(true);
            setClosed = () => modal(false);
        }

        [DataSourceProperty] public bool Reading { get; private set; }
        [DataSourceProperty] public bool TabVisible => !Reading;
        [DataSourceProperty] public bool ShowMetrics => section == Section.Forts;
        [DataSourceProperty] public bool ShowKingdoms => section == Section.Kingdoms;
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
        [DataSourceProperty] public string Note => ShowMetrics ? "" : ShowKingdoms ?
            "总兵力含野战部队、驻军和民兵，军团人数不重复计算。" : "野外距离按直线计算。上次记录仅供参考。";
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
        public void ExecuteArmies() => Select(Section.Armies);
        public void ExecuteForts() => Select(Section.Forts);
        public void ExecuteLords() => Select(Section.Lords);
        public void ExecuteWanderers() => Select(Section.Wanderers);
        public void ExecuteClear() => Search = "";
        public void ExecuteMetric() { metric = (metric + 1) % Intel.Metrics.Length; RefreshRows(); }
        public void ExecuteKind() { kind = (kind + 1) % 4; RefreshRows(); }
        public void ExecuteDirection() { ascending = !ascending; RefreshRows(); }
        public void ExecutePrevious() => Navigate(page - 1);
        public void ExecuteNext() => Navigate(page + 1);

        private void Select(Section target)
        {
            section = target;
            query = "";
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
                            Subtitle = $"总兵力 {r.Total:N0} 人",
                            Facts = new[] {
                                ("野战部队", $"{r.Field:N0} 人"), ("其中伤员", $"{r.Wounded:N0} 人"),
                                ("领主部队", $"{r.Parties} 支"), ("军团", $"{r.Armies.Length} 支"),
                                ("驻军", $"{r.Garrison:N0} 人"), ("民兵", $"{r.Militia:N0} 人"),
                                ("游戏战力", $"{r.Kingdom.CurrentTotalStrength:N0}")
                            }
                        }).ToList();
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
                    default:
                        source = Intel.People(section == Section.Lords).OrderBy(h => h.Name?.ToString()).Select(data.Person).ToList();
                        break;
                }
            }
            catch (Exception e)
            {
                source = new List<Record> { new Record { Title = "暂时无法读取本栏", Subtitle = "请重新选择分类", Summary = e.GetType().Name } };
            }
            foreach (var key in new[] { nameof(LeftHeader), nameof(RightHeader), nameof(ShowKingdoms),
                nameof(ShowArmies), nameof(ShowMetrics), nameof(ShowLords), nameof(ShowWanderers),
                nameof(Note), nameof(Metric), nameof(Direction), nameof(Kind) })
                OnPropertyChanged(key);
            Filter();
        }

        private int Pages => Math.Max(1, (rows.Count + PageSize - 1) / PageSize);
        private void Filter()
        {
            rows = source.Where(r => r.Matches(query)).ToList();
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
            OnPropertyChanged(nameof(HasPrevious));
            OnPropertyChanged(nameof(HasNext));
        }

        private void Pick(int index)
        {
            for (int i = 0; i < Entries.Count; i++) Entries[i].Highlight(i == index);
            var item = Empty ? null : rows[page * PageSize + index];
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
