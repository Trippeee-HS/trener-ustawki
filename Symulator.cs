// Trener Ustawki - uproszczony symulator walki
// Uwzglednia: atak, zdrowie, boska tarcze, prowokacje, odrodzenie, jad, szal wichru.
// NIE uwzglednia efektow kart (agonie, aury, przywolania, efekty na poczatku walki) - to przyblizenie.
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace TrenerUstawki
{
    public class StronnikSym
    {
        public int Atak, Zdrowie, Pozycja, Poziom = 1;
        public string Karta;      // CardID (do agonii)
        public bool Tarcza, Prowokacja, Odrodzenie, Jad, Szal, Agonia;
        public EfektKarty Efekt;  // w symulacji: efekt w trakcie walki poznany z logow (null = brak)
        public int Licznik;       // w symulacji: smierci po naszej stronie od ostatniego wyzwolenia

        public StronnikSym Kopia()
        {
            return (StronnikSym)MemberwiseClone();
        }
    }

    public class MigawkaWalki
    {
        public int Walka;
        public int Tura;
        public string Rywal;
        public string StartGry;
        public int Wynik = -1;      // po walce: 0 wygrana, 1 remis, 2 porazka; -1 nieznany
        public string NaszBohater;  // kto walczy po naszej stronie (w duo moze to byc partner)
        public int NaszPoziom, IchPoziom, NaszeZycie, IchZycie;
        public int Ataki;           // liczba atakow w walce (do oszacowania dlugosci animacji)
        public int LimitObrazen;    // limit obrazen bohatera we wczesnych turach (0 = brak)
        public int StaraPlansza;    // przed walka: ile tur temu widzielismy plansze rywala
        public List<StronnikSym> Nasi = new List<StronnikSym>();
        public List<StronnikSym> Ich = new List<StronnikSym>();

        public int Agonie
        {
            get { return Nasi.Count(m => m.Agonia) + Ich.Count(m => m.Agonia); }
        }
    }

    // Agonie poznane z Twoich gier: kto (CardID) po smierci przywoluje jakich stronnikow
    public static class Agonie
    {
        private static readonly object Blokada = new object();
        private static Dictionary<string, List<StronnikSym>> _baza;
        private static bool _zmiany;
        private static DateTime _ostatniZapis = DateTime.MinValue;

        private static string Plik { get { return Path.Combine(Pliki.Folder, "agonie.txt"); } }

        private static void Wczytaj()
        {
            if (_baza != null) return;
            _baza = new Dictionary<string, List<StronnikSym>>(StringComparer.Ordinal);
            try
            {
                if (!File.Exists(Plik)) return;
                foreach (var l in File.ReadAllLines(Plik, Encoding.UTF8))
                {
                    var c = l.Split('\t');
                    if (c.Length < 2) continue;
                    var lista = new List<StronnikSym>();
                    foreach (var tk in c[1].Split(';'))
                    {
                        var p = tk.Split(',');
                        if (p.Length < 5) continue;
                        int a, h, poz;
                        int.TryParse(p[1], out a);
                        int.TryParse(p[2], out h);
                        int.TryParse(p[3], out poz);
                        string f = p[4];
                        lista.Add(new StronnikSym
                        {
                            Karta = p[0], Atak = a, Zdrowie = h, Poziom = Math.Max(1, poz),
                            Tarcza = f.Contains("t"), Prowokacja = f.Contains("p"), Odrodzenie = f.Contains("o"), Jad = f.Contains("j"), Szal = f.Contains("s")
                        });
                    }
                    if (lista.Count > 0) _baza[c[0]] = lista;
                }
            }
            catch (Exception ex) { Pliki.Loguj("Agonie: " + ex.Message); }
        }

        public static void Ucz(string karta, List<StronnikSym> tokeny)
        {
            lock (Blokada)
            {
                Wczytaj();
                _baza[karta] = tokeny.Take(7).ToList();
                _zmiany = true;
                if ((DateTime.Now - _ostatniZapis).TotalMinutes > 2)
                    Zapisz();
            }
        }

        public static List<StronnikSym> Dla(string karta)
        {
            if (karta == null) return null;
            lock (Blokada)
            {
                Wczytaj();
                List<StronnikSym> l;
                return _baza.TryGetValue(karta, out l) ? l : null;
            }
        }

        public static int Ile
        {
            get { lock (Blokada) { Wczytaj(); return _baza.Count; } }
        }

        public static void Zapisz()
        {
            lock (Blokada)
            {
                if (!_zmiany || _baza == null) return;
                try
                {
                    Directory.CreateDirectory(Pliki.Folder);
                    var linie = _baza.Select(kv => kv.Key + "\t" + string.Join(";", kv.Value.Select(s =>
                        s.Karta + "," + s.Atak + "," + s.Zdrowie + "," + s.Poziom + "," +
                        (s.Tarcza ? "t" : "") + (s.Prowokacja ? "p" : "") + (s.Odrodzenie ? "o" : "") + (s.Jad ? "j" : "") + (s.Szal ? "s" : "") + "-").ToArray()));
                    File.WriteAllLines(Plik, linie.ToArray(), new UTF8Encoding(true));
                    _zmiany = false;
                    _ostatniZapis = DateTime.Now;
                }
                catch (Exception ex) { Pliki.Loguj("Agonie (zapis): " + ex.Message); }
            }
        }
    }

    // Efekt stronnika w trakcie walki (np. "Pomscij", "gdy atakuje"), poznany z Twoich logow:
    // ile smierci po swojej stronie miedzy wyzwoleniami, ile ataku/zdrowia daje, czy przyzywa stronnika
    public class EfektKarty
    {
        public int N;                    // ile wyzwolen widzielismy
        public double SumaPrzerw; public int NPrzerw;
        public double SumaA, SumaH;
        public int NaSiebie;
        public double SumaWyzwolen; public int NPar;   // wyzwolenia / (walka, stronnik)
        public StronnikSym Token;

        public int Przerwa { get { return NPrzerw > 0 ? (int)Math.Round(SumaPrzerw / NPrzerw) : 0; } }
        public double A { get { return N > 0 ? SumaA / N : 0; } }
        public double H { get { return N > 0 ? SumaH / N : 0; } }
        public bool Siebie { get { return NaSiebie * 2 > N; } }
        public double NaWalke { get { return NPar > 0 ? SumaWyzwolen / NPar : 1; } }
    }

    public static class Efekty
    {
        private static readonly object Blokada = new object();
        private static Dictionary<string, EfektKarty> _baza;
        private static bool _zmiany;
        private static DateTime _ostatniZapis = DateTime.MinValue;
        private static string Plik { get { return Path.Combine(Pliki.Folder, "efekty2.txt"); } }   // 2: bez liczenia statystyk tokenow jako wzmocnien
        private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        private static void Wczytaj()
        {
            if (_baza != null) return;
            _baza = new Dictionary<string, EfektKarty>(StringComparer.Ordinal);
            try
            {
                if (!File.Exists(Plik)) return;
                foreach (var l in File.ReadAllLines(Plik, Encoding.UTF8))
                {
                    var c = l.Split('\t');
                    if (c.Length < 9) continue;
                    var e = new EfektKarty();
                    int.TryParse(c[1], out e.N);
                    double.TryParse(c[2], NumberStyles.Float, Ci, out e.SumaPrzerw);
                    int.TryParse(c[3], out e.NPrzerw);
                    double.TryParse(c[4], NumberStyles.Float, Ci, out e.SumaA);
                    double.TryParse(c[5], NumberStyles.Float, Ci, out e.SumaH);
                    int.TryParse(c[6], out e.NaSiebie);
                    double.TryParse(c[7], NumberStyles.Float, Ci, out e.SumaWyzwolen);
                    int.TryParse(c[8], out e.NPar);
                    if (c.Length >= 10 && c[9].Length > 0)
                    {
                        var p = c[9].Split(',');
                        int a, h, poz;
                        if (p.Length >= 5 && int.TryParse(p[1], out a) && int.TryParse(p[2], out h) && int.TryParse(p[3], out poz))
                            e.Token = new StronnikSym
                            {
                                Karta = p[0], Atak = a, Zdrowie = h, Poziom = Math.Max(1, poz),
                                Tarcza = p[4].Contains("t"), Prowokacja = p[4].Contains("p"), Odrodzenie = p[4].Contains("o"), Jad = p[4].Contains("j"), Szal = p[4].Contains("s")
                            };
                    }
                    _baza[c[0]] = e;
                }
            }
            catch (Exception ex) { Pliki.Loguj("Efekty: " + ex.Message); }
        }

        // przerwa: smierci po stronie zrodla od jego poprzedniego wyzwolenia w tej walce (lub od poczatku walki)
        public static void Ucz(string karta, int przerwa, int a, int h, bool naSiebie, StronnikSym token, bool nowaPara)
        {
            if (string.IsNullOrEmpty(karta)) return;
            lock (Blokada)
            {
                Wczytaj();
                EfektKarty e;
                if (!_baza.TryGetValue(karta, out e))
                    _baza[karta] = e = new EfektKarty();
                e.N++;
                if (przerwa >= 0) { e.SumaPrzerw += przerwa; e.NPrzerw++; }
                e.SumaA += a;
                e.SumaH += h;
                if (naSiebie) e.NaSiebie++;
                e.SumaWyzwolen++;
                if (nowaPara) e.NPar++;
                if (token != null) e.Token = token;
                _zmiany = true;
                if ((DateTime.Now - _ostatniZapis).TotalMinutes > 2)
                    Zapisz();
            }
        }

        // Efekt do symulacji; null, gdy za malo obserwacji
        public static EfektKarty Dla(string karta)
        {
            if (karta == null) return null;
            lock (Blokada)
            {
                Wczytaj();
                EfektKarty e;
                return _baza.TryGetValue(karta, out e) && e.N >= 3 ? e : null;
            }
        }

        public static int Ile
        {
            get { lock (Blokada) { Wczytaj(); return _baza.Count(kv => kv.Value.N >= 3); } }
        }

        public static void Zapisz()
        {
            lock (Blokada)
            {
                if (!_zmiany || _baza == null) return;
                try
                {
                    Directory.CreateDirectory(Pliki.Folder);
                    var linie = _baza.Select(kv =>
                    {
                        var e = kv.Value;
                        var t = e.Token;
                        string tok = t == null ? "" : t.Karta + "," + t.Atak + "," + t.Zdrowie + "," + t.Poziom + "," +
                            (t.Tarcza ? "t" : "") + (t.Prowokacja ? "p" : "") + (t.Odrodzenie ? "o" : "") + (t.Jad ? "j" : "") + (t.Szal ? "s" : "") + "-";
                        return kv.Key + "\t" + e.N + "\t" + e.SumaPrzerw.ToString(Ci) + "\t" + e.NPrzerw + "\t" + e.SumaA.ToString(Ci) + "\t" +
                               e.SumaH.ToString(Ci) + "\t" + e.NaSiebie + "\t" + e.SumaWyzwolen.ToString(Ci) + "\t" + e.NPar + "\t" + tok;
                    }).ToArray();
                    File.WriteAllLines(Plik, linie, new UTF8Encoding(true));
                    _zmiany = false;
                    _ostatniZapis = DateTime.Now;
                }
                catch (Exception ex) { Pliki.Loguj("Efekty (zapis): " + ex.Message); }
            }
        }
    }

    public static class Symulator
    {
        // Zwraca [wygrana, remis, porazka, eliminacja rywala, nasza eliminacja] jako ulamki
        public static double[] Licz(MigawkaWalki m, int ile)
        {
            var wynik = new int[5];
            var los = new Random(m.Walka * 7919 + m.Nasi.Count * 31 + m.Ich.Count);
            for (int i = 0; i < ile; i++)
            {
                int obrazenia;
                int r = Bitwa(m.Nasi, m.Ich, los, out obrazenia);
                wynik[r]++;
                // Obrazenia = poziom karczmy zwyciezcy + poziomy ocalalych stronnikow
                int naszeUderzenie = obrazenia + m.NaszPoziom, ichUderzenie = obrazenia + m.IchPoziom;
                if (m.LimitObrazen > 0)
                {
                    naszeUderzenie = Math.Min(naszeUderzenie, m.LimitObrazen);
                    ichUderzenie = Math.Min(ichUderzenie, m.LimitObrazen);
                }
                if (r == 0 && m.IchZycie > 0 && naszeUderzenie >= m.IchZycie) wynik[3]++;
                if (r == 2 && m.NaszeZycie > 0 && ichUderzenie >= m.NaszeZycie) wynik[4]++;
            }
            return wynik.Select(x => (double)x / ile).ToArray();
        }

        private static int Bitwa(List<StronnikSym> a, List<StronnikSym> b, Random los, out int obrazenia)
        {
            obrazenia = 0;
            var strony = new[]
            {
                a.OrderBy(x => x.Pozycja).Select(x => x.Kopia()).ToList(),
                b.OrderBy(x => x.Pozycja).Select(x => x.Kopia()).ToList()
            };
            // Efekty w trakcie walki poznane z logow
            for (int s = 0; s < 2; s++)
                foreach (var m in strony[s].ToList())
                {
                    m.Efekt = Efekty.Dla(m.Karta);
                    m.Licznik = 0;
                    // Efekty niezalezne od smierci (np. "gdy atakuje"): czesc wzmocnienia od razu na start
                    if (m.Efekt != null && m.Efekt.Przerwa <= 0)
                        Wzmocnij(m, strony[s], m.Efekt.A * Math.Min(2.0, m.Efekt.NaWalke) * 0.5, m.Efekt.H * Math.Min(2.0, m.Efekt.NaWalke) * 0.5, m.Efekt.Siebie, los);
                }
            var nastepny = new int[2];
            int tura;
            if (strony[0].Count > strony[1].Count) tura = 0;
            else if (strony[1].Count > strony[0].Count) tura = 1;
            else tura = los.Next(2);

            int kroki = 0;
            while (strony[0].Count > 0 && strony[1].Count > 0 && kroki++ < 400)
            {
                var atak = strony[tura];
                var obrona = strony[1 - tura];
                if (!atak.Any(x => x.Atak > 0))
                {
                    if (!obrona.Any(x => x.Atak > 0))
                        break;   // nikt nie moze atakowac - remis
                    tura = 1 - tura;
                    continue;
                }
                if (nastepny[tura] >= atak.Count)
                    nastepny[tura] = 0;
                int idx = nastepny[tura];
                int proby = 0;
                while (atak[idx].Atak <= 0 && proby++ < atak.Count)
                    idx = (idx + 1) % atak.Count;
                var napastnik = atak[idx];

                int ataki = napastnik.Szal ? 2 : 1;
                for (int k = 0; k < ataki; k++)
                {
                    if (obrona.Count == 0 || !atak.Contains(napastnik))
                        break;
                    var prowokacje = obrona.Where(x => x.Prowokacja).ToList();
                    var cele = prowokacje.Count > 0 ? prowokacje : obrona;
                    var cel = cele[los.Next(cele.Count)];
                    Uderz(napastnik, cel);
                    Uderz(cel, napastnik);
                    int d0 = Sprzatnij(strony[0]);
                    int d1 = Sprzatnij(strony[1]);
                    if (d0 > 0) PoSmierciach(strony[0], d0, los);
                    if (d1 > 0) PoSmierciach(strony[1], d1, los);
                }
                int poz = atak.IndexOf(napastnik);
                nastepny[tura] = poz >= 0 ? poz + 1 : idx;
                tura = 1 - tura;
            }
            bool mamy = strony[0].Count > 0, maja = strony[1].Count > 0;
            if (mamy && !maja) { obrazenia = strony[0].Sum(x => x.Poziom); return 0; }
            if (maja && !mamy) { obrazenia = strony[1].Sum(x => x.Poziom); return 2; }
            return 1;
        }

        private static void Uderz(StronnikSym z, StronnikSym w)
        {
            if (z.Atak <= 0) return;
            if (w.Tarcza)
            {
                w.Tarcza = false;
                return;
            }
            w.Zdrowie -= z.Atak;
            if (z.Jad)
                w.Zdrowie = Math.Min(w.Zdrowie, 0);
        }

        // "Pomscij" i podobne: po smierciach po swojej stronie zywi stronnicy z efektem moga sie wyzwolic
        private static void PoSmierciach(List<StronnikSym> strona, int smierci, Random los)
        {
            foreach (var m in strona.ToList())
            {
                var e = m.Efekt;
                if (e == null || e.Przerwa <= 0 || m.Zdrowie <= 0)
                    continue;
                m.Licznik += smierci;
                int limit = 3;
                while (m.Licznik >= e.Przerwa && limit-- > 0)
                {
                    m.Licznik -= e.Przerwa;
                    Wzmocnij(m, strona, e.A, e.H, e.Siebie, los);
                    if (e.Token != null && strona.Count < 7)
                    {
                        int poz = strona.IndexOf(m);
                        strona.Insert(poz >= 0 ? poz + 1 : strona.Count, e.Token.Kopia());
                    }
                }
            }
        }

        // Wzmocnienie: na siebie albo rozlozone na zywych sojusznikow
        private static void Wzmocnij(StronnikSym zrodlo, List<StronnikSym> strona, double a, double h, bool naSiebie, Random los)
        {
            if (a <= 0 && h <= 0) return;
            if (naSiebie || strona.Count == 0)
            {
                zrodlo.Atak += (int)Math.Round(a);
                zrodlo.Zdrowie += (int)Math.Round(h);
                return;
            }
            int n = strona.Count;
            int na = (int)Math.Floor(a / n), nh = (int)Math.Floor(h / n);
            foreach (var x in strona) { x.Atak += na; x.Zdrowie += nh; }
            // reszta dla losowych sojusznikow
            int ra = (int)Math.Round(a - na * n), rh = (int)Math.Round(h - nh * n);
            for (int i = 0; i < ra; i++) strona[los.Next(n)].Atak++;
            for (int i = 0; i < rh; i++) strona[los.Next(n)].Zdrowie++;
        }

        // Usuwa martwych (agonie, odrodzenie); zwraca liczbe smierci
        private static int Sprzatnij(List<StronnikSym> strona)
        {
            int smierci = 0;
            for (int i = 0; i < strona.Count; i++)
            {
                var m = strona[i];
                if (m.Zdrowie > 0) continue;
                smierci++;
                strona.RemoveAt(i);
                int wstawione = 0;
                // Agonia poznana z Twoich gier: przywolani stronnicy wchodza w miejsce martwego
                var tokeny = Agonie.Dla(m.Karta);
                if (tokeny != null)
                    foreach (var t in tokeny)
                    {
                        if (strona.Count >= 7) break;
                        strona.Insert(i + wstawione, t.Kopia());
                        wstawione++;
                    }
                if (m.Odrodzenie && strona.Count < 7)
                {
                    var n = m.Kopia();
                    n.Zdrowie = 1;
                    n.Odrodzenie = false;
                    n.Tarcza = false;
                    strona.Insert(i + wstawione, n);
                    wstawione++;
                }
                i += wstawione - 1;
            }
            return smierci;
        }
    }
}
