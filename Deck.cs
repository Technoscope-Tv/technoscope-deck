// Technoscope Deck — ekrandaki tuşlarla vMix, programlar ve pencereler (Stream Deck gerektirmez)
// Technoscope vMix Panel'deki "Kontrol paneli"nden ayrılan program. by Kamil Özgen · Technoscope
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Technoscope Deck")]
[assembly: AssemblyProduct("Technoscope Deck")]
[assembly: AssemblyCompany("Technoscope")]
[assembly: AssemblyCopyright("by Kamil Özgen · Technoscope")]
[assembly: AssemblyVersion("41.0.0.0")]
[assembly: AssemblyFileVersion("41.0.0.0")]

namespace Technoscope
{
    static class Dil
    {
        public static int K;
        public static readonly string[] Kodlar = { "tr", "en", "de" };
        public static readonly string[] Adlar = { "Türkçe", "English", "Deutsch" };
        public static string T(string tr, string en, string de) { return K == 1 ? en : K == 2 ? de : tr; }
        public static System.Globalization.CultureInfo Kultur { get { return new System.Globalization.CultureInfo(K == 1 ? "en-US" : K == 2 ? "de-DE" : "tr-TR"); } }

        // Kayıtlı dil; yoksa Windows'un dili
        public static void Yukle(string dosya)
        {
            string w = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            K = w == "tr" ? 0 : w == "de" ? 2 : 1;
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                        if (s.StartsWith("AYAR|dil|")) { int i = Array.IndexOf(Kodlar, s.Substring(9)); if (i >= 0) K = i; }
            }
            catch { }
        }
    }

    // Koyu / açık tema. İlk açılışta Windows'un temasına uyar, sonra seçim hatırlanır.
    static class Tema
    {
        public static bool Koyu;

        public static Color Zemin { get { return Koyu ? Color.FromArgb(28, 30, 34) : Color.FromArgb(244, 247, 251); } }
        public static Color Yuzey { get { return Koyu ? Color.FromArgb(38, 41, 46) : Color.White; } }
        public static Color Giris { get { return Koyu ? Color.FromArgb(22, 24, 28) : Color.White; } }
        public static Color Dugme { get { return Koyu ? Color.FromArgb(54, 58, 66) : SystemColors.Control; } }
        public static Color Kenar { get { return Koyu ? Color.FromArgb(78, 84, 94) : Color.FromArgb(200, 205, 212); } }
        public static Color Metin { get { return Koyu ? Color.FromArgb(228, 232, 238) : Color.FromArgb(40, 50, 65); } }
        public static Color Ikincil { get { return Koyu ? Color.FromArgb(160, 170, 185) : Color.FromArgb(60, 70, 85); } }
        public static Color Yesil { get { return Koyu ? Color.FromArgb(95, 210, 135) : Color.FromArgb(20, 130, 70); } }
        public static Color Kirmizi { get { return Koyu ? Color.FromArgb(255, 120, 120) : Color.FromArgb(200, 40, 40); } }
        public static Color SatirDolu { get { return Koyu ? Color.FromArgb(82, 40, 42) : Color.FromArgb(253, 228, 225); } }
        public static Color SatirBos { get { return Koyu ? Color.FromArgb(30, 66, 46) : Color.FromArgb(226, 245, 233); } }
        public static readonly Color Mavi = Color.FromArgb(30, 144, 255);
        public static readonly Color Baslik = Color.FromArgb(8, 16, 32);

        // Kayıtlı tema; yoksa Windows'un "uygulama modu"
        public static void Yukle(string dosya)
        {
            Koyu = false;
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    if (v is int) Koyu = (int)v == 0;
                }
            }
            catch { }
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                    {
                        if (s.StartsWith("AYAR|tema|")) Koyu = s.Substring(10) == "koyu";
                        if (s == "AYAR|tuspencere|1") TusAcikti = true;
                        if (s.StartsWith("AYAR|tepsi|")) Tepsi = s.Substring(11) == "1";
                        if (s == "AYAR|acilistepsi|1") AcilisTepsi = true;
                        if (s.StartsWith("AYAR|haAdres|")) HomeAssistant.Adres = s.Substring(13);
                        if (s.StartsWith("AYAR|haAnahtar|")) HomeAssistant.Anahtar = HomeAssistant.Coz(s.Substring(15));
                        int o; if (s.StartsWith("AYAR|olcek|") && int.TryParse(s.Substring(11), out o)) Olcek = Math.Max(70, Math.Min(300, o));
                    }
            }
            catch { }
        }

        public static string AyarSatiri() { return "AYAR|tema|" + (Koyu ? "koyu" : "acik"); }
        // v5.1: ana pencerenin boyutu (%; kenardan çekince her şey orantılı büyür / küçülür)
        public static int Olcek = 100;
        public static bool TusAcikti;   // program kapanırken tuş penceresi açıktı
        public static bool Tepsi;       // v1.15: çarpı programı kapatmaz, saatin yanına küçültür
        public static bool AcilisTepsi; // v23.0: Windows açılışında ana pencere görünmez; saatin yanında, tuş penceresi açık başlar

        // Başlıktaki ☾ / ☀ düğmesi
        public static Button Dugmesi(Point konum, Action degisti)
        {
            var b = new Button
            {
                Text = Koyu ? "☀" : "☾", Location = konum, Size = new Size(30, 24), Tag = "sabit",
                FlatStyle = FlatStyle.Flat, BackColor = Baslik, ForeColor = Color.White, Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Symbol", 10f), TabStop = false
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 120);
            new ToolTip().SetToolTip(b, Koyu ? Dil.T("Açık tema", "Light theme", "Helles Design") : Dil.T("Koyu tema", "Dark theme", "Dunkles Design"));
            b.Click += (o, e) => { Koyu = !Koyu; degisti(); };
            return b;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);

        static void TutamactaCalistir(Control c, Action<Control> is_)
        {
            if (c.IsHandleCreated) { try { is_(c); } catch { } }
            else c.HandleCreated += (o, e) => { try { is_(c); } catch { } };
        }

        // Pencereyi ve içindeki her şeyi seçili temaya boya
        public static void Uygula(Form f)
        {
            f.BackColor = Zemin; f.ForeColor = Metin;
            if (Koyu)
                TutamactaCalistir(f, c =>
                {
                    int v = 1;
                    if (DwmSetWindowAttribute(c.Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(c.Handle, 19, ref v, 4);
                });
            foreach (Control c in f.Controls) Boya(c);
        }

        public static void KoyuKaydirma(Control c)
        {
            if (Koyu) TutamactaCalistir(c, k => SetWindowTheme(k.Handle, "DarkMode_Explorer", null));
        }

        internal static void Boya(Control c)
        {
            if ("baslik".Equals(c.Tag) || "sabit".Equals(c.Tag)) return;
            if (c is Button)
            {
                var b = (Button)c;
                if (Koyu) { b.FlatStyle = FlatStyle.Flat; b.BackColor = Dugme; b.ForeColor = Metin; b.FlatAppearance.BorderColor = Kenar; }
            }
            else if (c is TextBox)
            {
                c.BackColor = Giris; c.ForeColor = Metin;
                if (Koyu) ((TextBox)c).BorderStyle = BorderStyle.FixedSingle;
                KoyuKaydirma(c);
            }
            else if (c is ComboBox)
            {
                c.BackColor = Giris; c.ForeColor = Metin;
                if (Koyu) ((ComboBox)c).FlatStyle = FlatStyle.Flat;
            }
            else if (c is ListBox) { c.BackColor = Giris; c.ForeColor = Metin; if (Koyu) ((ListBox)c).BorderStyle = BorderStyle.FixedSingle; KoyuKaydirma(c); }
            else if (c is ListView) { c.BackColor = Giris; c.ForeColor = Metin; ListeBasligi((ListView)c); KoyuKaydirma(c); }
            else if (c is GroupBox) { c.ForeColor = Metin; if (Koyu) ((GroupBox)c).FlatStyle = FlatStyle.Flat; }
            else if (c is CheckBox || c is RadioButton) c.ForeColor = Metin;
            else if (c is LinkLabel) { }
            else if (c is Label) c.ForeColor = c.ForeColor.ToArgb() == Color.FromArgb(60, 70, 85).ToArgb() ? Ikincil : Metin;
            else if (c is NumericUpDown) { c.BackColor = Giris; c.ForeColor = Metin; if (Koyu) ((NumericUpDown)c).BorderStyle = BorderStyle.FixedSingle; }
            else if (c is UserControl || c is Panel) c.BackColor = Yuzey;
            foreach (Control k in c.Controls) Boya(k);
        }

        // Koyu temada liste başlıklarını da koyu çiz
        static void ListeBasligi(ListView lv)
        {
            if (!Koyu) return;
            bool kendiCizer = lv.OwnerDraw;   // EmojiCizim.Listeye hücreleri zaten çiziyor
            lv.OwnerDraw = true;
            lv.DrawColumnHeader += (o, e) =>
            {
                using (var b = new SolidBrush(Dugme)) e.Graphics.FillRectangle(b, e.Bounds);
                using (var p = new Pen(Kenar)) e.Graphics.DrawLine(p, e.Bounds.Right - 1, e.Bounds.Top + 3, e.Bounds.Right - 1, e.Bounds.Bottom - 4);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, lv.Font, new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height), Metin,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            };
            if (!kendiCizer)
            {
                lv.DrawItem += (o, e) => e.DrawDefault = true;
                lv.DrawSubItem += (o, e) => e.DrawDefault = true;
            }
            // Son sütun listenin sonuna kadar uzar: başlığın sağında boyanmamış beyaz kutu kalmaz
            EventHandler doldur = (o, e) =>
            {
                if (lv.Columns.Count == 0 || lv.View != View.Details) return;
                int dolu = 0;
                for (int i = 0; i < lv.Columns.Count - 1; i++) dolu += lv.Columns[i].Width;
                int w = lv.ClientSize.Width - dolu;
                var son = lv.Columns[lv.Columns.Count - 1];
                if (w > 40 && son.Width != w) son.Width = w;
            };
            lv.ClientSizeChanged += doldur;
            lv.HandleCreated += doldur;
            if (lv.IsHandleCreated) doldur(lv, EventArgs.Empty);
        }
    }

    // vMix HTTP API (varsayılan port 8088): giriş listesi, programdaki giriş, CutDirect ile geçiş
    static class VmixApi
    {
        public class Giris
        {
            public string Anahtar = "", Ad = ""; public int No;
            public override string ToString() { return No > 0 ? No + "  ·  " + Ad : Ad; }
        }

        public static string Kok(string adres)
        {
            adres = (adres ?? "").Trim().TrimEnd('/');
            if (adres == "") adres = "127.0.0.1:8088";
            if (!adres.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !adres.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) adres = "http://" + adres;
            if (adres.EndsWith("/api", StringComparison.OrdinalIgnoreCase)) adres = adres.Substring(0, adres.Length - 4);
            if (!Regex.IsMatch(adres, @"^https?://[^/]+:\d+")) { var m = Regex.Match(adres, @"^(https?://[^/]+)(.*)$"); adres = m.Groups[1].Value + ":8088" + m.Groups[2].Value; }
            return adres + "/api/";
        }

        static string Al(string url)
        {
            var r = (HttpWebRequest)WebRequest.Create(url);
            r.Proxy = null; r.Timeout = 2500; r.ReadWriteTimeout = 2500;
            using (var y = r.GetResponse())
            using (var s = new StreamReader(y.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd();
        }

        static string Oz(string etiket, string ad)
        {
            var m = Regex.Match(etiket, "\\b" + ad + "=\"([^\"]*)\"");
            return m.Success ? WebUtility.HtmlDecode(m.Groups[1].Value) : "";
        }

        // vMix'in /api/ XML'inden girişler ve programdaki girişin anahtarı
        public static List<Giris> Coz(string xml, out string programdaki)
        {
            var l = new List<Giris>(); programdaki = "";
            int ins = xml.IndexOf("<inputs>"), son = xml.IndexOf("</inputs>");
            string bolum = ins >= 0 && son > ins ? xml.Substring(ins, son - ins) : xml;
            foreach (Match m in Regex.Matches(bolum, "<input\\s[^>]*>"))
            {
                int no; int.TryParse(Oz(m.Value, "number"), out no);
                var g = new Giris { Anahtar = Oz(m.Value, "key"), No = no, Ad = Oz(m.Value, "title") };
                if (g.Anahtar != "") l.Add(g);
            }
            var a = Regex.Match(xml, "<active>(\\d+)</active>");
            if (a.Success) { int an = int.Parse(a.Groups[1].Value); var g = l.Find(x => x.No == an); if (g != null) programdaki = g.Anahtar; }
            return l;
        }

        public static List<Giris> Girisler(string adres, out string programdaki) { return Coz(Al(Kok(adres)), out programdaki); }
    }

    // ================= vMix tuşları (v6.3): Preview, Program, Key 1–8, geçişler ve ses; Stream Deck olmadan ekrandan =================
    // Tuş, vMix girişini sıra numarasıyla değil değişmeyen "key" değeriyle saklar; giriş silinip yeniden eklenirse aynı isimli tek girişe bağlanır.
    class VmixTus
    {
        public string Tur = "";              // "" boş, onizle, yayin, key, islev, komut (kayıt, stream, tam ekran), video, ptz (No = pozisyon, Giris = "ip;port;bağlantı")
        public string Giris = "", Ad = "";   // vMix input key ve son bilinen adı
        public string Yazi = "";             // Key tuşunun şeridinde "KEY 1" yerine yazan isim
        public int No = 1;                   // Key 1–8 ya da Stinger 1–4
        public string Gecis = "cut";
        public int Sure;                     // geçiş süresi (ms); 0 = vMix'teki aynı geçiş düğmesinin süresi
        public int Resim = 2;                // küçük görüntü kaç saniyede bir yenilensin; 0 kapalı
        public const int EnKucukBoy = 30, EnBuyukBoy = 150;
        public int Boy = 100;                // logonun boyu (%): 100 her zamanki hali
        public VmixTus Ikinci;               // 1 saniye basılı tutunca çalışan ikinci görev; yoksa null
        public VmixTus Kopya() { var k = (VmixTus)MemberwiseClone(); if (Ikinci != null) k.Ikinci = Ikinci.Kopya(); return k; }
        public bool GirisIster { get { return Tur == "onizle" || Tur == "yayin" || Tur == "key" || Tur == "keyon" || Tur == "video"; } }
    }

    // Elgato yedeği / profil dosyası (zip): sayfaların manifest.json'larından Kamil vMix Panel eklentisinin tuşlarını okur
    static class StreamDeckYedek
    {
        const string OnEk = "com.kamil.vmixpanel.vmix.", PanelOnEk = "com.kamil.vmixpanel.", KulaklikOnEk = "com.kamil.kulaklik.", Efektler = "com.elgato.streamdeck.soundboard.playaudio";
        const string Zipte = "zip:";   // tuş resmi henüz yedeğin içinde
        static readonly string[] Kulakliklar = { "tascam", "airpods", "castor", "realtek", "px8" };   // Voicemeeter'daki düğme sırası
        public static bool VarsayilanAd(string ad) { return KulaklikAdlari.Contains(ad) || ad == "Castor" || ad == "Tascam"; }
        static readonly string[] KulaklikAdlari = { "Castor Pro", "AirPods", "AKG", "Realtek", "PX8" };
        public class Sayfa
        {
            public string Aygit = "", Ornek = "";
            public int Sutun = 1, Satir = 1, Atlanan;
            public int EfektSes = -1;            // ses efektlerinin en sık düzeyi; -1: efekt yok
            public string EfektCikisKimlik = "";
            public Dictionary<string, VmixTus> Tuslar = new Dictionary<string, VmixTus>();
            public List<Sayfa> Butun;            // dolu: "bütün sayfalar" seçeneği (sayfalar sırasıyla, klasörler sonda)
            public string Kimlik = "", Kok = ""; // sayfanın klasörü ve ait olduğu profil
        }
        const string KlasorAc = "klasor:", KlasorGeri = "geri:";

        public static List<Sayfa> Oku(Stream kaynak)
        {
            var sonuc = new List<Sayfa>(); var hepsi = new List<Sayfa>();
            var dosyalar = new Dictionary<string, object>();
            using (var zip = new ZipArchive(kaynak, ZipArchiveMode.Read, true))
                foreach (var e in zip.Entries.Where(x => x.Name.Equals("manifest.json", StringComparison.OrdinalIgnoreCase)))
                    try { using (var r = new StreamReader(e.Open(), Encoding.UTF8)) dosyalar[e.FullName.Replace('\\', '/')] = Json.Coz(r.ReadToEnd().TrimStart('\uFEFF')); }
                    catch { }
            foreach (var kv in dosyalar)
            {
                var denetleyiciler = Json.Dizi(kv.Value, "Controllers");
                if (denetleyiciler.Count == 0) denetleyiciler = new List<object> { kv.Value };
                foreach (var c in denetleyiciler)
                {
                    var eylemler = Json.Al(c, "Actions") as Dictionary<string, object>;
                    var tur = Json.Yazi(c, "Type");
                    if (eylemler == null || (tur != null && tur != "Keypad")) continue;
                    var s = new Sayfa();
                    foreach (var e in eylemler)
                    {
                        var yer = e.Key.Split(',');   // "sütun,satır"
                        int sutun, satir;
                        if (yer.Length != 2 || !int.TryParse(yer[0], out sutun) || !int.TryParse(yer[1], out satir) || sutun < 0 || satir < 0 || sutun >= TusAyar.EnCokSutun || satir >= TusAyar.EnCokSatir) continue;
                        s.Sutun = Math.Max(s.Sutun, sutun + 1); s.Satir = Math.Max(s.Satir, satir + 1);
                        var t = Tus(Json.Yazi(e.Value, "UUID") ?? "", Json.Al(e.Value, "Settings"));
                        if (t == null) s.Atlanan++; else s.Tuslar[TusAyar.Yer(satir, sutun)] = t;
                        // Tuşun kendi resmi ve başlığı varsa birlikte gelsin (kulaklık tuşlarının resmini eklenti çiziyor, yedekteki eski kalıyor)
                        if (t != null && (t.Tur == "efekt" || t.Tur == "sistem" || t.Tur == "sayfa" && t.Gecis != "sayfano"))
                        {
                            var durumlar = Json.Dizi(e.Value, "States"); var resim = durumlar.Count > 0 ? Json.Yazi(durumlar[0], "Image") : null;
                            if (!string.IsNullOrEmpty(resim)) t.Ad = Zipte + kv.Key.Substring(0, kv.Key.LastIndexOf('/') + 1) + resim;
                            var baslik = durumlar.Count > 0 && t.Tur != "efekt" && !string.Equals(Json.Yazi(durumlar[0], "ShowTitle"), "false", StringComparison.OrdinalIgnoreCase) ? Json.Yazi(durumlar[0], "Title") : null;
                            if (!string.IsNullOrEmpty(baslik)) t.Yazi = Regex.Replace(baslik, @"\s+", " ").Trim();
                        }
                    }
                    int konum = kv.Key.LastIndexOf("Profiles/", StringComparison.OrdinalIgnoreCase);
                    if (konum >= 0) { s.Kok = kv.Key.Substring(0, konum); s.Kimlik = kv.Key.Substring(konum + 9).Split('/')[0].ToLowerInvariant(); }
                    hepsi.Add(s);
                    if (s.Tuslar.Count == 0) continue;
                    var sesler = eylemler.Values.Where(x => Json.Yazi(x, "UUID") == Efektler).Select(x => Json.Al(x, "Settings")).ToList();
                    if (sesler.Count > 0)
                    {
                        int n; s.EfektSes = sesler.Select(x => int.TryParse(Json.Yazi(x, "volume") ?? "", out n) ? Math.Max(0, Math.Min(100, n)) : 100).GroupBy(x => x).OrderByDescending(g => g.Count()).First().Key;
                        s.EfektCikisKimlik = sesler.Select(x => Json.Yazi(x, "outputType") ?? "").GroupBy(x => x).OrderByDescending(g => g.Count()).First().Key;
                    }
                    // Aygıt adı profilin kendi manifest'inde: …/X.sdProfile/Profiles/<sayfa>/manifest.json → …/X.sdProfile/manifest.json
                    int i = kv.Key.LastIndexOf("Profiles/", StringComparison.OrdinalIgnoreCase);
                    object profil;
                    string model = i >= 0 && dosyalar.TryGetValue(kv.Key.Substring(0, i) + "manifest.json", out profil) ? Json.Yazi(profil, "Device.Model") ?? "" : "";
                    s.Aygit = model == "UI Stream Deck" ? "Virtual Stream Deck" : "Stream Deck";
                    s.Ornek = string.Join(", ", s.Tuslar.Values.Select(t => t.Yazi != "" ? t.Yazi : t.Tur == "efekt" || t.Tur == "vm" || t.Tur == "ses" || t.Tur == "altyazi" || t.Tur == "ha" ? "" : t.Tur == "cihaz" ? SesCihazi.Kisa(t.Ad) : t.Tur == "sistem" ? Sistem.Etiket(t) : t.Ad).Where(x => x != "").Distinct().Take(3));
                    sonuc.Add(s);
                }
            }
            var butunler = Butunler(hepsi, dosyalar);
            // Tek sayfa alınırken klasör tuşlarının gideceği yer yok
            foreach (var s in sonuc)
                foreach (var y in s.Tuslar.Where(x => x.Value.Giris.StartsWith(KlasorAc) || x.Value.Giris.StartsWith(KlasorGeri)).Select(x => x.Key).ToList()) { s.Tuslar.Remove(y); s.Atlanan++; }
            sonuc.RemoveAll(s => s.Tuslar.Count == 0);
            return butunler.Concat(sonuc.OrderByDescending(s => s.Aygit == "Virtual Stream Deck").ThenByDescending(s => s.Tuslar.Count)).ToList();
        }

        // Her profil için: sayfaları Stream Deck'teki sırayla, klasörleri sona ekleyip klasör / geri tuşlarını Sayfa tuşuna çevirir
        static List<Sayfa> Butunler(List<Sayfa> hepsi, Dictionary<string, object> dosyalar)
        {
            var l = new List<Sayfa>();
            foreach (var profil in hepsi.Where(x => x.Kok != "").GroupBy(x => x.Kok))
            {
                object m; if (!dosyalar.TryGetValue(profil.Key + "manifest.json", out m)) continue;
                var sayfa = profil.GroupBy(x => x.Kimlik).ToDictionary(g => g.Key, g => g.First());
                Func<string, Sayfa> bul = id => { Sayfa x; return sayfa.TryGetValue(id.ToLowerInvariant(), out x) ? x : null; };
                var sira = Json.Dizi(m, "Pages.Pages").Select(x => bul(Convert.ToString(x))).Where(x => x != null).ToList();
                var ust = new Dictionary<Sayfa, int>();   // klasör sayfası → açıldığı sayfanın sırası
                for (int i = 0; i < sira.Count; i++)
                    foreach (var t in sira[i].Tuslar.Values.Where(x => x.Giris.StartsWith(KlasorAc)))
                    {
                        var c = bul(t.Giris.Substring(KlasorAc.Length));
                        if (c != null && !sira.Contains(c)) { sira.Add(c); ust[c] = i; }
                    }
                if (sira.Count < 2 || sira.All(x => x.Tuslar.Count == 0)) continue;
                var b = new Sayfa { Aygit = profil.Select(x => x.Aygit).FirstOrDefault(x => x != "") ?? "Stream Deck", Butun = new List<Sayfa>() };
                foreach (var s in sira.Take(TusAyar.EnCokSayfa))
                {
                    var k = new Sayfa { Sutun = s.Sutun, Satir = s.Satir, Atlanan = s.Atlanan };
                    foreach (var e in s.Tuslar)
                    {
                        var t = e.Value.Kopya(); int hedef = -1;
                        if (t.Giris.StartsWith(KlasorAc)) { var c = bul(t.Giris.Substring(KlasorAc.Length)); hedef = c == null ? -1 : sira.IndexOf(c); }
                        else if (t.Giris.StartsWith(KlasorGeri)) { int u; hedef = ust.TryGetValue(s, out u) ? u : -1; }
                        else { k.Tuslar[e.Key] = t; continue; }
                        if (hedef < 0 || hedef >= TusAyar.EnCokSayfa) { k.Atlanan++; continue; }
                        t.Giris = ""; t.No = hedef + 1; k.Tuslar[e.Key] = t;
                    }
                    b.Butun.Add(k);
                }
                b.Sutun = b.Butun.Max(x => x.Sutun); b.Satir = b.Butun.Max(x => x.Satir); b.Atlanan = b.Butun.Sum(x => x.Atlanan);
                foreach (var k in b.Butun) foreach (var e in k.Tuslar) b.Tuslar[b.Butun.IndexOf(k) + ":" + e.Key] = e.Value;   // sayım ve ses ayarı için
                var ses = profil.Where(x => x.EfektSes >= 0).OrderByDescending(x => x.Tuslar.Count(t => t.Value.Tur == "efekt")).FirstOrDefault();
                if (ses != null) { b.EfektSes = ses.EfektSes; b.EfektCikisKimlik = ses.EfektCikisKimlik; }
                l.Add(b);
            }
            return l.OrderByDescending(x => x.Aygit == "Virtual Stream Deck").ThenByDescending(x => x.Tuslar.Count).ToList();
        }

        // Seçilen sayfanın tuş resimlerini yedekten çıkarıp logo klasörüne koyar
        public static void Resimler(Stream kaynak, Sayfa s)
        {
            using (var zip = new ZipArchive(kaynak, ZipArchiveMode.Read, true))
                foreach (var t in s.Tuslar.Values.Where(x => x.Ad.StartsWith(Zipte)))
                {
                    var ad = t.Ad.Substring(Zipte.Length); t.Ad = "";
                    var girdi = zip.Entries.FirstOrDefault(x => x.FullName.Replace('\\', '/') == ad);
                    if (girdi == null) continue;
                    var gecici = Path.Combine(Path.GetTempPath(), Path.GetFileName(ad));
                    try
                    {
                        using (var k = girdi.Open()) using (var h = File.Create(gecici)) k.CopyTo(h);
                        t.Ad = TusLogo.Kopyala(gecici);
                    }
                    catch { }
                    finally { try { File.Delete(gecici); } catch { } }
                }
        }

        // "{0.0.0.00000000}.{kimlik}" → Windows'taki cihaz adı ("Hoparlör (Aygıt)")
        public static string CikisAdi(string kimlik)
        {
            var m = Regex.Match(kimlik, @"\.(\{[0-9a-fA-F-]+\})$");
            if (!m.Success || Path.DirectorySeparatorChar != '\\') return "";
            try
            {
                using (var kok = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64))
                using (var a = kok.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\" + m.Groups[1].Value + @"\Properties"))
                {
                    if (a == null) return "";
                    var ad = a.GetValue("{a45c254e-df1c-4efd-8020-67d146a850e0},2") as string; var aygit = a.GetValue("{b3f8fa53-0004-438e-9003-51a46e139bfc},6") as string;
                    return ad == null ? "" : aygit == null ? ad : ad + " (" + aygit + ")";
                }
            }
            catch { return ""; }
        }

        const string AltyaziOnEk = "com.technoscope.canlialtyazi.", CihazOnEk = "com.kamil.sescihazi.";
        const string SistemOnEk = "com.elgato.streamdeck.system.", SayfaOnEk = "com.elgato.streamdeck.page.", ProfilOnEk = "com.elgato.streamdeck.profile.";
        const string PencereOnEk = "com.elgato.window-mover.";
        static readonly string[][] PencereDuzeni =
        {
            new[] { "leftHalf", "wsol" }, new[] { "rightHalf", "wsag" }, new[] { "topHalf", "wust" }, new[] { "bottomHalf", "walt" },
            new[] { "leftThird", "wsol13" }, new[] { "centerThird", "worta13" }, new[] { "rightThird", "wsag13" },
            new[] { "topThird", "wust13" }, new[] { "middleThird", "wortay13" }, new[] { "bottomThird", "walt13" }
        };
        static VmixTus SistemTusu(string gecis, string deger) { deger = (deger ?? "").Trim(); return deger == "" ? null : new VmixTus { Tur = "sistem", Gecis = gecis, Giris = deger, Resim = 0 }; }
        // Elgato kısayolu: KeyModifiers 1 Shift, 2 Ctrl, 4 Alt, 8 Win
        static string Kisayol(object ayar)
        {
            var l = new List<string>();
            foreach (var h in Json.Dizi(ayar, "Hotkeys"))
            {
                int kod, ek; if (!int.TryParse(Json.Yazi(h, "VKeyCode") ?? "", out kod) || kod <= 0 || !int.TryParse(Json.Yazi(h, "KeyModifiers") ?? "", out ek)) continue;
                var p = new List<string>();
                if ((ek & 2) != 0) p.Add("Ctrl"); if ((ek & 4) != 0) p.Add("Alt"); if ((ek & 1) != 0) p.Add("Shift"); if ((ek & 8) != 0) p.Add("Win");
                p.Add(kod >= '0' && kod <= '9' ? ((char)kod).ToString() : ((Keys)kod).ToString());
                l.Add(string.Join("+", p.ToArray()));
            }
            return string.Join(",", l.ToArray());
        }
        // Kamil DaVinci eklentisinin tuşları: DaVinci Resolve'un varsayılan Windows kısayollarına çevrilir
        const string DaVinciOnEk = "com.kamil.davinci.";
        static readonly string[][] DaVinciKisayollari =
        {
            new[] { "markin", "I", "Mark In" }, new[] { "markout", "O", "Mark Out" }, new[] { "clearinout", "Alt+X", "Clear In/Out" },
            new[] { "razor", "Ctrl+B", "Razor" }, new[] { "ripple", "Shift+Back", "Ripple Delete" }, new[] { "snapping", "N", "Snapping" },
            new[] { "linked", "Ctrl+Shift+L", "Linked Selection" }, new[] { "prevcut", "Up", "◀ Cut" }, new[] { "nextcut", "Down", "Cut ▶" }
        };
        // Kamil AutoCAD eklentisinin tuşları: AutoCAD'in varsayılan kısayolu, kısayolu olmayanlarda komut satırına yazılan komut (sonda Enter)
        const string AutoCadOnEk = "com.kamil.autocad.";
        static readonly string[][] AutoCadTuslari =
        {
            new[] { "osnap", "F3", "OSNAP" }, new[] { "grid", "F7", "GRID" }, new[] { "snap", "F9", "SNAP" }, new[] { "otrack", "F11", "OTRACK" },
            new[] { "copybase", "Ctrl+Shift+C", "COPYBASE" }, new[] { "paste", "Ctrl+V", "PASTE" }, new[] { "escape", "Escape", "ESC" }, new[] { "enter", "Return", "ENTER" },
            new[] { "trim", "_TRIM\n", "TRIM" }, new[] { "extend", "_EXTEND\n", "EXTEND" }, new[] { "explode", "_EXPLODE\n", "EXPLODE" }
        };
        static VmixTus Tus(string uuid, object ayar)
        {
            if (uuid.StartsWith(AutoCadOnEk))
            {
                var d = AutoCadTuslari.FirstOrDefault(x => x[0] == uuid.Substring(AutoCadOnEk.Length));
                return d == null ? null : new VmixTus { Tur = "sistem", Gecis = d[1].EndsWith("\n") ? "smetin" : "skisayol", Giris = d[1], Yazi = d[2], Resim = 0 };
            }
            if (uuid.StartsWith(DaVinciOnEk))
            {
                var d = DaVinciKisayollari.FirstOrDefault(x => x[0] == uuid.Substring(DaVinciOnEk.Length));
                return d == null ? null : new VmixTus { Tur = "sistem", Gecis = "skisayol", Giris = d[1], Yazi = d[2], Resim = 0 };
            }
            if (uuid == SistemOnEk + "openapp")
            {
                var paket = Json.Yazi(ayar, "bundle_id") ?? "";
                return SistemTusu("sprogram", paket.Contains("!") ? "shell:AppsFolder\\" + paket : (Json.Yazi(ayar, "exec") ?? Json.Yazi(ayar, "source") ?? Json.Yazi(ayar, "path") ?? "").Trim('"'));
            }
            if (uuid == SistemOnEk + "open") { var yol = (Json.Yazi(ayar, "path") ?? "").Trim().Trim('"'); return SistemTusu(yol.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? "sprogram" : "sdosya", yol); }
            if (uuid == SistemOnEk + "website") return SistemTusu("sweb", Json.Yazi(ayar, "path") ?? Json.Yazi(ayar, "url"));
            if (uuid == SistemOnEk + "hotkey") return SistemTusu("skisayol", Kisayol(ayar));
            if (uuid == SistemOnEk + "text")
            {
                var metin = Json.Yazi(ayar, "pastedText") ?? "";
                return metin == "" ? null : new VmixTus { Tur = "sistem", Gecis = "smetin", Resim = 0, Giris = metin + (string.Equals(Json.Yazi(ayar, "isSendingEnter"), "true", StringComparison.OrdinalIgnoreCase) ? "\n" : "") };
            }
            if (uuid.StartsWith(PencereOnEk))
            {
                string ne = uuid.Substring(PencereOnEk.Length), yerAdi = Json.Yazi(ayar, "configuredBounds") ?? "", gc = null, konum = null;
                if (ne == "maximize") gc = "wtam";
                else if (ne == "layout") gc = PencereDuzeni.Where(x => x[0] == yerAdi).Select(x => x[1]).FirstOrDefault();
                else if (ne == "custom")
                {
                    var k = Json.Al(ayar, "customBounds");
                    konum = string.Join(",", Json.Yazi(k, "x"), Json.Yazi(k, "y"), Json.Yazi(k, "width"), Json.Yazi(k, "height"));
                    if (PencereYeri.Konum(konum) != null) gc = "wozel";
                }
                return gc == null ? null : new VmixTus { Tur = "sistem", Gecis = gc, Resim = 0, Giris = PencereYeri.Yaz(PencereYeri.EkranNo(Json.Yazi(ayar, "screenId")), konum) };
            }
            if (uuid == SayfaOnEk + "next") return new VmixTus { Tur = "sayfa", Gecis = "sayfaileri", Resim = 0 };
            if (uuid == SayfaOnEk + "previous") return new VmixTus { Tur = "sayfa", Gecis = "sayfageri", Resim = 0 };
            if (uuid == SayfaOnEk + "indicator") return new VmixTus { Tur = "sayfa", Gecis = "sayfano", Resim = 0 };
            if (uuid == SayfaOnEk + "goto")
            {
                int n; return int.TryParse(Json.Yazi(ayar, "PageIndex") ?? "", out n) && n >= 1 && n <= TusAyar.EnCokSayfa ? new VmixTus { Tur = "sayfa", Gecis = "sayfagit", No = n, Resim = 0 } : null;
            }
            if (uuid == ProfilOnEk + "openchild") return new VmixTus { Tur = "sayfa", Gecis = "sayfagit", Resim = 0, Giris = KlasorAc + (Json.Yazi(ayar, "ProfileUUID") ?? "") };
            if (uuid == ProfilOnEk + "backtoparent") return new VmixTus { Tur = "sayfa", Gecis = "sayfagit", Resim = 0, Giris = KlasorGeri, Yazi = Dil.T("← Geri", "← Back", "← Zurück") };
            if (uuid.StartsWith(AltyaziOnEk))
            {
                string komut = uuid.Substring(AltyaziOnEk.Length), deger = Json.Yazi(ayar, "deger") ?? "";
                if (!CanliAltyazi.Komutlar.Any(x => x[0] == komut)) return null;
                var at = new VmixTus { Tur = "altyazi", Gecis = "ca_" + komut, Resim = 0 };
                if (komut == "dil" || komut == "hedef") { at.Giris = deger; at.Ad = deger.ToUpperInvariant(); }
                if (komut == "kayit") at.Ad = deger;
                return at;
            }
            if (uuid == CihazOnEk + "giris" || uuid == CihazOnEk + "cikis")
            {
                var id = Json.Yazi(ayar, "deviceId") ?? ""; var rol = Json.Yazi(ayar, "role") ?? "";
                return id == "" ? null : new VmixTus { Tur = "cihaz", Gecis = uuid.EndsWith("giris") ? "cgiris" : "ccikis", Giris = id, Ad = Json.Yazi(ayar, "deviceName") ?? "", Sure = rol == "varsayilan" ? 1 : rol == "iletisim" ? 2 : 0, Resim = 0 };
            }
            if (uuid == KulaklikOnEk + "mikrofon")
            {
                var mikler = Json.Al(ayar, "mics") as List<object>;
                if (mikler == null) return null;
                var secilen = mikler.Where(x => (Json.Yazi(x, "key") ?? "") != "").ToList();
                return secilen.Count == 0 ? null : new VmixTus { Tur = "ses", Gecis = "ackapat", Resim = 0, Giris = string.Join(";", secilen.Select(x => Json.Yazi(x, "key"))), Ad = string.Join(VmixMotor.AdAyraci.ToString(), secilen.Select(x => Json.Yazi(x, "title") ?? "")) };
            }
            if (uuid == Efektler)
            {
                var yol = Json.Yazi(ayar, "path") ?? "";
                return yol == "" ? null : new VmixTus { Tur = "efekt", Gecis = "cal", Giris = Path.DirectorySeparatorChar == '\\' ? yol.Replace('/', '\\') : yol };
            }
            if (uuid.StartsWith(KulaklikOnEk))
            {
                int i = Array.IndexOf(Kulakliklar, uuid.Substring(KulaklikOnEk.Length));
                return i < 0 ? null : new VmixTus { Tur = "vm", Gecis = "dugme", No = i + 1, Yazi = KulaklikAdlari[i] };
            }
            if (uuid.StartsWith(PanelOnEk))
            {
                var id = uuid.Substring(PanelOnEk.Length).Replace(".", "");   // abone.oynat → aboneoynat
                if (PanelTus.Kimlikler.Contains(id))
                {
                    var pt = new VmixTus { Tur = "panel", Gecis = id }; int no;
                    if (id == "isimlik" || id == "hazir") pt.Giris = (int.TryParse(Json.Yazi(ayar, "no") ?? "", out no) && no > 0 ? no : 1).ToString();
                    return pt;
                }
            }
            if (!uuid.StartsWith(OnEk)) return null;
            string tur = uuid.Substring(OnEk.Length), gecis = Json.Yazi(ayar, "gecis") ?? "";
            if (tur == "cut" || tur == "fade" || tur == "stinger" || tur == "merge") { gecis = tur; tur = "islev"; }   // eklentinin eski tuşları
            if (tur == "islev" && gecis == "key") tur = "key";
            if (tur != "onizle" && tur != "yayin" && tur != "key" && tur != "islev") return null;
            if (tur == "islev" && !VmixMotor.Gecisler.Any(g => g[0] == gecis)) return null;   // fonksiyonu seçilmemiş tuş
            Func<string, int, int> sayi = (ad, yoksa) => { int n; return int.TryParse(Json.Yazi(ayar, ad) ?? "", out n) && n >= 0 ? n : yoksa; };
            var t = new VmixTus { Tur = tur, No = Math.Max(1, Math.Min(8, sayi("no", 1))), Sure = Math.Min(60000, sayi("gecisSure", 0)) };
            t.Resim = Math.Min(60, sayi("resim", tur == "islev" ? 0 : 2));
            if (tur == "islev") t.Gecis = gecis;
            else
            {
                t.Giris = Json.Yazi(ayar, "giris") ?? ""; t.Ad = Json.Yazi(ayar, "girisAd") ?? "";
                if (tur == "key") t.Yazi = (Json.Yazi(ayar, "yazi") ?? "").Trim();
            }
            return t;
        }
    }

    // v1.7: sayfa adındaki bilinen sözcükler programın diline çevrilir; özel adlar (REAPER, CAD…) olduğu gibi kalır
    static class AdCeviri
    {
        static readonly string[][] Sozluk = (
            "ses,audio,audio;giriş,in,ein;çıkış,out,aus;girişler,inputs,eingänge;çıkışlar,outputs,ausgänge;mikrofon,microphone,mikrofon;mikrofonlar,microphones,mikrofone;kulaklık,headphones,kopfhörer;hoparlör,speakers,lautsprecher;" +
            "müzik,music,musik;efekt,effect,effekt;efektler,effects,effekte;program,program,programm;programlar,programs,programme;uygulama,app,app;uygulamalar,apps,apps;pencere,window,fenster;pencereler,windows,fenster;" +
            "ekran,screen,bildschirm;ekranlar,screens,bildschirme;monitör,monitor,monitor;konum,position,position;kamera,camera,kamera;kameralar,cameras,kameras;ışık,light,licht;ışıklar,lights,lichter;" +
            "kayıt,recording,aufnahme;yayın,broadcast,sendung;canlı,live,live;altyazı,subtitles,untertitel;sahne,scene,szene;sahneler,scenes,szenen;konuk,guest,gast;konuklar,guests,gäste;" +
            "sistem,system,system;ayar,setting,einstellung;ayarlar,settings,einstellungen;kısayollar,shortcuts,tastenkürzel;tuşlar,buttons,tasten;sayfa,page,seite;klasör,folder,ordner;dosyalar,files,dateien;" +
            "çizim,drawing,zeichnung;kurgu,editing,schnitt;oyun,game,spiel;oyunlar,games,spiele;ofis,office,büro;iş,work,arbeit;ev,home,zuhause;genel,general,allgemein;medya,media,medien;ana,main,haupt;ve,and,und").Split(';').Select(x => x.Split(',')).ToArray();
        static readonly System.Globalization.CultureInfo[] Kulturler = new[] { "tr-TR", "en-US", "de-DE" }.Select(x => new System.Globalization.CultureInfo(x)).ToArray();
        public static string Cevir(string ad, int kaynak, int hedef)
        {
            if (kaynak == hedef) return ad;
            return Regex.Replace(ad, @"\p{L}+", m =>
            {
                string s = m.Value, kucuk = s.ToLower(Kulturler[kaynak]); var bulunan = Sozluk.FirstOrDefault(x => x[kaynak] == kucuk);
                if (bulunan == null) return s;
                string c = bulunan[hedef]; var kh = Kulturler[hedef];
                return s.Length > 1 && s == s.ToUpper(Kulturler[kaynak]) ? c.ToUpper(kh) : char.IsUpper(s[0]) ? c.Substring(0, 1).ToUpper(kh) + c.Substring(1) : c;
            });
        }
    }

    class TusAyar
    {
        public const int EnCokSutun = 50, EnCokSatir = 50;
        public static readonly string[] Kanallar = { "master", "a", "b", "c", "d", "e", "f", "g" };
        public int Sutun = 8, Satir = 6, SesAdim = 5, GainAdim = 1, EfektSes = 100;
        public string VmDosya = "";      // Voicemeeter Macro Buttons dosyası; boş: kendisi bulur
        public string EfektCikis = "";   // ses efektlerinin çalacağı cihaz; boş: Windows varsayılanı
        public bool Ustte = true;
        public class GirisSesi { public string Key = "", Ad = ""; }
        // Ayrı pencerenin görünüşü ve davranışı (Virtual Stream Deck'teki gibi)
        public int TusBoy = 104, KenarKalin = 1, Opaklik = 100;
        public int ArkaOpaklik = 100;
        public bool AdlarGizli;   // v12.0: üst alan (logo, sayfa adları) kapalı
        public int KapaliYer;      // adlar kapalıyken pencerenin yeri: 0 olduğu yerde, 1 sağ üst, 2 sol üst, 3 sağ alt, 4 sol alt
        // v8.0 kısayollar: 0 çerçeve, 1 pencere düğmeleri, 2 arka plan, 3 sayfa adlarını kapat, 4 hep üstte, 5 pencere ayarları,
        // 6 tuş penceresi aç / gizle, 7 farenin yanında aç, 8 boş tuşları gizle, 9 fare çıkınca gizle, 10 tuşa basınca gizle
        public string[] Kisa = { "Alt+D1", "Alt+D2", "Alt+D3", "Alt+D4", "Alt+D5", "Alt+D6", "Alt+D7", "Alt+D8", "Alt+D9", "Alt+D0", "Alt+Shift+D1" };
        public string Kisayol { get { return Kisa[6]; } set { Kisa[6] = value; } }
        public HashSet<int> MenuGizli = new HashSet<int>(), SimgeGizli = new HashSet<int>();   // tuş penceresinin / saatin yanındaki simgenin sağ tık menüsünde gösterilmeyen satırlar (kısayol numarasıyla)
        public bool Dugmeler = true, ArkaPlan = true, Cerceve = true, Imlecte, BosGizle, AyrilincaGizle, KullanincaGizle;
        // Boş renk: pencere programın koyu / açık temasına uyar (v1.3)
        public static string TemaZemini { get { return Tema.Koyu ? "#1E1E1E" : "#E9EDF2"; } }
        public string Zemin { get { return CerceveRenk != "" ? CerceveRenk : TemaZemini; } }
        // v3.20: tuş penceresi renk seçilmemişse programın zemin rengiyle aynı
        public static string PencereVarsayilan { get { var c = Tema.Zemin; return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); } }
        public string PencereZemini { get { return CerceveRenk != "" ? CerceveRenk : PencereVarsayilan; } }
        public string CerceveRenk = "", KenarRenk = "#BFBFBF";
        public string Konum = "";   // Konum: ayrı pencerenin yeri "x,y"
        // Sayfalar: her biri "satır,sütun" → tuş; sütun / satır azalınca gizlenen tuş silinmez. T = açık sayfa.
        public const int EnCokSayfa = 20;
        public List<Dictionary<string, VmixTus>> Sayfalar = new List<Dictionary<string, VmixTus>> { new Dictionary<string, VmixTus>() };
        public int Sayfa;
        public Dictionary<string, VmixTus> T { get { return Sayfalar[Math.Max(0, Math.Min(Sayfalar.Count - 1, Sayfa))]; } }
        // Tuşların bütün görevleri: basınca ve basılı tutunca çalışanlar
        public static IEnumerable<VmixTus> Gorevler(IEnumerable<VmixTus> tuslar) { foreach (var t in tuslar) { yield return t; if (t.Ikinci != null) yield return t.Ikinci; } }
        public void SayfaSayisi(int n) { while (Sayfalar.Count < Math.Min(EnCokSayfa, n)) Sayfalar.Add(new Dictionary<string, VmixTus>()); }
        public void SayfaSil()
        {
            if (Sayfalar.Count < 2 || Sayfa <= 0) return;   // 1. sayfa vMix sayfasıdır, yeri değişmez
            var acik = Acik;   // eski ortak ses seçimi silmeden önce dağıtılsın
            int no = Math.Max(0, Math.Min(Sayfalar.Count - 1, Sayfa));
            Sayfalar.RemoveAt(no);
            foreach (var t in Gorevler(Sayfalar.SelectMany(x => x.Values))) if (t.Tur == "sayfa" && t.Gecis == "sayfagit" && t.No > no + 1) t.No--;   // numaralar kayınca tuşlar aynı sayfaya gitsin
            Sayfa = Math.Max(0, Math.Min(Sayfalar.Count - 1, Sayfa));
        }

        // v1.4: sayfayı başka sıraya taşır. 1. sayfa vMix sayfasıdır: ne o taşınır ne yerine başkası geçer.
        public void SayfaTasi(int nereden, int nereye)
        {
            nereye = Math.Max(1, Math.Min(Sayfalar.Count - 1, nereye));
            if (nereden < 1 || nereden >= Sayfalar.Count || nereden == nereye) return;
            var acik = Acik;   // eski ortak ses seçimi taşımadan önce dağıtılsın
            var sira = Enumerable.Range(0, Sayfalar.Count).ToList(); sira.RemoveAt(nereden); sira.Insert(nereye, nereden);
            var yeni = sira.Select(i => Sayfalar[i]).ToList(); int gorunen = Math.Max(0, Math.Min(Sayfalar.Count - 1, Sayfa));
            foreach (var t in Gorevler(Sayfalar.SelectMany(x => x.Values))) if (t.Tur == "sayfa" && t.Gecis == "sayfagit" && t.No >= 1 && t.No <= sira.Count) t.No = sira.IndexOf(t.No - 1) + 1;   // tuşlar aynı sayfaya gitsin
            Sayfalar = yeni; Sayfa = sira.IndexOf(gorunen);
        }

        // v1.1: vMix sayfası hep 1. sayfadır. 1. sayfada vMix tuşu yoksa en çok vMix tuşu olan sayfa bir kez öne alınır; sonra sıra hiç değişmez.
        bool vmixSabit, haSabit;

        // v1.18: Home Assistant'ın kendi sayfası. Home Assistant tuşları ve kamera yalnız orada olur.
        public const string EvProgrami = "@homeassistant";
        public bool EvSayfasi { get { return AcikBilgi.Program == EvProgrami; } }
        public int EvSayfaNo() { for (int i = 1; i < Sayfalar.Count; i++) if (Bilgi(i).Program == EvProgrami) return i; return -1; }
        // Sayfada durabilecek tuş mu: Home Assistant sayfasında yalnız onun tuşları (ve sayfa okları, logo), öbürlerinde onlar olmaz
        public static bool Sigar(VmixTus t, bool evSayfasi) { return GorevSigar(t, evSayfasi) && (t.Ikinci == null || GorevSigar(t.Ikinci, evSayfasi)); }
        static bool GorevSigar(VmixTus t, bool evSayfasi) { return evSayfasi ? t.Tur == "ha" || t.Tur == "sayfa" || t.Tur == "sistem" && t.Gecis == "slogo" : t.Tur != "ha"; }
        // Sayfayı bir kez ekler; başka sayfalara konmuş Home Assistant tuşlarını oraya taşır
        public void EvSabitle()
        {
            int ev = EvSayfaNo();
            if (ev < 0)
            {
                bool gerekli = !haSabit || Sayfalar.Any(x => x.Values.Any(t => t.Tur == "ha"));
                haSabit = true;
                if (!gerekli || Sayfalar.Count >= EnCokSayfa) return;
                var acik = Acik;
                Sayfalar.Add(new Dictionary<string, VmixTus>()); ev = Sayfalar.Count - 1;
                var b = Bilgi(ev); b.Ad = "Home Assistant"; b.Program = EvProgrami;
            }
            haSabit = true;
            var hedef = Sayfalar[ev];
            foreach (var sayfa in Sayfalar.Where(x => x != hedef).ToList())
                foreach (var kv in sayfa.Where(x => x.Value.Tur == "ha").ToList())
                {
                    // Aynı yer boşsa oraya, değilse ilk boş tuşa
                    var yer = new[] { kv.Key }.Concat(Enumerable.Range(0, Satir).SelectMany(r => Enumerable.Range(0, Sutun).Select(c => Yer(r, c))))
                        .FirstOrDefault(y => !hedef.ContainsKey(y) || hedef[y].Tur == "");
                    if (yer == null) continue;
                    hedef[yer] = kv.Value; sayfa.Remove(kv.Key);
                }
        }
        public void VmixSabitle()
        {
            if (vmixSabit) return;
            vmixSabit = true;
            var vmix = new[] { "onizle", "yayin", "key", "islev", "komut", "video", "ptz", "keyon" };
            var sayi = Sayfalar.Select(x => x.Values.Count(t => vmix.Contains(t.Tur))).ToList();
            int no = sayi.IndexOf(sayi.Max());
            if (sayi[0] > 0 || no == 0) return;
            var acik = Acik;   // eski ortak ses seçimi taşımadan önce dağıtılsın
            Func<int, int> yeni = i => i == no ? 0 : i < no ? i + 1 : i;
            var s = Sayfalar[no]; Sayfalar.RemoveAt(no); Sayfalar.Insert(0, s);
            foreach (var t in Gorevler(Sayfalar.SelectMany(x => x.Values))) if (t.Tur == "sayfa" && t.Gecis == "sayfagit") t.No = yeni(t.No - 1) + 1;   // tuşlar aynı sayfaya gitsin
            Sayfa = yeni(Math.Max(0, Math.Min(Sayfalar.Count - 1, Sayfa)));
        }

        // v1.2: sayfanın adı ve bağlı olduğu program (sayfayla birlikte taşınır / silinir)
        public class SayfaBilgi { public string Ad = "", Program = "", Renk = "", Kisayol = ""; public int AdDil = -1; }   // AdDil: adın yazıldığı dil; -1 bilinmiyor. Renk: "" = sıraya göre
        readonly Dictionary<Dictionary<string, VmixTus>, SayfaBilgi> bilgiler = new Dictionary<Dictionary<string, VmixTus>, SayfaBilgi>();
        public SayfaBilgi Bilgi(int i) { SayfaBilgi x; if (!bilgiler.TryGetValue(Sayfalar[i], out x)) bilgiler[Sayfalar[i]] = x = new SayfaBilgi(); return x; }
        public SayfaBilgi AcikBilgi { get { return Bilgi(Math.Max(0, Math.Min(Sayfalar.Count - 1, Sayfa))); } }
        // Ad verilmemişse numara; 1. sayfa vMix sayfasıdır
        public string SayfaAdi(int i) { var b = Bilgi(i); return b.Ad != "" ? AdCeviri.Cevir(b.Ad, b.AdDil < 0 ? 0 : b.AdDil, Dil.K) : i == 0 ? "vMix" : (i + 1).ToString(); }
        public string[] SayfaAdlari() { return Enumerable.Range(0, Sayfalar.Count).Select(SayfaAdi).ToArray(); }

        // Ses çubukları her sayfanın kendisine aittir (v6.40): tuşların altında gösterilen kanallar ve girişler
        public class SayfaSesi { public HashSet<string> Ses = new HashSet<string>(); public List<GirisSesi> Girisler = new List<GirisSesi>(); public List<CihazSesi> Cihazlar = new List<CihazSesi>(); }
        // v1.7: ses sayfasında bilgisayarın mikrofonları ve hoparlörleri (vMix'siz)
        public class CihazSesi
        {
            public bool Giris; public string Id = "", Ad = "";
            public string Anahtar { get { return "pc:" + (Giris ? "i:" : "o:") + SesCihazi.Kimlik(Giris, Id, Ad); } }
        }
        public List<CihazSesi> Cihazlar { get { return Acik.Cihazlar; } set { Acik.Cihazlar = value; } }
        // Açık sayfa ses sayfası mı: Ses cihazı tuşu var, adı ses sayfası olduğunu söylüyor ya da cihaz seçilmiş
        public bool SesSayfasi
        {
            get { return Sayfa > 0 && (Cihazlar.Count > 0 || T.Values.Any(t => t.Tur == "cihaz") || Regex.IsMatch(AcikBilgi.Ad, @"\b(ses\w*|audio|sound|ton)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)); }
        }
        readonly Dictionary<Dictionary<string, VmixTus>, SayfaSesi> sesler = new Dictionary<Dictionary<string, VmixTus>, SayfaSesi>();
        bool sesSayfali;   // false: eski ayar, seçim bütün sayfalar için ortaktı
        SayfaSesi SayfaninSesi(Dictionary<string, VmixTus> sayfa) { SayfaSesi x; if (!sesler.TryGetValue(sayfa, out x)) sesler[sayfa] = x = new SayfaSesi(); return x; }
        SayfaSesi Acik { get { if (!sesSayfali) SesDagit(SayfaninSesi(Sayfalar[0])); return SayfaninSesi(T); } }
        public HashSet<string> Ses { get { return Acik.Ses; } set { Acik.Ses = value; } }
        public List<GirisSesi> Girisler { get { return Acik.Girisler; } set { Acik.Girisler = value; } }
        // Ortak seçimi vMix tuşu olan sayfalara verir (hiçbirinde yoksa ilk sayfaya)
        public void SesDagit(SayfaSesi ortak)
        {
            sesSayfali = true; sesler.Clear();
            var vmix = new[] { "onizle", "yayin", "key", "islev", "komut", "video", "ptz", "keyon", "panel" };
            var hedef = Sayfalar.Where(x => x.Values.Any(t => vmix.Contains(t.Tur))).ToList();
            if (hedef.Count == 0) hedef.Add(Sayfalar[0]);
            foreach (var h in hedef) sesler[h] = new SayfaSesi { Ses = new HashSet<string>(ortak.Ses), Girisler = ortak.Girisler.ToList() };
        }
        // Bütün sayfalar değişirken (yedek, hazır ayar) seçimler kaybolmasın
        public void SayfalariDegistir(List<Dictionary<string, VmixTus>> yeni, bool sirayla)
        {
            var ortak = new SayfaSesi { Ses = Ses, Girisler = Girisler };
            var eski = Sayfalar.Select(SayfaninSesi).ToList();
            var vmixli = eski.FirstOrDefault(x => x.Ses.Count + x.Girisler.Count > 0);
            Sayfalar = yeni; Sayfa = 0; vmixSabit = false;
            if (!sirayla) SesDagit(ortak.Ses.Count + ortak.Girisler.Count > 0 || vmixli == null ? ortak : vmixli);
            else { sesler.Clear(); for (int i = 0; i < yeni.Count && i < eski.Count; i++) sesler[yeni[i]] = eski[i]; }
            VmixSabitle();
        }

        // Tuş türü listesi: vMix sayfası ve öbür sayfalar. Panel, sayfa vMix Panel'e bağlıysa orada da çıkar
        public static List<string> Turler(bool vmixSayfasi, bool evSayfasi = false)
        {
            if (evSayfasi) return new List<string> { "", "ha", "sayfa", "logo" };
            var l = vmixSayfasi ? new List<string> { "", "onizle", "yayin", "islev", "panel", "vm", "altyazi", "sayfa", "sistem", "sensor", "logo" } : new List<string> { "", "cihaz", "sayfa", "sistem", "pencere", "sensor", "logo" };
            return l;
        }
        public static string Yer(int satir, int sutun) { return satir + "," + sutun; }
        // v1.4: sütun / satır sayısı elle değişince kenara bitişik sayfa tuşları (önceki, sonraki, sayfa numarası) yeni kenara taşınır.
        // Orada duran tuş, sayfa tuşunun boşalttığı yere geçer; sayı geri alınınca hepsi eski yerine döner.
        public void SutunDegistir(int yeni) { foreach (var s in Sayfalar) Kenarda(s, Sutun, yeni, true); Sutun = yeni; }
        public void SatirDegistir(int yeni) { foreach (var s in Sayfalar) Kenarda(s, Satir, yeni, false); Satir = yeni; }
        // Birer birer taşınır: hangi sırayla büyütülüp küçültülürse küçültülsün aynı sayıda tuşlar aynı yerde olsun
        static void Kenarda(Dictionary<string, VmixTus> s, int eski, int yeni, bool sutun) { for (int adim = yeni > eski ? 1 : -1; eski != yeni; eski += adim) KenaraTasi(s, eski, eski + adim, sutun); }
        static void KenaraTasi(Dictionary<string, VmixTus> s, int eski, int yeni, bool sutun)
        {
            Func<int, int, string> yer = (sira, i) => sutun ? Yer(sira, i) : Yer(i, sira);
            for (int sira = 0; sira < Math.Max(EnCokSutun, EnCokSatir); sira++)
            {
                int say = 0; VmixTus t;
                if (yeni > eski && s.TryGetValue(yer(sira, eski), out t) && t.Tur == "sayfa" && t.Gecis != "sayfagit") continue;   // ok zaten kenarın dışında (ızgara oklara dar gelmişti)
                while (say < eski && s.TryGetValue(yer(sira, eski - 1 - say), out t) && t.Tur == "sayfa" && t.Gecis != "sayfagit") say++;
                if (say == 0 || say > yeni) continue;
                var kaynak = Enumerable.Range(eski - say, say).ToList(); var hedef = Enumerable.Range(yeni - say, say).ToList();
                var oklar = kaynak.Select(i => s[yer(sira, i)]).ToList();
                var gidecek = hedef.Except(kaynak).ToList(); var bosalan = kaynak.Except(hedef).ToList();
                var yerinden = gidecek.Select(i => s.TryGetValue(yer(sira, i), out t) ? t : null).ToList();
                foreach (int i in kaynak.Concat(hedef)) s.Remove(yer(sira, i));
                for (int i = 0; i < say; i++) s[yer(sira, hedef[i])] = oklar[i];
                for (int i = 0; i < bosalan.Count; i++) if (yerinden[i] != null) s[yer(sira, bosalan[i])] = yerinden[i];
            }
        }
        public VmixTus Al(string yer) { VmixTus t; return T.TryGetValue(yer, out t) ? t : null; }
        public static bool ListeMi(VmixTus t) { return t != null && t.Tur == "sensor" && t.Gecis == "liste"; }
        // v2.3: liste tuşu (genişlik No, yükseklik Sure) sağındaki ve altındaki BOŞ tuş yerlerini de kaplar; dolu tuşu örtmez
        public void Alan(int r, int c, out int en, out int boy)
        {
            var yer = Yer(r, c); var l = Kaplananlar().Where(x => x.Value == yer).Select(x => x.Key.Split(',')).ToList();
            en = l.Count == 0 ? 1 : Math.Max(1, l.Max(p => int.Parse(p[1]) - c + 1)); boy = l.Count == 0 ? 1 : Math.Max(1, l.Max(p => int.Parse(p[0]) - r + 1));
        }
        // Liste tuşlarının örttüğü boş yerler -> listenin yeri (okuma sırasıyla; önce gelen alır)
        public Dictionary<string, string> Kaplananlar()
        {
            var d = new Dictionary<string, string>();
            foreach (var x in T.Where(kv => ListeMi(kv.Value)).Select(kv => kv.Key.Split(',')).Select(p => new[] { int.Parse(p[0]), int.Parse(p[1]) }).OrderBy(p => p[0]).ThenBy(p => p[1]))
            {
                int r = x[0], c = x[1], en = 1, boy = 1; var t = Al(Yer(r, c)); string yer = Yer(r, c);
                if (r >= Satir || c >= Sutun || d.ContainsKey(yer)) continue;
                Func<int, int, bool> bos = (y, z) => { var o = Al(Yer(y, z)); return (o == null || o.Tur == "") && !d.ContainsKey(Yer(y, z)); };
                while (en < t.No && c + en < Sutun && bos(r, c + en)) en++;
                while (boy < Math.Max(1, t.Sure) && r + boy < Satir && Enumerable.Range(c, en).All(z => bos(r + boy, z))) boy++;
                for (int y = r; y < r + boy; y++) for (int z = c; z < c + en; z++) if (y != r || z != c) d[Yer(y, z)] = yer;
            }
            return d;
        }

        public List<string> Satirlar()
        {
            Func<string, string> tek = s => (s ?? "").Replace("\r", " ").Replace("\n", " ");
            var acik = Acik;   // eski ortak seçim sayfalara dağıtılmış olsun
            var l = new List<string>
            {
                "T|sutun|" + Sutun, "T|satir|" + Satir, "T|ustte|" + (Ustte ? 1 : 0), "T|konum|" + Konum,
                "T|tusBoy|" + TusBoy, "T|cerceve|" + (Cerceve ? 1 : 0), "T|arkaPlan|" + (ArkaPlan ? 1 : 0), "T|arkaOpaklik|" + ArkaOpaklik, "T|dugmeler|" + (Dugmeler ? 1 : 0), "T|adlarGizli|" + (AdlarGizli ? 1 : 0), "T|kapaliYer|" + KapaliYer, "T|zeminRenk|" + CerceveRenk, "T|kenarRenk|" + KenarRenk, "T|kenarKalin|" + KenarKalin, "T|opaklik|" + Opaklik, "T|kisa0|" + Kisa[0], "T|kisa1|" + Kisa[1], "T|kisa2|" + Kisa[2], "T|kisa3|" + Kisa[3], "T|kisa4|" + Kisa[4], "T|kisa5|" + Kisa[5], "T|kisa6|" + Kisa[6], "T|kisa7|" + Kisa[7], "T|kisa8|" + Kisa[8], "T|kisa9|" + Kisa[9], "T|kisa10|" + Kisa[10], "T|menuGizli|" + string.Join(",", MenuGizli), "T|simgeGizli|" + string.Join(",", SimgeGizli),
                "T|sesSayfali|1", "T|vmixSabit|" + (vmixSabit ? 1 : 0), "T|haSayfasi|" + (haSabit ? 1 : 0), "T|imlecte|" + (Imlecte ? 1 : 0), "T|bosGizle|" + (BosGizle ? 1 : 0), "T|ayrilincaGizle|" + (AyrilincaGizle ? 1 : 0), "T|kullanincaGizle|" + (KullanincaGizle ? 1 : 0), "T|sesAdim|" + SesAdim, "T|gainAdim|" + GainAdim, "T|efektSes|" + EfektSes, "T|efektCikis|" + EfektCikis, "T|vmDosya|" + VmDosya
            };
            for (int sn = 0; sn < Sayfalar.Count; sn++)
            {
                var x = SayfaninSesi(Sayfalar[sn]); var on = sn == 0 ? "T|" : "T|s" + sn + ".";
                var b = Bilgi(sn);
                if (b.Ad != "") l.Add(on + "sayfaAd|" + tek(b.Ad));
                if (b.Ad != "" && b.AdDil >= 0) l.Add(on + "sayfaAdDil|" + b.AdDil);
                if (b.Program != "") l.Add(on + "sayfaProgram|" + tek(b.Program));
                if (b.Kisayol != "") l.Add(on + "sayfaKisa|" + b.Kisayol);
                if (b.Renk != "") l.Add(on + "sayfaRenk|" + b.Renk);
                l.Add(on + "ses|" + string.Join(",", Kanallar.Where(k => x.Ses.Contains(k))));
                for (int i = 0; i < x.Girisler.Count; i++) l.Add(on + "giris" + i + "|" + tek(x.Girisler[i].Key) + "|" + tek(x.Girisler[i].Ad));
                for (int i = 0; i < x.Cihazlar.Count; i++) l.Add(on + "cihazSes" + i + "|" + (x.Cihazlar[i].Giris ? "1|" : "0|") + tek(x.Cihazlar[i].Id) + "|" + tek(x.Cihazlar[i].Ad));
            }
            if (Sayfalar.Count > 1) { l.Add("T|sayfaSayisi|" + Sayfalar.Count); l.Add("T|sayfa|" + Sayfa); }
            for (int sn = 0; sn < Sayfalar.Count; sn++)
            {
                var on = sn == 0 ? "" : "s" + sn + ".";   // ilk sayfa eski biçimde kalır
                foreach (var kv in Sayfalar[sn].Where(x => x.Value.Tur != "").OrderBy(x => x.Key))
                {
                    l.Add("T|" + on + "k" + kv.Key + "|" + string.Join("|", kv.Value.Tur, kv.Value.No, kv.Value.Gecis, kv.Value.Sure, kv.Value.Resim, kv.Value.Tur == "sistem" ? Uri.EscapeDataString(kv.Value.Giris ?? "") : tek(kv.Value.Giris), tek(kv.Value.Ad)));
                    if (kv.Value.Yazi.Trim() != "") l.Add("T|" + on + "y" + kv.Key + "|" + tek(kv.Value.Yazi.Trim()));
                    if (kv.Value.Boy != 100) l.Add("T|" + on + "b" + kv.Key + "|" + kv.Value.Boy);
                    var iki = kv.Value.Ikinci;   // "i": ikinci görev, "j": onun adı (kamera görüntüsünün başlığı)
                    if (iki == null || iki.Tur == "") continue;
                    l.Add("T|" + on + "i" + kv.Key + "|" + string.Join("|", iki.Tur, iki.No, iki.Gecis, iki.Sure, iki.Resim, iki.Tur == "sistem" ? Uri.EscapeDataString(iki.Giris ?? "") : tek(iki.Giris), tek(iki.Ad)));
                    if (iki.Yazi.Trim() != "") l.Add("T|" + on + "j" + kv.Key + "|" + tek(iki.Yazi.Trim()));
                }
            }
            return l;
        }

        void TusOku(string ad, string deger)
        {
            if (Regex.IsMatch(ad, @"^y\d+,\d+$")) { var t = Al(ad.Substring(1)); if (t != null) t.Yazi = deger; }   // tuşun kendi satırından sonra gelir
            else if (Regex.IsMatch(ad, @"^b\d+,\d+$")) { var t = Al(ad.Substring(1)); int boy; if (t != null && int.TryParse(deger, out boy)) t.Boy = Math.Max(VmixTus.EnKucukBoy, Math.Min(VmixTus.EnBuyukBoy, boy)); }
            else if (Regex.IsMatch(ad, @"^j\d+,\d+$")) { var t = Al(ad.Substring(1)); if (t != null && t.Ikinci != null) t.Ikinci.Yazi = deger; }
            else if (Regex.IsMatch(ad, @"^[ki]\d+,\d+$"))
            {
                var p = deger.Split(new[] { '|' }, 7); int no, sure, resim;
                if (p.Length != 7 || !new[] { "onizle", "yayin", "key", "islev", "komut", "video", "ptz", "keyon", "panel", "efekt", "vm", "ses", "altyazi", "cihaz", "sayfa", "sistem", "ha", "sensor" }.Contains(p[0]) || !int.TryParse(p[1], out no) || !int.TryParse(p[3], out sure) || !int.TryParse(p[4], out resim)) return;
                var yeni = new VmixTus
                {
                    Tur = p[0], No = p[0] == "ptz" ? Math.Max(0, Math.Min(Ptz.EnCok, no)) : Math.Max(1, Math.Min(p[0] == "vm" ? Voicemeeter.EnCok : p[0] == "sayfa" ? TusAyar.EnCokSayfa : 8, no)), Gecis = VmixMotor.Gecisler.Any(g => g[0] == p[2]) || VmixMotor.Ekler.Any(g => g[0] == p[0] && g[1] == p[2]) ? p[2] : "cut",
                    Sure = Math.Max(0, Math.Min(60000, sure)), Resim = Math.Max(0, Math.Min(60, resim)), Giris = p[0] == "sistem" ? Uri.UnescapeDataString(p[5]) : p[5], Ad = p[6]
                };
                if (ad[0] == 'k') T[ad.Substring(1)] = yeni;
                else { var ana = Al(ad.Substring(1)); if (ana != null) ana.Ikinci = yeni; }
            }
        }

        public void Oku(string ad, string deger)
        {
            int n; bool sayi = int.TryParse(deger, out n);
            // Tuş satırı: "k r,c" ilk sayfaya, "sN.k r,c" N numaralı sayfaya gider (açık sayfa değişmez)
            var sm = Regex.Match(ad, @"^(?:s(\d{1,3})\.)?([kybij]\d+,\d+)$");
            if (sm.Success)
            {
                int hedef = sm.Groups[1].Success ? int.Parse(sm.Groups[1].Value) : 0; if (hedef >= EnCokSayfa) return;
                SayfaSayisi(hedef + 1); int eski = Sayfa; Sayfa = hedef; TusOku(sm.Groups[2].Value, deger); Sayfa = eski; return;
            }
            var bm = Regex.Match(ad, @"^(?:s(\d{1,3})\.)?(sayfaAd|sayfaAdDil|sayfaProgram|sayfaRenk|sayfaKisa)$");
            if (bm.Success)
            {
                int hedef = bm.Groups[1].Success ? int.Parse(bm.Groups[1].Value) : 0; if (hedef >= EnCokSayfa) return;
                SayfaSayisi(hedef + 1); if (bm.Groups[2].Value == "sayfaAd") Bilgi(hedef).Ad = deger; else if (bm.Groups[2].Value == "sayfaAdDil") Bilgi(hedef).AdDil = sayi && n >= 0 && n < Dil.Kodlar.Length ? n : -1; else if (bm.Groups[2].Value == "sayfaRenk") { if (Regex.IsMatch(deger, "^#[0-9A-Fa-f]{6}$")) Bilgi(hedef).Renk = deger; }
                else if (bm.Groups[2].Value == "sayfaKisa") Bilgi(hedef).Kisayol = deger;
                else Bilgi(hedef).Program = deger;
                return;
            }
            var sesm = Regex.Match(ad, @"^(?:s(\d{1,3})\.)?(ses|girisSes|giris\d+|cihazSes\d+)$");
            if (sesm.Success)
            {
                int hedef = sesm.Groups[1].Success ? int.Parse(sesm.Groups[1].Value) : 0; if (hedef >= EnCokSayfa) return;
                SayfaSayisi(hedef + 1); var x = SayfaninSesi(Sayfalar[hedef]); var ne = sesm.Groups[2].Value;
                if (ne == "ses") x.Ses = new HashSet<string>(deger.Split(',').Where(k => Kanallar.Contains(k)));
                else if (ne == "girisSes") { var p = deger.Split(new[] { '|' }, 3); if (p.Length == 3 && p[0] == "1") x.Girisler.Add(new GirisSesi { Key = p[1], Ad = p[2] }); }   // v6.5 ve öncesi: tek giriş
                else if (ne.StartsWith("cihazSes")) { var p = deger.Split(new[] { '|' }, 3); if (p.Length == 3) x.Cihazlar.Add(new CihazSesi { Giris = p[0] == "1", Id = p[1], Ad = p[2] }); }
                else { var p = deger.Split(new[] { '|' }, 2); if (p.Length == 2) x.Girisler.Add(new GirisSesi { Key = p[0], Ad = p[1] }); }
                return;
            }
            if (ad == "sesSayfali") sesSayfali = deger == "1";
            else if (ad == "vmixSabit") vmixSabit = deger == "1";
            else if (ad == "haSayfasi") haSabit = deger == "1";
            else if (ad == "sayfaSayisi" && sayi) SayfaSayisi(n);
            else if (ad == "sayfa" && sayi) Sayfa = Math.Max(0, Math.Min(EnCokSayfa - 1, n));
            else if (ad == "sutun" && sayi) Sutun = Math.Max(1, Math.Min(EnCokSutun, n));
            else if (ad == "satir" && sayi) Satir = Math.Max(1, Math.Min(EnCokSatir, n));
            else if (ad == "ustte") Ustte = deger == "1";
            else if (ad == "konum") Konum = deger;
            else if (ad == "tusBoy" && sayi) TusBoy = Math.Max(40, Math.Min(200, n));
            else if (ad == "cerceve") Cerceve = ArkaPlan = deger == "1";   // v4 ve öncesinde tek işaretti; arkaPlan satırı sonra gelir
            else if (ad == "arkaPlan") ArkaPlan = deger == "1";
            else if (ad == "dugmeler") Dugmeler = deger == "1";
            else if (ad == "arkaOpaklik" && sayi) ArkaOpaklik = Math.Max(10, Math.Min(100, n));
            else if (ad == "cerceveRenk") { CerceveRenk = Cikti.Hex(deger, "#1E1E1E"); if (CerceveRenk == "#1E1E1E") CerceveRenk = ""; }   // v1.2 ve öncesi: seçilmemişse #1E1E1E yazılıydı
            else if (ad == "zeminRenk") CerceveRenk = Cikti.Hex(deger, "");
            else if (ad == "kenarRenk") KenarRenk = Cikti.Hex(deger, "#BFBFBF");
            else if (ad == "kenarKalin" && sayi) KenarKalin = Math.Max(0, Math.Min(10, n));
            else if (ad == "opaklik" && sayi) Opaklik = Math.Max(20, Math.Min(100, n));
            else if (ad.StartsWith("kisa") && int.TryParse(ad.Substring(4), out n) && n >= 0 && n < Kisa.Length) Kisa[n] = deger;
            else if (ad == "adlarGizli") AdlarGizli = deger == "1";
            else if (ad == "kapaliYer" && sayi) KapaliYer = Math.Max(0, Math.Min(4, n));
            else if (ad == "menuGizli" || ad == "simgeGizli")
            {
                int no; var gizli = new HashSet<int>(deger.Split(',').Where(k => int.TryParse(k, out no)).Select(k => int.Parse(k)));
                if (ad == "simgeGizli") SimgeGizli = gizli; else { MenuGizli = gizli; SimgeGizli = new HashSet<int>(gizli); }   // v14 ayarında tek işaret iki menüye de geçer
            }
            else if (ad == "imlecte") Imlecte = deger == "1";
            else if (ad == "bosGizle") BosGizle = deger == "1";
            else if (ad == "ayrilincaGizle") AyrilincaGizle = deger == "1";
            else if (ad == "kullanincaGizle") KullanincaGizle = deger == "1";
            else if (ad == "sesAdim" && sayi) SesAdim = Math.Max(1, Math.Min(25, n));
            else if (ad == "gainAdim" && sayi) GainAdim = Math.Max(1, Math.Min(12, n));
            else if (ad == "efektSes" && sayi) EfektSes = Math.Max(0, Math.Min(100, n));
            else if (ad == "efektCikis") EfektCikis = deger;
            else if (ad == "vmDosya") VmDosya = deger;
        }
    }

    // vMix'le konuşan arka plan: durumu okur, küçük görüntüleri çeker, komutları sırayla gönderir. Arayüz yalnızca Son'a bakar.
    static class VmixMotor
    {
        public const int EnCokGain = 24;

        public class Seviye
        {
            public int Yuzde = -1, Gain = -1;        // -1: ses / gain yok
            public bool Sessiz, Goruntu, Cagri, Onizlemede, Yayinda, Oynuyor, Dongu;
            public long Sure, Konum;                   // video uzunluğu ve konumu (ms)
            public string Ad = "", No = "", CagriNo = "";
            public HashSet<string> Katman = new HashSet<string>();   // girişin yayında açık olduğu overlay numaraları
            public HashSet<string> KatmanOn = new HashSet<string>();   // yalnız Preview'de açık olduğu overlay numaraları
        }

        public class Durum
        {
            public Dictionary<string, Seviye> D;     // "master", "a"…"g", "giris:<key>"; null = vMix'e ulaşılamıyor
            public List<string[]> Gecis = new List<string[]>();   // vMix'teki geçiş düğmeleri: numara, efekt, süre
            public string Uyari = "bekle";           // "" iyi; bekle, web, kapali, yanit, ag
            public bool[] Kanallar = new bool[5];   // stream 1…5 açık mı
            public bool Kayit, Stream, TamEkran;
        }

        public class Kare { public Bitmap Tam, Kirpik; public bool Kucuk; }   // Kirpik: siyah boşluğu atılmış hali, tamamen karanlıksa null; Kucuk: grafik ekranın %40'ından az

        // v6.12: geçiş dışındaki tuşlar: tür, ayardaki değer, vMix fonksiyonu
        public static readonly string[][] Ekler =
        {
            new[] { "komut", "kayit", "StartRecording" }, new[] { "komut", "stream", "StartStreaming" }, new[] { "komut", "tamekran", "Fullscreen" },
            new[] { "video", "oynat", "PlayPause" }, new[] { "video", "basa", "Restart" }, new[] { "video", "dongu", "Loop" },
            new[] { "ptz", "git", "" },  // vMix'e değil kameraya gider
            new[] { "keyon", "goster", "PreviewOverlayInput" },
            // panelin kendi düğmeleri (vMix gerekmez)
            new[] { "efekt", "cal", "" },
            new[] { "vm", "dugme", "" },
            // vMix mikrofon: seçilen girişlerin sesi aç / kapat
            new[] { "ses", "ackapat", "" },
            // Canlı Altyazı programı ve Windows ses cihazları (vMix gerekmez)
            new[] { "altyazi", "ca_baslat", "" }, new[] { "altyazi", "ca_dil", "" }, new[] { "altyazi", "ca_hedef", "" }, new[] { "altyazi", "ca_kayit", "" }, new[] { "altyazi", "ca_serit", "" },
            new[] { "altyazi", "ca_buyut", "" }, new[] { "altyazi", "ca_kucult", "" }, new[] { "altyazi", "ca_alt", "" }, new[] { "altyazi", "ca_ust", "" }, new[] { "altyazi", "ca_ara", "" },
            new[] { "altyazi", "ca_orijinal", "" }, new[] { "altyazi", "ca_kaynak", "" }, new[] { "altyazi", "ca_takip", "" }, new[] { "altyazi", "ca_kilit", "" }, new[] { "altyazi", "ca_temizle", "" },
            new[] { "cihaz", "cgiris", "" }, new[] { "cihaz", "ccikis", "" },
            new[] { "ha", "varlik", "" }, new[] { "ha", "betik", "" }, new[] { "ha", "gosterge", "" }, new[] { "ha", "arti", "" }, new[] { "ha", "eksi", "" }, new[] { "ha", "lamba", "" },
            new[] { "sensor", "tek", "" }, new[] { "sensor", "buyuk", "" }, new[] { "sensor", "liste", "" },
            // Stream Deck'in kendi eylemleri (vMix gerekmez)
            new[] { "sistem", "sprogram", "" }, new[] { "sistem", "sdosya", "" }, new[] { "sistem", "sweb", "" }, new[] { "sistem", "skisayol", "" }, new[] { "sistem", "smetin", "" }, new[] { "sistem", "slogo", "" },
            new[] { "sistem", "mplay", "" }, new[] { "sistem", "msonraki", "" }, new[] { "sistem", "monceki", "" }, new[] { "sistem", "msesac", "" }, new[] { "sistem", "mseskis", "" }, new[] { "sistem", "msessiz", "" },
            new[] { "sistem", "wsol", "" }, new[] { "sistem", "wsag", "" }, new[] { "sistem", "wust", "" }, new[] { "sistem", "walt", "" }, new[] { "sistem", "wsol13", "" }, new[] { "sistem", "worta13", "" }, new[] { "sistem", "wsag13", "" }, new[] { "sistem", "wust13", "" }, new[] { "sistem", "wortay13", "" }, new[] { "sistem", "walt13", "" }, new[] { "sistem", "wtam", "" }, new[] { "sistem", "wozel", "" },
            // tuş sayfaları arasında geçiş
            new[] { "sayfa", "sayfagit", "" }, new[] { "sayfa", "sayfaileri", "" }, new[] { "sayfa", "sayfageri", "" }, new[] { "sayfa", "sayfano", "" },
            new[] { "panel", "kart", "" },
            new[] { "panel", "isimlik", "" }, new[] { "panel", "aboneoynat", "" }, new[] { "panel", "aboneses", "" }, new[] { "panel", "abonedongu", "" },
            new[] { "panel", "hazir", "" }, new[] { "panel", "hazironceki", "" }, new[] { "panel", "hazirsonraki", "" }, new[] { "panel", "haziruygula", "" },
            new[] { "panel", "kayanyavas", "" }, new[] { "panel", "kayanhizli", "" }, new[] { "panel", "bosyeronceki", "" }, new[] { "panel", "bosyersonraki", "" }, new[] { "panel", "kayan", "" }, new[] { "panel", "canli", "" }, new[] { "panel", "ust", "" }, new[] { "panel", "yer", "" }, new[] { "panel", "saat", "" }
        };
        public static string EkAdi(string id)
        {
            if (PanelTus.Ad(id) != null) return "Panel: " + PanelTus.UzunAd(id);
            if (id.StartsWith("ca_")) return CanliAltyazi.UzunAd(id.Substring(3));
            if (id == "varlik") return Dil.T("Aç / kapat", "On / off", "Ein / aus");
            if (id == "betik") return Dil.T("Aç / kapat, iki betikle", "On / off with two scripts", "Ein / aus mit zwei Skripten");
            if (id == "gosterge") return Dil.T("Gösterge", "Display", "Anzeige");
            if (id == "arti") return Dil.T("Değer artır (+)", "Increase value (+)", "Wert erhöhen (+)");
            if (id == "eksi") return Dil.T("Değer azalt (−)", "Decrease value (−)", "Wert verringern (−)");
            if (id == "lamba") return Dil.T("DMX Lamba seçimi (1, 2, ikisi)", "DMX lamp select (1, 2, both)", "DMX-Lampe wählen (1, 2, beide)");
            if (id == "tek") return Dil.T("Tek değer", "Single value", "Ein Wert");
            if (id == "buyuk") return Dil.T("Tek değer, adsız (büyük)", "Single value, no name (large)", "Ein Wert ohne Namen (groß)");
            if (id == "liste") return Dil.T("Liste", "List", "Liste");
            if (id == "ackapat") return Dil.T("Mikrofon: ses aç / kapat", "Microphone: audio on / off", "Mikrofon: Ton ein / aus");
            if (Sistem.Liste.Any(x => x[0] == id)) return Sistem.UzunAd(id);
            if (id == "sayfagit") return Dil.T("Sayfaya git", "Go to page", "Zu Seite gehen");
            if (id == "sayfaileri") return Dil.T("Sonraki sayfa", "Next page", "Nächste Seite");
            if (id == "sayfageri") return Dil.T("Önceki sayfa", "Previous page", "Vorige Seite");
            if (id == "sayfano") return Dil.T("Açık sayfanın numarasını göster", "Show the current page number", "Aktuelle Seitennummer anzeigen");
            if (id == "cgiris") return Dil.T("Mikrofon / giriş seç", "Select microphone / input", "Mikrofon / Eingang wählen");
            if (id == "ccikis") return Dil.T("Kulaklık / hoparlör seç", "Select headphones / speaker", "Kopfhörer / Lautsprecher wählen");
            return id == "dugme" ? Dil.T("Voicemeeter düğmesi", "Voicemeeter button", "Voicemeeter-Taste")
                : id == "cal" ? Dil.T("Ses efekti çal", "Play sound effect", "Soundeffekt abspielen")
                : id == "goster" ? Dil.T("Key ön izleme (Preview'de göster)", "Key preview (show in Preview)", "Key-Vorschau (in Preview zeigen)")
                : id == "git" ? Dil.T("PTZ kamera: pozisyona git", "PTZ camera: go to preset", "PTZ-Kamera: Position anfahren")
                : id == "kayit" ? Dil.T("Kayıt başlat / durdur", "Start / stop recording", "Aufnahme starten / stoppen")
                : id == "stream" ? Dil.T("Stream başlat / durdur", "Start / stop streaming", "Stream starten / stoppen")
                : id == "tamekran" ? Dil.T("Tam ekran aç / kapat", "Fullscreen on / off", "Vollbild ein / aus")
                : id == "oynat" ? Dil.T("Video: oynat / duraklat", "Video: play / pause", "Video: Start / Pause")
                : id == "basa" ? Dil.T("Video: başa al", "Video: restart", "Video: zum Anfang")
                : Dil.T("Video: döngü", "Video: loop", "Video: Schleife");
        }

        // Ayardaki değer, vMix fonksiyonu
        public static readonly string[][] Gecisler =
        {
            new[] { "cut", "Cut" }, new[] { "fade", "Fade" }, new[] { "stinger", "Stinger" }, new[] { "merge", "Merge" }, new[] { "wipe", "Wipe" }, new[] { "wipereverse", "WipeReverse" },
            new[] { "verticalwipe", "VerticalWipe" }, new[] { "verticalwipereverse", "VerticalWipeReverse" }, new[] { "slide", "Slide" }, new[] { "slidereverse", "SlideReverse" },
            new[] { "verticalslide", "VerticalSlide" }, new[] { "verticalslidereverse", "VerticalSlideReverse" }, new[] { "fly", "Fly" }, new[] { "flyrotate", "FlyRotate" }, new[] { "zoom", "Zoom" },
            new[] { "crosszoom", "CrossZoom" }, new[] { "cube", "Cube" }, new[] { "cubezoom", "CubeZoom" }, new[] { "barndoor", "BarnDoor" }
        };
        public static string GecisFonksiyon(string g) { return Gecisler.First(x => x[0] == g)[1]; }
        public static string GecisAdi(string g) { return Regex.Replace(GecisFonksiyon(g), "(?<=[a-z])(?=[A-Z])", " "); }

        public static volatile Durum Son = new Durum();
        public static volatile string Kok = "http://127.0.0.1:8088/api/";
        public static volatile int Surum;            // her değişiklikte artar; arayüz buna bakıp yeniden çizer
        public static volatile Dictionary<string, int> Istenen = new Dictionary<string, int>();   // küçük görüntüsü istenen girişler → saniye
        static volatile bool calis;
        static bool basladi;
        static readonly object kilit = new object();
        static readonly AutoResetEvent uyan = new AutoResetEvent(false), komutVar = new AutoResetEvent(false), sesVar = new AutoResetEvent(false);
        static readonly Dictionary<string, Kare> kareler = new Dictionary<string, Kare>();
        static readonly List<Kare> atik = new List<Kare>();
        static readonly Queue<Is> isler = new Queue<Is>();
        static readonly Dictionary<string, SesIsi> sesler = new Dictionary<string, SesIsi>();
        static readonly Dictionary<string, DateTime> hatalar = new Dictionary<string, DateTime>();

        class Is { public string Yer, Sorgu, Kok; public DateTime At; }
        class SesIsi { public string Kanal, Kok; public bool Gain, Bekliyor; public int Hedef; public DateTime At; }

        // Pencere ya da sekme açıkken çalışır; kapalıyken vMix'e hiç sorulmaz
        public static void Calistir(bool ac)
        {
            if (ac == calis) return;
            calis = ac;
            if (!ac) return;   // son durum ve görüntüler durur: pencere kısayolla yeniden açılınca hemen dolu gelir
            Surum++;
            if (!basladi)
            {
                basladi = true;
                ServicePointManager.DefaultConnectionLimit = Math.Max(16, ServicePointManager.DefaultConnectionLimit);   // görüntü çekilirken tuş komutu sırada beklemesin
                foreach (var is_ in new ThreadStart[] { DurumDongusu, ResimDongusu, KomutDongusu, SesDongusu }) new Thread(is_) { IsBackground = true }.Start();
            }
            uyan.Set();
        }

        static string Al(string url, int ms)
        {
            var r = (HttpWebRequest)WebRequest.Create(url);
            r.Proxy = null; r.Timeout = ms; r.ReadWriteTimeout = ms;
            using (var y = r.GetResponse())
            using (var s = new StreamReader(y.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd();
        }

        // ---- Durum ----
        public static Durum Coz(string xml)
        {
            var x = new System.Xml.XmlDocument { XmlResolver = null };
            x.LoadXml(xml);
            var s = new Durum { D = new Dictionary<string, Seviye>(), Uyari = "" };
            Action<System.Xml.XmlElement, Seviye> ses = (e, v) =>
            {
                double d; var st = System.Globalization.NumberStyles.Float; var I = System.Globalization.CultureInfo.InvariantCulture;
                // XML'deki değer genlik (0–100); vMix'teki sürgü = genlik^0,25
                if (double.TryParse(e.GetAttribute("volume"), st, I, out d)) v.Yuzde = (int)Math.Round(Math.Pow(Math.Max(0, Math.Min(100, d)) / 100, 0.25) * 100);
                if (double.TryParse(e.GetAttribute("gainDb"), st, I, out d)) v.Gain = (int)Math.Round(d);
                v.Sessiz = string.Equals(e.GetAttribute("muted"), "True", StringComparison.OrdinalIgnoreCase);
            };
            foreach (System.Xml.XmlNode n in x.SelectNodes("/vmix/audio/*"))
            {
                var e = n as System.Xml.XmlElement; if (e == null) continue;
                string ad = e.Name == "master" ? "master" : e.Name.StartsWith("bus") ? e.Name.Substring(3).ToLowerInvariant() : "";
                if (!TusAyar.Kanallar.Contains(ad)) continue;
                var v = new Seviye(); ses(e, v); s.D[ad] = v;
            }
            Func<string, string> metin = yol => { var n = x.SelectSingleNode(yol); return n == null ? "" : n.InnerText.Trim(); };
            string oniz = metin("/vmix/preview"), yayin = metin("/vmix/active");
            Func<string, bool> acik = yol => string.Equals(metin(yol), "True", StringComparison.OrdinalIgnoreCase);
            s.Kayit = acik("/vmix/recording"); s.Stream = acik("/vmix/streaming");
            // Birden çok yayın hedefi varken vMix açık olanları channel1="True" … diye ayrıca yazar; yoksa tek hedef 1. stream'dir
            var yn = x.SelectSingleNode("/vmix/streaming") as System.Xml.XmlElement;
            bool kanalli = yn != null && yn.Attributes.OfType<System.Xml.XmlAttribute>().Any(a => a.Name.StartsWith("channel"));
            for (int i = 0; i < s.Kanallar.Length; i++)
                s.Kanallar[i] = kanalli ? string.Equals(yn.GetAttribute("channel" + (i + 1)), "True", StringComparison.OrdinalIgnoreCase) : i == 0 && s.Stream; s.TamEkran = acik("/vmix/fullscreen");
            var katmanlar = x.SelectNodes("/vmix/overlays/overlay").OfType<System.Xml.XmlElement>().ToList();
            foreach (System.Xml.XmlNode n in x.SelectNodes("/vmix/inputs/input"))
            {
                var e = n as System.Xml.XmlElement; if (e == null || e.GetAttribute("key") == "") continue;
                var v = new Seviye
                {
                    Ad = e.GetAttribute("title"), No = e.GetAttribute("number"), CagriNo = e.GetAttribute("callPassword"),
                    Goruntu = e.GetAttribute("type") != "Audio", Cagri = e.GetAttribute("type") == "VideoCall"
                };
                ses(e, v);
                long ms;
                v.Oynuyor = e.GetAttribute("state") == "Running"; v.Dongu = string.Equals(e.GetAttribute("loop"), "True", StringComparison.OrdinalIgnoreCase);
                if (long.TryParse(e.GetAttribute("duration"), out ms)) v.Sure = ms;
                if (long.TryParse(e.GetAttribute("position"), out ms)) v.Konum = ms;
                v.Onizlemede = v.No != "" && v.No == oniz; v.Yayinda = v.No != "" && v.No == yayin;
                foreach (var k in katmanlar) if (v.No != "" && k.InnerText.Trim() == v.No) (string.Equals(k.GetAttribute("preview"), "True", StringComparison.OrdinalIgnoreCase) ? v.KatmanOn : v.Katman).Add(k.GetAttribute("number"));
                s.D["giris:" + e.GetAttribute("key")] = v;
            }
            foreach (System.Xml.XmlNode n in x.SelectNodes("/vmix/transitions/transition"))
            {
                var e = n as System.Xml.XmlElement; if (e != null) s.Gecis.Add(new[] { e.GetAttribute("number"), e.GetAttribute("effect"), e.GetAttribute("duration") });
            }
            return s;
        }

        // vMix Call girişinin adına vMix her seferinde değişen arama numarasını ekler; uzantıyı da göstermeyiz
        public static string Sade(string ad, string cagriNo)
        {
            string s = Regex.Replace(ad ?? "", @"^Offline\s*-\s*", "", RegexOptions.IgnoreCase).Trim();
            if (!string.IsNullOrEmpty(cagriNo) && s.EndsWith(cagriNo)) s = s.Substring(0, s.Length - cagriNo.Length).Trim();
            else if (cagriNo == null) s = Regex.Replace(s, @"\s+\d{6,}$", "").Trim();
            s = Regex.Replace(s, @"\.(png|jpe?g|bmp|gif|tga|tiff?|psd|webp|mov|mp4|m4v|avi|mkv|mpe?g|mts|ts|mxf|wmv|webm|mp3|wav|m4a|gtzip|gtxml|xaml|pptx?)$", "", RegexOptions.IgnoreCase).Trim();
            return s == "" ? ad ?? "" : s;
        }

        static string CagriAdi(string ad, string no) { return Regex.Replace(Sade(ad, no), @"\s+(vmix\s+)?call$", "", RegexOptions.IgnoreCase).Trim().ToUpper(new System.Globalization.CultureInfo("tr-TR")); }

        // Önce key; yoksa aynı isimli TEK giriş. Aynı isimde birden çok giriş varsa seçmez.
        public static string Bul(Durum s, string key, string ad, bool sesli, out bool birden)
        {
            birden = false;
            if (s.D == null || (key == "" && ad == "")) return null;
            if (s.D.ContainsKey("giris:" + key)) return "giris:" + key;
            if (ad == "") return null;
            var l = s.D.Where(g => g.Key.StartsWith("giris:") && (!sesli || g.Value.Yuzde >= 0)).ToList();
            var ayni = l.Where(g => g.Value.Ad == ad).Select(g => g.Key).ToList();
            if (ayni.Count == 0) { string a = CagriAdi(ad, null); ayni = l.Where(g => g.Value.Cagri && CagriAdi(g.Value.Ad, g.Value.CagriNo) == a).Select(g => g.Key).ToList(); }
            birden = ayni.Count > 1;
            return ayni.Count == 1 ? ayni[0] : null;
        }

        static void DurumDongusu()
        {
            int kac = 0;
            while (true)
            {
                if (!calis) { uyan.WaitOne(); continue; }
                string kok = Kok; Durum s = null;
                try { s = Coz(Al(kok, 1500)); kac = 0; }
                catch { kac++; }
                if (s == null && kac > 1) s = new Durum { Uyari = Neden(kok) };   // tek seferlik gecikmede uyarı yanıp sönmesin
                if (s != null) { Son = s; Surum++; }
                uyan.WaitOne(500);
            }
        }

        // Görüntüyü vMix bu bilgisayardaki bir dosyaya yazar; vMix başka bilgisayardaysa alınamaz
        public static bool Yerel(string kok)
        {
            try
            {
                string h = new Uri(kok).Host; IPAddress ip;
                if (h == "localhost" || string.Equals(h, Environment.MachineName, StringComparison.OrdinalIgnoreCase)) return true;
                if (!IPAddress.TryParse(h, out ip)) return false;
                return IPAddress.IsLoopback(ip) || System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().SelectMany(n => n.GetIPProperties().UnicastAddresses).Any(a => a.Address.Equals(ip));
            }
            catch { return false; }
        }

        static string Neden(string kok)
        {
            if (!Yerel(kok)) return "ag";
            try
            {
                using (var c = new TcpClient())
                {
                    var u = new Uri(kok); var b = c.BeginConnect(u.Host, u.Port, null, null);
                    if (b.AsyncWaitHandle.WaitOne(1000) && c.Connected) return "yanit";
                }
                foreach (var ad in new[] { "vMix64", "vMix" })
                {
                    var l = Process.GetProcessesByName(ad); foreach (var p in l) p.Dispose();
                    if (l.Length > 0) return "web";
                }
                return "kapali";
            }
            catch { return "ag"; }
        }

        public static string UyariMetni(string u)
        {
            return u == "web" ? Dil.T("vMix açık ama Web Controller kapalı: vMix'te Settings → Web Controller'ı açın", "vMix is running but Web Controller is off: turn on Settings → Web Controller in vMix", "vMix läuft, aber der Web Controller ist aus: in vMix Settings → Web Controller einschalten")
                : u == "kapali" ? ""   // v35.0: vMix kapalıyken uyarı gösterilmez
                : u == "yanit" ? Dil.T("vMix cevap vermiyor", "vMix does not respond", "vMix antwortet nicht")
                : u == "ag" ? Dil.T("vMix'e ulaşılamıyor: adresi vMix sekmesinden kontrol edin", "vMix cannot be reached: check the address on the vMix tab", "vMix nicht erreichbar: Adresse im Reiter vMix prüfen")
                : u == "bekle" ? Dil.T("vMix'e bağlanılıyor…", "Connecting to vMix…", "Verbindung zu vMix…") : "";
        }

        // ---- Komutlar: basıldıkları sırayla gider ----
        public static string TusSorgusu(VmixTus t, Durum s)
        {
            if (t.GirisIster)
            {
                bool birden; string k = Bul(s, t.Giris, t.Ad, false, out birden);
                if (k == null && (s.D != null || t.Giris == "")) return null;
                return "?Function=" + (t.Tur == "video" ? Ekler.First(x => x[0] == "video" && x[1] == t.Gecis)[2] : t.Tur == "key" ? "OverlayInput" + t.No : t.Tur == "keyon" ? "PreviewOverlayInput" + t.No : t.Tur == "yayin" ? "CutDirect" : "PreviewInput") + "&Input=" + Uri.EscapeDataString(k == null ? t.Giris : k.Substring(6));
            }
            if (t.Tur == "komut") return "?Function=" + Ekler.First(x => x[0] == "komut" && x[1] == t.Gecis)[2] + StreamEki(t);
            if (t.Tur != "islev") return null;
            if (t.Gecis == "cut") return "?Function=Cut";
            if (t.Gecis == "stinger") return "?Function=Stinger" + Math.Min(4, t.No);
            string f = GecisFonksiyon(t.Gecis);
            if (t.Sure == 0)
            {
                var d = s.Gecis.FirstOrDefault(g => string.Equals(g[1], f, StringComparison.OrdinalIgnoreCase));
                if (d != null) return "?Function=Transition" + d[0];
            }
            return "?Function=" + f + "&Duration=" + (t.Sure == 0 ? 1000 : t.Sure);
        }

        // Geçiş tuşunun süresi (ms): elle verilen, yoksa vMix'teki aynı geçiş düğmesininki, o da yoksa 1000. 0: süresi olmayan tuş / bilinmiyor
        public static int GecisSuresi(VmixTus t, Durum s)
        {
            if (t.Tur != "islev" || t.Gecis == "cut" || t.Gecis == "stinger") return 0;
            if (t.Sure > 0) return t.Sure;
            if (s.D == null) return 0;
            var d = s.Gecis.FirstOrDefault(g => string.Equals(g[1], GecisFonksiyon(t.Gecis), StringComparison.OrdinalIgnoreCase));
            int ms; return d != null && int.TryParse(d[2], out ms) && ms > 0 ? ms : 1000;
        }

        // Mikrofon tuşu: seçili girişler (Giris "key;key", Ad aynı sırada)
        public const char AdAyraci = '\u001f';
        public static List<KeyValuePair<string, Seviye>> Mikrofonlar(VmixTus t, Durum s)
        {
            var l = new List<KeyValuePair<string, Seviye>>();
            if (s.D == null || t.Giris == "") return l;
            var kimlik = t.Giris.Split(';'); var ad = t.Ad.Split(AdAyraci);
            for (int i = 0; i < kimlik.Length; i++)
            {
                bool birden; var k = Bul(s, kimlik[i], i < ad.Length ? ad[i] : "", false, out birden);
                if (k != null && s.D[k].Yuzde >= 0) l.Add(new KeyValuePair<string, Seviye>(k, s.D[k]));
            }
            return l;
        }
        // Biri bile açıksa hepsi kapanır, hepsi kapalıysa hepsi açılır
        public static List<string> MikSorgulari(VmixTus t, Durum s)
        {
            var l = Mikrofonlar(t, s); string ek = l.Any(x => !x.Value.Sessiz) ? "Off" : "On";
            return l.Select(x => "?Function=Audio" + ek + "&Input=" + Uri.EscapeDataString(x.Key.Substring(6))).ToList();
        }

        // vMix'te bir key kanalı ya Preview'de ya yayındadır: yayındayken ön izleme komutu onu yayından alır
        public static bool KeyYayinda(VmixTus t, Durum s) { return t.Tur == "keyon" && s.D != null && s.D.Values.Any(v => v.Katman.Contains(t.No.ToString())); }

        public static void Bas(string yer, VmixTus t)
        {
            if (t.Tur == "sensor") return;
            if (t.Tur == "panel") { if (!PanelTus.Bas(t)) HataVer(yer); Surum++; return; }
            if (t.Tur == "ha" && t.Gecis == "varlik" && HomeAssistant.Kamera(t.Giris))
            {
                if (!HomeAssistant.Ayarli || AnaForm.Etkin == null) HataVer(yer); else AnaForm.Etkin.KameraGoster(t.Giris, t.Yazi);
                Surum++; return;
            }
            if (t.Tur == "ha")
            {
                if (t.Gecis == "lamba") HomeAssistant.LambaSec();
                else if (t.Gecis == "betik") HomeAssistant.BetikBas(t.Giris, () => HataVer(yer));
                else if (t.Gecis == "arti" || t.Gecis == "eksi") HomeAssistant.Degistir(t.Giris, t.Gecis == "arti" ? 1 : -1, t.Sure, () => HataVer(yer));
                else if (t.Gecis != "gosterge") HomeAssistant.Bas(t.Giris, () => HataVer(yer));
                Surum++; return;
            }
            if (t.Tur == "sistem") { if (!Sistem.Calistir(t, () => HataVer(yer))) HataVer(yer); Surum++; return; }
            if (t.Tur == "sayfa") { if (AnaForm.Etkin == null || !AnaForm.Etkin.SayfaGit(t)) HataVer(yer); Surum++; return; }
            if (t.Tur == "altyazi") { if (!CanliAltyazi.Bas(t.Gecis.Substring(3), t.Gecis == "ca_kayit" ? t.Ad : t.Giris)) HataVer(yer); Surum++; return; }
            if (t.Tur == "cihaz") { if (!SesCihazi.Bas(t.Gecis == "cgiris", SesCihazi.Kimlik(t.Gecis == "cgiris", t.Giris, t.Ad), t.Sure)) HataVer(yer); Surum++; return; }
            if (t.Tur == "ses")
            {
                var sorgular = MikSorgulari(t, Son);
                if (sorgular.Count == 0) HataVer(yer); else foreach (var x in sorgular) Gonder(yer, x);
                return;
            }
            if (t.Tur == "vm")
            {
                // Seçim: aynı tuş penceresindeki diğer seçim düğmeleri söner. Aç-kapat: her basışta durum değişir.
                var tuslar = AnaForm.Etkin == null ? new List<VmixTus>() : AnaForm.Etkin.Ayarlar.Tus.Sayfalar.SelectMany(x => TusAyar.Gorevler(x.Values)).Where(x => x.Tur == "vm" && x.Sure == 0 && x.No != t.No).ToList();
                bool tamam = t.Sure == 1 ? Voicemeeter.Degistir(t.No) : Voicemeeter.Sec(t.No, tuslar.Select(x => x.No));
                if (!tamam) HataVer(yer);
                Surum++; return;
            }
            if (t.Tur == "efekt")
            {
                var a = AnaForm.Etkin == null ? new TusAyar() : AnaForm.Etkin.Ayarlar.Tus;
                if (!Efekt.CalDurdur(t.Giris, a.EfektCikis, a.EfektSes)) HataVer(yer);
                Surum++; return;
            }
            if (t.Tur == "ptz")
            {
                string adres = t.Giris; int no = t.No;
                ThreadPool.QueueUserWorkItem(o => { if (!Ptz.Git(adres, no)) HataVer(yer); });
                return;
            }
            if (KeyYayinda(t, Son)) return;   // yayındaki key'i ön izleme yayından almasın
            string q = TusSorgusu(t, Son);
            if (q == null) { HataVer(yer); return; }
            Gonder(yer, q);
        }

        // Kayıt / stream yalnız basılı tutunca başlar ve durur (yanlışlıkla basılmasın)
        public static bool BasiliIster(VmixTus t) { return t.Tur == "komut" && (t.Gecis == "kayit" || t.Gecis == "stream") || PanelTus.Tutulur(t) || t.Tur == "ha" && t.Gecis == "varlik" && HomeAssistant.Tutulur(t.Giris); }
        // İkinci görev: ilk görevi zaten basılı tutmayla çalışan tuşlarda (kayıt, stream, hazır ayar, kilit, garaj) yoktur
        public static bool IkinciOlur(VmixTus t) { return t != null && t.Tur != "" && !BasiliIster(t); }
        public static VmixTus Ikincisi(VmixTus t) { return IkinciOlur(t) && t.Ikinci != null && t.Ikinci.Tur != "" ? t.Ikinci : null; }
        public static bool Durdurulur(VmixTus t, Durum s) { return t.Tur == "komut" && (t.Gecis == "kayit" && s.Kayit || t.Gecis == "stream" && StreamAcik(t, s)); }
        public static string DurdurSorgusu(VmixTus t) { return t.Gecis == "kayit" ? "?Function=StopRecording" : "?Function=StopStreaming" + StreamEki(t); }
        // Stream tuşu: Giris "1"…"5" ise yalnız o stream, boşsa hepsi (API'de numara 0'dan başlar)
        public const int EnCokStream = 5;
        public static int StreamNo(VmixTus t) { int n; return t.Tur == "komut" && t.Gecis == "stream" && int.TryParse(t.Giris, out n) && n >= 1 && n <= EnCokStream ? n : 0; }
        static string StreamEki(VmixTus t) { int n = StreamNo(t); return n == 0 ? "" : "&Value=" + (n - 1); }
        public static bool StreamAcik(VmixTus t, Durum s) { int n = StreamNo(t); return n == 0 ? s.Stream : s.Kanallar[n - 1]; }
        public static void Durdur(string yer, VmixTus t) { Gonder(yer, DurdurSorgusu(t)); }

        public static void Sustur(string kanal)
        {
            Seviye v; var s = Son;
            if (s.D == null || !s.D.TryGetValue(kanal, out v) || v.Yuzde < 0) { HataVer(kanal); return; }
            string ek = v.Sessiz ? "On" : "Off";
            Gonder(kanal, kanal == "master" ? "?Function=MasterAudio" + ek
                : kanal.StartsWith("giris:") ? "?Function=Audio" + ek + "&Input=" + Uri.EscapeDataString(kanal.Substring(6))
                : "?Function=BusXAudio" + ek + "&Value=" + kanal.ToUpperInvariant());
        }

        static void Gonder(string yer, string sorgu)
        {
            lock (kilit) isler.Enqueue(new Is { Yer = yer, Sorgu = sorgu, Kok = Kok, At = DateTime.UtcNow });
            komutVar.Set();
        }

        static void HataVer(string yer) { lock (kilit) hatalar[yer] = DateTime.UtcNow; Surum++; }
        public static bool Hatali(string yer) { DateTime z; lock (kilit) return hatalar.TryGetValue(yer, out z) && (DateTime.UtcNow - z).TotalSeconds < 1.5; }

        static void KomutDongusu()
        {
            while (true)
            {
                Is i = null;
                lock (kilit) if (isler.Count > 0) i = isler.Dequeue();
                if (i == null) { komutVar.WaitOne(); continue; }
                try
                {
                    // vMix takıldıysa birikmiş basışlar sonradan yayına düşmesin
                    if ((DateTime.UtcNow - i.At).TotalSeconds > 2) throw new TimeoutException();
                    Al(i.Kok + i.Sorgu, 2000);
                }
                catch { HataVer(i.Yer); }
                uyan.Set();
            }
        }

        // ---- Ses: sürüklerken yalnızca en son değer gider ----
        public static void SesAyarla(string kanal, bool gain, int deger)
        {
            deger = Math.Max(0, Math.Min(gain ? EnCokGain : 100, deger));
            lock (kilit) sesler[kanal + (gain ? "|gain" : "")] = new SesIsi { Kanal = kanal, Gain = gain, Kok = Kok, Hedef = deger, Bekliyor = true, At = DateTime.UtcNow };
            Surum++; sesVar.Set();
        }

        // Az önce gönderilen değer, vMix'ten okunandan yenidir. Ses / gain yoksa -1.
        public static int SesDegeri(string kanal, bool gain)
        {
            lock (kilit) { SesIsi i; if (sesler.TryGetValue(kanal + (gain ? "|gain" : ""), out i) && (i.Bekliyor || (DateTime.UtcNow - i.At).TotalSeconds < 1)) return i.Hedef; }
            Seviye v; var s = Son;
            return s.D == null || !s.D.TryGetValue(kanal, out v) ? -1 : gain ? v.Gain : v.Yuzde;
        }

        public static string SesSorgusu(string kanal, bool gain, int deger)
        {
            return "?Function=" + (kanal == "master" ? "SetMaster" : kanal.StartsWith("giris:") ? "Set" : "SetBus" + kanal.ToUpperInvariant()) + (gain ? "Gain" : "Volume") + "&Value=" + deger
                + (kanal.StartsWith("giris:") ? "&Input=" + Uri.EscapeDataString(kanal.Substring(6)) : "");
        }

        static void SesDongusu()
        {
            while (true)
            {
                SesIsi i;
                lock (kilit) { i = sesler.Values.FirstOrDefault(x => x.Bekliyor); if (i != null) { i.Bekliyor = false; i.At = DateTime.UtcNow; } }
                if (i == null) { sesVar.WaitOne(); continue; }
                try { Al(i.Kok + SesSorgusu(i.Kanal, i.Gain, i.Hedef), 2000); i.At = DateTime.UtcNow; }
                catch { i.At = DateTime.MinValue; HataVer(i.Kanal); }
                uyan.Set();
            }
        }

        // ---- Küçük görüntüler: sırayla çekilir ki vMix'e aynı anda çok istek gitmesin ----
        public static Kare KareAl(string kanal) { Kare k; lock (kilit) return kareler.TryGetValue(kanal, out k) ? k : null; }

        static void KareKoy(string kanal, Kare k)
        {
            lock (kilit)
            {
                Kare e; if (kareler.TryGetValue(kanal, out e)) atik.Add(e);
                if (k == null) kareler.Remove(kanal); else kareler[kanal] = k;
            }
            Surum++;
        }

        // Yalnızca arayüz iş parçacığından çağrılır: o sırada çizim olmadığı için eski resimler güvenle bırakılır
        public static void AtikTemizle()
        {
            lock (kilit) { foreach (var k in atik) { k.Tam.Dispose(); if (k.Kirpik != null) k.Kirpik.Dispose(); } atik.Clear(); }
        }

        static void ResimDongusu()
        {
            var sira = new Dictionary<string, DateTime>();
            while (true)
            {
                Thread.Sleep(calis ? 150 : 500);
                string kok = Kok;
                List<string> fazla; var ist = Istenen;
                lock (kilit) fazla = kareler.Keys.Where(k => !ist.ContainsKey(k)).ToList();
                foreach (var k in fazla) { KareKoy(k, null); sira.Remove(k); }
                if (!calis || Son.D == null || !Yerel(kok)) continue;
                foreach (var kv in ist)
                {
                    DateTime z; if (sira.TryGetValue(kv.Key, out z) && DateTime.UtcNow < z) continue;
                    Kare k = null;
                    try { k = Cek(kok, kv.Key.Substring(6)); } catch { }
                    KareKoy(kv.Key, k);
                    sira[kv.Key] = DateTime.UtcNow.AddSeconds(k == null ? 15 : kv.Value);   // alınamazsa vMix'i yormadan sonra yeniden dene
                    if (!calis) break;
                }
            }
        }

        static Kare Cek(string kok, string key)
        {
            string klasor = Path.Combine(Path.GetTempPath(), "technoscope-vmix-tuslari"); Directory.CreateDirectory(klasor);
            string yol = Path.Combine(klasor, Regex.Replace(key, "[^0-9A-Za-z-]", "") + ".jpg");
            File.Delete(yol);
            Al(kok + "?Function=SnapshotInput&Value=" + Uri.EscapeDataString(yol) + "&Input=" + Uri.EscapeDataString(key), 2000);
            var son = DateTime.UtcNow.AddSeconds(3);
            while (DateTime.UtcNow < son)
            {
                Thread.Sleep(40);
                try
                {
                    byte[] b;
                    using (var f = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.None))   // vMix yazmayı bitirene kadar açılamaz
                    using (var m = new MemoryStream()) { f.CopyTo(m); b = m.ToArray(); }
                    if (b.Length == 0) continue;
                    Kare k;
                    using (var m = new MemoryStream(b)) using (var i = Image.FromStream(m)) k = KareYap(i);
                    File.Delete(yol);
                    return k;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (ArgumentException) { }   // dosya henüz tam yazılmadı
            }
            return null;
        }

        static Bitmap Kucult(Image i, RectangleF parca, int w, int h)
        {
            var b = new Bitmap(Math.Max(1, w), Math.Max(1, h));
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                g.DrawImage(i, new RectangleF(0, 0, b.Width, b.Height), parca, GraphicsUnit.Pixel);
            }
            return b;
        }

        public static Kare KareYap(Image i)
        {
            const int W = 480, H = 270;
            int sol = W, ust = H, sag = -1, alt = -1;
            var tamami = new RectangleF(0, 0, i.Width, i.Height);
            using (var b = Kucult(i, tamami, W, H))
            {
                var v = b.LockBits(new Rectangle(0, 0, W, H), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
                var p = new byte[v.Stride * H]; Marshal.Copy(v.Scan0, p, 0, p.Length); b.UnlockBits(v);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int n = y * v.Stride + x * 3;
                        if (Math.Max(p[n], Math.Max(p[n + 1], p[n + 2])) <= 40) continue;   // JPEG kırıntıları siyah sayılsın
                        if (x < sol) sol = x; if (x > sag) sag = x; if (y < ust) ust = y; alt = y;
                    }
                var k = new Kare { Tam = Kucult(b, new RectangleF(0, 0, W, H), 320, 180) };
                if (sag < 0) return k;
                var r = tamami;
                if (sag - sol < W * 0.9 || alt - ust < H * 0.9)
                {
                    float ox = i.Width / (float)W, oy = i.Height / (float)H;
                    r = RectangleF.FromLTRB(Math.Max(0, sol - 1) * ox, Math.Max(0, ust - 1) * oy, Math.Min(W, sag + 2) * ox, Math.Min(H, alt + 2) * oy);
                }
                k.Kucuk = (sag - sol + 1) * (alt - ust + 1) < W * H * 0.4;
                float c = Math.Min(1f, Math.Min(320 / r.Width, 262 / r.Height));
                k.Kirpik = Kucult(i, r, (int)(r.Width * c), (int)(r.Height * c));
                return k;
            }
        }

        // Ekran görüntüsü ve kılavuz için örnek durum (vMix'e bağlanmaz)
        public static void Ornek(Dictionary<string, Bitmap> resimler, string xml)
        {
            Son = Coz(xml);
            lock (kilit) foreach (var kv in resimler) kareler[kv.Key] = KareYap(kv.Value);
            Surum++;
        }
    }

    // PTZ kameraya VISCA over IP ile "kayıtlı pozisyona git" (81 01 04 3F 02 pp FF). Marka bağımsız; vMix gerekmez.
    static class Ptz
    {
        public const int EnCok = 254;
        public static readonly int[] Portlar = { 52381, 1259, 5678 };   // bağlantı türünün olağan portu
        public static string TurAdi(int tur)
        {
            return tur == 0 ? "UDP · Sony VISCA-IP" : tur == 1 ? "UDP · VISCA" : "TCP · VISCA";
        }

        public static void Coz(string adres, out string ip, out int port, out int tur)
        {
            var p = (adres ?? "").Split(';');
            ip = p[0].Trim();
            if (p.Length < 3 || !int.TryParse(p[2], out tur) || tur < 0 || tur > 2) tur = 0;
            if (p.Length < 2 || !int.TryParse(p[1], out port) || port < 1 || port > 65535) port = Portlar[tur];
        }
        public static string Yaz(string ip, int port, int tur) { return (ip ?? "").Replace(";", "").Replace("|", "").Trim() + ";" + port + ";" + tur; }

        public static byte[] Komut(int no) { return new byte[] { 0x81, 0x01, 0x04, 0x3F, 0x02, (byte)Math.Max(0, Math.Min(EnCok, no)), 0xFF }; }
        // Sony VISCA-IP paketi: tür (2) + uzunluk (2) + sıra no (4) + veri
        public static byte[] SonyPaket(byte tur1, byte[] veri, int sira)
        {
            var b = new byte[8 + veri.Length];
            b[0] = tur1; b[3] = (byte)veri.Length;
            b[4] = (byte)(sira >> 24); b[5] = (byte)(sira >> 16); b[6] = (byte)(sira >> 8); b[7] = (byte)sira;
            veri.CopyTo(b, 8);
            return b;
        }

        // true: kamera cevap verdi
        public static bool Git(string adres, int no)
        {
            string ip; int port, tur; Coz(adres, out ip, out port, out tur);
            if (ip == "") return false;
            try
            {
                if (tur == 2)
                    using (var c = new TcpClient())
                    {
                        var b = c.BeginConnect(ip, port, null, null);
                        if (!b.AsyncWaitHandle.WaitOne(1500) || !c.Connected) return false;
                        c.EndConnect(b);
                        var akis = c.GetStream(); akis.WriteTimeout = akis.ReadTimeout = 1500;
                        var k = Komut(no); akis.Write(k, 0, k.Length);
                        return akis.Read(new byte[16], 0, 16) > 0;
                    }
                using (var u = new UdpClient())
                {
                    u.Connect(ip, port); u.Client.ReceiveTimeout = 1500;
                    if (tur == 0) { var sifirla = SonyPaket(0x02, new byte[] { 0x01 }, 0); u.Send(sifirla, sifirla.Length); Thread.Sleep(30); }   // sıra numarasını sıfırla
                    var p = tur == 0 ? SonyPaket(0x01, Komut(no), 1) : Komut(no);
                    if (tur == 0) p[0] = 0x01;
                    u.Send(p, p.Length);
                    IPEndPoint kim = null;
                    u.Receive(ref kim);
                    return true;
                }
            }
            catch { return false; }
        }
    }

    // Kayıt / stream / tam ekran tuşuna konan logo (kullanıcının kendi resmi). Yolu tuşun Ad alanında durur.
    static class TusLogo
    {
        static readonly Dictionary<string, Bitmap> onbellek = new Dictionary<string, Bitmap>();
        // Hazır logolar: ikon/platformlar.png içinde yan yana (Simple Icons, CC0). Ayarda "@youtube" gibi durur.
        public static readonly string[][] Hazir =
        {
            new[] { "@youtube", "YouTube" }, new[] { "@facebook", "Facebook" }, new[] { "@instagram", "Instagram" }, new[] { "@twitch", "Twitch" },
            new[] { "@tiktok", "TikTok" }, new[] { "@x", "X (Twitter)" }, new[] { "@kick", "Kick" }, new[] { "@vimeo", "Vimeo" },
            // ikon/logolar.png: tek renk (beyaz) simgeler, açık zeminde koyu çizilir. Kimlik, ad (TR/EN/DE)
            new[] { "@ik-msol", "Monitör: sol", "Monitor: left", "Monitor: links" },
            new[] { "@ik-morta", "Monitör: orta", "Monitor: middle", "Monitor: Mitte" },
            new[] { "@ik-msag", "Monitör: sağ", "Monitor: right", "Monitor: rechts" },
            new[] { "@ik-mdsol", "Monitör: sol, dikey", "Monitor: left, portrait", "Monitor: links, hochkant" },
            new[] { "@ik-mdsag", "Monitör: sağ, dikey", "Monitor: right, portrait", "Monitor: rechts, hochkant" },
            new[] { "@ik-mortadsol", "Monitör: orta (sol dikey)", "Monitor: middle (left portrait)", "Monitor: Mitte (links hochkant)" },
            new[] { "@ik-mortadsag", "Monitör: orta (sağ dikey)", "Monitor: middle (right portrait)", "Monitor: Mitte (rechts hochkant)" },
            new[] { "@ik-msagdsol", "Monitör: sağ (sol dikey)", "Monitor: right (left portrait)", "Monitor: rechts (links hochkant)" },
            new[] { "@ik-msoldsag", "Monitör: sol (sağ dikey)", "Monitor: left (right portrait)", "Monitor: links (rechts hochkant)" },
            new[] { "@ik-msol2", "Monitör: sol (iki yan dikey)", "Monitor: left (both sides portrait)", "Monitor: links (beide hochkant)" },
            new[] { "@ik-morta2", "Monitör: orta (iki yan dikey)", "Monitor: middle (both sides portrait)", "Monitor: Mitte (beide hochkant)" },
            new[] { "@ik-msag2", "Monitör: sağ (iki yan dikey)", "Monitor: right (both sides portrait)", "Monitor: rechts (beide hochkant)" },
            new[] { "@ik-monitor", "Monitör", "Monitor", "Monitor" },
            new[] { "@ik-tam-ekran", "Tam ekran", "Full screen", "Vollbild" },
            new[] { "@ik-yayin", "Yayın", "Broadcast", "Sendung" },
            new[] { "@ik-yayin-kapali", "Yayın kapalı", "Broadcast off", "Sendung aus" },
            new[] { "@ik-canli", "CANLI", "CANLI", "CANLI" },
            new[] { "@ik-live", "LIVE", "LIVE", "LIVE" },
            new[] { "@ik-on-air", "ON AIR", "ON AIR", "ON AIR" },
            new[] { "@ik-kayit", "Kayıt", "Record", "Aufnahme" },
            new[] { "@ik-stream", "STREAM", "STREAM", "STREAM" },
            new[] { "@ik-anten", "Anten", "Antenna", "Antenne" },
            new[] { "@ik-muzik", "Müzik", "Music", "Musik" },
            new[] { "@ik-playlist", "Çalma listesi", "Playlist", "Wiedergabeliste" },
            new[] { "@ik-oynat-duraklat", "Oynat / duraklat", "Play / pause", "Wiedergabe / Pause" },
            new[] { "@ik-onceki", "Önceki", "Previous", "Zurück" },
            new[] { "@ik-sonraki", "Sonraki", "Next", "Weiter" },
            new[] { "@ik-kulaklik", "Kulaklık", "Headphones", "Kopfhörer" },
            new[] { "@ik-kulaklik-airpods", "AirPods", "AirPods", "AirPods" },
            new[] { "@ik-kulaklik-tascam", "Tascam kulaklık", "Tascam headphones", "Tascam-Kopfhörer" },
            // vMix satırlarını ayırmak için renkli yazılar: resim dosyası yok, çizilir
            new[] { "@vm-pgm", "PGM" }, new[] { "@vm-pvw", "PVW" }, new[] { "@vm-program", "PROGRAM" }, new[] { "@vm-preview", "PREVIEW" }
        };
        static Bitmap Kat(string yazi, Color renk)
        {
            const int n = 288; var b = new Bitmap(n, n);
            using (var g = Graphics.FromImage(b)) using (var yol = TusIzgara.Yuvarlak(new RectangleF(0, 0, n, n), n * 0.19f)) using (var f = new SolidBrush(renk))
            using (var o = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.FillPath(f, yol); float px = 110;
                using (var olc = new Font("Arial", px, FontStyle.Bold, GraphicsUnit.Pixel)) px = Math.Min(px, px * n * 0.88f / g.MeasureString(yazi, olc, PointF.Empty, o).Width);
                using (var yz = new Font("Arial", px, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString(yazi, yz, Brushes.White, new RectangleF(0, 0, n, n), o);
            }
            return b;
        }
        // Tuşun tamamını kaplayan resimler: kullanıcının kendi resmi ve vMix yazıları
        public static bool Kaplar(string yol) { return !string.IsNullOrEmpty(yol) && (!yol.StartsWith("@") || yol.StartsWith("@vm-") || LogoKitap.Benim(yol)) && Al(yol) != null; }
        static readonly Dictionary<string, KeyValuePair<Bitmap, bool>> kapaklar = new Dictionary<string, KeyValuePair<Bitmap, bool>>();   // resim, çevresi saydam mı
        static KeyValuePair<Bitmap, bool> Kapak(string yol)
        {
            KeyValuePair<Bitmap, bool> k; if (kapaklar.TryGetValue(yol, out k)) return k;
            var asil = Al(yol); float o = Math.Min(1f, 400f / Math.Max(asil.Width, asil.Height));
            var b = new Bitmap(Math.Max(1, (int)(asil.Width * o)), Math.Max(1, (int)(asil.Height * o)));
            using (var g = Graphics.FromImage(b)) using (var oz = new System.Drawing.Imaging.ImageAttributes())
            {
                oz.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;   // kenarlar yarı saydam kalmasın
                g.DrawImage(asil, new Rectangle(0, 0, b.Width, b.Height), 0, 0, asil.Width, asil.Height, GraphicsUnit.Pixel, oz);
            }
            var dolu = DoluAlan(b, new Rectangle(0, 0, b.Width, b.Height));
            bool saydam = new[] { b.GetPixel(0, 0), b.GetPixel(b.Width - 1, 0), b.GetPixel(0, b.Height - 1), b.GetPixel(b.Width - 1, b.Height - 1) }.Any(x => x.A <= 8) && !YuvarlakKose(b);
            if (dolu.Width < b.Width || dolu.Height < b.Height) { var tam = b; b = tam.Clone(dolu, tam.PixelFormat); tam.Dispose(); }
            return kapaklar[yol] = new KeyValuePair<Bitmap, bool>(b, saydam);
        }
        // v30.0: yalnız köşeleri saydam, kenarları dolu ikon (tuşun kendi biçimi) tuşu tam kaplar
        static bool YuvarlakKose(Bitmap b)
        {
            int w = b.Width - 1, h = b.Height - 1; if (w < 16 || h < 16) return false;
            foreach (var o in new[] { 0.28f, 0.5f, 0.72f })
                if (b.GetPixel((int)(w * o), 2).A < 200 || b.GetPixel((int)(w * o), h - 2).A < 200 || b.GetPixel(2, (int)(h * o)).A < 200 || b.GetPixel(w - 2, (int)(h * o)).A < 200) return false;
            return true;
        }
        // Dosyası değişen ya da silinen resim yeniden okunur
        public static void Unut(string yol) { onbellek.Remove(yol); kapaklar.Remove(yol); }
        // Resmin yeri: saydam resim boşluğu atılıp sığdırılır, dolu resim (fotoğraf, ekran görüntüsü) kenarları taşırılıp tuşu tam kaplar; çok uzun olanlar kesilmez
        public static RectangleF KapakYeri(Size b, bool saydam, RectangleF r)
        {
            float x = r.Width / b.Width, y = r.Height / b.Height, uzunluk = Math.Max(b.Width, b.Height) / (float)Math.Min(b.Width, b.Height);
            float o = saydam || uzunluk > 1.8f ? Math.Min(x, y) : Math.Max(x, y);
            return new RectangleF(r.X + (r.Width - b.Width * o) / 2, r.Y + (r.Height - b.Height * o) / 2, b.Width * o, b.Height * o);
        }
        public static bool Saydam(string yol) { return Kaplar(yol) && Kapak(yol).Value; }
        public static Bitmap Kirpik(string yol) { return Kapak(yol).Key; }   // çevresindeki boşluk atılmış hali
        // Programın simgesi: çevresindeki boşluk atılır (küçük simge büyük boş karede gelebiliyor)
        static readonly Dictionary<string, Bitmap> kirpilanlar = new Dictionary<string, Bitmap>();
        public static Bitmap Kirp(string anahtar, Bitmap b)
        {
            Bitmap k; if (kirpilanlar.TryGetValue(anahtar, out k)) return k;
            var dolu = SimgeAlani(b);
            return kirpilanlar[anahtar] = dolu.Width > 0 && dolu.Height > 0 ? b.Clone(dolu, b.PixelFormat) : b;
        }
        // v2.2: Windows küçük simgeyi büyük karenin ortasında verir; çevresinde silik bir çerçeve ya da düz siyah zemin olabilir
        public static Rectangle SimgeAlani(Bitmap b)
        {
            var tum = new Rectangle(0, 0, b.Width, b.Height);
            var dolu = DoluAlan(b, tum);
            var ic = Rectangle.Inflate(tum, -Math.Max(2, b.Width / 16), -Math.Max(2, b.Height / 16));
            var kose = b.GetPixel(b.Width / 2, ic.Top);
            bool siyah = kose.A == 255 && kose.R + kose.G + kose.B == 0;
            int sol = ic.Right, sag = ic.Left - 1, ust = ic.Bottom, alt = ic.Top - 1; bool silik = true;
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                {
                    var c = b.GetPixel(x, y);
                    if (c.A <= 8 || siyah && c.R + c.G + c.B == 0) continue;
                    if (ic.Contains(x, y)) { sol = Math.Min(sol, x); sag = Math.Max(sag, x); ust = Math.Min(ust, y); alt = Math.Max(alt, y); }
                    else if (c.A > 140 && c.R + c.G + c.B > 0) silik = false;   // kenarda gerçek çizim var: dokunma
                }
            bool kucuk = sag >= sol && sag - sol + 1 < b.Width * 0.6f && alt - ust + 1 < b.Height * 0.6f;
            return silik && kucuk ? Rectangle.FromLTRB(sol, ust, sag + 1, alt + 1) : dolu;
        }
        // Paketten seçilen saydam ikon kırpılıp büyütülmez: öbür renklerdekiyle aynı boyda durur
        static Bitmap Cizilecek(string yol) { var k = Kapak(yol); return k.Value && (LogoKitap.Benim(yol) || yol.StartsWith(Path.Combine(LogoKitap.LogoKlasoru, "paket") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) ? Al(yol) : k.Key; }
        public static void KapakCiz(Graphics g, string yol, RectangleF r) { var b = Cizilecek(yol); g.DrawImage(b, KapakYeri(b.Size, Kapak(yol).Value, r)); }
        // v3.1: tuşun logo boyu; resim kendi ortasından büyür ya da küçülür (ortaY verilirse o yüksekliğe ortalanır)
        public static RectangleF Boyla(RectangleF d, int boy, float ortaY = float.NaN)
        {
            if (boy == 100) return d;
            float w = d.Width * boy / 100f, h = d.Height * boy / 100f, y = float.IsNaN(ortaY) ? d.Y + d.Height / 2 : ortaY;
            return new RectangleF(d.X + (d.Width - w) / 2, y - h / 2, w, h);
        }
        public static void KapakCiz(Graphics g, string yol, RectangleF r, int boy, float ortaY = float.NaN) { var b = Cizilecek(yol); g.DrawImage(b, Boyla(KapakYeri(b.Size, Kapak(yol).Value, r), boy, ortaY)); }
        const int PlatformSayisi = 8;
        public static string HazirAd(string[] h) { return h.Length < 4 ? h[1] : Dil.T(h[1], h[2], h[3]); }
        public static bool TekRenk(string yol) { return yol != null && yol.StartsWith("@ik-"); }
        static Bitmap Gomulu(int i)
        {
            try
            {
                bool simge = i >= PlatformSayisi; if (simge) i -= PlatformSayisi;
                using (var akis = Assembly.GetExecutingAssembly().GetManifestResourceStream(simge ? "logolar.png" : "platformlar.png"))
                using (var serit = new Bitmap(akis))
                {
                    var kare = new Rectangle(i * serit.Height, 0, serit.Height, serit.Height);
                    return serit.Clone(simge ? DoluAlan(serit, kare) : kare, serit.PixelFormat);
                }
            }
            catch { return null; }
        }
        // Simgenin çevresindeki boşluğu atar: tuşta olabildiğince büyük görünsün
        static Rectangle DoluAlan(Bitmap b, Rectangle kare)
        {
            int sol = kare.Right, sag = kare.Left - 1, ust = kare.Bottom, alt = kare.Top - 1;
            for (int y = kare.Top; y < kare.Bottom; y++)
                for (int x = kare.Left; x < kare.Right; x++)
                    if (b.GetPixel(x, y).A > 8) { sol = Math.Min(sol, x); sag = Math.Max(sag, x); ust = Math.Min(ust, y); alt = Math.Max(alt, y); }
            return sag < sol ? kare : Rectangle.FromLTRB(sol, ust, sag + 1, alt + 1);
        }
        public static Bitmap Al(string yol)
        {
            if (string.IsNullOrEmpty(yol)) return null;
            Bitmap b; if (onbellek.TryGetValue(yol, out b)) return b;
            int sira = Array.FindIndex(Hazir, h => h[0] == yol);
            if (yol.StartsWith("@vm-")) return onbellek[yol] = sira < 0 ? null : Kat(Hazir[sira][1], yol == "@vm-pgm" || yol == "@vm-program" ? Color.FromArgb(214, 32, 24) : Color.FromArgb(27, 140, 60));
            if (sira >= 0) return onbellek[yol] = Gomulu(sira);
            if (LogoKitap.Benim(yol)) { try { b = LogoKitap.Ciz(yol); } catch { b = null; } return onbellek[yol] = b; }
            try { if (Path.IsPathRooted(yol) && File.Exists(yol)) using (var ms = new MemoryStream(File.ReadAllBytes(yol))) using (var im = Image.FromStream(ms)) b = new Bitmap(im); }
            catch { b = null; }
            return onbellek[yol] = b;
        }
        // Resmi uygulama klasörüne kopyalar (asıl dosya taşınsa da tuş bozulmasın)
        public static string Kopyala(string kaynak) { return Kopyala(kaynak, false); }
        // paket: ikon paketinden seçilen resim alt klasöre gider, "Kendi logolarım"da görünmez
        public static string Kopyala(string kaynak, bool paket)
        {
            string klasor = paket ? Path.Combine(LogoKitap.LogoKlasoru, "paket") : LogoKitap.LogoKlasoru;
            Directory.CreateDirectory(klasor);
            var bayt = File.ReadAllBytes(kaynak);
            string hedef = Path.Combine(klasor, Path.GetFileNameWithoutExtension(kaynak) + "-" + bayt.Length + Path.GetExtension(kaynak));
            File.WriteAllBytes(hedef, bayt); onbellek.Remove(hedef); kapaklar.Remove(hedef);
            return hedef;
        }
    }

    // Tuş ayarındaki "Logo" düğmesi: seçili logonun küçük resmi ve adı; tıklanınca LogoSec açılır
    class LogoDugmesi : Button
    {
        Bitmap logo; bool tekRenk;
        public LogoDugmesi() { FlatStyle = FlatStyle.Flat; Tag = "sabit"; Cursor = Cursors.Hand; TextAlign = ContentAlignment.MiddleLeft; AutoEllipsis = true; UseMnemonic = false; }
        public void Goster(string yol, bool yalniz)
        {
            BackColor = Tema.Giris; ForeColor = Tema.Metin; FlatAppearance.BorderColor = Tema.Kenar;
            logo = TusLogo.Al(yol); tekRenk = TusLogo.TekRenk(yol);
            var h = TusLogo.Hazir.FirstOrDefault(x => x[0] == yol);
            Text = logo == null ? yalniz ? Dil.T("Logo seç…", "Choose logo…", "Logo wählen…") : Dil.T("Varsayılan · logo seç…", "Default · choose logo…", "Standard · Logo wählen…") : h != null ? TusLogo.HazirAd(h) : LogoKitap.Ad(yol) != "" ? LogoKitap.Ad(yol) : Dil.T("Kendi resmim", "My picture", "Eigenes Bild");
            Padding = new Padding(logo == null ? 4 : Height + 12, 0, 0, 0); Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (logo != null) LogoSec.Sigdir(e.Graphics, logo, tekRenk, new RectangleF(5, 4, Height + 2, Height - 8));
        }
    }

    // ================= Logo kitaplığı: kullanıcının ikon klasörleri, Stream Deck ikon paketleri ve kendi logoları =================
    // Gömülü ikonlar ikon/ikonlar.zip içindedir (Technoscope'un kendi çizimleri), tuşta "@kp-cal-mavi" gibi durur. ikon/sozluk.txt aramadaki karşılıkları verir.
    static class LogoKitap
    {
        public const int HazirK = 0, Kendi = 1, Paket = 2;
        public class Oge
        {
            public string Id, Ad, Renk = "", PaketAd = ""; public int Tur;   // Id: "@…" ya da resmin yolu
            public string AraAd, AraEtiket;
            public Oge(int tur, string id, string ad, string etiket) { Tur = tur; Id = id; Ad = ad; AraAd = Pay(ad); AraEtiket = Pay(etiket); }
            static string Pay(string s) { return " " + Sade(s) + " "; }
        }
        public class IkonPaketi { public string Ad = "", Surum = "", Klasor = ""; public List<Oge> Ogeler = new List<Oge>(); }

        public static string Kok = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope");
        public static string LogoKlasoru { get { return Path.Combine(Kok, "logolar"); } }
        static string PaketKlasoru { get { return Path.Combine(Kok, "ikon-paketleri"); } }
        static string Liste { get { return Path.Combine(LogoKlasoru, "liste.txt"); } }
        static readonly string[] Uzantilar = { ".png", ".jpg", ".jpeg", ".gif", ".bmp" };

        // Aramada büyük / küçük harf ve Türkçe / Almanca harf farkı olmasın: "İleri Sar" → "ileri sar"
        public static string Sade(string s)
        {
            var b = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                char k = c == 'İ' || c == 'I' || c == 'ı' ? 'i' : char.ToLowerInvariant(c); int i = "ğşçöüäâîû".IndexOf(k);
                if (k == 'ß') b.Append("ss"); else if (i >= 0) b.Append("gscouaaiu"[i]);
                else if (char.IsLetterOrDigit(k)) b.Append(k);
                else if (b.Length > 0 && b[b.Length - 1] != ' ' && k != '\u0307') b.Append(' ');
            }
            return b.ToString().Trim();
        }

        static List<KeyValuePair<string, string[]>> sozluk;
        static void Yukle()
        {
            if (sozluk != null) return; var z = new List<KeyValuePair<string, string[]>>();
            try
            {
                using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("sozluk.txt"), Encoding.UTF8))
                {
                    string s;
                    while ((s = r.ReadLine()) != null)
                    {
                        var p = s.Split('|'); if (p.Length != 3 || s.StartsWith("#")) continue; var en = p[2].Split(',').Select(Sade).ToArray();
                        foreach (var k in (p[0] + "," + p[1]).Split(',').Select(Sade).Where(x => x != "").Distinct()) z.Add(new KeyValuePair<string, string[]>(k, en));
                    }
                }
            }
            catch { }
            sozluk = z;
        }
        public static int SozlukBoyu { get { Yukle(); return sozluk.Count; } }

        // ---- gömülü ikonlar: liste.txt satırı = kategori, dosya, ad, renk, etiketler (sekmeyle) ----
        static ZipArchive gomulu; static List<Kaynak> gomuluListe;
        static ZipArchive Gomulu { get { return gomulu ?? (gomulu = new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("ikonlar.zip"), ZipArchiveMode.Read)); } }
        public static List<Kaynak> GomuluKaynaklar()
        {
            if (gomuluListe != null) return gomuluListe; var l = new List<Kaynak>();
            try
            {
                using (var r = new StreamReader(Gomulu.GetEntry("liste.txt").Open(), Encoding.UTF8))
                {
                    string s;
                    while ((s = r.ReadLine()) != null)
                    {
                        var p = s.Split('	'); if (p.Length < 5) continue;
                        if (l.Count == 0 || l[l.Count - 1].Ad != p[0]) l.Add(new Kaynak { Ad = p[0], Ogeler = new List<Oge>() });
                        l[l.Count - 1].Ogeler.Add(new Oge(Paket, "@kp-" + Path.GetFileNameWithoutExtension(p[1]), p[2], p[4] + "," + p[0]) { Renk = p[3], PaketAd = p[0] });
                    }
                }
            }
            catch { }
            return gomuluListe = l;
        }
        public static bool Benim(string id) { return id != null && id.StartsWith("@kp-"); }
        public static Bitmap Ciz(string id)
        {
            var e = Gomulu.GetEntry(id.Substring(4) + ".png"); if (e == null) return null;
            using (var ms = new MemoryStream()) { using (var a = e.Open()) a.CopyTo(ms); ms.Position = 0; using (var im = Image.FromStream(ms)) return new Bitmap(im); }
        }
        static string Dosya(string id) { return Benim(id) ? id.Substring(4) + ".png" : Path.GetFileName(id); }

        // ---- kullanıcının kendi logoları: dosyalar logolar klasöründe, adları liste.txt'de ("dosya|ad") ----
        static Dictionary<string, string> Adlar()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try { if (File.Exists(Liste)) foreach (var s in File.ReadAllLines(Liste, Encoding.UTF8)) { int i = s.IndexOf('|'); if (i > 0) d[s.Substring(0, i)] = s.Substring(i + 1); } } catch { }
            return d;
        }
        public static string DosyaAdi(string yol) { return Regex.Replace(Path.GetFileNameWithoutExtension(yol), @"-\d+$", "").Replace('_', ' ').Trim(); }
        public static void Adlandir(string yol, string ad)
        {
            var d = Adlar(); d[Path.GetFileName(yol)] = ad.Replace("\r", " ").Replace("\n", " ").Trim();
            Directory.CreateDirectory(LogoKlasoru); File.WriteAllLines(Liste, d.Select(x => x.Key + "|" + x.Value), new UTF8Encoding(false));
        }
        // v30.0: resmin yerine yenisi konur; dosyanın yolu aynı kaldığı için onu kullanan bütün tuşlar yenisini gösterir
        public static void Degistir(string yol, string yeni)
        {
            var bayt = File.ReadAllBytes(yeni); using (var ms = new MemoryStream(bayt)) using (Image.FromStream(ms)) { }   // bozuk dosya eskisini silmesin
            string ad; if (!Adlar().TryGetValue(Path.GetFileName(yol), out ad)) ad = DosyaAdi(yol);
            File.WriteAllBytes(yol, bayt); Adlandir(yol, ad); TusLogo.Unut(yol);
        }
        public static void Sil(string yol)
        {
            File.Delete(yol); TusLogo.Unut(yol);
            var d = Adlar(); if (d.Remove(Path.GetFileName(yol))) File.WriteAllLines(Liste, d.Select(x => x.Key + "|" + x.Value), new UTF8Encoding(false));
        }
        public static List<Oge> Kendiler()
        {
            var l = new List<Oge>(); if (!Directory.Exists(LogoKlasoru)) return l;
            var d = Adlar();
            foreach (var f in new DirectoryInfo(LogoKlasoru).GetFiles().Where(x => Uzantilar.Contains(x.Extension.ToLowerInvariant())).OrderByDescending(x => x.LastWriteTimeUtc))
            {
                string ad; bool var_ = d.TryGetValue(f.Name, out ad); if (!var_) ad = DosyaAdi(f.Name);
                if (!var_ && Regex.IsMatch(ad, @"^[0-9A-Za-z]{16,}Z?$") && ad.Any(char.IsDigit)) continue;   // Stream Deck yedeğinden gelen adsız tuş resmi
                l.Add(new Oge(Kendi, f.FullName, ad, ""));
            }
            return l;
        }

        // ---- Stream Deck ikon paketleri: kurulu olanlar ve buradan eklenenler ----
        static readonly Dictionary<string, IkonPaketi> okunan = new Dictionary<string, IkonPaketi>();
        public static string[] StreamDeckKlasorleri =
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Elgato", "StreamDeck", "IconPacks"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Elgato", "StreamDeck", "Plugins", "com.elgato.StreamDeck", "Icons")
        };
        static string Metin(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o is string ? (string)o : ""; }
        public static IkonPaketi PaketOku(string klasor)
        {
            var p = new IkonPaketi { Klasor = klasor, Ad = Path.GetFileNameWithoutExtension(klasor) };
            var m = Path.Combine(klasor, "manifest.json");
            if (File.Exists(m)) { var d = Json.Coz(File.ReadAllText(m, Encoding.UTF8)) as Dictionary<string, object>; if (Metin(d, "Name") != "") p.Ad = Metin(d, "Name"); p.Surum = Metin(d, "Version"); }
            var liste = Json.Coz(File.ReadAllText(Path.Combine(klasor, "icons.json"), Encoding.UTF8)) as List<object>; if (liste == null) return p;
            var ham = new List<string[]>(); var son = new Dictionary<string, int>();
            foreach (var d in liste.OfType<Dictionary<string, object>>())
            {
                string dosya = Path.GetFileName(Metin(d, "path")), ad = Metin(d, "name"), renk = ""; object o;
                if (!Uzantilar.Contains(Path.GetExtension(dosya).ToLowerInvariant())) continue;   // svg / webp okunmaz
                if (ad == "") ad = Path.GetFileNameWithoutExtension(dosya);
                int i = ad.LastIndexOf(" - ", StringComparison.Ordinal); if (i > 0) { renk = ad.Substring(i + 3); int n; son.TryGetValue(renk, out n); son[renk] = n + 1; }
                ham.Add(new[] { dosya, ad, renk, d.TryGetValue("tags", out o) && o is List<object> ? string.Join(",", ((List<object>)o).OfType<string>()) : "" });
            }
            // "Çal - Mavi" gibi adlarda son parça paketin en az yirmide birinde geçiyorsa renktir
            foreach (var h in ham)
            {
                bool renkli = h[2] != "" && ham.Count >= 40 && son[h[2]] * 20 >= ham.Count;
                var e = new Oge(Paket, Path.Combine(klasor, "icons", h[0]), renkli ? h[1].Substring(0, h[1].Length - h[2].Length - 3) : h[1], h[3]) { PaketAd = p.Ad };
                if (renkli) e.Renk = h[2]; p.Ogeler.Add(e);
            }
            return p;
        }
        static Version SurumNo(string s) { Version v; return Version.TryParse(s.Contains(".") ? s : s + ".0", out v) ? v : new Version(0, 0); }
        public static List<IkonPaketi> Paketler()
        {
            var l = new Dictionary<string, IkonPaketi>(StringComparer.OrdinalIgnoreCase);
            foreach (var kok in StreamDeckKlasorleri.Concat(new[] { PaketKlasoru }).Where(Directory.Exists))
                foreach (var k in Directory.GetDirectories(kok, "*.sdIconPack"))
                    try
                    {
                        var j = new FileInfo(Path.Combine(k, "icons.json")); if (!j.Exists) continue;
                        string anahtar = k + "|" + j.Length + "|" + j.LastWriteTimeUtc.Ticks; IkonPaketi p, eski;
                        if (!okunan.TryGetValue(anahtar, out p)) okunan[anahtar] = p = PaketOku(k);
                        if (p.Ogeler.Count == 0) continue;
                        var ad = Path.GetFileName(k); if (!l.TryGetValue(ad, out eski) || SurumNo(p.Surum) > SurumNo(eski.Surum)) l[ad] = p;   // aynı paketin yenisi
                    }
                    catch { }
            return l.Values.OrderBy(x => x.Ad).ToList();
        }
        // ---- ikon klasörleri: alt klasörler kategoridir. Klasör her açılışta yeniden okunur, içine konan yeni ikon kendiliğinden gelir ----
        static readonly string[] Renkler = { "Şeffaf", "Beyaz", "Gri", "Siyah", "Mavi", "Kırmızı", "Yeşil", "Mor", "Turuncu", "Sarı", "Pembe" };
        static string KlasorListesi { get { return Path.Combine(Kok, "ikon-klasorleri.txt"); } }
        public static List<string> Klasorler() { try { if (File.Exists(KlasorListesi)) return File.ReadAllLines(KlasorListesi, Encoding.UTF8).Where(x => x.Trim() != "").ToList(); } catch { } return new List<string>(); }
        static void KlasorYaz(IEnumerable<string> l) { Directory.CreateDirectory(Kok); File.WriteAllLines(KlasorListesi, l, new UTF8Encoding(false)); }
        static bool Resim(string f) { return Uzantilar.Contains(Path.GetExtension(f).ToLowerInvariant()); }
        // ---- v30.0: listeden çıkarılan kaynaklar ("tür|kimlik|ad"); dosyalar silinmez, geri getirilebilir ----
        public class Cikan { public string Tur, Id, Ad; }   // tür: gomulu, klasor, paket; v31.0: kategori ("kaynak>ad"), ikon (kimliği), acik (başta gizli olan "hazir" gösterilsin)
        static string GizliListe { get { return Path.Combine(Kok, "ikon-gizli.txt"); } }
        public static List<Cikan> Cikanlar()
        {
            try { if (File.Exists(GizliListe)) return File.ReadAllLines(GizliListe, Encoding.UTF8).Select(x => x.Split(new[] { '|' }, 3)).Where(x => x.Length == 3).Select(x => new Cikan { Tur = x[0], Id = x[1], Ad = x[2] }).ToList(); } catch { }
            return new List<Cikan>();
        }
        static bool Ayni(Cikan c, string tur, string id) { return c.Tur == tur && c.Id.Equals(id, StringComparison.OrdinalIgnoreCase); }
        static void CikanYaz(string tur, string id, string ad)   // ad null: listeden silinir
        {
            var l = Cikanlar(); int n = l.RemoveAll(x => Ayni(x, tur, id)); if (ad == null && n == 0) return;
            if (ad != null) l.Add(new Cikan { Tur = tur, Id = id, Ad = ad.Replace("\r", " ").Replace("\n", " ") });
            Directory.CreateDirectory(Kok); File.WriteAllLines(GizliListe, l.Select(x => x.Tur + "|" + x.Id + "|" + x.Ad), new UTF8Encoding(false));
        }
        // Listede duran, çıkarılabilen kaynaklar
        public static List<Cikan> Ekliler()
        {
            var gizli = Cikanlar(); var l = new List<Cikan> { new Cikan { Tur = "gomulu", Id = "", Ad = Dil.T("Programla gelen ikonlar", "Icons that came with the program", "Mitgelieferte Symbole") } };
            l.AddRange(Klasorler().Select(x => new Cikan { Tur = "klasor", Id = x, Ad = Path.GetFileName(x) }));
            l.AddRange(Paketler().Select(x => new Cikan { Tur = "paket", Id = Path.GetFileName(x.Klasor), Ad = (x.Ad + " " + x.Surum).Trim() }));
            return l.Where(x => !gizli.Any(y => Ayni(y, x.Tur, x.Id))).ToList();
        }
        // v31.0: sağ tıkla silinen kategori ve ikonlar. Kaynağıyla birlikte saklanır: sonradan eklenen klasördeki aynı adlılar görünür
        public static void KategoriSil(string ad)
        {
            if (GomuluKaynaklar().Any(x => x.Ad == ad)) CikanYaz("kategori", "gomulu>" + ad, ad);
            foreach (var k in Klasorler()) if (Path.GetFileName(k) == ad || Directory.Exists(Path.Combine(k, ad))) CikanYaz("kategori", k + ">" + ad, ad);
            foreach (var p in Paketler()) if (p.Ad == ad) CikanYaz("paket", Path.GetFileName(p.Klasor), (p.Ad + " " + p.Surum).Trim());
        }
        // "Kendi logolarım" boşken, "Hazır logolar" istenmedikçe listede durmaz
        static string KendiAd { get { return Dil.T("Kendi logolarım", "My logos", "Meine Logos"); } }
        static string HazirAd { get { return Dil.T("Hazır logolar", "Built-in logos", "Fertige Logos"); } }
        public static bool KendiAcik { get { return !Cikanlar().Any(x => Ayni(x, "kategori", "kendi")); } set { CikanYaz("kategori", "kendi", value ? null : KendiAd); } }
        public static bool HazirAcik { get { return Cikanlar().Any(x => Ayni(x, "acik", "hazir")); } set { CikanYaz("acik", "hazir", value ? HazirAd : null); } }
        public static void IkonSil(Oge o)
        {
            CikanYaz("ikon", o.Id, o.Ad); if (o.Tur != Paket) return;
            foreach (var k in Klasorler()) try { foreach (var y in new[] { k }.Concat(Directory.GetDirectories(k)).Select(x => Path.Combine(x, Dosya(o.Id)))) if (File.Exists(y)) CikanYaz("ikon", y, o.Ad); } catch { }   // aynı ikonun ekli klasördeki kopyası
        }
        // "Geri getir" satırları: aynı adlı kategoriler ve tek tek silinen ikonlar birer satırdır
        public static List<KeyValuePair<string, List<Cikan>>> GeriGelecekler()
        {
            var l = Cikanlar(); var ikon = l.Where(x => x.Tur == "ikon").ToList();
            var s = l.Where(x => x.Tur != "ikon" && x.Tur != "acik").GroupBy(x => x.Tur + "|" + x.Ad).Select(x => new KeyValuePair<string, List<Cikan>>(x.First().Ad, x.ToList())).ToList();
            if (ikon.Count > 0) s.Add(new KeyValuePair<string, List<Cikan>>(Dil.T("tek tek silinen ikonlar", "icons deleted one by one", "einzeln gelöschte Symbole"), ikon));
            if (!HazirAcik) s.Add(new KeyValuePair<string, List<Cikan>>(HazirAd, new List<Cikan> { new Cikan { Tur = "kategori", Id = "hazir", Ad = HazirAd } }));
            return s;
        }
        public static void Cikar(Cikan c) { if (c.Tur != "klasor" || Directory.Exists(c.Id)) CikanYaz(c.Tur, c.Id, c.Ad); if (c.Tur == "klasor") KlasorCikar(c.Id); }
        public static void GeriGetir(Cikan c) { if (Ayni(c, "kategori", "hazir")) { HazirAcik = true; return; } if (c.Tur == "klasor") KlasorEkle(c.Id); CikanYaz(c.Tur, c.Id, null); }
        // v33.0: programla gelen ikonların hepsini geri yükler; eklenenlere ve hazır logolara dokunmaz
        public static void VarsayilanYukle()
        {
            foreach (var c in Cikanlar().Where(x => x.Tur == "gomulu" || x.Tur == "kategori" && x.Id.StartsWith("gomulu>", StringComparison.Ordinal) || x.Tur == "ikon" && x.Id.StartsWith("@kp-", StringComparison.Ordinal))) CikanYaz(c.Tur, c.Id, null);
        }
        // Klasördeki resim sayısını döndürür; resim yoksa eklemez
        public static int KlasorEkle(string klasor)
        {
            klasor = klasor.Trim().Trim('"').TrimEnd('\\', '/'); if (!Directory.Exists(klasor)) throw new DirectoryNotFoundException(Dil.T("Klasör bulunamadı: ", "Folder not found: ", "Ordner nicht gefunden: ") + klasor);
            int n = Directory.GetFiles(klasor).Count(Resim) + Directory.GetDirectories(klasor).Sum(x => Directory.GetFiles(x).Count(Resim));
            if (n > 0) KlasorYaz(Klasorler().Where(x => !x.Equals(klasor, StringComparison.OrdinalIgnoreCase)).Concat(new[] { klasor }));
            if (n > 0)   // yeniden eklenen klasör bütün ikonlarıyla gelir
                foreach (var c in Cikanlar().Where(x => Ayni(x, "klasor", klasor) || x.Tur == "kategori" && x.Id.StartsWith(klasor + ">", StringComparison.OrdinalIgnoreCase) || x.Tur == "ikon" && x.Id.StartsWith(klasor + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))) CikanYaz(c.Tur, c.Id, null);
            return n;
        }
        public static void KlasorCikar(string klasor) { KlasorYaz(Klasorler().Where(x => !x.Equals(klasor, StringComparison.OrdinalIgnoreCase))); }
        // "geri-al-mavi.png" → "geri al", Mavi. Aynı dosya bir pakette de varsa oradaki ad ve etiketler alınır.
        static Oge Dosyadan(string f, string kategori, Dictionary<string, Oge> bilgi)
        {
            string dosya = Path.GetFileName(f), ad = Path.GetFileNameWithoutExtension(f).Replace('_', ' '), renk = ""; Oge o;
            if (bilgi.TryGetValue(dosya, out o)) return new Oge(Paket, f, o.Ad, o.AraEtiket + " " + kategori) { Renk = o.Renk, PaketAd = kategori };
            int i = ad.LastIndexOf('-'); if (i > 0) { string s = Sade(ad.Substring(i + 1)); renk = Renkler.FirstOrDefault(x => Sade(x) == s) ?? ""; if (renk != "") ad = ad.Substring(0, i); }
            return new Oge(Paket, f, ad.Replace('-', ' ').Trim(), kategori) { Renk = renk, PaketAd = kategori };
        }
        // Soldaki listede görünecek kaynaklar: gömülü ikonların kategorileri, klasörlerin kategorileri (aynı adlılar birleşir), paketlerin kalan ikonları; aynı dosya bir kez
        public class Kaynak { public string Ad = "", Klasor = ""; public List<Oge> Ogeler; }
        public static List<Kaynak> Kaynaklar()
        {
            var paketler = Paketler(); var bilgi = new Dictionary<string, Oge>(StringComparer.OrdinalIgnoreCase); foreach (var o in paketler.SelectMany(x => x.Ogeler)) bilgi[Dosya(o.Id)] = o;
            var gizli = Cikanlar(); paketler.RemoveAll(x => gizli.Any(y => Ayni(y, "paket", Path.GetFileName(x.Klasor))));
            var gizliKat = new HashSet<string>(gizli.Where(x => x.Tur == "kategori").Select(x => x.Id), StringComparer.OrdinalIgnoreCase); var gizliIkon = new HashSet<string>(gizli.Where(x => x.Tur == "ikon").Select(x => x.Id), StringComparer.OrdinalIgnoreCase);
            // silinen kategorinin ve ikonun paketteki kopyası da görünmez
            var silinen = new HashSet<string>(gizliIkon.Select(x => Dosya(x)).Concat(GomuluKaynaklar().Where(x => gizliKat.Contains("gomulu>" + x.Ad)).SelectMany(x => x.Ogeler).Select(x => Dosya(x.Id))), StringComparer.OrdinalIgnoreCase);
            var l = GomuluKaynaklar().Where(x => !gizli.Any(y => y.Tur == "gomulu") && !gizliKat.Contains("gomulu>" + x.Ad)).Select(x => new Kaynak { Ad = x.Ad, Ogeler = x.Ogeler.Where(y => !gizliIkon.Contains(y.Id)).ToList() }).Where(x => x.Ogeler.Count > 0).ToList(); var gorulen = new HashSet<string>(l.SelectMany(x => x.Ogeler).Select(x => Dosya(x.Id)), StringComparer.OrdinalIgnoreCase);
            foreach (var kok in Klasorler())
                foreach (var k in new[] { kok }.Concat(Directory.Exists(kok) ? Directory.GetDirectories(kok).OrderBy(x => Path.GetFileName(x), StringComparer.CurrentCultureIgnoreCase) : Enumerable.Empty<string>()))
                    try
                    {
                        var ad = Path.GetFileName(k); if (!Directory.Exists(k)) continue;
                        if (gizliKat.Contains(kok + ">" + ad)) { silinen.UnionWith(Directory.GetFiles(k).Select(x => Path.GetFileName(x))); continue; }
                        var ogeler = Directory.GetFiles(k).Where(x => Resim(x) && !gizliIkon.Contains(x) && !gorulen.Contains(Path.GetFileName(x))).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).Select(f => Dosyadan(f, ad, bilgi)).ToList(); if (ogeler.Count == 0) continue;
                        foreach (var o in ogeler) gorulen.Add(Path.GetFileName(o.Id)); var ayni = l.FirstOrDefault(x => x.Ad == ad); if (ayni != null) ayni.Ogeler.AddRange(ogeler); else l.Add(new Kaynak { Ad = ad, Klasor = kok, Ogeler = ogeler });
                    }
                    catch { }
            foreach (var p in paketler) { bool sonradan = gizli.Any(y => Ayni(y, "acik", "paket:" + Path.GetFileName(p.Klasor))); var kalan = p.Ogeler.Where(x => !gorulen.Contains(Path.GetFileName(x.Id)) && !gizliIkon.Contains(x.Id) && (sonradan || !silinen.Contains(Path.GetFileName(x.Id)))).ToList(); if (kalan.Count > 0) l.Add(new Kaynak { Ad = p.Ad, Ogeler = kalan }); }
            return l;
        }

        // .streamDeckIconPack (zip) dosyasını Deck'in kendi klasörüne açar; Stream Deck kaldırılsa da durur
        public static IkonPaketi PaketEkle(string dosya)
        {
            using (var f = File.OpenRead(dosya)) using (var zip = new ZipArchive(f, ZipArchiveMode.Read))
            {
                var liste = zip.Entries.FirstOrDefault(x => x.Name == "icons.json");
                var parca = liste == null ? new string[0] : liste.FullName.Split('/', '\\');
                string ad = parca.Length > 1 ? parca[parca.Length - 2] : Path.GetFileNameWithoutExtension(dosya) + ".sdIconPack";
                if (liste == null || ad.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || ad.Trim('.', ' ') == "") throw new FormatException(Dil.T("Bu bir Stream Deck ikon paketi değil.", "This is not a Stream Deck icon pack.", "Das ist kein Stream-Deck-Symbolpaket."));
                if (!ad.EndsWith(".sdIconPack", StringComparison.OrdinalIgnoreCase)) ad += ".sdIconPack";
                string hedef = Path.Combine(PaketKlasoru, ad), ikonlar = Path.Combine(hedef, "icons"); Directory.CreateDirectory(ikonlar);
                foreach (var e in zip.Entries.Where(x => x.Name != "" && x != liste))
                {
                    var n = Path.GetFileName(e.Name);   // yalnız ad: klasör dışına yazılmasın
                    bool ikon = Regex.IsMatch(e.FullName, @"(^|[/\\])icons[/\\][^/\\]+$") && Uzantilar.Contains(Path.GetExtension(n).ToLowerInvariant());
                    if (!ikon && n != "manifest.json") continue;
                    using (var k = e.Open()) using (var h = File.Create(Path.Combine(ikon ? ikonlar : hedef, n))) k.CopyTo(h);
                }
                using (var k = liste.Open()) using (var h = File.Create(Path.Combine(hedef, "icons.json"))) k.CopyTo(h);   // en son: yarım kalan paket okunmaz
                CikanYaz("paket", ad, null); CikanYaz("acik", "paket:" + ad, ad);   // eklenen paket bütün ikonlarıyla gelir
                foreach (var c in Cikanlar().Where(x => x.Tur == "ikon" && x.Id.StartsWith(hedef + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))) CikanYaz(c.Tur, c.Id, null);
                return PaketOku(hedef);
            }
        }

        // ---- arama ----
        static readonly HashSet<string> Dolgu = new HashSet<string> { "tus", "tusu", "tuslari", "tuslar", "buton", "butonu", "dugme", "dugmesi", "ikon", "ikonu", "icon", "simge", "simgesi", "logo", "logosu", "resim", "resmi", "ve", "ile", "taste", "tasten", "symbol", "button", "und", "and", "bir" };
        // Bir sözcüğün karşılıkları ve ağırlıkları: kendisi, sözlükteki İngilizceleri
        static Dictionary<string, float> Acilim(string t)
        {
            var d = new Dictionary<string, float> { { t, 1f } };
            foreach (var k in sozluk)
            {
                float a = k.Key == t ? 1f : t.Length >= 3 && k.Key.StartsWith(t, StringComparison.Ordinal) ? 0.6f : k.Key.Length >= 4 && t.Length - k.Key.Length <= 5 && t.StartsWith(k.Key, StringComparison.Ordinal) ? 0.8f : 0;   // "oyn" → oynat, "kameralar" → kamera
                if (a > 0) for (int i = 0; i < k.Value.Length; i++) { float v = a * Math.Max(0.6f, 0.97f - i * 0.05f), eski; if (!d.TryGetValue(k.Value[i], out eski) || eski < v) d[k.Value[i]] = v; }
            }
            return d;
        }
        static float Puan(Oge o, string s)
        {
            string t = " " + s + " ";
            if (o.AraAd == t) return 12; if (o.AraAd.StartsWith(t, StringComparison.Ordinal)) return 10; if (o.AraAd.IndexOf(t, StringComparison.Ordinal) >= 0) return 8;
            if (o.AraEtiket.IndexOf(t, StringComparison.Ordinal) >= 0) return 4.5f; if (s.Length < 2) return 0;
            t = " " + s;
            if (o.AraAd.IndexOf(t, StringComparison.Ordinal) >= 0) return 5; if (o.AraEtiket.IndexOf(t, StringComparison.Ordinal) >= 0) return 2.5f;
            return s.Length >= 4 && o.AraAd.IndexOf(s, StringComparison.Ordinal) >= 0 ? 2 : 0;
        }
        public static List<Oge> Ara(IEnumerable<Oge> hepsi, string soru, string renk, int enCok)
        {
            Yukle(); var liste = hepsi.ToList(); string q = " " + Sade(soru) + " "; var parcalar = new List<string>();
            if (q.Trim() == "") return new List<Oge>();
            // renk adı yazıldıysa listeden seçilen rengin yerine geçer: "mavi oynat"
            foreach (var r in liste.Select(x => x.Renk).Where(x => x != "").Distinct()) { var s = " " + Sade(r) + " "; if (q.Contains(s) && q.Trim() != s.Trim()) { renk = r; q = q.Replace(s, " "); break; } }
            foreach (var k in sozluk.Select(x => x.Key).Where(x => x.IndexOf(' ') > 0).Distinct().OrderByDescending(x => x.Length)) if (q.Contains(" " + k + " ")) { parcalar.Add(k); q = q.Replace(" " + k + " ", "  "); }
            var tek = q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList(); var dolu = tek.Where(x => !Dolgu.Contains(x)).ToList();
            parcalar.AddRange(dolu.Count > 0 || parcalar.Count > 0 ? dolu : tek);
            var acilim = parcalar.Distinct().Select(Acilim).ToList(); var ek = new[] { 0f, 3f, 2f };
            return liste.Where(o => renk == "" || o.Renk == "" || o.Renk == renk).Select(o =>
            {
                int n = 0; float p = 0;
                foreach (var a in acilim) { float en = 0; foreach (var k in a) { float v = k.Value * 12 <= en ? 0 : Puan(o, k.Key) * k.Value; if (v > en) en = v; } if (en > 0) { n++; p += en; } }
                return new { o, n, p = p + ek[o.Tur] };
            }).Where(x => x.n > 0).OrderByDescending(x => x.n).ThenByDescending(x => x.p).ThenBy(x => x.o.Ad.Length).ThenBy(x => x.o.Ad, StringComparer.Ordinal).Take(enCok).Select(x => x.o).ToList();
        }
        public static List<Oge> HazirOgeler(IEnumerable<string[]> l) { return l.Select(h => new Oge(HazirK, h[0], TusLogo.HazirAd(h), string.Join(",", h.Skip(1)))).ToList(); }
        // Tuş ayarındaki düğmede görünen ad
        public static string Ad(string id)
        {
            string ad; if (string.IsNullOrEmpty(id)) return ""; if (Benim(id)) { var o = GomuluKaynaklar().SelectMany(x => x.Ogeler).FirstOrDefault(x => x.Id == id); return o == null ? "" : o.Ad; }
            if (Adlar().TryGetValue(Path.GetFileName(id), out ad)) return ad;
            return Path.GetFileName(Path.GetDirectoryName(id) ?? "") == "paket" ? DosyaAdi(id).Replace('-', ' ') : "";
        }
    }

    // Logo seçme penceresi (v1.5; v1.8'de arama). Solda klasörler, sağda logolar; logoya tek tık seçer ve kapatır.
    class LogoSec : Form
    {
        // Klasör adı (TR/EN/DE) ve ilk logosu; klasör sonraki klasörün ilk logosuna kadar sürer
        static readonly string[][] Klasorler =
        {
            new[] { "Platformlar", "Platforms", "Plattformen", "@youtube" }, new[] { "Monitör", "Monitor", "Monitor", "@ik-msol" }, new[] { "Yayın", "Broadcast", "Sendung", "@ik-yayin" },
            new[] { "Müzik", "Music", "Musik", "@ik-muzik" }, new[] { "Kulaklık", "Headphones", "Kopfhörer", "@ik-kulaklik" }, new[] { "vMix", "vMix", "vMix", "@vm-pgm" }
        };
        public static List<string[]> Icindekiler(int k)
        {
            Func<int, int> bas = i => i < Klasorler.Length ? Array.FindIndex(TusLogo.Hazir, h => h[0] == Klasorler[i][3]) : TusLogo.Hazir.Length;
            return TusLogo.Hazir.Skip(bas(k)).Take(bas(k + 1) - bas(k)).ToList();
        }
        public static int KlasorSayisi { get { return Klasorler.Length; } }
        public static void Sigdir(Graphics g, Bitmap b, bool tekRenk, RectangleF alan)
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            float o = Math.Min(alan.Width / b.Width, alan.Height / b.Height); var yer = new RectangleF(alan.X + (alan.Width - b.Width * o) / 2, alan.Y + (alan.Height - b.Height * o) / 2, b.Width * o, b.Height * o);
            if (tekRenk) TusIzgara.RenkliCiz(g, b, yer, Tema.Metin); else g.DrawImage(b, yer);
        }

        // Klasörler ve logolar tek yüzeye çizilir; ölçüler yüzeyin boyutundan gelir. Logolar fare tekerleğiyle kayar.
        class Raf : Control
        {
            const int Sutun = 7, Satir = 7, KSatir = 25; const float SolOran = 0.26f;
            public List<string> KAd = new List<string>(); public int Klasor; public string Secili = "", Bos = "";
            public Action<LogoKitap.Oge> Secildi, Uzerinde, SagTik; public Action<int> KlasorSagTik, KlasorSecildi; public Action Kaydi;
            List<LogoKitap.Oge> l = new List<LogoKitap.Oge>(); int ust, kUst, ustundeK = -1, ustundeL = -1;
            readonly Dictionary<string, Bitmap> kucuk = new Dictionary<string, Bitmap>();
            public Raf() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); TabStop = false; Tag = "sabit"; }
            public void Goster(List<LogoKitap.Oge> yeni) { l = yeni; int s = l.FindIndex(x => x.Id == Secili); ust = Math.Max(0, Math.Min(EnUst, s / Sutun - 1)); Bak(new Point(-1, -1)); Invalidate(); if (Kaydi != null) Kaydi(); }
            public int EnUst { get { return Math.Max(0, (l.Count + Sutun - 1) / Sutun - Satir); } }
            public int Ust { get { return ust; } set { int y = Math.Max(0, Math.Min(EnUst, value)); if (y == ust) return; ust = y; Invalidate(); if (Kaydi != null) Kaydi(); } }
            public const int GorunenSatir = Satir;
            public void Kaydir(Point p, int delta)
            {
                if (p.X >= 0 && p.X < Width * SolOran && KAd.Count > KSatir) { kUst = Math.Max(0, Math.Min(KAd.Count - KSatir, kUst - Math.Sign(delta))); Invalidate(); }
                else Ust -= Math.Sign(delta) * (Math.Abs(delta) >= 240 ? 2 : 1);
                Bak(p);
            }
            RectangleF KYer(int i) { float h = Height / (float)KSatir; return new RectangleF(0, (i - kUst) * h, Width * SolOran, h - 3); }
            RectangleF LYer(int i) { float x0 = Width * (SolOran + 0.015f), w = (Width - x0) / Sutun, h = Height / (float)Satir; return new RectangleF(x0 + i % Sutun * w + 2, (i / Sutun - ust) * h + 2, w - 5, h - 5); }
            public void Unut(string id) { Bitmap b; if (kucuk.TryGetValue(id, out b)) { if (b != null) b.Dispose(); kucuk.Remove(id); } }
            Bitmap Resim(LogoKitap.Oge o)
            {
                Bitmap b; if (kucuk.TryGetValue(o.Id, out b)) return b;
                if (kucuk.Count > 300) { foreach (var x in kucuk.Values) if (x != null) x.Dispose(); kucuk.Clear(); }
                try
                {
                    if (o.Tur == LogoKitap.HazirK) { var h = TusLogo.Al(o.Id); b = h == null ? null : new Bitmap(h); }
                    else if (LogoKitap.Benim(o.Id)) b = LogoKitap.Ciz(o.Id);
                    else using (var ms = new MemoryStream(File.ReadAllBytes(o.Id))) using (var im = Image.FromStream(ms)) { float k = Math.Min(1f, 160f / Math.Max(im.Width, im.Height)); b = new Bitmap(im, Math.Max(1, (int)(im.Width * k)), Math.Max(1, (int)(im.Height * k))); }
                }
                catch { b = null; }
                return kucuk[o.Id] = b;
            }
            protected override void Dispose(bool d) { if (d) { foreach (var x in kucuk.Values) if (x != null) x.Dispose(); kucuk.Clear(); } base.Dispose(d); }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; g.Clear(Tema.Zemin); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                for (int i = kUst; i < KAd.Count && i < kUst + KSatir; i++)
                {
                    var y = KYer(i); bool acik = i == Klasor;
                    if (acik || i == ustundeK) using (var f = new SolidBrush(acik ? Color.FromArgb(46, 110, 220) : Tema.Kenar)) g.FillRectangle(f, y);
                    TextRenderer.DrawText(g, KAd[i], Font, Rectangle.Round(RectangleF.Inflate(y, -8, 0)), acik ? Color.White : Tema.Metin, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                if (kUst > 0) TextRenderer.DrawText(g, "▲", Font, Rectangle.Round(KYer(kUst)), Tema.Mavi, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);   // listede yukarıda / aşağıda başka klasör var
                if (KAd.Count > kUst + KSatir) TextRenderer.DrawText(g, "▼", Font, Rectangle.Round(KYer(kUst + KSatir - 1)), Tema.Mavi, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                if (l.Count == 0) { float x0 = Width * (SolOran + 0.03f); TextRenderer.DrawText(g, Bos, Font, Rectangle.Round(new RectangleF(x0, 0, Width - x0, Height)), Tema.Ikincil, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak); }
                for (int i = ust * Sutun; i < l.Count && i < (ust + Satir) * Sutun; i++)
                {
                    var y = LYer(i); bool sec = l[i].Id == Secili, tek = TusLogo.TekRenk(l[i].Id);
                    using (var f = new SolidBrush(l[i].Tur == LogoKitap.Paket || l[i].Tur == LogoKitap.Kendi ? Color.FromArgb(40, 43, 49) : Tema.Giris)) g.FillRectangle(f, y);   // saydam beyaz resimler açık temada da görünsün
                    using (var p = new Pen(sec || i == ustundeL ? Tema.Mavi : Tema.Kenar, sec ? 3 : 1)) g.DrawRectangle(p, y.X, y.Y, y.Width, y.Height);
                    var b = Resim(l[i]); if (b != null) Sigdir(g, b, tek, RectangleF.Inflate(y, -y.Width * 0.16f, -y.Height * 0.16f));
                }
            }
            void Bak(Point p)
            {
                int k = -1, n = -1;
                for (int i = kUst; i < KAd.Count && i < kUst + KSatir; i++) if (KYer(i).Contains(p)) k = i;
                for (int i = ust * Sutun; i < l.Count && i < (ust + Satir) * Sutun; i++) if (LYer(i).Contains(p)) n = i;
                if (k == ustundeK && n == ustundeL && n < 0) return;
                ustundeK = k; ustundeL = n; Cursor = k >= 0 || n >= 0 ? Cursors.Hand : Cursors.Default; Invalidate();
                if (Uzerinde != null) Uzerinde(n >= 0 ? l[n] : null);
            }
            protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Bak(e.Location); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Bak(new Point(-1, -1)); }
            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e); Bak(e.Location);
                if (e.Button == MouseButtons.Right) { if (ustundeK >= 0) { if (KlasorSagTik != null) KlasorSagTik(ustundeK); } else if (ustundeL >= 0 && SagTik != null) SagTik(l[ustundeL]); return; }
                if (e.Button != MouseButtons.Left) return;
                if (ustundeK >= 0) { if (KlasorSecildi != null) KlasorSecildi(ustundeK); }
                else if (ustundeL >= 0 && Secildi != null) Secildi(l[ustundeL]);
            }
        }

        // Tek satırlık ad penceresi; vazgeçilirse null
        static string AdSor(IWin32Window sahip, string ilk) { return Sor(sahip, Dil.T("Logonun adı", "Logo name", "Name des Logos"), Dil.T("Ararken yazacağınız ad ya da sözcükler:", "Name or words to search for:", "Name oder Suchwörter:"), ilk, false); }
        static string Sor(IWin32Window sahip, string baslik, string soru, string ilk, bool klasor)
        {
            using (var f = new Form { Text = baslik, Font = new Font("Segoe UI", 9.5f), AutoScaleMode = AutoScaleMode.Dpi, AutoScaleDimensions = new SizeF(96f, 96f), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(380, 122) })
            {
                var t = new TextBox { Text = ilk, Location = new Point(12, 40), Size = new Size(356, 26) };
                var tamam = new Button { Text = Dil.T("Tamam", "OK", "OK"), Location = new Point(162, 80), Size = new Size(100, 30), FlatStyle = FlatStyle.System, DialogResult = DialogResult.OK };
                var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), Location = new Point(268, 80), Size = new Size(100, 30), FlatStyle = FlatStyle.System, DialogResult = DialogResult.Cancel };
                f.Controls.AddRange(new Control[] { new Label { Text = soru, Location = new Point(12, 12), Size = new Size(356, 22) }, t, tamam, vazgec });
                if (klasor)
                {
                    var gozat = new Button { Text = Dil.T("Gözat…", "Browse…", "Suchen…"), Location = new Point(12, 80), Size = new Size(100, 30), FlatStyle = FlatStyle.System }; f.Controls.Add(gozat);
                    gozat.Click += (o, e) => { using (var d = new FolderBrowserDialog { SelectedPath = t.Text, ShowNewFolderButton = false }) if (d.ShowDialog(f) == DialogResult.OK) t.Text = d.SelectedPath; };
                }
                f.AcceptButton = tamam; f.CancelButton = vazgec; f.Load += (o, e) => { Tema.Uygula(f); t.SelectAll(); };
                return f.ShowDialog(sahip) == DialogResult.OK ? t.Text.Trim() : null;
            }
        }

        public string Secilen;
        public bool Degisti;   // bir logonun resmi değişti ya da silindi: tuşlar yeniden çizilir
        public Func<string, List<VmixTus>> Kullananlar;
        static string sonRenk;   // pencere yeniden açılınca aynı renk
        readonly TextBox ara; readonly Raf raf;
        public void Yaz(string s) { ara.Text = s; raf.Refresh(); }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); raf.Kaydir(raf.PointToClient(MousePosition), e.Delta); }
        public LogoSec(string simdiki, bool vmix)
        {
            Text = Dil.T("Logo seç", "Choose logo", "Logo wählen"); Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96f, 96f);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(760, 643);
            Secilen = simdiki;
            Action<string> bitir = yol => { Secilen = yol; DialogResult = DialogResult.OK; };
            ara = new TextBox { Location = new Point(12, 12), Size = new Size(552, 26) };
            string ipucu = Dil.T("Logo ara: ileri geri, kamera, kulaklık…", "Search logos: next, camera, headphones…", "Logo suchen: weiter, Kamera, Kopfhörer…");
            ara.HandleCreated += (o, e) => { try { SendMessage(ara.Handle, 0x1501, (IntPtr)1, ipucu); } catch { } };
            var lblRenk = new Label { Text = Dil.T("Renk", "Colour", "Farbe"), Location = new Point(572, 14), Size = new Size(50, 22), TextAlign = ContentAlignment.MiddleRight };
            var cmbRenk = new ComboBox { Location = new Point(626, 12), Size = new Size(122, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            var ad = new Label { Location = new Point(12, 575), Size = new Size(736, 20), TextAlign = ContentAlignment.MiddleRight, AutoEllipsis = true, UseMnemonic = false };
            raf = new Raf { Location = new Point(12, 46), Size = new Size(716, 525), Secili = simdiki };
            var kaydirma = new VScrollBar { Location = new Point(731, 46), Size = new Size(17, 525), TabStop = false };

            var klasorler = new List<KeyValuePair<string, List<LogoKitap.Oge>>>(); int kendiNo = -1, hazirNo = -1; var kokler = new List<string>(); var hepsi = new List<LogoKitap.Oge>(); bool dolduruluyor = false;
            Func<string> renkSecili = () => cmbRenk.SelectedIndex > 0 ? (string)cmbRenk.SelectedItem : "";
            Action yukle = () =>
            {
                klasorler.Clear(); kokler.Clear(); Action<string, List<LogoKitap.Oge>, string> koy = (a, x, kok) => { klasorler.Add(new KeyValuePair<string, List<LogoKitap.Oge>>(a, x)); kokler.Add(kok); };
                var kendiler = LogoKitap.KendiAcik ? LogoKitap.Kendiler() : new List<LogoKitap.Oge>(); kendiNo = kendiler.Count > 0 ? 0 : -1;
                if (kendiNo == 0) koy(Dil.T("Kendi logolarım", "My logos", "Meine Logos"), kendiler, "");
                foreach (var k in LogoKitap.Kaynaklar()) koy(k.Ad, k.Ogeler, k.Klasor);
                hazirNo = LogoKitap.HazirAcik ? klasorler.Count : -1; var silinen = LogoKitap.Cikanlar();
                if (hazirNo >= 0) koy(Dil.T("Hazır logolar", "Built-in logos", "Fertige Logos"), LogoKitap.HazirOgeler(TusLogo.Hazir).Where(x => !silinen.Any(y => y.Tur == "ikon" && y.Id == x.Id)).ToList(), "");
                raf.KAd = klasorler.Select(x => x.Key).ToList(); hepsi = klasorler.SelectMany(x => x.Value).ToList();
                var renkler = hepsi.Where(x => x.Renk != "").GroupBy(x => x.Renk).OrderByDescending(x => x.Count()).Select(x => x.Key).Take(24).ToList();
                dolduruluyor = true; cmbRenk.Items.Clear(); cmbRenk.Items.Add(Dil.T("Hepsi", "All", "Alle")); foreach (var r in renkler) cmbRenk.Items.Add(r);
                cmbRenk.SelectedIndex = Math.Max(0, sonRenk != null ? renkler.IndexOf(sonRenk) + 1 : renkler.IndexOf("Şeffaf") + 1); dolduruluyor = false;
                cmbRenk.Visible = lblRenk.Visible = renkler.Count > 0; ara.Width = (renkler.Count > 0 ? lblRenk.Left - 8 : cmbRenk.Right) - ara.Left;
            };
            Action goster = () =>
            {
                if (ara.Text.Trim() != "") { raf.Klasor = -1; raf.Bos = Dil.T("Bulunamadı. Başka bir sözcük deneyin.", "Nothing found. Try another word.", "Nichts gefunden. Anderes Wort versuchen."); raf.Goster(LogoKitap.Ara(hepsi, ara.Text, renkSecili(), 700)); return; }
                if (raf.Klasor < 0 || raf.Klasor >= klasorler.Count) raf.Klasor = 0;
                raf.Bos = klasorler.Count > 0 ? "" : Dil.T("Liste boş. “İkon ekle…” ile ekleyin.", "The list is empty. Use “Add icons…”.", "Die Liste ist leer. Mit „Symbole…“ hinzufügen.");
                if (klasorler.Count == 0) { raf.Goster(new List<LogoKitap.Oge>()); return; }
                string renk = renkSecili(); raf.Goster(klasorler[raf.Klasor].Value.Where(x => renk == "" || x.Renk == "" || x.Renk == renk).ToList());
            };
            raf.Kaydi = () => { kaydirma.Enabled = raf.EnUst > 0; kaydirma.LargeChange = Raf.GorunenSatir; kaydirma.Maximum = raf.EnUst + Raf.GorunenSatir - 1; kaydirma.Value = raf.Ust; };
            kaydirma.ValueChanged += (o, e) => raf.Ust = kaydirma.Value;
            raf.Uzerinde = o => ad.Text = o == null ? "" : o.Ad + (o.Renk == "" ? "" : " - " + o.Renk) + (o.PaketAd == "" ? "" : "   ·   " + o.PaketAd);
            raf.KlasorSecildi = i => { raf.Klasor = i; if (ara.Text != "") ara.Text = ""; else goster(); };
            raf.Secildi = o =>
            {
                try { bitir(o.Tur == LogoKitap.Paket && !LogoKitap.Benim(o.Id) ? TusLogo.Kopyala(o.Id, true) : o.Id); }   // paket silinse de tuş bozulmasın
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Logo", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            Action<Action> dene = is_ => { try { Cursor = Cursors.WaitCursor; is_(); } catch (Exception ex) { MessageBox.Show(this, ex.Message, "Logo", MessageBoxButtons.OK, MessageBoxIcon.Warning); } finally { Cursor = Cursors.Default; } };
            Button kaldir = null;
            raf.SagTik = o =>
            {
                var m = new ContextMenuStrip();
                if (o.Tur != LogoKitap.Kendi)
                {
                    m.Items.Add(Dil.T("Sil", "Delete", "Löschen"), null, (x, y) => dene(() => { int yer = raf.Ust; LogoKitap.IkonSil(o); yukle(); goster(); raf.Ust = yer; }));
                    m.Show(MousePosition); return;
                }
                m.Items.Add(Dil.T("Adını değiştir…", "Rename…", "Umbenennen…"), null, (x, y) => { var yeni = AdSor(this, o.Ad); if (string.IsNullOrEmpty(yeni)) return; try { LogoKitap.Adlandir(o.Id, yeni); } catch { } yukle(); goster(); });
                m.Items.Add(Dil.T("Resmi değiştir…", "Change picture…", "Bild ändern…"), null, (x, y) =>
                {
                    using (var d = new OpenFileDialog { Filter = Dil.T("Resim", "Image", "Bild") + "|*.png;*.jpg;*.jpeg;*.gif;*.bmp" })
                        if (d.ShowDialog(this) == DialogResult.OK) dene(() => { LogoKitap.Degistir(o.Id, d.FileName); Degisti = true; raf.Unut(o.Id); yukle(); goster(); });
                });
                m.Items.Add(Dil.T("Sil", "Delete", "Löschen"), null, (x, y) =>
                {
                    var kullanan = Kullananlar == null ? new List<VmixTus>() : Kullananlar(o.Id);
                    string soru = string.Format(Dil.T("“{0}” silinsin mi?", "Delete “{0}”?", "„{0}“ löschen?"), o.Ad) + (kullanan.Count == 0 ? "" : "\r\n\r\n" + string.Format(Dil.T("Bu logoyu kullanan tuş sayısı: {0}. Silerseniz logosuz kalırlar.", "Buttons using this logo: {0}. They will have no logo if you delete it.", "Tasten mit diesem Logo: {0}. Nach dem Löschen haben sie kein Logo."), kullanan.Count));
                    if (MessageBox.Show(this, soru, "Logo", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                    dene(() => { LogoKitap.Sil(o.Id); foreach (var t in kullanan) t.Ad = ""; if (Secilen == o.Id) { Secilen = ""; raf.Secili = ""; kaldir.Enabled = false; } Degisti = true; raf.Unut(o.Id); yukle(); goster(); });
                });
                m.Show(MousePosition);
            };
            raf.KlasorSagTik = i =>
            {
                string kad = klasorler[i].Key; var m = new ContextMenuStrip();
                m.Items.Add((Dil.T("Sil: ", "Delete: ", "Löschen: ") + kad).Replace("&", "&&"), null, (x, y) => dene(() =>
                {
                    if (i == kendiNo) LogoKitap.KendiAcik = false; else if (i == hazirNo) LogoKitap.HazirAcik = false; else LogoKitap.KategoriSil(kad);
                    if (raf.Klasor > i) raf.Klasor--; yukle(); if (raf.Klasor >= klasorler.Count) raf.Klasor = Math.Max(0, klasorler.Count - 1); goster();
                }));
                m.Show(MousePosition);
            };
            ara.TextChanged += (o, e) => { if (ara.Text.Trim() == "" && raf.Klasor < 0) raf.Klasor = 0; goster(); };
            cmbRenk.SelectedIndexChanged += (o, e) => { if (dolduruluyor) return; sonRenk = renkSecili(); goster(); };

            var kendi = new Button { Text = Dil.T("Kendi resmim…", "My own picture…", "Eigenes Bild…"), Location = new Point(12, 603), Size = new Size(136, 30), FlatStyle = FlatStyle.System };
            var paket = new Button { Text = Dil.T("İkon ekle…", "Add icons…", "Symbole…"), Location = new Point(156, 603), Size = new Size(146, 30), FlatStyle = FlatStyle.System };
            var varsayilan = new Button { Text = Dil.T("Varsayılan ikonlar", "Default icons", "Standardsymbole"), Location = new Point(310, 603), Size = new Size(146, 30), FlatStyle = FlatStyle.System };
            kaldir = new Button { Text = Dil.T("Logoyu kaldır", "Remove logo", "Logo entfernen"), Location = new Point(464, 603), Size = new Size(124, 30), FlatStyle = FlatStyle.System, Enabled = TusLogo.Al(simdiki) != null };
            var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), Location = new Point(648, 603), Size = new Size(100, 30), FlatStyle = FlatStyle.System, DialogResult = DialogResult.Cancel };
            kaldir.Click += (o, e) => bitir("");
            kendi.Click += (o, e) =>
            {
                using (var d = new OpenFileDialog { Multiselect = true, Filter = Dil.T("Resim", "Image", "Bild") + "|*.png;*.jpg;*.jpeg;*.gif;*.bmp" })
                    if (d.ShowDialog(this) == DialogResult.OK)
                        try
                        {
                            if (d.FileNames.Length == 1)
                            {
                                var isim = AdSor(this, LogoKitap.DosyaAdi(d.FileName)); if (isim == null) return;
                                var yol = TusLogo.Kopyala(d.FileName, false); LogoKitap.Adlandir(yol, isim == "" ? LogoKitap.DosyaAdi(d.FileName) : isim); LogoKitap.KendiAcik = true; bitir(yol); return;
                            }
                            LogoKitap.KendiAcik = true; foreach (var f in d.FileNames) LogoKitap.Adlandir(TusLogo.Kopyala(f, false), LogoKitap.DosyaAdi(f));
                            yukle(); raf.KlasorSecildi(Math.Max(0, kendiNo));
                        }
                        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Logo", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            Action klasorSec = () =>
            {
                var yol = Sor(this, Dil.T("İkon klasörü", "Icon folder", "Symbolordner"), Dil.T("Klasörün yolu (alt klasörler kategori olur):", "Folder path (subfolders become categories):", "Ordnerpfad (Unterordner werden Kategorien):"), "", true); if (string.IsNullOrEmpty(yol)) return;
                int n = LogoKitap.KlasorEkle(yol); if (n == 0) { MessageBox.Show(this, Dil.T("Bu klasörde resim yok.", "No pictures in this folder.", "Keine Bilder in diesem Ordner."), "Logo", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                yukle(); int i = kokler.FindIndex(x => x.Equals(yol.Trim().Trim('"').TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase)); if (i >= 0) raf.KlasorSecildi(i);
            };
            Action paketSec = () =>
            {
                using (var d = new OpenFileDialog { Filter = Dil.T("Stream Deck ikon paketi", "Stream Deck icon pack", "Stream-Deck-Symbolpaket") + "|*.streamDeckIconPack" })
                    if (d.ShowDialog(this) == DialogResult.OK)
                    {
                        var p = LogoKitap.PaketEkle(d.FileName); yukle(); int i = klasorler.FindIndex(x => x.Key == p.Ad); if (i >= 0) raf.KlasorSecildi(i);
                        else if (p.Ogeler.Count == 0) MessageBox.Show(this, Dil.T("Bu pakette okunabilen ikon yok (yalnız PNG, JPG, GIF, BMP okunur).", "No readable icons in this pack (PNG, JPG, GIF, BMP only).", "Keine lesbaren Symbole im Paket (nur PNG, JPG, GIF, BMP)."), "Logo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
            };
            paket.Click += (o, e) =>
            {
                var m = new ContextMenuStrip(); m.Items.Add(Dil.T("Klasör…", "Folder…", "Ordner…"), null, (x, y) => dene(klasorSec)); m.Items.Add(Dil.T("Stream Deck ikon paketi…", "Stream Deck icon pack…", "Stream-Deck-Symbolpaket…"), null, (x, y) => dene(paketSec));
                m.Show(paket, new Point(0, paket.Height));
            };
            varsayilan.Click += (o, e) => dene(() => { LogoKitap.VarsayilanYukle(); yukle(); raf.KlasorSecildi(0); goster(); });
            Controls.AddRange(new Control[] { ara, lblRenk, cmbRenk, raf, kaydirma, ad, kendi, paket, varsayilan, kaldir, vazgec }); CancelButton = vazgec; ActiveControl = ara;
            yukle(); int acilan = klasorler.FindIndex(x => x.Value.Any(y => y.Id == simdiki)); raf.Klasor = acilan >= 0 ? acilan : Math.Max(kendiNo + 1, vmix ? klasorler.FindIndex(x => x.Key == "Yayın ve Canlı") : 0); goster();
            Load += (o, e) => { Tema.Uygula(this); Tema.KoyuKaydirma(kaydirma); };
        }
    }

    // Panelin kendi düğmeleri: soru kartı, kayan yazı, CANLI, üst yazı, yer, saat
    // ================= Canlı Altyazı: programla yalnız bu bilgisayardaki Windows borusundan konuşulur =================
    // Gelen her satır programın durumu (JSON), giden {"komut":"…","deger":"…"} — Stream Deck eklentisiyle aynı yol.
    static class CanliAltyazi
    {
        public class Hal
        {
            public bool Calisiyor, Basliyor, Serit, Ara, Orijinal, Kilit, Takip;
            public string Kaynak = "cikis", Kayit = "", DilKod = "", DilAd = "", HedefKod = "", HedefAd = "";
            public List<string[]> Diller = new List<string[]>();   // kod, ad
            public List<string> Kayitlar = new List<string>();
        }
        // komut, tuştaki ad (TR/EN/DE), listedeki ad (TR/EN/DE)
        public static readonly string[][] Komutlar =
        {
            new[] { "baslat", "BAŞLAT", "START", "START", "Başlat / durdur", "Start / stop", "Start / Stopp" },
            new[] { "dil", "KONUŞULAN", "SPOKEN", "SPRACHE", "Konuşulan dil", "Spoken language", "Gesprochene Sprache" },
            new[] { "hedef", "ALTYAZI", "SUBTITLE", "UNTERTITEL", "Altyazı dili", "Subtitle language", "Untertitelsprache" },
            new[] { "kayit", "AYAR SEÇ", "SETTING", "EINSTELLUNG", "Kayıtlı ayarı seç", "Choose saved setting", "Gespeicherte Einstellung" },
            new[] { "serit", "ŞERİT", "BAR", "LEISTE", "Şeridi göster / gizle", "Show / hide the bar", "Leiste ein / aus" },
            new[] { "buyut", "BÜYÜT", "LARGER", "GRÖSSER", "Yazıyı büyüt", "Larger text", "Größere Schrift" },
            new[] { "kucult", "KÜÇÜLT", "SMALLER", "KLEINER", "Yazıyı küçült", "Smaller text", "Kleinere Schrift" },
            new[] { "alt", "ALTA", "BOTTOM", "UNTEN", "Alta yerleştir", "Move to bottom", "Nach unten" },
            new[] { "ust", "ÜSTE", "TOP", "OBEN", "Üste yerleştir", "Move to top", "Nach oben" },
            new[] { "ara", "ARA ÇEVİRİ", "PREVIEW", "VORSCHAU", "Ara çeviri", "Preview translation", "Vorschau" },
            new[] { "orijinal", "ORİJİNAL", "ORIGINAL", "ORIGINAL", "Orijinal metin", "Original text", "Originaltext" },
            new[] { "kaynak", "SES", "AUDIO", "AUDIO", "Ses çıkışı / girişi", "Audio output / input", "Audioausgabe / -eingang" },
            new[] { "takip", "VİDEO TAKİP", "FOLLOW", "FOLGEN", "Videoyu takip et", "Follow the video", "Video folgen" },
            new[] { "kilit", "KİLİT", "LOCK", "SPERRE", "Şeridi kilitle", "Lock the bar", "Leiste sperren" },
            new[] { "temizle", "TEMİZLE", "CLEAR", "LÖSCHEN", "Altyazıyı temizle", "Clear subtitles", "Untertitel löschen" }
        };
        public static string[] Bul(string komut) { return Komutlar.FirstOrDefault(x => x[0] == komut) ?? Komutlar[0]; }
        public static string Ad(string komut) { var k = Bul(komut); return Dil.T(k[1], k[2], k[3]); }
        public static string UzunAd(string komut) { var k = Bul(komut); return Dil.T(k[4], k[5], k[6]); }

        static volatile Hal son;   // null: program açık değil
        static Stream boru; static bool basladi; static DateTime baslatBekle;
        static readonly object kilit = new object();
        static readonly Queue<string> kuyruk = new Queue<string>();
        static readonly AutoResetEvent var_ = new AutoResetEvent(false);

        public static Hal Bak()
        {
            if (!basladi && Path.DirectorySeparatorChar == '\\')
            {
                basladi = true;
                new Thread(Dinle) { IsBackground = true, Name = "Altyazı" }.Start();
                new Thread(Gonderici) { IsBackground = true, Name = "Altyazı komut" }.Start();
            }
            return son;
        }

        public static Hal Coz(string satir)
        {
            var o = Json.Coz(satir);
            if ((Json.Yazi(o, "surum") ?? "") == "") return null;
            Func<string, bool> b = k => string.Equals(Convert.ToString(Json.Al(o, k)), "true", StringComparison.OrdinalIgnoreCase);
            Func<object, string, string> y = (x, k) => Json.Yazi(x, k) ?? "";
            var h = new Hal
            {
                Calisiyor = b("calisiyor"), Basliyor = b("basliyor"), Serit = b("serit"), Ara = b("ara"), Orijinal = b("orijinal"), Kilit = b("kilit"), Takip = b("takip"),
                Kaynak = y(o, "kaynak") == "giris" ? "giris" : "cikis", Kayit = y(o, "kayit"),
                DilKod = y(Json.Al(o, "dil"), "kod"), DilAd = y(Json.Al(o, "dil"), "ad"), HedefKod = y(Json.Al(o, "hedef"), "kod"), HedefAd = y(Json.Al(o, "hedef"), "ad")
            };
            var diller = Json.Al(o, "diller") as List<object>;
            if (diller != null) h.Diller = diller.Select(x => new[] { y(x, "kod"), y(x, "ad") }).ToList();
            var kayitlar = Json.Al(o, "kayitlar") as List<object>;
            if (kayitlar != null) h.Kayitlar = kayitlar.Select(Convert.ToString).ToList();
            return h;
        }

        static void Dinle()
        {
            while (true)
            {
                try
                {
                    using (var s = new System.IO.Pipes.NamedPipeClientStream(".", "technoscope-canli-altyazi", System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous))
                    {
                        s.Connect(500);
                        lock (kilit) boru = s;
                        var r = new StreamReader(s, new UTF8Encoding(false));
                        string satir;
                        while ((satir = r.ReadLine()) != null)
                        {
                            Hal h; try { h = Coz(satir); } catch { continue; }
                            if (h == null) continue;
                            son = h;
                            if (DateTime.UtcNow < baslatBekle) { baslatBekle = DateTime.MinValue; Yolla("baslat", "ac"); }
                            VmixMotor.Surum++;
                        }
                    }
                }
                catch { }
                lock (kilit) boru = null;
                if (son != null) { son = null; VmixMotor.Surum++; }
                Thread.Sleep(1500);
            }
        }

        static void Yolla(string komut, string deger)
        {
            lock (kuyruk) kuyruk.Enqueue("{\"komut\":\"" + komut + "\",\"deger\":\"" + (deger ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"}\n");
            var_.Set();
        }

        static void Gonderici()
        {
            while (true)
            {
                var_.WaitOne();
                while (true)
                {
                    string s; lock (kuyruk) { if (kuyruk.Count == 0) break; s = kuyruk.Dequeue(); }
                    Stream b; lock (kilit) b = boru;
                    if (b == null) continue;
                    try { var v = Encoding.UTF8.GetBytes(s); b.Write(v, 0, v.Length); b.Flush(); } catch { }
                }
            }
        }

        // Program kapalıyken Başlat tuşu programı açar (yerini program kendisi yazar), açılınca altyazıyı başlatır
        public static bool Bas(string komut, string deger)
        {
            var h = Bak();
            if (h == null) return komut == "baslat" && Ac();
            if (komut == "kayit" && !h.Kayitlar.Contains(deger)) return false;
            Yolla(komut, deger);
            return true;
        }

        static bool Ac()
        {
            try
            {
                var yol = File.ReadAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope", "CanliAltyazi-yol.txt")).Trim('\uFEFF', ' ', '\r', '\n');
                if (!yol.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(yol)) return false;
                Process.Start(new ProcessStartInfo(yol) { WorkingDirectory = Path.GetDirectoryName(yol) });
                baslatBekle = DateTime.UtcNow.AddSeconds(60);
                return true;
            }
            catch { return false; }
        }

        static Bitmap simgeler; static bool simgeBakildi;
        static readonly string[] SimgeSira = { "program", "klasor", "web", "klavye", "metin", "oynatdur", "sonraki", "onceki", "sesac", "seskis", "sessiz", "baslat", "durdur", "serit", "ara", "orijinal", "cikis", "giris", "buyut", "kucult", "alt", "ust", "takip", "kilit", "temizle", "kayit", "dil", "hedef" };
        // Beyaz çizgi simgeler (ses cihazı ve mikrofon tuşu da bunları kullanır)
        public static void Ikon(Graphics g, string ad, RectangleF r, float k)
        {
            if (!simgeBakildi)
            {
                simgeBakildi = true;
                try { var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("altyazi.png"); if (s != null) simgeler = new Bitmap(s); } catch { }
            }
            int i = Array.IndexOf(SimgeSira, ad);
            if (simgeler == null || i < 0) return;
            g.DrawImage(simgeler, new RectangleF(r.X + 30 * k, r.Y + 27 * k, 84 * k, 84 * k), new RectangleF(i * 144 + 0.5f, 0.5f, 143, 143), GraphicsUnit.Pixel);
        }
    }

    // ================= Ses cihazları: Windows'un varsayılan mikrofonunu / hoparlörünü seçer =================
    static class SesCihazi
    {
        public class Aygit { public string Id = "", Ad = ""; public bool Bagli; }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class SayaciSinifi { }
        [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class KuralSinifi { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ISayac
        {
            [PreserveSig] int Listele(int akis, int maske, out IKume k);
            [PreserveSig] int Varsayilan(int akis, int rol, out ICihaz c);
            [PreserveSig] int Getir([MarshalAs(UnmanagedType.LPWStr)] string id, out ICihaz c);
        }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IKume { [PreserveSig] int Say(out int n); [PreserveSig] int Al(int i, out ICihaz c); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ICihaz
        {
            [PreserveSig] int Ac(ref Guid g, int baglam, IntPtr p, out IntPtr o);
            [PreserveSig] int Ozellikler(int kip, out IOzellik s);
            [PreserveSig] int Kimlik([MarshalAs(UnmanagedType.LPWStr)] out string id);
            [PreserveSig] int Durumu(out int d);
        }
        [StructLayout(LayoutKind.Sequential)] struct Anahtar { public Guid G; public int No; }
        [StructLayout(LayoutKind.Sequential)] struct Deger { public ushort Tur, B1, B2, B3; public IntPtr P, P2; }
        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IOzellik { [PreserveSig] int Say(out int n); [PreserveSig] int Sira(int i, out Anahtar a); [PreserveSig] int Oku(ref Anahtar a, out Deger d); }
        [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IKural
        {
            void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9(); void a10();
            [PreserveSig] int VarsayilanYap([MarshalAs(UnmanagedType.LPWStr)] string id, int rol);
        }
        // Bluetooth cihazı bağlı değilse basınca bağlamak için
        [ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ITopoloji { [PreserveSig] int Say(out int n); [PreserveSig] int Baglayici(int i, out IBaglayici b); }
        [ComImport, Guid("9c2c4058-23f5-41de-877a-df3af236a09e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IBaglayici
        {
            void c1(); void c2(); void c3(); void c4(); void c5(); void c6(); void c7();
            [PreserveSig] int BagliCihaz([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }
        [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDenetim { [PreserveSig] int Ozellik(ref Anahtar2 p, int n, IntPtr veri, int boy, out int gelen); }
        [StructLayout(LayoutKind.Sequential)] struct Anahtar2 { public Guid Kume; public int No, Bayrak; }
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Deger d);

        static bool Windows { get { return Path.DirectorySeparatorChar == '\\'; } }
        static ISayac Sayac() { return (ISayac)new SayaciSinifi(); }

        static string Isim(ICihaz c)
        {
            IOzellik o; if (c.Ozellikler(0, out o) != 0) return "";
            var a = new Anahtar { G = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), No = 14 }; Deger d;
            if (o.Oku(ref a, out d) != 0) return "";
            string s = d.Tur == 31 ? Marshal.PtrToStringUni(d.P) : ""; PropVariantClear(ref d); return s ?? "";
        }

        // akis: 0 çıkış, 1 giriş. Bağlı olanlar ve fişi çekili / bağlanmamış olanlar
        static List<Aygit> Tara(int akis)
        {
            var l = new List<Aygit>();
            if (!Windows) return l;
            try
            {
                IKume k; if (Sayac().Listele(akis, 1 | 8, out k) != 0) return l;
                int n; k.Say(out n);
                for (int i = 0; i < n; i++)
                {
                    ICihaz c; string id; int d;
                    if (k.Al(i, out c) != 0 || c.Kimlik(out id) != 0 || c.Durumu(out d) != 0) continue;
                    l.Add(new Aygit { Id = id, Ad = Isim(c), Bagli = d == 1 });
                }
            }
            catch { }
            return l.OrderByDescending(x => x.Bagli).ThenBy(x => x.Ad).ToList();
        }
        static string Secili(int akis, int rol)
        {
            try { ICihaz c; string id; return Windows && Sayac().Varsayilan(akis, rol, out c) == 0 && c.Kimlik(out id) == 0 ? id : ""; }
            catch { return ""; }
        }

        // Tuşların rengi için anlık görüntü; saniyede bir yenilenir, değişince tuşlar yeniden çizilir
        static List<Aygit>[] liste; static string[] secili; static string imza = ""; static System.Windows.Forms.Timer izle;
        static void Yenile()
        {
            liste = new[] { Tara(0), Tara(1) };
            secili = new[] { Secili(0, 0), Secili(1, 0), Secili(0, 2), Secili(1, 2) };
            susuk = new HashSet<string>(liste.SelectMany(x => x).Where(x => x.Bagli && SessizOku(x.Id) == 1).Select(x => x.Id));
            var yeni = string.Join("|", secili) + string.Join("|", liste.SelectMany(x => x).Select(x => x.Id + x.Bagli + susuk.Contains(x.Id)));
            if (yeni != imza) { imza = yeni; VmixMotor.Surum++; }
        }
        // v11.0: cihaz tuşu basılı tutulunca susturulur / açılır
        static HashSet<string> susuk = new HashSet<string>();
        static int SessizOku(string id) { return SessizIslem(id, false); }
        public static bool Susturulmus(string id) { Hazirla(); return susuk.Contains(id); }
        public static void SessizDegistir(string id) { if (!Windows || id == "") return; SessizIslem(id, true); Hazirla(); Yenile(); }
        // degistir: açıksa susturur, susturulmuşsa açar. Dönüş: önceki durum (1 susturulmuş, -1 okunamadı)
        static int SessizIslem(string id, bool degistir)
        {
            ICihaz c = null; IUcSes s = null; int m;
            try
            {
                if (Sayac().Getir(id, out c) != 0) return -1;
                s = Arayuz<IUcSes>(c); if (s == null || s.SessizOku(out m) != 0) return -1;
                var kim = Guid.Empty; if (degistir) s.SessizYaz(m != 0 ? 0 : 1, ref kim);
                return m != 0 ? 1 : 0;
            }
            catch { return -1; }
            finally { foreach (object o in new object[] { s, c }) try { if (o != null) Marshal.ReleaseComObject(o); } catch { } }
        }
        public static void IzlemeyiBirak() { if (izle != null) { izle.Dispose(); izle = null; } }
        static void Hazirla()
        {
            if (izle != null) return;
            Yenile();
            izle = new System.Windows.Forms.Timer { Interval = 1000 };
            izle.Tick += (o, e) => Yenile();
            izle.Start();
        }

        public static List<Aygit> Liste(bool giris) { Hazirla(); return liste[giris ? 1 : 0]; }

        public static string Kimlik(bool giris, string id, string ad)
        {
            Hazirla(); var l = liste[giris ? 1 : 0];
            if (l.Any(x => x.Id == id) || string.IsNullOrEmpty(ad)) return id;
            var a = l.FirstOrDefault(x => x.Ad == ad); return a == null ? id : a.Id;
        }

        // 1 seçili, 0 seçili değil, -1 bağlı değil. rol: 0 her şey, 1 genel ses, 2 aramalar
        public static int Durum(bool giris, string id, int rol)
        {
            Hazirla();
            if (secili[(rol == 2 ? 2 : 0) + (giris ? 1 : 0)] == id) return 1;
            var a = liste[giris ? 1 : 0].FirstOrDefault(x => x.Id == id);
            return a != null && a.Bagli ? 0 : -1;
        }

        static bool Yap(string id, int rol)
        {
            var k = (IKural)new KuralSinifi(); bool ok = true;
            foreach (int r in rol == 1 ? new[] { 0, 1 } : rol == 2 ? new[] { 2 } : new[] { 0, 1, 2 }) ok &= k.VarsayilanYap(id, r) == 0;
            return ok;
        }

        // v22.0: tuşa basınca cihaz seçilir (susturulmuşsa açılır); zaten seçiliyse susturulur / açılır
        public static bool Bas(bool giris, string id, int rol)
        {
            if (!Windows || id == "") return false;
            Hazirla(); Yenile();
            if (Durum(giris, id, rol) == 1) { bool oldu = SessizIslem(id, true) >= 0; Yenile(); return oldu; }
            if (!Sec(giris, id, rol)) return false;
            if (SessizOku(id) == 1) { SessizIslem(id, true); Yenile(); }
            return true;
        }

        public static bool Sec(bool giris, string id, int rol)
        {
            if (!Windows || id == "") return false;
            try
            {
                Hazirla(); Yenile();
                var a = liste[giris ? 1 : 0].FirstOrDefault(x => x.Id == id);
                if (a == null) return false;
                if (a.Bagli) { bool ok = Yap(id, rol); Yenile(); return ok; }
                if (BtSurucu(id) == "") return false;
                // Bluetooth: aynı aygıtın bütün uçlarını bağla, hazır olunca seç
                var kardes = liste[0].Concat(liste[1]).Where(x => Kisa(x.Ad) == Kisa(a.Ad)).Select(x => x.Id).ToList();
                var t = new Thread(() =>
                {
                    try
                    {
                        foreach (var x in kardes) Baglan(x);
                        for (int i = 0; i < 40; i++)
                        {
                            ICihaz c; int d;
                            if (Sayac().Getir(id, out c) == 0 && c.Durumu(out d) == 0 && d == 1) { Yap(id, rol); return; }
                            Thread.Sleep(250);
                        }
                    }
                    catch { }
                }) { IsBackground = true };
                t.Start();
                return true;
            }
            catch { return false; }
        }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IUcSes
        {
            void u1(); void u2(); void u3(); void u4();
            [PreserveSig] int Yaz(float v, ref Guid kim);
            void u6();
            [PreserveSig] int Oku(out float v);
            void u8(); void u9(); void u10(); void u11();
            [PreserveSig] int SessizYaz(int sessiz, ref Guid kim);
            [PreserveSig] int SessizOku(out int sessiz);
        }
        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IOlcer { [PreserveSig] int Tepe(out float t); }
        [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDinle
        {
            [PreserveSig] int Hazirla(int kip, int bayrak, long sure, long aralik, IntPtr bicim, IntPtr oturum);
            void d2(); void d3(); void d4(); void d5();
            [PreserveSig] int Bicim(out IntPtr b);
            void d7();
            [PreserveSig] int Basla();
            [PreserveSig] int Dur();
        }

        // v1.7: seçilen mikrofon ve hoparlörlerin düzeyi, sesi ve sessiz durumu. Bütün iş tek arka plan iş parçacığında, yalnız çubuklar görünürken.
        // Anahtar: "pc:i:<kimlik>" giriş, "pc:o:<kimlik>" çıkış
        public static class Canli
        {
            class Hal { public int Ses = -1; public bool Sessiz; public float Duzey; }
            class Uc { public ICihaz Cihaz; public IUcSes Ses; public IOlcer Olcer; public IDinle Dinle; public float Tepe; public DateTime Deneme; }
            static volatile Dictionary<string, Hal> son = new Dictionary<string, Hal>();
            static volatile string[] istenen = new string[0];
            static readonly Dictionary<string, int> sesIstek = new Dictionary<string, int>(), sessizIstek = new Dictionary<string, int>();   // henüz uygulanmayanlar
            static readonly AutoResetEvent uyan = new AutoResetEvent(false);
            static Thread calisan;
            public static volatile int Surum;

            public static void Izle(string[] anahtarlar)
            {
                if (!Windows || anahtarlar.SequenceEqual(istenen)) return;
                istenen = anahtarlar;
                if (calisan == null) { calisan = new Thread(Dongu) { IsBackground = true, Name = "Ses düzeyi" }; calisan.SetApartmentState(ApartmentState.MTA); calisan.Start(); }
                uyan.Set();
            }
            static Hal Bul(string k) { Hal h; return son.TryGetValue(k, out h) ? h : new Hal(); }
            // -1: cihaz bağlı değil
            public static int Ses(string k) { int v; lock (sesIstek) if (sesIstek.TryGetValue(k, out v)) return v; return Bul(k).Ses; }
            public static bool Sessiz(string k) { int v; lock (sesIstek) if (sessizIstek.TryGetValue(k, out v)) return v == 1; return Bul(k).Sessiz; }
            public static float Duzey(string k) { return Bul(k).Duzey; }
            public static void Ayarla(string k, int v) { if (Ses(k) < 0) return; lock (sesIstek) sesIstek[k] = Math.Max(0, Math.Min(100, v)); uyan.Set(); }
            public static void Sustur(string k) { if (Ses(k) < 0) return; int v = Sessiz(k) ? 0 : 1; lock (sesIstek) sessizIstek[k] = v; uyan.Set(); }

            static void Baglan(Uc u, string k)
            {
                string id = k.Substring(5); int d;
                if (Sayac().Getir(id, out u.Cihaz) != 0 || u.Cihaz.Durumu(out d) != 0 || d != 1) { Kapat(u); return; }
                u.Ses = Arayuz<IUcSes>(u.Cihaz); u.Olcer = Arayuz<IOlcer>(u.Cihaz);
                // Mikrofonun düzeyi ancak biri dinlerken ölçülür. Bluetooth mikrofon açılmaz: kulaklığın müzik kalitesi düşerdi.
                if (k.StartsWith("pc:i:") && BtSurucu(id) == "")
                {
                    u.Dinle = Arayuz<IDinle>(u.Cihaz); IntPtr b;
                    if (u.Dinle != null && u.Dinle.Bicim(out b) == 0) try { if (u.Dinle.Hazirla(0, 0, 2000000, 0, b, IntPtr.Zero) == 0) u.Dinle.Basla(); } finally { Marshal.FreeCoTaskMem(b); }
                }
            }
            static void Kapat(Uc u)
            {
                try { if (u.Dinle != null) u.Dinle.Dur(); } catch { }
                foreach (object o in new object[] { u.Dinle, u.Olcer, u.Ses, u.Cihaz }) try { if (o != null) Marshal.ReleaseComObject(o); } catch { }
                u.Dinle = null; u.Olcer = null; u.Ses = null; u.Cihaz = null; u.Tepe = 0;
            }
            // 0…1: -60 dB … 0 dB
            public static float DuzeyOrani(float tepe) { return tepe <= 0.001f ? 0 : (float)Math.Round(Math.Min(1, (20 * Math.Log10(tepe) + 60) / 60) * 50) / 50; }

            static Hal Bak(Uc u, string k, Dictionary<string, int> ses, Dictionary<string, int> sessiz)
            {
                var h = new Hal(); int v, d, m; float o, t; var kim = Guid.Empty;
                try
                {
                    if (u.Ses == null) { if (DateTime.UtcNow < u.Deneme) return h; u.Deneme = DateTime.UtcNow.AddSeconds(2); Baglan(u, k); if (u.Ses == null) return h; }
                    if (ses.TryGetValue(k, out v)) u.Ses.Yaz(v / 100f, ref kim);
                    if (sessiz.TryGetValue(k, out v)) u.Ses.SessizYaz(v, ref kim);
                    if (u.Cihaz.Durumu(out d) != 0 || d != 1 || u.Ses.Oku(out o) != 0 || u.Ses.SessizOku(out m) != 0) { Kapat(u); return h; }
                    h.Ses = (int)Math.Round(o * 100); h.Sessiz = m != 0;
                    if (u.Olcer != null && u.Olcer.Tepe(out t) == 0) { u.Tepe = Math.Max(t, u.Tepe * 0.7f); h.Duzey = DuzeyOrani(u.Tepe); }
                }
                catch { Kapat(u); }
                return h;
            }
            static void Dongu()
            {
                var uclar = new Dictionary<string, Uc>();
                while (true)
                {
                    var l = istenen;
                    foreach (var k in uclar.Keys.Except(l).ToList()) { Kapat(uclar[k]); uclar.Remove(k); }
                    if (l.Length == 0) { son = new Dictionary<string, Hal>(); lock (sesIstek) { sesIstek.Clear(); sessizIstek.Clear(); } uyan.WaitOne(); continue; }
                    Dictionary<string, int> ses, sessiz; lock (sesIstek) { ses = new Dictionary<string, int>(sesIstek); sessiz = new Dictionary<string, int>(sessizIstek); }
                    var yeni = new Dictionary<string, Hal>();
                    foreach (var k in l.Distinct()) { Uc u; if (!uclar.TryGetValue(k, out u)) uclar[k] = u = new Uc(); yeni[k] = Bak(u, k, ses, sessiz); }
                    var eski = son; Hal e; bool degisti = yeni.Any(x => !eski.TryGetValue(x.Key, out e) || e.Ses != x.Value.Ses || e.Sessiz != x.Value.Sessiz || e.Duzey != x.Value.Duzey);
                    son = yeni; if (degisti) Surum++;
                    // Uygulananlar silinir; bu arada yeni değer istendiyse o kalır
                    lock (sesIstek)
                    {
                        int v;
                        foreach (var x in ses) if (sesIstek.TryGetValue(x.Key, out v) && v == x.Value) sesIstek.Remove(x.Key);
                        foreach (var x in sessiz) if (sessizIstek.TryGetValue(x.Key, out v) && v == x.Value) sessizIstek.Remove(x.Key);
                    }
                    uyan.WaitOne(80);
                }
            }
        }

        // "Mikrofon (Brio 500)" → "Brio 500"
        public static string Kisa(string ad)
        {
            var m = Regex.Match(ad ?? "", @"\((.*)\)\s*$");
            var s = m.Success ? m.Groups[1].Value : ad ?? "";
            return Regex.Replace(Regex.Replace(s, @"^\d+- ", ""), " Hands-Free.*$", "").Trim();
        }

        static T Arayuz<T>(ICihaz c) where T : class
        {
            var g = typeof(T).GUID; IntPtr p;
            if (c.Ac(ref g, 0x17, IntPtr.Zero, out p) != 0 || p == IntPtr.Zero) return null;
            try { return Marshal.GetObjectForIUnknown(p) as T; } finally { Marshal.Release(p); }
        }
        static string BtSurucu(string id)
        {
            ICihaz c; if (Sayac().Getir(id, out c) != 0) return "";
            var t = Arayuz<ITopoloji>(c); IBaglayici b; string diger;
            if (t == null || t.Baglayici(0, out b) != 0 || b.BagliCihaz(out diger) != 0 || diger == null) return "";
            return Regex.IsMatch(diger, "bth", RegexOptions.IgnoreCase) ? diger : "";
        }
        static void Baglan(string id)
        {
            var surucu = BtSurucu(id); ICihaz c;
            if (surucu == "" || Sayac().Getir(surucu, out c) != 0) return;
            var d = Arayuz<IDenetim>(c); if (d == null) return;
            var p = new Anahtar2 { Kume = new Guid("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"), No = 0, Bayrak = 1 }; int gelen;   // tek seferlik yeniden bağlan
            d.Ozellik(ref p, 24, IntPtr.Zero, 0, out gelen);
        }
    }

    // ================= Sistem tuşları: Stream Deck'in kendi eylemleri (program, dosya, site, kısayol, metin, medya) =================
    // Kontrol paneli sekmesindeki sayfa numaraları (tuş penceresinin sol üstündekiler gibi)
    class SayfaNumaralari : Control
    {
        string[] adlar = { "1" }; int secik;
        public Action<int> Secildi;
        public Action<int, int> Tasindi;   // sürüklenen sayfa, yeni sırası
        int tutulan = -1, hedef = -1, basX, basY;
        public SayfaNumaralari() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); TabStop = false; }
        public void Goster(string[] sayfalar, int acik) { adlar = sayfalar; secik = acik; Invalidate(); }

        public static Font Yazi(float px) { return new Font("Arial", px, FontStyle.Bold, GraphicsUnit.Pixel); }
        // Düğmelerin yerleri ve hepsinin ortak yazı boyu (px): her düğme adı kadar geniş. Sığmazsa önce yan boşluklar daralır, sonra bütün yazılar birlikte küçülür; en son en uzun adlar kısalır
        public static List<Rectangle> Yerler(string[] adlar, int sol, int ust, int boy, int ara, int yer, out float px)
        {
            float tam = Math.Max(7f, boy * 0.5f); var yazi = new List<float>();
            using (var f = Yazi(tam)) foreach (var ad in adlar) yazi.Add(TextRenderer.MeasureText(ad, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width);
            float bos = yer - (adlar.Length - 1) * ara, kullanilan = 1;
            Func<float, float, List<float>> en = (sikisma, oran) => yazi.Select(x => Math.Max(boy * (1 - 0.3f * sikisma), x * oran + boy * (0.67f - 0.42f * sikisma))).ToList();
            var g = en(0, 1);
            for (int i = 1; i <= 10 && g.Sum() > bos; i++) g = en(i / 10f, 1);
            for (float oran = 0.98f; oran >= EnKucukYazi && g.Sum() > bos; oran -= 0.02f) { g = en(1, oran); kullanilan = oran; }
            float sinir = g.Max();
            while (sinir > 8 && g.Sum(x => Math.Min(x, sinir)) > bos) sinir--;
            // Çok sayfa varsa numaralar da dar düğmeye sığsın
            for (int i = 0; i < adlar.Length; i++) if (adlar[i].Length < 3 && yazi[i] > 0) kullanilan = Math.Min(kullanilan, Math.Max(4, Math.Min(g[i], sinir) - 2) / yazi[i]);
            px = tam * kullanilan;
            var l = new List<Rectangle>();
            foreach (var x in g) { int w = (int)Math.Min(x, sinir); l.Add(new Rectangle(sol, ust, w, boy)); sol += w + ara; }
            return l;
        }
        const float EnKucukYazi = 0.7f;
        public static void AdCiz(Graphics g, string ad, Rectangle r, float px)
        {
            using (var o = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = ad.Length < 3 ? StringTrimming.None : StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var f = Yazi(px)) g.DrawString(ad, f, Brushes.White, RectangleF.Inflate(r, -1, 0), o);
        }
        float yaziPx = 12;
        int satirBoy;   // > 0: ayar penceresi; adlar kısalmaz, sığmayan alt satıra geçer
        // Her sekme adı kadar geniş; "arti" (+ düğmesi) sonuncunun ardına konur
        public static List<Rectangle> Sar(string[] adlar, int boy, int ara, int en, int artiEn, out float px, out Point arti)
        {
            px = Math.Max(7f, boy * 0.5f);
            var l = new List<Rectangle>(); int x = 0, y = 0;
            using (var f = Yazi(px)) foreach (var ad in adlar)
            {
                int w = Math.Min(en, Math.Max(boy, TextRenderer.MeasureText(ad, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + boy * 2 / 3));
                if (x > 0 && x + w > en) { x = 0; y += boy + ara; }
                l.Add(new Rectangle(x, y, w, boy)); x += w + ara;
            }
            if (x > 0 && x + artiEn > en) { x = 0; y += boy + ara; }
            arti = new Point(x, y);
            return l;
        }
        // Sekmeleri (sol, ust) köşesine yerleştirir; "+" düğmesinin yerini verir, "alt" en alt satırın altıdır
        public Point Yerlestir(int sol, int ust, int boy, int en, int artiEn, out int alt)
        {
            float px; Point arti; satirBoy = boy;
            Sar(adlar, boy, Math.Max(2, boy / 9), en, artiEn, out px, out arti);
            SetBounds(sol, ust, en, arti.Y + boy); Invalidate(); alt = ust + arti.Y + boy;
            return new Point(sol + arti.X, ust + arti.Y);
        }
        List<Rectangle> Alanlar()
        {
            if (satirBoy == 0) return Yerler(adlar, 0, 0, Height, Math.Max(2, Height / 9), Width, out yaziPx);
            Point arti; return Sar(adlar, satirBoy, Math.Max(2, satirBoy / 9), Width, 0, out yaziPx, out arti);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent == null ? BackColor : Parent.BackColor);
            var l = Alanlar();
            for (int i = 0; i < l.Count; i++)
            {
                using (var f = new SolidBrush(i == secik ? Color.FromArgb(46, 110, 220) : Color.FromArgb(70, 74, 82))) e.Graphics.FillRectangle(f, l[i]);
                AdCiz(e.Graphics, adlar[i], l[i], yaziPx);
            }
            if (hedef < 0 || tutulan < 0 || tutulan >= l.Count) return;
            using (var f = new SolidBrush(Color.FromArgb(110, Parent == null ? BackColor : Parent.BackColor))) e.Graphics.FillRectangle(f, l[tutulan]);   // taşınan soluk
            var kalan = l.Where((x, i) => i != tutulan).ToList();
            var yani = hedef < kalan.Count ? kalan[hedef] : kalan[kalan.Count - 1];
            int cx = hedef < kalan.Count ? Math.Max(0, yani.Left - 3) : yani.Right;
            using (var f = new SolidBrush(Color.FromArgb(255, 170, 40))) e.Graphics.FillRectangle(f, Math.Min(cx, Width - 4), yani.Top, 4, yani.Height);   // bırakılacağı yer
        }
        // Bırakılan noktaya göre yeni sıra; 1. sayfanın önüne geçilmez
        public static int BirakmaYeri(List<Rectangle> l, int tutulan, int x, int y = 0) { return Math.Max(1, l.Where((a, i) => i != tutulan && (a.Bottom <= y || a.Top <= y && a.Left + a.Width / 2 < x)).Count()); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int i = Alanlar().FindIndex(x => x.Contains(e.Location));
            if (i >= 0 && Secildi != null) Secildi(i);
            tutulan = e.Button == MouseButtons.Left && i > 0 && Tasindi != null ? i : -1; hedef = -1; basX = e.X; basY = e.Y;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (tutulan < 0 || hedef < 0 && Math.Abs(e.X - basX) < 6 && Math.Abs(e.Y - basY) < 6) return;
            int h = BirakmaYeri(Alanlar(), tutulan, e.X, Math.Max(0, Math.Min(Height - 1, e.Y))); if (h != hedef) { hedef = h; Invalidate(); }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int n = tutulan, h = hedef; tutulan = hedef = -1; Invalidate();
            if (n > 0 && h > 0 && h != n) Tasindi(n, h);
        }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture && hedef >= 0 && MouseButtons == MouseButtons.None) { tutulan = hedef = -1; Invalidate(); } }
    }

    // v1.2: sayfaya bağlı program — açık mı diye bakar, istenince açar. "" = vMix (1. sayfa), Panel = Technoscope vMix Panel, yoksa exe yolu
    static class SayfaProgram
    {
        public const string Panel = "@vmixpanel";
        const string PanelExe = "Technoscope_vMix_Panel";
        static readonly Regex Surumlu = new Regex(@"_v(\d+(?:\.\d+)+)(?:_yeni)?$", RegexOptions.IgnoreCase);
        // Sürüm numarası olmadan program adı: güncellenen program da tanınsın
        static string Kok(string ad) { return Surumlu.Replace(ad, ""); }
        static string ExeAdi(string p) { return p == Panel ? PanelExe : Kok(Path.GetFileNameWithoutExtension(p)); }
        public static string Ad(string p) { return p == "" ? "vMix" : p == TusAyar.EvProgrami ? "Home Assistant" : p == Panel ? "vMix Panel" : ExeAdi(p).Replace('_', ' '); }

        static volatile string izlenen; static volatile bool acik = true; static int bakiyor; static DateTime sonBakis;
        static string acilan; static DateTime acilisBitis;
        // Görünen sayfanın programına ~1,5 saniyede bir arka planda bakar
        public static void Izle(string p)
        {
            if (acilan != null && DateTime.UtcNow > acilisBitis) { acilan = null; VmixMotor.Surum++; }
            if (p == "" || p == TusAyar.EvProgrami || AnaForm.Demo) { izlenen = null; return; }
            if (p != izlenen) { izlenen = p; acik = true; sonBakis = DateTime.MinValue; }
            if ((DateTime.UtcNow - sonBakis).TotalSeconds < 1.5 || Interlocked.CompareExchange(ref bakiyor, 1, 0) != 0) return;
            sonBakis = DateTime.UtcNow;
            ThreadPool.QueueUserWorkItem(o =>
            {
                try { bool x = Calisiyor(p); if (p == izlenen && x != acik) { acik = x; VmixMotor.Surum++; } }
                catch { }
                finally { Interlocked.Exchange(ref bakiyor, 0); }
            });
        }
        public static bool Calisiyor(string p)
        {
            string ad = ExeAdi(p); bool var_ = false;
            foreach (var x in Process.GetProcesses()) { try { if (string.Equals(Kok(x.ProcessName), ad, StringComparison.OrdinalIgnoreCase)) var_ = true; } catch { } x.Dispose(); }
            return var_;
        }
        public static bool Kapali(string p) { return p != "" && p == izlenen && !acik; }
        public static bool Aciliyor(string p) { return acilan == p && DateTime.UtcNow <= acilisBitis; }

        // Aynı klasördeki en yeni sürüm (sürüm numarasız exe olduğu gibi kalır)
        public static string EnYeni(string yol)
        {
            if (!Surumlu.IsMatch(Path.GetFileNameWithoutExtension(yol))) return File.Exists(yol) ? yol : null;
            var d = Path.GetDirectoryName(yol); if (!Directory.Exists(d)) return null;
            string kok = Kok(Path.GetFileNameWithoutExtension(yol));
            return Directory.GetFiles(d, "*.exe").Where(x => Surumlu.IsMatch(Path.GetFileNameWithoutExtension(x)) && string.Equals(Kok(Path.GetFileNameWithoutExtension(x)), kok, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => new Version(Surumlu.Match(Path.GetFileNameWithoutExtension(x)).Groups[1].Value)).FirstOrDefault();
        }
        static string Bul(string p)
        {
            if (p == "")
            {
                foreach (var k in new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles })
                    foreach (var ad in new[] { "vMix64.exe", "vMix.exe" }) { var y = Path.Combine(Environment.GetFolderPath(k), "vMix", ad); if (File.Exists(y)) return y; }
                return null;
            }
            if (p != Panel) return EnYeni(p);
            // vMix Panel: masaüstündeki exe ya da kısayolun gösterdiği klasör
            var t = Type.GetTypeFromProgID("WScript.Shell"); object kabuk = t == null ? null : Activator.CreateInstance(t);
            foreach (var d in new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) })
            {
                if (string.IsNullOrEmpty(d) || !Directory.Exists(d)) continue;
                foreach (var dosya in Directory.GetFiles(d))
                    try
                    {
                        var hedef = dosya;
                        if (dosya.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && kabuk != null)
                        {
                            var k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, kabuk, new object[] { dosya });
                            hedef = k.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, k, null) as string;
                        }
                        if (string.IsNullOrEmpty(hedef) || !hedef.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !string.Equals(Kok(Path.GetFileNameWithoutExtension(hedef)), PanelExe, StringComparison.OrdinalIgnoreCase)) continue;
                        var y = EnYeni(hedef); if (y != null) return y;
                    }
                    catch { }
            }
            return null;
        }
        // Dönen false: program bulunamadı
        public static bool Ac(string p)
        {
            var yol = Bul(p); if (yol == null) return false;
            Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(yol) });
            return true;
        }
        public static void AcildiSay(string p) { acilan = p; acilisBitis = DateTime.UtcNow.AddSeconds(20); VmixMotor.Surum++; }
        public static string Sec(IWin32Window ust)
        {
            using (var d = new OpenFileDialog { Title = Dil.T("Program seçin", "Choose the application", "Programm wählen"), Filter = Dil.T("Program", "Application", "Programm") + "|*.exe", DereferenceLinks = true })
                return d.ShowDialog(ust) == DialogResult.OK ? d.FileName : null;
        }
    }

    // Öndeki pencereyi yerleştirme (Elgato "Window Mover" karşılığı)
    static class PencereYeri
    {
        // Giris: "" (pencerenin bulunduğu ekran), "DISPLAY2" ya da özel konumda "DISPLAY2;x,y,en,boy" (ekranın sol üstüne göre)
        public static int EkranNo(string giris)
        {
            var m = Regex.Match(giris ?? "", @"DISPLAY(\d+)");
            return m.Success ? int.Parse(m.Groups[1].Value) : 0;
        }
        public static int[] Konum(string giris)
        {
            var p = (giris ?? "").Split(';').Last().Split(','); var l = new int[4];
            if (p.Length != 4) return null;
            for (int i = 0; i < 4; i++) if (!int.TryParse(p[i].Trim(), out l[i])) return null;
            return l[2] > 0 && l[3] > 0 ? l : null;
        }
        public static string Yaz(int ekran, string konum) { var e = ekran > 0 ? "DISPLAY" + ekran : ""; return konum == null ? e : e + ";" + konum; }
        public static Rectangle Alan(string id, Rectangle e, string giris)
        {
            if (id == "wozel") { var k = Konum(giris); return k == null ? Rectangle.Empty : new Rectangle(e.X + k[0], e.Y + k[1], k[2], k[3]); }
            int y2 = e.Width / 2, b2 = e.Height / 2, y3 = e.Width / 3, b3 = e.Height / 3;
            switch (id)
            {
                case "wsol": return new Rectangle(e.X, e.Y, y2, e.Height);
                case "wsag": return new Rectangle(e.X + y2, e.Y, e.Width - y2, e.Height);
                case "wust": return new Rectangle(e.X, e.Y, e.Width, b2);
                case "walt": return new Rectangle(e.X, e.Y + b2, e.Width, e.Height - b2);
                case "wsol13": return new Rectangle(e.X, e.Y, y3, e.Height);
                case "worta13": return new Rectangle(e.X + y3, e.Y, y3, e.Height);
                case "wsag13": return new Rectangle(e.X + 2 * y3, e.Y, e.Width - 2 * y3, e.Height);
                case "wust13": return new Rectangle(e.X, e.Y, e.Width, b3);
                case "wortay13": return new Rectangle(e.X, e.Y + b3, e.Width, b3);
                case "walt13": return new Rectangle(e.X, e.Y + 2 * b3, e.Width, e.Height - 2 * b3);
                default: return e;
            }
        }

        [StructLayout(LayoutKind.Sequential)] struct Kutu { public int Sol, Ust, Sag, Alt; public Rectangle R { get { return Rectangle.FromLTRB(Sol, Ust, Sag, Alt); } } }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Ekran { public int Boy; public Kutu Tum, Is; public int Bayrak; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Ad; }
        delegate bool EkranGezer(IntPtr ekran, IntPtr dc, IntPtr r, IntPtr veri);
        [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr r, EkranGezer f, IntPtr veri);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr ekran, ref Ekran bilgi);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, int bayrak);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder ad, int boy);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int komut);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr sonra, int x, int y, int en, int boy, uint bayrak);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Kutu r);
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int ne, out Kutu r, int boy);

        // Farklı ölçekli ekranlarda gerçek pikselle çalışılır (eski Windows'ta bu çağrı yoktur)
        static IntPtr Gercek() { try { return SetThreadDpiAwarenessContext(new IntPtr(-4)); } catch { return IntPtr.Zero; } }
        static void Geri(IntPtr eski) { try { if (eski != IntPtr.Zero) SetThreadDpiAwarenessContext(eski); } catch { } }
        static IntPtr Hedef()
        {
            var h = GetForegroundWindow(); if (h == IntPtr.Zero) return h;
            var sinif = new StringBuilder(64); GetClassName(h, sinif, 64); var s = sinif.ToString();
            return s == "Progman" || s == "WorkerW" || s == "Shell_TrayWnd" ? IntPtr.Zero : h;   // masaüstü ve görev çubuğu taşınmaz
        }
        // Görünen çerçeve ile gerçek pencere kutusu arasındaki fark (Windows 10/11 görünmez kenarlık)
        static int[] Pay(IntPtr h)
        {
            Kutu tum, gorunen;
            try
            {
                if (GetWindowRect(h, out tum) && DwmGetWindowAttribute(h, 9, out gorunen, Marshal.SizeOf(typeof(Kutu))) == 0)
                    return new[] { gorunen.Sol - tum.Sol, gorunen.Ust - tum.Ust, tum.Sag - gorunen.Sag, tum.Alt - gorunen.Alt };
            }
            catch { }
            return new int[4];
        }
        static Ekran Bul(IntPtr pencere, int no)
        {
            var secilen = new Ekran(); bool var_ = false;
            if (no > 0)
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (m, dc, r, v) =>
                {
                    var b = new Ekran { Boy = Marshal.SizeOf(typeof(Ekran)) };
                    if (GetMonitorInfo(m, ref b) && EkranNo(b.Ad) == no) { secilen = b; var_ = true; }
                    return true;
                }, IntPtr.Zero);
            if (!var_) { secilen = new Ekran { Boy = Marshal.SizeOf(typeof(Ekran)) }; GetMonitorInfo(MonitorFromWindow(pencere, 2), ref secilen); }
            return secilen;
        }
        static void Koy(IntPtr h, Rectangle r)
        {
            var p = Pay(h);
            SetWindowPos(h, IntPtr.Zero, r.X - p[0], r.Y - p[1], r.Width + p[0] + p[2], r.Height + p[1] + p[3], 0x0014);   // NOZORDER | NOACTIVATE
        }
        public static bool Tasi(string id, string giris)
        {
            var eski = Gercek();
            try
            {
                var h = Hedef(); if (h == IntPtr.Zero) return false;
                var e = Bul(h, EkranNo(giris)).Is.R; var alan = Alan(id, e, giris);
                if (e.Width <= 0 || alan.Width <= 0) return false;
                if (IsIconic(h) || IsZoomed(h)) ShowWindow(h, 9);
                if (id == "wtam") { Koy(h, new Rectangle(e.X + e.Width / 8, e.Y + e.Height / 8, e.Width * 3 / 4, e.Height * 3 / 4)); ShowWindow(h, 3); }
                else { Koy(h, alan); Koy(h, alan); }   // farklı ölçekli ekrana geçince ikinci kez oturtulur
                return true;
            }
            catch { return false; }
            finally { Geri(eski); }
        }
        // Öndeki pencerenin şimdiki yeri: "DISPLAY2;x,y,en,boy"
        public static string Simdiki()
        {
            if (Path.DirectorySeparatorChar != '\\') return null;
            var eski = Gercek();
            try
            {
                var h = Hedef(); Kutu k; if (h == IntPtr.Zero || !GetWindowRect(h, out k)) return null;
                var p = Pay(h); var b = Bul(h, 0); var e = b.Is.R;
                var r = Rectangle.FromLTRB(k.Sol + p[0], k.Ust + p[1], k.Sag - p[2], k.Alt - p[3]);
                return Yaz(EkranNo(b.Ad), string.Join(",", r.X - e.X, r.Y - e.Y, r.Width, r.Height));
            }
            catch { return null; }
            finally { Geri(eski); }
        }

        static readonly Dictionary<string, Bitmap> simgeler = new Dictionary<string, Bitmap>();
        // Ekran çerçevesi içinde pencerenin gideceği yer boyalı
        public static Bitmap Simge(string id)
        {
            Bitmap b; if (simgeler.TryGetValue(id, out b)) return b;
            b = new Bitmap(144, 144);
            using (var g = Graphics.FromImage(b))
            {
                // tuşun yüzü ekranın kendisi: resim tuşu kenardan kenara doldurur
                var ekran = new Rectangle(0, 0, 144, 144);
                var alan = id == "wozel" ? new Rectangle(30, 36, 84, 72) : Alan(id, ekran, "");
                if (id == "wtam") alan = ekran;
                using (var f = new SolidBrush(Color.FromArgb(58, 64, 76))) g.FillRectangle(f, ekran);
                using (var f = new SolidBrush(Color.FromArgb(46, 140, 255))) g.FillRectangle(f, alan);
                if (id == "wozel") using (var p = new Pen(Color.White, 5)) g.DrawRectangle(p, alan);
            }
            return simgeler[id] = b;
        }
    }

    // Bilgisayarda kurulu bütün uygulamalar (mağazadakiler dahil): Windows'un "Uygulamalar" klasörü
    static class Uygulamalar
    {
        public const string Onek = "shell:AppsFolder\\";
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")] static extern IntPtr SolukYaz(IntPtr kutu, int ileti, IntPtr odakta, string yazi);
        // Boş kutunun içinde soluk ipucu (yazmaya başlayınca kaybolur)
        public static void Ipucu(TextBox kutu, string yazi) { if (Path.DirectorySeparatorChar == '\\' && kutu.IsHandleCreated) SolukYaz(kutu.Handle, 0x1501 /* EM_SETCUEBANNER */, (IntPtr)1, yazi); }
        public class Uyg { public string Ad, Kimlik; }
        static volatile List<Uyg> liste; static int aliyor;
        public static List<Uyg> Liste { get { return liste; } }
        public static bool Mi(string yol) { return yol != null && yol.StartsWith(Onek, StringComparison.OrdinalIgnoreCase); }
        public static string Ad(string yol)
        {
            var l = liste; if (l == null || !Mi(yol)) return "";
            var u = l.FirstOrDefault(x => string.Equals(x.Kimlik, yol.Substring(Onek.Length), StringComparison.OrdinalIgnoreCase));
            return u == null ? "" : u.Ad;
        }
        // Yazılana uyanlar: adı yazılanla başlayanlar önce
        public static List<Uyg> Ara(List<Uyg> l, string yazi)
        {
            var c = System.Globalization.CultureInfo.CurrentCulture.CompareInfo; var secenek = System.Globalization.CompareOptions.IgnoreCase;
            yazi = (yazi ?? "").Trim();
            if (l == null || yazi == "" || yazi.IndexOfAny(new[] { '\\', ':', '/' }) >= 0) return new List<Uyg>();   // yol yazılıyorsa öneri yok
            return l.Where(x => c.IndexOf(x.Ad, yazi, secenek) >= 0).OrderBy(x => c.IsPrefix(x.Ad, yazi, secenek) ? 0 : 1).ThenBy(x => x.Ad, StringComparer.CurrentCultureIgnoreCase).Take(60).ToList();
        }
        public static List<Uyg> Oku()
        {
            var l = new List<Uyg>();
            Func<object, string, System.Reflection.BindingFlags, object[], object> cagir = (o, ad, tur, p) => o.GetType().InvokeMember(ad, tur, null, o, p);
            var kabuk = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            var klasor = cagir(kabuk, "NameSpace", System.Reflection.BindingFlags.InvokeMethod, new object[] { "shell:AppsFolder" });
            var ogeler = cagir(klasor, "Items", System.Reflection.BindingFlags.InvokeMethod, null);
            int n = Convert.ToInt32(cagir(ogeler, "Count", System.Reflection.BindingFlags.GetProperty, null));
            for (int i = 0; i < n; i++)
            {
                var o = cagir(ogeler, "Item", System.Reflection.BindingFlags.InvokeMethod, new object[] { i }); if (o == null) continue;
                var ad = cagir(o, "Name", System.Reflection.BindingFlags.GetProperty, null) as string; var kimlik = cagir(o, "Path", System.Reflection.BindingFlags.GetProperty, null) as string;
                if (!string.IsNullOrEmpty(ad) && !string.IsNullOrEmpty(kimlik)) l.Add(new Uyg { Ad = ad, Kimlik = kimlik });
            }
            return l;
        }
        public static void Yukle(Action bitti)
        {
            if (Path.DirectorySeparatorChar != '\\' || Interlocked.CompareExchange(ref aliyor, 1, 0) != 0) return;
            var is_ = new Thread(() =>
            {
                try { liste = Oku(); } catch { }
                finally { Interlocked.Exchange(ref aliyor, 0); }
                try { if (bitti != null) bitti(); } catch { }
            }) { IsBackground = true };
            is_.SetApartmentState(ApartmentState.STA); is_.Start();
        }

        [StructLayout(LayoutKind.Sequential)] struct Boyut { public int En, Boy; }
        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IResimVeren { [PreserveSig] int GetImage(Boyut boyut, int bayrak, out IntPtr resim); }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string yol, IntPtr baglam, ref Guid kimlik, [MarshalAs(UnmanagedType.Interface)] out IResimVeren oge);
        [StructLayout(LayoutKind.Sequential)] struct BmpBilgi { public int Boyu, En, Boy; public short Duzlem, Bit; public int Sikistirma, ResimBoyu, X, Y, Renk, Onemli; }
        [StructLayout(LayoutKind.Sequential)] struct Bmp { public int Tur, En, Boy, SatirByte; public short Duzlem, Bit; public IntPtr Veri; }
        [DllImport("gdi32.dll")] static extern int GetObject(IntPtr n, int boy, out Bmp bmp);
        [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr bmp, int ilk, int satir, byte[] veri, ref BmpBilgi bilgi, int kullanim);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr n);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        // Uygulamanın simgesi (saydamlığıyla)
        public static Bitmap Simge(string yol)
        {
            IntPtr h = IntPtr.Zero, dc = IntPtr.Zero;
            try
            {
                var kimlik = typeof(IResimVeren).GUID; IResimVeren oge;
                SHCreateItemFromParsingName(yol, IntPtr.Zero, ref kimlik, out oge);
                if (oge.GetImage(new Boyut { En = 256, Boy = 256 }, 4 /* yalnız simge */, out h) != 0 || h == IntPtr.Zero) return null;
                Bmp bmp; if (GetObject(h, Marshal.SizeOf(typeof(Bmp)), out bmp) == 0) return null;
                int en = bmp.En, boy = Math.Abs(bmp.Boy);
                var bilgi = new BmpBilgi { Boyu = 40, En = en, Boy = -boy, Duzlem = 1, Bit = 32 };
                var veri = new byte[en * boy * 4];
                dc = GetDC(IntPtr.Zero);
                if (GetDIBits(dc, h, 0, boy, veri, ref bilgi, 0) != boy) return null;
                bool saydam = false; for (int i = 3; i < veri.Length; i += 4) if (veri[i] != 0) { saydam = true; break; }
                if (!saydam) for (int i = 3; i < veri.Length; i += 4) veri[i] = 255;
                var b = new Bitmap(en, boy, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                var k = b.LockBits(new Rectangle(0, 0, en, boy), System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                try { Marshal.Copy(veri, 0, k.Scan0, veri.Length); } finally { b.UnlockBits(k); }
                return b;
            }
            catch { return null; }
            finally { if (h != IntPtr.Zero) DeleteObject(h); if (dc != IntPtr.Zero) ReleaseDC(IntPtr.Zero, dc); }
        }
    }

    // v2.0: masaüstünden tuşun üstüne bırakılan program, dosya, klasör ya da kısayol tuş olur
    static class Birakma
    {
        public static string Klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope", "kisayollar");
        public static string Ad(string yol)
        {
            var ad = Directory.Exists(yol) ? Path.GetFileName(yol.TrimEnd('\\', '/')) : Path.GetFileNameWithoutExtension(yol);
            ad = Regex.Replace(ad ?? "", @"\s*-\s*(Kısayol|Shortcut|Verknüpfung)(\s*\(\d+\))?$", "");
            if (ad == "") ad = yol;
            return ad.Length > 30 ? ad.Substring(0, 30) : ad;
        }
        static void Coz(string kisayol, out string hedef, out string deger)
        {
            hedef = deger = "";
            try
            {
                var kabuk = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                var k = kabuk.GetType().InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, kabuk, new object[] { kisayol });
                hedef = k.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, k, null) as string ?? "";
                deger = k.GetType().InvokeMember("Arguments", System.Reflection.BindingFlags.GetProperty, null, k, null) as string ?? "";
            }
            catch { }
        }
        // Kısayol masaüstünden silinse de tuş çalışsın diye kopyası saklanır
        static string Sakla(string yol)
        {
            Directory.CreateDirectory(Klasor);
            var veri = File.ReadAllBytes(yol);
            for (int i = 1; ; i++)
            {
                var yeni = Path.Combine(Klasor, Path.GetFileNameWithoutExtension(yol) + (i == 1 ? "" : " (" + i + ")") + Path.GetExtension(yol));
                if (!File.Exists(yeni)) { File.WriteAllBytes(yeni, veri); return yeni; }
                if (File.ReadAllBytes(yeni).SequenceEqual(veri)) return yeni;
            }
        }
        static bool Exe(string yol) { return yol.EndsWith(".exe", StringComparison.OrdinalIgnoreCase); }
        public static VmixTus Tus(string yol)
        {
            var t = new VmixTus { Tur = "sistem", Resim = 0, Yazi = Ad(yol), Giris = yol };
            bool program = Exe(yol);
            if (yol.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            {
                string hedef, deger; Coz(yol, out hedef, out deger);
                program = Exe(hedef);
                // Ek parametresiz kısayolda doğrudan hedef kullanılır; öbürlerinde (mağaza uygulaması, parametreli) kısayolun kopyası
                if (deger == "" && hedef != "" && (File.Exists(hedef) || Directory.Exists(hedef))) t.Giris = hedef;
                else t.Giris = Sakla(yol);
            }
            else if (yol.EndsWith(".url", StringComparison.OrdinalIgnoreCase)) t.Giris = Sakla(yol);
            t.Gecis = program ? "sprogram" : "sdosya";
            return t;
        }
        // Tuşa denk gelmeyen yere bırakılan, sayfadaki ilk boş yere gider
        public static string IlkBos(TusAyar a)
        {
            var ortulu = a.Kaplananlar();
            for (int r = 0; r < a.Satir; r++) for (int c = 0; c < a.Sutun; c++) { var t = a.Al(TusAyar.Yer(r, c)); if ((t == null || t.Tur == "") && !ortulu.ContainsKey(TusAyar.Yer(r, c))) return TusAyar.Yer(r, c); }
            return "";
        }
        // Denetimi bırakmaya açar; "birak" dosyanın yolunu ve bırakıldığı noktayı alır
        public static void Ac(Control c, Action<string, Point> birak)
        {
            c.AllowDrop = true;
            DragEventHandler uyar = (o, e) => e.Effect = !e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.None
                : (e.AllowedEffect & DragDropEffects.Link) != 0 ? DragDropEffects.Link : DragDropEffects.Copy;   // "taşı" değil: dosya yerinde kalır
            c.DragEnter += uyar; c.DragOver += uyar;
            c.DragDrop += (o, e) =>
            {
                var l = e.Data.GetData(DataFormats.FileDrop) as string[]; if (l == null || l.Length == 0) return;
                var nokta = c.PointToClient(new Point(e.X, e.Y)); var yol = l[0];
                c.BeginInvoke((Action)(() => birak(yol, nokta)));   // sürükleyen pencere beklemesin
            };
        }
    }

    // v3.0: sıcaklıklar. Bunlar için Windows'ta yönetici izni ve sürücü gerekir; Deck yönetici olarak çalışmasın diye
    // Program Files'a küçük bir okuyucu (sensor/Sensor.cs) kurulur. Deck istedikçe çalışır, değerleri adlandırılmış borudan verir.
    static class SensorServis
    {
        const string Boru = "TechnoscopeDeckSensor", Gorev = "Technoscope Deck Sensor", Exe = "TechnoscopeSensor.exe", Kayit = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\";
        const string PawnOzet = "1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032";   // PawnIO 2.2.0 kurulum dosyası
        static string Klasor { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Technoscope", "Deck Sensor"); } }
        public static bool Olur { get { return Path.DirectorySeparatorChar == '\\' && Environment.Is64BitOperatingSystem; } }
        public static bool Kurulu { get { return Olur && File.Exists(Path.Combine(Klasor, Exe)); } }
        public static volatile bool Kuruluyor;
        public static volatile string Son = "";          // okuyucudan gelen son metin
        public static Action Geldi;                      // ilk değerler gelince (başka iş parçacığından çağrılır)
        static readonly object kilit = new object();
        static DateTime istek, okundu, baslatildi; static bool calisiyor;
        public static bool Sessiz { get { return Kurulu && Son == "" && calisiyor && (DateTime.UtcNow - ilk).TotalSeconds > 20; } }
        static DateTime ilk;

        // Değer gerektikçe çağrılır; on saniye çağrılmazsa okuma durur, okuyucu da kendini kapatır
        public static void Iste()
        {
            if (!Olur || Guncelleme.TestModu()) return;
            lock (kilit)
            {
                istek = DateTime.UtcNow; if (calisiyor) return;
                calisiyor = true; ilk = istek; new Thread(Dongu) { IsBackground = true }.Start();
            }
        }
        static void Dongu()
        {
            while (true)
            {
                lock (kilit) if ((DateTime.UtcNow - istek).TotalSeconds > 10) { calisiyor = false; Son = ""; return; }
                var m = Kurulu ? Oku() : null;
                if (!string.IsNullOrEmpty(m)) { bool yeni = Son == ""; Son = m; okundu = DateTime.UtcNow; if (yeni && Geldi != null) try { Geldi(); } catch { } }
                else
                {
                    if ((DateTime.UtcNow - okundu).TotalSeconds > 10) Son = "";
                    if (m == null && Kurulu && !Kuruluyor && (DateTime.UtcNow - baslatildi).TotalSeconds > 15) { baslatildi = DateTime.UtcNow; try { Calistir("schtasks.exe", "/run /tn \"" + Gorev + "\""); } catch { } }
                }
                Thread.Sleep(1000);
            }
        }
        static string Oku()
        {
            try
            {
                using (var b = new System.IO.Pipes.NamedPipeClientStream(".", Boru, System.IO.Pipes.PipeDirection.In))
                {
                    b.Connect(300);
                    using (var o = new StreamReader(b, Encoding.UTF8)) return o.ReadToEnd();
                }
            }
            catch { return null; }
        }
        static int Calistir(string dosya, string arg, bool sistemden = true, int sure = 30000)
        {
            using (var p = Process.Start(new ProcessStartInfo(sistemden ? Path.Combine(Environment.SystemDirectory, dosya) : dosya, arg) { CreateNoWindow = true, UseShellExecute = false }))
                return p.WaitForExit(sure) ? p.ExitCode : -1;
        }

        // Windows'tan bir kez izin isteyip kurar; sonuç: "" = oldu, "iptal" = izin verilmedi, yoksa hata
        public static void KurIste(Action<string> bitti)
        {
            Kuruluyor = true;
            new Thread(() =>
            {
                string sonuc;
                try
                {
                    using (var p = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--sensor-kur") { Verb = "runas", UseShellExecute = true }))
                    {
                        p.WaitForExit(); sonuc = p.ExitCode == 0 ? "" : "?";
                        if (sonuc != "") try { sonuc = File.ReadAllText(Path.Combine(Klasor, "kurulum.txt")); } catch { }
                    }
                }
                catch (System.ComponentModel.Win32Exception ex) { sonuc = ex.NativeErrorCode == 1223 ? "iptal" : ex.Message; }
                catch (Exception ex) { sonuc = ex.Message; }
                baslatildi = DateTime.MinValue; ilk = DateTime.UtcNow; Kuruluyor = false; bitti(sonuc);
            }) { IsBackground = true }.Start();
        }

        // Yönetici olarak çalışan bölüm (--sensor-kur)
        public static int Kur()
        {
            try
            {
                Directory.CreateDirectory(Klasor);
                Calistir("schtasks.exe", "/end /tn \"" + Gorev + "\"");
                using (var k = typeof(SensorServis).Assembly.GetManifestResourceStream("sensor.zip"))
                {
                    if (k == null) throw new Exception("sensor.zip yok");
                    using (var z = new System.IO.Compression.ZipArchive(k))
                        foreach (var g in z.Entries)
                        {
                            var hedef = Path.Combine(Klasor, Path.GetFileName(g.FullName));
                            for (int i = 0; ; i++)   // durdurulan okuyucu dosyaları bırakana kadar
                                try { using (var a = g.Open()) using (var y = File.Create(hedef)) a.CopyTo(y); break; }
                                catch (IOException) { if (i == 20) throw; Thread.Sleep(500); }
                        }
                }
                PawnKur(Path.Combine(Klasor, "PawnIO_setup.exe"));
                var xml = Path.Combine(Klasor, "gorev.xml"); File.WriteAllText(xml, GorevXml(Path.Combine(Klasor, Exe)), Encoding.Unicode);
                int c = Calistir("schtasks.exe", "/create /f /tn \"" + Gorev + "\" /xml \"" + xml + "\""); File.Delete(xml);
                if (c != 0) throw new Exception("schtasks " + c);
                using (var lm = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64))
                using (var u = lm.CreateSubKey(Kayit + Boru))
                {
                    u.SetValue("DisplayName", Gorev); u.SetValue("DisplayVersion", "1.0"); u.SetValue("Publisher", "Technoscope"); u.SetValue("InstallLocation", Klasor);
                    u.SetValue("DisplayIcon", Path.Combine(Klasor, Exe)); u.SetValue("UninstallString", "\"" + Path.Combine(Klasor, Exe) + "\" --kaldir"); u.SetValue("NoModify", 1); u.SetValue("NoRepair", 1);
                }
                File.WriteAllText(Path.Combine(Klasor, "kurulum.txt"), "tamam"); return 0;
            }
            catch (Exception ex) { try { File.WriteAllText(Path.Combine(Klasor, "kurulum.txt"), ex.Message); } catch { } return 1; }
        }
        static bool PawnVar()
        {
            foreach (var g in new[] { Microsoft.Win32.RegistryView.Registry64, Microsoft.Win32.RegistryView.Registry32 })
                using (var lm = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, g)) using (var k = lm.OpenSubKey(Kayit + "PawnIO"))
                { Version v; if (k != null && Version.TryParse(Convert.ToString(k.GetValue("DisplayVersion")), out v) && v >= new Version(2, 0)) return true; }
            return false;
        }
        static void PawnKur(string dosya)
        {
            if (PawnVar()) return;
            using (var d = File.OpenRead(dosya)) using (var h = System.Security.Cryptography.SHA256.Create())
                if (BitConverter.ToString(h.ComputeHash(d)).Replace("-", "") != PawnOzet) throw new Exception("PawnIO: SHA256");
            int c = Calistir(dosya, "-install -silent", false, 180000);
            if (c != 0 && c != 3010) throw new Exception("PawnIO " + c);
        }
        // Tetikleyicisi yok, yalnız istenince çalışır; SYSTEM hesabıyla. Kullanıcılar başlatabilir ama değiştiremez.
        public static string GorevXml(string exe)
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><RegistrationInfo><Author>Technoscope</Author><Description>Technoscope Deck: CPU, GPU, disk, fan</Description>" +
                "<SecurityDescriptor>D:P(A;;FA;;;BA)(A;;FA;;;SY)(A;;GRGX;;;BU)</SecurityDescriptor></RegistrationInfo><Triggers /><Principals><Principal id=\"Author\"><UserId>S-1-5-18</UserId><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
                "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><AllowHardTerminate>true</AllowHardTerminate><StartWhenAvailable>false</StartWhenAvailable>" +
                "<AllowStartOnDemand>true</AllowStartOnDemand><Enabled>true</Enabled><Hidden>false</Hidden><ExecutionTimeLimit>PT0S</ExecutionTimeLimit></Settings><Actions Context=\"Author\"><Exec><Command>" + System.Security.SecurityElement.Escape(exe) + "</Command></Exec></Actions></Task>";
        }

        // Okuyucunun satırları: kimlik, donanım türü, donanım, değer türü, ad, değer. Başa adı belli olanlar (CPU, ekran kartı, anakart, diskler), sona bütün diğerleri gelir.
        class Satir { public string Id, Tip, Donanim, Tur, Ad; public double V; }
        public static void Coz(string metin, List<Sensorler.Deger> bas, List<Sensorler.Deger> diger)
        {
            var l = new List<Satir>();
            foreach (var x in (metin ?? "").Split('\n'))
            {
                var p = x.Split('\t'); double v;
                if (p.Length == 6 && double.TryParse(p[5], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) l.Add(new Satir { Id = p[0], Tip = p[1], Donanim = p[2], Tur = p[3], Ad = p[4], V = v });
            }
            l.RemoveAll(x => x.Tip == "Storage" && (x.Tur != "Temperature" || Regex.IsMatch(x.Ad, "Warning|Critical|Limit|Threshold", RegexOptions.IgnoreCase)) || x.Ad.StartsWith("D3D") || x.Tur == "Temperature" && (x.V <= 0 || x.V > 150));
            var kullanilan = new HashSet<Satir>();
            // Verilen adlardan ilk uyan; hiçbiri yoksa ve "yoksaIlk" ise o türün ilki
            Func<string, string, bool, string[], Satir> bul = (tip, tur, yoksaIlk, adlar) =>
            {
                var a = l.Where(x => Regex.IsMatch(x.Tip, "^(" + tip + ")$") && x.Tur == tur).ToList();
                foreach (var ad in adlar) { var b = a.FirstOrDefault(x => Regex.IsMatch(x.Ad, ad, RegexOptions.IgnoreCase)); if (b != null) return b; }
                return yoksaIlk ? a.FirstOrDefault() : null;
            };
            Action<string, string, Satir> ekle = (id, ad, x) =>
            {
                if (x != null) kullanilan.Add(x);
                bas.Add(new Sensorler.Deger { Id = id, Ad = ad, Kart = x == null ? "" : x.Donanim, Yazi = x == null ? "—" : Yazi(x), Birim = x == null ? "" : Birimi(x.Tur) });
            };
            string sic = Dil.T(" sıcaklığı", " temperature", "-Temperatur"), kart = Dil.T("Ekran kartı", "GPU", "GPU"), mb = "Motherboard|SuperIO|EmbeddedController";
            ekle("S:cpu:t", "CPU" + sic, bul("Cpu", "Temperature", true, new[] { "Tctl/Tdie", "Tdie", "Package", "Average", "Max" }));
            // Birden çok ekran kartı varsa takılı olan (NVIDIA, AMD), sonra işlemcinin içindeki
            var g = new[] { "GpuNvidia", "GpuAmd", "GpuIntel" }.FirstOrDefault(t => l.Any(x => x.Tip == t && x.Tur == "Temperature")) ?? "Gpu.*";
            ekle("S:gpu:t", kart + sic, bul(g, "Temperature", true, new[] { "^GPU Core$" }));
            ekle("S:gpu:l", kart + Dil.T(" yükü", " load", "-Last"), bul(g, "Load", true, new[] { "^GPU Core$" }));
            // Bazı anakartlar (ör. NCT6701D) adsız verir: "Temperature #1". Adlı değer yoksa o alınır.
            ekle("S:mb:t", Dil.T("Anakart", "Motherboard", "Mainboard") + sic, bul(mb, "Temperature", false, new[] { "motherboard|mainboard", "^system", "system", "pch|chipset", "^Temperature #1$" }));
            foreach (var d in l.Where(x => x.Tip == "Storage").GroupBy(x => Regex.Replace(x.Id, "/[^/]+/[^/]+$", "")))
            {
                var x = d.FirstOrDefault(y => Regex.IsMatch(y.Ad, "^(Composite )?Temperature$", RegexOptions.IgnoreCase)) ?? d.First();
                ekle("S:" + x.Id, (Regex.IsMatch(x.Id, "nvme|ssd", RegexOptions.IgnoreCase) ? "SSD" : x.Id.IndexOf("hdd", StringComparison.OrdinalIgnoreCase) >= 0 ? "HDD" : "Disk") + sic, x);
            }
            var sira = new[] { "Temperature", "Load", "Power", "Clock", "Voltage", "Current", "SmallData" };
            // v3.2: yongaların geri kalan ham değerleri seçim listesinde görünmez (Eski); önceden seçilmiş olanlar çalışmayı sürdürür
            foreach (var x in l.Where(x => !kullanilan.Contains(x) && Array.IndexOf(sira, x.Tur) >= 0).OrderBy(x => Array.IndexOf(sira, x.Tur)))
                diger.Add(new Sensorler.Deger { Eski = true, Id = "S:" + x.Id, Ad = x.Ad, Kart = x.Donanim, Yazi = Yazi(x), Birim = Birimi(x.Tur) });
        }
        static string Yazi(Satir x) { return x.V.ToString(x.Tur == "Voltage" ? "0.00" : x.Tur == "Current" ? "0.0" : "0", System.Globalization.CultureInfo.InvariantCulture); }
        static string Birimi(string tur) { return tur == "Temperature" ? "°C" : tur == "Fan" ? "RPM" : tur == "Load" || tur == "Control" ? "%" : tur == "Power" ? "W" : tur == "Clock" ? "MHz" : tur == "Voltage" ? "V" : tur == "Current" ? "A" : tur == "SmallData" ? "MB" : ""; }
    }

    // Bilgisayarın değerleri: Windows'tan okunanlar ve SensorServis'in verdikleri. Eskiden AIDA64'ten seçilmiş değerler de çalışmayı sürdürür.
    static class Sensorler
    {
        public class Deger { public bool Eski; public string Id = "", Ad = "", Yazi = "", Birim = "", Kart = "";   // Kart: seçim listesinde yazan ağ kartı
            public string Uzun { get { return Kart == "" ? Ad : Ad + " (" + Kart + ")"; } } public string Kutuda { get { return Id == "D:saatk" ? Ad.Substring(0, Ad.IndexOf(' ')) : Ad; } } public string Tam { get { return Birim == "" || Yazi == "—" ? Yazi : Yazi + (Birim == "°C" || Birim == "%" ? "" : " ") + Birim; } } }
        static List<Deger> son = new List<Deger>(); static DateTime zaman;

        public static List<Deger> Coz(string metin)
        {
            return Regex.Matches(metin ?? "", @"<(\w+)><id>(.*?)</id><label>(.*?)</label><value>(.*?)</value></\1>", RegexOptions.Singleline).Cast<Match>()
                .Select(m => new Deger { Eski = true, Id = m.Groups[2].Value, Ad = m.Groups[3].Value.Trim(), Yazi = m.Groups[4].Value.Trim(), Birim = Birimi(m.Groups[1].Value, m.Groups[2].Value) }).ToList();
        }
        static string Birimi(string tur, string id)
        {
            if (tur == "temp") return "°C";
            if (tur == "fan") return "RPM";
            if (tur == "duty") return "%";
            if (tur == "volt") return "V";
            if (tur == "curr") return "A";
            if (tur == "pwr") return "W";
            if (id.EndsWith("UTI")) return "%";
            if (id.EndsWith("CLK")) return "MHz";
            if (id == "SUSEDMEM" || id == "SFREEMEM" || id == "SUSEDVMEM" || id == "SFREEVMEM") return "MB";
            if (Regex.IsMatch(id, @"^SNIC\d+(DL|UL)RATE$")) return "KB/s";
            if (Regex.IsMatch(id, @"^SNIC\d+TOT(DL|UL)$")) return "MB";
            return "";
        }

        [StructLayout(LayoutKind.Sequential)] class Bellek { public int Boy = 64; public int Yuk; public ulong Toplam, Bos, SayfaT, SayfaB, SanalT, SanalB, Ek; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] Bellek b);
        [DllImport("kernel32.dll")] static extern ulong GetTickCount64();

        static string AidaOku()
        {
            try
            {
                using (var m = System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting("AIDA64_SensorValues", System.IO.MemoryMappedFiles.MemoryMappedFileRights.Read))
                using (var a = m.CreateViewStream(0, 0, System.IO.MemoryMappedFiles.MemoryMappedFileAccess.Read))
                {
                    var veri = new byte[a.Length]; int n = a.Read(veri, 0, veri.Length), son0 = Array.IndexOf(veri, (byte)0, 0, n);
                    return Encoding.Default.GetString(veri, 0, son0 < 0 ? n : son0);
                }
            }
            catch { return null; }
        }
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long bos, out long cekirdek, out long kullanici);
        static long cpuBos, cpuTop;
        static string CpuYuku()
        {
            long b, c, k; if (!GetSystemTimes(out b, out c, out k)) return null;
            long top = c + k, db = b - cpuBos, dt = top - cpuTop; bool ilk = cpuTop == 0; cpuBos = b; cpuTop = top;
            return ilk || dt <= 0 ? null : Math.Max(0, Math.Min(100, Math.Round(100.0 * (dt - db) / dt))).ToString();
        }
        // Diskler 30 saniyede bir okunur; uyuyan disk her saniye uyandırılmasın
        static DateTime diskZaman; static List<Deger> diskler = new List<Deger>();
        static List<Deger> Diskler()
        {
            if ((DateTime.UtcNow - diskZaman).TotalSeconds < 30) return diskler;
            diskZaman = DateTime.UtcNow; var l = new List<Deger>();
            try
            {
                foreach (var d in DriveInfo.GetDrives())
                    try
                    {
                        if (d.DriveType != DriveType.Fixed || !d.IsReady || d.TotalSize <= 0) continue;
                        string ad = d.Name.TrimEnd('\\'), et = d.VolumeLabel;
                        l.Add(new Deger { Id = "D:disk:" + d.Name[0] + ":dolu", Ad = ad + Dil.T(" doluluk", " used", " belegt"), Kart = et, Yazi = Math.Round(100.0 * (d.TotalSize - d.TotalFreeSpace) / d.TotalSize).ToString(), Birim = "%" });
                        l.Add(new Deger { Id = "D:disk:" + d.Name[0] + ":bos", Ad = ad + Dil.T(" boş", " free", " frei"), Kart = et, Yazi = (d.TotalFreeSpace >> 30).ToString(), Birim = "GB" });
                    }
                    catch { }
            }
            catch { }
            return diskler = l;
        }
        static string bios, anakart;
        static void Kimlik()
        {
            if (bios != null) return; bios = anakart = "—";
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS"))
                {
                    if (k == null) return;
                    Func<string, string> al = x => Convert.ToString(k.GetValue(x)).Trim();
                    if (al("BIOSVersion") != "") bios = al("BIOSVersion");
                    if (al("BaseBoardProduct") != "") anakart = al("BaseBoardProduct");
                }
            }
            catch { }
        }
        // Dış IP yalnız bir tuşta seçiliyken, on dakikada bir api.ipify.org'a sorulur
        static string wan = "—"; static DateTime wanZaman; static bool wanSoruluyor;
        static void WanSor()
        {
            if (wanSoruluyor || DateTime.UtcNow < wanZaman || Guncelleme.TestModu()) return;
            wanSoruluyor = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                int bekle = 1;
                try
                {
                    var q = (HttpWebRequest)WebRequest.Create("https://api.ipify.org"); q.Timeout = q.ReadWriteTimeout = 8000; q.UserAgent = "Deck";
                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                    using (var c = q.GetResponse()) using (var o = new StreamReader(c.GetResponseStream())) { IPAddress a; var m = o.ReadToEnd().Trim(); if (IPAddress.TryParse(m, out a)) { wan = a.ToString(); bekle = 10; } }
                }
                catch { wan = "—"; }
                wanZaman = DateTime.UtcNow.AddMinutes(bekle); wanSoruluyor = false;
            });
        }
        // Deck'in Windows'tan kendi okuyabildikleri
        static IEnumerable<Deger> Kendi()
        {
            var t = DateTime.Now;
            yield return new Deger { Id = "D:tarih", Ad = Dil.T("Tarih", "Date", "Datum"), Yazi = t.ToString("dd.MM.yyyy") };
            yield return new Deger { Id = "D:saat", Ad = Dil.T("Saat", "Time", "Uhrzeit"), Yazi = t.ToString("HH:mm:ss") };
            yield return new Deger { Id = "D:saatk", Ad = Dil.T("Saat (saniyesiz)", "Time (no seconds)", "Uhrzeit (ohne Sekunden)"), Yazi = t.ToString("HH:mm") };
            string acik = null, dolu = null, bos = null, ip = null, yuk = null, ram = null; Kimlik();
            try
            {
                if (Path.DirectorySeparatorChar == '\\')
                {
                    var u = TimeSpan.FromMilliseconds(GetTickCount64()); acik = (int)u.TotalHours + u.ToString(@"\:mm\:ss");
                    var b = new Bellek(); if (GlobalMemoryStatusEx(b)) { dolu = ((b.Toplam - b.Bos) >> 20).ToString(); bos = (b.Bos >> 20).ToString(); ram = b.Yuk.ToString(); }
                    yuk = CpuYuku();
                }
                ip = YerelIp();
            }
            catch { }
            yield return new Deger { Id = "D:acik", Ad = Dil.T("Açık kalma", "Up time", "Laufzeit"), Yazi = acik ?? "—" };
            yield return new Deger { Id = "D:cpu", Ad = Dil.T("CPU yükü", "CPU load", "CPU-Last"), Yazi = yuk ?? "—", Birim = "%" };
            yield return new Deger { Id = "D:ram", Ad = Dil.T("RAM doluluk", "RAM load", "RAM-Last"), Yazi = ram ?? "—", Birim = "%" };
            yield return new Deger { Id = "D:dolu", Ad = Dil.T("Kullanılan RAM", "Used memory", "Belegter RAM"), Yazi = dolu ?? "—", Birim = "MB" };
            yield return new Deger { Id = "D:bos", Ad = Dil.T("Boş RAM", "Free memory", "Freier RAM"), Yazi = bos ?? "—", Birim = "MB" };
            yield return new Deger { Id = "D:ip", Ad = "LAN IP", Yazi = ip ?? "—" };
            yield return new Deger { Id = "D:wan", Ad = "WAN IP", Yazi = wan };
            foreach (var d in Diskler()) yield return d;
            yield return new Deger { Id = "D:anakart", Ad = Dil.T("Anakart", "Motherboard", "Mainboard"), Yazi = anakart };
            yield return new Deger { Id = "D:bios", Ad = "BIOS", Yazi = bios };
        }
        // v2.4: ağ hızları kartın adıyla; "İnternet" olanlar ağ geçidi olan kartı kendiliğinden izler (NIC numarası gerekmez)
        public class Kart { public string Id = "", Ad = "", Ip = "", Baglanti = ""; public bool Internet, Kapali; public long Inen, Giden; }   // Baglanti: Windows'ta kullanıcının gördüğü ve verebildiği ad
        static readonly Dictionary<string, KeyValuePair<DateTime, long>> onceki = new Dictionary<string, KeyValuePair<DateTime, long>>();
        public static string KartAdi(string aciklama) { return Regex.Replace(aciklama ?? "", @"\((R|TM)\)|\b(Ethernet Controller|Family Controller|Network Adapter|Adapter)\b", "", RegexOptions.IgnoreCase).Replace("  ", " ").Trim(); }
        static string Gorunen(Kart k) { return k.Baglanti != "" ? k.Baglanti : KartAdi(k.Ad); }
        static string Hiz(string anahtar, long bayt, DateTime simdi)
        {
            KeyValuePair<DateTime, long> e; double kb = 0;
            if (onceki.TryGetValue(anahtar, out e) && (simdi - e.Key).TotalSeconds > 0.1) kb = Math.Max(0, bayt - e.Value) / 1024.0 / (simdi - e.Key).TotalSeconds;
            onceki[anahtar] = new KeyValuePair<DateTime, long>(simdi, bayt);
            return kb.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }
        public static List<Deger> Ag(List<Kart> kartlar, DateTime simdi)
        {
            var l = new List<Deger>(); Func<long, string> mb = b => (b / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            var internet = kartlar.FirstOrDefault(k => k.Internet);
            // Her kartın IP adresi, kartın adıyla
            foreach (var k in kartlar) l.Add(new Deger { Id = "D:net:" + k.Id + ":ip", Ad = Gorunen(k) + " IP", Yazi = k.Kapali ? Dil.T("bağlı değil", "not connected", "nicht verbunden") : k.Ip == "" ? "—" : k.Ip });
            foreach (var x in (internet == null ? new Kart[0] : new[] { internet }).Select(k => new { k, on = "D:int", ad = Dil.T("İnternet", "Internet", "Internet") }).Concat(kartlar.Where(k => !k.Kapali).Select(k => new { k, on = "D:net:" + k.Id, ad = Gorunen(k) })))
            {
                var k = x.k; var kart = x.on == "D:int" ? Gorunen(k) : "";
                l.Add(new Deger { Id = x.on + ":dl", Ad = x.ad + Dil.T(" indirme", " download", " Download"), Kart = kart, Yazi = Hiz(x.on + ":dl", k.Inen, simdi), Birim = "KB/s" });
                l.Add(new Deger { Id = x.on + ":ul", Ad = x.ad + Dil.T(" yükleme", " upload", " Upload"), Kart = kart, Yazi = Hiz(x.on + ":ul", k.Giden, simdi), Birim = "KB/s" });
                l.Add(new Deger { Id = x.on + ":tdl", Ad = x.ad + Dil.T(" toplam indirme", " total download", " Download gesamt"), Kart = kart, Yazi = mb(k.Inen), Birim = "MB" });
                l.Add(new Deger { Id = x.on + ":tul", Ad = x.ad + Dil.T(" toplam yükleme", " total upload", " Upload gesamt"), Kart = kart, Yazi = mb(k.Giden), Birim = "MB" });
            }
            return l;
        }
        static List<Kart> Kartlar()
        {
            var l = new List<Kart>();
            try
            {
                foreach (var n in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (n.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback || n.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Tunnel) continue;
                    if (n.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up)
                    {
                        // Kablosu takılı olmayan gerçek kartlar da listede dursun; Windows'un sanal bağdaştırıcıları değil
                        if (!Regex.IsMatch(n.Description, @"Wi-Fi Direct|Bluetooth|WAN Miniport|Kernel Debug|-\d{4}$", RegexOptions.IgnoreCase)) l.Add(new Kart { Id = n.Id, Ad = n.Description, Baglanti = n.Name, Kapali = true });
                        continue;
                    }
                    try
                    {
                        var st = n.GetIPv4Statistics();
                        var ipler = n.GetIPProperties().UnicastAddresses.Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).Select(a => a.Address.ToString());
                        bool gecit = n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && g.Address.ToString() != "0.0.0.0");
                        l.Add(new Kart { Id = n.Id, Ad = n.Description, Baglanti = n.Name, Ip = string.Join(", ", ipler), Internet = gecit, Inen = st.BytesReceived, Giden = st.BytesSent });
                    }
                    catch { }
                }
            }
            catch { }
            return l;
        }
        static string ipSon; static DateTime ipZaman;
        static string YerelIp()
        {
            if ((DateTime.UtcNow - ipZaman).TotalSeconds < 15) return ipSon;
            ipZaman = DateTime.UtcNow;
            // Ağ geçidi olan bağlantının adresi (sanal ağ kartları değil)
            return ipSon = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up && n.GetIPProperties().GatewayAddresses.Count > 0)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).Select(a => a.Address.ToString()).FirstOrDefault();
        }
        public static List<Deger> Hepsi()
        {
            if ((DateTime.UtcNow - zaman).TotalMilliseconds < 800) return son;
            zaman = DateTime.UtcNow;
            var bas = new List<Deger>(); var diger = new List<Deger>(); SensorServis.Coz(SensorServis.Son, bas, diger);
            return son = bas.Concat(Kendi()).Concat(Ag(Kartlar(), DateTime.UtcNow)).Concat(diger).Concat(Coz(AidaOku())).ToList();
        }
        // Seçim listeleri: eski AIDA64 değerleri yalnız zaten seçiliyse görünür
        public static List<Deger> Secenekler(string[] secili) { SensorServis.Iste(); return Hepsi().Where(x => !x.Eski || secili.Contains(x.Id)).ToList(); }
        public static Deger Bul(string id)
        {
            if (Servisten(id)) SensorServis.Iste(); else if (id == "D:wan") WanSor();
            return Hepsi().FirstOrDefault(x => x.Id == id);
        }
        // v3.14: sıcaklık yükselince seçilen rengin yerine: 50+ sarı, 60–75 turuncu, 75 üstü kırmızı
        public const int Ilik = 50, Sicak = 60, CokSicak = 75;
        public static Color SicaklikRengi(Deger v, Color secilen)
        {
            double d;
            if (v == null || v.Birim != "°C" || !double.TryParse(v.Yazi.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) return secilen;
            return d > CokSicak ? Color.FromArgb(255, 70, 70) : d >= Sicak ? Color.FromArgb(255, 140, 0) : d >= Ilik ? Color.FromArgb(255, 220, 0) : secilen;
        }
        public static bool Servisten(string id) { return id.StartsWith("S:"); }
        // Tuşta saklanan: "kimlik", rengiyle "kimlik~RRGGBB", kendi adıyla "…^ad" (ad URL biçiminde)
        public static string[] Ham(VmixTus t) { return (t.Giris ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries); }
        static string Adsiz(string ham) { int i = ham.IndexOf('^'); return i < 0 ? ham : ham.Substring(0, i); }
        public static string Sade(string ham) { var h = Adsiz(ham); int i = h.LastIndexOf('~'); return i < 0 ? h : h.Substring(0, i); }
        public static Color Renk(string ham)
        {
            var h = Adsiz(ham); int i = h.LastIndexOf('~'), n;
            return i >= 0 && int.TryParse(h.Substring(i + 1), System.Globalization.NumberStyles.HexNumber, null, out n) ? Color.FromArgb(255, Color.FromArgb(n)) : Color.White;
        }
        public static string Etiket(string ham) { int i = ham.IndexOf('^'); return i < 0 ? "" : Uri.UnescapeDataString(ham.Substring(i + 1)); }
        public static string Renkli(string id, Color c, string ad = "")
        {
            var s = (c.ToArgb() & 0xFFFFFF) == 0xFFFFFF ? id : id + "~" + (c.ToArgb() & 0xFFFFFF).ToString("X6");
            return string.IsNullOrEmpty(ad) ? s : s + "^" + Uri.EscapeDataString(ad);
        }
        public static string[] Idler(VmixTus t) { return Ham(t).Select(Sade).ToArray(); }
    }

    // v2.5: tik yalnız kutucuğa tıklayınca (ya da boşluk tuşuyla) değişir; satır adından tutulup sürüklenerek sıralanır
    class SiraListesi : CheckedListBox
    {
        public List<string> Sira = new List<string>();   // satırların kimlikleri, gösterilen sırayla
        public SiraListesi() { CheckOnClick = true; }   // kutucuğa tek tık yeter; kutu dışındaki tıklar OnItemCheck'te geri çevrilir
        bool izinli; int tutulan = -1;
        public Dictionary<string, Color> Renkler = new Dictionary<string, Color>();   // kimliğe göre değer rengi; yoksa beyaz
        public Dictionary<string, string> Adlar = new Dictionary<string, string>();   // kimliğe göre kullanıcının verdiği ad
        public void YaziDegistir(int i, string yazi)
        {
            int ust = TopIndex; izinli = true; BeginUpdate(); Items.RemoveAt(i); Items.Insert(i, yazi); SetItemChecked(i, true); SelectedIndex = i; EndUpdate(); izinli = false; TopIndex = ust;
        }
        // v3.4: Ctrl ile tek tek, Shift ile aralık seçilir (CheckedListBox'ın kendi çoklu seçimi yoktur)
        public HashSet<string> Coklu = new HashSet<string>(); int dayanak;
        public void Sec(int i, bool ctrl, bool shift)
        {
            if (i < 0 || i >= Sira.Count) return;
            if (shift) { if (!ctrl) Coklu.Clear(); for (int j = Math.Min(dayanak, i); j <= Math.Max(dayanak, i); j++) if (j < Sira.Count) Coklu.Add(Sira[j]); }
            else { if (ctrl) { if (!Coklu.Remove(Sira[i])) Coklu.Add(Sira[i]); } else { Coklu.Clear(); Coklu.Add(Sira[i]); } dayanak = i; }
            Invalidate();
        }
        // Rengin uygulanacağı satırlar: seçili olanlar, yoksa üzerinde durulan
        public List<int> Hedefler()
        {
            var l = Enumerable.Range(0, Sira.Count).Where(i => Coklu.Contains(Sira[i])).ToList();
            if (l.Count == 0 && SelectedIndex >= 0) l.Add(SelectedIndex);
            return l;
        }
        public Color RenkAl(int i) { Color c; return Renkler.TryGetValue(Sira[i], out c) ? c : Color.White; }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (Coklu.Count > 0 && e.Index >= 0 && e.Index < Sira.Count)
            {
                bool sec = Coklu.Contains(Sira[e.Index]);
                e = new DrawItemEventArgs(e.Graphics, e.Font, e.Bounds, e.Index, sec ? e.State | DrawItemState.Selected : e.State & ~DrawItemState.Selected,
                    sec ? SystemColors.HighlightText : ForeColor, sec ? SystemColors.Highlight : BackColor);
            }
            base.OnDrawItem(e);
            if (e.Index < 0 || e.Index >= Sira.Count || !GetItemChecked(e.Index)) return;
            var k = new Rectangle(e.Bounds.Right - e.Bounds.Height - 6, e.Bounds.Y + 3, e.Bounds.Height - 6, e.Bounds.Height - 7);
            using (var f = new SolidBrush(RenkAl(e.Index))) e.Graphics.FillRectangle(f, k);
            e.Graphics.DrawRectangle(Pens.Gray, k);
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);   // yalnız deneme için
        public void Ekle(string id, string yazi, bool isaretli) { Sira.Add(id); izinli = true; Items.Add(yazi, isaretli); izinli = false; }
        public List<string> Secilenler() { return CheckedIndices.Cast<int>().Select(i => Sira[i]).ToList(); }
        public void Tasi(int i, int j)
        {
            if (i < 0 || j < 0 || i >= Sira.Count || j >= Sira.Count || i == j) return;
            var id = Sira[i]; Sira.RemoveAt(i); Sira.Insert(j, id);
            var yazi = Items[i]; bool isaret = GetItemChecked(i); int ust = TopIndex;
            izinli = true; BeginUpdate(); Items.RemoveAt(i); Items.Insert(j, yazi); SetItemChecked(j, isaret); SelectedIndex = j; EndUpdate(); izinli = false;
            TopIndex = j < ust ? j : ust;
            if (j >= TopIndex + ClientSize.Height / ItemHeight) TopIndex = j - ClientSize.Height / ItemHeight + 1;
        }
        bool kutuda, bosluk;
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x201 || m.Msg == 0x203)   // sol düğme: kutucuğun üstünde mi
            {
                int x = unchecked((short)(long)m.LParam), y = unchecked((short)((long)m.LParam >> 16));
                kutuda = x >= 0 && x < ItemHeight + 2;
                tutulan = kutuda ? -1 : IndexFromPoint(x, y);
                if (!kutuda)
                {
                    bool ctrl = (ModifierKeys & Keys.Control) != 0, shift = (ModifierKeys & Keys.Shift) != 0;
                    Sec(tutulan, ctrl, shift); if (ctrl || shift) tutulan = -1;   // seçerken sürükleme olmaz
                }
            }
            base.WndProc(ref m);
            if (m.Msg == 0x200 && ((long)m.WParam & 1) != 0 && tutulan >= 0)   // sol düğme basılıyken fare oynadı
                Surukle(unchecked((short)(long)m.LParam), unchecked((short)((long)m.LParam >> 16)));
            if (m.Msg == 0x202 || m.Msg == 0x215) { tutulan = -1; Cursor = Cursors.Default; }
        }
        protected override void OnKeyDown(KeyEventArgs e) { bosluk = e.KeyCode == Keys.Space; if (e.KeyCode >= Keys.PageUp && e.KeyCode <= Keys.Down) { Coklu.Clear(); Invalidate(); } base.OnKeyDown(e); }
        protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); bosluk = false; }
        protected override void OnItemCheck(ItemCheckEventArgs e)
        {
            if (!izinli && !kutuda && !bosluk) e.NewValue = e.CurrentValue;
            base.OnItemCheck(e);
        }
        void Surukle(int x, int y)
        {
            // kenara gelince liste kayar
            int j = y < 0 ? TopIndex - 1 : y >= ClientSize.Height ? TopIndex + ClientSize.Height / ItemHeight : IndexFromPoint(x, y);
            if (j < 0 || j >= Sira.Count || j == tutulan) return;
            Tasi(tutulan, j); tutulan = j; Cursor = Cursors.SizeNS;
        }
    }

    static class Sistem
    {
        // id, tuştaki ad (TR/EN/DE), listedeki ad (TR/EN/DE), simge, medya tuş kodu
        public static readonly string[][] Liste =
        {
            new[] { "sprogram", "PROGRAM", "APP", "PROGRAMM", "Program aç", "Open application", "Programm öffnen", "program", "" },
            new[] { "sdosya", "AÇ", "OPEN", "ÖFFNEN", "Dosya ya da klasör aç", "Open file or folder", "Datei oder Ordner öffnen", "klasor", "" },
            new[] { "sweb", "WEB", "WEB", "WEB", "Web sitesi aç", "Open website", "Webseite öffnen", "web", "" },
            new[] { "skisayol", "KISAYOL", "HOTKEY", "KÜRZEL", "Klavye kısayolu gönder", "Send keyboard shortcut", "Tastenkürzel senden", "klavye", "" },
            new[] { "smetin", "METİN", "TEXT", "TEXT", "Hazır metin yazdır", "Type a text", "Text schreiben", "metin", "" },
            new[] { "slogo", "LOGO", "LOGO", "LOGO", "Logo", "Logo", "Logo", "", "" },
            new[] { "mplay", "OYNAT", "PLAY", "PLAY", "Medya: oynat / duraklat", "Media: play / pause", "Medien: Start / Pause", "oynatdur", "179" },
            new[] { "msonraki", "SONRAKİ", "NEXT", "WEITER", "Medya: sonraki", "Media: next", "Medien: nächster", "sonraki", "176" },
            new[] { "monceki", "ÖNCEKİ", "PREVIOUS", "ZURÜCK", "Medya: önceki", "Media: previous", "Medien: voriger", "onceki", "177" },
            new[] { "msesac", "SES AÇ", "VOL. UP", "LAUTER", "Medya: ses aç", "Media: volume up", "Medien: lauter", "sesac", "175" },
            new[] { "mseskis", "SES KIS", "VOL. DOWN", "LEISER", "Medya: ses kıs", "Media: volume down", "Medien: leiser", "seskis", "174" },
            new[] { "msessiz", "SESSİZ", "MUTE", "STUMM", "Medya: sessiz", "Media: mute", "Medien: stumm", "sessiz", "173" },
            new[] { "wsol", "SOL 1/2", "LEFT 1/2", "LINKS 1/2", "Pencere: sol yarım", "Window: left half", "Fenster: linke Hälfte", "", "" },
            new[] { "wsag", "SAĞ 1/2", "RIGHT 1/2", "RECHTS 1/2", "Pencere: sağ yarım", "Window: right half", "Fenster: rechte Hälfte", "", "" },
            new[] { "wust", "ÜST 1/2", "TOP 1/2", "OBEN 1/2", "Pencere: üst yarım", "Window: top half", "Fenster: obere Hälfte", "", "" },
            new[] { "walt", "ALT 1/2", "BOTTOM 1/2", "UNTEN 1/2", "Pencere: alt yarım", "Window: bottom half", "Fenster: untere Hälfte", "", "" },
            new[] { "wsol13", "SOL 1/3", "LEFT 1/3", "LINKS 1/3", "Pencere: sol üçte bir", "Window: left third", "Fenster: linkes Drittel", "", "" },
            new[] { "worta13", "ORTA 1/3", "CENTER 1/3", "MITTE 1/3", "Pencere: orta üçte bir (dikey)", "Window: center third", "Fenster: mittleres Drittel (senkrecht)", "", "" },
            new[] { "wsag13", "SAĞ 1/3", "RIGHT 1/3", "RECHTS 1/3", "Pencere: sağ üçte bir", "Window: right third", "Fenster: rechtes Drittel", "", "" },
            new[] { "wust13", "ÜST 1/3", "TOP 1/3", "OBEN 1/3", "Pencere: üst üçte bir", "Window: top third", "Fenster: oberes Drittel", "", "" },
            new[] { "wortay13", "ORTA 1/3", "MIDDLE 1/3", "MITTE 1/3", "Pencere: orta üçte bir (yatay)", "Window: middle third", "Fenster: mittleres Drittel (waagerecht)", "", "" },
            new[] { "walt13", "ALT 1/3", "BOTTOM 1/3", "UNTEN 1/3", "Pencere: alt üçte bir", "Window: bottom third", "Fenster: unteres Drittel", "", "" },
            new[] { "wtam", "TAM EKRAN", "MAXIMIZE", "VOLLBILD", "Pencere: tam ekran", "Window: maximize", "Fenster: maximieren", "", "" },
            new[] { "wozel", "KONUM", "POSITION", "POSITION", "Pencere: özel konum", "Window: custom position", "Fenster: eigene Position", "", "" }
        };
        public static string[] Bul(string id) { return Liste.FirstOrDefault(x => x[0] == id) ?? Liste[0]; }
        public static string UzunAd(string id) { var k = Bul(id); return Dil.T(k[4], k[5], k[6]); }
        // Tuşun altında yazan: verilen ad yoksa açılacak şeyin adı
        // Program ve dosya tuşunda ad kutusu silinince bu işaret saklanır: tuşta yazı olmaz.
        // Hiç dokunulmamış (boş) adda programın ya da dosyanın adı yazmayı sürdürür.
        public const string AdYok = "\u200B";
        public static bool AdliTur(VmixTus t) { return t.Tur == "sistem" && (t.Gecis == "sprogram" || t.Gecis == "sdosya"); }
        // Ad kutusunda görünen: tuşta ne yazıyorsa o
        public static string KutuAdi(VmixTus t)
        {
            if (t.Yazi == AdYok) return "";
            if (t.Yazi == "" && SensorTek(t)) return VarsayilanAd(t);
            return t.Yazi == "" && AdliTur(t) && t.Giris.Trim() != "" && !TusLogo.Kaplar(t.Ad) ? Etiket(t) : t.Yazi;
        }
        public static string YazilanAd(VmixTus t, string yazi)
        {
            // v3.12: tek değerli sensör tuşunda da silinen ad geri gelmez; kendiliğinden yazan ad saklanmaz, değer değişince yenisi yazar
            if (SensorTek(t)) { var v = VarsayilanAd(t); return yazi == "" ? (v == "" ? "" : AdYok) : yazi == v ? "" : yazi; }
            return yazi == "" && AdliTur(t) && t.Giris.Trim() != "" ? AdYok : yazi;
        }
        static bool SensorTek(VmixTus t) { return t.Tur == "sensor" && t.Gecis == "tek"; }
        static string VarsayilanAd(VmixTus t)
        {
            var h = Sensorler.Ham(t).FirstOrDefault(); if (h == null) return "";
            var ozel = Sensorler.Etiket(h); if (ozel != "") return ozel == AdYok ? "" : ozel;
            var v = Sensorler.Bul(Sensorler.Sade(h)); return v == null ? "" : v.Kutuda;
        }
        // v3.7: güncellenen programın tuşu aynı klasördeki en yeni sürümü gösterir ve açar (güncelleme exe'nin adını değiştirir, eskisini siler)
        static readonly Dictionary<string, KeyValuePair<DateTime, string>> guncelYollar = new Dictionary<string, KeyValuePair<DateTime, string>>();
        public static string Guncel(string giris)
        {
            var v = (giris ?? "").Trim().Trim('"');
            if (!v.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return v;
            lock (guncelYollar)
            {
                KeyValuePair<DateTime, string> e;
                if (guncelYollar.TryGetValue(v, out e) && (DateTime.UtcNow - e.Key).TotalSeconds < 5) return e.Value;
                string y = v; try { y = SayfaProgram.EnYeni(v) ?? v; } catch { }
                guncelYollar[v] = new KeyValuePair<DateTime, string>(DateTime.UtcNow, y);
                return y;
            }
        }
        public static string Etiket(VmixTus t)
        {
            var k = Bul(t.Gecis); var v = (t.Giris ?? "").Trim();
            if (PencereMi(t.Gecis)) { int no = PencereYeri.EkranNo(v); return Dil.T(k[1], k[2], k[3]) + (no > 0 ? "  ·" + no : ""); }
            if (v == "" || k[8] != "") return Dil.T(k[1], k[2], k[3]);
            try
            {
                if (t.Gecis == "sweb") return new Uri(Adres(v)).Host.Replace("www.", "");
                if (t.Gecis == "sprogram") return Uygulamalar.Ad(v) != "" ? Uygulamalar.Ad(v) : Path.GetFileNameWithoutExtension(Guncel(v));
                if (t.Gecis == "sdosya") { var ad = Path.GetFileName(v.TrimEnd('\\', '/')); return ad == "" ? v : ad; }
            }
            catch { }
            return v.Replace("\r", " ").Replace("\n", " ");
        }
        // Yalnız resim gösteren, basılmayan tuş: "Yalnız logo" ya da açılacak şeyi olmayan resimli tuş
        public static bool YalnizLogo(VmixTus t) { return t != null && t.Tur == "sistem" && (t.Gecis == "slogo" || (t.Gecis == "sprogram" || t.Gecis == "sdosya" || t.Gecis == "sweb") && t.Giris.Trim() == "" && TusLogo.Al(t.Ad) != null); }
        public static bool PencereMi(string id) { return id != null && id.StartsWith("w"); }
        public static string Adres(string v) { v = v.Trim(); return v.Contains("://") || v.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ? v : "https://" + v; }

        // "Ctrl+Shift+S" → basılacak sanal tuş kodları (boş: çözülemedi)
        public static List<int> Kodlar(string s)
        {
            var l = new List<int>(); var tus = Keys.None;
            foreach (var p in (s ?? "").Split('+'))
            {
                Keys k;
                if (p == "Ctrl") l.Add(0x11); else if (p == "Alt") l.Add(0x12); else if (p == "Shift") l.Add(0x10); else if (p == "Win") l.Add(0x5B);
                else if (p.Length == 1 && p[0] >= '0' && p[0] <= '9') tus = (Keys)p[0];
                else if (p != "" && !char.IsDigit(p[0]) && Enum.TryParse(p, out k)) tus = k;
            }
            if (tus == Keys.None) return new List<int>();
            l.Add((int)tus); return l;
        }

        [StructLayout(LayoutKind.Sequential)] struct Fare { public int X, Y; public uint Veri, Bayrak, Zaman; public IntPtr Ek; }
        [StructLayout(LayoutKind.Sequential)] struct Klavye { public ushort Tus, Tarama; public uint Bayrak, Zaman; public IntPtr Ek; }
        [StructLayout(LayoutKind.Explicit)] struct Birlik { [FieldOffset(0)] public Fare F; [FieldOffset(0)] public Klavye K; }
        [StructLayout(LayoutKind.Sequential)] struct Girdi { public uint Tur; public Birlik U; }
        [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, Girdi[] g, int boy);
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint kod, uint tur);

        static Girdi Vurus(int kod, int harf, bool birak)
        {
            var g = new Girdi { Tur = 1 };
            // yön, gezinme, Win ve medya tuşları "genişletilmiş" tuştur
            bool genis = kod >= 0x21 && kod <= 0x2E || kod == 0x5B || kod == 0x6F || kod >= 0xAD && kod <= 0xB3;
            g.U.K.Tus = (ushort)kod; g.U.K.Tarama = (ushort)(harf != 0 ? harf : (int)MapVirtualKey((uint)kod, 0));
            g.U.K.Bayrak = (birak ? 2u : 0) | (harf != 0 ? 4u : 0) | (genis ? 1u : 0);
            return g;
        }
        static bool Gonder(List<Girdi> l) { return l.Count > 0 && SendInput((uint)l.Count, l.ToArray(), Marshal.SizeOf(typeof(Girdi))) == l.Count; }

        // hata: program / dosya / site arka planda açılır, açılamazsa çağrılır
        public static bool Calistir(VmixTus t, Action hata)
        {
            if (Path.DirectorySeparatorChar != '\\') return false;
            var k = Bul(t.Gecis); var v = t.Giris ?? "";
            try
            {
                if (k[8] != "") { int kod = int.Parse(k[8]); return Gonder(new List<Girdi> { Vurus(kod, 0, false), Vurus(kod, 0, true) }); }
                if (PencereMi(t.Gecis)) return PencereYeri.Tasi(t.Gecis, v);
                if (v.Trim() == "") return false;
                if (t.Gecis == "skisayol")
                {
                    var l = new List<Girdi>();
                    foreach (var parca in v.Split(','))   // "Ctrl+K,Ctrl+C": sırayla
                    {
                        var kodlar = Kodlar(parca.Trim()); if (kodlar.Count == 0) return false;
                        l.AddRange(kodlar.Select(x => Vurus(x, 0, false)));
                        l.AddRange(Enumerable.Reverse(kodlar).Select(x => Vurus(x, 0, true)));
                    }
                    return Gonder(l);
                }
                if (t.Gecis == "smetin")
                {
                    var l = new List<Girdi>();
                    foreach (char c in v.Replace("\r\n", "\n"))
                        if (c == '\n') { l.Add(Vurus(13, 0, false)); l.Add(Vurus(13, 0, true)); }
                        else { l.Add(Vurus(0, c, false)); l.Add(Vurus(0, c, true)); }
                    return Gonder(l);
                }
                var hedef = t.Gecis == "sweb" ? Adres(v) : Guncel(v);
                bool magaza = hedef.StartsWith("shell:", StringComparison.OrdinalIgnoreCase);   // Windows mağaza uygulaması
                if (t.Gecis != "sweb" && !magaza && !File.Exists(hedef) && !Directory.Exists(hedef)) return false;
                ThreadPool.QueueUserWorkItem(o =>
                {
                    try
                    {
                        var bilgi = magaza ? new ProcessStartInfo("explorer.exe", "\"" + hedef + "\"") : new ProcessStartInfo(hedef) { UseShellExecute = true };
                        if (File.Exists(hedef)) bilgi.WorkingDirectory = Path.GetDirectoryName(hedef);
                        Process.Start(bilgi);
                    }
                    catch { hata(); }
                });
                return true;
            }
            catch { return false; }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int PrivateExtractIcons(string dosya, int sira, int en, int boy, IntPtr[] simge, int[] no, int n, int bayrak);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
        static readonly Dictionary<string, Bitmap> simgeler = new Dictionary<string, Bitmap>();
        // Programın / dosyanın kendi simgesi (bulunamazsa null)
        // İnternet kısayolunun (.url; Steam ve diğer oyunlar) kendi simge dosyası
        static Bitmap UrlSimgesi(string url)
        {
            var satirlar = File.ReadAllLines(url);
            Func<string, string> al = ad => satirlar.Where(x => x.StartsWith(ad + "=", StringComparison.OrdinalIgnoreCase)).Select(x => x.Substring(ad.Length + 1).Trim()).FirstOrDefault() ?? "";
            var dosya = Environment.ExpandEnvironmentVariables(al("IconFile")); int no; int.TryParse(al("IconIndex"), out no);
            return dosya != "" && File.Exists(dosya) ? Cikar(dosya, no) : null;
        }
        // Dosyanın içindeki simge, büyük karede (küçük simge de kareyi doldurur)
        static Bitmap Cikar(string dosya, int sira)
        {
            var h = new IntPtr[1]; var no = new int[1];
            if (PrivateExtractIcons(dosya, sira, 256, 256, h, no, 1, 0) != 1 || h[0] == IntPtr.Zero) return null;
            try { using (var i = Icon.FromHandle(h[0])) return i.ToBitmap(); } finally { DestroyIcon(h[0]); }
        }
        // Uygulama listesinden seçilen oyun "steam://..." adresidir: simgesi Başlat menüsündeki ya da masaüstündeki kısayolundan alınır
        static string OyunKisayolu(string yol)
        {
            var adres = yol.StartsWith(Uygulamalar.Onek) ? yol.Substring(Uygulamalar.Onek.Length) : yol;
            if (adres.IndexOf("://") < 0) return null;
            foreach (var klasor in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.DesktopDirectory })
                try
                {
                    foreach (var f in Directory.GetFiles(Environment.GetFolderPath(klasor), "*.url", SearchOption.AllDirectories))
                        if (File.ReadAllLines(f).Any(x => x.Trim().Equals("URL=" + adres, StringComparison.OrdinalIgnoreCase))) return f;
                }
                catch { }
            return null;
        }
        public static Bitmap Simge(string yol)
        {
            yol = (yol ?? "").Trim().Trim('"');
            Bitmap b; if (simgeler.TryGetValue(yol, out b)) return b;
            try
            {
                var url = Path.DirectorySeparatorChar != '\\' ? null : yol.EndsWith(".url", StringComparison.OrdinalIgnoreCase) && File.Exists(yol) ? yol : OyunKisayolu(yol);
                if (url != null && (b = UrlSimgesi(url)) != null) { }
                else if (Path.DirectorySeparatorChar == '\\' && Uygulamalar.Mi(yol)) b = Uygulamalar.Simge(yol);
                else if (Path.DirectorySeparatorChar == '\\' && File.Exists(yol) && !yol.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && (b = Uygulamalar.Simge(yol)) != null) { }
                else if (Path.DirectorySeparatorChar == '\\' && File.Exists(yol))
                {
                    var h = new IntPtr[1]; var no = new int[1];
                    if (PrivateExtractIcons(yol, 0, 256, 256, h, no, 1, 0) == 1 && h[0] != IntPtr.Zero)
                        try { using (var i = Icon.FromHandle(h[0])) b = i.ToBitmap(); } finally { DestroyIcon(h[0]); }
                    else using (var i = Icon.ExtractAssociatedIcon(yol)) b = i.ToBitmap();
                }
            }
            catch { b = null; }
            return simgeler[yol] = b;
        }
    }

    // Kısayol kaydeden kutu: basılan tuş birleşimi yazılır
    class KisayolKutusu : TextBox
    {
        public event Action<string> Kaydedildi;
        public KisayolKutusu() { ReadOnly = true; BackColor = SystemColors.Window; ShortcutsEnabled = false; }
        protected override bool ProcessCmdKey(ref Message m, Keys k)
        {
            var tus = k & Keys.KeyCode;
            if (tus == Keys.ControlKey || tus == Keys.ShiftKey || tus == Keys.Menu || tus == Keys.LWin || tus == Keys.RWin) return true;
            var l = new List<string>();
            if ((k & Keys.Control) != 0) l.Add("Ctrl"); if ((k & Keys.Alt) != 0) l.Add("Alt"); if ((k & Keys.Shift) != 0) l.Add("Shift");
            l.Add(tus >= Keys.D0 && tus <= Keys.D9 ? ((char)tus).ToString() : tus.ToString());
            if (Kaydedildi != null) Kaydedildi(string.Join("+", l.ToArray()));
            return true;
        }
    }

    // ================= Kontrol paneli yedeği (bundle): tuşlar, sayfalar ve kullandıkları dosyalar tek dosyada =================
    static class TusPaket
    {
        const string Onek = "paket:", Liste = "panel.txt";
        static readonly string[] Calisir = { ".exe", ".lnk", ".bat", ".cmd", ".com", ".scr", ".msi", ".ps1", ".vbs", ".js" };
        static bool Tasinir(string yol)
        {
            try { return yol != "" && !yol.StartsWith("@") && Path.IsPathRooted(yol) && File.Exists(yol) && !Calisir.Contains(Path.GetExtension(yol).ToLowerInvariant()); }
            catch { return false; }
        }
        static TusAyar Coz(IEnumerable<string> satirlar)
        {
            var t = new TusAyar();
            foreach (var satir in satirlar) { var p = satir.Split(new[] { '|' }, 3); if (p.Length == 3 && p[0] == "T") t.Oku(p[1], p[2]); }
            return t;
        }
        // Dönen: yedeğe giremeyen (bulunamayan ya da program olan) dosyalar
        public static List<string> Yaz(TusAyar asil, string hedef)
        {
            var kopya = Coz(asil.Satirlar());
            var dosyalar = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); var eksik = new List<string>();
            Func<string, string> koy = yol =>
            {
                if (!Tasinir(yol)) return yol;
                string ad; if (!dosyalar.TryGetValue(yol, out ad)) dosyalar[yol] = ad = dosyalar.Count + "_" + Path.GetFileName(yol);
                return Onek + ad;
            };
            foreach (var t in TusAyar.Gorevler(kopya.Sayfalar.SelectMany(x => x.Values)))
            {
                if (t.Ad != "" && (t.Tur == "komut" || t.Tur == "panel" || t.Tur == "efekt" || t.Tur == "vm" || t.Tur == "islev" || t.Tur == "altyazi" || t.Tur == "cihaz" || t.Tur == "ses" || t.Tur == "sistem" || t.Tur == "sayfa" || t.Tur == "ha")) t.Ad = koy(t.Ad);
                if (t.Tur == "efekt" && t.Giris != "") { var y = koy(t.Giris); if (y == t.Giris) eksik.Add(t.Giris); t.Giris = y; }
                if (t.Tur == "sistem" && (t.Gecis == "sdosya" || t.Gecis == "sprogram") && t.Giris != "")
                {
                    var yol = t.Giris.Trim().Trim('"'); var y = koy(yol);
                    if (y != yol) t.Giris = y; else eksik.Add(yol);
                }
            }
            using (var f = File.Create(hedef))
            using (var zip = new ZipArchive(f, ZipArchiveMode.Create))
            {
                using (var y = new StreamWriter(zip.CreateEntry(Liste).Open(), new UTF8Encoding(false))) foreach (var satir in kopya.Satirlar()) y.WriteLine(satir);
                foreach (var kv in dosyalar)
                    using (var k = File.OpenRead(kv.Key)) using (var h = zip.CreateEntry("dosyalar/" + kv.Value).Open()) k.CopyTo(h);
            }
            return eksik.Distinct().ToList();
        }
        // Dosyaları klasöre açar, tuşlardaki yolları ona çevirir
        public static TusAyar Oku(string kaynak, string klasor)
        {
            using (var f = File.OpenRead(kaynak))
            using (var zip = new ZipArchive(f, ZipArchiveMode.Read))
            {
                var giris = zip.GetEntry(Liste);
                if (giris == null) throw new FormatException(Dil.T("Bu bir Deck yedeği değil.", "This is not a Deck backup.", "Keine Deck-Sicherung."));
                var satirlar = new List<string>();
                using (var r = new StreamReader(giris.Open(), Encoding.UTF8)) { string satir; while ((satir = r.ReadLine()) != null) satirlar.Add(satir); }
                var t = Coz(satirlar);
                Directory.CreateDirectory(klasor);
                var yollar = new Dictionary<string, string>();
                foreach (var e in zip.Entries.Where(x => x.FullName.StartsWith("dosyalar/")))
                {
                    var ad = Path.GetFileName(e.FullName);   // yalnız ad: klasör dışına yazılmasın
                    if (ad == "" || Calisir.Contains(Path.GetExtension(ad).ToLowerInvariant())) continue;
                    var yol = Path.Combine(klasor, ad);
                    using (var k = e.Open()) using (var h = File.Create(yol)) k.CopyTo(h);
                    yollar[Onek + ad] = yol;
                }
                foreach (var x in TusAyar.Gorevler(t.Sayfalar.SelectMany(s => s.Values)))
                {
                    string y;
                    if (yollar.TryGetValue(x.Ad, out y)) x.Ad = y;
                    if (yollar.TryGetValue(x.Giris, out y)) x.Giris = y;
                }
                return t;
            }
        }
    }

    static class PanelTus
    {
        // id, kısa ad (tuşta), uzun ad (listede)
        static readonly string[][] Liste =
        {
            new[] { "kart", "SORU", "QUESTION", "FRAGE", "Soru kartı göster / kaldır", "Question card show / remove", "Fragekarte zeigen / entfernen" },
            new[] { "kayan", "KAYAN", "TICKER", "LAUFBAND", "Kayan yazı aç / kapat", "Ticker on / off", "Laufschrift ein / aus" },
            new[] { "canli", "CANLI", "LIVE", "LIVE", "CANLI rozeti aç / kapat", "LIVE badge on / off", "LIVE-Badge ein / aus" },
            new[] { "ust", "ÜST YAZI", "TOP TEXT", "OBEN", "Üst yazı aç / kapat", "Top text on / off", "Text oben ein / aus" },
            new[] { "yer", "YER", "PLACE", "ORT", "Yer yazısı aç / kapat", "Place text on / off", "Ortstext ein / aus" },
            new[] { "saat", "SAAT", "CLOCK", "UHR", "Saat aç / kapat", "Clock on / off", "Uhr ein / aus" },
            new[] { "isimlik", "İSİMLİK", "NAME TAG", "NAME", "Konuk isimliği aç / kapat", "Guest name on / off", "Gastname ein / aus" },
            new[] { "aboneoynat", "ABONE", "SUBSCRIBE", "ABO", "Abone videosunu oynat", "Play subscribe video", "Abo-Video abspielen" },
            new[] { "aboneses", "ABONE SES", "SUB. SOUND", "ABO-TON", "Abone videosu sesi aç / kapat", "Subscribe video sound on / off", "Abo-Video Ton ein / aus" },
            new[] { "abonedongu", "DÖNGÜ", "LOOP", "SCHLEIFE", "Abone videosu döngü aç / kapat", "Subscribe video loop on / off", "Abo-Video Schleife ein / aus" },
            new[] { "hazir", "HAZIR AYAR", "PRESET", "VORLAGE", "Hazır ayar yükle (basılı tut)", "Load preset (hold)", "Vorlage laden (halten)" },
            new[] { "hazironceki", "◀ HAZIR", "◀ PRESET", "◀ VORL.", "Önceki hazır ayarı seç", "Select previous preset", "Vorherige Vorlage wählen" },
            new[] { "hazirsonraki", "HAZIR ▶", "PRESET ▶", "VORL. ▶", "Sonraki hazır ayarı seç", "Select next preset", "Nächste Vorlage wählen" },
            new[] { "haziruygula", "YÜKLE", "LOAD", "LADEN", "Seçili hazır ayarı yükle (basılı tut)", "Load selected preset (hold)", "Gewählte Vorlage laden (halten)" },
            new[] { "kayanyavas", "YAVAŞ", "SLOWER", "LANGSAMER", "Kayan yazı yavaşlasın", "Ticker slower", "Laufschrift langsamer" },
            new[] { "kayanhizli", "HIZLI", "FASTER", "SCHNELLER", "Kayan yazı hızlansın", "Ticker faster", "Laufschrift schneller" },
            new[] { "bosyeronceki", "◀ BOŞ YER", "◀ SPACE", "◀ PLATZ", "Boş yerde önceki içerik", "Empty space: previous", "Freier Platz: zurück" },
            new[] { "bosyersonraki", "BOŞ YER ▶", "SPACE ▶", "PLATZ ▶", "Boş yerde sonraki içerik", "Empty space: next", "Freier Platz: weiter" },
        };
        public static IEnumerable<string> Kimlikler { get { return Liste.Select(x => x[0]); } }
        public static string Ad(string id) { var x = Liste.FirstOrDefault(y => y[0] == id); return x == null ? null : Dil.T(x[1], x[2], x[3]); }
        public static string UzunAd(string id) { var x = Liste.FirstOrDefault(y => y[0] == id); return x == null ? id : Dil.T(x[4], x[5], x[6]); }

        // Tuşta yazacak ad (kendi adı yazılmamışsa)
        public static string Etiket(VmixTus t)
        {
            if (t.Gecis == "isimlik") return t.Giris == "" ? Dil.T("İSİMLİKLER", "NAME TAGS", "NAMEN") : Ad(t.Gecis) + " " + t.Giris;
            if (t.Gecis == "hazir" && t.Giris != "") return t.Giris;
            return Ad(t.Gecis);
        }
        public static bool Tutulur(VmixTus t) { return t.Tur == "panel" && (t.Gecis == "hazir" || t.Gecis == "haziruygula"); }

        // Tuşun rengi: 1 açık (kırmızı), 0 kapalı (yeşil), -1 durumu yok (siyah)
        public static int Durum(VmixTus t)
        {
            var a = PanelBaglanti.Son; if (a == null) return -1;
            var id = t.Gecis; int n; bool acik;
            if (id == "kart") acik = a.Kart;
            else if (id == "kayan") acik = a.Kayan;
            else if (id == "canli") acik = a.Canli;
            else if (id == "ust") acik = a.Ust;
            else if (id == "yer") acik = a.Yer;
            else if (id == "saat") acik = a.Saat;
            else if (id == "aboneses") acik = a.AboneSes;
            else if (id == "abonedongu") acik = a.AboneDongu;
            else if (id == "isimlik") acik = int.TryParse(t.Giris, out n) && n >= 1 && n <= a.Goster.Length ? a.Goster[n - 1] : a.Goster.Any(x => x);
            else if (id == "hazir") return t.Giris != "" && string.Equals(a.Yuklu, t.Giris, StringComparison.CurrentCultureIgnoreCase) ? 1 : -1;
            else return -1;
            return acik ? 1 : 0;
        }

        static string Komutu(VmixTus t)
        {
            switch (t.Gecis)
            {
                case "kart": var a = PanelBaglanti.Son; return a != null && a.Kart ? "kart/kaldir" : "kart/goster";
                case "isimlik": return "isimlik/" + (t.Giris == "" ? "hepsi" : t.Giris) + "/degistir";
                case "aboneoynat": return "abone/ver";
                case "aboneses": return "abone/ses/degistir";
                case "abonedongu": return "abone/dongu/degistir";
                case "hazir": return "hazir?ad=" + Uri.EscapeDataString(t.Giris ?? "");
                case "hazironceki": return "hazir/onceki";
                case "hazirsonraki": return "hazir/sonraki";
                case "haziruygula": return "hazir/uygula";
                case "kayanyavas": return "kayan/yavas";
                case "kayanhizli": return "kayan/hizli";
                case "bosyeronceki": return "bosyer/onceki";
                case "bosyersonraki": return "bosyer/sonraki";
                default: return t.Gecis + "/degistir";
            }
        }
        public static bool Bas(VmixTus t) { return PanelBaglanti.Komut(Komutu(t)); }

        public static void Ikon(Graphics g, string id, RectangleF r, float k)
        {
            float x = r.X + r.Width / 2, y = r.Y + 56 * k;
            using (var p = new Pen(Color.White, Math.Max(1f, 5 * k))) using (var f = new SolidBrush(Color.White)) using (var of = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                if (id == "isimlik")
                {
                    using (var yol = TusIzgara.Yuvarlak(new RectangleF(x - 34 * k, y - 24 * k, 68 * k, 48 * k), 7 * k)) g.DrawPath(p, yol);
                    g.FillEllipse(f, x - 23 * k, y - 11 * k, 14 * k, 14 * k); g.DrawArc(p, x - 27 * k, y + 6 * k, 22 * k, 20 * k, 200, 140);
                    g.DrawLine(p, x + 3 * k, y - 6 * k, x + 24 * k, y - 6 * k); g.DrawLine(p, x + 3 * k, y + 9 * k, x + 24 * k, y + 9 * k);
                }
                else if (id == "aboneoynat")
                {
                    using (var yol = TusIzgara.Yuvarlak(new RectangleF(x - 36 * k, y - 25 * k, 72 * k, 50 * k), 12 * k)) g.DrawPath(p, yol);
                    g.FillPolygon(f, new[] { new PointF(x - 9 * k, y - 13 * k), new PointF(x + 16 * k, y), new PointF(x - 9 * k, y + 13 * k) });
                }
                else if (id == "aboneses") Efekt.Ikon(g, r, k);
                else if (id == "abonedongu")
                {
                    g.DrawArc(p, x - 27 * k, y - 27 * k, 54 * k, 54 * k, -20, 300);
                    g.FillPolygon(f, new[] { new PointF(x + 14 * k, y - 34 * k), new PointF(x + 34 * k, y - 12 * k), new PointF(x + 6 * k, y - 9 * k) });
                }
                else if (id == "hazir" || id == "haziruygula")
                {
                    for (int i = 0; i < 3; i++) using (var yol = TusIzgara.Yuvarlak(new RectangleF(x - 32 * k, y + (-28 + i * 20) * k, 64 * k, 14 * k), 4 * k)) g.DrawPath(p, yol);
                }
                else if (id == "kayanyavas" || id == "kayanhizli" || id.StartsWith("bosyer") || id == "hazironceki" || id == "hazirsonraki")
                {
                    float yon = id == "kayanyavas" || id.EndsWith("onceki") ? -1 : 1;
                    foreach (var d in new[] { -14f, 12f }) g.DrawLines(p, new[] { new PointF(x + (d - yon * 9) * k, y - 22 * k), new PointF(x + (d + yon * 9) * k, y), new PointF(x + (d - yon * 9) * k, y + 22 * k) });
                }
                else if (id == "kart")
                {
                    using (var yol = TusIzgara.Yuvarlak(new RectangleF(x - 34 * k, y - 26 * k, 68 * k, 52 * k), 7 * k)) g.DrawPath(p, yol);
                    using (var yf = new Font("Arial", 34 * k, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString("?", yf, f, new RectangleF(x - 34 * k, y - 24 * k, 68 * k, 52 * k), of);
                }
                else if (id == "kayan")
                {
                    using (var yol = TusIzgara.Yuvarlak(new RectangleF(x - 40 * k, y - 13 * k, 80 * k, 26 * k), 7 * k)) g.DrawPath(p, yol);
                    for (int i = 0; i < 3; i++) g.DrawLines(p, new[] { new PointF(x - (2 - i * 12) * k, y - 7 * k), new PointF(x + (6 + i * 12) * k, y), new PointF(x - (2 - i * 12) * k, y + 7 * k) });
                    g.DrawLine(p, x - 28 * k, y, x - 10 * k, y);
                }
                else if (id == "canli")
                {
                    g.FillEllipse(f, x - 6 * k, y - 6 * k, 12 * k, 12 * k);
                    foreach (var d in new[] { 17 * k, 30 * k }) { g.DrawArc(p, x - d, y - d, 2 * d, 2 * d, -45, 90); g.DrawArc(p, x - d, y - d, 2 * d, 2 * d, 135, 90); }
                }
                else if (id == "yer")
                {
                    g.DrawArc(p, x - 20 * k, y - 32 * k, 40 * k, 40 * k, 150, 240);
                    g.DrawLines(p, new[] { new PointF(x - 17.3f * k, y - 2 * k), new PointF(x, y + 26 * k), new PointF(x + 17.3f * k, y - 2 * k) });
                    g.DrawEllipse(p, x - 7 * k, y - 19 * k, 14 * k, 14 * k);
                }
                else if (id == "ust")
                {
                    using (var yol = TusIzgara.Yuvarlak(new RectangleF(x - 34 * k, y - 26 * k, 68 * k, 52 * k), 7 * k)) g.DrawPath(p, yol);
                    g.DrawLine(p, x - 34 * k, y - 8 * k, x + 34 * k, y - 8 * k);
                }
                else
                {
                    g.DrawEllipse(p, x - 30 * k, y - 30 * k, 60 * k, 60 * k);
                    g.DrawLines(p, new[] { new PointF(x, y - 17 * k), new PointF(x, y), new PointF(x + 13 * k, y) });
                }
            }
        }
    }

    // Voicemeeter Macro Buttons: Voicemeeter Remote API (aynı bilgisayarda). Düğme sırası 1'den başlar.
    static class Voicemeeter
    {
        public const int EnCok = 80;
        const int Bas = 0, YalnizDurum = 2;   // MacroButton bitmode
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Bos();
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Oku(int dugme, ref float deger, int kip);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Yaz(int dugme, float deger, int kip);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string yol);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr h, string ad);

        static Bos degisti, cikis; static Oku oku; static Yaz yaz; static bool bagli;
        static readonly Dictionary<int, bool> durum = new Dictionary<int, bool>();
        static System.Windows.Forms.Timer izle;

        static T Al<T>(IntPtr h, string ad) where T : class { return (T)(object)Marshal.GetDelegateForFunctionPointer(GetProcAddress(h, ad), typeof(T)); }

        static bool Baglan()
        {
            if (bagli) return true;
            try
            {
                if (Path.DirectorySeparatorChar != '\\') return false;
                var kok = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                var h = LoadLibrary(Path.Combine(kok, "VB", "Voicemeeter", IntPtr.Size == 8 ? "VoicemeeterRemote64.dll" : "VoicemeeterRemote.dll"));
                if (h == IntPtr.Zero) return false;
                var giris = Al<Bos>(h, "VBVMR_Login"); cikis = Al<Bos>(h, "VBVMR_Logout");
                degisti = Al<Bos>(h, "VBVMR_MacroButton_IsDirty"); oku = Al<Oku>(h, "VBVMR_MacroButton_GetStatus"); yaz = Al<Yaz>(h, "VBVMR_MacroButton_SetStatus");
                if (giris() < 0) return false;
                bagli = true;
                return true;
            }
            catch { return false; }
        }

        // Dil / tema değişince pencere ve mesaj döngüsü yenilenir: sayaç eski döngüyle durur, yenisi ilk soruda kurulur
        public static void IzlemeyiBirak() { if (izle != null) { izle.Dispose(); izle = null; } }
        // Yalnız program gerçekten kapanırken. ApplicationExit tema değişince de çalışır; oturum kapandıktan sonra API çağırmak programı düşürüyordu (v1.3)
        public static void Kapat() { IzlemeyiBirak(); if (!bagli) return; bagli = false; try { cikis(); } catch { } }

        static bool Sor(int no, out bool acik)
        {
            float v = 0; acik = false;
            if (oku(no - 1, ref v, YalnizDurum) != 0) return false;
            acik = v > 0.5f; return true;
        }

        // Tuşun rengi için: 1 açık, 0 kapalı, -1 Voicemeeter'a ulaşılamıyor
        public static int Durum(int no)
        {
            if (!Baglan()) return -1;
            if (izle == null)
            {
                izle = new System.Windows.Forms.Timer { Interval = 300 };
                izle.Tick += (o, e) =>
                {
                    if (degisti() == 0) return;
                    bool yeni = false;
                    foreach (var n in durum.Keys.ToList()) { bool a; if (Sor(n, out a) && a != durum[n]) { durum[n] = a; yeni = true; } }
                    if (yeni) VmixMotor.Surum++;
                };
                izle.Start();
            }
            bool acik;
            if (!durum.TryGetValue(no, out acik)) { degisti(); if (!Sor(no, out acik)) return -1; durum[no] = acik; }
            return acik ? 1 : 0;
        }

        static bool Uygula(int no, float deger, int kip)
        {
            if (yaz(no - 1, deger, kip) != 0) return false;
            durum[no] = deger > 0.5f; return true;
        }

        public static bool Sec(int no, IEnumerable<int> digerleri)
        {
            if (!Baglan()) return false;
            degisti(); bool acik; if (!Sor(no, out acik)) return false;
            if (acik) yaz(no - 1, 0, YalnizDurum);   // zaten yanıyorsa komutu yeniden çalışsın
            if (!Uygula(no, 1, Bas)) return false;
            foreach (var n in digerleri) Uygula(n, 0, YalnizDurum);
            return true;
        }

        public static bool Degistir(int no)
        {
            if (!Baglan()) return false;
            degisti(); bool acik; return Sor(no, out acik) && Uygula(no, acik ? 0 : 1, Bas);
        }

        // ---- Macro Buttons dosyası: düğmelerin adı ve resimleri (API bunları vermiyor) ----
        public class Dugme { public int No; public string Ad = "", Resim = "", ResimAcik = ""; }
        static List<Dugme> dugmeler = new List<Dugme>();
        static string okunan = ""; static DateTime bakildi;

        // Dosyayı ayrıştırır. Voicemeeter "&" gibi karakterleri kaçışsız yazdığı için XML okuyucu kullanılmaz.
        public static List<Dugme> Coz(string metin)
        {
            var l = new List<Dugme>();
            foreach (Match m in Regex.Matches(metin, @"<MacroButton\s+index='(\d+)'.*?</MacroButton>", RegexOptions.Singleline))
            {
                Func<string, string> al = ad => System.Net.WebUtility.HtmlDecode(Regex.Match(m.Value, "<" + ad + ">(.*?)</" + ad + ">", RegexOptions.Singleline).Groups[1].Value.Trim());
                var d = new Dugme { No = int.Parse(m.Groups[1].Value), Ad = (al("MB_Name") + " " + al("MB_Subname")).Trim(), Resim = al("MB_Bmpfilename"), ResimAcik = al("MB_Bmpfilename_on") };
                if (d.Ad == "" && d.Resim != "")   // adsız düğme: resim dosyasının adından
                    d.Ad = Regex.Replace(d.Resim.Substring(d.Resim.LastIndexOfAny(new[] { '\\', '/' }) + 1), @"(?i)([-_ ](yesil|yeşil|kirmizi|kırmızı|green|red|on|off))?\.[a-z]+$", "").Replace('-', ' ').Replace('_', ' ');
                if (d.Ad != "" || d.Resim != "" || al("MB_OnRequest") != "") l.Add(d);
            }
            return l;
        }

        static string Bul()
        {
            var adaylar = new List<FileInfo>();
            foreach (var k in new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Voicemeeter"), Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) })
                try
                {
                    foreach (var f in new DirectoryInfo(k).GetFiles("*.xml"))
                        using (var o = new StreamReader(f.FullName))
                        {
                            var bas = new char[300]; int n = o.ReadBlock(bas, 0, bas.Length);
                            if (new string(bas, 0, n).Contains("VBAudioVoicemeeterMacroButtonMap")) adaylar.Add(f);
                        }
                }
                catch { }
            var sec = adaylar.OrderByDescending(f => f.Name.IndexOf("MacroButton", StringComparison.OrdinalIgnoreCase) >= 0).ThenByDescending(f => f.LastWriteTimeUtc).FirstOrDefault();
            return sec == null ? "" : sec.FullName;
        }

        // Birkaç saniyede bir bakar; dosya değiştiyse yeniden okur
        public static List<Dugme> Dugmeler(string secilen)
        {
            var simdi = DateTime.UtcNow;
            if ((simdi - bakildi).TotalSeconds < 3 && (string.IsNullOrEmpty(secilen) || okunan.StartsWith(secilen + "|"))) return dugmeler;
            bakildi = simdi;
            try
            {
                var yol = !string.IsNullOrEmpty(secilen) && File.Exists(secilen) ? secilen : Bul();
                var imza = yol == "" ? "" : yol + "|" + File.GetLastWriteTimeUtc(yol).Ticks;
                if (imza != okunan) { dugmeler = yol == "" ? new List<Dugme>() : Coz(File.ReadAllText(yol)); okunan = imza; }
            }
            catch { }
            return dugmeler;
        }

        public static void Ikon(Graphics g, RectangleF r, float k)
        {
            float x = r.X + r.Width / 2, y = r.Y + 62 * k;
            using (var p = new Pen(Color.White, Math.Max(1f, 6 * k))) using (var f = new SolidBrush(Color.White))
            {
                g.DrawArc(p, x - 25 * k, y - 27 * k, 50 * k, 54 * k, 180, 180);
                g.FillRectangle(f, x - 29 * k, y - 2 * k, 13 * k, 27 * k);
                g.FillRectangle(f, x + 16 * k, y - 2 * k, 13 * k, 27 * k);
            }
        }
    }

    // Ses efekti: DirectShow ile seçilen ses cihazından çalar (mp3, wav…). Çalarken tekrar basınca durur.
    static class Efekt
    {
        [ComImport, Guid("56a86895-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IBaseFilter { }
        [ComImport, Guid("56a868a9-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IGraphBuilder
        {
            [PreserveSig] int AddFilter(IBaseFilter f, [MarshalAs(UnmanagedType.LPWStr)] string ad);
            void b1(); void b2(); void b3(); void b4(); void b5(); void b6(); void b7();   // kullanılmayan IFilterGraph yöntemleri
            void c1(); void c2();                                                          // Connect, Render
            [PreserveSig] int RenderFile([MarshalAs(UnmanagedType.LPWStr)] string dosya, [MarshalAs(UnmanagedType.LPWStr)] string liste);
        }
        [ComImport, Guid("56a868b1-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        interface IMediaControl { [PreserveSig] int Run(); [PreserveSig] int Pause(); [PreserveSig] int Stop(); }
        [ComImport, Guid("56a868b6-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        interface IMediaEvent
        {
            [PreserveSig] int GetEventHandle(out IntPtr h); [PreserveSig] int GetEvent(out int kod, out IntPtr p1, out IntPtr p2, int ms);
            [PreserveSig] int WaitForCompletion(int ms, out int kod);
        }
        [ComImport, Guid("56a868b3-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        interface IBasicAudio { [PreserveSig] int put_Volume(int v); }
        [ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ICreateDevEnum { [PreserveSig] int CreateClassEnumerator(ref Guid sinif, out System.Runtime.InteropServices.ComTypes.IEnumMoniker e, int bayrak); }
        [ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyBag { [PreserveSig] int Read([MarshalAs(UnmanagedType.LPWStr)] string ad, [MarshalAs(UnmanagedType.Struct)] out object deger, IntPtr log); }

        const string OnEk = "DirectSound: ";
        static readonly Dictionary<string, object> calan = new Dictionary<string, object>();   // dosya → filtre grafiği
        static System.Windows.Forms.Timer izle;

        static object Yeni(string clsid) { return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(clsid))); }

        // Ses çıkışları: (görünen ad, filtre)
        static IEnumerable<KeyValuePair<string, System.Runtime.InteropServices.ComTypes.IMoniker>> Cihazlar()
        {
            var liste = new List<KeyValuePair<string, System.Runtime.InteropServices.ComTypes.IMoniker>>();
            try
            {
                var de = (ICreateDevEnum)Yeni("62BE5D10-60EB-11d0-BD3B-00A0C911CE86");
                var sinif = new Guid("E0F158E1-CB04-11d0-BD4E-00A0C911CE86"); System.Runtime.InteropServices.ComTypes.IEnumMoniker e;
                if (de.CreateClassEnumerator(ref sinif, out e, 0) != 0 || e == null) return liste;
                var m = new System.Runtime.InteropServices.ComTypes.IMoniker[1];
                while (e.Next(1, m, IntPtr.Zero) == 0)
                {
                    var iid = new Guid("55272A00-42CB-11CE-8135-00AA004BB851"); object torba; m[0].BindToStorage(null, null, ref iid, out torba);
                    object ad; if (((IPropertyBag)torba).Read("FriendlyName", out ad, IntPtr.Zero) == 0 && ((string)ad).StartsWith(OnEk)) liste.Add(new KeyValuePair<string, System.Runtime.InteropServices.ComTypes.IMoniker>(((string)ad).Substring(OnEk.Length), m[0]));
                }
            }
            catch { }
            return liste;
        }
        public static List<string> CikisAdlari() { return Cihazlar().Select(c => c.Key).ToList(); }

        public static bool Caliyor(string dosya) { return calan.ContainsKey(dosya ?? ""); }
        public static bool CalDurdur(string dosya, string cikis, int ses)
        {
            if (Caliyor(dosya)) { Durdur(dosya); return true; }
            if (string.IsNullOrEmpty(dosya) || !File.Exists(dosya)) return false;
            try
            {
                var g = (IGraphBuilder)Yeni("e436ebb3-524f-11ce-9f53-0020af0ba770");
                if (!string.IsNullOrEmpty(cikis))
                {
                    var c = Cihazlar().Where(x => x.Key == cikis).ToList();
                    if (c.Count == 0) return false;   // seçilen çıkış yoksa başka yerden çalma
                    var iid = new Guid("56a86895-0ad4-11ce-b03a-0020af0ba770"); object filtre; c[0].Value.BindToObject(null, null, ref iid, out filtre);
                    g.AddFilter((IBaseFilter)filtre, "cikis");
                }
                if (g.RenderFile(dosya, null) < 0) return false;
                ((IBasicAudio)g).put_Volume(ses >= 100 ? 0 : ses <= 0 ? -10000 : (int)(2000 * Math.Log10(ses / 100.0)));
                if (((IMediaControl)g).Run() < 0) return false;
                calan[dosya] = g;
                if (izle == null)
                {
                    izle = new System.Windows.Forms.Timer { Interval = 200 };
                    izle.Tick += (o, e) =>
                    {
                        foreach (var d in calan.Keys.ToList()) { int kod; if (((IMediaEvent)calan[d]).WaitForCompletion(0, out kod) == 0) Durdur(d); }
                        if (calan.Count == 0) izle.Stop();
                    };
                }
                izle.Start();
                return true;
            }
            catch { return false; }
        }
        static void Durdur(string dosya)
        {
            object g; if (!calan.TryGetValue(dosya, out g)) return;
            calan.Remove(dosya);
            try { ((IMediaControl)g).Stop(); Marshal.ReleaseComObject(g); } catch { }
            VmixMotor.Surum++;
        }

        public static void Ikon(Graphics gr, RectangleF r, float k)
        {
            float x = r.X + r.Width / 2 - 8 * k, y = r.Y + 62 * k;
            using (var f = new SolidBrush(Color.White)) using (var p = new Pen(Color.White, Math.Max(1f, 5 * k)))
            {
                gr.FillPolygon(f, new[] { new PointF(x - 24 * k, y - 11 * k), new PointF(x - 12 * k, y - 11 * k), new PointF(x + 4 * k, y - 27 * k), new PointF(x + 4 * k, y + 27 * k), new PointF(x - 12 * k, y + 11 * k), new PointF(x - 24 * k, y + 11 * k) });
                foreach (var d in new[] { 16 * k, 29 * k }) gr.DrawArc(p, x + 4 * k - d, y - d, 2 * d, 2 * d, -40, 80);
            }
        }
    }

    // Tuşların çizildiği alan. Ayar = true ise tıklama tuşu çalıştırmaz, seçer.
    class TusIzgara : Control
    {
        public Func<TusAyar> Al; public bool Ayar, Pencere; public string Secili = "0,0"; public Action SecimDegisti;   // Pencere: tuş penceresindeki görünüş
        string uzerinde = "", basili = "";
        static Bitmap ikonlar; static bool ikonBakildi;
        static readonly string[] IkonSira = { "cut", "fade", "merge", "wipe", "wipereverse", "verticalwipe", "verticalwipereverse", "slide", "slidereverse", "verticalslide", "verticalslidereverse",
            "fly", "flyrotate", "zoom", "crosszoom", "cube", "cubezoom", "barndoor", "stinger1", "stinger2", "stinger3", "stinger4" };
        const int IkonBoy = 144;

        public TusIzgara()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick | ControlStyles.Selectable, false);
            Tag = "sabit";
        }

        RectangleF Hucre(int r, int c)
        {
            var a = Al(); var satirlar = GorunenSatirlar(a, Ayar); int sira = satirlar.IndexOf(r), n = satirlar.Count, su = GorunenSutun(a, Ayar); if (sira < 0 || c >= su) return RectangleF.Empty;
            float o = Ara, kn = Ayar ? 0.06f : Kenar, boy = Math.Min(Width / (su + o * (su - 1) + 2 * kn), Height / (n + o * (n - 1) + 2 * kn));
            float x = (Width - boy * (su + o * (su - 1))) / 2, y = (Height - boy * (n + o * (n - 1))) / 2;
            if (a.Kaplananlar().ContainsKey(TusAyar.Yer(r, c))) return RectangleF.Empty;   // liste tuşunun altında
            int en = 1, yuk = 1; if (TusAyar.ListeMi(a.Al(TusAyar.Yer(r, c)))) a.Alan(r, c, out en, out yuk);
            return new RectangleF(x + c * boy * (1 + o), y + sira * boy * (1 + o), boy * (en + o * (en - 1)), boy * (yuk + o * (yuk - 1)));
        }
        // Tuş penceresinde "Boş tuşları gizle" açıkken hiç tuşu olmayan satır yer tutmaz: pencere sayfaya göre kısalır, uzar
        public static List<int> GorunenSatirlar(TusAyar a, bool ayar)
        {
            var l = new List<int>();
            for (int r = 0; r < a.Satir; r++)
            {
                bool dolu = ayar || !a.BosGizle; var ortulu = dolu ? null : a.Kaplananlar();
                for (int c = 0; !dolu && c < a.Sutun; c++) { var t = a.Al(TusAyar.Yer(r, c)); dolu = t != null && t.Tur != "" || ortulu.ContainsKey(TusAyar.Yer(r, c)); }
                if (dolu) l.Add(r);
            }
            if (l.Count == 0) l.Add(0);   // bomboş sayfada tek satırlık yer kalır
            return l;
        }
        // Sütunlar da öyle: sağdaki boş sütunlar yer tutmaz, pencere sağdan daralır
        public static int GorunenSutun(TusAyar a, bool ayar)
        {
            if (ayar || !a.BosGizle) return a.Sutun;
            var ortulu = a.Kaplananlar();
            for (int c = a.Sutun - 1; c > 0; c--)
                for (int r = 0; r < a.Satir; r++) { var t = a.Al(TusAyar.Yer(r, c)); if (t != null && t.Tur != "" || ortulu.ContainsKey(TusAyar.Yer(r, c))) return c + 1; }
            return 1;
        }
        // Virtual Stream Deck'in ölçüleri: 104 piksellik tuşta ara 22, kenar 28, halka 4, köşe 22
        public const float Ara = 22 / 104f, Kenar = 28 / 104f, Halka = 4 / 104f, Kose = 22 / 104f;
        public Action Yansit;   // ayrı pencerede: çizimi pencere yapar
        void Tazele() { if (Yansit != null) Yansit(); else Invalidate(); }
        public Action Kullanildi;
        public string GorunenKamera = "";

        public string Neresi(Point p)
        {
            var a = Al();
            for (int r = 0; r < a.Satir; r++) for (int c = 0; c < a.Sutun; c++) if (Hucre(r, c).Contains(p)) return TusAyar.Yer(r, c);
            return "";
        }

        // v1.14: çoklu seçim, kopyala / kes / yapıştır (yalnız ayar ızgarasında). Ctrl: tek tek, Shift: seçili tuştan tıklanana kadar olan blok.
        readonly HashSet<string> cok = new HashSet<string>();
        Dictionary<string, VmixTus> secimSayfasi;   // seçimin yapıldığı sayfa
        class PanoTus { public int R, C; public string Yer; public VmixTus T; }
        List<PanoTus> pano; Dictionary<string, VmixTus> kesilen;   // kesilen: tuşlar yapıştırılana kadar yerinde durur
        bool hedefSecildi;   // yapıştırılacak yer tıklandı mı; tıklanmadıysa tuşlar geldikleri yerlere yapışır
        public Func<string, bool> Onay;
        public Action<string> Bildir;
        bool Dolu(string y) { var t = Al().Al(y); return t != null && t.Tur != ""; }
        void SayfaBak() { if (secimSayfasi == Al().T) return; secimSayfasi = Al().T; cok.Clear(); hedefSecildi = false; }
        static int[] Coz(string y) { var p = y.Split(','); return new[] { int.Parse(p[0]), int.Parse(p[1]) }; }
        public List<string> SeciliYerler()
        {
            SayfaBak();
            var l = cok.Count > 0 ? cok.ToList() : new List<string> { Secili };
            return l.Where(Dolu).OrderBy(y => Coz(y)[0]).ThenBy(y => Coz(y)[1]).ToList();
        }
        public int SecimSayisi { get { SayfaBak(); return cok.Count; } }
        public void Sec(string y, Keys tus)
        {
            SayfaBak();
            if ((tus & Keys.Shift) != 0)
            {
                int[] a = Coz(Secili), b = Coz(y);
                if ((tus & Keys.Control) == 0) cok.Clear();
                for (int r = Math.Min(a[0], b[0]); r <= Math.Max(a[0], b[0]); r++)
                    for (int c = Math.Min(a[1], b[1]); c <= Math.Max(a[1], b[1]); c++) if (Dolu(TusAyar.Yer(r, c))) cok.Add(TusAyar.Yer(r, c));
            }
            else if ((tus & Keys.Control) != 0)
            {
                if (cok.Count == 0 && Dolu(Secili)) cok.Add(Secili);
                if (cok.Remove(y)) Secili = cok.FirstOrDefault() ?? y;
                else { Secili = y; if (Dolu(y)) cok.Add(y); }
            }
            else { cok.Clear(); Secili = y; hedefSecildi = true; }
            Tazele(); if (SecimDegisti != null) SecimDegisti();
        }
        public void Kopyala(bool kes)
        {
            var l = SeciliYerler(); if (l.Count == 0) return;
            int r0 = l.Min(y => Coz(y)[0]), c0 = l.Min(y => Coz(y)[1]);
            pano = l.Select(y => new PanoTus { Yer = y, R = Coz(y)[0] - r0, C = Coz(y)[1] - c0, T = kes ? Al().T[y] : Al().T[y].Kopya() }).ToList();
            kesilen = kes ? Al().T : null; hedefSecildi = false; Tazele();
        }
        public bool Yapistir()
        {
            SayfaBak(); if (pano == null) return false;
            var a = Al(); var sayfa = a.T;
            // Tıklanan tuştan başlar (kenardan taşacaksa içeri kayar); tıklanmadıysa eski yerleri
            var bas = hedefSecildi ? Coz(Secili) : new[] { Coz(pano[0].Yer)[0] - pano[0].R, Coz(pano[0].Yer)[1] - pano[0].C };
            int r0 = Math.Max(0, Math.Min(bas[0], a.Satir - 1 - pano.Max(x => x.R))), c0 = Math.Max(0, Math.Min(bas[1], a.Sutun - 1 - pano.Max(x => x.C)));
            var hedef = pano.Select(x => new { x, yer = TusAyar.Yer(r0 + x.R, c0 + x.C) }).Where(h => r0 + h.x.R < a.Satir && c0 + h.x.C < a.Sutun).ToList();
            // Home Assistant tuşları yalnız kendi sayfasında, o sayfada da yalnız onlar
            bool ev = a.EvSayfasi; int olmaz = hedef.RemoveAll(h => !TusAyar.Sigar(h.x.T, ev));
            if (olmaz > 0 && Bildir != null) Bildir(ev ? Dil.T("Bu sayfaya yalnız Home Assistant tuşları konur.", "Only Home Assistant buttons go on this page.", "Auf diese Seite kommen nur Home-Assistant-Tasten.")
                : Dil.T("Home Assistant tuşları yalnız Home Assistant sayfasına konur.", "Home Assistant buttons go only on the Home Assistant page.", "Home-Assistant-Tasten kommen nur auf die Home-Assistant-Seite."));
            if (hedef.Count == 0) return false;
            var tasinan = kesilen == null ? new List<PanoTus>() : hedef.Select(h => h.x).Where(x => { VmixTus t; return kesilen.TryGetValue(x.Yer, out t) && t == x.T; }).ToList();
            int ustune = hedef.Count(h => Dolu(h.yer) && !(kesilen == sayfa && tasinan.Any(x => x.Yer == h.yer)) && !(kesilen == null && sayfa[h.yer] == h.x.T));
            if (ustune > 0 && Onay != null && !Onay(ustune + Dil.T(" dolu tuşun üstüne yazılsın mı?", " buttons will be overwritten. Continue?", " belegte Tasten überschreiben?"))) return false;
            foreach (var x in tasinan) kesilen.Remove(x.Yer);
            foreach (var h in hedef) sayfa[h.yer] = h.x.T.Kopya();
            if (kesilen != null && olmaz == 0) { foreach (var h in hedef) { h.x.Yer = h.yer; h.x.T = sayfa[h.yer].Kopya(); } kesilen = null; }   // ikinci yapıştırma kopyadır (yapıştırılamayan kalmışsa kesme sürer)
            cok.Clear(); foreach (var h in hedef) cok.Add(h.yer);
            if (hedef.Count > 0) Secili = hedef[0].yer;
            hedefSecildi = false; Tazele(); if (SecimDegisti != null) SecimDegisti(); if (Tasindi != null) Tasindi();
            return true;
        }
        public bool SeciliSil()
        {
            var l = SeciliYerler(); if (l.Count == 0) return false;
            if (l.Count > 1 && Onay != null && !Onay(l.Count + Dil.T(" tuş silinsin mi?", " buttons will be deleted. Continue?", " Tasten löschen?"))) return false;
            foreach (var y in l) Al().T.Remove(y);
            cok.Clear(); Tazele(); if (SecimDegisti != null) SecimDegisti(); if (Tasindi != null) Tasindi();
            return true;
        }
        ContextMenuStrip secimMenu;
        void SecimMenusu(Point p)
        {
            string y = Neresi(p); if (y == "") return;
            SayfaBak(); if (y != Secili && !cok.Contains(y)) Sec(y, Keys.None); else if (!cok.Contains(y)) hedefSecildi = true;
            if (secimMenu != null) secimMenu.Dispose();
            secimMenu = new ContextMenuStrip();
            Action<string, string, bool, Action> ekle = (ad, tus, acik, is_) => secimMenu.Items.Add(new ToolStripMenuItem(ad, null, (o, e) => is_()) { ShortcutKeyDisplayString = tus, Enabled = acik });
            bool var_ = SeciliYerler().Count > 0;
            ekle(Dil.T("Kopyala", "Copy", "Kopieren"), "Ctrl+C", var_, () => Kopyala(false));
            ekle(Dil.T("Kes", "Cut", "Ausschneiden"), "Ctrl+X", var_, () => Kopyala(true));
            ekle(Dil.T("Yapıştır", "Paste", "Einfügen"), "Ctrl+V", pano != null, () => { hedefSecildi = true; Secili = y; Yapistir(); });
            ekle(Dil.T("Sil", "Delete", "Löschen"), "Del", var_, () => SeciliSil());
            secimMenu.Show(this, p);
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (Ayar && e.Button == MouseButtons.Right) SecimMenusu(e.Location); else FareBas(e); }
        public void FareBas(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            string y = Neresi(e.Location); if (y == "") return;
            if (Ayar)
            {
                var ana = FindForm(); if (ana != null) ana.ActiveControl = null;
                var tus = ModifierKeys & (Keys.Control | Keys.Shift);
                Sec(y, tus); surukle = tus == Keys.None && Dolu(y) ? y : ""; suruBas = e.Location; return;
            }
            var t = Al().Al(y); var iki = VmixMotor.Ikincisi(t); if (t == null || t.Tur == "" || Basilmaz(t) && iki == null) return;
            basili = y; kisaYer = "";
            if (VmixMotor.BasiliIster(t)) { TutmaBasla(y, t); Tazele(); return; }
            bekleyen = Basilmaz(t) ? null : t;   // tuş fare bırakılınca çalışır: o arada sürüklenirse pencere taşınır
            if (t.Tur == "cihaz" && t.Giris != "" || iki != null) TutmaBasla(y, t);   // erken bırakılırsa ilk görev; 1 saniye tutulursa susturulur ya da ikinci görev çalışır
            Tazele();
        }
        VmixTus bekleyen;
        public void Tikla()
        {
            var t = bekleyen; bekleyen = null; if (t == null || basili == "" || Al().Al(basili) != t) return;
            if (!AnaForm.Demo) VmixMotor.Bas(basili, t);
            if (Kullanildi != null && t.Tur != "sayfa" && !(t.Tur == "ha" && HomeAssistant.Kamera(t.Giris))) Kullanildi();   // sayfa değiştirince ve kamera açınca pencere gizlenmesin
        }
        // sürükleme başladı: basılan tuş çalışmaz, basılı tutma sayacı durur
        public void FareIptal()
        {
            bekleyen = null; if (tutYer == "" && basili == "") return;
            TutmaBitir(); basili = ""; Tazele();
        }
        static bool Basilmaz(VmixTus t) { return Sistem.YalnizLogo(t) || t != null && (t.Tur == "sensor" || t.Tur == "ha" && t.Gecis == "gosterge"); }   // yalnız gösterir
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && surukle != "") { Tasi(surukle, Neresi(e.Location)); surukle = ""; Cursor = Cursors.Hand; }
            FareBirak();
        }

        // Ayar sekmesinde sürükle-bırak: boş yere taşır, dolu tuşla yer değiştirir
        string surukle = ""; Point suruBas;
        public Action Tasindi, SureDegisti;
        // Açık tuş penceresinde geçiş tuşunun üstünde tekerlek: süre ±100 ms
        public void Tekerlek(Point p, int delta)
        {
            string y = Neresi(p); if (y == "" || delta == 0 || Ayar) return;
            var t = Al().Al(y); if (t == null) return;
            int ms = VmixMotor.GecisSuresi(t, VmixMotor.Son); if (ms == 0 && (t.Tur != "islev" || t.Gecis == "cut" || t.Gecis == "stinger")) return;
            if (ms == 0) ms = 1000;
            t.Sure = Math.Max(100, Math.Min(60000, ms + (delta > 0 ? 100 : -100))); Tazele();
            if (SureDegisti != null) SureDegisti();
        }
        public void Tasi(string kaynak, string hedef)
        {
            var T = Al().T;
            if (hedef == "" || hedef == kaynak || !T.ContainsKey(kaynak)) return;
            VmixTus a = T[kaynak], b; bool dolu = T.TryGetValue(hedef, out b) && b.Tur != "";
            T[hedef] = a; if (dolu) T[kaynak] = b; else T.Remove(kaynak);
            Secili = hedef; cok.Clear(); Tazele();
            if (SecimDegisti != null) SecimDegisti();
            if (Tasindi != null) Tasindi();
        }

        public void FareBirak()
        {
            if (tutYer != "") { kisaYer = tutYer; kisaBitis = DateTime.UtcNow.AddSeconds(1.5); TutmaBitir(); Sonra(1600); }
            if (basili != "") { basili = ""; Tazele(); }
        }

        const int TutmaMs = 1000;
        string tutYer = "", kisaYer = ""; DateTime tutBas, kisaBitis; System.Windows.Forms.Timer tutZaman;
        void TutmaBasla(string y, VmixTus t)
        {
            TutmaBitir(); tutYer = y; tutBas = DateTime.UtcNow;
            var gorev = VmixMotor.Ikincisi(t) ?? t;
            bool durdur = VmixMotor.Durdurulur(gorev, VmixMotor.Son);   // basıldığı andaki durum: tutarken değişse de tersine dönmez
            tutZaman = new System.Windows.Forms.Timer { Interval = 40 };
            tutZaman.Tick += (o, e) =>
            {
                if ((Control.MouseButtons & MouseButtons.Left) == 0) { FareBirak(); return; }   // bırakma olayı kaçtıysa durdurma
                if ((DateTime.UtcNow - tutBas).TotalMilliseconds >= TutmaMs)
                {
                    TutmaBitir(); basili = ""; bekleyen = null;
                    if (!AnaForm.Demo) { if (t.Tur == "cihaz" && gorev == t) SesCihazi.SessizDegistir(SesCihazi.Kimlik(t.Gecis == "cgiris", t.Giris, t.Ad)); else if (durdur) VmixMotor.Durdur(y, gorev); else VmixMotor.Bas(y, gorev); }
                    if (Kullanildi != null && gorev.Tur != "sayfa" && !(gorev.Tur == "ha" && HomeAssistant.Kamera(gorev.Giris))) Kullanildi();
                }
                Tazele();
            };
            tutZaman.Start();
        }
        void TutmaBitir() { tutYer = ""; if (tutZaman != null) { tutZaman.Dispose(); tutZaman = null; } }
        void Sonra(int ms)
        {
            var z = new System.Windows.Forms.Timer { Interval = ms };
            z.Tick += (o, e) => { z.Dispose(); if (!IsDisposed) Tazele(); };
            z.Start();
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); FareOynat(e); }
        public void FareOynat(MouseEventArgs e) { string y = Neresi(e.Location); if (!Ayar && y != "" && Basilmaz(Al().Al(y)) && VmixMotor.Ikincisi(Al().Al(y)) == null) y = ""; Cursor = surukle != "" && (Math.Abs(e.X - suruBas.X) > 6 || Math.Abs(e.Y - suruBas.Y) > 6) ? Cursors.SizeAll : y == "" ? (Ayar ? Cursors.Default : Cursors.SizeAll) : Cursors.Hand; if (y != uzerinde) { uzerinde = y; Tazele(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); FareCik(); }
        public void FareCik() { if (uzerinde != "") { uzerinde = ""; Tazele(); } }

        static void KameraIkonu(Graphics g, RectangleF r, float k)
        {
            using (var p = new Pen(Color.White, 7 * k) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round })
            {
                g.DrawRectangle(p, r.X + 40 * k, r.Y + 56 * k, 46 * k, 36 * k);
                g.DrawPolygon(p, new[] { new PointF(r.X + 86 * k, r.Y + 68 * k), new PointF(r.X + 106 * k, r.Y + 56 * k), new PointF(r.X + 106 * k, r.Y + 92 * k), new PointF(r.X + 86 * k, r.Y + 80 * k) });
            }
        }

        static void EvIkonu(Graphics g, RectangleF r, float k)
        {
            using (var p = new Pen(Color.White, 7 * k) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round, StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
            {
                Func<float, float, PointF> n = (x, y) => new PointF(r.X + x * k, r.Y + y * k);
                g.DrawLines(p, new[] { n(42, 70), n(72, 42), n(102, 70) });
                g.DrawLines(p, new[] { n(51, 66), n(51, 101), n(93, 101), n(93, 66) });
                g.DrawLines(p, new[] { n(65, 101), n(65, 82), n(79, 82), n(79, 101) });
            }
        }

        static bool IkonCiz(Graphics g, VmixTus t, RectangleF r)
        {
            if (!ikonBakildi)
            {
                ikonBakildi = true;
                try { var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("gecisler.png"); if (s != null) ikonlar = new Bitmap(s); } catch { }
            }
            int i = Array.IndexOf(IkonSira, t.Gecis == "stinger" ? "stinger" + Math.Min(4, t.No) : t.Gecis);
            if (ikonlar == null || i < 0) return false;
            g.DrawImage(ikonlar, r, new RectangleF(i * IkonBoy + 0.5f, 0.5f, IkonBoy - 1, IkonBoy - 1), GraphicsUnit.Pixel);
            return true;
        }

        public static string OnizlemeKanali(VmixMotor.Durum s)
        {
            return s.D == null ? null : s.D.Where(g => g.Value.Onizlemede && g.Value.Goruntu && g.Key.StartsWith("giris:")).Select(g => g.Key).FirstOrDefault();
        }

        protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(ColorTranslator.FromHtml(Al().Zemin)); Ciz(e.Graphics); }

        public void Ciz(Graphics g)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            var a = Al(); var s = VmixMotor.Son;
            if (Ayar) SayfaBak();
            for (int r = 0; r < a.Satir; r++) for (int c = 0; c < a.Sutun; c++)
            {
                var h = Hucre(r, c); if (h.IsEmpty) continue;
                string y = TusAyar.Yer(r, c); TusCiz(g, a, s, y, h);
                if (Ayar && kesilen == a.T && pano.Any(x => x.Yer == y && a.Al(y) == x.T))   // kesilen tuş soluk görünür
                    using (var yl = Yuvarlak(h, h.Width * Kose)) using (var f = new SolidBrush(Color.FromArgb(150, ColorTranslator.FromHtml(a.Zemin)))) g.FillPath(f, yl);
            }
        }

        public static System.Drawing.Drawing2D.GraphicsPath Yuvarlak(RectangleF r, float y)
        {
            var p = new System.Drawing.Drawing2D.GraphicsPath(); float d = y * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure();
            return p;
        }

        static readonly Color TusZemini = Color.FromArgb(29, 34, 44);
        static Color BosZemini(TusAyar a) { return a.ArkaPlan && ColorTranslator.FromHtml(a.PencereZemini).GetBrightness() > 0.5f ? Color.FromArgb(18, Color.Black) : Color.FromArgb(10, Color.White); }

        // Sensör tuşu: tek değer (üstte ad, ortada büyük değer) ya da alt alta liste
        void SensorCiz(Graphics g, VmixTus t, RectangleF dis, float tus, bool secili)
        {
            bool liste = t.Gecis == "liste";
            float h = Math.Max(1f, tus * Halka), k = (tus - 2 * h) / 144f; var r = RectangleF.Inflate(dis, -h, -h);
            var idler = Sensorler.Idler(t); var renkler = Sensorler.Ham(t).Select(Sensorler.Renk).ToArray(); var adlar = Sensorler.Ham(t).Select(Sensorler.Etiket).ToArray(); var ad = t.Yazi.Trim() == Sistem.AdYok ? "" : t.Yazi.Trim();
            for (int i = 0; i < idler.Length; i++) renkler[i] = Sensorler.SicaklikRengi(Sensorler.Bul(idler[i]), renkler[i]);
            using (var yol = Yuvarlak(r, Math.Min(tus * Kose, r.Height / 2) - h))
            {
                using (var f = new SolidBrush(Pencere ? TusZemini : Color.FromArgb(24, 26, 32))) g.FillPath(f, yol);
                var eski = g.Save(); g.SetClip(yol, System.Drawing.Drawing2D.CombineMode.Intersect);
                using (var gri = new SolidBrush(Color.FromArgb(175, 182, 194)))
                using (var turuncu = new SolidBrush(Color.FromArgb(255, 170, 70)))
                using (var orta = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
                {
                    Func<float, Font> yazi = px => new Font("Arial", Math.Max(6f, px), FontStyle.Bold, GraphicsUnit.Pixel);
                    Action<string, Brush, RectangleF, float, StringAlignment> yaz = (m, firca, alan, px, hiza) =>
                    {
                        using (var f0 = yazi(px))
                        {
                            float w = g.MeasureString(m, f0).Width;
                            using (var f = yazi(w > alan.Width ? px * alan.Width / w : px)) { orta.Alignment = hiza; g.DrawString(m, f, firca, alan, orta); }
                        }
                    };
                    if (idler.Length == 0) yaz(Dil.T("Değer seç", "Choose value", "Wert wählen"), turuncu, r, 22 * k, StringAlignment.Center);
                    else if (t.Gecis == "buyuk" || !liste && t.Yazi == Sistem.AdYok)   // v3.10: ad yazılmaz, değer tuşu doldurur
                    {
                        var v = Sensorler.Bul(idler[0]); string deger = v != null ? v.Yazi : "—", alt = v != null ? v.Birim : "";
                        if (v != null && v.Id == "D:tarih") { alt = deger.Substring(6); deger = deger.Substring(0, 5); }   // gün.ay büyük, yıl altta
                        bool birim = alt != "";
                        using (var fr = new SolidBrush(v != null ? renkler[0] : turuncu.Color))
                        {
                            yaz(deger, fr, new RectangleF(r.X + 2 * k, r.Y + 2 * k, r.Width - 4 * k, r.Height - (birim ? 34 : 4) * k), 96 * k, StringAlignment.Center);
                            if (birim) yaz(alt, fr, new RectangleF(r.X, r.Bottom - 38 * k, r.Width, 32 * k), 24 * k, StringAlignment.Center);
                        }
                    }
                    else if (!liste)
                    {
                        var v = Sensorler.Bul(idler[0]);
                        using (var fa = new SolidBrush(renkler[0].ToArgb() == Color.White.ToArgb() ? gri.Color : renkler[0])) yaz(ad != "" ? ad : adlar[0] != "" ? adlar[0] : v != null ? v.Kutuda : "…", fa, new RectangleF(r.X + 6 * k, r.Y + 6 * k, r.Width - 12 * k, 34 * k), 24 * k, StringAlignment.Center);
                        if (v == null) yaz("—", turuncu, new RectangleF(r.X, r.Y + 46 * k, r.Width, 60 * k), 26 * k, StringAlignment.Center);
                        else
                        {
                            using (var fr = new SolidBrush(renkler[0]))
                            {
                                yaz(v.Yazi, fr, new RectangleF(r.X + 4 * k, r.Y + 40 * k, r.Width - 8 * k, 68 * k), 58 * k, StringAlignment.Center);
                                if (v.Birim != "") yaz(v.Birim, fr, new RectangleF(r.X, r.Y + 106 * k, r.Width, 32 * k), 24 * k, StringAlignment.Center);   // birim değerle aynı renkte
                            }
                        }
                    }
                    else
                    {
                        float kenar = 10 * k, bas = ad != "" ? Math.Min(32 * k, r.Height / (idler.Length + 1)) : 0;
                        if (bas > 0) yaz(ad, Brushes.White, new RectangleF(r.X + kenar, r.Y + 4 * k, r.Width - 2 * kenar, bas), bas * 0.75f, StringAlignment.Center);
                        float satir = Math.Min(r.Width * 0.11f, (r.Height - bas - 2 * kenar) / idler.Length), y = r.Y + kenar + bas;   // yazı kutuyla büyür
                        for (int i = 0; i < idler.Length; i++)
                        {
                            var v = Sensorler.Bul(idler[i]);
                            var alan = new RectangleF(r.X + kenar, y, r.Width - 2 * kenar, satir);
                            string sol = adlar[i] != "" ? adlar[i] : v != null ? v.Kutuda : "…", sag = v != null ? v.Tam : "—";
                            float sagEn; using (var f = yazi(satir * 0.68f)) sagEn = Math.Min(alan.Width * 0.7f, g.MeasureString(sag, f).Width + 2);
                            using (var fa = new SolidBrush(renkler[i].ToArgb() == Color.White.ToArgb() ? gri.Color : renkler[i])) yaz(sol, fa, new RectangleF(alan.X, y, alan.Width - sagEn, satir), satir * 0.68f, StringAlignment.Near);
                            using (var fr = new SolidBrush(v != null ? renkler[i] : turuncu.Color)) yaz(sag, fr, new RectangleF(alan.Right - sagEn, y, sagEn, satir), satir * 0.68f, StringAlignment.Far);
                            y += satir;
                        }
                    }
                }
                g.Restore(eski);
                if (secili) using (var p = new Pen(Color.FromArgb(30, 144, 255), h * 2)) g.DrawPath(p, yol);
            }
        }

        // Eklentideki tuşların aynısı: üstte renkli şerit, ortada görüntü, altta isim; geçişlerde ikon (144 piksellik tuşa göre ölçülü)
        void TusCiz(Graphics g, TusAyar a, VmixMotor.Durum s, string yer, RectangleF r)
        {
            var t = a.Al(yer); bool bos = t == null || t.Tur == "", secili = Ayar && (Secili == yer || cok.Contains(yer));
            if (bos && !Ayar && a.BosGizle) return;
            if (!Ayar && Sistem.YalnizLogo(t))
            {
                var lg = TusLogo.Al(t.Ad); if (lg == null) return;   // çerçevesiz, zeminsiz: tuş gibi durmaz
                if (TusLogo.Kaplar(t.Ad))
                {
                    var es = g.Save(); using (var yl = Yuvarlak(r, r.Width * Kose)) g.SetClip(yl, System.Drawing.Drawing2D.CombineMode.Intersect);
                    TusLogo.KapakCiz(g, t.Ad, r, t.Boy); g.Restore(es); return;
                }
                var dis0 = r; bool tek = TusLogo.TekRenk(t.Ad); if (tek) r.Inflate(-r.Width * 0.06f, -r.Height * 0.06f);
                float lo = Math.Min(r.Width / lg.Width, r.Height / lg.Height);
                var ly = new RectangleF(r.X + (r.Width - lg.Width * lo) / 2, r.Y + (r.Height - lg.Height * lo) / 2, lg.Width * lo, lg.Height * lo);
                ly = TusLogo.Boyla(ly, t.Boy); var el = g.Save(); g.SetClip(dis0, System.Drawing.Drawing2D.CombineMode.Intersect);
                if (tek && a.ArkaPlan && ColorTranslator.FromHtml(a.Zemin).GetBrightness() > 0.5f) RenkliCiz(g, lg, ly, Color.FromArgb(45, 52, 62));
                else g.DrawImage(lg, ly);
                g.Restore(el); return;
            }
            if (!bos && t.Tur == "sensor") { int sen = 1, sboy = 1; if (TusAyar.ListeMi(t)) { var p = yer.Split(','); a.Alan(int.Parse(p[0]), int.Parse(p[1]), out sen, out sboy); } SensorCiz(g, t, r, r.Width / (sen + Ara * (sen - 1)), secili); return; }
            var dis = r; float h = Math.Max(1f, r.Width * Halka); r.Inflate(-h, -h);   // halka tuşun içinde
            float k = r.Width / 144f; Color serit = Color.FromArgb(90, 90, 96), kirmizi = Color.FromArgb(214, 32, 24);
            string ust = "", isim = "", simge = "", buyukYazi = "", birim = ""; int isaret = 0; bool degerTusu = false; bool cizgili = false; Color isimRenk = Color.White; Image resim = null; bool ikon = false, buyuk = false, logoResim = false, programSimge = false; Image kapak = null;
            Color zemin = bos && a.ArkaPlan && ColorTranslator.FromHtml(a.Zemin).GetBrightness() > 0.5f ? Color.FromArgb(205, 211, 219) : Color.Black;   // açık pencerede boş tuş da açık
            if (!bos && t.GirisIster)
            {
                bool birden; string b = VmixMotor.Bul(s, t.Giris, t.Ad, false, out birden); var v = b == null ? null : s.D[b];
                isim = v != null ? VmixMotor.Sade(v.Ad, v.CagriNo) : t.Giris == "" ? Dil.T("Giriş seç", "Choose input", "Eingang?") : s.D == null ? VmixMotor.Sade(t.Ad, null)
                    : birden ? Dil.T("Aynı isim", "Same name", "Gleicher Name") : Dil.T("Giriş yok", "No input", "Kein Eingang");
                if (v == null && s.D != null) isimRenk = Color.FromArgb(255, 170, 70);
                ust = t.Tur == "onizle" ? "PREVIEW" : t.Tur == "yayin" ? "PROGRAM" : t.Yazi.Trim() != "" ? t.Yazi.Trim() : "KEY " + t.No + (t.Tur == "keyon" ? " PVW" : "");
                if (t.Tur == "keyon" && v != null && v.KatmanOn.Contains(t.No.ToString())) { zemin = Color.FromArgb(27, 128, 56); }
                bool yayinda = VmixMotor.KeyYayinda(t, s); if (yayinda) { isim = Dil.T("YAYINDA", "ON AIR", "ON AIR"); isimRenk = Color.FromArgb(255, 90, 80); }
                if (t.Tur == "video")
                {
                    ust = t.Gecis == "oynat" ? Dil.T("OYNAT", "PLAY", "PLAY") : t.Gecis == "basa" ? Dil.T("BAŞA AL", "RESTART", "ANFANG") : Dil.T("DÖNGÜ", "LOOP", "LOOP");
                    if (t.Gecis == "oynat" && v != null && v.Sure > 0) { long kalan = Math.Max(0, v.Sure - v.Konum) / 1000; isim = "-" + (kalan / 60).ToString("00") + ":" + (kalan % 60).ToString("00"); if (v.Oynuyor) ust = Dil.T("DURAKLAT", "PAUSE", "PAUSE"); }
                }
                serit = zemin != Color.Black && t.Tur == "keyon" ? Color.FromArgb(90, 0, 0, 0) : t.Tur == "video" ? (v != null && (t.Gecis == "oynat" && v.Oynuyor || t.Gecis == "dongu" && v.Dongu) ? Color.FromArgb(27, 138, 56) : serit)
                    : t.Tur == "key" && v != null && v.Katman.Contains(t.No.ToString()) ? kirmizi : serit;   // Preview / Program seçili değilken gri
                // Preview tuşu yalnız yeşil (girişi Preview'deyken), Program tuşu yalnız kırmızı (girişi yayındayken)
                if (v != null && (t.Tur == "onizle" && v.Onizlemede || t.Tur == "yayin" && v.Yayinda)) { zemin = t.Tur == "yayin" ? Color.FromArgb(200, 36, 30) : Color.FromArgb(27, 128, 56); serit = Color.FromArgb(90, 0, 0, 0); }
                var kr = v != null && t.Resim > 0 ? VmixMotor.KareAl(b) : null;
                if (kr != null) { buyuk = t.Tur == "key" || t.Tur == "keyon"; resim = buyuk ? kr.Kirpik : kr.Tam; if (buyuk && resim != null && !VmixMotor.KeyYayinda(t, s)) isim = ""; }   // Key'de resim ne olduğunu zaten gösteriyor
            }
            else if (!bos && t.Tur == "sistem")
            {
                var sk = Sistem.Bul(t.Gecis); simge = sk[7];
                isim = t.Yazi.Trim() != "" ? t.Yazi.Trim() : Sistem.Etiket(t);
                var guncel = Sistem.AdliTur(t) ? Sistem.Guncel(t.Giris) : t.Giris;
                if (guncel != t.Giris && t.Yazi == Birakma.Ad(t.Giris)) isim = Birakma.Ad(guncel);   // kendiliğinden verilen ad sürümü izler
                if (Sistem.PencereMi(t.Gecis)) { isim = t.Yazi.Trim(); if (TusLogo.Al(t.Ad) == null) kapak = PencereYeri.Simge(t.Gecis); }
                else if (t.Gecis == "slogo") { if (TusLogo.Al(t.Ad) == null) { isim = Dil.T("Logo seç", "Choose logo", "Logo wählen"); isimRenk = Color.FromArgb(255, 170, 70); } else isim = ""; }
                else if (sk[8] == "" && t.Giris.Trim() == "") isimRenk = Color.FromArgb(255, 170, 70);
                // Program ve dosyada kendi simgesi gösterilir
                if ((t.Gecis == "sprogram" || t.Gecis == "sdosya") && TusLogo.Al(t.Ad) == null) { var kendi = Sistem.Simge(guncel); if (kendi != null) { kapak = TusLogo.Kirp(guncel, kendi); programSimge = true; simge = ""; } }   // öbür resimler gibi tuşu doldurur
            }
            else if (!bos && (t.Tur == "sistem" || t.Tur == "sayfa" && t.Gecis != "sayfano") && t.Ad != "" && (!t.Ad.StartsWith("@") || LogoKitap.Benim(t.Ad)) && TusLogo.Al(t.Ad) != null)
            {
                kapak = TusLogo.Al(t.Ad); isim = t.Yazi.Trim();   // kendi resmi tuşun tamamını kaplar, yazı altta
            }
            else if (!bos && t.Tur == "sayfa")
            {
                int c = a.Sayfalar.Count; bool git = t.Gecis == "sayfagit";
                buyukYazi = git ? t.No.ToString() : t.Gecis == "sayfaileri" ? "›" : "‹";
                ust = t.Yazi.Trim();
                isim = git ? Dil.T("SAYFA", "PAGE", "SEITE") : t.Gecis == "sayfaileri" ? Dil.T("SONRAKİ", "NEXT", "WEITER") : Dil.T("ÖNCEKİ", "PREVIOUS", "ZURÜCK");
                if (git && t.No == a.Sayfa + 1) { zemin = Color.FromArgb(46, 110, 220); serit = Color.FromArgb(90, 0, 0, 0); }
                if (t.Gecis == "sayfano") { buyukYazi = (a.Sayfa + 1).ToString(); isim = Dil.T("SAYFA ", "PAGE ", "SEITE ") + (a.Sayfa + 1) + " / " + c; }
                if (git && t.No > c) { isim = Dil.T("SAYFA YOK", "NO PAGE", "KEINE SEITE"); isimRenk = Color.FromArgb(255, 170, 70); }
            }
            else if (!bos && t.Tur == "ses")
            {
                var mik = VmixMotor.Mikrofonlar(t, s); var ad = t.Ad.Split(VmixMotor.AdAyraci);
                ust = t.Yazi.Trim() != "" ? t.Yazi.Trim() : t.Giris == "" ? "" : t.Giris.Contains(";") ? t.Giris.Split(';').Length + Dil.T(" MİKROFON", " MICS", " MIKROFONE") : VmixMotor.Sade(ad[0], null);
                simge = "giris";
                if (t.Giris == "") { isim = Dil.T("Giriş seç", "Choose input", "Eingang?"); isimRenk = Color.FromArgb(255, 170, 70); }
                else if (s.D == null) isim = "";
                else if (mik.Count == 0) { isim = Dil.T("Giriş yok", "No input", "Kein Eingang"); isimRenk = Color.FromArgb(255, 170, 70); }
                else
                {
                    bool acik = mik.Any(x => !x.Value.Sessiz);
                    isim = acik ? Dil.T("AÇIK", "ON", "AN") : Dil.T("KAPALI", "OFF", "AUS"); cizgili = !acik;
                    zemin = acik ? Color.FromArgb(27, 128, 56) : Color.FromArgb(200, 36, 30); serit = Color.FromArgb(90, 0, 0, 0);
                }
            }
            else if (!bos && t.Tur == "altyazi")
            {
                var hal = CanliAltyazi.Bak(); string komut = t.Gecis.Substring(3); simge = komut;
                ust = t.Yazi.Trim();
                isim = CanliAltyazi.Ad(komut); bool? acik = null;
                if (komut == "kayit" && t.Ad != "") isim = t.Ad;
                if ((komut == "dil" || komut == "hedef") && t.Giris != "") isim = t.Ad;
                if (hal != null)
                {
                    if (komut == "baslat") { acik = hal.Calisiyor; if (hal.Calisiyor) { simge = "durdur"; isim = Dil.T("DURDUR", "STOP", "STOPP"); } }
                    else if (komut == "serit") acik = hal.Serit;
                    else if (komut == "ara") acik = hal.Ara;
                    else if (komut == "orijinal") acik = hal.Orijinal;
                    else if (komut == "kilit") acik = hal.Kilit;
                    else if (komut == "takip") acik = hal.Takip;
                    else if (komut == "kaynak") { simge = hal.Kaynak; isim = hal.Kaynak == "giris" ? Dil.T("GİRİŞ", "INPUT", "EINGANG") : Dil.T("ÇIKIŞ", "OUTPUT", "AUSGABE"); }
                    else if (komut == "dil" || komut == "hedef")
                    {
                        var d = hal.Diller.FirstOrDefault(x => x[0] == t.Giris); string kod = komut == "dil" ? hal.DilKod : hal.HedefKod;
                        if (d != null) { isim = d[1]; acik = kod == t.Giris; } else if (t.Giris == "") isim = komut == "dil" ? hal.DilAd : hal.HedefAd;
                        if (ust == "") ust = CanliAltyazi.Ad(komut);
                    }
                    else if (komut == "kayit" && t.Ad != "") acik = hal.Kayit == t.Ad;
                    if (acik == true) { zemin = Color.FromArgb(27, 128, 56); serit = Color.FromArgb(90, 0, 0, 0); }
                    if (komut == "baslat" && hal.Basliyor) { isim = Dil.T("HAZIRLANIYOR", "LOADING", "LÄDT"); zemin = Color.FromArgb(214, 120, 0); }
                }
                else isimRenk = Color.FromArgb(150, 150, 160);
                if (komut == "kaynak" && hal == null) simge = "cikis";
            }
            else if (!bos && t.Tur == "cihaz")
            {
                bool giris = t.Gecis == "cgiris"; simge = giris ? "giris" : "cikis";
                isim = t.Yazi.Trim() != "" ? t.Yazi.Trim() : t.Giris == "" ? Dil.T("Cihaz seç", "Choose device", "Gerät?") : SesCihazi.Kisa(t.Ad);
                int d = t.Giris == "" ? -1 : SesCihazi.Durum(giris, SesCihazi.Kimlik(giris, t.Giris, t.Ad), t.Sure);
                if (d >= 0) zemin = d == 1 ? Color.FromArgb(200, 36, 30) : Color.FromArgb(27, 128, 56);
                else { isimRenk = Color.FromArgb(255, 170, 70); if (t.Giris != "") ust = Dil.T("Bağlı değil", "Not connected", "Nicht verbunden"); }
            }
            else if (!bos && t.Tur == "ptz")
            {
                string ip; int port, tur; Ptz.Coz(t.Giris, out ip, out port, out tur);
                ust = "PTZ"; serit = Color.FromArgb(34, 100, 170);
                isim = t.Yazi.Trim() != "" ? t.Yazi.Trim() : ip == "" ? Dil.T("IP yaz", "Enter IP", "IP eingeben") : ip;
                if (ip == "") isimRenk = Color.FromArgb(255, 170, 70);
            }
            else if (!bos && t.Tur == "efekt")
            {
                isim = t.Yazi.Trim() != "" ? t.Yazi.Trim() : t.Giris == "" ? Dil.T("Ses seç", "Choose sound", "Ton wählen") : Path.GetFileNameWithoutExtension(t.Giris);
                if (Efekt.Caliyor(t.Giris)) zemin = Color.FromArgb(200, 36, 30);
                if (t.Giris == "") isimRenk = Color.FromArgb(255, 170, 70);
                // Kendi resmi olan ve ad yazılmamış efekt tuşu: resim tuşun tamamını kaplar (yazısı zaten resimde)
                if (t.Yazi.Trim() == "" && t.Giris != "" && t.Ad != "" && (!t.Ad.StartsWith("@") || LogoKitap.Benim(t.Ad)) && TusLogo.Al(t.Ad) != null) { kapak = TusLogo.Al(t.Ad); isim = ""; }
            }
            else if (!bos && t.Tur == "vm")
            {
                var vd = Voicemeeter.Dugmeler(Al().VmDosya).FirstOrDefault(x => x.No == t.No);
                isim = t.Yazi.Trim() != "" ? t.Yazi.Trim() : vd != null && vd.Ad != "" ? vd.Ad : Dil.T("DÜĞME ", "BUTTON ", "TASTE ") + t.No;
                int d = Voicemeeter.Durum(t.No);
                // Voicemeeter'daki resim aynen (seçiliyken "açık" resmi); kendi logo ya da ad verildiyse o kalır
                if (vd != null && t.Ad == "" && (t.Yazi.Trim() == "" || StreamDeckYedek.VarsayilanAd(t.Yazi.Trim())))
                {
                    kapak = TusLogo.Al(d == 1 && vd.ResimAcik != "" ? vd.ResimAcik : vd.Resim);
                    if (kapak != null) isim = "";
                }
                if (d >= 0) zemin = d == 1 ? Color.FromArgb(200, 36, 30) : Color.FromArgb(27, 128, 56);
                else { ust = "Voicemeeter?"; isimRenk = Color.FromArgb(255, 170, 70); }
            }
            else if (!bos && t.Tur == "ha" && (t.Gecis == "varlik" || t.Gecis == "betik"))
            {
                var id = HomeAssistant.Ilk(t.Giris); var v = HomeAssistant.Bak(id);
                // Kamera tuşu öbür tuşlar gibi durur: mavi zemin, üstte "KAMERA"
                if (HomeAssistant.Kamera(id)) { zemin = Color.FromArgb(46, 110, 220); ust = Dil.T("KAMERA", "CAMERA", "KAMERA"); }
                // Ad kutusu boşsa tuşta yazı olmaz
                isim = t.Giris == "" ? Dil.T("Cihaz seç", "Choose device", "Gerät wählen") : t.Yazi.Trim();
                if (t.Giris == "" || !HomeAssistant.Ayarli) isimRenk = Color.FromArgb(255, 170, 70);
                if (v != null && !HomeAssistant.Durumsuz(id))
                {
                    bool kilit = HomeAssistant.Alan(id) == "lock", perde = HomeAssistant.Alan(id) == "cover", on = HomeAssistant.Acik(v.Durum);
                    ust = v.Durum == "unavailable" || v.Durum == "unknown" ? Dil.T("YOK", "UNAVAILABLE", "FEHLT") : kilit ? (v.Durum == "locked" ? Dil.T("KİLİTLİ", "LOCKED", "VERRIEGELT") : Dil.T("KİLİT AÇIK", "UNLOCKED", "OFFEN"))
                        : "";   // açık / kapalı yazılmaz: yeşil açık, kırmızı kapalı demektir
                    // Açık yeşil, kapalı kırmızı; ulaşılamayan cihaz siyah kalır
                    if (v.Durum != "unavailable" && v.Durum != "unknown") zemin = on ? Color.FromArgb(27, 128, 56) : Color.FromArgb(200, 36, 30);
                }
            }
            else if (!bos && t.Tur == "ha" && t.Gecis == "lamba")
            {
                zemin = Color.FromArgb(46, 110, 220); ust = t.Yazi.Trim() != "" ? t.Yazi.Trim() : "DMX LAMBA"; buyukYazi = HomeAssistant.LambaAdi; degerTusu = true;
            }
            else if (!bos && t.Tur == "ha")
            {
                // Gösterge ve +/−: üstte ad, ortada değer; bilinmiyorsa gri
                bool ayarTusu = t.Gecis != "gosterge";
                var id = ayarTusu ? HomeAssistant.Hedefler(t.Giris)[0] : HomeAssistant.Ilk(t.Giris);
                if (id == "") { isim = Dil.T("Cihaz seç", "Choose device", "Gerät wählen"); isimRenk = Color.FromArgb(255, 170, 70); }
                else
                {
                    buyukYazi = HomeAssistant.Deger(id); degerTusu = true;
                    zemin = buyukYazi == "--" ? Color.FromArgb(60, 60, 66) : Color.FromArgb(46, 110, 220);
                    ust = t.Yazi.Trim();
                    // Göstergede ortada yalnız rakam, birimi (°C, %) altta
                    var deger = HomeAssistant.Bak(id); double sayi;
                    if (!ayarTusu && deger != null && deger.Birim != "" && buyukYazi != "--" && HomeAssistant.DegerOku(id, deger.Durum, out sayi)) { buyukYazi = HomeAssistant.DegerYazi(id, sayi, ""); birim = deger.Birim; }
                    // +/− tuşunda ad "Üst / Alt" yazılırsa alttaki ad + / − ile yazılır; tek adsa başlığa + / − eklenir, altta büyük işaret durur
                    if (ayarTusu)
                    {
                        string m = t.Gecis == "arti" ? "+" : "−"; var ad = ust.Split('/');
                        if (ad.Length == 2) { ust = ad[0].Trim(); isim = (ad[1].Trim() + " " + m).Trim(); }
                        else { ust = (ust + " " + m).Trim(); isaret = t.Gecis == "arti" ? 1 : -1; }
                    }
                }
            }
            else if (!bos && t.Tur == "panel")
            {
                isim = t.Yazi.Trim() != "" ? t.Yazi.Trim() : PanelTus.Etiket(t);
                int d = PanelTus.Durum(t);
                if (d >= 0) zemin = d == 1 ? Color.FromArgb(200, 36, 30) : Color.FromArgb(27, 128, 56);
            }
            else if (!bos && t.Tur == "komut")
            {
                bool on = t.Gecis == "kayit" ? s.Kayit : t.Gecis == "stream" ? VmixMotor.StreamAcik(t, s) : s.TamEkran;
                ust = t.Gecis == "kayit" ? Dil.T("KAYIT", "RECORD", "AUFNAHME") : t.Gecis == "stream" ? "STREAM" + (VmixMotor.StreamNo(t) > 0 ? " " + VmixMotor.StreamNo(t) : "") : Dil.T("TAM EKRAN", "FULLSCREEN", "VOLLBILD");
                if (t.Yazi.Trim() != "") ust = t.Yazi.Trim();   // verilen ad üst şeritte, altta durum
                isim = s.D == null ? "" : on ? Dil.T("AÇIK", "ON", "AN") : Dil.T("KAPALI", "OFF", "AUS");
                serit = on ? kirmizi : serit;
                // Kayıt ve stream tuşu baştan sona renklenir: açıkken kırmızı, kapalıyken yeşil
                if (t.Gecis != "tamekran" && s.D != null) { zemin = on ? Color.FromArgb(200, 36, 30) : Color.FromArgb(27, 128, 56); serit = Color.FromArgb(90, 0, 0, 0); }
                // Yayın gidiyor ama kayıt kapalı: kayıt tuşu turuncu yanıp sönerek uyarır
                if (t.Gecis == "kayit" && s.Stream && !s.Kayit && !Ayar) { isim = Dil.T("KAYIT YOK", "NOT REC", "KEINE AUFN."); if (DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond % 2 == 0) zemin = Color.FromArgb(214, 120, 0); }
            }
            else if (!bos)
            {
                ust = t.Gecis == "stinger" ? "STINGER " + Math.Min(4, t.No) : VmixMotor.GecisAdi(t.Gecis).ToUpperInvariant().Replace("VERTICAL", "V.").Replace("REVERSE", "REV");
                string b = t.Resim > 0 ? OnizlemeKanali(s) : null; var kr = b == null ? null : VmixMotor.KareAl(b);
                if (kr != null) { buyuk = true; resim = kr.Kucuk ? kr.Kirpik : kr.Tam; }
                ikon = resim == null;
                int ms = VmixMotor.GecisSuresi(t, s); string sure = ms > 0 ? ms + " ms" : "";
                if (ikon && TusLogo.Al(t.Ad) != null) { ikon = false; resim = TusLogo.Al(t.Ad); logoResim = true; isim = sure; }   // kendi logosu: adı üstte, süresi altta
                else if (ikon) { ust = sure; serit = Color.FromArgb(60, 0, 0, 0); }   // hazır ikonun adı altında yazıyor
                else if (sure != "") { isim = sure; buyuk = false; }   // küçük görüntüde süre altta; üstteki ad küçülmesin
            }
            // v1.7: kendi resmi hangi tür tuşta olursa olsun tamamını kaplar; yazılan ad altta, tuşun durumu renkli çerçevede kalır
            // Home Assistant tuşunda saydam simge büyütülmez: ev işareti gibi ortada durur, açık / kapalı rengi tüm tuşta görünür
            bool haSimge = !bos && t.Tur == "ha" && (t.Gecis == "varlik" || t.Gecis == "betik") && TusLogo.Saydam(t.Ad);
            bool kendiResim = !bos && !haSimge && !t.GirisIster && (t.Tur != "islev" || logoResim) && TusLogo.Kaplar(t.Ad);
            if (kendiResim) { kapak = TusLogo.Al(t.Ad); ust = ""; isimRenk = Color.White; isim = t.Tur == "islev" ? (t.Sure > 0 ? t.Sure + " ms" : "") : t.Yazi.Trim(); }
            if (isim == Sistem.AdYok) isim = "";
            if (!bos && !Ayar && VmixMotor.Hatali(yer)) { isim = t.Tur == "ptz" ? Dil.T("Cevap yok", "No reply", "Keine Antwort") : Dil.T("Gönderilemedi", "Not sent", "Nicht gesendet"); isimRenk = Color.FromArgb(255, 150, 30); }
            using (var yol = Yuvarlak(r, dis.Width * Kose - h))
            {
                Color dolgu = !Pencere ? zemin : bos ? BosZemini(a) : zemin == Color.Black ? TusZemini : zemin;
                using (var f = new SolidBrush(dolgu)) g.FillPath(f, yol);
                if (!bos)
                {
                    var eski = g.Save(); g.SetClip(yol, System.Drawing.Drawing2D.CombineMode.Intersect);
                    bool logoDali = (t.Tur == "komut" || t.Tur == "panel" || t.Tur == "efekt" || t.Tur == "vm" || t.Tur == "ses" || t.Tur == "altyazi" || t.Tur == "cihaz" || t.Tur == "sistem" || t.Tur == "ha") && TusLogo.Al(t.Ad) != null;
                    // v3.6: hazır ikonlar da logo boyuyla küçülüp büyür (vMix'in canlı küçük görüntüsü değişmez)
                    System.Drawing.Drawing2D.GraphicsState boyOncesi = null;
                    if (t.Boy != 100 && kapak == null && !logoDali && (resim == null || logoResim))
                    {
                        boyOncesi = g.Save(); float ox = r.X + r.Width / 2, oy = r.Y + 71 * k, oran = t.Boy / 100f;
                        g.TranslateTransform(ox, oy); g.ScaleTransform(oran, oran); g.TranslateTransform(-ox, -oy);
                    }
                    if (kapak != null)
                    {
                        float ortaY = t.Boy < 100 && isim != "" ? r.Y + 56 * k : float.NaN;   // küçülen resim yazının üstünde ortalanır
                        if (kendiResim) TusLogo.KapakCiz(g, t.Ad, r, t.Boy, ortaY); else g.DrawImage(kapak, TusLogo.Boyla(programSimge ? TusLogo.KapakYeri(kapak.Size, true, r) : r, t.Boy, ortaY));
                        if (kendiResim && zemin != Color.Black) using (var p = new Pen(zemin, 16 * k)) g.DrawPath(p, yol);
                        if (isim != "") using (var f = new SolidBrush(Color.FromArgb(170, 0, 0, 0))) g.FillRectangle(f, r.X, r.Y + 112 * k, r.Width, r.Height - 112 * k);
                        if (Efekt.Caliyor(t.Giris)) using (var p = new Pen(Color.FromArgb(255, 214, 0), 16 * k)) g.DrawPath(p, yol);   // çalıyor
                    }
                    else if (t.Tur == "ptz")
                        using (var f = new Font("Arial", 56 * k, FontStyle.Bold, GraphicsUnit.Pixel)) using (var of2 = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString(t.No.ToString(), f, Brushes.White, new RectangleF(r.X, r.Y + 28 * k, r.Width, 82 * k), of2);
                    else if (logoDali)
                    {
                        var logo = haSimge ? TusLogo.Kirpik(t.Ad) : TusLogo.Al(t.Ad); var alan = new RectangleF(r.X + 14 * k, r.Y + (t.Tur == "ha" ? 22 : 34) * k, r.Width - 28 * k, 74 * k);
                        float o2 = Math.Min(alan.Width / logo.Width, alan.Height / logo.Height);
                        var yer2 = new RectangleF(alan.X + (alan.Width - logo.Width * o2) / 2, alan.Y + (alan.Height - logo.Height * o2) / 2, logo.Width * o2, logo.Height * o2);
                        yer2 = TusLogo.Boyla(yer2, t.Boy);
                        if (zemin != Color.Black && t.Ad.StartsWith("@") && !LogoKitap.Benim(t.Ad)) BeyazCiz(g, logo, yer2);   // hazır logo renkli zeminde beyaz
                        else g.DrawImage(logo, yer2);
                    }
                    else if (buyukYazi != "")
                        using (var of3 = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        {
                            float py = 68; var f = new Font("Arial", py * k, FontStyle.Bold, GraphicsUnit.Pixel);
                            while (py > 24 && g.MeasureString(buyukYazi, f, 10000, of3).Width > r.Width - 6 * k) { f.Dispose(); py -= 2; f = new Font("Arial", py * k, FontStyle.Bold, GraphicsUnit.Pixel); }
                            using (f) g.DrawString(buyukYazi, f, Brushes.White, new RectangleF(r.X, r.Y + (degerTusu ? (birim != "" || isaret != 0 ? 30 : 32) : 28) * k, r.Width, 82 * k), of3);
                            if (birim != "") using (var bf = new Font("Arial", 34 * k, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString(birim, bf, Brushes.White, new RectangleF(r.X, r.Y + 99 * k, r.Width, 36 * k), of3);
                            if (isaret != 0) using (var p = new Pen(Color.White, 8 * k) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                            {
                                g.DrawLine(p, r.X + 58 * k, r.Y + 119 * k, r.X + 86 * k, r.Y + 119 * k);
                                if (isaret > 0) g.DrawLine(p, r.X + 72 * k, r.Y + 106 * k, r.X + 72 * k, r.Y + 132 * k);
                            }
                        }
                    else if (simge != "")
                    {
                        CanliAltyazi.Ikon(g, simge, r, k);
                        if (cizgili) using (var p = new Pen(Color.White, 8 * k)) g.DrawLine(p, r.X + 42 * k, r.Y + 38 * k, r.X + 102 * k, r.Y + 98 * k);
                    }
                    else if (t.Tur == "panel") PanelTus.Ikon(g, t.Gecis, r, k);
                    else if (t.Tur == "efekt") Efekt.Ikon(g, r, k);
                    else if (t.Tur == "vm") Voicemeeter.Ikon(g, r, k);
                    else if (t.Tur == "ha") { if (HomeAssistant.Kamera(t.Giris)) KameraIkonu(g, r, k); else EvIkonu(g, r, k); }
                    else if (t.Tur == "komut") KomutIkonu(g, t.Gecis, t.Gecis == "kayit" ? s.Kayit : t.Gecis == "stream" ? VmixMotor.StreamAcik(t, s) : s.TamEkran, zemin == Color.Black ? Color.Empty : Color.White, r, k);
                    else if (ikon) IkonCiz(g, t, r);
                    else if (logoResim)
                    {
                        var alan = isim == "" && t.Tur == "sistem" ? RectangleF.Inflate(r, -10 * k, -10 * k) : new RectangleF(r.X + 14 * k, r.Y + 34 * k, r.Width - 28 * k, 74 * k); float o3 = Math.Min(alan.Width / resim.Width, alan.Height / resim.Height);
                        g.DrawImage(resim, alan.X + (alan.Width - resim.Width * o3) / 2, alan.Y + (alan.Height - resim.Height * o3) / 2, resim.Width * o3, resim.Height * o3);
                    }
                    else if (resim != null)
                    {
                        var alan = new RectangleF(r.X, r.Y + 26 * k, r.Width, (buyuk ? 118 : 81) * k); float pay = buyuk && (t.Tur == "key" || t.Tur == "keyon") ? 4 * k : 0; alan.Inflate(-pay, -pay);
                        float o = Math.Min(alan.Width / resim.Width, alan.Height / resim.Height);
                        var yer3 = new RectangleF(alan.X + (alan.Width - resim.Width * o) / 2, alan.Y + (alan.Height - resim.Height * o) / 2, resim.Width * o, resim.Height * o);
                        g.DrawImage(resim, yer3);
                    }
                    if (boyOncesi != null) g.Restore(boyOncesi);
                    using (var of = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                    {
                        if (ust != "")
                        {
                            using (var f = new SolidBrush(serit)) g.FillRectangle(f, r.X, r.Y, r.Width, 26 * k);
                            float py = 18; Font f1 = null;   // uzun isim sığana kadar küçülür, en küçükte de sığmazsa "…" ile biter
                            while (true) { f1 = new Font("Arial", py * k, FontStyle.Bold, GraphicsUnit.Pixel); if (py <= 13 || g.MeasureString(ust, f1, 10000, of).Width <= r.Width - 12 * k) break; f1.Dispose(); py--; }
                            string tam = ust; for (int n = tam.Length - 1; n > 0 && g.MeasureString(ust, f1, 10000, of).Width > r.Width - 8 * k; n--) ust = tam.Substring(0, n).Trim() + "…";
                            using (f1) g.DrawString(ust, f1, Brushes.White, new RectangleF(r.X + 4 * k, r.Y + k, r.Width - 8 * k, 26 * k), of);
                        }
                        if (isim != "") using (var f = new Font("Arial", 22 * k, FontStyle.Bold, GraphicsUnit.Pixel)) using (var z = new SolidBrush(isimRenk))
                            AralikliYaz(g, isim, f, z, new RectangleF(r.X + 4 * k, r.Y + (t != null && t.Tur == "ha" ? 106 : 112) * k, r.Width - 8 * k, 35 * k), 1.6f * k, of);
                    }
                    if ((s.D == null && t.Tur != "ptz" && t.Tur != "panel" && t.Tur != "efekt" && t.Tur != "vm" && t.Tur != "altyazi" && t.Tur != "cihaz" && t.Tur != "sayfa" && t.Tur != "sistem" && t.Tur != "ha" && t.Tur != "sensor") || (t.Tur == "altyazi" && CanliAltyazi.Bak() == null)) using (var f = new SolidBrush(Color.FromArgb(130, 0, 0, 0))) g.FillRectangle(f, r);
                    // basılı tutarken alttan dolan şerit; erken bırakınca uyarı
                    if (!Ayar && t.Tur != "cihaz" && VmixMotor.Ikincisi(t) == null && (tutYer == yer || kisaYer == yer && DateTime.UtcNow < kisaBitis))
                    {
                        using (var f = new SolidBrush(Color.FromArgb(235, 20, 20, 20))) g.FillRectangle(f, r.X, r.Y + 112 * k, r.Width, r.Height - 112 * k);
                        if (tutYer == yer) using (var f = new SolidBrush(Color.FromArgb(232, 48, 40)))
                            g.FillRectangle(f, r.X, r.Y + 112 * k, r.Width * (float)Math.Min(1, (DateTime.UtcNow - tutBas).TotalMilliseconds / TutmaMs), r.Height - 112 * k);
                        using (var f = new Font("Arial", 19 * k, FontStyle.Bold, GraphicsUnit.Pixel)) using (var of2 = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString(Dil.T("BASILI TUT", "HOLD", "HALTEN"), f, Brushes.White, new RectangleF(r.X, r.Y + 112 * k, r.Width, 35 * k), of2);
                    }
                    if (t.Tur == "cihaz" && t.Giris != "" && SesCihazi.Susturulmus(SesCihazi.Kimlik(t.Gecis == "cgiris", t.Giris, t.Ad)))
                    {
                        var bant = new RectangleF(r.X, r.Y + 50 * k, r.Width, 46 * k);
                        using (var f = new SolidBrush(Color.FromArgb(215, 0, 0, 0))) g.FillRectangle(f, bant);
                        using (var f = new Font("Arial", 36 * k, FontStyle.Bold, GraphicsUnit.Pixel)) using (var of4 = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString("MUTE", f, Brushes.White, bant, of4);
                    }
                    if (t.Tur == "ha" && !Ayar && GorunenKamera == t.Giris && HomeAssistant.Kamera(t.Giris)) using (var p = new Pen(Color.White, 12 * k)) g.DrawPath(p, yol);   // görüntüsü açık olan kamera
                    if (basili == yer) using (var f = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillRectangle(f, r);
                    else if (uzerinde == yer) using (var f = new SolidBrush(Color.FromArgb(28, 255, 255, 255))) g.FillRectangle(f, r);
                    g.Restore(eski);
                }
                else if (Ayar) using (var f = new Pen(Color.FromArgb(120, 120, 120), Math.Max(1f, 4 * k))) { float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, d = 16 * k; g.DrawLine(f, cx - d, cy, cx + d, cy); g.DrawLine(f, cx, cy - d, cx, cy + d); }
                // Tuş penceresinde gri çerçeve yok; yalnız durum rengi (yayında kırmızı, ön izlemede yeşil) çerçeve olur
                if (!Pencere || !bos && zemin != Color.Black)
                    using (var hy = Yuvarlak(RectangleF.Inflate(r, h / 2, h / 2), dis.Width * Kose - h / 2)) using (var p = new Pen(secili ? Tema.Mavi : Pencere ? zemin : Color.FromArgb(71, 71, 71), secili ? h * 1.8f : h)) g.DrawPath(p, hy);
            }
        }

        // Kayıt: daire; stream: yayın dalgaları; tam ekran: köşeler. Açıkken kırmızı
        static void BeyazCiz(Graphics g, Bitmap b, RectangleF yer) { RenkliCiz(g, b, yer, Color.White); }
        // Resmin biçimini tek renkle çizer
        public static void RenkliCiz(Graphics g, Bitmap b, RectangleF yer, Color renk)
        {
            var m = new System.Drawing.Imaging.ColorMatrix(new[] { new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 1, 0 }, new float[] { renk.R / 255f, renk.G / 255f, renk.B / 255f, 0, 1 } });
            using (var a = new System.Drawing.Imaging.ImageAttributes())
            {
                a.SetColorMatrix(m);
                g.DrawImage(b, new[] { new PointF(yer.X, yer.Y), new PointF(yer.Right, yer.Y), new PointF(yer.X, yer.Bottom) }, new RectangleF(0, 0, b.Width, b.Height), GraphicsUnit.Pixel, a);
            }
        }

        static void KomutIkonu(Graphics g, string id, bool acik, Color zorla, RectangleF r, float k)
        {
            var renk = !zorla.IsEmpty ? zorla : acik ? Color.FromArgb(232, 48, 40) : Color.FromArgb(150, 150, 156);
            float x = r.X + r.Width / 2, y = r.Y + 68 * k, b = 28 * k;
            using (var p = new Pen(renk, Math.Max(1f, 6 * k))) using (var f = new SolidBrush(renk))
            {
                if (id == "kayit") g.FillEllipse(f, x - b, y - b, 2 * b, 2 * b);
                else if (id == "stream")
                {
                    g.FillEllipse(f, x - 7 * k, y - 7 * k, 14 * k, 14 * k);
                    foreach (var d in new[] { 19 * k, 32 * k }) { g.DrawArc(p, x - d, y - d, 2 * d, 2 * d, -45, 90); g.DrawArc(p, x - d, y - d, 2 * d, 2 * d, 135, 90); }
                }
                else
                    foreach (var sx in new[] { -1, 1 }) foreach (var sy in new[] { -1, 1 })
                        g.DrawLines(p, new[] { new PointF(x + sx * b * 1.3f, y + sy * b * 0.35f), new PointF(x + sx * b * 1.3f, y + sy * b), new PointF(x + sx * b * 0.55f, y + sy * b) });
            }
        }

        // Harfleri biraz aralıklı yazar (Virtual Stream Deck'teki gibi); sığmazsa aralıksız, gerekirse "…" ile
        static void AralikliYaz(Graphics g, string t, Font f, Brush z, RectangleF r, float ara, StringFormat dar)
        {
            using (var o = new StringFormat(StringFormat.GenericTypographic) { LineAlignment = StringAlignment.Center })
            {
                o.FormatFlags |= StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces;
                var h = new List<string>(); var e = System.Globalization.StringInfo.GetTextElementEnumerator(t); while (e.MoveNext()) h.Add(e.GetTextElement());
                var en = h.Select(x => g.MeasureString(x, f, 10000, o).Width).ToList(); float top = en.Sum() + ara * (h.Count - 1);
                // Uzun ad küçülerek tam yazılır; en küçükte de sığmazsa "…" ile biter
                if (top > r.Width && f.Size > r.Width / 11f)
                    using (var kucuk = new Font(f.FontFamily, f.Size * 0.93f, f.Style, f.Unit)) { AralikliYaz(g, t, kucuk, z, r, ara * 0.8f, dar); return; }
                if (top > r.Width) { g.DrawString(t, f, z, r, dar); return; }
                float x0 = r.X + (r.Width - top) / 2;
                for (int i = 0; i < h.Count; i++) { g.DrawString(h[i], f, z, new RectangleF(x0, r.Y, en[i] + f.Size, r.Height), o); x0 += en[i] + ara; }
            }
        }
    }

    // Ses çubukları. Tekerlek: ses, Ctrl + tekerlek: gain, sürükle: ses, ada tıkla: sessiz / aç
    class SesCubuklari : Control
    {
        public Func<TusAyar> Al;
        string surukle; int bas, basX;
        public SesCubuklari()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick | ControlStyles.Selectable, false);
            Tag = "sabit";
        }

        public int SatirBoyu { get { return Font.Height + 10; } }

        // Çubuklar: kanal ("" = giriş vMix'te yok) ve ad
        public List<string[]> Satirlar()
        {
            var a = Al(); var s = VmixMotor.Son;
            // vMix sesleri yalnız vMix sayfasında (1); öbür sayfalarda bilgisayarın seçilen giriş ve çıkışları
            if (a.Sayfa > 0) return a.Cihazlar.Select(c => new[] { c.Anahtar, (c.Giris ? Dil.T("Giriş: ", "In: ", "Ein: ") : Dil.T("Çıkış: ", "Out: ", "Aus: ")) + SesCihazi.Kisa(c.Ad) }).ToList();
            var l = TusAyar.Kanallar.Where(k => a.Ses.Contains(k)).Select(k => new[] { k, k == "master" ? "Master" : "Bus " + k.ToUpperInvariant() }).ToList();
            foreach (var g in a.Girisler)
            {
                bool birden; string k = VmixMotor.Bul(s, g.Key, g.Ad, true, out birden);
                l.Add(new[] { k ?? "", k != null ? VmixMotor.Sade(s.D[k].Ad, s.D[k].CagriNo) : VmixMotor.Sade(g.Ad, null) });
            }
            return l;
        }

        // v6.9: ad alanı en uzun ada göre genişler, çubuk o kadar kısalır (çubuğa en az genişliğin dörtte biri kalır)
        int AdBoyu
        {
            get
            {
                int enAz = Math.Min(Width / 3, Font.Height * 6), enCok = Math.Max(enAz, Width - DegerBoyu - Width / 4);
                float en = 0;
                using (var g = Graphics.FromHwnd(IntPtr.Zero))
                    foreach (var x in Satirlar()) en = Math.Max(en, g.MeasureString(x[1], Font).Width);
                return Math.Max(enAz, Math.Min(enCok, (int)Math.Ceiling(en) + 12));
            }
        }
        int DegerBoyu { get { return Font.Height * 6; } }
        Rectangle Cubuk(int i) { int h = SatirBoyu; return new Rectangle(AdBoyu, i * h + h / 4, Math.Max(20, Width - AdBoyu - DegerBoyu), h / 2); }
        string[] Neresi(int y) { var l = Satirlar(); int i = y / SatirBoyu; return y >= 0 && i < l.Count && l[i][0] != "" ? l[i] : null; }

        static bool Pc(string k) { return k.StartsWith("pc:"); }
        static int Deger(string k, bool gain) { return !Pc(k) ? VmixMotor.SesDegeri(k, gain) : gain ? -1 : SesCihazi.Canli.Ses(k); }
        static void Ayarla(string k, bool gain, int v) { if (Pc(k)) SesCihazi.Canli.Ayarla(k, v); else VmixMotor.SesAyarla(k, gain, v); }

        public void FareBas(MouseEventArgs e)
        {
            var k = Neresi(e.Y); if (k == null || e.Button != MouseButtons.Left || AnaForm.Demo) return;
            if (e.X < AdBoyu) { if (Pc(k[0])) SesCihazi.Canli.Sustur(k[0]); else VmixMotor.Sustur(k[0]); return; }
            int v = Deger(k[0], false); if (v < 0) return;
            surukle = k[0]; bas = v; basX = e.X;   // tıklamak sesi sıçratmaz; bulunduğu yerden sürüklenir
        }
        public void FareOynat(MouseEventArgs e)
        {
            Cursor = surukle != null ? Cursors.SizeWE : Neresi(e.Y) == null ? Cursors.Default : e.X < AdBoyu ? Cursors.Hand : Cursors.SizeWE;
            if (surukle == null) return;
            int y = Math.Max(0, Math.Min(100, bas + (int)Math.Round((e.X - basX) * 100.0 / Cubuk(0).Width)));
            if (y != Deger(surukle, false)) Ayarla(surukle, false, y);
        }
        public void FareBirak() { surukle = null; }
        public bool Suruklenen { get { return surukle != null; } }

        public void Tekerlek(Point p, int delta)
        {
            var k = ClientRectangle.Contains(p) ? Neresi(p.Y) : null; if (k == null || delta == 0 || AnaForm.Demo) return;
            bool gain = (ModifierKeys & Keys.Control) != 0; int v = Deger(k[0], gain); if (v < 0) return;
            Ayarla(k[0], gain, v + Math.Sign(delta) * (gain ? Al().GainAdim : Al().SesAdim));
        }

        // Bilgisayarın girişi / çıkışı: üstte ses ayarı, altında o anki düzey
        void PcCiz(Graphics g, int i, string[] x, bool koyu, Color yazi, Color uyariRenk, Action<string, Rectangle, Color, bool> yaz)
        {
            int ses = Deger(x[0], false), h = SatirBoyu; bool sessiz = SesCihazi.Canli.Sessiz(x[0]); var c = Cubuk(i); int ust = c.Height * 3 / 5; float dz = SesCihazi.Canli.Duzey(x[0]);
            yaz(x[1], new Rectangle(0, i * h, AdBoyu - 6, h), sessiz ? uyariRenk : yazi, false);
            using (var f = new SolidBrush(koyu ? Color.FromArgb(64, 66, 70) : Color.FromArgb(214, 219, 226))) g.FillRectangle(f, c);
            if (ses > 0) using (var f = new SolidBrush(sessiz ? Color.FromArgb(200, 50, 46) : Color.FromArgb(37, 168, 74))) g.FillRectangle(f, c.X, c.Y, c.Width * ses / 100, ust - 1);
            if (dz > 0) using (var f = new SolidBrush(dz >= 0.95f ? Color.FromArgb(232, 48, 40) : dz >= 0.8f ? Color.FromArgb(255, 176, 32) : Color.FromArgb(56, 150, 255))) g.FillRectangle(f, c.X, c.Y + ust, c.Width * dz, c.Height - ust);
            yaz(ses < 0 ? Dil.T("Bağlı değil", "Not connected", "Getrennt") : sessiz ? Dil.T("Sessiz", "Muted", "Stumm") : "%" + ses, new Rectangle(c.Right + 4, i * h, DegerBoyu - 4, h), yazi, true);
        }

        // Ayrı pencere çizer; yazılar DrawString ile (saydam pencerede TextRenderer çalışmaz)
        public void Ciz(Graphics g, Color zemin)
        {
            bool koyu = zemin.GetBrightness() < 0.5f; Color yazi = koyu ? Color.FromArgb(228, 232, 238) : Color.FromArgb(40, 50, 65), uyariRenk = koyu ? Color.FromArgb(255, 120, 120) : Color.FromArgb(200, 40, 40);
            var l = Satirlar(); var s = VmixMotor.Son;
            Action<string, Rectangle, Color, bool> yaz = (t, r, c, sag) =>
            {
                using (var o = new StringFormat(StringFormatFlags.NoWrap) { Alignment = sag ? StringAlignment.Far : StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                using (var z = new SolidBrush(c)) g.DrawString(t, Font, z, r, o);
            };
            for (int i = 0; i < l.Count; i++)
            {
                if (Pc(l[i][0])) { PcCiz(g, i, l[i], koyu, yazi, uyariRenk, yaz); continue; }
                VmixMotor.Seviye v = null; if (s.D != null) s.D.TryGetValue(l[i][0], out v);
                int ses = v == null ? -1 : VmixMotor.SesDegeri(l[i][0], false), gain = v == null ? -1 : VmixMotor.SesDegeri(l[i][0], true);
                bool hata = l[i][0] != "" && VmixMotor.Hatali(l[i][0]), sessiz = v != null && v.Sessiz; var c = Cubuk(i); int h = SatirBoyu;
                yaz(l[i][1], new Rectangle(0, i * h, AdBoyu - 6, h), sessiz ? uyariRenk : yazi, false);
                using (var f = new SolidBrush(koyu ? Color.FromArgb(64, 66, 70) : Color.FromArgb(214, 219, 226))) g.FillRectangle(f, c);
                if (ses > 0) using (var f = new SolidBrush(sessiz ? Color.FromArgb(200, 50, 46) : Color.FromArgb(37, 168, 74))) g.FillRectangle(f, c.X, c.Y, c.Width * ses / 100, c.Height);
                string d = hata ? Dil.T("Gönderilemedi", "Not sent", "Fehler") : v == null ? "–" : ses < 0 ? Dil.T("Ses yok", "No audio", "Kein Ton") : (sessiz ? Dil.T("Sessiz", "Muted", "Stumm") : "%" + ses) + (gain > 0 ? "  +" + gain + " dB" : "");
                yaz(d, new Rectangle(c.Right + 4, i * h, DegerBoyu - 4, h), hata ? uyariRenk : yazi, true);
            }
        }
    }

    // Tuşların çalıştığı ayrı pencere: başlık çubuğu yok, boşluğundan tutup taşınır, tıklayınca klavye vMix'te kalır.
    // Köşeler yumuşak ve çerçeve saydam olabilsin diye pencerenin tamamı tek resim olarak çizilir (UpdateLayeredWindow).
    class TusPencere : Form
    {
        public Action UstteDegisti;   // sağ tıktan "Hep üstte" değişti
        // Kamera: tuşa basınca ızgaranın sağında görünür; görüntüye tıklayınca büyük pencerede açılır
        public Action<string, string> KameraBuyut;
        string kameraId = "", kameraAd = ""; Rectangle kameraAlan, kameraKapat; Bitmap kameraCizilen; System.Windows.Forms.Timer kameraSaat; int? eskiSol; int kayanSol;
        const float KameraEni = 3.6f;   // tuş boyuna göre
        public void KameraAcKapat(string id, string ad)
        {
            if (kameraId == id) { KameraKapat(); return; }
            kameraId = izgara.GorunenKamera = id; kameraAd = ad; kameraCizilen = null;
            if (kameraSaat == null)
            {
                kameraSaat = new System.Windows.Forms.Timer { Interval = 200 };
                kameraSaat.Tick += (o, e) =>
                {
                    if (!Visible || WindowState == FormWindowState.Minimized || kameraId == "") return;
                    HomeAssistant.KareIste(kameraId, 1000);
                    if (HomeAssistant.Kare(kameraId) != kameraCizilen) Yenile();
                };
            }
            kameraSaat.Start(); HomeAssistant.TazeleIste(id); HomeAssistant.KareIste(id, 0); Yenile();
        }
        void KameraKapat()
        {
            kameraId = izgara.GorunenKamera = ""; kameraAlan = kameraKapat = Rectangle.Empty; if (kameraSaat != null) kameraSaat.Stop();
            Yenile();
        }
        public Rectangle KameraYeri { get { return kameraAlan; } }
        readonly TusIzgara izgara; readonly SesCubuklari ses; readonly Func<TusAyar> al; readonly Action kaydet;
        Point? tut, bas; Point basFare; bool icerdeydi; string uyari = ""; Bitmap resim; float olcek = 1; byte opak = 255;
        static readonly bool Katmanli = Environment.OSVersion.Platform == PlatformID.Win32NT;
        // v6.7: sağ üstte simge durumuna küçült ve tam ekran düğmeleri
        bool buyuk; Point eskiYer; Rectangle kucultAlan, buyutAlan, kapatAlan; int uzerinde;   // 1 = küçült, 2 = tam ekran, 3 = kapat

        public Action SureDegisti, BoyutDegisti, SayfaDegisti, ProgramAc;
        public Action<string, string> Birakildi;   // dosya yolu, tuşun yeri (tuşa denk gelmediyse "")
        RectangleF uyariAlan; bool uyariTik;   // uyarıya tıklayınca sayfanın programı açılır
        // Sol üstte sayfa numaraları (birden çok sayfa varken)
        List<Rectangle> sayfaAlanlari = new List<Rectangle>(); float sayfaPx = 12;
        int SayfaUstunde(Point p) { return sayfaAlanlari.FindIndex(x => x.Contains(p)); }
        int tutKenar, tutBoy; Rectangle tutAlan; Point tutFare;   // kenardan boyutlandırma (1 sol, 2 sağ, 4 üst, 8 alt)
        // sayfa adları kapalıyken tuşlar yerinde kalır: kayma = pencerenin açık haldeki yerinden aşağı farkı
        int kayma;
        int yapisik;   // adlar kapalıyken köşeye alındıysa 1 (sağ üst), 2 (sol üst), 3 (sağ alt) ya da 4 (sol alt): o sırada kayıtlı yer değişmez
        int? kapaliUst; int acikUst, acikSol;   // adlar açılırken pencere aşağı itildiyse: kapatınca döneceği yer
        // Fare hangi kenarda / köşede
        int Kenarda(Point p)
        {
            if (buyuk) return 0;
            float kn = al().TusBoy * olcek * TusIzgara.Kenar; int m = (int)Math.Max(5 * olcek, Math.Min(kn - 2, 10 * olcek)), k = 2 * m;
            bool yanKose = p.X < k || p.X >= Width - k, dikKose = p.Y < k || p.Y >= Height - k;
            return (p.X < m || (p.X < k && (p.Y < m || p.Y >= Height - m)) ? 1 : 0) | (p.X >= Width - m || (p.X >= Width - k && (p.Y < m || p.Y >= Height - m)) ? 2 : 0)
                 | (p.Y < m || (p.Y < k && (p.X < m || p.X >= Width - m)) ? 4 : 0) | (p.Y >= Height - m || (p.Y >= Height - k && (p.X < m || p.X >= Width - m)) ? 8 : 0);
        }
        static Cursor KenarImleci(int k) { return k == 1 || k == 2 ? Cursors.SizeWE : k == 4 || k == 8 ? Cursors.SizeNS : k == 5 || k == 10 ? Cursors.SizeNWSE : Cursors.SizeNESW; }
        // Sürüklenen boya göre tuş boyutu: pencere her zaman tuşlara tam oturur, karşı kenar yerinde kalır
        public void Boyutlandir(int kenar, Rectangle ilk, int ilkBoy, int dx, int dy)
        {
            var a = al(); int n = ses.Satirlar().Count, satir = TusIzgara.GorunenSatirlar(a, false).Count, su = TusIzgara.GorunenSutun(a, false);
            float en = su + (su - 1) * TusIzgara.Ara + 2 * TusIzgara.Kenar + (kameraId == "" ? 0 : KameraEni), boyK = satir + (satir - 1) * TusIzgara.Ara + 2 * TusIzgara.Kenar + (n == 0 ? 0 : TusIzgara.Kenar * 2 / 3);
            float genis = ilk.Width + ((kenar & 1) != 0 ? -dx : (kenar & 2) != 0 ? dx : 0);
            // Sekmeler yüzünden pencere tuşlardan genişse sürükleme oranla hesaplanır
            float yatay = ilk.Width > en * ilkBoy * olcek + 2 ? ilkBoy * genis / ilk.Width : genis / en / olcek;
            // Dikey hız her sayfada en çok satırlı sayfadaki gibi: az satırlı sayfada tuşlar fırlamaz
            int enSatir = satir, acikSayfa = a.Sayfa;
            for (int i = 0; i < a.Sayfalar.Count; i++) { a.Sayfa = i; enSatir = Math.Max(enSatir, TusIzgara.GorunenSatirlar(a, false).Count); }
            a.Sayfa = acikSayfa;
            float hiz = boyK + (enSatir - satir) * (1 + TusIzgara.Ara) - TusIzgara.Kenar;   // boy bir artınca pencere bu kadar uzar
            float dikey = ilkBoy + ((kenar & 4) != 0 ? -dy : (kenar & 8) != 0 ? dy : 0) / hiz / olcek;
            float boy = (kenar & 3) == 0 ? dikey : (kenar & 12) == 0 ? yatay : Math.Abs(yatay - ilkBoy) > Math.Abs(dikey - ilkBoy) ? yatay : dikey;
            a.TusBoy = Math.Max(40, Math.Min(200, (int)Math.Round(boy)));
            Yenile();
            Location = new Point((kenar & 1) != 0 ? ilk.Right - Width : ilk.Left, (kenar & 4) != 0 ? ilk.Bottom - Height : ilk.Top); if (!a.AdlarGizli) kayma = 0;
            if (BoyutDegisti != null) BoyutDegisti();
        }
        public TusPencere(Func<TusAyar> al, Action kaydet, Action ayarlar, Action tuslar)
        {
            this.al = al; this.kaydet = kaydet;
            Text = "Technoscope Deck"; ShowInTaskbar = false; Font = new Font("Segoe UI", 9.5f); AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual;   // görev çubuğunda durur: küçültülünce oradan geri açılır
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) olcek = g.DpiX / 96f;
            izgara = new TusIzgara { Al = al, Yansit = Yansit, Pencere = true }; ses = new SesCubuklari { Al = al, Font = Font };
            Birakma.Ac(this, (yol, p) => { if (Birakildi != null) Birakildi(yol, izgara.Neresi(new Point(p.X - izgara.Left, p.Y - izgara.Top))); });
            var menu = new ContextMenuStrip();
            menu.Items.Add(Dil.T("Pencere ayarları…", "Window settings…", "Fenstereinstellungen…"), null, (s, e) => ayarlar());
            menu.Items.Add(Dil.T("Tuşları ayarla…", "Set up buttons…", "Tasten einrichten…"), null, (s, e) => tuslar());
            var ustte = new ToolStripMenuItem(Dil.T("Hep üstte", "Always on top", "Immer im Vordergrund"));
            ustte.Click += (s, e) => { al().Ustte = !al().Ustte; TopMost = al().Ustte; kaydet(); if (UstteDegisti != null) UstteDegisti(); };
            menu.Items.Add(ustte); menu.Opening += (s, e) => ustte.Checked = al().Ustte;
            menu.Items.Add(Dil.T("Pencereyi kapat", "Close window", "Fenster schließen"), null, (s, e) => Hide());
            ContextMenuStrip = menu; Disposed += (s, e) => { if (kameraSaat != null) kameraSaat.Dispose(); menu.Dispose(); izgara.Dispose(); ses.Dispose(); if (resim != null) resim.Dispose(); };
            izgara.Kullanildi = () => { if (al().KullanincaGizle) BeginInvoke((Action)Hide); };
            izgara.SureDegisti = () => { kaydet(); if (SureDegisti != null) SureDegisti(); };
            Yenile(); KonumOku();
        }

        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle = (c.ExStyle & ~0x40000) | 0x08000000 | 0x80 | (Katmanli ? 0x80000 : 0); return c; } }
        internal int PencereBicimi { get { return CreateParams.ExStyle; } }   // WS_EX_NOACTIVATE, WS_EX_TOOLWINDOW (görev çubuğunda görünmez), WS_EX_LAYERED
        public bool Kucultuldu;   // "–" ile saatin yanına alındı: simgeye tıklayınca geri gelir
        protected override bool ShowWithoutActivation { get { return true; } }

        void KonumOku()
        {
            KonumaGit();
            kayma = 0; yapisik = 0; Yenile();   // kayıtlı yer adlar açıkkenki yer
        }

        void KonumaGit()
        {
            var p = al().Konum.Split(','); int x, y;
            // Monitör artık bağlı değilse pencere görünmez yerde açılmasın
            if (p.Length >= 2 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y) && Screen.AllScreens.Any(e => { var r = Rectangle.Intersect(e.WorkingArea, new Rectangle(new Point(x, y), Size)); return r.Width >= 60 && r.Height >= 60; })) Location = new Point(x, y);
            else { var a = Screen.PrimaryScreen.WorkingArea; Location = new Point(a.X + Math.Max(0, (a.Width - Width) / 2), a.Y + Math.Max(0, (a.Height - Height) / 2)); }
        }

        void KonumYaz() { if (yapisik != 0) return; string k = Left + "," + (Top - kayma); if (al().Konum != k) { al().Konum = k; kaydet(); } }

        // v29.0: adlar kapalıyken başka monitöre taşındı: kayıtlı yer (adlar açıkkenki) o monitörde aynı yere alınır
        Size acikBoyut;
        void MonitorYaz()
        {
            var p = al().Konum.Split(','); int x, y;
            var yeni = Screen.FromControl(this);
            if (p.Length < 2 || !int.TryParse(p[0], out x) || !int.TryParse(p[1], out y)) { var a = yeni.WorkingArea; x = a.X + (a.Width - acikBoyut.Width) / 2; y = a.Y + (a.Height - acikBoyut.Height) / 2; }
            var eski = Screen.FromRectangle(new Rectangle(new Point(x, y), acikBoyut));
            if (p.Length >= 2 && eski.DeviceName == yeni.DeviceName) return;
            var k = MonitoreTasi(new Point(x, y), eski.WorkingArea, yeni.WorkingArea, acikBoyut);
            al().Konum = k.X + "," + k.Y; kaydet();
        }
        internal static Point MonitoreTasi(Point k, Rectangle eski, Rectangle yeni, Size boyut)
        {
            return new Point(Math.Max(yeni.X, Math.Min(yeni.Right - boyut.Width, yeni.X + k.X - eski.X)), Math.Max(yeni.Y, Math.Min(yeni.Bottom - boyut.Height, yeni.Y + k.Y - eski.Y)));
        }

        public void Ac(bool imlecte)
        {
            icerdeydi = false; Kucultuldu = false; if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Yenile();
            if (imlecte && !buyuk)
            {
                var f = Cursor.Position; var a = Screen.FromPoint(f).WorkingArea;
                Location = new Point(Math.Max(a.X, Math.Min(a.Right - Width, f.X - Width / 2)), Math.Max(a.Y, Math.Min(a.Bottom - Height, f.Y - Height / 2)));
                kayma = 0; Yenile();
            }
            if (!Visible) Show();
            BringToFront(); Yansit();
        }

        // Fare pencereden çıkınca gizle (seçiliyse); ses sürüklenirken ya da pencere taşınırken gizlenmez
        public void FareBak()
        {
            if (!Visible || WindowState == FormWindowState.Minimized || MouseButtons != MouseButtons.None || ContextMenuStrip.Visible) return;
            bool icerde = Bounds.Contains(Cursor.Position);
            if (!al().AyrilincaGizle) return;
            if (icerdeydi && !icerde) Hide();
            icerdeydi = icerde;
        }

        static MouseEventArgs Kaydir(MouseEventArgs e, Control c) { return new MouseEventArgs(e.Button, e.Clicks, e.X - c.Left, e.Y - c.Top, e.Delta); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); if (e.Button != MouseButtons.Left) return;
            bas = null; izgara.FareIptal();
            if (kucultAlan.Contains(e.Location)) { uzerinde = 0; Kucultuldu = true; Hide(); return; }
            if (buyutAlan.Contains(e.Location)) { TamEkran(); return; }
            if (kapatAlan.Contains(e.Location)) { uzerinde = 0; Hide(); return; }
            if (kameraKapat.Contains(e.Location)) { KameraKapat(); return; }
            if (uyariTik && uyariAlan.Contains(e.Location)) { if (ProgramAc != null) ProgramAc(); return; }
            int sy = SayfaUstunde(e.Location);
            if (sy >= 0) { if (sy != al().Sayfa) { al().Sayfa = sy; kaydet(); Yenile(); if (SayfaDegisti != null) SayfaDegisti(); } return; }
            int kenar = Kenarda(e.Location);
            if (kenar != 0) { tutKenar = kenar; tutBoy = al().TusBoy; tutAlan = Bounds; tutFare = Cursor.Position; Yansit(); return; }
            if (kameraAlan.Contains(e.Location)) { if (KameraBuyut != null) KameraBuyut(kameraId, kameraAd); return; }
            if (ses.Bounds.Contains(e.Location)) ses.FareBas(Kaydir(e, ses));
            else
            {
                // boş ya da dolu tuş, aralar: basılı tutup sürükleyince pencere taşınır
                izgara.FareBas(Kaydir(e, izgara));
                if (!buyuk) { bas = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top); basFare = Cursor.Position; }
            }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (tutKenar != 0) { Boyutlandir(tutKenar, tutAlan, tutBoy, Cursor.Position.X - tutFare.X, Cursor.Position.Y - tutFare.Y); return; }
            if (bas.HasValue && e.Button == MouseButtons.Left && (Math.Abs(Cursor.Position.X - basFare.X) > 6 * olcek || Math.Abs(Cursor.Position.Y - basFare.Y) > 6 * olcek)) { izgara.FareIptal(); tut = bas; bas = null; }
            if (tut.HasValue) { Location = new Point(Cursor.Position.X - tut.Value.X, Cursor.Position.Y - tut.Value.Y); return; }
            int u = kucultAlan.Contains(e.Location) ? 1 : buyutAlan.Contains(e.Location) ? 2 : kapatAlan.Contains(e.Location) ? 3 : 0;
            if (u != uzerinde) { uzerinde = u; Yansit(); }
            if (e.Button == MouseButtons.None && (SayfaUstunde(e.Location) >= 0 || uyariTik && uyariAlan.Contains(e.Location))) { izgara.FareCik(); Cursor = Cursors.Hand; return; }
            if (u != 0 && !ses.Suruklenen) { izgara.FareCik(); Cursor = Cursors.Hand; return; }
            int kn = e.Button == MouseButtons.None ? Kenarda(e.Location) : 0;
            if (kn == 0 && kameraAlan.Contains(e.Location)) { izgara.FareCik(); Cursor = Cursors.Hand; return; }
            if (kn != 0) { izgara.FareCik(); Cursor = KenarImleci(kn); return; }
            bool s = ses.Suruklenen || ses.Bounds.Contains(e.Location);
            if (s) { izgara.FareCik(); ses.FareOynat(Kaydir(e, ses)); } else izgara.FareOynat(Kaydir(e, izgara));
            Cursor = s ? ses.Cursor : izgara.Cursor;
        }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left) { bas = null; izgara.Tikla(); } izgara.FareBirak(); ses.FareBirak(); if (tut.HasValue) { tut = null; if (yapisik != 0) MonitorYaz(); else KonumYaz(); } if (tutKenar != 0) { tutKenar = 0; icerdeydi = false; if (yapisik == 0) al().Konum = Left + "," + (Top - kayma); kaydet(); Yansit(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); izgara.FareCik(); if (uzerinde != 0) { uzerinde = 0; Yansit(); } }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (ses.Bounds.Contains(e.Location)) ses.Tekerlek(Kaydir(e, ses).Location, e.Delta); else izgara.Tekerlek(Kaydir(e, izgara).Location, e.Delta);
        }

        void TamEkran()
        {
            buyuk = !buyuk; uzerinde = 0;
            if (buyuk) { eskiYer = new Point(Left, Top - kayma); kayma = 0; }
            Yenile();
            if (!buyuk) { Location = eskiYer; kayma = 0; Yenile(); }
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); if (izgara != null && WindowState == FormWindowState.Normal) Yansit(); }

        // Üstteki sayfa numaraları ve pencere düğmeleri için yer: büyüklükleri (ib), üstten uzaklıkları (ust) ve ızgaranın aşağı kayması
        int UstBant(float boy, int en, out int ust, out int ib)
        {
            ib = (int)Math.Round(Math.Max(22 * olcek, Math.Min(boy * 0.34f, 38 * olcek)));
            ib = Math.Max(12, Math.Min(ib, (en - (int)(44 * olcek)) / 3));
            ust = (int)Math.Round(9 * olcek) + Kalin();   // şerit çerçevenin içinde
            return Math.Max(0, ust + ib + (int)Math.Round(14 * olcek) - (int)(boy * TusIzgara.Kenar));
        }

        // Pencere bundan dar olmaz: üstteki sekmeler (tam boylarıyla) ve sağdaki üç düğme sığmalı
        int EnAzEn(TusAyar a, float boy)
        {
            int ust, ib; UstBant(boy, 100000, out ust, out ib); seritBoy = a.ArkaPlan ? (int)(SeritBoyu * olcek) : ib + (int)(14 * olcek);
            int ara = ib + (int)(8 * olcek), en = (int)(28 * olcek) + (al().Cerceve || !al().Dugmeler ? 0 : 2 * ara + ib) + LogoYeri(LogoBoy()) + 2 * Kalin();
            if (a.Cerceve) en = Math.Max(en, (int)(330 * olcek));   // başlık çubuğu sığsın
            if (a.Sayfalar.Count <= 1) return en;
            // numaralı adlar (hangi sayfa açık olursa olsun) 2 satıra sığana kadar genişler: sayfa değişince pencere oynamasın
            int st = SekmeBoyu(ib);
            for (; en < 4000 * olcek; en += (int)Math.Max(4, 10 * olcek))
            {
                int h, sag = en - (int)(14 * olcek) - Kalin() - ib; float px; bool hepsi = true;
                for (int i = 0; i < a.Sayfalar.Count && hepsi; i++) hepsi = Yerlestir(Numarali(a, i), sag, ust, ib, st, out h, out px) != null;
                if (hepsi) break;
            }
            return en;
        }

        int SekmeBoyu(int ib) { return Math.Min(ib, (int)(30 * olcek)); }
        static string[] Numarali(TusAyar a, int acik) { return a.SayfaAdlari().Select((x, i) => i == acik ? x : (i + 1).ToString()).ToArray(); }

        // Adları logonun sağına 1-2 satırda dizer; sığmazsa null. h = üst alanın gereken yüksekliği
        List<Rectangle> Yerlestir(string[] adlar, int sag, int ust, int ib, int st, out int h, out float px)
        {
            int bosluk = (int)(6 * olcek), satirBosu = (int)(4 * olcek), ara = ib + (int)(8 * olcek), sol = (int)(14 * olcek) + Kalin() + LogoYeri(LogoBoy());
            var dogal = SayfaNumaralari.Yerler(adlar.Select(x => "    " + x).ToArray(), 0, 0, st, bosluk, 100000, out px);
            // bütün adlar aynı genişlikte yerde: hepsi aynı hizada başlar ve biter (numaralar olduğu gibi)
            if (sekmeEsit) { int en = dogal.Max(r => r.Width); dogal = dogal.Select(r => new Rectangle(r.X, r.Y, en, r.Height)).ToList(); }
            for (int n = 1; n <= 2; n++)
            {
                int blokBoy = n * st + (n - 1) * satirBosu, x = 0, satir = 0; h = Math.Max(seritBoy, blokBoy + (int)(14 * olcek));
                int y0 = Tepe() + (h - blokBoy) / 2; var l = new List<Rectangle>();
                foreach (var r in dogal)
                {
                    while (satir < n)
                    {
                        // düğmelerin hizasındaki satır onların solunda biter; alttakiler sağa kadar uzanır
                        bool dugmeHizasi = !al().Cerceve && al().Dugmeler && y0 + satir * (st + satirBosu) < ust + ib + (int)(2 * olcek);
                        int yer = dugmeHizasi ? sag - 2 * ara - sol - (int)(10 * olcek) : sag + ib - sol;
                        if (x + r.Width <= yer) break;
                        satir++; x = 0;
                    }
                    if (satir >= n) break;
                    l.Add(new Rectangle(sol + x, y0 + satir * (st + satirBosu), r.Width, st)); x += r.Width + bosluk;
                }
                if (l.Count == dogal.Count) return l;
            }
            h = seritBoy; return null;
        }

        // 1. sayfada vMix'in, diğerlerinde sayfaya bağlı programın uyarısı
        void UyariYaz(TusAyar a)
        {
            var p = a.AcikBilgi.Program; bool vmix = a.Sayfa == 0;
            bool kapali = vmix ? VmixMotor.Son.Uyari == "kapali" : SayfaProgram.Kapali(p);
            uyariTik = false;
            if (vmix && kapali) { uyari = ""; return; }
            if (!kapali) { uyari = vmix ? VmixMotor.UyariMetni(VmixMotor.Son.Uyari) : ""; return; }
            string ad = SayfaProgram.Ad(p);
            if (SayfaProgram.Aciliyor(p)) { uyari = ad + Dil.T(" açılıyor…", " is starting…", " wird gestartet…"); return; }
            uyariTik = true;
            uyari = ad + Dil.T(" açık değil, açmak için tıklayın", " is not running, click to open it", " läuft nicht, zum Öffnen klicken");
        }

        public void Yenile()
        {
            if (WindowState == FormWindowState.Minimized) return;
            var a = al(); if (TopMost != a.Ustte) TopMost = a.Ustte;
            if (kameraId != "" && !a.EvSayfasi) { kameraId = izgara.GorunenKamera = ""; if (kameraSaat != null) kameraSaat.Stop(); }
            if (buyuk && !a.Dugmeler) { buyuk = false; Location = eskiYer; kayma = 0; }   // düğmesiz tam ekranda kalınmasın
            UyariYaz(a); opak = (byte)(a.Opaklik * 255 / 100); if (!Katmanli) Opacity = a.Opaklik / 100.0;
            float boy = a.TusBoy * olcek; int su = TusIzgara.GorunenSutun(a, false), satir = TusIzgara.GorunenSatirlar(a, false).Count, n = ses.Satirlar().Count, kn = (int)Math.Round(boy * TusIzgara.Kenar), sh = n * ses.SatirBoyu;
            int w = (int)Math.Round(boy * (su + (su - 1) * TusIzgara.Ara + 2 * TusIzgara.Kenar)), h = (int)Math.Round(boy * (satir + (satir - 1) * TusIzgara.Ara + 2 * TusIzgara.Kenar));
            // genişlik açık sayfanın sütunlarına göre (boş tuşlar gizliyse sayfa değişince sağdan genişler, daralır)
            int gen = Math.Max(w, EnAzEn(a, boy));
            int ust, ib; UstBant(boy, gen, out ust, out ib);
            int kameraGen = kameraId != "" && !buyuk ? (int)Math.Round(boy * KameraEni) : 0;
            int ek = SekmeDiz(a, gen + kameraGen, boy, ust, ib);
            acikBoyut = new Size(gen, ek + (n == 0 ? h : h + sh + kn * 2 / 3));
            bool gizli = a.AdlarGizli;
            int yer = !buyuk ? a.KapaliYer : 0;   // v36.0: seçilen köşe sayfa adları açıkken de geçerli
            if (yer != 0 && gizli) gen = a.Cerceve ? Math.Max(w, (int)(330 * olcek)) : w;   // köşedeyken sayfa adları için yer ayrılmaz: tuşlar kenara dayanır
            int fark = 0;
            if (gizli) { fark = ek - Tepe(); ek = Tepe(); seritBoy = 0; sayfaAlanlari.Clear(); }
            izgara.Bounds = new Rectangle(0, ek, w, h); ses.Bounds = new Rectangle(kn, ek + h - kn / 3, w - 2 * kn, sh);
            var boyut = new Size(gen, ek + (n == 0 ? h : h + sh + kn * 2 / 3));
            kameraAlan = kameraKapat = Rectangle.Empty;
            var kare = kameraId == "" ? null : HomeAssistant.Kare(kameraId); kameraCizilen = kare;
            float oran = kare == null ? 9f / 16 : Math.Max(0.4f, Math.Min(1.4f, kare.Height / (float)kare.Width));
            if (kameraId != "" && !buyuk)
            {
                int kw = (int)Math.Round(boy * KameraEni), rw = kw - kn, rh = (int)Math.Round(rw * oran);
                kameraAlan = new Rectangle(gen, ek + kn, rw, rh);
                boyut = new Size(gen + kw, Math.Max(boyut.Height, ek + rh + 2 * kn));
            }
            // Ekranın sağından taşacaksa pencere sola kayar; yeniden daralınca yerine döner.
            // Yalnız genişlik değişince: her yenilemede oynatılırsa pencere zıplar, kenara sürüklenemez
            if (!buyuk && yer == 0 && yapisik == 0 && Visible && boyut.Width != Width)
            {
                var alan = Screen.FromControl(this).WorkingArea;
                int sol = eskiSol.HasValue && Left == kayanSol ? eskiSol.Value : Left; eskiSol = null;
                if (boyut.Width > Width || sol != Left)
                    if (sol + boyut.Width > alan.Right && sol > alan.Left) { eskiSol = sol; sol = kayanSol = Math.Max(alan.Left, alan.Right - boyut.Width); }
                if (Left != sol) Left = sol;
            }
            if (buyuk)
            {
                // Tam ekran: ızgara bulunduğu ekranı doldurur (ses çubukları altta)
                var tumu = Screen.FromControl(this).Bounds;
                int kw = kameraId == "" ? 0 : (int)(tumu.Width * 0.36f);
                var ekran = new Rectangle(tumu.X, tumu.Y, tumu.Width - kw, tumu.Height);
                int alt = n == 0 ? 0 : sh + kn * 2 / 3;
                boy = Math.Min(ekran.Width / (su + (su - 1) * TusIzgara.Ara + 2 * TusIzgara.Kenar), (ekran.Height - alt) / (satir + (satir - 1) * TusIzgara.Ara + 2 * TusIzgara.Kenar));
                UstBant(boy, ekran.Width, out ust, out ib);
                ek = SekmeDiz(a, tumu.Width, boy, ust, ib);
                if (gizli) { ek = Tepe(); seritBoy = 0; sayfaAlanlari.Clear(); }
                boy = Math.Min(boy, (ekran.Height - alt - ek) / (satir + (satir - 1) * TusIzgara.Ara + 2 * TusIzgara.Kenar));
                izgara.Bounds = new Rectangle(0, ek, ekran.Width, ekran.Height - alt - ek); ses.Bounds = new Rectangle(kn, ekran.Height - alt - kn / 3, ekran.Width - 2 * kn, sh);
                boyut = tumu.Size; if (Location != tumu.Location) Location = tumu.Location;
                if (kw > 0) kameraAlan = new Rectangle(ekran.Width, (tumu.Height - (int)((kw - kn) * oran)) / 2, kw - kn, (int)((kw - kn) * oran));
            }
            if (!buyuk)
            {
                if (yapisik != 0 && yer == 0) { yapisik = 0; KonumaGit(); kayma = 0; }   // "Olduğu yerde" seçildi: pencere eski yerine
                if (yer != 0)
                {
                    var alan = Screen.FromControl(this).WorkingArea;
                    bool sagda = yer == 1 || yer == 3, altta = yer >= 3;
                    if (yapisik != yer)
                    {
                        if (yapisik == 0 && Visible) KonumYaz();
                        yapisik = yer; kayma = 0; kapaliUst = null;
                        Location = new Point(sagda ? alan.Right - boyut.Width : alan.Left, altta ? alan.Bottom - boyut.Height : alan.Top);
                    }
                    else
                    {
                        if (sagda && boyut.Width != Width) Left += Width - boyut.Width;   // sağ kenar yerinde kalır
                        if (altta && boyut.Height != Height) Top += Height - boyut.Height;   // alt kenar yerinde kalır
                    }
                }
                // tuşlar ekranda yerinde kalır: üst alan kapanınca pencere o kadar aşağıdan başlar, açılınca yukarı uzar
                else if (gizli)
                {
                    if (fark != kayma)
                    {
                        // adlar açıkken pencere elle taşınmadıysa kapalıyken bırakıldığı yere döner
                        if (kayma == 0 && kapaliUst.HasValue && Top == acikUst && Left == acikSol) { kayma = fark; Top = kapaliUst.Value; KonumYaz(); }
                        else { int taban = Top - kayma; kayma = fark; Top = taban + fark; }
                        kapaliUst = null;
                    }
                }
                // adlar yeniden açılınca pencere eski yerine döner; ekranın üstünden taşmaz
                else if (kayma != 0)
                {
                    int eski = Top, yeni = Math.Max(Top - kayma, Screen.FromControl(this).WorkingArea.Top);
                    kapaliUst = yeni != Top - kayma ? eski : (int?)null;
                    Top = yeni; kayma = 0; KonumYaz(); acikUst = Top; acikSol = Left;
                }
            }
            if (Size != boyut) Size = boyut;
            if (!kameraAlan.IsEmpty) { int x = (int)Math.Round(Math.Max(18 * olcek, Math.Min(kameraAlan.Width * 0.09f, 26 * olcek))); kameraKapat = new Rectangle(kameraAlan.Right - x - 4, kameraAlan.Top + 4, x, x); }
            int sag = Width - (int)(14 * olcek) - Kalin() - ib, ara = ib + (int)(8 * olcek);
            if (a.Cerceve)
            {
                int dw = (int)(46 * olcek), dx = Width - Kalin() - dw, dh = Cubuk();
                kapatAlan = new Rectangle(dx, Kalin(), dw, dh); buyutAlan = new Rectangle(dx - dw, Kalin(), dw, dh); kucultAlan = new Rectangle(dx - 2 * dw, Kalin(), dw, dh);
            }
            else { kapatAlan = new Rectangle(sag, ust, ib, ib); buyutAlan = new Rectangle(sag - ara, ust, ib, ib); kucultAlan = new Rectangle(sag - 2 * ara, ust, ib, ib); }
            if (!a.Dugmeler || (gizli && !a.Cerceve)) kapatAlan = buyutAlan = kucultAlan = Rectangle.Empty;   // v6.0: düğmeler gizli; sağ tıktan kapatılır
            Yansit();
        }

        // Sekmeler: sığıyorsa tek satırda bütün adlar; sığmıyorsa ikinci satır; iki satıra da sığmazsa yalnız açık
        // sayfanın adı, ötekiler numara. Yer için önce logonun yanındaki yazıdan vazgeçilmeden denenir. Dönen: şeridin yüksekliği
        // Üst alan programınki kadar (logo büyük); adlar 2 satıra kadar sarar. Sığmazsa önce logonun yanındaki yazı gizlenir,
        // o da yetmezse yalnız açık sayfanın adı, ötekiler numara. Dönen: ızgaranın üstten başlayacağı yer
        int SekmeDiz(TusAyar a, int genislik, float boy, int ust, int ib)
        {
            sayfaAlanlari.Clear();
            int st = SekmeBoyu(ib);
            seritBoy = a.ArkaPlan ? (int)(SeritBoyu * olcek) : ib + (int)(14 * olcek);
            if (a.Sayfalar.Count <= 1) return IzgaraUstu(boy);
            int sag = genislik - (int)(14 * olcek) - Kalin() - ib, acik = Math.Max(0, Math.Min(a.Sayfalar.Count - 1, a.Sayfa));
            // sıra: bütün adlar, sığmazsa numaralar
                foreach (var adlar in new[] { a.SayfaAdlari().ToArray(), Numarali(a, acik) })
                {
                    sekmeEsit = adlar.SequenceEqual(a.SayfaAdlari());
                    int h; float px;
                    var l = Yerlestir(adlar, sag, ust, ib, st, out h, out px);
                    if (l == null) continue;
                    seritBoy = h; sekmeler = adlar; sayfaPx = px; sayfaAlanlari.AddRange(l);
                    return IzgaraUstu(boy);
                }
            sekmeler = Numarali(a, acik);
            int bas = (int)(14 * olcek) + Kalin() + LogoYeri(LogoBoy());
            sayfaAlanlari.AddRange(SayfaNumaralari.Yerler(sekmeler.Select(x => "    " + x).ToArray(), bas, Tepe() + (seritBoy - st) / 2, st, (int)(6 * olcek), (a.Cerceve || !a.Dugmeler ? sag + ib : sag - 2 * (ib + (int)(8 * olcek)) - (int)(10 * olcek)) - bas, out sayfaPx));
            return IzgaraUstu(boy);
        }
        int IzgaraUstu(float boy) { return Math.Max(0, (int)(Tepe() + seritBoy + 16 * olcek - boy * TusIzgara.Kenar)); }

        static readonly Color Tutamak = Color.FromArgb(5, 0, 0, 0);   // arka plan kapalıyken tıklamayı yakalayan, gözle görünmeyen zemin

        public void Ciz(Graphics g)
        {
            var a = al(); var zemin = ColorTranslator.FromHtml(a.PencereZemini); float kal = a.KenarKalin * olcek, kose = 8 * olcek;   // Windows pencerelerindeki gibi az yuvarlak
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            // v5.0: çerçeve (gri çubuk, kenar çizgisi) ile arka plan (üst alan, logo, zemin) ayrı açılıp kapanır
            if (!a.ArkaPlan) g.Clear(Tutamak);   // görünmez ama fareyle tutulup taşınabilir
            using (var yol = TusIzgara.Yuvarlak(new RectangleF(kal / 2, kal / 2, Width - Math.Max(1, kal), Height - Math.Max(1, kal)), kose - kal / 2))
            {
                if (a.ArkaPlan)
                {
                    if (a.ArkaOpaklik >= 100) ArkaCiz(g, a, yol);
                    else
                        // zemin ayrı katmana çizilip tek seferde saydamlaştırılır: üst üste binen boyalar koyulaşmaz
                        using (var katman = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
                        using (var oz = new System.Drawing.Imaging.ImageAttributes())
                        {
                            using (var kg = Graphics.FromImage(katman)) { kg.SmoothingMode = g.SmoothingMode; ArkaCiz(kg, a, yol); }
                            oz.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = a.ArkaOpaklik / 100f });
                            g.DrawImage(katman, new Rectangle(0, 0, Width, Height), 0, 0, Width, Height, GraphicsUnit.Pixel, oz);
                        }
                    if (Logo != null && seritBoy > 0) { int lb = LogoBoy(); float ly = Tepe() + (seritBoy - lb) / 2f; g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(Logo, Kalin() + 10 * olcek, ly, lb, lb); }
                }
                if (a.Cerceve)
                {
                    var once = g.Save(); g.SetClip(yol, System.Drawing.Drawing2D.CombineMode.Intersect); BaslikCubugu(g); g.Restore(once);
                    if (kal > 0) using (var p = new Pen(a.KenarRenk == "#BFBFBF" && a.CerceveRenk == "" ? Tema.Yuzey : ColorTranslator.FromHtml(a.KenarRenk), kal)) g.DrawPath(p, yol);
                }
            }
            var d0 = g.Save(); g.TranslateTransform(izgara.Left, izgara.Top); izgara.Ciz(g); g.Restore(d0);
            if (!kameraAlan.IsEmpty) KameraCiz(g);
            DugmeCiz(g, kucultAlan, 1, true);   // şerit hep lacivert
            DugmeCiz(g, buyutAlan, 2, true);
            DugmeCiz(g, kapatAlan, 3, true);
            for (int i = 0; i < sayfaAlanlari.Count && i < a.Sayfalar.Count; i++)
            {
                var sr = sayfaAlanlari[i]; bool secik = i == a.Sayfa;
                // her sayfanın kendi rengi: solda nokta; açık sayfa o rengin hafif tonunda çerçeveli
                var renk = a.Bilgi(i).Renk != "" ? ColorTranslator.FromHtml(a.Bilgi(i).Renk) : SayfaRenkleri[i % SayfaRenkleri.Length];
                using (var yol = TusIzgara.Yuvarlak(sr, sr.Height / 2f - 0.5f))
                {
                    if (!a.ArkaPlan) using (var f = new SolidBrush(Color.FromArgb(220, 22, 27, 37))) g.FillPath(f, yol);
                }
                // açık sayfa: o rengin hafif tonunda, köşeleri az yuvarlak çerçeve
                if (secik)
                    using (var yol = TusIzgara.Yuvarlak(sr, 4 * olcek))
                    {
                        using (var f = new SolidBrush(Color.FromArgb(70, renk))) g.FillPath(f, yol);
                        using (var k = new Pen(renk, Math.Max(1, olcek))) g.DrawPath(k, yol);
                    }
                float nokta = Math.Max(5, sr.Height * 0.24f), sol = sr.Height * 0.3f;
                using (var f = new SolidBrush(renk)) g.FillEllipse(f, sr.X + sol, sr.Y + (sr.Height - nokta) / 2f, nokta, nokta);
                int pay = (int)(sol + nokta);
                using (var f = SayfaNumaralari.Yazi(sayfaPx)) using (var fr = new SolidBrush(Color.FromArgb(150, 200, 255)))
                using (var o = new StringFormat(StringFormat.GenericTypographic) { Alignment = sekmeEsit ? StringAlignment.Near : StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    g.DrawString(i < sekmeler.Length ? sekmeler[i] : (i + 1).ToString(), f, fr, new RectangleF(sr.X + pay + Yan(), sr.Y, Math.Max(1, sr.Width - pay - Yan()), sr.Height), o);
            }
            if (ses.Height > 0) { var d = g.Save(); g.TranslateTransform(ses.Left, ses.Top); ses.Ciz(g, a.ArkaPlan ? zemin : Color.Black); g.Restore(d); }
            if (tutKenar != 0)
            {
                // Boyutlandırırken tuş boyutu ortada yazar
                using (var f = new Font("Segoe UI Semibold", 18f))
                {
                    var yazi = al().TusBoy + " px"; var o2 = g.MeasureString(yazi, f);
                    var k2 = new RectangleF((Width - o2.Width) / 2 - 12 * olcek, izgara.Top + (izgara.Height - o2.Height) / 2 - 6 * olcek, o2.Width + 24 * olcek, o2.Height + 12 * olcek);
                    using (var yol = TusIzgara.Yuvarlak(k2, 8 * olcek)) using (var z = new SolidBrush(Color.FromArgb(225, 20, 24, 32))) g.FillPath(z, yol);
                    using (var o = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(yazi, f, Brushes.White, k2, o);
                }
                return;
            }
            uyariAlan = RectangleF.Empty; if (uyari == "") return;
            float uh = Font.Height * 2 + 10; var r = new RectangleF(10 * olcek, izgara.Top + (izgara.Height - uh) / 2, Width - 20 * olcek, uh); uyariAlan = r;
            using (var yol = TusIzgara.Yuvarlak(r, 8 * olcek)) using (var f = new SolidBrush(Color.FromArgb(150, 60, 10))) g.FillPath(f, yol);
            using (var o = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(uyari, Font, Brushes.White, r, o);
        }

        void ArkaCiz(Graphics g, TusAyar a, System.Drawing.Drawing2D.GraphicsPath yol)
        {
            using (var f = new SolidBrush(ColorTranslator.FromHtml(a.PencereZemini))) g.FillPath(f, yol);
            // programdaki gibi: gri zeminde tuşların arkasında bir ton açık alan, üstte lacivert başlık
            if (a.CerceveRenk == "")
            {
                float kn = Kalin() + 10 * olcek, us = Tepe() + seritBoy + 8 * olcek;
                using (var y = TusIzgara.Yuvarlak(new RectangleF(kn, us, Width - 2 * kn, Height - us - kn), 4 * olcek)) using (var f = new SolidBrush(Tema.Yuzey)) g.FillPath(f, y);
            }
            var once = g.Save(); g.SetClip(yol, System.Drawing.Drawing2D.CombineMode.Intersect);
            using (var f = new SolidBrush(Tema.Baslik)) g.FillRectangle(f, 0, Tepe(), Width, seritBoy);
            g.Restore(once);
        }

        void KameraCiz(Graphics g)
        {
            var kare = HomeAssistant.Kare(kameraId);
            using (var f = new SolidBrush(Color.Black)) g.FillRectangle(f, kameraAlan);
            using (var o = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                if (kare == null) g.DrawString(Dil.T("Görüntü bekleniyor…", "Waiting for the picture…", "Warte auf das Bild…"), Font, Brushes.White, kameraAlan, o);
                else
                {
                    float k = Math.Min(kameraAlan.Width / (float)kare.Width, kameraAlan.Height / (float)kare.Height);
                    g.DrawImage(kare, kameraAlan.X + (kameraAlan.Width - kare.Width * k) / 2, kameraAlan.Y + (kameraAlan.Height - kare.Height * k) / 2, kare.Width * k, kare.Height * k);
                }
            using (var f = new SolidBrush(Color.FromArgb(170, 0, 0, 0))) g.FillRectangle(f, kameraKapat);
            float b = kameraKapat.Width * 0.28f;
            using (var p = new Pen(Color.White, Math.Max(1.4f, 1.6f * olcek)))
            {
                g.DrawLine(p, kameraKapat.Left + b, kameraKapat.Top + b, kameraKapat.Right - b, kameraKapat.Bottom - b);
                g.DrawLine(p, kameraKapat.Left + b, kameraKapat.Bottom - b, kameraKapat.Right - b, kameraKapat.Top + b);
            }
        }

        // üst şeritteki logomuz (programın başlığındakiyle aynı)
        static Image logo; static bool logoBakildi;
        static Image Logo
        {
            get
            {
                if (!logoBakildi) { logoBakildi = true; try { var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"); if (s != null) logo = Image.FromStream(s); } catch { } }
                return logo;
            }
        }
        int Kalin() { var a = al(); return a.Cerceve ? (int)Math.Ceiling(a.KenarKalin * olcek) : 0; }
        // logo ve yanında iki satır: Technoscope / Deck
        const int SeritBoyu = 93; int seritBoy;   // üst alanın yüksekliği: programın üstüyle aynı
        int LogoBoy() { return seritBoy - (int)(18 * olcek); }
        int LogoYeri(int lb) { return al().ArkaPlan && Logo != null ? lb + (int)(18 * olcek) : 0; }
        internal static readonly Color[] SayfaRenkleri = { Color.FromArgb(47, 140, 255), Color.FromArgb(168, 85, 247), Color.FromArgb(34, 197, 94), Color.FromArgb(245, 158, 11), Color.FromArgb(236, 72, 153), Color.FromArgb(6, 182, 212), Color.FromArgb(239, 68, 68), Color.FromArgb(132, 204, 22) };
        string[] sekmeler = new string[0]; bool sekmeEsit;
        int Yan() { return sekmeEsit ? (int)(8 * olcek) : 0; }

        // Programın penceresindeki gibi en üstte gri başlık çubuğu: simge, ad ve sürüm (çerçeve kapalıyken yok)
        int Cubuk() { return al().Cerceve ? (int)(32 * olcek) : 0; }
        int Tepe() { return Kalin() + Cubuk(); }
        void BaslikCubugu(Graphics g)
        {
            using (var f = new SolidBrush(Tema.Koyu ? Color.FromArgb(32, 32, 32) : Color.FromArgb(243, 243, 243))) g.FillRectangle(f, 0, 0, Width, Tepe());
            float s = 16 * olcek, x = Kalin() + 10 * olcek;
            if (Logo != null) g.DrawImage(Logo, x, Kalin() + (Cubuk() - s) / 2, s, s);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            var v = typeof(TusPencere).Assembly.GetName().Version;
            using (var yz = new Font("Segoe UI", 12 * olcek, GraphicsUnit.Pixel)) using (var f = new SolidBrush(Tema.Koyu ? Color.FromArgb(200, 200, 200) : Color.FromArgb(30, 30, 30)))
                g.DrawString("Technoscope Deck " + Dil.T("Tuş Penceresi", "Button Window", "Tastenfenster") + " v" + v.Major + "." + v.Minor, yz, f, x + s + 8 * olcek, Kalin() + (Cubuk() - yz.GetHeight(g)) / 2);
        }

        void DugmeCiz(Graphics g, Rectangle r, int no, bool koyu)
        {
            if (r.IsEmpty) return;
            // Çerçeve kapalıyken arkada her renk olabilir: düğmenin altına her zaman hafif bir zemin
            // v3.18: sade düğmeler; zemin yalnız fare üstündeyken (kapat kırmızı)
            if (al().Cerceve)
            {
                // başlık çubuğundaki düğmeler: Windows'unkiler gibi
                if (uzerinde == no) using (var f = new SolidBrush(no == 3 ? Color.FromArgb(196, 43, 28) : Color.FromArgb(40, Tema.Koyu ? Color.White : Color.Black))) g.FillRectangle(f, r);
                float y = 5 * olcek, mx = r.Left + r.Width / 2f, my = r.Top + r.Height / 2f;
                using (var p = new Pen(uzerinde == 3 && no == 3 ? Color.White : Tema.Koyu ? Color.White : Color.Black, Math.Max(1f, olcek)))
                {
                    if (no == 1) g.DrawLine(p, mx - y, my, mx + y, my);
                    else if (no == 3) { g.DrawLine(p, mx - y, my - y, mx + y, my + y); g.DrawLine(p, mx - y, my + y, mx + y, my - y); }
                    else if (!buyuk) g.DrawRectangle(p, mx - y, my - y, 2 * y, 2 * y);
                    else { g.DrawRectangle(p, mx - y, my - y + 3 * olcek, 2 * y - 3 * olcek, 2 * y - 3 * olcek); g.DrawLines(p, new[] { new PointF(mx - y + 3 * olcek, my - y + 3 * olcek), new PointF(mx - y + 3 * olcek, my - y), new PointF(mx + y, my - y), new PointF(mx + y, my + y - 3 * olcek), new PointF(mx + y - 3 * olcek, my + y - 3 * olcek) }); }
                }
                return;
            }
            if (uzerinde == no || !al().ArkaPlan)
                using (var yol = TusIzgara.Yuvarlak(r, 4 * olcek))
                using (var f = new SolidBrush(uzerinde == no ? (no == 3 ? Color.FromArgb(220, 214, 48, 40) : Color.FromArgb(70, koyu ? Color.White : Color.Black)) : Color.FromArgb(150, Color.Black))) g.FillPath(f, yol);
            float b = r.Width * 0.3f, x1 = r.Left + b, x2 = r.Right - b, y1 = r.Top + b, y2 = r.Bottom - b;
            using (var p = new Pen(uzerinde == no ? (koyu || no == 3 ? Color.White : Color.Black) : koyu ? Color.FromArgb(150, 158, 174) : Color.FromArgb(80, 86, 98), Math.Max(1.2f, 1.3f * olcek)))
            {
                if (no == 1) g.DrawLine(p, x1, y2, x2, y2);
                else if (no == 3) { g.DrawLine(p, x1, y1, x2, y2); g.DrawLine(p, x1, y2, x2, y1); }
                else if (!buyuk) g.DrawRectangle(p, x1, y1, x2 - x1, y2 - y1);
                else { float k = (x2 - x1) * 0.28f; g.DrawRectangle(p, x1, y1 + k, x2 - x1 - k, y2 - y1 - k); g.DrawLines(p, new[] { new PointF(x1 + k, y1 + k), new PointF(x1 + k, y1), new PointF(x2, y1), new PointF(x2, y2 - k), new PointF(x2 - k, y2 - k) }); }
            }
        }

        protected override void OnPaint(PaintEventArgs e) { if (!Katmanli) { e.Graphics.Clear(Color.Black); Ciz(e.Graphics); } }

        [StructLayout(LayoutKind.Sequential)] struct Nokta { public int X, Y; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Karisim { public byte Islem, Bayrak, Opaklik, Bicim; }
        [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr hedef, IntPtr yer, ref Nokta boyut, IntPtr kaynak, ref Nokta kaynakYer, int renk, ref Karisim k, int bayrak);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr n);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr n);

        // Ses düzeyi saniyede on kez değişir: tuşlar yeniden çizilmez, yalnız çubukların yeri tazelenir
        public void SesTazele() { if (ses.Height > 0 && tutKenar == 0) Yansit(true); }
        void Yansit() { Yansit(false); }
        void Yansit(bool yalnizSes)
        {
            if (!Visible || IsDisposed || WindowState == FormWindowState.Minimized) return;
            if (!Katmanli) { if (yalnizSes) Invalidate(ses.Bounds); else Invalidate(); return; }
            if (resim == null || resim.Size != Size) { yalnizSes = false; if (resim != null) resim.Dispose(); resim = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); }
            using (var g = Graphics.FromImage(resim))
                if (!yalnizSes) { g.Clear(Color.Transparent); Ciz(g); }
                else
                {
                    var a = al(); var zemin = ColorTranslator.FromHtml(a.PencereZemini); g.SetClip(ses.Bounds); g.Clear(a.ArkaPlan ? Color.FromArgb(a.ArkaOpaklik * 255 / 100, zemin) : Tutamak);
                    g.TranslateTransform(ses.Left, ses.Top); ses.Ciz(g, a.ArkaPlan ? zemin : Color.Black);
                }
            IntPtr ekran = GetDC(IntPtr.Zero), dc = CreateCompatibleDC(ekran), bm = IntPtr.Zero, eski = IntPtr.Zero;
            try
            {
                bm = resim.GetHbitmap(Color.FromArgb(0)); eski = SelectObject(dc, bm);
                var boyut = new Nokta { X = Width, Y = Height }; var sifir = new Nokta(); var k = new Karisim { Opaklik = opak, Bicim = 1 };
                UpdateLayeredWindow(Handle, ekran, IntPtr.Zero, ref boyut, dc, ref sifir, 0, ref k, 2);
            }
            finally { if (eski != IntPtr.Zero) SelectObject(dc, eski); if (bm != IntPtr.Zero) DeleteObject(bm); DeleteDC(dc); ReleaseDC(IntPtr.Zero, ekran); }
        }
    }

    // Tuş penceresinin görünüşü ve davranışı; değişiklik hemen uygulanır
    // Tuş penceresinin görünüşü, seçenekleri ve kısayolları; ana penceredeki sekme. Değişiklik hemen uygulanır
    class TusPencereAyar : Panel
    {
        public Action BoyutYaz, UstteYaz, Yerlesti;   // Yerlesti: pencereye eklendikten sonra kaydırma çubuğu hesaplanır
        public TusPencereAyar(TusAyar a, Action degisti, Func<string> kisayolHata)
        {
            Size = new Size(956, 432);
            // Üç sütun: Görünüm, Seçenekler, Kısayollar
            Func<int, int, string, Panel> sutun = (x, en, t) =>
            {
                var k = new Panel { Location = new Point(x, 0), Size = new Size(en, 432) };
                k.Paint += (o, e) => { using (var kalem = new Pen(Tema.Kenar)) e.Graphics.DrawRectangle(kalem, 0, 0, k.Width - 1, k.Height - 1); };
                k.Controls.Add(new Label { Text = t, Location = new Point(12, 8), AutoSize = true, Font = new Font("Segoe UI Semibold", 10f) });
                Controls.Add(k); return k;
            };
            var kutuG = sutun(0, 316, Dil.T("Görünüm", "Appearance", "Aussehen"));
            var kutuS = sutun(324, 316, Dil.T("Seçenekler", "Options", "Optionen"));
            var kutuK = sutun(648, 308, Dil.T("Kısayollar", "Hotkeys", "Tastenkürzel"));
            var kaydirma = new Panel { Location = new Point(1, 34), Size = new Size(306, 396) };
            kutuK.Controls.Add(kaydirma);
            int y = 40;
            Action<string> etiket = t => kutuG.Controls.Add(new Label { Text = t, Location = new Point(12, y + 3), AutoSize = true });
            Func<int, int, int, int, Action<int>, NumericUpDown> sayi = (x, min, max, v, f) =>
            {
                var n = new NumericUpDown { Location = new Point(x, y), Size = new Size(64, 26), Minimum = min, Maximum = max, Value = v };
                n.ValueChanged += (o, e) => { f((int)n.Value); degisti(); }; kutuG.Controls.Add(n); return n;
            };
            Label lbl = null;   // kısayol uyarısı
            // kısayol kutusu: tıklayıp tuşlara basılır, ✕ siler
            Action<Func<string>, Action<string>, int, int> kisaKutu = (al, yaz, x, yy) =>
            {
                var t = new TextBox { Location = new Point(x, yy), Size = new Size(90, 26), ReadOnly = true, Text = al() };
                var s = new Button { Text = "✕", Location = new Point(x + 92, yy), Size = new Size(26, 26), FlatStyle = FlatStyle.System };
                Action<string> ata = v => { yaz(v); t.Text = v; degisti(); if (lbl != null) lbl.Text = kisayolHata(); };
                t.KeyDown += (o, e) =>
                {
                    e.SuppressKeyPress = true;
                    if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu || e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin) return;
                    if (!e.Control && !e.Alt && !(e.KeyCode >= Keys.F1 && e.KeyCode <= Keys.F24)) { if (lbl != null) lbl.Text = Dil.T("Ctrl ya da Alt ile birlikte basın", "Press together with Ctrl or Alt", "Zusammen mit Strg oder Alt drücken"); return; }
                    ata((e.Control ? "Ctrl+" : "") + (e.Alt ? "Alt+" : "") + (e.Shift ? "Shift+" : "") + e.KeyCode);
                };
                s.Click += (o, e) => ata("");
                kaydirma.Controls.Add(t); kaydirma.Controls.Add(s);
            };
            var sifirlar = new List<Action>();
            Action<string, string, string, Action<string>> renk = (t, v, vars, f) =>
            {
                etiket(t);
                // v6.5: renk kodu görünür ve yapıştırılabilir bir kutu; yanındaki renkli düğme Windows renk penceresini açar
                var kod = new TextBox { Location = new Point(150, y), Size = new Size(76, 26), MaxLength = 9, CharacterCasing = CharacterCasing.Upper };
                var b = new Button { Location = new Point(232, y - 1), Size = new Size(28, 26), Tag = "sabit", FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
                string simdiki = Cikti.Hex(v, vars);
                Action<string> yaz = h => { simdiki = h; b.BackColor = ColorTranslator.FromHtml(h); if (Cikti.Hex(kod.Text, "") != h) kod.Text = h; };
                yaz(simdiki);
                Action<string> sec = h => { if (h == simdiki) return; yaz(h); f(h); degisti(); };
                kod.TextChanged += (o, e) => { if (kod.Text.Trim().TrimStart('#').Length == 6) { var h = Cikti.Hex(kod.Text, ""); if (h != "") sec(h); } };   // 6 hane yazılınca / yapıştırılınca uygulanır
                kod.Leave += (o, e) => { var h = Cikti.Hex(kod.Text, ""); if (h != "") sec(h); kod.Text = simdiki; };
                b.Click += (o, e) => { using (var d = new ColorDialog { FullOpen = true, Color = b.BackColor }) if (d.ShowDialog(FindForm()) == DialogResult.OK) sec("#" + d.Color.R.ToString("X2") + d.Color.G.ToString("X2") + d.Color.B.ToString("X2")); };
                var sifir = new Button { Text = "↺", Location = new Point(266, y), Size = new Size(30, 26), FlatStyle = FlatStyle.System }; Action don = () => { sec(Cikti.Hex(vars, vars)); kod.Text = simdiki; }; sifirlar.Add(don); sifir.Click += (o, e) => don();
                kutuG.Controls.Add(kod);
                kutuG.Controls.Add(b); kutuG.Controls.Add(sifir); y += 34;
            };
            etiket(Dil.T("Sütun × satır", "Columns × rows", "Spalten × Zeilen")); sayi(150, 1, TusAyar.EnCokSutun, a.Sutun, a.SutunDegistir); sayi(222, 1, TusAyar.EnCokSatir, a.Satir, a.SatirDegistir); y += 34;
            etiket(Dil.T("Tuş boyutu (px)", "Key size (px)", "Tastengröße (px)")); var nBoy = sayi(150, 40, 200, a.TusBoy, v => a.TusBoy = v); nBoy.Increment = 1; y += 34;
            BoyutYaz = () => { if (nBoy.Value != a.TusBoy) nBoy.Value = a.TusBoy; };
            etiket(Dil.T("Arka plan opaklığı", "Background opacity", "Hintergrund-Deckkraft"));
            var surgu = new TrackBar { Location = new Point(144, y), AutoSize = false, Size = new Size(122, 28), Minimum = 2, Maximum = 20, SmallChange = 1, LargeChange = 1, TickStyle = TickStyle.None, Value = Math.Max(2, Math.Min(20, (int)Math.Round(a.ArkaOpaklik / 5.0))) };
            var yuzde = new Label { Location = new Point(268, y + 3), AutoSize = true, Text = a.ArkaOpaklik + "%" };
            surgu.ValueChanged += (o, e) => { a.ArkaOpaklik = surgu.Value * 5; yuzde.Text = a.ArkaOpaklik + "%"; degisti(); };
            kutuG.Controls.Add(surgu); kutuG.Controls.Add(yuzde); y += 34;
            renk(Dil.T("Renk", "Color", "Farbe"), a.PencereZemini, TusAyar.PencereVarsayilan, v => a.CerceveRenk = v == TusAyar.PencereVarsayilan ? "" : v);
            renk(Dil.T("Kenar rengi", "Border color", "Randfarbe"), a.KenarRenk, "#BFBFBF", v => a.KenarRenk = v);
            etiket(Dil.T("Kenar kalınlığı (px)", "Border thickness (px)", "Randstärke (px)")); var nKalin = sayi(150, 0, 10, a.KenarKalin, v => a.KenarKalin = v); y += 34;
            var btnVars = new Button { Text = Dil.T("Varsayılan renklere dön", "Restore default colors", "Standardfarben"), Location = new Point(150, y), Size = new Size(154, 28), FlatStyle = FlatStyle.System };
            btnVars.Click += (o, e) => { foreach (var don in sifirlar) don(); nKalin.Value = 1; };
            kutuG.Controls.Add(btnVars); y += 34;
            etiket(Dil.T("Pencere opaklığı", "Window opacity", "Fenster-Deckkraft"));
            var surgu2 = new TrackBar { Location = new Point(144, y), AutoSize = false, Size = new Size(122, 28), Minimum = 4, Maximum = 20, SmallChange = 1, LargeChange = 1, TickStyle = TickStyle.None, Value = Math.Max(4, Math.Min(20, (int)Math.Round(a.Opaklik / 5.0))) };
            var yuzde2 = new Label { Location = new Point(268, y + 3), AutoSize = true, Text = a.Opaklik + "%" };
            surgu2.ValueChanged += (o, e) => { a.Opaklik = surgu2.Value * 5; yuzde2.Text = a.Opaklik + "%"; degisti(); };
            kutuG.Controls.Add(surgu2); kutuG.Controls.Add(yuzde2); y += 34;
            etiket(Dil.T("Pencerenin yeri", "Window position", "Fensterposition"));
            var yerSec = new ComboBox { Location = new Point(150, y), Width = 154, DropDownStyle = ComboBoxStyle.DropDownList };
            yerSec.Items.AddRange(new object[] { Dil.T("Olduğu yerde", "Stay in place", "Unverändert"), Dil.T("Sağ üst", "Top right", "Oben rechts"), Dil.T("Sol üst", "Top left", "Oben links"), Dil.T("Sağ alt", "Bottom right", "Unten rechts"), Dil.T("Sol alt", "Bottom left", "Unten links") });
            yerSec.SelectedIndex = a.KapaliYer; yerSec.SelectedIndexChanged += (o, e) => { a.KapaliYer = yerSec.SelectedIndex; degisti(); }; kutuG.Controls.Add(yerSec);

            // "Pencere" ve "Simge" sütunları: tikli satırlar o sağ tık menüsünde görünür
            Action<string, int> sutunAdi = (t, x) => kutuS.Controls.Add(new Label { Text = t, Location = new Point(x, 34), AutoSize = true, ForeColor = Tema.Ikincil, Font = new Font("Segoe UI", 8f) });
            sutunAdi(Dil.T("Pencere", "Window", "Fenster"), 6); sutunAdi(Dil.T("Simge", "Icon", "Symbol"), 52);
            var isaretler = new List<Action>();   // kısayolla değişen işaretler pencerede de güncellenir
            var hizalar = new List<Action>();   // yazısız menü tikleri daha kısa: satırın tik kutusuyla aynı üst ve yüksekliğe getirilir
            int yS = 54;
            Action<string, Func<bool>, Action<bool>, int> kutu = (t, v, f, i) =>
            {
                Func<int, bool, CheckBox> menuTiki = (x, simge) =>
                {
                    var mn = new CheckBox { Location = new Point(x, yS), AutoSize = true, Checked = !(simge ? a.SimgeGizli : a.MenuGizli).Contains(i) };
                    mn.CheckedChanged += (o, e) => { var gizli = simge ? a.SimgeGizli : a.MenuGizli; if (mn.Checked) gizli.Remove(i); else gizli.Add(i); degisti(); }; kutuS.Controls.Add(mn);
                    return mn;
                };
                var tikler = new[] { menuTiki(18, false), menuTiki(58, true) };
                var c = new CheckBox { Text = t, Location = new Point(90, yS), AutoSize = true, Checked = v() }; c.CheckedChanged += (o, e) => { f(c.Checked); degisti(); }; kutuS.Controls.Add(c);
                isaretler.Add(() => c.Checked = v());
                hizalar.Add(() => { foreach (var mn in tikler) { int en = mn.Width; mn.AutoSize = false; mn.SetBounds(mn.Left, c.Top, en, c.Height); } });
                yS += 30;
            };
            UstteYaz = () => { foreach (var x in isaretler) x(); };
            kutu(Dil.T("Çerçeve", "Frame", "Rahmen"), () => a.Cerceve, v => a.Cerceve = v, 0);
            kutu(Dil.T("Pencere düğmeleri", "Window buttons", "Fensterknöpfe"), () => a.Dugmeler, v => a.Dugmeler = v, 1);
            kutu(Dil.T("Arka plan", "Background", "Hintergrund"), () => a.ArkaPlan, v => a.ArkaPlan = v, 2);
            kutu(Dil.T("Sayfa adlarını kapat", "Turn off page names", "Seitennamen abschalten"), () => a.AdlarGizli, v => a.AdlarGizli = v, 3);
            kutu(Dil.T("Hep üstte", "Always on top", "Immer oben"), () => a.Ustte, v => a.Ustte = v, 4);
            kutu(Dil.T("Kısayolla farenin yanında aç", "Show at cursor (hotkey)", "Mit Kürzel am Mauszeiger"), () => a.Imlecte, v => a.Imlecte = v, 7);
            kutu(Dil.T("Boş tuşları gizle", "Hide unused keys", "Leere Tasten ausblenden"), () => a.BosGizle, v => a.BosGizle = v, 8);
            kutu(Dil.T("Fare çıkınca gizle", "Hide on leave", "Beim Verlassen ausblenden"), () => a.AyrilincaGizle, v => a.AyrilincaGizle = v, 9);
            kutu(Dil.T("Tuşa basınca gizle", "Hide on use", "Nach Tastendruck ausblenden"), () => a.KullanincaGizle, v => a.KullanincaGizle = v, 10);
            lbl = new Label { Location = new Point(12, 366), Size = new Size(292, 58), Tag = "sabit", ForeColor = Tema.Kirmizi }; kutuS.Controls.Add(lbl);

            // Kısayollar: önce pencereninkiler, altında sayfalar
            int yK = 0;
            Action<string, Func<string>, Action<string>> satir = (t, al, yaz) =>
            {
                kaydirma.Controls.Add(new Label { Text = t, Location = new Point(8, yK + 3), Size = new Size(160, 20), AutoEllipsis = true, UseMnemonic = false });
                kisaKutu(al, yaz, 170, yK); yK += 30;
            };
            Action<string, int> genel = (t, i) => satir(t, () => a.Kisa[i], v => a.Kisa[i] = v);
            genel(Dil.T("Tuş penceresi aç / gizle", "Show / hide buttons", "Tasten ein / aus"), 6);
            genel(Dil.T("Pencere ayarları", "Window settings", "Einstellungen"), 5);
            genel(Dil.T("Çerçeve", "Frame", "Rahmen"), 0);
            genel(Dil.T("Pencere düğmeleri", "Window buttons", "Fensterknöpfe"), 1);
            genel(Dil.T("Arka plan", "Background", "Hintergrund"), 2);
            genel(Dil.T("Sayfa adlarını kapat", "Turn off page names", "Seitennamen aus"), 3);
            genel(Dil.T("Hep üstte", "Always on top", "Immer oben"), 4);
            genel(Dil.T("Farenin yanında aç", "Show at cursor", "Am Mauszeiger"), 7);
            genel(Dil.T("Boş tuşları gizle", "Hide unused keys", "Leere Tasten aus"), 8);
            genel(Dil.T("Fare çıkınca gizle", "Hide on leave", "Beim Verlassen aus"), 9);
            genel(Dil.T("Tuşa basınca gizle", "Hide on use", "Nach Druck aus"), 10);
            kaydirma.Controls.Add(new Label { Text = Dil.T("Sayfalar", "Pages", "Seiten"), Location = new Point(8, yK + 8), AutoSize = true, Font = new Font("Segoe UI Semibold", 10f) }); yK += 36;
            var adlar = a.SayfaAdlari();
            for (int i = 0; i < adlar.Length; i++) { var bilgi = a.Bilgi(i); satir(adlar[i], () => bilgi.Kisayol, v => bilgi.Kisayol = v); }
            kaydirma.AutoScroll = true;
            Yerlesti = () => kaydirma.PerformLayout();
            HandleCreated += (o, e) => { Tema.KoyuKaydirma(kaydirma); kaydirma.PerformLayout(); foreach (var h in hizalar) h(); lbl.Text = kisayolHata(); };
        }

        // "Ctrl+Shift+Q" → RegisterHotKey değerleri; geçersizse false
        public static bool KisayolCoz(string s, out int mod, out int tus)
        {
            mod = 0; tus = 0; Keys k; var p = (s ?? "").Split('+'); if (p[0] == "") return false;
            foreach (var x in p.Take(p.Length - 1)) { if (x == "Alt") mod |= 1; else if (x == "Ctrl") mod |= 2; else if (x == "Shift") mod |= 4; else return false; }
            if (!Enum.TryParse(p[p.Length - 1], out k)) return false;
            tus = (int)k; return true;
        }
    }

    // ================= Güncelleme (soran) =================
    // Açılışta GitHub'daki son sürüme bir kez bakar. Yeni sürüm varsa başlıkta sarı bir bağlantı gösterir.
    // Asla kendiliğinden kurmaz: kullanıcı "Güncelle"ye basıp onaylarsa zip'i indirir, yeni exe'yi aynı klasöre koyar,
    // yeni programı açar ve eski exe'yi sildirir. Ayarlar (%APPDATA%) olduğu gibi kalır.
    // ================= Küçük JSON okuyucu (YouTube yanıtları için) =================
    static class Json
    {
        public static object Coz(string s) { int i = 0; var v = Deger(s, ref i); return v; }

        static void Bosluk(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Deger(string s, ref int i)
        {
            Bosluk(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON");
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++;
                Bosluk(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Bosluk(s, ref i); var k = Metin(s, ref i); Bosluk(s, ref i);
                    if (s[i] != ':') throw new FormatException("JSON"); i++;
                    d[k] = Deger(s, ref i); Bosluk(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new FormatException("JSON");
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++;
                Bosluk(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Deger(s, ref i)); Bosluk(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new FormatException("JSON");
                }
            }
            if (c == '"') return Metin(s, ref i);
            if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int b = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (b == i) throw new FormatException("JSON");
            return double.Parse(s.Substring(b, i - b), System.Globalization.CultureInfo.InvariantCulture);
        }

        static string Metin(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("JSON");
            var sb = new StringBuilder(); i++;
            while (true)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
        }

        // "a.b.c" yolundaki değer; yoksa null
        public static object Al(object o, string yol)
        {
            foreach (var p in yol.Split('.'))
            {
                var d = o as Dictionary<string, object>;
                if (d == null || !d.TryGetValue(p, out o)) return null;
            }
            return o;
        }

        public static string Yazi(object o, string yol) { var v = Al(o, yol); return v == null ? null : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture); }
        public static List<object> Dizi(object o, string yol) { return Al(o, yol) as List<object> ?? new List<object>(); }
    }

    // ================= Home Assistant (v1.16): REST API, uzun süreli erişim anahtarıyla =================
    static class HomeAssistant
    {
        public static string Adres = "", Anahtar = "";   // anahtar yalnız bu Windows kullanıcısının açabileceği biçimde saklanır
        public class Varlik { public string Id = "", Ad = "", Durum = "", Birim = "", Adim = "", EnAz = "", EnCok = ""; public override string ToString() { return (Ad == "" ? Id : Ad) + "  ·  " + Alan(Id); } }
        public static readonly string[] Alanlar = { "light", "switch", "input_boolean", "fan", "scene", "script", "automation", "button", "input_button", "cover", "lock", "media_player", "vacuum", "climate", "humidifier", "siren", "camera", "sensor", "number", "input_number", "input_datetime" };
        public static string Alan(string id) { int i = (id ?? "").IndexOf('.'); return i < 0 ? "" : id.Substring(0, i); }
        public static bool Ayarli { get { return Adres != "" && Anahtar != ""; } }
        // Kilit ve perde / garaj kapısı yanlışlıkla açılmasın: basılı tutulur
        public static bool Tutulur(string id) { var a = Alan(id); return a == "lock" || a == "cover"; }
        // Sahne, betik, düğme: açık / kapalı durumu yoktur
        public static bool Durumsuz(string id) { var a = Alan(id); return a == "scene" || a == "script" || a == "button" || a == "input_button" || a == "camera"; }
        public static bool Kamera(string id) { return Alan(id) == "camera"; }
        public static bool Acik(string durum) { return durum == "on" || durum == "open" || durum == "opening" || durum == "unlocked" || durum == "playing" || durum == "cleaning" || durum == "heat" || durum == "cool" || durum == "auto" || durum == "heat_cool"; }
        public static string Servis(string id, string durum)
        {
            var a = Alan(id);
            return a + "/" + (a == "scene" || a == "script" ? "turn_on" : a == "button" || a == "input_button" ? "press" : a == "automation" ? "toggle"
                : a == "lock" ? (durum == "locked" ? "unlock" : "lock") : a == "vacuum" ? (durum == "cleaning" ? "return_to_base" : "start") : "toggle");
        }
        // "homeassistant.local:8123/lovelace/0" → "http://homeassistant.local:8123"
        public static string Kok(string adres)
        {
            var a = (adres ?? "").Trim(); if (a == "") return "";
            if (a.IndexOf("://", StringComparison.Ordinal) < 0) a = "http://" + a;
            Uri u; return Uri.TryCreate(a, UriKind.Absolute, out u) && (u.Scheme == "http" || u.Scheme == "https") ? u.GetLeftPart(UriPartial.Authority) : "";
        }
        public static string Sifrele(string acik)
        {
            if (acik == "") return "";
            try { return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(acik), null, DataProtectionScope.CurrentUser)); } catch { return ""; }
        }
        public static string Coz(string kapali)
        {
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(kapali), null, DataProtectionScope.CurrentUser)); } catch { return ""; }
        }
        static HttpWebRequest IstekAc(string adres, string anahtar, string yol, string govde)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            var r = (HttpWebRequest)WebRequest.Create(Kok(adres) + yol);
            r.Timeout = 5000; r.ReadWriteTimeout = 5000; r.AllowAutoRedirect = false;
            r.Headers["Authorization"] = "Bearer " + anahtar; r.ContentType = "application/json";
            if (govde != null) { r.Method = "POST"; var b = Encoding.UTF8.GetBytes(govde); using (var y = r.GetRequestStream()) y.Write(b, 0, b.Length); }
            return r;
        }
        static string Istek(string adres, string anahtar, string yol, string govde)
        {
            var r = IstekAc(adres, anahtar, yol, govde);
            using (var c = (HttpWebResponse)r.GetResponse())
            {
                if (c.StatusCode != HttpStatusCode.OK && c.StatusCode != HttpStatusCode.Created) throw new WebException("HTTP " + (int)c.StatusCode);
                using (var o = new StreamReader(c.GetResponseStream(), Encoding.UTF8)) return o.ReadToEnd();
            }
        }
        // Kameranın o anki karesi (JPEG); büyük kare 960 piksele küçültülür
        public static Bitmap KareAl(string adres, string anahtar, string id)
        {
            var r = IstekAc(adres, anahtar, "/api/camera_proxy/" + Uri.EscapeDataString(id), null);
            using (var c = (HttpWebResponse)r.GetResponse())
            using (var m = new MemoryStream())
            {
                using (var o = c.GetResponseStream()) o.CopyTo(m);
                m.Position = 0;
                using (var b = new Bitmap(m)) { int en = Math.Min(960, b.Width); return new Bitmap(b, en, Math.Max(1, b.Height * en / b.Width)); }
            }
        }
        // Kamera açılırken yeni görüntü istenir. Blink kameraları son çektiği resmi verir: önce yeni resim çektirilir.
        public static void Tazele(string adres, string anahtar, string id, int bekle)
        {
            string govde = "{\"entity_id\":\"" + id.Replace("\\", "").Replace("\"", "") + "\"}";
            var durum = Json.Coz(Istek(adres, anahtar, "/api/states/" + Uri.EscapeDataString(id), null));
            if (Json.Yazi(durum, "attributes.brand") == "Blink")
            {
                try { Istek(adres, anahtar, "/api/services/blink/trigger_camera", govde); } catch (WebException) { }
                Thread.Sleep(bekle);
            }
            Istek(adres, anahtar, "/api/services/homeassistant/update_entity", govde);
        }
        public static void TazeleIste(string id)
        {
            if (!Ayarli) return;
            string a = Adres, k = Anahtar;
            ThreadPool.QueueUserWorkItem(o => { try { Tazele(a, k, id, 5000); } catch { } });
        }

        // Yeni kare arka planda gelir; eskisi yalnız çizen (arayüz) iş parçacığında atılır
        class Goruntu { public Bitmap Simdiki, Yeni; public DateTime Son; public bool Aliniyor; }
        static readonly Dictionary<string, Goruntu> goruntuler = new Dictionary<string, Goruntu>();
        public static Bitmap Kare(string id)
        {
            lock (goruntuler)
            {
                Goruntu g; if (!goruntuler.TryGetValue(id, out g)) return null;
                if (g.Yeni != null) { if (g.Simdiki != null) g.Simdiki.Dispose(); g.Simdiki = g.Yeni; g.Yeni = null; }
                return g.Simdiki;
            }
        }
        // En son karesi "ms"den eskiyse yenisini ister
        public static void KareIste(string id, int ms)
        {
            if (!Ayarli) return;
            Goruntu g;
            lock (goruntuler)
            {
                if (!goruntuler.TryGetValue(id, out g)) goruntuler[id] = g = new Goruntu();
                if (g.Aliniyor || (DateTime.UtcNow - g.Son).TotalMilliseconds < ms) return;
                g.Aliniyor = true; g.Son = DateTime.UtcNow;
            }
            string a = Adres, k = Anahtar;
            ThreadPool.QueueUserWorkItem(o =>
            {
                Bitmap b = null;
                try { b = KareAl(a, k, id); } catch { }
                lock (goruntuler) { g.Aliniyor = false; if (b != null) { if (g.Yeni != null) g.Yeni.Dispose(); g.Yeni = b; } }
                if (b != null) VmixMotor.Surum++;
            });
        }
        static Varlik Oku(object o)
        {
            var oz = Json.Al(o, "attributes") as Dictionary<string, object>; object ad = null; if (oz != null) oz.TryGetValue("friendly_name", out ad);
            Func<string, string> al = k => { object v = null; if (oz != null) oz.TryGetValue(k, out v); return Convert.ToString(v, CultureInfo.InvariantCulture) ?? ""; };
            return new Varlik { Id = Json.Yazi(o, "entity_id") ?? "", Ad = Convert.ToString(ad) ?? "", Durum = Json.Yazi(o, "state") ?? "", Birim = al("unit_of_measurement"), Adim = al("step"), EnAz = al("min"), EnCok = al("max") };
        }
        // Cihazların kendi ayar / bilgi anahtarları (otomatik güncelleme, otomatik kapanma…) ve gizlenenler listede çıkmaz.
        // Bu bilgi yalnız websocket'teki varlık kaydında var; alınamazsa liste süzülmeden gösterilir.
        public static HashSet<string> AyarVarliklari(string json)
        {
            var l = new HashSet<string>();
            var hepsi = Json.Dizi(Json.Coz(json), "result.entities").ToList();
            // Süpürge cihazının düğmeleri de (Find me, Go home…) süpürgeyle birlikte çıkar
            var supurge = new HashSet<string>(hepsi.Where(x => (Json.Yazi(x, "ei") ?? "").StartsWith("vacuum.")).Select(x => Json.Yazi(x, "di")).Where(d => !string.IsNullOrEmpty(d)));
            foreach (var x in hepsi)
                if (Json.Al(x, "ec") != null || Json.Yazi(x, "hb") == "True" || supurge.Contains(Json.Yazi(x, "di") ?? "")) l.Add(Json.Yazi(x, "ei") ?? "");
            return l;
        }
        static HashSet<string> Gizlenecekler(string adres, string anahtar)
        {
            try
            {
                using (var ws = new ClientWebSocket())
                using (var sure = new CancellationTokenSource(5000))
                {
                    var kok = Kok(adres);
                    ws.ConnectAsync(new Uri("ws" + kok.Substring(4) + "/api/websocket"), sure.Token).GetAwaiter().GetResult();
                    Func<string> al = () =>
                    {
                        var m = new MemoryStream(); var parca = new byte[65536]; WebSocketReceiveResult r;
                        do
                        {
                            r = ws.ReceiveAsync(new ArraySegment<byte>(parca), sure.Token).GetAwaiter().GetResult();
                            m.Write(parca, 0, r.Count);
                            if (r.MessageType == WebSocketMessageType.Close || m.Length > 20000000) throw new IOException("websocket");
                        } while (!r.EndOfMessage);
                        return Encoding.UTF8.GetString(m.ToArray());
                    };
                    Action<string> ver = yazi => ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(yazi)), WebSocketMessageType.Text, true, sure.Token).GetAwaiter().GetResult();
                    al();
                    ver("{\"type\":\"auth\",\"access_token\":\"" + anahtar.Replace("\\", "").Replace("\"", "") + "\"}");
                    if (Json.Yazi(Json.Coz(al()), "type") != "auth_ok") return new HashSet<string>();
                    ver("{\"id\":1,\"type\":\"config/entity_registry/list_for_display\"}");
                    return AyarVarliklari(al());
                }
            }
            catch { return new HashSet<string>(); }
        }

        public static List<Varlik> Listele(string adres, string anahtar)
        {
            var l = Json.Coz(Istek(adres, anahtar, "/api/states", null)) as List<object> ?? new List<object>();
            var gizli = Gizlenecekler(adres, anahtar);
            return l.Select(Oku).Where(v => Alanlar.Contains(Alan(v.Id)) && Alan(v.Id) != "vacuum" && !gizli.Contains(v.Id)).OrderBy(v => Array.IndexOf(Alanlar, Alan(v.Id))).ThenBy(v => v.Ad == "" ? v.Id : v.Ad, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        // Cihaz listesi: ayar sekmesindeki kutu için arka planda alınır
        public static List<Varlik> Liste; public static string ListeHatasi = ""; static int aliyor; static DateTime sonDeneme;
        public static void ListeIste(Action bitti, bool hemen)
        {
            if (!Ayarli || !hemen && (Liste != null || (DateTime.UtcNow - sonDeneme).TotalSeconds < 10) || Interlocked.CompareExchange(ref aliyor, 1, 0) != 0) return;
            sonDeneme = DateTime.UtcNow; string a = Adres, k = Anahtar;
            ThreadPool.QueueUserWorkItem(o =>
            {
                try { var l = Listele(a, k); lock (durumlar) foreach (var v in l) durumlar[v.Id] = v; Liste = l; ListeHatasi = ""; }
                catch (Exception ex) { ListeHatasi = ex.Message; }
                finally { Interlocked.Exchange(ref aliyor, 0); }
                try { bitti(); } catch { }
            });
        }

        // Görünen tuşların durumu ~2 saniyede bir arka planda sorulur; değişince tuşlar yeniden çizilir
        static readonly Dictionary<string, Varlik> durumlar = new Dictionary<string, Varlik>();
        static int soruyor; static DateTime sonBakis; static string sonImza = "";
        public static Varlik Bak(string id) { lock (durumlar) { Varlik v; return durumlar.TryGetValue(id, out v) ? v : null; } }
        static bool Sor(string a, string k, string id)
        {
            Varlik yeni = null;
            try { yeni = Oku(Json.Coz(Istek(a, k, "/api/states/" + Uri.EscapeDataString(id), null))); }
            catch { }
            lock (durumlar)
            {
                Varlik eski; durumlar.TryGetValue(id, out eski);
                if (yeni == null) { durumlar.Remove(id); return eski != null; }
                durumlar[id] = yeni; return eski == null || eski.Durum != yeni.Durum;
            }
        }
        public static void Izle(string[] idler)
        {
            string imza = string.Join(",", idler);
            if (idler.Length == 0 || !Ayarli || AnaForm.Demo) return;
            if (imza == sonImza && (DateTime.UtcNow - sonBakis).TotalSeconds < 2) return;
            if (Interlocked.CompareExchange(ref soruyor, 1, 0) != 0) return;
            sonImza = imza; sonBakis = DateTime.UtcNow; string a = Adres, k = Anahtar;
            ThreadPool.QueueUserWorkItem(o =>
            {
                try { bool degisti = false; foreach (var id in idler) degisti |= Sor(a, k, id); if (degisti) VmixMotor.Surum++; }
                finally { Interlocked.Exchange(ref soruyor, 0); }
            });
        }
        // ---- İki betikli aç/kapat, gösterge, +/− ve DMX Lamba tuşları. Tuşun Giris'i: kimlikler ";" ile
        public static string[] Parcalar(string giris) { return (giris ?? "").Split(';'); }
        public static string Ilk(string giris) { return Parcalar(giris)[0]; }
        public static string ParcaYaz(string giris, int no, string deger)
        {
            var l = Parcalar(giris).ToList(); while (l.Count <= no) l.Add("");
            l[no] = deger; while (l.Count > 1 && l[l.Count - 1] == "") l.RemoveAt(l.Count - 1);
            return string.Join(";", l);
        }
        // Bir işlevin cihaz listesinde hangi tür cihazlar çıkar
        public static bool Uyar(string gecis, string id)
        {
            var a = Alan(id);
            if (gecis == "gosterge") return a == "sensor" || a == "number" || a == "input_number";
            if (gecis == "arti" || gecis == "eksi") return a == "number" || a == "input_number" || a == "input_datetime";
            return a != "sensor" && a != "number" && a != "input_number" && a != "input_datetime";
        }
        // DMX: +/− tuşlarının hangi lambayı değiştireceği (1, 2, 3 = ikisi)
        public static int Lamba = 1;
        public static void LambaSec() { Lamba = Lamba % 3 + 1; }
        public static string LambaAdi { get { return Lamba == 3 ? Dil.T("Hepsi", "Both", "Beide") : Lamba.ToString(); } }
        public static string[] Hedefler(string giris)
        {
            var p = Parcalar(giris); if (p.Length < 2 || p[1] == "") return new[] { p[0] };
            return Lamba == 3 ? new[] { p[0], p[1] } : new[] { p[Lamba - 1] };
        }
        static double Sayi(string s, double yoksa) { double d; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : yoksa; }
        // Sayı ya da saat ("07:30:00", gece yarısından dakika olarak)
        public static bool DegerOku(string id, string durum, out double v)
        {
            v = 0;
            if (Alan(id) == "input_datetime")
            {
                var m = Regex.Match(durum ?? "", @"(\d{1,2}):(\d{2})(:\d{2})?$");
                if (!m.Success) return false;
                v = int.Parse(m.Groups[1].Value) * 60 + int.Parse(m.Groups[2].Value); return true;
            }
            return double.TryParse(durum, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
        public static string DegerYazi(string id, double v, string birim)
        {
            if (Alan(id) == "input_datetime") return ((int)v / 60).ToString("00") + ":" + ((int)v % 60).ToString("00");
            var s = Math.Round(v, 1).ToString("0.#", CultureInfo.CurrentCulture);
            return birim == "°C" || birim == "°F" ? s + "°" : s + birim;
        }
        // Bir basışta yeni değer: saat 5 dakika, input_number kendi adımı, DMX 5; tuşta adım yazılıysa o
        public static double Yeni(Varlik v, double simdi, int yon, int adim)
        {
            bool saat = Alan(v.Id) == "input_datetime";
            double a = adim > 0 ? adim : saat ? 5 : Alan(v.Id) == "input_number" ? Sayi(v.Adim, 1) : 5;
            double y = simdi + yon * a;
            if (saat) return (y % 1440 + 1440) % 1440;
            return Math.Round(Math.Min(Sayi(v.EnCok, 255), Math.Max(Sayi(v.EnAz, 0), y)), 2);
        }
        public static KeyValuePair<string, string> DegerIstegi(string id, double v)
        {
            var e = "{\"entity_id\":\"" + id.Replace("\\", "").Replace("\"", "") + "\",";
            if (Alan(id) == "input_datetime") return new KeyValuePair<string, string>("input_datetime/set_datetime", e + "\"time\":\"" + DegerYazi(id, v, "") + ":00\"}");
            return new KeyValuePair<string, string>(Alan(id) + "/set_value", e + "\"value\":" + v.ToString(CultureInfo.InvariantCulture) + "}");
        }
        // Art arda basışta Home Assistant'ın eski değeri döndürmesi basışı yutmasın: son gönderilen 3 saniye esas alınır
        static readonly Dictionary<string, KeyValuePair<double, DateTime>> gonderilen = new Dictionary<string, KeyValuePair<double, DateTime>>();
        static readonly object gonderKilidi = new object();
        static bool Bekleyen(string id, out double v)
        {
            lock (gonderilen)
            {
                KeyValuePair<double, DateTime> x; v = 0;
                if (!gonderilen.TryGetValue(id, out x) || (DateTime.UtcNow - x.Value).TotalSeconds > 3) return false;
                v = x.Key; return true;
            }
        }
        // Tuşta yazan değer; bilinmiyorsa "--"
        public static string Deger(string id)
        {
            var x = Bak(id); double v;
            if (x == null || x.Durum == "unavailable" || x.Durum == "unknown") return "--";
            if (Bekleyen(id, out v)) return DegerYazi(id, v, x.Birim);
            return DegerOku(id, x.Durum, out v) ? DegerYazi(id, v, x.Birim) : x.Durum;
        }
        public static void Degistir(string giris, int yon, int adim, Action hata)
        {
            var idler = Hedefler(giris);
            if (!Ayarli || idler[0] == "") { hata(); return; }
            string a = Adres, k = Anahtar;
            ThreadPool.QueueUserWorkItem(o =>
            {
                try
                {
                    lock (gonderKilidi)
                        foreach (var id in idler)
                        {
                            var x = Oku(Json.Coz(Istek(a, k, "/api/states/" + Uri.EscapeDataString(id), null)));
                            lock (durumlar) durumlar[id] = x;
                            double v; if (!Bekleyen(id, out v) && !DegerOku(id, x.Durum, out v)) { hata(); continue; }
                            v = Yeni(x, v, yon, adim);
                            var i = DegerIstegi(id, v);
                            Istek(a, k, "/api/services/" + i.Key, i.Value);
                            lock (gonderilen) gonderilen[id] = new KeyValuePair<double, DateTime>(v, DateTime.UtcNow);
                            VmixMotor.Surum++;
                        }
                }
                catch { hata(); }
            });
        }
        // Giris: "durum cihazı;açma betiği;kapatma betiği"
        public static void BetikBas(string giris, Action hata)
        {
            var p = Parcalar(giris);
            if (!Ayarli || p.Length < 3 || p[0] == "" || p[1] == "" || p[2] == "") { hata(); return; }
            string a = Adres, k = Anahtar;
            ThreadPool.QueueUserWorkItem(o =>
            {
                try
                {
                    var durum = Oku(Json.Coz(Istek(a, k, "/api/states/" + Uri.EscapeDataString(p[0]), null))).Durum;
                    if (durum == "unavailable" || durum == "unknown" || !Calistir(a, k, durum == "off" ? p[1] : p[2])) { hata(); return; }
                    Thread.Sleep(300); if (Sor(a, k, p[0])) VmixMotor.Surum++;
                }
                catch { hata(); }
            });
        }
        public static bool Calistir(string adres, string anahtar, string id)
        {
            try
            {
                var durum = Alan(id) == "lock" || Alan(id) == "vacuum" ? Oku(Json.Coz(Istek(adres, anahtar, "/api/states/" + Uri.EscapeDataString(id), null))).Durum : "";
                Istek(adres, anahtar, "/api/services/" + Servis(id, durum), "{\"entity_id\":\"" + id.Replace("\\", "").Replace("\"", "") + "\"}");
                return true;
            }
            catch { return false; }
        }
        public static void Bas(string id, Action hata)
        {
            if (!Ayarli || id == "") { hata(); return; }
            string a = Adres, k = Anahtar;
            ThreadPool.QueueUserWorkItem(o => { if (!Calistir(a, k, id)) hata(); else { Thread.Sleep(300); if (Sor(a, k, id)) VmixMotor.Surum++; } });
        }
    }

    // Kameranın büyük penceresi: kare kare yenilenir
    class KameraForm : Form
    {
        readonly string id; readonly System.Windows.Forms.Timer saat; Bitmap cizilen; bool boyutlandi;
        public KameraForm(string id, string ad)
        {
            this.id = id; Text = ad != "" ? ad : id; BackColor = Color.Black; ClientSize = new Size(640, 360); MinimumSize = new Size(240, 180);
            StartPosition = FormStartPosition.CenterScreen; TopMost = true; DoubleBuffered = true; ResizeRedraw = true; ShowInTaskbar = true;
            saat = new System.Windows.Forms.Timer { Interval = 100 };
            saat.Tick += (o, e) => Yenile();
            saat.Start(); FormClosed += (o, e) => saat.Dispose();
            Yenile();
        }
        void Yenile()
        {
            if (WindowState == FormWindowState.Minimized) return;
            HomeAssistant.KareIste(id, 700);
            var b = HomeAssistant.Kare(id); if (b == cizilen) return;
            cizilen = b;
            if (!boyutlandi && b != null) { boyutlandi = true; ClientSize = new Size(640, Math.Max(160, Math.Min(720, 640 * b.Height / b.Width))); }
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var b = HomeAssistant.Kare(id); cizilen = b;
            if (b == null)
            {
                TextRenderer.DrawText(e.Graphics, Dil.T("Görüntü bekleniyor…", "Waiting for the picture…", "Warte auf das Bild…"), Font, ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            float o = Math.Min(ClientSize.Width / (float)b.Width, ClientSize.Height / (float)b.Height);
            e.Graphics.DrawImage(b, (ClientSize.Width - b.Width * o) / 2, (ClientSize.Height - b.Height * o) / 2, b.Width * o, b.Height * o);
        }
    }

    // ================= Kılavuz: kilavuz/{tr,en,de}.md programın içinde, programın dilinde açılır =================
    static class Kilavuz
    {
        public static string Md(string kod)
        {
            try
            {
                var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("kilavuz-" + kod + ".md");
                if (s == null) return null;
                using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
            }
            catch { return null; }
        }

        static string Esc(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;"); }

        static string Satir(string s)
        {
            s = Esc(s);
            s = Regex.Replace(s, @"`([^`]+)`", "<code>$1</code>");
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "<b>$1</b>");
            s = Regex.Replace(s, @"\[([^\]]+)\]\(([^)\s]+)\)", "<a href=\"$2\">$1</a>");
            return s;
        }

        // Kılavuzda kullanılan kadar Markdown: başlık {#id}, paragraf, liste, tablo, kod, alıntı. Resimler programda gösterilmez.
        public static string Html(string md)
        {
            var sb = new StringBuilder();
            var para = new List<string>(); string liste = null; List<string[]> tablo = null; bool kod = false;
            Action kapat = () =>
            {
                if (para.Count > 0) { sb.Append("<p>").Append(string.Join(" ", para)).Append("</p>\n"); para.Clear(); }
                if (liste != null) { sb.Append("</").Append(liste).Append(">\n"); liste = null; }
                if (tablo != null)
                {
                    sb.Append("<table>");
                    for (int i = 0; i < tablo.Count; i++)
                    {
                        sb.Append("<tr>");
                        foreach (var c in tablo[i]) sb.Append(i == 0 ? "<th>" : "<td>").Append(Satir(c)).Append(i == 0 ? "</th>" : "</td>");
                        sb.Append("</tr>");
                    }
                    sb.Append("</table>\n"); tablo = null;
                }
            };
            foreach (var ham in (md ?? "").Replace("\r", "").Split('\n'))
            {
                if (kod) { if (ham.StartsWith("```")) { sb.Append("</pre>\n"); kod = false; } else sb.Append(Esc(ham)).Append("\n"); continue; }
                if (ham.StartsWith("```")) { kapat(); sb.Append("<pre>"); kod = true; continue; }
                string t = ham.Trim();
                if (t == "") { kapat(); continue; }
                var m = Regex.Match(t, @"^(#{1,3})\s+(.*?)(?:\s+\{#([\w-]+)\})?$");
                if (m.Success)
                {
                    kapat(); int n = m.Groups[1].Length;
                    sb.Append("<h").Append(n).Append(m.Groups[3].Success ? " id=\"" + m.Groups[3].Value + "\"" : "").Append(">").Append(Satir(m.Groups[2].Value)).Append("</h").Append(n).Append(">\n");
                    continue;
                }
                if (t.StartsWith("|"))
                {
                    if (tablo == null) { kapat(); tablo = new List<string[]>(); }
                    var h = t.Trim('|').Split('|').Select(x => x.Trim()).ToArray();
                    if (!h.All(x => Regex.IsMatch(x, @"^:?-+:?$"))) tablo.Add(h);
                    continue;
                }
                if (Regex.IsMatch(t, @"^!\[[^\]]*\]\([^)]+\)$")) { kapat(); continue; }
                m = Regex.Match(t, @"^([-*]|\d+\.)\s+(.*)$");
                if (m.Success)
                {
                    string tur = char.IsDigit(m.Groups[1].Value[0]) ? "ol" : "ul";
                    if (liste != tur) { kapat(); sb.Append("<").Append(tur).Append(">\n"); liste = tur; }
                    sb.Append("<li>").Append(Satir(m.Groups[2].Value)).Append("</li>\n");
                    continue;
                }
                if (t.StartsWith(">")) { kapat(); sb.Append("<blockquote>").Append(Satir(t.TrimStart('>').Trim())).Append("</blockquote>\n"); continue; }
                if (liste != null || tablo != null) kapat();
                para.Add(Satir(t));
            }
            kapat();
            if (kod) sb.Append("</pre>\n");
            return sb.ToString();
        }

        public static string Sayfa(string md, bool koyu)
        {
            string z = koyu ? "#1c1e22" : "#f4f7fb", y = koyu ? "#26292e" : "#ffffff", m = koyu ? "#e4e8ee" : "#283241", k = koyu ? "#4e545e" : "#c8cdd4", a = koyu ? "#9fd0ff" : "#1565c0", kz = koyu ? "#16181c" : "#eef2f7";
            return "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta http-equiv=\"X-UA-Compatible\" content=\"IE=edge\"><style>" +
                "body{margin:0;background:" + z + ";color:" + m + ";font:15px/1.55 'Segoe UI',sans-serif}" +
                ".s{max-width:760px;margin:0 auto;padding:18px 26px 40px;background:" + y + ";min-height:100%}" +
                "h1{font:600 24px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:6px 0 4px;color:#1e90ff}" +
                "h2{font:600 19px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:28px 0 8px;padding-top:12px;border-top:1px solid " + k + "}" +
                "h3{font:600 16px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:18px 0 6px}" +
                "a{color:" + a + "}code{font:13px Consolas,monospace;background:" + kz + ";padding:1px 4px;border-radius:3px}" +
                "pre{font:13px/1.45 Consolas,monospace;background:" + kz + ";border:1px solid " + k + ";padding:10px 12px;overflow:auto}" +
                "table{border-collapse:collapse;width:100%;margin:8px 0}th,td{border:1px solid " + k + ";padding:6px 8px;text-align:left;vertical-align:top}th{background:" + kz + "}" +
                "blockquote{margin:12px 0;padding:8px 12px;border-left:4px solid #1e90ff;background:" + kz + "}li{margin:3px 0}" +
                "</style></head><body><div class=\"s\">" + Html(md) + "</div></body></html>";
        }
    }

    class KilavuzForm : Form
    {
        static KilavuzForm acik;
        readonly WebBrowser wb;
        string bekleyen;

        public static void Goster(string bolum)
        {
            if (acik == null || acik.IsDisposed) { acik = new KilavuzForm(); acik.Show(); }
            else { if (acik.WindowState == FormWindowState.Minimized) acik.WindowState = FormWindowState.Normal; acik.Activate(); }
            acik.Git(bolum);
        }

        KilavuzForm()
        {
            Text = Dil.T("Kılavuz", "Manual", "Handbuch") + " · " + AnaForm.Baslik;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(860, Math.Min(820, Screen.PrimaryScreen.WorkingArea.Height - 40));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            wb = new WebBrowser { Dock = DockStyle.Fill, IsWebBrowserContextMenuEnabled = false, AllowWebBrowserDrop = false, ScriptErrorsSuppressed = true };
            wb.Navigating += (o, e) =>
            {
                string u = e.Url.ToString();
                if (u.StartsWith("http") || u.StartsWith("mailto:")) { e.Cancel = true; AnaForm.Ac(u); }
                else if (u.Contains("#")) { e.Cancel = true; Kaydir(u.Substring(u.IndexOf('#') + 1)); }
            };
            wb.DocumentCompleted += (o, e) => { if (bekleyen != null) { Kaydir(bekleyen); bekleyen = null; } };
            Controls.Add(wb);
            Tema.Uygula(this);
            string md = Kilavuz.Md(Dil.Kodlar[Dil.K]) ?? Kilavuz.Md("tr") ?? "# " + AnaForm.Baslik;
            wb.DocumentText = Kilavuz.Sayfa(md, Tema.Koyu);
        }

        void Git(string b)
        {
            if (string.IsNullOrEmpty(b)) return;
            if (wb.ReadyState == WebBrowserReadyState.Complete && wb.Document != null) Kaydir(b); else bekleyen = b;
        }

        void Kaydir(string b) { try { var el = wb.Document.GetElementById(b); if (el != null) el.ScrollIntoView(true); } catch { } }
    }

    // v3.8: Windows açılınca başlat (yalnız bu kullanıcı, HKCU Run)
    static class WindowsBaslat
    {
        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Onayli = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        internal static string Ad = "Technoscope Deck";
        static string Kayitli()
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Run)) return k == null ? null : k.GetValue(Ad) as string;
        }
        public static bool Acik { get { try { return Kayitli() != null; } catch { return false; } } }
        public const string Arg = "--acilis";   // programı Windows'un açtığını belli eder
        // Kayıttaki satırdan exe yolu: "C:\...\Deck.exe" --acilis (eski kayıtlarda ek yoktur)
        internal static string Yol(string v) { v = v.Trim(); int i = v.StartsWith("\"") ? v.IndexOf('"', 1) : -1; return i > 0 ? v.Substring(1, i - 1) : v; }
        public static void Ayarla(bool ac)
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Run))
                if (ac) k.SetValue(Ad, "\"" + Application.ExecutablePath + "\" " + Arg); else k.DeleteValue(Ad, false);
            // Görev Yöneticisi'nden kapatılmışsa işaret yeniden açar
            if (ac) using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Onayli, true)) if (k != null) k.DeleteValue(Ad, false);
        }
        // Güncelleme exe'nin adını değiştirir: kayıt eski ya da artık olmayan dosyayı gösteriyorsa bu exe'ye çevrilir
        public static void Duzelt(string eski = null)
        {
            try
            {
                var v = Kayitli(); if (v == null) return;
                var yol = Yol(v);
                if (!File.Exists(yol) || eski != null && string.Equals(yol, eski, StringComparison.OrdinalIgnoreCase)) Ayarla(true);
            }
            catch { }
        }
    }

    static class Guncelleme
    {
        const string Repo = "Technoscope-Tv/technoscope-deck";
        static readonly object kilit = new object();
        static bool soruldu, indiriliyor;
        static string yeniSurum, zipAdres, sayfaAdres;
        static Action bulundu;

        internal static bool TestModu()
        {
            foreach (var a in Environment.GetCommandLineArgs()) if (a == "--selftest" || a == "--ekran") return true;
            return false;
        }

        // Yeni sürüm açılınca eskisini siler (eski program kapanana kadar birkaç saniye dener)
        public static void EskiyiSil()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--eskisini-sil");
            if (!TestModu()) WindowsBaslat.Duzelt(i >= 0 && i + 1 < args.Length ? args[i + 1] : null);
            if (i < 0 || i + 1 >= args.Length) return;
            string eski = args[i + 1];
            if (string.Equals(Path.GetFullPath(eski), Path.GetFullPath(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase)) return;
            new Thread(() =>
            {
                KisayollariDuzelt(eski, Application.ExecutablePath);
                try { KisayoluAdlandir(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)); } catch { }
                for (int k = 0; k < 60; k++)
                {
                    try { if (!File.Exists(eski)) return; File.Delete(eski); return; }
                    catch { Thread.Sleep(500); }
                }
            }) { IsBackground = true }.Start();
        }

        // v3.15: güncellemeden sonra masaüstündeki kısayollar yeni exe'yi göstersin.
        // Hedefi eski exe olan ya da aynı klasörde artık olmayan eski bir sürümü (Technoscope_Deck_vX.Y.exe) gösteren kısayollar çevrilir.
        static void KisayollariDuzelt(string eski, string yeni)
        {
            try
            {
                var t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return;
                string yeniTam = Path.GetFullPath(yeni), eskiTam = Path.GetFullPath(eski), klasor = Path.GetDirectoryName(yeniTam);
                Func<string, string> kok = ad => Regex.Replace(Path.GetFileNameWithoutExtension(ad), @"_v\d+(\.\d+)*(_yeni)?$", "", RegexOptions.IgnoreCase);
                string urun = kok(yeniTam);
                Func<string, bool> eskiMi = h =>
                {
                    if (string.IsNullOrEmpty(h)) return false;
                    string tam = Path.GetFullPath(h);
                    if (string.Equals(tam, yeniTam, StringComparison.OrdinalIgnoreCase)) return false;
                    if (string.Equals(tam, eskiTam, StringComparison.OrdinalIgnoreCase)) return true;
                    return string.Equals(Path.GetDirectoryName(tam), klasor, StringComparison.OrdinalIgnoreCase)
                        && tam.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && urun != "" && string.Equals(kok(tam), urun, StringComparison.OrdinalIgnoreCase) && !File.Exists(tam);
                };
                object kabuk = Activator.CreateInstance(t);
                try
                {
                    foreach (var d in new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) })
                    {
                        if (string.IsNullOrEmpty(d) || !Directory.Exists(d)) continue;
                        foreach (var dosya in Directory.GetFiles(d, "*.lnk"))
                        {
                            object k = null;
                            try
                            {
                                k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, kabuk, new object[] { dosya });
                                var kt = k.GetType();
                                string hedef = kt.InvokeMember("TargetPath", BindingFlags.GetProperty, null, k, null) as string;
                                if (!eskiMi(hedef)) continue;
                                kt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, k, new object[] { yeniTam });
                                kt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, k, new object[] { klasor });
                                string ikon = kt.InvokeMember("IconLocation", BindingFlags.GetProperty, null, k, null) as string ?? "";
                                int virgul = ikon.LastIndexOf(',');
                                string ikonDosya = virgul >= 0 ? ikon.Substring(0, virgul) : ikon;
                                if (ikonDosya.Trim() == "" || eskiMi(ikonDosya.Trim()))
                                    kt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, k, new object[] { yeniTam + ",0" });
                                kt.InvokeMember("Save", BindingFlags.InvokeMethod, null, k, null);
                            }
                            catch { }   // ortak masaüstü yönetici izni ister; olmazsa geç
                            finally { if (k != null) try { Marshal.ReleaseComObject(k); } catch { } }
                        }
                    }
                }
                finally { try { Marshal.ReleaseComObject(kabuk); } catch { } }
            }
            catch { }
        }

        // v26.0: kısayolun adı yalnız "Deck"; eski adlı kısayol yeni ada çevrilir
        const string KisayolAdi = "Deck.lnk", EskiKisayolAdi = "Technoscope Deck.lnk";
        internal static void KisayoluAdlandir(string klasor)
        {
            string eski = Path.Combine(klasor, EskiKisayolAdi), yeni = Path.Combine(klasor, KisayolAdi);
            if (File.Exists(eski) && !File.Exists(yeni)) File.Move(eski, yeni);
        }

        // v3.16: masaüstünde "Deck" adlı kısayol; varsa yeni exe'ye çevrilir (ikincisi açılmaz)
        public static string MasaustuKisayolu()
        {
            var t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) throw new Exception("WScript.Shell");
            string exe = Path.GetFullPath(Application.ExecutablePath);
            string masaustu = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), yol = Path.Combine(masaustu, KisayolAdi);
            KisayoluAdlandir(masaustu);
            object kabuk = Activator.CreateInstance(t), k = null;
            try
            {
                k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, kabuk, new object[] { yol });
                var kt = k.GetType();
                kt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, k, new object[] { exe });
                kt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, k, new object[] { Path.GetDirectoryName(exe) });
                kt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, k, new object[] { exe + ",0" });
                kt.InvokeMember("Description", BindingFlags.SetProperty, null, k, new object[] { "Deck" });
                kt.InvokeMember("Save", BindingFlags.InvokeMethod, null, k, null);
            }
            finally
            {
                if (k != null) try { Marshal.ReleaseComObject(k); } catch { }
                try { Marshal.ReleaseComObject(kabuk); } catch { }
            }
            File.Delete(Path.Combine(masaustu, EskiKisayolAdi));   // ikinci kısayol kalmasın
            return yol;
        }

        // Başlıktaki "by Kamil Özgen · Technoscope" yazısının yerine bağlantıyı koyar
        public static void Bagla(Form f, Label by, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (TestModu() || by.Parent == null) return;
            var lnk = new LinkLabel
            {
                AutoSize = true, Location = by.Location, BackColor = by.BackColor, Font = new Font(by.Font, FontStyle.Bold),
                LinkColor = Color.FromArgb(255, 204, 51), ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Visible = false
            };
            by.Parent.Controls.Add(lnk);
            lnk.BringToFront();
            Action goster = () =>
            {
                if (lnk.IsDisposed || yeniSurum == null) return;
                lnk.Text = string.Format(Dil.T("Yeni sürüm v{0} hazır · Güncelle", "New version v{0} available · Update", "Neue Version v{0} verfügbar · Aktualisieren"), yeniSurum);
                lnk.Visible = true;
                by.Visible = false;
            };
            lnk.LinkClicked += (o, e) => Tikla(f, lnk, mesgul, baslik, mesgulYazi);
            if (yeniSurum != null) { goster(); return; }
            Action bul = () =>
            {
                try
                {
                    if (f.IsDisposed) return;
                    if (f.IsHandleCreated) f.BeginInvoke(goster);
                    else f.HandleCreated += (o, e) => f.BeginInvoke(goster);
                }
                catch { }
            };
            lock (kilit) bulundu += bul;
            f.FormClosed += (o, e) => { lock (kilit) bulundu -= bul; };
            if (soruldu) return;
            soruldu = true;
            new Thread(Sor) { IsBackground = true }.Start();
        }

        internal static HttpWebRequest Istek(string adres, int sure)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            var r = (HttpWebRequest)WebRequest.Create(adres);
            r.UserAgent = "Technoscope-Tools";
            r.Timeout = sure;
            r.ReadWriteTimeout = sure;
            return r;
        }

        static void Sor()
        {
            try { Bak(); }
            catch { } // İnternet yoksa sessizce geç
        }

        // true: yeni sürüm var; false: güncel; GitHub'a ulaşılamazsa hata fırlatır
        static bool Bak()
        {
            var r = Istek("https://api.github.com/repos/" + Repo + "/releases/latest", 8000);
            r.Accept = "application/vnd.github+json";
            string j;
            using (var y = r.GetResponse())
            using (var s = new StreamReader(y.GetResponseStream(), Encoding.UTF8)) j = s.ReadToEnd();
            var m = Regex.Match(j, "\"tag_name\"\\s*:\\s*\"v?(\\d+)\\.(\\d+)");
            if (!m.Success) throw new Exception("tag_name");
            int maj = int.Parse(m.Groups[1].Value), min = int.Parse(m.Groups[2].Value);
            var bu = Assembly.GetExecutingAssembly().GetName().Version;
            if (maj < bu.Major || (maj == bu.Major && min <= bu.Minor)) return false;
            var z = Regex.Match(j, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"");
            var h = Regex.Match(j, "\"html_url\"\\s*:\\s*\"([^\"]+/releases/tag/[^\"]+)\"");
            zipAdres = z.Success ? z.Groups[1].Value : null;
            sayfaAdres = h.Success ? h.Groups[1].Value : "https://github.com/" + Repo + "/releases/latest";
            yeniSurum = maj + "." + min;
            Action a;
            lock (kilit) a = bulundu;
            if (a != null) a();
            return true;
        }

        // v5.23: program açıkken elle denetleme (başlıktaki bağlantı)
        public static void Denetle(Form f, Control btn, string baslik)
        {
            if (indiriliyor || TestModu()) return;
            string yazi = btn.Text;
            btn.Enabled = false;
            btn.Text = Dil.T("Denetleniyor…", "Checking…", "Wird geprüft…");
            new Thread(() =>
            {
                bool yeni = false; string hata = null;
                try { yeni = Bak(); }
                catch (Exception ex) { hata = ex.Message; }
                try
                {
                    f.BeginInvoke((Action)(() =>
                    {
                        if (btn.IsDisposed) return;
                        btn.Text = yazi; btn.Enabled = true;
                        if (hata != null) MessageBox.Show(f, Dil.T("Güncelleme denetlenemedi:\n", "Could not check for updates:\n", "Die Update-Prüfung ist fehlgeschlagen:\n") + hata, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        else if (!yeni) MessageBox.Show(f, Dil.T("Güncel sürümdesiniz: v", "You have the latest version: v", "Sie haben die neueste Version: v") + Assembly.GetExecutingAssembly().GetName().Version.ToString(2), baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        else Tikla(f, btn, null, baslik, "");
                    }));
                }
                catch { }
            }) { IsBackground = true }.Start();
        }

        static void SayfayiAc()
        {
            try { Process.Start(new ProcessStartInfo(sayfaAdres ?? "https://github.com/" + Repo + "/releases/latest") { UseShellExecute = true }); } catch { }
        }

        static bool Yazilabilir(string klasor)
        {
            try
            {
                string t = Path.Combine(klasor, ".technoscope-yazma-testi");
                File.WriteAllText(t, "x");
                File.Delete(t);
                return true;
            }
            catch { return false; }
        }

        static void Tikla(Form f, Control lnk, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (indiriliyor) return;
            if (mesgul != null && mesgul()) { MessageBox.Show(f, mesgulYazi, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            string exe = Application.ExecutablePath, klasor = Path.GetDirectoryName(exe);
            if (zipAdres == null || !Yazilabilir(klasor))
            {
                MessageBox.Show(f, Dil.T("Program bu klasöre yeni sürümü yazamıyor. Sürüm sayfası tarayıcıda açılacak; yeni zip dosyasını oradan indirin.",
                                         "The program cannot write the new version to this folder. The release page will open in your browser; download the new zip there.",
                                         "Das Programm kann die neue Version nicht in diesen Ordner schreiben. Die Release-Seite wird im Browser geöffnet; dort die neue Zip-Datei herunterladen."),
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                SayfayiAc();
                return;
            }
            if (MessageBox.Show(f, string.Format(Dil.T("{0} v{1} indirilip bu klasöre konsun mu?\n\nProgram kapanır, yeni sürüm açılır ve eski exe silinir. Ayarlarınız korunur.",
                                                       "Download {0} v{1} into this folder?\n\nThe program closes, the new version opens and the old exe is deleted. Your settings are kept.",
                                                       "{0} v{1} herunterladen und in diesen Ordner legen?\n\nDas Programm schließt sich, die neue Version startet und die alte exe wird gelöscht. Ihre Einstellungen bleiben erhalten."), baslik, yeniSurum),
                    baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            indiriliyor = true;
            string eskiYazi = lnk.Text;
            lnk.Text = Dil.T("Yeni sürüm indiriliyor…", "Downloading new version…", "Neue Version wird geladen…");
            lnk.Enabled = false;
            new Thread(() =>
            {
                string yeniExe = null, hata = null;
                try
                {
                    var ms = new MemoryStream();
                    using (var y = Istek(zipAdres, 30000).GetResponse())
                    using (var s = y.GetResponseStream()) s.CopyTo(ms);
                    ms.Position = 0;
                    using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                    {
                        var g = zip.Entries.FirstOrDefault(e => e.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
                        if (g == null) throw new Exception(Dil.T("Zip dosyasında program bulunamadı.", "No program found in the zip file.", "Kein Programm in der Zip-Datei gefunden."));
                        string hedef = Path.Combine(klasor, g.Name);
                        if (string.Equals(hedef, exe, StringComparison.OrdinalIgnoreCase))
                            hedef = Path.Combine(klasor, Path.GetFileNameWithoutExtension(g.Name) + "_yeni.exe");
                        string gecici = hedef + ".indiriliyor";
                        using (var es = g.Open())
                        using (var fs = File.Create(gecici)) es.CopyTo(fs);
                        if (File.Exists(hedef)) File.Delete(hedef);
                        File.Move(gecici, hedef);
                        yeniExe = hedef;
                    }
                }
                catch (Exception ex) { hata = ex.Message; }
                try { f.BeginInvoke((Action)(() => Bitti(f, lnk, eskiYazi, yeniExe, hata, exe, mesgul, baslik, mesgulYazi))); } catch { }
            }) { IsBackground = true }.Start();
        }

        static void Bitti(Form f, Control lnk, string eskiYazi, string yeniExe, string hata, string exe, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            indiriliyor = false;
            if (!lnk.IsDisposed) { lnk.Text = eskiYazi; lnk.Enabled = true; }
            if (yeniExe == null)
            {
                if (MessageBox.Show(f, Dil.T("Yeni sürüm indirilemedi:\n", "The new version could not be downloaded:\n", "Die neue Version konnte nicht geladen werden:\n") + hata +
                        Dil.T("\n\nSürüm sayfası tarayıcıda açılsın mı?", "\n\nOpen the release page in the browser?", "\n\nRelease-Seite im Browser öffnen?"),
                        baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) SayfayiAc();
                return;
            }
            if (mesgul != null && mesgul())
            {
                MessageBox.Show(f, mesgulYazi + "\n\n" + Dil.T("Yeni sürüm indirildi: ", "The new version was downloaded: ", "Die neue Version wurde geladen: ") + yeniExe,
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Process.Start(new ProcessStartInfo(yeniExe, "--eskisini-sil \"" + exe + "\"") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(yeniExe) }); }
            catch (Exception ex)
            {
                MessageBox.Show(f, Dil.T("Yeni sürüm açılamadı:\n", "The new version could not be started:\n", "Die neue Version konnte nicht gestartet werden:\n") + ex.Message + "\n\n" + yeniExe,
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Application.Exit();
        }
    }

    static class Cikti
    {
        public static string Hex(string s, string varsayilan)
        {
            var t = (s ?? "").Trim().TrimStart('#');
            if (t.Length == 3 && t.All(Uri.IsHexDigit)) t = new string(t.SelectMany(c => new[] { c, c }).ToArray());
            return t.Length == 6 && t.All(Uri.IsHexDigit) ? "#" + t.ToUpperInvariant() : varsayilan;
        }
    }

    // Ayarlar: %APPDATA%\Technoscope\Deck.txt
    class Ayar
    {
        public TusAyar Tus = new TusAyar();
        public string VmixAdres = "127.0.0.1:8088";

        public List<string> Satirlar()
        {
            var l = new List<string> { "N|vmixAdres|" + VmixAdres };
            l.AddRange(Tus.Satirlar());
            return l;
        }
        public static Ayar Coz(IEnumerable<string> satirlar)
        {
            var a = new Ayar();
            foreach (var s in satirlar)
            {
                var p = s.Split(new[] { '|' }, 3);
                if (p.Length != 3) continue;
                if (p[0] == "T") a.Tus.Oku(p[1], p[2]);
                else if (p[0] == "N" && p[1] == "vmixAdres" && p[2].Trim() != "") a.VmixAdres = p[2].Trim();
            }
            return a;
        }
    }

    static class Depo
    {
        public static void Kaydet(string dosya, Ayar a)
        {
            var l = new List<string> { "AYAR|dil|" + Dil.Kodlar[Dil.K], Tema.AyarSatiri(), "AYAR|olcek|" + Tema.Olcek, "AYAR|tuspencere|" + (Tema.TusAcikti ? 1 : 0), "AYAR|tepsi|" + (Tema.Tepsi ? 1 : 0), "AYAR|acilistepsi|" + (Tema.AcilisTepsi ? 1 : 0) };
            // Home Assistant bağlantısı yalnız ayar dosyasında durur; yedeğe girmez
            if (string.Equals(dosya, AnaForm.AyarDosyasi, StringComparison.OrdinalIgnoreCase)) { l.Add("AYAR|haAdres|" + HomeAssistant.Adres); l.Add("AYAR|haAnahtar|" + HomeAssistant.Sifrele(HomeAssistant.Anahtar)); }
            l.AddRange(a.Satirlar());
            Directory.CreateDirectory(Path.GetDirectoryName(dosya));
            File.WriteAllLines(dosya, l.ToArray(), Encoding.UTF8);
        }
        public static Ayar Yukle(string dosya)
        {
            try { if (File.Exists(dosya)) return Ayar.Coz(File.ReadAllLines(dosya, Encoding.UTF8)); } catch { }
            return new Ayar();
        }
    }

    // vMix Panel'le konuşma: onun uzaktan kontrol adresi (aynı bilgisayarda, varsayılan port 8090)
    static class PanelBaglanti
    {
        public class Bilgi { public bool Kart, Kayan, Canli, Ust, Yer, Saat, AboneSes, AboneDongu; public bool[] Goster = new bool[0]; public string Yuklu = ""; public List<string> Hazirlar = new List<string>(); }
        static volatile Bilgi son;
        static long istekZamani;
        static Thread okuyan;
        public static string VmixPanelDosyasi { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope", "VmixKonukPaneli.txt"); } }
        public static int Port
        {
            get
            {
                try
                {
                    var s = File.ReadAllLines(VmixPanelDosyasi, Encoding.UTF8).FirstOrDefault(x => x.StartsWith("N|kontrolPort|"));
                    int p; if (s != null && int.TryParse(s.Substring(14), out p) && p > 0 && p < 65536) return p;
                }
                catch { }
                return 8090;
            }
        }
        static int port = 8090;
        static string Al(string yol, int ms)
        {
            var r = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/" + yol);
            r.Proxy = null; r.Timeout = ms; r.ReadWriteTimeout = ms;
            using (var y = r.GetResponse())
            using (var s = new StreamReader(y.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd();
        }
        // Panel tuşu görünürken saniyede bir durum okunur; vMix Panel kapalıysa null
        public static Bilgi Son
        {
            get
            {
                Interlocked.Exchange(ref istekZamani, DateTime.UtcNow.Ticks);
                if (okuyan == null && !AnaForm.Demo)
                {
                    okuyan = new Thread(() =>
                    {
                        string onceki = null;
                        while (true)
                        {
                            Thread.Sleep(700);
                            if (DateTime.UtcNow.Ticks - Interlocked.Read(ref istekZamani) > TimeSpan.TicksPerSecond * 5) continue;
                            string json = null;
                            try { port = Port; json = Al("durum", 1500); } catch { }
                            if (json == onceki) continue;
                            onceki = json; son = json == null ? null : Coz(json); VmixMotor.Surum++;
                        }
                    }) { IsBackground = true };
                    okuyan.Start();
                }
                return son;
            }
        }
        public static Bilgi Coz(string json)
        {
            try
            {
                var o = Json.Coz(json);
                Func<string, bool> e = ad => string.Equals(Json.Yazi(o, ad), "true", StringComparison.OrdinalIgnoreCase);
                return new Bilgi
                {
                    Kart = e("kart"), Kayan = e("kayanGoster"), Canli = e("canli"), Ust = e("ustGoster"), Yer = e("yerGoster"), Saat = e("saat"), AboneSes = e("aboneSes"), AboneDongu = e("aboneDongu"),
                    Yuklu = Json.Yazi(o, "yukluHazir") ?? "",
                    Goster = Json.Dizi(o, "konuklar").Select(k => string.Equals(Json.Yazi(k, "goster"), "true", StringComparison.OrdinalIgnoreCase)).ToArray(),
                    Hazirlar = Json.Dizi(o, "hazirlar").Select(x => Convert.ToString(x)).ToList()
                };
            }
            catch { return null; }
        }
        public static bool Komut(string yol)
        {
            try { port = Port; return Al(yol, 2000).Trim() == "OK"; }
            catch { return false; }
        }
    }

    class AnaForm : Form
    {
        static readonly Color Koyu = Tema.Baslik;
        static readonly Color AcikMavi = Color.FromArgb(150, 200, 255);
        static Color Zemin { get { return Tema.Zemin; } }
        static Color Turuncu { get { return Tema.Koyu ? Color.FromArgb(255, 190, 90) : Color.FromArgb(190, 110, 0); } }
        static readonly Color Mavi = Tema.Mavi;

        public static bool Demo;   // ekran görüntüsü için örnek veri
        internal static readonly string AyarDosyasi = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope", "Deck.txt");
        public static string Baslik { get { return "Technoscope Deck"; } }

        const string YouTubeAdres = "https://www.youtube.com/@Technoscope_Tv";
        const string InstagramAdres = "https://www.instagram.com/technoscope_tv/";
        const string FacebookAdres = "https://www.facebook.com/profile.php?id=61595733611951";
        const string GitHubAdres = "https://github.com/Technoscope-Tv/technoscope-deck";
        const string MailAdres = "info@technoscopetv.com";

        Ayar A = new Ayar();
        internal static AnaForm Etkin;
        internal Ayar Ayarlar { get { return A; } }
        readonly ToolTip ipucu = new ToolTip();
        Label lblAltDurum;
        Action ayarKutulariniYaz;
        const int sekme = 0;
        readonly bool ilkKurulum;   // ilk açılış: tuşlar vMix Panel'den alınır

        public AnaForm()
        {
            Etkin = this;
            Text = "Deck";
            TekKopyaBekle();
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            if (Program.SonKonum.HasValue) { StartPosition = FormStartPosition.Manual; Location = Program.SonKonum.Value; }
            else StartPosition = FormStartPosition.CenterScreen;
            BackColor = Zemin;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(980, 698);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var header = new Panel { Location = new Point(0, 0), Size = new Size(980, 118), BackColor = Koyu, Tag = "baslik" };
            Controls.Add(header);
            var pic = new PictureBox { Location = new Point(16, 11), Size = new Size(96, 96), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Koyu };
            try { var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"); if (s != null) pic.Image = Image.FromStream(s); } catch { }
            header.Controls.Add(pic);
            var cmbDil = new ComboBox { Location = new Point(864, 12), Size = new Size(102, 24), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f) };
            cmbDil.Items.AddRange(Dil.Adlar);
            cmbDil.SelectedIndex = Dil.K;
            cmbDil.SelectedIndexChanged += (o, e) => { if (cmbDil.SelectedIndex == Dil.K) return; Dil.K = cmbDil.SelectedIndex; YenidenAc(); };
            header.Controls.Add(cmbDil);
            header.Controls.Add(Tema.Dugmesi(new Point(828, 12), YenidenAc));
            var btnYardim = new Button { Text = "?", Location = new Point(792, 12), Size = new Size(30, 24), Tag = "sabit", FlatStyle = FlatStyle.Flat, BackColor = Tema.Baslik, ForeColor = Color.White, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TabStop = false };
            btnYardim.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 120);
            ipucu.SetToolTip(btnYardim, Dil.T("Kılavuz (F1)", "Manual (F1)", "Handbuch (F1)"));
            btnYardim.Click += (o, e) => KilavuzForm.Goster(null);
            header.Controls.Add(btnYardim);
            KeyPreview = true;
            KeyDown += (o, e) => { if (e.KeyCode == Keys.F1) { e.Handled = true; KilavuzForm.Goster(null); } };
            SosyalEkle(header, 870);
            header.Controls.Add(new Label { Text = "Deck", Location = new Point(126, 22), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 20f), BackColor = Koyu });
            header.Controls.Add(new Label { Text = Dil.T("Ekrandaki tuşlarla vMix, programlar ve pencereler", "On-screen buttons for vMix, applications and windows", "Bildschirmtasten für vMix, Programme und Fenster"), Location = new Point(129, 64), AutoSize = true, ForeColor = AcikMavi, Font = new Font("Segoe UI", 10.5f), BackColor = Koyu });
            var lblBy = new Label { Text = "by Kamil Özgen  ·  Technoscope  ·  v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(2), Location = new Point(129, 86), AutoSize = true, ForeColor = Color.FromArgb(120, 140, 170), Font = new Font("Segoe UI", 9f), BackColor = Koyu };
            header.Controls.Add(lblBy);
            Guncelleme.Bagla(this, lblBy, null, Baslik, "");

            ilkKurulum = !Demo && !File.Exists(AyarDosyasi);
            if (!Demo)
            {
                A = Depo.Yukle(AyarDosyasi);
                if (ilkKurulum) VmixPaneldenAl();
                A.Tus.VmixSabitle();
                A.Tus.EvSabitle();
            }

            var p = new Panel { Location = new Point(12, 126), Size = new Size(956, 432) };
            Controls.Add(p);
            TusSayfasi(p);

            var lblAdres = new Label { Text = Dil.T("vMix adresi", "vMix address", "vMix-Adresse"), Location = new Point(14, 566), AutoSize = true };
            var txtAdres = new TextBox { Location = new Point(110, 562), Size = new Size(160, 24), Text = A.VmixAdres };
            txtAdres.TextChanged += (o, e) => { A.VmixAdres = txtAdres.Text.Trim() == "" ? "127.0.0.1:8088" : txtAdres.Text.Trim(); Kaydet(); };
            lblAltDurum = new Label { Location = new Point(14, 404), Size = new Size(530, 22), TextAlign = ContentAlignment.MiddleLeft, Tag = "sabit", ForeColor = Tema.Ikincil };
            var btnKisayol = new Button { Text = Dil.T("Kısayol oluştur", "Create shortcut", "Verknüpfung"), Location = new Point(540, 582), Size = new Size(116, 30), FlatStyle = FlatStyle.System };
            ipucu.SetToolTip(btnKisayol, Dil.T("Masaüstüne \"Deck\" adlı kısayol koy. Güncellemeden sonra kısayol kendiliğinden yeni sürümü açar.",
                                               "Put a \"Deck\" shortcut on the desktop. After an update it opens the new version by itself.",
                                               "Verknüpfung \"Deck\" auf den Desktop legen. Nach einem Update öffnet sie von selbst die neue Version."));
            btnKisayol.Click += (o, e) =>
            {
                try { Guncelleme.MasaustuKisayolu(); lblAltDurum.Text = Dil.T("Masaüstüne \"Deck\" kısayolu kondu.", "\"Deck\" shortcut placed on the desktop.", "Verknüpfung \"Deck\" auf dem Desktop angelegt."); }
                catch (Exception ex) { lblAltDurum.Text = Dil.T("Kısayol oluşturulamadı: ", "Could not create the shortcut: ", "Verknüpfung konnte nicht angelegt werden: ") + ex.Message; }
            };
            Controls.AddRange(new Control[] { lblAdres, txtAdres, btnKisayol });
            p.Controls.Add(lblAltDurum); lblAltDurum.BringToFront();
            // v2.1: kısayol, yedek ve Stream Deck düğmeleri pencerenin sağ altında
            var altDugmeler = new List<Control> { btnKisayol };
            foreach (var ad in new[] { "yedekAl", "yedekYukle", "streamAl" }) { var d = p.Controls[ad]; var yer = d.Location; p.Controls.Remove(d); Controls.Add(d); d.Location = yer; altDugmeler.Add(d); }
            var chkTepsi = new CheckBox { Text = Dil.T("Çarpıya basınca kapanmasın, saatin yanında çalışsın (tuş penceresi açık kalır)", "Close button keeps it running next to the clock (button window stays open)", "Schließen: neben der Uhr weiterlaufen (Tastenfenster bleibt offen)"), Location = new Point(14, 596), AutoSize = true, Checked = Tema.Tepsi };
            chkTepsi.CheckedChanged += (o, e) => { Tema.Tepsi = chkTepsi.Checked; Kaydet(); };
            Controls.Add(chkTepsi);
            var chkBaslat = new CheckBox { Text = Dil.T("Windows ile başlat", "Start with Windows", "Mit Windows starten"), Location = new Point(14, 618), AutoSize = true, Checked = WindowsBaslat.Acik };
            chkBaslat.CheckedChanged += (o, e) =>
            {
                try { WindowsBaslat.Ayarla(chkBaslat.Checked); }
                catch (Exception ex) { lblAltDurum.Text = Dil.T("Ayarlanamadı: ", "Could not set: ", "Konnte nicht eingestellt werden: ") + ex.Message; }
            };
            Controls.Add(chkBaslat);
            var chkSaat = new CheckBox { Text = Dil.T("Windows açılışında saatin yanında başlasın", "At Windows start, stay next to the clock", "Beim Windows-Start neben der Uhr starten"), Location = new Point(14, 640), AutoSize = true, Checked = Tema.AcilisTepsi };
            chkSaat.CheckedChanged += (o, e) =>
            {
                Tema.AcilisTepsi = chkSaat.Checked; Kaydet();
                // Eski açılış kaydında "--acilis" yoktur: yeniden yazılır
                try { if (chkSaat.Checked && WindowsBaslat.Acik) WindowsBaslat.Ayarla(true); }
                catch (Exception ex) { lblAltDurum.Text = Dil.T("Ayarlanamadı: ", "Could not set: ", "Konnte nicht eingestellt werden: ") + ex.Message; }
            };
            Controls.Add(chkSaat);
            // vMix sayfası dışında adres satırı yoktur: onay kutusu yukarı çıkar, pencere kısalır
            Load += (o, e) =>
            {
                int ust = chkTepsi.Top, alt = ClientSize.Height - chkTepsi.Top, dugmeUst = btnKisayol.Top, ara = chkBaslat.Top - chkTepsi.Top;
                altDuzen = () =>
                {
                    chkTepsi.Top = A.Tus.Sayfa == 0 ? (int)Math.Round(ust * olcek) : lblAdres.Top;
                    chkBaslat.Top = chkTepsi.Top + (int)Math.Round(ara * olcek);
                    chkSaat.Top = chkBaslat.Top + (int)Math.Round(ara * olcek);
                    foreach (var d in altDugmeler) d.Top = A.Tus.Sayfa == 0 ? (int)Math.Round(dugmeUst * olcek) : p.Bottom + 2;
                    ClientSize = new Size(ClientSize.Width, chkTepsi.Top + alt);
                };
                altDuzen();
            };
            // Sekmeler: başlığın altındaki her şey aşağı kayar
            foreach (Control c in Controls) if (c.Top >= 120) c.Top += 30;
            Func<string, int, int, string, Button> sekmeDugmesi = (yazi, x, en, adi) => { var b = new Button { Name = adi, Text = yazi, Location = new Point(x, 124), Size = new Size(en, 28), Tag = "sabit", FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; b.FlatAppearance.BorderColor = Tema.Kenar; Controls.Add(b); return b; };
            tusPanel = p;
            sekmeTus = sekmeDugmesi(Dil.T("Tuşlar", "Buttons", "Tasten"), 12, 150, "tusSekmesi");
            sekmeAyar = sekmeDugmesi(Dil.T("Tuş penceresi ayarları", "Button window settings", "Tastenfenster-Einstellungen"), 166, 230, "ayarSekmesi");
            sekmeTus.Click += (o, e) => { if (ayarPanel == null) return; SekmeSec(false); TuslarYenilendi(); };
            sekmeAyar.Click += (o, e) => SekmeSec(true);
            SekmeSec(false);
            var olcekEski = olceklendi; olceklendi = () => { if (olcekEski != null) olcekEski(); if (ayarPanel != null) SekmeSec(true); };
            ayarKutulariniYaz += () => { if (ayarPanel != null) SekmeSec(true); };
            vmixAdres = new Control[] { lblAdres, txtAdres }; lblAdres.Visible = txtAdres.Visible = A.Tus.Sayfa == 0;
            Shown += (o, e) => { if (Program.Dongu > 0) DonguTesti(); };

            Shown += (o, e) => OlcekBaslat();
            ResizeEnd += (o, e) => OlcekGuncelle();
            SizeChanged += (o, e) => { if (WindowState != sonDurum) { sonDurum = WindowState; OlcekGuncelle(); } };
            FormClosing += (o, e) =>
            {
                Tema.TusAcikti = tusPencere != null && tusPencere.Visible; Kaydet();
                if (TepsiyeGider(e.CloseReason, Tema.Tepsi, Program.Yeniden || Program.Dongu > 0, cikiliyor)) { e.Cancel = true; TepsiyeKucult(); }
            };
            FormClosed += (o, e) => { cikiliyor = true; TepsiKaldir(); if (Etkin == this) Etkin = null; Voicemeeter.IzlemeyiBirak(); SesCihazi.IzlemeyiBirak(); };
            Shown += (o, e) => { ayarKutulariniYaz(); if (ilkKurulum) Kaydet(); };
            if (Program.Acilista)
            {
                Program.Acilista = false; Opacity = 0;   // pencere görünüp kaybolmasın
                Shown += (o, e) => BeginInvoke((Action)(() => { TusPencereAc(); TepsiyeKucult(); Opacity = 1; }));
            }
        }


        // vMix Panel'in ayar dosyasındaki tuşları ve vMix adresini alır (o dosyaya dokunmaz)
        bool VmixPaneldenAl()
        {
            try
            {
                var f = PanelBaglanti.VmixPanelDosyasi; if (!File.Exists(f)) return false;
                var yeni = Ayar.Coz(File.ReadAllLines(f, Encoding.UTF8));
                if (!yeni.Tus.Sayfalar.Any(x => x.Values.Any(t => t.Tur != ""))) return false;
                yeni.Tus.VmixSabitle(); A = yeni; return true;
            }
            catch { return false; }
        }

        static Label Gri(string t, int x, int y, int w, int h) { return new Label { Text = t, Location = new Point(x, y), Size = new Size(w, h), ForeColor = Tema.Ikincil }; }

        protected override void OnLoad(EventArgs e) { Tema.Uygula(this); base.OnLoad(e); }

        void Kaydet() { if (menuGizle != null) menuGizle(); if (Demo) return; try { Depo.Kaydet(AyarDosyasi, A); } catch { } }
        void GuncelleBoya() { }
        // ---- vMix tuşları (v6.3): tuşlar bu sekmede ayarlanır, ayrı pencerede çalışır ----
        TusPencere tusPencere;
        Action sayfaListesiYaz;
        Control[] vmixAdres = new Control[0]; Action altDuzen, sayfaDiz;
        System.Windows.Forms.Timer tusSaat; int sensorSn = -1;
        Action<bool> tusSayfaYaz = b => { };   // true: ayarlar değişti (açılış, içe aktarma), her şeyi yeniden yaz

        class TusSecim { public string Key, Ad, Yazi; public override string ToString() { return Yazi; } }

        void TusSayfasi(Panel p)
        {
            bool yaziyor = false;
            var btnAc = new Button { Text = Dil.T("Tuş penceresi aç / kapat", "Button window on / off", "Tastenfenster ein / aus"), Location = new Point(14, 12), Size = new Size(170, 28), Tag = "sabit", FlatStyle = FlatStyle.Flat, BackColor = Mavi, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 9.5f), Cursor = Cursors.Hand };
            btnAc.FlatAppearance.BorderSize = 0;
            btnAc.Click += (o, e) => TusPencereAcKapat(false);
            var btnPenAyar = new Button { Text = Dil.T("Pencere ayarları", "Window settings", "Fenstereinstellungen"), Location = new Point(190, 12), Size = new Size(140, 28), FlatStyle = FlatStyle.System };
            btnPenAyar.Click += (o, e) => TusAyarAc();
            var izgara = new TusIzgara { Al = () => A.Tus, Ayar = true, Location = new Point(14, 90), Size = new Size(530, 286) };
            Birakma.Ac(izgara, (yol, nokta) => TusBirak(yol, izgara.Neresi(nokta)));
            var sayfaSirasi = new SayfaNumaralari { Location = new Point(14, 46), Size = new Size(530, 27), Cursor = Cursors.Hand, Tag = "sabit" };
            var btnSayfaEkle = new Button { Text = "+", Location = new Point(300, 46), Size = new Size(30, 27), FlatStyle = FlatStyle.System };
            var btnSayfaSil = new Button { Text = Dil.T("Sayfayı sil", "Delete page", "Seite löschen"), Location = new Point(450, 12), Size = new Size(94, 28), FlatStyle = FlatStyle.System };
            var btnSayfaAyar = new Button { Text = Dil.T("Sayfa ayarı", "Page settings", "Seite"), Location = new Point(336, 12), Size = new Size(108, 28), FlatStyle = FlatStyle.System };
            btnSayfaAyar.Click += (o, e) => SayfaAyarAc();
            ipucu.SetToolTip(btnSayfaAyar, Dil.T("Sayfanın adı ve bağlı olduğu program", "Page name and linked application", "Seitenname und verknüpftes Programm"));
            sayfaSirasi.Secildi = no => { if (A.Tus.Sayfa == no) return; A.Tus.Sayfa = no; TuslarYenilendi(); TusDegisti(); };
            ipucu.SetToolTip(btnSayfaEkle, Dil.T("Sayfa ekle", "Add page", "Seite hinzufügen"));
            sayfaSirasi.Tasindi = (n, h) => { A.Tus.SayfaTasi(n, h); TuslarYenilendi(); TusDegisti(); };
            p.Controls.AddRange(new Control[] { sayfaSirasi, btnSayfaEkle, btnSayfaAyar, btnSayfaSil });
            var lblVmix = new Label { Location = new Point(286, 566), Size = new Size(250, 28), Tag = "sabit" };   // vMix durumu adresin yanında
            var btnYedek = new Button { Text = Dil.T("Stream Deck'ten al", "From Stream Deck", "Aus Stream Deck"), Location = new Point(844, 582), Size = new Size(124, 30), Name = "streamAl", Font = new Font("Segoe UI", 8f), FlatStyle = FlatStyle.System };
            btnYedek.Click += (o, e) => TusYedekAl();
            var btnPaketAl = new Button { Text = Dil.T("Yedek al", "Back up", "Sichern"), Location = new Point(662, 582), Size = new Size(76, 30), Name = "yedekAl", FlatStyle = FlatStyle.System };
            var btnPaketYukle = new Button { Text = Dil.T("Yedek yükle", "Restore", "Laden"), Location = new Point(744, 582), Size = new Size(94, 30), Name = "yedekYukle", FlatStyle = FlatStyle.System };
            btnPaketAl.Click += (o, e) => PaketAl();
            btnPaketYukle.Click += (o, e) => PaketYukle();
            ipucu.SetToolTip(btnPaketAl, Dil.T("Bütün sayfalar, resimler, ses efektleri ve açılan belgeler tek dosyaya", "All pages, pictures, sound effects and opened documents in one file", "Alle Seiten, Bilder, Soundeffekte und Dokumente in einer Datei"));
            p.Controls.AddRange(new Control[] { btnPaketAl, btnPaketYukle });
            sayfaDiz = () =>
            {
                int ara = Math.Max(2, btnPenAyar.Left - btnAc.Right), boy = btnSayfaSil.Height - 1, gridAlt;
                var arti = sayfaSirasi.Yerlestir(btnAc.Left, btnSayfaSil.Bottom + ara, boy, btnSayfaSil.Right - btnAc.Left, btnSayfaEkle.Width, out gridAlt);
                btnSayfaEkle.SetBounds(arti.X, arti.Y, btnSayfaEkle.Width, boy); btnSayfaEkle.BringToFront();
                izgara.SetBounds(btnAc.Left, gridAlt + ara, izgara.Width, Math.Min(p.Height * 286 / 432, p.Height - gridAlt - ara)); izgara.Invalidate();
            };
            sayfaListesiYaz = () =>
            {
                lblVmix.Visible = A.Tus.Sayfa == 0; foreach (var c in vmixAdres) c.Visible = A.Tus.Sayfa == 0;   // vMix durumu ve adresi yalnız vMix sayfasında
                if (altDuzen != null) altDuzen();
                sayfaSirasi.Goster(A.Tus.SayfaAdlari(), A.Tus.Sayfa); sayfaDiz();
                btnSayfaSil.Enabled = A.Tus.Sayfa > 0; btnSayfaEkle.Enabled = A.Tus.Sayfalar.Count < TusAyar.EnCokSayfa;
            };
            btnSayfaEkle.Click += (o, e) => { A.Tus.SayfaSayisi(A.Tus.Sayfalar.Count + 1); A.Tus.Sayfa = A.Tus.Sayfalar.Count - 1; TuslarYenilendi(); TusDegisti(); };
            btnSayfaSil.Click += (o, e) =>
            {
                if (MessageBox.Show(this, string.Format(Dil.T("“{0}” sayfası silinsin mi?", "Delete the page “{0}”?", "Seite „{0}“ löschen?"), A.Tus.SayfaAdlari().ElementAt(A.Tus.Sayfa)), Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                A.Tus.SayfaSil(); TuslarYenilendi(); TusDegisti();
            };
            ipucu.SetToolTip(btnYedek, Dil.T("Virtual Stream Deck yedeğinden vMix tuşlarını alır", "Imports the vMix buttons from a Virtual Stream Deck backup", "Übernimmt die vMix-Tasten aus einer Virtual-Stream-Deck-Sicherung"));
            p.Controls.AddRange(new Control[] { btnAc, btnPenAyar, btnYedek, izgara });
            Controls.Add(lblVmix);

            // Seçili tuş
            const int x1 = 560, x2 = 690, w2 = 254;
            var lblSecili = new Label { Text = "", Location = new Point(x1, 8), Size = new Size(384, 22), Font = new Font("Segoe UI Semibold", 10f) };
            p.Controls.Add(lblSecili);
            // Bir tuşa iki görev: kısa basınca ve 1 saniye basılı tutunca
            bool ikinciSekme = false, uzunSecili = false; string sekmeYeri = "";   // uzunSecili: kullanıcının seçtiği sekme, başka tuşa geçince de kalır
            Func<string, int, string, Button> sekme = (yazi, x, adi) => { var b = new Button { Name = adi, Text = yazi, Location = new Point(x, 34), Size = new Size(190, 26), Tag = "sabit", FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; b.FlatAppearance.BorderColor = Tema.Kenar; p.Controls.Add(b); return b; };
            var btnKisa = sekme(Dil.T("Kısa basınca", "Short press", "Kurz drücken"), x1, "birinciSekme");
            var btnUzun = sekme(Dil.T("Basılı tutunca", "Press and hold", "Gedrückt halten"), x1 + 194, "ikinciSekme");
            var etiketler = new Dictionary<int, Label>();
            Func<int, string, Label> etiket = (i, t) => { var l = new Label { Text = t, Location = new Point(x1, 45 + i * 28), AutoSize = true }; p.Controls.Add(l); etiketler[i] = l; return l; };
            Func<int, ComboBox> kutu = i => { var c = new ComboBox { Location = new Point(x2, 41 + i * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList }; p.Controls.Add(c); return c; };
            etiket(0, Dil.T("Tuş türü", "Button type", "Tastentyp")); var cmbTur = kutu(0);
            string[] turler = { "", "onizle", "yayin", "islev", "panel", "efekt", "vm", "altyazi", "cihaz", "sayfa", "sistem", "pencere", "ha", "sensor", "logo" };   // Key de Fonksiyon'un içinden seçilir; "pencere" ve "logo" kayıtta "sistem" türüdür
            var turAdlari = new[] { Dil.T("Boş", "Empty", "Leer"), "Preview", "Program", Dil.T("Fonksiyon", "Function", "Funktion"), "Panel", Dil.T("Ses efekti", "Sound effect", "Soundeffekt"), "Voicemeeter", Dil.T("Canlı Altyazı", "Live Subtitles", "Live-Untertitel"), Dil.T("Ses cihazı", "Audio device", "Audiogerät"), Dil.T("Sayfa", "Page", "Seite"), Dil.T("Sistem", "System", "System"), Dil.T("Pencere yerleşimi", "Window placement", "Fensterplatz"), "Home Assistant", Dil.T("Sensör", "Sensor", "Sensor"), "Logo" };
            // v1.7: vMix sayfasında (1) yalnız vMix'le ilgili türler, öbür sayfalarda vMix dışındakiler; seçili tuşun kendi türü hep listede
            var turSirasi = new List<string>();
            Action<string> turDoldur = kendi =>
            {
                var l = TusAyar.Turler(A.Tus.Sayfa == 0, A.Tus.EvSayfasi); if (!l.Contains(kendi)) l.Add(kendi);
                l = turler.Where(x => l.Contains(x) && !(ikinciSekme && (x == "sensor" || x == "logo"))).ToList(); if (l.SequenceEqual(turSirasi)) return;   // yalnız gösteren türler ikinci görev olmaz
                turSirasi.Clear(); turSirasi.AddRange(l);
                cmbTur.BeginUpdate(); cmbTur.Items.Clear(); foreach (var x in l) cmbTur.Items.Add(turAdlari[Array.IndexOf(turler, x)]); cmbTur.EndUpdate();
            };
            etiket(1, Dil.T("Fonksiyon", "Function", "Funktion")); var cmbGecis = kutu(1);
            // "Fonksiyon" listesi türe göre dolar: Panel'in tuşları ayrı, vMix işlevleri ayrı. secenekler: (tür, işlev)
            var secenekler = new List<string[]>(); string secenekTuru = null;
            Action<string> gecisDoldur = kategori =>
            {
                if (secenekTuru == kategori) return;
                secenekTuru = kategori; secenekler.Clear(); cmbGecis.Items.Clear();
                Action<string, string, string> ekle = (tur, id, ad) => { secenekler.Add(new[] { tur, id }); cmbGecis.Items.Add(ad); };
                if (kategori == "panel") foreach (var g in VmixMotor.Ekler.Where(x => x[0] == "panel")) ekle(g[0], g[1], PanelTus.UzunAd(g[1]));
                else if (kategori == "ha" || kategori == "altyazi" || kategori == "cihaz" || kategori == "sayfa" || kategori == "sensor") foreach (var g in VmixMotor.Ekler.Where(x => x[0] == kategori)) ekle(g[0], g[1], VmixMotor.EkAdi(g[1]));
                else if (kategori == "sistem" || kategori == "pencere") foreach (var g in VmixMotor.Ekler.Where(x => x[0] == "sistem" && x[1] != "slogo" && Sistem.PencereMi(x[1]) == (kategori == "pencere"))) ekle(g[0], g[1], VmixMotor.EkAdi(g[1]).Replace(Dil.T("Pencere: ", "Window: ", "Fenster: "), ""));
                else
                {
                    ekle("key", "", "Key");
                    foreach (var g in VmixMotor.Gecisler) ekle("islev", g[0], VmixMotor.GecisAdi(g[0]));
                    foreach (var g in VmixMotor.Ekler.Where(x => x[0] != "panel" && x[0] != "vm" && x[0] != "altyazi" && x[0] != "cihaz" && x[0] != "sayfa" && x[0] != "sistem" && x[0] != "ha")) ekle(g[0], g[1], VmixMotor.EkAdi(g[1]));
                }
            };
            cmbGecis.DropDownWidth = 260; cmbGecis.MaxDropDownItems = 16;
            Func<string, bool> fonk = tur => tur == "key" || tur == "islev" || tur == "komut" || tur == "video" || tur == "ptz" || tur == "keyon" || tur == "efekt" || tur == "ses";   // "Fonksiyon" altında toplananlar
            Func<string, bool> islevli = tur => fonk(tur) || tur == "panel" || tur == "altyazi" || tur == "cihaz" || tur == "sayfa" || tur == "sistem" || tur == "sensor" || tur == "ha";
            etiket(2, Dil.T("Giriş", "Input", "Eingang")); var cmbGiris = kutu(2);
            etiket(3, Dil.T("Key / Stinger no", "Key / Stinger no.", "Key-/Stinger-Nr.")); var cmbNo = kutu(3);
            string adIsim = Dil.T("Tuşta yazan isim", "Name on button", "Name auf der Taste"); etiket(4, adIsim);
            var txtYazi = new TextBox { Location = new Point(x2, 41 + 4 * 28), Size = new Size(w2, 26), MaxLength = 30 }; p.Controls.Add(txtYazi);
            ipucu.SetToolTip(txtYazi, Dil.T("Key, Kayıt ve Stream tuşunda yazar (Logo, YouTube Stream…). Boş bırakırsanız KEY 1 ya da AÇIK / KAPALI yazar.", "Shown on Key, Record and Stream buttons (Logo, YouTube Stream…). Leave empty for KEY 1 or ON / OFF.", "Steht auf Key-, Aufnahme- und Stream-Tasten (Logo, YouTube Stream…). Leer lassen für KEY 1 bzw. AN / AUS."));
            etiket(5, Dil.T("Süre (ms)", "Duration (ms)", "Dauer (ms)"));
            var nudSure2 = new NumericUpDown { Location = new Point(x2, 41 + 5 * 28), Size = new Size(80, 26), Minimum = 0, Maximum = 60000, Increment = 100 };
            var lblSure = Gri(Dil.T("0 = vMix'teki süre", "0 = as set in vMix", "0 = wie in vMix"), x2 + 90, 45 + 5 * 28);
            p.Controls.Add(nudSure2); p.Controls.Add(lblSure);
            var btnLogo = new LogoDugmesi { Location = new Point(x2, 40 + 5 * 28), Size = new Size(w2, 27), Visible = false };
            var btnKucult = new Button { Text = "−", Size = new Size(30, 27), FlatStyle = FlatStyle.System, Visible = false };
            var btnBuyut = new Button { Text = "+", Size = new Size(30, 27), FlatStyle = FlatStyle.System, Visible = false };
            p.Controls.AddRange(new Control[] { btnLogo, btnKucult, btnBuyut });
            var boyIpucu = new ToolTip(); boyIpucu.SetToolTip(btnKucult, Dil.T("Logoyu küçült", "Make the logo smaller", "Logo verkleinern")); boyIpucu.SetToolTip(btnBuyut, Dil.T("Logoyu büyüt", "Make the logo larger", "Logo vergrößern"));
            var btnEfekt = new Button { Location = new Point(x2, 40 + 2 * 28), Size = new Size(w2, 27), FlatStyle = FlatStyle.System, Visible = false };
            var cmbCikis = new ComboBox { Location = new Point(x2, 41 + 3 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, DropDownWidth = 320 };
            var nudEfektSes = new NumericUpDown { Location = new Point(x2, 41 + 6 * 28), Size = new Size(80, 26), Maximum = 100, Value = 100, Increment = 5, Visible = false };
            var lblEfektSes = Gri(Dil.T("çıkış ve ses: tüm efektler", "output and volume: all effects", "Ausgang und Lautstärke: alle"), x2 + 90, 45 + 6 * 28);
            lblEfektSes.Visible = false;
            p.Controls.AddRange(new Control[] { btnEfekt, cmbCikis, nudEfektSes, lblEfektSes });
            var cmbDugme = new ComboBox { Location = new Point(x2, 41 + 2 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, DropDownWidth = 280 };
            var btnVmDosya = new Button { Location = new Point(x2, 40 + 6 * 28), Size = new Size(w2, 27), FlatStyle = FlatStyle.System, Visible = false, Text = Dil.T("Voicemeeter düğme dosyası…", "Voicemeeter button file…", "Voicemeeter-Tastendatei…") };
            var dugmeNolari = new List<int>();
            var cmbDavranis = new ComboBox { Location = new Point(x2, 41 + 3 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, DropDownWidth = 260 };
            cmbDavranis.Items.AddRange(new object[] { Dil.T("Seçim (biri seçili)", "Select (one at a time)", "Auswahl (nur eine)"), Dil.T("Aç / kapat", "On / off", "Ein / aus") });
            p.Controls.AddRange(new Control[] { cmbDugme, btnVmDosya, cmbDavranis });
            var btnMik = new Button { Location = new Point(x2, 40 + 2 * 28), Size = new Size(w2, 27), FlatStyle = FlatStyle.System, Visible = false };
            var cmbCihaz = new ComboBox { Location = new Point(x2, 41 + 2 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, DropDownWidth = 340 };
            var cihazlar = new List<SesCihazi.Aygit>();
            var cmbRol = new ComboBox { Location = new Point(x2, 41 + 3 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false };
            cmbRol.Items.AddRange(new object[] { Dil.T("Her şey (önerilen)", "Everything (recommended)", "Alles (empfohlen)"), Dil.T("Sadece genel ses", "General sound only", "Nur allgemeiner Ton"), Dil.T("Sadece aramalar", "Calls only", "Nur Anrufe") });
            var cmbDeger = new ComboBox { Location = new Point(x2, 41 + 3 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, MaxDropDownItems = 16 };
            var degerler = new List<string[]>();   // kod, ad
            p.Controls.AddRange(new Control[] { btnMik, cmbCihaz, cmbRol, cmbDeger });
            var cmbHa = new ComboBox { Location = new Point(x2, 41 + 2 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, DropDownWidth = 340, MaxDropDownItems = 20 };
            var btnHa = new Button { Location = new Point(x2, 40 + 3 * 28), Size = new Size(w2, 27), FlatStyle = FlatStyle.System, Visible = false, Text = Dil.T("Bağlantı…", "Connection…", "Verbindung…") };
            var haVarliklar = new List<HomeAssistant.Varlik>(); Action haListeGeldi = null;
            // İki betikli tuşta açma / kapatma betiği (rows 3 ve 6); +/− tuşunda ikinci lambanın kanalı ve adım
            var cmbHaAc = new ComboBox { Location = new Point(x2, 41 + 3 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, DropDownWidth = 340, MaxDropDownItems = 20 };
            var cmbHaKapat = new ComboBox { Location = new Point(x2, 41 + 6 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, DropDownWidth = 340, MaxDropDownItems = 20 };
            var nudHaAdim = new NumericUpDown { Location = new Point(x2, 41 + 6 * 28), Size = new Size(80, 26), Minimum = 0, Maximum = 1000, Visible = false };
            var acIdler = new List<string>(); var kapatIdler = new List<string>();
            var cmbSensor = new ComboBox { Location = new Point(x2, 41 + 2 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, DropDownWidth = 460, MaxDropDownItems = 20 };
            var btnSensor = new Button { Location = new Point(x2, 40 + 2 * 28), Size = new Size(w2, 27), FlatStyle = FlatStyle.System, Visible = false };
            var cmbYuk = new ComboBox { Location = new Point(x2, 41 + 5 * 28), Size = new Size(80, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, MaxDropDownItems = 16 };
            var lblSensor = Gri("", x1, 45 + 6 * 28, 384, 40); lblSensor.Visible = false;
            var sensorIdler = new List<string>();
            var btnSensorRenk = new Button { Location = new Point(x2, 40 + 3 * 28), Size = new Size(80, 26), Tag = "sabit", FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Visible = false };
            var btnSurucu = new Button { Location = new Point(x2, 40 + 6 * 28), Size = new Size(w2, 27), FlatStyle = FlatStyle.System, Visible = false };
            p.Controls.AddRange(new Control[] { cmbSensor, btnSensor, cmbYuk, btnSensorRenk, btnSurucu, lblSensor });
            p.Controls.AddRange(new Control[] { cmbHa, btnHa, cmbHaAc, cmbHaKapat, nudHaAdim });
            var txtDeger = new TextBox { Location = new Point(x2, 41 + 2 * 28), Size = new Size(w2, 26), Visible = false, MaxLength = 500 };
            var txtKisayol = new KisayolKutusu { Location = new Point(x2, 41 + 2 * 28), Size = new Size(w2, 26), Visible = false };
            var chkWin = new CheckBox { Location = new Point(x2, 43 + 3 * 28), AutoSize = true, Visible = false, Text = Dil.T("Windows tuşu da", "With the Windows key", "Mit Windows-Taste") };
            var btnSec = new Button { Location = new Point(x2, 40 + 3 * 28), Size = new Size(w2 / 2 - 2, 27), FlatStyle = FlatStyle.System, Visible = false };
            var btnKlasor = new Button { Location = new Point(x2 + w2 / 2 + 2, 40 + 3 * 28), Size = new Size(w2 / 2 - 2, 27), FlatStyle = FlatStyle.System, Visible = false, Text = Dil.T("Klasör seç…", "Folder…", "Ordner…") };
            p.Controls.AddRange(new Control[] { txtDeger, txtKisayol, chkWin, btnSec, btnKlasor });
            var cmbEkran = new ComboBox { Location = new Point(x2, 41 + 2 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false };
            var ekranlar = new List<int>();
            var btnKonum = new Button { Location = new Point(x2 + w2 / 2 + 2, 40 + 3 * 28), Size = new Size(w2 / 2 - 2, 27), FlatStyle = FlatStyle.System, Visible = false };
            p.Controls.AddRange(new Control[] { cmbEkran, btnKonum });
            etiket(6, Dil.T("Küçük görüntü", "Thumbnail", "Vorschaubild")); var cmbResim = kutu(6);
            int[] sureler = { 0, 1, 2, 5 };
            cmbResim.Items.AddRange(new object[] { Dil.T("Kapalı", "Off", "Aus"), Dil.T("1 saniyede bir", "Every second", "Jede Sekunde"), Dil.T("2 saniyede bir", "Every 2 seconds", "Alle 2 Sekunden"), Dil.T("5 saniyede bir", "Every 5 seconds", "Alle 5 Sekunden") });

            // PTZ tuşunda aynı satırlar kamera ayarlarına dönüşür
            var cmbIp = new ComboBox { Location = new Point(x2, 41 + 2 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDown, Visible = false };
            var nudPoz = new NumericUpDown { Location = new Point(x2, 41 + 3 * 28), Size = new Size(80, 26), Minimum = 0, Maximum = Ptz.EnCok, Visible = false };
            var cmbBag = new ComboBox { Location = new Point(x2, 41 + 5 * 28), Size = new Size(w2, 26), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false };
            for (int i = 0; i < 3; i++) cmbBag.Items.Add(Ptz.TurAdi(i));
            var nudPort = new NumericUpDown { Location = new Point(x2, 41 + 6 * 28), Size = new Size(80, 26), Minimum = 1, Maximum = 65535, Value = Ptz.Portlar[0], Visible = false };
            p.Controls.AddRange(new Control[] { cmbIp, nudPoz, cmbBag, nudPort });
            ipucu.SetToolTip(nudPoz, Dil.T("Kamerada (kumandayla) kaydedilmiş pozisyonun numarası", "Number of the preset saved in the camera", "Nummer der in der Kamera gespeicherten Position"));
            ipucu.SetToolTip(cmbBag, Dil.T("Kamera cevap vermezse diğer bağlantı türlerini deneyin", "If the camera does not answer, try the other types", "Antwortet die Kamera nicht, andere Arten probieren"));
            var adlar = new[] { new[] { Dil.T("Giriş", "Input", "Eingang"), Dil.T("Key / Stinger no", "Key / Stinger no.", "Key-/Stinger-Nr."), Dil.T("Süre (ms)", "Duration (ms)", "Dauer (ms)"), Dil.T("Küçük görüntü", "Thumbnail", "Vorschaubild") },
                                new[] { Dil.T("Kamera IP", "Camera IP", "Kamera-IP"), Dil.T("Pozisyon no", "Preset no.", "Positions-Nr."), Dil.T("Bağlantı", "Connection", "Verbindung"), "Port" } };
            int[] satirNo = { 2, 3, 5, 6 };
            Action<VmixTus> ptzYaz = t =>
            {
                bool ptz = t.Tur == "ptz";
                for (int i = 0; i < 4; i++) etiketler[satirNo[i]].Text = adlar[ptz ? 1 : 0][i];
                cmbGiris.Visible = cmbNo.Visible = nudSure2.Visible = lblSure.Visible = cmbResim.Visible = !ptz;
                cmbIp.Visible = nudPoz.Visible = cmbBag.Visible = nudPort.Visible = ptz;
                if (!ptz) return;
                string ip; int port, tur; Ptz.Coz(t.Giris, out ip, out port, out tur);
                cmbIp.Items.Clear();
                foreach (var x in A.Tus.T.Values.Where(v => v.Tur == "ptz").Select(v => v.Giris.Split(';')[0]).Where(v => v != "").Distinct()) cmbIp.Items.Add(x);
                if (cmbIp.Text != ip) cmbIp.Text = ip;
                nudPoz.Value = Math.Max(0, Math.Min(Ptz.EnCok, t.No)); cmbBag.SelectedIndex = tur; nudPort.Value = port;
                txtYazi.Enabled = true;
            };

            foreach (Control c in p.Controls) if (c.Left >= x1 - 1 && c.Top >= 36 && c != btnKisa && c != btnUzun) c.Top += 20;   // tuş ayarları sekmelerin altında

            // Ses çubukları
            int sesIlk = p.Controls.Count;
            p.Controls.Add(new Label { Text = Dil.T("Ses çubukları", "Audio bars", "Tonregler"), Location = new Point(x1, 258), AutoSize = true, Font = new Font("Segoe UI Semibold", 10f) });
            var chkSes = new CheckBox[TusAyar.Kanallar.Length];
            for (int i = 0; i < chkSes.Length; i++)
            {
                string k = TusAyar.Kanallar[i];
                chkSes[i] = new CheckBox { Text = k == "master" ? "Master" : "Bus " + k.ToUpperInvariant(), Location = new Point(x1 + i % 4 * 96, 281 + i / 4 * 25), AutoSize = true };
                var c = chkSes[i];
                c.CheckedChanged += (o, e) => { if (yaziyor) return; if (c.Checked) A.Tus.Ses.Add(k); else A.Tus.Ses.Remove(k); TusDegisti(); };
                p.Controls.Add(c);
            }
            p.Controls.Add(new Label { Text = Dil.T("Giriş sesleri", "Input audio", "Eingangston"), Location = new Point(x1, 336), AutoSize = true });
            var btnGirisSes = new Button { Location = new Point(x2, 331), Size = new Size(w2, 28), FlatStyle = FlatStyle.System };
            Action girisSesYaz = () => btnGirisSes.Text = A.Tus.Girisler.Count == 0 ? Dil.T("Giriş seç…", "Choose inputs…", "Eingänge wählen…")
                : A.Tus.Girisler.Count == 1 ? VmixMotor.Sade(A.Tus.Girisler[0].Ad, null) : A.Tus.Girisler.Count + Dil.T(" giriş seçili…", " inputs selected…", " Eingänge gewählt…");
            btnGirisSes.Click += (o, e) => { if (GirisSesSec()) { girisSesYaz(); TusDegisti(); } };
            var lblAdim = new Label { Text = Dil.T("Tekerlek adımı:  ses %", "Wheel step:  volume %", "Radschritt:  Ton %"), Location = new Point(x1, 368), AutoSize = true }; p.Controls.Add(lblAdim);
            var nudSesAdim = new NumericUpDown { Location = new Point(724, 365), Size = new Size(48, 26), Minimum = 1, Maximum = 25, Value = 5 };
            p.Controls.Add(new Label { Text = "gain dB", Location = new Point(792, 368), AutoSize = true });
            var nudGainAdim = new NumericUpDown { Location = new Point(850, 365), Size = new Size(48, 26), Minimum = 1, Maximum = 12, Value = 1 };
            p.Controls.Add(Gri(Dil.T("Tekerlek: ses · Ctrl + tekerlek: gain · Ada tıkla: sessiz / aç", "Wheel: volume · Ctrl + wheel: gain · Click name: mute", "Rad: Ton · Strg + Rad: Gain · Name anklicken: stumm"), x1, 398, 390, 34));
            p.Controls.AddRange(new Control[] { btnGirisSes, nudSesAdim, nudGainAdim });
            var vmixSesleri = p.Controls.Cast<Control>().Skip(sesIlk).ToList(); var adimlar = new Control[] { lblAdim, nudSesAdim };
            // Ses sayfasında: bilgisayarın mikrofonları ve hoparlörleri. vMix ve ses sayfası dışında bu bölüm hiç görünmez.
            var btnPcSes = new Button { Location = new Point(x1, 331), Size = new Size(384, 28), FlatStyle = FlatStyle.System };
            var pcSesleri = new Control[]
            {
                new Label { Text = Dil.T("Bilgisayarın ses giriş / çıkışları", "Computer audio inputs / outputs", "Audio-Ein- / Ausgänge des Computers"), Location = new Point(x1, 258), AutoSize = true, Font = new Font("Segoe UI Semibold", 10f) },
                Gri(Dil.T("Seçtikleriniz tuş penceresinin altında çubuk olur: ses ayarı, sessiz ve o anki ses düzeyi.", "Your selection appears as bars below the buttons: volume, mute and live level.", "Ihre Auswahl erscheint als Leiste unter den Tasten: Lautstärke, stumm und aktueller Pegel."), x1, 276, 384, 40),
                btnPcSes, Gri(Dil.T("Tekerlek ya da sürükle: ses · Ada tıkla: sessiz / aç", "Wheel or drag: volume · Click name: mute", "Rad oder ziehen: Ton · Name anklicken: stumm"), x1, 398, 390, 34)
            };
            p.Controls.AddRange(pcSesleri);
            btnPcSes.Click += (o, e) => { if (CihazSesSec()) TusDegisti(); };
            Action sesBolumu = () =>
            {
                bool vmixS = A.Tus.Sayfa == 0, pcS = A.Tus.SesSayfasi;
                foreach (var c in vmixSesleri) c.Visible = vmixS || pcS && adimlar.Contains(c);
                foreach (var c in pcSesleri) c.Visible = pcS;
                btnPcSes.Text = A.Tus.Cihazlar.Count == 0 ? Dil.T("Ses giriş / çıkışlarını seç…", "Choose inputs / outputs…", "Ein- / Ausgänge wählen…") : A.Tus.Cihazlar.Count + Dil.T(" cihaz seçili…", " devices selected…", " Geräte gewählt…");
            };
            ipucu.SetToolTip(cmbResim, Dil.T("Görüntüler yalnızca vMix bu bilgisayardaysa gelir. Fonksiyon tuşunda Preview'deki giriş görünür.", "Pictures only work when vMix runs on this computer. A Function button shows the input in Preview.", "Bilder nur, wenn vMix auf diesem Rechner läuft. Eine Funktionstaste zeigt den Eingang in Preview."));

            // vMix'teki girişleri listeye yazar; seçili giriş vMix'te yoksa en üstte adıyla durur
            Action<ComboBox, string, string, bool> girisYaz = (c, key, ad, sesli) =>
            {
                bool eski = yaziyor; yaziyor = true;
                c.BeginUpdate(); c.Items.Clear(); int sec = -1; var s = VmixMotor.Son;
                if (s.D != null)
                    foreach (var kv in s.D.Where(g => g.Key.StartsWith("giris:") && (!sesli || g.Value.Yuzde >= 0)))
                    {
                        if (kv.Key == "giris:" + key) sec = c.Items.Count;
                        c.Items.Add(new TusSecim { Key = kv.Key.Substring(6), Ad = kv.Value.Ad, Yazi = kv.Value.No + "  ·  " + VmixMotor.Sade(kv.Value.Ad, kv.Value.CagriNo) });
                    }
                if (sec < 0 && key != "") { c.Items.Insert(0, new TusSecim { Key = key, Ad = ad, Yazi = VmixMotor.Sade(ad, null) + (s.D == null ? "" : Dil.T("  (vMix'te yok)", "  (not in vMix)", "  (nicht in vMix)")) }); sec = 0; }
                c.SelectedIndex = sec; c.EndUpdate(); yaziyor = eski;
            };
            Func<VmixTus> anaTus = () => A.Tus.Al(izgara.Secili);
            Func<VmixTus> secili = () => { var t = anaTus(); return !ikinciSekme ? t : t == null ? null : t.Ikinci; };
            Action secimYaz = () =>
            {
                yaziyor = true;
                string simdiki = A.Tus.Sayfa + ":" + izgara.Secili; if (simdiki != sekmeYeri) { sekmeYeri = simdiki; ikinciSekme = uzunSecili; }   // v36.0: seçilen sekme kalır
                bool ikiOlur = VmixMotor.IkinciOlur(anaTus()); if (!ikiOlur) ikinciSekme = false;
                btnUzun.Enabled = ikiOlur;
                btnKisa.BackColor = ikinciSekme ? Tema.Dugme : Tema.Mavi; btnKisa.ForeColor = ikinciSekme ? Tema.Metin : Color.White;
                btnUzun.BackColor = ikinciSekme ? Tema.Mavi : Tema.Dugme; btnUzun.ForeColor = ikinciSekme ? Color.White : Tema.Metin;
                var t = secili() ?? new VmixTus(); var yer = izgara.Secili.Split(',');
                lblSecili.Text = izgara.SecimSayisi > 1 ? izgara.SecimSayisi + Dil.T(" tuş seçili  ·  Ctrl+C / X / V", " buttons selected  ·  Ctrl+C / X / V", " Tasten gewählt  ·  Strg+C / X / V")
                    : Dil.T("Seçili tuş: ", "Selected button: ", "Gewählte Taste: ") + (int.Parse(yer[0]) + 1) + Dil.T(". satır, ", ". row, ", ". Zeile, ") + (int.Parse(yer[1]) + 1) + Dil.T(". sütun", ". column", ". Spalte");
                bool stinger = t.Tur == "islev" && t.Gecis == "stinger";
                string tur_ = t.Tur == "efekt" && A.Tus.Sayfa > 0 ? "efekt" : fonk(t.Tur) ? "islev" : t.Tur == "sistem" && Sistem.PencereMi(t.Gecis) ? "pencere" : t.Tur == "sistem" && t.Gecis == "slogo" ? "logo" : t.Tur;
                turDoldur(tur_); cmbTur.SelectedIndex = Math.Max(0, turSirasi.IndexOf(tur_));
                bool stream = t.Tur == "komut" && t.Gecis == "stream";
                cmbNo.Items.Clear(); if (stream) cmbNo.Items.Add(Dil.T("Hepsi", "All", "Alle"));
                for (int i = 1; i <= (stream ? VmixMotor.EnCokStream : stinger ? 4 : 8); i++) cmbNo.Items.Add(stream ? "Stream " + i : i.ToString());
                cmbNo.SelectedIndex = stream ? VmixMotor.StreamNo(t) : Math.Min(cmbNo.Items.Count, t.No) - 1;
                bool yalnizLogo = tur_ == "logo";
                gecisDoldur(yalnizLogo ? "sistem" : t.Tur == "panel" || t.Tur == "altyazi" || t.Tur == "cihaz" || t.Tur == "sayfa" || t.Tur == "sistem" || t.Tur == "sensor" || t.Tur == "ha" ? tur_ : "islev");
                cmbGecis.SelectedIndex = !islevli(t.Tur) ? -1 : secenekler.FindIndex(x => x[0] == t.Tur && (t.Tur == "key" || x[1] == t.Gecis));
                var kutuAdi = Sistem.KutuAdi(t); if (txtYazi.Text != kutuAdi) txtYazi.Text = kutuAdi; txtYazi.Enabled = t.Tur == "sensor" || t.Tur == "key" || t.Tur == "keyon" || t.Tur == "komut" || t.Tur == "panel" || t.Tur == "efekt" || t.Tur == "vm" || t.Tur == "ses" || t.Tur == "altyazi" || t.Tur == "cihaz" || t.Tur == "sayfa" || t.Tur == "sistem" || t.Tur == "ha";
                nudSure2.Value = t.Tur == "cihaz" ? 0 : t.Sure;
                int r = Array.IndexOf(sureler, t.Resim); cmbResim.SelectedIndex = r < 0 ? 2 : r;
                cmbGiris.Enabled = t.GirisIster; cmbNo.Enabled = t.Tur == "key" || t.Tur == "keyon" || stinger || stream; cmbGecis.Enabled = islevli(t.Tur);
                bool yalnizEfekt = tur_ == "efekt";   // vMix dışındaki sayfada fonksiyon listesi gerekmez
                cmbGecis.Visible = t.Tur != "vm" && !yalnizLogo && !yalnizEfekt; etiketler[1].Visible = t.Tur != "vm" && !yalnizEfekt; etiketler[1].Text = yalnizLogo ? "Logo" : Dil.T("Fonksiyon", "Function", "Funktion");
                nudSure2.Enabled = t.Tur == "islev" && !stinger && t.Gecis != "cut"; cmbResim.Enabled = t.Tur != "";
                if (t.Tur == "islev") { cmbGiris.Items.Clear(); cmbGiris.Items.Add("Preview"); cmbGiris.SelectedIndex = 0; }   // geçişler her zaman Preview'deki girişi yayına alır
                else if (t.Tur != "ptz") girisYaz(cmbGiris, t.Giris, t.Ad, false);
                ptzYaz(t);
                if (t.Tur != "ptz") etiketler[3].Text = stream ? "Stream" : adlar[0][1];
                bool efekt = t.Tur == "efekt", komut = t.Tur == "komut" || t.Tur == "panel" || efekt || t.Tur == "vm" || t.Tur == "ses" || t.Tur == "altyazi" || t.Tur == "cihaz" || t.Tur == "sayfa" || t.Tur == "sistem" || t.Tur == "ha", gecis = t.Tur == "islev";   // komut tuşunda logo süre satırında, geçiş tuşunda ad satırında durur
                btnLogo.Top = (yalnizLogo ? cmbGecis.Top : gecis ? txtYazi.Top : nudSure2.Top) - 1; txtYazi.Visible = !gecis && !yalnizLogo;
                etiketler[4].Text = gecis ? "Logo" : yalnizLogo ? "" : adIsim;
                btnLogo.Visible = komut || gecis;
                // Küçült / büyüt ikonu ya da logosu olan her tuşta görünür
                bool resimli = btnLogo.Visible && (!yalnizLogo || TusLogo.Al(t.Ad) != null);
                // "Logo" yazısının yanında durur; yer, ekran ölçeğine göre büyümüş düğmelerden hesaplanır
                btnBuyut.Location = new Point(btnLogo.Left - btnBuyut.Width - 6, btnLogo.Top); btnKucult.Location = new Point(btnBuyut.Left - btnKucult.Width - 2, btnLogo.Top);
                if (resimli) { btnKucult.BringToFront(); btnBuyut.BringToFront(); }
                btnKucult.Visible = btnBuyut.Visible = resimli; btnKucult.Enabled = t.Boy > VmixTus.EnKucukBoy; btnBuyut.Enabled = t.Boy < VmixTus.EnBuyukBoy;
                btnLogo.Goster(t.Ad, yalnizLogo);
                if (komut) nudSure2.Visible = lblSure.Visible = false;
                if (t.Tur != "ptz") etiketler[5].Text = yalnizLogo ? "" : komut ? "Logo" : adlar[0][2];
                // Ses efektinde: dosya, çıkış cihazı ve ses düzeyi satırları
                btnEfekt.Visible = cmbCikis.Visible = nudEfektSes.Visible = lblEfektSes.Visible = efekt;
                if (efekt)
                {
                    cmbGiris.Visible = cmbNo.Visible = cmbResim.Visible = false;
                    etiketler[2].Text = Dil.T("Ses dosyası", "Sound file", "Tondatei"); etiketler[3].Text = Dil.T("Ses çıkışı", "Sound output", "Tonausgang"); etiketler[6].Text = Dil.T("Ses %", "Volume %", "Lautstärke %");
                    btnEfekt.Text = t.Giris == "" ? Dil.T("Dosya seç…", "Choose file…", "Datei wählen…") : Path.GetFileName(t.Giris);
                    cmbCikis.Items.Clear(); cmbCikis.Items.Add(Dil.T("Windows varsayılanı", "Windows default", "Windows-Standard"));
                    foreach (var c in Efekt.CikisAdlari()) cmbCikis.Items.Add(c);
                    if (A.Tus.EfektCikis != "" && !cmbCikis.Items.Contains(A.Tus.EfektCikis)) cmbCikis.Items.Add(A.Tus.EfektCikis);
                    cmbCikis.SelectedIndex = Math.Max(0, cmbCikis.Items.IndexOf(A.Tus.EfektCikis));
                    nudEfektSes.Value = A.Tus.EfektSes;
                }
                // Panel: isimlikte hangi konuk, hazır ayarda hangisi
                if (t.Tur == "panel" && (t.Gecis == "isimlik" || t.Gecis == "hazir"))
                {
                    bool isimlik = t.Gecis == "isimlik";
                    etiketler[3].Text = isimlik ? Dil.T("Konuk", "Guest", "Gast") : Dil.T("Hazır ayar", "Preset", "Vorlage");
                    cmbNo.Visible = cmbNo.Enabled = true; cmbNo.Items.Clear();
                    if (isimlik) { cmbNo.Items.Add(Dil.T("Hepsi", "All", "Alle")); for (int i = 1; i <= 6; i++) cmbNo.Items.Add(i.ToString()); int n; cmbNo.SelectedIndex = int.TryParse(t.Giris, out n) && n >= 1 && n <= 6 ? n : 0; }
                    else { var pd = PanelBaglanti.Son; if (pd != null) foreach (var h in pd.Hazirlar) cmbNo.Items.Add(h); if (t.Giris != "" && !cmbNo.Items.Contains(t.Giris)) cmbNo.Items.Add(t.Giris); cmbNo.SelectedIndex = cmbNo.Items.IndexOf(t.Giris); }
                }
                // Voicemeeter düğmesinde: kaçıncı düğme ve davranışı
                bool vm = t.Tur == "vm";
                cmbDugme.Visible = btnVmDosya.Visible = cmbDavranis.Visible = vm;
                if (vm)
                {
                    cmbGiris.Visible = cmbNo.Visible = cmbResim.Visible = nudSure2.Visible = lblSure.Visible = false;
                    etiketler[2].Text = Dil.T("Düğme", "Button", "Taste"); etiketler[3].Text = Dil.T("Davranış", "Behavior", "Verhalten"); etiketler[6].Text = "";
                    var liste = Voicemeeter.Dugmeler(A.Tus.VmDosya);
                    dugmeNolari.Clear(); cmbDugme.Items.Clear();
                    foreach (var n in (liste.Count > 0 ? liste.Select(x => x.No) : Enumerable.Range(1, Voicemeeter.EnCok)).Concat(new[] { t.No }).Distinct().OrderBy(x => x))
                    {
                        var vd = liste.FirstOrDefault(x => x.No == n);
                        dugmeNolari.Add(n); cmbDugme.Items.Add(n + (vd != null && vd.Ad != "" ? " · " + vd.Ad : ""));
                    }
                    cmbDugme.SelectedIndex = dugmeNolari.IndexOf(t.No); cmbDavranis.SelectedIndex = t.Sure == 1 ? 1 : 0;
                }
                // Mikrofon tuşu, Canlı Altyazı ve ses cihazı: kendi satırları
                bool mikT = t.Tur == "ses", ca = t.Tur == "altyazi", cih = t.Tur == "cihaz";
                btnMik.Visible = mikT; cmbCihaz.Visible = cmbRol.Visible = cih;
                string komutAdi = ca ? t.Gecis.Substring(3) : "";
                cmbDeger.Visible = komutAdi == "dil" || komutAdi == "hedef" || komutAdi == "kayit";
                if (mikT || ca || cih)
                {
                    cmbGiris.Visible = cmbNo.Visible = cmbResim.Visible = false;
                    etiketler[2].Text = etiketler[3].Text = etiketler[6].Text = "";
                }
                if (mikT)
                {
                    etiketler[2].Text = Dil.T("Mikrofon", "Microphone", "Mikrofon");
                    btnMik.Text = t.Giris == "" ? Dil.T("Giriş seç…", "Choose inputs…", "Eingänge wählen…")
                        : t.Giris.Contains(";") ? t.Giris.Split(';').Length + Dil.T(" giriş seçili…", " inputs selected…", " Eingänge gewählt…") : VmixMotor.Sade(t.Ad, null);
                }
                if (cmbDeger.Visible)
                {
                    bool kayit = komutAdi == "kayit"; var h = CanliAltyazi.Bak();
                    etiketler[3].Text = kayit ? Dil.T("Kayıtlı ayar", "Saved setting", "Einstellung") : Dil.T("Dil", "Language", "Sprache");
                    degerler.Clear();
                    if (!kayit) degerler.Add(new[] { "", Dil.T("Sıradaki (her basışta)", "Next (each press)", "Nächste (je Druck)") });
                    if (h != null) degerler.AddRange(kayit ? h.Kayitlar.Select(x => new[] { x, x }) : h.Diller);
                    string su = kayit ? t.Ad : t.Giris;
                    if (su != "" && !degerler.Any(x => x[0] == su)) degerler.Add(new[] { su, t.Ad });
                    cmbDeger.Items.Clear(); foreach (var x in degerler) cmbDeger.Items.Add(x[1]);
                    if (h == null) { degerler.Add(null); cmbDeger.Items.Add(Dil.T("(liste için Canlı Altyazı açık olmalı)", "(open Live Subtitles for the list)", "(Live-Untertitel für die Liste öffnen)")); }
                    cmbDeger.SelectedIndex = degerler.FindIndex(x => x != null && x[0] == su);
                }
                if (cih)
                {
                    etiketler[2].Text = Dil.T("Cihaz", "Device", "Gerät"); etiketler[3].Text = Dil.T("Ne için", "Use for", "Wofür");
                    cihazlar.Clear(); cihazlar.AddRange(SesCihazi.Liste(t.Gecis == "cgiris"));
                    if (t.Giris != "" && !cihazlar.Any(x => x.Id == t.Giris)) cihazlar.Add(new SesCihazi.Aygit { Id = t.Giris, Ad = t.Ad });
                    cmbCihaz.Items.Clear();
                    foreach (var x in cihazlar) cmbCihaz.Items.Add(x.Ad + (x.Bagli ? "" : Dil.T("  (bağlı değil)", "  (not connected)", "  (nicht verbunden)")));
                    cmbCihaz.SelectedIndex = cihazlar.FindIndex(x => x.Id == t.Giris); cmbRol.SelectedIndex = Math.Max(0, Math.Min(2, t.Sure));
                }
                // Home Assistant tuşu: cihaz ve bağlantı
                bool ev = t.Tur == "ha", betik = ev && t.Gecis == "betik", arti = ev && (t.Gecis == "arti" || t.Gecis == "eksi"), lamba = ev && t.Gecis == "lamba";
                cmbHa.Visible = ev && !lamba; btnHa.Visible = ev; cmbHaAc.Visible = betik || arti; cmbHaKapat.Visible = betik; nudHaAdim.Visible = arti;
                btnHa.Top = betik || arti ? cmbHaKapat.Bottom + 4 : cmbHaAc.Top - 1;
                if (ev)
                {
                    cmbGiris.Visible = cmbNo.Visible = cmbResim.Visible = false;
                    etiketler[2].Text = lamba ? "" : Dil.T("Cihaz", "Device", "Gerät");
                    etiketler[3].Text = betik ? Dil.T("Açma betiği", "On script", "Ein-Skript") : arti ? Dil.T("2. lamba (DMX)", "Lamp 2 (DMX)", "Lampe 2 (DMX)") : "";
                    etiketler[6].Text = betik ? Dil.T("Kapatma betiği", "Off script", "Aus-Skript") : arti ? Dil.T("Adım (0 = kendisi)", "Step (0 = automatic)", "Schritt (0 = automatisch)") : "";
                    // Betik, gösterge, +/− ve lamba tuşunda logo: yalnız aç / kapat tuşlarında
                    if (!(betik || t.Gecis == "varlik")) { btnLogo.Visible = btnKucult.Visible = btnBuyut.Visible = false; if (!lamba) etiketler[5].Text = ""; }
                    HomeAssistant.ListeIste(haListeGeldi, false);
                    var parca = HomeAssistant.Parcalar(t.Giris);
                    Func<int, string> al = n => n < parca.Length ? parca[n] : "";
                    haVarliklar.Clear(); if (HomeAssistant.Liste != null) haVarliklar.AddRange(HomeAssistant.Liste.Where(x => HomeAssistant.Uyar(t.Gecis, x.Id)));
                    if (al(0) != "" && !haVarliklar.Any(x => x.Id == al(0))) haVarliklar.Insert(0, new HomeAssistant.Varlik { Id = al(0) });
                    cmbHa.BeginUpdate(); cmbHa.Items.Clear(); foreach (var x in haVarliklar) cmbHa.Items.Add(x.ToString());
                    if (haVarliklar.Count == 0) cmbHa.Items.Add(!HomeAssistant.Ayarli ? Dil.T("(önce Bağlantı…)", "(set up Connection… first)", "(zuerst Verbindung…)")
                        : HomeAssistant.ListeHatasi != "" ? Dil.T("(bağlanılamadı)", "(could not connect)", "(keine Verbindung)") : Dil.T("(liste alınıyor…)", "(loading…)", "(wird geladen…)"));
                    cmbHa.SelectedIndex = haVarliklar.FindIndex(x => x.Id == al(0)); cmbHa.EndUpdate();
                    Action<ComboBox, List<string>, string, Func<string, bool>, bool> doldur = (kutusu, idler, secili_, uyar, yokOlur) =>
                    {
                        idler.Clear(); kutusu.BeginUpdate(); kutusu.Items.Clear();
                        if (yokOlur) { idler.Add(""); kutusu.Items.Add(Dil.T("(yok)", "(none)", "(keine)")); }
                        var l = HomeAssistant.Liste == null ? new List<HomeAssistant.Varlik>() : HomeAssistant.Liste.Where(x => uyar(x.Id)).ToList();
                        if (secili_ != "" && !l.Any(x => x.Id == secili_)) l.Insert(0, new HomeAssistant.Varlik { Id = secili_ });
                        foreach (var x in l) { idler.Add(x.Id); kutusu.Items.Add(x.ToString()); }
                        kutusu.SelectedIndex = secili_ == "" && !yokOlur ? -1 : idler.IndexOf(secili_); kutusu.EndUpdate();
                    };
                    if (betik)
                    {
                        doldur(cmbHaAc, acIdler, al(1), id => HomeAssistant.Alan(id) == "script", false);
                        doldur(cmbHaKapat, kapatIdler, al(2), id => HomeAssistant.Alan(id) == "script", false);
                    }
                    if (arti) { doldur(cmbHaAc, acIdler, al(1), id => HomeAssistant.Uyar("arti", id), true); nudHaAdim.Value = Math.Min(1000, t.Sure); }
                }
                // Sensör tuşu: hangi değer(ler); liste ise kaç tuş genişliğinde ve yüksekliğinde
                bool sensor = t.Tur == "sensor", sListe = sensor && t.Gecis == "liste";
                cmbSensor.Visible = sensor && !sListe; btnSensor.Visible = sListe; cmbYuk.Visible = sListe; btnSensorRenk.Visible = sensor && !sListe;
                btnSurucu.Visible = sensor && SensorServis.Olur && !SensorServis.Kurulu || sensor && SensorServis.Kuruluyor; btnSurucu.Enabled = !SensorServis.Kuruluyor; lblSensor.Visible = sensor && !btnSurucu.Visible;
                if (sensor)
                {
                    cmbGiris.Visible = cmbNo.Visible = cmbResim.Visible = nudSure2.Visible = lblSure.Visible = btnLogo.Visible = btnKucult.Visible = btnBuyut.Visible = false;
                    etiketler[1].Text = Dil.T("Görünüş", "View", "Ansicht");
                    etiketler[2].Text = sListe ? Dil.T("Değerler", "Values", "Werte") : Dil.T("Değer", "Value", "Wert");
                    etiketler[3].Text = sListe ? Dil.T("Genişlik (tuş)", "Width (buttons)", "Breite (Tasten)") : "";
                    etiketler[5].Text = sListe ? Dil.T("Yükseklik (tuş)", "Height (buttons)", "Höhe (Tasten)") : ""; etiketler[6].Text = btnSurucu.Visible ? Dil.T("Sıcaklık", "Temperature", "Temperatur") : "";
                    if (!sListe) etiketler[3].Text = Dil.T("Renk", "Color", "Farbe");
                    btnSurucu.Text = SensorServis.Kuruluyor ? Dil.T("Kuruluyor…", "Installing…", "Wird installiert…") : Dil.T("Sıcaklıkları aç", "Turn on temperatures", "Temperaturen aktivieren");
                    lblSensor.Text = SensorServis.Sessiz ? Dil.T("Sıcaklıklar okunamadı.", "Temperatures could not be read.", "Temperaturen konnten nicht gelesen werden.") : "";
                    var idler = Sensorler.Idler(t); var degerListesi = Sensorler.Secenekler(idler);
                    btnSensorRenk.BackColor = Sensorler.Ham(t).Select(Sensorler.Renk).DefaultIfEmpty(Color.White).First();
                    if (sListe)
                    {
                        btnSensor.Text = idler.Length == 0 ? Dil.T("Değer seç…", "Choose values…", "Werte wählen…") : idler.Length + Dil.T(" değer seçili…", " values selected…", " Werte gewählt…");
                        cmbNo.Visible = cmbNo.Enabled = true; cmbNo.Items.Clear(); for (int i = 1; i <= 8; i++) cmbNo.Items.Add(i.ToString()); cmbNo.SelectedIndex = Math.Max(1, Math.Min(8, t.No)) - 1;
                        cmbYuk.Items.Clear(); for (int i = 1; i <= TusAyar.EnCokSatir; i++) cmbYuk.Items.Add(i.ToString()); cmbYuk.SelectedIndex = Math.Max(1, Math.Min(TusAyar.EnCokSatir, t.Sure)) - 1;
                    }
                    else
                    {
                        sensorIdler.Clear(); cmbSensor.BeginUpdate(); cmbSensor.Items.Clear();
                        foreach (var v in degerListesi) { sensorIdler.Add(v.Id); cmbSensor.Items.Add(v.Uzun + "  ·  " + v.Tam); }
                        if (idler.Length > 0 && !sensorIdler.Contains(idler[0])) { sensorIdler.Add(idler[0]); cmbSensor.Items.Add(idler[0]); }
                        cmbSensor.SelectedIndex = idler.Length > 0 ? sensorIdler.IndexOf(idler[0]) : -1; cmbSensor.EndUpdate();
                    }
                }

                // Sayfa tuşu: hangi sayfa
                if (t.Tur == "sayfa")
                {
                    cmbGiris.Visible = cmbResim.Visible = false; etiketler[2].Text = etiketler[6].Text = "";
                    bool git = t.Gecis == "sayfagit";
                    cmbNo.Visible = cmbNo.Enabled = git; etiketler[3].Text = git ? Dil.T("Sayfa no", "Page no.", "Seite Nr.") : "";
                    cmbNo.Items.Clear(); for (int i = 1; i <= Math.Max(A.Tus.Sayfalar.Count, t.No); i++) cmbNo.Items.Add(i.ToString());
                    cmbNo.SelectedIndex = t.No - 1;
                }
                // Sistem tuşları: açılacak şey, kısayol ya da metin
                string sis = t.Tur == "sistem" ? t.Gecis : "";
                bool metin = sis == "smetin";
                bool pen = Sistem.PencereMi(sis), ozel = sis == "wozel";
                txtDeger.Visible = sis == "sprogram" || sis == "sdosya" || sis == "sweb" || metin || ozel;
                txtDeger.Top = ozel ? cmbNo.Top : cmbGiris.Top; txtDeger.Width = ozel ? btnSec.Width : cmbGiris.Width;
                cmbEkran.Visible = pen; btnKonum.Visible = ozel; btnKonum.Enabled = true; btnKonum.Text = Dil.T("Al (3 sn sonra)", "Take (in 3 s)", "Holen (in 3 s)");
                txtKisayol.Visible = chkWin.Visible = sis == "skisayol";
                btnSec.Visible = sis == "sprogram" || sis == "sdosya"; btnKlasor.Visible = sis == "sdosya";
                if (sis != "")
                {
                    cmbGiris.Visible = cmbNo.Visible = cmbResim.Visible = false;
                    etiketler[2].Text = sis == "sprogram" ? Dil.T("Program", "Application", "Programm") : sis == "sdosya" ? Dil.T("Dosya / klasör", "File / folder", "Datei / Ordner") : sis == "sweb" ? Dil.T("Adres", "Address", "Adresse")
                        : sis == "skisayol" ? Dil.T("Kısayol (basın)", "Shortcut (press)", "Kürzel (drücken)") : metin ? Dil.T("Metin", "Text", "Text") : "";
                    etiketler[3].Text = etiketler[6].Text = "";
                    if (txtDeger.Multiline != metin) { txtDeger.Multiline = metin; txtDeger.AcceptsReturn = metin; } txtDeger.Height = metin ? cmbNo.Bottom - cmbGiris.Top : cmbGiris.Height;
                    var deger = ozel ? (t.Giris.Contains(",") ? t.Giris.Split(';').Last() : "") : sis == "sprogram" && Uygulamalar.Ad(t.Giris) != "" ? Uygulamalar.Ad(t.Giris) : t.Giris;
                    if (txtDeger.Text != deger) txtDeger.Text = deger;
                    Uygulamalar.Ipucu(txtDeger, sis == "sprogram" ? Dil.T("Uygulama adını yazın…", "Type an app name…", "App-Namen eingeben…") : "");
                    if (pen)
                    {
                        etiketler[2].Text = Dil.T("Ekran", "Screen", "Bildschirm");
                        etiketler[3].Text = ozel ? Dil.T("x, y, en, boy", "x, y, width, height", "x, y, Breite, Höhe") : "";
                        int no = PencereYeri.EkranNo(t.Giris);
                        ekranlar = Screen.AllScreens.Select(x => PencereYeri.EkranNo(x.DeviceName)).Where(x => x > 0).Concat(new[] { no }).Where(x => x > 0).Distinct().OrderBy(x => x).ToList();
                        ekranlar.Insert(0, 0);
                        cmbEkran.Items.Clear();
                        foreach (var i in ekranlar) cmbEkran.Items.Add(i == 0 ? Dil.T("Pencerenin olduğu ekran", "The window's screen", "Bildschirm des Fensters") : Dil.T("Ekran ", "Screen ", "Bildschirm ") + i);
                        cmbEkran.SelectedIndex = ekranlar.IndexOf(no);
                    }
                    txtKisayol.Text = t.Giris; chkWin.Checked = t.Giris.Split('+').Contains("Win");
                    btnSec.Text = sis == "sprogram" ? Dil.T("Program seç…", "Choose…", "Wählen…") : Dil.T("Dosya seç…", "File…", "Datei…");
                }
                // vMix sayfası dışındaki boş tuşta vMix satırları (giriş, süre, küçük görüntü) görünmez
                if (t.Tur == "" && A.Tus.Sayfa > 0)
                {
                    foreach (var c in new Control[] { cmbGecis, etiketler[1], cmbGiris, cmbNo, txtYazi, nudSure2, lblSure, cmbResim }) c.Visible = false;
                    for (int i = 2; i <= 6; i++) etiketler[i].Text = "";
                }
                // İkinci görevde tuşun adı, logosu ve küçük görüntüsü yoktur: tuş ilk görevine göre görünür
                if (ikinciSekme)
                {
                    txtYazi.Visible = btnLogo.Visible = btnKucult.Visible = btnBuyut.Visible = cmbResim.Visible = false;
                    etiketler[4].Text = ""; if (etiketler[5].Text == "Logo") etiketler[5].Text = "";
                    if (t.Tur != "efekt" && t.Tur != "ptz") etiketler[6].Text = "";
                }
                yaziyor = false;
            };
            Action<Action<VmixTus>> degistir = f =>
            {
                if (yaziyor) return;
                var t = secili();
                if (t == null)
                {
                    if (!ikinciSekme) A.Tus.T[izgara.Secili] = t = new VmixTus();
                    else if (anaTus() != null) anaTus().Ikinci = t = new VmixTus();
                    else return;
                }
                f(t);
                var ana = anaTus(); if (ana != null && ana.Ikinci != null && (ana.Tur == "" || ana.Ikinci.Tur == "")) ana.Ikinci = null;
                secimYaz(); TusDegisti();
            };
            btnKisa.Click += (o, e) => { ikinciSekme = uzunSecili = false; secimYaz(); };
            btnUzun.Click += (o, e) => { ikinciSekme = uzunSecili = true; secimYaz(); };
            izgara.SecimDegisti = secimYaz; olceklendi = secimYaz;
            izgara.Tasindi = TusDegisti;
            izgara.Bildir = yazi => MessageBox.Show(this, yazi, Baslik);
            izgara.Onay = soru => MessageBox.Show(this, soru, Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            ipucu.SetToolTip(izgara, Dil.T("Ctrl / Shift + tıkla: çoklu seçim · sağ tık: kopyala, kes, yapıştır", "Ctrl / Shift + click: select several · right-click: copy, cut, paste", "Strg / Umschalt + Klick: Mehrfachauswahl · Rechtsklick: kopieren, ausschneiden, einfügen"));
            // Delete: seçili tuşları siler; Ctrl+C / X / V: kopyala, kes, yapıştır (yazı ya da sayı kutusunda yazarken kutuya aittir)
            KeyDown += (o, e) =>
            {
                bool sil = e.KeyCode == Keys.Delete && e.Modifiers == Keys.None;
                bool pano = e.Modifiers == Keys.Control && (e.KeyCode == Keys.C || e.KeyCode == Keys.X || e.KeyCode == Keys.V);
                if (!(sil || pano) || !p.Visible) return;
                Control c = this; while (c is ContainerControl && !(c is UpDownBase) && ((ContainerControl)c).ActiveControl != null) c = ((ContainerControl)c).ActiveControl;
                var liste = c as ComboBox;
                if (c is TextBoxBase || c is UpDownBase || liste != null && (liste.DropDownStyle != ComboBoxStyle.DropDownList || liste.DroppedDown)) return;
                e.Handled = true;
                if (sil) izgara.SeciliSil(); else if (e.KeyCode == Keys.V) izgara.Yapistir(); else izgara.Kopyala(e.KeyCode == Keys.X);
            };
            Action<VmixTus, string> turYaz = (t, yeni) =>
            {
                if (t.Tur == "efekt") t.Giris = "";
                if (t.Tur == "altyazi" || t.Tur == "cihaz" || t.Tur == "ses" && t.Giris.Contains(";")) { t.Giris = ""; t.Ad = ""; }
                if (t.Tur == "cihaz" || yeni == "cihaz" || yeni == "altyazi" || yeni == "sayfa") { t.Giris = ""; t.Ad = ""; t.Sure = 0; }
                if (t.Tur == "sayfa" || yeni == "sayfa") t.No = 1;
                if (t.Tur == "sensor" || yeni == "sensor") { t.Giris = ""; t.Ad = ""; t.Yazi = ""; t.No = 1; t.Sure = 0; t.Resim = 0; }
                if (t.Tur == "sistem" || yeni == "sistem") { t.Giris = ""; t.Ad = ""; }
                if (yeni == "ses" && !t.GirisIster) { t.Giris = ""; t.Ad = ""; }
                if (t.Tur == "vm" || yeni == "vm") { t.No = 1; t.Sure = 0; }
                if (yeni == "vm") { t.Giris = ""; t.Resim = 0; }
                if (t.Tur == "ha" || yeni == "ha") { t.Giris = ""; t.Ad = ""; t.Yazi = ""; t.Resim = 0; }
                if (yeni == "islev" || yeni == "komut" || yeni == "ptz" || yeni == "panel" || yeni == "efekt" || yeni == "ses" || yeni == "altyazi" || yeni == "cihaz" || yeni == "sayfa" || yeni == "sistem") t.Resim = 0; else if (t.Tur == "islev" || t.Tur == "komut" || t.Tur == "ptz" || t.Tur == "") t.Resim = 2;
                if (yeni == "ptz") { t.No = 1; string son = A.Tus.T.Values.Where(x => x.Tur == "ptz").Select(x => x.Giris).LastOrDefault() ?? ""; t.Giris = son; t.Ad = ""; }   // son kullanılan kamera hazır gelsin
                else if (t.Tur == "ptz") { t.No = 1; t.Giris = ""; }   // geçiş tuşunda görüntü isteğe bağlı
                if (yeni != "komut" && yeni != "islev" && yeni != "panel" && yeni != "efekt" && yeni != "vm" && yeni != "ses" && yeni != "altyazi" && yeni != "cihaz" && yeni != "sayfa" && yeni != "sistem" && yeni != "ha" && TusLogo.Al(t.Ad) != null) t.Ad = "";
                t.Tur = yeni;
            };
            cmbTur.SelectedIndexChanged += (o, e) => degistir(t =>
            {
                if (cmbTur.SelectedIndex < 0) return; string yeni = turSirasi[cmbTur.SelectedIndex]; if (yeni == "islev" && fonk(t.Tur)) return;
                bool pencereydi = t.Tur == "sistem" && Sistem.PencereMi(t.Gecis);
                bool logoydu = t.Tur == "sistem" && t.Gecis == "slogo";
                if (yeni == "logo") { if (!logoydu) { string logo = TusLogo.Al(t.Ad) != null ? t.Ad : ""; turYaz(t, "sistem"); t.Gecis = "slogo"; t.Giris = t.Yazi = ""; t.Ad = logo; } return; }
                if (yeni == "pencere") { if (!pencereydi) { turYaz(t, "sistem"); t.Gecis = "wsol"; t.Giris = ""; t.Ad = ""; } return; }
                if (yeni == "sistem" && (pencereydi || logoydu)) { t.Gecis = "sprogram"; t.Giris = ""; t.Ad = ""; return; }
                if (yeni == t.Tur) return;
                turYaz(t, yeni);
                if (yeni == "islev" && !VmixMotor.Gecisler.Any(g => g[0] == t.Gecis)) t.Gecis = "cut";
                if (yeni == "panel") { t.Gecis = "kart"; t.Giris = ""; t.Ad = ""; }
                if (yeni == "efekt") { t.Gecis = "cal"; t.Giris = t.Ad = ""; }
                if (yeni == "vm") { t.Gecis = "dugme"; t.Giris = ""; t.Ad = ""; }
                if (yeni == "ha") t.Gecis = "varlik";
                if (yeni == "altyazi") t.Gecis = "ca_baslat";
                if (yeni == "cihaz") t.Gecis = "ccikis";
                if (yeni == "sayfa") t.Gecis = "sayfagit";
                if (yeni == "sistem") t.Gecis = "sprogram";
            });
            btnMik.Click += (o, e) =>
            {
                var t = secili(); if (t == null) return;
                var s = VmixMotor.Son; var liste = new List<string[]>(); var yazilar = new List<string>(); var isaretli = new HashSet<int>();
                var kimlik = t.Giris == "" ? new string[0] : t.Giris.Split(';'); var ad = t.Ad.Split(VmixMotor.AdAyraci);
                var kalan = kimlik.Select((x, i) => new[] { x, i < ad.Length ? ad[i] : "" }).ToList();
                if (s.D != null)
                    foreach (var kv in s.D.Where(g => g.Key.StartsWith("giris:") && g.Value.Yuzde >= 0))
                    {
                        var eski = kalan.FirstOrDefault(x => "giris:" + x[0] == kv.Key);
                        if (eski != null) { kalan.Remove(eski); isaretli.Add(liste.Count); }
                        liste.Add(new[] { kv.Key.Substring(6), kv.Value.Ad }); yazilar.Add(kv.Value.No + "  ·  " + VmixMotor.Sade(kv.Value.Ad, kv.Value.CagriNo));
                    }
                foreach (var x in kalan) { isaretli.Add(liste.Count); liste.Add(x); yazilar.Add(VmixMotor.Sade(x[1], null) + (s.D == null ? "" : Dil.T("  (vMix'te yok)", "  (not in vMix)", "  (nicht in vMix)"))); }
                if (liste.Count == 0) { MessageBox.Show(this, Dil.T("Giriş listesi için vMix açık ve bağlı olmalı.", "vMix must be open and connected to list the inputs.", "Für die Eingangsliste muss vMix laufen und verbunden sein."), Baslik); return; }
                using (var f = new Form { Text = Dil.T("Mikrofon", "Microphone", "Mikrofon"), ClientSize = new Size(360, 340), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.Dpi })
                {
                    var lb = new CheckedListBox { Location = new Point(12, 12), Size = new Size(336, 272), CheckOnClick = true, IntegralHeight = false };
                    for (int i = 0; i < liste.Count; i++) lb.Items.Add(yazilar[i], isaretli.Contains(i));
                    var tamam = new Button { Text = Dil.T("Tamam", "OK", "OK"), DialogResult = DialogResult.OK, Location = new Point(162, 296), Size = new Size(90, 30) };
                    var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), DialogResult = DialogResult.Cancel, Location = new Point(258, 296), Size = new Size(90, 30) };
                    f.Controls.AddRange(new Control[] { lb, tamam, vazgec });
                    f.AcceptButton = tamam; f.CancelButton = vazgec;
                    if (f.ShowDialog(this) != DialogResult.OK) return;
                    var sec = lb.CheckedIndices.Cast<int>().Select(i => liste[i]).ToList();
                    degistir(x => { x.Giris = string.Join(";", sec.Select(y => y[0])); x.Ad = string.Join(VmixMotor.AdAyraci.ToString(), sec.Select(y => y[1])); });
                }
            };
            // Program kutusuna yazınca kurulu uygulamalar altında listelenir; seçilince adı ve simgesi tuşa gelir
            var lstUyg = new ListBox { Visible = false, IntegralHeight = false };
            p.Controls.Add(lstUyg);
            var oneri = new List<Uygulamalar.Uyg>(); string oneriYeri = "";
            Action oneriYaz = () =>
            {
                var t = secili();
                if (t == null || t.Tur != "sistem" || t.Gecis != "sprogram" || !txtDeger.Visible) { lstUyg.Visible = false; return; }
                bool hazir = Uygulamalar.Liste != null;
                oneri = Uygulamalar.Ara(Uygulamalar.Liste, txtDeger.Text);
                lstUyg.BeginUpdate(); lstUyg.Items.Clear(); foreach (var u in oneri) lstUyg.Items.Add(u.Ad);
                if (!hazir && Path.DirectorySeparatorChar == '\\' && txtDeger.Text.Trim() != "") lstUyg.Items.Add(Dil.T("Uygulamalar aranıyor…", "Looking for apps…", "Apps werden gesucht…"));
                lstUyg.EndUpdate();
                if (lstUyg.Items.Count == 0) { lstUyg.Visible = false; return; }
                if (oneri.Count > 0) lstUyg.SelectedIndex = 0;
                lstUyg.SetBounds(txtDeger.Left, txtDeger.Bottom + 1, txtDeger.Width, Math.Min(p.ClientSize.Height - txtDeger.Bottom - 8, lstUyg.ItemHeight * Math.Min(12, lstUyg.Items.Count) + 6));
                oneriYeri = A.Tus.Sayfa + ":" + izgara.Secili; lstUyg.Visible = true; lstUyg.BringToFront();
            };
            Action uygSec = () =>
            {
                int i = lstUyg.SelectedIndex; if (!lstUyg.Visible || i < 0 || i >= oneri.Count) return;
                var u = oneri[i]; lstUyg.Visible = false;
                degistir(t =>
                {
                    // Tuştaki ad elle yazılmadıysa uygulamanın adı olur
                    if (t.Yazi == "" || t.Yazi == Kisalt(Uygulamalar.Ad(t.Giris))) t.Yazi = Kisalt(u.Ad);
                    t.Giris = Uygulamalar.Onek + u.Kimlik;
                });
                txtDeger.SelectionStart = txtDeger.TextLength;
            };
            Action uygHazir = () => { try { BeginInvoke((Action)(() => { secimYaz(); if (txtDeger.Focused && lstUyg.Visible) oneriYaz(); izgara.Invalidate(); if (tusPencere != null) tusPencere.Yenile(); })); } catch { } };
            Load += (o, e) => Uygulamalar.Yukle(uygHazir);
            txtDeger.TextChanged += (o, e) =>
            {
                var s0 = secili();
                if (s0 != null && s0.Tur == "sistem" && s0.Gecis == "sprogram" && Uygulamalar.Ad(s0.Giris) != "" && txtDeger.Text == Uygulamalar.Ad(s0.Giris)) return;   // kutuda uygulamanın adı gösteriliyor
                bool elle = s0 != null && s0.Tur == "sistem" && s0.Gecis == "sprogram" && txtDeger.Focused && s0.Giris != txtDeger.Text;
                degistir(t => t.Giris = t.Gecis == "wozel" && t.Tur == "sistem" ? PencereYeri.Yaz(PencereYeri.EkranNo(t.Giris), txtDeger.Text) : txtDeger.Text);
                if (elle) oneriYaz(); else if (lstUyg.Visible && oneriYeri != A.Tus.Sayfa + ":" + izgara.Secili) lstUyg.Visible = false;
            };
            txtDeger.Enter += (o, e) => { if (Uygulamalar.Liste == null) Uygulamalar.Yukle(uygHazir); };
            txtDeger.KeyDown += (o, e) =>
            {
                if (!lstUyg.Visible) return;
                if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up) { if (oneri.Count > 0) lstUyg.SelectedIndex = Math.Max(0, Math.Min(oneri.Count - 1, lstUyg.SelectedIndex + (e.KeyCode == Keys.Down ? 1 : -1))); }
                else if (e.KeyCode == Keys.Enter) uygSec();
                else if (e.KeyCode == Keys.Escape) lstUyg.Visible = false;
                else return;
                e.Handled = e.SuppressKeyPress = true;
            };
            lstUyg.MouseClick += (o, e) => uygSec();
            EventHandler oneriKapat = (o, e) => BeginInvoke((Action)(() => { if (!txtDeger.Focused && !lstUyg.Focused) lstUyg.Visible = false; }));
            txtDeger.Leave += oneriKapat; lstUyg.Leave += oneriKapat;
            izgara.MouseDown += (o, e) => lstUyg.Visible = false;
            cmbEkran.SelectedIndexChanged += (o, e) => degistir(t =>
            {
                int i = cmbEkran.SelectedIndex; if (i < 0 || i >= ekranlar.Count) return;
                t.Giris = PencereYeri.Yaz(ekranlar[i], t.Gecis == "wozel" && t.Giris.Contains(",") ? t.Giris.Split(';').Last() : null);
            });
            // 3 saniye içinde yeri alınacak pencereye tıklanır
            btnKonum.Click += (o, e) =>
            {
                var t = secili(); if (t == null) return;
                btnKonum.Enabled = false; btnKonum.Text = Dil.T("Pencereye tıklayın…", "Click the window…", "Fenster anklicken…");
                var say = new System.Windows.Forms.Timer { Interval = 3000 };
                say.Tick += (a1, a2) =>
                {
                    say.Dispose(); btnKonum.Enabled = true; btnKonum.Text = Dil.T("Al (3 sn sonra)", "Take (in 3 s)", "Holen (in 3 s)");
                    var yer = PencereYeri.Simdiki();
                    if (yer != null && secili() == t) degistir(x => x.Giris = yer);
                };
                say.Start();
            };
            Func<string, string> winli = k => (chkWin.Checked ? "Win+" : "") + string.Join("+", k.Split('+').Where(x => x != "Win" && x != "").ToArray());
            txtKisayol.Kaydedildi += k => degistir(t => t.Giris = winli(k));
            chkWin.CheckedChanged += (o, e) => degistir(t => t.Giris = winli(t.Giris));
            btnSec.Click += (o, e) =>
            {
                var t = secili(); if (t == null) return; bool program = t.Gecis == "sprogram";
                using (var d = new OpenFileDialog { Title = program ? Dil.T("Program seçin", "Choose the application", "Programm wählen") : Dil.T("Dosya seçin", "Choose the file", "Datei wählen"), DereferenceLinks = true,
                    Filter = program ? Dil.T("Programlar", "Applications", "Programme") + "|*.exe;*.lnk;*.bat;*.cmd|" + Dil.T("Tüm dosyalar", "All files", "Alle Dateien") + "|*.*" : Dil.T("Tüm dosyalar", "All files", "Alle Dateien") + "|*.*" })
                    if (d.ShowDialog(this) == DialogResult.OK) degistir(x => x.Giris = d.FileName);
            };
            btnKlasor.Click += (o, e) =>
            {
                if (secili() == null) return;
                using (var d = new FolderBrowserDialog()) if (d.ShowDialog(this) == DialogResult.OK) degistir(x => x.Giris = d.SelectedPath);
            };
            cmbCihaz.SelectedIndexChanged += (o, e) => { int i = cmbCihaz.SelectedIndex; if (i >= 0 && i < cihazlar.Count) { var c = cihazlar[i]; degistir(t => { t.Giris = c.Id; t.Ad = c.Ad; }); } };
            cmbCihaz.DropDown += (o, e) => { var t = secili(); if (t != null && t.Tur == "cihaz" && !yaziyor) secimYaz(); };
            cmbRol.SelectedIndexChanged += (o, e) => degistir(t => t.Sure = Math.Max(0, cmbRol.SelectedIndex));
            haListeGeldi = () => { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)(() => { var t = secili(); if (t != null && t.Tur == "ha" && !cmbHa.DroppedDown) secimYaz(); })); };
            cmbHa.SelectedIndexChanged += (o, e) =>
            {
                int i = cmbHa.SelectedIndex; if (i < 0 || i >= haVarliklar.Count) return;
                var v = haVarliklar[i];
                degistir(t =>
                {
                    // Tuştaki ad, elle yazılmadıysa cihazın adı olur
                    var eski = haVarliklar.FirstOrDefault(x => x.Id == HomeAssistant.Ilk(t.Giris));
                    if (t.Yazi == "" || eski != null && t.Yazi == Kisalt(eski.Ad)) t.Yazi = Kisalt(v.Ad);
                    t.Giris = HomeAssistant.ParcaYaz(t.Giris, 0, v.Id);
                });
            };
            cmbHaAc.SelectedIndexChanged += (o, e) => { int i = cmbHaAc.SelectedIndex; if (i >= 0 && i < acIdler.Count) degistir(t => { if (t.Tur == "ha") t.Giris = HomeAssistant.ParcaYaz(t.Giris, 1, acIdler[i]); }); };
            cmbHaKapat.SelectedIndexChanged += (o, e) => { int i = cmbHaKapat.SelectedIndex; if (i >= 0 && i < kapatIdler.Count) degistir(t => { if (t.Tur == "ha") t.Giris = HomeAssistant.ParcaYaz(t.Giris, 2, kapatIdler[i]); }); };
            nudHaAdim.ValueChanged += (o, e) => degistir(t => { if (t.Tur == "ha") t.Sure = (int)nudHaAdim.Value; });
            // Sıcaklıklar: sürücü ve okuyucu bir kez kurulur (Windows izin sorar)
            Action sensorTazele = () => { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)(() => { VmixMotor.Surum++; var t = secili(); if (t != null && t.Tur == "sensor" && !cmbSensor.DroppedDown) secimYaz(); })); };
            if (!Demo) SensorServis.Geldi = sensorTazele;
            Action surucuKur = () =>
            {
                if (SensorServis.Kuruluyor) return;
                SensorServis.KurIste(sonuc =>
                {
                    sensorTazele();
                    if (sonuc != "" && sonuc != "iptal" && IsHandleCreated && !IsDisposed) BeginInvoke((Action)(() => MessageBox.Show(this, Dil.T("Kurulamadı: ", "Could not install: ", "Installation fehlgeschlagen: ") + sonuc, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning)));
                });
                secimYaz();
            };
            bool surucuSoruldu = false;
            Action surucuSor = () =>
            {
                if (surucuSoruldu || !SensorServis.Olur || SensorServis.Kurulu || SensorServis.Kuruluyor) return; surucuSoruldu = true;
                if (MessageBox.Show(this, Dil.T("Sıcaklık değerleri için PawnIO sürücüsü ve küçük bir okuyucu kurulacak. Windows bir kez izin isteyecek. Kurulsun mu?",
                    "Temperature values need the PawnIO driver and a small reader. Windows will ask for permission once. Install now?",
                    "Für Temperaturwerte werden der PawnIO-Treiber und ein kleines Leseprogramm installiert. Windows fragt einmal nach Erlaubnis. Jetzt installieren?"), Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) surucuKur();
            };
            cmbSensor.SelectedIndexChanged += (o, e) => { int i = cmbSensor.SelectedIndex; if (i >= 0 && i < sensorIdler.Count) { degistir(t => { if (t.Tur == "sensor") t.Giris = Sensorler.Renkli(sensorIdler[i], btnSensorRenk.BackColor); }); if (!yaziyor && Sensorler.Servisten(sensorIdler[i])) surucuSor(); } };
            btnSensorRenk.Click += (o, e) => { var c = RenkSor(btnSensorRenk.BackColor); if (c != null) degistir(t => { var i = Sensorler.Idler(t); if (t.Tur == "sensor" && i.Length > 0) t.Giris = Sensorler.Renkli(i[0], c.Value); }); };
            btnSurucu.Click += (o, e) => surucuKur();
            cmbYuk.SelectedIndexChanged += (o, e) => { if (cmbYuk.SelectedIndex >= 0) degistir(t => { if (t.Tur == "sensor") t.Sure = cmbYuk.SelectedIndex + 1; }); };
            btnSensor.Click += (o, e) =>
            {
                var t0 = secili(); if (t0 == null || t0.Tur != "sensor") return;
                var sec = SensorSec(Sensorler.Ham(t0)); if (sec == null) return; degistir(t => t.Giris = string.Join(";", sec)); if (sec.Any(Sensorler.Servisten)) surucuSor();
            };
            btnHa.Click += (o, e) => { if (!HaBaglantisi()) return; HomeAssistant.Liste = null; HomeAssistant.ListeHatasi = ""; HomeAssistant.ListeIste(haListeGeldi, true); secimYaz(); };
            cmbDeger.SelectedIndexChanged += (o, e) =>
            {
                int i = cmbDeger.SelectedIndex; if (i < 0 || i >= degerler.Count || degerler[i] == null) return;
                var d = degerler[i];
                degistir(t => { if (t.Gecis == "ca_kayit") { t.Giris = ""; t.Ad = d[0]; } else { t.Giris = d[0]; t.Ad = d[0] == "" ? "" : d[1]; } });
            };
            txtYazi.TextChanged += (o, e) => degistir(t => t.Yazi = Sistem.YazilanAd(t, txtYazi.Text));
            cmbGiris.DropDown += (o, e) => { var t = secili(); if (t != null && t.GirisIster) girisYaz(cmbGiris, t.Giris, t.Ad, false); };
            cmbGiris.SelectedIndexChanged += (o, e) => { var s = cmbGiris.SelectedItem as TusSecim; if (s != null) degistir(t => { t.Giris = s.Key; t.Ad = s.Ad; }); };
            cmbNo.SelectedIndexChanged += (o, e) => degistir(t =>
            {
                if (t.Tur == "panel" && t.Gecis == "isimlik") t.Giris = cmbNo.SelectedIndex > 0 ? cmbNo.SelectedIndex.ToString() : "";
                else if (t.Tur == "panel" && t.Gecis == "hazir") t.Giris = cmbNo.SelectedIndex >= 0 ? (string)cmbNo.SelectedItem : "";
                else if (t.Tur == "komut" && t.Gecis == "stream") t.Giris = cmbNo.SelectedIndex > 0 ? cmbNo.SelectedIndex.ToString() : "";
                else t.No = cmbNo.SelectedIndex + 1;
            });
            cmbGecis.SelectedIndexChanged += (o, e) => degistir(t =>
            {
                int i = cmbGecis.SelectedIndex; if (i < 0 || i >= secenekler.Count) return;
                string yeni = secenekler[i][0], islev = secenekler[i][1];
                if (t.Tur != yeni) turYaz(t, yeni);
                if (yeni == "key") return;
                if (yeni == "ha" && t.Gecis != islev) { t.Giris = ""; t.Ad = ""; t.Yazi = ""; t.Sure = 0; }
                t.Gecis = islev;
                if (yeni == "sensor" && islev == "liste" && t.Sure == 0) { t.No = 3; t.Sure = 4; }
                if (yeni == "komut" || yeni == "panel" || yeni == "altyazi" || yeni == "cihaz" || yeni == "sayfa" || yeni == "sistem" || yeni == "efekt" && t.Giris != "" && !File.Exists(t.Giris)) { t.Giris = ""; t.Ad = ""; }
            });
            nudSure2.ValueChanged += (o, e) => degistir(t => t.Sure = (int)nudSure2.Value);
            cmbResim.SelectedIndexChanged += (o, e) => degistir(t => t.Resim = sureler[cmbResim.SelectedIndex]);
            btnEfekt.Click += (o, e) =>
            {
                using (var d = new OpenFileDialog { Filter = Dil.T("Ses", "Sound", "Ton") + "|*.mp3;*.wav;*.wma;*.m4a;*.aac" })
                    if (d.ShowDialog(this) == DialogResult.OK) degistir(t => t.Giris = d.FileName);
            };
            cmbCikis.SelectionChangeCommitted += (o, e) => { A.Tus.EfektCikis = cmbCikis.SelectedIndex > 0 ? (string)cmbCikis.SelectedItem : ""; TusDegisti(); };
            nudEfektSes.ValueChanged += (o, e) => { if (!yaziyor) { A.Tus.EfektSes = (int)nudEfektSes.Value; TusDegisti(); } };
            cmbDugme.SelectedIndexChanged += (o, e) => degistir(t => { if (cmbDugme.SelectedIndex >= 0) { t.No = dugmeNolari[cmbDugme.SelectedIndex]; t.Yazi = ""; } });
            btnVmDosya.Click += (o, e) =>
            {
                using (var d = new OpenFileDialog { Filter = "Macro Buttons (*.xml)|*.xml" })
                    if (d.ShowDialog(this) == DialogResult.OK) { A.Tus.VmDosya = d.FileName; TusDegisti(); secimYaz(); }
            };
            cmbDavranis.SelectedIndexChanged += (o, e) => degistir(t => t.Sure = cmbDavranis.SelectedIndex);
            btnLogo.Click += (o, e) =>
            {
                var t = secili(); if (t == null) return;
                using (var d = new LogoSec(t.Ad, A.Tus.Sayfa == 0) { Kullananlar = id => TusAyar.Gorevler(A.Tus.Sayfalar.SelectMany(x => x.Values)).Where(x => string.Equals(x.Ad, id, StringComparison.OrdinalIgnoreCase)).ToList() })
                {
                    if (d.ShowDialog(this) == DialogResult.OK) degistir(x => x.Ad = d.Secilen);
                    if (d.Degisti) { TuslarYenilendi(); TusDegisti(); }
                }
            };
            Action<int> boyla = adim => { degistir(t => t.Boy = Math.Max(VmixTus.EnKucukBoy, Math.Min(VmixTus.EnBuyukBoy, t.Boy + adim))); secimYaz(); };
            btnKucult.Click += (o, e) => boyla(-10);
            btnBuyut.Click += (o, e) => boyla(10);
            // PTZ alanları yazarken yeniden doldurulmaz (imleç kaymasın)
            Action ptzKaydet = () =>
            {
                var t = secili(); if (yaziyor || t == null || t.Tur != "ptz") return;
                t.Giris = Ptz.Yaz(cmbIp.Text, (int)nudPort.Value, Math.Max(0, cmbBag.SelectedIndex)); t.No = (int)nudPoz.Value;
                izgara.Invalidate(); TusDegisti();
            };
            cmbIp.TextChanged += (o, e) => ptzKaydet();
            nudPoz.ValueChanged += (o, e) => ptzKaydet();
            nudPort.ValueChanged += (o, e) => ptzKaydet();
            cmbBag.SelectedIndexChanged += (o, e) => { if (yaziyor) return; yaziyor = true; nudPort.Value = Ptz.Portlar[cmbBag.SelectedIndex]; yaziyor = false; ptzKaydet(); };
            nudSesAdim.ValueChanged += (o, e) => { if (!yaziyor) { A.Tus.SesAdim = (int)nudSesAdim.Value; TusDegisti(); } };
            nudGainAdim.ValueChanged += (o, e) => { if (!yaziyor) { A.Tus.GainAdim = (int)nudGainAdim.Value; TusDegisti(); } };

            string girisler = null;
            tusSayfaYaz = hepsi =>
            {
                var s = VmixMotor.Son;
                if (hepsi)
                {
                    yaziyor = true;
                    nudSesAdim.Value = A.Tus.SesAdim; nudGainAdim.Value = A.Tus.GainAdim;
                    for (int i = 0; i < chkSes.Length; i++) chkSes[i].Checked = A.Tus.Ses.Contains(TusAyar.Kanallar[i]);
                    yaziyor = false;
                    izgara.Secili = "0,0"; girisler = null; sayfaListesiYaz();
                    KisayolKur();
                }
                var sy = izgara.Secili.Split(','); if (int.Parse(sy[0]) >= A.Tus.Satir || int.Parse(sy[1]) >= A.Tus.Sutun) { izgara.Secili = "0,0"; secimYaz(); }
                // Girişler değiştiyse listeleri tazele; açık listeye dokunma
                string imza = s.D == null ? "" : string.Join("\n", s.D.Where(g => g.Key.StartsWith("giris:")).Select(g => g.Key + g.Value.No + g.Value.Ad));
                if (imza != girisler && !cmbGiris.DroppedDown) { girisler = imza; secimYaz(); }
                girisSesYaz(); sesBolumu();
                lblVmix.Text = s.Uyari == "" ? "● " + Dil.T("vMix'e bağlı", "Connected to vMix", "Mit vMix verbunden") : A.Tus.Sayfa == 0 ? VmixMotor.UyariMetni(s.Uyari) : "";   // uyarı yalnız vMix sayfasında (1)
                lblVmix.ForeColor = s.Uyari == "" ? Tema.Yesil : s.Uyari == "bekle" ? Tema.Ikincil : Turuncu;
                izgara.Invalidate();
            };
            ayarKutulariniYaz += () => tusSayfaYaz(true);

            int surum = -1, sesSurum = -1;
            tusSaat = new System.Windows.Forms.Timer { Interval = 100 };
            tusSaat.Tick += (o, e) =>
            {
                bool sayfa = p.Visible && WindowState != FormWindowState.Minimized, pencere = tusPencere != null && tusPencere.Visible;
                if (pencere) tusPencere.FareBak();
                bool cubuk = pencere && tusPencere.Visible && tusPencere.WindowState != FormWindowState.Minimized && A.Tus.Sayfa > 0;
                SesCihazi.Canli.Izle(cubuk ? A.Tus.Cihazlar.Select(c => c.Anahtar).ToArray() : new string[0]);
                if (cubuk && sesSurum != SesCihazi.Canli.Surum) { sesSurum = SesCihazi.Canli.Surum; tusPencere.SesTazele(); }
                VmixMotor.AtikTemizle();
                VmixMotor.Kok = VmixApi.Kok(A.VmixAdres);
                VmixMotor.Calistir(sayfa || pencere);
                // Sensör tuşu olan sayfa saniyede bir yeniden çizilir
                if ((sayfa || pencere) && DateTime.UtcNow.Second != sensorSn && A.Tus.T.Values.Any(x => x.Tur == "sensor")) { sensorSn = DateTime.UtcNow.Second; VmixMotor.Surum++; }
                HomeAssistant.Izle((sayfa || pencere) ? TusAyar.Gorevler(A.Tus.T.Values).Where(x => x.Tur == "ha" && x.Giris != "" && x.Gecis != "lamba").SelectMany(x => x.Gecis == "betik" ? new[] { HomeAssistant.Ilk(x.Giris) } : HomeAssistant.Parcalar(x.Giris)).Where(x => x != "").Distinct().ToArray() : new string[0]);
                SayfaProgram.Izle(pencere && A.Tus.Sayfa > 0 ? A.Tus.AcikBilgi.Program : "");
                if (!sayfa && !pencere) return;
                int yeni = VmixMotor.Surum;
                bool hataVar = (DateTime.UtcNow - sonHata).TotalSeconds < 2;   // "Gönderilemedi" yazısı süresi dolunca silinsin
                if (yeni == surum && !hataVar) return;
                if (yeni != surum) sonHata = DateTime.UtcNow;
                surum = yeni;
                TusEslestir();
                if (sayfa) tusSayfaYaz(false);
                if (pencere) tusPencere.Yenile();
            };
            if (!Demo) tusSaat.Start();
            FormClosed += (o, e) =>
            {
                tusSaat.Stop(); VmixMotor.Calistir(false); SesCihazi.Canli.Izle(new string[0]);
                Program.TusAcik = Program.Yeniden && tusPencere != null && tusPencere.Visible; KisayolBirak();
                if (tusPencere != null) tusPencere.Close();
                foreach (var k in kameralar.Values.ToList()) k.Close();
                TepsiKaldir();
            };
            Shown += (o, e) => { if (Program.TusAcik) { Program.TusAcik = false; TusPencereAc(); } };   // dil / tema değişince pencere açık kalsın
        }
        DateTime sonHata;

        void TusDegisti() { VmixMotor.Surum++; Kaydet(); GuncelleBoya(); if (KisayolImzasi() != kisayolImza) { kisayolImza = KisayolImzasi(); KisayolKur(); } }

        // Tuşların tamamı değişti (hazır ayar yüklendi ya da yedekten alındı): sekmeyi ve pencereyi yeniden yaz
        void TuslarYenilendi()
        {
            VmixMotor.Surum++;
            if (tusSayfaYaz != null) tusSayfaYaz(true);
            if (tusPencere != null) tusPencere.Yenile();
        }

        void TusBirak(string yol, string yer)
        {
            var baslik = "Technoscope Deck";
            if (A.Tus.EvSayfasi) { MessageBox.Show(this.Visible ? this : null, Dil.T("Home Assistant sayfasına yalnız Home Assistant tuşu konur.", "Only Home Assistant buttons go on the Home Assistant page.", "Auf die Home-Assistant-Seite kommen nur Home-Assistant-Tasten."), baslik); return; }
            if (yer == "") yer = Birakma.IlkBos(A.Tus);
            if (yer == "") { MessageBox.Show(Dil.T("Bu sayfada boş tuş yok.", "There is no empty button on this page.", "Auf dieser Seite ist keine Taste frei."), baslik); return; }
            var eski = A.Tus.Al(yer);
            if (eski != null && eski.Tur != "" && MessageBox.Show(Dil.T("Bu tuşun üstüne yazılsın mı?", "Replace this button?", "Diese Taste ersetzen?"), baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, MessageBoxOptions.DefaultDesktopOnly) != DialogResult.Yes) return;
            try { A.Tus.T[yer] = Birakma.Tus(yol); }
            catch (Exception ex) { MessageBox.Show(Dil.T("Eklenemedi: ", "Could not add: ", "Nicht hinzugefügt: ") + ex.Message, baslik); return; }
            TuslarYenilendi(); TusDegisti();
        }

        // Bu pencereler ana pencerenin yazı boyuyla açılır: düğmeler ve pencere de aynı oranda büyür (küçülür), ekrana sığmazsa sığana kadar
        DialogResult OlcekliGoster(Form f)
        {
            float o; using (var g = CreateGraphics()) o = olcek * g.DpiX / 96f;
            var alan = Screen.FromControl(this).WorkingArea; var pay = f.Size - f.ClientSize;
            float h = Math.Min(o, Math.Min((alan.Width - pay.Width) / (float)f.ClientSize.Width, (alan.Height - pay.Height) / (float)f.ClientSize.Height));
            f.AutoScaleMode = AutoScaleMode.None;
            if (h < o) f.Font = new Font(Font.FontFamily, Font.Size * h / o, Font.Style);
            foreach (Control c in f.Controls) c.Bounds = new Rectangle((int)Math.Round(c.Left * h), (int)Math.Round(c.Top * h), (int)Math.Round(c.Width * h), (int)Math.Round(c.Height * h));
            f.ClientSize = new Size((int)Math.Round(f.ClientSize.Width * h), (int)Math.Round(f.ClientSize.Height * h));
            return f.ShowDialog(this);
        }

        // Listede yazacak değerler ve sıraları
        // Listede bir satıra verilen ad; boş bırakılırsa kendi adı yazar; null: vazgeçildi
        string AdSor(string simdiki)
        {
            using (var f = new Form { Text = Dil.T("Satırın adı", "Name of the row", "Name der Zeile"), Font = Font, ClientSize = new Size(360, 110), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var kutu = new TextBox { Location = new Point(12, 14), Size = new Size(336, 24), MaxLength = 30, Text = simdiki };
                var bilgi = new Label { Location = new Point(12, 44), Size = new Size(336, 20), Tag = "sabit", ForeColor = Tema.Ikincil, Text = Dil.T("Boş bırakırsanız ad yazılmaz.", "Leave empty to show no name.", "Leer lassen: kein Name.") };
                var tamam = new Button { Text = Dil.T("Tamam", "OK", "OK"), DialogResult = DialogResult.OK, Location = new Point(162, 70), Size = new Size(90, 30) };
                var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), DialogResult = DialogResult.Cancel, Location = new Point(258, 70), Size = new Size(90, 30) };
                f.Controls.AddRange(new Control[] { kutu, bilgi, tamam, vazgec }); f.AcceptButton = tamam; f.CancelButton = vazgec; f.Load += (o, e) => Tema.Uygula(f);
                return OlcekliGoster(f) == DialogResult.OK ? kutu.Text.Trim() : null;
            }
        }

        Color? RenkSor(Color simdiki)
        {
            using (var d = new ColorDialog { FullOpen = true, Color = simdiki }) return d.ShowDialog(this) == DialogResult.OK ? d.Color : (Color?)null;
        }

        List<string> SensorSec(string[] ham)
        {
            var secili = ham.Select(Sensorler.Sade).ToArray();
            var hepsi = Sensorler.Secenekler(secili);
            var sira = secili.Concat(hepsi.Select(x => x.Id).Where(x => !secili.Contains(x))).ToList();
            using (var f = new Form { Text = Dil.T("Listedeki değerler", "Values in the list", "Werte in der Liste"), Font = Font, ClientSize = new Size(690, 510), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var lb = new SiraListesi { Location = new Point(12, 12), Size = new Size(666, 444), IntegralHeight = false };
                Func<string, string, string> satirYazi = (id, ozel) => { var v = hepsi.FirstOrDefault(x => x.Id == id); if (ozel == Sistem.AdYok) ozel = ""; return v == null ? (ozel != "" ? ozel : id) : (ozel != "" ? ozel + "  (" + v.Uzun + ")" : v.Uzun) + "  ·  " + v.Tam; };
                foreach (var h in ham) lb.Adlar[Sensorler.Sade(h)] = Sensorler.Etiket(h);
                foreach (var id in sira) lb.Ekle(id, satirYazi(id, lb.Adlar.ContainsKey(id) ? lb.Adlar[id] : ""), secili.Contains(id));
                foreach (var h in ham) lb.Renkler[Sensorler.Sade(h)] = Sensorler.Renk(h);
                var yukari = new Button { Text = "▲", Location = new Point(12, 466), Size = new Size(40, 30) };
                var asagi = new Button { Text = "▼", Location = new Point(58, 466), Size = new Size(40, 30) };
                yukari.Click += (o, e) => lb.Tasi(lb.SelectedIndex, lb.SelectedIndex - 1); asagi.Click += (o, e) => lb.Tasi(lb.SelectedIndex, lb.SelectedIndex + 1);
                var renk = new Button { Text = Dil.T("Renk", "Color", "Farbe"), Location = new Point(104, 466), Size = new Size(76, 30) };
                renk.Click += (o, e) => { var h = lb.Hedefler(); if (h.Count == 0) return; var c = RenkSor(lb.RenkAl(h[0])); if (c != null) { foreach (var i in h) lb.Renkler[lb.Sira[i]] = c.Value; lb.Invalidate(); } };
                var adDugme = new Button { Text = Dil.T("Ad", "Name", "Name"), Location = new Point(186, 466), Size = new Size(76, 30) };
                adDugme.Click += (o, e) =>
                {
                    int i = lb.SelectedIndex; if (i < 0) return; var id = lb.Sira[i];
                    var v = hepsi.FirstOrDefault(x => x.Id == id); var asil = v == null ? "" : v.Kutuda;
                    var eskiAd = lb.Adlar.ContainsKey(id) ? lb.Adlar[id] : "";
                    var yeniAd = AdSor(eskiAd == Sistem.AdYok ? "" : eskiAd != "" ? eskiAd : asil); if (yeniAd == null) return;
                    yeniAd = yeniAd == "" ? Sistem.AdYok : yeniAd == asil ? "" : yeniAd;
                    lb.Adlar[id] = yeniAd; lb.YaziDegistir(i, satirYazi(id, yeniAd));
                };
                var ip2 = new Label { Text = Dil.T("Sürükle · Ctrl / Shift ile seç", "Drag · Ctrl / Shift to select", "Ziehen · Strg / Umschalt"), Location = new Point(268, 473), Size = new Size(214, 20), Tag = "sabit", ForeColor = Tema.Ikincil };
                f.Controls.Add(ip2);
                var tamam = new Button { Text = Dil.T("Tamam", "OK", "OK"), DialogResult = DialogResult.OK, Location = new Point(492, 466), Size = new Size(90, 30) };
                var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), DialogResult = DialogResult.Cancel, Location = new Point(588, 466), Size = new Size(90, 30) };
                f.Controls.AddRange(new Control[] { lb, yukari, asagi, renk, adDugme, tamam, vazgec }); f.AcceptButton = tamam; f.CancelButton = vazgec; f.Load += (o, e) => Tema.Uygula(f);
                return OlcekliGoster(f) != DialogResult.OK ? null : lb.Secilenler().Select(id => Sensorler.Renkli(id, lb.RenkAl(lb.Sira.IndexOf(id)), lb.Adlar.ContainsKey(id) ? lb.Adlar[id] : "")).ToList();
            }
        }

        static string Kisalt(string ad) { return ad.Length > 30 ? ad.Substring(0, 30) : ad; }   // ad kutusu 30 harf alır

        // Home Assistant adresi ve erişim anahtarı; "Dene" bağlanıp cihazları sayar
        bool HaBaglantisi()
        {
            using (var f = new Form { Text = "Home Assistant", Font = Font, ClientSize = new Size(440, 226), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var txtAdres = new TextBox { Location = new Point(130, 14), Size = new Size(296, 24), Text = HomeAssistant.Adres != "" ? HomeAssistant.Adres : "http://homeassistant.local:8123" };
                var txtAnahtar = new TextBox { Location = new Point(130, 46), Size = new Size(296, 24), Text = HomeAssistant.Anahtar, UseSystemPasswordChar = true };
                var bilgi = new Label { Location = new Point(14, 80), Size = new Size(412, 62), Text = Dil.T("Erişim anahtarı: Home Assistant'ta sol altta adınıza tıklayın → Güvenlik → Uzun ömürlü erişim anahtarları → Anahtar oluştur. Buraya yapıştırın.",
                    "Access token: in Home Assistant click your name at the bottom left → Security → Long-lived access tokens → Create token. Paste it here.",
                    "Zugriffstoken: in Home Assistant unten links auf den Namen klicken → Sicherheit → Langlebige Zugriffstoken → Token erstellen. Hier einfügen.") };
                var durum = new Label { Location = new Point(14, 148), Size = new Size(412, 34), Tag = "sabit", ForeColor = Tema.Ikincil };
                var dene = new Button { Text = Dil.T("Dene", "Test", "Testen"), Location = new Point(14, 186), Size = new Size(90, 30) };
                var tamam = new Button { Text = Dil.T("Tamam", "OK", "OK"), DialogResult = DialogResult.OK, Location = new Point(240, 186), Size = new Size(90, 30) };
                var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), DialogResult = DialogResult.Cancel, Location = new Point(336, 186), Size = new Size(90, 30) };
                dene.Click += (o, e) =>
                {
                    durum.Text = Dil.T("Bağlanılıyor…", "Connecting…", "Verbinde…"); durum.Refresh();
                    try { durum.Text = Dil.T("Bağlandı: ", "Connected: ", "Verbunden: ") + HomeAssistant.Listele(txtAdres.Text, txtAnahtar.Text.Trim()).Count + Dil.T(" cihaz", " devices", " Geräte"); }
                    catch (Exception ex) { durum.Text = Dil.T("Bağlanılamadı: ", "Could not connect: ", "Keine Verbindung: ") + ex.Message; }
                };
                f.Controls.AddRange(new Control[] { new Label { Text = Dil.T("Adres", "Address", "Adresse"), Location = new Point(14, 18), AutoSize = true }, txtAdres, new Label { Text = Dil.T("Erişim anahtarı", "Access token", "Zugriffstoken"), Location = new Point(14, 50), AutoSize = true }, txtAnahtar, bilgi, durum, dene, tamam, vazgec });
                f.AcceptButton = tamam; f.CancelButton = vazgec; f.Load += (o, e) => Tema.Uygula(f);
                if (OlcekliGoster(f) != DialogResult.OK) return false;
                HomeAssistant.Adres = HomeAssistant.Kok(txtAdres.Text); HomeAssistant.Anahtar = txtAnahtar.Text.Trim(); Kaydet(); VmixMotor.Surum++;
                return true;
            }
        }

        // Kamera tuşu tuş penceresinin sağında gösterir; oradaki görüntüye tıklayınca büyük pencere açılır
        public void KameraGoster(string id, string ad) { if (tusPencere != null) tusPencere.KameraAcKapat(id, ad); }
        readonly Dictionary<string, KameraForm> kameralar = new Dictionary<string, KameraForm>();
        void KameraBuyut(string id, string ad)
        {
            KameraForm f;
            if (kameralar.TryGetValue(id, out f)) { f.WindowState = FormWindowState.Normal; f.Activate(); return; }
            f = new KameraForm(id, ad) { Icon = Icon };
            f.FormClosed += (o, e) => kameralar.Remove(id);
            kameralar[id] = f; f.Show();
        }

        // Sesi gösterilecek girişleri işaretleyerek seçtirir; vMix'te şu an olmayan seçili giriş de listede kalır
        bool GirisSesSec()
        {
            var s = VmixMotor.Son;
            var liste = new List<TusAyar.GirisSesi>(); var yazilar = new List<string>(); var secili = new HashSet<int>();
            var kalan = A.Tus.Girisler.ToList();
            if (s.D != null)
                foreach (var kv in s.D.Where(g => g.Key.StartsWith("giris:") && g.Value.Yuzde >= 0))
                {
                    var eski = kalan.FirstOrDefault(g => "giris:" + g.Key == kv.Key);
                    if (eski != null) { kalan.Remove(eski); secili.Add(liste.Count); }
                    liste.Add(new TusAyar.GirisSesi { Key = kv.Key.Substring(6), Ad = kv.Value.Ad });
                    yazilar.Add(kv.Value.No + "  ·  " + VmixMotor.Sade(kv.Value.Ad, kv.Value.CagriNo));
                }
            foreach (var g in kalan)
            {
                secili.Add(liste.Count); liste.Add(g);
                yazilar.Add(VmixMotor.Sade(g.Ad, null) + (s.D == null ? "" : Dil.T("  (vMix'te yok)", "  (not in vMix)", "  (nicht in vMix)")));
            }
            if (liste.Count == 0) { MessageBox.Show(this, Dil.T("Giriş listesi için vMix açık ve bağlı olmalı.", "vMix must be open and connected to list the inputs.", "Für die Eingangsliste muss vMix laufen und verbunden sein."), Baslik); return false; }
            using (var f = new Form { Text = Dil.T("Giriş sesleri", "Input audio", "Eingangston"), ClientSize = new Size(360, 340), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var lb = new CheckedListBox { Location = new Point(12, 12), Size = new Size(336, 272), CheckOnClick = true, IntegralHeight = false };
                for (int i = 0; i < liste.Count; i++) lb.Items.Add(yazilar[i], secili.Contains(i));
                var tamam = new Button { Text = Dil.T("Tamam", "OK", "OK"), DialogResult = DialogResult.OK, Location = new Point(162, 296), Size = new Size(90, 30) };
                var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), DialogResult = DialogResult.Cancel, Location = new Point(258, 296), Size = new Size(90, 30) };
                f.Controls.AddRange(new Control[] { lb, tamam, vazgec });
                f.AcceptButton = tamam; f.CancelButton = vazgec;
                if (f.ShowDialog(this) != DialogResult.OK) return false;
                A.Tus.Girisler = lb.CheckedIndices.Cast<int>().Select(i => liste[i]).ToList();
                return true;
            }
        }

        // Bilgisayarın ses giriş ve çıkışlarını işaretleyerek seçtirir; şu an bağlı olmayan seçili cihaz da listede kalır
        bool CihazSesSec()
        {
            var eski = A.Tus.Cihazlar; var liste = new List<TusAyar.CihazSesi>(); var anahtarlar = eski.Select(c => c.Anahtar).ToList();
            foreach (bool giris in new[] { true, false })
                liste.AddRange(SesCihazi.Liste(giris).Where(c => c.Bagli).Select(c => new TusAyar.CihazSesi { Giris = giris, Id = c.Id, Ad = c.Ad }));
            var bagli = new HashSet<string>(liste.Select(c => c.Anahtar)); liste.AddRange(eski.Where(c => !bagli.Contains(c.Anahtar)));
            if (liste.Count == 0) { MessageBox.Show(this, Dil.T("Bu bilgisayarda bağlı ses cihazı bulunamadı.", "No connected audio device was found on this computer.", "Kein verbundenes Audiogerät gefunden."), Baslik); return false; }
            using (var f = new Form { Text = Dil.T("Ses giriş / çıkışları", "Audio inputs / outputs", "Audio-Ein- / Ausgänge"), ClientSize = new Size(440, 340), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var lb = new CheckedListBox { Location = new Point(12, 12), Size = new Size(416, 272), CheckOnClick = true, IntegralHeight = false };
                foreach (var c in liste) lb.Items.Add((c.Giris ? Dil.T("Giriş", "Input", "Eingang") : Dil.T("Çıkış", "Output", "Ausgang")) + "  ·  " + c.Ad + (bagli.Contains(c.Anahtar) ? "" : Dil.T("  (bağlı değil)", "  (not connected)", "  (nicht verbunden)")), anahtarlar.Contains(c.Anahtar));
                var tamam = new Button { Text = Dil.T("Tamam", "OK", "OK"), DialogResult = DialogResult.OK, Location = new Point(242, 296), Size = new Size(90, 30) };
                var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), DialogResult = DialogResult.Cancel, Location = new Point(338, 296), Size = new Size(90, 30) };
                f.Controls.AddRange(new Control[] { lb, tamam, vazgec }); f.AcceptButton = tamam; f.CancelButton = vazgec;
                if (f.ShowDialog(this) != DialogResult.OK) return false;
                A.Tus.Cihazlar = lb.CheckedIndices.Cast<int>().Select(i => liste[i]).ToList();
                return true;
            }
        }

        // Virtual Stream Deck / Stream Deck yedeğindeki vMix tuşlarını tuş penceresine alır
        void TusYedekAl()
        {
            using (var d = new OpenFileDialog
            {
                Title = Dil.T("Stream Deck yedeğini seçin", "Choose the Stream Deck backup", "Stream-Deck-Sicherung wählen"),
                Filter = "Stream Deck|*.streamDeckProfilesBackup;*.streamDeckProfile|" + Dil.T("Tüm dosyalar", "All files", "Alle Dateien") + "|*.*"
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                List<StreamDeckYedek.Sayfa> sayfalar;
                try { using (var f = File.OpenRead(d.FileName)) sayfalar = StreamDeckYedek.Oku(f); }
                catch (Exception ex) { MessageBox.Show(this, Dil.T("Dosya okunamadı: ", "Could not read the file: ", "Datei konnte nicht gelesen werden: ") + ex.Message, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (sayfalar.Count == 0)
                {
                    MessageBox.Show(this, Dil.T("Bu yedekte aktarılabilecek tuş yok.\n\nKamil vMix Panel eklentisinin tuşları, Stream Deck ses efekti (Play Audio) tuşları ve kulaklık tuşları aktarılır. Resmî vMix eklentisinin tuş ayarları yedeğin içinde bulunmaz.",
                        "This backup has no buttons that can be imported.\n\nButtons of the Kamil vMix Panel plugin, Stream Deck Play Audio buttons and headphone buttons can be imported. The settings of the official vMix plugin's buttons are not in the backup.",
                        "Diese Sicherung enthält keine importierbaren Tasten.\n\nÜbernommen werden die Tasten des Plugins „Kamil vMix Panel“, Stream-Deck-Audiotasten (Play Audio) und Kopfhörertasten. Die Einstellungen des offiziellen vMix-Plugins stehen nicht in der Sicherung."), Baslik);
                    return;
                }
                var s = sayfalar[0];
                if (sayfalar.Count > 1) { s = TusSayfaSec(sayfalar); if (s == null) return; }
                try { foreach (var parca in s.Butun ?? new List<StreamDeckYedek.Sayfa> { s }) using (var f = File.OpenRead(d.FileName)) StreamDeckYedek.Resimler(f, parca); } catch { }
                if (s.Butun != null && A.Tus.Sayfalar.Any(x => x.Values.Any(t => t.Tur != "")) && MessageBox.Show(this,
                    Dil.T("Buradaki bütün sayfalar silinip yerine yedekteki " + s.Butun.Count + " sayfa gelecek. Devam edilsin mi?",
                        "All pages here will be replaced by the " + s.Butun.Count + " pages of the backup. Continue?",
                        "Alle Seiten des Steuerpanels werden durch die " + s.Butun.Count + " Seiten der Sicherung ersetzt. Fortfahren?"), Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                if (s.EfektSes >= 0)
                {
                    A.Tus.EfektSes = s.EfektSes;
                    var cikis = StreamDeckYedek.CikisAdi(s.EfektCikisKimlik);
                    if (cikis != "" && Efekt.CikisAdlari().Contains(cikis)) A.Tus.EfektCikis = cikis;
                }
                if (s.Butun != null)
                {
                    A.Tus.SayfalariDegistir(s.Butun.Select(x => new Dictionary<string, VmixTus>(x.Tuslar)).ToList(), false);
                    A.Tus.Sutun = s.Sutun; A.Tus.Satir = s.Satir;
                    TuslarYenilendi(); TusDegisti();
                    lblAltDurum.Text = s.Butun.Count + Dil.T(" sayfa, ", " pages, ", " Seiten, ") + s.Tuslar.Count + Dil.T(" tuş alındı", " buttons imported", " Tasten übernommen") + (s.Atlanan > 0 ? Dil.T(" · aktarılamayan tuş: ", " · buttons not imported: ", " · nicht übernommen: ") + s.Atlanan : "");
                    return;
                }
                // Açık sayfada tuş varsa yedek yeni bir sayfaya gelir; hiçbir tuş silinmez
                if (A.Tus.T.Values.Any(t => t.Tur != ""))
                {
                    if (A.Tus.Sayfalar.Count >= TusAyar.EnCokSayfa) { MessageBox.Show(this, Dil.T("En fazla 20 sayfa olabilir; önce bir sayfa silin.", "20 pages at most; delete one first.", "Höchstens 20 Seiten; bitte zuerst eine löschen."), Baslik); return; }
                    A.Tus.SayfaSayisi(A.Tus.Sayfalar.Count + 1); A.Tus.Sayfa = A.Tus.Sayfalar.Count - 1;
                }
                A.Tus.T.Clear();
                bool tekSayfa = A.Tus.Sayfalar.Count == 1;
                A.Tus.Sutun = tekSayfa ? s.Sutun : Math.Max(A.Tus.Sutun, s.Sutun); A.Tus.Satir = tekSayfa ? s.Satir : Math.Max(A.Tus.Satir, s.Satir);
                foreach (var kv in s.Tuslar) A.Tus.T[kv.Key] = kv.Value;
                TuslarYenilendi();
                TusDegisti();
                lblAltDurum.Text = s.Tuslar.Count + Dil.T(" tuş alındı", " buttons imported", " Tasten übernommen") + (s.Atlanan > 0 ? Dil.T(" · aktarılamayan tuş: ", " · buttons not imported: ", " · nicht übernommen: ") + s.Atlanan : "");
            }
        }

        static string PaketSuzgec { get { return Dil.T("Deck yedeği", "Deck backup", "Deck-Sicherung") + " (*.tpanel)|*.tpanel"; } }

        void PaketAl()
        {
            using (var d = new SaveFileDialog { Filter = PaketSuzgec, FileName = "Deck " + DateTime.Now.ToString("yyyy-MM-dd") + ".tpanel" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var eksik = TusPaket.Yaz(A.Tus, d.FileName);
                    lblAltDurum.Text = Dil.T("Yedek alındı: ", "Backed up: ", "Gesichert: ") + Path.GetFileName(d.FileName);
                    if (eksik.Count > 0) MessageBox.Show(this, Dil.T("Yedek alındı. Şunlar dosyaya girmedi (program, klasör ya da bulunamayan dosya); diğer bilgisayarda da aynı yerde olmaları gerekir:\n\n",
                        "Backed up. These are not inside the file (program, folder or missing file); they must be at the same place on the other computer:\n\n",
                        "Gesichert. Diese sind nicht in der Datei (Programm, Ordner oder fehlende Datei); sie müssen auf dem anderen Rechner am selben Ort sein:\n\n") + string.Join("\n", eksik.Take(15).ToArray()) + (eksik.Count > 15 ? "\n…" : ""), Baslik);
                }
                catch (Exception ex) { MessageBox.Show(this, Dil.T("Yedek alınamadı: ", "Backup failed: ", "Sicherung fehlgeschlagen: ") + ex.Message, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        void PaketYukle()
        {
            using (var d = new OpenFileDialog { Filter = PaketSuzgec })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (A.Tus.Sayfalar.Any(x => x.Values.Any(t => t.Tur != "")) && MessageBox.Show(this, Dil.T("Buradaki bütün sayfalar yedektekilerle değiştirilecek. Devam edilsin mi?", "All pages here will be replaced by the backup. Continue?", "Alle Seiten des Steuerpanels werden durch die Sicherung ersetzt. Fortfahren?"), Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                try
                {
                    var klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope", "paket", Path.GetFileNameWithoutExtension(d.FileName));
                    var yeni = TusPaket.Oku(d.FileName, klasor);
                    yeni.Konum = A.Tus.Konum;   // pencerenin yeri bu bilgisayardaki gibi kalır
                    yeni.VmixSabitle(); A.Tus = yeni;
                    TuslarYenilendi(); TusDegisti();
                    if (ayarPanel != null) SekmeSec(true);
                    lblAltDurum.Text = Dil.T("Yedek yüklendi: ", "Restored: ", "Geladen: ") + Path.GetFileName(d.FileName);
                }
                catch (Exception ex) { MessageBox.Show(this, Dil.T("Yedek yüklenemedi: ", "Restore failed: ", "Laden fehlgeschlagen: ") + ex.Message, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        // Sayfanın adı ve bağlı olduğu program
        void SayfaAyarAc()
        {
            var b = A.Tus.AcikBilgi; int no = A.Tus.Sayfa; var yok = Dil.T("Yok", "None", "Keins"); var sec = Dil.T("Program seç…", "Choose application…", "Programm wählen…");
            using (var f = new Form { Text = Dil.T("Sayfa ", "Page ", "Seite ") + (no + 1), ClientSize = new Size(400, 168), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var txtAd = new TextBox { Location = new Point(110, 14), Size = new Size(276, 24), MaxLength = 24, Text = no == 0 || b.Ad != "" ? A.Tus.SayfaAdi(no) : "" };
                string ilkAd = txtAd.Text;
                var cmb = new ComboBox { Location = new Point(110, 50), Size = new Size(276, 26), DropDownStyle = ComboBoxStyle.DropDownList };
                var degerler = new List<string>();
                Action<string> doldur = p =>
                {
                    degerler.Clear(); degerler.Add(""); if (no > 0) { degerler.Add(SayfaProgram.Panel); degerler.Add(TusAyar.EvProgrami); }
                    if (!degerler.Contains(p)) degerler.Add(p);
                    cmb.Items.Clear(); foreach (var x in degerler) cmb.Items.Add(x == "" ? (no == 0 ? "vMix" : yok) : SayfaProgram.Ad(x));
                    cmb.Items.Add(sec); cmb.SelectedIndex = degerler.IndexOf(p);
                };
                string program = b.Program; doldur(program);
                cmb.SelectionChangeCommitted += (o, e) =>
                {
                    if (cmb.SelectedIndex < degerler.Count) { program = degerler[cmb.SelectedIndex]; return; }
                    var y = SayfaProgram.Sec(f); if (y != null) program = y;
                    doldur(program);
                };
                // Pencere ayarlarındaki renk satırı gibi: kod kutusu, renkli düğme, ↺ varsayılan ("" = sıraya göre)
                var vars = TusPencere.SayfaRenkleri[no % TusPencere.SayfaRenkleri.Length]; string varsHex = "#" + vars.R.ToString("X2") + vars.G.ToString("X2") + vars.B.ToString("X2");
                string renk = b.Renk, simdiki = Cikti.Hex(b.Renk, varsHex);
                var kod = new TextBox { Location = new Point(110, 86), Size = new Size(76, 26), MaxLength = 9, CharacterCasing = CharacterCasing.Upper };
                var btnRenk = new Button { Location = new Point(192, 85), Size = new Size(28, 26), Tag = "sabit", FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
                Action<string> yaz = h => { simdiki = h; btnRenk.BackColor = ColorTranslator.FromHtml(h); if (Cikti.Hex(kod.Text, "") != h) kod.Text = h; };
                yaz(simdiki);
                Action<string> secRenk = h => { if (h == simdiki) return; yaz(h); renk = h; };
                kod.TextChanged += (o, e) => { if (kod.Text.Trim().TrimStart('#').Length == 6) { var h = Cikti.Hex(kod.Text, ""); if (h != "") secRenk(h); } };
                kod.Leave += (o, e) => { var h = Cikti.Hex(kod.Text, ""); if (h != "") secRenk(h); kod.Text = simdiki; };
                btnRenk.Click += (o, e) => { using (var d = new ColorDialog { FullOpen = true, Color = btnRenk.BackColor }) if (d.ShowDialog(f) == DialogResult.OK) secRenk("#" + d.Color.R.ToString("X2") + d.Color.G.ToString("X2") + d.Color.B.ToString("X2")); };
                var sifir = new Button { Text = "↺", Location = new Point(226, 86), Size = new Size(30, 26), FlatStyle = FlatStyle.System };
                sifir.Click += (o, e) => { yaz(varsHex); kod.Text = varsHex; renk = ""; };
                f.Controls.Add(kod); f.Controls.Add(sifir);
                var tamam = new Button { Text = Dil.T("Tamam", "OK", "OK"), DialogResult = DialogResult.OK, Location = new Point(200, 128), Size = new Size(90, 30) };
                var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), DialogResult = DialogResult.Cancel, Location = new Point(296, 128), Size = new Size(90, 30) };
                f.Controls.Add(btnRenk); f.Controls.Add(new Label { Text = Dil.T("Sayfa rengi", "Page color", "Seitenfarbe"), Location = new Point(14, 90), AutoSize = true });
                f.Controls.AddRange(new Control[] { new Label { Text = Dil.T("Sayfa adı", "Page name", "Seitenname"), Location = new Point(14, 18), AutoSize = true }, txtAd, new Label { Text = Dil.T("Program", "Application", "Programm"), Location = new Point(14, 54), AutoSize = true }, cmb, tamam, vazgec });
                f.AcceptButton = tamam; f.CancelButton = vazgec; f.Load += (o, e) => Tema.Uygula(f);
                if (f.ShowDialog(this) != DialogResult.OK) return;
                if (txtAd.Text != ilkAd) { b.Ad = txtAd.Text.Trim(); b.AdDil = Dil.K; if (no == 0 && b.Ad == "vMix") b.Ad = ""; }
                if (program == TusAyar.EvProgrami) for (int i = 0; i < A.Tus.Sayfalar.Count; i++) if (i != no && A.Tus.Bilgi(i).Program == program) A.Tus.Bilgi(i).Program = "";   // tek Home Assistant sayfası olur
                b.Program = program; b.Renk = renk;
                A.Tus.EvSabitle();
                TuslarYenilendi(); TusDegisti();
            }
        }

        // Uyarıya tıklanınca: programı açar; bulunamazsa yerini bir kez sorar
        void SayfaProgramiAc()
        {
            var b = A.Tus.AcikBilgi;
            try
            {
                if (!SayfaProgram.Ac(b.Program))
                {
                    MessageBox.Show(tusPencere, SayfaProgram.Ad(b.Program) + Dil.T(" bulunamadı. Programın yerini gösterin.", " was not found. Please show where it is.", " wurde nicht gefunden. Bitte den Speicherort angeben."), Baslik);
                    var y = SayfaProgram.Sec(tusPencere); if (y == null) return;
                    b.Program = y; TusDegisti();
                    if (!SayfaProgram.Ac(y)) return;
                }
                SayfaProgram.AcildiSay(b.Program);
            }
            catch (Exception ex) { MessageBox.Show(tusPencere, Dil.T("Program açılamadı: ", "Could not open the application: ", "Programm konnte nicht geöffnet werden: ") + ex.Message, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        // Yedekte vMix tuşu olan birden çok sayfa varsa hangisinin alınacağını sorar
        StreamDeckYedek.Sayfa TusSayfaSec(List<StreamDeckYedek.Sayfa> l)
        {
            using (var f = new Form { Text = Dil.T("Hangi sayfa?", "Which page?", "Welche Seite?"), ClientSize = new Size(420, 250), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var lb = new ListBox { Location = new Point(12, 12), Size = new Size(396, 186), IntegralHeight = false };
                foreach (var s in l) lb.Items.Add(s.Butun != null ? s.Aygit + " · " + Dil.T("BÜTÜN SAYFALAR", "ALL PAGES", "ALLE SEITEN") + " (" + s.Butun.Count + ") · " + s.Tuslar.Count + Dil.T(" tuş · mevcutların yerine", " buttons · replaces yours", " Tasten · ersetzt Ihre") : s.Aygit + " · " + s.Sutun + "×" + s.Satir + " · " + s.Tuslar.Count + Dil.T(" tuş", " buttons", " Tasten") + " · " + s.Ornek);
                lb.SelectedIndex = 0;
                var tamam = new Button { Text = Dil.T("Al", "Import", "Übernehmen"), DialogResult = DialogResult.OK, Location = new Point(222, 208), Size = new Size(90, 30) };
                var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), DialogResult = DialogResult.Cancel, Location = new Point(318, 208), Size = new Size(90, 30) };
                lb.DoubleClick += (o, e) => f.DialogResult = DialogResult.OK;
                f.Controls.AddRange(new Control[] { lb, tamam, vazgec });
                f.AcceptButton = tamam; f.CancelButton = vazgec;
                return f.ShowDialog(this) == DialogResult.OK && lb.SelectedIndex >= 0 ? l[lb.SelectedIndex] : null;
            }
        }

        // Girişin key'i ya da adı değiştiyse tuşa yazar; hangi girişlerin küçük görüntüsü gerektiğini belirler
        void TusEslestir()
        {
            var s = VmixMotor.Son; if (s.D == null) return;
            bool birden, yazildi = false; var ist = new Dictionary<string, int>(); string oniz = TusIzgara.OnizlemeKanali(s);
            Func<string, string, string> yeniAd = (k, eski) => { string ad = s.D[k].Ad; return ad == "" || ad.StartsWith("Offline") ? eski : ad; };
            for (int r = 0; r < A.Tus.Satir; r++)
                for (int c = 0; c < A.Tus.Sutun; c++)
                {
                    var ilk = A.Tus.Al(TusAyar.Yer(r, c)); if (ilk == null) continue;
                    foreach (var t in TusAyar.Gorevler(new[] { ilk }))
                    {
                    if (t.Tur == "") continue;
                    string k = t.GirisIster ? VmixMotor.Bul(s, t.Giris, t.Ad, false, out birden) : oniz; if (k == null) continue;
                    if (t.GirisIster)
                    {
                        string ad = yeniAd(k, t.Ad);
                        if (k.Substring(6) != t.Giris || ad != t.Ad) { t.Giris = k.Substring(6); t.Ad = ad; yazildi = true; }
                    }
                    int v; if (t == ilk && t.Resim > 0 && s.D[k].Goruntu) ist[k] = ist.TryGetValue(k, out v) ? Math.Min(v, t.Resim) : t.Resim;   // görüntü yalnız ilk görevin
                    }
                }
            foreach (var g in A.Tus.Girisler)
            {
                string k = VmixMotor.Bul(s, g.Key, g.Ad, true, out birden);
                if (k != null) { string ad = yeniAd(k, g.Ad); if (k.Substring(6) != g.Key || ad != g.Ad) { g.Key = k.Substring(6); g.Ad = ad; yazildi = true; } }
            }
            VmixMotor.Istenen = ist;
            if (yazildi) Kaydet();
        }

        // Düğme ve kısayol: pencere görünüyorsa kapatır, değilse (kapalı ya da simge durumunda) açar
        void TusPencereAcKapat(bool imlecte)
        {
            if (tusPencere != null && tusPencere.Visible && tusPencere.WindowState != FormWindowState.Minimized) tusPencere.Hide(); else TusPencereAc(imlecte);
        }

        void TusPencereAc(bool imlecte = false)
        {
            if (tusPencere == null)
            {
                tusPencere = new TusPencere(() => A.Tus, Kaydet, TusAyarAc, AnaGoster);
                tusPencere.Icon = Icon;
                AyarSatirlari(tusPencere.ContextMenuStrip, false);
                tusPencere.SureDegisti = () => tusSayfaYaz(false);
                tusPencere.SayfaDegisti = TuslarYenilendi;
                tusPencere.ProgramAc = SayfaProgramiAc;
                tusPencere.KameraBuyut = KameraBuyut;
                tusPencere.Birakildi = TusBirak;
                tusPencere.BoyutDegisti = () => { if (ayarPanel != null) ayarPanel.BoyutYaz(); };
                tusPencere.UstteDegisti = () => { if (ayarPanel != null) ayarPanel.UstteYaz(); };
                tusPencere.FormClosed += (o, e) => tusPencere = null;
            }
            tusPencere.Ac(imlecte);
            TepsiSimgesi();
        }

        // Ana penceredeki iki sekme: tuşlar ve tuş penceresi ayarları
        TusPencereAyar ayarPanel; Panel tusPanel; Button sekmeTus, sekmeAyar;
        void TusAyarAc()
        {
            if (!Visible || WindowState == FormWindowState.Minimized) AnaGoster();
            Activate(); SekmeSec(true);
        }
        void SekmeSec(bool ayar)
        {
            if (ayarPanel != null) { Controls.Remove(ayarPanel); ayarPanel.Dispose(); ayarPanel = null; }
            sekmeTus.BackColor = ayar ? Tema.Dugme : Tema.Mavi; sekmeTus.ForeColor = ayar ? Tema.Metin : Color.White;
            sekmeAyar.BackColor = ayar ? Tema.Mavi : Tema.Dugme; sekmeAyar.ForeColor = ayar ? Color.White : Tema.Metin;
            if (ayar)
            {
                var f = new TusPencereAyar(A.Tus, () => { TusDegisti(); if (tusPencere != null) tusPencere.Yenile(); }, () => kisayolHata);
                // Ana pencere büyütülmüş / Windows ölçeği açıksa sekme de aynı oranda
                float o = bazIstemci.Width > 0 ? bazIstemci.Width / 980f * olcek : 1f;
                if (bazIstemci.Width > 0) { f.Font = new Font(bazFont.FontFamily, bazFont.Size * olcek, bazFont.Style); YaziOlcekle(f, olcek); }
                if (Math.Abs(o - 1f) > 0.005f) f.Scale(new SizeF(o, o));
                Tema.Boya(f); f.BackColor = tusPanel.BackColor;
                f.Location = tusPanel.Location;
                ayarPanel = f; Controls.Add(f); f.Yerlesti();
            }
            tusPanel.Visible = !ayar;
        }
        static void YaziOlcekle(Control c, float o)
        {
            foreach (Control x in c.Controls)
            {
                if (!x.Font.Equals(c.Font)) x.Font = new Font(x.Font.FontFamily, x.Font.Size * o, x.Font.Style);
                YaziOlcekle(x, o);
            }
        }

        // ---- Kısayol: her programdayken tuş penceresini açar / gizler ----
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, int mod, int tus);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        const int KisayolNo = 0x7601; string kisayolHata = "";
        const int SayfaKisayolNo = KisayolNo + 100;   // sayfa kısayolları: 100 + sayfa sırası
        void KisayolBirak() { try { if (IsHandleCreated) { for (int i = 0; i < A.Tus.Kisa.Length; i++) UnregisterHotKey(Handle, KisayolNo + i); for (int i = 0; i < TusAyar.EnCokSayfa; i++) UnregisterHotKey(Handle, SayfaKisayolNo + i); } } catch { } }
        void KisayolKur()
        {
            int mod, tus; kisayolHata = ""; if (Demo) return;
            KisayolBirak();
            Action<string, int> kur = (k, no) =>
            {
                if (TusPencereAyar.KisayolCoz(k, out mod, out tus))
                    try { if (!RegisterHotKey(Handle, no, mod | 0x4000, tus)) kisayolHata = k + ": " + Dil.T("Bu kısayolu başka bir program kullanıyor", "Another program uses this hotkey", "Ein anderes Programm nutzt dieses Kürzel"); } catch { }
            };
            for (int i = 0; i < A.Tus.Kisa.Length; i++) kur(A.Tus.Kisa[i], KisayolNo + i);
            for (int i = 0; i < A.Tus.Sayfalar.Count; i++) kur(A.Tus.Bilgi(i).Kisayol, SayfaKisayolNo + i);
        }
        string kisayolImza;
        string KisayolImzasi() { return string.Join("|", A.Tus.Kisa) + "#" + string.Join("|", Enumerable.Range(0, A.Tus.Sayfalar.Count).Select(i => A.Tus.Bilgi(i).Kisayol)); }
        // Sayfa kısayolu: tuş penceresi o sayfada açılır; açıksa o sayfaya geçer
        void SayfaKisayoluBasildi(int no)
        {
            if (no >= A.Tus.Sayfalar.Count) return;
            A.Tus.Sayfa = no; TuslarYenilendi(); TusDegisti();
            if (tusPencere == null || !tusPencere.Visible || tusPencere.WindowState == FormWindowState.Minimized) TusPencereAc(A.Tus.Imlecte); else tusPencere.Yenile();
        }
        // v14.0: sağ tık menülerinde (tuş penceresi ve saatin yanındaki simge) tikli ayar satırları, yanında kısayolu
        void AyarSatirlari(ContextMenuStrip menu, bool ustteEkle)
        {
            var satirlar = new[] {
                Tuple.Create(0, Dil.T("Çerçeve", "Frame", "Rahmen"), (Func<bool>)(() => A.Tus.Cerceve)),
                Tuple.Create(1, Dil.T("Pencere düğmeleri", "Window buttons", "Fensterknöpfe"), (Func<bool>)(() => A.Tus.Dugmeler)),
                Tuple.Create(2, Dil.T("Arka plan", "Background", "Hintergrund"), (Func<bool>)(() => A.Tus.ArkaPlan)),
                Tuple.Create(3, Dil.T("Sayfa adlarını kapat", "Turn off page names", "Seitennamen abschalten"), (Func<bool>)(() => A.Tus.AdlarGizli)),
                Tuple.Create(4, Dil.T("Hep üstte", "Always on top", "Immer im Vordergrund"), (Func<bool>)(() => A.Tus.Ustte)),
                Tuple.Create(7, Dil.T("Kısayolla farenin yanında aç", "Show at cursor (hotkey)", "Mit Kürzel am Mauszeiger öffnen"), (Func<bool>)(() => A.Tus.Imlecte)),
                Tuple.Create(8, Dil.T("Boş tuşları gizle", "Hide unused keys", "Leere Tasten ausblenden"), (Func<bool>)(() => A.Tus.BosGizle)),
                Tuple.Create(9, Dil.T("Fare çıkınca gizle", "Hide on leave", "Beim Verlassen ausblenden"), (Func<bool>)(() => A.Tus.AyrilincaGizle)),
                Tuple.Create(10, Dil.T("Tuşa basınca gizle", "Hide on use", "Nach Tastendruck ausblenden"), (Func<bool>)(() => A.Tus.KullanincaGizle)) };
            Func<int, string> kisayol = i => Regex.Replace(A.Tus.Kisa[i], @"\bD(\d)$", "$1");   // "Alt+D1" → "Alt+1"
            int yer = menu.Items.Count - 1;   // son satır (kapat / çıkış) en altta kalır
            foreach (var x in satirlar)
            {
                int no = x.Item1; var durum = x.Item3; ToolStripMenuItem m;
                if (no == 4 && !ustteEkle) m = menu.Items.OfType<ToolStripMenuItem>().First(y => y.Text == x.Item2);   // zaten var
                else
                {
                    m = new ToolStripMenuItem(x.Item2); menu.Items.Insert(yer++, m);
                    m.Click += (o, e) => KisayolBasildi(no);
                }
                // Gizlenen satır menü açılmadan gizli olmalı: açılırken gizlenirse Windows yeri uzun menüye göre hesaplar, menü uzakta kalır
                Action gizle = () => m.Available = !(ustteEkle ? A.Tus.SimgeGizli : A.Tus.MenuGizli).Contains(no);
                gizle(); menuGizle += gizle; menu.Disposed += (o, e) => menuGizle -= gizle;
                menu.Opening += (o, e) => { gizle(); m.Checked = durum(); m.ShortcutKeyDisplayString = kisayol(no); };
            }
        }
        Action menuGizle;
        void KisayolBasildi(int i)
        {
            var a = A.Tus;
            if (i == 5) { TusAyarAc(); return; }
            if (i == 6) { TusPencereAcKapat(a.Imlecte); return; }
            if (i == 0) a.Cerceve = !a.Cerceve;
            else if (i == 1) a.Dugmeler = !a.Dugmeler;
            else if (i == 2) a.ArkaPlan = !a.ArkaPlan;
            else if (i == 3) a.AdlarGizli = !a.AdlarGizli;
            else if (i == 4) a.Ustte = !a.Ustte;
            else if (i == 7) a.Imlecte = !a.Imlecte;
            else if (i == 8) a.BosGizle = !a.BosGizle;
            else if (i == 9) a.AyrilincaGizle = !a.AyrilincaGizle;
            else if (i == 10) a.KullanincaGizle = !a.KullanincaGizle;
            TusDegisti(); if (tusPencere != null) tusPencere.Yenile(); if (ayarPanel != null) ayarPanel.UstteYaz();
        }
        // v25.0: tuş boyutunu dışarıdan değiştirme (Stream Deck eklentisi). Yalnız aynı bilgisayardaki programlar pencere mesajı yollayabilir;
        // wParam piksel farkıdır (+ büyütür, − küçültür).
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string ad);
        static readonly int TusBoyMesaji = RegisterWindowMessage("TechnoscopeDeck.TusBoy");
        void TusBoyDegistir(long fark)
        {
            int boy = (int)Math.Max(40, Math.Min(200, A.Tus.TusBoy + Math.Max(-160, Math.Min(160, fark))));
            if (boy == A.Tus.TusBoy) return;
            A.Tus.TusBoy = boy; TusDegisti();
            if (tusPencere != null) tusPencere.Yenile();
            if (ayarPanel != null) ayarPanel.BoyutYaz();
        }
        protected override void WndProc(ref Message m)
        {
            if (TusBoyMesaji != 0 && m.Msg == TusBoyMesaji) { TusBoyDegistir(m.WParam.ToInt64()); return; }
            if (m.Msg == 0x0312 && m.WParam.ToInt32() >= KisayolNo && m.WParam.ToInt32() < KisayolNo + A.Tus.Kisa.Length) { KisayolBasildi(m.WParam.ToInt32() - KisayolNo); return; }
            if (m.Msg == 0x0312 && m.WParam.ToInt32() >= SayfaKisayolNo && m.WParam.ToInt32() < SayfaKisayolNo + TusAyar.EnCokSayfa) { SayfaKisayoluBasildi(m.WParam.ToInt32() - SayfaKisayolNo); return; }
            base.WndProc(ref m);
        }

        // Ekran görüntüsü için örnek tuşlar
        public Form TusOrnek(bool pencere)
        {
            string[] adlar = { Dil.T("Kamera 1", "Camera 1", "Kamera 1"), Dil.T("Kamera 2", "Camera 2", "Kamera 2"), Dil.T("Konuklar", "Guests", "Gäste"), "Video", "Logo", Dil.T("Alt yazı", "Lower third", "Bauchbinde") };
            var res = new Dictionary<string, Bitmap>(); var xml = new StringBuilder("<vmix><inputs>");
            for (int i = 0; i < adlar.Length; i++)
            {
                xml.Append("<input key=\"o" + i + "\" number=\"" + (i + 1) + "\" type=\"Capture\" title=\"" + adlar[i] + "\" volume=\"31.6\" gainDb=\"0\" muted=\"False\"/>");
                var b = new Bitmap(640, 360);
                using (var g = Graphics.FromImage(b)) using (var f = new Font("Segoe UI", 150, FontStyle.Bold, GraphicsUnit.Pixel)) using (var o = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.Clear(Color.Black);
                    var c = new[] { Color.FromArgb(40, 90, 150), Color.FromArgb(120, 70, 140), Color.FromArgb(30, 120, 120), Color.FromArgb(150, 95, 40), Color.Black, Color.Black }[i];
                    using (var z = new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0, 0), new Point(640, 360), c, Color.Black)) if (i < 4) g.FillRectangle(z, 0, 0, 640, 360);
                    if (i < 4) g.DrawString((i + 1).ToString(), f, Brushes.White, new RectangleF(0, 0, 640, 360), o);
                    else using (var k = new Font("Segoe UI", 44, FontStyle.Bold, GraphicsUnit.Pixel)) { var r = new Rectangle(40, 230, i == 4 ? 180 : 420, 90); using (var z = new SolidBrush(Mavi)) g.FillRectangle(z, r); g.DrawString(adlar[i], k, Brushes.White, r, o); }
                }
                res["giris:o" + i] = b;
            }
            xml.Append("</inputs><overlays><overlay number=\"1\">5</overlay><overlay number=\"2\"/></overlays><preview>2</preview><active>1</active><transitions/><audio><master volume=\"52.2\" gainDb=\"0\" muted=\"False\"/><busA volume=\"24\" gainDb=\"6\" muted=\"False\"/><busB volume=\"13\" gainDb=\"0\" muted=\"True\"/></audio></vmix>");
            A.Tus = new TusAyar { Konum = "0,0" };
            for (int i = 0; i < 4; i++) A.Tus.T["0," + i] = new VmixTus { Tur = i == 3 ? "yayin" : "onizle", Giris = "o" + i, Ad = adlar[i] };
            for (int i = 0; i < 2; i++) A.Tus.T["1," + i] = new VmixTus { Tur = "key", No = i + 1, Giris = "o" + (i + 4), Ad = adlar[i + 4], Yazi = i == 0 ? "Logo" : "Canlı" };
            A.Tus.T["2,0"] = new VmixTus { Tur = "islev", Gecis = "cut", Resim = 0 }; A.Tus.T["2,1"] = new VmixTus { Tur = "islev", Gecis = "fade", Sure = 500, Resim = 0 }; A.Tus.T["2,2"] = new VmixTus { Tur = "islev", Gecis = "merge", Sure = 1000, Resim = 0 };
            A.Tus.SayfaSayisi(4); A.Tus.Bilgi(1).Ad = "vMix Panel"; A.Tus.Bilgi(2).Ad = "Reaper";
            VmixMotor.Ornek(res, xml.ToString());
            tusSayfaYaz(true);
            if (!pencere) return this;
            TusPencereAc(); tusPencere.Yenile();
            return tusPencere;
        }


        // Sayfa tuşu: numaralı sayfaya ya da sonrakine / öncekine geçer (uçlarda başa döner)
        internal bool SayfaGit(VmixTus t)
        {
            var a = A.Tus; int c = a.Sayfalar.Count;
            int n = t.Gecis == "sayfaileri" ? (a.Sayfa + 1) % c : t.Gecis == "sayfageri" ? (a.Sayfa + c - 1) % c : t.No - 1;
            if (t.Gecis == "sayfano") return true;   // yalnız gösterge
            if (n < 0 || n >= c) return false;
            if (n != a.Sayfa) { a.Sayfa = n; Kaydet(); TuslarYenilendi(); }
            return true;
        }

        // ---- v5.1: orantılı pencere boyutu ----
        float olcek = 1f;
        bool olcekleniyor;
        Action olceklendi;   // seçili tuşun kutuları yeni ölçeğe göre yerleşsin
        Size bazIstemci;
        FormWindowState sonDurum = FormWindowState.Normal;
        Font bazFont;
        int ortaKayma;   // büyütülen pencerede içerik ortada durur
        readonly Dictionary<Control, Rectangle> bazYer = new Dictionary<Control, Rectangle>();
        readonly Dictionary<Control, Font> bazYazi = new Dictionary<Control, Font>();

        void OlcekBaslat()
        {
            if (bazIstemci.Width > 0) return;
            bazIstemci = ClientSize; bazFont = Font;   // Windows ekran ölçeği uygulandıktan sonraki hali
            Action<Control> gez = null;
            gez = c => { foreach (Control x in c.Controls) { bazYer[x] = x.Bounds; if (!ReferenceEquals(x.Font, c.Font)) bazYazi[x] = x.Font; gez(x); } };
            gez(this);
            MinimumSize = SizeFromClientSize(new Size((int)(bazIstemci.Width * 0.7f), (int)(bazIstemci.Height * 0.7f)));
            if (Tema.Olcek != 100) OlcekAyarla(Tema.Olcek / 100f, true);
        }

        void OlcekGuncelle()
        {
            if (bazIstemci.Width == 0 || olcekleniyor || WindowState == FormWindowState.Minimized) return;
            float h = Math.Min(ClientSize.Width / (float)bazIstemci.Width, ClientSize.Height / (float)bazIstemci.Height);
            OlcekAyarla(h, WindowState == FormWindowState.Normal);
        }

        public void OlcekAyarla(float hedef, bool pencereyiUydur)
        {
            if (bazIstemci.Width == 0) OlcekBaslat();
            hedef = Math.Max(0.7f, Math.Min(3f, hedef));
            olcekleniyor = true;
            try
            {
                if (Math.Abs(hedef - olcek) > 0.005f)
                {
                    SuspendLayout();
                    Font = new Font(bazFont.FontFamily, bazFont.Size * hedef, bazFont.Style);
                    foreach (var kv in bazYazi) kv.Key.Font = new Font(kv.Value.FontFamily, kv.Value.Size * hedef, kv.Value.Style);
                    foreach (var kv in bazYer)
                    {
                        var b = kv.Value; var c = kv.Key;
                        var yer = new Point((int)Math.Round(b.X * hedef), (int)Math.Round(b.Y * hedef));
                        if (c.AutoSize && !(c is TextBoxBase)) c.Location = yer;   // TextBox.AutoSize yalnız yükseklik içindir
                        else c.Bounds = new Rectangle(yer, new Size((int)Math.Round(b.Width * hedef), (int)Math.Round(b.Height * hedef)));
                    }
                    olcek = hedef; ortaKayma = 0;
                    ResumeLayout(true);
                    if (sayfaDiz != null) sayfaDiz();
                    if (olceklendi != null) olceklendi();
                    Invalidate(true);
                }
                if (pencereyiUydur) ClientSize = new Size((int)Math.Round(bazIstemci.Width * olcek), (int)Math.Round(bazIstemci.Height * olcek));
                Tema.Olcek = (int)Math.Round(olcek * 100);
                Ortala();
            }
            finally { olcekleniyor = false; }
        }


        void Ortala()
        {
            int yeni = Math.Max(0, (ClientSize.Width - (int)Math.Round(bazIstemci.Width * olcek)) / 2), fark = yeni - ortaKayma;
            if (fark == 0) return;
            foreach (Control c in Controls) c.Left += fark;
            ortaKayma = yeni;
        }

        // --dongu: tuş penceresi ve ayar penceresi açıkken temayı arka arkaya değiştirir (CI'da açılış döngüsü testi)
        void DonguTesti()
        {
            int adim = 0; var z = new System.Windows.Forms.Timer { Interval = 500 };
            z.Tick += (o, e) =>
            {
                adim++;
                if (adim == 1) TusPencereAc();
                else if (adim == 2) TusAyarAc();
                else if (adim == 4) { if (Program.Dongu % 2 == 0) SekmeSec(false); }
                else if (adim == 5) { z.Dispose(); Program.Dongu--; Program.Donen++; if (Program.Dongu == 0) { Close(); return; } Tema.Koyu = !Tema.Koyu; YenidenAc(); }
            };
            z.Start();
        }

        // v1.15: saatin yanındaki simge. Ana pencere gizliyken ya da tuş penceresi varken (v3.9) durur.
        NotifyIcon tepsi; bool cikiliyor;
        const string GosterAdi = "TechnoscopeDeck.Goster";
        // Yalnız kullanıcının çarpısı küçültür: güncelleme, Windows'un kapanması ve dil / tema yenilemesi kapatır
        internal static bool TepsiyeGider(CloseReason neden, bool secili, bool yeniliyor, bool cikis) { return secili && neden == CloseReason.UserClosing && !yeniliyor && !cikis; }
        void TepsiyeKucult()
        {
            Hide();
            TepsiSimgesi();
        }
        void TepsiSimgesi()
        {
            if (tepsi != null) return;
            var menu = new ContextMenuStrip();
            menu.Items.Add(Dil.T("Programı aç", "Open", "Öffnen"), null, (o, e) => AnaGoster());
            menu.Items.Add(Dil.T("Tuş penceresi aç / kapat", "Button window on / off", "Tastenfenster ein / aus"), null, (o, e) => TusPencereAcKapat(false));
            menu.Items.Add(Dil.T("Çıkış", "Exit", "Beenden"), null, (o, e) => { cikiliyor = true; Close(); });
            AyarSatirlari(menu, true);
            tepsi = new NotifyIcon { Icon = Icon ?? SystemIcons.Application, Text = "Deck", ContextMenuStrip = menu, Visible = true };
            tepsi.MouseClick += (o, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                if (tusPencere != null && tusPencere.Kucultuldu) TusPencereAc(); else AnaGoster();
            };
        }
        void TepsiKaldir()
        {
            if (tepsi != null && (tusPencere == null || cikiliyor)) { var menu = tepsi.ContextMenuStrip; tepsi.Visible = false; tepsi.Dispose(); tepsi = null; if (menu != null) BeginInvokeGuvenli(menu.Dispose); }
        }
        void BeginInvokeGuvenli(Action a) { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); }   // menü kendi tıklaması bitmeden atılmasın
        void AnaGoster()
        {
            Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate(); TepsiKaldir();
        }
        // v28.0: tek kopya. İlk açılan program işareti tutar; sonradan açılan, onu öne çağırıp kapanır
        static EventWaitHandle tekKopya;
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int islem);
        internal static bool TekKopyaAl(string ad)
        {
            bool ilk;
            var h = new EventWaitHandle(false, EventResetMode.AutoReset, ad, out ilk);
            if (ilk) tekKopya = h; else h.Close();
            return ilk;
        }
        // Program açılırken: false dönerse ikinci kopyadır, kapanmalıdır. Güncellemenin açtığı yeni sürüm her zaman devam eder.
        internal static bool IlkKopya(string[] args)
        {
            try
            {
                bool guncelleme = args.Contains("--eskisini-sil");
                if (!guncelleme && args.Length > 0 && !args.Contains(WindowsBaslat.Arg)) return true;   // deneme kipleri
                if (TekKopyaAl(GosterAdi)) return true;
                if (guncelleme) { tekKopya = EventWaitHandle.OpenExisting(GosterAdi); return true; }
                if (args.Length == 0)
                {
                    try { AllowSetForegroundWindow(-1); } catch { }
                    using (var h = EventWaitHandle.OpenExisting(GosterAdi)) h.Set();
                }
                return false;
            }
            catch { return true; }
        }
        void TekKopyaBekle()
        {
            if (tekKopya == null) return;
            var saat = new System.Windows.Forms.Timer { Interval = 300 };
            saat.Tick += (o, e) => { if (tekKopya.WaitOne(0)) AnaGoster(); };
            FormClosed += (o, e) => saat.Dispose();
            saat.Start();
        }

        void YenidenAc()
        {
            Kaydet();
            Program.Yeniden = true;
            Program.SonKonum = Location;
            BeginInvoke((Action)Close);
        }

        static Label Gri(string t, int x, int y) { return new Label { Text = t, Location = new Point(x, y), AutoSize = true, ForeColor = Color.FromArgb(60, 70, 85) }; }

        // ================= Sosyal medya ve iletişim =================
        internal static void Ac(string adres)
        {
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + adres + "\"") { UseShellExecute = true }); }
            catch
            {
                try { Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true }); } catch { }
            }
        }

        static Bitmap Simge(int tur)
        {
            int s = 26;
            var b = new Bitmap(s, s);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                if (tur == 0)
                {
                    using (var yol = Yuvarlak(new Rectangle(1, 5, s - 2, s - 10), 6)) g.FillPath(new SolidBrush(Color.FromArgb(255, 0, 0)), yol);
                    g.FillPolygon(Brushes.White, new[] { new PointF(10.5f, 9), new PointF(10.5f, 17), new PointF(17.5f, 13) });
                }
                else if (tur == 1)
                {
                    using (var yol = Yuvarlak(new Rectangle(1, 1, s - 2, s - 2), 7))
                    using (var fr = new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0, s), new Point(s, 0), Color.FromArgb(254, 218, 117), Color.FromArgb(150, 47, 191)))
                    {
                        fr.InterpolationColors = new System.Drawing.Drawing2D.ColorBlend
                        {
                            Colors = new[] { Color.FromArgb(254, 218, 117), Color.FromArgb(250, 126, 30), Color.FromArgb(214, 41, 118), Color.FromArgb(150, 47, 191) },
                            Positions = new[] { 0f, 0.3f, 0.6f, 1f }
                        };
                        g.FillPath(fr, yol);
                    }
                    using (var pen = new Pen(Color.White, 2f))
                    {
                        using (var yol = Yuvarlak(new Rectangle(6, 6, 14, 14), 4)) g.DrawPath(pen, yol);
                        g.DrawEllipse(pen, 9.5f, 9.5f, 7, 7);
                    }
                    g.FillEllipse(Brushes.White, 16.5f, 7.5f, 2.2f, 2.2f);
                }
                else
                {
                    g.FillEllipse(new SolidBrush(Color.FromArgb(24, 119, 242)), 1, 1, s - 2, s - 2);
                    using (var f = new Font("Arial", 15f, FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString("f", f, Brushes.White, new RectangleF(1, 3, s, s), sf);
                    }
                }
            }
            return b;
        }

        static System.Drawing.Drawing2D.GraphicsPath Yuvarlak(Rectangle r, int y)
        {
            var p = new System.Drawing.Drawing2D.GraphicsPath();
            int d = y * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }


        void SosyalEkle(Panel header, int x0)
        {
            var ipucu = new ToolTip();
            var liste = new[]
            {
                new { Tur = 0, Adres = YouTubeAdres, Yazi = Dil.T("YouTube'da abone ol", "Subscribe on YouTube", "Auf YouTube abonnieren") },
                new { Tur = 1, Adres = InstagramAdres, Yazi = Dil.T("Instagram'da takip et", "Follow on Instagram", "Auf Instagram folgen") },
                new { Tur = 2, Adres = FacebookAdres, Yazi = Dil.T("Facebook'ta takip et", "Follow on Facebook", "Auf Facebook folgen") },
            };
            int x = x0;
            foreach (var s in liste)
            {
                var pb = new PictureBox { Image = Simge(s.Tur), Location = new Point(x, 44), Size = new Size(26, 26), Cursor = Cursors.Hand, BackColor = Koyu };
                string adres = s.Adres;
                pb.Click += (o, e) => Ac(adres);
                ipucu.SetToolTip(pb, s.Yazi);
                header.Controls.Add(pb);
                x += 34;
            }
            var lnkMail = new LinkLabel { Text = Dil.T("İletişim", "Contact", "Kontakt"), AutoSize = true, Location = new Point(x0, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkMail.LinkClicked += (o, e) => MailAc();
            ipucu.SetToolTip(lnkMail, MailAdres);
            header.Controls.Add(lnkMail);
            var lnkGit = new LinkLabel { Text = "GitHub", AutoSize = true, Location = new Point(x0 + 54, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkGit.LinkClicked += (o, e) => Ac(GitHubAdres);
            ipucu.SetToolTip(lnkGit, Dil.T("Yeni sürümler", "New versions", "Neue Versionen"));
            header.Controls.Add(lnkGit);
            lnkGit.Left = lnkMail.Right + 4;
            var lnkGuncelle = new LinkLabel { Text = Dil.T("Güncellemeleri denetle", "Check for updates", "Nach Updates suchen"), AutoSize = true, Location = new Point(x0, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkGuncelle.LinkClicked += (o, e) => Guncelleme.Denetle(this, lnkGuncelle, Baslik);
            header.Controls.Add(lnkGuncelle);
            lnkGuncelle.Left = x0 - lnkGuncelle.PreferredWidth - 14;
        }


        void MailAc()
        {
            string surum = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            string konu = Dil.T("Technoscope Deck – Soru / Öneri", "Technoscope Deck – Question / Feedback", "Technoscope Deck – Frage / Feedback");
            string govde = Dil.T("Merhaba,\n\n\n\n", "Hello,\n\n\n\n", "Hallo,\n\n\n\n") +
                           "---\n" + Dil.T("Program sürümü: ", "Program version: ", "Programmversion: ") + surum +
                           "\nWindows: " + Environment.OSVersion.Version;
            try { Clipboard.SetText(MailAdres); } catch { }
            Ac("mailto:" + MailAdres + "?subject=" + Uri.EscapeDataString(konu) + "&body=" + Uri.EscapeDataString(govde.Replace("\n", "\r\n")));
            lblAltDurum.Text = Dil.T("Mail adresi kopyalandı: ", "Email address copied: ", "E-Mail-Adresse kopiert: ") + MailAdres;
        }
    }

    static class Program
    {
        public static bool Yeniden;
        public static int Dongu, Donen;
        public static Point? SonKonum;
        public static bool TusAcik;   // dil / tema değişirken tuş penceresi açıktı
        public static bool Acilista;  // Windows açılışında saatin yanında başlanacak
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--selftest") return Sinama.Calis(args.Length > 1 ? args[1] : "selftest.txt");
            if (args.Length > 0 && args[0] == "--sensor-kur") return SensorServis.Kur();
            if (args.Length > 1 && args[0] == "--sensor-oku")   // deneme: kurulu okuyucudan gelenleri dosyaya yazar
            {
                for (int i = 0; i < 40 && SensorServis.Son == ""; i++) { SensorServis.Iste(); Thread.Sleep(1000); }
                File.WriteAllLines(args[1], Sensorler.Hepsi().Select(x => x.Id + " | " + x.Uzun + " | " + x.Tam), Encoding.UTF8); return SensorServis.Son == "" ? 1 : 0;
            }
            if (args.Length > 0 && args[0] == "--ekran") return EkranGoruntusu(args);
            if (args.Length > 1 && args[0] == "--dongu") Dongu = int.Parse(args[1]);
            if (!AnaForm.IlkKopya(args)) return 0;
            int istenen = Dongu;
            Dil.Yukle(AnaForm.AyarDosyasi);
            try { if (Environment.OSVersion.Version.Major >= 6) SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Tema.Yukle(AnaForm.AyarDosyasi);
            TusAcik = Tema.TusAcikti;
            Acilista = Tema.AcilisTepsi && args.Contains(WindowsBaslat.Arg);
            Guncelleme.EskiyiSil();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (o, e) => HataGoster(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (o, e) => HataGoster(e.ExceptionObject as Exception);
            try { do { Yeniden = false; Application.Run(new AnaForm()); } while (Yeniden); }
            catch (Exception ex) { HataGoster(ex); return 1; }
            finally { Voicemeeter.Kapat(); }
            return Donen == istenen ? 0 : 100 + Donen;
        }

        static void HataGoster(Exception ex)
        {
            string metin = ex == null ? "?" : ex.ToString();
            try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(AnaForm.AyarDosyasi), "Deck-hata.txt"), DateTime.Now + "\r\n" + metin, Encoding.UTF8); } catch { }
            if (Donen + Dongu > 0) Environment.Exit(1);
            try { Clipboard.SetText(metin); } catch { }
            MessageBox.Show(Dil.T("Beklenmeyen bir hata oldu. Hata metni panoya kopyalandı; lütfen bize gönderin.\r\n\r\n", "An unexpected error occurred. The error text was copied to the clipboard; please send it to us.\r\n\r\n", "Ein unerwarteter Fehler ist aufgetreten. Der Fehlertext wurde in die Zwischenablage kopiert; bitte senden Sie ihn uns.\r\n\r\n") + metin,
                AnaForm.Baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // --ekran dosya.png [dil] [acik|koyu] [pencere | logo [aranan]]
        static int EkranGoruntusu(string[] a)
        {
            try
            {
                AnaForm.Demo = true;
                Dil.K = Math.Max(0, Array.IndexOf(Dil.Kodlar, a.Length > 2 ? a[2] : "tr"));
                Tema.Koyu = a.Length > 3 && a[3] == "koyu";
                Application.EnableVisualStyles();
                using (var f = new AnaForm())
                {
                    f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.Location = new Point(0, 0);
                    f.Show(); Application.DoEvents();
                    LogoSec ls = a.Length > 4 && a[4] == "logo" ? new LogoSec("", false) { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) } : null;
                    if (ls != null) { ls.Show(); if (a.Length > 5) ls.Yaz(a[5]); }
                    Form g = ls ?? f.TusOrnek(a.Length > 4 && a[4] == "pencere");
                    g.Refresh(); Application.DoEvents();
                    var p = g as TusPencere;
                    using (var b = new Bitmap(g.Width, g.Height))
                    {
                        if (p != null) using (var c = Graphics.FromImage(b)) p.Ciz(c);
                        else g.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height));
                        if (p == null)
                        {
                            var ic = g.RectangleToScreen(g.ClientRectangle);
                            using (var kirp = b.Clone(new Rectangle(ic.X - g.Left, ic.Y - g.Top, ic.Width, ic.Height), b.PixelFormat)) kirp.Save(a[1], System.Drawing.Imaging.ImageFormat.Png);
                        }
                        else b.Save(a[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
                return 0;
            }
            catch (Exception ex) { Console.WriteLine(ex); return 1; }
        }
    }

    // Derleme sırasında çalışan otomatik test
    static class Sinama
    {
        public static int Calis(string dosya)
        {
            var sb = new StringBuilder(); bool ok = true;
            Action<bool, string> kontrol = (sart, ad) => { sb.AppendLine((sart ? "OK   " : "HATA ") + ad); if (!sart) ok = false; };
            try
            {
                Dil.K = 0; AnaForm.Demo = true;
                // ---- v6.3: vMix tuşları ----
                var ta = new Ayar(); ta.Tus.Sutun = 5; ta.Tus.TusBoy = 72; ta.Tus.Kisayol = "Ctrl+Shift+Q"; ta.Tus.BosGizle = true; ta.Tus.Girisler.Add(new TusAyar.GirisSesi { Key = "g-1", Ad = "Mikrofon | 1" }); ta.Tus.Girisler.Add(new TusAyar.GirisSesi { Key = "g-2", Ad = "AKG" }); ta.Tus.Ses = new HashSet<string> { "master", "c" };
                ta.Tus.T["2,4"] = new VmixTus { Tur = "key", No = 7, Giris = "a-1", Ad = "Logo | sol.png", Yazi = "Reklam | 1", Resim = 5 }; ta.Tus.T["0,1"] = new VmixTus { Tur = "islev", Gecis = "fade", Sure = 750, Resim = 0 };
                var tb = Ayar.Coz(ta.Satirlar()).Tus; var tk = tb.Al("2,4"); var tf = tb.Al("0,1");
                int tm, tv; kontrol(TusPencereAyar.KisayolCoz(tb.Kisayol, out tm, out tv) && tm == 6 && tv == (int)Keys.Q && !TusPencereAyar.KisayolCoz("", out tm, out tv) && tb.TusBoy == 72 && tb.BosGizle, "Tuş penceresi ayarları ve kısayol");
                kontrol(tb.Sutun == 5 && tb.Girisler.Count == 2 && tb.Girisler[0].Ad == "Mikrofon | 1" && tb.Girisler[1].Key == "g-2" && tb.Ses.SetEquals(ta.Tus.Ses) && tk != null && tk.No == 7 && tk.Ad == "Logo | sol.png" && tk.Yazi == "Reklam | 1" && tf.Yazi == "" && tk.Resim == 5 && tf != null && tf.Sure == 750, "vMix tuşları kaydedilip okunur");
                using (var ms = new MemoryStream())
                {
                    using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
                    {
                        Action<string, string> yaz = (ad, icerik) => { using (var w = new StreamWriter(zip.CreateEntry(ad).Open(), new UTF8Encoding(true))) w.Write(icerik); };
                        yaz("Profiles/A.sdProfile/manifest.json", "{\"Device\":{\"Model\":\"UI Stream Deck\"},\"Name\":\"p\"}");
                        yaz("Profiles/A.sdProfile/Profiles/B/manifest.json", "{\"Controllers\":[{\"Type\":\"Keypad\",\"Actions\":{" +
                            "\"1,0\":{\"UUID\":\"com.kamil.vmixpanel.vmix.onizle\",\"Settings\":{\"giris\":\"a-1\",\"girisAd\":\"Deniz\"}}," +
                            "\"7,0\":{\"UUID\":\"com.kamil.vmixpanel.vmix.islev\",\"Settings\":{\"gecis\":\"key\",\"giris\":\"l-1\",\"girisAd\":\"Logo.png\",\"yazi\":\"LOGO\",\"resim\":5}}," +
                            "\"5,1\":{\"UUID\":\"com.kamil.vmixpanel.vmix.islev\",\"Settings\":{\"gecis\":\"merge\"}}," +
                            "\"0,2\":{\"UUID\":\"com.kamil.vmixpanel.kayan\",\"Settings\":{}}," +
                            "\"1,2\":{\"UUID\":\"com.kamil.kulaklik.airpods\",\"Settings\":{}}," +
                            "\"2,2\":{\"UUID\":\"com.elgato.streamdeck.soundboard.playaudio\",\"Settings\":{\"path\":\"D:/x/Gulme.mp3\",\"volume\":60}}," +
                            "\"0,5\":{\"UUID\":\"com.elgato.streamdeck.system.sleep\",\"Settings\":{}}}}]}");
                    }
                    ms.Position = 0;
                    var sy = StreamDeckYedek.Oku(ms);
                    kontrol(sy.Count == 1 && sy[0].Aygit == "Virtual Stream Deck" && sy[0].Sutun == 8 && sy[0].Satir == 6 && sy[0].Atlanan == 1 && sy[0].Tuslar.Count == 6 && sy[0].EfektSes == 60 && sy[0].Tuslar.Values.Any(x => x.Tur == "panel" && x.Gecis == "kayan") && sy[0].Tuslar.Values.Any(x => x.Tur == "vm" && x.No == 2) && sy[0].Tuslar.Values.Any(x => x.Tur == "efekt" && x.Giris.EndsWith("Gulme.mp3"))
                        && sy[0].Tuslar["0,1"].Tur == "onizle" && sy[0].Tuslar["0,1"].Ad == "Deniz" && sy[0].Tuslar["0,7"].Tur == "key" && sy[0].Tuslar["0,7"].Yazi == "LOGO" && sy[0].Tuslar["0,7"].Resim == 5
                        && sy[0].Tuslar["1,5"].Gecis == "merge", "Stream Deck yedeğinden vMix tuşları okunur");
                }
                var tn = VmixMotor.Coz("<vmix><recording>False</recording><streaming>True</streaming><fullscreen>True</fullscreen><inputs><input key=\"v-1\" number=\"1\" type=\"Video\" title=\"a.mp4\" state=\"Running\" position=\"5000\" duration=\"65000\" loop=\"True\"/></inputs></vmix>");
                kontrol(!tn.Kayit && tn.Stream && tn.TamEkran && tn.D["giris:v-1"].Oynuyor && tn.D["giris:v-1"].Dongu && tn.D["giris:v-1"].Sure == 65000 && tn.D["giris:v-1"].Konum == 5000
                    && VmixMotor.TusSorgusu(new VmixTus { Tur = "komut", Gecis = "kayit" }, tn) == "?Function=StartRecording" && VmixMotor.TusSorgusu(new VmixTus { Tur = "komut", Gecis = "tamekran" }, tn) == "?Function=Fullscreen"
                    && VmixMotor.TusSorgusu(new VmixTus { Tur = "video", Gecis = "oynat", Giris = "v-1" }, tn) == "?Function=PlayPause&Input=v-1", "Kayıt, stream, tam ekran ve video tuşları");
                var t2s = VmixMotor.Coz("<vmix><streaming channel2=\"True\">True</streaming></vmix>");
                var st2 = new VmixTus { Tur = "komut", Gecis = "stream", Giris = "2" }; var st1 = new VmixTus { Tur = "komut", Gecis = "stream", Giris = "1" };
                kontrol(VmixMotor.TusSorgusu(st2, t2s) == "?Function=StartStreaming&Value=1" && VmixMotor.DurdurSorgusu(st2) == "?Function=StopStreaming&Value=1"
                    && VmixMotor.Durdurulur(st2, t2s) && !VmixMotor.Durdurulur(st1, t2s) && VmixMotor.Durdurulur(st1, tn), "Stream seçimi ve stream başına durum");
                using (var kam = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                {
                    int port = ((IPEndPoint)kam.Client.LocalEndPoint).Port; var gelen = new List<byte[]>();
                    var t2 = new Thread(() => { try { kam.Client.ReceiveTimeout = 3000; for (int i = 0; i < 2; i++) { IPEndPoint kim = null; gelen.Add(kam.Receive(ref kim)); if (i == 1) kam.Send(new byte[] { 0x90, 0x41, 0xFF }, 3, kim); } } catch { } });
                    t2.Start();
                    bool oldu = Ptz.Git(Ptz.Yaz("127.0.0.1", port, 0), 12); t2.Join(4000);
                    kontrol(oldu && gelen.Count == 2 && gelen[1].SequenceEqual(new byte[] { 1, 0, 0, 7, 0, 0, 0, 1, 0x81, 1, 4, 0x3F, 2, 12, 0xFF }), "PTZ: Sony VISCA-IP pozisyon komutu gider");
                }
                var ptzA = new Ayar(); ptzA.Tus.T["0,0"] = new VmixTus { Tur = "ptz", Gecis = "git", No = 25, Giris = Ptz.Yaz("10.0.0.7", 1259, 1), Yazi = "Geniş" };
                var ptzB = Ayar.Coz(ptzA.Satirlar()).Tus.Al("0,0");
                kontrol(ptzB.Tur == "ptz" && ptzB.No == 25 && ptzB.Giris == "10.0.0.7;1259;1" && ptzB.Yazi == "Geniş", "PTZ tuşu kaydedilip okunur");

                var tsur = new Ayar(); tsur.Tus.T["0,0"] = new VmixTus { Tur = "komut", Gecis = "stream", Ad = "@youtube" }; tsur.Tus.T["0,1"] = new VmixTus { Tur = "komut", Gecis = "kayit" };
                using (var iz = new TusIzgara { Al = () => tsur.Tus })
                {
                    iz.Tasi("0,0", "0,1"); bool degisti = tsur.Tus.T["0,1"].Gecis == "stream" && tsur.Tus.T["0,0"].Gecis == "kayit";
                    iz.Tasi("0,1", "1,1"); kontrol(degisti && tsur.Tus.T["1,1"].Ad == "@youtube" && !tsur.Tus.T.ContainsKey("0,1"), "Tuş sürüklenerek taşınır, dolu tuşla yer değiştirir");
                }
                kontrol(AnaForm.TepsiyeGider(CloseReason.UserClosing, true, false, false) && !AnaForm.TepsiyeGider(CloseReason.UserClosing, false, false, false)
                    && !AnaForm.TepsiyeGider(CloseReason.WindowsShutDown, true, false, false) && !AnaForm.TepsiyeGider(CloseReason.ApplicationExitCall, true, false, false)
                    && !AnaForm.TepsiyeGider(CloseReason.UserClosing, true, true, false) && !AnaForm.TepsiyeGider(CloseReason.UserClosing, true, false, true), "Çarpı yalnız seçiliyse saatin yanına küçültür");
                kontrol(HomeAssistant.Kok("homeassistant.local:8123/lovelace/0") == "http://homeassistant.local:8123" && HomeAssistant.Kok("https://x.ui.nabu.casa/") == "https://x.ui.nabu.casa" && HomeAssistant.Kok("") == "", "Home Assistant adresi düzeltilir");
                kontrol(HomeAssistant.Servis("light.a", "") == "light/toggle" && HomeAssistant.Servis("scene.a", "") == "scene/turn_on" && HomeAssistant.Servis("button.a", "") == "button/press" && HomeAssistant.Servis("lock.a", "locked") == "lock/unlock" && HomeAssistant.Servis("lock.a", "unlocked") == "lock/lock" && HomeAssistant.Servis("automation.a", "") == "automation/toggle", "Home Assistant cihaz türüne göre komut");
                var haA = new Ayar(); haA.Tus.SayfaSayisi(2); haA.Tus.Sayfa = 1; haA.Tus.T["0,0"] = new VmixTus { Tur = "ha", Gecis = "varlik", Giris = "lock.kapi", Yazi = "Kapı" };
                var haB = Ayar.Coz(haA.Satirlar()).Tus.Sayfalar[1]["0,0"];
                kontrol(haB.Tur == "ha" && haB.Gecis == "varlik" && haB.Giris == "lock.kapi" && haB.Yazi == "Kapı" && VmixMotor.BasiliIster(haB), "Home Assistant tuşu kaydedilir; kilit basılı tutulur");
                var haC = new Ayar(); haC.Tus.SayfaSayisi(2); haC.Tus.Sayfa = 1;
                haC.Tus.T["0,0"] = new VmixTus { Tur = "ha", Gecis = "betik", Giris = "input_boolean.a;script.ac;script.kapat" };
                haC.Tus.T["0,1"] = new VmixTus { Tur = "ha", Gecis = "arti", Giris = "number.a;number.b", Sure = 10 };
                var haD = Ayar.Coz(haC.Satirlar()).Tus.Sayfalar[1];
                kontrol(haD["0,0"].Gecis == "betik" && haD["0,0"].Giris == "input_boolean.a;script.ac;script.kapat" && haD["0,1"].Gecis == "arti" && haD["0,1"].Sure == 10 && HomeAssistant.ParcaYaz("a.b", 2, "script.x") == "a.b;;script.x" && HomeAssistant.ParcaYaz("a.b;c.d", 1, "") == "a.b", "Betikli ve +/− tuşu kaydedilir");
                HomeAssistant.Lamba = 1; bool bir = HomeAssistant.Hedefler("number.a;number.b").SequenceEqual(new[] { "number.a" }); HomeAssistant.LambaSec(); bool iki = HomeAssistant.Hedefler("number.a;number.b").SequenceEqual(new[] { "number.b" });
                HomeAssistant.LambaSec(); bool ikisi = HomeAssistant.Hedefler("number.a;number.b").Length == 2 && HomeAssistant.Hedefler("number.a").Length == 1; HomeAssistant.LambaSec();
                kontrol(bir && iki && ikisi && HomeAssistant.Lamba == 1, "DMX Lamba tuşu 1, 2, ikisi arasında döner");
                double dk; var saatV = new HomeAssistant.Varlik { Id = "input_datetime.a" }; var sayiV = new HomeAssistant.Varlik { Id = "input_number.a", Adim = "0.5", EnAz = "10", EnCok = "30" };
                var dmxV = new HomeAssistant.Varlik { Id = "number.a", EnAz = "0", EnCok = "255" };
                kontrol(HomeAssistant.DegerOku("input_datetime.a", "23:58:00", out dk) && dk == 1438 && HomeAssistant.Yeni(saatV, dk, 1, 0) == 3 && HomeAssistant.DegerYazi("input_datetime.a", 3, "") == "00:03"
                    && HomeAssistant.Yeni(sayiV, 22, -1, 0) == 21.5 && HomeAssistant.Yeni(sayiV, 30, 1, 0) == 30 && HomeAssistant.Yeni(dmxV, 250, 1, 10) == 255, "+/− değerleri: saat, sayı, sınırlar");
                var saatI = HomeAssistant.DegerIstegi("input_datetime.a", 450); var dmxI = HomeAssistant.DegerIstegi("number.a", 20);
                kontrol(saatI.Key == "input_datetime/set_datetime" && saatI.Value == "{\"entity_id\":\"input_datetime.a\",\"time\":\"07:30:00\"}" && dmxI.Key == "number/set_value" && dmxI.Value == "{\"entity_id\":\"number.a\",\"value\":20}", "+/− değeri Home Assistant'a doğru gönderilir");
                kontrol(HomeAssistant.Uyar("gosterge", "sensor.a") && !HomeAssistant.Uyar("varlik", "sensor.a") && HomeAssistant.Uyar("arti", "input_datetime.a") && !HomeAssistant.Uyar("arti", "light.a") && HomeAssistant.Uyar("betik", "input_boolean.a"), "Her işlevde kendi cihazları listelenir");
                string gizli = HomeAssistant.Sifrele("abc.def");
                kontrol(gizli != "" && !gizli.Contains("abc") && HomeAssistant.Coz(gizli) == "abc.def", "Erişim anahtarı şifreli saklanır");
                var evA = new Ayar(); evA.Tus.SayfaSayisi(3); evA.Tus.Sayfa = 1; evA.Tus.T["0,0"] = new VmixTus { Tur = "ha", Gecis = "varlik", Giris = "light.a" }; evA.Tus.T["0,1"] = new VmixTus { Tur = "sistem", Gecis = "skisayol", Giris = "I" };
                evA.Tus.EvSabitle(); int evNo = evA.Tus.EvSayfaNo(); evA.Tus.EvSabitle();
                var evB = Ayar.Coz(evA.Satirlar()).Tus;
                kontrol(evNo == 3 && evA.Tus.Sayfalar.Count == 4 && evB.EvSayfaNo() == 3 && evB.Sayfalar[3]["0,0"].Giris == "light.a" && !evB.Sayfalar[1].ContainsKey("0,0") && evB.Sayfalar[1].ContainsKey("0,1"), "Home Assistant sayfası bir kez eklenir, tuşları oraya taşınır");
                kontrol(TusAyar.Turler(false, true).SequenceEqual(new[] { "", "ha", "sayfa", "logo" }) && !TusAyar.Turler(false).Contains("ha") && !TusAyar.Turler(true).Contains("ha"), "Home Assistant tuşu yalnız kendi sayfasında eklenir");
                evB.Sayfa = 3; using (var iz = new TusIzgara { Al = () => evB, Ayar = true })
                {
                    iz.Sec("0,0", Keys.None); iz.Kopyala(false); evB.Sayfa = 2; iz.Sec("0,0", Keys.None); bool olmadi = !iz.Yapistir() && evB.T.Count == 0;
                    evB.Sayfa = 1; iz.Sec("0,1", Keys.None); iz.Kopyala(false); evB.Sayfa = 3; iz.Sec("1,1", Keys.None);
                    kontrol(olmadi && !iz.Yapistir() && evB.T.Count == 1, "Home Assistant sayfasına yapıştırma ayrılır");
                }
                kontrol(HomeAssistant.AyarVarliklari("{\"id\":1,\"success\":true,\"result\":{\"entities\":[{\"ei\":\"switch.a\"},{\"ei\":\"switch.a_auto_update_enabled\",\"ec\":0},{\"ei\":\"switch.gizli\",\"hb\":true}]}}").SetEquals(new[] { "switch.a_auto_update_enabled", "switch.gizli" }), "Cihaz ayar anahtarları listeden ayrılır");
                kontrol(HomeAssistant.AyarVarliklari("{\"result\":{\"entities\":[{\"ei\":\"vacuum.d\",\"di\":\"d1\"},{\"ei\":\"button.d_go_home\",\"di\":\"d1\"},{\"ei\":\"switch.a\",\"di\":\"d2\"}]}}").SetEquals(new[] { "vacuum.d", "button.d_go_home" }), "Süpürgenin satırları listeden ayrılır");
                var uygl = new List<Uygulamalar.Uyg> { new Uygulamalar.Uyg { Ad = "Not Defteri", Kimlik = "a" }, new Uygulamalar.Uyg { Ad = "WhatsApp", Kimlik = "b!App" }, new Uygulamalar.Uyg { Ad = "Sticky Notes", Kimlik = "c" } };
                kontrol(Uygulamalar.Ara(uygl, "not").Select(x => x.Kimlik).SequenceEqual(new[] { "a", "c" }) && Uygulamalar.Ara(uygl, "wha").Count == 1 && Uygulamalar.Ara(uygl, "C:\\x").Count == 0 && Uygulamalar.Ara(uygl, "").Count == 0, "Uygulama adı yazınca öneriler");
                var adli = new VmixTus { Tur = "sistem", Gecis = "sprogram", Giris = "c.exe" };
                bool adGorundu = Sistem.KutuAdi(adli) == "c"; adli.Yazi = Sistem.YazilanAd(adli, "");
                kontrol(adGorundu && Sistem.KutuAdi(adli) == "" && adli.Yazi == Sistem.AdYok && adli.Yazi.Trim() != "", "Program tuşunda silinen ad geri gelmez");
                {
                    var st = new VmixTus { Tur = "sensor", Gecis = "tek", Giris = "D:tarih" };
                    var ilkAd = Sistem.KutuAdi(st); st.Yazi = Sistem.YazilanAd(st, ilkAd); bool dokunulmadi = st.Yazi == "";
                    st.Yazi = Sistem.YazilanAd(st, ""); bool silindi = st.Yazi == Sistem.AdYok && Sistem.KutuAdi(st) == "";
                    st.Yazi = Sistem.YazilanAd(st, "Bugün");
                    var sh = Sensorler.Renkli("D:saat", Color.White, Sistem.AdYok);
                    kontrol(ilkAd != "" && dokunulmadi && silindi && Sistem.KutuAdi(st) == "Bugün" && Sensorler.Etiket(sh) == Sistem.AdYok && Sensorler.Sade(sh) == "D:saat", "Sensör tuşunda silinen ad geri gelmez");
                    Func<string, string, Color> sr = (yazi, birim) => Sensorler.SicaklikRengi(new Sensorler.Deger { Yazi = yazi, Birim = birim }, Color.White);
                    kontrol(sr("49", "°C") == Color.White && sr("50", "°C").G == 220 && sr("60", "°C").G == 140 && sr("75", "°C").G == 140 && sr("76", "°C").G == 70 && sr("90", "%") == Color.White && sr("—", "°C") == Color.White, "Sıcaklık yükselince renk değişir");
                    using (var tp = new TusPencere(() => new TusAyar(), () => { }, () => { }, () => { }))
                        kontrol(!tp.ShowInTaskbar && (tp.PencereBicimi & 0x40000) == 0 && (tp.PencereBicimi & 0x80) != 0, "Tuş penceresi görev çubuğunda görünmez");
                    var ky = new TusAyar { KapaliYer = 3, Sutun = 3, Satir = 2, TusBoy = 60 };   // küçük ızgara: her ekrana sığar
                    using (var tp = new TusPencere(() => ky, () => { }, () => { }, () => { }))
                    { var wa = Screen.FromControl(tp).WorkingArea; kontrol(tp.Right == wa.Right && tp.Bottom == wa.Bottom, "Sayfa adları açıkken de seçilen köşede durur (" + tp.Bounds + " / " + wa + ")"); }
                }
                {
                    var gecici = Path.Combine(Path.GetTempPath(), "deck-birak-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(gecici);
                    var eskiKlasor = Birakma.Klasor; Birakma.Klasor = Path.Combine(gecici, "kisayollar");
                    var belge = Path.Combine(gecici, "Notlar - Kısayol.txt"); File.WriteAllText(belge, "x");
                    var bt = Birakma.Tus(belge); var bk = Birakma.Tus(gecici);
                    var dolu = new TusAyar { Sutun = 2, Satir = 1 }; dolu.T["0,0"] = bt;
                    kontrol(bt.Gecis == "sdosya" && bt.Giris == belge && bt.Yazi == "Notlar" && bk.Gecis == "sdosya" && Birakma.IlkBos(dolu) == "0,1", "Bırakılan dosya ve klasör tuş olur");
                    float px; Point arti;
                    var sar = SayfaNumaralari.Sar(new[] { "V Mix", "Mix", "Ses", "Oyunlar", "Programlar", "Pencereler", "Ev", "TECHNOSCOPE" }, 27, 3, 400, 30, out px, out arti);
                    kontrol(sar.All(r => r.Right <= 400) && sar.Last().Top > 0 && arti.X + 30 <= 400 && SayfaNumaralari.BirakmaYeri(sar, 1, sar.Last().Right, sar.Last().Top + 5) == sar.Count - 1, "Sığmayan sayfa sekmesi alt satıra geçer");
                    {
                        var aida = "<sys><id>SCPUUTI</id><label>CPU Utilization</label><value>7</value></sys><temp><id>TCPU</id><label>CPU</label><value>32</value></temp><fan><id>FCPU</id><label>CPU Fan</label><value>900</value></fan>";
                        var cozulen = Sensorler.Coz(aida);
                        var sa = new TusAyar { Sutun = 4, Satir = 4 };
                        sa.T["0,0"] = new VmixTus { Tur = "sensor", Gecis = "liste", No = 3, Sure = 4, Giris = "TCPU;D:saat", Yazi = "PC" }; sa.T["3,0"] = new VmixTus { Tur = "sensor", Gecis = "tek", Giris = "TCPU" };
                        var geri = new TusAyar(); foreach (var x in sa.Satirlar()) { var p = x.Split(new[] { '|' }, 3); geri.Oku(p[1], p[2]); }
                        int en, boy; geri.Alan(0, 0, out en, out boy); var gk = geri.Al("0,0");
                        kontrol(cozulen.Count == 3 && cozulen[1].Tam == "32°C" && cozulen[2].Tam == "900 RPM" && cozulen[0].Tam == "7%", "AIDA64 değerleri okunur");
                        var kartlar = new List<Sensorler.Kart> { new Sensorler.Kart { Id = "a", Ad = "Hyper-V Virtual Ethernet Adapter" }, new Sensorler.Kart { Id = "b", Ad = "Intel(R) Ethernet Controller I226-V", Internet = true, Inen = 1048576, Giden = 0 } };
                        var t0 = DateTime.UtcNow; Sensorler.Ag(kartlar, t0); kartlar[1].Inen += 2048 * 2; var ag = Sensorler.Ag(kartlar, t0.AddSeconds(2));
                        var idl = ag.First(x => x.Id == "D:int:dl");
                        kontrol(idl.Yazi == "2.0" && idl.Kart == "Intel I226-V" && ag.First(x => x.Id == "D:int:tdl").Tam == "1.0 MB" && ag.Any(x => x.Id == "D:net:a:ul"), "İnternet kartının hızı numarasız okunur");
                        if (Path.DirectorySeparatorChar == '\\')
                            using (var f = new Form { ClientSize = new Size(300, 200), StartPosition = FormStartPosition.Manual, Location = new Point(0, 0), ShowInTaskbar = false })
                            {
                                var lb = new SiraListesi { Dock = DockStyle.Fill, IntegralHeight = false }; f.Controls.Add(lb);
                                lb.Ekle("a", "bir", false); lb.Ekle("b", "iki", true); lb.Ekle("c", "uc", false); f.Show(); Application.DoEvents();
                                Action<int, int, int> ileti = (msg, x, satir) => { var y = lb.GetItemRectangle(satir).Top + lb.ItemHeight / 2; SiraListesi.SendMessage(lb.Handle, msg, (IntPtr)(msg == 0x202 ? 0 : 1), (IntPtr)((y << 16) | x)); Application.DoEvents(); };
                                Action<int, int> tikla = (x, satir) => { ileti(0x201, x, satir); ileti(0x202, x, satir); };
                                tikla(100, 1); tikla(100, 1); tikla(100, 0);
                                bool adaTik = lb.Secilenler().SequenceEqual(new[] { "b" });
                                tikla(6, 2); bool kutuyaTik = lb.Secilenler().SequenceEqual(new[] { "b", "c" });
                                ileti(0x201, 100, 1); ileti(0x200, 100, 0); ileti(0x202, 100, 0);
                                kontrol(adaTik && kutuyaTik && lb.Sira.SequenceEqual(new[] { "b", "a", "c" }) && lb.Secilenler().SequenceEqual(new[] { "b", "c" }), "Listede tik yalnız kutucukta değişir, satır sürüklenir (" + adaTik + " " + kutuyaTik + " " + string.Join(",", lb.Sira.ToArray()) + " / " + string.Join(",", lb.Secilenler().ToArray()) + ")");
                                lb.Tasi(0, 2); kontrol(lb.Sira.SequenceEqual(new[] { "a", "c", "b" }) && lb.Secilenler().SequenceEqual(new[] { "c", "b" }), "Ok düğmeleriyle taşınan satırın tiki kalır");
                                f.Close();
                            }
                        {
                            var lc = new SiraListesi(); foreach (var x in new[] { "a", "b", "c", "d" }) lc.Ekle(x, x, false);
                            lc.Sec(1, false, false); lc.Sec(3, false, true); bool aralik = lc.Hedefler().SequenceEqual(new[] { 1, 2, 3 });
                            lc.Sec(2, true, false); lc.Sec(0, true, false); bool tek = lc.Hedefler().SequenceEqual(new[] { 0, 1, 3 });
                            lc.Sec(2, false, false);
                            kontrol(aralik && tek && lc.Hedefler().SequenceEqual(new[] { 2 }), "Listede Ctrl ve Shift ile birden çok satır seçilir");
                        {
                            var eskiAd = WindowsBaslat.Ad; WindowsBaslat.Ad = "Technoscope Deck (test)";
                            WindowsBaslat.Ayarla(true); bool acik = WindowsBaslat.Acik; WindowsBaslat.Ayarla(false);
                            kontrol(acik && !WindowsBaslat.Acik, "Windows ile başlat açılıp kapanır");
                            kontrol(WindowsBaslat.Yol("\"C:\\a b\\Deck.exe\" --acilis") == "C:\\a b\\Deck.exe" && WindowsBaslat.Yol("\"C:\\x.exe\"") == "C:\\x.exe", "Açılış kaydından program yolu okunur");
                            WindowsBaslat.Ad = eskiAd;
                        }
                        {
                            var sd = Path.Combine(Path.GetTempPath(), "deck-surum-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(sd);
                            foreach (var x in new[] { "Arac_v1.9.exe", "Arac_v1.10.exe", "Baska_v9.0.exe", "Duz.exe" }) File.WriteAllText(Path.Combine(sd, x), "x");
                            kontrol(Path.GetFileName(Sistem.Guncel(Path.Combine(sd, "Arac_v1.2.exe"))) == "Arac_v1.10.exe" && Path.GetFileName(Sistem.Guncel(Path.Combine(sd, "Duz.exe"))) == "Duz.exe"
                                && Sistem.Guncel(Path.Combine(sd, "Yok_v1.0.exe")) == Path.Combine(sd, "Yok_v1.0.exe") && Sistem.Guncel("belge.txt") == "belge.txt", "Güncellenen programın tuşu en yeni sürümü açar");
                            Directory.Delete(sd, true);
                        }
                        }
                        kontrol(gk != null && gk.Tur == "sensor" && gk.Gecis == "liste" && gk.Giris == "TCPU;D:saat" && en == 3 && boy == 3 && geri.Kaplananlar().Count == 8 && Birakma.IlkBos(geri) == "0,3", "Sensör listesi kaydedilir, boş yerleri kaplar, dolu tuşu örtmez (" + en + "x" + boy + ")");
                        {
                            var boyA = new TusAyar(); boyA.T["0,0"] = new VmixTus { Tur = "sistem", Gecis = "slogo", Ad = "@ik-msol", Boy = 60 };
                            var bg = Ayar.Coz(boyA.Satirlar()).Tus.Al("0,0");
                            var bb = TusLogo.Boyla(new RectangleF(0, 0, 100, 100), 60);
                            kontrol(bg != null && bg.Boy == 60 && bb == new RectangleF(20, 20, 60, 60) && TusLogo.Boyla(bb, 100) == bb, "Logo boyu tuşta saklanır");
                        }
                        {
                            var bas = new List<Sensorler.Deger>(); var diger = new List<Sensorler.Deger>();
                            SensorServis.Coz("#1\n/amdcpu/0/temperature/2\tCpu\tAMD Ryzen\tTemperature\tCore (Tctl/Tdie)\t61.4\n/lpc/nct/0/temperature/1\tSuperIO\tNuvoton\tTemperature\tSystem\t38\n/lpc/nct/0/fan/1\tSuperIO\tNuvoton\tFan\tCPU Fan\t812.4\n/gpu-nvidia/0/temperature/0\tGpuNvidia\tRTX\tTemperature\tGPU Core\t44\n/nvme/0/temperature/3\tStorage\tDisk A\tTemperature\tWarning Temperature\t80\n/nvme/0/temperature/0\tStorage\tDisk A\tTemperature\tComposite Temperature\t47\n/lpc/nct/0/voltage/0\tSuperIO\tNuvoton\tVoltage\tVcore\t1.234\n", bas, diger);
                            Func<string, string> tam = id => bas.Where(x => x.Id == id).Select(x => x.Tam).FirstOrDefault();
                            kontrol(tam("S:cpu:t") == "61°C" && tam("S:mb:t") == "38°C" && !bas.Concat(diger).Any(x => x.Tam.EndsWith("RPM")) && diger.All(x => x.Eski) && tam("S:gpu:t") == "44°C" && tam("S:/nvme/0/temperature/0") == "47°C" && tam("S:gpu:l") == "—" && diger.Count == 1 && diger[0].Tam == "1.23 V", "Okuyucunun sıcaklık satırları çözülür");
                            var b2 = new List<Sensorler.Deger>(); SensorServis.Coz("#1\n/lpc/n/0/temperature/0\tSuperIO\tNuvoton\tTemperature\tCPU Core\t46\n/lpc/n/0/temperature/1\tSuperIO\tNuvoton\tTemperature\tTemperature #1\t35\n", b2, new List<Sensorler.Deger>());
                            kontrol(b2.First(x => x.Id == "S:mb:t").Tam == "35°C", "Adsız anakart sıcaklığı Temperature #1'den okunur");
                            var ah = Sensorler.Renkli("D:acik", Color.FromArgb(255, 0, 16), "Süre; ~ ^ |");
                            var at = new TusAyar(); at.T["0,0"] = new VmixTus { Tur = "sensor", Gecis = "liste", Giris = ah + ";D:saat" };
                            var ag2 = Ayar.Coz(at.Satirlar()).Tus.Al("0,0"); var h2 = Sensorler.Ham(ag2);
                            kontrol(h2.Length == 2 && Sensorler.Etiket(h2[0]) == "Süre; ~ ^ |" && Sensorler.Sade(h2[0]) == "D:acik" && Sensorler.Renk(h2[0]).R == 255 && Sensorler.Etiket(h2[1]) == "", "Listede satıra verilen ad saklanır");
                            var agAd = Sensorler.Ag(new List<Sensorler.Kart> { new Sensorler.Kart { Id = "z", Ad = "Intel(R) Ethernet Controller I226-V", Baglanti = "Stüdyo Ağı", Ip = "10.0.0.9" } }, DateTime.UtcNow);
                            kontrol(agAd.First(x => x.Id == "D:net:z:ip").Ad == "Stüdyo Ağı IP", "Ağ kartı Windows'taki adıyla görünür");
                            var rt = new VmixTus { Tur = "sensor", Giris = Sensorler.Renkli("S:cpu:t", Color.FromArgb(255, 0, 16)) + ";" + Sensorler.Renkli("D:saat", Color.White) };
                            kontrol(rt.Giris == "S:cpu:t~FF0010;D:saat" && Sensorler.Idler(rt).SequenceEqual(new[] { "S:cpu:t", "D:saat" }) && Sensorler.Renk(Sensorler.Ham(rt)[0]).ToArgb() == Color.FromArgb(255, 0, 16).ToArgb() && Sensorler.Renk("D:saat") == Color.White, "Sensör değerinin rengi tuşta saklanır");
                            var kt = Sensorler.Ag(new List<Sensorler.Kart> { new Sensorler.Kart { Id = "x", Ad = "Kart 1", Ip = "10.0.0.5" }, new Sensorler.Kart { Id = "y", Ad = "Kart 2", Kapali = true } }, DateTime.UtcNow);
                            kontrol(kt.First(x => x.Id == "D:net:x:ip").Yazi == "10.0.0.5" && kt.Any(x => x.Id == "D:net:y:ip") && !kt.Any(x => x.Id == "D:net:y:dl"), "Her ağ kartının IP adresi listelenir");
                            var gx = new System.Xml.XmlDocument(); gx.LoadXml(SensorServis.GorevXml("C:\\A & B\\x.exe")); kontrol(gx.InnerText.Contains("A & B"), "Okuyucu görevi geçerli");
                        }
                        kontrol(Sensorler.Bul("D:saat") != null && Sensorler.Bul("D:saatk") != null && Sensorler.Bul("D:saatk").Yazi.Length == 5 && !Sensorler.Bul("D:saatk").Kutuda.Contains("(") && Sensorler.Bul("D:tarih") != null && (Path.DirectorySeparatorChar != '\\' || Sensorler.Bul("D:dolu").Yazi != "—"), "Saat, tarih ve RAM Windows'tan okunur");
                    }
                    Func<Action<Graphics>, Rectangle> alan = ciz => { using (var b = new Bitmap(256, 256)) { using (var g = Graphics.FromImage(b)) ciz(g); return TusLogo.SimgeAlani(b); } };
                    var cerceveli = alan(g => { using (var p = new Pen(Color.FromArgb(60, 128, 128, 128), 2)) g.DrawRectangle(p, 1, 1, 253, 253); g.FillRectangle(Brushes.Orange, 112, 112, 32, 32); });
                    var siyahZemin = alan(g => { g.Clear(Color.Black); g.FillRectangle(Brushes.Orange, 112, 112, 32, 32); });
                    var doluKare = alan(g => { g.Clear(Color.Blue); g.FillRectangle(Brushes.White, 100, 100, 56, 56); });
                    kontrol(cerceveli.Width == 32 && siyahZemin.Width == 32 && doluKare.Width == 256, "Ortada küçük kalan simge büyütülür, dolu simgeye dokunulmaz");
                    if (Path.DirectorySeparatorChar == '\\')
                    {
                        var klasor = Path.Combine(Path.GetTempPath(), "deck-simge-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(klasor);
                        var ico = Path.Combine(klasor, "oyun.ico"); var url = Path.Combine(klasor, "oyun.url");
                        using (var k = new Bitmap(32, 32))
                        {
                            using (var g = Graphics.FromImage(k)) g.Clear(Color.Orange);
                            using (var i = Icon.FromHandle(k.GetHicon())) using (var f = File.Create(ico)) i.Save(f);
                        }
                        File.WriteAllLines(url, new[] { "[InternetShortcut]", "URL=steam://rungameid/1", "IconFile=" + ico, "IconIndex=0" });
                        var sim = Sistem.Simge(url);
                        var dolan = sim == null ? Rectangle.Empty : TusLogo.SimgeAlani(sim);
                        kontrol(sim != null && dolan.Width >= sim.Width * 0.9f, "32 piksellik oyun simgesi tuşu doldurur (" + (sim == null ? "yok" : dolan.Width + "/" + sim.Width) + ")");
                        var kabuk = Uygulamalar.Simge(ico);
                        kontrol(kabuk == null || TusLogo.SimgeAlani(kabuk).Width >= 24, "Windows'un verdiği küçük simgenin alanı (" + (kabuk == null ? "yok" : TusLogo.SimgeAlani(kabuk).Width + "/" + kabuk.Width + ", köşe " + kabuk.GetPixel(2, 2)) + ")");
                        try { Directory.Delete(klasor, true); } catch { }
                    }
                    if (Path.DirectorySeparatorChar == '\\')
                    {
                        Func<string, string, string, string> kisayol = (ad, hedef, deger) =>
                        {
                            var yol = Path.Combine(gecici, ad + ".lnk");
                            var kabuk = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                            var k = kabuk.GetType().InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, kabuk, new object[] { yol });
                            k.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, k, new object[] { hedef });
                            k.GetType().InvokeMember("Arguments", System.Reflection.BindingFlags.SetProperty, null, k, new object[] { deger });
                            k.GetType().InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, k, null);
                            return yol;
                        };
                        var not = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "notepad.exe");
                        var a1 = Birakma.Tus(kisayol("Not Defteri", not, "")); var a2 = Birakma.Tus(kisayol("Parametreli", not, "/x"));
                        kontrol(a1.Gecis == "sprogram" && string.Equals(a1.Giris, not, StringComparison.OrdinalIgnoreCase) && a1.Yazi == "Not Defteri", "Bırakılan kısayol programı açar (" + a1.Giris + ")");
                        kontrol(a2.Gecis == "sprogram" && a2.Giris.StartsWith(Birakma.Klasor) && File.Exists(a2.Giris) && Sistem.Simge(a2.Giris) != null && Sistem.Simge(belge) != null, "Parametreli kısayolun kopyası saklanır, simgesi okunur");
                    }
                    Birakma.Klasor = eskiKlasor; try { Directory.Delete(gecici, true); } catch { }
                }
                if (Path.DirectorySeparatorChar == '\\')
                {
                    var kurulu = Uygulamalar.Oku(); int simgeli = kurulu.Take(15).Count(x => Sistem.Simge(Uygulamalar.Onek + x.Kimlik) != null);
                    kontrol(kurulu.Count > 5 && simgeli > 0, "Kurulu uygulamalar ve simgeleri okunur (" + kurulu.Count + " uygulama, ilk 15'te " + simgeli + " simge)");
                }
                var tcok = new Ayar(); tcok.Tus.SayfaSayisi(3); tcok.Tus.Sayfa = 1;
                tcok.Tus.T["0,0"] = new VmixTus { Tur = "sistem", Gecis = "skisayol", Giris = "I" }; tcok.Tus.T["0,1"] = new VmixTus { Tur = "sistem", Gecis = "skisayol", Giris = "O" }; tcok.Tus.T["1,1"] = new VmixTus { Tur = "sistem", Gecis = "skisayol", Giris = "B" };
                using (var iz = new TusIzgara { Al = () => tcok.Tus, Ayar = true })
                {
                    iz.Sec("0,0", Keys.None); iz.Sec("1,1", Keys.Shift); bool blok = iz.SeciliYerler().Count == 3;
                    iz.Sec("0,1", Keys.Control); bool tekTek = iz.SeciliYerler().SequenceEqual(new[] { "0,0", "1,1" });
                    iz.Kopyala(false); tcok.Tus.Sayfa = 2; iz.Secili = "0,0"; iz.Yapistir();
                    kontrol(blok && tekTek && tcok.Tus.T.Count == 2 && tcok.Tus.T["1,1"].Giris == "B" && tcok.Tus.T["0,0"] != tcok.Tus.Sayfalar[1]["0,0"], "Ctrl ve Shift ile seçilen tuşlar başka sayfaya aynı yerlere kopyalanır");
                    tcok.Tus.Sayfa = 1; iz.Sec("0,0", Keys.None); iz.Sec("1,1", Keys.Shift); iz.Kopyala(true); bool duruyor = tcok.Tus.T.Count == 3;
                    tcok.Tus.Sayfa = 2; iz.Sec("2,3", Keys.None); iz.Yapistir();
                    kontrol(duruyor && tcok.Tus.Sayfalar[1].Count == 0 && tcok.Tus.T.Count == 5 && tcok.Tus.T["2,3"].Giris == "I" && tcok.Tus.T["3,4"].Giris == "B", "Kesilen tuşlar tıklanan yere taşınır");
                    int soruldu = 0; iz.Onay = x => { soruldu++; return false; };
                    iz.Sec("0,0", Keys.None); iz.Kopyala(false); iz.Sec("2,3", Keys.None);
                    kontrol(!iz.Yapistir() && soruldu == 1 && tcok.Tus.T["2,3"].Giris == "I", "Dolu tuşun üstüne sormadan yazılmaz");
                    iz.Sec("5,7", Keys.None); iz.Sec("0,0", Keys.None); iz.Sec("1,1", Keys.Control); iz.Kopyala(false); iz.Sec("5,7", Keys.None); iz.Onay = null; iz.Yapistir();
                    kontrol(tcok.Tus.T["4,6"].Giris == "I" && tcok.Tus.T["5,7"].Giris == "B", "Kenarda yapıştırılan blok içeri kayar");
                }
                var tsure = VmixMotor.Coz("<vmix><transitions><transition number=\"2\" effect=\"Wipe\" duration=\"700\"/></transitions></vmix>");
                kontrol(VmixMotor.GecisSuresi(new VmixTus { Tur = "islev", Gecis = "wipe" }, tsure) == 700 && VmixMotor.GecisSuresi(new VmixTus { Tur = "islev", Gecis = "wipe", Sure = 300 }, tsure) == 300
                    && VmixMotor.GecisSuresi(new VmixTus { Tur = "islev", Gecis = "fade" }, tsure) == 1000 && VmixMotor.GecisSuresi(new VmixTus { Tur = "islev", Gecis = "cut" }, tsure) == 0, "Geçiş tuşunun süresi");
                var tko = VmixMotor.Coz("<vmix><inputs><input key=\"l-1\" number=\"3\" title=\"Logo\"/></inputs><overlays><overlay number=\"1\" preview=\"True\">3</overlay></overlays></vmix>");
                var kot = new VmixTus { Tur = "keyon", Gecis = "goster", No = 1, Giris = "l-1" };
                kontrol(tko.D["giris:l-1"].KatmanOn.Contains("1") && tko.D["giris:l-1"].Katman.Count == 0 && VmixMotor.TusSorgusu(kot, tko) == "?Function=PreviewOverlayInput1&Input=l-1", "Key ön izleme");
                var kya = VmixMotor.Coz("<vmix><inputs><input key=\"l-1\" number=\"3\" title=\"Logo\"/></inputs><overlays><overlay number=\"1\">3</overlay></overlays></vmix>");
                kontrol(VmixMotor.KeyYayinda(kot, kya) && !VmixMotor.KeyYayinda(kot, tko), "Yayındaki key'e ön izleme dokunmaz");
                var pt = new Ayar(); pt.Tus.T["0,0"] = new VmixTus { Tur = "panel", Gecis = "canli" };
                kontrol(Ayar.Coz(pt.Satirlar()).Tus.Al("0,0").Gecis == "canli", "Panel tuşu kaydedilir");
                var efk = new Ayar(); efk.Tus.EfektCikis = "Hoparlör (X)"; efk.Tus.EfektSes = 60; efk.Tus.T["0,0"] = new VmixTus { Tur = "efekt", Gecis = "cal", Giris = @"D:\a b\Gulme.mp3" };
                var ef2 = Ayar.Coz(efk.Satirlar()).Tus;
                kontrol(ef2.EfektCikis == "Hoparlör (X)" && ef2.EfektSes == 60 && ef2.Al("0,0").Giris == @"D:\a b\Gulme.mp3" && ef2.Al("0,0").Tur == "efekt", "Ses efekti tuşu kaydedilir");
                var vmA = new Ayar(); vmA.Tus.T["0,0"] = new VmixTus { Tur = "vm", Gecis = "dugme", No = 12, Sure = 1, Yazi = "AirPods" };
                var vmB = Ayar.Coz(vmA.Satirlar()).Tus.Al("0,0");
                kontrol(vmB != null && vmB.Tur == "vm" && vmB.No == 12 && vmB.Sure == 1 && vmB.Yazi == "AirPods", "Voicemeeter tuşu kaydedilir");
                var mb = Voicemeeter.Coz("<VBAudioVoicemeeterMacroButtonMap><MacroButton index='2' type='1' ><MB_Name></MB_Name><MB_Bmpfilename>D:\\i\\airpods-yesil.png</MB_Bmpfilename><MB_Bmpfilename_on>D:\\i\\airpods-kirmizi.png</MB_Bmpfilename_on><MB_OnRequest>x = \"A & B\";</MB_OnRequest></MacroButton><MacroButton index='9' type='1' ><MB_Name></MB_Name><MB_OnRequest></MB_OnRequest></MacroButton>");
                kontrol(mb.Count == 1 && mb[0].No == 2 && mb[0].Ad == "airpods" && mb[0].ResimAcik.EndsWith("airpods-kirmizi.png"), "Voicemeeter düğme dosyası okunur (ad, resimler)");
                var pnA = new Ayar(); pnA.Tus.T["0,0"] = new VmixTus { Tur = "panel", Gecis = "hazir", Giris = "Pazar akşamı" }; pnA.Tus.T["0,1"] = new VmixTus { Tur = "panel", Gecis = "aboneoynat" };
                var pnB = Ayar.Coz(pnA.Satirlar()).Tus;
                kontrol(pnB.Al("0,0").Giris == "Pazar akşamı" && pnB.Al("0,1").Gecis == "aboneoynat" && VmixMotor.BasiliIster(pnB.Al("0,0")) && !VmixMotor.BasiliIster(pnB.Al("0,1"))
                    && PanelTus.Kimlikler.All(k => VmixMotor.Ekler.Any(g => g[0] == "panel" && g[1] == k)) && VmixMotor.Ekler.Select(g => g[1]).Distinct().Count() == VmixMotor.Ekler.Length, "Panel tuşları: hazır ayar basılı tutulur, kimlikler tek");
                var yA = new Ayar(); yA.Tus.T["0,0"] = new VmixTus { Tur = "ses", Gecis = "ackapat", Giris = "b-2;a-1", Ad = "Deniz" + VmixMotor.AdAyraci + "Logo" }; yA.Tus.T["0,1"] = new VmixTus { Tur = "altyazi", Gecis = "ca_dil", Giris = "tr", Ad = "Türkçe" }; yA.Tus.T["0,2"] = new VmixTus { Tur = "cihaz", Gecis = "cgiris", Giris = "{0.0.1.00000000}.{x}", Ad = "Mikrofon (Brio)", Sure = 2 };
                var yB = Ayar.Coz(yA.Satirlar()).Tus;
                var yD = VmixMotor.Coz("<vmix><inputs><input key=\"b-2\" number=\"1\" title=\"Deniz\" volume=\"100\" muted=\"False\"/></inputs></vmix>");
                kontrol(yB.Al("0,0").Giris == "b-2;a-1" && yB.Al("0,0").Ad.Split(VmixMotor.AdAyraci).Length == 2 && yB.Al("0,1").Gecis == "ca_dil" && yB.Al("0,1").Giris == "tr" && yB.Al("0,2").Sure == 2 && yB.Al("0,2").Gecis == "cgiris"
                    && SesCihazi.Kisa(yB.Al("0,2").Ad) == "Brio" && VmixMotor.MikSorgulari(yB.Al("0,0"), yD).SequenceEqual(new[] { "?Function=AudioOff&Input=b-2" }), "Mikrofon, Canlı Altyazı ve ses cihazı tuşları");
                var syA = new Ayar(); syA.Tus.SayfaSayisi(3); syA.Tus.T["0,0"] = new VmixTus { Tur = "sayfa", Gecis = "sayfagit", No = 12 };
                var syB = Ayar.Coz(syA.Satirlar()).Tus.Al("0,0");
                kontrol(VmixMotor.Ekler.Count(g => g[0] == "sayfa") == 4, "Sayfa tuşu işlevleri");
                kontrol(syB != null && syB.Tur == "sayfa" && syB.No == 12 && syB.Gecis == "sayfagit", "Sayfa tuşu kaydedilir");
                var ikA = new Ayar(); ikA.Tus.SayfaSayisi(3); ikA.Tus.Sayfa = 1;
                ikA.Tus.T["0,0"] = new VmixTus { Tur = "sistem", Gecis = "sweb", Giris = "a", Ikinci = new VmixTus { Tur = "sayfa", Gecis = "sayfagit", No = 3 } };
                ikA.Tus.T["0,1"] = new VmixTus { Tur = "cihaz", Gecis = "ccikis", Ikinci = new VmixTus { Tur = "sayfa", Gecis = "sayfaileri" } };
                var ikB = Ayar.Coz(ikA.Satirlar()).Tus; ikB.Sayfa = 1; var ikiTus = ikB.Al("0,0"); var ikiKopya = ikiTus.Kopya(); ikiKopya.Ikinci.No = 1;
                kontrol(ikiTus.Giris == "a" && ikiTus.Ikinci != null && ikiTus.Ikinci.Tur == "sayfa" && ikiTus.Ikinci.No == 3 && ikiTus.Ikinci.Ikinci == null && VmixMotor.Ikincisi(ikiTus) == ikiTus.Ikinci, "İkinci görev kaydedilir ve kopyalanır");
                ikB.SayfaTasi(2, 1); ikB.Sayfa = 2;
                kontrol(ikB.Al("0,0").Ikinci.No == 2, "İkinci görevdeki sayfa numarası sayfa taşınınca güncellenir");
                kontrol(VmixMotor.Ikincisi(ikB.Al("0,1")) != null && !VmixMotor.IkinciOlur(new VmixTus { Tur = "komut", Gecis = "kayit" }) && !VmixMotor.IkinciOlur(new VmixTus())
                    && !TusAyar.Sigar(new VmixTus { Tur = "sayfa", Ikinci = new VmixTus { Tur = "ha" } }, false) && TusAyar.Sigar(new VmixTus { Tur = "ha", Ikinci = new VmixTus { Tur = "sayfa" } }, true), "İkinci görevin verilemeyeceği tuşlar");
                var skA = new Ayar(); skA.Tus.SayfaSayisi(3); skA.Tus.Bilgi(2).Kisayol = "Ctrl+D3"; var skB = Ayar.Coz(skA.Satirlar()).Tus; skB.SayfaTasi(2, 1);
                kontrol(skB.Bilgi(1).Kisayol == "Ctrl+D3" && skB.Bilgi(2).Kisayol == "", "Sayfa kısayolu kaydedilir, sayfayla birlikte taşınır");
                var koA = new Ayar(); koA.Tus.KapaliYer = 4; kontrol(Ayar.Coz(koA.Satirlar()).Tus.KapaliYer == 4, "Kapalıyken alt köşe kaydedilir");
                var tekAd = "TechnoscopeDeck.Sinama." + Guid.NewGuid().ToString("N"); kontrol(AnaForm.TekKopyaAl(tekAd) && !AnaForm.TekKopyaAl(tekAd), "İkinci kopya anlaşılır");
                kontrol(TusPencere.MonitoreTasi(new Point(100, 50), new Rectangle(0, 0, 1920, 1040), new Rectangle(1920, 0, 1280, 984), new Size(400, 300)) == new Point(2020, 50)
                    && TusPencere.MonitoreTasi(new Point(1500, 700), new Rectangle(0, 0, 1920, 1040), new Rectangle(-1280, 0, 1280, 984), new Size(400, 300)) == new Point(-400, 684), "Tuş penceresi taşındığı monitörde kalır");
                var siA = new Ayar(); siA.Tus.T["0,0"] = new VmixTus { Tur = "sistem", Gecis = "smetin", Giris = "a|b\r\nİyi %20" }; siA.Tus.T["0,1"] = new VmixTus { Tur = "sistem", Gecis = "skisayol", Giris = "Ctrl+Shift+S" };
                var siB = Ayar.Coz(siA.Satirlar()).Tus;
                kontrol(siB.Al("0,0").Giris == "a|b\r\nİyi %20" && Sistem.Kodlar(siB.Al("0,1").Giris).SequenceEqual(new[] { 0x11, 0x10, (int)Keys.S }) && Sistem.Kodlar("Ctrl").Count == 0 && Sistem.Adres("technoscope.tv") == "https://technoscope.tv"
                    && Sistem.Liste.All(x => VmixMotor.Ekler.Any(g => g[0] == "sistem" && g[1] == x[0])), "Sistem tuşları kaydedilir, kısayol ve adres çözülür");
                var pe = new Rectangle(100, 0, 1200, 900);
                kontrol(PencereYeri.Alan("wsag", pe, "") == new Rectangle(700, 0, 600, 900) && PencereYeri.Alan("wortay13", pe, "") == new Rectangle(100, 300, 1200, 300)
                    && PencereYeri.Alan("wozel", pe, "DISPLAY2;10,20,300,200") == new Rectangle(110, 20, 300, 200) && PencereYeri.EkranNo("\\\\.\\DISPLAY3") == 3 && PencereYeri.Alan("wozel", pe, "DISPLAY2").IsEmpty, "Pencere konumu tuşları yeri hesaplar");
                var sdm = new MemoryStream();
                using (var zip = new ZipArchive(sdm, ZipArchiveMode.Create, true))
                {
                    Action<string, string> koy = (ad, metin) => { using (var w = new StreamWriter(zip.CreateEntry(ad).Open())) w.Write(metin); };
                    koy("Profiles/P.sdProfile/manifest.json", "{\"Device\":{\"Model\":\"UI Stream Deck\"},\"Pages\":{\"Pages\":[\"aa\",\"bb\"]}}");
                    koy("Profiles/P.sdProfile/Profiles/AA/manifest.json", "{\"Controllers\":[{\"Type\":\"Keypad\",\"Actions\":{\"0,0\":{\"UUID\":\"com.elgato.streamdeck.profile.openchild\",\"Settings\":{\"ProfileUUID\":\"cc\"}},\"1,0\":{\"UUID\":\"com.elgato.streamdeck.system.hotkey\",\"Settings\":{\"Hotkeys\":[{\"KeyModifiers\":9,\"VKeyCode\":83},{\"KeyModifiers\":0,\"VKeyCode\":-1}]}}}}]}");
                    koy("Profiles/P.sdProfile/Profiles/BB/manifest.json", "{\"Controllers\":[{\"Type\":\"Keypad\",\"Actions\":{\"0,0\":{\"UUID\":\"com.elgato.streamdeck.page.goto\",\"Settings\":{\"PageIndex\":1}}}}]}");
                    koy("Profiles/P.sdProfile/Profiles/CC/manifest.json", "{\"Controllers\":[{\"Type\":\"Keypad\",\"Actions\":{\"0,0\":{\"UUID\":\"com.elgato.streamdeck.profile.backtoparent\",\"Settings\":{}}}}]}");
                }
                sdm.Position = 0; var sdt = StreamDeckYedek.Oku(sdm)[0];
                kontrol(sdt.Butun != null && sdt.Butun.Count == 3 && sdt.Butun[0].Tuslar["0,0"].No == 3 && sdt.Butun[0].Tuslar["0,1"].Giris == "Shift+Win+S" && sdt.Butun[1].Tuslar["0,0"].No == 1 && sdt.Butun[2].Tuslar["0,0"].No == 1, "Stream Deck yedeğinin bütün sayfaları ve klasörleri sırasıyla alınır");
                var pkd = Path.Combine(Path.GetTempPath(), "tpanel-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(pkd);
                var pses = Path.Combine(pkd, "gulme.mp3"); File.WriteAllText(pses, "x");
                var pkA = new Ayar(); pkA.Tus.T["0,0"] = new VmixTus { Tur = "efekt", Gecis = "cal", Giris = pses }; pkA.Tus.T["0,1"] = new VmixTus { Tur = "sistem", Gecis = "smetin", Giris = "a|b\nc" };
                TusPaket.Yaz(pkA.Tus, Path.Combine(pkd, "a.tpanel")); File.Delete(pses);
                var pb = TusPaket.Oku(Path.Combine(pkd, "a.tpanel"), Path.Combine(pkd, "acik"));
                kontrol(File.Exists(pb.Al("0,0").Giris) && pb.Al("0,0").Giris != pses && pb.Al("0,1").Giris == "a|b\nc" && pkA.Tus.Al("0,0").Giris == pses, "Panel yedeği dosyalarıyla birlikte alınır ve açılır");
                try { Directory.Delete(pkd, true); } catch { }
                var hal = CanliAltyazi.Coz("{\"surum\":1,\"calisiyor\":true,\"kaynak\":\"giris\",\"dil\":{\"kod\":\"tr\",\"ad\":\"Türkçe\"},\"diller\":[{\"kod\":\"tr\",\"ad\":\"Türkçe\"}],\"kayitlar\":[\"Ders\"]}");
                kontrol(hal.Calisiyor && !hal.Serit && hal.Kaynak == "giris" && hal.DilAd == "Türkçe" && hal.Diller.Count == 1 && hal.Kayitlar[0] == "Ders", "Canlı Altyazı durumu okunur");
                var sfA = new Ayar(); sfA.Tus.T["0,0"] = new VmixTus { Tur = "onizle" }; sfA.Tus.SayfaSayisi(3); sfA.Tus.Sayfa = 2; sfA.Tus.T["0,0"] = new VmixTus { Tur = "vm", Gecis = "dugme", No = 3, Yazi = "AKG" };
                var sfB = Ayar.Coz(sfA.Satirlar()).Tus;
                                var ssA = new TusAyar(); ssA.SayfaSayisi(3); ssA.Sayfa = 1; ssA.Ses.Add("a");
                var ssB = new Ayar(); foreach (var x in ssA.Satirlar()) { var p = x.Split(new[] { '|' }, 3); ssB.Tus.Oku(p[1], p[2]); }
                var ssC = new TusAyar(); ssC.Oku("sayfaSayisi", "3"); ssC.Oku("s1.k0,0", "onizle|1|cut|0|2||"); ssC.Oku("ses", "master"); ssC.Sayfa = 1; var ssV = ssC.Ses.Contains("master"); ssC.Sayfa = 0;
                ssB.Tus.Sayfa = 1; var ssD = ssB.Tus.Ses.Contains("a"); ssB.Tus.Sayfa = 0;
                kontrol(ssD && ssB.Tus.Ses.Count == 0 && ssV && ssC.Ses.Count == 0, "Ses çubukları sayfaya özel; eski ayar vMix sayfasına geçer");
                var ssS = new TusAyar(); ssS.SayfaSayisi(3); ssS.Sayfalar[0]["0,0"] = new VmixTus { Tur = "sayfa", Gecis = "sayfagit", No = 3 }; ssS.Sayfa = 1; ssS.SayfaSil();
                kontrol(ssS.Sayfalar.Count == 2 && ssS.Sayfalar[0]["0,0"].No == 2, "Sayfa silinince sayfa tuşlarının numarası kayar");
                ssS.Sayfa = 0; ssS.SayfaSil(); kontrol(ssS.Sayfalar.Count == 2, "1. sayfa silinmez");
                var vsA = new Ayar(); vsA.Tus.SayfaSayisi(3); vsA.Tus.Sayfa = 2; vsA.Tus.Ses = new HashSet<string> { "a" };
                vsA.Tus.Sayfalar[0]["0,0"] = new VmixTus { Tur = "sayfa", Gecis = "sayfagit", No = 3 }; vsA.Tus.Sayfalar[1]["0,0"] = new VmixTus { Tur = "sayfa", Gecis = "sayfagit", No = 1 };
                vsA.Tus.Sayfalar[2]["0,0"] = new VmixTus { Tur = "onizle" }; vsA.Tus.VmixSabitle();
                kontrol(vsA.Tus.Sayfa == 0 && vsA.Tus.Al("0,0").Tur == "onizle" && vsA.Tus.Ses.Contains("a") && vsA.Tus.Sayfalar[1]["0,0"].No == 1 && vsA.Tus.Sayfalar[2]["0,0"].No == 2, "vMix sayfası 1'e alınır, sayfa tuşları aynı sayfaya gider");
                var vsB = Ayar.Coz(vsA.Satirlar()).Tus; vsB.Sayfalar[0].Clear(); vsB.Sayfalar[2]["1,1"] = new VmixTus { Tur = "yayin" }; vsB.VmixSabitle();
                var adA = new Ayar(); adA.Tus.SayfaSayisi(4); adA.Tus.Bilgi(1).Ad = "Reaper | ses"; adA.Tus.Bilgi(1).Program = @"C:\x\reaper.exe"; adA.Tus.Bilgi(3).Program = SayfaProgram.Panel; adA.Tus.Sayfa = 2; adA.Tus.SayfaSil();
                var adB = Ayar.Coz(adA.Satirlar()).Tus;
                kontrol(adB.SayfaAdlari().SequenceEqual(new[] { "vMix", "Reaper | ses", "3" }) && adB.Bilgi(1).Program == @"C:\x\reaper.exe" && adB.Bilgi(2).Program == SayfaProgram.Panel, "Sayfa adı ve programı kaydedilir, sayfayla taşınır");
                float yrPx; var yr = SayfaNumaralari.Yerler(new[] { "vMix", "vMix Panel", "Reaper", "4" }, 0, 0, 27, 3, 150, out yrPx);
                kontrol(yr.Count == 4 && yr[3].Right <= 150 && yr[1].Width >= yr[0].Width, "Sayfa adları yere sığar");
                var spd = Path.Combine(Path.GetTempPath(), "deck-surum-test"); Directory.CreateDirectory(spd);
                foreach (var x in new[] { "P_v6.9.exe", "P_v6.44.exe", "Q_v9.0.exe" }) File.WriteAllText(Path.Combine(spd, x), "");
                kontrol(Path.GetFileName(SayfaProgram.EnYeni(Path.Combine(spd, "P_v6.1.exe"))) == "P_v6.44.exe" && SayfaProgram.EnYeni(Path.Combine(spd, "yok.exe")) == null && SayfaProgram.Ad(@"C:\a\P_v6.1.exe") == "P", "Bağlı programın en yeni sürümü bulunur");
                using (var kendi = Process.GetCurrentProcess()) kontrol(SayfaProgram.Calisiyor(@"C:\x\" + kendi.ProcessName + ".exe") && !SayfaProgram.Calisiyor(@"C:\x\olmayan-program.exe"), "Bağlı programın açık olduğu anlaşılır");
                Tema.Koyu = true; var rk = Ayar.Coz(new[] { "T|cerceveRenk|#1E1E1E" }).Tus; var rk2 = Ayar.Coz(new[] { "T|cerceveRenk|#102030" }).Tus; var koyuZ = rk.Zemin; Tema.Koyu = false;
                kontrol(koyuZ == "#1E1E1E" && rk.Zemin == TusAyar.TemaZemini && rk.Zemin != koyuZ && Ayar.Coz(rk2.Satirlar()).Tus.Zemin == "#102030", "Tuş penceresi temaya uyar, elle seçilen renk kalır");
                { var av = Ayar.Coz(new[] { "T|cerceve|0" }).Tus; var av2 = Ayar.Coz(new TusAyar { Cerceve = false, ArkaPlan = true, ArkaOpaklik = 40, Dugmeler = false, AdlarGizli = true, Kisayol = "Ctrl+F1" }.Satirlar()).Tus;
                  kontrol(!av.Cerceve && !av.ArkaPlan && !av2.Cerceve && av2.ArkaPlan && av2.ArkaOpaklik == 40 && !av2.Dugmeler && av.Dugmeler && av2.AdlarGizli && !av.AdlarGizli && av2.Kisayol == "Ctrl+F1" && av.Kisa[0] == "Alt+D1" && av.Kisayol == "Alt+D7" && Ayar.Coz(new[] { "T|kisayol|Ctrl+Q", "T|kisa3|" }).Tus.Kisayol == "Alt+D7" && Ayar.Coz(new[] { "T|kisa3|" }).Tus.Kisa[3] == "" && av.Kisa.All(k => { int km, kt; return TusPencereAyar.KisayolCoz(k, out km, out kt); }), "Çerçeve ve arka plan ayrı kaydedilir, eski ayar korunur"); }
                kontrol(Sistem.YalnizLogo(new VmixTus { Tur = "sistem", Gecis = "slogo" }) && !Sistem.YalnizLogo(new VmixTus { Tur = "sistem", Gecis = "sprogram" }) && !Sistem.YalnizLogo(new VmixTus { Tur = "sistem", Gecis = "wsol" }) && !Sistem.YalnizLogo(null), "Yalnız logo tuşu basılmaz");
                { var gs = new TusAyar { Sutun = 4, Satir = 7, BosGizle = true }; gs.T["0,1"] = new VmixTus { Tur = "sayfa" }; gs.T["6,0"] = new VmixTus { Tur = "sayfa" };
                  kontrol(TusIzgara.GorunenSatirlar(gs, false).SequenceEqual(new[] { 0, 6 }) && TusIzgara.GorunenSatirlar(gs, true).Count == 7, "Tuş penceresi boş satırları atlar, sayfaya göre kısalır"); }
                kontrol(TusLogo.Hazir.All(h => TusLogo.Al(h[0]) != null) && TusLogo.Hazir.Select(h => h[0]).Distinct().Count() == TusLogo.Hazir.Length && TusLogo.Al("@ik-msol").Width > TusLogo.Al("@ik-msol").Height * 2, "Hazır logoların hepsi açılıyor");
                kontrol(Enumerable.Range(0, LogoSec.KlasorSayisi).SelectMany(LogoSec.Icindekiler).Select(h => h[0]).SequenceEqual(TusLogo.Hazir.Select(h => h[0])) && Enumerable.Range(0, LogoSec.KlasorSayisi).All(i => LogoSec.Icindekiler(i).Count > 0 && LogoSec.Icindekiler(i).Count <= 16), "Logo klasörleri bütün hazır logoları gösterir");
                {
                    var st = new TusAyar(); st.SayfaSayisi(4); st.Bilgi(3).Ad = "SES"; st.Sayfa = 3; st.Sayfalar[3]["0,0"] = new VmixTus { Tur = "ses" }; st.Sayfalar[0]["0,0"] = new VmixTus { Tur = "sayfa", Gecis = "sayfagit", No = 4 }; st.Sayfalar[0]["0,1"] = new VmixTus { Tur = "sayfa", Gecis = "sayfagit", No = 2 };
                    var ilk = st.Sayfalar[0]; st.SayfaTasi(3, 1); bool tasindi = st.SayfaAdi(1) == "SES" && st.Sayfa == 1 && st.Sayfalar[1].ContainsKey("0,0") && ilk["0,0"].No == 2 && ilk["0,1"].No == 3;
                    st.SayfaTasi(0, 2); st.SayfaTasi(2, 0); kontrol(tasindi && st.Sayfalar[0] == ilk && st.SayfaAdi(2) == "SES", "Sayfa taşınır, vMix sayfası 1. sırada kalır");
                }
                {
                    var kt = new TusAyar { Sutun = 8, Satir = 3 }; Func<string, VmixTus> okTus = g => new VmixTus { Tur = "sayfa", Gecis = g };
                    kt.T["2,0"] = new VmixTus { Tur = "key" }; kt.T["2,5"] = new VmixTus { Tur = "komut" }; kt.T["2,6"] = okTus("sayfageri"); kt.T["2,7"] = okTus("sayfaileri");
                    Func<string, string> ne = y => kt.Al(y) == null ? "" : kt.Al(y).Tur == "sayfa" ? kt.Al(y).Gecis : kt.Al(y).Tur;
                    kt.SutunDegistir(10); bool buyudu = ne("2,8") == "sayfageri" && ne("2,9") == "sayfaileri" && ne("2,6") == "" && ne("2,7") == "" && ne("2,0") == "key" && ne("2,5") == "komut";
                    kt.SatirDegistir(5); buyudu &= ne("4,8") == "sayfageri" && ne("4,9") == "sayfaileri" && ne("2,9") == "" && ne("2,0") == "key";
                    kt.SatirDegistir(3); kt.SutunDegistir(7); bool kuculdu = ne("2,5") == "sayfageri" && ne("2,6") == "sayfaileri" && kt.T.Values.Any(x => x.Tur == "komut");
                    kt.SutunDegistir(1); kt.SutunDegistir(8); kontrol(buyudu && kuculdu && ne("2,5") == "komut" && ne("2,6") == "sayfageri" && ne("2,7") == "sayfaileri" && kt.T.Count == 4, "Sayfa okları sütun / satır değişince kenarda kalır");
                }
                kontrol(vsB.Sayfalar[2].ContainsKey("1,1"), "Sabitlendikten sonra sayfa sırası değişmez");
                kontrol(sfB.Sayfalar.Count == 3 && sfB.Sayfa == 2 && sfB.Al("0,0").Yazi == "AKG" && sfB.Sayfalar[0]["0,0"].Tur == "onizle", "Tuş sayfaları kaydedilir");
                var tw = new Ayar(); tw.Tus.T["0,0"] = new VmixTus { Tur = "komut", Gecis = "stream" }; tw.Tus.T["0,1"] = new VmixTus { Tur = "video", Gecis = "dongu", Giris = "v-1" };
                var tx = Ayar.Coz(tw.Satirlar()).Tus;
                kontrol(tx.Al("0,0").Gecis == "stream" && tx.Al("0,1").Tur == "video" && tx.Al("0,1").Gecis == "dongu", "Yeni tuş türleri kaydedilip okunur");

                var ts = VmixMotor.Coz("<vmix><inputs><input key=\"a-1\" number=\"1\" type=\"Image\" title=\"Logo.png\"/><input key=\"b-2\" number=\"2\" type=\"VideoCall\" title=\"Deniz Call 4135686839\" callPassword=\"4135686839\" volume=\"6.25\" gainDb=\"3\" muted=\"True\"/><input key=\"c-3\" number=\"3\" type=\"Image\" title=\"Aynı\"/><input key=\"d-4\" number=\"4\" type=\"Image\" title=\"Aynı\"/></inputs><overlays><overlay number=\"7\">1</overlay></overlays><preview>2</preview><active>1</active><transitions><transition number=\"2\" effect=\"Zoom\" duration=\"300\"/></transitions><audio><master volume=\"100\" muted=\"False\"/></audio></vmix>");
                kontrol(ts.D["giris:b-2"].Yuzde == 50 && ts.D["giris:b-2"].Gain == 3 && ts.D["giris:b-2"].Sessiz && ts.D["giris:b-2"].Onizlemede && ts.D["giris:a-1"].Yayinda && ts.D["giris:a-1"].Yuzde == -1 && ts.D["giris:a-1"].Katman.Contains("7") && ts.D["master"].Yuzde == 100, "vMix durumu okunur");
                bool tbir; kontrol(VmixMotor.Bul(ts, "eski", "Deniz Call 111222333", false, out tbir) == "giris:b-2" && VmixMotor.Bul(ts, "eski", "Aynı", false, out tbir) == null && tbir, "Giriş yeniden eklenince isminden bulunur, aynı isimde iki giriş varsa seçilmez");
                kontrol(VmixMotor.TusSorgusu(new VmixTus { Tur = "onizle", Giris = "yok", Ad = "Aynı" }, ts) == null && VmixMotor.TusSorgusu(new VmixTus { Tur = "key", No = 7, Giris = "a-1" }, ts) == "?Function=OverlayInput7&Input=a-1" && VmixMotor.TusSorgusu(new VmixTus { Tur = "yayin", Giris = "a-1" }, ts) == "?Function=CutDirect&Input=a-1"
                    && VmixMotor.TusSorgusu(tf, ts) == "?Function=Fade&Duration=750" && VmixMotor.TusSorgusu(new VmixTus { Tur = "islev", Gecis = "zoom" }, ts) == "?Function=Transition2" && VmixMotor.TusSorgusu(new VmixTus { Tur = "islev", Gecis = "wipe" }, ts) == "?Function=Wipe&Duration=1000", "vMix tuş komutları");
                kontrol(VmixMotor.SesSorgusu("a", false, 40) == "?Function=SetBusAVolume&Value=40" && VmixMotor.SesSorgusu("master", true, 6) == "?Function=SetMasterGain&Value=6" && VmixMotor.SesSorgusu("giris:b-2", false, 5) == "?Function=SetVolume&Value=5&Input=b-2", "vMix ses komutları");
                var dv = new MemoryStream();
                using (var zip = new ZipArchive(dv, ZipArchiveMode.Create, true))
                {
                    Action<string, string> koy = (ad, metin) => { using (var w = new StreamWriter(zip.CreateEntry(ad).Open())) w.Write(metin); };
                    koy("Profiles/P.sdProfile/manifest.json", "{\"Device\":{\"Model\":\"UI Stream Deck\"}}");
                    koy("Profiles/P.sdProfile/Profiles/AA/manifest.json", "{\"Controllers\":[{\"Type\":\"Keypad\",\"Actions\":{\"0,0\":{\"UUID\":\"com.kamil.davinci.ripple\",\"Settings\":{}},\"1,0\":{\"UUID\":\"com.kamil.davinci.prevcut\",\"Settings\":{}}}}]}");
                }
                dv.Position = 0; var dvt = StreamDeckYedek.Oku(dv)[0].Tuslar.Values.ToList();
                kontrol(dvt.Count == 2 && dvt.All(x => x.Tur == "sistem" && x.Gecis == "skisayol" && Sistem.Kodlar(x.Giris).Count > 0), "DaVinci tuşları kısayola çevrilir");
                {
                    var ac = new MemoryStream(); var adlar = new[] { "osnap", "grid", "snap", "otrack", "copybase", "paste", "escape", "enter", "trim", "extend", "explode" };
                    using (var zip = new ZipArchive(ac, ZipArchiveMode.Create, true))
                    {
                        Action<string, string> koy = (ad, metin) => { using (var w = new StreamWriter(zip.CreateEntry(ad).Open())) w.Write(metin); };
                        koy("Profiles/P.sdProfile/manifest.json", "{\"Device\":{\"Model\":\"UI Stream Deck\"}}");
                        koy("Profiles/P.sdProfile/Profiles/AA/manifest.json", "{\"Controllers\":[{\"Type\":\"Keypad\",\"Actions\":{" + string.Join(",", adlar.Select((x, i) => "\"" + i % 8 + "," + i / 8 + "\":{\"UUID\":\"com.kamil.autocad." + x + "\",\"Settings\":{}}")) + "}}]}");
                    }
                    ac.Position = 0; var act = StreamDeckYedek.Oku(ac)[0].Tuslar.Values.ToList();
                    kontrol(act.Count == adlar.Length && act.All(x => x.Tur == "sistem" && (x.Gecis == "smetin" ? x.Giris.EndsWith("\n") : Sistem.Kodlar(x.Giris).Count > 0)) && act.Any(x => x.Yazi == "SNAP" && Sistem.Kodlar(x.Giris).SequenceEqual(new[] { 0x78 })), "AutoCAD tuşları yedekten alınır");
                }
                kontrol(AdCeviri.Cevir("SES GİRİŞ ÇIKIŞ", 0, 1) == "AUDIO IN OUT" && AdCeviri.Cevir("SES GİRİŞ ÇIKIŞ", 0, 2) == "AUDIO EIN AUS" && AdCeviri.Cevir("Audio In", 1, 0) == "Ses Giriş" && AdCeviri.Cevir("REAPER Müzik", 0, 2) == "REAPER Musik" && AdCeviri.Cevir("CAD", 0, 1) == "CAD", "Sayfa adları dile göre çevrilir, özel adlar kalır");
                kontrol(!TusAyar.Turler(false).Any(x => x == "onizle" || x == "yayin" || x == "islev" || x == "panel" || x == "efekt" || x == "vm" || x == "altyazi") && !TusAyar.Turler(true).Contains("cihaz") && TusAyar.Turler(true).Contains("sistem") && TusAyar.Turler(true).Contains("vm") && TusAyar.Turler(true).Contains("altyazi"), "vMix tuş türleri yalnız vMix sayfasında");
                {
                    var cs = new Ayar(); cs.Tus.SayfaSayisi(4); cs.Tus.Sayfa = 1; bool once = cs.Tus.SesSayfasi; cs.Tus.Bilgi(3).Ad = "SES GİRİŞ"; cs.Tus.Bilgi(3).AdDil = 2;
                    cs.Tus.Cihazlar = new List<TusAyar.CihazSesi> { new TusAyar.CihazSesi { Giris = true, Id = "{0.0.1}.{x}", Ad = "Mikrofon (Brio 500)" } };
                    var co = Ayar.Coz(cs.Satirlar()).Tus; bool sonra = co.SesSayfasi && co.Cihazlar.Count == 1 && co.Cihazlar[0].Giris && co.Cihazlar[0].Anahtar == "pc:i:{0.0.1}.{x}" && co.Bilgi(3).AdDil == 2;
                    co.Sayfa = 2; bool obur = co.SesSayfasi; co.Sayfa = 3; kontrol(!once && sonra && !obur && co.SesSayfasi, "Bilgisayar sesleri yalnız ses sayfasında, seçim kaydedilir");
                    kontrol(SesCihazi.Canli.DuzeyOrani(1) == 1 && SesCihazi.Canli.DuzeyOrani(0) == 0 && Math.Abs(SesCihazi.Canli.DuzeyOrani(0.0316f) - 0.5f) < 0.02f, "Ses düzeyi ölçeği");
                }
                kontrol(TusLogo.KapakYeri(new Size(200, 150), false, new RectangleF(0, 0, 100, 100)).Height == 100 && TusLogo.KapakYeri(new Size(200, 150), true, new RectangleF(0, 0, 100, 100)).Width == 100 && TusLogo.Kaplar("@vm-pgm") && !TusLogo.Kaplar("@youtube"), "Kendi resmi tuşu kaplar");
                // v1.8 logo kitaplığı
                {
                    foreach (var kod in new[] { "tr", "en", "de" })
                    {
                        var md = Kilavuz.Md(kod) ?? ""; var h = Kilavuz.Html(md);
                        kontrol(h.Contains("<h2 id=\"pencere\">") && h.Contains("<table>") && Regex.Matches(h, "<h2 ").Count == Regex.Matches(Kilavuz.Html(Kilavuz.Md("tr") ?? ""), "<h2 ").Count, "Kılavuz açılır (" + kod + ")");
                    }
                    kontrol(LogoKitap.SozlukBoyu > 500, "Arama sözlüğü açılır");
                    var gk = LogoKitap.GomuluKaynaklar(); var go = gk.SelectMany(x => x.Ogeler).ToList(); int bozuk = go.Where((x, i) => i % 7 == 0).Count(x => { try { using (var b = LogoKitap.Ciz(x.Id)) return b == null || b.Width < 100; } catch { return true; } });
                    kontrol(go.Count > 4000 && gk.Count > 20 && bozuk == 0 && go.Select(x => x.Id).Distinct().Count() == go.Count, "Gömülü ikonlar açılır (" + go.Count + " ikon, " + gk.Count + " kategori)");
                    kontrol(TusLogo.Kaplar("@kp-cal-mavi") && !TusLogo.TekRenk("@kp-cal-mavi") && TusLogo.Al("@kp-yok") == null && LogoKitap.Ad("@kp-cal-mavi") == "Çal", "Gömülü ikon tuşu kaplar");
                    var gi = LogoKitap.Ara(go, "ileri geri tuş", "Şeffaf", 40).Select(x => x.Id).ToList(); kontrol(gi.Any(x => x.StartsWith("@kp-ileri-sar")) && gi.Any(x => x.StartsWith("@kp-geri-sar")) && gi.All(x => x.Contains("seffaf")), "Gömülü ikonlarda \"ileri geri\" araması");
                    Func<string, string, LogoKitap.Oge> oge = (a, e) => new LogoKitap.Oge(LogoKitap.Paket, a, a, e);
                    var tum = new List<LogoKitap.Oge> { oge("Çal", "play,çal,oynat"), oge("Sonraki", "next,sonraki"), oge("Önceki", "previous,önceki"), oge("Kulaklık", "headphones"), oge("Undo", ""), oge("Tam Ekran", "fullscreen"), oge("Mikrofon Kapalı", "microphone off"), oge("Işık", "light") };
                    Func<string, string> ilk = s => string.Join(",", LogoKitap.Ara(tum, s, "", 3).Select(x => x.Ad));
                    var ig = ilk("ileri geri tuş").Split(','); kontrol(ig.Contains("Sonraki") && ig.Contains("Önceki"), "\"ileri geri tuş\" ikisini de bulur");
                    var beklenen = new[] { "KULAKLIK", "Kulaklık", "ışık", "Işık", "geri al", "Undo", "tam ekran", "Tam Ekran", "mikrofon kapalı", "Mikrofon Kapalı", "Kopfhörer", "Kulaklık", "oyn", "Çal" }; var olmayan = new List<string>();
                    for (int i = 0; i < beklenen.Length; i += 2) if (ilk(beklenen[i]).Split(',')[0] != beklenen[i + 1]) olmayan.Add(beklenen[i] + " → " + ilk(beklenen[i]));
                    kontrol(olmayan.Count == 0, "Türkçe / Almanca arama " + string.Join("; ", olmayan)); kontrol(ilk("zzqqxx") == "" && ilk("  ") == "", "Bulunmayan sözcük boş döner");
                    string eskiKok = LogoKitap.Kok; var eskiSd = LogoKitap.StreamDeckKlasorleri; var gec = Path.Combine(Path.GetTempPath(), "deck-logo-" + Guid.NewGuid().ToString("N"));
                    try
                    {
                        LogoKitap.Kok = gec; LogoKitap.StreamDeckKlasorleri = new string[0]; Directory.CreateDirectory(gec);
                        byte[] png; using (var b = new Bitmap(4, 4)) using (var ms = new MemoryStream()) { b.Save(ms, System.Drawing.Imaging.ImageFormat.Png); png = ms.ToArray(); }
                        var zipYol = Path.Combine(gec, "p.streamDeckIconPack"); var renkler = new[] { "Şeffaf", "Mavi" };
                        using (var f = File.Create(zipYol)) using (var zip = new ZipArchive(f, ZipArchiveMode.Create))
                        {
                            Action<string, byte[]> koy = (n, v) => { using (var s = zip.CreateEntry(n).Open()) s.Write(v, 0, v.Length); };
                            koy("com.x.sdIconPack/manifest.json", Encoding.UTF8.GetBytes("{\"Name\":\"Deneme\",\"Version\":\"1.0\"}"));
                            koy("com.x.sdIconPack/icons.json", Encoding.UTF8.GetBytes("[" + string.Join(",", Enumerable.Range(0, 40).Select(i => "{\"path\":\"i" + i + ".png\",\"name\":\"" + (i < 2 ? "İleri Sar" : "Öge " + i / 2) + " - " + renkler[i % 2] + "\",\"tags\":[\"forward\"]}")) + ",{\"path\":\"a.svg\",\"name\":\"A\"}]"));
                            for (int i = 0; i < 40; i++) koy("com.x.sdIconPack/icons/i" + i + ".png", png); koy("com.x.sdIconPack/icons/../../../kac.png", png); koy("com.x.sdIconPack/icons/kotu.exe", png);
                        }
                        LogoKitap.PaketEkle(zipYol); var pk = LogoKitap.Paketler(); var dosyalar = Directory.GetFiles(gec, "*", SearchOption.AllDirectories);
                        kontrol(pk.Count == 1 && pk[0].Ad == "Deneme" && pk[0].Ogeler.Count == 40 && pk[0].Ogeler[0].Ad == "İleri Sar" && pk[0].Ogeler[0].Renk == "Şeffaf" && !dosyalar.Any(x => x.EndsWith(".exe")) && !File.Exists(Path.Combine(gec, "kac.png")), "Stream Deck ikon paketi eklenir");
                        var gomEk = LogoKitap.Ekliler(); int oncekiK = LogoKitap.Kaynaklar().Count; foreach (var c in gomEk) LogoKitap.Cikar(c); bool cikti = LogoKitap.Kaynaklar().Count == 0 && LogoKitap.Ekliler().Count == 0 && LogoKitap.Cikanlar().Count(x => x.Tur != "acik") == 2 && TusLogo.Al("@kp-cal-mavi") != null;
                        foreach (var c in LogoKitap.Cikanlar().Where(x => x.Tur != "acik")) LogoKitap.GeriGetir(c); kontrol(gomEk.Count == 2 && cikti && LogoKitap.Kaynaklar().Count == oncekiK && !LogoKitap.Cikanlar().Any(x => x.Tur != "acik"), "İkonlar listeden çıkar ve geri gelir, tuştaki logo kalır");
                        int kat1 = LogoKitap.Kaynaklar().Count; string dvYeni = Path.Combine(gec, "yeni", "DaVinci"); Directory.CreateDirectory(dvYeni); var ilkIkon = LogoKitap.Kaynaklar().First(x => x.Ad == "Windows").Ogeler[0];
                        LogoKitap.KategoriSil("DaVinci"); LogoKitap.IkonSil(ilkIkon); bool silindi = LogoKitap.Kaynaklar().Count == kat1 - 1 && !LogoKitap.Kaynaklar().SelectMany(x => x.Ogeler).Any(x => x.Id == ilkIkon.Id) && LogoKitap.GeriGelecekler().Count == 3 && !LogoKitap.HazirAcik;
                        File.WriteAllBytes(Path.Combine(dvYeni, LogoKitap.GomuluKaynaklar().First(x => x.Ad == "DaVinci").Ogeler[0].Id.Substring(4) + ".png"), png); LogoKitap.KlasorEkle(Path.Combine(gec, "yeni")); bool yenisi = LogoKitap.Kaynaklar().Single(x => x.Ad == "DaVinci").Ogeler.Count == 1; LogoKitap.KlasorCikar(Path.Combine(gec, "yeni"));
                        foreach (var c in LogoKitap.GeriGelecekler().SelectMany(x => x.Value).ToList()) LogoKitap.GeriGetir(c); bool acildi = LogoKitap.HazirAcik; LogoKitap.HazirAcik = false; kontrol(silindi && yenisi && acildi && LogoKitap.Kaynaklar().Count == kat1 && !LogoKitap.Cikanlar().Any(x => x.Tur != "acik"), "Kategori ve ikon silinir, yenisi eklenir, geri gelir");
                        LogoKitap.KategoriSil("DaVinci"); LogoKitap.IkonSil(ilkIkon); LogoKitap.Cikar(LogoKitap.Ekliler().First(x => x.Tur == "gomulu")); bool bos1 = !LogoKitap.Kaynaklar().SelectMany(x => x.Ogeler).Any(x => x.Id.StartsWith("@kp-")); LogoKitap.VarsayilanYukle();
                        kontrol(bos1 && LogoKitap.Kaynaklar().Count == kat1 && LogoKitap.Kaynaklar().SelectMany(x => x.Ogeler).Any(x => x.Id == ilkIkon.Id) && !LogoKitap.HazirAcik && LogoKitap.Paketler().Count == 1, "Varsayılan ikonlar geri yüklenir");
                        string r1 = Path.Combine(gec, "r1.png"), r2 = Path.Combine(gec, "r2.png"); using (var b = new Bitmap(20, 20)) b.Save(r1); using (var b = new Bitmap(30, 30)) b.Save(r2);
                        var kenL = TusLogo.Kopyala(r1); LogoKitap.Adlandir(kenL, "Benim"); bool ilk20 = TusLogo.Al(kenL).Width == 20; LogoKitap.Degistir(kenL, r2); bool yeni30 = TusLogo.Al(kenL).Width == 30 && LogoKitap.Ad(kenL) == "Benim"; LogoKitap.Sil(kenL);
                        kontrol(ilk20 && yeni30 && TusLogo.Al(kenL) == null && LogoKitap.Kendiler().Count == 0, "Kendi logosunun resmi değişir, silinir");
                        kontrol(!TusLogo.Saydam("@kp-cal-mavi") && TusLogo.Kirpik("@kp-cal-mavi").Width == 144, "Köşesi yuvarlak ikon tuşu tam kaplar");
                        var sf = "@kp-abajur-seffaf"; using (var bm = new Bitmap(144, 144)) { using (var g = Graphics.FromImage(bm)) TusLogo.KapakCiz(g, sf, new RectangleF(0, 0, 144, 144)); kontrol(TusLogo.Saydam(sf) && bm.GetPixel(72, 8).A == 0 && bm.GetPixel(20, 72).A == 0, "Şeffaf ikon şeffaftır, büyütülmeden çizilir"); }
                        var pr = LogoKitap.Ara(pk[0].Ogeler, "ileri sar", "Şeffaf", 5); var pm = LogoKitap.Ara(pk[0].Ogeler, "mavi ileri sar", "Şeffaf", 5);
                        kontrol(pr[0].Ad == "İleri Sar" && pr.All(x => x.Renk == "Şeffaf") && pm[0].Ad == "İleri Sar" && pm.All(x => x.Renk == "Mavi"), "Paket ikonları renge göre süzülür");
                        var ik = Path.Combine(gec, "Ikonlar"); Directory.CreateDirectory(Path.Combine(ik, "Akıllı Ev")); Directory.CreateDirectory(Path.Combine(ik, "Boş"));
                        File.WriteAllBytes(Path.Combine(ik, "Akıllı Ev", "isik-ac-kirmizi.png"), png); File.WriteAllBytes(Path.Combine(ik, "Akıllı Ev", "i0.png"), png); int kn = LogoKitap.KlasorEkle(ik + Path.DirectorySeparatorChar); LogoKitap.KlasorEkle(ik);
                        int gs = LogoKitap.GomuluKaynaklar().Count; File.WriteAllBytes(Path.Combine(ik, "Akıllı Ev", "cal-mavi.png"), png); var kl = LogoKitap.Kaynaklar(); var ae = kl.First(x => x.Ad == "Akıllı Ev"); int ae0 = LogoKitap.GomuluKaynaklar().First(x => x.Ad == "Akıllı Ev").Ogeler.Count; File.WriteAllBytes(Path.Combine(ik, "Akıllı Ev", "yeni-ikon.png"), png); var kl2 = LogoKitap.Kaynaklar();
                        kontrol(kn == 2 && kl.Count == gs + 1 && ae.Ogeler.Count == ae0 + 2 && ae.Ogeler.Any(x => x.Ad == "isik ac" && x.Renk == "Kırmızı") && ae.Ogeler.Any(x => x.Ad == "İleri Sar" && x.Renk == "Şeffaf") && kl[gs].Ogeler.Count == 39 && kl2.First(x => x.Ad == "Akıllı Ev").Ogeler.Count == ae0 + 3, "İkon klasörü kategorileriyle okunur, yeni ikon kendiliğinden gelir");
                        LogoKitap.KlasorCikar(ik); kontrol(LogoKitap.Kaynaklar()[gs].Ogeler.Count == 40 && File.Exists(Path.Combine(ik, "Akıllı Ev", "i0.png")), "İkon klasörü listeden çıkar, dosyalara dokunulmaz");
                        var res = Path.Combine(gec, "benim_logo.png"); File.WriteAllBytes(res, png); var ky = TusLogo.Kopyala(res, false); bool once = LogoKitap.Kendiler().Any(x => x.Ad == "benim logo"); LogoKitap.Adlandir(ky, "Stüdyo kapısı"); TusLogo.Kopyala(pk[0].Ogeler[0].Id, true);
                        var ke = LogoKitap.Kendiler(); kontrol(once && ke.Count == 1 && LogoKitap.Ad(ky) == "Stüdyo kapısı" && LogoKitap.Ara(tum.Concat(ke), "studyo kapisi", "", 3)[0].Id == ky, "Eklenen kendi logosu adıyla bulunur");
                    }
                    finally { LogoKitap.Kok = eskiKok; LogoKitap.StreamDeckKlasorleri = eskiSd; try { Directory.Delete(gec, true); } catch { } }
                }
                var pdur = PanelBaglanti.Coz("{\"kart\":true,\"saat\":false,\"yukluHazir\":\"Pazar\",\"konuklar\":[{\"goster\":true},{\"goster\":false}],\"hazirlar\":[\"Pazar\"]}");
                kontrol(pdur != null && pdur.Kart && !pdur.Saat && pdur.Yuklu == "Pazar" && pdur.Goster.Length == 2 && pdur.Goster[0] && pdur.Hazirlar.Count == 1, "vMix Panel durumu okunur");
                var ak = new Ayar(); ak.VmixAdres = "10.0.0.2:8088";
                kontrol(Ayar.Coz(ak.Satirlar()).VmixAdres == "10.0.0.2:8088", "vMix adresi kaydedilir");
            }
            catch (Exception ex) { kontrol(false, "İstisna: " + ex); }
            sb.AppendLine(ok ? "SONUC: BASARILI" : "SONUC: BASARISIZ");
            try { File.WriteAllText(dosya, sb.ToString(), Encoding.UTF8); } catch { }
            Console.WriteLine(sb.ToString());
            return ok ? 0 : 1;
        }
    }
}
