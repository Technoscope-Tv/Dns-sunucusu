// Technoscope DNS Server
// by Kamil Özgen · Technoscope — MIT License
// Yayın sahası ve NMOS / ST 2110 ağları için küçük DNS sunucusu (Windows, .NET Framework 4.x)
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Technoscope DNS Server")]
[assembly: AssemblyProduct("Technoscope DNS Server")]
[assembly: AssemblyCompany("Kamil Özgen · Technoscope")]
[assembly: AssemblyCopyright("© 2026 Kamil Özgen · Technoscope")]
[assembly: AssemblyDescription("Yayın sahası ve NMOS / ST 2110 ağları için DNS sunucusu")]
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: AssemblyFileVersion("1.4.0.0")]

namespace Technoscope
{
    static class Dil
    {
        public static int K;
        public static readonly string[] Kodlar = { "tr", "en", "de" };
        public static readonly string[] Adlar = { "Türkçe", "English", "Deutsch" };
        public static string T(string tr, string en, string de) { return K == 1 ? en : K == 2 ? de : tr; }
        public static System.Globalization.CultureInfo Kultur { get { return new System.Globalization.CultureInfo(K == 1 ? "en-US" : K == 2 ? "de-DE" : "tr-TR"); } }

        // Kayıtlı dil; yoksa Windows'un dili
        public static void Yukle(string dosya)
        {
            string w = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            K = w == "tr" ? 0 : w == "de" ? 2 : 1;
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                        if (s.StartsWith("AYAR|dil|")) { int i = Array.IndexOf(Kodlar, s.Substring(9)); if (i >= 0) K = i; }
            }
            catch { }
        }
    }

    // Koyu / açık tema. İlk açılışta Windows'un temasına uyar, sonra seçim hatırlanır.
    static class Tema
    {
        public static bool Koyu;

        public static Color Zemin { get { return Koyu ? Color.FromArgb(28, 30, 34) : Color.FromArgb(244, 247, 251); } }
        public static Color Yuzey { get { return Koyu ? Color.FromArgb(38, 41, 46) : Color.White; } }
        public static Color Giris { get { return Koyu ? Color.FromArgb(22, 24, 28) : Color.White; } }
        public static Color Dugme { get { return Koyu ? Color.FromArgb(54, 58, 66) : SystemColors.Control; } }
        public static Color Kenar { get { return Koyu ? Color.FromArgb(78, 84, 94) : Color.FromArgb(200, 205, 212); } }
        public static Color Metin { get { return Koyu ? Color.FromArgb(228, 232, 238) : Color.FromArgb(40, 50, 65); } }
        public static Color Ikincil { get { return Koyu ? Color.FromArgb(160, 170, 185) : Color.FromArgb(60, 70, 85); } }
        public static Color Yesil { get { return Koyu ? Color.FromArgb(95, 210, 135) : Color.FromArgb(20, 130, 70); } }
        public static Color Kirmizi { get { return Koyu ? Color.FromArgb(255, 120, 120) : Color.FromArgb(200, 40, 40); } }
        public static Color Turuncu { get { return Koyu ? Color.FromArgb(240, 180, 90) : Color.FromArgb(170, 100, 0); } }
        public static readonly Color Mavi = Color.FromArgb(30, 144, 255);
        public static readonly Color Baslik = Color.FromArgb(8, 16, 32);

        public static void Yukle(string dosya)
        {
            Koyu = false;
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    if (v is int) Koyu = (int)v == 0;
                }
            }
            catch { }
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                        if (s.StartsWith("AYAR|tema|")) Koyu = s.Substring(10) == "koyu";
            }
            catch { }
        }

        public static string AyarSatiri() { return "AYAR|tema|" + (Koyu ? "koyu" : "acik"); }

        public static Button Dugmesi(Point konum, Action degisti)
        {
            var b = new Button
            {
                Text = Koyu ? "☀" : "☾", Location = konum, Size = new Size(30, 24), Tag = "sabit",
                FlatStyle = FlatStyle.Flat, BackColor = Baslik, ForeColor = Color.White, Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Symbol", 10f), TabStop = false
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 120);
            new ToolTip().SetToolTip(b, Koyu ? Dil.T("Açık tema", "Light theme", "Helles Design") : Dil.T("Koyu tema", "Dark theme", "Dunkles Design"));
            b.Click += (o, e) => { Koyu = !Koyu; degisti(); };
            return b;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);

        static void TutamactaCalistir(Control c, Action<Control> is_)
        {
            if (c.IsHandleCreated) { try { is_(c); } catch { } }
            else c.HandleCreated += (o, e) => { try { is_(c); } catch { } };
        }

        public static void Uygula(Form f)
        {
            f.BackColor = Zemin; f.ForeColor = Metin;
            if (Koyu)
                TutamactaCalistir(f, c =>
                {
                    int v = 1;
                    if (DwmSetWindowAttribute(c.Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(c.Handle, 19, ref v, 4);
                });
            foreach (Control c in f.Controls) Boya(c);
        }

        static void KoyuKaydirma(Control c)
        {
            if (Koyu) TutamactaCalistir(c, k => SetWindowTheme(k.Handle, "DarkMode_Explorer", null));
        }

        static void Boya(Control c)
        {
            if ("baslik".Equals(c.Tag) || "sabit".Equals(c.Tag)) return;
            if (c is Button)
            {
                var b = (Button)c;
                if (Koyu) { b.FlatStyle = FlatStyle.Flat; b.BackColor = Dugme; b.ForeColor = Metin; b.FlatAppearance.BorderColor = Kenar; }
            }
            else if (c is TextBox)
            {
                c.BackColor = Giris; c.ForeColor = Metin;
                if (Koyu) ((TextBox)c).BorderStyle = BorderStyle.FixedSingle;
                KoyuKaydirma(c);
            }
            else if (c is ComboBox)
            {
                c.BackColor = Giris; c.ForeColor = Metin;
                if (Koyu) ((ComboBox)c).FlatStyle = FlatStyle.Flat;
            }
            else if (c is DataGridView) Tablo((DataGridView)c);
            else if (c is ListView) { c.BackColor = Giris; c.ForeColor = Metin; ListeBasligi((ListView)c); KoyuKaydirma(c); }
            else if (c is CheckBox || c is RadioButton) c.ForeColor = Metin;
            else if (c is LinkLabel) { }
            else if (c is Label) c.ForeColor = c.ForeColor.ToArgb() == Color.FromArgb(60, 70, 85).ToArgb() ? Ikincil : Metin;
            else if (c is NumericUpDown) { c.BackColor = Giris; c.ForeColor = Metin; if (Koyu) ((NumericUpDown)c).BorderStyle = BorderStyle.FixedSingle; }
            else if (c is UserControl || c is Panel) c.BackColor = Yuzey;
            foreach (Control k in c.Controls) Boya(k);
        }

        static void Tablo(DataGridView g)
        {
            g.BackgroundColor = Giris; g.GridColor = Kenar; g.BorderStyle = BorderStyle.FixedSingle;
            g.EnableHeadersVisualStyles = false;
            g.DefaultCellStyle.BackColor = Giris; g.DefaultCellStyle.ForeColor = Metin;
            g.DefaultCellStyle.SelectionBackColor = Koyu ? Color.FromArgb(40, 80, 130) : Color.FromArgb(205, 228, 252);
            g.DefaultCellStyle.SelectionForeColor = Metin;
            g.ColumnHeadersDefaultCellStyle.BackColor = Dugme; g.ColumnHeadersDefaultCellStyle.ForeColor = Metin;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Dugme;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            KoyuKaydirma(g);
        }

        static void ListeBasligi(ListView lv)
        {
            if (!Koyu) return;
            lv.OwnerDraw = true;
            lv.DrawColumnHeader += (o, e) =>
            {
                using (var b = new SolidBrush(Dugme)) e.Graphics.FillRectangle(b, e.Bounds);
                using (var p = new Pen(Kenar)) e.Graphics.DrawLine(p, e.Bounds.Right - 1, e.Bounds.Top + 3, e.Bounds.Right - 1, e.Bounds.Bottom - 4);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, lv.Font, new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height), Metin,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            };
            lv.DrawItem += (o, e) => e.DrawDefault = true;
            lv.DrawSubItem += (o, e) => e.DrawDefault = true;
        }
    }

    // Windows yardımcıları
    static class Ag
    {
        public static int Calistir(string exe, string args, StringBuilder sb)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, args)
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.GetEncoding(857)
                };
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                    p.WaitForExit(30000);
                    if (sb != null) sb.AppendLine(o.Trim());
                    return p.ExitCode;
                }
            }
            catch (Exception ex) { if (sb != null) sb.AppendLine(ex.Message); return -1; }
        }

        public static bool V4(string s, out IPAddress a)
        {
            a = null;
            s = (s ?? "").Trim();
            if (s.Split(new[] { '.' }).Length != 4) return false;
            return IPAddress.TryParse(s, out a) && a.AddressFamily == AddressFamily.InterNetwork;
        }

        // DNS adı: etiketler 1–63 karakter; harf, rakam, - ve _
        public static bool GecerliAd(string ad)
        {
            ad = (ad ?? "").Trim().TrimEnd('.');
            if (ad.Length == 0 || ad.Length > 253) return false;
            foreach (var e in ad.Split('.'))
            {
                if (e.Length == 0 || e.Length > 63) return false;
                foreach (char c in e) if (!(char.IsLetterOrDigit(c) || c == '-' || c == '_')) return false;
            }
            return true;
        }
    }

    // ================= DNS paket yapısı =================
    static class DnsTip
    {
        public const int A = 1, NS = 2, CNAME = 5, SOA = 6, PTR = 12, TXT = 16, AAAA = 28, SRV = 33, OPT = 41, ANY = 255;
        public static string Ad(int t)
        {
            switch (t)
            {
                case A: return "A"; case NS: return "NS"; case CNAME: return "CNAME"; case SOA: return "SOA"; case PTR: return "PTR";
                case TXT: return "TXT"; case AAAA: return "AAAA"; case SRV: return "SRV"; case OPT: return "OPT"; case ANY: return "ANY";
                case 15: return "MX"; case 64: return "SVCB"; case 65: return "HTTPS";
            }
            return "TYPE" + t;
        }
        public static string Rcode(int r)
        {
            switch (r) { case 0: return "NOERROR"; case 1: return "FORMERR"; case 2: return "SERVFAIL"; case 3: return "NXDOMAIN"; case 4: return "NOTIMP"; case 5: return "REFUSED"; }
            return "RCODE " + r;
        }
    }

    class Kayit
    {
        public string Ad; public int Tip; public int Ttl = 60;
        public IPAddress Ip; public string Hedef; public int Oncelik = 0, Agirlik = 0, Port; public string[] Metin; public uint Seri;
        public bool Nmos;

        public string Deger()
        {
            switch (Tip)
            {
                case DnsTip.A: return Ip.ToString();
                case DnsTip.PTR: case DnsTip.CNAME: case DnsTip.NS: return Hedef + ".";
                case DnsTip.SRV: return Oncelik + " " + Agirlik + " " + Port + " " + Hedef + ".";
                case DnsTip.TXT: return string.Join(" ", Metin.Select(m => "\"" + m + "\""));
                case DnsTip.SOA: return Hedef + ". " + Metin[0] + ". " + Seri + " 3600 600 86400 60";
            }
            return "";
        }
        public string Ozet() { return Tip == DnsTip.A ? Ip.ToString() : DnsTip.Ad(Tip) + " " + Deger().TrimEnd('.'); }
        public string Satir(int gen) { return (Ad + ".").PadRight(gen) + "  " + DnsTip.Ad(Tip).PadRight(4) + "  " + Deger(); }
        public bool Ayni(Kayit k)
        {
            return k.Tip == Tip && string.Equals(k.Ad, Ad, StringComparison.OrdinalIgnoreCase) && string.Equals(k.Deger(), Deger(), StringComparison.OrdinalIgnoreCase);
        }
    }

    // Cevap paketi yazıcı; isim sıkıştırma (RFC 1035 4.1.4)
    class DnsYazici
    {
        readonly List<byte> b = new List<byte>(512);
        readonly Dictionary<string, int> sk = new Dictionary<string, int>();
        public int Uzunluk { get { return b.Count; } }
        public void U8(int v) { b.Add((byte)v); }
        public void U16(int v) { b.Add((byte)(v >> 8)); b.Add((byte)v); }
        public void U32(uint v) { b.Add((byte)(v >> 24)); b.Add((byte)(v >> 16)); b.Add((byte)(v >> 8)); b.Add((byte)v); }
        public void Baytlar(byte[] x, int o, int n) { for (int i = 0; i < n; i++) b.Add(x[o + i]); }
        public byte[] Bayt() { return b.ToArray(); }

        // Kopyalanan sorudaki ismi sıkıştırma tablosuna ekle (aynı ofsette durur)
        public void SoruyuKaydet(byte[] p, int o)
        {
            var et = new List<string>(); var yer = new List<int>();
            while (o < p.Length)
            {
                int l = p[o];
                if (l == 0 || (l & 0xC0) != 0 || o + 1 + l > p.Length) break;
                yer.Add(o); et.Add(Encoding.UTF8.GetString(p, o + 1, l)); o += l + 1;
            }
            for (int i = 0; i < et.Count; i++)
            {
                string s = string.Join(".", et.Skip(i)).ToLowerInvariant();
                if (!sk.ContainsKey(s) && yer[i] < 0x3FFF) sk[s] = yer[i];
            }
        }

        public void Ad(string ad, bool sikistir = true)
        {
            ad = (ad ?? "").TrimEnd('.');
            if (ad == "") { U8(0); return; }
            var et = ad.Split('.');
            for (int i = 0; i < et.Length; i++)
            {
                string son = string.Join(".", et, i, et.Length - i).ToLowerInvariant();
                int o;
                if (sikistir && sk.TryGetValue(son, out o)) { U16(0xC000 | o); return; }
                if (b.Count < 0x3FFF && !sk.ContainsKey(son)) sk[son] = b.Count;
                var by = Encoding.UTF8.GetBytes(et[i]);
                if (by.Length == 0 || by.Length > 63) throw new ArgumentException("DNS label: " + et[i]);
                U8(by.Length); b.AddRange(by);
            }
            U8(0);
        }

        public void KayitYaz(Kayit k, string sahip)
        {
            Ad(sahip ?? k.Ad); U16(k.Tip); U16(1); U32((uint)k.Ttl);
            int yer = b.Count; U16(0);
            switch (k.Tip)
            {
                case DnsTip.A: b.AddRange(k.Ip.GetAddressBytes()); break;
                case DnsTip.PTR: case DnsTip.CNAME: case DnsTip.NS: Ad(k.Hedef); break;
                case DnsTip.SRV: U16(k.Oncelik); U16(k.Agirlik); U16(k.Port); Ad(k.Hedef, false); break; // RFC 2782: hedef sıkıştırılmaz
                case DnsTip.TXT:
                    if (k.Metin == null || k.Metin.Length == 0) U8(0);
                    else foreach (var m in k.Metin) { var x = Encoding.UTF8.GetBytes(m); int n = Math.Min(255, x.Length); U8(n); Baytlar(x, 0, n); }
                    break;
                case DnsTip.SOA: Ad(k.Hedef); Ad(k.Metin[0]); U32(k.Seri); U32(3600); U32(600); U32(86400); U32(60); break;
            }
            int uz = b.Count - yer - 2;
            b[yer] = (byte)(uz >> 8); b[yer + 1] = (byte)uz;
        }
    }

    // Paket okuyucu
    static class DnsOku
    {
        public static int U16(byte[] p, int o) { if (o + 2 > p.Length) throw new FormatException(); return (p[o] << 8) | p[o + 1]; }
        public static uint U32(byte[] p, int o) { if (o + 4 > p.Length) throw new FormatException(); return ((uint)p[o] << 24) | ((uint)p[o + 1] << 16) | ((uint)p[o + 2] << 8) | p[o + 3]; }

        // Sıkıştırılmış isim okur; işaretçiler sadece geriye gidebilir (döngü olamaz)
        public static string Ad(byte[] p, ref int o)
        {
            var sb = new StringBuilder();
            int pos = o; bool atladi = false; int adim = 0;
            while (true)
            {
                if (pos >= p.Length) throw new FormatException();
                int l = p[pos];
                if (l == 0) { pos++; break; }
                if ((l & 0xC0) == 0xC0)
                {
                    if (pos + 1 >= p.Length) throw new FormatException();
                    int h = ((l & 0x3F) << 8) | p[pos + 1];
                    if (h >= pos || ++adim > 64) throw new FormatException("pointer");
                    if (!atladi) o = pos + 2;
                    atladi = true; pos = h; continue;
                }
                if ((l & 0xC0) != 0 || pos + 1 + l > p.Length) throw new FormatException();
                if (sb.Length > 0) sb.Append('.');
                sb.Append(Encoding.UTF8.GetString(p, pos + 1, l));
                if (sb.Length > 300) throw new FormatException();
                pos += l + 1;
            }
            if (!atladi) o = pos;
            return sb.ToString();
        }

        public class RR { public string Ad; public int Tip, Sinif, VeriOfset, VeriUzunluk; public uint Ttl; }
        public class Mesaj
        {
            public int Id, Bayrak, SoruSayisi, SoruTip, SoruSon; public string SoruAd = "";
            public List<RR> Cevap = new List<RR>(), Yetki = new List<RR>(), Ek = new List<RR>();
            public int Rcode { get { return Bayrak & 0xF; } }
        }

        public static Mesaj Coz(byte[] p)
        {
            var m = new Mesaj { Id = U16(p, 0), Bayrak = U16(p, 2), SoruSayisi = U16(p, 4) };
            int o = 12;
            for (int i = 0; i < m.SoruSayisi; i++) { string a = Ad(p, ref o); if (i == 0) { m.SoruAd = a; m.SoruTip = U16(p, o); } o += 4; }
            m.SoruSon = o;
            int[] say = { U16(p, 6), U16(p, 8), U16(p, 10) };
            var liste = new[] { m.Cevap, m.Yetki, m.Ek };
            for (int s = 0; s < 3; s++)
                for (int i = 0; i < say[s]; i++)
                {
                    var r = new RR(); r.Ad = Ad(p, ref o);
                    if (o + 10 > p.Length) throw new FormatException();
                    r.Tip = U16(p, o); r.Sinif = U16(p, o + 2); r.Ttl = U32(p, o + 4); r.VeriUzunluk = U16(p, o + 8); r.VeriOfset = o + 10;
                    o = r.VeriOfset + r.VeriUzunluk;
                    if (o > p.Length) throw new FormatException();
                    liste[s].Add(r);
                }
            return m;
        }

        public static string Deger(byte[] p, RR r)
        {
            int o = r.VeriOfset;
            switch (r.Tip)
            {
                case DnsTip.A: if (r.VeriUzunluk == 4) return new IPAddress(new[] { p[o], p[o + 1], p[o + 2], p[o + 3] }).ToString(); break;
                case DnsTip.AAAA: if (r.VeriUzunluk == 16) { var b = new byte[16]; Array.Copy(p, o, b, 0, 16); return new IPAddress(b).ToString(); } break;
                case DnsTip.PTR: case DnsTip.CNAME: case DnsTip.NS: { int x = o; return Ad(p, ref x); }
                case DnsTip.SRV: { int x = o + 6; return U16(p, o) + " " + U16(p, o + 2) + " " + U16(p, o + 4) + " " + Ad(p, ref x); }
                case DnsTip.TXT:
                    {
                        var l = new List<string>(); int x = o;
                        while (x < o + r.VeriUzunluk) { int n = p[x]; l.Add(Encoding.UTF8.GetString(p, x + 1, n)); x += n + 1; }
                        return string.Join(" ", l.Select(s => "\"" + s + "\""));
                    }
            }
            return DnsTip.Ad(r.Tip);
        }

        public static string Ozet(byte[] p)
        {
            try
            {
                var m = Coz(p);
                if (m.Rcode != 0) return DnsTip.Rcode(m.Rcode);
                if (m.Cevap.Count == 0) return "NODATA";
                string s = string.Join(", ", m.Cevap.Select(r => (r.Tip == DnsTip.A || r.Tip == DnsTip.AAAA ? "" : DnsTip.Ad(r.Tip) + " ") + Deger(p, r)));
                return s.Length > 160 ? s.Substring(0, 157) + "…" : s;
            }
            catch { return "?"; }
        }
    }

    // ================= Kayıtlar (bölge) =================
    class YerelIsim { public string Ad = "", Ip = "", Not = ""; }

    class Registry
    {
        public string Ad = "nmos-registry", Host = "nmos-registry", Ip = "", Proto = "http", Surum = "v1.3";
        public int KayitPort = 80, SorguPort = 80, Pri = 10; public bool Auth;
        public string[] Txt() { return new[] { "api_proto=" + Proto, "api_ver=" + Surum, "api_auth=" + (Auth ? "true" : "false"), "pri=" + Pri }; }
    }

    class Bolge
    {
        public readonly string Alan;
        public readonly uint Seri;
        public readonly Kayit Soa;
        public readonly List<Kayit> Hepsi = new List<Kayit>();
        readonly Dictionary<string, List<Kayit>> kayitlar = new Dictionary<string, List<Kayit>>();
        readonly HashSet<string> adlar = new HashSet<string>();
        static readonly List<Kayit> Bos = new List<Kayit>();

        public Bolge(string alan)
        {
            Alan = Temiz(alan);
            if (Alan == "") Alan = "yayin";
            Seri = (uint)((DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds);
            Soa = new Kayit { Ad = Alan, Tip = DnsTip.SOA, Hedef = "ns." + Alan, Metin = new[] { "hostmaster." + Alan }, Seri = Seri };
            adlar.Add(Alan);
        }

        public static string Temiz(string s) { return (s ?? "").Trim().Trim('.').ToLowerInvariant(); }
        public bool Icinde(string n) { return n == Alan || n.EndsWith("." + Alan); }
        public bool Var(string n) { return adlar.Contains(n); }
        public List<Kayit> Bul(string n) { List<Kayit> l; return kayitlar.TryGetValue(n, out l) ? l : Bos; }

        // Noktasız isimlere alan adı eklenir: kamera1 → kamera1.yayin
        public string Tam(string ad) { ad = Temiz(ad); return ad.IndexOf('.') >= 0 ? ad : ad + "." + Alan; }
        public static string Ters(IPAddress ip) { var b = ip.GetAddressBytes(); return b[3] + "." + b[2] + "." + b[1] + "." + b[0] + ".in-addr.arpa"; }

        public void Ekle(Kayit k)
        {
            string n = k.Ad.ToLowerInvariant();
            List<Kayit> l;
            if (!kayitlar.TryGetValue(n, out l)) { l = new List<Kayit>(); kayitlar[n] = l; }
            if (l.Any(x => x.Ayni(k))) return;
            l.Add(k); Hepsi.Add(k);
            adlar.Add(n);
            if (Icinde(n)) // ara isimler de var sayılır (ör. _tcp.yayin → NODATA, NXDOMAIN değil)
                while (n != Alan) { int i = n.IndexOf('.'); if (i < 0) break; n = n.Substring(i + 1); adlar.Add(n); }
        }

        public static Bolge Olustur(string alan, IEnumerable<YerelIsim> isimler, IEnumerable<Registry> regler, bool eski)
        {
            var z = new Bolge(alan);
            z.Ekle(new Kayit { Ad = "localhost", Tip = DnsTip.A, Ip = IPAddress.Loopback });
            foreach (var i in isimler)
            {
                IPAddress ip;
                if (!Ag.GecerliAd(i.Ad) || !Ag.V4(i.Ip, out ip)) continue;
                string ad = z.Tam(i.Ad);
                z.Ekle(new Kayit { Ad = ad, Tip = DnsTip.A, Ip = ip });
                z.Ekle(new Kayit { Ad = Ters(ip), Tip = DnsTip.PTR, Hedef = ad });
            }
            bool herhangi = false;
            foreach (var r in regler)
            {
                if (!Ag.GecerliAd(r.Host) || string.IsNullOrEmpty(r.Ad)) continue;
                herhangi = true;
                string host = z.Tam(r.Host);
                IPAddress ip;
                if (Ag.V4(r.Ip, out ip))
                {
                    z.Ekle(new Kayit { Ad = host, Tip = DnsTip.A, Ip = ip, Nmos = true });
                    z.Ekle(new Kayit { Ad = Ters(ip), Tip = DnsTip.PTR, Hedef = host });
                }
                var servisler = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("_nmos-register._tcp", r.KayitPort), new KeyValuePair<string, int>("_nmos-query._tcp", r.SorguPort) };
                if (eski) servisler.Add(new KeyValuePair<string, int>("_nmos-registration._tcp", r.KayitPort));
                foreach (var s in servisler)
                {
                    string svc = s.Key + "." + z.Alan, inst = r.Ad + "." + svc;
                    z.Ekle(new Kayit { Ad = "_services._dns-sd._udp." + z.Alan, Tip = DnsTip.PTR, Hedef = svc, Nmos = true });
                    z.Ekle(new Kayit { Ad = svc, Tip = DnsTip.PTR, Hedef = inst, Nmos = true });
                    z.Ekle(new Kayit { Ad = inst, Tip = DnsTip.SRV, Port = s.Value, Hedef = host, Nmos = true });
                    z.Ekle(new Kayit { Ad = inst, Tip = DnsTip.TXT, Metin = r.Txt(), Nmos = true });
                }
            }
            if (herhangi) // DNS-SD tarama alanı (RFC 6763 bölüm 11)
                foreach (var b in new[] { "b", "lb" })
                    z.Ekle(new Kayit { Ad = b + "._dns-sd._udp." + z.Alan, Tip = DnsTip.PTR, Hedef = z.Alan, Nmos = true });
            return z;
        }
    }

    // ================= DNS sunucusu =================
    class Cozum { public byte[] Cevap; public bool Ilet; public string Ad = ""; public int Tip; public string Ozet = ""; public int Durum; } // Durum: 0 yerel, 1 iletildi, 2 bulunamadı, 3 hata

    class SorguKaydi { public DateTime Zaman; public string Istemci = "", Ad = "", Tip = "", Cevap = ""; public double SureMs; public int Durum; public bool Tcp; }

    class DnsSunucu
    {
        public IPAddress Adres = IPAddress.Any;
        public int Port = 53;
        public volatile Bolge Bolge = new Bolge("yayin");
        public volatile bool Ilet = true;
        public volatile string Ust = "1.1.1.1";
        public int ZamanAsimi = 2000;
        public bool TcpAcik;
        public long Sayac;
        public event Action<string> Log;
        public event Action<SorguKaydi> Sorgu;

        UdpClient udp; TcpListener tcp; volatile bool calisiyor;
        static readonly Random Rnd = new Random();
        static readonly List<Kayit> Bos = new List<Kayit>();

        void Yaz(string s) { var h = Log; if (h != null) h(s); }

        public void Baslat()
        {
            udp = new UdpClient(AddressFamily.InterNetwork);
            try { udp.Client.IOControl(-1744830452, new byte[] { 0 }, null); } catch { } // ICMP hatası okumayı bozmasın
            try { udp.Client.ExclusiveAddressUse = true; } catch { }
            try { udp.Client.Bind(new IPEndPoint(Adres, Port)); } catch { udp.Close(); throw; }
            calisiyor = true;
            try
            {
                tcp = new TcpListener(Adres, Port);
                try { tcp.ExclusiveAddressUse = true; } catch { }
                tcp.Start(); TcpAcik = true;
            }
            catch (Exception ex) { tcp = null; TcpAcik = false; Yaz(Dil.T("TCP 53 açılamadı, sadece UDP: ", "TCP 53 could not be opened, UDP only: ", "TCP 53 nicht verfügbar, nur UDP: ") + ex.Message); }
            // İlk cevap gecikmesin: cevap kodunu önceden derlet (JIT)
            try
            {
                var b = Bolge;
                foreach (var t in new[] { DnsTip.A, DnsTip.PTR, DnsTip.SRV, DnsTip.TXT })
                {
                    var c = Isle(SorguPaketi("_nmos-register._tcp." + b.Alan, t, 1, true), b, false, false);
                    DnsOku.Ozet(c.Cevap);
                }
                Isle(SorguPaketi("isinma.example", DnsTip.A, 1, false), b, false, false);
                HataCevabi(SorguPaketi("x", 1, 1, false), 2);
            }
            catch { }
            new Thread(UdpDongu) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start();
            if (tcp != null) new Thread(TcpDongu) { IsBackground = true }.Start();
            Yaz(Dil.T("Sunucu başladı: ", "Server started: ", "Server gestartet: ") + (Adres.Equals(IPAddress.Any) ? Dil.T("tüm kartlar", "all cards", "alle Karten") : Adres.ToString()) + ":" + Port +
                (TcpAcik ? " (UDP + TCP)" : " (UDP)"));
        }

        public void Durdur()
        {
            calisiyor = false;
            try { if (udp != null) udp.Close(); } catch { }
            try { if (tcp != null) tcp.Stop(); } catch { }
        }

        void UdpDongu()
        {
            while (calisiyor)
            {
                var uc = new IPEndPoint(IPAddress.Any, 0);
                byte[] p;
                try { p = udp.Receive(ref uc); } catch { if (!calisiyor) break; continue; }
                var sw = Stopwatch.StartNew();
                Cozum c;
                try { c = Isle(p, Bolge, Ilet, false); }
                catch { c = new Cozum { Cevap = HataCevabi(p, 2), Ozet = "SERVFAIL", Durum = 3 }; }
                if (c == null || (c.Cevap == null && !c.Ilet)) continue;
                var istemci = uc;
                if (c.Ilet) { ThreadPool.QueueUserWorkItem(_ => IletVeGonder(p, c, sw, false, r => udp.Send(r, r.Length, istemci), istemci)); continue; }
                try { udp.Send(c.Cevap, c.Cevap.Length, uc); } catch { }
                Kaydet(uc, c, sw, false);
            }
        }

        void TcpDongu()
        {
            while (calisiyor)
            {
                TcpClient k;
                try { k = tcp.AcceptTcpClient(); } catch { if (!calisiyor) break; continue; }
                ThreadPool.QueueUserWorkItem(_ => TcpIstemci(k));
            }
        }

        void TcpIstemci(TcpClient k)
        {
            try
            {
                using (k)
                {
                    k.ReceiveTimeout = 5000; k.SendTimeout = 5000;
                    var s = k.GetStream();
                    var uc = (IPEndPoint)k.Client.RemoteEndPoint;
                    for (int i = 0; i < 50 && calisiyor; i++)
                    {
                        var p = TcpOku(s);
                        if (p == null) break;
                        var sw = Stopwatch.StartNew();
                        var c = Isle(p, Bolge, Ilet, true);
                        if (c == null) break;
                        if (c.Ilet) IletVeGonder(p, c, sw, true, r => TcpYaz(s, r), uc);
                        else { TcpYaz(s, c.Cevap); Kaydet(uc, c, sw, true); }
                    }
                }
            }
            catch { }
        }

        void IletVeGonder(byte[] q, Cozum c, Stopwatch sw, bool tcp_, Action<byte[]> gonder, IPEndPoint istemci)
        {
            string hata; string ust = Ust;
            var r = UstSor(ust, q, ZamanAsimi, tcp_, out hata);
            if (r == null) { r = HataCevabi(q, 2); c.Durum = 3; c.Ozet = "SERVFAIL · " + ust + ": " + hata; }
            else
            {
                c.Ozet = "→ " + ust + ": " + DnsOku.Ozet(r);
                if ((r[3] & 0xF) == 3) c.Durum = 2;
            }
            try { gonder(r); } catch { }
            Kaydet(istemci, c, sw, tcp_);
        }

        void Kaydet(IPEndPoint uc, Cozum c, Stopwatch sw, bool tcp_)
        {
            Interlocked.Increment(ref Sayac);
            var h = Sorgu;
            if (h != null) h(new SorguKaydi { Zaman = DateTime.Now, Istemci = uc.Address.ToString(), Ad = c.Ad, Tip = DnsTip.Ad(c.Tip), Cevap = c.Ozet, SureMs = sw.Elapsed.TotalMilliseconds, Durum = c.Durum, Tcp = tcp_ });
        }

        // ---- Sorgu işleme (soket yok; test edilebilir) ----
        public static Cozum Isle(byte[] q, Bolge z, bool iletAcik, bool tcp_)
        {
            if (q == null || q.Length < 12 || (q[2] & 0x80) != 0) return null;  // cevap paketi ya da çöp
            var c = new Cozum();
            int bayrak = DnsOku.U16(q, 2), opcode = (bayrak >> 11) & 0xF, qd = DnsOku.U16(q, 4);
            if (qd != 1) { c.Ozet = "FORMERR"; c.Durum = 3; c.Cevap = Yaz(q, 12, false, 1, false, iletAcik, Bos, Bos, Bos, false, 512, null); return c; }
            int o = 12, sinif;
            try { c.Ad = DnsOku.Ad(q, ref o); c.Tip = DnsOku.U16(q, o); sinif = DnsOku.U16(q, o + 2); o += 4; }
            catch { return null; }
            int soruSon = o;

            // EDNS(0): istemcinin kabul ettiği UDP boyutu
            bool edns = false; int limit = tcp_ ? 65535 : 512;
            try
            {
                int an = DnsOku.U16(q, 6), ns = DnsOku.U16(q, 8), ar = DnsOku.U16(q, 10), p = soruSon;
                for (int i = 0; i < an + ns + ar && i < 20; i++)
                {
                    DnsOku.Ad(q, ref p);
                    int t = DnsOku.U16(q, p), cl = DnsOku.U16(q, p + 2), rl = DnsOku.U16(q, p + 8);
                    if (i >= an + ns && t == DnsTip.OPT) { edns = true; if (!tcp_) limit = Math.Max(512, Math.Min(cl, 1232)); }
                    p += 10 + rl;
                }
            }
            catch { }

            bool ra = iletAcik;
            if (opcode != 0) { c.Ozet = "NOTIMP"; c.Durum = 3; c.Cevap = Yaz(q, soruSon, true, 4, false, ra, Bos, Bos, Bos, edns, limit, null); return c; }
            if (sinif != 1 && sinif != 255) { c.Ozet = "REFUSED"; c.Durum = 3; c.Cevap = Yaz(q, soruSon, true, 5, false, ra, Bos, Bos, Bos, edns, limit, null); return c; }

            string n = c.Ad.ToLowerInvariant().TrimEnd('.');
            string anahtar = n;
            if (!z.Var(n) && n.Length > 0 && n.IndexOf('.') < 0 && z.Var(n + "." + z.Alan)) anahtar = n + "." + z.Alan; // arama alanı eklenmemiş tek isim

            if (z.Var(anahtar))
            {
                var cevap = new List<Kayit>();
                if ((c.Tip == DnsTip.SOA || c.Tip == DnsTip.ANY) && anahtar == z.Alan) cevap.Add(z.Soa);
                foreach (var k in z.Bul(anahtar)) if (k.Tip == c.Tip || c.Tip == DnsTip.ANY) cevap.Add(k);
                // Ek bölüm: PTR → SRV + TXT + A, SRV → A (DNS-SD istemcisi tek sorguda hepsini alır)
                var ek = new List<Kayit>();
                Action<Kayit> ekle = k => { if (!cevap.Contains(k) && !ek.Contains(k)) ek.Add(k); };
                foreach (var k in cevap.ToList())
                {
                    if (k.Tip == DnsTip.PTR && k.Hedef != null)
                        foreach (var x in z.Bul(k.Hedef.ToLowerInvariant())) if (x.Tip == DnsTip.SRV || x.Tip == DnsTip.TXT) ekle(x);
                    if (k.Tip == DnsTip.SRV) foreach (var x in z.Bul(k.Hedef.ToLowerInvariant())) if (x.Tip == DnsTip.A) ekle(x);
                }
                foreach (var k in ek.ToList()) if (k.Tip == DnsTip.SRV) foreach (var x in z.Bul(k.Hedef.ToLowerInvariant())) if (x.Tip == DnsTip.A) ekle(x);
                var yetki = cevap.Count == 0 && z.Icinde(anahtar) ? new List<Kayit> { z.Soa } : Bos;
                c.Durum = 0;
                c.Ozet = cevap.Count == 0 ? "NODATA" : string.Join(", ", cevap.Select(k => k.Ozet()));
                if (c.Ozet.Length > 160) c.Ozet = c.Ozet.Substring(0, 157) + "…";
                c.Cevap = Yaz(q, soruSon, true, 0, true, ra, cevap, yetki, ek, edns, limit, c.Ad);
                return c;
            }
            bool bizim = z.Icinde(n);
            if (bizim || !iletAcik || Iletilmez(n))
            {
                c.Durum = 2; c.Ozet = "NXDOMAIN";
                c.Cevap = Yaz(q, soruSon, true, 3, bizim, ra, Bos, bizim ? new List<Kayit> { z.Soa } : Bos, Bos, edns, limit, null);
                return c;
            }
            c.Ilet = true; c.Durum = 1;
            return c;
        }

        // İnternete gönderilmemesi gereken isimler (RFC 6303 / 6762): tek isim, .local, özel ağların ters sorguları
        public static bool Iletilmez(string n)
        {
            if (n.Length > 0 && n.IndexOf('.') < 0) return true;
            if (n == "local" || n.EndsWith(".local")) return true;
            if (n.EndsWith(".in-addr.arpa"))
            {
                var p = n.Split('.');
                if (p.Length >= 3)
                {
                    string o1 = p[p.Length - 3];
                    if (o1 == "10" || o1 == "127") return true;
                    if (p.Length >= 4)
                    {
                        string o2 = p[p.Length - 4]; int k;
                        if ((o1 == "192" && o2 == "168") || (o1 == "169" && o2 == "254")) return true;
                        if (o1 == "172" && int.TryParse(o2, out k) && k >= 16 && k <= 31) return true;
                    }
                }
            }
            return false;
        }

        internal static byte[] Yaz(byte[] q, int soruSon, bool soruVar, int rcode, bool aa, bool ra, List<Kayit> cevap, List<Kayit> yetki, List<Kayit> ek, bool edns, int limit, string sahip)
        {
            for (int deneme = 0; ; deneme++)
            {
                bool tc = deneme >= 2;
                var cv = tc ? Bos : cevap; var yt = tc ? Bos : yetki; var e = deneme >= 1 ? Bos : ek;
                var w = new DnsYazici();
                int bay = 0x8000 | (DnsOku.U16(q, 2) & 0x7900) | (aa ? 0x400 : 0) | (tc ? 0x200 : 0) | (ra ? 0x80 : 0) | rcode;
                w.U16(DnsOku.U16(q, 0)); w.U16(bay); w.U16(soruVar ? 1 : 0); w.U16(cv.Count); w.U16(yt.Count); w.U16(e.Count + (edns ? 1 : 0));
                if (soruVar) { w.Baytlar(q, 12, soruSon - 12); w.SoruyuKaydet(q, 12); }
                foreach (var k in cv) w.KayitYaz(k, sahip);
                foreach (var k in yt) w.KayitYaz(k, null);
                foreach (var k in e) w.KayitYaz(k, null);
                if (edns) { w.U8(0); w.U16(DnsTip.OPT); w.U16(1232); w.U32(0); w.U16(0); }
                var r = w.Bayt();
                if (r.Length <= limit || tc) return r;
            }
        }

        public static byte[] HataCevabi(byte[] q, int rcode)
        {
            int o = 12; bool soru = false;
            try { if (DnsOku.U16(q, 4) == 1) { DnsOku.Ad(q, ref o); o += 4; soru = o <= q.Length; } } catch { }
            return Yaz(q, soru ? o : 12, soru, rcode, false, true, Bos, Bos, Bos, false, 512, null);
        }

        public static byte[] SorguPaketi(string ad, int tip, int id, bool edns)
        {
            var w = new DnsYazici();
            w.U16(id); w.U16(0x0100); w.U16(1); w.U16(0); w.U16(0); w.U16(edns ? 1 : 0);
            w.Ad(ad, false); w.U16(tip); w.U16(1);
            if (edns) { w.U8(0); w.U16(DnsTip.OPT); w.U16(1232); w.U32(0); w.U16(0); }
            return w.Bayt();
        }

        // ---- Üst sunucu ----
        static readonly object ucKilit = new object();
        static string sonUstMetin; static IPEndPoint sonUst;

        public static IPEndPoint UstAdresi(string ust, out string hata)
        {
            hata = null;
            ust = (ust ?? "").Trim();
            lock (ucKilit) if (ust == sonUstMetin && sonUst != null) return sonUst;
            string host = ust; int port = 53;
            int ik = host.LastIndexOf(':');
            if (ik > 0 && host.IndexOf(':') == ik) { int pp; if (int.TryParse(host.Substring(ik + 1), out pp) && pp > 0 && pp < 65536) { port = pp; host = host.Substring(0, ik); } }
            IPAddress ip;
            if (!Ag.V4(host, out ip))
            {
                try
                {
                    var t = Dns.GetHostAddressesAsync(host);
                    if (t.Wait(3000)) ip = t.Result.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
                }
                catch { }
                if (ip == null) { hata = Dil.T("adres çözülemedi", "name not resolved", "Name nicht aufgelöst"); return null; }
            }
            var ep = new IPEndPoint(ip, port);
            lock (ucKilit) { sonUstMetin = ust; sonUst = ep; }
            return ep;
        }

        public static byte[] UstSor(string ust, byte[] q, int ms, bool tcp_, out string hata)
        {
            var ep = UstAdresi(ust, out hata);
            if (ep == null) return null;
            var k = (byte[])q.Clone();
            int id; lock (Rnd) id = Rnd.Next(65536);
            k[0] = (byte)(id >> 8); k[1] = (byte)id;
            try
            {
                byte[] r;
                if (!tcp_)
                    using (var u = new UdpClient(AddressFamily.InterNetwork))
                    {
                        try { u.Client.IOControl(-1744830452, new byte[] { 0 }, null); } catch { }
                        u.Client.ReceiveTimeout = ms;
                        u.Send(k, k.Length, ep);
                        var bitis = DateTime.UtcNow.AddMilliseconds(ms);
                        while (true)
                        {
                            var uc = new IPEndPoint(IPAddress.Any, 0);
                            r = u.Receive(ref uc);
                            if (r.Length >= 12 && r[0] == k[0] && r[1] == k[1] && uc.Address.Equals(ep.Address)) break;
                            if (DateTime.UtcNow > bitis) throw new SocketException(10060);
                        }
                    }
                else
                    using (var t = new TcpClient(AddressFamily.InterNetwork))
                    {
                        var ar = t.BeginConnect(ep.Address, ep.Port, null, null);
                        if (!ar.AsyncWaitHandle.WaitOne(ms)) throw new SocketException(10060);
                        t.EndConnect(ar);
                        t.ReceiveTimeout = ms; t.SendTimeout = ms;
                        var s = t.GetStream();
                        TcpYaz(s, k);
                        r = TcpOku(s);
                        if (r == null || r.Length < 12) throw new SocketException(10054);
                    }
                r[0] = q[0]; r[1] = q[1];
                return r;
            }
            catch (SocketException) { hata = Dil.T("cevap yok", "no reply", "keine Antwort"); }
            catch (IOException) { hata = Dil.T("cevap yok", "no reply", "keine Antwort"); }
            catch (Exception ex) { hata = ex.Message; }
            return null;
        }

        public static byte[] TcpOku(Stream s)
        {
            var b = new byte[2];
            if (!TamOku(s, b, 2)) return null;
            int n = (b[0] << 8) | b[1];
            var p = new byte[n];
            return TamOku(s, p, n) ? p : null;
        }
        static bool TamOku(Stream s, byte[] b, int n)
        {
            int o = 0;
            while (o < n) { int x = s.Read(b, o, n - o); if (x <= 0) return false; o += x; }
            return true;
        }
        public static void TcpYaz(Stream s, byte[] r)
        {
            var b = new byte[r.Length + 2];
            b[0] = (byte)(r.Length >> 8); b[1] = (byte)r.Length;
            Array.Copy(r, 0, b, 2, r.Length);
            s.Write(b, 0, b.Length);
        }

        // Basit UDP istemcisi (Dene ve test için)
        public static byte[] Sor(IPEndPoint ep, byte[] q, int ms)
        {
            try
            {
                using (var u = new UdpClient(AddressFamily.InterNetwork))
                {
                    try { u.Client.IOControl(-1744830452, new byte[] { 0 }, null); } catch { }
                    u.Client.ReceiveTimeout = ms;
                    u.Send(q, q.Length, ep);
                    var uc = new IPEndPoint(IPAddress.Any, 0);
                    return u.Receive(ref uc);
                }
            }
            catch { return null; }
        }
    }

    // ================= CSV / hosts =================
    static class Csv
    {
        // "isim;ip;not" (Excel), virgül/sekme, ya da hosts dosyası ("10.0.0.21  kamera1")
        public static List<YerelIsim> Oku(string metin)
        {
            var l = new List<YerelIsim>();
            foreach (var ham in (metin ?? "").Replace("\r", "").Split('\n'))
            {
                string s = ham.Trim().TrimStart('﻿');
                if (s == "" || s.StartsWith("#")) continue;
                char ayr = s.IndexOf(';') >= 0 ? ';' : s.IndexOf('\t') >= 0 ? '\t' : s.IndexOf(',') >= 0 ? ',' : ' ';
                var p = ayr == ' ' ? s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries) : s.Split(ayr);
                for (int i = 0; i < p.Length; i++) p[i] = p[i].Trim().Trim('"').Trim();
                if (p.Length < 2) continue;
                IPAddress ip;
                if (Ag.V4(p[1], out ip) && Ag.GecerliAd(p[0])) l.Add(new YerelIsim { Ad = p[0], Ip = p[1], Not = p.Length > 2 ? string.Join(" ", p.Skip(2)) : "" });
                else if (Ag.V4(p[0], out ip))  // hosts biçimi: ip isim [isim2 ...]
                    foreach (var ad in p.Skip(1)) { if (ad.StartsWith("#")) break; if (Ag.GecerliAd(ad)) l.Add(new YerelIsim { Ad = ad, Ip = p[0] }); }
            }
            return l;
        }

        public static string Yaz(IEnumerable<YerelIsim> l)
        {
            var sb = new StringBuilder();
            sb.Append(Dil.T("isim;ip;not", "name;ip;note", "Name;IP;Notiz")).Append("\r\n");
            foreach (var i in l) sb.Append(i.Ad).Append(';').Append(i.Ip).Append(';').Append((i.Not ?? "").Replace(";", ",")).Append("\r\n");
            return sb.ToString();
        }
    }

    // ================= DHCP Sunucusu bağlantısı =================
    // Technoscope DHCP Sunucusu (v1.3+) kiraları bu dosyaya yazar: ip|mac|ad|bitis
    static class DhcpBag
    {
        public static string Dosya = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Technoscope", "DhcpKiralar.txt");

        // Cihaz adını DNS etiketine çevir: "CAM Studio_B" → cam-studio-b, Türkçe harfler sadeleşir
        public static string AdTemizle(string ad, string alan)
        {
            ad = (ad ?? "").Trim().TrimEnd('.').ToLowerInvariant();
            if (alan != "" && ad.EndsWith("." + alan)) ad = ad.Substring(0, ad.Length - alan.Length - 1);
            int n = ad.IndexOf('.'); if (n >= 0) ad = ad.Substring(0, n);
            var sb = new StringBuilder();
            foreach (char c in ad)
            {
                int i = "çğıöşüâîû".IndexOf(c);
                char x = i >= 0 ? "cgiosuaiu"[i] : c;
                if ((x >= 'a' && x <= 'z') || (x >= '0' && x <= '9')) sb.Append(x);
                else if ((x == '-' || x == ' ' || x == '_') && sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            string r = sb.ToString().Trim('-');
            return r.Length > 63 ? r.Substring(0, 63).TrimEnd('-') : r;
        }

        public static List<YerelIsim> Oku(string metin, string alan, DateTime simdiUtc)
        {
            var l = new List<YerelIsim>(); var adlar = new HashSet<string>();
            foreach (var ham in (metin ?? "").Replace("\r", "").Split('\n'))
            {
                if (ham.StartsWith("#")) continue;
                var p = ham.Split('|');
                IPAddress ip;
                if (p.Length < 4 || !Ag.V4(p[0], out ip)) continue;
                string ad = AdTemizle(p[2], alan);
                if (ad == "" || !adlar.Add(ad)) continue;  // aynı ad iki cihazdaysa ilki
                if (p[3].Trim() != "suresiz")
                {
                    DateTime b;
                    if (!DateTime.TryParse(p[3].Trim(), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out b) || b < simdiUtc) continue;
                }
                l.Add(new YerelIsim { Ad = ad, Ip = p[0].Trim(), Not = "DHCP · " + p[1].Trim() });
            }
            return l;
        }

        // Elle girilen isimler önceliklidir; DHCP'den gelen aynı isim kullanılmaz
        public static List<YerelIsim> Birlestir(List<YerelIsim> elle, List<YerelIsim> dhcp, string alan)
        {
            Func<string, string> tam = a => { a = Bolge.Temiz(a); return a.IndexOf('.') >= 0 ? a : a + "." + Bolge.Temiz(alan); };
            var var_ = new HashSet<string>(elle.Select(i => tam(i.Ad)));
            return elle.Concat(dhcp.Where(d => !var_.Contains(tam(d.Ad)))).ToList();
        }
    }

    // ================= Kılavuz (exe içine gömülü Markdown → HTML) =================
    static class Kilavuz
    {
        public static string Md(string kod)
        {
            try
            {
                var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("kilavuz-" + kod + ".md");
                if (s == null) return null;
                using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
            }
            catch { return null; }
        }

        static string Esc(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;"); }

        static string Satir(string s)
        {
            s = Esc(s);
            s = Regex.Replace(s, @"`([^`]+)`", "<code>$1</code>");
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "<b>$1</b>");
            s = Regex.Replace(s, @"\[([^\]]+)\]\(([^)\s]+)\)", "<a href=\"$2\">$1</a>");
            return s;
        }

        // Kılavuzda kullanılan kadar Markdown: başlık {#id}, paragraf, liste, tablo, kod, alıntı. Resimler programda gösterilmez.
        public static string Html(string md)
        {
            var sb = new StringBuilder();
            var para = new List<string>(); string liste = null; List<string[]> tablo = null; bool kod = false;
            Action kapat = () =>
            {
                if (para.Count > 0) { sb.Append("<p>").Append(string.Join(" ", para)).Append("</p>\n"); para.Clear(); }
                if (liste != null) { sb.Append("</").Append(liste).Append(">\n"); liste = null; }
                if (tablo != null)
                {
                    sb.Append("<table>");
                    for (int i = 0; i < tablo.Count; i++)
                    {
                        sb.Append("<tr>");
                        foreach (var c in tablo[i]) sb.Append(i == 0 ? "<th>" : "<td>").Append(Satir(c)).Append(i == 0 ? "</th>" : "</td>");
                        sb.Append("</tr>");
                    }
                    sb.Append("</table>\n"); tablo = null;
                }
            };
            foreach (var ham in (md ?? "").Replace("\r", "").Split('\n'))
            {
                if (kod) { if (ham.StartsWith("```")) { sb.Append("</pre>\n"); kod = false; } else sb.Append(Esc(ham)).Append("\n"); continue; }
                if (ham.StartsWith("```")) { kapat(); sb.Append("<pre>"); kod = true; continue; }
                string t = ham.Trim();
                if (t == "") { kapat(); continue; }
                var m = Regex.Match(t, @"^(#{1,3})\s+(.*?)(?:\s+\{#([\w-]+)\})?$");
                if (m.Success)
                {
                    kapat(); int n = m.Groups[1].Length;
                    sb.Append("<h").Append(n).Append(m.Groups[3].Success ? " id=\"" + m.Groups[3].Value + "\"" : "").Append(">").Append(Satir(m.Groups[2].Value)).Append("</h").Append(n).Append(">\n");
                    continue;
                }
                if (t.StartsWith("|"))
                {
                    if (tablo == null) { kapat(); tablo = new List<string[]>(); }
                    var h = t.Trim('|').Split('|').Select(x => x.Trim()).ToArray();
                    if (!h.All(x => Regex.IsMatch(x, @"^:?-+:?$"))) tablo.Add(h);
                    continue;
                }
                if (Regex.IsMatch(t, @"^!\[[^\]]*\]\([^)]+\)$")) { kapat(); continue; }
                m = Regex.Match(t, @"^([-*]|\d+\.)\s+(.*)$");
                if (m.Success)
                {
                    string tur = char.IsDigit(m.Groups[1].Value[0]) ? "ol" : "ul";
                    if (liste != tur) { kapat(); sb.Append("<").Append(tur).Append(">\n"); liste = tur; }
                    sb.Append("<li>").Append(Satir(m.Groups[2].Value)).Append("</li>\n");
                    continue;
                }
                if (t.StartsWith(">")) { kapat(); sb.Append("<blockquote>").Append(Satir(t.TrimStart('>').Trim())).Append("</blockquote>\n"); continue; }
                if (liste != null || tablo != null) kapat();
                para.Add(Satir(t));
            }
            kapat();
            if (kod) sb.Append("</pre>\n");
            return sb.ToString();
        }

        public static string Sayfa(string md, bool koyu)
        {
            string z = koyu ? "#1c1e22" : "#f4f7fb", y = koyu ? "#26292e" : "#ffffff", m = koyu ? "#e4e8ee" : "#283241", k = koyu ? "#4e545e" : "#c8cdd4", a = koyu ? "#9fd0ff" : "#1565c0", kz = koyu ? "#16181c" : "#eef2f7";
            return "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta http-equiv=\"X-UA-Compatible\" content=\"IE=edge\"><style>" +
                "body{margin:0;background:" + z + ";color:" + m + ";font:15px/1.55 'Segoe UI',sans-serif}" +
                ".s{max-width:760px;margin:0 auto;padding:18px 26px 40px;background:" + y + ";min-height:100%}" +
                "h1{font:600 24px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:6px 0 4px;color:#1e90ff}" +
                "h2{font:600 19px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:28px 0 8px;padding-top:12px;border-top:1px solid " + k + "}" +
                "h3{font:600 16px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:18px 0 6px}" +
                "a{color:" + a + "}code{font:13px Consolas,monospace;background:" + kz + ";padding:1px 4px;border-radius:3px}" +
                "pre{font:13px/1.45 Consolas,monospace;background:" + kz + ";border:1px solid " + k + ";padding:10px 12px;overflow:auto}" +
                "table{border-collapse:collapse;width:100%;margin:8px 0}th,td{border:1px solid " + k + ";padding:6px 8px;text-align:left;vertical-align:top}th{background:" + kz + "}" +
                "blockquote{margin:12px 0;padding:8px 12px;border-left:4px solid #1e90ff;background:" + kz + "}li{margin:3px 0}" +
                "</style></head><body><div class=\"s\">" + Html(md) + "</div></body></html>";
        }
    }

    class KilavuzForm : Form
    {
        static KilavuzForm acik;
        readonly WebBrowser wb;
        string bekleyen;

        public static void Goster(string bolum)
        {
            if (acik == null || acik.IsDisposed) { acik = new KilavuzForm(); acik.Show(); }
            else { if (acik.WindowState == FormWindowState.Minimized) acik.WindowState = FormWindowState.Normal; acik.Activate(); }
            acik.Git(bolum);
        }

        KilavuzForm()
        {
            Text = Dil.T("Kılavuz", "Manual", "Handbuch") + " · " + AnaForm.Baslik;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(860, Math.Min(820, Screen.PrimaryScreen.WorkingArea.Height - 40));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            wb = new WebBrowser { Dock = DockStyle.Fill, IsWebBrowserContextMenuEnabled = false, AllowWebBrowserDrop = false, ScriptErrorsSuppressed = true };
            wb.Navigating += (o, e) =>
            {
                string u = e.Url.ToString();
                if (u.StartsWith("http") || u.StartsWith("mailto:")) { e.Cancel = true; AnaForm.Ac(u); }
            };
            wb.DocumentCompleted += (o, e) => { if (bekleyen != null) { Kaydir(bekleyen); bekleyen = null; } };
            Controls.Add(wb);
            Tema.Uygula(this);
            string md = Kilavuz.Md(Dil.Kodlar[Dil.K]) ?? Kilavuz.Md("tr") ?? "# " + AnaForm.Baslik;
            wb.DocumentText = Kilavuz.Sayfa(md, Tema.Koyu);
        }

        void Git(string b)
        {
            if (string.IsNullOrEmpty(b)) return;
            if (wb.ReadyState == WebBrowserReadyState.Complete && wb.Document != null) Kaydir(b); else bekleyen = b;
        }

        void Kaydir(string b) { try { var el = wb.Document.GetElementById(b); if (el != null) el.ScrollIntoView(true); } catch { } }
    }

    // ================= Otomatik testler (--selftest) =================
    static class Test
    {
        public static int Calistir(string dosya)
        {
            var sb = new StringBuilder(); bool ok = true;
            Action<bool, string> kontrol = (sart, ad) => { sb.AppendLine((sart ? "OK   " : "HATA ") + ad); if (!sart) ok = false; };
            DnsSunucu srv = null; UdpClient sahte = null;
            try
            {
                var isimler = new List<YerelIsim>
                {
                    new YerelIsim { Ad = "kamera1", Ip = "10.0.0.21" },
                    new YerelIsim { Ad = "intercom.yayin", Ip = "10.0.0.30" },
                    new YerelIsim { Ad = "gecersiz ad", Ip = "10.0.0.99" },
                };
                var regler = new List<Registry>
                {
                    new Registry { Ad = "nmos-reg1", Host = "nmos-reg1", Ip = "10.0.0.5", KayitPort = 8080, SorguPort = 8080, Pri = 10 },
                    new Registry { Ad = "nmos-reg2", Host = "nmos-reg2", Ip = "10.0.0.6", KayitPort = 443, SorguPort = 8443, Pri = 20, Proto = "https", Surum = "v1.2,v1.3", Auth = true },
                };
                var z = Bolge.Olustur(".yayin", isimler, regler, true);
                Func<string, int, bool, DnsOku.Mesaj> sor = null;
                byte[] sonCevap = null;
                sor = (ad, tip, ilet) => { var c = DnsSunucu.Isle(DnsSunucu.SorguPaketi(ad, tip, 0xBEEF, false), z, ilet, false); sonCevap = c == null ? null : c.Cevap; return sonCevap == null ? null : DnsOku.Coz(sonCevap); };

                // 1. A kaydı ve paket formatı
                var q = DnsSunucu.SorguPaketi("kamera1.yayin", DnsTip.A, 0xBEEF, false);
                var r = DnsSunucu.Isle(q, z, true, false).Cevap;
                var m = DnsOku.Coz(r);
                kontrol(m.Id == 0xBEEF && (m.Bayrak & 0x8000) != 0 && (m.Bayrak & 0x0400) != 0 && (m.Bayrak & 0x0100) != 0 && m.Rcode == 0, "A: başlık (ID, QR, AA, RD, NOERROR)");
                kontrol(m.Cevap.Count == 1 && m.Cevap[0].Tip == DnsTip.A && m.Cevap[0].Ttl == 60 && DnsOku.Deger(r, m.Cevap[0]) == "10.0.0.21", "A: kamera1.yayin → 10.0.0.21");
                kontrol(r[q.Length] == 0xC0 && r[q.Length + 1] == 0x0C && r.Length == q.Length + 16, "Sıkıştırma: cevap adı soruya işaret (C0 0C), paket " + r.Length + " bayt");

                // 2. Büyük/küçük harf ve tek isim
                q = DnsSunucu.SorguPaketi("KAMERA1.Yayin", DnsTip.A, 7, false);
                r = DnsSunucu.Isle(q, z, true, false).Cevap; m = DnsOku.Coz(r);
                bool ayniSoru = true; for (int i = 12; i < q.Length; i++) if (q[i] != r[i]) ayniSoru = false;
                kontrol(m.Cevap.Count == 1 && ayniSoru, "Büyük/küçük harf: bulundu, soru aynen döndü");
                m = sor("kamera1", DnsTip.A, true);
                kontrol(m.Cevap.Count == 1 && DnsOku.Deger(sonCevap, m.Cevap[0]) == "10.0.0.21", "Tek isim: kamera1 → 10.0.0.21");
                m = sor("intercom.yayin", DnsTip.A, true);
                kontrol(m.Cevap.Count == 1, "Tam ad girilen kayıt: intercom.yayin");
                kontrol(!z.Var("gecersiz ad.yayin"), "Geçersiz isim tabloya alınmadı");

                // 3. NODATA, NXDOMAIN, kapalı ağ
                m = sor("kamera1.yayin", DnsTip.AAAA, true);
                kontrol(m.Rcode == 0 && m.Cevap.Count == 0 && m.Yetki.Count == 1 && m.Yetki[0].Tip == DnsTip.SOA, "NODATA: AAAA → boş cevap + SOA");
                m = sor("yok.yayin", DnsTip.A, true);
                kontrol(m.Rcode == 3 && (m.Bayrak & 0x400) != 0 && m.Yetki.Count == 1, "NXDOMAIN: yok.yayin (AA + SOA)");
                m = sor("www.example.com", DnsTip.A, false);
                kontrol(m.Rcode == 3 && (m.Bayrak & 0x400) == 0 && (m.Bayrak & 0x80) == 0, "Kapalı ağ: www.example.com → NXDOMAIN");
                var cz = DnsSunucu.Isle(DnsSunucu.SorguPaketi("www.example.com", DnsTip.A, 1, false), z, true, false);
                kontrol(cz.Ilet && cz.Cevap == null, "İletme açık: yabancı isim iletilecek");
                cz = DnsSunucu.Isle(DnsSunucu.SorguPaketi("5.1.168.192.in-addr.arpa", DnsTip.PTR, 1, false), z, true, false);
                kontrol(!cz.Ilet && DnsOku.Coz(cz.Cevap).Rcode == 3, "Özel ağ ters sorgusu internete gitmez");
                m = sor("21.0.0.10.in-addr.arpa", DnsTip.PTR, true);
                kontrol(m.Cevap.Count == 1 && DnsOku.Deger(sonCevap, m.Cevap[0]) == "kamera1.yayin", "Ters sorgu: 10.0.0.21 → kamera1.yayin");
                m = sor("yayin", DnsTip.SOA, true);
                kontrol(m.Cevap.Count == 1 && m.Cevap[0].Tip == DnsTip.SOA, "SOA: yayin");
                m = sor("_tcp.yayin", DnsTip.A, true);
                kontrol(m.Rcode == 0 && m.Cevap.Count == 0, "Ara isim (_tcp.yayin) NODATA");

                // 4. DNS-SD (IS-04 unicast)
                m = sor("_services._dns-sd._udp.yayin", DnsTip.PTR, true);
                var hizmetler = new HashSet<string>(m.Cevap.Select(x => DnsOku.Deger(sonCevap, x)));
                kontrol(m.Cevap.Count == 3 && hizmetler.SetEquals(new[] { "_nmos-register._tcp.yayin", "_nmos-query._tcp.yayin", "_nmos-registration._tcp.yayin" }), "DNS-SD: _services PTR (register, query, registration)");
                m = sor("_nmos-register._tcp.yayin", DnsTip.PTR, true);
                kontrol(m.Cevap.Count == 2 && DnsOku.Deger(sonCevap, m.Cevap[0]) == "nmos-reg1._nmos-register._tcp.yayin", "DNS-SD: _nmos-register._tcp PTR → 2 registry");
                kontrol(m.Cevap[0].VeriUzunluk == 12, "Sıkıştırma: PTR verisi etiket + işaretçi (12 bayt, " + m.Cevap[0].VeriUzunluk + ")");
                kontrol(m.Ek.Count(x => x.Tip == DnsTip.SRV) == 2 && m.Ek.Count(x => x.Tip == DnsTip.TXT) == 2 && m.Ek.Count(x => x.Tip == DnsTip.A) == 2, "DNS-SD: ek bölümde SRV + TXT + A");

                m = sor("nmos-reg1._nmos-register._tcp.yayin", DnsTip.SRV, true);
                var beklenenSrv = new List<byte> { 0, 0, 0, 0, 0x1F, 0x90 };
                beklenenSrv.Add(9); beklenenSrv.AddRange(Encoding.ASCII.GetBytes("nmos-reg1")); beklenenSrv.Add(5); beklenenSrv.AddRange(Encoding.ASCII.GetBytes("yayin")); beklenenSrv.Add(0);
                kontrol(m.Cevap.Count == 1 && Esit(sonCevap, m.Cevap[0], beklenenSrv.ToArray()), "SRV bayt formatı: 0 0 8080 nmos-reg1.yayin (sıkıştırmasız hedef)");
                kontrol(m.Ek.Count == 1 && m.Ek[0].Tip == DnsTip.A && DnsOku.Deger(sonCevap, m.Ek[0]) == "10.0.0.5", "SRV ek bölüm: nmos-reg1.yayin A 10.0.0.5");

                m = sor("nmos-reg2._nmos-query._tcp.yayin", DnsTip.TXT, true);
                var beklenenTxt = new List<byte>();
                foreach (var s in new[] { "api_proto=https", "api_ver=v1.2,v1.3", "api_auth=true", "pri=20" }) { beklenenTxt.Add((byte)s.Length); beklenenTxt.AddRange(Encoding.ASCII.GetBytes(s)); }
                kontrol(m.Cevap.Count == 1 && Esit(sonCevap, m.Cevap[0], beklenenTxt.ToArray()), "TXT bayt formatı: api_proto, api_ver, api_auth, pri");
                m = sor("nmos-reg2._nmos-query._tcp.yayin", DnsTip.SRV, true);
                kontrol(m.Cevap.Count == 1 && DnsOku.Deger(sonCevap, m.Cevap[0]) == "0 0 8443 nmos-reg2.yayin", "Query API ayrı port: 8443");
                var z2 = Bolge.Olustur("yayin", isimler, regler, false);
                var c2 = DnsSunucu.Isle(DnsSunucu.SorguPaketi("_services._dns-sd._udp.yayin", DnsTip.PTR, 1, false), z2, true, false);
                kontrol(DnsOku.Coz(c2.Cevap).Cevap.Count == 2, "Eski isim kapalı: 2 hizmet");
                m = sor("b._dns-sd._udp.yayin", DnsTip.PTR, true);
                kontrol(m.Cevap.Count == 1 && DnsOku.Deger(sonCevap, m.Cevap[0]) == "yayin", "DNS-SD tarama alanı: b._dns-sd._udp → yayin");

                // 5. Paket sağlamlığı
                var dongu = new byte[14]; dongu[12] = 0xC0; dongu[13] = 12;
                bool attı = false; try { int o = 12; DnsOku.Ad(dongu, ref o); } catch (FormatException) { attı = true; }
                kontrol(attı, "Sıkıştırma: döngülü işaretçi reddedilir");
                kontrol(DnsSunucu.Isle(new byte[] { 1, 2, 3, 4, 5 }, z, true, false) == null, "Kısa paket yok sayılır");
                var bos = new byte[12]; bos[0] = 0x12; bos[1] = 0x34;
                kontrol(DnsOku.Coz(DnsSunucu.Isle(bos, z, true, false).Cevap).Rcode == 1, "Sorusuz paket → FORMERR");
                var qe = DnsSunucu.SorguPaketi("kamera1.yayin", DnsTip.A, 9, true);
                m = DnsOku.Coz(DnsSunucu.Isle(qe, z, true, false).Cevap);
                kontrol(m.Ek.Count == 1 && m.Ek[0].Tip == DnsTip.OPT, "EDNS: OPT kaydı cevapta");
                var cok = Enumerable.Range(1, 80).Select(i => new YerelIsim { Ad = "cok", Ip = "10.0.1." + i }).ToList();
                var z3 = Bolge.Olustur("yayin", cok, new Registry[0], true);
                var rt = DnsSunucu.Isle(DnsSunucu.SorguPaketi("cok.yayin", DnsTip.A, 1, false), z3, true, false).Cevap;
                kontrol(rt.Length <= 512 && (rt[2] & 0x02) != 0, "512 bayt aşımı → TC (" + rt.Length + " bayt)");
                var rtc = DnsSunucu.Isle(DnsSunucu.SorguPaketi("cok.yayin", DnsTip.A, 1, false), z3, true, true).Cevap;
                kontrol(DnsOku.Coz(rtc).Cevap.Count == 80, "TCP: 80 kaydın hepsi");

                // 6. CSV / hosts
                var csv = Csv.Oku("isim;ip;not\r\nkamera1;10.0.0.21;Kamera 1\r\n10.0.0.22  kamera2 cam2 # yorum\r\n\"mv\",\"10.0.0.40\"\r\n");
                kontrol(csv.Count == 4 && csv[0].Not == "Kamera 1" && csv[2].Ad == "cam2" && csv[3].Ip == "10.0.0.40", "CSV / hosts içe aktarma (" + csv.Count + ")");
                kontrol(Csv.Oku(Csv.Yaz(csv)).Count == 4, "CSV dışa → içe aynı");

                // 6b. DHCP Sunucusu kira dosyası
                var kira = "# Technoscope\n10.0.0.105|00:1D:C1:00:00:01|CAM Studio_B|2099-01-01T00:00:00Z\n10.0.0.106|00:1D:C1:00:00:02|eski|2000-01-01T00:00:00Z\n" +
                           "10.0.0.107|00:1D:C1:00:00:03||suresiz\n10.0.0.108|00:1D:C1:00:00:04|Kamera_Ç1.yayin|suresiz\n10.0.0.109|00:1D:C1:00:00:05|kamera1|suresiz\n";
                var dh = DhcpBag.Oku(kira, "yayin", DateTime.UtcNow);
                kontrol(dh.Count == 3 && dh[0].Ad == "cam-studio-b" && dh[1].Ad == "kamera-c1" && dh[2].Ad == "kamera1", "DHCP kiraları: ad temizleme, süresi dolan ve adsız atlanır (" + string.Join(",", dh.Select(x => x.Ad)) + ")");
                var zd = Bolge.Olustur("yayin", DhcpBag.Birlestir(isimler, dh, "yayin"), regler, true);
                var cd = DnsSunucu.Isle(DnsSunucu.SorguPaketi("cam-studio-b.yayin", DnsTip.A, 1, false), zd, true, false);
                var md = DnsOku.Coz(cd.Cevap);
                kontrol(md.Cevap.Count == 1 && DnsOku.Deger(cd.Cevap, md.Cevap[0]) == "10.0.0.105", "DHCP ismi DNS'te: cam-studio-b.yayin → 10.0.0.105");
                cd = DnsSunucu.Isle(DnsSunucu.SorguPaketi("kamera1.yayin", DnsTip.A, 1, false), zd, true, false); md = DnsOku.Coz(cd.Cevap);
                kontrol(md.Cevap.Count == 1 && DnsOku.Deger(cd.Cevap, md.Cevap[0]) == "10.0.0.21", "Elle girilen isim DHCP'ye göre öncelikli (kamera1 → 10.0.0.21)");

                // 6c. Kılavuz
                var h = Kilavuz.Html("## Başlık {#nmos}\n\nMetin **kalın** ve `kod` [link](https://x.y).\n\n- bir\n- iki\n\n| A | B |\n|---|---|\n| 1 | 2 |\n\n![resim](a.png)\n\n```\n<x>\n```\n> Not");
                kontrol(h.Contains("<h2 id=\"nmos\">Başlık</h2>") && h.Contains("<b>kalın</b>") && h.Contains("<code>kod</code>") && h.Contains("<a href=\"https://x.y\">link</a>") &&
                        h.Contains("<ul>\n<li>bir</li>") && h.Contains("<th>A</th>") && h.Contains("<td>2</td>") && !h.Contains("img") && h.Contains("<pre>&lt;x&gt;") && h.Contains("<blockquote>Not</blockquote>"), "Kılavuz: Markdown → HTML");
                foreach (var kod in Dil.Kodlar)
                {
                    var kmd = Kilavuz.Md(kod);
                    var html = kmd == null ? "" : Kilavuz.Html(kmd);
                    var eksik = new[] { "hizli", "isimler", "nmos", "yedek", "iletme", "kayit", "dhcp", "cihazlar", "sorunlar" }.Where(b => !html.Contains("id=\"" + b + "\"")).ToList();
                    kontrol(kmd != null && eksik.Count == 0, "Kılavuz gömülü (" + kod + ")" + (eksik.Count > 0 ? " eksik bölüm: " + string.Join(",", eksik) : ""));
                }

                // 7. Gerçek soket: yerel cevap, sahte üst sunucu ile iletme, zaman aşımı, TCP
                sahte = new UdpClient(new IPEndPoint(IPAddress.Loopback, 15354));
                var sahteSoket = sahte;
                new Thread(() =>
                {
                    while (true)
                    {
                        try
                        {
                            var uc = new IPEndPoint(IPAddress.Any, 0);
                            var p = sahteSoket.Receive(ref uc);
                            var mm = DnsOku.Coz(p);
                            var cv = DnsSunucu.Yaz(p, mm.SoruSon, true, 0, false, true, new List<Kayit> { new Kayit { Ad = mm.SoruAd, Tip = DnsTip.A, Ip = IPAddress.Parse("93.184.216.34") } }, new List<Kayit>(), new List<Kayit>(), false, 512, mm.SoruAd);
                            sahteSoket.Send(cv, cv.Length, uc);
                        }
                        catch { return; }
                    }
                }) { IsBackground = true }.Start();

                var kayitlar = new ConcurrentQueue<SorguKaydi>();
                srv = new DnsSunucu { Adres = IPAddress.Loopback, Port = 15353, Bolge = z, Ilet = true, Ust = "127.0.0.1:15354", ZamanAsimi = 1500 };
                srv.Sorgu += k => kayitlar.Enqueue(k);
                srv.Baslat();
                Thread.Sleep(100);
                var ep = new IPEndPoint(IPAddress.Loopback, 15353);
                double enIyi = double.MaxValue; bool yerelOk = false;
                for (int i = 0; i < 5; i++)  // ilk ölçümler ısınma; en iyisi alınır
                {
                    var sw = Stopwatch.StartNew();
                    var cv = DnsSunucu.Sor(ep, DnsSunucu.SorguPaketi("kamera1.yayin", DnsTip.A, 100 + i, false), 2000);
                    sw.Stop();
                    if (cv != null) { var mm = DnsOku.Coz(cv); if (mm.Id == 100 + i && mm.Cevap.Count == 1) { yerelOk = true; enIyi = Math.Min(enIyi, sw.Elapsed.TotalMilliseconds); } }
                }
                kontrol(yerelOk, "UDP: sunucu cevap veriyor");
                kontrol(enIyi < 50, "UDP: yerel cevap < 50 ms (en iyi " + (enIyi == double.MaxValue ? "-" : enIyi.ToString("0.000")) + " ms)");
                var ir = DnsSunucu.Sor(ep, DnsSunucu.SorguPaketi("www.example.com", DnsTip.A, 0x4242, false), 3000);
                var im = ir == null ? null : DnsOku.Coz(ir);
                kontrol(im != null && im.Id == 0x4242 && im.Cevap.Count == 1 && DnsOku.Deger(ir, im.Cevap[0]) == "93.184.216.34", "İletme: sahte üst sunucudan cevap, ID korunur");
                srv.Ust = "127.0.0.1:15355"; srv.ZamanAsimi = 300;
                ir = DnsSunucu.Sor(ep, DnsSunucu.SorguPaketi("www.example.org", DnsTip.A, 5, false), 3000);
                kontrol(ir != null && DnsOku.Coz(ir).Rcode == 2, "Üst sunucu yok → SERVFAIL");
                if (srv.TcpAcik)
                {
                    bool tok = false;
                    try
                    {
                        using (var t = new TcpClient()) { t.Connect(ep); var s = t.GetStream(); t.ReceiveTimeout = 2000; DnsSunucu.TcpYaz(s, DnsSunucu.SorguPaketi("kamera1.yayin", DnsTip.A, 77, false)); var tr = DnsSunucu.TcpOku(s); tok = tr != null && DnsOku.Coz(tr).Cevap.Count == 1; }
                    }
                    catch { }
                    kontrol(tok, "TCP 53: yerel cevap");
                }
                Thread.Sleep(100);
                kontrol(kayitlar.Count >= 7 && kayitlar.Any(k => k.Durum == 1) && kayitlar.Any(k => k.Durum == 3), "Sorgu kaydı: " + kayitlar.Count + " satır (yerel, iletildi, hata)");
            }
            catch (Exception ex) { kontrol(false, "İstisna: " + ex); }
            finally { try { if (srv != null) srv.Durdur(); } catch { } try { if (sahte != null) sahte.Close(); } catch { } }
            sb.AppendLine(ok ? "SONUC: BASARILI" : "SONUC: BASARISIZ");
            try { File.WriteAllText(dosya, sb.ToString(), Encoding.UTF8); } catch { }
            Console.Write(sb.ToString());
            return ok ? 0 : 1;
        }

        static bool Esit(byte[] p, DnsOku.RR r, byte[] beklenen)
        {
            if (r.VeriUzunluk != beklenen.Length) return false;
            for (int i = 0; i < beklenen.Length; i++) if (p[r.VeriOfset + i] != beklenen[i]) return false;
            return true;
        }
    }

    // ================= Güncelleme (soran) =================
    // Açılışta GitHub'daki son sürüme bir kez bakar. Yeni sürüm varsa başlıkta sarı bir bağlantı gösterir.
    // Asla kendiliğinden kurmaz: kullanıcı "Güncelle"ye basıp onaylarsa zip'i indirir, yeni exe'yi aynı klasöre koyar,
    // yeni programı açar ve eski exe'yi sildirir. Ayarlar (%APPDATA%) olduğu gibi kalır.
    static class Guncelleme
    {
        const string Repo = "Technoscope-Tv/dns-server";
        static readonly object kilit = new object();
        static bool soruldu, indiriliyor;
        static string yeniSurum, zipAdres, sayfaAdres;
        static Action bulundu;

        static bool TestModu()
        {
            foreach (var a in Environment.GetCommandLineArgs()) if (a == "--selftest" || a == "--ekran") return true;
            return false;
        }

        // Yeni sürüm açılınca eskisini siler (eski program kapanana kadar birkaç saniye dener)
        public static void EskiyiSil()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--eskisini-sil");
            if (i < 0 || i + 1 >= args.Length) return;
            string eski = args[i + 1];
            if (string.Equals(Path.GetFullPath(eski), Path.GetFullPath(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase)) return;
            new Thread(() =>
            {
                for (int k = 0; k < 60; k++)
                {
                    try { if (!File.Exists(eski)) return; File.Delete(eski); return; }
                    catch { Thread.Sleep(500); }
                }
            }) { IsBackground = true }.Start();
        }

        // Başlıktaki "by Kamil Özgen · Technoscope" yazısının yerine bağlantıyı koyar
        public static void Bagla(Form f, Label by, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (TestModu() || by.Parent == null) return;
            var lnk = new LinkLabel
            {
                AutoSize = true, Location = by.Location, BackColor = by.BackColor, Font = new Font(by.Font, FontStyle.Bold),
                LinkColor = Color.FromArgb(255, 204, 51), ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Visible = false
            };
            by.Parent.Controls.Add(lnk);
            lnk.BringToFront();
            Action goster = () =>
            {
                if (lnk.IsDisposed || yeniSurum == null) return;
                lnk.Text = string.Format(Dil.T("Yeni sürüm v{0} hazır · Güncelle", "New version v{0} available · Update", "Neue Version v{0} verfügbar · Aktualisieren"), yeniSurum);
                lnk.Visible = true;
                by.Visible = false;
            };
            lnk.LinkClicked += (o, e) => Tikla(f, lnk, mesgul, baslik, mesgulYazi);
            if (yeniSurum != null) { goster(); return; }
            Action bul = () =>
            {
                try
                {
                    if (f.IsDisposed) return;
                    if (f.IsHandleCreated) f.BeginInvoke(goster);
                    else f.HandleCreated += (o, e) => f.BeginInvoke(goster);
                }
                catch { }
            };
            lock (kilit) bulundu += bul;
            f.FormClosed += (o, e) => { lock (kilit) bulundu -= bul; };
            if (soruldu) return;
            soruldu = true;
            new Thread(Sor) { IsBackground = true }.Start();
        }

        static HttpWebRequest Istek(string adres, int sure)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            var r = (HttpWebRequest)WebRequest.Create(adres);
            r.UserAgent = "Technoscope-Tools";
            r.Timeout = sure;
            r.ReadWriteTimeout = sure;
            return r;
        }

        static void Sor()
        {
            try
            {
                var r = Istek("https://api.github.com/repos/" + Repo + "/releases/latest", 8000);
                r.Accept = "application/vnd.github+json";
                string j;
                using (var y = r.GetResponse())
                using (var s = new StreamReader(y.GetResponseStream(), Encoding.UTF8)) j = s.ReadToEnd();
                var m = Regex.Match(j, "\"tag_name\"\\s*:\\s*\"v?(\\d+)\\.(\\d+)");
                if (!m.Success) return;
                int maj = int.Parse(m.Groups[1].Value), min = int.Parse(m.Groups[2].Value);
                var bu = Assembly.GetExecutingAssembly().GetName().Version;
                if (maj < bu.Major || (maj == bu.Major && min <= bu.Minor)) return;
                var z = Regex.Match(j, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"");
                var h = Regex.Match(j, "\"html_url\"\\s*:\\s*\"([^\"]+/releases/tag/[^\"]+)\"");
                zipAdres = z.Success ? z.Groups[1].Value : null;
                sayfaAdres = h.Success ? h.Groups[1].Value : "https://github.com/" + Repo + "/releases/latest";
                yeniSurum = maj + "." + min;
                Action a;
                lock (kilit) a = bulundu;
                if (a != null) a();
            }
            catch { } // İnternet yoksa sessizce geç
        }

        static void SayfayiAc()
        {
            try { Process.Start(new ProcessStartInfo(sayfaAdres ?? "https://github.com/" + Repo + "/releases/latest") { UseShellExecute = true }); } catch { }
        }

        static bool Yazilabilir(string klasor)
        {
            try
            {
                string t = Path.Combine(klasor, ".technoscope-yazma-testi");
                File.WriteAllText(t, "x");
                File.Delete(t);
                return true;
            }
            catch { return false; }
        }

        static void Tikla(Form f, LinkLabel lnk, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (indiriliyor) return;
            if (mesgul != null && mesgul()) { MessageBox.Show(f, mesgulYazi, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            string exe = Application.ExecutablePath, klasor = Path.GetDirectoryName(exe);
            if (zipAdres == null || !Yazilabilir(klasor))
            {
                MessageBox.Show(f, Dil.T("Program bu klasöre yeni sürümü yazamıyor. Sürüm sayfası tarayıcıda açılacak; yeni zip dosyasını oradan indirin.",
                                         "The program cannot write the new version to this folder. The release page will open in your browser; download the new zip there.",
                                         "Das Programm kann die neue Version nicht in diesen Ordner schreiben. Die Release-Seite wird im Browser geöffnet; dort die neue Zip-Datei herunterladen."),
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                SayfayiAc();
                return;
            }
            if (MessageBox.Show(f, string.Format(Dil.T("{0} v{1} indirilip bu klasöre konsun mu?\n\nProgram kapanır, yeni sürüm açılır ve eski exe silinir. Ayarlarınız korunur.",
                                                       "Download {0} v{1} into this folder?\n\nThe program closes, the new version opens and the old exe is deleted. Your settings are kept.",
                                                       "{0} v{1} herunterladen und in diesen Ordner legen?\n\nDas Programm schließt sich, die neue Version startet und die alte exe wird gelöscht. Ihre Einstellungen bleiben erhalten."), baslik, yeniSurum),
                    baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            indiriliyor = true;
            string eskiYazi = lnk.Text;
            lnk.Text = Dil.T("Yeni sürüm indiriliyor…", "Downloading new version…", "Neue Version wird geladen…");
            lnk.Enabled = false;
            new Thread(() =>
            {
                string yeniExe = null, hata = null;
                try
                {
                    var ms = new MemoryStream();
                    using (var y = Istek(zipAdres, 30000).GetResponse())
                    using (var s = y.GetResponseStream()) s.CopyTo(ms);
                    ms.Position = 0;
                    using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                    {
                        var g = zip.Entries.FirstOrDefault(e => e.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
                        if (g == null) throw new Exception(Dil.T("Zip dosyasında program bulunamadı.", "No program found in the zip file.", "Kein Programm in der Zip-Datei gefunden."));
                        string hedef = Path.Combine(klasor, g.Name);
                        if (string.Equals(hedef, exe, StringComparison.OrdinalIgnoreCase))
                            hedef = Path.Combine(klasor, Path.GetFileNameWithoutExtension(g.Name) + "_yeni.exe");
                        string gecici = hedef + ".indiriliyor";
                        using (var es = g.Open())
                        using (var fs = File.Create(gecici)) es.CopyTo(fs);
                        if (File.Exists(hedef)) File.Delete(hedef);
                        File.Move(gecici, hedef);
                        yeniExe = hedef;
                    }
                }
                catch (Exception ex) { hata = ex.Message; }
                try { f.BeginInvoke((Action)(() => Bitti(f, lnk, eskiYazi, yeniExe, hata, exe, mesgul, baslik, mesgulYazi))); } catch { }
            }) { IsBackground = true }.Start();
        }

        static void Bitti(Form f, LinkLabel lnk, string eskiYazi, string yeniExe, string hata, string exe, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            indiriliyor = false;
            if (!lnk.IsDisposed) { lnk.Text = eskiYazi; lnk.Enabled = true; }
            if (yeniExe == null)
            {
                if (MessageBox.Show(f, Dil.T("Yeni sürüm indirilemedi:\n", "The new version could not be downloaded:\n", "Die neue Version konnte nicht geladen werden:\n") + hata +
                        Dil.T("\n\nSürüm sayfası tarayıcıda açılsın mı?", "\n\nOpen the release page in the browser?", "\n\nRelease-Seite im Browser öffnen?"),
                        baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) SayfayiAc();
                return;
            }
            if (mesgul != null && mesgul())
            {
                MessageBox.Show(f, mesgulYazi + "\n\n" + Dil.T("Yeni sürüm indirildi: ", "The new version was downloaded: ", "Die neue Version wurde geladen: ") + yeniExe,
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Process.Start(new ProcessStartInfo(yeniExe, "--eskisini-sil \"" + exe + "\"") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(yeniExe) }); }
            catch (Exception ex)
            {
                MessageBox.Show(f, Dil.T("Yeni sürüm açılamadı:\n", "The new version could not be started:\n", "Die neue Version konnte nicht gestartet werden:\n") + ex.Message + "\n\n" + yeniExe,
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Application.Exit();
        }
    }

    static class Program
    {
        public static bool Yeniden, Yetkisiz;
        public static Point? SonKonum;
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--selftest") return Test.Calistir(args.Length > 1 ? args[1] : "selftest.txt");
            if (args.Length > 0 && args[0] == "--ekran") return EkranGoruntusu(args);
            Dil.Yukle(AnaForm.AyarDosyasi);
            if (!IsAdmin())
            {
                // Güvenlik duvarı kuralı için yönetici izni; reddedilirse programı yine de aç
                try { Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" }); return 0; }
                catch { Yetkisiz = true; }
            }
            try { if (Environment.OSVersion.Version.Major >= 6) SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Tema.Yukle(AnaForm.AyarDosyasi);
            Guncelleme.EskiyiSil();
            do { Yeniden = false; Application.Run(new AnaForm()); } while (Yeniden);
            return 0;
        }

        public static bool IsAdmin()
        {
            try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
            catch { return false; }
        }

        // Web sitesi için örnek verili ekran görüntüsü:  --ekran dosya.png tr|en|de acik|koyu [sekme 0-3]
        static int EkranGoruntusu(string[] a)
        {
            try
            {
                Dil.K = Math.Max(0, Array.IndexOf(Dil.Kodlar, a.Length > 2 ? a[2] : "tr"));
                Tema.Koyu = a.Length > 3 && a[3] == "koyu";
                int sekme = 0; if (a.Length > 4) int.TryParse(a[4], out sekme);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                AnaForm.Demo = true;
                using (var f = new AnaForm { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0), ShowInTaskbar = false })
                {
                    f.Show();
                    f.ClientSize = new Size(720, 856);
                    f.SekmeSec(sekme);
                    for (int i = 0; i < 30; i++) { Application.DoEvents(); Thread.Sleep(20); }
                    f.CizimeHazirla();
                    using (var tum = new Bitmap(f.Width, f.Height))
                    {
                        f.DrawToBitmap(tum, new Rectangle(Point.Empty, f.Size));
                        var ic = f.PointToScreen(Point.Empty);
                        var kayma = new Point(ic.X - f.Left, ic.Y - f.Top);
                        using (var b = tum.Clone(new Rectangle(kayma, f.ClientSize), tum.PixelFormat))
                            b.Save(a[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                    f.Close();
                }
                return 0;
            }
            catch (Exception ex) { Console.WriteLine(ex); return 1; }
        }
    }

    // ================= Ana pencere =================
    class AnaForm : Form
    {
        static readonly Color Koyu = Tema.Baslik;
        static readonly Color AcikMavi = Color.FromArgb(150, 200, 255);
        static Color Metin { get { return Tema.Metin; } }
        static Color Kirmizi { get { return Tema.Kirmizi; } }
        static Color Yesil { get { return Tema.Yesil; } }
        static readonly Color Mavi = Tema.Mavi;
        static readonly Color Gri = Color.FromArgb(60, 70, 85);

        public static bool Demo;
        // Ekran görüntüsünde pencere CI ekranından (768 px) büyük olabilsin
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (Demo && m.Msg == 0x24) { Marshal.WriteInt32(m.LParam, 32, 4000); Marshal.WriteInt32(m.LParam, 36, 4000); }
        }
        protected override void OnLoad(EventArgs e) { Tema.Uygula(this); base.OnLoad(e); SekmeSec(sekmeNo); if (Demo) DemoDoldur(); }

        // Ayarlar exe'nin yanında; klasör yazılamıyorsa (ör. Program Files) AppData'da
        internal static readonly string AyarDosyasi = AyarYolu();
        static string AyarYolu()
        {
            string appdata = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope", "DnsSunucu.ini");
            try
            {
                string exe = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "DnsSunucu.ini");
                if (File.Exists(exe)) { using (new FileStream(exe, FileMode.Open, FileAccess.ReadWrite)) { } return exe; }
                if (File.Exists(appdata)) return appdata;
                using (new FileStream(exe, FileMode.CreateNew, FileAccess.ReadWrite)) { }
                return exe;
            }
            catch { return appdata; }
        }
        public static string Baslik { get { return "Technoscope DNS Server"; } }
        const string KuralAdi = "Technoscope DNS Server";
        const string EskiKuralAdi = "Technoscope DNS Server"; // v1.2 ve öncesi

        const string YouTubeAdres = "https://www.youtube.com/@Technoscope_Tv";
        const string InstagramAdres = "https://www.instagram.com/technoscope_tv/";
        const string FacebookAdres = "https://www.facebook.com/profile.php?id=61595733611951";
        const string GitHubAdres = "https://github.com/Technoscope-Tv/dns-server";
        const string MailAdres = "info@technoscopetv.com";

        DnsSunucu Srv;
        ComboBox cmbKart; CheckBox chkHepsi; TextBox txtAlan;
        Button btnBaslat, btnYenile;
        Label lblKart, lblAlanNot, lblDurum, lblAltDurum;
        Button[] sekmeDugme; Panel[] sekme; int sekmeNo;
        // Yerel isimler
        DataGridView dgv;
        // NMOS
        ListView lvReg; TextBox tRegAd, tRegHost, tRegIp; NumericUpDown nKayitPort, nSorguPort, nPri; ComboBox cProto, cSurum; CheckBox chkAuth, chkEski; TextBox txtOnizleme;
        readonly List<Registry> regler = new List<Registry>();
        // İletme
        RadioButton rbIlet, rbKapali; ComboBox cmbUst; Button btnDene; Label lblDeneme; NumericUpDown nZaman;
        // Kayıt
        TextBox txtFiltre; ListView lvKayit; Label lblKayitSay;
        readonly List<SorguKaydi> kayitlar = new List<SorguKaydi>();
        readonly ConcurrentQueue<SorguKaydi> gelen = new ConcurrentQueue<SorguKaydi>();
        System.Windows.Forms.Timer zamanlayici;
        bool yukleniyor;
        // DHCP Sunucusu'ndan gelen isimler
        CheckBox chkDhcp;
        List<YerelIsim> dhcpIsimler = new List<YerelIsim>();
        HashSet<string> dhcpBilinen = new HashSet<string>();
        DateTime dhcpZaman = DateTime.MinValue, dhcpOkuma = DateTime.MinValue;

        public AnaForm()
        {
            Text = Baslik + " v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(2);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            if (Program.SonKonum.HasValue) { StartPosition = FormStartPosition.Manual; Location = Program.SonKonum.Value; }
            else StartPosition = FormStartPosition.CenterScreen;
            BackColor = Tema.Zemin;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(720, 856);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ---- Başlık ----
            var header = new Panel { Location = new Point(0, 0), Size = new Size(720, 118), BackColor = Koyu, Tag = "baslik" };
            Controls.Add(header);
            var pic = new PictureBox { Location = new Point(16, 11), Size = new Size(96, 96), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Koyu };
            try { var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"); if (s != null) pic.Image = Image.FromStream(s); } catch { }
            header.Controls.Add(pic);
            var cmbDil = new ComboBox { Location = new Point(604, 12), Size = new Size(102, 24), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f) };
            cmbDil.Items.AddRange(Dil.Adlar);
            cmbDil.SelectedIndex = Dil.K;
            cmbDil.SelectedIndexChanged += (o, e) =>
            {
                if (cmbDil.SelectedIndex == Dil.K) return;
                if (Srv != null)
                {
                    MessageBox.Show(this, Dil.T("Dili değiştirmek için önce sunucuyu durdurun.", "Stop the server before changing the language.", "Vor dem Sprachwechsel bitte den Server stoppen."), Baslik);
                    cmbDil.SelectedIndex = Dil.K; return;
                }
                Dil.K = cmbDil.SelectedIndex;
                Yenidenac();
            };
            header.Controls.Add(cmbDil);
            header.Controls.Add(Tema.Dugmesi(new Point(568, 12), () =>
            {
                if (Srv != null)
                {
                    Tema.Koyu = !Tema.Koyu;
                    MessageBox.Show(this, Dil.T("Temayı değiştirmek için önce sunucuyu durdurun.", "Stop the server before changing the theme.", "Vor dem Designwechsel bitte den Server stoppen."), Baslik);
                    return;
                }
                Yenidenac();
            }));
            var btnYardim = new Button
            {
                Text = "?", Location = new Point(532, 12), Size = new Size(30, 24), Tag = "sabit", FlatStyle = FlatStyle.Flat, BackColor = Koyu, ForeColor = Color.White,
                Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TabStop = false
            };
            btnYardim.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 120);
            new ToolTip().SetToolTip(btnYardim, Dil.T("Kılavuz (F1)", "Manual (F1)", "Handbuch (F1)"));
            btnYardim.Click += (o, e) => KilavuzForm.Goster(Bolum());
            header.Controls.Add(btnYardim);
            KeyPreview = true;
            KeyDown += (o, e) => { if (e.KeyCode == Keys.F1) { e.Handled = true; KilavuzForm.Goster(Bolum()); } };
            SosyalEkle(header, 610);
            header.Controls.Add(new Label { Text = Dil.T("DNS Server", "DNS Server", "DNS-Server"), Location = new Point(126, 22), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 20f), BackColor = Koyu });
            header.Controls.Add(new Label { Text = Dil.T("Yayın sahası ve NMOS / ST 2110 ağları için isim sunucusu", "Name server for broadcast sites and NMOS / ST 2110 networks", "Nameserver für Sendeplätze und NMOS-/ST-2110-Netze"), Location = new Point(129, 64), AutoSize = true, ForeColor = AcikMavi, Font = new Font("Segoe UI", 10.5f), BackColor = Koyu });
            var lblBy = new Label { Text = "by Kamil Özgen  ·  Technoscope  ·  v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(2), Location = new Point(129, 86), AutoSize = true, ForeColor = Color.FromArgb(120, 140, 170), Font = new Font("Segoe UI", 9f), BackColor = Koyu };
            header.Controls.Add(lblBy);
            Guncelleme.Bagla(this, lblBy, () => Srv != null, Baslik, Dil.T("Güncellemeden önce DNS sunucusunu durdurun.", "Stop the DNS server before updating.", "Vor dem Aktualisieren bitte den DNS-Server stoppen."));

            Controls.Add(new Label
            {
                Text = Dil.T("Cihazlara IP yerine isim (kamera1.yayin) kullandırır ve NMOS cihazlarının registry'yi DNS-SD ile kendiliğinden bulmasını sağlar. Program açıkken çalışır, kapatınca durur.",
                             "Lets devices use names (camera1.yayin) instead of IP addresses and lets NMOS devices find the registry by themselves via DNS-SD. Works while the program is open.",
                             "Geräte nutzen Namen (kamera1.yayin) statt IP-Adressen, und NMOS-Geräte finden die Registry selbst per DNS-SD. Läuft, solange das Programm offen ist."),
                Location = new Point(16, 128), Size = new Size(688, 40), ForeColor = Gri
            });

            // ---- Ağ kartı, alan adı, başlat ----
            var p = new Panel { Location = new Point(12, 172), Size = new Size(696, 186), BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(p);
            p.Controls.Add(new Label { Text = Dil.T("Ağ kartı", "Network card", "Netzwerkkarte"), Location = new Point(12, 15), AutoSize = true });
            cmbKart = new ComboBox { Location = new Point(190, 12), Size = new Size(372, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbKart.SelectedIndexChanged += (o, e) => KartBilgisi();
            p.Controls.Add(cmbKart);
            btnYenile = new Button { Text = Dil.T("Yenile", "Refresh", "Aktualisieren"), Location = new Point(570, 11), Size = new Size(108, 28), FlatStyle = FlatStyle.System };
            btnYenile.Click += (o, e) => KartlariYukle(SeciliId());
            p.Controls.Add(btnYenile);
            lblKart = new Label { Location = new Point(12, 44), Size = new Size(666, 22), Font = new Font(Font, FontStyle.Bold) };
            p.Controls.Add(lblKart);
            chkHepsi = new CheckBox { Text = Dil.T("Tüm ağ kartlarında cevap ver", "Answer on all network cards", "Auf allen Netzwerkkarten antworten"), Location = new Point(190, 70), AutoSize = true };
            chkHepsi.CheckedChanged += (o, e) => { cmbKart.Enabled = !chkHepsi.Checked && Srv == null; KartBilgisi(); };
            p.Controls.Add(chkHepsi);
            p.Controls.Add(new Label { Text = Dil.T("Alan adı", "Domain", "Domäne"), Location = new Point(12, 103), AutoSize = true });
            txtAlan = new TextBox { Location = new Point(190, 100), Size = new Size(140, 26), Text = "yayin" };
            txtAlan.TextChanged += (o, e) => { AlanNotu(); BolgeyiYenile(); DhcpYenile(true); };
            p.Controls.Add(txtAlan);
            lblAlanNot = new Label { Location = new Point(340, 103), Size = new Size(338, 22), ForeColor = Gri };
            p.Controls.Add(lblAlanNot);
            btnBaslat = new Button { Text = Dil.T("Başlat", "Start", "Starten"), Location = new Point(12, 136), Size = new Size(170, 38), BackColor = Mavi, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 10.5f), Tag = "sabit" };
            btnBaslat.FlatAppearance.BorderSize = 0;
            btnBaslat.Click += (o, e) => BaslatDurdur();
            p.Controls.Add(btnBaslat);
            lblDurum = new Label { Location = new Point(194, 134), Size = new Size(484, 44) };
            p.Controls.Add(lblDurum);

            // ---- Sekmeler ----
            string[] adlar = { Dil.T("Yerel isimler", "Local names", "Lokale Namen"), Dil.T("NMOS registry", "NMOS registry", "NMOS-Registry"), Dil.T("İletme", "Forwarding", "Weiterleitung"), Dil.T("Sorgu kaydı", "Query log", "Abfrageprotokoll") };
            sekmeDugme = new Button[4]; sekme = new Panel[4];
            for (int i = 0; i < 4; i++)
            {
                int no = i;
                var b = new Button { Text = adlar[i], Location = new Point(12 + i * 174, 370), Size = new Size(172, 32), FlatStyle = FlatStyle.Flat, Tag = "sabit", Cursor = Cursors.Hand, Font = new Font("Segoe UI Semibold", 9.5f) };
                b.Click += (o, e) => SekmeSec(no);
                Controls.Add(b); sekmeDugme[i] = b;
                var sp = new Panel { Location = new Point(12, 404), Size = new Size(696, 400), BorderStyle = BorderStyle.FixedSingle, Visible = i == 0 };
                Controls.Add(sp); sekme[i] = sp;
            }
            YerelSekmesi(sekme[0]);
            NmosSekmesi(sekme[1]);
            IletmeSekmesi(sekme[2]);
            KayitSekmesi(sekme[3]);

            // ---- Alt satır ----
            lblAltDurum = new Label { Location = new Point(16, 820), Size = new Size(570, 22), ForeColor = Metin };
            Controls.Add(lblAltDurum);
            var btnKapat = new Button { Text = Dil.T("Kapat", "Close", "Schließen"), Location = new Point(604, 814), Size = new Size(104, 32), FlatStyle = FlatStyle.System };
            btnKapat.Click += (o, e) => Close();
            Controls.Add(btnKapat);

            zamanlayici = new System.Windows.Forms.Timer { Interval = 300 };
            int tik = 0;
            zamanlayici.Tick += (o, e) => { KayitlariAl(); if (++tik % 7 == 0) DhcpYenile(false); };
            zamanlayici.Start();

            AyarlariYukle();
            FormClosing += Kapaniyor;
            // Küçük ekranlarda (ör. 1366×768) pencere ekrana sığsın: yükseklik kısalır, kaydırma çubuğu çıkar
            if (!Demo)
            {
                int bos = Screen.FromPoint(Cursor.Position).WorkingArea.Height - (Height - ClientSize.Height) - 8;
                if (bos < 856) { AutoScroll = true; AutoScrollMinSize = new Size(720, 856); ClientSize = new Size(720 + SystemInformation.VerticalScrollBarWidth, Math.Max(400, bos)); }
            }
            if (Program.Yetkisiz) AltDurum(Dil.T("Yönetici izni yok: güvenlik duvarı kuralı eklenemez, cihazların sorguları engellenebilir.", "No administrator rights: the firewall rule cannot be added, device queries may be blocked.", "Keine Administratorrechte: Firewall-Regel fehlt, Geräteanfragen können blockiert werden."), Tema.Turuncu);
        }

        void Yenidenac()
        {
            AyarlariKaydet();
            Program.Yeniden = true;
            Program.SonKonum = Location;
            BeginInvoke((Action)Close);
        }

        void AltDurum(string s, Color c) { lblAltDurum.Text = s; lblAltDurum.ForeColor = c; }

        // Kılavuz açık olan sekmenin bölümünden açılır
        string Bolum() { return new[] { "isimler", "nmos", "iletme", "kayit" }[sekmeNo]; }

        public void SekmeSec(int i)
        {
            sekmeNo = Math.Max(0, Math.Min(3, i));
            for (int k = 0; k < 4; k++)
            {
                bool sec = k == sekmeNo;
                sekme[k].Visible = sec;
                var b = sekmeDugme[k];
                b.BackColor = sec ? Mavi : Tema.Dugme; b.ForeColor = sec ? Color.White : Metin;
                b.FlatAppearance.BorderColor = sec ? Mavi : Tema.Kenar;
            }
        }

        // ---- Yerel isimler ----
        void YerelSekmesi(Panel s)
        {
            s.Controls.Add(new Label { Text = Dil.T("Yerel isimler (A kaydı)", "Local names (A records)", "Lokale Namen (A-Einträge)"), Location = new Point(12, 12), AutoSize = true, Font = new Font(Font, FontStyle.Bold) });
            var btnIce = new Button { Text = Dil.T("İçe aktar…", "Import…", "Importieren…"), Location = new Point(360, 6), Size = new Size(110, 28), FlatStyle = FlatStyle.System };
            btnIce.Click += (o, e) => CsvIce();
            var btnDis = new Button { Text = Dil.T("Dışa aktar…", "Export…", "Exportieren…"), Location = new Point(474, 6), Size = new Size(98, 28), FlatStyle = FlatStyle.System };
            btnDis.Click += (o, e) => CsvDis();
            var btnSil = new Button { Text = Dil.T("Seçileni sil", "Delete selected", "Auswahl löschen"), Location = new Point(576, 6), Size = new Size(108, 28), FlatStyle = FlatStyle.System };
            btnSil.Click += (o, e) =>
            {
                var sil = dgv.SelectedRows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && !"dhcp".Equals(r.Tag)).ToList();
                if (sil.Count == 0 && dgv.CurrentRow != null && !dgv.CurrentRow.IsNewRow && !"dhcp".Equals(dgv.CurrentRow.Tag)) sil.Add(dgv.CurrentRow);
                foreach (var r in sil) dgv.Rows.Remove(r);
                BolgeyiYenile();
            };
            s.Controls.AddRange(new Control[] { btnIce, btnDis, btnSil });
            dgv = new DataGridView
            {
                Location = new Point(12, 40), Size = new Size(672, 290), AllowUserToAddRows = true, AllowUserToResizeRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, ColumnHeadersHeight = 26, BackgroundColor = Color.White
            };
            dgv.RowTemplate.Height = 24;
            dgv.Columns.Add("ad", Dil.T("İsim", "Name", "Name")); dgv.Columns[0].Width = 230;
            dgv.Columns.Add("ip", Dil.T("IP adresi", "IP address", "IP-Adresse")); dgv.Columns[1].Width = 140;
            dgv.Columns.Add("not", Dil.T("Not", "Note", "Notiz")); dgv.Columns[2].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            dgv.CellEndEdit += (o, e) => { SatirKontrol(dgv.Rows[e.RowIndex]); BolgeyiYenile(); };
            dgv.UserDeletedRow += (o, e) => BolgeyiYenile();
            s.Controls.Add(dgv);
            chkDhcp = new CheckBox { Text = Dil.T("DHCP Server'dan gelen cihaz isimlerini de ekle (gri satırlar)", "Also add device names from DHCP Server (grey rows)", "Auch Gerätenamen vom DHCP-Server übernehmen (graue Zeilen)"), Location = new Point(12, 336), AutoSize = true, Checked = true };
            chkDhcp.CheckedChanged += (o, e) => DhcpYenile(true);
            new ToolTip().SetToolTip(chkDhcp, Dil.T("Technoscope DHCP Server (v1.3+) adres verdiği cihazların adlarını paylaşır. Elle girilen isimler önceliklidir.", "Technoscope DHCP Server (v1.3+) shares the names of devices it gives addresses to. Names entered by hand take priority.", "Der Technoscope DHCP Server (v1.3+) teilt die Namen der Geräte, denen er Adressen gibt. Manuell eingetragene Namen haben Vorrang."));
            s.Controls.Add(chkDhcp);
            s.Controls.Add(new Label
            {
                Text = Dil.T("Noktasız isimlere alan adı eklenir (kamera1 → kamera1.yayin). Bir isme birden fazla IP yazılabilir. Değişiklik hemen geçerli olur. İçe aktarma: CSV (isim;ip;not) ya da hosts dosyası.",
                             "Names without a dot get the domain (camera1 → camera1.yayin). A name may have several IPs. Changes apply immediately. Import: CSV (name;ip;note) or a hosts file.",
                             "Namen ohne Punkt erhalten die Domäne (kamera1 → kamera1.yayin). Ein Name kann mehrere IPs haben. Änderungen gelten sofort. Import: CSV (Name;IP;Notiz) oder hosts-Datei."),
                Location = new Point(12, 360), Size = new Size(672, 36), ForeColor = Gri
            });
        }

        // DHCP kira dosyasını izle (2 sn'de bir değişti mi bakılır)
        void DhcpYenile(bool zorla)
        {
            if (Demo || yukleniyor || dgv == null || (!zorla && dgv.IsCurrentCellInEditMode)) return;
            DateTime mt = DateTime.MinValue;
            try { if (File.Exists(DhcpBag.Dosya)) mt = File.GetLastWriteTimeUtc(DhcpBag.Dosya); } catch { }
            bool tazele = dhcpIsimler.Count > 0 && (DateTime.Now - dhcpOkuma).TotalSeconds > 30; // süresi dolanlar düşsün
            if (!zorla && mt == dhcpZaman && !tazele) return;
            var yeni = new List<YerelIsim>();
            if (chkDhcp.Checked && mt != DateTime.MinValue)
                try { yeni = DhcpBag.Oku(File.ReadAllText(DhcpBag.Dosya, Encoding.UTF8), Bolge.Temiz(txtAlan.Text), DateTime.UtcNow); }
                catch { return; }  // dosya o an yazılıyorsa sonra tekrar
            dhcpZaman = mt; dhcpOkuma = DateTime.Now;
            var anahtar = new HashSet<string>(yeni.Select(i => i.Ad + "|" + i.Ip));
            foreach (var i in yeni) if (!dhcpBilinen.Contains(i.Ad + "|" + i.Ip)) LogYaz("DHCP: " + i.Ad + "." + Bolge.Temiz(txtAlan.Text) + " → " + i.Ip);
            bool ayni = anahtar.SetEquals(dhcpBilinen);
            dhcpBilinen = anahtar; dhcpIsimler = yeni;
            if (ayni && !zorla) return;
            DhcpSatirlari();
            BolgeyiYenile();
        }

        void DhcpSatirlari()
        {
            foreach (var r in dgv.Rows.Cast<DataGridViewRow>().Where(r => "dhcp".Equals(r.Tag)).ToList()) dgv.Rows.Remove(r);
            var elle = new HashSet<string>(Isimler().Select(i => i.Ad.ToLowerInvariant()));
            foreach (var i in dhcpIsimler)
            {
                var r = dgv.Rows[dgv.Rows.Add(i.Ad, i.Ip, i.Not + (elle.Contains(i.Ad) ? Dil.T("  (tabloda var, kullanılmıyor)", "  (already in table, not used)", "  (bereits in Tabelle, nicht verwendet)") : ""))];
                r.Tag = "dhcp"; r.ReadOnly = true; r.DefaultCellStyle.ForeColor = Tema.Ikincil;
            }
        }

        void SatirKontrol(DataGridViewRow r)
        {
            if (r.IsNewRow || "dhcp".Equals(r.Tag)) return;
            string ad = Convert.ToString(r.Cells[0].Value), ip = Convert.ToString(r.Cells[1].Value);
            IPAddress a;
            r.ErrorText = (ad != "" && !Ag.GecerliAd(ad)) ? Dil.T("Geçersiz isim (harf, rakam, - kullanın)", "Invalid name (use letters, digits, -)", "Ungültiger Name (Buchstaben, Ziffern, -)")
                        : (ip != "" && !Ag.V4(ip, out a)) ? Dil.T("Geçersiz IP adresi", "Invalid IP address", "Ungültige IP-Adresse") : "";
            r.DefaultCellStyle.ForeColor = r.ErrorText != "" ? Kirmizi : Metin;
        }

        List<YerelIsim> Isimler()
        {
            var l = new List<YerelIsim>();
            foreach (DataGridViewRow r in dgv.Rows)
            {
                if (r.IsNewRow || "dhcp".Equals(r.Tag)) continue;
                string ad = Convert.ToString(r.Cells[0].Value).Trim(), ip = Convert.ToString(r.Cells[1].Value).Trim();
                if (ad == "" && ip == "") continue;
                l.Add(new YerelIsim { Ad = ad, Ip = ip, Not = Convert.ToString(r.Cells[2].Value) });
            }
            return l;
        }

        void IsimEkle(YerelIsim i) { var r = dgv.Rows[dgv.Rows.Add(i.Ad, i.Ip, i.Not)]; SatirKontrol(r); }

        void CsvIce()
        {
            using (var d = new OpenFileDialog { Title = Dil.T("İsim listesi aç", "Open name list", "Namensliste öffnen"), Filter = "CSV / hosts|*.csv;*.txt;hosts;*.*" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var l = Csv.Oku(File.ReadAllText(d.FileName, Encoding.UTF8));
                    var mevcut = new HashSet<string>(Isimler().Select(i => i.Ad.ToLowerInvariant() + "|" + i.Ip));
                    int n = 0;
                    foreach (var i in l) if (mevcut.Add(i.Ad.ToLowerInvariant() + "|" + i.Ip)) { IsimEkle(i); n++; }
                    BolgeyiYenile();
                    LogYaz(n + Dil.T(" isim içe aktarıldı: ", " names imported: ", " Namen importiert: ") + Path.GetFileName(d.FileName));
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        void CsvDis()
        {
            using (var d = new SaveFileDialog { Title = Dil.T("İsim listesini kaydet", "Save name list", "Namensliste speichern"), Filter = "CSV|*.csv", FileName = "DNS_" + Bolge.Temiz(txtAlan.Text) + ".csv", InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(d.FileName, Csv.Yaz(Isimler()), new UTF8Encoding(true)); LogYaz(Dil.T("Kaydedildi: ", "Saved: ", "Gespeichert: ") + d.FileName); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        // ---- NMOS ----
        void NmosSekmesi(Panel s)
        {
            s.Controls.Add(new Label { Text = Dil.T("NMOS registry (IS-04, unicast DNS-SD)", "NMOS registry (IS-04, unicast DNS-SD)", "NMOS-Registry (IS-04, Unicast-DNS-SD)"), Location = new Point(12, 12), AutoSize = true, Font = new Font(Font, FontStyle.Bold) });
            chkEski = new CheckBox { Text = Dil.T("Eski isim de: _nmos-registration._tcp", "Legacy name too: _nmos-registration._tcp", "Auch alter Name: _nmos-registration._tcp"), Location = new Point(390, 11), AutoSize = true, Checked = true };
            chkEski.CheckedChanged += (o, e) => BolgeyiYenile();
            s.Controls.Add(chkEski);
            lvReg = new ListView { View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = false, Location = new Point(12, 38), Size = new Size(672, 96) };
            foreach (var k in new[] { new { A = Dil.T("Ad", "Name", "Name"), W = 120 }, new { A = "Host", W = 120 }, new { A = "IP", W = 100 }, new { A = Dil.T("Kayıt", "Reg.", "Reg."), W = 52 },
                                      new { A = Dil.T("Sorgu", "Query", "Query"), W = 52 }, new { A = "proto", W = 52 }, new { A = "api_ver", W = 92 }, new { A = "auth", W = 42 }, new { A = "pri", W = 36 } })
                lvReg.Columns.Add(k.A, k.W);
            lvReg.SelectedIndexChanged += (o, e) => RegSecildi();
            s.Controls.Add(lvReg);

            var ipucu = new ToolTip();
            Func<string, int, int, Label> et = (t, x, y) => { var l = new Label { Text = t, Location = new Point(x, y), AutoSize = true, ForeColor = Gri, Font = new Font("Segoe UI", 8.5f) }; s.Controls.Add(l); return l; };
            et(Dil.T("Ad (örnek adı)", "Name (instance)", "Name (Instanz)"), 12, 140); tRegAd = new TextBox { Location = new Point(12, 158), Size = new Size(120, 26) };
            et("Host", 138, 140); tRegHost = new TextBox { Location = new Point(138, 158), Size = new Size(120, 26) };
            et("IP", 264, 140); tRegIp = new TextBox { Location = new Point(264, 158), Size = new Size(108, 26) };
            var btnBuPc = new Button { Text = Dil.T("Bu PC", "This PC", "Dieser PC"), Location = new Point(376, 157), Size = new Size(64, 28), FlatStyle = FlatStyle.System };
            btnBuPc.Click += (o, e) => { var a = SeciliAdres(); if (a != null) tRegIp.Text = a.ToString(); };
            ipucu.SetToolTip(btnBuPc, Dil.T("Registry bu bilgisayarda çalışıyorsa (ör. Easy-NMOS) seçili kartın adresini yazar", "Fills in the selected card's address if the registry runs on this PC (e.g. Easy-NMOS)", "Trägt die Adresse der gewählten Karte ein, wenn die Registry auf diesem PC läuft (z. B. Easy-NMOS)"));
            et(Dil.T("Kayıt port", "Reg. port", "Reg.-Port"), 446, 140); nKayitPort = new NumericUpDown { Location = new Point(446, 158), Size = new Size(70, 26), Minimum = 1, Maximum = 65535, Value = 80 };
            et(Dil.T("Sorgu port", "Query port", "Query-Port"), 522, 140); nSorguPort = new NumericUpDown { Location = new Point(522, 158), Size = new Size(70, 26), Minimum = 1, Maximum = 65535, Value = 80 };
            et("pri", 598, 140); nPri = new NumericUpDown { Location = new Point(598, 158), Size = new Size(86, 26), Minimum = 0, Maximum = 65535, Value = 10 };
            ipucu.SetToolTip(nPri, Dil.T("Küçük sayı = öncelikli. 0–99 canlı yayın, 100+ test/geliştirme (IS-04). Yedek registry'ye daha büyük sayı verin.", "Lower = preferred. 0–99 production, 100+ development (IS-04). Give the backup registry a higher number.", "Kleiner = bevorzugt. 0–99 Produktion, 100+ Entwicklung (IS-04). Backup-Registry erhält eine höhere Zahl."));
            et("api_proto", 12, 190); cProto = new ComboBox { Location = new Point(12, 208), Size = new Size(80, 26), DropDownStyle = ComboBoxStyle.DropDownList }; cProto.Items.AddRange(new object[] { "http", "https" }); cProto.SelectedIndex = 0;
            et("api_ver", 98, 190); cSurum = new ComboBox { Location = new Point(98, 208), Size = new Size(150, 26), DropDownStyle = ComboBoxStyle.DropDown }; cSurum.Items.AddRange(new object[] { "v1.3", "v1.2,v1.3", "v1.0,v1.1,v1.2,v1.3" }); cSurum.Text = "v1.3";
            chkAuth = new CheckBox { Text = "api_auth", Location = new Point(258, 210), AutoSize = true };
            var btnEkle = new Button { Text = Dil.T("+ Ekle", "+ Add", "+ Hinzufügen"), Location = new Point(352, 206), Size = new Size(104, 28), FlatStyle = FlatStyle.System };
            btnEkle.Click += (o, e) => RegKaydet(false);
            var btnGuncelle = new Button { Text = Dil.T("Güncelle", "Update", "Aktualisieren"), Location = new Point(462, 206), Size = new Size(104, 28), FlatStyle = FlatStyle.System };
            btnGuncelle.Click += (o, e) => RegKaydet(true);
            var btnRegSil = new Button { Text = Dil.T("Sil", "Delete", "Löschen"), Location = new Point(572, 206), Size = new Size(112, 28), FlatStyle = FlatStyle.System };
            btnRegSil.Click += (o, e) => { if (lvReg.SelectedIndices.Count == 0) return; regler.RemoveAt(lvReg.SelectedIndices[0]); RegListesi(); BolgeyiYenile(); };
            s.Controls.AddRange(new Control[] { tRegAd, tRegHost, tRegIp, btnBuPc, nKayitPort, nSorguPort, nPri, cProto, cSurum, chkAuth, btnEkle, btnGuncelle, btnRegSil });
            et(Dil.T("Yayınlanan kayıtlar (cihazların göreceği)", "Published records (what devices see)", "Veröffentlichte Einträge (was Geräte sehen)"), 12, 242);
            txtOnizleme = new TextBox { Location = new Point(12, 260), Size = new Size(672, 128), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Font = new Font("Consolas", 8.25f) };
            s.Controls.Add(txtOnizleme);
            RegFormu(new Registry());
        }

        void RegFormu(Registry r)
        {
            tRegAd.Text = r.Ad; tRegHost.Text = r.Host; tRegIp.Text = r.Ip;
            nKayitPort.Value = r.KayitPort; nSorguPort.Value = r.SorguPort; nPri.Value = Math.Min(65535, r.Pri);
            cProto.SelectedIndex = r.Proto == "https" ? 1 : 0; cSurum.Text = r.Surum; chkAuth.Checked = r.Auth;
        }

        void RegSecildi() { if (lvReg.SelectedIndices.Count > 0) RegFormu(regler[lvReg.SelectedIndices[0]]); }

        void RegKaydet(bool guncelle)
        {
            int sec = lvReg.SelectedIndices.Count > 0 ? lvReg.SelectedIndices[0] : -1;
            if (guncelle && sec < 0) return;
            var r = new Registry
            {
                Ad = tRegAd.Text.Trim(), Host = tRegHost.Text.Trim(), Ip = tRegIp.Text.Trim(), KayitPort = (int)nKayitPort.Value, SorguPort = (int)nSorguPort.Value,
                Pri = (int)nPri.Value, Proto = cProto.Text, Surum = cSurum.Text.Replace(" ", ""), Auth = chkAuth.Checked
            };
            IPAddress a; string hata = null;
            if (r.Ad == "" || r.Ad.IndexOf('.') >= 0 || r.Ad.IndexOf('|') >= 0 || Encoding.UTF8.GetByteCount(r.Ad) > 63) hata = Dil.T("Ad: boş olamaz, nokta içeremez (en çok 63 karakter).", "Name: must not be empty or contain dots (max. 63 characters).", "Name: nicht leer, ohne Punkte (max. 63 Zeichen).");
            else if (!Ag.GecerliAd(r.Host)) hata = Dil.T("Host: geçersiz isim.", "Host: invalid name.", "Host: ungültiger Name.");
            else if (!Ag.V4(r.Ip, out a)) hata = Dil.T("IP: geçersiz adres.", "IP: invalid address.", "IP: ungültige Adresse.");
            else if (!Regex.IsMatch(r.Surum, @"^v\d+\.\d+(,v\d+\.\d+)*$")) hata = Dil.T("api_ver ör. v1.3 ya da v1.2,v1.3 olmalı.", "api_ver must look like v1.3 or v1.2,v1.3.", "api_ver z. B. v1.3 oder v1.2,v1.3.");
            else if (regler.Where((x, i) => i != (guncelle ? sec : -1)).Any(x => x.Ad.Equals(r.Ad, StringComparison.OrdinalIgnoreCase))) hata = Dil.T("Bu ad zaten var.", "This name already exists.", "Name existiert bereits.");
            if (hata != null) { Durum(hata, Kirmizi); return; }
            if (guncelle) regler[sec] = r; else regler.Add(r);
            RegListesi();
            BolgeyiYenile();
            if (!guncelle)  // sonraki için yedek registry önerisi
            {
                var y = new Registry { Ad = "nmos-registry-" + (regler.Count + 1), Host = "nmos-registry-" + (regler.Count + 1), KayitPort = r.KayitPort, SorguPort = r.SorguPort, Pri = Math.Min(65535, r.Pri + 10), Proto = r.Proto, Surum = r.Surum, Auth = r.Auth };
                RegFormu(y);
            }
        }

        void RegListesi()
        {
            lvReg.BeginUpdate(); lvReg.Items.Clear();
            foreach (var r in regler)
                lvReg.Items.Add(new ListViewItem(new[] { r.Ad, r.Host, r.Ip, r.KayitPort.ToString(), r.SorguPort.ToString(), r.Proto, r.Surum, r.Auth ? "true" : "false", r.Pri.ToString() }));
            lvReg.EndUpdate();
        }

        // ---- İletme ----
        void IletmeSekmesi(Panel s)
        {
            s.Controls.Add(new Label { Text = Dil.T("Yerelde olmayan isimler", "Names that are not local", "Nicht lokale Namen"), Location = new Point(12, 12), AutoSize = true, Font = new Font(Font, FontStyle.Bold) });
            rbIlet = new RadioButton { Text = Dil.T("Üst DNS sunucusuna ilet:", "Forward to upstream DNS:", "An Upstream-DNS weiterleiten:"), Location = new Point(12, 46), AutoSize = true, Checked = true };
            s.Controls.Add(rbIlet);
            cmbUst = new ComboBox { Location = new Point(240, 44), Size = new Size(330, 26), DropDownStyle = ComboBoxStyle.DropDown, DropDownWidth = 420, MaxDropDownItems = 14 };
            cmbUst.SelectionChangeCommitted += (o, e) =>
            {
                var h = cmbUst.SelectedItem as HazirSunucu;
                if (h != null) BeginInvoke((Action)(() => { cmbUst.Text = h.Adres; cmbUst.SelectionStart = cmbUst.Text.Length; IletmeAyari(); }));
            };
            cmbUst.TextChanged += (o, e) => IletmeAyari();
            s.Controls.Add(cmbUst);
            btnDene = new Button { Text = Dil.T("Dene", "Test", "Testen"), Location = new Point(578, 43), Size = new Size(94, 28), FlatStyle = FlatStyle.System };
            btnDene.Click += (o, e) => UstuDene();
            s.Controls.Add(btnDene);
            lblDeneme = new Label { Location = new Point(32, 80), Size = new Size(640, 44) };
            s.Controls.Add(lblDeneme);
            rbKapali = new RadioButton { Text = Dil.T("Kapalı ağ: iletme yok, bilinmeyen isimlere hemen NXDOMAIN", "Closed network: no forwarding, unknown names get NXDOMAIN at once", "Geschlossenes Netz: keine Weiterleitung, unbekannte Namen sofort NXDOMAIN"), Location = new Point(12, 134), AutoSize = true };
            rbKapali.CheckedChanged += (o, e) => IletmeAyari();
            s.Controls.Add(rbKapali);
            s.Controls.Add(new Label
            {
                Text = Dil.T("İnternet olmayan yayın ağlarında cihazlar bilinmeyen isimler için zaman aşımı beklemez; hemen \"bulunamadı\" cevabı alır.",
                             "On broadcast networks without internet, devices do not wait for timeouts on unknown names; they get \"not found\" at once.",
                             "In Sendenetzen ohne Internet warten Geräte bei unbekannten Namen nicht auf Timeouts, sondern erhalten sofort \"nicht gefunden\"."),
                Location = new Point(32, 160), Size = new Size(640, 40), ForeColor = Gri
            });
            s.Controls.Add(new Label { Text = Dil.T("Zaman aşımı (ms)", "Timeout (ms)", "Timeout (ms)"), Location = new Point(12, 222), AutoSize = true });
            nZaman = new NumericUpDown { Location = new Point(240, 220), Size = new Size(80, 26), Minimum = 300, Maximum = 5000, Increment = 100, Value = 2000 };
            nZaman.ValueChanged += (o, e) => IletmeAyari();
            s.Controls.Add(nZaman);
            s.Controls.Add(new Label
            {
                Text = Dil.T("Cihazlarda:\n•  DNS sunucusu: bu bilgisayarın adresi (yukarıda)\n•  Arama alanı (search domain): alan adı, ör. yayin\n•  NMOS cihazlarında keşif: unicast DNS-SD (DNS-SD alan adı: alan adı)\nTek isimler (kamera1), .local ve özel ağların ters sorguları internete gönderilmez.",
                             "On the devices:\n•  DNS server: this computer's address (above)\n•  Search domain: the domain, e.g. yayin\n•  NMOS devices, discovery: unicast DNS-SD (DNS-SD domain: the domain)\nSingle names (camera1), .local and private reverse lookups are never sent to the internet.",
                             "In den Geräten:\n•  DNS-Server: Adresse dieses Computers (oben)\n•  Suchdomäne: die Domäne, z. B. yayin\n•  NMOS-Geräte, Discovery: Unicast-DNS-SD (DNS-SD-Domäne: die Domäne)\nEinzelne Namen (kamera1), .local und private Rückwärtsabfragen gehen nie ins Internet."),
                Location = new Point(12, 264), Size = new Size(672, 120), ForeColor = Gri
            });
        }

        class HazirSunucu
        {
            public string Adres, Aciklama;
            public override string ToString() { return Aciklama == null ? Adres : Adres + "   ·   " + Aciklama; }
        }

        void UstListesi()
        {
            cmbUst.Items.Clear();
            var kendi = new HashSet<string>(KendiAdresler().Select(a => a.ToString()));
            var gorulen = new HashSet<string>();
            try
            {
                foreach (var n in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up))
                    foreach (var d in n.GetIPProperties().DnsAddresses)
                        if (d.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(d) && !kendi.Contains(d.ToString()) && gorulen.Add(d.ToString()))
                            cmbUst.Items.Add(new HazirSunucu { Adres = d.ToString(), Aciklama = Dil.T("bu bilgisayarın DNS ayarı (", "this computer's DNS setting (", "DNS-Einstellung dieses Computers (") + n.Name + ")" });
            }
            catch { }
            cmbUst.Items.AddRange(new object[]
            {
                new HazirSunucu { Adres = "1.1.1.1", Aciklama = "Cloudflare" },
                new HazirSunucu { Adres = "1.0.0.1", Aciklama = Dil.T("Cloudflare, yedek", "Cloudflare, secondary", "Cloudflare, sekundär") },
                new HazirSunucu { Adres = "8.8.8.8", Aciklama = "Google" },
                new HazirSunucu { Adres = "8.8.4.4", Aciklama = Dil.T("Google, yedek", "Google, secondary", "Google, sekundär") },
                new HazirSunucu { Adres = "9.9.9.9", Aciklama = Dil.T("Quad9 (zararlı siteleri engeller)", "Quad9 (blocks malicious sites)", "Quad9 (blockiert schädliche Seiten)") },
            });
        }

        string UstAdres() { string t = cmbUst.Text.Trim(); int i = t.IndexOf(' '); return i > 0 ? t.Substring(0, i) : t; }

        void IletmeAyari()
        {
            cmbUst.Enabled = btnDene.Enabled = rbIlet.Checked;
            if (Srv != null) { Srv.Ilet = rbIlet.Checked; Srv.Ust = UstAdres(); Srv.ZamanAsimi = (int)nZaman.Value; }
        }

        async void UstuDene()
        {
            string a = UstAdres();
            if (a == "") return;
            btnDene.Enabled = false;
            lblDeneme.ForeColor = Metin; lblDeneme.Text = a + Dil.T(" deneniyor…", ": testing…", ": wird getestet…");
            int ms = (int)nZaman.Value;
            var sonuc = await Task.Run(() =>
            {
                string hata = null; byte[] en = null; double sure = double.MaxValue;
                for (int i = 0; i < 3; i++)
                {
                    var sw = Stopwatch.StartNew();
                    string h; var r = DnsSunucu.UstSor(a, DnsSunucu.SorguPaketi("example.com", DnsTip.A, 1 + i, false), ms, false, out h);
                    sw.Stop();
                    if (r != null) { if (sw.Elapsed.TotalMilliseconds < sure) { sure = sw.Elapsed.TotalMilliseconds; en = r; } }
                    else { hata = h; if (i == 0) break; }
                }
                return new object[] { en, sure, hata };
            });
            btnDene.Enabled = rbIlet.Checked;
            var cv = (byte[])sonuc[0];
            if (cv == null)
            {
                lblDeneme.ForeColor = Kirmizi;
                lblDeneme.Text = a + ": " + sonuc[2] + Dil.T(". İnternet bağlantısını ya da güvenlik duvarını (UDP 53 çıkış) kontrol edin.", ". Check the internet connection or the firewall (outgoing UDP 53).", ". Internetverbindung oder Firewall (ausgehend UDP 53) prüfen.");
                return;
            }
            lblDeneme.ForeColor = Yesil;
            lblDeneme.Text = "✓ " + a + "  ·  example.com → " + DnsOku.Ozet(cv) + "  ·  " + ((double)sonuc[1]).ToString("0.0", Dil.Kultur) + " ms";
            LogYaz(Dil.T("Deneme: ", "Test: ", "Test: ") + a + " ✓ " + ((double)sonuc[1]).ToString("0.0", Dil.Kultur) + " ms");
        }

        // ---- Sorgu kaydı ----
        void KayitSekmesi(Panel s)
        {
            s.Controls.Add(new Label { Text = Dil.T("Filtre", "Filter", "Filter"), Location = new Point(12, 13), AutoSize = true });
            txtFiltre = new TextBox { Location = new Point(70, 10), Size = new Size(280, 26) };
            txtFiltre.TextChanged += (o, e) => KayitListesi();
            s.Controls.Add(txtFiltre);
            lblKayitSay = new Label { Location = new Point(360, 13), Size = new Size(210, 22), ForeColor = Gri };
            s.Controls.Add(lblKayitSay);
            var btnTemizle = new Button { Text = Dil.T("Temizle", "Clear", "Leeren"), Location = new Point(576, 8), Size = new Size(108, 28), FlatStyle = FlatStyle.System };
            btnTemizle.Click += (o, e) => { kayitlar.Clear(); KayitListesi(); };
            s.Controls.Add(btnTemizle);
            lvKayit = new ListView { View = View.Details, FullRowSelect = true, Location = new Point(12, 42), Size = new Size(672, 346), Font = new Font("Segoe UI", 9f) };
            lvKayit.Columns.Add(Dil.T("Zaman", "Time", "Zeit"), 70);
            lvKayit.Columns.Add(Dil.T("İstemci", "Client", "Client"), 98);
            lvKayit.Columns.Add(Dil.T("Sorgu", "Query", "Abfrage"), 196);
            lvKayit.Columns.Add(Dil.T("Tip", "Type", "Typ"), 48);
            lvKayit.Columns.Add(Dil.T("Cevap", "Answer", "Antwort"), 196);
            lvKayit.Columns.Add("ms", 46);
            s.Controls.Add(lvKayit);
        }

        bool Uyar(SorguKaydi k)
        {
            string f = txtFiltre.Text.Trim();
            if (f == "") return true;
            return k.Ad.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0 || k.Istemci.Contains(f) || k.Cevap.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0 || k.Tip.Equals(f, StringComparison.OrdinalIgnoreCase);
        }

        ListViewItem Oge(SorguKaydi k)
        {
            var it = new ListViewItem(new[] { k.Zaman.ToString("HH:mm:ss"), k.Istemci + (k.Tcp ? " (TCP)" : ""), k.Ad, k.Tip, k.Cevap, k.SureMs.ToString(k.SureMs < 10 ? "0.0" : "0", Dil.Kultur) });
            it.ForeColor = k.Durum == 0 ? Yesil : k.Durum == 2 ? Tema.Turuncu : k.Durum == 3 ? Kirmizi : Metin;
            return it;
        }

        void KayitListesi()
        {
            lvKayit.BeginUpdate(); lvKayit.Items.Clear();
            var l = kayitlar.Where(Uyar).Reverse().Take(1000).Select(Oge).ToArray();
            lvKayit.Items.AddRange(l);
            lvKayit.EndUpdate();
            KayitSayaci();
        }

        void KayitSayaci() { lblKayitSay.Text = kayitlar.Count.ToString("N0", Dil.Kultur) + Dil.T(" sorgu", " queries", " Abfragen") + (txtFiltre.Text.Trim() != "" ? " · " + lvKayit.Items.Count.ToString("N0", Dil.Kultur) + Dil.T(" gösteriliyor", " shown", " angezeigt") : ""); }

        void KayitlariAl()
        {
            SorguKaydi k; var yeni = new List<SorguKaydi>();
            while (gelen.TryDequeue(out k)) yeni.Add(k);
            if (Srv != null) AltDurum(Dil.T("Sunucu çalışıyor  ·  ", "Server running  ·  ", "Server läuft  ·  ") + Srv.Sayac.ToString("N0", Dil.Kultur) + Dil.T(" sorgu cevaplandı. Kapatınca durur.", " queries answered. Stops when you close it.", " Abfragen beantwortet. Stoppt beim Schließen."), Metin);
            if (yeni.Count == 0) return;
            kayitlar.AddRange(yeni);
            if (kayitlar.Count > 5000) kayitlar.RemoveRange(0, kayitlar.Count - 5000);
            lvKayit.BeginUpdate();
            foreach (var x in yeni) if (Uyar(x)) lvKayit.Items.Insert(0, Oge(x));
            while (lvKayit.Items.Count > 1000) lvKayit.Items.RemoveAt(lvKayit.Items.Count - 1);
            lvKayit.EndUpdate();
            KayitSayaci();
        }

        // ---- Kart ----
        class KartOge
        {
            public NetworkInterface Nic;
            public override string ToString()
            {
                string durum = Nic.OperationalStatus == OperationalStatus.Up ? Dil.T("bağlı", "connected", "verbunden") : Dil.T("bağlı değil", "not connected", "nicht verbunden");
                string tur = Nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "Wi-Fi" : Dil.T("Kablolu", "Wired", "Kabel");
                return Nic.Name + "   (" + tur + ", " + durum + ")";
            }
        }

        string SeciliId() { var k = cmbKart.SelectedItem as KartOge; return k != null ? k.Nic.Id : ""; }

        void KartlariYukle(string secId)
        {
            cmbKart.Items.Clear();
            var kartlar = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel && n.Supports(NetworkInterfaceComponent.IPv4))
                .OrderBy(n => n.OperationalStatus == OperationalStatus.Up ? 0 : 1).ThenBy(n => n.Name).ToList();
            int sec = -1;
            for (int i = 0; i < kartlar.Count; i++) { cmbKart.Items.Add(new KartOge { Nic = kartlar[i] }); if (kartlar[i].Id == secId) sec = i; }
            if (sec < 0 && kartlar.Count > 0) sec = 0;
            if (sec >= 0) cmbKart.SelectedIndex = sec;
            KartBilgisi();
        }

        NetworkInterface Taze() { string id = SeciliId(); return NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n => n.Id == id); }

        static IPAddress KartAdresi(NetworkInterface n)
        {
            try { var a = n.GetIPProperties().UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork); return a == null ? null : a.Address; }
            catch { return null; }
        }

        static List<IPAddress> KendiAdresler()
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .Select(KartAdresi).Where(a => a != null).ToList();
            }
            catch { return new List<IPAddress>(); }
        }

        IPAddress SeciliAdres() { var k = Taze(); return k == null ? null : KartAdresi(k); }

        void KartBilgisi()
        {
            if (Demo) return;
            if (chkHepsi.Checked)
            {
                var adresler = KendiAdresler().Select(a => a.ToString()).ToList();
                lblKart.Text = Dil.T("Cevap verilecek adresler: ", "Will answer on: ", "Antwortet auf: ") + (adresler.Count > 0 ? string.Join(", ", adresler) : "—");
                return;
            }
            var k = Taze();
            if (k == null) { lblKart.Text = Dil.T("Ağ kartı seçin.", "Choose a network card.", "Netzwerkkarte wählen."); return; }
            var ip = KartAdresi(k);
            string durum = k.OperationalStatus == OperationalStatus.Up ? "" : Dil.T("  ·  kablo takılı değil", "  ·  cable not connected", "  ·  Kabel nicht eingesteckt");
            lblKart.Text = ip != null
                ? Dil.T("Cihazlarda DNS sunucusu olarak bu adresi yazın:  ", "Enter this address as DNS server on the devices:  ", "Diese Adresse als DNS-Server in den Geräten eintragen:  ") + ip + durum
                : Dil.T("Şu an: adres yok", "Now: no address", "Jetzt: keine Adresse") + durum;
        }

        void AlanNotu()
        {
            string a = Bolge.Temiz(txtAlan.Text);
            if (a == "" || !Ag.GecerliAd(a)) { lblAlanNot.ForeColor = Kirmizi; lblAlanNot.Text = Dil.T("Geçerli bir alan adı yazın (ör. yayin).", "Enter a valid domain (e.g. yayin).", "Gültige Domäne eingeben (z. B. yayin)."); return; }
            if (a == "local" || a.EndsWith(".local")) { lblAlanNot.ForeColor = Kirmizi; lblAlanNot.Text = Dil.T(".local mDNS'e ayrılmıştır, kullanmayın.", ".local is reserved for mDNS, do not use it.", ".local ist für mDNS reserviert.") ; return; }
            lblAlanNot.ForeColor = Tema.Ikincil;
            lblAlanNot.Text = Dil.T("ör. kamera1 → kamera1.", "e.g. camera1 → camera1.", "z. B. kamera1 → kamera1.") + a;
        }

        // ---- Kayıtları oluştur (her değişiklikte; çalışırken de) ----
        Bolge BolgeOlustur()
        {
            string alan = Ag.GecerliAd(Bolge.Temiz(txtAlan.Text)) ? txtAlan.Text : "yayin";
            return Bolge.Olustur(alan, DhcpBag.Birlestir(Isimler(), chkDhcp.Checked ? dhcpIsimler : new List<YerelIsim>(), alan), regler, chkEski.Checked);
        }

        void BolgeyiYenile()
        {
            if (yukleniyor || dgv == null || txtOnizleme == null) return;
            var z = BolgeOlustur();
            if (Srv != null) Srv.Bolge = z;
            var n = z.Hepsi.Where(k => k.Nmos).ToList();
            if (n.Count == 0) { txtOnizleme.Text = Dil.T("; Registry eklenince DNS-SD kayıtları burada görünür.", "; DNS-SD records appear here once a registry is added.", "; DNS-SD-Einträge erscheinen hier, sobald eine Registry hinzugefügt ist."); return; }
            int gen = Math.Min(48, n.Max(k => k.Ad.Length + 1));
            var sb = new StringBuilder("; DNS-SD · " + z.Alan + "   (TTL 60)\r\n");
            foreach (var k in n.Where(k => k.Tip == DnsTip.PTR)) sb.Append(k.Satir(gen)).Append("\r\n");
            foreach (var k in n.Where(k => k.Tip == DnsTip.SRV || k.Tip == DnsTip.TXT)) sb.Append(k.Satir(gen)).Append("\r\n");
            foreach (var k in n.Where(k => k.Tip == DnsTip.A)) sb.Append(k.Satir(gen)).Append("\r\n");
            txtOnizleme.Text = sb.ToString();
        }

        // ---- Başlat / durdur ----
        void Durum(string s, Color c) { lblDurum.Text = s; lblDurum.ForeColor = c; }
        void LogYaz(string s) { gelen.Enqueue(new SorguKaydi { Zaman = DateTime.Now, Istemci = "—", Ad = s, Tip = "", Cevap = "", Durum = 1 }); }

        void Kilitle(bool calisiyor)
        {
            btnYenile.Enabled = chkHepsi.Enabled = !calisiyor;
            cmbKart.Enabled = !calisiyor && !chkHepsi.Checked;
            btnBaslat.Text = calisiyor ? Dil.T("■ Durdur", "■ Stop", "■ Stopp") : Dil.T("Başlat", "Start", "Starten");
            btnBaslat.BackColor = calisiyor ? Kirmizi : Mavi;
            if (!calisiyor) AltDurum("", Metin);
        }

        void Durdur(string mesaj, Color renk)
        {
            if (Srv == null) return;
            Srv.Durdur(); Srv = null;
            KuralAyarla(false);
            Kilitle(false);
            Durum(mesaj, renk);
            LogYaz(mesaj);
        }

        async void BaslatDurdur()
        {
            if (Srv != null) { Durdur(Dil.T("Sunucu durduruldu.", "Server stopped.", "Server gestoppt."), Metin); return; }
            string alan = Bolge.Temiz(txtAlan.Text);
            if (!Ag.GecerliAd(alan)) { Durum(Dil.T("Geçerli bir alan adı yazın (ör. yayin).", "Enter a valid domain (e.g. yayin).", "Gültige Domäne eingeben (z. B. yayin)."), Kirmizi); return; }

            IPAddress adres = IPAddress.Any;
            if (!chkHepsi.Checked)
            {
                var n = Taze();
                if (n == null) { Durum(Dil.T("Bir ağ kartı seçin.", "Choose a network card.", "Bitte Netzwerkkarte wählen."), Kirmizi); return; }
                if (n.OperationalStatus != OperationalStatus.Up) { Durum(Dil.T("Kart bağlı değil. Kablo takılı mı?", "The card is not connected. Is the cable plugged in?", "Karte nicht verbunden. Ist das Kabel eingesteckt?"), Kirmizi); return; }
                adres = KartAdresi(n);
                if (adres == null) { Durum(Dil.T("Kartın IP adresi yok. Önce karta adres verin (ör. IP Setup ile).", "The card has no IP address. Give it one first (e.g. with IP Setup).", "Die Karte hat keine IP-Adresse. Zuerst eine vergeben (z. B. mit IP Setup)."), Kirmizi); return; }
            }
            string ust = UstAdres();
            if (rbIlet.Checked)
            {
                if (ust == "") { Durum(Dil.T("Üst DNS sunucusunu seçin ya da \"Kapalı ağ\"ı işaretleyin.", "Choose an upstream DNS server or select \"Closed network\".", "Upstream-DNS wählen oder \"Geschlossenes Netz\" aktivieren."), Kirmizi); SekmeSec(2); return; }
                var ep = await Task.Run(() => { string hh; return DnsSunucu.UstAdresi(ust, out hh); });
                if (ep != null && (IPAddress.IsLoopback(ep.Address) && ep.Port == 53 || KendiAdresler().Any(a => a.Equals(ep.Address)) && ep.Port == 53))
                { Durum(Dil.T("Üst DNS bu bilgisayarın kendisi olamaz (döngü olur).", "The upstream DNS cannot be this computer itself (loop).", "Upstream-DNS darf nicht dieser Computer sein (Schleife)."), Kirmizi); SekmeSec(2); return; }
            }

            btnBaslat.Enabled = false;
            try
            {
                if (!Program.Yetkisiz) await Task.Run(() => KuralAyarla(true));
                var srv = new DnsSunucu { Adres = adres, Bolge = BolgeOlustur(), Ilet = rbIlet.Checked, Ust = ust, ZamanAsimi = (int)nZaman.Value };
                srv.Log += t => LogYaz(t);
                srv.Sorgu += k => gelen.Enqueue(k);
                try { srv.Baslat(); }
                catch (SocketException ex)
                {
                    if (!Program.Yetkisiz) KuralAyarla(false);
                    Durum(Dil.T("53 numaralı port açılamadı, ayrıntı aşağıda.", "Port 53 could not be opened, details below.", "Port 53 konnte nicht geöffnet werden, Details unten."), Kirmizi);
                    string neden = await Task.Run(() => PortSahibi());
                    string msj = Dil.T("53 numaralı port kullanımda (", "Port 53 is in use (", "Port 53 ist belegt (") + ex.SocketErrorCode + ").\n\n" +
                        (neden != null ? Dil.T("Kullanan: ", "Used by: ", "Belegt von: ") + neden + "\n\n" : "") +
                        Dil.T("Muhtemel sebepler:\n•  Windows Server'da DNS Server rolü (dns.exe)\n•  Internet Bağlantı Paylaşımı / Mobil etkin nokta / Hyper-V \"Default Switch\" (SharedAccess hizmeti)\n•  Docker Desktop, WSL ya da başka bir DNS programı (Pi-hole, Acrylic, Technitium…)\n\nO programı kapatın ya da hizmeti durdurun, sonra yeniden deneyin. Ya da \"Tüm kartlar\" yerine sadece yayın ağının kartını seçin.",
                              "Likely causes:\n•  DNS Server role on Windows Server (dns.exe)\n•  Internet Connection Sharing / Mobile hotspot / Hyper-V \"Default Switch\" (SharedAccess service)\n•  Docker Desktop, WSL or another DNS program (Pi-hole, Acrylic, Technitium…)\n\nClose that program or stop the service and try again. Or choose only the broadcast network's card instead of \"all cards\".",
                              "Mögliche Ursachen:\n•  DNS-Server-Rolle unter Windows Server (dns.exe)\n•  Internetverbindungsfreigabe / Mobiler Hotspot / Hyper-V \"Default Switch\" (Dienst SharedAccess)\n•  Docker Desktop, WSL oder ein anderes DNS-Programm (Pi-hole, Acrylic, Technitium…)\n\nDas Programm schließen bzw. den Dienst stoppen und erneut versuchen. Oder statt \"alle Karten\" nur die Karte des Sendenetzes wählen.") +
                        (Program.Yetkisiz && ex.SocketErrorCode == SocketError.AccessDenied ? Dil.T("\n\nProgramı yönetici olarak çalıştırmayı da deneyin.", "\n\nAlso try running the program as administrator.", "\n\nProgramm auch als Administrator starten.") : "");
                    LogYaz(msj.Split('\n')[0] + (neden != null ? " · " + neden : ""));
                    MessageBox.Show(this, msj, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Srv = srv;
                Kilitle(true);
                string adr = adres.Equals(IPAddress.Any) ? Dil.T("tüm kartlarda", "on all cards", "auf allen Karten") : adres.ToString();
                Durum(Dil.T("✓ Çalışıyor: ", "✓ Running: ", "✓ Läuft: ") + adr + ":53  ·  " + alan + "  ·  " + (rbIlet.Checked ? Dil.T("iletme: ", "forwarding: ", "Weiterleitung: ") + ust : Dil.T("kapalı ağ", "closed network", "geschlossenes Netz")), Yesil);

                // Kendi kendine kontrol
                string hedef = adres.Equals(IPAddress.Any) ? "127.0.0.1" : adres.ToString();
                var r = await Task.Run(() => DnsSunucu.Sor(new IPEndPoint(IPAddress.Parse(hedef), 53), DnsSunucu.SorguPaketi(alan, DnsTip.SOA, 4711, false), 2000));
                if (Srv != srv) return;
                LogYaz(r != null ? Dil.T("Kontrol: sunucu cevap veriyor ✓", "Check: server is answering ✓", "Prüfung: Server antwortet ✓")
                                 : Dil.T("Kontrol: sunucu kendine cevap vermedi", "Check: server did not answer itself", "Prüfung: Server antwortet sich selbst nicht"));
            }
            finally { btnBaslat.Enabled = true; }
        }

        // 53'ü hangi program tutuyor? (netstat + tasklist)
        static string PortSahibi()
        {
            try
            {
                var sb = new StringBuilder();
                Ag.Calistir("netstat", "-ano -p UDP", sb);
                foreach (var satir in sb.ToString().Split('\n'))
                {
                    var m = Regex.Match(satir, @"^\s*UDP\s+(\S+):53\s+\S+\s+(\d+)\s*$");
                    if (!m.Success) continue;
                    string pid = m.Groups[2].Value, ad = "PID " + pid, hizmet = "";
                    var t = new StringBuilder();
                    Ag.Calistir("tasklist", "/svc /fo csv /nh /fi \"PID eq " + pid + "\"", t);
                    var p = t.ToString().Trim().Split(new[] { "\",\"" }, StringSplitOptions.None);
                    if (p.Length >= 3) { ad = p[0].Trim('"'); hizmet = p[2].Trim('"', '\r', '\n'); }
                    string acik = ad;
                    string k = (ad + " " + hizmet).ToLowerInvariant();
                    if (k.Contains("dns.exe")) acik = Dil.T("Windows DNS Server (dns.exe)", "Windows DNS Server (dns.exe)", "Windows-DNS-Server (dns.exe)");
                    else if (k.Contains("sharedaccess")) acik = Dil.T("Internet Bağlantı Paylaşımı / Mobil etkin nokta / Hyper-V Default Switch (SharedAccess)", "Internet Connection Sharing / Mobile hotspot / Hyper-V Default Switch (SharedAccess)", "Internetverbindungsfreigabe / Mobiler Hotspot / Hyper-V Default Switch (SharedAccess)");
                    else if (k.Contains("docker") || k.Contains("vpnkit")) acik = "Docker Desktop (" + ad + ")";
                    else if (hizmet != "" && hizmet != "N/A" && hizmet != "Yok") acik = ad + " (" + hizmet + ")";
                    return acik + "  ·  " + m.Groups[1].Value + ":53, PID " + pid;
                }
            }
            catch { }
            return null;
        }

        // ---- Güvenlik duvarı ----
        void KuralAyarla(bool gerekli)
        {
            if (Demo) return;
            Ag.Calistir("netsh", "advfirewall firewall delete rule name=\"" + KuralAdi + "\"", null);
            Ag.Calistir("netsh", "advfirewall firewall delete rule name=\"" + EskiKuralAdi + "\"", null);
            if (gerekli)
                foreach (var pr in new[] { "UDP", "TCP" })
                    Ag.Calistir("netsh", "advfirewall firewall add rule name=\"" + KuralAdi + "\" dir=in action=allow protocol=" + pr + " localport=53 program=\"" + Application.ExecutablePath + "\" enable=yes", null);
        }

        void Kapaniyor(object o, FormClosingEventArgs e)
        {
            if (Demo) return;
            if (Srv != null && !Program.Yeniden)
            {
                if (MessageBox.Show(this, Dil.T("DNS sunucusu çalışıyor. Durdurulup kapatılsın mı?", "The DNS server is running. Stop it and close?", "Der DNS-Server läuft. Stoppen und schließen?"),
                    Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { e.Cancel = true; return; }
                Durdur(Dil.T("Sunucu durduruldu.", "Server stopped.", "Server gestoppt."), Metin);
            }
            AyarlariKaydet();
        }

        // ---- Ayar dosyası (exe yanında DnsSunucu.ini) ----
        static string Tmz(string s) { return (s ?? "").Replace("|", "/").Replace("\r", " ").Replace("\n", " "); }

        void AyarlariYukle()
        {
            yukleniyor = true;
            var a = new Dictionary<string, string>();
            try
            {
                if (File.Exists(AyarDosyasi) && !Demo)
                    foreach (var s in File.ReadAllLines(AyarDosyasi, Encoding.UTF8))
                    {
                        var p = s.Split('|');
                        if (p.Length >= 3 && p[0] == "N") a[p[1]] = string.Join("|", p.Skip(2));
                        else if (p.Length >= 3 && p[0] == "ISIM") IsimEkle(new YerelIsim { Ad = p[1], Ip = p[2], Not = p.Length > 3 ? p[3] : "" });
                        else if (p.Length >= 10 && p[0] == "REG")
                        {
                            int kp, sp, pr;
                            int.TryParse(p[4], out kp); int.TryParse(p[5], out sp); int.TryParse(p[9], out pr);
                            regler.Add(new Registry { Ad = p[1], Host = p[2], Ip = p[3], KayitPort = kp > 0 ? kp : 80, SorguPort = sp > 0 ? sp : 80, Proto = p[6] == "https" ? "https" : "http", Surum = p[7], Auth = p[8] == "1", Pri = pr });
                        }
                    }
            }
            catch { }
            Func<string, string, string> al = (k, d) => { string v; return a.TryGetValue(k, out v) ? v : d; };
            KartlariYukle(al("kart", ""));
            chkHepsi.Checked = al("hepsi", "0") == "1";
            txtAlan.Text = al("alan", "yayin");
            chkEski.Checked = al("eski", "1") == "1";
            chkDhcp.Checked = al("dhcp", "1") == "1";
            UstListesi();
            cmbUst.Text = al("ust", "1.1.1.1");
            rbKapali.Checked = al("kapali", "0") == "1"; rbIlet.Checked = !rbKapali.Checked;
            int z; if (int.TryParse(al("zaman", "2000"), out z) && z >= 300 && z <= 5000) nZaman.Value = z;
            int sk; if (int.TryParse(al("sekme", "0"), out sk)) sekmeNo = sk;
            RegListesi();
            if (regler.Count > 0) RegFormu(new Registry { Ad = "nmos-registry-" + (regler.Count + 1), Host = "nmos-registry-" + (regler.Count + 1), Pri = regler.Max(r => r.Pri) + 10 });
            else { var ip = SeciliAdres(); if (ip != null && !Demo) tRegIp.Text = ip.ToString(); }
            yukleniyor = false;
            AlanNotu();
            IletmeAyari();
            BolgeyiYenile();
            DhcpYenile(true);
        }

        void AyarlariKaydet()
        {
            if (Demo) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AyarDosyasi));
                var l = new List<string>
                {
                    "; Technoscope DNS Server", "AYAR|dil|" + Dil.Kodlar[Dil.K], Tema.AyarSatiri(),
                    "N|kart|" + SeciliId(), "N|hepsi|" + (chkHepsi.Checked ? "1" : "0"), "N|alan|" + Tmz(Bolge.Temiz(txtAlan.Text)), "N|eski|" + (chkEski.Checked ? "1" : "0"), "N|dhcp|" + (chkDhcp.Checked ? "1" : "0"),
                    "N|ust|" + Tmz(UstAdres()), "N|kapali|" + (rbKapali.Checked ? "1" : "0"), "N|zaman|" + nZaman.Value, "N|sekme|" + sekmeNo
                };
                foreach (var i in Isimler()) l.Add("ISIM|" + Tmz(i.Ad) + "|" + Tmz(i.Ip) + "|" + Tmz(i.Not));
                foreach (var r in regler) l.Add("REG|" + Tmz(r.Ad) + "|" + Tmz(r.Host) + "|" + Tmz(r.Ip) + "|" + r.KayitPort + "|" + r.SorguPort + "|" + r.Proto + "|" + Tmz(r.Surum) + "|" + (r.Auth ? "1" : "0") + "|" + r.Pri);
                File.WriteAllLines(AyarDosyasi, l, Encoding.UTF8);
            }
            catch { }
        }

        // ---- Ekran görüntüsü için örnek veri ----
        void DemoDoldur()
        {
            yukleniyor = true;
            lblKart.Text = Dil.T("Cihazlarda DNS sunucusu olarak bu adresi yazın:  ", "Enter this address as DNS server on the devices:  ", "Diese Adresse als DNS-Server in den Geräten eintragen:  ") + "10.0.0.2";
            cmbKart.Items.Clear(); cmbKart.Items.Add("Ethernet 2   (" + Dil.T("Kablolu, bağlı", "Wired, connected", "Kabel, verbunden") + ")"); cmbKart.SelectedIndex = 0;
            txtAlan.Text = "yayin";
            dgv.Rows.Clear();
            foreach (var r in new[] { new[] { "kamera1", "10.0.0.21", "Studio A · CCU 1" }, new[] { "kamera2", "10.0.0.22", "Studio A · CCU 2" }, new[] { "kamera3", "10.0.0.23", "Steadicam" },
                                      new[] { "mixer", "10.0.0.30", Dil.T("Ses masası", "Audio console", "Audiopult") }, new[] { "intercom", "10.0.0.40", "Riedel Artist" },
                                      new[] { "multiviewer", "10.0.0.50", "MV-RACK2" }, new[] { "playout", "10.0.0.60", "REC-PLAYOUT" }, new[] { "ptp-gm", "10.0.0.3", "PTP Grandmaster" } })
                dgv.Rows.Add(r[0], r[1], r[2]);
            foreach (var r in new[] { new[] { "cam-studio-b", "10.0.0.105", "DHCP · 00:1D:C1:0A:2F:11" }, new[] { "dante-stagebox", "10.0.0.112", "DHCP · 00:1D:C1:0A:31:7C" } })
            { var x = dgv.Rows[dgv.Rows.Add(r[0], r[1], r[2])]; x.Tag = "dhcp"; x.ReadOnly = true; x.DefaultCellStyle.ForeColor = Tema.Ikincil; }
            regler.Clear();
            regler.Add(new Registry { Ad = "nmos-registry-1", Host = "nmos-registry-1", Ip = "10.0.0.5", KayitPort = 80, SorguPort = 80, Pri = 10 });
            regler.Add(new Registry { Ad = "nmos-registry-2", Host = "nmos-registry-2", Ip = "10.0.0.6", KayitPort = 80, SorguPort = 80, Pri = 20 });
            RegListesi(); RegFormu(regler[0]);
            cmbUst.Text = "1.1.1.1";
            lblDeneme.ForeColor = Yesil; lblDeneme.Text = "✓ 1.1.1.1  ·  example.com → 93.184.215.14  ·  11,8 ms";
            yukleniyor = false;
            BolgeyiYenile();
            btnBaslat.Text = Dil.T("■ Durdur", "■ Stop", "■ Stopp"); btnBaslat.BackColor = Kirmizi;
            Durum(Dil.T("✓ Çalışıyor: ", "✓ Running: ", "✓ Läuft: ") + "10.0.0.2:53  ·  yayin  ·  " + Dil.T("iletme: ", "forwarding: ", "Weiterleitung: ") + "1.1.1.1", Yesil);
            var t = DateTime.Now;
            var ornek = new[]
            {
                new SorguKaydi { Istemci = "10.0.0.112", Ad = "_nmos-register._tcp.yayin", Tip = "PTR", Cevap = "PTR nmos-registry-1._nmos-register._tcp.yayin, PTR nmos-registry-2…", SureMs = 0.2, Durum = 0 },
                new SorguKaydi { Istemci = "10.0.0.112", Ad = "nmos-registry-1.yayin", Tip = "A", Cevap = "10.0.0.5", SureMs = 0.1, Durum = 0 },
                new SorguKaydi { Istemci = "10.0.0.21", Ad = "ptp-gm.yayin", Tip = "A", Cevap = "10.0.0.3", SureMs = 0.1, Durum = 0 },
                new SorguKaydi { Istemci = "10.0.0.21", Ad = "ptp-gm.yayin", Tip = "AAAA", Cevap = "NODATA", SureMs = 0.1, Durum = 0 },
                new SorguKaydi { Istemci = "10.0.0.60", Ad = "time.windows.com", Tip = "A", Cevap = "→ 1.1.1.1: CNAME twc.trafficmanager.net, 20.101.57.9", SureMs = 14.6, Durum = 1 },
                new SorguKaydi { Istemci = "10.0.0.50", Ad = "kamera4.yayin", Tip = "A", Cevap = "NXDOMAIN", SureMs = 0.1, Durum = 2 },
                new SorguKaydi { Istemci = "10.0.0.40", Ad = "intercom.yayin", Tip = "A", Cevap = "10.0.0.40", SureMs = 0.1, Durum = 0 },
                new SorguKaydi { Istemci = "10.0.0.112", Ad = "_nmos-query._tcp.yayin", Tip = "PTR", Cevap = "PTR nmos-registry-1._nmos-query._tcp.yayin, PTR nmos-registry-2…", SureMs = 0.2, Durum = 0 },
                new SorguKaydi { Istemci = "10.0.0.30", Ad = "mixer.yayin", Tip = "A", Cevap = "10.0.0.30", SureMs = 0.1, Durum = 0 },
            };
            for (int i = 0; i < ornek.Length; i++) { ornek[i].Zaman = t.AddSeconds(-40 + i * 4); kayitlar.Add(ornek[i]); }
            KayitListesi();
            AltDurum(Dil.T("Sunucu çalışıyor  ·  ", "Server running  ·  ", "Server läuft  ·  ") + "1.284" + Dil.T(" sorgu cevaplandı. Kapatınca durur.", " queries answered. Stops when you close it.", " Abfragen beantwortet. Stoppt beim Schließen."), Metin);
        }

        public void CizimeHazirla() { ActiveControl = btnBaslat; if (dgv != null) dgv.ClearSelection(); Refresh(); Application.DoEvents(); }

        // ================= Sosyal medya ve iletişim =================
        internal static void Ac(string adres)
        {
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + adres + "\"") { UseShellExecute = true }); }
            catch { try { Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true }); } catch { } }
        }

        static Bitmap Simge(int tur)
        {
            int s = 26;
            var b = new Bitmap(s, s);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                if (tur == 0)
                {
                    using (var yol = Yuvarlak(new Rectangle(1, 5, s - 2, s - 10), 6)) g.FillPath(new SolidBrush(Color.FromArgb(255, 0, 0)), yol);
                    g.FillPolygon(Brushes.White, new[] { new PointF(10.5f, 9), new PointF(10.5f, 17), new PointF(17.5f, 13) });
                }
                else if (tur == 1)
                {
                    using (var yol = Yuvarlak(new Rectangle(1, 1, s - 2, s - 2), 7))
                    using (var fr = new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0, s), new Point(s, 0), Color.FromArgb(254, 218, 117), Color.FromArgb(150, 47, 191)))
                    {
                        fr.InterpolationColors = new System.Drawing.Drawing2D.ColorBlend
                        {
                            Colors = new[] { Color.FromArgb(254, 218, 117), Color.FromArgb(250, 126, 30), Color.FromArgb(214, 41, 118), Color.FromArgb(150, 47, 191) },
                            Positions = new[] { 0f, 0.3f, 0.6f, 1f }
                        };
                        g.FillPath(fr, yol);
                    }
                    using (var pen = new Pen(Color.White, 2f))
                    {
                        using (var yol = Yuvarlak(new Rectangle(6, 6, 14, 14), 4)) g.DrawPath(pen, yol);
                        g.DrawEllipse(pen, 9.5f, 9.5f, 7, 7);
                    }
                    g.FillEllipse(Brushes.White, 16.5f, 7.5f, 2.2f, 2.2f);
                }
                else
                {
                    g.FillEllipse(new SolidBrush(Color.FromArgb(24, 119, 242)), 1, 1, s - 2, s - 2);
                    using (var f = new Font("Arial", 15f, FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString("f", f, Brushes.White, new RectangleF(1, 3, s, s), sf);
                    }
                }
            }
            return b;
        }

        static System.Drawing.Drawing2D.GraphicsPath Yuvarlak(Rectangle r, int y)
        {
            var p = new System.Drawing.Drawing2D.GraphicsPath();
            int d = y * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        void SosyalEkle(Panel header, int x0)
        {
            var ipucu = new ToolTip();
            var liste = new[]
            {
                new { Tur = 0, Adres = YouTubeAdres, Yazi = Dil.T("YouTube'da abone ol", "Subscribe on YouTube", "Auf YouTube abonnieren") },
                new { Tur = 1, Adres = InstagramAdres, Yazi = Dil.T("Instagram'da takip et", "Follow on Instagram", "Auf Instagram folgen") },
                new { Tur = 2, Adres = FacebookAdres, Yazi = Dil.T("Facebook'ta takip et", "Follow on Facebook", "Auf Facebook folgen") },
            };
            int x = x0;
            foreach (var s in liste)
            {
                var pb = new PictureBox { Image = Simge(s.Tur), Location = new Point(x, 44), Size = new Size(26, 26), Cursor = Cursors.Hand, BackColor = Koyu };
                string adres = s.Adres;
                pb.Click += (o, e) => Ac(adres);
                ipucu.SetToolTip(pb, s.Yazi);
                header.Controls.Add(pb);
                x += 34;
            }
            var lnkMail = new LinkLabel { Text = Dil.T("İletişim", "Contact", "Kontakt"), AutoSize = true, Location = new Point(x0, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkMail.LinkClicked += (o, e) => MailAc();
            ipucu.SetToolTip(lnkMail, MailAdres);
            header.Controls.Add(lnkMail);
            var lnkGit = new LinkLabel { Text = "GitHub", AutoSize = true, Location = new Point(x0 + 54, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkGit.LinkClicked += (o, e) => Ac(GitHubAdres);
            ipucu.SetToolTip(lnkGit, Dil.T("Yeni sürümler", "New versions", "Neue Versionen"));
            header.Controls.Add(lnkGit);
            lnkGit.Left = lnkMail.Right + 4;
        }

        void MailAc()
        {
            string surum = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            string konu = Dil.T("Technoscope DNS Server – Soru / Öneri", "Technoscope DNS Server – Question / Feedback", "Technoscope DNS Server – Frage / Feedback");
            string govde = Dil.T("Merhaba,\n\n\n\n", "Hello,\n\n\n\n", "Hallo,\n\n\n\n") +
                           "---\n" + Dil.T("Program sürümü: ", "Program version: ", "Programmversion: ") + surum +
                           "\nWindows: " + Environment.OSVersion.Version;
            try { Clipboard.SetText(MailAdres); } catch { }
            Ac("mailto:" + MailAdres + "?subject=" + Uri.EscapeDataString(konu) + "&body=" + Uri.EscapeDataString(govde.Replace("\n", "\r\n")));
            AltDurum(Dil.T("Mail adresi kopyalandı: ", "Email address copied: ", "E-Mail-Adresse kopiert: ") + MailAdres, Metin);
        }
    }
}
