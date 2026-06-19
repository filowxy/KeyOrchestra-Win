namespace KeyOrchestra.App.Models;

/// <summary>
/// Defines how the global low-level keyboard hook reacts when a binding matches.
/// </summary>
public enum HookPriority
{
    /// <summary>
    /// Always trigger KeyOrchestra and consume matching key events.
    /// Windows and other applications will not receive the keys.
    /// </summary>
    High = 0,

    /// <summary>
    /// Skip known Windows system shortcuts and let them work.
    /// For everything else, trigger KeyOrchestra and consume the keys.
    /// </summary>
    Medium = 1,

    /// <summary>
    /// Never trigger KeyOrchestra bindings; always let Windows and other apps handle the keys.
    /// </summary>
    Low = 2
}
