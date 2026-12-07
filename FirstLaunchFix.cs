using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;

namespace Sts2ModdedSaveBootstrap;

/// <summary>
/// Uploads the first modded launch's save copy instead of letting the cloud sync delete it.
///
/// THE BUG. Startup runs ModManager.Initialize, which copies the unmodded saves into `modded/`, then
/// NGame.DoCloudSync. That asks SaveManager.ShouldOverwriteCloudWithLocal: upload, or download? It
/// says download whenever the cloud holds any file at all, and the unmodded saves are there. The
/// download then deletes every local file the cloud lacks, which is the whole fresh copy.
///
/// THE FIX. On the launch that made the copy, answer "upload", but only if the cloud has no modded
/// save. If it has one (a second PC, a reinstall), that save is real progress and the normal
/// download is right. The upload only covers `modded/` files, so unmodded saves are never touched.
/// </summary>
[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.ShouldOverwriteCloudWithLocal))]
internal static class FirstLaunchFix
{
    [HarmonyPostfix]
    private static void Postfix(SaveManager __instance, ref bool __result)
    {
        if (__result || !ModManager.UnmoddedSavesWereCopied) return;
        try
        {
            if (SaveCopy.StoreOf(__instance) is not CloudSaveStore store || CloudHasModdedSave(store)) return;
            __result = true;
            Main.Logger.Info("First modded launch: uploading the copied saves so Steam Cloud keeps them.");
        }
        catch (Exception ex) { Main.Logger.Error($"First launch fix skipped: {ex}"); }
    }

    private static bool CloudHasModdedSave(CloudSaveStore store)
    {
        var paths = new List<string> { ProfileSaveManager.GetProfileSavePath(true) };
        for (int id = 1; id <= SaveCopy.MaxProfiles; id++)
        {
            paths.Add(ProgressSaveManager.GetProgressPathForProfile(id, true));
            paths.Add(RunSaveManager.GetRunSavePath(id, "current_run.save", true));
            paths.Add(RunSaveManager.GetRunSavePath(id, "current_run_mp.save", true));
        }
        return paths.Any(store.CloudStore.FileExists);
    }
}
