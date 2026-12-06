// Trener Ustawki - znaczniki nad kartami w karczmie, ktore naleza do wybranego buildu
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace TrenerUstawki
{
    public class OknoZnacznikow : Window
    {
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int idx);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int idx, int val);

        private readonly Canvas _plotno = new Canvas();
        private string _klucz;

        public OknoZnacznikow()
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
                var h = new WindowInteropHelper(this).Handle;
                SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x20 | 0x80 | 0x08000000);
            };
        }

        // karczma: (pozycja, CardID) od lewej; build: wybrany build albo null;
        // dlaPartnera: w duo - czy karta jest plemienia, ktore zbiera partner (null = brak)
        // ustawienie: dla kazdego stronnika na planszy (od lewej) miejsce, na ktore warto go przestawic (1..n); null = brak
        // najlepszy: indeks karty w ofercie, ktora najbardziej oplaca sie kupic (tury 1-3), -1 = brak
        public void Aktualizuj(List<KeyValuePair<int, string>> karczma, Build build, Notatki n, Func<string, bool> dlaPartnera, int[] ustawienie, int najlepszy)
        {
            Rect gra;
            if (karczma == null) karczma = new List<KeyValuePair<int, string>>();
            if (najlepszy >= karczma.Count) najlepszy = -1;
            bool saZnaczki = karczma.Count > 0 && (build != null || dlaPartnera != null || najlepszy >= 0);
            if ((!saZnaczki && ustawienie == null) || !OknoStrzalki.ObszarGry(this, out gra) || gra.Height < 200)
            {
                if (IsVisible) Hide();
                return;
            }

            // Ktore karty z oferty sa w buildzie
            var trafienia = new List<Tuple<int, string>>();   // indeks w ofercie, rola
            var partner = new List<int>();                    // indeksy kart dla partnera
            for (int i = 0; i < karczma.Count; i++)
            {
                if (build != null)
                {
                    var kb = build.Karty.FirstOrDefault(k => k.Id == karczma[i].Value && k.Rola == "CORE")
                             ?? build.Karty.FirstOrDefault(k => k.Id == karczma[i].Value);
                    if (kb != null)
                        trafienia.Add(Tuple.Create(i, kb.Rola));
                }
                if (dlaPartnera != null && dlaPartnera(karczma[i].Value))
                    partner.Add(i);
            }
            if (trafienia.Count == 0 && partner.Count == 0 && ustawienie == null && najlepszy < 0)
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

            string klucz = string.Join("|", trafienia.Select(t => t.Item1 + t.Item2).ToArray()) + "|p" + string.Join(",", partner.Select(i => i.ToString()).ToArray())
                           + "|u" + (ustawienie == null ? "" : string.Join(",", ustawienie.Select(i => i.ToString()).ToArray()))
                           + "|n" + najlepszy
                           + "|" + karczma.Count + "|" + gra.Height
                           + "|" + n.KarczmaY + "|" + n.KarczmaOdstep;
            if (klucz == _klucz)
                return;
            _klucz = klucz;

            _plotno.Children.Clear();
            double h = gra.Height, w = gra.Width;
            int ile = karczma.Count;
            foreach (var t in trafienia)
            {
                bool kluczowa = t.Item2 == "CORE";
                double x = w / 2 + (t.Item1 - (ile - 1) / 2.0) * n.KarczmaOdstep * h;
                double y = (n.KarczmaY - 0.135) * h;   // nad gwiazdkami poziomu karty
                double r = 0.042 * h;

                var znak = new Border
                {
                    Width = r,
                    Height = r,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    CornerRadius = new CornerRadius(r / 2),
                    Background = kluczowa ? Styl.Zloty : Styl.Zielony,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(20, 16, 8)),
                    BorderThickness = new Thickness(Math.Max(2, r * 0.07)),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 0, Opacity = 0.9 },
                    Child = new TextBlock
                    {
                        Text = kluczowa ? "★" : "+",
                        FontSize = r * 0.62,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(40, 25, 0)),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                // Podpis w stylu okienek Trenera: ciemne szklo, kolorowa obwodka
                var kolor = kluczowa ? Styl.Zloty : Styl.Zielony;
                var podpis = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(235, 16, 18, 30)),
                    BorderBrush = kolor,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(7, 1, 7, 2),
                    Margin = new Thickness(0, 3, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = kluczowa ? J.T("kluczowa", "core") : J.T("do buildu", "for build"),
                        Foreground = kolor,
                        FontFamily = Styl.Tekstowa,
                        FontWeight = FontWeights.SemiBold,
                        FontSize = Math.Max(10, 0.013 * h)
                    }
                };
                var stos = new StackPanel();
                stos.Children.Add(znak);
                stos.Children.Add(podpis);
                stos.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(stos, x - stos.DesiredSize.Width / 2);
                Canvas.SetTop(stos, y - r / 2);
                _plotno.Children.Add(stos);
            }

            // Polprzezroczysta strzalka w prawo na karcie: ta karta pasuje partnerowi (jego plemie)
            foreach (int i in partner)
            {
                double x = w / 2 + (i - (ile - 1) / 2.0) * n.KarczmaOdstep * h;
                double y = (n.KarczmaY - 0.01) * h;      // srodek obrazka karty
                double a = 0.034 * h;
                var strzalka = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M0,0 L10,6 L0,12 L3,6 Z"),
                    Stretch = Stretch.Uniform,
                    Width = a,
                    Height = a * 1.2,
                    Fill = new SolidColorBrush(Color.FromRgb(143, 193, 255)),
                    Stroke = new SolidColorBrush(Color.FromRgb(10, 20, 40)),
                    StrokeThickness = 1,
                    Opacity = 0.75,
                    Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 6, ShadowDepth = 0, Opacity = 0.8 }
                };
                Canvas.SetLeft(strzalka, x + 0.012 * h);
                Canvas.SetTop(strzalka, y - a * 0.6);
                _plotno.Children.Add(strzalka);
            }

            // Najlepszy zakup (tury 1-3): mala zlota gwiazdka w lewym gornym rogu karty
            if (najlepszy >= 0)
            {
                double x = w / 2 + (najlepszy - (ile - 1) / 2.0) * n.KarczmaOdstep * h;
                double y = (n.KarczmaY - 0.075) * h;
                double a = 0.03 * h;
                var gwiazdka = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M10,0 L12.9,6.9 L20,7.6 L14.6,12.3 L16.2,19.5 L10,15.7 L3.8,19.5 L5.4,12.3 L0,7.6 L7.1,6.9 Z"),
                    Stretch = Stretch.Uniform,
                    Width = a,
                    Height = a,
                    Fill = Styl.Zloty,
                    Stroke = new SolidColorBrush(Color.FromRgb(40, 25, 0)),
                    StrokeThickness = 1.2,
                    Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 8, ShadowDepth = 0, Opacity = 0.9 }
                };
                Canvas.SetLeft(gwiazdka, x - 0.05 * h);
                Canvas.SetTop(gwiazdka, y - a / 2);
                _plotno.Children.Add(gwiazdka);
            }

            // Lepsze ustawienie: na stronnikach, ktorych warto przestawic, numer docelowego miejsca
            if (ustawienie != null)
            {
                int nn = ustawienie.Length;
                double yPl = (n.KarczmaY + 0.135) * h;    // gorna czesc kart na Twojej planszy
                for (int i = 0; i < nn; i++)
                {
                    if (ustawienie[i] == i + 1) continue;
                    double x = w / 2 + (i - (nn - 1) / 2.0) * n.KarczmaOdstep * h;
                    var tekst = new TextBlock
                    {
                        Text = "→ " + ustawienie[i],
                        FontFamily = Styl.Tekstowa,
                        FontWeight = FontWeights.Bold,
                        FontSize = Math.Max(12, 0.022 * h),
                        Foreground = new SolidColorBrush(Color.FromRgb(10, 20, 40))
                    };
                    var znak = new Border
                    {
                        Background = Styl.Niebieski,
                        BorderBrush = new SolidColorBrush(Color.FromRgb(10, 20, 40)),
                        BorderThickness = new Thickness(1.5),
                        CornerRadius = new CornerRadius(0.02 * h),
                        Padding = new Thickness(0.008 * h, 0.001 * h, 0.008 * h, 0.002 * h),
                        Child = tekst,
                        Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 8, ShadowDepth = 0, Opacity = 0.9 }
                    };
                    znak.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    Canvas.SetLeft(znak, x - znak.DesiredSize.Width / 2);
                    Canvas.SetTop(znak, yPl - znak.DesiredSize.Height / 2);
                    _plotno.Children.Add(znak);
                }
            }
        }
    }
}
