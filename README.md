# ax-direct-wifi: Erişim Noktası

![Derle](https://github.com/Thelegendaryking/ax-direct-wifi/actions/workflows/derle.yml/badge.svg)

İnternet bağlantısı olmadan Windows'ta Wi-Fi ağı açan küçük bir program. Arayüz 6 dildedir: Türkçe, English, Русский, Deutsch, Español, العربية.

*A small Windows app that opens a Wi-Fi hotspot without an internet connection. Turkish UI.*

> Depoda şu an Windows'un kendi Wi-Fi arayüzlerini kullanan uygulama var; özel bir miniport sürücüsü **yok**.
> *User-mode app only; there is no custom miniport driver.*

![Yayın sayfası](docs/yayin.png)

*Ekran görüntüleri örnek verilerle, deneme modunda alınmıştır.*

## İndir
[Releases](https://github.com/Thelegendaryking/ax-direct-wifi/releases) sayfasından zip'i indir, bir klasöre çıkar, `ErisimNoktasi.exe`'yi çalıştır.
"Windows PC'nizi korudu" uyarısı çıkarsa: **Ek bilgi > Yine de çalıştır**.

## Özellikler
- İnternetsiz erişim noktası, telefon için QR kod
- 2.4 GHz / 5 GHz / otomatik bant seçimi (karta ve sürücüye bağlı)
- Bağlı cihazları görme, isim verme, engelleme
- Anlık aktarım hızı
- Wi-Fi kartının gelişmiş ayarlarını karttan okuma, Türkçe gösterme ve değiştirme
- Tanılama raporu
- Sürücü sürümü kontrolü ve indirme bağlantıları (v2)
- Aygıt sayfası: kart bilgisi, ağ bileşenlerini ve güç yönetimini aç/kapat (v2)

Sürümler arası değişiklikler: [Gelişim günlüğü](CHANGELOG.md)

| Cihazlar | Kart ayarları |
|---|---|
| ![Cihazlar](docs/cihaz.png) | ![Kart ayarları](docs/kart.png) |

## Güvenlik seçenekleri
| Seçenek | Gereken | Not |
|---|---|---|
| Şifresiz | Windows "embedded mode" izni | **Deneysel.** İzni programdaki düğme açar/kapatır, sonra yeniden başlatmak gerekir. Bant seçilemez. |
| WPA2 (PSK) | Windows 10 / 11 | Varsayılan |
| WPA2/WPA3 | Windows 11 24H2+ | Kart desteklemeli |
| WPA3 | Windows 11 24H2+ | Kart desteklemeli |

## Gerekenler
Windows 10 veya 11, yönetici izni, erişim noktası açabilen bir Wi-Fi kartı.

## Ayar dosyası (`ayarlar.json`)
Programın yanında oluşur.

| Değişken | Anlamı | Değerler |
|---|---|---|
| `ad` | Ağ adı | en çok 32 karakter |
| `sifre` | Ağ şifresi (**düz yazı durur**) | en az 8 karakter |
| `bant` | Bant | `Otomatik`, `2.4 GHz`, `5 GHz` |
| `guvenlik` | Güvenlik türü | `acik`, `wpa2`, `gecis`, `wpa3` |
| `otoAc` | Program açılınca ağı başlat | `true` / `false` |
| `izinAcildi` | Şifresiz izni bu programdan açıldı mı | `true` / `false` |
| `engellenen` | Engellenen cihazlar | MAC adresine göre |
| `takma` | Cihazlara verdiğin isimler | MAC adresine göre |

## Tanınan kart ayarları
Intel dışında Realtek, MediaTek, Qualcomm/Atheros ve Broadcom sürücülerinde yaygın olan adlar da (v2) tanınır. Aşağıdaki tablo ilk sürümdeki listedir; tamamı `src/Ozellikler.cs` içindedir.

Program kartta ne varsa listeler; aşağıdakilerin Türkçe adı ve açıklaması vardır. Listede olmayanlar sürücüdeki adıyla görünür.

<details>
<summary><b>Kablosuz bağlantı</b> (22 ayar)</summary>

| Sürücüdeki adı | Programdaki adı | Ne işe yarar |
|---|---|---|
| 802.11a/b/g Wireless Mode | Eski Wi-Fi modu (a/b/g) | Kartın hangi temel bantları kullanacağını seçer. Varsayılanda bırak; n, ac, ax bunun üstünde çalışır. |
| 802.11n/ac/ax Wireless Mode | Hızlı Wi-Fi modu (n/ac/ax) | Wi-Fi 4 (n), 5 (ac) ve 6 (ax) seçimi. En yüksek hız için ax kalsın. Eski bir modemle sorun olursa düşür. |
| Channel Width for 2.4GHz | 2.4 GHz kanal genişliği | Otomatik daha hızlı olabilir. Sadece 20 MHz, kalabalık ortamda daha kararlıdır. |
| Channel Width for 5GHz | 5 GHz kanal genişliği | Otomatik, karşı tarafa göre 20/40/80/160 MHz kullanır. 160 MHz için iki tarafın da desteklemesi gerekir. |
| Preferred Band | Tercih edilen bant | PC bir ağa bağlanırken 2.4 mü 5 GHz mi öncelikli olsun. Kendi açtığın ağın bandı Yayın sayfasından seçilir. |
| Fat Channel Intolerant | Geniş kanala karşı uyar (2.4 GHz) | Çevre ağlara 2.4 GHz'de 40 MHz kullanmamalarını söyler. Normalde kapalı kalır. |
| Mixed Mode Protection | Karışık ağ koruması | Eski b/g cihazlarla aynı ortamda çakışmayı önler. Varsayılan RTS/CTS. 802.11n açıkken etkisi yoktur. |
| Roaming Aggressiveness | Daha iyi ağ arama isteği | Sinyal zayıflayınca kartın başka erişim noktası aramaya ne kadar erken başlayacağı. Intel Orta'yı önerir. |
| Global BG Scan blocking | Arka planda ağ taramasını engelle | Oyunda anlık takılma yapan taramaları durdurabilir (Her zaman). Sık yer değiştiriyorsan açma. |
| Channel-Load usage for AP Selection | Ağ seçerken kanal yoğunluğuna bak | Bağlanacağı erişim noktasını seçerken kanalın ne kadar dolu olduğunu da hesaba katar. |
| Double Connect Technology | Çift bağlantı (Killer) | İki banttan aynı anda bağlanma özelliği. Intel'e göre yalnız Windows 11'de ve destekleyen kartlarda çalışır; Win 10'da etkisi beklenmez. |
| Throughput Booster | Yükleme hızlandırıcı | Paketleri art arda göndererek büyük yüklemeleri hızlandırır. Aynı ağdaki diğerlerini yavaşlatabilir. |
| Transmit Power | Yayın gücü | Sinyalin gücü ve menzili. Varsayılan en yüksek. Yakın mesafede düşürmek paraziti ve tüketimi azaltır. |
| Wireless Mode | Wi-Fi modu | Kartın hangi Wi-Fi standartlarını kullanacağı. Emin değilsen en kapsamlı olanda bırak. |
| Roaming Sensitivity | Daha iyi ağ arama isteği | Sinyal zayıflayınca başka erişim noktası aramaya ne kadar erken başlayacağı. |
| Roaming Sensitivity Level | Daha iyi ağ arama isteği | Sinyal zayıflayınca başka erişim noktası aramaya ne kadar erken başlayacağı. |
| Roaming Tendency | Daha iyi ağ arama isteği | Sinyal zayıflayınca başka erişim noktası aramaya ne kadar erken başlayacağı. |
| Transmit Power Level | Yayın gücü | Sinyalin gücü ve menzili. |
| Beamforming | Sinyali cihaza yönlendir (Beamforming) | Karşı taraf da destekliyorsa sinyali o yöne güçlendirir. |
| MU-MIMO | Aynı anda çok cihaz (MU-MIMO) | Destekleyen cihazlarla aynı anda veri alışverişi. |
| 20/40 Coexistence | 20/40 MHz birlikte yaşama | Kalabalık 2.4 GHz'de komşu ağları rahatsız etmemek için geniş kanaldan vazgeçebilir. |
| Bandwidth | Kanal genişliği | Geniş kanal daha hızlı, dar kanal kalabalık ortamda daha kararlıdır. |

</details>

<details>
<summary><b>Güç tasarrufu</b> (4 ayar)</summary>

| Sürücüdeki adı | Programdaki adı | Ne işe yarar |
|---|---|---|
| MIMO Power Save Mode | Çoklu anten güç tasarrufu | Antenlerin ne kadar uykuya geçeceği. Hız düşükse SMPS kapalı seçeneğini dene. |
| Packet Coalescing | Paketleri biriktir | Genel yayın paketlerinde işlemciyi daha seyrek uyandırır, güç tasarrufu sağlar. |
| Power Saving Mode | Güç tasarrufu modu | Kartın güç kısması. Pilde tasarruf, prizde en yüksek performans daha az gecikme verir. |
| U-APSD support | Sesli görüşme güç tasarrufu (U-APSD) | Sesli görüşme gibi trafikte tasarruf sağlar. Bazı modemlerde indirme hızını düşürür; varsayılan kapalı. |

</details>

<details>
<summary><b>Uykudan uyandırma</b> (6 ayar)</summary>

| Sürücüdeki adı | Programdaki adı | Ne işe yarar |
|---|---|---|
| ARP offload for WoWLAN | Uykuda ARP cevapla | PC uykudayken "bu IP kimde" sorularını kart cevaplar, PC uyanmaz. |
| NS offload for WoWLAN | Uykuda IPv6 komşu sorusunu cevapla | ARP'nin IPv6 karşılığı. Kart cevaplar, PC uyanmaz. |
| GTK rekeying for WoWLAN | Uykuda şifreleme anahtarını yenile | PC uykudayken ağın grup anahtarı değişirse kart günceller, bağlantı kopmaz. |
| Sleep on WoWLAN Disconnect | Ağ koparsa uykuda bırak | Uyandırma bağlantısı koparsa kartı uyutur ya da bağlantıyı bırakır. Varsayılan kapalı. |
| Wake on Magic Packet | Sihirli paketle uyandır | Ağdan özel bir paket gelince PC uykudan uyanır (Wake-on-LAN). |
| Wake on Pattern Match | Belirli trafikte uyandır | Yeni bağlantı isteği gibi belirli paketler gelince PC'yi uyandırır. PC kendi kendine uyanıyorsa kapat. |

</details>

<details>
<summary><b>Performans ve işlemci yükü</b> (22 ayar)</summary>

| Sürücüdeki adı | Programdaki adı | Ne işe yarar |
|---|---|---|
| DPC Driver Timeout | Sürücü işlem zaman aşımı | Sürücünün arka plan işine ayrılan süre sınırı. Ne yaptığını bilmiyorsan dokunma. |
| Encapsulated Task Offload | Sanal ağ paketlerinde yükü karta ver | Sanal makine tarzı sarmalanmış paketlerin hesaplarını kart yapar. |
| GSO Max Offload Size | Parçalanacak en büyük veri | Karta tek seferde verilecek veri boyu sınırı. Varsayılanda bırak. |
| IPv4 Checksum Offload | IPv4 sağlama hesabını kart yapsın | Paket doğrulama hesabını işlemci yerine kart yapar. Açık kalsın. |
| Large Send Offload v1 (IPv4) | Büyük veriyi kart parçalasın v1 (IPv4) | Gönderilen büyük veriyi pakete bölme işini karta verir. İşlemci yükünü azaltır. |
| Large Send Offload v2 (IPv4) | Büyük veriyi kart parçalasın v2 (IPv4) | Aynı işin yeni sürümü. Açık kalsın. |
| Large Send Offload v2 (IPv6) | Büyük veriyi kart parçalasın v2 (IPv6) | Aynı işin IPv6 hali. Açık kalsın. |
| Maximum Number of RSS Queues | Alma kuyruğu sayısı | Gelen trafiğin kaç işlemci kuyruğuna bölüneceği. |
| Receive Side Scaling | Gelen trafiği çekirdeklere dağıt | Alma işini tek çekirdeğe bindirmez (RSS). Açık kalsın. |
| RSS Profile | RSS dağıtım şekli | Gelen ağ işinin işlemci çekirdeklerine nasıl paylaştırılacağını seçer. Sorun yoksa olduğu gibi bırak. Tek işlemcili laptopta NUMA seçeneklerinin farkı beklenmez. |
| RSCv4 | Gelen paketleri birleştir (IPv4) | Kart küçük paketleri birleştirip verir, işlemci az yorulur. Gecikme sorununda kapatıp dene. |
| RSCv6 | Gelen paketleri birleştir (IPv6) | Aynısının IPv6 hali. |
| TCP Checksum Offload (IPv4) | TCP sağlama hesabı (IPv4) | TCP doğrulama hesabını kart yapar. |
| TCP Checksum Offload (IPv6) | TCP sağlama hesabı (IPv6) | TCP doğrulama hesabını kart yapar. |
| TCP Coalescing | TCP paketlerini birleştir | Gelen küçük TCP paketlerini birleştirir. |
| TCP Connection Offload IPv4 | TCP bağlantısını karta ver (IPv4) | Bağlantı yönetimini karta devreder. Windows'ta artık pek kullanılmaz. |
| TCP Connection Offload IPv6 | TCP bağlantısını karta ver (IPv6) | Aynısının IPv6 hali. |
| UDP Checksum Offload (IPv4) | UDP sağlama hesabı (IPv4) | UDP doğrulama hesabını kart yapar. Oyun trafiği çoğunlukla UDP'dir. |
| UDP Checksum Offload (IPv6) | UDP sağlama hesabı (IPv6) | UDP doğrulama hesabını kart yapar. |
| UDP Coalescing Offload (URO) | Gelen UDP paketlerini birleştir (URO) | İşlemci yükünü azaltır. Oyunda gecikme ya da paket sorunu olursa kapatıp dene. |
| UDP Segmentation Offload (IPv4) | UDP veriyi kart parçalasın (IPv4) | Büyük UDP gönderimini kart böler. |
| UDP Segmentation Offload (IPV6) | UDP veriyi kart parçalasın (IPv6) | Aynısının IPv6 hali. |

</details>

<details>
<summary><b>Diğer</b> (2 ayar)</summary>

| Sürücüdeki adı | Programdaki adı | Ne işe yarar |
|---|---|---|
| Jumbo Packet | Büyük paket (Jumbo) | Normalden büyük paket boyu. Karşı taraf desteklemiyorsa sorun çıkarır. |
| Locally Administered Address | Elle MAC adresi | Kartın MAC adresini değiştirir. Boş bırakırsan kendi adresi kullanılır. |

</details>

## Derleme
.NET SDK ile Windows'ta:

    dotnet build -c Release

Çıktı: `bin/Release/net48/`

## Proje yapısı
| Dosya | İçerik |
|---|---|
| `src/App.cs` | Ağ açma, cihazlar, arayüz mantığı |
| `src/Ui.xaml` | Arayüz tasarımı |
| `src/Dil.cs`, `src/dil.txt` | Dil seçimi ve çeviriler |
| `src/Ozellikler.cs` | Kart ayarlarının Türkçe karşılıkları |
| `src/Surucu.cs` | Sürücü sürümü kontrolü |
| `src/Aygit.cs` | Aygıt sayfası |
| `src/Qr.cs` | QR kod üretici |

## Bilinen sınırlar
- Çok az donanımda denendi (Intel AX200). Sorunları Issues'a yaz. Tanılama raporunu eklemeden önce içine bak; ağ adların ve kart adreslerin yazar.
- Kanal numarası seçilemiyor.
- Şifresiz ağa yakındaki herkes bağlanabilir.

## Lisans
[MIT](LICENSE)
