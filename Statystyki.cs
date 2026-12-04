// Trener Ustawki - strona ze statystykami z historii gier
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;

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
}
