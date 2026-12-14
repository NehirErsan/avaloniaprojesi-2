using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AvaloniaProjesi.Models;

namespace AvaloniaProjesi.Services;

public class SupabaseSettings
{
    public string Url { get; set; } = "";
    public string Key { get; set; } = "";
}

// Supabase ek özelliktir. Asıl kayıt yeri JSON dosyasıdır.
public class SupabaseService
{
    private readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    private readonly string _tableUrl = "";

    // C#'taki BillingPeriod -> tablodaki billing_period çevirisi
    private readonly JsonSerializerOptions _options = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public bool IsConfigured { get; }

    public SupabaseService()
    {
        string configPath = Path.Combine(AppContext.BaseDirectory, "supabase.json");
        if (!File.Exists(configPath))
            return; // ayar yoksa uygulama sadece JSON ile çalışır

        try
        {
            SupabaseSettings? settings = JsonSerializer.Deserialize<SupabaseSettings>(File.ReadAllText(configPath));
            if (settings == null || string.IsNullOrWhiteSpace(settings.Url) || string.IsNullOrWhiteSpace(settings.Key))
                return;

            _tableUrl = settings.Url.TrimEnd('/') + "/rest/v1/subscriptions";
            _http.DefaultRequestHeaders.Add("apikey", settings.Key);
            IsConfigured = true;
        }
        catch (JsonException)
        {
            // ayar dosyası hatalıysa bulut kapalı kalır
        }
    }

    // Ekleme ve güncelleme için tek metot: aynı id varsa günceller, yoksa ekler
    public async Task UpsertAsync(Subscription subscription)
    {
        if (!IsConfigured) return;

        string json = JsonSerializer.Serialize(subscription, _options);
        var request = new HttpRequestMessage(HttpMethod.Post, _tableUrl);
        request.Headers.TryAddWithoutValidation("Prefer", "resolution=merge-duplicates,return=minimal");
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        HttpResponseMessage response = await _http.SendAsync(request);
        await CheckResponse(response);
    }

    public async Task DeleteAsync(Guid id)
    {
        if (!IsConfigured) return;

        HttpResponseMessage response = await _http.DeleteAsync(_tableUrl + "?id=eq." + id);
        await CheckResponse(response);
    }

    public async Task<List<Subscription>> GetAllAsync()
    {
        if (!IsConfigured) return new List<Subscription>();

        HttpResponseMessage response = await _http.GetAsync(_tableUrl + "?select=*&order=created_at.desc");
        await CheckResponse(response);

        string json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<List<Subscription>>(json, _options) ?? new List<Subscription>();
    }

    private static async Task CheckResponse(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            string body = await response.Content.ReadAsStringAsync();
            throw new Exception("Supabase hatası " + (int)response.StatusCode + ": " + body);
        }
    }
}
