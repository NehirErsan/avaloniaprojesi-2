using System;
using System.IO;
using System.Text.Json;
using AvaloniaProjesi.Models;

namespace AvaloniaProjesi.Services;

// Bütçe ve karanlık mod tercihi settings.json dosyasında saklanır
public class SettingsService
{
    private readonly string _filePath;

    public SettingsService()
    {
        string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SubGuard");
        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "settings.json");
    }

    public AppSettings Load()
    {
        if (!File.Exists(_filePath))
            return new AppSettings();

        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_filePath)) ?? new AppSettings();
        }
        catch (JsonException)
        {
            return new AppSettings(); // ayar dosyası bozuksa varsayılanlarla devam
        }
    }

    public void Save(AppSettings settings)
    {
        string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }
}
