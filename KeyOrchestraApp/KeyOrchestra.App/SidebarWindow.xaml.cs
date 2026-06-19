using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using KeyOrchestra.App.Models;
using KeyOrchestra.App.Services;
using BindingModel = KeyOrchestra.App.Models.KeyBinding;
using WpfButton = System.Windows.Controls.Button;

namespace KeyOrchestra.App;

/// <summary>
/// Right-side docked sidebar window.
/// Stays alive after the main window is closed and provides quick access to modes/bindings.
/// </summary>
public partial class SidebarWindow : Window
{
    private const double ExpandedWidth = 280.0;
    private const double TabWidth = 22.0;
    private const double AnimationDurationMs = 250.0;

    private readonly ModeManager _modeManager;
    private readonly ProgramLauncher _launcher;
    private readonly AppSettings _settings;
    private readonly GlobalKeyboardHook _keyboardHook;

    private MainWindow? _mainWindow;
    private bool _isExpanded = false;
    private int _animationGeneration = 0;

    public SidebarWindow(ModeManager modeManager, ProgramLauncher launcher,
        AppSettings settings, GlobalKeyboardHook keyboardHook)
    {
        InitializeComponent();
        _modeManager = modeManager;
        _launcher = launcher;
        _settings = settings;
        _keyboardHook = keyboardHook;

        _modeManager.BindingsChanged += OnBindingsChanged;
        _modeManager.ModeSwitched += OnModeSwitched;

        ModeComboBox.DisplayMemberPath = "Name";
        ModeComboBox.ItemsSource = _modeManager.Modes;
    }

    public void SetMainWindow(MainWindow mainWindow)
    {
        _mainWindow = mainWindow;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _isExpanded = _settings.SidebarExpanded;
        Width = _isExpanded ? ExpandedWidth : TabWidth;
        PositionToRightEdge();

        ToggleArrow.Text = _isExpanded ? "\u276F" : "\u276E";
        ExpandedPanel.IsHitTestVisible = _isExpanded;

        RefreshBindings();
        ModeComboBox.SelectedIndex = _modeManager.CurrentModeIndex;
    }

    private void Window_LocationChanged(object? sender, EventArgs e)
    {
        // Sidebar is docked to the right edge; top offset is stored on close/exit.
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_isExpanded)
        {
            _settings.SidebarHeight = Height;
        }
    }

    private void PositionToRightEdge()
    {
        var workArea = SystemParameters.WorkArea;

        double height = double.IsNaN(_settings.SidebarHeight) || _settings.SidebarHeight < 200
            ? Math.Max(400, workArea.Height * 0.6)
            : _settings.SidebarHeight;
        double top = double.IsNaN(_settings.SidebarTop)
            ? (workArea.Height - height) / 2
            : _settings.SidebarTop;

        Height = height;
        Left = workArea.Right - Width;
        Top = Math.Max(workArea.Top, Math.Min(top, workArea.Bottom - height));
    }

    private void AnimateSidebar(bool expand)
    {
        if (expand == _isExpanded)
            return;

        _isExpanded = expand;
        _settings.SidebarExpanded = expand;
        int generation = ++_animationGeneration;

        var workArea = SystemParameters.WorkArea;
        double targetWidth = expand ? ExpandedWidth : TabWidth;
        double targetLeft = workArea.Right - targetWidth;

        var storyboard = new Storyboard();
        var widthAnim = new DoubleAnimation(Width, targetWidth, TimeSpan.FromMilliseconds(AnimationDurationMs))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
        Storyboard.SetTarget(widthAnim, this);
        Storyboard.SetTargetProperty(widthAnim, new PropertyPath(WidthProperty));
        storyboard.Children.Add(widthAnim);

        var leftAnim = new DoubleAnimation(Left, targetLeft, TimeSpan.FromMilliseconds(AnimationDurationMs))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
        Storyboard.SetTarget(leftAnim, this);
        Storyboard.SetTargetProperty(leftAnim, new PropertyPath(Window.LeftProperty));
        storyboard.Children.Add(leftAnim);

        storyboard.Completed += (s, e) =>
        {
            // Ignore completion events from superseded animations.
            if (generation != _animationGeneration)
                return;

            Width = targetWidth;
            Left = targetLeft;
            ToggleArrow.Text = expand ? "\u276F" : "\u276E";
            ExpandedPanel.IsHitTestVisible = expand;
        };

        ExpandedPanel.IsHitTestVisible = expand;
        storyboard.Begin();
    }

    private void OnBindingsChanged()
    {
        Dispatcher.Invoke(RefreshBindings);
    }

    private void OnModeSwitched(AppMode mode)
    {
        Dispatcher.Invoke(() =>
        {
            ModeComboBox.SelectedIndex = _modeManager.CurrentModeIndex;
            RefreshBindings();
        });
    }

    private void RefreshBindings()
    {
        BindingsList.ItemsSource = null;
        BindingsList.ItemsSource = _modeManager.CurrentMode.Bindings;
    }

    private void ModeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ModeComboBox.SelectedIndex >= 0 &&
            ModeComboBox.SelectedIndex != _modeManager.CurrentModeIndex)
        {
            _modeManager.SwitchMode(ModeComboBox.SelectedIndex);
            _keyboardHook.ClearPressedKeys();
        }
    }

    private void ToggleButton_Click(object sender, RoutedEventArgs e)
    {
        AnimateSidebar(!_isExpanded);
    }

    private void CloseSidebarButton_Click(object sender, RoutedEventArgs e)
    {
        AnimateSidebar(false);
    }

    public void AutoCollapse()
    {
        if (_settings.SidebarAutoCollapse)
        {
            AnimateSidebar(false);
        }
    }

    public void ShowSidebar()
    {
        Show();
        Activate();
        PositionToRightEdge();
    }

    public void OpenFromTray()
    {
        Show();
        AnimateSidebar(true);
        Activate();
    }

    private void OpenMainWindowButton_Click(object sender, RoutedEventArgs e)
    {
        _mainWindow?.ShowFromTray();
    }

    private void OpenSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        _mainWindow?.ShowSettings();
    }

    private async void TestBindingButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton btn && btn.Tag is BindingModel binding)
        {
            await _launcher.ExecuteBinding(binding);
        }
    }

    private void EditBindingButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton btn && btn.Tag is BindingModel binding)
        {
            _mainWindow?.EditBinding(binding);
        }
    }

    public void SaveState()
    {
        _settings.SidebarExpanded = _isExpanded;
        if (WindowState == WindowState.Normal)
        {
            _settings.SidebarTop = Top;
            _settings.SidebarHeight = Height;
        }
    }
}
