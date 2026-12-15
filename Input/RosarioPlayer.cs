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
using System.Diagnostics;
using System.Linq;
using System.Speech.Synthesis;
using System.Windows.Forms;

namespace Input
{
    public enum StatoRosario
    {
        Fermo,
        InCorso,
        InPausa
    }

    // Un singolo passo del Rosario: un testo da leggere ad alta voce
    // (vuoto = solo attesa, usato per la meditazione) seguito da una
    // pausa. Riga1/Riga2 sono i testi da mostrare nell'intestazione
    // della form mentre il passo è in corso.
    public sealed class PassoRosario
    {
        public string Testo { get; }
        public int PausaDopoMs { get; }
        public string Riga1 { get; }
        public string? Riga2 { get; }

        // Grano della corona (vedi le Pos... di RosarioPlayer) in cui ci
        // si trova durante questo passo.
        public int Posizione { get; }

        // Testo mostrato nel riquadro "karaoke": di norma è lo stesso che
        // viene letto; nei passi di solo silenzio (meditazione) è un testo
        // a parte, perché non c'è nulla da leggere.
        public string TestoMostrato { get; }

        // Chiave dell'illustrazione da mostrare (vedi SceneMisteri).
        public string Scena { get; }

        public PassoRosario(string testo, int pausaDopoMs, string riga1, string? riga2, int posizione, string? testoMostrato = null, string scena = "")
        {
            Scena = scena;
            TestoMostrato = testoMostrato ?? testo;
            Testo = testo;
            PausaDopoMs = pausaDopoMs;
            Riga1 = riga1;
            Riga2 = riga2;
            Posizione = posizione;
        }
    }

    // =============================================================
    // ROSARIO PLAYER
    // =============================================================
    //
    // Recita il Santo Rosario con i Misteri del giorno usando la
    // stessa voce del Suffraga (voce scelta nelle Impostazioni,
    // velocità e volume identici), con comandi Avvia / Pausa /
    // Riprendi / Ferma.
    //
    // Usa un sintetizzatore SEPARATO da quello di GestoreEstrazione,
    // così Pausa/Riprendi non interferiscono con la lettura delle
    // intenzioni del Suffraga.
    //
    // Tutti i metodi pubblici e tutti gli eventi vanno usati dal
    // thread dell'interfaccia grafica.
    // =============================================================
    public sealed class RosarioPlayer : IDisposable
    {
        // Riflessione sulla virtù di ciascun mistero: 33 secondi di silenzio,
        // che partono un secondo dopo che la voce ha finito di dire la virtù.
        public const int PausaMeditazioneMs = 33000;
        private const int PausaPrimaMeditazioneMs = 1000;

        // Posizioni dei grani sulla corona (usate da ControlloCoronaRosario).
        public const int PosCrocifisso = 0;
        public const int PosGranoGrosso = 1;      // Padre nostro iniziale
        public const int PosPiccoliGambo = 2;     // 2, 3, 4: Fede, Speranza, Carità
        public const int PosMedaglia = 5;
        public const int PosAnello = 6;           // poi 11 posizioni per ogni posta:
                                                  // 1 grano grosso + 10 piccoli
        public const int PosteAnello = 5;
        public const int GraniAnello = PosteAnello * 11;

        private const int PausaAveMariaMs = 1200;

        private readonly Control _owner;
        private readonly System.Windows.Forms.Timer _timerAttesa;
        private readonly Stopwatch _cronometroAttesa = new Stopwatch();

        private List<PassoRosario> _passi = new List<PassoRosario>();
        private int _indice;

        private SpeechSynthesizer? _sintetizzatore;
        private Prompt? _promptCorrente;

        // True mentre si sta aspettando la pausa fra due passi (timer
        // attivo, oppure sospeso perché il Rosario è in pausa).
        private bool _inAttesa;
        private int _attesaResiduaMs;

        // True se è stato chiamato SpeechSynthesizer.Pause() e non
        // ancora il corrispondente Resume().
        private bool _sintetizzatorePausato;

        // True se il passo parlato è terminato proprio mentre si
        // premeva Pausa: l'avanzamento viene rimandato al "Riprendi".
        private bool _fineParlatoInSospeso;

        public StatoRosario Stato { get; private set; } = StatoRosario.Fermo;

        // Colore della corona: dipende dai Misteri del giorno (rossa = dolorosi,
        // bianca = gaudiosi, dorata = gloriosi, verde = luminosi).
        public ColoreCorona Colore { get; private set; } = ColoreCorona.Dorata;

        public PassoRosario? PassoCorrente =>
            Stato != StatoRosario.Fermo && _indice >= 0 && _indice < _passi.Count
                ? _passi[_indice]
                : null;

        // Sollevato a ogni cambio di stato (Fermo / InCorso / InPausa).
        public event EventHandler? StatoCambiato;

        // Sollevato quando inizia un nuovo passo.
        public event EventHandler? PassoCambiato;

        // Sollevato quando il Rosario arriva alla fine da solo (dopo
        // StatoCambiato); NON per un Ferma() richiesto dall'utente.
        public event EventHandler? Concluso;

        // Sollevato a ogni parola pronunciata dalla voce: il valore è la
        // posizione (indice di carattere) della parola nel testo del passo.
        // Serve al riquadro "karaoke".
        public event EventHandler<int>? ParolaInCorso;

        // Sollevato quando la voce ha finito di leggere il testo del passo.
        public event EventHandler? ParlatoCompletato;

        public RosarioPlayer(Control owner)
        {
            _owner = owner;
            _timerAttesa = new System.Windows.Forms.Timer();
            _timerAttesa.Tick += TimerAttesa_Tick;
        }

        // =========================================================
        // COMANDI
        // =========================================================

        // Avvia il Rosario dall'inizio con i Misteri del giorno indicato
        // (oggi se omesso). Restituisce false se non c'è alcun motore
        // vocale utilizzabile o se il parlato è disattivato.
        public bool Avvia(DateTime? giorno = null)
        {
            if (Stato != StatoRosario.Fermo)
            {
                return true;
            }

            if (GestoreEstrazione.Muto)
            {
                return false;
            }

            // Evita sovrapposizioni con la lettura di un'intenzione.
            GestoreEstrazione.FermaVoce();

            _sintetizzatore = CreaSintetizzatore();

            if (_sintetizzatore == null)
            {
                return false;
            }

            _sintetizzatore.SpeakCompleted += Sintetizzatore_SpeakCompleted;
            _sintetizzatore.SpeakProgress += Sintetizzatore_SpeakProgress;

            DateTime data = giorno ?? DateTime.Now;
            Colore = SerieDelGiorno(data.DayOfWeek).Colore;
            _passi = CostruisciPassi(data);
            _indice = 0;
            _inAttesa = false;
            _fineParlatoInSospeso = false;
            _sintetizzatorePausato = false;

            Stato = StatoRosario.InCorso;
            StatoCambiato?.Invoke(this, EventArgs.Empty);

            EseguiPassoCorrente();
            return true;
        }

        public void Pausa()
        {
            if (Stato != StatoRosario.InCorso)
            {
                return;
            }

            Stato = StatoRosario.InPausa;

            if (_inAttesa)
            {
                // Pausa durante la meditazione o lo spazio fra due
                // preghiere: si congela il tempo che resta.
                _timerAttesa.Stop();
                _cronometroAttesa.Stop();
                _attesaResiduaMs = Math.Max(1, _attesaResiduaMs - (int)_cronometroAttesa.ElapsedMilliseconds);
            }
            else
            {
                try
                {
                    _sintetizzatore?.Pause();
                    _sintetizzatorePausato = true;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Errore pausa Rosario: " + ex.Message);
                }
            }

            StatoCambiato?.Invoke(this, EventArgs.Empty);
        }

        public void Riprendi()
        {
            if (Stato != StatoRosario.InPausa)
            {
                return;
            }

            Stato = StatoRosario.InCorso;

            if (_sintetizzatorePausato)
            {
                _sintetizzatorePausato = false;

                try
                {
                    _sintetizzatore?.Resume();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Errore ripresa Rosario: " + ex.Message);
                }
            }

            StatoCambiato?.Invoke(this, EventArgs.Empty);

            if (_fineParlatoInSospeso)
            {
                _fineParlatoInSospeso = false;
                FineParlato();
            }
            else if (_inAttesa)
            {
                AvviaAttesa(_attesaResiduaMs);
            }
        }

        // Interrompe il Rosario (da Fermo si riparte sempre dall'inizio).
        public void Ferma()
        {
            if (Stato == StatoRosario.Fermo)
            {
                return;
            }

            Termina(false);
        }

        // =========================================================
        // MOTORE
        // =========================================================

        private void EseguiPassoCorrente()
        {
            if (Stato != StatoRosario.InCorso)
            {
                return;
            }

            if (_indice >= _passi.Count)
            {
                Termina(true);
                return;
            }

            PassoRosario passo = _passi[_indice];
            PassoCambiato?.Invoke(this, EventArgs.Empty);

            if (string.IsNullOrWhiteSpace(passo.Testo))
            {
                AvviaAttesa(passo.PausaDopoMs);
                return;
            }

            _inAttesa = false;

            try
            {
                _promptCorrente = _sintetizzatore?.SpeakAsync(passo.Testo);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Errore lettura Rosario: " + ex.Message);
                Termina(false);
            }
        }

        // Thread di sintesi vocale: si rientra sul thread della UI.
        private void Sintetizzatore_SpeakCompleted(object? sender, SpeakCompletedEventArgs e)
        {
            if (e.Cancelled)
            {
                return;
            }

            Prompt? prompt = e.Prompt;

            if (_owner.IsDisposed || !_owner.IsHandleCreated)
            {
                return;
            }

            try
            {
                _owner.BeginInvoke(new Action(() =>
                {
                    if (Stato == StatoRosario.Fermo || prompt != _promptCorrente)
                    {
                        return;
                    }

                    if (Stato == StatoRosario.InPausa)
                    {
                        _fineParlatoInSospeso = true;
                        return;
                    }

                    FineParlato();
                }));
            }
            catch (InvalidOperationException)
            {
                // La form si sta chiudendo: nulla da fare.
            }
        }

        // Thread di sintesi vocale: a ogni parola si rientra sul thread della UI.
        private void Sintetizzatore_SpeakProgress(object? sender, SpeakProgressEventArgs e)
        {
            int posizione = e.CharacterPosition;
            Prompt? prompt = e.Prompt;

            if (_owner.IsDisposed || !_owner.IsHandleCreated)
            {
                return;
            }

            try
            {
                _owner.BeginInvoke(new Action(() =>
                {
                    if (Stato == StatoRosario.Fermo || prompt != _promptCorrente)
                    {
                        return;
                    }

                    ParolaInCorso?.Invoke(this, posizione);
                }));
            }
            catch (InvalidOperationException)
            {
                // La form si sta chiudendo: nulla da fare.
            }
        }

        private void FineParlato()
        {
            _promptCorrente = null;
            ParlatoCompletato?.Invoke(this, EventArgs.Empty);

            if (_indice >= 0 && _indice < _passi.Count)
            {
                AvviaAttesa(_passi[_indice].PausaDopoMs);
            }
            else
            {
                Termina(true);
            }
        }

        private void AvviaAttesa(int ms)
        {
            _inAttesa = true;
            _attesaResiduaMs = Math.Max(1, ms);

            _cronometroAttesa.Restart();
            _timerAttesa.Interval = _attesaResiduaMs;
            _timerAttesa.Start();
        }

        private void TimerAttesa_Tick(object? sender, EventArgs e)
        {
            _timerAttesa.Stop();
            _cronometroAttesa.Stop();
            _inAttesa = false;

            if (Stato != StatoRosario.InCorso)
            {
                return;
            }

            _indice++;
            EseguiPassoCorrente();
        }

        private void Termina(bool naturale)
        {
            _timerAttesa.Stop();
            _cronometroAttesa.Stop();
            _inAttesa = false;
            _fineParlatoInSospeso = false;
            _promptCorrente = null;

            SpeechSynthesizer? sintetizzatore = _sintetizzatore;
            _sintetizzatore = null;

            if (sintetizzatore != null)
            {
                sintetizzatore.SpeakCompleted -= Sintetizzatore_SpeakCompleted;
                sintetizzatore.SpeakProgress -= Sintetizzatore_SpeakProgress;

                try
                {
                    if (_sintetizzatorePausato)
                    {
                        sintetizzatore.Resume();
                    }

                    sintetizzatore.SpeakAsyncCancelAll();
                    sintetizzatore.Dispose();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Errore arresto Rosario: " + ex.Message);
                }
            }

            _sintetizzatorePausato = false;
            Stato = StatoRosario.Fermo;

            StatoCambiato?.Invoke(this, EventArgs.Empty);

            if (naturale)
            {
                Concluso?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Dispose()
        {
            Ferma();
            _timerAttesa.Dispose();
        }

        // Stessa scelta della voce di GestoreEstrazione.InizializzaVoce:
        // prima la voce scelta nelle Impostazioni, altrimenti la prima
        // voce italiana maschile, altrimenti la prima italiana,
        // altrimenti quella di default del sistema. Velocità e volume
        // identici (Rate 0, Volume 100) per avere lo stesso tono.
        private static SpeechSynthesizer? CreaSintetizzatore()
        {
            try
            {
                var sintetizzatore = new SpeechSynthesizer();

                var voci = sintetizzatore.GetInstalledVoices()
                    .Where(v => v.Enabled)
                    .ToList();

                InstalledVoice? voceScelta = null;

                if (!string.IsNullOrEmpty(GestoreEstrazione.VoceSelezionata))
                {
                    voceScelta = voci.FirstOrDefault(v =>
                        v.VoiceInfo.Name == GestoreEstrazione.VoceSelezionata);
                }

                if (voceScelta == null)
                {
                    voceScelta = voci.FirstOrDefault(v =>
                            v.VoiceInfo.Culture.TwoLetterISOLanguageName
                                .Equals("it", StringComparison.OrdinalIgnoreCase) &&
                            v.VoiceInfo.Gender == VoiceGender.Male)
                        ?? voci.FirstOrDefault(v =>
                            v.VoiceInfo.Culture.TwoLetterISOLanguageName
                                .Equals("it", StringComparison.OrdinalIgnoreCase));
                }

                if (voceScelta != null)
                {
                    sintetizzatore.SelectVoice(voceScelta.VoiceInfo.Name);
                }

                sintetizzatore.Rate = 0;
                sintetizzatore.Volume = 100;

                return sintetizzatore;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Errore inizializzazione voce Rosario: " + ex.Message);
                return null;
            }
        }

        // =========================================================
        // MISTERI DEL GIORNO
        // =========================================================

        // Ogni mistero ha una o più virtù da meditare: a ogni Rosario se ne
        // sceglie una a caso (vedi CostruisciPassi).
        private sealed class Mistero
        {
            public string Nome { get; }
            public string[] Virtu { get; }

            public Mistero(string nome, string[] virtu)
            {
                Nome = nome;
                Virtu = virtu;
            }
        }

        private sealed class SerieMisteri
        {
            public string Singolare { get; }
            public string Plurale { get; }
            public ColoreCorona Colore { get; }
            public Mistero[] Misteri { get; }

            public SerieMisteri(string singolare, string plurale, ColoreCorona colore, Mistero[] misteri)
            {
                Singolare = singolare;
                Plurale = plurale;
                Colore = colore;
                Misteri = misteri;
            }
        }

        private static readonly SerieMisteri Gaudiosi = new SerieMisteri("gaudioso", "gaudiosi", ColoreCorona.Bianca, new[]
        {
            new Mistero("L'Annunciazione dell'Angelo a Maria", new[]
            {
                "la Preghiera",
                "la Fede",
                "Comprendere i Misteri dell'Amore di Dio per me e compiere tutta la Sua Volontà",
                "la Fiducia nel Disegno Divino",
                "dirTi sempre il nostro Sì anche quando ci costa",
                "la Grazia di non temere nel fare la Volontà del Padre",
                "la Disponibilità del Cuore ad accogliere Dio nella nostra vita",
                "l’Umiltà sincera nel lasciarsi guidare docilmente dallo Spirito Santo",
                "la Grazia di accoglierTi dentro di noi",
                "l’Amore annunciato nei Vangeli"
            }),

            new Mistero("La Visitazione di Maria a Santa Elisabetta", new[]
            {
                "la Carità verso il prossimo",
                "Invoca Maria Santissima perché visiti la tua anima e la santifichi rendendola glorificazione di Dio",
                "Essere uniti a Te Signore Gesù Cristo amandoTi in ogni prossimo come Tu ci hai insegnato",
                "Andare incontro al prossimo",
                "Renderci disponibili e attenti alle necessità degli altri",
                "Irradiare e condividere Gioia, Conforto, Serenità, Pace e Speranza",
                "il Santo Desiderio di AdorarTi Signore Gesù e GlorificarTi in tutti i nostri pensieri e parole e occupazioni"
            }),

            new Mistero("La nascita di Gesù a Betlemme", new[]
            {
                "la Semplicità di spirito e il distacco dai beni terreni",
                "Vieni Gesù nel mio cuore che ti riscaldi col mio amore",
                "la Povertà Evangelica di coltivare una certa sobrietà nella nostra vita",
                "la consapevolezza che quando si ha Dio si ha Tutto",
                "un cuore libero dalla cupidigia e da ogni desiderio disordinato",
                "il rispetto per il Creato",
                "la Semplicità, piccoli come Gesù Bambino",
                "che la stalla dei nostri cuori Ti ospiti oh mio Gesù",
                "la Tua Presenza in noi o mio Gesù affinché noi stessi diveniamo Presenza di Dio per gli altri",
                "ci insegni a farTi nascere in noi o mio Gesù e a portarTi ovunque",
                "che i nostri cuori siano Tempio di Dio Padre, Figlio e Spirito Santo"
            }),

            new Mistero("La presentazione di Gesù al Tempio", new[]
            {
                "l'Obbedienza e la Purezza",
                "Offerta di sé per la Salvezza dei peccatori",
                "l'Abbandono in Dio",
                "Oh Gesù fà che io accetti i dolori della vita come Maria accettò i dolori a Lei predetti da Simeone",
                "la Temperanza nell’offrirci per la Salvezza dei fratelli",
                "la Pace alla Tua Presenza Signore Dio nostro",
                "la Purificazione del cuore e del corpo e l’umile sottomissione dello spirito"
            }),

            new Mistero("Il ritrovamento di Gesù nel Tempio", new[]
            {
                "il desiderio di cercare sempre Gesù",
                "Adesione all'Insegnamento di Gesù Maestro",
                "Obbedienza a Dio e ai superiori",
                "Quando mi smarrisci figlio mio vieni nel mio Tempio e mi troverai nel Santo Tabernacolo",
                "Fervente Desiderio della Preghiera e della Parola di Dio",
                "l’Adesione ai Comandamenti del Padre",
                "la Grazia di ImitarTi Cristo",
                "la Devozione Sacramentale (Pietà)",
                "fruttifichi in noi la Tua Parola Signore Dio nostro",
                "la Vera Sapienza ed un cuore docile per accoglierLa",
                "la Grazia di Cercare Gesù Salvezza Eterna e le Grazie necessarie per Santificarci e meritare la Vita Eterna",
                "il Desiderio di cercare Te Gesù in tutte le cose",
                "le Grazie necessarie per non perderci o separarci da Te Gesù",
                "Benevolenza e Umiltà verso chi non la pensa come noi",
                "occuparci prima delle Cose del Padre",
                "il Dono del Coraggio nel professare e annunciare la nostra Fede",
                "la Grazia di Vivere una Vita nella Verità senza compromessi",
                "detestare i nostri passati errori",
                "restare sempre Fedeli a Te Dio nostro",
                "Fervore e Zelo nella Devozione verso di Te Gesù e verso Maria Madre Tua e Madre nostra"
            })
        });

        private static readonly SerieMisteri Luminosi = new SerieMisteri("luminoso", "luminosi", ColoreCorona.Verde, new[]
        {
            new Mistero("Il Battesimo di Gesù nel Giordano", new[]
            {
                "l'apertura allo Spirito Santo",
                "la Penitenza",
                "Attraverso l’Intercessione di Maria, Dio ci doni Fedeltà alle Promesse del Battesimo e alla Chiesa",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Fede in Dio, Padre, Figlio e Spirito Santo",
                "Attraverso l’Intercessione di Maria, Dio ci aiuti a rinunciare a ciò che conduce al male",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Grazia di Vivere come figli di Dio, fratello o sorella di Gesù, guidati dallo Spirito Santo",
                "Attraverso l’Intercessione di Maria, Dio ci aiuti a vivere il mandato che Dio Padre ci ha dato nel giorno del nostro Battesimo, vivendo come Suoi figli in cui Lui si compiace e non dispiacerLo più",
                "Attraverso l’Intercessione di Maria, Dio ci doni grande Fede quando non capiamo il senso delle cose",
                "Attraverso l’Intercessione di Maria, Dio ci doni come Sacerdoti in Cristo, resi tali dal Battesimo, la Grazia di offrire a Dio Preghiere e Suppliche, chiamati a fare di tutta la nostra vita un Atto di “Culto Spirituale” operando in famiglia e nel mondo come “Adoratori” che, “in Spirito e Verità”, consacrano sé stessi e il mondo e ogni cosa Buona a Dio",
                "Attraverso l’Intercessione di Maria, Dio ci doni come Profeti in Cristo, resi tali dal Battesimo, la Grazia di annunciare il Vangelo con la parola e con una vita coerente, pronti a “rendere Ragione della Speranza che è in noi”, annunziando la Parola di Dio, meditandola nel proprio cuore, giudicando gli eventi lasciandosi illuminare dalla Sua Luce, sapendo leggere i Segni dei tempi con lo sguardo ispirato da Dio (il “discernimento”)",
                "Attraverso l’Intercessione di Maria, Dio ci doni come re in Cristo Re dell’universo, resi tali dal Battesimo, la Grazia di amare alla maniera di Cristo Re di Misericordia e di Amore, che pur Essendo Dio, ha “svuotato Sé Stesso” umiliandoSi e facendoSi Servo obbediente, donandoSi totalmente in Corpo e Sangue, infatti secondo la logica del Vangelo chi vuol essere il primo tra voi sia come l’ultimo e il servo di tutti",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Grazia di essere parte viva e attiva del Regno Eterno e Universale di Dio nostro Padre, Regno di Verità e di Vita, Regno di Santità e di Grazia, Regno di Pace fondato sulla Giustizia e sull’Amore"
            }),

            new Mistero("Le nozze di Cana", new[]
            {
                "la fiducia in Maria che ci conduce a Gesù",
                "Docilità al Volere di Dio",
                "la Preghiera a Maria",
                "il Signore Dio ci doni l’Intercessione della Vergine Maria, Mediatrice di Tutte le Grazie",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Fiducia in Gesù e Maria Madre nostra",
                "Attraverso l’Intercessione di Maria, Dio ci aiuti ad offrirGli le nostre capacità, la nostra poca e povera acqua, perché Lui possa usarla a compiere Miracoli d’Amore",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Docilità nel fare Ciò che ci dice",
                "Attraverso l’Intercessione di Maria, Dio ci doni l’Amore per la Chiesa anticipazione alle Nozze Eterne",
                "Attraverso l’Intercessione di Maria, Dio ci doni Gratitudine nel quotidiano Intervento Divino"
            }),

            new Mistero("L'annuncio del Regno di Dio", new[]
            {
                "la Conversione del cuore",
                "il Cambiamento di Vita",
                "Meditare il Vangelo",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Conversione dei cuori",
                "Attraverso l’Intercessione di Maria, Dio ci doni il Pentimento sincero",
                "Attraverso l’Intercessione di Maria, Dio ci doni il Cambiamento di vita e la Grazia di avanzare sempre più nella Santità",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Fiducia in Lui",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Grazia di testimoniare come Veri Annunciatori il Regno di Dio, la Sua Presenza, la Sua Misericordia e il Suo Amore",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Saggezza di Cercare la Salvezza di Cristo innanzitutto, nelle nostre intenzioni di Preghiera"
            }),

            new Mistero("La Trasfigurazione di Gesù", new[]
            {
                "il desiderio della Santità",
                "l'Ascolto della Parola di Dio",
                "la Contemplazione del Volto di Gesù e Maria",
                "Oh Gesù portami nella calma solitudine del nascondimento a pregare come facesti con tre Apostoli",
                "Attraverso l’Intercessione di Maria, Dio ci doni il Dialogo con Dio attraverso la Preghiera",
                "Attraverso l’Intercessione di Maria, Dio ci aiuti a ContemplarLo durante il nostro tempo di Grazia",
                "Attraverso l’Intercessione di Maria, Dio ci doni l’Ascolto e Comprensione della Parola di Dio e che fruttifichi nella nostra vita",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Grazia che Dio risplenda in noi",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Grazia di vivere nella Luce della Verità e dell’Amore",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Grazia di riconoscere Cristo nei volti sofferenti",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Grazia di una Fede ferma nella Chiesa"
            }),

            new Mistero("L'istituzione dell'Eucaristia", new[]
            {
                "l'Adorazione Eucaristica",
                "la Condivisione dei beni materiali e Spirituali",
                "l'Amore all'Eucaristia",
                "Attraverso l’Intercessione di Maria, Dio ci doni un intenso Amore per l’Eucaristia",
                "Attraverso l’Intercessione di Maria, Dio ci doni di Praticare regolarmente i Sacramenti in Grazia di Dio",
                "Attraverso l’Intercessione di Maria, Dio ci doni una Partecipazione Attiva alla SS. Messa e all’Adorazione Eucaristica",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Perseveranza nella Confessione, Comunione, studio del Vangelo e dei Salmi, nella Preghiera incessante del Santo Rosario, e la Temperanza nei Digiuni e Penitenze",
                "Attraverso l’Intercessione di Maria, Dio ci doni Fede nella Presenza Reale di Cristo nella Transustanziazione",
                "Attraverso l’Intercessione di Maria, Dio ci aiuti a Condividere i Beni Spirituali e materiali",
                "Attraverso l’Intercessione di Maria, Dio ci doni la Forza necessaria per esercitare la Vera Carità ed affrontare santamente Ciò che Dio ci chiede"
            })
        });

        private static readonly SerieMisteri Dolorosi = new SerieMisteri("doloroso", "dolorosi", ColoreCorona.Rossa, new[]
        {
            new Mistero("L'agonia di Gesù nel Getsemani", new[]
            {
                "il dolore e il Pentimento dei peccati",
                "l'Abbandono alla Volontà di Dio",
                "l'odio al peccato",
                "la Perfetta Contrizione delle colpe commesse e delle mancanze di Amore",
                "la Grazia delle lacrime in espiazione a tutte le offese e ribellioni alla Volontà di Dio",
                "l’Abbandono alla Volontà del Padre, soprattutto quando nella prova la debolezza umana ci tenta verso direzioni opposte alla Legge di Dio",
                "l’Obbedienza",
                "la Costanza nella Preghiera del Santo Rosario soprattutto nel buio della nostra vita",
                "il Desiderio di voler sostare in Compagnia di Te Gesù"
            }),

            new Mistero("La flagellazione di Gesù", new[]
            {
                "la Purezza",
                "Oh Gesù ti offro i miei dolori in unione ai tuoi per la Conversione dei peccatori e la Salvezza delle Anime",
                "la Mortificazione dei sensi, volgendo i sensi a ciò che è Bello e Buono",
                "la Vittoria sulle malvagie passioni",
                "Ristoro ed Aiuto opportuno nella lotta Spirituale",
                "il Coraggio di difendere chi subisce ingiustizie",
                "offrire la nostra sofferenza, anche nelle malattie, nelle stanchezze, ad unire tutta la nostra vita alla Tua Passione Gesù, che Si rinnova nella SS. Messa"
            }),

            new Mistero("L'incoronazione di spine", new[]
            {
                "la mortificazione dell'orgoglio",
                "l'Umiltà",
                "Non permettere mai Gesù che io disonori il Tuo Santissimo Nome",
                "Signore fammi sapiente e prudente",
                "tacere di fronte alle umiliazioni anche delle persone che abbiamo beneficato, per non mancare di Carità",
                "rinunciare alla propria vanagloria",
                "fare a gara nello Stimarci vicendevolmente",
                "la Conversione dei nostri cuori all’Amore",
                "accettare le spine di quaggiù per meritare i fiori di Lassù nella Gloria Beata",
                "la Grazia dell’abbassamento di noi stessi"
            }),

            new Mistero("La salita di Gesù al Calvario", new[]
            {
                "la Pazienza nelle sofferenze",
                "Aiuto a chi porta la Croce",
                "la Fortezza",
                "Unisciti alla Divina Volontà e porta la tua Croce senza viltà e senza ribellioni, confidando in me perché sono Io che ti faccio da Cireneo e ti aiuto",
                "la Santa Disposizione di Aiutare chi porta la Croce",
                "la Santa Disposizione di Accogliere il prossimo",
                "la Grazia del conforto sotto il peso delle conseguenze del peccato",
                "la Grazia di rialzarci dopo ogni caduta",
                "Pazienza nelle tribolazioni",
                "Coraggio nell’abbracciare e portare la Croce",
                "non rifiutare la propria Croce anzi abbracciarLa Quale Grazia di Salvezza e di Gloria futura, coscienti che chi vuol salvare la propria vita la perderà"
            }),

            new Mistero("La Crocifissione e morte di Gesù", new[]
            {
                "la Salvezza delle anime e il perdono dei nemici",
                "Conformità a Gesù Crocifisso",
                "l'Immolazione",
                "Amore Grande per Gesù Crocifisso nel dare una nuova Vita a noi",
                "il Dolore dei peccati propri e dell’umanità",
                "Amore Immenso per l’umanità coscienti che Tu Gesù dalla Croce ci abbracci tutti, ognuno di noi è infinitamente prezioso ai Tuoi Occhi",
                "Perdonare gratuitamente nel Santo Desiderio di rimanere uniti a Te Dio e ai nostri fratelli in Cristo",
                "Morire a noi stessi",
                "in questa vita non offenderTi più Signore nostro Dio",
                "l’Abnegazione",
                "la Salvezza Eterna"
            })
        });

        private static readonly SerieMisteri Gloriosi = new SerieMisteri("glorioso", "gloriosi", ColoreCorona.Dorata, new[]
        {
            new Mistero("La risurrezione di Gesù", new[]
            {
                "Fede nella Persona e nella Parola di Gesù",
                "Custodire la Grazia di Dio",
                "Vivere nella Grazia di Dio",
                "Crocifiggere le miserie e risorgere a nuova Vita d'Amore e di Carità",
                "la Fede Santa nella Tua Divinità Gesù e nella Tua Parola",
                "la Gioia che provarono Maria e gli Apostoli nel vedere la Tua Risurrezione Gesù Cristo",
                "la Forza di Vivere come uomo Nuovo per testimoniare con parole e opere la Tua Risurrezione Gesù Cristo",
                "la Fede nella nostra futura Risurrezione",
                "Consolazione nella Preghiera nell’attesa del compimento della Promessa della nostra Risurrezione",
                "risorgere sempre amandoTi Gesù nella Gioia e nella Prova, e nonostante tutto ricominciare sempre"
            }),

            new Mistero("L'ascensione di Gesù al Cielo", new[]
            {
                "la Speranza nel Paradiso",
                "Distacco dal mondo",
                "Ascendere in alto distaccandosi da tutte le cose della terra",
                "migliorarci sempre nell’amare Te Gesù e i fratelli in Cristo",
                "la Speranza e il Desiderio del Paradiso volgendo lo sguardo alle Cose del Regno del Padre nostro",
                "il distacco dalle cose periture terrene",
                "la Grazia di cogliere già in terra la Tua Presenza Dio e i Doni Celesti che ci fai già assaporare",
                "elevarci a figli del Padre nostro, a Sua Immagine e Somiglianza",
                "la Dignità del Cristiano",
                "il Rispetto della nostra Vita e di ogni forma di Vita"
            }),

            new Mistero("La discesa dello Spirito Santo", new[]
            {
                "l'Amore di Dio",
                "Corrispondenza alla Grazia",
                "la Preghiera",
                "Oh Maria mamma mia prega per me e ottienimi lo Spirito Santo",
                "l’Effusione dello Spirito Santo come Guida che rinnova la nostra vita",
                "Chiedere i Sette Doni dello Spirito Santo: Sapienza, Intelletto, Consiglio, Fortezza, Scienza, Pietà, Timor di Dio per vivere una Vita Cristiana Autentica",
                "il Discernimento della Volontà del Padre",
                "corrispondere al Tuo Infinito Amore Gesù",
                "accresci in noi Spirito Santo la Virtù della Carità",
                "Spirito Santo allontanaci dalla disperazione come ostinata persuasione dell’impossibilità di ottenere il Tuo Perdono o Dio, fu il peccato del traditore Giuda",
                "Spirito Santo allontanaci dalla presunzione di sperare nella Salvezza senza pentimento e dall’ostinazione a peccare",
                "Spirito Santo allontanaci dal negare la Verità conosciuta attaccando i dogmi di Fede e presentando la religione cristiana come falsa o dubbia, peccato dei farisei quando attribuirono al demonio i Miracoli compiuti da Te Gesù Cristo",
                "Spirito Santo allontanaci dall’invidia del beneficio spirituale del prossimo che è uno dei peccati più satanici perché non solo si è invidiosi del Bene del fratello ma anche della Grazia di Te Dio che cresce nel mondo",
                "Spirito Santo allontanaci dall’ostinazione nel peccato rifiutando le ispirazioni interiori della Grazia e i sani consigli cristiani",
                "Spirito Santo allontanaci dall’impenitenza deliberata come ripudio totale del Credo (apostasia), dei Sacramenti, nella volontà di non pentirsi mai dei propri peccati chiudendo volontariamente le Porte della Grazia, questo è il più orrendo dei peccati contro lo Spirito Santo",
                "l’Ascolto della nostra coscienza",
                "il Desiderio di Vivere secondo lo Spirito Santo",
                "l’Amore Divino",
                "la Vittoria sul mondo, sul demonio, su noi stessi affinché i nostri cuori siano Tempio dello Spirito Santo"
            }),

            new Mistero("L'assunzione di Maria al Cielo", new[]
            {
                "il desiderio del Paradiso e la Grazia di una buona morte",
                "Filiale Devozione a Maria e una Santa morte",
                "Imitazione di Maria",
                "Traimi appresso a Te Oh Vergine Immacolata",
                "la Grazia di una Santa morte affinché veniamo a partecipare a Gloria e Felicità senza fine in Paradiso",
                "la Grazia di una Filiale Devozione a Maria e di non lasciare mai il Santo Rosario",
                "la Fiducia nella Vita Eterna cui Tu Dio Padre nostro ci hai predestinati",
                "aiuto nel Cammino che conduce a Te Gesù",
                "Andare a Te Gesù per Mezzo di Maria"
            }),

            new Mistero("L'incoronazione di Maria Regina", new[]
            {
                "la Devozione alla Madonna",
                "la Perseveranza nel fare il bene",
                "la Consacrazione a Maria",
                "Oh Gesù fà che per la Tua Bontà anch'io sia coronato nel Cielo",
                "la Grazia di avere Maria come Madre e Regina",
                "Fedeltà alla Preghiera del Rosario",
                "Fiducia Totale in Maria",
                "la Perseveranza fino alla fine nel fare il Bene",
                "la Gloria e la Felicità Eterne"
            })
        });

        // Lunedì e sabato: gaudiosi; martedì e venerdì: dolorosi;
        // mercoledì e domenica: gloriosi; giovedì: luminosi.
        private static SerieMisteri SerieDelGiorno(DayOfWeek giorno)
        {
            switch (giorno)
            {
                case DayOfWeek.Monday:
                case DayOfWeek.Saturday:
                    return Gaudiosi;
                case DayOfWeek.Tuesday:
                case DayOfWeek.Friday:
                    return Dolorosi;
                case DayOfWeek.Thursday:
                    return Luminosi;
                default:
                    return Gloriosi;
            }
        }

        // Nome dei misteri di un giorno (es. "dolorosi"), per l'interfaccia.
        public static string NomeMisteriDelGiorno(DateTime giorno)
        {
            return SerieDelGiorno(giorno.DayOfWeek).Plurale;
        }

        // =========================================================
        // TESTI DELLE PREGHIERE
        // =========================================================

        private const string SegnoDellaCroce =
            "Nel nome del Padre, e del Figlio, e dello Spirito Santo. Amen.";

        private const string InvocazioneSpiritoSanto =
            "Vieni, Santo Spirito,\n" +
            "manda a noi dal Cielo\n" +
            "un raggio della Tua Luce.\n" +
            "\n" +
            "Vieni, Padre dei poveri,\n" +
            "vieni; Datore dei Doni,\n" +
            "vieni, Luce dei cuori.\n" +
            "\n" +
            "Consolatore perfetto,\n" +
            "ospite dolce dell'Anima,\n" +
            "dolcissimo sollievo.\n" +
            "\n" +
            "Nella fatica, riposo,\n" +
            "nella calura, riparo,\n" +
            "nel pianto, conforto.\n" +
            "\n" +
            "O Luce Beatissima,\n" +
            "invadi nell'intimo\n" +
            "il cuore dei Tuoi fedeli.\n" +
            "\n" +
            "Senza la Tua Forza,\n" +
            "nulla è nell'uomo,\n" +
            "nulla senza colpa.\n" +
            "\n" +
            "Lava ciò che è sordido,\n" +
            "bagna ciò che è arido,\n" +
            "sana ciò che sanguina.\n" +
            "\n" +
            "Piega ciò che è rigido,\n" +
            "scalda ciò che è gelido,\n" +
            "raddrizza ciò che è sviato.\n" +
            "\n" +
            "Dona ai Tuoi fedeli\n" +
            "che solo in Te confidano\n" +
            "i Tuoi Santi Doni.\n" +
            "\n" +
            "Dona Virtù e Premio,\n" +
            "dona morte Santa,\n" +
            "dona Gioia Eterna. Amen.";

        private const string Credo =
            "Credo in un solo Dio, Padre Onnipotente,\n" +
            "Creatore del Cielo e della terra,\n" +
            "di tutte le cose visibili e invisibili.\n" +
            "Credo in un solo Signore, Gesù Cristo,\n" +
            "Unigenito Figlio di Dio,\n" +
            "nato dal Padre prima di tutti i secoli:\n" +
            "Dio da Dio, Luce da Luce,\n" +
            "Dio Vero da Dio Vero,\n" +
            "generato, non creato,\n" +
            "della Stessa Sostanza del Padre;\n" +
            "per mezzo di Lui tutte le cose sono state create.\n" +
            "Per noi uomini e per la nostra Salvezza discese dal Cielo,\n" +
            "e per Opera dello Spirito Santo\n" +
            "Si è incarnato nel seno della Vergine Maria\n" +
            "e Si è fatto uomo.\n" +
            "Fu crocifisso per noi sotto Ponzio Pilato,\n" +
            "morì e fu sepolto.\n" +
            "Il terzo giorno è risuscitato, secondo le Scritture,\n" +
            "è salito al Cielo, siede alla Destra del Padre.\n" +
            "E di nuovo verrà, nella Gloria,\n" +
            "per giudicare i vivi e i morti,\n" +
            "e il Suo Regno non avrà fine.\n" +
            "Credo nello Spirito Santo, che è Signore e dà la Vita,\n" +
            "e procede dal Padre e dal Figlio.\n" +
            "Con il Padre e il Figlio è Adorato e Glorificato,\n" +
            "e ha parlato per mezzo dei Profeti.\n" +
            "Credo la Chiesa, Una, Santa, Cattolica e Apostolica.\n" +
            "Professo un solo Battesimo per il Perdono dei peccati.\n" +
            "Aspetto la Risurrezione dei morti\n" +
            "e la Vita del mondo che verrà.\n" +
            "Amen.";

        private const string PadreNostro =
            "Padre nostro, che sei nei Cieli,\n" +
            "sia Santificato il Tuo Nome,\n" +
            "venga il Tuo Regno,\n" +
            "sia fatta la Tua Volontà,\n" +
            "come in Cielo così in terra.\n" +
            "Dacci oggi il nostro Pane quotidiano,\n" +
            "e rimetti a noi i nostri debiti\n" +
            "come anche noi li rimettiamo ai nostri debitori,\n" +
            "e non abbandonarci alla tentazione,\n" +
            "ma liberaci dal male.\n" +
            "Amen.";

        private const string AveMaria =
            "Ave, o Maria, piena di Grazia,\n" +
            "il Signore è con Te.\n" +
            "Tu sei Benedetta fra le donne\n" +
            "e Benedetto è il Frutto del Tuo Seno, Gesù.\n" +
            "Santa Maria, Madre di Dio,\n" +
            "prega per noi peccatori,\n" +
            "adesso, e nell'ora della nostra morte.\n" +
            "Amen.";

        private const string GloriaAlPadre =
            "Gloria al Padre, e al Figlio, e allo Spirito Santo.\n" +
            "Come era nel principio, e ora e sempre,\n" +
            "nei secoli dei secoli.\n" +
            "Amen.";

        private const string Giaculatoria =
            "Gesù mio, perdona le nostre colpe, preservaci dal fuoco dell'inferno, " +
            "porta in Cielo tutte le Anime, specialmente le più bisognose della Tua Misericordia.";

        private const string EternoRiposo =
            "L'Eterno Riposo dona loro, o Signore, e splenda ad essi la Luce Perpetua. Riposino in Pace. Amen.";

        private const string SalveRegina =
            "Salve, o Regina, Madre di Misericordia,\n" +
            "Vita, Dolcezza e Speranza nostra, Salve.\n" +
            "A Te ricorriamo, noi esuli figli di Eva;\n" +
            "a Te sospiriamo, gementi e piangenti\n" +
            "in questa valle di lacrime.\n" +
            "Orsù dunque, Avvocata nostra,\n" +
            "rivolgi a noi gli Occhi Tuoi Misericordiosi.\n" +
            "E mostraci, dopo questo esilio, Gesù,\n" +
            "il Frutto Benedetto del Tuo Seno.\n" +
            "O Clemente, o Pia, o Dolce Vergine Maria!\n" +
            "Amen.";

        private const string LitanieInizio =
            "Signore, Pietà.\n" +
            "Cristo, Pietà.\n" +
            "Signore, Pietà.\n" +
            "Cristo, ascoltaci.\n" +
            "Cristo, esaudiscici.";

        // Invocazioni delle Litanie lauretane, una per passo, già complete
        // della risposta ("abbi Pietà di noi", "prega per noi", ...).
        private static readonly string[] LitanieInvocazioni =
        {
            "Padre del Cielo, che sei Dio, abbi Pietà di noi.",
            "Figlio, Redentore del mondo, che sei Dio, abbi Pietà di noi.",
            "Spirito Santo, che sei Dio, abbi Pietà di noi.",
            "Santa Trinità, unico Dio, abbi Pietà di noi.",
            "Santa Maria, prega per noi.",
            "Santa Madre di Dio, prega per noi.",
            "Santa Vergine delle vergini, prega per noi.",
            "Madre di Cristo, prega per noi.",
            "Madre della Chiesa, prega per noi.",
            "Madre di Misericordia, prega per noi.",
            "Madre della divina Grazia, prega per noi.",
            "Madre della Speranza, prega per noi.",
            "Madre Purissima, prega per noi.",
            "Madre Castissima, prega per noi.",
            "Madre sempre Vergine, prega per noi.",
            "Madre Immacolata, prega per noi.",
            "Madre degna d’Amore, prega per noi.",
            "Madre Ammirabile, prega per noi.",
            "Madre del Buon Consiglio, prega per noi.",
            "Madre del Creatore, prega per noi.",
            "Madre del Salvatore, prega per noi.",
            "Vergine Prudentissima, prega per noi.",
            "Vergine degna di Onore, prega per noi.",
            "Vergine degna di Lode, prega per noi.",
            "Vergine Potente, prega per noi.",
            "Vergine Clemente, prega per noi.",
            "Vergine Fedele, prega per noi.",
            "Specchio di Perfezione, prega per noi.",
            "Sede della Sapienza, prega per noi.",
            "Fonte della nostra Gioia, prega per noi.",
            "Tempio dello Spirito Santo, prega per noi.",
            "Tabernacolo dell’Eterna Gloria, prega per noi.",
            "Dimora Consacrata a Dio, prega per noi.",
            "Rosa Mistica, prega per noi.",
            "Torre della Santa Città di Davide, prega per noi.",
            "Fortezza Inespugnabile, prega per noi.",
            "Santuario della Divina Presenza, prega per noi.",
            "Arca dell’Alleanza, prega per noi.",
            "Porta del Cielo, prega per noi.",
            "Stella del mattino, prega per noi.",
            "Salute degli infermi, prega per noi.",
            "Rifugio dei peccatori, prega per noi.",
            "Conforto dei migranti, prega per noi.",
            "Consolatrice degli afflitti, prega per noi.",
            "Aiuto dei Cristiani, prega per noi.",
            "Regina degli Angeli, prega per noi.",
            "Regina dei Patriarchi, prega per noi.",
            "Regina dei Profeti, prega per noi.",
            "Regina degli Apostoli, prega per noi.",
            "Regina dei Martiri, prega per noi.",
            "Regina dei Confessori della Fede, prega per noi.",
            "Regina delle Vergini, prega per noi.",
            "Regina di tutti i Santi, prega per noi.",
            "Regina Concepita senza peccato originale, prega per noi.",
            "Regina Assunta in Cielo, prega per noi.",
            "Regina del Santo Rosario, prega per noi.",
            "Regina della famiglia, prega per noi.",
            "Regina della Pace, prega per noi.",
            "Agnello di Dio, che togli i peccati del mondo, perdonaci, o Signore.",
            "Agnello di Dio, che togli i peccati del mondo, ascoltaci, o Signore.",
            "Agnello di Dio, che togli i peccati del mondo, abbi Pietà di noi."
        };

        // Versetto e risposta a chiusura delle Litanie.
        private const string LitanieVersetto =
            "Prega per noi, Santa Madre di Dio.\n" +
            "Affinché siamo fatti degni delle Promesse di Cristo.";

        private const string PreghieraSanMichele =
            "San Michele Arcangelo, difendici nella lotta:\n" +
            "sii il nostro aiuto contro la malvagità e le insidie del demonio.\n" +
            "Supplichevoli preghiamo che Dio lo domini\n" +
            "e Tu, Principe della Milizia Celeste,\n" +
            "con il Potere che Ti viene da Dio,\n" +
            "incatena nell'inferno satana e gli spiriti maligni,\n" +
            "che si aggirano per il mondo per far perdere le Anime.\n" +
            "Amen.";

        // Orazione finale, al termine del Rosario.
        private const string OrazioneFinale =
            "Preghiamo.\n" +
            "Concedi ai Tuoi fedeli, Signore Dio nostro, di godere sempre la salute del corpo e dello Spirito, per la Gloriosa Intercessione di Maria Santissima, sempre Vergine, salvaci dai mali che ora ci rattristano e guidaci alla Gioia senza fine.\n" +
            "Per Cristo nostro Signore.\n" +
            "Amen.";

        private static readonly Random Caso = new Random();

        private static readonly string[] Ordinali = { "primo", "secondo", "terzo", "quarto", "quinto" };

        // =========================================================
        // SEQUENZA COMPLETA
        // =========================================================

        private static List<PassoRosario> CostruisciPassi(DateTime giorno)
        {
            SerieMisteri serie = SerieDelGiorno(giorno.DayOfWeek);
            string titoloSerie = "Misteri " + serie.Plurale;
            var passi = new List<PassoRosario>();

            string scenaCorrente = "introduzione";

            void Aggiungi(string testo, int pausaMs, string riga1, string? riga2, int posizione, string? mostrato = null)
            {
                passi.Add(new PassoRosario(testo, pausaMs, riga1, riga2, posizione, mostrato, scenaCorrente));
            }

            // --- Introduzione ---
            Aggiungi(SegnoDellaCroce, 1500, "Segno della Croce", titoloSerie, PosCrocifisso);
            Aggiungi(InvocazioneSpiritoSanto, 1500, "Invocazione allo Spirito Santo", titoloSerie, PosCrocifisso);
            Aggiungi(Credo, 2000, "Credo", titoloSerie, PosCrocifisso);
            Aggiungi(PadreNostro, 1500, "Padre nostro", titoloSerie, PosGranoGrosso);

            var virtuTeologali = new[]
            {
                ("per la Fede", "Fede"),
                ("per la Speranza", "Speranza"),
                ("per la Carità", "Carità")
            };

            for (int v = 0; v < virtuTeologali.Length; v++)
            {
                var (parlato, breve) = virtuTeologali[v];
                int granoVirtu = PosPiccoliGambo + v;

                Aggiungi($"Un'Ave Maria {parlato}.", 500, "Ave Maria per la " + breve, titoloSerie, granoVirtu);
                Aggiungi(AveMaria, 1500, "Ave Maria per la " + breve, titoloSerie, granoVirtu);
            }

            // Gloria al Padre dopo l'ultima delle tre Ave Maria, sullo stesso grano.
            Aggiungi(GloriaAlPadre, 1500, "Gloria al Padre", titoloSerie, PosPiccoliGambo + 2);

            // --- I cinque misteri ---
            for (int i = 0; i < serie.Misteri.Length; i++)
            {
                Mistero m = serie.Misteri[i];

                // Una sola virtù, scelta a caso fra quelle del mistero; è la
                // stessa per l'annuncio e per la meditazione che segue.
                string virtu = m.Virtu[Caso.Next(m.Virtu.Length)];
                scenaCorrente = $"{serie.Plurale}-{i}";
                string sigla = $"{i + 1}° {serie.Singolare}";

                // Ogni posta dell'anello: 1 grano grosso (annuncio, virtù e
                // Padre nostro) + 10 grani piccoli (le dieci Ave Maria).
                int granoGrosso = PosAnello + i * 11;

                Aggiungi(
                    $"Contempliamo il {Ordinali[i]} Mistero {serie.Singolare}: {m.Nome}. Virtù da meditare: {virtu}.",
                    PausaPrimaMeditazioneMs,
                    $"{i + 1}° mistero {serie.Singolare}",
                    m.Nome,
                    granoGrosso);

                // Riflessione sulla virtù: 33 secondi di silenzio.
                Aggiungi(
                    string.Empty,
                    PausaMeditazioneMs,
                    "Meditazione sulla virtù",
                    m.Nome,
                    granoGrosso,
                    "Momento di meditazione\nVirtù: " + virtu);

                Aggiungi(PadreNostro, 1500, sigla + " · Padre nostro", m.Nome, granoGrosso);

                for (int n = 1; n <= 10; n++)
                {
                    Aggiungi(
                        AveMaria,
                        n < 10 ? PausaAveMariaMs : 1500,
                        $"{sigla} · Ave Maria {n} di 10",
                        m.Nome,
                        granoGrosso + n);
                }

                // Gloria al Padre, Giaculatoria ed Eterno riposo si dicono
                // sull'ultimo grano della posta, dopo la decima Ave Maria.
                Aggiungi(GloriaAlPadre, 1500, sigla + " · Gloria al Padre", m.Nome, granoGrosso + 10);
                Aggiungi(Giaculatoria, 1500, sigla + " · Giaculatoria", m.Nome, granoGrosso + 10);
                Aggiungi(EternoRiposo, 2500, sigla + " · Eterno riposo", m.Nome, granoGrosso + 10);
            }

            // --- Conclusione: Salve Regina e Litanie sulla medaglia, ---
            // --- preghiere finali sul crocifisso. ---
            scenaCorrente = "regina";
            Aggiungi(SalveRegina, 2000, "Salve Regina", titoloSerie, PosMedaglia);

            Aggiungi(LitanieInizio, 800, "Litanie lauretane", titoloSerie, PosMedaglia);

            foreach (string invocazione in LitanieInvocazioni)
            {
                Aggiungi(invocazione, 700, "Litanie lauretane", titoloSerie, PosMedaglia);
            }

            Aggiungi(LitanieVersetto, 1500, "Litanie lauretane", titoloSerie, PosMedaglia);

            Aggiungi(PreghieraSanMichele, 1500, "Preghiera a San Michele Arcangelo", titoloSerie, PosCrocifisso);

            Aggiungi(OrazioneFinale, 1500, "Orazione finale", titoloSerie, PosCrocifisso);

            // Chiusura del Rosario, come all'inizio, sul crocifisso.
            Aggiungi(SegnoDellaCroce, 1000, "Segno della Croce", titoloSerie, PosCrocifisso);

            return passi;
        }
    }
}
