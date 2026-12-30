using System;
using System.Collections.Generic;
using System.Linq;

namespace RoyalAuthority
{
    internal static class ScenarioTests
    {
        private static int count;
        private static void Check(bool result, string name)
        {
            if (!result) throw new Exception(name);
            count++;
        }

        private static void Main()
        {
            TaleWorlds.Core.MBSaveLoad.CheckCompatibility(Compatibility.Matches, Check);
            var rules = new Rules();
            Check(!rules.Candidate && !rules.For("new").Active, "old campaign defaults");
            rules.Candidate = true;
            Check(rules.Candidate && rules.Clans.Count == 0, "vote setting independent of recruitment");
            var slate = new List<string> { "A", "B", "C", "player", "D" };
            Rules.Promote(slate, c => c == "player");
            Check(string.Join(",", slate.Take(3)) == "player,A,B", "promote before shortlist");
            Rules.Promote(slate, c => c == "player");
            Check(string.Join(",", slate) == "player,A,B,C,D", "stable display order");
            Rules.Promote(slate, c => c == "excluded");
            Check(slate.Count == 5 && slate.First() == "player", "never add excluded clans");
            Check(Rules.HireBlock(false, false, false, false, false) == null, "independent company");
            Check(Rules.HireBlock(false, false, true, true, false) == null, "transfer nonhostile contract");
            Check(Rules.HireBlock(false, true, true, true, false) != null, "enemy employer");
            Check(Rules.HireBlock(true, false, true, true, false) != null, "no duplicate hire");
            Check(Rules.HireBlock(false, false, true, false, false) != null, "do not convert vassals");
            Check(Rules.HireBlock(false, false, false, false, true) != null, "busy company");
            Check(Rules.Affordable(12, new[] { 0, 5, 7 }), "exact influence");
            Check(!Rules.Affordable(11.9f, new[] { 0, 5, 7 }), "insufficient influence");
            Check(!Rules.Affordable(50, new[] { -1 }), "invalid quote");
            Check(Rules.Affordable(0, new[] { 0 }), "own clan call");
            Check(!Rules.Affordable(1, new[] { int.MaxValue, int.MaxValue }), "no overflow");
            var guard = new Recruiting { Minimum = 3, NoBandits = true };
            Check(!guard.Accepts(false, 2) && guard.Accepts(false, 3), "inclusive tier");
            Check(!guard.Accepts(true, 6), "bandits blocked regardless of tier");
            Check(new Recruiting { Minimum = 3 }.Accepts(true, 3), "tier independent of bandit rule");
            Check(new Recruiting { NoBandits = true }.Accepts(false, 1), "no tier floor");
            rules.Clans["a;,b"] = guard;
            rules.Clans["other"] = new Recruiting { Minimum = 6 };
            var loaded = new Rules();
            loaded.Decode(rules.Encode());
            Check(!loaded.For("a;,b").Accepts(true, 4) && loaded.For("a;,b").Minimum == 3, "rule round trip");
            Check(loaded.For("other").Minimum == 6 && !loaded.For("third").Active, "clan isolation");
            loaded.Decode("x,1,-1;y,1,7;bad;z,0,4");
            Check(loaded.Clans.Count == 1 && loaded.For("z").Minimum == 4, "malformed settings");
            loaded.Decode(null);
            Check(loaded.Clans.Count == 0, "empty save");
            PanelTests.Run();
            Authority.CheckIntrigue(Check);
            Authority.CheckPatrol(Check);
            Authority.CheckMarriage(Check);
            Authority.CheckDisband(Check);
            Console.WriteLine($"RoyalAuthority: {count} offline policy checks passed.");
        }
    }
}
