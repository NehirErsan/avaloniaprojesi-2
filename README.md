# SubGuard – Kişisel Abonelik ve Gider Yöneticisi

BPR213 Görsel Programlama I – Dönem Sonu Bireysel Projesi
Hazırlayan: [Adın Soyadın]

## Projenin konusu ve özeti

SubGuard, Netflix, Spotify, bulut depolama, spor salonu, internet faturası gibi düzenli ödemeleri tek bir yerde toplayan bir masaüstü uygulamasıdır.

**Kimin için, hangi ihtiyaç?** Birden fazla aboneliği olan ve "her ay bunlara toplam ne kadar ödüyorum, hangisinin ödemesi yaklaşıyor, bütçemi aşıyor muyum?" sorularına hızlıca cevap bulmak isteyen herkes için hazırlandı.

### Temel özellikler
- **Kayıt işlemleri:** Abonelik ekleme, listeleme, seçip ayrıntı görme (üzerine gelince özet), güncelleme ve onaylı silme. Silmeden sonra birkaç saniye **Geri al** seçeneği var.
- **Ödeme dönemi:** Aylık, 3 aylık, 6 aylık ve yıllık. Toplamlar her aboneliğin **aylık karşılığına** çevrilerek hesaplanır (yıllık 1.200 ₺ = aylık 100 ₺).
- **İlk ödeme tarihi:** Sonraki ödeme tarihi bu tarihten dönem dönem ilerleyerek hesaplanır. 31 çekmeyen aylarda ayın son günü kullanılır.
- **Durum:** Aktif, Duraklatıldı, İptal edildi. Sadece aktif abonelikler toplama ve hatırlatmalara girer, iptal edilenlerin geçmişi silinmeden kalır.
- **Ödeme yöntemi:** "Garanti kartı" gibi bir ad. Güvenlik için kart numarası yazılması engellenir.
- **Girdi doğrulama:** Her hata kendi alanının altında kırmızı yazıyla gösterilir. Kullanıcı alanı düzeltmeye başlayınca hata kaybolur.
- **Arama, filtre, sıralama:** Platform adına göre arama, kategori filtresi, durum filtresi, 4 farklı sıralama ve hepsini sıfırlayan "Temizle".
- **Yaklaşan ödemeler:** 7 gün içinde ödemesi olan aktif abonelikler listede **kırmızı** zeminle, adı da kırmızı ve kalın yazıyla gösterilir, bugün ödenecekler en koyu kırmızı rozetle işaretlenir. Listenin üstündeki kırmızı şerit kaç ödeme yaklaştığını ve toplam tutarı yazar. Uygulama açılınca bugün veya yarın ödemesi olanlar ayrıca hatırlatılır.
- **Bütçe:** Aylık bütçe limiti belirlenir. Kullanım çubuğu %90'da turuncu, aşılınca kırmızı olur.
- **Öneriler:** Kurallara (if) dayalı tasarruf ipuçları. Örnekler: bütçe aşımı, aynı kategoride 3+ abonelik, tek aboneliğin toplamın %30'undan fazlası olması, duraklatılmış abonelikler.
- **Kategori dağılımı:** Yüzdeler "en büyük kalan" yöntemiyle yuvarlanır, toplam her zaman tam %100 olur.
- **CSV dışa aktarma:** Tüm abonelikler masaüstüne Excel'de açılan `SubGuard_abonelikler.csv` dosyası olarak kaydedilir.
- **Görünüm:** Lacivert ve altın tema, hatırlanan **karanlık mod**, ikonlar, açıklama balonları (tooltip), boş liste mesajları.
- **İsteğe bağlı:** Supabase bulut yedeği.

### Kısa kullanım örneği
1. Formda platform adına `Netflix` yaz, kategori olarak **Eğlence** seç, ücrete `229,99` yaz, dönem olarak **Aylık**, ilk ödeme tarihi olarak ilk ödediğin günü seç ve **Ekle**'ye bas.
2. Kayıt listede görünür. Sağdaki rozet sonraki ödemeye kaç gün kaldığını gösterir.
3. Fiyat değişirse kaydı listeden seç. Form "Düzenle: Netflix" moduna geçer. Ücreti düzelt ve **Güncelle**'ye bas.
4. Aboneliği bıraktıysan silmek yerine durumunu **İptal edildi** yap. Toplamdan çıkar ama geçmişte kalır.

## Teknik bilgiler

| | |
|---|---|
| .NET SDK | [dotnet --version çıktısı] (proje `net8.0` hedefler, `RollForward=Major` ile .NET 9/10'da da çalışır) |
| Avalonia | 11.3.0 (Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter) |
| Ek paket | CommunityToolkit.Mvvm 8.4.0 (`ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`) |
| JSON | System.Text.Json (.NET ile birlikte gelir) |
| Mimari | MVVM |

### Önemli dosyalar
| Dosya | Görevi |
|---|---|
| `Models/Subscription.cs` | Abonelik verisi: Id (Guid), Name, Category, Price (decimal), BillingPeriod, StartDate, Status, PaymentMethod, Note, CreatedAt. Aylık karşılık, sonraki ödeme tarihi ve rozet hesapları da burada. |
| `Models/Options.cs` | Kategori, dönem ve durum seçenekleri; açık/karanlık moda göre renk seçimi |
| `Models/CategoryColors.cs` | Her kategorinin rengi |
| `Models/AppSettings.cs` | Bütçe ve karanlık mod tercihi |
| `Services/JsonStorageService.cs` | `subscriptions.json` dosyasını okur (`Load`) ve yazar (`Save`) |
| `Services/SettingsService.cs` | `settings.json` dosyasını okur ve yazar |
| `Services/SubscriptionValidator.cs` | Form doğrulama kuralları (alan → hata mesajı) |
| `Services/StatsService.cs` | Aylık toplam, kategori yüzdeleri, yaklaşan ödemeler, hatırlatma, öneriler |
| `Services/CsvExportService.cs` | CSV dışa aktarma |
| `Services/SupabaseService.cs` | İsteğe bağlı bulut yedeği (REST API, HttpClient) |
| `ViewModels/MainWindowViewModel.cs` | Ekranın tüm mantığı: komutlar, filtre, form, mesajlar |
| `Views/MainWindow.axaml` | Arayüz: solda liste, ortada form, sağda özet |
| `App.axaml` | Renkler (açık/karanlık), ikonlar ve buton stilleri |
| `supabase_kurulum.sql` | Supabase tablosu ve örnek veriler |

### Kayıtlar nereye kaydediliyor?
Kayıtlar `subscriptions.json`, tercihler `settings.json` dosyasına yazılır. Dosyalar `LocalApplicationData` altındaki `SubGuard` klasöründedir:
- macOS: `~/Library/Application Support/SubGuard/`
- Windows: `%LOCALAPPDATA%\SubGuard\`
- Linux: `~/.local/share/SubGuard/`

Uygulamanın sağ alt köşesindeki "Kayıtlar: subscriptions.json" yazısının üzerine gelince tam yol görünür.

### İlk açılışta veri nasıl yükleniyor?
- `MainWindowViewModel` oluşturulurken `JsonStorageService.Load()` çağrılır.
- `File.Exists()` ile kontrol edilir. Dosya **yoksa** boş liste ile başlanır, uygulama çökmez.
- Dosya **bozuksa** `subscriptions.json.bozuk` adıyla yedeklenir ve boş liste ile başlanır.
- Dosya **eski sürümden** kalmışsa `subscriptions.json.eski` olarak yedeklenir.
- Ekleme, güncelleme, silme ve geri alma işlemlerinin her birinden sonra `Save()` çağrılır.

### JSON ve Supabase birlikte nasıl çalışıyor?
- **Asıl kayıt JSON dosyasıdır.** Her işlem önce dosyaya yazılır, sonra Supabase'e gönderilir.
- İnternet yoksa veya Supabase hata verirse işlem yine yapılır ve kullanıcıya "buluta yazılamadı, bu bilgisayardaki kayıt tamam" mesajı gösterilir.
- Uygulama açılınca Supabase'deki kayıtlar **otomatik** alınır ("Supabase ile eşitle" butonu aynı işi elle yapar). Sadece bu bilgisayarda **olmayan** Id'ler eklenir, var olan kayıtların üzerine yazılmaz. Gelen kayıtlar JSON dosyasına da yazılır.
- Fiyatı 0 olan ya da dönemi/durumu tanımsız kayıtlar (eski tablo yapısı) alınmaz ve kullanıcı uyarılır.
- Supabase anahtarı `supabase.json` dosyasındadır ve `.gitignore` ile depoya girmez. Kullanmak için `supabase.example.json` dosyasını `supabase.json` adıyla kopyalayıp kendi bilgilerinizi yazın ve `supabase_kurulum.sql` dosyasını çalıştırın.
- **Sınır:** Bu ders projesinde kullanıcı girişi yoktur. Tablo, anahtarı bilen herkese açık bir RLS kuralıyla çalışır. Gerçek kullanımda Supabase Auth ile giriş eklenip her kullanıcının sadece kendi satırlarını görmesi sağlanmalıdır.

## Çalıştırma adımları

1. [.NET SDK 8 veya üstünü](https://dotnet.microsoft.com/download) kurun ve `dotnet --version` ile kontrol edin.
2. Depoyu indirin:
   ```bash
   git clone [depo-bağlantısı]
   cd avaloniaprojesi/AvaloniaProjesi
   ```
3. Uygulamayı çalıştırın (ilk seferde paketler otomatik indirilir):
   ```bash
   dotnet run
   ```
   Rider veya Visual Studio'da `AvaloniaProjesi/AvaloniaProjesi.csproj` dosyasını açıp Run demeniz yeterlidir.

## Manuel test senaryoları

| # | Ne yapılır | Beklenen sonuç |
|---|---|---|
| 1 | Ad boşken Ekle'ye basılır | Platform adı kutusunun altında "Platform adı boş olamaz." yazar, kayıt eklenmez |
| 2 | Ücrete `abc` yazılır | Ücret kutusunun altında "Ücret sayı olmalı" yazar |
| 3 | Ücrete `-50` veya `0` yazılır | "Ücret sıfırdan büyük olmalı" yazar |
| 4 | Ödeme yöntemine 16 haneli bir sayı yazılır | "Kart numarası yazmayın" uyarısı |
| 5 | Var olan bir adla ikinci kayıt eklenir | "zaten kayıtlı" uyarısı |
| 6 | Geçerli kayıt eklenir, uygulama kapatılıp açılır | Kayıt listede durur, `subscriptions.json` içinde görünür |
| 7 | Hiçbir kayıt seçili değilken | Güncelle ve Sil butonları görünmez, komutları da pasiftir |
| 8 | "Spotify" ve "Spotify Aile" eklenir, "aile" araması yapılıp kalan kayıt silinir | Sadece "Spotify Aile" silinir (silme Id ile yapılır) |
| 9 | Silme sonrası "Geri al"a basılır | Kayıt geri gelir ve dosyaya yazılır |
| 10 | Filtreler seçilip "Temizle"ye basılır | Tüm kayıtlar varsayılan sırayla geri gelir |
| 11 | Yıllık 1.200 ₺'lik abonelik eklenir | Aylık toplama 100 ₺ eklenir |
| 12 | Bir aboneliğin durumu "İptal edildi" yapılır | Toplamdan çıkar, kırmızı vurgusu kalkar, listede soluk görünür |
| 16 | Ödemesine 7 günden az kalan bir abonelik | Listede kırmızı zeminle görünür, üstteki kırmızı şeritte sayılır |
| 13 | Bütçe 1000 yazılıp kaydedilir (toplam daha yüksekken) | Çubuk kırmızı olur, önerilerde "bütçeni aştın" yazar |
| 14 | Karanlık mod açılıp uygulama yeniden başlatılır | Karanlık modda açılır |
| 15 | `subscriptions.json` silinip uygulama açılır | Boş liste ve "Kayıt dosyası bulunamadı" mesajı |
