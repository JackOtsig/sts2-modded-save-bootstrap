using System.Reflection;
using HarmonyLib;
using StsLogger = MegaCrit.Sts2.Core.Logging.Logger;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace Sts2ModdedSaveBootstrap;

/// <summary>
/// Keeps your progress when you start playing with mods.
///
/// The game keeps modded play in its own save (`modded/profileN`) and copies the unmodded one there
/// on the first modded launch. With Steam Cloud on, its cloud sync then deletes that copy, and the
/// modded save starts empty. Two parts:
///   * <see cref="FirstLaunchFix"/> stops that from happening, with nothing to click;
///   * <see cref="SaveCopy"/>, a button in SSMM or else in Settings > Saves, repairs one that is already empty.
/// </summary>
[ModInitializer(nameof(Initialize))]
public static class Main
{
    public const string ModId = "Sts2ModdedSaveBootstrap";
    public const string Version = "0.5.0";

    public static StsLogger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        // Separate, so a game update that breaks one leaves the other working.
        try
        {
            new Harmony(ModId).PatchAll(Assembly.GetExecutingAssembly());
            Logger.Info($"{ModId} {Version}: the first modded launch keeps your progress.");
        }
        catch (Exception ex) { Logger.Error($"First launch fix disabled: {ex}"); }

        try { Ui.SaveSettingsTab.Install(); }
        catch (Exception ex) { Logger.Error($"Saves tab disabled: {ex}"); }
    }
}
