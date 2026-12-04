// Trener Ustawki - statystyki bohaterow (publiczne dane aplikacji Firestone)
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace TrenerUstawki
{
    public class StatBohatera
    {
        public string Karta;
        public double SrednieMiejsce;
        public int Gry;
        // plemie -> wplyw na srednie miejsce (ujemny = lepiej)
        public Dictionary<string, double> WplywPlemion = new Dictionary<string, double>();
    }

    public static class Bohaterowie
    {
        private const string Adres = "https://static.zerotoheroes.com/api/bgs/hero-stats/mmr-100/last-patch/overview-from-hourly.gz.json";
        private static readonly object Blokada = new object();
        private static Dictionary<string, StatBohatera> _dane;
        private static DateTime _ostatniePobranie = DateTime.MinValue;
        private static volatile bool _pobieranie;

        public static string Aktualnosc;   // np. "dane z 2026-12-04"

        private static string Plik { get { return Path.Combine(Pliki.Folder, "bohaterowie.json"); } }

        // Numery plemion uzywane w danych Firestone (wyliczenie Race z Hearthstone)
        private static string Plemie(int nr)
        {
            switch (nr)
            {
                case 11: return "UNDEAD";
                case 14: return "MURLOC";
                case 15: return "DEMON";
                case 17: return "MECH";
                case 18: return "ELEMENTAL";
                case 20: return "BEAST";
                case 23: return "PIRATE";
                case 24: return "DRAGON";
                case 43: return "QUILBOAR";
                case 92: return "NAGA";
                case 126: return "ABERRATION";
                default: return null;
            }
        }

        // Skorki bohaterow maja wlasne CardID (np. TB_BaconShop_HERO_40_SKIN_F)
        public static string Normalizuj(string karta)
        {
            if (string.IsNullOrEmpty(karta))
                return karta;
            int i = karta.IndexOf("_SKIN_", StringComparison.Ordinal);
            return i > 0 ? karta.Substring(0, i) : karta;
        }

        public static StatBohatera Znajdz(string karta)
        {
            lock (Blokada)
            {
                if (_dane == null)
                    return null;
                StatBohatera s;
                return _dane.TryGetValue(Normalizuj(karta), out s) ? s : null;
            }
        }

        public static bool MamDane
        {
            get { lock (Blokada) { return _dane != null && _dane.Count > 0; } }
        }

        // Wczytuje z pliku, a jesli dane sa starsze niz 12 h - pobiera nowe w tle
        public static void Odswiez()
        {
            if (_pobieranie)
                return;
            if (!MamDane && File.Exists(Plik))
            {
                try { Wczytaj(File.ReadAllText(Plik, Encoding.UTF8)); }
                catch (Exception ex) { Pliki.Loguj("Bohaterowie (plik): " + ex.Message); }
            }
            bool stare = !File.Exists(Plik) || (DateTime.Now - File.GetLastWriteTime(Plik)).TotalHours > 12;
            if (!stare || (DateTime.Now - _ostatniePobranie).TotalMinutes < 30)
                return;

            _pobieranie = true;
            _ostatniePobranie = DateTime.Now;
            var w = new Thread(() =>
            {
                try
                {
                    string json = Pobierz(Adres);
                    Wczytaj(json);
                    Directory.CreateDirectory(Pliki.Folder);
                    File.WriteAllText(Plik, json, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Bohaterowie (pobieranie): " + ex.Message);
                }
                finally
                {
                    _pobieranie = false;
                }
            });
            w.IsBackground = true;
            w.Start();
        }

        public static string Pobierz(string adres, string accept = null)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var req = (HttpWebRequest)WebRequest.Create(adres);
            req.UserAgent = "TrenerUstawki";
            if (accept != null)
                req.Accept = accept;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            req.Timeout = 30000;
            using (var resp = req.GetResponse())
            using (var st = resp.GetResponseStream())
            using (var ms = new MemoryStream())
            {
                st.CopyTo(ms);
                byte[] b = ms.ToArray();
                // Plik .gz bez naglowka Content-Encoding - rozpakuj recznie
                if (b.Length > 2 && b[0] == 0x1F && b[1] == 0x8B)
                {
                    using (var gz = new GZipStream(new MemoryStream(b), CompressionMode.Decompress))
                    using (var wy = new MemoryStream())
                    {
                        gz.CopyTo(wy);
                        b = wy.ToArray();
                    }
                }
                return Encoding.UTF8.GetString(b).TrimStart('\uFEFF');
            }
        }

        private static double D(object o)
        {
            return o == null ? 0 : Convert.ToDouble(o, System.Globalization.CultureInfo.InvariantCulture);
        }

        private static void Wczytaj(string json)
        {
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 };
            var root = js.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null || !root.ContainsKey("heroStats"))
                return;
            var wynik = new Dictionary<string, StatBohatera>();
            foreach (var o in (object[])root["heroStats"])
            {
                var h = o as Dictionary<string, object>;
                if (h == null || !h.ContainsKey("heroCardId"))
                    continue;
                var s = new StatBohatera
                {
                    Karta = (string)h["heroCardId"],
                    SrednieMiejsce = h.ContainsKey("averagePosition") ? D(h["averagePosition"]) : 0,
                    Gry = h.ContainsKey("dataPoints") ? (int)D(h["dataPoints"]) : 0
                };
                object ts;
                if (h.TryGetValue("tribeStats", out ts) && ts is object[])
                {
                    foreach (var to in (object[])ts)
                    {
                        var t = to as Dictionary<string, object>;
                        if (t == null || !t.ContainsKey("tribe") || !t.ContainsKey("impactAveragePosition"))
                            continue;
                        string p = Plemie((int)D(t["tribe"]));
                        if (p != null)
                            s.WplywPlemion[p] = D(t["impactAveragePosition"]);
                    }
                }
                if (s.Gry > 0 && s.SrednieMiejsce > 0)
                    wynik[Normalizuj(s.Karta)] = s;
            }
            string data = null;
            object lu;
            if (root.TryGetValue("lastUpdateDate", out lu) && lu != null)
            {
                string sl = lu.ToString();
                data = sl.Length >= 10 ? sl.Substring(0, 10) : sl;
            }
            lock (Blokada)
            {
                _dane = wynik;
                Aktualnosc = data;
            }
        }
    }
}
