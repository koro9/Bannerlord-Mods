using System;
using System.Collections.Generic;

namespace CustomEliteTroops
{
    internal readonly struct Stack
    {
        internal readonly int Total, Wounded, Xp;
        internal Stack(int total, int wounded, int xp)
        {
            if (wounded < 0 || total < wounded || xp < 0) throw new InvalidOperationException("部队数据异常");
            Total = total; Wounded = wounded; Xp = xp;
        }
        internal int Healthy => Total - Wounded;
    }

    internal interface IExchange
    {
        Stack Source { get; }
        Stack Target { get; }
        void Adjust(bool source, int count, int wounded, int xp);
    }

    internal sealed class Exchange
    {
        private readonly IExchange roster;
        private readonly Stack before, after;
        private readonly int count, wounded, xp;
        internal Exchange(IExchange roster, int healthyCount, bool convertAll = false)
        {
            this.roster = roster;
            before = roster.Source; after = roster.Target;
            if (!convertAll && (healthyCount <= 0 || healthyCount > before.Healthy))
                throw new InvalidOperationException("可晋升人数已经变化");
            count = convertAll ? before.Total : healthyCount;
            wounded = convertAll ? before.Wounded : 0;
            xp = count == before.Total ? before.Xp : 0;
            if (count < 1 || count > int.MaxValue - after.Total || xp > int.MaxValue - after.Xp)
                throw new InvalidOperationException("部队数量或经验异常");
        }
        private void Restore(bool source, Stack expected)
        {
            Stack now = source ? roster.Source : roster.Target;
            if (!now.Equals(expected))
                roster.Adjust(source, expected.Total - now.Total, expected.Wounded - now.Wounded, expected.Xp - now.Xp);
            if (!(source ? roster.Source : roster.Target).Equals(expected)) throw new InvalidOperationException();
        }
        internal static void Commit(IList<Exchange> moves, Func<int> balance, Action<int> pay, int cost)
        {
            int gold = balance();
            if (cost < 0 || gold < cost) throw new InvalidOperationException("第纳尔不足");
            int touched = 0;
            try
            {
                for (int i = 0; i < moves.Count; i++)
                {
                    var move = moves[i];
                    var r = move.roster;
                    if (!r.Source.Equals(move.before) || !r.Target.Equals(move.after))
                        throw new InvalidOperationException("部队已变化，请重新操作");
                    touched = i + 1;
                    r.Adjust(true, -move.count, -move.wounded, -move.xp);
                    r.Adjust(false, move.count, move.wounded, move.xp);
                    if (r.Source.Total != move.before.Total - move.count || r.Target.Total != move.after.Total + move.count ||
                        r.Source.Wounded != move.before.Wounded - move.wounded || r.Target.Wounded != move.after.Wounded + move.wounded)
                        throw new InvalidOperationException("人数校验失败");
                }
                if (cost != 0) pay(-cost);
                if (balance() != gold - cost) throw new InvalidOperationException("扣款校验失败");
            }
            catch
            {
                bool failed = false;
                try { if (balance() != gold) pay(gold - balance()); } catch { failed = true; }
                for (int j = touched - 1; j >= 0; j--)
                {
                    try { moves[j].Restore(false, moves[j].after); } catch { failed = true; }
                    try { moves[j].Restore(true, moves[j].before); } catch { failed = true; }
                }
                if (failed || balance() != gold) throw new InvalidOperationException("回退不完整，请勿保存，载入备份");
                throw;
            }
        }
    }
}
