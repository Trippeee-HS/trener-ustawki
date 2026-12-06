// Trener Ustawki - strzalka nad przyciskiem ulepszenia karczmy
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Ksztalt = System.Windows.Shapes.Path;

namespace TrenerUstawki
{
    public class OknoStrzalki : Window
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string klasa, string tytul);
        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int idx);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int idx, int val);

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x20;
        private const int WS_EX_TOOLWINDOW = 0x80;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private const double Szer = 62, Wys = 83;   // ok. 70% pierwotnej wielkosci

        // Pozycja celu (czubek strzalki) wzgledem okna gry:
        // x jako odleglosc od srodka w jednostkach wysokosci okna, y jako ulamek wysokosci.
        // Plansza Hearthstone skaluje sie z wysokoscia okna, wiec dziala to dla roznych rozdzielczosci.
        private double _dx = -0.165, _y = 0.17;
        private bool _kalibracja;
        private readonly TextBlock _podpis;
        private readonly Ksztalt _ksztalt;
        private bool _clickThrough = true;

        private static string PlikPozycji { get { return Path.Combine(Pliki.Folder, "strzalka.txt"); } }

        public bool Skalibrowana { get { return File.Exists(PlikPozycji); } }
        public bool Kalibracja { get { return _kalibracja; } }

        public OknoStrzalki()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 260;
            Height = Wys + 70;

            _ksztalt = new Ksztalt
            {
                Data = Geometry.Parse("M 25,0 L 65,0 L 65,70 L 90,70 L 45,120 L 0,70 L 25,70 Z"),
                Fill = new SolidColorBrush(Color.FromRgb(255, 200, 40)),
                Stroke = new SolidColorBrush(Color.FromRgb(90, 50, 0)),
                StrokeThickness = 3,
                Width = Szer,
                Height = Wys,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 12, ShadowDepth = 0, Opacity = 0.9 }
            };
            _podpis = new TextBlock
            {
                Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.FromArgb(220, 18, 18, 26)),
                FontSize = 13,
                Padding = new Thickness(6, 3, 6, 3),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                HorizontalAlignment = HorizontalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
            panel.Children.Add(_podpis);
            panel.Children.Add(_ksztalt);
            Content = panel;

            // Delikatne podskakiwanie
            var tr = new TranslateTransform();
            _ksztalt.RenderTransform = tr;
            var anim = new DoubleAnimation(0, -10, new Duration(TimeSpan.FromMilliseconds(450)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase()
            };
            tr.BeginAnimation(TranslateTransform.YProperty, anim);

            MouseLeftButtonDown += (s, e) =>
            {
                if (!_kalibracja) return;
                try { DragMove(); } catch (Exception) { }
            };
            MouseRightButtonUp += (s, e) => { if (_kalibracja) ZakonczKalibracje(true); };

            SourceInitialized += delegate { UstawPrzezroczystoscKlikniec(true); };
            WczytajPozycje();
        }

        private void UstawPrzezroczystoscKlikniec(bool przezroczyste)
        {
            _clickThrough = przezroczyste;
            var h = new WindowInteropHelper(this).Handle;
            if (h == IntPtr.Zero) return;
            int ex = GetWindowLong(h, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            ex = przezroczyste ? ex | WS_EX_TRANSPARENT : ex & ~WS_EX_TRANSPARENT;
            SetWindowLong(h, GWL_EXSTYLE, ex);
        }

        // Prostokat obszaru gry w jednostkach WPF; false, gdy Hearthstone nie dziala
        public static bool ObszarGry(Visual v, out Rect r)
        {
            r = Rect.Empty;
            IntPtr h = FindWindow(null, "Hearthstone");
            if (h == IntPtr.Zero) return false;
            RECT c;
            if (!GetClientRect(h, out c) || c.Bottom <= 0) return false;
            var p = new POINT();
            if (!ClientToScreen(h, ref p)) return false;
            double sx = 1, sy = 1;
            var src = PresentationSource.FromVisual(v);
            if (src != null && src.CompositionTarget != null)
            {
                sx = src.CompositionTarget.TransformFromDevice.M11;
                sy = src.CompositionTarget.TransformFromDevice.M22;
            }
            r = new Rect(p.X * sx, p.Y * sy, c.Right * sx, c.Bottom * sy);
            return true;
        }

        // Wolane co odswiezenie Trenera
        public void Aktualizuj(bool pokaz)
        {
            if (_kalibracja)
                return;
            Rect gra;
            if (!pokaz || !ObszarGry(this, out gra))
            {
                if (IsVisible) Hide();
                return;
            }
            if (!IsVisible)
            {
                Show();
                UstawPrzezroczystoscKlikniec(true);
            }
            double tx = gra.Left + gra.Width / 2 + _dx * gra.Height;
            double ty = gra.Top + _y * gra.Height;
            Left = tx - Width / 2;
            Top = ty - Height;   // czubek strzalki na dole okna
            Topmost = true;
        }

        public void ZacznijKalibracje()
        {
            _kalibracja = true;
            _podpis.Text = J.T("Przeciągnij strzałkę tak, żeby czubek wskazywał przycisk ulepszenia karczmy.\nPotem kliknij na niej PRAWYM przyciskiem, żeby zapisać.", "Drag the arrow so its tip points at the tavern upgrade button.\nThen RIGHT-click it to save.");
            _podpis.Visibility = Visibility.Visible;
            Rect gra;
            bool jestGra = ObszarGry(this, out gra);
            if (!jestGra)
                gra = new Rect(SystemParameters.WorkArea.Left, SystemParameters.WorkArea.Top,
                               SystemParameters.WorkArea.Width, SystemParameters.WorkArea.Height);
            Show();
            UstawPrzezroczystoscKlikniec(false);
            Left = gra.Left + gra.Width / 2 + _dx * gra.Height - Width / 2;
            Top = gra.Top + _y * gra.Height - Height;
            Topmost = true;
        }

        private void ZakonczKalibracje(bool zapisz)
        {
            Rect gra;
            if (zapisz && ObszarGry(this, out gra) && gra.Height > 0)
            {
                double tx = Left + Width / 2;
                double ty = Top + Height;
                _dx = (tx - (gra.Left + gra.Width / 2)) / gra.Height;
                _y = (ty - gra.Top) / gra.Height;
                ZapiszPozycje();
            }
            else if (zapisz)
            {
                MessageBox.Show(J.T("Nie widzę okna Hearthstone. Włącz grę i ustaw strzałkę jeszcze raz.", "I can't see the Hearthstone window. Start the game and calibrate the arrow again."), "Trener Ustawki");
            }
            _kalibracja = false;
            _podpis.Visibility = Visibility.Collapsed;
            UstawPrzezroczystoscKlikniec(true);
            Hide();
        }

        private void WczytajPozycje()
        {
            try
            {
                if (!File.Exists(PlikPozycji)) return;
                var cz = File.ReadAllText(PlikPozycji).Split(';');
                double a, b;
                if (cz.Length >= 2 && double.TryParse(cz[0], NumberStyles.Float, CultureInfo.InvariantCulture, out a)
                    && double.TryParse(cz[1], NumberStyles.Float, CultureInfo.InvariantCulture, out b))
                {
                    _dx = a;
                    _y = b;
                }
            }
            catch (Exception) { }
        }

        private void ZapiszPozycje()
        {
            try
            {
                Directory.CreateDirectory(Pliki.Folder);
                File.WriteAllText(PlikPozycji, _dx.ToString(CultureInfo.InvariantCulture) + ";" + _y.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception) { }
        }
    }
}
