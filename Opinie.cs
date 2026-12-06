// Trener Ustawki - prosba o opinie po kilku grach; opinia idzie mailem do autora przez Web3Forms
// (w programie jest tylko klucz formularza, bez adresu e-mail i bez hasel).
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TrenerUstawki
{
    public static class Opinie
    {
        private const string Adres = "https://api.web3forms.com/submit";
        // Klucz formularza z web3forms.com (wiadomosci trafiaja na adres podany przy jego zakladaniu). Pusty = opinie wylaczone.
        private const string Klucz = "";
        private static readonly int[] PoIluGrach = { 3, 25 };   // kiedy zapytac (liczba gier w historii)
        private static string Plik { get { return Path.Combine(Pliki.Folder, "opinie.txt"); } }
        private static bool _pokazane;

        public static bool Wlaczone { get { return Klucz.Length > 0; } }

        // Wolane po skonczonej grze: czy pora zapytac o opinie
        public static void MozeZapytaj(int gier)
        {
            if (_pokazane || !Wlaczone) return;
            try
            {
                string stan = File.Exists(Plik) ? File.ReadAllText(Plik).Trim() : "0";
                if (stan == "nie") return;
                int ostatnio;
                int.TryParse(stan, out ostatnio);
                foreach (var prog in PoIluGrach)
                {
                    if (gier >= prog && ostatnio < prog)
                    {
                        _pokazane = true;
                        Directory.CreateDirectory(Pliki.Folder);
                        File.WriteAllText(Plik, prog.ToString());
                        PokazOkno();
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Opinie: " + ex.Message);
            }
        }

        public static void PokazOkno()
        {
            var w = new Window
            {
                Title = "Trener Ustawki", WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
                SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Topmost = true, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = true
            };
            var sp = new StackPanel { Width = 440 };
            sp.Children.Add(Styl.Tytul(J.T("Jak Ci się podoba Trener?", "How do you like Trener?"), null));
            sp.Children.Add(new TextBlock
            {
                Text = J.T("Twoja opinia pomoże go ulepszyć. Co działa, czego brakuje, co przeszkadza?",
                           "Your feedback helps make it better. What works, what is missing, what bothers you?"),
                Foreground = Styl.Bialy, FontFamily = Styl.Tekstowa, FontSize = 13.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10)
            });

            // Gwiazdki 1-5
            int ocena = 0;
            var gwiazdki = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            var lista = new TextBlock[5];
            for (int i = 0; i < 5; i++)
            {
                int nr = i + 1;
                var g = new TextBlock { Text = "★", FontSize = 30, Foreground = Styl.TloKafelka, Cursor = Cursors.Hand, Margin = new Thickness(0, 0, 6, 0) };
                g.MouseLeftButtonDown += (s, e) =>
                {
                    ocena = nr;
                    for (int k = 0; k < 5; k++) lista[k].Foreground = k < nr ? Styl.Zloty : Styl.TloKafelka;
                    e.Handled = true;
                };
                lista[i] = g;
                gwiazdki.Children.Add(g);
            }
            sp.Children.Add(gwiazdki);

            Func<double, TextBox> pole = wys => new TextBox
            {
                FontFamily = Styl.Tekstowa, FontSize = 13.5, Padding = new Thickness(8, 6, 8, 6), Height = wys, TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = wys > 40, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = Styl.TloKafelka, Foreground = Styl.Bialy, BorderBrush = new SolidColorBrush(Color.FromArgb(120, 201, 162, 39)), CaretBrush = Styl.Zloty
            };
            var wiadomosc = pole(110);
            var kontakt = pole(32);
            sp.Children.Add(wiadomosc);
            sp.Children.Add(new TextBlock { Text = J.T("Twój e-mail (opcjonalnie, jeśli chcesz odpowiedź):", "Your e-mail (optional, if you want a reply):"),
                                            Foreground = Styl.Szary, FontFamily = Styl.Tekstowa, FontSize = 12, Margin = new Thickness(0, 8, 0, 3) });
            sp.Children.Add(kontakt);
            var info = new TextBlock { Foreground = Styl.Szary, FontFamily = Styl.Tekstowa, FontSize = 12, Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap };
            sp.Children.Add(info);

            var przyciski = new WrapPanel { Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            Func<string, Brush, Brush, Button> przycisk = (t, tlo, kolor) => new Button
            {
                Content = t, Padding = new Thickness(14, 7, 14, 7), Margin = new Thickness(8, 0, 0, 0), FontFamily = Styl.Tekstowa, FontWeight = FontWeights.SemiBold,
                FontSize = 13, Background = tlo, Foreground = kolor, BorderThickness = new Thickness(0), Cursor = Cursors.Hand
            };
            var nigdy = przycisk(J.T("Nie pytaj więcej", "Don't ask again"), Styl.TloKafelka, Styl.Szary);
            nigdy.Click += delegate
            {
                try { File.WriteAllText(Plik, "nie"); } catch (Exception) { }
                w.Close();
            };
            var pozniej = przycisk(J.T("Nie teraz", "Not now"), Styl.TloKafelka, Styl.Bialy);
            pozniej.Click += delegate { w.Close(); };
            var wyslij = przycisk(J.T("Wyślij", "Send"), Styl.Zloty, Brushes.Black);
            wyslij.Click += delegate
            {
                if (ocena == 0 && wiadomosc.Text.Trim().Length == 0)
                {
                    info.Text = J.T("Wybierz liczbę gwiazdek albo napisz kilka słów.", "Pick a star rating or write a few words.");
                    return;
                }
                wyslij.IsEnabled = false;
                info.Text = J.T("Wysyłam…", "Sending…");
                string tekst = wiadomosc.Text, odpowiedz = kontakt.Text;
                int o = ocena;
                var watek = new Thread(() =>
                {
                    bool ok = Wyslij(o, tekst, odpowiedz);
                    w.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (ok)
                        {
                            MessageBox.Show(J.T("Dziękujemy za opinię!", "Thanks for your feedback!"), "Trener Ustawki");
                            w.Close();
                        }
                        else
                        {
                            info.Text = J.T("Nie udało się wysłać (brak internetu?). Spróbuj później.", "Could not send (no internet?). Try again later.");
                            info.Foreground = Styl.Czerwony;
                            wyslij.IsEnabled = true;
                        }
                    }));
                });
                watek.IsBackground = true;
                watek.Start();
            };
            przyciski.Children.Add(nigdy);
            przyciski.Children.Add(pozniej);
            przyciski.Children.Add(wyslij);
            sp.Children.Add(przyciski);

            var ramka = Styl.Ramka(sp, new Thickness(20, 14, 20, 16));
            ramka.MouseLeftButtonDown += (s, e) => { try { w.DragMove(); } catch (Exception) { } };
            w.Content = ramka;
            w.Show();
        }

        private static bool Wyslij(int ocena, string tekst, string odpowiedz)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                string tresc = "Ocena: " + (ocena > 0 ? ocena + "/5" : "-") + "\n" +
                               "Wiadomość: " + (string.IsNullOrWhiteSpace(tekst) ? "-" : tekst.Trim()) + "\n" +
                               "Kontakt do odpowiedzi: " + (string.IsNullOrWhiteSpace(odpowiedz) ? "-" : odpowiedz.Trim()) + "\n" +
                               "Wersja: " + Aktualizacje.Wersja + ", język: " + (J.EN ? "en" : "pl") +
                               ", gier: " + Historia.Wczytaj().Count + ", pełna wersja: " + (Licencja.Aktywna ? "tak" : "nie");
                var dane = new System.Collections.Generic.Dictionary<string, object>
                {
                    { "access_key", Klucz },
                    { "subject", "Trener Ustawki – opinia (" + (ocena > 0 ? ocena + "/5" : "bez oceny") + ")" },
                    { "from_name", "Trener Ustawki" },
                    { "message", tresc }
                };
                string json = new JavaScriptSerializer().Serialize(dane);
                using (var wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                    wc.Headers[HttpRequestHeader.Accept] = "application/json";
                    wc.Headers[HttpRequestHeader.UserAgent] = "TrenerUstawki/" + Aktualizacje.Wersja;
                    string odp = wc.UploadString(Adres, "POST", json);
                    Pliki.Loguj("Opinia wyslana: " + (odp.Length > 200 ? odp.Substring(0, 200) : odp));
                    return odp.Contains("\"success\":true") || odp.Contains("\"success\": true");
                }
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Opinia (wysylka): " + ex.Message);
                return false;
            }
        }
    }
}
