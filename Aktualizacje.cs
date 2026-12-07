// Trener Ustawki - automatyczne aktualizacje z GitHub oraz wlaczenie logow Hearthstone
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace TrenerUstawki
{
    public static class Aktualizacje
    {
        // Numer tej wersji. Przy kazdym wydaniu zwiekszamy go tutaj i w wersja.txt w repozytorium.
        public const int Wersja = 36;

        // Repozytorium z aktualizacjami ("wlasciciel/nazwa"). Puste = aktualizacje wylaczone.
        public const string Repo = "Trippeee-HS/trener-ustawki";

        // Lista zmian - najnowsza wersja na gorze. Pierwsza sekcja to "Co nowego" pokazywane po aktualizacji.
        public static readonly string[][] Zmiany =
        {
            new[] { "36", "W menu Trenera jest kafelek Discord – serwer z pomocą, pomysłami i szukaniem partnera do duo" },
            new[] { "35", "Nowe menu Trenera – zwykłe okno z ustawieniami, statystykami i pełną wersją. Otwierasz je zębatką ⚙ na okienkach, skrótem na pulpicie albo kliknięciem ikony przy zegarze",
                    "Prawy klik na okienku Tempo też otwiera menu" },
            new[] { "34", "Nowa strona programu: trenerustawki.pl (stamtąd pobierzesz instalator i kupisz kod)" },
            new[] { "33", "Wersja angielska: ikona przy zegarze → „Language: English” (i z powrotem „Język: polski”)",
                    "Animacja powitalna przy uruchomieniu (kliknij, żeby pominąć)",
                    "Pełna wersja i okres próbny (2 Ustawki) dla nowych osób – Ty i dotychczasowi gracze macie pełną wersję za darmo",
                    "Przygotowane okno opinii (włączy się po podłączeniu formularza)" },
            new[] { "32", "Symulator: poprawiona nauka efektów walki (statystyki przywołanych stronników nie liczą się już jako wzmocnienie) – efekty uczą się od nowa" },
            new[] { "31", "Instalator w jednym pliku: ikona przy zegarze → „Zapisz instalator na pulpicie (dla znajomych)”. Ten plik wystarczy wysłać – sam się zainstaluje",
                    "W menu ikony: „Odinstaluj Trenera…”" },
            new[] { "30", "Symulator: jednorazowo uczy się efektów walki ze wszystkich Twoich starszych gier (w tle, może potrwać kilka minut)" },
            new[] { "29", "Symulator uczy się efektów w trakcie walki z Twoich gier (np. Pomścij, gdy atakuje, przywołania) – szanse będą coraz dokładniejsze",
                    "Lobby: przy plemieniu pokazuje, o ile karty tego plemienia w karczmie są wzmocnione (np. Aberracje +2/+2)",
                    "Najlepszy zakup: gwiazdka tylko na stronnikach (bez zaklęć karczmy)",
                    "Podgląd planszy rywala: dokładniej trafia w graczy na tablicy w solo" },
            new[] { "28", "Historia: gry po północy mają już poprawną datę (wcześniej dostawały datę poprzedniego dnia)",
                    "Sprzątanie starych plików po poprzednich wersjach" },
            new[] { "27", "Naprawione: koniec gry (miejsce) nie pokazuje się już przed końcem animacji ostatniej walki",
                    "Podgląd planszy rywala: najedź myszką na gracza na tablicy po lewej, żeby zobaczyć jego ostatnią znaną planszę",
                    "Ocena wyboru: przy czasoskocznej karczmie i przedmiotach okienko z oceną każdej opcji (dane Firestone)",
                    "Najlepszy zakup w turach 1–3: mała złota gwiazdka na karcie w karczmie (dane Firestone)",
                    "Sesja w Tempo: ile MMR zdobyłeś i straciłeś w tej sesji (ranking z HDT, musi działać w tle)" },
            new[] { "26", "Nowa ikona Trenera (złota tarcza z T) – na pulpicie, przy zegarze i w autostarcie",
                    "Duo: niebieska strzałka „dla partnera” pokazuje się na samej karcie w karczmie",
                    "Lepsze ustawienie: numery docelowych miejsc pojawiają się na stronnikach na planszy, w okienku Walka tylko krótka linia",
                    "Duo: gdy gra nie podaje imienia bohatera partnera, Lobby pisze po prostu „Partner”" },
            new[] { "25", "Przegląd całego kodu – poprawki:",
                    "Aktualizacja zawsze w tle (wcześniej czasem zatrzymywała okienka i pasek postępu)",
                    "„Co nowego” pokazuje zmiany ze wszystkich wersji, które przeskoczyłeś",
                    "Przy wyborze bohatera Twoje wyniki liczone osobno dla solo i duo",
                    "Podpowiedź ustawienia stronników nie obciąża komputera przy szybkich zmianach planszy",
                    "Napisy przy wyborze bohatera i znaczki w karczmie w nowym wyglądzie",
                    "Polskie znaki w menu i komunikatach, krótszy log.txt, mniej pracy w tle" },
            new[] { "24", "Tempo: polskie znaki i koszt ulepszenia jako czwarty kafelek (zielony, gdy cię stać)",
                    "Walka: przy planszy rywala starszej niż 2 tury procenty są wyszarzone z dopiskiem „tylko szacunek”",
                    "Build: karty, które masz w 2 kopiach, są podświetlone ze znaczkiem „×2 szukaj 3.”" },
            new[] { "23", "Okienko Build zostaje w czasie walki (chowa się tylko Tempo)" },
            new[] { "22", "Duo: mała niebieska strzałka przy kartach w karczmie, których plemię zbiera partner" },
            new[] { "21", "Duo: w okienku Lobby co zbiera partner i które karty warto mu podać",
                    "W czasie walki chowają się Tempo i Build – zostaje okienko Walka",
                    "Dokładne wykrywanie końca animacji walki (koniec spoilerów i lepsze ukrywanie okienek)",
                    "Statystyki: wykres rankingu (z HDT, jeśli działa) i średniego miejsca z ostatnich 10 gier" },
            new[] { "20", "Złote karty liczą się w buildzie (także stare złote karty z innym numerem)",
                    "Kłódka w tytule okienek i w menu ikony: blokuje przesuwanie okienek",
                    "Aktualizacje: naprawione blokowanie folderu, sprawdzanie co 5 minut, instalacja także w kolejce i przy wyborze bohatera" },
            new[] { "19", "Usunięte podsumowanie po grze",
                    "Podgląd karty w buildzie bez białego tła",
                    "Aktualizacje: gdy instalacja się nie uda, okno postępu się zamyka, a Trener próbuje ponownie za 30 minut" },
            new[] { "18", "Nowy wygląd: ciemne okienka ze złotymi tytułami, kafelki, pasek szans walki",
                    "Okienka ustawione tak, żeby nie zasłaniać gry (prawa kolumna i lewy dół, dopasowane do okna Hearthstone)",
                    "Walka i eliminacja w jednym okienku",
                    "Ikona przy zegarze -> \"Przywróć domyślny układ okienek\"" },
            new[] { "17",
                "Aktualizacje instalują się same, bez klikania, także przy włączonym Hearthstone – byle nie w trakcie gry (np. w menu albo między grami). Trener sprawdza nowe wersje co 20 minut." },
            new[] { "16",
                "Podsumowanie po grze: tempo poziomów względem planu, walki, seria porażek, moc bohatera i wskazówki na następną grę.",
                "Podpowiedź ustawienia stronników przed walką (gdy inna kolejność wyraźnie poprawia szanse).",
                "Przypomnienie o nieużytej mocy bohatera w karczmie.",
                "Symulator zna agonie: uczy się z Twoich gier, kogo przywołuje dany stronnik po śmierci.",
                "Okno aktualizacji na środku ekranu, większe i lepiej widoczne." },
            new[] { "15",
                "Szanse już w karczmie: okienka Walka i Eliminacja pokazują wynik Twojej obecnej planszy przeciw ostatniej znanej planszy następnego rywala.",
                "Osobne statystyki dla zwykłej Ustawki i duo (w duo miejsca 1–4).",
                "Ranking bohaterów w duo korzysta ze statystyk Firestone dla duo." },
            new[] { "14",
                "Lepsze procenty walki: symulator jest poprawiany na prawdziwych wynikach Twoich rund (gra zapisuje, czy walka była wygrana) i uczy się dalej z każdą grą.",
                "Eliminacja uwzględnia limit obrażeń z wczesnych tur.",
                "Okienko Lobby i rywale: tylko plemiona w grze i co zbierają rywale.",
                "Pasek postępu podczas aktualizacji." },
            new[] { "13",
                "Bez spoilerów: w czasie animacji walki Trener pokazuje stan sprzed walki (życie, koniec gry, miejsce dopiero po walce).",
                "Naprawione: buildy demonów (i inne) znikały przez jedną niedostępną kartę kluczową." },
            new[] { "12",
                "Okienka Walka i Eliminacja: jeden wynik (średnia z walk w rundzie), bez podpisów.",
                "Buildy od pierwszych tur: plemiona rozpoznawane od razu z oferty karczmy." },
            new[] { "11",
                "Okienko Walka działa: pokazuje szanse od razu na początku walki (w duo każdą walkę osobno).",
                "Nowe małe okienko Eliminacja: szansa na wyeliminowanie rywala i ryzyko Twojej eliminacji.",
                "Buildy w stylu HDT: kafelki kart z grafiką, poziomem karczmy, „✓ masz” i „W KARCZMIE”.",
                "Mniejsza strzałka ulepszenia.",
                "Nauka symulatora wstrzymana – rozpoznawanie wyniku walki z logu okazało się zawodne." },
            new[] { "10",
                "Naprawione okienko Walka – procenty pokazują się w czasie walki.",
                "Symulator uczy się na Twoich walkach (także ze starych logów) i poprawia procenty; pokazuje swoją trafność.",
                "Podgląd karty po najechaniu na nazwę w okienku Buildy i w poradniku.",
                "Znaczki w karczmie dopasowane do ekranu; poprawiona nazwa plemienia Kolczozwierze." },
            new[] { "9",
                "Trener podzielony na małe okienka: Tempo, Buildy, Lobby i rywale, Walka – każde przesuwasz za tytuł.",
                "Wybór buildu kliknięciem; karty z wybranego buildu dostają w karczmie znaczek (★ kluczowa, + dodatek).",
                "Okienko Walka na górze: szansa na wygraną/remis/porażkę (uproszczony symulator, bez efektów kart)." },
            new[] { "8",
                "Buildy w grze: pasujące do plemion w lobby, ocena S/A/B/C, ile kluczowych kart masz i których szukać.",
                "Menu ikony: „Poradnik buildów” – wszystkie buildy z kartami kluczowymi i dodatkami.",
                "Polskie nazwy kart zbierane z Twoich gier." },
            new[] { "7",
                "Powiadomienie o udanej aktualizacji z listą zmian.",
                "Menu ikony: „Co nowego” – pełna historia zmian.",
                "Szybsze i pewniejsze wykrywanie nowych wersji; komunikat „Masz najnowszą wersję”." },
            new[] { "6",
                "Napisy nad portretami przy wyborze bohatera: ranking, średnie miejsce, najlepsze plemiona.",
                "Powiadomienie w grze o nowej wersji i opcja „Zaktualizuj teraz”." },
            new[] { "5",
                "Ocena bohaterów przy wyborze (statystyki Firestone).",
                "Strzałka nad przyciskiem ulepszenia karczmy.",
                "Automatyczne aktualizacje z GitHub.",
                "Ikona przy zegarze z menu i zamykaniem." },
            new[] { "2-4",
                "Historia gier i statystyki, plansze rywali, pary do potrojenia, złoto i koszt ulepszenia, notatki o bohaterach, autostart." },
        };

        // Wersja, ktora dzialala przy poprzednim uruchomieniu (0 = nie wiemy). Przy pierwszym odczycie
        // zapisujemy obecna, zeby "Co nowego" po przeskoczeniu kilku wersji pokazalo zmiany ze wszystkich.
        private static int _poprzednia = -1;
        public static int PoprzedniaWersja
        {
            get
            {
                if (_poprzednia >= 0)
                    return _poprzednia;
                _poprzednia = 0;
                string plik = Path.Combine(Pliki.Folder, "wersja_uruchomiona.txt");
                try
                {
                    int v;
                    if (File.Exists(plik) && int.TryParse(File.ReadAllText(plik).Trim(), out v))
                        _poprzednia = v;
                    Directory.CreateDirectory(Pliki.Folder);
                    File.WriteAllText(plik, Wersja.ToString());
                }
                catch (Exception) { }
                return _poprzednia;
            }
        }

        public static string[] CoNowego
        {
            get
            {
                int od = PoprzedniaWersja;
                var wynik = new List<string>();
                foreach (var z in Zmiany)
                {
                    int v;
                    if (!int.TryParse(z[0], out v) || v > Wersja)
                        continue;
                    if (wynik.Count > 0 && (od <= 0 || od >= Wersja || v <= od))
                        break;
                    wynik.AddRange(z.Skip(1));
                }
                return wynik.ToArray();
            }
        }

        public static string HistoriaZmian()
        {
            var sb = new StringBuilder();
            sb.AppendLine("TRENER USTAWKI - historia zmian");
            sb.AppendLine("Twoja wersja: " + Wersja);
            foreach (var z in Zmiany)
            {
                sb.AppendLine();
                sb.AppendLine("Wersja " + z[0] + ":");
                foreach (var l in z.Skip(1))
                    sb.AppendLine("  - " + l);
            }
            return sb.ToString();
        }

        // Postep instalacji dla okna z paskiem: (tekst, 0..1 albo -1 = trwa). Tekst null = zamknij okno.
        public static Action<string, double> Postep;

        private static void ZglosPostep(string tekst, double ulamek)
        {
            var p = Postep;
            if (p != null)
                p(tekst, ulamek);
        }

        public static volatile int DostepnaWersja;
        public static volatile string Stan;          // tekst do pokazania w menu
        private static volatile bool _trwa;
        private static DateTime _ostatnieSprawdzenie = DateTime.MinValue;
        private static List<string> _plikiDoPobrania;
        private static int _nieudanaWersja;
        private static DateTime _nieudanaKiedy = DateTime.MinValue;

        public static bool Wlaczone { get { return !string.IsNullOrEmpty(Repo); } }

        private static string FolderAktualizacji
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrenerUstawki", "aktualizacja"); }
        }

        // Najnowszy commit w repozytorium. Pliki pobieramy z adresu z tym numerem, bo adres ".../main/..."
        // bywa przez kilka minut nieaktualny (pamiec podreczna GitHuba).
        private static string _sha;

        // Wolane po recznym sprawdzeniu (z watku w tle) z tekstem dla uzytkownika
        public static Action<string> PoRecznymSprawdzeniu;

        private static string Adres(string plik)
        {
            return "https://raw.githubusercontent.com/" + Repo + "/" + (_sha ?? "main") + "/" + plik;
        }

        private static string NajnowszyCommit()
        {
            try
            {
                string sha = Bohaterowie.Pobierz("https://api.github.com/repos/" + Repo + "/commits/main",
                                                 "application/vnd.github.sha").Trim();
                if (sha.Length == 40 && sha.All(c => Uri.IsHexDigit(c)))
                    return sha;
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Aktualizacje (commit): " + ex.Message);
            }
            return null;
        }

        // Ustawiane przez okno: czy trwa gra w Ustawke (wtedy nie przerywamy)
        public static volatile bool TrwaGra;

        // Instalujemy sami, bez klikania: gdy Hearthstone jest wylaczony albo nie trwa zadna gra (np. menu, kolejka)
        private static bool MoznaInstalowac()
        {
            return !HearthstoneDziala() || !TrwaGra;
        }

        public static bool HearthstoneDziala()
        {
            try { return Process.GetProcessesByName("Hearthstone").Length > 0; }
            catch (Exception) { return false; }
        }

        // Wolane regularnie z okna. Sprawdza co 6 godzin; instaluje tylko, gdy Hearthstone jest wylaczony.
        public static void Sprawdz(bool wymus)
        {
            if (!Wlaczone || _trwa)
                return;
            if (DostepnaWersja > Wersja)
            {
                // Po nieudanej probie nie powtarzamy co minute - dopiero recznie albo po 30 minutach
                if (!wymus && DostepnaWersja == _nieudanaWersja && (DateTime.Now - _nieudanaKiedy).TotalMinutes < 30)
                    return;
                if (wymus || MoznaInstalowac())
                    Instaluj();
                return;
            }
            if (!wymus && (DateTime.Now - _ostatnieSprawdzenie).TotalMinutes < 5)
                return;
            _ostatnieSprawdzenie = DateTime.Now;
            _trwa = true;
            var w = new Thread(() =>
            {
                try
                {
                    _sha = NajnowszyCommit();
                    string tekst = Bohaterowie.Pobierz(Adres("wersja.txt"));
                    var linie = tekst.Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
                    int v;
                    if (linie.Count >= 2 && int.TryParse(linie[0], out v))
                    {
                        _plikiDoPobrania = linie.Skip(1).ToList();
                        DostepnaWersja = v;
                        Stan = v > Wersja ? "Nowa wersja " + v : null;
                    }
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Aktualizacje (sprawdzanie): " + ex.Message);
                    if (wymus && PoRecznymSprawdzeniu != null)
                        PoRecznymSprawdzeniu("Nie udało się sprawdzić aktualizacji. Sprawdź internet i spróbuj później.");
                }
                finally
                {
                    _trwa = false;
                }
                if (wymus && DostepnaWersja > 0 && DostepnaWersja <= Wersja && PoRecznymSprawdzeniu != null)
                    PoRecznymSprawdzeniu("Masz najnowszą wersję (" + Wersja + ").");
                if (DostepnaWersja > Wersja && (wymus || MoznaInstalowac()))
                    Instaluj();
            });
            w.IsBackground = true;
            w.Start();
        }

        // Pobieranie i budowanie zawsze w tle - inaczej okienka (i pasek postepu) stoja w miejscu
        private static void Instaluj()
        {
            if (_trwa || _plikiDoPobrania == null)
                return;
            _trwa = true;
            var w = new Thread(InstalujWTle);
            w.IsBackground = true;
            w.Start();
        }

        private static void InstalujWTle()
        {
            try
            {
                // Stary folder bywa zablokowany (Trener uruchomiony ze starej wersji ma go jako folder roboczy),
                // wiec gdy nie da sie go usunac, bierzemy nowy folder obok
                string folder = FolderAktualizacji;
                try
                {
                    if (Directory.Exists(folder))
                        Directory.Delete(folder, true);
                }
                catch (Exception)
                {
                    folder = FolderAktualizacji + "_" + DateTime.Now.ToString("yyyyMMddHHmmss");
                }
                SprzatnijStare(folder);
                Directory.CreateDirectory(folder);

                int nr = 0;
                ZglosPostep("Pobieranie wersji " + DostepnaWersja + "...", 0);
                foreach (var plik in _plikiDoPobrania)
                {
                    nr++;
                    ZglosPostep("Pobieranie wersji " + DostepnaWersja + ": plik " + nr + " z " + _plikiDoPobrania.Count, 0.7 * nr / _plikiDoPobrania.Count);
                    // Tylko proste nazwy plikow z repozytorium
                    if (plik.Contains("..") || plik.Contains("/") || plik.Contains("\\") || plik.Contains(":"))
                        continue;
                    string tresc = Bohaterowie.Pobierz(Adres(plik));
                    if (tresc.Length == 0)
                        throw new Exception("pusty plik " + plik);
                    // Pliki .bat musza miec konce linii Windows
                    if (plik.EndsWith(".bat", StringComparison.OrdinalIgnoreCase))
                        tresc = tresc.Replace("\r\n", "\n").Replace("\n", "\r\n");
                    File.WriteAllText(Path.Combine(folder, plik), tresc, new UTF8Encoding(!plik.EndsWith(".bat", StringComparison.OrdinalIgnoreCase)));
                }
                string bat = Path.Combine(folder, "zbuduj.bat");
                if (!File.Exists(bat))
                    throw new Exception("brak zbuduj.bat w aktualizacji");

                Pliki.Loguj("Aktualizacja do wersji " + DostepnaWersja + " - budowanie");
                Stan = "Instaluję wersję " + DostepnaWersja + "...";
                ZglosPostep("Budowanie wersji " + DostepnaWersja + "... Trener uruchomi się ponownie za kilka sekund.", -1);
                // zbuduj.bat w trybie cichym zamknie Trenera, zbuduje nowa wersje i ja uruchomi.
                // Jesli skrypt skonczy sie, a Trener dalej dziala, to budowanie sie nie udalo.
                var proces = Process.Start(new ProcessStartInfo("cmd.exe", "/c \"\"" + bat + "\" cicho\"")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WorkingDirectory = folder
                });
                int wersja = DostepnaWersja;
                var straz = new Thread(() =>
                {
                    try
                    {
                        if (proces != null && !proces.WaitForExit(180000))
                            Pliki.Loguj("Aktualizacja: budowanie trwa ponad 3 minuty");
                    }
                    catch (Exception) { }
                    Nieudana(wersja, "budowanie nie powiodło się (szczegóły w blad_aktualizacji.txt)");
                });
                straz.IsBackground = true;
                straz.Start();
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Aktualizacje (instalacja): " + ex.Message);
                Nieudana(DostepnaWersja, ex.Message);
            }
        }

        private static void SprzatnijStare(string zostaw)
        {
            try
            {
                string rodzic = Path.GetDirectoryName(FolderAktualizacji);
                foreach (var d in Directory.GetDirectories(rodzic, "aktualizacja_*"))
                    if (!string.Equals(d, zostaw, StringComparison.OrdinalIgnoreCase))
                        try { Directory.Delete(d, true); } catch (Exception) { }
            }
            catch (Exception) { }
        }

        private static void Nieudana(int wersja, string powod)
        {
            Pliki.Loguj("Aktualizacja do wersji " + wersja + " nieudana: " + powod);
            _nieudanaWersja = wersja;
            _nieudanaKiedy = DateTime.Now;
            Stan = "Aktualizacja nie powiodła się – spróbuję ponownie za 30 min";
            ZglosPostep(null, 0);
            _trwa = false;
            var p = PoRecznymSprawdzeniu;
            if (p != null)
                p("Nie udało się zainstalować wersji " + wersja + ". Trener działa dalej na wersji " + Wersja + " i spróbuje ponownie za 30 minut.");
        }
    }

    public static class LogiHearthstone
    {
        // Trener czyta Power.log. Bez HDT Hearthstone moze go nie zapisywac - wtedy wlaczamy go w log.config.
        // Zwraca true, gdy plik zostal zmieniony (trzeba ponownie uruchomic Hearthstone).
        public static bool Wlacz()
        {
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Blizzard", "Hearthstone");
                string plik = Path.Combine(folder, "log.config");
                string tresc = File.Exists(plik) ? File.ReadAllText(plik) : "";
                if (tresc.IndexOf("[Power]", StringComparison.OrdinalIgnoreCase) >= 0)
                    return false;
                Directory.CreateDirectory(folder);
                var sb = new StringBuilder(tresc);
                if (sb.Length > 0 && !tresc.EndsWith("\n"))
                    sb.AppendLine();
                sb.AppendLine("[Power]");
                sb.AppendLine("LogLevel=1");
                sb.AppendLine("FilePrinting=true");
                sb.AppendLine("ConsolePrinting=false");
                sb.AppendLine("ScreenPrinting=false");
                sb.AppendLine("Verbose=true");
                File.WriteAllText(plik, sb.ToString());
                Pliki.Loguj("Wlaczono Power.log w " + plik);
                return true;
            }
            catch (Exception ex)
            {
                Pliki.Loguj("log.config: " + ex.Message);
                return false;
            }
        }
    }
}
