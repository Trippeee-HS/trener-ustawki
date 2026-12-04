# Trener Ustawki

Pomocnik do trybu Ustawka (Battlegrounds) w Hearthstone. Działa jako małe okienko nad grą i czyta tylko log gry (Power.log) – nie dotyka pamięci gry.

## Instalacja
1. Pobierz to repozytorium jako ZIP (zielony przycisk **Code → Download ZIP**) i rozpakuj.
2. Kliknij dwa razy `zbuduj.bat`. Program zbuduje się kompilatorem wbudowanym w Windows – nic nie trzeba instalować.
3. Przy pierwszym uruchomieniu Trener włącza zapis logu w Hearthstone – uruchom grę ponownie.

Kolejne wersje Trener instaluje sam (po zamknięciu Hearthstone).

## Co robi
- plan podnoszenia poziomu karczmy, złoto, koszt ulepszenia i strzałka nad przyciskiem ulepszenia,
- ocena bohaterów przy wyborze (publiczne statystyki Firestone) – w okienku i nad portretami bohaterów,
- plemiona w grze, plansze rywali, pary do potrojenia,
- buildy pasujące do plemion w grze i poradnik buildów (dane Firestone),
- historia gier i statystyki,
- notatki o plemionach i bohaterach.

Zamykanie: ikona przy zegarze → prawy klik → **Zamknij Trenera**.

## Wydanie nowej wersji
Zwiększ `Wersja` w `Aktualizacje.cs` i pierwszą linię `wersja.txt` (pozostałe linie to lista plików do pobrania).
