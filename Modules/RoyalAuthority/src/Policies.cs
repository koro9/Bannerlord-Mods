using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Library;

namespace RoyalAuthority
{
    internal static class Policies
    {
        private static bool installed;
        internal static void Install()
        {
            if (installed) return;
            var harmony = new Harmony("koro.bannerlord.royalauthority");
            try
            {
                harmony.PatchAll(typeof(Policies).Assembly);
                installed = true;
            }
            catch
            {
                harmony.UnpatchAll(harmony.Id);
                throw;
            }
        }

        // Vanilla sorts the full slate before taking the finalists, then sorts it for display.
        // Keep all native candidates, sponsors, votes and scores intact.
        [HarmonyPatch(typeof(KingdomDecision), nameof(KingdomDecision.SortDecisionOutcomes))]
        private static class Claim
        {
            private static void Postfix(KingdomDecision __instance, MBList<DecisionOutcome> __result)
            {
                if (!(__instance is SettlementClaimantDecision decision) || Authority.Current?.Rules.Candidate != true) return;
                var clan = Clan.PlayerClan;
                if (clan?.Kingdom == null || clan.IsUnderMercenaryService || decision.ClanToExclude == clan ||
                    decision.Settlement?.MapFaction != clan.Kingdom || __result == null) return;
                Rules.Promote<DecisionOutcome>(__result, o =>
                    o is SettlementClaimantDecision.ClanAsDecisionOutcome claimant && claimant.Clan == clan);
            }
        }

        private static bool Accept(MobileParty party, CharacterObject troop)
        {
            var rules = Authority.Current?.Rules;
            if (rules == null || rules.Clans.Count == 0 || party == null || party.IsMainParty || !party.IsLordParty ||
                troop == null || troop.IsHero) return true;
            var clan = party.LeaderHero?.Clan;
            if (!Authority.Controls(clan) || !rules.Clans.TryGetValue(clan.StringId, out var filter)) return true;
            return filter.Accepts(troop.Occupation == Occupation.Bandit || troop.Culture?.IsBandit == true, troop.Tier);
        }

        // Intercept before payment and removal from the source roster.
        [HarmonyPatch(typeof(RecruitmentCampaignBehavior), "ApplyInternal")]
        private static class Volunteers
        {
            private static bool Prefix(MobileParty __0, CharacterObject __3) => Accept(__0, __3);
        }

        [HarmonyPatch(typeof(RecruitPrisonersCampaignBehavior), "RecruitPrisonersAi")]
        private static class Prisoners
        {
            private static bool Prefix(MobileParty __0, CharacterObject __1) => Accept(__0, __1);
        }

        // Rescued soldiers are offered directly to the winner after a battle.
        // Scope this to that transfer, never troop upgrades or general roster changes.
        [HarmonyPatch(typeof(MapEvent), "LootDefeatedPartyPrisoners")]
        private static class Rescues
        {
            private static readonly MethodInfo Owner = AccessTools.PropertyGetter(typeof(TroopRoster), "OwnerParty");
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var add = AccessTools.Method(typeof(TroopRoster), nameof(TroopRoster.AddToCounts));
                var transfer = AccessTools.Method(typeof(Rescues), nameof(Transfer));
                foreach (var instruction in instructions)
                {
                    if (instruction.Calls(add))
                    {
                        instruction.opcode = System.Reflection.Emit.OpCodes.Call;
                        instruction.operand = transfer;
                    }
                    yield return instruction;
                }
            }

            private static int Transfer(TroopRoster roster, CharacterObject troop, int count, bool first,
                int wounded, int xp, bool remove, int index)
            {
                if (count > 0 && !troop.IsHero && Authority.Current?.Rules.Clans.Count > 0 &&
                    Owner?.Invoke(roster, null) is PartyBase party && party.IsMobile && party.MemberRoster == roster &&
                    !Accept(party.MobileParty, troop)) return -1;
                return roster.AddToCounts(troop, count, first, wounded, xp, remove, index);
            }
        }
    }
}
