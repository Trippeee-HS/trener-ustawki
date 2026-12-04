// Trener Ustawki - uproszczony symulator walki
// Uwzglednia: atak, zdrowie, boska tarcze, prowokacje, odrodzenie, jad, szal wichru.
// NIE uwzglednia efektow kart (agonie, aury, przywolania, efekty na poczatku walki) - to przyblizenie.
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Collections.Generic;
using System.Linq;

namespace TrenerUstawki
{
    public class StronnikSym
    {
        public int Atak, Zdrowie, Pozycja;
        public bool Tarcza, Prowokacja, Odrodzenie, Jad, Szal, Agonia;

        public StronnikSym Kopia()
        {
            return (StronnikSym)MemberwiseClone();
        }
    }

    public class MigawkaWalki
    {
        public int Walka;
        public int Tura;
        public string Rywal;
        public string StartGry;
        public int Wynik = -1;      // po walce: 0 wygrana, 1 remis, 2 porazka; -1 nieznany
        public List<StronnikSym> Nasi = new List<StronnikSym>();
        public List<StronnikSym> Ich = new List<StronnikSym>();

        public int Agonie
        {
            get { return Nasi.Count(m => m.Agonia) + Ich.Count(m => m.Agonia); }
        }
    }

    public static class Symulator
    {
        // Zwraca [wygrana, remis, porazka] jako ulamki
        public static double[] Licz(MigawkaWalki m, int ile)
        {
            var wynik = new int[3];
            var los = new Random(m.Walka * 7919 + m.Nasi.Count * 31 + m.Ich.Count);
            for (int i = 0; i < ile; i++)
                wynik[Bitwa(m.Nasi, m.Ich, los)]++;
            return new[] { (double)wynik[0] / ile, (double)wynik[1] / ile, (double)wynik[2] / ile };
        }

        private static int Bitwa(List<StronnikSym> a, List<StronnikSym> b, Random los)
        {
            var strony = new[]
            {
                a.OrderBy(x => x.Pozycja).Select(x => x.Kopia()).ToList(),
                b.OrderBy(x => x.Pozycja).Select(x => x.Kopia()).ToList()
            };
            var nastepny = new int[2];
            int tura;
            if (strony[0].Count > strony[1].Count) tura = 0;
            else if (strony[1].Count > strony[0].Count) tura = 1;
            else tura = los.Next(2);

            int kroki = 0;
            while (strony[0].Count > 0 && strony[1].Count > 0 && kroki++ < 400)
            {
                var atak = strony[tura];
                var obrona = strony[1 - tura];
                if (!atak.Any(x => x.Atak > 0))
                {
                    if (!obrona.Any(x => x.Atak > 0))
                        break;   // nikt nie moze atakowac - remis
                    tura = 1 - tura;
                    continue;
                }
                if (nastepny[tura] >= atak.Count)
                    nastepny[tura] = 0;
                int idx = nastepny[tura];
                int proby = 0;
                while (atak[idx].Atak <= 0 && proby++ < atak.Count)
                    idx = (idx + 1) % atak.Count;
                var napastnik = atak[idx];

                int ataki = napastnik.Szal ? 2 : 1;
                for (int k = 0; k < ataki; k++)
                {
                    if (obrona.Count == 0 || !atak.Contains(napastnik))
                        break;
                    var prowokacje = obrona.Where(x => x.Prowokacja).ToList();
                    var cele = prowokacje.Count > 0 ? prowokacje : obrona;
                    var cel = cele[los.Next(cele.Count)];
                    Uderz(napastnik, cel);
                    Uderz(cel, napastnik);
                    Sprzatnij(strony[0]);
                    Sprzatnij(strony[1]);
                }
                int poz = atak.IndexOf(napastnik);
                nastepny[tura] = poz >= 0 ? poz + 1 : idx;
                tura = 1 - tura;
            }
            bool mamy = strony[0].Count > 0, maja = strony[1].Count > 0;
            if (mamy && !maja) return 0;
            if (maja && !mamy) return 2;
            return 1;
        }

        private static void Uderz(StronnikSym z, StronnikSym w)
        {
            if (z.Atak <= 0) return;
            if (w.Tarcza)
            {
                w.Tarcza = false;
                return;
            }
            w.Zdrowie -= z.Atak;
            if (z.Jad)
                w.Zdrowie = Math.Min(w.Zdrowie, 0);
        }

        private static void Sprzatnij(List<StronnikSym> strona)
        {
            for (int i = 0; i < strona.Count; i++)
            {
                var m = strona[i];
                if (m.Zdrowie > 0) continue;
                if (m.Odrodzenie)
                {
                    var n = m.Kopia();
                    n.Zdrowie = 1;
                    n.Odrodzenie = false;
                    n.Tarcza = false;
                    strona[i] = n;
                }
                else
                {
                    strona.RemoveAt(i);
                    i--;
                }
            }
        }
    }
}
