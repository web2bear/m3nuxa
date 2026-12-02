using System.Runtime.InteropServices;
using m3nuxa.App;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace m3nuxa.Editor.Views;

public sealed partial class MainPage
{
    internal async Task CheckShortcutRecordingAsync()
    {
        var group = new MenuNode { Name = "Терминал", Kind = MenuNodeKind.Group, Hotkey = "Ctrl+Alt+Space" };
        var send = new MenuNode { Name = "Вставить", Kind = MenuNodeKind.Action, Action = new MenuAction { Kind = ActionKind.SendShortcut, Shortcut = "Ctrl+V" } };
        config = new AppConfig { Items = [group, send, new MenuNode { Name = "Конфликт", Kind = MenuNodeKind.Group, Hotkey = "Control+Shift+K" }] };
        draftState.SetBaseline();
        RefreshTree(group.Id); UpdateApplyState();
        for (var attempt = 0; attempt < 100 && GetForegroundWindow() != WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow); attempt++) await Task.Delay(50);
        App.MainWindow.Activate();
        FocusCheckWindow();
        await Task.Delay(100);

        var mainShortcut = PropertyElements().OfType<ShortcutEditor>().First();
        await mainShortcut.StartAsync();
        Assert(Descendants(mainShortcut).OfType<TextBlock>().Any(text => text.Text == L.Get("Editor_PressANewShortcut_379ccc")), "recording did not start: " + string.Join(" | ", Descendants(mainShortcut).OfType<TextBlock>().Select(text => text.Text)));
        Send((0x11, false), (0x12, false), (0x78, false));
        await Task.Delay(80);
        Assert(config.Items[0].Hotkey == "Ctrl+Alt+Space" && !dirty, "key-down changed the draft");
        Send((0x78, true)); await Task.Delay(50);
        Assert(!dirty, "committed before modifiers released");
        Send((0x12, true), (0x11, true));
        for (var attempt = 0; attempt < 40 && !dirty; attempt++) await Task.Delay(50);
        Assert(config.Items[0].Hotkey == "Ctrl+Alt+F9" && dirty, "recorded combination was not committed: " + config.Items[0].Hotkey + " | " + string.Join(" | ", Descendants(mainShortcut).OfType<TextBlock>().Select(text => text.Text)));
        UndoClicked(this, null!);
        Assert(config.Items[0].Hotkey == "Ctrl+Alt+Space" && !dirty, "one undo must restore the whole combination: " + config.Items[0].Hotkey + " dirty=" + dirty + " history=" + draftState.UndoCount);
        RedoClicked(this, null!);
        MenuTree.SelectedNode = FindTreeNode(MenuTree.RootNodes, group.Id); await Task.Delay(80);
        mainShortcut = PropertyElements().OfType<ShortcutEditor>().First();
        Assert(config.Items[0].Hotkey == "Ctrl+Alt+F9", "redo lost the combination");

        var before = Snapshot(); var undoCount = draftState.UndoCount;
        await mainShortcut.StartAsync();
        Send((0x1b, false), (0x1b, true)); await Task.Delay(150);
        Assert(Snapshot() == before && draftState.UndoCount == undoCount, "Esc changed the draft/history");

        await mainShortcut.StartAsync();
        Send((0x11, false), (0x10, false), (0x4b, false), (0x4b, true), (0x10, true), (0x11, true));
        await Task.Delay(180);
        Assert(Snapshot() == before && Descendants(mainShortcut).OfType<TextBlock>().Any(text => text.Text.Contains("Конфликт")), "duplicate did not preserve old value or explain conflict");

        MenuTree.SelectedNode = FindTreeNode(MenuTree.RootNodes, group.Id); await Task.Delay(80);
        mainShortcut = PropertyElements().OfType<ShortcutEditor>().First();
        await mainShortcut.StartAsync();
        ItemNameButton.Focus(FocusState.Programmatic);
        await Task.Delay(180);
        Assert(Snapshot() == before && Descendants(mainShortcut).OfType<Button>().Single(button => button.Content as string == L.Get("Editor_Cancel_0ec753")).Visibility == Visibility.Collapsed,
            "moving focus out did not cancel recording");

        MenuTree.SelectedNode = FindTreeNode(MenuTree.RootNodes, send.Id); await Task.Delay(80);
        var sent = PropertyElements().OfType<ShortcutEditor>().Last();
        await sent.StartAsync();
        Send((0x11, false), (0x10, false), (0x4b, false), (0x4b, true), (0x10, true), (0x11, true));
        await Task.Delay(180);
        Assert(config.Items[1].Action?.Shortcut == "Ctrl+Shift+K", "sent shortcut incorrectly shares global duplicate restrictions");

        var item = PropertyElements().OfType<ShortcutEditor>().First();
        await item.StartAsync();
        MenuTree.SelectedNode = FindTreeNode(MenuTree.RootNodes, group.Id); await Task.Delay(180);
        Assert(config.Items[1].Hotkey == "", "changing selection committed a recording");

        MenuTree.SelectedNode = FindTreeNode(MenuTree.RootNodes, group.Id); await Task.Delay(80);
        mainShortcut = PropertyElements().OfType<ShortcutEditor>().First();
        var clear = Descendants(mainShortcut).OfType<Button>().Single(button => button.Content as string == L.Get("Editor_Clear_9c7449"));
        ((IInvokeProvider)new ButtonAutomationPeer(clear).GetPattern(PatternInterface.Invoke)).Invoke();
        await Task.Delay(50);
        Assert(config.Items[0].Hotkey == "", "clear failed");
        UndoClicked(this, null!);
        Assert(config.Items[0].Hotkey == "Ctrl+Alt+F9", "clear is not undoable");
        MenuTree.SelectedNode = FindTreeNode(MenuTree.RootNodes, group.Id); await Task.Delay(80);
        mainShortcut = PropertyElements().OfType<ShortcutEditor>().First();

        ShowHotkeyAvailability(new EditorResponse(true, null, System.Text.Json.Nodes.JsonNode.Parse("{\"unavailableHotkeys\":[\"Control+Alt+F9\"]}")!));
        Assert(Descendants(mainShortcut).OfType<TextBlock>().Any(text => text.Text == L.Get("Editor_TheShortcutIsUnavailableAnother_920562")), "registration failure missing next to field");
        ShowHotkeyAvailability(new EditorResponse(true, null, System.Text.Json.Nodes.JsonNode.Parse("{\"unavailableHotkeys\":[]}")!));
        Assert(!Descendants(mainShortcut).OfType<TextBlock>().Any(text => text.Text == L.Get("Editor_TheShortcutIsUnavailableAnother_920562")), "stale registration failure retained");

        Assert(FindHotkeyConflict("Ctrl+Shift+K", null, true)?.Contains("Конфликт") == true, "modifier aliases not normalized");

        foreach (var id in new[] { group.Id, send.Id })
        {
            RefreshTree(id);
            await Task.Delay(80);
            var originalName = ItemNameLabel.Text;
            var originalUndoCount = draftState.UndoCount;
            async Task Rename(string name, ushort key)
            {
                ((IInvokeProvider)new ButtonAutomationPeer(ItemNameButton).GetPattern(PatternInterface.Invoke)).Invoke();
                await Task.Delay(80);
                Assert(ItemNameInput.Visibility == Visibility.Visible, "inline rename did not open");
                ItemNameInput.Text = name;
                Send((key, false), (key, true));
                await Task.Delay(80);
                Assert(ItemNameInput.Visibility == Visibility.Collapsed, "inline rename did not close");
            }
            await Rename("Discarded", 0x1b);
            await Rename("  ", 0x0d);
            Assert(selected?.Name == originalName && draftState.UndoCount == originalUndoCount, "cancel or blank rename changed the draft");
            await Rename("Renamed item", 0x0d);
            Assert(selected?.Name == "Renamed item" && ItemNameLabel.Text == "Renamed item" &&
                MenuTree.SelectedNode?.Content is NodeDisplay display &&
                Descendants(display).OfType<TextBlock>().Any(label => label.Text == "Renamed item"),
                "rename did not update the model, header and tree row");
            UndoClicked(this, null!);
            Assert(ItemNameLabel.Text == originalName, "one undo did not restore the name");
            RedoClicked(this, null!);
            Assert(ItemNameLabel.Text == "Renamed item", "redo lost the name");
        }
        void Assert(bool condition, string message) { if (!condition) throw new Exception("Shortcut UX: " + message); }
    }

    private static bool CanRegister(uint modifiers, uint key)
    {
        if (!RegisterHotKey(0, 25100, modifiers, key)) return false;
        UnregisterHotKey(0, 25100); return true;
    }
    private static void FocusCheckWindow()
    {
        var foregroundThread = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        var currentThread = GetCurrentThreadId();
        if (foregroundThread != currentThread) AttachThreadInput(currentThread, foregroundThread, true);
        try { SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow)); }
        finally { if (foregroundThread != currentThread) AttachThreadInput(currentThread, foregroundThread, false); }
    }
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint from, uint to, bool attach);
    private static void Send(params (ushort key, bool up)[] keys)
    {
        if (GetForegroundWindow() != WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow)) throw new Exception("Test input requires the check window in foreground.");
        var inputs = keys.Select(key => new KeyboardInput { Type = 1, Key = key.key, Flags = key.up ? 2u : 0u }).ToArray();
        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<KeyboardInput>()) != inputs.Length)
            throw new Exception("Cannot inject shortcut test input.");
    }
    [StructLayout(LayoutKind.Explicit, Size = 40)] private struct KeyboardInput
    { [FieldOffset(0)] public uint Type; [FieldOffset(8)] public ushort Key; [FieldOffset(12)] public uint Flags; }
    [DllImport("user32.dll")] private static extern uint SendInput(uint count, KeyboardInput[] inputs, int size);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(nint window, int id);
}
