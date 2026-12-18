using System;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace DynastyBranches
{
    internal static class BranchProfile
    {
        internal static bool IsVassal(Clan clan, Kingdom realm) =>
            clan != null && realm != null && clan.Kingdom == realm && realm.Clans.Contains(clan) &&
            clan.IsNoble && !clan.IsUnderMercenaryService && !clan.IsMinorFaction && !clan.IsRebelClan &&
            !clan.IsEliminated && clan.Leader != null && clan.Leader.Clan == clan && clan.Leader.IsLord;

        // v1.5.7 exposes a public getter but a non-public setter. Never patch the game or its saves.
        // If another version blocks the setter, the in-mod profile remains available.
        internal static bool Record(Clan c, Hero founder, Settlement seat, bool companion)
        {
            try
            {
                string title = companion ? "同伴" : "亲族";
                var intro = new TextObject("{=!}" + $"在{Hero.MainHero.Name}统治{c.Kingdom.Name}期间，" +
                    $"{title}{founder.Name}受封于{seat.Name}，成为这个家族的首任族长。");
                var setter = typeof(Clan).GetProperty(nameof(Clan.EncyclopediaText),
                    BindingFlags.Instance | BindingFlags.Public)?.GetSetMethod(true);
                if (setter == null) return false;
                setter.Invoke(c, new object[] { intro });
                return c.EncyclopediaText?.ToString() == intro.ToString();
            }
            catch (Exception) { return false; }
        }

        internal static string Report(Clan c)
        {
            string intro = c.EncyclopediaText?.ToString();
            if (string.IsNullOrWhiteSpace(intro))
                intro = $"这是由本家册封的分支家族，现任族长为{c.Leader?.Name}，现有领地 {c.Fiefs.Count} 处。";
            var realm = Branch.Realm;
            string membership = IsVassal(c, realm) ? realm.Name + " · 正式封臣" : "未通过封臣检查";
            var marriage = Campaign.Current.Models.MarriageModel;
            string status;
            if (!marriage.IsClanSuitableForMarriage(c)) status = "原版判定家族当前不具备联姻资格";
            else
            {
                var eligible = c.AliveLords.Where(h => h.IsActive && !h.IsChild && h.Spouse == null &&
                    h.CanMarry() && marriage.IsSuitableForMarriage(h)).ToList();
                status = eligible.Count == 0 ? "家族通过，暂无适婚成员" :
                    "家族通过，适婚 " + eligible.Count + " 人：" +
                    string.Join("、", eligible.Take(5).Select(h => h.Name.ToString())) + (eligible.Count > 5 ? "…" : "");
            }
            return $"{c.Name}　族长：{c.Leader?.Name}\n{intro}\n归属：{membership}\n" +
                $"对本家关系：{c.GetRelationWithClan(Branch.House)}\n联姻：{status}\n" +
                "具体婚配仍取决于双方亲缘、婚姻状况和游戏规则。";
        }
    }
}
