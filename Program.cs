// Trener Ustawki - male okno nad Hearthstone dla trybu Ustawka.
// Czyta log gry (Power.log), nie dotyka pamieci gry ani HDT.
// C# 5 (kompilator wbudowany w Windows).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Xml;

namespace TrenerUstawki
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            // Folder roboczy = folder programu (inaczej Trener blokuje folder aktualizacji, z ktorego go uruchomiono)
            try { Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory); }
            catch (Exception) { }
            Pliki.SprzatnijStare();
            // Uruchomiony spoza folderu programu (np. z Pobranych) = instalator
            if (!args.Contains("/autostart") && Instalator.PotrzebnaInstalacja())
            {
                if (Instalator.Zainstaluj())
                    return;
            }
            bool nowy;
            using (var mutex = new Mutex(true, "TrenerUstawki_jedna_instancja", out nowy))
            {
                if (!nowy)
                {
                    // Trener juz dziala: popros go o pokazanie menu (przy autostarcie nic nie rob)
                    if (!args.Contains("/autostart"))
                    {
                        bool wyslano = false;
                        try
                        {
                            EventWaitHandle sygnal;
                            if (EventWaitHandle.TryOpenExisting(OknoTrenera.NazwaSygnalu, out sygnal))
                            {
                                sygnal.Set();
                                wyslano = true;
                            }
                        }
                        catch (Exception) { }
                        if (!wyslano)
                            MessageBox.Show(J.T("Trener Ustawki już działa.\nKliknij ikonę Trenera przy zegarze, żeby otworzyć menu.", "Trener Ustawki is already running.\nClick Trener's icon next to the clock to open the menu."), "Trener Ustawki");
                    }
                    return;
                }
                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                app.DispatcherUnhandledException += (s, e) =>
                {
                    Pliki.Loguj("Blad: " + e.Exception);
                    RaportyBledow.Zapisz(e.Exception, "okno");
                    e.Handled = true;
                };
                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                {
                    var ex = e.ExceptionObject as Exception;
                    if (ex == null) return;
                    Pliki.Loguj("Blad krytyczny: " + ex);
                    RaportyBledow.Zapisz(ex, "watek");
                };
                var okno = new OknoTrenera(args.Contains("/autostart"), args.Contains("/zaktualizowano"));
                app.Run(okno);
            }
        }
    }

    // ----------------------------------------------------------------------
    // Pliki i ustawienia

    public static class Pliki
    {
        public static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TrenerUstawki"); }
        }

        public static string Notatki { get { return Path.Combine(Folder, "notatki.txt"); } }
        public static string Pozycja { get { return Path.Combine(Folder, "pozycja.txt"); } }
        public static string Historia { get { return Path.Combine(Folder, "historia.csv"); } }
        public static string Zaimportowane { get { return Path.Combine(Folder, "zaimportowane.txt"); } }
        public static string Statystyki { get { return Path.Combine(Folder, "statystyki.html"); } }

        // Pliki po starszych wersjach Trenera, ktorych juz nic nie uzywa
        public static void SprzatnijStare()
        {
            foreach (var n in new[] { "karty.txt", "walki.csv", "efekty.txt", "efekty_wczytane.txt", "panel_buildy.txt", "panel_lobby.txt", "panel_walka.txt",
                                      "panel_eliminacja.txt", "panel_podsumowanie.txt", "uklad2_podsumowanie.txt" })
            {
                try
                {
                    string p = Path.Combine(Folder, n);
                    if (File.Exists(p)) File.Delete(p);
                }
                catch (Exception) { }
            }
        }

        private static int _logow;
        private static bool _przyciety;

        public static void Loguj(string msg)
        {
            if (Interlocked.Increment(ref _logow) > 300)
                return;
            try
            {
                Directory.CreateDirectory(Folder);
                lock (typeof(Pliki))
                {
                    string plik = Path.Combine(Folder, "log.txt");
                    // Raz na uruchomienie: log nie rosnie bez konca (zostaje koncowka)
                    if (!_przyciety)
                    {
                        _przyciety = true;
                        var info = new FileInfo(plik);
                        if (info.Exists && info.Length > 512 * 1024)
                        {
                            var linie = File.ReadAllLines(plik);
                            File.WriteAllLines(plik, linie.Skip(Math.Max(0, linie.Length - 1500)).ToArray());
                        }
                    }
                    File.AppendAllText(plik,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine);
                }
            }
            catch (Exception)
            {
            }
        }
    }

    public class Notatki
    {
        public Dictionary<string, List<string>> Sekcje = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        public string FolderLogow;
        public double Skala = 1.0;
        public int ProgNiskiegoZycia = 10;
        public int ProgWysokiegoZycia = 30;
        public int KosztStronnika = 3;
        public bool ZawszeWidoczny;
        public bool Strzalka = true;
        public bool SymulatorWalki = true;
        public double KarczmaY = 0.37;
        public double KarczmaOdstep = 0.128;

        public static Notatki Wczytaj()
        {
            var n = new Notatki();
            if (!File.Exists(Pliki.Notatki))
                return n;
            string sekcja = null;
            foreach (var surowa in File.ReadAllLines(Pliki.Notatki, Encoding.UTF8))
            {
                string linia = surowa.Trim();
                if (linia.Length == 0 || linia.StartsWith("#"))
                    continue;
                if (linia.StartsWith("[") && linia.EndsWith("]"))
                {
                    sekcja = linia.Substring(1, linia.Length - 2).Trim().ToUpperInvariant();
                    if (sekcja == "MECHANICAL") sekcja = "MECH";
                    if (!n.Sekcje.ContainsKey(sekcja))
                        n.Sekcje[sekcja] = new List<string>();
                    continue;
                }
                if (sekcja == null)
                    continue;
                if (sekcja == "USTAWIENIA")
                    n.Opcja(linia);
                else
                    n.Sekcje[sekcja].Add(linia);
            }
            return n;
        }

        private void Opcja(string linia)
        {
            int i = linia.IndexOf('=');
            if (i <= 0)
                return;
            string k = linia.Substring(0, i).Trim().ToLowerInvariant();
            string v = linia.Substring(i + 1).Trim();
            if (k == "folder_logow")
            {
                FolderLogow = v.Trim('"');
                return;
            }
            double d;
            if (!double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                return;
            switch (k)
            {
                case "skala": Skala = Math.Max(0.5, Math.Min(2.5, d)); break;
                case "malo_zycia": ProgNiskiegoZycia = (int)d; break;
                case "duzo_zycia": ProgWysokiegoZycia = (int)d; break;
                case "koszt_stronnika": KosztStronnika = Math.Max(1, (int)d); break;
                case "zawsze_widoczny": ZawszeWidoczny = d != 0; break;
                case "strzalka": Strzalka = d != 0; break;
                case "symulator": SymulatorWalki = d != 0; break;
                case "karczma_y": KarczmaY = Math.Max(0.1, Math.Min(0.9, d)); break;
                case "karczma_odstep": KarczmaOdstep = Math.Max(0.05, Math.Min(0.3, d)); break;
            }
        }
    }

    // ----------------------------------------------------------------------
    // Historia gier (historia.csv)

    public class WpisHistorii
    {
        public string Data;
        public string Klucz;
        public string Bohater;
        public int Miejsce;
        public int Tura;
        public int Poziom;
        public string Plemie;
        public string PlemionaWGrze;
        public string Tryb = "solo";     // solo albo duo
        public int[] TuraPoziomu = new int[7]; // indeks = poziom (2..6), 0 = nie osiagnieto
    }

    public static class Historia
    {
        private static readonly object Blokada = new object();
        private static HashSet<string> _klucze;

        private const string Naglowek = "data;bohater;miejsce;tura_konca;poziom_konca;glowne_plemie;plemiona_w_grze;tura_poz2;tura_poz3;tura_poz4;tura_poz5;tura_poz6;klucz;tryb";

        private static string Czysc(string s)
        {
            return (s ?? "").Replace(";", ",").Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private static void WczytajKlucze()
        {
            if (_klucze != null)
                return;
            _klucze = new HashSet<string>();
            foreach (var w in Wczytaj())
                _klucze.Add(w.Klucz);
        }

        public static string Klucz(string plikLogu, StanGry s)
        {
            string folder = Path.GetFileName(Path.GetDirectoryName(plikLogu) ?? "");
            return folder + "|" + (s.StartGry ?? "");
        }

        // Zapisuje gre, jesli jeszcze jej nie ma. Zwraca true, gdy dopisano.
        public static bool Zapisz(string plikLogu, StanGry s)
        {
            if (s == null || !s.WUstawce || !s.Zakonczona || s.Miejsce <= 0)
                return false;
            lock (Blokada)
            {
                try
                {
                    WczytajKlucze();
                    string klucz = Klucz(plikLogu, s);
                    if (_klucze.Contains(klucz))
                        return false;

                    var sb = new StringBuilder();
                    if (!File.Exists(Pliki.Historia))
                        sb.AppendLine(Naglowek);
                    sb.Append(Data(plikLogu, s.StartGry)).Append(';')
                      .Append(Czysc(s.Bohater)).Append(';')
                      .Append(s.Miejsce).Append(';')
                      .Append(s.Tura).Append(';')
                      .Append(s.Poziom).Append(';')
                      .Append(Czysc(s.GlownePlemie)).Append(';')
                      .Append(string.Join(",", s.PlemionaWGrze.ToArray())).Append(';');
                    for (int p = 2; p <= 6; p++)
                    {
                        int t;
                        sb.Append(s.TuraPoziomu.TryGetValue(p, out t) ? t : 0).Append(';');
                    }
                    sb.Append(Czysc(klucz)).Append(';').Append(s.Duo ? "duo" : "solo").AppendLine();

                    Directory.CreateDirectory(Pliki.Folder);
                    File.AppendAllText(Pliki.Historia, sb.ToString(), new UTF8Encoding(true));
                    _klucze.Add(klucz);
                    return true;
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Historia.Zapisz: " + ex.Message);
                    return false;
                }
            }
        }

        // Data gry z nazwy folderu logu (Hearthstone_RRRR_MM_DD_GG_MM_SS) i godziny z logu
        private static string Data(string plikLogu, string start)
        {
            string dzien = null;
            try
            {
                string folder = Path.GetFileName(Path.GetDirectoryName(plikLogu) ?? "");
                var cz = folder.Split('_');
                if (cz.Length >= 4 && cz[0] == "Hearthstone")
                    dzien = cz[1] + "-" + cz[2] + "-" + cz[3];
                if (dzien == null)
                    dzien = File.GetLastWriteTime(plikLogu).ToString("yyyy-MM-dd");
            }
            catch (Exception)
            {
                dzien = DateTime.Now.ToString("yyyy-MM-dd");
            }
            string godz = "";
            if (!string.IsNullOrEmpty(start))
            {
                var cz = start.Split(' ');
                string czas = cz[cz.Length - 1];
                if (czas.Length >= 5)
                    godz = " " + czas.Substring(0, 5);
            }
            return PoprawDzien(dzien + godz, Path.GetFileName(Path.GetDirectoryName(plikLogu) ?? ""));
        }

        // Gra po polnocy: folder logu ma date startu Hearthstone, wiec godzina gry wczesniejsza
        // niz godzina startu oznacza nastepny dzien (np. start 23:24, gra 00:25 -> dzien pozniej)
        public static string PoprawDzien(string data, string folderLubKlucz)
        {
            try
            {
                string folder = folderLubKlucz ?? "";
                int k = folder.IndexOf('|');
                if (k >= 0) folder = folder.Substring(0, k);
                var cz = folder.Split('_');
                DateTime d;
                if (cz.Length < 6 || cz[0] != "Hearthstone"
                    || !DateTime.TryParseExact(data, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                    return data;
                DateTime startHs;
                if (!DateTime.TryParseExact(cz[1] + "-" + cz[2] + "-" + cz[3] + " " + cz[4] + ":" + cz[5], "yyyy-MM-dd HH:mm",
                                            CultureInfo.InvariantCulture, DateTimeStyles.None, out startHs))
                    return data;
                // tylko gdy data to wciaz dzien startu, a godzina jest wczesniejsza niz start
                if (d.Date == startHs.Date && d.TimeOfDay < startHs.TimeOfDay)
                    return d.AddDays(1).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            }
            catch (Exception) { }
            return data;
        }

        public static List<WpisHistorii> Wczytaj()
        {
            var wynik = new List<WpisHistorii>();
            lock (Blokada)
            {
                if (!File.Exists(Pliki.Historia))
                    return wynik;
                foreach (var linia in File.ReadAllLines(Pliki.Historia, Encoding.UTF8).Skip(1))
                {
                    var c = linia.Split(';');
                    if (c.Length < 13)
                        continue;
                    var w = new WpisHistorii
                    {
                        Data = PoprawDzien(c[0], c[12]),
                        Bohater = c[1],
                        Miejsce = Int(c[2]),
                        Tura = Int(c[3]),
                        Poziom = Int(c[4]),
                        Plemie = c[5],
                        PlemionaWGrze = c[6],
                        Klucz = c[12],
                        Tryb = c.Length >= 14 && c[13] == "duo" ? "duo" : "solo"
                    };
                    for (int p = 2; p <= 6; p++)
                        w.TuraPoziomu[p] = Int(c[5 + p]);
                    if (w.Miejsce > 0)
                        wynik.Add(w);
                }
            }
            return wynik;
        }

        private static int Int(string s)
        {
            int n;
            return int.TryParse(s, out n) ? n : 0;
        }

        // Starsze wpisy nie mialy trybu gry - dopisz go tam, gdzie wiadomo (z logow)
        private static void UzupelnijTryby(Dictionary<string, string> tryby)
        {
            if (tryby.Count == 0)
                return;
            lock (Blokada)
            {
                try
                {
                    if (!File.Exists(Pliki.Historia))
                        return;
                    var linie = File.ReadAllLines(Pliki.Historia, Encoding.UTF8).ToList();
                    bool zmiana = false;
                    for (int i = 0; i < linie.Count; i++)
                    {
                        var c = linie[i].Split(';');
                        if (i == 0)
                        {
                            if (c.Length == 13) { linie[i] = linie[i] + ";tryb"; zmiana = true; }
                            continue;
                        }
                        string tryb;
                        if (c.Length == 13 && tryby.TryGetValue(c[12], out tryb))
                        {
                            linie[i] = linie[i] + ";" + tryb;
                            zmiana = true;
                        }
                    }
                    if (zmiana)
                        File.WriteAllLines(Pliki.Historia, linie.ToArray(), new UTF8Encoding(true));
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Tryby: " + ex.Message);
                }
            }
        }

        // Jednorazowy import gier z wczesniejszych logow (w tle)
        public static void ImportujStare(string folderLogow, string pomin)
        {
            try
            {
                var zrobione = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(Pliki.Zaimportowane))
                    foreach (var l in File.ReadAllLines(Pliki.Zaimportowane))
                        zrobione.Add(l.Trim());

                // Pierwsze uruchomienie z baza kart: przejrzyj tez stare logi (gry sie nie zdubluja)
                bool bezKart = !File.Exists(Path.Combine(Pliki.Folder, "karty2.txt")) || !File.Exists(Walki.Plik)
                               || !File.Exists(Path.Combine(Pliki.Folder, "agonie.txt"))
                               || !File.Exists(Path.Combine(Pliki.Folder, "efekty_wczytane2.txt"));   // raz: nauka efektow walki ze starych logow
                var pliki = new List<string>();
                var tryby = new Dictionary<string, string>();
                foreach (var f in Directory.GetDirectories(folderLogow, "Hearthstone_*"))
                {
                    foreach (var nazwa in new[] { "Power_old.log", "Power.log" })
                    {
                        string p = Path.Combine(f, nazwa);
                        if (File.Exists(p))
                            pliki.Add(p);
                    }
                }

                foreach (var p in pliki.OrderBy(x => x, StringComparer.Ordinal))
                {
                    if (pomin != null && string.Equals(p, pomin, StringComparison.OrdinalIgnoreCase))
                        continue;
                    var info = new FileInfo(p);
                    string znacznik = p + "|" + info.Length;
                    if (zrobione.Contains(znacznik) && !bezKart)
                        continue;

                    int dodane = 0;
                    var parser = new LogParser();
                    string plik = p;
                    parser.PrzedNowaGra = s => { Karty.Scal(s); if (s.WUstawce) tryby[Klucz(plik, s)] = s.Duo ? "duo" : "solo"; if (Zapisz(plik, s)) dodane++; };
                    parser.PoRundzie = (walki, wygrana) => Walki.Zapisz(plik, walki, wygrana);
                    using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var sr = new StreamReader(fs, Encoding.UTF8))
                    {
                        string linia;
                        while ((linia = sr.ReadLine()) != null)
                        {
                            if (linia.IndexOf("GameState.", StringComparison.Ordinal) >= 0)
                                parser.Linia(linia);
                        }
                    }
                    var ostatnia = parser.Stan();
                    if (ostatnia.WUstawce)
                        tryby[Klucz(p, ostatnia)] = ostatnia.Duo ? "duo" : "solo";
                    Karty.Scal(ostatnia);
                    Karty.Zapisz();
                    if (Zapisz(p, ostatnia))
                        dodane++;

                    Directory.CreateDirectory(Pliki.Folder);
                    if (!zrobione.Contains(znacznik))
                        File.AppendAllText(Pliki.Zaimportowane, znacznik + Environment.NewLine);
                    Pliki.Loguj("Import: " + p + " - dodano gier: " + dodane);
                }
                UzupelnijTryby(tryby);
                Agonie.Zapisz();
                Efekty.Zapisz();
                try { File.WriteAllText(Path.Combine(Pliki.Folder, "efekty_wczytane2.txt"), DateTime.Now.ToString("s")); }
                catch (Exception) { }
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Import: " + ex.Message);
            }
        }
    }

    // ----------------------------------------------------------------------
    // Uruchamianie z Windows (skrot w folderze Autostart)

    public static class Autostart
    {
        private static string Skrot
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Trener Ustawki.lnk"); }
        }

        public static bool Wlaczony { get { return File.Exists(Skrot); } }

        public static void Ustaw(bool wlacz)
        {
            try
            {
                if (!wlacz)
                {
                    if (File.Exists(Skrot))
                        File.Delete(Skrot);
                    return;
                }
                string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                Type typ = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(typ);
                object lnk = typ.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { Skrot });
                Type tl = lnk.GetType();
                tl.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, lnk, new object[] { exe });
                tl.InvokeMember("Arguments", System.Reflection.BindingFlags.SetProperty, null, lnk, new object[] { "/autostart" });
                tl.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, lnk, new object[] { Path.GetDirectoryName(exe) });
                tl.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, lnk, null);
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Autostart: " + ex.Message);
                MessageBox.Show(J.T("Nie udało się zmienić autostartu: ", "Could not change autostart: ") + ex.Message, "Trener Ustawki");
            }
        }
    }

    // ----------------------------------------------------------------------
    // Odszukanie i czytanie logu (w osobnym watku)

    public class CzytnikLogu
    {
        private readonly object _blokada = new object();
        private LogParser _parser;

        public CzytnikLogu()
        {
            _parser = NowyParser();
        }

        private LogParser NowyParser()
        {
            var p = new LogParser();
            p.PoRundzie = (walki, wygrana) => { if (_plik != null) Walki.Zapisz(_plik, walki, wygrana); };
            return p;
        }
        private StanGry _stan = new StanGry();
        private int _wersja;
        private string _plik;
        private long _pozycja;
        private readonly List<byte> _reszta = new List<byte>();
        private volatile string _folderZUstawien;
        private volatile bool _stop;
        private bool _importUruchomiony;
        private string _znanyFolder, _znanyZUstawien;
        private readonly byte[] _bufor = new byte[1 << 20];

        public volatile string Komunikat;
        public volatile string FolderLogow;

        public string FolderZUstawien { set { _folderZUstawien = value; } }

        public void Start()
        {
            var w = new Thread(Petla);
            w.IsBackground = true;
            w.Name = "CzytnikLogu";
            w.Start();
        }

        public void Stop() { _stop = true; }

        public StanGry Pobierz(ref int wersja)
        {
            lock (_blokada)
            {
                if (wersja == _wersja)
                    return null;
                wersja = _wersja;
                return _stan;
            }
        }

        private void Petla()
        {
            DateTime ostatnieSzukanie = DateTime.MinValue;
            while (!_stop)
            {
                try
                {
                    if ((DateTime.Now - ostatnieSzukanie).TotalSeconds > 5)
                    {
                        ostatnieSzukanie = DateTime.Now;
                        // Znaleziony folder sprawdzamy tylko, czy dalej istnieje (bez czytania rejestru i configu HDT co 5 s)
                        string zUst = _folderZUstawien;
                        string folderLogow = _znanyFolder != null && zUst == _znanyZUstawien && Directory.Exists(_znanyFolder)
                                             ? _znanyFolder : ZnajdzFolderLogow();
                        _znanyFolder = folderLogow;
                        _znanyZUstawien = zUst;
                        FolderLogow = folderLogow;
                        string najnowszy = folderLogow != null ? NajnowszyPowerLog(folderLogow) : null;
                        if (folderLogow == null)
                            Komunikat = J.T("Nie znaleziono folderu logów Hearthstone.\nWpisz go w notatkach: folder_logow = ...", "Hearthstone log folder not found.\nSet it in notes: folder_logow = ...");
                        else if (najnowszy == null)
                            Komunikat = J.T("Czekam na Hearthstone...", "Waiting for Hearthstone...");
                        else
                            Komunikat = null;

                        if (najnowszy != null && !string.Equals(najnowszy, _plik, StringComparison.OrdinalIgnoreCase))
                        {
                            _plik = najnowszy;
                            _parser = NowyParser();
                            _reszta.Clear();
                            _pozycja = StartOstatniejGry(_plik);
                            Opublikuj();
                        }

                        if (folderLogow != null && !_importUruchomiony)
                        {
                            _importUruchomiony = true;
                            string f = folderLogow, pomin = _plik;
                            var t = new Thread(() => Historia.ImportujStare(f, pomin));
                            t.IsBackground = true;
                            t.Priority = ThreadPriority.BelowNormal;
                            t.Start();
                        }
                    }

                    if (_plik != null && CzytajNowe())
                        Opublikuj();
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Czytnik: " + ex.Message);
                }
                Thread.Sleep(300);
            }
        }

        private void Opublikuj()
        {
            var s = _parser.Stan();
            if (s.Zakonczona)
                Historia.Zapisz(_plik, s);
            Karty.Scal(s);
            lock (_blokada)
            {
                _stan = s;
                _wersja++;
            }
        }

        private bool CzytajNowe()
        {
            if (!File.Exists(_plik))
                return false;
            using (var fs = new FileStream(_plik, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (fs.Length < _pozycja)
                {
                    _pozycja = 0;
                    _reszta.Clear();
                    _parser = NowyParser();
                }
                if (fs.Length == _pozycja)
                    return false;

                fs.Seek(_pozycja, SeekOrigin.Begin);
                var bufor = _bufor;
                bool cos = false;
                int n;
                while ((n = fs.Read(bufor, 0, bufor.Length)) > 0)
                {
                    _pozycja += n;
                    int start = 0;
                    for (int i = 0; i < n; i++)
                    {
                        if (bufor[i] != (byte)'\n')
                            continue;
                        string linia;
                        if (_reszta.Count > 0)
                        {
                            for (int j = start; j < i; j++) _reszta.Add(bufor[j]);
                            linia = Encoding.UTF8.GetString(_reszta.ToArray());
                            _reszta.Clear();
                        }
                        else
                        {
                            linia = Encoding.UTF8.GetString(bufor, start, i - start);
                        }
                        _parser.Linia(linia.TrimEnd('\r'));
                        cos = true;
                        start = i + 1;
                    }
                    for (int j = start; j < n; j++) _reszta.Add(bufor[j]);
                }
                return cos;
            }
        }

        // Log moze miec setki MB: zaczynamy od ostatniego CREATE_GAME zamiast od poczatku pliku
        private static long StartOstatniejGry(string plik)
        {
            try
            {
                byte[] znacznik = Encoding.ASCII.GetBytes(LogParser.ZnacznikNowejGry);
                using (var fs = new FileStream(plik, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long dl = fs.Length;
                    const int Blok = 4 << 20;
                    long koniec = dl;
                    var buf = new byte[Blok + 256];
                    while (koniec > 0)
                    {
                        long poczatek = Math.Max(0, koniec - Blok);
                        int ile = (int)Math.Min(buf.Length, dl - poczatek);
                        fs.Seek(poczatek, SeekOrigin.Begin);
                        int przeczytane = 0;
                        while (przeczytane < ile)
                        {
                            int r = fs.Read(buf, przeczytane, ile - przeczytane);
                            if (r <= 0) break;
                            przeczytane += r;
                        }
                        int idx = OstatnieWystapienie(buf, przeczytane, znacznik);
                        if (idx >= 0)
                        {
                            int linia = idx;
                            while (linia > 0 && buf[linia - 1] != (byte)'\n') linia--;
                            return poczatek + linia;
                        }
                        koniec = poczatek;
                    }
                }
            }
            catch (Exception ex)
            {
                Pliki.Loguj("StartOstatniejGry: " + ex.Message);
            }
            return 0;
        }

        private static int OstatnieWystapienie(byte[] buf, int dl, byte[] wzor)
        {
            for (int i = dl - wzor.Length; i >= 0; i--)
            {
                int j = 0;
                while (j < wzor.Length && buf[i + j] == wzor[j]) j++;
                if (j == wzor.Length)
                    return i;
            }
            return -1;
        }

        private static string NajnowszyPowerLog(string folderLogow)
        {
            var foldery = Directory.GetDirectories(folderLogow, "Hearthstone_*")
                                   .OrderByDescending(f => Path.GetFileName(f), StringComparer.Ordinal);
            foreach (var f in foldery)
            {
                string p = Path.Combine(f, "Power.log");
                if (File.Exists(p))
                    return p;
            }
            string stary = Path.Combine(folderLogow, "Power.log");
            return File.Exists(stary) ? stary : null;
        }

        private string ZnajdzFolderLogow()
        {
            var kandydaci = new List<string>();
            string zUst = _folderZUstawien;
            if (!string.IsNullOrEmpty(zUst))
            {
                kandydaci.Add(zUst);
                kandydaci.Add(Path.Combine(zUst, "Logs"));
            }

            try
            {
                string cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                          "HearthstoneDeckTracker", "config.xml");
                if (File.Exists(cfg))
                {
                    var doc = new XmlDocument();
                    doc.Load(cfg);
                    var dir = doc.SelectSingleNode("//HearthstoneDirectory");
                    var logs = doc.SelectSingleNode("//HearthstoneLogsDirectoryName");
                    if (dir != null && dir.InnerText.Length > 0)
                        kandydaci.Add(Path.Combine(dir.InnerText, logs != null && logs.InnerText.Length > 0 ? logs.InnerText : "Logs"));
                }
            }
            catch (Exception)
            {
            }

            foreach (var klucz in new[] {
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Hearthstone",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Hearthstone" })
            {
                try
                {
                    using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(klucz))
                    {
                        if (k != null)
                        {
                            var loc = k.GetValue("InstallLocation") as string;
                            if (!string.IsNullOrEmpty(loc))
                                kandydaci.Add(Path.Combine(loc, "Logs"));
                        }
                    }
                }
                catch (Exception)
                {
                }
            }

            kandydaci.Add(@"C:\Program Files (x86)\Hearthstone\Logs");
            kandydaci.Add(@"C:\Program Files\Hearthstone\Logs");

            foreach (var k in kandydaci)
            {
                try
                {
                    if (Directory.Exists(k) && (Directory.GetDirectories(k, "Hearthstone_*").Length > 0
                                                || File.Exists(Path.Combine(k, "Power.log"))))
                        return k;
                }
                catch (Exception)
                {
                }
            }
            return null;
        }
    }
}
