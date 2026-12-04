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
                var tb = new TextBlock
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
                    tb.MouseEnter += delegate { tb.TextDecorations = TextDecorations.Underline; };
                    tb.MouseLeave += delegate { tb.TextDecorations = null; };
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
}
