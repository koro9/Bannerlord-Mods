using System;

namespace RoyalAuthority
{
    internal static class PatrolRules
    {
        internal const float Radius = 18;
        internal static int Quote(bool family, int days, int weekly)
        {
            if (days == 0 && family) return 0;
            if (days != 7 && days != 15 && days != 30 && days != 60) return -1;
            if (family) return 0;
            if (weekly < 0) return -1;
            long cost = (Math.Max(weekly, 1L) * days + 6) / 7;
            return cost <= int.MaxValue ? (int)cost : -1;
        }

        internal static bool InRange(float squared) => squared >= 0 && squared <= Radius * Radius;
        internal static bool SafeFight(float own, float threat) => threat > 0 && own >= threat;
        internal static bool Expired(double end, double now) => end != 0 && !(end > now);
    }
}
