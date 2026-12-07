using System.ComponentModel;
using Sts2Loc;

namespace Sts2ModdedSaveBootstrap;

/// <summary>
/// The copy as a Control Panel action in SSMM. SSMM finds this class by its name, so nothing
/// here needs it: without SSMM, the button in Settings > Saves does the same.
/// </summary>
internal static class ModMenuPage
{
    [DisplayName("Copy my unmodded progress and past runs into this modded save")]
    [Description("Copying replaces modded progress with your unmodded progress. " +
                 "The current modded file is backed up next to it first.")]
    public static Task<string> CopyProgress() => SaveCopy.CopyNow();

    internal static string Translate(string english) => L.T(english);
}
