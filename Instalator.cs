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

                var odp = MessageBox.Show(J.T(
                    "Zainstalować Trenera Ustawki?\n\n" +
                    "• Program trafi do: " + FolderProgramu + "\n" +
                    "• Na pulpicie pojawi się skrót, a Trener będzie się uruchamiał razem z Windows\n" +
                    "• Nowe wersje instalują się same\n" +
                    "• Pierwsze " + Licencja.DarmoweGry + " Ustawki za darmo, potem pełna wersja " + Licencja.Cena + " jednorazowo\n\n" +
                    "Trener czyta tylko log Hearthstone'a (włączy jego zapis) i pokazuje podpowiedzi nad grą.",
                    "Install Trener Ustawki?\n\n" +
                    "• It goes to: " + FolderProgramu + "\n" +
                    "• A desktop shortcut is added and Trener starts with Windows\n" +
                    "• New versions install automatically\n" +
                    "• First " + Licencja.DarmoweGry + " Battlegrounds games free, then the full version is " + Licencja.Cena + " one-time\n\n" +
                    "Trener only reads the Hearthstone log (it enables logging) and shows tips over the game."),
                    J.T("Trener Ustawki – instalacja", "Trener Ustawki – setup"), MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (odp != MessageBoxResult.Yes)
                    return true;

                ZamknijInneKopie();
                Directory.CreateDirectory(FolderProgramu);
                File.Copy(TenPlik, ExeProgramu, true);
                UtworzSkrot(SkrotPulpit, null);
                UtworzSkrot(SkrotAutostart, "/autostart");
                bool logi = LogiHearthstone.Wlacz();

                MessageBox.Show(J.T(
                    "Gotowe! Trener Ustawki jest zainstalowany.\n\n" +
                    "• Skrót „Trener Ustawki” jest na pulpicie – otwiera menu Trenera (ustawienia, statystyki, pełna wersja)\n" +
                    "• Okienka pojawią się, gdy włączysz grę w Ustawce\n" +
                    (logi ? "• Jeśli Hearthstone jest teraz włączony, uruchom go ponownie (żeby zaczął zapisywać log)\n" : "") +
                    "\nTen plik instalatora możesz już usunąć.",
                    "Done! Trener Ustawki is installed.\n\n" +
                    "• The “Trener Ustawki” shortcut is on your desktop – it opens the Trener menu (settings, stats, full version)\n" +
                    "• Its windows appear when you start a Battlegrounds game\n" +
                    (logi ? "• If Hearthstone is running now, restart it (so it starts writing the log)\n" : "") +
                    "\nYou can delete this installer file now."),
                    "Trener Ustawki", MessageBoxButton.OK, MessageBoxImage.Information);

                Process.Start(new ProcessStartInfo(ExeProgramu) { WorkingDirectory = FolderProgramu });
                return true;
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Instalacja: " + ex);
                MessageBox.Show(J.T("Nie udało się zainstalować Trenera: ", "Could not install Trener: ") + ex.Message, "Trener Ustawki", MessageBoxButton.OK, MessageBoxImage.Error);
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
                MessageBox.Show(J.T(
                    "Zapisałem instalator na pulpicie: „Trener Ustawki - instalator.exe”.\n\n" +
                    "Wyślij ten jeden plik znajomemu. Po uruchomieniu Trener sam się zainstaluje i będzie się aktualizował.\n\n" +
                    "Windows może pokazać ostrzeżenie „System Windows ochronił ten komputer” (program nie ma płatnego podpisu) – " +
                    "wtedy „Więcej informacji” → „Uruchom mimo to”.",
                    "I saved the installer to your desktop: “Trener Ustawki - instalator.exe”.\n\n" +
                    "Send this one file to a friend. When run, Trener installs itself and keeps itself updated.\n\n" +
                    "Windows may show “Windows protected your PC” (the program has no paid signature) – " +
                    "then click “More info” → “Run anyway”."),
                    "Trener Ustawki", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(J.T("Nie udało się zapisać instalatora: ", "Could not save the installer: ") + ex.Message, "Trener Ustawki");
            }
        }

        // Odinstalowanie: skroty, program, opcjonalnie dane. Zwraca true, gdy Trener ma sie zamknac.
        public static bool Odinstaluj()
        {
            var odp = MessageBox.Show(J.T("Odinstalować Trenera Ustawki?\n\nUsunę program i skróty (pulpit, autostart).", "Uninstall Trener Ustawki?\n\nThis removes the program and its shortcuts (desktop, autostart)."),
                                      "Trener Ustawki", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (odp != MessageBoxResult.Yes)
                return false;
            bool dane = MessageBox.Show(J.T("Usunąć też historię gier, statystyki i ustawienia?\n\n(„Nie” = zostaną, przydadzą się przy ponownej instalacji)", "Also delete your game history, statistics and settings?\n\n(“No” = they stay, useful if you reinstall)"),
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
            MessageBox.Show(J.T("Trener Ustawki został odinstalowany.", "Trener Ustawki has been uninstalled.") + (dane ? "" : J.T("\nTwoje dane zostały w: ", "\nYour data stays in: ") + Pliki.Folder),
                            "Trener Ustawki", MessageBoxButton.OK, MessageBoxImage.Information);
            return true;
        }
    }
}
