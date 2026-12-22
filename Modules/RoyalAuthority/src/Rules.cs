using System;
using System.Collections.Generic;
using System.Linq;

namespace RoyalAuthority
{
    internal sealed class Recruiting
    {
        internal bool NoBandits;
        internal int Minimum;
        internal bool Active => NoBandits || Minimum > 0;
        internal bool Accepts(bool bandit, int tier) => !(NoBandits && bandit) && tier >= Minimum;
        internal string Description => !Active ? "原版" :
            (NoBandits ? "禁土匪" : "允许土匪") + (Minimum == 0 ? " · 等级不限" : " · " + Minimum + " 级起");
    }

    internal sealed class Rules
    {
        internal bool Candidate;
        internal readonly Dictionary<string, Recruiting> Clans = new Dictionary<string, Recruiting>();
        internal Recruiting For(string id) => Clans.TryGetValue(id, out var r) ? r : new Recruiting();

        internal string Encode() => string.Join(";", Clans.Where(x => x.Value.Active).Select(x =>
            Uri.EscapeDataString(x.Key) + "," + (x.Value.NoBandits ? "1" : "0") + "," + x.Value.Minimum));

        internal void Decode(string text)
        {
            Clans.Clear();
            foreach (var line in (text ?? "").Split(';'))
            {
                var p = line.Split(',');
                if (p.Length != 3 || p[0] == "" || (p[1] != "1" && p[1] != "0") ||
                    !int.TryParse(p[2], out int minimum) || minimum < 0 || minimum > 6) continue;
                Clans[Uri.UnescapeDataString(p[0])] = new Recruiting { NoBandits = p[1] == "1", Minimum = minimum };
            }
        }

        internal static void Promote<T>(IList<T> candidates, Predicate<T> match)
        {
            for (int i = 0; i < candidates.Count; i++)
                if (match(candidates[i]))
                {
                    if (i == 0) return;
                    var candidate = candidates[i];
                    candidates.RemoveAt(i);
                    candidates.Insert(0, candidate);
                    return;
                }
        }

        internal static string HireBlock(bool alreadyOurs, bool hostile, bool hasEmployer, bool underContract, bool busy)
        {
            if (alreadyOurs) return "已为本国效力";
            if (hostile) return "与本国敌对";
            if (hasEmployer && !underContract) return "已是正式封臣";
            return busy ? "正在作战、围城或参加军团" : null;
        }

        internal static bool Affordable(float influence, IEnumerable<int> costs)
        {
            long sum = 0;
            foreach (var cost in costs)
            {
                if (cost < 0) return false;
                sum += cost;
            }
            return sum <= influence;
        }
    }
}
