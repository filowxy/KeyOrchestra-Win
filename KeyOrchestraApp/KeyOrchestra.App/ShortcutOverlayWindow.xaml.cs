using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using KeyOrchestra.App.Models;

namespace KeyOrchestra.App;

/// <summary>
/// A full-screen, click-through overlay that shows the triggered shortcut
/// and action name in the center of the screen.
/// </summary>
public partial class ShortcutOverlayWindow : Window
{
    public ShortcutOverlayWindow(KeyBinding binding, int durationMs)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        WindowState = WindowState.Maximized;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;

        // Make the window click-through so it does not block other apps.
        SourceInitialized += (s, e) => SetClickThrough();

        var root = new Grid();

        // Semi-transparent dim background.
        root.Children.Add(new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0x00, 0x00))
        });

        var panel = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new ScaleTransform(0.9, 0.9),
            Opacity = 0
        };

        // Key badges row.
        var keysPanel = new WrapPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 16)
        };
        foreach (var key in binding.Keys)
        {
            keysPanel.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x25, 0x25, 0x25)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x4F, 0xC3, 0xF7)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(20, 14, 20, 14),
                Margin = new Thickness(6),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Color.FromRgb(0x4F, 0xC3, 0xF7),
                    BlurRadius = 16,
                    ShadowDepth = 0,
                    Opacity = 0.4
                },
                Child = new TextBlock
                {
                    Text = KeyBinding.FormatKey(key),
                    Foreground = Brushes.White,
                    FontSize = 32,
                    FontWeight = FontWeights.Bold,
                    FontFamily = new FontFamily("Consolas")
                }
            });
        }
        panel.Children.Add(keysPanel);

        // Action name.
        panel.Children.Add(new TextBlock
        {
            Text = binding.Name,
            Foreground = Brushes.White,
            FontSize = 24,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        });

        // Description if available.
        if (!string.IsNullOrWhiteSpace(binding.Description))
        {
            panel.Children.Add(new TextBlock
            {
                Text = binding.Description,
                Foreground = new SolidColorBrush(Color.FromRgb(0xA0, 0xA0, 0xA0)),
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            });
        }

        root.Children.Add(panel);
        Content = root;

        Loaded += async (s, e) =>
        {
            // Fade in + scale up.
            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var scaleIn = new DoubleAnimation(0.9, 1.0, TimeSpan.FromMilliseconds(250))
            {
                EasingFunction = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut }
            };
            panel.BeginAnimation(OpacityProperty, fadeIn);
            panel.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleIn);
            panel.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleIn);

            // Hold for the configured duration.
            await Task.Delay(Math.Max(200, durationMs));

            // Fade out.
            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
            fadeOut.Completed += (_, _) => Close();
            panel.BeginAnimation(OpacityProperty, fadeOut);
        };
    }

    private void SetClickThrough()
    {
        // Use the Win32 extended style WS_EX_TRANSPARENT to allow clicks to pass through.
        var helper = new System.Windows.Interop.WindowInteropHelper(this);
        var exStyle = User32.GetWindowLong(helper.Handle, User32.GWL_EXSTYLE);
        User32.SetWindowLong(helper.Handle, User32.GWL_EXSTYLE, exStyle | User32.WS_EX_TRANSPARENT);
    }

    private static class User32
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x00000020;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern int GetWindowLong(System.IntPtr hWnd, int nIndex);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern int SetWindowLong(System.IntPtr hWnd, int nIndex, int dwNewLong);
    }
}
