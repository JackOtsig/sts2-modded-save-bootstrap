# Modded Save Bootstrap

A mod for Slay the Spire 2. [Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3852586509).

Did your unlocks disappear when you started using mods? This stops that from happening, and can bring them back if they're already gone.

## What goes wrong

The game keeps a separate save for playing with mods. The first time you start it with mods, it copies your normal progress over. But if Steam Cloud is on, the cloud sync can delete that copy a moment later, and you start from nothing. Your normal save is still there. It's only the modded one that's empty.

## What this mod does

- **If you haven't played with mods yet:** subscribe to this before your first modded launch and your unlocks, stats and past runs carry over. There's nothing to click.
- **If your progress is already gone:** open Settings, go to the **Saves** tab and tick the box. It copies your normal progress and past runs into the modded save and updates Steam Cloud, so it stays. Then restart the game. If you use SSMM (Slay the Spire Mod Menu), the button is in its Control Panel instead of the Saves tab, and you can choose which profiles to copy and whether to copy past runs.

## Good to know

- The button replaces your modded progress, so anything you unlocked with mods on is swapped for your normal progress. The old file is backed up next to it first, and you can see the size and date of both files before you decide.
- Your normal save is only ever read, never changed.
- If Steam Cloud already has modded progress from another PC, the automatic part leaves it alone.
- It's new. It passes tests that run the game's own save code, but few people have used it yet. If you want to be careful, copy `%AppData%\SlayTheSpire2` somewhere safe first, and please leave a comment if anything goes wrong.
- The mod's own text is in English or Simplified Chinese, following the game's language setting (Traditional Chinese too).

It doesn't change gameplay, so other players in co-op don't need it.

![](docs/image.png)

![](docs/01-nossmm-savebootstrap-settings-tab.png)

![](docs/02-ssmm-ssmm-sts2moddedsavebootstrap.png)

## Building

You need the .NET 9 SDK. Run `dotnet build -c Release`. It uses your installed copy of the game if it finds one, and public reference assemblies if it doesn't. The mod is `bin/Release/net9.0/Sts2ModdedSaveBootstrap.dll` plus `Sts2ModdedSaveBootstrap.json`.

Built for game version 0.111.1. Some code comments mention `docs/`, `research/` and `tools/` files from my own workspace. They aren't in this repo and you don't need them to build.

## License

The code in this repo is under the [MIT license](LICENSE). This is an unofficial fan mod. Slay the Spire 2 belongs to Mega Crit, and none of the game's files are included.

## 简体中文

开始使用模组后，解锁内容全都不见了？本模组可以防止这种情况，也可以把已经消失的进度找回来。

游戏会把使用模组时的进度存放在单独的存档中，第一次带模组启动时会复制你原来的进度。但如果开启了 Steam 云，云同步可能随即删除这份复制，于是你只能从零开始。你原来的存档仍然完好。

- **还没有带模组玩过：**在第一次带模组启动之前订阅本模组，解锁内容、统计数据和历史记录就会自动保留。
- **进度已经消失：**打开设置中的“存档设置”标签页并勾选选项。它会把原来的进度和历史记录复制到模组存档，并更新 Steam 云。然后重启游戏。如果你使用 SSMM（Slay the Spire Mod Menu），该按钮位于它的控制面板中，而不在“存档设置”标签页，还可以选择要复制的存档以及是否复制历史记录。

复制会替换当前的模组进度，旧文件会先备份在原文件旁边。你原来的存档只会被读取，不会被修改。本模组较新，建议先备份 %AppData%\SlayTheSpire2 文件夹，遇到问题请留言。多人游戏中其他玩家不需要安装。

本模组的界面文字支持简体中文和繁體中文，跟随游戏的语言设置。
