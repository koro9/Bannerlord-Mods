using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace CustomEliteTroops
{
    internal enum Role { Infantry, Archer, Cavalry, HorseArcher }
    internal enum Arm { None, Melee, Bow, Arrows, Crossbow, Bolts, Sling, Stones, Thrown, Shield }
    internal sealed class Kit
    {
        internal bool Mounted, Harness, Compatible = true, FootMelee, RidingMelee, BadMountedRanged;
        internal readonly Arm[] Arms = new Arm[4];
        internal bool Ranged => Arms.Any(x => x == Arm.Bow || x == Arm.Crossbow || x == Arm.Sling);
        internal Role Role => Mounted ? (Ranged ? Role.HorseArcher : Role.Cavalry) :
                                         (Ranged ? Role.Archer : Role.Infantry);
        internal string Error()
        {
            if (Harness && !Mounted) return "请先卸下马具或选择坐骑";
            if (!Compatible) return "马具与坐骑不匹配";
            if (Arms.Contains(Arm.Bow) != Arms.Contains(Arm.Arrows)) return "弓与箭需要配套";
            if (Arms.Contains(Arm.Crossbow) != Arms.Contains(Arm.Bolts)) return "弩与弩矢需要配套";
            if (Arms.Contains(Arm.Sling) != Arms.Contains(Arm.Stones)) return "投石索与石弹需要配套";
            if (!FootMelee) return "需要一把下马后也能使用的近战武器";
            if (Mounted && !RidingMelee) return "需要一把能在马上使用的近战武器";
            if (Mounted && BadMountedRanged) return "请更换为可骑乘使用和装填的远程武器";
            return null;
        }
    }

    internal sealed class Design
    {
        internal const int Minimum = 2000;
        internal string Name = "";
        internal int Price = Minimum;
        internal const int Cap = 270;
        internal int[] Skills = new int[8];
        internal string[] Items = Enumerable.Repeat("", 12).ToArray();
        internal Design Copy() => new Design { Name = Name, Price = Price,
            Skills = (int[])Skills.Clone(), Items = (string[])Items.Clone() };

        internal static int Budget(string value) => int.TryParse(value, out int n) &&
            n >= 0 && n <= 1000 && n % 10 == 0 ? n : 50;

        internal string Error(int budget)
        {
            if (string.IsNullOrWhiteSpace(Name) || Name.Length > 24 ||
                Name.Any(c => char.IsControl(c) || "<>{}".Contains(c)))
                return "名称限 1–24 字，请勿使用尖括号或花括号";
            if (Price < Minimum) return "单价至少为 2,000 第纳尔";
            if (Skills.Length != 8 || Skills.Any(n => n < 0 || n > Cap))
                return $"每项熟练度限 0–{Cap} 点";
            if (Skills.Sum() > budget) return $"超出可分配点数 {Skills.Sum() - budget} 点，请先扣减";
            if (Items.Length != 12 || Items[4] != "" || Items.Any(s => s == null || s.Length > 256))
                return "装备位置无效";
            return null;
        }

        internal bool Adjust(int index, int change, int budget)
        {
            if (index < 0 || index >= Skills.Length || (change != 1 && change != -1 &&
                change != 10 && change != -10 && change != 50 && change != -50)) return false;
            int current = Skills[index];
            int next = change < 0 ? Math.Max(0, current + change) :
                Math.Min(Cap, current + Math.Min(change, Math.Max(0, budget - Skills.Sum())));
            if (next == current) return false;
            Skills[index] = next;
            return true;
        }

        internal static int Quote(int count, int healthy, int price, int funds)
        {
            if (count <= 0 || count > healthy || price < Minimum || (long)price * count > funds) return -1;
            return count * price;
        }

        private static string Pack(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
        private static string Read(string s) => new UTF8Encoding(false,true).GetString(Convert.FromBase64String(s));
        internal string Encode() => string.Join("|", "2", Pack(Name), Price.ToString(CultureInfo.InvariantCulture),
            string.Join(",", Skills), string.Join(",", Items.Select(Pack)));

        internal static Design Decode(string data, int[] original)
        {
            if (string.IsNullOrEmpty(data) || data.Length > 24000) throw new FormatException("设计记录长度异常");
            var fields = data.Split('|');
            if (fields.Length != 5 || (fields[0] != "1" && fields[0] != "2")) throw new FormatException("不支持的设计版本");
            var d = new Design { Name = Read(fields[1]), Price = int.Parse(fields[2], CultureInfo.InvariantCulture),
                Skills = fields[3].Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray(),
                Items = fields[4].Split(',').Select(Read).ToArray() };
            // Older designs saved only positive bonuses. Excess above the cap goes back to the pool.
            if (fields[0] == "1")
            {
                if (d.Skills.Length != 8 || d.Skills.Any(n => n < 0 || n > 1000 || n % 10 != 0) || d.Skills.Sum() > 1000)
                    throw new FormatException("旧版加点无效");
                for (int i = 0; i < d.Skills.Length; i++)
                    d.Skills[i] = Math.Min(Cap, original[i] + d.Skills[i]);
            }
            var error = d.Error(original.Sum() + 1000);
            if (error != null) throw new FormatException(error);
            return d;
        }
    }
}
