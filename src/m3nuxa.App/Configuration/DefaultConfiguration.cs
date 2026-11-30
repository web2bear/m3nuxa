namespace m3nuxa.App.Configuration;

internal static class DefaultConfiguration
{
    internal static AppConfig Create(Func<string, string> text)
    {
        var menu = new ConfigurationTreeBuilder(text);

        return new AppConfig { Items =
        [
            menu.Group("DefaultFolders", "folder", "#E5A32D",
                menu.Action("Workflow_Desktop", ActionKind.OpenFolder, "{knownFolder:Desktop}", "desktop", "#4E9DEB"),
                menu.Action("Workflow_Documents", ActionKind.OpenFolder, "{knownFolder:Documents}", "file", "#5B8DEF"),
                menu.Action("Workflow_Downloads", ActionKind.OpenFolder, "{knownFolder:Downloads}", "download", "#26A69A"),
                menu.Action("Workflow_Pictures", ActionKind.OpenFolder, "{knownFolder:Pictures}", "image", "#D974B4")),
            menu.Group("DefaultPrograms", "grid-alt", "#4E9DEB",
                menu.Action("DefaultExplorer", ActionKind.RunProgram, "{env:SystemRoot}\\explorer.exe", "folder-open", "#E5A32D"),
                menu.Action("DefaultNotepad", ActionKind.RunProgram, "{env:SystemRoot}\\System32\\notepad.exe", "notepad", "#5B8DEF"),
                menu.Action("DefaultTaskManager", ActionKind.RunProgram, "{env:SystemRoot}\\System32\\taskmgr.exe", "task", "#26A69A")),
            menu.Group("DefaultShortcuts", "windows", "#A477DB",
                menu.Action("DefaultTaskView", ActionKind.SendShortcut, "Win+Tab", "grid-alt", "#7C8FE5"),
                menu.Action("DefaultShowDesktop", ActionKind.SendShortcut, "Win+D", "desktop", "#4E9DEB"),
                menu.Action("DefaultSnapLeft", ActionKind.SendShortcut, "Win+Left", "left-arrow-alt", "#26A69A"),
                menu.Action("DefaultSnapRight", ActionKind.SendShortcut, "Win+Right", "right-arrow-alt", "#26A69A"),
                menu.Action("DefaultScreenshot", ActionKind.SendShortcut, "Shift+Win+S", "screenshot", "#D974B4"),
                menu.Action("DefaultClipboardHistory", ActionKind.SendShortcut, "Win+V", "clipboard", "#DB9850"))
        ] };
    }
}

