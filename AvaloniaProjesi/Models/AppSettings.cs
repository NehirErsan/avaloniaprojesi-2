namespace AvaloniaProjesi.Models;

// Kullanıcı tercihleri (settings.json dosyasında saklanır)
public class AppSettings
{
    public decimal MonthlyBudget { get; set; }   // 0 = bütçe belirlenmedi
    public bool IsDarkMode { get; set; }
}
