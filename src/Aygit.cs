using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;

// Aygit Yoneticisi / Denetim Masasi'ndaki bilgiler: surucu bilgisi, ag bilesenleri, guc yonetimi, kart yetenekleri
static class Aygit
{
    public class Secenek { public string kod { get; set; } public string ad { get; set; } public string deger { get; set; } }
    public class Bilgi
    {
        public string ad { get; set; } public string aciklama { get; set; } public string durum { get; set; }
        public string kimlik { get; set; } public string mac { get; set; } public string surum { get; set; }
        public string tarih { get; set; } public string saglayici { get; set; } public string inf { get; set; }
        public string uretici { get; set; }
        public Secenek[] guc { get; set; } public Secenek[] bag { get; set; }
        public string yetenek;
    }

    static readonly Dictionary<string, string> Guc = new Dictionary<string, string> {
        {"AllowComputerToTurnOffDevice", "Güç tasarrufu için bilgisayar kartı kapatabilsin"},
        {"DeviceSleepOnDisconnect", "Bağlantı kopunca kart uyusun"},
        {"WakeOnMagicPacket", "Sihirli paketle bilgisayarı uyandır"},
        {"WakeOnPattern", "Belirli ağ paketiyle uyandır"},
        {"SelectiveSuspend", "Boştayken kartı askıya al"},
        {"ArpOffload", "Uykuda ARP yanıtını kart versin"},
        {"NSOffload", "Uykuda IPv6 komşu yanıtını kart versin"},
        {"RsnRekeyOffload", "Uykuda Wi-Fi anahtarını kart yenilesin"},
        {"D0PacketCoalescing", "Paketleri biriktirip işlemciyi az uyandır"}
    };

    static readonly Dictionary<string, string> Bag = new Dictionary<string, string> {
        {"ms_tcpip", "IPv4. Kapatırsan internet ve erişim noktası çalışmaz."},
        {"ms_tcpip6", "IPv6."},
        {"ms_msclient", "Ağdaki paylaşımlı klasörlere ve yazıcılara bağlanma."},
        {"ms_server", "Bu PC'deki dosya ve yazıcıları paylaşma."},
        {"ms_pacer", "Ağ trafiğine öncelik verme (QoS)."},
        {"ms_lltdio", "Ağ haritası için keşif (istek gönderen)."},
        {"ms_rspndr", "Ağ haritası için keşif (yanıt veren)."},
        {"ms_lldp", "Komşu ağ cihazlarını tanıma."},
        {"ms_implat", "Birden fazla kartı birleştirme protokolü."}
    };

    public static Bilgi Oku()
    {
#if DEMO
        return new Bilgi { ad = "Wi-Fi", aciklama = "Intel(R) Wi-Fi 6 AX200 160MHz", durum = "Up", kimlik = "PCI\\VEN_8086&DEV_2723&SUBSYS_00848086",
            mac = "AA-BB-CC-00-11-22", surum = "23.60.1.2", tarih = "2024-01-01", saglayici = "Intel", inf = "oem12.inf", uretici = "Intel Corporation",
            guc = new[] { new Secenek { kod = "AllowComputerToTurnOffDevice", deger = "Enabled" }, new Secenek { kod = "WakeOnMagicPacket", deger = "Disabled" }, new Secenek { kod = "SelectiveSuspend", deger = "Unsupported" } },
            bag = new[] { new Secenek { kod = "ms_tcpip", ad = "İnternet Protokolü Sürüm 4 (TCP/IPv4)", deger = "True" }, new Secenek { kod = "ms_server", ad = "Dosya ve Yazıcı Paylaşımı", deger = "False" } },
            yetenek = "    Radyo türleri desteği     : 802.11b 802.11g 802.11n 802.11ac 802.11ax" };
#else
        string json = Sistem.Ps(
            "$a=Get-NetAdapter -Physical | Where-Object { $_.PhysicalMediaType -match '802\\.11' } | Select-Object -First 1;" +
            "if(-not $a){return};" +
            "$d=Get-CimInstance Win32_PnPSignedDriver | Where-Object { $_.DeviceID -eq $a.PnPDeviceID } | Select-Object -First 1;" +
            "$p=Get-NetAdapterPowerManagement -Name $a.Name -ErrorAction SilentlyContinue;" +
            "$g=@(); if($p){ foreach($n in 'AllowComputerToTurnOffDevice','DeviceSleepOnDisconnect','WakeOnMagicPacket','WakeOnPattern','SelectiveSuspend','ArpOffload','NSOffload','RsnRekeyOffload','D0PacketCoalescing'){ if($null -ne $p.$n){ $g+=@{kod=$n;deger=\"$($p.$n)\"} } } };" +
            "$b=@(Get-NetAdapterBinding -Name $a.Name -ErrorAction SilentlyContinue | ForEach-Object { @{kod=$_.ComponentID;ad=$_.DisplayName;deger=\"$($_.Enabled)\"} });" +
            "@{ad=$a.Name;aciklama=$a.InterfaceDescription;durum=\"$($a.Status)\";kimlik=$a.PnPDeviceID;mac=$a.MacAddress;surum=$a.DriverVersion;tarih=\"$($a.DriverDate)\";saglayici=$a.DriverProvider;inf=$d.InfName;uretici=$d.Manufacturer;guc=$g;bag=$b} | ConvertTo-Json -Depth 3 -Compress");
        if (string.IsNullOrWhiteSpace(json)) return null;
        var x = new JavaScriptSerializer().Deserialize<Bilgi>(json.Trim().TrimStart('\uFEFF'));
        x.yetenek = Sistem.Calistir("netsh", "wlan show drivers");
        return x;
#endif
    }

    static TextBlock Yazi(string metin, bool soluk)
    {
        var t = new TextBlock { Text = metin, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) };
        if (soluk) t.Opacity = 0.65;
        return t;
    }

    static void Baslik(Panel p, string metin)
    {
        p.Children.Add(new TextBlock { Text = metin, FontSize = 16, Margin = new Thickness(0, 16, 0, 6),
            Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 178, 56)) });
    }

    static Button Dugme(Panel p, string metin, Action tikla)
    {
        var b = new Button { Content = metin, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(10, 7, 10, 7) };
        b.Click += (o, e) => tikla();
        p.Children.Add(b);
        return b;
    }

    static void Ac(string dosya, string arg)
    {
        try { Process.Start(dosya, arg); } catch (Exception ex) { MessageBox.Show("Açılamadı: " + ex.Message); }
    }

    static bool Onay(string soru) { return MessageBox.Show(Dil.C(soru), "Erişim Noktası", MessageBoxButton.YesNo) == MessageBoxResult.Yes; }

    // degistir(komut): komutu calistirip sayfayi yeniler
    public static void Ciz(Panel p, Bilgi x, Action<string> degistir)
    {
        p.Children.Clear();
        if (x == null) { p.Children.Add(Yazi("Wi-Fi kartı bulunamadı.", false)); return; }
        string ad = "-Name " + Sistem.Tirnak(x.ad);
        bool kapali = x.durum == "Disabled";

        Baslik(p, "Aygıt bilgisi");
        foreach (var s in new[] { "Kart: " + x.aciklama, "Durum: " + (kapali ? "Kapalı" : x.durum == "Up" ? "Bağlı" : x.durum == "Disconnected" ? "Açık, bağlı değil" : x.durum),
                 "Üretici: " + x.uretici, "Sürücü: " + x.saglayici + " " + x.surum + "  (" + x.tarih + ")", "INF dosyası: " + x.inf, "MAC adresi: " + x.mac, "Donanım kimliği: " + x.kimlik })
            p.Children.Add(Yazi(s, false));

        Baslik(p, "Aygıt işlemleri");
        var w = new WrapPanel(); p.Children.Add(w);
        Dugme(w, "Güncelle, geri al veya kaldır", () => Ac("rundll32.exe", "devmgr.dll,DeviceProperties_RunDLL /DeviceID \"" + x.kimlik + "\""));
        Dugme(w, kapali ? "Kartı aç" : "Kartı kapat", () =>
        {
            if (kapali) degistir("Enable-NetAdapter " + ad + " -Confirm:$false");
            else if (Onay("Wi-Fi kartı kapatılacak. Bu sayfadan tekrar açabilirsin. Devam?")) degistir("Disable-NetAdapter " + ad + " -Confirm:$false");
        });
        Dugme(w, "Kartı yeniden başlat", () => degistir("Restart-NetAdapter " + ad));
        Dugme(w, "Donanımı yeniden tara", () => degistir("pnputil /scan-devices"));
        Dugme(w, "Aygıt Yöneticisi", () => Ac("mmc.exe", "devmgmt.msc"));
        p.Children.Add(Yazi("Güncelleme ve kaldırma Windows'un kendi penceresinde yapılır (Sürücü sekmesi).", true));

        Baslik(p, "Ağ bileşenleri (aç / kapat)");
        foreach (var s in x.bag ?? new Secenek[0])
        {
            var k = s; string acik; Bag.TryGetValue(k.kod ?? "", out acik);
            var c = new CheckBox { Content = k.ad, IsChecked = k.deger == "True", Margin = new Thickness(0, 6, 0, 0), Foreground = System.Windows.Media.Brushes.White };
            c.Click += (o, e) =>
            {
                bool yeni = c.IsChecked == true;
                if (!yeni && !Onay(k.ad + " kapatılsın mı? " + (acik ?? ""))) { c.IsChecked = true; return; }
                degistir((yeni ? "Enable" : "Disable") + "-NetAdapterBinding " + ad + " -ComponentID " + Sistem.Tirnak(k.kod));
            };
            p.Children.Add(c);
            p.Children.Add(Yazi(acik ?? "Üçüncü parti bir bileşen. Neye ait olduğunu bilmiyorsan dokunma.", true));
        }

        Baslik(p, "Güç yönetimi");
        if (x.guc == null || x.guc.Length == 0) p.Children.Add(Yazi("Bu kart güç yönetimi bilgisi vermiyor.", true));
        foreach (var s in x.guc ?? new Secenek[0])
        {
            var k = s; string tr; if (!Guc.TryGetValue(k.kod, out tr)) tr = k.kod;
            if (k.deger != "Enabled" && k.deger != "Disabled") { p.Children.Add(Yazi(tr + ": desteklenmiyor", true)); continue; }
            var c = new CheckBox { Content = tr, IsChecked = k.deger == "Enabled", Margin = new Thickness(0, 6, 0, 0), Foreground = System.Windows.Media.Brushes.White };
            c.Click += (o, e) => degistir("Set-NetAdapterPowerManagement " + ad + " -" + k.kod + " " + (c.IsChecked == true ? "Enabled" : "Disabled"));
            p.Children.Add(c);
        }

        Baslik(p, "Kartın yetenekleri (Windows'un bildirdiği)");
        p.Children.Add(new TextBox { Text = x.yetenek, IsReadOnly = true, TextWrapping = TextWrapping.NoWrap,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"), HorizontalScrollBarVisibility = ScrollBarVisibility.Auto });
    }
}
