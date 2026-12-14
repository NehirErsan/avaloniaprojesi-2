using System;
using System.Globalization;
using System.Text.Json.Serialization;
using Avalonia.Media;

namespace AvaloniaProjesi.Models;

public class Subscription
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";              // Netflix, Spotify...
    public string Category { get; set; } = "";          // Eğlence, Yazılım...
    public decimal Price { get; set; }                  // seçilen dönem için ödenen tutar (para için decimal)
    public string BillingPeriod { get; set; } = "Aylık"; // Aylık, 3 Aylık, 6 Aylık, Yıllık
    public DateTime StartDate { get; set; } = DateTime.Today; // ilk ödeme tarihi
    public string Status { get; set; } = "Aktif";       // Aktif, Duraklatıldı, İptal edildi
    public string PaymentMethod { get; set; } = "";     // örn. "Garanti kartı" (kart numarası değil)
    public string Note { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    private static readonly CultureInfo Tr = new CultureInfo("tr-TR");

    // ---- Aşağıdakiler hesaplanan değerler, JSON'a yazılmaz ----

    [JsonIgnore] public bool IsActive => Status == "Aktif";
    [JsonIgnore] public int PeriodMonths => Options.MonthsOf(BillingPeriod);

    // Yıllık 1.200 ₺ => aylık karşılığı 100 ₺. Toplamlar bununla hesaplanır.
    [JsonIgnore] public decimal MonthlyCost => Math.Round(Price / PeriodMonths, 2);

    // Bir sonraki ödeme: başlangıç tarihine dönem kadar ay ekleyerek bugünü geçene kadar ilerle.
    // AddMonths, 31 Ocak + 1 ay = 28/29 Şubat gibi kısa ayları kendisi düzeltir.
    [JsonIgnore]
    public DateTime NextPaymentDate
    {
        get
        {
            DateTime today = DateTime.Today;
            DateTime start = StartDate.Date;
            if (start >= today) return start;

            int step = 1;
            DateTime next = start.AddMonths(PeriodMonths);
            while (next < today)
            {
                step++;
                next = start.AddMonths(PeriodMonths * step); // her seferinde başlangıçtan hesapla, gün kaymasın
            }
            return next;
        }
    }

    [JsonIgnore] public int DaysLeft => (NextPaymentDate - DateTime.Today).Days;

    // ---- Ekranda gösterilen yazılar ----

    [JsonIgnore] public string PriceText => FormatMoney(Price) + " / " + Options.ShortOf(BillingPeriod);
    [JsonIgnore] public string DetailText => Category + " · " + BillingPeriod;
    [JsonIgnore] public string Initial => Name.Length > 0 ? Name.Substring(0, 1).ToUpper(Tr) : "?";
    [JsonIgnore] public IBrush CategoryBrush => CategoryColors.Get(Category);
    [JsonIgnore] public double RowOpacity => IsActive ? 1.0 : 0.6;

    [JsonIgnore]
    public string BadgeText
    {
        get
        {
            if (!IsActive) return Status;
            if (DaysLeft == 0) return "Bugün";
            if (DaysLeft == 1) return "Yarın";
            return DaysLeft + " gün";
        }
    }

    [JsonIgnore]
    public string ToolTipText
    {
        get
        {
            string text = Name + "\n" + Category + " · " + BillingPeriod + " · " + Status;
            if (IsActive)
                text += "\nSonraki ödeme: " + NextPaymentDate.ToString("d MMMM yyyy", Tr);
            if (PeriodMonths > 1)
                text += "\nAylık karşılığı: " + FormatMoney(MonthlyCost);
            if (PaymentMethod != "")
                text += "\nÖdeme yöntemi: " + PaymentMethod;
            return text;
        }
    }

    // Aciliyet seviyesi: bugün > 1-3 gün > 4-7 gün > daha sonra
    private string Level
    {
        get
        {
            if (!IsActive) return "pasif";
            if (DaysLeft == 0) return "bugun";
            if (DaysLeft <= 3) return "yakin";
            if (DaysLeft <= 7) return "hafta";
            return "sonra";
        }
    }

    // 7 gün içinde ödemesi olan aktif abonelik "yaklaşan" sayılır ve listede kırmızı görünür
    [JsonIgnore] public bool IsUrgent => IsActive && DaysLeft <= 7;

    // Rozet: yaklaşanlar kırmızı tonlarında (bugün en koyu), diğerleri gri
    [JsonIgnore]
    public IBrush BadgeBackground => Level switch
    {
        "bugun" => AppTheme.Pick("#C9473F", "#B3423B"),
        "yakin" => AppTheme.Pick("#F6D5D2", "#5A2A2D"),
        "hafta" => AppTheme.Pick("#FBE4E2", "#4A2A2C"),
        "pasif" => AppTheme.Pick("#ECEFF3", "#262E3E"),
        _ => AppTheme.Pick("#ECEFF3", "#2A3447")
    };

    [JsonIgnore]
    public IBrush BadgeForeground => Level switch
    {
        "bugun" => AppTheme.Pick("#FFFFFF", "#FFF1EF"),
        "yakin" => AppTheme.Pick("#9B2C24", "#F7C1BB"),
        "hafta" => AppTheme.Pick("#A63A32", "#F2B8B2"),
        "pasif" => AppTheme.Pick("#5F6878", "#98A2B2"),
        _ => AppTheme.Pick("#4E5868", "#C3CBD8")
    };

    // Satırın kendisi: yaklaşanlarda açık kırmızı zemin ve kırmızı çerçeve
    [JsonIgnore]
    public IBrush RowBackground => IsUrgent
        ? AppTheme.Pick("#FBE1DE", "#45252A")
        : Brushes.Transparent;

    [JsonIgnore]
    public IBrush RowBorder => IsUrgent
        ? AppTheme.Pick("#E3A39C", "#8A4249")
        : Brushes.Transparent;

    // İsim ve alt yazı: yaklaşanlarda kırmızı
    [JsonIgnore]
    public IBrush NameForeground => IsUrgent
        ? AppTheme.Pick("#A12D25", "#F7C1BB")
        : AppTheme.Pick("#2A3342", "#DCE1E8");

    [JsonIgnore]
    public IBrush DetailForeground => IsUrgent
        ? AppTheme.Pick("#B4524A", "#E9AEA8")
        : AppTheme.Pick("#5A6475", "#A9B2C0");

    [JsonIgnore]
    public FontWeight NameWeight => IsUrgent ? FontWeight.Bold : FontWeight.SemiBold;

    [JsonIgnore]
    public IBrush PriceForeground => IsUrgent
        ? AppTheme.Pick("#A63A32", "#F2B8B2")
        : AppTheme.Pick("#2A3342", "#DCE1E8");

    public static string FormatMoney(decimal amount)
    {
        return amount.ToString("N2", Tr) + " ₺";
    }
}
