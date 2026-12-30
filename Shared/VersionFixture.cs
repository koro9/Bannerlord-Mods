// Compile the production version checks against a controllable game version.
namespace TaleWorlds.Library
{
    public enum ApplicationVersionType { Release, Beta }
}

namespace TaleWorlds.Core
{
    using TaleWorlds.Library;

    public static class MBSaveLoad
    {
        public static bool IsUpdatingGameVersion;
        public static (ApplicationVersionType ApplicationVersionType, int Major, int Minor, int Revision, int ChangeSet)
            CurrentVersion = (ApplicationVersionType.Release, 1, 5, 8, 128017);

        public static void CheckCompatibility(System.Func<bool> matches, System.Action<bool, string> check)
        {
            var current = CurrentVersion;
            try
            {
                check(matches(), "1.5.8 release supported");
                CurrentVersion.ChangeSet = 0;
                check(matches(), "unknown build on supported patch");
                CurrentVersion.ChangeSet = 128018;
                check(!matches(), "different build rejected");
                CurrentVersion = (ApplicationVersionType.Release, 1, 5, 7, 125802);
                check(!matches(), "previous patch rejected");
                CurrentVersion = (ApplicationVersionType.Beta, 1, 5, 8, 128017);
                check(!matches(), "beta rejected");
            }
            finally { CurrentVersion = current; }
        }
    }
}
