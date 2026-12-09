using System.Text;
using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
using Sts2Loc;

namespace Sts2ModdedSaveBootstrap;

/// <summary>
/// Copies unmodded progress and run history into the modded save, when asked.
///
/// Everything goes through the game's own save store, then up to Steam Cloud with the game's own
/// upload. Writing only the files on disk isn't enough: at the next launch the cloud sync replaces
/// any file whose time differs from the cloud's copy, which would bring the empty save back.
/// </summary>
internal static class SaveCopy
{
    internal const int MaxProfiles = 3;

    // The limits the game uses when it uploads run history itself.
    private const int HistoryBytes = 5242880, HistoryFiles = 100;

    internal static ISaveStore StoreOf(SaveManager manager) =>
        AccessTools.Field(typeof(SaveManager), "_saveStore")?.GetValue(manager) as ISaveStore
        ?? throw new MissingFieldException(nameof(SaveManager), "_saveStore");

    private static string Progress(int id, bool modded) => ProgressSaveManager.GetProgressPathForProfile(id, modded);
    private static string History(int id, bool modded) => RunHistorySaveManager.GetHistoryPath(id, modded);

    private static (ISaveStore Local, CloudSaveStore? Cloud) Stores()
    {
        var store = StoreOf(SaveManager.Instance);
        return store is CloudSaveStore cloud ? (cloud.LocalStore, cloud) : (store, null);
    }

    internal const string Warning = "Copying replaces modded progress with your unmodded progress. " +
                                    "The current modded file is backed up next to it first.";

    /// <summary>What the button would do, shown before it is pressed.</summary>
    internal static string Describe()
    {
        var sb = new StringBuilder();
        foreach (var (_, text) in Profiles()) sb.AppendLine(text);
        if (sb.Length == 0) sb.AppendLine(L.T("No save profiles found yet."));
        return sb.Append(L.T(Warning)).ToString();
    }

    /// <summary>Every profile with a save, and the size and date of its two files.</summary>
    internal static IEnumerable<(int Id, string Text)> Profiles()
    {
        var local = Stores().Local;
        for (int id = 1; id <= MaxProfiles; id++)
        {
            string from = Progress(id, false), to = Progress(id, true);
            if (local.FileExists(from) || local.FileExists(to))
                yield return (id, L.F("Profile {0}:  unmodded {1}   modded {2}", id, Size(from), Size(to)));
        }

        string Size(string path) => local.FileExists(path)
            ? $"{local.GetFileSize(path) / 1024}KB ({local.GetLastModifiedTime(path).ToLocalTime():yyyy-MM-dd HH:mm})"
            : L.T("none");
    }

    private static IEnumerable<int> Chosen() =>
        Enumerable.Range(1, MaxProfiles).Where(id => ModMenuPage.CopyProfiles.Contains(id.ToString()));

    /// <summary>Why a copy can't be made now, or null.</summary>
    internal static string? WhyNot()
    {
        if (RunManager.Instance?.IsInProgress == true) return L.T("Finish or leave your run first.");
        var local = Stores().Local;
        return Chosen().Any(id => local.FileExists(Progress(id, false)))
            ? null : L.T("The chosen profiles have no unmodded progress to copy.");
    }

    /// <summary>Copies the chosen profiles that have unmodded progress. Returns a summary for the player.</summary>
    internal static async Task<string> CopyNow()
    {
        if (WhyNot() is { } why) return why;

        var (local, cloud) = Stores();
        bool pastRuns = ModMenuPage.CopyPastRuns;   // one value for the whole copy
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var copied = new List<int>();

        foreach (int id in Chosen())
        {
            string from = Progress(id, false), to = Progress(id, true);
            string? progress = local.FileExists(from) ? local.ReadFile(from) : null;
            if (string.IsNullOrWhiteSpace(progress)) continue;

            if (local.FileExists(to) && local.ReadFile(to) is { Length: > 0 } old)
            {
                string backup = $"{to}.pre-copy-{stamp}.bak";
                local.WriteFile(backup, old);
                if (local.ReadFile(backup) != old) throw new IOException($"Could not back up {to}; nothing was replaced.");
                Main.Logger.Info($"Backed up {to} to {backup}.");
            }

            local.WriteFile(to, progress);
            if (local.ReadFile(to) != progress) throw new IOException($"Could not write {to}.");
            int runs = !pastRuns ? 0 : CopyMissingRuns(local, History(id, false), History(id, true));
            copied.Add(id);
            Main.Logger.Info($"Profile {id}: copied unmodded progress ({progress.Length} characters) and {runs} past run(s).");
        }

        if (copied.Count == 0) return L.T("Nothing copied: no unmodded progress found to copy from.");

        // Before anything else runs: the game still holds the old progress, and its next save would
        // write that back over the copy.
        SaveManager.Instance.InitProgressData();

        var lines = new List<string>
        {
            copied.Count == 1 ? L.T("Copied progress for 1 profile.") : L.F("Copied progress for {0} profiles.", copied.Count),
        };
        if (cloud is not null && !await Upload(cloud, copied, pastRuns))
            lines.Add(L.T("Steam Cloud didn't take the copy, so it could be undone at the next launch. " +
                          "Turn off Steam Cloud for the game in Steam, then copy again."));
        lines.Add(L.T("Restart the game to finish."));
        return string.Join("\n", lines);
    }

    /// <summary>Adds past runs the modded save doesn't have. Never replaces one.</summary>
    private static int CopyMissingRuns(ISaveStore local, string from, string to)
    {
        if (!local.DirectoryExists(from)) return 0;
        if (!local.DirectoryExists(to)) local.CreateDirectory(to);
        int count = 0;
        foreach (string name in local.GetFilesInDirectory(from).Where(n => n.EndsWith(".run", StringComparison.Ordinal)))
        {
            string source = $"{from}/{name}", target = $"{to}/{name}";
            if (local.FileExists(target) || local.ReadFile(source) is not { Length: > 0 } run) continue;
            local.WriteFile(target, run);
            local.SetLastModifiedTime(target, local.GetLastModifiedTime(source));   // the upload keeps the newest runs
            count++;
        }
        return count;
    }

    private static async Task<bool> Upload(CloudSaveStore cloud, List<int> profiles, bool pastRuns)
    {
        bool ok = true;
        foreach (int id in profiles)
        {
            string path = Progress(id, true);
            await cloud.OverwriteCloudWithLocal(path);      // logs its own failures instead of throwing
            if (pastRuns)
                foreach (var upload in cloud.OverwriteCloudWithLocalDirectory(History(id, true), HistoryBytes, HistoryFiles))
                    await upload;
            ok &= cloud.CloudStore.FileExists(path) && cloud.CloudStore.ReadFile(path) == cloud.LocalStore.ReadFile(path);
        }
        Main.Logger.Info(ok ? "Steam Cloud has the copied progress." : "Steam Cloud did not take the copied progress.");
        return ok;
    }
}
