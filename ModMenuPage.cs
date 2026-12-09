using System.ComponentModel;
using ModMenu;
using Sts2Loc;

namespace Sts2ModdedSaveBootstrap;

/// <summary>
/// The mod's settings and its copy button in SSMM, which finds this class by its name, so nothing here
/// needs it. Without SSMM the settings keep these defaults and the button is in Settings > Saves.
///
/// <see cref="FirstLaunchFix"/> has no switch: it acts once, while the first modded launch is still
/// loading, before a player could open a menu. The backup has none either, so a copy can be undone.
/// </summary>
internal static class ModMenuPage
{
    /// <summary>0 without SSMM, or with one from before checklists and questions: the Saves tab is needed then.</summary>
    internal static int MenuApi { get; private set; }

    [DisplayName("Profiles to copy")]
    [Description("Open the list to see the size and date of each profile's unmodded and modded save.")]
    [Setting(Choices = nameof(Profiles))]
    public static HashSet<string> CopyProfiles { get; set; } = ["1", "2", "3"];

    [DisplayName("Copy past runs too")]
    [Description("Adds the runs your modded save doesn't have. It never replaces one.")]
    public static bool CopyPastRuns { get; set; } = true;

    [DisplayName("Copy my unmodded progress into this modded save")]
    [Description("Copies the profiles chosen in this mod's settings. Restart the game afterwards.")]
    [Action(BlockedBy = nameof(WhyNotCopy), Confirm = SaveCopy.Warning)]
    public static Task<string> CopyProgress() => SaveCopy.CopyNow();

    private static string? WhyNotCopy() => SaveCopy.WhyNot();

    private static IEnumerable<(string Value, string Label, string Group)> Profiles() =>
        SaveCopy.Profiles().Select(p => (p.Id.ToString(), p.Text, ""));

    internal static string Translate(string english) => L.T(english);
}
