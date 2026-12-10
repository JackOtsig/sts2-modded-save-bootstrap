using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;
using MegaCrit.Sts2.addons.mega_text;
using Sts2Loc;

namespace Sts2ModdedSaveBootstrap.Ui;

/// <summary>
/// Adds a "Saves" tab to the game's Settings screen with an explicit copy action, for players without
/// SSMM. With it, the same is on the mod's page there (<see cref="ModMenuPage"/>) and this tab isn't added.
///
/// This part is a button because it replaces a save: the player decides, after seeing both files.
///
/// UI notes, carried over from the Room Filter's injector:
///   * NSettingsPanel._Ready() ends with `_firstControl = list.First()` over its settings
///     options, so it THROWS on an empty panel -- populate BEFORE AddChild, which also gets us
///     the stock focus wiring for free.
///   * IsSettingsOption(c) returns NButton.IsEnabled for buttons, and NRunModifierTickbox is an
///     NButton, so our action row is focusable.
///   * NTickbox.IsTicked's setter touches _outline (resolved in _Ready), so state is only set
///     after the node is in the tree.
///   * MegaRichTextLabel is a RichTextLabel, NOT a Label, and collapses to zero height in a
///     VBoxContainer unless FitContent is set.
/// </summary>
internal static class SaveSettingsTab
{
    private const string TabNodeName = "ModdedSaveTab";
    private const string PanelNodeName = "ModdedSaveSettings";
    private const string RowScenePath = "res://scenes/screens/custom_run/modifier_tickbox.tscn";

    private const int ActHeadingHeight = 44;
    private const int RowHeight = 34;

    /// <summary>The stock settings rows' label sizes: up to 28 px, never below 18 px when shrunk to fit.</summary>
    private const int MinFontSize = 18;
    private const int MaxFontSize = 28;

    private static bool _busy;
    private static MegaRichTextLabel? _statusLabel;
    private static NRunModifierTickbox? _actionRow;

    internal static void Install()
    {
        if (Engine.GetMainLoop() is not SceneTree tree)
        {
            Main.Logger.Warn("Main loop is not a SceneTree; cannot add the Saves tab.");
            return;
        }
        tree.NodeAdded += OnNodeAdded;
        Main.Logger.Info("Watching for the Settings screen to add the Saves tab.");
    }

    private static void OnNodeAdded(Node node)
    {
        // Asked here, not in Install: SSMM sets MenuApi after every mod has loaded.
        if (node is not NSettingsTabManager manager || ModMenuPage.MenuApi >= 2) return;
        manager.Connect(
            Node.SignalName.Ready,
            Callable.From(() => { try { Inject(manager); } catch (Exception ex)
                { Main.Logger.Error($"Could not add the Saves tab (stock settings unaffected): {ex}"); } }),
            (uint)GodotObject.ConnectFlags.OneShot);
    }

    private static void Inject(NSettingsTabManager manager)
    {
        if (manager.GetNodeOrNull(TabNodeName) != null) return;

        var tabsField = typeof(NSettingsTabManager)
            .GetField("_tabs", BindingFlags.Instance | BindingFlags.NonPublic);
        if (tabsField?.GetValue(manager) is not System.Collections.IDictionary tabs || tabs.Count == 0)
        {
            Main.Logger.Warn("NSettingsTabManager._tabs missing or empty; cannot add the tab.");
            return;
        }

        // Template off a STOCK panel only. Another mod may already have injected its own tab
        // (our Room Filter does), and cloning that would duplicate its contents. Stock panels
        // also must not be the General one, whose NDropdownPositioner keeps its dropdown node
        // outside the panel and would leave a stray language dropdown floating over our tab.
        NSettingsTab? templateTab = null;
        NSettingsPanel? templatePanel = null;
        foreach (System.Collections.DictionaryEntry entry in tabs)
        {
            if (entry.Key is not NSettingsTab t || entry.Value is not NSettingsPanel pnl) continue;
            if (IsModInjected(pnl.Name) || IsModInjected(t.Name)) continue;
            bool hasDropdown = FindDescendant<NDropdownPositioner>(pnl) != null;
            if (templateTab is null || !hasDropdown) { templateTab = t; templatePanel = pnl; }
            if (!hasDropdown) break;
        }

        if (templateTab is null || templatePanel is null)
        {
            Main.Logger.Warn("No stock tab/panel to use as a template.");
            return;
        }

        var headingTemplate = FindDescendant<MegaRichTextLabel>(templatePanel);
        var tickboxScene = GD.Load<PackedScene>(RowScenePath);
        if (headingTemplate is null || tickboxScene is null)
        {
            Main.Logger.Warn("Missing a label template or the tickbox scene; cannot build the tab.");
            return;
        }

        var panel = (NSettingsPanel)templatePanel.Duplicate();
        panel.Name = PanelNodeName;
        panel.UniqueNameInOwner = false;

        var content = panel.GetNodeOrNull<VBoxContainer>("VBoxContainer");
        if (content is null) { panel.QueueFree(); return; }
        foreach (var child in content.GetChildren().ToList()) { content.RemoveChild(child); child.QueueFree(); }

        MegaRichTextLabel NewLabel(int height)
        {
            var l = (MegaRichTextLabel)headingTemplate.Duplicate();
            l.Name = $"Label{content.GetChildCount()}";
            l.UniqueNameInOwner = false;
            l.FitContent = true;
            l.ScrollActive = false;
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            l.MinFontSize = MinFontSize;
            l.MaxFontSize = MaxFontSize;
            l.CustomMinimumSize = new Vector2(l.CustomMinimumSize.X, height);
            content.AddChild(l);
            return l;
        }

        var heading = NewLabel(ActHeadingHeight);
        _statusLabel = NewLabel(RowHeight * 3);

        _actionRow = tickboxScene.Instantiate<NRunModifierTickbox>(PackedScene.GenEditState.Disabled);
        _actionRow.CustomMinimumSize = new Vector2(_actionRow.CustomMinimumSize.X, RowHeight * 2);
        content.AddChild(_actionRow);

        var tab = (NSettingsTab)templateTab.Duplicate();
        tab.Name = TabNodeName;
        tab.UniqueNameInOwner = false;

        templatePanel.GetParent().AddChild(panel);
        templateTab.GetParent().AddChild(tab);
        tabs.Add(tab, panel);
        tab.Connect(NClickableControl.SignalName.Released,
            Callable.From<NClickableControl>(_ => manager.Call("SwitchTabTo", tab)));

        // Safe only now that _Ready has run on everything.
        SetTabLabel(tab, L.T("Saves"));
        heading.Text = L.T("Modded Save");
        SetRowText(_actionRow, L.T(
            "Copy my unmodded progress and past runs into this modded save\n" +
            "(the current modded progress is backed up first)"));
        RefreshStatus();
        _actionRow.IsTicked = false;
        _actionRow.Toggled += OnActionToggled;

        panel.Visible = false;
        try { tab.Deselect(); } catch { /* cosmetic */ }

        Main.Logger.Info("Added the Saves tab.");
    }

    private static bool IsModInjected(string? name) =>
        name is not null && (name.StartsWith("RoomFilter", StringComparison.Ordinal)
                             || name.StartsWith("ModdedSave", StringComparison.Ordinal));

    private static async void OnActionToggled(NTickbox box)
    {
        if (_busy || !box.IsTicked) return;          // untick is a no-op; only the tick acts

        _busy = true;
        string result;
        try { result = await SaveCopy.CopyNow(); }
        catch (Exception ex)
        {
            Main.Logger.Error($"Copy failed: {ex}");
            result = L.F("Copy failed: {0}", ex.Message);
        }
        _busy = false;

        // The Settings screen may have been closed while the copy was uploading.
        if (GodotObject.IsInstanceValid(_statusLabel)) _statusLabel!.Text = result;
        if (GodotObject.IsInstanceValid(box)) box.IsTicked = false;
    }

    /// <summary>Show what the action would actually do, before it is clicked.</summary>
    private static void RefreshStatus()
    {
        if (_statusLabel is null) return;
        try
        {
            _statusLabel.Text = SaveCopy.Describe();
        }
        catch (Exception ex)
        {
            _statusLabel.Text = L.F("Could not read the save folders: {0}", ex.Message);
        }
    }

    private static void SetRowText(NRunModifierTickbox box, string text)
    {
        var label = box.GetNodeOrNull<MegaRichTextLabel>("%Description")
                    ?? FindDescendant<RichTextLabel>(box) as RichTextLabel;
        if (label is not null) { label.Text = text; return; }
        box.TooltipText = text;
    }

    private static void SetTabLabel(NSettingsTab tab, string text)
    {
        var field = typeof(NSettingsTab).GetField("_label", BindingFlags.Instance | BindingFlags.NonPublic);
        if (field?.GetValue(tab) is Label label) { label.Text = text; return; }
        foreach (var l in FindDescendants<Label>(tab)) { l.Text = text; return; }
        tab.TooltipText = text;
    }

    private static T? FindDescendant<T>(Node root) where T : Node
    {
        foreach (var child in root.GetChildren())
        {
            if (child is T hit) return hit;
            var deeper = FindDescendant<T>(child);
            if (deeper != null) return deeper;
        }
        return null;
    }

    private static IEnumerable<T> FindDescendants<T>(Node root) where T : Node
    {
        foreach (var child in root.GetChildren())
        {
            if (child is T hit) yield return hit;
            foreach (var deeper in FindDescendants<T>(child)) yield return deeper;
        }
    }
}
