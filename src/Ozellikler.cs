using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;

public class Secenek
{
    public string Ham, Tr;
    public override string ToString() { return Tr; }
}
public class HamAyar
{
    public string Ad, Anahtar, Secili;
    public List<string> Degerler;
    public object Min, Max;
}
public class Ayar
{
    public string Ad { get; set; }          // surucudeki asil ad
    public string Anahtar { get; set; }
    public string TrAd { get; set; }
    public string Aciklama { get; set; }
    public string Grup { get; set; }
    public Visibility GrupGorunur { get; set; }
    public string Eski { get; set; }
    public string Deger { get; set; }       // sayi girilen ayarlar
    public string Aralik { get; set; }
    public Secenek Secili { get; set; }
    public List<Secenek> Degerler { get; set; }
    public Visibility ListeGorunur { get { return Degerler.Count > 0 ? Visibility.Visible : Visibility.Collapsed; } }
    public Visibility KutuGorunur { get { return Degerler.Count > 0 ? Visibility.Collapsed : Visibility.Visible; } }
    public string Yeni { get { return Degerler.Count > 0 ? (Secili == null ? Eski : Secili.Ham) : (Deger ?? "").Trim(); } }
}

public static class Ozellik
{
    public static readonly string[] Gruplar = { "Kablosuz bağlantı", "Güç tasarrufu", "Uykudan uyandırma", "Performans ve işlemci yükü", "Diğer" };
    class Bilgi { public int Grup; public string Ad, Aciklama; }
    static readonly Dictionary<string, Bilgi> tablo = new Dictionary<string, Bilgi>(StringComparer.OrdinalIgnoreCase);
    static void E(string en, int grup, string ad, string aciklama) { tablo[en] = new Bilgi { Grup = grup, Ad = ad, Aciklama = aciklama }; }

    static Ozellik()
    {
        E("802.11a/b/g Wireless Mode", 0, "Eski Wi-Fi modu (a/b/g)", "Kartın hangi temel bantları kullanacağını seçer. Varsayılanda bırak; n, ac, ax bunun üstünde çalışır.");
        E("802.11n/ac/ax Wireless Mode", 0, "Hızlı Wi-Fi modu (n/ac/ax)", "Wi-Fi 4 (n), 5 (ac) ve 6 (ax) seçimi. En yüksek hız için ax kalsın. Eski bir modemle sorun olursa düşür.");
        E("Channel Width for 2.4GHz", 0, "2.4 GHz kanal genişliği", "Otomatik daha hızlı olabilir. Sadece 20 MHz, kalabalık ortamda daha kararlıdır.");
        E("Channel Width for 5GHz", 0, "5 GHz kanal genişliği", "Otomatik, karşı tarafa göre 20/40/80/160 MHz kullanır. 160 MHz için iki tarafın da desteklemesi gerekir.");
        E("Preferred Band", 0, "Tercih edilen bant", "PC bir ağa bağlanırken 2.4 mü 5 GHz mi öncelikli olsun. Kendi açtığın ağın bandı Yayın sayfasından seçilir.");
        E("Fat Channel Intolerant", 0, "Geniş kanala karşı uyar (2.4 GHz)", "Çevre ağlara 2.4 GHz'de 40 MHz kullanmamalarını söyler. Normalde kapalı kalır.");
        E("Mixed Mode Protection", 0, "Karışık ağ koruması", "Eski b/g cihazlarla aynı ortamda çakışmayı önler. Varsayılan RTS/CTS. 802.11n açıkken etkisi yoktur.");
        E("Roaming Aggressiveness", 0, "Daha iyi ağ arama isteği", "Sinyal zayıflayınca kartın başka erişim noktası aramaya ne kadar erken başlayacağı. Intel Orta'yı önerir.");
        E("Global BG Scan blocking", 0, "Arka planda ağ taramasını engelle", "Oyunda anlık takılma yapan taramaları durdurabilir (Her zaman). Sık yer değiştiriyorsan açma.");
        E("Channel-Load usage for AP Selection", 0, "Ağ seçerken kanal yoğunluğuna bak", "Bağlanacağı erişim noktasını seçerken kanalın ne kadar dolu olduğunu da hesaba katar.");
        E("Double Connect Technology", 0, "Çift bağlantı (Killer)", "İki banttan aynı anda bağlanma özelliği. Intel'e göre yalnız Windows 11'de ve destekleyen kartlarda çalışır; Win 10'da etkisi beklenmez.");
        E("Throughput Booster", 0, "Yükleme hızlandırıcı", "Paketleri art arda göndererek büyük yüklemeleri hızlandırır. Aynı ağdaki diğerlerini yavaşlatabilir.");
        E("Transmit Power", 0, "Yayın gücü", "Sinyalin gücü ve menzili. Varsayılan en yüksek. Yakın mesafede düşürmek paraziti ve tüketimi azaltır.");

        E("MIMO Power Save Mode", 1, "Çoklu anten güç tasarrufu", "Antenlerin ne kadar uykuya geçeceği. Hız düşükse SMPS kapalı seçeneğini dene.");
        E("Packet Coalescing", 1, "Paketleri biriktir", "Genel yayın paketlerinde işlemciyi daha seyrek uyandırır, güç tasarrufu sağlar.");
        E("Power Saving Mode", 1, "Güç tasarrufu modu", "Kartın güç kısması. Pilde tasarruf, prizde en yüksek performans daha az gecikme verir.");
        E("U-APSD support", 1, "Sesli görüşme güç tasarrufu (U-APSD)", "Sesli görüşme gibi trafikte tasarruf sağlar. Bazı modemlerde indirme hızını düşürür; varsayılan kapalı.");

        E("ARP offload for WoWLAN", 2, "Uykuda ARP cevapla", "PC uykudayken \"bu IP kimde\" sorularını kart cevaplar, PC uyanmaz.");
        E("NS offload for WoWLAN", 2, "Uykuda IPv6 komşu sorusunu cevapla", "ARP'nin IPv6 karşılığı. Kart cevaplar, PC uyanmaz.");
        E("GTK rekeying for WoWLAN", 2, "Uykuda şifreleme anahtarını yenile", "PC uykudayken ağın grup anahtarı değişirse kart günceller, bağlantı kopmaz.");
        E("Sleep on WoWLAN Disconnect", 2, "Ağ koparsa uykuda bırak", "Uyandırma bağlantısı koparsa kartı uyutur ya da bağlantıyı bırakır. Varsayılan kapalı.");
        E("Wake on Magic Packet", 2, "Sihirli paketle uyandır", "Ağdan özel bir paket gelince PC uykudan uyanır (Wake-on-LAN).");
        E("Wake on Pattern Match", 2, "Belirli trafikte uyandır", "Yeni bağlantı isteği gibi belirli paketler gelince PC'yi uyandırır. PC kendi kendine uyanıyorsa kapat.");

        E("DPC Driver Timeout", 3, "Sürücü işlem zaman aşımı", "Sürücünün arka plan işine ayrılan süre sınırı. Ne yaptığını bilmiyorsan dokunma.");
        E("Encapsulated Task Offload", 3, "Sanal ağ paketlerinde yükü karta ver", "Sanal makine tarzı sarmalanmış paketlerin hesaplarını kart yapar.");
        E("GSO Max Offload Size", 3, "Parçalanacak en büyük veri", "Karta tek seferde verilecek veri boyu sınırı. Varsayılanda bırak.");
        E("IPv4 Checksum Offload", 3, "IPv4 sağlama hesabını kart yapsın", "Paket doğrulama hesabını işlemci yerine kart yapar. Açık kalsın.");
        E("Large Send Offload v1 (IPv4)", 3, "Büyük veriyi kart parçalasın v1 (IPv4)", "Gönderilen büyük veriyi pakete bölme işini karta verir. İşlemci yükünü azaltır.");
        E("Large Send Offload v2 (IPv4)", 3, "Büyük veriyi kart parçalasın v2 (IPv4)", "Aynı işin yeni sürümü. Açık kalsın.");
        E("Large Send Offload v2 (IPv6)", 3, "Büyük veriyi kart parçalasın v2 (IPv6)", "Aynı işin IPv6 hali. Açık kalsın.");
        E("Maximum Number of RSS Queues", 3, "Alma kuyruğu sayısı", "Gelen trafiğin kaç işlemci kuyruğuna bölüneceği.");
        E("Receive Side Scaling", 3, "Gelen trafiği çekirdeklere dağıt", "Alma işini tek çekirdeğe bindirmez (RSS). Açık kalsın.");
        E("RSS Profile", 3, "RSS dağıtım şekli", "Gelen ağ işinin işlemci çekirdeklerine nasıl paylaştırılacağını seçer. Sorun yoksa olduğu gibi bırak. Tek işlemcili laptopta NUMA seçeneklerinin farkı beklenmez.");
        E("RSCv4", 3, "Gelen paketleri birleştir (IPv4)", "Kart küçük paketleri birleştirip verir, işlemci az yorulur. Gecikme sorununda kapatıp dene.");
        E("RSCv6", 3, "Gelen paketleri birleştir (IPv6)", "Aynısının IPv6 hali.");
        E("TCP Checksum Offload (IPv4)", 3, "TCP sağlama hesabı (IPv4)", "TCP doğrulama hesabını kart yapar.");
        E("TCP Checksum Offload (IPv6)", 3, "TCP sağlama hesabı (IPv6)", "TCP doğrulama hesabını kart yapar.");
        E("TCP Coalescing", 3, "TCP paketlerini birleştir", "Gelen küçük TCP paketlerini birleştirir.");
        E("TCP Connection Offload IPv4", 3, "TCP bağlantısını karta ver (IPv4)", "Bağlantı yönetimini karta devreder. Windows'ta artık pek kullanılmaz.");
        E("TCP Connection Offload IPv6", 3, "TCP bağlantısını karta ver (IPv6)", "Aynısının IPv6 hali.");
        E("UDP Checksum Offload (IPv4)", 3, "UDP sağlama hesabı (IPv4)", "UDP doğrulama hesabını kart yapar. Oyun trafiği çoğunlukla UDP'dir.");
        E("UDP Checksum Offload (IPv6)", 3, "UDP sağlama hesabı (IPv6)", "UDP doğrulama hesabını kart yapar.");
        E("UDP Coalescing Offload (URO)", 3, "Gelen UDP paketlerini birleştir (URO)", "İşlemci yükünü azaltır. Oyunda gecikme ya da paket sorunu olursa kapatıp dene.");
        E("UDP Segmentation Offload (IPv4)", 3, "UDP veriyi kart parçalasın (IPv4)", "Büyük UDP gönderimini kart böler.");
        E("UDP Segmentation Offload (IPV6)", 3, "UDP veriyi kart parçalasın (IPv6)", "Aynısının IPv6 hali.");

        // Baska markalarda (Realtek, MediaTek, Qualcomm, Broadcom) gecen adlar
        E("Wireless Mode", 0, "Wi-Fi modu", "Kartın hangi Wi-Fi standartlarını kullanacağı. Emin değilsen en kapsamlı olanda bırak.");
        E("Roaming Sensitivity", 0, "Daha iyi ağ arama isteği", "Sinyal zayıflayınca başka erişim noktası aramaya ne kadar erken başlayacağı.");
        E("Roaming Sensitivity Level", 0, "Daha iyi ağ arama isteği", "Sinyal zayıflayınca başka erişim noktası aramaya ne kadar erken başlayacağı.");
        E("Roaming Tendency", 0, "Daha iyi ağ arama isteği", "Sinyal zayıflayınca başka erişim noktası aramaya ne kadar erken başlayacağı.");
        E("Transmit Power Level", 0, "Yayın gücü", "Sinyalin gücü ve menzili.");
        E("Beamforming", 0, "Sinyali cihaza yönlendir (Beamforming)", "Karşı taraf da destekliyorsa sinyali o yöne güçlendirir.");
        E("MU-MIMO", 0, "Aynı anda çok cihaz (MU-MIMO)", "Destekleyen cihazlarla aynı anda veri alışverişi.");
        E("20/40 Coexistence", 0, "20/40 MHz birlikte yaşama", "Kalabalık 2.4 GHz'de komşu ağları rahatsız etmemek için geniş kanaldan vazgeçebilir.");
        E("Bandwidth", 0, "Kanal genişliği", "Geniş kanal daha hızlı, dar kanal kalabalık ortamda daha kararlıdır.");

        E("Jumbo Packet", 4, "Büyük paket (Jumbo)", "Normalden büyük paket boyu. Karşı taraf desteklemiyorsa sorun çıkarır.");
        E("Locally Administered Address", 4, "Elle MAC adresi", "Kartın MAC adresini değiştirir. Boş bırakırsan kendi adresi kullanılır.");
    }

    static readonly string[,] standart = {
        {"*JumboPacket", "Jumbo Packet"},
        {"*RSS", "Receive Side Scaling"},
        {"*RSSProfile", "RSS Profile"},
        {"*NumRssQueues", "Maximum Number of RSS Queues"},
        {"*IPChecksumOffloadIPv4", "IPv4 Checksum Offload"},
        {"*TCPChecksumOffloadIPv4", "TCP Checksum Offload (IPv4)"},
        {"*TCPChecksumOffloadIPv6", "TCP Checksum Offload (IPv6)"},
        {"*UDPChecksumOffloadIPv4", "UDP Checksum Offload (IPv4)"},
        {"*UDPChecksumOffloadIPv6", "UDP Checksum Offload (IPv6)"},
        {"*LsoV1IPv4", "Large Send Offload v1 (IPv4)"},
        {"*LsoV2IPv4", "Large Send Offload v2 (IPv4)"},
        {"*LsoV2IPv6", "Large Send Offload v2 (IPv6)"},
        {"*RscIPv4", "RSCv4"},
        {"*RscIPv6", "RSCv6"},
        {"*UdpRsc", "UDP Coalescing Offload (URO)"},
        {"*UsoIPv4", "UDP Segmentation Offload (IPv4)"},
        {"*UsoIPv6", "UDP Segmentation Offload (IPV6)"},
        {"*PMARPOffload", "ARP offload for WoWLAN"},
        {"*PMNSOffload", "NS offload for WoWLAN"},
        {"*PMWiFiRekeyOffload", "GTK rekeying for WoWLAN"},
        {"*WakeOnMagicPacket", "Wake on Magic Packet"},
        {"*WakeOnPattern", "Wake on Pattern Match"},
        {"*DeviceSleepOnDisconnect", "Sleep on WoWLAN Disconnect"},
        {"*PacketCoalescing", "Packet Coalescing"},
        {"NetworkAddress", "Locally Administered Address"},
    };

    static Bilgi Bul(HamAyar h)
    {
        Bilgi b;
        if (tablo.TryGetValue((h.Ad ?? "").Trim(), out b)) return b;
        for (int i = 0; i < standart.GetLength(0); i++)
            if (string.Equals(h.Anahtar, standart[i, 0], StringComparison.OrdinalIgnoreCase) && tablo.TryGetValue(standart[i, 1], out b)) return b;
        // Tanimadigimiz ayar: adini oldugu gibi goster, adindan grubunu tahmin et
        string n = (h.Ad ?? "") + " " + (h.Anahtar ?? "");
        int grup = Regex.IsMatch(n, "wake|wow", RegexOptions.IgnoreCase) ? 2
                 : Regex.IsMatch(n, "power|sleep|suspend|green|eee", RegexOptions.IgnoreCase) ? 1
                 : Regex.IsMatch(n, "offload|rss|coalesc|interrupt|buffer", RegexOptions.IgnoreCase) ? 3
                 : Regex.IsMatch(n, "wireless|802\\.11|band|channel|roam|mimo|beam", RegexOptions.IgnoreCase) ? 0 : 4;
        return new Bilgi { Grup = grup, Ad = h.Ad, Aciklama = "Bu karta özel bir ayar, açıklaması bende yok. Ne olduğunu bilmiyorsan değiştirme." };
    }

    public static string DegerCevir(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        string[,] c = {
            {"Closest ?Processor Static", "En yakın çekirdek, sabit"}, {"Closest ?Processor", "En yakın çekirdek"},
            {"NUMAScaling Dynamic", "NUMA dağıtımı, değişken"}, {"NUMAScaling Static", "NUMA dağıtımı, sabit"},
            {"Conservative Scaling", "Az çekirdek kullan"}, {"Scale to Load", "Yüke göre dağıt"},
            {"Rx & Tx Enabled", "Alma ve gönderme açık"}, {"Tx & Rx Enabled", "Alma ve gönderme açık"},
            {"Rx Enabled", "Yalnız almada açık"}, {"Tx Enabled", "Yalnız göndermede açık"},
            {"RTS/CTS Enabled", "RTS/CTS açık"}, {"CTS-to-self Enabled", "CTS-to-self açık"},
            {"Prefer 2\\.4 ?GHz band", "2.4 GHz öncelikli"}, {"Prefer 5\\.2 ?GHz band", "5.2 GHz öncelikli"}, {"Prefer 5 ?GHz band", "5 GHz öncelikli"}, {"Prefer 6 ?GHz band", "6 GHz öncelikli"},
            {"No Preference", "Tercih yok"}, {"Maximum Performance", "En yüksek performans"}, {"Maximum Power Saving", "En çok tasarruf"},
            {"Medium-Low", "Orta-düşük"}, {"Medium-High", "Orta-yüksek"}, {"Lowest", "En düşük"}, {"Highest", "En yüksek"}, {"Medium", "Orta"},
            {"Auto SMPS", "Otomatik SMPS"}, {"Dynamic SMPS", "Dinamik SMPS"}, {"Static SMPS", "Sabit SMPS"}, {"No SMPS", "SMPS kapalı"},
            {"On Good RSSI", "Sinyal iyiyken"}, {"Always", "Her zaman"}, {"Never", "Asla"},
            {"Dual Band", "Çift bant"}, {"(\\d+) ?MHz Only", "Sadece $1 MHz"}, {"Enabled", "Açık"}, {"Disabled", "Kapalı"}, {"Auto", "Otomatik"},
            {"Queues?", "kuyruk"} };
        for (int i = 0; i < c.GetLength(0); i++)
            s = Regex.Replace(s, "(?<![A-Za-z])" + c[i, 0] + "(?![A-Za-z])", c[i, 1], RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return s;
    }

    public static List<Ayar> Hazirla(List<HamAyar> ham)
    {
        var sonuc = new List<Ayar>();
        foreach (var h in ham)
        {
            Bilgi b = Bul(h);
            var a = new Ayar { Ad = h.Ad, Anahtar = h.Anahtar, TrAd = b.Ad, Aciklama = b.Aciklama, Grup = Gruplar[b.Grup], Degerler = new List<Secenek>(), Eski = h.Secili ?? "", Deger = h.Secili ?? "" };
            foreach (var d in h.Degerler ?? new List<string>())
                if (d != null) a.Degerler.Add(new Secenek { Ham = d, Tr = DegerCevir(d) });
            a.Secili = a.Degerler.Find(x => x.Ham == a.Eski);
            if (h.Min != null && h.Max != null && Convert.ToString(h.Max) != "0") a.Aralik = h.Min + " - " + h.Max;
            sonuc.Add(a);
        }
        sonuc.Sort((x, y) =>
        {
            int k = Array.IndexOf(Gruplar, x.Grup).CompareTo(Array.IndexOf(Gruplar, y.Grup));
            return k != 0 ? k : string.Compare(x.TrAd, y.TrAd, StringComparison.CurrentCulture);
        });
        return sonuc;
    }
}
