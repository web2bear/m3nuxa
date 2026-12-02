namespace m3nuxa.Editor;

public partial class App : Application
{
    public static Window MainWindow { get; private set; } = null!;

    public App() => InitializeComponent();

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        var resultPath = Environment.GetEnvironmentVariable("m3nuxa_CHECK_RESULT")
            ?? Path.Combine(AppContext.BaseDirectory, "result.txt");
        try
        {
            MainWindow = new Window { Title = "m3nuxa — проверка дерева" };
            if (MainWindow.AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter) presenter.IsAlwaysOnTop = true;
            MainWindow.AppWindow.Resize(new Windows.Graphics.SizeInt32(1160, 780));
            var displays = Microsoft.UI.Windowing.DisplayArea.FindAll();
            Microsoft.UI.Windowing.DisplayArea? additionalDisplay = null;
            for (var index = 0; index < displays.Count; index++)
            {
                var display = displays[index];
                if (display.IsPrimary) continue;
                additionalDisplay = display;
                MainWindow.AppWindow.Move(new Windows.Graphics.PointInt32(display.WorkArea.X + 40, display.WorkArea.Y + 40));
                break;
            }
            var page = new Views.MainPage();
            page.DisableConfigurationLoadForChecks();
            MainWindow.Content = page;
            page.AttachTitleBar(MainWindow);
            MainWindow.Activate();
            await Task.Delay(100);
            if (Environment.GetEnvironmentVariable("m3nuxa_DROP_URL_CHECK") is { } droppedUrl)
            {
                await page.CheckDroppedUrlAsync(droppedUrl);
                await File.WriteAllTextAsync(resultPath, "PASS: dropped link, text URL and .url shortcut use host names, preserve URLs, assign a local favicon and undo together.");
                Environment.Exit(0);
            }
            if (Environment.GetEnvironmentVariable("m3nuxa_TREE_DROP_CHECK") is not null)
            {
                await page.CheckExternalTreeDropsAsync();
                await File.WriteAllTextAsync(resultPath, "PASS: external insertion positions and tree expansion state.");
                Environment.Exit(0);
            }
            if (additionalDisplay is not null)
            {
                var work = additionalDisplay.WorkArea;
                var position = MainWindow.AppWindow.Position;
                var size = MainWindow.AppWindow.Size;
                if (position.X < work.X || position.Y < work.Y || position.X + size.Width > work.X + work.Width || position.Y + size.Height > work.Y + work.Height)
                    throw new Exception($"Check window is outside the additional screen work area: {position.X},{position.Y}, {size.Width}x{size.Height}.");
            }
            page.CheckContextAdd();
            page.CheckLocalization();
            page.CheckConfigurationTitle();
            page.CheckAppearanceSettings();
            page.CheckNewDraftRequiresConfirmation();
            if (Environment.GetEnvironmentVariable("m3nuxa_DROP_CHECK") is { } snapshotPath)
            {
                if (Environment.GetEnvironmentVariable("m3nuxa_SOURCE_DROP_CHECK") is not null) page.SetupSourcePaneChecks();
                else page.SetupDropChecks();
                var log = Environment.GetEnvironmentVariable("m3nuxa_OLE_PROBE") ?? "";
                IDisposable hook = new EditorOleDropTarget(MainWindow, page.AddDroppedPaths, page.AddProbeText, log, page.InternalDragActive, page.CompleteInternalDrop, page.UpdateExternalDropIndicator, page.ClearExternalDropIndicator, page.InternalDropOperation);
                using (hook)
                while (true)
                {
                    try { await File.WriteAllTextAsync(snapshotPath, page.DropCheckSnapshot()); }
                    catch (IOException ex) when ((ex.HResult & 0xffff) == 32) { }
                    await Task.Delay(200);
                }
            }
            var pickerRoot = Path.Combine(Path.GetTempPath(), "m3nuxa-picker-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pickerRoot);
            try
            {
                var picker = new IconFilePicker(pickerRoot);
                var bundled = Path.Combine(pickerRoot, "icon-packs", "Fluent");
                if (picker.StartFolder != bundled) throw new Exception("First icon selection must start in the bundled folder.");
                var alternate = Path.Combine(pickerRoot, "other-icons"); Directory.CreateDirectory(alternate);
                picker.RememberSelection(Path.Combine(alternate, "test.png"));
                if (new IconFilePicker(pickerRoot).StartFolder != alternate) throw new Exception("Last icon folder was not restored by a new picker.");
                Directory.Delete(alternate);
                if (picker.StartFolder != bundled) throw new Exception("Deleted last folder must fall back to the bundle.");
            }
            finally { Directory.Delete(pickerRoot, true); }
            await page.CheckPropertyPanelLayoutAsync();
            await page.CheckSourcePaneAsync();
            await page.CheckContextVariablesAsync();
            await page.CheckIconSelectionAsync();
            await page.CheckWorkflowStepsAsync();
            await page.CheckTreeIconConsistencyAsync();
            await page.CheckExplorerIconsAsync();
            page.CheckDropAtRelease(showPreview: false);
            page.CheckDropAtRelease(showPreview: true);
            page.CheckDropAtRelease(showPreview: true, simulateNativeReorder: true);
            await page.CheckTreeReorderAsync();
            page.CheckApplyAvailability();
            await page.CheckShortcutRecordingAsync();
            await File.WriteAllTextAsync(resultPath, "PASS: icon dialog preview, color-only confirmation, cancellation, Explorer, file errors and Undo; context variables and button order, icons, tree reorder, apply availability; real shortcut recording, release-to-commit, Undo/Redo, Esc, duplicate conflict, sent shortcut, selection cancellation, clear.");
            Environment.Exit(0);
        }
        catch (Exception ex)
        {
            await File.WriteAllTextAsync(resultPath, "FAIL: " + ex);
            Environment.Exit(1);
        }
    }
}
