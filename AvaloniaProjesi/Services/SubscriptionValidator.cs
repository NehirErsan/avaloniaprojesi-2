using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using AvaloniaProjesi.Models;

namespace AvaloniaProjesi.Services;

public static class SubscriptionValidator
{
    // Hatalar alan adına göre döner: { "Name": "Platform adı boş olamaz." }
    // Böylece her hata kendi kutusunun altında gösterilebilir.
    // editingId: güncellemede kaydın kendi Id'si (aynı ad kontrolünde kendisini saymamak için)
    public static Dictionary<string, string> Validate(
        string? name, string? category, string? priceText, string? period,
        DateTime? startDate, string? status, string? paymentMethod, string? note,
        List<Subscription> all, Guid? editingId)
    {
        var errors = new Dictionary<string, string>();

        // Platform adı: zorunlu, en fazla 50 karakter, aynı ad iki kez olmasın
        if (string.IsNullOrWhiteSpace(name))
            errors["Name"] = "Platform adı boş olamaz.";
        else if (name.Trim().Length > 50)
            errors["Name"] = "Platform adı en fazla 50 karakter olabilir.";
        else if (all.Any(s => s.Id != editingId && string.Equals(s.Name, name.Trim(), StringComparison.CurrentCultureIgnoreCase)))
            errors["Name"] = "\"" + name.Trim() + "\" zaten kayıtlı.";

        // Kategori, dönem, durum: listeden seçilmeli
        if (string.IsNullOrWhiteSpace(category) || !Options.Categories.Contains(category))
            errors["Category"] = "Kategori seçin.";
        if (string.IsNullOrWhiteSpace(period) || !Options.Periods.Contains(period))
            errors["Period"] = "Ödeme dönemi seçin.";
        if (string.IsNullOrWhiteSpace(status) || !Options.Statuses.Contains(status))
            errors["Status"] = "Durum seçin.";

        // Ücret: zorunlu, sayı, pozitif, makul
        if (string.IsNullOrWhiteSpace(priceText))
            errors["Price"] = "Ücret boş olamaz.";
        else if (!TryParsePrice(priceText, out decimal price))
            errors["Price"] = "Ücret sayı olmalı (örnek: 99,90).";
        else if (price <= 0)
            errors["Price"] = "Ücret sıfırdan büyük olmalı.";
        else if (price > 100000)
            errors["Price"] = "Ücret en fazla 100.000 ₺ olabilir.";

        // Başlangıç tarihi: zorunlu, makul aralıkta
        if (startDate == null)
            errors["StartDate"] = "Başlangıç tarihini seçin.";
        else if (startDate.Value.Date > DateTime.Today.AddYears(1))
            errors["StartDate"] = "Başlangıç tarihi 1 yıldan daha ileri olamaz.";
        else if (startDate.Value.Year < 2000)
            errors["StartDate"] = "Başlangıç tarihi 2000 yılından önce olamaz.";

        // Ödeme yöntemi: isteğe bağlı ama kart numarası yazılmasın (güvenlik)
        if (!string.IsNullOrWhiteSpace(paymentMethod))
        {
            string digitsOnly = paymentMethod.Replace(" ", "").Replace("-", "");
            if (paymentMethod.Trim().Length > 40)
                errors["PaymentMethod"] = "Ödeme yöntemi en fazla 40 karakter olabilir.";
            else if (Regex.IsMatch(digitsOnly, @"\d{12,}"))
                errors["PaymentMethod"] = "Kart numarası yazmayın. Sadece \"Garanti kartı\" gibi bir ad yeterli.";
        }

        if (note != null && note.Trim().Length > 200)
            errors["Note"] = "Not en fazla 200 karakter olabilir.";

        return errors;
    }

    // "99,90" ve "99.90" ikisi de kabul edilir
    public static bool TryParsePrice(string text, out decimal price)
    {
        string cleaned = text.Trim().Replace("₺", "").Replace(" ", "").Replace(",", ".");
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out price);
    }

    // Doğrulamadan geçtikten sonra çağrılır
    public static decimal ParsePrice(string text)
    {
        TryParsePrice(text, out decimal price);
        return Math.Round(price, 2);
    }
}
