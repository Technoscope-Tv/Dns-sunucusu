# Technoscope DNS Server · Handbuch {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Hauptfenster](../ekran/dns-de-acik.png)

## Wozu dient das Programm? {#ne}

Das Programm macht einen Windows-PC zu einem kleinen **DNS-Server** für das Sendenetz. Es erledigt drei Aufgaben:

- **Name → IP:** Geräte nutzen Namen statt IP-Adressen, z. B. `kamera1.yayin` → `10.0.0.21`. Ändert sich die Adresse eines Geräts, korrigieren Sie eine Zeile.
- **NMOS-Discovery:** ST-2110-Geräte finden die NMOS-Registry selbst per **Unicast-DNS-SD**. Das Programm erzeugt die nötigen PTR-, SRV- und TXT-Einträge.
- **Alle anderen Anfragen:** Mit Internet werden sie an einen Upstream-DNS weitergeleitet. Ohne Internet (**geschlossenes Netz**) erhalten unbekannte Namen sofort „nicht gefunden“ (NXDOMAIN), Geräte warten nicht auf Timeouts.

Das Programm läuft, solange es geöffnet ist, und stoppt beim Schließen. Keine Installation nötig.

## Schnellstart {#hizli}

1. Zip herunterladen, entpacken und `Technoscope_DNS_Sunucusu_….exe` doppelklicken. Die Frage nach Administratorrechten mit **Ja** beantworten (für die Firewall-Regel).
2. Unter **Netzwerkkarte** die Karte des Sendenetzes wählen. Darunter steht die Adresse, die in den Geräten einzutragen ist, z. B. `10.0.0.2`.
3. Die **Domäne** (`yayin`) lassen oder eine eigene eintragen.
4. Unter **Lokale Namen** Namen und IPs eintragen; bei NMOS unter **NMOS-Registry** die Registry hinzufügen.
5. **Starten** klicken. In den Geräten die Adresse dieses Computers als DNS-Server eintragen (siehe [Einstellungen in den Geräten](#cihazlar)).

> Meldet Windows „Unbekannter Herausgeber“: **Weitere Informationen → Trotzdem ausführen**. Das Programm ist nicht signiert.

## Hauptfenster {#ana}

- **Netzwerkkarte:** Die Karte, auf der der Server lauscht. Mit **Auf allen Netzwerkkarten antworten** läuft er auf allen Karten.
- **Domäne:** Wird an Namen ohne Punkt angehängt. Aus `kamera1` wird `kamera1.yayin`. Nicht `.local` verwenden; diese Domäne ist für mDNS reserviert.
- **Starten / Stopp:** Startet und stoppt den Server. Im Betrieb gelten Änderungen an Domäne, Namen, Registries und Weiterleitung **sofort**; ein Stopp ist nicht nötig.
- Oben rechts: Sprache, ☾ / ☀ für das Design und **?** für dieses Handbuch.

## Lokale Namen {#isimler}

Pro Zeile ein Gerät: **Name**, **IP-Adresse** und optional **Notiz**.

- Namen ohne Punkt erhalten die Domäne: `kamera1` → `kamera1.yayin`. Auch ein vollständiger Name ist möglich: `intercom.yayin`.
- Ein Name kann über mehrere Zeilen mehrere IPs haben.
- Rückwärtseinträge (IP → Name, PTR) entstehen automatisch.
- Ungültige Namen oder IPs werden rot angezeigt und nicht verwendet.
- **Importieren:** CSV (`Name;IP;Notiz`, wie Excel speichert) oder hosts-Datei (`10.0.0.21  kamera1`). Vorhandene Zeilen werden nicht doppelt eingefügt.
- **Exportieren:** Speichert die Liste als CSV.
- **Graue Zeilen** stammen vom DHCP-Server; siehe [Zusammen mit dem DHCP-Server](#dhcp).

## NMOS-Registry {#nmos}

![NMOS-Registry](../ekran/dns-de-acik-nmos.png)

Nach AMWA IS-04 suchen NMOS-Geräte die Registry per DNS-SD. Auf diesem Tab tragen Sie die Registry einmal ein, die Einträge werden automatisch veröffentlicht.

| Feld | Beschreibung |
|---|---|
| Name (Instanz) | Anzeigename in DNS-SD, z. B. `nmos-registry-1`. Ohne Punkte. |
| Host | DNS-Name der Registry. Ohne Punkt wird die Domäne angehängt: `nmos-registry-1.yayin`. |
| IP | Adresse der Registry. Läuft sie auf diesem PC (z. B. Easy-NMOS), **Dieser PC** klicken. |
| Reg.-Port | Port der Registration API (`_nmos-register._tcp`). |
| Query-Port | Port der Query API (`_nmos-query._tcp`). Meist identisch mit dem Registrierungsport. |
| api_proto | `http` oder `https`. |
| api_ver | Unterstützte Versionen, z. B. `v1.3` oder `v1.2,v1.3`. |
| api_auth | Ankreuzen, wenn die Registry IS-10-Autorisierung verlangt. |
| pri | Priorität. **Kleinere Zahl = bevorzugt.** 0–99 Produktion, ab 100 Test/Entwicklung. |

Veröffentlichte Einträge:

- `_services._dns-sd._udp.yayin` **PTR** → Diensttypen
- `_nmos-register._tcp.yayin` und `_nmos-query._tcp.yayin` **PTR** → jede Registry
- Für jede Registry ein **SRV** (Port und Host) und ein **TXT** (`api_proto`, `api_ver`, `api_auth`, `pri`)
- Der **A**-Eintrag des Hosts
- Mit **Auch alter Name**: `_nmos-registration._tcp` für Geräte mit IS-04 v1.0–v1.2

Das Feld **Veröffentlichte Einträge** unten zeigt genau das, was die Geräte sehen.

### Backup-Registry {#yedek}

Eine zweite Registry mit höherem `pri` als die erste hinzufügen (z. B. 10 und 20). Die Geräte nutzen zuerst den kleinsten `pri` und wechseln zur Backup-Registry, wenn diese nicht antwortet. Nach **+ Hinzufügen** ist das Formular für die nächste Registry vorbereitet (`pri` +10).

## Weiterleitung und geschlossenes Netz {#iletme}

Für Namen, die nicht in der lokalen Liste stehen, gibt es zwei Möglichkeiten:

- **An Upstream-DNS weiterleiten:** Cloudflare `1.1.1.1`, Google `8.8.8.8`, Quad9 `9.9.9.9`, die DNS-Einstellung dieses Computers oder eine eigene Adresse (`10.1.1.1` oder `10.1.1.1:5353`). **Testen** fragt den Upstream-Server nach `example.com` und zeigt die Zeit.
- **Geschlossenes Netz:** Keine Weiterleitung; unbekannte Namen erhalten sofort NXDOMAIN. Empfohlen für Sendenetze ohne Internet.

Einzelne Namen (`kamera9`), `.local`-Namen und private Rückwärtsabfragen (`10.x`, `172.16–31.x`, `192.168.x`) gehen **nie** ins Internet.

**Timeout:** Die längste Wartezeit auf den Upstream-Server. Ohne Antwort erhält das Gerät SERVFAIL.

## Abfrageprotokoll {#kayit}

Jede Anfrage ist eine Zeile: Zeit, Client-IP, abgefragter Name, Typ, Antwort und Dauer (ms).

| Farbe | Bedeutung |
|---|---|
| Grün | Aus der lokalen Liste beantwortet |
| Normal | An Upstream-DNS weitergeleitet |
| Orange | Nicht gefunden (NXDOMAIN) |
| Rot | Fehler (SERVFAIL usw.) |

Das Feld **Filter** filtert nach Name, IP, Antwort oder Typ (z. B. `PTR`, `10.0.0.21`, `nmos`). **Leeren** löscht die Liste. Programmmeldungen (Start, DHCP-Namen) erscheinen ebenfalls hier.

## Zusammen mit dem DHCP-Server {#dhcp}

Der [Technoscope DHCP Server](https://github.com/Technoscope-Tv/dhcp-server) ab v1.3 teilt die Namen der Geräte, denen er Adressen gibt, in `C:\ProgramData\Technoscope\DhcpKiralar.txt`. Der DNS-Server prüft diese Datei alle paar Sekunden:

- Gerätenamen werden zu DNS-Namen: `CAM Studio_B` → `cam-studio-b.yayin`.
- Sie erscheinen als **graue**, schreibgeschützte Zeilen; im Abfrageprotokoll steht eine `DHCP:`-Zeile.
- **Manuell eingetragene Namen haben Vorrang.** Kommt derselbe Name auch per DHCP, wird der manuelle verwendet.
- Sie verschwinden, wenn die Lease endet oder der DHCP-Server stoppt.
- Zum Abschalten **Auch Gerätenamen vom DHCP-Server übernehmen** abwählen.

> Ab DHCP-Server v1.5 **DNS-Server vergeben** ankreuzen: Geräte mit DHCP-Adresse erhalten DNS-Server und Domäne automatisch.

## Einstellungen in den Geräten {#cihazlar}

| Gerät | Einstellung |
|---|---|
| Windows-PC | Netzwerkadapter → IPv4-Eigenschaften → **Bevorzugter DNS-Server**: Adresse dieses Computers. Erweitert → DNS → **DNS-Suffix dieser Verbindung**: `yayin` |
| NMOS-Gerät (Kamera, Gateway, Multiviewer) | Discovery / Registrierung: **Unicast-DNS-SD**. DNS-Server: Adresse dieses Computers. DNS-SD-Domäne: `yayin` |
| Easy-NMOS / nmos-cpp | `"domain": "yayin"` in der Konfigurationsdatei; dieser Computer als DNS-Server in den Netzwerkeinstellungen |
| Andere Geräte | Adresse dieses Computers als DNS-Server; `yayin` als **Suchdomäne**, falls vorhanden |

Test von einem Windows-PC in der Eingabeaufforderung:

```
nslookup kamera1.yayin 10.0.0.2
nslookup -type=PTR _nmos-register._tcp.yayin 10.0.0.2
nslookup -type=SRV nmos-registry-1._nmos-register._tcp.yayin 10.0.0.2
```


## Aktualisierung {#guncelleme}

Beim Start prüft das Programm einmal im Internet, ob es eine neue Version gibt. Ohne Internet wird nichts angezeigt.

- Gibt es eine neue Version, erscheint im Kopfbereich statt "by Kamil Özgen · Technoscope" ein gelber Link: **Neue Version vX.Y verfügbar · Aktualisieren**.
- Nach einem Klick fragt das Programm nach. Mit **Ja** lädt es die neue Version in denselben Ordner, startet sie und löscht die alte exe.
- Das Programm installiert nie etwas von selbst. Ohne Klick ändert sich nichts.
- Läuft der DNS-Server, ihn zuerst stoppen.
- Ihre Einstellungen bleiben erhalten.
- Liegt das Programm in einem Ordner ohne Schreibrecht, öffnet sich die Release-Seite im Browser; dort die neue Zip-Datei laden.
- Zeigt eine Desktop-Verknüpfung auf die alte exe, die Verknüpfung für die neue exe neu anlegen (der Dateiname enthält die Version).
## Fehlerbehebung {#sorunlar}

**„Port 53 ist belegt“**
Ein anderes Programm belegt den Port; das Programm nennt es. Häufige Ursachen: DNS-Server-Rolle unter Windows Server (`dns.exe`), Internetverbindungsfreigabe / Mobiler Hotspot / Hyper-V „Default Switch“ (Dienst SharedAccess), Docker Desktop, WSL oder ein anderes DNS-Programm. Das Programm schließen bzw. den Dienst stoppen. Oft hilft es auch, statt **alle Karten** nur die Karte des Sendenetzes zu wählen.

**Ein Gerät findet einen Namen nicht**
Ins Abfrageprotokoll schauen. Gibt es keine Zeile vom Gerät, kommen seine Anfragen nicht an: DNS-Server-Adresse im Gerät und Firewall prüfen (Programm als Administrator starten). Ist die Zeile orange (NXDOMAIN), steht der Name nicht in der Liste; Schreibweise und Domäne prüfen.

**Ein NMOS-Gerät findet die Registry nicht**
Im Protokoll nach einer `_nmos-register._tcp`-Anfrage suchen. Fehlt sie, nutzt das Gerät kein Unicast-DNS-SD oder eine andere Domäne. Ist die Anfrage da, das Gerät registriert sich aber nicht, IP, Port und `api_ver` der Registry prüfen; `http://<registry-ip>:<port>/x-nmos/` sollte sich im Browser öffnen.

**Warnung „Keine Administratorrechte“**
Das Programm startet auch ohne Administratorrechte, kann dann aber keine Firewall-Regel anlegen; Anfragen anderer Geräte können blockiert werden. Programm per Rechtsklick → **Als Administrator ausführen** starten.

## Einstellungsdatei {#ayarlar}

Alle Einstellungen, Namen und Registries stehen in `DnsSunucu.ini` neben der exe und werden beim Schließen gespeichert. Liegt die exe in einem schreibgeschützten Ordner (z. B. Programme), wird die Datei unter `%AppData%\Technoscope\` gespeichert. Exe und ini-Datei zusammen auf einen USB-Stick kopieren, um die Einstellungen auf einen anderen Computer mitzunehmen.

## Kontakt {#iletisim}

Fragen und Vorschläge: der Link **Kontakt** im Programm oder info@technoscopetv.com. Neue Versionen: [github.com/Technoscope-Tv/dns-server](https://github.com/Technoscope-Tv/dns-server). Videos: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
