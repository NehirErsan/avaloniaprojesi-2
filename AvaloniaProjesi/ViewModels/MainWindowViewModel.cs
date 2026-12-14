using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using AvaloniaProjesi.Models;
using AvaloniaProjesi.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaProjesi.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly JsonStorageService _storage = new JsonStorageService();
    private readonly SupabaseService _cloud = new SupabaseService();
    private readonly SettingsService _settingsService = new SettingsService();
    private readonly AppSettings _settings;
    private readonly bool _isStarting = true;

    // _all: tüm kayıtlar (kaynak). Filtered: ekranda görünen, filtrelenmiş ve sıralanmış liste.
    private readonly List<Subscription> _all;
    public ObservableCollection<Subscription> Filtered { get; } = new ObservableCollection<Subscription>();

    // Açılır listelerin seçenekleri
    public List<string> Categories => Options.Categories;
    public List<string> Periods => Options.Periods;
    public List<string> Statuses => Options.Statuses;
    public List<string> CategoryFilters { get; } = new List<string> { "Tüm kategoriler" };
    public List<string> StatusFilters { get; } = new List<string> { "Tüm durumlar" };
    public List<string> SortOptions { get; } = new List<string>
    {
        "Ödeme tarihi (yakın önce)", "Aylık tutar (yüksek önce)", "Ad (A-Z)", "Eklenme (yeni önce)"
    };

    public string FileName => "Kayıtlar: " + Path.GetFileName(_storage.FilePath);
    public string FilePath => _storage.FilePath;   // üzerine gelince tam yol görünür
    public bool CloudEnabled => _cloud.IsConfigured;
    public string TodayText => DateTime.Today.ToString("d MMMM yyyy, dddd", new CultureInfo("tr-TR"));

    // ---------- Arama, filtre, sıralama ----------
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string? _selectedCategoryFilter = "Tüm kategoriler";
    [ObservableProperty] private string? _selectedStatusFilter = "Tüm durumlar";
    [ObservableProperty] private string? _selectedSort = "Ödeme tarihi (yakın önce)";

    partial void OnSearchTextChanged(string value) => RefreshFilter();
    partial void OnSelectedCategoryFilterChanged(string? value) => RefreshFilter();
    partial void OnSelectedStatusFilterChanged(string? value) => RefreshFilter();
    partial void OnSelectedSortChanged(string? value) => RefreshFilter();

    public bool IsListEmpty => Filtered.Count == 0;
    public string EmptyText => _all.Count == 0
        ? "Henüz abonelik yok. Formu doldurup ilk aboneliğini ekle."
        : "Aramana veya filtrene uyan abonelik bulunamadı.";

    // ---------- Seçili kayıt (ekleme modu / düzenleme modu) ----------
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    [NotifyPropertyChangedFor(nameof(IsAdding))]
    [NotifyPropertyChangedFor(nameof(FormTitle))]
    [NotifyCanExecuteChangedFor(nameof(UpdateCommand))]
    [NotifyCanExecuteChangedFor(nameof(AskDeleteCommand))]
    private Subscription? _selectedSubscription;

    public bool IsEditing => SelectedSubscription != null;
    public bool IsAdding => SelectedSubscription == null;
    public string FormTitle => SelectedSubscription != null ? "Düzenle: " + SelectedSubscription.Name : "Yeni abonelik";

    // ---------- Form alanları (TextBox'lar string tutar, doğrulamada sayıya çevrilir) ----------
    [ObservableProperty] private string _formName = "";
    [ObservableProperty] private string? _formCategory;
    [ObservableProperty] private string _formPrice = "";
    [ObservableProperty] private string? _formPeriod = "Aylık";
    [ObservableProperty] private DateTime? _formStartDate = DateTime.Today;
    [ObservableProperty] private string? _formStatus = "Aktif";
    [ObservableProperty] private string _formPaymentMethod = "";
    [ObservableProperty] private string _formNote = "";

    // ---------- Satır içi hata mesajları (her alanın altında) ----------
    [ObservableProperty] private string _nameError = "";
    [ObservableProperty] private string _categoryError = "";
    [ObservableProperty] private string _priceError = "";
    [ObservableProperty] private string _periodError = "";
    [ObservableProperty] private string _startDateError = "";
    [ObservableProperty] private string _statusError = "";
    [ObservableProperty] private string _paymentMethodError = "";
    [ObservableProperty] private string _noteError = "";

    // Kullanıcı alanı düzeltmeye başlayınca o alanın hatası kaybolur
    partial void OnFormNameChanged(string value) => NameError = "";
    partial void OnFormCategoryChanged(string? value) => CategoryError = "";
    partial void OnFormPriceChanged(string value) => PriceError = "";
    partial void OnFormPeriodChanged(string? value) => PeriodError = "";
    partial void OnFormStartDateChanged(DateTime? value) => StartDateError = "";
    partial void OnFormStatusChanged(string? value) => StatusError = "";
    partial void OnFormPaymentMethodChanged(string value) => PaymentMethodError = "";
    partial void OnFormNoteChanged(string value) => NoteError = "";

    // ---------- Alt bardaki mesaj ----------
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private IBrush _statusForeground = Brushes.Gray;
    [ObservableProperty] private IBrush _statusBackground = Brushes.Transparent;
    [ObservableProperty] private bool _isDeleteConfirmVisible;
    [ObservableProperty] private bool _canUndo;
    private string _statusKind = "info";
    private int _messageVersion;          // eski mesajın zamanlayıcısı yeni mesajı silmesin diye
    private Subscription? _lastDeleted;   // "Geri al" için

    // ---------- Özet ----------
    [ObservableProperty] private string _monthlyTotalText = "";
    [ObservableProperty] private string _yearlyTotalText = "";
    [ObservableProperty] private string _activeCountText = "";
    [ObservableProperty] private string _mostExpensiveText = "";
    [ObservableProperty] private List<CategoryStat> _categoryStats = new List<CategoryStat>();
    [ObservableProperty] private List<string> _insights = new List<string>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoUpcoming))]
    [NotifyPropertyChangedFor(nameof(HasUpcoming))]
    [NotifyPropertyChangedFor(nameof(UpcomingText))]
    private List<Subscription> _upcoming = new List<Subscription>();
    public bool HasNoUpcoming => Upcoming.Count == 0;
    public bool HasUpcoming => Upcoming.Count > 0;
    public string UpcomingText => Upcoming.Count + " ödeme 7 gün içinde · " +
        Subscription.FormatMoney(Upcoming.Sum(s => s.Price));

    // ---------- Bütçe ----------
    [ObservableProperty] private string _budgetInput = "";
    [ObservableProperty] private string _budgetError = "";
    [ObservableProperty] private string _budgetText = "";
    [ObservableProperty] private double _budgetPercent;
    [ObservableProperty] private bool _hasBudget;
    [ObservableProperty] private IBrush _budgetBrush = Brushes.Gray;
    partial void OnBudgetInputChanged(string value) => BudgetError = "";

    // ---------- Karanlık mod ----------
    [ObservableProperty] private bool _isDarkMode;

    partial void OnIsDarkModeChanged(bool value)
    {
        AppTheme.IsDark = value;
        if (Application.Current != null)
            Application.Current.RequestedThemeVariant = value ? ThemeVariant.Dark : ThemeVariant.Light;
        ApplyStatusColors();

        if (_isStarting) return;

        _settings.IsDarkMode = value;   // tercih hatırlansın
        _settingsService.Save(_settings);

        // Rozet renkleri koddan geliyor, yeni temaya göre yeniden çizilsin
        Guid? id = SelectedSubscription?.Id;
        RefreshFilter();
        UpdateStats();
        if (id != null)
            SelectedSubscription = Filtered.FirstOrDefault(s => s.Id == id);
    }

    public MainWindowViewModel()
    {
        _settings = _settingsService.Load();
        CategoryFilters.AddRange(Options.Categories);
        StatusFilters.AddRange(Options.Statuses);

        _all = _storage.Load();   // açılışta JSON'dan oku
        IsDarkMode = _settings.IsDarkMode;
        BudgetInput = _settings.MonthlyBudget > 0 ? _settings.MonthlyBudget.ToString("0.##") : "";

        RefreshFilter();
        UpdateStats();
        ClearForm();
        _isStarting = false;

        // Bugün veya yarın ödeme varsa açılışta hatırlat
        string reminder = StatsService.ReminderText(_all);
        if (reminder != "")
            ShowMessage("warning", reminder, 0);
        else
            ShowInfo(_storage.LoadMessage);

        // Pencere açıldıktan hemen sonra Supabase'deki kayıtları otomatik al
        if (_cloud.IsConfigured)
            Dispatcher.UIThread.Post(() => _ = SyncFromCloudAsync(true));
    }

    // Listeden seçim değişince formu doldur (düzenleme moduna geç)
    partial void OnSelectedSubscriptionChanged(Subscription? value)
    {
        IsDeleteConfirmVisible = false;

        if (value == null)
        {
            ClearForm();
            return;
        }

        FormName = value.Name;
        FormCategory = value.Category;
        FormPrice = value.Price.ToString("0.00");
        FormPeriod = value.BillingPeriod;
        FormStartDate = value.StartDate;
        FormStatus = value.Status;
        FormPaymentMethod = value.PaymentMethod;
        FormNote = value.Note;
        ClearErrors();
    }

    private bool HasSelection() => SelectedSubscription != null;

    // ================= KOMUTLAR =================

    [RelayCommand]
    private async Task AddAsync()
    {
        if (IsEditing)
        {
            ShowError("Şu an bir kaydı düzenliyorsun. Yeni kayıt için önce 'Vazgeç'e bas.");
            return;
        }

        Dictionary<string, string> errors = ValidateForm(null);
        if (errors.Count > 0)
        {
            ShowErrors(errors);
            return;
        }

        var subscription = new Subscription();
        CopyFormTo(subscription);

        _all.Add(subscription);
        _storage.Save(_all);      // önce dosyaya yaz
        RefreshFilter();
        UpdateStats();
        ClearForm();

        string cloudInfo = await CloudUpsertAsync(subscription);   // sonra buluta
        ShowSuccess("\"" + subscription.Name + "\" eklendi." + cloudInfo);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task UpdateAsync()
    {
        if (SelectedSubscription == null)
        {
            ShowError("Güncellemek için önce listeden bir abonelik seçin.");
            return;
        }

        Guid id = SelectedSubscription.Id;
        Dictionary<string, string> errors = ValidateForm(id);
        if (errors.Count > 0)
        {
            ShowErrors(errors);
            return;
        }

        // Kaydı sıra numarasıyla değil Id ile ana listede buluyoruz
        Subscription subscription = _all.First(s => s.Id == id);
        CopyFormTo(subscription);

        _storage.Save(_all);
        RefreshFilter();
        UpdateStats();
        SelectedSubscription = Filtered.FirstOrDefault(s => s.Id == id);
        OnPropertyChanged(nameof(FormTitle));

        string cloudInfo = await CloudUpsertAsync(subscription);
        ShowSuccess("\"" + subscription.Name + "\" güncellendi." + cloudInfo);
    }

    // Düzenlemeden çık, ekleme moduna dön
    [RelayCommand]
    private void CancelEdit()
    {
        SelectedSubscription = null;
        ClearForm();
        ShowInfo("Düzenleme bırakıldı. Yeni abonelik ekleyebilirsin.");
    }

    [RelayCommand]
    private void ClearFormFields()
    {
        ClearForm();
        ShowInfo("Form temizlendi.");
    }

    // Sil butonu önce onay kutusunu açar
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void AskDelete()
    {
        if (SelectedSubscription == null)
        {
            ShowError("Silmek için önce listeden bir abonelik seçin.");
            return;
        }
        IsDeleteConfirmVisible = true;
    }

    [RelayCommand]
    private async Task ConfirmDeleteAsync()
    {
        IsDeleteConfirmVisible = false;
        if (SelectedSubscription == null)
        {
            ShowError("Silinecek kayıt seçili değil.");
            return;
        }

        // Filtre açıkken de doğru kayıt silinsin diye Id kullanıyoruz
        Guid id = SelectedSubscription.Id;
        Subscription deleted = _all.First(s => s.Id == id);
        _all.RemoveAll(s => s.Id == id);

        _storage.Save(_all);
        SelectedSubscription = null;
        RefreshFilter();
        UpdateStats();

        string cloudInfo = await CloudDeleteAsync(id);
        _lastDeleted = deleted;
        ShowMessage("success", "\"" + deleted.Name + "\" silindi." + cloudInfo, 6000, keepUndo: true);
        CanUndo = true;
    }

    [RelayCommand]
    private void CancelDelete()
    {
        IsDeleteConfirmVisible = false;
        ShowInfo("Silme iptal edildi.");
    }

    // Son silinen kaydı geri getirir (6 saniye içinde)
    [RelayCommand]
    private async Task UndoDeleteAsync()
    {
        if (_lastDeleted == null) return;

        Subscription restored = _lastDeleted;
        _lastDeleted = null;
        CanUndo = false;

        if (!_all.Any(s => s.Id == restored.Id))
            _all.Add(restored);

        _storage.Save(_all);
        RefreshFilter();
        UpdateStats();

        string cloudInfo = await CloudUpsertAsync(restored);
        ShowSuccess("\"" + restored.Name + "\" geri alındı." + cloudInfo);
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = "";
        SelectedCategoryFilter = "Tüm kategoriler";
        SelectedStatusFilter = "Tüm durumlar";
        SelectedSort = SortOptions[0];
        RefreshFilter();
        ShowInfo("Filtreler temizlendi, tüm abonelikler gösteriliyor (" + Filtered.Count + ").");
    }

    [RelayCommand]
    private void SaveBudget()
    {
        string text = BudgetInput.Trim();

        if (text == "")
        {
            _settings.MonthlyBudget = 0;
            _settingsService.Save(_settings);
            UpdateStats();
            ShowInfo("Bütçe limiti kaldırıldı.");
            return;
        }

        if (!SubscriptionValidator.TryParsePrice(text, out decimal budget))
        {
            BudgetError = "Bütçe sayı olmalı (örnek: 3000).";
            return;
        }
        if (budget <= 0 || budget > 1000000)
        {
            BudgetError = "Bütçe 0 ile 1.000.000 ₺ arasında olmalı.";
            return;
        }

        _settings.MonthlyBudget = Math.Round(budget, 2);
        _settingsService.Save(_settings);
        UpdateStats();
        ShowSuccess("Aylık bütçe " + Subscription.FormatMoney(_settings.MonthlyBudget) + " olarak kaydedildi.");
    }

    [RelayCommand]
    private void ExportCsv()
    {
        try
        {
            string path = CsvExportService.Export(_all);
            ShowMessage("success", "Tüm abonelikler CSV olarak kaydedildi: " + path, 6000);
        }
        catch (Exception ex)
        {
            ShowError("CSV dosyası yazılamadı: " + ex.Message);
        }
    }

    // "Supabase ile eşitle" butonu
    [RelayCommand]
    private Task SyncCloud() => SyncFromCloudAsync(false);

    // Supabase'de olup bu bilgisayarda olmayan kayıtları ekler (aynı Id varsa dokunmaz).
    // automatic = true: açılışta kendiliğinden çalışır.
    private async Task SyncFromCloudAsync(bool automatic)
    {
        if (!_cloud.IsConfigured)
        {
            ShowError("Supabase ayarı bulunamadı (supabase.json).");
            return;
        }

        if (!automatic)
            ShowMessage("info", "Supabase'den veriler alınıyor...", 0);

        try
        {
            List<Subscription> cloudList = await _cloud.GetAllAsync();
            int added = 0;
            int skipped = 0;

            foreach (Subscription s in cloudList)
            {
                // Fiyatı 0 olan veya dönemi/durumu tanımsız kayıt eski tablodan gelmiştir, alınmaz
                if (!IsValidCloudRecord(s))
                {
                    skipped++;
                    continue;
                }
                if (!_all.Any(x => x.Id == s.Id))
                {
                    _all.Add(s);
                    added++;
                }
            }

            if (added > 0)
            {
                _storage.Save(_all);   // gelen kayıtlar JSON'a da yazılır
                RefreshFilter();
                UpdateStats();
            }

            if (skipped > 0)
            {
                ShowMessage("warning", skipped + " kayıt Supabase'deki eski tablo yapısında olduğu için alınmadı. " +
                    "supabase_kurulum.sql dosyasını SQL Editor'da çalıştırıp uygulamayı yeniden aç.", 0);
                return;
            }

            string message = added > 0
                ? "Supabase'den " + added + " abonelik alındı."
                : "Supabase ile güncelsin.";
            string reminder = StatsService.ReminderText(_all);
            if (reminder != "")
                ShowMessage("warning", message + " " + reminder, 0);
            else
                ShowSuccess(message);
        }
        catch (Exception ex)
        {
            if (automatic)
                ShowMessage("warning", "Supabase'e bağlanılamadı, bu bilgisayardaki kayıtlar gösteriliyor.", 6000);
            else
                ShowError("Supabase'e bağlanılamadı: " + ex.Message);
        }
    }

    private static bool IsValidCloudRecord(Subscription s)
    {
        return s.Price > 0
            && !string.IsNullOrWhiteSpace(s.Name)
            && Options.Categories.Contains(s.Category)
            && Options.Periods.Contains(s.BillingPeriod)
            && Options.Statuses.Contains(s.Status)
            && s.StartDate.Year >= 2000;
    }

    // ================= YARDIMCI METOTLAR =================

    private Dictionary<string, string> ValidateForm(Guid? editingId)
    {
        return SubscriptionValidator.Validate(FormName, FormCategory, FormPrice, FormPeriod,
            FormStartDate, FormStatus, FormPaymentMethod, FormNote, _all, editingId);
    }

    // Doğrulamadan geçmiş form değerlerini kayda yazar (ekle ve güncelle ortak kullanır)
    private void CopyFormTo(Subscription s)
    {
        s.Name = FormName.Trim();
        s.Category = FormCategory!;
        s.Price = SubscriptionValidator.ParsePrice(FormPrice);
        s.BillingPeriod = FormPeriod!;
        s.StartDate = FormStartDate!.Value.Date;
        s.Status = FormStatus!;
        s.PaymentMethod = FormPaymentMethod.Trim();
        s.Note = FormNote.Trim();
    }

    private void ShowErrors(Dictionary<string, string> errors)
    {
        NameError = ErrorFor(errors, "Name");
        CategoryError = ErrorFor(errors, "Category");
        PriceError = ErrorFor(errors, "Price");
        PeriodError = ErrorFor(errors, "Period");
        StartDateError = ErrorFor(errors, "StartDate");
        StatusError = ErrorFor(errors, "Status");
        PaymentMethodError = ErrorFor(errors, "PaymentMethod");
        NoteError = ErrorFor(errors, "Note");
        ShowError(errors.Count == 1
            ? "Kaydedilmedi: " + errors.Values.First()
            : "Kaydedilmedi: " + errors.Count + " alanda hata var, kırmızı uyarıları düzelt.");
    }

    private static string ErrorFor(Dictionary<string, string> errors, string key)
    {
        return errors.ContainsKey(key) ? errors[key] : "";
    }

    private void ClearErrors()
    {
        NameError = CategoryError = PriceError = PeriodError = "";
        StartDateError = StatusError = PaymentMethodError = NoteError = "";
    }

    private void RefreshFilter()
    {
        string search = SearchText.Trim();
        string category = SelectedCategoryFilter ?? "Tüm kategoriler";
        string status = SelectedStatusFilter ?? "Tüm durumlar";

        IEnumerable<Subscription> query = _all.Where(s =>
            (search == "" || s.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)) &&
            (category == "Tüm kategoriler" || s.Category == category) &&
            (status == "Tüm durumlar" || s.Status == status));

        int sortIndex = SortOptions.IndexOf(SelectedSort ?? SortOptions[0]);
        if (sortIndex == 1)
            query = query.OrderByDescending(s => s.MonthlyCost);
        else if (sortIndex == 2)
            query = query.OrderBy(s => s.Name, StringComparer.Create(new CultureInfo("tr-TR"), true));
        else if (sortIndex == 3)
            query = query.OrderByDescending(s => s.CreatedAt);
        else
            query = query.OrderBy(s => s.IsActive ? 0 : 1).ThenBy(s => s.DaysLeft); // aktifler önce, ödemesi yakın olan üstte

        Filtered.Clear();
        foreach (Subscription s in query)
            Filtered.Add(s);

        OnPropertyChanged(nameof(IsListEmpty));
        OnPropertyChanged(nameof(EmptyText));
    }

    private void UpdateStats()
    {
        List<Subscription> active = StatsService.Active(_all);
        decimal total = StatsService.MonthlyTotal(_all);

        MonthlyTotalText = Subscription.FormatMoney(total);
        YearlyTotalText = Subscription.FormatMoney(total * 12);
        int passive = _all.Count - active.Count;
        ActiveCountText = active.Count + " aktif" + (passive > 0 ? " · " + passive + " pasif" : "");

        if (active.Count == 0)
        {
            MostExpensiveText = "";
        }
        else
        {
            Subscription max = active.OrderByDescending(s => s.MonthlyCost).First();
            MostExpensiveText = "En yüksek: " + max.Name + " (aylık " + Subscription.FormatMoney(max.MonthlyCost) + ")";
        }

        CategoryStats = StatsService.ByCategory(_all);
        Upcoming = StatsService.Upcoming(_all);
        Insights = StatsService.Insights(_all, _settings.MonthlyBudget);

        // Bütçe çubuğu: %90'a kadar altın, %90-100 turuncu, aşınca kırmızı
        decimal budget = _settings.MonthlyBudget;
        HasBudget = budget > 0;
        if (budget > 0)
        {
            double percent = (double)(total / budget * 100);
            BudgetPercent = Math.Min(100, percent);
            BudgetText = Subscription.FormatMoney(total) + " / " + Subscription.FormatMoney(budget) + " (%" + (int)Math.Round(percent) + ")";
            BudgetBrush = percent > 100 ? AppTheme.Pick("#C2574F", "#E3908A")
                        : percent >= 90 ? AppTheme.Pick("#C9873A", "#E3B06E")
                        : AppTheme.Pick("#C9A043", "#D8B66A");
        }
        else
        {
            BudgetPercent = 0;
            BudgetText = "Henüz bütçe belirlemedin.";
        }
    }

    private void ClearForm()
    {
        FormName = "";
        FormCategory = null;
        FormPrice = "";
        FormPeriod = "Aylık";
        FormStartDate = DateTime.Today;
        FormStatus = "Aktif";
        FormPaymentMethod = "";
        FormNote = "";
        ClearErrors();
    }

    private async Task<string> CloudUpsertAsync(Subscription subscription)
    {
        if (!_cloud.IsConfigured) return "";
        try
        {
            await _cloud.UpsertAsync(subscription);
            return " Buluta da yazıldı.";
        }
        catch (Exception)
        {
            return " (Buluta yazılamadı, bu bilgisayardaki kayıt tamam.)";
        }
    }

    private async Task<string> CloudDeleteAsync(Guid id)
    {
        if (!_cloud.IsConfigured) return "";
        try
        {
            await _cloud.DeleteAsync(id);
            return " Buluttan da silindi.";
        }
        catch (Exception)
        {
            return " (Buluttan silinemedi, bu bilgisayardaki kayıt silindi.)";
        }
    }

    // ---------- Mesajlar ----------
    // success: yeşil, 3 sn | info: gri, 3 sn | error: kırmızı, kalıcı | warning: sarı (hatırlatma), kalıcı

    private void ShowSuccess(string message) => ShowMessage("success", message, 3000);
    private void ShowInfo(string message) => ShowMessage("info", message, 3000);
    private void ShowError(string message) => ShowMessage("error", message, 0);

    private void ShowMessage(string kind, string message, int hideAfterMs, bool keepUndo = false)
    {
        if (!keepUndo) CanUndo = false;

        _statusKind = kind;
        StatusMessage = message;
        ApplyStatusColors();

        int version = ++_messageVersion;
        if (hideAfterMs > 0)
            _ = HideMessageLaterAsync(version, hideAfterMs);
    }

    private async Task HideMessageLaterAsync(int version, int delayMs)
    {
        await Task.Delay(delayMs);
        if (version == _messageVersion)   // bu arada yeni mesaj geldiyse ona dokunma
        {
            StatusMessage = "";
            CanUndo = false;
        }
    }

    private void ApplyStatusColors()
    {
        if (_statusKind == "success")
        {
            StatusBackground = AppTheme.Pick("#E5F3EC", "#213A33");
            StatusForeground = AppTheme.Pick("#2D6E52", "#A8DCC3");
        }
        else if (_statusKind == "error")
        {
            StatusBackground = AppTheme.Pick("#FBE4E2", "#4A2A2C");
            StatusForeground = AppTheme.Pick("#A63A32", "#F2B8B2");
        }
        else if (_statusKind == "warning")
        {
            StatusBackground = AppTheme.Pick("#FAF0D7", "#443B24");
            StatusForeground = AppTheme.Pick("#85600F", "#EBD39A");
        }
        else
        {
            StatusBackground = AppTheme.Pick("#ECEFF3", "#2A3447");
            StatusForeground = AppTheme.Pick("#4E5868", "#C3CBD8");
        }
    }
}
