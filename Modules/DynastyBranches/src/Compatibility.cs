namespace DynastyBranches
{
    internal static class Compatibility
    {
        internal const string GameVersion = "1.5.7";
        internal const int ReferenceBuild = 125802;
        internal static string Block(bool release, int major, int minor, int patch, int build,
            bool ironman, bool saving, bool upgrading)
        {
            if (!release || $"{major}.{minor}.{patch}" != GameVersion ||
                (build > 0 && build != ReferenceBuild))
                return $"宗族分封仅适配霸主正式版 v{GameVersion}.{ReferenceBuild}。检测到其他版本，已禁用操作。";
            if (ironman) return "铁人档无法可靠回退，已禁用操作。请使用可独立备份的普通测试档。";
            if (saving) return "游戏正在保存，请稍后再试。";
            if (upgrading) return "游戏正在升级旧档。请先完成转换，另存为新文件并重新载入。";
            return null;
        }
    }
}
