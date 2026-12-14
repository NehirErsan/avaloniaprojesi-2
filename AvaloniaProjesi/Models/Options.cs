using System.Collections.Generic;
using Avalonia.Media;

namespace AvaloniaProjesi.Models;

// Formdaki açılır listelerin seçenekleri
public static class Options
{
    public static readonly List<string> Categories = new List<string>
    {
        "Eğlence", "Müzik", "Yazılım", "Bulut Depolama", "Spor", "Fatura", "Eğitim", "Diğer"
    };

    public static readonly List<string> Periods = new List<string> { "Aylık", "3 Aylık", "6 Aylık", "Yıllık" };

    public static readonly List<string> Statuses = new List<string> { "Aktif", "Duraklatıldı", "İptal edildi" };

    // Dönem kaç ay sürüyor?
    public static int MonthsOf(string period)
    {
        if (period == "3 Aylık") return 3;
        if (period == "6 Aylık") return 6;
        if (period == "Yıllık") return 12;
        return 1;
    }

    // Fiyatın yanında gösterilen kısa yazı: "229,99 ₺ / ay"
    public static string ShortOf(string period)
    {
        if (period == "3 Aylık") return "3 ay";
        if (period == "6 Aylık") return "6 ay";
        if (period == "Yıllık") return "yıl";
        return "ay";
    }
}

// Kodla üretilen renklerin açık/karanlık moda göre seçilmesi için
public static class AppTheme
{
    public static bool IsDark { get; set; }

    public static IBrush Pick(string lightHex, string darkHex)
    {
        return new SolidColorBrush(Color.Parse(IsDark ? darkHex : lightHex));
    }
}
