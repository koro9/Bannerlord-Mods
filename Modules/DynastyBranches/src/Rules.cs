using System;
using System.Linq;

namespace DynastyBranches
{
    internal static class Rules
    {
        internal const string Prefix = "dynastybranch_";
        internal const int Grant = 20000;
        internal const int InfluenceCost = 500;
        internal const int InitialRelation = 100;
        internal const string Fee = "20,000 第纳尔 + 500 影响力";
        internal static string NameError(string value, Func<string,bool> taken)
        {
            string name = value?.Trim() ?? "";
            if (name.Length < 1 || name.Length > 24) return "家族名需要 1 到 24 个字符。";
            if (name.Any(x => char.IsControl(x) || "{}<>".IndexOf(x) >= 0))
                return "请去掉换行、控制字符、尖括号和花括号。";
            if (taken(name)) return "已有同名家族，请换一个名字。";
            return null;
        }
        internal static string Eligibility(bool ruler, int fiefs, int gold, float influence)
        {
            if (!ruler) return "只有本国君主可以分封。";
            if (fiefs < 2) return "本家需要至少两座城镇或城堡，分封后保留一座。";
            if (gold < Grant) return "需要准备 20,000 第纳尔交给新族长。";
            if (!(influence >= InfluenceCost)) return "分封需要 500 影响力。";
            return null;
        }
    }
}
