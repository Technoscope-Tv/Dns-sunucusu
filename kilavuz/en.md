# Technoscope DNS Server · User manual {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Main window](../ekran/dns-en-acik.png)

## What does it do? {#ne}

This program turns a Windows PC into a small **DNS server** for the broadcast network. It does three things:

- **Name → IP:** Devices use names instead of IP addresses, e.g. `camera1.yayin` → `10.0.0.21`. If a device's address changes, you fix one line.
- **NMOS discovery:** ST 2110 devices find the NMOS registry by themselves via **unicast DNS-SD**. The program creates the required PTR, SRV and TXT records.
- **All other queries:** Forwarded to an upstream DNS when there is internet. Without internet (**closed network**), unknown names get "not found" (NXDOMAIN) at once, so devices don't wait for timeouts.

The program works while it is open and stops when you close it. No installation needed.

## Quick start {#hizli}

1. Download and unzip, then double-click `Technoscope_DNS_Sunucusu_….exe`. Click **Yes** when asked for administrator rights (needed for the firewall rule).
2. Choose the card connected to the broadcast network in **Network card**. The address to enter on the devices appears below it, e.g. `10.0.0.2`.
3. Keep the **Domain** (`yayin`) or type your own.
4. Enter names and IPs in **Local names**; if you use NMOS, add the registry in **NMOS registry**.
5. Click **Start**. On the devices, enter this computer's address as DNS server (see [Device settings](#cihazlar)).

> If Windows shows "unknown publisher": **More info → Run anyway**. The program is unsigned.

## Main window {#ana}

- **Network card:** The card the server listens on. With **Answer on all network cards** it works on every card.
- **Domain:** Added to names without a dot. `camera1` becomes `camera1.yayin`. Don't use `.local`; it is reserved for mDNS.
- **Start / Stop:** Starts and stops the server. While running, changes to the domain, names, registries and forwarding apply **immediately**; there is no need to stop.
- Top right: language, ☾ / ☀ theme button and **?** for this manual.

## Local names {#isimler}

Enter one device per row: **Name**, **IP address** and an optional **Note**.

- Names without a dot get the domain: `camera1` → `camera1.yayin`. You can also enter a full name: `intercom.yayin`.
- A name can have several IPs on several rows.
- Reverse lookups (IP → name, PTR) are created automatically.
- An invalid name or IP is shown in red and not used.
- **Import:** CSV (`name;ip;note`, as saved by Excel) or a hosts file (`10.0.0.21  camera1`). Rows that already exist are not added again.
- **Export:** Saves the list as CSV.
- **Grey rows** come from DHCP Server; see [Working with DHCP Server](#dhcp).

## NMOS registry {#nmos}

![NMOS registry](../ekran/dns-en-acik-nmos.png)

According to AMWA IS-04, NMOS devices look for the registry via DNS-SD. You define the registry once on this tab and the records are published automatically.

| Field | Description |
|---|---|
| Name (instance) | Display name in DNS-SD, e.g. `nmos-registry-1`. Must not contain dots. |
| Host | DNS name of the registry. Without a dot the domain is added: `nmos-registry-1.yayin`. |
| IP | Address of the registry. If the registry runs on this PC (e.g. Easy-NMOS), click **This PC**. |
| Reg. port | Registration API port (`_nmos-register._tcp`). |
| Query port | Query API port (`_nmos-query._tcp`). Usually the same as the registration port. |
| api_proto | `http` or `https`. |
| api_ver | Supported versions, e.g. `v1.3` or `v1.2,v1.3`. |
| api_auth | Tick if the registry requires IS-10 authorisation. |
| pri | Priority. **Lower number = preferred.** 0–99 production, 100 and above test/development. |

Published records:

- `_services._dns-sd._udp.yayin` **PTR** → service types
- `_nmos-register._tcp.yayin` and `_nmos-query._tcp.yayin` **PTR** → each registry
- For each registry an **SRV** (port and host) and a **TXT** (`api_proto`, `api_ver`, `api_auth`, `pri`)
- The **A** record of the host
- With **Legacy name too**: `_nmos-registration._tcp` for IS-04 v1.0–v1.2 devices

The **Published records** box at the bottom shows exactly what the devices will see.

### Backup registry {#yedek}

Add a second registry with a higher `pri` than the first (e.g. 10 and 20). Devices use the lowest `pri` first and switch to the backup if it doesn't answer. After **+ Add** the form is prepared for the next registry (`pri` +10).

## Forwarding and closed network {#iletme}

For names that are not in the local list there are two options:

- **Forward to upstream DNS:** Cloudflare `1.1.1.1`, Google `8.8.8.8`, Quad9 `9.9.9.9`, this computer's own DNS setting or an address you type (`10.1.1.1` or `10.1.1.1:5353`). **Test** asks the upstream server for `example.com` and shows the time.
- **Closed network:** No forwarding; unknown names get NXDOMAIN at once. Recommended for broadcast networks without internet.

Single names (`camera9`), `.local` names and private reverse lookups (`10.x`, `172.16–31.x`, `192.168.x`) are **never** sent to the internet.

**Timeout:** The longest wait for the upstream server. Without an answer the device gets SERVFAIL.

## Query log {#kayit}

Every query is one row: time, client IP, queried name, type, answer and duration (ms).

| Colour | Meaning |
|---|---|
| Green | Answered from the local list |
| Normal | Forwarded to upstream DNS |
| Orange | Not found (NXDOMAIN) |
| Red | Error (SERVFAIL etc.) |

The **Filter** box filters by name, IP, answer or type (e.g. `PTR`, `10.0.0.21`, `nmos`). **Clear** empties the list. Program messages (start, DHCP names) also appear in this list.

## Working with DHCP Server {#dhcp}

[Technoscope DHCP Server](https://github.com/Technoscope-Tv/dhcp-server) v1.3 and later shares the names of the devices it gives addresses to in `C:\ProgramData\Technoscope\DhcpKiralar.txt`. DNS Server checks this file every few seconds:

- Device names are turned into DNS names: `CAM Studio_B` → `cam-studio-b.yayin`.
- They appear as **grey**, read-only rows; the query log shows a `DHCP:` line.
- **Names entered by hand take priority.** If the same name also comes from DHCP, the manual one is used.
- They disappear when the lease ends or DHCP Server stops.
- To turn this off, untick **Also add device names from DHCP Server**.

> In DHCP Server v1.5 and later, tick **Give DNS server**: devices that get their address from DHCP also get the DNS server and the domain automatically.

## Device settings {#cihazlar}

| Device | Setting |
|---|---|
| Windows PC | Network adapter → IPv4 properties → **Preferred DNS server**: this computer's address. Advanced → DNS → **DNS suffix for this connection**: `yayin` |
| NMOS device (camera, gateway, multiviewer) | Discovery / registration: **unicast DNS-SD**. DNS server: this computer's address. DNS-SD domain: `yayin` |
| Easy-NMOS / nmos-cpp | `"domain": "yayin"` in the config file; this computer as DNS server in the network settings |
| Other devices | This computer's address as DNS server; `yayin` as **search domain** if available |

To test from a Windows PC, in Command Prompt:

```
nslookup camera1.yayin 10.0.0.2
nslookup -type=PTR _nmos-register._tcp.yayin 10.0.0.2
nslookup -type=SRV nmos-registry-1._nmos-register._tcp.yayin 10.0.0.2
```


## Updates {#guncelleme}

When it starts, the program checks once on the internet whether a new version exists. Without internet it shows nothing.

- If there is a new version, a yellow link replaces "by Kamil Özgen · Technoscope" in the header: **New version vX.Y available · Update**.
- Click it and the program asks first. If you click **Yes**, it downloads the new version into the same folder, starts it and deletes the old exe.
- The program never installs anything by itself. Nothing changes until you click.
- If the DNS server is running, stop it first.
- Your settings are kept.
- If the program is in a folder it cannot write to, the release page opens in your browser; download the new zip there.
- If a desktop shortcut points to the old exe, create it again for the new exe (the file name contains the version).
## Troubleshooting {#sorunlar}

**"Port 53 is in use"**
Another program holds the port; the program tells you which one. Common causes: the DNS Server role on Windows Server (`dns.exe`), Internet Connection Sharing / Mobile hotspot / Hyper-V "Default Switch" (SharedAccess service), Docker Desktop, WSL or another DNS program. Close that program or stop the service. Choosing only the broadcast network's card instead of **all cards** often solves it too.

**A device can't find a name**
Look at the query log. If there is no row from the device, its queries don't reach this server: check the DNS server address on the device and the firewall (run the program as administrator). If the row is orange (NXDOMAIN), the name is not in the list; check the spelling and the domain.

**An NMOS device can't find the registry**
Look for a `_nmos-register._tcp` query in the log. If there is none, the device is not using unicast DNS-SD or uses a different domain. If the query is there but the device still doesn't register, check the registry's IP, port and `api_ver`; `http://<registry-ip>:<port>/x-nmos/` should open in a browser.

**No administrator rights warning**
The program also opens without administrator rights, but the firewall rule cannot be added and queries from other devices may be blocked. Right-click the program and choose **Run as administrator**.

## Settings file {#ayarlar}

All settings, names and registries are stored in `DnsSunucu.ini` next to the exe and saved when the program closes. If the exe is in a folder that can't be written (e.g. Program Files), the file goes to `%AppData%\Technoscope\`. Copy the exe and the ini file together to a USB stick to take your settings to another computer.

## Contact {#iletisim}

Questions and ideas: the **Contact** link in the program or info@technoscopetv.com. New versions: [github.com/Technoscope-Tv/dns-server](https://github.com/Technoscope-Tv/dns-server). Videos: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
