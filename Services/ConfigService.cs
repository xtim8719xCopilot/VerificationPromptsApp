using System.Text.Json;
using VerificationPromptsApp.Models;

namespace VerificationPromptsApp.Services;

public class ConfigService
{
    private readonly string _configPath;

    public ConfigService()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "VerificationPromptsApp");
        _configPath = Path.Combine(dir, "config.json");
    }

    public AppSettings Load()
    {
        if (!File.Exists(_configPath))
            return new AppSettings();
        try
        {
            var json = File.ReadAllText(_configPath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_configPath)!);
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_configPath, json);
    }
}
