// Trener Ustawki - historia walk i nauka symulatora na Twoich grach
// Kazda walka: migawka plansz, wynik symulatora i prawdziwy wynik. Z tego Trener liczy poprawke
// (kalibracje): w podobnych sytuacjach pokazuje, jak walki naprawde sie konczyly.
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace TrenerUstawki
{
    public class WpisWalki
    {
        public int Tura, Nasi, Ich, Agonie, Wynik;
        public double[] Sym = new double[3];
    }

    public static class Walki
    {
        private static readonly object Blokada = new object();
        private static List<WpisWalki> _wpisy;
        private static HashSet<string> _klucze;

        public static string Plik { get { return Path.Combine(Pliki.Folder, "walki.csv"); } }

        private static void Wczytaj()
        {
            if (_wpisy != null)
                return;
            _wpisy = new List<WpisWalki>();
            _klucze = new HashSet<string>();
            try
            {
                if (!File.Exists(Plik))
                    return;
                foreach (var l in File.ReadAllLines(Plik, Encoding.UTF8).Skip(1))
                {
                    var c = l.Split(';');
                    if (c.Length < 9)
                        continue;
                    _klucze.Add(c[0]);
                    var w = new WpisWalki
                    {
                        Tura = Int(c[1]), Nasi = Int(c[2]), Ich = Int(c[3]), Agonie = Int(c[4]), Wynik = Int(c[8])
                    };
                    for (int i = 0; i < 3; i++)
                        w.Sym[i] = Dbl(c[5 + i]);
                    if (w.Wynik >= 0 && w.Wynik <= 2)
                        _wpisy.Add(w);
                }
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Walki: " + ex.Message);
            }
        }

        private static int Int(string s) { int n; return int.TryParse(s, out n) ? n : -1; }
        private static double Dbl(string s) { double d; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : 0; }

        public static void Zapisz(string plikLogu, MigawkaWalki m)
        {
            if (m == null || m.Wynik < 0 || m.Nasi.Count == 0 || m.Ich.Count == 0)
                return;
            string folder = Path.GetFileName(Path.GetDirectoryName(plikLogu) ?? "");
            string klucz = (folder + "|" + m.StartGry + "|" + m.Walka).Replace(";", ",");
            lock (Blokada)
            {
                Wczytaj();
                if (_klucze.Contains(klucz))
                    return;
                var sym = Symulator.Licz(m, 1000);
                var w = new WpisWalki { Tura = m.Tura, Nasi = m.Nasi.Count, Ich = m.Ich.Count, Agonie = m.Agonie, Wynik = m.Wynik, Sym = sym };
                try
                {
                    Directory.CreateDirectory(Pliki.Folder);
                    var sb = new StringBuilder();
                    if (!File.Exists(Plik))
                        sb.AppendLine("klucz;tura;nasi;ich;agonie;sym_wygrana;sym_remis;sym_porazka;wynik");
                    sb.Append(klucz).Append(';').Append(w.Tura).Append(';').Append(w.Nasi).Append(';').Append(w.Ich).Append(';')
                      .Append(w.Agonie).Append(';')
                      .Append(sym[0].ToString("0.###", CultureInfo.InvariantCulture)).Append(';')
                      .Append(sym[1].ToString("0.###", CultureInfo.InvariantCulture)).Append(';')
                      .Append(sym[2].ToString("0.###", CultureInfo.InvariantCulture)).Append(';')
                      .Append(w.Wynik).AppendLine();
                    File.AppendAllText(Plik, sb.ToString(), new UTF8Encoding(true));
                    _klucze.Add(klucz);
                    _wpisy.Add(w);
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Walki (zapis): " + ex.Message);
                }
            }
        }

        // Grupa podobnych walk: przedzial szansy z symulatora (co 20%) i czy sa agonie
        private static int Grupa(double symWygrana, int agonie)
        {
            int przedzial = Math.Min(4, (int)(symWygrana * 5));
            return przedzial * 2 + (agonie > 0 ? 1 : 0);
        }

        // Wynik symulatora poprawiony o to, jak naprawde konczyly sie Twoje podobne walki.
        // ileWalk = ile podobnych walk wzieto pod uwage.
        public static double[] Kalibruj(double[] sym, int agonie, out int ileWalk)
        {
            ileWalk = 0;
            lock (Blokada)
            {
                Wczytaj();
                int g = Grupa(sym[0], agonie);
                var podobne = _wpisy.Where(w => Grupa(w.Sym[0], w.Agonie) == g).ToList();
                ileWalk = podobne.Count;
                if (podobne.Count == 0)
                    return sym;
                // Srednia: ile razy symulator sie mylil w tej grupie -> przesuwamy jego wynik.
                // Waga 10 dla symulatora, zeby kilka walk nie przewracalo wszystkiego.
                const double waga = 10;
                var wynik = new double[3];
                for (int i = 0; i < 3; i++)
                {
                    double naprawde = podobne.Count(w => w.Wynik == i);
                    double sredniaSym = podobne.Average(w => w.Sym[i]);
                    double poprawka = (naprawde - sredniaSym * podobne.Count) / (podobne.Count + waga);
                    wynik[i] = Math.Max(0, sym[i] + poprawka);
                }
                double suma = wynik.Sum();
                if (suma <= 0)
                    return sym;
                for (int i = 0; i < 3; i++)
                    wynik[i] /= suma;
                return wynik;
            }
        }

        // Ile walk zapisano i jak czesto najbardziej prawdopodobny wynik (po kalibracji) sie sprawdzal
        public static string Podsumowanie()
        {
            lock (Blokada)
            {
                Wczytaj();
                if (_wpisy.Count == 0)
                    return null;
                int trafione = 0;
                foreach (var w in _wpisy)
                {
                    int n;
                    var k = Kalibruj(w.Sym, w.Agonie, out n);
                    int typ = k[0] >= k[1] && k[0] >= k[2] ? 0 : k[2] >= k[1] ? 2 : 1;
                    if (typ == w.Wynik) trafione++;
                }
                return "Nauka: " + _wpisy.Count + " walk, trafność " + Math.Round(100.0 * trafione / _wpisy.Count) + "%";
            }
        }
    }
}
