namespace KeyOrchestra.App.Models;

public class AppSettings
{
    public bool ShowAnimation { get; set; } = true;
    public int AnimationDurationMs { get; set; } = 1200;
    public List<AppMode> Modes { get; set; } = new();
    public int CurrentModeIndex { get; set; } = 0;
    public double WindowLeft { get; set; } = double.NaN;
    public double WindowTop { get; set; } = double.NaN;
    public double WindowWidth { get; set; } = 640;
    public double WindowHeight { get; set; } = 480;

    // Sidebar configuration
    public bool SidebarExpanded { get; set; } = true;
    public bool SidebarAutoCollapse { get; set; } = true;
    public double SidebarWidth { get; set; } = 280;
    public double SidebarCollapsedWidth { get; set; } = 22;
    public double SidebarTop { get; set; } = double.NaN;
    public double SidebarHeight { get; set; } = double.NaN;

    // Keyboard hook priority
    public HookPriority HookPriority { get; set; } = HookPriority.Medium;

    // UI language
    public string Language { get; set; } = "zh";
}