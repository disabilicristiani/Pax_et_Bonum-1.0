// MIT License
//
// Copyright (c) 2026 DisabiliCristiani <disabilicristiani@gmail.com> - Fate del bene e pregate
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Speech.Synthesis;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace Input
{
    // =============================================================
    // GESTORE ESTRAZIONE
    // =============================================================
    //
    // Classe statica: tiene in memoria, per tutta la durata
    // dell'applicazione, l'elenco dei numeri (1-90) già estratti,
    // e li rende PERSISTENTI salvandoli in un piccolo database
    // SQLite dedicato (separato dal database "pazienti/pressione"
    // eventualmente già usato altrove nel progetto).
    //
    // Il database si trova nella stessa cartella dell'eseguibile:
    //   estrazione90.db
    //
    // È condivisa sia da FormESTRAI (che estrae) sia da
    // FormESTRATTI (che mostra la tabella e permette il reset).
    // =============================================================
    public static class GestoreEstrazione
    {
        public const int NumeroMinimo = 1;
        public const int NumeroMassimo = 90;

        private static readonly Random _random = new Random();

        // Numeri già estratti, in ordine di estrazione.
        public static readonly List<int> NumeriEstratti = new List<int>();

        // Mappa delle 90 intenzioni estratte dal documento, condivisa
        // fra FormESTRATTI (visualizzazione) ed EsportatorePdf (stampa).
        public static readonly Dictionary<int, string> Intenzioni = new Dictionary<int, string>
        {
            { 1, "Per le anime dei tuoi genitori e dei tuoi parenti." },
            { 2, "Per quelle che ti vollero bene, e tu le hai dimenticate." },
            { 3, "Per quelle che, abbandonate, aspettano soccorso dai parenti." },
            { 4, "Per quelle anime che in vita ti fecero del bene." },
            { 5, "Per quelle che attendono il tuo soccorso." },
            { 6, "Per le anime di questa casa, che penano in Purgatorio." },
            { 7, "Per quelle che sono più abbandonate." },
            { 8, "Per quelle che soffrono di più." },
            { 9, "Per l'anima di un tuo defunto più caro." },
            { 10, "Per quelle più lontane a finire il loro Purgatorio." },
            { 11, "Per quelle che furono più devote verso le anime del Purgatorio." },
            { 12, "Per quelle che fecero l'atto eroico di carità per i Defunti." },
            { 13, "Per quelle che nominarono il nome di Dio invano." },
            { 14, "Per quelle che profanarono il nome di Dio e dei Santi." },
            { 15, "Per quelle che giurarono senza necessità." },
            { 16, "Per quelle che ebbero poco zelo per l'onore di Dio." },
            { 17, "Per quelle che amarono poco Dio." },
            { 18, "Per quelle che peccarono con la speranza del perdono." },
            { 19, "Per quelle che disperarono della misericordia di Dio." },
            { 20, "Per quelle che ebbero poca fiducia nella Provvidenza." },
            { 21, "Per quelle che ebbero poca fede e vissero indifferenti." },
            { 22, "Per quelle che diedero ascolto alle superstizioni." },
            { 23, "Per quelle che non osservarono le promesse fatte a Dio." },
            { 24, "Per quelle che trascurarono il precetto della Messa festiva." },
            { 25, "Per quelle che ascoltarono la Santa Messa con poca devozione." },
            { 26, "Per quelle che lavorarono nei giorni festivi." },
            { 27, "Per quelle che pregarono poco." },
            { 28, "Per quelle che pregarono volontariamente distratte." },
            { 29, "Per quelle che trascurarono la pratica dei Sacramenti." },
            { 30, "Per quelle che si confessarono senza preparazione e senza dolore." },
            { 31, "Per quelle che si comunicarono senza devozione." },
            { 32, "Per quelle che derisero cose e persone sacre e devote." },
            { 33, "Per quelle che differirono la conversione delle loro vita." },
            { 34, "Per quelle che trascurarono le istruzioni e le funzioni religiose." },
            { 35, "Per quelle che si vergognarono di mostrarsi devote." },
            { 36, "Per quelle che ebbero poco rispetto per il Vicario di Cristo." },
            { 37, "Per quelle che disobbedirono alla parola dei Sacerdoti." },
            { 38, "Per quelle che non osservarono le vigilie ed i digiuni comandati dalla Chiesa." },
            { 39, "Per quelle che nell'operare non ebbero retta fine." },
            { 40, "Per i Religiosi o le Religiose che trascurarono i propri doveri." },
            { 41, "Per le anime che non portarono rispetto ai genitori." },
            { 42, "Per quelle che non educarono bene i loro figli." },
            { 43, "Per quelle che recarono scandalo." },
            { 44, "Per quelle che furono facili a giudicare male il prossimo." },
            { 45, "Per quelle che desiderarono il male agli altri." },
            { 46, "Per quelle che non compatirono gli altrui difetti." },
            { 47, "Per quelle che alimentarono avversioni o antipatie." },
            { 48, "Per quelle che alimentarono sentimenti di vendetta." },
            { 49, "Per quelle che ricordarono troppo il male ricevuto." },
            { 50, "Per quelle che mancarono di sincerità." },
            { 51, "Per quelle che recarono danno materiale al prossimo." },
            { 52, "Per quelle che rivelarono con leggerezza i difetti altrui." },
            { 53, "Per quelle che derisero gli altri per i loro difetti." },
            { 54, "Per quelle che disgustarono il prossimo con parole mordaci." },
            { 55, "Per quelle che portarono la discordia nelle famiglie." },
            { 56, "Per quelle che ti fecero del male." },
            { 57, "Per quelle che tardarono a perdonare gli offensori." },
            { 58, "Per quelle che ebbero poco rispetto e poca carità per i poveri." },
            { 59, "Per quelle che pregarono poco per i loro Defunti." },
            { 60, "Per quelle che trascurarono le opere di misericordia corporali." },
            { 61, "Per quelle che trascurarono le opere di misericordia spirituali." },
            { 62, "Per quelle che in qualche modo mancarono ai doveri di giustizia." },
            { 63, "Per quelle che furono vanitose e superbe." },
            { 64, "Per quelle che ambirono lodi, onori, ecc." },
            { 65, "Per quelle che furono avare." },
            { 66, "Per quelle che furono accidiose e pigre." },
            { 67, "Per quelle che invidiarono il bene altrui." },
            { 68, "Per quelle che furono impazienti." },
            { 69, "Per quelle che furono disobbedienti." },
            { 70, "Per quelle che furono intemperanti nel bere e nel mangiare." },
            { 71, "Per quelle che dissero parole oziose e vane." },
            { 72, "Per quelle che perdettero il tempo in cose inutili." },
            { 73, "Per quelle che andarono a divertimenti pericolosi e proibiti." },
            { 74, "Per quelle che furono poco mortificate nella vista." },
            { 75, "Per quelle che parteciparono a discorsi poco convenienti." },
            { 76, "Per quelle che alimentarono sentimenti di tristezza." },
            { 77, "Per quelle anime alle quali tu causasti dispiacere." },
            { 78, "Per quelle che offendesti con qualche scandalo." },
            { 79, "Per quelle che fecero poco conto della purezza spirituale." },
            { 80, "Per quelle che alimentarono pensieri ed affetti disordinati." },
            { 81, "Per quelle che dissero parole poco decenti." },
            { 82, "Per quelle che fecero discorsi disonesti." },
            { 83, "Per quelle che cantarono canzoni disoneste." },
            { 84, "Per quelle che fecero scherzi poco convenienti." },
            { 85, "Per quelle che lessero libri proibiti." },
            { 86, "Per coloro che muoiono in questo momento." },
            { 87, "Per quelle che furono più devote e più care a Maria Santissima." },
            { 88, "Per quelle che curarono, fecero stampare e tennero appeso in casa loro questo quadro in suffragio dei Defunti." },
            { 89, "Per quelle anime non comprese in questo elenco." },
            { 90, "Per tutte le anime Sante del Purgatorio." }
        };


        // =========================================================
        // SINTESI VOCALE (lettura dell'intenzione ad alta voce)
        // =========================================================
        //
        // Usa il motore SAPI di Windows (System.Speech). Alla prima
        // richiesta cerca, fra le voci installate sul PC, una voce
        // italiana maschile; se non la trova usa la prima voce
        // italiana disponibile, e in mancanza di voci italiane la
        // voce di default del sistema.
        // =========================================================

        private static SpeechSynthesizer? _sintetizzatore;
        private static bool _voceInizializzata;

        // Sollevato quando il sintetizzatore PRINCIPALE (quello usato da
        // LeggiIntenzione) termina di parlare: sia per completamento
        // naturale del vocale, sia per interruzione (SpeakAsyncCancelAll,
        // es. FermaVoce()). Il suffragio automatico di FormESTRATTI si
        // iscrive a questo evento per far decorrere i 12 secondi di pausa
        // fra un'estrazione e la successiva a partire dalla FINE del
        // vocale dell'intenzione, invece che dall'inizio dell'estrazione.
        //
        // NOTA: SpeechSynthesizer solleva questo evento su un thread in
        // background, non su quello dell'interfaccia grafica: chi si
        // iscrive deve marshalizzare sul thread UI prima di toccare
        // controlli/timer.
        public static event EventHandler? LetturaCompletata;

        private static void SintetizzatorePrincipale_SpeakCompleted(object? sender, SpeakCompletedEventArgs e)
        {
            LetturaCompletata?.Invoke(null, EventArgs.Empty);
        }

        // Nome (VoiceInfo.Name) della voce scelta dall'utente nella form
        // Impostazioni, oppure null se non è stata scelta esplicitamente
        // (in tal caso si applica il criterio automatico: maschile
        // italiana, poi prima italiana disponibile, poi voce di default).
        public static string? VoceSelezionata { get; private set; }

        // Se true, LeggiIntenzione() non emette alcun suono.
        public static bool Muto { get; private set; }

        // =========================================================
        // PREGHIERE DEL SUFFRAGIO (scelte nella form Impostazioni)
        // =========================================================
        //
        // Decidono quali preghiere vengono mostrate come promemoria in
        // FormESTRATTI e, nel suffragio automatico, quanto dura la
        // pausa dopo la fine della sintesi vocale:
        //   L'eterno riposo                      -> 12 secondi
        //   Offerta del Preziosissimo Sangue     -> 21 secondi
        //   Gesù, Maria vi amo, salvate anime     ->  7 secondi
        // (le pause delle preghiere selezionate si sommano).
        // L'eterno riposo resta sempre selezionato e non è disattivabile.
        public static bool PreghieraEternoRiposo => true;
        public static bool PreghieraSangue { get; private set; } = true;
        public static bool PreghieraGesuMaria { get; private set; } = true;

        // Imposta (e salva su database) le preghiere selezionate.
        // Il parametro eternoRiposo è ignorato: l'eterno riposo è sempre attivo.
        public static void ImpostaPreghiere(bool eternoRiposo, bool sangue, bool gesuMaria)
        {
            PreghieraSangue = sangue;
            PreghieraGesuMaria = gesuMaria;

            SalvaImpostazione("PreghieraSangue", sangue ? "1" : "0");
            SalvaImpostazione("PreghieraGesuMaria", gesuMaria ? "1" : "0");
        }

        // True se, dopo l'inizializzazione, esiste un sintetizzatore
        // vocale principale funzionante (indipendentemente da Muto).
        // Serve a chi gestisce il suffragio automatico per accorgersi
        // del caso limite "nessun motore vocale installato sul PC": in
        // quel caso LetturaCompletata non verrà mai sollevato, quindi
        // occorre far decorrere comunque la pausa senza attenderlo.
        public static bool VoceDisponibile => _sintetizzatore != null;

        // Restituisce le voci italiane installate sul PC, per popolare
        // la ComboBox della form Impostazioni.
        public static List<VoiceInfo> ElencoVociItaliane()
        {
            try
            {
                using var synth = new SpeechSynthesizer();

                return synth.GetInstalledVoices()
                    .Where(v => v.Enabled &&
                        v.VoiceInfo.Culture.TwoLetterISOLanguageName
                            .Equals("it", StringComparison.OrdinalIgnoreCase))
                    .Select(v => v.VoiceInfo)
                    .ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Errore lettura voci installate: " + ex.Message);
                return new List<VoiceInfo>();
            }
        }

        // Imposta (e salva su database) la voce da usare per le letture
        // successive. Passare null per tornare al criterio automatico.
        public static void ImpostaVoce(string? nomeVoce)
        {
            VoceSelezionata = string.IsNullOrWhiteSpace(nomeVoce) ? null : nomeVoce;
            SalvaImpostazione("VoceSelezionata", VoceSelezionata ?? "");

            // Forza la reinizializzazione del sintetizzatore principale
            // alla prossima lettura, così la nuova voce viene applicata.
            _voceInizializzata = false;
            _sintetizzatore?.Dispose();
            _sintetizzatore = null;
        }

        // Imposta (e salva su database) lo stato muto.
        public static void ImpostaMuto(bool muto)
        {
            Muto = muto;
            SalvaImpostazione("Muto", muto ? "1" : "0");

            if (muto)
            {
                FermaVoce();
            }
        }

        private static void InizializzaVoce()
        {
            if (_voceInizializzata)
            {
                return;
            }

            _voceInizializzata = true;

            try
            {
                _sintetizzatore = new SpeechSynthesizer();
                _sintetizzatore.SpeakCompleted += SintetizzatorePrincipale_SpeakCompleted;

                var voci = _sintetizzatore.GetInstalledVoices()
                    .Where(v => v.Enabled)
                    .ToList();

                InstalledVoice? voceScelta = null;

                // 1) Se l'utente ha scelto esplicitamente una voce
                //    nella form Impostazioni, ha sempre la priorità.
                if (!string.IsNullOrEmpty(VoceSelezionata))
                {
                    voceScelta = voci.FirstOrDefault(v =>
                        v.VoiceInfo.Name == VoceSelezionata);
                }

                // 2) Altrimenti criterio automatico: prima la voce
                //    italiana maschile, poi la prima voce italiana,
                //    poi resta la voce di default del sistema.
                if (voceScelta == null)
                {
                    var voceItalianaMaschile = voci.FirstOrDefault(v =>
                        v.VoiceInfo.Culture.TwoLetterISOLanguageName
                            .Equals("it", StringComparison.OrdinalIgnoreCase) &&
                        v.VoiceInfo.Gender == VoiceGender.Male);

                    voceScelta = voceItalianaMaschile ?? voci.FirstOrDefault(v =>
                        v.VoiceInfo.Culture.TwoLetterISOLanguageName
                            .Equals("it", StringComparison.OrdinalIgnoreCase));
                }

                if (voceScelta != null)
                {
                    _sintetizzatore.SelectVoice(voceScelta.VoiceInfo.Name);
                }

                _sintetizzatore.Rate = 0;
                _sintetizzatore.Volume = 100;
            }
            catch (Exception ex)
            {
                // Se sul PC non è installato alcun motore vocale,
                // l'app continua comunque a funzionare senza voce.
                System.Diagnostics.Debug.WriteLine(
                    "Errore inizializzazione sintesi vocale: " + ex.Message);
                _sintetizzatore = null;
            }
        }

        // Legge ad alta voce il numero appena estratto e la sua
        // intenzione. La lettura è asincrona: non blocca l'interfaccia.
        public static void LeggiIntenzione(int numero)
        {
            if (Muto)
            {
                return;
            }

            InizializzaVoce();

            if (_sintetizzatore == null)
            {
                return;
            }

            if (!Intenzioni.TryGetValue(numero, out string? intenzione))
            {
                return;
            }

            try
            {
                _sintetizzatore.SpeakAsyncCancelAll();
                _sintetizzatore.SpeakAsync($"Numero {numero}. {intenzione}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Errore durante la lettura vocale: " + ex.Message);
            }
        }

        // Interrompe subito un'eventuale lettura in corso (usata,
        // ad esempio, al reset dell'estrazione).
        public static void FermaVoce()
        {
            try
            {
                _sintetizzatore?.SpeakAsyncCancelAll();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Errore durante l'arresto della voce: " + ex.Message);
            }
        }


        // =========================================================
        // PROVA VOCE (usata dalla form Impostazioni)
        // =========================================================
        //
        // Sintetizzatore separato da quello "principale": così si può
        // provare una voce diversa da quella attualmente attiva senza
        // toccare _sintetizzatore, e senza salvare nulla finché
        // l'utente non conferma con OK.
        // =========================================================

        private static SpeechSynthesizer? _sintetizzatoreProva;

        // Legge ad alta voce, con la voce indicata (o quella di default
        // se nomeVoce è null/vuoto), l'intenzione di un numero scelto
        // a caso fra le 90, indipendentemente dallo stato Muto: è una
        // prova esplicita richiesta dall'utente.
        public static void ProvaVoce(string? nomeVoce)
        {
            try
            {
                _sintetizzatoreProva?.SpeakAsyncCancelAll();
                _sintetizzatoreProva?.Dispose();

                _sintetizzatoreProva = new SpeechSynthesizer();

                if (!string.IsNullOrEmpty(nomeVoce))
                {
                    var voce = _sintetizzatoreProva.GetInstalledVoices()
                        .Where(v => v.Enabled)
                        .FirstOrDefault(v => v.VoiceInfo.Name == nomeVoce);

                    if (voce != null)
                    {
                        _sintetizzatoreProva.SelectVoice(voce.VoiceInfo.Name);
                    }
                }

                _sintetizzatoreProva.Rate = 0;
                _sintetizzatoreProva.Volume = 100;

                int numeroCasuale = _random.Next(NumeroMinimo, NumeroMassimo + 1);
                string intenzione = Intenzioni[numeroCasuale];

                _sintetizzatoreProva.SpeakAsync($"Numero {numeroCasuale}. {intenzione}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Errore durante la prova voce: " + ex.Message);
            }
        }

        // Interrompe l'eventuale prova voce in corso (usata quando si
        // chiude la form Impostazioni).
        public static void FermaProvaVoce()
        {
            try
            {
                _sintetizzatoreProva?.SpeakAsyncCancelAll();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Errore durante l'arresto della prova voce: " + ex.Message);
            }
        }


        // =========================================================
        // PERCORSO DATABASE
        // =========================================================

        private static readonly string _percorsoDatabase = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "estrazione90.db");

        private static bool _inizializzato;


        // =========================================================
        // COSTRUTTORE STATICO
        // =========================================================

        // Eseguito automaticamente alla prima volta che qualcuno
        // usa la classe (es. il primo accesso da FormESTRAI):
        // crea il database se non esiste e ricarica i numeri
        // eventualmente già estratti in una sessione precedente.
        static GestoreEstrazione()
        {
            Inizializza();
        }


        // =========================================================
        // INIZIALIZZAZIONE DATABASE E CARICAMENTO STATO
        // =========================================================

        private static void Inizializza()
        {
            if (_inizializzato)
            {
                return;
            }

            try
            {
                string? cartella = Path.GetDirectoryName(_percorsoDatabase);

                if (!string.IsNullOrEmpty(cartella) && !Directory.Exists(cartella))
                {
                    Directory.CreateDirectory(cartella);
                }

                using SqliteConnection connection = OttieniConnessione();
                connection.Open();

                using (SqliteCommand comandoCrea = connection.CreateCommand())
                {
                    comandoCrea.CommandText = @"
                        CREATE TABLE IF NOT EXISTS NumeriEstratti (
                            Numero   INTEGER PRIMARY KEY,
                            Ordine   INTEGER NOT NULL,
                            DataOra  TEXT NOT NULL
                        );";

                    comandoCrea.ExecuteNonQuery();
                }

                using (SqliteCommand comandoCreaImpostazioni = connection.CreateCommand())
                {
                    comandoCreaImpostazioni.CommandText = @"
                        CREATE TABLE IF NOT EXISTS Impostazioni (
                            Chiave  TEXT PRIMARY KEY,
                            Valore  TEXT NOT NULL
                        );";

                    comandoCreaImpostazioni.ExecuteNonQuery();
                }

                // Aggiorna la chiave usata dalle versioni precedenti per la
                // terza preghiera, cosi' la scelta salvata non va persa.
                using (SqliteCommand comandoAggiorna = connection.CreateCommand())
                {
                    comandoAggiorna.CommandText =
                        "UPDATE OR IGNORE Impostazioni SET Chiave = 'PreghieraGesuMaria' WHERE Chiave LIKE 'PreghieraC%';";

                    comandoAggiorna.ExecuteNonQuery();
                }

                NumeriEstratti.Clear();

                using (SqliteCommand comandoLeggi = connection.CreateCommand())
                {
                    comandoLeggi.CommandText =
                        "SELECT Numero FROM NumeriEstratti ORDER BY Ordine ASC;";

                    using SqliteDataReader reader = comandoLeggi.ExecuteReader();

                    while (reader.Read())
                    {
                        NumeriEstratti.Add(reader.GetInt32(0));
                    }
                }

                using (SqliteCommand comandoLeggiImpostazioni = connection.CreateCommand())
                {
                    comandoLeggiImpostazioni.CommandText =
                        "SELECT Chiave, Valore FROM Impostazioni;";

                    using SqliteDataReader reader = comandoLeggiImpostazioni.ExecuteReader();

                    while (reader.Read())
                    {
                        string chiave = reader.GetString(0);
                        string valore = reader.IsDBNull(1) ? "" : reader.GetString(1);

                        if (chiave == "VoceSelezionata")
                        {
                            VoceSelezionata = string.IsNullOrEmpty(valore) ? null : valore;
                        }
                        else if (chiave == "Muto")
                        {
                            Muto = valore == "1";
                        }
                        else if (chiave == "PreghieraSangue")
                        {
                            PreghieraSangue = valore != "0";
                        }
                        else if (chiave == "PreghieraGesuMaria")
                        {
                            PreghieraGesuMaria = valore == "1";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Se il database non è disponibile per qualche
                // motivo, l'app continua comunque a funzionare
                // (solo senza persistenza tra una sessione e
                // l'altra): non blocchiamo l'avvio per questo.
                System.Diagnostics.Debug.WriteLine(
                    "Errore inizializzazione database estrazione: " +
                    ex.Message);
            }
            finally
            {
                _inizializzato = true;
            }
        }

        private static SqliteConnection OttieniConnessione()
        {
            return new SqliteConnection($"Data Source={_percorsoDatabase}");
        }

        // Salva (o aggiorna) una coppia chiave/valore nella tabella
        // Impostazioni. Usata da ImpostaVoce(), ImpostaMuto() e ImpostaPreghiere().
        private static void SalvaImpostazione(string chiave, string valore)
        {
            try
            {
                using SqliteConnection connection = OttieniConnessione();
                connection.Open();

                using SqliteCommand comando = connection.CreateCommand();

                comando.CommandText = @"
                    INSERT INTO Impostazioni (Chiave, Valore)
                    VALUES (@Chiave, @Valore)
                    ON CONFLICT(Chiave) DO UPDATE SET Valore = excluded.Valore;";

                comando.Parameters.AddWithValue("@Chiave", chiave);
                comando.Parameters.AddWithValue("@Valore", valore);

                comando.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Errore salvataggio impostazione: " + ex.Message);
            }
        }


        // =========================================================
        // STATO
        // =========================================================

        public static bool EContenuto(int numero) =>
            NumeriEstratti.Contains(numero);

        public static bool TuttiEstratti =>
            NumeriEstratti.Count >= (NumeroMassimo - NumeroMinimo + 1);


        // =========================================================
        // ESTRAE UN NUMERO CASUALE TRA QUELLI NON ANCORA USCITI
        // =========================================================

        public static int EstraiNumero()
        {
            if (TuttiEstratti)
            {
                throw new InvalidOperationException(
                    "Tutti i numeri da 1 a 90 sono già stati estratti.");
            }

            int numero;

            do
            {
                numero = _random.Next(NumeroMinimo, NumeroMassimo + 1);
            }
            while (EContenuto(numero));

            NumeriEstratti.Add(numero);
            SalvaEstrazione(numero, NumeriEstratti.Count);

            return numero;
        }

        // =========================================================
        // ESTRAE (MANUALMENTE) UN NUMERO SPECIFICO, SE NON
        // ANCORA USCITO - usata dal click diretto sulla cella
        // =========================================================

        public static void EstraiNumeroSpecifico(int numero)
        {
            if (numero < NumeroMinimo || numero > NumeroMassimo)
            {
                throw new ArgumentOutOfRangeException(nameof(numero));
            }

            if (EContenuto(numero))
            {
                return;
            }

            NumeriEstratti.Add(numero);
            SalvaEstrazione(numero, NumeriEstratti.Count);
        }

        private static void SalvaEstrazione(int numero, int ordine)
        {
            try
            {
                using SqliteConnection connection = OttieniConnessione();
                connection.Open();

                using SqliteCommand comando = connection.CreateCommand();

                comando.CommandText = @"
                    INSERT INTO NumeriEstratti (Numero, Ordine, DataOra)
                    VALUES (@Numero, @Ordine, @DataOra);";

                comando.Parameters.AddWithValue("@Numero", numero);
                comando.Parameters.AddWithValue("@Ordine", ordine);
                comando.Parameters.AddWithValue(
                    "@DataOra", DateTime.Now.ToString("s"));

                comando.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Errore salvataggio numero estratto: " + ex.Message);
            }
        }


        // =========================================================
        // AZZERA L'ESTRAZIONE (MEMORIA + DATABASE)
        // =========================================================

        public static void Reset()
        {
            FermaVoce();
            NumeriEstratti.Clear();

            try
            {
                using SqliteConnection connection = OttieniConnessione();
                connection.Open();

                using SqliteCommand comando = connection.CreateCommand();
                comando.CommandText = "DELETE FROM NumeriEstratti;";
                comando.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Errore reset database estrazione: " + ex.Message);
            }
        }


        // =========================================================
        // CHIEDE CONFERMA ED EVENTUALMENTE AZZERA L'ESTRAZIONE
        // Condiviso fra FormESTRAI (bottone diventato "COMPLETATO")
        // e FormESTRATTI (bottone "Reset").
        // =========================================================

        public static bool RichiediResetConConferma(IWin32Window owner)
        {
            DialogResult risposta = MessageBox.Show(
                owner,
                "Vuoi ricominciare dall'inizio?\n" +
                "Tutti i Suffragi torneranno disponibili.",
                "Conferma reset",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (risposta != DialogResult.Yes)
            {
                return false;
            }

            Reset();
            return true;
        }
    }
}
