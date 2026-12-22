using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RoyalAuthority
{
    internal enum Payment { Standard, Mixed, Gold }

    internal readonly struct Price
    {
        internal const int Exchange = 250;
        internal readonly int Gold, Influence;
        internal Price(int gold, int influence) { Gold = gold; Influence = influence; }
        internal int Total => Gold + Exchange * Influence;
        internal string Summary => $"{Gold:N0} 第纳尔 + {Influence} 影响力，或 {Total:N0} 第纳尔";
        internal string Amount => Influence == 0 ? $"{Gold:N0} 第纳尔" : $"{Gold:N0} 第纳尔 + {Influence} 影响力";
        internal bool Fits(int gold, float influence) => Gold <= gold && (Influence == 0 || Influence <= influence);

        internal Price Pay(Payment mode, float available)
        {
            int paid = mode == Payment.Standard ? Influence : mode == Payment.Gold ? 0 :
                (int)Math.Floor(Math.Min(Influence, Math.Max(0, available)));
            return new Price(Total - paid * Exchange, paid);
        }

        // Interpolate between the agreed loyalty examples at 5, 15, ..., 95.
        private static readonly double[] Loyalty = { .3, .5, .7, .9, 1, 1.3, 1.6, 2, 2.5, 3 };
        internal static Price Quote(bool foreignClan, bool foreignKingdom, double loyalty)
        {
            if (double.IsNaN(loyalty) || double.IsInfinity(loyalty)) throw new ArgumentOutOfRangeException(nameof(loyalty));
            double factor = foreignClan && foreignKingdom ? .5 : foreignClan || foreignKingdom ? 1 : 3;
            double pos = Math.Max(0, Math.Min(9, (loyalty - 5) / 10));
            int i = Math.Min(8, (int)pos);
            double amount = factor * (Loyalty[i] + (Loyalty[i + 1] - Loyalty[i]) * (pos - i));
            int points = (int)Math.Round(200 * amount, MidpointRounding.AwayFromZero);
            return new Price(Exchange * points, points);
        }
    }

    internal sealed class Cooldowns
    {
        private readonly Dictionary<string, double> until = new Dictionary<string, double>();
        internal void Start(string id, double now) => until[id] = now + 30;
        internal int Days(string id, double now) => until.TryGetValue(id, out double expiry) && expiry > now
            ? (int)Math.Ceiling(expiry - now) : 0;
        internal string Encode(double now) => string.Join(";", until.Where(kv => kv.Value > now).Select(kv =>
            Uri.EscapeDataString(kv.Key) + "," + kv.Value.ToString("R", CultureInfo.InvariantCulture)));
        internal void Decode(string value)
        {
            until.Clear();
            foreach (string row in (value ?? "").Split(';'))
            {
                var p = row.Split(',');
                if (p.Length == 2 && p[0].Length > 0 && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double day)
                    && !double.IsInfinity(day) && day > 0) until[Uri.UnescapeDataString(p[0])] = day;
            }
        }
    }
}
