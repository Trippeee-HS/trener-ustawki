// Trener Ustawki - oceny z publicznych danych Firestone:
//  - przedmioty (trinkety): srednie miejsce graczy, ktorzy je wybrali,
//  - karty: o ile lepiej (nizej) koncza gracze, ktorzy zagrali dana karte - ogolnie i w danej turze.
// Uzywane przy wyborach w grze (czasoskoczna karczma, przedmioty) i do "najlepszego zakupu" w turach 1-3.
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TrenerUstawki
{
    public class OcenaPrzedmiotu
    {
        public double Srednia;   // srednie miejsce
        public int Gry;
    }

    public class OcenaKarty
    {
        public double Srednia, Inne;   // srednie miejsce z karta / bez niej
        public int Gry;
        public Dictionary<int, double[]> Tury = new Dictionary<int, double[]>();   // tura -> [srednia, inne, gry]
    }

    public static class Oceny
    {
        private const string AdresPrzedmiotow = "https://static.zerotoheroes.com/api/bgs/trinket-stats/past-seven/overview-from-hourly.gz.json";
        private const string AdresKart = "https://static.zerotoheroes.com/api/bgs/card-stats/mmr-100/past-seven/overview-from-hourly.gz.json";

        private static readonly object Blokada = new object();
        private static Dictionary<string, OcenaPrzedmiotu> _przedmioty;
        private static Dictionary<string, OcenaKarty> _karty;
        private static volatile bool _pobieranie;
        private static DateTime _ostatniePobranie = DateTime.MinValue;

        private static string PlikPrzedmiotow { get { return Path.Combine(Pliki.Folder, "oceny_przedmiotow.json"); } }
        private static string PlikKart { get { return Path.Combine(Pliki.Folder, "oceny_kart.json"); } }

        // Wolane co minute z okna: wczytuje pliki, a gdy sa starsze niz 12 h - pobiera nowe w tle
        public static void Odswiez()
        {
            if (_pobieranie)
                return;
            lock (Blokada)
            {
                if (_przedmioty == null && File.Exists(PlikPrzedmiotow))
                    WczytajPrzedmioty(Czytaj(PlikPrzedmiotow));
                if (_karty == null && File.Exists(PlikKart))
                    WczytajKarty(Czytaj(PlikKart));
            }
            bool stare = Stary(PlikPrzedmiotow) || Stary(PlikKart);
            if (!stare || (DateTime.Now - _ostatniePobranie).TotalMinutes < 30)
                return;
            _pobieranie = true;
            _ostatniePobranie = DateTime.Now;
            var w = new Thread(() =>
            {
                try
                {
                    Directory.CreateDirectory(Pliki.Folder);
                    string p = Bohaterowie.Pobierz(AdresPrzedmiotow);
                    lock (Blokada) WczytajPrzedmioty(p);
                    File.WriteAllText(PlikPrzedmiotow, p, Encoding.UTF8);
                    string k = Bohaterowie.Pobierz(AdresKart);
                    lock (Blokada) WczytajKarty(k);
                    File.WriteAllText(PlikKart, k, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Oceny (pobieranie): " + ex.Message);
                }
                finally
                {
                    _pobieranie = false;
                }
            });
            w.IsBackground = true;
            w.Start();
        }

        private static bool Stary(string plik)
        {
            return !File.Exists(plik) || (DateTime.Now - File.GetLastWriteTime(plik)).TotalHours > 12;
        }

        private static string Czytaj(string plik)
        {
            try { return File.ReadAllText(plik, Encoding.UTF8); }
            catch (Exception ex) { Pliki.Loguj("Oceny (plik): " + ex.Message); return null; }
        }

        private static double D(Dictionary<string, object> d, string k)
        {
            object o;
            if (d == null || !d.TryGetValue(k, out o) || o == null)
                return 0;
            try { return Convert.ToDouble(o, CultureInfo.InvariantCulture); }
            catch (Exception) { return 0; }
        }

        private static string S(Dictionary<string, object> d, string k)
        {
            object o;
            return d != null && d.TryGetValue(k, out o) && o != null ? o.ToString() : null;
        }

        private static object[] Lista(string json, string klucz)
        {
            if (string.IsNullOrEmpty(json))
                return null;
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 100 };
            var root = js.DeserializeObject(json) as Dictionary<string, object>;
            object l;
            return root != null && root.TryGetValue(klucz, out l) ? l as object[] : null;
        }

        private static void WczytajPrzedmioty(string json)
        {
            try
            {
                var lista = Lista(json, "trinketStats");
                if (lista == null) return;
                var wynik = new Dictionary<string, OcenaPrzedmiotu>(StringComparer.Ordinal);
                foreach (var o in lista)
                {
                    var d = o as Dictionary<string, object>;
                    string id = S(d, "trinketCardId");
                    double sr = D(d, "averagePlacement");
                    int gry = (int)D(d, "dataPoints");
                    if (id != null && sr > 0 && gry >= 50)
                        wynik[id] = new OcenaPrzedmiotu { Srednia = sr, Gry = gry };
                }
                _przedmioty = wynik;
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Oceny (przedmioty): " + ex.Message);
            }
        }

        private static void WczytajKarty(string json)
        {
            try
            {
                var lista = Lista(json, "cardStats");
                if (lista == null) return;
                var wynik = new Dictionary<string, OcenaKarty>(StringComparer.Ordinal);
                foreach (var o in lista)
                {
                    var d = o as Dictionary<string, object>;
                    string id = S(d, "cardId");
                    if (id == null) continue;
                    var k = new OcenaKarty { Srednia = D(d, "averagePlacement"), Inne = D(d, "averagePlacementOther"), Gry = (int)D(d, "totalPlayed") };
                    object tury;
                    if (d.TryGetValue("turnStats", out tury) && tury is object[])
                    {
                        foreach (var to in (object[])tury)
                        {
                            var t = to as Dictionary<string, object>;
                            if (t == null || S(t, "turn") == null) continue;
                            int nr = (int)D(t, "turn");
                            if (nr > 0)
                                k.Tury[nr] = new[] { D(t, "averagePlacement"), D(t, "averagePlacementOther"), D(t, "totalPlayed") };
                        }
                    }
                    wynik[id] = k;
                }
                _karty = wynik;
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Oceny (karty): " + ex.Message);
            }
        }

        public static OcenaPrzedmiotu Przedmiot(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            lock (Blokada)
            {
                OcenaPrzedmiotu o;
                return _przedmioty != null && _przedmioty.TryGetValue(id, out o) ? o : null;
            }
        }

        private static OcenaKarty Karta(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            lock (Blokada)
            {
                OcenaKarty k;
                if (_karty == null) return null;
                if (_karty.TryGetValue(id, out k)) return k;
                // zlota wersja "_G" -> zwykla
                if (id.EndsWith("_G", StringComparison.Ordinal) && _karty.TryGetValue(id.Substring(0, id.Length - 2), out k)) return k;
                return null;
            }
        }

        // Wplyw karty na miejsce (ujemny = gracze z ta karta koncza wyzej); null = za malo danych
        public static double? Wplyw(string id)
        {
            var k = Karta(id);
            if (k == null || k.Gry < 300 || k.Srednia <= 0 || k.Inne <= 0) return null;
            return k.Srednia - k.Inne;
        }

        // Wplyw zakupu karty w danej turze (1, 2, 3...); null = za malo danych
        public static double? WplywWTurze(string id, int tura)
        {
            var k = Karta(id);
            double[] t;
            if (k == null || !k.Tury.TryGetValue(tura, out t) || t[2] < 200 || t[0] <= 0 || t[1] <= 0) return null;
            return t[0] - t[1];
        }
    }
}
