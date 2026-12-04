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
        private readonly TextBlock _tytul;
        private readonly StackPanel _tresc;
        private readonly ScaleTransform _skala = new ScaleTransform(1, 1);
        private string _ostatni;

        private static readonly Brush Zloty = new SolidColorBrush(Color.FromRgb(232, 192, 74));

        private string PlikPozycji { get { return Path.Combine(Pliki.Folder, "panel_" + _klucz + ".txt"); } }

        // domX/domY: domyslne polozenie lewego gornego rogu jako ulamek obszaru roboczego ekranu
        public PanelOkno(string klucz, string tytul, double domX, double domY, double szerokosc)
        {
            _klucz = klucz;
            Title = "Trener Ustawki - " + tytul;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;

            _tytul = new TextBlock
            {
                Text = tytul.ToUpperInvariant(),
                Foreground = Zloty,
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 3)
            };
            var pasek = new Border
            {
                Child = _tytul,
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeAll,
                ToolTip = "Przeciągnij, żeby przesunąć"
            };
            pasek.MouseLeftButtonDown += (s, e) =>
            {
                try { DragMove(); ZapiszPozycje(); }
                catch (Exception) { }
            };

            _tresc = new StackPanel();
            var calosc = new StackPanel { MaxWidth = szerokosc };
            calosc.Children.Add(pasek);
            calosc.Children.Add(_tresc);

            Content = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(215, 18, 18, 26)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(230, 201, 162, 39)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(10, 6, 10, 8),
                Child = calosc,
                LayoutTransform = _skala
            };

            var obszar = SystemParameters.WorkArea;
            Left = obszar.Left + domX * obszar.Width;
            Top = obszar.Top + domY * obszar.Height;
            WczytajPozycje();
        }

        // Pusta lista lub null = schowaj
        public void Pokaz(List<Wiersz> wiersze, double skala)
        {
            if (wiersze == null || wiersze.Count == 0)
            {
                if (IsVisible) Hide();
                return;
            }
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
                else
                    tb = new TextBlock
                    {
                        Text = w.Tekst.Length == 0 ? " " : w.Tekst,
                        Foreground = w.Kolor,
                        FontSize = w.Tekst.Length == 0 ? 5 : w.Rozmiar,
                        FontWeight = w.Gruby ? FontWeights.Bold : FontWeights.Normal,
                        TextWrapping = TextWrapping.Wrap
                    };
                if (w.KartaId != null)
                {
                    tb.ToolTip = PodgladKarty(w.KartaId);
                    ToolTipService.SetInitialShowDelay(tb, 150);
                    ToolTipService.SetShowDuration(tb, 60000);
                    tb.Cursor = Cursors.Help;
                }
                if (w.Klik != null)
                {
                    var akcja = w.Klik;
                    tb.Cursor = Cursors.Hand;
                    tb.ToolTip = "Kliknij";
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

        public static FrameworkElement Karta(string id, string nazwa, int poziom, bool mam, bool wKarczmie, bool kluczowa)
        {
            var siatka = new Grid { Height = 30, Width = 310, Margin = new Thickness(0, 1, 0, 1) };
            var tlo = Obraz("https://art.hearthstonejson.com/v1/tiles/" + id + ".png");
            if (tlo != null)
                siatka.Children.Add(new Image { Source = tlo, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Right, Width = 200, Opacity = mam ? 0.45 : 1 });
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
                Text = nazwa, Foreground = mam ? Brushes.Gray : Brushes.White, FontWeight = FontWeights.Bold, FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center, MaxWidth = 210, TextTrimming = TextTrimming.CharacterEllipsis,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 4, ShadowDepth = 1, Opacity = 1 }
            });
            siatka.Children.Add(rzad);

            if (mam || wKarczmie)
                siatka.Children.Add(new Border
                {
                    HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0),
                    Background = wKarczmie ? Zielony : new SolidColorBrush(Color.FromArgb(200, 30, 30, 40)),
                    CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 1, 5, 1),
                    Child = new TextBlock
                    {
                        Text = wKarczmie ? "W KARCZMIE" : "✓ masz", FontSize = 11, FontWeight = FontWeights.Bold,
                        Foreground = wKarczmie ? Brushes.Black : Zielony
                    }
                });
            return new Border
            {
                Child = siatka, CornerRadius = new CornerRadius(3), ClipToBounds = true,
                BorderBrush = wKarczmie ? Zielony : new SolidColorBrush(Color.FromRgb(60, 60, 75)),
                BorderThickness = new Thickness(wKarczmie ? 2 : 1)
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
            var rzad = new DockPanel { Margin = new Thickness(0, 2, 0, 2), Width = 310, Background = Brushes.Transparent };
            var odznaka = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(4), Background = KolorOceny(ocena), Margin = new Thickness(0, 0, 8, 0),
                Child = new TextBlock { Text = ocena, FontWeight = FontWeights.Bold, FontSize = 15, Foreground = Brushes.Black,
                                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            DockPanel.SetDock(odznaka, Dock.Left);
            rzad.Children.Add(odznaka);
            var teksty = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            teksty.Children.Add(new TextBlock { Text = nazwa, Foreground = wybrany ? Zielony : Brushes.White, FontWeight = FontWeights.Bold, FontSize = 13,
                                                TextTrimming = TextTrimming.CharacterEllipsis });
            if (!string.IsNullOrEmpty(opis))
                teksty.Children.Add(new TextBlock { Text = opis, Foreground = Brushes.LightGray, FontSize = 11.5 });
            rzad.Children.Add(teksty);
            return rzad;
        }
    }
}
