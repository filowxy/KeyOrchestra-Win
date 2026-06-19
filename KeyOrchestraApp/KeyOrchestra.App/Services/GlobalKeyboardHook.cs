using System.Diagnostics;
using System.Runtime.InteropServices;
using KeyOrchestra.App.Models;

namespace KeyOrchestra.App.Services;

/// <summary>
/// Low-level global keyboard hook using Windows API (WH_KEYBOARD_LL).
/// Captures key combinations system-wide and matches them against current mode bindings.
/// </summary>
public class GlobalKeyboardHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    private LowLevelKeyboardProc? _proc;
    private IntPtr _hookId = IntPtr.Zero;

    private readonly HashSet<string> _pressedKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    // Debounce state to avoid repeated triggers from key-repeat while keys are held.
    private string? _lastTriggeredBindingId;
    private DateTime _lastTriggeredAt = DateTime.MinValue;
    private const int TriggerDebounceMs = 500;

    public event Action<KeyBinding>? BindingTriggered;
    public event Action<KeyBinding>? BindingBlocked;

    private AppMode? _currentMode;
    public AppMode? CurrentMode
    {
        get => _currentMode;
        set { lock (_lock) { _currentMode = value; } }
    }

    public bool IsEnabled { get; set; } = true;
    public HookPriority Priority { get; set; } = HookPriority.Medium;

    public GlobalKeyboardHook()
    {
        _proc = HookCallback;
        _hookId = SetHook(_proc);
    }

    private IntPtr SetHook(LowLevelKeyboardProc proc)
    {
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        if (curModule == null) return IntPtr.Zero;
        return SetWindowsHookEx(WH_KEYBOARD_LL, proc,
            GetModuleHandle(curModule.ModuleName), 0);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && IsEnabled)
        {
            int vkCode = Marshal.ReadInt32(lParam);
            bool isKeyDown = wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN;
            bool isKeyUp = wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP;

            if (isKeyDown || isKeyUp)
            {
                string keyName = KeyCodeToName(vkCode);
                if (!string.IsNullOrEmpty(keyName))
                {
                    lock (_lock)
                    {
                        bool matched = false;
                        if (isKeyDown)
                        {
                            _pressedKeys.Add(keyName);
                            matched = CheckBindings();
                        }
                        else if (isKeyUp)
                        {
                            _pressedKeys.Remove(keyName);
                            // Reset debounce when any bound key is released so the
                            // same combination can be triggered again intentionally.
                            _lastTriggeredBindingId = null;
                        }

                        // In High priority mode, consume matching key events so Windows
                        // and other applications never receive them.
                        if (matched && Priority == HookPriority.High)
                        {
                            return (IntPtr)1;
                        }
                    }
                }
            }
        }
        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private bool CheckBindings()
    {
        if (_currentMode == null || _pressedKeys.Count == 0) return false;

        // Low priority means KeyOrchestra never intercepts any binding.
        if (Priority == HookPriority.Low)
            return false;

        // Normalize pressed keys to a set of canonical names.
        var normalized = NormalizeKeySet(_pressedKeys);

        foreach (var binding in _currentMode.Bindings)
        {
            var bindingKeys = NormalizeKeySet(binding.Keys);
            if (bindingKeys.SetEquals(normalized))
            {
                // In medium priority mode, skip known Windows system shortcuts
                // so the operating system still receives them.
                if (Priority == HookPriority.Medium && IsWindowsSystemShortcut(bindingKeys))
                {
                    var blockedBinding = binding;
                    System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
                    {
                        BindingBlocked?.Invoke(blockedBinding);
                    });
                    return false;
                }

                // Debounce repeated key-down events while the combo is held.
                var now = DateTime.UtcNow;
                if (_lastTriggeredBindingId == binding.Id &&
                    (now - _lastTriggeredAt).TotalMilliseconds < TriggerDebounceMs)
                {
                    return false;
                }

                _lastTriggeredBindingId = binding.Id;
                _lastTriggeredAt = now;

                // Fire on UI thread - capture for closure.
                var capturedBinding = binding;
                System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
                {
                    BindingTriggered?.Invoke(capturedBinding);
                });
                return true;
            }
        }

        return false;
    }

    private static bool IsWindowsSystemShortcut(HashSet<string> keys)
    {
        // Detect common Windows system shortcuts that should not be intercepted.
        // Combinations involving the Win/Meta key are almost always reserved by Windows.
        if (keys.Contains("Meta", StringComparer.OrdinalIgnoreCase))
        {
            var nonModifier = keys.FirstOrDefault(k =>
                !string.Equals(k, "Meta", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(k, "Control", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(k, "Shift", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(k, "Alt", StringComparison.OrdinalIgnoreCase));

            if (nonModifier != null)
            {
                var metaShortcuts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "D", "E", "R", "L", "X", "I", "A", "S", "Q", "V", "Tab",
                    "Space", "Plus", "Minus", "P", "M", "U", "K", "C", "G", "H",
                    "J", "N", "T", "W", "Z", "0", "1", "2", "3", "4", "5", "6", "7", "8", "9"
                };
                if (metaShortcuts.Contains(nonModifier))
                    return true;
            }
            return true;
        }

        // Other well-known system-level shortcuts.
        var knownShortcuts = new[]
        {
            new[] { "Control", "Escape" },      // Ctrl+Esc -> Start menu
            new[] { "Alt", "Tab" },             // Alt+Tab -> task switcher
            new[] { "Alt", "F4" },              // Alt+F4 -> close window
            new[] { "Control", "Alt", "Tab" },  // Ctrl+Alt+Tab -> task switcher
            new[] { "Control", "Shift", "Escape" } // Task Manager
        };

        foreach (var shortcut in knownShortcuts)
        {
            if (keys.SetEquals(shortcut))
                return true;
        }

        return false;
    }

    private static HashSet<string> NormalizeKeySet(IEnumerable<string> keys)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var k in keys)
        {
            var n = NormalizeKey(k);
            if (!string.IsNullOrEmpty(n))
                result.Add(n);
        }
        return result;
    }

    private static string NormalizeKey(string key)
    {
        return key switch
        {
            "Ctrl" or "LControl" or "RControl" or "ControlKey" => "Control",
            "LShift" or "RShift" or "ShiftKey" => "Shift",
            "LAlt" or "RAlt" or "Menu" or "LMenu" or "RMenu" => "Alt",
            "Win" or "LWin" or "RWin" => "Meta",
            _ => key
        };
    }

    private static string KeyCodeToName(int vkCode)
    {
        return (System.Windows.Forms.Keys)vkCode switch
        {
            System.Windows.Forms.Keys.LControlKey or System.Windows.Forms.Keys.RControlKey or System.Windows.Forms.Keys.Control => "Control",
            System.Windows.Forms.Keys.LShiftKey or System.Windows.Forms.Keys.RShiftKey or System.Windows.Forms.Keys.Shift => "Shift",
            System.Windows.Forms.Keys.LMenu or System.Windows.Forms.Keys.RMenu or System.Windows.Forms.Keys.Alt => "Alt",
            System.Windows.Forms.Keys.LWin or System.Windows.Forms.Keys.RWin => "Meta",
            System.Windows.Forms.Keys.Space => "Space",
            System.Windows.Forms.Keys.Return => "Enter",
            System.Windows.Forms.Keys.Escape => "Escape",
            System.Windows.Forms.Keys.Tab => "Tab",
            System.Windows.Forms.Keys.Back => "Back",
            System.Windows.Forms.Keys.Delete => "Delete",
            System.Windows.Forms.Keys.Insert => "Insert",
            System.Windows.Forms.Keys.Home => "Home",
            System.Windows.Forms.Keys.End => "End",
            System.Windows.Forms.Keys.PageUp => "PageUp",
            System.Windows.Forms.Keys.PageDown => "PageDown",
            System.Windows.Forms.Keys.Up => "Up",
            System.Windows.Forms.Keys.Down => "Down",
            System.Windows.Forms.Keys.Left => "Left",
            System.Windows.Forms.Keys.Right => "Right",
            System.Windows.Forms.Keys.F1 => "F1", System.Windows.Forms.Keys.F2 => "F2",
            System.Windows.Forms.Keys.F3 => "F3", System.Windows.Forms.Keys.F4 => "F4",
            System.Windows.Forms.Keys.F5 => "F5", System.Windows.Forms.Keys.F6 => "F6",
            System.Windows.Forms.Keys.F7 => "F7", System.Windows.Forms.Keys.F8 => "F8",
            System.Windows.Forms.Keys.F9 => "F9", System.Windows.Forms.Keys.F10 => "F10",
            System.Windows.Forms.Keys.F11 => "F11", System.Windows.Forms.Keys.F12 => "F12",
            System.Windows.Forms.Keys.Oemcomma => "Oemcomma",
            System.Windows.Forms.Keys.OemPeriod => "OemPeriod",
            System.Windows.Forms.Keys.OemMinus => "OemMinus",
            System.Windows.Forms.Keys.Oemplus => "Oemplus",
            System.Windows.Forms.Keys.OemQuestion => "OemQuestion",
            System.Windows.Forms.Keys.OemSemicolon => "OemSemicolon",
            System.Windows.Forms.Keys.OemQuotes => "OemQuotes",
            System.Windows.Forms.Keys.OemOpenBrackets => "OemOpenBrackets",
            System.Windows.Forms.Keys.OemCloseBrackets => "OemCloseBrackets",
            System.Windows.Forms.Keys.OemPipe => "OemPipe",
            System.Windows.Forms.Keys.Oemtilde => "Oemtilde",
            System.Windows.Forms.Keys.D0 => "0", System.Windows.Forms.Keys.D1 => "1",
            System.Windows.Forms.Keys.D2 => "2", System.Windows.Forms.Keys.D3 => "3",
            System.Windows.Forms.Keys.D4 => "4", System.Windows.Forms.Keys.D5 => "5",
            System.Windows.Forms.Keys.D6 => "6", System.Windows.Forms.Keys.D7 => "7",
            System.Windows.Forms.Keys.D8 => "8", System.Windows.Forms.Keys.D9 => "9",
            _ => ((System.Windows.Forms.Keys)vkCode >= System.Windows.Forms.Keys.A &&
                  (System.Windows.Forms.Keys)vkCode <= System.Windows.Forms.Keys.Z)
                ? ((char)('A' + (vkCode - (int)System.Windows.Forms.Keys.A))).ToString()
                : string.Empty
        };
    }

    public void ClearPressedKeys()
    {
        lock (_lock) { _pressedKeys.Clear(); }
    }

    public void Dispose()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
    }

    #region Win32 API
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn,
        IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode,
        IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);
    #endregion
}