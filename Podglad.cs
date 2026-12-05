// Trener Ustawki - podglad ostatniej znanej planszy rywala po najechaniu myszka na tablice graczy
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace TrenerUstawki
{
    public class OknoPodgladu : Window
    {
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int idx);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int idx, int val);

        private string _klucz;

        public OknoPodgladu()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            IsHitTestVisible = false;
            SourceInitialized += delegate
            {
                // Klikniecia przechodza do gry; okno nie pojawia sie w Alt+Tab
                var h = new WindowInteropHelper(this).Handle;
                SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x20 | 0x80 | 0x08000000);
            };
        }

        // klucz: zmienia sie, gdy trzeba przerysowac zawartosc; tresc tworzona tylko wtedy
        public void Pokaz(string klucz, Func<FrameworkElement> tresc, double x, double y, double maxDol)
        {
            if (klucz != _klucz)
            {
                _klucz = klucz;
                Content = Styl.Ramka(tresc(), new Thickness(10, 8, 10, 9));
            }
            if (!IsVisible)
                Show();
            UpdateLayout();
            double h = ActualHeight;
            if (y + h > maxDol) y = Math.Max(0, maxDol - h);
            if (Math.Abs(Left - x) > 0.5) Left = x;
            if (Math.Abs(Top - y) > 0.5) Top = y;
            Topmost = true;
        }

        public void Schowaj()
        {
            if (IsVisible) Hide();
        }
    }
}
