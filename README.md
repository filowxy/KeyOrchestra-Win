# KeyOrchestra for Windows

A Windows desktop efficiency tool that lets the same physical shortcuts trigger different actions depending on your current **mode** (developer, designer, writer, etc.).

## Concept

Most shortcut tools remap keys at the application level. KeyOrchestra remaps keys at the **workflow level**. Switch your mode, and the same key combination now does what that mode needs.

## Features

- **Mode-based shortcuts** – create modes for different workflows and bind the same keys to different actions in each.
- **Global hotkeys** – shortcuts work from anywhere in Windows.
- **Visual feedback** – optional fullscreen overlay shows the triggered keys and action name.
- **Dockable sidebar** – quick mode switcher that stays on screen even when the main window is hidden.
- **Bilingual UI** – switch between Chinese and English in Settings.
- **Single-file deployment** – `dotnet publish` produces one self-contained `.exe`.

## Build

Requirements: .NET 8 SDK, Windows

```powershell
cd KeyOrchestraApp/KeyOrchestra.App
dotnet build
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ../../publish
```

Run the resulting `KeyOrchestra.exe`.

## Usage

1. Launch `KeyOrchestra.exe`.
2. Create a mode from the left panel (e.g., "Developer").
3. Add bindings: choose a key combination, action name, and target program or URL.
4. Press the key combination globally to trigger the action.
5. Use the right sidebar or global shortcuts to switch modes.

Settings are saved to `%APPDATA%\KeyOrchestra\settings.json`.

## Project Structure

```
KeyOrchestraApp/
└── KeyOrchestra.App/
    ├── Models/         # AppMode, AppSettings, KeyBinding, HookPriority
    ├── Services/       # GlobalKeyboardHook, ModeManager, ProgramLauncher, SettingsManager
    ├── App.xaml        # Shared resources
    ├── App.xaml.cs     # Application lifecycle, tray icon
    ├── MainWindow.*    # Main configuration window, binding editor, settings dialog
    ├── SidebarWindow.* # Right-side docked sidebar
    ├── ShortcutOverlayWindow.xaml.cs  # Trigger animation overlay
    ├── ToastManager.cs # Toast notification queue
    └── I18n.cs         # Chinese/English localization
```

## License

Apache-2.0. See [LICENSE](LICENSE).
