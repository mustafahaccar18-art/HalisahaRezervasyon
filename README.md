# Halısaha Rezervasyon Sistemi

**[Proje raporunu indir (PDF, 30 sayfa)](https://github.com/mustafahaccar18-art/HalisahaRezervasyon/releases/download/v1.2.0/Halisaha-Proje-Raporu.pdf)**

Halısaha işletmelerinin saha, müşteri ve maç kayıtlarını Windows üzerinden yönetmesini sağlayan C# WinForms dönem projesi. Rezervasyonlar SQLite veritabanında tutulur. DevExpress arayüzü, maç sayısını ve toplam rezervasyon tutarını gösterir ve geçmiş maçlardan müsait saat önerileri üretir.

## Kurulum paketi ve proje raporu

[Setup.exe](https://github.com/mustafahaccar18-art/HalisahaRezervasyon/releases/download/v1.2.0/Setup.exe) uygulamayı kaynak koddan derler. Kurulum için aşağıdaki .NET ve DevExpress bileşenleri gerekir. [Kurulum kılavuzu](docs/OKU-BENI.txt) ve [tüm dosyaları içeren ZIP](https://github.com/mustafahaccar18-art/HalisahaRezervasyon/releases/download/v1.2.0/Halisaha-Teslim.zip) birlikte kullanılabilir.

Teslim ZIP’inde [15 slaytlık PowerPoint sunumu](docs/Halisaha-Sunumu.pptx) da yer alır. [30 sayfalık PDF raporu](docs/Halisaha-Proje-Raporu.pdf), [Word raporu](docs/Halisaha-Proje-Raporu.docx) ve [örnek maç raporu](docs/Ornek-Rapor.pdf) herkese açık sürümlerdir. [Diyagramlar](docs/) klasöründe Gantt çizelgesi, beş UML diyagramı ve ER şeması bulunur.

## Sürüm 1.2.0

- **Yükseltme öncesi** uygulamanın tüm pencerelerini kapatın ve %LOCALAPPDATA%\HalisahaRezervasyon klasörünü yedekleyin. İlk açılışta SQLite şeması 11’e yükselir. Eski uygulama bu yeni veritabanını açamaz.
- **Kurulum** x64 .NET SDK, .NET Framework 4.8 Developer Pack ve projede başvurulan DevExpress dosyalarını kontrol eder. Bu bilgisayarda geçici hedefe kurulum tamamlandı. [Temiz Windows Server 2022 testi](https://github.com/mustafahaccar18-art/HalisahaRezervasyon/actions/workflows/windows.yml) DevExpress yokken kurulumun eksikleri bildirdiğini doğrular. Tam kurulum için DevExpress gerekir.
- **Veritabanı** dokuz tablo içerir. SahaKesintileri, bakım ve hizmet dışı dönemlerini kaydeder. TestOdemeleri, müşterinin onayladığı maç ve abonelik işlemlerinin tutar ve zamanını saklar. Kart verisi saklamaz. Yönetici tarafından ücretsiz tanımlanan paketler ödeme oluşturmaz. Maç iptalinde ödeme satırı kalır, maç bağlantısı boşalır. Banka tahsilatı veya iade yapılmaz.
- **Yönetim** için TakvimService maçları saha ve tarihe göre ayırır. DashboardService yoğun saatleri, IstatistikService aylık maç tutarlarını ve dolulukları hesaplar. Grafikler tam ay kapasitesini kullanır. Talep modeli ise kayıtlı kesintilerin çakıştığı saatleri eğitime katmaz.

## Kurulum ve çalıştırma

1. Windows'a **.NET Framework 4.8 çalışma zamanı ve Developer Pack** ile güncel bir .NET SDK veya Visual Studio'nun **.NET masaüstü geliştirme** iş yükünü kurun.
2. **DevExpress WinForms ve Office File API 26.1** bileşenlerini uygun lisansla kurun. Proje ve derleme DevExpress **26.1.5** ile doğrulandı. Varsayılan DLL dizini `C:\Program Files\DevExpress 26.1\Components\Bin\Framework`.
3. Çözüm kökünde şu komutları çalıştırın veya `HalisahaRezervasyon.sln` dosyasını Visual Studio'da açıp F5'e basın.

```powershell
dotnet restore HalisahaRezervasyon.sln
dotnet build HalisahaRezervasyon.sln --configuration Release
.\HalisahaRezervasyon\bin\Release\net48\HalisahaRezervasyon.exe
```

DevExpress farklı bir dizine kuruluysa derleme komutuna `"-p:DevExpressDir=D:\DevExpress\Bin\Framework"` ekleyin. Derleme çıktısını başka bir makineye taşırken lisans koşullarına uygun olarak tüm çıktı klasörünü, özellikle SQLite'ın `x86` ve `x64` alt dizinlerini birlikte taşıyın.

DevExpress değerlendirme lisansıyla derleme sırasında `DX1000` lisans uyarısı görülebilir. Değerlendirme sürümüyle üretilen derleme çıktıları dağıtılamaz.

SQLite sunucusu kurmanız gerekmez. Uygulama `%LOCALAPPDATA%\HalisahaRezervasyon\halisaha.db` dosyasını kullanır. Yeni kurulumda 3 saha ve yönetici hesabı oluşturulur. Bu sürüm, önceki sürümlerin tanımlanabilen örnek müşterilerini, demo müşteri hesabını ve bunlara bağlı rezervasyonları temizler. Kullanıcı tarafından oluşturulan hesaplar ve rezervasyonlar korunur. Temizlikten önceki SQLite yedeği aynı klasör altındaki `yedekler\halisaha-ornek-veri-oncesi-*.db` dosyasında bulunur.

## Giriş ve kullanım

Giriş ekranında İstanbul manzaralı halı saha çizimi bulunur. Ay ve güneş düğmesi temayı değiştirir ve tercih sonraki açılışta korunur. Müşteri girişi için **Ad Soyad** ve **Şifre** alanlarını doldurup **Giriş yap** düğmesine basın. Yönetici için **Yönetici girişi** seçeneğini kullanın. Yönetici adı otomatik gelir. Yeni kurulumda ilk açılışta yönetici parolasını iki kez girip kaydedin. Mevcut kurulumlarda kayıtlı parolanız geçerlidir. Müşteri ve yönetici olarak sonraki değişiklikler için üst çubuktan **Parolayı değiştir** düğmesini kullanın.

Müşteriler kendi hesaplarını oluşturur. **Hesap oluştur** ekranında ad soyad, geçerli bir Türkiye telefon numarası ve şifre zorunludur. +90 ile girilen numaralar 0 ile başlayan ulusal biçimde saklanır. Aynı isimle yeni bir hesap açmak için farklı bir Türkiye telefon numarası girin. Aynı ad ve soyadla birden fazla hesap varsa başarısız girişten sonra telefon alanı açılır. Kendi kayıtlı numaranızı girin. Telefonu kayıtlı olmayan eski müşteri bu alanı boş bırakır. Eski hesaplar mevcut parolaları ve profillerindeki isimle giriş yapabilir. Kayıt sırasında en az 8 karakterli parola kullanılır. SQLite her hesabın ayrı rastgele tuzunu ve PBKDF2-SHA256 parola özetini saklar. [Microsoft .NET Framework kriptografi API'si](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.rfc2898derivebytes.-ctor?view=netframework-4.8)

### Müşteri parolasını değiştirme ve kurtarma

**Parolayı değiştir** ekranında mevcut parolanızı girin. Yeni parolanızı iki kez yazıp kaydedin. Yeni parola 8–128 karakter uzunluğunda olmalı ve mevcut paroladan farklı olmalıdır.

1. Giriş ekranında **Admin ile iletişim** seçeneğini açın. Adınızı ve soyadınızı girin. Aynı isimde birden fazla hesap varsa kayıtlı telefonunuzu da girin.
2. **Mesajı gönder** düğmesi, eşleşen müşteri hesabı için “Şifremi unuttum. Geçici şifre rica ediyorum.” talebini kaydeder. Aynı hesap için tek açık talep tutulur. Talep mevcut parolayı değiştirmez.
3. Yönetici üst çubuktaki **Bildirimler** düğmesinde bekleyen şifre talepleriyle okunmamış rezervasyon bildirimlerinin toplamını görür. Kutu ve sayaç yaklaşık 5 saniyede bir güncellenir. Kutuyu açmak talepleri kapatmaz. Talepler **Müşteri Yönetimi** listesinin başında da görünür.
4. Yönetici talebin yanındaki **Kayıtlı telefon** numarasını arar. Numara **Geçici şifre ver** penceresinde de görünür. Kimliğini doğruladıktan sonra geçici şifreyi müşteriye iletir. Telefonu olmayan eski müşterilerin kimliğini şahsen doğrular. Uygulama otomatik arama yapmaz. Şifre oluşturulunca talep kapanır. **Talebi kapat** seçeneği ise parolayı değiştirmeden talebi kaldırır.
5. Müşteri 30 dakika içinde geçici şifresiyle giriş yapıp kendi yeni parolasını belirler.

Mesajlar aynı yerel SQLite veritabanını kullanan uygulama oturumlarında görünür. İnternet bağlantısı veya gönderici hesabı gerekmez. Ayrı bilgisayarlardaki bağımsız veritabanları arasında iletim yapılmaz.

### Yönetici rezervasyon bildirimleri

Müşteri rezervasyon yaptığında, maçını taşıdığında veya iptal ettiğinde **Bildirimler → Rezervasyonlar** listesine yeni bir satır eklenir. Saat değişikliklerinde önceki ve yeni tarih ile saat birlikte gösterilir. İptal edilen maçın bilgileri geçmişte kalır. Yönetici işlemleri ve başarısız denemeler bildirim oluşturmaz.

**Okundu işaretle** listedeki rezervasyon bildirimlerini okundu olarak işaretler. Şifre talepleri açık kalır. Bu özellik aynı SQLite veritabanını kullanan oturumlarda çalışır. Güncellemeden önceki maçlar için geriye dönük bildirim üretilmez.

| Rol | Ekranlar ve işlemler |
| --- | --- |
| Admin | **Genel Bakış**, **Rezervasyonlar**, **Saha Yönetimi**, **Müşteri Yönetimi**, **Yapay Zeka Asistanı**, **Maç Takvimi**, **Grafikler**. Rezervasyonlar ekranı yaklaşan ve devam eden maçlarla açılır. Bitiş saatinde maç otomatik olarak **Tamamlananlar** listesine geçer. **Tüm maçlar** geçmişi de gösterir. Genel Bakış toplam rezervasyon tutarı geçmiş maçları da içerir. Yönetici tüm rezervasyonları yönetebilir, saha ekleyebilir, tarife ve müşteri kaydı güncelleyebilir. |
| Müşteri | **Saha rezervasyonu** ekranında müsait saat seçer. **Rezervasyonlarım** sayfasında kendi kayıtlarını görüntüler, süresi uygunsa iptal eder veya başka saate taşır. **Yapay Zeka Asistanı** üzerinden soru sorar ve müsait saat önerileri alır. |

### Maç takvimi ve grafikler

Yönetici, **Maç Takvimi** ekranında günlük veya haftalık programı açabilir, tek saha seçebilir ve **Yenile** ile güncel maçları görebilir. DevExpress SchedulerControl üzerindeki maçlar yalnızca görüntülenir. Saat veya saha değişikliği için **Rezervasyonlar** ekranını kullanın.

**Grafikler** ekranındaki iki DevExpress ChartControl, seçilen ay ile önceki beş ayın rezervasyon tutarlarını ve seçilen ayda aktif sahaların doluluk oranlarını gösterir. Doluluk, ayrılan saatlerin ayın gün sayısı × 24 saate bölünmesiyle hesaplanır. Askıdaki maçlar takvim ve grafiklerin dışında kalır. Tutarlar test rezervasyonlarına aittir.

### Genel bakış

Yönetici özet kartları askıdaki maçlar hariç kayıtlı maçların sayısını ve toplam rezervasyon tutarını, aktif saha sayısını ve en çok tercih edilen başlangıç saat dilimini gösterir. Alt bölümde yaklaşan maçlar ve son 30 günün en yoğun saatleri bulunur. Tablolarda arama, otomatik sütun genişliği ve özet alt satırı bulunur. Admin, bir satıra tıklayarak düzenleme formunu doldurabilir. Bir müşteri hesabına veya rezervasyona bağlı kayıt silinmeye karşı korunur.

**Çıkış Yap (Oturumu Kapat)** oturumu sonlandırıp giriş ekranına döner. Aynı uygulama içinde başka bir hesapla yeniden giriş yapılabilir.

### Abonelik satın alma ve yönetim

Müşteri **Aboneliğim** ekranında aylık (150 TL), üç aylık (400 TL) veya yıllık (1.200 TL) paketi seçer. **Test ödemesine geç**, **Test kartını yükle** ve **Test ödemesini onayla** adımlarından sonra paket etkinleşir. Geri dönmek aboneliği değiştirmez. Gerçek ödeme, kart kaydı veya otomatik yenileme yoktur. Paket fiyatları `Services/AbonelikService.cs` içindeki deneme tarifesidir.

- Başlangıç ve bitiş yerel saatle gösterilir. Erken yenilemede seçilen takvim ayları kalan sürenin sonuna eklenir. Paket bilgisi en son eklenen süreyi gösterir.
- Yeni rezervasyonlarda ödeme anında geçerli abonelik, ekipman dahil toplamı %15 düşürür. Süre dolunca standart ücret geri gelir. Önceden kaydedilmiş maçların tutarı değişmez.
- Yönetici **Müşteri Yönetimi** ekranında kayıtlı bir müşteri seçip **Aboneliği yönet** ile paket tanımlar, uzatır veya onay vererek hemen sonlandırır. Yönetici tanımı ücretsizdir. Başarılı değişiklikler müşterinin bildirim kutusuna düşer.
- SQLite şeması 10. sürüme geçerken `Musteriler` tablosuna AboneBaslangicUtc, AboneBitisUtc, PaketAy ve AboneSurum alanları eklenir. Önceki süresiz aboneler haklarını korur. Süresiz üyeliği süreliye çevirmek için yönetici önce mevcut üyeliği sonlandırır. Abonelik alanları ve sınıfları için [ER diyagramını](docs/ER-Diyagrami.png) ve [UML sınıf diyagramını](docs/UML-Sinif-Diyagrami.png) inceleyebilirsiniz.

### Müşteri test ödemesi

Müsait bir saat seçtikten sonra **Ödemeye geç**, **Test kartını yükle** ve **Test ödemesini onayla** adımlarını izleyin. Kart sahibi, maskeli kart numarası, son kullanma tarihi ve güvenlik kodu yalnızca sabit demo değerleridir. Gerçek kart girişi, sağlayıcı bağlantısı veya tahsilat yoktur. Kart bilgileri saklanmaz. Ödeme ekranından dönmek rezervasyon oluşturmaz. Kaydetme anında SQLite aynı saha ve saat aralığındaki çakışmayı tekrar engeller.

### İptal ve saat değişikliği

**Rezervasyonlarım** ekranında kaydı seçin. Maçın başlangıcına en az 2 saat varken **İptal et** veya **Başka saate taşı** işlemi yapılabilir. Tarih ve başlangıç saati değişirken saha, süre, ekipman ve kayıtlı ücret korunur. Başarılı taşımada eski saat açılır ve yeni saat dolar. Müsaitlik ve 2 saat sınırı kayıt anında da denetlenir. Admin mevcut yönetim yetkilerini korur.

### Saat ve ücret kuralları

- Her yeni maç tam saatte başlar ve tam 60 dakika sürer. Günün son aralığı 23.00–24.00'tür. Yönetici başlangıç saatini seçer, bitiş otomatik hesaplanır. Eski kayıtlar ve ücretleri korunur. Süresi farklı eski maçları yönetici bir saatlik yeni aralığa taşıyabilir.
- Aynı saha ve tarihte örtüşen süreler ekleme ve güncelleme sırasında SQLite tetikleyicileriyle reddedilir. Biri bittiği anda diğeri başlayabilir.
- Saha ücreti süreye göre hesaplanır. Kapalı sahanın 18.00 ve sonrasına denk gelen süresi için saat başına 150 TL aydınlatma bedeli eklenir.
- Krampon 100 TL/adet ve eldiven 50 TL/adet tutarındadır. Her ekipman için 0–99 adet seçilebilir. Abone müşterinin ekipman dahil toplamına %15 indirim uygulanır. Örneğin saatlik bedeli 1.200 TL olan kapalı sahanın 18.00–19.00 aralığı, bir krampon, bir eldiven ve abonelikle 1.275,00 TL tutar.
- **Toplam rezervasyon tutarı** askıdaki maçları hariç tutar. Abonelik veya saha ücreti değiştiğinde kayıtlı maçların bedeli korunur. Müşterinin saat değişikliği de mevcut bedeli korur. Yönetici rezervasyonu düzenleyip kaydettiğinde güncel ücret uygulanır.
- **Yönetici fiyat ön izlemesi** seçim değiştiğinde, Rezervasyonlar sayfasına dönüldüğünde ve sayfa açıkken beş saniyede bir güncel tarifeyi ve aboneliği kontrol eder. Örneğin 1.600 TL tutarındaki maç, abonelik başladığında 1.360 TL görünür. Kayıt sırasında fiyat ön izlemeden farklıysa işlem durur. Yeni tutarı kontrol edip yeniden kaydedin.

### Yerel soru-cevap ve saha önerileri

Yapay Zeka Asistanı varsayılan olarak **Yerel asistan** ile açılır ve API anahtarı istemez. Müsaitlik, saha fiyatları ve kayıtlı rezervasyon özetleri SQLite verilerinden alınır. İptal, ekipman, ödeme ve hesap işlemleri hakkında da soru sorabilirsiniz. Örnekler arasında “Yarın 19:00 müsait mi?” ve “Saati nasıl değiştiririm?” bulunur. Öneri listesi sohbetten bağımsız olarak belirli bir tarih için müsait dilimleri gösterir.

ML.NET 4.0.2 yerel olarak çalışır ve 64 bit Windows gerektirir. Son 90 tam günde en az 7 farklı maç günü, 20 dolu dilim ve boş dilim varsa lojistik regresyon saha, gün, saat ve saha-saat ilişkisini öğrenir. Askıdaki maçlar ve müşteri bilgileri eğitime girmez. Her aktif sahada ilk maçtan sonraki kayıtsız dilimler boş varsayılır. Geçmiş bakım günleri ayrıca izlenmediğinden bu bir tahmindir. Model bellekte tutulur ve eğitim verisi değişince yeniden eğitilir. Yetersiz veride haftanın günü ve genel saat oranlarını birleştiren istatistiksel hesap kullanılır.

Öneriler 09.00–23.00 arasındaki birer saatlik dilimleri tarar ve seçilen tarihte dolu olan veya geçmiş saatleri eler. Sonuçlar tahmini doluluk, saha bedeli ve saate göre sıralanır. Geçmiş kayıt yoksa model eşit başlangıç tahminiyle müsait seçenekleri bedel ve saate göre sunar. Öneri tablosundaki bedel saha ve aydınlatma ücretini içerir. Müşteri indirimi ve ekipman rezervasyon formunda hesaplanır.

### İsteğe bağlı OpenAI ve Gemini asistanı

`%LOCALAPPDATA%\HalisahaRezervasyon\assistant.local.ini` adlı UTF-8 dosyayı oluşturun. Kullanacağınız sağlayıcının anahtarını ve hesabınızın erişebildiği model adını doldurun. Gemini model alanına `models/` öneki olmadan model adını girin.

```ini
OPENAI_API_KEY=
OPENAI_MODEL=
GEMINI_API_KEY=
GEMINI_MODEL=
```

Yapılandırılmış sağlayıcılar **Yapay Zeka Asistanı** ekranında seçilebilir. Soru yazıp **Gönder** düğmesine basın. `HttpClient` soruyu HTTPS üzerinden seçilen sağlayıcıya gönderir. SQLite kayıtları otomatik olarak çevrimiçi isteklere eklenmez. Yerel öneriler internet ve API anahtarı olmadan çalışır. [OpenAI Responses API](https://developers.openai.com/api/reference/resources/responses/methods/create) · [Gemini generateContent API](https://ai.google.dev/api/generate-content)

“Rezervasyonlarım neler?” sorusu, saati geçmiş olsa bile hâlâ askıda olan tüm maçları ve en yakın gelecek maçı gösterir. “Askıdaki maçlar” yazarak yalnızca bekleyen kayıtları görebilirsiniz.

## Saha arızası ve müşteri bildirimi

**Saha Yönetimi** ekranındaki tür (üstü açık veya üstü kapalı) oluşturma sırasında seçilir ve sabit kalır. Sürüm 5 güncellemesinde eski sahaların türü korunur ve ilk hizmet durumu Aktif olur.

1. Sahayı seçin, durumunu **Bakımda** veya **Hizmet dışı** yapın ve **Güncelle** düğmesine basın. Henüz bitmemiş maç varsa onay ekranında sayı ve ilk altı maç gösterilir. Onaydan sonra yeni rezervasyon ve o sahaya saat taşıma engellenir.
2. Etkilenen maçlar **Rezervasyonlar → Askıdakiler** listesine geçer. Genel Bakış toplamlarına ve önerilere katılmaz. Müşteri kendi kaydını **Rezervasyonlarım** ekranında görür.
3. Müşteriyle anlaştıktan sonra kaydı seçip aktif bir saha, ileri tarih ve uygun saatle **Güncelle** düğmesine basın. Yeni tarife üzerinden hesaplanan tutarı ön izlemeden kontrol edin. Alternatif olarak **İptal et** ile kaydı onay vererek kaldırabilirsiniz.
4. Sahayı tekrar **Aktif** yaptığınızda başlangıcı henüz gelmemiş askıdaki maçlar yeniden geçerli olur. Başlangıcı geçmiş askıdaki maçlar yönetici çözümünü bekler.
5. Uygulama, değişiklik ve bildirimleri aynı SQLite işlemiyle kaydeder. Müşteri kendi **Bildirimler** kutusunu açabilir. Açık oturum yaklaşık 10 saniyede bir kontrol yapar. Oturum kapalıysa mesajlar sonraki girişte görünür. Bu işlev aynı yerel veritabanını kullanan oturumlar içindir. Maç bildirimleri için SMS, e-posta veya otomatik iade bağlantısı yoktur.

## Mimari ve OOP yönergesi

| Alan | Uygulama |
| --- | --- |
| Entities | `BaseEntity` kimlik ve oluşturma tarihi sağlar. `Kisi → Musteri → AboneMusteri`, `Saha → AcikSaha / KapaliSaha` kalıtımı kullanılır. Saha soyuttur. |
| Kapsülleme | Müşteri adı, saatlik ücret ve saat aralığı doğrulamalı özelliklerle korunur. |
| Çok biçimlilik | `Saha.UcretHesapla` ve `Musteri.UcretHesapla` sanal metotlardır. Kapalı saha ve abone müşteri kendi davranışını `override` eder. |
| Interfaces ve Repositories | `IRepository<T>` üzerinden listeleme, bulma, ekleme, güncelleme ve silme yapılır. `System.Data.SQLite.Core` ve parametreli ADO.NET komutları kullanılır. `List<T>` sorgu sonuçlarında, `Dictionary<TKey,TValue>` parametrelerde ve saatlik tahminlerde etkin kullanılır. |
| İlişkili veritabanı | `Sahalar (1) → Rezervasyonlar (N) ← Musteriler (1)`. Her bağlantıda foreign key denetimi açıktır. İlk şema ve örnek kayıtlar aynı işlemde oluşturulur. Ücretler tam sayı kuruş olarak saklanır. Bir müşteri hesabının `Kullanicilar.MusteriId` alanı kendi müşteri kaydına bağlıdır. |
| Services ve arayüz | Rezervasyon ücreti, öneri ve HTTP asistanı hizmet katmanındadır. DevExpress WXI teması, `AccordionControl`, `NavigationFrame`, `GridControl`, `LookUpEdit`, `DateEdit`, `ComboBoxEdit`, `TextEdit`, `SpinEdit` ve `SimpleButton` kontrolleri kullanılır. Dock ve tablo düzeni boyutlandırmayı, işlem sınırlarındaki `try/catch` ve `XtraMessageBox` hata bildirimini sağlar. |

## Geliştirme geçmişi

[İlk Git kaydı](https://github.com/mustafahaccar18-art/HalisahaRezervasyon/commit/16328aaef199ca9e285933a54e5b8d6815269768) 19 Aralık 2026’da çalışan 55 dosyayı birlikte içerir. Önceki yerel çalışma süresi Git geçmişinden doğrulanamaz. 20 Aralık’ta öneri, abonelik ve raporlama, 24 Aralık’ta demo ve test belgeleri, 27 Aralık’ta kurulum, takvim ve grafikler eklendi. 29 Aralık’ta kurulum kontrolü, bakım geçmişi, test ödemeleri, PDF çıktısı ve model ölçümü güncellendi.

## Otomatik testler

Kurulumdan sonra depo kökünde PowerShell açın. Hızlı kontrol için ilk komutu, arayüz dahil tüm kontroller için ikinci komutu çalıştırın.

```powershell
.\Tests\Run.ps1
.\Tests\Run.ps1 -Full
```

| Test grubu | Kontrol sayısı | Kapsam |
| --- | ---: | --- |
| Hızlı | 38 | ML.NET önerileri, veritabanı geçişi, abonelik, PDF ve Excel çıktıları |
| Setup | 8 | İlk yönetici, telefon doğrulama ve giriş |
| Subscription | 7 | Paket seçimi, test ödemesi ve yönetici işlemleri |
| Notification | 18 | Rezervasyon bildirimleri, okunma durumu ve işlem geri alma |
| Workflow | 141 | Rol yetkileri, saha durumu, maçlar, parola kurtarma, takvim ve grafikler |
| Price | 21 | Kayıt işlemleri, abonelik indirimi, tarife değişikliği ve eski fiyatla kaydı engelleme |

Tam çalıştırma hızlı grubu da içerir. Toplam 233 kontrol ayrı ayrı sayılır. WinForms testleri için etkileşimli Windows oturumunu açık tutun. DevExpress deneme bilgi penceresi açılırsa kapatın. Testler örnek verilerle geçici SQLite dosyaları oluşturur ve gerçek ödeme yapmaz. Başarılı kontroller `PASS` ile gösterilir. Hata olursa betik durur ve başarısız grubu bildirir.

## Hızlı deneme

1. **Hesap oluştur** düğmesine basın. Adınızı ve soyadınızı tek alana yazın, telefon numaranızı ve şifrenizi girin, şifrenizi tekrarlayın ve **Kayıt ol** düğmesine basın. Ay ve güneş simgelerini deneyin.
2. Müsait bir saat seçip test ödeme adımını tamamlayın. **Rezervasyonlarım** sayfasında kaydı başka saate taşıyın ve eski dilimin açıldığını kontrol edin.
3. Maça 2 saatten az kaldığında değişikliğin engellendiğini, müsait bir sonraki maçın ise iptal edilebildiğini kontrol edin.
4. Asistana “Yarın 19:00 müsait mi?” yazın. Yanıtın seçilen tarihe ve mevcut rezervasyonlara göre verildiğini kontrol edin.

`.gitignore` derleme çıktılarını, Visual Studio oturum dosyalarını, yerel SQLite verilerini ve anahtar ayar dosyasını hariç tutar.

## Rezervasyon raporları

Yönetici hesabıyla **Rezervasyonlar** ekranını açın. Maç durumunu seçin, gerekirse arama ve sütun filtreleriyle listeyi daraltın. **Excel raporu** düğmesi ekrandaki listeyi seçtiğiniz konuma XLSX olarak kaydeder. **PDF raporu** aynı listeyi yatay A4 düzeninde kaydeder. Her sayfada sütun başlıkları ve sayfa numarası yer alır. Excel kurulumu gerekmez. PDFsharp-GDI 6.2.4 PDF çıktısını üretir. DevExpress deneme sürümü Excel’e ek bir sayfa koyabilir. Tarih, tutar ve ekipman adetleri sayısal olarak saklanır. Raporun altındaki toplam dışa aktarma anındaki rezervasyon bedelidir. Askıdaki maçlar toplama katılmaz. Ödemeler test amaçlıdır.

Raporlar müşteri adı içerir. Dosyaları depo dışında yetkili bir klasöre kaydedin.

## ML.NET model ölçümü

[ModelOlcumu](Tests/Check.cs) iki saha için sabit tohumla 70 günlük sentetik veri üretir. İlk 56 gün eğitim, sonraki 14 gün test için ayrılır. Test günleri eğitim verisine eklenmez. Deney, canlı demodan ayrı çalışır.

| 392 saat dilimi | Sonuç |
|---|---:|
| Dolu ve boş dilimler | 115 dolu, 277 boş |
| Model doğruluğu (eşik 0,50) | 315/392 (%80,36) |
| Her saati boş sayan yöntem | 277/392 (%70,66) |
| Modelin Brier skoru | 0,14551 |
| Sabit eğitim doluluğunun Brier skoru | 0,20734 |

Brier skoru, tahmin olasılığı ile gerçek 0 veya 1 değeri arasındaki ortalama kare hatadır. Düşük değer daha iyidir. Sonuçlar yalnızca bu sentetik deneye aittir. Gerçek işletme verisinde başarı ölçülmedi.

## ML.NET canlı demosu

Windows'ta **Demo klasöründeki Baslat.cmd** dosyasına çift tıklayın. İlk çalıştırmada yukarıdaki .NET ve DevExpress geliştirme ortamıyla ayrı bir demo derlemesi hazırlanır. Sonraki açılışlar bu derlemeyi kullanır. Kod değişirse güncel sürümü derlemek için proje kökünde şu komutu çalıştırın.

```powershell
dotnet build HalisahaRezervasyon/HalisahaRezervasyon.csproj -c Release "-p:CustomAfterMicrosoftCommonTargets=$PWD\Demo\Demo.targets" -p:StartupObject=HalisahaRezervasyon.Demo -p:AssemblyName=HalisahaDemo -p:OutputPath=bin/Demo/
```

Asistan yarının önerileriyle açılır. “ML.NET · 30 geçmiş maç” satırını ve yoğun saatler listesinin başındaki 19.00’u gösterin. Son 30 günün her birinde bir saha 19.00’da doludur. Yarın 19.00’da üç sahada da maç vardır. Asistan 12 uygun seçenek sunar. Bir öneriye çift tıklayarak rezervasyon formuna geçebilirsiniz.

Demo her açılışta geçici bir SQLite dosyasında örnek kayıtlar oluşturur. Normal kapanışta bu kayıtları temizler. Asıl veritabanı değişmez. Bu örnek modelin çalışmasını gösterir. Gerçek müşterilerde tahmin doğruluğunu ölçmez.
