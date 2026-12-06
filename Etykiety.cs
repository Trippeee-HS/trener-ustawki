// Trener Ustawki - napisy nad bohaterami przy wyborze bohatera
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace TrenerUstawki
{
    public class OknoEtykiet : Window
    {
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int idx);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int idx, int val);

        // Srodki portretow bohaterow (odleglosc od srodka ekranu w jednostkach wysokosci okna gry)
        // i dolna krawedz napisu (ulamek wysokosci) - zmierzone na ekranie wyboru bohatera 16:9.
        private static readonly double[] Srodki = { -0.472, -0.153, 0.167, 0.486 };
        private const double DolNapisu = 0.287;
        private const double SzerNapisu = 0.29;

        private readonly Canvas _plotno = new Canvas();
        private string _klucz;

        // Kolory i szklo jak w okienkach Trenera
        private static readonly Brush Ramka = new SolidColorBrush(Color.FromArgb(150, 201, 162, 39));
        private static readonly Brush Zielony = Styl.Zielony;
        private static readonly Brush Bialy = Styl.Bialy;
        private static readonly Brush Pomaranczowy = Styl.Pomaranczowy;
        private static readonly Brush Szary = Styl.Szary;

        private static Brush Tlo()
        {
            var tlo = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            tlo.GradientStops.Add(new GradientStop(Color.FromArgb(242, 20, 23, 38), 0));
            tlo.GradientStops.Add(new GradientStop(Color.FromArgb(240, 12, 14, 24), 1));
            return tlo;
        }

        public OknoEtykiet()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            IsHitTestVisible = false;
            Content = _plotno;
            SourceInitialized += delegate
            {
                // Klikniecia przechodza do gry; okno nie pojawia sie w Alt+Tab
                var h = new WindowInteropHelper(this).Handle;
                SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x20 | 0x80 | 0x08000000);
            };
        }

        // opcje: bohaterowie od lewej do prawej; null = schowaj
        public void Aktualizuj(List<KeyValuePair<string, string>> opcje)
        {
            Rect gra;
            if (opcje == null || opcje.Count == 0 || opcje.Count > 4 || !OknoStrzalki.ObszarGry(this, out gra) || gra.Height < 200)
            {
                if (IsVisible) Hide();
                return;
            }

            if (!IsVisible)
                Show();
            if (Left != gra.Left || Top != gra.Top || Width != gra.Width || Height != gra.Height)
            {
                Left = gra.Left;
                Top = gra.Top;
                Width = gra.Width;
                Height = gra.Height;
                _klucz = null;
            }
            Topmost = true;

            string klucz = string.Join("|", opcje.Select(o => o.Value).ToArray()) + "|" + Bohaterowie.MamDane + "|" + Bohaterowie.TrybDuo + "|" + gra.Height;
            if (klucz == _klucz)
                return;
            _klucz = klucz;
            Rysuj(opcje, gra.Width, gra.Height);
        }

        private void Rysuj(List<KeyValuePair<string, string>> opcje, double w, double h)
        {
            _plotno.Children.Clear();
            var pl = CultureInfo.GetCultureInfo("pl-PL");

            // Ranking wsrod 4 opcji (1 = najlepsze srednie miejsce)
            var staty = opcje.Select(o => Bohaterowie.Znajdz(o.Value)).ToList();
            var kolejnosc = staty.Select((st, idx) => new { St = st, Idx = idx })
                                 .Where(q => q.St != null)
                                 .OrderBy(q => q.St.SrednieMiejsce)
                                 .Select(q => q.Idx).ToList();

            // Przy 4 opcjach uzywamy 4 pozycji; przy mniejszej liczbie - srodkowe
            int przesuniecie = opcje.Count == 4 ? 0 : (4 - opcje.Count) / 2;
            double szer = SzerNapisu * h;
            double czcionka = Math.Max(11, 0.0155 * h);

            for (int i = 0; i < opcje.Count; i++)
            {
                var s = staty[i];
                var panel = new StackPanel();
                if (s == null)
                {
                    panel.Children.Add(Tekst(Bohaterowie.MamDane ? J.T("brak danych", "no data") : J.T("pobieram statystyki...", "loading stats..."), Szary, czcionka, false));
                }
                else
                {
                    int miejsce = kolejnosc.IndexOf(i) + 1;
                    Brush kolor = miejsce == 1 ? Zielony : s.SrednieMiejsce <= (Bohaterowie.TrybDuo ? 2.3 : 4.2) ? Bialy : Pomaranczowy;
                    panel.Children.Add(Tekst("#" + miejsce + J.T("   śr. miejsce ", "   avg. place ") + s.SrednieMiejsce.ToString("0.00", pl), kolor, czcionka * 1.15, true));
                    var lepsze = s.WplywPlemion.Where(k => k.Value < 0).OrderBy(k => k.Value).Take(3)
                                  .Select(k => OknoTrenera.Nazwa(k.Key)).ToArray();
                    if (lepsze.Length > 0)
                        panel.Children.Add(Tekst(J.T("najlepiej: ", "best: ") + string.Join(", ", lepsze), Bialy, czcionka, false));
                }

                var ramka = new Border
                {
                    Background = Tlo(),
                    BorderBrush = Ramka,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10, 5, 10, 6),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 14, ShadowDepth = 3, Opacity = 0.7 },
                    Width = szer,
                    Child = panel
                };
                ramka.Measure(new Size(szer, double.PositiveInfinity));
                double x = w / 2 + Srodki[i + przesuniecie] * h - szer / 2;
                double y = DolNapisu * h - ramka.DesiredSize.Height;
                Canvas.SetLeft(ramka, x);
                Canvas.SetTop(ramka, y);
                _plotno.Children.Add(ramka);
            }
        }

        private static TextBlock Tekst(string t, Brush b, double rozmiar, bool gruby)
        {
            return new TextBlock
            {
                Text = t,
                Foreground = b,
                FontSize = rozmiar,
                FontFamily = Styl.Tekstowa,
                FontWeight = gruby ? FontWeights.SemiBold : FontWeights.Normal,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
        }
    }
}
