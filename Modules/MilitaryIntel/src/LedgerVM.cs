using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace MilitaryIntel
{
    public sealed class LedgerVM : ViewModel
    {
        private enum Section { Kingdoms, Armies, Forts, Lords, Wanderers }
        private const int PageSize = 9;
        private static readonly string[] Headings = { "王国兵力", "军团动向", "城镇与城堡", "贵族", "流浪者与同伴" };
        private readonly Action setOpen, setClosed;
        private List<Record> source = new List<Record>(), rows = new List<Record>();
        private Section section;
        private int page, chosen, metric, kind;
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
        [DataSourceProperty] public string Heading => Headings[(int)section];
        [DataSourceProperty] public string Metric => "排序 · " + Intel.Metrics[metric];
        [DataSourceProperty] public string Direction => ascending ? "从低到高" : "从高到低";
        [DataSourceProperty] public string Kind => new[] { "全部领地", "只看城镇", "只看城堡", "围城中" }[kind];
        [DataSourceProperty] public string PageText => $"第 {page + 1} / {Pages} 页   ·   {rows.Count} 条";
        [DataSourceProperty] public string Detail => rows.Count == 0 ? "没有符合条件的记录" : rows[chosen].Detail;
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
                            Title = $"{r.Kingdom.Name} · {r.Total:N0} 人 · {r.Armies.Length} 军团",
                            Detail = $"{r.Kingdom.Name}\n总人数 {r.Total:N0}  军团 {r.Armies.Length}\n" +
                                $"野战 {r.Field:N0}  含伤员 {r.Wounded:N0}\n领主部队 {r.Parties} 支\n" +
                                $"驻军 {r.Garrison:N0}  民兵 {r.Militia:N0}\n游戏战力 {r.Kingdom.CurrentTotalStrength:N0}\n\n在军团动向中搜索国名可查各军团。"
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
                source = new List<Record> { new Record { Title = "暂时无法读取本栏", Detail = "请重新选择分类。\n" + e.GetType().Name } };
            }
            foreach (var key in new[] { nameof(Heading), nameof(ShowMetrics), nameof(Metric), nameof(Direction), nameof(Kind) })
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
            chosen = page * PageSize;
            OnPropertyChanged(nameof(PageText));
            Redraw();
        }
        private void Pick(int index)
        {
            if (page * PageSize + index >= rows.Count) return;
            chosen = page * PageSize + index;
            Redraw();
        }
        private void Redraw()
        {
            for (int i = 0; i < PageSize; i++) OnPropertyChanged("Line" + i);
            OnPropertyChanged(nameof(Detail));
        }
        private string Line(int index)
        {
            int n = page * PageSize + index;
            return n < rows.Count ? (n == chosen ? "◆  " : "     ") + rows[n].Title : "";
        }
        [DataSourceProperty] public string Line0 => Line(0);
        public void ExecutePick0() => Pick(0);
        [DataSourceProperty] public string Line1 => Line(1);
        public void ExecutePick1() => Pick(1);
        [DataSourceProperty] public string Line2 => Line(2);
        public void ExecutePick2() => Pick(2);
        [DataSourceProperty] public string Line3 => Line(3);
        public void ExecutePick3() => Pick(3);
        [DataSourceProperty] public string Line4 => Line(4);
        public void ExecutePick4() => Pick(4);
        [DataSourceProperty] public string Line5 => Line(5);
        public void ExecutePick5() => Pick(5);
        [DataSourceProperty] public string Line6 => Line(6);
        public void ExecutePick6() => Pick(6);
        [DataSourceProperty] public string Line7 => Line(7);
        public void ExecutePick7() => Pick(7);
        [DataSourceProperty] public string Line8 => Line(8);
        public void ExecutePick8() => Pick(8);
    }
}
