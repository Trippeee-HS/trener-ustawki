// Trener Ustawki - male okienka (panele), ktore mozna przesuwac za pasek tytulu
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TrenerUstawki
{
    public class Wiersz
    {
        public string Tekst;
        public Brush Kolor;
        public bool Gruby;
        public Action Klik;          // null = zwykly tekst
        public string KartaId;       // po najechaniu pokaz obrazek karty
        public Func<FrameworkElement> Element;   // zamiast tekstu: wlasny element (np. kafelek karty); Tekst sluzy wtedy jako klucz
        public double Rozmiar = 14;

        public Wiersz(string tekst, Brush kolor, bool gruby)
        {
            Tekst = tekst;
            Kolor = kolor;
            Gruby = gruby;
        }
    }

    public class PanelOkno : Window
    {
        private readonly string _klucz;
        private readonly StackPanel _tresc;
        private readonly ScaleTransform _skala = new ScaleTransform(1, 1);
        private readonly double _refX, _refY;
        private readonly bool _doPrawej;
        private bool _zapisana;
        private string _ostatni;

        private string PlikPozycji { get { return Uklad.Plik(_klucz); } }

        // refX/refY: domyslny lewy gorny rog na ekranie gry 1920x1080; doPrawej: przyklejone do prawej krawedzi gry
        public PanelOkno(string klucz, string tytul, double refX, double refY, bool doPrawej, double szerokosc)
        {
            _klucz = klucz;
            _refX = refX;
            _refY = refY;
            _doPrawej = doPrawej;
            Title = "Trener Ustawki - " + tytul;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;

            var klodka = Styl.Klodka();
            var pasek = new Border
            {
                Child = Styl.Tytul(tytul, null, Styl.Ikony(klodka)),
                Background = Brushes.Transparent
            };
            Action blokada = () =>
            {
                ((Action)klodka.Tag)();
                pasek.Cursor = Uklad.Zablokowane ? Cursors.Arrow : Cursors.SizeAll;
                pasek.ToolTip = Uklad.Zablokowane ? null : J.T("Przeciągnij, żeby przesunąć", "Drag to move");
            };
            blokada();
            Uklad.ZmianaBlokady += delegate { blokada(); };
            pasek.MouseLeftButtonDown += (s, e) =>
            {
                if (Uklad.Zablokowane) return;
                try { DragMove(); ZapiszPozycje(); }
                catch (Exception) { }
            };

            _tresc = new StackPanel();
            var calosc = new StackPanel { Width = szerokosc };
            calosc.Children.Add(pasek);
            calosc.Children.Add(_tresc);

            var ramka = Styl.Ramka(calosc, new Thickness(11, 8, 11, 10));
            ramka.LayoutTransform = _skala;
            Content = ramka;

            // Bez Hearthstone: przyblizone miejsce na ekranie
            var obszar = SystemParameters.WorkArea;
            double s0 = obszar.Height / 1080.0;
            Left = doPrawej ? obszar.Right - (1920 - refX) * s0 : obszar.Left + refX * s0;
            Top = obszar.Top + refY * s0;
            WczytajPozycje();
            Uklad.Przywrocono += delegate { _zapisana = false; UstawDomyslnie(); };
        }

        private void UstawDomyslnie()
        {
            if (_zapisana) return;
            Point p;
            if (!Uklad.Pozycja(this, _refX, _refY, _doPrawej, out p)) return;
            if (Math.Abs(Left - p.X) > 1) Left = p.X;
            if (Math.Abs(Top - p.Y) > 1) Top = p.Y;
        }

        private static bool JestZloty(Brush b)
        {
            var c = b as SolidColorBrush;
            return c != null && c.Color.R == 232 && c.Color.G == 192 && c.Color.B == 74;
        }

        // Pusta lista lub null = schowaj
        public void Pokaz(List<Wiersz> wiersze, double skala)
        {
            if (wiersze == null || wiersze.Count == 0)
            {
                if (IsVisible) Hide();
                return;
            }
            UstawDomyslnie();
            if (!IsVisible)
                Show();
            Topmost = true;

            string klucz = string.Join("\n", wiersze.Select(w => w.Tekst + (w.Klik != null ? "*" : "") + (w.Gruby ? "!" : "")).ToArray())
                           + skala.ToString(CultureInfo.InvariantCulture);
            if (klucz == _ostatni)
                return;
            _ostatni = klucz;
            _skala.ScaleX = skala;
            _skala.ScaleY = skala;

            _tresc.Children.Clear();
            foreach (var w in wiersze)
            {
                FrameworkElement tb;
                if (w.Element != null)
                    tb = w.Element();
                else if (w.Tekst.Length == 0)
                    tb = new Border { Height = 6 };
                else if (w.Gruby && JestZloty(w.Kolor) && w.Tekst == w.Tekst.ToUpperInvariant() && w.Klik == null)
                    tb = Styl.Sekcja(w.Tekst);
                else
                    tb = new TextBlock
                    {
                        Text = w.Tekst,
                        Foreground = w.Kolor,
                        FontFamily = Styl.Tekstowa,
                        FontSize = w.Rozmiar - 1,
                        FontWeight = w.Gruby ? FontWeights.SemiBold : FontWeights.Normal,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 1, 0, 1)
                    };
                if (w.KartaId != null)
                {
                    // Sam obrazek karty, bez bialego tla dymka
                    tb.ToolTip = new ToolTip
                    {
                        Content = PodgladKarty(w.KartaId),
                        Background = Brushes.Transparent,
                        BorderBrush = Brushes.Transparent,
                        BorderThickness = new Thickness(0),
                        Padding = new Thickness(0),
                        HasDropShadow = false
                    };
                    ToolTipService.SetInitialShowDelay(tb, 150);
                    ToolTipService.SetShowDuration(tb, 60000);
                    tb.Cursor = Cursors.Help;
                }
                if (w.Klik != null)
                {
                    var akcja = w.Klik;
                    tb.Cursor = Cursors.Hand;
                    if (w.KartaId == null) tb.ToolTip = J.T("Kliknij", "Click");
                    var tekst = tb as TextBlock;
                    if (tekst != null)
                    {
                        tb.MouseEnter += delegate { tekst.TextDecorations = TextDecorations.Underline; };
                        tb.MouseLeave += delegate { tekst.TextDecorations = null; };
                    }
                    else
                    {
                        tb.MouseEnter += delegate { tb.Opacity = 0.8; };
                        tb.MouseLeave += delegate { tb.Opacity = 1; };
                    }
                    tb.MouseLeftButtonUp += (s, e) => { e.Handled = true; akcja(); };
                }
                _tresc.Children.Add(tb);
            }
        }

        // Obrazek karty Ustawki po polsku z HearthstoneJSON (pobierany przy pierwszym najechaniu)
        public static FrameworkElement PodgladKarty(string kartaId)
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri("https://art.hearthstonejson.com/v1/bgs/latest/plPL/256x/" + kartaId + ".png");
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                return new Image { Source = bmp, Width = 220, Height = 333, Stretch = Stretch.Uniform };
            }
            catch (Exception)
            {
                return null;
            }
        }

        public void Schowaj()
        {
            if (IsVisible) Hide();
        }

        private void WczytajPozycje()
        {
            try
            {
                if (!File.Exists(PlikPozycji)) return;
                var cz = File.ReadAllText(PlikPozycji).Split(';');
                double x, y;
                if (cz.Length >= 2
                    && double.TryParse(cz[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                    && double.TryParse(cz[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                    && x > SystemParameters.VirtualScreenLeft - 50 && x < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 50
                    && y > SystemParameters.VirtualScreenTop - 50 && y < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 50)
                {
                    Left = x;
                    Top = y;
                    _zapisana = true;
                }
            }
            catch (Exception) { }
        }

        private void ZapiszPozycje()
        {
            try
            {
                Directory.CreateDirectory(Pliki.Folder);
                File.WriteAllText(PlikPozycji, Left.ToString(CultureInfo.InvariantCulture) + ";" + Top.ToString(CultureInfo.InvariantCulture));
                _zapisana = true;
            }
            catch (Exception) { }
        }
    }

    // Kafelki w stylu HDT: pasek z grafika karty, poziom karczmy i nazwa
    public static class Kafelki
    {
        private static readonly Brush Zloty = new SolidColorBrush(Color.FromRgb(232, 192, 74));
        private static readonly Brush Zielony = new SolidColorBrush(Color.FromRgb(95, 200, 110));

        private static ImageSource Obraz(string url)
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(url);
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                return bmp;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public const double Szerokosc = 236;

        // para = masz 2 kopie: karta podswietlona i znaczek "×2", bo warto szukac trzeciej
        public static FrameworkElement Karta(string id, string nazwa, int poziom, bool mam, bool wKarczmie, bool kluczowa, bool para)
        {
            bool przygas = mam && !para;
            var siatka = new Grid { Height = 28, Width = Szerokosc, Margin = new Thickness(0, 1, 0, 1) };
            var tlo = Obraz("https://art.hearthstonejson.com/v1/tiles/" + id + ".png");
            if (tlo != null)
                siatka.Children.Add(new Image { Source = tlo, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Right, Width = 150, Opacity = przygas ? 0.45 : 1 });
            // Przyciemnienie z lewej, zeby napis byl czytelny
            var gradient = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(255, 22, 22, 30), 0));
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(240, 22, 22, 30), 0.45));
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(40, 22, 22, 30), 0.8));
            siatka.Children.Add(new Border { Background = gradient });

            var rzad = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            rzad.Children.Add(new Border
            {
                Width = 22, Height = 22, Margin = new Thickness(4, 0, 6, 0), CornerRadius = new CornerRadius(11),
                Background = new SolidColorBrush(Color.FromRgb(70, 40, 90)),
                BorderBrush = kluczowa ? Zloty : Brushes.Gray, BorderThickness = new Thickness(2),
                Child = new TextBlock
                {
                    Text = poziom > 0 ? poziom.ToString() : "?", Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                }
            });
            rzad.Children.Add(new TextBlock
            {
                Text = nazwa, Foreground = przygas ? Brushes.Gray : Brushes.White, FontWeight = FontWeights.SemiBold, FontSize = 12.5, FontFamily = Styl.Tekstowa,
                VerticalAlignment = VerticalAlignment.Center, MaxWidth = mam || wKarczmie ? 125 : 190, TextTrimming = TextTrimming.CharacterEllipsis,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 4, ShadowDepth = 1, Opacity = 1 }
            });
            siatka.Children.Add(rzad);

            if (mam || wKarczmie)
                siatka.Children.Add(new Border
                {
                    HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0),
                    Background = wKarczmie ? Zielony : para ? Styl.Niebieski : new SolidColorBrush(Color.FromArgb(200, 30, 30, 40)),
                    CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 1, 5, 1),
                    Child = new TextBlock
                    {
                        Text = wKarczmie ? J.T("KARCZMA", "TAVERN") : para ? J.T("×2 szukaj 3.", "×2 find 3rd") : J.T("✓ masz", "✓ owned"), FontSize = 10, FontFamily = Styl.Tekstowa, FontWeight = FontWeights.Bold,
                        Foreground = wKarczmie || para ? Brushes.Black : Zielony
                    }
                });
            return new Border
            {
                Child = siatka, CornerRadius = new CornerRadius(3), ClipToBounds = true,
                BorderBrush = wKarczmie ? Zielony : new SolidColorBrush(Color.FromRgb(60, 60, 75)),
                BorderThickness = new Thickness(wKarczmie ? 2 : 1)
            };
        }

        // Stronnik z ostatniej znanej planszy rywala: grafika, nazwa, cechy i atak/zdrowie
        public static FrameworkElement Stronnik(string id, string nazwa, int atak, int zdrowie, bool tarcza, bool prowokacja, bool odrodzenie, bool jad, bool szal)
        {
            var siatka = new Grid { Height = 26, Width = Szerokosc, Margin = new Thickness(0, 1, 0, 1) };
            var tlo = id == null ? null : Obraz("https://art.hearthstonejson.com/v1/tiles/" + id + ".png");
            if (tlo != null)
                siatka.Children.Add(new Image { Source = tlo, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Right, Width = 140 });
            var gradient = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(255, 22, 22, 30), 0));
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(235, 22, 22, 30), 0.5));
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(120, 22, 22, 30), 1));
            siatka.Children.Add(new Border { Background = gradient });

            var cechy = (tarcza ? "◈" : "") + (prowokacja ? "▣" : "") + (odrodzenie ? "↻" : "") + (jad ? "☠" : "") + (szal ? "≋" : "");
            var lewa = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
            lewa.Children.Add(new TextBlock
            {
                Text = nazwa ?? "?", Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, FontSize = 12, FontFamily = Styl.Tekstowa,
                VerticalAlignment = VerticalAlignment.Center, MaxWidth = 130, TextTrimming = TextTrimming.CharacterEllipsis,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 4, ShadowDepth = 1, Opacity = 1 }
            });
            if (cechy.Length > 0)
                lewa.Children.Add(new TextBlock { Text = " " + cechy, Foreground = Styl.Zloty, FontSize = 11, VerticalAlignment = VerticalAlignment.Center });
            siatka.Children.Add(lewa);

            var staty = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
            staty.Children.Add(Liczba(atak.ToString(), Color.FromRgb(232, 192, 74)));
            staty.Children.Add(Liczba(zdrowie.ToString(), Color.FromRgb(230, 90, 80)));
            siatka.Children.Add(staty);
            return new Border { Child = siatka, CornerRadius = new CornerRadius(3), ClipToBounds = true, BorderBrush = new SolidColorBrush(Color.FromRgb(60, 60, 75)), BorderThickness = new Thickness(1) };
        }

        private static FrameworkElement Liczba(string t, Color kolor)
        {
            return new Border
            {
                Background = new SolidColorBrush(kolor), CornerRadius = new CornerRadius(9), MinWidth = 22, Height = 18, Margin = new Thickness(2, 0, 0, 0),
                Padding = new Thickness(4, 0, 4, 0),
                Child = new TextBlock { Text = t, Foreground = Brushes.Black, FontWeight = FontWeights.Bold, FontSize = 11.5, FontFamily = Styl.Tekstowa,
                                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
        }

        public static Brush KolorOceny(string ocena)
        {
            switch (ocena)
            {
                case "S": return new SolidColorBrush(Color.FromRgb(255, 143, 90));
                case "A": return new SolidColorBrush(Color.FromRgb(232, 192, 74));
                case "B": return new SolidColorBrush(Color.FromRgb(143, 209, 143));
                default: return new SolidColorBrush(Color.FromRgb(143, 182, 209));
            }
        }

        // Wiersz buildu: kolorowa ocena, nazwa, postep
        public static FrameworkElement Build(string ocena, string nazwa, string opis, bool wybrany)
        {
            var rzad = new DockPanel { Margin = new Thickness(0, 2, 0, 2), Width = Szerokosc, Background = Brushes.Transparent };
            var odznaka = new Border
            {
                Width = 24, Height = 24, CornerRadius = new CornerRadius(6), Background = KolorOceny(ocena), Margin = new Thickness(0, 0, 8, 0),
                Child = new TextBlock { Text = ocena, FontWeight = FontWeights.Bold, FontSize = 15, Foreground = Brushes.Black,
                                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            DockPanel.SetDock(odznaka, Dock.Left);
            rzad.Children.Add(odznaka);
            var teksty = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            teksty.Children.Add(new TextBlock { Text = nazwa, Foreground = wybrany ? Zielony : Brushes.White, FontWeight = FontWeights.SemiBold, FontSize = 12.5, FontFamily = Styl.Tekstowa,
                                                TextTrimming = TextTrimming.CharacterEllipsis });
            if (!string.IsNullOrEmpty(opis))
                teksty.Children.Add(new TextBlock { Text = opis, Foreground = Styl.Szary, FontSize = 11, FontFamily = Styl.Tekstowa, TextWrapping = TextWrapping.Wrap });
            rzad.Children.Add(teksty);
            return rzad;
        }
    }
}
