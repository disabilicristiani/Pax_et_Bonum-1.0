using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Input
{
    public partial class FormESTRAI : Form
    {
        private readonly ContestoSuffragio _contesto;
        private readonly ToolTip _toolTip = new ToolTip();

        public FormESTRAI(ContestoSuffragio contesto)
        {
            InitializeComponent();
            _contesto = contesto;

            // Tooltip con le scorciatoie da tastiera.
            _toolTip.SetToolTip(button_impostazioniVoce, "Impostazioni voce (Ctrl+M)");
            FormClosed += (s, e) => _toolTip.Dispose();

            // Font fissi del Designer resi proporzionali allo scaling scelto.
            ZoomApp.AdattaFont(button_estrai, label_info, button_impostazioniVoce);

            // Se l'app e' stata appena riavviata con un nuovo scaling,
            // va confermato entro 10 secondi (altrimenti torna il precedente).
            if (ZoomApp.ProvaInCorso)
            {
                Shown += (s, e) =>
                    BeginInvoke(new Action(() => ZoomApp.ChiediConferma(this)));
            }
        }

        // Scorciatoie da tastiera: F1 = Guida, Ctrl+E = Estrai, Ctrl+M = Impostazioni voce
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F1)
            {
                FormGUIDA.Mostra("estrai");
                return true;
            }

            if (keyData == (Keys.Control | Keys.E))
            {
                button_estrai.PerformClick();
                return true;
            }

            if (keyData == (Keys.Control | Keys.M))
            {
                button_impostazioniVoce.PerformClick();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void FormESTRAI_Load(object sender, EventArgs e)
        {
            // Imposta l'icona con sfondo trasparente
            if (File.Exists("purgatoriopax.ico"))
            {
                this.Icon = CaricaIconaTrasparente("purgatoriopax.ico");
            }

            // Carica l'immagine in modo sicuro senza problemi di sintassi
            pictureBox1.Image = paxetbonum_v1.Properties.Resources.Purgatorio;
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;

            AggiornaInterfaccia();
        }

        // Metodo helper statico per rendere il bianco trasparente negli .ico / immagini
        public static Icon CaricaIconaTrasparente(string filePath)
        {
            using (Bitmap bmp = new Bitmap(filePath))
            {
                bmp.MakeTransparent(Color.White);
                IntPtr hIcon = bmp.GetHicon();
                return Icon.FromHandle(hIcon);
            }
        }

        private void button_estrai_Click(object sender, EventArgs e)
        {
            if (GestoreEstrazione.TuttiEstratti)
            {
                // Bottone in stato "COMPLETATO": richiama la stessa
                // funzione di reset (con conferma) usata da FormESTRATTI.
                GestoreEstrazione.RichiediResetConConferma(this);

                AggiornaInterfaccia();
                return;
            }

            int numeroEstratto = GestoreEstrazione.EstraiNumero();

            // Passa subito la mano al contesto dell'applicazione: mostra
            // FormESTRATTI già massimizzata e chiude questa finestra.
            _contesto.MostraFormEstrattiEChiudiEstrai(this, numeroEstratto);

            // La lettura vocale viene avviata SOLO ORA, a transizione di
            // finestra già completata (FormESTRATTI mostrata e attiva,
            // FormESTRAI ormai chiusa): sono esattamente le stesse
            // condizioni in cui parte quando si clicca un numero dalla
            // griglia di FormESTRATTI. Avviarla PRIMA, con lo smontaggio
            // del ciclo messaggi della vecchia finestra praticamente in
            // contemporanea all'avvio della riproduzione audio, è quanto
            // sembra causare il mancato rispetto del volume di Windows
            // in questo solo percorso.
            GestoreEstrazione.LeggiIntenzione(numeroEstratto);
        }

        private void button_impostazioniVoce_Click(object sender, EventArgs e)
        {
            using (var form = new FormImpostazioniVoce())
            {
                // Se dentro le Impostazioni voce l'utente esegue un
                // reset (bottone Reset), l'interfaccia di questa form va
                // aggiornata subito, esattamente come dopo un reset
                // avviato da qui stessa.
                form.ResetEseguito += (s, args) => AggiornaInterfaccia();

                form.ShowDialog(this);
            }
        }

        private void AggiornaInterfaccia()
        {
            int estratti = GestoreEstrazione.NumeriEstratti.Count;
            int rimanenti = GestoreEstrazione.NumeroMassimo - estratti;

            label_info.Text = $"Suffragi rimanenti: {rimanenti} / 90";

            button_estrai.Enabled = !GestoreEstrazione.TuttiEstratti;
            button_estrai.Text = GestoreEstrazione.TuttiEstratti ? "COMPLETATO" : "ESTRAI";
            _toolTip.SetToolTip(button_estrai, "Estrai un numero (Ctrl+E)");
        }
    }
}