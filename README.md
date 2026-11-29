# Technoscope DNS Sunucusu

**Yayın sahası ve NMOS / ST 2110 ağları için isim sunucusu** · *Name server for broadcast sites and NMOS / ST 2110 networks* · *Nameserver für Sendeplätze und NMOS-/ST-2110-Netze*

by **Kamil Özgen · Technoscope**

🇹🇷 [Türkçe](#türkçe) · 🇬🇧 [English](#english) · 🇩🇪 [Deutsch](#deutsch)

<img src="ekran/dns-tr-acik.png" alt="Technoscope DNS Sunucusu" width="520"> <img src="ekran/dns-tr-acik-nmos.png" alt="NMOS registry" width="520">

---

## Türkçe

Windows bilgisayarınızı yayın ağı için küçük bir DNS sunucusuna çevirir. Cihazlar IP yerine isim kullanır (`kamera1.yayin`), NMOS cihazları da registry'yi DNS-SD ile kendiliğinden bulur.

### Özellikler
- **Yerel isimler:** tabloda isim → IP (A kaydı). Noktasız isimlere alan adı eklenir (`kamera1` → `kamera1.yayin`); ters sorgular (PTR) otomatik. CSV ya da hosts dosyası içe / dışa aktarma.
- **NMOS / DNS-SD (IS-04, unicast):** registry'yi bir kez tanımlayın; `_services._dns-sd._udp`, `_nmos-register._tcp`, `_nmos-query._tcp` (ve isterseniz eski `_nmos-registration._tcp`) PTR, SRV, TXT (`api_proto`, `api_ver`, `api_auth`, `pri`) ve A kayıtları kendiliğinden yayınlanır. Birden fazla registry (öncelikli / yedek). Yayınlanan kayıtlar ekranda görünür.
- **İletme:** yerelde olmayan sorgular seçilen üst DNS'e gider (Cloudflare, Google, Quad9, bilgisayarın kendi DNS'i ya da özel adres); **Dene** düğmesiyle test. **Kapalı ağ** modunda iletme yoktur, bilinmeyen isimlere hemen NXDOMAIN döner. Tek isimler, `.local` ve özel ağların ters sorguları hiçbir zaman internete gönderilmez.
- **DHCP Sunucusu ile birlikte:** [Technoscope DHCP Sunucusu](https://github.com/Technoscope-Tv/dhcp-sunucusu) (v1.3+) adres verdiği cihazların adlarını paylaşır; bu isimler tabloya gri satır olarak kendiliğinden eklenir (`cam-studio-b.yayin`). Elle girilen isimler önceliklidir.
- **Canlı sorgu kaydı:** zaman, istemci, sorgu, tip, cevap ve süre; filtre ve temizleme.
- **UDP ve TCP 53**, EDNS(0), isim sıkıştırma, 512 bayt üstünde TC. Seçili ağ kartında ya da tümünde.
- 53 numaralı port doluysa kullanan programı söyler (Windows DNS, Internet Bağlantı Paylaşımı / Hyper-V Default Switch, Docker…).
- **Kullanım kılavuzu:** programda **?** ya da **F1** (internetsiz) · [Türkçe](kilavuz/tr.md) · [English](kilavuz/en.md) · [Deutsch](kilavuz/de.md)
- Ayarlar exe'nin yanındaki `DnsSunucu.ini` dosyasında.
- **Türkçe, English, Deutsch** · koyu / açık tema

### İndirme ve kullanım
1. [**Releases**](https://github.com/Technoscope-Tv/dns-sunucusu/releases/latest) sayfasından zip'i indirin, açın, exe'ye çift tıklayın.
2. Yönetici izni ister (güvenlik duvarı kuralı için); **Evet**'e tıklayın.
3. Ağ kartını ve alan adını seçin, isimleri ve registry'yi girin, **Başlat**'a basın.
4. Cihazlarda: DNS sunucusu = programın gösterdiği adres, arama alanı (search domain) = `yayin`. NMOS cihazlarında keşif: unicast DNS-SD.

Kurulum gerekmez. Windows 10 ve 11'de çalışır. Program imzasız olduğu için Windows "bilinmeyen yayıncı" uyarısı verebilir: **Ek bilgi → Yine de çalıştır**.

> **Not:** `.local` alan adını kullanmayın; o mDNS'e ayrılmıştır. Bu program unicast DNS sunucusudur.

---

## English

Turns your Windows PC into a small DNS server for the broadcast network. Devices use names instead of IP addresses (`camera1.yayin`), and NMOS devices find the registry by themselves via DNS-SD.

### Features
- **Local names:** name → IP table (A records). Names without a dot get the domain; reverse (PTR) records are automatic. CSV or hosts file import / export.
- **NMOS / DNS-SD (IS-04, unicast):** define the registry once; PTR (`_services._dns-sd._udp`, `_nmos-register._tcp`, `_nmos-query._tcp`, optional legacy `_nmos-registration._tcp`), SRV, TXT (`api_proto`, `api_ver`, `api_auth`, `pri`) and A records are published automatically. Several registries (primary / backup). The published records are shown on screen.
- **Forwarding:** non-local queries go to the chosen upstream DNS (Cloudflare, Google, Quad9, the PC's own DNS or a custom address), with a **Test** button. **Closed network** mode: no forwarding, unknown names get NXDOMAIN at once. Single names, `.local` and private reverse lookups are never sent to the internet.
- **Works with DHCP Server:** names of devices that get an address from [Technoscope DHCP Server](https://github.com/Technoscope-Tv/dhcp-sunucusu) (v1.3+) are added automatically as grey rows; names entered by hand take priority.
- **Live query log:** time, client, query, type, answer and duration; filter and clear.
- **UDP and TCP 53**, EDNS(0), name compression, TC above 512 bytes. On the selected network card or all cards.
- If port 53 is taken, it names the program using it (Windows DNS, Internet Connection Sharing / Hyper-V Default Switch, Docker…).
- **User manual:** **?** or **F1** in the program (offline) · [English](kilavuz/en.md)
- Settings in `DnsSunucu.ini` next to the exe · **Türkçe, English, Deutsch** · dark / light theme

Download the zip from [**Releases**](https://github.com/Technoscope-Tv/dns-sunucusu/releases/latest), unzip, run the exe and click **Yes** for administrator rights. No installation needed. Windows 10/11. On the devices: DNS server = the address shown, search domain = `yayin`, NMOS discovery = unicast DNS-SD.

---

## Deutsch

Macht Ihren Windows-PC zu einem kleinen DNS-Server für das Sendenetz. Geräte nutzen Namen statt IP-Adressen (`kamera1.yayin`), und NMOS-Geräte finden die Registry selbst per DNS-SD.

### Funktionen
- **Lokale Namen:** Tabelle Name → IP (A-Einträge). Namen ohne Punkt erhalten die Domäne; Rückwärtseinträge (PTR) automatisch. Import / Export als CSV oder hosts-Datei.
- **NMOS / DNS-SD (IS-04, Unicast):** Registry einmal eintragen; PTR (`_services._dns-sd._udp`, `_nmos-register._tcp`, `_nmos-query._tcp`, optional der alte Name `_nmos-registration._tcp`), SRV, TXT (`api_proto`, `api_ver`, `api_auth`, `pri`) und A-Einträge werden automatisch veröffentlicht. Mehrere Registries (primär / Backup). Die veröffentlichten Einträge werden angezeigt.
- **Weiterleitung:** nicht lokale Anfragen gehen an den gewählten Upstream-DNS (Cloudflare, Google, Quad9, DNS des PCs oder eigene Adresse), mit **Testen**-Knopf. Modus **Geschlossenes Netz**: keine Weiterleitung, unbekannte Namen sofort NXDOMAIN. Einzelne Namen, `.local` und private Rückwärtsabfragen gehen nie ins Internet.
- **Zusammen mit dem DHCP-Server:** Namen der Geräte, die vom [Technoscope DHCP-Server](https://github.com/Technoscope-Tv/dhcp-sunucusu) (v1.3+) eine Adresse erhalten, erscheinen automatisch als graue Zeilen; manuelle Namen haben Vorrang.
- **Live-Abfrageprotokoll:** Zeit, Client, Abfrage, Typ, Antwort und Dauer; Filter und Leeren.
- **UDP und TCP 53**, EDNS(0), Namenskomprimierung, TC über 512 Byte. Auf der gewählten Netzwerkkarte oder auf allen.
- Ist Port 53 belegt, wird das Programm genannt (Windows-DNS, Internetverbindungsfreigabe / Hyper-V Default Switch, Docker…).
- **Handbuch:** **?** oder **F1** im Programm (offline) · [Deutsch](kilavuz/de.md)
- Einstellungen in `DnsSunucu.ini` neben der exe · **Türkçe, English, Deutsch** · dunkles / helles Design

Zip unter [**Releases**](https://github.com/Technoscope-Tv/dns-sunucusu/releases/latest) herunterladen, entpacken, exe starten und Administratorrechte mit **Ja** bestätigen. Keine Installation nötig. Windows 10/11. In den Geräten: DNS-Server = angezeigte Adresse, Suchdomäne = `yayin`, NMOS-Discovery = Unicast-DNS-SD.

---

Kaynak kodu zip içinde ve bu sayfada · *Source code in the zip and on this page* · *Quellcode im Zip und auf dieser Seite*

© 2026 Kamil Özgen · Technoscope — [MIT License](LICENSE)
