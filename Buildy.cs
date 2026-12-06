// Trener Ustawki - buildy (kompozycje) i baza kart
// Buildy: publiczne dane aplikacji Firestone (lista kompozycji z kluczowymi kartami, ocena S/A/B/C).
// Baza kart: polskie nazwy i plemiona stronnikow zbierane z logow Twoich gier.
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TrenerUstawki
{
    // ------------------------------------------------------------------
    // Baza kart z logow: CardID -> polska nazwa i plemiona

    public static class Karty
    {
        private static readonly object Blokada = new object();
        private static Dictionary<string, string[]> _karty;   // CardID -> [nazwa, plemiona, poziom]
        private static bool _zmiany;
        private static DateTime _ostatniZapis = DateTime.MinValue;

        private static string Plik { get { return Path.Combine(Pliki.Folder, "karty2.txt"); } }

        private static void Wczytaj()
        {
            if (_karty != null)
                return;
            _karty = new Dictionary<string, string[]>(StringComparer.Ordinal);
            try
            {
                if (File.Exists(Plik))
                    foreach (var l in File.ReadAllLines(Plik, Encoding.UTF8))
                    {
                        var c = l.Split('\t');
                        if (c.Length >= 3 && c[0].Length > 0)
                            _karty[c[0]] = new[] { c[1], c[2], c.Length >= 4 ? c[3] : "" };
                    }
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Karty: " + ex.Message);
            }
        }

        public static void Scal(StanGry s)
        {
            if (s == null || s.WidzianeKarty.Count == 0)
                return;
            lock (Blokada)
            {
                Wczytaj();
                foreach (var kv in s.WidzianeKarty)
                {
                    string nazwa = kv.Value.Key ?? "";
                    string plemiona = kv.Value.Value ?? "";
                    int pz;
                    string poziom = s.PoziomyKart.TryGetValue(kv.Key, out pz) ? pz.ToString() : "";
                    string[] stare;
                    if (_karty.TryGetValue(kv.Key, out stare))
                    {
                        bool lepsze = (stare[0].Length == 0 && nazwa.Length > 0) || (stare[1].Length == 0 && plemiona.Length > 0)
                                      || (stare[2].Length == 0 && poziom.Length > 0);
                        if (!lepsze)
                            continue;
                        if (nazwa.Length == 0) nazwa = stare[0];
                        if (plemiona.Length == 0) plemiona = stare[1];
                        if (poziom.Length == 0) poziom = stare[2];
                    }
                    _karty[kv.Key] = new[] { nazwa.Replace("\t", " "), plemiona, poziom };
                    _zmiany = true;
                }
                if (_zmiany && (DateTime.Now - _ostatniZapis).TotalSeconds > 30)
                    Zapisz();
            }
        }

        public static void Zapisz()
        {
            lock (Blokada)
            {
                if (!_zmiany || _karty == null)
                    return;
                try
                {
                    Directory.CreateDirectory(Pliki.Folder);
                    File.WriteAllLines(Plik, _karty.Select(k => k.Key + "\t" + k.Value[0] + "\t" + k.Value[1] + "\t" + k.Value[2]).ToArray(), new UTF8Encoding(true));
                    _zmiany = false;
                    _ostatniZapis = DateTime.Now;
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Karty (zapis): " + ex.Message);
                }
            }
        }

        // Polska nazwa karty z logow albo null
        // Zlote karty starego typu (TB_BaconUps_123) maja inny numer niz zwykle - szukamy zwyklej po nazwie
        public static string ZwyklaPoNazwie(string nazwa)
        {
            if (string.IsNullOrEmpty(nazwa))
                return null;
            lock (Blokada)
            {
                Wczytaj();
                foreach (var kv in _karty)
                    if (kv.Value[0] == nazwa && !kv.Key.StartsWith("TB_BaconUps", StringComparison.Ordinal))
                        return kv.Key;
            }
            return null;
        }

        public static string Nazwa(string karta)
        {
            lock (Blokada)
            {
                Wczytaj();
                string[] k;
                return _karty.TryGetValue(karta, out k) && k[0].Length > 0 ? k[0] : null;
            }
        }

        // Poziom karczmy karty (0 = nie wiemy)
        public static int Poziom(string karta)
        {
            lock (Blokada)
            {
                Wczytaj();
                string[] k;
                int p;
                return _karty.TryGetValue(karta, out k) && int.TryParse(k[2], out p) ? p : 0;
            }
        }

        // Plemiona karty (puste = neutralna), null = nie znamy karty
        public static string[] Plemiona(string karta)
        {
            lock (Blokada)
            {
                Wczytaj();
                string[] k;
                if (!_karty.TryGetValue(karta, out k))
                    return null;
                return k[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            }
        }
    }

    // ------------------------------------------------------------------
    // Buildy

    public class KartaBuildu
    {
        public string Id;
        public string NazwaAng;
        public string Rola;   // CORE, ADDON, CYCLE, TIMEWARP ...

        public string Nazwa { get { return Karty.Nazwa(Id) ?? NazwaAng; } }
    }

    public class Build
    {
        public string Id;
        public string NazwaAng;
        public string Ocena;        // S, A, B, C
        public string Trudnosc;     // Easy, Medium, Hard
        public string Plemie;       // z poczatku identyfikatora, np. UNDEAD; null = neutralny
        public List<KartaBuildu> Karty = new List<KartaBuildu>();
        public string KiedyWejsc;   // wskazowka "kiedy wejsc" (po angielsku)
        public string Porada;       // porada (po angielsku)

        public IEnumerable<KartaBuildu> Kluczowe { get { return Karty.Where(k => k.Rola == "CORE"); } }

        public int WagaOceny
        {
            get
            {
                switch (Ocena)
                {
                    case "S": return 0;
                    case "A": return 1;
                    case "B": return 2;
                    case "C": return 3;
                    default: return 4;
                }
            }
        }

        public string Nazwa
        {
            get
            {
                string pl;
                if (!J.EN && Buildy.PolskieNazwy.TryGetValue(Id, out pl))
                    return pl;
                if (J.EN && !string.IsNullOrEmpty(NazwaAng))
                    return NazwaAng.Replace("_", " ");
                return (Plemie != null ? OknoTrenera.Nazwa(Plemie) + " – " : "") + NazwaAng.Replace("_", " ");
            }
        }

        public string TrudnoscPl
        {
            get
            {
                switch (Trudnosc)
                {
                    case "Easy": return J.T("łatwy", "easy");
                    case "Medium": return J.T("średni", "medium");
                    case "Hard": return J.T("trudny", "hard");
                    default: return Trudnosc ?? "";
                }
            }
        }
    }

    public class Podpowiedz
    {
        public Build Build;
        public int Mam;           // ile kluczowych kart masz
        public int Wszystkich;    // ile kluczowych kart ma build
        public List<string> Brakujace = new List<string>();  // nazwy brakujacych kluczowych kart
    }

    public static class Buildy
    {
        private const string Adres = "https://static.zerotoheroes.com/hearthstone/data/battlegrounds-strategies/bgs-comps-strategies.gz.json";
        private static readonly object Blokada = new object();
        private static List<Build> _buildy;
        private static volatile bool _pobieranie;
        private static DateTime _ostatniePobranie = DateTime.MinValue;

        private static string Plik { get { return Path.Combine(Pliki.Folder, "buildy.json"); } }

        public static readonly Dictionary<string, string> PolskieNazwy = new Dictionary<string, string>
        {
            { "demon_self_damage", "Demony – samozranienie" },
            { "demon_shop_buff", "Demony – wzmacnianie karczmy" },
            { "demon_boost_shop", "Demony – wzmacnianie karczmy" },
            { "pirate_bounty", "Piraci – nagrody" },
            { "pirate_discover", "Piraci – odkrywanie" },
            { "aberration_ooze", "Aberracje – szlamy" },
            { "aberration_discard", "Aberracje – odrzucanie" },
            { "aberration_deathrattle", "Aberracje – agonia" },
            { "beast_goldrinn's_blessing", "Bestie – Błogosławieństwo Goldrinna" },
            { "beast_goldrinn", "Bestie – Goldrinn" },
            { "beast_lobster", "Bestie – homary" },
            { "beast_leviathan", "Bestie – lewiatan" },
            { "beast_beetle", "Bestie – żuki" },
            { "dragon_end_of_turn", "Smoki – koniec tury" },
            { "dragon_evoker", "Smoki – przywoływacz" },
            { "dragon_shield", "Smoki – tarcze" },
            { "dragon_spell_power", "Smoki – moc zaklęć" },
            { "dragon_kalecgos", "Smoki – Kalecgos" },
            { "elemental_bonus_keyword", "Żywiołaki – dodatkowe słowa kluczowe" },
            { "elemental_deathrattle", "Żywiołaki – agonia" },
            { "elemental_azerite", "Żywiołaki – azeryt" },
            { "elemental_tempest", "Żywiołaki – burza" },
            { "mech_divine_shield", "Mechy – boska tarcza" },
            { "mech_automaton", "Mechy – automaton" },
            { "mech_volumizer", "Mechy – wzmacniacz" },
            { "mech_apm", "Mechy – szybkie zagrania" },
            { "mech_glambot", "Mechy – Glambot" },
            { "murloc_spell", "Murloki – zaklęcia" },
            { "murloc_scam", "Murloki – oszustwo" },
            { "murloc_end_of_turn", "Murloki – koniec tury" },
            { "murloc_handbuff", "Murloki – wzmacnianie ręki" },
            { "quilboar_bonus_keyword", "Kolczozwierze – dodatkowe słowa kluczowe" },
            { "quilboar_choose_one", "Kolczozwierze – wybierz jedno" },
            { "quilboar_felboar_spam", "Kolczozwierze – spaczone dziki" },
            { "quilboar_gem_spam", "Kolczozwierze – klejnoty" },
            { "undead_attack", "Nieumarli – atak" },
            { "undead_overflow", "Nieumarli – przepełnienie" },
            { "undead_apm", "Nieumarli – szybkie zagrania" },
            { "undead_eternal_knight", "Nieumarli – wieczni rycerze" },
            { "undead_butcher", "Nieumarli – rzeźnik" },
            { "neutral_tea_set", "Neutralny – serwis do herbaty" },
        };

        public static List<Build> Wszystkie
        {
            get { lock (Blokada) { return _buildy ?? new List<Build>(); } }
        }

        public static bool MamDane
        {
            get { lock (Blokada) { return _buildy != null && _buildy.Count > 0; } }
        }

        public static void Odswiez()
        {
            if (_pobieranie)
                return;
            if (!MamDane && File.Exists(Plik))
            {
                try { Wczytaj(File.ReadAllText(Plik, Encoding.UTF8)); }
                catch (Exception ex) { Pliki.Loguj("Buildy (plik): " + ex.Message); }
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
                    string json = Bohaterowie.Pobierz(Adres);
                    Wczytaj(json);
                    Directory.CreateDirectory(Pliki.Folder);
                    File.WriteAllText(Plik, json, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Buildy (pobieranie): " + ex.Message);
                }
                finally
                {
                    _pobieranie = false;
                }
            });
            w.IsBackground = true;
            w.Start();
        }

        private static string S(Dictionary<string, object> d, string k)
        {
            object o;
            return d != null && d.TryGetValue(k, out o) && o != null ? o.ToString() : null;
        }

        private static void Wczytaj(string json)
        {
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 100 };
            var lista = js.DeserializeObject(json) as object[];
            if (lista == null)
                return;
            var wynik = new List<Build>();
            foreach (var o in lista)
            {
                var d = o as Dictionary<string, object>;
                string id = S(d, "compId");
                string nazwa = S(d, "name");
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(nazwa) || nazwa.Trim().Length == 0 || nazwa == "#N/A")
                    continue;
                var b = new Build
                {
                    Id = id,
                    NazwaAng = nazwa.Trim(),
                    Ocena = (S(d, "powerLevel") ?? "").Trim().ToUpperInvariant(),
                    Trudnosc = S(d, "difficulty"),
                    Plemie = LogParser.Plemie(id.Split('_')[0])
                };
                if (b.Plemie == "NEUTRAL") b.Plemie = null;
                object karty;
                if (d.TryGetValue("cards", out karty) && karty is object[])
                {
                    foreach (var ko in (object[])karty)
                    {
                        var k = ko as Dictionary<string, object>;
                        string kid = S(k, "cardId");
                        if (string.IsNullOrEmpty(kid) || b.Karty.Any(x => x.Id == kid && x.Rola == S(k, "status")))
                            continue;
                        b.Karty.Add(new KartaBuildu { Id = kid, NazwaAng = S(k, "name") ?? kid, Rola = S(k, "status") ?? "" });
                    }
                }
                object porady;
                if (d.TryGetValue("tips", out porady) && porady is object[])
                {
                    var p = ((object[])porady).OfType<Dictionary<string, object>>()
                                               .OrderByDescending(x => S(x, "date") ?? "")
                                               .FirstOrDefault();
                    if (p != null)
                    {
                        b.KiedyWejsc = S(p, "whenToCommit");
                        b.Porada = S(p, "tip");
                    }
                }
                if (b.Kluczowe.Any())
                    wynik.Add(b);
            }
            lock (Blokada)
            {
                _buildy = wynik;
            }
        }

        // Buildy pasujace do tej gry, od najbardziej obiecujacych
        public static List<Podpowiedz> Dopasuj(StanGry s)
        {
            var wynik = new List<Podpowiedz>();
            if (s == null)
                return wynik;
            var plemiona = new HashSet<string>(s.PlemionaWGrze);
            bool znamPlemiona = plemiona.Count >= 5;

            foreach (var b in Wszystkie)
            {
                // Pokazuj tylko buildy plemion, ktore juz wiadomo, ze sa w grze (plus neutralne)
                if (b.Plemie != null && !plemiona.Contains(b.Plemie))
                    continue;
                var kluczowe = b.Kluczowe.ToList();
                // Build odpada dopiero, gdy wiekszosc kluczowych kart jest niedostepna w tej grze.
                // (Pojedyncza karta bywa zamienna, a dane o puli karty - np. Brann - nie zawsze oznaczaja plemie.)
                if (znamPlemiona)
                {
                    int niedostepne = 0;
                    foreach (var k in kluczowe)
                    {
                        if (s.KartyWPuli.Contains(k.Id))
                            continue;
                        var pk = Karty.Plemiona(k.Id);
                        if (pk != null && pk.Length > 0 && !pk.Any(p => plemiona.Contains(p)))
                            niedostepne++;
                    }
                    if (niedostepne * 2 > kluczowe.Count)
                        continue;
                }
                var pod = new Podpowiedz { Build = b, Wszystkich = kluczowe.Count };
                foreach (var k in kluczowe)
                {
                    if (s.MojeKarty.Contains(k.Id))
                        pod.Mam++;
                    else
                        pod.Brakujace.Add(k.Nazwa);
                }
                wynik.Add(pod);
            }
            return wynik.OrderByDescending(p => p.Mam)
                        .ThenBy(p => p.Build.WagaOceny)
                        .ThenBy(p => p.Build.Nazwa, StringComparer.CurrentCulture)
                        .ToList();
        }

        // Strona z poradnikiem wszystkich buildow
        public static string Html(StanGry s)
        {
            var sb = new StringBuilder();
            sb.Append(@"<!DOCTYPE html><html lang='pl'><head><meta charset='utf-8'><title>Trener Ustawki – buildy</title>
<style>
body{background:#14141c;color:#eee;font-family:Segoe UI,Arial,sans-serif;margin:0;padding:28px 36px;max-width:1100px}
h1{color:#e8c04a;margin:0 0 4px} h2{color:#e8c04a;margin:30px 0 8px;font-size:20px}
.pod{color:#aab;margin-bottom:18px}
.build{background:#1f1f2b;border:1px solid #3a3a4a;border-radius:8px;padding:12px 16px;margin:10px 0}
.build.gra{border-color:#5fbf6f}
.tytul{font-size:17px;font-weight:bold}
.ocena{display:inline-block;min-width:22px;text-align:center;border-radius:4px;padding:1px 6px;margin-right:8px;color:#111;font-weight:bold}
.S{background:#ff8f5a}.A{background:#e8c04a}.B{background:#8fd18f}.C{background:#8fb6d1}
.karty{margin-top:6px;line-height:1.7}
.k{display:inline-block;position:relative;background:#2a2a38;border-radius:4px;padding:0 7px;margin:0 4px 4px 0;font-size:14px;cursor:help}
.k img{display:none;position:absolute;left:0;top:24px;width:200px;z-index:10;filter:drop-shadow(0 4px 10px #000)}
.k:hover img{display:block}
.k.core{background:#4a3d15;border:1px solid #e8c04a}
.k.mam{background:#1e4a26;border:1px solid #5fbf6f}
.rola{color:#aab;font-size:13px;margin-right:6px}
.porada{color:#ccd;margin-top:8px;font-size:14px}
.uwaga{color:#aab;font-size:13px}
</style></head><body>");
            sb.Append("<h1>Buildy – poradnik</h1>");
            sb.Append("<div class='pod'>Ocena S/A/B/C i lista kart: Firestone (aktualny patch). Złote ramki to karty kluczowe, zielone – te, które masz teraz w grze. " +
                      "Najedź na kartę, żeby zobaczyć, jak wygląda.</div>");

            var wGrze = s != null && s.PlemionaWGrze.Count >= 4 ? Dopasuj(s).Select(p => p.Build.Id).ToList() : new List<string>();
            if (wGrze.Count > 0)
                sb.Append("<p>Zielona ramka buildu = pasuje do plemion w Twojej obecnej grze: " +
                          WebUtility.HtmlEncode(string.Join(", ", s.PlemionaWGrze.Select(x => OknoTrenera.Nazwa(x)).ToArray())) + ".</p>");

            var grupy = Wszystkie.GroupBy(b => b.Plemie ?? "")
                                 .OrderBy(g => OknoTrenera.Nazwa(g.Key == "" ? null : g.Key), StringComparer.CurrentCulture);
            foreach (var g in grupy)
            {
                sb.Append("<h2>" + WebUtility.HtmlEncode(g.Key == "" ? "Neutralne" : OknoTrenera.Nazwa(g.Key)) + "</h2>");
                foreach (var b in g.OrderBy(x => x.WagaOceny))
                {
                    sb.Append("<div class='build" + (wGrze.Contains(b.Id) ? " gra" : "") + "'>");
                    sb.Append("<div class='tytul'><span class='ocena " + WebUtility.HtmlEncode(b.Ocena) + "'>" + WebUtility.HtmlEncode(b.Ocena) + "</span>" +
                              WebUtility.HtmlEncode(b.Nazwa) + " <span class='uwaga'>(" + WebUtility.HtmlEncode(b.TrudnoscPl) + ")</span></div>");
                    foreach (var rola in new[] { "CORE", "ADDON", "CYCLE", "TIMEWARP" })
                    {
                        var karty = b.Karty.Where(k => k.Rola == rola || (rola == "ADDON" && k.Rola == "REWARD")).ToList();
                        if (karty.Count == 0) continue;
                        string nazwaRoli = rola == "CORE" ? "Kluczowe:" : rola == "ADDON" ? "Dodatki:" : rola == "CYCLE" ? "Do przewijania:" : "Timewarped:";
                        sb.Append("<div class='karty'><span class='rola'>" + nazwaRoli + "</span>");
                        foreach (var k in karty)
                        {
                            bool mam = s != null && s.MojeKarty.Contains(k.Id);
                            sb.Append("<span class='k" + (rola == "CORE" ? " core" : "") + (mam ? " mam" : "") + "' title='" +
                                      WebUtility.HtmlEncode(k.NazwaAng) + "'>" + WebUtility.HtmlEncode(k.Nazwa) +
                                      "<img loading='lazy' src='https://art.hearthstonejson.com/v1/bgs/latest/plPL/256x/" +
                                      WebUtility.HtmlEncode(k.Id) + ".png' alt=''></span>");
                        }
                        sb.Append("</div>");
                    }
                    if (!string.IsNullOrEmpty(b.KiedyWejsc))
                        sb.Append("<div class='porada'><b>Kiedy wejść (ang.):</b> " + WebUtility.HtmlEncode(b.KiedyWejsc) + "</div>");
                    if (!string.IsNullOrEmpty(b.Porada))
                        sb.Append("<div class='porada'><b>Porada (ang.):</b> " + WebUtility.HtmlEncode(b.Porada) + "</div>");
                    sb.Append("</div>");
                }
            }
            sb.Append("</body></html>");
            return sb.ToString();
        }
    }
}
