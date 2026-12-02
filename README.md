<div align="center">

# m3nuxa

A customizable menu for Windows 11 that opens apps, folders, and websites, inserts text snippets, and runs sequences of actions.

**[Download for Windows](https://github.com/web2bear/m3nuxa/releases)** · [Quick start](#quick-start) · [User guide](docs/USER_GUIDE.md) · [Русский](docs/README-RU.md)

Windows 11 · Portable · English & Russian · Native Windows interface

</div>

Screenshots are from the current development build.

## Quick menu and launcher panel

Press **Ctrl+Alt+Space** to open the menu at the pointer. Organize actions in nested groups with icons and separators. Assign a hotkey to run an action directly or open a group's submenu. Right-click a group or action in the open menu to select it in the editor.

![Quick menu with folders, Windows programs, and shortcuts](docs/screenshots/showcase/quick-menu.png)

Assign a separate shortcut in the configuration settings to open the launcher panel. It shows the same tree in a grid, either at the center of the pointer's monitor or near the pointer. Open a group to see its actions and use the breadcrumb to move back up.

<img src="docs/screenshots/showcase/launcher-panel.png" alt="Launcher panel showing the Shortcuts group" width="460">

## Actions

- Open files, folders, and websites. Launch programs and BAT, CMD, or PowerShell scripts with arguments and a working directory.
- Insert text snippets or send key combinations to the window you were using.
- Copy or move selected Explorer files and folders to a preset destination, with progress, cancellation, and handling for duplicate names.
- Combine steps in a sequence with delays, clipboard operations, and optional waits for programs to finish. Use the current Explorer folder, selected paths, or environment variables in step parameters.

## Visual editor

Left-click the tray icon to open the editor. Add groups, actions, text snippets, and separators from the tree's context menu. Drag items to reorder them and use Undo or Redo while editing.

Drop files, folders, shortcuts, or web links into the tree to create actions. Use folder import to preview the contents and choose whether nested folders become groups or folder-opening actions.

Choose a Windows icon, an image, or a Boxicons icon with a custom color. In the development build, the editor also looks for a favicon when you drop a web link and can find an icon from a step's URL or executable path.

Use the main selector to switch the active menu. Open **Configuration 2** to edit another configuration alongside it and drag actions or entire groups in either direction. To keep a move, save both configurations. The app backs up an existing configuration before replacing its file.

![Editor with the Default and File workflows configurations open side by side](docs/screenshots/showcase/editor.png)

## Tray menu

Right-click the tray icon to open the service menu: open the editor or application log, reload the configuration, enable startup with Windows, or manage the MCP server. Customize shortcuts and appearance in configuration settings. Choose the language for both applications from the tray menu; reopen the editor to update its language.

![Tray menu with configuration, log, MCP, startup, and language options](docs/screenshots/showcase/tray-menu.png)

## Edit a configuration through MCP

m3nuxa includes a local **MCP server**, enabled from the tray menu. A compatible assistant can read your menu, prepare a separate draft, create or rearrange items, validate the result, and apply changes with a backup. The HTTP endpoint listens on the local machine only.

Describe the workflow you want — for example, “Create a group for my project with its folder, editor, documentation, and a meeting-notes snippet.” Your assistant can turn that request into editable menu items.

[Connect an assistant through MCP →](docs/MCP.md)

## Quick start

1. Download the portable archive for your Windows 11 architecture (x64, x86, or ARM64) and extract it into a writable folder. [Download a portable build](https://github.com/web2bear/m3nuxa/releases)
2. Run **m3nuxa.App.exe**. Keep the editor and the other supplied files alongside it.
3. Press **Ctrl+Alt+Space** to open the menu. Left-click the tray icon to open the editor, or right-click it for the service menu.
4. Add or change actions in the editor and save the configuration.

On first launch with an empty configuration directory, the app creates a compact starter menu. It also imports **Windows (expanded)** and **File workflows** as separate profiles, including in directories with existing menus. Each template imports once per directory. If its name is already in use, the imported profile gets a numeric suffix. Find the profiles in the editor's configuration list.

Menu configurations are stored in `configs` next to `m3nuxa.App.exe` by default. Stable application-wide settings, including the selected profile, are stored in `m3nuxa.App.config` beside the executable, so changing menu profiles does not change the language, MCP state, or launcher panel geometry. To use another directory for menu configurations, start the application with `--config-dir "C:\path\to\configs"` or set the `M3NUXA_CONFIG_DIR` environment variable. The command-line option takes precedence.

The self-contained portable build does not require a separate .NET installation. Keep the whole folder when moving it: application settings sit beside the executable, and menu configurations are stored in the configuration directory. Paths to external apps and folders must still be valid on the destination computer.

## Details & documentation

**Requirements:** Windows 11. The interface is available in English and Russian. The default portable build targets x64; source publishing also supports x86 and ARM64.

**Current scope:** predefined text insertion is supported. Reading selected text from other applications is not implemented; templates that depend on `selectedText` are not available. Explorer selection and returning focus to another application depend on the Windows environment.

**Build from source:** install the .NET 10 SDK and the Windows/WinUI build prerequisites, then run `./publish-local.ps1` from the repository root. It publishes both components to `dist/m3nuxa`, stops running App and Editor processes, and starts the tray app. Save editor changes first. A shortcut to `dist/m3nuxa/m3nuxa.App.exe` keeps working when the script is rerun, provided the repository and output folder stay in place. See the development guide for architecture options, checks, and diagnostics.

- [User guide: editing, hotkeys, and settings](docs/USER_GUIDE.md)
- [MCP setup and supported tools](docs/MCP.md)
- [Development, debugging, and checks](docs/DEVELOPMENT.md)
- [Included icons and attribution](docs/ICON_PACKS.md)
- [Полное описание и установка на русском](docs/README-RU.md)
- [Current scenarios and non-functional requirements](docs/REQUIREMENTS.md)
- [Domain terminology](docs/CONTEXT.md) · [Product decision history](docs/PRODUCT_DISCOVERY.md)

The requirements document describes the current product contract. Product discovery and research documents preserve historical context and are not current implementation status reports.

