// Trener Ustawki - krotka (5 s) animacja powitalna przy recznym uruchomieniu
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace TrenerUstawki
{
    public class OknoPowitania : Window
    {
        public OknoPowitania()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 460;
            Height = 330;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Opacity = 0;

            var siatka = new Grid { Width = 420, Height = 290 };

            // Zlota poswiata za tarcza
            var poswiata = new Ellipse
            {
                Width = 210, Height = 210, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 0, 0),
                Fill = new RadialGradientBrush(Color.FromArgb(150, 232, 192, 74), Color.FromArgb(0, 232, 192, 74)), Opacity = 0
            };
            siatka.Children.Add(poswiata);

            // Tarcza z litera T (ten sam ksztalt co ikona)
            var tarcza = new Grid { Width = 120, Height = 136, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 40, 0, 0),
                                    RenderTransformOrigin = new Point(0.5, 0.5) };
            var skala = new ScaleTransform(0.4, 0.4);
            tarcza.RenderTransform = skala;
            var ksztalt = Geometry.Parse("M14,0 L106,0 Q120,0 120,14 L120,62 Q120,104 60,136 Q0,104 0,62 L0,14 Q0,0 14,0 Z");
            var zloto = new LinearGradientBrush(Color.FromRgb(255, 222, 120), Color.FromRgb(200, 140, 40), 90);
            var wnetrze = new LinearGradientBrush(Color.FromRgb(46, 32, 82), Color.FromRgb(22, 16, 40), 90);
            tarcza.Children.Add(new Path { Data = ksztalt, Fill = zloto, Stretch = Stretch.Fill,
                                           Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 18, ShadowDepth = 4, Opacity = 0.8 } });
            tarcza.Children.Add(new Path { Data = ksztalt, Fill = wnetrze, Stretch = Stretch.Fill, Margin = new Thickness(7, 7, 7, 9) });
            tarcza.Children.Add(new Path
            {
                Data = Geometry.Parse("M10,18 L110,18 L104,38 L76,38 L74,96 L84,110 L36,110 L46,96 L44,38 L16,38 Z"),
                Fill = new LinearGradientBrush(Color.FromRgb(255, 230, 130), Color.FromRgb(225, 150, 40), 90),
                Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 0, 0)
            });
            siatka.Children.Add(tarcza);

            // Napis i podpis
            var napis = new TextBlock
            {
                Text = "TRENER USTAWKI", FontFamily = Styl.Tytulowa, FontWeight = FontWeights.Bold, FontSize = 30, Foreground = Styl.Zloty,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 190, 0, 0), Opacity = 0,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 2, Opacity = 0.9 }
            };
            siatka.Children.Add(napis);
            var podpis = new TextBlock
            {
                Text = J.T("Hearthstone Battlegrounds · wersja ", "Hearthstone Battlegrounds · version ") + Aktualizacje.Wersja,
                FontFamily = Styl.Tekstowa, FontSize = 13, Foreground = Styl.Szary, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 232, 0, 0), Opacity = 0
            };
            siatka.Children.Add(podpis);

            // Pasek "ladowania"
            var tloPaska = new Border { Width = 220, Height = 4, CornerRadius = new CornerRadius(2), Background = Styl.TloKafelka,
                                        VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 264, 0, 0) };
            var pasek = new Border { Width = 0, Height = 4, CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left,
                                     Background = new LinearGradientBrush(Color.FromRgb(201, 154, 46), Color.FromRgb(255, 222, 120), 0) };
            tloPaska.Child = pasek;
            siatka.Children.Add(tloPaska);

            Content = Styl.Ramka(siatka, new Thickness(12));
            MouseLeftButtonDown += delegate { Close(); };   // klik = pomin

            Loaded += delegate
            {
                Func<double, double, double, double, DoubleAnimation> anim = (od, doW, start, czas) =>
                    new DoubleAnimation(od, doW, TimeSpan.FromSeconds(czas))
                    {
                        BeginTime = TimeSpan.FromSeconds(start),
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                BeginAnimation(OpacityProperty, anim(0, 1, 0, 0.4));
                skala.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.4, 1, TimeSpan.FromSeconds(0.9))
                    { BeginTime = TimeSpan.FromSeconds(0.2), EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 } });
                skala.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.4, 1, TimeSpan.FromSeconds(0.9))
                    { BeginTime = TimeSpan.FromSeconds(0.2), EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 } });
                var puls = new DoubleAnimation(0.35, 1, TimeSpan.FromSeconds(1.1))
                    { BeginTime = TimeSpan.FromSeconds(0.6), AutoReverse = true, RepeatBehavior = new RepeatBehavior(2) };
                poswiata.BeginAnimation(OpacityProperty, puls);
                napis.BeginAnimation(OpacityProperty, anim(0, 1, 1.0, 0.8));
                podpis.BeginAnimation(OpacityProperty, anim(0, 1, 1.5, 0.8));
                pasek.BeginAnimation(WidthProperty, new DoubleAnimation(0, 220, TimeSpan.FromSeconds(3.6)) { BeginTime = TimeSpan.FromSeconds(0.8) });
                var znikanie = anim(1, 0, 4.5, 0.5);
                znikanie.Completed += delegate { Close(); };
                BeginAnimation(OpacityProperty, znikanie, HandoffBehavior.Compose);
            };
        }
    }
}
