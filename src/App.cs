using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: AssemblyTitle("Erişim Noktası")]
[assembly: AssemblyProduct("Erişim Noktası")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")]

public class Cihaz
{
    public string Mac { get; set; }
    public string Ad { get; set; }
    public string Alt { get; set; }
    public string Harf { get; set; }
    public string Durum { get; set; }
    public string DurumRenk { get; set; }
    public string Dugme { get; set; }
    public string DugmeRenk { get; set; }
}
public class Kayitli
{
    public string ad = "ErisimNoktasi";
    public string sifre = "";
    public string bant = "Otomatik";
    public string dil = "tr";
    public string guvenlik = "wpa2";    // wpa2 | gecis | wpa3 | acik
    public bool izinAcildi;
    public bool otoAc = false;
    public Dictionary<string, string> engellenen = new Dictionary<string, string>();
    public Dictionary<string, string> takma = new Dictionary<string, string>();
}
class Gorulen { public string Ip; public string Ad; }

// ---------- Windows islemleri ----------
static class Sistem
{
    public static string Calistir(string dosya, string arg)
    {
        var p = new Process();
        p.StartInfo = new ProcessStartInfo(dosya, arg)
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        try { p.StartInfo.StandardOutputEncoding = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage); } catch { }
        p.Start();
        var hata = p.StandardError.ReadToEndAsync();
        string cikti = p.StandardOutput.ReadToEnd();
        if (!p.WaitForExit(40000)) { p.Kill(); throw new Exception("Zaman aşımı: " + dosya); }
        if (p.ExitCode != 0) throw new Exception((hata.Result + " " + cikti).Trim());
        return cikti;
    }
    public static string Ps(string komut)
    {
        string tam = "$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';[Console]::OutputEncoding=[Text.Encoding]::UTF8;" + komut;
        var p = new Process();
        p.StartInfo = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command \"" + tam.Replace("\"", "\\\"") + "\"")
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 };
        p.Start();
        var hata = p.StandardError.ReadToEndAsync();
        string cikti = p.StandardOutput.ReadToEnd();
        if (!p.WaitForExit(60000)) { p.Kill(); throw new Exception("PowerShell zaman aşımı"); }
        if (p.ExitCode != 0) throw new Exception(hata.Result.Trim());
        return cikti.TrimStart('\uFEFF').Trim();
    }
    public static string Tirnak(string s) { return "'" + s.Replace("'", "''") + "'"; }

    public static NetworkInterface NoktaKarti()
    {
        return NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n =>
            n.Description.IndexOf("Wi-Fi Direct Virtual", StringComparison.OrdinalIgnoreCase) >= 0 && n.OperationalStatus == OperationalStatus.Up);
    }
    public static NetworkInterface WifiKarti()
    {
        return NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n =>
            n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 && n.Description.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) < 0);
    }
    public static NetworkInterface SanalKartBul()
    {
        return NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n => n.Description.IndexOf("KM-TEST", StringComparison.OrdinalIgnoreCase) >= 0);
    }
    public static string Ipv4(NetworkInterface n)
    {
        if (n == null) return null;
        var a = n.GetIPProperties().UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
        return a == null ? null : a.Address.ToString();
    }

    // Komsu (ARP) tablosu
    [StructLayout(LayoutKind.Sequential)]
    struct Satir
    {
        public int Index; public int Uzunluk;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)] public byte[] Mac;
        public uint Adres; public int Tur;
    }
    [DllImport("iphlpapi.dll")] static extern int GetIpNetTable(IntPtr tablo, ref int boyut, bool sirali);
    public static Dictionary<string, string> Komsular(int index)   // MAC -> IP
    {
        var sonuc = new Dictionary<string, string>();
        int boyut = 0; GetIpNetTable(IntPtr.Zero, ref boyut, false);
        if (boyut <= 0) return sonuc;
        IntPtr p = Marshal.AllocHGlobal(boyut);
        try
        {
            if (GetIpNetTable(p, ref boyut, false) != 0) return sonuc;
            int adet = Marshal.ReadInt32(p), en = Marshal.SizeOf(typeof(Satir));
            for (int i = 0; i < adet; i++)
            {
                var s = (Satir)Marshal.PtrToStructure(new IntPtr(p.ToInt64() + 4 + i * en), typeof(Satir));
                if (s.Index != index || s.Uzunluk != 6 || s.Tur != 3) continue;   // yalnizca dinamik kayitlar
                var ip = new IPAddress(s.Adres).GetAddressBytes();
                if (ip[0] >= 224 || ip[3] == 255) continue;
                string mac = BitConverter.ToString(s.Mac, 0, 6).Replace("-", "");
                if (mac != "000000000000" && mac != "FFFFFFFFFFFF") sonuc[mac] = string.Join(".", ip);
            }
        }
        finally { Marshal.FreeHGlobal(p); }
        return sonuc;
    }

    // Engelleme: guvenlik duvari + bu PC'nin cevaplarini olmayan bir adrese yollayan sabit kayit
    public const string SahteMac = "02-00-00-00-00-01";
    public static void Engelle(string mac, string ip, int index)
    {
        EngelSil(mac, ip, index);
        Calistir("netsh.exe", "advfirewall firewall add rule name=NoktaEngel-" + mac + " dir=in action=block profile=any remoteip=" + ip);
        string kayit = " neighbors " + index + " " + ip + " " + SahteMac + " store=active";
        try { Calistir("netsh.exe", "interface ipv4 add" + kayit); }
        catch { Calistir("netsh.exe", "interface ipv4 set" + kayit); }   // kayit zaten varsa
    }
    public static void EngelSil(string mac, string ip, int index)
    {
        try { Calistir("netsh.exe", "advfirewall firewall delete rule name=NoktaEngel-" + mac); } catch { }
        if (ip != null && index > 0)
            try { Calistir("netsh.exe", "interface ipv4 delete neighbors " + index + " " + ip); } catch { }
    }
}

// Sanal ag karti (KM-TEST) kurucu
static class SanalKart
{
    [StructLayout(LayoutKind.Sequential)]
    public struct DevInfo { public int cbSize; public Guid ClassGuid; public int DevInst; public IntPtr Reserved; }
    [DllImport("setupapi.dll", SetLastError = true)] static extern IntPtr SetupDiCreateDeviceInfoList(ref Guid g, IntPtr hwnd);
    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool SetupDiCreateDeviceInfoW(IntPtr set, string name, ref Guid g, string desc, IntPtr hwnd, int flags, ref DevInfo data);
    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool SetupDiSetDeviceRegistryPropertyW(IntPtr set, ref DevInfo data, int prop, byte[] buf, int size);
    [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiCallClassInstaller(int func, IntPtr set, ref DevInfo data);
    [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("newdev.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool UpdateDriverForPlugAndPlayDevicesW(IntPtr hwnd, string hwid, string inf, int flags, out bool reboot);
    static void Kontrol(bool ok, string adim) { if (!ok) throw new Exception(adim + " başarısız, hata kodu " + Marshal.GetLastWin32Error()); }

    public static bool Kur()
    {
        Guid net = new Guid("4d36e972-e325-11ce-bfc1-08002be10318");
        IntPtr set = SetupDiCreateDeviceInfoList(ref net, IntPtr.Zero);
        Kontrol(set != new IntPtr(-1), "liste");
        try
        {
            var d = new DevInfo(); d.cbSize = Marshal.SizeOf(typeof(DevInfo));
            Kontrol(SetupDiCreateDeviceInfoW(set, "Net", ref net, null, IntPtr.Zero, 1, ref d), "aygıt");
            byte[] id = Encoding.Unicode.GetBytes("*msloop\0\0");
            Kontrol(SetupDiSetDeviceRegistryPropertyW(set, ref d, 1, id, id.Length), "kimlik");
            Kontrol(SetupDiCallClassInstaller(0x19, set, ref d), "kayıt");
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        bool reboot;
        string inf = Path.Combine(Environment.GetEnvironmentVariable("SystemRoot"), "inf\\netloop.inf");
        Kontrol(UpdateDriverForPlugAndPlayDevicesW(IntPtr.Zero, "*msloop", inf, 1, out reboot), "sürücü");
        return reboot;
    }
}

// Sifresiz ag icin Windows'un "embedded mode" ilkesi. Yalnizca SYSTEM hesabi yazabiliyor,
// o yuzden tek seferlik bir zamanlanmis gorevle ayarlanir ve gorev hemen silinir.
static class Izin
{
    public static bool Acik()
    {
        try
        {
            using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\PolicyManager\current\device\System"))
                return k != null && Convert.ToInt32(k.GetValue("AllowEmbeddedMode", 0)) == 1;
        }
        catch { return false; }
    }

    public static void Ayarla(int deger)
    {
        string ic = "$ErrorActionPreference='Stop'\n" +
            "try {\n" +
            "$ns='root\\cimv2\\mdm\\dmmap'; $cn='MDM_Policy_Config01_System02'\n" +
            "$o = Get-CimInstance -Namespace $ns -ClassName $cn -Filter \"ParentID='./Vendor/MSFT/Policy/Config' and InstanceID='System'\"\n" +
            "if ($o) { $o.AllowEmbeddedMode = " + deger + "; Set-CimInstance -CimInstance $o }\n" +
            "else { New-CimInstance -Namespace $ns -ClassName $cn -Property @{ParentID='./Vendor/MSFT/Policy/Config';InstanceID='System';AllowEmbeddedMode=" + deger + "} | Out-Null }\n" +
            "exit 0\n" +
            "} catch { exit $_.Exception.HResult }\n";
        string kod = Convert.ToBase64String(Encoding.Unicode.GetBytes(ic));
        string dis = "$g='ErisimNoktasiIzin';" +
            "$a=New-ScheduledTaskAction -Execute \"$env:SystemRoot\\System32\\WindowsPowerShell\\v1.0\\powershell.exe\" -Argument '-NoProfile -NonInteractive -EncodedCommand " + kod + "';" +
            "$s=New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries;" +
            "Register-ScheduledTask -TaskName $g -Action $a -Settings $s -User 'SYSTEM' -RunLevel Highest -Force | Out-Null;" +
            "try { Start-ScheduledTask -TaskName $g; $i=0;" +
            "do { Start-Sleep -Milliseconds 500; $i++; $r=(Get-ScheduledTaskInfo -TaskName $g).LastTaskResult } while (($r -eq 267009 -or $r -eq 267011) -and $i -lt 60) }" +
            "finally { Unregister-ScheduledTask -TaskName $g -Confirm:$false };" +
            "if ($r -ne 0) { throw ('Windows izni ayarlayamadı, hata kodu ' + $r) }";
        Sistem.Ps(dis);
    }
}

#if DEMO
static class Nokta
{
    public static bool YedekMi;
    public static Action<string> Yaz = x => { };
    public static bool Acik() { return false; }
    public static void AcikOlaniBul() { }
    public static bool Baslat(string a, string b, string c, string g) { return false; }
    public static string Bilgi() { return ""; }
    public static void Durdur() { }
    public static Dictionary<string, Gorulen> Istemciler(Dictionary<string, string> k) { return new Dictionary<string, Gorulen>(); }
}
#else
// ---------- Erisim noktasi (WinRT) ----------
static class Nokta
{
    static Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager normal;
    static Windows.Devices.WiFiDirect.WiFiDirectAdvertisementPublisher yedek;
    public static bool YedekMi;
    public static Action<string> Yaz = s => { };

    static T Bekle<T>(Windows.Foundation.IAsyncOperation<T> op)
    {
        for (int i = 0; op.Status == Windows.Foundation.AsyncStatus.Started; i++) { if (i > 600) throw new Exception("Zaman aşımı"); Thread.Sleep(50); }
        if (op.Status == Windows.Foundation.AsyncStatus.Error) throw op.ErrorCode;
        return op.GetResults();
    }
    static void Bekle(Windows.Foundation.IAsyncAction op)
    {
        for (int i = 0; op.Status == Windows.Foundation.AsyncStatus.Started; i++) { if (i > 600) throw new Exception("Zaman aşımı"); Thread.Sleep(50); }
        if (op.Status == Windows.Foundation.AsyncStatus.Error) throw op.ErrorCode;
    }

    public static bool Acik()
    {
        if (normal != null) return normal.TetheringOperationalState == Windows.Networking.NetworkOperators.TetheringOperationalState.On;
        if (yedek != null) return yedek.Status == Windows.Devices.WiFiDirect.WiFiDirectAdvertisementPublisherStatus.Started;
        return false;
    }

    // Program kapatilip acildiysa zaten acik olan agi bul
    public static void AcikOlaniBul()
    {
        foreach (var profil in Windows.Networking.Connectivity.NetworkInformation.GetConnectionProfiles())
        {
            try
            {
                var y = Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager.CreateFromConnectionProfile(profil);
                if (y.TetheringOperationalState == Windows.Networking.NetworkOperators.TetheringOperationalState.On) { normal = y; return; }
            }
            catch { }
        }
    }

    public static bool Baslat(string ad, string sifre, string bant, string guvenlik)
    {
        Durdur();
        // Windows'un Mobil etkin noktasi sifresiz ag acmiyor; yalnizca Wi-Fi Direct yolu denenir
        if (guvenlik == "acik") return BaslatAcik(ad);
        if (BaslatNormal(ad, sifre, bant, guvenlik)) return true;
        // yedek yontem yalnizca WPA2 verir; WPA3 istendiyse guvenligi sessizce dusurme
        if (guvenlik == "wpa3") { Yaz("WPA3 ile açılamadı. WPA2-PSK seçip tekrar dene."); return false; }
        if (guvenlik == "gecis") Yaz("Yedek yöntemde yalnızca WPA2-PSK var.");
        Yaz("Normal yöntem olmadı, yedek yöntem deneniyor...");
        if (!BaslatYedek(ad, sifre)) return false;
        if (bant != "Otomatik") Yaz("Yedek yöntemde bant seçilemiyor. Kart ayarları > Sanal kart > Kur, sonra tekrar aç.");
        return true;
    }

    static bool BaslatNormal(string ad, string sifre, string bant, string guvenlik)
    {
        var hepsi = Windows.Networking.Connectivity.NetworkInformation.GetConnectionProfiles().ToList();
        var sirali = new List<Windows.Networking.Connectivity.ConnectionProfile>();
        var internet = Windows.Networking.Connectivity.NetworkInformation.GetInternetConnectionProfile();
        if (internet != null) sirali.Add(internet);
        var sanal = Sistem.SanalKartBul();
        if (sanal != null)
        {
            var g = new Guid(sanal.Id);
            sirali.AddRange(hepsi.Where(p => p.NetworkAdapter != null && p.NetworkAdapter.NetworkAdapterId == g));
        }
        sirali.AddRange(hepsi);
        if (sirali.Count == 0) Yaz("Hiç bağlantı profili yok.");
        var denendi = new HashSet<string>();
        foreach (var profil in sirali)
        {
            try
            {
                var kart = profil.NetworkAdapter;
                if (!denendi.Add(profil.ProfileName + "|" + (kart == null ? "" : kart.NetworkAdapterId.ToString()))) continue;
                var y = Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager.CreateFromConnectionProfile(profil);
                var cfg = y.GetCurrentAccessPointConfiguration();
                cfg.Ssid = ad; cfg.Passphrase = sifre;
                try
                {
                    if (!BantAyarla(cfg, bant)) { Yaz(bant + " bu kartta/sürücüde desteklenmiyor görünüyor."); return false; }
                }
                catch (Exception ex) { if (bant != "Otomatik") { Yaz("Bant ayarlanamadı: " + ex.Message); return false; } }
                try
                {
                    if (!GuvenlikAyarla(cfg, guvenlik)) { Yaz("Seçilen güvenlik türünü bu kart desteklemiyor."); return false; }
                }
                catch (Exception ex) { if (guvenlik != "wpa2") { Yaz("Güvenlik türü ayarlanamadı: " + ex.Message); return false; } }
                if (y.TetheringOperationalState == Windows.Networking.NetworkOperators.TetheringOperationalState.On) Bekle(y.StopTetheringAsync());
                Bekle(y.ConfigureAccessPointAsync(cfg));
                var sonuc = Bekle(y.StartTetheringAsync());
                if (sonuc.Status == Windows.Networking.NetworkOperators.TetheringOperationStatus.Success)
                {
                    normal = y; YedekMi = false;
                    try { ZamanAsimiKapat(); } catch { }
                    Yaz("Ağ açıldı (profil: " + profil.ProfileName + ", bant: " + bant + ")");
                    return true;
                }
                Yaz("Profil '" + profil.ProfileName + "': " + sonuc.Status + " " + sonuc.AdditionalErrorMessage);
            }
            catch (Exception ex) { Yaz("Profil '" + profil.ProfileName + "': " + ex.Message); }
        }
        return false;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool BantAyarla(Windows.Networking.NetworkOperators.NetworkOperatorTetheringAccessPointConfiguration cfg, string bant)
    {
        var b = bant == "5 GHz" ? Windows.Networking.NetworkOperators.TetheringWiFiBand.FiveGigahertz
              : bant == "2.4 GHz" ? Windows.Networking.NetworkOperators.TetheringWiFiBand.TwoPointFourGigahertz
              : Windows.Networking.NetworkOperators.TetheringWiFiBand.Auto;
        if (b != Windows.Networking.NetworkOperators.TetheringWiFiBand.Auto && !cfg.IsBandSupported(b)) return false;
        cfg.Band = b; return true;
    }
    // AuthenticationKind yalnizca Windows 11 24H2+ surumlerinde var
    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool GuvenlikAyarla(Windows.Networking.NetworkOperators.NetworkOperatorTetheringAccessPointConfiguration cfg, string guvenlik)
    {
        var tur = guvenlik == "wpa3" ? Windows.Networking.NetworkOperators.TetheringWiFiAuthenticationKind.Wpa3
                : guvenlik == "gecis" ? Windows.Networking.NetworkOperators.TetheringWiFiAuthenticationKind.Wpa3TransitionMode
                : Windows.Networking.NetworkOperators.TetheringWiFiAuthenticationKind.Wpa2;
        if (guvenlik != "wpa2" && !cfg.IsAuthenticationKindSupported(tur)) return false;
        cfg.AuthenticationKind = tur; return true;
    }

    // Tanilama raporu icin: her baglanti profilinde Windows ne diyor (sifre yazilmaz)
    public static string Bilgi()
    {
        var k = new StringBuilder();
        foreach (var profil in Windows.Networking.Connectivity.NetworkInformation.GetConnectionProfiles())
        {
            try
            {
                var yetenek = Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager.GetTetheringCapabilityFromConnectionProfile(profil);
                var y = Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager.CreateFromConnectionProfile(profil);
                k.AppendLine(profil.ProfileName + ": " + yetenek + ", durum " + y.TetheringOperationalState);
            }
            catch (Exception ex) { k.AppendLine(profil.ProfileName + ": " + ex.Message); }
        }
        return k.ToString();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void ZamanAsimiKapat()
    {
        // Cihaz yokken Windows agi kendisi kapatmasin
        Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager.DisableNoConnectionsTimeout();
    }

    static Windows.Devices.WiFiDirect.WiFiDirectConnectionListener dinleyici;
    static readonly List<object> baglananlar = new List<object>();

    static Windows.Devices.WiFiDirect.WiFiDirectAdvertisementPublisher YeniYayin(string ad)
    {
        var y = new Windows.Devices.WiFiDirect.WiFiDirectAdvertisementPublisher();
        y.Advertisement.IsAutonomousGroupOwnerEnabled = true;
        y.Advertisement.LegacySettings.IsEnabled = true;
        y.Advertisement.LegacySettings.Ssid = ad;
        return y;
    }

    static bool Basladi(Windows.Devices.WiFiDirect.WiFiDirectAdvertisementPublisher y)
    {
        y.Start();
        for (int i = 0; i < 50 && y.Status == Windows.Devices.WiFiDirect.WiFiDirectAdvertisementPublisherStatus.Created; i++) Thread.Sleep(100);
        return y.Status == Windows.Devices.WiFiDirect.WiFiDirectAdvertisementPublisherStatus.Started;
    }

    // Microsoft'un ornegindeki gibi gelen baglantilari kabul et
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Dinle()
    {
        var d = new Windows.Devices.WiFiDirect.WiFiDirectConnectionListener();
        d.ConnectionRequested += (o, e) =>
        {
            try
            {
                var istek = e.GetConnectionRequest();
                var cihaz = Bekle(Windows.Devices.WiFiDirect.WiFiDirectDevice.FromIdAsync(istek.DeviceInformation.Id));
                lock (baglananlar) baglananlar.Add(cihaz);
            }
            catch (Exception ex) { Yaz("Bağlantı isteği: " + ex.Message); }
        };
        dinleyici = d;
    }

    static void DinlemeyiDene()
    {
        try { Dinle(); } catch (Exception ex) { Yaz("Bağlantı dinleyicisi açılamadı: " + ex.Message); }
    }

    static bool BaslatYedek(string ad, string sifre)
    {
        try
        {
            var y = YeniYayin(ad);
            var k = new Windows.Security.Credentials.PasswordCredential(); k.Password = sifre;
            y.Advertisement.LegacySettings.Passphrase = k;
            if (Basladi(y))
            {
                yedek = y; YedekMi = true; DinlemeyiDene();
                Yaz("Ağ açıldı (yedek yöntem). Pencereyi kapatma, ağ da kapanır.");
                return true;
            }
            Yaz("Yedek yöntem açılamadı (" + y.Status + "). Wi-Fi açık mı, uçak modu kapalı mı?");
        }
        catch (Exception ex) { Yaz("Yedek yöntem hatası: " + ex.Message); }
        return false;
    }

    static bool BaslatAcik(string ad)
    {
        Windows.Devices.WiFiDirect.WiFiDirectAdvertisementPublisher y = null;
        try
        {
            y = YeniYayin(ad);
            y.Advertisement.LegacySettings.Passphrase = null;
            if (!Basladi(y))
            {
                Yaz("Şifresiz ağ açılamadı (" + y.Status + "). İzni açtıktan sonra PC'yi yeniden başlattın mı? Yine olmuyorsa bu kart ya da Windows desteklemiyor.");
                return false;
            }
            // Windows kendisi rastgele sifre koyduysa bunu sifresiz diye gosterme
            var p = y.Advertisement.LegacySettings.Passphrase;
            if (p != null && !string.IsNullOrEmpty(p.Password))
            {
                y.Stop();
                Yaz("Windows ağa kendi şifresini koydu, şifresiz olmadı. Ağı kapattım.");
                return false;
            }
            yedek = y; YedekMi = true; DinlemeyiDene();
            Yaz("Şifresiz ağ açıldı (deneme). Telefonda şifre sormuyorsa tamamdır. Pencereyi kapatma.");
            return true;
        }
        catch (Exception ex)
        {
            try { if (y != null) y.Stop(); } catch { }
            Yaz("Şifresiz ağ açılamadı: " + ex.Message + " (İzni açıp PC'yi yeniden başlatmayı dene.)");
        }
        return false;
    }

    public static void Durdur()
    {
        if (normal != null)
        {
            try { if (normal.TetheringOperationalState == Windows.Networking.NetworkOperators.TetheringOperationalState.On) Bekle(normal.StopTetheringAsync()); }
            catch (Exception ex) { Yaz(ex.Message); }
            normal = null;
        }
        if (yedek != null) { try { yedek.Stop(); } catch (Exception ex) { Yaz(ex.Message); } yedek = null; }
        dinleyici = null;
        lock (baglananlar) baglananlar.Clear();
    }

    // MAC -> (ip, ad). Normal yontemde Windows'un istemci listesi kullanilir.
    public static Dictionary<string, Gorulen> Istemciler(Dictionary<string, string> komsu)
    {
        var sonuc = new Dictionary<string, Gorulen>();
        if (normal == null) { foreach (var k in komsu) sonuc[k.Key] = new Gorulen { Ip = k.Value }; return sonuc; }
        foreach (var c in normal.GetTetheringClients())
        {
            var g = new Gorulen();
            foreach (var h in c.HostNames)
            {
                if (h.Type == Windows.Networking.HostNameType.Ipv4) g.Ip = h.DisplayName;
                else if (h.Type == Windows.Networking.HostNameType.DomainName) g.Ad = h.DisplayName;
            }
            string mac = Uygulama.Sade(c.MacAddress);
            if (g.Ip == null) komsu.TryGetValue(mac, out g.Ip);
            sonuc[mac] = g;
        }
        return sonuc;
    }
}

#endif

// ---------- Arayuz ----------
class Uygulama
{
    readonly Window w;
    readonly string klasor = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
    Kayitli ayar = new Kayitli();
    readonly Dictionary<string, string> uygulanan = new Dictionary<string, string>();   // MAC -> engellenen IP (yalnizca isciler degistirir)
    readonly Dictionary<string, string> sonIp = new Dictionary<string, string>();
    readonly SemaphoreSlim kilit = new SemaphoreSlim(1, 1);
    DispatcherTimer zaman;
    string listeOzeti = "", qrMetni = "";
    bool mesgul, sonAcik;

    T B<T>(string ad) where T : class { return w.FindName(ad) as T; }
    public static string Sade(string mac) { return new string((mac ?? "").Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant(); }
    static Brush Renk(string r) { return (Brush)new BrushConverter().ConvertFromString(r); }

    public Uygulama()
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Ui.xaml")) w = (Window)XamlReader.Load(s);
        Nokta.Yaz = Yaz;
        Oku();
        B<TextBox>("txtAd").Text = ayar.ad; B<TextBox>("txtSifre").Text = ayar.sifre;
        B<RadioButton>(ayar.bant == "5 GHz" ? "b5" : ayar.bant == "2.4 GHz" ? "b24" : "bOto").IsChecked = true;
        bool wpa3Var = Environment.OSVersion.Version.Build >= 26100;
        B<RadioButton>("gGecis").IsEnabled = wpa3Var; B<RadioButton>("g3").IsEnabled = wpa3Var;
        B<RadioButton>(ayar.guvenlik == "acik" ? "gAcik" : wpa3Var && ayar.guvenlik == "wpa3" ? "g3" : wpa3Var && ayar.guvenlik == "gecis" ? "gGecis" : "g2").IsChecked = true;
        foreach (var n in new[] { "gAcik", "g2", "gGecis", "g3" }) B<RadioButton>(n).Checked += (o, e) => GuvenlikGoster();
        GuvenlikGoster();
        B<Button>("btnIzin").Click += async (o, e) => await IzinBas();
        B<CheckBox>("chkOto").IsChecked = ayar.otoAc;
        B<CheckBox>("chkOto").Click += (o, e) => { Formdan(); Kaydet(); };
        B<Button>("btnRapor").Click += async (o, e) => await Is("Rapor hazırlanıyor...", Rapor, false);

        foreach (var cift in new[] { "mGenel:sGenel", "mCihaz:sCihaz", "mKart:sKart", "mAygit:sAygit", "mKayit:sKayit" })
        {
            var p = cift.Split(':'); string hedef = p[1];
            B<RadioButton>(p[0]).Checked += (o, e) =>
            {
                foreach (var s in new[] { "sGenel", "sCihaz", "sKart", "sAygit", "sKayit" }) B<FrameworkElement>(s).Visibility = s == hedef ? Visibility.Visible : Visibility.Collapsed;
#if !DEMO
                if (hedef == "sKart") { KartOku(); if (B<WrapPanel>("pnlLink").Children.Count == 0) SurucuBak().ContinueWith(t => { }); }
                if (hedef == "sAygit") AygitOku();
#endif
            };
        }
        B<TextBox>("txtAd").TextChanged += (o, e) => QrCiz();
        B<TextBox>("txtSifre").TextChanged += (o, e) => QrCiz();
        B<Button>("btnGuc").Click += async (o, e) => await GucBas();
        B<ListBox>("liste").AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(async (o, e) =>
        {
            var d = e.OriginalSource as Button;
            var c = d == null ? null : d.DataContext as Cihaz;
            if (c == null || (d.Tag as string) != "engel") return;
            if (ayar.engellenen.ContainsKey(c.Mac)) { ayar.engellenen.Remove(c.Mac); Yaz("Engel kaldırıldı: " + c.Ad); }
            else { ayar.engellenen[c.Mac] = c.Ad; Yaz("Engellenecek: " + c.Ad); }
            Kaydet(); listeOzeti = ""; await Yenile();
        }));
        B<Button>("btnIsim").Click += async (o, e) =>
        {
            var c = B<ListBox>("liste").SelectedItem as Cihaz; var t = B<TextBox>("txtTakma");
            if (c == null || t.Text.Trim().Length == 0) { Yaz("Listeden cihaz seç ve bir isim yaz."); return; }
            ayar.takma[c.Mac] = t.Text.Trim(); t.Text = ""; Kaydet(); listeOzeti = ""; await Yenile();
        };
        B<Button>("btnUygula").Click += async (o, e) => await KartYaz(false);
        B<Button>("btnSifirla").Click += async (o, e) => await KartYaz(true);
        B<Button>("btnOku").Click += (o, e) => KartOku();
        B<Button>("btnSurucu").Click += async (o, e) => await SurucuBak();
        B<TextBox>("txtAra").TextChanged += (o, e) => KartSuz();
        B<Button>("btnKur").Click += async (o, e) => await Is("Sanal kart kuruluyor...", () =>
        {
            if (Sistem.SanalKartBul() != null) { Yaz("Sanal kart zaten kurulu."); return; }
            Yaz(SanalKart.Kur() ? "Kuruldu. Bilgisayarı yeniden başlat." : "Sanal kart kuruldu.");
        }, true);
        B<Button>("btnKaldir").Click += async (o, e) => await Is("Sanal kart kaldırılıyor...", () =>
        {
            if (Nokta.Acik()) { Yaz("Önce ağı kapat."); return; }
            string idler = Sistem.Ps("Get-NetAdapter -IncludeHidden | Where-Object { $_.ComponentID -eq '*msloop' } | ForEach-Object { $_.PnPDeviceID }");
            var liste = idler.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (liste.Length == 0) { Yaz("Sanal kart kurulu değil."); return; }
            foreach (var id in liste) Sistem.Calistir("pnputil.exe", "/remove-device \"" + id + "\"");
            Yaz("Sanal kart kaldırıldı.");
        }, true);
        B<Button>("btnDosya").Click += (o, e) =>
        {
            try { Process.Start("notepad.exe", "\"" + Path.Combine(klasor, "kayit.log") + "\""); } catch (Exception ex) { Yaz(ex.Message); }
        };

        w.SourceInitialized += (o, e) => KoyuBaslik();
        DilKur();
        w.Loaded += async (o, e) =>
        {
            QrCiz(); SanalDurum(); HalkaCiz(false);
            foreach (var n in new[] { "bOto", "b24", "b5" }) B<RadioButton>(n).Checked += (o2, e2) => HalkaCiz(sonAcik);
#if DEMO
            B<TextBox>("txtSifre").Text = "deneme12345"; Demo(); return;
#endif
            await Is("Başlatılıyor...", () =>
            {
                // onceki calismadan kalan engel kayitlarini temizle
                var kart = Sistem.NoktaKarti();
                foreach (var mac in ayar.engellenen.Keys.ToList()) Sistem.EngelSil(mac, null, 0);
                if (kart != null)
                    try { Sistem.Ps("Get-NetNeighbor | Where-Object { $_.LinkLayerAddress -eq '" + Sistem.SahteMac + "' } | Remove-NetNeighbor -Confirm:$false"); } catch { }
                Nokta.AcikOlaniBul();
            }, false);
            zaman.Start();
            Yaz("Hazır");
            await Yenile();
            bool acik = false;
            try { acik = Nokta.Acik(); } catch { }
            if (ayar.otoAc && !acik) await GucBas();
        };
        w.Closing += (o, e) =>
        {
            zaman.Stop(); Formdan(); Kaydet();
            try { if (Nokta.YedekMi && Nokta.Acik()) { EngelleriTemizle(); Nokta.Durdur(); } } catch { }
        };
        zaman = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        zaman.Tick += async (o, e) => await Yenile();
    }

    public void Calis()
    {
        var app = new Application();
        app.DispatcherUnhandledException += (o, e) => { Yaz("Hata: " + e.Exception.Message); e.Handled = true; };
        app.Run(w);
    }
#if DEMO
    void Demo()
    {
        if (Environment.GetEnvironmentVariable("NOKTA_ACIK") == "1") B<RadioButton>("gAcik").IsChecked = true;
        if (Environment.GetEnvironmentVariable("NOKTA_KAPALI") == "1") { B<RadioButton>("b24").IsChecked = true; return; }
        B<RadioButton>("b5").IsChecked = true;
        ayar.engellenen["AABBCC112233"] = "Redmi Note 9";
        var d = new Durum { Acik = true, Adres = "192.168.137.1", Hiz = "Cihazlara 2,4 MB/sn, cihazlardan 180 KB/sn" };
        d.Gorulenler["AABBCC112233"] = new Gorulen { Ip = "192.168.137.44", Ad = "Redmi Note 9" };
        d.Gorulenler["3C22FB90A1B2"] = new Gorulen { Ip = "192.168.137.12", Ad = "Galaxy-A52" };
        d.Gorulenler["F0D5BF001122"] = new Gorulen { Ip = "192.168.137.80", Ad = "DESKTOP-OYUN" };
        if (Environment.GetEnvironmentVariable("NOKTA_COK") == "1")
            for (int i = 1; i <= 8; i++) d.Gorulenler["11223344550" + i] = new Gorulen { Ip = "192.168.137.10" + i, Ad = "Cihaz-" + i };
        Goster(d);
        Yaz("Ağ açıldı (bant: 5 GHz)");
        string s = Environment.GetEnvironmentVariable("NOKTA_SAYFA") ?? "mGenel";
        if (s == "mKart") SurucuBak().ContinueWith(t => { });
        if (s == "mAygit") AygitOku();
        B<RadioButton>(s).IsChecked = true;
        if (s == "mKart")
        {
            B<TextBlock>("lblKart").Text = "Intel(R) Wi-Fi 6 AX200 160MHz, sürücü (örnek)";
            var secim = new List<string> { "Disabled", "Enabled" };
            var ham = new List<HamAyar>();
            foreach (var n in new[] { "802.11a/b/g Wireless Mode", "Channel Width for 5GHz", "Preferred Band", "Roaming Aggressiveness", "Double Connect Technology", "Packet Coalescing", "Wake on Magic Packet" })
                ham.Add(new HamAyar { Ad = n, Secili = "Enabled", Degerler = secim });
            ham[0].Degerler = new List<string> { "6. Dual Band 802.11a/b/g" }; ham[0].Secili = ham[0].Degerler[0];
            ham[1].Degerler = new List<string> { "Auto", "20MHz Only" }; ham[1].Secili = "Auto";
            ham[2].Degerler = new List<string> { "3. Prefer 5GHz band" }; ham[2].Secili = ham[2].Degerler[0];
            ham[3].Degerler = new List<string> { "3. Medium" }; ham[3].Secili = "3. Medium";
            kartTum = Ozellik.Hazirla(ham); KartSuz();
        }
    }
#endif

    // ---------- genel ----------
    public void Yaz(string m)
    {
        if (!w.Dispatcher.CheckAccess()) { w.Dispatcher.BeginInvoke(new Action(() => Yaz(m))); return; }
        string satir = DateTime.Now.ToString("HH:mm:ss") + "  " + m;
        var k = B<TextBox>("kutu"); k.AppendText(satir + "\r\n"); k.ScrollToEnd();
        B<TextBlock>("lblMesaj").Text = m;
        try { File.AppendAllText(Path.Combine(klasor, "kayit.log"), satir + "\r\n", Encoding.UTF8); } catch { }
    }

    void Rapor()
    {
        var k = new StringBuilder();
        Action<string, Func<string>> ekle = (baslik, f) =>
        {
            k.AppendLine().AppendLine("== " + baslik + " ==");
            try { k.AppendLine(f()); } catch (Exception ex) { k.AppendLine("alınamadı: " + ex.Message); }
        };
        ekle("Windows", () => Environment.OSVersion.VersionString + (Environment.Is64BitOperatingSystem ? " 64 bit" : ""));
        ekle("Ağ kartları", () => string.Join("\r\n", NetworkInterface.GetAllNetworkInterfaces().Select(n => n.Name + " | " + n.Description + " | " + n.OperationalStatus)));
        ekle("Wi-Fi sürücüsü", () => Sistem.Calistir("netsh.exe", "wlan show drivers"));
        ekle("Mobil erişim noktası", () => Nokta.Bilgi());
        ekle("Şifresiz ağ izni", () => Izin.Acik() ? "açık" : "kapalı");
        ekle("Son kayıtlar", () =>
        {
            var satir = File.ReadAllLines(Path.Combine(klasor, "kayit.log"), Encoding.UTF8);
            return string.Join("\r\n", satir.Skip(Math.Max(0, satir.Length - 150)));
        });
        string yol = Path.Combine(klasor, "rapor.txt");
        File.WriteAllText(yol, k.ToString(), Encoding.UTF8);
        Process.Start("explorer.exe", "/select,\"" + yol + "\"");
        Yaz("Rapor hazır: rapor.txt");
    }

    // Uzun isleri arayuzu dondurmadan, sirayla calistirir
    async Task Is(string mesaj, Action is_, bool sonraYenile)
    {
        Yaz(mesaj);
        mesgul = true; B<Button>("btnGuc").IsEnabled = false;
        await kilit.WaitAsync();
        try { await Task.Run(is_); }
        catch (Exception ex) { Yaz("Hata: " + ex.Message); }
        finally { kilit.Release(); mesgul = false; B<Button>("btnGuc").IsEnabled = true; }
        SanalDurum();
        if (sonraYenile) await Yenile();
    }

    void Formdan()
    {
        ayar.ad = B<TextBox>("txtAd").Text.Trim(); ayar.sifre = B<TextBox>("txtSifre").Text;
        ayar.bant = B<RadioButton>("b5").IsChecked == true ? "5 GHz" : B<RadioButton>("b24").IsChecked == true ? "2.4 GHz" : "Otomatik";
        ayar.guvenlik = B<RadioButton>("gAcik").IsChecked == true ? "acik" : B<RadioButton>("g3").IsChecked == true ? "wpa3" : B<RadioButton>("gGecis").IsChecked == true ? "gecis" : "wpa2";
        ayar.otoAc = B<CheckBox>("chkOto").IsChecked == true;
    }
    void Oku()
    {
        try
        {
            string y = Path.Combine(klasor, "ayarlar.json");
            if (File.Exists(y)) ayar = new JavaScriptSerializer().Deserialize<Kayitli>(File.ReadAllText(y, Encoding.UTF8)) ?? new Kayitli();
        }
        catch { ayar = new Kayitli(); }
    }
    void Kaydet()
    {
        try { File.WriteAllText(Path.Combine(klasor, "ayarlar.json"), new JavaScriptSerializer().Serialize(ayar), Encoding.UTF8); }
        catch (Exception ex) { Yaz("Ayar kaydedilemedi: " + ex.Message); }
    }

    bool AcikSecili { get { return B<RadioButton>("gAcik").IsChecked == true; } }

    void GuvenlikGoster()
    {
        bool acik = AcikSecili, izin = Izin.Acik() || ayar.izinAcildi;
        var gorunum = acik ? Visibility.Collapsed : Visibility.Visible;
        B<TextBlock>("lblSifre").Visibility = gorunum; B<TextBox>("txtSifre").Visibility = gorunum;
        foreach (var n in new[] { "b24", "b5", "bOto" }) B<RadioButton>(n).IsEnabled = !acik;
        if (acik) B<RadioButton>("bOto").IsChecked = true;
        var btn = B<Button>("btnIzin");
        btn.Visibility = acik ? Visibility.Visible : Visibility.Collapsed;
        btn.Content = izin ? "Windows iznini geri kapat" : "Windows'ta şifresiz iznini aç";
        var lbl = B<TextBlock>("lblGuvenlik");
        lbl.Text = acik ? "Deneysel. Yakındaki herkes bağlanıp bu PC'ye ulaşabilir." + (izin ? "" : " Önce izni aç, sonra PC'yi yeniden başlat.")
                 : Environment.OSVersion.Version.Build >= 26100 ? "" : "WPA2 = WPA2-PSK. WPA3 için Win 11 24H2.";
        lbl.Visibility = lbl.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        HalkaCiz(sonAcik);
        QrCiz();
    }

    async Task IzinBas()
    {
        if (mesgul) return;
        bool kapat = Izin.Acik() || ayar.izinAcildi;
        bool oldu = false;
        await Is(kapat ? "İzin kapatılıyor..." : "Windows izni açılıyor...", () => { Izin.Ayarla(kapat ? 0 : 1); oldu = true; }, false);
        if (oldu)
        {
            ayar.izinAcildi = !kapat; Formdan(); Kaydet();
            Yaz(kapat ? "İzin kapatıldı." : "İzin açıldı. Şimdi bilgisayarı yeniden başlat.");
        }
        GuvenlikGoster();
    }

    void QrCiz()
    {
        string ad = B<TextBox>("txtAd").Text.Trim(), s = B<TextBox>("txtSifre").Text;
        var img = B<Image>("imgQr"); var lbl = B<TextBlock>("lblQr");
        if (AcikSecili) s = null;
        if (ad.Length == 0 || (s != null && s.Length < 8)) { img.Source = null; qrMetni = ""; lbl.Text = "Ağ adı ve şifre yazınca telefonun okutacağı kod burada çıkar"; return; }
        string metin = Qr.WifiMetni(ad, s);
        if (metin == qrMetni) return;
        var m = Qr.Uret(metin);
        if (m == null) { img.Source = null; lbl.Text = "Ad/şifre kod için çok uzun"; return; }
        int n = m.GetLength(0), k = n + 4, olcek = 8, en = k * olcek;
        var px = new byte[en * en];
        for (int y = 0; y < en; y++) for (int x = 0; x < en; x++)
        {
            int mx = x / olcek - 2, my = y / olcek - 2;
            px[y * en + x] = (byte)(mx >= 0 && my >= 0 && mx < n && my < n && m[my, mx] ? 0 : 255);
        }
        img.Source = BitmapSource.Create(en, en, 96, 96, PixelFormats.Gray8, null, px, en);
        qrMetni = metin; lbl.Text = "Telefonun kamerasını koda tut";
    }

    async Task GucBas()
    {
        if (mesgul) return;
        Formdan();
        bool acik = false;
        try { acik = Nokta.Acik(); } catch (Exception ex) { Yaz(ex.Message); }
        if (acik) await Is("Kapatılıyor...", () => { EngelleriTemizle(); Nokta.Durdur(); Nokta.Yaz("Ağ kapatıldı."); }, true);
        else
        {
            if (ayar.ad.Length == 0) { Yaz("Ağ adı boş olamaz."); return; }
            if (ayar.guvenlik != "acik" && ayar.sifre.Length < 8) { Yaz("Şifre en az 8 karakter olmalı."); return; }
            Kaydet();
            B<TextBlock>("lblDurum").Text = "Açılıyor...";
            string ad = ayar.ad, sifre = ayar.sifre, bant = ayar.bant, guvenlik = ayar.guvenlik;
            await Is("Açılıyor...", () => { EngelleriTemizle(); if (!Nokta.Baslat(ad, sifre, bant, guvenlik)) Nokta.Yaz("Ağ açılamadı. Ayrıntı Kayıt sayfasında."); }, true);
        }
    }

    void EngelleriTemizle()
    {
        var kart = Sistem.NoktaKarti();
        int index = kart == null ? 0 : kart.GetIPProperties().GetIPv4Properties().Index;
        foreach (var k in uygulanan.ToList()) Sistem.EngelSil(k.Key, k.Value, index);
        uygulanan.Clear(); sonIp.Clear();
    }

    long oncekiGiden = -1, oncekiGelen; DateTime oncekiAn; string sonHata = "";
    string Hiz(NetworkInterface kart)
    {
        var s = kart.GetIPv4Statistics(); var an = DateTime.UtcNow;
        double sn = (an - oncekiAn).TotalSeconds; string yazi = "";
        if (oncekiGiden >= 0 && sn > 0.5 && s.BytesSent >= oncekiGiden && s.BytesReceived >= oncekiGelen)
            yazi = "Cihazlara " + Boyut((s.BytesSent - oncekiGiden) / sn) + "/sn, cihazlardan " + Boyut((s.BytesReceived - oncekiGelen) / sn) + "/sn";
        oncekiGiden = s.BytesSent; oncekiGelen = s.BytesReceived; oncekiAn = an;
        return yazi;
    }
    static string Boyut(double b) { return b >= 1048576 ? (b / 1048576).ToString("0.0") + " MB" : (b / 1024).ToString("0") + " KB"; }

    class Durum { public string Hiz; public bool Acik; public string Adres; public Dictionary<string, Gorulen> Gorulenler = new Dictionary<string, Gorulen>(); }

    async Task Yenile()
    {
        if (!await kilit.WaitAsync(0)) return;
        Durum d = null;
        var engelli = new HashSet<string>(ayar.engellenen.Keys);
        try { d = await Task.Run(() => Topla(engelli)); }
        catch (Exception ex) { if (ex.Message != sonHata) { sonHata = ex.Message; Yaz("Yenileme hatası: " + ex.Message); } }
        finally { kilit.Release(); }
        if (d != null && !mesgul) Goster(d);
    }

    Durum Topla(HashSet<string> engelli)
    {
        var d = new Durum { Acik = Nokta.Acik() };
        if (!d.Acik)
        {
            if (uygulanan.Count > 0) EngelleriTemizle();   // ag disaridan kapatildiysa kurallar kalmasin
            oncekiGiden = -1;
            return d;
        }
        var kart = Sistem.NoktaKarti();
        int index = 0; var komsu = new Dictionary<string, string>();
        if (kart != null) { index = kart.GetIPProperties().GetIPv4Properties().Index; d.Adres = Sistem.Ipv4(kart); d.Hiz = Hiz(kart); komsu = Sistem.Komsular(index); }
        d.Gorulenler = Nokta.Istemciler(komsu);
        foreach (var k in uygulanan)   // engellenen cihaz komsu tablosunda gorunmez
            if (Nokta.YedekMi && !d.Gorulenler.ContainsKey(k.Key)) d.Gorulenler[k.Key] = new Gorulen { Ip = k.Value };

        // engeli kaldirilanlar
        foreach (var k in uygulanan.ToList())
            if (!engelli.Contains(k.Key)) { Sistem.EngelSil(k.Key, k.Value, index); uygulanan.Remove(k.Key); }

        foreach (var g in d.Gorulenler)
        {
            if (g.Value.Ip == null) sonIp.TryGetValue(g.Key, out g.Value.Ip);
            if (g.Value.Ip == null) continue;
            sonIp[g.Key] = g.Value.Ip;
            if (index == 0) continue;
            string eski;
            if (engelli.Contains(g.Key))
            {
                if (uygulanan.TryGetValue(g.Key, out eski) && eski == g.Value.Ip) continue;
                try
                {
                    if (eski != null) Sistem.EngelSil(g.Key, eski, index);
                    Sistem.Engelle(g.Key, g.Value.Ip, index); uygulanan[g.Key] = g.Value.Ip;
                    Nokta.Yaz("Engellendi: " + g.Value.Ip);
                }
                catch (Exception ex) { Nokta.Yaz("Engellenemedi (" + g.Value.Ip + "): " + ex.Message); }
            }
            else   // engelli bir cihazin eski IP'si baskasina verildiyse engeli kaldir
                foreach (var k in uygulanan.Where(u => u.Value == g.Value.Ip).ToList()) { Sistem.EngelSil(k.Key, k.Value, index); uygulanan.Remove(k.Key); }
        }
        return d;
    }

    void Goster(Durum d)
    {
        ((System.Windows.Shapes.Ellipse)w.FindName("isik")).Fill = Renk(d.Acik ? "#FFB238" : "#48529A");
        var guc = B<Button>("btnGuc");
        guc.Background = Renk(d.Acik ? "#FFB238" : "#343D78");
        guc.Foreground = Renk(d.Acik ? "#151A3B" : "#EEF0FF");
        B<TextBlock>("lblKisa").Text = d.Acik ? "Yayında" : "Kapalı";
        B<TextBlock>("lblDurum").Text = d.Acik ? B<TextBox>("txtAd").Text : "Kapalı";
        B<TextBlock>("lblAlt").Text = !d.Acik ? "Açmak için ortadaki düğmeye bas"
            : (d.Gorulenler.Count == 0 ? "Yayında, henüz bağlanan yok" : "Yayında, " + d.Gorulenler.Count + " cihaz bağlı") + (Nokta.YedekMi ? " (yedek yöntem)" : "");
        B<TextBlock>("lblAdres").Text = d.Adres == null ? "" : "Bu PC'nin adresi: " + d.Adres;
        sonAcik = d.Acik; HalkaCiz(d.Acik);
        B<TextBlock>("lblHiz").Text = d.Hiz ?? "";

        var satirlar = new List<Cihaz>();
        foreach (var mac in d.Gorulenler.Keys.Concat(ayar.engellenen.Keys).Distinct().OrderBy(x => x))
        {
            Gorulen g; d.Gorulenler.TryGetValue(mac, out g);
            string ad;
            if (!ayar.takma.TryGetValue(mac, out ad)) ad = g != null ? g.Ad : null;
            if (string.IsNullOrEmpty(ad)) ayar.engellenen.TryGetValue(mac, out ad);
            if (string.IsNullOrEmpty(ad)) ad = "Cihaz";
            bool engel = ayar.engellenen.ContainsKey(mac);
            string yazi = string.Join(":", Enumerable.Range(0, mac.Length / 2).Select(i => mac.Substring(i * 2, 2)));
            satirlar.Add(new Cihaz
            {
                Mac = mac, Ad = ad, Harf = System.Globalization.StringInfo.GetNextTextElement(ad).ToUpper(),
                Alt = (g != null && g.Ip != null ? g.Ip + "     " : "") + yazi,
                Durum = engel ? "Engelli" : "Bağlı", DurumRenk = engel ? "#FF7A7A" : "#FFB238",
                Dugme = engel ? "Engeli kaldır" : "Engelle", DugmeRenk = engel ? "#C9CEF5" : "#FF7A7A"
            });
        }
        DugumCiz(d.Acik ? satirlar.Where(c => d.Gorulenler.ContainsKey(c.Mac)).ToList() : new List<Cihaz>());
        string ozet = string.Join("|", satirlar.Select(c => c.Mac + c.Ad + c.Alt + c.Durum));
        if (ozet != listeOzeti)
        {
            listeOzeti = ozet;
            var l = B<ListBox>("liste"); var sec = l.SelectedItem as Cihaz;
            l.ItemsSource = satirlar;
            if (sec != null) l.SelectedItem = satirlar.FirstOrDefault(c => c.Mac == sec.Mac);
        }
        B<TextBlock>("lblBos").Visibility = satirlar.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        B<TextBlock>("lblSayi").Text = "Cihazlar (" + d.Gorulenler.Count + " bağlı)";
        B<RadioButton>("mCihaz").Content = d.Gorulenler.Count > 0 ? "Cihazlar  (" + d.Gorulenler.Count + ")" : "Cihazlar";
    }

    // ---------- yayin alani ----------
    const double Mx = 260, My = 215;          // alanin merkezi
    string halkaOzeti = "", dugumOzeti = "";

    // Halka araligi banda gore degisir: 5 GHz dalgasi daha kisa, halkalar daha sik
    void HalkaCiz(bool acik)
    {
        string bant = B<RadioButton>("b5").IsChecked == true ? "5" : B<RadioButton>("b24").IsChecked == true ? "2" : "o";
        B<TextBlock>("lblBant").Text = AcikSecili ? "Şifresiz ağda bant seçilemiyor." : bant == "5" ? "Daha hızlı, menzili daha kısa." : bant == "2" ? "Daha uzağa gider, daha yavaş." : "Windows uygun bandı kendi seçer.";
        string ozet = acik + bant;
        if (ozet == halkaOzeti) return;
        bool yeniAcildi = acik && !halkaOzeti.StartsWith("True");
        halkaOzeti = ozet;
        var c = B<Canvas>("halka"); c.Children.Clear();
        int n = bant == "5" ? 6 : bant == "2" ? 3 : 4;
        for (int i = 0; i < n; i++)
        {
            double yari = 62 + (i + 1) * (148.0 / n);
            double gorunurluk = acik ? 0.85 - i * (0.65 / n) : 0.75 - i * (0.5 / n);
            var firca = new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(acik ? "#FFB238" : "#48529A")) { Opacity = gorunurluk };
            var h = new System.Windows.Shapes.Ellipse
            {
                Width = yari * 2, Height = yari * 2, Stroke = firca, StrokeThickness = 2,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5)
            };
            Canvas.SetLeft(h, Mx - yari); Canvas.SetTop(h, My - yari); c.Children.Add(h);
            if (yeniAcildi && SystemParameters.ClientAreaAnimation)      // acilinca bir kere disari yayilir
            {
                var t = new ScaleTransform(0.45, 0.45); h.RenderTransform = t; h.Opacity = 0;
                var bas = TimeSpan.FromMilliseconds(i * 90);
                var sure = TimeSpan.FromMilliseconds(520);
                var yay = new DoubleAnimation(0.45, 1, sure) { BeginTime = bas, EasingFunction = new CubicEase() };
                t.BeginAnimation(ScaleTransform.ScaleXProperty, yay);
                t.BeginAnimation(ScaleTransform.ScaleYProperty, yay);
                h.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, sure) { BeginTime = bas });
            }
        }
    }

    // Bagli cihazlar halkanin ustune esit araliklarla dizilir (uzaklik bilgisi yok)
    void DugumCiz(List<Cihaz> liste)
    {
        string ozet = string.Join("|", liste.Select(x => x.Mac + x.Ad + x.Durum));
        if (ozet == dugumOzeti) return;
        dugumOzeti = ozet;
        var c = B<Canvas>("dugumler"); c.Children.Clear();
        int goster = Math.Min(liste.Count, 8);
        for (int i = 0; i < goster; i++)
        {
            var cihaz = liste[i];
            bool fazla = liste.Count > 8 && i == 7;
            double aci = (-35 + i * (360.0 / goster)) * Math.PI / 180;
            var d = new Button
            {
                Style = (Style)w.FindResource("Dugum"),
                Tag = fazla ? "+" + (liste.Count - 7) : cihaz.Harf,
                Content = fazla ? "diğerleri" : cihaz.Durum == "Engelli" ? cihaz.Ad + "\nengelli" : cihaz.Ad,
                BorderBrush = Renk(cihaz.Durum == "Engelli" ? "#FF7A7A" : "#FFB238")
            };
            string mac = cihaz.Mac;
            d.Click += (o, e) =>
            {
                B<RadioButton>("mCihaz").IsChecked = true;
                var l = B<ListBox>("liste");
                l.SelectedItem = (l.ItemsSource as List<Cihaz>).FirstOrDefault(x => x.Mac == mac);
            };
            Canvas.SetLeft(d, Mx + 158 * Math.Cos(aci) - 60);
            Canvas.SetTop(d, My + 158 * Math.Sin(aci) - 22);
            c.Children.Add(d);
        }
    }

    void SanalDurum()
    {
        bool var_ = Sistem.SanalKartBul() != null;
        B<TextBlock>("lblSanal").Text = var_ ? "Kurulu" : "Kurulu değil";
        B<Button>("btnKur").IsEnabled = !var_; B<Button>("btnKaldir").IsEnabled = var_;
    }

    // ---------- kart ayarlari ----------
    List<Ayar> kartTum = new List<Ayar>();

    void KartSuz()
    {
        string ara = B<TextBox>("txtAra").Text.Trim();
        var liste = kartTum.Where(a => ara.Length == 0 ||
            (a.TrAd + " " + a.Ad + " " + a.Aciklama).IndexOf(ara, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
        string grup = null;
        foreach (var a in liste) { a.GrupGorunur = a.Grup != grup ? Visibility.Visible : Visibility.Collapsed; grup = a.Grup; a.Grup = Dil.C(a.Grup); }
        B<ItemsControl>("ayarlar").ItemsSource = liste;
    }

    async void KartOku()
    {
        var kart = Sistem.WifiKarti();
        var lbl = B<TextBlock>("lblKart");
        if (kart == null) { lbl.Text = "Wi-Fi kartı bulunamadı."; kartTum = new List<Ayar>(); KartSuz(); return; }
        lbl.Text = kart.Description + ", okunuyor...";
        string ad = kart.Name, json = "", surum = "";
        try
        {
            await Task.Run(() =>
            {
                surum = Sistem.Ps("(Get-NetAdapter -Name " + Sistem.Tirnak(ad) + ").DriverVersion");
                json = Sistem.Ps("$x=@(Get-NetAdapterAdvancedProperty -Name " + Sistem.Tirnak(ad) + " | Where-Object { $_.DisplayName } | ForEach-Object { @{ Ad=$_.DisplayName; Anahtar=$_.RegistryKeyword; Secili=$_.DisplayValue; Degerler=@($_.ValidDisplayValues | Where-Object { $_ }); Min=$_.NumericParameterMinValue; Max=$_.NumericParameterMaxValue } }); ConvertTo-Json -InputObject $x -Depth 4");
            });
            var ham = string.IsNullOrEmpty(json) ? new List<HamAyar>() : new JavaScriptSerializer().Deserialize<List<HamAyar>>(json);
            kartTum = Ozellik.Hazirla(ham); KartSuz();
            lbl.Text = kart.Description + ", sürücü " + surum + ", " + kartTum.Count + " ayar";
        }
        catch (Exception ex) { lbl.Text = kart.Description; Yaz("Kart ayarları okunamadı: " + ex.Message); }
    }

    async Task KartYaz(bool sifirla)
    {
        var kart = Sistem.WifiKarti();
        if (kart == null || kartTum.Count == 0) return;
        var degisen = kartTum.Where(a => a.Yeni != a.Eski).ToList();
        if (sifirla)
        {
            if (MessageBox.Show(Dil.C("Bütün kart ayarları sürücünün varsayılanına dönecek. Wi-Fi kısa süre kopar. Devam edilsin mi?"),
                "Erişim Noktası", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        }
        else if (degisen.Count == 0) { Yaz("Değişiklik yok."); return; }
        foreach (var a in degisen.Where(a => !sifirla && a.Degerler.Count == 0))
        {
            long sayi;
            if (a.Aralik != null && !long.TryParse(a.Yeni, out sayi)) { Yaz(a.TrAd + ": sayı yazman gerekiyor (" + a.Aralik + ")."); return; }
        }
        string ad = kart.Name;
        await Is(sifirla ? "Varsayılana döndürülüyor..." : "Ayarlar uygulanıyor...", () =>
        {
            if (Nokta.Acik()) { Nokta.Yaz("Önce ağı kapat."); return; }
            var k = new StringBuilder();
            string bas = "-Name " + Sistem.Tirnak(ad);
            if (sifirla) k.Append("Reset-NetAdapterAdvancedProperty " + bas + " -DisplayName '*' -NoRestart;");
            else foreach (var a in degisen)
                k.Append("Set-NetAdapterAdvancedProperty " + bas + (a.Degerler.Count > 0
                    ? " -DisplayName " + Sistem.Tirnak(a.Ad) + " -DisplayValue " + Sistem.Tirnak(a.Yeni)
                    : " -RegistryKeyword " + Sistem.Tirnak(a.Anahtar) + " -RegistryValue " + Sistem.Tirnak(a.Yeni)) + " -NoRestart;");
            k.Append("Restart-NetAdapter " + bas);
            Sistem.Ps(k.ToString());
            Nokta.Yaz("Ayarlar uygulandı, kart yeniden başlatıldı.");
        }, false);
        await Task.Delay(2500);
        KartOku();
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    async void AygitOku()
    {
        var p = B<StackPanel>("pnlAygit");
        if (p.Children.Count == 0) p.Children.Add(new TextBlock { Text = "Okunuyor..." });
        try
        {
            Aygit.Bilgi x = null;
            await Task.Run(() => x = Aygit.Oku());
            Aygit.Ciz(p, x, AygitDegistir);
        }
        catch (Exception ex) { p.Children.Clear(); p.Children.Add(new TextBlock { Text = "Okunamadı: " + ex.Message, TextWrapping = TextWrapping.Wrap }); }
    }

    async void AygitDegistir(string komut)
    {
        if (!mesgul)
            await Is("Uygulanıyor...", () =>
            {
                if (Nokta.Acik()) { Nokta.Yaz("Önce ağı kapat."); return; }
                Sistem.Ps(komut);
                Nokta.Yaz("Tamam.");
            }, false);
        await Task.Delay(1500);
        AygitOku();
    }

    // Explorer sorgulu (?q=) adresleri acamiyor; gecici bir .url kisayolu ile ac
    void LinkAc(string adres)
    {
        try
        {
            if (adres.Contains("?"))
            {
                var dosya = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ErisimNoktasi-link.url");
                System.IO.File.WriteAllText(dosya, "[InternetShortcut]\r\nURL=" + adres + "\r\n");
                adres = dosya;
            }
            System.Diagnostics.Process.Start("explorer.exe", "\"" + adres + "\"");
        }
        catch (Exception ex) { Yaz("Link açılamadı: " + ex.Message); }
    }

    void DilKur()
    {
        var cb = B<ComboBox>("cbDil");
        foreach (var a in Dil.Adlar) cb.Items.Add(a);
#if DEMO
        ayar.dil = Environment.GetEnvironmentVariable("NOKTA_DIL") ?? ayar.dil;
#endif
        var saat = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        saat.Tick += (o, e) => Dil.Gez(w);
        Action sec = () =>
        {
            Dil.Secili = Math.Max(0, cb.SelectedIndex);
            ayar.dil = Dil.Kodlar[Dil.Secili];
            Ozellik.Turkce = Dil.Secili == 0;
            w.FlowDirection = ayar.dil == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            B<Image>("imgQr").FlowDirection = FlowDirection.LeftToRight;
            Dil.Gez(w);
        };
        cb.SelectedIndex = Math.Max(0, Array.IndexOf(Dil.Kodlar, ayar.dil));
        sec();
        cb.SelectionChanged += (o, e) => { sec(); Kaydet(); if (B<FrameworkElement>("sKart").Visibility == Visibility.Visible) KartOku(); };
        saat.Start();
    }

    async Task SurucuBak()
    {
        var btn = B<Button>("btnSurucu"); var lbl = B<TextBlock>("lblSurucu"); var pnl = B<WrapPanel>("pnlLink");
        btn.IsEnabled = false; pnl.Children.Clear();
        lbl.Visibility = Visibility.Visible; lbl.Text = "Bakılıyor...";
        try
        {
            Surucu.Sonuc r = null;
#if DEMO
            await Task.Run(() => r = Surucu.Denetle("Intel(R) Wi-Fi 6 AX200 160MHz", "PCI\\VEN_8086&DEV_2723", "23.60.1.2"));
#else
            var kart = Sistem.WifiKarti();
            if (kart == null) { lbl.Text = "Wi-Fi kartı bulunamadı."; return; }
            string ad = kart.Name, aciklama = kart.Description;
            await Task.Run(() =>
            {
                var p = Sistem.Ps("$a=Get-NetAdapter -Name " + Sistem.Tirnak(ad) + "; $a.PnPDeviceID; $a.DriverVersion")
                    .Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToArray();
                r = Surucu.Denetle(aciklama, p.Length > 0 ? p[0] : "", p.Length > 1 ? p[1] : "");
            });
#endif
            lbl.Text = r.Metin;
            foreach (var l in r.Linkler)
            {
                string adres = l.Value;
                var d = new Button { Content = l.Key, Margin = new Thickness(0, 8, 8, 0), Padding = new Thickness(10, 6, 10, 6), ToolTip = adres };
                // Program yonetici olarak calisiyor; explorer uzerinden acinca tarayici normal yetkiyle acilir
                d.Click += (o, e) => LinkAc(adres);
                pnl.Children.Add(d);
            }
        }
        catch (Exception ex) { lbl.Text = "Sürücü kontrol edilemedi: " + ex.Message; }
        finally { btn.IsEnabled = true; }
    }

    void KoyuBaslik()
    {
        try { var h = new WindowInteropHelper(w).Handle; int evet = 1; if (DwmSetWindowAttribute(h, 20, ref evet, 4) != 0) DwmSetWindowAttribute(h, 19, ref evet, 4); } catch { }
    }

    [STAThread]
    static void Main()
    {
        bool ilk;
        using (new Mutex(true, "Global\\ErisimNoktasiUygulamasi", out ilk))
        {
            if (!ilk) { MessageBox.Show("Program zaten açık.", "Erişim Noktası"); return; }
            try { new Uygulama().Calis(); }
            catch (Exception ex)
            {
                try { File.AppendAllText(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "kayit.log"), DateTime.Now + " " + ex + "\r\n"); } catch { }
                MessageBox.Show(ex.Message, "Erişim Noktası - hata");
            }
        }
    }
}
