// Trener Ustawki - strona ze statystykami z historii gier
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml;

namespace TrenerUstawki
{
    public static class Statystyki
    {
        private static readonly CultureInfo PL = new CultureInfo("pl-PL");

        private static string H(string s)
        {
            return WebUtility.HtmlEncode(s ?? "");
        }

        private static string Sr(IEnumerable<int> x)
        {
            var l = x.Where(v => v > 0).ToList();
            return l.Count == 0 ? "–" : l.Average().ToString("0.0", PL);
        }

        private static string Proc(int z, int n)
        {
            return n == 0 ? "–" : Math.Round(100.0 * z / n).ToString(PL) + "%";
        }

        private static string Pasek(double wartosc, double max, string kolor)
        {
            double w = max <= 0 ? 0 : Math.Max(2, 100.0 * wartosc / max);
            return "<div class='pasek'><div style='width:" + w.ToString("0", CultureInfo.InvariantCulture) +
                   "%;background:" + kolor + "'></div></div>";
        }

        private static int _granica = 4, _maks = 8;   // gora tabeli: top 4 z 8 (w duo: top 2 z 4)

        private static string KolorMiejsca(int m)
        {
            if (m == 1) return "#e8c04a";
            if (m <= _granica) return "#5fbf6f";
            return "#d9645a";
        }

        public static string Html(List<WpisHistorii> gry, string tytul, string link)
        {
            var sb = new StringBuilder();
            int n = gry.Count;
            bool duo = gry.Count > 0 && gry.All(g => g.Tryb == "duo");
            _granica = duo ? 2 : 4;
            _maks = duo ? 4 : 8;
            int top4 = gry.Count(g => g.Miejsce <= _granica);
            int wygrane = gry.Count(g => g.Miejsce == 1);

            sb.Append(@"<!DOCTYPE html><html lang='pl'><head><meta charset='utf-8'>
<title>Trener Ustawki – statystyki</title>
<style>
body{background:#14141c;color:#eee;font-family:Segoe UI,Arial,sans-serif;margin:0;padding:28px 36px;max-width:1000px}
h1{color:#e8c04a;margin:0 0 4px}
h2{color:#e8c04a;margin:34px 0 10px;font-size:20px}
.pod{color:#aab;margin-bottom:22px}
.kafle{display:flex;gap:14px;flex-wrap:wrap}
.kafel{background:#1f1f2b;border:1px solid #3a3a4a;border-radius:8px;padding:12px 18px;min-width:140px}
.kafel b{display:block;font-size:26px;color:#fff}
.kafel span{color:#aab;font-size:13px}
table{border-collapse:collapse;width:100%;margin-top:6px}
th{text-align:left;color:#aab;font-weight:normal;font-size:13px;border-bottom:1px solid #3a3a4a;padding:6px 8px}
td{padding:6px 8px;border-bottom:1px solid #24242f}
.pasek{background:#2a2a38;border-radius:3px;height:10px;width:160px}
.pasek div{height:10px;border-radius:3px}
.wniosek{background:#1f1f2b;border-left:4px solid #e8c04a;padding:10px 14px;margin:10px 0;border-radius:4px}
.miejsca{display:flex;align-items:flex-end;gap:4px;height:120px;margin-top:8px}
.miejsca div{width:18px;border-radius:3px 3px 0 0}
.uwaga{color:#aab;font-size:13px}
</style></head><body>");

            sb.Append("<h1>" + H(tytul) + "</h1>");
            if (!string.IsNullOrEmpty(link))
                sb.Append(link);
            sb.Append("<div class='pod'>Gier w historii: " + n + ". Ostatnia: " + H(gry.Last().Data) + "</div>");

            sb.Append("<div class='kafle'>");
            sb.Append("<div class='kafel'><b>" + Sr(gry.Select(g => g.Miejsce)) + "</b><span>średnie miejsce</span></div>");
            sb.Append("<div class='kafel'><b>" + Proc(top4, n) + "</b><span>gier w top " + _granica + "</span></div>");
            sb.Append("<div class='kafel'><b>" + wygrane + "</b><span>wygranych (1. miejsce)</span></div>");
            sb.Append("<div class='kafel'><b>" + n + "</b><span>gier</span></div>");
            sb.Append("</div>");
            if (n < 15)
                sb.Append("<p class='uwaga'>Przy mniej niż 15 grach liczby mogą być przypadkowe – wnioski nabiorą sensu z czasem.</p>");

            // Ostatnie gry - wykres miejsc (wyzszy slupek = lepsze miejsce)
            var ostatnie = gry.Skip(Math.Max(0, n - 40)).ToList();
            sb.Append("<h2>Ostatnie gry</h2><div class='uwaga'>Wyższy słupek = lepsze miejsce. Złoty = wygrana, zielony = górna połowa, czerwony = dolna połowa.</div><div class='miejsca'>");
            foreach (var g in ostatnie)
            {
                int h = (_maks + 1 - g.Miejsce) * (duo ? 28 : 14);
                sb.Append("<div title='" + H(g.Data + " – " + g.Bohater + " – miejsce " + g.Miejsce) + "' style='height:" + h +
                          "px;background:" + KolorMiejsca(g.Miejsce) + "'></div>");
            }
            sb.Append("</div>");

            // Ranking (MMR) z HDT i trend sredniego miejsca
            var ranking = Ranking.Wczytaj(duo);
            sb.Append("<h2>Ranking</h2>");
            if (ranking.Count >= 2)
            {
                sb.Append("<div class='uwaga'>Ranking po każdej grze (" + ranking.Count + " gier). Teraz: <b style='color:#fff'>" + ranking.Last().Value +
                          "</b>, zmiana od początku wykresu: " + Zmiana(ranking.Last().Value - ranking.First().Value) + ".</div>");
                sb.Append(Wykres(ranking.Select(r => (double)r.Value).ToList(),
                                 ranking.Select(r => r.Key.ToString("dd.MM HH:mm", PL)).ToList(), "#e8c04a", false, "0"));
            }
            else
                sb.Append("<div class='uwaga'>Hearthstone nie zapisuje rankingu w logach. Trener bierze go z Hearthstone Deck Trackera – " +
                          "jeśli HDT jest włączony podczas gry, wykres rankingu pojawi się tutaj po kilku grach.</div>");
            if (n >= 5)
            {
                var srednie = new List<double>();
                var podpisy = new List<string>();
                for (int i = 0; i < n; i++)
                {
                    var okno = gry.Skip(Math.Max(0, i - 9)).Take(i - Math.Max(0, i - 9) + 1).ToList();
                    srednie.Add(okno.Average(g => g.Miejsce));
                    podpisy.Add(gry[i].Data);
                }
                var pokaz = srednie.Skip(Math.Max(0, n - 60)).ToList();
                sb.Append("<div class='uwaga' style='margin-top:14px'>Średnie miejsce z ostatnich 10 gier (wyżej = lepiej).</div>");
                sb.Append(Wykres(pokaz, podpisy.Skip(Math.Max(0, n - 60)).ToList(), "#5fbf6f", true, "0.0"));
            }

            // Tempo poziomow
            sb.Append("<h2>Tempo podnoszenia poziomu</h2>");
            sb.Append("<div class='uwaga'>Średnia tura, w której doszedłeś do danego poziomu. Plan Trenera: poziom 3 w turze 5, 4 w turze 7, 5 w turze 9, 6 w turze 11.</div>");
            var dobre = gry.Where(g => g.Miejsce <= _granica).ToList();
            var slabe = gry.Where(g => g.Miejsce > _granica).ToList();
            sb.Append("<table><tr><th>Poziom</th><th>Plan</th><th>Gry w top " + _granica + "</th><th>Gry " + (_granica + 1) + "–" + _maks + "</th></tr>");
            int[] plan = { 0, 0, 2, 5, 7, 9, 11 };
            var wnioski = new List<string>();
            for (int p = 3; p <= 6; p++)
            {
                int pp = p;
                var td = dobre.Select(g => g.TuraPoziomu[pp]).Where(t => t > 0).ToList();
                var ts = slabe.Select(g => g.TuraPoziomu[pp]).Where(t => t > 0).ToList();
                sb.Append("<tr><td>" + p + "</td><td>tura " + plan[p] + "</td><td>" +
                          (td.Count > 0 ? "tura " + td.Average().ToString("0.0", PL) + " <span class='uwaga'>(" + td.Count + ")</span>" : "–") + "</td><td>" +
                          (ts.Count > 0 ? "tura " + ts.Average().ToString("0.0", PL) + " <span class='uwaga'>(" + ts.Count + ")</span>" : "–") + "</td></tr>");
                if (td.Count >= 3 && ts.Count >= 3)
                {
                    double roznica = ts.Average() - td.Average();
                    if (roznica >= 0.8)
                        wnioski.Add("W słabszych grach dochodzisz do poziomu " + p + " średnio o " + roznica.ToString("0.0", PL) +
                                    " tury później niż w dobrych. Spróbuj nie zostawać w tyle za planem.");
                    else if (roznica <= -0.8)
                        wnioski.Add("W słabszych grach dochodzisz do poziomu " + p + " średnio o " + (-roznica).ToString("0.0", PL) +
                                    " tury wcześniej niż w dobrych. Możliwe, że podnosisz poziom zbyt szybko kosztem planszy.");
                }
            }
            sb.Append("</table>");
            foreach (var w in wnioski)
                sb.Append("<div class='wniosek'>" + H(w) + "</div>");

            // Plemiona
            sb.Append("<h2>Główne plemię na końcu gry</h2>");
            sb.Append("<div class='uwaga'>Plemię, którego miałeś najwięcej na planszy na koniec gry.</div>");
            AppendTabela(sb, gry, g => OknoTrenera.Nazwa(string.IsNullOrEmpty(g.Plemie) ? null : g.Plemie), 20);

            // Bohaterowie
            sb.Append("<h2>Bohaterowie</h2>");
            AppendTabela(sb, gry, g => string.IsNullOrEmpty(g.Bohater) ? "?" : g.Bohater, 20);

            // Ostatnie 20 gier
            sb.Append("<h2>Historia (ostatnie 20)</h2><table><tr><th>Data</th><th>Bohater</th><th>Miejsce</th><th>Tura</th><th>Poziom</th><th>Plemię</th><th>Plemiona w grze</th></tr>");
            foreach (var g in gry.Skip(Math.Max(0, n - 20)).Reverse())
            {
                string wGrze = string.Join(", ", (g.PlemionaWGrze ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                                                        .Select(x => OknoTrenera.Nazwa(x)).ToArray());
                sb.Append("<tr><td>" + H(g.Data) + "</td><td>" + H(g.Bohater) + "</td><td style='color:" + KolorMiejsca(g.Miejsce) + "'><b>" + g.Miejsce +
                          "</b></td><td>" + g.Tura + "</td><td>" + g.Poziom + "</td><td>" + H(OknoTrenera.Nazwa(string.IsNullOrEmpty(g.Plemie) ? null : g.Plemie)) +
                          "</td><td class='uwaga'>" + H(wGrze) + "</td></tr>");
            }
            sb.Append("</table>");
            sb.Append("<p class='uwaga' style='margin-top:30px'>Dane: " + H(Pliki.Historia) + "</p>");
            sb.Append("</body></html>");
            return sb.ToString();
        }

        private static string Zmiana(int d)
        {
            string kolor = d > 0 ? "#5fbf6f" : d < 0 ? "#d9645a" : "#aab";
            return "<b style='color:" + kolor + "'>" + (d > 0 ? "+" : "") + d + "</b>";
        }

        // Prosty wykres liniowy SVG; odwroc = mniejsze wartosci wyzej (miejsca)
        private static string Wykres(List<double> w, List<string> podpisy, string kolor, bool odwroc, string format)
        {
            const double W = 900, Hh = 200, L = 46, P = 10, G = 12, D = 22;
            double min = w.Min(), max = w.Max();
            if (max - min < 1e-9) { min -= 1; max += 1; }
            double zapas = (max - min) * 0.08;
            min -= zapas; max += zapas;
            Func<int, double> X = i => L + (w.Count == 1 ? 0 : i * (W - L - P) / (w.Count - 1));
            Func<double, double> Y = v =>
            {
                double u = (v - min) / (max - min);
                if (odwroc) u = 1 - u;
                return G + (1 - u) * (Hh - G - D);
            };
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("<svg viewBox='0 0 " + W + " " + Hh + "' style='width:100%;max-width:900px;margin-top:6px'>");
            for (int k = 0; k <= 3; k++)
            {
                double v = min + (max - min) * k / 3.0;
                double y = Y(v);
                sb.Append("<line x1='" + L + "' x2='" + (W - P) + "' y1='" + y.ToString("0.0", ci) + "' y2='" + y.ToString("0.0", ci) +
                          "' stroke='#2a2a38'/><text x='" + (L - 6) + "' y='" + (y + 4).ToString("0.0", ci) +
                          "' fill='#8a8aa0' font-size='11' text-anchor='end'>" + v.ToString(format, PL) + "</text>");
            }
            var punkty = string.Join(" ", w.Select((v, i) => X(i).ToString("0.0", ci) + "," + Y(v).ToString("0.0", ci)).ToArray());
            sb.Append("<polyline points='" + punkty + "' fill='none' stroke='" + kolor + "' stroke-width='2.2' stroke-linejoin='round'/>");
            for (int i = 0; i < w.Count; i++)
                sb.Append("<circle cx='" + X(i).ToString("0.0", ci) + "' cy='" + Y(w[i]).ToString("0.0", ci) + "' r='3.2' fill='" + kolor +
                          "'><title>" + H(podpisy[i]) + ": " + w[i].ToString(format, PL) + "</title></circle>");
            sb.Append("<text x='" + L + "' y='" + (Hh - 5) + "' fill='#8a8aa0' font-size='11'>" + H(podpisy.First()) + "</text>");
            sb.Append("<text x='" + (W - P) + "' y='" + (Hh - 5) + "' fill='#8a8aa0' font-size='11' text-anchor='end'>" + H(podpisy.Last()) + "</text>");
            sb.Append("</svg>");
            return sb.ToString();
        }

        private static void AppendTabela(StringBuilder sb, List<WpisHistorii> gry, Func<WpisHistorii, string> klucz, int ile)
        {
            var grupy = gry.GroupBy(klucz)
                           .Select(g => new
                           {
                               Nazwa = g.Key,
                               N = g.Count(),
                               Srednie = g.Average(x => x.Miejsce),
                               Top4 = g.Count(x => x.Miejsce <= _granica),
                               Wygrane = g.Count(x => x.Miejsce == 1)
                           })
                           .OrderByDescending(g => g.N).ThenBy(g => g.Srednie)
                           .Take(ile)
                           .ToList();
            sb.Append("<table><tr><th></th><th>Gry</th><th>Średnie miejsce</th><th></th><th>Top " + _granica + "</th><th>Wygrane</th></tr>");
            foreach (var g in grupy)
            {
                // Pasek: im lepsze miejsce, tym dluzszy (8. miejsce = pusty)
                double polowa = (_maks + 1) / 2.0;
                string kolor = g.Srednie <= polowa - 1 ? "#5fbf6f" : g.Srednie <= polowa ? "#e8c04a" : "#d9645a";
                sb.Append("<tr><td>" + H(g.Nazwa) + "</td><td>" + g.N + "</td><td>" + g.Srednie.ToString("0.0", PL) +
                          "</td><td>" + Pasek(_maks - g.Srednie, _maks - 1, kolor) + "</td><td>" + Proc(g.Top4, g.N) + "</td><td>" + g.Wygrane + "</td></tr>");
            }
            sb.Append("</table>");
        }
    }

    // Ranking z historii HDT (BgsLastGames.xml trzyma tylko ostatnie gry), zapamietywany w ranking.csv
    public static class Ranking
    {
        private static string Plik { get { return Path.Combine(Pliki.Folder, "ranking.csv"); } }

        private static string PlikHdt
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HearthstoneDeckTracker", "BgsLastGames.xml"); }
        }

        // Bilans biezacej sesji (gry tego trybu bez przerwy dluzszej niz 2 h, ostatnia najwyzej 3 h temu):
        // [suma zyskow, suma strat, liczba gier]; null = brak danych z HDT
        private static DateTime _sesjaCzas = DateTime.MinValue;
        private static bool _sesjaDuo;
        private static int[] _sesja;

        public static int[] Sesja(bool duo)
        {
            if (_sesjaDuo == duo && (DateTime.Now - _sesjaCzas).TotalSeconds < 30)
                return _sesja;
            _sesjaCzas = DateTime.Now;
            _sesjaDuo = duo;
            _sesja = null;
            try
            {
                var gry = WczytajZPrzed(duo);
                if (gry.Count == 0 || (DateTime.Now - gry[gry.Count - 1].Item1).TotalHours > 3)
                    return null;
                int pierwsza = gry.Count - 1;
                while (pierwsza > 0 && (gry[pierwsza].Item1 - gry[pierwsza - 1].Item1).TotalHours < 2)
                    pierwsza--;
                // Ciag znanych rankingow (przed i po kazdej grze). HDT czasem nie zlapie rankingu po grze -
                // wtedy zmiana wychodzi z rankingu przed nastepna gra.
                var ciag = new List<int>();
                for (int i = pierwsza; i < gry.Count; i++)
                {
                    if (gry[i].Item3 > 0) ciag.Add(gry[i].Item3);
                    if (gry[i].Item2 > 0) ciag.Add(gry[i].Item2);
                }
                int zysk = 0, strata = 0;
                for (int j = 1; j < ciag.Count; j++)
                {
                    int d = ciag[j] - ciag[j - 1];
                    if (d >= 0) zysk += d; else strata -= d;
                }
                int n = gry.Count - pierwsza;
                if (ciag.Count > 0)
                    _sesja = new[] { zysk, strata, n };
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Ranking (sesja): " + ex.Message);
            }
            return _sesja;
        }

        private static List<Tuple<DateTime, int, int>> WczytajZPrzed(bool duo)
        {
            Wczytaj(duo);   // dopisuje nowe gry z HDT do ranking.csv
            var wynik = new List<Tuple<DateTime, int, int>>();
            if (!File.Exists(Plik))
                return wynik;
            foreach (var v in File.ReadAllLines(Plik, Encoding.UTF8))
            {
                var c = v.Split(';');
                DateTime d;
                int po, pr = 0;
                if (c.Length >= 3 && c[1] == (duo ? "duo" : "solo")
                    && DateTime.TryParseExact(c[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)
                    && int.TryParse(c[2], out po))
                {
                    if (c.Length >= 4) int.TryParse(c[3], out pr);
                    wynik.Add(Tuple.Create(d, po, pr));
                }
            }
            return wynik.OrderBy(t => t.Item1).ToList();
        }

        // data rozpoczecia -> (tryb, ranking po grze)
        public static List<KeyValuePair<DateTime, int>> Wczytaj(bool duo)
        {
            var wpisy = new Dictionary<string, string>(StringComparer.Ordinal);   // klucz -> "data;tryb;ranking"
            try
            {
                if (File.Exists(Plik))
                    foreach (var l in File.ReadAllLines(Plik, Encoding.UTF8))
                    {
                        var c = l.Split(';');
                        if (c.Length >= 3) wpisy[c[0]] = l;
                    }
            }
            catch (Exception ex) { Pliki.Loguj("Ranking: " + ex.Message); }

            int przed = wpisy.Count;
            bool zmienione = false;
            var stareWpisy = new Dictionary<string, string>(wpisy, StringComparer.Ordinal);
            try
            {
                if (File.Exists(PlikHdt))
                {
                    var xml = new XmlDocument();
                    using (var fs = new FileStream(PlikHdt, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        xml.Load(fs);
                    foreach (XmlElement g in xml.GetElementsByTagName("Game"))
                    {
                        if (g.GetAttribute("FriendlyGame") == "true") continue;
                        DateTime start;
                        if (!DateTime.TryParse(g.GetAttribute("StartTime"), CultureInfo.InvariantCulture, DateTimeStyles.None, out start)) continue;
                        int po, przedGra;
                        int.TryParse(g.GetAttribute("RatingAfter"), out po);
                        int.TryParse(g.GetAttribute("Rating"), out przedGra);
                        int r = po > 0 ? po : przedGra;
                        if (r <= 0) continue;
                        string tryb = g.GetAttribute("Duos") == "true" ? "duo" : "solo";
                        string klucz = start.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                        wpisy[klucz] = klucz + ";" + tryb + ";" + r + ";" + (przedGra > 0 ? przedGra.ToString() : "");
                    }
                }
            }
            catch (Exception ex) { Pliki.Loguj("Ranking (HDT): " + ex.Message); }
            foreach (var kv in wpisy)
            {
                string st;
                if (stareWpisy.TryGetValue(kv.Key, out st) && st != kv.Value) { zmienione = true; break; }
            }

            try
            {
                if (wpisy.Count != przed || zmienione || (wpisy.Count > 0 && !File.Exists(Plik)))
                    File.WriteAllLines(Plik, wpisy.Values.OrderBy(v => v, StringComparer.Ordinal).ToArray(), new UTF8Encoding(false));
            }
            catch (Exception ex) { Pliki.Loguj("Ranking (zapis): " + ex.Message); }

            var wynik = new List<KeyValuePair<DateTime, int>>();
            foreach (var v in wpisy.Values)
            {
                var c = v.Split(';');
                DateTime d;
                int r;
                if (c.Length >= 3 && c[1] == (duo ? "duo" : "solo")
                    && DateTime.TryParseExact(c[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)
                    && int.TryParse(c[2], out r))
                    wynik.Add(new KeyValuePair<DateTime, int>(d, r));
            }
            return wynik.OrderBy(k => k.Key).ToList();
        }
    }
}
