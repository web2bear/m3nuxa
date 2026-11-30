namespace m3nuxa.App.Configuration;

internal sealed class ConfigurationTreeBuilder(Func<string, string> text)
{
    internal MenuNode Action(string name, ActionKind kind, string value, string icon, string color, string arguments = "") => new()
    {
        Name = text(name), Kind = MenuNodeKind.Action,
        IconPath = Path.Combine("icon-packs", "Boxicons", "bx-" + icon + ".png"), IconColor = color,
        Steps = [kind == ActionKind.SendShortcut
            ? new MenuAction { Kind = kind, Shortcut = value }
            : new MenuAction { Kind = kind, Path = value, Arguments = arguments }]
    };

    internal MenuNode Group(string name, string icon, string color, params MenuNode[] children) => new()
    {
        Name = text(name), Kind = MenuNodeKind.Group,
        IconPath = Path.Combine("icon-packs", "Boxicons", "bx-" + icon + ".png"), IconColor = color, Children = [.. children]
    };
}

