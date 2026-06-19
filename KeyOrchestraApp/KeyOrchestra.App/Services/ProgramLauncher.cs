using System.Diagnostics;
using System.IO;
using KeyOrchestra.App.Models;

namespace KeyOrchestra.App.Services;

/// <summary>
/// Launches programs and opens URLs based on key binding configuration.
/// </summary>
public class ProgramLauncher
{
    /// <summary>
    /// Executes all actions defined in a key binding.
    /// </summary>
    public async Task ExecuteBinding(KeyBinding binding)
    {
        var tasks = new List<Task>();

        // Launch programs only for Program or Mixed bindings.
        if (binding.Type is BindingType.Program or BindingType.Mixed)
        {
            foreach (var program in binding.Programs)
            {
                if (!string.IsNullOrWhiteSpace(program))
                    tasks.Add(Task.Run(() => LaunchProgram(program)));
            }
        }

        // Open URL only for Url or Mixed bindings.
        if (binding.Type is BindingType.Url or BindingType.Mixed &&
            !string.IsNullOrWhiteSpace(binding.Url))
        {
            tasks.Add(Task.Run(() => LaunchUrl(binding.Url)));
        }

        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Launch a program by path or name.
    /// Supports full paths, relative paths, and common executable names.
    /// </summary>
    public void LaunchProgram(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true
                });
            }
            else
            {
                // Try to launch by name (e.g., "notepad", "cmd", "explorer")
                var psi = new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to launch program '{path}': {ex.Message}");
        }
    }

    /// <summary>
    /// Open a URL in the default browser.
    /// </summary>
    public void LaunchUrl(string url)
    {
        try
        {
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                url = "https://" + url;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to open URL '{url}': {ex.Message}");
        }
    }
}