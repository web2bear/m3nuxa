using m3nuxa.App;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Windows.Graphics;

namespace m3nuxa.Editor.Views;

public sealed partial class MainPage
{
    internal async Task CheckPropertyPanelLayoutAsync()
    {
        var group = new MenuNode { Name = "Group", Kind = MenuNodeKind.Group };
        var action = new MenuNode { Name = "Image", Kind = MenuNodeKind.Action, IconPath = @"C:\Pictures\" + new string('x', 130) + ".jpg", Steps = [new MenuAction { Kind = ActionKind.OpenItem, Path = @"C:\Pictures\" + new string('x', 130) + ".jpg" }] };
        config = new AppConfig { Items = [group, action] };
        var originalSize = App.MainWindow.AppWindow.Size;
        try
        {
            foreach (var width in new[] { 900, 1160, 1600 })
            {
                App.MainWindow.AppWindow.Resize(new SizeInt32(width, 780));
                double? left = null;
                foreach (var node in new[] { group, action })
                {
                    RefreshTree(node.Id);
                    await Task.Delay(200);
                    DetailsPanel.UpdateLayout();
                    var shortcut = PropertiesPanel.Children.OfType<ShortcutEditor>().Single();
                    var sections = PropertiesPanel.Children.OfType<Border>().ToArray();
                    if (PropertiesPanel.Children[0] != shortcut || sections.Length != (node == action ? 2 : 0))
                        throw new Exception($"Incorrect order or number of property sections for {node.Name}.");
                    if (ItemNameButton.Visibility != Microsoft.UI.Xaml.Visibility.Visible || ItemNameLabel.Text != node.Name)
                        throw new Exception($"Missing title for {node.Name}.");
                    foreach (var section in PropertiesPanel.Children.OfType<Border>().Where(section => section.Visibility == Microsoft.UI.Xaml.Visibility.Visible))
                    {
                        var rect = section.TransformToVisual(DetailsPanel).TransformBounds(new Rect(0, 0, section.ActualWidth, section.ActualHeight));
                        if (rect.Left < 0 || rect.Right > DetailsPanel.ActualWidth + 1)
                            throw new Exception($"Properties panel is outside viewport: node={node.Name}, width={width}, left={rect.Left:F1}, right={rect.Right:F1}, viewport={DetailsPanel.ActualWidth:F1}");
                        if (left.HasValue && Math.Abs(left.Value - rect.Left) > 1)
                            throw new Exception($"Properties panel shifted between nodes: width={width}, before={left:F1}, after={rect.Left:F1}");
                        if (DetailsPanel.ActualWidth - rect.Right > 35)
                            throw new Exception($"Properties panel does not stretch: node={node.Name}, width={width}, right gap={DetailsPanel.ActualWidth - rect.Right:F1}");
                        left = rect.Left;
                    }
                }
            }
        }
        finally { App.MainWindow.AppWindow.Resize(originalSize); }
    }
}
