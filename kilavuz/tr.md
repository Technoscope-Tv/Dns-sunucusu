# Technoscope DNS Server · Kullanım kılavuzu {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Ana ekran](../ekran/dns-tr-acik.png)

## Ne işe yarar? {#ne}

Bu program Windows bilgisayarı yayın ağı için küçük bir **DNS sunucusuna** çevirir. Üç işi vardır:

- **İsim → IP:** Cihazlar IP adresi yerine isim kullanır, ör. `kamera1.yayin` → `10.0.0.21`. Bir cihazın adresi değişirse tek satırı düzeltirsiniz.
- **NMOS keşfi:** ST 2110 cihazları NMOS registry'yi **unicast DNS-SD** ile kendiliğinden bulur. Gerekli PTR, SRV ve TXT kayıtlarını program oluşturur.
- **Geri kalan sorgular:** İnternet varsa üst DNS'e iletilir. İnternet yoksa (**kapalı ağ**) bilinmeyen isimlere hemen "yok" (NXDOMAIN) cevabı verilir, cihazlar zaman aşımı beklemez.

Program açıkken çalışır, kapatınca durur. Kurulum gerekmez.

## Hızlı başlangıç {#hizli}

1. Zip'i indirin, açın, `Technoscope_DNS_Sunucusu_….exe` dosyasına çift tıklayın. Yönetici izni sorulursa **Evet** deyin (güvenlik duvarı kuralı için).
2. **Ağ kartı** listesinden yayın ağına bağlı kartı seçin. Altında cihazlara yazılacak adres görünür, ör. `10.0.0.2`.
3. **Alan adı** kutusunu bırakın (`yayin`) ya da kendi adınızı yazın.
4. **Yerel isimler** sekmesinde isim ve IP'leri girin; NMOS kullanıyorsanız **NMOS registry** sekmesinde registry'yi ekleyin.
5. **Başlat**'a basın. Cihazlarda DNS sunucusu olarak bu bilgisayarın adresini yazın (bkz. [Cihazlarda yapılacak ayarlar](#cihazlar)).

> Windows "bilinmeyen yayıncı" uyarısı verirse: **Ek bilgi → Yine de çalıştır**. Program imzasızdır.

## Ana ekran {#ana}

- **Ağ kartı:** Sunucunun dinleyeceği kart. **Tüm ağ kartlarında cevap ver** işaretlenirse bütün kartlarda çalışır.
- **Alan adı:** Noktasız isimlere eklenen ek. `kamera1` yazarsanız tam adı `kamera1.yayin` olur. `.local` kullanmayın; o mDNS'e ayrılmıştır.
- **Başlat / Durdur:** Sunucuyu açar ve kapatır. Çalışırken alan adı, isimler, registry ve iletme ayarları **hemen** geçerli olur; durdurmanız gerekmez.
- Sağ üstte dil seçimi, ☾ / ☀ tema düğmesi ve **?** ile bu kılavuz.

## Yerel isimler {#isimler}

Tabloya her satıra bir cihaz yazın: **İsim**, **IP adresi** ve isteğe bağlı **Not**.

- Noktasız isimlere alan adı eklenir: `kamera1` → `kamera1.yayin`. Tam ad da yazabilirsiniz: `intercom.yayin`.
- Bir isme birden fazla satırla birden fazla IP verilebilir.
- Ters sorgu (IP → isim, PTR) kendiliğinden oluşur.
- Hatalı isim ya da IP kırmızı görünür ve kullanılmaz.
- **İçe aktar:** CSV (`isim;ip;not`, Excel'in kaydettiği biçim) ya da hosts dosyası (`10.0.0.21  kamera1`). Zaten olan satırlar tekrar eklenmez.
- **Dışa aktar:** Listeyi CSV olarak kaydeder.
- **Gri satırlar** DHCP Server'dan gelir; bkz. [DHCP Server ile birlikte](#dhcp).

## NMOS registry {#nmos}

![NMOS registry](../ekran/dns-tr-acik-nmos.png)

AMWA IS-04'e göre NMOS cihazları registry'yi DNS-SD ile arar. Bu sekmede registry'yi bir kez tanımlarsınız, kayıtlar kendiliğinden yayınlanır.

| Alan | Açıklama |
|---|---|
| Ad (örnek adı) | DNS-SD'deki görünen ad, ör. `nmos-registry-1`. Nokta içeremez. |
| Host | Registry'nin DNS adı. Noktasızsa alan adı eklenir: `nmos-registry-1.yayin`. |
| IP | Registry'nin adresi. Registry bu bilgisayarda çalışıyorsa (ör. Easy-NMOS) **Bu PC**'ye basın. |
| Kayıt port | Registration API portu (`_nmos-register._tcp`). |
| Sorgu port | Query API portu (`_nmos-query._tcp`). Çoğu registry'de kayıt portuyla aynıdır. |
| api_proto | `http` ya da `https`. |
| api_ver | Desteklenen sürümler, ör. `v1.3` ya da `v1.2,v1.3`. |
| api_auth | Registry IS-10 yetkilendirmesi istiyorsa işaretleyin. |
| pri | Öncelik. **Küçük sayı = öncelikli.** 0–99 canlı yayın, 100 ve üstü test/geliştirme. |

Yayınlanan kayıtlar:

- `_services._dns-sd._udp.yayin` **PTR** → hizmet türleri
- `_nmos-register._tcp.yayin` ve `_nmos-query._tcp.yayin` **PTR** → her registry
- Her registry için **SRV** (port ve host) ve **TXT** (`api_proto`, `api_ver`, `api_auth`, `pri`)
- Host'un **A** kaydı
- **Eski isim de** işaretliyse IS-04 v1.0–v1.2 cihazları için `_nmos-registration._tcp`

Ekranın altındaki **Yayınlanan kayıtlar** kutusu cihazların göreceği kayıtların aynısını gösterir.

### Yedek registry {#yedek}

İkinci bir registry ekleyin ve `pri` değerini birincisinden büyük verin (ör. 10 ve 20). Cihazlar önce küçük `pri`'yi kullanır, o cevap vermezse yedeğe geçer. **+ Ekle**'ye bastıktan sonra form bir sonraki registry için hazır gelir (`pri` +10).

## İletme ve kapalı ağ {#iletme}

Yerel listede olmayan isimler için iki seçenek vardır:

- **Üst DNS sunucusuna ilet:** Cloudflare `1.1.1.1`, Google `8.8.8.8`, Quad9 `9.9.9.9`, bu bilgisayarın kendi DNS ayarı ya da yazacağınız bir adres (`10.1.1.1` ya da `10.1.1.1:5353`). **Dene** düğmesi üst sunucuya `example.com` sorar ve süreyi gösterir.
- **Kapalı ağ:** İletme yapılmaz; bilinmeyen isimlere hemen NXDOMAIN döner. İnternet olmayan yayın ağları için önerilir.

Tek isimler (`kamera9`), `.local` adları ve özel ağların ters sorguları (`10.x`, `172.16–31.x`, `192.168.x`) **hiçbir zaman** internete gönderilmez.

**Zaman aşımı:** Üst sunucudan cevap beklenen en uzun süre. Cevap gelmezse cihaza SERVFAIL döner.

## Sorgu kaydı {#kayit}

Gelen her sorgu bir satırdır: zaman, istemci IP'si, sorgulanan ad, tip, cevap ve süre (ms).

| Renk | Anlamı |
|---|---|
| Yeşil | Yerel listeden cevaplandı |
| Normal | Üst DNS'e iletildi |
| Turuncu | Bulunamadı (NXDOMAIN) |
| Kırmızı | Hata (SERVFAIL vb.) |

**Filtre** kutusu isim, IP, cevap ya da tipe göre süzer (ör. `PTR`, `10.0.0.21`, `nmos`). **Temizle** listeyi boşaltır. Program mesajları (başlatma, DHCP isimleri) da bu listede görünür.

## DHCP Server ile birlikte {#dhcp}

[Technoscope DHCP Server](https://github.com/Technoscope-Tv/dhcp-server) v1.3 ve üstü, adres verdiği cihazların adlarını `C:\ProgramData\Technoscope\DhcpKiralar.txt` dosyasında paylaşır. DNS Server bu dosyaya birkaç saniyede bir bakar:

- Cihaz adları DNS adına çevrilir: `CAM Studio_B` → `cam-studio-b.yayin`.
- Tabloda **gri** ve düzenlenemez satırlar olarak görünürler; sorgu kaydına `DHCP:` satırı düşer.
- **Elle girilen isim önceliklidir.** Aynı isim DHCP'den de gelirse elle girilen kullanılır.
- Kirası biten ya da DHCP Server durunca listeden düşerler.
- Kapatmak için **DHCP Server'dan gelen cihaz isimlerini de ekle** kutusunu kaldırın.

> DHCP Server v1.5 ve üstünde **DNS sunucusu ver** kutusunu işaretleyin: DHCP'den adres alan cihazlar DNS sunucusunu ve alan adını da kendiliğinden alır.

## Cihazlarda yapılacak ayarlar {#cihazlar}

| Cihaz | Ayar |
|---|---|
| Windows bilgisayar | Ağ bağdaştırıcısı → IPv4 özellikleri → **Tercih edilen DNS sunucusu**: bu bilgisayarın adresi. Gelişmiş → DNS → **Bu bağlantının DNS soneki**: `yayin` |
| NMOS cihazı (kamera, gateway, multiviewer) | Discovery / Registration: **unicast DNS-SD**. DNS sunucusu: bu bilgisayarın adresi. DNS-SD alanı (domain): `yayin` |
| Easy-NMOS / nmos-cpp | Ayar dosyasında `"domain": "yayin"`; ağ ayarlarında DNS sunucusu bu bilgisayar |
| Diğer cihazlar | DNS sunucusu alanına bu bilgisayarın adresi; varsa **search domain** alanına `yayin` |

Bir Windows bilgisayardan test etmek için Komut İstemi'nde:

```
nslookup kamera1.yayin 10.0.0.2
nslookup -type=PTR _nmos-register._tcp.yayin 10.0.0.2
nslookup -type=SRV nmos-registry-1._nmos-register._tcp.yayin 10.0.0.2
```


## Güncelleme {#guncelleme}

Program açılışta internetten yeni sürüm olup olmadığına bir kez bakar. İnternet yoksa hiçbir şey göstermez.

- Yeni sürüm varsa başlıkta "by Kamil Özgen · Technoscope" yazısının yerinde sarı bir bağlantı çıkar: **Yeni sürüm vX.Y hazır · Güncelle**.
- Bağlantıya basınca program onay ister. **Evet** derseniz yeni sürümü indirir, aynı klasöre koyar, yeni sürümü açar ve eski exe'yi siler.
- Program kendiliğinden hiçbir şey kurmaz. Siz basmadıkça bir şey değişmez.
- DNS sunucusu çalışıyorsa önce durdurun.
- Ayarlarınız korunur.
- Program yazılamayan bir klasördeyse sürüm sayfası tarayıcıda açılır; yeni zip'i oradan indirin.
- Masaüstü kısayolu eski exe'yi gösteriyorsa yeni exe için kısayolu yeniden oluşturun (dosya adında sürüm numarası var).
## Sorun giderme {#sorunlar}

**"53 numaralı port kullanımda"**
Port başka bir program tarafından tutuluyor; program kullananı söyler. Sık görülenler: Windows Server'da DNS Server rolü (`dns.exe`), Internet Bağlantı Paylaşımı / Mobil etkin nokta / Hyper-V "Default Switch" (SharedAccess hizmeti), Docker Desktop, WSL ya da başka bir DNS programı. O programı kapatın veya hizmeti durdurun. **Tüm kartlar** yerine sadece yayın ağının kartını seçmek de çoğu zaman sorunu çözer.

**Cihaz isim bulamıyor**
Sorgu kaydına bakın. Cihazın satırı hiç yoksa sorgu buraya gelmiyordur: cihazdaki DNS sunucusu adresini ve güvenlik duvarını kontrol edin (programı yönetici olarak çalıştırın). Satır turuncuysa (NXDOMAIN) sorulan ad listede yoktur; yazımı ve alan adını kontrol edin.

**NMOS cihazı registry'yi bulamıyor**
Sorgu kaydında `_nmos-register._tcp` sorgusunu arayın. Hiç yoksa cihaz unicast DNS-SD'de değildir ya da farklı bir alan adı (domain) kullanıyordur. Sorgu var ama cihaz yine kaydolmuyorsa registry'nin IP, port ve `api_ver` değerlerini kontrol edin; tarayıcıda `http://<registry-ip>:<port>/x-nmos/` adresi açılmalıdır.

**Yönetici izni yok uyarısı**
Program yönetici izni olmadan da açılır ama güvenlik duvarı kuralı eklenemez; diğer cihazların sorguları engellenebilir. Programı sağ tıklayıp **Yönetici olarak çalıştır** ile açın.

## Ayar dosyası {#ayarlar}

Tüm ayarlar, isimler ve registry'ler exe'nin yanındaki `DnsSunucu.ini` dosyasında saklanır; program kapanırken kaydedilir. Exe yazılamayan bir klasördeyse (ör. Program Files) dosya `%AppData%\Technoscope\` altına yazılır. Exe'yi ve ini dosyasını birlikte bir USB belleğe kopyalayarak ayarlarınızı başka bilgisayara taşıyabilirsiniz.

## İletişim {#iletisim}

Soru ve öneriler için programdaki **İletişim** bağlantısı ya da info@technoscopetv.com. Yeni sürümler: [github.com/Technoscope-Tv/dns-server](https://github.com/Technoscope-Tv/dns-server). Videolar: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
