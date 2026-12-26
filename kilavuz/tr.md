# Technoscope Deck · Kullanım kılavuzu {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Ana ekran](../ekran/deck-tr-koyu.png)

## Ne işe yarar? {#ne}

Fiziksel Stream Deck olmadan, ekrandaki tuşlarla vMix'i, programları, sesleri ve pencereleri yönetir. İki pencere vardır: tuşları hazırladığınız **ana pencere** ve yayında kullandığınız **tuş penceresi**.

## Hızlı başlangıç {#hizli}

1. Zip'i açıp exe'yi çalıştırın. Windows "bilinmeyen yayıncı" uyarısı verirse: **Ek bilgi → Yine de çalıştır**.
2. vMix kullanacaksanız vMix'te **Settings → Web Controller** açık olmalıdır. vMix başka bir bilgisayardaysa vMix sayfasının altındaki **vMix adresi** kutusuna onun adresini yazın (varsayılan `127.0.0.1:8088`).
3. Izgarada bir tuşa tıklayın, sağda **Tuş türü** ve gereken ayarları seçin.
4. **Tuş penceresi aç / kapat**'a basın; aynı düğme pencereyi kapatır.

İlk açılışta tuşlar, bu bilgisayarda Technoscope vMix Panel'in kontrol paneli varsa oradan alınır.

## Tuşları hazırlamak {#tuslar}

- Boş ya da dolu bir tuşa tıklayınca ayarları sağda açılır.
- Tuşu sürükleyip boş yere bırakırsanız taşınır, dolu tuşun üstüne bırakırsanız yer değiştirirler.
- Birden çok tuş seçin: **Ctrl + tık** tek tek, **Shift + tık** seçili tuştan tıklanana kadar olan bloğu seçer. **Ctrl+C** kopyalar, **Ctrl+X** keser, **Ctrl+V** yapıştırır (sağ tık menüsünde de var). Başka sayfaya geçip **Ctrl+V** derseniz tuşlar aynı yerlere gelir; önce bir tuşa tıklarsanız oradan başlar. **Del** seçilenleri siler.
- Seçili tuşu **Delete** siler.
- **Tuşta yazan isim** ile tuşa kendi adınızı verebilirsiniz.

### vMix sayfasındaki tuş türleri {#vmix}

İlk sayfa vMix sayfasıdır: sırası değişmez, silinemez.

| Tür | Ne yapar |
|---|---|
| Preview / Program | Seçtiğiniz girişi Preview'e ya da yayına alır. Küçük görüntü yalnız vMix bu bilgisayardaysa gelir. |
| Fonksiyon | Key, geçişler (Cut, Fade, Stinger, Merge…), kayıt, stream, tam ekran, video oynat / başa al / döngü, PTZ kamera, mikrofon ses aç / kapat, ses efekti (dosya, ses çıkışı ve ses düzeyi seçilir). |
| Panel | Technoscope vMix Panel'in tuşları (soru kartı, kayan yazı, CANLI rozeti, isimlik, hazır ayarlar…). Panel açık olmalıdır. |
| Voicemeeter | Voicemeeter düğme dosyanızdaki bir düğmeye basar. |
| Canlı Altyazı | Technoscope Canlı Altyazı'yı yönetir (başlat, dil, kayıt, şerit…). O program kurulu olmalıdır. |
| Sayfa | Başka tuş sayfasına gider ya da sayfa numarasını gösterir. |
| Logo | Basılmayan resim. |

### Öbür sayfalardaki tuş türleri {#diger}

| Tür | Ne yapar |
|---|---|
| Ses cihazı | Windows'un mikrofonunu ya da hoparlörünü / kulaklığını değiştirir. 1 saniye basılı tutunca cihaz susturulur (tuşta MUTE yazar), yine tutunca açılır. |
| Sayfa | Başka tuş sayfasına gider. |
| Sistem | Program, dosya, klasör ya da web sitesi açar; klavye kısayolu gönderir; hazır metin yazar; medya tuşları. Program kutusuna adını yazmaya başlayın: kurulu uygulamalar listelenir. Masaüstünden bir program, dosya, klasör ya da kısayolu tuşun üstüne sürükleyip bırakabilirsiniz. |
| Pencere yerleşimi | Öndeki pencereyi yarıma, üçte bire, tam ekrana ya da kaydettiğiniz yere koyar; ekran seçilebilir. |
| Logo | Basılmayan resim. |

Kayıtlı bir yeri almak için özel yerleşimde **Al (3 sn sonra)**'ya basıp 3 saniye içinde pencereye tıklayın.

**Boş tuşları gizle** açıkken hiç tuşu olmayan satırlar yer tutmaz; tuş penceresi her sayfada tuşlara göre kısalır ya da uzar. Sağdaki boş sütunlar için de aynısı olur: pencere sekmeler sığacak kadar daralır.

## Sayfalar {#sayfalar}

- **+** yeni sayfa ekler (en fazla 20), **Sayfayı sil** açık sayfayı siler.
- Sayfa sekmelerini fareyle sürükleyip sıralarını değiştirebilirsiniz.
- **Sayfa ayarı** ile sayfaya ad verin ve isterseniz bir programa bağlayın. O program kapalıysa sayfada uyarı çıkar; uyarıya tıklayınca program açılır.

## Logolar {#logolar}

Tuşun logo düğmesine basınca logo penceresi açılır.

![Logo penceresi](../ekran/logo-ara-tr.png)

- Üstteki kutuya Türkçe, İngilizce ya da Almanca yazın (**ileri geri**, **kamera**, **kulaklık**). **Renk** ile süzün.
- Soldan kategori seçin. Programın içinde binlerce hazır ikon vardır.
- **Kendi resmim…**: kendi resminizi ekleyin ve ad verin; "Kendi logolarım"da durur. Sağ tıkla adını değiştirin.
- **İkon ekle…**: bir ikon klasörü (alt klasörler kategori olur) ya da Stream Deck ikon paketi ekleyin. Klasöre sonradan koyduğunuz ikonlar kendiliğinden görünür. Aynı menüden klasörü listeden çıkarabilirsiniz; dosyalarınız silinmez.
- **Logoyu kaldır** tuşu eski haline döndürür.

## Tuş penceresi {#pencere}

Pencere koyu zeminlidir; üst alanda sayfa adları durur, her sayfanın kendi rengi vardır. **Pencere ayarları**’ndan başka bir zemin rengi seçebilirsiniz. **Varsayılan renklere dön** bunu geri alır.

Tuş penceresi görev çubuğunda görünmez, saatin yanındaki simgede durur. **–** ile oraya alınır; simgeye tıklayınca geri gelir.

![Tuş penceresi](../ekran/tus-penceresi-tr.png)

Bu pencereye tıklamak klavyeyi elinizdeki programdan almaz.

- Basılı tutup sürükleyerek taşıyın, kenarından çekip büyütün ya da küçültün.
- Üstteki adlardan sayfa değiştirin; adlar en çok iki satır olur. Küçült, tam ekran ve kapat sağ üsttedir.
- **Kayıt, Stream ve hazır ayar yükleme** tuşlarını yaklaşık 1 saniye **basılı tutun**. Erken bırakırsanız bir şey olmaz.
- Geçiş tuşunun üstünde fare tekerleği süreyi 100 ms değiştirir.
- Sağ tık: pencere ayarları, tuşları ayarla, **Hep üstte** (aç / kapat), pencereyi kapat. Aynı menüde çerçeve, pencere düğmeleri, arka plan, sayfa adlarını kapat, farenin yanında aç, boş tuşları gizle, fare çıkınca gizle ve tuşa basınca gizle de tikli satırlardır; aynıları saatin yanındaki simgenin sağ tıkında da vardır. Hangilerinin görüneceğini tuş penceresi ayarlarında her satırın başındaki iki tikle seçersiniz: **Pencere** tuş penceresinin, **Simge** saatin yanındaki simgenin menüsü içindir.

### Pencere ayarları {#ayarlar}

Sütun × satır, tuş boyutu, hep üstte, kısayolla farenin yanında aç, boş tuşları gizle, fare çıkınca gizle, tuşa basınca gizle.

- **Çerçeve:** üstteki gri çubuk ve pencerenin kenar çizgisi (rengi ve kalınlığı seçilir).
- **Pencere düğmeleri:** küçült, tam ekran ve kapat. Gizlerseniz pencereyi sağ tık menüsünden kapatın.
- **Arka plan:** üst alan, logo ve tuşların arkasındaki zemin (rengi seçilir).
- **Arka plan opaklığı:** sürgüyle %10–100, 5'er adım; yalnız zemini saydamlaştırır. **Pencere opaklığı** ise bütün pencereyi etkiler (sürgüyle %20–100).
- **Sayfa adlarını kapat:** üst alan (logo ve sayfa adları) tamamen kapanır, tuşlar yerinde kalır; böylece pencere ekranın köşesine taşınabilir. İşareti kaldırınca (ya da Alt+4) geri gelir.
- **Taşıma:** pencereyi boş ya da dolu tuştan, ya da aralardan basılı tutup sürükleyin. Tuş fare bırakılınca çalışır; sürüklerseniz çalışmaz.
- **Kısayollar:** her ayarın yanındadır ve o ayarı açar / kapatır. Hazır gelenler: Alt+1 çerçeve, Alt+2 pencere düğmeleri, Alt+3 arka plan, Alt+4 sayfa adlarını kapat, Alt+5 hep üstte, Alt+6 pencere ayarları, Alt+7 tuş penceresini aç / gizle, Alt+8 farenin yanında aç, Alt+9 boş tuşları gizle, Alt+0 fare çıkınca gizle, Alt+Shift+1 tuşa basınca gizle. Değiştirmek için kutuya tıklayıp tuşlara basın (Ctrl ya da Alt ile, ya da F tuşu); ✕ siler. Deck açıkken bu tuşlar başka programlara gitmez.

## Ses çubukları {#ses}

- **vMix sayfası:** ana pencerede Master ve Bus A–G'yi işaretleyin, isterseniz **Giriş seç…** ile giriş sesleri ekleyin.
- **Öbür sayfalar:** **Ses giriş / çıkışlarını seç…** ile bilgisayarın cihazlarını ekleyin.
- Çubuğu sürükleyin ya da tekerleği çevirin: ses. **Ctrl + tekerlek:** gain (vMix). Ada tıklayın: sessiz / aç.

## Stream Deck'ten almak {#streamdeck}

**Stream Deck'ten al** ile bir Stream Deck yedeği (`.streamDeckProfilesBackup` ya da `.streamDeckProfile`) seçin. Kamil vMix Panel eklentisinin tuşları, ses efekti ve kulaklık tuşları, DaVinci Resolve ve AutoCAD tuşları gibi desteklenenler alınır; alınamayanların sayısı altta yazar. DaVinci ve AutoCAD tuşları o programların varsayılan kısayollarına çevrilir ve program öndeyken çalışır. Resmî vMix eklentisinin tuş ayarları yedeğin içinde bulunmaz.

## Home Assistant {#evotomasyonu}

Home Assistant'ın kendi sayfası vardır: **Home Assistant** sekmesi. Home Assistant tuşları ve kamera yalnız orada olur; o sayfaya başka tür tuş konmaz (sayfa okları ve logo dışında). Sekmeyi silerseniz bir sayfanın **Sayfa ayarı** penceresinde **Program: Home Assistant** seçin.

O sekmede boş tuşa tıklayın, **Tuş türü: Home Assistant** seçin.

1. **Bağlantı…**: Home Assistant adresinizi ve erişim anahtarınızı yazın. Anahtar: Home Assistant'ta sol altta adınız → **Güvenlik** → **Uzun ömürlü erişim anahtarları** → **Anahtar oluştur**. **Dene** ile kontrol edin.
2. **Cihaz** listesinden ışık, priz, sahne, betik, perde, kilit vb. seçin. Adı tuşa kendiliğinden yazılır; değiştirebilirsiniz. Ad kutusunu boşaltırsanız tuşta yazı görünmez. Cihazların kendi ayar anahtarları (otomatik güncelleme gibi) listede çıkmaz. Süpürgeler de listede yoktur.

Tuş, cihaz açıkken **yeşil**, kapalıyken **kırmızı** olur; üstünde durumu yazar. Kilit ve perde / garaj kapısı yanlışlıkla açılmasın diye **basılı tutulur**. **Kamera** seçerseniz tuşa basınca görüntü tuş penceresinin sağında açılır (saniyede bir yenilenir). Görüntüye tıklayınca büyük pencerede açılır; sağ üstündeki ✕ ya da tuşa yeniden basmak kapatır. Akıcı video değil, kare karedir.

Anahtar bu bilgisayarda şifreli saklanır, yedeğe girmez; başka bilgisayarda yeniden girin.

## Yedek {#yedek}

**Yedek al** bütün sayfaları, resimleri, ses efektlerini ve açılan belgeleri tek dosyaya koyar. Programlar ve klasörler dosyaya girmez; hangileri olduğu size söylenir. **Yedek yükle** buradaki sayfaların yerine yedektekileri koyar.

## Kısayol, güncelleme, dil {#program}

- **Kısayol oluştur:** güncellemeden sonra kısayol yeni sürümü açar.
- **Windows ile başlat:** işaretliyse bilgisayar açılınca Deck de açılır; güncellemeden sonra yeni sürüm açılır.
- **Çarpıya basınca kapanmasın, saatin yanında çalışsın:** ana pencerenin altındaki kutu. İşaretliyse çarpı yalnız ana pencereyi gizler; tuş penceresi ve kısayolu çalışmaya devam eder. Saatin yanındaki simgeye tıklayınca program geri gelir; sağ tıkta **Çıkış** tamamen kapatır.
- **Güncellemeleri denetle:** sağ üstte. Yeni sürüm varsa onayınızla indirir; ayarlarınız korunur.
- Sağ üstten dili (Türkçe, English, Deutsch) ve açık / koyu temayı seçin.
- Ayarlar `%APPDATA%\Technoscope\Deck.txt` dosyasındadır.
- **?** ya da **F1** bu kılavuzu açar.

## Sorun giderme {#sorun}

| Sorun | Çözüm |
|---|---|
| "vMix açık ama Web Controller kapalı" | vMix'te Settings → Web Controller'ı açın. |
| "vMix'e ulaşılamıyor" | Alttaki vMix adresini denetleyin. |
| Küçük görüntü gelmiyor | Görüntüler yalnız vMix bu bilgisayardaysa gelir. |
| Panel tuşları soluk / çalışmıyor | Technoscope vMix Panel'i açın. |
| Kısayol (aç / gizle) çalışmıyor | Başka bir program aynı kısayolu kullanıyor olabilir; başka bir tane seçin. |
| Yeni sürüm indirilemiyor | Exe'yi yazılabilen bir klasöre taşıyın ya da zip'i sürüm sayfasından indirin. |

**Logo ve ikon boyu:** logo düğmesinin yanındaki **−** ve **+** ile tuştaki logoyu ya da ikonu küçültüp büyütebilirsiniz (%30–%150).

**Güncellenen programlar:** program tuşu, exe adında sürüm numarası varsa (ör. `_v1.2`) aynı klasördeki en yeni sürümü açar; güncellemeden sonra kısayolu yeniden koymanız gerekmez.

## Sensör tuşu

**Tuş türü: Sensör** bilgisayarın değerlerini gösterir. **Görünüş: Tek değer** bir değeri büyük yazar; **Liste** seçtiğiniz değerleri alt alta yazar (genişlik ve yüksekliği tuş sayısıyla verilir, yalnız boş yerleri kaplar). Her değere ayrı renk verebilirsiniz (ad da aynı renkte yazar): tek değerde **Renk** kutusu, listede satırı seçip **Renk** düğmesi (Ctrl ya da Shift ile birkaç satır birden seçebilirsiniz). Listede bir satırın adını **Ad** düğmesiyle değiştirebilirsiniz. Ağ kartları Windows’taki bağlantı adlarıyla görünür.

Tarih, saat, açık kalma, CPU yükü, RAM, disk doluluğu, anakart ve BIOS adı, bütün ağ kartlarının IP adresi ve hızı hemen çalışır; başka program gerekmez. **İnternet indirme / yükleme** internete bağlı kartı kendiliğinden izler. **WAN IP** yalnız seçtiyseniz api.ipify.org adresine sorularak bulunur.

**Büyük saat:** Görünüş **Tek değer, adsız (büyük)** seçilince ad yazılmaz, değer tuşu doldurur. Değer olarak **Saat (saniyesiz)** de seçilebilir. **Tek değer** görünüşünde ya da listede adı silerseniz ad yazılmaz.

**Sıcaklık renkleri:** 50 °C ve üstü **sarı**, 60–75 °C **turuncu**, 75 °C üstü **kırmızı** yazılır.

**Sıcaklıklar** için **Sıcaklıkları aç** düğmesine basın. Windows bir kez izin ister; PawnIO sürücüsü ile küçük bir okuyucu kurulur. Okuyucu yalnız gerektiğinde çalışır. Hangi değerlerin çıktığı bilgisayarınızın anakartına bağlıdır. Kaldırmak için: Windows Ayarlar → Uygulamalar → **Technoscope Deck Sensor** (ve isterseniz **PawnIO**). 64 bit Windows 10 ya da 11 gerekir.
