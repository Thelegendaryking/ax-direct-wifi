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
    // Adlar buyuk/kucuk harf, bosluk ve noktalama farkina bakilmadan eslesir
    static string K(string s) { return Regex.Replace((s ?? "").ToLowerInvariant(), "[^a-z0-9&+]", ""); }
    static void E(string en, int grup, string ad, string aciklama) { tablo[K(en)] = new Bilgi { Grup = grup, Ad = ad, Aciklama = aciklama }; }
    // Diger markalar: es anlamli adlar ';' ile; yukarida elle yazilmis aciklamalarin ustune yazmaz
    static void T(string adlar, int grup, string ad, string aciklama)
    {
        foreach (var a in adlar.Split(';'))
            if (!tablo.ContainsKey(K(a))) E(a, grup, ad, aciklama);
    }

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

        Markalar();
    }

    static void Markalar()
    {
        T("Wireless Mode Selection;802.11d;Network Type;PHY Mode", 0, "Wi-Fi modu / standardı", "Kartın hangi Wi-Fi standardıyla çalışacağı. Emin değilsen en kapsamlı olanda bırak.");
        T("802.11n Mode;802.11n;HT Mode", 0, "802.11n (Wi-Fi 4) modu", "Wi-Fi 4 hızlarını açar ya da kapatır.");
        T("802.11ac Mode;802.11ac;VHT Mode", 0, "802.11ac (Wi-Fi 5) modu", "Wi-Fi 5 hızlarını açar ya da kapatır.");
        T("802.11ax Mode;802.11ax;HE Mode;Wi-Fi 6 Mode", 0, "802.11ax (Wi-Fi 6) modu", "Wi-Fi 6 hızlarını açar ya da kapatır.");
        T("802.11be Mode;EHT Mode;Wi-Fi 7 Mode", 0, "802.11be (Wi-Fi 7) modu", "Wi-Fi 7 hızlarını açar ya da kapatır.");
        T("802.11ac 2.4G;VHT 2.4G Mode;VHT 2.4G;Turbo QAM;256QAM;256 QAM in 2.4GHz", 0, "2.4 GHz'de 256-QAM", "2.4 GHz'de daha yüksek hız; karşı taraf da desteklemeli.");
        T("802.11h;11h Support;802.11h+d", 0, "802.11h (radar kurallarına uyum)", "5 GHz'de radar ve güç kurallarına uyum.");
        T("802.11w;802.11w (Protected Management Frames);Management Frame Protection;PMF;MFP", 0, "Yönetim paketi koruması (PMF)", "Sahte bağlantı kesme saldırılarına karşı korur.");
        T("802.11r;Fast Roaming;802.11r Fast Transition", 0, "Hızlı erişim noktası geçişi (802.11r)", "Aynı ağın vericileri arasında daha hızlı geçiş.");
        T("802.11k;Radio Resource Measurement", 0, "Komşu erişim noktası raporu (802.11k)", "Geçiş yapılacak uygun vericiyi bulmaya yardım eder.");
        T("802.11v;BSS Transition", 0, "Ağ yönlendirmeli geçiş (802.11v)", "Ağın, kartı daha uygun vericiye yönlendirmesine izin verir.");
        T("Preamble Mode;Preamble Type;Preamble;11b Preamble;802.11b Preamble", 0, "Başlangıç sinyali (preamble)", "Kısa biraz daha hızlı, uzun eski cihazlarla daha uyumlu.");
        T("Short GI;Short Guard Interval;Guard Interval;Short GI Support", 0, "Kısa koruma aralığı", "Açıkken hız biraz artar; çok yansımalı ortamda kararsızlaşabilir.");
        T("Frame Bursting;Packet Burst;Tx Burst;TxBurst", 3, "Paketleri art arda gönder", "Gönderim verimini artırabilir.");
        T("AMPDU;A-MPDU;Tx AMPDU;Rx AMPDU;AMPDU Aggregation", 3, "Paket birleştirme (A-MPDU)", "Paketleri birleştirerek hızı artırır. Genelde açık kalmalı.");
        T("AMSDU;A-MSDU;Tx AMSDU;Rx AMSDU;AMSDU in AMPDU", 3, "Çerçeve birleştirme (A-MSDU)", "Küçük veriyi birleştirerek verimi artırır.");
        T("STBC;Space Time Block Coding;VHT STBC;HT STBC", 0, "Uzay-zaman kodlama (STBC)", "Zayıf sinyalde bağlantıyı daha sağlam yapar.");
        T("LDPC;VHT LDPC;HT LDPC;LDPC Coding", 0, "Hata düzeltme (LDPC)", "Sinyal kötüyken hataları daha iyi düzeltir.");
        T("Explicit Beamforming;Implicit Beamforming;TxBF;Transmit Beamforming;Beamformee;SU Beamformee;MU Beamformee", 0, "Sinyal yönlendirme (beamforming)", "Sinyali karşı cihaza doğru güçlendirir; iki taraf da desteklemeli.");
        T("OFDMA;Uplink OFDMA;Downlink OFDMA;HE OFDMA", 0, "Kanalı paylaşma (OFDMA)", "Wi-Fi 6'da birden çok cihazın kanalı aynı anda bölüşmesi.");
        T("BSS Coloring;BSS Color", 0, "Komşu ağ ayırma (BSS Color)", "Kalabalık ortamda komşu ağların etkisini azaltır.");
        T("Target Wake Time;TWT;TWT Support", 1, "Planlı uyanma (TWT)", "Wi-Fi 6'da pil tasarrufu için uyanma zamanlaması.");
        T("160MHz;160 MHz Support;VHT160;Bandwidth 160MHz;Enable 160MHz", 0, "160 MHz kanal", "En geniş kanal; karşı taraf da desteklemeli.");
        T("40MHz Intolerant;20/40 MHz Coexistence;Coexistence;HT Coexistence", 0, "20/40 MHz birlikte yaşama", "2.4 GHz'de komşu ağları rahatsız etmemek için geniş kanaldan vazgeçebilir.");
        T("Channel Width;Bandwidth Capability;BW Cap;Channel Bandwidth;2.4G Bandwidth;5G Bandwidth;HT Bandwidth", 0, "Kanal genişliği", "Geniş kanal daha hızlı, dar kanal kalabalık ortamda daha kararlı.");
        T("Ad Hoc Channel 802.11b/g;Ad Hoc 11b/g Channel;IBSS Channel;Ad Hoc Channel;AdHoc Channel Number", 0, "Ad hoc kanalı", "Yalnızca cihazdan cihaza (ad hoc) ağlarda kullanılır.");
        T("Ad Hoc Channel 802.11a;Ad Hoc 11a Channel", 0, "Ad hoc 5 GHz kanalı", "Yalnızca ad hoc ağlarda kullanılır.");
        T("Ad Hoc QoS Mode;Ad Hoc Wireless Mode;Ad Hoc support 802.11n;Ad Hoc 11n", 0, "Ad hoc ayarı", "Yalnızca cihazdan cihaza (ad hoc) ağlarda etkilidir.");
        T("Country;Country Region;Country Code;Country/Region;Regulatory Domain", 0, "Ülke / bölge", "Hangi kanalların ve güç sınırlarının kullanılacağını belirler. Bulunduğun ülkede bırak.");
        T("WMM;WMM Support;Wi-Fi Multimedia;QoS;QoS Support;WMM/QoS", 0, "Ses ve video önceliği (WMM)", "Gecikmeye duyarlı trafiğe öncelik verir. Wi-Fi 4 ve üstü hız için açık olmalı.");
        T("RTS Threshold;RTS/CTS Threshold", 0, "RTS eşiği", "Bu boyuttan büyük paketlerden önce gönderim izni istenir. Varsayılanda bırak.");
        T("Fragmentation Threshold;Fragment Threshold", 0, "Parçalama eşiği", "Büyük paketlerin bölüneceği boyut. Varsayılanda bırak.");
        T("Protection Mode;CTS Protection;11g Protection;802.11g Protection;g Protection", 0, "Eski cihaz koruması", "Eski 802.11b/g cihazlarla çakışmayı önler.");
        T("Antenna Diversity;Antenna Configuration;Antenna Selection;Diversity;Tx Antenna;Rx Antenna", 0, "Anten seçimi", "Hangi antenin kullanılacağı. Otomatikte bırak.");
        T("Spatial Streams;Number of Spatial Streams;MIMO Mode;Tx Stream;Rx Stream;Chain Mask;Tx Chainmask;Rx Chainmask", 0, "Anten akışı sayısı (MIMO)", "Aynı anda kaç anten akışının kullanılacağı.");
        T("Radio On/Off;Radio Enable;Radio", 0, "Radyo", "Kablosuz vericiyi açar ya da kapatır.");
        T("Bluetooth Collaboration;BT Coexistence;Bluetooth Coexistence;BT Coex;Bluetooth AMP", 0, "Bluetooth ile uyum", "Wi-Fi ve Bluetooth'un birbirini bozmadan çalışmasını ayarlar.");
        T("Band Preference;Band Priority;Select Band;VHT Band Preference", 0, "Tercih edilen bant", "Kart mümkünse hangi banda bağlansın.");
        T("Enabled Bands;Band;Band Selection;Bands", 0, "Kullanılan bantlar", "Kartın hangi bantları kullanacağı.");
        T("Roaming;Roam Trigger;Roaming Decision;Roaming Threshold;Roaming Preference;AP Roaming", 0, "Erişim noktası değiştirme eşiği", "Sinyal ne kadar zayıflayınca başka verici aranacağı.");
        T("Scan Valid Interval;Background Scan;Background Scanning;BG Scan;Scan When Associated;WLAN Scan", 0, "Arka planda ağ tarama", "Bağlıyken başka ağ araması. Azaltmak gecikme sıçramalarını düşürebilir.");
        T("Multimedia/Gaming Environment;Gaming Mode;Low Latency Mode;Wireless Gaming Mode", 0, "Oyun / düşük gecikme modu", "Gecikmeyi azaltmaya çalışır; pil tüketimi artabilir.");
        T("Interference Mitigation;Adaptivity;Adaptivity Support;EDCCA;ED Threshold", 0, "Parazite uyum", "Ortam kalabalıkken gönderimi parazite göre ayarlar.");
        T("WZC IBSS Channel;Data Rate;Tx Rate;Transmission Rate;Multicast Rate", 0, "Gönderim hızı", "Belirli bir hıza sabitler. Otomatikte bırak.");
        T("Power Output;Tx Power;TX Power Level;Output Power;Power Level", 0, "Yayın gücü", "Sinyalin gücü ve menzili.");
        T("Power Save;Power Save Mode;PS Mode;802.11 Power Save;Fast PS Mode;Power Management;Leisure Power Save", 1, "Güç tasarrufu", "Açıkken pil korunur, gecikme ve hız dalgalanabilir.");
        T("Smart PS;Inactive Power Save;IPS;Deep PS;Deep Sleep;Deep Sleep Mode", 1, "Boştayken derin tasarruf", "Kullanılmadığında kartı daha derin uyutur.");
        T("Selective Suspend;USB Selective Suspend;Enable Selective Suspend;SSIdleTimeout;Selective Suspend Idle Timeout", 1, "USB kartı askıya alma", "Boşta kalan USB kartı askıya alır. Kopma yaşıyorsan kapat.");
        T("Green Ethernet;Green AP;Green Tx;Energy Efficient Ethernet;EEE", 1, "Enerji tasarrufu (yeşil mod)", "Güç tüketimini azaltır.");
        T("ASPM;PCIe ASPM;L1 Substates;PCI Express Link Power Management", 1, "PCIe güç tasarrufu", "Kart ile anakart arasındaki bağlantıda tasarruf. Kopma varsa kapat.");
        T("Minimum Power Consumption;Auto Disable Gigabit;Reduce Speed On Power Down;WOL Speed", 1, "Düşük güçte hız azaltma", "Güç tasarrufu için bağlantı hızını düşürür.");
        T("WoWLAN;Wake on WLAN;Wake-Up Capabilities;Wake Up Capabilities;WOL;Wake on LAN;Wake From Shutdown;S5 Wake On LAN;Shutdown Wake-On-Lan", 2, "Ağdan uyandırma", "Ağ üzerinden bilgisayarın uyandırılmasına izin verir.");
        T("Wake on Disconnect;Wake on link disconnect;Wake on Link Change;Wake on Link Settings", 2, "Bağlantı değişince uyandır", "Ağ bağlantısı kopunca ya da gelince bilgisayarı uyandırır.");
        T("Wake on GTK Error;Wake on 4-Way Handshake;Wake on EAP Identity Request", 2, "Güvenlik olayında uyandır", "Anahtar yenileme ya da kimlik isteği gelince uyandırır.");
        T("Wake on Ping;Wake on Unicast;Wake On Directed Packet", 2, "Bu PC'ye gelen paketle uyandır", "Gereksiz uyanmalara yol açabilir.");
        T("NLO;Network List Offload;WoWLAN NLO", 2, "Uykuda bilinen ağları ara", "Uyurken kayıtlı ağlar kart tarafından aranır.");
        T("Interrupt Moderation;Interrupt Moderation Rate;Interrupt Throttling", 3, "Kesme azaltma", "İşlemci yükünü azaltır; kapatmak gecikmeyi azaltabilir.");
        T("Receive Buffers;Rx Buffers;Num Rx Buffers;Number of Receive Buffers", 3, "Alma tamponu sayısı", "Yoğun trafikte paket kaybını azaltır, biraz bellek kullanır.");
        T("Transmit Buffers;Tx Buffers;Num Tx Buffers;Transmit Descriptors;Number of Transmit Buffers", 3, "Gönderme tamponu sayısı", "Gönderim için ayrılan tampon sayısı.");
        T("Flow Control", 3, "Akış denetimi", "Alıcı yetişemeyince göndericiyi yavaşlatır.");
        T("Priority & VLAN;Packet Priority & VLAN;Priority and VLAN;VLAN ID;VLAN", 3, "Öncelik ve VLAN", "Ağ öncelik ve sanal ağ etiketleri. Bilmiyorsan dokunma.");
        T("Speed & Duplex;Link Speed", 3, "Hız ve çift yön", "Kablolu bağlantı hızı. Otomatikte bırak.");
        T("TCP/UDP Checksum Offload;Checksum Offload;Rx Checksum Offload;Tx Checksum Offload", 3, "Sağlama toplamını kart hesaplasın", "İşlemci yükünü azaltır.");
        T("Large Send Offload;LSO;Large Receive Offload;LRO;Recv Segment Coalescing", 3, "Büyük veriyi kart bölsün/birleştirsin", "İşlemci yükünü azaltır.");
        T("RSS Base Processor Number;Maximum RSS Processors;Preferred NUMA node;RSS load balancing profile;Number of RSS Queues", 3, "İşlemci dağıtımı (RSS)", "Ağ işinin çekirdeklere paylaştırılması.");
        T("Network Address;MAC Address", 4, "Elle verilen MAC adresi", "Kartın ağda görünen adresini değiştirir. Boş bırakırsan asıl adres kullanılır.");
        T("WPS;WPS Mode", 4, "Kolay kurulum (WPS)", "Düğme ya da PIN ile bağlanma.");
        T("Network Direct;RDMA", 3, "Doğrudan bellek erişimi (RDMA)", "Sunucu özelliği; evde fark yaratmaz.");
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
        if (tablo.TryGetValue(K(h.Ad), out b)) return b;
        for (int i = 0; i < standart.GetLength(0); i++)
            if (string.Equals(h.Anahtar, standart[i, 0], StringComparison.OrdinalIgnoreCase) && tablo.TryGetValue(K(standart[i, 1]), out b)) return b;
        // Tanimadigimiz ayar: adini oldugu gibi goster, adindan grubunu tahmin et
        string n = (h.Ad ?? "") + " " + (h.Anahtar ?? "");
        int grup = Regex.IsMatch(n, "wake|wow", RegexOptions.IgnoreCase) ? 2
                 : Regex.IsMatch(n, "power|sleep|suspend|green|eee", RegexOptions.IgnoreCase) ? 1
                 : Regex.IsMatch(n, "offload|rss|coalesc|interrupt|buffer", RegexOptions.IgnoreCase) ? 3
                 : Regex.IsMatch(n, "wireless|802\\.11|band|channel|roam|mimo|beam", RegexOptions.IgnoreCase) ? 0 : 4;
        return new Bilgi { Grup = grup, Ad = h.Ad, Aciklama = "Bu karta özel bir ayar, açıklaması bende yok. Ne olduğunu bilmiyorsan değiştirme." };
    }

    public static bool Turkce = true;

    public static string DegerCevir(string s)
    {
        if (!Turkce || string.IsNullOrEmpty(s)) return s;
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
            {"Dual Band", "Çift bant"}, {"Long and Short", "Uzun ve kısa"}, {"Long Only", "Yalnız uzun"}, {"Short Only", "Yalnız kısa"}, {"Short", "Kısa"}, {"Long", "Uzun"}, {"Aggressive", "Agresif"}, {"Conservative", "Temkinli"}, {"Standard", "Standart"}, {"Low", "Düşük"}, {"High", "Yüksek"}, {"Middle", "Orta"}, {"Off", "Kapalı"}, {"On", "Açık"}, {"Yes", "Evet"}, {"No", "Hayır"}, {"Enable", "Açık"}, {"Disable", "Kapalı"}, {"Default", "Varsayılan"}, {"Not Support(ed)?", "Desteklenmiyor"}, {"(\\d+) ?MHz Only", "Sadece $1 MHz"}, {"Enabled", "Açık"}, {"Disabled", "Kapalı"}, {"Auto", "Otomatik"},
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
            var a = new Ayar { Ad = h.Ad, Anahtar = h.Anahtar, TrAd = Turkce ? b.Ad : h.Ad, Aciklama = Turkce ? b.Aciklama : "", Grup = Gruplar[b.Grup], Degerler = new List<Secenek>(), Eski = h.Secili ?? "", Deger = h.Secili ?? "" };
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
