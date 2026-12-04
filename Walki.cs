// Trener Ustawki - nauka symulatora na Twoich grach
// Po kazdej rundzie walk zapisujemy, jaka szanse na wygrana dal symulator i czy naprawde wygrales
// (gra zapisuje to w logu jako BACON_WON_LAST_COMBAT). Z tych par Trener dopasowuje poprawke:
// symulator bywa zbyt pewny siebie, bo nie zna efektow kart.
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace TrenerUstawki
{
    public static class Walki
    {
        private static readonly object Blokada = new object();
        private static List<KeyValuePair<double, int>> _rundy;    // (szansa z symulatora, wygrana 0/1)
        private static HashSet<string> _klucze;
        private static double _a = 0.45, _b = 0.5;                // poczatkowa poprawka (z gier, na ktorych testowalem)
        private static int _dopasowanoDla = -1;

        public static string Plik { get { return Path.Combine(Pliki.Folder, "rundy.csv"); } }

        private static void Wczytaj()
        {
            if (_rundy != null)
                return;
            _rundy = new List<KeyValuePair<double, int>>();
            _klucze = new HashSet<string>();
            try
            {
                if (!File.Exists(Plik))
                    return;
                foreach (var l in File.ReadAllLines(Plik, Encoding.UTF8).Skip(1))
                {
                    var c = l.Split(';');
                    double p;
                    int w;
                    if (c.Length < 4 || !double.TryParse(c[2], NumberStyles.Float, CultureInfo.InvariantCulture, out p) || !int.TryParse(c[3], out w))
                        continue;
                    _klucze.Add(c[0]);
                    _rundy.Add(new KeyValuePair<double, int>(p, w));
                }
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Rundy: " + ex.Message);
            }
        }

        // Srednia szansa na wygrana z symulatora dla walk tej rundy
        public static double SzansaSymulatora(List<MigawkaWalki> walki)
        {
            var p = walki.Where(m => m.Nasi.Count > 0 && m.Ich.Count > 0).Select(m => Symulator.Licz(m, 1000)[0]).ToList();
            return p.Count == 0 ? -1 : p.Average();
        }

        public static void Zapisz(string plikLogu, List<MigawkaWalki> walki, int wygrana)
        {
            if (walki == null || walki.Count == 0 || wygrana < 0)
                return;
            string folder = Path.GetFileName(Path.GetDirectoryName(plikLogu) ?? "");
            string klucz = (folder + "|" + walki[0].StartGry + "|" + walki[0].Tura).Replace(";", ",");
            lock (Blokada)
            {
                Wczytaj();
                if (_klucze.Contains(klucz))
                    return;
                double p = SzansaSymulatora(walki);
                if (p < 0)
                    return;
                try
                {
                    Directory.CreateDirectory(Pliki.Folder);
                    var sb = new StringBuilder();
                    if (!File.Exists(Plik))
                        sb.AppendLine("klucz;tura;sym_wygrana;wygrana");
                    sb.Append(klucz).Append(';').Append(walki[0].Tura).Append(';')
                      .Append(p.ToString("0.###", CultureInfo.InvariantCulture)).Append(';').Append(wygrana).AppendLine();
                    File.AppendAllText(Plik, sb.ToString(), new UTF8Encoding(true));
                    _klucze.Add(klucz);
                    _rundy.Add(new KeyValuePair<double, int>(p, wygrana));
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Rundy (zapis): " + ex.Message);
                }
            }
        }

        private static double Logit(double p)
        {
            p = Math.Min(0.97, Math.Max(0.03, p));
            return Math.Log(p / (1 - p));
        }

        private static double Sigmoida(double z)
        {
            return 1 / (1 + Math.Exp(-z));
        }

        // Dopasowanie poprawki do Twoich rund (gdy jest ich co najmniej 30)
        private static void Dopasuj()
        {
            if (_rundy.Count < 30 || _rundy.Count == _dopasowanoDla)
                return;
            _dopasowanoDla = _rundy.Count;
            double najlepszy = double.MaxValue;
            for (int ia = 2; ia <= 24; ia++)
                for (int ib = -20; ib <= 20; ib++)
                {
                    double a = ia / 20.0, b = ib / 20.0, strata = 0;
                    foreach (var r in _rundy)
                    {
                        double q = Math.Min(0.999, Math.Max(0.001, Sigmoida(a * Logit(r.Key) + b)));
                        strata -= r.Value == 1 ? Math.Log(q) : Math.Log(1 - q);
                    }
                    // lekkie przyciaganie do wartosci startowych, zeby kilka rund nie przewracalo wszystkiego
                    strata += 3 * ((a - 0.45) * (a - 0.45) + (b - 0.5) * (b - 0.5));
                    if (strata < najlepszy)
                    {
                        najlepszy = strata;
                        _a = a;
                        _b = b;
                    }
                }
        }

        // Poprawiona szansa na wygrana
        public static double Wygrana(double symulator)
        {
            lock (Blokada)
            {
                Wczytaj();
                Dopasuj();
                return Sigmoida(_a * Logit(symulator) + _b);
            }
        }

        public static string Podsumowanie()
        {
            lock (Blokada)
            {
                Wczytaj();
                if (_rundy.Count == 0)
                    return null;
                Dopasuj();
                int trafione = _rundy.Count(r => (Sigmoida(_a * Logit(r.Key) + _b) >= 0.5) == (r.Value == 1));
                return "Nauka: " + _rundy.Count + " rund, trafność " + Math.Round(100.0 * trafione / _rundy.Count) + "%";
            }
        }
    }
}
