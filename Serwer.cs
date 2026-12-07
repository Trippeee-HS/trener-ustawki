// Trener Ustawki - polaczenie z serwerem trenerustawki (aktywacja kodu, opinie, raporty bledow)
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;

namespace TrenerUstawki
{
    public static class Serwer
    {
        public const string Adres = "https://kody.trenerustawki.workers.dev";

        // Wysyla JSON metoda POST i zwraca odpowiedz jako slownik. Rzuca wyjatek przy braku polaczenia.
        public static Dictionary<string, object> Wyslij(string sciezka, Dictionary<string, object> dane, int limitMs = 15000)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var js = new JavaScriptSerializer { MaxJsonLength = 1 << 20 };
            byte[] cialo = Encoding.UTF8.GetBytes(js.Serialize(dane));
            var req = (HttpWebRequest)WebRequest.Create(Adres + sciezka);
            req.Method = "POST";
            req.ContentType = "application/json";
            req.UserAgent = "TrenerUstawki/" + Aktualizacje.Wersja;
            req.Timeout = limitMs;
            req.ReadWriteTimeout = limitMs;
            using (var s = req.GetRequestStream())
                s.Write(cialo, 0, cialo.Length);
            string tekst;
            try
            {
                using (var resp = req.GetResponse())
                using (var r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    tekst = r.ReadToEnd();
            }
            catch (WebException ex)
            {
                // Odpowiedz z kodem bledu (np. 429) tez ma tresc JSON
                if (ex.Response == null) throw;
                using (var r = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8))
                    tekst = r.ReadToEnd();
            }
            var wynik = js.Deserialize<Dictionary<string, object>>(tekst);
            return wynik ?? new Dictionary<string, object>();
        }

        public static bool Ok(Dictionary<string, object> odp)
        {
            object v;
            return odp != null && odp.TryGetValue("ok", out v) && v is bool && (bool)v;
        }

        public static string Powod(Dictionary<string, object> odp)
        {
            object v;
            return odp != null && odp.TryGetValue("powod", out v) && v != null ? v.ToString() : "";
        }
    }

    // ----------------------------------------------------------------------
    // Raporty bledow: zapisujemy blad, a przy nastepnym uruchomieniu pytamy, czy wyslac

    public static class RaportyBledow
    {
        private static string Plik { get { return Path.Combine(Pliki.Folder, "awaria.txt"); } }
        private static int _zapisane;

        public static void Zapisz(Exception ex, string skad)
        {
            try
            {
                // Najwyzej kilka bledow na uruchomienie (ten sam blad potrafi sie powtarzac)
                if (Interlocked.Increment(ref _zapisane) > 3) return;
                Directory.CreateDirectory(Pliki.Folder);
                File.AppendAllText(Plik, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + skad + "] " + ex + "\r\n\r\n", Encoding.UTF8);
            }
            catch (Exception) { }
        }

        // Wolane po starcie okna. Pyta tylko, gdy w poprzednim uruchomieniu byl blad.
        public static void ZapytajOWyslanie()
        {
            try
            {
                if (!File.Exists(Plik)) return;
                string blad = File.ReadAllText(Plik, Encoding.UTF8);
                File.Delete(Plik);
                if (blad.Trim().Length == 0) return;
                var odp = MessageBox.Show(
                    J.T("Podczas ostatniego uruchomienia Trener napotkał błąd.\n\nCzy wysłać raport do autora? Zawiera tylko opis błędu, numer wersji i ostatnie wpisy z dziennika Trenera. Dzięki temu poprawię błąd szybciej.",
                        "Trener ran into an error last time.\n\nSend a report to the author? It only contains the error description, the version number and the last entries from Trener's log. It helps me fix it faster."),
                    "Trener Ustawki", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (odp != MessageBoxResult.Yes) return;
                string log = "";
                try
                {
                    string plikLogu = Path.Combine(Pliki.Folder, "log.txt");
                    if (File.Exists(plikLogu))
                    {
                        var linie = File.ReadAllLines(plikLogu, Encoding.UTF8);
                        log = string.Join("\n", linie.Skip(Math.Max(0, linie.Length - 120)));
                    }
                }
                catch (Exception) { }
                var dane = new Dictionary<string, object>
                {
                    { "blad", blad.Length > 19000 ? blad.Substring(0, 19000) : blad },
                    { "log", log.Length > 39000 ? log.Substring(log.Length - 39000) : log },
                    { "wersja", Aktualizacje.Wersja },
                    { "system", Environment.OSVersion.VersionString },
                    { "jezyk", J.EN ? "en" : "pl" }
                };
                var w = new Thread(() =>
                {
                    try
                    {
                        var wynik = Serwer.Wyslij("/raport", dane);
                        Pliki.Loguj("Raport bledu wyslany: " + (Serwer.Ok(wynik) ? "ok" : Serwer.Powod(wynik)));
                    }
                    catch (Exception ex) { Pliki.Loguj("Raport bledu (wysylka): " + ex.Message); }
                }) { IsBackground = true };
                w.Start();
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Raport bledu: " + ex.Message);
            }
        }
    }
}
