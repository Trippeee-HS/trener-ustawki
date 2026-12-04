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

        // karczma: (pozycja, CardID) od lewej; build: wybrany build albo null
        public void Aktualizuj(List<KeyValuePair<int, string>> karczma, Build build, Notatki n)
        {
            Rect gra;
            if (build == null || karczma == null || karczma.Count == 0 || !OknoStrzalki.ObszarGry(this, out gra) || gra.Height < 200)
            {
                if (IsVisible) Hide();
                return;
            }

            // Ktore karty z oferty sa w buildzie
            var trafienia = new List<Tuple<int, string>>();   // indeks w ofercie, rola
            for (int i = 0; i < karczma.Count; i++)
            {
                var kb = build.Karty.FirstOrDefault(k => k.Id == karczma[i].Value && k.Rola == "CORE")
                         ?? build.Karty.FirstOrDefault(k => k.Id == karczma[i].Value);
                if (kb != null)
                    trafienia.Add(Tuple.Create(i, kb.Rola));
            }
            if (trafienia.Count == 0)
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

            string klucz = string.Join("|", trafienia.Select(t => t.Item1 + t.Item2).ToArray()) + "|" + karczma.Count + "|" + gra.Height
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
                    Background = new SolidColorBrush(kluczowa ? Color.FromRgb(255, 200, 40) : Color.FromRgb(120, 220, 120)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(40, 25, 0)),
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
                var podpis = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(225, 18, 18, 26)),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(5, 1, 5, 2),
                    Margin = new Thickness(0, 2, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = kluczowa ? "kluczowa" : "do buildu",
                        Foreground = Brushes.White,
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
        }
    }
}
