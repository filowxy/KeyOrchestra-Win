using System.Drawing;
using System.Windows;
using WinForms = System.Windows.Forms;
using KeyOrchestra.App.Models;
using KeyOrchestra.App.Services;

namespace KeyOrchestra.App;

public partial class App : System.Windows.Application
{
    private WinForms.NotifyIcon? _notifyIcon;
    private MainWindow? _mainWindow;
    private SidebarWindow? _sidebarWindow;
    private SettingsManager? _settingsManager;
    private ModeManager? _modeManager;
    private GlobalKeyboardHook? _keyboardHook;
    private ProgramLauncher? _launcher;
    private AppSettings _settings = null!;
    private Mutex? _singleInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Ensure only one instance runs so settings are not corrupted.
        _singleInstanceMutex = new Mutex(true, "KeyOrchestra_SingleInstance", out var createdNew);
        if (!createdNew)
        {
            WinForms.MessageBox.Show(
                I18n.AlreadyRunning,
                I18n.DialogTitle, WinForms.MessageBoxButtons.OK, WinForms.MessageBoxIcon.Information);
            Shutdown();
            return;
        }

        // Log unhandled exceptions to help diagnose crashes without a debugger attached.
        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            LogException(args.ExceptionObject as Exception, "AppDomain.UnhandledException");
        };
        DispatcherUnhandledException += (s, args) =>
        {
            LogException(args.Exception, "DispatcherUnhandledException");
            args.Handled = true;
        };
        TaskScheduler.UnobservedTaskException += (s, args) =>
        {
            LogException(args.Exception, "TaskScheduler.UnobservedTaskException");
            args.SetObserved();
        };

        // Initialize services
        _settingsManager = new SettingsManager();
        _settings = _settingsManager.Load();

        // Apply saved language preference.
        I18n.Language = string.Equals(_settings.Language, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "zh";

        _modeManager = new ModeManager(_settingsManager);
        _modeManager.LoadFromSettings(_settings);
        // Persist changes immediately so data is not lost if the process is killed.
        _modeManager.BindingsChanged += SaveSettings;
        _modeManager.Modes.CollectionChanged += (_, _) => SaveSettings();

        _launcher = new ProgramLauncher();

        _keyboardHook = new GlobalKeyboardHook
        {
            Priority = _settings.HookPriority
        };

        // Create sidebar first so it stays in background when main window is closed
        _sidebarWindow = new SidebarWindow(_modeManager, _launcher, _settings, _keyboardHook);

        // Create main window
        _mainWindow = new MainWindow(_modeManager, _launcher, _settingsManager,
            _keyboardHook, _settings);
        _mainWindow.MainWindowClosedToBackground = OnMainWindowClosedToBackground;

        _sidebarWindow.SetMainWindow(_mainWindow);

        // Set up system tray
        SetupTrayIcon();

        // Show main window first, then sidebar so it does not steal focus
        _mainWindow.Show();
        _mainWindow.Activate();
        _sidebarWindow.Show();

        // Update keyboard hook with current mode
        _keyboardHook.CurrentMode = _modeManager.CurrentMode;
    }

    private void OnMainWindowClosedToBackground()
    {
        // Auto-collapse sidebar when main window is hidden (configurable)
        _sidebarWindow?.AutoCollapse();
    }

    private void SaveSettings()
    {
        try
        {
            _modeManager?.SaveToSettings(_settings);
            _settingsManager?.Save(_settings);
        }
        catch (Exception ex)
        {
            LogException(ex, "SaveSettings");
        }
    }

    private void SetupTrayIcon()
    {
        _notifyIcon = new WinForms.NotifyIcon
        {
            Text = "KeyOrchestra - Keyboard Maestro",
            Icon = CreateTrayIcon(),
            Visible = true
        };

        _notifyIcon.DoubleClick += (s, e) =>
        {
            _sidebarWindow?.OpenFromTray();
            _mainWindow?.ShowFromTray();
        };

        var contextMenu = new WinForms.ContextMenuStrip();

        var showSidebarItem = new WinForms.ToolStripMenuItem(I18n.ShowSidebar);
        showSidebarItem.Click += (s, e) => _sidebarWindow?.OpenFromTray();
        contextMenu.Items.Add(showSidebarItem);

        var showMainItem = new WinForms.ToolStripMenuItem(I18n.OpenConfig);
        showMainItem.Click += (s, e) => _mainWindow?.ShowFromTray();
        contextMenu.Items.Add(showMainItem);

        contextMenu.Items.Add(new WinForms.ToolStripSeparator());

        var helpItem = new WinForms.ToolStripMenuItem(I18n.Help);
        helpItem.Click += (s, e) =>
        {
            WinForms.MessageBox.Show(
                I18n.HelpText,
                I18n.HelpTitle, WinForms.MessageBoxButtons.OK,
                WinForms.MessageBoxIcon.Information);
        };
        contextMenu.Items.Add(helpItem);

        var exitItem = new WinForms.ToolStripMenuItem(I18n.Exit);
        exitItem.Click += (s, e) => _mainWindow?.ExitApplication();
        contextMenu.Items.Add(exitItem);

        _notifyIcon.ContextMenuStrip = contextMenu;
    }

    private static Icon CreateTrayIcon()
    {
        // Create a simple 16x16 icon programmatically
        var bitmap = new Bitmap(16, 16);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.FromArgb(0x00, 0x78, 0xD4)); // Windows accent blue
        using var font = new Font("Consolas", 8, System.Drawing.FontStyle.Bold);
        using var brush = new SolidBrush(Color.White);
        g.DrawString("K", font, brush, 2, 0);
        return Icon.FromHandle(bitmap.GetHicon());
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _sidebarWindow?.SaveState();
        SaveSettings();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        _notifyIcon?.Dispose();
        _keyboardHook?.Dispose();
        base.OnExit(e);
    }

    private static void LogException(Exception? ex, string source)
    {
        try
        {
            var logDir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "KeyOrchestra", "Logs");
            System.IO.Directory.CreateDirectory(logDir);
            var logPath = System.IO.Path.Combine(logDir, $"crash_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
            System.IO.File.WriteAllText(logPath,
                $"[{DateTime.Now:O}] {source}\n{ex?.ToString() ?? "No exception object"}\n");
        }
        catch
        {
            // If logging itself fails, there is nothing more we can do.
        }
    }
}
