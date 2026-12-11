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

#nullable disable

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace Input
{
    // Form "Informazioni" di Pax et Bonum, costruito interamente da codice
    // (non servono Designer ne' .resx).
    public sealed class FormINFO : Form
    {
        private const string Email = "disabilicristiani@gmail.com";
        private const string OggettoEmail = "Fate del bene e pregate";

        private static readonly Color Sfondo = Color.FromArgb(16, 32, 66);
        private static readonly Color Oro = Color.FromArgb(222, 184, 80);

        private readonly Panel _scorrimento = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly TableLayoutPanel _tabella = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Padding = new Padding(16)
        };
        private readonly PictureBox _immagine = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom };

        public FormINFO()
        {
            Text = "Pax et Bonum - Informazioni";
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font(CaricatoreFontTema.Famiglia, 16F * Math.Max(1F, ZoomApp.Fattore));
            BackColor = Sfondo;
            ForeColor = Color.White;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            if (File.Exists("purgatoriopax.ico"))
                Icon = FormESTRAI.CaricaIconaTrasparente("purgatoriopax.ico");

            // Stesse proporzioni della finestra della guida.
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Size = new Size(
                Math.Min(LogicalToDeviceUnits(1000), (int)(area.Width * 0.85)),
                Math.Min(LogicalToDeviceUnits(820), (int)(area.Height * 0.9)));
            MinimumSize = new Size(
                Math.Min(480, area.Width), Math.Min(360, area.Height));

            _tabella.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            CaricaImmagine();

            Aggiungi(Testo("Pax et Bonum", 2.2f, FontStyle.Bold, Oro, 6));
            Aggiungi(Testo("Pax et Bonum è un programma per Windows per pregare in suffragio " +
                "delle Anime Sante del Purgatorio.", 1.1f, FontStyle.Regular, Color.White, 16));

            Aggiungi(Testo("Copyright © 2026 DisabiliCristiani", 1f, FontStyle.Italic, Color.White, 2));
            Aggiungi(CollegamentoEmail());

            Label motto = Testo("Fate del bene e pregate", 1f, FontStyle.Italic, Color.Black, 10);
            motto.BackColor = Oro;
            motto.Padding = new Padding(8, 2, 8, 2);
            Aggiungi(motto);

            Aggiungi(Testo(
                "Codice sorgente sotto licenza MIT.\n" +
                "Immagini e icone del programma sono state create con strumenti di intelligenza artificiale, " +
                "non fanno parte del codice sorgente rilasciato sotto licenza MIT, salvo diversa indicazione.\n" +
                "Il font Cardo (© 2002-2011 David J. Perry) è distribuito con licenza SIL Open Font License 1.1 " +
                "e resta soggetto a tale licenza.\n" +
                "La lettura vocale usa la sintesi vocale di Windows, con le voci installate nel PC: il programma " +
                "non include né ridistribuisce voci. Le voci restano soggette ai termini dei rispettivi produttori.\n" +
                "La guida in linea usa Microsoft Edge WebView2, prodotto Microsoft con licenza propria. " +
                "Microsoft e Windows sono marchi dei rispettivi proprietari.",
                1f, FontStyle.Italic, Color.White, 12));

            Aggiungi(new SeparatoreElegante
            {
                Colore = Oro,
                Height = (int)(Font.Height * 1.1f),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 12)
            });

            Aggiungi(Testo("«Pax et Bonum», Pace e bene, è il saluto caro alla tradizione francescana. " +
                "Il suffragio per i defunti trova luce nella Sacra Scrittura.",
                1.1f, FontStyle.Regular, Color.White, 4));
            Aggiungi(Testo("[Cf. 2 Maccabei 12,43-45]",
                1.1f, FontStyle.Italic, Oro, 16));

            Aggiungi(Testo("Funzionalità", 1.2f, FontStyle.Bold, Oro, 6), AnchorStyles.Left);
            Aggiungi(Testo(
                "•  90 intenzioni di suffragio, estratte a sorte o scelte dalla griglia;\n" +
                "•  Lettura vocale delle intenzioni;\n" +
                "•  Suffragio automatico, con pause per le preghiere scelte;\n" +
                "•  Santo Rosario con i Misteri del giorno, testo che segue la voce, corona e illustrazioni;\n" +
                "•  Esportazione in PDF;\n" +
                "•  Scaling dell'interfaccia, scorciatoie da tastiera e guida con F1.",
                1f, FontStyle.Regular, Color.White, 16, ContentAlignment.MiddleLeft), AnchorStyles.Left);

            Aggiungi(Testo("Features", 1.2f, FontStyle.Bold, Oro, 6), AnchorStyles.Left);
            Aggiungi(Testo(
                "•  90 prayer intentions for the Holy Souls, drawn at random or picked from the grid;\n" +
                "•  Spoken reading of the intentions;\n" +
                "•  Automatic suffrage, with pauses for the selected prayers;\n" +
                "•  Holy Rosary with the Mysteries of the day, text following the voice, rosary beads and pictures;\n" +
                "•  PDF export;\n" +
                "•  Interface scaling, keyboard shortcuts and F1 help.",
                1f, FontStyle.Regular, Color.White, 0, ContentAlignment.MiddleLeft), AnchorStyles.Left);

            _scorrimento.Controls.Add(_tabella);
            Controls.Add(_scorrimento);

            // Il testo segue la larghezza della finestra.
            AdattaLarghezza();
            Resize += (s, e) => AdattaLarghezza();

            // Il focus andrebbe sul link e farebbe scorrere il pannello:
            // si riporta la lettura all'inizio.
            Shown += (s, e) => BeginInvoke(new Action(() =>
            {
                if (!IsDisposed)
                    _scorrimento.AutoScrollPosition = Point.Empty;
            }));

            FormClosed += (s, e) =>
            {
                _immagine.Image?.Dispose();
                _immagine.Image = null;
            };
        }

        // Colonna di lettura centrata, larga al massimo come quella della guida.
        private void AdattaLarghezza()
        {
            if (WindowState == FormWindowState.Minimized)
                return;

            int disponibile = ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8;
            int utile = Math.Max(100, Math.Min(LogicalToDeviceUnits(820), disponibile - 48));
            int lato = Math.Max(24, (disponibile - utile) / 2);

            _tabella.SuspendLayout();
            _tabella.Padding = new Padding(lato, 24, lato, 24);

            foreach (Control c in _tabella.Controls)
            {
                if (c is Label)
                    c.MaximumSize = new Size(utile, 0);
            }

            _tabella.ResumeLayout(true);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }

            if (keyData == Keys.F1)
            {
                FormGUIDA.Mostra("impostazioni");
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Aggiungi(Control controllo, AnchorStyles ancoraggio = AnchorStyles.None)
        {
            if (controllo.Dock == DockStyle.None)
                controllo.Anchor = ancoraggio;

            _tabella.RowStyles.Add(new RowStyle());
            _tabella.Controls.Add(controllo, 0, _tabella.Controls.Count);
        }

        private Label Testo(string testo, float fattore, FontStyle stile, Color colore, int sotto,
            ContentAlignment allineamento = ContentAlignment.MiddleCenter)
        {
            return new Label
            {
                Text = testo,
                AutoSize = true,
                Font = new Font(Font.FontFamily, Font.Size * fattore, stile),
                ForeColor = colore,
                TextAlign = allineamento,
                Margin = new Padding(0, 0, 0, sotto)
            };
        }

        private LinkLabel CollegamentoEmail()
        {
            var link = new LinkLabel
            {
                Text = Email,
                AutoSize = true,
                Font = new Font(Font.FontFamily, Font.Size, FontStyle.Italic),
                LinkColor = Oro,
                VisitedLinkColor = Oro,
                ActiveLinkColor = Color.White,
                Margin = new Padding(0, 0, 0, 6)
            };

            link.LinkClicked += (s, e) => ApriEmail();
            return link;
        }

        // Risorse\purgatorio.png; se manca, la stessa immagine delle risorse del progetto.
        private void CaricaImmagine()
        {
            try
            {
                string percorso = Path.Combine(AppContext.BaseDirectory, "Risorse", "purgatorio.png");

                if (File.Exists(percorso))
                {
                    // Copia in memoria per non bloccare il file.
                    using Image originale = Image.FromFile(percorso);
                    _immagine.Image = new Bitmap(originale);
                }
                else
                {
                    _immagine.Image = new Bitmap(paxetbonum_v1.Properties.Resources.Purgatorio);
                }
            }
            catch
            {
                return;
            }

            int lato = Font.Height * 11;
            _immagine.Size = new Size(lato, lato);
            _immagine.Margin = new Padding(0, 0, 0, 10);
            Aggiungi(_immagine);
        }

        private void ApriEmail()
        {
            try
            {
                string indirizzo = $"mailto:{Email}?subject={Uri.EscapeDataString(OggettoEmail)}";
                Process.Start(new ProcessStartInfo(indirizzo) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Impossibile aprire il programma di posta: " + ex.Message,
                    "Occhio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    /// <summary>
    /// Linea di separazione elegante disegnata in vettoriale (GDI+):
    /// due filetti sfumati verso i bordi con al centro una croce
    /// latina affiancata da due punti. Si adatta a
    /// larghezza e DPI e non usa immagini.
    /// </summary>
    internal sealed class SeparatoreElegante : Control
    {
        private Color colore = Color.Goldenrod;

        public SeparatoreElegante()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            SetStyle(ControlStyles.Selectable, false);

            TabStop = false;
            BackColor = Color.Transparent;
        }

        [System.ComponentModel.DesignerSerializationVisibility(
            System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Color Colore
        {
            get => colore;
            set
            {
                if (colore == value)
                    return;

                colore = value;
                Invalidate();
            }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(0, Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            float scala = DeviceDpi / 96f;
            float cx = Width / 2f;
            float cy = Height / 2f;

            // Croce latina: braccio verticale piu' lungo, traversa a circa
            // un terzo dall'alto.
            float altezzaCroce = Math.Min(Height - 2f, 20f * scala);
            float larghezzaCroce = altezzaCroce * 0.58f;
            float spessore = Math.Max(2f, 2.4f * scala);
            float rPiccola = 2f * scala;   // raggio dei due punti laterali
            float spazio = 10f * scala;    // distanza punti - croce
            float vuoto = larghezzaCroce / 2f + spazio + rPiccola + 8f * scala;
            float bordo = 4f * scala;

            float lunghezza = cx - vuoto - bordo;
            if (lunghezza > 4f)
            {
                DisegnaFiletto(g, bordo, cx - vuoto, cy, scala, true);
                DisegnaFiletto(g, cx + vuoto, Width - bordo, cy, scala, false);
            }

            using (var pennello = new SolidBrush(colore))
            {
                float alto = cy - altezzaCroce / 2f;

                // Braccio verticale e traversa.
                g.FillRectangle(pennello,
                    cx - spessore / 2f, alto, spessore, altezzaCroce);
                g.FillRectangle(pennello,
                    cx - larghezzaCroce / 2f,
                    alto + altezzaCroce * 0.32f - spessore / 2f,
                    larghezzaCroce, spessore);

                // Due punti laterali.
                float dx = larghezzaCroce / 2f + spazio;
                g.FillEllipse(pennello, cx - dx - rPiccola, cy - rPiccola,
                    rPiccola * 2, rPiccola * 2);
                g.FillEllipse(pennello, cx + dx - rPiccola, cy - rPiccola,
                    rPiccola * 2, rPiccola * 2);
            }
        }

        // Filetto principale con un secondo filetto piu' tenue sotto,
        // entrambi sfumati: trasparenti al bordo, pieni verso il centro.
        private void DisegnaFiletto(
            Graphics g, float x1, float x2, float cy, float scala, bool dalSinistra)
        {
            float larghezza = x2 - x1;
            if (larghezza < 2f)
                return;

            DisegnaRiga(g, x1, x2, cy, Math.Max(1f, scala), 235, dalSinistra);
            DisegnaRiga(g, x1 + larghezza * 0.18f, x2 - larghezza * 0.18f,
                cy + 3f * scala, Math.Max(1f, scala * 0.75f), 110, dalSinistra);
        }

        private void DisegnaRiga(
            Graphics g, float x1, float x2, float y,
            float spessore, int alfaMax, bool dalSinistra)
        {
            if (x2 - x1 < 2f)
                return;

            var rettangolo = new RectangleF(x1, y - 1f, x2 - x1, 2f);
            Color trasparente = Color.FromArgb(0, colore);
            Color pieno = Color.FromArgb(alfaMax, colore);

            using var pennello = new LinearGradientBrush(
                rettangolo, trasparente, pieno, LinearGradientMode.Horizontal);

            // Sul lato sinistro la sfumatura sale verso il centro, sul
            // destro scende: si specchia invertendo i colori.
            if (!dalSinistra)
            {
                pennello.LinearColors = new[] { pieno, trasparente };
            }

            using var penna = new Pen(pennello, spessore);
            g.DrawLine(penna, x1, y, x2, y);
        }
    }
}
