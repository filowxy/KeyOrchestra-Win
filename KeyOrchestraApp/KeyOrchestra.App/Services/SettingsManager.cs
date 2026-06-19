using System.Text.Json;
using System.IO;
using KeyOrchestra.App.Models;

namespace KeyOrchestra.App.Services;

/// <summary>
/// Handles JSON persistence for application settings and mode configurations.
/// Saves to %APPDATA%/KeyOrchestra/settings.json
/// </summary>
public class SettingsManager
{
    private static readonly string AppDataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "KeyOrchestra");

    private static readonly string SettingsFile = Path.Combine(AppDataDir, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsFile))
                return CreateDefault();

            var json = File.ReadAllText(SettingsFile);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            return settings ?? CreateDefault();
        }
        catch
        {
            return CreateDefault();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(AppDataDir);
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsFile, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to save settings: {ex.Message}");
        }
    }

    private static AppSettings CreateDefault()
    {
        return new AppSettings
        {
            Modes = new List<AppMode>
            {
                new()
                {
                    Id = "default",
                    Name = "Default",
                    Bindings = new List<KeyBinding>() // No preset bindings
                }
            }
        };
    }
}