using System.Collections.Generic;
using System.Windows;

namespace KeyOrchestra.App;

/// <summary>
/// Manages a queue of toast notifications so they do not overlap.
/// </summary>
public static class ToastManager
{
    private static readonly List<ToastWindow> ActiveToasts = new();
    private const double ToastWidth = 280;
    private const double ToastHeight = 70;
    private const double Margin = 8;

    public static void Show(string title, string message, int durationMs = 2000)
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            var toast = new ToastWindow(title, message, durationMs);
            PositionToast(toast, ActiveToasts.Count);
            ActiveToasts.Add(toast);
            toast.Closed += (s, e) =>
            {
                ActiveToasts.Remove(toast);
                RepositionAll();
            };
            toast.Show();
        });
    }

    private static void PositionToast(ToastWindow toast, int index)
    {
        var workArea = SystemParameters.WorkArea;
        toast.Left = workArea.Right - ToastWidth - Margin;
        toast.Top = workArea.Bottom - (ToastHeight + Margin) * (index + 1);
    }

    private static void RepositionAll()
    {
        for (int i = 0; i < ActiveToasts.Count; i++)
        {
            PositionToast(ActiveToasts[i], i);
        }
    }
}
