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

using System.Globalization;

namespace Input
{
    // Scaling dell'interfaccia: dimensione (in pt) del font di base su cui
    // WinForms scala tutte le finestre. I Designer sono disegnati per un
    // font Segoe UI di 22,5 pt (AutoScaleDimensions 15 x 37): con quel
    // valore le finestre hanno le dimensioni originali, con valori piu'
    // bassi si riducono in proporzione. Il valore e' salvato in "zoom.txt"
    // (cartella dell'app) e si applica al riavvio. Un nuovo valore va
    // confermato entro 10 secondi dopo il riavvio, altrimenti torna
    // automaticamente il precedente.
    internal static class ZoomApp
    {
        // Valore usato se zoom.txt non esiste.
        public const float Predefinito = 10f;
        public const float Minimo = 10f;
        public const float Massimo = 30f;

        // Font di base su cui sono disegnati i Designer.
        public const float Riferimento = 22.5f;

        // Valori proposti nella tendina delle impostazioni.
        public static readonly float[] Valori =
            { 10f, 11f, 12f, 13f, 14f, 15f, 16f, 18f, 20f, 22f, 24f, 26f, 28f, 30f };

        private static string Percorso =>
            Path.Combine(AppContext.BaseDirectory, "zoom.txt");

        private static string PercorsoProva =>
            Path.Combine(AppContext.BaseDirectory, "zoom_prova.txt");

        private static float _dimensioneBase = 0f;

        // True se l'app e' stata appena riavviata con un nuovo scaling
        // ancora da confermare.
        public static bool ProvaInCorso { get; private set; }

        // Font di base effettivamente in uso.
        public static float DimensioneBase =>
            _dimensioneBase > 0f
                ? _dimensioneBase
                : SystemFonts.DefaultFont.SizeInPoints;

        // Fattore con cui vanno moltiplicati i font fissi (scritti nei
        // Designer o nel codice) per restare proporzionali alle finestre:
        // vale 1 con 22,5 pt, circa 0,44 con 10 pt.
        public static float Fattore =>
            DimensioneBase / Riferimento;

        // Imposta il font di base dell'applicazione: e' quello che
        // WinForms usa per calcolare la scala di tutte le finestre.
        public static void ApplicaFontBase(float zoom)
        {
            if (zoom <= 0f)
            {
                return;
            }

            _dimensioneBase = zoom;

            Application.SetDefaultFont(new Font("Segoe UI", zoom));
        }

        public static float Leggi()
        {
            try
            {
                if (File.Exists(Percorso) &&
                    float.TryParse(
                        File.ReadAllText(Percorso).Trim().Replace(',', '.'),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out float valore))
                {
                    if (valore <= 0f)
                    {
                        return Predefinito;
                    }

                    return Math.Max(Minimo, Math.Min(Massimo, valore));
                }
            }
            catch
            {
            }

            return Predefinito;
        }

        public static void Salva(float valore)
        {
            try
            {
                File.WriteAllText(
                    Percorso,
                    valore.ToString("0.##", CultureInfo.InvariantCulture));
            }
            catch
            {
            }
        }

        public static string Descrizione(float valore)
        {
            return valore.ToString("0.##", CultureInfo.CurrentCulture);
        }

        // Rende proporzionale allo scaling il font di controlli che nel
        // Designer hanno una dimensione fissa. Da chiamare una sola volta.
        public static void AdattaFont(params Control[] controlli)
        {
            float fattore = Fattore;

            foreach (Control c in controlli)
            {
                if (c == null)
                {
                    continue;
                }

                c.Font =
                    new Font(
                        c.Font.FontFamily,
                        c.Font.Size * fattore,
                        c.Font.Style);
            }
        }

        // --- Prova del nuovo scaling con conferma ---------------------------

        // Da chiamare all'avvio, prima di leggere lo scaling. Se la prova
        // precedente non e' stata confermata (app chiusa o bloccata prima
        // della conferma) si torna subito al valore precedente.
        public static void ControllaProvaPendente()
        {
            try
            {
                if (!File.Exists(PercorsoProva))
                {
                    return;
                }

                string[] righe = File.ReadAllLines(PercorsoProva);
                string precedente = righe.Length > 0 ? righe[0].Trim() : "";
                int tentativi =
                    righe.Length > 1 && int.TryParse(righe[1].Trim(), out int t)
                        ? t : 0;

                if (tentativi >= 1)
                {
                    RipristinaPrecedente(precedente);
                    return;
                }

                File.WriteAllLines(PercorsoProva, new[] { precedente, "1" });
                ProvaInCorso = true;
            }
            catch
            {
            }
        }

        // Salva il nuovo valore tenendo da parte quello attuale: se non
        // viene confermato dopo il riavvio, si torna a quello.
        public static void ProponiNuovoValore(float nuovo)
        {
            try
            {
                float attuale = Leggi();

                File.WriteAllLines(
                    PercorsoProva,
                    new[]
                    {
                        attuale.ToString("0.##", CultureInfo.InvariantCulture),
                        "0"
                    });

                Salva(nuovo);
            }
            catch
            {
            }
        }

        public static void ConfermaProva()
        {
            try
            {
                if (File.Exists(PercorsoProva))
                {
                    File.Delete(PercorsoProva);
                }
            }
            catch
            {
            }

            ProvaInCorso = false;
        }

        public static void AnnullaProva()
        {
            try
            {
                string precedente =
                    File.Exists(PercorsoProva)
                        ? (File.ReadAllLines(PercorsoProva).FirstOrDefault() ?? "")
                        : "";

                RipristinaPrecedente(precedente);
            }
            catch
            {
            }

            ProvaInCorso = false;
        }

        private static void RipristinaPrecedente(string precedente)
        {
            if (float.TryParse(
                    precedente.Trim().Replace(',', '.'),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out float valore))
            {
                Salva(valore);
            }

            try
            {
                if (File.Exists(PercorsoProva))
                {
                    File.Delete(PercorsoProva);
                }
            }
            catch
            {
            }
        }

        // Mostra la richiesta di conferma del nuovo scaling (10 secondi):
        // con "Mantieni" il valore resta, con "Annulla" o allo scadere
        // del tempo torna il precedente e l'app si riavvia.
        public static void ChiediConferma(IWin32Window proprietario)
        {
            if (!ProvaInCorso)
            {
                return;
            }

            using var dialogo = new DialogoConfermaScaling();

            if (dialogo.ShowDialog(proprietario) == DialogResult.Yes)
            {
                ConfermaProva();
                return;
            }

            AnnullaProva();
            Application.Restart();
        }
    }

    // Finestra di conferma del nuovo scaling: se non si risponde entro
    // 10 secondi vale "Annulla" e si torna al valore precedente.
    internal sealed class DialogoConfermaScaling : Form
    {
        private const int SecondiTotali = 10;

        private int _rimanenti = SecondiTotali;
        private readonly Label _conto;
        private readonly System.Windows.Forms.Timer _timer;

        public DialogoConfermaScaling()
        {
            Text = "Scaling";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ControlBox = false;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            int larghezzaMassima =
                Math.Max(
                    300,
                    (int)((Screen.PrimaryScreen?.WorkingArea.Width ?? 1280) * 0.6));

            var testo = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(larghezzaMassima, 0),
                Text = "Il nuovo scaling e' stato applicato. Vuoi mantenerlo?",
                Margin = new Padding(0, 0, 0, 12)
            };

            _conto = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 12)
            };

            var mantieni = new Button
            {
                Text = "Mantieni",
                DialogResult = DialogResult.Yes,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(14, 4, 14, 4)
            };

            var annulla = new Button
            {
                Text = "Annulla",
                DialogResult = DialogResult.No,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(14, 4, 14, 4)
            };

            var riga = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0)
            };
            riga.Controls.Add(mantieni);
            riga.Controls.Add(annulla);

            var layout = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(20)
            };
            layout.Controls.Add(testo);
            layout.Controls.Add(_conto);
            layout.Controls.Add(riga);

            Controls.Add(layout);

            AcceptButton = mantieni;
            CancelButton = annulla;

            _timer = new System.Windows.Forms.Timer { Interval = 1000 };
            _timer.Tick += (s, e) =>
            {
                _rimanenti--;
                AggiornaConto();

                if (_rimanenti <= 0)
                {
                    _timer.Stop();
                    DialogResult = DialogResult.No;
                    Close();
                }
            };

            AggiornaConto();
        }

        private void AggiornaConto()
        {
            _conto.Text =
                $"Annullamento automatico tra {_rimanenti} secondi";
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            _timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer?.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    // Classe principale del programma.
    // Qui dentro si trova il punto da cui il programma parte.
    internal static class Program
    {
        // Windows Forms utilizza normalmente un singolo thread
        // per gestire l'interfaccia grafica.
        // [STAThread] dice a Windows di eseguire Main()
        // in modalità STA (Single-Threaded Apartment).
        [STAThread]

        // Main() è il punto di ingresso del programma.
        // È la prima funzione che viene eseguita quando
        // avvii l'applicazione.
        static void Main()
        {
            // Esegue la configurazione iniziale di Windows Forms.
            // Imposta automaticamente alcune configurazioni
            // relative a grafica, tema, DPI e altre impostazioni.
            ApplicationConfiguration.Initialize();

            // Scaling dell'interfaccia: se c'e' un nuovo valore da
            // confermare lo si controlla prima, poi si imposta il font
            // di base su cui WinForms scala tutte le finestre.
            ZoomApp.ControllaProvaPendente();
            ZoomApp.ApplicaFontBase(ZoomApp.Leggi());

            // Avvia l'applicazione tramite ContestoSuffragio, che si
            // occupa di aprire la prima FormESTRAI e di gestire il
            // passaggio avanti e indietro con FormESTRATTI senza mai
            // terminare l'app per errore nel mezzo del ciclo.
            //
            // Application.Run(ApplicationContext) mantiene poi in
            // funzione l'applicazione e gestisce gli eventi delle
            // finestre (click, tastiera, chiusura, ecc.) finché il
            // contesto non decide che è davvero il momento di uscire.
            Application.Run(new ContestoSuffragio());
        }
    }
}
