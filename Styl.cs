// Trener Ustawki - wspolny wyglad okienek (ciemne szklo, zlote tytuly) i domyslny uklad wzgledem okna Hearthstone
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace TrenerUstawki
{
    public static class Styl
    {
        public static readonly FontFamily Tytulowa = new FontFamily("Cinzel, Palatino Linotype, Georgia");
        public static readonly FontFamily Tekstowa = new FontFamily("Segoe UI");

        public static readonly Brush Zloty = Pedzel(232, 192, 74);
        public static readonly Brush Bialy = Pedzel(236, 238, 245);
        public static readonly Brush Szary = Pedzel(150, 156, 176);
        public static readonly Brush Zielony = Pedzel(92, 199, 122);
        public static readonly Brush Pomaranczowy = Pedzel(240, 160, 70);
        public static readonly Brush Czerwony = Pedzel(255, 138, 128);
        public static readonly Brush Niebieski = Pedzel(143, 193, 255);
        public static readonly Brush TloKafelka = new SolidColorBrush(Color.FromArgb(255, 26, 29, 46));

        public static Brush Pedzel(byte r, byte g, byte b)
        {
            var p = new SolidColorBrush(Color.FromRgb(r, g, b));
            p.Freeze();
            return p;
        }

        // Ramka okienka: ciemne szklo z delikatnym zlotym obramowaniem i cieniem
        public static Border Ramka(UIElement tresc, Thickness padding)
        {
            var tlo = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            tlo.GradientStops.Add(new GradientStop(Color.FromArgb(242, 20, 23, 38), 0));
            tlo.GradientStops.Add(new GradientStop(Color.FromArgb(240, 12, 14, 24), 1));
            return new Border
            {
                Background = tlo,
                BorderBrush = new SolidColorBrush(Color.FromArgb(150, 201, 162, 39)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = padding,
                Margin = new Thickness(8),      // miejsce na cien
                Child = tresc,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 14, ShadowDepth = 3, Opacity = 0.7 }
            };
        }

        // Pasek tytulu: zloty napis kapitalikami i cienka linia pod spodem
        public static FrameworkElement Tytul(string tekst, string dopisek, FrameworkElement prawy = null)
        {
            var rzad = new DockPanel { LastChildFill = true };
            if (prawy != null)
            {
                DockPanel.SetDock(prawy, Dock.Right);
                rzad.Children.Add(prawy);
            }
            if (!string.IsNullOrEmpty(dopisek))
            {
                var d = new TextBlock { Text = dopisek, Foreground = Szary, FontFamily = Tekstowa, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
                DockPanel.SetDock(d, Dock.Right);
                rzad.Children.Add(d);
            }
            rzad.Children.Add(new TextBlock
            {
                Text = tekst.ToUpperInvariant(), Foreground = Zloty, FontFamily = Tytulowa, FontWeight = FontWeights.Bold,
                FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
            });
            var linia = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            linia.GradientStops.Add(new GradientStop(Color.FromArgb(160, 232, 192, 74), 0));
            linia.GradientStops.Add(new GradientStop(Color.FromArgb(0, 232, 192, 74), 1));
            var calosc = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
            calosc.Children.Add(rzad);
            calosc.Children.Add(new Border { Height = 1, Background = linia, Margin = new Thickness(0, 4, 0, 0) });
            return calosc;
        }

        // Otwiera menu Trenera (ustawiane przez glowne okno)
        public static Action OtworzMenu;

        // Zebatka + klodka do prawej strony tytulu okienka
        public static FrameworkElement Ikony(TextBlock klodka)
        {
            var z = new TextBlock
            {
                Text = "\uE713", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 11, Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center, Cursor = System.Windows.Input.Cursors.Hand, Foreground = Szary,
                ToolTip = J.T("Menu Trenera", "Trener menu")
            };
            z.MouseEnter += delegate { z.Foreground = Zloty; };
            z.MouseLeave += delegate { z.Foreground = Szary; };
            z.MouseLeftButtonDown += (s, e) => { e.Handled = true; if (OtworzMenu != null) OtworzMenu(); };
            var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(z);
            sp.Children.Add(klodka);
            return sp;
        }

        // Klodka w tytule: klik blokuje / odblokowuje przesuwanie wszystkich okienek
        public static TextBlock Klodka()
        {
            var k = new TextBlock
            {
                FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 11, Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center, Cursor = System.Windows.Input.Cursors.Hand
            };
            Action odswiez = () =>
            {
                k.Text = Uklad.Zablokowane ? "\uE72E" : "\uE785";
                k.Foreground = Uklad.Zablokowane ? Zloty : Szary;
                k.ToolTip = Uklad.Zablokowane ? J.T("Okienka zablokowane – kliknij, żeby odblokować", "Windows locked – click to unlock") : J.T("Kliknij, żeby zablokować okienka w miejscu", "Click to lock windows in place");
            };
            odswiez();
            k.Tag = odswiez;
            k.MouseLeftButtonDown += (s, e) => { e.Handled = true; Uklad.UstawBlokade(!Uklad.Zablokowane); };
            return k;
        }

        // Naglowek sekcji wewnatrz okienka
        public static FrameworkElement Sekcja(string tekst)
        {
            return new TextBlock
            {
                Text = tekst.ToUpperInvariant(), Foreground = Zloty, FontFamily = Tytulowa, FontWeight = FontWeights.Bold,
                FontSize = 11, Margin = new Thickness(0, 6, 0, 2), Opacity = 0.9
            };
        }

        // Rzad kafelkow ze statystykami, np. Poziom 3 | Zycie 28 | Zloto 7
        public static FrameworkElement Statystyki(string[] etykiety, string[] wartosci, Brush[] kolory)
        {
            var siatka = new UniformGrid { Rows = 1, Margin = new Thickness(0, 2, 0, 4) };
            for (int i = 0; i < etykiety.Length; i++)
            {
                var sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = wartosci[i], Foreground = kolory != null && kolory[i] != null ? kolory[i] : Bialy, FontFamily = Tekstowa,
                                                FontWeight = FontWeights.Bold, FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center });
                sp.Children.Add(new TextBlock { Text = etykiety[i].ToUpperInvariant(), Foreground = Szary, FontFamily = Tekstowa, FontSize = 9.5,
                                                HorizontalAlignment = HorizontalAlignment.Center });
                siatka.Children.Add(new Border
                {
                    Background = TloKafelka, CornerRadius = new CornerRadius(6), Padding = new Thickness(4, 3, 4, 4),
                    Margin = new Thickness(i == 0 ? 0 : 3, 0, i == etykiety.Length - 1 ? 0 : 3, 0), Child = sp
                });
            }
            return siatka;
        }

        // Pasek szans walki: zielony / szary / czerwony, z procentami nad paskiem
        public static FrameworkElement PasekWalki(double w, double t, double l)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 1, 0, 3) };
            var napisy = new Grid();
            napisy.ColumnDefinitions.Add(new ColumnDefinition());
            napisy.ColumnDefinitions.Add(new ColumnDefinition());
            napisy.ColumnDefinitions.Add(new ColumnDefinition());
            napisy.Children.Add(Liczba(J.T("Wygrana", "Win"), w, Zielony, 0, HorizontalAlignment.Left));
            napisy.Children.Add(Liczba(J.T("Remis", "Tie"), t, Szary, 1, HorizontalAlignment.Center));
            napisy.Children.Add(Liczba(J.T("Porażka", "Loss"), l, Czerwony, 2, HorizontalAlignment.Right));
            sp.Children.Add(napisy);

            var pasek = new Grid { Height = 8, Margin = new Thickness(0, 4, 0, 0) };
            double suma = Math.Max(0.0001, w + t + l);
            AddKolumne(pasek, w / suma, Zielony);
            AddKolumne(pasek, t / suma, Pedzel(110, 116, 136));
            AddKolumne(pasek, l / suma, Czerwony);
            sp.Children.Add(new Border { CornerRadius = new CornerRadius(4), Child = pasek, ClipToBounds = true,
                                         Background = TloKafelka });
            return sp;
        }

        private static void AddKolumne(Grid g, double ulamek, Brush kolor)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, ulamek), GridUnitType.Star) });
            var b = new Border { Background = kolor };
            Grid.SetColumn(b, g.ColumnDefinitions.Count - 1);
            g.Children.Add(b);
        }

        private static FrameworkElement Liczba(string podpis, double p, Brush kolor, int kol, HorizontalAlignment wyr)
        {
            var sp = new StackPanel { HorizontalAlignment = wyr };
            sp.Children.Add(new TextBlock { Text = Math.Round(p * 100) + "%", Foreground = kolor, FontFamily = Tekstowa, FontWeight = FontWeights.Bold,
                                            FontSize = 18, HorizontalAlignment = wyr });
            sp.Children.Add(new TextBlock { Text = podpis.ToUpperInvariant(), Foreground = Szary, FontFamily = Tekstowa, FontSize = 9.5, HorizontalAlignment = wyr });
            Grid.SetColumn(sp, kol);
            return sp;
        }

        // Plakietka, np. "ELIMINACJA 34%"
        public static FrameworkElement Plakietka(string tekst, Brush kolor)
        {
            var c = ((SolidColorBrush)kolor).Color;
            return new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(40, c.R, c.G, c.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(120, c.R, c.G, c.B)), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9), Padding = new Thickness(8, 1, 8, 2), Margin = new Thickness(0, 2, 6, 2),
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock { Text = tekst, Foreground = kolor, FontFamily = Tekstowa, FontWeight = FontWeights.SemiBold, FontSize = 12 }
            };
        }

        public static FrameworkElement RzadPlakietek(params FrameworkElement[] el)
        {
            var wp = new WrapPanel();
            foreach (var e in el)
                if (e != null) wp.Children.Add(e);
            return wp;
        }
    }

    // Domyslny uklad okienek liczony od okna Hearthstone (wspolrzedne dla 1920x1080).
    // Prawa kolumna jest przyklejona do prawej krawedzi gry, lobby do lewej.
    public static class Uklad
    {
        public const int WersjaUkladu = 2;

        // Zwraca lewy gorny rog okienka w jednostkach WPF; false, gdy Hearthstone nie dziala
        public static bool Pozycja(Visual v, double refX, double refY, bool doPrawej, out Point p)
        {
            p = new Point();
            Rect gra;
            if (!OknoStrzalki.ObszarGry(v, out gra) || gra.Height < 200)
                return false;
            double s = gra.Height / 1080.0;
            double x = doPrawej ? gra.Right - (1920 - refX) * s : gra.Left + refX * s;
            p = new Point(x - 8, gra.Top + refY * s - 8);   // -8: margines na cien ramki
            return true;
        }

        public static string Plik(string klucz)
        {
            return Path.Combine(Pliki.Folder, "uklad" + WersjaUkladu + "_" + klucz + ".txt");
        }

        public static event Action Przywrocono;

        // Blokada przesuwania okienek (zapamietana miedzy uruchomieniami)
        private static string PlikBlokady { get { return Path.Combine(Pliki.Folder, "zablokowane.txt"); } }
        private static bool? _zablokowane;
        public static event Action ZmianaBlokady;

        public static bool Zablokowane
        {
            get
            {
                if (_zablokowane == null)
                {
                    try { _zablokowane = File.Exists(PlikBlokady); }
                    catch (Exception) { _zablokowane = false; }
                }
                return _zablokowane.Value;
            }
        }

        public static void UstawBlokade(bool zablokuj)
        {
            _zablokowane = zablokuj;
            try
            {
                if (zablokuj) File.WriteAllText(PlikBlokady, "1");
                else if (File.Exists(PlikBlokady)) File.Delete(PlikBlokady);
            }
            catch (Exception) { }
            var h = ZmianaBlokady;
            if (h != null) h();
        }

        public static void Przywroc()
        {
            try
            {
                foreach (var f in Directory.GetFiles(Pliki.Folder, "uklad" + WersjaUkladu + "_*.txt"))
                    File.Delete(f);
            }
            catch (Exception) { }
            var h = Przywrocono;
            if (h != null) h();
        }
    }
}
