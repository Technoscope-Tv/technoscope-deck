// Technoscope Deck Sensör: CPU, anakart, ekran kartı ve disk sıcaklıklarını, fanları okuyup Deck'e veren küçük yardımcı.
// Program Files altına kurulur, Deck istediğinde görev zamanlayıcıdan başlar, istek kesilince bir dakika sonra kapanır.
// Dışarıdan hiçbir komut almaz: adlandırılmış boruya bağlanan yerel kullanıcıya yalnızca son değerleri yazar.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using LibreHardwareMonitor.Hardware;

[assembly: AssemblyTitle("Technoscope Deck Sensor")]
[assembly: AssemblyProduct("Technoscope Deck")]
[assembly: AssemblyCompany("Technoscope")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Technoscope
{
    static class SensorYardimci
    {
        public const string Boru = "TechnoscopeDeckSensor", Gorev = "Technoscope Deck Sensor";
        const int BosSaniye = 60, DiskSaniye = 30;
        static volatile string son = "";
        static long sonIstek = DateTime.UtcNow.Ticks;

        static int Main(string[] a)
        {
            try
            {
                if (a.Length > 0 && a[0] == "--kaldir") return Kaldir();
                if (a.Length > 1 && a[0] == "--yaz")   // deneme: bir kez okuyup dosyaya yazar
                {
                    using (var o = new Okuyucu()) { o.Oku(); Thread.Sleep(1000); File.WriteAllText(a[1], o.Oku(), Encoding.UTF8); }
                    return 0;
                }
                bool ilk;
                using (new Mutex(true, "Global\\" + Boru, out ilk)) { if (ilk) Calis(); }
                return 0;
            }
            catch (Exception ex) { Yaz(ex); return 1; }
        }

        static void Yaz(Exception ex)
        {
            try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hata.txt"), DateTime.Now + "\r\n" + ex, Encoding.UTF8); } catch { }
        }

        static void Calis()
        {
            new Thread(Dinle) { IsBackground = true }.Start();
            using (var o = new Okuyucu())
                while ((DateTime.UtcNow.Ticks - Interlocked.Read(ref sonIstek)) / TimeSpan.TicksPerSecond < BosSaniye)
                {
                    son = o.Oku();
                    Thread.Sleep(1000);
                }
        }

        static PipeSecurity Izin()
        {
            var g = new PipeSecurity();
            g.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
            g.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null), PipeAccessRights.Read | PipeAccessRights.Synchronize, AccessControlType.Allow));
            g.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), PipeAccessRights.FullControl, AccessControlType.Allow));
            g.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), PipeAccessRights.FullControl, AccessControlType.Allow));
            return g;
        }

        static void Dinle()
        {
            while (true)
            {
                NamedPipeServerStream b = null;
                try
                {
                    b = new NamedPipeServerStream(Boru, PipeDirection.Out, 8, PipeTransmissionMode.Byte, PipeOptions.None, 0, 262144, Izin());
                    b.WaitForConnection();
                    Interlocked.Exchange(ref sonIstek, DateTime.UtcNow.Ticks);
                    var baglanti = b; b = null;
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        try { var v = Encoding.UTF8.GetBytes(son); baglanti.Write(v, 0, v.Length); baglanti.WaitForPipeDrain(); }
                        catch { }
                        finally { baglanti.Dispose(); }
                    });
                }
                catch (Exception ex) { Yaz(ex); if (b != null) b.Dispose(); Thread.Sleep(500); }
            }
        }

        // Her satır: kimlik, donanım türü, donanım adı, değer türü, değer adı, değer (sekmeyle ayrılmış)
        class Okuyucu : IDisposable
        {
            readonly Computer pc = new Computer { IsCpuEnabled = true, IsGpuEnabled = true, IsMotherboardEnabled = true, IsStorageEnabled = true, IsControllerEnabled = true };
            DateTime disk;
            public Okuyucu() { pc.Open(); }
            public string Oku()
            {
                var y = new StringBuilder("#1\n"); bool diskZamani = (DateTime.UtcNow - disk).TotalSeconds >= DiskSaniye;
                foreach (var h in pc.Hardware) Ekle(y, h, h.HardwareType != HardwareType.Storage || diskZamani);
                if (diskZamani) disk = DateTime.UtcNow;
                return y.ToString();
            }
            static string Sade(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim(); }
            static void Ekle(StringBuilder y, IHardware h, bool yenile)
            {
                try
                {
                    if (yenile) h.Update();
                    foreach (var s in h.Sensors)
                    {
                        if (!s.Value.HasValue || float.IsNaN(s.Value.Value) || float.IsInfinity(s.Value.Value)) continue;
                        y.Append(s.Identifier).Append('\t').Append(h.HardwareType).Append('\t').Append(Sade(h.Name)).Append('\t').Append(s.SensorType).Append('\t')
                            .Append(Sade(s.Name)).Append('\t').Append(s.Value.Value.ToString("0.###", CultureInfo.InvariantCulture)).Append('\n');
                    }
                }
                catch { }   // bir donanım okunamazsa diğerleri sürsün
                foreach (var alt in h.SubHardware) Ekle(y, alt, yenile);
            }
            public void Dispose() { pc.Close(); }
        }

        // Windows'un uygulama listesindeki "Kaldır"
        static int Kaldir()
        {
            if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
            {
                using (var p = Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--kaldir") { Verb = "runas", UseShellExecute = true })) { p.WaitForExit(); return p.ExitCode; }
            }
            string sys = Environment.GetFolderPath(Environment.SpecialFolder.System), klasor = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            Bekle(Path.Combine(sys, "schtasks.exe"), "/end /tn \"" + Gorev + "\"");
            Bekle(Path.Combine(sys, "schtasks.exe"), "/delete /f /tn \"" + Gorev + "\"");
            using (var k = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64))
                k.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\TechnoscopeDeckSensor", false);
            // Çalışan dosya kendini silemez: klasörü birkaç saniye sonra cmd siler
            Process.Start(new ProcessStartInfo(Path.Combine(sys, "cmd.exe"), "/c ping -n 4 127.0.0.1 >nul & rmdir /s /q \"" + klasor + "\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = sys });
            return 0;
        }
        static void Bekle(string exe, string arg)
        {
            using (var p = Process.Start(new ProcessStartInfo(exe, arg) { CreateNoWindow = true, UseShellExecute = false })) p.WaitForExit(15000);
        }
    }
}
