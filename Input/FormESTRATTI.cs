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
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Input;

namespace Listbox
{
    public partial class FormESTRATTI : Form
    {
        private const int Colonne = 10;
        private const int Righe = 9;

        // Dimensioni "di progetto" della griglia dei numeri, usate come
        // base per il calcolo della scala quando la finestra viene
        // ingrandita/ripristinata.
        private const int CellSizeBase = 60;
        private const int CellGapBase = 8;
        private const int MargineBase = 12;

        // La larghezza delle celle/spazi/margini orizzontali può crescere
        // di più (sfruttando lo spazio extra in larghezza quando la
        // finestra è massimizzata), mentre l'altezza resta sempre
        // vincolata allo spazio verticale realmente disponibile: per
        // questo teniamo le due dimensioni separate invece di un'unica
        // scala quadrata.
        private int _cellWidth = CellSizeBase;
        private int _cellHeight = CellSizeBase;
        private int _cellGapOriz = CellGapBase;
        private int _cellGapVert = CellGapBase;
        private int _margineOriz = MargineBase;
        private int _margineVert = MargineBase;

        // Fattori con cui WinForms ha gia' scalato i controlli del Designer
        // (font di base e scala di Windows): le misure in pixel scritte nel
        // codice (celle, margini, spazi) sono nella scala del Designer e
        // vanno moltiplicate per questi fattori.
        private float _kX = 1F;
        private float _kY = 1F;

        // Dimensioni "di progetto" dei font (quelle originarie del Designer).
        private static float FontEstrazioneSizeBase => 18F * ZoomApp.Fattore;
        private static float FontEternoCorsivoBase => 19F * ZoomApp.Fattore;
        private static float FontNumeroSizeBase => 14F * ZoomApp.Fattore;
        private const string FraseEternoRiposo = "L'Eterno Riposo dona loro, o Signore, e splenda ad essi la Luce Perpetua. Riposino in Pace. Amen. ";

        // Preghiera dell'offerta del Preziosissimo Sangue, mostrata sotto
        // "L'eterno riposo..." (stessa fascia blu). Il testo va a capo da
        // solo in base alla larghezza disponibile; l'altezza della fascia
        // viene calcolata misurando il testo (vedi CalcolaAltezzaFasciaPreghiera).
        private const string TestoPreghieraSangue =
            "Eterno Padre, io offro il Preziosissimo Sangue del Tuo Divin Figlio Gesù, " +
            "in unione con le Sante Messe dette in tutto il mondo oggi, per tutte le Anime Sante " +
            "del Purgatorio, per i peccatori di ogni luogo, per i peccatori della Chiesa " +
            "universale, quelli della mia casa, e dentro la mia famiglia. Amen.";

        // Terza preghiera selezionabile nelle Impostazioni (fascia sotto
        // quella del Preziosissimo Sangue).
        private const string TestoPreghieraGesuMaria =
            "Gesù, Maria, Vi amo, salvate Anime. Amen.";
        private static float FontBottoniSizeBase => 11F * ZoomApp.Fattore;

        // Margine laterale (scala base) del testo delle fasce blu,
        // per mantenerlo centrato e lontano dai bordi.
        private const int RiservaLateraleBase = 24;

        // Fattore di scala della griglia attualmente applicato (1 =
        // dimensione originaria): usato per il font dei numeri nelle
        // celle, coerente con la larghezza/altezza delle celle stesse.
        private float _scalaCorrente = 1F;

        // Fattore di scala del TESTO (intestazione/preghiera/bottoni)
        // attualmente applicato da ApplicaDimensioni: separato da
        // _scalaCorrente (che è quello della griglia numeri, spesso
        // diverso) perché serve per richiamare ImpostaTestoEternoRiposo
        // fuori da ApplicaDimensioni (Reset, estrazione diretta dalla
        // griglia) con la stessa scala con cui la casella del testo è
        // stata dimensionata, invece che con quella sbagliata.
        private float _scalaTestoCorrente = 1F;
        private bool _applicandoDimensioni;

        // Dimensioni/posizioni originarie dei controlli, catturate alla
        // costruzione della form (prima di un eventuale WindowState =
        // Maximized impostato dal chiamante): servono per tornare "alla
        // dimensione originaria" quando la finestra viene ripristinata.
        private readonly Size _clientSizeBase;
        private readonly Point _panelLocationBase;
        private readonly Size _panelSizeBase;
        private readonly Size _resetSizeBase;
        private readonly Size _esportaSizeBase;
        private readonly Size _suffragaSizeBase;
        private readonly Size _rosarioSizeBase;
        private readonly int _labelEstrazioneHeightBase;
        private readonly int _gapSopraGrigliaBase;
        private readonly int _spazioSottoPannelloBase;
        private readonly int _clientHeightRiferimento;

        // Famiglia di font "a tema": "Cardo", un font liturgico/classico
        // incorporato direttamente nel progetto (vedi CaricatoreFontTema),
        // così funziona anche se Windows non lo ha installato.
        private static FontFamily FamigliaFontTema => CaricatoreFontTema.Famiglia;

        private int? _numeroAppenaEstratto;

        // =========================================================
        // SUFFRAGIO AUTOMATICO
        // =========================================================
        //
        // Estrae da sola, in modalità casuale, un numero ogni 12, 21 o 33
        // secondi (come EstraiNumero() fatto a mano dall'utente),
        // finché non vengono esauriti i numeri rimanenti o finché
        // l'utente non ferma il ciclo (bottone "Suffraga"/"Ferma"
        // oppure barra spaziatrice, gestita in modo globale sulla
        // form grazie a KeyPreview = true).
        // =========================================================
        //
        // La pausa dopo la fine del vocale dipende dalle preghiere
        // selezionate nella form Impostazioni (le pause si sommano):
        //   "L'eterno riposo"                       -> 12 secondi
        //   "Preziosissimo Sangue"                  -> 21 secondi
        //   "Gesù, Maria vi amo, salvate anime"    ->  7 secondi
        private const int IntervalloEternoRiposoMs = 12000;
        private const int IntervalloPreghieraSangueMs = 21000;
        private const int IntervalloGesuMariaMs = 7000;
        private readonly System.Windows.Forms.Timer _timerSuffragio;
        private bool _suffragioAutomaticoAttivo;

        // Sorveglia, a intervalli regolari, se è ancora possibile
        // "sentire" la lettura vocale: checkbox "Disattiva parlato"
        // nelle Impostazioni voce (GestoreEstrazione.Muto) oppure
        // volume di sistema di Windows mutato/a zero. In entrambi i
        // casi il bottone Suffraga va disabilitato e un eventuale
        // suffragio automatico già avviato va interrotto.
        private const int IntervalloControlloVolumeMs = 1000;
        private readonly System.Windows.Forms.Timer _timerControlloVolume;

        // =========================================================
        // SANTO ROSARIO
        // =========================================================
        //
        // Recita i Misteri del giorno con la stessa voce del Suffraga
        // (vedi RosarioPlayer). Bottone "S. Rosario" = Play / Pausa /
        // Riprendi, bottone "⏹" = Stop. Con il Rosario in corso (o in
        // pausa) la barra spaziatrice controlla il Rosario invece del
        // Suffraga; Suffraga e Rosario non possono andare insieme.
        // =========================================================
        private readonly RosarioPlayer _rosario;

        // Tooltip che mostrano le scorciatoie Ctrl+lettera dei bottoni.
        private readonly ToolTip _toolTip = new ToolTip();

        // Piccolo lumino votivo, disegnato in modo interamente vettoriale
        // (nessuna immagine), mostrato solo da massimizzata nello spazio
        // libero a destra della griglia (quando c'è posto sia per i
        // bottoni a sinistra sia per lui a destra).
        private readonly ControlloCandela _candela;

        // Durante la recita del Santo Rosario la candela lascia il posto,
        // nello stesso spazio a destra della griglia, alla corona del
        // Rosario (anch'essa vettoriale), che illumina il grano in cui
        // ci si trova. _decoroDestroDisponibile è vero solo quando la
        // finestra è massimizzata e a destra c'è abbastanza spazio.
        private readonly ControlloCoronaRosario _corona;
        private readonly ControlloScenaMistero _scena;
        private bool _decoroDestroDisponibile;

        // Durante il Rosario le tre fasce blu delle preghiere di Suffragio
        // lasciano il posto a un unico riquadro "karaoke" che mostra, in
        // sincronia con la voce, il testo della preghiera che si sta
        // recitando. Altezza: righe di testo visibili contemporaneamente.
        private readonly ControlloKaraoke _karaoke;
        private const int RigheKaraoke = 6;

        // Vero se l'ultimo layout applicato era quello "da Rosario".
        private bool _layoutRosarioAttivo;

        // La mappa delle 90 intenzioni ora vive in GestoreEstrazione.Intenzioni,
        // condivisa anche con EsportatorePdf.

        public FormESTRATTI(int? numeroEstratto = null)
        {
            InitializeComponent();

            // Sfondo della finestra: lo stesso nero "da penombra di
            // lumino" su cui è pensato il controllo _candela (che è
            // trasparente e lascia quindi vedere questo colore).
            // NON tocca panel_numeri, che ha già il proprio BackColor
            // bianco impostato esplicitamente nel Designer.
            this.BackColor = Color.Black;

            _numeroAppenaEstratto = numeroEstratto;

            // Il pannello dei numeri nel Designer misura 696 x 628 (scala
            // originaria): il rapporto con la misura attuale e' il fattore
            // di scala applicato da WinForms.
            _kX = panel_numeri.Width / 696F;
            _kY = panel_numeri.Height / 628F;

            if (_kX <= 0F) _kX = 1F;
            if (_kY <= 0F) _kY = 1F;

            _cellWidth = (int)Math.Round(CellSizeBase * _kX);
            _cellHeight = (int)Math.Round(CellSizeBase * _kY);
            _cellGapOriz = (int)Math.Round(CellGapBase * _kX);
            _cellGapVert = (int)Math.Round(CellGapBase * _kY);
            _margineOriz = (int)Math.Round(MargineBase * _kX);
            _margineVert = (int)Math.Round(MargineBase * _kY);

            // Salva le dimensioni/posizioni "di progetto" prima che la
            // finestra venga eventualmente massimizzata dal chiamante.
            _clientSizeBase = this.ClientSize;
            _panelLocationBase = panel_numeri.Location;
            _panelSizeBase = panel_numeri.Size;
            _resetSizeBase = button_reset.Size;
            _esportaSizeBase = button_esporta.Size;
            _suffragaSizeBase = button_suffraga.Size;
            _rosarioSizeBase = button_rosario.Size;
            _labelEstrazioneHeightBase = label_estrazione.Height;
            int altezzaEternoRiposoBase = label_eternoRiposo.Height;
            int altezzaPreghieraBase = label_preghieraSangue.Height;

            // Piccolo spazio fra le fasce blu e la griglia nel design
            // originale (intestazione + eterno riposo + Sangue + spazio).
            _gapSopraGrigliaBase = _panelLocationBase.Y - _labelEstrazioneHeightBase
                - altezzaEternoRiposoBase - altezzaPreghieraBase;

            // Spazio fisso sotto la griglia (bottoni + margini) nel
            // design originale.
            _spazioSottoPannelloBase = _clientSizeBase.Height - (_panelLocationBase.Y + _panelSizeBase.Height);

            // Altezza di riferimento per la scala da massimizzata: ESCLUDE
            // la fascia della preghiera (aggiunta dopo), così intestazione,
            // eterno riposo e bottoni si ingrandiscono come prima e la
            // preghiera sottrae spazio solo alla griglia.
            _clientHeightRiferimento = _clientSizeBase.Height - altezzaPreghieraBase;

            _candela = new ControlloCandela { Visible = false };
            _candela.CondizioneRiaccensioneConsentita = () => GestoreEstrazione.NumeriEstratti.Count > 0;
            Controls.Add(_candela);

            _corona = new ControlloCoronaRosario { Visible = false };
            Controls.Add(_corona);

            // Illustrazione del mistero: sostituisce la griglia dei numeri durante il Rosario.
            _scena = new ControlloScenaMistero { Visible = false };
            Controls.Add(_scena);

            // Riquadro karaoke: agganciato in alto, subito sotto il titolo
            // (stesso indice di label_estrazione nell'ordine dei controlli,
            // così nell'impilamento "Top" viene subito dopo di lui).
            _karaoke = new ControlloKaraoke { Dock = DockStyle.Top, Visible = false, Height = 10 };
            Controls.Add(_karaoke);
            Controls.SetChildIndex(_karaoke, Controls.GetChildIndex(label_estrazione));

            _timerSuffragio = new System.Windows.Forms.Timer { Interval = IntervalloSuffragioCorrenteMs() };
            _timerSuffragio.Tick += TimerSuffragio_Tick;

            _timerControlloVolume = new System.Windows.Forms.Timer { Interval = IntervalloControlloVolumeMs };
            _timerControlloVolume.Tick += TimerControlloVolume_Tick;

            _rosario = new RosarioPlayer(this);
            _rosario.StatoCambiato += Rosario_StatoCambiato;
            _rosario.PassoCambiato += Rosario_PassoCambiato;
            _rosario.Concluso += Rosario_Concluso;
            _rosario.ParolaInCorso += Rosario_ParolaInCorso;
            _rosario.ParlatoCompletato += Rosario_ParlatoCompletato;

            // Tooltip fissi; quelli di Suffraga e Rosario cambiano con lo
            // stato (vedi AggiornaBottoneSuffraga e AggiornaBottoneRosario).
            _toolTip.SetToolTip(button_rosarioStop, "Ferma il Santo Rosario (Ctrl+T)");
            _toolTip.SetToolTip(button_esporta, "Esporta in PDF (Ctrl+P)");
            _toolTip.SetToolTip(button_reset, "Azzera le estrazioni (Ctrl+A)");

            this.Resize += FormESTRATTI_Resize;

            // KeyPreview = true fa arrivare alla form (prima di
            // qualunque controllo/bottone con il fuoco) tutti i tasti
            // premuti: è così che la barra spaziatrice può avviare o
            // fermare il suffragio automatico indipendentemente da
            // quale controllo abbia il focus in quel momento.
            this.KeyPreview = true;
            this.KeyDown += FormESTRATTI_KeyDown;
            this.FormClosed += FormESTRATTI_FormClosed;
        }

        private void FormESTRATTI_Load(object sender, EventArgs e)
        {
            if (File.Exists("purgatoriopax.ico"))
            {
                this.Icon = FormESTRAI.CaricaIconaTrasparente("purgatoriopax.ico");
            }

            ApplicaDimensioni(this.WindowState == FormWindowState.Maximized);
            AggiornaEtichetta();
            AggiornaBottoneSuffraga();
            AggiornaBottoneRosario();

            _timerControlloVolume.Start();
        }

        // Intercetta i click sull'icona nativa "massimizza/ripristina"
        // (e qualunque altro ridimensionamento) e riscala di conseguenza
        // tutto il contenuto della finestra.
        private void FormESTRATTI_Resize(object sender, EventArgs e)
        {
            if (_applicandoDimensioni)
            {
                return;
            }

            // Lo stato "Minimizzato" viene ignorato: la scala corretta
            // (normale o massimizzata) si riapplica da sola non appena
            // la finestra torna visibile.
            if (this.WindowState == FormWindowState.Minimized)
            {
                return;
            }

            bool massimizzato = this.WindowState == FormWindowState.Maximized;
            ApplicaDimensioni(massimizzato);

            if (!massimizzato)
            {
                // Al ripristino non ci fidiamo della posizione "di
                // ripristino" nativa di Windows: su alcuni schermi/DPI
                // può riportare la finestra troppo in basso, tagliando
                // fuori i bottoni in fondo. La riportiamo sempre vicino
                // alla cima dello schermo su cui si trova, centrata
                // orizzontalmente.
                PosizionaInAltoSchermo();
            }
        }

        // Sposta la finestra vicino al bordo superiore dello schermo su
        // cui si trova (centrata in orizzontale), cosi anche il
        // contenuto in fondo (i bottoni) resta sempre visibile dopo un
        // ripristino da massimizzata.
        private void PosizionaInAltoSchermo()
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;

            int x = area.Left + Math.Max(0, (area.Width - this.Width) / 2);
            int y = area.Top;

            this.Location = new Point(x, y);
        }

        // Disposizione completa (altezze delle fasce, griglia, bottoni)
        // calcolata per una certa scala del testo SENZA toccare i
        // controlli: serve a poter provare più scale prima di applicarne
        // una, così la griglia non risulta mai tagliata.
        private sealed class Disposizione
        {
            public int AltezzaEstrazione;
            public int AltezzaEterno;
            public int AltezzaSangue;
            public int AltezzaGesuMaria;
            public int AltezzaKaraoke;
            public int YPannello;

            public Size SizeReset;
            public Size SizeEsporta;
            public Size SizeSuffraga;
            public Size SizeRosario;
            public Size SizeRosarioStop;
            public int LarghezzaColonnaBottoni;
            public int MargineSottoFisso;
            public bool BottoniLaterali;

            // Altezza disponibile per la griglia / altezza di progetto
            // (prima di qualunque limite minimo): se è troppo bassa,
            // ApplicaDimensioni riduce il testo.
            public float RapportoAltezzaGriglia;

            public float ScalaGriglia;
            public float ScalaFontNumeri;
            public int CellWidth;
            public int CellHeight;
            public int GapOriz;
            public int GapVert;
            public int MargineOriz;
            public int MargineVert;
            public int LarghezzaPannello;
            public int AltezzaPannello;
            public int XPannello;
        }

        // Sotto questo rapporto (altezza disponibile / altezza di
        // progetto della griglia) il testo viene rimpicciolito per
        // lasciare più spazio alla griglia.
        private const float ScalaGrigliaAltezzaMinima = 0.55F;

        // Limite assoluto delle celle in altezza (oltre, le celle
        // vengono comunque accorciate pixel per pixel fino a farle stare).
        private const float ScalaGrigliaAltezzaAssoluta = 0.30F;

        // Il testo non scende mai sotto questa scala.
        private const float ScalaTestoMinima = 0.55F;

        // Applica il font a tema a tutti gli elementi e, se la finestra è
        // massimizzata, ingrandisce in modo generoso intestazione,
        // preghiere e bottoni, e dà alla griglia dei numeri tutto lo
        // spazio verticale che resta libero (più tutta la larghezza
        // extra); se torna alla dimensione normale, ripristina le
        // dimensioni originarie (scala 1:1) facendo crescere la finestra
        // quanto serve per le sole preghiere selezionate.
        //
        // Le dimensioni del font restano quelle stabilite: vengono
        // ridotte SOLO se, con tutte le preghiere selezionate, la griglia
        // altrimenti non entrerebbe nello schermo.
        private void ApplicaDimensioni(bool massimizzato)
        {
            _applicandoDimensioni = true;

            try
            {
                float scalaAltezzaTotale = 1F;
                float scalaLarghezzaTotale = 1F;

                if (massimizzato && _clientSizeBase.Width > 0 && _clientHeightRiferimento > 0)
                {
                    scalaAltezzaTotale = (float)this.ClientSize.Height / _clientHeightRiferimento;
                    if (scalaAltezzaTotale < 1F)
                    {
                        scalaAltezzaTotale = 1F;
                    }

                    scalaLarghezzaTotale = (float)this.ClientSize.Width / _clientSizeBase.Width;
                    if (scalaLarghezzaTotale < scalaAltezzaTotale)
                    {
                        scalaLarghezzaTotale = scalaAltezzaTotale;
                    }
                }

                // --- Scala del testo: generosa, sfrutta anche parte della
                // larghezza extra, entro un tetto ragionevole. ---
                const float RapportoTestoMassimo = 1.35F;
                float scalaTesto = Math.Min(scalaLarghezzaTotale, scalaAltezzaTotale * RapportoTestoMassimo);
                if (scalaTesto < 1F)
                {
                    scalaTesto = 1F;
                }

                Disposizione d = CalcolaDisposizione(massimizzato, scalaTesto, scalaLarghezzaTotale);

                // Se la griglia resterebbe troppo schiacciata (schermi
                // bassi o molte preghiere), il testo si rimpicciolisce a
                // piccoli passi finché la griglia entra con dignità.
                while (d.RapportoAltezzaGriglia < ScalaGrigliaAltezzaMinima && scalaTesto > ScalaTestoMinima)
                {
                    scalaTesto = Math.Max(ScalaTestoMinima, scalaTesto * 0.95F);
                    d = CalcolaDisposizione(massimizzato, scalaTesto, scalaLarghezzaTotale);
                }

                FontFamily fontTema = FamigliaFontTema;

                _scalaTestoCorrente = scalaTesto;
                _scalaCorrente = d.ScalaFontNumeri;
                _cellWidth = d.CellWidth;
                _cellHeight = d.CellHeight;
                _cellGapOriz = d.GapOriz;
                _cellGapVert = d.GapVert;
                _margineOriz = d.MargineOriz;
                _margineVert = d.MargineVert;

                // --- Titolo con l'intenzione estratta ---
                label_estrazione.Font = new Font(fontTema, FontEstrazioneSizeBase * scalaTesto, FontStyle.Bold);
                label_estrazione.Height = d.AltezzaEstrazione;

                // --- Preghiere (solo quelle selezionate nelle Impostazioni
                // occupano spazio) ---
                bool rosarioAttivo = _rosario.Stato != StatoRosario.Fermo;

                label_eternoRiposo.Visible = GestoreEstrazione.PreghieraEternoRiposo && !rosarioAttivo;
                label_eternoRiposo.Height = d.AltezzaEterno;
                ImpostaTestoEternoRiposo(fontTema, scalaTesto, massimizzato);

                ApplicaFasciaPreghiera(label_preghieraSangue, d.AltezzaSangue,
                    GestoreEstrazione.PreghieraSangue && !rosarioAttivo, fontTema, scalaTesto);
                ApplicaFasciaPreghiera(label_preghieraGesuMaria, d.AltezzaGesuMaria,
                    GestoreEstrazione.PreghieraGesuMaria && !rosarioAttivo, fontTema, scalaTesto);

                // Riquadro karaoke del Rosario (stesso font delle preghiere).
                _karaoke.Font = new Font(fontTema, FontEternoCorsivoBase * scalaTesto, FontStyle.Italic);
                _karaoke.Height = Math.Max(1, d.AltezzaKaraoke);
                _karaoke.Visible = rosarioAttivo;

                // --- Bottoni: font e dimensione con la stessa scala ---
                button_reset.Font = new Font(fontTema, FontBottoniSizeBase * scalaTesto, FontStyle.Bold);
                button_esporta.Font = new Font(fontTema, FontBottoniSizeBase * scalaTesto, FontStyle.Bold);
                button_suffraga.Font = new Font(fontTema, FontBottoniSizeBase * scalaTesto, FontStyle.Bold);
                button_rosario.Font = new Font(fontTema, FontBottoniSizeBase * scalaTesto, FontStyle.Bold);
                button_rosarioStop.Font = new Font(fontTema, FontBottoniSizeBase * scalaTesto, FontStyle.Bold);

                button_reset.Size = d.SizeReset;
                button_esporta.Size = d.SizeEsporta;
                button_suffraga.Size = d.SizeSuffraga;
                button_rosario.Size = d.SizeRosario;
                button_rosarioStop.Size = d.SizeRosarioStop;

                if (!massimizzato)
                {
                    // Da ripristinata l'altezza della finestra segue il
                    // contenuto: intestazione + preghiere selezionate +
                    // griglia + bottoni. (La larghezza resta quella fissa
                    // del design.)
                    int altezzaClientRipristinata = d.YPannello + d.AltezzaPannello + _spazioSottoPannelloBase;
                    if (this.ClientSize.Height != altezzaClientRipristinata)
                    {
                        this.ClientSize = new Size(this.ClientSize.Width, altezzaClientRipristinata);
                    }

                    AssicuraFinestraEntroSchermo();
                }

                panel_numeri.Size = new Size(d.LarghezzaPannello, d.AltezzaPannello);
                panel_numeri.Location = new Point(d.XPannello, d.YPannello);

                // Durante il Rosario la griglia lascia il posto alle illustrazioni dei misteri.
                _scena.Bounds = new Rectangle(d.XPannello, d.YPannello, d.LarghezzaPannello, d.AltezzaPannello);
                _scena.Visible = rosarioAttivo;
                panel_numeri.Visible = !rosarioAttivo;

                if (d.BottoniLaterali)
                {
                    // --- Bottoni impilati verticalmente a sinistra della
                    // griglia, centrati sulla sua altezza: dall'alto,
                    // Suffraga, Esporta, Reset ---
                    button_reset.Width = d.LarghezzaColonnaBottoni;
                    button_esporta.Width = d.LarghezzaColonnaBottoni;
                    button_suffraga.Width = d.LarghezzaColonnaBottoni;

                    // "S. Rosario" + Stop sulla stessa riga, larghi quanto la colonna.
                    int spazioRosarioStop = (int)Math.Round(8 * scalaTesto * _kX);
                    button_rosarioStop.Width = d.SizeRosarioStop.Width;
                    button_rosario.Width = d.LarghezzaColonnaBottoni - d.SizeRosarioStop.Width - spazioRosarioStop;

                    int spazioTraBottoniVert = (int)Math.Round(20 * scalaTesto * _kY);
                    int altezzaTotaleBottoni = d.SizeSuffraga.Height + spazioTraBottoniVert
                        + d.SizeRosario.Height + spazioTraBottoniVert
                        + d.SizeEsporta.Height + spazioTraBottoniVert
                        + d.SizeReset.Height;

                    int xBottoniLaterali = Math.Max(0, (d.XPannello - d.LarghezzaColonnaBottoni) / 2);
                    int yBottoniLaterali = panel_numeri.Location.Y
                        + Math.Max(0, (panel_numeri.Height - altezzaTotaleBottoni) / 2);

                    int yCorrente = yBottoniLaterali;
                    button_suffraga.Location = new Point(xBottoniLaterali, yCorrente);

                    yCorrente += d.SizeSuffraga.Height + spazioTraBottoniVert;
                    button_rosario.Location = new Point(xBottoniLaterali, yCorrente);
                    button_rosarioStop.Location = new Point(
                        xBottoniLaterali + d.LarghezzaColonnaBottoni - d.SizeRosarioStop.Width,
                        yCorrente);

                    yCorrente += d.SizeRosario.Height + spazioTraBottoniVert;
                    button_esporta.Location = new Point(xBottoniLaterali, yCorrente);

                    yCorrente += d.SizeEsporta.Height + spazioTraBottoniVert;
                    button_reset.Location = new Point(xBottoniLaterali, yCorrente);
                }
                else
                {
                    // --- Bottoni in riga sotto il pannello, centrati:
                    // da sinistra, Suffraga, Esporta, Reset ---
                    int spazioTraBottoni = (int)Math.Round(20 * scalaTesto * _kX);
                    int spazioRosarioStop = (int)Math.Round(6 * scalaTesto * _kX);

                    int wSuffraga = d.SizeSuffraga.Width;
                    int wRosario = d.SizeRosario.Width;
                    int wStop = d.SizeRosarioStop.Width;
                    int wEsporta = d.SizeEsporta.Width;
                    int wReset = d.SizeReset.Width;

                    int larghezzaTotaleBottoni = wSuffraga + spazioTraBottoni
                        + wRosario + spazioRosarioStop + wStop + spazioTraBottoni
                        + wEsporta + spazioTraBottoni
                        + wReset;

                    // Con cinque bottoni la riga può superare la larghezza
                    // della finestra: in tal caso si restringono in
                    // proporzione bottoni e spazi.
                    int larghezzaDisponibile = this.ClientSize.Width - 2 * (int)Math.Round(8 * _kX);

                    if (larghezzaTotaleBottoni > larghezzaDisponibile && larghezzaDisponibile > 0)
                    {
                        float fattore = (float)larghezzaDisponibile / larghezzaTotaleBottoni;

                        wSuffraga = (int)Math.Floor(wSuffraga * fattore);
                        wRosario = (int)Math.Floor(wRosario * fattore);
                        wStop = (int)Math.Floor(wStop * fattore);
                        wEsporta = (int)Math.Floor(wEsporta * fattore);
                        wReset = (int)Math.Floor(wReset * fattore);
                        spazioTraBottoni = (int)Math.Floor(spazioTraBottoni * fattore);
                        spazioRosarioStop = (int)Math.Floor(spazioRosarioStop * fattore);

                        larghezzaTotaleBottoni = wSuffraga + spazioTraBottoni
                            + wRosario + spazioRosarioStop + wStop + spazioTraBottoni
                            + wEsporta + spazioTraBottoni
                            + wReset;
                    }

                    button_suffraga.Width = wSuffraga;
                    button_rosario.Width = wRosario;
                    button_rosarioStop.Width = wStop;
                    button_esporta.Width = wEsporta;
                    button_reset.Width = wReset;

                    int xBottoni = Math.Max(0, (this.ClientSize.Width - larghezzaTotaleBottoni) / 2);
                    int yBottoni = panel_numeri.Bottom + d.MargineSottoFisso;

                    button_suffraga.Location = new Point(xBottoni, yBottoni);
                    xBottoni += wSuffraga + spazioTraBottoni;

                    button_rosario.Location = new Point(xBottoni, yBottoni);
                    xBottoni += wRosario + spazioRosarioStop;

                    button_rosarioStop.Location = new Point(xBottoni, yBottoni);
                    xBottoni += wStop + spazioTraBottoni;

                    button_esporta.Location = new Point(xBottoni, yBottoni);
                    xBottoni += wEsporta + spazioTraBottoni;

                    button_reset.Location = new Point(xBottoni, yBottoni);
                }

                // --- Lumino votivo: solo da massimizzata, e solo se c'è
                // spazio libero a destra della griglia. ---
                _decoroDestroDisponibile = false;

                if (massimizzato && d.BottoniLaterali)
                {
                    int spazioDestro = this.ClientSize.Width - panel_numeri.Right;
                    int larghezzaCandelaMinima = (int)Math.Round(90 * scalaTesto * _kX);

                    if (spazioDestro >= larghezzaCandelaMinima)
                    {
                        int margineCandela = (int)Math.Round(16 * scalaTesto * _kX);
                        int larghezzaCandela = Math.Min(
                            spazioDestro - margineCandela * 2,
                            (int)Math.Round(160 * scalaTesto * _kX));
                        int altezzaCandela = Math.Min(
                            panel_numeri.Height,
                            (int)Math.Round(260 * scalaTesto * _kY));

                        int xCandela = panel_numeri.Right + Math.Max(0, (spazioDestro - larghezzaCandela) / 2);
                        int yCandela = panel_numeri.Location.Y + Math.Max(0, (panel_numeri.Height - altezzaCandela) / 2);

                        _candela.Size = new Size(larghezzaCandela, altezzaCandela);
                        _candela.Location = new Point(xCandela, yCandela);

                        // La corona del Rosario sfrutta tutta l'altezza della
                        // griglia, con proporzioni da corona (più alta che larga).
                        int larghezzaCorona = Math.Min(
                            spazioDestro - margineCandela * 2,
                            (int)Math.Round(panel_numeri.Height * 0.75F));

                        _corona.Size = new Size(Math.Max(1, larghezzaCorona), panel_numeri.Height);
                        _corona.Location = new Point(
                            panel_numeri.Right + Math.Max(0, (spazioDestro - larghezzaCorona) / 2),
                            panel_numeri.Location.Y);

                        _decoroDestroDisponibile = true;
                    }
                }

                AggiornaDecoroDestro();

                panel_numeri.Invalidate();
            }
            finally
            {
                _applicandoDimensioni = false;
            }
        }

        // Calcola (senza toccare i controlli) altezze delle fasce, griglia e
        // bottoni per la scala del testo indicata.
        private Disposizione CalcolaDisposizione(bool massimizzato, float scalaTesto, float scalaLarghezzaTotale)
        {
            const float RapportoMassimoLarghezzaAltezza = 1.6F;

            FontFamily fontTema = FamigliaFontTema;
            var d = new Disposizione();

            // --- Altezze delle fasce blu: le preghiere NON selezionate
            // nelle Impostazioni non occupano alcuno spazio. ---
            d.AltezzaEstrazione = (int)Math.Round(_labelEstrazioneHeightBase * scalaTesto);
            d.AltezzaEterno = GestoreEstrazione.PreghieraEternoRiposo
                ? CalcolaAltezzaEternoRiposo(fontTema, scalaTesto)
                : 0;
            d.AltezzaSangue = CalcolaAltezzaFasciaPreghiera(
                fontTema, scalaTesto, TestoPreghieraSangue, GestoreEstrazione.PreghieraSangue);
            d.AltezzaGesuMaria = CalcolaAltezzaFasciaPreghiera(
                fontTema, scalaTesto, TestoPreghieraGesuMaria, GestoreEstrazione.PreghieraGesuMaria);

            // Durante il Rosario le fasce delle preghiere di Suffragio non ci
            // sono: al loro posto c'è il riquadro karaoke.
            if (_rosario.Stato != StatoRosario.Fermo)
            {
                d.AltezzaEterno = 0;
                d.AltezzaSangue = 0;
                d.AltezzaGesuMaria = 0;

                using Font fontKaraoke = new Font(fontTema, FontEternoCorsivoBase * scalaTesto, FontStyle.Italic);
                d.AltezzaKaraoke = ControlloKaraoke.AltezzaPerRighe(fontKaraoke, RigheKaraoke);
            }

            int gapSopraGriglia = (int)Math.Round(_gapSopraGrigliaBase * scalaTesto);

            d.YPannello = d.AltezzaEstrazione + d.AltezzaEterno + d.AltezzaSangue
                + d.AltezzaGesuMaria + d.AltezzaKaraoke + gapSopraGriglia;

            // --- Bottoni ---
            d.SizeReset = new Size(
                (int)Math.Round(_resetSizeBase.Width * scalaTesto),
                (int)Math.Round(_resetSizeBase.Height * scalaTesto));
            d.SizeEsporta = new Size(
                (int)Math.Round(_esportaSizeBase.Width * scalaTesto),
                (int)Math.Round(_esportaSizeBase.Height * scalaTesto));
            d.SizeSuffraga = new Size(
                (int)Math.Round(_suffragaSizeBase.Width * scalaTesto),
                (int)Math.Round(_suffragaSizeBase.Height * scalaTesto));

            // "S. Rosario" è un bottone più largo, affiancato da un piccolo
            // bottone Stop quadrato (lato = altezza del bottone).
            d.SizeRosario = new Size(
                (int)Math.Round(_rosarioSizeBase.Width * scalaTesto),
                (int)Math.Round(_rosarioSizeBase.Height * scalaTesto));
            d.SizeRosarioStop = new Size(d.SizeRosario.Height, d.SizeRosario.Height);

            // In colonna a sinistra (finestra massimizzata) la colonna è un
            // po' più larga, così "S. Rosario" + Stop stanno comodi.
            d.LarghezzaColonnaBottoni = (int)Math.Round(1.2F * Math.Max(
                Math.Max(d.SizeReset.Width, d.SizeEsporta.Width),
                d.SizeSuffraga.Width));
            d.MargineSottoFisso = (int)Math.Round(16 * scalaTesto * _kY);

            int margineColonnaBottoni = (int)Math.Round(24 * scalaTesto * _kX);
            int spazioNecessarioSinistra = d.LarghezzaColonnaBottoni + margineColonnaBottoni * 2;

            // --- Griglia: dato lo spazio verticale disponibile, ricava
            // celle/spazi/margini e dimensioni del pannello. ---
            void ImpostaGriglia(int altezzaDisponibile)
            {
                d.RapportoAltezzaGriglia = (float)altezzaDisponibile / _panelSizeBase.Height;

                float scalaAltezza = massimizzato
                    ? Math.Max(ScalaGrigliaAltezzaAssoluta, d.RapportoAltezzaGriglia)
                    : Math.Min(1F, Math.Max(ScalaGrigliaAltezzaAssoluta, d.RapportoAltezzaGriglia));

                float scalaLarghezza = massimizzato
                    ? Math.Min(scalaLarghezzaTotale, scalaAltezza * RapportoMassimoLarghezzaAltezza)
                    : 1F;

                if (scalaLarghezza < 1F)
                {
                    scalaLarghezza = 1F;
                }

                d.ScalaGriglia = scalaLarghezza;

                d.CellHeight = (int)Math.Round(CellSizeBase * _kY * scalaAltezza);
                d.GapVert = (int)Math.Round(CellGapBase * _kY * scalaAltezza);
                d.MargineVert = (int)Math.Round(MargineBase * _kY * scalaAltezza);

                d.CellWidth = (int)Math.Round(CellSizeBase * _kX * scalaLarghezza);
                d.GapOriz = (int)Math.Round(CellGapBase * _kX * scalaLarghezza);
                d.MargineOriz = (int)Math.Round(MargineBase * _kX * scalaLarghezza);

                d.AltezzaPannello = d.MargineVert * 2 + Righe * d.CellHeight + (Righe - 1) * d.GapVert;

                // Gli arrotondamenti dei singoli pezzi possono sommarsi a
                // qualche pixel di troppo: accorciamo le celle finché la
                // griglia sta davvero nello spazio disponibile.
                while (d.AltezzaPannello > altezzaDisponibile && d.CellHeight > 8)
                {
                    d.CellHeight--;
                    d.AltezzaPannello = d.MargineVert * 2 + Righe * d.CellHeight + (Righe - 1) * d.GapVert;
                }

                d.LarghezzaPannello = d.MargineOriz * 2 + Colonne * d.CellWidth + (Colonne - 1) * d.GapOriz;
                d.XPannello = Math.Max(0, (this.ClientSize.Width - d.LarghezzaPannello) / 2);

                // Il font dei numeri segue la cella, ma si riduce solo se
                // la cella è diventata davvero bassa.
                float scalaCellaEffettiva = d.CellHeight / (CellSizeBase * _kY);
                d.ScalaFontNumeri = scalaCellaEffettiva < 0.75F
                    ? Math.Min(d.ScalaGriglia, scalaCellaEffettiva * 1.35F)
                    : d.ScalaGriglia;
            }

            if (massimizzato)
            {
                // Primo tentativo: bottoni a SINISTRA della griglia (non
                // rubano altezza), solo un margine estetico in fondo.
                ImpostaGriglia(this.ClientSize.Height - d.YPannello - d.MargineSottoFisso);
                d.BottoniLaterali = d.XPannello >= spazioNecessarioSinistra;

                if (!d.BottoniLaterali)
                {
                    // Schermo poco largo: i bottoni vanno sotto la griglia,
                    // quindi si ricalcola riservando loro lo spazio.
                    int margineSopraBottoni = (int)Math.Round(16 * scalaTesto * _kY);
                    int margineSottoBottoniBase = _clientSizeBase.Height
                        - (_panelLocationBase.Y + _panelSizeBase.Height)
                        - _resetSizeBase.Height
                        - (int)Math.Round(16 * _kY);
                    int margineSottoBottoni = (int)Math.Round(Math.Max(0, margineSottoBottoniBase) * scalaTesto);

                    ImpostaGriglia(this.ClientSize.Height
                        - d.YPannello
                        - margineSopraBottoni
                        - d.SizeReset.Height
                        - margineSottoBottoni);
                }
            }
            else
            {
                // Ripristinata: la griglia può occupare al massimo quanto
                // lascia libero l'area di lavoro dello schermo, dopo
                // intestazione, preghiere selezionate e bottoni.
                ImpostaGriglia(AltezzaGrigliaDisponibileRipristinata(d.YPannello));
                d.BottoniLaterali = false;
            }

            return d;
        }

        // Font, spaziatura e altezza di una fascia blu di preghiera (la
        // fascia scompare del tutto se la preghiera non è selezionata).
        private void ApplicaFasciaPreghiera(Label fascia, int altezza, bool attiva, FontFamily fontTema, float scala)
        {
            fascia.Visible = attiva;
            fascia.Font = new Font(fontTema, FontEternoCorsivoBase * scala, FontStyle.Italic);

            int riservaLaterale = (int)Math.Round(RiservaLateraleBase * scala * _kX);
            fascia.Padding = new Padding(
                riservaLaterale,
                (int)Math.Round(6 * scala * _kY),
                riservaLaterale,
                (int)Math.Round(10 * scala * _kY));

            fascia.Height = altezza;
        }

        // Altezza della fascia dell'eterno riposo: misurata sul testo reale
        // (come per la preghiera sotto), invece di una proporzione fissa,
        // così non resta spazio vuoto fra le due preghiere.
        private int CalcolaAltezzaEternoRiposo(FontFamily fontTema, float scala)
        {
            int riserva = (int)Math.Round(RiservaLateraleBase * scala * _kX);
            int larghezzaUtile = Math.Max(1, this.ClientSize.Width - riserva * 2);

            using Font font = new Font(fontTema, FontEternoCorsivoBase * scala, FontStyle.Italic);

            Size misura = TextRenderer.MeasureText(
                FraseEternoRiposo,
                font,
                new Size(larghezzaUtile, int.MaxValue),
                TextFormatFlags.WordBreak);

            return misura.Height + MargineSottoEternoRiposo(scala);
        }

        private int MargineSottoEternoRiposo(float scala)
        {
            return (int)Math.Round(14 * scala * _kY);
        }

        // Altezza (in pixel) di una fascia di preghiera: misura il testo
        // reale, con il font e la larghezza correnti, più il padding e un
        // piccolo margine di sicurezza (per non tagliare mai l'ultima riga).
        // Se la preghiera non è selezionata nelle Impostazioni: zero.
        private int CalcolaAltezzaFasciaPreghiera(FontFamily fontTema, float scala, string testo, bool attiva)
        {
            if (!attiva)
            {
                return 0;
            }

            int riserva = (int)Math.Round(RiservaLateraleBase * scala * _kX);
            int sopra = (int)Math.Round(6 * scala * _kY);
            int sotto = (int)Math.Round(10 * scala * _kY);
            int larghezzaUtile = Math.Max(1, this.ClientSize.Width - riserva * 2);

            using Font font = new Font(fontTema, FontEternoCorsivoBase * scala, FontStyle.Italic);

            Size misura = TextRenderer.MeasureText(
                testo,
                font,
                new Size(larghezzaUtile, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter);

            return misura.Height + sopra + sotto + font.Height / 4;
        }

        // Altezza che la griglia può avere da ripristinata, in modo che
        // finestra e bottoni restino dentro l'area di lavoro dello schermo.
        private int AltezzaGrigliaDisponibileRipristinata(int yPannello)
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int nonClient = Math.Max(0, this.Height - this.ClientSize.Height);
            int massimoClient = area.Height - nonClient;

            return massimoClient - yPannello - _spazioSottoPannelloBase;
        }

        // Se dopo il ridimensionamento il fondo della finestra esce
        // dall'area di lavoro, la sposta verso l'alto quanto basta.
        private void AssicuraFinestraEntroSchermo()
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int y = this.Top;

            if (this.Bottom > area.Bottom)
            {
                y = area.Bottom - this.Height;
            }

            if (y < area.Top)
            {
                y = area.Top;
            }

            if (y != this.Top)
            {
                this.Top = y;
            }
        }

        // Le preghiere selezionate nelle Impostazioni compaiono insieme
        // all'eterno riposo: i testi restano nascosti finché non viene
        // estratto almeno un numero (lo spazio resta riservato).
        private void AggiornaTestiPreghiere()
        {
            bool mostra = GestoreEstrazione.NumeriEstratti.Count > 0;

            label_preghieraSangue.Text = mostra && GestoreEstrazione.PreghieraSangue
                ? TestoPreghieraSangue
                : string.Empty;

            label_preghieraGesuMaria.Text = mostra && GestoreEstrazione.PreghieraGesuMaria
                ? TestoPreghieraGesuMaria
                : string.Empty;
        }

        // Pausa fra un'estrazione e la successiva, dalla fine del vocale.
        private int IntervalloSuffragioCorrenteMs()
        {
            int ms = 0;

            if (GestoreEstrazione.PreghieraEternoRiposo)
            {
                ms += IntervalloEternoRiposoMs;
            }

            if (GestoreEstrazione.PreghieraSangue)
            {
                ms += IntervalloPreghieraSangueMs;
            }

            if (GestoreEstrazione.PreghieraGesuMaria)
            {
                ms += IntervalloGesuMariaMs;
            }

            return ms > 0 ? ms : IntervalloEternoRiposoMs;
        }

        private void AvviaTimerSuffragio()
        {
            _timerSuffragio.Stop();
            _timerSuffragio.Interval = IntervalloSuffragioCorrenteMs();
            _timerSuffragio.Start();
        }

        private void NascondiCandela()
        {
            _candela.FermaAnimazione();
            _candela.Visible = false;
        }

        private void NascondiCorona()
        {
            _corona.Ferma();
            _corona.Visible = false;
        }

        // Decide cosa mostrare nello spazio a destra della griglia: la
        // corona del Rosario mentre si recita (anche in pausa), altrimenti
        // il lumino votivo; niente se lo spazio non c'è.
        private void AggiornaDecoroDestro()
        {
            if (!_decoroDestroDisponibile)
            {
                NascondiCandela();
                NascondiCorona();
                return;
            }

            if (_rosario.Stato != StatoRosario.Fermo)
            {
                NascondiCandela();
                _corona.Visible = true;
                _corona.Avvia();
            }
            else
            {
                NascondiCorona();
                _candela.Visible = true;
                _candela.AvviaAnimazione();
            }
        }

        // Scrive la frase dell'eterno riposo in corsivo. Il lumino animato a
        // lato della griglia (solo da massimizzata) è il controllo
        // _candela: nel testo non c'è più alcuna candelina.
        //
        // Con zero numeri suffragati (es. subito dopo un Reset) non ha
        // senso mostrare la preghiera per anime non ancora "scelte":
        // resta quindi nascosta finché non viene estratto almeno un
        // numero (oppure se non è selezionata nelle Impostazioni).
        private void ImpostaTestoEternoRiposo(FontFamily fontTema, float scala, bool massimizzato)
        {
            AggiornaTestiPreghiere();

            label_eternoRiposo.SuspendLayout();
            label_eternoRiposo.Clear();

            if (GestoreEstrazione.NumeriEstratti.Count == 0 || !GestoreEstrazione.PreghieraEternoRiposo)
            {
                label_eternoRiposo.ResumeLayout();
                return;
            }

            using Font fontCorsivo = new Font(fontTema, FontEternoCorsivoBase * scala, FontStyle.Italic);

            // Stessa fascia laterale delle preghiere sotto, simmetrica per
            // mantenere il testo centrato.
            int riservaLaterale = (int)Math.Round(RiservaLateraleBase * scala * _kX);
            label_eternoRiposo.SelectionIndent = riservaLaterale;
            label_eternoRiposo.SelectionRightIndent = riservaLaterale;
            label_eternoRiposo.SelectionAlignment = HorizontalAlignment.Center;

            label_eternoRiposo.SelectionFont = fontCorsivo;
            label_eternoRiposo.AppendText(FraseEternoRiposo);

            label_eternoRiposo.ResumeLayout();
        }

        private void AggiornaEtichetta()
        {
            if (_numeroAppenaEstratto.HasValue && GestoreEstrazione.Intenzioni.TryGetValue(_numeroAppenaEstratto.Value, out string intenzione))
            {
                label_estrazione.Text = $"È stato estratto il numero {_numeroAppenaEstratto.Value}\n{intenzione}";
            }
            else
            {
                label_estrazione.Text = "Numeri estratti finora";
            }
        }

        // =========================================================
        // SUFFRAGIO AUTOMATICO: avvio/stop
        // =========================================================

        // Scorciatoie da tastiera. PerformClick non fa nulla se il bottone
        // è disabilitato, quindi valgono le stesse regole del mouse.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F1)
            {
                FormGUIDA.Mostra("estratti");
                return true;
            }

            Button? bottone = keyData switch
            {
                Keys.Control | Keys.S => button_suffraga,
                Keys.Control | Keys.R => button_rosario,
                Keys.Control | Keys.T => button_rosarioStop,
                Keys.Control | Keys.P => button_esporta,
                Keys.Control | Keys.A => button_reset,
                _ => null
            };

            if (bottone != null)
            {
                bottone.PerformClick();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Aggiorna il tooltip solo se il testo è cambiato: il controllo del
        // volume richiama l'aggiornamento ogni secondo e il tooltip
        // altrimenti potrebbe sfarfallare.
        private void ImpostaTooltip(Control controllo, string testo)
        {
            if (_toolTip.GetToolTip(controllo) != testo)
            {
                _toolTip.SetToolTip(controllo, testo);
            }
        }

        private void FormESTRATTI_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Space)
            {
                return;
            }

            // Consumiamo qui la pressione (Handled + SuppressKeyPress)
            // così la barra spaziatrice non arriva più in basso a
            // "cliccare" il bottone che avesse eventualmente il focus:
            // deve solo avviare/fermare il suffragio automatico.
            e.Handled = true;
            e.SuppressKeyPress = true;

            // Con il Rosario in corso (o in pausa) la barra spaziatrice
            // lo mette in pausa / lo riprende; altrimenti controlla il
            // suffragio automatico come sempre.
            if (_rosario.Stato != StatoRosario.Fermo)
            {
                ToggleRosario();
            }
            else
            {
                ToggleSuffragioAutomatico();
            }
        }

        private void FormESTRATTI_FormClosed(object sender, FormClosedEventArgs e)
        {
            // Interrompe davvero il ciclo (fermando il timer E
            // disiscrivendosi da GestoreEstrazione.LetturaCompletata):
            // senza questo, l'evento statico continuerebbe a richiamare
            // il gestore di QUESTA form anche dopo la sua chiusura.
            FermaSuffragioAutomatico();

            // Ci si disiscrive prima, così lo Stop finale del Rosario non
            // tocca più i controlli di una form già in chiusura.
            _rosario.StatoCambiato -= Rosario_StatoCambiato;
            _rosario.PassoCambiato -= Rosario_PassoCambiato;
            _rosario.Concluso -= Rosario_Concluso;
            _rosario.ParolaInCorso -= Rosario_ParolaInCorso;
            _rosario.ParlatoCompletato -= Rosario_ParlatoCompletato;
            _rosario.Dispose();

            _timerSuffragio.Stop();
            _timerSuffragio.Dispose();

            _timerControlloVolume.Stop();
            _timerControlloVolume.Dispose();

            _toolTip.Dispose();
        }

        private void button_suffraga_Click(object sender, EventArgs e)
        {
            ToggleSuffragioAutomatico();
        }

        private void ToggleSuffragioAutomatico()
        {
            if (_suffragioAutomaticoAttivo)
            {
                FermaSuffragioAutomatico();
            }
            else
            {
                AvviaSuffragioAutomatico();
            }
        }

        private void AvviaSuffragioAutomatico()
        {
            if (_suffragioAutomaticoAttivo || GestoreEstrazione.TuttiEstratti || !SuonoDisponibile())
            {
                return;
            }

            // Suffraga e Rosario non possono andare insieme.
            _rosario.Ferma();

            _suffragioAutomaticoAttivo = true;
            AggiornaBottoneSuffraga();

            // Ci iscriviamo ORA all'evento di fine lettura: ogni volta
            // che il vocale dell'intenzione appena estratta termina,
            // GestoreEstrazione_LetturaCompletata riarma il timer per la
            // pausa (12, 21 o 33 secondi), così l'intervallo decorre dal
            // termine del vocale invece che dall'inizio dell'estrazione.
            GestoreEstrazione.LetturaCompletata += GestoreEstrazione_LetturaCompletata;

            // Il primo numero esce subito (avvio "reattivo"); il timer
            // per il secondo verrà armato quando terminerà il relativo
            // vocale (vedi GestoreEstrazione_LetturaCompletata).
            SuffragaProssimoNumeroCasuale();
        }

        private void FermaSuffragioAutomatico()
        {
            GestoreEstrazione.LetturaCompletata -= GestoreEstrazione_LetturaCompletata;

            if (!_suffragioAutomaticoAttivo)
            {
                return;
            }

            _suffragioAutomaticoAttivo = false;
            _timerSuffragio.Stop();
            AggiornaBottoneSuffraga();
        }

        private void TimerSuffragio_Tick(object sender, EventArgs e)
        {
            // Timer "monouso": lo fermiamo subito, così non ripartirebbe
            // da solo un'altra volta allo scadere del prossimo Interval;
            // verrà semmai riarmato da GestoreEstrazione_LetturaCompletata.
            _timerSuffragio.Stop();
            SuffragaProssimoNumeroCasuale();
        }

        // Vero se in questo momento è effettivamente possibile "sentire"
        // la lettura vocale: la checkbox "Disattiva parlato" delle
        // Impostazioni voce non deve essere spuntata, e il volume di
        // sistema di Windows non deve essere mutato né a zero.
        private static bool SuonoDisponibile()
        {
            return !GestoreEstrazione.Muto && !VolumeSistema.MutoOZero();
        }

        // Chiamato ogni secondo dal timer di sorveglianza: se il suono
        // non è (più) disponibile, interrompe un eventuale suffragio
        // automatico in corso; in ogni caso tiene aggiornato lo stato
        // abilitato/disabilitato del bottone Suffraga.
        private void TimerControlloVolume_Tick(object sender, EventArgs e)
        {
            if (!SuonoDisponibile())
            {
                FermaSuffragioAutomatico();

                // Il Rosario invece viene solo messo in pausa: quando il
                // suono torna disponibile si può riprendere da dove era.
                if (_rosario.Stato == StatoRosario.InCorso)
                {
                    _rosario.Pausa();
                }
            }

            AggiornaBottoneSuffraga();
            AggiornaBottoneRosario();
        }

        // =========================================================
        // SANTO ROSARIO: comandi e interfaccia
        // =========================================================

        private void button_rosario_Click(object sender, EventArgs e)
        {
            ToggleRosario();
        }

        private void button_rosarioStop_Click(object sender, EventArgs e)
        {
            _rosario.Ferma();
        }

        // Fermo -> avvia; in corso -> pausa; in pausa -> riprende.
        private void ToggleRosario()
        {
            switch (_rosario.Stato)
            {
                case StatoRosario.Fermo:
                    if (!SuonoDisponibile())
                    {
                        return;
                    }

                    // Prima si ferma il suffragio automatico (che
                    // si disiscrive dall'evento di fine lettura),
                    // poi parte il Rosario.
                    FermaSuffragioAutomatico();

                    if (!_rosario.Avvia())
                    {
                        MessageBox.Show(
                            this,
                            "Non è stato possibile avviare la voce: controlla che sia installata una voce italiana e che il parlato non sia disattivato nelle Impostazioni.",
                            "Santo Rosario",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }

                    break;

                case StatoRosario.InCorso:
                    _rosario.Pausa();
                    break;

                case StatoRosario.InPausa:
                    if (SuonoDisponibile())
                    {
                        _rosario.Riprendi();
                    }

                    break;
            }

            AggiornaBottoneRosario();
        }

        private void Rosario_StatoCambiato(object sender, EventArgs e)
        {
            AggiornaBottoneRosario();
            AggiornaBottoneSuffraga();

            bool attivo = _rosario.Stato != StatoRosario.Fermo;

            if (attivo)
            {
                // Colore della corona secondo i Misteri del giorno.
                _corona.ImpostaColore(_rosario.Colore);
            }
            else
            {
                // Rosario finito o interrotto: i grani si spengono e,
                // se c'è spazio, torna il lumino.
                _corona.Azzera();
                _scena.Azzera();
                _karaoke.Pulisci();
                AggiornaEtichetta();
            }

            // All'inizio e alla fine del Rosario cambia la disposizione:
            // karaoke al posto delle fasce di Suffragio, e viceversa.
            if (attivo != _layoutRosarioAttivo)
            {
                _layoutRosarioAttivo = attivo;

                if (this.WindowState != FormWindowState.Minimized)
                {
                    ApplicaDimensioni(this.WindowState == FormWindowState.Maximized);
                }
            }

            AggiornaDecoroDestro();
        }

        private void Rosario_PassoCambiato(object sender, EventArgs e)
        {
            PassoRosario? passo = _rosario.PassoCorrente;

            if (passo == null)
            {
                return;
            }

            label_estrazione.Text = passo.Riga2 == null
                ? passo.Riga1
                : passo.Riga1 + "\n" + passo.Riga2;

            _corona.ImpostaPosizione(passo.Posizione);
            _scena.ImpostaScena(passo.Scena);

            // Nei passi di solo silenzio (meditazione) il testo appare già "letto".
            _karaoke.ImpostaTesto(passo.TestoMostrato, string.IsNullOrWhiteSpace(passo.Testo));
        }

        private void Rosario_ParolaInCorso(object sender, int posizione)
        {
            _karaoke.ImpostaParola(posizione);
        }

        private void Rosario_ParlatoCompletato(object sender, EventArgs e)
        {
            _karaoke.Completato();
        }

        private void Rosario_Concluso(object sender, EventArgs e)
        {
            label_estrazione.Text = "Il Santo Rosario è concluso\nSia lodato Gesù Cristo";
        }

        // Testo e stato dei due bottoni del Rosario. Come per Suffraga,
        // si usa FlatStyle.Flat perché i colori da disabilitato vengano
        // rispettati.
        private void AggiornaBottoneRosario()
        {
            StatoRosario stato = _rosario.Stato;
            bool suonoDisponibile = SuonoDisponibile();

            switch (stato)
            {
                case StatoRosario.InCorso:
                    button_rosario.Text = "❚❚  Pausa";
                    break;
                case StatoRosario.InPausa:
                    button_rosario.Text = "▶  Riprendi";
                    break;
                default:
                    button_rosario.Text = "▶  S. Rosario";
                    break;
            }

            string azione = stato switch
            {
                StatoRosario.InCorso => "Metti in pausa il Santo Rosario",
                StatoRosario.InPausa => "Riprendi il Santo Rosario",
                _ => "Recita il Santo Rosario"
            };
            ImpostaTooltip(button_rosario, azione + " (Ctrl+R)");

            // La pausa è sempre possibile; avviare/riprendere richiede il suono.
            ApplicaStileBottone(button_rosario, stato == StatoRosario.InCorso || suonoDisponibile);
            ApplicaStileBottone(button_rosarioStop, stato != StatoRosario.Fermo);
        }

        private static void ApplicaStileBottone(Button bottone, bool abilitato)
        {
            bottone.Enabled = abilitato;
            bottone.FlatStyle = FlatStyle.Flat;
            bottone.UseVisualStyleBackColor = false;
            bottone.FlatAppearance.BorderSize = 1;

            if (abilitato)
            {
                bottone.BackColor = SystemColors.Control;
                bottone.ForeColor = SystemColors.ControlText;
                bottone.FlatAppearance.BorderColor = SystemColors.ControlDark;
            }
            else
            {
                bottone.BackColor = ColoreSfondoSuffragaDisabilitato;
                bottone.ForeColor = ColoreTestoSuffragaDisabilitato;
                bottone.FlatAppearance.BorderColor = ColoreSfondoSuffragaDisabilitato;
            }
        }

        // Richiamato da GestoreEstrazione quando il sintetizzatore
        // PRINCIPALE termina di leggere l'intenzione appena estratta:
        // è il segnale che la pausa (12, 21 o 33 secondi) deve iniziare a
        // decorrere adesso, non da quando è partita l'estrazione.
        private void GestoreEstrazione_LetturaCompletata(object sender, EventArgs e)
        {
            // L'evento arriva su un thread di background (quello della
            // sintesi vocale): rientriamo sul thread della UI prima di
            // toccare timer o controlli.
            if (this.InvokeRequired)
            {
                if (this.IsHandleCreated && !this.IsDisposed)
                {
                    this.BeginInvoke(new EventHandler(GestoreEstrazione_LetturaCompletata), sender, e);
                }

                return;
            }

            if (this.IsDisposed || !_suffragioAutomaticoAttivo)
            {
                return;
            }

            if (GestoreEstrazione.TuttiEstratti || !SuonoDisponibile())
            {
                FermaSuffragioAutomatico();
                return;
            }

            // Riarma il timer per la pausa (12, 21 o 33 secondi), a partire da
            // ORA (fine del vocale appena letto).
            _timerSuffragio.Stop();
            AvviaTimerSuffragio();
        }

        // Estrae (in automatico) un numero casuale fra quelli rimasti,
        // esattamente come farebbe un click manuale sulla griglia, e
        // aggiorna interfaccia/voce di conseguenza. Se era l'ultimo
        // numero rimasto, ferma da sola il ciclo automatico.
        private void SuffragaProssimoNumeroCasuale()
        {
            if (GestoreEstrazione.TuttiEstratti)
            {
                FermaSuffragioAutomatico();
                return;
            }

            int numero = GestoreEstrazione.EstraiNumero();
            GestoreEstrazione.LeggiIntenzione(numero);
            _numeroAppenaEstratto = numero;
            AggiornaEtichetta();
            ImpostaTestoEternoRiposo(FamigliaFontTema, _scalaTestoCorrente, this.WindowState == FormWindowState.Maximized);
            panel_numeri.Invalidate();

            if (GestoreEstrazione.TuttiEstratti)
            {
                FermaSuffragioAutomatico();
                return;
            }

            if (_suffragioAutomaticoAttivo && !GestoreEstrazione.VoceDisponibile)
            {
                // Nessun motore vocale installato sul PC: non arriverà
                // mai un "fine lettura" a cui agganciarsi, quindi
                // facciamo comunque decorrere la pausa da subito.
                _timerSuffragio.Stop();
                AvviaTimerSuffragio();
            }
        }

        // Aggiorna testo (con icona ▶/⏹) e stato abilitato del bottone
        // "Suffraga" in base a se il ciclo automatico è in corso e a
        // se ci sono ancora numeri da estrarre.
        // Colori del bottone Suffraga quando NON è cliccabile (checkbox
        // "Disattiva parlato" spuntata o volume di Windows mutato/a
        // zero): sfondo grigio chiarissimo e testo grigio molto
        // sbiadito, come nel tutorial di riferimento fornito
        // dall'utente. Il colore del testo si applica automaticamente
        // anche all'icona ▶/⏹, che fa parte della stessa stringa
        // (Text) e quindi condivide lo stesso ForeColor.
        private static readonly Color ColoreSfondoSuffragaDisabilitato = Color.FromArgb(240, 240, 240);
        private static readonly Color ColoreTestoSuffragaDisabilitato = Color.FromArgb(210, 210, 210);

        private void AggiornaBottoneSuffraga()
        {
            bool suonoDisponibile = SuonoDisponibile();
            bool abilitato = suonoDisponibile && (_suffragioAutomaticoAttivo || !GestoreEstrazione.TuttiEstratti);

            button_suffraga.Text = _suffragioAutomaticoAttivo ? "⏹  Ferma" : "▶  Suffraga";
            button_suffraga.Enabled = abilitato;
            ImpostaTooltip(button_suffraga, _suffragioAutomaticoAttivo
                ? "Ferma il suffragio automatico (Ctrl+S)"
                : "Avvia il suffragio automatico (Ctrl+S)");

            // IMPORTANTE: con lo stile "a tema" di Windows (quello di
            // default, FlatStyle.Standard) è il sistema operativo a
            // ridisegnare il bottone quando è disabilitato, IGNORANDO
            // qualunque BackColor/ForeColor impostato da codice: è per
            // questo che i colori scelti finora si vedevano a malapena,
            // indipendentemente dalla tonalità. FlatStyle.Flat fa
            // disegnare il bottone direttamente da .NET, che rispetta
            // sempre ESATTAMENTE i colori impostati qui sotto, anche da
            // disabilitato.
            button_suffraga.FlatStyle = FlatStyle.Flat;
            button_suffraga.UseVisualStyleBackColor = false;
            button_suffraga.FlatAppearance.BorderSize = 1;

            if (abilitato)
            {
                button_suffraga.BackColor = SystemColors.Control;
                button_suffraga.ForeColor = SystemColors.ControlText;
                button_suffraga.FlatAppearance.BorderColor = SystemColors.ControlDark;
            }
            else
            {
                button_suffraga.BackColor = ColoreSfondoSuffragaDisabilitato;
                button_suffraga.ForeColor = ColoreTestoSuffragaDisabilitato;
                button_suffraga.FlatAppearance.BorderColor = ColoreSfondoSuffragaDisabilitato;
            }
        }

        private void button_reset_Click(object sender, EventArgs e)
        {
            if (!GestoreEstrazione.RichiediResetConConferma(this))
            {
                return;
            }

            FermaSuffragioAutomatico();

            _numeroAppenaEstratto = null;
            label_estrazione.Text = "Estrazione azzerata: pronti per ricominciare a suffragare";
            ImpostaTestoEternoRiposo(FamigliaFontTema, _scalaTestoCorrente, this.WindowState == FormWindowState.Maximized);
            panel_numeri.Invalidate();

            // Se la candela è visibile (finestra massimizzata con
            // spazio a lato), la "spegniamo": si spegne con un filo di
            // fumo che sale e si dirada, poi si riaccende da sola dopo
            // qualche istante, per il prossimo suffragio.
            if (_candela.Visible)
            {
                _candela.Spegni();
            }

            AggiornaBottoneSuffraga();
        }

        private void button_esporta_Click(object sender, EventArgs e)
        {
            try
            {
                string percorsoFile = EsportatorePdf.Esporta();

                MessageBox.Show(
                    this,
                    "PDF esportato correttamente sul Desktop:\n" + percorsoFile,
                    "Esportazione completata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "Si è verificato un errore durante l'esportazione del PDF:\n" + ex.Message,
                    "Errore esportazione",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // Click su una cella non ancora estratta: la estrae "a mano"
        // e mostra subito la relativa intenzione.
        private void panel_numeri_MouseClick(object sender, MouseEventArgs e)
        {
            for (int numero = GestoreEstrazione.NumeroMinimo;
                 numero <= GestoreEstrazione.NumeroMassimo;
                 numero++)
            {
                if (GestoreEstrazione.EContenuto(numero))
                {
                    continue;
                }

                Rectangle rettangolo = CalcolaRettangoloCella(numero);

                if (!rettangolo.Contains(e.Location))
                {
                    continue;
                }

                // Un'estrazione manuale interrompe l'eventuale ciclo
                // automatico in corso: evita che i due modi di
                // estrarre si "pestino i piedi" a vicenda.
                FermaSuffragioAutomatico();

                // Anche il Rosario si interrompe: due voci insieme non
                // avrebbero senso.
                _rosario.Ferma();

                GestoreEstrazione.EstraiNumeroSpecifico(numero);
                GestoreEstrazione.LeggiIntenzione(numero);
                _numeroAppenaEstratto = numero;
                AggiornaEtichetta();
                ImpostaTestoEternoRiposo(FamigliaFontTema, _scalaTestoCorrente, this.WindowState == FormWindowState.Maximized);
                panel_numeri.Invalidate();
                AggiornaBottoneSuffraga();
                break;
            }
        }

        private void panel_numeri_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using Font fontNumero = new Font(FamigliaFontTema, FontNumeroSizeBase * _scalaCorrente, FontStyle.Bold);

            for (int numero = GestoreEstrazione.NumeroMinimo;
                 numero <= GestoreEstrazione.NumeroMassimo;
                 numero++)
            {
                Rectangle rettangolo = CalcolaRettangoloCella(numero);
                bool estratto = GestoreEstrazione.EContenuto(numero);

                DisegnaCella(g, rettangolo, numero, estratto, fontNumero);
            }
        }

        private Rectangle CalcolaRettangoloCella(int numero)
        {
            int indice = numero - GestoreEstrazione.NumeroMinimo;
            int colonna = indice % Colonne;
            int riga = indice / Colonne;

            int x = _margineOriz + colonna * (_cellWidth + _cellGapOriz);
            int y = _margineVert + riga * (_cellHeight + _cellGapVert);

            return new Rectangle(x, y, _cellWidth, _cellHeight);
        }

        private void DisegnaCella(
            Graphics g,
            Rectangle rettangolo,
            int numero,
            bool estratto,
            Font fontNumero)
        {
            using GraphicsPath percorso = CreaPercorsoArrotondato(rettangolo, Math.Max(3, (int)Math.Round(10 * _kY)));

            Color sfondoChiaro = estratto ? Color.FromArgb(255, 247, 219) : Color.FromArgb(238, 245, 255);
            Color sfondoScuro = estratto ? Color.FromArgb(246, 224, 150) : Color.FromArgb(206, 224, 250);

            using (var pennelloSfondo = new LinearGradientBrush(rettangolo, sfondoChiaro, sfondoScuro, 90F))
            {
                g.FillPath(pennelloSfondo, percorso);
            }

            Color coloreBordo = estratto ? Color.FromArgb(184, 146, 30) : Color.FromArgb(95, 125, 175);

            using (var pennaBordo = new Pen(coloreBordo, 1.6F))
            {
                g.DrawPath(pennaBordo, percorso);
            }

            if (estratto)
            {
                // Monogramma di Cristo ☧ al posto della X.
                // Il monogramma resta nero.
                const string monogramma = "☧";

                using FontFamily famigliaMonogramma = new FontFamily("Segoe UI Symbol");
                using Font fontMonogramma = new Font(
                    famigliaMonogramma,
                    fontNumero.Size,
                    FontStyle.Bold);

                SizeF misuraMonogramma = g.MeasureString(monogramma, fontMonogramma);

                using (var pennelloMonogramma = new SolidBrush(Color.Black))
                {
                    g.DrawString(
                        monogramma,
                        fontMonogramma,
                        pennelloMonogramma,
                        rettangolo.X + (rettangolo.Width - misuraMonogramma.Width) / 2F,
                        rettangolo.Y + (rettangolo.Height - misuraMonogramma.Height) / 2F);
                }

                // Selezione oro della casella estratta.
                using (var pennaSelezione = new Pen(Color.FromArgb(212, 175, 55), 3.2F))
                {
                    pennaSelezione.Alignment = PenAlignment.Inset;
                    g.DrawPath(pennaSelezione, percorso);
                }
            }
            else
            {
                // Numero non ancora suffragato: testo centrato nella casella.
                using var formato = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };

                using (var pennelloNumero = new SolidBrush(Color.Black))
                {
                    g.DrawString(
                        numero.ToString(),
                        fontNumero,
                        pennelloNumero,
                        rettangolo,
                        formato);
                }
            }
        }


        private static GraphicsPath CreaPercorsoArrotondato(Rectangle rettangolo, int raggio)
        {
            var percorso = new GraphicsPath();
            int diametro = raggio * 2;

            percorso.AddArc(rettangolo.X, rettangolo.Y, diametro, diametro, 180, 90);
            percorso.AddArc(rettangolo.Right - diametro, rettangolo.Y, diametro, diametro, 270, 90);
            percorso.AddArc(rettangolo.Right - diametro, rettangolo.Bottom - diametro, diametro, diametro, 0, 90);
            percorso.AddArc(rettangolo.X, rettangolo.Bottom - diametro, diametro, diametro, 90, 90);

            percorso.CloseFigure();

            return percorso;
        }
    }
}