// Trener Ustawki - glowne menu (zwykle okno zamiast menu ikony przy zegarze)
// C# 5 (kompilator wbudowany w Windows).

using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace TrenerUstawki
{
    public partial class OknoTrenera
    {
        private Window _menu;

        // Otwiera menu (albo wyciaga je na wierzch, jesli juz jest otwarte)
        public void PokazMenu()
        {
            try
            {
                if (_menu != null)
                {
                    if (_menu.WindowState == WindowState.Minimized) _menu.WindowState = WindowState.Normal;
                    _menu.Activate();
                    return;
                }
                _menu = new Window
                {
                    Title = "Trener Ustawki", WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
                    SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.CenterScreen,
                    Topmost = true, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = true
                };
                try { _menu.Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(IkonaProgramu().Handle, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions()); }
                catch (Exception) { }
                _menu.Closed += delegate { _menu = null; };
                // Po aktywacji kodu (osobne okno) odswiez pasek licencji
                bool bylaPelna = Licencja.Aktywna;
                _menu.Activated += delegate
                {
                    if (Licencja.Aktywna != bylaPelna) { bylaPelna = Licencja.Aktywna; ZbudujMenu(); }
                };
                _menu.KeyDown += (s, e) => { if (e.Key == Key.Escape) _menu.Close(); };
                ZbudujMenu();
                _menu.Show();
                _menu.Activate();
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Menu: " + ex);
            }
        }

        private void ZbudujMenu()
        {
            if (_menu == null) return;
            var sp = new StackPanel { Width = 470 };

            // Naglowek: tytul + wersja + zamkniecie
            var x = new TextBlock
            {
                Text = "", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 12, Foreground = Styl.Szary,
                Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand,
                ToolTip = J.T("Zamknij menu (Trener działa dalej)", "Close menu (Trener keeps running)")
            };
            x.MouseLeftButtonDown += (s, e) => { e.Handled = true; _menu.Close(); };
            sp.Children.Add(Styl.Tytul("Trener Ustawki", J.T("wersja ", "version ") + Aktualizacje.Wersja, x));

            // Licencja
            sp.Children.Add(PasekLicencji());

            // Twoje gry
            sp.Children.Add(NaglowekMenu(J.T("Twoje gry", "Your games")));
            sp.Children.Add(SiatkaMenu(
                KafelekMenu("", J.T("Statystyki", "Statistics"), J.T("historia, miejsca, MMR", "history, places, MMR"), PokazStatystyki),
                KafelekMenu("", J.T("Poradnik buildów", "Build guide"), J.T("aktualne kompozycje", "current comps"), PokazPoradnik),
                KafelekMenu("", J.T("Notatki", "Notes"), J.T("Twoje uwagi do gry", "your own notes"), OtworzNotatki),
                KafelekMenu("", J.T("Co nowego", "What's new"), J.T("zmiany w wersjach", "version changes"), PokazZmiany)));

            // Okienka nad gra
            sp.Children.Add(NaglowekMenu(J.T("Okienka nad grą", "Overlay windows")));
            sp.Children.Add(PrzelacznikMenu(J.T("Zawsze widoczne (też poza grą)", "Always visible (also outside games)"),
                () => _zawszeZMenu, v => { _zawszeZMenu = v; if (_ikonaZawsze != null) _ikonaZawsze.Checked = v; Odswiez(); }));
            sp.Children.Add(PrzelacznikMenu(J.T("Zablokuj okienka (nie da się ich przesunąć)", "Lock windows (cannot be moved)"),
                () => Uklad.Zablokowane, v => Uklad.UstawBlokade(v)));
            sp.Children.Add(SiatkaMenu(
                KafelekMenu("", J.T("Pokaż teraz", "Show now"), J.T("na 20 sekund", "for 20 seconds"), PokazNaChwile),
                KafelekMenu("", J.T("Przywróć układ", "Reset layout"), J.T("domyślne miejsca", "default positions"), () => Uklad.Przywroc()),
                KafelekMenu("", J.T("Strzałka ulepszenia", "Upgrade arrow"), J.T("ustaw jej miejsce", "set its position"), () => _strzalka.ZacznijKalibracje()),
                KafelekMenu("", J.T("Rozmiar Tempa", "Tempo size"), J.T("lewy klik +, prawy −", "left click +, right −"), () => ZmienSkale(0.1), () => ZmienSkale(-0.1))));

            // Ustawienia
            sp.Children.Add(NaglowekMenu(J.T("Ustawienia", "Settings")));
            sp.Children.Add(PrzelacznikMenu(J.T("Uruchamiaj razem z Windows", "Start with Windows"),
                () => Autostart.Wlaczony, v => Autostart.Ustaw(v)));
            sp.Children.Add(WyborJezyka());

            // Inne
            sp.Children.Add(NaglowekMenu(J.T("Inne", "Other")));
            var inne = new List<FrameworkElement>();
            inne.Add(KafelekMenu("", J.T("Aktualizacje", "Updates"), J.T("sprawdź teraz", "check now"), () => Aktualizacje.Sprawdz(true)));
            if (Opinie.Wlaczone)
                inne.Add(KafelekMenu("", J.T("Wyślij opinię", "Send feedback"), J.T("pomysły i błędy", "ideas and bugs"), Opinie.PokazOkno));
            inne.Add(KafelekMenu("", J.T("Dla znajomych", "For friends"), J.T("instalator na pulpicie", "installer on desktop"), Instalator.ZapiszInstalatorNaPulpicie));
            inne.Add(KafelekMenu("", "Discord", J.T("pomoc, pomysły, duo", "help, ideas, duos"), () =>
            {
                try { System.Diagnostics.Process.Start("https://discord.gg/qeaTqXJJmU"); } catch (Exception) { }
            }));
            inne.Add(KafelekMenu("", "trenerustawki.pl", J.T("strona programu", "program website"), () =>
            {
                try { System.Diagnostics.Process.Start("https://trenerustawki.pl"); } catch (Exception) { }
            }));
            sp.Children.Add(SiatkaMenu(inne.ToArray()));

            // Stopka
            var stopka = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false };
            var odinstaluj = LinkMenu(J.T("Odinstaluj…", "Uninstall…"), Styl.Szary);
            odinstaluj.MouseLeftButtonDown += delegate { if (Instalator.Odinstaluj()) Close(); };
            DockPanel.SetDock(odinstaluj, Dock.Left);
            stopka.Children.Add(odinstaluj);
            var wylacz = PrzyciskMenu(J.T("Wyłącz Trenera", "Quit Trener"), Styl.TloKafelka, Styl.Czerwony);
            wylacz.Click += delegate { Close(); };
            var zamknij = PrzyciskMenu(J.T("Zamknij menu", "Close menu"), Styl.Zloty, Brushes.Black);
            zamknij.Click += delegate { _menu.Close(); };
            DockPanel.SetDock(zamknij, Dock.Right);
            DockPanel.SetDock(wylacz, Dock.Right);
            stopka.Children.Add(zamknij);
            stopka.Children.Add(wylacz);
            sp.Children.Add(stopka);

            sp.Children.Add(new TextBlock
            {
                Text = J.T("Menu otworzysz też zębatką ⚙ na okienkach Trenera, ikoną przy zegarze albo skrótem na pulpicie.",
                           "You can also open this menu with the ⚙ gear on Trener's windows, the tray icon or the desktop shortcut."),
                Foreground = Styl.Szary, FontFamily = Styl.Tekstowa, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0)
            });

            var ramka = Styl.Ramka(sp, new Thickness(20, 14, 20, 16));
            ramka.MouseLeftButtonDown += (s, e) => { try { _menu.DragMove(); } catch (Exception) { } };
            _menu.Content = ramka;
        }

        private FrameworkElement PasekLicencji()
        {
            bool pelna = Licencja.Aktywna;
            var rzad = new DockPanel { Margin = new Thickness(0, 2, 0, 4) };
            var tekst = new TextBlock
            {
                FontFamily = Styl.Tekstowa, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap,
                Foreground = pelna ? Styl.Zielony : Styl.Bialy,
                Text = pelna ? J.T("✓ Pełna wersja aktywna", "✓ Full version active")
                             : (Licencja.PozostaloDarmowych > 0
                                ? J.T("Okres próbny: zostało " + Licencja.PozostaloDarmowych + " z " + Licencja.DarmoweGry + " darmowych Ustawek",
                                      "Free trial: " + Licencja.PozostaloDarmowych + " of " + Licencja.DarmoweGry + " free games left")
                                : J.T("Okres próbny się skończył", "The free trial has ended"))
            };
            if (!pelna)
            {
                var kup = PrzyciskMenu(J.T("Pełna wersja / wpisz kod", "Full version / enter code"), Styl.Zloty, Brushes.Black);
                kup.Click += delegate { Licencja.PokazOkno(); };
                DockPanel.SetDock(kup, Dock.Right);
                rzad.Children.Add(kup);
            }
            rzad.Children.Add(tekst);
            return new Border
            {
                Child = rzad, Background = Styl.TloKafelka, CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 8, 10, 8),
                BorderBrush = new SolidColorBrush(Color.FromArgb(90, 232, 192, 74)), BorderThickness = new Thickness(1)
            };
        }

        private static FrameworkElement NaglowekMenu(string t)
        {
            return new TextBlock
            {
                Text = t.ToUpperInvariant(), Foreground = Styl.Zloty, FontFamily = Styl.Tekstowa, FontWeight = FontWeights.SemiBold,
                FontSize = 11, Margin = new Thickness(2, 14, 0, 6), Opacity = 0.9
            };
        }

        private static FrameworkElement SiatkaMenu(params FrameworkElement[] el)
        {
            var g = new UniformGrid { Columns = 2 };
            foreach (var e in el) g.Children.Add(e);
            return g;
        }

        // Kafelek z ikona, tytulem i opisem; opcjonalna akcja pod prawym przyciskiem
        private static FrameworkElement KafelekMenu(string ikona, string tytul, string opis, Action akcja, Action prawy = null)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock
            {
                Text = ikona, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 18, Foreground = Styl.Zloty,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), Width = 22
            });
            var teksty = new StackPanel();
            teksty.Children.Add(new TextBlock { Text = tytul, Foreground = Styl.Bialy, FontFamily = Styl.Tekstowa, FontSize = 13.5, FontWeight = FontWeights.SemiBold });
            teksty.Children.Add(new TextBlock { Text = opis, Foreground = Styl.Szary, FontFamily = Styl.Tekstowa, FontSize = 11.5 });
            sp.Children.Add(teksty);
            var normalne = Styl.TloKafelka;
            var podswietlone = new SolidColorBrush(Color.FromArgb(255, 40, 44, 66));
            var b = new Border
            {
                Child = sp, Background = normalne, CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 9, 10, 9), Margin = new Thickness(0, 0, 6, 6),
                BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), BorderThickness = new Thickness(1), Cursor = Cursors.Hand
            };
            b.MouseEnter += delegate { b.Background = podswietlone; };
            b.MouseLeave += delegate { b.Background = normalne; };
            b.MouseLeftButtonDown += (s, e) => { e.Handled = true; UruchomMenu(akcja); };
            if (prawy != null)
                b.MouseRightButtonDown += (s, e) => { e.Handled = true; UruchomMenu(prawy); };
            return b;
        }

        private static void UruchomMenu(Action a)
        {
            try { a(); }
            catch (Exception ex) { Pliki.Loguj("Menu akcja: " + ex.Message); }
        }

        // Wiersz z przelacznikiem wlacz/wylacz
        private static FrameworkElement PrzelacznikMenu(string tekst, Func<bool> stan, Action<bool> ustaw)
        {
            var rzad = new DockPanel { Margin = new Thickness(0, 0, 6, 6), Background = Brushes.Transparent, Cursor = Cursors.Hand };
            var tor = new Border { Width = 38, Height = 20, CornerRadius = new CornerRadius(10), VerticalAlignment = VerticalAlignment.Center };
            var kropka = new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), Background = Brushes.White, Margin = new Thickness(3, 0, 3, 0), VerticalAlignment = VerticalAlignment.Center };
            tor.Child = kropka;
            Action rysuj = () =>
            {
                bool w = stan();
                tor.Background = w ? Styl.Zloty : new SolidColorBrush(Color.FromArgb(255, 60, 64, 86));
                kropka.HorizontalAlignment = w ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            };
            rysuj();
            DockPanel.SetDock(tor, Dock.Right);
            rzad.Children.Add(tor);
            rzad.Children.Add(new TextBlock { Text = tekst, Foreground = Styl.Bialy, FontFamily = Styl.Tekstowa, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center });
            rzad.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                try { ustaw(!stan()); } catch (Exception ex) { Pliki.Loguj("Przelacznik: " + ex.Message); }
                rysuj();
            };
            return new Border
            {
                Child = rzad, Background = Styl.TloKafelka, CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 8, 10, 8), Margin = new Thickness(0, 0, 6, 6),
                BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), BorderThickness = new Thickness(1)
            };
        }

        private FrameworkElement WyborJezyka()
        {
            var rzad = new DockPanel();
            var przyciski = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var en in new[] { false, true })
            {
                bool tenEn = en;
                bool wybrany = J.EN == tenEn;
                var p = PrzyciskMenu(tenEn ? "English" : "Polski", wybrany ? Styl.Zloty : new SolidColorBrush(Color.FromArgb(255, 40, 44, 66)), wybrany ? Brushes.Black : Styl.Bialy);
                p.Padding = new Thickness(12, 4, 12, 4);
                p.Click += delegate
                {
                    if (J.EN == tenEn) return;
                    J.Ustaw(tenEn);
                    _ostatniWidok = null;
                    ZbudujMenu();
                };
                przyciski.Children.Add(p);
            }
            DockPanel.SetDock(przyciski, Dock.Right);
            rzad.Children.Add(przyciski);
            rzad.Children.Add(new TextBlock { Text = J.T("Język / Language", "Language / Język"), Foreground = Styl.Bialy, FontFamily = Styl.Tekstowa, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center });
            return new Border
            {
                Child = rzad, Background = Styl.TloKafelka, CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 6, 6, 6), Margin = new Thickness(0, 0, 6, 6),
                BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), BorderThickness = new Thickness(1)
            };
        }

        private static Button PrzyciskMenu(string t, Brush tlo, Brush kolor)
        {
            return new Button
            {
                Content = t, Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(6, 0, 0, 0), FontFamily = Styl.Tekstowa, FontWeight = FontWeights.SemiBold,
                FontSize = 13, Background = tlo, Foreground = kolor, BorderThickness = new Thickness(0), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center
            };
        }

        private static TextBlock LinkMenu(string t, Brush kolor)
        {
            return new TextBlock
            {
                Text = t, Foreground = kolor, FontFamily = Styl.Tekstowa, FontSize = 12, Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center, TextDecorations = TextDecorations.Underline
            };
        }

        // Drugie uruchomienie Trenera (np. skrot na pulpicie) prosi dzialajacego Trenera o pokazanie menu
        public const string NazwaSygnalu = "TrenerUstawki_pokaz_menu";

        private void NasluchujSygnalu()
        {
            try
            {
                var sygnal = new EventWaitHandle(false, EventResetMode.AutoReset, NazwaSygnalu);
                var watek = new Thread(() =>
                {
                    while (true)
                    {
                        try
                        {
                            sygnal.WaitOne();
                            Dispatcher.BeginInvoke(new Action(PokazMenu));
                        }
                        catch (Exception) { return; }
                    }
                }) { IsBackground = true, Name = "Sygnal menu" };
                watek.Start();
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Sygnal menu: " + ex.Message);
            }
        }
    }
}
