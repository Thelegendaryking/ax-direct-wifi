# ax-direct-wifi: Erişim Noktası

İnternet olmadan Windows'ta Wi-Fi ağı açan küçük bir program.
*A small Windows app that opens a Wi-Fi hotspot without an internet connection. The interface is in Turkish.*

> Bu depoda şu an Windows'un kendi Wi-Fi arayüzlerini kullanan uygulama var; özel bir miniport sürücüsü **yok**.
> *This repository currently contains a user-mode app only; there is no custom miniport driver yet.*

## Özellikler
- İnternetsiz erişim noktası, 2.4 / 5 GHz seçimi, telefon için QR kod
- WPA2; Windows 11 24H2 ve üstünde WPA2/WPA3 ve WPA3 seçenekleri
- Şifresiz ağ (deneysel)
- Bağlı cihazları görme, isim verme, engelleme
- Wi-Fi kartının gelişmiş ayarlarını karttan okuyup Türkçe gösterme

## Gerekenler
- Windows 10 veya 11, yönetici izni, erişim noktası açabilen bir Wi-Fi kartı

## İndirme
**Releases** bölümünden zip'i indir, klasöre çıkar, `ErisimNoktasi.exe`'yi çalıştır.

## Derleme
    dotnet build -c Release

## Bilinmesi gerekenler
- Çok az donanımda denendi (Intel AX200). Başka kartlarda sorun görürsen Issues'a yaz; **Kayıt > Tanılama raporu**nu eklemeden önce içine bak, ağ adların ve kart adreslerin yazar.
- Başka markaların kendine özel ayarları İngilizce görünebilir.
- Ağ şifren programın yanındaki `ayarlar.json` dosyasında düz yazı durur.
- Şifresiz mod Windows'un "embedded mode" sistem ayarını açar (programdan geri kapatılır). Her donanımda çalışmaz. Şifresiz ağa yakındaki herkes bağlanabilir.

## Lisans
MIT
