using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AvaloniaProjesi.Models;

namespace AvaloniaProjesi.Services;

public class JsonStorageService
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _options = new JsonSerializerOptions { WriteIndented = true };

    public string FilePath => _filePath;

    // Açılışta ne olduğunu kullanıcıya göstermek için
    public string LoadMessage { get; private set; } = "";

    public JsonStorageService()
    {
        string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SubGuard");

        Directory.CreateDirectory(folder); // klasör zaten varsa bir şey yapmaz
        _filePath = Path.Combine(folder, "subscriptions.json");
    }

    public List<Subscription> Load()
    {
        // Dosya yoksa çökmeden boş liste ile başla
        if (!File.Exists(_filePath))
        {
            LoadMessage = "Kayıt dosyası bulunamadı, boş liste ile başlandı.";
            return new List<Subscription>();
        }

        try
        {
            string json = File.ReadAllText(_filePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                LoadMessage = "Kayıt dosyası boş, boş liste ile başlandı.";
                return new List<Subscription>();
            }

            List<Subscription> list = JsonSerializer.Deserialize<List<Subscription>>(json, _options) ?? new List<Subscription>();

            // Eski sürümün dosyasında "Price" alanı yoktu (0 gelir). Veriyi silmeden yedekle, boş başla.
            if (list.Count > 0 && list.Exists(s => s.Price <= 0))
            {
                File.Copy(_filePath, _filePath + ".eski", true);
                LoadMessage = "Eski sürümden kalan kayıt dosyası subscriptions.json.eski olarak yedeklendi. Boş liste ile başlandı.";
                return new List<Subscription>();
            }

            LoadMessage = list.Count + " abonelik dosyadan yüklendi.";
            return list;
        }
        catch (JsonException)
        {
            // Bozuk dosyayı silmiyoruz, yedekleyip boş başlıyoruz
            File.Copy(_filePath, _filePath + ".bozuk", true);
            LoadMessage = "Kayıt dosyası bozuktu, subscriptions.json.bozuk olarak yedeklendi. Boş liste ile başlandı.";
            return new List<Subscription>();
        }
    }

    public void Save(List<Subscription> subscriptions)
    {
        string json = JsonSerializer.Serialize(subscriptions, _options);
        File.WriteAllText(_filePath, json);
    }
}
