using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CustomEliteTroops
{
    internal static class Compatibility
    {
        internal const string GameVersion = "1.5.7";
        internal const int ReferenceBuild = 125802;
        internal static bool Matches()
        {
            var v = MBSaveLoad.CurrentVersion;
            return v.ApplicationVersionType == ApplicationVersionType.Release &&
                $"{v.Major}.{v.Minor}.{v.Revision}" == GameVersion &&
                (v.ChangeSet <= 0 || v.ChangeSet == ReferenceBuild);
        }
    }
}
