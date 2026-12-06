// Trener Ustawki - parser logu Hearthstone (Power.log)
// Czyta tylko linie "GameState." i odtwarza stan gry w trybie Ustawka.
// C# 5 (kompilator wbudowany w Windows).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TrenerUstawki
{
    // Gracz na tablicy po lewej (miejsce w duo = miejsce druzyny 1-4)
    public class WpisTablicy
    {
        public int Miejsce;
        public string Karta;      // CardID bohatera
        public string Nazwa;
        public bool Ja;
    }

    public class Rywal
    {
        public string Nazwa;
        public string GlownePlemie;   // null = mieszana plansza
        public int Ile;
    }

    // Obraz stanu przekazywany do okna (nie zmienia sie po utworzeniu)
    public class StanGry
    {
        public bool WUstawce;
        public bool Duo;
        public int TurnLog;           // TURN gry z logu (log wyprzedza ekran)
        public int TurnNaEkranie;     // TURN, ktora Hearthstone faktycznie pokazuje (PowerTaskList); 0 = nie wiemy
        public bool KoniecNaEkranie;  // Hearthstone juz pokazal koniec gry (po animacji ostatniej walki)
        public List<KeyValuePair<string, string>> Wybor = new List<KeyValuePair<string, string>>();   // otwarty wybor w grze: nazwa, CardID
        public List<WpisTablicy> Tablica = new List<WpisTablicy>();
        public Dictionary<string, MigawkaWalki> PlanszeRywali = new Dictionary<string, MigawkaWalki>();   // CardID bohatera -> ostatnia walka
        public Dictionary<string, int[]> Wzmocnienia = new Dictionary<string, int[]>();   // plemie -> [+atak, +zdrowie] kart w karczmie
        public HashSet<string> CzaryKarczmy = new HashSet<string>();                     // CardID zaklec w ofercie karczmy
        public List<string> MojaReka = new List<string>();   // CardID kart w rece
        public SortedDictionary<int, int> WynikiRund = new SortedDictionary<int, int>();   // runda -> wygrana 1/0
        public List<int> NieuzytaMoc = new List<int>();
        public bool MocDoUzycia;     // w karczmie: aktywna moc bohatera czeka na uzycie
        public MigawkaWalki PrzedWalka;   // w karczmie: nasza plansza teraz vs ostatnia znana plansza nastepnego rywala
        public bool Zakonczona;
        public bool Walka;
        public int Tura;
        public int Poziom;
        public int Zycie;
        public bool ZnamZycie;
        public int Zloto = -1;
        public int KosztUlepszenia = -1;
        public int Miejsce;
        public string Bohater;
        public string StartGry;
        public List<KeyValuePair<string, int>> Plansza = new List<KeyValuePair<string, int>>();
        public List<string> PlemionaWGrze = new List<string>();
        public List<KeyValuePair<string, int>> Pary = new List<KeyValuePair<string, int>>();
        public List<Rywal> Rywale = new List<Rywal>();
        // Karty widziane w tej grze: CardID -> (nazwa z logu lub null, plemiona po przecinku)
        public Dictionary<string, KeyValuePair<string, string>> WidzianeKarty = new Dictionary<string, KeyValuePair<string, string>>();
        public Dictionary<string, int> PoziomyKart = new Dictionary<string, int>();   // CardID -> poziom karczmy karty
        public List<MigawkaWalki> Bitwy = new List<MigawkaWalki>();   // walki z ostatniej rundy (w duo kilka)
        public HashSet<string> KartyWPuli = new HashSet<string>();     // CardID stronnikow z puli tej gry
        public HashSet<string> MojeKarty = new HashSet<string>();      // CardID (bez _G) na planszy i w rece
        public List<KeyValuePair<int, string>> Karczma = new List<KeyValuePair<int, string>>(); // pozycja, CardID (bez _G) - oferta karczmy
        public MigawkaWalki Bitwa;     // plansze na poczatku trwajacej walki (null = brak)
        public Dictionary<int, int> TuraPoziomu = new Dictionary<int, int>();
        public List<KeyValuePair<string, string>> OpcjeBohatera = new List<KeyValuePair<string, string>>(); // nazwa, CardID
        public bool OpcjeWKolejnosci;   // true = od lewej do prawej, jak na ekranie

        public string GlownePlemie
        {
            get { return Plansza.Count > 0 && Plansza[0].Value >= 2 ? Plansza[0].Key : null; }
        }
    }

    public class LogParser
    {
        private static readonly Regex ReIdWNawiasie = new Regex(@"\bid=(\d+)\b", RegexOptions.Compiled);
        private static readonly Regex ReNazwaWNawiasie = new Regex(@"entityName=(.*?) id=\d+", RegexOptions.Compiled);
        private static readonly Regex ReTag = new Regex(@"^tag=(\S+) value=(\S*)", RegexOptions.Compiled);
        private static readonly Regex ReGameEntity = new Regex(@"^GameEntity EntityID=(\d+)", RegexOptions.Compiled);
        private static readonly Regex RePlayer = new Regex(@"^Player EntityID=(\d+) PlayerID=(\d+)", RegexOptions.Compiled);
        private static readonly Regex ReFull = new Regex(@"^FULL_ENTITY - Creating ID=(\d+) CardID=(\S*)", RegexOptions.Compiled);
        private static readonly Regex ReUpdate = new Regex(@"^(?:FULL_ENTITY|SHOW_ENTITY|CHANGE_ENTITY) - Updating (?:Entity=)?(.*?) CardID=(\S*)", RegexOptions.Compiled);
        private static readonly Regex ReTagChange = new Regex(@"^TAG_CHANGE Entity=(.*) tag=(\S+) value=(\S*)", RegexOptions.Compiled);
        private static readonly Regex RePlayerName = new Regex(@"^PlayerID=(\d+), PlayerName=(.*)$", RegexOptions.Compiled);
        private static readonly Regex ReKartaWNawiasie = new Regex(@"\bcardId=(\S+)", RegexOptions.Compiled);
        private static readonly Regex ReChoice = new Regex(@"Player=(.*?) TaskList=.*ChoiceType=MULLIGAN", RegexOptions.Compiled);
        private static readonly Regex ReWybor = new Regex(@"^id=\d+ Player=(.*?) TaskList=\S* ChoiceType=GENERAL", RegexOptions.Compiled);
        private readonly List<int> _wyborOpcje = new List<int>();
        private bool _zbieramWybor;

        public const string ZnacznikNowejGry = "GameState.DebugPrintPower() - CREATE_GAME";

        private Dictionary<int, Dictionary<string, string>> _encje;
        private Dictionary<int, string> _karty;              // id encji -> CardID
        private Dictionary<int, string> _nazwy;              // id encji -> nazwa z logu
        private Dictionary<int, string> _nazwyGraczy;        // PlayerID -> nazwa
        private Dictionary<int, int> _encjeGraczy;           // PlayerID -> EntityID
        private Dictionary<int, int> _pierwszyBohater;       // EntityID gracza -> pierwszy HERO_ENTITY
        private Dictionary<int, int> _encjaWalka;            // id encji -> numer walki
        private Dictionary<string, int> _ostatniaWalka;      // rywal -> numer ostatniej walki
        private Dictionary<int, int> _turaPoziomu;           // poziom -> tura, w ktorej go osiagnieto
        private int _gameEntityId;
        private string _lokalny;
        private bool _ustawka;
        private bool _duo;
        private int _turnNaEkranie;
        private bool _koniecNaEkranie;
        private Dictionary<string, MigawkaWalki> _planszaRywala = new Dictionary<string, MigawkaWalki>();   // rywal (CardID bohatera) -> ostatnia walka z nim
        private bool _jestGra;
        private int _biezaca;
        private int _walka;
        private string _rywal;                               // rywal w trwajacej walce
        private string _startGry;
        private List<int> _opcjeBohatera;
        private MigawkaWalki _migawka;
        private bool _zbieramOpcje;

        // Wywolywane z obrazem poprzedniej gry, zanim zacznie sie nastepna (uzywane przy imporcie historii)
        public Action<StanGry> PrzedNowaGra;

        public LogParser()
        {
            Reset();
        }

        public void Reset()
        {
            _encje = new Dictionary<int, Dictionary<string, string>>();
            _karty = new Dictionary<int, string>();
            _nazwy = new Dictionary<int, string>();
            _nazwyGraczy = new Dictionary<int, string>();
            _encjeGraczy = new Dictionary<int, int>();
            _pierwszyBohater = new Dictionary<int, int>();
            _encjaWalka = new Dictionary<int, int>();
            _ostatniaWalka = new Dictionary<string, int>();
            _turaPoziomu = new Dictionary<int, int>();
            _nazwyRywali = new Dictionary<string, string>();
            _bohaterRywala = new Dictionary<string, int>();
            _gameEntityId = 1;
            _lokalny = null;
            _ustawka = false;
            _jestGra = false;
            _biezaca = -1;
            _walka = 0;
            _rywal = null;
            _startGry = null;
            _opcjeBohatera = new List<int>();
            _migawka = null;
            _migawkiRundy = new List<MigawkaWalki>();
            _plemionaKarczmy = new Dictionary<string, int>();
            _martwe = new HashSet<int>();
            _bloki = new List<KeyValuePair<int, List<int>>>();
            _wynikiRund = new SortedDictionary<int, int>();
            _nieuzytaMoc = new List<int>();
            _wygranaOstatnia = -1;
            _planszaRywala = new Dictionary<string, MigawkaWalki>();
            _duo = false;
            _turnNaEkranie = 0;
            _koniecNaEkranie = false;
            _wyborOpcje.Clear();
            _zbieramWybor = false;
            _blokiEfektow.Clear();
            _bazowe.Clear();
            _wzmocnienia.Clear();
            _walkaSmierci = -1;
            _zgloszonaRunda = -1;
            _kartyKarczmy = new HashSet<string>();
            _zbieramOpcje = false;
        }

        public void Linia(string linia)
        {
            // PowerTaskList = to, co Hearthstone wlasnie pokazuje na ekranie (po animacjach)
            if (linia.IndexOf("PowerTaskList.DebugPrintPower()", StringComparison.Ordinal) >= 0)
            {
                if (linia.IndexOf("Entity=GameEntity tag=STATE value=COMPLETE", StringComparison.Ordinal) >= 0)
                {
                    _koniecNaEkranie = true;
                    return;
                }
                const string znak = "Entity=GameEntity tag=TURN value=";
                int k = linia.IndexOf(znak, StringComparison.Ordinal);
                if (k >= 0)
                {
                    int v;
                    var reszta = linia.Substring(k + znak.Length).Trim();
                    if (int.TryParse(reszta, out v))
                        _turnNaEkranie = v;
                }
                return;
            }
            int g = linia.IndexOf("GameState.", StringComparison.Ordinal);
            if (g < 0)
                return;
            int sep = linia.IndexOf(" - ", g, StringComparison.Ordinal);
            if (sep < 0)
                return;
            string funkcja = linia.Substring(g, sep - g);
            string tresc = linia.Substring(sep + 3).Trim();

            if (funkcja == "GameState.DebugPrintPower()")
            {
                if (tresc == "CREATE_GAME")
                {
                    if (_jestGra && PrzedNowaGra != null)
                        PrzedNowaGra(Stan());
                    Reset();
                    _jestGra = true;
                    // Znacznik czasu z poczatku linii, np. "D 16:22:19.6816890"
                    _startGry = linia.Length > 2 ? linia.Substring(0, g).Trim() : "";
                    return;
                }
                Power(tresc);
            }
            else if (!_jestGra)
                return;
            else if (funkcja == "GameState.DebugPrintGame()")
                Gra(tresc);
            else if (funkcja == "GameState.DebugPrintEntityChoices()")
                Wybor(tresc);
            else if (funkcja == "GameState.SendChoices()" || funkcja == "GameState.DebugPrintEntitiesChosen()")
                _wyborOpcje.Clear();     // wybor zamkniety
            if (funkcja != "GameState.DebugPrintEntityChoices()")
            {
                _zbieramOpcje = false;
                _zbieramWybor = false;
            }
        }

        // Wybor bohatera: naglowek z ChoiceType=MULLIGAN, potem linie "Entities[i]=[... id=N ...]"
        private void Wybor(string tresc)
        {
            var m = ReChoice.Match(tresc);
            if (m.Success)
            {
                if (_lokalny == null)
                    _lokalny = m.Groups[1].Value;
                _zbieramOpcje = m.Groups[1].Value == _lokalny;
                if (_zbieramOpcje)
                    _opcjeBohatera.Clear();
                return;
            }
            if (tresc.StartsWith("id=", StringComparison.Ordinal))
            {
                _zbieramOpcje = false;   // inny wybor (np. odkrycie, czasoskoczna karczma, przedmiot)
                var mw = ReWybor.Match(tresc);
                _zbieramWybor = mw.Success && _lokalny != null && mw.Groups[1].Value == _lokalny;
                _wyborOpcje.Clear();
                return;
            }
            if (_zbieramWybor && tresc.StartsWith("Entities[", StringComparison.Ordinal))
            {
                int i = tresc.IndexOf("=[", StringComparison.Ordinal);
                if (i > 0)
                {
                    string odw = tresc.Substring(i + 1);
                    int id = Rozwiaz(odw);
                    var mk = ReKartaWNawiasie.Match(odw);
                    if (id >= 0 && mk.Success && !_karty.ContainsKey(id))
                        _karty[id] = mk.Groups[1].Value;
                    if (id >= 0 && !_wyborOpcje.Contains(id))
                        _wyborOpcje.Add(id);
                }
                return;
            }
            if (_zbieramOpcje && tresc.StartsWith("Entities[", StringComparison.Ordinal))
            {
                int i = tresc.IndexOf("=[", StringComparison.Ordinal);
                if (i > 0)
                {
                    string odw = tresc.Substring(i + 1);
                    int id = Rozwiaz(odw);
                    var mk = ReKartaWNawiasie.Match(odw);
                    if (id >= 0 && mk.Success && !_karty.ContainsKey(id))
                        _karty[id] = mk.Groups[1].Value;
                    if (id >= 0 && !_opcjeBohatera.Contains(id))
                        _opcjeBohatera.Add(id);
                }
            }
        }

        private void Gra(string tresc)
        {
            if (tresc.StartsWith("GameType=", StringComparison.Ordinal))
            {
                _ustawka = tresc.Contains("GT_BATTLEGROUNDS");
                _duo = tresc.Contains("DUO");
                return;
            }
            var m = RePlayerName.Match(tresc);
            if (m.Success)
                _nazwyGraczy[int.Parse(m.Groups[1].Value)] = m.Groups[2].Value.Trim();
        }

        private void Power(string tresc)
        {
            if (!_jestGra)
                return;

            if (tresc.StartsWith("tag=", StringComparison.Ordinal))
            {
                if (_biezaca < 0)
                    return;
                var mt = ReTag.Match(tresc);
                if (mt.Success)
                {
                    string tg = mt.Groups[1].Value;
                    int wb;
                    // Statystyki z chwili utworzenia karty = bazowe (do wzmocnien plemion w karczmie)
                    if (_tworzenie && (tg == "ATK" || tg == "HEALTH") && int.TryParse(mt.Groups[2].Value, out wb))
                    {
                        int[] b;
                        if (!_bazowe.TryGetValue(_biezaca, out b))
                            _bazowe[_biezaca] = b = new[] { -1, -1 };
                        b[tg == "ATK" ? 0 : 1] = wb;
                    }
                    UstawTag(_biezaca, tg, mt.Groups[2].Value);
                }
                return;
            }

            _biezaca = -1;
            Match m;

            // Bloki: zapamietujemy wyzwolenia od martwych stronnikow, zeby nauczyc sie ich agonii
            if (tresc.StartsWith("BLOCK_START", StringComparison.Ordinal))
            {
                int zrodlo = -1;
                if (tresc.StartsWith("BLOCK_START BlockType=TRIGGER Entity=", StringComparison.Ordinal))
                {
                    var mz = ReBlokZrodlo.Match(tresc);
                    int idZ;
                    if (mz.Success && int.TryParse(mz.Groups[1].Value, out idZ) && _martwe.Contains(idZ))
                        zrodlo = idZ;
                }
                _bloki.Add(new KeyValuePair<int, List<int>>(zrodlo, zrodlo >= 0 ? new List<int>() : null));
                _blokiEfektow.Add(NowyBlokEfektu(tresc));
            }
            else if (tresc.StartsWith("BLOCK_END", StringComparison.Ordinal))
            {
                if (_bloki.Count > 0)
                {
                    var b = _bloki[_bloki.Count - 1];
                    _bloki.RemoveAt(_bloki.Count - 1);
                    if (b.Key >= 0 && b.Value.Count > 0)
                        ZapiszAgonie(b.Key, b.Value);
                }
                if (_blokiEfektow.Count > 0)
                {
                    var be = _blokiEfektow[_blokiEfektow.Count - 1];
                    _blokiEfektow.RemoveAt(_blokiEfektow.Count - 1);
                    if (be != null)
                        ZapiszEfekt(be);
                }
            }

            // Pierwszy atak w walce: zapamietaj plansze obu stron (po efektach z poczatku walki)
            if (_rywal != null && tresc.StartsWith("BLOCK_START BlockType=ATTACK", StringComparison.Ordinal))
            {
                if (_migawka == null || _migawka.Walka != _walka)
                    ZrobMigawke();
                if (_migawka != null && _migawka.Walka == _walka)
                    _migawka.Ataki++;
            }

            m = ReTagChange.Match(tresc);
            if (m.Success)
            {
                string odw = m.Groups[1].Value;
                int id = Rozwiaz(odw);
                if (id < 0)
                    return;
                string tag = m.Groups[2].Value;
                if ((tag == "ATK" || tag == "HEALTH") && _blokiEfektow.Count > 0)
                    NotujWzmocnienie(id, tag, m.Groups[3].Value);
                if (tag == "ZONE" && m.Groups[3].Value == "GRAVEYARD" && _rywal != null)
                    NotujSmierc(id);
                UstawTag(id, tag, m.Groups[3].Value);
                // Obrazenia bohatera w trakcie walki = przegrana tej strony
                if (_rywal != null && (tag == "DAMAGE" || tag == "ARMOR"))
                {
                    if (id == LokalnyBohater()) _obrazeniaNasze = true;
                    else if (id == _bohaterWalki) _obrazeniaIch = true;
                }
                if (tag == "HERO_ENTITY")
                    ZmianaBohatera(id, m.Groups[3].Value, odw.Trim());
                // Wynik walki z gry: znacznik "wygrales ostatnia walke" na encji gracza (w duo: wynik druzyny)
                if (tag == "BACON_WON_LAST_COMBAT")
                {
                    int pidW = LokalnyPlayerId();
                    int encW;
                    if (pidW >= 0 && _encjeGraczy.TryGetValue(pidW, out encW) && id == encW)
                        _wygranaOstatnia = m.Groups[3].Value == "1" ? 1 : 0;
                }
                if (tag == "ZONE" && m.Groups[3].Value == "GRAVEYARD")
                    _martwe.Add(id);
                // Nowa tura zakupow = runda walk zakonczona
                if (tag == "TURN" && id == _gameEntityId)
                {
                    int nowaTura;
                    if (int.TryParse(m.Groups[3].Value, out nowaTura))
                    {
                        if (nowaTura % 2 == 0 && nowaTura > 0)
                        {
                            // Koniec zakupow: czy aktywna moc bohatera zostala nieuzyta
                            var moc = MocBohatera();
                            if (moc != null && Tekst(moc, "EXHAUSTED") != "1")
                                _nieuzytaMoc.Add(nowaTura / 2);
                        }
                        else if (nowaTura % 2 == 1 && nowaTura >= 3 && _wygranaOstatnia >= 0)
                            _wynikiRund[(nowaTura - 1) / 2] = _wygranaOstatnia;
                    }
                    if (int.TryParse(m.Groups[3].Value, out nowaTura) && nowaTura % 2 == 1 && _migawkiRundy.Count > 0
                        && _migawkiRundy[0].Tura == (nowaTura - 1) / 2 && _zgloszonaRunda != _migawkiRundy[0].Tura)
                    {
                        _zgloszonaRunda = _migawkiRundy[0].Tura;
                        if (PoRundzie != null && _wygranaOstatnia >= 0)
                            PoRundzie(new List<MigawkaWalki>(_migawkiRundy), _wygranaOstatnia);
                    }
                }
                return;
            }

            m = ReFull.Match(tresc);
            if (m.Success)
            {
                _biezaca = int.Parse(m.Groups[1].Value);
                _karty[_biezaca] = m.Groups[2].Value;
                if (_rywal != null)
                    _encjaWalka[_biezaca] = _walka;
                if (_bloki.Count > 0 && _bloki[_bloki.Count - 1].Key >= 0)
                    _bloki[_bloki.Count - 1].Value.Add(_biezaca);
                var bef = AktywnyBlokEfektu();
                if (bef != null)
                    bef.Utworzone.Add(_biezaca);
                _tworzenie = true;
                return;
            }

            m = ReUpdate.Match(tresc);
            if (m.Success)
            {
                _tworzenie = false;
                _biezaca = Rozwiaz(m.Groups[1].Value);
                if (_biezaca >= 0 && m.Groups[2].Value.Length > 0)
                    _karty[_biezaca] = m.Groups[2].Value;
                return;
            }

            m = RePlayer.Match(tresc);
            if (m.Success)
            {
                _biezaca = int.Parse(m.Groups[1].Value);
                _encjeGraczy[int.Parse(m.Groups[2].Value)] = _biezaca;
                return;
            }

            m = ReGameEntity.Match(tresc);
            if (m.Success)
            {
                _gameEntityId = int.Parse(m.Groups[1].Value);
                _biezaca = _gameEntityId;
            }
        }

        // Druga encja gracza (karczmarz) dostaje na czas walki bohatera rywala.
        // Gdy wraca do pierwszego bohatera, walka sie skonczyla.
        private void ZmianaBohatera(int encjaGracza, string wartosc, string odwolanie)
        {
            int pid = LokalnyPlayerId();
            int lokalnaEncja;
            if (pid < 0 || !_encjeGraczy.TryGetValue(pid, out lokalnaEncja) || encjaGracza == lokalnaEncja)
                return;
            if (!_encjeGraczy.ContainsValue(encjaGracza))
                return;
            int bohater;
            if (!int.TryParse(wartosc, out bohater))
                return;
            int pierwszy;
            if (_pierwszyBohater.TryGetValue(encjaGracza, out pierwszy) && bohater == pierwszy)
            {
                // Koniec walki: zapisz wynik
                if (_rywal != null && _migawka != null && _migawka.Walka == _walka && _migawka.Wynik < 0)
                {
                    _migawka.Wynik = _obrazeniaNasze ? 2 : _obrazeniaIch ? 0 : 1;
                    if (PoWalce != null)
                        PoWalce(_migawka);
                }
                _rywal = null;
                _bohaterWalki = -1;
                return;
            }
            _walka++;
            _bohaterWalki = bohater;
            _obrazeniaNasze = false;
            _obrazeniaIch = false;
            string karta;
            _rywal = _karty.TryGetValue(bohater, out karta) && !string.IsNullOrEmpty(karta) ? karta : odwolanie;
            _ostatniaWalka[_rywal] = _walka;
            if (!_nazwyRywali.ContainsKey(_rywal))
                _nazwyRywali[_rywal] = odwolanie;
            _bohaterRywala[_rywal] = bohater;
        }

        // Wywolywane po kazdej walce z jej migawka i wynikiem (do nauki symulatora)
        public Action<MigawkaWalki> PoWalce;
        // Po kazdej rundzie walk: migawki walk i czy wygralismy (1) czy nie (0) - do nauki symulatora
        public Action<List<MigawkaWalki>, int> PoRundzie;
        private int _wygranaOstatnia = -1;
        private int _zgloszonaRunda = -1;
        private int _bohaterWalki = -1;
        private bool _obrazeniaNasze, _obrazeniaIch;

        private void ZrobMigawke()
        {
            int pid = LokalnyPlayerId();
            if (pid < 0)
                return;
            var mig = new MigawkaWalki
            {
                Walka = _walka,
                Rywal = _rywal,
                StartGry = _startGry,
                Tura = (Liczba(Encja(_gameEntityId), "TURN") + 1) / 2
            };
            int nasz = LokalnyBohater();
            var bn = Encja(nasz);
            var bi = Encja(_bohaterWalki);
            mig.NaszBohater = NazwaKarty(nasz);
            mig.NaszPoziom = Liczba(bn, "PLAYER_TECH_LEVEL");
            mig.NaszeZycie = Liczba(bn, "HEALTH") - Liczba(bn, "DAMAGE") + Liczba(bn, "ARMOR");
            mig.IchPoziom = Liczba(bi, "PLAYER_TECH_LEVEL");
            mig.IchZycie = Liczba(bi, "HEALTH") - Liczba(bi, "DAMAGE") + Liczba(bi, "ARMOR");
            var ge = Encja(_gameEntityId);
            if (Liczba(ge, "BACON_COMBAT_DAMAGE_CAP_ENABLED") == 1)
                mig.LimitObrazen = Liczba(ge, "BACON_COMBAT_DAMAGE_CAP");
            int idB;
            string nazwa;
            if (_bohaterRywala.TryGetValue(_rywal, out idB) && _nazwy.TryGetValue(idB, out nazwa))
                mig.Rywal = nazwa;
            else if (_nazwyRywali.TryGetValue(_rywal, out nazwa))
                mig.Rywal = nazwa;
            foreach (var kv in _encje)
            {
                var t = kv.Value;
                if (Tekst(t, "CARDTYPE") != "MINION" || Tekst(t, "ZONE") != "PLAY")
                    continue;
                var st = new StronnikSym
                {
                    Atak = Liczba(t, "ATK"),
                    Zdrowie = Liczba(t, "HEALTH") - Liczba(t, "DAMAGE"),
                    Pozycja = Liczba(t, "ZONE_POSITION"),
                    Tarcza = Tekst(t, "DIVINE_SHIELD") == "1",
                    Prowokacja = Tekst(t, "TAUNT") == "1",
                    Odrodzenie = Tekst(t, "REBORN") == "1",
                    Jad = Tekst(t, "POISONOUS") == "1" || Tekst(t, "VENOMOUS") == "1",
                    Szal = Tekst(t, "WINDFURY") == "1" || Tekst(t, "MEGA_WINDFURY") == "1",
                    Agonia = Tekst(t, "DEATHRATTLE") == "1",
                    Poziom = Math.Max(1, Liczba(t, "TECH_LEVEL")),
                    Karta = KartaEncji(kv.Key)
                };
                if (st.Zdrowie <= 0)
                    continue;
                if (Liczba(t, "CONTROLLER") == pid)
                    mig.Nasi.Add(st);
                else
                    mig.Ich.Add(st);
            }
            _migawka = mig;
            if (_rywal != null)
                _planszaRywala[_rywal] = mig;
            if (_migawkiRundy.Count > 0 && _migawkiRundy[0].Tura != mig.Tura)
                _migawkiRundy.Clear();
            _migawkiRundy.Add(mig);
        }

        private List<MigawkaWalki> _migawkiRundy = new List<MigawkaWalki>();
        private static readonly Regex ReBlokZrodlo = new Regex(@"^BLOCK_START BlockType=TRIGGER Entity=\[.*?\bid=(\d+)\b", RegexOptions.Compiled);
        private HashSet<int> _martwe = new HashSet<int>();

        // --- Nauka efektow w trakcie walki ("Pomscij", "gdy atakuje" itp.) ---
        private class BlokEfektu
        {
            public int Zrodlo, Kontroler, Smierci, A, H;
            public bool Siebie;
            public List<int> Utworzone = new List<int>();
        }
        private readonly List<BlokEfektu> _blokiEfektow = new List<BlokEfektu>();
        private readonly Dictionary<int, int> _smierci = new Dictionary<int, int>();       // kontroler -> smierci w tej walce
        private readonly Dictionary<int, int> _ostatnieWyzw = new Dictionary<int, int>();  // zrodlo -> smierci przy ostatnim wyzwoleniu
        private int _walkaSmierci = -1;
        private bool _tworzenie;
        private readonly Dictionary<int, int[]> _bazowe = new Dictionary<int, int[]>();       // encja -> [atak, zdrowie] przy utworzeniu
        private readonly Dictionary<string, int[]> _wzmocnienia = new Dictionary<string, int[]>(StringComparer.Ordinal);

        private void NowaWalkaSmierci()
        {
            if (_walkaSmierci == _walka) return;
            _walkaSmierci = _walka;
            _smierci.Clear();
            _ostatnieWyzw.Clear();
        }

        // Blok wyzwolenia od zywego stronnika w trakcie walki (po pierwszym ataku - efekty startu walki sa juz w migawce)
        private BlokEfektu NowyBlokEfektu(string tresc)
        {
            if (_rywal == null || _migawka == null || _migawka.Walka != _walka
                || !tresc.StartsWith("BLOCK_START BlockType=TRIGGER Entity=", StringComparison.Ordinal))
                return null;
            var mz = ReBlokZrodlo.Match(tresc);
            int id;
            if (!mz.Success || !int.TryParse(mz.Groups[1].Value, out id) || _martwe.Contains(id))
                return null;
            var t = Encja(id);
            if (t == null || Tekst(t, "CARDTYPE") != "MINION" || Tekst(t, "ZONE") != "PLAY")
                return null;
            NowaWalkaSmierci();
            int k = Liczba(t, "CONTROLLER");
            int sm;
            _smierci.TryGetValue(k, out sm);
            return new BlokEfektu { Zrodlo = id, Kontroler = k, Smierci = sm };
        }

        private BlokEfektu AktywnyBlokEfektu()
        {
            for (int i = _blokiEfektow.Count - 1; i >= 0; i--)
                if (_blokiEfektow[i] != null)
                    return _blokiEfektow[i];
            return null;
        }

        private void NotujWzmocnienie(int id, string tag, string wartosc)
        {
            var b = AktywnyBlokEfektu();
            if (b == null) return;
            // Statystyki ustawiane stronnikowi przywolanemu w tym samym bloku to nie wzmocnienie (to token)
            if (b.Utworzone.Contains(id))
                return;
            var t = Encja(id);
            int nowa;
            if (t == null || Tekst(t, "CARDTYPE") != "MINION" || Liczba(t, "CONTROLLER") != b.Kontroler || !int.TryParse(wartosc, out nowa))
                return;
            int d = nowa - Liczba(t, tag);
            if (d <= 0) return;
            if (tag == "ATK") b.A += d; else b.H += d;
            if (id == b.Zrodlo) b.Siebie = true;
        }

        private void NotujSmierc(int id)
        {
            var t = Encja(id);
            if (t == null || Tekst(t, "CARDTYPE") != "MINION" || Tekst(t, "ZONE") != "PLAY")
                return;
            NowaWalkaSmierci();
            int k = Liczba(t, "CONTROLLER");
            int sm;
            _smierci.TryGetValue(k, out sm);
            _smierci[k] = sm + 1;
        }

        private void ZapiszEfekt(BlokEfektu b)
        {
            string karta;
            if (!_karty.TryGetValue(b.Zrodlo, out karta) || string.IsNullOrEmpty(karta) || karta.Contains("HERO"))
                return;
            StronnikSym token = null;
            foreach (var id in b.Utworzone)
            {
                var t = Encja(id);
                if (t == null || Tekst(t, "CARDTYPE") != "MINION" || Liczba(t, "CREATOR") != b.Zrodlo)
                    continue;
                string kt;
                _karty.TryGetValue(id, out kt);
                token = new StronnikSym
                {
                    Karta = kt, Atak = Liczba(t, "ATK"), Zdrowie = Liczba(t, "HEALTH"),
                    Tarcza = Tekst(t, "DIVINE_SHIELD") == "1", Prowokacja = Tekst(t, "TAUNT") == "1", Odrodzenie = Tekst(t, "REBORN") == "1",
                    Jad = Tekst(t, "POISONOUS") == "1" || Tekst(t, "VENOMOUS") == "1",
                    Szal = Tekst(t, "WINDFURY") == "1" || Tekst(t, "MEGA_WINDFURY") == "1",
                    Poziom = Math.Max(1, Liczba(t, "TECH_LEVEL"))
                };
                break;
            }
            if (b.A + b.H <= 0 && token == null)
                return;
            int poprzednie;
            bool nowa = !_ostatnieWyzw.TryGetValue(b.Zrodlo, out poprzednie);
            int przerwa = nowa ? b.Smierci : b.Smierci - poprzednie;
            _ostatnieWyzw[b.Zrodlo] = b.Smierci;
            Efekty.Ucz(karta, przerwa, b.A, b.H, b.Siebie, token, nowa);
        }
        private List<KeyValuePair<int, List<int>>> _bloki = new List<KeyValuePair<int, List<int>>>();
        private SortedDictionary<int, int> _wynikiRund = new SortedDictionary<int, int>();   // runda -> wygrana 1/0
        private List<int> _nieuzytaMoc = new List<int>();   // rundy, w ktorych aktywna moc bohatera zostala nieuzyta

        // Aktywna (nie pasywna) moc bohatera gracza
        private Dictionary<string, string> MocBohatera()
        {
            int pid = LokalnyPlayerId();
            if (pid < 0) return null;
            foreach (var kv in _encje)
            {
                var t = kv.Value;
                if (Tekst(t, "CARDTYPE") == "HERO_POWER" && Tekst(t, "ZONE") == "PLAY" && Liczba(t, "CONTROLLER") == pid
                    && Tekst(t, "HIDE_COST") != "1")
                    return t;
            }
            return null;
        }

        // Stronnicy przywolani przez agonie martwego stronnika - uczymy sie ich do symulatora
        private void ZapiszAgonie(int zrodlo, List<int> utworzone)
        {
            string karta;
            if (!_karty.TryGetValue(zrodlo, out karta) || string.IsNullOrEmpty(karta) || karta.StartsWith("TB_", StringComparison.Ordinal) || karta.Contains("HERO"))
                return;
            var zrodloTagi = Encja(zrodlo);
            if (Tekst(zrodloTagi, "CARDTYPE") != "MINION")
                return;
            var tokeny = new List<StronnikSym>();
            foreach (var id in utworzone)
            {
                var t = Encja(id);
                if (t == null || Tekst(t, "CARDTYPE") != "MINION" || Liczba(t, "CREATOR") != zrodlo)
                    continue;
                string kt;
                _karty.TryGetValue(id, out kt);
                tokeny.Add(new StronnikSym
                {
                    Karta = kt,
                    Atak = Liczba(t, "ATK"),
                    Zdrowie = Liczba(t, "HEALTH"),
                    Tarcza = Tekst(t, "DIVINE_SHIELD") == "1",
                    Prowokacja = Tekst(t, "TAUNT") == "1",
                    Odrodzenie = Tekst(t, "REBORN") == "1",
                    Jad = Tekst(t, "POISONOUS") == "1" || Tekst(t, "VENOMOUS") == "1",
                    Szal = Tekst(t, "WINDFURY") == "1" || Tekst(t, "MEGA_WINDFURY") == "1",
                    Poziom = Math.Max(1, Liczba(t, "TECH_LEVEL"))
                });
            }
            if (tokeny.Count > 0)
                Agonie.Ucz(karta, tokeny);
        }

        // Szanse przed walka: nasza obecna plansza kontra plansza nastepnego rywala z ostatniej walki z nim
        private MigawkaWalki PrzygotujPrzedWalka(int pid, int tura)
        {
            int nasz = LokalnyBohater();
            var bn = Encja(nasz);
            int nastepny = Liczba(bn, "NEXT_OPPONENT_PLAYER_ID");
            int encjaGracza;
            if (nastepny <= 0 && _encjeGraczy.TryGetValue(pid, out encjaGracza))
                nastepny = Liczba(Encja(encjaGracza), "NEXT_OPPONENT_PLAYER_ID");
            if (nastepny <= 0)
                return null;
            // Bohater rywala z tablicy wynikow (ma tag PLAYER_ID)
            int idRywala = -1;
            foreach (var kv in _encje)
            {
                if (Tekst(kv.Value, "CARDTYPE") == "HERO" && Liczba(kv.Value, "PLAYER_ID") == nastepny && Liczba(kv.Value, "CONTROLLER") != pid
                    && Tekst(kv.Value, "ZONE") == "SETASIDE")
                {
                    idRywala = kv.Key;
                    break;
                }
            }
            string karta;
            if (idRywala < 0 || !_karty.TryGetValue(idRywala, out karta))
                return null;
            MigawkaWalki ostatnia;
            if (!_planszaRywala.TryGetValue(karta, out ostatnia) || ostatnia.Ich.Count == 0)
                return null;
            var br = Encja(idRywala);
            var m = new MigawkaWalki
            {
                Walka = -tura,
                Tura = tura,
                Rywal = NazwaKarty(idRywala),
                Ich = ostatnia.Ich,
                IchPoziom = Liczba(br, "PLAYER_TECH_LEVEL"),
                IchZycie = Liczba(br, "HEALTH") - Liczba(br, "DAMAGE") + Liczba(br, "ARMOR"),
                NaszPoziom = Liczba(bn, "PLAYER_TECH_LEVEL"),
                NaszeZycie = Liczba(bn, "HEALTH") - Liczba(bn, "DAMAGE") + Liczba(bn, "ARMOR"),
                StaraPlansza = tura - ostatnia.Tura
            };
            var ge = Encja(_gameEntityId);
            if (Liczba(ge, "BACON_COMBAT_DAMAGE_CAP_ENABLED") == 1)
                m.LimitObrazen = Liczba(ge, "BACON_COMBAT_DAMAGE_CAP");
            foreach (var kv in _encje)
            {
                var t = kv.Value;
                if (Tekst(t, "CARDTYPE") != "MINION" || Tekst(t, "ZONE") != "PLAY" || Liczba(t, "CONTROLLER") != pid)
                    continue;
                m.Nasi.Add(new StronnikSym
                {
                    Atak = Liczba(t, "ATK"),
                    Zdrowie = Liczba(t, "HEALTH") - Liczba(t, "DAMAGE"),
                    Pozycja = Liczba(t, "ZONE_POSITION"),
                    Tarcza = Tekst(t, "DIVINE_SHIELD") == "1",
                    Prowokacja = Tekst(t, "TAUNT") == "1",
                    Odrodzenie = Tekst(t, "REBORN") == "1",
                    Jad = Tekst(t, "POISONOUS") == "1" || Tekst(t, "VENOMOUS") == "1",
                    Szal = Tekst(t, "WINDFURY") == "1" || Tekst(t, "MEGA_WINDFURY") == "1",
                    Agonia = Tekst(t, "DEATHRATTLE") == "1",
                    Poziom = Math.Max(1, Liczba(t, "TECH_LEVEL")),
                    Karta = KartaEncji(kv.Key)
                });
            }
            return m.Nasi.Count > 0 ? m : null;
        }
        private Dictionary<string, int> _plemionaKarczmy = new Dictionary<string, int>();
        private HashSet<string> _kartyKarczmy = new HashSet<string>();

        private Dictionary<string, string> _nazwyRywali;     // rywal -> nazwa gracza z logu
        private Dictionary<string, int> _bohaterRywala;      // rywal -> id encji bohatera

        private void UstawTag(int id, string tag, string wartosc)
        {
            Dictionary<string, string> tagi;
            if (!_encje.TryGetValue(id, out tagi))
            {
                tagi = new Dictionary<string, string>();
                _encje[id] = tagi;
            }
            tagi[tag] = wartosc;

            if (tag == "HERO_ENTITY" && _encjeGraczy.ContainsValue(id) && !_pierwszyBohater.ContainsKey(id))
            {
                int h;
                if (int.TryParse(wartosc, out h))
                    _pierwszyBohater[id] = h;
            }
            else if (tag == "PLAYER_TECH_LEVEL" && id == LokalnyBohater())
            {
                int p;
                if (int.TryParse(wartosc, out p) && p > 0 && !_turaPoziomu.ContainsKey(p))
                    _turaPoziomu[p] = Math.Max(1, (Liczba(Encja(_gameEntityId), "TURN") + 1) / 2);
            }
        }

        private int Rozwiaz(string odw)
        {
            odw = odw.Trim();
            if (odw.StartsWith("[", StringComparison.Ordinal))
            {
                var m = ReIdWNawiasie.Match(odw);
                if (m.Success)
                {
                    int id = int.Parse(m.Groups[1].Value);
                    var mn = ReNazwaWNawiasie.Match(odw);
                    if (mn.Success && mn.Groups[1].Value.Length > 0)
                        _nazwy[id] = mn.Groups[1].Value;
                    return id;
                }
            }
            int n;
            if (int.TryParse(odw, out n))
                return n;
            if (odw == "GameEntity")
                return _gameEntityId;

            int lokalnyPid = LokalnyPlayerId();
            if (_lokalny != null && odw == _lokalny)
            {
                int e;
                if (lokalnyPid >= 0 && _encjeGraczy.TryGetValue(lokalnyPid, out e))
                    return e;
                return -1;
            }
            foreach (var kv in _encjeGraczy)
            {
                if (kv.Key != lokalnyPid)
                    return kv.Value;
            }
            return -1;
        }

        private int LokalnyPlayerId()
        {
            if (_lokalny == null)
                return -1;
            foreach (var kv in _nazwyGraczy)
            {
                if (kv.Value == _lokalny)
                    return kv.Key;
            }
            return -1;
        }

        private int LokalnyBohater()
        {
            int pid = LokalnyPlayerId();
            int e;
            if (pid < 0 || !_encjeGraczy.TryGetValue(pid, out e))
                return -1;
            return Liczba(Encja(e), "HERO_ENTITY");
        }

        private static int Liczba(Dictionary<string, string> tagi, string tag)
        {
            string s;
            int n;
            if (tagi != null && tagi.TryGetValue(tag, out s) && int.TryParse(s, out n))
                return n;
            return 0;
        }

        private static string Tekst(Dictionary<string, string> tagi, string tag)
        {
            string s;
            if (tagi != null && tagi.TryGetValue(tag, out s))
                return s;
            return null;
        }

        private Dictionary<string, string> Encja(int id)
        {
            Dictionary<string, string> t;
            if (_encje.TryGetValue(id, out t))
                return t;
            return null;
        }

        // Ujednolica nazwy plemion z logu (np. MECHANICAL/MECH, ELEMENTALS/ELEMENTAL)
        public static string Plemie(string surowe)
        {
            if (string.IsNullOrEmpty(surowe))
                return null;
            string s = surowe.ToUpperInvariant();
            if (s == "ALL" || s == "INVALID" || s == "BLANK" || s == "NONE")
                return null;
            if (s.StartsWith("MECH")) return "MECH";
            if (s.StartsWith("ELEMENTAL")) return "ELEMENTAL";
            if (s.StartsWith("BEAST")) return "BEAST";
            if (s.StartsWith("DEMON")) return "DEMON";
            if (s.StartsWith("DRAGON")) return "DRAGON";
            if (s.StartsWith("MURLOC")) return "MURLOC";
            if (s.StartsWith("NAGA")) return "NAGA";
            if (s.StartsWith("PIRATE")) return "PIRATE";
            if (s.StartsWith("QUIL")) return "QUILBOAR";   // w logu bywa tez QUILLBOAR
            if (s.StartsWith("UNDEAD")) return "UNDEAD";
            if (s.StartsWith("ABERRATION")) return "ABERRATION";
            return s;
        }

        private static HashSet<string> PlemionaEncji(Dictionary<string, string> tagi)
        {
            var wynik = new HashSet<string>();
            foreach (var kv in tagi)
            {
                if (kv.Key.StartsWith("BACON_SUBSET_", StringComparison.Ordinal) && kv.Value == "1")
                {
                    string p = Plemie(kv.Key.Substring(13));
                    if (p != null) wynik.Add(p);
                }
            }
            string rasa = Plemie(Tekst(tagi, "CARDRACE"));
            if (rasa != null)
                wynik.Add(rasa);
            return wynik;
        }

        private static void Dodaj(Dictionary<string, int> d, string k)
        {
            int n;
            d.TryGetValue(k, out n);
            d[k] = n + 1;
        }

        private string KartaEncji(int id)
        {
            string k;
            return _karty.TryGetValue(id, out k) ? k : null;
        }

        // Numer zwyklej wersji karty: "BG20_101_G" -> "BG20_101", "TB_BaconUps_093" -> zwykla karta o tej samej nazwie
        private string Bazowa(string karta, int id, StanGry s)
        {
            if (karta.EndsWith("_G", StringComparison.Ordinal))
                return karta.Substring(0, karta.Length - 2);
            if (!karta.StartsWith("TB_BaconUps", StringComparison.Ordinal))
                return karta;
            string nazwa;
            if (!_nazwy.TryGetValue(id, out nazwa) || string.IsNullOrEmpty(nazwa))
                return karta;
            foreach (var kv in s.WidzianeKarty)
                if (kv.Value.Key == nazwa && !kv.Key.StartsWith("TB_BaconUps", StringComparison.Ordinal))
                    return kv.Key;
            return Karty.ZwyklaPoNazwie(nazwa) ?? karta;
        }

        private string NazwaKarty(int id)
        {
            string n;
            if (_nazwy.TryGetValue(id, out n))
                return n;
            string k;
            return _karty.TryGetValue(id, out k) ? k : "?";
        }

        public StanGry Stan()
        {
            var s = new StanGry();
            if (!_jestGra || !_ustawka)
                return s;
            s.WUstawce = true;
            s.StartGry = _startGry;
            var gra = Encja(_gameEntityId);
            s.Zakonczona = Tekst(gra, "STATE") == "COMPLETE";
            int turn = Liczba(gra, "TURN");
            s.Tura = (turn + 1) / 2;
            s.Walka = turn > 0 && turn % 2 == 0;
            s.TurnLog = turn;
            s.TurnNaEkranie = _turnNaEkranie;
            s.KoniecNaEkranie = _koniecNaEkranie;

            int pid = LokalnyPlayerId();

            // Opcje bohatera: bohaterowie w rece gracza (dziala tez po "Zamien"),
            // a gdy ich nie widac - encje z wyboru MULLIGAN.
            var bohaterowieWRece = new List<KeyValuePair<int, int>>(); // id, pozycja
            if (s.Tura <= 0 && pid >= 0)
            {
                foreach (var kv in _encje)
                {
                    if (Tekst(kv.Value, "CARDTYPE") == "HERO" && Tekst(kv.Value, "ZONE") == "HAND"
                        && Liczba(kv.Value, "CONTROLLER") == pid)
                        bohaterowieWRece.Add(new KeyValuePair<int, int>(kv.Key, Liczba(kv.Value, "ZONE_POSITION")));
                }
            }
            var idOpcji = bohaterowieWRece.Count > 0
                ? bohaterowieWRece.OrderBy(x => x.Value).Select(x => x.Key).ToList()
                : _opcjeBohatera;
            s.OpcjeWKolejnosci = bohaterowieWRece.Count > 0;
            foreach (var id in idOpcji)
            {
                string k;
                if (_karty.TryGetValue(id, out k) && !string.IsNullOrEmpty(k))
                    s.OpcjeBohatera.Add(new KeyValuePair<string, string>(NazwaKarty(id), k));
            }

            // Otwarty wybor w trakcie gry (np. czasoskoczna karczma, przedmiot)
            foreach (var id in _wyborOpcje)
            {
                string k;
                if (_karty.TryGetValue(id, out k) && !string.IsNullOrEmpty(k))
                    s.Wybor.Add(new KeyValuePair<string, string>(NazwaKarty(id), k));
            }
            // Ostatnie znane plansze rywali (kopia slownika - parser dziala w innym watku)
            s.PlanszeRywali = new Dictionary<string, MigawkaWalki>(_planszaRywala);

            int encjaGracza;
            if (pid < 0 || !_encjeGraczy.TryGetValue(pid, out encjaGracza))
                return s;

            var gracz = Encja(encjaGracza);
            int idBohatera = Liczba(gracz, "HERO_ENTITY");
            // Tablica graczy po lewej: bohaterowie z miejscem na tablicy
            foreach (var kv in _encje)
            {
                if (Tekst(kv.Value, "CARDTYPE") != "HERO" || Liczba(kv.Value, "PLAYER_ID") <= 0)
                    continue;
                int miejsce = Liczba(kv.Value, "PLAYER_LEADERBOARD_PLACE");
                string kartaB;
                if (miejsce <= 0 || !_karty.TryGetValue(kv.Key, out kartaB) || string.IsNullOrEmpty(kartaB))
                    continue;
                s.Tablica.Add(new WpisTablicy { Miejsce = miejsce, Karta = kartaB, Nazwa = NazwaKarty(kv.Key), Ja = kv.Key == idBohatera });
            }
            var bohater = Encja(idBohatera);
            if (bohater != null)
            {
                s.Poziom = Liczba(bohater, "PLAYER_TECH_LEVEL");
                s.Zycie = Liczba(bohater, "HEALTH") - Liczba(bohater, "DAMAGE") + Liczba(bohater, "ARMOR");
                s.ZnamZycie = Liczba(bohater, "HEALTH") > 0;
                s.Miejsce = Liczba(bohater, "PLAYER_LEADERBOARD_PLACE");
                s.Bohater = NazwaKarty(idBohatera);
            }
            if (gracz != null)
                s.Zloto = Liczba(gracz, "RESOURCES") + Liczba(gracz, "TEMP_RESOURCES") - Liczba(gracz, "RESOURCES_USED");
            s.TuraPoziomu = new Dictionary<int, int>(_turaPoziomu);

            var plansza = new Dictionary<string, int>();
            var pula = new Dictionary<string, HashSet<string>>();
            var kopie = new Dictionary<string, int>();          // CardID -> ile (plansza + reka)
            var nazwaKopii = new Dictionary<string, string>();
            // rywal -> stronnicy z ostatniej walki (id encji, plemiona)
            var rywale = new Dictionary<string, List<KeyValuePair<int, HashSet<string>>>>();
            int najnowszyPrzycisk = -1;
            var wzmTeraz = new Dictionary<string, int[]>(StringComparer.Ordinal);   // plemie -> wzmocnienie w obecnej ofercie

            foreach (var kv in _encje)
            {
                var t = kv.Value;
                string karta;
                _karty.TryGetValue(kv.Key, out karta);
                string strefa = Tekst(t, "ZONE");
                int kontroler = Liczba(t, "CONTROLLER");

                // Przycisk ulepszenia karczmy: TB_BaconShopTechUpNN_Button w strefie PLAY
                if (karta != null && karta.StartsWith("TB_BaconShopTechUp", StringComparison.Ordinal)
                    && strefa == "PLAY" && kontroler == pid && kv.Key > najnowszyPrzycisk)
                {
                    najnowszyPrzycisk = kv.Key;
                    s.KosztUlepszenia = Liczba(t, "COST");
                }

                bool stronnik = Tekst(t, "CARDTYPE") == "MINION";
                bool zPuli = Tekst(t, "IS_BACON_POOL_MINION") == "1";
                bool moj = stronnik && kontroler == pid;
                bool naPlanszy = moj && strefa == "PLAY";
                bool wRece = moj && strefa == "HAND";

                int walka;
                string rywal = null;
                if (stronnik && zPuli && kontroler != pid && _encjaWalka.TryGetValue(kv.Key, out walka))
                {
                    foreach (var r in _ostatniaWalka)
                        if (r.Value == walka) { rywal = r.Key; break; }
                }

                // Oferta karczmy (karty karczmarza w strefie PLAY, tylko w fazie zakupow)
                if (!s.Walka && kontroler != pid && strefa == "PLAY" && !string.IsNullOrEmpty(karta)
                    && (stronnik || Tekst(t, "CARDTYPE") == "BATTLEGROUND_SPELL") && Liczba(t, "ZONE_POSITION") > 0)
                {
                    string kb = Bazowa(karta, kv.Key, s);
                    s.Karczma.Add(new KeyValuePair<int, string>(Liczba(t, "ZONE_POSITION"), kb));
                    if (!stronnik)
                        s.CzaryKarczmy.Add(kb);
                    // Wzmocnienie plemienia w karczmie: aktualne statystyki minus te z chwili pojawienia sie karty
                    int[] baza;
                    if (stronnik && Tekst(t, "PREMIUM") != "1" && _bazowe.TryGetValue(kv.Key, out baza) && baza[0] >= 0 && baza[1] >= 0)
                    {
                        int da = Liczba(t, "ATK") - baza[0], dh = Liczba(t, "HEALTH") - baza[1];
                        foreach (var pw in PlemionaEncji(t))
                        {
                            int[] st;
                            // najmniejsze wzmocnienie wsrod kart plemienia = to, co dostaje cale plemie
                            if (!wzmTeraz.TryGetValue(pw, out st)) wzmTeraz[pw] = new[] { da, dh };
                            else { st[0] = Math.Min(st[0], da); st[1] = Math.Min(st[1], dh); }
                        }
                    }
                    // Karczma oferuje tylko plemiona z lobby: stronnik jednego plemienia od razu je potwierdza
                    if (stronnik)
                    {
                        var pk = PlemionaEncji(t);
                        if (pk.Count == 1)
                            foreach (var p1 in pk)
                            {
                                int ile;
                                _plemionaKarczmy.TryGetValue(p1, out ile);
                                if (!_kartyKarczmy.Contains(kb))
                                    _plemionaKarczmy[p1] = ile + 1;
                            }
                        _kartyKarczmy.Add(kb);
                    }
                }

                if (!zPuli && !naPlanszy && rywal == null && !wRece)
                    continue;

                var plemiona = PlemionaEncji(t);
                foreach (var p in plemiona)
                {
                    if (naPlanszy)
                        Dodaj(plansza, p);
                    if (zPuli && !string.IsNullOrEmpty(karta))
                    {
                        HashSet<string> zb;
                        if (!pula.TryGetValue(p, out zb))
                        {
                            zb = new HashSet<string>();
                            pula[p] = zb;
                        }
                        zb.Add(karta);
                    }
                }
                if (rywal != null)
                {
                    List<KeyValuePair<int, HashSet<string>>> lista;
                    if (!rywale.TryGetValue(rywal, out lista))
                    {
                        lista = new List<KeyValuePair<int, HashSet<string>>>();
                        rywale[rywal] = lista;
                    }
                    lista.Add(new KeyValuePair<int, HashSet<string>>(kv.Key, plemiona));
                }

                // Baza kart (polskie nazwy i plemiona) oraz karty gracza do buildow
                if (stronnik && !string.IsNullOrEmpty(karta))
                {
                    string bazowa = Bazowa(karta, kv.Key, s);
                    if (zPuli)
                        s.KartyWPuli.Add(bazowa);
                    if (naPlanszy || wRece)
                        s.MojeKarty.Add(bazowa);
                    if (wRece)
                        s.MojaReka.Add(bazowa);
                    if (bazowa == karta && !karta.StartsWith("TB_BaconUps", StringComparison.Ordinal))
                    {
                        string nz;
                        _nazwy.TryGetValue(kv.Key, out nz);
                        KeyValuePair<string, string> stara;
                        int pk = Liczba(t, "TECH_LEVEL");
                        if (pk > 0)
                            s.PoziomyKart[karta] = pk;
                        if (!s.WidzianeKarty.TryGetValue(karta, out stara) || (stara.Key == null && nz != null))
                            s.WidzianeKarty[karta] = new KeyValuePair<string, string>(nz,
                                string.Join(",", PlemionaEncji(t).OrderBy(x => x, StringComparer.Ordinal).ToArray()));
                    }
                }

                // Kandydaci do potrojenia: zwykle (nie zlote) kopie tej samej karty
                if ((naPlanszy || wRece) && !string.IsNullOrEmpty(karta)
                    && !karta.EndsWith("_G", StringComparison.Ordinal) && !karta.StartsWith("TB_BaconUps", StringComparison.Ordinal) && Tekst(t, "PREMIUM") != "1")
                {
                    Dodaj(kopie, karta);
                    if (!nazwaKopii.ContainsKey(karta) || _nazwy.ContainsKey(kv.Key))
                        nazwaKopii[karta] = NazwaKarty(kv.Key);
                }
            }

            s.Karczma = s.Karczma.OrderBy(k => k.Key).ToList();
            // Wzmocnienia plemion: pamietamy ostatnie znane (plemienia moze teraz nie byc w ofercie)
            if (!s.Walka)
                foreach (var kw in wzmTeraz)
                    _wzmocnienia[kw.Key] = new[] { Math.Max(0, kw.Value[0]), Math.Max(0, kw.Value[1]) };
            foreach (var kw in _wzmocnienia)
                s.Wzmocnienia[kw.Key] = kw.Value;
            // Log zapisuje cala walke od razu, wiec gdy ja czytamy, walka w logu juz sie skonczyla,
            // a na ekranie dopiero trwa (tura parzysta). Pokazujemy migawke ostatniej walki.
            s.Bitwa = _migawka;
            s.Bitwy = new List<MigawkaWalki>(_migawkiRundy);
            s.Duo = _duo;
            s.WynikiRund = new SortedDictionary<int, int>(_wynikiRund);
            s.NieuzytaMoc = new List<int>(_nieuzytaMoc);
            if (!s.Walka && s.Tura > 0)
            {
                var moc = MocBohatera();
                if (moc != null && Tekst(moc, "EXHAUSTED") != "1" && s.Zloto >= Liczba(moc, "COST"))
                    s.MocDoUzycia = true;
            }
            if (!s.Walka && s.Tura > 0)
                s.PrzedWalka = PrzygotujPrzedWalka(pid, s.Tura);
            s.Plansza = plansza.OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.Ordinal).ToList();
            // Plemie uznajemy za obecne w grze, gdy widac co najmniej 3 rozne karty z puli.
            // Plemiona: najpierw te widziane w ofercie karczmy (pewne od pierwszej tury),
            // potem z puli (co najmniej 3 rozne karty) - razem najwyzej 5.
            var plemionaGry = _plemionaKarczmy.OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.Ordinal)
                                              .Select(k => k.Key).ToList();
            foreach (var p2 in pula.Where(k => k.Value.Count >= 3)
                                   .OrderByDescending(k => k.Value.Count)
                                   .ThenBy(k => k.Key, StringComparer.Ordinal)
                                   .Select(k => k.Key))
                if (!plemionaGry.Contains(p2))
                    plemionaGry.Add(p2);
            s.PlemionaWGrze = plemionaGry.Take(5).ToList();
            s.Pary = kopie.Where(k => k.Value == 2)
                          .Select(k => new KeyValuePair<string, int>(nazwaKopii[k.Key], k.Value))
                          .OrderBy(k => k.Key, StringComparer.Ordinal)
                          .ToList();

            foreach (var r in rywale)
            {
                // Plansza rywala to pierwsze 7 stronnikow utworzonych na poczatku walki;
                // pozniejsze to przywolania w trakcie walki.
                var licz = new Dictionary<string, int>();
                foreach (var st in r.Value.OrderBy(x => x.Key).Take(7))
                    foreach (var p in st.Value)
                        Dodaj(licz, p);
                if (licz.Count == 0)
                    continue;
                var glowne = licz.OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.Ordinal).First();
                string nazwa;
                int idB;
                if (_bohaterRywala.TryGetValue(r.Key, out idB) && _nazwy.ContainsKey(idB))
                    nazwa = _nazwy[idB];
                else if (!_nazwyRywali.TryGetValue(r.Key, out nazwa))
                    nazwa = r.Key;
                s.Rywale.Add(new Rywal
                {
                    Nazwa = nazwa,
                    GlownePlemie = glowne.Value >= 3 ? glowne.Key : null,
                    Ile = glowne.Value
                });
            }
            s.Rywale = s.Rywale.OrderBy(r => r.Nazwa, StringComparer.Ordinal).ToList();
            return s;
        }
    }
}
