// Trener Ustawki - instalator w jednym pliku: TrenerUstawki.exe uruchomiony z dowolnego miejsca
// (np. z Pobranych) sam sie instaluje do %LocalAppData%\TrenerUstawki, tworzy skroty i uruchamia.
// Tu tez: zapis instalatora na pulpicie (do wyslania znajomym) i odinstalowanie.
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;

namespace TrenerUstawki
{
    public static class Instalator
    {
        public static string FolderProgramu
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrenerUstawki"); }
        }

        public static string ExeProgramu { get { return Path.Combine(FolderProgramu, "TrenerUstawki.exe"); } }

        private static string TenPlik { get { return Assembly.GetExecutingAssembly().Location; } }

        private static string SkrotPulpit
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Trener Ustawki.lnk"); }
        }

        private static string SkrotAutostart
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Trener Ustawki.lnk"); }
        }

        // Czy ten plik jest uruchomiony spoza folderu programu (czyli jako instalator)
        public static bool PotrzebnaInstalacja()
        {
            try
            {
                string tu = Path.GetFullPath(Path.GetDirectoryName(TenPlik)).TrimEnd('\\');
                string cel = Path.GetFullPath(FolderProgramu).TrimEnd('\\');
                return !string.Equals(tu, cel, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Zwraca true, gdy instalacja przejela sprawe (ten proces ma sie zakonczyc)
        public static bool Zainstaluj()
        {
            try
            {
                // Nowsza wersja juz zainstalowana - nie nadpisujemy jej starszym instalatorem, tylko ja uruchamiamy
                int zainstalowana = 0;
                string plikWersji = Path.Combine(Pliki.Folder, "wersja_uruchomiona.txt");
                if (File.Exists(ExeProgramu) && File.Exists(plikWersji))
                    int.TryParse(File.ReadAllText(plikWersji).Trim(), out zainstalowana);
                if (File.Exists(ExeProgramu) && zainstalowana >= Aktualizacje.Wersja)
                {
                    Process.Start(new ProcessStartInfo(ExeProgramu) { WorkingDirectory = FolderProgramu });
                    return true;
                }

                var odp = MessageBox.Show(
                    "Zainstalować Trenera Ustawki?\n\n" +
                    "• Program trafi do: " + FolderProgramu + "\n" +
                    "• Na pulpicie pojawi się skrót, a Trener będzie się uruchamiał razem z Windows\n" +
                    "• Nowe wersje instalują się same\n\n" +
                    "Trener czyta tylko log Hearthstone'a (włączy jego zapis) i pokazuje podpowiedzi nad grą.",
                    "Trener Ustawki – instalacja", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (odp != MessageBoxResult.Yes)
                    return true;

                ZamknijInneKopie();
                Directory.CreateDirectory(FolderProgramu);
                File.Copy(TenPlik, ExeProgramu, true);
                UtworzSkrot(SkrotPulpit, null);
                UtworzSkrot(SkrotAutostart, "/autostart");
                bool logi = LogiHearthstone.Wlacz();

                MessageBox.Show(
                    "Gotowe! Trener Ustawki jest zainstalowany.\n\n" +
                    "• Skrót „Trener Ustawki” jest na pulpicie, a ikona Trenera przy zegarze\n" +
                    "• Okienka pojawią się, gdy włączysz grę w Ustawce\n" +
                    (logi ? "• Jeśli Hearthstone jest teraz włączony, uruchom go ponownie (żeby zaczął zapisywać log)\n" : "") +
                    "\nTen plik instalatora możesz już usunąć.",
                    "Trener Ustawki", MessageBoxButton.OK, MessageBoxImage.Information);

                Process.Start(new ProcessStartInfo(ExeProgramu) { WorkingDirectory = FolderProgramu });
                return true;
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Instalacja: " + ex);
                MessageBox.Show("Nie udało się zainstalować Trenera: " + ex.Message, "Trener Ustawki", MessageBoxButton.OK, MessageBoxImage.Error);
                return true;
            }
        }

        private static void ZamknijInneKopie()
        {
            int ja = Process.GetCurrentProcess().Id;
            foreach (var p in Process.GetProcessesByName("TrenerUstawki"))
            {
                try
                {
                    if (p.Id != ja)
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                }
                catch (Exception) { }
            }
            Thread.Sleep(300);
        }

        // Skrot przez WScript.Shell (COM), bez PowerShella
        private static void UtworzSkrot(string sciezka, string argumenty)
        {
            try
            {
                var typ = Type.GetTypeFromProgID("WScript.Shell");
                object powloka = Activator.CreateInstance(typ);
                object skrot = typ.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, powloka, new object[] { sciezka });
                var ts = skrot.GetType();
                ts.InvokeMember("TargetPath", BindingFlags.SetProperty, null, skrot, new object[] { ExeProgramu });
                ts.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, skrot, new object[] { FolderProgramu });
                ts.InvokeMember("IconLocation", BindingFlags.SetProperty, null, skrot, new object[] { ExeProgramu + ",0" });
                if (argumenty != null)
                    ts.InvokeMember("Arguments", BindingFlags.SetProperty, null, skrot, new object[] { argumenty });
                ts.InvokeMember("Save", BindingFlags.InvokeMethod, null, skrot, null);
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Skrot " + sciezka + ": " + ex.Message);
            }
        }

        // Kopia programu na pulpicie - ten jeden plik wystarczy wyslac znajomemu
        public static void ZapiszInstalatorNaPulpicie()
        {
            try
            {
                string cel = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Trener Ustawki - instalator.exe");
                File.Copy(TenPlik, cel, true);
                MessageBox.Show(
                    "Zapisałem instalator na pulpicie: „Trener Ustawki - instalator.exe”.\n\n" +
                    "Wyślij ten jeden plik znajomemu. Po uruchomieniu Trener sam się zainstaluje i będzie się aktualizował.\n\n" +
                    "Windows może pokazać ostrzeżenie „System Windows ochronił ten komputer” (program nie ma płatnego podpisu) – " +
                    "wtedy „Więcej informacji” → „Uruchom mimo to”.",
                    "Trener Ustawki", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nie udało się zapisać instalatora: " + ex.Message, "Trener Ustawki");
            }
        }

        // Odinstalowanie: skroty, program, opcjonalnie dane. Zwraca true, gdy Trener ma sie zamknac.
        public static bool Odinstaluj()
        {
            var odp = MessageBox.Show("Odinstalować Trenera Ustawki?\n\nUsunę program i skróty (pulpit, autostart).",
                                      "Trener Ustawki", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (odp != MessageBoxResult.Yes)
                return false;
            bool dane = MessageBox.Show("Usunąć też historię gier, statystyki i ustawienia?\n\n(„Nie” = zostaną, przydadzą się przy ponownej instalacji)",
                                        "Trener Ustawki", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
            try { if (File.Exists(SkrotPulpit)) File.Delete(SkrotPulpit); } catch (Exception) { }
            try { if (File.Exists(SkrotAutostart)) File.Delete(SkrotAutostart); } catch (Exception) { }
            // Folder programu (i danych) usuwa cmd po zamknieciu Trenera
            string polecenie = "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + FolderProgramu + "\"" +
                               (dane ? " & rmdir /s /q \"" + Pliki.Folder + "\"" : "");
            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", polecenie)
                {
                    CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath()
                });
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Odinstalowanie: " + ex.Message);
            }
            MessageBox.Show("Trener Ustawki został odinstalowany." + (dane ? "" : "\nTwoje dane zostały w: " + Pliki.Folder),
                            "Trener Ustawki", MessageBoxButton.OK, MessageBoxImage.Information);
            return true;
        }
    }
}
