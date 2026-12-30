using System;
using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;

// Kurulu Wi-Fi surucusunu bilinen resmi surumle karsilastirir ve indirme sayfalarini verir.
// Emin olunamayan durumda "guncel" denmez.
static class Surucu
{
    const string Ax200Son = "24.20.2.1";      // AX200 icin Intel'in son surumu
    const string GenelBilinen = "24.90.0.3";  // Intel genel paket, Aralik 2026
    const string Ax200Sayfa = "https://www.intel.com/content/www/us/en/download/915475/intel-wireless-wi-fi-drivers-for-intel-wi-fi-6-ax200.html";
    const string GenelSayfa = "https://www.intel.com/content/www/us/en/download/19351/windows-10-and-windows-11-wi-fi-drivers-for-intel-wireless-adapters.html";
    const string Dsa = "https://www.intel.com/content/www/us/en/support/detect.html";

    public class Sonuc
    {
        public string Metin;
        public readonly List<KeyValuePair<string, string>> Linkler = new List<KeyValuePair<string, string>>();
        public void Link(string ad, string adres) { Linkler.Add(new KeyValuePair<string, string>(ad, adres)); }
    }

    static string InternettenBak()
    {
        try
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (var w = new Zamanli())
            {
                w.Headers["User-Agent"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) ErisimNoktasi";
                var m = Regex.Match(w.DownloadString(GenelSayfa), @"Wi-?Fi driver version\D{0,20}(\d{2}\.\d{1,3}\.\d+\.\d+)", RegexOptions.IgnoreCase);
                return m.Success ? m.Groups[1].Value : null;
            }
        }
        catch { return null; }
    }

    class Zamanli : WebClient
    {
        protected override WebRequest GetWebRequest(Uri a) { var r = base.GetWebRequest(a); r.Timeout = 8000; return r; }
    }

    public static Sonuc Denetle(string kartAdi, string donanim, string surum, string uretici)
    {
        var s = new Sonuc();
        kartAdi = kartAdi ?? ""; donanim = (donanim ?? "").ToUpperInvariant(); surum = (surum ?? "").Trim();
        bool intel = donanim.Contains("VEN_8086");
        bool ax200 = intel && donanim.Contains("DEV_2723");
        bool genel = intel && !ax200 && Regex.IsMatch(kartAdi, @"BE2\d\d|AX(101|201|203|210|211|221|231|411)\b|\b(9260|9461|9462|9560)\b");

        string son = null, kaynak = "";
        if (ax200) { son = Ax200Son; kaynak = "Intel AX200 için yeni sürüm yayınlamayı bıraktı; bu son sürüm."; }
        else if (genel)
        {
            son = InternettenBak();
            kaynak = son != null ? "Intel'in sayfasından şimdi okundu." : "Sayfa okunamadı; programdaki Aralık 2026 bilgisi. Linkten kontrol et.";
            son = son ?? GenelBilinen;
        }

        Version kurulu, yeni;
        if (son == null)
            s.Metin = "Kurulu sürücü: " + surum + ". Bu kart için güncel sürüm bilgim yok, aşağıdaki sayfalardan bak.";
        else if (!Version.TryParse(surum, out kurulu) || !Version.TryParse(son, out yeni))
            s.Metin = "Sürüm numarası okunamadı. Resmi son sürüm: " + son + ". " + kaynak;
        else if (kurulu < yeni)
            s.Metin = "GÜNCELLEME VAR. Kurulu: " + surum + ", resmi sürüm: " + son + ". " + kaynak;
        else if (kurulu == yeni)
            s.Metin = "Sürüm uyuşuyor, güncel: " + surum + ". " + kaynak;
        else
            s.Metin = "Kurulu sürüm (" + surum + ") bildiğim resmi sürümden (" + son + ") yeni; modlu sürücü de olabilir. " + kaynak;
        if (ax200) s.Metin += " Modlu (Killer) sürücü kurduysan numarası resmi sürümden farklı olabilir; çalışıyorsa acelesi yok.";

        if (intel)
        {
            s.Link("Intel sürücü sayfası", ax200 ? Ax200Sayfa : GenelSayfa);
            s.Link("Intel otomatik bulucu", Dsa);
        }
        var site = UreticiSayfasi(uretici);
        if (site != null) s.Link(uretici.Trim() + " destek", site);
        s.Link("Windows Update", "ms-settings:windowsupdate-optionalupdates");
        return s;
    }

    static string UreticiSayfasi(string u)
    {
        var n = (u ?? "").ToUpperInvariant();
        if (n.Contains("ACER")) return "https://www.acer.com/support";
        if (n.Contains("ASUS")) return "https://www.asus.com/support/";
        if (n.Contains("LENOVO")) return "https://pcsupport.lenovo.com";
        if (n.Contains("HEWLETT") || n == "HP") return "https://support.hp.com";
        if (n.Contains("DELL")) return "https://www.dell.com/support";
        if (n.Contains("MICRO-STAR") || n.Contains("MSI")) return "https://www.msi.com/support";
        return null;
    }
}
