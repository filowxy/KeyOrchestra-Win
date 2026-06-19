using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using KeyOrchestra.App.Models;
using KeyOrchestra.App.Services;
using Microsoft.Win32;
using BindingModel = KeyOrchestra.App.Models.KeyBinding;
using WpfTextBox = System.Windows.Controls.TextBox;
using WpfComboBox = System.Windows.Controls.ComboBox;
using WpfButton = System.Windows.Controls.Button;
using WpfCheckBox = System.Windows.Controls.CheckBox;
using WpfSlider = System.Windows.Controls.Slider;

namespace KeyOrchestra.App;

public partial class MainWindow : Window
{
    private readonly ModeManager _modeManager;
    private readonly ProgramLauncher _launcher;
    private readonly SettingsManager _settingsManager;
    private readonly GlobalKeyboardHook _keyboardHook;
    private readonly AppSettings _settings;

    private bool _isEditing = false;
    private int _editBindingIndex = -1;
    private bool _isClosingToBackground = false;

    public MainWindow(ModeManager modeManager, ProgramLauncher launcher,
        SettingsManager settingsManager, GlobalKeyboardHook keyboardHook,
        AppSettings settings)
    {
        InitializeComponent();
        _modeManager = modeManager;
        _launcher = launcher;
        _settingsManager = settingsManager;
        _keyboardHook = keyboardHook;
        _settings = settings;

        // Wire up events
        _modeManager.BindingsChanged += OnBindingsChanged;
        _modeManager.ModeSwitched += OnModeSwitched;
        _keyboardHook.BindingTriggered += OnBindingTriggered;
        _keyboardHook.BindingBlocked += OnBindingBlocked;

        // Restore window position
        if (!double.IsNaN(_settings.WindowLeft) && !double.IsNaN(_settings.WindowTop))
        {
            Left = _settings.WindowLeft;
            Top = _settings.WindowTop;
        }
        Width = _settings.WindowWidth;
        Height = _settings.WindowHeight;

        // Load data
        ModeListBox.ItemsSource = _modeManager.Modes;
        RefreshBindings();
        ModeListBox.SelectedIndex = _modeManager.CurrentModeIndex;
        UpdateModeHeader();
        UpdateKeyboardHookMode();
    }

    public Action? MainWindowClosedToBackground { get; set; }

    private void OnBindingsChanged()
    {
        Dispatcher.Invoke(() =>
        {
            RefreshBindings();
            UpdateModeHeader();
            UpdateKeyboardHookMode();
        });
    }

    private void OnModeSwitched(AppMode mode)
    {
        Dispatcher.Invoke(() =>
        {
            ModeListBox.SelectedIndex = _modeManager.CurrentModeIndex;
            RefreshBindings();
            UpdateModeHeader();
            UpdateKeyboardHookMode();
        });
    }

    private void OnBindingTriggered(BindingModel binding)
    {
        Dispatcher.Invoke(async () =>
        {
            if (_settings.ShowAnimation)
            {
                var overlay = new ShortcutOverlayWindow(binding, _settings.AnimationDurationMs);
                overlay.Show();
            }
            ShowToast(binding.Name, $"{I18n.Triggered}: {binding.GetKeyDisplay()}");
            await _launcher.ExecuteBinding(binding);
        });
    }

    private void OnBindingBlocked(BindingModel binding)
    {
        Dispatcher.Invoke(() =>
        {
            ShowToast(I18n.Blocked, string.Format(I18n.ReservedByWindows, binding.GetKeyDisplay()));
        });
    }

    private void UpdateKeyboardHookMode()
    {
        _keyboardHook.CurrentMode = _modeManager.CurrentMode;
    }

    private void RefreshBindings()
    {
        BindingsList.ItemsSource = null;
        BindingsList.ItemsSource = _modeManager.CurrentMode.Bindings;
        if (EmptyBindingsHint != null)
        {
            EmptyBindingsHint.Visibility = _modeManager.CurrentMode.Bindings.Count == 0
                ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdateModeHeader()
    {
        var mode = _modeManager.CurrentMode;
        CurrentModeName.Text = mode.Name;
        BindingCount.Text = mode.Bindings.Count == 1
            ? string.Format(I18n.BindingCountTemplate, mode.Bindings.Count)
            : string.Format(I18n.BindingCountPluralTemplate, mode.Bindings.Count);
    }

    #region Window Controls

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1) DragMove();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        // Hide main window with animation and keep the sidebar/process running in background
        AnimateHideToBackground();
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_isClosingToBackground)
        {
            // Real exit from menu/tray
            SaveWindowState();
            _modeManager.SaveToSettings(_settings);
            _settingsManager.Save(_settings);
            _keyboardHook.Dispose();
            Application.Current.Shutdown();
        }
        _isClosingToBackground = false;
    }

    public void ShowFromTray()
    {
        if (IsVisible)
        {
            Activate();
            return;
        }

        MainScale.ScaleX = 0.95;
        MainScale.ScaleY = 0.95;
        MainBorder.Opacity = 0.0;
        Show();
        WindowState = WindowState.Normal;
        Activate();

        var storyboard = new Storyboard();
        var opacityAnim = new DoubleAnimation(0.0, 1.0,
            TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseOut
            }
        };
        Storyboard.SetTarget(opacityAnim, MainBorder);
        Storyboard.SetTargetProperty(opacityAnim,
            new PropertyPath(OpacityProperty));
        storyboard.Children.Add(opacityAnim);

        var scaleXAnim = new DoubleAnimation(0.95, 1.0,
            TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseOut
            }
        };
        Storyboard.SetTarget(scaleXAnim, MainScale);
        Storyboard.SetTargetProperty(scaleXAnim,
            new PropertyPath(ScaleTransform.ScaleXProperty));
        storyboard.Children.Add(scaleXAnim);

        var scaleYAnim = new DoubleAnimation(0.95, 1.0,
            TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseOut
            }
        };
        Storyboard.SetTarget(scaleYAnim, MainScale);
        Storyboard.SetTargetProperty(scaleYAnim,
            new PropertyPath(ScaleTransform.ScaleYProperty));
        storyboard.Children.Add(scaleYAnim);

        storyboard.Begin();
    }

    private void AnimateHideToBackground()
    {
        var storyboard = new Storyboard();
        var opacityAnim = new DoubleAnimation(1.0, 0.0,
            TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseIn
            }
        };
        Storyboard.SetTarget(opacityAnim, MainBorder);
        Storyboard.SetTargetProperty(opacityAnim,
            new PropertyPath(OpacityProperty));
        storyboard.Children.Add(opacityAnim);

        var scaleXAnim = new DoubleAnimation(1.0, 0.98,
            TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseIn
            }
        };
        Storyboard.SetTarget(scaleXAnim, MainScale);
        Storyboard.SetTargetProperty(scaleXAnim,
            new PropertyPath(ScaleTransform.ScaleXProperty));
        storyboard.Children.Add(scaleXAnim);

        var scaleYAnim = new DoubleAnimation(1.0, 0.98,
            TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseIn
            }
        };
        Storyboard.SetTarget(scaleYAnim, MainScale);
        Storyboard.SetTargetProperty(scaleYAnim,
            new PropertyPath(ScaleTransform.ScaleYProperty));
        storyboard.Children.Add(scaleYAnim);

        storyboard.Completed += (s, e) =>
        {
            _isClosingToBackground = true;
            Hide();
            MainBorder.Opacity = 1.0;
            MainScale.ScaleX = 1.0;
            MainScale.ScaleY = 1.0;
            MainWindowClosedToBackground?.Invoke();
        };

        storyboard.Begin();
    }

    public void ExitApplication()
    {
        SaveWindowState();
        _modeManager.SaveToSettings(_settings);
        _settingsManager.Save(_settings);
        _keyboardHook.Dispose();
        Application.Current.Shutdown();
    }

    public void ShowSettings()
    {
        ShowFromTray();
        SettingsButton_Click(null!, new RoutedEventArgs());
    }

    public void EditBinding(BindingModel binding)
    {
        ShowFromTray();
        EditBindingButton_ClickInternal(binding);
    }

    private void SaveWindowState()
    {
        if (WindowState == WindowState.Normal)
        {
            _settings.WindowLeft = Left;
            _settings.WindowTop = Top;
            _settings.WindowWidth = Width;
            _settings.WindowHeight = Height;
        }
    }

    #endregion

    #region Mode Management

    private void ModeListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ModeListBox.SelectedIndex >= 0 &&
            ModeListBox.SelectedIndex != _modeManager.CurrentModeIndex)
        {
            _modeManager.SwitchMode(ModeListBox.SelectedIndex);
        }
    }

    private void AddModeButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new TextInputDialog(I18n.NewModeTitle, I18n.EnterModeName, I18n.DefaultModeName);
        dialog.Owner = this;
        if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Result))
        {
            _modeManager.AddMode(dialog.Result.Trim());
            ModeListBox.SelectedIndex = _modeManager.CurrentModeIndex;
            _keyboardHook.ClearPressedKeys();
            SaveAppSettings();
        }
    }

    private void DeleteModeButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton btn && btn.Tag is AppMode mode)
        {
            var idx = _modeManager.Modes.IndexOf(mode);
            if (idx >= 0 && _modeManager.Modes.Count > 1)
            {
                var result = MessageBox.Show(
                    string.Format(I18n.DeleteModeConfirm, mode.Name),
                    I18n.DialogTitle, MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    _modeManager.RemoveMode(idx);
                    ModeListBox.SelectedIndex = _modeManager.CurrentModeIndex;
                    _keyboardHook.ClearPressedKeys();
                    SaveAppSettings();
                }
            }
        }
    }

    #endregion

    #region Binding Management

    private void AddBindingButton_Click(object sender, RoutedEventArgs e)
    {
        _isEditing = false;
        _editBindingIndex = -1;
        ShowBindingDialog(new BindingModel(), I18n.BindingDialogAddTitle);
    }

    private void EditBindingButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton btn && btn.Tag is BindingModel binding)
        {
            EditBindingButton_ClickInternal(binding);
        }
    }

    private void EditBindingButton_ClickInternal(BindingModel binding)
    {
        var idx = _modeManager.CurrentMode.Bindings.IndexOf(binding);
        if (idx >= 0)
        {
            _isEditing = true;
            _editBindingIndex = idx;
            ShowBindingDialog(binding.Clone(), I18n.BindingDialogEditTitle);
        }
    }

    private void DeleteBindingButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton btn && btn.Tag is BindingModel binding)
        {
            var idx = _modeManager.CurrentMode.Bindings.IndexOf(binding);
            if (idx >= 0)
            {
                // Find the visual container and animate it out before removing from the collection
                var container = FindParent<Border>(btn);
                if (container != null)
                {
                    AnimateBindingRemoval(container, () =>
                    {
                        _modeManager.RemoveBinding(idx);
                        _keyboardHook.ClearPressedKeys();
                        SaveAppSettings();
                    });
                }
                else
                {
                    _modeManager.RemoveBinding(idx);
                    _keyboardHook.ClearPressedKeys();
                    SaveAppSettings();
                }
            }
        }
    }

    private static void AnimateBindingRemoval(Border container, Action onComplete)
    {
        var transform = new TranslateTransform();
        container.RenderTransform = transform;

        var storyboard = new Storyboard();

        var opacityAnim = new DoubleAnimation(1.0, 0.0,
            TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseIn
            }
        };
        Storyboard.SetTarget(opacityAnim, container);
        Storyboard.SetTargetProperty(opacityAnim,
            new PropertyPath(OpacityProperty));
        storyboard.Children.Add(opacityAnim);

        var slideAnim = new DoubleAnimation(0, -30,
            TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseIn
            }
        };
        Storyboard.SetTarget(slideAnim, transform);
        Storyboard.SetTargetProperty(slideAnim,
            new PropertyPath(TranslateTransform.XProperty));
        storyboard.Children.Add(slideAnim);

        var heightAnim = new DoubleAnimation(container.ActualHeight, 0,
            TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseIn
            }
        };
        Storyboard.SetTarget(heightAnim, container);
        Storyboard.SetTargetProperty(heightAnim,
            new PropertyPath(HeightProperty));
        storyboard.Children.Add(heightAnim);

        storyboard.Completed += (s, e) => onComplete();
        storyboard.Begin();
    }

    private static T? FindParent<T>(DependencyObject child) where T : DependencyObject
    {
        DependencyObject parent = VisualTreeHelper.GetParent(child);
        while (parent != null)
        {
            if (parent is T typedParent)
                return typedParent;
            parent = VisualTreeHelper.GetParent(parent);
        }
        return null;
    }

    private async void TestBindingButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton btn && btn.Tag is BindingModel binding)
        {
            ShowToast(I18n.Testing, binding.Name);
            await _launcher.ExecuteBinding(binding);
        }
    }

    private void ShowBindingDialog(BindingModel binding, string title)
    {
        // Disable global hook while dialog is open to prevent accidental triggering
        _keyboardHook.IsEnabled = false;
        try
        {
            var dialog = new BindingDialog(binding, title);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                if (_isEditing && _editBindingIndex >= 0)
                {
                    _modeManager.UpdateBinding(_editBindingIndex, dialog.ResultBinding);
                }
                else
                {
                    _modeManager.AddBinding(dialog.ResultBinding);
                }
                _keyboardHook.ClearPressedKeys();
                SaveAppSettings();
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"{I18n.FailedOpenBindingDialog}{ex.Message}",
                I18n.DialogTitle, MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _keyboardHook.IsEnabled = true;
        }
    }

    #endregion

    #region Settings

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        _keyboardHook.IsEnabled = false;
        try
        {
            var dialog = new SettingsDialog(_settings);
            dialog.Owner = this;
            dialog.ShowDialog();
            _keyboardHook.Priority = _settings.HookPriority;
            SaveAppSettings();
        }
        finally
        {
            _keyboardHook.IsEnabled = true;
        }
    }

    private void SaveAppSettings()
    {
        _modeManager.SaveToSettings(_settings);
        _settingsManager.Save(_settings);
    }

    #endregion

    #region Helpers

    private void ShowToast(string title, string message)
    {
        // Show a topmost toast via the manager so multiple toasts stack vertically.
        ToastManager.Show(title, message);
    }

    #endregion
}

#region Supporting Dialogs

/// <summary>
/// Simple text input dialog for mode creation.
/// </summary>
public class TextInputDialog : Window
{
    public string? Result { get; private set; }
    private readonly WpfTextBox _textBox;

    public TextInputDialog(string title, string prompt, string defaultValue = "")
    {
        Title = title;
        Width = 360;
        Height = 180;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;

        var border = new Border
        {
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x25, 0x25, 0x25)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x33, 0x33, 0x33)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(20)
        };

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var titleText = new TextBlock
        {
            Text = title,
            Foreground = System.Windows.Media.Brushes.White,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold
        };
        Grid.SetRow(titleText, 0);
        grid.Children.Add(titleText);

        _textBox = new WpfTextBox
        {
            Text = defaultValue,
            Foreground = System.Windows.Media.Brushes.White,
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 6, 8, 6),
            FontSize = 13
        };
        _textBox.SelectAll();
        _textBox.KeyDown += (s, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                Result = _textBox.Text;
                DialogResult = true;
                Close();
            }
            else if (e.Key == System.Windows.Input.Key.Escape)
            {
                DialogResult = false;
                Close();
            }
        };
        Grid.SetRow(_textBox, 2);
        grid.Children.Add(_textBox);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var cancelBtn = new WpfButton
        {
            Content = I18n.Cancel,
            Width = 70,
            Height = 28,
            Margin = new Thickness(0, 0, 8, 0),
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x2D, 0x2D, 0x2D)),
            Foreground = System.Windows.Media.Brushes.White,
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            BorderThickness = new Thickness(1),
            FontSize = 12
        };
        cancelBtn.Click += (s, e) => { DialogResult = false; Close(); };
        var okBtn = new WpfButton
        {
            Content = I18n.Save,
            Width = 70,
            Height = 28,
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x00, 0x78, 0xD4)),
            Foreground = System.Windows.Media.Brushes.White,
            BorderThickness = new Thickness(0),
            FontSize = 12
        };
        okBtn.Click += (s, e) =>
        {
            Result = _textBox.Text;
            DialogResult = true;
            Close();
        };
        buttons.Children.Add(cancelBtn);
        buttons.Children.Add(okBtn);
        Grid.SetRow(buttons, 4);
        grid.Children.Add(buttons);

        border.Child = grid;
        Content = border;

        Loaded += (s, e) => _textBox.Focus();
    }
}

/// <summary>
/// Dialog for adding/editing a key binding.
/// </summary>
public class BindingDialog : Window
{
    public BindingModel ResultBinding { get; private set; } = new BindingModel();

    private readonly WpfTextBox _nameBox;
    private readonly WpfTextBox _descBox;
    private readonly WpfTextBox _programBox;
    private readonly WpfTextBox _urlBox;
    private readonly WpfComboBox _typeCombo;
    private readonly StackPanel _urlPanel;
    private readonly StackPanel _programPanel;
    private readonly BindingModel _source;

    private readonly List<string> _comboKeys = new();

    public BindingDialog(BindingModel binding, string title)
    {
        _source = binding;
        _comboKeys = new List<string>(binding.Keys ?? new List<string>());

        Title = title;
        Width = 480;
        Height = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;

        var border = new Border
        {
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x25, 0x25, 0x25)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x33, 0x33, 0x33)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(20)
        };

        var mainStack = new StackPanel();

        // Title
        mainStack.Children.Add(new TextBlock
        {
            Text = title,
            Foreground = System.Windows.Media.Brushes.White,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 16)
        });

        // Key combo preview (read-only for now, captured via physical keyboard)
        var comboLabel = new TextBlock
        {
            Text = I18n.KeyComboHint,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            FontSize = 11,
            Margin = new Thickness(0, 0, 0, 4)
        };
        mainStack.Children.Add(comboLabel);

        var comboPreview = new WpfTextBox
        {
            Text = binding.GetKeyDisplay(),
            IsReadOnly = true,
            IsReadOnlyCaretVisible = false,
            Focusable = true,
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A)),
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x4F, 0xC3, 0xF7)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10, 8, 10, 8),
            MinHeight = 36,
            FontSize = 13,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            ToolTip = I18n.KeyComboHint
        };
        comboPreview.GotKeyboardFocus += (s, e) =>
        {
            comboPreview.Text = _comboKeys.Count > 0
                ? string.Join("+", _comboKeys.Select(k => BindingModel.FormatKey(k)))
                : "Press keys now...";
            comboPreview.BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x00, 0x78, 0xD4));
        };
        comboPreview.LostKeyboardFocus += (s, e) =>
        {
            UpdateComboText(comboPreview);
            comboPreview.BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44));
        };
        comboPreview.PreviewKeyDown += (s, e) =>
        {
            e.Handled = true;

            if (e.Key == System.Windows.Input.Key.Escape)
            {
                _comboKeys.Clear();
                UpdateComboText(comboPreview);
                return;
            }

            if (e.Key == System.Windows.Input.Key.Back && _comboKeys.Count > 0)
            {
                _comboKeys.RemoveAt(_comboKeys.Count - 1);
                UpdateComboText(comboPreview);
                return;
            }

            var keyName = WpfKeyToCanonicalName(e.Key);
            if (string.IsNullOrEmpty(keyName))
                return;
            if (!_comboKeys.Contains(keyName, StringComparer.OrdinalIgnoreCase))
            {
                _comboKeys.Add(keyName);
            }
            UpdateComboText(comboPreview);
        };
        comboPreview.PreviewMouseLeftButtonDown += (s, e) =>
        {
            _comboKeys.Clear();
            Keyboard.Focus(comboPreview);
            UpdateComboText(comboPreview);
            e.Handled = true;
        };
        mainStack.Children.Add(comboPreview);
        mainStack.Children.Add(new FrameworkElement { Height = 14 });

        // Name
        mainStack.Children.Add(new TextBlock
        {
            Text = I18n.ActionName,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            FontSize = 11, Margin = new Thickness(0, 0, 0, 4)
        });
        _nameBox = new WpfTextBox
        {
            Text = binding.Name,
            Foreground = System.Windows.Media.Brushes.White,
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 6, 8, 6),
            FontSize = 13
        };
        mainStack.Children.Add(_nameBox);
        mainStack.Children.Add(new FrameworkElement { Height = 10 });

        // Description
        mainStack.Children.Add(new TextBlock
        {
            Text = I18n.Description,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            FontSize = 11, Margin = new Thickness(0, 0, 0, 4)
        });
        _descBox = new WpfTextBox
        {
            Text = binding.Description,
            Foreground = System.Windows.Media.Brushes.White,
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 6, 8, 6),
            FontSize = 13
        };
        mainStack.Children.Add(_descBox);
        mainStack.Children.Add(new FrameworkElement { Height = 10 });

        // Type
        mainStack.Children.Add(new TextBlock
        {
            Text = I18n.ActionType,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            FontSize = 11, Margin = new Thickness(0, 0, 0, 4)
        });
        _typeCombo = new WpfComboBox
        {
            Foreground = System.Windows.Media.Brushes.White,
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            FontSize = 13,
            Padding = new Thickness(6, 4, 6, 4)
        };
        var comboItemStyle = new Style(typeof(ComboBoxItem));
        comboItemStyle.Setters.Add(new Setter(Control.ForegroundProperty,
            System.Windows.Media.Brushes.White));
        comboItemStyle.Setters.Add(new Setter(Control.BackgroundProperty,
            new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x2D, 0x2D, 0x2D))));
        comboItemStyle.Setters.Add(new Setter(Control.BorderBrushProperty,
            new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44))));
        _typeCombo.ItemContainerStyle = comboItemStyle;
        _typeCombo.Items.Add("Program");
        _typeCombo.Items.Add("Url");
        _typeCombo.Items.Add("Mixed");
        _typeCombo.SelectedItem = binding.Type.ToString();
        _typeCombo.SelectionChanged += (s, e) => UpdateTypeVisibility();
        mainStack.Children.Add(_typeCombo);
        mainStack.Children.Add(new FrameworkElement { Height = 10 });

        // Program path
        _programPanel = new StackPanel();
        _programPanel.Children.Add(new TextBlock
        {
            Text = I18n.ProgramPathHint,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            FontSize = 11, Margin = new Thickness(0, 0, 0, 4)
        });
        _programBox = new WpfTextBox
        {
            Text = string.Join("; ", binding.Programs),
            Foreground = System.Windows.Media.Brushes.White,
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 6, 8, 6),
            FontSize = 13,
            ToolTip = "Separate multiple programs with ;"
        };
        _programPanel.Children.Add(_programBox);
        mainStack.Children.Add(_programPanel);

        // URL
        _urlPanel = new StackPanel();
        _urlPanel.Children.Add(new TextBlock
        {
            Text = I18n.UrlHint,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            FontSize = 11, Margin = new Thickness(0, 0, 0, 4)
        });
        _urlBox = new WpfTextBox
        {
            Text = binding.Url ?? "",
            Foreground = System.Windows.Media.Brushes.White,
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 6, 8, 6),
            FontSize = 13
        };
        _urlPanel.Children.Add(_urlBox);
        mainStack.Children.Add(_urlPanel);

        // Browse button
        var browseBtn = new WpfButton
        {
            Content = I18n.BrowseProgram,
            Width = 150,
            Height = 28,
            Margin = new Thickness(0, 8, 0, 0),
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x2D, 0x2D, 0x2D)),
            Foreground = System.Windows.Media.Brushes.White,
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            BorderThickness = new Thickness(1),
            FontSize = 12,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        browseBtn.Click += (s, e) =>
        {
            var ofd = new OpenFileDialog
            {
                Title = I18n.BrowseProgram,
                Filter = "Executables (*.exe)|*.exe|All Files (*.*)|*.*"
            };
            if (ofd.ShowDialog(this) == true)
            {
                var current = _programBox.Text.Trim();
                _programBox.Text = string.IsNullOrEmpty(current)
                    ? ofd.FileName
                    : current + "; " + ofd.FileName;
            }
        };
        mainStack.Children.Add(browseBtn);

        // Buttons
        mainStack.Children.Add(new FrameworkElement { Height = 16 });
        var btnPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var cancelBtn = new WpfButton
        {
            Content = I18n.Cancel,
            Width = 70,
            Height = 28,
            Margin = new Thickness(0, 0, 8, 0),
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x2D, 0x2D, 0x2D)),
            Foreground = System.Windows.Media.Brushes.White,
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            BorderThickness = new Thickness(1),
            FontSize = 12
        };
        cancelBtn.Click += (s, e) => { DialogResult = false; Close(); };
        btnPanel.Children.Add(cancelBtn);

        var saveBtn = new WpfButton
        {
            Content = I18n.Save,
            Width = 80,
            Height = 30,
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x00, 0x78, 0xD4)),
            Foreground = System.Windows.Media.Brushes.White,
            BorderThickness = new Thickness(0),
            FontSize = 12,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        saveBtn.Click += (s, e) => SaveBinding();
        btnPanel.Children.Add(saveBtn);
        mainStack.Children.Add(btnPanel);

        border.Child = new ScrollViewer
        {
            Content = mainStack,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Content = border;

        UpdateTypeVisibility();
        Loaded += (s, e) => _nameBox.Focus();
    }

    private void UpdateComboText(WpfTextBox textBox)
    {
        textBox.Text = _comboKeys.Count > 0
            ? string.Join("+", _comboKeys.Select(k => BindingModel.FormatKey(k)))
            : "Press keys now...";
    }

    private static string WpfKeyToCanonicalName(System.Windows.Input.Key key)
    {
        return key switch
        {
            System.Windows.Input.Key.LeftCtrl => "Control",
            System.Windows.Input.Key.RightCtrl => "Control",
            System.Windows.Input.Key.LeftShift => "Shift",
            System.Windows.Input.Key.RightShift => "Shift",
            System.Windows.Input.Key.LeftAlt => "Alt",
            System.Windows.Input.Key.RightAlt => "Alt",
            System.Windows.Input.Key.LWin => "Meta",
            System.Windows.Input.Key.RWin => "Meta",
            System.Windows.Input.Key.Space => "Space",
            System.Windows.Input.Key.Return => "Enter",
            System.Windows.Input.Key.Escape => "Escape",
            System.Windows.Input.Key.Tab => "Tab",
            System.Windows.Input.Key.Back => "Back",
            System.Windows.Input.Key.Delete => "Delete",
            System.Windows.Input.Key.Insert => "Insert",
            System.Windows.Input.Key.Home => "Home",
            System.Windows.Input.Key.End => "End",
            System.Windows.Input.Key.PageUp => "PageUp",
            System.Windows.Input.Key.PageDown => "PageDown",
            System.Windows.Input.Key.Up => "Up",
            System.Windows.Input.Key.Down => "Down",
            System.Windows.Input.Key.Left => "Left",
            System.Windows.Input.Key.Right => "Right",
            >= System.Windows.Input.Key.F1 and <= System.Windows.Input.Key.F12 => key.ToString(),
            >= System.Windows.Input.Key.D0 and <= System.Windows.Input.Key.D9 => key.ToString().Replace("D", ""),
            >= System.Windows.Input.Key.A and <= System.Windows.Input.Key.Z => key.ToString(),
            _ => string.Empty
        };
    }

    private void UpdateTypeVisibility()
    {
        var type = _typeCombo.SelectedItem?.ToString() ?? "Program";
        _programPanel.Visibility = type is "Program" or "Mixed"
            ? Visibility.Visible : Visibility.Collapsed;
        _urlPanel.Visibility = type is "Url" or "Mixed"
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SaveBinding()
    {
        var name = _nameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name) || _comboKeys.Count == 0)
        {
            System.Windows.MessageBox.Show(I18n.BindingValidationError,
                I18n.DialogTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var typeStr = _typeCombo.SelectedItem?.ToString() ?? "Program";
        var type = typeStr switch
        {
            "Url" => BindingType.Url,
            "Mixed" => BindingType.Mixed,
            _ => BindingType.Program
        };

        var programs = _programBox.Text
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim())
            .Where(p => !string.IsNullOrEmpty(p))
            .ToList();

        ResultBinding = new BindingModel
        {
            Keys = new List<string>(_comboKeys),
            Name = name,
            Description = _descBox.Text.Trim(),
            Type = type,
            Programs = programs,
            Url = _urlBox.Text.Trim()
        };

        DialogResult = true;
        Close();
    }
}

/// <summary>
/// Settings dialog.
/// </summary>
public class SettingsDialog : Window
{
    private readonly AppSettings _settings;
    private readonly System.Windows.Controls.CheckBox _animCheck;
    private readonly System.Windows.Controls.Slider _durationSlider;
    private readonly TextBlock _durationValue;
    private readonly System.Windows.Controls.CheckBox _autoCollapseCheck;
    private readonly System.Windows.Controls.ComboBox _priorityCombo;
    private readonly System.Windows.Controls.ComboBox _languageCombo;

    public SettingsDialog(AppSettings settings)
    {
        _settings = settings;

        Title = I18n.SettingsTitle;
        Width = 400;
        Height = 520;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;

        var border = new Border
        {
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x25, 0x25, 0x25)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x33, 0x33, 0x33)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(20)
        };

        var stack = new StackPanel();

        stack.Children.Add(new TextBlock
        {
            Text = I18n.SettingsTitle,
            Foreground = System.Windows.Media.Brushes.White,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 16)
        });

        // Animation toggle
        _animCheck = new System.Windows.Controls.CheckBox
        {
            Content = I18n.ShowAnimation,
            IsChecked = _settings.ShowAnimation,
            Foreground = System.Windows.Media.Brushes.White,
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 12)
        };
        stack.Children.Add(_animCheck);

        // Sidebar auto-collapse toggle
        _autoCollapseCheck = new System.Windows.Controls.CheckBox
        {
            Content = I18n.AutoCollapseSidebar,
            IsChecked = _settings.SidebarAutoCollapse,
            Foreground = System.Windows.Media.Brushes.White,
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 12)
        };
        stack.Children.Add(_autoCollapseCheck);

        // Duration slider
        stack.Children.Add(new TextBlock
        {
            Text = I18n.AnimationDuration,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            FontSize = 11,
            Margin = new Thickness(0, 4, 0, 4)
        });

        var sliderRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        _durationValue = new TextBlock
        {
            Text = $"{_settings.AnimationDurationMs}ms",
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x4F, 0xC3, 0xF7)),
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Width = 60,
            TextAlignment = TextAlignment.Right
        };
        _durationSlider = new System.Windows.Controls.Slider
        {
            Minimum = 200,
            Maximum = 2000,
            Value = _settings.AnimationDurationMs,
            TickFrequency = 100,
            IsSnapToTickEnabled = true
        };
        _durationSlider.ValueChanged += (s, e) =>
        {
            _durationValue.Text = $"{(int)_durationSlider.Value}ms";
        };
        DockPanel.SetDock(_durationValue, Dock.Right);
        sliderRow.Children.Add(_durationValue);
        sliderRow.Children.Add(_durationSlider);
        stack.Children.Add(sliderRow);

        stack.Children.Add(new TextBlock
        {
            Text = $"{I18n.Fast}                                        {I18n.Slow}",
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x70, 0x70, 0x70)),
            FontSize = 10,
            Margin = new Thickness(0, 0, 0, 16)
        });

        // Hook priority selector
        stack.Children.Add(new TextBlock
        {
            Text = I18n.HookPriority,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            FontSize = 11,
            Margin = new Thickness(0, 4, 0, 4)
        });

        _priorityCombo = new System.Windows.Controls.ComboBox
        {
            FontSize = 12,
            Padding = new Thickness(8, 6, 8, 6),
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A)),
            Foreground = System.Windows.Media.Brushes.White,
            Margin = new Thickness(0, 0, 0, 8)
        };
        var priorityItemStyle = new Style(typeof(ComboBoxItem));
        priorityItemStyle.Setters.Add(new Setter(Control.ForegroundProperty,
            System.Windows.Media.Brushes.White));
        priorityItemStyle.Setters.Add(new Setter(Control.BackgroundProperty,
            new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x2D, 0x2D, 0x2D))));
        priorityItemStyle.Setters.Add(new Setter(Control.BorderBrushProperty,
            new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44))));
        _priorityCombo.ItemContainerStyle = priorityItemStyle;
        _priorityCombo.Items.Add(I18n.PriorityHigh);
        _priorityCombo.Items.Add(I18n.PriorityMedium);
        _priorityCombo.Items.Add(I18n.PriorityLow);
        _priorityCombo.SelectedIndex = (int)_settings.HookPriority;
        stack.Children.Add(_priorityCombo);

        stack.Children.Add(new TextBlock
        {
            Text = I18n.PriorityNote,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x70, 0x70, 0x70)),
            FontSize = 10,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16)
        });

        // Language selector
        stack.Children.Add(new TextBlock
        {
            Text = I18n.LanguageLabel,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            FontSize = 11,
            Margin = new Thickness(0, 4, 0, 4)
        });
        _languageCombo = new System.Windows.Controls.ComboBox
        {
            FontSize = 12,
            Padding = new Thickness(8, 6, 8, 6),
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A)),
            Foreground = System.Windows.Media.Brushes.White,
            Margin = new Thickness(0, 0, 0, 16),
            ItemContainerStyle = priorityItemStyle
        };
        _languageCombo.Items.Add(I18n.LanguageZh);
        _languageCombo.Items.Add(I18n.LanguageEn);
        _languageCombo.SelectedIndex = string.Equals(_settings.Language, "en", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        stack.Children.Add(_languageCombo);

        // Buttons
        var btnPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var cancelBtn = new WpfButton
        {
            Content = I18n.Cancel,
            Width = 80,
            Height = 30,
            Margin = new Thickness(0, 0, 8, 0),
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x2D, 0x2D, 0x2D)),
            Foreground = System.Windows.Media.Brushes.White,
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x44, 0x44, 0x44)),
            BorderThickness = new Thickness(1),
            FontSize = 12,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        cancelBtn.Click += (s, e) =>
        {
            DialogResult = false;
            Close();
        };
        btnPanel.Children.Add(cancelBtn);

        var saveBtn = new WpfButton
        {
            Content = I18n.Save,
            Width = 80,
            Height = 30,
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x00, 0x78, 0xD4)),
            Foreground = System.Windows.Media.Brushes.White,
            BorderThickness = new Thickness(0),
            FontSize = 12,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        saveBtn.Click += (s, e) =>
        {
            ApplySettings();
            DialogResult = true;
            Close();
        };
        btnPanel.Children.Add(saveBtn);
        stack.Children.Add(btnPanel);

        // Clicking the window X button also saves the settings.
        Closing += (s, e) =>
        {
            if (DialogResult != false)
            {
                ApplySettings();
            }
        };

        border.Child = new ScrollViewer
        {
            Content = stack,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Content = border;
    }

    private void ApplySettings()
    {
        _settings.ShowAnimation = _animCheck.IsChecked == true;
        _settings.SidebarAutoCollapse = _autoCollapseCheck.IsChecked == true;
        _settings.AnimationDurationMs = (int)_durationSlider.Value;
        _settings.HookPriority = (HookPriority)_priorityCombo.SelectedIndex;
        _settings.Language = _languageCombo.SelectedIndex == 1 ? "en" : "zh";
        I18n.Language = _settings.Language;
    }
}

/// <summary>
/// Toast notification window that auto-closes.
/// </summary>
public class ToastWindow : Window
{
    public ToastWindow(string title, string message, int durationMs = 2500)
    {
        Width = 280;
        Height = 70;
        WindowStartupLocation = WindowStartupLocation.Manual;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;

        var border = new Border
        {
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x25, 0x25, 0x25)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x33, 0x33, 0x33)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 8, 12, 8)
        };

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = title,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x4F, 0xC3, 0xF7)),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold
        });
        stack.Children.Add(new TextBlock
        {
            Text = message,
            Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xA0, 0xA0, 0xA0)),
            FontSize = 11,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        border.Child = stack;
        Content = border;

        Loaded += async (s, e) =>
        {
            // Fade in
            Opacity = 0;
            var fadeIn = new System.Windows.Media.Animation.DoubleAnimation(0, 1,
                TimeSpan.FromMilliseconds(200));
            BeginAnimation(OpacityProperty, fadeIn);

            // Auto-close after the configured duration.
            await Task.Delay(Math.Max(500, durationMs));
            var fadeOut = new System.Windows.Media.Animation.DoubleAnimation(1, 0,
                TimeSpan.FromMilliseconds(300));
            fadeOut.Completed += (_, _) => Close();
            BeginAnimation(OpacityProperty, fadeOut);
        };
    }
}

#endregion