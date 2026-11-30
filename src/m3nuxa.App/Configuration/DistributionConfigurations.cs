using System.Text;

namespace m3nuxa.App.Configuration;

internal static class DistributionConfigurations
{
    private sealed record Seed(string Id, string NameKey, Func<Func<string, string>, AppConfig> Create);

    private static readonly Seed[] Seeds =
    [
        new("windows-v1", "SeedWindowsName", CreateWindows),
        new("files-v1", "SeedFilesName", CreateFiles)
    ];

    internal static void ImportMissing(ConfigStore store, Func<string, string> text)
    {
        var directory = store.ConfigDirectory ?? throw new InvalidOperationException("A configuration directory is required.");
        var marker = Path.Combine(directory, ".m3nuxa-seeded-configurations");
        var imported = File.Exists(marker)
            ? new HashSet<string>(File.ReadAllLines(marker), StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var seed in Seeds)
        {
            if (imported.Contains(seed.Id)) continue;

            var seedPath = Path.Combine(directory, $"seed-{seed.Id}.json");
            if (File.Exists(seedPath))
            {
                imported.Add(seed.Id);
                SaveMarker(marker, imported);
                continue;
            }

            var baseName = text(seed.NameKey);
            var name = UniqueName(baseName, store.ListConfigurations().Select(entry => entry.Name));
            var draft = store.CreateConfigurationDraft(name);
            draft.SourcePath = seedPath;
            draft.Config = seed.Create(text);
            draft.Config.Name = name;

            var result = store.SaveProfile(draft, null);
            if (!result.Success)
                throw new IOException($"{name}: {result.Error ?? "Configuration could not be saved."}");

            imported.Add(seed.Id);
            SaveMarker(marker, imported);
        }
    }

    private static string UniqueName(string baseName, IEnumerable<string> existingNames)
    {
        var names = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
        if (!names.Contains(baseName)) return baseName;
        for (var suffix = 2; ; suffix++)
        {
            var candidate = $"{baseName} ({suffix})";
            if (!names.Contains(candidate)) return candidate;
        }
    }

    private static void SaveMarker(string path, IEnumerable<string> imported)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllLines(temporary, imported.Order(StringComparer.OrdinalIgnoreCase), Encoding.UTF8);
            File.Move(temporary, path, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static AppConfig CreateWindows(Func<string, string> text)
    {
        var menu = new ConfigurationTreeBuilder(text);
        MenuNode Action(string name, ActionKind kind, string value, string icon, string color, string arguments = "") => menu.Action(name, kind, value, icon, color, arguments);
        MenuNode Group(string name, string icon, string color, params MenuNode[] children) => menu.Group(name, icon, color, children);
        MenuNode Settings(string name, string page, string icon) => Action(name, ActionKind.RunProgram,
            "{env:SystemRoot}\\explorer.exe", icon, "#4E9DEB", $"ms-settings:{page}");

        return new AppConfig
        {
            Name = text("SeedWindowsName"),
            Items =
            [
                Group("DefaultFolders", "folder", "#E5A32D",
                    Action("Workflow_Desktop", ActionKind.OpenFolder, "{knownFolder:Desktop}", "desktop", "#4E9DEB"),
                    Action("Workflow_Documents", ActionKind.OpenFolder, "{knownFolder:Documents}", "file", "#5B8DEF"),
                    Action("Workflow_Downloads", ActionKind.OpenFolder, "{knownFolder:Downloads}", "download", "#26A69A"),
                    Action("Workflow_Pictures", ActionKind.OpenFolder, "{knownFolder:Pictures}", "image", "#D974B4"),
                    Action("Workflow_Music", ActionKind.OpenFolder, "{knownFolder:Music}", "music", "#A477DB"),
                    Action("Workflow_Videos", ActionKind.OpenFolder, "{knownFolder:Videos}", "video", "#E57568"),
                    Action("Workflow_Profile", ActionKind.OpenFolder, "{knownFolder:Profile}", "user-circle", "#D4993D")),
                Group("DefaultPrograms", "grid-alt", "#4E9DEB",
                    Action("DefaultExplorer", ActionKind.RunProgram, "{env:SystemRoot}\\explorer.exe", "folder-open", "#E5A32D"),
                    Action("DefaultNotepad", ActionKind.RunProgram, "{env:SystemRoot}\\System32\\notepad.exe", "notepad", "#5B8DEF"),
                    Action("DefaultTaskManager", ActionKind.RunProgram, "{env:SystemRoot}\\System32\\taskmgr.exe", "task", "#26A69A")),
                Group("SeedSettingsGroup", "cog", "#5B8DEF",
                    Settings("SeedSettingsHome", "", "cog"),
                    Settings("SeedSettingsDisplay", "display", "desktop"),
                    Settings("SeedSettingsPersonalization", "personalization", "paint"),
                    Settings("SeedSettingsBluetooth", "bluetooth", "bluetooth"),
                    Settings("SeedSettingsNetwork", "network-status", "wifi"),
                    Settings("SeedSettingsUpdate", "windowsupdate", "refresh")),
                Group("DefaultShortcuts", "windows", "#A477DB",
                    Action("DefaultTaskView", ActionKind.SendShortcut, "Win+Tab", "grid-alt", "#7C8FE5"),
                    Action("SeedSwitchWindows", ActionKind.SendShortcut, "Alt+Tab", "window", "#7C8FE5"),
                    Action("DefaultShowDesktop", ActionKind.SendShortcut, "Win+D", "desktop", "#4E9DEB"),
                    Action("SeedOpenExplorerShortcut", ActionKind.SendShortcut, "Win+E", "folder-open", "#E5A32D"),
                    Action("DefaultSnapLeft", ActionKind.SendShortcut, "Win+Left", "left-arrow-alt", "#26A69A"),
                    Action("DefaultSnapRight", ActionKind.SendShortcut, "Win+Right", "right-arrow-alt", "#26A69A"),
                    Action("SeedMaximizeWindow", ActionKind.SendShortcut, "Win+Up", "expand-alt", "#26A69A"),
                    Action("SeedMinimizeWindow", ActionKind.SendShortcut, "Win+Down", "collapse-alt", "#26A69A"),
                    Action("DefaultNewDesktop", ActionKind.SendShortcut, "Ctrl+Win+D", "plus-circle", "#A477DB"),
                    Action("DefaultPreviousDesktop", ActionKind.SendShortcut, "Ctrl+Win+Left", "left-arrow-circle", "#A477DB"),
                    Action("DefaultNextDesktop", ActionKind.SendShortcut, "Ctrl+Win+Right", "right-arrow-circle", "#A477DB"),
                    Action("DefaultCloseDesktop", ActionKind.SendShortcut, "Ctrl+Win+F4", "window-close", "#D66E73"),
                    Action("DefaultScreenshot", ActionKind.SendShortcut, "Shift+Win+S", "screenshot", "#D974B4"),
                    Action("DefaultClipboardHistory", ActionKind.SendShortcut, "Win+V", "clipboard", "#DB9850"))
            ]
        };
    }

    private static AppConfig CreateFiles(Func<string, string> text)
    {
        var menu = new ConfigurationTreeBuilder(text);
        MenuNode Action(string name, ActionKind kind, string destination, string icon, string color) => menu.Action(name, kind, destination, icon, color);
        MenuNode Group(string name, string icon, string color, params MenuNode[] children) => menu.Group(name, icon, color, children);

        return new AppConfig
        {
            Name = text("SeedFilesName"),
            Items =
            [
                Group("DefaultFolders", "folder", "#E5A32D",
                    Action("Workflow_Desktop", ActionKind.OpenFolder, "{knownFolder:Desktop}", "desktop", "#4E9DEB"),
                    Action("Workflow_Documents", ActionKind.OpenFolder, "{knownFolder:Documents}", "file", "#5B8DEF"),
                    Action("Workflow_Downloads", ActionKind.OpenFolder, "{knownFolder:Downloads}", "download", "#26A69A"),
                    Action("Workflow_Pictures", ActionKind.OpenFolder, "{knownFolder:Pictures}", "image", "#D974B4"),
                    Action("Workflow_Music", ActionKind.OpenFolder, "{knownFolder:Music}", "music", "#A477DB"),
                    Action("Workflow_Videos", ActionKind.OpenFolder, "{knownFolder:Videos}", "video", "#E57568"),
                    Action("Workflow_Profile", ActionKind.OpenFolder, "{knownFolder:Profile}", "user-circle", "#D4993D")),
                Group("SeedCopyDestinations", "copy", "#26A69A",
                    Action("SeedCopyDesktop", ActionKind.CopySelection, "{knownFolder:Desktop}", "desktop", "#4E9DEB"),
                    Action("SeedCopyDocuments", ActionKind.CopySelection, "{knownFolder:Documents}", "file", "#5B8DEF"),
                    Action("SeedCopyDownloads", ActionKind.CopySelection, "{knownFolder:Downloads}", "download", "#26A69A"),
                    Action("SeedCopyPictures", ActionKind.CopySelection, "{knownFolder:Pictures}", "image", "#D974B4"),
                    Action("SeedCopyMusic", ActionKind.CopySelection, "{knownFolder:Music}", "music", "#A477DB"),
                    Action("SeedCopyVideos", ActionKind.CopySelection, "{knownFolder:Videos}", "video", "#E57568"),
                    Action("SeedCopyProfile", ActionKind.CopySelection, "{knownFolder:Profile}", "user-circle", "#D4993D"))
            ]
        };
    }
}

