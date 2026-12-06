// Trener Ustawki - okno nad gra
// C# 5 (kompilator wbudowany w Windows).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace TrenerUstawki
{
    public class OknoTrenera : Window
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint proces);
        [StructLayout(LayoutKind.Sequential)]
        private struct PUNKT { public int X, Y; }
        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out PUNKT p);

        private readonly CzytnikLogu _czytnik = new CzytnikLogu();
        private readonly DispatcherTimer _timer;
        private readonly StackPanel _tresc;
        private readonly ScaleTransform _skala = new ScaleTransform(1, 1);
        private readonly MenuItem _menuAutostart;
        private Notatki _notatki = new Notatki();
        private DateTime _notatkiMtime = DateTime.MinValue;
        private StanGry _stan = new StanGry();
        private StanGry _widok = new StanGry();          // to, co pokazujemy (w czasie walki: stan sprzed niej)
        private StanGry _stanPrzedWalka;
        private int _wersja = -1;
        private string _ostatniWidok;
        private double _dodatkowaSkala;
        private readonly DateTime _start = DateTime.Now;
        private DateTime _pokazDo = DateTime.MinValue;
        private bool _zawszeZMenu;
        private System.Windows.Forms.NotifyIcon _ikona;
        private System.Windows.Forms.ToolStripMenuItem _ikonaAutostart;
        private System.Windows.Forms.ToolStripMenuItem _ikonaZawsze;
        private System.Windows.Forms.ToolStripMenuItem _ikonaBlokada;
        private System.Windows.Forms.ToolStripMenuItem _ikonaAktualizacja;
        private readonly bool _autostart;

        private static readonly Brush Zloty = Styl.Zloty;
        private static readonly Brush Bialy = Styl.Bialy;
        private static readonly Brush Szary = Styl.Szary;
        private static readonly Brush Zielony = Styl.Zielony;
        private static readonly Brush Pomaranczowy = Styl.Pomaranczowy;
        private static readonly Brush Czerwony = Styl.Czerwony;
        private static readonly Brush Niebieski = Styl.Niebieski;

        private readonly OknoStrzalki _strzalka = new OknoStrzalki();
        private readonly OknoEtykiet _etykiety = new OknoEtykiet();
        private readonly OknoZnacznikow _znaczniki = new OknoZnacznikow();
        // Uklad dopasowany do Hearthstone (1920x1080): prawa kolumna za plansza, lobby pod panelem HDT
        private readonly PanelOkno _panelWalka = new PanelOkno("walka", J.T("Walka", "Combat"), 1652, 58, true, 232);
        private readonly PanelOkno _panelBuildy = new PanelOkno("buildy", "Build", 1652, 732, true, Kafelki.Szerokosc);
        private readonly PanelOkno _panelLobby = new PanelOkno("lobby", "Lobby", 12, 650, false, 198);
        private readonly PanelOkno _panelWybor = new PanelOkno("wybor", J.T("Ocena wyboru", "Choice rating"), 12, 300, false, 210);
        private readonly OknoPodgladu _podglad = new OknoPodgladu();
        private DispatcherTimer _timerPodgladu;
        private const double TempoX = 1652, TempoY = 216;
        private bool _tempoZapisane;
        private string _wybranyBuild;      // Id buildu wybranego do grania
        private string _graWyboru;         // gra, w ktorej go wybrano
        private int _symWalka = -1;
        private double[] _symWynik;
        private int _powiadomionoOWersji;
        private readonly bool _zaktualizowano;
        private DateTime _ostatniaMinuta = DateTime.MinValue;
        private string _kluczOpcji;
        private List<Tuple<string, Brush, bool>> _liniePanelu;

        public OknoTrenera(bool autostart, bool zaktualizowano)
        {
            _autostart = autostart;
            _zaktualizowano = zaktualizowano;
            // Krotka animacja powitalna przy recznym uruchomieniu
            if (!autostart && !zaktualizowano)
            {
                try { new OknoPowitania().Show(); }
                catch (Exception ex) { Pliki.Loguj("Powitanie: " + ex.Message); }
            }
            Title = "Trener Ustawki";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false; // Trener ma ikone w zasobniku (przy zegarze)
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            ShowActivated = false;

            _tresc = new StackPanel { Width = 232 };
            var ramka = Styl.Ramka(_tresc, new Thickness(11, 8, 11, 10));
            ramka.LayoutTransform = _skala;
            ramka.Cursor = Uklad.Zablokowane ? Cursors.Arrow : Cursors.SizeAll;
            Content = ramka;
            Uklad.ZmianaBlokady += delegate
            {
                ramka.Cursor = Uklad.Zablokowane ? Cursors.Arrow : Cursors.SizeAll;
                _ostatniWidok = null;    // przerysuj klodke w tytule
                if (_ikonaBlokada != null) _ikonaBlokada.Checked = Uklad.Zablokowane;
            };
            Uklad.Przywrocono += delegate { _tempoZapisane = false; UstawTempoDomyslnie(); };

            MouseLeftButtonDown += (s, e) =>
            {
                if (Licencja.Zablokowane) { Licencja.PokazOkno(); return; }
                if (Uklad.Zablokowane) return;
                try { DragMove(); _tempoZapisane = true; ZapiszPozycje(); }
                catch (Exception) { }
            };

            var menu = new ContextMenu();
            menu.Items.Add(Pozycja(J.T("Otwórz notatki", "Open notes"), OtworzNotatki));
            menu.Items.Add(Pozycja(J.T("Statystyki moich gier", "My game statistics"), PokazStatystyki));
            menu.Items.Add(new Separator());
            menu.Items.Add(Pozycja(J.T("Większy", "Larger"), delegate { ZmienSkale(0.1); }));
            menu.Items.Add(Pozycja("Mniejszy", delegate { ZmienSkale(-0.1); }));
            _menuAutostart = new MenuItem { Header = J.T("Uruchamiaj z Windows", "Start with Windows"), IsCheckable = true };
            _menuAutostart.Click += delegate
            {
                Autostart.Ustaw(_menuAutostart.IsChecked);
                _menuAutostart.IsChecked = Autostart.Wlaczony;
            };
            menu.Items.Add(_menuAutostart);
            menu.Items.Add(new Separator());
            menu.Items.Add(Pozycja(J.T("Zamknij Trenera", "Close Trener"), delegate { Close(); }));
            menu.Opened += delegate { _menuAutostart.IsChecked = Autostart.Wlaczony; };
            ContextMenu = menu;

            int poprzednia = Aktualizacje.PoprzedniaWersja;   // zapamietuje tez obecna wersje
            WczytajPozycje();
            WczytajNotatki(true);
            _czytnik.FolderZUstawien = _notatki.FolderLogow;
            _czytnik.Start();

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _timer.Tick += delegate { Odswiez(); };
            _timer.Start();
            // Podglad planszy rywala po najechaniu na tablice graczy - czesciej, zeby reagowal szybko
            _timerPodgladu = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            _timerPodgladu.Tick += delegate { SprawdzPodglad(); };
            _timerPodgladu.Start();
            Odswiez();

            UtworzIkone();
            Aktualizacje.Postep = (tekst, ulamek) => Dispatcher.BeginInvoke(new Action(() => PokazPostep(tekst, ulamek)));
            Aktualizacje.PoRecznymSprawdzeniu = tekst => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_ikona != null)
                    _ikona.ShowBalloonTip(5000, "Trener Ustawki", tekst, System.Windows.Forms.ToolTipIcon.Info);
                PowiadomOAktualizacji();
            }));
            Closed += delegate
            {
                _czytnik.Stop();
                if (_tempoZapisane) ZapiszPozycje();
                if (_ikona != null)
                {
                    _ikona.Visible = false;
                    _ikona.Dispose();
                }
                _strzalka.Close();
                Karty.Zapisz();
                Agonie.Zapisz();
                Efekty.Zapisz();
                _etykiety.Close();
                _znaczniki.Close();
                _panelBuildy.Close();
                _panelLobby.Close();
                _panelWalka.Close();
                _panelWybor.Close();
                _podglad.Close();
            };
        }

        private static MenuItem Pozycja(string tekst, Action akcja)
        {
            var mi = new MenuItem { Header = tekst };
            mi.Click += delegate { akcja(); };
            return mi;
        }

        private void ZmienSkale(double d)
        {
            _dodatkowaSkala = Math.Max(-0.5, Math.Min(1.5, _dodatkowaSkala + d));
            if (_tempoZapisane) ZapiszPozycje();
            try { File.WriteAllText(Pliki.Pozycja, "0;0;" + _dodatkowaSkala.ToString(CultureInfo.InvariantCulture)); }
            catch (Exception) { }
            _ostatniWidok = null;
        }

        // --- Odswiezanie ---

        private void Odswiez()
        {
            try
            {
                WczytajNotatki(false);
                var nowy = _czytnik.Pobierz(ref _wersja);
                if (nowy != null)
                {
                    NowaWalka(nowy);
                    _stan = nowy;
                }
                // W czasie animacji walki pokazujemy stan sprzed walki (bez spoilerow: zycie, koniec gry)
                _widok = WalkaNaEkranie() && _stanPrzedWalka != null ? _stanPrzedWalka : _stan;
                Bohaterowie.TrybDuo = _widok.Duo;
                // Aktualizacja moze wejsc w menu, w kolejce i przy wyborze bohatera; czekamy tylko w trakcie rund
                Aktualizacje.TrwaGra = _stan.WUstawce && !_stan.Zakonczona && _stan.Tura >= 1;

                if ((DateTime.Now - _ostatniaMinuta).TotalSeconds > 60)
                {
                    _ostatniaMinuta = DateTime.Now;
                    Bohaterowie.Odswiez();
                    Buildy.Odswiez();
                    Oceny.Odswiez();
                    Aktualizacje.Sprawdz(false);
                    PowiadomOAktualizacji();
                }

                bool blokada = Licencja.Zablokowane;   // po okresie probnym bez kodu: tylko informacja w Tempo
                PoKoncuGry();
                bool hsNaWierzchu = HearthstoneNaWierzchu() && !blokada;
                _strzalka.Aktualizuj(_notatki.Strzalka && hsNaWierzchu && !WalkaNaEkranie() && SugerujUlepszenie(_widok));
                _etykiety.Aktualizuj(hsNaWierzchu && _widok.WUstawce && _widok.Tura <= 0 && !_widok.Zakonczona && _widok.OpcjeWKolejnosci
                                     ? _widok.OpcjeBohatera : null);

                double sk = Math.Max(0.4, _notatki.Skala + _dodatkowaSkala);
                _skala.ScaleX = sk;
                _skala.ScaleY = sk;

                // Po recznym uruchomieniu okno widac przez 15 s; przy autostarcie od razu sie chowa
                bool widoczny = _notatki.ZawszeWidoczny || _zawszeZMenu || DateTime.Now < _pokazDo
                                || hsNaWierzchu
                                || (!_autostart && (DateTime.Now - _start).TotalSeconds < 15)
                                || (_zaktualizowano && (DateTime.Now - _start).TotalSeconds < 45);
                // Wybrany build obowiazuje tylko w grze, w ktorej go wybrano
                if (_wybranyBuild != null && _stan.StartGry != _graWyboru)
                    _wybranyBuild = null;
                Build wybrany = _wybranyBuild == null ? null : Buildy.Wszystkie.FirstOrDefault(b => b.Id == _wybranyBuild);
                AktualizujPartnera();
                bool sklep = hsNaWierzchu && !WalkaNaEkranie() && _stan.WUstawce && !_stan.Walka && !_stan.Zakonczona && _stan.Tura > 0;
                int[] ustawienie = sklep && _notatki.SymulatorWalki && _celUstawienia != null && _kluczPrzed != null && _ustawienieDla == _kluczPrzed
                                   ? _celUstawienia : null;
                _znaczniki.Aktualizuj(sklep ? _stan.Karczma : null, wybrany, _notatki, KartaDlaPartnera(), ustawienie,
                                      sklep ? NajlepszyZakup(_stan) : -1);

                if (blokada)
                {
                    _panelBuildy.Schowaj();
                    _panelLobby.Schowaj();
                    _panelWalka.Schowaj();
                    _panelWybor.Schowaj();
                    _podglad.Schowaj();
                    bool hs = HearthstoneNaWierzchu();
                    if (!(widoczny || hs))
                    {
                        if (Visibility == Visibility.Visible) Hide();
                        return;
                    }
                    UstawTempoDomyslnie();
                    if (Visibility != Visibility.Visible) Show();
                    Topmost = true;
                    Rysuj();
                    return;
                }
                if (!widoczny)
                {
                    if (Visibility == Visibility.Visible) Hide();
                    _panelBuildy.Schowaj();
                    _panelLobby.Schowaj();
                    _panelWalka.Schowaj();
                    _panelWybor.Schowaj();
                    return;
                }
                bool wGrze = _widok.WUstawce && _widok.Tura > 0 && !_widok.Zakonczona;
                // W czasie walki chowa sie tylko Tempo (Build, Walka i Lobby zostaja)
                bool walkaWidoczna = wGrze && WalkaNaEkranie();
                AktualizujPartnera();
                if (walkaWidoczna && !_zawszeZMenu)
                {
                    if (Visibility == Visibility.Visible) Hide();
                }
                else
                {
                    UstawTempoDomyslnie();
                    if (Visibility != Visibility.Visible)
                        Show();
                    Topmost = true;
                    Rysuj();
                }
                _panelBuildy.Pokaz(wGrze ? WierszeBuildow(_widok, wybrany) : null, sk);
                _panelLobby.Pokaz(wGrze ? WierszeLobby(_widok) : null, sk);
                _panelWalka.Pokaz(wGrze && _notatki.SymulatorWalki ? WierszeWalki(_stan) : null, sk);
                _panelWybor.Pokaz(hsNaWierzchu && _stan.WUstawce && !_stan.Zakonczona && _stan.Tura > 0 && !WalkaNaEkranie()
                                  ? WierszeWyboru(_stan) : null, sk);
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Odswiez: " + ex);
            }
        }

        private static readonly uint MojProces = (uint)Process.GetCurrentProcess().Id;

        private bool HearthstoneNaWierzchu()
        {
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero)
                return false;
            uint proces;
            GetWindowThreadProcessId(h, out proces);
            if (proces == MojProces)
                return true;   // ktores z okien Trenera (np. klikniety panel)
            var sb = new StringBuilder(64);
            GetWindowText(h, sb, sb.Capacity);
            return sb.ToString() == "Hearthstone";
        }

        private void Rysuj()
        {
            var linie = new List<Tuple<string, Brush, bool>>();
            var s = _widok;

            if (Licencja.Zablokowane)
            {
                linie.Add(L("TRENER USTAWKI", Zloty, true));
                linie.Add(L(J.T("Darmowy okres próbny się skończył (" + Licencja.DarmoweGry + " Ustawki).",
                                "Your free trial has ended (" + Licencja.DarmoweGry + " Battlegrounds games)."), Bialy, true));
                linie.Add(L(J.T("Pełna wersja: " + Licencja.Cena + " jednorazowo.", "Full version: " + Licencja.Cena + " one-time."), Zielony, false));
                linie.Add(L(J.T("Kliknij to okienko, żeby wpisać kod albo go kupić.", "Click this window to enter a code or buy one."), Szary, false));
            }
            else if (s.WUstawce && s.Tura <= 0 && s.OpcjeBohatera.Count > 0 && !s.Zakonczona)
            {
                RysujWyborBohatera(s, linie);
            }
            else if (!s.WUstawce || s.Tura <= 0)
            {
                linie.Add(L("TRENER USTAWKI", Zloty, true));
                string k = _czytnik.Komunikat;
                linie.Add(L(k ?? (s.WUstawce ? J.T("Wybierz bohatera...", "Pick your hero...") : J.T("Czekam na grę w Ustawce.", "Waiting for a Battlegrounds game.")), Szary, false));
            }
            else if (s.Zakonczona)
            {
                linie.Add(L("TRENER USTAWKI", Zloty, true));
                linie.Add(L(s.Miejsce > 0 ? J.T("Gra zakończona – miejsce ", "Game over – place ") + s.Miejsce + J.T(". Zapisane w historii.", ". Saved to history.") : J.T("Gra zakończona.", "Game over."), Szary, false));
                DodajSesje(s, linie);
                if (!Licencja.Aktywna)
                    linie.Add(L(J.T("Okres próbny: zostało darmowych Ustawek: " + Licencja.PozostaloDarmowych,
                                    "Free trial: games left: " + Licencja.PozostaloDarmowych), Pomaranczowy, false));
                linie.Add(L(J.T("Statystyki: prawy klik – Statystyki moich gier.", "Statistics: right-click – My game statistics."), Szary, false));
            }
            else
            {
                RysujGre(s, linie);
            }

            if (_zaktualizowano && (DateTime.Now - _start).TotalSeconds < 45)
            {
                var info = new List<Tuple<string, Brush, bool>>();
                info.Add(L(J.T("Zaktualizowano pomyślnie do wersji ", "Successfully updated to version ") + Aktualizacje.Wersja + "!", Zielony, true));
                var zmiany = Aktualizacje.CoNowego;
                foreach (var z in zmiany.Take(6))
                    info.Add(L("+ " + z, Zielony, false));
                if (zmiany.Length > 6)
                    info.Add(L(J.T("…i więcej: ikona przy zegarze → „Co nowego”.", "…and more: tray icon → “What's new”."), Szary, false));
                info.Add(L("", Bialy, false));
                linie.InsertRange(0, info);
            }

            if (Aktualizacje.DostepnaWersja > Aktualizacje.Wersja)
            {
                linie.Insert(0, L("", Bialy, false));
                linie.Insert(0, L(J.T("Nowa wersja Trenera (", "New Trener version (") + Aktualizacje.DostepnaWersja + J.T(") zainstaluje się sama po tej grze. Albo teraz: ikona przy zegarze → „Zaktualizuj teraz”.", ") will install itself after this game. Or now: tray icon → “Update now”."), Pomaranczowy, false));
            }

            string klucz = string.Join("\n", linie.Select(x => x.Item1).ToArray()) + _skala.ScaleX;
            if (klucz == _ostatniWidok)
                return;
            _ostatniWidok = klucz;

            _tresc.Children.Clear();
            foreach (var l in linie)
            {
                string t = l.Item1;
                if (t.Length == 0)
                    _tresc.Children.Add(new Border { Height = 6 });
                else if (t[0] == '\u0001')
                {
                    // "\u0001Poziom|3|Życie|28|Złoto|7"
                    var cz = t.Substring(1).Split('|');
                    int n = cz.Length / 2;
                    var et = new string[n]; var wa = new string[n]; var ko = new Brush[n];
                    for (int i = 0; i < n; i++) { et[i] = cz[2 * i]; wa[i] = cz[2 * i + 1]; }
                    if (n >= 2) ko[1] = ZycieKolor(wa[1]);
                    if (n >= 3) ko[2] = Zloty;
                    int zl, ul;
                    if (n >= 4) ko[3] = int.TryParse(wa[2], out zl) && int.TryParse(wa[3], out ul) && zl >= ul ? Zielony : Szary;
                    _tresc.Children.Add(Styl.Statystyki(et, wa, ko));
                }
                else if (ReferenceEquals(l.Item2, Zloty) && l.Item3 && t.StartsWith("TRENER USTAWKI", StringComparison.Ordinal))
                {
                    // "TRENER USTAWKI  -  tura 7  (walka)" -> tytul i dopisek
                    int k = t.IndexOf("  -  ", StringComparison.Ordinal);
                    _tresc.Children.Add(Styl.Tytul(k > 0 ? "Tempo" : t, k > 0 ? t.Substring(k + 5).Trim() : null, Styl.Klodka()));
                }
                else if (ReferenceEquals(l.Item2, Zloty) && l.Item3 && t == t.ToUpperInvariant())
                    _tresc.Children.Add(Styl.Sekcja(t));
                else
                    _tresc.Children.Add(new TextBlock
                    {
                        Text = t,
                        Foreground = l.Item2,
                        FontFamily = Styl.Tekstowa,
                        FontSize = 13,
                        FontWeight = l.Item3 ? FontWeights.SemiBold : FontWeights.Normal,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 1, 0, 1)
                    });
            }
        }

        private const string ZnakStat = "\u0001";

        private Brush ZycieKolor(string zycie)
        {
            int z;
            if (!int.TryParse(zycie, out z)) return Bialy;
            return z <= _notatki.ProgNiskiegoZycia ? Czerwony : Bialy;
        }

        private void RysujGre(StanGry s, List<Tuple<string, Brush, bool>> linie)
        {
            int poziom = Math.Max(1, s.Poziom);
            linie.Add(L("TRENER USTAWKI  -  tura " + s.Tura + (s.Walka ? J.T(" · walka", " · combat") : ""), Zloty, true));
            linie.Add(L(ZnakStat + J.T("Poziom|", "Tier|") + poziom + J.T("|Życie|", "|Health|") + (s.ZnamZycie ? s.Zycie.ToString() : "?") +
                        J.T("|Złoto|", "|Gold|") + (!s.Walka && s.Zloto >= 0 ? s.Zloto.ToString() : "–") +
                        (!s.Walka && s.KosztUlepszenia >= 0 && poziom < 6 ? J.T("|Ulepsz.|", "|Upgrade|") + s.KosztUlepszenia : ""), Bialy, false));

            DodajSesje(s, linie);

            // Rada o poziomie + zloto
            Brush kolor;
            string rada = RadaPoziomu(s, poziom, out kolor);
            linie.Add(L("", Bialy, false));
            foreach (var r in rada.Split('\n'))
                linie.Add(L(r, kolor, false));

            if (s.Plansza.Count > 0)
            {
                linie.Add(L("", Bialy, false));
                linie.Add(L(J.T("Twoja plansza: ", "Your board: ") + string.Join(", ",
                    s.Plansza.Select(p => p.Value + "x " + Nazwa(p.Key)).ToArray()), Bialy, false));
            }

            // Przypomnienie o niewykorzystanej mocy bohatera
            if (!s.Walka && s.MocDoUzycia)
                linie.Add(L(J.T("Moc bohatera jeszcze nieużyta w tej turze.", "Hero power not used yet this turn."), Niebieski, false));

            // Potrojne (tylko w karczmie)
            if (!s.Walka && s.Pary.Count > 0)
            {
                linie.Add(L(J.T("Do potrojenia (szukaj 3. kopii): ", "Triples (look for a 3rd copy): ") + string.Join(", ",
                    s.Pary.Select(p => p.Key).ToArray()), Niebieski, false));
            }

        }

        // --- Po skonczonej grze (gdy koniec jest juz na ekranie): prosba o opinie, koniec okresu probnego ---
        private string _koniecObsluzony;

        private void PoKoncuGry()
        {
            var s = _widok;
            if (s == null || !s.WUstawce || !s.Zakonczona || s.StartGry == null || s.StartGry == _koniecObsluzony)
                return;
            if (WalkaNaEkranie())
                return;
            _koniecObsluzony = s.StartGry;
            try
            {
                int gier = Historia.Wczytaj().Count;
                if (Licencja.Zablokowane)
                    Licencja.PokazOkno();
                else
                    Opinie.MozeZapytaj(gier);
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Po grze: " + ex.Message);
            }
        }

        // --- Ranking w biezacej sesji (z HDT) ---
        private void DodajSesje(StanGry s, List<Tuple<string, Brush, bool>> linie)
        {
            var ses = Ranking.Sesja(s.Duo);
            if (ses == null)
                return;
            int bilans = ses[0] - ses[1];
            int n = ses[2];
            string gier = J.EN ? (n == 1 ? "game" : "games")
                        : n == 1 ? "gra" : (n % 10 >= 2 && n % 10 <= 4 && (n % 100 < 12 || n % 100 > 14)) ? "gry" : "gier";
            linie.Add(L(J.T("Sesja: ", "Session: ") + (bilans > 0 ? "+" : bilans < 0 ? "−" : "±") + Math.Abs(bilans) + J.T(" MMR  (", " MMR  (") + n + " " + gier +
                        ":  ▲" + ses[0] + "  ▼" + ses[1] + ")", bilans >= 0 ? Zielony : Czerwony, true));
        }

        // --- Ocena wyboru w grze (czasoskoczna karczma, przedmioty): dane Firestone ---
        private List<Wiersz> WierszeWyboru(StanGry s)
        {
            var w = new List<Wiersz>();
            if (s.Wybor == null || s.Wybor.Count < 2)
                return w;
            // Przedmioty: srednie miejsce; inne karty: o ile lepiej koncza gracze, ktorzy ja zagrali
            var oceny = s.Wybor.Select(o =>
            {
                var p = Oceny.Przedmiot(o.Value);
                double? wartosc = p != null ? (double?)p.Srednia : null;
                bool przedmiot = p != null;
                if (!przedmiot)
                    wartosc = Oceny.Wplyw(o.Value);
                return new { Nazwa = o.Key, Wartosc = wartosc, Przedmiot = przedmiot };
            }).ToList();
            var znane = oceny.Where(o => o.Wartosc.HasValue).ToList();
            if (znane.Count == 0)
                return w;
            double najlepsza = znane.Min(o => o.Wartosc.Value);
            var pl = CultureInfo.GetCultureInfo("pl-PL");
            int nr = 0;
            foreach (var o in oceny)
            {
                nr++;
                string ocena;
                Brush kolor = Bialy;
                if (!o.Wartosc.HasValue)
                {
                    ocena = J.T("brak danych", "no data");
                    kolor = Szary;
                }
                else
                {
                    double v = o.Wartosc.Value;
                    ocena = o.Przedmiot ? J.T("śr. miejsce ", "avg. place ") + v.ToString("0.00", pl)
                          : v < 0 ? J.T("gracze kończą o ", "players finish ") + (-v).ToString("0.00", pl) + J.T(" wyżej", " places higher")
                          : J.T("gracze kończą o ", "players finish ") + v.ToString("0.00", pl) + J.T(" niżej", " places lower");
                    if (znane.Count >= 2 && Math.Abs(v - najlepsza) < 1e-9) kolor = Zielony;
                    else if (!o.Przedmiot && v > 0.05) kolor = Pomaranczowy;
                }
                bool naj = kolor == Zielony;
                w.Add(new Wiersz((naj ? "★ " : nr + ". ") + o.Nazwa, naj ? Zielony : Bialy, true) { Rozmiar = 13 });
                w.Add(new Wiersz("    " + ocena, kolor == Zielony ? Szary : kolor, false) { Rozmiar = 12 });
            }
            w.Add(new Wiersz(J.T("Kolejność jak na ekranie, od lewej. Dane: Firestone, ostatni tydzień.", "Same order as on screen, from the left. Data: Firestone, last week."), Szary, false) { Rozmiar = 11 });
            return w;
        }

        // --- Najlepszy zakup w turach 1-3 (dane Firestone: wplyw zagrania karty w danej turze) ---
        private int NajlepszyZakup(StanGry s)
        {
            if (s == null || s.Tura < 1 || s.Tura > 3 || s.Karczma == null || s.Karczma.Count == 0)
                return -1;
            int naj = -1;
            double najW = -0.05;   // pokazujemy tylko wyraznie dobra karte
            for (int i = 0; i < s.Karczma.Count; i++)
            {
                if (s.CzaryKarczmy != null && s.CzaryKarczmy.Contains(s.Karczma[i].Value))
                    continue;   // tylko stronnicy - zaklecia maja inne statystyki zagran
                var w = Oceny.WplywWTurze(s.Karczma[i].Value, s.Tura);
                if (w.HasValue && w.Value < najW)
                {
                    najW = w.Value;
                    naj = i;
                }
            }
            return naj;
        }

        // --- Podglad ostatniej znanej planszy rywala po najechaniu na tablice graczy ---
        private void SprawdzPodglad()
        {
            try
            {
                var s = _stan;
                Rect gra;
                if (s == null || Licencja.Zablokowane || !s.WUstawce || s.Zakonczona || s.Tura <= 0 || s.Tablica == null || s.Tablica.Count == 0
                    || !HearthstoneNaWierzchu() || !OknoStrzalki.ObszarGry(this, out gra) || gra.Height < 200)
                {
                    _podglad.Schowaj();
                    return;
                }
                PUNKT p;
                if (!GetCursorPos(out p))
                {
                    _podglad.Schowaj();
                    return;
                }
                double sx = 1, sy = 1;
                var src = PresentationSource.FromVisual(this);
                if (src != null && src.CompositionTarget != null)
                {
                    sx = src.CompositionTarget.TransformFromDevice.M11;
                    sy = src.CompositionTarget.TransformFromDevice.M22;
                }
                double rx = (p.X * sx - (gra.Left + gra.Width / 2)) / gra.Height;
                double ry = (p.Y * sy - gra.Top) / gra.Height;
                // Tablica graczy po lewej (zmierzona na ekranie 16:9): x od srodka w wysokosciach okna, y jako ulamek wysokosci
                const double Gora = 0.148, Dol = 0.845;   // zmierzone: solo 8 graczy co ~94 px, duo 4 druzyny (1080p)
                if (rx < -0.70 || rx > -0.53 || ry < Gora || ry >= Dol)
                {
                    _podglad.Schowaj();
                    return;
                }
                int sloty = s.Duo ? 4 : 8;
                double wys = (Dol - Gora) / sloty;
                int slot = Math.Min(sloty - 1, (int)((ry - Gora) / wys));
                int miejsce = slot + 1;
                var gracze = s.Tablica.Where(t => t.Miejsce == miejsce).OrderBy(t => t.Ja).ToList();
                if (gracze.Count == 0 || gracze.All(g => g.Ja))
                {
                    _podglad.Schowaj();
                    return;
                }
                var klucz = new StringBuilder();
                klucz.Append(miejsce).Append('|').Append(s.Tura);
                foreach (var g in gracze)
                {
                    MigawkaWalki m;
                    klucz.Append('|').Append(g.Karta);
                    if (s.PlanszeRywali.TryGetValue(g.Karta, out m))
                        klucz.Append(':').Append(m.Tura).Append(':').Append(m.Ich.Count);
                }
                if (_partner != null) klucz.Append("|p").Append(_partner.Tura);
                double x = gra.Left + gra.Width / 2 - 0.52 * gra.Height;
                double y = gra.Top + (Gora + slot * wys) * gra.Height;
                var stan = s;
                _podglad.Pokaz(klucz.ToString(), () => TrescPodgladu(stan, gracze), x, y, gra.Bottom);
            }
            catch (Exception ex)
            {
                _podglad.Schowaj();
                Pliki.Loguj("Podglad: " + ex.Message);
            }
        }

        private FrameworkElement TrescPodgladu(StanGry s, List<WpisTablicy> gracze)
        {
            var panel = new StackPanel { Width = Kafelki.Szerokosc };
            bool mojaDruzyna = gracze.Any(g => g.Ja);
            foreach (var g in gracze)
            {
                if (g.Ja)
                    continue;
                string nazwa = g.Nazwa;
                if (string.IsNullOrEmpty(nazwa) || (nazwa.IndexOf(' ') < 0 && nazwa.IndexOf('_') >= 0))
                    nazwa = mojaDruzyna ? "Partner" : J.T("Rywal", "Opponent");
                MigawkaWalki m = null;
                List<StronnikSym> plansza = null;
                if (mojaDruzyna && s.Duo)
                {
                    m = _partner;
                    if (m != null) plansza = m.Nasi;
                }
                else if (s.PlanszeRywali.TryGetValue(g.Karta, out m))
                    plansza = m.Ich;
                string dopisek = null;
                if (m != null)
                {
                    int ile = s.Tura - m.Tura;
                    dopisek = ile <= 0 ? J.T("ta tura", "this turn") : ile == 1 ? J.T("1 tura temu", "1 turn ago") : ile + (ile >= 2 && ile <= 4 ? J.T(" tury temu", " turns ago") : J.T(" tur temu", " turns ago"));
                }
                if (panel.Children.Count > 0)
                    panel.Children.Add(new Border { Height = 8 });
                panel.Children.Add(Styl.Tytul(nazwa, dopisek));
                if (plansza == null || plansza.Count == 0)
                {
                    panel.Children.Add(new TextBlock
                    {
                        Text = mojaDruzyna ? J.T("Brak planszy partnera z jego walki.", "No partner board from their combat yet.") : J.T("Jeszcze nie walczyliście – nie znam planszy.", "You haven't fought yet – board unknown."),
                        Foreground = Szary, FontFamily = Styl.Tekstowa, FontSize = 12, TextWrapping = TextWrapping.Wrap
                    });
                    continue;
                }
                foreach (var x in plansza.OrderBy(q => q.Pozycja))
                {
                    string id = x.Karta;
                    string baza = id != null && id.EndsWith("_G", StringComparison.Ordinal) ? id.Substring(0, id.Length - 2) : id;
                    string n = baza != null ? Karty.Nazwa(baza) : null;
                    panel.Children.Add(Kafelki.Stronnik(baza, (n ?? "?") + (id != baza ? J.T(" (złoty)", " (golden)") : ""), x.Atak, x.Zdrowie,
                                                        x.Tarcza, x.Prowokacja, x.Odrodzenie, x.Jad, x.Szal));
                }
            }
            return panel;
        }

        // --- Duo: plansza partnera (z jego ostatniej walki) ---
        private MigawkaWalki _partner;
        private string _partnerGra, _mojBohater;

        private void AktualizujPartnera()
        {
            var s = _stan;
            if (s == null || !s.WUstawce || !s.Duo)
            {
                _partner = null;
                return;
            }
            if (_partnerGra != s.StartGry)
            {
                _partner = null;
                _mojBohater = null;
                _partnerGra = s.StartGry;
            }
            // W czasie walki partnera Hearthstone podmienia nam bohatera - zapamietujemy naszego z fazy zakupow
            if (!s.Walka && !string.IsNullOrEmpty(s.Bohater))
                _mojBohater = s.Bohater;
            if (_mojBohater == null || s.Bitwy == null)
                return;
            foreach (var b in s.Bitwy)
                if (!string.IsNullOrEmpty(b.NaszBohater) && b.NaszBohater != _mojBohater && b.Nasi.Count > 0)
                    _partner = b;
        }

        // Glowne plemie partnera i ile ma takich stronnikow
        private KeyValuePair<string, int> PlemiePartnera()
        {
            var licz = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var m in _partner.Nasi)
            {
                var pl = m.Karta == null ? null : Karty.Plemiona(m.Karta);
                if (pl == null) continue;
                foreach (var p in pl)
                    if (p != "ALL" && p.Length > 0)
                    {
                        int n;
                        licz.TryGetValue(p, out n);
                        licz[p] = n + 1;
                    }
            }
            var naj = licz.OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.Ordinal).FirstOrDefault();
            return naj.Key == null ? new KeyValuePair<string, int>(null, 0) : naj;
        }

        // Dla strzalek w karczmie: czy karta jest plemienia, ktore zbiera partner (null = nie duo / nie wiemy)
        private Func<string, bool> KartaDlaPartnera()
        {
            if (_partner == null || _stan == null || !_stan.Duo)
                return null;
            var pp = PlemiePartnera();
            if (pp.Key == null || pp.Value < 2)
                return null;
            string plemie = pp.Key;
            var st = _stan;
            return id =>
            {
                var pl = Karty.Plemiona(id);
                KeyValuePair<string, string> widziana;
                if (pl == null && st.WidzianeKarty.TryGetValue(id, out widziana) && widziana.Value != null)
                    pl = widziana.Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                return pl != null && (pl.Contains(plemie) || pl.Contains("ALL"));
            };
        }

        // Czy karta pasuje partnerowi (jego plemie), a nam nie (nie nasze plemie i nie z wybranego buildu)
        private bool DlaPartnera(string karta, string plemiePartnera, StanGry s)
        {
            var pl = Karty.Plemiona(karta);
            if (pl == null || !pl.Contains(plemiePartnera))
                return false;
            if (s.GlownePlemie != null && (pl.Contains(s.GlownePlemie) || pl.Contains("ALL")))
                return false;
            Build wybrany = _wybranyBuild == null ? null : Buildy.Wszystkie.FirstOrDefault(b => b.Id == _wybranyBuild);
            return wybrany == null || !wybrany.Karty.Any(k => k.Id == karta);
        }

        private List<Wiersz> WierszePartnera(StanGry s)
        {
            var w = new List<Wiersz>();
            if (!s.Duo || _partner == null)
                return w;
            var pp = PlemiePartnera();
            w.Add(new Wiersz("PARTNER", Zloty, true));
            // Nazwy bohatera partnera czasem nie ma w logu (jest tylko numer karty)
            string kto = _partner.NaszBohater;
            if (string.IsNullOrEmpty(kto) || (kto.IndexOf(' ') < 0 && kto.IndexOf('_') >= 0))
                kto = "Partner";
            if (pp.Key == null || pp.Value < 2)
            {
                w.Add(new Wiersz(kto + J.T(": mieszana plansza", ": mixed board"), Szary, false) { Rozmiar = 12.5 });
                return w;
            }
            string plemie = Nazwa(pp.Key);
            w.Add(new Wiersz(kto + J.T(" zbiera: ", " collects: ") + plemie + " (" + pp.Value + "/" + _partner.Nasi.Count + ")", Niebieski, false) { Rozmiar = 12.5 });
            var reka = s.MojaReka.Distinct().Where(k => DlaPartnera(k, pp.Key, s)).Select(k => Karty.Nazwa(k)).Where(n => !string.IsNullOrEmpty(n)).Take(3).ToList();
            if (reka.Count > 0)
                w.Add(new Wiersz(J.T("Podaj partnerowi: ", "Pass to partner: ") + string.Join(", ", reka.ToArray()), Zielony, true) { Rozmiar = 12.5 });
            var karczma = s.Karczma.Select(k => k.Value).Distinct().Where(k => DlaPartnera(k, pp.Key, s)).Select(k => Karty.Nazwa(k)).Where(n => !string.IsNullOrEmpty(n)).Take(3).ToList();
            if (karczma.Count > 0)
                w.Add(new Wiersz(J.T("W karczmie dla partnera: ", "In tavern for partner: ") + string.Join(", ", karczma.ToArray()), Szary, false) { Rozmiar = 12.5 });
            return w;
        }

        // Lobby: plemiona w grze i co zbieraja rywale (plakietki)
        private List<Wiersz> WierszeLobby(StanGry s)
        {
            var w = new List<Wiersz>();
            if (s.PlemionaWGrze.Count > 0)
            {
                // Przy plemieniu: o ile karty tego plemienia w karczmie sa wzmocnione (atak/zdrowie)
                var plemiona = s.PlemionaWGrze.Select(p =>
                {
                    int[] wz;
                    bool jest = s.Wzmocnienia != null && s.Wzmocnienia.TryGetValue(p, out wz) && (wz[0] > 0 || wz[1] > 0);
                    string tekst = Nazwa(p);
                    if (jest)
                    {
                        s.Wzmocnienia.TryGetValue(p, out wz);
                        tekst += "  +" + wz[0] + "/+" + wz[1];
                    }
                    return Tuple.Create(tekst, jest);
                }).ToList();
                w.Add(new Wiersz(J.T("PLEMIONA W GRZE", "TRIBES IN GAME"), Zloty, true));
                w.Add(new Wiersz("T|" + string.Join(",", plemiona.Select(x => x.Item1).ToArray()), Bialy, false)
                {
                    Element = () => Styl.RzadPlakietek(plemiona.Select(x => Styl.Plakietka(x.Item1, x.Item2 ? Zielony : Bialy)).ToArray())
                });
                if (plemiona.Any(x => x.Item2))
                    w.Add(new Wiersz(J.T("Zielone: karty plemienia w karczmie mają +atak/+zdrowie.", "Green: that tribe's tavern cards have +attack/+health."), Szary, false) { Rozmiar = 11 });
            }

            var zbierane = s.Rywale.Where(r => r.GlownePlemie != null)
                                   .GroupBy(r => r.GlownePlemie)
                                   .Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))
                                   .OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.Ordinal)
                                   .ToList();
            if (zbierane.Count > 0)
            {
                string moje = s.GlownePlemie;
                var el = zbierane.Select(k => Tuple.Create(Nazwa(k.Key) + " ×" + k.Value, k.Key == moje && k.Value >= 1)).ToList();
                w.Add(new Wiersz(J.T("RYWALE ZBIERAJĄ", "OPPONENTS COLLECT"), Zloty, true));
                w.Add(new Wiersz("R|" + string.Join(",", el.Select(x => x.Item1 + x.Item2).ToArray()), Bialy, false)
                {
                    Element = () => Styl.RzadPlakietek(el.Select(x => Styl.Plakietka(x.Item1, x.Item2 ? Pomaranczowy : Niebieski)).ToArray())
                });
                if (moje != null)
                {
                    int ilu = zbierane.Where(k => k.Key == moje).Select(k => k.Value).FirstOrDefault();
                    if (ilu >= 2)
                        w.Add(new Wiersz(Nazwa(moje) + J.T(" zbiera też ", " is also collected by ") + ilu + J.T(" rywali – karty będą rzadsze.", " opponents – cards will be rarer."), Pomaranczowy, false) { Rozmiar = 12.5 });
                }
            }
            w.AddRange(WierszePartnera(s));
            return w;
        }

        private static Tuple<string, Brush, bool> L(string t, Brush b, bool pogrubiony)
        {
            return Tuple.Create(t, b, pogrubiony);
        }

        // Panel buildow (w stylu HDT): lista do wyboru albo kafelki kart wybranego buildu
        private List<Wiersz> WierszeBuildow(StanGry s, Build wybrany)
        {
            var w = new List<Wiersz>();
            if (!Buildy.MamDane)
                return w;
            if (wybrany != null)
            {
                var b0 = wybrany;
                w.Add(new Wiersz("B|" + b0.Id, Bialy, false)
                {
                    Element = () => Kafelki.Build(b0.Ocena, b0.Nazwa, J.T("trudność: ", "difficulty: ") + b0.TrudnoscPl, true)
                });
                foreach (var rola in new[] { "CORE", "ADDON" })
                {
                    var karty = wybrany.Karty.Where(k => k.Rola == rola || (rola == "ADDON" && k.Rola == "REWARD")).ToList();
                    if (karty.Count == 0) continue;
                    int mam = karty.Count(k => s.MojeKarty.Contains(k.Id));
                    w.Add(new Wiersz("", Bialy, false));
                    w.Add(new Wiersz((rola == "CORE" ? J.T("KLUCZOWE ", "CORE ") : J.T("DODATKI ", "ADDONS ")) + mam + "/" + karty.Count, rola == "CORE" ? Zloty : Szary, true) { Rozmiar = 12 });
                    var posortowane = karty.OrderBy(k2 => Karty.Poziom(k2.Id) == 0 ? 9 : Karty.Poziom(k2.Id)).ThenBy(k2 => k2.Nazwa).ToList();
                    foreach (var k in posortowane)
                    {
                        var kk = k;
                        bool ma = s.MojeKarty.Contains(k.Id);
                        bool wKarczmie = s.Karczma.Any(x => x.Value == k.Id);
                        bool kluczowa = rola == "CORE";
                        bool para = ma && s.Pary.Any(p => p.Key == kk.Nazwa);
                        int poziom = Karty.Poziom(k.Id);
                        var wk = new Wiersz("K|" + k.Id + "|" + ma + "|" + wKarczmie + "|" + poziom + "|" + para, Bialy, false);
                        wk.Element = () => Kafelki.Karta(kk.Id, kk.Nazwa, poziom, ma, wKarczmie, kluczowa, para);
                        wk.KartaId = k.Id;
                        w.Add(wk);
                    }
                }
                if (!string.IsNullOrEmpty(wybrany.KiedyWejsc))
                {
                    w.Add(new Wiersz("", Bialy, false));
                    w.Add(new Wiersz(J.T("Wejdź, gdy masz: ", "Go for it when you have: ") + wybrany.KiedyWejsc, Szary, false));
                }
                w.Add(new Wiersz("", Bialy, false));
                var odznacz = new Wiersz(J.T("× Zmień build", "× Change build"), Pomaranczowy, false);
                odznacz.Klik = () => { _wybranyBuild = null; };
                w.Add(odznacz);
                return w;
            }

            if (s.PlemionaWGrze.Count == 0)
            {
                w.Add(new Wiersz(J.T("Czekam na pierwszą karczmę...", "Waiting for the first tavern..."), Szary, false));
                return w;
            }
            var lista = Buildy.Dopasuj(s);
            if (lista.Count == 0)
                return w;
            w.Add(new Wiersz(J.T("Kliknij build, żeby go grać", "Click a build to play it") + (s.PlemionaWGrze.Count < 5 ? J.T(" (znane plemiona: ", " (known tribes: ") + s.PlemionaWGrze.Count + "/5)" : "") + ":",
                             Szary, false) { Rozmiar = 12 });
            foreach (var p in lista.Take(6))
            {
                var b = p.Build;
                string id = b.Id;
                string opis = b.TrudnoscPl + J.T("  ·  masz ", "  ·  you have ") + p.Mam + "/" + p.Wszystkich + J.T(" kluczowych", " core");
                var wiersz = new Wiersz("L|" + id + "|" + p.Mam, Bialy, false);
                bool dobry = p.Mam >= 2;
                wiersz.Element = () => Kafelki.Build(b.Ocena, b.Nazwa, opis, dobry);
                wiersz.Klik = () => { _wybranyBuild = id; _graWyboru = _stan.StartGry; };
                w.Add(wiersz);
            }
            return w;
        }

        // Panel walki: wszystkie walki z ostatniej rundy (w duo kilka). Hearthstone zapisuje walke w logu
        // od razu na jej poczatku, wiec pokazujemy wynik symulacji przez 45 s albo do pierwszego zakupu.
        private int _rundaBitew = -1;
        private DateTime _bitwyOd;
        private int _zlotoPrzyBitwie;
        private List<double[]> _wynikiBitew;

        private DateTime _walkaDo = DateTime.MinValue;
        private DateTime _zakonczonaOd = DateTime.MinValue;

        // Hearthstone zapisuje cala walke (i jej skutki) w logu od razu, zanim zacznie sie animacja.
        // Gdy pojawia sie nowa walka, zapamietujemy stan sprzed niej i szacujemy dlugosc animacji.
        private void NowaWalka(StanGry nowy)
        {
            if (nowy.Bitwy == null || nowy.Bitwy.Count == 0)
                return;
            int runda = nowy.Bitwy[0].Tura * 100 + nowy.Bitwy.Count;
            if (runda == _rundaBitew)
            {
                // Dalsze walki tej samej rundy mogly dojsc pozniej - wydluz czas, jesli trzeba
                return;
            }
            bool trwala = WalkaNaEkranie();
            _rundaBitew = runda;
            if (!trwala)
            {
                _bitwyOd = DateTime.Now;
                _stanPrzedWalka = _stan != null && _stan.WUstawce && !_stan.Zakonczona ? _stan : null;
                _zlotoPrzyBitwie = nowy.Zloto;
            }
            _wynikiBitew = nowy.Bitwy.Select(b => b.Nasi.Count > 0 && b.Ich.Count > 0 ? Symulator.Licz(b, 2000) : null).ToList();
            // Ok. 1,3 s na atak + wejscie i zakonczenie animacji
            int ataki = nowy.Bitwy.Sum(b => b.Ataki);
            double sekundy = Math.Max(10, Math.Min(90, 7 + 1.3 * ataki));
            _walkaDo = _bitwyOd.AddSeconds(sekundy);
        }

        // Czy animacja walki prawdopodobnie jeszcze trwa
        private bool WalkaNaEkranie()
        {
            // Dokladnie: Hearthstone zapisuje w logu (PowerTaskList), ktora ture wlasnie pokazuje
            var st = _stan;
            if (st != null && st.WUstawce && st.TurnNaEkranie > 0 && st.TurnLog > 0)
            {
                if (!st.Zakonczona)
                {
                    _zakonczonaOd = DateTime.MinValue;
                    return st.TurnNaEkranie % 2 == 0 || st.TurnNaEkranie < st.TurnLog;
                }
                // Koniec gry jest w logu od razu, a na ekranie dopiero po animacji ostatniej walki
                if (_zakonczonaOd == DateTime.MinValue)
                    _zakonczonaOd = DateTime.Now;
                return !st.KoniecNaEkranie && (DateTime.Now - _zakonczonaOd).TotalSeconds < 150;
            }
            if (DateTime.Now >= _walkaDo)
                return false;
            // Zakup w nastepnej turze (mniej zlota) = walka juz sie skonczyla
            if ((DateTime.Now - _bitwyOd).TotalSeconds > 3 && _stan != null && _stan.Zloto >= 0 && _stan.Zloto < _zlotoPrzyBitwie)
            {
                _walkaDo = DateTime.Now;
                return false;
            }
            return true;
        }

        private bool BitwyAktualne(StanGry s)
        {
            return s.Bitwy != null && s.Bitwy.Count > 0 && _wynikiBitew != null && WalkaNaEkranie();
        }

        private static string Proc(double x)
        {
            return Math.Round(x * 100).ToString(CultureInfo.InvariantCulture) + "%";
        }

        // Srednia z walk w tej rundzie (w duo kilka walk)
        private double[] SredniWynik()
        {
            var wyniki = _wynikiBitew.Where(r => r != null).ToList();
            if (wyniki.Count == 0)
                return null;
            var sr = new double[5];
            for (int i = 0; i < 5; i++)
                sr[i] = wyniki.Average(r => r[i]);
            return Kalibruj(sr);
        }

        // Poprawka z nauki na prawdziwych wynikach: symulator bywa zbyt pewny siebie
        private static double[] Kalibruj(double[] sr)
        {
            double w2 = Walki.Wygrana(sr[0]);
            double reszta = sr[1] + sr[2];
            double t2 = reszta > 0 ? sr[1] / reszta * (1 - w2) : 0;
            double l2 = Math.Max(0, 1 - w2 - t2);
            double e2 = sr[0] > 0 ? Math.Min(w2, sr[3] * w2 / sr[0]) : 0;
            double r2 = sr[2] > 0 ? Math.Min(l2, sr[4] * l2 / sr[2]) : 0;
            return new[] { w2, t2, l2, e2, r2 };
        }

        private string _kluczPrzed;
        private double[] _wynikPrzed;

        // Szanse przed walka (w karczmie): nasza plansza teraz vs ostatnia znana plansza nastepnego rywala
        private double[] WynikPrzedWalka(StanGry s)
        {
            var m = s.PrzedWalka;
            if (m == null || m.Nasi.Count == 0 || m.Ich.Count == 0)
                return null;
            var sb = new StringBuilder();
            sb.Append(m.Rywal).Append('|').Append(m.NaszPoziom).Append('|').Append(m.NaszeZycie).Append('|').Append(m.IchZycie).Append('|').Append(m.LimitObrazen).Append('|');
            foreach (var x in m.Nasi.Concat(m.Ich))
                sb.Append(x.Atak).Append(',').Append(x.Zdrowie).Append(',').Append(x.Pozycja).Append(x.Tarcza ? "t" : "").Append(x.Prowokacja ? "p" : "")
                  .Append(x.Odrodzenie ? "o" : "").Append(x.Jad ? "j" : "").Append(x.Szal ? "s" : "").Append(';');
            string klucz = sb.ToString();
            if (klucz != _kluczPrzed)
            {
                _kluczPrzed = klucz;
                _wynikPrzed = Kalibruj(Symulator.Licz(m, 1500));
            }
            return _wynikPrzed;
        }

        // Podpowiedz ustawienia stronnikow: szukamy zamian miejsc, ktore poprawiaja szanse (w tle)
        private string _kluczUstawienia;
        private volatile string _podpowiedzUstawienia;
        private volatile int[] _celUstawienia;      // dla stronnika na miejscu i+1: docelowe miejsce
        private volatile string _ustawienieDla;     // dla jakiej planszy (klucz) jest _celUstawienia

        private string PodpowiedzUstawienia(MigawkaWalki m)
        {
            if (m == null || m.Nasi.Count < 2 || m.Ich.Count == 0)
                return null;
            string klucz = _kluczPrzed;
            if (klucz != _kluczUstawienia)
            {
                _kluczUstawienia = klucz;
                _podpowiedzUstawienia = null;
                _celUstawienia = null;
                _ustawienieDla = null;
                var kopia = new MigawkaWalki
                {
                    Walka = m.Walka, Tura = m.Tura, NaszPoziom = m.NaszPoziom, IchPoziom = m.IchPoziom,
                    NaszeZycie = m.NaszeZycie, IchZycie = m.IchZycie, LimitObrazen = m.LimitObrazen,
                    Nasi = m.Nasi.OrderBy(x => x.Pozycja).Select(x => x.Kopia()).ToList(),
                    Ich = m.Ich.Select(x => x.Kopia()).ToList()
                };
                var watek = new System.Threading.Thread(() => LiczUstawienie(kopia, klucz));
                watek.IsBackground = true;
                watek.Priority = System.Threading.ThreadPriority.BelowNormal;
                watek.Start();
            }
            return _podpowiedzUstawienia;
        }

        private void LiczUstawienie(MigawkaWalki m, string klucz)
        {
            try
            {
                for (int i = 0; i < m.Nasi.Count; i++) m.Nasi[i].Pozycja = i + 1;
                double start = Symulator.Licz(m, 800)[0];
                double najlepsza = start;
                for (int krok = 0; krok < 3; krok++)
                {
                    int bi = -1, bj = -1;
                    double bw = najlepsza;
                    for (int i = 0; i < m.Nasi.Count; i++)
                        for (int j = i + 1; j < m.Nasi.Count; j++)
                        {
                            if (klucz != _kluczUstawienia)
                                return;   // plansza sie zmienila - liczy juz nowy watek
                            Zamien(m, i, j);
                            double p = Symulator.Licz(m, 800)[0];
                            Zamien(m, i, j);
                            if (p > bw + 0.02) { bw = p; bi = i; bj = j; }
                        }
                    if (bi < 0) break;
                    Zamien(m, bi, bj);
                    najlepsza = bw;
                }
                if (klucz != _kluczUstawienia)
                    return;
                if (najlepsza - start >= 0.05)
                {
                    // Numery docelowych miejsc pokazujemy na stronnikach na planszy; w okienku tylko krotka linia
                    _celUstawienia = m.Nasi.Select(x => x.Pozycja).ToArray();
                    _ustawienieDla = klucz;
                    _podpowiedzUstawienia = J.T("Lepsze ustawienie: +", "Better order: +") + Math.Round((najlepsza - start) * 100) + J.T(" pkt – przestaw stronników według numerów na planszy.", " pts – rearrange minions by the numbers on your board.");
                }
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Ustawienie: " + ex.Message);
            }
        }

        private static void Zamien(MigawkaWalki m, int i, int j)
        {
            int p = m.Nasi[i].Pozycja;
            m.Nasi[i].Pozycja = m.Nasi[j].Pozycja;
            m.Nasi[j].Pozycja = p;
        }

        // Okienko walki: szanse W/R/P jako pasek i szansa eliminacji (przed walka i po jej rozpoczeciu)
        private List<Wiersz> WierszeWalki(StanGry s)
        {
            var w = new List<Wiersz>();
            double[] r;
            string podpowiedz = null;
            bool stara = false;
            if (!BitwyAktualne(s))
            {
                if (s.Walka || WalkaNaEkranie())
                    return w;
                r = WynikPrzedWalka(s);
                if (r == null)
                    return w;
                stara = s.PrzedWalka.StaraPlansza > 2;
                w.Add(new Wiersz(J.T("Następna walka: ", "Next combat: ") + s.PrzedWalka.Rywal +
                                 (s.PrzedWalka.StaraPlansza > 1 ? J.T(" (plansza sprzed ", " (board from ") + s.PrzedWalka.StaraPlansza + J.T(" tur)", " turns ago)") : ""), Szary, false) { Rozmiar = 12 });
                if (stara)
                    w.Add(new Wiersz(J.T("Tylko szacunek – rywal mógł mocno zmienić planszę.", "Estimate only – the opponent may have changed their board a lot."), Pomaranczowy, false) { Rozmiar = 11.5 });
                podpowiedz = PodpowiedzUstawienia(s.PrzedWalka);
            }
            else
            {
                r = SredniWynik();
                if (r == null)
                    return w;
            }
            var rr = r;
            bool szary = stara;
            w.Add(new Wiersz("P|" + Proc(r[0]) + Proc(r[1]) + Proc(r[2]) + szary, Bialy, false)
            {
                Element = () => { var e = Styl.PasekWalki(rr[0], rr[1], rr[2]); if (szary) e.Opacity = 0.45; return e; }
            });
            w.Add(new Wiersz("E|" + Proc(r[3]) + "|" + Proc(r[4]), Bialy, false)
            {
                Element = () => Styl.RzadPlakietek(
                    Styl.Plakietka(J.T("Eliminacja ", "Lethal ") + Proc(rr[3]), rr[3] >= 0.5 ? Zielony : Szary),
                    rr[4] > 0.005 ? Styl.Plakietka(J.T("Ryzyko ", "Risk ") + Proc(rr[4]), Czerwony) : null)
            });
            if (podpowiedz != null)
                w.Add(new Wiersz(podpowiedz, Niebieski, false) { Rozmiar = 12 });
            return w;
        }

        private void PokazPoradnik()
        {
            try
            {
                if (!Buildy.MamDane)
                {
                    Buildy.Odswiez();
                    MessageBox.Show(J.T("Pobieram listę buildów – spróbuj za chwilę (potrzebny internet).", "Downloading the build list – try again in a moment (internet needed)."), "Trener Ustawki");
                    return;
                }
                Directory.CreateDirectory(Pliki.Folder);
                string plik = Path.Combine(Pliki.Folder, "buildy.html");
                File.WriteAllText(plik, Buildy.Html(_stan), new UTF8Encoding(true));
                Process.Start(new ProcessStartInfo(plik) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Poradnik: " + ex);
            }
        }

        // Okienko z paskiem postepu aktualizacji
        private Window _oknoPostepu;
        private TextBlock _tekstPostepu;
        private ProgressBar _pasekPostepu;

        private void PokazPostep(string tekst, double ulamek)
        {
            try
            {
                if (tekst == null)
                {
                    if (_oknoPostepu != null) _oknoPostepu.Close();
                    _oknoPostepu = null;
                    return;
                }
                if (_oknoPostepu == null)
                {
                    _tekstPostepu = new TextBlock { Foreground = Bialy, FontSize = 15, FontFamily = Styl.Tekstowa, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14), MaxWidth = 480 };
                    _pasekPostepu = new ProgressBar { Height = 10, Width = 480, BorderThickness = new Thickness(0), Minimum = 0, Maximum = 1,
                                                      Foreground = new SolidColorBrush(Color.FromRgb(232, 192, 74)),
                                                      Background = Styl.TloKafelka };
                    var panel = new StackPanel();
                    panel.Children.Add(new TextBlock { Text = J.T("AKTUALIZACJA TRENERA USTAWKI", "UPDATING TRENER USTAWKI"), Foreground = Zloty, FontFamily = Styl.Tytulowa, FontWeight = FontWeights.Bold, FontSize = 20, Margin = new Thickness(0, 0, 0, 12) });
                    panel.Children.Add(_tekstPostepu);
                    panel.Children.Add(_pasekPostepu);
                    _oknoPostepu = new Window
                    {
                        WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, Topmost = true,
                        ShowInTaskbar = false, ShowActivated = false, ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.WidthAndHeight,
                        Content = Styl.Ramka(panel, new Thickness(28, 22, 28, 26))
                    };
                    _oknoPostepu.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                    _oknoPostepu.Show();
                }
                _tekstPostepu.Text = tekst;
                _pasekPostepu.IsIndeterminate = ulamek < 0;
                if (ulamek >= 0) _pasekPostepu.Value = ulamek;
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Postep: " + ex.Message);
            }
        }

        private void PokazZmiany()
        {
            try
            {
                Directory.CreateDirectory(Pliki.Folder);
                string plik = Path.Combine(Pliki.Folder, "co_nowego.txt");
                File.WriteAllText(plik, Aktualizacje.HistoriaZmian(), new UTF8Encoding(true));
                Process.Start("notepad.exe", "\"" + plik + "\"");
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Co nowego: " + ex.Message);
            }
        }

        private void PowiadomOAktualizacji()
        {
            int nowa = Aktualizacje.DostepnaWersja;
            if (_ikonaAktualizacja != null)
                _ikonaAktualizacja.Text = nowa > Aktualizacje.Wersja
                    ? J.T("Zaktualizuj teraz do wersji ", "Update now to version ") + nowa + J.T(" (restart Trenera)", " (restarts Trener)")
                    : J.T("Sprawdź aktualizacje (wersja ", "Check for updates (version ") + Aktualizacje.Wersja + ")";
            if (nowa > Aktualizacje.Wersja && nowa != _powiadomionoOWersji && _ikona != null)
            {
                _powiadomionoOWersji = nowa;
                _ikona.ShowBalloonTip(10000, J.T("Nowa wersja Trenera Ustawki (", "New Trener Ustawki version (") + nowa + ")",
                    J.T("Kliknij tutaj, żeby zaktualizować teraz - Trener zrestartuje się za kilka sekund. ", "Click here to update now – Trener will restart in a few seconds. ") +
                    J.T("Możesz też poczekać: zainstaluje się sam po tej grze (w menu, w kolejce albo przy wyborze bohatera).", "Or wait: it installs itself after this game (in the menu, in queue or at hero pick)."),
                    System.Windows.Forms.ToolTipIcon.Info);
                _ostatniWidok = null;
            }
        }

        // Strzalka: jestes za planem, stac Cie na ulepszenie i nie masz malo zycia
        private bool SugerujUlepszenie(StanGry s)
        {
            if (s == null || !s.WUstawce || s.Zakonczona || s.Tura <= 0 || s.Walka)
                return false;
            int poziom = Math.Max(1, s.Poziom);
            if (poziom >= 6 || s.KosztUlepszenia < 0 || s.Zloto < s.KosztUlepszenia)
                return false;
            if (s.ZnamZycie && s.Zycie <= _notatki.ProgNiskiegoZycia)
                return false;
            return poziom < PlanNaKoniecTury(s.Tura);
        }

        private static string Plemiona(IEnumerable<string> p)
        {
            return string.Join(", ", p.Select(x => Nazwa(x)).ToArray());
        }

        private void RysujWyborBohatera(StanGry s, List<Tuple<string, Brush, bool>> linie)
        {
            string klucz = string.Join("|", s.OpcjeBohatera.Select(o => o.Value).ToArray()) + "|" + Bohaterowie.MamDane + "|" + s.Duo;
            if (klucz == _kluczOpcji && _liniePanelu != null)
            {
                linie.AddRange(_liniePanelu);
                return;
            }

            var nowe = new List<Tuple<string, Brush, bool>>();
            nowe.Add(L(J.T("TRENER USTAWKI  -  wybór bohatera", "TRENER USTAWKI  -  hero pick"), Zloty, true));
            List<WpisHistorii> historia;
            try { historia = Historia.Wczytaj(); }
            catch (Exception) { historia = new List<WpisHistorii>(); }

            var opcje = s.OpcjeBohatera
                .Select(o => new { Nazwa = o.Key, Stat = Bohaterowie.Znajdz(o.Value) })
                .OrderBy(o => o.Stat == null ? 99 : o.Stat.SrednieMiejsce)
                .ToList();

            if (!Bohaterowie.MamDane)
                nowe.Add(L(J.T("Pobieram statystyki bohaterów... (potrzebny internet)", "Downloading hero statistics... (internet needed)"), Szary, false));

            int nr = 0;
            foreach (var o in opcje)
            {
                nr++;
                nowe.Add(L("", Bialy, false));
                if (o.Stat == null)
                {
                    nowe.Add(L(nr + ". " + o.Nazwa + J.T("  -  brak danych", "  -  no data"), Bialy, true));
                }
                else
                {
                    Brush kolor = nr == 1 ? Zielony : o.Stat.SrednieMiejsce <= (s.Duo ? 2.3 : 4.2) ? Bialy : Pomaranczowy;
                    nowe.Add(L(nr + ". " + o.Nazwa + J.T("  -  śr. miejsce ", "  -  avg. place ") +
                               o.Stat.SrednieMiejsce.ToString("0.00", CultureInfo.GetCultureInfo("pl-PL")), kolor, true));
                    var lepsze = o.Stat.WplywPlemion.Where(k => k.Value < 0).OrderBy(k => k.Value).Take(3).Select(k => k.Key).ToList();
                    var gorsze = o.Stat.WplywPlemion.Where(k => k.Value >= 0.03).OrderByDescending(k => k.Value).Take(2).Select(k => k.Key).ToList();
                    if (lepsze.Count > 0)
                        nowe.Add(L(J.T("    najlepiej z: ", "    best with: ") + Plemiona(lepsze), Bialy, false));
                    if (gorsze.Count > 0)
                        nowe.Add(L(J.T("    słabiej z: ", "    weaker with: ") + Plemiona(gorsze), Szary, false));
                }
                var moje = historia.Where(h => h.Tryb == (s.Duo ? "duo" : "solo") && string.Equals(h.Bohater, o.Nazwa, StringComparison.OrdinalIgnoreCase)).ToList();
                if (moje.Count > 0)
                    nowe.Add(L(J.T("    Twoje gry: ", "    Your games: ") + moje.Count + J.T(", śr. miejsce ", ", avg. place ") +
                               moje.Average(h => h.Miejsce).ToString("0.0", CultureInfo.GetCultureInfo("pl-PL")), Niebieski, false));
            }

            nowe.Add(L("", Bialy, false));
            nowe.Add(L(J.T("Porównaj plemiona z banerem gry. Dane: Firestone", "Compare tribes with the game banner. Data: Firestone") + (s.Duo ? " (duo)" : "") + J.T(", ostatni patch", ", last patch") +
                       (Bohaterowie.Aktualnosc != null ? " (" + Bohaterowie.Aktualnosc + ")" : "") + ".", Szary, false));

            _kluczOpcji = klucz;
            _liniePanelu = nowe;
            linie.AddRange(nowe);
        }

        // Poziom, ktory wedlug planu powinienes miec NA KONIEC danej tury
        private static int PlanNaKoniecTury(int tura)
        {
            if (tura <= 1) return 1;
            if (tura <= 4) return 2;
            if (tura <= 6) return 3;
            if (tura <= 8) return 4;
            if (tura <= 10) return 5;
            return 6;
        }

        private static string Stronnicy(int n)
        {
            if (n == 1) return J.T("1 stronnika", "1 minion");
            return n + J.T(" stronników", " minions");
        }

        private string RadaPoziomu(StanGry s, int poziom, out Brush kolor)
        {
            int niskie = _notatki.ProgNiskiegoZycia;
            int wysokie = _notatki.ProgWysokiegoZycia;
            int plan = PlanNaKoniecTury(s.Tura);
            string planTekst = J.T("Plan: poziom ", "Plan: tier ") + plan + J.T(" do końca tej tury.", " by the end of this turn.");

            // Informacja o koszcie ulepszenia (tylko w karczmie, gdy znamy koszt i zloto)
            string kosztTekst = null;
            bool stac = false;
            if (!s.Walka && s.KosztUlepszenia >= 0 && s.Zloto >= 0 && poziom < 6)
            {
                int koszt = s.KosztUlepszenia;
                if (s.Zloto >= koszt)
                {
                    stac = true;
                    int reszta = s.Zloto - koszt;
                    int kupisz = reszta / _notatki.KosztStronnika;
                    kosztTekst = J.T("Po ulepszeniu zostanie ", "After upgrading you keep ") + reszta + " zł"
                                 + (kupisz > 0 ? " = " + Stronnicy(kupisz) + "." : J.T(" (bez zakupów).", " (no buys)."));
                }
            }

            string rada;
            if (poziom >= 6)
            {
                kolor = Zielony;
                rada = J.T("Masz maksymalny poziom. Wzmacniaj planszę.", "You are at max tier. Strengthen your board.");
            }
            else if (s.ZnamZycie && s.Zycie <= niskie)
            {
                kolor = Czerwony;
                rada = planTekst + J.T("\nMało życia (", "\nLow health (") + s.Zycie + J.T("): najpierw wzmocnij planszę.\nPodnoś poziom tylko, jeśli od razu da to silniejszą planszę.", "): strengthen your board first.\nLevel up only if it gives a stronger board right away.");
            }
            else if (poziom > plan)
            {
                kolor = Zielony;
                rada = planTekst + J.T("\nJesteś przed planem – odświeżaj i wzmacniaj planszę.", "\nYou are ahead of plan – roll and strengthen your board.");
            }
            else if (poziom == plan)
            {
                kolor = Zielony;
                rada = planTekst + J.T("\nJesteś zgodnie z planem.", "\nYou are on plan.");
                if (s.ZnamZycie && s.Zycie >= wysokie)
                    rada += J.T("\nDużo życia – możesz rozważyć szybszy poziom.", "\nHigh health – you can consider leveling faster.");
            }
            else
            {
                kolor = Pomaranczowy;
                int roznica = plan - poziom;
                rada = planTekst + J.T("\nJesteś ", "\nYou are ") + roznica + (roznica == 1 ? J.T(" poziom", " tier") : J.T(" poziomy", " tiers")) + J.T(" za planem", " behind plan");
                rada += stac ? J.T(" – stać cię na ulepszenie, podnieś w tej turze.", " – you can afford it, level up this turn.") : J.T(" – rozważ podniesienie w tej turze.", " – consider leveling this turn.");
                if (s.ZnamZycie && s.Zycie < wysokie)
                    rada += J.T("\nŻycia średnio: podnoś, jeśli plansza wygrywa walki.", "\nMedium health: level up if your board wins fights.");
            }

            if (kosztTekst != null)
                rada += "\n" + kosztTekst;
            return rada;
        }

        public static string Nazwa(string plemie)
        {
            switch (plemie)
            {
                case "BEAST": return J.T("Bestie", "Beasts");
                case "DEMON": return J.T("Demony", "Demons");
                case "DRAGON": return J.T("Smoki", "Dragons");
                case "ELEMENTAL": return J.T("Żywiołaki", "Elementals");
                case "MECH": return J.T("Mechy", "Mechs");
                case "MURLOC": return J.T("Murloki", "Murlocs");
                case "NAGA": return J.T("Nagi", "Nagas");
                case "PIRATE": return J.T("Piraci", "Pirates");
                case "QUILBOAR": return J.T("Kolczozwierze", "Quilboar");
                case "UNDEAD": return J.T("Nieumarli", "Undead");
                case "ABERRATION": return J.T("Aberracje", "Aberrations");
                case "":
                case null: return J.T("mieszana", "mixed");
                default: return plemie.Substring(0, 1) + plemie.Substring(1).ToLowerInvariant();
            }
        }

        // --- Ikona w zasobniku (pasek zadan, przy zegarze) ---

        private void UtworzIkone()
        {
            try
            {
                var menu = new System.Windows.Forms.ContextMenuStrip();

                var pokaz = new System.Windows.Forms.ToolStripMenuItem(J.T("Pokaż okienko Trenera", "Show Trener window"));
                pokaz.Font = new System.Drawing.Font(pokaz.Font, System.Drawing.FontStyle.Bold);
                pokaz.Click += delegate { PokazNaChwile(); };
                menu.Items.Add(pokaz);

                _ikonaZawsze = new System.Windows.Forms.ToolStripMenuItem(J.T("Zawsze widoczne (też poza grą)", "Always visible (also outside games)"));
                _ikonaZawsze.Click += delegate
                {
                    _zawszeZMenu = !_zawszeZMenu;
                    _ikonaZawsze.Checked = _zawszeZMenu;
                    Odswiez();
                };
                menu.Items.Add(_ikonaZawsze);

                menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
                var notatki = new System.Windows.Forms.ToolStripMenuItem(J.T("Otwórz notatki", "Open notes"));
                notatki.Click += delegate { OtworzNotatki(); };
                menu.Items.Add(notatki);
                var stat = new System.Windows.Forms.ToolStripMenuItem(J.T("Statystyki moich gier", "My game statistics"));
                stat.Click += delegate { PokazStatystyki(); };
                menu.Items.Add(stat);
                var poradnik = new System.Windows.Forms.ToolStripMenuItem(J.T("Poradnik buildów", "Build guide"));
                poradnik.Click += delegate { PokazPoradnik(); };
                menu.Items.Add(poradnik);
                var zmiany = new System.Windows.Forms.ToolStripMenuItem(J.T("Co nowego (wersja ", "What's new (version ") + Aktualizacje.Wersja + ")");
                zmiany.Click += delegate { PokazZmiany(); };
                menu.Items.Add(zmiany);

                _ikonaAutostart = new System.Windows.Forms.ToolStripMenuItem(J.T("Uruchamiaj z Windows", "Start with Windows"));
                _ikonaAutostart.Click += delegate
                {
                    Autostart.Ustaw(!Autostart.Wlaczony);
                    _ikonaAutostart.Checked = Autostart.Wlaczony;
                };
                menu.Items.Add(_ikonaAutostart);

                var strz = new System.Windows.Forms.ToolStripMenuItem(J.T("Ustaw strzałkę ulepszenia", "Calibrate the upgrade arrow"));
                strz.Click += delegate { _strzalka.ZacznijKalibracje(); };
                menu.Items.Add(strz);
                _ikonaBlokada = new System.Windows.Forms.ToolStripMenuItem(J.T("Zablokuj okienka (nie da się ich przesunąć)", "Lock windows (cannot be moved)")) { Checked = Uklad.Zablokowane };
                _ikonaBlokada.Click += delegate { Dispatcher.BeginInvoke(new Action(() => Uklad.UstawBlokade(!Uklad.Zablokowane))); };
                menu.Items.Add(_ikonaBlokada);
                var licencja = new System.Windows.Forms.ToolStripMenuItem(J.T("Pełna wersja / wpisz kod…", "Full version / enter code…"));
                licencja.Click += delegate { Dispatcher.BeginInvoke(new Action(Licencja.PokazOkno)); };
                menu.Items.Add(licencja);
                if (Opinie.Wlaczone)
                {
                    var opinia = new System.Windows.Forms.ToolStripMenuItem(J.T("Wyślij opinię…", "Send feedback…"));
                    opinia.Click += delegate { Dispatcher.BeginInvoke(new Action(Opinie.PokazOkno)); };
                    menu.Items.Add(opinia);
                }
                var jezyk = new System.Windows.Forms.ToolStripMenuItem(J.EN ? "Język: polski" : "Language: English");
                jezyk.Click += delegate
                {
                    J.Ustaw(!J.EN);
                    jezyk.Text = J.EN ? "Język: polski" : "Language: English";
                    MessageBox.Show(J.T("Język zmieniony. Uruchom Trenera ponownie, żeby zmienić wszystkie napisy (menu ikony też).",
                                        "Language changed. Restart Trener to switch all texts (including this menu)."), "Trener Ustawki");
                    _ostatniWidok = null;
                };
                menu.Items.Add(jezyk);
                var uklad = new System.Windows.Forms.ToolStripMenuItem(J.T("Przywróć domyślny układ okienek", "Restore default window layout"));
                uklad.Click += delegate { Dispatcher.BeginInvoke(new Action(Uklad.Przywroc)); };
                menu.Items.Add(uklad);

                _ikonaAktualizacja = new System.Windows.Forms.ToolStripMenuItem(J.T("Sprawdź aktualizacje (wersja ", "Check for updates (version ") + Aktualizacje.Wersja + ")");
                _ikonaAktualizacja.Enabled = Aktualizacje.Wlaczone;
                _ikonaAktualizacja.Click += delegate
                {
                    Aktualizacje.Sprawdz(true);
                    _ikonaAktualizacja.Text = Aktualizacje.DostepnaWersja > Aktualizacje.Wersja
                        ? J.T("Instaluję wersję ", "Installing version ") + Aktualizacje.DostepnaWersja + "..." : "Sprawdzam...";
                };
                menu.Items.Add(_ikonaAktualizacja);

                menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
                var instalator = new System.Windows.Forms.ToolStripMenuItem(J.T("Zapisz instalator na pulpicie (dla znajomych)", "Save installer to desktop (for friends)"));
                instalator.Click += delegate { Dispatcher.BeginInvoke(new Action(Instalator.ZapiszInstalatorNaPulpicie)); };
                menu.Items.Add(instalator);
                var odinstaluj = new System.Windows.Forms.ToolStripMenuItem(J.T("Odinstaluj Trenera…", "Uninstall Trener…"));
                odinstaluj.Click += delegate { Dispatcher.BeginInvoke(new Action(() => { if (Instalator.Odinstaluj()) Close(); })); };
                menu.Items.Add(odinstaluj);

                var zamknij = new System.Windows.Forms.ToolStripMenuItem(J.T("Zamknij Trenera", "Close Trener"));
                zamknij.Click += delegate { Close(); };
                menu.Items.Add(zamknij);

                menu.Opening += delegate
                {
                    _ikonaAutostart.Checked = Autostart.Wlaczony;
                    _ikonaZawsze.Checked = _zawszeZMenu;
                    _ikonaBlokada.Checked = Uklad.Zablokowane;
                };

                _ikona = new System.Windows.Forms.NotifyIcon
                {
                    Icon = IkonaProgramu(),
                    Text = J.T("Trener Ustawki (prawy klik: menu)", "Trener Ustawki (right-click: menu)"),
                    ContextMenuStrip = menu,
                    Visible = true
                };
                _ikona.DoubleClick += delegate { PokazNaChwile(); };
                // Klikniecie w powiadomienie o nowej wersji = aktualizuj teraz
                _ikona.BalloonTipClicked += delegate
                {
                    if (Aktualizacje.DostepnaWersja > Aktualizacje.Wersja)
                        Aktualizacje.Sprawdz(true);
                };

                bool logi = LogiHearthstone.Wlacz();
                if (logi)
                    _ikona.ShowBalloonTip(8000, "Trener Ustawki",
                        J.T("Włączyłem zapis logu gry w Hearthstone. Jeśli gra jest włączona, uruchom ją ponownie.", "I enabled Hearthstone game logging. If the game is running, restart it."),
                        System.Windows.Forms.ToolTipIcon.Info);
                else if (_zaktualizowano)
                {
                    string opis = J.T("Co nowego: ", "What's new: ") + string.Join(" ", Aktualizacje.CoNowego);
                    if (opis.Length > 250) opis = opis.Substring(0, 247) + "...";
                    _ikona.ShowBalloonTip(10000, J.T("Zaktualizowano pomyślnie do wersji ", "Successfully updated to version ") + Aktualizacje.Wersja, opis,
                        System.Windows.Forms.ToolTipIcon.Info);
                }
                else if (!_autostart)
                    _ikona.ShowBalloonTip(4000, J.T("Trener Ustawki działa", "Trener Ustawki is running"),
                        J.T("Ikona Trenera jest tutaj, przy zegarze. Prawy klik: menu i zamykanie.", "Trener's icon is here, next to the clock. Right-click: menu and exit."),
                        System.Windows.Forms.ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Ikona: " + ex);
            }
        }

        private void PokazNaChwile()
        {
            _pokazDo = DateTime.Now.AddSeconds(20);
            Odswiez();
        }

        // Ikona programu (zlota tarcza z T) zapisana przy budowaniu obok exe; zapasowo rysowana
        private static System.Drawing.Icon IkonaProgramu()
        {
            try
            {
                string plik = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ikona.ico");
                if (File.Exists(plik))
                    return new System.Drawing.Icon(plik, System.Windows.Forms.SystemInformation.SmallIconSize);
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Ikona programu: " + ex.Message);
            }
            // Instalacja z jednego pliku nie ma jeszcze ikona.ico - bierzemy ikone wbudowana w exe
            try
            {
                var wbudowana = System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
                if (wbudowana != null)
                    return new System.Drawing.Icon(wbudowana, System.Windows.Forms.SystemInformation.SmallIconSize);
            }
            catch (Exception) { }
            return NarysujIkone();
        }

        // Prosta ikona: zlote kolko z litera T
        private static System.Drawing.Icon NarysujIkone()
        {
            using (var bmp = new System.Drawing.Bitmap(32, 32))
            {
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                using (var tlo = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(232, 192, 74)))
                using (var obwodka = new System.Drawing.Pen(System.Drawing.Color.FromArgb(120, 90, 20), 2))
                using (var czcionka = new System.Drawing.Font("Segoe UI", 17, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel))
                using (var format = new System.Drawing.StringFormat { Alignment = System.Drawing.StringAlignment.Center, LineAlignment = System.Drawing.StringAlignment.Center })
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.FillEllipse(tlo, 1, 1, 29, 29);
                    g.DrawEllipse(obwodka, 1, 1, 29, 29);
                    g.DrawString("T", czcionka, System.Drawing.Brushes.Black, new System.Drawing.RectangleF(0, 1, 32, 32), format);
                }
                return System.Drawing.Icon.FromHandle(bmp.GetHicon());
            }
        }

        // --- Statystyki ---

        private void PokazStatystyki()
        {
            try
            {
                var gry = Historia.Wczytaj();
                if (gry.Count == 0)
                {
                    MessageBox.Show(J.T("Nie ma jeszcze zapisanych gier.\n\nTrener zapisuje każdą skończoną grę w Ustawce. Przy pierwszym uruchomieniu wczytuje też gry ze starszych logów Hearthstone – to może potrwać kilka minut.", "No saved games yet.\n\nTrener saves every finished Battlegrounds game. On first start it also reads games from older Hearthstone logs – this may take a few minutes."), "Trener Ustawki");
                    return;
                }
                Directory.CreateDirectory(Pliki.Folder);
                // Osobne strony dla zwyklej Ustawki i duo (miejsca w duo sa 1-4)
                var solo = gry.Where(g => g.Tryb != "duo").ToList();
                var duo = gry.Where(g => g.Tryb == "duo").ToList();
                string plikDuo = Path.Combine(Pliki.Folder, "statystyki_duo.html");
                string styl = "style='display:inline-block;margin:6px 0 14px;color:#e8c04a'";
                if (solo.Count > 0)
                    File.WriteAllText(Pliki.Statystyki, Statystyki.Html(solo, "Ustawka – statystyki",
                        duo.Count > 0 ? "<a " + styl + " href='statystyki_duo.html'>→ Statystyki duo (" + duo.Count + " gier)</a>" : null), new UTF8Encoding(true));
                if (duo.Count > 0)
                    File.WriteAllText(plikDuo, Statystyki.Html(duo, "Ustawka duo – statystyki",
                        solo.Count > 0 ? "<a " + styl + " href='statystyki.html'>→ Statystyki zwykłej Ustawki (" + solo.Count + " gier)</a>" : null), new UTF8Encoding(true));
                Process.Start(new ProcessStartInfo(solo.Count > 0 ? Pliki.Statystyki : plikDuo) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Statystyki: " + ex);
                MessageBox.Show(J.T("Nie udało się przygotować statystyk: ", "Could not prepare statistics: ") + ex.Message, "Trener Ustawki");
            }
        }

        // --- Notatki i pozycja ---

        private void WczytajNotatki(bool wymus)
        {
            try
            {
                if (!File.Exists(Pliki.Notatki))
                    return;
                var m = File.GetLastWriteTime(Pliki.Notatki);
                if (!wymus && m == _notatkiMtime)
                    return;
                _notatkiMtime = m;
                _notatki = Notatki.Wczytaj();
                _czytnik.FolderZUstawien = _notatki.FolderLogow;
                _ostatniWidok = null;
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Notatki: " + ex.Message);
            }
        }

        private void OtworzNotatki()
        {
            try
            {
                if (!File.Exists(Pliki.Notatki))
                {
                    Directory.CreateDirectory(Pliki.Folder);
                    File.WriteAllText(Pliki.Notatki, "[ZAWSZE]\r\nTu wpisz swoje notatki.\r\n", new UTF8Encoding(true));
                }
                Process.Start("notepad.exe", "\"" + Pliki.Notatki + "\"");
            }
            catch (Exception ex)
            {
                Pliki.Loguj("OtworzNotatki: " + ex.Message);
            }
        }

        // Pozycja Tempo: zapisana po przeciagnieciu; bez zapisu liczona od okna Hearthstone
        private void WczytajPozycje()
        {
            var obszar = SystemParameters.WorkArea;
            double s0 = obszar.Height / 1080.0;
            Left = obszar.Right - (1920 - TempoX) * s0;
            Top = obszar.Top + TempoY * s0;
            try
            {
                // Skala z poprzednich wersji (stary plik pozycji)
                double sk;
                if (File.Exists(Pliki.Pozycja))
                {
                    var st = File.ReadAllText(Pliki.Pozycja).Split(';');
                    if (st.Length >= 3 && double.TryParse(st[2], NumberStyles.Float, CultureInfo.InvariantCulture, out sk))
                        _dodatkowaSkala = sk;
                }
                string plik = Uklad.Plik("tempo");
                if (!File.Exists(plik))
                    return;
                var cz = File.ReadAllText(plik).Split(';');
                double x, y;
                if (cz.Length >= 2
                    && double.TryParse(cz[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                    && double.TryParse(cz[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                    && x > SystemParameters.VirtualScreenLeft - 50 && x < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 50
                    && y > SystemParameters.VirtualScreenTop - 50 && y < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 50)
                {
                    Left = x;
                    Top = y;
                    _tempoZapisane = true;
                }
                if (cz.Length >= 3 && double.TryParse(cz[2], NumberStyles.Float, CultureInfo.InvariantCulture, out sk))
                    _dodatkowaSkala = sk;
            }
            catch (Exception)
            {
            }
        }

        private void UstawTempoDomyslnie()
        {
            if (_tempoZapisane) return;
            Point p;
            if (!Uklad.Pozycja(this, TempoX, TempoY, true, out p)) return;
            if (Math.Abs(Left - p.X) > 1) Left = p.X;
            if (Math.Abs(Top - p.Y) > 1) Top = p.Y;
        }

        private void ZapiszPozycje()
        {
            try
            {
                Directory.CreateDirectory(Pliki.Folder);
                File.WriteAllText(Uklad.Plik("tempo"),
                    Left.ToString(CultureInfo.InvariantCulture) + ";" +
                    Top.ToString(CultureInfo.InvariantCulture) + ";" +
                    _dodatkowaSkala.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception)
            {
            }
        }
    }
}
