using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using AvaloniaProjesi.Models;

namespace AvaloniaProjesi.Services;

// Abonelikleri Excel'de açılabilen bir CSV dosyasına yazar
public static class CsvExportService
{
    public static string Export(List<Subscription> subscriptions)
    {
        string folder = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        string path = Path.Combine(folder, "SubGuard_abonelikler.csv");
        var tr = new CultureInfo("tr-TR");
        var sb = new StringBuilder();

        // Türkçe Excel noktalı virgülü sütun ayırıcı olarak kullanır
        sb.AppendLine("Platform;Kategori;Tutar;Dönem;Aylık karşılığı;Başlangıç;Sonraki ödeme;Durum;Ödeme yöntemi;Not");
        foreach (Subscription s in subscriptions)
        {
            sb.AppendLine(string.Join(";",
                Cell(s.Name),
                Cell(s.Category),
                s.Price.ToString("0.00", tr),
                Cell(s.BillingPeriod),
                s.MonthlyCost.ToString("0.00", tr),
                s.StartDate.ToString("dd.MM.yyyy"),
                s.IsActive ? s.NextPaymentDate.ToString("dd.MM.yyyy") : "",
                Cell(s.Status),
                Cell(s.PaymentMethod),
                Cell(s.Note)));
        }

        // UTF-8 BOM ile yazınca Excel Türkçe karakterleri doğru gösterir
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        return path;
    }

    // Hücrede ; " veya satır sonu varsa tırnak içine al
    private static string Cell(string value)
    {
        if (value.Contains(';') || value.Contains('"') || value.Contains('\n'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
