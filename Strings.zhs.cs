namespace Sts2Loc;

/// <summary>Simplified Chinese (zhs) text for Sts2ModdedSaveBootstrap. Keys are the exact English passed to L.T / L.F.</summary>
internal static partial class L
{
    private static readonly Dictionary<string, string> Zhs = new()
    {
        // Settings > Saves tab
        ["Saves"] = "存档设置",
        ["MODDED SAVE"] = "模组存档",
        ["Copy my unmodded progress and past runs into this modded save\n" +
         "(the current modded progress is backed up first)"] =
            "将我的无模组进度和历史记录复制到这个模组存档\n（会先备份当前的模组进度）",

        // SSMM's Control Panel
        ["Copy my unmodded progress and past runs into this modded save"] = "将我的无模组进度和历史记录复制到这个模组存档",

        // Status text
        ["Profile {0}:  unmodded {1}   modded {2}"] = "{0}号存档：  无模组 {1}   模组 {2}",
        ["none"] = "无",
        ["No save profiles found yet."] = "还没有找到任何存档。",
        ["Copying replaces modded progress with your unmodded progress. " +
         "The current modded file is backed up next to it first."] =
            "复制会用你的无模组进度替换模组进度。当前的模组存档文件会先在同一位置备份。",

        // After copying
        ["Nothing copied: no unmodded progress found to copy from."] = "未复制任何内容：没有找到可复制的无模组进度。",
        ["Finish or leave your run first."] = "请先完成或离开当前这局游戏。",
        ["Copied progress for 1 profile."] = "已复制1个存档的进度。",
        ["Copied progress for {0} profiles."] = "已复制{0}个存档的进度。",
        ["Steam Cloud didn't take the copy, so it could be undone at the next launch. " +
         "Turn off Steam Cloud for the game in Steam, then copy again."] =
            "Steam云没有接受这次复制，下次启动时可能会被还原。请在Steam中关闭本游戏的Steam云，然后重新复制。",
        ["Restart the game to finish."] = "重启游戏即可完成。",
        ["Copy failed: {0}"] = "复制失败：{0}",
        ["Could not read the save folders: {0}"] = "无法读取存档文件夹：{0}",
    };
}
