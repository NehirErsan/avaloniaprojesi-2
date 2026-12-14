using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using AvaloniaProjesi.Models;

namespace AvaloniaProjesi.Services;

// Sağ paneldeki kategori dağılımının bir satırı
public class CategoryStat
{
    public string Name { get; set; } = "";
    public decimal Total { get; set; }
    public int Percent { get; set; }
    public IBrush Brush { get; set; } = Brushes.Gray;
    public string Text => Name + ": " + Subscription.FormatMoney(Total) + " (%" + Percent + ")";
}

public static class StatsService
{
    // Toplamlara sadece aktif abonelikler girer
    public static List<Subscription> Active(List<Subscription> all)
    {
        return all.Where(s => s.IsActive).ToList();
    }

    public static decimal MonthlyTotal(List<Subscription> all)
    {
        return Active(all).Sum(s => s.MonthlyCost);
    }

    // Yüzdeler "en büyük kalan" yöntemiyle yuvarlanır, böylece toplam her zaman tam %100 olur.
    // Örnek: 33,3 + 33,3 + 33,4 => önce 33 + 33 + 33 = 99, kalan 1 puan küsuratı en büyük olana verilir.
    public static List<CategoryStat> ByCategory(List<Subscription> all)
    {
        var groups = Active(all)
            .GroupBy(s => s.Category)
            .Select(g => new CategoryStat { Name = g.Key, Total = g.Sum(s => s.MonthlyCost), Brush = CategoryColors.Get(g.Key) })
            .OrderByDescending(c => c.Total)
            .ToList();

        decimal total = groups.Sum(c => c.Total);
        if (total == 0) return groups;

        var exact = groups.Select(c => (double)(c.Total / total * 100)).ToList();
        for (int i = 0; i < groups.Count; i++)
            groups[i].Percent = (int)Math.Floor(exact[i]);

        int missing = 100 - groups.Sum(c => c.Percent);
        var byRemainder = Enumerable.Range(0, groups.Count)
            .OrderByDescending(i => exact[i] - Math.Floor(exact[i]))
            .ToList();
        for (int k = 0; k < missing && k < byRemainder.Count; k++)
            groups[byRemainder[k]].Percent++;

        return groups;
    }

    // Önümüzdeki 7 gün içinde ödemesi olan aktif abonelikler
    public static List<Subscription> Upcoming(List<Subscription> all)
    {
        return Active(all).Where(s => s.DaysLeft <= 7).OrderBy(s => s.DaysLeft).ToList();
    }

    // Açılışta gösterilen hatırlatma
    public static string ReminderText(List<Subscription> all)
    {
        List<string> today = Active(all).Where(s => s.DaysLeft == 0).Select(s => s.Name).ToList();
        List<string> tomorrow = Active(all).Where(s => s.DaysLeft == 1).Select(s => s.Name).ToList();
        if (today.Count == 0 && tomorrow.Count == 0) return "";

        string text = "Hatırlatma:";
        if (today.Count > 0) text += " Bugün " + string.Join(", ", today) + " ödemesi var.";
        if (tomorrow.Count > 0) text += " Yarın " + string.Join(", ", tomorrow) + " ödemesi var.";
        return text;
    }

    // Tasarruf önerileri: yapay zekâ yok, basit if kuralları
    public static List<string> Insights(List<Subscription> all, decimal budget)
    {
        var tips = new List<string>();
        List<Subscription> active = Active(all);
        decimal total = MonthlyTotal(all);

        // 1) Bütçe kontrolü
        if (budget > 0 && total > budget)
            tips.Add("Aylık bütçeni " + Subscription.FormatMoney(total - budget) + " aştın.");
        else if (budget > 0 && total >= budget * 0.9m)
            tips.Add("Bütçenin %" + (int)Math.Round(total / budget * 100) + "'ini kullandın, yeni abonelik eklerken dikkat et.");

        // 2) Aynı kategoride çok abonelik
        foreach (var group in active.GroupBy(s => s.Category).Where(g => g.Count() >= 3))
            tips.Add(group.Key + " kategorisinde " + group.Count() + " aktif abonelik var. Hepsini kullanıyor musun?");

        // 3) Toplamın büyük kısmını tek abonelik tutuyorsa
        if (total > 0 && active.Count >= 2)
        {
            Subscription max = active.OrderByDescending(s => s.MonthlyCost).First();
            int share = (int)Math.Round(max.MonthlyCost / total * 100);
            if (share >= 30)
                tips.Add(max.Name + " tek başına aylık giderinin %" + share + "'i.");
        }

        // 4) Pahalı aylık abonelik için yıllık plan hatırlatması
        Subscription? monthly = active.Where(s => s.BillingPeriod == "Aylık" && s.Price >= 200)
                                      .OrderByDescending(s => s.Price).FirstOrDefault();
        if (monthly != null)
            tips.Add(monthly.Name + " için yılda " + Subscription.FormatMoney(monthly.Price * 12) + " ödüyorsun. Yıllık plan varsa fiyatını karşılaştır.");

        // 5) Duraklatılmış abonelikler
        int paused = all.Count(s => s.Status == "Duraklatıldı");
        if (paused > 0)
            tips.Add(paused + " abonelik duraklatılmış. Artık kullanmıyorsan iptal edildi olarak işaretle.");

        if (tips.Count == 0)
            tips.Add("Her şey yolunda görünüyor.");

        return tips.Take(4).ToList();
    }
}
