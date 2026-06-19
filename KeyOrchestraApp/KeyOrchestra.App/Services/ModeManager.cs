using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using KeyOrchestra.App.Models;

namespace KeyOrchestra.App.Services;

/// <summary>
/// Manages modes and their key bindings. Notifies UI of changes via events.
/// </summary>
public class ModeManager : INotifyPropertyChanged
{
    private readonly SettingsManager _settingsManager;

    public ObservableCollection<AppMode> Modes { get; } = new();

    private int _currentModeIndex;
    public int CurrentModeIndex
    {
        get => _currentModeIndex;
        set
        {
            if (_currentModeIndex != value && value >= 0 && value < Modes.Count)
            {
                _currentModeIndex = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CurrentMode));
                ModeSwitched?.Invoke(CurrentMode);
            }
        }
    }

    public AppMode CurrentMode => Modes.Count > 0 && CurrentModeIndex < Modes.Count
        ? Modes[CurrentModeIndex]
        : new AppMode { Name = "No Mode" };

    public event Action<AppMode>? ModeSwitched;
    public event Action? BindingsChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    public ModeManager(SettingsManager settingsManager)
    {
        _settingsManager = settingsManager;
    }

    public void LoadFromSettings(AppSettings settings)
    {
        Modes.Clear();
        foreach (var mode in settings.Modes)
        {
            Modes.Add(mode);
        }
        if (Modes.Count == 0)
        {
            Modes.Add(new AppMode { Id = "default", Name = "Default" });
        }

        // Ensure legacy settings have stable IDs for debouncing and future features.
        foreach (var mode in Modes)
        {
            if (string.IsNullOrEmpty(mode.Id))
                mode.Id = Guid.NewGuid().ToString("N")[..8];
            foreach (var binding in mode.Bindings)
            {
                if (string.IsNullOrEmpty(binding.Id))
                    binding.Id = Guid.NewGuid().ToString("N");
                binding.Keys ??= new List<string>();
                binding.Programs ??= new List<string>();
                // Legacy "ProgramGroup" was merged into "Program". Reconcile
                // any type/value mismatches by looking at the actual data.
                var hasPrograms = binding.Programs.Any(p => !string.IsNullOrWhiteSpace(p));
                var hasUrl = !string.IsNullOrWhiteSpace(binding.Url);
                binding.Type = (hasPrograms, hasUrl) switch
                {
                    (true, true) => BindingType.Mixed,
                    (true, false) => BindingType.Program,
                    (false, true) => BindingType.Url,
                    _ => binding.Type
                };
            }
        }

        CurrentModeIndex = Math.Clamp(settings.CurrentModeIndex, 0, Modes.Count - 1);
    }

    public void SaveToSettings(AppSettings settings)
    {
        settings.Modes = Modes.ToList();
        settings.CurrentModeIndex = CurrentModeIndex;
    }

    public void SwitchMode(int index)
    {
        CurrentModeIndex = index;
    }

    public AppMode AddMode(string name)
    {
        var mode = new AppMode
        {
            Id = Guid.NewGuid().ToString("N")[..8],
            Name = name
        };
        Modes.Add(mode);
        CurrentModeIndex = Modes.Count - 1;
        NotifyBindingsChanged();
        return mode;
    }

    public void RemoveMode(int index)
    {
        if (Modes.Count <= 1) return;
        if (index < 0 || index >= Modes.Count) return;
        Modes.RemoveAt(index);
        if (CurrentModeIndex >= Modes.Count)
            CurrentModeIndex = Modes.Count - 1;
        else
            OnPropertyChanged(nameof(CurrentMode));
        NotifyBindingsChanged();
    }

    public void AddBinding(KeyBinding binding)
    {
        CurrentMode.Bindings.Add(binding);
        NotifyBindingsChanged();
    }

    public void RemoveBinding(int index)
    {
        if (index < 0 || index >= CurrentMode.Bindings.Count) return;
        CurrentMode.Bindings.RemoveAt(index);
        NotifyBindingsChanged();
    }

    public void UpdateBinding(int index, KeyBinding binding)
    {
        if (index < 0 || index >= CurrentMode.Bindings.Count) return;
        CurrentMode.Bindings[index] = binding;
        NotifyBindingsChanged();
    }

    public void NotifyBindingsChanged()
    {
        BindingsChanged?.Invoke();
        OnPropertyChanged(nameof(CurrentMode));
    }

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}